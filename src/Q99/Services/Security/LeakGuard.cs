using System.Net.NetworkInformation;

namespace Q99.Services.Security;

public sealed class LeakGuard
{
    private const string RulePrefix = "Q99_LeakGuard_";
    private const int NET_FW_ACTION_BLOCK = 0;
    private const int NET_FW_RULE_DIR_OUT = 2;
    private const int NET_FW_IP_PROTOCOL_TCP = 6;
    private const int NET_FW_IP_PROTOCOL_UDP = 17;
    private const int NET_FW_PROFILE2_ALL = 0x7FFFFFFF;

    public void EnableDnsLeakBlock(string tunInterfaceName)
    {
        CleanupStaleRules();

        var physicalIfaces = NetworkInterface.GetAllNetworkInterfaces()
            .Where(nic =>
                nic.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                !string.Equals(nic.Name, tunInterfaceName, StringComparison.OrdinalIgnoreCase) &&
                nic.OperationalStatus == OperationalStatus.Up)
            .Select(nic => (object)nic.Name)
            .ToArray();

        if (physicalIfaces.Length == 0)
            return;

        AddBlockRule($"{RulePrefix}DNS_UDP", NET_FW_IP_PROTOCOL_UDP, physicalIfaces);
        AddBlockRule($"{RulePrefix}DNS_TCP", NET_FW_IP_PROTOCOL_TCP, physicalIfaces);
    }

    public void CleanupStaleRules()
    {
        try
        {
            dynamic policy = GetFirewallPolicy();
            var stale = new List<string>();

            foreach (dynamic rule in policy.Rules)
            {
                string name = rule.Name;
                if (name.StartsWith(RulePrefix, StringComparison.Ordinal))
                    stale.Add(name);
            }

            foreach (string name in stale)
                policy.Rules.Remove(name);
        }
        catch
        {
            // اگر فایروال ویندوز خاموش باشد خطا نمی‌اندازد
        }
    }

    private static void AddBlockRule(string ruleName, int protocol, object[] interfaces)
    {
        dynamic policy = GetFirewallPolicy();
        Type ruleType = Type.GetTypeFromProgID("HNetCfg.FWRule")
            ?? throw new PlatformNotSupportedException("HNetCfg.FWRule unavailable.");

        dynamic rule = Activator.CreateInstance(ruleType)!;
        rule.Name = ruleName;
        rule.Description = "Q99 DNS leak prevention on physical adapters.";
        rule.Direction = NET_FW_RULE_DIR_OUT;
        rule.Action = NET_FW_ACTION_BLOCK;
        rule.Protocol = protocol;
        rule.RemotePorts = "53";
        rule.Interfaces = interfaces;
        rule.Profiles = NET_FW_PROFILE2_ALL;
        rule.Enabled = true;

        policy.Rules.Add(rule);
    }

    private static dynamic GetFirewallPolicy()
    {
        Type policyType = Type.GetTypeFromProgID("HNetCfg.FwPolicy2")
            ?? throw new PlatformNotSupportedException("HNetCfg.FwPolicy2 unavailable.");
        return Activator.CreateInstance(policyType)!;
    }
}

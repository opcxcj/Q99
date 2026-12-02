using System.Collections;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace Q99.Services.Security;

public sealed class LeakGuard
{
    private const string RulePrefix = "Q99_LeakGuard_";
    private const int NET_FW_ACTION_BLOCK = 0;
    private const int NET_FW_RULE_DIR_OUT = 2;
    private const int NET_FW_IP_PROTOCOL_TCP = 6;
    private const int NET_FW_IP_PROTOCOL_UDP = 17;
    private const int NET_FW_PROFILE2_ALL = 0x7FFFFFFF;

    public void EnableDnsLeakBlock(string tunInterfaceName, Action<string>? log = null)
    {
        CleanupStaleRules();

        try
        {
            var physicalIfaces = NetworkInterface.GetAllNetworkInterfaces()
                .Where(nic =>
                    nic.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                    !string.Equals(nic.Name, tunInterfaceName, StringComparison.OrdinalIgnoreCase) &&
                    !nic.Name.StartsWith("Q99Tun", StringComparison.OrdinalIgnoreCase) &&
                    nic.OperationalStatus == OperationalStatus.Up)
                .Select(nic => (object)nic.Name)
                .ToArray();

            if (physicalIfaces.Length == 0)
                return;

            object? policy = null;
            object? rules = null;
            try
            {
                policy = CreateFirewallPolicy();
                dynamic dynPolicy = policy;
                rules = dynPolicy.Rules;

                AddBlockRule(rules, $"{RulePrefix}DNS_UDP", NET_FW_IP_PROTOCOL_UDP, physicalIfaces);
                AddBlockRule(rules, $"{RulePrefix}DNS_TCP", NET_FW_IP_PROTOCOL_TCP, physicalIfaces);
            }
            finally
            {
                ReleaseCom(rules);
                ReleaseCom(policy);
            }
        }
        catch (Exception ex)
        {
            log?.Invoke($"Warning: DNS firewall guard could not be applied ({ex.Message}).");
        }
    }

    public void CleanupStaleRules()
    {
        object? policy = null;
        object? rules = null;
        IEnumerator? enumerator = null;

        try
        {
            policy = CreateFirewallPolicy();
            dynamic dynPolicy = policy;
            rules = dynPolicy.Rules;
            dynamic dynRules = rules;

            var stale = new List<string>();
            enumerator = ((IEnumerable)dynRules).GetEnumerator();
            while (enumerator.MoveNext())
            {
                object? item = enumerator.Current;
                try
                {
                    if (item is not null)
                    {
                        string name = ((dynamic)item).Name;
                        if (name.StartsWith(RulePrefix, StringComparison.Ordinal))
                            stale.Add(name);
                    }
                }
                finally
                {
                    ReleaseCom(item);
                }
            }

            foreach (string name in stale)
                dynRules.Remove(name);
        }
        catch
        {
            // اگر سرویس فایروال ویندوز خاموش باشد خطا نمی‌اندازد
        }
        finally
        {
            if (enumerator is IDisposable disp) disp.Dispose();
            ReleaseCom(enumerator);
            ReleaseCom(rules);
            ReleaseCom(policy);
        }
    }

    private static void AddBlockRule(object rulesObj, string ruleName, int protocol, object[] interfaces)
    {
        Type ruleType = Type.GetTypeFromProgID("HNetCfg.FWRule")
            ?? throw new PlatformNotSupportedException("HNetCfg.FWRule unavailable.");

        object? ruleObj = null;
        try
        {
            ruleObj = Activator.CreateInstance(ruleType)!;
            dynamic rule = ruleObj;
            rule.Name = ruleName;
            rule.Description = "Q99 DNS & DoT leak prevention on physical adapters.";
            rule.Direction = NET_FW_RULE_DIR_OUT;
            rule.Action = NET_FW_ACTION_BLOCK;
            rule.Protocol = protocol;
            rule.RemotePorts = "53,853";
            rule.Interfaces = interfaces;
            rule.Profiles = NET_FW_PROFILE2_ALL;
            rule.Enabled = true;

            ((dynamic)rulesObj).Add(rule);
        }
        finally
        {
            ReleaseCom(ruleObj);
        }
    }

    private static object CreateFirewallPolicy()
    {
        Type policyType = Type.GetTypeFromProgID("HNetCfg.FwPolicy2")
            ?? throw new PlatformNotSupportedException("HNetCfg.FwPolicy2 unavailable.");
        return Activator.CreateInstance(policyType)!;
    }

    private static void ReleaseCom(object? obj)
    {
        if (obj != null && Marshal.IsComObject(obj))
        {
            try { Marshal.FinalReleaseComObject(obj); } catch { }
        }
    }
}

using System.Runtime.InteropServices;
using System.Text;

namespace Q99.Services.Security;

public static class WintunCleanup
{
    private static readonly Guid GuidDevClassNet = new("4d36e972-e325-11ce-bfc1-08002be10318");
    private const uint SPDRP_FRIENDLYNAME = 0x0000000C;
    private const uint SPDRP_DEVICEDESC = 0x00000000;
    private const uint DN_STARTED = 0x00000008;

    public static int RemoveStaleQ99Adapters(Action<string>? log = null)
    {
        int removed = 0;
        Guid netGuid = GuidDevClassNet;

        // Flags = 0 تا دستگاه‌های قطع‌شده/روح (phantom) هم بررسی شوند
        IntPtr devInfoSet = SetupDiGetClassDevsW(ref netGuid, null, IntPtr.Zero, 0);
        if (devInfoSet == IntPtr.Zero || devInfoSet == new IntPtr(-1))
            return 0;

        try
        {
            var devInfo = new SP_DEVINFO_DATA { cbSize = (uint)Marshal.SizeOf<SP_DEVINFO_DATA>() };
            uint index = 0;

            while (SetupDiEnumDeviceInfo(devInfoSet, index++, ref devInfo))
            {
                string friendly = GetDeviceProperty(devInfoSet, ref devInfo, SPDRP_FRIENDLYNAME);
                if (!friendly.StartsWith("Q99Tun", StringComparison.OrdinalIgnoreCase))
                    continue;

                // اگر آداپتر در حال حاضر فعال نیست یا وضعیتش خراب است، حذفش کن
                bool isStarted = CM_Get_DevNode_Status(out uint status, out _, devInfo.DevInst, 0) == 0
                                 && (status & DN_STARTED) != 0;

                if (!isStarted)
                {
                    if (SetupDiRemoveDevice(devInfoSet, ref devInfo))
                    {
                        removed++;
                        log?.Invoke($"Removed stale Wintun device '{friendly}'.");
                    }
                }
            }
        }
        catch { }
        finally
        {
            SetupDiDestroyDeviceInfoList(devInfoSet);
        }

        return removed;
    }

    private static string GetDeviceProperty(IntPtr devInfoSet, ref SP_DEVINFO_DATA devInfo, uint property)
    {
        byte[] buf = new byte[512];
        if (!SetupDiGetDeviceRegistryPropertyW(devInfoSet, ref devInfo, property, out _, buf, (uint)buf.Length, out uint reqSize))
            return "";

        int len = (int)Math.Min(reqSize, (uint)buf.Length);
        return len <= 0 ? "" : Encoding.Unicode.GetString(buf, 0, len).TrimEnd('\0');
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVINFO_DATA
    {
        public uint cbSize;
        public Guid ClassGuid;
        public uint DevInst;
        public IntPtr Reserved;
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr SetupDiGetClassDevsW(ref Guid ClassGuid, string? Enumerator, IntPtr hwndParent, uint Flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInfo(IntPtr DeviceInfoSet, uint MemberIndex, ref SP_DEVINFO_DATA DeviceInfoData);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetupDiGetDeviceRegistryPropertyW(
        IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, uint Property,
        out uint PropertyRegDataType, byte[]? PropertyBuffer, uint PropertyBufferSize, out uint RequiredSize);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiRemoveDevice(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

    [DllImport("cfgmgr32.dll")]
    private static extern uint CM_Get_DevNode_Status(out uint pulStatus, out uint pulProblemNumber, uint dnDevInst, uint ulFlags);
}

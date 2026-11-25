using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using Q99.Models;

namespace Q99.UI.Services;

public sealed class TrayIconService : IDisposable
{
    private const uint WM_APP = 0x8000;
    private const uint WM_TRAYICON = WM_APP + 1;
    private const int WM_LBUTTONUP = 0x0202;
    private const int WM_LBUTTONDBLCLK = 0x0203;
    private const int WM_RBUTTONUP = 0x0205;

    private const uint NIF_MESSAGE = 0x01;
    private const uint NIF_ICON = 0x02;
    private const uint NIF_TIP = 0x04;
    private const uint NIM_ADD = 0x00;
    private const uint NIM_MODIFY = 0x01;
    private const uint NIM_DELETE = 0x02;
    private const uint TrayIconId = 1001;

    private readonly Window _window;
    private readonly Action _toggleWindow;
    private readonly Action _toggleConnect;
    private readonly Action _exitApp;
    private readonly ContextMenu _menu;
    private readonly MenuItem _statusItem;
    private readonly MenuItem _showHideItem;
    private readonly MenuItem _connectItem;

    private IntPtr _hwnd;
    private IntPtr _hIcon;
    private HwndSource? _hwndSource;
    private uint _wmTaskbarCreated;
    private bool _added;
    private bool _disposed;

    public TrayIconService(
        Window window,
        Action toggleWindow,
        Action toggleConnect,
        Action exitApp)
    {
        _window = window;
        _toggleWindow = toggleWindow;
        _toggleConnect = toggleConnect;
        _exitApp = exitApp;

        _statusItem = new MenuItem { Header = "Status: Disconnected", IsEnabled = false };
        _showHideItem = new MenuItem { Header = "Hide Q99" };
        _showHideItem.Click += (_, _) => _toggleWindow();

        _connectItem = new MenuItem { Header = "Connect" };
        _connectItem.Click += (_, _) => _toggleConnect();

        var exitItem = new MenuItem { Header = "Exit Q99" };
        exitItem.Click += (_, _) => _exitApp();

        _menu = new ContextMenu();
        _menu.Items.Add(_statusItem);
        _menu.Items.Add(new Separator());
        _menu.Items.Add(_showHideItem);
        _menu.Items.Add(_connectItem);
        _menu.Items.Add(new Separator());
        _menu.Items.Add(exitItem);

        _hIcon = LoadTrayIconHandle();
        _wmTaskbarCreated = RegisterWindowMessageW("TaskbarCreated");

        var helper = new WindowInteropHelper(_window);
        if (helper.Handle != IntPtr.Zero)
            AttachHwnd(helper.Handle);
        else
            _window.SourceInitialized += (_, _) => AttachHwnd(new WindowInteropHelper(_window).Handle);
    }

    private void AttachHwnd(IntPtr hwnd)
    {
        if (_disposed || hwnd == IntPtr.Zero || _hwnd != IntPtr.Zero) return;
        _hwnd = hwnd;
        _hwndSource = HwndSource.FromHwnd(_hwnd);
        _hwndSource?.AddHook(WndProc);
        AddOrUpdateTray("Q99 — Disconnected", isAdd: true);
    }

    public void UpdateState(ConnectionState state, string profileTitle)
    {
        if (_disposed) return;

        string statusLabel = state switch
        {
            ConnectionState.Connected => "Connected",
            ConnectionState.Connecting => "Connecting...",
            _ => "Disconnected"
        };

        _statusItem.Header = $"{statusLabel} · {profileTitle}";
        _connectItem.Header = state == ConnectionState.Disconnected ? "Connect" : "Disconnect";
        _showHideItem.Header = _window.IsVisible ? "Hide Q99" : "Show Q99";

        string tip = $"Q99 — {statusLabel}\n{profileTitle}";
        if (tip.Length > 127) tip = tip[..127];

        if (_added)
            AddOrUpdateTray(tip, isAdd: false);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (_disposed) return IntPtr.Zero;

        if (_wmTaskbarCreated != 0 && (uint)msg == _wmTaskbarCreated)
        {
            AddOrUpdateTray("Q99", isAdd: true);
            return IntPtr.Zero;
        }

        if ((uint)msg == WM_TRAYICON)
        {
            int mouseMsg = lParam.ToInt32() & 0xFFFF;
            if (mouseMsg is WM_LBUTTONUP or WM_LBUTTONDBLCLK)
            {
                _toggleWindow();
                _showHideItem.Header = _window.IsVisible ? "Hide Q99" : "Show Q99";
                handled = true;
            }
            else if (mouseMsg == WM_RBUTTONUP)
            {
                _showHideItem.Header = _window.IsVisible ? "Hide Q99" : "Show Q99";
                SetForegroundWindow(_hwnd);
                _menu.Placement = PlacementMode.MousePoint;
                _menu.IsOpen = true;
                handled = true;
            }
        }

        return IntPtr.Zero;
    }

    private void AddOrUpdateTray(string tip, bool isAdd)
    {
        if (_hwnd == IntPtr.Zero) return;

        var nid = new NOTIFYICONDATAW
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
            hWnd = _hwnd,
            uID = TrayIconId,
            uFlags = NIF_MESSAGE | NIF_TIP | (_hIcon != IntPtr.Zero ? NIF_ICON : 0u),
            uCallbackMessage = WM_TRAYICON,
            hIcon = _hIcon,
            szTip = tip,
            szInfo = "",
            szInfoTitle = ""
        };

        if (Shell_NotifyIconW(isAdd ? NIM_ADD : NIM_MODIFY, ref nid))
            _added = true;
    }

    private static IntPtr LoadTrayIconHandle()
    {
        // 1) تلاش برای خواندن q99.ico از منابع WPF (مطمئن‌ترین روش در Portable و Lite)
        try
        {
            var streamInfo = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/q99.ico"));
            if (streamInfo?.Stream != null)
            {
                using var ms = new MemoryStream();
                streamInfo.Stream.CopyTo(ms);
                byte[] ico = ms.ToArray();
                IntPtr hIcon = CreateHIconFromIcoBytes(ico, 32);
                if (hIcon != IntPtr.Zero)
                    return hIcon;
            }
        }
        catch { }

        // 2) Fallback از آیکون خود فایل اجرایی
        try
        {
            string? exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe))
            {
                var sb = new StringBuilder(exe, 260);
                ushort idx = 0;
                return ExtractAssociatedIconW(IntPtr.Zero, sb, ref idx);
            }
        }
        catch { }

        return IntPtr.Zero;
    }

    private static IntPtr CreateHIconFromIcoBytes(byte[] ico, int targetSize)
    {
        if (ico.Length < 22) return IntPtr.Zero;
        ushort count = BitConverter.ToUInt16(ico, 4);
        if (count == 0 || ico.Length < 6 + count * 16) return IntPtr.Zero;

        int bestIdx = 0;
        int bestDiff = int.MaxValue;
        for (int i = 0; i < count; i++)
        {
            int off = 6 + i * 16;
            int w = ico[off] == 0 ? 256 : ico[off];
            int diff = Math.Abs(w - targetSize);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                bestIdx = i;
            }
        }

        int entryOff = 6 + bestIdx * 16;
        int size = BitConverter.ToInt32(ico, entryOff + 8);
        int imgOffset = BitConverter.ToInt32(ico, entryOff + 12);
        if (size <= 0 || imgOffset < 0 || imgOffset + size > ico.Length)
            return IntPtr.Zero;

        IntPtr buf = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.Copy(ico, imgOffset, buf, size);
            return CreateIconFromResourceEx(buf, (uint)size, true, 0x00030000, targetSize, targetSize, 0);
        }
        finally
        {
            Marshal.FreeHGlobal(buf);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _hwndSource?.RemoveHook(WndProc);
        _hwndSource = null;

        if (_added && _hwnd != IntPtr.Zero)
        {
            var nid = new NOTIFYICONDATAW
            {
                cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
                hWnd = _hwnd,
                uID = TrayIconId,
                szTip = "",
                szInfo = "",
                szInfoTitle = ""
            };
            Shell_NotifyIconW(NIM_DELETE, ref nid);
            _added = false;
        }

        if (_hIcon != IntPtr.Zero)
        {
            DestroyIcon(_hIcon);
            _hIcon = IntPtr.Zero;
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATAW
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
        public uint dwState;
        public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;
        public uint uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIconW(uint dwMessage, ref NOTIFYICONDATAW lpData);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr ExtractAssociatedIconW(IntPtr hInst, StringBuilder lpIconPath, ref ushort lpiIcon);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessageW(string lpString);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CreateIconFromResourceEx(
        IntPtr pbIconBits, uint cbIconBits, bool fIcon, uint dwVersion,
        int cxDesired, int cyDesired, uint uFlags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}

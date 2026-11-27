using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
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

    private readonly IntPtr _iconDisconnected;
    private readonly IntPtr _iconConnecting;
    private readonly IntPtr _iconConnected;
    private readonly IntPtr _iconReconnecting;

    private IntPtr _hwnd;
    private IntPtr _currentIcon;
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

        // ۴ آیکون مجزا برای ۴ وضعیت:
        // Disconnected = کمرنگ | Connecting = قهوه‌ای | Connected = پررنگ آبی | Reconnecting = بنفش
        _iconDisconnected = RenderTrayStateIcon("#1E293B", "#334155", "#64748B", 0.62);
        _iconConnecting   = RenderTrayStateIcon("#451A03", "#78350F", "#D97706", 1.0);
        _iconConnected    = RenderTrayStateIcon("#0F172A", "#1E3A8A", "#38BDF8", 1.0);
        _iconReconnecting = RenderTrayStateIcon("#2E1065", "#581C87", "#C084FC", 1.0);
        _currentIcon = _iconDisconnected;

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

        string statusLabel;
        switch (state)
        {
            case ConnectionState.Connected:
                statusLabel = "Connected";
                _currentIcon = _iconConnected;
                break;
            case ConnectionState.Connecting:
                statusLabel = "Connecting...";
                _currentIcon = _iconConnecting;
                break;
            case ConnectionState.Reconnecting:
                statusLabel = "Reconnecting...";
                _currentIcon = _iconReconnecting;
                break;
            default:
                statusLabel = "Disconnected";
                _currentIcon = _iconDisconnected;
                break;
        }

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
            uFlags = NIF_MESSAGE | NIF_TIP | (_currentIcon != IntPtr.Zero ? NIF_ICON : 0u),
            uCallbackMessage = WM_TRAYICON,
            hIcon = _currentIcon,
            szTip = tip,
            szInfo = "",
            szInfoTitle = ""
        };

        if (Shell_NotifyIconW(isAdd ? NIM_ADD : NIM_MODIFY, ref nid))
            _added = true;
    }

    private static IntPtr RenderTrayStateIcon(string bgStartHex, string bgEndHex, string qHex, double opacity)
    {
        const int size = 32;
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.PushOpacity(opacity);

            var bgBrush = new LinearGradientBrush(
                (Color)ColorConverter.ConvertFromString(bgStartHex),
                (Color)ColorConverter.ConvertFromString(bgEndHex),
                45);
            bgBrush.Freeze();

            dc.DrawRoundedRectangle(bgBrush, null, new Rect(2, 2, size - 4, size - 4), 7, 7);

            var qBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(qHex));
            qBrush.Freeze();
            var pen = new Pen(qBrush, 3.6)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            pen.Freeze();

            dc.DrawEllipse(null, pen, new Point(15.2, 15.2), 7.2, 7.2);
            dc.DrawLine(pen, new Point(18.0, 18.0), new Point(24.2, 24.2));

            dc.Pop();
        }

        var rtb = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(visual);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));

        using var ms = new MemoryStream();
        encoder.Save(ms);
        byte[] pngBytes = ms.ToArray();

        IntPtr buf = Marshal.AllocHGlobal(pngBytes.Length);
        try
        {
            Marshal.Copy(pngBytes, 0, buf, pngBytes.Length);
            return CreateIconFromResourceEx(buf, (uint)pngBytes.Length, true, 0x00030000, size, size, 0);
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

        DestroyIconSafe(_iconDisconnected);
        DestroyIconSafe(_iconConnecting);
        DestroyIconSafe(_iconConnected);
        DestroyIconSafe(_iconReconnecting);
        _currentIcon = IntPtr.Zero;
    }

    private static void DestroyIconSafe(IntPtr hIcon)
    {
        if (hIcon != IntPtr.Zero)
            DestroyIcon(hIcon);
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

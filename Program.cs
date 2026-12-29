using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Win11ThemeToggle
{
    internal static class NativeMethods
    {
        public static readonly IntPtr HWND_BROADCAST = new IntPtr(0xFFFF);
        public const int WM_SETTINGCHANGE = 0x001A;
        public const uint SMTO_ABORTIFHUNG = 0x0002;
        public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr dpiFlag);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetProcessDPIAware();

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr SendMessageTimeout(
            IntPtr hWnd,
            int Msg,
            UIntPtr wParam,
            string lParam,
            uint fuFlags,
            uint uTimeout,
            out UIntPtr lpdwResult);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int RegisterWindowMessage(string message);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        public static void EnableDpiAwareness()
        {
            try
            {
                if (SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2))
                    return;
            }
            catch
            {
            }

            try
            {
                SetProcessDPIAware();
            }
            catch
            {
            }
        }
    }

    internal static class ThemeManager
    {
        private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRunName = "Win11ThemeToggle";

        public static bool IsLightMode()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(PersonalizeKey, false))
                {
                    if (key != null)
                    {
                        object appVal = key.GetValue("AppsUseLightTheme");
                        if (appVal is int)
                            return ((int)appVal) != 0;

                        object sysVal = key.GetValue("SystemUsesLightTheme");
                        if (sysVal is int)
                            return ((int)sysVal) != 0;
                    }
                }
            }
            catch
            {
            }
            return true;
        }

        public static void SetTheme(bool lightMode)
        {
            int val = lightMode ? 1 : 0;
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(PersonalizeKey))
            {
                if (key != null)
                {
                    key.SetValue("AppsUseLightTheme", val, RegistryValueKind.DWord);
                    key.SetValue("SystemUsesLightTheme", val, RegistryValueKind.DWord);
                }
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                UIntPtr result;
                NativeMethods.SendMessageTimeout(
                    NativeMethods.HWND_BROADCAST,
                    NativeMethods.WM_SETTINGCHANGE,
                    UIntPtr.Zero,
                    "ImmersiveColorSet",
                    NativeMethods.SMTO_ABORTIFHUNG,
                    1500,
                    out result);
            });
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue(AppRunName);
                        return val != null && !string.IsNullOrEmpty(val.ToString());
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        public static void SetAutoStart(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (key == null) return;
                    if (enabled)
                    {
                        key.SetValue(AppRunName, "\"" + Application.ExecutablePath + "\"", RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(AppRunName, false);
                    }
                }
            }
            catch
            {
            }
        }
    }

    internal static class TrayIconFactory
    {
        public static Icon Create(bool isLightMode)
        {
            int size = Math.Max(32, SystemInformation.SmallIconSize.Width * 2);
            using (Bitmap bmp = new Bitmap(size, size))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                float cx = size / 2f;
                float cy = size / 2f;
                float r = size * 0.42f;

                if (isLightMode)
                {
                    // Crisp deep-amber sun for strong visibility on a light Windows 11 taskbar
                    DrawSun(g, cx, cy, r, Color.FromArgb(255, 217, 119, 6), Math.Max(2.2f, size * 0.085f));
                }
                else
                {
                    // Clean bright crescent moon for strong visibility on a dark Windows 11 taskbar
                    DrawMoon(g, cx, cy, r, Color.FromArgb(255, 236, 240, 248));
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        private static void DrawSun(Graphics g, float cx, float cy, float radius, Color color, float strokeWidth)
        {
            float coreR = radius * 0.48f;
            float rayInner = radius * 0.72f;
            float rayOuter = radius * 1.02f;

            using (SolidBrush brush = new SolidBrush(color))
            {
                g.FillEllipse(brush, cx - coreR, cy - coreR, coreR * 2f, coreR * 2f);
            }

            using (Pen pen = new Pen(color, strokeWidth))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                for (int i = 0; i < 8; i++)
                {
                    double angle = i * Math.PI / 4.0;
                    float cos = (float)Math.Cos(angle);
                    float sin = (float)Math.Sin(angle);
                    g.DrawLine(
                        pen,
                        cx + cos * rayInner,
                        cy + sin * rayInner,
                        cx + cos * rayOuter,
                        cy + sin * rayOuter);
                }
            }
        }

        private static void DrawMoon(Graphics g, float cx, float cy, float radius, Color color)
        {
            float outerR = radius * 0.88f;
            float cutoutR = radius * 0.78f;
            float offsetX = radius * 0.42f;
            float offsetY = -radius * 0.24f;

            using (GraphicsPath outerPath = new GraphicsPath())
            using (GraphicsPath cutoutPath = new GraphicsPath())
            {
                outerPath.AddEllipse(cx - outerR, cy - outerR, outerR * 2f, outerR * 2f);
                cutoutPath.AddEllipse(cx + offsetX - cutoutR, cy + offsetY - cutoutR, cutoutR * 2f, cutoutR * 2f);

                using (Region region = new Region(outerPath))
                {
                    region.Exclude(cutoutPath);
                    using (SolidBrush brush = new SolidBrush(color))
                    {
                        g.FillRegion(brush, region);
                    }
                }
            }

            float sx = cx + radius * 0.56f;
            float sy = cy - radius * 0.48f;
            float sr = radius * 0.20f;
            PointF[] star = new PointF[]
            {
                new PointF(sx, sy - sr),
                new PointF(sx + sr * 0.35f, sy - sr * 0.35f),
                new PointF(sx + sr, sy),
                new PointF(sx + sr * 0.35f, sy + sr * 0.35f),
                new PointF(sx, sy + sr),
                new PointF(sx - sr * 0.35f, sy + sr * 0.35f),
                new PointF(sx - sr, sy),
                new PointF(sx - sr * 0.35f, sy - sr * 0.35f)
            };
            using (SolidBrush starBrush = new SolidBrush(color))
            {
                g.FillPolygon(starBrush, star);
            }
        }
    }

    internal sealed class MessageWindow : NativeWindow, IDisposable
    {
        private readonly int _toggleMessage;
        private readonly Action _onExternalThemeChange;
        private readonly Action _onExternalToggleRequest;

        public MessageWindow(int toggleMessage, Action onExternalThemeChange, Action onExternalToggleRequest)
        {
            _toggleMessage = toggleMessage;
            _onExternalThemeChange = onExternalThemeChange;
            _onExternalToggleRequest = onExternalToggleRequest;
            CreateHandle(new CreateParams());
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == _toggleMessage)
            {
                if (_onExternalToggleRequest != null)
                    _onExternalToggleRequest();
                return;
            }

            if (m.Msg == NativeMethods.WM_SETTINGCHANGE)
            {
                if (_onExternalThemeChange != null)
                    _onExternalThemeChange();
            }

            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero)
                DestroyHandle();
        }
    }

    internal sealed class TrayAppContext : ApplicationContext
    {
        private readonly NotifyIcon _trayIcon;
        private readonly ContextMenuStrip _trayMenu;
        private readonly ToolStripMenuItem _menuToggle;
        private readonly ToolStripMenuItem _menuAutoStart;
        private readonly MessageWindow _messageWindow;

        private bool _isLightMode;
        private bool _autoStart;
        private int _lastToggleTick;

        public TrayAppContext(int toggleMessage)
        {
            _isLightMode = ThemeManager.IsLightMode();
            _autoStart = ThemeManager.IsAutoStartEnabled();

            _trayMenu = new ContextMenuStrip();
            _menuToggle = new ToolStripMenuItem("", null, delegate { ToggleTheme(); });
            _menuToggle.Font = new Font(_menuToggle.Font, FontStyle.Bold);

            _menuAutoStart = new ToolStripMenuItem("Start with Windows", null, delegate { ToggleAutoStart(); });
            ToolStripMenuItem menuExit = new ToolStripMenuItem("Exit", null, delegate { ExitApp(); });

            _trayMenu.Items.Add(_menuToggle);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(_menuAutoStart);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(menuExit);

            _trayIcon = new NotifyIcon();
            _trayIcon.ContextMenuStrip = _trayMenu;
            _trayIcon.MouseClick += OnTrayMouseClick;
            _trayIcon.Visible = true;

            _messageWindow = new MessageWindow(
                toggleMessage,
                RefreshThemeFromSystem,
                ToggleTheme);

            SyncTrayState();
        }

        private void OnTrayMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Middle)
            {
                ToggleTheme();
            }
        }

        private void ToggleTheme()
        {
            // Prevent accidental rapid double-click bouncing
            int now = Environment.TickCount;
            if (unchecked(now - _lastToggleTick) < 250)
                return;
            _lastToggleTick = now;

            _isLightMode = !_isLightMode;
            ThemeManager.SetTheme(_isLightMode);
            SyncTrayState();
        }

        private void RefreshThemeFromSystem()
        {
            bool current = ThemeManager.IsLightMode();
            if (current != _isLightMode)
            {
                _isLightMode = current;
                SyncTrayState();
            }
        }

        private void ToggleAutoStart()
        {
            _autoStart = !_autoStart;
            ThemeManager.SetAutoStart(_autoStart);
            SyncTrayState();
        }

        private void SyncTrayState()
        {
            Icon oldIcon = _trayIcon.Icon;
            _trayIcon.Icon = TrayIconFactory.Create(_isLightMode);
            if (oldIcon != null)
            {
                oldIcon.Dispose();
            }

            _trayIcon.Text = _isLightMode
                ? "Light Mode (Click to switch to Dark)"
                : "Dark Mode (Click to switch to Light)";

            _menuToggle.Text = _isLightMode ? "Switch to Dark Mode" : "Switch to Light Mode";
            _menuAutoStart.Checked = _autoStart;
            ApplyMenuTheme();
        }

        private void ApplyMenuTheme()
        {
            bool dark = !_isLightMode;
            _trayMenu.Renderer = new AdaptiveMenuRenderer(dark);
            Color fg = dark ? Color.FromArgb(242, 242, 246) : Color.FromArgb(24, 26, 32);
            Color bg = dark ? Color.FromArgb(34, 34, 40) : Color.FromArgb(252, 252, 254);
            _trayMenu.BackColor = bg;
            _trayMenu.ForeColor = fg;
            foreach (ToolStripItem item in _trayMenu.Items)
            {
                item.ForeColor = fg;
                item.BackColor = bg;
            }
        }

        private void ExitApp()
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _trayMenu.Dispose();
            _messageWindow.Dispose();
            ExitThread();
        }
    }

    internal sealed class AdaptiveMenuColorTable : ProfessionalColorTable
    {
        private readonly bool _dark;
        public AdaptiveMenuColorTable(bool dark) { _dark = dark; }

        public override Color ToolStripDropDownBackground { get { return _dark ? Color.FromArgb(34, 34, 40) : Color.FromArgb(252, 252, 254); } }
        public override Color ImageMarginGradientBegin { get { return ToolStripDropDownBackground; } }
        public override Color ImageMarginGradientMiddle { get { return ToolStripDropDownBackground; } }
        public override Color ImageMarginGradientEnd { get { return ToolStripDropDownBackground; } }
        public override Color MenuBorder { get { return _dark ? Color.FromArgb(64, 64, 74) : Color.FromArgb(210, 214, 222); } }
        public override Color MenuItemBorder { get { return _dark ? Color.FromArgb(66, 66, 78) : Color.FromArgb(204, 214, 228); } }
        public override Color MenuItemSelected { get { return _dark ? Color.FromArgb(52, 52, 62) : Color.FromArgb(234, 240, 248); } }
        public override Color MenuItemSelectedGradientBegin { get { return MenuItemSelected; } }
        public override Color MenuItemSelectedGradientEnd { get { return MenuItemSelected; } }
        public override Color SeparatorDark { get { return _dark ? Color.FromArgb(60, 60, 70) : Color.FromArgb(224, 228, 236); } }
        public override Color SeparatorLight { get { return SeparatorDark; } }
        public override Color CheckBackground { get { return _dark ? Color.FromArgb(46, 96, 205, 255) : Color.FromArgb(36, 0, 103, 192); } }
        public override Color CheckSelectedBackground { get { return CheckBackground; } }
    }

    internal sealed class AdaptiveMenuRenderer : ToolStripProfessionalRenderer
    {
        public AdaptiveMenuRenderer(bool dark) : base(new AdaptiveMenuColorTable(dark))
        {
            RoundedEdges = false;
        }
    }

    internal static class Program
    {
        private const string MutexName = "Local\\Win11ThemeToggle_SingleInstance_Mutex";

        [STAThread]
        private static void Main()
        {
            NativeMethods.EnableDpiAwareness();

            int toggleMessage = NativeMethods.RegisterWindowMessage("Win11ThemeToggle_InstantToggle");

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    // If already running, launching the exe again toggles the theme immediately.
                    NativeMethods.PostMessage(NativeMethods.HWND_BROADCAST, toggleMessage, IntPtr.Zero, IntPtr.Zero);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayAppContext(toggleMessage));
            }
        }
    }
}

using System;
using System.Windows;
using System.Windows.Interop;
using WuwaIdle.Interop;
using WuwaIdle.Models;
using WuwaIdle.Services;
using Forms = System.Windows.Forms;

namespace WuwaIdle;

public partial class App : Application
{
    private const int HotKeyId = 0x5757;                       // 任意唯一 ID
    private const uint HotKeyVirtualKey = 0x46;                 // F
    private const uint HotKeyModifiers = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT;

    private ConfigStore _configStore = null!;
    private AppConfig _config = null!;
    private ActivityMonitor _activity = null!;
    private IdleEngine _engine = null!;
    private MainWindow _mainWindow = null!;
    private Forms.NotifyIcon _tray = null!;
    private HwndSource? _hotKeySource;
    private bool _hotKeyRegistered;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 关掉主窗口时程序不退出，交给托盘控制
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _configStore = new ConfigStore();
        _config = _configStore.Load();

        _activity = new ActivityMonitor();
        _activity.Start();

        _engine = new IdleEngine(_activity, new InputSimulator(), _config);

        SetupTray();
        SetupHotKey();

        _mainWindow = new MainWindow(_engine, _configStore, _config);
        _mainWindow.Show();

        if (!_hotKeyRegistered)
        {
            _mainWindow.AppendSystemLog(
                "全局热键 Ctrl+Alt+F 注册失败（可能已被其他程序占用）。请改用界面按钮或托盘菜单。");
        }
    }

    private void SetupTray()
    {
        var menu = new Forms.ContextMenuStrip();

        var showItem = new Forms.ToolStripMenuItem("显示窗口", null, (_, _) => ShowMainWindow());
        var toggleItem = new Forms.ToolStripMenuItem("开始 / 停止  (Ctrl+Alt+F)", null, (_, _) => _engine.Toggle());
        var exitItem = new Forms.ToolStripMenuItem("退出", null, (_, _) => ExitApplication());

        menu.Items.Add(showItem);
        menu.Items.Add(toggleItem);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(exitItem);

        _tray = new Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "WuwaIdle · 鸣潮挂机助手",
            Visible = true,
            ContextMenuStrip = menu
        };

        _tray.DoubleClick += (_, _) => ShowMainWindow();
    }

    private void SetupHotKey()
    {
        var parameters = new HwndSourceParameters("WuwaIdleHotKey")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0
        };

        _hotKeySource = new HwndSource(parameters);
        _hotKeySource.AddHook(HotKeyWndProc);

        _hotKeyRegistered = NativeMethods.RegisterHotKey(
            _hotKeySource.Handle, HotKeyId, HotKeyModifiers, HotKeyVirtualKey);
    }

    private IntPtr HotKeyWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == HotKeyId)
        {
            _engine.Toggle();
            handled = true;
        }

        return IntPtr.Zero;
    }

    private void ShowMainWindow()
    {
        if (!_mainWindow.IsVisible)
            _mainWindow.Show();

        if (_mainWindow.WindowState == WindowState.Minimized)
            _mainWindow.WindowState = WindowState.Normal;

        _mainWindow.Activate();
    }

    private void ExitApplication()
    {
        _mainWindow.AllowClose = true;
        _mainWindow.Close();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _engine?.Dispose();
        _activity?.Dispose();

        if (_hotKeySource is not null)
        {
            NativeMethods.UnregisterHotKey(_hotKeySource.Handle, HotKeyId);
            _hotKeySource.Dispose();
        }

        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }

        base.OnExit(e);
    }
}

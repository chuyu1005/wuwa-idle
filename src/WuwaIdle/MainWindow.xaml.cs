using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using WuwaIdle.Models;
using WuwaIdle.Services;

namespace WuwaIdle;

public partial class MainWindow : Window
{
    private static readonly SolidColorBrush RunningBrush = new(Color.FromRgb(0x22, 0xC5, 0x5E));
    private static readonly SolidColorBrush WaitingBrush = new(Color.FromRgb(0xF0, 0xB4, 0x29));
    private static readonly SolidColorBrush StoppedBrush = new(Color.FromRgb(0x8A, 0x93, 0xA6));

    private readonly IdleEngine _engine;
    private readonly ConfigStore _store;
    private readonly AppConfig _config;
    private readonly DispatcherTimer _timer;
    private int _lastLoggedCount;

    /// <summary>由 App 在退出流程中置为 true，允许真正关闭窗口。</summary>
    public bool AllowClose { get; set; }

    public MainWindow(IdleEngine engine, ConfigStore store, AppConfig config)
    {
        InitializeComponent();

        _engine = engine;
        _store = store;
        _config = config;

        LoadConfigToUi();

        _engine.Sent += OnSent;
        _engine.StateChanged += OnStateChanged;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _timer.Tick += (_, _) => UpdateCounters();
        _timer.Start();

        UpdateCounters();
        UpdateStatus(_engine.State);
        Log("就绪。请先启动 Wuwa Tappo 并登录，再点击「开始」。");
    }

    // ---------- 配置 <-> 界面 ----------

    private void LoadConfigToUi()
    {
        MinIntervalBox.Text = _config.MinIntervalMs.ToString();
        MaxIntervalBox.Text = _config.MaxIntervalMs.ToString();
        PauseBox.Text = _config.PauseAfterUserInputSeconds.ToString();
        TargetBox.Text = _config.SessionTarget.ToString();
        AutoStartCheck.IsChecked = _config.AutoStart;

        foreach (var item in KeyBox.Items)
        {
            if (item is ComboBoxItem cbi
                && cbi.Tag is string tag
                && ushort.TryParse(tag, out ushort value)
                && value == _config.VirtualKey)
            {
                KeyBox.SelectedItem = cbi;
                return;
            }
        }

        KeyBox.SelectedIndex = 0;
    }

    private bool TryApplyUiToConfig()
    {
        if (!int.TryParse(MinIntervalBox.Text, out int min) ||
            !int.TryParse(MaxIntervalBox.Text, out int max) ||
            !int.TryParse(PauseBox.Text, out int pause) ||
            !int.TryParse(TargetBox.Text, out int target))
        {
            Log("配置有误：请确认各字段都是数字。");
            return false;
        }

        if (max <= min)
        {
            Log("配置有误：最大间隔必须大于最小间隔。");
            return false;
        }

        ushort virtualKey = 0x87;
        if (KeyBox.SelectedItem is ComboBoxItem selected
            && selected.Tag is string tag
            && ushort.TryParse(tag, out ushort parsed))
        {
            virtualKey = parsed;
        }

        _config.VirtualKey = virtualKey;
        _config.MinIntervalMs = Math.Max(50, min);
        _config.MaxIntervalMs = Math.Max(_config.MinIntervalMs + 1, max);
        _config.PauseAfterUserInputSeconds = Math.Max(0, pause);
        _config.SessionTarget = Math.Max(0, target);
        _config.AutoStart = AutoStartCheck.IsChecked == true;

        return true;
    }

    // ---------- 交互 ----------

    private void ToggleButton_Click(object sender, RoutedEventArgs e)
    {
        if (_engine.IsRunning)
        {
            _engine.Stop();
            return;
        }

        if (!TryApplyUiToConfig())
            return;

        _store.Save(_config);
        _engine.Config = _config;
        _engine.Start();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryApplyUiToConfig())
            return;

        _store.Save(_config);
        _engine.Config = _config;

        string? exePath = Environment.ProcessPath;
        if (!string.IsNullOrEmpty(exePath))
            AutoStart.Apply(_config.AutoStart, exePath);

        Log($"配置已保存到 {_store.FilePath}");
    }

    // ---------- 引擎事件 ----------

    private void OnSent(int sent)
    {
        // 该回调在后台线程触发，必须切回 UI 线程
        Dispatcher.BeginInvoke(() =>
        {
            if (sent <= 3 || sent - _lastLoggedCount >= 25)
            {
                _lastLoggedCount = sent;
                Log($"已发送 {sent} 次");
            }
        });
    }

    private void OnStateChanged(EngineState state)
    {
        Dispatcher.BeginInvoke(() =>
        {
            UpdateStatus(state);

            if (state == EngineState.Running && _lastLoggedCount != 0)
                _lastLoggedCount = 0;

            if (state == EngineState.Stopped)
                Log("已停止。");
        });
    }

    private void UpdateStatus(EngineState state)
    {
        switch (state)
        {
            case EngineState.Running:
                StatusText.Text = "运行中";
                StatusText.Foreground = RunningBrush;
                ToggleButton.Content = "停止  (Ctrl+Alt+F)";
                break;

            case EngineState.WaitingForUser:
                StatusText.Text = "检测到操作，暂停中";
                StatusText.Foreground = WaitingBrush;
                ToggleButton.Content = "停止  (Ctrl+Alt+F)";
                break;

            default:
                StatusText.Text = "已停止";
                StatusText.Foreground = StoppedBrush;
                ToggleButton.Content = "开始  (Ctrl+Alt+F)";
                break;
        }
    }

    private void UpdateCounters()
    {
        CountText.Text = $"{_engine.SentInSession} / {_engine.SentTotal}";
    }

    /// <summary>供 App 在启动阶段写入系统级提示（例如热键注册失败）。</summary>
    public void AppendSystemLog(string message) => Log(message);

    private void Log(string message)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => Log(message));
            return;
        }

        LogBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        LogBox.ScrollToEnd();
    }

    // ---------- 窗口生命周期 ----------

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!AllowClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        _timer.Stop();
        _engine.Sent -= OnSent;
        _engine.StateChanged -= OnStateChanged;

        base.OnClosing(e);
    }
}

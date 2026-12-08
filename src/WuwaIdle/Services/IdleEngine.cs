using System;
using System.Threading;
using System.Threading.Tasks;
using WuwaIdle.Models;

namespace WuwaIdle.Services;

public enum EngineState
{
    Stopped,
    Running,
    WaitingForUser
}

/// <summary>
/// 核心调度器：按随机间隔注入按键，达到目标次数或用户操作时暂停。
///
/// 设计要点：
///   - 间隔随机化（Min ~ Max），避免固定节拍
///   - 检测到真实键鼠输入后让路，避免往用户正在输入的窗口里打字
///   - 达到会话目标后自动停止
/// </summary>
public sealed class IdleEngine : IDisposable
{
    private readonly ActivityMonitor _activity;
    private readonly object _sync = new();

    private CancellationTokenSource? _cts;
    private Task? _loop;
    private int _sentInSession;
    private long _sentTotal;

    public IdleEngine(ActivityMonitor activity, AppConfig config)
    {
        _activity = activity;
        Config = config;
    }

    /// <summary>运行时可直接修改，下一轮循环生效。</summary>
    public AppConfig Config { get; set; }

    public bool IsRunning { get; private set; }

    public EngineState State { get; private set; } = EngineState.Stopped;

    public int SentInSession
    {
        get { lock (_sync) return _sentInSession; }
    }

    public long SentTotal
    {
        get { lock (_sync) return _sentTotal; }
    }

    /// <summary>每成功注入一次触发，参数为本次会话已发次数。</summary>
    public event Action<int>? Sent;

    /// <summary>状态变化时触发。</summary>
    public event Action<EngineState>? StateChanged;

    public void Start()
    {
        lock (_sync)
        {
            if (IsRunning)
                return;

            IsRunning = true;
            _sentInSession = 0;
            _cts = new CancellationTokenSource();
        }

        SetState(EngineState.Running);
        _loop = Task.Run(() => RunAsync(_cts!.Token));
    }

    public void Stop()
    {
        lock (_sync)
        {
            if (!IsRunning)
                return;

            IsRunning = false;
            _cts?.Cancel();
            _cts = null;
        }

        SetState(EngineState.Stopped);
    }

    public void Toggle()
    {
        if (IsRunning)
            Stop();
        else
            Start();
    }

    private async Task RunAsync(CancellationToken token)
    {
        var random = new Random();

        try
        {
            while (!token.IsCancellationRequested)
            {
                AppConfig config = Config;

                // 用户正在操作电脑时让路
                if (_activity.IdleFor < TimeSpan.FromSeconds(config.PauseAfterUserInputSeconds))
                {
                    SetState(EngineState.WaitingForUser);
                    await Task.Delay(300, token).ConfigureAwait(false);
                    continue;
                }

                if (State != EngineState.Running)
                    SetState(EngineState.Running);

                // 达到会话目标
                if (config.SessionTarget > 0 && SentInSession >= config.SessionTarget)
                {
                    Stop();
                    return;
                }

                if (InputSimulator.SendKeyPress(config.VirtualKey))
                {
                    int sent;
                    lock (_sync)
                    {
                        _sentInSession++;
                        _sentTotal++;
                        sent = _sentInSession;
                    }

                    Sent?.Invoke(sent);
                }

                int min = Math.Max(50, config.MinIntervalMs);
                int max = Math.Max(min + 1, config.MaxIntervalMs);
                await Task.Delay(random.Next(min, max), token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // 正常停止
        }
        finally
        {
            if (State != EngineState.Stopped)
                SetState(EngineState.Stopped);
        }
    }

    private void SetState(EngineState state)
    {
        if (State == state)
            return;

        State = state;
        StateChanged?.Invoke(state);
    }

    public void Dispose()
    {
        Stop();
        _cts?.Dispose();
    }
}

using System;
using System.Threading.Tasks;
using WuwaIdle.Models;
using WuwaIdle.Services;
using Xunit;

namespace WuwaIdle.Tests;

public class IdleEngineTests
{
    private static AppConfig FastConfig(int sessionTarget)
    {
        return new AppConfig
        {
            VirtualKey = 0x87,
            MinIntervalMs = 50,
            MaxIntervalMs = 60,
            PauseAfterUserInputSeconds = 0,
            SessionTarget = sessionTarget
        };
    }

    [Fact]
    public async Task StopsAfterReachingSessionTarget()
    {
        var activity = new FakeActivitySource();
        var sender = new RecordingKeySender();
        using var engine = new IdleEngine(activity, sender, FastConfig(5), new FastDelayScheduler());

        engine.Start();
        await WaitUntilAsync(() => !engine.IsRunning, TimeSpan.FromSeconds(5));

        Assert.Equal(5, sender.Count);
        Assert.Equal(5, engine.SentInSession);
        Assert.Equal(5, engine.SentTotal);
        Assert.Equal(EngineState.Stopped, engine.State);
    }

    [Fact]
    public async Task SendsConfiguredVirtualKey()
    {
        var activity = new FakeActivitySource();
        var sender = new RecordingKeySender();
        AppConfig config = FastConfig(3);
        config.VirtualKey = 0x86;

        using var engine = new IdleEngine(activity, sender, config, new FastDelayScheduler());

        engine.Start();
        await WaitUntilAsync(() => !engine.IsRunning, TimeSpan.FromSeconds(5));

        Assert.Equal(3, sender.Sent.Count);
        Assert.All(sender.Sent, key => Assert.Equal(0x86, key));
    }

    [Fact]
    public async Task PausesWhileUserIsActive_AndResumesWhenIdle()
    {
        var activity = new FakeActivitySource { IdleFor = TimeSpan.Zero };
        var sender = new RecordingKeySender();
        AppConfig config = FastConfig(0);
        config.PauseAfterUserInputSeconds = 5;

        using var engine = new IdleEngine(activity, sender, config, new FastDelayScheduler());

        engine.Start();
        await Task.Delay(150);

        Assert.Equal(0, sender.Count);
        Assert.Equal(EngineState.WaitingForUser, engine.State);

        // 模拟用户停止操作
        activity.IdleFor = TimeSpan.FromMinutes(1);
        await WaitUntilAsync(() => sender.Count >= 2, TimeSpan.FromSeconds(5));
        engine.Stop();

        Assert.True(sender.Count >= 2);
        Assert.Equal(EngineState.Stopped, engine.State);
    }

    [Fact]
    public void StartAndStop_ToggleRunningState()
    {
        var sender = new RecordingKeySender();
        using var engine = new IdleEngine(
            new FakeActivitySource(), sender, FastConfig(0), new FastDelayScheduler());

        Assert.False(engine.IsRunning);

        engine.Start();
        Assert.True(engine.IsRunning);

        engine.Start(); // 重复调用应无副作用
        Assert.True(engine.IsRunning);

        engine.Stop();
        Assert.False(engine.IsRunning);
        Assert.Equal(EngineState.Stopped, engine.State);
    }

    [Fact]
    public async Task Stop_HaltsFurtherSending()
    {
        var sender = new RecordingKeySender();
        using var engine = new IdleEngine(
            new FakeActivitySource(), sender, FastConfig(0), new FastDelayScheduler());

        engine.Start();
        await WaitUntilAsync(() => sender.Count >= 3, TimeSpan.FromSeconds(5));

        engine.Stop();
        int countAtStop = sender.Count;

        await Task.Delay(100);

        Assert.Equal(countAtStop, sender.Count);
    }

    private static async Task WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
    {
        DateTime deadline = DateTime.UtcNow + timeout;

        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("等待条件超时：" + nameof(condition));

            await Task.Delay(10);
        }
    }
}

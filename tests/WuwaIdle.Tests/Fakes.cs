using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using WuwaIdle.Services;

namespace WuwaIdle.Tests;

/// <summary>可控的“用户输入”来源。</summary>
internal sealed class FakeActivitySource : IActivitySource
{
    public TimeSpan IdleFor { get; set; } = TimeSpan.FromMinutes(1);
}

/// <summary>记录所有发送过的虚拟键码，不触碰任何 Win32 API。</summary>
internal sealed class RecordingKeySender : IKeySender
{
    private readonly List<ushort> _sent = new();
    private readonly object _sync = new();

    public bool Result { get; set; } = true;

    public int Count
    {
        get { lock (_sync) return _sent.Count; }
    }

    public IReadOnlyList<ushort> Sent
    {
        get { lock (_sync) return _sent.ToArray(); }
    }

    public bool SendKeyPress(ushort virtualKey)
    {
        lock (_sync) _sent.Add(virtualKey);
        return Result;
    }
}

/// <summary>把延时压缩到 1ms，让调度测试在毫秒级完成。</summary>
internal sealed class FastDelayScheduler : IDelayScheduler
{
    public Task DelayAsync(int milliseconds, CancellationToken token)
        => Task.Delay(1, token);
}

using System.Threading;
using System.Threading.Tasks;

namespace WuwaIdle.Services;

/// <summary>
/// 延时抽象。生产环境用真实计时器，测试中用立即返回的假实现，
/// 这样调度逻辑可以在毫秒级跑完，而不必真的等几秒。
/// </summary>
public interface IDelayScheduler
{
    Task DelayAsync(int milliseconds, CancellationToken token);
}

public sealed class RealDelayScheduler : IDelayScheduler
{
    public Task DelayAsync(int milliseconds, CancellationToken token)
        => Task.Delay(milliseconds, token);
}

using System;

namespace WuwaIdle.Services;

/// <summary>
/// 调度决策的纯函数集合：不含任何状态和 I/O，便于单元测试。
/// </summary>
public static class Schedule
{
    /// <summary>两次按键之间的随机间隔，结果落在 [min, max) 内。</summary>
    public static int NextIntervalMs(int min, int max, Random random)
    {
        ArgumentNullException.ThrowIfNull(random);

        min = Math.Max(50, min);
        max = Math.Max(min + 1, max);

        return random.Next(min, max);
    }

    /// <summary>用户最近有真实输入时应当暂停。</summary>
    public static bool ShouldPause(TimeSpan idleFor, int pauseAfterUserInputSeconds)
    {
        TimeSpan threshold = TimeSpan.FromSeconds(Math.Max(0, pauseAfterUserInputSeconds));
        return idleFor < threshold;
    }

    /// <summary>是否已达到会话目标。目标 &lt;= 0 表示不限。</summary>
    public static bool IsSessionComplete(int sentInSession, int sessionTarget)
    {
        return sessionTarget > 0 && sentInSession >= sessionTarget;
    }
}

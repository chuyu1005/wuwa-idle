using System;
using WuwaIdle.Services;
using Xunit;

namespace WuwaIdle.Tests;

public class ScheduleTests
{
    [Theory]
    [InlineData(0, 5, true)]
    [InlineData(4, 5, true)]
    [InlineData(5, 5, false)]
    [InlineData(30, 5, false)]
    public void ShouldPause_ComparesIdleTimeWithThreshold(int idleSeconds, int pauseSeconds, bool expected)
    {
        Assert.Equal(expected, Schedule.ShouldPause(TimeSpan.FromSeconds(idleSeconds), pauseSeconds));
    }

    [Fact]
    public void ShouldPause_NegativeThreshold_NeverPauses()
    {
        Assert.False(Schedule.ShouldPause(TimeSpan.Zero, -3));
    }

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(5, 0, false)]
    [InlineData(4, 5, false)]
    [InlineData(5, 5, true)]
    [InlineData(6, 5, true)]
    public void IsSessionComplete_OnlyWhenTargetIsPositiveAndReached(int sent, int target, bool expected)
    {
        Assert.Equal(expected, Schedule.IsSessionComplete(sent, target));
    }

    [Fact]
    public void NextIntervalMs_StaysWithinRange()
    {
        var random = new Random(12345);

        for (int i = 0; i < 2000; i++)
        {
            int value = Schedule.NextIntervalMs(800, 1500, random);
            Assert.InRange(value, 800, 1499);
        }
    }

    [Fact]
    public void NextIntervalMs_EnforcesMinimumFloor()
    {
        // 低于 50ms 的下限会被抬到 50
        Assert.Equal(50, Schedule.NextIntervalMs(1, 10, new Random(1)));
    }

    [Fact]
    public void NextIntervalMs_HandlesInvertedRange()
    {
        // max <= min 时退化为 min，而不是抛异常
        Assert.Equal(1000, Schedule.NextIntervalMs(1000, 500, new Random(1)));
    }

    [Fact]
    public void NextIntervalMs_ThrowsOnNullRandom()
    {
        Assert.Throws<ArgumentNullException>(() => Schedule.NextIntervalMs(1, 2, null!));
    }
}

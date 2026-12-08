using System;

namespace WuwaIdle.Services;

/// <summary>真实用户输入的来源抽象（生产环境由全局钩子实现）。</summary>
public interface IActivitySource
{
    /// <summary>距离上一次真实输入过去了多久。</summary>
    TimeSpan IdleFor { get; }
}

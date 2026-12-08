namespace WuwaIdle.Models;

/// <summary>持久化到 %AppData%\WuwaIdle\config.json 的用户配置。</summary>
public sealed class AppConfig
{
    /// <summary>注入的虚拟键码，默认 F24 (0x87)。</summary>
    public ushort VirtualKey { get; set; } = 0x87;

    /// <summary>两次按键之间的最小间隔（毫秒）。</summary>
    public int MinIntervalMs { get; set; } = 800;

    /// <summary>两次按键之间的最大间隔（毫秒）。</summary>
    public int MaxIntervalMs { get; set; } = 1500;

    /// <summary>
    /// 检测到真实输入后，暂停多少秒。避免和用户抢键，也让节奏更像真人。
    /// </summary>
    public int PauseAfterUserInputSeconds { get; set; } = 5;

    /// <summary>本次运行的目标次数，0 表示不限。</summary>
    public int SessionTarget { get; set; } = 1000;

    /// <summary>是否开机自启。</summary>
    public bool AutoStart { get; set; }
}

namespace WuwaIdle.Services;

/// <summary>按键发送器的抽象，便于在测试中替换为假实现。</summary>
public interface IKeySender
{
    /// <summary>发送一次按下 + 抬起，返回是否成功。</summary>
    bool SendKeyPress(ushort virtualKey);
}

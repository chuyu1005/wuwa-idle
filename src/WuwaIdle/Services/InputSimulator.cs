using System.Runtime.InteropServices;
using WuwaIdle.Interop;

namespace WuwaIdle.Services;

/// <summary>
/// 通过 SendInput 向系统输入队列注入按键。
/// 注入的事件同样会被全局低级钩子看到，因此会被目标程序计数。
/// </summary>
public sealed class InputSimulator : IKeySender
{
    /// <inheritdoc />
    public bool SendKeyPress(ushort virtualKey)
    {
        var inputs = new NativeMethods.INPUT[2];

        inputs[0].type = NativeMethods.INPUT_KEYBOARD;
        inputs[0].u.ki = new NativeMethods.KEYBDINPUT
        {
            wVk = virtualKey,
            dwFlags = 0
        };

        inputs[1].type = NativeMethods.INPUT_KEYBOARD;
        inputs[1].u.ki = new NativeMethods.KEYBDINPUT
        {
            wVk = virtualKey,
            dwFlags = NativeMethods.KEYEVENTF_KEYUP
        };

        int size = Marshal.SizeOf<NativeMethods.INPUT>();
        return NativeMethods.SendInput(2, inputs, size) == 2;
    }
}

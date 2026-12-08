using System;
using System.Runtime.InteropServices;
using WuwaIdle.Interop;

namespace WuwaIdle.Services;

/// <summary>
/// 通过 SendInput 向系统输入队列注入按键。
/// 注入的事件同样会被全局低级钩子看到，因此会被目标程序计数。
/// </summary>
public static class InputSimulator
{
    /// <summary>
    /// 发送一次“按下 + 抬起”。
    /// </summary>
    /// <param name="virtualKey">虚拟键码，默认使用 F24 (0x87) 这类绝大多数程序会忽略的键。</param>
    public static bool SendKeyPress(ushort virtualKey)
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

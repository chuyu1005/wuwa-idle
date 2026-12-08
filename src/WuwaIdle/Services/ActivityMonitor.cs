using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using WuwaIdle.Interop;

namespace WuwaIdle.Services;

/// <summary>
/// 监听全局键鼠输入，并区分「真实输入」和「注入输入」。
///
/// 注入输入会带 LLKHF_INJECTED / LLMHF_INJECTED 标志，本类只把
/// 不带该标志的事件视为“用户正在使用电脑”，据此事先让路。
/// 钩子必须安装在有消息泵的线程上，因此请在 UI 线程调用 Start()。
/// </summary>
public sealed class ActivityMonitor : IActivitySource, IDisposable
{
    // 委托必须保持强引用，否则会被 GC 回收导致钩子回调崩溃
    private readonly NativeMethods.LowLevelProc _keyboardProc;
    private readonly NativeMethods.LowLevelProc _mouseProc;

    private IntPtr _keyboardHook;
    private IntPtr _mouseHook;
    private bool _disposed;

    public ActivityMonitor()
    {
        _keyboardProc = KeyboardHookCallback;
        _mouseProc = MouseHookCallback;
    }

    /// <summary>最近一次真实（非注入）输入的时间。</summary>
    public DateTime LastRealInputUtc { get; private set; } = DateTime.MinValue;

    /// <summary>距离上一次真实输入过去了多久。</summary>
    public TimeSpan IdleFor
    {
        get
        {
            if (LastRealInputUtc == DateTime.MinValue)
                return TimeSpan.MaxValue;

            return DateTime.UtcNow - LastRealInputUtc;
        }
    }

    public void Start()
    {
        if (_keyboardHook != IntPtr.Zero || _mouseHook != IntPtr.Zero)
            return;

        using var process = Process.GetCurrentProcess();
        IntPtr module = NativeMethods.GetModuleHandle(process.MainModule?.ModuleName);

        _keyboardHook = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_KEYBOARD_LL, _keyboardProc, module, 0);

        _mouseHook = NativeMethods.SetWindowsHookEx(
            NativeMethods.WH_MOUSE_LL, _mouseProc, module, 0);
    }

    private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var info = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);
            if ((info.flags & NativeMethods.LLKHF_INJECTED) == 0)
                LastRealInputUtc = DateTime.UtcNow;
        }

        return NativeMethods.CallNextHookEx(_keyboardHook, nCode, wParam, lParam);
    }

    private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var info = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
            if ((info.flags & NativeMethods.LLMHF_INJECTED) == 0)
                LastRealInputUtc = DateTime.UtcNow;
        }

        return NativeMethods.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_keyboardHook != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_keyboardHook);
            _keyboardHook = IntPtr.Zero;
        }

        if (_mouseHook != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_mouseHook);
            _mouseHook = IntPtr.Zero;
        }
    }
}

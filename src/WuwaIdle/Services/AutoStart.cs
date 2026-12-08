using System;
using Microsoft.Win32;

namespace WuwaIdle.Services;

/// <summary>通过 HKCU\...\Run 注册表项实现开机自启（无需管理员权限）。</summary>
public static class AutoStart
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "WuwaIdle";

    public static void Apply(bool enabled, string executablePath)
    {
        try
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
            if (key is null)
                return;

            if (enabled)
                key.SetValue(ValueName, $"\"{executablePath}\"");
            else if (key.GetValue(ValueName) is not null)
                key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
        catch
        {
            // 注册表写入失败不阻塞主流程
        }
    }
}

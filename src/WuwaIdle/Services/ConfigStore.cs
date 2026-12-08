using System;
using System.IO;
using System.Text.Json;
using WuwaIdle.Models;

namespace WuwaIdle.Services;

/// <summary>读取 / 保存配置。文件放在 %AppData%\WuwaIdle\config.json。</summary>
public sealed class ConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _directory;
    private readonly string _filePath;

    public ConfigStore()
    {
        _directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WuwaIdle");
        _filePath = Path.Combine(_directory, "config.json");
    }

    public string FilePath => _filePath;

    public AppConfig Load()
    {
        try
        {
            if (!File.Exists(_filePath))
                return new AppConfig();

            string json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
        }
        catch
        {
            // 配置损坏时回退到默认值，不让程序起不来
            return new AppConfig();
        }
    }

    public void Save(AppConfig config)
    {
        try
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(_filePath, JsonSerializer.Serialize(config, JsonOptions));
        }
        catch
        {
            // 保存失败不影响运行
        }
    }
}

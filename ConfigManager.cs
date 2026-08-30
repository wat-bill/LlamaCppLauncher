using System.Diagnostics;
using System.Text.Json;

namespace LlamaCppConfigurator;

/// <summary>
/// 负责配置的持久化：JSON 读写、多配置列表、首次默认初始化。
/// 配置目录位于 exe 同目录下的 configs\（软件根目录）。
/// </summary>
public static class ConfigManager
{
    /// <summary>exe 真实所在目录。单文件自包含发布后，MainModule.FileName 会指向解包临时目录，
    /// 故优先用 Environment.ProcessPath 取"原始 exe 路径"，确保 configs 落在软件根目录。</summary>
    private static string ExeDir =>
        Path.GetDirectoryName(Environment.ProcessPath)
        ?? Path.GetDirectoryName(Process.GetCurrentProcess().MainModule!.FileName)
        ?? AppContext.BaseDirectory;

    private static string ConfigsDir => Path.Combine(ExeDir, "configs");
    private static string SettingsFile => Path.Combine(ConfigsDir, "_settings.json");

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string ConfigDirectory => ConfigsDir;

    /// <summary>首次启动：若无任何配置则写入 default.json，并初始化 _settings.json</summary>
    public static void EnsureDefault()
    {
        if (!Directory.Exists(ConfigsDir))
            Directory.CreateDirectory(ConfigsDir);

        if (ListConfigNames().Count == 0)
            Save("default", BuildDefaultConfig("default"));

        if (!File.Exists(SettingsFile))
            File.WriteAllText(SettingsFile,
                JsonSerializer.Serialize(new Settings { lastConfig = "default" }, JsonOpts));
    }

    private static AppConfig BuildDefaultConfig(string name)
    {
        var cfg = new AppConfig { configName = name };
        foreach (var p in ParamDefs.All)
            cfg.Params[p.Key] = new ParamState { enabled = p.DefaultEnabled, value = p.DefaultValue };
        return cfg;
    }

    /// <summary>列出所有配置名（不含 _settings）</summary>
    public static List<string> ListConfigNames()
    {
        if (!Directory.Exists(ConfigsDir)) return new List<string>();
        return Directory.GetFiles(ConfigsDir, "*.json")
            .Select(f => Path.GetFileNameWithoutExtension(f))
            .Where(n => !n.Equals("_settings", StringComparison.OrdinalIgnoreCase))
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>保存（覆盖写）一份配置，并更新 lastConfig</summary>
    public static void Save(string name, AppConfig cfg)
    {
        if (!Directory.Exists(ConfigsDir)) Directory.CreateDirectory(ConfigsDir);
        cfg.configName = name;
        var path = Path.Combine(ConfigsDir, name + ".json");
        File.WriteAllText(path, JsonSerializer.Serialize(cfg, JsonOpts));
        SetLastConfig(name);
    }

    /// <summary>读取一份配置；返回 null 表示不存在</summary>
    public static AppConfig? Load(string name)
    {
        var path = Path.Combine(ConfigsDir, name + ".json");
        if (!File.Exists(path)) return null;
        var cfg = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(path));
        if (cfg == null) return null;
        if (cfg.Params == null) cfg.Params = new Dictionary<string, ParamState>();
        // 兜底：确保 ParamDefs 中新增的参数也有默认值
        foreach (var p in ParamDefs.All)
        {
            if (!cfg.Params.ContainsKey(p.Key))
                cfg.Params[p.Key] = new ParamState { enabled = p.DefaultEnabled, value = p.DefaultValue };
        }
        return cfg;
    }

    /// <summary>删除配置（default 受保护）</summary>
    public static void Delete(string name)
    {
        if (name.Equals("default", StringComparison.OrdinalIgnoreCase)) return;
        var path = Path.Combine(ConfigsDir, name + ".json");
        if (File.Exists(path)) File.Delete(path);
    }

    /// <summary>上次使用的配置名</summary>
    public static string GetLastConfig()
    {
        if (!File.Exists(SettingsFile)) return "default";
        try
        {
            var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(SettingsFile));
            if (s != null && !string.IsNullOrWhiteSpace(s.lastConfig)) return s.lastConfig;
        }
        catch { /* 损坏则回退默认 */ }
        return "default";
    }

    public static void SetLastConfig(string name)
    {
        if (!Directory.Exists(ConfigsDir)) Directory.CreateDirectory(ConfigsDir);
        File.WriteAllText(SettingsFile,
            JsonSerializer.Serialize(new Settings { lastConfig = name }, JsonOpts));
    }

    private class Settings
    {
        public string lastConfig { get; set; } = "default";
    }
}

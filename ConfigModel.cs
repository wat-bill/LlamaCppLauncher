using System.Collections.Generic;

namespace LlamaCppConfigurator;

/// <summary>单个参数的运行时状态（是否被勾选 + 取值）</summary>
public class ParamState
{
    public bool enabled { get; set; }
    public string value { get; set; } = "";
}

/// <summary>一份完整配置（对应 configs/&lt;name&gt;.json）</summary>
public class AppConfig
{
    public string configName { get; set; } = "default";
    /// <summary>llama.cpp 所在文件夹路径（启动时自动搜索 server 可执行文件）</summary>
    public string llamaCppFolder { get; set; } = "";
    /// <summary>模型文件路径</summary>
    public string modelPath { get; set; } = "";
    /// <summary>多模态投影文件（mmproj）路径，可选</summary>
    public string mmprojPath { get; set; } = "";
    /// <summary>mmproj 复选框状态（启用=会传给 llama.cpp）</summary>
    public bool mmprojEnabled { get; set; }
    /// <summary>各参数状态，键为 ParamDef.Key</summary>
    public Dictionary<string, ParamState> Params { get; set; } = new();
}

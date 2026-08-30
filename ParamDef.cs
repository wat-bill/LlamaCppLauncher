using System.Collections.Generic;

namespace LlamaCppConfigurator;

/// <summary>参数类型：带取值 / 纯布尔开关</summary>
public enum ParamType
{
    Value,
    Bool
}

/// <summary>
/// 单个 llama.cpp 启动参数的静态定义。
/// 后续增删参数只改本文件与 ParamDefs.All 列表，UI 会自动重绘。
/// </summary>
public class ParamDef
{
    /// <summary>分组标题（如「A · 模型与硬件分配」）</summary>
    public string Group { get; set; } = "";
    /// <summary>内部键（唯一），用于 JSON 存储与 UI 索引</summary>
    public string Key { get; set; } = "";
    /// <summary>中文显示名</summary>
    public string Name { get; set; } = "";
    /// <summary>启用时使用的 flag（value 类为 --xxx；bool 类为启用态 token，可含空格如 "-fit off" 由构建器拆分）</summary>
    public string Flag { get; set; } = "";
    /// <summary>bool 类禁用时使用的 flag（如 --no-jinja）；为 null 表示禁用时不追加任何参数</summary>
    public string? FlagOff { get; set; }
    /// <summary>参数类型</summary>
    public ParamType Type { get; set; } = ParamType.Value;
    /// <summary>预填默认值（文本框初始值）</summary>
    public string DefaultValue { get; set; } = "";
    /// <summary>悬浮提示框显示的中文注释</summary>
    public string Comment { get; set; } = "";
    /// <summary>默认是否勾选（对应 llama.cpp 原生默认多为开启的项）</summary>
    public bool DefaultEnabled { get; set; }
    /// <summary>枚举可选项；非空则该参数渲染为下拉框（ComboBox）而非文本框，用于 load-mode / split-mode 等有限取值项</summary>
    public string[]? Options { get; set; }
    /// <summary>true 时取值控件（文本框）右侧渲染一个「浏览…」按钮（用于 mmproj、chat-template 等文件路径型参数）。仅对 ParamType.Value 有效</summary>
    public bool HasFileBrowse { get; set; }
    /// <summary>HasFileBrowse=true 时 OpenFileDialog 的过滤器字符串</summary>
    public string BrowseFilter { get; set; } = "所有文件|*.*";
}

/// <summary>全部参数定义（顺序即 UI 展示顺序；分组去重保留首次出现顺序）</summary>
public static class ParamDefs
{
    public static readonly List<ParamDef> All = new()
    {
        // ===== 组 A · 模型与硬件分配 =====
        new() { Group = "A · 模型与硬件分配", Key = "n-gpu-layers", Name = "GPU 层数", Flag = "--n-gpu-layers", Type = ParamType.Value, DefaultValue = "auto", Comment = "放进显存的层数：数字 / auto(自动) / all(全部)" },
        new() { Group = "A · 模型与硬件分配", Key = "n-cpu-moe", Name = "MoE 留 CPU 层数", Flag = "--n-cpu-moe", Type = ParamType.Value, DefaultValue = "", Comment = "MoE：把前 N 层专家权重留 CPU（仅 MoE 模型有效）" },
        new() { Group = "A · 模型与硬件分配", Key = "cpu-moe", Name = "MoE 全留 CPU", Flag = "-cmoe", FlagOff = null, Type = ParamType.Bool, DefaultEnabled = false, Comment = "所有 MoE 专家权重都留 CPU" },
        new() { Group = "A · 模型与硬件分配", Key = "split-mode", Name = "多卡切分方式", Flag = "--split-mode", Type = ParamType.Value, DefaultValue = "layer", Options = new[] { "none", "layer", "row", "tensor" }, Comment = "多 GPU 切分：none(单卡)/layer(按层)/row(按行)/tensor(按张量)" },
        new() { Group = "A · 模型与硬件分配", Key = "tensor-split", Name = "各卡比例", Flag = "--tensor-split", Type = ParamType.Value, DefaultValue = "", Comment = "各卡权重分配比例，如 3,1" },
        new() { Group = "A · 模型与硬件分配", Key = "main-gpu", Name = "主 GPU", Flag = "--main-gpu", Type = ParamType.Value, DefaultValue = "0", Comment = "主 GPU 编号" },
        new() { Group = "A · 模型与硬件分配", Key = "flash-attn", Name = "Flash Attention", Flag = "-fa", Type = ParamType.Value, DefaultValue = "auto", DefaultEnabled = false, Options = new[] { "on", "off", "auto" }, Comment = "Flash Attention：on/off/auto（auto=按设备支持自动，长上下文预填充提速关键）" },
        new() { Group = "A · 模型与硬件分配", Key = "fit", Name = "自动适配显存", Flag = "-fit", FlagOff = "-fit off", Type = ParamType.Bool, DefaultEnabled = false, Comment = "自动调整未设参数以适配显存" },
        new() { Group = "A · 模型与硬件分配", Key = "op-offload", Name = "运算卸载设备", Flag = "--op-offload", FlagOff = "--no-op-offload", Type = ParamType.Bool, DefaultEnabled = false, Comment = "把 CPU 端张量运算卸载到设备" },
        new() { Group = "A · 模型与硬件分配", Key = "load-mode", Name = "加载模式", Flag = "--load-mode", Type = ParamType.Value, DefaultValue = "auto", Options = new[] { "auto", "none", "mmap", "mlock", "mmap+mlock", "dio" }, Comment = "加载模式：auto/none/mmap/mlock/mmap+mlock/dio" },
        new() { Group = "A · 模型与硬件分配", Key = "cache-type-k", Name = "KV cache K 类型", Flag = "--cache-type-k", Type = ParamType.Value, DefaultValue = "f16", Options = new[] { "f32", "f16", "bf16", "q8_0", "q4_0", "q4_1", "iq4_nl", "q5_0", "q5_1" }, Comment = "KV cache K 数据类型 f32/f16/bf16/q8_0/q4_0…" },
        new() { Group = "A · 模型与硬件分配", Key = "cache-type-v", Name = "KV cache V 类型", Flag = "--cache-type-v", Type = ParamType.Value, DefaultValue = "f16", Options = new[] { "f32", "f16", "bf16", "q8_0", "q4_0", "q4_1", "iq4_nl", "q5_0", "q5_1" }, Comment = "KV cache V 数据类型" },
        new() { Group = "A · 模型与硬件分配", Key = "kv-offload", Name = "KV cache 卸载", Flag = "-kvo", FlagOff = "-nkvo", Type = ParamType.Bool, DefaultEnabled = false, Comment = "是否启用 KV cache 卸载" },

        // ===== 组 B · 上下文 / 批大小 / 线程 =====
        new() { Group = "B · 上下文 / 批大小 / 线程", Key = "ctx-size", Name = "上下文长度", Flag = "--ctx-size", Type = ParamType.Value, DefaultValue = "4096", Comment = "上下文（prompt）长度，0=读模型默认" },
        new() { Group = "B · 上下文 / 批大小 / 线程", Key = "n-predict", Name = "生成 token 数", Flag = "--n-predict", Type = ParamType.Value, DefaultValue = "256", Comment = "要生成的 token 数，-1=无限" },
        new() { Group = "B · 上下文 / 批大小 / 线程", Key = "batch-size", Name = "逻辑批大小", Flag = "--batch-size", Type = ParamType.Value, DefaultValue = "2048", Comment = "逻辑最大批大小；预填充想喂饱 GPU 就调大" },
        new() { Group = "B · 上下文 / 批大小 / 线程", Key = "ubatch-size", Name = "物理批大小", Flag = "--ubatch-size", Type = ParamType.Value, DefaultValue = "512", Comment = "物理最大批大小" },
        new() { Group = "B · 上下文 / 批大小 / 线程", Key = "threads", Name = "生成线程", Flag = "--threads", Type = ParamType.Value, DefaultValue = "8", Comment = "生成时的 CPU 线程数，-1=自动" },
        new() { Group = "B · 上下文 / 批大小 / 线程", Key = "threads-batch", Name = "批处理线程", Flag = "--threads-batch", Type = ParamType.Value, DefaultValue = "8", Comment = "批处理/prompt 处理时的线程数" },

        // ===== 组 C · 聊天模板（serve 适用） =====
        // 注：--system-prompt 与 --alias 均不适用于 serve，已移除（alias 仅 cli 命令显示 API 名用，serve 走 API 自带）；采样(D)/思考(E) 已在下方重新加回（serve 实际支持这些参数）
        new() { Group = "C · 聊天模板（serve 适用）", Key = "jinja", Name = "Jinja 模板", Flag = "--jinja", FlagOff = "--no-jinja", Type = ParamType.Bool, DefaultEnabled = true, Comment = "用 Jinja 模板引擎渲染聊天（Qwen3.8 必须留着，默认勾选否则启动报错）" },
        new() { Group = "C · 聊天模板（serve 适用）", Key = "chat-template", Name = "聊天模板", Flag = "--chat-template", Type = ParamType.Value, DefaultValue = "", Comment = "自定义 jinja 聊天模板（内置模板名，如 llama3/deepseek）" },

        // ===== 组 D · 采样参数（serve 适用） =====
        new() { Group = "D · 采样参数（serve 适用）", Key = "temp", Name = "温度", Flag = "--temp", Type = ParamType.Value, DefaultValue = "0.8", Comment = "温度（默认 0.8，等效 --temperature；越高越随机）" },
        new() { Group = "D · 采样参数（serve 适用）", Key = "top-k", Name = "Top-k 采样", Flag = "--top-k", Type = ParamType.Value, DefaultValue = "40", Comment = "Top-k 采样（默认 40，0=关）" },
        new() { Group = "D · 采样参数（serve 适用）", Key = "top-p", Name = "Top-p 采样", Flag = "--top-p", Type = ParamType.Value, DefaultValue = "0.95", Comment = "Top-p 采样（默认 0.95，1.0=关）" },
        new() { Group = "D · 采样参数（serve 适用）", Key = "min-p", Name = "Min-p 采样", Flag = "--min-p", Type = ParamType.Value, DefaultValue = "0.05", Comment = "Min-p 采样（默认 0.05，0.0=关）" },
        new() { Group = "D · 采样参数（serve 适用）", Key = "repeat-penalty", Name = "重复惩罚", Flag = "--repeat-penalty", Type = ParamType.Value, DefaultValue = "1.0", Comment = "重复序列惩罚（默认 1.0）" },

        // ===== 组 E · 推理 / 思考参数（serve 适用） =====
        new() { Group = "E · 推理 / 思考参数（serve 适用）", Key = "reasoning", Name = "思考开关", Flag = "--reasoning", Type = ParamType.Value, DefaultValue = "auto", Options = new[] { "on", "off", "auto" }, Comment = "是否开启思考/推理：on/off/auto（auto=按模板识别）" },
        new() { Group = "E · 推理 / 思考参数（serve 适用）", Key = "reasoning-effort", Name = "推理深度", Flag = "--reasoning-effort", Type = ParamType.Value, DefaultValue = "medium", Options = new[] { "minimal", "low", "medium", "high", "xhigh", "max" }, Comment = "推理深度：minimal/low/medium/high/xhigh/max" },
        new() { Group = "E · 推理 / 思考参数（serve 适用）", Key = "reasoning-budget", Name = "思考预算", Flag = "--reasoning-budget", Type = ParamType.Value, DefaultValue = "-1", Comment = "思考 token 预算（-1=不限, 0=立刻结束, N>0=预算值）" },

        // ===== 组 F · 推测解码（MTP 提速 decode） =====
        new() { Group = "F · 推测解码", Key = "spec-type", Name = "推测解码类型", Flag = "--spec-type", Type = ParamType.Value, DefaultValue = "draft-mtp", Comment = "推测解码类型，含 draft-mtp（Qwen3.8 走这个）等" },
        new() { Group = "F · 推测解码", Key = "spec-draft-model", Name = "草稿模型", Flag = "--spec-draft-model", Type = ParamType.Value, DefaultValue = "", Comment = "草稿模型路径" },
        new() { Group = "F · 推测解码", Key = "spec-draft-n-max", Name = "草稿 token 数", Flag = "--spec-draft-n-max", Type = ParamType.Value, DefaultValue = "3", Comment = "每次推测的草稿 token 数" },

        // ===== 组 G（占位，保留以便后续按需扩展） =====

        // ===== 组 H · 服务器 / 网络（serve 适用） =====
        new() { Group = "H · 服务器 / 网络（serve 适用）", Key = "host", Name = "监听地址", Flag = "--host", Type = ParamType.Value, DefaultValue = "127.0.0.1", Comment = "监听地址，0.0.0.0=允许局域网访问" },
        new() { Group = "H · 服务器 / 网络（serve 适用）", Key = "port", Name = "监听端口", Flag = "--port", Type = ParamType.Value, DefaultValue = "8080", Comment = "监听端口" },
        new() { Group = "H · 服务器 / 网络（serve 适用）", Key = "api-key", Name = "API 密钥", Flag = "--api-key", Type = ParamType.Value, DefaultValue = "", Comment = "API 密钥，逗号分隔多个" },
        new() { Group = "H · 服务器 / 网络（serve 适用）", Key = "timeout", Name = "超时(秒)", Flag = "--timeout", Type = ParamType.Value, DefaultValue = "3600", Comment = "读写超时（秒）" },
    };

    public static List<string> Groups => All.Select(p => p.Group).Distinct().ToList();
}

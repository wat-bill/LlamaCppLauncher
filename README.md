# LlamaCppLauncher

> **当前版本：V1.2** ｜ 一个 Windows 下的 **llama.cpp 图形化启动器（GUI Launcher）**。用表单可视化配置参数，一键拉起 `llama-server`（HTTP 推理服务），并实时显示进程输出与系统资源占用——告别记不住的命令行参数。

---

## 版本与更新日志 / Version & Changelog

### V1.2（2026-09-03）
- **修复 · 参数构建"取反"逻辑**：移除 bool 参数的否定形式输出（`FlagOff`），未勾选的参数彻底不写入命令行，行为等价于"只写必要参数"的手写 bat；避免此前默认关闭 llama.cpp 原生加速项（`-fit off` / `--no-op-offload` / `-nkvo`）导致推理速度大幅下降（约慢 50 tok/s）。
- **修复 · Jinja 模板默认关闭**：`--jinja` 由默认勾选改为默认不勾选。此前默认勾选会强制以 jinja 引擎渲染聊天模板，造成 Qwen3 等 thinking 模型"只思考不回答"的分流失效；默认走 GGUF 内置官方模板即恢复正常。
- **修复 · 推测解码默认值**：`spec-type` 默认值由 `draft-mtp` 改为 `none`，避免普通量化版模型（不含 MTP 层）启动时 fatal 崩溃。
- **配套**：`configs/default.json` 同步更新（`jinja`=关闭、`spec-type`=none）。

### V1.1 / V1.0
早期版本，提供基础 GUI 与参数配置能力，详见下方 Features。

---

## 功能特性 / Features

- **可视化配置**：覆盖 llama.cpp `serve` 的全部常用参数（模型与硬件分配、上下文、采样、推理思考、推测解码、服务器网络），无需记忆命令行。
- **分组管理**：参数按 A–H 分组排列，每项带悬浮中文说明。
- **实时输出**：黑底 CLI 风格输出窗，进程标准输出/错误实时回显；状态文字带色（运行中/就绪 = 绿，停止/退出 = 红）。
- **系统状态监视**：实时显示**内存占用**与 **GPU 显存 / 利用率 / 温度**；多显卡时面板自动加高以完整展示（无 N 卡则仅显示内存）。
- **配置保存 / 加载**：参数持久化为 JSON，下次启动自动恢复。

---

## 环境要求 / Requirements

| 项目 | 说明 |
|------|------|
| 操作系统 | Windows 10 / 11（x64） |
| 运行时 | .NET 10 桌面运行时（若使用下方**自包含**发布产物则无需安装） |
| llama.cpp 二进制 | 需自行准备 `llama-server.exe`（新版）或 `server.exe`（旧版），**本仓库不含** |
| 模型文件 | 自行准备的 GGUF 模型（`.gguf`） |
| GPU 监视（可选） | NVIDIA 显卡 + 已加入 `PATH` 的 `nvidia-smi`；缺失时跳过 GPU 部分 |

---

## 构建 / Build

使用 .NET 10 SDK 自包含单文件发布（Windows x64）：

```powershell
dotnet publish -c Release -r win-x64 `
  -p:PublishSingleFile=true -p:SelfContained=true `
  -p:PublishTrimmed=false -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=embedded
```

发布产物：

```
bin/Release/net10.0-windows/win-x64/publish/LlamaCppLauncher.exe
```

> 该 exe 为约 116 MB 的自包含单文件，可直接拷贝到其他 Windows 机器运行，无需安装 .NET。建议通过 **GitHub Releases** 分发，不要将其提交进 git 仓库（已在 `.gitignore` 中排除）。

---

## 使用 / Usage

1. 准备 `llama-server.exe` 与模型文件 `*.gguf`。
2. 运行 `LlamaCppLauncher.exe`。
3. 在 **路径配置** 中指定：
   - llama.cpp server 可执行文件路径
   - 模型 GGUF 路径
   - （可选）mmproj 路径、自定义 chat-template
4. 按需调整参数组 A–H。
5. 点击 **启动**，程序拉起 `llama-server`，输出实时显示在下方黑底窗。
6. 通过浏览器或 API 客户端访问 `http://<host>:<port>`（默认 `http://127.0.0.1:8080`）。

---

## 参数分组 / Parameter Groups

| 组 | 内容 |
|----|------|
| **A** · 模型与硬件分配 | GPU 层数、MoE 分配、多卡切分（split-mode / tensor-split / main-gpu）、Flash Attention、自动适配显存、加载模式、KV cache 类型、KV offload |
| **B** · 上下文 / 批大小 / 线程 | ctx-size、n-predict、batch-size、ubatch-size、threads、threads-batch |
| **C** · 聊天模板 | Jinja 模板（默认关闭，避免 Qwen3 思考分流失效）、自定义 chat-template |
| **D** · 采样参数 | temp、top-k、top-p、min-p、repeat-penalty |
| **E** · 推理 / 思考 | reasoning（on/off/auto）、reasoning-effort、reasoning-budget |
| **F** · 推测解码 | spec-type（默认 none）、spec-draft-model、spec-draft-n-max（仅带 MTP 层的加速版模型可用） |
| **H** · 服务器 / 网络 | host、port、api-key、timeout |

> 参数定义集中在 `ParamDef.cs`，**增删参数只需修改此文件**，UI 会自动重绘，无需改动布局代码。

---

## 项目结构 / Project Structure

```
LlamaCppLauncher/
├── MainForm.cs          # 主窗体 UI 与布局
├── ParamDef.cs          # 参数定义（A–H 组，数据驱动 UI）
├── ConfigManager.cs     # 配置 JSON 读写
├── ConfigModel.cs       # 配置数据模型
├── ProcessRunner.cs     # llama.cpp 进程启动 / 停止 / 输出捕获
├── Program.cs           # 程序入口
├── LlamaCppConfigurator.csproj
└── configs/             # 默认配置（default.json）
```

---

## 许可证 / License

尚未指定。如需开源分发，建议在仓库根添加 `LICENSE` 文件（如 MIT）。

---

# LlamaCppLauncher (English)

> **Version: V1.2** — A **GUI launcher for llama.cpp** on Windows. Configure parameters visually through a form, launch `llama-server` (HTTP inference server) with one click, and monitor process output plus system resource usage in real time — no more memorizing command-line flags.

## Version & Changelog

### V1.2 (2026-09-03)
- Fixed: removed negation/`FlagOff` output for bool params — unchecked params are omitted entirely, matching a hand-written bat (no longer silently disabling native accelerators like `-fit off`/`--no-op-offload`/`-nkvo`, which cost ~50 tok/s).
- Fixed: `--jinja` is now **off by default** (was causing Qwen3 thinking models to "think but not answer" due to template mismatch).
- Fixed: `spec-type` default changed `draft-mtp` → `none` (prevents fatal crash on non-MTP quantized models).
- `configs/default.json` updated accordingly; new self-contained exe published.

## Features

- **Visual configuration** of all common `serve` parameters (model & hardware allocation, context, sampling, reasoning, speculative decoding, server networking) — no command-line required.
- **Grouped layout**: parameters are organized into groups A–H, each with an inline tooltip.
- **Live output**: a black-background, CLI-style output pane streams stdout/stderr; status text is color-coded (green = running/ready, red = stopped/exited).
- **System monitor**: real-time **memory usage** and **GPU VRAM / utilization / temperature**. The panel auto-expands for multiple GPUs; falls back to memory-only when no NVIDIA GPU is present.
- **Save / load**: parameters persist to JSON and auto-restore on next launch.

## Requirements

| Item | Notes |
|------|-------|
| OS | Windows 10 / 11 (x64) |
| Runtime | .NET 10 Desktop Runtime (not needed if using the self-contained build below) |
| llama.cpp binary | Provide your own `llama-server.exe` (new) or `server.exe` (legacy) — **not included** |
| Model | A GGUF model file (`.gguf`) of your own |
| GPU monitor (optional) | NVIDIA GPU + `nvidia-smi` on `PATH`; skipped if absent |

## Build

Self-contained, single-file publish for Windows x64 with the .NET 10 SDK:

```powershell
dotnet publish -c Release -r win-x64 `
  -p:PublishSingleFile=true -p:SelfContained=true `
  -p:PublishTrimmed=false -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=embedded
```

Output:

```
bin/Release/net10.0-windows/win-x64/publish/LlamaCppLauncher.exe
```

> The exe is a ~116 MB self-contained single file that runs on any Windows machine without a .NET install. Distribute it via **GitHub Releases** rather than committing it to git (excluded by `.gitignore`).

## Usage

1. Prepare `llama-server.exe` and your `*.gguf` model.
2. Run `LlamaCppLauncher.exe`.
3. In **Path Configuration**, set:
   - the llama.cpp server executable path
   - the model GGUF path
   - (optional) mmproj path, custom chat-template
4. Adjust parameter groups A–H as needed.
5. Click **Start** to launch `llama-server`; output appears in the black pane below.
6. Access it via browser or API client at `http://<host>:<port>` (default `http://127.0.0.1:8080`).

## Parameter Groups

| Group | Contents |
|-------|----------|
| **A** · Model & hardware | GPU layers, MoE split, multi-GPU (split-mode / tensor-split / main-gpu), Flash Attention, auto-fit, load mode, KV cache type, KV offload |
| **B** · Context / batch / threads | ctx-size, n-predict, batch-size, ubatch-size, threads, threads-batch |
| **C** · Chat template | Jinja template (off by default, avoids Qwen3 thinking breakdown), custom chat-template |
| **D** · Sampling | temp, top-k, top-p, min-p, repeat-penalty |
| **E** · Reasoning | reasoning (on/off/auto), reasoning-effort, reasoning-budget |
| **F** · Speculative decoding | spec-type (default none), spec-draft-model, spec-draft-n-max (MTP-enabled models only) |
| **H** · Server / network | host, port, api-key, timeout |

> Parameter definitions live in `ParamDef.cs`; **add or remove a parameter by editing only this file** — the UI re-renders automatically.

## Project Structure

```
LlamaCppLauncher/
├── MainForm.cs          # Main form UI & layout
├── ParamDef.cs          # Parameter definitions (groups A–H, data-driven UI)
├── ConfigManager.cs     # Config JSON read/write
├── ConfigModel.cs       # Config data model
├── ProcessRunner.cs     # llama.cpp process start / stop / output capture
├── Program.cs           # Entry point
├── LlamaCppConfigurator.csproj
└── configs/             # Default config (default.json)
```

## License

Not specified yet. To open-source the project, add a `LICENSE` file (e.g. MIT) at the repository root.

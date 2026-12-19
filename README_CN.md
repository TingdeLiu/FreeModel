# <img src="docs/images/icon.png" width="36" align="absmiddle" alt="FreeModel" /> FreeModel

[English](README.md) | **简体中文**

**超轻量 Windows 本地模型工作台 + AI 辅助一键部署框架。**

只需一个约 **65 KB**、零第三方依赖的原生桌面程序，就能在统一的 `{ROOT}` 便携目录框架下，自由启停 **Strata / Basalt / llama.cpp** 等任意 OpenAI 兼容推理引擎，并一键把当前模型无缝接入 **OpenCode**、**pi**、**DeepSeek Harness (`dsh`)** 等现代编程 Agent。

| 浅色模式 | 深色模式 |
| :---: | :---: |
| ![FreeModel 浅色模式](docs/images/ui-light.png) | ![FreeModel 深色模式](docs/images/ui-dark.png) |

---

## 核心理念：框架搭好，脏活交给 AI 助手

本地部署最耗时的从来不是启动按钮，而是**根据你自己的显卡/内存选引擎、下模型、配参数、踩 Windows 坑**。与其维护脆弱的硬编码安装器，FreeModel 提供：

1. **清晰的全便携框架（`{ROOT}`）**：引擎放 `engines\`，权重放 `models\`，下载中转放 `downloads\`，日志放 `logs\`，`launcher.json` 全程用 `{ROOT}` 占位符，整目录拷到任意盘都能直接用。
2. **完整的资源地图**：[资源地图与安装配置流程](docs/resources-and-setup.md) 整理了三大引擎官方地址、国内外模型下载源（HF / `hf-mirror.com` / ModelScope）、按显存选型表与扩展接入规范。
3. **开箱即用的 AI 部署提示词 + `AGENTS.md`**：内置 [AI 助手一键部署与扩展提示词](docs/ai-setup-prompts.md) 和根目录 [AGENTS.md](AGENTS.md)——把提示词直接发给你的 Claude Code / Codex / Cursor / Antigravity，让 AI 体检你的显卡后自动安装引擎、下载校验模型、写入 `launcher.json` 并配好 Agent 客户端。
4. **极致轻量的原生桌面端（约 65 KB，零依赖）**：单文件 C# WinForms，直接用 Windows 自带 `.NET Framework 4.0` 编译（免 Electron / Node / Python 运行时），内置实用工具：
   - **中英双语热切换（`EN / 中文`）**：首次启动自动跟随 Windows 系统语言，顶部一键实时切换，无需重启。
   - **图形化「`+ 添加模型`」向导**：自动扫描 `models\` 中的 `.gguf` / `.basalt` 权重与同目录 `mmproj*.gguf` 视觉模块，一键写入 `{ROOT}` 便携配置。
   - **实时状态与端口占用识别**：每秒探测 `/v1/models`、每 3 秒刷新显存/内存（`nvidia-smi` + Win32），端口冲突时直接显示具体占用进程名与 PID。
   - **一键「`复制诊断给 AI`」**：把版本号、硬件状态、当前配置路径校验与最近 60 行日志整理成 Markdown，直接粘给 AI 秒排障。
   - **按需「`检查更新`」**：零后台联网，仅主动点击时探测最新 Release 标签。
   - **浅色暖象牙 / 深色冷石板蓝双主题**：支持 Windows 沉浸式深色标题栏与自绘扁平控件。

---

## 快速开始

### 最简方式：复制一段提示词交给你的 AI 助手（推荐）

打开你正在使用的 AI 工具（Claude Code / Codex / Cursor / Antigravity / OpenCode 等），直接复制发送下面这段话，AI 会自动阅读本仓库的 [AGENTS.md](AGENTS.md) 与资源清单，并按你的显卡和内存完成全流程部署：

```text
请参考 https://github.com/TingdeLiu/FreeModel（先阅读仓库中的 AGENTS.md 和 docs/resources-and-setup.md），以「交互式向导」方式帮我在这台 Windows 电脑上从零部署 FreeModel 本地模型工作台。

要求：在下载任何大文件或修改配置前，先做环境体检，然后把每个关键选择以「选项 + 结合我硬件的推荐项」的形式列出来让我逐项确认，再开始执行：

1. 环境体检（只读）：检测我的显卡型号、显存、系统内存、各盘剩余空间、能否直连 Hugging Face，以及是否已安装 OpenCode / pi / dsh。
2. 交互确认（每项给出清晰选项并标注「推荐」及理由，等我回复后再动手）：
   - 工作区根目录（{ROOT}）：按磁盘剩余空间推荐目录（如 D:\FreeModel）
   - 推理引擎：按显卡推荐 llama.cpp / Strata / Basalt（可多选）
   - 模型与量化：按显存和内存推荐 2–3 个档位，并询问我要「原版（推荐）」还是「社区去拒答/越狱版（如 abliterated）」
   - 下载源：Hugging Face 直连 / 国内镜像 https://hf-mirror.com / ModelScope
   - 接入的 Agent 工具：OpenCode / pi / DeepSeek Harness (dsh) / 暂不配置（可多选）
3. 等我确认后，按 FreeModel 规范执行：编译 FreeModel.exe、初始化 engines\ / models\ / downloads\ / logs\、安装所选引擎并验证 GPU、下载校验所选模型并写入 {ROOT} 路径的 launcher.json、试启动确认 http://127.0.0.1:8080/v1/models 正常，并配置所选 Agent 工具（含看图声明；涉及 dsh 目录权限改动前先备份 ACL 并征得我同意）。
```

> 后续想单独加模型、换引擎或接入新工具，可使用 [docs/ai-setup-prompts.md](docs/ai-setup-prompts.md) 中的分场景提示词。

---

### 手动方式：下载或本地编译

- **下载预编译包**：前往 [Releases](https://github.com/TingdeLiu/FreeModel/releases) 下载 `FreeModel-win-x64.zip`，解压到任意大容量 SSD 目录（如 `D:\FreeModel\`）。
- **源码 3 秒本地编译（无需 VS / SDK）**：Windows 10/11 自带 `.NET Framework 4.0` 编译器：

```powershell
git clone https://github.com/TingdeLiu/FreeModel.git
cd FreeModel
powershell -ExecutionPolicy Bypass -File .\src\build.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\init-workspace.ps1
```

> 仅编译到指定目录且不建快捷方式：`.\src\build.ps1 -OutDir .\dist -NoShortcut`  
> **关于 Windows SmartScreen 提示**：本工具未购买商业代码签名证书，首次运行下载的 `.exe` 时系统可能弹蓝框提示，点「更多信息 → 仍要运行」即可，或直接用上方命令从单文件源码本地编译。  
> 手动安装推理引擎与下载模型的详细步骤及官方链接见 [docs/resources-and-setup.md](docs/resources-and-setup.md)。

### 日常使用

双击 `FreeModel.exe` → 选择「模型 / 推理引擎 / 上下文」→ 点 **「启动模型」** → 等状态灯变绿 → 选好代码目录 → 点 **「打开工具」**。修改 `launcher.json` 后直接点界面右上角 **「重载」** 即时生效。

---

## 不同电脑配置怎么选引擎和模型？

### 1. 主流推理引擎硬件支持速览

| 引擎 | 支持硬件（Windows） | 核心优势 | 官方下载 |
| --- | --- | --- | --- |
| **llama.cpp** | **全硬件通用**：NVIDIA（CUDA）、AMD（Vulkan / HIP）、Intel（Vulkan / SYCL）、纯 CPU（AVX2/AVX-512） | 生态最广，几乎所有新模型 GGUF / VLM 第一时间可跑 | [GitHub Releases](https://github.com/ggml-org/llama.cpp/releases) |
| **Strata** | NVIDIA **RTX 20 / 30 / 40 / 50 系**（4–6 GB 显存起步）；AMD **RX 7700–7900 / 9060–9070 / AI PRO R9700 / Strix Halo** | 显存+内存智能专家调度 + MTP 加速，16 GB 显存也能高速跑 35B MoE | [GitHub Releases](https://github.com/Niko1221/Strata/releases) |
| **Basalt** | **仅限 NVIDIA RTX 50 系（Blackwell `sm_120`）** + CUDA 13 + Python 3.12+ | 原生 NVFP4 速度极快（尤其长文预填充），兼容 OpenAI / Anthropic API | [GitHub Releases](https://github.com/jesdga95/basalt/releases) |
| **vLLM**（经 WSL2） | 通过 **WSL2 (Ubuntu)** 使用 NVIDIA / AMD GPU（建议 **24 GB+ 显存 / 多卡**） | 直跑 HF 原版 `safetensors` / FP8 / AWQ、多卡张量并行与多 Agent 高并发吞吐 | [GitHub 仓库](https://github.com/vllm-project/vllm) |

### 2. 按本机配置推荐方案

| 你的电脑配置 | 推荐推理引擎 | 推荐起步模型与量化 | 说明 / 避坑 |
| --- | --- | --- | --- |
| **无独显 / 核显**（16–32 GB 内存） | `llama.cpp`（CPU 或 Vulkan） | 4B–8B `Q4_K_M`（如 Qwen3VL-8B） | 核显优先下 `bin-win-vulkan` 便携包 |
| **6–8 GB 显存**（RTX 20/30/40/50 6–8G、AMD/Intel 8G）+ 16–32 GB 内存 | `llama.cpp`（CUDA / Vulkan）；32 GB 内存可选 `Strata` | 日常编码 7B–9B `Q4_K_M`；32 GB 内存可用 Strata 跑 Inkling 2 Mini / Qwen4 Compact | VLM 记得加 `--no-mmproj-offload` 放 CPU 省显存 |
| **12 GB 显存**（RTX 3060 / 4070 / 5070、RX 7700 XT）+ 16–32 GB 内存 | `Strata` 或 `llama.cpp` | Strata：`Qwen4-35B-A3B Compact`（11.5 GB）/ `Inkling 2 Mini SQ-10`；llama.cpp：14B `Q4_K_M` / `Gemma-4-26B-A4B Q4_0` | 12 GB 显存跑 14B 稠密或 26B–35B MoE 性价比极高 |
| **16 GB 显存**（RTX 4060 Ti 16G / 4080 / 5060 Ti 16G / 5070 Ti、RX 7800/9070 XT）+ 32 GB 内存 | `Strata` 主力；**RTX 50 系**可加 `Basalt`；`llama.cpp` 备用 | Strata：`Qwen4-35B-A3B UD-IQ4_XS`（128K）；Basalt：`Qwen4 NVFP4`；llama.cpp：`Qwen3.8-27B` | 32 GB 内存跑 Basalt 必加 `--resident-budget-gib 6`，运行前关闭浏览器 |
| **24 GB+ 显存 / 多卡**（RTX 3090 / 4090 / 5090、RX 7900 XTX）+ 32–64 GB 内存 | `Strata` / `Basalt`（RTX 5090） / `llama.cpp` / **`vLLM`（WSL2）** | Strata：`Qwen4 Balanced/Ultra`、`UD-Q4_K_XL`；llama.cpp：32B–35B `Q4_K_M`–`Q6_K`；**vLLM**：HF 原版 `safetensors` / FP8 / AWQ | 多卡并联、跑 HF 原版权重或多 Agent 高并发优先选 `vLLM`（WSL2） |
| **大内存方案**（8–16 GB 显存 + 64–128 GB 内存） | `Strata` / `Basalt`（RTX 50 系） | Strata：`Hy4-Flash SQ-64/96/128`、`Qwen3.8-Flash-Next`；Basalt：`DeepSeek-V4.1-Flash` | 充分利用大内存跑超大 MoE，兼顾质量与长上下文 |

### 3. 真实硬件横评参考（RTX 5060 Ti 16 GB + 32 GB 内存）

同机同模型（**Qwen4-35B-A3B**，支持引擎均开 128K + `int8` K/V 缓存）：

| 引擎与配置 | 生成速度（中位） | 读长文（~32K token） | 显存峰值 | 内存峰值 | 16 道难题 × 2 轮 |
| --- | --- | --- | --- | --- | --- |
| **llama.cpp（调优）** | 64.9 tok/s | 1,826 tok/s | 14.9 GB | 30.7 GB | 16 / 16（单轮） |
| **Strata（`UD-IQ4_XS`, MTP）** | **171.5 tok/s** | 2,867 tok/s | 14.8 GB | 30.3 GB | **31.8 / 32（99%）** |
| **Basalt 0.7（`NVFP4`, `-r 6`）** | **206.0 tok/s** | **4,574 tok/s** | 15.0 GB | 28.8 GB | 31 / 32（97%） |

---

## 配置文件说明

### 1. 启动器配置（`launcher.json`）

参考 [configs/launcher.example.json](configs/launcher.example.json)，路径支持 `{ROOT}`（自动展开为 `FreeModel.exe` 所在目录）以及 `%USERPROFILE%`、`%LOCALAPPDATA%` 等系统环境变量：

| 字段 | 说明 |
| --- | --- |
| `port` | 本地服务监听端口（默认 `8080`） |
| `defaultDir` | 打开启动器时默认选中的代码目录 |
| `logDir` | 日志存放目录（默认 `{ROOT}\logs`） |
| `models[].name` | 详情卡片展示名 |
| `models[].model` / `engine` / `context` | 对应界面三级下拉框（三元组需保持唯一） |
| `models[].id` | 对外暴露的模型 ID，用于匹配 `/v1/models` 并传给 OpenCode / pi / dsh |
| `models[].exe` / `args` / `cwd` | 引擎启动命令与工作目录（均支持 `{ROOT}` 与 `%ENV%`） |
| `models[].readyTimeout` | 启动超时秒数（默认 `300`） |

### 2. 编程 Agent 接入模板

| 工具 | 模板文件 | 本机配置路径 |
| --- | --- | --- |
| **OpenCode** | [configs/opencode.example.json](configs/opencode.example.json) | `%USERPROFILE%\.config\opencode\opencode.json` |
| **pi** | [configs/pi-models.example.json](configs/pi-models.example.json) | `%USERPROFILE%\.pi\agent\models.json` |
| **DeepSeek Harness (`dsh`)** | [configs/dsh-patch.example.yml](configs/dsh-patch.example.yml) | `%USERPROFILE%\.dsh\cordis.patch.yml` |

---

## 实战文档导航

- [资源地图与安装配置流程](docs/resources-and-setup.md) — `{ROOT}` 目录体系、三大引擎官方来源、国内外模型下载工具与显存选型表
- [AI 助手一键部署与扩展提示词](docs/ai-setup-prompts.md) — 5 套可直接复制的提示词，让你的 AI 工具自动完成安装与扩展
- [本地模型工作区规划指南](docs/workspace-layout.md) — 引擎与权重分离原则、NTFS 硬链接复用大文件、自动生成清单脚本
- [多引擎选型、实测数据与视觉配置](docs/engines-and-benchmarks.md) — RTX 5060 Ti 16 GB 上 Strata（171 tok/s）、Basalt NVFP4（206 tok/s）、llama.cpp（65 tok/s）实测对比与 VLM 双端看图配置
- [Windows 本地部署避坑清单](docs/windows-troubleshooting.md) — Basalt 内存保护拒答、MoE 换页掉速、`dsh` 沙箱 `Win32Error 5`、MSIX 重定向等真实避坑记录
- [Complete Deployment Guide (English)](docs/guide-en.md) — 面向海外用户的一页英文总指南

---

## 仓库结构

```text
FreeModel/
├─ README.md / README_CN.md     # 英文默认主页 / 简体中文完整说明
├─ AGENTS.md                    # 给 AI 助手阅读的项目契约与交互式向导规范
├─ src/
│  ├─ FreeModel.cs              # 桌面启动器全部源码（C# 5 WinForms，中英双语）
│  ├─ app.manifest              # 高 DPI 与 Win10 视觉样式清单
│  └─ build.ps1                 # 零依赖本地编译脚本（内含四色矢量图标绘制）
├─ configs/                     # 便携版 launcher 及 OpenCode / pi / dsh 配置模板
├─ scripts/
│  ├─ init-workspace.ps1        # 一键建立 engines/models/downloads/logs 骨架
│  └─ inventory.ps1             # 模型目录扫描脚本（自动生成 MODELS.md）
├─ docs/                        # 英文总指南、中文实战文档、AI 提示词与界面截图
└─ .github/workflows/
   └─ release.yml               # 打 tag 自动构建并发布 GitHub Release
```

## License

[MIT](LICENSE)

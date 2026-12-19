# <img src="docs/images/icon.png" width="36" align="absmiddle" alt="FreeModel" /> FreeModel

**超轻量 Windows 本地模型工作台 + AI 辅助一键部署框架。**

只需一个不到 **50 KB**、零第三方依赖的原生桌面程序，就能在统一的 `{ROOT}` 便携目录框架下，自由启停 **Strata / Basalt / llama.cpp** 等任意 OpenAI 兼容推理引擎，并一键把当前模型无缝接入 **OpenCode**、**pi**、**DeepSeek Harness (`dsh`)** 等现代编程 Agent。

| 浅色模式 | 深色模式 |
| :---: | :---: |
| ![FreeModel 浅色模式](docs/images/ui-light.png) | ![FreeModel 深色模式](docs/images/ui-dark.png) |

---

## 核心理念：框架搭好，脏活交给 AI 助手

本地部署最耗时的从来不是启动按钮，而是**根据你自己的显卡/内存选引擎、下模型、配参数、踩 Windows 坑**。与其维护脆弱的硬编码安装器，FreeModel 提供：

1. **清晰的全便携框架（`{ROOT}`）**：引擎放 `engines\`，权重放 `models\`，下载中转放 `downloads\`，日志放 `logs\`，`launcher.json` 全程用 `{ROOT}` 占位符，整目录拷到任意盘都能直接用。
2. **完整的资源地图**：[资源地图与安装配置流程](docs/resources-and-setup.md) 整理了三大引擎官方地址、国内外模型下载源（HF / `hf-mirror.com` / ModelScope）、按显存选型表与扩展接入规范。
3. **开箱即用的 AI 部署提示词 + `AGENTS.md`**：内置 [AI 助手一键部署与扩展提示词](docs/ai-setup-prompts.md) 和根目录 [AGENTS.md](AGENTS.md)——把提示词直接发给你的 Claude Code / Codex / Cursor / Antigravity，让 AI 体检你的显卡后自动安装引擎、下载校验模型、写入 `launcher.json` 并配好 Agent 客户端。
4. **极致轻量的原生桌面端**：单文件 C# WinForms（零 Electron / 零 Node / 零 Python 依赖），支持浅色（暖象牙）/ 深色（冷石板蓝）双主题、沉浸式标题栏、显存/内存监控、内嵌实时日志、配置热重载。

---

## 快速开始

### 第 1 步：获取 FreeModel 并建好目录骨架

- **方式 A（下载预编译包）**：前往 [Releases](https://github.com/TingdeLiu/FreeModel/releases) 下载 `FreeModel-win-x64.zip`，解压到你空间充足的 SSD 目录（如 `D:\FreeModel\`）。
- **方式 B（源码 3 秒本地编译，无需 VS / SDK）**：Windows 10/11 自带 `.NET Framework 4.0` 编译器，直接运行：

```powershell
git clone https://github.com/TingdeLiu/FreeModel.git
cd FreeModel
powershell -ExecutionPolicy Bypass -File .\src\build.ps1
```

> 仅编译到指定目录且不建快捷方式：`.\src\build.ps1 -OutDir .\dist -NoShortcut`  
> **关于 Windows SmartScreen 提示**：本工具未购买商业代码签名证书，首次运行下载的 `.exe` 时系统可能弹蓝框提示，点「更多信息 → 仍要运行」即可，或直接用方式 B 从单文件源码本地编译。

初始化标准目录骨架（纯本地、不联网）：

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\init-workspace.ps1 -Root D:\FreeModel
```

### 第 2 步：用 AI 助手自动装引擎、下模型、接 Agent（推荐）

打开你常用的 AI 工具（Claude Code / Codex / Cursor / Antigravity 等），工作目录选 `D:\FreeModel`，直接复制 [docs/ai-setup-prompts.md](docs/ai-setup-prompts.md) 中的提示词即可完成：

1. **提示词 1**：体检显卡与内存 → 自动下载并验证 `llama.cpp`（或按需装 Strata / Basalt）到 `engines\`；
2. **提示词 2**：按显存推荐/下载指定模型（支持国内 `hf-mirror.com` 镜像与断点续传）→ 校验后移入 `models\` → 自动写入 `launcher.json`；
3. **提示词 3**：自动把 OpenCode / pi / dsh 接入本地 `http://127.0.0.1:8080/v1`（含看图声明与 Windows 沙箱权限检查）；
4. **提示词 4**：后续随时让 AI 扩展接入新引擎或新模型。

> 偏好纯手动安装？完整下载链接与步骤见 [docs/resources-and-setup.md](docs/resources-and-setup.md)。

### 第 3 步：启动使用

双击 `FreeModel.exe` → 选择「模型 / 推理引擎 / 上下文」→ 点 **「启动模型」** → 等状态灯变绿 → 选好代码目录 → 点 **「打开工具」**。修改 `launcher.json` 后直接点界面右上角 **「重载」** 即时生效。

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
- [AI 助手一键部署与扩展提示词](docs/ai-setup-prompts.md) — 4 套可直接复制的提示词，让你的 AI 工具自动完成安装与扩展
- [本地模型工作区规划指南](docs/workspace-layout.md) — 引擎与权重分离原则、NTFS 硬链接复用大文件、自动生成清单脚本
- [多引擎选型、实测数据与视觉配置](docs/engines-and-benchmarks.md) — RTX 5060 Ti 16 GB 上 Strata（171 tok/s）、Basalt NVFP4（206 tok/s）、llama.cpp（65 tok/s）实测对比与 VLM 双端看图配置
- [Windows 本地部署避坑清单](docs/windows-troubleshooting.md) — Basalt 内存保护拒答、MoE 换页掉速、`dsh` 沙箱 `Win32Error 5`、MSIX 重定向等真实避坑记录

---

## 仓库结构

```text
FreeModel/
├─ AGENTS.md                    # 给 AI 助手阅读的项目契约与 Windows 避坑规范
├─ src/
│  ├─ FreeModel.cs              # 桌面启动器全部源码（C# 5 WinForms）
│  ├─ app.manifest              # 高 DPI 与 Win10 视觉样式清单
│  └─ build.ps1                 # 零依赖本地编译脚本（内含四色矢量图标绘制）
├─ configs/                     # 便携版 launcher 及 OpenCode / pi / dsh 配置模板
├─ scripts/
│  ├─ init-workspace.ps1        # 一键建立 engines/models/downloads/logs 骨架
│  └─ inventory.ps1             # 模型目录扫描脚本（自动生成 MODELS.md）
├─ docs/                        # 资源地图、AI 部署提示词、实测数据与避坑指南
└─ .github/workflows/
   └─ release.yml               # 打 tag 自动构建并发布 GitHub Release
```

## License

[MIT](LICENSE)

# <img src="docs/images/icon.png" width="36" align="absmiddle" alt="FreeModel" /> FreeModel

**超轻量 Windows 本地模型工作台 + 多引擎实战部署指南。**

只需一个不到 **50 KB**、零第三方依赖的原生桌面程序，就能统一启停 **Strata / Basalt / llama.cpp** 等多种本地推理引擎，并一键把当前模型无缝接入 **OpenCode**、**pi**、**DeepSeek Harness (`dsh`)** 等现代编程 Agent。

| 浅色模式 | 深色模式 |
| :---: | :---: |
| ![FreeModel 浅色模式](docs/images/ui-light.png) | ![FreeModel 深色模式](docs/images/ui-dark.png) |

---

## 为什么做 FreeModel？

如果你在 Windows 本机同时折腾多个推理引擎和编程 Agent，通常会遇到这些痛点：
- 不同模型需要不同引擎（MoE 用 Strata/Basalt 跑 170–200 tok/s，稠密/VLM 用 llama.cpp），每次都要翻 `.bat` 命令行；
- 大家都占 `8080` 端口，切换模型要手动杀进程树、等端口释放；
- 切完模型后，OpenCode / pi / dsh 还要手动切参数或改 patch；
- 16 GB 显存 + 32 GB 内存机器上，显存和内存一不留神就爆掉掉速。

**FreeModel 把这些流程收敛进一个极简窗口：**

- **极致轻量，源码透明**：单文件 C# WinForms（约 1000 行），直接用 Windows 自带的 `.NET Framework 4.0` 编译器 `csc.exe` 编译，不依赖 Electron、Node 或 Python 运行时。
- **多引擎统一管理**：通过 `launcher.json` 自由接入 Strata、Basalt、llama.cpp 或任意 OpenAI 兼容本地服务，支持环境变量（`%USERPROFILE%`、`%LOCALAPPDATA%`）与相对路径。
- **三级联动选配 + 热重载**：按「模型 / 推理引擎 / 上下文」快速选择，界面内置「编辑配置」「重载」按钮，改完 `launcher.json` 即时生效。
- **实时状态与硬件监控**：每秒探测 `/v1/models` 就绪状态，每 3 秒通过 `nvidia-smi` 与系统 API 展示显存 / 内存占用，内嵌去 ANSI 颜色码的实时日志视图。
- **一键接入编程 Agent**：记住最近 10 个项目目录，优先用 Windows Terminal 拉起 OpenCode / pi / dsh，自动刷新注册表最新 `PATH`，并为 `dsh` 自动生成模型 `--patch` 配置。
- **浅色 / 深色双主题**：暖象牙浅色与深灰暗色一键切换，记住上次选中模型与窗口偏好；退出时可选「停止模型退出」或「保留模型在后台继续运行」。

---

## 快速开始

### 方式 A：直接下载预编译版（推荐）

1. 前往 [Releases](https://github.com/TingdeLiu/FreeModel/releases) 下载 `FreeModel-win-x64.zip` 并解压。
2. 双击 `FreeModel.exe`（首次启动会自动从 `launcher.example.json` 生成同目录的 `launcher.json`）。
3. 点击界面右上角 **「编辑配置」**，将 `exe`、`args`、`cwd` 改为你本机的引擎与模型路径，保存后点击 **「重载」** 即可。

> **关于 Windows SmartScreen 提示**：本工具为个人开源项目，未购买商业代码签名证书，首次运行下载的 `.exe` 时 Windows 可能会提示「Windows 已保护你的电脑」。点击「更多信息 → 仍要运行」即可，或者直接用下方「方式 B」3 秒本地自行编译。

### 方式 B：从源码一键本地编译（无需安装 VS / SDK）

Windows 10 / 11 自带 `.NET Framework 4.0` 编译器，克隆仓库后直接执行：

```powershell
git clone https://github.com/TingdeLiu/FreeModel.git
cd FreeModel
powershell -ExecutionPolicy Bypass -File .\src\build.ps1
```

脚本会自动生成图标、编译 `src\FreeModel.exe`，并在桌面与开始菜单创建「FreeModel」快捷方式。  
如不想创建快捷方式或想输出到指定目录：

```powershell
powershell -ExecutionPolicy Bypass -File .\src\build.ps1 -OutDir .\dist -NoShortcut
```

---

## 配置文件说明

### 1. 启动器配置（`launcher.json`）

参考 [configs/launcher.example.json](configs/launcher.example.json)，字段含义如下：

| 字段 | 说明 |
| --- | --- |
| `port` | 本地服务监听端口（默认 `8080`） |
| `defaultDir` | 每次打开启动器时默认选中的工作目录，支持 `%USERPROFILE%` 等环境变量 |
| `logDir` | 日志存放目录，支持相对路径（默认 `logs`）或绝对路径 |
| `models[].name` | 展示名称（含备注标签） |
| `models[].model` | 模型分组名（对应第一列下拉框） |
| `models[].id` | 对外暴露的模型 ID，用于匹配 `/v1/models` 并传给 OpenCode / pi / dsh |
| `models[].engine` | 引擎名称（对应第二列下拉框） |
| `models[].context` | 上下文长度标签（对应第三列下拉框） |
| `models[].exe` / `args` / `cwd` | 引擎可执行文件、启动参数与工作目录（均支持 `%ENV%` 展开） |
| `models[].readyTimeout` | 启动超时时间（秒，默认 `300`） |

### 2. 编程 Agent 接入配置

将对应模板复制到本机配置目录，即可把 `http://127.0.0.1:8080/v1` 注册为 `local` provider：

| 工具 | 模板文件 | 本机配置路径 |
| --- | --- | --- |
| **OpenCode** | [configs/opencode.example.json](configs/opencode.example.json) | `%USERPROFILE%\.config\opencode\opencode.json` |
| **pi** | [configs/pi-models.example.json](configs/pi-models.example.json) | `%USERPROFILE%\.pi\agent\models.json` |
| **DeepSeek Harness (`dsh`)** | [configs/dsh-patch.example.yml](configs/dsh-patch.example.yml) | `%USERPROFILE%\.dsh\cordis.patch.yml` |

---

## 实战文档与实测数据

本仓库同时整理了消费级 Windows 显卡（RTX 5060 Ti 16 GB + 32 GB RAM）上的本地模型部署经验：

- [本地模型工作区规划指南](docs/workspace-layout.md) — 引擎与权重分离原则、硬链接防重复占空间、自动生成清单脚本 [scripts/inventory.ps1](scripts/inventory.ps1)
- [多引擎选型、实测数据与视觉配置](docs/engines-and-benchmarks.md) — Qwen4-35B-A3B 在 Strata（171 tok/s）、Basalt NVFP4（206 tok/s）、llama.cpp（65 tok/s）上的速度/质量对比，以及 VLM 看图双端配置
- [Windows 本地部署避坑清单](docs/windows-troubleshooting.md) — Basalt 内存保护拒答、MoE 换页掉速、`dsh` 沙箱 `Win32Error 5` ACL 权限、MSIX 路径虚拟化等高频坑位

---

## 目录结构

```text
FreeModel/
├─ src/
│  ├─ FreeModel.cs              # 桌面启动器全部源码（C# 5 WinForms）
│  ├─ app.manifest              # 高 DPI 与 Win10 兼容清单
│  └─ build.ps1                 # 零依赖本地编译脚本
├─ configs/                     # 启动器及 OpenCode / pi / dsh 配置模板
├─ scripts/
│  └─ inventory.ps1             # 模型目录扫描脚本（自动生成 MODELS.md）
├─ docs/                        # 部署规划、引擎实测与 Windows 避坑指南
└─ .github/workflows/
   └─ release.yml               # 打 tag 自动构建并发布 GitHub Release
```

## License

[MIT](LICENSE)

# AI 助手一键部署与扩展提示词

FreeModel 的设计理念是：**仓库把目录规范、资源清单和启动框架搭好，繁琐的下载、装引擎、改配置直接交给你的 AI 助手（Claude Code / Codex / Cursor / Antigravity / OpenCode 等）按你本机硬件自动完成。**

在你的目标工作区目录（例如 `D:\FreeModel`）打开任意带终端能力的 AI 工具，按需复制以下提示词即可。

---

## 提示词 0：零基础一步到位（带仓库地址，从零装到能用）

> 还没克隆仓库也没关系，直接发给你的 AI 助手即可全自动完成。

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

---

## 提示词 1：环境体检 + 初始化目录 + 安装推理引擎

> 适合第一次部署：让 AI 先检测你的显卡/显存/内存，再自动安装最合适的便携推理引擎。

```text
请帮我在当前目录初始化 FreeModel 本地模型工作区，并安装最适合我这台 Windows 电脑的推理引擎。

请严格按以下步骤执行：
1. 环境体检：运行 `nvidia-smi` 和系统内存检查，告诉我显卡型号、显存大小、系统内存大小，以及当前盘剩余空间。
2. 目录初始化：按 FreeModel 规范建立 `engines\`、`models\`、`downloads\`、`logs\` 目录（引擎放 `engines\`，权重放 `models\`，下载中转放 `downloads\`，不要把权重混进 `engines\`）。
3. 引擎安装（默认优先安装便携版 `llama.cpp`；如果我是 NVIDIA 16GB+ 显存想跑 MoE 或 RTX 50 系 Blackwell 显卡，也请说明是否建议额外装 Strata / Basalt）：
   - 从 `ggml-org/llama.cpp` 最新 Releases 获取对应我显卡的 Windows 便携主程序包和 `cudart` 运行库包（无需安装全局 CUDA Toolkit）。
   - 下载到 `downloads\`，校验 SHA-256 后合并解压到 `engines\llama.cpp\app\`。
   - 运行 `engines\llama.cpp\app\llama-server.exe --list-devices` 验证能正确识别 GPU。
4. 完成后汇报安装结果、实测 GPU 设备列表，并按我的显存和内存推荐 2 个最适合我下载的开源模型及量化版本。
```

---

## 提示词 2：下载指定模型 + 校验 + 自动写入 `launcher.json`

> 把方括号 `[...]` 里的内容替换成你想下的模型（也可以直接说「按我刚才的显存推荐一个最合适的编码模型」）。

```text
请帮我挑选、下载本地模型并接入 FreeModel 启动器：
- 目标模型或用途：[填写模型名，或写「按我的显存推荐编码/通用模型」]

请先不要直接下载，先检查我的显存、内存与磁盘空间，然后给我列出选项（每项标注「推荐」及理由）让我确认：
1. 模型与量化档位（标注预计文件大小、显存/内存占用和预估速度）
2. 模型版本：官方原版（推荐）/ 社区去拒答版（如 abliterated，如有）
3. 下载源：Hugging Face 直连 / 国内镜像 https://hf-mirror.com / ModelScope
4. 视觉支持：如该模型支持看图，是否一并下载 mmproj（推荐）

等我确认后，严格遵循 FreeModel 规范执行：
1. 先用 `hf download` 或 `aria2c`（支持断点续传）下载到 `downloads\<模型名>-<量化>\`，不要直接下载到 `models\`。
2. 确认文件完整无 `.part` / `.aria2` 残留后，将整个文件夹移动到 `models\<模型名>-<量化>\`（分片与 `mmproj` 放同一文件夹）。
3. 在根目录的 `launcher.json`（若不存在先从 `launcher.example.json` 复制）中追加配置：路径统一使用 `{ROOT}\...`，`id` 与 `--alias` 一致，VLM 加 `--mmproj "..." --no-mmproj-offload`。
4. 若存在 `scripts\inventory.ps1`，运行一次刷新 `MODELS.md`。
5. 试启动一次服务，确认 `http://127.0.0.1:8080/v1/models` 返回 200 后停掉服务，告诉我可在 FreeModel 点「重载」使用。
```

---

## 提示词 3：一键把 OpenCode / pi / dsh 接入本地模型

> 配完引擎和模型后，把你的编程 Agent 工具一次性接上 `http://127.0.0.1:8080/v1`。

```text
请读取当前目录的 `launcher.json` 中已配置的本地模型清单，帮我把 [OpenCode / pi / DeepSeek Harness (dsh)，保留你用的] 接入本地服务 `http://127.0.0.1:8080/v1`。

要求：
1. 参考仓库 `configs/` 下的对应模板（`opencode.example.json` / `pi-models.example.json` / `dsh-patch.example.yml`），不要覆盖我已有的云端 provider 配置，只新增或更新名为 `local` 的 provider。
2. `models` 列表与 `launcher.json` 中的 `id` 和上下文长度保持逐字一致。
3. 对于带 `--mmproj` 或 `--vision` 的看图模型，务必在客户端配置里声明图片输入能力（OpenCode 的 `modalities.input`、pi 的 `input`、dsh 的 `input: [text, image]`），否则工具不会把图片发给本地模型。
4. 如果我要用 `dsh`：
   - 帮我确认是否已设置用户环境变量 `LOCAL_LLM_API_KEY=local`；
   - 检查我的常用代码目录 [例如 D:\Github] 当前用户是否有「完全控制」ACL 权限（避免 `dsh` Windows 沙箱报 `SetNamedSecurityInfoW Win32Error 5`），修改权限前先用 `icacls /save` 备份原 ACL。
5. 改完后校验 JSON/YAML 语法并列出改动摘要。
```

---

## 提示词 4：扩展接入新推理引擎（如 Basalt / Strata / Ollama / vLLM）

> 当你想接入新引擎、或把已有模型换用更快的引擎时使用。

```text
我想在 FreeModel 里新增/扩展一个推理引擎：[例如 Basalt / Strata / vLLM / 新版 llama.cpp]。

请帮我：
1. 查阅该引擎最新官方文档或 Release，按 FreeModel 规范将其安装到 `{ROOT}\engines\<引擎名>\`（尽量采用便携版或独立 `.venv`，不要污染全局 Python / 系统环境，也不要把模型权重放进 `engines\`）。
2. 如果该引擎需要复用 `models\` 里已有的大文件（如 `mmproj` 或分片 GGUF），使用 Windows NTFS `New-Item -ItemType HardLink` 建硬链接而不是复制，避免浪费磁盘空间。
3. 在 `launcher.json` 中新增对应的启动项，保证：
   - 监听 `127.0.0.1:8080` 且提供 OpenAI 兼容的 `/v1/models` 接口；
   - 所有路径使用 `{ROOT}` 占位符；
   - 如是 Basalt 且本机内存 ≤ 32 GB，务必加上 `--resident-budget-gib 6` 防止低内存拒答；
   - 如是 Strata，注意组件目录独立配置，避开 MSIX 虚拟化路径。
4. 实测拉起服务并验证 `/v1/models` 返回 200 与一次简单对话请求成功，最后停止测试进程并总结新配置用法。
```

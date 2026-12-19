# AI 助手一键部署与扩展提示词

FreeModel 的设计理念是：**仓库把目录规范、资源清单和启动框架搭好，繁琐的下载、装引擎、改配置直接交给你的 AI 助手（Claude Code / Codex / Cursor / Antigravity / OpenCode 等）按你本机硬件自动完成。**

在你的目标工作区目录（例如 `D:\FreeModel`）打开任意带终端能力的 AI 工具，按需复制以下提示词即可。

---

## 提示词 0：零基础一步到位（带仓库地址，从零装到能用）

> 还没克隆仓库也没关系，直接发给你的 AI 助手即可全自动完成。

```text
请参考 https://github.com/TingdeLiu/FreeModel（先阅读仓库中的 AGENTS.md 和 docs/resources-and-setup.md），帮我在这台 Windows 电脑上从零部署 FreeModel 本地模型工作台：
1. 先检查我的显卡型号、显存、系统内存和各盘剩余空间，推荐一个合适的便携根目录（如 D:\FreeModel）并让我确认。
2. 将 FreeModel 放到该目录，运行 src\build.ps1 编译 FreeModel.exe（并建桌面快捷方式），初始化 engines\、models\、downloads\、logs\ 目录。
3. 根据我的硬件安装最合适的便携推理引擎到 engines\（默认优先 llama.cpp 便携版；若为 16GB+ 显存或 RTX 50 系显卡可给出 Strata / Basalt 建议），并验证 GPU 识别正常。
4. 按我的显存推荐并下载 1 个最适合日常编码的开源模型（国内网络请使用 https://hf-mirror.com 镜像，先下到 downloads\ 校验完整后再移入 models\），写入使用 {ROOT} 路径的 launcher.json，并试启动确认 http://127.0.0.1:8080/v1/models 返回正常。
5. 检查我本机是否安装了 OpenCode / pi / DeepSeek Harness (dsh)，如果有，帮我把 http://127.0.0.1:8080/v1 接入为 local provider（含看图声明与 Windows 权限检查）。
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
请帮我下载本地模型并接入 FreeModel 启动器：
- 目标模型：[填写模型名或 Hugging Face 仓库，例如 unsloth/Qwen3VL-8B-Instruct-GGUF 或 Qwen3.8-27B]
- 网络环境：[直连 Hugging Face / 需要国内镜像 https://hf-mirror.com]

请严格遵循 FreeModel 规范执行：
1. 不要直接下载到 `models\`。先用 `hf download` 或 `aria2c`（支持断点续传）下载到 `downloads\<模型名>-<量化>\`。
2. 如果是 VLM 多模态模型，一并下载对应的 `mmproj-*.gguf` 到同一文件夹；如果是分片 GGUF，下载全部对应分片。
3. 确认文件完整无 `.part` / `.aria2` 残留后，将整个文件夹移动到 `models\<模型名>-<量化>\`。
4. 在根目录的 `launcher.json`（若不存在先从 `launcher.example.json` 复制）中追加一条模型配置：
   - 路径统一使用 `{ROOT}\engines\...` 和 `{ROOT}\models\...`（保持便携）；
   - `id` 与启动参数中的 `--alias` 保持一致；
   - VLM 模型加上 `--mmproj "..." --no-mmproj-offload` 把视觉编码器放 CPU 省显存；
   - 根据我的显存设置合理的 `--ctx-size` 和 `--cache-type-k q8_0 --cache-type-v q8_0`。
5. 如果仓库里有 `scripts\inventory.ps1`，运行一次刷新 `MODELS.md`。
6. 最后试启动一次服务，确认 `http://127.0.0.1:8080/v1/models` 返回 200 后停掉服务，告诉我可以在 FreeModel 点「重载」直接使用了。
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

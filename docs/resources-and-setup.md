# 资源地图与安装配置流程

FreeModel 采用 **「单根目录全便携 + 引擎权重分离」** 框架。你可以直接按本页手动安装，也可以把 [ai-setup-prompts.md](ai-setup-prompts.md) 中的提示词复制给你的 AI 助手（Claude Code / Codex / Cursor / Antigravity 等），让它根据你的显卡与内存自动完成全部配置。

---

## 一、推荐目录布局（`{ROOT}` 全便携）

建议在任意大容量 SSD 上建一个根目录（例如 `D:\FreeModel\`），把 `FreeModel.exe` 直接放在根下：

```text
{ROOT}\                                # 例如 D:\FreeModel\（可整目录搬盘）
├─ FreeModel.exe                       # 桌面启动器主程序
├─ launcher.json                       # 启动清单（使用 {ROOT} 变量，换盘免改）
├─ MODELS.md                           # 模型清单（scripts\inventory.ps1 生成）
├─ engines\                            # 【只放推理引擎程序，绝不放权重】
│  ├─ llama.cpp\app\                   # llama-server.exe + 便携 CUDA DLL
│  ├─ Strata\terminal\                 # Strata 引擎源码 + 独立 .venv
│  ├─ Strata-data\                     # Strata 组件（components\）与 packs\
│  └─ basalt\bin\                      # basalt.exe + CUDA 13 DLL
├─ models\                             # 【只放完整校验后的权重，一模型一目录】
│  ├─ <模型名>-<量化>\                  # 单文件 / 分片 GGUF + 同目录 mmproj
│  └─ <模型名>-Basalt\                  # .basalt 打包权重
├─ downloads\                          # 【下载中转区】未下完文件绝不放进 models\
└─ logs\                               # 启动器与模型运行日志
```

快速创建目录骨架（不联网）：

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\init-workspace.ps1 -Root D:\FreeModel
```

---

## 二、核心资源地址一览

### 1. 推理引擎（按上手难度排序）

| 引擎 | 适用场景 | 硬件要求（Windows） | 官方资源地址 | 解压 / 安装位置 |
| --- | --- | --- | --- | --- |
| **llama.cpp**（新手首选） | 最通用，几乎所有 GGUF 对话与 VLM 模型都能跑 | 任意 NVIDIA（CUDA）/ AMD（Vulkan·HIP）/ Intel（Vulkan·SYCL）/ CPU | https://github.com/ggml-org/llama.cpp/releases | `{ROOT}\engines\llama.cpp\app\` |
| **Strata**（MoE 主力） | 显存+内存智能专家调度 + MTP 加速（4–6 GB 显存起步） | NVIDIA RTX 20/30/40/50 系；AMD RX 7700–7900 / 9060–9070 / AI PRO R9700 / Strix Halo | https://github.com/Niko1221/Strata/releases | `{ROOT}\engines\Strata\` + `{ROOT}\engines\Strata-data\` |
| **Basalt**（长文极速） | 原生 NVFP4，生成 ~206 tok/s，32K 长文读入 ~4,570 tok/s | 仅限 NVIDIA RTX 50 系 Blackwell（`sm_120`）+ CUDA 13 + Python 3.12+ | https://github.com/jesdga95/basalt/releases | `{ROOT}\engines\basalt\` |
| **vLLM**（经 WSL2） | 直跑 HF `safetensors` / FP8 / AWQ、多卡并行、多 Agent 高并发 | 通过 **WSL2 (Ubuntu)** 使用 NVIDIA / AMD GPU（建议 24 GB+ 显存或双卡） | https://github.com/vllm-project/vllm | WSL2 `.venv` + `{ROOT}\models\hf\` |

> **`llama.cpp` Windows 便携版注意**：NVIDIA 用户需同时下载主程序包（`llama-b*-bin-win-cuda-*-x64.zip`）与运行库包（`cudart-llama-bin-win-cuda-*-x64.zip`）**合并解压到 `app\` 目录**；AMD / Intel 显卡用户可直接下 `bin-win-vulkan` 便携包。

### 2. 模型下载源与常用工具

| 资源 / 工具 | 说明 | 地址 / 安装命令 |
| --- | --- | --- |
| **Hugging Face** | GGUF 主流来源（推荐 Unsloth / 官方量化） | https://huggingface.co |
| **HF Mirror（国内镜像）** | 无法直连 HF 时设置 `$env:HF_ENDPOINT = "https://hf-mirror.com"` | https://hf-mirror.com |
| **ModelScope（魔搭）** | 国内高速模型库 | https://modelscope.cn |
| **`hf` CLI** | 官方断点续传下载器（推荐日常单/少文件） | `pip install -U huggingface_hub` |
| **`aria2c`** | 多线程断点续传 + 自动 SHA-256 校验（推荐超大/分片 GGUF） | `winget install aria2.aria2` |

### 3. 编程 Agent 客户端（全部支持接入 `http://127.0.0.1:8080/v1`）

| 工具 | 官网 / 仓库 | 本地配置文件路径 | FreeModel 模板 |
| --- | --- | --- | --- |
| **OpenCode** | https://opencode.ai | `%USERPROFILE%\.config\opencode\opencode.json` | [configs/opencode.example.json](../configs/opencode.example.json) |
| **pi** | https://github.com/badlogic/pi-mono | `%USERPROFILE%\.pi\agent\models.json` | [configs/pi-models.example.json](../configs/pi-models.example.json) |
| **DeepSeek Harness (`dsh`)** | `npm i -g @deepseek-ai/dsh` | `%USERPROFILE%\.dsh\cordis.patch.yml` | [configs/dsh-patch.example.yml](../configs/dsh-patch.example.yml) |

---

## 三、按电脑配置选引擎与模型参考

| 本机配置 | 推荐起步方案 | 推荐引擎 |
| --- | --- | --- |
| **无独显 / 核显（16–32 GB 内存）** | 4B–8B `Q4_K_M`（如 Qwen3VL-8B） | `llama.cpp`（CPU / Vulkan） |
| **6–8 GB 显存 / 16–32 GB 内存** | 7B–9B `Q4_K_M`；32 GB 内存可试 Strata `Inkling 2 Mini` / `Qwen4 Compact` | `llama.cpp` / `Strata` |
| **12 GB 显存 / 16–32 GB 内存** | `Qwen4-35B-A3B Compact`（11.5 GB）/ `Inkling 2 Mini SQ-10` / 14B `Q4_K_M` / `Gemma-4-26B-A4B Q4_0` | `Strata` / `llama.cpp` |
| **16 GB 显存 / 32 GB 内存** | `Qwen4-35B-A3B`（`UD-IQ4_XS` / `NVFP4`）主力 + `Qwen3.8-27B` 备用 | `Strata` / `Basalt`（RTX 50）/ `llama.cpp` |
| **24 GB+ 显存 / 多卡** | `Qwen4 Balanced/Ultra`、`UD-Q4_K_XL`、32B–35B `Q4_K_M`–`Q6_K` 或 HF 原版 `safetensors`（FP8 / AWQ） | `Strata` / `Basalt`（RTX 5090）/ `llama.cpp` / **`vLLM`（WSL2）** |
| **8–16 GB 显存 + 64–128 GB 内存** | `Hy4-Flash SQ-64/96/128`、`Qwen3.8-Flash-Next`、`DeepSeek-V4.1-Flash` | `Strata` / `Basalt`（RTX 50） |

---

## 四、如何扩展新引擎或新模型

FreeModel 不绑定任何特定推理框架——只要能监听 `127.0.0.1:<port>` 并提供 OpenAI 兼容的 `/v1/models` 与 `/v1/chat/completions` 接口（如 **Ollama、vLLM、SGLang、KoboldCpp、LM Studio CLI**），都可以直接接入：

1. 将新引擎放入 `{ROOT}\engines\<新引擎名>\`；
2. 将模型先下载到 `{ROOT}\downloads\`，校验通过后移入 `{ROOT}\models\<模型名>-<量化>\`；
3. 在 FreeModel 点击 **「编辑配置」**，向 `launcher.json` 的 `models` 数组追加一条对象（使用 `{ROOT}` 相对化路径），保存后点 **「重载」** 即可生效。

#### 示例：通过 `wsl.exe` 接入 WSL2 里的 vLLM

WSL2 会自动把 `127.0.0.1:8080` 映射回 Windows，因此在 `launcher.json` 里直接调用 `wsl.exe` 即可由 FreeModel 统一启停、探测与查看日志：

```json
{
  "name": "Qwen3-8B（vLLM WSL2）",
  "model": "Qwen3-8B",
  "id": "Qwen3-8B",
  "engine": "vLLM (WSL2)",
  "context": "32K",
  "note": "通过 WSL2 Ubuntu 里的 vLLM 运行 HF 原版 safetensors。",
  "exe": "C:\\Windows\\System32\\wsl.exe",
  "args": "-d Ubuntu-24.04 -- ~/.venv-vllm/bin/vllm serve /mnt/d/FreeModel/models/hf/Qwen3-8B --port 8080 --served-model-name Qwen3-8B",
  "cwd": "{ROOT}",
  "readyTimeout": 180
}
```

> 懒得手改 JSON？直接把 [ai-setup-prompts.md](ai-setup-prompts.md) 中的对应提示词发给你的 AI 助手即可。

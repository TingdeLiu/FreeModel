# <img src="docs/images/icon.png" width="36" align="absmiddle" alt="FreeModel" /> FreeModel

**English** | [简体中文](README_CN.md)

**Ultra-lightweight Windows local LLM workbench & AI-assisted multi-engine deployment framework.**

A single **~65 KB**, zero-dependency native Windows desktop app to start, stop, and switch between **Strata**, **Basalt**, **llama.cpp**, or any OpenAI-compatible local server inside a portable `{ROOT}` workspace — and launch **OpenCode**, **pi**, or **DeepSeek Harness (`dsh`)** against your active local model in one click.

| Light Mode | Dark Mode |
| :---: | :---: |
| ![FreeModel Light Mode](docs/images/ui-light-en.png) | ![FreeModel Dark Mode](docs/images/ui-dark-en.png) |

---

## Why FreeModel?

Running local LLMs on Windows for coding agents usually means juggling separate `.bat` scripts across engines, fighting port `8080` conflicts, editing JSON configs by hand, and watching 16 GB VRAM / 32 GB RAM machines silently swap to disk.

**FreeModel solves this with a clean, AI-native workflow:**

1. **Portable `{ROOT}` Workspace Layout**: Engines go in `engines\`, weights in `models\`, partial downloads in `downloads\`, logs in `logs\`. `launcher.json` supports `{ROOT}` and Windows `%ENV%` variables so you can move the entire folder to another drive without editing a single path.
2. **One-Prompt Interactive AI Setup**: Instead of maintaining brittle installers, FreeModel ships with [AGENTS.md](AGENTS.md), a complete [Windows Deployment Guide](docs/guide-en.md), and [Interactive AI Setup Prompts](docs/ai-setup-prompts.md). Paste one prompt into your AI coding assistant and let it inspect your GPU/RAM, propose tailored recommendations, and install everything for you.
3. **~65 KB Native Windows App (Zero Dependencies)**: Built in single-file C# WinForms compiled directly with Windows' built-in `.NET Framework 4.0` (`csc.exe`) — no Electron, no Node, no Python runtime required.
4. **Built-in Quality-of-Life Tools**:
   - **Bilingual UI (`EN / 中文`)**: Automatically follows your Windows UI language on first launch, with a one-click `EN / 中文` switcher in the top bar (no restart needed).
   - **Graphical `+ Add Model` Wizard**: Auto-scans `models\` for `.gguf` / `.basalt` weights, auto-detects same-folder `mmproj*.gguf` vision projectors, and writes portable `{ROOT}` entries into `launcher.json`.
   - **Real-time Health & Telemetry**: 1-second `/v1/models` health probing, 3-second VRAM/RAM readout (`nvidia-smi` + Win32), and **port conflict process detection** (shows exact process name + PID when port `8080` is occupied).
   - **One-Click `Copy Diagnostics`**: Copies version, hardware stats, active config, path checks, and recent logs as Markdown ready to paste into your AI assistant.
   - **On-Demand `Update` Checker**: Zero background network calls; checks GitHub's latest release tag only when clicked.
   - **Warm Ivory Light & Cool Slate-Blue Dark Themes** with native Windows immersive dark titlebar and custom flat controls.

---

## Quick Start

### Easiest Way: Paste One Prompt to Your AI Assistant (Recommended)

Open your favorite terminal-capable AI assistant (**Claude Code / Codex / Cursor / Antigravity / OpenCode**) and paste this prompt. It reads [AGENTS.md](AGENTS.md) and [docs/guide-en.md](docs/guide-en.md), checks your hardware, and guides you interactively with tailored recommendations before downloading anything:

```text
Please refer to https://github.com/TingdeLiu/FreeModel (read AGENTS.md and docs/guide-en.md first) and help me deploy the FreeModel local LLM workbench on this Windows PC using an interactive wizard flow.

Before downloading large files or modifying system settings, run a read-only environment check and present each choice with clear options and a "(Recommended)" pick tailored to my hardware:

1. Environment check (read-only): detect my GPU model, VRAM, system RAM, free disk space per drive, whether Hugging Face is reachable directly, and whether OpenCode / pi / dsh are installed.
2. Interactive confirmation (wait for my reply before proceeding):
   - Portable workspace root ({ROOT}): recommend a drive/folder with ample SSD space (e.g. D:\FreeModel)
   - Inference engine(s): recommend llama.cpp / Strata / Basalt based on my GPU (multi-select)
   - Model & quantization: suggest 2–3 tiers with estimated VRAM/RAM/speed, and ask whether I prefer the standard official release (Recommended) or a community abliterated/uncensored variant, plus mmproj if VLM
   - Download source: Hugging Face direct / mirror (https://hf-mirror.com) / ModelScope
   - Coding agent integrations: OpenCode / pi / DeepSeek Harness (dsh) / skip for now
3. After I confirm, execute per FreeModel conventions: compile FreeModel.exe, initialize engines\ / models\ / downloads\ / logs\, install selected engine(s) and verify GPU detection, download and verify weights into models\, write portable {ROOT} entries in launcher.json, verify http://127.0.0.1:8080/v1/models returns 200, and configure selected agents (preserving existing cloud providers; ask and back up ACLs before modifying any dsh folder permissions).
```

---

### Manual Install / Build from Source

- **Prebuilt Release**: Download `FreeModel-win-x64.zip` from [Releases](https://github.com/TingdeLiu/FreeModel/releases) and extract it to an SSD folder (e.g., `D:\FreeModel\`).
- **Build from Source in 3 Seconds (No Visual Studio or SDK needed)**: Windows 10/11 includes `.NET Framework 4.0`'s `csc.exe`:

```powershell
git clone https://github.com/TingdeLiu/FreeModel.git
cd FreeModel
powershell -ExecutionPolicy Bypass -File .\src\build.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\init-workspace.ps1
```

> Portable build without shortcuts: `.\src\build.ps1 -OutDir .\dist -NoShortcut`  
> **Note on Windows SmartScreen**: Because this indie open-source binary is unsigned, Windows may show a SmartScreen warning on first launch. Click **More info → Run anyway**, or compile locally from the single-file C# source in 3 seconds using the command above.

---

## Which Engine & Model Fit Your PC?

### 1. Supported Inference Engines (Windows)

| Engine | Supported Hardware (Windows) | Best For | Official Releases |
| --- | --- | --- | --- |
| **llama.cpp** | **Universal**: NVIDIA (CUDA), AMD (Vulkan / HIP), Intel (Vulkan / SYCL), CPU-only (AVX2/AVX-512) | Broadest day-1 GGUF & VLM compatibility on any PC | [GitHub Releases](https://github.com/ggml-org/llama.cpp/releases) |
| **Strata** | NVIDIA **RTX 20 / 30 / 40 / 50 series** (starts at 4–6 GB VRAM); AMD **RX 7700–7900 / 9060–9070 / AI PRO R9700 / Strix Halo** | Fast MoE expert offloading (VRAM + RAM) + MTP drafting | [GitHub Releases](https://github.com/Niko1221/Strata/releases) |
| **Basalt** | **NVIDIA RTX 50-series (Blackwell `sm_120`) ONLY** + CUDA 13 + Python 3.12+ | Fastest native NVFP4 decode & long-context prefill | [GitHub Releases](https://github.com/jesdga95/basalt/releases) |
| **vLLM** *(via WSL2)* | NVIDIA / AMD GPUs via **WSL2 (Ubuntu)** (recommended for **24 GB+ VRAM / multi-GPU**) | Native HF `safetensors` / FP8 / AWQ, tensor parallelism & high-concurrency batching | [GitHub Repo](https://github.com/vllm-project/vllm) |

### 2. Recommended Setup by Hardware Tier

| Your Hardware | Recommended Engine(s) | Suggested Models & Quants | Tips |
| --- | --- | --- | --- |
| **CPU-only / Integrated GPU** (16–32 GB RAM) | `llama.cpp` (CPU or Vulkan) | 4B–8B `Q4_K_M` (e.g., Qwen3VL-8B) | Use `bin-win-vulkan` for AMD/Intel iGPUs |
| **6–8 GB VRAM** (RTX 20/30/40/50 6–8G, AMD/Intel 8G) + 16–32 GB RAM | `llama.cpp` (CUDA / Vulkan); `Strata` if 32 GB RAM | 7B–9B `Q4_K_M`; with 32 GB RAM try Strata `Inkling 2 Mini` / `Qwen4 Compact` | Add `--no-mmproj-offload` for VLMs to save VRAM |
| **12 GB VRAM** (RTX 3060 / 4070 / 5070, RX 7700 XT) + 16–32 GB RAM | `Strata` or `llama.cpp` | Strata: `Qwen4-35B-A3B Compact` (11.5 GB) / `Inkling 2 Mini SQ-10`; llama.cpp: 14B `Q4_K_M` / `Gemma-4-26B-A4B Q4_0` | Sweet spot for 14B dense or 26B–35B MoE |
| **16 GB VRAM** (RTX 4060 Ti 16G / 4080 / 5060 Ti 16G / 5070 Ti, RX 7800/9070 XT) + 32 GB RAM | `Strata` primary; `Basalt` (**RTX 50-series**); `llama.cpp` backup | Strata: `Qwen4-35B-A3B UD-IQ4_XS` (128K); Basalt: `Qwen4 NVFP4`; llama.cpp: `Qwen3.8-27B` | Add `--resident-budget-gib 6` for Basalt on 32 GB RAM |
| **24 GB+ VRAM / Multi-GPU** (RTX 3090 / 4090 / 5090, RX 7900 XTX) + 32–64 GB RAM | `Strata` / `Basalt` (RTX 5090) / `llama.cpp` / **`vLLM` (WSL2)** | Strata: `Qwen4 Balanced/Ultra`, `UD-Q4_K_XL`; llama.cpp: 32B–35B `Q4_K_M`–`Q6_K`; **vLLM**: HF `safetensors` / FP8 / AWQ | Use `vLLM` (WSL2) for multi-GPU tensor parallelism or multi-agent concurrency |
| **High-RAM MoE Rig** (8–16 GB VRAM + 64–128 GB RAM) | `Strata` / `Basalt` (RTX 50-series) | Strata: `Hy4-Flash SQ-64/96/128`, `Qwen3.8-Flash-Next`; Basalt: `DeepSeek-V4.1-Flash` | Leverage large system RAM for flagship MoE models |

---

## Real-World Windows Benchmarks (RTX 5060 Ti 16 GB + 32 GB RAM)

Same machine, same model (**Qwen4-35B-A3B**, 128K context where supported, `int8` KV cache):

| Engine & Config | Decode (median) | Prefill (~32K tok) | Peak VRAM | Peak RAM | Hard Benchmark (16 tasks × 2) |
| --- | --- | --- | --- | --- | --- |
| **llama.cpp (tuned)** | 64.9 tok/s | 1,826 tok/s | 14.9 GB | 30.7 GB | 16 / 16 (1 round) |
| **Strata (`UD-IQ4_XS`, MTP)** | **171.5 tok/s** | 2,867 tok/s | 14.8 GB | 30.3 GB | **31.8 / 32 (99%)** |
| **Basalt 0.7 (`NVFP4`, `-r 6`)** | **206.0 tok/s** | **4,574 tok/s** | 15.0 GB | 28.8 GB | 31 / 32 (97%) |

## Documentation

- **[Complete Windows Deployment Guide (English)](docs/guide-en.md)** — `{ROOT}` workspace layout, official engine resources, hardware picks, vision (`mmproj` / `--vision`) setup, and Windows troubleshooting checklist
- **Detailed Chinese Guides**：[资源地图与安装流程](docs/resources-and-setup.md) · [AI 部署提示词](docs/ai-setup-prompts.md) · [目录与硬链接规范](docs/workspace-layout.md) · [多引擎实测与看图配置](docs/engines-and-benchmarks.md) · [Windows 避坑清单](docs/windows-troubleshooting.md)

---

## Repository Structure

```text
FreeModel/
├─ README.md / README_CN.md     # English default / Simplified Chinese README
├─ AGENTS.md                    # AI assistant contract & interactive setup rules
├─ src/
│  ├─ FreeModel.cs              # Entire desktop launcher source (C# 5 WinForms, EN/ZH)
│  ├─ app.manifest              # High-DPI & Win10 visual styles manifest
│  └─ build.ps1                 # Zero-dependency build script & vector icon generator
├─ configs/                     # Portable launcher + OpenCode / pi / dsh templates
├─ scripts/
│  ├─ init-workspace.ps1        # Creates engines/models/downloads/logs skeleton
│  └─ inventory.ps1             # Scans models/ and generates MODELS.md
├─ docs/                        # English guide, Chinese deep-dives, prompts & screenshots
└─ .github/workflows/
   └─ release.yml               # Tag-triggered Windows build & GitHub Release CI
```

## License

[MIT](LICENSE)

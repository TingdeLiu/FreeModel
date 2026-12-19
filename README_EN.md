# <img src="docs/images/icon.png" width="36" align="absmiddle" alt="FreeModel" /> FreeModel

[中文](README.md) | **English**

**Ultra-lightweight Windows local LLM workbench & AI-assisted multi-engine deployment framework.**

A single **~60 KB**, zero-dependency native Windows desktop app to start, stop, and switch between **Strata**, **Basalt**, **llama.cpp**, or any OpenAI-compatible local server inside a portable `{ROOT}` workspace — and launch **OpenCode**, **pi**, or **DeepSeek Harness (`dsh`)** against your active local model in one click.

| Light Mode | Dark Mode |
| :---: | :---: |
| ![FreeModel Light Mode](docs/images/ui-light-en.png) | ![FreeModel Dark Mode](docs/images/ui-dark-en.png) |

---

## Why FreeModel?

Running local LLMs on Windows for coding agents usually means juggling separate `.bat` scripts across engines, fighting port `8080` conflicts, editing JSON configs by hand, and watching 16 GB VRAM / 32 GB RAM machines silently swap to disk.

**FreeModel solves this with a clean, AI-native workflow:**

1. **Portable `{ROOT}` Workspace Layout**: Engines go in `engines\`, weights in `models\`, partial downloads in `downloads\`, logs in `logs\`. `launcher.json` supports `{ROOT}` and Windows `%ENV%` variables so you can move the entire folder to another drive without editing a single path.
2. **One-Prompt Interactive AI Setup**: Instead of maintaining brittle installers, FreeModel ships with [AGENTS.md](AGENTS.md), a curated [Resource Map](docs/resources-and-setup.md), and [Interactive AI Setup Prompts](docs/ai-setup-prompts.md). Paste one prompt into your AI coding assistant and let it inspect your GPU/RAM, propose tailored recommendations, and install everything for you.
3. **~60 KB Native Windows App (Zero Dependencies)**: Built in single-file C# WinForms compiled directly with Windows' built-in `.NET Framework 4.0` (`csc.exe`) — no Electron, no Node, no Python runtime required.
4. **Built-in Quality-of-Life Tools**:
   - **Graphical "+ Add Model" dialog**: Auto-scans `models\` for `.gguf` / `.basalt` weights, auto-detects same-folder `mmproj*.gguf` vision projectors, and writes portable `{ROOT}` entries into `launcher.json`.
   - **Real-time health & hardware telemetry**: 1-second `/v1/models` health probing, 3-second VRAM/RAM readout (`nvidia-smi` + Win32), and **port conflict process identification** (shows exact process name + PID when port `8080` is occupied).
   - **One-click "Copy Diagnostics for AI"**: Copies version, hardware stats, active config, path checks, and recent logs as a Markdown snippet ready to paste into your AI assistant.
   - **On-demand "Check Updates"**: Zero background network calls; checks GitHub's latest release tag only when you click it.
   - **Bilingual UI (English / 中文)**: Automatically follows your Windows UI language on first launch, with a one-click `EN / 中文` switcher in the top bar (no restart needed).
   - **Warm Ivory Light & Cool Slate-Blue Dark themes** with native Windows immersive dark titlebar and custom flat controls.

---

## Quick Start

### Easiest Way: Paste One Prompt to Your AI Assistant (Recommended)

Open your favorite terminal-capable AI assistant (**Claude Code / Codex / Cursor / Antigravity / OpenCode**) and paste this prompt. It reads [AGENTS.md](AGENTS.md) and guides you interactively with hardware-based recommendations before downloading anything:

```text
Please refer to https://github.com/TingdeLiu/FreeModel (read AGENTS.md and docs/resources-and-setup.md first) and help me deploy the FreeModel local LLM workbench on this Windows PC using an interactive wizard flow.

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

## Real-World Windows Benchmarks (RTX 5060 Ti 16 GB + 32 GB RAM)

Same machine, same model (**Qwen4-35B-A3B**, 128K context where supported, `int8` KV cache):

| Engine & Config | Decode (median) | Prefill (~32K tok) | Peak VRAM | Peak RAM | Hard Benchmark (16 tasks × 2) |
| --- | --- | --- | --- | --- | --- |
| **llama.cpp (tuned)** | 64.9 tok/s | 1,826 tok/s | 14.9 GB | 30.7 GB | 16 / 16 (1 round) |
| **Strata (`UD-IQ4_XS`, MTP)** | **171.5 tok/s** | 2,867 tok/s | 14.8 GB | 30.3 GB | **31.8 / 32 (99%)** |
| **Basalt 0.7 (`NVFP4`, `-r 6`)** | **206.0 tok/s** | **4,574 tok/s** | 15.0 GB | 28.8 GB | 31 / 32 (97%) |

Full benchmark tables, vision (`mmproj` / `--vision`) dual-side config, and Windows troubleshooting notes (Basalt `--resident-budget-gib`, `dsh` ACL `Win32Error 5`, MSIX path redirection) are documented in `docs/`:

- [Resource Map & Setup Flow (ZH)](docs/resources-and-setup.md)
- [AI Setup & Extension Prompts (ZH)](docs/ai-setup-prompts.md)
- [Workspace Layout & NTFS Hardlinks (ZH)](docs/workspace-layout.md)
- [Multi-Engine Benchmarks & Vision Config (ZH)](docs/engines-and-benchmarks.md)
- [Windows Troubleshooting Checklist (ZH)](docs/windows-troubleshooting.md)

---

## Repository Structure

```text
FreeModel/
├─ README.md / README_EN.md     # Bilingual overview & quick start
├─ AGENTS.md                    # AI assistant contract & interactive setup rules
├─ src/
│  ├─ FreeModel.cs              # Entire desktop launcher source (C# 5 WinForms)
│  ├─ app.manifest              # High-DPI & Win10 visual styles manifest
│  └─ build.ps1                 # Zero-dependency build script & vector icon generator
├─ configs/                     # Portable launcher + OpenCode / pi / dsh templates
├─ scripts/
│  ├─ init-workspace.ps1        # Creates engines/models/downloads/logs skeleton
│  └─ inventory.ps1             # Scans models/ and generates MODELS.md
├─ docs/                        # Guides, benchmarks, prompts & UI screenshots
└─ .github/workflows/
   └─ release.yml               # Tag-triggered Windows build & GitHub Release CI
```

## License

[MIT](LICENSE)

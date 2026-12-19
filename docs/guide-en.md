# FreeModel Complete Windows Deployment Guide

A concise all-in-one reference covering the portable `{ROOT}` layout, official engine resources, hardware recommendations, vision setup, and Windows troubleshooting.

---

## 1. Portable Workspace Layout (`{ROOT}`)

One core rule: **keep inference engines in `engines\` and model weights in `models\` — never mix them.**

```text
{ROOT}\                                # Any large SSD folder, e.g. D:\FreeModel\
├─ FreeModel.exe                       # Desktop workbench
├─ launcher.json                       # Model launch config (uses {ROOT} & %ENV%)
├─ MODELS.md                           # Auto-generated via scripts\inventory.ps1
├─ engines\                            # Inference binaries only (no weights)
│  ├─ llama.cpp\app\                   # llama-server.exe + portable CUDA DLLs
│  ├─ Strata\terminal\                 # Strata + isolated Python .venv
│  ├─ Strata-data\                     # Strata components & packs
│  └─ basalt\bin\                      # basalt.exe + CUDA 13 DLLs
├─ models\                             # Complete, verified weights (1 folder per model)
│  ├─ <ModelName>-<Quant>\             # Single or sharded GGUF + same-folder mmproj
│  └─ <ModelName>-Basalt\              # .basalt weight packs
├─ downloads\                          # Staging folder for in-progress .part/.aria2 files
└─ logs\                               # Launcher & server logs
```

**Tip — Reuse shared weights with zero extra disk space (NTFS HardLink):**
```powershell
New-Item -ItemType HardLink `
  -Path "D:\FreeModel\models\ModelB\mmproj-BF16.gguf" `
  -Target "D:\FreeModel\models\ModelA\mmproj-BF16.gguf"
```

---

## 2. Official Engine & Tool Resources

| Component | Best For | Hardware (Windows) | Official Source | Install Path |
| --- | --- | --- | --- | --- |
| **llama.cpp** (Beginner default) | Broadest GGUF + VLM support, portable zip | Any NVIDIA (CUDA), AMD (Vulkan/HIP), Intel (Vulkan/SYCL), CPU | https://github.com/ggml-org/llama.cpp/releases | `{ROOT}\engines\llama.cpp\app\` |
| **Strata** (MoE primary) | Fast VRAM+RAM expert offloading + MTP (starts at 4–6 GB VRAM) | NVIDIA RTX 20/30/40/50; AMD RX 7700–7900 / 9060–9070 / Strix Halo | https://github.com/Niko1221/Strata/releases | `{ROOT}\engines\Strata\` |
| **Basalt** (Fastest prefill) | Native NVFP4 (~206 tok/s decode, ~4,570 tok/s prefill) | NVIDIA RTX 50-series Blackwell (`sm_120`) ONLY + CUDA 13 | https://github.com/jesdga95/basalt/releases | `{ROOT}\engines\basalt\` |
| **vLLM** *(via WSL2)* | HF `safetensors` / FP8 / AWQ, multi-GPU TP, high-concurrency batching | NVIDIA / AMD GPUs inside **WSL2 (Ubuntu)** (best with 24 GB+ VRAM) | https://github.com/vllm-project/vllm | WSL2 venv + `{ROOT}\models\hf\` |
| **OpenCode** | Terminal coding agent | Any | https://opencode.ai | `%USERPROFILE%\.config\opencode\opencode.json` |
| **pi** | Lightweight coding agent | Any | https://github.com/badlogic/pi-mono | `%USERPROFILE%\.pi\agent\models.json` |
| **DeepSeek Harness (`dsh`)** | Web + CLI agent (`npm i -g @deepseek-ai/dsh`) | Any | `@deepseek-ai/dsh` | `%USERPROFILE%\.dsh\cordis.patch.yml` |

> **llama.cpp Windows NVIDIA note:** Download **both** `llama-b*-bin-win-cuda-*-x64.zip` and `cudart-llama-bin-win-cuda-*-x64.zip` and extract them together into `{ROOT}\engines\llama.cpp\app\` — no multi-GB system CUDA Toolkit install required. AMD / Intel GPUs can use `bin-win-vulkan`.

---

## 3. Model Selection by Hardware

| Hardware | Suggested Starting Point | Engine |
| --- | --- | --- |
| **CPU-only / iGPU (16–32 GB RAM)** | 4B–8B `Q4_K_M` (e.g., Qwen3VL-8B) | `llama.cpp` (CPU / Vulkan) |
| **6–8 GB VRAM / 16–32 GB RAM** | 7B–9B `Q4_K_M`; with 32 GB RAM try `Inkling 2 Mini` / `Qwen4 Compact` on Strata | `llama.cpp` / `Strata` |
| **12 GB VRAM / 16–32 GB RAM** | `Qwen4-35B-A3B Compact` (11.5 GB) / `Inkling 2 Mini SQ-10` / 14B `Q4_K_M` / `Gemma-4-26B-A4B Q4_0` | `Strata` / `llama.cpp` |
| **16 GB VRAM / 32 GB RAM** | `Qwen4-35B-A3B` (`UD-IQ4_XS` / `NVFP4`) + `Qwen3.8-27B` backup | `Strata` / `Basalt` (RTX 50) / `llama.cpp` |
| **24 GB+ VRAM / Multi-GPU** | `Qwen4 Balanced/Ultra` / `UD-Q4_K_XL` / 32B–35B `Q4_K_M`–`Q6_K` / HF `safetensors` (FP8 / AWQ) | `Strata` / `Basalt` (RTX 5090) / `llama.cpp` / **`vLLM` (WSL2)** |
| **8–16 GB VRAM / 64–128 GB RAM** | `Hy4-Flash SQ-64/96/128` / `Qwen3.8-Flash-Next` / `DeepSeek-V4.1-Flash` | `Strata` / `Basalt` (RTX 50) |

Always download large weights into `downloads\` first (using `hf download` or `aria2c -c`), verify completeness, then move the folder into `models\`. Then click **`+ Add Model`** in FreeModel to auto-scan and write `launcher.json`.

---

## 4. Vision (Image Input) Setup

To let coding agents inspect screenshots or diagrams, configure **both** sides:

1. **Engine side (keep vision on CPU to save VRAM):**
   - `llama.cpp`: `--mmproj "{ROOT}\models\...\mmproj-*.gguf" --no-mmproj-offload`
   - `Basalt`: `--vision dynamic`
   - `Strata`: enable `"vision"` block with `--vision` and `"gpu": false`
2. **Agent side (declare image modality):**
   - `OpenCode`: `"modalities": { "input": ["text", "image"], "output": ["text"] }`
   - `pi`: `"input": ["text", "image"]`
   - `dsh`: `input: [text, image]`

See ready-to-use templates in [configs/](../configs/).

---

## 5. Windows Troubleshooting Checklist

1. **Basalt rejects requests with `RAM low` / HTTP 500 on 32 GB RAM machines**
   - Add `--resident-budget-gib 6` to keep ≥ 2.2 GB free RAM while preserving ~93% expert cache hit rate.
2. **MoE decode speed suddenly drops by half (e.g., 165 → 85 tok/s)**
   - System RAM pressure caused Windows pagefile swapping. Close heavy browsers or WSL2 instances and watch the live VRAM/RAM counter in FreeModel.
3. **DeepSeek Harness (`dsh`) fails shell commands with `SetNamedSecurityInfoW ... Win32Error 5`**
   - `dsh` requires **Full Control** ACL on the workspace directory; non-C: drives grant normal users only Modify by default. Back up ACLs first, then grant Full Control on your projects root:
     ```powershell
     icacls D:\Projects /save acl-backup.txt
     icacls D:\Projects /grant "$env:USERNAME:(OI)(CI)F"
     ```
4. **Newly installed `node` / `opencode` / `pi` / `dsh` not found from desktop shortcut**
   - Windows Explorer caches `PATH` from login time. FreeModel automatically refreshes the latest `Machine + User PATH` from the registry when launching servers and terminals.
5. **Components installed inside MSIX-packaged apps are invisible to desktop launchers**
   - MSIX apps redirect `%LOCALAPPDATA%` writes to private `LocalCache` directories. Always install inference engines from native PowerShell / Windows Terminal.
6. **Extending with vLLM (via WSL2) or any other OpenAI-compatible engine**
   - Put native engines under `{ROOT}\engines\<name>\`, or launch Linux-only engines like **vLLM** inside WSL2 directly from `launcher.json` (WSL2 forwards `127.0.0.1:8080` to Windows automatically):
     ```json
     {
       "name": "Qwen3-8B (vLLM WSL2)",
       "model": "Qwen3-8B",
       "id": "Qwen3-8B",
       "engine": "vLLM (WSL2)",
       "context": "32K",
       "note": "HF safetensors via WSL2 Ubuntu + vLLM.",
       "exe": "C:\\Windows\\System32\\wsl.exe",
       "args": "-d Ubuntu-24.04 -- ~/.venv-vllm/bin/vllm serve /mnt/d/FreeModel/models/hf/Qwen3-8B --port 8080 --served-model-name Qwen3-8B",
       "cwd": "{ROOT}",
       "readyTimeout": 180
     }
     ```

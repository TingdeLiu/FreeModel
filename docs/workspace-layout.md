# 本地模型工作区规划指南

一句话原则：**程序放 `engines/`，权重放 `models/`，两者绝不混放。**

推理引擎更新很快，但模型权重动辄几十 GB。把两者彻底分离后，升级或切换引擎（llama.cpp / Strata / Basalt / LocModel）完全不需要搬动权重文件。

## 推荐目录结构

```text
D:\AI-Models\
├─ MODELS.md                    # 模型清单（由 scripts/inventory.ps1 自动生成）
├─ engines\                     # 推理引擎 / 程序（只放程序，不放权重）
│  ├─ llama.cpp\                # GGUF 对话与 VLM（llama-server）
│  ├─ Strata\                   # Strata 推理引擎
│  ├─ basalt\                   # Basalt 引擎（Blackwell 原生 NVFP4）
│  ├─ stable-diffusion.cpp\     # 图像 / 视频生成
│  └─ index-tts\                # 语音合成（checkpoints 可用目录联接指向 models/audio）
├─ models\                      # 所有模型权重
│  ├─ <模型名>-<量化>\           # 对话模型 / VLM：一个模型一个文件夹
│  ├─ hf\<模型名>\               # Hugging Face 原版 safetensors
│  ├─ audio\<模型名>\            # 语音合成 / 识别（TTS / ASR）
│  └─ image\                    # 图像 / 视频扩散模型
│     ├─ common\                # 共享 VAE、文本编码器
│     ├─ loras\
│     └─ <模型名>\
├─ downloads\                   # 下载中、未完成的文件（.part / .aria2），下完再移入 models
├─ outputs\                     # 生成结果与评测输出
└─ logs\                        # 服务运行日志
```

## 权重存放规范

| 类型 | 存放位置 | 示例 |
| --- | --- | --- |
| 单文件 GGUF 对话模型 | `models\<模型名>-<量化>\` | `models\Qwen3.8-27B-UD-Q3_K_XL\Qwen3.8-27B-UD-Q3_K_XL.gguf` |
| 分片 GGUF（`-00001-of-0000N`） | 所有分片放同一文件夹 | `models\qwen4-35b-a3b\` |
| VLM（主模型 + `mmproj-*.gguf`） | 主模型和 `mmproj` 放同一文件夹 | `models\Qwen3VL-8B-Instruct-Q4_K_M\` |
| HF 原版（`config.json` + safetensors） | `models\hf\<模型名>\` | `models\hf\MyModel-4B\` |
| 图像 / 视频扩散模型 | `models\image\<模型名>\` | `models\image\wan2.2-ti2v-5b\` |
| 共享 VAE / 文本编码器 | `models\image\common\` | `models\image\common\vae.safetensors` |
| 语音模型（TTS / ASR） | `models\audio\<模型名>\` | `models\audio\IndexTTS-2.5\` |

### 五条实用纪律

1. **文件夹名 = 模型名 + 量化**：一眼看出模型规格，不用翻内部文件名。
2. **`models\` 第一层只放文件夹**：不要把 `.gguf` 直接散落在根目录，也不要建 `checkpoints` 大杂烩目录。
3. **跨目录复用同一文件用硬链接，不要复制**：同一块 NTFS 盘上零额外空间占用：
   ```powershell
   New-Item -ItemType HardLink `
     -Path "D:\AI-Models\models\新位置\mmproj-BF16.gguf" `
     -Target "D:\AI-Models\models\原位置\mmproj-BF16.gguf"
   ```
   删除其中一个路径不会删掉底层数据，所有硬链接都删除后磁盘空间才释放。
4. **未下完的文件统一放 `downloads\`**：避免工具扫描 `models\` 时因半成品 `.part` / `.aria2` 报错。
5. **用脚本自动维护清单**：增删模型后运行本仓库的 `scripts\inventory.ps1` 自动刷新 `MODELS.md`：
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\scripts\inventory.ps1 -Root D:\AI-Models
   ```

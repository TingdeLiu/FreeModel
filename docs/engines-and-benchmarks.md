# 多引擎选型、实测数据与视觉配置

以下为同一台 Windows 消费级硬件上的真实测试记录，供选型参考。

- **测试硬件**：RTX 5060 Ti 16 GB VRAM、32 GB RAM（Windows 可用 31.6 GB）、i7-14650HX
- **测试前提**：开测前关闭浏览器与 WSL 等高内存占用的程序

---

## 一、同一硬件三引擎横评（Qwen4-35B-A3B）

### 1. 速度与资源对比（关闭思考，temperature 0.6）

| 引擎与配置 | 生成速度（中位） | 读入速度（~32K token） | 显存峰值 | 整机内存峰值 | 备注 |
| --- | --- | --- | --- | --- | --- |
| **llama.cpp（默认参数）** | 65.6 tok/s | 报错（上下文被压到 4096） | 14.5 GB | 29.8 GB | 必须显式指定 `-c` |
| **llama.cpp（`-c 32768`）** | 63.2 tok/s | 793 tok/s | 14.5 GB | 30.9 GB | 长文读入较慢 |
| **llama.cpp（调优）** | 64.9 tok/s | 1,826 tok/s | 14.9 GB | 30.7 GB | `-c 32768 --fit off -ngl 99 -fa on --n-cpu-moe 14 -ub 2048 -b 2048 -np 1` |
| **Strata（UD-IQ4_XS, 128K, K/V int8, MTP）** | **171.5 tok/s** | 2,867 tok/s | 14.8 GB | 30.3 GB | 综合最稳，推荐主力 |
| **Basalt 0.7（NVFP4, 128K, `--resident-budget-gib 6`）** | **206.0 tok/s** | **4,574 tok/s** | 15.0 GB | 28.8 GB | Blackwell 显卡读长文最快 |

### 2. 复杂任务准确率对比（16 道难题 × 2 轮，128K + K/V int8）

涵盖代码实现（表达式求值、LRU 缓存、迷宫最短路、TopK）、多步数学、逻辑推理、3.2 万 token 长文检索、工具调用与严格格式约束：

| 指标 | Strata `UD-IQ4_XS` | Basalt `NVFP4` (`-r 6`) | Strata `UD-IQ3_XXS` |
| --- | --- | --- | --- |
| **复杂任务总分** | **31.8 / 32（99%）** | 31 / 32（97%） | 30.2 / 32（94%） |
| **生成速度（中位）** | 164 tok/s | 161 tok/s | 166 tok/s |
| **读长文（3.2 万 token）** | ~2,870 tok/s | **~3,540 tok/s** | ~2,520 tok/s |
| **32 题总耗时** | **2.7 分钟** | 3.0 分钟 | 3.1 分钟 |
| **内存表现** | 峰值 ~30.3 GB | 可用内存保持 ≥ 2.2 GB | 峰值 ~28.0 GB |

### 3. 选型建议

- **主力编码与 Agent**：优先 **Strata + UD-IQ4_XS**（准确率和稳定性最好，支持 128K 上下文与 MTP 加速）。
- **超长文档阅读 / Blackwell 显卡尝鲜**：**Basalt NVFP4** 读入速度优势明显，但务必加 `--resident-budget-gib 6` 防止触发内存保护拒答。
- **通用兼容 / 稠密模型 / VLM**：**llama.cpp** 生态最广，几乎所有新架构 GGUF 第一时间可用。

---

## 二、视觉（看图）配置要点

想让本地编程 Agent（OpenCode / pi / dsh）直接读图，**引擎端与客户端两边都必须配齐**：

1. **引擎端加载视觉模块（建议放 CPU 省显存）**
   - **Strata**：配置中的 `"vision"` 段开启 `--vision`（CPU 运行，不占显存）。
   - **Basalt**：启动参数加 `--vision dynamic`。
   - **llama.cpp**：启动参数加 `--mmproj "<路径>\mmproj-*.gguf" --no-mmproj-offload`。

2. **Agent 客户端声明图片输入能力**
   - **OpenCode**：模型条目添加 `"modalities": { "input": ["text", "image"], "output": ["text"] }`。
   - **pi**：模型条目添加 `"input": ["text", "image"]`。
   - **dsh**：模型条目添加 `input: [text, image]`。

缺少客户端声明时，工具不会把图片内容发给本地接口，模型只能看到文件名或占位描述。对应配置模板见 `configs/` 目录。

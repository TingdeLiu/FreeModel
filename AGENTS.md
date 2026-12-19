# AGENTS.md — AI 助手协作与部署规范

如果你是正在帮助用户部署、配置或扩展 **FreeModel** 的 AI 编码助手（Claude Code、Codex、Cursor、Antigravity、OpenCode 等），请遵守以下仓库契约与 Windows 实战红线。

## 1. 核心架构与目录契约

一句话原则：**推理引擎程序放 `engines\`，模型权重放 `models\`，下载中转放 `downloads\`，日志放 `logs\`，绝不混放。**

- 便携根目录 `{ROOT}` 即 `FreeModel.exe` 所在目录。
- `FreeModel.cs` 会自动把 `launcher.json` 中的 `{ROOT}` 展开为 `FreeModel.exe` 所在目录，并展开 `%USERPROFILE%`、`%LOCALAPPDATA%` 等 Windows 环境变量。
- **所有写入 `launcher.json` 的路径都应优先使用 `{ROOT}\...` 形式**，避免硬编码盘符。
- 跨目录复用同一模型大文件（如共享 `mmproj` 或分片）时，优先在同盘使用 NTFS 硬链接（`New-Item -ItemType HardLink`），不要重复复制。
- 未下载完成的 `.part` / `.aria2` 文件必须留在 `downloads\`，校验完整后再整体移入 `models\<模型名>-<量化>\`。

## 2. `launcher.json` 字段契约

```json
{
  "port": 8080,
  "defaultDir": "%USERPROFILE%\\Projects",
  "logDir": "{ROOT}\\logs",
  "models": [
    {
      "name": "界面展示名",
      "model": "第一级下拉框：模型名",
      "id": "模型 ID（需与引擎 /v1/models 返回的 id 或 alias 一致）",
      "engine": "第二级下拉框：引擎名",
      "context": "第三级下拉框：上下文标签（如 32K / 128K）",
      "note": "详情卡片备注（显存/内存/速度提示）",
      "exe": "{ROOT}\\engines\\...\\server.exe",
      "args": "...",
      "cwd": "{ROOT}\\engines\\...",
      "readyTimeout": 300
    }
  ]
}
```

- 同一 `launcher.json` 中，`(model, engine, context)` 三元组应保持唯一，否则三级下拉框会命中靠前的条目。
- 任何监听 `127.0.0.1:<port>` 且实现 OpenAI `/v1/models` 接口的推理服务均可接入 `FreeModel`。

## 3. 编译与修改启动器代码规范

- 源码在 `src/FreeModel.cs`，目标编译器为 Windows 自带 `.NET Framework 4.0` 的 `csc.exe`（**C# 5 语法**）。
- 修改 `src/FreeModel.cs` 时**不要使用 C# 6+ 语法**（如 `$""` 字符串插值、`?.` 空条件运算符、`nameof`、inline `out int x`、表达式体属性/方法）。
- 本地验证编译命令：
  ```powershell
  powershell -ExecutionPolicy Bypass -File .\src\build.ps1 -OutDir .\dist -NoShortcut
  ```

## 4. Windows 高频避坑红线

1. **视觉（看图）必须双端配齐**：引擎端启用 `--mmproj ... --no-mmproj-offload`（llama.cpp）/ `--vision dynamic`（Basalt）/ `"vision"` 段（Strata），且 Agent 客户端模型清单声明图片输入能力。
2. **Basalt 32 GB 内存机器必加 `--resident-budget-gib 6`**：否则可用内存跌破 2 GB 会直接拒答（HTTP 500）。
3. **DeepSeek Harness (`dsh`) 沙箱权限**：非系统盘目录运行命令报错 `SetNamedSecurityInfoW ... Win32Error 5` 时，需要给工作目录授予当前用户「完全控制」ACL（改前先 `icacls /save` 备份）。
4. **切勿在 MSIX 沙箱应用内置终端里安装引擎到 `%LOCALAPPDATA%`**：会被 Windows 重定向到应用私有 `LocalCache`，导致桌面双击启动器找不到组件。
5. **不提交个人数据**：切勿将包含本机路径/用户名的 `launcher.json`、权重文件、日志文件提交到公开 Git 仓库。

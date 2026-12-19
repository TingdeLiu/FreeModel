# Windows 本地部署避坑清单

整理了在 Windows 上跑多引擎本地模型 + CLI/Web 编程 Agent 时最容易踩到的真实问题与解决办法。

---

## 1. Basalt 在 32 GB 内存机器上突然拒绝请求（`RAM low` / HTTP 500）

- **现象**：默认启动 Basalt 时，它把显存放不下的专家权重全部常驻内存（约 19 GB）。一旦系统可用内存跌到 2 GB 以下，Basalt 会直接触发内存保护拒绝后续请求，返回空内容或 HTTP 500（日志里出现 `RAM low ... request stopped`）。
- **解决**：启动参数显式加上驻留内存预算，例如：
  ```text
  --resident-budget-gib 6
  ```
  把少量专家改为按需从 SSD 读取（缓存命中率依然约 93%），可用内存可稳住 2.2 GB 以上，且几乎不影响体验；运行前仍建议关闭浏览器等内存大户。

## 2. 内存紧张导致 MoE 模型掉速一半

- **现象**：Qwen4 这类 35B MoE 模型在 16 GB 显存显卡上会把 K/V 缓存和部分专家放在系统内存里，平时 160+ tok/s，偶尔跌到 80–90 tok/s。
- **原因**：系统内存紧张时发生页面换出（Pagefile swap）。
- **解决**：跑大模型前关闭 Chrome/Edge 多标签页、WSL2 或 IDE 重型索引进程；可在 FreeModel 启动器顶部状态栏实时观察「显存 / 内存」占用。

## 3. DeepSeek Harness (`dsh`) 的 Windows 沙箱权限报错（`Win32Error 5`）

- **现象**：在 D 盘等非用户目录运行 `dsh`，修改文件正常，但执行终端命令时报错：
  `SetNamedSecurityInfoW ... Win32Error 5`
- **原因**：`dsh` 沙箱执行命令前会给工作目录写入一条 ACL 和 Low 完整性标签，要求当前用户对该目录拥有 **「完全控制（Full Control）」** 权限；而 Windows 非系统盘目录默认只给普通用户「修改（Modify）」权限。
- **解决**：为你常用的代码根目录（如 `D:\Github`）授予当前用户完全控制权限（先备份原 ACL）：
  ```powershell
  icacls D:\Github /save acl-backup.txt
  icacls D:\Github /grant "$env:USERNAME:(OI)(CI)F"
  ```
  > 注意：`dsh` 使用过的目录会保留其沙箱权限条目与 Low 完整性标签，这是其设计行为。

## 4. Windows 桌面双击启动程序读不到新安装的 `node` / `opencode` / `pi` / `dsh`

- **原因**：Windows 资源管理器（`explorer.exe`）缓存的是用户登录那一刻的 `PATH` 环境变量。登录之后新安装的 Node.js、Git 或全局 npm 包，从桌面快捷方式双击打开的 GUI 程序是看不到的。
- **FreeModel 的处理**：`FreeModel.cs` 在拉起推理引擎和打开终端工具时，会自动从注册表重新拼接最新的 `Machine + User PATH`，无需重启资源管理器或注销电脑。

## 5. 通过 MSIX 商店应用安装的组件在桌面端不可见

- **现象**：在某些沙箱化桌面应用（MSIX 打包）的内置终端里下载或安装了引擎组件到 `%LOCALAPPDATA%` / `%APPDATA%`，但桌面双击启动器时报错提示找不到组件或完整性校验失败。
- **原因**：Windows 会将 MSIX 应用对 `%LOCALAPPDATA%` 的写入重定向到该应用的私有 `LocalCache` 目录，外部进程不可见。
- **解决**：在原生 PowerShell / Windows Terminal 中安装推理引擎与组件；若已装在私有目录，需将其复制到真实的引擎目录或通过环境变量（如 `STRATA_COMPONENTS_DIR`）显式指定路径。

## 6. `dsh` 没有命令行指定模型的参数

- **解决**：FreeModel 在启动 `dsh web` 前，会自动在 `%LOCALAPPDATA%\FreeModel\dsh-model.yml` 写入一份仅覆盖默认模型的 patch 文件，并通过 `dsh web --patch ...` 传入，同时自动注入占位环境变量 `LOCAL_LLM_API_KEY=local` 并设置 `DSH_TELEMETRY_DISABLED=1`。

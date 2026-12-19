# 编译 FreeModel 本地模型启动器，并可选在桌面与开始菜单创建快捷方式。
# 仅使用 Windows 自带的 .NET Framework 4.0 编译器，无需安装额外 SDK 或运行时。
#
# 用法：
#   powershell -ExecutionPolicy Bypass -File .\src\build.ps1
#   powershell -ExecutionPolicy Bypass -File .\src\build.ps1 -OutDir .\dist -NoShortcut
param(
    [string]$OutDir = $PSScriptRoot,
    [switch]$NoShortcut
)

$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "找不到 .NET Framework 编译器：$csc"
}

if (-not (Test-Path $OutDir)) {
    New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
}
$OutDir = (Resolve-Path $OutDir).Path
$exe = Join-Path $OutDir 'FreeModel.exe'
$ico = Join-Path $here 'icon.ico'

# ---- 图标：陶土橙圆角方块 + 白色 ">_" ----
if (-not (Test-Path $ico)) {
    Add-Type -AssemblyName System.Drawing
    $sizes = 16, 24, 32, 48, 64, 128, 256
    $pngs = foreach ($s in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap $s, $s
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'
        $r = [single]($s * 0.22); $m = [single]([math]::Max(0.5, $s * 0.03)); $w = [single]($s - 2 * $m)
        $path = New-Object System.Drawing.Drawing2D.GraphicsPath
        $path.AddArc($m, $m, 2 * $r, 2 * $r, 180, 90)
        $path.AddArc($m + $w - 2 * $r, $m, 2 * $r, 2 * $r, 270, 90)
        $path.AddArc($m + $w - 2 * $r, $m + $w - 2 * $r, 2 * $r, 2 * $r, 0, 90)
        $path.AddArc($m, $m + $w - 2 * $r, 2 * $r, 2 * $r, 90, 90)
        $path.CloseFigure()
        $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(217, 119, 87))), $path)
        $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), ([single]([math]::Max(1.5, $s * 0.085)))
        $pen.StartCap = 'Round'; $pen.EndCap = 'Round'; $pen.LineJoin = 'Round'
        $g.DrawLines($pen, [System.Drawing.PointF[]]@(
            (New-Object System.Drawing.PointF ($s * 0.27), ($s * 0.33)),
            (New-Object System.Drawing.PointF ($s * 0.45), ($s * 0.50)),
            (New-Object System.Drawing.PointF ($s * 0.27), ($s * 0.67))))
        $g.DrawLine($pen, ($s * 0.53), ($s * 0.69), ($s * 0.74), ($s * 0.69))
        $g.Dispose()
        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
        , $ms.ToArray()
    }
    $out = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter $out
    $bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $s = $sizes[$i]; $d = $pngs[$i]
        $bw.Write([byte]($s % 256)); $bw.Write([byte]($s % 256)); $bw.Write([byte]0); $bw.Write([byte]0)
        $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]$d.Length); $bw.Write([uint32]$offset)
        $offset += $d.Length
    }
    foreach ($d in $pngs) { $bw.Write($d) }
    [System.IO.File]::WriteAllBytes($ico, $out.ToArray())
    Write-Host "icon: $ico"
}

# ---- 编译 ----
$running = Get-Process FreeModel -ErrorAction SilentlyContinue
if ($running) { throw 'FreeModel 正在运行，请先关闭后再编译。' }

& $csc /nologo /codepage:65001 /target:winexe /optimize+ "/out:$exe" "/win32icon:$ico" "/win32manifest:$(Join-Path $here 'app.manifest')" `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll `
    (Join-Path $here 'FreeModel.cs')
if ($LASTEXITCODE -ne 0) { throw "编译失败（exit $LASTEXITCODE）" }
Write-Host "exe: $exe"

# ---- 桌面和开始菜单快捷方式 ----
if (-not $NoShortcut) {
    $sh = New-Object -ComObject WScript.Shell
    foreach ($folder in [Environment]::GetFolderPath('Desktop'), [Environment]::GetFolderPath('Programs')) {
        if ([string]::IsNullOrWhiteSpace($folder)) { continue }
        $lnk = Join-Path $folder 'FreeModel.lnk'
        $sc = $sh.CreateShortcut($lnk)
        $sc.TargetPath = $exe
        $sc.WorkingDirectory = $OutDir
        $sc.IconLocation = "$exe,0"
        $sc.Description = 'FreeModel：启动本地模型，并打开 OpenCode / pi / dsh'
        $sc.Save()
        Write-Host "shortcut: $lnk"
    }
}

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

# ---- 图标：Google 风格四色图标（白底圆角方块 + 红黄 ">" + 绿 "_" + 蓝 AI 星芒）----
if (-not (Test-Path $ico)) {
    Add-Type -AssemblyName System.Drawing
    $sizes = 16, 24, 32, 48, 64, 128, 256
    $cBlue   = [System.Drawing.Color]::FromArgb(66, 133, 244)   # #4285F4
    $cRed    = [System.Drawing.Color]::FromArgb(234, 67, 53)    # #EA4335
    $cYellow = [System.Drawing.Color]::FromArgb(251, 188, 5)    # #FBBC05
    $cGreen  = [System.Drawing.Color]::FromArgb(52, 168, 83)    # #34A853
    $pngs = foreach ($s in $sizes) {
        $bmp = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.SmoothingMode = 'AntiAlias'
        $g.PixelOffsetMode = 'HighQuality'
        $g.CompositingQuality = 'HighQuality'

        $m = [single]([math]::Max(0.75, $s * 0.04))
        $w = [single]($s - 2 * $m)
        $r = [single]($w * 0.24)
        $bgPath = New-Object System.Drawing.Drawing2D.GraphicsPath
        $bgPath.AddArc($m, $m, 2 * $r, 2 * $r, 180, 90)
        $bgPath.AddArc($m + $w - 2 * $r, $m, 2 * $r, 2 * $r, 270, 90)
        $bgPath.AddArc($m + $w - 2 * $r, $m + $w - 2 * $r, 2 * $r, 2 * $r, 0, 90)
        $bgPath.AddArc($m, $m + $w - 2 * $r, 2 * $r, 2 * $r, 90, 90)
        $bgPath.CloseFigure()

        $bgBrush = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::White)
        $g.FillPath($bgBrush, $bgPath); $bgBrush.Dispose()
        $borderPen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(215, 222, 226, 232)), ([single]([math]::Max(0.8, $s * 0.015)))
        $g.DrawPath($borderPen, $bgPath); $borderPen.Dispose(); $bgPath.Dispose()

        $sw = [single]([math]::Max(2.0, $s * 0.115))
        $x1 = [single]($s * 0.23); $x2 = [single]($s * 0.44)
        $yTop = [single]($s * 0.29); $yMid = [single]($s * 0.50); $yBot = [single]($s * 0.71)

        $penYellow = New-Object System.Drawing.Pen $cYellow, $sw
        $penYellow.StartCap = 'Round'; $penYellow.EndCap = 'Round'
        $g.DrawLine($penYellow, $x2, $yMid, $x1, $yBot); $penYellow.Dispose()

        $penRed = New-Object System.Drawing.Pen $cRed, $sw
        $penRed.StartCap = 'Round'; $penRed.EndCap = 'Round'
        $g.DrawLine($penRed, $x1, $yTop, $x2, $yMid); $penRed.Dispose()

        $penGreen = New-Object System.Drawing.Pen $cGreen, $sw
        $penGreen.StartCap = 'Round'; $penGreen.EndCap = 'Round'
        $g.DrawLine($penGreen, [single]($s * 0.53), $yBot, [single]($s * 0.77), $yBot); $penGreen.Dispose()

        $cx = [single]($s * 0.655); $cy = [single]($s * 0.365)
        $sr = [single]($s * 0.162); $ir = [single]($sr * 0.38)
        $star = New-Object System.Drawing.Drawing2D.GraphicsPath
        if ($s -ge 24) {
            $star.AddBezier($cx, $cy - $sr,  $cx, $cy - $ir,  $cx + $ir, $cy,  $cx + $sr, $cy)
            $star.AddBezier($cx + $sr, $cy,  $cx + $ir, $cy,  $cx, $cy + $ir,  $cx, $cy + $sr)
            $star.AddBezier($cx, $cy + $sr,  $cx, $cy + $ir,  $cx - $ir, $cy,  $cx - $sr, $cy)
            $star.AddBezier($cx - $sr, $cy,  $cx - $ir, $cy,  $cx, $cy - $ir,  $cx, $cy - $sr)
            $star.CloseFigure()
        } else {
            $star.AddPolygon([System.Drawing.PointF[]]@(
                (New-Object System.Drawing.PointF $cx, ($cy - $sr)),
                (New-Object System.Drawing.PointF ($cx + $sr), $cy),
                (New-Object System.Drawing.PointF $cx, ($cy + $sr)),
                (New-Object System.Drawing.PointF ($cx - $sr), $cy)))
        }
        $blueBrush = New-Object System.Drawing.SolidBrush $cBlue
        $g.FillPath($blueBrush, $star); $blueBrush.Dispose(); $star.Dispose()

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

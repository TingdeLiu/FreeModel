# 扫描 <Root>\models 目录，自动生成 <Root>\MODELS.md 模型清单。
# 用法：powershell -ExecutionPolicy Bypass -File .\scripts\inventory.ps1 -Root D:\AI-Models
param([string]$Root = (Split-Path -Parent $PSScriptRoot))

$ErrorActionPreference = 'Stop'
$models = Join-Path $Root 'models'
if (-not (Test-Path $models)) { throw "找不到模型目录：$models" }

function Format-Size([double]$bytes) {
    if ($bytes -ge 1GB) { return '{0:N1} GB' -f ($bytes / 1GB) }
    if ($bytes -ge 1MB) { return '{0:N0} MB' -f ($bytes / 1MB) }
    return '{0:N0} KB' -f ($bytes / 1KB)
}

# 跳过 .cache（HF 下载缓存）这类隐藏目录
function Get-ModelFiles($dir) {
    @(Get-ChildItem -LiteralPath $dir.FullName -File -Recurse -ErrorAction SilentlyContinue |
      Where-Object { $_.FullName.Substring($dir.FullName.Length) -notmatch '\\\.' })
}

function Get-Kind($dir, $section) {
    $files = Get-ModelFiles $dir
    if ($section -eq 'image') {
        if ($files | Where-Object { $_.Name -match '\.(part|aria2|tmp|crdownload)$' }) { return '未下完' }
        if ($files.Count -eq 0) { return '空' }
        if ($dir.Name -eq 'common') { return '共享组件' }
        if ($dir.Name -eq 'loras') { return 'LoRA' }
        return '图像/视频'
    }
    if ($section -eq 'audio') {
        if ($files | Where-Object { $_.Name -match '\.(part|aria2|tmp|crdownload)$' }) { return '未下完' }
        if ($files.Count -eq 0) { return '空' }
        return '语音'
    }
    $gguf = @($files | Where-Object { $_.Name -like '*.gguf' })
    if ($files | Where-Object { $_.Name -match '\.(part|aria2|tmp|crdownload)$' }) { return '未下完' }
    if ($files.Count -eq 0) { return '空' }
    if ($gguf | Where-Object { $_.Name -like 'mmproj*' }) { return 'VLM' }
    if ($gguf | Where-Object { $_.Name -match '-\d{5}-of-\d{5}\.gguf$' }) { return 'LLM（分片）' }
    if ($gguf.Count -gt 0) { return 'LLM' }
    if ($files | Where-Object { $_.Name -eq 'config.json' }) { return 'HF' }
    return '其他'
}

function Get-Row($dir, $rel, $section) {
    $files = Get-ModelFiles $dir
    $size = ($files | Measure-Object Length -Sum).Sum
    if (-not $size) { $size = 0 }
    $main = @($files | Where-Object { $_.Length -gt 50MB } | Sort-Object Length -Descending |
              Select-Object -First 4 | ForEach-Object { $_.Name }) -join '<br>'
    '| `{0}` | {1} | {2} | {3} |' -f $rel, (Get-Kind $dir $section), (Format-Size $size), $main
}

$lines = @(
    '# 模型清单',
    '',
    ('由 `scripts\inventory.ps1` 于 {0} 生成，别手改。' -f (Get-Date -Format 'yyyy-MM-dd HH:mm')),
    '硬链接的文件会在多个位置重复计数，实际占用以磁盘为准。',
    '',
    '## 对话模型 / VLM（llama.cpp、LocModel、Strata）',
    '',
    '| 文件夹 | 类型 | 大小 | 主要文件 |',
    '| --- | --- | --- | --- |'
)
Get-ChildItem -LiteralPath $models -Directory | Where-Object { $_.Name -notin @('hf', 'image', 'audio') } |
    Sort-Object Name | ForEach-Object { $lines += Get-Row $_ ('models\' + $_.Name) }

$loose = @(Get-ChildItem -LiteralPath $models -File | Where-Object { $_.Name -notlike '*.md' })
if ($loose.Count) {
    $lines += '', '> 注意：models 根下有散放的文件，请各自放进模型文件夹：' + (($loose | ForEach-Object { $_.Name }) -join '、')
}

foreach ($section in @(@('hf', 'Hugging Face 原版权重'), @('image', '图像 / 视频生成'), @('audio', '语音合成 / 识别'))) {
    $base = Join-Path $models $section[0]
    if (-not (Test-Path $base)) { continue }
    $lines += '', ('## ' + $section[1]), '', '| 文件夹 | 类型 | 大小 | 主要文件 |', '| --- | --- | --- | --- |'
    Get-ChildItem -LiteralPath $base -Directory | Sort-Object Name |
        ForEach-Object { $lines += Get-Row $_ ('models\' + $section[0] + '\' + $_.Name) $section[0] }
}

$out = Join-Path $Root 'MODELS.md'
[IO.File]::WriteAllLines($out, $lines, (New-Object Text.UTF8Encoding($false)))
Write-Host "已写入 $out"

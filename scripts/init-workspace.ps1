# 初始化 FreeModel 本地模型工作区目录骨架（纯本地操作，不联网）。
# 用法：powershell -ExecutionPolicy Bypass -File .\scripts\init-workspace.ps1 -Root D:\FreeModel
param(
    [string]$Root = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'

$dirs = @(
    'engines',
    'engines\llama.cpp\app',
    'models',
    'downloads',
    'logs'
)

if (-not (Test-Path $Root)) {
    New-Item -ItemType Directory -Path $Root -Force | Out-Null
}
$Root = (Resolve-Path $Root).Path

foreach ($rel in $dirs) {
    $full = Join-Path $Root $rel
    if (-not (Test-Path $full)) {
        New-Item -ItemType Directory -Path $full -Force | Out-Null
        Write-Host "created: $full"
    }
}

$cfg = Join-Path $Root 'launcher.json'
if (-not (Test-Path $cfg)) {
    $tplCandidates = @(
        (Join-Path $Root 'launcher.example.json'),
        (Join-Path (Split-Path -Parent $PSScriptRoot) 'configs\launcher.example.json')
    )
    $tpl = $tplCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($tpl) {
        Copy-Item $tpl $cfg
        Write-Host "created: $cfg (from template)"
    }
}

Write-Host ""
Write-Host "工作区初始化完成：$Root"
Write-Host "下一步："
Write-Host "  1. 将推理引擎解压到 $Root\engines\<引擎名>\"
Write-Host "  2. 模型先下载到 $Root\downloads\，校验完成后移入 $Root\models\<模型名>-<量化>\"
Write-Host "  3. 或直接复制 docs\ai-setup-prompts.md 中的提示词交给你的 AI 助手自动完成安装配置"

# 检查这台机器上的 Unity 是否装好、能不能用
# 用法：右键 → 使用 PowerShell 运行
#   powershell -ExecutionPolicy Bypass -File "C:\Users\yyb10\游戏开发\_tools\check-unity.ps1"

$ErrorActionPreference = 'SilentlyContinue'
Write-Host "=== 1. 查找 Unity Hub ===" -ForegroundColor Cyan
$hubPaths = @(
    "D:\UnityHub\Unity Hub.exe",
    "C:\Program Files\Unity Hub\Unity Hub.exe",
    "C:\Program Files (x86)\Unity Hub\Unity Hub.exe"
)
$hub = $hubPaths | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($hub) { Write-Host "  OK  找到 Hub: $hub" -ForegroundColor Green }
else { Write-Host "  X   没找到 Unity Hub，先装 _tools\UnityHubSetup.exe" -ForegroundColor Red }

Write-Host "`n=== 2. 查找 Unity 编辑器 ===" -ForegroundColor Cyan
$roots = @("D:\Unity", "D:\Unity\2022.3", "C:\Program Files\Unity\Hub\Editor", "D:\Program Files\Unity\Hub\Editor")
$editors = @()
foreach ($r in $roots) {
    if (Test-Path $r) {
        Get-ChildItem $r -Recurse -Filter "Unity.exe" -Depth 3 |
            Where-Object { $_.FullName -notmatch 'Hub\\Editor' -or $_.FullName -match '2022' } |
            ForEach-Object { $editors += $_.FullName }
    }
}
$editors = $editors | Sort-Object -Unique
if ($editors) {
    foreach ($e in $editors) {
        $ver = (Get-Item $e).VersionInfo.ProductVersion
        Write-Host "  OK  $e   (版本 $ver)" -ForegroundColor Green
        $exeDir = Split-Path $e
        $buildSupport = Test-Path (Join-Path $exeDir "Data\PlaybackEngines\windowsstandalonesupport")
        if ($buildSupport) { Write-Host "      Windows 构建支持: 已装 (能导出 exe)" -ForegroundColor Green }
        else { Write-Host "      Windows 构建支持: 缺失! 到 Hub 里 Add modules 勾上 Windows Build Support (Mono)" -ForegroundColor Yellow }
    }
} else {
    Write-Host "  X   没找到 Unity.exe" -ForegroundColor Red
}

Write-Host "`n=== 3. 许可证状态 ===" -ForegroundColor Cyan
$lic = @("$env:ProgramData\Unity\Unity_lic.ulf", "$env:ProgramData\Unity\licenses")
foreach ($l in $lic) {
    if (Test-Path $l) { Write-Host "  OK  发现许可证: $l" -ForegroundColor Green }
}
if (-not ($lic | Where-Object { Test-Path $_ })) {
    Write-Host "  ?   没看到许可证文件（也可能在 Hub 里以在线许可方式存在）" -ForegroundColor Yellow
    Write-Host "      打开 Hub → 头像 → Manage licenses → 确认有 Personal 许可" -ForegroundColor Yellow
}

Write-Host "`n=== 4. 磁盘空间 ===" -ForegroundColor Cyan
[System.IO.DriveInfo]::GetDrives() | Where-Object { $_.IsReady -and $_.Name -match '^[CD]:' } | ForEach-Object {
    $freeGB = [math]::Round($_.AvailableFreeSpace / 1GB, 1)
    $color = if ($freeGB -lt 15) { "Yellow" } else { "Green" }
    Write-Host "  $($_.Name) 可用 $freeGB GB" -ForegroundColor $color
}

Write-Host "`n=== 5. 显卡（判断 2D 游戏能否流畅跑） ===" -ForegroundColor Cyan
$gpu = Get-CimInstance Win32_VideoController | Select-Object -ExpandProperty Name
if ($gpu) { $gpu | ForEach-Object { Write-Host "  $_" } } else { Write-Host "  ? 读不到显卡信息（权限限制）" -ForegroundColor Yellow }

Write-Host "`n=== 结论 ===" -ForegroundColor Cyan
if ($editors -and $hub) {
    Write-Host "  环境 OK，把上面的 Unity.exe 路径发给 AI，就能开工了。" -ForegroundColor Green
} else {
    Write-Host "  还差：$(@{}; if(-not $hub){'Unity Hub '}; if(-not $editors){'Unity 编辑器'})" -ForegroundColor Yellow
}
Write-Host ""
Read-Host "按回车关闭"

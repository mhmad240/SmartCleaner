<#
.SYNOPSIS
    تنظيف متصفح Microsoft Edge
.DESCRIPTION
    يحذف ذاكرة التخزين المؤقت، الكوكيز، السجل، وملفات التنزيلات المؤقتة
#>

param(
    [Parameter(Mandatory=$false)]
    [ValidateSet("Light", "Standard", "Aggressive")]
    [string]$Mode = "Standard"
)

$OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

Write-Host "=== تنظيف Microsoft Edge ===" -ForegroundColor Cyan
Write-Host "تاريخ التنفيذ: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" -ForegroundColor Gray

$totalSize = 0
$totalFiles = 0

try {
    # مسارات Edge
    $edgePaths = @(
        "$env:LOCALAPPDATA\Microsoft\Edge\User Data\Default\Cache",
        "$env:LOCALAPPDATA\Microsoft\Edge\User Data\Default\Cache2",
        "$env:LOCALAPPDATA\Microsoft\Edge\User Data\Default\Code Cache",
        "$env:LOCALAPPDATA\Microsoft\Edge\User Data\Default\Service Worker",
        "$env:LOCALAPPDATA\Microsoft\Edge\User Data\Default\GPUCache"
    )
    
    # نفس منطق Chrome ولكن لـ Edge
    foreach ($path in $edgePaths) {
        if (Test-Path $path) {
            $items = Get-ChildItem -Path $path -Recurse -Force -ErrorAction SilentlyContinue
            $pathSize = ($items | Measure-Object -Property Length -Sum).Sum
            $pathFiles = $items.Count
            
            if ($pathFiles -gt 0) {
                Remove-Item -Path "$path\*" -Recurse -Force -ErrorAction SilentlyContinue
                $totalSize += $pathSize
                $totalFiles += $pathFiles
            }
        }
    }
    
    # إرجاع النتيجة
    [PSCustomObject]@{
        Success = $true
        SpaceFreed = $totalSize
        FilesDeleted = $totalFiles
    }
    
} catch {
    [PSCustomObject]@{
        Success = $false
        ErrorMessage = $_.Exception.Message
    }
}
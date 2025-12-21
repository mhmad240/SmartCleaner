<#
.SYNOPSIS
    تنظيف متصفح Mozilla Firefox
#>

param(
    [Parameter(Mandatory=$false)]
    [ValidateSet("Light", "Standard", "Aggressive")]
    [string]$Mode = "Standard"
)

Write-Host "=== تنظيف Mozilla Firefox ===" -ForegroundColor Cyan

$totalSize = 0
$totalFiles = 0

try {
    # البحث عن مجلد Firefox
    $firefoxProfiles = "$env:APPDATA\Mozilla\Firefox\Profiles"
    
    if (Test-Path $firefoxProfiles) {
        $profiles = Get-ChildItem -Path $firefoxProfiles -Directory
        
        foreach ($profile in $profiles) {
            $cachePath = Join-Path $profile.FullName "cache2"
            if (Test-Path $cachePath) {
                $items = Get-ChildItem -Path $cachePath -Recurse -Force -ErrorAction SilentlyContinue
                $pathSize = ($items | Measure-Object -Property Length -Sum).Sum
                $pathFiles = $items.Count
                
                if ($pathFiles -gt 0) {
                    Remove-Item -Path "$cachePath\*" -Recurse -Force -ErrorAction SilentlyContinue
                    $totalSize += $pathSize
                    $totalFiles += $pathFiles
                }
            }
        }
    }
    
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
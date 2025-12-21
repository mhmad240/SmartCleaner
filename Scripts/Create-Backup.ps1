# ====================================================
# Create-Backup.ps1
# واجهة تشغيل نظام النسخ الاحتياطي
# ====================================================

# استيراد محرك النسخ الاحتياطي
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$BackupModule = Join-Path $ScriptDir "UnifiedBackup.ps1"

if (Test-Path $BackupModule) {
    . $BackupModule
} else {
    Write-Error "محرك النسخ الاحتياطي غير موجود في: $BackupModule"
    exit 1
}

# 1. تهيئة النظام
Initialize-BackupSystem | Out-Null

# 2. تحديد ما سيتم نسخه احتياطياً (افتراضياً: بروفايلات المتصفحات)
Write-Host "جاري إنشاء نسخة احتياطية لبروفايلات المتصفحات..." -ForegroundColor Cyan

$Results = @()

# نسخ Chrome
try {
    $chromeResult = Backup-BrowserProfile -Browser "Chrome"
    if ($chromeResult.Success) { $Results += $chromeResult }
} catch {}

# نسخ Edge
try {
    $edgeResult = Backup-BrowserProfile -Browser "Edge"
    if ($edgeResult.Success) { $Results += $edgeResult }
} catch {}

# 3. إرجاع النتيجة للتطبيق (C#)
$Success = $Results.Count -gt 0
$TotalSize = ($Results | Measure-Object -Property SizeMB -Sum).Sum

[PSCustomObject]@{
    Success = $Success
    SpaceFreed = 0
    FilesDeleted = 0
    TotalSpaceFreedMB = $TotalSize
    Details = "تم إنشاء $($Results.Count) نقطة استعادة بنجاح"
}

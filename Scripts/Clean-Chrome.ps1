<#
.SYNOPSIS
    تنظيف متصفح Google Chrome
.DESCRIPTION
    يحذف ذاكرة التخزين المؤقت، الكوكيز، السجل، وملفات التنزيلات المؤقتة
.PARAMETER Mode
    وضع التنظيف: Light, Standard, Aggressive
.EXAMPLE
    .\Clean-Chrome.ps1 -Mode Standard
#>

param(
    [Parameter(Mandatory=$false)]
    [ValidateSet("Light", "Standard", "Aggressive")]
    [string]$Mode = "Standard"
)

# إعدادات الترميز للغة العربية
$OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

Write-Host "=== تنظيف Google Chrome ===" -ForegroundColor Cyan
Write-Host "الوضع: $Mode" -ForegroundColor Yellow
Write-Host "تاريخ التنفيذ: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" -ForegroundColor Gray

$totalSize = 0
$totalFiles = 0
$errors = @()

try {
    # مسارات Chrome
    $chromePaths = @(
        "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\Cache",
        "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\Cache2",
        "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\Code Cache",
        "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\Service Worker",
        "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\GPUCache"
    )
    
    # إضافة مسارات إضافية لوضع Standard أو Aggressive
    if ($Mode -in "Standard", "Aggressive") {
        $chromePaths += @(
            "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\Cookies",
            "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\Local Storage",
            "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\Session Storage",
            "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\IndexedDB"
        )
    }
    
    # إضافة السجل لوضع Aggressive
    if ($Mode -eq "Aggressive") {
        $chromePaths += @(
            "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\History",
            "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\Visited Links",
            "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\Top Sites",
            "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\Favicons"
        )
    }
    
    # تنظيف كل مسار
    foreach ($path in $chromePaths) {
        if (Test-Path $path) {
            Write-Host "جارٍ تنظيف: $path" -ForegroundColor Gray
            
            try {
                $items = Get-ChildItem -Path $path -Recurse -Force -ErrorAction SilentlyContinue
                $pathSize = ($items | Measure-Object -Property Length -Sum).Sum
                $pathFiles = $items.Count
                
                if ($pathFiles -gt 0) {
                    Remove-Item -Path "$path\*" -Recurse -Force -ErrorAction SilentlyContinue
                    
                    $totalSize += $pathSize
                    $totalFiles += $pathFiles
                    
                    Write-Host "  ✓ تم حذف: $pathFiles ملف ($([math]::Round($pathSize/1MB, 2)) MB)" -ForegroundColor Green
                } else {
                    Write-Host "  ℹ لا توجد ملفات" -ForegroundColor Blue
                }
            } catch {
                $errors += "خطأ في $path : $_"
                Write-Host "  ✗ خطأ: $_" -ForegroundColor Red
            }
        } else {
            Write-Host "  ℹ المسار غير موجود: $path" -ForegroundColor DarkGray
        }
    }
    
    # تنظيف سجل التحميلات
    if ($Mode -in "Standard", "Aggressive") {
        $downloadsPath = "$env:USERPROFILE\Downloads"
        if (Test-Path $downloadsPath) {
            $tempDownloads = Get-ChildItem -Path $downloadsPath -Filter "*.tmp" -Recurse -Force -ErrorAction SilentlyContinue
            $tempDownloads += Get-ChildItem -Path $downloadsPath -Filter "*.crdownload" -Recurse -Force -ErrorAction SilentlyContinue
            
            foreach ($file in $tempDownloads) {
                try {
                    Remove-Item -Path $file.FullName -Force -ErrorAction SilentlyContinue
                    $totalSize += $file.Length
                    $totalFiles++
                } catch {
                    # تجاهل الأخطاء
                }
            }
        }
    }
    
    # إخراج النتائج
    Write-Host "`n=== النتائج ===" -ForegroundColor Cyan
    Write-Host "الملفات المحذوفة: $totalFiles" -ForegroundColor Green
    Write-Host "المساحة المحررة: $([math]::Round($totalSize/1MB, 2)) MB" -ForegroundColor Green
    
    if ($errors.Count -gt 0) {
        Write-Host "الأخطاء: $($errors.Count)" -ForegroundColor Yellow
        foreach ($error in $errors) {
            Write-Host "  • $error" -ForegroundColor DarkYellow
        }
    }
    
    # إرجاع النتيجة ككائن
    [PSCustomObject]@{
        Success = $true
        SpaceFreed = $totalSize
        FilesDeleted = $totalFiles
        ErrorCount = $errors.Count
        Errors = $errors
    }
    
} catch {
    Write-Host "خطأ عام: $_" -ForegroundColor Red
    [PSCustomObject]@{
        Success = $false
        ErrorMessage = $_.Exception.Message
    }
}
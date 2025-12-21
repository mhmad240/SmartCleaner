# ============================================================================
# 🔍 04-FileScanner.ps1 - ماسح الملفات المؤقتة المتقدم
# ============================================================================

<#
.SYNOPSIS
    ماسح ضوئي متقدم للملفات المؤقتة والمتكررة

.DESCRIPTION
    يقوم بمسح النظام للعثور على الملفات المؤقتة والكبيرة والمكررة
    مع تحليل استخدام المساحة وتصور بياني للنتائج

.FEATURES
    • مسح ضوئي للمسارات الشائعة للملفات المؤقتة
    • تحليل استخدام المساحة برسوم بيانية
    • كشف الملفات المكررة
    • تحديد الملفات الكبيرة التي تستهلك المساحة
    • حذف انتقائي مع معاينة مسبقة
    • تقارير تفصيلية مع تصورات بصرية

.AUTHOR
    محمد العمر - 2025

.VERSION
    1.0.0
#>

# ============================================================================
# 📁 استيراد الوحدات المطلوبة
# ============================================================================

# استيراد وحدات النظام
$requiredModules = @(
    "modules\core\03-LoggingSystem.ps1",
    "modules\utils\01-Configuration.ps1",
    "modules\utils\02-Reporting.ps1"
)

foreach ($module in $requiredModules) {
    if (Test-Path $module) {
        try {
            . $module
            Write-Log -Message "تم تحميل الوحدة: $module" -Level "DEBUG" -Source "FileScanner"
        } catch {
            Write-Log -Message "خطأ في تحميل ${module}: $_" -Level "ERROR" -Source "FileScanner"
        }
    }
}

# ============================================================================
# 📊 الفئات (Classes) لنظام المسح
# ============================================================================

class ScannedFile {
    [string]$Path
    [string]$Name
    [string]$Extension
    [long]$Size
    [string]$SizeFormatted
    [datetime]$LastModified
    [string]$LastAccess
    [string]$Owner
    [string]$Category
    [int]$AgeDays
    [string]$Status
    [bool]$IsDirectory
    [int]$FileCount
    [string]$DuplicateHash
    
    ScannedFile([string]$path) {
        $this.Path = $path
        $this.Name = [System.IO.Path]::GetFileName($path)
        $this.Extension = [System.IO.Path]::GetExtension($path).ToLower()
        $this.Category = "غير مصنف"
        $this.Status = "مكتشف"
    }
    
    [void] Analyze() {
        if (Test-Path $this.Path) {
            $item = Get-Item $this.Path -ErrorAction SilentlyContinue
            
            if ($item) {
                $this.IsDirectory = $item.PSIsContainer
                
                if ($this.IsDirectory) {
                    # تحليل المجلد
                    $files = Get-ChildItem -Path $this.Path -Recurse -File -ErrorAction SilentlyContinue
                    $this.Size = ($files | Measure-Object -Property Length -Sum).Sum
                    $this.FileCount = $files.Count
                } else {
                    # تحليل الملف
                    $this.Size = $item.Length
                    $this.FileCount = 1
                }
                
                $this.SizeFormatted = Format-Size $this.Size
                $this.LastModified = $item.LastWriteTime
                $this.LastAccess = $item.LastAccessTime.ToString("yyyy-MM-dd")
                $this.AgeDays = ((Get-Date) - $this.LastModified).Days
                
                # تحديد المالك
                try {
                    $acl = Get-Acl -Path $this.Path -ErrorAction SilentlyContinue
                    if ($acl -and $acl.Owner) {
                        $this.Owner = $acl.Owner
                    } else {
                        $this.Owner = "غير معروف"
                    }
                } catch {
                    $this.Owner = "غير معروف"
                }
                
                # تصنيف الملف
                $this.Category = $this.ClassifyFile()
            }
        }
    }
    
    [string] ClassifyFile() {
        $this.Extension = $this.Extension
        
        $categories = @{
            # ملفات مؤقتة
            '.tmp' = 'مؤقت'; '.temp' = 'مؤقت'; '.log' = 'سجلات'
            '.cache' = 'كاش'; '.crash' = 'أخطاء'; '.dmp' = 'تفريغ ذاكرة'
            
            # ملفات نظام
            '.sys' = 'نظام'; '.dll' = 'مكتبة'; '.exe' = 'تنفيذي'
            
            # ملفات وسائط
            '.mp4' = 'فيديو'; '.mp3' = 'صوت'; '.jpg' = 'صورة'
            '.png' = 'صورة'; '.pdf' = 'مستند'; '.doc' = 'مستند'
            
            # ملفات أرشيف
            '.zip' = 'مضغوط'; '.rar' = 'مضغوط'; '.7z' = 'مضغوط'
            
            # ملفات بيانات
            '.db' = 'قاعدة بيانات'; '.sql' = 'قاعدة بيانات'
        }
        
        if ($categories.ContainsKey($this.Extension)) {
            return $categories[$this.Extension]
        }
        
        if ($this.IsDirectory) {
            return 'مجلد'
        }
        
        return 'آخر'
    }
}

class ScanResult {
    [string]$ScanID
    [datetime]$Timestamp
    [string]$ScanType
    [System.Collections.Generic.List[ScannedFile]]$Files
    [hashtable]$Statistics
    [hashtable]$SpaceAnalysis
    [string]$ScanPath
    [int]$TotalItems
    [long]$TotalSize
    [timespan]$ScanDuration
    
    ScanResult([string]$scanType, [string]$scanPath) {
        $this.ScanID = [guid]::NewGuid().ToString()
        $this.Timestamp = Get-Date
        $this.ScanType = $scanType
        $this.ScanPath = $scanPath
        $this.Files = [System.Collections.Generic.List[ScannedFile]]::new()
        $this.TotalItems = 0
        $this.TotalSize = 0
        $this.Statistics = @{}
        $this.SpaceAnalysis = @{}
    }
    
    [void] AddFile([ScannedFile]$file) {
        $this.Files.Add($file)
        $this.TotalItems++
        $this.TotalSize += $file.Size
    }
    
    [void] CalculateStatistics() {
        if ($this.Files.Count -eq 0) { return }
        
        # الإحصائيات الأساسية
        $this.Statistics = @{
            TotalFiles = $this.Files.Count
            TotalSize = Format-Size $this.TotalSize
            AverageSize = Format-Size ($this.TotalSize / $this.Files.Count)
            OldestFile = ($this.Files | Sort-Object AgeDays -Descending | Select-Object -First 1).AgeDays
            NewestFile = ($this.Files | Sort-Object AgeDays | Select-Object -First 1).AgeDays
            ScanDuration = $this.ScanDuration.TotalSeconds.ToString("N1") + " ثانية"
        }
        
        # تحليل المساحة حسب النوع
        $categories = @{}
        foreach ($file in $this.Files) {
            if (-not $categories.ContainsKey($file.Category)) {
                $categories[$file.Category] = 0
            }
            $categories[$file.Category] += $file.Size
        }
        
        $this.SpaceAnalysis.Categories = $categories
        
        # أكبر 10 ملفات
        $largestFiles = $this.Files | Sort-Object Size -Descending | Select-Object -First 10
        $this.SpaceAnalysis.LargestFiles = @($largestFiles)
        
        # توزيع الملفات حسب الحجم
        $sizeRanges = @{
            "صغير (< 1MB)" = 0
            "متوسط (1MB-10MB)" = 0
            "كبير (10MB-100MB)" = 0
            "ضخم (> 100MB)" = 0
        }
        
        foreach ($file in $this.Files) {
            if ($file.Size -lt 1MB) { $sizeRanges["صغير (< 1MB)"]++ }
            elseif ($file.Size -lt 10MB) { $sizeRanges["متوسط (1MB-10MB)"]++ }
            elseif ($file.Size -lt 100MB) { $sizeRanges["كبير (10MB-100MB)"]++ }
            else { $sizeRanges["ضخم (> 100MB)"]++ }
        }
        
        $this.SpaceAnalysis.SizeDistribution = $sizeRanges
    }
    
    [hashtable] GetSummary() {
        return @{
            ScanID = $this.ScanID
            ScanType = $this.ScanType
            Timestamp = $this.Timestamp
            TotalItems = $this.TotalItems
            TotalSize = Format-Size $this.TotalSize
            ScanPath = $this.ScanPath
            ScanDuration = $this.ScanDuration
        }
    }
}

# ============================================================================
# 🎯 الوظائف الرئيسية لنظام المسح
# ============================================================================

function Invoke-FileScanner {
    <#
    .SYNOPSIS
        الواجهة الرئيسية لماسح الملفات
    
    .DESCRIPTION
        يعرض القائمة الرئيسية مع جميع خيارات المسح والتحليل
        
    .EXAMPLE
        Invoke-FileScanner
    #>
    
    do {
        Clear-Host
        Write-Host "`n🔍 ماسح الملفات المؤقتة - Smart Cleaner" -ForegroundColor Cyan
        Write-Host "=" * 60 -ForegroundColor DarkCyan
        
        Write-Host "`n🎯 اكتشف الملفات التي تستهلك مساحتك" -ForegroundColor White
        Write-Host "    تحليل ذكي للمساحة مع تصورات بصرية" -ForegroundColor Gray
        
        Write-Host "`n📋 أنواع المسح المتاحة:" -ForegroundColor Cyan
        Write-Host " [1] مسح سريع - المسارات الشائعة للملفات المؤقتة" -ForegroundColor White
        Write-Host " [2] مسح شامل - جميع محركات الأقراص" -ForegroundColor Yellow
        Write-Host " [3] مسح مخصص - مسار محدد من المستخدم" -ForegroundColor Green
        Write-Host " [4] كشف الملفات المكررة" -ForegroundColor Magenta
        Write-Host " [5] البحث عن الملفات الكبيرة" -ForegroundColor Red
        Write-Host " [6] تحليل استخدام المساحة برسوم بيانية" -ForegroundColor Cyan
        
        Write-Host "`n📊 إدارة النتائج:" -ForegroundColor Cyan
        Write-Host " [H] عرض التقارير السابقة" -ForegroundColor White
        Write-Host " [S] إعدادات الماسح" -ForegroundColor White
        Write-Host " [A] أدوات متقدمة" -ForegroundColor Yellow
        Write-Host " [R] إعادة تحليل مسح سابق" -ForegroundColor Gray
        
        Write-Host "`n🔧 الخيارات:" -ForegroundColor Cyan
        Write-Host " [D] تنظيف انتقائي" -ForegroundColor Green
        Write-Host " [E] تصدير النتائج" -ForegroundColor White
        Write-Host " [Q] العودة للقائمة الرئيسية" -ForegroundColor Red
        
        $choice = Read-Host "`nاختر نوع المسح"
        
        switch ($choice.ToUpper()) {
            '1' {
                Start-QuickScan
            }
            
            '2' {
                Start-FullSystemScan
            }
            
            '3' {
                Start-CustomPathScan
            }
            
            '4' {
                Find-DuplicateFiles
            }
            
            '5' {
                Find-LargeFiles
            }
            
            '6' {
                Show-SpaceAnalysis
            }
            
            'H' {
                Show-ScanHistory
            }
            
            'S' {
                Show-FileScannerSettings
            }
            
            'A' {
                Show-AdvancedTools
            }
            
            'R' {
                Reanalyze-ScanResults
            }
            
            'D' {
                Start-SelectiveCleanup
            }
            
            'E' {
                Export-ScanResults
            }
            
            'Q' {
                Write-Host "العودة للقائمة الرئيسية..." -ForegroundColor Gray
                return
            }
            
            default {
                Write-Host "خيار غير صالح!" -ForegroundColor Red
                Pause
            }
        }
    } while ($true)
}

# ============================================================================
# 🔄 وظائف المسح المختلفة
# ============================================================================

function Start-QuickScan {
    <#
    .SYNOPSIS
        مسح سريع للمسارات الشائعة للملفات المؤقتة
    #>
    
    Write-Host "`n⚡ بدء المسح السريع..." -ForegroundColor Cyan
    Write-Host "جاري مسح المسارات الشائعة للملفات المؤقتة" -ForegroundColor White
    
    $scanResult = [ScanResult]::new("QuickScan", "Common Temp Paths")
    $startTime = Get-Date
    
    # قائمة المسارات الشائعة للملفات المؤقتة
    $commonPaths = @(
        # مسارات Windows المؤقتة
        $env:TEMP,
        "$env:WINDIR\Temp",
        "$env:WINDIR\Logs",
        "$env:WINDIR\Minidump",
        
        # مسارات المستخدم المؤقتة
        "$env:LOCALAPPDATA\Temp",
        "$env:USERPROFILE\AppData\Local\Temp",
        
        # كاش المتصفحات
        "$env:LOCALAPPDATA\Google\Chrome\User Data\Default\Cache",
        "$env:LOCALAPPDATA\Microsoft\Edge\User Data\Default\Cache",
        
        # سجلات البرامج
        "$env:USERPROFILE\AppData\Local\Microsoft\Windows\INetCache",
        "$env:USERPROFILE\AppData\Local\Microsoft\Windows\INetCookies",
        
        # مسارات التحميل
        "$env:USERPROFILE\Downloads",
        "$env:USERPROFILE\Desktop",
        
        # ملفات النظام المؤقتة
        "$env:USERPROFILE\AppData\Local\CrashDumps",
        "$env:PROGRAMDATA\Microsoft\Windows\WER",
        
        # كاش Windows Update
        "$env:WINDIR\SoftwareDistribution\Download"
    )
    
    $scannedCount = 0
    $totalPaths = $commonPaths.Count
    
    foreach ($path in $commonPaths) {
        $scannedCount++
        $progress = [math]::Round(($scannedCount / $totalPaths) * 100, 1)
        
        Write-Progress -Activity "المسح السريع" -Status "جاري المسح: $path" `
                      -PercentComplete $progress -CurrentOperation "مسار $scannedCount من $totalPaths"
        
        if (Test-Path $path) {
            Write-Host "   🔍 مسح: $path" -ForegroundColor Gray
            
            try {
                $items = Get-ChildItem -Path $path -Recurse -ErrorAction SilentlyContinue | 
                        Where-Object { $_.PSIsContainer -eq $false } |
                        Select-Object -First 50  # تحديد للسرعة
                
                foreach ($item in $items) {
                    $scannedFile = [ScannedFile]::new($item.FullName)
                    $scannedFile.Analyze()
                    $scanResult.AddFile($scannedFile)
                }
                
                # إضافة المجلد نفسه للتحليل
                $folderFile = [ScannedFile]::new($path)
                $folderFile.Analyze()
                $scanResult.AddFile($folderFile)
                
            } catch {
                Write-Host "   ⚠️  تعذر مسح: $path" -ForegroundColor Yellow
            }
        }
    }
    
    Write-Progress -Activity "المسح السريع" -Completed
    
    $scanResult.ScanDuration = (Get-Date) - $startTime
    $scanResult.CalculateStatistics()
    
    Write-Host "`n✅ اكتمل المسح السريع" -ForegroundColor Green
    Write-Host "   الوقت المستغرق: $($scanResult.ScanDuration.TotalSeconds.ToString('N1')) ثانية" -ForegroundColor Gray
    Write-Host "   الملفات المكتشفة: $($scanResult.TotalItems)" -ForegroundColor Gray
    Write-Host "   المساحة الإجمالية: $(Format-Size $scanResult.TotalSize)" -ForegroundColor Gray
    
    # حفظ النتائج وعرضها
    Save-ScanResult -ScanResult $scanResult
    Show-ScanResult -ScanResult $scanResult
    
    return $scanResult
}

function Start-FullSystemScan {
    <#
    .SYNOPSIS
        مسح شامل لجميع محركات الأقراص
    #>
    
    Write-Host "`n🌐 بدء المسح الشامل..." -ForegroundColor Cyan
    Write-Host "هذا المسح قد يستغرق وقتاً طويلاً" -ForegroundColor Yellow
    
    $confirm = Read-Host "هل تريد المتابعة؟ [Y/N]"
    if ($confirm -ne 'Y') {
        Write-Host "تم الإلغاء" -ForegroundColor Gray
        return
    }
    
    $scanResult = [ScanResult]::new("FullSystemScan", "All Drives")
    $startTime = Get-Date
    
    # الحصول على جميع محركات الأقراص
    $drives = Get-PSDrive -PSProvider FileSystem | Where-Object { $_.Used -gt 0 }
    
    Write-Host "`n📁 محركات الأقراص المكتشفة:" -ForegroundColor White
    foreach ($drive in $drives) {
        $usedSpace = Format-Size $drive.Used
        $freeSpace = Format-Size $drive.Free
        Write-Host "   $($drive.Name): مُستخدم $usedSpace | متبقي $freeSpace" -ForegroundColor Gray
    }
    
    $driveCount = $drives.Count
    $currentDrive = 0
    
    foreach ($drive in $drives) {
        $currentDrive++
        $drivePath = $drive.Root
        $progress = [math]::Round(($currentDrive / $driveCount) * 100, 1)
        
        Write-Host "`n💿 مسح محرك: $($drive.Name)" -ForegroundColor Yellow
        
        # مسح المسارات المهمة فقط (للحفاظ على السرعة)
        $importantPaths = @(
            "$drivePath\Windows\Temp",
            "$drivePath\Users",
            "$drivePath\ProgramData",
            "$drivePath\Program Files",
            "$drivePath\Program Files (x86)"
        )
        
        foreach ($path in $importantPaths) {
            if (Test-Path $path) {
                Write-Host "   🔍 مسح: $path" -ForegroundColor Gray
                
                try {
                    # مسح الملفات القديمة فقط (أكثر من 30 يوم) للسرعة
                    $items = Get-ChildItem -Path $path -Recurse -ErrorAction SilentlyContinue | 
                            Where-Object { 
                                $_.PSIsContainer -eq $false -and 
                                $_.LastWriteTime -lt (Get-Date).AddDays(-30)
                            } |
                            Select-Object -First 100
                    
                    foreach ($item in $items) {
                        $scannedFile = [ScannedFile]::new($item.FullName)
                        $scannedFile.Analyze()
                        $scanResult.AddFile($scannedFile)
                    }
                    
                } catch {
                    Write-Host "   ⚠️  تعذر مسح: $path" -ForegroundColor Yellow
                }
            }
        }
    }
    
    $scanResult.ScanDuration = (Get-Date) - $startTime
    $scanResult.CalculateStatistics()
    
    Write-Host "`n✅ اكتمل المسح الشامل" -ForegroundColor Green
    Write-Host "   الوقت المستغرق: $($scanResult.ScanDuration.ToString('hh\:mm\:ss'))" -ForegroundColor Gray
    Write-Host "   الملفات المكتشفة: $($scanResult.TotalItems)" -ForegroundColor Gray
    
    Save-ScanResult -ScanResult $scanResult
    Show-ScanResult -ScanResult $scanResult
    
    return $scanResult
}

function Start-CustomPathScan {
    <#
    .SYNOPSIS
        مسح مسار مخصص من المستخدم
    #>
    
    Write-Host "`n🎯 مسح مسار مخصص" -ForegroundColor Cyan
    
    $path = Read-Host "أدخل المسار الكامل للمسح (أو اضغط Enter للمسار الحالي)"
    
    if ([string]::IsNullOrWhiteSpace($path)) {
        $path = Get-Location
    }
    
    if (-not (Test-Path $path)) {
        Write-Host "المسار غير موجود!" -ForegroundColor Red
        Pause
        return
    }
    
    Write-Host "`n📁 بدء مسح المسار: $path" -ForegroundColor White
    
    $scanTypes = @{
        '1' = 'سريع (الملفات القديمة فقط)'
        '2' = 'كامل (جميع الملفات)'
        '3' = 'بحث عن ملفات محددة'
    }
    
    Write-Host "`n📋 أنواع المسح:" -ForegroundColor Cyan
    foreach ($key in $scanTypes.Keys) {
        Write-Host " [$key] $($scanTypes[$key])" -ForegroundColor White
    }
    
    $scanChoice = Read-Host "اختر نوع المسح"
    
    $scanResult = [ScanResult]::new("CustomPathScan", $path)
    $startTime = Get-Date
    
    switch ($scanChoice) {
        '1' {
            # مسح سريع للملفات القديمة
            Write-Host "جاري المسح السريع للملفات القديمة..." -ForegroundColor Gray
            
            $items = Get-ChildItem -Path $path -Recurse -ErrorAction SilentlyContinue | 
                    Where-Object { 
                        $_.PSIsContainer -eq $false -and 
                        $_.LastWriteTime -lt (Get-Date).AddDays(-30)
                    }
        }
        
        '2' {
            # مسح كامل
            Write-Host "جاري المسح الكامل..." -ForegroundColor Gray
            
            $items = Get-ChildItem -Path $path -Recurse -ErrorAction SilentlyContinue | 
                    Where-Object { $_.PSIsContainer -eq $false }
        }
        
        '3' {
            # بحث عن ملفات محددة
            $extensions = Read-Host "أدخل الامتدادات (مفصولة بفواصل)، مثال: .tmp,.log,.bak"
            
            $extArray = $extensions.Split(',') | ForEach-Object { $_.Trim() }
            
            Write-Host "جاري البحث عن: $($extArray -join ', ')" -ForegroundColor Gray
            
            $items = Get-ChildItem -Path $path -Recurse -ErrorAction SilentlyContinue | 
                    Where-Object { 
                        $_.PSIsContainer -eq $false -and 
                        $extArray -contains $_.Extension.ToLower()
                    }
        }
        
        default {
            Write-Host "خيار غير صالح!" -ForegroundColor Red
            return
        }
    }
    
    $itemCount = 0
    $totalItems = @($items).Count
    
    foreach ($item in $items) {
        $itemCount++
        
        if ($itemCount % 100 -eq 0) {
            $progress = [math]::Round(($itemCount / $totalItems) * 100, 1)
            Write-Progress -Activity "مسح المسار المخصص" -Status "جاري معالجة الملفات..." `
                          -PercentComplete $progress -CurrentOperation "ملف $itemCount من $totalItems"
        }
        
        $scannedFile = [ScannedFile]::new($item.FullName)
        $scannedFile.Analyze()
        $scanResult.AddFile($scannedFile)
    }
    
    Write-Progress -Activity "مسح المسار المخصص" -Completed
    
    $scanResult.ScanDuration = (Get-Date) - $startTime
    $scanResult.CalculateStatistics()
    
    Write-Host "`n✅ اكتمل مسح المسار المخصص" -ForegroundColor Green
    Write-Host "   الملفات المكتشفة: $($scanResult.TotalItems)" -ForegroundColor Gray
    
    Save-ScanResult -ScanResult $scanResult
    Show-ScanResult -ScanResult $scanResult
    
    return $scanResult
}

function Find-DuplicateFiles {
    <#
    .SYNOPSIS
        البحث عن الملفات المكررة
    #>
    
    Write-Host "`n🔍 البحث عن الملفات المكررة..." -ForegroundColor Cyan
    Write-Host "هذه العملية قد تستغرق وقتاً طويلاً" -ForegroundColor Yellow
    
    $path = Read-Host "أدخل المسار للبحث (اتركه فارغاً للمسار الحالي)"
    
    if ([string]::IsNullOrWhiteSpace($path)) {
        $path = Get-Location
    }
    
    if (-not (Test-Path $path)) {
        Write-Host "المسار غير موجود!" -ForegroundColor Red
        return
    }
    
    $scanResult = [ScanResult]::new("DuplicateFinder", $path)
    $startTime = Get-Date
    
    Write-Host "`n📊 جاري جمع المعلومات عن الملفات..." -ForegroundColor White
    
    # جمع جميع الملفات مع معلوماتها
    $allFiles = Get-ChildItem -Path $path -Recurse -File -ErrorAction SilentlyContinue
    
    Write-Host "   عدد الملفات المكتشفة: $($allFiles.Count)" -ForegroundColor Gray
    
    if ($allFiles.Count -eq 0) {
        Write-Host "لا توجد ملفات للمسح!" -ForegroundColor Yellow
        return
    }
    
    # تجميع الملفات حسب الحجم (الملفات بنفس الحجم قد تكون مكررة)
    $filesBySize = @{}
    
    $fileCount = 0
    $totalFiles = $allFiles.Count
    
    foreach ($file in $allFiles) {
        $fileCount++
        
        if ($fileCount % 100 -eq 0) {
            $progress = [math]::Round(($fileCount / $totalFiles) * 100, 1)
            Write-Progress -Activity "تحليل الملفات" -Status "جمع معلومات الملفات..." `
                          -PercentComplete $progress -CurrentOperation "ملف $fileCount من $totalFiles"
        }
        
        $size = $file.Length
        
        if (-not $filesBySize.ContainsKey($size)) {
            $filesBySize[$size] = @()
        }
        
        $filesBySize[$size] += $file
    }
    
    Write-Progress -Activity "تحليل الملفات" -Completed
    
    # البحث عن الملفات المكررة (بنفس الحجم)
    $duplicateGroups = $filesBySize.GetEnumerator() | Where-Object { $_.Value.Count -gt 1 }
    
    Write-Host "`n📈 تحليل الملفات المكررة:" -ForegroundColor White
    Write-Host "   مجموعات الملفات المكررة المحتملة: $($duplicateGroups.Count)" -ForegroundColor Gray
    
    $duplicateCount = 0
    $spaceWasted = 0
    
    foreach ($group in $duplicateGroups) {
        $groupFiles = $group.Value
        
        # إضافة الملفات للنتائج
        foreach ($file in $groupFiles) {
            $scannedFile = [ScannedFile]::new($file.FullName)
            $scannedFile.Analyze()
            $scannedFile.DuplicateHash = "Group_$($group.Key)"
            $scanResult.AddFile($scannedFile)
            
            $duplicateCount++
            $spaceWasted += $file.Length
        }
    }
    
    $scanResult.ScanDuration = (Get-Date) - $startTime
    
    # تحديث الإحصائيات
    $scanResult.Statistics = @{
        TotalFilesScanned = $totalFiles
        DuplicateGroups = $duplicateGroups.Count
        DuplicateFiles = $duplicateCount
        SpaceWasted = Format-Size $spaceWasted
        PotentialSavings = Format-Size ($spaceWasted / 2)  # افتراضياً يمكن حذف نصفها
    }
    
    Write-Host "`n✅ اكتمل البحث عن الملفات المكررة" -ForegroundColor Green
    Write-Host "   الملفات المكررة: $duplicateCount" -ForegroundColor Gray
    Write-Host "   المساحة المهدرة: $(Format-Size $spaceWasted)" -ForegroundColor Gray
    Write-Host "   التوفير المحتمل: $(Format-Size ($spaceWasted / 2))" -ForegroundColor Green
    
    Save-ScanResult -ScanResult $scanResult
    
    if ($duplicateGroups.Count -gt 0) {
        Show-DuplicateReport -ScanResult $scanResult
    } else {
        Write-Host "لم يتم العثور على ملفات مكررة!" -ForegroundColor Yellow
        Pause
    }
    
    return $scanResult
}

function Find-LargeFiles {
    <#
    .SYNOPSIS
        البحث عن الملفات الكبيرة
    #>
    
    Write-Host "`n📏 البحث عن الملفات الكبيرة..." -ForegroundColor Cyan
    
    $path = Read-Host "أدخل المسار للبحث (اتركه فارغاً للمسار الحالي)"
    
    if ([string]::IsNullOrWhiteSpace($path)) {
        $path = Get-Location
    }
    
    $minSizeInput = Read-Host "أدقل حجم الملف (ميغابايت) [افتراضي: 100]"
    $minSize = if ([int]::TryParse($minSizeInput, [ref]$null)) { [int]$minSizeInput * 1MB } else { 100MB }
    
    Write-Host "`n🔍 جاري البحث عن ملفات أكبر من $(Format-Size $minSize)..." -ForegroundColor White
    
    $scanResult = [ScanResult]::new("LargeFilesFinder", $path)
    $startTime = Get-Date
    
    try {
        $largeFiles = Get-ChildItem -Path $path -Recurse -File -ErrorAction SilentlyContinue | 
                     Where-Object { $_.Length -ge $minSize } |
                     Sort-Object Length -Descending
        
        $fileCount = 0
        $totalFiles = @($largeFiles).Count
        
        Write-Host "   الملفات الكبيرة المكتشفة: $totalFiles" -ForegroundColor Gray
        
        foreach ($file in $largeFiles) {
            $fileCount++
            
            $scannedFile = [ScannedFile]::new($file.FullName)
            $scannedFile.Analyze()
            $scanResult.AddFile($scannedFile)
            
            Write-Host "   📄 $($file.Name) - $(Format-Size $file.Length)" -ForegroundColor Gray
        }
        
    } catch {
        Write-Host "خطأ في البحث: $_" -ForegroundColor Red
    }
    
    $scanResult.ScanDuration = (Get-Date) - $startTime
    $scanResult.CalculateStatistics()
    
    Write-Host "`n✅ اكتمل البحث عن الملفات الكبيرة" -ForegroundColor Green
    Write-Host "   الملفات المكتشفة: $($scanResult.TotalItems)" -ForegroundColor Gray
    Write-Host "   إجمالي المساحة: $(Format-Size $scanResult.TotalSize)" -ForegroundColor Gray
    
    Save-ScanResult -ScanResult $scanResult
    
    if ($scanResult.TotalItems -gt 0) {
        Show-LargeFilesReport -ScanResult $scanResult
    } else {
        Write-Host "لم يتم العثور على ملفات كبيرة!" -ForegroundColor Yellow
        Pause
    }
    
    return $scanResult
}

# ============================================================================
# 📊 وظائف التقارير والعرض
# ============================================================================

function Show-ScanResult {
    <#
    .SYNOPSIS
        عرض نتائج المسح
    #>
    
    param([ScanResult]$ScanResult)
    
    do {
        Clear-Host
        Write-Host "`n📊 نتائج المسح - $($ScanResult.ScanType)" -ForegroundColor Cyan
        Write-Host "=" * 70 -ForegroundColor DarkCyan
        
        $summary = $ScanResult.GetSummary()
        
        Write-Host "`n📋 معلومات المسح:" -ForegroundColor White
        Write-Host "   معرف المسح: $($summary.ScanID)" -ForegroundColor Gray
        Write-Host "   نوع المسح: $($summary.ScanType)" -ForegroundColor Gray
        Write-Host "   المسار: $($summary.ScanPath)" -ForegroundColor Gray
        Write-Host "   التاريخ: $($summary.Timestamp.ToString('yyyy-MM-dd HH:mm:ss'))" -ForegroundColor Gray
        Write-Host "   المدة: $($summary.ScanDuration.TotalSeconds.ToString('N1')) ثانية" -ForegroundColor Gray
        
        Write-Host "`n📈 الإحصائيات:" -ForegroundColor White
        Write-Host "   إجمالي العناصر: $($summary.TotalItems)" -ForegroundColor Gray
        Write-Host "   المساحة الإجمالية: $($summary.TotalSize)" -ForegroundColor Gray
        
        if ($ScanResult.Statistics.Count -gt 0) {
            Write-Host "`n📊 تحليل إضافي:" -ForegroundColor White
            foreach ($key in $ScanResult.Statistics.Keys) {
                Write-Host "   $key : $($ScanResult.Statistics[$key])" -ForegroundColor Gray
            }
        }
        
        Write-Host "`n🔍 الملفات المكتشفة:" -ForegroundColor White
        Write-Host ("-" * 70) -ForegroundColor DarkGray
        
        $displayFiles = $ScanResult.Files | Sort-Object Size -Descending | Select-Object -First 15
        
        if ($displayFiles.Count -eq 0) {
            Write-Host "   لم يتم العثور على ملفات" -ForegroundColor Yellow
        } else {
            Write-Host "   # | الحجم        | العمر     | النوع     | المسار" -ForegroundColor Gray
            Write-Host "   " + ("-" * 68) -ForegroundColor DarkGray
            
            for ($i = 0; $i -lt $displayFiles.Count; $i++) {
                $file = $displayFiles[$i]
                $line = "   {0,2} | {1,10} | {2,4} يوم | {3,8} | {4}" -f `
                    ($i + 1),
                    $file.SizeFormatted,
                    $file.AgeDays,
                    $file.Category,
                    $file.Name
                
                if ($i % 2 -eq 0) {
                    Write-Host $line -ForegroundColor White
                } else {
                    Write-Host $line -ForegroundColor Gray
                }
            }
        }
        
        Write-Host "`n" + ("=" * 70) -ForegroundColor DarkCyan
        
        Write-Host "`n🔧 الخيارات:" -ForegroundColor Cyan
        Write-Host " [1] عرض تفاصيل ملف" -ForegroundColor White
        Write-Host " [2] عرض جميع الملفات" -ForegroundColor White
        Write-Host " [3] تحليل المساحة برسوم بيانية" -ForegroundColor Green
        Write-Host " [4] تصدير النتائج" -ForegroundColor White
        Write-Host " [5] حذف انتقائي" -ForegroundColor Yellow
        Write-Host " [6] حفظ التقرير" -ForegroundColor White
        Write-Host " [B] الرجوع" -ForegroundColor Gray
        
        $choice = Read-Host "`nاختر خياراً"
        
        switch ($choice) {
            '1' {
                $fileIndex = Read-Host "أدخل رقم الملف (1-$($displayFiles.Count))"
                if ($fileIndex -match '^\d+$' -and [int]$fileIndex -ge 1 -and [int]$fileIndex -le $displayFiles.Count) {
                    Show-FileDetails -File $displayFiles[[int]$fileIndex - 1]
                }
            }
            '2' {
                Show-AllFiles -ScanResult $ScanResult
            }
            '3' {
                Show-SpaceVisualization -ScanResult $ScanResult
            }
            '4' {
                Export-ScanResults -ScanResult $ScanResult
            }
            '5' {
                Start-SelectiveCleanup -ScanResult $ScanResult
            }
            '6' {
                Save-ScanResult -ScanResult $ScanResult -Force
                Write-Host "✅ تم حفظ التقرير" -ForegroundColor Green
                Pause
            }
            'B' {
                return
            }
            default {
                Write-Host "خيار غير صالح!" -ForegroundColor Red
                Pause
            }
        }
    } while ($choice -ne 'B')
}

function Show-FileDetails {
    <#
    .SYNOPSIS
        عرض تفاصيل ملف معين
    #>
    
    param([ScannedFile]$File)
    
    Clear-Host
    Write-Host "`n📄 تفاصيل الملف" -ForegroundColor Cyan
    Write-Host "=" * 60 -ForegroundColor DarkCyan
    
    Write-Host "`n🔍 المعلومات الأساسية:" -ForegroundColor White
    Write-Host "   الاسم: $($File.Name)" -ForegroundColor Gray
    Write-Host "   المسار الكامل: $($File.Path)" -ForegroundColor Gray
    Write-Host "   النوع: $($File.Category)" -ForegroundColor Gray
    
    Write-Host "`n📊 المعلومات الفنية:" -ForegroundColor White
    Write-Host "   الحجم: $($File.SizeFormatted) ($($File.Size) بايت)" -ForegroundColor Gray
    Write-Host "   الامتداد: $($File.Extension)" -ForegroundColor Gray
    Write-Host "   مجلد: $(if($File.IsDirectory){'نعم'}else{'لا'})" -ForegroundColor Gray
    if ($File.IsDirectory) {
        Write-Host "   عدد الملفات: $($File.FileCount)" -ForegroundColor Gray
    }
    
    Write-Host "`n📅 معلومات الوقت:" -ForegroundColor White
    Write-Host "   آخر تعديل: $($File.LastModified.ToString('yyyy-MM-dd HH:mm:ss'))" -ForegroundColor Gray
    Write-Host "   آخر وصول: $($File.LastAccess)" -ForegroundColor Gray
    Write-Host "   العمر: $($File.AgeDays) يوم" -ForegroundColor Gray
    
    Write-Host "`n👤 معلومات الملكية:" -ForegroundColor White
    Write-Host "   المالك: $($File.Owner)" -ForegroundColor Gray
    Write-Host "   الحالة: $($File.Status)" -ForegroundColor Gray
    
    if ($File.DuplicateHash) {
        Write-Host "`n⚠️  ملف مكرر:" -ForegroundColor Yellow
        Write-Host "   معرف المجموعة: $($File.DuplicateHash)" -ForegroundColor Gray
    }
    
    Write-Host "`n🔧 الخيارات:" -ForegroundColor Cyan
    Write-Host " [O] فتح الملف/المجلد" -ForegroundColor White
    Write-Host " [D] حذف الملف" -ForegroundColor Red
    Write-Host " [C] نسخ المسار" -ForegroundColor White
    Write-Host " [B] الرجوع" -ForegroundColor Gray
    
    $choice = Read-Host "`nاختر خياراً"
    
    switch ($choice.ToUpper()) {
        'O' {
            try {
                if ($File.IsDirectory) {
                    Start-Process "explorer.exe" -ArgumentList $File.Path
                } else {
                    Start-Process $File.Path
                }
                Write-Host "تم فتح: $($File.Path)" -ForegroundColor Green
            } catch {
                Write-Host "تعذر فتح الملف: $_" -ForegroundColor Red
            }
            Pause
        }
        'D' {
            $confirm = Read-Host "هل تريد حذف هذا الملف؟ [اكتب 'نعم' للتأكيد]"
            if ($confirm -eq 'نعم') {
                try {
                    Remove-Item -Path $File.Path -Force -ErrorAction Stop
                    Write-Host "✅ تم حذف الملف" -ForegroundColor Green
                    Write-Log -Message "تم حذف الملف: $($File.Path)" -Level "INFO" -Source "FileScanner"
                } catch {
                    Write-Host "❌ فشل الحذف: $_" -ForegroundColor Red
                    Write-Log -Message "فشل حذف الملف: $($File.Path) - $_" -Level "ERROR" -Source "FileScanner"
                }
            }
            Pause
        }
        'C' {
            Set-Clipboard -Value $File.Path
            Write-Host "✅ تم نسخ المسار إلى الحافظة" -ForegroundColor Green
            Pause
        }
    }
}

function Show-AllFiles {
    <#
    .SYNOPSIS
        عرض جميع الملفات مع خيارات التصفية
    #>
    
    param([ScanResult]$ScanResult)
    
    $currentPage = 1
    $pageSize = 20
    $totalPages = [math]::Ceiling($ScanResult.Files.Count / $pageSize)
    
    do {
        Clear-Host
        Write-Host "`n📋 جميع الملفات - الصفحة $currentPage من $totalPages" -ForegroundColor Cyan
        Write-Host "=" * 80 -ForegroundColor DarkCyan
        
        $startIndex = ($currentPage - 1) * $pageSize
        $endIndex = [math]::Min($startIndex + $pageSize - 1, $ScanResult.Files.Count - 1)
        
        Write-Host "   # | الحجم        | العمر     | النوع     | المسار" -ForegroundColor Gray
        Write-Host "   " + ("-" * 78) -ForegroundColor DarkGray
        
        for ($i = $startIndex; $i -le $endIndex; $i++) {
            $file = $ScanResult.Files[$i]
            $line = "   {0,3} | {1,10} | {2,4} يوم | {3,8} | {4}" -f `
                ($i + 1),
                $file.SizeFormatted,
                $file.AgeDays,
                $file.Category,
                $file.Name
            
            Write-Host $line -ForegroundColor $(if ($i % 2 -eq 0) { "White" } else { "Gray" })
        }
        
        Write-Host "`n" + ("=" * 80) -ForegroundColor DarkCyan
        
        Write-Host "`n🔧 الخيارات:" -ForegroundColor Cyan
        Write-Host " [N] الصفحة التالية" -ForegroundColor White
        Write-Host " [P] الصفحة السابقة" -ForegroundColor White
        Write-Host " [G] الانتقال لصفحة" -ForegroundColor White
        Write-Host " [F] تصفية النتائج" -ForegroundColor Green
        Write-Host " [S] ترتيب حسب" -ForegroundColor White
        Write-Host " [رقم] عرض تفاصيل الملف" -ForegroundColor Yellow
        Write-Host " [B] الرجوع" -ForegroundColor Gray
        
        $choice = Read-Host "`nاختر خياراً"
        
        switch ($choice.ToUpper()) {
            'N' {
                if ($currentPage -lt $totalPages) {
                    $currentPage++
                }
            }
            'P' {
                if ($currentPage -gt 1) {
                    $currentPage--
                }
            }
            'G' {
                $pageNum = Read-Host "أدخل رقم الصفحة (1-$totalPages)"
                if ($pageNum -match '^\d+$' -and [int]$pageNum -ge 1 -and [int]$pageNum -le $totalPages) {
                    $currentPage = [int]$pageNum
                }
            }
            'F' {
                $filteredFiles = Filter-Files -Files $ScanResult.Files
                if ($filteredFiles) {
                    Show-FilteredFiles -Files $filteredFiles -ScanResult $ScanResult
                }
            }
            'S' {
                $sortedFiles = Sort-Files -Files $ScanResult.Files
                if ($sortedFiles) {
                    $ScanResult.Files = $sortedFiles
                    $currentPage = 1
                }
            }
            'B' {
                return
            }
            default {
                if ($choice -match '^\d+$') {
                    $fileIndex = [int]$choice - 1
                    if ($fileIndex -ge $startIndex -and $fileIndex -le $endIndex) {
                        Show-FileDetails -File $ScanResult.Files[$fileIndex]
                    }
                }
            }
        }
    } while ($true)
}

# ============================================================================
# 📈 وظائف التصور البصري والتحليل
# ============================================================================

function Show-SpaceAnalysis {
    <#
    .SYNOPSIS
        تحليل استخدام المساحة برسوم بيانية
    #>
    
    Write-Host "`n📈 تحليل استخدام المساحة" -ForegroundColor Cyan
    
    # خيارات التحليل
    Write-Host "`n📋 أنواع التحليل:" -ForegroundColor White
    Write-Host " [1] تحليل المسارات الشائعة" -ForegroundColor Gray
    Write-Host " [2] تحليل استخدام القرص" -ForegroundColor Gray
    Write-Host " [3] تحليل المجلدات الأكبر" -ForegroundColor Gray
    Write-Host " [4] تحليل الأنواع الأكثر استخداماً" -ForegroundColor Gray
    
    $choice = Read-Host "اختر نوع التحليل"
    
    switch ($choice) {
        '1' {
            Analyze-CommonPaths
        }
        '2' {
            Analyze-DiskUsage
        }
        '3' {
            Analyze-LargestFolders
        }
        '4' {
            Analyze-FileTypes
        }
        default {
            Write-Host "خيار غير صالح!" -ForegroundColor Red
        }
    }
}

function Analyze-CommonPaths {
    <#
    .SYNOPSIS
        تحليل المسارات الشائعة
    #>
    
    Write-Host "`n📊 تحليل المسارات الشائعة..." -ForegroundColor White
    
    $commonPaths = @(
        @{Path = "$env:USERPROFILE\Downloads"; Name = "التنزيلات" },
        @{Path = "$env:USERPROFILE\Desktop"; Name = "سطح المكتب" },
        @{Path = "$env:USERPROFILE\Documents"; Name = "المستندات" },
        @{Path = "$env:USERPROFILE\Pictures"; Name = "الصور" },
        @{Path = "$env:USERPROFILE\Videos"; Name = "الفيديو" },
        @{Path = "$env:USERPROFILE\Music"; Name = "الموسيقى" },
        @{Path = $env:TEMP; Name = "ملفات مؤقتة" },
        @{Path = "$env:LOCALAPPDATA\Temp"; Name = "مؤقت محلي" }
    )
    
    $results = @()
    $totalSize = 0
    
    foreach ($item in $commonPaths) {
        $path = $item.Path
        
        if (Test-Path $path) {
            try {
                $size = (Get-ChildItem -Path $path -Recurse -ErrorAction SilentlyContinue | 
                        Measure-Object -Property Length -Sum).Sum
                
                $results += [PSCustomObject]@{
                    Name = $item.Name
                    Path = $path
                    Size = $size
                    SizeFormatted = Format-Size $size
                    FileCount = (Get-ChildItem -Path $path -Recurse -File -ErrorAction SilentlyContinue).Count
                }
                
                $totalSize += $size
                
            } catch {
                Write-Host "   ⚠️  تعذر تحليل: $path" -ForegroundColor Yellow
            }
        }
    }
    
    # عرض النتائج
    Clear-Host
    Write-Host "`n📊 تحليل المسارات الشائعة" -ForegroundColor Cyan
    Write-Host "=" * 80 -ForegroundColor DarkCyan
    
    Write-Host "`n📁 المسار                     | الملفات   | الحجم         | النسبة" -ForegroundColor Gray
    Write-Host ("-" * 80) -ForegroundColor DarkGray
    
    foreach ($result in ($results | Sort-Object Size -Descending)) {
        $percentage = if ($totalSize -gt 0) { [math]::Round(($result.Size / $totalSize) * 100, 1) } else { 0 }
        
        $barLength = [math]::Round($percentage / 2)
        $bar = "█" * $barLength
        
        $line = "   {0,-25} | {1,8} | {2,12} | {3,5}% {4}" -f `
            $result.Name,
            $result.FileCount,
            $result.SizeFormatted,
            $percentage,
            $bar
        
        Write-Host $line -ForegroundColor White
    }
    
    Write-Host "`n" + ("=" * 80) -ForegroundColor DarkCyan
    Write-Host "   إجمالي المساحة: $(Format-Size $totalSize)" -ForegroundColor Green
    
    Write-Host "`n💡 التوصيات:" -ForegroundColor White
    $largest = $results | Sort-Object Size -Descending | Select-Object -First 1
    Write-Host "   أكبر مسار: $($largest.Name) ($($largest.SizeFormatted))" -ForegroundColor Yellow
    
    if ($largest.Name -eq "ملفات مؤقتة") {
        Write-Host "   ⚠️  يمكن تنظيف الملفات المؤقتة بأمان" -ForegroundColor Green
    }
    
    Pause
}

function Show-SpaceVisualization {
    <#
    .SYNOPSIS
        عرض تصور بياني لاستخدام المساحة
    #>
    
    param([ScanResult]$ScanResult)
    
    Clear-Host
    Write-Host "`n📊 تصور استخدام المساحة" -ForegroundColor Cyan
    Write-Host "=" * 60 -ForegroundColor DarkCyan
    
    if ($ScanResult.Files.Count -eq 0) {
        Write-Host "لا توجد بيانات للعرض!" -ForegroundColor Yellow
        Pause
        return
    }
    
    # تحليل حسب النوع
    $categories = @{}
    foreach ($file in $ScanResult.Files) {
        if (-not $categories.ContainsKey($file.Category)) {
            $categories[$file.Category] = 0
        }
        $categories[$file.Category] += $file.Size
    }
    
    # تحليل حسب العمر
    $ageGroups = @{
        "جديد (< 7 أيام)" = 0
        "أسبوع (7-30 يوم)" = 0
        "شهر (1-6 أشهر)" = 0
        "قديم (> 6 أشهر)" = 0
    }
    
    foreach ($file in $ScanResult.Files) {
        if ($file.AgeDays -lt 7) { $ageGroups["جديد (< 7 أيام)"] += $file.Size }
        elseif ($file.AgeDays -lt 30) { $ageGroups["أسبوع (7-30 يوم)"] += $file.Size }
        elseif ($file.AgeDays -lt 180) { $ageGroups["شهر (1-6 أشهر)"] += $file.Size }
        else { $ageGroups["قديم (> 6 أشهر)"] += $file.Size }
    }
    
    Write-Host "`n📈 التوزيع حسب النوع:" -ForegroundColor White
    
    $totalSize = $ScanResult.TotalSize
    
    foreach ($category in ($categories.GetEnumerator() | Sort-Object Value -Descending)) {
        $percentage = [math]::Round(($category.Value / $totalSize) * 100, 1)
        $barLength = [math]::Round($percentage / 2)
        $bar = "█" * $barLength
        
        Write-Host ("   {0,-15} {1,6}% {2}" -f $category.Key, $percentage, $bar) -ForegroundColor Gray
    }
    
    Write-Host "`n📅 التوزيع حسب العمر:" -ForegroundColor White
    
    foreach ($ageGroup in ($ageGroups.GetEnumerator() | Sort-Object Value -Descending)) {
        $percentage = [math]::Round(($ageGroup.Value / $totalSize) * 100, 1)
        $barLength = [math]::Round($percentage / 2)
        $bar = "█" * $barLength
        
        $color = if ($ageGroup.Key -like "*قديم*") { "Yellow" } else { "Gray" }
        
        Write-Host ("   {0,-20} {1,6}% {2}" -f $ageGroup.Key, $percentage, $bar) -ForegroundColor $color
    }
    
    Write-Host "`n" + ("=" * 60) -ForegroundColor DarkCyan
    
    # أكبر 5 ملفات
    Write-Host "`n🏆 أكبر 5 ملفات:" -ForegroundColor White
    
    $largestFiles = $ScanResult.Files | Sort-Object Size -Descending | Select-Object -First 5
    
    for ($i = 0; $i -lt $largestFiles.Count; $i++) {
        $file = $largestFiles[$i]
        $percentage = [math]::Round(($file.Size / $totalSize) * 100, 1)
        
        $medal = switch ($i) {
            0 { "🥇" }
            1 { "🥈" }
            2 { "🥉" }
            default { "   " }
        }
        
        Write-Host ("   {0} {1,-30} {2,10} ({3,4}%)" -f `
            $medal, $file.Name, $file.SizeFormatted, $percentage) -ForegroundColor Gray
    }
    
    Write-Host "`n💡 التوصيات:" -ForegroundColor White
    if ($ageGroups["قديم (> 6 أشهر)"] -gt ($totalSize * 0.3)) {
        Write-Host "   ⚠️  لديك ملفات قديمة تشغل مساحة كبيرة" -ForegroundColor Yellow
        Write-Host "   💡 يمكنك حذف الملفات الأقدم من 6 أشهر بأمان" -ForegroundColor Green
    }
    
    Pause
}

# ============================================================================
# 🗑️ وظائف التنظيف الانتقائي
# ============================================================================

function Start-SelectiveCleanup {
    <#
    .SYNOPSIS
        بدء التنظيف الانتقائي للملفات
    #>
    
    param([ScanResult]$ScanResult = $null)
    
    if (-not $ScanResult) {
        Write-Host "`n🗑️  التنظيف الانتقائي" -ForegroundColor Cyan
        Write-Host "تحتاج إلى مسح أولاً للحصول على نتائج للتنظيف" -ForegroundColor Yellow
        
        $choice = Read-Host "هل تريد إجراء مسح سريع أولاً؟ [Y/N]"
        if ($choice -eq 'Y') {
            $ScanResult = Start-QuickScan
        } else {
            return
        }
    }
    
    if ($ScanResult.Files.Count -eq 0) {
        Write-Host "لا توجد ملفات للتنظيف!" -ForegroundColor Yellow
        Pause
        return
    }
    
    $cleanupOptions = @{
        '1' = 'الملفات المؤقتة (.tmp, .temp, .log)'
        '2' = 'الملفات القديمة (> 180 يوم)'
        '3' = 'الملفات الكبيرة (> 100MB)'
        '4' = 'ملفات نظام Windows المؤقتة'
        '5' = 'ملفات كاش المتصفحات'
        '6' = 'تخصيص معايير التنظيف'
    }
    
    do {
        Clear-Host
        Write-Host "`n🗑️  التنظيف الانتقائي" -ForegroundColor Cyan
        Write-Host "=" * 60 -ForegroundColor DarkCyan
        
        Write-Host "`n📋 خيارات التنظيف:" -ForegroundColor White
        foreach ($key in $cleanupOptions.Keys | Sort-Object) {
            Write-Host " [$key] $($cleanupOptions[$key])" -ForegroundColor Gray
        }
        
        Write-Host "`n [P] معاينة الملفات قبل الحذف" -ForegroundColor Yellow
        Write-Host " [B] الرجوع" -ForegroundColor Gray
        
        $choice = Read-Host "`nاختر خيار التنظيف"
        
        switch ($choice) {
            '1' {
                $filesToClean = $ScanResult.Files | Where-Object { 
                    $_.Extension -in @('.tmp', '.temp', '.log', '.cache')
                }
                Start-FileDeletion -Files $filesToClean -Reason "ملفات مؤقتة"
            }
            '2' {
                $filesToClean = $ScanResult.Files | Where-Object { 
                    $_.AgeDays -gt 180 
                }
                Start-FileDeletion -Files $filesToClean -Reason "ملفات قديمة (أكثر من 180 يوم)"
            }
            '3' {
                $filesToClean = $ScanResult.Files | Where-Object { 
                    $_.Size -gt 100MB 
                }
                Start-FileDeletion -Files $filesToClean -Reason "ملفات كبيرة (أكثر من 100MB)"
            }
            '4' {
                $filesToClean = $ScanResult.Files | Where-Object { 
                    $_.Path -like "*Windows\Temp*" -or 
                    $_.Path -like "*\$env:TEMP\*" -or
                    $_.Path -like "*\Temp\*"
                }
                Start-FileDeletion -Files $filesToClean -Reason "ملفات Windows المؤقتة"
            }
            '5' {
                $filesToClean = $ScanResult.Files | Where-Object { 
                    $_.Path -like "*\Cache\*" -and (
                        $_.Path -like "*Chrome*" -or 
                        $_.Path -like "*Edge*" -or
                        $_.Path -like "*\INetCache\*"
                    )
                }
                Start-FileDeletion -Files $filesToClean -Reason "ملفات كاش المتصفحات"
            }
            '6' {
                Start-CustomCleanupCriteria -ScanResult $ScanResult
            }
            'P' {
                Preview-CleanupFiles -ScanResult $ScanResult
            }
            'B' {
                return
            }
        }
    } while ($choice -ne 'B')
}

function Start-FileDeletion {
    <#
    .SYNOPSIS
        بدء عملية حذف الملفات
    #>
    
    param(
        [array]$Files,
        [string]$Reason
    )
    
    if ($Files.Count -eq 0) {
        Write-Host "لا توجد ملفات تطابق المعايير!" -ForegroundColor Yellow
        Pause
        return
    }
    
    $totalSize = ($Files | Measure-Object -Property Size -Sum).Sum
    
    Clear-Host
    Write-Host "`n⚠️  تأكيد الحذف" -ForegroundColor Yellow
    Write-Host "=" * 60 -ForegroundColor DarkCyan
    
    Write-Host "`n📋 تفاصيل العملية:" -ForegroundColor White
    Write-Host "   السبب: $Reason" -ForegroundColor Gray
    Write-Host "   عدد الملفات: $($Files.Count)" -ForegroundColor Gray
    Write-Host "   المساحة الإجمالية: $(Format-Size $totalSize)" -ForegroundColor Gray
    
    Write-Host "`n📄 قائمة الملفات (أول 10):" -ForegroundColor White
    $sampleFiles = $Files | Select-Object -First 10
    foreach ($file in $sampleFiles) {
        Write-Host "   📄 $($file.Name) ($($file.SizeFormatted))" -ForegroundColor Gray
    }
    
    if ($Files.Count -gt 10) {
        Write-Host "   ... و $($Files.Count - 10) ملفات أخرى" -ForegroundColor DarkGray
    }
    
    Write-Host "`n" + ("=" * 60) -ForegroundColor DarkCyan
    
    Write-Host "`n⚠️  تحذير: لا يمكن استعادة الملفات المحذوفة!" -ForegroundColor Red
    $confirm = Read-Host "اكتب 'نعم' للتأكيد على الحذف"
    
    if ($confirm -eq 'نعم') {
        Write-Host "`n🗑️  جاري حذف الملفات..." -ForegroundColor Cyan
        
        $deletedCount = 0
        $deletedSize = 0
        $failedCount = 0
        
        foreach ($file in $Files) {
            try {
                if (Test-Path $file.Path) {
                    Remove-Item -Path $file.Path -Force -ErrorAction Stop
                    $deletedCount++
                    $deletedSize += $file.Size
                    
                    Write-Log -Message "تم حذف الملف: $($file.Path) ($($file.SizeFormatted))" -Level "INFO" -Source "FileScanner"
                    
                    Write-Host "   ✅ $($file.Name)" -ForegroundColor Green
                }
            } catch {
                $failedCount++
                Write-Host "   ❌ $($file.Name): $_" -ForegroundColor Red
                Write-Log -Message "فشل حذف الملف: $($file.Path) - $_" -Level "ERROR" -Source "FileScanner"
            }
        }
        
        Write-Host "`n📊 نتائج الحذف:" -ForegroundColor White
        Write-Host "   ✅ الملفات المحذوفة: $deletedCount" -ForegroundColor Green
        Write-Host "   ❌ الملفات التي فشل حذفها: $failedCount" -ForegroundColor $(if ($failedCount -gt 0) { "Red" } else { "Gray" })
        Write-Host "   📉 المساحة المحررة: $(Format-Size $deletedSize)" -ForegroundColor Green
        
        # إنشاء تقرير الحذف
        $cleanupReport = [ScanResult]::new("CleanupReport", $Reason)
        $cleanupReport.Statistics = @{
            DeletedFiles = $deletedCount
            FailedFiles = $failedCount
            SpaceFreed = Format-Size $deletedSize
            Reason = $Reason
        }
        
        Save-ScanResult -ScanResult $cleanupReport
        
    } else {
        Write-Host "تم إلغاء العملية" -ForegroundColor Gray
    }
    
    Pause
}

# ============================================================================
# 💾 وظائف حفظ واستعادة النتائج
# ============================================================================

function Save-ScanResult {
    <#
    .SYNOPSIS
        حفظ نتائج المسح
    #>
    
    param(
        [ScanResult]$ScanResult,
        [switch]$Force
    )
    
    $scansPath = "$env:APPDATA\SmartCleaner\FileScans"
    
    if (-not (Test-Path $scansPath)) {
        New-Item -Path $scansPath -ItemType Directory -Force | Out-Null
    }
    
    $scanFile = Join-Path $scansPath "$($ScanResult.ScanID).json"
    
    try {
        # تحويل النتائج إلى Hashtable للتخزين
        $scanData = @{
            ScanID = $ScanResult.ScanID
            Timestamp = $ScanResult.Timestamp
            ScanType = $ScanResult.ScanType
            ScanPath = $ScanResult.ScanPath
            TotalItems = $ScanResult.TotalItems
            TotalSize = $ScanResult.TotalSize
            ScanDuration = $ScanResult.ScanDuration.ToString()
            Statistics = $ScanResult.Statistics
            SpaceAnalysis = $ScanResult.SpaceAnalysis
            Files = @($ScanResult.Files | ForEach-Object {
                @{
                    Path = $_.Path
                    Name = $_.Name
                    Extension = $_.Extension
                    Size = $_.Size
                    SizeFormatted = $_.SizeFormatted
                    LastModified = $_.LastModified.ToString("o")
                    Category = $_.Category
                    AgeDays = $_.AgeDays
                    IsDirectory = $_.IsDirectory
                    FileCount = $_.FileCount
                }
            })
        }
        
        $scanData | ConvertTo-Json -Depth 10 | Out-File -FilePath $scanFile -Encoding UTF8
        
        Write-Log -Message "تم حفظ نتائج المسح: $scanFile" -Level "INFO" -Source "FileScanner"
        
        return $scanFile
        
    } catch {
        Write-Log -Message "خطأ في حفظ نتائج المسح: $_" -Level "ERROR" -Source "FileScanner"
        return $null
    }
}

function Show-ScanHistory {
    <#
    .SYNOPSIS
        عرض تاريخ عمليات المسح
    #>
    
    $scansPath = "$env:APPDATA\SmartCleaner\FileScans"
    
    if (-not (Test-Path $scansPath)) {
        Write-Host "لا توجد عمليات مسح سابقة!" -ForegroundColor Yellow
        Pause
        return
    }
    
    $scanFiles = Get-ChildItem -Path $scansPath -Filter "*.json" | 
                 Sort-Object LastWriteTime -Descending
    
    if ($scanFiles.Count -eq 0) {
        Write-Host "لا توجد عمليات مسح سابقة!" -ForegroundColor Yellow
        Pause
        return
    }
    
    Clear-Host
    Write-Host "`n📜 تاريخ عمليات المسح" -ForegroundColor Cyan
    WriteHost "=" * 80 -ForegroundColor DarkCyan
    
    $scanList = @()
    
    foreach ($file in $scanFiles) {
        try {
            $content = Get-Content -Path $file.FullName -Raw | ConvertFrom-Json
            $scanList += [PSCustomObject]@{
                File = $file.Name
                ScanType = $content.ScanType
                Date = $content.Timestamp
                Items = $content.TotalItems
                Size = Format-Size $content.TotalSize
                Path = $file.FullName
                Duration = $content.ScanDuration
            }
        } catch {
            # تجاهل الملفات التالفة
        }
    }
    
    # عرض القائمة
    for ($i = 0; $i -lt $scanList.Count; $i++) {
        $scan = $scanList[$i]
        Write-Host " [$($i + 1)] $($scan.ScanType)" -ForegroundColor White
        Write-Host "     التاريخ: $([datetime]::Parse($scan.Date).ToString('yyyy-MM-dd HH:mm'))" -ForegroundColor Gray
        Write-Host "     العناصر: $($scan.Items) - الحجم: $($scan.Size)" -ForegroundColor Gray
        Write-Host "     المسار: $($scan.ScanPath)" -ForegroundColor DarkGray
    }
    
    Write-Host "`n🔧 الخيارات:" -ForegroundColor Cyan
    Write-Host " [رقم] - عرض التقرير" -ForegroundColor White
    Write-Host " [D] - حذف مسح محدد" -ForegroundColor Yellow
    Write-Host " [C] - حذف جميع المسوحات القديمة" -ForegroundColor Red
    Write-Host " [B] - الرجوع" -ForegroundColor Gray
    
    $choice = Read-Host "`nاختر خياراً"
    
    if ($choice -eq 'B') { return }
    
    if ($choice -eq 'D') {
        $scanNum = Read-Host "أدخل رقم المسح للحذف"
        if ($scanNum -match '^\d+$' -and [int]$scanNum -ge 1 -and [int]$scanNum -le $scanList.Count) {
            $selectedScan = $scanList[[int]$scanNum - 1]
            
            $confirm = Read-Host "هل تريد حذف مسح $($selectedScan.ScanType)؟ [Y/N]"
            if ($confirm -eq 'Y') {
                Remove-Item -Path $selectedScan.Path -Force
                Write-Host "✅ تم حذف المسح" -ForegroundColor Green
            }
        }
        Pause
        return
    }
    
    if ($choice -eq 'C') {
        $confirm = Read-Host "حذف جميع المسوحات الأقدم من 30 يوم؟ [Y/N]"
        if ($confirm -eq 'Y') {
            $cutoffDate = (Get-Date).AddDays(-30)
            $oldScans = $scanFiles | Where-Object { $_.LastWriteTime -lt $cutoffDate }
            
            $oldScans | Remove-Item -Force
            Write-Host "✅ تم حذف $($oldScans.Count) مسح" -ForegroundColor Green
        }
        Pause
        return
    }
    
    $index = [int]$choice - 1
    if ($index -ge 0 -and $index -lt $scanList.Count) {
        $selectedScan = $scanList[$index]
        
        try {
            $content = Get-Content -Path $selectedScan.Path -Raw | ConvertFrom-Json
            
            # تحويل إلى ScanResult للعرض
            $scanResult = [ScanResult]::new($content.ScanType, $content.ScanPath)
            $scanResult.ScanID = $content.ScanID
            $scanResult.Timestamp = [datetime]::Parse($content.Timestamp)
            $scanResult.TotalItems = $content.TotalItems
            $scanResult.TotalSize = $content.TotalSize
            $scanResult.ScanDuration = [timespan]::Parse($content.ScanDuration)
            $scanResult.Statistics = $content.Statistics
            $scanResult.SpaceAnalysis = $content.SpaceAnalysis
            
            # تحميل الملفات
            foreach ($fileData in $content.Files) {
                $scannedFile = [ScannedFile]::new($fileData.Path)
                $scannedFile.Name = $fileData.Name
                $scannedFile.Extension = $fileData.Extension
                $scannedFile.Size = $fileData.Size
                $scannedFile.SizeFormatted = $fileData.SizeFormatted
                $scannedFile.LastModified = [datetime]::Parse($fileData.LastModified)
                $scannedFile.Category = $fileData.Category
                $scannedFile.AgeDays = $fileData.AgeDays
                $scannedFile.IsDirectory = $fileData.IsDirectory
                $scannedFile.FileCount = $fileData.FileCount
                
                $scanResult.Files.Add($scannedFile)
            }
            
            Show-ScanResult -ScanResult $scanResult
            
        } catch {
            Write-Host "خطأ في تحميل المسح: $_" -ForegroundColor Red
            Pause
        }
    }
}

# ============================================================================
# ⚙️ وظائف الإدارة والإعدادات
# ============================================================================

function Show-FileScannerSettings {
    <#
    .SYNOPSIS
        إعدادات ماسح الملفات
    #>
    
    do {
        Clear-Host
        Write-Host "`n⚙️  إعدادات ماسح الملفات" -ForegroundColor Cyan
        Write-Host "=" * 50 -ForegroundColor DarkCyan
        
        $settings = Get-ConfigValue -Path "filescanner" -Default @{
            scan_depth = "Medium"
            max_files_per_scan = 10000
            exclude_system_files = $true
            exclude_program_files = $false
            auto_save_results = $true
            results_retention_days = 90
            show_preview = $true
            default_scan_type = "Quick"
        }
        
        Write-Host "`n📋 الإعدادات الحالية:" -ForegroundColor White
        Write-Host " [1] عمق المسح: $($settings.scan_depth)" -ForegroundColor Gray
        Write-Host " [2] الحد الأقصى للملفات: $($settings.max_files_per_scan)" -ForegroundColor Gray
        Write-Host " [3] استبعاد ملفات النظام: $($settings.exclude_system_files)" -ForegroundColor $(if ($settings.exclude_system_files) { "Green" } else { "Yellow" })
        Write-Host " [4] استبعاد ملفات البرامج: $($settings.exclude_program_files)" -ForegroundColor $(if ($settings.exclude_program_files) { "Green" } else { "Gray" })
        Write-Host " [5] الحفظ التلقائي: $($settings.auto_save_results)" -ForegroundColor $(if ($settings.auto_save_results) { "Green" } else { "Gray" })
        Write-Host " [6] مدة الحفظ: $($settings.results_retention_days) يوم" -ForegroundColor Gray
        Write-Host " [7] عرض المعاينة: $($settings.show_preview)" -ForegroundColor $(if ($settings.show_preview) { "Green" } else { "Gray" })
        Write-Host " [8] نوع المسح الافتراضي: $($settings.default_scan_type)" -ForegroundColor Gray
        
        Write-Host "`n🔧 الخيارات:" -ForegroundColor Cyan
        Write-Host " [رقم] - تعديل الإعداد" -ForegroundColor White
        Write-Host " [R] - استعادة الإعدادات الافتراضية" -ForegroundColor Yellow
        Write-Host " [S] - حفظ التغييرات" -ForegroundColor Green
        Write-Host " [B] - الرجوع" -ForegroundColor Gray
        
        $choice = Read-Host "`nاختر خياراً"
        
        switch ($choice) {
            '1' {
                Write-Host "`nمستويات عمق المسح:" -ForegroundColor White
                Write-Host " [1] سطحي (سريع)" -ForegroundColor Gray
                Write-Host " [2] متوسط (موصى به)" -ForegroundColor Green
                Write-Host " [3] عميق (شامل)" -ForegroundColor Cyan
                $level = Read-Host "اختر المستوى"
                
                switch ($level) {
                    '1' { $settings.scan_depth = "Shallow" }
                    '2' { $settings.scan_depth = "Medium" }
                    '3' { $settings.scan_depth = "Deep" }
                }
                Pause
            }
            '2' {
                $maxFiles = Read-Host "أدخل الحد الأقصى للملفات (100-100000)"
                if ($maxFiles -match '^\d+$' -and [int]$maxFiles -ge 100 -and [int]$maxFiles -le 100000) {
                    $settings.max_files_per_scan = [int]$maxFiles
                    Write-Host "تم تعيين الحد الأقصى إلى $maxFiles ملف" -ForegroundColor Green
                }
                Pause
            }
            '3' {
                $settings.exclude_system_files = -not $settings.exclude_system_files
                Write-Host "تم تغيير استبعاد ملفات النظام إلى: $($settings.exclude_system_files)" -ForegroundColor $(if ($settings.exclude_system_files) { "Green" } else { "Yellow" })
                Pause
            }
            '4' {
                $settings.exclude_program_files = -not $settings.exclude_program_files
                Write-Host "تم تغيير استبعاد ملفات البرامج إلى: $($settings.exclude_program_files)" -ForegroundColor $(if ($settings.exclude_program_files) { "Green" } else { "Gray" })
                Pause
            }
            '5' {
                $settings.auto_save_results = -not $settings.auto_save_results
                Write-Host "تم تغيير الحفظ التلقائي إلى: $($settings.auto_save_results)" -ForegroundColor $(if ($settings.auto_save_results) { "Green" } else { "Gray" })
                Pause
            }
            '6' {
                $days = Read-Host "أدخل عدد الأيام (7-365)"
                if ($days -match '^\d+$' -and [int]$days -ge 7 -and [int]$days -le 365) {
                    $settings.results_retention_days = [int]$days
                    Write-Host "تم تعيين مدة الحفظ إلى $days يوم" -ForegroundColor Green
                }
                Pause
            }
            '7' {
                $settings.show_preview = -not $settings.show_preview
                Write-Host "تم تغيير عرض المعاينة إلى: $($settings.show_preview)" -ForegroundColor $(if ($settings.show_preview) { "Green" } else { "Gray" })
                Pause
            }
            '8' {
                Write-Host "`nأنواع المسح:" -ForegroundColor White
                Write-Host " [1] سريع" -ForegroundColor Gray
                Write-Host " [2] شامل" -ForegroundColor Green
                Write-Host " [3] مخصص" -ForegroundColor Cyan
                $scanType = Read-Host "اختر النوع الافتراضي"
                
                switch ($scanType) {
                    '1' { $settings.default_scan_type = "Quick" }
                    '2' { $settings.default_scan_type = "Full" }
                    '3' { $settings.default_scan_type = "Custom" }
                }
                Pause
            }
            'R' {
                $confirm = Read-Host "استعادة الإعدادات الافتراضية؟ [Y/N]"
                if ($confirm -eq 'Y') {
                    $settings = @{
                        scan_depth = "Medium"
                        max_files_per_scan = 10000
                        exclude_system_files = $true
                        exclude_program_files = $false
                        auto_save_results = $true
                        results_retention_days = 90
                        show_preview = $true
                        default_scan_type = "Quick"
                    }
                    Write-Host "تم الاستعادة" -ForegroundColor Green
                }
                Pause
            }
            'S' {
                Set-ConfigValue -Path "filescanner" -Value $settings
                Write-Host "✅ تم حفظ الإعدادات" -ForegroundColor Green
                Pause
                return
            }
            'B' {
                return
            }
        }
    } while ($true)
}

# ============================================================================
# 🚀 تصدير الوظائف وتهيئة النظام
# ============================================================================

# تصدير الوظائف الرئيسية
# Export-ModuleMember removed
    'Invoke-FileScanner'
    'Start-QuickScan'
    'Start-FullSystemScan'
    'Start-CustomPathScan'
    'Find-DuplicateFiles'
    'Find-LargeFiles'
    'Show-ScanResult'
    'Show-FileDetails'
    'Show-AllFiles'
    'Show-SpaceAnalysis'
    'Show-SpaceVisualization'
    'Start-SelectiveCleanup'
    'Start-FileDeletion'
    'Save-ScanResult'
    'Show-ScanHistory'
    'Show-FileScannerSettings'
# )

# تصدير دوال المساعدة
# Export-ModuleMember removed
# 'Format-Size'

# ============================================================================
# 📊 اختبار النظام عند التحميل
# ============================================================================

function Initialize-FileScanner {
    <#
    .SYNOPSIS
        تهيئة ماسح الملفات
    #>
    
    Write-Host "🔍 تم تحميل ماسح الملفات المؤقتة (File Scanner)" -ForegroundColor Green
    Write-Host "   الإصدار: 1.0.0" -ForegroundColor Gray
    Write-Host "   المطور: محمد العمر" -ForegroundColor Gray
    Write-Host "   السنة: 2025" -ForegroundColor Gray
    
    # إنشاء المجلدات المطلوبة
    $folders = @(
        "$env:APPDATA\SmartCleaner\FileScans",
        "$env:USERPROFILE\Documents\SmartCleaner\FileScans"
    )
    
    foreach ($folder in $folders) {
        if (-not (Test-Path $folder)) {
            New-Item -Path $folder -ItemType Directory -Force | Out-Null
            Write-Log -Message "تم إنشاء مجلد: $folder" -Level "INFO" -Source "FileScanner"
        }
    }
    
    Write-Log -Message "تم تهيئة ماسح الملفات بنجاح" -Level "INFO" -Source "FileScanner"
}

# تنفيذ التهيئة
Initialize-FileScanner

# ============================================================================
# 🧪 دالة اختبار النظام
# ============================================================================

function Test-FileScannerSystem {
    <#
    .SYNOPSIS
        اختبار نظام ماسح الملفات
    #>
    
    Write-Host "`n🧪 اختبار نظام ماسح الملفات" -ForegroundColor Cyan
    Write-Host "=" * 50 -ForegroundColor DarkCyan
    
    $tests = @(
        @{ Name = "الفئات (Classes)"; Test = { [ScannedFile]::new("test.txt") } }
        @{ Name = "الواجهة الرئيسية"; Test = { Get-Command Invoke-FileScanner -ErrorAction Stop } }
        @{ Name = "دوال المسح"; Test = { Get-Command Start-QuickScan -ErrorAction Stop } }
        @{ Name = "نظام التقارير"; Test = { Get-Command Show-ScanResult -ErrorAction Stop } }
        @{ Name = "التنظيف الانتقائي"; Test = { Get-Command Start-SelectiveCleanup -ErrorAction Stop } }
    )
    
    $passed = 0
    $failed = 0
    
    foreach ($test in $tests) {
        try {
            & $test.Test
            Write-Host "✅ $($test.Name)" -ForegroundColor Green
            $passed++
        } catch {
            Write-Host "❌ $($test.Name): $_" -ForegroundColor Red
            $failed++
        }
    }
    
    Write-Host "`n📊 النتائج:" -ForegroundColor White
    Write-Host "   ✅ تم اجتياز: $passed" -ForegroundColor Green
    Write-Host "   ❌ فشل: $failed" -ForegroundColor Red
    
    return $failed -eq 0
}

# إذا كان في وضع التصحيح، قم باختبار النظام
if ($env:SMARTCLEANER_DEBUG -eq "1") {
    Test-FileScannerSystem
}

Write-Host "`n🎯 جاهز للاستخدام! استخدم Invoke-FileScanner للبدء" -ForegroundColor Cyan


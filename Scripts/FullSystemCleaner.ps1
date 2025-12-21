# ====================================================
# 02-SystemCleaner.ps1
# تنظيف ملفات النظام المؤقتة
# ====================================================

# إعدادات تنظيف النظام
$global:SystemCleaningConfig = @{
    TempFolders = @{
        Enabled = $true
        MaxAgeDays = 7
        ExcludePatterns = @("*.log", "*.tmp", "*.temp")
        IncludePatterns = @()
    }
    Prefetch = @{
        Enabled = $true
        KeepCount = 10
        MaxAgeDays = 30
    }
    RecentDocuments = @{
        Enabled = $true
        ClearJumpLists = $true
        ClearThumbnailCache = $true
    }
    RecycleBin = @{
        Enabled = $false  # معطل افتراضيًا (يتطلب موافقة خاصة)
        SkipConfirmation = $false
    }
    WindowsUpdateCache = @{
        Enabled = $true
        MinFreeSpaceGB = 5  # لا ينظف إذا كانت المساحة أقل من 5GB
    }
}

# الدالة الرئيسية لتنظيف النظام
function Clear-SystemArtifacts {
    <#
    .SYNOPSIS
        ينظف ملفات النظام المؤقتة والزائدة
    .PARAMETER CleaningMode
        وضع التنظيف (Quick, Standard, Deep, Custom)
    .PARAMETER Components
        مكونات النظام المراد تنظيفها
    .PARAMETER SkipConfirmation
        إذا كان true، يتخطى طلب التأكيد
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard',
        
        [Parameter(Mandatory=$false)]
        [ValidateSet('TempFolders', 'Prefetch', 'RecentDocs', 'RecycleBin', 'WinUpdate', 'All')]
        [string[]]$Components = @('All'),
        
        [Parameter(Mandatory=$false)]
        [bool]$SkipConfirmation = $false
    )
    
    Write-Info -Message "بدء تنظيف ملفات النظام - الوضع: $CleaningMode" -Source "SystemCleaner"
    
    # تسجيل بدء العملية
    $operationId = Register-Operation -Operation "تنظيف نظام" -Type "SystemCleaning" -Success $false
    
    try {
        # إنشاء لقطة النظام قبل التنظيف
        $beforeSnapshot = Create-SystemSnapshot -SnapshotType 'Standard'
        
        # بدء قياس الأداء
        $performanceMeasurement = Measure-CleaningPerformance -CleaningOperation "تنظيف_نظام" -BeforeState $beforeSnapshot
        
        # تحديد المكونات المراد تنظيفها
        if ($Components -contains 'All') {
            $componentsToClean = @('TempFolders', 'Prefetch', 'RecentDocs', 'WinUpdate')
            
            # RecycleBin يتطلب موافقة خاصة
            if ($global:SystemCleaningConfig.RecycleBin.Enabled) {
                $componentsToClean += 'RecycleBin'
            }
        }
        else {
            $componentsToClean = $Components
        }
        
        # التحقق من صلاحيات المسؤول للمكونات التي تتطلبها
        $requiresAdmin = @('Prefetch', 'WinUpdate')
        $needsAdmin = $componentsToClean | Where-Object { $_ -in $requiresAdmin }
        
        if ($needsAdmin.Count -gt 0 -and -not (Test-AdminRights)) {
            Write-Warning -Message "بعض المكونات تتطلب صلاحيات مسؤول: $($needsAdmin -join ', ')" -Source "SystemCleaner"
            
            $continue = Get-UserConfirmation -Question "هل تريد المتابعة بدون هذه المكونات؟" -Options @('نعم', 'لا')
            if ($continue -eq 'نعم') {
                $componentsToClean = $componentsToClean | Where-Object { $_ -notin $requiresAdmin }
            }
            else {
                Write-Info -Message "تم إلغاء تنظيف النظام بسبب نقص الصلاحيات" -Source "SystemCleaner"
                return @{ Success = $false; Reason = "نقص صلاحيات المسؤول" }
            }
        }
        
        # عرض التحذير والتفاصيل
        if (-not $SkipConfirmation) {
            Show-SystemCleaningWarning -Components $componentsToClean -Mode $CleaningMode
            
            # طلب التأكيد
            if (-not (Confirm-Operation -Message "هل تريد متابعة تنظيف ملفات النظام؟" -OperationName "تنظيف نظام")) {
                Write-Info -Message "تم إلغاء تنظيف النظام بواسطة المستخدم" -Source "SystemCleaner"
                return @{ Success = $false; UserCancelled = $true }
            }
        }
        
        $cleaningResults = @{
            Timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
            Components = @()
            TotalSpaceFreedMB = 0
            TotalFilesDeleted = 0
            TotalErrors = 0
            Success = $false
        }
        
        # تنفيذ تنظيف كل مكون
        foreach ($component in $componentsToClean) {
            Write-Host "`n🧹 جاري تنظيف $component..." -ForegroundColor Cyan
            
            $componentResult = $null
            
            switch ($component) {
                'TempFolders' {
                    $componentResult = Clear-TempFolders -CleaningMode $CleaningMode
                }
                'Prefetch' {
                    $componentResult = Clear-PrefetchFiles -CleaningMode $CleaningMode
                }
                'RecentDocs' {
                    $componentResult = Clear-RecentDocuments -CleaningMode $CleaningMode
                }
                'RecycleBin' {
                    $componentResult = Clear-RecycleBin -CleaningMode $CleaningMode
                }
                'WinUpdate' {
                    $componentResult = Clear-WindowsUpdateCache -CleaningMode $CleaningMode
                }
            }
            
            if ($componentResult -and $componentResult.Success) {
                $cleaningResults.TotalSpaceFreedMB += $componentResult.SpaceFreedMB
                $cleaningResults.TotalFilesDeleted += $componentResult.FilesDeleted
                $cleaningResults.Success = $true
                
                Write-Success -Message "تم تنظيف $component بنجاح: $($componentResult.SpaceFreedMB) MB" -Source "SystemCleaner"
            }
            elseif ($componentResult) {
                $cleaningResults.TotalErrors++
                Write-Warning -Message "فشل تنظيف ${component}: $($componentResult.Error)" -Source "SystemCleaner"
            }
            
            $cleaningResults.Components += @{
                Name = $component
                Result = $componentResult
            }
            
            Start-Sleep -Seconds 1  # فاصل بين المكونات
        }
        
        # إكمال قياس الأداء
        $afterSnapshot = Create-SystemSnapshot -SnapshotType 'Standard'
        $performanceResults = Complete-PerformanceMeasurement `
            -Measurement $performanceMeasurement `
            -ItemsProcessed $cleaningResults.TotalFilesDeleted `
            -ItemsDeleted $cleaningResults.TotalFilesDeleted
        
        # مقارنة حالات النظام
        $comparison = Compare-SystemState -Snapshot1 $beforeSnapshot -Snapshot2 $afterSnapshot
        $cleaningResults.SystemComparison = $comparison
        
        # مراقبة تأثير النظام
        $impactAnalysis = Monitor-SystemImpact -BeforeState $beforeSnapshot -AfterState $afterSnapshot
        $cleaningResults.ImpactAnalysis = $impactAnalysis
        
        # تحديث نتائج التنظيف
        $cleaningResults.Performance = $performanceResults
        
        # تسجيل نتائج العملية
        Update-Operation -OperationId $operationId -Success $cleaningResults.Success -Details @{
            Components = $componentsToClean
            SpaceFreedMB = $cleaningResults.TotalSpaceFreedMB
            FilesDeleted = $cleaningResults.TotalFilesDeleted
            Errors = $cleaningResults.TotalErrors
        }
        
        # تسجيل بيانات الأداء
        Register-PerformanceData -Data $performanceResults
        
        # عرض التقرير النهائي
        Show-SystemCleaningReport -Results $cleaningResults
        
        Write-Success -Message "اكتمل تنظيف النظام: $($cleaningResults.TotalSpaceFreedMB) MB محررة" -Source "SystemCleaner"
        
        return $cleaningResults
    }
    catch {
        Write-Error -Message "فشل تنظيف ملفات النظام: $_" -Source "SystemCleaner"
        
        Update-Operation -OperationId $operationId -Success $false -Details @{
            Error = $_.ToString()
            Components = $Components
        }
        
        return @{ Success = $false; Error = $_; OperationId = $operationId }
    }
}

function Clear-TempFolders {
    <#
    .SYNOPSIS
        ينظف مجلدات الملفات المؤقتة
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    Write-Info -Message "بدء تنظيف مجلدات Temp - الوضع: $CleaningMode" -Source "SystemCleaner"
    
    try {
        # اكتشاف جميع مجلدات Temp
        $tempFolders = @(
            $env:TEMP,
            $env:TMP,
            "$env:SystemRoot\Temp",
            "$env:SystemRoot\Tmp",
            "C:\Windows\Temp",
            "C:\Temp",
            "$env:USERPROFILE\AppData\Local\Temp"
        )
        
        # إضافة مجلدات Temp للمستخدمين الآخرين (إذا كان لدينا صلاحيات)
        if (Test-AdminRights) {
            $tempFolders += @(
                "C:\Users\*\AppData\Local\Temp",
                "C:\Users\*\AppData\Local\Temp\*"
            )
        }
        
        $validTempFolders = @()
        foreach ($folder in $tempFolders) {
            if (Test-Path $folder) {
                $validTempFolders += $folder
            }
        }
        
        if ($validTempFolders.Count -eq 0) {
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "لا توجد مجلدات Temp" }
        }
        
        Write-Host "  📂 العثور على $($validTempFolders.Count) مجلد Temp" -ForegroundColor Gray
        
        $totalSpaceFreed = 0
        $totalFilesDeleted = 0
        $totalErrors = 0
        $folderResults = @()
        
        foreach ($tempFolder in $validTempFolders) {
            $folderName = Split-Path $tempFolder -Leaf
            
            Write-Host "    معالجة: $folderName" -ForegroundColor DarkGray
            
            $folderResult = Clear-TempFolder -FolderPath $tempFolder -CleaningMode $CleaningMode
            
            if ($folderResult.Success) {
                $totalSpaceFreed += $folderResult.SpaceFreedMB
                $totalFilesDeleted += $folderResult.FilesDeleted
            }
            else {
                $totalErrors++
            }
            
            $folderResults += @{
                Folder = $tempFolder
                Result = $folderResult
            }
        }
        
        $success = ($totalFilesDeleted -gt 0) -or ($totalErrors -eq 0)
        
        return @{
            Success = $success
            Component = "TempFolders"
            FoldersProcessed = $validTempFolders.Count
            SpaceFreedMB = [math]::Round($totalSpaceFreed, 2)
            FilesDeleted = $totalFilesDeleted
            Errors = $totalErrors
            FolderResults = $folderResults
            Timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
        }
    }
    catch {
        Write-Error -Message "فشل تنظيف مجلدات Temp: $_" -Source "SystemCleaner"
        return @{ Success = $false; Error = $_ }
    }
}

function Clear-TempFolder {
    <#
    .SYNOPSIS
        ينظف مجلد Temp واحد
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        [string]$FolderPath,
        
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    try {
        if (-not (Test-Path $FolderPath)) {
            return @{ Success = $false; Error = "المجلد غير موجود" }
        }
        
        # الحصول على قائمة الملفات
        $files = Get-ChildItem -Path $FolderPath -File -Force -ErrorAction SilentlyContinue
        
        if ($files.Count -eq 0) {
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "المجلد فارغ" }
        }
        
        # تصفية الملفات بناءً على وضع التنظيف
        $filesToDelete = @()
        
        foreach ($file in $files) {
            $shouldDelete = $false
            
            # حساب عمر الملف
            $fileAge = (Get-Date) - $file.LastWriteTime
            $fileAgeDays = $fileAge.Days
            
            switch ($CleaningMode) {
                'Quick' {
                    # حذف الملفات القديمة جداً فقط (> 30 يوم)
                    if ($fileAgeDays -gt 30) {
                        $shouldDelete = $true
                    }
                }
                'Standard' {
                    # حذف الملفات القديمة (> 7 أيام)
                    if ($fileAgeDays -gt 7) {
                        $shouldDelete = $true
                    }
                }
                'Deep' {
                    # حذف جميع الملفات
                    $shouldDelete = $true
                }
            }
            
            # استثناء بعض أنواع الملفات المهمة
            if ($shouldDelete) {
                $excludePatterns = $global:SystemCleaningConfig.TempFolders.ExcludePatterns
                $shouldExclude = $false
                
                foreach ($pattern in $excludePatterns) {
                    if ($file.Name -like $pattern) {
                        $shouldExclude = $true
                        break
                    }
                }
                
                if (-not $shouldExclude) {
                    $filesToDelete += $file
                }
            }
        }
        
        if ($filesToDelete.Count -eq 0) {
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "لا توجد ملفات تطابق معايير الحذف" }
        }
        
        # حذف الملفات
        $deletionResults = Remove-SystemFilesSafely -Files $filesToDelete -MaxRetries 2
        
        return @{
            Success = ($deletionResults.FilesDeleted -gt 0) -or ($deletionResults.FilesFailed -eq 0)
            FolderPath = $FolderPath
            SpaceFreedMB = $deletionResults.SpaceFreedMB
            FilesDeleted = $deletionResults.FilesDeleted
            FilesFailed = $deletionResults.FilesFailed
            TotalFiles = $files.Count
            FilesToDeleteCount = $filesToDelete.Count
            DeletionDetails = $deletionResults
        }
    }
    catch {
        Write-Debug -Message "فشل تنظيف مجلد Temp ${FolderPath}: $_" -Source "SystemCleaner"
        return @{ Success = $false; Error = $_; FolderPath = $FolderPath }
    }
}

function Clear-PrefetchFiles {
    <#
    .SYNOPSIS
        ينظف ملفات Prefetch
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    Write-Info -Message "بدء تنظيف ملفات Prefetch" -Source "SystemCleaner"
    
    try {
        # التحقق من صلاحيات المسؤول
        if (-not (Test-AdminRights)) {
            return @{ Success = $false; Error = "تتطلب صلاحيات مسؤول"; RequiresAdmin = $true }
        }
        
        $prefetchPath = "$env:SystemRoot\Prefetch"
        
        if (-not (Test-Path $prefetchPath)) {
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "مجلد Prefetch غير موجود" }
        }
        
        # الحصول على جميع ملفات Prefetch
        $prefetchFiles = Get-ChildItem -Path "$prefetchPath\*.pf" -Force -ErrorAction SilentlyContinue
        
        if ($prefetchFiles.Count -eq 0) {
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "لا توجد ملفات Prefetch" }
        }
        
        Write-Host "  📂 العثور على $($prefetchFiles.Count) ملف Prefetch" -ForegroundColor Gray
        
        # تصفية الملفات بناءً على وضع التنظيف
        $filesToDelete = @()
        
        foreach ($file in $prefetchFiles) {
            $shouldDelete = $false
            
            # حساب عمر الملف
            $fileAge = (Get-Date) - $file.LastWriteTime
            $fileAgeDays = $fileAge.Days
            
            switch ($CleaningMode) {
                'Quick' {
                    # حذف الملفات القديمة جداً فقط (> 90 يوم)
                    if ($fileAgeDays -gt 90) {
                        $shouldDelete = $true
                    }
                }
                'Standard' {
                    # حذف الملفات القديمة (> 30 يوم) مع الاحتفاظ بـ 10 ملفات حديثة
                    if ($fileAgeDays -gt 30) {
                        $shouldDelete = $true
                    }
                }
                'Deep' {
                    # حذف جميع الملفات مع الاحتفاظ بـ 5 ملفات حديثة فقط
                    $shouldDelete = $true
                }
            }
            
            if ($shouldDelete) {
                $filesToDelete += $file
            }
        }
        
        # الاحتفاظ بعدد معين من الملفات الحديثة
        $keepCount = $global:SystemCleaningConfig.Prefetch.KeepCount
        if ($CleaningMode -eq 'Deep') {
            $keepCount = 5
        }
        
        # ترتيب الملفات من الأحدث إلى الأقدم
        $recentFiles = $prefetchFiles | Sort-Object LastWriteTime -Descending | Select-Object -First $keepCount
        
        # استبعاد الملفات الحديثة من الحذف
        $filesToDelete = $filesToDelete | Where-Object { $_.FullName -notin $recentFiles.FullName }
        
        if ($filesToDelete.Count -eq 0) {
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "لا توجد ملفات Prefetch للحذف" }
        }
        
        # حذف الملفات
        $deletionResults = Remove-SystemFilesSafely -Files $filesToDelete -MaxRetries 3
        
        return @{
            Success = ($deletionResults.FilesDeleted -gt 0) -or ($deletionResults.FilesFailed -eq 0)
            Component = "Prefetch"
            Path = $prefetchPath
            SpaceFreedMB = $deletionResults.SpaceFreedMB
            FilesDeleted = $deletionResults.FilesDeleted
            FilesFailed = $deletionResults.FilesFailed
            TotalFiles = $prefetchFiles.Count
            FilesToDeleteCount = $filesToDelete.Count
            RecentFilesKept = $recentFiles.Count
            DeletionDetails = $deletionResults
            RequiresAdmin = $true
        }
    }
    catch {
        Write-Error -Message "فشل تنظيف ملفات Prefetch: $_" -Source "SystemCleaner"
        return @{ Success = $false; Error = $_; RequiresAdmin = $true }
    }
}

function Clear-RecentDocuments {
    <#
    .SYNOPSIS
        ينظف المستندات الحديثة ومجلد Recent
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    Write-Info -Message "بدء تنظيف المستندات الحديثة" -Source "SystemCleaner"
    
    try {
        $recentPaths = @(
            "$env:APPDATA\Microsoft\Windows\Recent",
            "$env:APPDATA\Microsoft\Windows\Recent\AutomaticDestinations",
            "$env:APPDATA\Microsoft\Windows\Recent\CustomDestinations"
        )
        
        $validPaths = @()
        foreach ($path in $recentPaths) {
            if (Test-Path $path) {
                $validPaths += $path
            }
        }
        
        if ($validPaths.Count -eq 0) {
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "لا توجد مجلدات Recent" }
        }
        
        Write-Host "  📂 العثور على $($validPaths.Count) مجلد Recent" -ForegroundColor Gray
        
        $totalSpaceFreed = 0
        $totalFilesDeleted = 0
        $totalErrors = 0
        $pathResults = @()
        
        foreach ($recentPath in $validPaths) {
            $folderName = Split-Path $recentPath -Leaf
            
            Write-Host "    معالجة: $folderName" -ForegroundColor DarkGray
            
            $pathResult = Clear-RecentPath -Path $recentPath -CleaningMode $CleaningMode
            
            if ($pathResult.Success) {
                $totalSpaceFreed += $pathResult.SpaceFreedMB
                $totalFilesDeleted += $pathResult.FilesDeleted
            }
            else {
                $totalErrors++
            }
            
            $pathResults += @{
                Path = $recentPath
                Result = $pathResult
            }
        }
        
        # تنظيف Thumbnail Cache إذا كان مفعلاً
        $thumbnailCleaned = $false
        $thumbnailSpace = 0
        
        if ($global:SystemCleaningConfig.RecentDocuments.ClearThumbnailCache) {
            $thumbnailResult = Clear-ThumbnailCache
            if ($thumbnailResult.Success) {
                $thumbnailCleaned = $true
                $thumbnailSpace = $thumbnailResult.SpaceFreedMB
                $totalSpaceFreed += $thumbnailSpace
                $totalFilesDeleted += $thumbnailResult.FilesDeleted
            }
        }
        
        $success = ($totalFilesDeleted -gt 0) -or ($totalErrors -eq 0)
        
        return @{
            Success = $success
            Component = "RecentDocuments"
            PathsProcessed = $validPaths.Count
            SpaceFreedMB = [math]::Round($totalSpaceFreed, 2)
            FilesDeleted = $totalFilesDeleted
            Errors = $totalErrors
            PathResults = $pathResults
            ThumbnailCleaned = $thumbnailCleaned
            ThumbnailSpaceFreed = $thumbnailSpace
            Timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
        }
    }
    catch {
        Write-Error -Message "فشل تنظيف المستندات الحديثة: $_" -Source "SystemCleaner"
        return @{ Success = $false; Error = $_ }
    }
}

function Clear-RecentPath {
    <#
    .SYNOPSIS
        ينظف مسار Recent واحد
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        [string]$Path,
        
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    try {
        if (-not (Test-Path $Path)) {
            return @{ Success = $false; Error = "المسار غير موجود" }
        }
        
        $files = Get-ChildItem -Path $Path -Force -ErrorAction SilentlyContinue
        
        if ($files.Count -eq 0) {
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "المسار فارغ" }
        }
        
        # تصفية الملفات بناءً على وضع التنظيف
        $filesToDelete = @()
        
        foreach ($file in $files) {
            $shouldDelete = $false
            
            switch ($CleaningMode) {
                'Quick' {
                    # حذف الملفات القديمة فقط (> 30 يوم)
                    $fileAge = (Get-Date) - $file.LastWriteTime
                    if ($fileAge.Days -gt 30) {
                        $shouldDelete = $true
                    }
                }
                'Standard' {
                    # حذف جميع ملفات Recent
                    $shouldDelete = $true
                }
                'Deep' {
                    # حذف جميع الملفات
                    $shouldDelete = $true
                }
            }
            
            if ($shouldDelete) {
                $filesToDelete += $file
            }
        }
        
        if ($filesToDelete.Count -eq 0) {
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "لا توجد ملفات للحذف" }
        }
        
        # حذف الملفات
        $deletionResults = Remove-SystemFilesSafely -Files $filesToDelete -MaxRetries 2
        
        return @{
            Success = ($deletionResults.FilesDeleted -gt 0) -or ($deletionResults.FilesFailed -eq 0)
            Path = $Path
            SpaceFreedMB = $deletionResults.SpaceFreedMB
            FilesDeleted = $deletionResults.FilesDeleted
            FilesFailed = $deletionResults.FilesFailed
            TotalFiles = $files.Count
            FilesToDeleteCount = $filesToDelete.Count
            DeletionDetails = $deletionResults
        }
    }
    catch {
        Write-Debug -Message "فشل تنظيف مسار Recent ${Path}: $_" -Source "SystemCleaner"
        return @{ Success = $false; Error = $_; Path = $Path }
    }
}

function Clear-ThumbnailCache {
    <#
    .SYNOPSIS
        ينظف ذاكرة التخزين المؤقت للصور المصغرة
    #>
    
    try {
        $thumbnailPath = "$env:LOCALAPPDATA\Microsoft\Windows\Explorer"
        
        if (-not (Test-Path $thumbnailPath)) {
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "مجلد Thumbnail غير موجود" }
        }
        
        # البحث عن ملفات Thumbnail Cache
        $thumbnailFiles = Get-ChildItem -Path $thumbnailPath -Filter "thumbcache_*.db" -Force -ErrorAction SilentlyContinue
        
        if ($thumbnailFiles.Count -eq 0) {
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "لا توجد ملفات Thumbnail Cache" }
        }
        
        Write-Host "    معالجة: Thumbnail Cache" -ForegroundColor DarkGray
        
        $filesToDelete = @()
        foreach ($file in $thumbnailFiles) {
            $filesToDelete += $file
        }
        
        # حذف الملفات
        $deletionResults = Remove-SystemFilesSafely -Files $filesToDelete -MaxRetries 3
        
        return @{
            Success = ($deletionResults.FilesDeleted -gt 0) -or ($deletionResults.FilesFailed -eq 0)
            Component = "ThumbnailCache"
            Path = $thumbnailPath
            SpaceFreedMB = $deletionResults.SpaceFreedMB
            FilesDeleted = $deletionResults.FilesDeleted
            FilesFailed = $deletionResults.FilesFailed
            TotalFiles = $thumbnailFiles.Count
            FilesToDeleteCount = $filesToDelete.Count
            DeletionDetails = $deletionResults
        }
    }
    catch {
        Write-Debug -Message "فشل تنظيف Thumbnail Cache: $_" -Source "SystemCleaner"
        return @{ Success = $false; Error = $_ }
    }
}

function Clear-RecycleBin {
    <#
    .SYNONOPSIS
        ينظف سلة المحذوفات
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    Write-Info -Message "بدء تنظيف سلة المحذوفات" -Source "SystemCleaner"
    
    try {
        # التحقق من التفعيل في الإعدادات
        if (-not $global:SystemCleaningConfig.RecycleBin.Enabled) {
            return @{ Success = $false; Error = "تنظيف سلة المحذوفات معطل في الإعدادات" }
        }
        
        # طلب تأكيد إضافي لسلة المحذوفات
        if (-not $global:SystemCleaningConfig.RecycleBin.SkipConfirmation) {
            Write-Host "`n⚠ تحذير: تنظيف سلة المحذوفات" -ForegroundColor Red
            Write-Host "سيتم حذف جميع الملفات في سلة المحذوفات بشكل دائم." -ForegroundColor Yellow
            Write-Host "لا يمكن استعادة الملفات بعد هذه العملية." -ForegroundColor Red
            
            $confirm = Get-UserConfirmation -Question "هل أنت متأكد من تنظيف سلة المحذوفات؟" -Options @('نعم', 'لا')
            if ($confirm -ne 'نعم') {
                return @{ Success = $false; UserCancelled = $true }
            }
        }
        
        # الحصول على معلومات سلة المحذوفات
        $shell = New-Object -ComObject Shell.Application
        $recycleBin = $shell.NameSpace(0xA)  # 0xA هو RecycleBin
        
        $itemCount = 0
        $totalSize = 0
        $items = @()
        
        foreach ($item in $recycleBin.Items()) {
            $itemCount++
            $totalSize += $item.Size
            $items += @{
                Name = $item.Name
                Path = $item.Path
                Size = $item.Size
                DateDeleted = $item.ExtendedProperty("System.Recycle.DateDeleted")
            }
        }
        
        if ($itemCount -eq 0) {
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "سلة المحذوفات فارغة" }
        }
        
        Write-Host "  🗑️  العثور على $itemCount عنصر في سلة المحذوفات ($([math]::Round($totalSize / 1MB, 2)) MB)" -ForegroundColor Gray
        
        # تصفية العناصر بناءً على وضع التنظيف
        $itemsToDelete = @()
        
        switch ($CleaningMode) {
            'Quick' {
                # حذف العناصر القديمة فقط (> 30 يوم)
                foreach ($item in $items) {
                    if ($item.DateDeleted) {
                        $deleteDate = [DateTime]$item.DateDeleted
                        $daysInRecycle = (Get-Date) - $deleteDate
                        
                        if ($daysInRecycle.Days -gt 30) {
                            $itemsToDelete += $item
                        }
                    }
                    else {
                        $itemsToDelete += $item  # إذا لم يكن هناك تاريخ، احذفه
                    }
                }
            }
            'Standard' {
                # حذف جميع العناصر
                $itemsToDelete = $items
            }
            'Deep' {
                # حذف جميع العناصر
                $itemsToDelete = $items
            }
        }
        
        if ($itemsToDelete.Count -eq 0) {
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "لا توجد عناصر تطابق معايير الحذف" }
        }
        
        # تفريغ سلة المحذوفات
        try {
            # الطريقة الأولى: استخدام COM Object
            $recycleBin.InvokeVerb("Empty Recycle Bin")
            
            # انتظار قليل للتأكد
            Start-Sleep -Seconds 2
            
            # التحقق من التفريغ
            $remainingItems = @($recycleBin.Items())
            
            if ($remainingItems.Count -eq 0) {
                $spaceFreedMB = [math]::Round($totalSize / 1MB, 2)
                
                return @{
                    Success = $true
                    Component = "RecycleBin"
                    SpaceFreedMB = $spaceFreedMB
                    FilesDeleted = $itemsToDelete.Count
                    FilesFailed = 0
                    TotalItems = $itemCount
                    ItemsToDeleteCount = $itemsToDelete.Count
                    Method = "COM Object"
                }
            }
            else {
                # الطريقة الثانية: استخدام Cleanmgr
                return Clear-RecycleBinViaCleanmgr
            }
        }
        catch {
            Write-Debug -Message "فشل تفريغ سلة المحذوفات باستخدام COM: $_" -Source "SystemCleaner"
            
            # الطريقة البديلة: استخدام Cleanmgr
            return Clear-RecycleBinViaCleanmgr
        }
    }
    catch {
        Write-Error -Message "فشل تنظيف سلة المحذوفات: $_" -Source "SystemCleaner"
        return @{ Success = $false; Error = $_ }
    }
}

function Clear-RecycleBinViaCleanmgr {
    <#
    .SYNOPSIS
        ينظف سلة المحذوفات باستخدام Cleanmgr
    #>
    
    try {
        # إنشاء ملف إعدادات Cleanmgr
        $cleanmgrSettings = @"
[Version]
Signature=`$chicago`$
AdvancedMode=1

[CleanupFiles]
WindowsUpdateCleanup=0
DownloadedProgramFiles=0
TemporaryInternetFiles=0
OfflinePages=0
OldChkDskFiles=0
RecycleBin=1
SetupLogFiles=0
TemporaryFiles=0
ThumbnailCache=0
UpdateCleanup=0
UpgradeDiscardedFiles=0
SystemArchivedWindowsErrorReporting=0
SystemErrorMemoryDumpFiles=0
SystemErrorMinidumpFiles=0
UserArchivedWindowsErrorReporting=0
UserErrorReportingQueue=0
WindowsUpgradeLogFiles=0

[WindowsUpdateCleanup]
WillDelete=0

[DeliveryOptimizationFiles]
WillDelete=0

[DeviceDriverPackages]
WillDelete=0

[LanguagePack]
WillDelete=0

[RetailDemoOfflineContent]
WillDelete=0

[SetupLogFiles]
WillDelete=0

[UpdateCleanup]
WillDelete=0

[UpgradeDiscardedFiles]
WillDelete=0
"@
        
        $settingsPath = "$env:TEMP\CleanRecycleBin.ini"
        $cleanmgrSettings | Out-File -FilePath $settingsPath -Encoding ASCII
        
        # تشغيل Cleanmgr
        $process = Start-Process -FilePath "cleanmgr.exe" -ArgumentList "/sagerun:1" -Wait -PassThru -WindowStyle Hidden
        
        if ($process.ExitCode -eq 0) {
            return @{
                Success = $true
                Component = "RecycleBin"
                SpaceFreedMB = 0  # لا يمكن قياسه بدقة
                FilesDeleted = 1  # نعتبره نجاحًا
                Method = "Cleanmgr"
                Note = "تم تفريغ سلة المحذوفات باستخدام Cleanmgr"
            }
        }
        else {
            return @{ Success = $false; Error = "فشل Cleanmgr مع كود الخروج: $($process.ExitCode)" }
        }
    }
    catch {
        Write-Debug -Message "فشل تنظيف سلة المحذوفات باستخدام Cleanmgr: $_" -Source "SystemCleaner"
        return @{ Success = $false; Error = $_ }
    }
}

function Clear-WindowsUpdateCache {
    <#
    .SYNOPSIS
        ينظف ذاكرة تحديثات Windows
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    Write-Info -Message "بدء تنظيف ذاكرة تحديثات Windows" -Source "SystemCleaner"
    
    try {
        # التحقق من صلاحيات المسؤول
        if (-not (Test-AdminRights)) {
            return @{ Success = $false; Error = "تتطلب صلاحيات مسؤول"; RequiresAdmin = $true }
        }
        
        # التحقق من المساحة الحرة
        $diskSpace = Test-DiskSpace -Drive "C" -MinFreeGB 1
        if (-not $diskSpace.HasEnoughSpace) {
            $freeGB = $diskSpace.FreeGB
            $requiredGB = $global:SystemCleaningConfig.WindowsUpdateCache.MinFreeSpaceGB
            
            if ($freeGB -lt $requiredGB) {
                return @{ 
                    Success = $false 
                    Error = "مساحة القرص غير كافية ($freeGB GB حر، المطلوب: $requiredGB GB)"
                    RequiresAdmin = $true
                }
            }
        }
        
        $updatePaths = @(
            "$env:SystemRoot\SoftwareDistribution\Download",
            "$env:SystemRoot\SoftwareDistribution\DataStore"
        )
        
        $validPaths = @()
        foreach ($path in $updatePaths) {
            if (Test-Path $path) {
                $validPaths += $path
            }
        }
        
        if ($validPaths.Count -eq 0) {
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "لا توجد مجلدات تحديث Windows" }
        }
        
        Write-Host "  📂 العثور على $($validPaths.Count) مجلد تحديث Windows" -ForegroundColor Gray
        
        $totalSpaceFreed = 0
        $totalFilesDeleted = 0
        $totalErrors = 0
        $pathResults = @()
        
        foreach ($updatePath in $validPaths) {
            $folderName = Split-Path $updatePath -Leaf
            
            Write-Host "    معالجة: $folderName" -ForegroundColor DarkGray
            
            $pathResult = Clear-UpdatePath -Path $updatePath -CleaningMode $CleaningMode
            
            if ($pathResult.Success) {
                $totalSpaceFreed += $pathResult.SpaceFreedMB
                $totalFilesDeleted += $pathResult.FilesDeleted
            }
            else {
                $totalErrors++
            }
            
            $pathResults += @{
                Path = $updatePath
                Result = $pathResult
            }
        }
        
        $success = ($totalFilesDeleted -gt 0) -or ($totalErrors -eq 0)
        
        return @{
            Success = $success
            Component = "WindowsUpdateCache"
            PathsProcessed = $validPaths.Count
            SpaceFreedMB = [math]::Round($totalSpaceFreed, 2)
            FilesDeleted = $totalFilesDeleted
            Errors = $totalErrors
            PathResults = $pathResults
            RequiresAdmin = $true
            Timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
        }
    }
    catch {
        Write-Error -Message "فشل تنظيف ذاكرة تحديثات Windows: $_" -Source "SystemCleaner"
        return @{ Success = $false; Error = $_; RequiresAdmin = $true }
    }
}

function Clear-UpdatePath {
    <#
    .SYNOPSIS
        ينظف مسار تحديثات Windows
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        [string]$Path,
        
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    try {
        if (-not (Test-Path $Path)) {
            return @{ Success = $false; Error = "المسار غير موجود" }
        }
        
        # إيقاف خدمة Windows Update مؤقتًا
        $wuService = Get-Service -Name wuauserv -ErrorAction SilentlyContinue
        $serviceWasRunning = $false
        
        if ($wuService -and $wuService.Status -eq 'Running') {
            Write-Debug -Message "إيقاف خدمة Windows Update مؤقتًا" -Source "SystemCleaner"
            Stop-Service -Name wuauserv -Force -ErrorAction SilentlyContinue
            $serviceWasRunning = $true
            Start-Sleep -Seconds 2
        }
        
        $files = Get-ChildItem -Path $Path -Recurse -Force -ErrorAction SilentlyContinue | 
                 Where-Object { -not $_.PSIsContainer }
        
        if ($files.Count -eq 0) {
            # إعادة تشغيل الخدمة إذا كانت تعمل
            if ($serviceWasRunning) {
                Start-Service -Name wuauserv -ErrorAction SilentlyContinue
            }
            
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "المسار فارغ" }
        }
        
        # تصفية الملفات
        $filesToDelete = @()
        
        foreach ($file in $files) {
            $shouldDelete = $false
            
            switch ($CleaningMode) {
                'Quick' {
                    # حذف الملفات القديمة فقط (> 90 يوم)
                    $fileAge = (Get-Date) - $file.LastWriteTime
                    if ($fileAge.Days -gt 90) {
                        $shouldDelete = $true
                    }
                }
                'Standard' {
                    # حذف الملفات التي انتهت صلاحيتها
                    if ($file.Name -match "\.(cab|msu|exe)$") {
                        $shouldDelete = $true
                    }
                }
                'Deep' {
                    # حذف جميع الملفات
                    $shouldDelete = $true
                }
            }
            
            if ($shouldDelete) {
                $filesToDelete += $file
            }
        }
        
        if ($filesToDelete.Count -eq 0) {
            # إعادة تشغيل الخدمة إذا كانت تعمل
            if ($serviceWasRunning) {
                Start-Service -Name wuauserv -ErrorAction SilentlyContinue
            }
            
            return @{ Success = $true; SpaceFreedMB = 0; FilesDeleted = 0; Note = "لا توجد ملفات للحذف" }
        }
        
        # حذف الملفات
        $deletionResults = Remove-SystemFilesSafely -Files $filesToDelete -MaxRetries 3
        
        # إعادة تشغيل الخدمة إذا كانت تعمل
        if ($serviceWasRunning) {
            Start-Service -Name wuauserv -ErrorAction SilentlyContinue
            Write-Debug -Message "تم إعادة تشغيل خدمة Windows Update" -Source "SystemCleaner"
        }
        
        return @{
            Success = ($deletionResults.FilesDeleted -gt 0) -or ($deletionResults.FilesFailed -eq 0)
            Path = $Path
            SpaceFreedMB = $deletionResults.SpaceFreedMB
            FilesDeleted = $deletionResults.FilesDeleted
            FilesFailed = $deletionResults.FilesFailed
            TotalFiles = $files.Count
            FilesToDeleteCount = $filesToDelete.Count
            DeletionDetails = $deletionResults
            ServiceRestarted = $serviceWasRunning
        }
    }
    catch {
        # محاولة إعادة تشغيل الخدمة في حالة الخطأ
        try {
            Start-Service -Name wuauserv -ErrorAction SilentlyContinue
        }
        catch {}
        
        Write-Debug -Message "فشل تنظيف مسار التحديثات ${Path}: $_" -Source "SystemCleaner"
        return @{ Success = $false; Error = $_; Path = $Path }
    }
}

function Remove-SystemFilesSafely {
    <#
    .SYNOPSIS
        يحذف ملفات النظام بأمان مع إعادة المحاولة
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        [array]$Files,
        
        [Parameter(Mandatory=$false)]
        [int]$MaxRetries = 3
    )
    
    $deletionResults = @{
        FilesDeleted = 0
        FilesFailed = 0
        SpaceFreedMB = 0
        FailedItems = @()
        Details = @()
    }
    
    $totalFiles = $Files.Count
    
    # إنشاء شريط التقدم
    if ($totalFiles -gt 10) {
        Write-Host "    ⏳ جاري حذف الملفات..." -ForegroundColor Gray
    }
    
    $currentFile = 0
    
    foreach ($file in $Files) {
        $currentFile++
        
        if ($totalFiles -gt 10) {
            $percentComplete = [math]::Round(($currentFile / $totalFiles) * 100)
            Write-Progress -Activity "حذف ملفات النظام" -Status "الملف $currentFile من $totalFiles" -PercentComplete $percentComplete
        }
        
        $deletionResult = Remove-SystemFileSafely -File $file -MaxRetries $MaxRetries
        
        if ($deletionResult.Success) {
            $deletionResults.FilesDeleted++
            $fileSizeMB = [math]::Round($file.Length / 1MB, 2)
            $deletionResults.SpaceFreedMB += $fileSizeMB
        }
        else {
            $deletionResults.FilesFailed++
            $deletionResults.FailedItems += @{
                Path = $file.FullName
                Error = $deletionResult.Error
                SizeMB = [math]::Round($file.Length / 1MB, 2)
            }
        }
        
        $deletionResults.Details += $deletionResult
    }
    
    if ($totalFiles -gt 10) {
        Write-Progress -Activity "حذف ملفات النظام" -Completed
    }
    
    Write-Debug -Message "نتائج حذف ملفات النظام: $($deletionResults.FilesDeleted) ناجح، $($deletionResults.FilesFailed) فاشل" -Source "SystemCleaner"
    
    return $deletionResults
}

function Remove-SystemFileSafely {
    <#
    .SYNOPSIS
        يحذف ملف نظام واحد بأمان مع إعادة المحاولة
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        $File,
        
        [Parameter(Mandatory=$false)]
        [int]$MaxRetries = 3
    )
    
    $result = @{
        Path = $File.FullName
        Name = $File.Name
        SizeMB = [math]::Round($File.Length / 1MB, 2)
        Success = $false
        Retries = 0
        Error = $null
    }
    
    $retryCount = 0
    
    while ($retryCount -lt $MaxRetries) {
        try {
            $retryCount++
            $result.Retries = $retryCount
            
            # التحقق من أن الملف غير مقفل
            $lockCheck = Test-FileLock -FilePath $File.FullName
            if ($lockCheck.IsLocked) {
                if ($retryCount -eq $MaxRetries) {
                    $result.Error = "الملف مقفل: $($lockCheck.Reason)"
                    break
                }
                
                Write-Debug -Message "ملف النظام مقفل، جاري المحاولة ${retryCount} من ${MaxRetries}: $($File.FullName)" -Source "SystemCleaner"
                Start-Sleep -Seconds 1
                continue
            }
            
            # محاولة أخذ ملكية الملف
            try {
                $acl = Get-Acl $File.FullName
                $permission = $env:USERNAME, "FullControl", "Allow"
                $accessRule = New-Object System.Security.AccessControl.FileSystemAccessRule $permission
                $acl.SetAccessRule($accessRule)
                Set-Acl $File.FullName $acl -ErrorAction SilentlyContinue
            }
            catch {
                Write-Debug -Message "فشل أخذ ملكية الملف: $_" -Source "SystemCleaner"
            }
            
            # حذف الملف
            Remove-Item -Path $File.FullName -Force -ErrorAction Stop
            
            # التحقق من الحذف
            if (-not (Test-Path $File.FullName)) {
                $result.Success = $true
                break
            }
            else {
                $result.Error = "فشل حذف الملف، لا يزال موجودًا"
            }
        }
        catch {
            $result.Error = $_.ToString()
            
            if ($retryCount -lt $MaxRetries) {
                Write-Debug -Message "فشل حذف ملف النظام، إعادة المحاولة ${retryCount} من ${MaxRetries}: $($File.FullName)" -Source "SystemCleaner"
                Start-Sleep -Seconds 2
            }
        }
    }
    
    $successText = if ($result.Success) { 'ناجح' } else { 'فاشل' }
    Write-Debug -Message "حذف $($File.FullName): $successText بعد $retryCount محاولات" -Source "SystemCleaner"
    return $result
}

function Show-SystemCleaningWarning {
    <#
    .SYNOPSIS
        يعرض تحذير وتفاصيل قبل تنظيف النظام
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        [array]$Components,
        
        [Parameter(Mandatory=$true)]
        [string]$Mode
    )
    
    Clear-Host
    
    Write-Host "`n" + ("⚠" * 60) -ForegroundColor Yellow
    Write-Host "تحذير: تنظيف ملفات النظام" -ForegroundColor Yellow
    Write-Host ("⚠" * 60) -ForegroundColor Yellow
    
    Write-Host "`n📋 المكونات المحددة:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    $componentNames = @{
        'TempFolders' = 'الملفات المؤقتة'
        'Prefetch' = 'ملفات Prefetch'
        'RecentDocs' = 'المستندات الحديثة'
        'RecycleBin' = 'سلة المحذوفات'
        'WinUpdate' = 'ذاكرة تحديثات Windows'
    }
    
    foreach ($component in $Components) {
        $name = if ($componentNames.ContainsKey($component)) { $componentNames[$component] } else { $component }
        Write-Host "• $name" -ForegroundColor Gray
    }
    
    Write-Host "`n⚙️  وضع التنظيف: $Mode" -ForegroundColor Gray
    
    Write-Host "`n📂 ما سيتم حذفه:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    $descriptions = @{
        'Quick' = "الملفات القديمة جداً فقط (> 30 يوم)"
        'Standard' = "الملفات القديمة والزائدة عن الحاجة"
        'Deep' = "جميع الملفات المؤقتة والزائدة"
        'Custom' = "ملفات مختارة يدويًا"
    }
    
    Write-Host "• $($descriptions[$Mode])" -ForegroundColor Gray
    
    Write-Host "`n🔒 ما سيتم الحفاظ عليه:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    $preservedItems = @(
        "ملفات النظام الأساسية",
        "إعدادات النظام والتطبيقات",
        "الملفات الشخصية للمستخدم",
        "التطبيقات المثبتة",
        "سجلات النظام المهمة"
    )
    
    foreach ($item in $preservedItems) {
        Write-Host "• $item" -ForegroundColor Green
    }
    
    Write-Host "`n💡 ملاحظات هامة:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    $notes = @(
        "بعض المكونات تتطلب صلاحيات مسؤول",
        "سيتم إيقاف خدمة Windows Update مؤقتاً أثناء التنظيف",
        "بعض الملفات المقفلة قد لا تحذف",
        "يوصى بإعادة تشغيل النظام بعد التنظيف العميق"
    )
    
    foreach ($note in $notes) {
        Write-Host "• $note" -ForegroundColor Gray
    }
    
    # التحذير الخاص بسلة المحذوفات
    if ($Components -contains 'RecycleBin') {
        Write-Host "`n🚨 تحذير خاص بسلة المحذوفات:" -ForegroundColor Red
        Write-Host ("─" * 50) -ForegroundColor Red
        Write-Host "• سيتم حذف جميع الملفات في سلة المحذوفات بشكل دائم" -ForegroundColor Red
        Write-Host "• لا يمكن استعادة الملفات بعد هذه العملية" -ForegroundColor Red
        Write-Host "• تأكد من عدم وجود ملفات مهمة في سلة المحذوفات" -ForegroundColor Red
    }
    
    Write-Host "`n" + ("─" * 50) -ForegroundColor DarkCyan
}

function Show-SystemCleaningReport {
    <#
    .SYNOPSIS
        يعرض تقريرًا عن نتائج تنظيف النظام
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        [hashtable]$Results
    )
    
    Clear-Host
    
    Write-Host "`n" + ("📊" * 30) -ForegroundColor Cyan
    Write-Host "تقرير تنظيف النظام" -ForegroundColor Green
    Write-Host ("📊" * 30) -ForegroundColor Cyan
    
    Write-Host "`n✅ النتائج الإجمالية:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    Write-Host "📅 الوقت: $($Results.Timestamp)" -ForegroundColor Gray
    Write-Host "💾 المساحة المحررة: $($Results.TotalSpaceFreedMB) MB" -ForegroundColor Green
    Write-Host "🗑️  الملفات المحذوفة: $($Results.TotalFilesDeleted)" -ForegroundColor Gray
    Write-Host "❌ الأخطاء: $($Results.TotalErrors)" -ForegroundColor Gray
    
    Write-Host "`n🔧 تفاصيل المكونات:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    $componentNames = @{
        'TempFolders' = 'الملفات المؤقتة'
        'Prefetch' = 'ملفات Prefetch'
        'RecentDocs' = 'المستندات الحديثة'
        'RecycleBin' = 'سلة المحذوفات'
        'WinUpdate' = 'ذاكرة تحديثات Windows'
    }
    
    foreach ($componentResult in $Results.Components) {
        $component = $componentResult.Name
        $result = $componentResult.Result
        
        $name = if ($componentNames.ContainsKey($component)) { $componentNames[$component] } else { $component }
        
        if ($result -and $result.Success) {
            $status = "✓ ناجح"
            $color = "Green"
        }
        elseif ($result -and $result.UserCancelled) {
            $status = "⚠ ملغى من المستخدم"
            $color = "Yellow"
        }
        else {
            $status = "✗ فاشل"
            $color = "Red"
        }
        
        Write-Host "${name}: $status" -ForegroundColor $color
        
        if ($result -and $result.Success) {
            Write-Host "  • المساحة المحررة: $($result.SpaceFreedMB) MB" -ForegroundColor Gray
            Write-Host "  • الملفات المحذوفة: $($result.FilesDeleted)" -ForegroundColor Gray
            
            if ($result.FilesFailed -gt 0) {
                Write-Host "  • الملفات الفاشلة: $($result.FilesFailed)" -ForegroundColor Yellow
            }
        }
        elseif ($result -and $result.Error) {
            Write-Host "  • الخطأ: $($result.Error)" -ForegroundColor Red
        }
    }
    
    # عرض أداء التنظيف
    if ($Results.Performance) {
        Write-Host "`n⚡ أداء التنظيف:" -ForegroundColor White
        Write-Host ("─" * 50) -ForegroundColor Gray
        
        $perf = $Results.Performance
        Write-Host "⏱️  المدة: $($perf.DurationSeconds) ثانية" -ForegroundColor Gray
        Write-Host "🏆 درجة الأداء: $($perf.PerformanceScore)/100" -ForegroundColor $(
            if ($perf.PerformanceScore -ge 80) { 'Green' }
            elseif ($perf.PerformanceScore -ge 60) { 'Yellow' }
            else { 'Red' }
        )
    }
    
    # عرض التأثير على النظام
    if ($Results.ImpactAnalysis) {
        $impact = $Results.ImpactAnalysis
        
        Write-Host "`n📈 التأثير على النظام:" -ForegroundColor White
        Write-Host ("─" * 50) -ForegroundColor Gray
        
        if ($impact.PositiveImpacts.Count -gt 0) {
            Write-Host "📈 التأثيرات الإيجابية:" -ForegroundColor Green
            foreach ($positive in $impact.PositiveImpacts) {
                Write-Host "  • $($positive.Description)" -ForegroundColor Gray
            }
        }
        
        if ($impact.NegativeImpacts.Count -gt 0) {
            Write-Host "📉 التأثيرات السلبية:" -ForegroundColor Red
            foreach ($negative in $impact.NegativeImpacts) {
                Write-Host "  • $($negative.Description)" -ForegroundColor Gray
            }
        }
        
        Write-Host "التأثير العام: $($impact.OverallImpact)" -ForegroundColor $(
            switch ($impact.OverallImpact) {
                "إيجابي" { "Green" }
                "سلبي" { "Red" }
                default { "Gray" }
            }
        )
    }
    
    # نصائح بعد التنظيف
    Write-Host "`n💡 نصائح بعد التنظيف:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    $tips = @(
        "أعد تشغيل النظام لتحسين الأداء",
        "تحقق من عمل التحديثات بشكل صحيح",
        "راجع سلة المحذوفات إذا قمت بتنظيفها",
        "احتفظ بنسخة من هذا التقرير للرجوع إليه"
    )
    
    foreach ($tip in $tips) {
        Write-Host "• $tip" -ForegroundColor Gray
    }
    
    Write-Host "`n" + ("─" * 50) -ForegroundColor DarkCyan
    Write-Host "[1] حفظ التقرير" -ForegroundColor Gray
    Write-Host "[2] عرض تقرير الأداء التفصيلي" -ForegroundColor Gray
    Write-Host "[3] إعادة تشغيل النظام" -ForegroundColor Gray
    Write-Host "[0] العودة للقائمة الرئيسية" -ForegroundColor Gray
    Write-Host ("─" * 50) -ForegroundColor DarkCyan
    
    $choice = Read-Host "اختر الخيار"
    
    switch ($choice) {
        '1' {
            Export-SystemCleaningReport -Results $Results
        }
        '2' {
            if ($Results.Performance) {
                Show-PerformanceReport -PerformanceResults $Results.Performance
            }
        }
        '3' {
            $confirm = Get-UserConfirmation -Question "هل تريد إعادة تشغيل النظام الآن؟" -Options @('نعم', 'لا')
            if ($confirm -eq 'نعم') {
                Restart-Computer -Force
            }
        }
    }
}

function Export-SystemCleaningReport {
    <#
    .SYNOPSIS
        يصدر تقرير تنظيف النظام إلى ملف
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        [hashtable]$Results
    )
    
    try {
        $timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
        $reportPath = "$env:USERPROFILE\Desktop\SystemCleaning_Report_$timestamp.txt"
        
        $reportContent = @"
تقرير تنظيف النظام - أداة التنظيف الذكي
==========================================

الوقت: $($Results.Timestamp)
المساحة المحررة: $($Results.TotalSpaceFreedMB) MB
الملفات المحذوفة: $($Results.TotalFilesDeleted)
الأخطاء: $($Results.TotalErrors)

تفاصيل المكونات:
----------------
"@
        
        $componentNames = @{
            'TempFolders' = 'الملفات المؤقتة'
            'Prefetch' = 'ملفات Prefetch'
            'RecentDocs' = 'المستندات الحديثة'
            'RecycleBin' = 'سلة المحذوفات'
            'WinUpdate' = 'ذاكرة تحديثات Windows'
        }
        
        foreach ($componentResult in $Results.Components) {
            $component = $componentResult.Name
            $result = $componentResult.Result
            
            $name = if ($componentNames.ContainsKey($component)) { $componentNames[$component] } else { $component }
            
            $reportContent += "`n${name}: "
            
            if ($result -and $result.Success) {
                $reportContent += "ناجح`n"
                $reportContent += "  المساحة المحررة: $($result.SpaceFreedMB) MB`n"
                $reportContent += "  الملفات المحذوفة: $($result.FilesDeleted)`n"
                
                if ($result.FilesFailed -gt 0) {
                    $reportContent += "  الملفات الفاشلة: $($result.FilesFailed)`n"
                }
            }
            elseif ($result -and $result.UserCancelled) {
                $reportContent += "ملغى من المستخدم`n"
            }
            elseif ($result -and $result.Error) {
                $reportContent += "فاشل`n"
                $reportContent += "  الخطأ: $($result.Error)`n"
            }
            else {
                $reportContent += "غير متوفر`n"
            }
        }
        
        # إضافة معلومات الأداء
        if ($Results.Performance) {
            $perf = $Results.Performance
            $reportContent += "`nمعلومات الأداء:`n"
            $reportContent += "المدة: $($perf.DurationSeconds) ثانية`n"
            $reportContent += "درجة الأداء: $($perf.PerformanceScore)/100`n"
        }
        
        $reportContent | Out-File -FilePath $reportPath -Encoding UTF8
        
        Write-Host "✓ تم حفظ التقرير في: $reportPath" -ForegroundColor Green
        Pause
        
        return $reportPath
    }
    catch {
        Write-Host "✗ فشل حفظ التقرير: $_" -ForegroundColor Red
        return $null
    }
}

# تصدير الدوال الرئيسية
# # Export-ModuleMember removed



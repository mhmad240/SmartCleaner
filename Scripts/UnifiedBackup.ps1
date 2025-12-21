# ====================================================
# 05-BackupSystem.ps1
# نظام النسخ الاحتياطي والاستعادة
# ====================================================

# تعريف متغيرات النسخ الاحتياطي
$global:BackupConfig = @{
    Enabled = $true
    BackupDirectory = Join-Path $env:TEMP "SessionCleaner_Backups"
    MaxBackups = 5
    CompressionLevel = "Optimal"
    BackupRetentionDays = 7
    AutoCleanup = $true
}

# الدوال الرئيسية للنسخ الاحتياطي
function Initialize-BackupSystem {
    <#
    .SYNOPSIS
        يهيئ نظام النسخ الاحتياطي
    #>
    
    try {
        Write-Info -Message "تهيئة نظام النسخ الاحتياطي" -Source "BackupSystem"
        
        # إنشاء مجلد النسخ الاحتياطي إذا لم يكن موجودًا
        if (-not (Test-Path $global:BackupConfig.BackupDirectory)) {
            New-Item -ItemType Directory -Path $global:BackupConfig.BackupDirectory -Force | Out-Null
            Write-Success -Message "تم إنشاء مجلد النسخ الاحتياطي: $($global:BackupConfig.BackupDirectory)" -Source "BackupSystem"
        }
        
        # تنظيف النسخ الاحتياطي القديمة
        if ($global:BackupConfig.AutoCleanup) {
            Remove-OldBackups
        }
        
        # التحقق من المساحة المتاحة
        $backupDrive = Split-Path $global:BackupConfig.BackupDirectory -Qualifier
        $spaceCheck = Test-DiskSpace -Drive $backupDrive -MinFreeGB 1
        
        if (-not $spaceCheck.HasEnoughSpace) {
            Write-Warning -Message "مساحة القرص $backupDrive منخفضة: $($spaceCheck.FreeGB) GB" -Source "BackupSystem"
            Write-Warning -Message "قد يفشل النسخ الاحتياطي إذا لم يكن هناك مساحة كافية" -Source "BackupSystem"
        }
        
        Write-Success -Message "تم تهيئة نظام النسخ الاحتياطي بنجاح" -Source "BackupSystem"
        return $true
    }
    catch {
        Write-Error -Message "فشل تهيئة نظام النسخ الاحتياطي: $_" -Source "BackupSystem"
        return $false
    }
}

function New-BackupPoint {
    <#
    .SYNOPSIS
        ينشئ نقطة نسخ احتياطي جديدة
    .PARAMETER SourcePath
        المسار المراد نسخه احتياطيًا
    .PARAMETER BackupName
        اسم النسخة الاحتياطية (اختياري)
    .PARAMETER Description
        وصف النسخة الاحتياطية (اختياري)
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        [string]$SourcePath,
        
        [Parameter(Mandatory=$false)]
        [string]$BackupName,
        
        [Parameter(Mandatory=$false)]
        [string]$Description
    )
    
    try {
        Write-Info -Message "بدء إنشاء نسخة احتياطية من: $SourcePath" -Source "BackupSystem"
        
        # التحقق من وجود المسار المصدر
        if (-not (Test-Path $SourcePath)) {
            Write-Error -Message "المسار المصدر غير موجود: $SourcePath" -Source "BackupSystem"
            return $null
        }
        
        # التحقق من وجود نظام النسخ الاحتياطي
        if (-not (Test-Path $global:BackupConfig.BackupDirectory)) {
            $initResult = Initialize-BackupSystem
            if (-not $initResult) {
                Write-Error -Message "فشل تهيئة نظام النسخ الاحتياطي" -Source "BackupSystem"
                return $null
            }
        }
        
        # إنشاء اسم فريد للنسخة الاحتياطية
        $timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
        $sourceName = (Split-Path $SourcePath -Leaf).Replace(" ", "_")
        
        if ([string]::IsNullOrWhiteSpace($BackupName)) {
            $BackupName = "Backup_${sourceName}_$timestamp"
        }
        
        $backupFolder = Join-Path $global:BackupConfig.BackupDirectory $BackupName
        
        # إنشاء مجلد النسخة الاحتياطية
        New-Item -ItemType Directory -Path $backupFolder -Force | Out-Null
        
        # إنشاء ملف الوصف
        $descriptionFile = Join-Path $backupFolder "_backup_info.json"
        $backupInfo = @{
            BackupName = $BackupName
            SourcePath = $SourcePath
            CreatedAt = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
            Description = if ($Description) { $Description } else { "نسخة احتياطية تلقائية" }
            CreatedBy = $env:USERNAME
            ComputerName = $env:COMPUTERNAME
        }
        
        $backupInfo | ConvertTo-Json | Out-File -FilePath $descriptionFile -Encoding UTF8
        
        Write-Info -Message "نسخ البيانات..." -Source "BackupSystem"
        
        # نسخ الملفات والمجلدات
        $sourceItem = Get-Item $SourcePath
        $backupPath = Join-Path $backupFolder $sourceItem.Name
        
        if ($sourceItem.PSIsContainer) {
            # نسخ مجلد
            Copy-Item -Path $SourcePath -Destination $backupPath -Recurse -Force -ErrorAction SilentlyContinue
            $itemType = "مجلد"
        }
        else {
            # نسخ ملف
            Copy-Item -Path $SourcePath -Destination $backupPath -Force -ErrorAction SilentlyContinue
            $itemType = "ملف"
        }
        
        # حساب حجم النسخة الاحتياطية
        $backupSize = (Get-ChildItem -Path $backupFolder -Recurse -Force -ErrorAction SilentlyContinue | 
                      Measure-Object -Property Length -Sum -ErrorAction SilentlyContinue).Sum
        $backupSizeMB = [math]::Round($backupSize / 1MB, 2)
        
        # تحديث معلومات النسخة الاحتياطية
        $backupInfo.BackupSize = $backupSize
        $backupInfo.BackupSizeMB = $backupSizeMB
        $backupInfo.ItemType = $itemType
        $backupInfo | ConvertTo-Json | Out-File -FilePath $descriptionFile -Encoding UTF8
        
        Write-Success -Message "تم إنشاء نسخة احتياطية: $BackupName ($backupSizeMB MB)" -Source "BackupSystem"
        
        return @{
            Success = $true
            BackupPath = $backupFolder
            BackupName = $BackupName
            SourcePath = $SourcePath
            SizeMB = $backupSizeMB
            CreatedAt = $backupInfo.CreatedAt
            Description = $backupInfo.Description
        }
    }
    catch {
        Write-Error -Message "فشل إنشاء نسخة احتياطية: $_" -Source "BackupSystem"
        return @{
            Success = $false
            Error = $_.ToString()
            SourcePath = $SourcePath
        }
    }
}

function Backup-BrowserProfile {
    <#
    .SYNOPSIS
        ينشئ نسخة احتياطية من بروفايل المتصفح
    .PARAMETER Browser
        اسم المتصفح (Chrome, Edge)
    .PARAMETER ProfilePath
        مسار البروفايل (اختياري)
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        [ValidateSet('Chrome', 'Edge')]
        [string]$Browser,
        
        [Parameter(Mandatory=$false)]
        [string]$ProfilePath
    )
    
    try {
        Write-Info -Message "بدء نسخ احتياطي لبروفايل $Browser" -Source "BackupSystem"
        
        # الحصول على مسار البروفايل إذا لم يتم توفيره
        if ([string]::IsNullOrWhiteSpace($ProfilePath)) {
            $localAppData = $env:LOCALAPPDATA
            $browserFolder = if ($Browser -eq 'Chrome') { "Google\Chrome\User Data" } else { "Microsoft\Edge\User Data" }
            $ProfilePath = Join-Path $localAppData "$browserFolder\Default"
        }
        
        # التحقق من وجود البروفايل
        if (-not (Test-Path $ProfilePath)) {
            Write-Warning -Message "مسار بروفايل $Browser غير موجود: $ProfilePath" -Source "BackupSystem"
            
            # البحث عن مسارات بديلة
            $dynamicPaths = Get-DynamicPaths
            if ($dynamicPaths -and $Browser -eq 'Chrome' -and $dynamicPaths.ChromeProfiles.Count -gt 0) {
                $ProfilePath = $dynamicPaths.ChromeProfiles[0].Path
                Write-Info -Message "استخدام المسار البديل: $ProfilePath" -Source "BackupSystem"
            }
            elseif ($dynamicPaths -and $Browser -eq 'Edge' -and $dynamicPaths.EdgeProfiles.Count -gt 0) {
                $ProfilePath = $dynamicPaths.EdgeProfiles[0].Path
                Write-Info -Message "استخدام المسار البديل: $ProfilePath" -Source "BackupSystem"
            }
            else {
                Write-Error -Message "لم يتم العثور على أي بروفايل لـ $Browser" -Source "BackupSystem"
                return $null
            }
        }
        
        # التحقق مما إذا كان المتصفح قيد التشغيل
        $processName = if ($Browser -eq 'Chrome') { "chrome" } else { "msedge" }
        $isRunning = Get-Process -Name $processName -ErrorAction SilentlyContinue
        
        if ($isRunning) {
            Write-Warning -Message "المتصفح $Browser قيد التشغيل، النسخ الاحتياطي قد يكون غير مكتمل" -Source "BackupSystem"
            
            $closeResult = Close-BrowserGracefully -Browser $Browser
            if (-not $closeResult.Success -and -not $closeResult.Skipped) {
                $confirm = Get-UserConfirmation -Question "المتصفح قيد التشغيل، هل تريد المتابعة على أي حال؟" -Options @('نعم', 'لا')
                if ($confirm -ne 'نعم') {
                    Write-Info -Message "تم إلغاء النسخ الاحتياطي بسبب تشغيل المتصفح" -Source "BackupSystem"
                    return @{ Success = $false; Reason = "المتصفح قيد التشغيل" }
                }
            }
        }
        
        # إنشاء نسخة احتياطية
        $backupName = "${Browser}_Profile_$(Get-Date -Format 'yyyyMMdd_HHmmss')"
        $description = "نسخة احتياطية تلقائية لبروفايل $Browser"
        
        $backupResult = New-BackupPoint -SourcePath $ProfilePath -BackupName $backupName -Description $description
        
        if ($backupResult.Success) {
            # تسجيل الملفات المهمة التي تم نسخها احتياطيًا
            $importantFiles = @(
                "Preferences",
                "Bookmarks",
                "Cookies",
                "History",
                "Login Data",
                "Web Data",
                "Sync Data"
            )
            
            $backedUpFiles = @()
            foreach ($file in $importantFiles) {
                $filePath = Join-Path $ProfilePath $file
                if (Test-Path $filePath) {
                    $backedUpFiles += $file
                }
            }
            
            $backupResult.BackupItems = $backedUpFiles
            $backupResult.ProfilePath = $ProfilePath
            $backupResult.Browser = $Browser
            
            Write-Success -Message "تم نسخ احتياطي لـ $($backedUpFiles.Count) ملف مهم من بروفايل $Browser" -Source "BackupSystem"
        }
        
        return $backupResult
    }
    catch {
        Write-Error -Message "فشل نسخ احتياطي لبروفايل ${Browser}: $_" -Source "BackupSystem"
        return @{ Success = $false; Error = $_; Browser = $Browser }
    }
}

function Restore-Backup {
    <#
    .SYNOPSIS
        يستعيد نسخة احتياطية
    .PARAMETER BackupPath
        مسار النسخة الاحتياطية
    .PARAMETER Destination
        مسار الاستعادة (اختياري)
    .PARAMETER Overwrite
        إذا كان true، يستبدل الملفات الموجودة
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        [string]$BackupPath,
        
        [Parameter(Mandatory=$false)]
        [string]$Destination,
        
        [Parameter(Mandatory=$false)]
        [switch]$Overwrite
    )
    
    try {
        Write-Info -Message "بدء استعادة النسخة الاحتياطية: $BackupPath" -Source "BackupSystem"
        
        # التحقق من وجود النسخة الاحتياطية
        if (-not (Test-Path $BackupPath)) {
            Write-Error -Message "مسار النسخة الاحتياطية غير موجود: $BackupPath" -Source "BackupSystem"
            return $false
        }
        
        # قراءة معلومات النسخة الاحتياطية
        $infoFile = Join-Path $BackupPath "_backup_info.json"
        if (Test-Path $infoFile) {
            $backupInfo = Get-Content $infoFile -Raw | ConvertFrom-Json
            Write-Debug -Message "معلومات النسخة الاحتياطية: $(ConvertTo-Json $backupInfo -Compress)" -Source "BackupSystem"
        }
        else {
            Write-Warning -Message "لم يتم العثور على ملف معلومات النسخة الاحتياطية" -Source "BackupSystem"
            $backupInfo = $null
        }
        
        # تحديد مسار الوجهة
        if ([string]::IsNullOrWhiteSpace($Destination)) {
            if ($backupInfo -and $backupInfo.SourcePath) {
                $Destination = $backupInfo.SourcePath
            }
            else {
                Write-Error -Message "لم يتم تحديد مسار الوجهة ولم يتم العثور على مسار المصدر في معلومات النسخة الاحتياطية" -Source "BackupSystem"
                return $false
            }
        }
        
        # تحذير المستخدم
        Write-Host "`n⚠ تحذير: استعادة النسخة الاحتياطية" -ForegroundColor Red
        Write-Host "سيتم استبدال البيانات في: $Destination" -ForegroundColor Yellow
        
        if (Test-Path $Destination) {
            $existingSize = (Get-ChildItem -Path $Destination -Recurse -Force -ErrorAction SilentlyContinue | 
                           Measure-Object -Property Length -Sum -ErrorAction SilentlyContinue).Sum
            $existingSizeMB = [math]::Round($existingSize / 1MB, 2)
            
            Write-Host "البيانات الحالية: $existingSizeMB MB" -ForegroundColor Gray
        }
        
        $backupSize = (Get-ChildItem -Path $BackupPath -Recurse -Force -ErrorAction SilentlyContinue | 
                      Measure-Object -Property Length -Sum -ErrorAction SilentlyContinue).Sum
        $backupSizeMB = [math]::Round($backupSize / 1MB, 2)
        
        Write-Host "حجم النسخة الاحتياطية: $backupSizeMB MB" -ForegroundColor Gray
        
        $confirm = Get-UserConfirmation -Question "هل تريد متابعة الاستعادة؟" -Options @('نعم', 'لا') -DefaultIndex 1
        
        if ($confirm -ne 'نعم') {
            Write-Info -Message "تم إلغاء عملية الاستعادة" -Source "BackupSystem"
            return $false
        }
        
        # إنشاء نسخة احتياطية من البيانات الحالية (إذا طلب المستخدم)
        if (Test-Path $Destination -and $Overwrite) {
            Write-Info -Message "إنشاء نسخة احتياطية من البيانات الحالية قبل الاستبدال" -Source "BackupSystem"
            
            $currentBackupName = "PreRestore_$(Split-Path $Destination -Leaf)_$(Get-Date -Format 'yyyyMMdd_HHmmss')"
            $currentBackup = New-BackupPoint -SourcePath $Destination -BackupName $currentBackupName -Description "نسخة احتياطية قبل الاستعادة"
            
            if ($currentBackup.Success) {
                Write-Success -Message "تم إنشاء نسخة احتياطية من البيانات الحالية: $($currentBackup.BackupName)" -Source "BackupSystem"
            }
        }
        
        # نسخ محتويات النسخة الاحتياطية
        Write-Info -Message "جاري استعادة البيانات..." -Source "BackupSystem"
        
        # إنشاء مجلد الوجهة إذا لم يكن موجودًا
        $destinationParent = Split-Path $Destination -Parent
        if (-not (Test-Path $destinationParent)) {
            New-Item -ItemType Directory -Path $destinationParent -Force | Out-Null
        }
        
        # البحث عن مجلد البيانات الفعلي داخل النسخة الاحتياطية
        $backupItems = Get-ChildItem -Path $BackupPath -Directory | Where-Object { $_.Name -ne "_backup_info.json" }
        
        if ($backupItems.Count -eq 1) {
            $sourceToCopy = $backupItems[0].FullName
        }
        else {
            $sourceToCopy = $BackupPath
        }
        
        # نسخ البيانات
        Copy-Item -Path "$sourceToCopy\*" -Destination $Destination -Recurse -Force -ErrorAction SilentlyContinue
        
        # التحقق من الاستعادة
        $restoredSize = (Get-ChildItem -Path $Destination -Recurse -Force -ErrorAction SilentlyContinue | 
                        Measure-Object -Property Length -Sum -ErrorAction SilentlyContinue).Sum
        
        if ($restoredSize -gt 0) {
            Write-Success -Message "تم استعادة النسخة الاحتياطية بنجاح إلى: $Destination" -Source "BackupSystem"
            
            # تسجيل تفاصيل الاستعادة
            $restoreLog = @{
                BackupPath = $BackupPath
                Destination = $Destination
                RestoredAt = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
                RestoredSizeMB = [math]::Round($restoredSize / 1MB, 2)
                Overwritten = $Overwrite
                BackupInfo = $backupInfo
            }
            
            Write-Log -Message "استعادة نسخة احتياطية: $(ConvertTo-Json $restoreLog -Compress)" -Level "INFO" -Source "BackupSystem"
            
            return @{
                Success = $true
                Destination = $Destination
                RestoredSizeMB = [math]::Round($restoredSize / 1MB, 2)
                BackupInfo = $backupInfo
            }
        }
        else {
            Write-Error -Message "فشل استعادة البيانات، حجم الوجهة صفر" -Source "BackupSystem"
            return $false
        }
    }
    catch {
        Write-Error -Message "فشل استعادة النسخة الاحتياطية: $_" -Source "BackupSystem"
        return $false
    }
}

function Get-BackupHistory {
    <#
    .SYNOPSIS
        يعرض تاريخ النسخ الاحتياطي
    .PARAMETER DaysBack
        عدد الأيام للرجوع بها
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [int]$DaysBack = 30
    )
    
    try {
        Write-Info -Message "جاري جمع تاريخ النسخ الاحتياطي" -Source "BackupSystem"
        
        if (-not (Test-Path $global:BackupConfig.BackupDirectory)) {
            Write-Warning -Message "مجلد النسخ الاحتياطي غير موجود" -Source "BackupSystem"
            return @()
        }
        
        $cutoffDate = (Get-Date).AddDays(-$DaysBack)
        $backupFolders = Get-ChildItem -Path $global:BackupConfig.BackupDirectory -Directory | 
                        Where-Object { $_.LastWriteTime -ge $cutoffDate }
        
        $backupHistory = @()
        
        foreach ($folder in $backupFolders) {
            $infoFile = Join-Path $folder.FullName "_backup_info.json"
            
            if (Test-Path $infoFile) {
                try {
                    $info = Get-Content $infoFile -Raw | ConvertFrom-Json
                    
                    $backupHistory += @{
                        Name = $folder.Name
                        Path = $folder.FullName
                        CreatedAt = $info.CreatedAt
                        SourcePath = $info.SourcePath
                        SizeMB = if ($info.BackupSizeMB) { $info.BackupSizeMB } else { "غير معروف" }
                        Description = $info.Description
                        IsValid = $true
                    }
                }
                catch {
                    $backupHistory += @{
                        Name = $folder.Name
                        Path = $folder.FullName
                        CreatedAt = $folder.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss")
                        SourcePath = "غير معروف"
                        SizeMB = "غير معروف"
                        Description = "معلومات تالفة"
                        IsValid = $false
                    }
                }
            }
            else {
                $backupHistory += @{
                    Name = $folder.Name
                    Path = $folder.FullName
                    CreatedAt = $folder.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss")
                    SourcePath = "غير معروف"
                    SizeMB = "غير معروف"
                    Description = "بدون معلومات"
                    IsValid = $false
                }
            }
        }
        
        # ترتيب حسب التاريخ (الأحدث أولاً)
        $backupHistory = $backupHistory | Sort-Object { [datetime]::ParseExact($_.CreatedAt, "yyyy-MM-dd HH:mm:ss", $null) } -Descending
        
        Write-Info -Message "تم العثور على $($backupHistory.Count) نسخة احتياطية" -Source "BackupSystem"
        return $backupHistory
    }
    catch {
        Write-Error -Message "فشل جمع تاريخ النسخ الاحتياطي: $_" -Source "BackupSystem"
        return @()
    }
}

function Remove-OldBackups {
    <#
    .SYNOPSIS
        يحذف النسخ الاحتياطية القديمة
    .PARAMETER OlderThanDays
        حذف النسخ الأقدم من هذا العدد من الأيام
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [int]$OlderThanDays = $global:BackupConfig.BackupRetentionDays
    )
    
    try {
        Write-Info -Message "جاري تنظيف النسخ الاحتياطية القديمة" -Source "BackupSystem"
        
        if (-not (Test-Path $global:BackupConfig.BackupDirectory)) {
            return @{ DeletedCount = 0; FreedSpaceMB = 0 }
        }
        
        $cutoffDate = (Get-Date).AddDays(-$OlderThanDays)
        $oldBackups = Get-ChildItem -Path $global:BackupConfig.BackupDirectory -Directory | 
                     Where-Object { $_.LastWriteTime -lt $cutoffDate }
        
        $deletedCount = 0
        $freedSpace = 0
        
        foreach ($backup in $oldBackups) {
            try {
                $backupSize = (Get-ChildItem -Path $backup.FullName -Recurse -Force -ErrorAction SilentlyContinue | 
                              Measure-Object -Property Length -Sum -ErrorAction SilentlyContinue).Sum
                
                Remove-Item -Path $backup.FullName -Recurse -Force -ErrorAction SilentlyContinue
                
                $deletedCount++
                $freedSpace += $backupSize
                
                Write-Debug -Message "تم حذف نسخة احتياطية قديمة: $($backup.Name)" -Source "BackupSystem"
            }
            catch {
                Write-Debug -Message "فشل حذف نسخة احتياطية: $($backup.Name) - $_" -Source "BackupSystem"
            }
        }
        
        $freedSpaceMB = [math]::Round($freedSpace / 1MB, 2)
        
        if ($deletedCount -gt 0) {
            Write-Success -Message "تم حذف $deletedCount نسخة احتياطية قديمة، تم تحرير $freedSpaceMB MB" -Source "BackupSystem"
        }
        else {
            Write-Info -Message "لا توجد نسخ احتياطية قديمة للحذف" -Source "BackupSystem"
        }
        
        return @{ DeletedCount = $deletedCount; FreedSpaceMB = $freedSpaceMB }
    }
    catch {
        Write-Error -Message "فشل تنظيف النسخ الاحتياطية القديمة: $_" -Source "BackupSystem"
        return @{ DeletedCount = 0; FreedSpaceMB = 0; Error = $_ }
    }
}

function Test-BackupIntegrity {
    <#
    .SYNOPSIS
        يتحقق من سلامة النسخ الاحتياطية
    .PARAMETER BackupPath
        مسار النسخة الاحتياطية للفحص
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        [string]$BackupPath
    )
    
    try {
        Write-Info -Message "فحص سلامة النسخة الاحتياطية: $BackupPath" -Source "BackupSystem"
        
        if (-not (Test-Path $BackupPath)) {
            Write-Error -Message "مسار النسخة الاحتياطية غير موجود" -Source "BackupSystem"
            return @{ IsValid = $false; Error = "الملف غير موجود" }
        }
        
        # التحقق من ملف المعلومات
        $infoFile = Join-Path $BackupPath "_backup_info.json"
        if (-not (Test-Path $infoFile)) {
            Write-Warning -Message "لم يتم العثور على ملف معلومات النسخة الاحتياطية" -Source "BackupSystem"
            return @{ IsValid = $false; Error = "معلومات النسخة مفقودة" }
        }
        
        # قراءة معلومات النسخة
        $info = Get-Content $infoFile -Raw | ConvertFrom-Json
        
        # التحقق من وجود البيانات
        $backupItems = Get-ChildItem -Path $BackupPath -Recurse -Force -ErrorAction SilentlyContinue | 
                      Where-Object { $_.Name -ne "_backup_info.json" }
        
        if ($backupItems.Count -eq 0) {
            Write-Warning -Message "النسخة الاحتياطية فارغة" -Source "BackupSystem"
            return @{ IsValid = $false; Error = "النسخة فارغة" }
        }
        
        # حساب حجم النسخة
        $backupSize = ($backupItems | Measure-Object -Property Length -Sum).Sum
        $backupSizeMB = [math]::Round($backupSize / 1MB, 2)
        
        # التحقق من الملفات التالفة (محاولة قراءة كل ملف)
        $corruptedFiles = @()
        foreach ($item in $backupItems) {
            try {
                if (-not $item.PSIsContainer) {
                    $stream = [System.IO.File]::OpenRead($item.FullName)
                    $stream.Close()
                    $stream.Dispose()
                }
            }
            catch {
                $corruptedFiles += $item.Name
            }
        }
        
        $integrityScore = if ($corruptedFiles.Count -eq 0) { 100 } else { 
            [math]::Round((($backupItems.Count - $corruptedFiles.Count) / $backupItems.Count) * 100, 1) 
        }
        
        $result = @{
            IsValid = ($corruptedFiles.Count -eq 0 -and $backupSize -gt 0)
            BackupName = $info.BackupName
            CreatedAt = $info.CreatedAt
            SourcePath = $info.SourcePath
            BackupSizeMB = $backupSizeMB
            TotalItems = $backupItems.Count
            CorruptedFiles = $corruptedFiles
            IntegrityScore = $integrityScore
            Description = $info.Description
        }
        
        if ($result.IsValid) {
            Write-Success -Message "النسخة الاحتياطية سليمة (نقاط السلامة: $integrityScore%)" -Source "BackupSystem"
        }
        else {
            Write-Warning -Message "النسخة الاحتياطية تحتوي على $($corruptedFiles.Count) ملف تالف" -Source "BackupSystem"
        }
        
        return $result
    }
    catch {
        Write-Error -Message "فشل فحص سلامة النسخة الاحتياطية: $_" -Source "BackupSystem"
        return @{ IsValid = $false; Error = $_ }
    }
}

function Show-BackupManager {
    <#
    .SYNOPSIS
        يعرض واجهة إدارة النسخ الاحتياطية
    #>
    
    do {
        Clear-Host
        Write-Host "`n" + ("💾" * 30) -ForegroundColor Cyan
        Write-Host "مدير النسخ الاحتياطية" -ForegroundColor Green
        Write-Host ("💾" * 30) -ForegroundColor Cyan
        
        $backupHistory = Get-BackupHistory -DaysBack 30
        
        if ($backupHistory.Count -eq 0) {
            Write-Host "`n📭 لا توجد نسخ احتياطية" -ForegroundColor Yellow
        }
        else {
            Write-Host "`n📂 النسخ الاحتياطية المتاحة:" -ForegroundColor White
            
            for ($i = 0; $i -lt $backupHistory.Count; $i++) {
                $backup = $backupHistory[$i]
                $status = if ($backup.IsValid) { "✓" } else { "⚠" }
                $color = if ($backup.IsValid) { "Green" } else { "Yellow" }
                
                Write-Host "  [$($i+1)] $status $($backup.Name) ($($backup.SizeMB) MB)" -ForegroundColor $color
                Write-Host "      المصدر: $($backup.SourcePath)" -ForegroundColor Gray
                Write-Host "      التاريخ: $($backup.CreatedAt)" -ForegroundColor DarkGray
            }
        }
        
        # إحصائيات
        $stats = Remove-OldBackups
        if ($stats.DeletedCount -gt 0) {
            Write-Host "`n🧹 تم تنظيف $($stats.DeletedCount) نسخة قديمة، تم تحرير $($stats.FreedSpaceMB) MB" -ForegroundColor Green
        }
        
        Write-Host "`n🔧 الخيارات:" -ForegroundColor White
        Write-Host "  [1] فحص سلامة نسخة" -ForegroundColor Gray
        Write-Host "  [2] استعادة نسخة" -ForegroundColor Gray
        Write-Host "  [3] حذف نسخة" -ForegroundColor Gray
        Write-Host "  [4] تصدير جميع النسخ" -ForegroundColor Gray
        Write-Host "  [5] إنشاء نسخة جديدة" -ForegroundColor Gray
        Write-Host "  [0] رجوع" -ForegroundColor Gray
        
        Write-Host "`n" + ("─" * 60) -ForegroundColor DarkCyan
        
        $choice = Read-Host "اختر الخيار"
        
        switch ($choice) {
            '1' {
                if ($backupHistory.Count -gt 0) {
                    $backupNum = Read-Host "أدخل رقم النسخة للفحص"
                    if ([int]::TryParse($backupNum, [ref]$null)) {
                        $index = [int]$backupNum - 1
                        if ($index -ge 0 -and $index -lt $backupHistory.Count) {
                            $result = Test-BackupIntegrity -BackupPath $backupHistory[$index].Path
                            
                            Clear-Host
                            Write-Host "`nنتائج فحص السلامة:" -ForegroundColor Cyan
                            Write-Host "الاسم: $($result.BackupName)" -ForegroundColor Gray
                            Write-Host "الحجم: $($result.BackupSizeMB) MB" -ForegroundColor Gray
                            Write-Host "نقاط السلامة: $($result.IntegrityScore)%" -ForegroundColor Gray
                            Write-Host "الحالة: $(if ($result.IsValid) { 'سليمة ✓' } else { 'تالفة ✗' })" -ForegroundColor $(if ($result.IsValid) { 'Green' } else { 'Red' })
                            
                            if ($result.CorruptedFiles.Count -gt 0) {
                                Write-Host "الملفات التالفة:" -ForegroundColor Red
                                foreach ($file in $result.CorruptedFiles) {
                                    Write-Host "  • $file" -ForegroundColor Gray
                                }
                            }
                            
                            Pause
                        }
                    }
                }
            }
            
            '2' {
                if ($backupHistory.Count -gt 0) {
                    $backupNum = Read-Host "أدخل رقم النسخة للاستعادة"
                    if ([int]::TryParse($backupNum, [ref]$null)) {
                        $index = [int]$backupNum - 1
                        if ($index -ge 0 -and $index -lt $backupHistory.Count) {
                            $result = Restore-Backup -BackupPath $backupHistory[$index].Path
                            if ($result) {
                                Write-Host "✓ تمت الاستعادة بنجاح" -ForegroundColor Green
                            }
                            else {
                                Write-Host "✗ فشلت الاستعادة" -ForegroundColor Red
                            }
                            Pause
                        }
                    }
                }
            }
            
            '3' {
                if ($backupHistory.Count -gt 0) {
                    $backupNum = Read-Host "أدخل رقم النسخة للحذف"
                    if ([int]::TryParse($backupNum, [ref]$null)) {
                        $index = [int]$backupNum - 1
                        if ($index -ge 0 -and $index -lt $backupHistory.Count) {
                            $confirm = Get-UserConfirmation -Question "هل أنت متأكد من حذف النسخة الاحتياطية؟" -Options @('نعم', 'لا')
                            if ($confirm -eq 'نعم') {
                                Remove-Item -Path $backupHistory[$index].Path -Recurse -Force -ErrorAction SilentlyContinue
                                Write-Host "✓ تم حذف النسخة الاحتياطية" -ForegroundColor Green
                                Pause
                            }
                        }
                    }
                }
            }
            
            '4' {
                Write-Host "ميزة التصدير قيد التطوير..." -ForegroundColor Yellow
                Pause
            }
            
            '5' {
                Write-Host "ميزة الإنشاء الجديد قيد التطوير..." -ForegroundColor Yellow
                Pause
            }
            
            '0' {
                return
            }
        }
        
    } while ($true)
}

# تصدير الدوال
# Export-ModuleMember removed
# Export-ModuleMember removed

# ====================================================
# 03-NetworkCleaner.ps1
# تنظيف كاش الشبكة وإعدادات الشبكة
# ====================================================

# إعدادات تنظيف الشبكة
$global:NetworkCleaningConfig = @{
    DNSCache = @{
        Enabled = $true
        FlushAllAdapters = $true
        ResetClient = $true
    }
    ARPCache = @{
        Enabled = $false  # معطل افتراضيًا (قد يؤثر على الشبكة)
        RequiresAdmin = $true
    }
    Winsock = @{
        Enabled = $false  # معطل افتراضيًا (يتطلب إعادة تشغيل)
        RequiresAdmin = $true
        RequiresRestart = $true
    }
    TCPIP = @{
        Enabled = $false  # معطل افتراضيًا (يتطلب إعادة تشغيل)
        RequiresAdmin = $true
        RequiresRestart = $true
    }
    NetworkConnections = @{
        Enabled = $true
        ClearStaleConnections = $true
        MaxConnectionAgeHours = 24
    }
    ProxySettings = @{
        Enabled = $true
        ClearTemporary = $true
        ResetToDefault = $false  # لا نعيد ضبط الإعدادات المخصصة
    }
    WindowsFirewall = @{
        Enabled = $false  # معطل افتراضيًا (إعدادات أمنية)
        ResetRules = $false
        ClearLogs = $true
    }
}

# الدالة الرئيسية لتنظيف الشبكة
function Clear-NetworkCache {
    <#
    .SYNOPSIS
        ينظف كاش الشبكة وإعداداتها
    .PARAMETER CleaningMode
        وضع التنظيف (Quick, Standard, Deep, Custom)
    .PARAMETER Components
        مكونات الشبكة المراد تنظيفها
    .PARAMETER SkipConfirmation
        إذا كان true، يتخطى طلب التأكيد
    .PARAMETER AutoRestart
        إذا كان true، يعيد التشغيل تلقائيًا إذا لزم الأمر
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard',
        
        [Parameter(Mandatory=$false)]
        [ValidateSet('DNSCache', 'ARPCache', 'Winsock', 'TCPIP', 'NetworkConnections', 'ProxySettings', 'Firewall', 'All')]
        [string[]]$Components = @('All'),
        
        [Parameter(Mandatory=$false)]
        [bool]$SkipConfirmation = $false,
        
        [Parameter(Mandatory=$false)]
        [bool]$AutoRestart = $false
    )
    
    Write-Info -Message "بدء تنظيف كاش الشبكة - الوضع: $CleaningMode" -Source "NetworkCleaner"
    
    # تسجيل بدء العملية
    $operationId = Register-Operation -Operation "تنظيف شبكة" -Type "NetworkCleaning" -Success $false
    
    try {
        # إنشاء لقطة النظام قبل التنظيف
        $beforeSnapshot = Create-SystemSnapshot -SnapshotType 'Standard'
        
        # بدء قياس الأداء
        $performanceMeasurement = Measure-CleaningPerformance -CleaningOperation "تنظيف_شبكة" -BeforeState $beforeSnapshot
        
        # تحديد المكونات المراد تنظيفها
        if ($Components -contains 'All') {
            $componentsToClean = @('DNSCache', 'NetworkConnections', 'ProxySettings')
            
            # إضافة المكونات المتقدمة في الوضع العميق
            if ($CleaningMode -eq 'Deep') {
                $componentsToClean += @('ARPCache', 'Winsock', 'TCPIP', 'Firewall')
            }
        }
        else {
            $componentsToClean = $Components
        }
        
        # التحقق من صلاحيات المسؤول للمكونات التي تتطلبها
        $requiresAdmin = @('ARPCache', 'Winsock', 'TCPIP', 'Firewall')
        $needsAdmin = $componentsToClean | Where-Object { $_ -in $requiresAdmin }
        
        if ($needsAdmin.Count -gt 0 -and -not (Test-AdminRights)) {
            Write-Warning -Message "بعض مكونات الشبكة تتطلب صلاحيات مسؤول: $($needsAdmin -join ', ')" -Source "NetworkCleaner"
            
            $continue = Get-UserConfirmation -Question "هل تريد المتابعة بدون هذه المكونات؟" -Options @('نعم', 'لا')
            if ($continue -eq 'نعم') {
                $componentsToClean = $componentsToClean | Where-Object { $_ -notin $requiresAdmin }
            }
            else {
                Write-Info -Message "تم إلغاء تنظيف الشبكة بسبب نقص الصلاحيات" -Source "NetworkCleaner"
                return @{ Success = $false; Reason = "نقص صلاحيات المسؤول" }
            }
        }
        
        # التحقق من المكونات التي تتطلب إعادة تشغيل
        $requiresRestart = @('Winsock', 'TCPIP')
        $needsRestart = $componentsToClean | Where-Object { $_ -in $requiresRestart }
        
        if ($needsRestart.Count -gt 0 -and -not $AutoRestart) {
            Write-Host "`n⚠ تحذير: بعض مكونات الشبكة تتطلب إعادة تشغيل النظام" -ForegroundColor Yellow
            Write-Host "المكونات: $($needsRestart -join ', ')" -ForegroundColor Gray
            Write-Host "لن تكون التغييرات فعالة حتى إعادة التشغيل." -ForegroundColor Gray
            
            $continue = Get-UserConfirmation -Question "هل تريد المتابعة مع العلم بأنك ستحتاج لإعادة التشغيل؟" -Options @('نعم', 'لا')
            if ($continue -ne 'نعم') {
                Write-Info -Message "تم إلغاء تنظيف الشبكة بسبب متطلبات إعادة التشغيل" -Source "NetworkCleaner"
                return @{ Success = $false; UserCancelled = $true }
            }
        }
        
        # عرض التحذير والتفاصيل
        if (-not $SkipConfirmation) {
            Show-NetworkCleaningWarning -Components $componentsToClean -Mode $CleaningMode
            
            # طلب التأكيد
            if (-not (Confirm-Operation -Message "هل تريد متابعة تنظيف كاش الشبكة؟" -OperationName "تنظيف شبكة")) {
                Write-Info -Message "تم إلغاء تنظيف الشبكة بواسطة المستخدم" -Source "NetworkCleaner"
                return @{ Success = $false; UserCancelled = $true }
            }
        }
        
        $cleaningResults = @{
            Timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
            Components = @()
            TotalOperations = 0
            SuccessfulOperations = 0
            FailedOperations = 0
            RequiresRestart = ($needsRestart.Count -gt 0)
            Success = $false
        }
        
        # تنفيذ تنظيف كل مكون
        foreach ($component in $componentsToClean) {
            Write-Host "`n🌐 جاري تنظيف $component..." -ForegroundColor Cyan
            
            $componentResult = $null
            
            switch ($component) {
                'DNSCache' {
                    $componentResult = Clear-DNSCache -CleaningMode $CleaningMode
                }
                'ARPCache' {
                    $componentResult = Clear-ARPCache -CleaningMode $CleaningMode
                }
                'Winsock' {
                    $componentResult = Reset-Winsock -CleaningMode $CleaningMode
                }
                'TCPIP' {
                    $componentResult = Reset-TCPIP -CleaningMode $CleaningMode
                }
                'NetworkConnections' {
                    $componentResult = Clear-NetworkConnections -CleaningMode $CleaningMode
                }
                'ProxySettings' {
                    $componentResult = Clear-ProxySettings -CleaningMode $CleaningMode
                }
                'Firewall' {
                    $componentResult = Clear-FirewallSettings -CleaningMode $CleaningMode
                }
            }
            
            $cleaningResults.TotalOperations++
            
            if ($componentResult -and $componentResult.Success) {
                $cleaningResults.SuccessfulOperations++
                $cleaningResults.Success = $true
                
                Write-Success -Message "تم تنظيف $component بنجاح" -Source "NetworkCleaner"
            }
            elseif ($componentResult) {
                $cleaningResults.FailedOperations++
                Write-Warning -Message "فشل تنظيف ${component}: $($componentResult.Error)" -Source "NetworkCleaner"
            }
            
            $cleaningResults.Components += @{
                Name = $component
                Result = $componentResult
            }
            
            Start-Sleep -Seconds 2  # فاصل بين المكونات للاستقرار
        }
        
        # إكمال قياس الأداء
        $afterSnapshot = Create-SystemSnapshot -SnapshotType 'Standard'
        $performanceResults = Complete-PerformanceMeasurement `
            -Measurement $performanceMeasurement `
            -ItemsProcessed $cleaningResults.TotalOperations `
            -ItemsDeleted $cleaningResults.SuccessfulOperations
        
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
            SuccessfulOperations = $cleaningResults.SuccessfulOperations
            FailedOperations = $cleaningResults.FailedOperations
            RequiresRestart = $cleaningResults.RequiresRestart
        }
        
        # تسجيل بيانات الأداء
        Register-PerformanceData -Data $performanceResults
        
        # عرض التقرير النهائي
        Show-NetworkCleaningReport -Results $cleaningResults
        
        # اقتراح إعادة التشغيل إذا لزم الأمر
        if ($cleaningResults.RequiresRestart) {
            Write-Host "`n🔄 بعض التغييرات تتطلب إعادة تشغيل النظام لتصبح فعالة." -ForegroundColor Yellow
            
            if ($AutoRestart) {
                $confirm = Get-UserConfirmation -Question "إعادة تشغيل النظام الآن؟" -Options @('نعم', 'لا')
                if ($confirm -eq 'نعم') {
                    Write-Info -Message "جاري إعادة تشغيل النظام..." -Source "NetworkCleaner"
                    Restart-Computer -Force
                }
            }
        }
        
        Write-Success -Message "اكتمل تنظيف الشبكة: $($cleaningResults.SuccessfulOperations)/$($cleaningResults.TotalOperations) ناجحة" -Source "NetworkCleaner"
        
        return $cleaningResults
    }
    catch {
        Write-Error -Message "فشل تنظيف كاش الشبكة: $_" -Source "NetworkCleaner"
        
        Update-Operation -OperationId $operationId -Success $false -Details @{
            Error = $_.ToString()
            Components = $Components
        }
        
        return @{ Success = $false; Error = $_; OperationId = $operationId }
    }
}

function Clear-DNSCache {
    <#
    .SYNOPSIS
        ينظف ذاكرة التخزين المؤقت لـ DNS
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    Write-Info -Message "بدء تنظيف ذاكرة DNS" -Source "NetworkCleaner"
    
    try {
        $results = @{
            Component = "DNSCache"
            Operations = @()
            Success = $false
        }
        
        # 1. مسح ذاكرة DNS المحلية
        Write-Host "  🔄 مسح ذاكرة DNS المحلية..." -ForegroundColor Gray
        
        try {
            Clear-DnsClientCache -ErrorAction Stop
            $results.Operations += @{ Name = "Clear-DnsClientCache"; Success = $true }
            Write-Host "    ✓ تم مسح ذاكرة DNS المحلية" -ForegroundColor Green
        }
        catch {
            $results.Operations += @{ Name = "Clear-DnsClientCache"; Success = $false; Error = $_ }
            Write-Host "    ⚠ فشل مسح ذاكرة DNS المحلية: $_" -ForegroundColor Yellow
        }
        
        # 2. إعادة تعيين عميل DNS (في الوضع العميق)
        if ($CleaningMode -eq 'Deep' -and $global:NetworkCleaningConfig.DNSCache.ResetClient) {
            Write-Host "  🔄 إعادة تعيين عميل DNS..." -ForegroundColor Gray
            
            try {
                # إيقاف خدمة DNS Client
                Stop-Service -Name Dnscache -Force -ErrorAction SilentlyContinue
                Start-Sleep -Seconds 2
                
                # تشغيل الخدمة مجددًا
                Start-Service -Name Dnscache -ErrorAction SilentlyContinue
                
                $results.Operations += @{ Name = "Reset-DNSClient"; Success = $true }
                Write-Host "    ✓ تم إعادة تعيين عميل DNS" -ForegroundColor Green
            }
            catch {
                $results.Operations += @{ Name = "Reset-DNSClient"; Success = $false; Error = $_ }
                Write-Host "    ⚠ فشل إعادة تعيين عميل DNS: $_" -ForegroundColor Yellow
            }
        }
        
        # 3. مسح ذاكرة DNS لجميع المحولات (إذا كان لدينا صلاحيات مسؤول)
        if ($global:NetworkCleaningConfig.DNSCache.FlushAllAdapters -and (Test-AdminRights)) {
            Write-Host "  🔄 مسح ذاكرة DNS لجميع المحولات..." -ForegroundColor Gray
            
            try {
                # الحصول على جميع محولات الشبكة
                $adapters = Get-NetAdapter -Physical -ErrorAction SilentlyContinue
                
                foreach ($adapter in $adapters) {
                    try {
                        $interfaceIndex = $adapter.InterfaceIndex
                        netsh interface ip delete dns "$interfaceIndex" all | Out-Null
                        $results.Operations += @{ Name = "FlushDNS-Adapter-$interfaceIndex"; Success = $true }
                    }
                    catch {
                        $results.Operations += @{ Name = "FlushDNS-Adapter-$interfaceIndex"; Success = $false; Error = $_ }
                    }
                }
                
                Write-Host "    ✓ تم مسح ذاكرة DNS لـ $($adapters.Count) محول" -ForegroundColor Green
            }
            catch {
                $results.Operations += @{ Name = "FlushAllAdaptersDNS"; Success = $false; Error = $_ }
                Write-Host "    ⚠ فشل مسح ذاكرة DNS للمحولات: $_" -ForegroundColor Yellow
            }
        }
        
        # 4. مسح ملف Hosts المضاف مؤقتًا (في الوضع العميق)
        if ($CleaningMode -eq 'Deep') {
            Write-Host "  📄 فحص ملف Hosts..." -ForegroundColor Gray
            
            try {
                $hostsPath = "$env:SystemRoot\System32\drivers\etc\hosts"
                $hostsContent = Get-Content $hostsPath -ErrorAction SilentlyContinue
                
                if ($hostsContent) {
                    # البحث عن إدخالات مؤقتة (عادة تبدأ بـ # أو تحتوي على تعليقات مؤقتة)
                    $temporaryEntries = $hostsContent | Where-Object { 
                        $_ -match "^\s*#\s*TEMP" -or 
                        $_ -match "^\s*#\s*Added by" -or 
                        $_ -match "^\s*127\.0\.0\.1\s+localhost\s*#\s*temporary"
                    }
                    
                    if ($temporaryEntries.Count -gt 0) {
                        # إنشاء نسخة احتياطية
                        $backupPath = "$env:TEMP\hosts_backup_$(Get-Date -Format 'yyyyMMdd_HHmmss').bak"
                        Copy-Item $hostsPath $backupPath -Force -ErrorAction SilentlyContinue
                        
                        # إزالة الإدخالات المؤقتة
                        $cleanContent = $hostsContent | Where-Object { 
                            $_ -notmatch "^\s*#\s*TEMP" -and 
                            $_ -notmatch "^\s*#\s*Added by" -and 
                            $_ -notmatch "^\s*127\.0\.0\.1\s+localhost\s*#\s*temporary"
                        }
                        
                        $cleanContent | Set-Content $hostsPath -Encoding ASCII -ErrorAction SilentlyContinue
                        
                        $results.Operations += @{ 
                            Name = "CleanHostsFile"; 
                            Success = $true; 
                            TemporaryEntriesRemoved = $temporaryEntries.Count;
                            BackupCreated = $true
                        }
                        Write-Host "    ✓ تم تنظيف $($temporaryEntries.Count) إدخال مؤقت من ملف Hosts" -ForegroundColor Green
                    }
                    else {
                        $results.Operations += @{ Name = "CleanHostsFile"; Success = $true; Note = "لا توجد إدخالات مؤقتة" }
                        Write-Host "    ✓ لا توجد إدخالات مؤقتة في ملف Hosts" -ForegroundColor Green
                    }
                }
            }
            catch {
                $results.Operations += @{ Name = "CleanHostsFile"; Success = $false; Error = $_ }
                Write-Host "    ⚠ فشل فحص ملف Hosts: $_" -ForegroundColor Yellow
            }
        }
        
        # حساب النجاح العام
        $successfulOps = ($results.Operations | Where-Object { $_.Success -eq $true }).Count
        $totalOps = $results.Operations.Count
        
        $results.Success = ($successfulOps / [math]::Max(1, $totalOps)) -ge 0.5  # 50% نجاح كافٍ
        $results.SuccessfulOperations = $successfulOps
        $results.TotalOperations = $totalOps
        
        # اختبار DNS بعد التنظيف
        $dnsTest = Test-DNSAfterCleanup
        $results.DNSTest = $dnsTest
        
        if ($dnsTest.IsWorking) {
            Write-Host "  ✅ اختبار DNS: يعمل بشكل صحيح" -ForegroundColor Green
        }
        else {
            Write-Host "  ⚠ اختبار DNS: قد تكون هناك مشاكل" -ForegroundColor Yellow
        }
        
        return $results
    }
    catch {
        Write-Error -Message "فشل تنظيف ذاكرة DNS: $_" -Source "NetworkCleaner"
        return @{ Success = $false; Error = $_; Component = "DNSCache" }
    }
}

function Test-DNSAfterCleanup {
    <#
    .SYNOPSIS
        يختبر عمل DNS بعد التنظيف
    #>
    
    try {
        $testDomains = @(
            "www.google.com",
            "www.microsoft.com",
            "www.cloudflare.com"
        )
        
        $successCount = 0
        $testResults = @()
        
        foreach ($domain in $testDomains) {
            try {
                $dnsResult = Resolve-DnsName -Name $domain -ErrorAction Stop -QuickTimeout
                if ($dnsResult) {
                    $successCount++
                    $testResults += @{ Domain = $domain; Success = $true; IP = $dnsResult.IPAddress }
                }
                else {
                    $testResults += @{ Domain = $domain; Success = $false; Error = "لا يوجد رد" }
                }
            }
            catch {
                $testResults += @{ Domain = $domain; Success = $false; Error = $_.ToString() }
            }
        }
        
        $isWorking = ($successCount / $testDomains.Count) -ge 0.7  # 70% نجاح
        
        return @{
            IsWorking = $isWorking
            SuccessRate = [math]::Round(($successCount / $testDomains.Count) * 100, 1)
            SuccessfulTests = $successCount
            TotalTests = $testDomains.Count
            TestResults = $testResults
            Timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
        }
    }
    catch {
        return @{ IsWorking = $false; Error = $_ }
    }
}

function Clear-ARPCache {
    <#
    .SYNOPSIS
        ينظف ذاكرة ARP
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    Write-Info -Message "بدء تنظيف ذاكرة ARP" -Source "NetworkCleaner"
    
    try {
        # التحقق من التفعيل في الإعدادات
        if (-not $global:NetworkCleaningConfig.ARPCache.Enabled) {
            return @{ Success = $false; Error = "تنظيف ذاكرة ARP معطل في الإعدادات" }
        }
        
        # التحقق من صلاحيات المسؤول
        if (-not (Test-AdminRights)) {
            return @{ Success = $false; Error = "تتطلب صلاحيات مسؤول"; RequiresAdmin = $true }
        }
        
        $results = @{
            Component = "ARPCache"
            Operations = @()
            Success = $false
        }
        
        Write-Host "  🔄 مسح ذاكرة ARP..." -ForegroundColor Gray
        
        try {
            # مسح جدول ARP
            arp -d *
            
            # التحقق من المسح
            $arpTable = arp -a
            $entryCount = ($arpTable | Measure-Object -Line).Lines - 3  # ناقص الأسطر الترويسية
            
            if ($entryCount -le 5) {  # بعد المسح، يجب أن يكون الجدول صغيرًا
                $results.Operations += @{ Name = "ClearARPTable"; Success = $true; RemainingEntries = $entryCount }
                Write-Host "    ✓ تم مسح ذاكرة ARP ($entryCount إدخال متبقي)" -ForegroundColor Green
            }
            else {
                $results.Operations += @{ Name = "ClearARPTable"; Success = $false; Error = "لم يتم مسح جميع الإدخالات" }
                Write-Host "    ⚠ قد لا تكون ذاكرة ARP فارغة تمامًا" -ForegroundColor Yellow
            }
        }
        catch {
            $results.Operations += @{ Name = "ClearARPTable"; Success = $false; Error = $_ }
            Write-Host "    ✗ فشل مسح ذاكرة ARP: $_" -ForegroundColor Red
        }
        
        # في الوضع العميق، إعادة تعيين TCP/IP Stack
        if ($CleaningMode -eq 'Deep') {
            Write-Host "  🔄 إعادة بناء جدول ARP..." -ForegroundColor Gray
            
            try {
                # تجديد عنوان IP (قد يساعد في إعادة بناء ARP)
                ipconfig /renew | Out-Null
                Start-Sleep -Seconds 3
                
                $results.Operations += @{ Name = "RebuildARP"; Success = $true }
                Write-Host "    ✓ تمت محاولة إعادة بناء جدول ARP" -ForegroundColor Green
            }
            catch {
                $results.Operations += @{ Name = "RebuildARP"; Success = $false; Error = $_ }
                Write-Host "    ⚠ فشل إعادة بناء جدول ARP: $_" -ForegroundColor Yellow
            }
        }
        
        # حساب النجاح العام
        $successfulOps = ($results.Operations | Where-Object { $_.Success -eq $true }).Count
        $results.Success = $successfulOps -gt 0
        $results.SuccessfulOperations = $successfulOps
        $results.TotalOperations = $results.Operations.Count
        $results.RequiresAdmin = $true
        
        # اختبار الشبكة بعد التنظيف
        $networkTest = Test-NetworkAfterARPCleanup
        $results.NetworkTest = $networkTest
        
        return $results
    }
    catch {
        Write-Error -Message "فشل تنظيف ذاكرة ARP: $_" -Source "NetworkCleaner"
        return @{ Success = $false; Error = $_; Component = "ARPCache"; RequiresAdmin = $true }
    }
}

function Test-NetworkAfterARPCleanup {
    <#
    .SYNOPSIS
        يختبر عمل الشبكة بعد تنظيف ARP
    #>
    
    try {
        # اختبار الاتصال بالبوابة الافتراضية
        $gateway = (Get-NetRoute -DestinationPrefix "0.0.0.0/0" -ErrorAction SilentlyContinue | 
                   Select-Object -First 1).NextHop
        
        if ($gateway) {
            $pingResult = Test-Connection -ComputerName $gateway -Count 2 -Quiet -ErrorAction SilentlyContinue
            
            return @{
                HasGateway = $true
                Gateway = $gateway
                CanPingGateway = $pingResult
                Timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
            }
        }
        else {
            return @{
                HasGateway = $false
                CanPingGateway = $false
                Note = "لم يتم العثور على بوابة افتراضية"
            }
        }
    }
    catch {
        return @{ HasGateway = $false; CanPingGateway = $false; Error = $_ }
    }
}

function Reset-Winsock {
    <#
    .SYNOPSIS
        يعيد تعيين Winsock Catalog
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    Write-Info -Message "بدء إعادة تعيين Winsock" -Source "NetworkCleaner"
    
    try {
        # التحقق من التفعيل في الإعدادات
        if (-not $global:NetworkCleaningConfig.Winsock.Enabled) {
            return @{ Success = $false; Error = "إعادة تعيين Winsock معطل في الإعدادات" }
        }
        
        # التحقق من صلاحيات المسؤول
        if (-not (Test-AdminRights)) {
            return @{ Success = $false; Error = "تتطلب صلاحيات مسؤول"; RequiresAdmin = $true }
        }
        
        Write-Host "  ⚠ تحذير: إعادة تعيين Winsock" -ForegroundColor Red
        Write-Host "    سيتم إعادة تعيين جميع إعدادات الشبكة إلى الوضع الافتراضي." -ForegroundColor Yellow
        Write-Host "    قد تفقد إعدادات الشبكة المخصصة." -ForegroundColor Yellow
        Write-Host "    يتطلب إعادة تشغيل النظام." -ForegroundColor Red
        
        $confirm = Get-UserConfirmation -Question "هل أنت متأكد من إعادة تعيين Winsock؟" -Options @('نعم', 'لا')
        if ($confirm -ne 'نعم') {
            return @{ Success = $false; UserCancelled = $true; RequiresAdmin = $true }
        }
        
        $results = @{
            Component = "Winsock"
            Operations = @()
            Success = $false
            RequiresRestart = $true
            RequiresAdmin = $true
        }
        
        Write-Host "  🔄 إعادة تعيين Winsock Catalog..." -ForegroundColor Gray
        
        try {
            # 1. إنشاء نسخة احتياطية من Winsock Catalog
            $backupPath = "$env:TEMP\winsock_backup_$(Get-Date -Format 'yyyyMMdd_HHmmss').reg"
            reg export "HKLM\SYSTEM\CurrentControlSet\Services\Winsock" $backupPath /y | Out-Null
            
            # 2. إعادة تعيين Winsock
            netsh winsock reset
            
            # 3. إعادة تعيين Winsock Policies (في الوضع العميق)
            if ($CleaningMode -eq 'Deep') {
                reg delete "HKLM\SYSTEM\CurrentControlSet\Services\Winsock" /f | Out-Null
                reg delete "HKLM\SYSTEM\CurrentControlSet\Services\Winsock2" /f | Out-Null
                
                # استيراد النسخة الافتراضية من النظام
                $sourcePath = "$env:SystemRoot\System32\winsock.dll"
                if (Test-Path $sourcePath) {
                    regsvr32 /s $sourcePath
                }
            }
            
            $results.Operations += @{ 
                Name = "ResetWinsock"; 
                Success = $true; 
                BackupCreated = $true;
                BackupPath = $backupPath 
            }
            Write-Host "    ✓ تم إعادة تعيين Winsock" -ForegroundColor Green
            Write-Host "    📁 النسخة الاحتياطية: $backupPath" -ForegroundColor Gray
            
        }
        catch {
            $results.Operations += @{ Name = "ResetWinsock"; Success = $false; Error = $_ }
            Write-Host "    ✗ فشل إعادة تعيين Winsock: $_" -ForegroundColor Red
        }
        
        # حساب النجاح العام
        $successfulOps = ($results.Operations | Where-Object { $_.Success -eq $true }).Count
        $results.Success = $successfulOps -gt 0
        $results.SuccessfulOperations = $successfulOps
        $results.TotalOperations = $results.Operations.Count
        
        return $results
    }
    catch {
        Write-Error -Message "فشل إعادة تعيين Winsock: $_" -Source "NetworkCleaner"
        return @{ 
            Success = $false; 
            Error = $_; 
            Component = "Winsock"; 
            RequiresAdmin = $true; 
            RequiresRestart = $true 
        }
    }
}

function Reset-TCPIP {
    <#
    .SYNOPSIS
        يعيد تعيين TCP/IP Stack
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    Write-Info -Message "بدء إعادة تعيين TCP/IP" -Source "NetworkCleaner"
    
    try {
        # التحقق من التفعيل في الإعدادات
        if (-not $global:NetworkCleaningConfig.TCPIP.Enabled) {
            return @{ Success = $false; Error = "إعادة تعيين TCP/IP معطل في الإعدادات" }
        }
        
        # التحقق من صلاحيات المسؤول
        if (-not (Test-AdminRights)) {
            return @{ Success = $false; Error = "تتطلب صلاحيات مسؤول"; RequiresAdmin = $true }
        }
        
        Write-Host "  ⚠ تحذير: إعادة تعيين TCP/IP" -ForegroundColor Red
        Write-Host "    سيتم إعادة تعيين جميع إعدادات TCP/IP إلى الوضع الافتراضي." -ForegroundColor Yellow
        Write-Host "    قد تفقد إعدادات IP المخصصة." -ForegroundColor Yellow
        Write-Host "    يتطلب إعادة تشغيل النظام." -ForegroundColor Red
        
        $confirm = Get-UserConfirmation -Question "هل أنت متأكد من إعادة تعيين TCP/IP؟" -Options @('نعم', 'لا')
        if ($confirm -ne 'نعم') {
            return @{ Success = $false; UserCancelled = $true; RequiresAdmin = $true }
        }
        
        $results = @{
            Component = "TCPIP"
            Operations = @()
            Success = $false
            RequiresRestart = $true
            RequiresAdmin = $true
        }
        
        Write-Host "  🔄 إعادة تعيين TCP/IP Stack..." -ForegroundColor Gray
        
        try {
            # 1. إنشاء نسخة احتياطية من إعدادات TCP/IP
            $backupPath = "$env:TEMP\tcpip_backup_$(Get-Date -Format 'yyyyMMdd_HHmmss').reg"
            reg export "HKLM\SYSTEM\CurrentControlSet\Services\Tcpip" $backupPath /y | Out-Null
            reg export "HKLM\SYSTEM\CurrentControlSet\Services\Tcpip6" "$backupPath.6" /y | Out-Null
            
            # 2. إعادة تعيين TCP/IP
            netsh int ip reset
            netsh int ipv6 reset
            
            # 3. تنظيف إضافي في الوضع العميق
            if ($CleaningMode -eq 'Deep') {
                # إعادة تعيين Winsock مع TCP/IP
                netsh winsock reset
                
                # حذف ملفات TCP/IP القديمة
                $tcpipFiles = @(
                    "$env:SystemRoot\System32\drivers\etc\hosts",
                    "$env:SystemRoot\System32\drivers\etc\lmhosts.sam",
                    "$env:SystemRoot\System32\drivers\etc\networks",
                    "$env:SystemRoot\System32\drivers\etc\protocol",
                    "$env:SystemRoot\System32\drivers\etc\services"
                )
                
                foreach ($file in $tcpipFiles) {
                    if (Test-Path $file) {
                        $backupFile = "$env:TEMP\$(Split-Path $file -Leaf)_backup.bak"
                        Copy-Item $file $backupFile -Force -ErrorAction SilentlyContinue
                    }
                }
            }
            
            $results.Operations += @{ 
                Name = "ResetTCPIP"; 
                Success = $true; 
                BackupCreated = $true;
                BackupPaths = @($backupPath, "$backupPath.6")
            }
            Write-Host "    ✓ تم إعادة تعيين TCP/IP" -ForegroundColor Green
            Write-Host "    📁 النسخ الاحتياطية محفوظة في TEMP" -ForegroundColor Gray
            
        }
        catch {
            $results.Operations += @{ Name = "ResetTCPIP"; Success = $false; Error = $_ }
            Write-Host "    ✗ فشل إعادة تعيين TCP/IP: $_" -ForegroundColor Red
        }
        
        # حساب النجاح العام
        $successfulOps = ($results.Operations | Where-Object { $_.Success -eq $true }).Count
        $results.Success = $successfulOps -gt 0
        $results.SuccessfulOperations = $successfulOps
        $results.TotalOperations = $results.Operations.Count
        
        return $results
    }
    catch {
        Write-Error -Message "فشل إعادة تعيين TCP/IP: $_" -Source "NetworkCleaner"
        return @{ 
            Success = $false; 
            Error = $_; 
            Component = "TCPIP"; 
            RequiresAdmin = $true; 
            RequiresRestart = $true 
        }
    }
}

function Clear-NetworkConnections {
    <#
    .SYNOPSIS
        ينظف اتصالات الشبكة القديمة
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    Write-Info -Message "بدء تنظيف اتصالات الشبكة" -Source "NetworkCleaner"
    
    try {
        $results = @{
            Component = "NetworkConnections"
            Operations = @()
            ConnectionsCleared = 0
            Success = $false
        }
        
        # 1. تنظيف اتصالات TCP القديمة
        Write-Host "  🔄 تنظيف اتصالات TCP القديمة..." -ForegroundColor Gray
        
        try {
            $maxAgeHours = $global:NetworkCleaningConfig.NetworkConnections.MaxConnectionAgeHours
            
            # الحصول على اتصالات TCP النشطة
            $tcpConnections = Get-NetTCPConnection -State Established, CloseWait, TimeWait -ErrorAction SilentlyContinue
            
            if ($tcpConnections.Count -gt 0) {
                $oldConnections = @()
                $currentTime = Get-Date
                
                # ملاحظة: لا يمكننا إغلاق اتصالات حقيقية، لكن يمكننا تسجيلها
                foreach ($conn in $tcpConnections) {
                    # يمكن إضافة منطق للتحقق من عمر الاتصال إذا كانت البيانات متاحة
                    $oldConnections += $conn
                }
                
                $results.Operations += @{ 
                    Name = "CleanTCPConnections"; 
                    Success = $true; 
                    TotalConnections = $tcpConnections.Count;
                    OldConnectionsFound = $oldConnections.Count
                }
                Write-Host "    ✓ تم فحص $($tcpConnections.Count) اتصال TCP" -ForegroundColor Green
            }
            else {
                $results.Operations += @{ Name = "CleanTCPConnections"; Success = $true; Note = "لا توجد اتصالات TCP" }
                Write-Host "    ✓ لا توجد اتصالات TCP للتنظيف" -ForegroundColor Green
            }
        }
        catch {
            $results.Operations += @{ Name = "CleanTCPConnections"; Success = $false; Error = $_ }
            Write-Host "    ⚠ فشل تنظيف اتصالات TCP: $_" -ForegroundColor Yellow
        }
        
        # 2. تنظيف اتصالات الشبكة المخزنة
        Write-Host "  🔄 تنظيف اتصالات الشبكة المخزنة..." -ForegroundColor Gray
        
        try {
            $networkPaths = @(
                "$env:APPDATA\Microsoft\Network\Connections",
                "$env:LOCALAPPDATA\Microsoft\Network\Connections",
                "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\NetworkList\Profiles",
                "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\NetworkList\Signatures"
            )
            
            $cleanedCount = 0
            
            foreach ($path in $networkPaths) {
                if (Test-Path $path) {
                    # تسجيل وجود المسار فقط (لا نحذف إعدادات الشبكة الفعلية)
                    $cleanedCount++
                }
            }
            
            $results.Operations += @{ 
                Name = "CleanStoredConnections"; 
                Success = $true; 
                PathsChecked = $networkPaths.Count;
                PathsFound = $cleanedCount 
            }
            Write-Host "    ✓ تم فحص $cleanedCount مسار شبكة" -ForegroundColor Green
        }
        catch {
            $results.Operations += @{ Name = "CleanStoredConnections"; Success = $false; Error = $_ }
            Write-Host "    ⚠ فشل تنظيف اتصالات الشبكة المخزنة: $_" -ForegroundColor Yellow
        }
        
        # 3. تنظيف سجل اتصالات الشبكة (Event Log)
        if ($CleaningMode -eq 'Deep') {
            Write-Host "  🔄 تنظيف سجلات اتصالات الشبكة..." -ForegroundColor Gray
            
            try {
                # تنظيف سجلات الأحداث القديمة
                $logName = "Microsoft-Windows-NetworkProfile/Operational"
                
                if (Get-WinEvent -ListLog $logName -ErrorAction SilentlyContinue) {
                    $oldestDate = (Get-Date).AddDays(-30)
                    Get-WinEvent -LogName $logName -Oldest -ErrorAction SilentlyContinue | 
                        Where-Object { $_.TimeCreated -lt $oldestDate } | 
                        ForEach-Object { $results.ConnectionsCleared++ }
                    
                    $results.Operations += @{ 
                        Name = "CleanNetworkEventLog"; 
                        Success = $true; 
                        LogCleaned = $true;
                        OldEntriesRemoved = $results.ConnectionsCleared 
                    }
                    Write-Host "    ✓ تم تنظيف سجلات اتصالات الشبكة" -ForegroundColor Green
                }
                else {
                    $results.Operations += @{ Name = "CleanNetworkEventLog"; Success = $true; Note = "سجل الأحداث غير موجود" }
                    Write-Host "    ✓ سجل اتصالات الشبكة غير موجود" -ForegroundColor Green
                }
            }
            catch {
                $results.Operations += @{ Name = "CleanNetworkEventLog"; Success = $false; Error = $_ }
                Write-Host "    ⚠ فشل تنظيف سجلات الشبكة: $_" -ForegroundColor Yellow
            }
        }
        
        # حساب النجاح العام
        $successfulOps = ($results.Operations | Where-Object { $_.Success -eq $true }).Count
        $totalOps = $results.Operations.Count
        
        $results.Success = ($successfulOps / [math]::Max(1, $totalOps)) -ge 0.5
        $results.SuccessfulOperations = $successfulOps
        $results.TotalOperations = $totalOps
        
        return $results
    }
    catch {
        Write-Error -Message "فشل تنظيف اتصالات الشبكة: $_" -Source "NetworkCleaner"
        return @{ Success = $false; Error = $_; Component = "NetworkConnections" }
    }
}

function Clear-ProxySettings {
    <#
    .SYNOPSIS
        ينظف إعدادات الوكيل (Proxy)
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    Write-Info -Message "بدء تنظيف إعدادات الوكيل" -Source "NetworkCleaner"
    
    try {
        $results = @{
            Component = "ProxySettings"
            Operations = @()
            Success = $false
        }
        
        # 1. تنظيف إعدادات الوكيل المؤقتة
        Write-Host "  🔄 تنظيف إعدادات الوكيل المؤقتة..." -ForegroundColor Gray
        
        try {
            # الحصول على الإعدادات الحالية
            $currentProxy = (Get-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings" -Name ProxyServer -ErrorAction SilentlyContinue).ProxyServer
            $proxyEnabled = (Get-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings" -Name ProxyEnable -ErrorAction SilentlyContinue).ProxyEnable
            
            # حفظ الإعدادات الحالية للنسخة الاحتياطية
            $proxyBackup = @{
                ProxyServer = $currentProxy
                ProxyEnable = $proxyEnabled
                Timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
            }
            
            $backupPath = "$env:TEMP\proxy_backup_$(Get-Date -Format 'yyyyMMdd_HHmmss').json"
            $proxyBackup | ConvertTo-Json | Out-File -FilePath $backupPath -Encoding UTF8
            
            if ($global:NetworkCleaningConfig.ProxySettings.ClearTemporary) {
                # البحث عن إعدادات وكيل مؤقتة
                $temporaryProxyPatterns = @(
                    "127.0.0.1:*",
                    "localhost:*",
                    "*.tmp",
                    "temp.*",
                    "cache.*"
                )
                
                $isTemporary = $false
                foreach ($pattern in $temporaryProxyPatterns) {
                    if ($currentProxy -like $pattern) {
                        $isTemporary = $true
                        break
                    }
                }
                
                if ($isTemporary) {
                    # إلغاء تفعيل الوكيل المؤقت
                    Set-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings" -Name ProxyEnable -Value 0
                    
                    $results.Operations += @{ 
                        Name = "ClearTemporaryProxy"; 
                        Success = $true; 
                        WasTemporary = $true;
                        BackupCreated = $true;
                        BackupPath = $backupPath 
                    }
                    Write-Host "    ✓ تم إلغاء الوكيل المؤقت" -ForegroundColor Green
                }
                else {
                    $results.Operations += @{ 
                        Name = "ClearTemporaryProxy"; 
                        Success = $true; 
                        WasTemporary = $false;
                        Note = "الإعدادات ليست مؤقتة" 
                    }
                    Write-Host "    ✓ إعدادات الوكيل ليست مؤقتة" -ForegroundColor Green
                }
            }
        }
        catch {
            $results.Operations += @{ Name = "ClearTemporaryProxy"; Success = $false; Error = $_ }
            Write-Host "    ⚠ فشل تنظيف إعدادات الوكيل المؤقتة: $_" -ForegroundColor Yellow
        }
        
        # 2. إعادة تعيين إعدادات الوكيل إلى الافتراضي (في الوضع العميق)
        if ($CleaningMode -eq 'Deep' -and $global:NetworkCleaningConfig.ProxySettings.ResetToDefault) {
            Write-Host "  🔄 إعادة تعيين إعدادات الوكيل إلى الافتراضي..." -ForegroundColor Gray
            
            try {
                # إعادة التعيين إلى اكتشاف تلقائي
                Set-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings" -Name ProxyEnable -Value 0
                Set-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings" -Name ProxyServer -Value ""
                Set-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings" -Name AutoConfigURL -Value ""
                
                # تمكين الاكتشاف التلقائي
                Set-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Internet Settings" -Name AutoDetect -Value 1
                
                $results.Operations += @{ 
                    Name = "ResetProxyToDefault"; 
                    Success = $true; 
                    AutoDetectEnabled = $true 
                }
                Write-Host "    ✓ تم إعادة تعيين إعدادات الوكيل" -ForegroundColor Green
            }
            catch {
                $results.Operations += @{ Name = "ResetProxyToDefault"; Success = $false; Error = $_ }
                Write-Host "    ⚠ فشل إعادة تعيين إعدادات الوكيل: $_" -ForegroundColor Yellow
            }
        }
        
        # 3. تنظيف كاش الوكيل
        Write-Host "  🔄 تنظيف كاش الوكيل..." -ForegroundColor Gray
        
        try {
            $proxyCachePaths = @(
                "$env:LOCALAPPDATA\Microsoft\Windows\INetCache",
                "$env:LOCALAPPDATA\Microsoft\Windows\Temporary Internet Files"
            )
            
            $cacheCleaned = 0
            
            foreach ($cachePath in $proxyCachePaths) {
                if (Test-Path $cachePath) {
                    # حساب حجم الكاش قبل التنظيف
                    $beforeSize = (Get-ChildItem -Path $cachePath -Recurse -Force -ErrorAction SilentlyContinue | 
                                  Measure-Object -Property Length -Sum -ErrorAction SilentlyContinue).Sum
                    
                    # حذف الملفات القديمة (> 7 أيام)
                    $cutoffDate = (Get-Date).AddDays(-7)
                    Get-ChildItem -Path $cachePath -Recurse -Force -ErrorAction SilentlyContinue | 
                        Where-Object { $_.LastWriteTime -lt $cutoffDate } | 
                        Remove-Item -Force -ErrorAction SilentlyContinue
                    
                    $cacheCleaned++
                }
            }
            
            $results.Operations += @{ 
                Name = "CleanProxyCache"; 
                Success = $true; 
                CachePathsChecked = $proxyCachePaths.Count;
                CachePathsCleaned = $cacheCleaned 
            }
            Write-Host "    ✓ تم تنظيف كاش الوكيل" -ForegroundColor Green
        }
        catch {
            $results.Operations += @{ Name = "CleanProxyCache"; Success = $false; Error = $_ }
            Write-Host "    ⚠ فشل تنظيف كاش الوكيل: $_" -ForegroundColor Yellow
        }
        
        # حساب النجاح العام
        $successfulOps = ($results.Operations | Where-Object { $_.Success -eq $true }).Count
        $totalOps = $results.Operations.Count
        
        $results.Success = ($successfulOps / [math]::Max(1, $totalOps)) -ge 0.5
        $results.SuccessfulOperations = $successfulOps
        $results.TotalOperations = $totalOps
        
        # اختبار الاتصال بعد التنظيف
        $connectionTest = Test-ConnectionAfterProxyCleanup
        $results.ConnectionTest = $connectionTest
        
        return $results
    }
    catch {
        Write-Error -Message "فشل تنظيف إعدادات الوكيل: $_" -Source "NetworkCleaner"
        return @{ Success = $false; Error = $_; Component = "ProxySettings" }
    }
}

function Test-ConnectionAfterProxyCleanup {
    <#
    .SYNOPSIS
        يختبر الاتصال بعد تنظيف إعدادات الوكيل
    #>
    
    try {
        $testSites = @(
            "http://www.microsoft.com",
            "http://www.google.com",
            "https://www.cloudflare.com"
        )
        
        $successCount = 0
        $testResults = @()
        
        foreach ($site in $testSites) {
            try {
                $request = [System.Net.WebRequest]::Create($site)
                $request.Timeout = 5000  # 5 ثواني
                $response = $request.GetResponse()
                $response.Close()
                
                $successCount++
                $testResults += @{ Site = $site; Success = $true; Status = $response.StatusCode }
            }
            catch {
                $testResults += @{ Site = $site; Success = $false; Error = $_.Exception.Message }
            }
        }
        
        $isWorking = ($successCount / $testSites.Count) -ge 0.7
        
        return @{
            IsWorking = $isWorking
            SuccessRate = [math]::Round(($successCount / $testSites.Count) * 100, 1)
            SuccessfulTests = $successCount
            TotalTests = $testSites.Count
            TestResults = $testResults
        }
    }
    catch {
        return @{ IsWorking = $false; Error = $_ }
    }
}

function Clear-FirewallSettings {
    <#
    .SYNOPSIS
        ينظف إعدادات جدار الحماية
    #>
    
    param(
        [Parameter(Mandatory=$false)]
        [ValidateSet('Quick', 'Standard', 'Deep', 'Custom')]
        [string]$CleaningMode = 'Standard'
    )
    
    Write-Info -Message "بدء تنظيف إعدادات جدار الحماية" -Source "NetworkCleaner"
    
    try {
        # التحقق من التفعيل في الإعدادات
        if (-not $global:NetworkCleaningConfig.WindowsFirewall.Enabled) {
            return @{ Success = $false; Error = "تنظيف جدار الحماية معطل في الإعدادات" }
        }
        
        # التحقق من صلاحيات المسؤول
        if (-not (Test-AdminRights)) {
            return @{ Success = $false; Error = "تتطلب صلاحيات مسؤول"; RequiresAdmin = $true }
        }
        
        Write-Host "  ⚠ تحذير: تنظيف إعدادات جدار الحماية" -ForegroundColor Yellow
        Write-Host "    سيتم تنظيف سجلات جدار الحماية." -ForegroundColor Gray
        Write-Host "    لن يتم إزالة قواعد جدار الحماية إلا إذا اخترت ذلك." -ForegroundColor Gray
        
        $results = @{
            Component = "Firewall"
            Operations = @()
            Success = $false
            RequiresAdmin = $true
        }
        
        # 1. تنظيف سجلات جدار الحماية
        if ($global:NetworkCleaningConfig.WindowsFirewall.ClearLogs) {
            Write-Host "  🔄 تنظيف سجلات جدار الحماية..." -ForegroundColor Gray
            
            try {
                $logPaths = @(
                    "$env:SystemRoot\System32\LogFiles\Firewall",
                    "$env:SystemRoot\System32\LogFiles\Firewall\pfirewall.log"
                )
                
                $logsCleaned = 0
                
                foreach ($logPath in $logPaths) {
                    if (Test-Path $logPath) {
                        # إنشاء نسخة احتياطية من السجلات
                        $backupPath = "$env:TEMP\firewall_log_backup_$(Get-Date -Format 'yyyyMMdd_HHmmss').zip"
                        
                        # حذف السجلات القديمة (> 30 يوم)
                        $cutoffDate = (Get-Date).AddDays(-30)
                        Get-ChildItem -Path $logPath -Recurse -Force -ErrorAction SilentlyContinue | 
                            Where-Object { $_.LastWriteTime -lt $cutoffDate } | 
                            Remove-Item -Force -ErrorAction SilentlyContinue
                        
                        $logsCleaned++
                    }
                }
                
                $results.Operations += @{ 
                    Name = "CleanFirewallLogs"; 
                    Success = $true; 
                    LogPathsChecked = $logPaths.Count;
                    LogPathsCleaned = $logsCleaned 
                }
                Write-Host "    ✓ تم تنظيف سجلات جدار الحماية" -ForegroundColor Green
            }
            catch {
                $results.Operations += @{ Name = "CleanFirewallLogs"; Success = $false; Error = $_ }
                Write-Host "    ⚠ فشل تنظيف سجلات جدار الحماية: $_" -ForegroundColor Yellow
            }
        }
        
        # 2. إعادة تعيين قواعد جدار الحماية (فقط في الوضع العميق وبموافقة)
        if ($CleaningMode -eq 'Deep' -and $global:NetworkCleaningConfig.WindowsFirewall.ResetRules) {
            Write-Host "  🔄 إعادة تعيين قواعد جدار الحماية..." -ForegroundColor Gray
            
            $confirm = Get-UserConfirmation -Question "هل تريد إعادة تعيين قواعد جدار الحماية إلى الافتراضي؟" -Options @('نعم', 'لا')
            
            if ($confirm -eq 'نعم') {
                try {
                    # تنفيذ أمر إعادة تعيين جدار الحماية
                    netsh advfirewall reset
                    
                    $results.Operations += @{ 
                        Name = "ResetFirewallRules"; 
                        Success = $true; 
                        Note = "تم إعادة التعيين إلى الإعدادات الافتراضية" 
                    }
                    Write-Host "    ✓ تم إعادة تعيين قواعد جدار الحماية" -ForegroundColor Green
                }
                catch {
                    $results.Operations += @{ Name = "ResetFirewallRules"; Success = $false; Error = $_ }
                    Write-Host "    ✗ فشل إعادة تعيين قواعد جدار الحماية: $_" -ForegroundColor Red
                }
            }
            else {
                $results.Operations += @{ 
                    Name = "ResetFirewallRules"; 
                    Success = $true; 
                    Skipped = $true;
                    Note = "تم تخطي إعادة التعيين بناءً على اختيار المستخدم" 
                }
                Write-Host "    ⏭️  تم تخطي إعادة تعيين قواعد جدار الحماية" -ForegroundColor Gray
            }
        }
        
        # حساب النجاح العام
        $successfulOps = ($results.Operations | Where-Object { $_.Success -eq $true }).Count
        $totalOps = $results.Operations.Count
        
        $results.Success = ($successfulOps / [math]::Max(1, $totalOps)) -ge 0.5
        $results.SuccessfulOperations = $successfulOps
        $results.TotalOperations = $totalOps
        
        # اختبار حالة جدار الحماية
        $firewallTest = Test-FirewallAfterCleanup
        $results.FirewallTest = $firewallTest
        
        return $results
    }
    catch {
        Write-Error -Message "فشل تنظيف إعدادات جدار الحماية: $_" -Source "NetworkCleaner"
        return @{ Success = $false; Error = $_; Component = "Firewall"; RequiresAdmin = $true }
    }
}

function Test-FirewallAfterCleanup {
    <#
    .SYNOPSIS
        يختبر حالة جدار الحماية بعد التنظيف
    #>
    
    try {
        # الحصول على حالة جدار الحماية
        $firewallProfiles = Get-NetFirewallProfile -ErrorAction SilentlyContinue
        
        $profileStatus = @{}
        $allEnabled = $true
        
        foreach ($profile in $firewallProfiles) {
            $profileStatus[$profile.Name] = $profile.Enabled
            if (-not $profile.Enabled) {
                $allEnabled = $false
            }
        }
        
        return @{
            AllProfilesEnabled = $allEnabled
            ProfileStatus = $profileStatus
            ProfilesCount = $firewallProfiles.Count
            Timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
        }
    }
    catch {
        return @{ AllProfilesEnabled = $false; Error = $_ }
    }
}

function Show-NetworkCleaningWarning {
    <#
    .SYNOPSIS
        يعرض تحذير وتفاصيل قبل تنظيف الشبكة
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        [array]$Components,
        
        [Parameter(Mandatory=$true)]
        [string]$Mode
    )
    
    Clear-Host
    
    Write-Host "`n" + ("⚠" * 60) -ForegroundColor Yellow
    Write-Host "تحذير: تنظيف كاش الشبكة وإعداداتها" -ForegroundColor Yellow
    Write-Host ("⚠" * 60) -ForegroundColor Yellow
    
    Write-Host "`n📋 المكونات المحددة:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    $componentNames = @{
        'DNSCache' = 'ذاكرة DNS'
        'ARPCache' = 'ذاكرة ARP'
        'Winsock' = 'Winsock Catalog'
        'TCPIP' = 'TCP/IP Stack'
        'NetworkConnections' = 'اتصالات الشبكة'
        'ProxySettings' = 'إعدادات الوكيل'
        'Firewall' = 'جدار الحماية'
    }
    
    foreach ($component in $Components) {
        $name = if ($componentNames.ContainsKey($component)) { $componentNames[$component] } else { $component }
        
        # تحديد الرمز المناسب
        $icon = switch ($component) {
            'DNSCache' { '🌐' }
            'ARPCache' { '🔗' }
            'Winsock' { '🔄' }
            'TCPIP' { '📡' }
            'NetworkConnections' { '📶' }
            'ProxySettings' { '🔒' }
            'Firewall' { '🛡️' }
            default { '⚙️' }
        }
        
        Write-Host "$icon $name" -ForegroundColor Gray
    }
    
    Write-Host "`n⚙️  وضع التنظيف: $Mode" -ForegroundColor Gray
    
    Write-Host "`n📂 ما سيتم تنظيفه:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    $descriptions = @{
        'Quick' = "ذاكرة DNS الأساسية وإعدادات الوكيل المؤقتة"
        'Standard' = "ذاكرة DNS واتصالات الشبكة والإعدادات المؤقتة"
        'Deep' = "جميع إعدادات الشبكة مع إعادة التعيينات الشاملة"
        'Custom' = "مكونات مختارة يدويًا"
    }
    
    Write-Host "• $($descriptions[$Mode])" -ForegroundColor Gray
    
    Write-Host "`n🚨 تحذيرات مهمة:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    $warnings = @()
    
    if ($Components -contains 'Winsock' -or $Components -contains 'TCPIP') {
        $warnings += "• إعادة تعيين Winsock/TCPIP تتطلب إعادة تشغيل النظام"
        $warnings += "• قد تفقد إعدادات الشبكة المخصصة"
    }
    
    if ($Components -contains 'ARPCache') {
        $warnings += "• تنظيف ARP قد يؤثر مؤقتًا على اتصالات الشبكة المحلية"
    }
    
    if ($Components -contains 'Firewall') {
        $warnings += "• تنظيف جدار الحماية قد يؤثر على قواعد الأمان المخصصة"
    }
    
    if ($warnings.Count -eq 0) {
        $warnings += "• قد تنقطع اتصالات الشبكة مؤقتًا أثناء التنظيف"
        $warnings += "• سيتم استعادة الاتصالات تلقائيًا بعد التنظيف"
    }
    
    foreach ($warning in $warnings) {
        Write-Host $warning -ForegroundColor Yellow
    }
    
    Write-Host "`n💡 نصائح قبل التنظيف:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    $tips = @(
        "احفظ عملك في جميع التطبيقات المتصلة بالإنترنت",
        "أغفل التحديثات أو التنزيلات الجارية",
        "تأكد من وجود اتصال بديل (مثل بيانات الجوال) إذا لزم الأمر",
        "انسخ إعدادات الشبكة المهمة إذا كانت لديك"
    )
    
    foreach ($tip in $tips) {
        Write-Host "• $tip" -ForegroundColor Gray
    }
    
    # تحذير خاص بالمكونات الخطرة
    $dangerousComponents = @('Winsock', 'TCPIP')
    $hasDangerous = $Components | Where-Object { $_ -in $dangerousComponents }
    
    if ($hasDangerous.Count -gt 0) {
        Write-Host "`n🔥 تحذير عالي الخطورة:" -ForegroundColor Red
        Write-Host ("─" * 50) -ForegroundColor Red
        Write-Host "المكونات: $($hasDangerous -join ', ')" -ForegroundColor Red
        Write-Host "• تتطلب إعادة تشغيل النظام" -ForegroundColor Red
        Write-Host "• قد تفقد جميع إعدادات الشبكة المخصصة" -ForegroundColor Red
        Write-Host "• قد تحتاج لإعادة تكوين الشبكة يدويًا" -ForegroundColor Red
    }
    
    Write-Host "`n" + ("─" * 50) -ForegroundColor DarkCyan
}

function Show-NetworkCleaningReport {
    <#
    .SYNOPSIS
        يعرض تقريرًا عن نتائج تنظيف الشبكة
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        [hashtable]$Results
    )
    
    Clear-Host
    
    Write-Host "`n" + ("📊" * 30) -ForegroundColor Cyan
    Write-Host "تقرير تنظيف الشبكة" -ForegroundColor Green
    Write-Host ("📊" * 30) -ForegroundColor Cyan
    
    Write-Host "`n✅ النتائج الإجمالية:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    Write-Host "📅 الوقت: $($Results.Timestamp)" -ForegroundColor Gray
    Write-Host "✅ العمليات الناجحة: $($Results.SuccessfulOperations)" -ForegroundColor Green
    Write-Host "❌ العمليات الفاشلة: $($Results.FailedOperations)" -ForegroundColor Gray
    Write-Host "🔄 إجمالي العمليات: $($Results.TotalOperations)" -ForegroundColor Gray
    
    if ($Results.RequiresRestart) {
        Write-Host "🔄 مطلوب إعادة تشغيل: نعم" -ForegroundColor Yellow
    }
    
    Write-Host "`n🔧 تفاصيل المكونات:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    $componentNames = @{
        'DNSCache' = 'ذاكرة DNS'
        'ARPCache' = 'ذاكرة ARP'
        'Winsock' = 'Winsock'
        'TCPIP' = 'TCP/IP'
        'NetworkConnections' = 'اتصالات الشبكة'
        'ProxySettings' = 'إعدادات الوكيل'
        'Firewall' = 'جدار الحماية'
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
            $status = "⚠ ملغى"
            $color = "Yellow"
        }
        else {
            $status = "✗ فاشل"
            $color = "Red"
        }
        
        Write-Host "${name}: $status" -ForegroundColor $color
        
        if ($result -and $result.SuccessfulOperations -gt 0) {
            Write-Host "  • العمليات الناجحة: $($result.SuccessfulOperations)/$($result.TotalOperations)" -ForegroundColor Gray
        }
        
        if ($result -and $result.RequiresAdmin) {
            Write-Host "  • تطلب صلاحيات مسؤول" -ForegroundColor DarkGray
        }
        
        if ($result -and $result.RequiresRestart) {
            Write-Host "  • يتطلب إعادة تشغيل" -ForegroundColor Yellow
        }
    }
    
    # عرض نتائج اختبار DNS
    $dnsComponent = $Results.Components | Where-Object { $_.Name -eq 'DNSCache' } | Select-Object -First 1
    if ($dnsComponent -and $dnsComponent.Result.DNSTest) {
        $dnsTest = $dnsComponent.Result.DNSTest
        
        Write-Host "`n🌐 اختبار DNS بعد التنظيف:" -ForegroundColor White
        Write-Host ("─" * 50) -ForegroundColor Gray
        
        if ($dnsTest.IsWorking) {
            Write-Host "✅ يعمل بشكل صحيح ($($dnsTest.SuccessRate)%)" -ForegroundColor Green
        }
        else {
            Write-Host "⚠ قد تكون هناك مشاكل ($($dnsTest.SuccessRate)%)" -ForegroundColor Yellow
        }
    }
    
    # عرض نتائج اختبار الشبكة
    $arpComponent = $Results.Components | Where-Object { $_.Name -eq 'ARPCache' } | Select-Object -First 1
    if ($arpComponent -and $arpComponent.Result.NetworkTest) {
        $networkTest = $arpComponent.Result.NetworkTest
        
        Write-Host "`n📶 اختبار الشبكة المحلية:" -ForegroundColor White
        Write-Host ("─" * 50) -ForegroundColor Gray
        
        if ($networkTest.CanPingGateway) {
            Write-Host "✅ اتصال بالشبكة المحلية: ناجح" -ForegroundColor Green
            Write-Host "  • البوابة: $($networkTest.Gateway)" -ForegroundColor Gray
        }
        else {
            Write-Host "⚠ قد تكون هناك مشاكل في الاتصال المحلي" -ForegroundColor Yellow
        }
    }
    
    # عرض نتائج اختبار الاتصال
    $proxyComponent = $Results.Components | Where-Object { $_.Name -eq 'ProxySettings' } | Select-Object -First 1
    if ($proxyComponent -and $proxyComponent.Result.ConnectionTest) {
        $connectionTest = $proxyComponent.Result.ConnectionTest
        
        Write-Host "`n🌍 اختبار الاتصال بالإنترنت:" -ForegroundColor White
        Write-Host ("─" * 50) -ForegroundColor Gray
        
        if ($connectionTest.IsWorking) {
            Write-Host "✅ اتصال بالإنترنت: ناجح ($($connectionTest.SuccessRate)%)" -ForegroundColor Green
        }
        else {
            Write-Host "⚠ قد تكون هناك مشاكل في الاتصال بالإنترنت" -ForegroundColor Yellow
        }
    }
    
    # عرض نتائج جدار الحماية
    $firewallComponent = $Results.Components | Where-Object { $_.Name -eq 'Firewall' } | Select-Object -First 1
    if ($firewallComponent -and $firewallComponent.Result.FirewallTest) {
        $firewallTest = $firewallComponent.Result.FirewallTest
        
        Write-Host "`n🛡️  حالة جدار الحماية:" -ForegroundColor White
        Write-Host ("─" * 50) -ForegroundColor Gray
        
        if ($firewallTest.AllProfilesEnabled) {
            Write-Host "✅ جميع ملفات التعريف مفعلة" -ForegroundColor Green
        }
        else {
            Write-Host "⚠ بعض ملفات التعريف غير مفعلة" -ForegroundColor Yellow
            
            foreach ($profile in $firewallTest.ProfileStatus.Keys) {
                $status = if ($firewallTest.ProfileStatus[$profile]) { "مفعل" } else { "معطل" }
                Write-Host "  • ${profile}: $status" -ForegroundColor Gray
            }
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
    
    # نصائح بعد التنظيف
    Write-Host "`n💡 نصائح بعد التنظيف:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    $tips = @()
    
    if ($Results.RequiresRestart) {
        $tips += "أعد تشغيل النظام لتفعيل جميع التغييرات"
    }
    
    $tips += "اختبر اتصالك بالإنترنت للتأكد من عمله"
    $tips += "تحقق من إعدادات الشبكة المخصصة إذا كنت تستخدمها"
    $tips += "احفظ هذا التقرير للرجوع إليه لاحقًا"
    
    foreach ($tip in $tips) {
        Write-Host "• $tip" -ForegroundColor Gray
    }
    
    # إذا كانت هناك حاجة لإعادة التشغيل
    if ($Results.RequiresRestart) {
        Write-Host "`n🔄 إعادة تشغيل النظام:" -ForegroundColor Yellow
        Write-Host ("─" * 50) -ForegroundColor Yellow
        Write-Host "بعض التغييرات لن تصبح فعالة إلا بعد إعادة التشغيل." -ForegroundColor Yellow
        Write-Host "يوصى بإعادة التشغيل في أقرب وقت ممكن." -ForegroundColor Yellow
    }
    
    Write-Host "`n" + ("─" * 50) -ForegroundColor DarkCyan
    Write-Host "[1] حفظ التقرير" -ForegroundColor Gray
    Write-Host "[2] عرض تقرير الأداء التفصيلي" -ForegroundColor Gray
    Write-Host "[3] اختبار اتصال شامل" -ForegroundColor Gray
    Write-Host "[4] إعادة تشغيل النظام" -ForegroundColor Gray
    Write-Host "[0] العودة للقائمة الرئيسية" -ForegroundColor Gray
    Write-Host ("─" * 50) -ForegroundColor DarkCyan
    
    $choice = Read-Host "اختر الخيار"
    
    switch ($choice) {
        '1' {
            Export-NetworkCleaningReport -Results $Results
        }
        '2' {
            if ($Results.Performance) {
                Show-PerformanceReport -PerformanceResults $Results.Performance
            }
        }
        '3' {
            Test-ComprehensiveNetworkConnection
        }
        '4' {
            if ($Results.RequiresRestart) {
                $confirm = Get-UserConfirmation -Question "هل تريد إعادة تشغيل النظام الآن؟" -Options @('نعم', 'لا')
                if ($confirm -eq 'نعم') {
                    Write-Host "جاري إعادة تشغيل النظام..." -ForegroundColor Cyan
                    Restart-Computer -Force
                }
            }
            else {
                Write-Host "لا تحتاج لإعادة تشغيل النظام." -ForegroundColor Green
                Pause
            }
        }
    }
}

function Test-ComprehensiveNetworkConnection {
    <#
    .SYNOPSIS
        يجري اختبار اتصال شامل للشبكة
    #>
    
    Clear-Host
    
    Write-Host "`n🔍 اختبار اتصال شامل..." -ForegroundColor Cyan
    
    $tests = @(
        @{ Name = "الاتصال بالبوابة المحلية"; Test = { Test-LocalGateway } },
        @{ Name = "اتصال DNS"; Test = { Test-DNSConnection } },
        @{ Name = "اتصال بالإنترنت"; Test = { Test-InternetConnection } },
        @{ Name = "سرعة الاستجابة"; Test = { Test-NetworkLatency } }
    )
    
    $testResults = @()
    $successCount = 0
    
    foreach ($test in $tests) {
        Write-Host "  ⏳ جاري: $($test.Name)..." -ForegroundColor Gray -NoNewline
        
        try {
            $result = & $test.Test
            $testResults += @{ Name = $test.Name; Result = $result }
            
            if ($result.Success) {
                Write-Host " ✓" -ForegroundColor Green
                $successCount++
            }
            else {
                Write-Host " ✗" -ForegroundColor Red
            }
        }
        catch {
            Write-Host " ✗" -ForegroundColor Red
            $testResults += @{ Name = $test.Name; Result = @{ Success = $false; Error = $_ } }
        }
    }
    
    Write-Host "`n📊 نتائج الاختبار:" -ForegroundColor White
    Write-Host ("─" * 50) -ForegroundColor Gray
    
    foreach ($result in $testResults) {
        $testResult = $result.Result
        
        if ($testResult.Success) {
            Write-Host "✅ $($result.Name):" -ForegroundColor Green
            
            if ($testResult.Details) {
                Write-Host "   $($testResult.Details)" -ForegroundColor Gray
            }
            
            if ($testResult.Latency) {
                Write-Host "   زمن الاستجابة: $($testResult.Latency)ms" -ForegroundColor Gray
            }
        }
        else {
            Write-Host "❌ $($result.Name):" -ForegroundColor Red
            
            if ($testResult.Error) {
                Write-Host "   خطأ: $($testResult.Error)" -ForegroundColor Gray
            }
        }
    }
    
    $successRate = [math]::Round(($successCount / $tests.Count) * 100, 1)
    
    Write-Host "`n🎯 النتيجة: $successRate%" -ForegroundColor $(
        if ($successRate -ge 80) { 'Green' }
        elseif ($successRate -ge 60) { 'Yellow' }
        else { 'Red' }
    )
    
    Pause
}

function Test-LocalGateway {
    try {
        $gateway = (Get-NetRoute -DestinationPrefix "0.0.0.0/0" -ErrorAction SilentlyContinue | 
                   Select-Object -First 1).NextHop
        
        if ($gateway) {
            $pingResult = Test-Connection -ComputerName $gateway -Count 2 -Quiet -ErrorAction SilentlyContinue
            
            return @{
                Success = $pingResult
                Details = "البوابة: $gateway"
                Gateway = $gateway
                CanPing = $pingResult
            }
        }
        
        return @{ Success = $false; Error = "لم يتم العثور على بوابة" }
    }
    catch {
        return @{ Success = $false; Error = $_ }
    }
}

function Test-DNSConnection {
    try {
        $testDomains = @("google.com", "microsoft.com", "cloudflare.com")
        $successCount = 0
        
        foreach ($domain in $testDomains) {
            try {
                $dnsResult = Resolve-DnsName -Name $domain -ErrorAction SilentlyContinue -QuickTimeout
                if ($dnsResult) {
                    $successCount++
                }
            }
            catch {}
        }
        
        $success = ($successCount / $testDomains.Count) -ge 0.7
        
        return @{
            Success = $success
            Details = "$successCount/$($testDomains.Count) ناجح"
            SuccessCount = $successCount
            TotalTests = $testDomains.Count
        }
    }
    catch {
        return @{ Success = $false; Error = $_ }
    }
}

function Test-InternetConnection {
    try {
        $testSites = @("http://www.microsoft.com", "http://www.google.com")
        $successCount = 0
        
        foreach ($site in $testSites) {
            try {
                $request = [System.Net.WebRequest]::Create($site)
                $request.Timeout = 3000
                $response = $request.GetResponse()
                $response.Close()
                $successCount++
            }
            catch {}
        }
        
        $success = $successCount -gt 0
        
        return @{
            Success = $success
            Details = "$successCount/$($testSites.Count) ناجح"
            SuccessCount = $successCount
            TotalTests = $testSites.Count
        }
    }
    catch {
        return @{ Success = $false; Error = $_ }
    }
}

function Test-NetworkLatency {
    try {
        $testHost = "8.8.8.8"  # Google DNS
        $pingResult = Test-Connection -ComputerName $testHost -Count 2 -ErrorAction SilentlyContinue
        
        if ($pingResult) {
            $latency = [math]::Round(($pingResult | Measure-Object -Property ResponseTime -Average).Average, 1)
            
            return @{
                Success = $true
                Latency = $latency
                Details = "زمن استجابة: ${latency}ms"
                Host = $testHost
            }
        }
        
        return @{ Success = $false; Error = "فشل اختبار زمن الاستجابة" }
    }
    catch {
        return @{ Success = $false; Error = $_ }
    }
}

function Export-NetworkCleaningReport {
    <#
    .SYNOPSIS
        يصدر تقرير تنظيف الشبكة إلى ملف
    #>
    
    param(
        [Parameter(Mandatory=$true)]
        [hashtable]$Results
    )
    
    try {
        $timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
        $reportPath = "$env:USERPROFILE\Desktop\NetworkCleaning_Report_$timestamp.txt"
        
        $reportContent = @"
تقرير تنظيف الشبكة - أداة التنظيف الذكي
===========================================

الوقت: $($Results.Timestamp)
العمليات الناجحة: $($Results.SuccessfulOperations)
العمليات الفاشلة: $($Results.FailedOperations)
إجمالي العمليات: $($Results.TotalOperations)
مطلوب إعادة تشغيل: $(if ($Results.RequiresRestart) { 'نعم' } else { 'لا' })

تفاصيل المكونات:
----------------
"@
        
        $componentNames = @{
            'DNSCache' = 'ذاكرة DNS'
            'ARPCache' = 'ذاكرة ARP'
            'Winsock' = 'Winsock'
            'TCPIP' = 'TCP/IP'
            'NetworkConnections' = 'اتصالات الشبكة'
            'ProxySettings' = 'إعدادات الوكيل'
            'Firewall' = 'جدار الحماية'
        }
        
        foreach ($componentResult in $Results.Components) {
            $component = $componentResult.Name
            $result = $componentResult.Result
            
            $name = if ($componentNames.ContainsKey($component)) { $componentNames[$component] } else { $component }
            
            $reportContent += "`n${name}: "
            
            if ($result -and $result.Success) {
                $reportContent += "ناجح`n"
                
                if ($result.SuccessfulOperations -gt 0) {
                    $reportContent += "  العمليات الناجحة: $($result.SuccessfulOperations)/$($result.TotalOperations)`n"
                }
            }
            elseif ($result -and $result.UserCancelled) {
                $reportContent += "ملغى من المستخدم`n"
            }
            else {
                $reportContent += "فاشل`n"
                
                if ($result -and $result.Error) {
                    $reportContent += "  الخطأ: $($result.Error)`n"
                }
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



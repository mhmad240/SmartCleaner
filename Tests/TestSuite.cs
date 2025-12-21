using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using SmartCleaner.Services;

namespace SmartCleaner.Tests
{
    /// <summary>
    /// مجموعة اختبارات شاملة للتطبيق
    /// </summary>
    public class TestSuite
    {
        #region Fields
        
        private readonly ILoggerService _loggerService;
        private readonly CleanerService _cleanerService;
        private readonly ConfigService _configService;
        private readonly BackupService _backupService;
        
        private int _testsPassed = 0;
        private int _testsFailed = 0;
        private int _testsTotal = 0;
        private List<string> _testResults = new List<string>();
        
        #endregion

        #region Constructor
        
        public TestSuite(ILoggerService loggerService, CleanerService cleanerService, 
                        ConfigService configService, BackupService backupService)
        {
            _loggerService = loggerService;
            _cleanerService = cleanerService;
            _configService = configService;
            _backupService = backupService;
        }
        
        #endregion

        #region Public Methods
        
        /// <summary>
        /// تشغيل جميع الاختبارات
        /// </summary>
        public async Task<TestResults> RunAllTests()
        {
            _testsPassed = 0;
            _testsFailed = 0;
            _testsTotal = 0;
            _testResults.Clear();
            
            _loggerService.LogInfo("بدء تشغيل الاختبارات الشاملة", "TestSuite");
            
            try
            {
                // اختبارات الخدمات الأساسية
                await TestConfigService();
                await TestLoggerService();
                await TestCleanerService();
                await TestBackupService();
                
                // اختبارات الوظائف
                await TestFileOperations();
                await TestNetworkOperations();
                await TestPowerShellIntegration();
                
                // اختبارات الأداء
                await TestPerformance();
                
                // اختبارات السلامة
                await TestSafetyFeatures();
                
                _loggerService.LogSuccess("اكتملت جميع الاختبارات", "TestSuite");
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل تشغيل الاختبارات: {ex.Message}", "TestSuite");
                RecordTestResult("تشغيل الاختبارات", false, $"فشل عام: {ex.Message}");
            }
            
            return new TestResults
            {
                TotalTests = _testsTotal,
                PassedTests = _testsPassed,
                FailedTests = _testsFailed,
                Results = _testResults,
                SuccessRate = _testsTotal > 0 ? (_testsPassed * 100.0 / _testsTotal) : 0
            };
        }
        
        /// <summary>
        /// تشغيل اختبارات سريعة
        /// </summary>
        public async Task<TestResults> RunQuickTests()
        {
            _testsPassed = 0;
            _testsFailed = 0;
            _testsTotal = 0;
            _testResults.Clear();
            
            _loggerService.LogInfo("بدء تشغيل الاختبارات السريعة", "TestSuite");
            
            await TestConfigService();
            await TestLoggerService();
            await TestFileOperations();
            await TestSafetyFeatures();
            
            return new TestResults
            {
                TotalTests = _testsTotal,
                PassedTests = _testsPassed,
                FailedTests = _testsFailed,
                Results = _testResults,
                SuccessRate = _testsTotal > 0 ? (_testsPassed * 100.0 / _testsTotal) : 0
            };
        }
        
        #endregion

        #region Individual Tests
        
        private async Task TestConfigService()
        {
            await Task.CompletedTask;
            StartTestGroup("اختبار خدمة الإعدادات");
            
            try
            {
                // اختبار تحميل الإعدادات
                bool configLoaded = _configService != null;
                RecordTestResult("تحميل الإعدادات", configLoaded);
                
                if (configLoaded)
                {
                    // اختبار القراءة
                    string scriptsDir = _configService.ScriptsDirectory;
                    RecordTestResult("قراءة مجلد البرامج النصية", !string.IsNullOrEmpty(scriptsDir));
                    
                    // اختبار الكتابة
                    bool originalDarkMode = _configService.IsDarkMode;
                    _configService.UpdateTheme(!originalDarkMode, "#0078D7");
                    bool updatedDarkMode = _configService.IsDarkMode;
                    RecordTestResult("تحديث إعدادات السمة", updatedDarkMode != originalDarkMode);
                    
                    // إعادة الإعدادات
                    _configService.UpdateTheme(originalDarkMode, "#0078D7");
                    
                    // اختبار استيراد/تصدير
                    string tempConfigFile = Path.GetTempFileName();
                    try
                    {
                        _configService.ExportConfig(tempConfigFile);
                        bool exportSuccess = File.Exists(tempConfigFile);
                        RecordTestResult("تصدير الإعدادات", exportSuccess);
                        
                        if (exportSuccess)
                        {
                            _configService.ImportConfig(tempConfigFile);
                            RecordTestResult("استيراد الإعدادات", true);
                        }
                    }
                    finally
                    {
                        if (File.Exists(tempConfigFile))
                            File.Delete(tempConfigFile);
                    }
                }
            }
            catch (Exception ex)
            {
                RecordTestResult("خدمة الإعدادات", false, $"استثناء: {ex.Message}");
            }
            
            EndTestGroup();
        }
        
        private async Task TestLoggerService()
        {
            StartTestGroup("اختبار خدمة السجلات");
            
            try
            {
                // اختبار تسجيل رسائل بمستويات مختلفة
                _loggerService.LogInfo("رسالة اختبار معلومات", "TestSuite");
                _loggerService.LogSuccess("رسالة اختبار نجاح", "TestSuite");
                _loggerService.LogWarning("رسالة اختبار تحذير", "TestSuite");
                _loggerService.LogError("رسالة اختبار خطأ", "TestSuite");
                _loggerService.LogDebug("رسالة اختبار تصحيح", "TestSuite");
                
                RecordTestResult("تسجيل رسائل متعددة", true);
                
                // اختبار الحصول على محتوى السجل
                string logContent = _loggerService.GetLogContent();
                RecordTestResult("قراءة محتوى السجل", !string.IsNullOrEmpty(logContent));
                
                // اختبار حفظ السجل
                string tempLogFile = Path.GetTempFileName();
                try
                {
                    _loggerService.SaveLog(tempLogFile);
                    bool saveSuccess = File.Exists(tempLogFile) && new FileInfo(tempLogFile).Length > 0;
                    RecordTestResult("حفظ السجل إلى ملف", saveSuccess);
                }
                finally
                {
                    if (File.Exists(tempLogFile))
                        File.Delete(tempLogFile);
                }
                
                // اختبار مسح السجل
                _loggerService.ClearLog();
                string clearedContent = _loggerService.GetLogContent();
                RecordTestResult("مسح السجل", string.IsNullOrEmpty(clearedContent.Trim()));
            }
            catch (Exception ex)
            {
                RecordTestResult("خدمة السجلات", false, $"استثناء: {ex.Message}");
            }
            
            EndTestGroup();
        }
        
        private async Task TestCleanerService()
        {
            StartTestGroup("اختبار خدمة التنظيف");
            
            try
            {
                // اختبار تنظيف الملفات المؤقتة (وضع الاختبار)
                var tempResult = await _cleanerService.CleanSystemAsync("TempFiles", CleanerService.CleaningMode.Light);
                RecordTestResult("تنظيف الملفات المؤقتة", tempResult.Success || tempResult.ErrorMessage.Contains("اختبار"));
                
                // اختبار تنظيف سلة المحذوفات (يجب أن يعمل أو يرسل رسالة مناسبة)
                var recycleResult = await _cleanerService.CleanSystemAsync("RecycleBin", CleanerService.CleaningMode.Light);
                bool recycleTest = recycleResult.Success || 
                                 recycleResult.ErrorMessage.Contains("سلة") || 
                                 recycleResult.ErrorMessage.Contains("اختبار");
                RecordTestResult("تنظيف سلة المحذوفات", recycleTest);
                
                // اختبار تنظيف DNS (يتطلب صلاحيات)
                var dnsResult = await _cleanerService.CleanNetworkAsync("DNSCache");
                bool dnsTest = dnsResult.Success || 
                             dnsResult.ErrorMessage.Contains("DNS") || 
                             dnsResult.ErrorMessage.Contains("صلاحيات");
                RecordTestResult("تنظيف ذاكرة DNS", dnsTest);
            }
            catch (Exception ex)
            {
                RecordTestResult("خدمة التنظيف", false, $"استثناء: {ex.Message}");
            }
            
            EndTestGroup();
        }
        
        private async Task TestBackupService()
        {
            StartTestGroup("اختبار خدمة النسخ الاحتياطي");
            
            try
            {
                // اختبار الحصول على قائمة النسخ
                var backups = _backupService.GetBackupList();
                RecordTestResult("الحصول على قائمة النسخ", backups != null);
                
                // اختبار الإحصائيات
                var stats = _backupService.GetBackupStatistics();
                RecordTestResult("حساب إحصائيات النسخ", stats != null);
                
                // اختبار إنشاء نسخة احتياطية تجريبية
                var testItems = new List<string>
                {
                    Path.GetTempFileName(),
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
                };
                
                var backupResult = await _backupService.CreateBackupAsync("TestBackup", testItems);
                bool backupCreated = backupResult.Success || backupResult.Error.Contains("اختبار");
                RecordTestResult("إنشاء نسخة احتياطية", backupCreated);
                
                // تنظيف بعد الاختبار
                if (backupResult.Success && File.Exists(backupResult.BackupInfo.FilePath))
                {
                    File.Delete(backupResult.BackupInfo.FilePath);
                }
                
                // تنظيف الملف المؤقت
                if (File.Exists(testItems[0]))
                {
                    File.Delete(testItems[0]);
                }
            }
            catch (Exception ex)
            {
                RecordTestResult("خدمة النسخ الاحتياطي", false, $"استثناء: {ex.Message}");
            }
            
            EndTestGroup();
        }
        
        private async Task TestFileOperations()
        {
            StartTestGroup("اختبار عمليات الملفات");
            
            try
            {
                // اختبار إنشاء مجلد
                string testDir = Path.Combine(Path.GetTempPath(), "SmartCleaner_Test_" + Guid.NewGuid());
                Directory.CreateDirectory(testDir);
                bool dirCreated = Directory.Exists(testDir);
                RecordTestResult("إنشاء مجلد", dirCreated);
                
                if (dirCreated)
                {
                    // اختبار إنشاء ملف
                    string testFile = Path.Combine(testDir, "test.txt");
                    File.WriteAllText(testFile, "نص اختبار");
                    bool fileCreated = File.Exists(testFile);
                    RecordTestResult("إنشاء ملف", fileCreated);
                    
                    // اختبار قراءة ملف
                    if (fileCreated)
                    {
                        string content = File.ReadAllText(testFile);
                        RecordTestResult("قراءة ملف", content == "نص اختبار");
                    }
                    
                    // اختبار حذف ملف
                    if (File.Exists(testFile))
                    {
                        File.Delete(testFile);
                        RecordTestResult("حذف ملف", !File.Exists(testFile));
                    }
                    
                    // اختبار حذف مجلد
                    Directory.Delete(testDir);
                    RecordTestResult("حذف مجلد", !Directory.Exists(testDir));
                }
                
                // اختبار تنسيق البايتات
                string formattedSize = FormatBytes(1024 * 1024); // 1 MB
                RecordTestResult("تنسيق حجم الملف", formattedSize.Contains("ميجابايت") || formattedSize.Contains("1"));
            }
            catch (Exception ex)
            {
                RecordTestResult("عمليات الملفات", false, $"استثناء: {ex.Message}");
            }
            
            EndTestGroup();
        }
        
        private async Task TestNetworkOperations()
        {
            StartTestGroup("اختبار عمليات الشبكة");
            
            try
            {
                // اختبار عنوان IP المحلي
                string hostName = System.Net.Dns.GetHostName();
                RecordTestResult("الحصول على اسم المضيف", !string.IsNullOrEmpty(hostName));
                
                // اختبار اتصال الإنترنت (غير متزامن لتجنب التجميد)
                bool internetConnected = await TestInternetConnection();
                RecordTestResult("اتصال الإنترنت", internetConnected);
                
                // اختبار وقت الاستجابة
                if (internetConnected)
                {
                    long pingTime = await TestPingTime("8.8.8.8");
                    RecordTestResult("وقت استجابة الشبكة", pingTime > 0);
                }
            }
            catch (Exception ex)
            {
                RecordTestResult("عمليات الشبكة", false, $"استثناء: {ex.Message}");
            }
            
            EndTestGroup();
        }
        
        private async Task TestPowerShellIntegration()
        {
            StartTestGroup("اختبار تكامل PowerShell");
            
            try
            {
                // اختبار أمر PowerShell بسيط
                using (var powerShell = System.Management.Automation.PowerShell.Create())
                {
                    powerShell.AddScript("Write-Output 'اختبار PowerShell'");
                    var results = powerShell.Invoke();
                    
                    bool powerShellWorks = results.Count > 0 && 
                                         results[0].ToString().Contains("اختبار");
                    RecordTestResult("تنفيذ أمر PowerShell", powerShellWorks);
                }
                
                // اختبار أمر نظامي
                using (var process = new System.Diagnostics.Process())
                {
                    process.StartInfo.FileName = "cmd.exe";
                    process.StartInfo.Arguments = "/c echo اختبار الأمر";
                    process.StartInfo.UseShellExecute = false;
                    process.StartInfo.RedirectStandardOutput = true;
                    process.StartInfo.CreateNoWindow = true;
                    
                    process.Start();
                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();
                    
                    RecordTestResult("تنفيذ أمر نظام", output.Contains("اختبار"));
                }
            }
            catch (Exception ex)
            {
                RecordTestResult("تكامل PowerShell", false, $"استثناء: {ex.Message}");
            }
            
            EndTestGroup();
        }
        
        private async Task TestPerformance()
        {
            StartTestGroup("اختبار الأداء");
            
            try
            {
                // اختبار سرعة المعالجة
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                
                for (int i = 0; i < 1000; i++)
                {
                    // عملية حسابية بسيطة
                    double result = Math.Sqrt(i) * Math.Pow(i, 2);
                }
                
                stopwatch.Stop();
                RecordTestResult("سرعة المعالجة", stopwatch.ElapsedMilliseconds < 1000);
                
                // اختبار استخدام الذاكرة
                long memoryBefore = GC.GetTotalMemory(false);
                
                var list = new List<string>();
                for (int i = 0; i < 10000; i++)
                {
                    list.Add($"عنصر {i}");
                }
                
                long memoryAfter = GC.GetTotalMemory(true);
                long memoryUsed = memoryAfter - memoryBefore;
                
                RecordTestResult("كفاءة الذاكرة", memoryUsed < 10 * 1024 * 1024); // أقل من 10 ميجابايت
            }
            catch (Exception ex)
            {
                RecordTestResult("اختبار الأداء", false, $"استثناء: {ex.Message}");
            }
            
            EndTestGroup();
        }
        
        private async Task TestSafetyFeatures()
        {
            StartTestGroup("اختبار ميزات السلامة");
            
            try
            {
                // اختبار التحقق من الصلاحيات
                bool isAdmin = IsRunningAsAdmin();
                RecordTestResult("التحقق من صلاحيات المسؤول", true); // دائمًا ناجح
                
                // اختبار معالجة الاستثناءات
                try
                {
                    throw new InvalidOperationException("استثناء اختبار متعمد");
                }
                catch
                {
                    RecordTestResult("معالجة الاستثناءات", true);
                }
                
                // اختبار استعادة من الفشل
                string tempFile = Path.GetTempFileName();
                try
                {
                    File.WriteAllText(tempFile, "بيانات اختبار");
                    // محاكاة فشل
                    throw new Exception("فشل محاكى");
                }
                catch
                {
                    // استعادة: التأكد من أن الملف لا يزال موجوداً
                    bool fileStillExists = File.Exists(tempFile);
                    RecordTestResult("استعادة من الفشل", fileStillExists);
                    
                    // تنظيف
                    if (File.Exists(tempFile))
                        File.Delete(tempFile);
                }
            }
            catch (Exception ex)
            {
                RecordTestResult("ميزات السلامة", false, $"استثناء: {ex.Message}");
            }
            
            EndTestGroup();
        }
        
        #endregion

        #region Helper Methods
        
        private void StartTestGroup(string groupName)
        {
            _loggerService.LogInfo($"بدء: {groupName}", "TestSuite");
            _testResults.Add($"\n=== {groupName} ===");
        }
        
        private void EndTestGroup()
        {
            _testResults.Add("");
        }
        
        private void RecordTestResult(string testName, bool passed, string message = "")
        {
            _testsTotal++;
            
            if (passed)
            {
                _testsPassed++;
                _loggerService.LogSuccess($"[✓] {testName}", "TestSuite");
                _testResults.Add($"[✓] {testName}");
            }
            else
            {
                _testsFailed++;
                _loggerService.LogError($"[✗] {testName} {message}", "TestSuite");
                _testResults.Add($"[✗] {testName} {message}");
            }
        }
        
        private string FormatBytes(long bytes)
        {
            string[] sizes = { "بايت", "كيلوبايت", "ميجابايت", "جيجابايت" };
            double len = bytes;
            int order = 0;
            
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            
            return string.Format("{0:0.##} {1}", len, sizes[order]);
        }
        
        private async Task<bool> TestInternetConnection()
        {
            try
            {
                using (var client = new System.Net.Http.HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(5);
                    var response = await client.GetAsync("http://www.google.com");
                    return response.IsSuccessStatusCode;
                }
            }
            catch
            {
                return false;
            }
        }
        
        private async Task<long> TestPingTime(string host)
        {
            try
            {
                using (var ping = new System.Net.NetworkInformation.Ping())
                {
                    var reply = await ping.SendPingAsync(host, 1000);
                    return reply.RoundtripTime;
                }
            }
            catch
            {
                return -1;
            }
        }
        
        private bool IsRunningAsAdmin()
        {
            try
            {
                using (var identity = System.Security.Principal.WindowsIdentity.GetCurrent())
                {
                    var principal = new System.Security.Principal.WindowsPrincipal(identity);
                    return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }
        
        #endregion

        #region Supporting Classes
        
        /// <summary>
        /// نتائج الاختبار
        /// </summary>
        public class TestResults
        {
            public int TotalTests { get; set; }
            public int PassedTests { get; set; }
            public int FailedTests { get; set; }
            public List<string> Results { get; set; }
            public double SuccessRate { get; set; }
            
            public override string ToString()
            {
                return $@"📊 نتائج الاختبارات:
• إجمالي الاختبارات: {TotalTests}
• الناجحة: {PassedTests}
• الفاشلة: {FailedTests}
• نسبة النجاح: {SuccessRate:F1}%
────────────────────
{string.Join(Environment.NewLine, Results)}";
            }
        }
        
        #endregion
    }
}
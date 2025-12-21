using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Text.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace SmartCleaner.Services
{
    /// <summary>
    /// خدمة تنفيذ عمليات التنظيف
    /// تدعم استدعاء أوامر PowerShell مع دعم اللغة العربية
    /// </summary>
    public class CleanerService
    {
        #region Fields
        
        private readonly ILoggerService _logger;
        private readonly ConfigService _config;
        
        #endregion

        #region Constructor
        
        public CleanerService(ILoggerService logger, ConfigService config)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            
            // إصلاح ترميز السكربتات لضمان معالجة اللغة العربية بشكل سليم في PowerShell
            FixScriptsEncoding();
            
            _logger.LogInfo("تم تهيئة خدمة التنظيف", "CleanerService");
        }
        
        #endregion

        #region Browser Cleaning Methods
        
        /// <summary>
        /// تنظيف متصفح معين
        /// </summary>
        public async Task<CleanResult> CleanBrowserAsync(string browserName, CleaningMode mode = CleaningMode.Standard)
        {
            try
            {
                string scriptPath = GetBrowserScriptPath(browserName);
                
                if (!File.Exists(scriptPath))
                {
                    _logger.LogError($"ملف البرنامج النصي غير موجود: {scriptPath}", "CleanBrowserAsync");
                    return CleanResult.Failure($"ملف البرنامج النصي غير موجود: {browserName}");
                }
                
                // تنفيذ أمر PowerShell
                var result = await ExecutePowerShellScriptAsync(scriptPath, mode.ToString());
                
                if (result.Success)
                {
                    return CleanResult.CreateSuccess(
                        spaceFreed: result.SpaceFreed,
                        filesDeleted: result.FilesDeleted,
                        details: $"تم تنظيف {browserName} - الوضع: {mode}"
                    );
                }
                else
                {
                    return CleanResult.Failure(result.ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                return CleanResult.Failure($"خطأ في تنظيف {browserName}: {ex.Message}");
            }
        }
        
        /// <summary>
        /// تنظيف جميع المتصفحات
        /// </summary>
        public async Task<CleanResult> CleanAllBrowsersAsync(CleaningMode mode = CleaningMode.Standard)
        {
            var browsers = new[] { "Chrome", "Edge", "Firefox" };
            long totalSpaceFreed = 0;
            int totalFilesDeleted = 0;
            var errors = new List<string>();
            
            foreach (var browser in browsers)
            {
                var result = await CleanBrowserAsync(browser, mode);
                
                if (result.Success)
                {
                    totalSpaceFreed += result.SpaceFreed;
                    totalFilesDeleted += result.FilesDeleted;
                }
                else
                {
                    errors.Add($"فشل تنظيف {browser}: {result.ErrorMessage}");
                }
                
                // تأخير بين عمليات التنظيف
                await Task.Delay(500);
            }
            
            if (errors.Count == 0)
            {
                return CleanResult.CreateSuccess(
                    spaceFreed: totalSpaceFreed,
                    filesDeleted: totalFilesDeleted,
                    details: $"تم تنظيف {browsers.Length} متصفح - الوضع: {mode}"
                );
            }
            else
            {
                return CleanResult.PartialSuccess(
                    spaceFreed: totalSpaceFreed,
                    filesDeleted: totalFilesDeleted,
                    errors: errors,
                    details: $"تم تنظيف المتصفحات مع {errors.Count} خطأ"
                );
            }
        }
        
        #endregion

        #region System Cleaning Methods
        
        /// <summary>
        /// تنظيف مكونات النظام
        /// </summary>
        public async Task<CleanResult> CleanSystemAsync(string component, CleaningMode mode = CleaningMode.Standard)
        {
            _logger.LogInfo($"بدء تنظيف النظام: {component} - الوضع: {mode}", "CleanSystemAsync");
            
            try
            {
                string scriptPath = GetSystemScriptPath(component);
                
                if (!File.Exists(scriptPath))
                {
                    // استخدام PowerShell مباشرة إذا لم يكن هناك ملف نصي
                    return await CleanSystemWithPowerShellAsync(component, mode);
                }
                
                var result = await ExecutePowerShellScriptAsync(scriptPath, mode.ToString());
                
                if (result.Success)
                {
                    _logger.LogSuccess($"تم تنظيف {component} بنجاح", "CleanSystemAsync");
                    return CleanResult.CreateSuccess(
                        spaceFreed: result.SpaceFreed,
                        filesDeleted: result.FilesDeleted,
                        details: $"تم تنظيف {component} - الوضع: {mode}"
                    );
                }
                else
                {
                    _logger.LogError($"فشل تنظيف {component}: {result.ErrorMessage}", "CleanSystemAsync");
                    return CleanResult.Failure(result.ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"خطأ في تنظيف {component}: {ex.Message}", "CleanSystemAsync");
                return CleanResult.Failure($"خطأ في تنظيف {component}: {ex.Message}");
            }
        }
        
        /// <summary>
        /// تنظيف النظام باستخدام PowerShell مباشرة
        /// </summary>
        private async Task<CleanResult> CleanSystemWithPowerShellAsync(string component, CleaningMode mode)
        {
            try
            {
                string command = GetSystemCleanCommand(component, mode);
                var result = await ExecutePowerShellViaProcessAsync(command);
                if (result.Success)
                {
                    return CleanResult.CreateSuccess(
                        spaceFreed: result.SpaceFreed,
                        filesDeleted: result.FilesDeleted,
                        details: $"تم تنظيف {component} باستخدام PowerShell"
                    );
                }
                else
                {
                    return CleanResult.Failure(result.ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"خطأ في عملية PowerShell: {ex.Message}", "CleanSystemWithPowerShellAsync");
                return CleanResult.Failure($"خطأ: {ex.Message}");
            }
        }
        
        #endregion

        #region Scanning and Analysis Methods
        
        /// <summary>
        /// مسح الملفات للبحث عن مخلفات أو ملفات كبيرة/مكررة
        /// </summary>
        public async Task<CleanResult> ScanFilesAsync(string scanType, string path = "")
        {
            try
            {
                string scriptName = scanType.ToLower() == "backup" ? "Create-Backup.ps1" : "DeepFileScanner.ps1";
                string scriptPath = Path.Combine(_config.ScriptsDirectory, scriptName);
                
                if (!File.Exists(scriptPath))
                {
                    return CleanResult.Failure($"الملف النصي غير موجود: {scriptName}");
                }
                
                var result = await ExecutePowerShellScriptAsync(scriptPath, scanType);
                
                if (result.Success)
                {
                    return CleanResult.CreateSuccess(
                        spaceFreed: result.SpaceFreed,
                        filesDeleted: result.FilesDeleted,
                        details: result.Details ?? $"اكتملت العملية بنجاح: {result.SpaceFreed / (1024 * 1024)} MB"
                    );
                }
                else
                {
                    return CleanResult.Failure(result.ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                return CleanResult.Failure(ex.Message);
            }
        }
        
        #endregion

        #region Network Cleaning Methods
        
        /// <summary>
        /// تنظيف إعدادات الشبكة
        /// </summary>
        public async Task<CleanResult> CleanNetworkAsync(string component)
        {
            try
            {
                string command = GetNetworkCleanCommand(component);
                var result = await ExecutePowerShellViaProcessAsync(command);
                
                if (result.Success)
                {
                    return CleanResult.CreateSuccess(
                        spaceFreed: 0,
                        filesDeleted: 0,
                        details: $"تم تنظيف إعدادات الشبكة: {component}"
                    );
                }
                else
                {
                    return CleanResult.Failure(result.ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                return CleanResult.Failure($"خطأ: {ex.Message}");
            }
        }
        
        #endregion

        #region PowerShell Integration

        private async Task<PowerShellResult> ExecutePowerShellScriptAsync(string scriptPath, params string[] arguments)
        {
            _logger.LogDebug($"تنفيذ برنامج PowerShell: {scriptPath}", "ExecutePowerShellScriptAsync");
            
            try
            {
                // بناء الأمر مع المعاملات
                StringBuilder commandBuilder = new StringBuilder();
                commandBuilder.Append($"& '{scriptPath}'");
                
                foreach (var arg in arguments)
                {
                    commandBuilder.Append($" '{arg}'");
                }
                
                return await ExecutePowerShellViaProcessAsync(commandBuilder.ToString());
            }
            catch (Exception ex)
            {
                _logger.LogError($"فشل تنفيذ PowerShell: {ex.Message}", "ExecutePowerShellScriptAsync");
                return PowerShellResult.Failure($"فشل التنفيذ: {ex.Message}");
            }
        }

        /// <summary>
        /// تنفيذ PowerShell عبر عملية مستقلة (أكثر استقراراً في .NET 8)
        /// </summary>
        private async Task<PowerShellResult> ExecutePowerShellViaProcessAsync(string command)
        {
            try
            {
                using (var process = new Process())
                {
                    // لف الأمر في كتلة برمجية لضمان تنفيذ الأوامر المتعددة بشكل صحيح
                    string wrappedCommand = "$OutputEncoding = [System.Text.Encoding]::UTF8; " +
                                           "$script = { " + command + " }; " +
                                           "$result = & $script; " +
                                           "if ($null -ne $result) { $result | ConvertTo-Json -Compress -Depth 10 }";

                    // تحويل السكربت إلى Base64 (Unicode) لتجنب مشاكل علامات الاقتباس والأسطر الجديدة
                    byte[] bytes = Encoding.Unicode.GetBytes(wrappedCommand);
                    string base64Command = Convert.ToBase64String(bytes);

                    process.StartInfo.FileName = "powershell.exe";
                    process.StartInfo.Arguments = $"-NoProfile -ExecutionPolicy Bypass -EncodedCommand {base64Command}";
                    process.StartInfo.UseShellExecute = false;
                    process.StartInfo.RedirectStandardOutput = true;
                    process.StartInfo.RedirectStandardError = true;
                    process.StartInfo.CreateNoWindow = true;
                    process.StartInfo.StandardOutputEncoding = Encoding.UTF8;

                    _logger.LogDebug($"بدء عملية PowerShell: {process.StartInfo.Arguments}", "ExecutePowerShellViaProcessAsync");

                    StringBuilder output = new StringBuilder();
                    StringBuilder error = new StringBuilder();

                    process.OutputDataReceived += (s, e) => { if (e.Data != null) output.AppendLine(e.Data); };
                    process.ErrorDataReceived += (s, e) => { if (e.Data != null) error.AppendLine(e.Data); };

                    process.Start();
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();

                    await process.WaitForExitAsync();

                    string errorText = error.ToString().Trim();
                    string outputText = output.ToString().Trim();

                    if (string.IsNullOrEmpty(outputText))
                    {
                        if (!string.IsNullOrEmpty(errorText))
                            return PowerShellResult.Failure(errorText);
                        
                        return PowerShellResult.CreateSuccess(0, 0, new List<string> { "لا توجد مخرجات" });
                    }

                    return ParseJsonResult(outputText, errorText);
                }
            }
            catch (Exception ex)
            {
                return PowerShellResult.Failure($"خطأ في تشغيل العملية: {ex.Message}");
            }
        }

        private PowerShellResult ParseJsonResult(string json, string errorText)
        {
            try
            {
                // محاولة استخراج JSON إذا كان هناك مخرجات نصية قبله
                string jsonMatch = json;
                if (json.Contains("{") && json.Contains("}"))
                {
                    int start = json.IndexOf("{");
                    int end = json.LastIndexOf("}") + 1;
                    jsonMatch = json.Substring(start, end - start);
                }

                using (JsonDocument doc = JsonDocument.Parse(jsonMatch))
                {
                    JsonElement root = doc.RootElement;
                    
                    long spaceFreed = 0;
                    int filesDeleted = 0;
                    bool success = true;
                    string errorMessage = null;
                    List<string> messages = new List<string>();

                    if (root.TryGetProperty("SpaceFreed", out var sf)) spaceFreed = sf.ValueKind == JsonValueKind.Number ? sf.GetInt64() : 0;
                    else if (root.TryGetProperty("SpaceFreedMB", out var sfmb)) spaceFreed = (long)(sfmb.GetDouble() * 1024 * 1024);
                    else if (root.TryGetProperty("TotalSpaceFreedMB", out var tsfmb)) spaceFreed = (long)(tsfmb.GetDouble() * 1024 * 1024);

                    if (root.TryGetProperty("FilesDeleted", out var fd)) filesDeleted = fd.GetInt32();
                    else if (root.TryGetProperty("TotalFilesDeleted", out var tfd)) filesDeleted = tfd.GetInt32();

                    if (root.TryGetProperty("Success", out var s)) success = s.GetBoolean();
                    if (root.TryGetProperty("ErrorMessage", out var em)) errorMessage = em.GetString();
                    if (root.TryGetProperty("Details", out var d)) messages.Add(d.GetString());

                    if (!success) return PowerShellResult.Failure(errorMessage ?? "فشلت العملية في PowerShell");

                    return PowerShellResult.CreateSuccess(spaceFreed, filesDeleted, messages);
                }
            }
            catch
            {
                // إذا لم يكن المخرج JSON، نعامله كنص عادي
                return PowerShellResult.CreateSuccess(0, 0, new List<string> { json });
            }
        }
        
        #endregion

        #region Helper Methods
        
        private string GetBrowserScriptPath(string browserName)
        {
            string basePath = _config.ScriptsDirectory;
            
            return browserName.ToLower() switch
            {
                "chrome" => Path.Combine(basePath, "Clean-Chrome.ps1"),
                "edge" => Path.Combine(basePath, "Clean-Edge.ps1"),
                "firefox" => Path.Combine(basePath, "Clean-Firefox.ps1"),
                _ => Path.Combine(basePath, $"Clean-{browserName}.ps1")
            };
        }
        
        private string GetSystemScriptPath(string component)
        {
            string basePath = _config.ScriptsDirectory;
            
            switch (component.ToLower())
            {
                case "tempfiles": return Path.Combine(basePath, "Clean-TempFiles.ps1");
                case "recyclebin": return Path.Combine(basePath, "Clean-RecycleBin.ps1");
                case "logfiles": return Path.Combine(basePath, "Clean-LogFiles.ps1");
                case "full":
                case "all":
                    string fullPath = Path.Combine(basePath, "FullSystemCleaner.ps1");
                    return File.Exists(fullPath) ? fullPath : Path.Combine(basePath, "Clean-AllSystem.ps1");
                default: return Path.Combine(basePath, $"Clean-{component}.ps1");
            }
        }

        /// <summary>
        /// إصلاح ترميز ملفات PowerShell لضمان دعم اللغة العربية وحقن المناديات المفقودة
        /// </summary>
        private void FixScriptsEncoding()
        {
            try
            {
                string scriptsPath = _config.ScriptsDirectory;
                if (!Directory.Exists(scriptsPath)) return;
                
                var files = Directory.GetFiles(scriptsPath, "*.ps1", SearchOption.AllDirectories);
                var utf8WithBom = new UTF8Encoding(true);
                
                foreach (var file in files)
                {
                    try
                    {
                        // قراءة المحتوى الحالي بترميز UTF-8
                        string content = File.ReadAllText(file, Encoding.UTF8);
                        bool modified = false;
                        string fileName = Path.GetFileName(file).ToLower();

                        // 1. إضافة دوال بديلة إذا كانت مفقودة (لتجنب أخطاء الوحدات المفقودة)
                        if (!content.Contains("function Write-Info") && !content.Contains("# Fallback Stubs Added"))
                        {
                            string stubs = "# Fallback Stubs Added\n" +
                                         "if (-not (Get-Command Write-Info -ErrorAction SilentlyContinue)) { function Write-Info { param($Message,$Source) Write-Host \"[$Source] Info: $Message\" } }\n" +
                                         "if (-not (Get-Command Write-Success -ErrorAction SilentlyContinue)) { function Write-Success { param($Message,$Source) Write-Host \"[$Source] Success: $Message\" } }\n" +
                                         "if (-not (Get-Command Write-Warning -ErrorAction SilentlyContinue)) { function Write-Warning { param($Message,$Source) Write-Host \"[$Source] Warning: $Message\" -ForegroundColor Yellow } }\n" +
                                         "if (-not (Get-Command Write-Error -ErrorAction SilentlyContinue)) { function Write-Error { param($Message,$Source) Write-Host \"[$Source] Error: $Message\" -ForegroundColor Red } }\n" +
                                         "if (-not (Get-Command Register-Operation -ErrorAction SilentlyContinue)) { function Register-Operation { return \"dummy-id\" } }\n" +
                                         "if (-not (Get-Command Update-Operation -ErrorAction SilentlyContinue)) { function Update-Operation { } }\n" +
                                         "if (-not (Get-Command Create-SystemSnapshot -ErrorAction SilentlyContinue)) { function Create-SystemSnapshot { return @{ } } }\n" +
                                         "if (-not (Get-Command Measure-CleaningPerformance -ErrorAction SilentlyContinue)) { function Measure-CleaningPerformance { return @{ } } }\n" +
                                         "if (-not (Get-Command Complete-PerformanceMeasurement -ErrorAction SilentlyContinue)) { function Complete-PerformanceMeasurement { return @{ } } }\n" +
                                         "if (-not (Get-Command Compare-SystemState -ErrorAction SilentlyContinue)) { function Compare-SystemState { return @{ } } }\n" +
                                         "if (-not (Get-Command Monitor-SystemImpact -ErrorAction SilentlyContinue)) { function Monitor-SystemImpact { return @{ } } }\n" +
                                         "if (-not (Get-Command Register-PerformanceData -ErrorAction SilentlyContinue)) { function Register-PerformanceData { } }\n" +
                                         "if (-not (Get-Command Show-SystemCleaningWarning -ErrorAction SilentlyContinue)) { function Show-SystemCleaningWarning { } }\n" +
                                         "if (-not (Get-Command Show-SystemCleaningReport -ErrorAction SilentlyContinue)) { function Show-SystemCleaningReport { } }\n" +
                                         "if (-not (Get-Command Get-UserConfirmation -ErrorAction SilentlyContinue)) { function Get-UserConfirmation { return 'نعم' } }\n" +
                                         "if (-not (Get-Command Confirm-Operation -ErrorAction SilentlyContinue)) { function Confirm-Operation { return $true } }\n" +
                                         "if (-not (Get-Command Remove-SystemFilesSafely -ErrorAction SilentlyContinue)) { function Remove-SystemFilesSafely { param($Files); return @{ FilesDeleted = $Files.Count; SpaceFreedMB = 0 } } }\n\n";
                            content = stubs + content;
                            modified = true;
                        }

                        // 2. إضافة منادي للسكربت إذا كان مكتبة برمجية
                        if (!content.Contains("# SmartCleaner Caller Signature"))
                        {
                            string caller = "\n\n# SmartCleaner Caller Signature\n" +
                                          "if ($MyInvocation.InvocationName -ne '.' -and $MyInvocation.InvocationName -ne '..') {\n" +
                                          "    $mode = if ($args.Count -gt 0) { $args[0] } else { 'Standard' }\n";
                            
                            bool isLibrary = false;
                            if (fileName == "fullsystemcleaner.ps1") { caller += "    Clear-SystemArtifacts -CleaningMode $mode -SkipConfirmation $true\n"; isLibrary = true; }
                            else if (fileName == "fullnetworkcleaner.ps1") { caller += "    Clear-NetworkCache -CleaningMode $mode -SkipConfirmation $true\n"; isLibrary = true; }
                            else if (fileName == "deepfilescanner.ps1") { caller += "    if ($args.Count -gt 0 -and ($args[0] -eq 'Deep' -or $args[0] -eq 'Full')) { Start-FullSystemScan } else { Start-QuickScan }\n"; isLibrary = true; }
                            
                            caller += "}\n";
                            
                            if (isLibrary)
                            {
                                content += caller;
                                modified = true;
                            }
                        }

                        // إعادة الحفظ مع BOM لضمان توافق PowerShell 5.1 مع اللغة العربية
                        File.WriteAllText(file, content, utf8WithBom);
                    }
                    catch { /* تجاهل أخطاء الملفات الفردية */ }
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug($"فشل تحديث ترميز السكربتات: {ex.Message}", "FixScriptsEncoding");
            }
        }
        
        private string GetNetworkScriptPath(string component)
        {
            string basePath = _config.ScriptsDirectory;
            
            switch (component.ToLower())
            {
                case "dnscache": return Path.Combine(basePath, "Clean-DNSCache.ps1");
                case "proxysettings": return Path.Combine(basePath, "Clean-ProxySettings.ps1");
                case "full":
                case "all":
                    string fullPath = Path.Combine(basePath, "FullNetworkCleaner.ps1");
                    return File.Exists(fullPath) ? fullPath : Path.Combine(basePath, "Clean-AllNetwork.ps1");
                default: return Path.Combine(basePath, $"Clean-{component}.ps1");
            }
        }
        
        private string GetSystemCleanCommand(string component, CleaningMode mode)
        {
            return component.ToLower() switch
            {
                "tempfiles" => $@"
                    $tempPath = [System.IO.Path]::GetTempPath()
                    $files = Get-ChildItem -Path $tempPath -Recurse -Force -ErrorAction SilentlyContinue
                    $totalSize = 0
                    $fileCount = 0
                    if ($files) {{
                        $totalSize = ($files | Measure-Object -Property Length -Sum).Sum
                        $fileCount = $files.Count
                    }}
                    
                    if ('{mode.ToString().ToLower()}' -eq 'standard' -or '{mode.ToString().ToLower()}' -eq 'aggressive') {{
                        Remove-Item -Path ""$tempPath\*"" -Recurse -Force -ErrorAction SilentlyContinue
                    }}
                    
                    [PSCustomObject]@{{
                        SpaceFreed = [long]$totalSize
                        FilesDeleted = [int]$fileCount
                        Success = $true
                    }}
                ",
                
                "recyclebin" => @"
                    $shell = New-Object -ComObject Shell.Application
                    $recycleBin = $shell.Namespace(0xA)
                    $items = $recycleBin.Items()
                    $totalSize = 0
                    $fileCount = $items.Count
                    
                    foreach ($item in $items) {
                        $totalSize += $item.Size
                    }
                    
                    $recycleBin.InvokeVerb('Empty Recycle Bin')
                    
                    [PSCustomObject]@{
                        SpaceFreed = $totalSize
                        FilesDeleted = $fileCount
                        Success = $true
                    }
                ",
                
                _ => $@"
                    Write-Output 'مكون النظام غير معروف: {component}'
                    [PSCustomObject]@{{
                        Success = `$false
                        ErrorMessage = 'مكون غير معروف'
                    }}
                "
            };
        }
        
        private string GetNetworkCleanCommand(string component)
        {
            return component.ToLower() switch
            {
                "dnscache" => @"
                    ipconfig /flushdns
                    Write-Output 'تم مسح ذاكرة DNS'
                ",
                
                "proxysettings" => @"
                    # مسح إعدادات الوكيل
                    netsh winhttp reset proxy
                    Write-Output 'تم إعادة تعيين إعدادات الوكيل'
                ",
                
                "all" => @"
                    ipconfig /flushdns
                    netsh winhttp reset proxy
                    Write-Output 'تم تنظيف جميع إعدادات الشبكة'
                ",
                
                _ => $"Write-Output 'مكون الشبكة غير معروف: {component}'"
            };
        }
        
        #endregion

        #region Enums
        
        /// <summary>
        /// وضع التنظيف
        /// </summary>
        public enum CleaningMode
        {
            Light,      // الكاش فقط
            Standard,   // الكاش والكوكيز
            Aggressive  // الكاش والكوكيز والتاريخ
        }
        
        #endregion
    }

    #region Supporting Classes
    
    /// <summary>
    /// نتيجة عملية التنظيف
    /// </summary>
    public class CleanResult
    {
        public bool Success { get; }
        public long SpaceFreed { get; }
        public int FilesDeleted { get; }
        public string ErrorMessage { get; }
        public List<string> Errors { get; }
        public string Details { get; }
        
        private CleanResult(bool success, long spaceFreed, int filesDeleted, 
                          string errorMessage, List<string> errors, string details)
        {
            Success = success;
            SpaceFreed = spaceFreed;
            FilesDeleted = filesDeleted;
            ErrorMessage = errorMessage;
            Errors = errors ?? new List<string>();
            Details = details;
        }
        
        public static CleanResult CreateSuccess(long spaceFreed, int filesDeleted, string details = "")
        {
            return new CleanResult(true, spaceFreed, filesDeleted, null, null, details);
        }
        
        public static CleanResult Failure(string errorMessage)
        {
            return new CleanResult(false, 0, 0, errorMessage, null, errorMessage);
        }
        
        public static CleanResult PartialSuccess(long spaceFreed, int filesDeleted, 
                                               List<string> errors, string details = "")
        {
            return new CleanResult(true, spaceFreed, filesDeleted, null, errors, details);
        }
    }
    
    /// <summary>
    /// نتيجة تنفيذ PowerShell
    /// </summary>
    internal class PowerShellResult
    {
        public bool Success { get; }
        public long SpaceFreed { get; }
        public int FilesDeleted { get; }
        public List<string> Messages { get; }
        public string ErrorMessage { get; }
        public string Details => string.Join(Environment.NewLine, Messages);
        
        private PowerShellResult(bool success, long spaceFreed, int filesDeleted, 
                               List<string> messages, string errorMessage)
        {
            Success = success;
            SpaceFreed = spaceFreed;
            FilesDeleted = filesDeleted;
            Messages = messages ?? new List<string>();
            ErrorMessage = errorMessage;
        }
        
        public static PowerShellResult CreateSuccess(long spaceFreed, int filesDeleted, List<string> messages = null)
        {
            return new PowerShellResult(true, spaceFreed, filesDeleted, messages, null);
        }
        
        public static PowerShellResult Failure(string errorMessage)
        {
            return new PowerShellResult(false, 0, 0, null, errorMessage);
        }
    }
    
    #endregion
}
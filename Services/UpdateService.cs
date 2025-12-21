using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Reflection;

namespace SmartCleaner.Services
{
    /// <summary>
    /// خدمة التحديثات التلقائية
    /// </summary>
    public class UpdateService
    {
        #region Fields
        
        private readonly ILoggerService _loggerService;
        private readonly ConfigService _configService;
        private readonly HttpClient _httpClient;
        
        // إعدادات التحديث
        private const string UpdateCheckUrl = "https://raw.githubusercontent.com/username/smartcleaner/main/version.json";
        private const string DownloadBaseUrl = "https://github.com/username/smartcleaner/releases/download";
        
        #endregion

        #region Constructor
        
        public UpdateService(ILoggerService loggerService, ConfigService configService)
        {
            _loggerService = loggerService ?? throw new ArgumentNullException(nameof(loggerService));
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
            
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
            
            _loggerService.LogInfo("تم تهيئة خدمة التحديثات", "UpdateService");
        }
        
        #endregion

        #region Update Checking
        
        /// <summary>
        /// التحقق من وجود تحديثات
        /// </summary>
        public async Task<UpdateCheckResult> CheckForUpdatesAsync(bool forceCheck = false)
        {
            try
            {
                // التحقق من إعداد التحديثات التلقائية
                if (!forceCheck && !_configService.General.EnableAutoUpdate)
                {
                    return UpdateCheckResult.Disabled();
                }
                
                // التحقق من آخر مرة تم فيها الفحص
                DateTime lastCheck = GetLastUpdateCheck();
                int checkIntervalDays = _configService.General.CheckForUpdatesDays;
                
                if (!forceCheck && (DateTime.Now - lastCheck).TotalDays < checkIntervalDays)
                {
                    return UpdateCheckResult.NotNeeded();
                }
                
                _loggerService.LogInfo("جاري التحقق من التحديثات...", "UpdateService");
                
                // الحصول على معلومات الإصدار الحالي
                var currentVersion = GetCurrentVersion();
                
                // الحصول على معلومات الإصدار الأخير
                var latestVersionInfo = await GetLatestVersionInfoAsync();
                
                if (latestVersionInfo == null)
                {
                    return UpdateCheckResult.Failure("فشل الحصول على معلومات التحديث");
                }
                
                // مقارنة الإصدارات
                bool updateAvailable = IsNewerVersion(latestVersionInfo.Version, currentVersion);
                
                // تحديث وقت الفحص الأخير
                UpdateLastCheckTime();
                
                if (updateAvailable)
                {
                    _loggerService.LogInfo($"تحديث متاح: {latestVersionInfo.Version}", "UpdateService");
                    
                    return UpdateCheckResult.Available(
                        currentVersion: currentVersion,
                        latestVersion: latestVersionInfo.Version,
                        releaseNotes: latestVersionInfo.ReleaseNotes,
                        downloadUrl: latestVersionInfo.DownloadUrl,
                        releaseDate: latestVersionInfo.ReleaseDate
                    );
                }
                else
                {
                    _loggerService.LogInfo("أنت تستخدم أحدث إصدار", "UpdateService");
                    return UpdateCheckResult.UpToDate(currentVersion);
                }
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل التحقق من التحديثات: {ex.Message}", "UpdateService");
                return UpdateCheckResult.Failure($"فشل التحقق: {ex.Message}");
            }
        }
        
        /// <summary>
        /// تنزيل التحديث
        /// </summary>
        public async Task<DownloadResult> DownloadUpdateAsync(string downloadUrl)
        {
            try
            {
                _loggerService.LogInfo("بدء تنزيل التحديث...", "UpdateService");
                
                string tempFilePath = Path.GetTempFileName();
                
                using (var response = await _httpClient.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead))
                {
                    response.EnsureSuccessStatusCode();
                    
                    using (var fileStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await response.Content.CopyToAsync(fileStream);
                    }
                }
                
                _loggerService.LogSuccess("تم تنزيل التحديث بنجاح", "UpdateService");
                
                return DownloadResult.CreateSuccess(tempFilePath, "تم تنزيل التحديث بنجاح");
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل تنزيل التحديث: {ex.Message}", "UpdateService");
                return DownloadResult.Failure($"فشل التنزيل: {ex.Message}");
            }
        }
        
        /// <summary>
        /// تثبيت التحديث
        /// </summary>
        public UpdateResult InstallUpdate(string updateFilePath)
        {
            try
            {
                _loggerService.LogInfo("بدء تثبيت التحديث...", "UpdateService");
                
                if (!File.Exists(updateFilePath))
                {
                    return UpdateResult.Failure("ملف التحديث غير موجود");
                }
                
                // في الإصدار الحقيقي، هنا سيتم:
                // 1. التحقق من توقيع الملف
                // 2. استخراج الملفات
                // 3. استبدال الملفات القديمة
                // 4. إعادة تشغيل التطبيق
                
                string installerScript = CreateInstallerScript(updateFilePath);
                string scriptPath = Path.Combine(Path.GetTempPath(), "SmartCleaner_Update.ps1");
                
                File.WriteAllText(scriptPath, installerScript, System.Text.Encoding.UTF8);
                
                // تشغيل برنامج التثبيت
                Process.Start(new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-ExecutionPolicy Bypass -File \"{scriptPath}\"",
                    Verb = "runas", // تشغيل كمسؤول
                    UseShellExecute = true
                });
                
                _loggerService.LogInfo("تم بدء عملية التثبيت، سيتم إعادة تشغيل التطبيق", "UpdateService");
                
                return UpdateResult.CreateSuccess("تم بدء عملية التثبيت");
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل تثبيت التحديث: {ex.Message}", "UpdateService");
                return UpdateResult.Failure($"فشل التثبيت: {ex.Message}");
            }
        }
        
        #endregion

        #region Helper Methods
        
        /// <summary>
        /// الحصول على الإصدار الحالي
        /// </summary>
        private string GetCurrentVersion()
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            return $"{version.Major}.{version.Minor}.{version.Build}";
        }
        
        /// <summary>
        /// الحصول على وقت الفحص الأخير
        /// </summary>
        private DateTime GetLastUpdateCheck()
        {
            string checkFile = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SmartCleaner",
                "last_update_check.txt"
            );
            
            if (File.Exists(checkFile))
            {
                string content = File.ReadAllText(checkFile);
                if (DateTime.TryParse(content, out DateTime lastCheck))
                {
                    return lastCheck;
                }
            }
            
            return DateTime.MinValue;
        }
        
        /// <summary>
        /// تحديث وقت الفحص الأخير
        /// </summary>
        private void UpdateLastCheckTime()
        {
            string checkFile = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SmartCleaner",
                "last_update_check.txt"
            );
            
            string directory = Path.GetDirectoryName(checkFile);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            
            File.WriteAllText(checkFile, DateTime.Now.ToString("o"));
        }
        
        /// <summary>
        /// الحصول على معلومات الإصدار الأخير
        /// </summary>
        private async Task<VersionInfo> GetLatestVersionInfoAsync()
        {
            try
            {
                // في الإصدار الحقيقي، هنا سيتم جلب معلومات الإصدار من الخادم
                // هذا كود تجريبي فقط
                
                await Task.Delay(500); // محاكاة اتصال بالشبكة
                
                return new VersionInfo
                {
                    Version = "1.1.0",
                    ReleaseDate = DateTime.Now.AddDays(-7),
                    ReleaseNotes = "إصدار جديد مع تحسينات في الأداء وإصلاحات للأخطاء",
                    DownloadUrl = $"{DownloadBaseUrl}/v1.1.0/SmartCleaner_1.1.0.zip",
                    MinimumVersion = "1.0.0"
                };
            }
            catch
            {
                return null;
            }
        }
        
        /// <summary>
        /// التحقق إذا كان الإصدار جديداً
        /// </summary>
        private bool IsNewerVersion(string newVersion, string currentVersion)
        {
            try
            {
                var newVersionParts = newVersion.Split('.');
                var currentVersionParts = currentVersion.Split('.');
                
                for (int i = 0; i < Math.Min(newVersionParts.Length, currentVersionParts.Length); i++)
                {
                    int newPart = int.Parse(newVersionParts[i]);
                    int currentPart = int.Parse(currentVersionParts[i]);
                    
                    if (newPart > currentPart)
                        return true;
                    if (newPart < currentPart)
                        return false;
                }
                
                return newVersionParts.Length > currentVersionParts.Length;
            }
            catch
            {
                return false;
            }
        }
        
        /// <summary>
        /// إنشاء برنامج تثبيت PowerShell
        /// </summary>
        private string CreateInstallerScript(string updateFilePath)
        {
            return $@"
# برنامج تثبيت تحديث Smart Cleaner
Write-Host 'جاري تثبيت تحديث Smart Cleaner...' -ForegroundColor Cyan

# الانتظار حتى إغلاق التطبيق
Start-Sleep -Seconds 3

# استخراج التحديث
$extractPath = [System.IO.Path]::Combine([System.IO.Path]::GetTempPath(), 'SmartCleaner_Update')
if (Test-Path $extractPath) {{ Remove-Item $extractPath -Recurse -Force }}

Write-Host 'جاري استخراج الملفات...' -ForegroundColor Yellow
Expand-Archive -Path '{updateFilePath}' -DestinationPath $extractPath -Force

# نسخ الملفات الجديدة
$appPath = '{AppDomain.CurrentDomain.BaseDirectory}'
$updateFiles = Get-ChildItem -Path $extractPath -Recurse -File

foreach ($file in $updateFiles) {{
    $relativePath = $file.FullName.Substring($extractPath.Length + 1)
    $destinationPath = Join-Path $appPath $relativePath
    
    # التأكد من وجود المجلد الهدف
    $destinationDir = Split-Path $destinationPath -Parent
    if (-not (Test-Path $destinationDir)) {{
        New-Item -ItemType Directory -Path $destinationDir -Force | Out-Null
    }}
    
    # نسخ الملف
    Copy-Item $file.FullName $destinationPath -Force
    Write-Host ""تم تحديث: $relativePath"" -ForegroundColor Green
}}

# تنظيف الملفات المؤقتة
Remove-Item $extractPath -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item '{updateFilePath}' -Force -ErrorAction SilentlyContinue

Write-Host 'تم التثبيت بنجاح!' -ForegroundColor Green
Write-Host 'جاري إعادة تشغيل التطبيق...' -ForegroundColor Cyan

# إعادة تشغيل التطبيق
Start-Process (Join-Path $appPath 'SmartCleaner.exe')
";
        }
        
        #endregion

        #region Supporting Classes
        
        /// <summary>
        /// معلومات الإصدار
        /// </summary>
        public class VersionInfo
        {
            public string Version { get; set; }
            public DateTime ReleaseDate { get; set; }
            public string ReleaseNotes { get; set; }
            public string DownloadUrl { get; set; }
            public string MinimumVersion { get; set; }
        }
        
        /// <summary>
        /// نتيجة التحقق من التحديثات
        /// </summary>
        public class UpdateCheckResult
        {
            public bool Success { get; }
            public bool UpdateAvailable { get; }
            public string CurrentVersion { get; }
            public string LatestVersion { get; }
            public string ReleaseNotes { get; }
            public string DownloadUrl { get; }
            public DateTime? ReleaseDate { get; }
            public string Error { get; }
            public bool AutoUpdateDisabled { get; }
            
            private UpdateCheckResult(bool success, bool updateAvailable, string currentVersion, 
                                     string latestVersion, string releaseNotes, string downloadUrl, 
                                     DateTime? releaseDate, string error, bool autoUpdateDisabled)
            {
                Success = success;
                UpdateAvailable = updateAvailable;
                CurrentVersion = currentVersion;
                LatestVersion = latestVersion;
                ReleaseNotes = releaseNotes;
                DownloadUrl = downloadUrl;
                ReleaseDate = releaseDate;
                Error = error;
                AutoUpdateDisabled = autoUpdateDisabled;
            }
            
            public static UpdateCheckResult Available(string currentVersion, string latestVersion, 
                                                     string releaseNotes, string downloadUrl, DateTime? releaseDate)
            {
                return new UpdateCheckResult(true, true, currentVersion, latestVersion, 
                    releaseNotes, downloadUrl, releaseDate, null, false);
            }
            
            public static UpdateCheckResult UpToDate(string currentVersion)
            {
                return new UpdateCheckResult(true, false, currentVersion, currentVersion, 
                    null, null, null, null, false);
            }
            
            public static UpdateCheckResult Disabled()
            {
                return new UpdateCheckResult(true, false, null, null, null, null, null, null, true);
            }
            
            public static UpdateCheckResult NotNeeded()
            {
                return new UpdateCheckResult(true, false, null, null, null, null, null, null, false);
            }
            
            public static UpdateCheckResult Failure(string error)
            {
                return new UpdateCheckResult(false, false, null, null, null, null, null, error, false);
            }
        }
        
        /// <summary>
        /// نتيجة التنزيل
        /// </summary>
        public class DownloadResult
        {
            public bool Success { get; }
            public string FilePath { get; }
            public string Message { get; }
            public string Error { get; }
            
            private DownloadResult(bool success, string filePath, string message, string error)
            {
                Success = success;
                FilePath = filePath;
                Message = message;
                Error = error;
            }
            
            public static DownloadResult CreateSuccess(string filePath, string message = "")
            {
                return new DownloadResult(true, filePath, message, null);
            }
            
            public static DownloadResult Failure(string error)
            {
                return new DownloadResult(false, null, null, error);
            }
        }
        
        /// <summary>
        /// نتيجة التثبيت
        /// </summary>
        public class UpdateResult
        {
            public bool Success { get; }
            public string Message { get; }
            public string Error { get; }
            
            private UpdateResult(bool success, string message, string error)
            {
                Success = success;
                Message = message;
                Error = error;
            }
            
            public static UpdateResult CreateSuccess(string message = "")
            {
                return new UpdateResult(true, message, null);
            }
            
            public static UpdateResult Failure(string error)
            {
                return new UpdateResult(false, null, error);
            }
        }
        
        #endregion
    }
}
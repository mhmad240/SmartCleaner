using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;

namespace SmartCleaner.Services
{
    /// <summary>
    /// خدمة النسخ الاحتياطي
    /// </summary>
    public class BackupService
    {
        #region Fields
        
        private readonly ILoggerService _loggerService;
        private readonly ConfigService _configService;
        
        #endregion

        #region Constructor
        
        public BackupService(ILoggerService loggerService, ConfigService configService)
        {
            _loggerService = loggerService ?? throw new ArgumentNullException(nameof(loggerService));
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
            
            InitializeBackupDirectory();
        }
        
        #endregion

        #region Initialization
        
        /// <summary>
        /// تهيئة مجلد النسخ الاحتياطي
        /// </summary>
        private void InitializeBackupDirectory()
        {
            try
            {
                string backupDir = _configService.Cleaning.BackupLocation;
                
                if (!Directory.Exists(backupDir))
                {
                    Directory.CreateDirectory(backupDir);
                    _loggerService.LogInfo($"تم إنشاء مجلد النسخ الاحتياطي: {backupDir}", "BackupService");
                }
                
                // تنظيف النسخ القديمة
                CleanupOldBackups();
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل تهيئة مجلد النسخ الاحتياطي: {ex.Message}", "BackupService");
                throw;
            }
        }
        
        #endregion

        #region Backup Operations
        
        /// <summary>
        /// إنشاء نسخة احتياطية
        /// </summary>
        public async Task<BackupResult> CreateBackupAsync(string backupName, List<string> itemsToBackup)
        {
            try
            {
                _loggerService.LogInfo($"بدء إنشاء النسخة الاحتياطية: {backupName}", "BackupService");
                
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string backupFileName = $"{backupName}_{timestamp}.zip";
                string backupPath = Path.Combine(_configService.Cleaning.BackupLocation, backupFileName);
                
                // إنشاء النسخة الاحتياطية
                using (var zipArchive = ZipFile.Open(backupPath, ZipArchiveMode.Create))
                {
                    foreach (var item in itemsToBackup)
                    {
                        if (File.Exists(item))
                        {
                            await BackupFileAsync(zipArchive, item);
                        }
                        else if (Directory.Exists(item))
                        {
                            await BackupDirectoryAsync(zipArchive, item);
                        }
                    }
                }
                
                var backupInfo = new BackupInfo
                {
                    Name = backupName,
                    FilePath = backupPath,
                    Size = new FileInfo(backupPath).Length,
                    Created = DateTime.Now,
                    ItemsCount = itemsToBackup.Count
                };
                
                _loggerService.LogSuccess($"تم إنشاء النسخة الاحتياطية: {backupName}", "BackupService");
                
                return BackupResult.CreateSuccess(backupInfo, $"تم إنشاء النسخة الاحتياطية: {backupName}");
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل إنشاء النسخة الاحتياطية: {ex.Message}", "BackupService");
                return BackupResult.Failure($"فشل إنشاء النسخة الاحتياطية: {ex.Message}");
            }
        }
        
        /// <summary>
        /// نسخ ملف احتياطي
        /// </summary>
        private async Task BackupFileAsync(ZipArchive zipArchive, string filePath)
        {
            try
            {
                string entryName = Path.GetFileName(filePath);
                zipArchive.CreateEntryFromFile(filePath, entryName, CompressionLevel.Optimal);
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _loggerService.LogWarning($"فشل نسخ الملف {filePath}: {ex.Message}", "BackupService");
            }
        }
        
        /// <summary>
        /// نسخ مجلد احتياطي
        /// </summary>
        private async Task BackupDirectoryAsync(ZipArchive zipArchive, string directoryPath)
        {
            try
            {
                var files = Directory.GetFiles(directoryPath, "*", SearchOption.AllDirectories);
                
                foreach (var file in files)
                {
                    string relativePath = GetRelativePath(directoryPath, file);
                    zipArchive.CreateEntryFromFile(file, relativePath, CompressionLevel.Optimal);
                }
                
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _loggerService.LogWarning($"فشل نسخ المجلد {directoryPath}: {ex.Message}", "BackupService");
            }
        }
        
        /// <summary>
        /// استعادة نسخة احتياطية
        /// </summary>
        public async Task<BackupResult> RestoreBackupAsync(string backupPath, string restoreLocation)
        {
            await Task.CompletedTask;
            try
            {
                _loggerService.LogInfo($"بدء استعادة النسخة الاحتياطية: {backupPath}", "BackupService");
                
                if (!File.Exists(backupPath))
                {
                    return BackupResult.Failure("ملف النسخة الاحتياطية غير موجود");
                }
                
                // إنشاء مجلد الاستعادة إذا لم يكن موجوداً
                if (!Directory.Exists(restoreLocation))
                {
                    Directory.CreateDirectory(restoreLocation);
                }
                
                // استخراج الملفات
                ZipFile.ExtractToDirectory(backupPath, restoreLocation, true);
                
                _loggerService.LogSuccess($"تم استعادة النسخة الاحتياطية إلى: {restoreLocation}", "BackupService");
                
                return BackupResult.CreateSuccess($"تم استعادة النسخة الاحتياطية بنجاح");
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل استعادة النسخة الاحتياطية: {ex.Message}", "BackupService");
                return BackupResult.Failure($"فشل الاستعادة: {ex.Message}");
            }
        }
        
        /// <summary>
        /// حذف نسخة احتياطية
        /// </summary>
        public BackupResult DeleteBackup(string backupPath)
        {
            try
            {
                if (!File.Exists(backupPath))
                {
                    return BackupResult.Failure("ملف النسخة الاحتياطية غير موجود");
                }
                
                File.Delete(backupPath);
                _loggerService.LogInfo($"تم حذف النسخة الاحتياطية: {backupPath}", "BackupService");
                
                return BackupResult.CreateSuccess("تم حذف النسخة الاحتياطية بنجاح");
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل حذف النسخة الاحتياطية: {ex.Message}", "BackupService");
                return BackupResult.Failure($"فشل الحذف: {ex.Message}");
            }
        }
        
        #endregion

        #region Backup Management
        
        /// <summary>
        /// الحصول على قائمة النسخ الاحتياطية
        /// </summary>
        public List<BackupInfo> GetBackupList()
        {
            var backups = new List<BackupInfo>();
            
            try
            {
                string backupDir = _configService.Cleaning.BackupLocation;
                
                if (!Directory.Exists(backupDir))
                    return backups;
                
                var backupFiles = Directory.GetFiles(backupDir, "*.zip")
                    .OrderByDescending(f => new FileInfo(f).CreationTime);
                
                int id = 1;
                foreach (var file in backupFiles)
                {
                    var fileInfo = new FileInfo(file);
                    var backupName = Path.GetFileNameWithoutExtension(file);
                    
                    // استخراج اسم النسخة من اسم الملف
                    int underscoreIndex = backupName.LastIndexOf('_');
                    string name = underscoreIndex > 0 ? backupName.Substring(0, underscoreIndex) : backupName;
                    
                    backups.Add(new BackupInfo
                    {
                        Id = id++,
                        Name = name,
                        FilePath = file,
                        Size = fileInfo.Length,
                        Created = fileInfo.CreationTime
                    });
                }
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل الحصول على قائمة النسخ الاحتياطية: {ex.Message}", "BackupService");
            }
            
            return backups;
        }
        
        /// <summary>
        /// تنظيف النسخ القديمة
        /// </summary>
        public void CleanupOldBackups()
        {
            try
            {
                int keepDays = _configService.Cleaning.KeepBackupDays;
                DateTime cutoffDate = DateTime.Now.AddDays(-keepDays);
                string backupDir = _configService.Cleaning.BackupLocation;
                
                if (!Directory.Exists(backupDir))
                    return;
                
                var oldBackups = Directory.GetFiles(backupDir, "*.zip")
                    .Where(f => new FileInfo(f).CreationTime < cutoffDate);
                
                int deletedCount = 0;
                foreach (var backup in oldBackups)
                {
                    try
                    {
                        File.Delete(backup);
                        deletedCount++;
                    }
                    catch
                    {
                        // تجاهل الأخطاء في الحذف
                    }
                }
                
                if (deletedCount > 0)
                {
                    _loggerService.LogInfo($"تم حذف {deletedCount} نسخة احتياطية قديمة", "BackupService");
                }
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل تنظيف النسخ القديمة: {ex.Message}", "BackupService");
            }
        }
        
        /// <summary>
        /// الحصول على معلومات استخدام النسخ الاحتياطية
        /// </summary>
        public BackupStatistics GetBackupStatistics()
        {
            try
            {
                string backupDir = _configService.Cleaning.BackupLocation;
                
                if (!Directory.Exists(backupDir))
                {
                    return new BackupStatistics
                    {
                        TotalBackups = 0,
                        TotalSize = 0,
                        OldestBackup = null,
                        NewestBackup = null
                    };
                }
                
                var backupFiles = Directory.GetFiles(backupDir, "*.zip");
                long totalSize = backupFiles.Sum(f => new FileInfo(f).Length);
                var creationTimes = backupFiles.Select(f => new FileInfo(f).CreationTime).ToList();
                
                return new BackupStatistics
                {
                    TotalBackups = backupFiles.Length,
                    TotalSize = totalSize,
                    OldestBackup = creationTimes.Any() ? creationTimes.Min() : (DateTime?)null,
                    NewestBackup = creationTimes.Any() ? creationTimes.Max() : (DateTime?)null,
                    BackupLocation = backupDir
                };
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل حساب إحصائيات النسخ الاحتياطية: {ex.Message}", "BackupService");
                return new BackupStatistics { Error = ex.Message };
            }
        }
        
        #endregion

        #region Helper Methods
        
        private string GetRelativePath(string rootPath, string fullPath)
        {
            Uri rootUri = new Uri(rootPath.EndsWith(Path.DirectorySeparatorChar.ToString()) 
                ? rootPath 
                : rootPath + Path.DirectorySeparatorChar);
            Uri fullUri = new Uri(fullPath);
            
            return Uri.UnescapeDataString(rootUri.MakeRelativeUri(fullUri).ToString()
                .Replace('/', Path.DirectorySeparatorChar));
        }
        
        #endregion

        #region Supporting Classes
        
        /// <summary>
        /// معلومات النسخة الاحتياطية
        /// </summary>
        public class BackupInfo
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string FilePath { get; set; }
            public long Size { get; set; }
            public DateTime Created { get; set; }
            public int ItemsCount { get; set; }
        }
        
        /// <summary>
        /// نتيجة عملية النسخ الاحتياطي
        /// </summary>
        public class BackupResult
        {
            public bool Success { get; }
            public BackupInfo BackupInfo { get; }
            public string Message { get; }
            public string Error { get; }
            
            private BackupResult(bool success, BackupInfo backupInfo, string message, string error)
            {
                Success = success;
                BackupInfo = backupInfo;
                Message = message;
                Error = error;
            }
            
            public static BackupResult CreateSuccess(BackupInfo backupInfo, string message = "")
            {
                return new BackupResult(true, backupInfo, message, null);
            }
            
            public static BackupResult CreateSuccess(string message)
            {
                return new BackupResult(true, null, message, null);
            }
            
            public static BackupResult Failure(string error)
            {
                return new BackupResult(false, null, null, error);
            }
        }
        
        /// <summary>
        /// إحصائيات النسخ الاحتياطية
        /// </summary>
        public class BackupStatistics
        {
            public int TotalBackups { get; set; }
            public long TotalSize { get; set; }
            public DateTime? OldestBackup { get; set; }
            public DateTime? NewestBackup { get; set; }
            public string BackupLocation { get; set; }
            public string Error { get; set; }
        }
        
        #endregion
    }
}
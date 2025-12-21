using System;
using System.IO;
using Microsoft.Win32;

namespace SmartCleaner.Utils
{
    /// <summary>
    /// مدير بدء التشغيل التلقائي
    /// </summary>
    public class StartupManager
    {
        #region Fields
        
        private readonly string _appName = "SmartCleaner";
        private readonly string _appPath;
        private readonly string _startupRegistryPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        
        #endregion

        #region Constructor
        
        public StartupManager()
        {
            _appPath = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
        }
        
        #endregion

        #region Startup Management
        
        /// <summary>
        /// التحقق إذا كان التطبيق مضافاً لبدء التشغيل
        /// </summary>
        public bool IsInStartup()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(_startupRegistryPath, false))
                {
                    return key?.GetValue(_appName) != null;
                }
            }
            catch
            {
                return false;
            }
        }
        
        /// <summary>
        /// إضافة التطبيق لبدء التشغيل
        /// </summary>
        public bool AddToStartup(string arguments = "")
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(_startupRegistryPath, true))
                {
                    string value = $"\"{_appPath}\"";
                    
                    if (!string.IsNullOrEmpty(arguments))
                    {
                        value += $" {arguments}";
                    }
                    
                    key?.SetValue(_appName, value);
                    return true;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"فشل إضافة لبدء التشغيل: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// إزالة التطبيق من بدء التشغيل
        /// </summary>
        public bool RemoveFromStartup()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(_startupRegistryPath, true))
                {
                    key?.DeleteValue(_appName, false);
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }
        
        /// <summary>
        /// إنشاء اختصار في مجلد بدء التشغيل
        /// </summary>
        public bool CreateStartupShortcut(string shortcutName = null, string arguments = "")
        {
            try
            {
                string startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                // استخدام WScript.Shell لإنشاء الاختصار عبر dynamic لتجنب المراجع المفقودة
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null)
                {
                    System.Diagnostics.Debug.WriteLine("WScript.Shell not found");
                    return false;
                }

                dynamic shell = Activator.CreateInstance(shellType);
                string shortcutPath = Path.Combine(startupFolder, $"{shortcutName ?? _appName}.lnk");
                
                dynamic shortcut = shell.CreateShortcut(shortcutPath);
                
                shortcut.TargetPath = _appPath;
                shortcut.WorkingDirectory = Path.GetDirectoryName(_appPath);
                
                if (!string.IsNullOrEmpty(arguments))
                {
                    shortcut.Arguments = arguments;
                }
                
                shortcut.Description = "Smart Cleaner - أداة التنظيف الذكي";
                shortcut.Save();
                
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"فشل إنشاء الاختصار: {ex.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// حذف اختصار بدء التشغيل
        /// </summary>
        public bool DeleteStartupShortcut(string shortcutName = null)
        {
            try
            {
                string startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                string shortcutPath = Path.Combine(startupFolder, $"{shortcutName ?? _appName}.lnk");
                
                if (File.Exists(shortcutPath))
                {
                    File.Delete(shortcutPath);
                    return true;
                }
                
                return false;
            }
            catch
            {
                return false;
            }
        }
        
        #endregion

        #region Startup Tasks
        
        /// <summary>
        /// تنفيذ مهام بدء التشغيل
        /// </summary>
        public void ExecuteStartupTasks(bool autoCleanEnabled)
        {
            try
            {
                // تسجيل بدء التشغيل
                LogStartup();
                
                // التحقق من التحديثات إذا كانت مفعلة
                CheckForUpdatesOnStartup();
                
                // التنظيف التلقائي إذا كان مفعلاً
                if (autoCleanEnabled)
                {
                    PerformAutoClean();
                }
                
                // التحقق من سلامة الملفات
                CheckFileIntegrity();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"خطأ في مهام بدء التشغيل: {ex.Message}");
            }
        }
        
        private void LogStartup()
        {
            string logFile = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SmartCleaner",
                "startup_log.txt"
            );
            
            string logDirectory = Path.GetDirectoryName(logFile);
            if (!Directory.Exists(logDirectory))
            {
                Directory.CreateDirectory(logDirectory);
            }
            
            File.AppendAllText(logFile, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] تم بدء التشغيل{Environment.NewLine}");
        }
        
        private void CheckForUpdatesOnStartup()
        {
            // هذه الوظيفة ستستدعي خدمة التحديثات
            // يتم تنفيذها في خيط منفصل لتجنب تأخير بدء التشغيل
        }
        
        private void PerformAutoClean()
        {
            // هذه الوظيفة ستستدعي خدمة التنظيف
            // يتم تنفيذها في خيط منفصل
        }
        
        private void CheckFileIntegrity()
        {
            // التحقق من سلامة الملفات المهمة
            string[] importantFiles = {
                "SmartCleaner.exe",
                "config.json",
                "Scripts\\Clean-Chrome.ps1",
                "Scripts\\Clean-Edge.ps1"
            };
            
            foreach (var file in importantFiles)
            {
                string fullPath = Path.Combine(Path.GetDirectoryName(_appPath), file);
                if (!File.Exists(fullPath))
                {
                    System.Diagnostics.Debug.WriteLine($"ملف مفقود: {file}");
                }
            }
        }
        
        #endregion
    }
}
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmartCleaner.Services
{
    /// <summary>
    /// خدمة إدارة الإعدادات مع دعم اللغة العربية
    /// </summary>
    public class ConfigService
    {
        #region Fields
        
        private readonly string _configFilePath;
        private AppConfig _config;
        private readonly JsonSerializerOptions _jsonOptions;
        
        #endregion

        #region Constructor
        
        public ConfigService(string configFilePath = null)
        {
            _configFilePath = configFilePath ?? GetDefaultConfigPath();
            _jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping // دعم Unicode للعربية
            };
            
            LoadConfig();
        }
        
        #endregion

        #region Properties
        
        /// <summary>
        /// مجلد البرامج النصية
        /// </summary>
        public string ScriptsDirectory => _config.ScriptsDirectory;
        
        /// <summary>
        /// مجلد السجلات
        /// </summary>
        public string LogsDirectory => _config.LogsDirectory;
        
        /// <summary>
        /// مجلد التقارير
        /// </summary>
        public string ReportsDirectory => _config.ReportsDirectory;
        
        /// <summary>
        /// الوضع الداكن مفعل
        /// </summary>
        public bool IsDarkMode => _config.ThemeSettings.IsDarkMode;
        
        /// <summary>
        /// لون السمة الأساسي
        /// </summary>
        public string PrimaryColor => _config.ThemeSettings.PrimaryColor;
        
        /// <summary>
        /// إعدادات التنظيف
        /// </summary>
        public CleaningSettings Cleaning => _config.CleaningSettings;
        
        /// <summary>
        /// الإعدادات العامة
        /// </summary>
        public GeneralSettings General => _config.GeneralSettings;
        
        #endregion

        #region Configuration Management
        
        /// <summary>
        /// تحميل الإعدادات من الملف
        /// </summary>
        private void LoadConfig()
        {
            try
            {
                if (File.Exists(_configFilePath))
                {
                    string json = File.ReadAllText(_configFilePath, System.Text.Encoding.UTF8);
                    _config = JsonSerializer.Deserialize<AppConfig>(json, _jsonOptions);
                }
                else
                {
                    // إنشاء إعدادات افتراضية
                    _config = CreateDefaultConfig();
                    SaveConfig();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"فشل تحميل الإعدادات: {ex.Message}");
                _config = CreateDefaultConfig();
            }
        }
        
        /// <summary>
        /// حفظ الإعدادات إلى الملف
        /// </summary>
        public void SaveConfig()
        {
            try
            {
                string directory = Path.GetDirectoryName(_configFilePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                
                string json = JsonSerializer.Serialize(_config, _jsonOptions);
                File.WriteAllText(_configFilePath, json, System.Text.Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"فشل حفظ الإعدادات: {ex.Message}");
            }
        }
        
        /// <summary>
        /// إنشاء إعدادات افتراضية
        /// </summary>
        private AppConfig CreateDefaultConfig()
        {
            return new AppConfig
            {
                ScriptsDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Scripts"),
                LogsDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SmartCleaner", "Logs"),
                ReportsDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SmartCleaner", "Reports"),
                
                ThemeSettings = new ThemeConfig
                {
                    IsDarkMode = false,
                    PrimaryColor = "#0078D7",
                    SecondaryColor = "#0063B1",
                    BackgroundColor = "#FFFFFF",
                    TextColor = "#323232",
                    FontName = "Segoe UI",
                    FontSize = 10
                },
                
                CleaningSettings = new CleaningSettings
                {
                    DefaultMode = "Standard",
                    EnableBackup = true,
                    BackupLocation = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SmartCleaner", "Backups"),
                    KeepBackupDays = 30,
                    EnableNotifications = true,
                    AutoCleanOnStartup = false,
                    CleanupComponents = new Dictionary<string, bool>
                    {
                        ["Browsers"] = true,
                        ["TempFiles"] = true,
                        ["RecycleBin"] = false,
                        ["LogFiles"] = true,
                        ["DNSCache"] = true
                    }
                },
                
                GeneralSettings = new GeneralSettings
                {
                    Language = "ar-SA",
                    FirstRun = true,
                    EnableAutoUpdate = true,
                    CheckForUpdatesDays = 7,
                    EnableStatistics = true,
                    EnableTelemetry = false,
                    MaxLogSizeMB = 50,
                    LogRetentionDays = 7
                },
                
                NetworkSettings = new NetworkSettings
                {
                    ProxyEnabled = false,
                    ProxyAddress = "",
                    ProxyPort = 0,
                    UseSystemProxy = true
                }
            };
        }
        
        /// <summary>
        /// الحصول على المسار الافتراضي للإعدادات
        /// </summary>
        private string GetDefaultConfigPath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "SmartCleaner", "config.json");
        }
        
        #endregion

        #region Public Methods
        
        /// <summary>
        /// تحديث إعدادات السمة
        /// </summary>
        public void UpdateTheme(bool isDarkMode, string primaryColor = null)
        {
            _config.ThemeSettings.IsDarkMode = isDarkMode;
            
            if (!string.IsNullOrEmpty(primaryColor))
            {
                _config.ThemeSettings.PrimaryColor = primaryColor;
            }
            
            SaveConfig();
        }
        
        /// <summary>
        /// تحديث إعدادات التنظيف
        /// </summary>
        public void UpdateCleaningSetting(string component, bool enabled)
        {
            if (_config.CleaningSettings.CleanupComponents.ContainsKey(component))
            {
                _config.CleaningSettings.CleanupComponents[component] = enabled;
                SaveConfig();
            }
        }
        
        /// <summary>
        /// تحديث الإعدادات العامة
        /// </summary>
        public void UpdateGeneralSetting(string key, object value)
        {
            var properties = typeof(GeneralSettings).GetProperties();
            foreach (var prop in properties)
            {
                if (prop.Name.Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        prop.SetValue(_config.GeneralSettings, Convert.ChangeType(value, prop.PropertyType));
                        SaveConfig();
                        break;
                    }
                    catch
                    {
                        // تجاهل الأخطاء في التحويل
                    }
                }
            }
        }
        
        /// <summary>
        /// إعادة تعيين الإعدادات إلى الافتراضية
        /// </summary>
        public void ResetToDefaults()
        {
            _config = CreateDefaultConfig();
            SaveConfig();
        }
        
        /// <summary>
        /// تصدير الإعدادات إلى ملف
        /// </summary>
        public void ExportConfig(string filePath)
        {
            try
            {
                string json = JsonSerializer.Serialize(_config, _jsonOptions);
                File.WriteAllText(filePath, json, System.Text.Encoding.UTF8);
            }
            catch (Exception ex)
            {
                throw new Exception($"فشل تصدير الإعدادات: {ex.Message}");
            }
        }
        
        /// <summary>
        /// استيراد الإعدادات من ملف
        /// </summary>
        public void ImportConfig(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                    throw new FileNotFoundException("ملف الإعدادات غير موجود");
                
                string json = File.ReadAllText(filePath, System.Text.Encoding.UTF8);
                _config = JsonSerializer.Deserialize<AppConfig>(json, _jsonOptions);
                SaveConfig();
            }
            catch (Exception ex)
            {
                throw new Exception($"فشل استيراد الإعدادات: {ex.Message}");
            }
        }
        
        /// <summary>
        /// الحصول على قيمة إعداد
        /// </summary>
        public T GetSetting<T>(string category, string key)
        {
            return category.ToLower() switch
            {
                "theme" => GetThemeSetting<T>(key),
                "cleaning" => GetCleaningSetting<T>(key),
                "general" => GetGeneralSetting<T>(key),
                "network" => GetNetworkSetting<T>(key),
                _ => default
            };
        }
        
        /// <summary>
        /// تعيين قيمة إعداد
        /// </summary>
        public void SetSetting<T>(string category, string key, T value)
        {
            switch (category.ToLower())
            {
                case "theme":
                    SetThemeSetting(key, value);
                    break;
                case "cleaning":
                    SetCleaningSetting(key, value);
                    break;
                case "general":
                    SetGeneralSetting(key, value);
                    break;
                case "network":
                    SetNetworkSetting(key, value);
                    break;
            }
            
            SaveConfig();
        }
        
        #endregion

        #region Private Helper Methods
        
        private T GetThemeSetting<T>(string key)
        {
            var prop = typeof(ThemeConfig).GetProperty(key);
            return prop != null ? (T)prop.GetValue(_config.ThemeSettings) : default;
        }
        
        private T GetCleaningSetting<T>(string key)
        {
            var prop = typeof(CleaningSettings).GetProperty(key);
            return prop != null ? (T)prop.GetValue(_config.CleaningSettings) : default;
        }
        
        private T GetGeneralSetting<T>(string key)
        {
            var prop = typeof(GeneralSettings).GetProperty(key);
            return prop != null ? (T)prop.GetValue(_config.GeneralSettings) : default;
        }
        
        private T GetNetworkSetting<T>(string key)
        {
            var prop = typeof(NetworkSettings).GetProperty(key);
            return prop != null ? (T)prop.GetValue(_config.NetworkSettings) : default;
        }
        
        private void SetThemeSetting<T>(string key, T value)
        {
            var prop = typeof(ThemeConfig).GetProperty(key);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(_config.ThemeSettings, value);
            }
        }
        
        private void SetCleaningSetting<T>(string key, T value)
        {
            var prop = typeof(CleaningSettings).GetProperty(key);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(_config.CleaningSettings, value);
            }
        }
        
        private void SetGeneralSetting<T>(string key, T value)
        {
            var prop = typeof(GeneralSettings).GetProperty(key);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(_config.GeneralSettings, value);
            }
        }
        
        private void SetNetworkSetting<T>(string key, T value)
        {
            var prop = typeof(NetworkSettings).GetProperty(key);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(_config.NetworkSettings, value);
            }
        }
        
        #endregion

        #region Configuration Classes
        
        /// <summary>
        /// الإعدادات الرئيسية للتطبيق
        /// </summary>
        public class AppConfig
        {
            public string ScriptsDirectory { get; set; }
            public string LogsDirectory { get; set; }
            public string ReportsDirectory { get; set; }
            public ThemeConfig ThemeSettings { get; set; }
            public CleaningSettings CleaningSettings { get; set; }
            public GeneralSettings GeneralSettings { get; set; }
            public NetworkSettings NetworkSettings { get; set; }
        }
        
        /// <summary>
        /// إعدادات السمة
        /// </summary>
        public class ThemeConfig
        {
            public bool IsDarkMode { get; set; }
            public string PrimaryColor { get; set; }
            public string SecondaryColor { get; set; }
            public string BackgroundColor { get; set; }
            public string TextColor { get; set; }
            public string FontName { get; set; }
            public int FontSize { get; set; }
        }
        
        /// <summary>
        /// إعدادات التنظيف
        /// </summary>
        public class CleaningSettings
        {
            public string DefaultMode { get; set; }
            public bool EnableBackup { get; set; }
            public string BackupLocation { get; set; }
            public int KeepBackupDays { get; set; }
            public bool EnableNotifications { get; set; }
            public bool AutoCleanOnStartup { get; set; }
            public Dictionary<string, bool> CleanupComponents { get; set; }
        }
        
        /// <summary>
        /// الإعدادات العامة
        /// </summary>
        public class GeneralSettings
        {
            public string Language { get; set; }
            public bool FirstRun { get; set; }
            public bool EnableAutoUpdate { get; set; }
            public int CheckForUpdatesDays { get; set; }
            public bool EnableStatistics { get; set; }
            public bool EnableTelemetry { get; set; }
            public int MaxLogSizeMB { get; set; }
            public int LogRetentionDays { get; set; }
        }
        
        /// <summary>
        /// إعدادات الشبكة
        /// </summary>
        public class NetworkSettings
        {
            public bool ProxyEnabled { get; set; }
            public string ProxyAddress { get; set; }
            public int ProxyPort { get; set; }
            public bool UseSystemProxy { get; set; }
        }
        
        #endregion
    }
}
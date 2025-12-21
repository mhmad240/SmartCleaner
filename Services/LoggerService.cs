using System;
using System.IO;
using System.Text;

namespace SmartCleaner.Services
{
    /// <summary>
    /// واجهة خدمة التسجيل
    /// </summary>
    public interface ILoggerService
    {
        void LogInfo(string message, string source);
        void LogSuccess(string message, string source);
        void LogWarning(string message, string source);
        void LogError(string message, string source);
        void LogDebug(string message, string source);
        string GetLogContent();
        void ClearLog();
        void SaveLog(string filePath);
    }

    /// <summary>
    /// خدمة التسجيل المتقدمة مع دعم اللغة العربية
    /// </summary>
    public class LoggerService : ILoggerService
    {
        #region Fields
        
        private readonly StringBuilder _logBuilder;
        private readonly string _logDirectory;
        private readonly string _logFilePath;
        private readonly bool _enableFileLogging;
        private readonly bool _enableConsoleLogging;
        private readonly int _logRetentionDays;
        
        #endregion

        #region Constructor
        
        public LoggerService(string logDirectory = null, bool enableFileLogging = true, 
                           bool enableConsoleLogging = true, int logRetentionDays = 7)
        {
            _logBuilder = new StringBuilder();
            _logDirectory = logDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SmartCleaner", "Logs");
            _logFilePath = Path.Combine(_logDirectory, $"cleaner_log_{DateTime.Now:yyyyMMdd}.txt");
            _enableFileLogging = enableFileLogging;
            _enableConsoleLogging = enableConsoleLogging;
            _logRetentionDays = logRetentionDays;
            
            InitializeLogger();
        }
        
        #endregion

        #region Initialization
        
        /// <summary>
        /// تهيئة نظام التسجيل
        /// </summary>
        private void InitializeLogger()
        {
            try
            {
                // إنشاء مجلد السجلات إذا لم يكن موجوداً
                if (!Directory.Exists(_logDirectory))
                {
                    Directory.CreateDirectory(_logDirectory);
                }
                
                // تنظيف السجلات القديمة
                CleanupOldLogs();
                
                LogInfo("تم تهيئة نظام التسجيل", "LoggerService");
            }
            catch (Exception ex)
            {
                // استخدام Console كبديل في حالة الفشل
                Console.WriteLine($"فشل تهيئة نظام التسجيل: {ex.Message}");
            }
        }
        
        /// <summary>
        /// تنظيف السجلات القديمة
        /// </summary>
        private void CleanupOldLogs()
        {
            try
            {
                if (!Directory.Exists(_logDirectory))
                    return;
                
                var cutoffDate = DateTime.Now.AddDays(-_logRetentionDays);
                var logFiles = Directory.GetFiles(_logDirectory, "*.txt");
                
                foreach (var file in logFiles)
                {
                    var fileInfo = new FileInfo(file);
                    if (fileInfo.LastWriteTime < cutoffDate)
                    {
                        File.Delete(file);
                    }
                }
            }
            catch (Exception ex)
            {
                // تجاهل الأخطاء في التنظيف
                Console.WriteLine($"فشل تنظيف السجلات القديمة: {ex.Message}");
            }
        }
        
        #endregion

        #region Logging Methods
        
        /// <summary>
        /// تسجيل رسالة معلومات
        /// </summary>
        public void LogInfo(string message, string source)
        {
            LogInternal(message, source, LogLevel.Info);
        }
        
        /// <summary>
        /// تسجيل رسالة نجاح
        /// </summary>
        public void LogSuccess(string message, string source)
        {
            LogInternal(message, source, LogLevel.Success);
        }
        
        /// <summary>
        /// تسجيل رسالة تحذير
        /// </summary>
        public void LogWarning(string message, string source)
        {
            LogInternal(message, source, LogLevel.Warning);
        }
        
        /// <summary>
        /// تسجيل رسالة خطأ
        /// </summary>
        public void LogError(string message, string source)
        {
            LogInternal(message, source, LogLevel.Error);
        }
        
        /// <summary>
        /// تسجيل رسالة تصحيح
        /// </summary>
        public void LogDebug(string message, string source)
        {
            LogInternal(message, source, LogLevel.Debug);
        }
        
        /// <summary>
        /// التسجيل الداخلي
        /// </summary>
        private void LogInternal(string message, string source, LogLevel level)
        {
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string levelText = GetLevelText(level);
            string logEntry = $"[{timestamp}] [{levelText}] [{source}] - {message}";
            
            // إضافة إلى الذاكرة
            _logBuilder.AppendLine(logEntry);
            
            // التسجيل في وحدة التحكم (إذا مفعل)
            if (_enableConsoleLogging)
            {
                WriteToConsole(logEntry, level);
            }
            
            // التسجيل في الملف (إذا مفعل)
            if (_enableFileLogging)
            {
                WriteToFile(logEntry);
            }
        }
        
        /// <summary>
        /// الكتابة إلى وحدة التحكم مع التلوين
        /// </summary>
        private void WriteToConsole(string logEntry, LogLevel level)
        {
            ConsoleColor color = level switch
            {
                LogLevel.Info => ConsoleColor.Gray,
                LogLevel.Success => ConsoleColor.Green,
                LogLevel.Warning => ConsoleColor.Yellow,
                LogLevel.Error => ConsoleColor.Red,
                LogLevel.Debug => ConsoleColor.DarkGray,
                _ => ConsoleColor.White
            };
            
            Console.ForegroundColor = color;
            Console.WriteLine(logEntry);
            Console.ResetColor();
        }
        
        /// <summary>
        /// الكتابة إلى الملف مع دعم UTF-8 للغة العربية
        /// </summary>
        private void WriteToFile(string logEntry)
        {
            try
            {
                // استخدام UTF-8 مع BOM لدعم اللغة العربية
                using (var writer = new StreamWriter(_logFilePath, true, Encoding.UTF8))
                {
                    writer.WriteLine(logEntry);
                }
            }
            catch (Exception ex)
            {
                // في حالة الفشل، تسجيل في وحدة التحكم فقط
                Console.WriteLine($"فشل كتابة السجل في الملف: {ex.Message}");
            }
        }
        
        /// <summary>
        /// الحصول على نص مستوى السجل بالعربية
        /// </summary>
        private string GetLevelText(LogLevel level)
        {
            return level switch
            {
                LogLevel.Info => "معلومات",
                LogLevel.Success => "نجاح",
                LogLevel.Warning => "تحذير",
                LogLevel.Error => "خطأ",
                LogLevel.Debug => "تصحيح",
                _ => "غير معروف"
            };
        }
        
        #endregion

        #region Log Management
        
        /// <summary>
        /// الحصول على محتوى السجل
        /// </summary>
        public string GetLogContent()
        {
            return _logBuilder.ToString();
        }
        
        /// <summary>
        /// مسح السجل من الذاكرة
        /// </summary>
        public void ClearLog()
        {
            _logBuilder.Clear();
            LogInfo("تم مسح السجل", "LoggerService");
        }
        
        /// <summary>
        /// حفظ السجل إلى ملف مخصص
        /// </summary>
        public void SaveLog(string filePath)
        {
            try
            {
                // التأكد من وجود المجلد
                string directory = Path.GetDirectoryName(filePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }
                
                // حفظ بمختلف التنسيقات
                string extension = Path.GetExtension(filePath).ToLower();
                
                switch (extension)
                {
                    case ".txt":
                        File.WriteAllText(filePath, GetLogContent(), Encoding.UTF8);
                        break;
                        
                    case ".html":
                        SaveAsHtml(filePath);
                        break;
                        
                    case ".csv":
                        SaveAsCsv(filePath);
                        break;
                        
                    default:
                        File.WriteAllText(filePath, GetLogContent(), Encoding.UTF8);
                        break;
                }
                
                LogInfo($"تم حفظ السجل إلى: {filePath}", "LoggerService");
            }
            catch (Exception ex)
            {
                LogError($"فشل حفظ السجل: {ex.Message}", "LoggerService");
                throw;
            }
        }
        
        /// <summary>
        /// حفظ كـ HTML مع تنسيق
        /// </summary>
        private void SaveAsHtml(string filePath)
        {
            string htmlContent = $@"
<!DOCTYPE html>
<html dir='rtl' lang='ar'>
<head>
    <meta charset='UTF-8'>
    <title>سجل Smart Cleaner</title>
    <style>
        body {{ font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; direction: rtl; }}
        .log-entry {{ margin: 5px 0; padding: 5px; border-right: 3px solid; }}
        .info {{ border-color: #888; }}
        .success {{ border-color: #28a745; color: #28a745; }}
        .warning {{ border-color: #ffc107; color: #ffc107; }}
        .error {{ border-color: #dc3545; color: #dc3545; }}
        .debug {{ border-color: #6c757d; color: #6c757d; }}
        .timestamp {{ color: #666; font-size: 0.9em; }}
    </style>
</head>
<body>
    <h1>🧹 سجل Smart Cleaner</h1>
    <p>تم التصدير في: {DateTime.Now:yyyy-MM-dd HH:mm:ss}</p>
    <div id='log-content'>
";
            
            foreach (var line in GetLogContent().Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries))
            {
                string cssClass = GetHtmlClass(line);
                htmlContent += $"        <div class='log-entry {cssClass}'>{line}</div>\n";
            }
            
            htmlContent += @"
    </div>
</body>
</html>";
            
            File.WriteAllText(filePath, htmlContent, Encoding.UTF8);
        }
        
        /// <summary>
        /// حفظ كـ CSV
        /// </summary>
        private void SaveAsCsv(string filePath)
        {
            var csvContent = new StringBuilder();
            csvContent.AppendLine("Timestamp,Level,Source,Message");
            
            foreach (var line in GetLogContent().Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries))
            {
                // تحليل السطر إلى أجزاء
                var parts = ParseLogLine(line);
                if (parts.Count == 4)
                {
                    csvContent.AppendLine($"\"{parts[0]}\",\"{parts[1]}\",\"{parts[2]}\",\"{parts[3]}\"");
                }
            }
            
            File.WriteAllText(filePath, csvContent.ToString(), Encoding.UTF8);
        }
        
        /// <summary>
        /// تحليل سطر السجل
        /// </summary>
        private System.Collections.Generic.List<string> ParseLogLine(string line)
        {
            var parts = new System.Collections.Generic.List<string>();
            
            try
            {
                // نمط: [timestamp] [level] [source] - message
                int firstBracket = line.IndexOf('[');
                int secondBracket = line.IndexOf(']', firstBracket);
                if (firstBracket >= 0 && secondBracket > firstBracket)
                {
                    parts.Add(line.Substring(firstBracket + 1, secondBracket - firstBracket - 1));
                    
                    int thirdBracket = line.IndexOf('[', secondBracket);
                    int fourthBracket = line.IndexOf(']', thirdBracket);
                    if (thirdBracket >= 0 && fourthBracket > thirdBracket)
                    {
                        parts.Add(line.Substring(thirdBracket + 1, fourthBracket - thirdBracket - 1));
                        
                        int fifthBracket = line.IndexOf('[', fourthBracket);
                        int sixthBracket = line.IndexOf(']', fifthBracket);
                        if (fifthBracket >= 0 && sixthBracket > fifthBracket)
                        {
                            parts.Add(line.Substring(fifthBracket + 1, sixthBracket - fifthBracket - 1));
                            
                            int dashIndex = line.IndexOf('-', sixthBracket);
                            if (dashIndex > sixthBracket)
                            {
                                parts.Add(line.Substring(dashIndex + 1).Trim());
                            }
                        }
                    }
                }
            }
            catch
            {
                // في حالة الفشل، إرجاع السطر كاملاً
                parts.Clear();
                parts.Add(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                parts.Add("خطأ");
                parts.Add("Parser");
                parts.Add(line);
            }
            
            return parts;
        }
        
        /// <summary>
        /// الحصول على كلاس HTML بناءً على مستوى السجل
        /// </summary>
        private string GetHtmlClass(string line)
        {
            if (line.Contains("[نجاح]")) return "success";
            if (line.Contains("[تحذير]")) return "warning";
            if (line.Contains("[خطأ]")) return "error";
            if (line.Contains("[تصحيح]")) return "debug";
            return "info";
        }
        
        #endregion

        #region Enums
        
        /// <summary>
        /// مستوى السجل
        /// </summary>
        private enum LogLevel
        {
            Info,
            Success,
            Warning,
            Error,
            Debug
        }
        
        #endregion
    }
}
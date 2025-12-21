using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SmartCleaner.Utils
{
    /// <summary>
    /// محسن الأداء والذاكرة
    /// </summary>
    public class PerformanceOptimizer
    {
        #region Fields
        
        private readonly PerformanceCounter _cpuCounter;
        private readonly PerformanceCounter _ramCounter;
        private readonly List<long> _memoryUsageHistory;
        private readonly int _maxHistorySize = 100;
        
        private DateTime _lastOptimizationTime = DateTime.MinValue;
        private const int OptimizationCooldownMinutes = 30;
        
        #endregion

        #region Constructor
        
        public PerformanceOptimizer()
        {
            _memoryUsageHistory = new List<long>();
            
            try
            {
                _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                _ramCounter = new PerformanceCounter("Memory", "Available MBytes");
            }
            catch
            {
                // تجاهل الخطأ إذا لم تكن العدادات متاحة
                _cpuCounter = null;
                _ramCounter = null;
            }
        }
        
        #endregion

        #region Public Methods
        
        /// <summary>
        /// الحصول على استخدام وحدة المعالجة المركزية
        /// </summary>
        public float GetCpuUsage()
        {
            try
            {
                if (_cpuCounter != null)
                {
                    return _cpuCounter.NextValue();
                }
            }
            catch
            {
                // تجاهل الأخطاء
            }
            
            return 0;
        }
        
        /// <summary>
        /// الحصول على الذاكرة المتاحة
        /// </summary>
        public float GetAvailableMemoryMB()
        {
            try
            {
                if (_ramCounter != null)
                {
                    return _ramCounter.NextValue();
                }
            }
            catch
            {
                // تجاهل الأخطاء
            }
            
            return 0;
        }
        
        /// <summary>
        /// الحصول على استخدام الذاكرة الحالي للتطبيق
        /// </summary>
        public long GetCurrentMemoryUsage()
        {
            try
            {
                using (var process = Process.GetCurrentProcess())
                {
                    long memoryBytes = process.PrivateMemorySize64;
                    RecordMemoryUsage(memoryBytes);
                    return memoryBytes;
                }
            }
            catch
            {
                return 0;
            }
        }
        
        /// <summary>
        /// تحسين الأداء إذا لزم الأمر
        /// </summary>
        public async Task OptimizeIfNeeded()
        {
            // التحقق من الوقت منذ آخر تحسين
            if ((DateTime.Now - _lastOptimizationTime).TotalMinutes < OptimizationCooldownMinutes)
            {
                return;
            }
            
            // التحقق من استخدام الذاكرة
            long currentMemory = GetCurrentMemoryUsage();
            long averageMemory = GetAverageMemoryUsage();
            
            // إذا كان استخدام الذاكرة الحالي أعلى بـ 50% من المتوسط
            if (currentMemory > averageMemory * 1.5)
            {
                await OptimizePerformance();
                _lastOptimizationTime = DateTime.Now;
            }
        }
        
        /// <summary>
        /// تحسين الأداء يدوياً
        /// </summary>
        public async Task OptimizePerformance()
        {
            try
            {
                // جمع القمامة
                GC.Collect();
                GC.WaitForPendingFinalizers();
                
                // تحرير الذاكرة غير المستخدمة
                await Task.Delay(100);
                GC.Collect(2, GCCollectionMode.Forced, true);
                
                // مسح الملفات المؤقتة
                CleanTempFiles();
                
                // إعادة تعيين مخزن الكائنات الكبيرة
                if (AppDomain.CurrentDomain.GetData("LargeObjectStore") != null)
                {
                    AppDomain.CurrentDomain.SetData("LargeObjectStore", null);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"فشل تحسين الأداء: {ex.Message}");
            }
        }
        
        /// <summary>
        /// الحصول على تقرير الأداء
        /// </summary>
        public PerformanceReport GetPerformanceReport()
        {
            return new PerformanceReport
            {
                Timestamp = DateTime.Now,
                CpuUsage = GetCpuUsage(),
                AvailableMemoryMB = GetAvailableMemoryMB(),
                AppMemoryUsageMB = GetCurrentMemoryUsage() / 1024 / 1024,
                AverageMemoryUsageMB = GetAverageMemoryUsage() / 1024 / 1024,
                MemoryHistory = new List<long>(_memoryUsageHistory),
                LastOptimizationTime = _lastOptimizationTime,
                IsOptimizationNeeded = IsOptimizationNeeded()
            };
        }
        
        /// <summary>
        /// مراقبة الأداء باستمرار
        /// </summary>
        public void StartPerformanceMonitoring(int intervalSeconds = 60)
        {
            var monitorTimer = new System.Timers.Timer(intervalSeconds * 1000);
            monitorTimer.Elapsed += async (s, e) =>
            {
                await MonitorPerformance();
            };
            monitorTimer.Start();
        }
        
        #endregion

        #region Private Methods
        
        private void RecordMemoryUsage(long memoryBytes)
        {
            _memoryUsageHistory.Add(memoryBytes);
            
            // الحفاظ على حجم التاريخ محدوداً
            if (_memoryUsageHistory.Count > _maxHistorySize)
            {
                _memoryUsageHistory.RemoveAt(0);
            }
        }
        
        private long GetAverageMemoryUsage()
        {
            if (_memoryUsageHistory.Count == 0)
                return 0;
            
            return (long)_memoryUsageHistory.Average();
        }
        
        private bool IsOptimizationNeeded()
        {
            long currentMemory = GetCurrentMemoryUsage();
            long averageMemory = GetAverageMemoryUsage();
            
            return currentMemory > averageMemory * 1.5 && 
                   GetAvailableMemoryMB() < 500; // أقل من 500 ميجابايت متاحة
        }
        
        private async Task MonitorPerformance()
        {
            try
            {
                var report = GetPerformanceReport();
                
                // تسجيل الأداء إذا كان مرتفعاً
                if (report.CpuUsage > 80 || report.AvailableMemoryMB < 200)
                {
                    LogPerformanceIssue(report);
                    
                    // التحسين التلقائي إذا كان الوضع حرجاً
                    if (report.CpuUsage > 90 || report.AvailableMemoryMB < 100)
                    {
                        await OptimizePerformance();
                    }
                }
            }
            catch
            {
                // تجاهل الأخطاء في المراقبة
            }
        }
        
        private void LogPerformanceIssue(PerformanceReport report)
        {
            string logMessage = $@"
⚠️ مشكلة أداء تم اكتشافها:
• استخدام وحدة المعالجة المركزية: {report.CpuUsage:F1}%
• الذاكرة المتاحة: {report.AvailableMemoryMB:F1} MB
• استخدام ذاكرة التطبيق: {report.AppMemoryUsageMB:F1} MB
• الوقت: {report.Timestamp:HH:mm:ss}
";
            
            Debug.WriteLine(logMessage);
            
            // حفظ في ملف سجل
            string logFile = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SmartCleaner",
                "performance_log.txt"
            );
            
            try
            {
                string logDir = Path.GetDirectoryName(logFile);
                if (!Directory.Exists(logDir))
                {
                    Directory.CreateDirectory(logDir);
                }
                
                File.AppendAllText(logFile, logMessage + Environment.NewLine);
            }
            catch
            {
                // تجاهل أخطاء الكتابة
            }
        }
        
        private void CleanTempFiles()
        {
            try
            {
                string tempPath = Path.GetTempPath();
                var tempFiles = Directory.GetFiles(tempPath, "SmartCleaner_*.tmp");
                
                foreach (var file in tempFiles)
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch
                    {
                        // تجاهل الملفات التي لا يمكن حذفها
                    }
                }
                
                Debug.WriteLine($"تم تنظيف {tempFiles.Length} ملف مؤقت");
            }
            catch
            {
                // تجاهل الأخطاء
            }
        }
        
        #endregion

        #region Supporting Classes
        
        /// <summary>
        /// تقرير الأداء
        /// </summary>
        public class PerformanceReport
        {
            public DateTime Timestamp { get; set; }
            public float CpuUsage { get; set; }
            public float AvailableMemoryMB { get; set; }
            public double AppMemoryUsageMB { get; set; }
            public double AverageMemoryUsageMB { get; set; }
            public List<long> MemoryHistory { get; set; }
            public DateTime LastOptimizationTime { get; set; }
            public bool IsOptimizationNeeded { get; set; }
            
            public override string ToString()
            {
                return $@"📊 تقرير الأداء:
• الوقت: {Timestamp:HH:mm:ss}
• استخدام وحدة المعالجة المركزية: {CpuUsage:F1}%
• الذاكرة المتاحة: {AvailableMemoryMB:F1} MB
• استخدام ذاكرة التطبيق: {AppMemoryUsageMB:F1} MB
• متوسط استخدام الذاكرة: {AverageMemoryUsageMB:F1} MB
• آخر تحسين: {(LastOptimizationTime == DateTime.MinValue ? "لم يتم" : LastOptimizationTime.ToString("HH:mm:ss"))}
• يحتاج تحسين: {(IsOptimizationNeeded ? "نعم" : "لا")}";
            }
        }
        
        #endregion
    }
}
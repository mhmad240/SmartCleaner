using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace SmartCleaner.Services
{
    /// <summary>
    /// خدمة الإشعارات (Toast Notifications)
    /// </summary>
    public class NotificationService : IDisposable
    {
        #region Fields
        
        private readonly ILoggerService _loggerService;
        private readonly ConfigService _configService;
        private Form _notificationForm;
        private System.Windows.Forms.Timer _notificationTimer;
        private bool _disposed = false;
        
        // إعدادات الإشعارات
        private const int NotificationWidth = 350;
        private const int NotificationHeight = 100;
        private const int NotificationDuration = 5000; // 5 ثواني
        private const int NotificationSpacing = 10;
        
        #endregion

        #region Constructor
        
        public NotificationService(ILoggerService loggerService, ConfigService configService)
        {
            _loggerService = loggerService ?? throw new ArgumentNullException(nameof(loggerService));
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
            
            InitializeNotificationSystem();
        }
        
        #endregion

        #region Initialization
        
        private void InitializeNotificationSystem()
        {
            try
            {
                // إنشاء مؤقت للإشعارات
                _notificationTimer = new System.Windows.Forms.Timer();
                _notificationTimer.Interval = 100; // تحديث كل 100 مللي ثانية
                
                _loggerService.LogInfo("تم تهيئة نظام الإشعارات", "NotificationService");
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل تهيئة نظام الإشعارات: {ex.Message}", "NotificationService");
            }
        }
        
        #endregion

        #region Public Methods
        
        /// <summary>
        /// عرض إشعار معلومات
        /// </summary>
        public void ShowInfo(string title, string message)
        {
            if (!_configService.Cleaning.EnableNotifications)
                return;
            
            ShowNotification(title, message, NotificationType.Info);
        }
        
        /// <summary>
        /// عرض إشعار نجاح
        /// </summary>
        public void ShowSuccess(string title, string message)
        {
            if (!_configService.Cleaning.EnableNotifications)
                return;
            
            ShowNotification(title, message, NotificationType.Success);
        }
        
        /// <summary>
        /// عرض إشعار تحذير
        /// </summary>
        public void ShowWarning(string title, string message)
        {
            if (!_configService.Cleaning.EnableNotifications)
                return;
            
            ShowNotification(title, message, NotificationType.Warning);
        }
        
        /// <summary>
        /// عرض إشعار خطأ
        /// </summary>
        public void ShowError(string title, string message)
        {
            if (!_configService.Cleaning.EnableNotifications)
                return;
            
            ShowNotification(title, message, NotificationType.Error);
        }
        
        /// <summary>
        /// عرض إشعار تقدم
        /// </summary>
        public void ShowProgress(string title, string message, int progress)
        {
            if (!_configService.Cleaning.EnableNotifications)
                return;
            
            ShowNotification(title, $"{message} ({progress}%)", NotificationType.Progress, progress);
        }
        
        #endregion

        #region Private Methods
        
        private void ShowNotification(string title, string message, NotificationType type, int progress = 0)
        {
            try
            {
                // إنشاء النموذج في خيط الواجهة
                if (Application.OpenForms.Count > 0)
                {
                    var mainForm = Application.OpenForms[0];
                    mainForm.Invoke(new Action(() =>
                    {
                        CreateNotificationForm(title, message, type, progress);
                    }));
                }
                else
                {
                    CreateNotificationForm(title, message, type, progress);
                }
                
                _loggerService.LogDebug($"عرض إشعار: {title} - {message}", "NotificationService");
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل عرض الإشعار: {ex.Message}", "NotificationService");
            }
        }
        
        private void CreateNotificationForm(string title, string message, NotificationType type, int progress)
        {
            // إغلاق الإشعار السابق إذا كان موجوداً
            if (_notificationForm != null && !_notificationForm.IsDisposed)
            {
                _notificationForm.Close();
                _notificationForm.Dispose();
            }
            
            _notificationForm = new Form
            {
                FormBorderStyle = FormBorderStyle.None,
                Size = new Size(NotificationWidth, NotificationHeight),
                StartPosition = FormStartPosition.Manual,
                ShowInTaskbar = false,
                TopMost = true
            };
            
            // تحديد موقع الإشعار (الزاوية اليمنى السفلية)
            var screen = Screen.PrimaryScreen.WorkingArea;
            _notificationForm.Location = new Point(
                screen.Right - NotificationWidth - NotificationSpacing,
                screen.Bottom - NotificationHeight - NotificationSpacing
            );
            
            // تحديد الألوان بناءً على نوع الإشعار
            Color backgroundColor, titleColor, borderColor;
            
            switch (type)
            {
                case NotificationType.Success:
                    backgroundColor = Color.FromArgb(225, 245, 225);
                    titleColor = Color.FromArgb(60, 118, 61);
                    borderColor = Color.FromArgb(76, 174, 76);
                    break;
                    
                case NotificationType.Warning:
                    backgroundColor = Color.FromArgb(255, 248, 225);
                    titleColor = Color.FromArgb(138, 109, 59);
                    borderColor = Color.FromArgb(255, 193, 7);
                    break;
                    
                case NotificationType.Error:
                    backgroundColor = Color.FromArgb(248, 215, 218);
                    titleColor = Color.FromArgb(114, 28, 36);
                    borderColor = Color.FromArgb(220, 53, 69);
                    break;
                    
                case NotificationType.Progress:
                    backgroundColor = Color.FromArgb(220, 235, 255);
                    titleColor = Color.FromArgb(0, 105, 217);
                    borderColor = Color.FromArgb(0, 120, 215);
                    break;
                    
                default: // Info
                    backgroundColor = Color.FromArgb(229, 244, 255);
                    titleColor = Color.FromArgb(0, 95, 178);
                    borderColor = Color.FromArgb(0, 120, 215);
                    break;
            }
            
            // تخصيص مظهر النموذج
            _notificationForm.BackColor = backgroundColor;
            _notificationForm.Padding = new Padding(1);
            
            // إضافة الحدود
            Panel borderPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = borderColor,
                Padding = new Padding(0)
            };
            
            Panel contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = backgroundColor,
                Padding = new Padding(15)
            };
            
            // إضافة الأيقونة
            Label iconLabel = new Label
            {
                Text = GetNotificationIcon(type),
                Font = new Font("Segoe UI Emoji", 20),
                Location = new Point(10, 15),
                Size = new Size(40, 40),
                TextAlign = ContentAlignment.MiddleCenter
            };
            
            // إضافة العنوان
            Label titleLabel = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = titleColor,
                Location = new Point(60, 10),
                Size = new Size(NotificationWidth - 90, 25),
                TextAlign = ContentAlignment.MiddleRight
            };
            
            // إضافة الرسالة
            Label messageLabel = new Label
            {
                Text = message,
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(70, 70, 70),
                Location = new Point(60, 35),
                Size = new Size(NotificationWidth - 90, 40),
                TextAlign = ContentAlignment.TopRight,
                AutoEllipsis = true
            };
            
            // إضافة شريط التقدم إذا كان نوع Progress
            if (type == NotificationType.Progress)
            {
                ProgressBar progressBar = new ProgressBar
                {
                    Location = new Point(60, 75),
                    Size = new Size(NotificationWidth - 90, 10),
                    Value = progress,
                    Style = ProgressBarStyle.Continuous
                };
                
                contentPanel.Controls.Add(progressBar);
            }
            
            // زر الإغلاق
            Button closeButton = new Button
            {
                Text = "✕",
                Font = new Font("Segoe UI", 8),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.Gray,
                BackColor = Color.Transparent,
                Size = new Size(25, 25),
                Location = new Point(NotificationWidth - 40, 5),
                Cursor = Cursors.Hand
            };
            
            closeButton.FlatAppearance.BorderSize = 0;
            closeButton.Click += (s, e) => CloseNotification();
            
            // إضافة عناصر التحكم
            contentPanel.Controls.Add(iconLabel);
            contentPanel.Controls.Add(titleLabel);
            contentPanel.Controls.Add(messageLabel);
            contentPanel.Controls.Add(closeButton);
            
            borderPanel.Controls.Add(contentPanel);
            _notificationForm.Controls.Add(borderPanel);
            
            // إضافة تأثيرات الظهور والاختفاء
            _notificationForm.Opacity = 0;
            
            // معالجات الأحداث
            _notificationForm.Click += (s, e) => CloseNotification();
            titleLabel.Click += (s, e) => CloseNotification();
            messageLabel.Click += (s, e) => CloseNotification();
            
            // عرض النموذج
            _notificationForm.Show();
            
            // تأثير الظهور
            FadeIn();
            
            // بدء مؤقت الاختفاء التلقائي
            StartAutoCloseTimer();
        }
        
        private string GetNotificationIcon(NotificationType type)
        {
            return type switch
            {
                NotificationType.Success => "✅",
                NotificationType.Warning => "⚠️",
                NotificationType.Error => "❌",
                NotificationType.Progress => "⏳",
                _ => "ℹ️"
            };
        }
        
        private void FadeIn()
        {
            _notificationTimer.Stop();
            _notificationTimer.Tick += (s, e) =>
            {
                if (_notificationForm.Opacity < 1)
                {
                    _notificationForm.Opacity += 0.1;
                }
                else
                {
                    _notificationTimer.Stop();
                }
            };
            _notificationTimer.Start();
        }
        
        private void FadeOut()
        {
            _notificationTimer.Stop();
            _notificationTimer.Tick += (s, e) =>
            {
                if (_notificationForm.Opacity > 0)
                {
                    _notificationForm.Opacity -= 0.1;
                }
                else
                {
                    _notificationTimer.Stop();
                    CloseNotification();
                }
            };
            _notificationTimer.Start();
        }
        
        private void StartAutoCloseTimer()
        {
            var closeTimer = new System.Windows.Forms.Timer();
            closeTimer.Interval = NotificationDuration;
            closeTimer.Tick += (s, e) =>
            {
                closeTimer.Stop();
                closeTimer.Dispose();
                FadeOut();
            };
            closeTimer.Start();
        }
        
        private void CloseNotification()
        {
            if (_notificationForm != null && !_notificationForm.IsDisposed)
            {
                FadeOut();
            }
        }
        
        #endregion

        #region Dispose Pattern
        
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    _notificationTimer?.Dispose();
                    
                    if (_notificationForm != null && !_notificationForm.IsDisposed)
                    {
                        _notificationForm.Close();
                        _notificationForm.Dispose();
                    }
                }
                
                _disposed = true;
            }
        }
        
        ~NotificationService()
        {
            Dispose(false);
        }
        
        #endregion

        #region Enums
        
        private enum NotificationType
        {
            Info,
            Success,
            Warning,
            Error,
            Progress
        }
        
        #endregion
    }
}
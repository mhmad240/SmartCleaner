using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using SmartCleaner.Services;
using SmartCleaner.Resources; // ✅ إضافة هذا السطر

namespace SmartCleaner.Views
{
    /// <summary>
    /// الواجهة الرئيسية النهائية - تجمع التصميم والخدمات
    /// </summary>
    public partial class MainForm : Form
    {
        #region Fields and Properties
        
        // الخدمات الأساسية
        private CleanerService _cleanerService;
        private ILoggerService _loggerService;
        private ConfigService _configService;
        
        // إحصائيات النظام
        private long _totalSpaceFreed = 0;
        private int _totalFilesDeleted = 0;
        private DateTime _lastCleanTime = DateTime.MinValue;
        private TimeSpan _totalRuntime = TimeSpan.Zero;
        
        // المؤقتات
        private System.Windows.Forms.Timer _runtimeTimer;
        private System.Windows.Forms.Timer _uiUpdateTimer;
        
        // عناصر الواجهة
        private SplitContainer mainSplitContainer;
        private TabControl commandsTabControl;
        private RichTextBox executionLog;
        private DataGridView statsGrid;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel statusLabel;
        private ToolStripStatusLabel themeStatusLabel;
        private ToolStripStatusLabel splitterStatusLabel;
        private ToolStripStatusLabel copyrightLabel;
        
        // ألوان الوضع الفاتح
        private readonly Color LightBackground = Color.White;
        private readonly Color LightText = Color.FromArgb(50, 50, 50);
        private readonly Color LightPrimary = Color.FromArgb(0, 120, 215);
        private readonly Color LightPanel = Color.FromArgb(240, 240, 240);
        private readonly Color LightBorder = Color.FromArgb(200, 200, 200);
        
        // ألوان الوضع الداكن
        private readonly Color DarkBackground = Color.FromArgb(30, 30, 30);
        private readonly Color DarkText = Color.FromArgb(220, 220, 220);
        private readonly Color DarkPrimary = Color.FromArgb(0, 151, 251);
        private readonly Color DarkPanel = Color.FromArgb(45, 45, 45);
        private readonly Color DarkBorder = Color.FromArgb(80, 80, 80);
        
        // حالة التطبيق
        private Button lastActiveButton = null;
        private int hoveredTabIndex = -1; // لتتبع التبويب الذي يمر عليه الماوس
        
        #endregion

        #region Constructor
        
        /// <summary>
        /// المُنشئ الرئيسي - يدمج تهيئة الخدمات والواجهة
        /// </summary>
        public MainForm()
        {
            // تهيئة الخدمات أولاً
            InitializeServices();
            
            // ثم تهيئة الواجهة
            InitializeComponent();
            
            // تهيئة المؤقتات
            InitializeTimers();
            
            // تطبيق الثيم الافتراضي
            ApplyTheme();
            
            // تسجيل بدء التشغيل
            _loggerService.LogInfo("تم تحميل الواجهة الرئيسية بنجاح", "MainForm");
            AddLog(AppResources.GetString("LogLoadingMainForm"), LogLevel.Success); // ✅ استخدام الموارد
            AddLog(AppResources.GetString("LogReady"), LogLevel.Info); // ✅ استخدام الموارد
            
            // تحديث الإحصائيات الأولية
            UpdateStatisticsDisplay();
        }
        
        /// <summary>
        /// تهيئة الخدمات الأساسية
        /// </summary>
        private void InitializeServices()
        {
            try
            {
                // إنشاء خدمة الإعدادات أولاً
                _configService = new ConfigService();
                
                // إنشاء خدمة السجلات
                _loggerService = new LoggerService(
                    logDirectory: _configService.LogsDirectory,
                    enableFileLogging: true,
                    enableConsoleLogging: false,
                    logRetentionDays: _configService.General.LogRetentionDays
                );
                
                // إنشاء خدمة التنظيف
                _cleanerService = new CleanerService(_loggerService, _configService);
                
                _loggerService.LogSuccess("تم تهيئة جميع الخدمات بنجاح", "MainForm.InitializeServices");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"فشل تهيئة الخدمات: {ex.Message}\n\nسيتم تشغيل التطبيق في وضع محدود.",
                    "خطأ في التهيئة", MessageBoxButtons.OK, MessageBoxIcon.Error);
                
                // الاستمرار في وضع محدود
                _loggerService = new LoggerService(enableFileLogging: false, enableConsoleLogging: true);
                _loggerService.LogError($"فشل تهيئة الخدمات: {ex.Message}", "MainForm");
            }
        }
        
        #endregion

        #region Initialization Methods
        
        /// <summary>
        /// تهيئة جميع عناصر التحكم في الواجهة
        /// </summary>
        private void InitializeComponent()
        {
            // إعدادات النموذج الرئيسي
            this.Text = AppResources.GetString("AppTitle"); // ✅ استخدام الموارد
            this.Size = new Size(1000, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(800, 500);
            this.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;
            
            // تعيين الأيقونة
            try {
                if (File.Exists("favicon0.ico")) {
                    this.Icon = new Icon("favicon0.ico");
                }
            } catch { /* تجاهل إذا فشل تحميل الأيقونة */ }
            
            // إنشاء القائمة العلوية
            CreateMenuStrip();
            
            // إنشاء التقسيم الرئيسي
            CreateMainSplitContainer();
            
            // إنشاء القسم الأيمن (الأوامر)
            CreateRightPanel();
            
            // إنشاء القسم الأيسر (التنفيذ)
            CreateLeftPanel();
            
            // إنشاء شريط الحالة السفلي
            CreateStatusBar();
            
            // إعداد معالجات الأحداث
            SetupEventHandlers();
        }
        
        /// <summary>
        /// إنشاء القائمة العلوية
        /// </summary>
        private void CreateMenuStrip()
        {
            MenuStrip menuStrip = new MenuStrip();
            menuStrip.RightToLeft = RightToLeft.Yes;
            menuStrip.Font = new Font("Segoe UI", 11, FontStyle.Regular);
            menuStrip.Renderer = new ToolStripProfessionalRenderer(new CustomColorTable());
            menuStrip.BackColor = Color.FromArgb(30, 30, 30);  // خلفية داكنة
            menuStrip.ForeColor = Color.White;
            menuStrip.Padding = new Padding(8, 6, 0, 6);
            menuStrip.Margin = new Padding(0, 5, 0, 0);  // مسافة من الأعلى
            menuStrip.AutoSize = false;
            menuStrip.Height = 32;
            menuStrip.Dock = DockStyle.Top;
            
            ToolStripMenuItem fileMenu = new ToolStripMenuItem(AppResources.GetString("MenuFile"));
            fileMenu.ForeColor = Color.Yellow;
            
            ToolStripMenuItem saveLogItem = new ToolStripMenuItem(AppResources.GetString("MenuSaveLog"));
            saveLogItem.ForeColor = Color.Yellow;
            saveLogItem.Click += (s, e) => SaveLog();
            
            ToolStripMenuItem clearLogItem = new ToolStripMenuItem(AppResources.GetString("MenuClearLog"));
            clearLogItem.ForeColor = Color.Yellow;
            clearLogItem.Click += (s, e) => ClearLog();
            
            ToolStripMenuItem exitItem = new ToolStripMenuItem(AppResources.GetString("MenuExit"));
            exitItem.ForeColor = Color.Yellow;
            exitItem.Click += (s, e) => ExitApplication();
            
            fileMenu.DropDownItems.AddRange(new ToolStripItem[] { saveLogItem, clearLogItem, new ToolStripSeparator(), exitItem });
            
            // عنصر "عرض"
            ToolStripMenuItem viewMenu = new ToolStripMenuItem(AppResources.GetString("MenuView"));
            viewMenu.ForeColor = Color.Yellow;
            
            ToolStripMenuItem lightModeItem = new ToolStripMenuItem(AppResources.GetString("MenuLightMode"));
            lightModeItem.ForeColor = Color.Yellow;
            lightModeItem.Click += (s, e) => SwitchToLightMode();
            
            ToolStripMenuItem darkModeItem = new ToolStripMenuItem(AppResources.GetString("MenuDarkMode"));
            darkModeItem.ForeColor = Color.Yellow;
            darkModeItem.Click += (s, e) => SwitchToDarkMode();
            
            viewMenu.DropDownItems.AddRange(new ToolStripItem[] { lightModeItem, darkModeItem });
            
            // عنصر "الأدوات"
            ToolStripMenuItem toolsMenu = new ToolStripMenuItem(AppResources.GetString("MenuTools"));
            toolsMenu.ForeColor = Color.Yellow;
            
            ToolStripMenuItem settingsItem = new ToolStripMenuItem(AppResources.GetString("MenuAppSettings"));
            settingsItem.ForeColor = Color.Yellow;
            settingsItem.Click += (s, e) => OpenAppSettings();
            
            ToolStripMenuItem themeItem = new ToolStripMenuItem(AppResources.GetString("MenuThemeSettings"));
            themeItem.ForeColor = Color.Yellow;
            themeItem.Click += (s, e) => OpenThemeSettings();
            
            ToolStripMenuItem backupItem = new ToolStripMenuItem(AppResources.GetString("MenuBackupSettings"));
            backupItem.ForeColor = Color.Yellow;
            backupItem.Click += (s, e) => OpenBackupSettings();
            
            toolsMenu.DropDownItems.AddRange(new ToolStripItem[] { settingsItem, themeItem, backupItem });
            
            // عنصر "مساعدة"
            ToolStripMenuItem helpMenu = new ToolStripMenuItem(AppResources.GetString("MenuHelp"));
            helpMenu.ForeColor = Color.Yellow;
            
            ToolStripMenuItem aboutItem = new ToolStripMenuItem(AppResources.GetString("MenuAbout"));
            aboutItem.ForeColor = Color.Yellow;
            aboutItem.Click += (s, e) => ShowAbout();
            
            ToolStripMenuItem helpItem = new ToolStripMenuItem(AppResources.GetString("MenuUserGuide"));
            helpItem.ForeColor = Color.Yellow;
            helpItem.Click += (s, e) => ShowHelp();
            
            ToolStripMenuItem supportItem = new ToolStripMenuItem(AppResources.GetString("MenuSupport"));
            supportItem.ForeColor = Color.Yellow;
            supportItem.Click += (s, e) => OpenSupport();
            
            helpMenu.DropDownItems.AddRange(new ToolStripItem[] { aboutItem, helpItem, supportItem });
            
            menuStrip.Items.AddRange(new ToolStripItem[] { fileMenu, viewMenu, toolsMenu, helpMenu });
            
            this.MainMenuStrip = menuStrip;
            this.Controls.Add(menuStrip);
        }
        
        // Custom color table for MenuStrip
        private class CustomColorTable : ProfessionalColorTable
        {
            public override Color MenuItemSelected => Color.FromArgb(51, 51, 52);
            public override Color MenuItemSelectedGradientBegin => Color.FromArgb(51, 51, 52);
            public override Color MenuItemSelectedGradientEnd => Color.FromArgb(51, 51, 52);
            public override Color MenuItemBorder => Color.FromArgb(0, 122, 204);
            public override Color MenuItemPressedGradientBegin => Color.FromArgb(0, 122, 204);
            public override Color MenuItemPressedGradientEnd => Color.FromArgb(0, 122, 204);
            public override Color ToolStripDropDownBackground => Color.FromArgb(27, 27, 28);
            public override Color ImageMarginGradientBegin => Color.FromArgb(27, 27, 28);
            public override Color ImageMarginGradientMiddle => Color.FromArgb(27, 27, 28);
            public override Color ImageMarginGradientEnd => Color.FromArgb(27, 27, 28);
            public override Color MenuBorder => Color.FromArgb(60, 60, 60);
            public override Color SeparatorDark => Color.FromArgb(60, 60, 60);
            public override Color SeparatorLight => Color.FromArgb(60, 60, 60);
        }
        
        /// <summary>
        /// إنشاء التقسيم الرئيسي القابل للسحب
        /// </summary>
        private void CreateMainSplitContainer()
        {
            mainSplitContainer = new SplitContainer();
            // تعيين حجم مبدئي كبير لتجنب أخطاء التحقق من القيود
            mainSplitContainer.Size = new Size(800, 600);
            
            mainSplitContainer.Dock = DockStyle.Fill;
            mainSplitContainer.Orientation = Orientation.Horizontal;
            
            // تعيين الحدود الدنيا أولاً (مناسبة لنافذة 800×600)
            mainSplitContainer.Panel1MinSize = 180;
            mainSplitContainer.Panel2MinSize = 200;
            
            // تعيين المسافة (حوالي 40% من الارتفاع للقسم العلوي)
            mainSplitContainer.SplitterDistance = 240;
            mainSplitContainer.SplitterWidth = 6;
            mainSplitContainer.IsSplitterFixed = false;
            
            mainSplitContainer.SplitterMoved += (s, e) => UpdateSplitterStatus();
            
            this.Controls.Add(mainSplitContainer);
        }
        
        /// <summary>
        /// إنشاء القسم الأيمن (الأوامر والأدوات)
        /// </summary>
        private void CreateRightPanel()
        {
            Panel rightPanel = new Panel();
            rightPanel.Dock = DockStyle.Fill;
            rightPanel.Padding = new Padding(5);
            rightPanel.BackColor = Color.FromArgb(30, 30, 30);
            
            // إنشاء TabControl لتنظيم الأوامر
            commandsTabControl = new TabControl();
            commandsTabControl.Dock = DockStyle.Fill;
            commandsTabControl.Appearance = TabAppearance.Normal;
            commandsTabControl.Font = new Font("Segoe UI Semibold", 12); 
            commandsTabControl.ItemSize = new Size(130, 75); 
            commandsTabControl.SizeMode = TabSizeMode.Fixed;
            commandsTabControl.DrawMode = TabDrawMode.OwnerDrawFixed;
            commandsTabControl.DrawItem += TabControl_DrawItem;
            
            // زيادة الحشو العلوي للوحة لمنع التداخل مع القائمة
            rightPanel.Padding = new Padding(10, 25, 10, 10); 
            
            // إضافة معالجة مرور الماوس للتأثيرات التفاعلية
            commandsTabControl.MouseMove += (s, e) => {
                for (int i = 0; i < commandsTabControl.TabCount; i++) {
                    if (commandsTabControl.GetTabRect(i).Contains(e.Location)) {
                        if (hoveredTabIndex != i) {
                            hoveredTabIndex = i;
                            commandsTabControl.Invalidate();
                        }
                        return;
                    }
                }
                if (hoveredTabIndex != -1) { hoveredTabIndex = -1; commandsTabControl.Invalidate(); }
            };
            commandsTabControl.MouseLeave += (s, e) => { hoveredTabIndex = -1; commandsTabControl.Invalidate(); };

            commandsTabControl.Padding = new Point(15, 5);
            commandsTabControl.RightToLeft = RightToLeft.Yes;
            commandsTabControl.RightToLeftLayout = false;
            
            // إنشاء التبويبات
            CreateDashboardTab();
            CreateCleaningTab();
            CreateScanningTab();
            CreateReportsTab();
            CreateSettingsTab();
            CreateHelpTab();
            
            rightPanel.Controls.Add(commandsTabControl);
            mainSplitContainer.Panel1.Controls.Add(rightPanel);
        }
        
        // رسم التبويبات بشكل مخصص
        private void TabControl_DrawItem(object sender, DrawItemEventArgs e)
        {
            TabControl tabControl = (TabControl)sender;
            TabPage tabPage = tabControl.TabPages[e.Index];
            Rectangle tabRect = tabControl.GetTabRect(e.Index);
            
            // التفاعل مع حالة التبويب (مختار، يحوم، عادي)
            bool isSelected = (e.Index == tabControl.SelectedIndex);
            bool isHovered = (e.Index == hoveredTabIndex);
            
            // لوحة الألوان الذكية
            Color baseColor = Color.FromArgb(45, 45, 48);
            Color activeColor = Color.FromArgb(0, 120, 215);
            Color hoverColor = Color.FromArgb(63, 63, 70);
            
            Color backColor = isSelected ? activeColor : (isHovered ? hoverColor : baseColor);
            Color textColor = Color.White;

            // تمهيد الرسم
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            // 1. رسم الخلفية
            using (SolidBrush brush = new SolidBrush(backColor))
            {
                e.Graphics.FillRectangle(brush, tabRect);
            }

            // 2. إضافة تأثير بصري (خط سفلي أو جانبي)
            if (isSelected)
            {
                using (SolidBrush accentBrush = new SolidBrush(Color.FromArgb(0, 174, 219)))
                {
                    // خط سفلي أنيق
                    e.Graphics.FillRectangle(accentBrush, tabRect.X, tabRect.Bottom - 4, tabRect.Width, 4);
                }
            }
            else if (isHovered)
            {
                using (Pen hoverPen = new Pen(Color.FromArgb(100, 100, 100), 1))
                {
                    e.Graphics.DrawRectangle(hoverPen, tabRect.X, tabRect.Y, tabRect.Width - 1, tabRect.Height - 1);
                }
            }

            // 3. رسم النص (تم إزالة الأيقونات مؤقتاً لضمان الوضوح)
            string text = tabPage.Text;
            
            // رسم المحتوى بجودة فائقة مع إزاحة طفيفة للأسفل لمنع القص من الأعلى
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush textBrush = new SolidBrush(textColor))
            {
                StringFormat sf = new StringFormat();
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                
                // رسم النص مع إزاحة عمودية أكبر لضمان عدم القص من الأعلى وتوسيط أفضل
                Rectangle textRect = new Rectangle(tabRect.X, tabRect.Y + 12, tabRect.Width, tabRect.Height - 12);
                e.Graphics.DrawString(text, tabControl.Font, textBrush, textRect, sf);
            }
        }
        
        
        /// <summary>
        /// إنشاء تبويب 🏠 الرئيسية
        /// </summary>
        private void CreateDashboardTab()
        {
            TabPage dashboardTab = new TabPage(AppResources.GetString("TabDashboard"));
            dashboardTab.Padding = new Padding(10);
            dashboardTab.BackColor = Color.FromArgb(45, 45, 48);
            dashboardTab.ForeColor = Color.White;
            
            // استخدام TableLayoutPanel للتخطيط المنظم
            TableLayoutPanel mainLayout = new TableLayoutPanel();
            mainLayout.Dock = DockStyle.Fill;
            mainLayout.ColumnCount = 1;
            mainLayout.RowCount = 4;
            mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // العنوان
            mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // معلومات المستخدم
            mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // التاريخ
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // الإجراءات السريعة
            
            // عنوان التبويب
            Label titleLabel = new Label();
            titleLabel.Text = AppResources.GetString("DashboardTitle");
            titleLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            titleLabel.AutoSize = true;
            titleLabel.Padding = new Padding(0, 0, 0, 10);
            mainLayout.Controls.Add(titleLabel, 0, 0);
            
            // معلومات المستخدم
            Label userLabel = new Label();
            userLabel.Text = AppResources.GetString("WelcomeMessage", Environment.UserName);
            userLabel.Font = new Font("Segoe UI", 12, FontStyle.Regular);
            userLabel.AutoSize = true;
            userLabel.Padding = new Padding(0, 0, 0, 5);
            mainLayout.Controls.Add(userLabel, 0, 1);
            
            // التاريخ والوقت
            Label dateLabel = new Label();
            dateLabel.Name = "lblDateTime";
            dateLabel.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            dateLabel.AutoSize = true;
            dateLabel.Padding = new Padding(0, 0, 0, 15);
            mainLayout.Controls.Add(dateLabel, 0, 2);
            
            // تحديث التاريخ كل ثانية
            System.Windows.Forms.Timer dateTimer = new System.Windows.Forms.Timer();
            dateTimer.Interval = 1000;
            dateTimer.Tick += (s, e) => dateLabel.Text = DateTime.Now.ToString("dddd, dd MMMM yyyy HH:mm:ss");
            dateTimer.Start();
            
            // قسم الإجراءات السريعة
            GroupBox quickActionsGroup = new GroupBox();
            quickActionsGroup.Text = AppResources.GetString("QuickActions");
            quickActionsGroup.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            quickActionsGroup.Dock = DockStyle.Fill;
            quickActionsGroup.Padding = new Padding(15);
            
            // استخدام FlowLayoutPanel للأزرار
            FlowLayoutPanel buttonsPanel = new FlowLayoutPanel();
            buttonsPanel.Dock = DockStyle.Fill;
            buttonsPanel.FlowDirection = FlowDirection.TopDown;
            buttonsPanel.WrapContents = false;
            buttonsPanel.AutoScroll = true;
            
            // زر التنظيف السريع
            Button btnQuickClean = CreateModernButton(AppResources.GetString("BtnQuickClean"), 0, 0, 350, 45);
            btnQuickClean.Margin = new Padding(0, 0, 0, 10);
            btnQuickClean.Click += (s, e) => ExecuteQuickClean();
            buttonsPanel.Controls.Add(btnQuickClean);
            
            // زر مسح الملفات المؤقتة
            Button btnTempClean = CreateModernButton(AppResources.GetString("BtnTempClean"), 0, 0, 350, 45);
            btnTempClean.Margin = new Padding(0, 0, 0, 10);
            btnTempClean.Click += (s, e) => ExecuteTempClean();
            buttonsPanel.Controls.Add(btnTempClean);
            
            // زر التقرير السريع
            Button btnQuickReport = CreateModernButton(AppResources.GetString("BtnQuickReport"), 0, 0, 350, 45);
            btnQuickReport.Margin = new Padding(0, 0, 0, 10);
            btnQuickReport.Click += (s, e) => GenerateQuickReport();
            buttonsPanel.Controls.Add(btnQuickReport);
            
            quickActionsGroup.Controls.Add(buttonsPanel);
            mainLayout.Controls.Add(quickActionsGroup, 0, 3);
            
            dashboardTab.Controls.Add(mainLayout);
            commandsTabControl.TabPages.Add(dashboardTab);
        }
        
        /// <summary>
        /// إنشاء تبويب 🧹 التنظيف
        /// </summary>
        private void CreateCleaningTab()
        {
            TabPage cleaningTab = new TabPage(AppResources.GetString("TabCleaning")); // ✅
            
            // عنوان التبويب
            Label titleLabel = new Label();
            titleLabel.Text = AppResources.GetString("CleaningTitle"); // ✅
            titleLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold); // زيادة حجم الخط
            titleLabel.Location = new Point(20, 20); // زيادة المسافة
            titleLabel.AutoSize = true;
            cleaningTab.Controls.Add(titleLabel);
            
            // حاوية المجموعات - بجانب بعضهم
            FlowLayoutPanel groupsPanel = new FlowLayoutPanel();
            groupsPanel.Dock = DockStyle.Fill;
            groupsPanel.Location = new Point(10, 70);
            groupsPanel.FlowDirection = FlowDirection.RightToLeft;
            groupsPanel.AutoScroll = true;
            groupsPanel.Padding = new Padding(10, 60, 10, 10); // مسافة للعنوان
            
            // تنظيف المتصفحات
            GroupBox browserGroup = new GroupBox();
            browserGroup.Text = AppResources.GetString("BrowserCleaning"); // ✅
            browserGroup.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            browserGroup.Size = new Size(320, 140);
            browserGroup.Margin = new Padding(10);
            
            Button btnChrome = CreateModernButton(AppResources.GetString("BtnCleanChrome"), 15, 30, 140, 35); // ✅
            btnChrome.Click += (s, e) => CleanBrowser("Chrome");
            browserGroup.Controls.Add(btnChrome);
            
            Button btnEdge = CreateModernButton(AppResources.GetString("BtnCleanEdge"), 165, 30, 140, 35); // ✅
            btnEdge.Click += (s, e) => CleanBrowser("Edge");
            browserGroup.Controls.Add(btnEdge);
            
            Button btnAllBrowsers = CreateModernButton(AppResources.GetString("BtnCleanAllBrowsers"), 15, 80, 290, 35); // ✅
            btnAllBrowsers.Click += (s, e) => CleanBrowser("All");
            browserGroup.Controls.Add(btnAllBrowsers);
            
            groupsPanel.Controls.Add(browserGroup);
            
            // تنظيف النظام
            GroupBox systemGroup = new GroupBox();
            systemGroup.Text = AppResources.GetString("SystemCleaning"); // ✅
            systemGroup.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            systemGroup.Size = new Size(320, 140);
            systemGroup.Margin = new Padding(10);
            
            Button btnTempFiles = CreateModernButton(AppResources.GetString("BtnTempClean"), 15, 30, 140, 35); // ✅
            btnTempFiles.Click += (s, e) => CleanSystem("TempFiles");
            systemGroup.Controls.Add(btnTempFiles);
            
            Button btnRecycleBin = CreateModernButton(AppResources.GetString("BtnRecycleBin"), 165, 30, 140, 35); // ✅
            btnRecycleBin.Click += (s, e) => CleanSystem("RecycleBin");
            systemGroup.Controls.Add(btnRecycleBin);
            
            Button btnAllSystem = CreateModernButton(AppResources.GetString("BtnAllSystem"), 15, 80, 290, 35); // ✅
            btnAllSystem.Click += (s, e) => CleanSystem("All");
            systemGroup.Controls.Add(btnAllSystem);
            
            groupsPanel.Controls.Add(systemGroup);
            
            // تنظيف الشبكة
            GroupBox networkGroup = new GroupBox();
            networkGroup.Text = "🌐 تنظيف إعدادات الشبكة"; 
            networkGroup.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            networkGroup.Size = new Size(320, 140);
            networkGroup.Margin = new Padding(10);
            
            Button btnDNSClean = CreateModernButton(AppResources.GetString("ComponentDNSCache"), 15, 30, 140, 35);
            btnDNSClean.Click += (s, e) => CleanNetwork("dnscache");
            networkGroup.Controls.Add(btnDNSClean);
            
            Button btnProxyClean = CreateModernButton(AppResources.GetString("ComponentProxySettings"), 165, 30, 140, 35);
            btnProxyClean.Click += (s, e) => CleanNetwork("proxysettings");
            networkGroup.Controls.Add(btnProxyClean);
            
            Button btnAllNetwork = CreateModernButton(AppResources.GetString("ComponentAllNetwork"), 15, 80, 290, 35);
            btnAllNetwork.Click += (s, e) => CleanNetwork("all");
            networkGroup.Controls.Add(btnAllNetwork);
            
            groupsPanel.Controls.Add(networkGroup);
            
            cleaningTab.Controls.Add(groupsPanel);
            
            commandsTabControl.TabPages.Add(cleaningTab);
        }
        
        /// <summary>
        /// إنشاء تبويب 🔍 المسح
        /// </summary>
        private void CreateScanningTab()
        {
            TabPage scanningTab = new TabPage(AppResources.GetString("TabScanning")); // ✅
            
            Label titleLabel = new Label();
            titleLabel.Text = AppResources.GetString("ScanningTitle"); // ✅
            titleLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            titleLabel.Location = new Point(20, 20);
            titleLabel.AutoSize = true;
            scanningTab.Controls.Add(titleLabel);
            
            Button btnQuickScan = CreateModernButton(AppResources.GetString("BtnQuickScan"), 25, 70, 300, 45); // ✅
            btnQuickScan.Click += (s, e) => StartQuickScan();
            scanningTab.Controls.Add(btnQuickScan);
            
            Button btnAdvancedScan = CreateModernButton(AppResources.GetString("BtnAdvancedScan"), 25, 125, 300, 45); // ✅
            btnAdvancedScan.Click += (s, e) => StartAdvancedScan();
            scanningTab.Controls.Add(btnAdvancedScan);
            
            Button btnDuplicateScan = CreateModernButton(AppResources.GetString("BtnFindDuplicates"), 25, 180, 300, 45); // ✅
            btnDuplicateScan.Click += (s, e) => FindDuplicates();
            scanningTab.Controls.Add(btnDuplicateScan);
            
            commandsTabControl.TabPages.Add(scanningTab);
        }
        
        /// <summary>
        /// إنشاء تبويب 📊 التقارير
        /// </summary>
        private void CreateReportsTab()
        {
            TabPage reportsTab = new TabPage(AppResources.GetString("TabReports")); // ✅
            
            Label titleLabel = new Label();
            titleLabel.Text = AppResources.GetString("ReportsTitle"); // ✅
            titleLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            titleLabel.Location = new Point(20, 20);
            titleLabel.AutoSize = true;
            reportsTab.Controls.Add(titleLabel);
            
            Button btnGenerateReport = CreateModernButton(AppResources.GetString("BtnGenerateReport"), 25, 70, 300, 45); // ✅
            btnGenerateReport.Click += (s, e) => GenerateReport();
            reportsTab.Controls.Add(btnGenerateReport);
            
            Button btnViewHistory = CreateModernButton(AppResources.GetString("BtnViewHistory"), 25, 125, 300, 45); // ✅
            btnViewHistory.Click += (s, e) => ViewReportHistory();
            reportsTab.Controls.Add(btnViewHistory);
            
            Button btnExportReport = CreateModernButton(AppResources.GetString("BtnExportReport"), 25, 180, 300, 45); // ✅
            btnExportReport.Click += (s, e) => ExportReport();
            reportsTab.Controls.Add(btnExportReport);
            
            commandsTabControl.TabPages.Add(reportsTab);
        }
        
        /// <summary>
        /// إنشاء تبويب ⚙️ الإعدادات
        /// </summary>
        private void CreateSettingsTab()
        {
            TabPage settingsTab = new TabPage(AppResources.GetString("TabSettings")); // ✅
            
            Label titleLabel = new Label();
            titleLabel.Text = AppResources.GetString("SettingsTitle"); // ✅
            titleLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            titleLabel.Location = new Point(20, 20);
            titleLabel.AutoSize = true;
            settingsTab.Controls.Add(titleLabel);
            
            Button btnAppSettings = CreateModernButton(AppResources.GetString("BtnAppSettings"), 25, 70, 300, 45); // ✅
            btnAppSettings.Click += (s, e) => OpenAppSettings();
            settingsTab.Controls.Add(btnAppSettings);
            
            Button btnThemeSettings = CreateModernButton(AppResources.GetString("BtnThemeSettings"), 25, 125, 300, 45); // ✅
            btnThemeSettings.Click += (s, e) => OpenThemeSettings();
            settingsTab.Controls.Add(btnThemeSettings);
            
            Button btnBackupSettings = CreateModernButton(AppResources.GetString("BtnBackupSettings"), 25, 180, 300, 45); // ✅
            btnBackupSettings.Click += (s, e) => OpenBackupSettings();
            settingsTab.Controls.Add(btnBackupSettings);
            
            commandsTabControl.TabPages.Add(settingsTab);
        }
        
        /// <summary>
        /// إنشاء تبويب ❓ المساعدة
        /// </summary>
        private void CreateHelpTab()
        {
            TabPage helpTab = new TabPage(AppResources.GetString("TabHelp")); // ✅
            
            Label titleLabel = new Label();
            titleLabel.Text = AppResources.GetString("HelpTitle"); // ✅
            titleLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            titleLabel.Location = new Point(20, 20);
            titleLabel.AutoSize = true;
            helpTab.Controls.Add(titleLabel);
            
            Button btnUserGuide = CreateModernButton(AppResources.GetString("BtnUserGuide"), 25, 70, 300, 45); // ✅
            btnUserGuide.Click += (s, e) => OpenUserGuide();
            helpTab.Controls.Add(btnUserGuide);
            
            Button btnAbout = CreateModernButton(AppResources.GetString("BtnAbout"), 25, 125, 300, 45); // ✅
            btnAbout.Click += (s, e) => OpenAbout();
            helpTab.Controls.Add(btnAbout);
            
            Button btnSupport = CreateModernButton(AppResources.GetString("BtnSupport"), 25, 180, 300, 45); // ✅
            btnSupport.Click += (s, e) => OpenSupport();
            helpTab.Controls.Add(btnSupport);
            
            commandsTabControl.TabPages.Add(helpTab);
        }
        
        /// <summary>
        /// إنشاء القسم الأيسر (التنفيذ والنتائج)
        /// </summary>
        private void CreateLeftPanel()
        {
            Panel leftPanel = new Panel();
            leftPanel.Dock = DockStyle.Fill;
            leftPanel.Padding = new Padding(10);
            leftPanel.BackColor = Color.FromArgb(30, 30, 30);
            
            // استخدام TableLayoutPanel لترتيب أفقي
            TableLayoutPanel bottomLayout = new TableLayoutPanel();
            bottomLayout.Dock = DockStyle.Fill;
            bottomLayout.ColumnCount = 2;
            bottomLayout.RowCount = 2;
            
            // في وضع RightToLeft: 
            // العمود 0 يكون على اليمين (للإحصائيات)
            // العمود 1 يكون على اليسار (للسجل)
            bottomLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35)); // الإحصائيات (اليمين)
            bottomLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65)); // سجل التنفيذ (اليسار)
            
            bottomLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)); // العناوين
            bottomLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // المحتوى
            
            // --- العناوين ---
            Label statsTitle = new Label();
            statsTitle.Text = AppResources.GetString("StatisticsTitle");
            statsTitle.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            statsTitle.AutoSize = true;
            statsTitle.Dock = DockStyle.Fill;
            statsTitle.TextAlign = ContentAlignment.BottomLeft;
            statsTitle.Padding = new Padding(0, 0, 0, 5);
            bottomLayout.Controls.Add(statsTitle, 0, 0);
            
            Label logTitle = new Label();
            logTitle.Text = AppResources.GetString("ExecutionLogTitle");
            logTitle.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            logTitle.AutoSize = true;
            logTitle.Dock = DockStyle.Fill;
            logTitle.TextAlign = ContentAlignment.BottomLeft;
            logTitle.Padding = new Padding(0, 0, 0, 5);
            bottomLayout.Controls.Add(logTitle, 1, 0);
            
            // --- المحتوى ---
            // شبكة الإحصائيات (على اليمين)
            statsGrid = new DataGridView();
            statsGrid.Dock = DockStyle.Fill;
            statsGrid.ColumnCount = 2;
            statsGrid.Columns[0].Name = AppResources.GetString("StatsSpaceFreed");
            statsGrid.Columns[1].Name = AppResources.GetString("StatsFilesDeleted");
            statsGrid.RowHeadersVisible = false;
            statsGrid.ReadOnly = true;
            statsGrid.AllowUserToAddRows = false;
            statsGrid.AllowUserToDeleteRows = false;
            statsGrid.AllowUserToResizeRows = false;
            statsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            statsGrid.BorderStyle = BorderStyle.None;
            statsGrid.BackgroundColor = Color.FromArgb(45, 45, 48);
            
            // إضافة بيانات أولية للإحصائيات
            statsGrid.Rows.Add(AppResources.GetString("StatsSpaceFreed"), "0 بايت");
            statsGrid.Rows.Add(AppResources.GetString("StatsFilesDeleted"), "0");
            statsGrid.Rows.Add(AppResources.GetString("StatsLastClean"), AppResources.GetString("StatusNotPerformed"));
            statsGrid.Rows.Add(AppResources.GetString("StatsRuntime"), "0 ثانية");
            statsGrid.Rows.Add(AppResources.GetString("StatsSystemStatus"), AppResources.GetString("StatusReady"));
            
            bottomLayout.Controls.Add(statsGrid, 0, 1);
            
            // سجل التنفيذ (على اليسار)
            executionLog = new RichTextBox();
            executionLog.Dock = DockStyle.Fill;
            executionLog.Font = new Font("Consolas", 10);
            executionLog.ReadOnly = true;
            executionLog.WordWrap = true;
            executionLog.ScrollBars = RichTextBoxScrollBars.Vertical;
            executionLog.BackColor = Color.FromArgb(30, 30, 30);
            executionLog.ForeColor = Color.White;
            executionLog.BorderStyle = BorderStyle.FixedSingle;
            
            bottomLayout.Controls.Add(executionLog, 1, 1);
            
            leftPanel.Controls.Add(bottomLayout);
            mainSplitContainer.Panel2.Controls.Add(leftPanel);
        }
        
        /// <summary>
        /// إنشاء شريط الحالة السفلي
        /// </summary>
        private void CreateStatusBar()
        {
            statusStrip = new StatusStrip();
            statusStrip.Dock = DockStyle.Bottom;
            
            // ملصق الحالة
            statusLabel = new ToolStripStatusLabel();
            statusLabel.Text = AppResources.GetString("StatusReady"); // ✅
            statusLabel.Spring = true;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            
            // ملصق وضع الثيم
            themeStatusLabel = new ToolStripStatusLabel();
            themeStatusLabel.Text = _configService?.IsDarkMode == true 
                ? AppResources.GetString("StatusDarkMode") // ✅
                : AppResources.GetString("StatusLightMode"); // ✅
            themeStatusLabel.Name = "themeStatus";
            
            // ملصق تقسيم الشاشة
            splitterStatusLabel = new ToolStripStatusLabel();
            splitterStatusLabel.Text = AppResources.GetString("StatusSplitter", mainSplitContainer.SplitterDistance); // ✅ مع معامل
            splitterStatusLabel.Name = "splitterStatus";
            
            // ملصق حقوق الملكية
            copyrightLabel = new ToolStripStatusLabel();
            copyrightLabel.Text = "محمد العمر 2025 ©";
            copyrightLabel.ForeColor = _configService?.IsDarkMode == true ? Color.Gold : Color.DarkBlue;
            copyrightLabel.Margin = new Padding(10, 0, 10, 0);
            
            statusStrip.Items.AddRange(new ToolStripItem[] {
                statusLabel,
                themeStatusLabel,
                splitterStatusLabel,
                new ToolStripSeparator(),
                copyrightLabel
            });
            
            this.Controls.Add(statusStrip);
        }
        
        /// <summary>
        /// إنشاء زر حديث
        /// </summary>
        private Button CreateModernButton(string text, int x, int y, int width, int height)
        {
            Button button = new Button();
            button.Text = text;
            button.Location = new Point(x, y);
            button.Size = new Size(width, height);
            button.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Cursor = Cursors.Hand;
            
            // إضافة تأثيرات Hover
            button.MouseEnter += (s, e) => 
            {
                if (button.Enabled)
                {
                    button.BackColor = Color.FromArgb(230, 230, 230);
                    button.FlatAppearance.BorderColor = _configService?.IsDarkMode == true ? DarkPrimary : LightPrimary;
                    button.FlatAppearance.BorderSize = 1;
                }
            };
            
            button.MouseLeave += (s, e) => 
            {
                if (button.Enabled)
                {
                    button.BackColor = _configService?.IsDarkMode == true ? DarkPrimary : LightPrimary;
                    button.ForeColor = Color.White;
                    button.FlatAppearance.BorderSize = 0;
                }
            };
            
            // إضافة مؤشر النقر
            button.Click += (s, e) => HighlightActiveButton(button);
            
            return button;
        }
        
        /// <summary>
        /// تهيئة المؤقتات
        /// </summary>
        private void InitializeTimers()
        {
            // مؤقت وقت التشغيل
            _runtimeTimer = new System.Windows.Forms.Timer();
            _runtimeTimer.Interval = 1000;
            _runtimeTimer.Tick += RuntimeTimer_Tick;
            _runtimeTimer.Start();
            
            // مؤثر تحديث الواجهة
            _uiUpdateTimer = new System.Windows.Forms.Timer();
            _uiUpdateTimer.Interval = 500;
            _uiUpdateTimer.Tick += UiUpdateTimer_Tick;
            _uiUpdateTimer.Start();
        }
        
        /// <summary>
        /// إعداد معالجات الأحداث
        /// </summary>
        private void SetupEventHandlers()
        {
            this.FormClosing += MainForm_FormClosing;
            this.Resize += MainForm_Resize;
        }
        
        #endregion

        #region Timer Events
        
        private void RuntimeTimer_Tick(object sender, EventArgs e)
        {
            _totalRuntime = _totalRuntime.Add(TimeSpan.FromSeconds(1));
            UpdateRuntimeDisplay();
        }
        
        private void UiUpdateTimer_Tick(object sender, EventArgs e)
        {
            UpdateActiveButtonStatus();
        }
        
        #endregion

        #region Cleaning Methods (مع ربط الخدمات الحقيقي)
        
        /// <summary>
        /// تنفيذ تنظيف المتصفحات مع PowerShell
        /// </summary>
        private async Task ExecuteBrowserCleanup(string browser, CleanerService.CleaningMode mode)
        {
            if (_cleanerService == null)
            {
                AddLog(AppResources.GetString("LogServiceNotAvailable"), LogLevel.Error); // ✅
                return;
            }
            
            try
            {
                AddLog(AppResources.GetString("LogStartingClean", browser), LogLevel.Info); // ✅ مع معامل
                
                // تحديث واجهة المستخدم
                UpdateButtonStatus("تنظيف", true);
                
                // تنفيذ التنظيف
                var result = browser == "All" 
                    ? await _cleanerService.CleanAllBrowsersAsync(mode)
                    : await _cleanerService.CleanBrowserAsync(browser, mode);
                
                // معالجة النتيجة
                if (result.Success)
                {
                    // تحديث الإحصائيات
                    _totalSpaceFreed += result.SpaceFreed;
                    _totalFilesDeleted += result.FilesDeleted;
                    _lastCleanTime = DateTime.Now;
                    
                    // تحديث العرض
                    UpdateStatisticsDisplay();
                    
                    // إضافة للسجل
                    AddLog(AppResources.GetString("LogCleanSuccess", browser), LogLevel.Success); // ✅
                    AddLog(AppResources.GetString("LogSpaceFreed", FormatBytes(result.SpaceFreed)), LogLevel.Info); // ✅
                    AddLog(AppResources.GetString("LogFilesDeleted", result.FilesDeleted), LogLevel.Info); // ✅
                }
                else
                {
                    AddLog(AppResources.GetString("LogCleanFailed", browser, result.ErrorMessage), LogLevel.Error); // ✅
                }
            }
            catch (Exception ex)
            {
                AddLog(AppResources.GetString("LogCleanError", browser, ex.Message), LogLevel.Error); // ✅
            }
            finally
            {
                UpdateButtonStatus("تنظيف", false);
            }
        }
        
        /// <summary>
        /// تنفيذ تنظيف النظام مع PowerShell
        /// </summary>
        private async Task ExecuteSystemCleanup(string component, CleanerService.CleaningMode mode)
        {
            if (_cleanerService == null)
            {
                AddLog(AppResources.GetString("LogServiceNotAvailable"), LogLevel.Error); // ✅
                return;
            }
            
            try
            {
                string componentName = GetComponentName(component);
                AddLog(AppResources.GetString("LogStartingClean", componentName), LogLevel.Info); // ✅
                
                UpdateButtonStatus("تنظيف النظام", true);
                
                var result = await _cleanerService.CleanSystemAsync(component, mode);
                
                if (result.Success)
                {
                    _totalSpaceFreed += result.SpaceFreed;
                    _totalFilesDeleted += result.FilesDeleted;
                    _lastCleanTime = DateTime.Now;
                    
                    UpdateStatisticsDisplay();
                    
                    AddLog(AppResources.GetString("LogCleanSuccess", componentName), LogLevel.Success); // ✅
                    AddLog(AppResources.GetString("LogSpaceFreed", FormatBytes(result.SpaceFreed)), LogLevel.Info); // ✅
                    AddLog(AppResources.GetString("LogFilesDeleted", result.FilesDeleted), LogLevel.Info); // ✅
                }
                else
                {
                    AddLog(AppResources.GetString("LogCleanFailed", componentName, result.ErrorMessage), LogLevel.Error); // ✅
                }
            }
            catch (Exception ex)
            {
                AddLog(AppResources.GetString("LogCleanError", GetComponentName(component), ex.Message), LogLevel.Error); // ✅
            }
            finally
            {
                UpdateButtonStatus("تنظيف النظام", false);
            }
        }
        
        /// <summary>
        /// تنفيذ تنظيف الشبكة مع PowerShell
        /// </summary>
        private async Task ExecuteNetworkCleanup(string component)
        {
            if (_cleanerService == null)
            {
                AddLog(AppResources.GetString("LogServiceNotAvailable"), LogLevel.Error); // ✅
                return;
            }
            
            try
            {
                string componentName = GetNetworkComponentName(component);
                AddLog(AppResources.GetString("LogStartingClean", componentName), LogLevel.Info); // ✅
                
                UpdateButtonStatus("تنظيف الشبكة", true);
                
                var result = await _cleanerService.CleanNetworkAsync(component);
                
                if (result.Success)
                {
                    AddLog(AppResources.GetString("LogCleanSuccess", componentName), LogLevel.Success); // ✅
                }
                else
                {
                    AddLog(AppResources.GetString("LogCleanFailed", componentName, result.ErrorMessage), LogLevel.Error); // ✅
                }
            }
            catch (Exception ex)
            {
                AddLog(AppResources.GetString("LogCleanError", GetNetworkComponentName(component), ex.Message), LogLevel.Error); // ✅
            }
            finally
            {
                UpdateButtonStatus("تنظيف الشبكة", false);
            }
        }
        
        #endregion

        #region Event Handlers للواجهة
        
        // التنظيف السريع للمتصفحات
        private async void ExecuteQuickClean()
        {
            if (ShowConfirmationDialog(
                AppResources.GetString("DialogQuickClean"), // ✅
                AppResources.GetString("ConfirmQuickClean"))) // ✅
            {
                await ExecuteBrowserCleanup("All", CleanerService.CleaningMode.Light);
            }
        }
        
        // مسح الملفات المؤقتة
        private async void ExecuteTempClean()
        {
            if (ShowConfirmationDialog(
                AppResources.GetString("DialogTempClean"), // ✅
                AppResources.GetString("ConfirmTempClean"))) // ✅
            {
                await ExecuteSystemCleanup("TempFiles", CleanerService.CleaningMode.Standard);
            }
        }
        
        // تنظيف Chrome
        private async void CleanBrowser(string browser)
        {
            string mode = GetCleaningModeFromConfig();
            var cleaningMode = ParseCleaningMode(mode);
            
            if (ShowConfirmationDialog(
                AppResources.GetString("DialogBrowserClean", browser), // ✅
                AppResources.GetString("ConfirmBrowserClean", browser, mode))) // ✅
            {
                await ExecuteBrowserCleanup(browser, cleaningMode);
            }
        }
        
        // تنظيف النظام
        private async void CleanSystem(string component)
        {
            string mode = GetCleaningModeFromConfig();
            var cleaningMode = ParseCleaningMode(mode);
            string componentName = GetComponentName(component);
            
            if (ShowConfirmationDialog(
                AppResources.GetString("DialogSystemClean", componentName), // ✅
                AppResources.GetString("ConfirmSystemClean", componentName))) // ✅
            {
                await ExecuteSystemCleanup(component, cleaningMode);
            }
        }
        
        // تنظيف الشبكة
        private async void CleanNetwork(string component)
        {
            string componentName = GetNetworkComponentName(component);
            
            if (ShowConfirmationDialog(
                AppResources.GetString("DialogNetworkClean", componentName), // ✅
                AppResources.GetString("ConfirmNetworkClean", componentName))) // ✅
            {
                await ExecuteNetworkCleanup(component);
            }
        }
        
        #endregion

        #region Helper Methods
        
        /// <summary>
        /// تحديث عرض الإحصائيات
        /// </summary>
        private void UpdateStatisticsDisplay()
        {
            UpdateStatsGrid();
        }
        
        /// <summary>
        /// تحديث شبكة الإحصائيات
        /// </summary>
        private void UpdateStatsGrid()
        {
            if (statsGrid.InvokeRequired)
            {
                statsGrid.Invoke(new Action(UpdateStatsGrid));
                return;
            }
            
            statsGrid.Rows[0].Cells[1].Value = FormatBytes(_totalSpaceFreed);
            statsGrid.Rows[1].Cells[1].Value = _totalFilesDeleted.ToString();
            statsGrid.Rows[2].Cells[1].Value = _lastCleanTime == DateTime.MinValue 
                ? AppResources.GetString("StatusNotPerformed") // ✅
                : _lastCleanTime.ToString("HH:mm:ss");
            statsGrid.Rows[3].Cells[1].Value = FormatRuntime(_totalRuntime);
            statsGrid.Rows[4].Cells[1].Value = AppResources.GetString("StatusActive"); // ✅
        }
        
        /// <summary>
        /// تحديث عرض وقت التشغيل
        /// </summary>
        private void UpdateRuntimeDisplay()
        {
            if (splitterStatusLabel != null)
            {
                splitterStatusLabel.Text = AppResources.GetString("StatusSplitter", mainSplitContainer.SplitterDistance); // ✅
            }
        }
        
        /// <summary>
        /// تحديث حالة الأزرار
        /// </summary>
        private void UpdateButtonStatus(string operation, bool isRunning)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => UpdateButtonStatus(operation, isRunning)));
                return;
            }
            
            // البحث عن الزر النشط وتحديثه
            foreach (Control control in GetAllControls(this))
            {
                if (control is Button button && button.Text.Contains(operation))
                {
                    if (isRunning)
                    {
                        button.BackColor = Color.Gold;
                        button.ForeColor = Color.Black;
                        button.Text = $"⏳ {button.Text.Replace("⏳ ", "").Replace("✅ ", "")}";
                        button.Enabled = false;
                    }
                    else
                    {
                        button.BackColor = _configService?.IsDarkMode == true ? DarkPrimary : LightPrimary;
                        button.ForeColor = Color.White;
                        button.Text = $"✅ {button.Text.Replace("⏳ ", "").Replace("✅ ", "")}";
                        
                        // إعادة التمكين بعد تأخير
                        Task.Delay(1000).ContinueWith(_ =>
                        {
                            this.Invoke(new Action(() =>
                            {
                                button.Text = button.Text.Replace("✅ ", "");
                                button.Enabled = true;
                            }));
                        });
                    }
                    break;
                }
            }
        }
        
        /// <summary>
        /// تحديث حالة الأزرار النشطة
        /// </summary>
        private void UpdateActiveButtonStatus()
        {
            // هذه الوظيفة تحافظ على تحديث حالة الأزرار
        }
        
        /// <summary>
        /// الحصول على جميع عناصر التحكم
        /// </summary>
        private List<Control> GetAllControls(Control container)
        {
            var controls = new List<Control>();
            
            foreach (Control control in container.Controls)
            {
                controls.Add(control);
                if (control.HasChildren)
                {
                    controls.AddRange(GetAllControls(control));
                }
            }
            
            return controls;
        }
        
        /// <summary>
        /// عرض حوار تأكيد
        /// </summary>
        private bool ShowConfirmationDialog(string title, string message)
        {
            return MessageBox.Show(message, title, 
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }
        
        /// <summary>
        /// الحصول على اسم المكون
        /// </summary>
        private string GetComponentName(string component)
        {
            return component switch
            {
                "TempFiles" => AppResources.GetString("ComponentTempFiles"), // ✅
                "RecycleBin" => AppResources.GetString("ComponentRecycleBin"), // ✅
                "LogFiles" => AppResources.GetString("ComponentLogFiles"), // ✅
                "All" => AppResources.GetString("ComponentAllSystem"), // ✅
                _ => component
            };
        }
        
        /// <summary>
        /// الحصول على اسم مكون الشبكة
        /// </summary>
        private string GetNetworkComponentName(string component)
        {
            return component switch
            {
                "DNSCache" => AppResources.GetString("ComponentDNSCache"), // ✅
                "ProxySettings" => AppResources.GetString("ComponentProxySettings"), // ✅
                "All" => AppResources.GetString("ComponentAllNetwork"), // ✅
                _ => component
            };
        }
        
        /// <summary>
        /// الحصول على وضع التنظيف من الإعدادات
        /// </summary>
        private string GetCleaningModeFromConfig()
        {
            return _configService?.Cleaning.DefaultMode ?? "Standard";
        }
        
        /// <summary>
        /// تحويل وضع التنظيف من نص إلى enum
        /// </summary>
        private CleanerService.CleaningMode ParseCleaningMode(string mode)
        {
            return mode switch
            {
                "Light" => CleanerService.CleaningMode.Light,
                "Standard" => CleanerService.CleaningMode.Standard,
                "Aggressive" => CleanerService.CleaningMode.Aggressive,
                _ => CleanerService.CleaningMode.Standard
            };
        }
        
        /// <summary>
        /// تنسيق البايتات
        /// </summary>
        private string FormatBytes(long bytes)
        {
            string[] sizes = { 
                AppResources.GetString("UnitBytes"), // ✅
                AppResources.GetString("UnitKB"), // ✅
                AppResources.GetString("UnitMB"), // ✅
                AppResources.GetString("UnitGB"), // ✅
                AppResources.GetString("UnitTB") // ✅
            };
            
            double len = bytes;
            int order = 0;
            
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            
            return string.Format("{0:0.##} {1}", len, sizes[order]);
        }
        
        /// <summary>
        /// تنسيق وقت التشغيل
        /// </summary>
        private string FormatRuntime(TimeSpan runtime)
        {
            if (runtime.TotalHours >= 1)
                return AppResources.GetString("TimeFormatHours", 
                    (int)runtime.TotalHours, runtime.Minutes, runtime.Seconds); // ✅
            else if (runtime.TotalMinutes >= 1)
                return AppResources.GetString("TimeFormatMinutes", 
                    runtime.Minutes, runtime.Seconds); // ✅
            else
                return AppResources.GetString("TimeFormatSeconds", 
                    runtime.Seconds); // ✅
        }
        
        #endregion

        #region Logging Methods
        
        /// <summary>
        /// إضافة رسالة إلى سجل التنفيذ
        /// </summary>
        private void AddLog(string message, LogLevel level)
        {
            if (executionLog.InvokeRequired)
            {
                executionLog.Invoke(new Action(() => AddLog(message, level)));
                return;
            }
            
            // إضافة الطابع الزمني
            string timestamp = DateTime.Now.ToString("HH:mm:ss");
            string logEntry = $"[{timestamp}] {message}";
            
            // تلوين بناءً على مستوى السجل
            executionLog.SelectionStart = executionLog.TextLength;
            executionLog.SelectionLength = 0;
            
            Color logColor = level switch
            {
                LogLevel.Info => _configService?.IsDarkMode == true ? Color.LightGray : Color.DarkGray,
                LogLevel.Success => Color.Green,
                LogLevel.Warning => Color.Orange,
                LogLevel.Error => Color.Red,
                _ => _configService?.IsDarkMode == true ? Color.White : Color.Black
            };
            
            executionLog.SelectionColor = logColor;
            executionLog.AppendText(logEntry + Environment.NewLine);
            executionLog.ScrollToCaret();
            
            // تحديث شريط الحالة
            statusLabel.Text = message;
            
            // تسجيل في خدمة السجلات
            if (_loggerService != null)
            {
                switch (level)
                {
                    case LogLevel.Info:
                        _loggerService.LogInfo(message, "MainForm");
                        break;
                    case LogLevel.Success:
                        _loggerService.LogSuccess(message, "MainForm");
                        break;
                    case LogLevel.Warning:
                        _loggerService.LogWarning(message, "MainForm");
                        break;
                    case LogLevel.Error:
                        _loggerService.LogError(message, "MainForm");
                        break;
                }
            }
        }
        
        /// <summary>
        /// تمييز الزر النشط (مؤشر الأمر المنفذ)
        /// </summary>
        private void HighlightActiveButton(Button activeButton)
        {
            // إعادة تعيين الزر السابق
            if (lastActiveButton != null)
            {
                lastActiveButton.BackColor = _configService?.IsDarkMode == true ? DarkPrimary : LightPrimary;
                lastActiveButton.Font = new Font(lastActiveButton.Font, FontStyle.Regular);
                lastActiveButton.Text = lastActiveButton.Text.Replace("⏳ ", "").Replace("✅ ", "");
            }
            
            // تمييز الزر الجديد
            activeButton.BackColor = Color.Gold;
            activeButton.ForeColor = Color.Black;
            activeButton.Font = new Font(activeButton.Font, FontStyle.Bold);
            activeButton.Text = "⏳ " + activeButton.Text.Replace("⏳ ", "").Replace("✅ ", "");
            
            // حفظ المرجع
            lastActiveButton = activeButton;
            
            // إضافة للسجل
            AddLog(AppResources.GetString("LogCommandExecuted", 
                activeButton.Text.Replace("⏳ ", "")), LogLevel.Info); // ✅
        }
        
        /// <summary>
        /// تحديث حالة المقسم في شريط الحالة
        /// </summary>
        private void UpdateSplitterStatus()
        {
            if (splitterStatusLabel != null)
            {
                splitterStatusLabel.Text = AppResources.GetString("StatusSplitter", 
                    mainSplitContainer.SplitterDistance); // ✅
            }
        }
        
        /// <summary>
        /// حفظ السجل إلى ملف
        /// </summary>
        private void SaveLog()
        {
            using (SaveFileDialog saveDialog = new SaveFileDialog())
            {
                saveDialog.Filter = "ملف نصي (*.txt)|*.txt|ملف HTML (*.html)|*.html|ملف CSV (*.csv)|*.csv";
                saveDialog.Title = "حفظ سجل التنفيذ";
                saveDialog.DefaultExt = "txt";
                
                if (saveDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        if (_loggerService != null)
                        {
                            _loggerService.SaveLog(saveDialog.FileName);
                            AddLog(AppResources.GetString("LogSaveSuccess", saveDialog.FileName), LogLevel.Success); // ✅
                        }
                        else
                        {
                            File.WriteAllText(saveDialog.FileName, executionLog.Text, System.Text.Encoding.UTF8);
                            AddLog(AppResources.GetString("LogSaveSuccess", saveDialog.FileName), LogLevel.Success); // ✅
                        }
                    }
                    catch (Exception ex)
                    {
                        AddLog(AppResources.GetString("LogSaveFailed", ex.Message), LogLevel.Error); // ✅
                    }
                }
            }
        }
        
        /// <summary>
        /// مسح سجل التنفيذ
        /// </summary>
        private void ClearLog()
        {
            if (MessageBox.Show(
                AppResources.GetString("ConfirmClearLog"), // ✅
                AppResources.GetString("DialogClearLog"), // ✅
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                executionLog.Clear();
                AddLog(AppResources.GetString("LogClearingLog"), LogLevel.Warning); // ✅
                
                if (_loggerService != null)
                {
                    _loggerService.ClearLog();
                }
            }
        }
        
        #endregion

        #region Theme Management
        
        /// <summary>
        /// تطبيق الثيم الحالي
        /// </summary>
        private void ApplyTheme()
        {
            if (_configService == null) return;
            
            this.BackColor = _configService.IsDarkMode ? DarkBackground : LightBackground;
            this.ForeColor = _configService.IsDarkMode ? DarkText : LightText;
            
            ApplyThemeToControls(this.Controls);
            UpdateThemeStatus();
        }
        
        /// <summary>
        /// تطبيق الثيم على جميع عناصر التحكم
        /// </summary>
        private void ApplyThemeToControls(Control.ControlCollection controls)
        {
            if (_configService == null) return;
            
            bool isDark = _configService.IsDarkMode;
            
            foreach (Control control in controls)
            {
                if (control is Panel || control is GroupBox || control is TabPage)
                {
                    control.BackColor = isDark ? DarkPanel : LightPanel;
                    control.ForeColor = isDark ? DarkText : LightText;
                }
                else if (control is Button btn)
                {
                    if (!btn.Text.Contains("💾") && !btn.Text.Contains("✅"))
                    {
                        btn.BackColor = isDark ? DarkPrimary : LightPrimary;
                        btn.ForeColor = Color.White;
                    }
                }
                else if (control is Label label)
                {
                    label.BackColor = Color.Transparent;
                    label.ForeColor = isDark ? DarkText : LightText;
                }
                else if (control is RichTextBox rtb)
                {
                    rtb.BackColor = isDark ? Color.FromArgb(60, 60, 60) : Color.White;
                    rtb.ForeColor = isDark ? Color.White : Color.Black;
                }
                else if (control is DataGridView dgv)
                {
                    dgv.BackgroundColor = isDark ? DarkPanel : LightPanel;
                    dgv.ForeColor = isDark ? DarkText : LightText;
                    dgv.GridColor = isDark ? DarkBorder : LightBorder;
                    dgv.ColumnHeadersDefaultCellStyle.BackColor = isDark ? Color.FromArgb(60, 60, 60) : Color.FromArgb(240, 240, 240);
                    dgv.ColumnHeadersDefaultCellStyle.ForeColor = isDark ? Color.White : Color.Black;
                    dgv.RowsDefaultCellStyle.BackColor = isDark ? DarkPanel : LightPanel;
                    dgv.RowsDefaultCellStyle.ForeColor = isDark ? DarkText : LightText;
                }
                else if (control is MenuStrip menu)
                {
                    menu.BackColor = isDark ? Color.FromArgb(45, 45, 45) : SystemColors.MenuBar;
                    Color menuColor = isDark ? Color.Yellow : Color.Black;
                    menu.ForeColor = menuColor;
                    foreach (ToolStripItem item in menu.Items)
                    {
                        ApplyThemeToToolStripItem(item, menuColor);
                    }
                }
                else if (control is StatusStrip status)
                {
                    status.BackColor = isDark ? Color.FromArgb(45, 45, 45) : SystemColors.Control;
                    status.ForeColor = isDark ? Color.White : SystemColors.ControlText;
                    
                    if (copyrightLabel != null)
                    {
                        copyrightLabel.ForeColor = isDark ? Color.Gold : Color.DarkBlue;
                    }
                }
                
                if (control.HasChildren)
                {
                    ApplyThemeToControls(control.Controls);
                }
            }
        }
        
        /// <summary>
        /// تطبيق اللون المحدد على عناصر القوائم بشكل متكرر
        /// </summary>
        private void ApplyThemeToToolStripItem(ToolStripItem item, Color color)
        {
            item.ForeColor = color;
            
            if (item is ToolStripMenuItem menuItem)
            {
                foreach (ToolStripItem subItem in menuItem.DropDownItems)
                {
                    ApplyThemeToToolStripItem(subItem, color);
                }
            }
        }
        
        /// <summary>
        /// تحديث حالة الثيم في شريط الحالة
        /// </summary>
        private void UpdateThemeStatus()
        {
            if (themeStatusLabel != null && _configService != null)
            {
                themeStatusLabel.Text = _configService.IsDarkMode 
                    ? AppResources.GetString("StatusDarkMode") // ✅
                    : AppResources.GetString("StatusLightMode"); // ✅
            }
        }
        
        /// <summary>
        /// تبديل إلى الوضع الفاتح
        /// </summary>
        private void SwitchToLightMode()
        {
            if (_configService != null)
            {
                _configService.UpdateTheme(false);
                ApplyTheme();
                AddLog(AppResources.GetString("LogSwitchedToLight"), LogLevel.Info); // ✅
            }
        }
        
        /// <summary>
        /// تبديل إلى الوضع الداكن
        /// </summary>
        private void SwitchToDarkMode()
        {
            if (_configService != null)
            {
                _configService.UpdateTheme(true);
                ApplyTheme();
                AddLog(AppResources.GetString("LogSwitchedToDark"), LogLevel.Info); // ✅
            }
        }
        
        #endregion

        #region Form Events
        
        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (MessageBox.Show(
                AppResources.GetString("ConfirmExit"), // ✅
                AppResources.GetString("DialogExit"), // ✅
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
            {
                e.Cancel = true;
            }
            else
            {
                AddLog(AppResources.GetString("LogClosingApp"), LogLevel.Info); // ✅
                
                // إيقاف المؤقتات
                _runtimeTimer?.Stop();
                _uiUpdateTimer?.Stop();
                
                // حفظ السجل النهائي
                if (_loggerService != null)
                {
                    _loggerService.LogInfo("تم إغلاق التطبيق", "MainForm");
                }
            }
        }
        
        private void MainForm_Resize(object sender, EventArgs e)
        {
            UpdateSplitterStatus();
        }
        
        private void ExitApplication()
        {
            this.Close();
        }
        
        private void ShowAbout()
        {
            string aboutMessage = AppResources.GetString("InfoAbout") + 
                                 "\n\n" + "حقوق الملكية: محمد العمر 2025 ©";
            MessageBox.Show(
                aboutMessage,
                AppResources.GetString("MenuAbout"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        
        private void ShowHelp()
        {
            MessageBox.Show(
                AppResources.GetString("InfoHelp"), // ✅
                AppResources.GetString("MenuUserGuide"), // ✅
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        
        #endregion

        #region Command Execution Methods (Placeholders للواجهات الفرعية)
        
        // هذه الدوال مؤقتة - سيتم ربطها بالواجهات الفرعية لاحقاً
        
        private void StartQuickScan()
        {
            AddLog(AppResources.GetString("LogStartingQuickScan"), LogLevel.Info); // ✅
            SimulateProgress("مسح سريع");
        }
        
        private void StartAdvancedScan()
        {
            AddLog(AppResources.GetString("LogStartingAdvancedScan"), LogLevel.Info); // ✅
            SimulateProgress("مسح متقدم");
        }
        
        private void FindDuplicates()
        {
            AddLog(AppResources.GetString("LogFindingDuplicates"), LogLevel.Info); // ✅
            SimulateProgress("بحث مكررات");
        }
        
        private void GenerateQuickReport()
        {
            AddLog(AppResources.GetString("LogGeneratingQuickReport"), LogLevel.Info); // ✅
            SimulateProgress("تقرير سريع");
        }
        
        private void GenerateReport()
        {
            AddLog(AppResources.GetString("LogGeneratingReport"), LogLevel.Info); // ✅
            SimulateProgress("تقرير جديد");
        }
        
        private void ViewReportHistory()
        {
            AddLog(AppResources.GetString("LogLoadingHistory"), LogLevel.Info); // ✅
            SimulateProgress("سجل التقارير");
        }
        
        private void ExportReport()
        {
            AddLog(AppResources.GetString("LogExportingReport"), LogLevel.Info); // ✅
            SimulateProgress("تصدير تقرير");
        }
        
        private void OpenAppSettings()
        {
            AddLog(AppResources.GetString("LogOpeningAppSettings"), LogLevel.Info); // ✅
            
            using (var settingsForm = new SettingsForm(_configService, _loggerService))
            {
                if (settingsForm.ShowDialog() == DialogResult.OK)
                {
                    ApplyTheme();
                    AddLog("تم حفظ وتطبيق الإعدادات الجديدة بنجاح", LogLevel.Success);
                }
            }
        }
        
        private void OpenThemeSettings()
        {
            AddLog(AppResources.GetString("LogOpeningThemeSettings"), LogLevel.Info); // ✅
            
            using (var settingsForm = new SettingsForm(_configService, _loggerService))
            {
                settingsForm.SelectTab(2); // تبويب المظهر
                if (settingsForm.ShowDialog() == DialogResult.OK)
                {
                    ApplyTheme();
                }
            }
        }
        
        private void OpenBackupSettings()
        {
            AddLog(AppResources.GetString("LogOpeningBackupSettings"), LogLevel.Info); // ✅
            
            using (var settingsForm = new SettingsForm(_configService, _loggerService))
            {
                settingsForm.SelectTab(1); // تبويب التنظيف (يحتوي على خيارات النسخ)
                settingsForm.ShowDialog();
            }
        }
        
        private void OpenUserGuide()
        {
            AddLog(AppResources.GetString("LogOpeningUserGuide"), LogLevel.Info); // ✅
            ShowHelp();
        }
        
        private void OpenAbout()
        {
            AddLog(AppResources.GetString("LogOpeningAbout"), LogLevel.Info); // ✅
            ShowAbout();
        }
        
        private void OpenSupport()
        {
            MessageBox.Show(
                AppResources.GetString("InfoSupport"), // ✅
                AppResources.GetString("MenuSupport"), // ✅
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            
            AddLog(AppResources.GetString("LogOpeningSupport"), LogLevel.Info); // ✅
        }
        
        /// <summary>
        /// محاكاة التقدم (للاختبار)
        /// </summary>
        private void SimulateProgress(string operation)
        {
            Task.Run(async () =>
            {
                for (int i = 1; i <= 5; i++)
                {
                    await Task.Delay(500);
                    AddLog($"{operation}: الخطوة {i}/5 مكتملة", LogLevel.Info);
                }
                
                // بيانات وهمية
                Random rnd = new Random();
                long freedSpace = rnd.Next(100, 5000) * 1024 * 1024;
                int deletedFiles = rnd.Next(50, 500);
                
                _totalSpaceFreed += freedSpace;
                _totalFilesDeleted += deletedFiles;
                
                UpdateStatisticsDisplay();
                AddLog($"{operation}: تم التنفيذ بنجاح", LogLevel.Success);
                AddLog($"المساحة المحررة: {FormatBytes(freedSpace)}", LogLevel.Info);
                AddLog($"الملفات المحذوفة: {deletedFiles}", LogLevel.Info);
                
                // إزالة المؤشر من الزر
                if (lastActiveButton != null)
                {
                    this.Invoke(new Action(() =>
                    {
                        lastActiveButton.Text = "✅ " + lastActiveButton.Text.Replace("⏳ ", "");
                        Task.Delay(1000).ContinueWith(_ =>
                        {
                            this.Invoke(new Action(() =>
                            {
                                lastActiveButton.BackColor = _configService?.IsDarkMode == true ? DarkPrimary : LightPrimary;
                                lastActiveButton.ForeColor = Color.White;
                                lastActiveButton.Font = new Font(lastActiveButton.Font, FontStyle.Regular);
                                lastActiveButton.Text = lastActiveButton.Text.Replace("✅ ", "");
                            }));
                        });
                    }));
                }
            });
        }
        
        #endregion

        #region Enums
        
        /// <summary>
        /// مستوى السجل
        /// </summary>
        public enum LogLevel
        {
            Info,
            Success,
            Warning,
            Error
        }
        
        #endregion
    }
}
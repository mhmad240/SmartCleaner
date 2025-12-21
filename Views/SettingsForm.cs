using System;
using System.Drawing;
using System.Windows.Forms;
using SmartCleaner.Services;

namespace SmartCleaner.Views
{
    /// <summary>
    /// نافذة الإعدادات المتقدمة
    /// </summary>
    public partial class SettingsForm : Form
    {
        #region Fields
        
        private readonly ConfigService _configService;
        private readonly ILoggerService _loggerService;
        
        // عناصر التحكم
        private TabControl settingsTabControl;
        private Button btnSave;
        private Button btnCancel;
        private Button btnReset;
        
        // إعدادات مؤقتة للتغييرات
        private ConfigService.AppConfig _tempConfig;
        
        #endregion

        #region Constructor
        
        public SettingsForm(ConfigService configService, ILoggerService loggerService)
        {
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
            _loggerService = loggerService ?? throw new ArgumentNullException(nameof(loggerService));
            
            InitializeComponent();
            LoadCurrentSettings();
            ApplyTheme();
            
            _loggerService.LogInfo("تم فتح نافذة الإعدادات", "SettingsForm");
        }
        
        #endregion

        #region Public Methods

        public void SelectTab(int index)
        {
            if (settingsTabControl != null && index >= 0 && index < settingsTabControl.TabCount)
            {
                settingsTabControl.SelectedIndex = index;
            }
        }

        #endregion

        #region Initialization
        
        private void InitializeComponent()
        {
            // إعدادات النافذة
            this.Text = "⚙️ الإعدادات المتقدمة";
            this.Size = new Size(800, 600);
            this.StartPosition = FormStartPosition.CenterParent;
            this.MinimumSize = new Size(600, 400);
            this.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;
            
            // إنشاء TabControl للإعدادات
            CreateTabControl();
            
            // إنشاء أزرار التحكم
            CreateControlButtons();
            
            // معالجة إغلاق النافذة
            this.FormClosing += SettingsForm_FormClosing;
        }
        
        private void CreateTabControl()
        {
            settingsTabControl = new TabControl();
            settingsTabControl.Dock = DockStyle.Fill;
            settingsTabControl.Appearance = TabAppearance.FlatButtons;
            settingsTabControl.ItemSize = new Size(100, 30);
            settingsTabControl.SizeMode = TabSizeMode.Fixed;
            settingsTabControl.Padding = new Point(10, 3);
            
            // إنشاء التبويبات
            CreateGeneralTab();
            CreateCleaningTab();
            CreateThemeTab();
            CreateNetworkTab();
            CreateAdvancedTab();
            
            this.Controls.Add(settingsTabControl);
        }
        
        private void CreateGeneralTab()
        {
            TabPage generalTab = new TabPage("عام");
            generalTab.Padding = new Padding(10);
            
            // العنوان
            Label titleLabel = new Label();
            titleLabel.Text = "الإعدادات العامة";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.Location = new Point(10, 10);
            titleLabel.Size = new Size(300, 30);
            generalTab.Controls.Add(titleLabel);
            
            // اللغة
            Label lblLanguage = new Label();
            lblLanguage.Text = "اللغة:";
            lblLanguage.Location = new Point(10, 60);
            lblLanguage.Size = new Size(150, 25);
            generalTab.Controls.Add(lblLanguage);
            
            ComboBox cmbLanguage = new ComboBox();
            cmbLanguage.Name = "cmbLanguage";
            cmbLanguage.Location = new Point(170, 60);
            cmbLanguage.Size = new Size(200, 25);
            cmbLanguage.Items.AddRange(new string[] { "العربية (ar-SA)", "الإنجليزية (en-US)" });
            generalTab.Controls.Add(cmbLanguage);
            
            // التحديثات التلقائية
            CheckBox chkAutoUpdate = new CheckBox();
            chkAutoUpdate.Name = "chkAutoUpdate";
            chkAutoUpdate.Text = "تفعيل التحديثات التلقائية";
            chkAutoUpdate.Location = new Point(10, 100);
            chkAutoUpdate.Size = new Size(300, 25);
            generalTab.Controls.Add(chkAutoUpdate);
            
            // جمع الإحصائيات
            CheckBox chkStatistics = new CheckBox();
            chkStatistics.Name = "chkStatistics";
            chkStatistics.Text = "جمع إحصائيات الاستخدام";
            chkStatistics.Location = new Point(10, 140);
            chkStatistics.Size = new Size(300, 25);
            generalTab.Controls.Add(chkStatistics);
            
            // حجم السجل الأقصى
            Label lblMaxLogSize = new Label();
            lblMaxLogSize.Text = "الحجم الأقصى للسجل (MB):";
            lblMaxLogSize.Location = new Point(10, 180);
            lblMaxLogSize.Size = new Size(200, 25);
            generalTab.Controls.Add(lblMaxLogSize);
            
            NumericUpDown numMaxLogSize = new NumericUpDown();
            numMaxLogSize.Name = "numMaxLogSize";
            numMaxLogSize.Location = new Point(220, 180);
            numMaxLogSize.Size = new Size(150, 25);
            numMaxLogSize.Minimum = 10;
            numMaxLogSize.Maximum = 1000;
            numMaxLogSize.Increment = 10;
            generalTab.Controls.Add(numMaxLogSize);
            
            // أيام الاحتفاظ بالسجل
            Label lblLogRetention = new Label();
            lblLogRetention.Text = "أيام الاحتفاظ بالسجل:";
            lblLogRetention.Location = new Point(10, 220);
            lblLogRetention.Size = new Size(200, 25);
            generalTab.Controls.Add(lblLogRetention);
            
            NumericUpDown numLogRetention = new NumericUpDown();
            numLogRetention.Name = "numLogRetention";
            numLogRetention.Location = new Point(220, 220);
            numLogRetention.Size = new Size(150, 25);
            numLogRetention.Minimum = 1;
            numLogRetention.Maximum = 365;
            generalTab.Controls.Add(numLogRetention);
            
            settingsTabControl.TabPages.Add(generalTab);
        }
        
        private void CreateCleaningTab()
        {
            TabPage cleaningTab = new TabPage("التنظيف");
            cleaningTab.Padding = new Padding(10);
            
            // العنوان
            Label titleLabel = new Label();
            titleLabel.Text = "إعدادات التنظيف";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.Location = new Point(10, 10);
            titleLabel.Size = new Size(300, 30);
            cleaningTab.Controls.Add(titleLabel);
            
            // وضع التنظيف الافتراضي
            Label lblDefaultMode = new Label();
            lblDefaultMode.Text = "وضع التنظيف الافتراضي:";
            lblDefaultMode.Location = new Point(10, 60);
            lblDefaultMode.Size = new Size(200, 25);
            cleaningTab.Controls.Add(lblDefaultMode);
            
            ComboBox cmbDefaultMode = new ComboBox();
            cmbDefaultMode.Name = "cmbDefaultMode";
            cmbDefaultMode.Location = new Point(220, 60);
            cmbDefaultMode.Size = new Size(200, 25);
            cmbDefaultMode.Items.AddRange(new string[] { "خفيف", "قياسي", "مكثف" });
            cleaningTab.Controls.Add(cmbDefaultMode);
            
            // النسخ الاحتياطي
            CheckBox chkEnableBackup = new CheckBox();
            chkEnableBackup.Name = "chkEnableBackup";
            chkEnableBackup.Text = "تفعيل النسخ الاحتياطي قبل التنظيف";
            chkEnableBackup.Location = new Point(10, 100);
            chkEnableBackup.Size = new Size(300, 25);
            cleaningTab.Controls.Add(chkEnableBackup);
            
            // مجلد النسخ الاحتياطي
            Label lblBackupLocation = new Label();
            lblBackupLocation.Text = "مجلد النسخ الاحتياطي:";
            lblBackupLocation.Location = new Point(10, 140);
            lblBackupLocation.Size = new Size(200, 25);
            cleaningTab.Controls.Add(lblBackupLocation);
            
            TextBox txtBackupLocation = new TextBox();
            txtBackupLocation.Name = "txtBackupLocation";
            txtBackupLocation.Location = new Point(220, 140);
            txtBackupLocation.Size = new Size(300, 25);
            txtBackupLocation.ReadOnly = true;
            cleaningTab.Controls.Add(txtBackupLocation);
            
            Button btnBrowseBackup = new Button();
            btnBrowseBackup.Text = "استعراض...";
            btnBrowseBackup.Location = new Point(530, 140);
            btnBrowseBackup.Size = new Size(80, 25);
            btnBrowseBackup.Click += BtnBrowseBackup_Click;
            cleaningTab.Controls.Add(btnBrowseBackup);
            
            // أيام الاحتفاظ بالنسخ
            Label lblKeepBackupDays = new Label();
            lblKeepBackupDays.Text = "أيام الاحتفاظ بالنسخ:";
            lblKeepBackupDays.Location = new Point(10, 180);
            lblKeepBackupDays.Size = new Size(200, 25);
            cleaningTab.Controls.Add(lblKeepBackupDays);
            
            NumericUpDown numKeepBackupDays = new NumericUpDown();
            numKeepBackupDays.Name = "numKeepBackupDays";
            numKeepBackupDays.Location = new Point(220, 180);
            numKeepBackupDays.Size = new Size(150, 25);
            numKeepBackupDays.Minimum = 1;
            numKeepBackupDays.Maximum = 365;
            cleaningTab.Controls.Add(numKeepBackupDays);
            
            // التنظيف التلقائي عند التشغيل
            CheckBox chkAutoCleanOnStartup = new CheckBox();
            chkAutoCleanOnStartup.Name = "chkAutoCleanOnStartup";
            chkAutoCleanOnStartup.Text = "التنظيف التلقائي عند بدء التشغيل";
            chkAutoCleanOnStartup.Location = new Point(10, 220);
            chkAutoCleanOnStartup.Size = new Size(300, 25);
            cleaningTab.Controls.Add(chkAutoCleanOnStartup);
            
            // الإشعارات
            CheckBox chkEnableNotifications = new CheckBox();
            chkEnableNotifications.Name = "chkEnableNotifications";
            chkEnableNotifications.Text = "تفعيل الإشعارات";
            chkEnableNotifications.Location = new Point(10, 260);
            chkEnableNotifications.Size = new Size(300, 25);
            cleaningTab.Controls.Add(chkEnableNotifications);
            
            settingsTabControl.TabPages.Add(cleaningTab);
        }
        
        private void CreateThemeTab()
        {
            TabPage themeTab = new TabPage("المظهر");
            themeTab.Padding = new Padding(10);
            
            // العنوان
            Label titleLabel = new Label();
            titleLabel.Text = "إعدادات المظهر";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.Location = new Point(10, 10);
            titleLabel.Size = new Size(300, 30);
            themeTab.Controls.Add(titleLabel);
            
            // الوضع الداكن
            CheckBox chkDarkMode = new CheckBox();
            chkDarkMode.Name = "chkDarkMode";
            chkDarkMode.Text = "تفعيل الوضع الداكن";
            chkDarkMode.Location = new Point(10, 60);
            chkDarkMode.Size = new Size(300, 25);
            chkDarkMode.CheckedChanged += ChkDarkMode_CheckedChanged;
            themeTab.Controls.Add(chkDarkMode);
            
            // اللون الأساسي
            Label lblPrimaryColor = new Label();
            lblPrimaryColor.Text = "اللون الأساسي:";
            lblPrimaryColor.Location = new Point(10, 100);
            lblPrimaryColor.Size = new Size(150, 25);
            themeTab.Controls.Add(lblPrimaryColor);
            
            Panel colorPreview = new Panel();
            colorPreview.Name = "colorPreview";
            colorPreview.Location = new Point(170, 100);
            colorPreview.Size = new Size(50, 25);
            colorPreview.BorderStyle = BorderStyle.FixedSingle;
            colorPreview.BackColor = Color.FromArgb(0, 120, 215);
            colorPreview.Click += ColorPreview_Click;
            themeTab.Controls.Add(colorPreview);
            
            TextBox txtPrimaryColor = new TextBox();
            txtPrimaryColor.Name = "txtPrimaryColor";
            txtPrimaryColor.Location = new Point(230, 100);
            txtPrimaryColor.Size = new Size(100, 25);
            txtPrimaryColor.Text = "#0078D7";
            txtPrimaryColor.TextChanged += TxtPrimaryColor_TextChanged;
            themeTab.Controls.Add(txtPrimaryColor);
            
            // خط الواجهة
            Label lblFontName = new Label();
            lblFontName.Text = "خط الواجهة:";
            lblFontName.Location = new Point(10, 140);
            lblFontName.Size = new Size(150, 25);
            themeTab.Controls.Add(lblFontName);
            
            ComboBox cmbFontName = new ComboBox();
            cmbFontName.Name = "cmbFontName";
            cmbFontName.Location = new Point(170, 140);
            cmbFontName.Size = new Size(200, 25);
            cmbFontName.Items.AddRange(new string[] { "Segoe UI", "Tahoma", "Arial", "Microsoft Sans Serif" });
            themeTab.Controls.Add(cmbFontName);
            
            // حجم الخط
            Label lblFontSize = new Label();
            lblFontSize.Text = "حجم الخط:";
            lblFontSize.Location = new Point(10, 180);
            lblFontSize.Size = new Size(150, 25);
            themeTab.Controls.Add(lblFontSize);
            
            NumericUpDown numFontSize = new NumericUpDown();
            numFontSize.Name = "numFontSize";
            numFontSize.Location = new Point(170, 180);
            numFontSize.Size = new Size(100, 25);
            numFontSize.Minimum = 8;
            numFontSize.Maximum = 20;
            numFontSize.Value = 10;
            themeTab.Controls.Add(numFontSize);
            
            // معاينة السمة
            Button btnPreviewTheme = new Button();
            btnPreviewTheme.Text = "معاينة السمة";
            btnPreviewTheme.Location = new Point(10, 220);
            btnPreviewTheme.Size = new Size(150, 30);
            btnPreviewTheme.Click += BtnPreviewTheme_Click;
            themeTab.Controls.Add(btnPreviewTheme);
            
            settingsTabControl.TabPages.Add(themeTab);
        }
        
        private void CreateNetworkTab()
        {
            TabPage networkTab = new TabPage("الشبكة");
            networkTab.Padding = new Padding(10);
            
            // العنوان
            Label titleLabel = new Label();
            titleLabel.Text = "إعدادات الشبكة";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.Location = new Point(10, 10);
            titleLabel.Size = new Size(300, 30);
            networkTab.Controls.Add(titleLabel);
            
            // استخدام الوكيل
            CheckBox chkProxyEnabled = new CheckBox();
            chkProxyEnabled.Name = "chkProxyEnabled";
            chkProxyEnabled.Text = "تفعيل استخدام الوكيل";
            chkProxyEnabled.Location = new Point(10, 60);
            chkProxyEnabled.Size = new Size(300, 25);
            chkProxyEnabled.CheckedChanged += ChkProxyEnabled_CheckedChanged;
            networkTab.Controls.Add(chkProxyEnabled);
            
            // استخدام وكيل النظام
            CheckBox chkUseSystemProxy = new CheckBox();
            chkUseSystemProxy.Name = "chkUseSystemProxy";
            chkUseSystemProxy.Text = "استخدام وكيل النظام";
            chkUseSystemProxy.Location = new Point(10, 100);
            chkUseSystemProxy.Size = new Size(300, 25);
            networkTab.Controls.Add(chkUseSystemProxy);
            
            // عنوان الوكيل
            Label lblProxyAddress = new Label();
            lblProxyAddress.Text = "عنوان الوكيل:";
            lblProxyAddress.Location = new Point(10, 140);
            lblProxyAddress.Size = new Size(150, 25);
            networkTab.Controls.Add(lblProxyAddress);
            
            TextBox txtProxyAddress = new TextBox();
            txtProxyAddress.Name = "txtProxyAddress";
            txtProxyAddress.Location = new Point(170, 140);
            txtProxyAddress.Size = new Size(300, 25);
            networkTab.Controls.Add(txtProxyAddress);
            
            // منفذ الوكيل
            Label lblProxyPort = new Label();
            lblProxyPort.Text = "منفذ الوكيل:";
            lblProxyPort.Location = new Point(10, 180);
            lblProxyPort.Size = new Size(150, 25);
            networkTab.Controls.Add(lblProxyPort);
            
            NumericUpDown numProxyPort = new NumericUpDown();
            numProxyPort.Name = "numProxyPort";
            numProxyPort.Location = new Point(170, 180);
            numProxyPort.Size = new Size(150, 25);
            numProxyPort.Minimum = 1;
            numProxyPort.Maximum = 65535;
            networkTab.Controls.Add(numProxyPort);
            
            settingsTabControl.TabPages.Add(networkTab);
        }
        
        private void CreateAdvancedTab()
        {
            TabPage advancedTab = new TabPage("متقدم");
            advancedTab.Padding = new Padding(10);
            
            // العنوان
            Label titleLabel = new Label();
            titleLabel.Text = "الإعدادات المتقدمة";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.Location = new Point(10, 10);
            titleLabel.Size = new Size(300, 30);
            advancedTab.Controls.Add(titleLabel);
            
            // مسار البرامج النصية
            Label lblScriptsPath = new Label();
            lblScriptsPath.Text = "مسار البرامج النصية:";
            lblScriptsPath.Location = new Point(10, 60);
            lblScriptsPath.Size = new Size(200, 25);
            advancedTab.Controls.Add(lblScriptsPath);
            
            TextBox txtScriptsPath = new TextBox();
            txtScriptsPath.Name = "txtScriptsPath";
            txtScriptsPath.Location = new Point(220, 60);
            txtScriptsPath.Size = new Size(300, 25);
            advancedTab.Controls.Add(txtScriptsPath);
            
            Button btnBrowseScripts = new Button();
            btnBrowseScripts.Text = "استعراض...";
            btnBrowseScripts.Location = new Point(530, 60);
            btnBrowseScripts.Size = new Size(80, 25);
            btnBrowseScripts.Click += BtnBrowseScripts_Click;
            advancedTab.Controls.Add(btnBrowseScripts);
            
            // مسار السجلات
            Label lblLogsPath = new Label();
            lblLogsPath.Text = "مسار السجلات:";
            lblLogsPath.Location = new Point(10, 100);
            lblLogsPath.Size = new Size(200, 25);
            advancedTab.Controls.Add(lblLogsPath);
            
            TextBox txtLogsPath = new TextBox();
            txtLogsPath.Name = "txtLogsPath";
            txtLogsPath.Location = new Point(220, 100);
            txtLogsPath.Size = new Size(300, 25);
            advancedTab.Controls.Add(txtLogsPath);
            
            Button btnBrowseLogs = new Button();
            btnBrowseLogs.Text = "استعراض...";
            btnBrowseLogs.Location = new Point(530, 100);
            btnBrowseLogs.Size = new Size(80, 25);
            btnBrowseLogs.Click += BtnBrowseLogs_Click;
            advancedTab.Controls.Add(btnBrowseLogs);
            
            // مسار التقارير
            Label lblReportsPath = new Label();
            lblReportsPath.Text = "مسار التقارير:";
            lblReportsPath.Location = new Point(10, 140);
            lblReportsPath.Size = new Size(200, 25);
            advancedTab.Controls.Add(lblReportsPath);
            
            TextBox txtReportsPath = new TextBox();
            txtReportsPath.Name = "txtReportsPath";
            txtReportsPath.Location = new Point(220, 140);
            txtReportsPath.Size = new Size(300, 25);
            advancedTab.Controls.Add(txtReportsPath);
            
            Button btnBrowseReports = new Button();
            btnBrowseReports.Text = "استعراض...";
            btnBrowseReports.Location = new Point(530, 140);
            btnBrowseReports.Size = new Size(80, 25);
            btnBrowseReports.Click += BtnBrowseReports_Click;
            advancedTab.Controls.Add(btnBrowseReports);
            
            // استيراد الإعدادات
            Button btnImportSettings = new Button();
            btnImportSettings.Text = "استيراد الإعدادات...";
            btnImportSettings.Location = new Point(10, 180);
            btnImportSettings.Size = new Size(150, 30);
            btnImportSettings.Click += BtnImportSettings_Click;
            advancedTab.Controls.Add(btnImportSettings);
            
            // تصدير الإعدادات
            Button btnExportSettings = new Button();
            btnExportSettings.Text = "تصدير الإعدادات...";
            btnExportSettings.Location = new Point(170, 180);
            btnExportSettings.Size = new Size(150, 30);
            btnExportSettings.Click += BtnExportSettings_Click;
            advancedTab.Controls.Add(btnExportSettings);
            
            // إعادة التعيين
            Button btnResetAll = new Button();
            btnResetAll.Text = "إعادة تعيين الكل";
            btnResetAll.Location = new Point(330, 180);
            btnResetAll.Size = new Size(150, 30);
            btnResetAll.ForeColor = Color.Red;
            btnResetAll.Click += BtnResetAll_Click;
            advancedTab.Controls.Add(btnResetAll);
            
            settingsTabControl.TabPages.Add(advancedTab);
        }
        
        private void CreateControlButtons()
        {
            Panel buttonPanel = new Panel();
            buttonPanel.Dock = DockStyle.Bottom;
            buttonPanel.Height = 60;
            buttonPanel.Padding = new Padding(10);
            
            // زر الحفظ
            btnSave = new Button();
            btnSave.Text = "💾 حفظ";
            btnSave.Size = new Size(100, 40);
            btnSave.Location = new Point(500, 10);
            btnSave.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btnSave.BackColor = Color.FromArgb(0, 120, 215);
            btnSave.ForeColor = Color.White;
            btnSave.FlatStyle = FlatStyle.Flat;
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;
            buttonPanel.Controls.Add(btnSave);
            
            // زر الإلغاء
            btnCancel = new Button();
            btnCancel.Text = "🚫 إلغاء";
            btnCancel.Size = new Size(100, 40);
            btnCancel.Location = new Point(390, 10);
            btnCancel.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnCancel.Click += BtnCancel_Click;
            buttonPanel.Controls.Add(btnCancel);
            
            // زر إعادة التعيين
            btnReset = new Button();
            btnReset.Text = "🔄 إعادة تعيين";
            btnReset.Size = new Size(120, 40);
            btnReset.Location = new Point(260, 10);
            btnReset.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnReset.Click += BtnReset_Click;
            buttonPanel.Controls.Add(btnReset);
            
            this.Controls.Add(buttonPanel);
        }
        
        #endregion

        #region Event Handlers
        
        private void BtnBrowseBackup_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "اختر مجلد النسخ الاحتياطي";
                dialog.ShowNewFolderButton = true;
                
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    var txtBackupLocation = FindControl<TextBox>("txtBackupLocation");
                    if (txtBackupLocation != null)
                    {
                        txtBackupLocation.Text = dialog.SelectedPath;
                    }
                }
            }
        }
        
        private void ChkDarkMode_CheckedChanged(object sender, EventArgs e)
        {
            var chkDarkMode = sender as CheckBox;
            if (chkDarkMode != null)
            {
                _tempConfig.ThemeSettings.IsDarkMode = chkDarkMode.Checked;
            }
        }
        
        private void ColorPreview_Click(object sender, EventArgs e)
        {
            using (ColorDialog colorDialog = new ColorDialog())
            {
                colorDialog.Color = Color.FromArgb(0, 120, 215);
                colorDialog.FullOpen = true;
                
                if (colorDialog.ShowDialog() == DialogResult.OK)
                {
                    var colorPreview = FindControl<Panel>("colorPreview");
                    var txtPrimaryColor = FindControl<TextBox>("txtPrimaryColor");
                    
                    if (colorPreview != null && txtPrimaryColor != null)
                    {
                        colorPreview.BackColor = colorDialog.Color;
                        txtPrimaryColor.Text = ColorToHex(colorDialog.Color);
                    }
                }
            }
        }
        
        private void TxtPrimaryColor_TextChanged(object sender, EventArgs e)
        {
            var txtPrimaryColor = sender as TextBox;
            var colorPreview = FindControl<Panel>("colorPreview");
            
            if (txtPrimaryColor != null && colorPreview != null)
            {
                try
                {
                    Color color = ColorTranslator.FromHtml(txtPrimaryColor.Text);
                    colorPreview.BackColor = color;
                }
                catch
                {
                    // تجاهل الأخطاء في تنسيق الألوان
                }
            }
        }
        
        private void BtnPreviewTheme_Click(object sender, EventArgs e)
        {
            try
            {
                var chkDarkMode = FindControl<CheckBox>("chkDarkMode");
                var txtPrimaryColor = FindControl<TextBox>("txtPrimaryColor");
                
                if (chkDarkMode != null && txtPrimaryColor != null)
                {
                    bool isDarkMode = chkDarkMode.Checked;
                    Color primaryColor = ColorTranslator.FromHtml(txtPrimaryColor.Text);
                    
                    MessageBox.Show(
                        $"معاينة السمة:\n\nالوضع: {(isDarkMode ? "داكن" : "فاتح")}\nاللون الأساسي: {txtPrimaryColor.Text}",
                        "معاينة السمة",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"خطأ في معاينة السمة: {ex.Message}", "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        private void ChkProxyEnabled_CheckedChanged(object sender, EventArgs e)
        {
            var chkProxyEnabled = sender as CheckBox;
            var chkUseSystemProxy = FindControl<CheckBox>("chkUseSystemProxy");
            var txtProxyAddress = FindControl<TextBox>("txtProxyAddress");
            var numProxyPort = FindControl<NumericUpDown>("numProxyPort");
            
            bool enabled = chkProxyEnabled?.Checked ?? false;
            
            if (chkUseSystemProxy != null)
                chkUseSystemProxy.Enabled = enabled;
            
            if (txtProxyAddress != null)
                txtProxyAddress.Enabled = enabled;
            
            if (numProxyPort != null)
                numProxyPort.Enabled = enabled;
        }
        
        private void BtnBrowseScripts_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "اختر مجلد البرامج النصية";
                dialog.ShowNewFolderButton = true;
                
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    var txtScriptsPath = FindControl<TextBox>("txtScriptsPath");
                    if (txtScriptsPath != null)
                    {
                        txtScriptsPath.Text = dialog.SelectedPath;
                    }
                }
            }
        }
        
        private void BtnBrowseLogs_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "اختر مجلد السجلات";
                dialog.ShowNewFolderButton = true;
                
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    var txtLogsPath = FindControl<TextBox>("txtLogsPath");
                    if (txtLogsPath != null)
                    {
                        txtLogsPath.Text = dialog.SelectedPath;
                    }
                }
            }
        }
        
        private void BtnBrowseReports_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "اختر مجلد التقارير";
                dialog.ShowNewFolderButton = true;
                
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    var txtReportsPath = FindControl<TextBox>("txtReportsPath");
                    if (txtReportsPath != null)
                    {
                        txtReportsPath.Text = dialog.SelectedPath;
                    }
                }
            }
        }
        
        private void BtnImportSettings_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = "ملف الإعدادات (*.json)|*.json|كل الملفات (*.*)|*.*";
                dialog.Title = "استيراد الإعدادات";
                
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        _configService.ImportConfig(dialog.FileName);
                        LoadCurrentSettings();
                        
                        MessageBox.Show("تم استيراد الإعدادات بنجاح", "نجاح", 
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"فشل استيراد الإعدادات: {ex.Message}", "خطأ", 
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
        
        private void BtnExportSettings_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Filter = "ملف الإعدادات (*.json)|*.json";
                dialog.Title = "تصدير الإعدادات";
                dialog.DefaultExt = "json";
                
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        SaveSettingsToTemp();
                        _configService.ExportConfig(dialog.FileName);
                        
                        MessageBox.Show("تم تصدير الإعدادات بنجاح", "نجاح", 
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"فشل تصدير الإعدادات: {ex.Message}", "خطأ", 
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
        
        private void BtnResetAll_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("هل تريد إعادة تعيين جميع الإعدادات إلى الافتراضية؟\nسيتم فقدان جميع التغييرات.",
                "تأكيد إعادة التعيين", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                _configService.ResetToDefaults();
                LoadCurrentSettings();
                
                MessageBox.Show("تم إعادة تعيين جميع الإعدادات", "نجاح", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        
        private void BtnSave_Click(object sender, EventArgs e)
        {
            try
            {
                SaveSettingsToTemp();
                ApplySettingsFromTemp();
                
                _configService.SaveConfig();
                _loggerService.LogSuccess("تم حفظ الإعدادات", "SettingsForm");
                
                MessageBox.Show("تم حفظ الإعدادات بنجاح", "نجاح", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل حفظ الإعدادات: {ex.Message}", "SettingsForm");
                MessageBox.Show($"فشل حفظ الإعدادات: {ex.Message}", "خطأ", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        private void BtnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
        
        private void BtnReset_Click(object sender, EventArgs e)
        {
            LoadCurrentSettings();
            MessageBox.Show("تم إعادة تعيين التغييرات الحالية", "إعادة التعيين", 
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        
        private void SettingsForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (this.DialogResult != DialogResult.OK && this.DialogResult != DialogResult.Cancel)
            {
                if (MessageBox.Show("هل تريد حفظ التغييرات قبل الخروج؟", "تأكيد الخروج",
                    MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    BtnSave_Click(sender, e);
                }
                else if (DialogResult == DialogResult.Cancel)
                {
                    e.Cancel = true;
                }
            }
        }
        
        #endregion

        #region Settings Management
        
        private void LoadCurrentSettings()
        {
            _tempConfig = CloneConfig(_configService);
            
            // تحميل الإعدادات العامة
            LoadGeneralSettings();
            
            // تحميل إعدادات التنظيف
            LoadCleaningSettings();
            
            // تحميل إعدادات المظهر
            LoadThemeSettings();
            
            // تحميل إعدادات الشبكة
            LoadNetworkSettings();
            
            // تحميل الإعدادات المتقدمة
            LoadAdvancedSettings();
        }
        
        private void LoadGeneralSettings()
        {
            var cmbLanguage = FindControl<ComboBox>("cmbLanguage");
            var chkAutoUpdate = FindControl<CheckBox>("chkAutoUpdate");
            var chkStatistics = FindControl<CheckBox>("chkStatistics");
            var numMaxLogSize = FindControl<NumericUpDown>("numMaxLogSize");
            var numLogRetention = FindControl<NumericUpDown>("numLogRetention");
            
            if (cmbLanguage != null)
                cmbLanguage.SelectedItem = _tempConfig.GeneralSettings.Language == "ar-SA" ? "العربية (ar-SA)" : "الإنجليزية (en-US)";
            
            if (chkAutoUpdate != null)
                chkAutoUpdate.Checked = _tempConfig.GeneralSettings.EnableAutoUpdate;
            
            if (chkStatistics != null)
                chkStatistics.Checked = _tempConfig.GeneralSettings.EnableStatistics;
            
            if (numMaxLogSize != null)
                numMaxLogSize.Value = _tempConfig.GeneralSettings.MaxLogSizeMB;
            
            if (numLogRetention != null)
                numLogRetention.Value = _tempConfig.GeneralSettings.LogRetentionDays;
        }
        
        private void LoadCleaningSettings()
        {
            var cmbDefaultMode = FindControl<ComboBox>("cmbDefaultMode");
            var chkEnableBackup = FindControl<CheckBox>("chkEnableBackup");
            var txtBackupLocation = FindControl<TextBox>("txtBackupLocation");
            var numKeepBackupDays = FindControl<NumericUpDown>("numKeepBackupDays");
            var chkAutoCleanOnStartup = FindControl<CheckBox>("chkAutoCleanOnStartup");
            var chkEnableNotifications = FindControl<CheckBox>("chkEnableNotifications");
            
            if (cmbDefaultMode != null)
                cmbDefaultMode.SelectedIndex = _tempConfig.CleaningSettings.DefaultMode switch
                {
                    "Light" => 0,
                    "Standard" => 1,
                    "Aggressive" => 2,
                    _ => 1
                };
            
            if (chkEnableBackup != null)
                chkEnableBackup.Checked = _tempConfig.CleaningSettings.EnableBackup;
            
            if (txtBackupLocation != null)
                txtBackupLocation.Text = _tempConfig.CleaningSettings.BackupLocation;
            
            if (numKeepBackupDays != null)
                numKeepBackupDays.Value = _tempConfig.CleaningSettings.KeepBackupDays;
            
            if (chkAutoCleanOnStartup != null)
                chkAutoCleanOnStartup.Checked = _tempConfig.CleaningSettings.AutoCleanOnStartup;
            
            if (chkEnableNotifications != null)
                chkEnableNotifications.Checked = _tempConfig.CleaningSettings.EnableNotifications;
        }
        
        private void LoadThemeSettings()
        {
            var chkDarkMode = FindControl<CheckBox>("chkDarkMode");
            var colorPreview = FindControl<Panel>("colorPreview");
            var txtPrimaryColor = FindControl<TextBox>("txtPrimaryColor");
            var cmbFontName = FindControl<ComboBox>("cmbFontName");
            var numFontSize = FindControl<NumericUpDown>("numFontSize");
            
            if (chkDarkMode != null)
                chkDarkMode.Checked = _tempConfig.ThemeSettings.IsDarkMode;
            
            if (colorPreview != null && txtPrimaryColor != null)
            {
                try
                {
                    Color color = ColorTranslator.FromHtml(_tempConfig.ThemeSettings.PrimaryColor);
                    colorPreview.BackColor = color;
                    txtPrimaryColor.Text = _tempConfig.ThemeSettings.PrimaryColor;
                }
                catch
                {
                    colorPreview.BackColor = Color.FromArgb(0, 120, 215);
                    txtPrimaryColor.Text = "#0078D7";
                }
            }
            
            if (cmbFontName != null)
                cmbFontName.SelectedItem = _tempConfig.ThemeSettings.FontName;
            
            if (numFontSize != null)
                numFontSize.Value = _tempConfig.ThemeSettings.FontSize;
        }
        
        private void LoadNetworkSettings()
        {
            var chkProxyEnabled = FindControl<CheckBox>("chkProxyEnabled");
            var chkUseSystemProxy = FindControl<CheckBox>("chkUseSystemProxy");
            var txtProxyAddress = FindControl<TextBox>("txtProxyAddress");
            var numProxyPort = FindControl<NumericUpDown>("numProxyPort");
            
            if (chkProxyEnabled != null)
                chkProxyEnabled.Checked = _tempConfig.NetworkSettings.ProxyEnabled;
            
            if (chkUseSystemProxy != null)
            {
                chkUseSystemProxy.Checked = _tempConfig.NetworkSettings.UseSystemProxy;
                chkUseSystemProxy.Enabled = chkProxyEnabled?.Checked ?? false;
            }
            
            if (txtProxyAddress != null)
            {
                txtProxyAddress.Text = _tempConfig.NetworkSettings.ProxyAddress;
                txtProxyAddress.Enabled = chkProxyEnabled?.Checked ?? false;
            }
            
            if (numProxyPort != null)
            {
                numProxyPort.Value = _tempConfig.NetworkSettings.ProxyPort;
                numProxyPort.Enabled = chkProxyEnabled?.Checked ?? false;
            }
        }
        
        private void LoadAdvancedSettings()
        {
            var txtScriptsPath = FindControl<TextBox>("txtScriptsPath");
            var txtLogsPath = FindControl<TextBox>("txtLogsPath");
            var txtReportsPath = FindControl<TextBox>("txtReportsPath");
            
            if (txtScriptsPath != null)
                txtScriptsPath.Text = _tempConfig.ScriptsDirectory;
            
            if (txtLogsPath != null)
                txtLogsPath.Text = _tempConfig.LogsDirectory;
            
            if (txtReportsPath != null)
                txtReportsPath.Text = _tempConfig.ReportsDirectory;
        }
        
        private void SaveSettingsToTemp()
        {
            // حفظ الإعدادات العامة
            var cmbLanguage = FindControl<ComboBox>("cmbLanguage");
            var chkAutoUpdate = FindControl<CheckBox>("chkAutoUpdate");
            var chkStatistics = FindControl<CheckBox>("chkStatistics");
            var numMaxLogSize = FindControl<NumericUpDown>("numMaxLogSize");
            var numLogRetention = FindControl<NumericUpDown>("numLogRetention");
            
            if (cmbLanguage != null)
                _tempConfig.GeneralSettings.Language = cmbLanguage.SelectedItem.ToString().Contains("ar-SA") ? "ar-SA" : "en-US";
            
            if (chkAutoUpdate != null)
                _tempConfig.GeneralSettings.EnableAutoUpdate = chkAutoUpdate.Checked;
            
            if (chkStatistics != null)
                _tempConfig.GeneralSettings.EnableStatistics = chkStatistics.Checked;
            
            if (numMaxLogSize != null)
                _tempConfig.GeneralSettings.MaxLogSizeMB = (int)numMaxLogSize.Value;
            
            if (numLogRetention != null)
                _tempConfig.GeneralSettings.LogRetentionDays = (int)numLogRetention.Value;
            
            // حفظ إعدادات التنظيف
            var cmbDefaultMode = FindControl<ComboBox>("cmbDefaultMode");
            var chkEnableBackup = FindControl<CheckBox>("chkEnableBackup");
            var txtBackupLocation = FindControl<TextBox>("txtBackupLocation");
            var numKeepBackupDays = FindControl<NumericUpDown>("numKeepBackupDays");
            var chkAutoCleanOnStartup = FindControl<CheckBox>("chkAutoCleanOnStartup");
            var chkEnableNotifications = FindControl<CheckBox>("chkEnableNotifications");
            
            if (cmbDefaultMode != null)
                _tempConfig.CleaningSettings.DefaultMode = cmbDefaultMode.SelectedIndex switch
                {
                    0 => "Light",
                    1 => "Standard",
                    2 => "Aggressive",
                    _ => "Standard"
                };
            
            if (chkEnableBackup != null)
                _tempConfig.CleaningSettings.EnableBackup = chkEnableBackup.Checked;
            
            if (txtBackupLocation != null)
                _tempConfig.CleaningSettings.BackupLocation = txtBackupLocation.Text;
            
            if (numKeepBackupDays != null)
                _tempConfig.CleaningSettings.KeepBackupDays = (int)numKeepBackupDays.Value;
            
            if (chkAutoCleanOnStartup != null)
                _tempConfig.CleaningSettings.AutoCleanOnStartup = chkAutoCleanOnStartup.Checked;
            
            if (chkEnableNotifications != null)
                _tempConfig.CleaningSettings.EnableNotifications = chkEnableNotifications.Checked;
            
            // حفظ إعدادات المظهر
            var chkDarkMode = FindControl<CheckBox>("chkDarkMode");
            var txtPrimaryColor = FindControl<TextBox>("txtPrimaryColor");
            var cmbFontName = FindControl<ComboBox>("cmbFontName");
            var numFontSize = FindControl<NumericUpDown>("numFontSize");
            
            if (chkDarkMode != null)
                _tempConfig.ThemeSettings.IsDarkMode = chkDarkMode.Checked;
            
            if (txtPrimaryColor != null)
                _tempConfig.ThemeSettings.PrimaryColor = txtPrimaryColor.Text;
            
            if (cmbFontName != null)
                _tempConfig.ThemeSettings.FontName = cmbFontName.SelectedItem?.ToString() ?? "Segoe UI";
            
            if (numFontSize != null)
                _tempConfig.ThemeSettings.FontSize = (int)numFontSize.Value;
            
            // حفظ إعدادات الشبكة
            var chkProxyEnabled = FindControl<CheckBox>("chkProxyEnabled");
            var chkUseSystemProxy = FindControl<CheckBox>("chkUseSystemProxy");
            var txtProxyAddress = FindControl<TextBox>("txtProxyAddress");
            var numProxyPort = FindControl<NumericUpDown>("numProxyPort");
            
            if (chkProxyEnabled != null)
                _tempConfig.NetworkSettings.ProxyEnabled = chkProxyEnabled.Checked;
            
            if (chkUseSystemProxy != null)
                _tempConfig.NetworkSettings.UseSystemProxy = chkUseSystemProxy.Checked;
            
            if (txtProxyAddress != null)
                _tempConfig.NetworkSettings.ProxyAddress = txtProxyAddress.Text;
            
            if (numProxyPort != null)
                _tempConfig.NetworkSettings.ProxyPort = (int)numProxyPort.Value;
            
            // حفظ الإعدادات المتقدمة
            var txtScriptsPath = FindControl<TextBox>("txtScriptsPath");
            var txtLogsPath = FindControl<TextBox>("txtLogsPath");
            var txtReportsPath = FindControl<TextBox>("txtReportsPath");
            
            if (txtScriptsPath != null)
                _tempConfig.ScriptsDirectory = txtScriptsPath.Text;
            
            if (txtLogsPath != null)
                _tempConfig.LogsDirectory = txtLogsPath.Text;
            
            if (txtReportsPath != null)
                _tempConfig.ReportsDirectory = txtReportsPath.Text;
        }
        
        private void ApplySettingsFromTemp()
        {
            _configService.SetSetting("theme", "IsDarkMode", _tempConfig.ThemeSettings.IsDarkMode);
            _configService.SetSetting("theme", "PrimaryColor", _tempConfig.ThemeSettings.PrimaryColor);
            _configService.SetSetting("theme", "FontName", _tempConfig.ThemeSettings.FontName);
            _configService.SetSetting("theme", "FontSize", _tempConfig.ThemeSettings.FontSize);
            
            _configService.SetSetting("cleaning", "DefaultMode", _tempConfig.CleaningSettings.DefaultMode);
            _configService.SetSetting("cleaning", "EnableBackup", _tempConfig.CleaningSettings.EnableBackup);
            _configService.SetSetting("cleaning", "BackupLocation", _tempConfig.CleaningSettings.BackupLocation);
            _configService.SetSetting("cleaning", "KeepBackupDays", _tempConfig.CleaningSettings.KeepBackupDays);
            _configService.SetSetting("cleaning", "AutoCleanOnStartup", _tempConfig.CleaningSettings.AutoCleanOnStartup);
            _configService.SetSetting("cleaning", "EnableNotifications", _tempConfig.CleaningSettings.EnableNotifications);
            
            _configService.SetSetting("general", "Language", _tempConfig.GeneralSettings.Language);
            _configService.SetSetting("general", "EnableAutoUpdate", _tempConfig.GeneralSettings.EnableAutoUpdate);
            _configService.SetSetting("general", "EnableStatistics", _tempConfig.GeneralSettings.EnableStatistics);
            _configService.SetSetting("general", "MaxLogSizeMB", _tempConfig.GeneralSettings.MaxLogSizeMB);
            _configService.SetSetting("general", "LogRetentionDays", _tempConfig.GeneralSettings.LogRetentionDays);
            
            _configService.SetSetting("network", "ProxyEnabled", _tempConfig.NetworkSettings.ProxyEnabled);
            _configService.SetSetting("network", "UseSystemProxy", _tempConfig.NetworkSettings.UseSystemProxy);
            _configService.SetSetting("network", "ProxyAddress", _tempConfig.NetworkSettings.ProxyAddress);
            _configService.SetSetting("network", "ProxyPort", _tempConfig.NetworkSettings.ProxyPort);
        }
        
        #endregion

        #region Helper Methods
        
        private ConfigService.AppConfig CloneConfig(ConfigService configService)
        {
            // إنشاء نسخة من الإعدادات الحالية
            var config = new ConfigService.AppConfig
            {
                ScriptsDirectory = configService.ScriptsDirectory,
                LogsDirectory = configService.LogsDirectory,
                ReportsDirectory = configService.ReportsDirectory,
                
                ThemeSettings = new ConfigService.ThemeConfig
                {
                    IsDarkMode = configService.IsDarkMode,
                    PrimaryColor = configService.PrimaryColor,
                    SecondaryColor = "#0063B1",
                    BackgroundColor = "#FFFFFF",
                    TextColor = "#323232",
                    FontName = "Segoe UI",
                    FontSize = 10
                },
                
                CleaningSettings = new ConfigService.CleaningSettings
                {
                    DefaultMode = configService.Cleaning.DefaultMode,
                    EnableBackup = configService.Cleaning.EnableBackup,
                    BackupLocation = configService.Cleaning.BackupLocation,
                    KeepBackupDays = configService.Cleaning.KeepBackupDays,
                    EnableNotifications = configService.Cleaning.EnableNotifications,
                    AutoCleanOnStartup = configService.Cleaning.AutoCleanOnStartup,
                    CleanupComponents = new System.Collections.Generic.Dictionary<string, bool>(configService.Cleaning.CleanupComponents)
                },
                
                GeneralSettings = new ConfigService.GeneralSettings
                {
                    Language = configService.General.Language,
                    FirstRun = configService.General.FirstRun,
                    EnableAutoUpdate = configService.General.EnableAutoUpdate,
                    CheckForUpdatesDays = configService.General.CheckForUpdatesDays,
                    EnableStatistics = configService.General.EnableStatistics,
                    EnableTelemetry = configService.General.EnableTelemetry,
                    MaxLogSizeMB = configService.General.MaxLogSizeMB,
                    LogRetentionDays = configService.General.LogRetentionDays
                },
                
                NetworkSettings = new ConfigService.NetworkSettings
                {
                    ProxyEnabled = configService.GetSetting<bool>("network", "ProxyEnabled"),
                    ProxyAddress = configService.GetSetting<string>("network", "ProxyAddress"),
                    ProxyPort = configService.GetSetting<int>("network", "ProxyPort"),
                    UseSystemProxy = configService.GetSetting<bool>("network", "UseSystemProxy")
                }
            };
            
            return config;
        }
        
        private T FindControl<T>(string name) where T : Control
        {
            foreach (TabPage tabPage in settingsTabControl.TabPages)
            {
                var control = FindControlInContainer<T>(tabPage, name);
                if (control != null)
                    return control;
            }
            return null;
        }
        
        private T FindControlInContainer<T>(Control container, string name) where T : Control
        {
            foreach (Control control in container.Controls)
            {
                if (control.Name == name && control is T typedControl)
                    return typedControl;
                
                if (control.HasChildren)
                {
                    var found = FindControlInContainer<T>(control, name);
                    if (found != null)
                        return found;
                }
            }
            return null;
        }
        
        private string ColorToHex(Color color)
        {
            return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }
        
        private void ApplyTheme()
        {
            this.BackColor = _configService.IsDarkMode ? Color.FromArgb(30, 30, 30) : Color.White;
            this.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
            
            ApplyThemeToControls(this.Controls);
        }
        
        private void ApplyThemeToControls(Control.ControlCollection controls)
        {
            foreach (Control control in controls)
            {
                if (control is TabPage tabPage)
                {
                    tabPage.BackColor = _configService.IsDarkMode ? Color.FromArgb(45, 45, 45) : Color.White;
                    tabPage.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                }
                else if (control is TextBox textBox)
                {
                    textBox.BackColor = _configService.IsDarkMode ? Color.FromArgb(60, 60, 60) : Color.White;
                    textBox.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                }
                else if (control is ComboBox comboBox)
                {
                    comboBox.BackColor = _configService.IsDarkMode ? Color.FromArgb(60, 60, 60) : Color.White;
                    comboBox.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                }
                else if (control is Button button)
                {
                    if (button.Name != "btnSave")
                    {
                        button.BackColor = _configService.IsDarkMode ? Color.FromArgb(70, 70, 70) : SystemColors.Control;
                        button.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                    }
                }
                else if (control is Label label)
                {
                    label.BackColor = Color.Transparent;
                    label.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                }
                
                if (control.HasChildren)
                {
                    ApplyThemeToControls(control.Controls);
                }
            }
        }
        
        #endregion
    }
}
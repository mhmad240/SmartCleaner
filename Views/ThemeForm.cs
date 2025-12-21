using System;
using System.Drawing;
using System.Windows.Forms;
using SmartCleaner.Services;

namespace SmartCleaner.Views
{
    /// <summary>
    /// نافذة إدارة الثيمات
    /// </summary>
    public partial class ThemeForm : Form
    {
        #region Fields
        
        private readonly ConfigService _configService;
        private readonly ILoggerService _loggerService;
        
        // الثيمات المسبقة
        private readonly ThemePreset[] _presets = new[]
        {
            new ThemePreset("فاتح", false, "#0078D7", "#FFFFFF", "#323232"),
            new ThemePreset("داكن", true, "#0F7FFF", "#1E1E1E", "#E0E0E0"),
            new ThemePreset("أزرق", false, "#0066CC", "#F0F8FF", "#003366"),
            new ThemePreset("أخضر", false, "#28A745", "#F8FFF0", "#1E5631"),
            new ThemePreset("أحمر", false, "#DC3545", "#FFF0F0", "#5C1A1A"),
            new ThemePreset("أرجواني", false, "#6F42C1", "#F8F0FF", "#3D2A6F"),
            new ThemePreset("برتقالي", false, "#FD7E14", "#FFF8F0", "#8C4A1C"),
            new ThemePreset("رمادي", false, "#6C757D", "#F8F9FA", "#495057")
        };
        
        // عناصر التحكم
        private FlowLayoutPanel presetsPanel;
        private Panel currentThemePreview;
        private Panel customThemePreview;
        private Button btnApply;
        private Button btnSaveCustom;
        private Button btnCancel;
        
        // الثيم الحالي والمخصص
        private ThemePreset _currentPreset;
        private ThemePreset _customPreset;
        
        #endregion

        #region Constructor
        
        public ThemeForm(ConfigService configService, ILoggerService loggerService)
        {
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
            _loggerService = loggerService ?? throw new ArgumentNullException(nameof(loggerService));
            
            InitializeComponent();
            LoadCurrentTheme();
            CreatePresets();
            UpdatePreviews();
            
            _loggerService.LogInfo("تم فتح نافذة إدارة الثيمات", "ThemeForm");
        }
        
        #endregion

        #region Initialization
        
        private void InitializeComponent()
        {
            // إعدادات النافذة
            this.Text = "🎨 إدارة الثيمات";
            this.Size = new Size(800, 600);
            this.StartPosition = FormStartPosition.CenterParent;
            this.MinimumSize = new Size(600, 400);
            this.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;
            
            // إنشاء عناصر الواجهة
            CreateHeader();
            CreatePresetsSection();
            CreateCustomThemeSection();
            CreatePreviewsSection();
            CreateControlButtons();
            
            // تطبيق الثيم الحالي
            ApplyCurrentTheme();
        }
        
        private void CreateHeader()
        {
            Label headerLabel = new Label();
            headerLabel.Text = "🎨 إدارة الثيمات";
            headerLabel.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            headerLabel.Location = new Point(20, 20);
            headerLabel.Size = new Size(400, 40);
            this.Controls.Add(headerLabel);
            
            Label subHeader = new Label();
            subHeader.Text = "اختر ثيماً جاهزاً أو صمم ثيمك المخصص";
            subHeader.Font = new Font("Segoe UI", 11, FontStyle.Regular);
            subHeader.Location = new Point(20, 60);
            subHeader.Size = new Size(400, 30);
            subHeader.ForeColor = Color.Gray;
            this.Controls.Add(subHeader);
        }
        
        private void CreatePresetsSection()
        {
            Label presetsLabel = new Label();
            presetsLabel.Text = "الثيمات الجاهزة:";
            presetsLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            presetsLabel.Location = new Point(20, 100);
            presetsLabel.Size = new Size(200, 30);
            this.Controls.Add(presetsLabel);
            
            presetsPanel = new FlowLayoutPanel();
            presetsPanel.Location = new Point(20, 140);
            presetsPanel.Size = new Size(360, 200);
            presetsPanel.AutoScroll = true;
            presetsPanel.FlowDirection = FlowDirection.LeftToRight;
            presetsPanel.WrapContents = true;
            this.Controls.Add(presetsPanel);
        }
        
        private void CreateCustomThemeSection()
        {
            Label customLabel = new Label();
            customLabel.Text = "الثيم المخصص:";
            customLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            customLabel.Location = new Point(400, 100);
            customLabel.Size = new Size(200, 30);
            this.Controls.Add(customLabel);
            
            // اسم الثيم
            Label lblThemeName = new Label();
            lblThemeName.Text = "اسم الثيم:";
            lblThemeName.Location = new Point(400, 140);
            lblThemeName.Size = new Size(100, 25);
            this.Controls.Add(lblThemeName);
            
            TextBox txtThemeName = new TextBox();
            txtThemeName.Name = "txtThemeName";
            txtThemeName.Location = new Point(510, 140);
            txtThemeName.Size = new Size(200, 25);
            txtThemeName.Text = "ثيم مخصص";
            txtThemeName.TextChanged += TxtThemeName_TextChanged;
            this.Controls.Add(txtThemeName);
            
            // اللون الأساسي
            Label lblPrimaryColor = new Label();
            lblPrimaryColor.Text = "اللون الأساسي:";
            lblPrimaryColor.Location = new Point(400, 180);
            lblPrimaryColor.Size = new Size(100, 25);
            this.Controls.Add(lblPrimaryColor);
            
            Panel primaryColorPreview = new Panel();
            primaryColorPreview.Name = "primaryColorPreview";
            primaryColorPreview.Location = new Point(510, 180);
            primaryColorPreview.Size = new Size(30, 25);
            primaryColorPreview.BorderStyle = BorderStyle.FixedSingle;
            primaryColorPreview.BackColor = Color.FromArgb(0, 120, 215);
            primaryColorPreview.Click += PrimaryColorPreview_Click;
            this.Controls.Add(primaryColorPreview);
            
            TextBox txtPrimaryColor = new TextBox();
            txtPrimaryColor.Name = "txtPrimaryColor";
            txtPrimaryColor.Location = new Point(550, 180);
            txtPrimaryColor.Size = new Size(160, 25);
            txtPrimaryColor.Text = "#0078D7";
            txtPrimaryColor.TextChanged += TxtPrimaryColor_TextChanged;
            this.Controls.Add(txtPrimaryColor);
            
            // لون الخلفية
            Label lblBackgroundColor = new Label();
            lblBackgroundColor.Text = "لون الخلفية:";
            lblBackgroundColor.Location = new Point(400, 220);
            lblBackgroundColor.Size = new Size(100, 25);
            this.Controls.Add(lblBackgroundColor);
            
            Panel backgroundColorPreview = new Panel();
            backgroundColorPreview.Name = "backgroundColorPreview";
            backgroundColorPreview.Location = new Point(510, 220);
            backgroundColorPreview.Size = new Size(30, 25);
            backgroundColorPreview.BorderStyle = BorderStyle.FixedSingle;
            backgroundColorPreview.BackColor = Color.White;
            backgroundColorPreview.Click += BackgroundColorPreview_Click;
            this.Controls.Add(backgroundColorPreview);
            
            TextBox txtBackgroundColor = new TextBox();
            txtBackgroundColor.Name = "txtBackgroundColor";
            txtBackgroundColor.Location = new Point(550, 220);
            txtBackgroundColor.Size = new Size(160, 25);
            txtBackgroundColor.Text = "#FFFFFF";
            txtBackgroundColor.TextChanged += TxtBackgroundColor_TextChanged;
            this.Controls.Add(txtBackgroundColor);
            
            // لون النص
            Label lblTextColor = new Label();
            lblTextColor.Text = "لون النص:";
            lblTextColor.Location = new Point(400, 260);
            lblTextColor.Size = new Size(100, 25);
            this.Controls.Add(lblTextColor);
            
            Panel textColorPreview = new Panel();
            textColorPreview.Name = "textColorPreview";
            textColorPreview.Location = new Point(510, 260);
            textColorPreview.Size = new Size(30, 25);
            textColorPreview.BorderStyle = BorderStyle.FixedSingle;
            textColorPreview.BackColor = Color.FromArgb(50, 50, 50);
            textColorPreview.Click += TextColorPreview_Click;
            this.Controls.Add(textColorPreview);
            
            TextBox txtTextColor = new TextBox();
            txtTextColor.Name = "txtTextColor";
            txtTextColor.Location = new Point(550, 260);
            txtTextColor.Size = new Size(160, 25);
            txtTextColor.Text = "#323232";
            txtTextColor.TextChanged += TxtTextColor_TextChanged;
            this.Controls.Add(txtTextColor);
            
            // الوضع الداكن
            CheckBox chkDarkMode = new CheckBox();
            chkDarkMode.Name = "chkDarkMode";
            chkDarkMode.Text = "الوضع الداكن";
            chkDarkMode.Location = new Point(400, 300);
            chkDarkMode.Size = new Size(150, 25);
            chkDarkMode.CheckedChanged += ChkDarkMode_CheckedChanged;
            this.Controls.Add(chkDarkMode);
        }
        
        private void CreatePreviewsSection()
        {
            Label previewsLabel = new Label();
            previewsLabel.Text = "معاينة:";
            previewsLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            previewsLabel.Location = new Point(20, 360);
            previewsLabel.Size = new Size(200, 30);
            this.Controls.Add(previewsLabel);
            
            // معاينة الثيم الحالي
            Label lblCurrentPreview = new Label();
            lblCurrentPreview.Text = "الثيم الحالي:";
            lblCurrentPreview.Location = new Point(20, 400);
            lblCurrentPreview.Size = new Size(150, 25);
            this.Controls.Add(lblCurrentPreview);
            
            currentThemePreview = CreateThemePreviewPanel();
            currentThemePreview.Location = new Point(20, 430);
            currentThemePreview.Size = new Size(360, 80);
            this.Controls.Add(currentThemePreview);
            
            // معاينة الثيم المخصص
            Label lblCustomPreview = new Label();
            lblCustomPreview.Text = "الثيم المخصص:";
            lblCustomPreview.Location = new Point(400, 400);
            lblCustomPreview.Size = new Size(150, 25);
            this.Controls.Add(lblCustomPreview);
            
            customThemePreview = CreateThemePreviewPanel();
            customThemePreview.Location = new Point(400, 430);
            customThemePreview.Size = new Size(360, 80);
            this.Controls.Add(customThemePreview);
        }
        
        private void CreateControlButtons()
        {
            Panel buttonPanel = new Panel();
            buttonPanel.Dock = DockStyle.Bottom;
            buttonPanel.Height = 60;
            buttonPanel.Padding = new Padding(10);
            
            // زر التطبيق
            btnApply = new Button();
            btnApply.Text = "✅ تطبيق الثيم";
            btnApply.Size = new Size(120, 40);
            btnApply.Location = new Point(540, 10);
            btnApply.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btnApply.BackColor = Color.FromArgb(0, 120, 215);
            btnApply.ForeColor = Color.White;
            btnApply.FlatStyle = FlatStyle.Flat;
            btnApply.FlatAppearance.BorderSize = 0;
            btnApply.Click += BtnApply_Click;
            buttonPanel.Controls.Add(btnApply);
            
            // زر حفظ مخصص
            btnSaveCustom = new Button();
            btnSaveCustom.Text = "💾 حفظ كثيم مخصص";
            btnSaveCustom.Size = new Size(150, 40);
            btnSaveCustom.Location = new Point(380, 10);
            btnSaveCustom.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnSaveCustom.Click += BtnSaveCustom_Click;
            buttonPanel.Controls.Add(btnSaveCustom);
            
            // زر الإلغاء
            btnCancel = new Button();
            btnCancel.Text = "🚫 إلغاء";
            btnCancel.Size = new Size(100, 40);
            btnCancel.Location = new Point(270, 10);
            btnCancel.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnCancel.Click += BtnCancel_Click;
            buttonPanel.Controls.Add(btnCancel);
            
            this.Controls.Add(buttonPanel);
        }
        
        private Panel CreateThemePreviewPanel()
        {
            Panel previewPanel = new Panel();
            previewPanel.BorderStyle = BorderStyle.FixedSingle;
            previewPanel.Padding = new Padding(10);
            
            // زر معاينة
            Button previewButton = new Button();
            previewButton.Text = "زر معاينة";
            previewButton.Size = new Size(100, 30);
            previewButton.Location = new Point(10, 10);
            previewButton.Enabled = false;
            
            // نص معاينة
            Label previewLabel = new Label();
            previewLabel.Text = "نص معاينة";
            previewLabel.Location = new Point(120, 15);
            previewLabel.Size = new Size(150, 20);
            
            // حقل إدخال معاينة
            TextBox previewTextBox = new TextBox();
            previewTextBox.Text = "حقل إدخال";
            previewTextBox.Location = new Point(10, 45);
            previewTextBox.Size = new Size(150, 25);
            previewTextBox.ReadOnly = true;
            
            previewPanel.Controls.Add(previewButton);
            previewPanel.Controls.Add(previewLabel);
            previewPanel.Controls.Add(previewTextBox);
            
            return previewPanel;
        }
        
        #endregion

        #region Preset Management
        
        private void CreatePresets()
        {
            foreach (var preset in _presets)
            {
                var presetPanel = CreatePresetPanel(preset);
                presetsPanel.Controls.Add(presetPanel);
            }
        }
        
        private Panel CreatePresetPanel(ThemePreset preset)
        {
            Panel panel = new Panel();
            panel.Size = new Size(170, 90);
            panel.BorderStyle = BorderStyle.FixedSingle;
            panel.Cursor = Cursors.Hand;
            panel.Tag = preset;
            
            // اسم الثيم
            Label nameLabel = new Label();
            nameLabel.Text = preset.Name;
            nameLabel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            nameLabel.Location = new Point(10, 10);
            nameLabel.Size = new Size(150, 20);
            nameLabel.TextAlign = ContentAlignment.MiddleCenter;
            panel.Controls.Add(nameLabel);
            
            // عينات الألوان
            Panel primarySample = new Panel();
            primarySample.BackColor = ColorTranslator.FromHtml(preset.PrimaryColor);
            primarySample.Size = new Size(30, 30);
            primarySample.Location = new Point(20, 40);
            primarySample.BorderStyle = BorderStyle.FixedSingle;
            panel.Controls.Add(primarySample);
            
            Panel bgSample = new Panel();
            bgSample.BackColor = ColorTranslator.FromHtml(preset.BackgroundColor);
            bgSample.Size = new Size(30, 30);
            bgSample.Location = new Point(60, 40);
            bgSample.BorderStyle = BorderStyle.FixedSingle;
            panel.Controls.Add(bgSample);
            
            Panel textSample = new Panel();
            textSample.BackColor = ColorTranslator.FromHtml(preset.TextColor);
            textSample.Size = new Size(30, 30);
            textSample.Location = new Point(100, 40);
            textSample.BorderStyle = BorderStyle.FixedSingle;
            panel.Controls.Add(textSample);
            
            // معالج النقر
            panel.Click += (s, e) => SelectPreset(preset);
            foreach (Control control in panel.Controls)
            {
                control.Click += (s, e) => SelectPreset(preset);
            }
            
            return panel;
        }
        
        private void SelectPreset(ThemePreset preset)
        {
            _currentPreset = preset;
            
            // تحديث الثيم المخصص
            var txtThemeName = this.Controls.Find("txtThemeName", true)[0] as TextBox;
            var primaryColorPreview = this.Controls.Find("primaryColorPreview", true)[0] as Panel;
            var txtPrimaryColor = this.Controls.Find("txtPrimaryColor", true)[0] as TextBox;
            var backgroundColorPreview = this.Controls.Find("backgroundColorPreview", true)[0] as Panel;
            var txtBackgroundColor = this.Controls.Find("txtBackgroundColor", true)[0] as TextBox;
            var textColorPreview = this.Controls.Find("textColorPreview", true)[0] as Panel;
            var txtTextColor = this.Controls.Find("txtTextColor", true)[0] as TextBox;
            var chkDarkMode = this.Controls.Find("chkDarkMode", true)[0] as CheckBox;
            
            if (txtThemeName != null)
                txtThemeName.Text = preset.Name + " (مخصص)";
            
            if (primaryColorPreview != null && txtPrimaryColor != null)
            {
                primaryColorPreview.BackColor = ColorTranslator.FromHtml(preset.PrimaryColor);
                txtPrimaryColor.Text = preset.PrimaryColor;
            }
            
            if (backgroundColorPreview != null && txtBackgroundColor != null)
            {
                backgroundColorPreview.BackColor = ColorTranslator.FromHtml(preset.BackgroundColor);
                txtBackgroundColor.Text = preset.BackgroundColor;
            }
            
            if (textColorPreview != null && txtTextColor != null)
            {
                textColorPreview.BackColor = ColorTranslator.FromHtml(preset.TextColor);
                txtTextColor.Text = preset.TextColor;
            }
            
            if (chkDarkMode != null)
                chkDarkMode.Checked = preset.IsDarkMode;
            
            // تحديث المعاينة
            UpdatePreviews();
        }
        
        #endregion

        #region Event Handlers
        
        private void TxtThemeName_TextChanged(object sender, EventArgs e)
        {
            var txtThemeName = sender as TextBox;
            if (txtThemeName != null && _customPreset != null)
            {
                _customPreset.Name = txtThemeName.Text;
            }
        }
        
        private void PrimaryColorPreview_Click(object sender, EventArgs e)
        {
            using (ColorDialog colorDialog = new ColorDialog())
            {
                var primaryColorPreview = sender as Panel;
                if (primaryColorPreview != null)
                    colorDialog.Color = primaryColorPreview.BackColor;
                
                colorDialog.FullOpen = true;
                
                if (colorDialog.ShowDialog() == DialogResult.OK)
                {
                    var txtPrimaryColor = this.Controls.Find("txtPrimaryColor", true)[0] as TextBox;
                    if (primaryColorPreview != null && txtPrimaryColor != null)
                    {
                        primaryColorPreview.BackColor = colorDialog.Color;
                        txtPrimaryColor.Text = ColorToHex(colorDialog.Color);
                    }
                }
            }
        }
        
        private void TxtPrimaryColor_TextChanged(object sender, EventArgs e)
        {
            var txtPrimaryColor = sender as TextBox;
            var primaryColorPreview = this.Controls.Find("primaryColorPreview", true)[0] as Panel;
            
            if (txtPrimaryColor != null && primaryColorPreview != null)
            {
                try
                {
                    Color color = ColorTranslator.FromHtml(txtPrimaryColor.Text);
                    primaryColorPreview.BackColor = color;
                    UpdatePreviews();
                }
                catch
                {
                    // تجاهل الأخطاء في تنسيق الألوان
                }
            }
        }
        
        private void BackgroundColorPreview_Click(object sender, EventArgs e)
        {
            using (ColorDialog colorDialog = new ColorDialog())
            {
                var backgroundColorPreview = sender as Panel;
                if (backgroundColorPreview != null)
                    colorDialog.Color = backgroundColorPreview.BackColor;
                
                colorDialog.FullOpen = true;
                
                if (colorDialog.ShowDialog() == DialogResult.OK)
                {
                    var txtBackgroundColor = this.Controls.Find("txtBackgroundColor", true)[0] as TextBox;
                    if (backgroundColorPreview != null && txtBackgroundColor != null)
                    {
                        backgroundColorPreview.BackColor = colorDialog.Color;
                        txtBackgroundColor.Text = ColorToHex(colorDialog.Color);
                    }
                }
            }
        }
        
        private void TxtBackgroundColor_TextChanged(object sender, EventArgs e)
        {
            var txtBackgroundColor = sender as TextBox;
            var backgroundColorPreview = this.Controls.Find("backgroundColorPreview", true)[0] as Panel;
            
            if (txtBackgroundColor != null && backgroundColorPreview != null)
            {
                try
                {
                    Color color = ColorTranslator.FromHtml(txtBackgroundColor.Text);
                    backgroundColorPreview.BackColor = color;
                    UpdatePreviews();
                }
                catch
                {
                    // تجاهل الأخطاء في تنسيق الألوان
                }
            }
        }
        
        private void TextColorPreview_Click(object sender, EventArgs e)
        {
            using (ColorDialog colorDialog = new ColorDialog())
            {
                var textColorPreview = sender as Panel;
                if (textColorPreview != null)
                    colorDialog.Color = textColorPreview.BackColor;
                
                colorDialog.FullOpen = true;
                
                if (colorDialog.ShowDialog() == DialogResult.OK)
                {
                    var txtTextColor = this.Controls.Find("txtTextColor", true)[0] as TextBox;
                    if (textColorPreview != null && txtTextColor != null)
                    {
                        textColorPreview.BackColor = colorDialog.Color;
                        txtTextColor.Text = ColorToHex(colorDialog.Color);
                    }
                }
            }
        }
        
        private void TxtTextColor_TextChanged(object sender, EventArgs e)
        {
            var txtTextColor = sender as TextBox;
            var textColorPreview = this.Controls.Find("textColorPreview", true)[0] as Panel;
            
            if (txtTextColor != null && textColorPreview != null)
            {
                try
                {
                    Color color = ColorTranslator.FromHtml(txtTextColor.Text);
                    textColorPreview.BackColor = color;
                    UpdatePreviews();
                }
                catch
                {
                    // تجاهل الأخطاء في تنسيق الألوان
                }
            }
        }
        
        private void ChkDarkMode_CheckedChanged(object sender, EventArgs e)
        {
            UpdatePreviews();
        }
        
        private void BtnApply_Click(object sender, EventArgs e)
        {
            try
            {
                var txtThemeName = this.Controls.Find("txtThemeName", true)[0] as TextBox;
                var txtPrimaryColor = this.Controls.Find("txtPrimaryColor", true)[0] as TextBox;
                var txtBackgroundColor = this.Controls.Find("txtBackgroundColor", true)[0] as TextBox;
                var txtTextColor = this.Controls.Find("txtTextColor", true)[0] as TextBox;
                var chkDarkMode = this.Controls.Find("chkDarkMode", true)[0] as CheckBox;
                
                if (txtThemeName != null && txtPrimaryColor != null && txtBackgroundColor != null && txtTextColor != null && chkDarkMode != null)
                {
                    _configService.UpdateTheme(
                        chkDarkMode.Checked,
                        txtPrimaryColor.Text
                    );
                    
                    _loggerService.LogSuccess($"تم تطبيق الثيم: {txtThemeName.Text}", "ThemeForm");
                    
                    MessageBox.Show(
                        $"تم تطبيق الثيم '{txtThemeName.Text}' بنجاح",
                        "نجاح",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );
                    
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل تطبيق الثيم: {ex.Message}", "ThemeForm");
                MessageBox.Show(
                    $"فشل تطبيق الثيم: {ex.Message}",
                    "خطأ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }
        
        private void BtnSaveCustom_Click(object sender, EventArgs e)
        {
            var txtThemeName = this.Controls.Find("txtThemeName", true)[0] as TextBox;
            var txtPrimaryColor = this.Controls.Find("txtPrimaryColor", true)[0] as TextBox;
            var txtBackgroundColor = this.Controls.Find("txtBackgroundColor", true)[0] as TextBox;
            var txtTextColor = this.Controls.Find("txtTextColor", true)[0] as TextBox;
            var chkDarkMode = this.Controls.Find("chkDarkMode", true)[0] as CheckBox;
            
            if (txtThemeName != null && txtPrimaryColor != null && txtBackgroundColor != null && txtTextColor != null && chkDarkMode != null)
            {
                _customPreset = new ThemePreset(
                    txtThemeName.Text,
                    chkDarkMode.Checked,
                    txtPrimaryColor.Text,
                    txtBackgroundColor.Text,
                    txtTextColor.Text
                );
                
                // إضافة الثيم المخصص إلى القائمة
                var customPanel = CreatePresetPanel(_customPreset);
                presetsPanel.Controls.Add(customPanel);
                
                MessageBox.Show(
                    $"تم حفظ الثيم المخصص '{txtThemeName.Text}'",
                    "نجاح",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
        }
        
        private void BtnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
        
        #endregion

        #region Helper Methods
        
        private void LoadCurrentTheme()
        {
            _currentPreset = new ThemePreset(
                "الحالي",
                _configService.IsDarkMode,
                _configService.PrimaryColor,
                _configService.IsDarkMode ? "#1E1E1E" : "#FFFFFF",
                _configService.IsDarkMode ? "#E0E0E0" : "#323232"
            );
            
            _customPreset = new ThemePreset(
                "مخصص",
                _configService.IsDarkMode,
                _configService.PrimaryColor,
                _configService.IsDarkMode ? "#1E1E1E" : "#FFFFFF",
                _configService.IsDarkMode ? "#E0E0E0" : "#323232"
            );
        }
        
        private void UpdatePreviews()
        {
            // تحديث معاينة الثيم الحالي
            UpdatePreviewPanel(currentThemePreview, _currentPreset);
            
            // تحديث معاينة الثيم المخصص
            var txtPrimaryColor = this.Controls.Find("txtPrimaryColor", true)[0] as TextBox;
            var txtBackgroundColor = this.Controls.Find("txtBackgroundColor", true)[0] as TextBox;
            var txtTextColor = this.Controls.Find("txtTextColor", true)[0] as TextBox;
            var chkDarkMode = this.Controls.Find("chkDarkMode", true)[0] as CheckBox;
            
            if (txtPrimaryColor != null && txtBackgroundColor != null && txtTextColor != null && chkDarkMode != null)
            {
                var customPreset = new ThemePreset(
                    "مخصص",
                    chkDarkMode.Checked,
                    txtPrimaryColor.Text,
                    txtBackgroundColor.Text,
                    txtTextColor.Text
                );
                
                UpdatePreviewPanel(customThemePreview, customPreset);
            }
        }
        
        private void UpdatePreviewPanel(Panel previewPanel, ThemePreset preset)
        {
            if (previewPanel == null) return;
            
            previewPanel.BackColor = ColorTranslator.FromHtml(preset.BackgroundColor);
            previewPanel.ForeColor = ColorTranslator.FromHtml(preset.TextColor);
            
            foreach (Control control in previewPanel.Controls)
            {
                if (control is Button button)
                {
                    button.BackColor = ColorTranslator.FromHtml(preset.PrimaryColor);
                    button.ForeColor = Color.White;
                }
                else if (control is TextBox textBox)
                {
                    textBox.BackColor = preset.IsDarkMode ? Color.FromArgb(60, 60, 60) : Color.White;
                    textBox.ForeColor = ColorTranslator.FromHtml(preset.TextColor);
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                }
                else if (control is Label label)
                {
                    label.ForeColor = ColorTranslator.FromHtml(preset.TextColor);
                }
            }
        }
        
        private void ApplyCurrentTheme()
        {
            this.BackColor = _configService.IsDarkMode ? Color.FromArgb(30, 30, 30) : Color.White;
            this.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
            
            ApplyThemeToControls(this.Controls);
        }
        
        private void ApplyThemeToControls(Control.ControlCollection controls)
        {
            foreach (Control control in controls)
            {
                if (control is Panel panel && panel != presetsPanel && panel != currentThemePreview && panel != customThemePreview)
                {
                    panel.BackColor = _configService.IsDarkMode ? Color.FromArgb(45, 45, 45) : Color.White;
                    panel.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                }
                else if (control is TextBox textBox)
                {
                    textBox.BackColor = _configService.IsDarkMode ? Color.FromArgb(60, 60, 60) : Color.White;
                    textBox.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                    textBox.BorderStyle = BorderStyle.FixedSingle;
                }
                else if (control is Button button && button != btnApply)
                {
                    button.BackColor = _configService.IsDarkMode ? Color.FromArgb(70, 70, 70) : SystemColors.Control;
                    button.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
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
        
        private string ColorToHex(Color color)
        {
            return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }
        
        #endregion

        #region Supporting Classes
        
        /// <summary>
        /// ثيم مسبق
        /// </summary>
        private class ThemePreset
        {
            public string Name { get; set; }
            public bool IsDarkMode { get; set; }
            public string PrimaryColor { get; set; }
            public string BackgroundColor { get; set; }
            public string TextColor { get; set; }
            
            public ThemePreset(string name, bool isDarkMode, string primaryColor, string backgroundColor, string textColor)
            {
                Name = name;
                IsDarkMode = isDarkMode;
                PrimaryColor = primaryColor;
                BackgroundColor = backgroundColor;
                TextColor = textColor;
            }
        }
        
        #endregion
    }
}
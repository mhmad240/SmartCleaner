using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using SmartCleaner.Services;

namespace SmartCleaner.Views
{
    /// <summary>
    /// نافذة إدارة النسخ الاحتياطية
    /// </summary>
    public partial class BackupForm : Form
    {
        #region Fields
        
        private readonly BackupService _backupService;
        private readonly ILoggerService _loggerService;
        private readonly ConfigService _configService;
        
        // عناصر التحكم
        private DataGridView backupsGrid;
        private RichTextBox backupDetails;
        private Button btnCreateBackup;
        private Button btnRestoreBackup;
        private Button btnDeleteBackup;
        private Button btnBrowseLocation;
        private Button btnRefresh;
        private Button btnClose;
        
        // بيانات النسخ الاحتياطية
        private List<BackupService.BackupInfo> _backups;
        
        #endregion

        #region Constructor
        
        public BackupForm(BackupService backupService, ILoggerService loggerService, ConfigService configService)
        {
            _backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));
            _loggerService = loggerService ?? throw new ArgumentNullException(nameof(loggerService));
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
            
            InitializeComponent();
            LoadBackups();
            ApplyTheme();
            
            _loggerService.LogInfo("تم فتح نافذة إدارة النسخ الاحتياطية", "BackupForm");
        }
        
        #endregion

        #region Initialization
        
        private void InitializeComponent()
        {
            // إعدادات النافذة
            this.Text = "💾 إدارة النسخ الاحتياطية";
            this.Size = new Size(900, 700);
            this.StartPosition = FormStartPosition.CenterParent;
            this.MinimumSize = new Size(700, 500);
            this.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;
            
            // إنشاء التبويبات
            CreateTabs();
            
            // إنشاء أزرار التحكم
            CreateControlButtons();
            
            // معالج اختيار نسخة احتياطية
            if (backupsGrid != null)
            {
                backupsGrid.SelectionChanged += BackupsGrid_SelectionChanged;
            }
        }
        
        private void CreateTabs()
        {
            TabControl tabControl = new TabControl();
            tabControl.Dock = DockStyle.Fill;
            tabControl.Appearance = TabAppearance.FlatButtons;
            tabControl.ItemSize = new Size(100, 30);
            tabControl.SizeMode = TabSizeMode.Fixed;
            
            // تبويب قائمة النسخ
            TabPage listTab = CreateBackupsListTab();
            tabControl.TabPages.Add(listTab);
            
            // تبويب إنشاء نسخة جديدة
            TabPage createTab = CreateNewBackupTab();
            tabControl.TabPages.Add(createTab);
            
            // تبويب الإحصائيات
            TabPage statsTab = CreateStatisticsTab();
            tabControl.TabPages.Add(statsTab);
            
            this.Controls.Add(tabControl);
        }
        
        private TabPage CreateBackupsListTab()
        {
            TabPage listTab = new TabPage("📋 النسخ الاحتياطية");
            listTab.Padding = new Padding(10);
            
            // العنوان
            Label titleLabel = new Label();
            titleLabel.Text = "النسخ الاحتياطية المحفوظة";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.Location = new Point(10, 10);
            titleLabel.Size = new Size(300, 30);
            listTab.Controls.Add(titleLabel);
            
            // شبكة النسخ الاحتياطية
            backupsGrid = new DataGridView();
            backupsGrid.Location = new Point(10, 50);
            backupsGrid.Size = new Size(840, 400);
            backupsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            backupsGrid.ReadOnly = true;
            backupsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            backupsGrid.AllowUserToAddRows = false;
            backupsGrid.AllowUserToDeleteRows = false;
            backupsGrid.RowHeadersVisible = false;
            backupsGrid.MultiSelect = false;
            
            // إضافة الأعمدة
            backupsGrid.Columns.Add("Id", "م");
            backupsGrid.Columns["Id"].Width = 50;
            
            backupsGrid.Columns.Add("Name", "اسم النسخة");
            backupsGrid.Columns["Name"].Width = 150;
            
            backupsGrid.Columns.Add("Date", "تاريخ الإنشاء");
            backupsGrid.Columns["Date"].Width = 150;
            
            backupsGrid.Columns.Add("Size", "الحجم");
            backupsGrid.Columns["Size"].Width = 100;
            
            backupsGrid.Columns.Add("Path", "مسار الملف");
            backupsGrid.Columns["Path"].Width = 200;
            
            listTab.Controls.Add(backupsGrid);
            
            // تفاصيل النسخة المحددة
            Label detailsLabel = new Label();
            detailsLabel.Text = "تفاصيل النسخة المحددة:";
            detailsLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            detailsLabel.Location = new Point(10, 460);
            detailsLabel.Size = new Size(200, 30);
            listTab.Controls.Add(detailsLabel);
            
            backupDetails = new RichTextBox();
            backupDetails.Location = new Point(10, 500);
            backupDetails.Size = new Size(840, 150);
            backupDetails.Font = new Font("Segoe UI", 10);
            backupDetails.ReadOnly = true;
            backupDetails.WordWrap = true;
            listTab.Controls.Add(backupDetails);
            
            return listTab;
        }
        
        private TabPage CreateNewBackupTab()
        {
            TabPage createTab = new TabPage("🆕 إنشاء نسخة جديدة");
            createTab.Padding = new Padding(10);
            
            // العنوان
            Label titleLabel = new Label();
            titleLabel.Text = "إنشاء نسخة احتياطية جديدة";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.Location = new Point(10, 10);
            titleLabel.Size = new Size(300, 30);
            createTab.Controls.Add(titleLabel);
            
            // اسم النسخة
            Label lblBackupName = new Label();
            lblBackupName.Text = "اسم النسخة الاحتياطية:";
            lblBackupName.Location = new Point(10, 60);
            lblBackupName.Size = new Size(150, 25);
            createTab.Controls.Add(lblBackupName);
            
            TextBox txtBackupName = new TextBox();
            txtBackupName.Name = "txtBackupName";
            txtBackupName.Location = new Point(170, 60);
            txtBackupName.Size = new Size(300, 25);
            txtBackupName.Text = $"نسخة_{DateTime.Now:yyyyMMdd}";
            createTab.Controls.Add(txtBackupName);
            
            // العناصر المطلوب نسخها
            Label lblItemsToBackup = new Label();
            lblItemsToBackup.Text = "العناصر المطلوب نسخها:";
            lblItemsToBackup.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            lblItemsToBackup.Location = new Point(10, 100);
            lblItemsToBackup.Size = new Size(200, 30);
            createTab.Controls.Add(lblItemsToBackup);
            
            CheckedListBox clbItems = new CheckedListBox();
            clbItems.Name = "clbItems";
            clbItems.Location = new Point(10, 140);
            clbItems.Size = new Size(460, 200);
            clbItems.CheckOnClick = true;
            
            // إضافة العناصر الافتراضية
            clbItems.Items.Add("ملفات السجلات", _configService.Cleaning.CleanupComponents.ContainsKey("LogFiles") && _configService.Cleaning.CleanupComponents["LogFiles"]);
            clbItems.Items.Add("إعدادات التطبيق", true);
            clbItems.Items.Add("قوالب التنظيف المخصصة", true);
            clbItems.Items.Add("ملفات التقارير", true);
            
            createTab.Controls.Add(clbItems);
            
            // زر إضافة عنصر مخصص
            Button btnAddCustomItem = new Button();
            btnAddCustomItem.Text = "➕ إضافة عنصر مخصص";
            btnAddCustomItem.Location = new Point(10, 350);
            btnAddCustomItem.Size = new Size(150, 30);
            btnAddCustomItem.Click += BtnAddCustomItem_Click;
            createTab.Controls.Add(btnAddCustomItem);
            
            // زر إنشاء النسخة
            btnCreateBackup = new Button();
            btnCreateBackup.Text = "💾 إنشاء النسخة الاحتياطية";
            btnCreateBackup.Location = new Point(10, 390);
            btnCreateBackup.Size = new Size(200, 40);
            btnCreateBackup.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btnCreateBackup.BackColor = Color.FromArgb(0, 120, 215);
            btnCreateBackup.ForeColor = Color.White;
            btnCreateBackup.Click += BtnCreateBackup_Click;
            createTab.Controls.Add(btnCreateBackup);
            
            return createTab;
        }
        
        private TabPage CreateStatisticsTab()
        {
            TabPage statsTab = new TabPage("📈 إحصائيات");
            statsTab.Padding = new Padding(10);
            
            // العنوان
            Label titleLabel = new Label();
            titleLabel.Text = "إحصائيات النسخ الاحتياطية";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.Location = new Point(10, 10);
            titleLabel.Size = new Size(300, 30);
            statsTab.Controls.Add(titleLabel);
            
            // عرض الإحصائيات
            Label lblStatistics = new Label();
            lblStatistics.Name = "lblStatistics";
            lblStatistics.Location = new Point(10, 60);
            lblStatistics.Size = new Size(840, 200);
            lblStatistics.Font = new Font("Segoe UI", 11, FontStyle.Regular);
            statsTab.Controls.Add(lblStatistics);
            
            // إعدادات النسخ الاحتياطي
            Label lblSettings = new Label();
            lblSettings.Text = "إعدادات النسخ الاحتياطي:";
            lblSettings.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            lblSettings.Location = new Point(10, 280);
            lblSettings.Size = new Size(200, 30);
            statsTab.Controls.Add(lblSettings);
            
            // مجلد النسخ الاحتياطي
            Label lblBackupLocation = new Label();
            lblBackupLocation.Text = "مجلد النسخ الاحتياطي:";
            lblBackupLocation.Location = new Point(10, 320);
            lblBackupLocation.Size = new Size(150, 25);
            statsTab.Controls.Add(lblBackupLocation);
            
            TextBox txtBackupLocation = new TextBox();
            txtBackupLocation.Name = "txtBackupLocation";
            txtBackupLocation.Location = new Point(170, 320);
            txtBackupLocation.Size = new Size(500, 25);
            txtBackupLocation.Text = _configService.Cleaning.BackupLocation;
            txtBackupLocation.ReadOnly = true;
            statsTab.Controls.Add(txtBackupLocation);
            
            btnBrowseLocation = new Button();
            btnBrowseLocation.Text = "استعراض...";
            btnBrowseLocation.Location = new Point(680, 320);
            btnBrowseLocation.Size = new Size(80, 25);
            btnBrowseLocation.Click += BtnBrowseLocation_Click;
            statsTab.Controls.Add(btnBrowseLocation);
            
            // أيام الاحتفاظ
            Label lblKeepDays = new Label();
            lblKeepDays.Text = "أيام الاحتفاظ بالنسخ:";
            lblKeepDays.Location = new Point(10, 360);
            lblKeepDays.Size = new Size(150, 25);
            statsTab.Controls.Add(lblKeepDays);
            
            NumericUpDown numKeepDays = new NumericUpDown();
            numKeepDays.Name = "numKeepDays";
            numKeepDays.Location = new Point(170, 360);
            numKeepDays.Size = new Size(100, 25);
            numKeepDays.Minimum = 1;
            numKeepDays.Maximum = 365;
            numKeepDays.Value = _configService.Cleaning.KeepBackupDays;
            numKeepDays.ValueChanged += NumKeepDays_ValueChanged;
            statsTab.Controls.Add(numKeepDays);
            
            // زر تنظيف النسخ القديمة
            Button btnCleanupOld = new Button();
            btnCleanupOld.Text = "🧹 تنظيف النسخ القديمة";
            btnCleanupOld.Location = new Point(10, 400);
            btnCleanupOld.Size = new Size(200, 40);
            btnCleanupOld.Click += BtnCleanupOld_Click;
            statsTab.Controls.Add(btnCleanupOld);
            
            return statsTab;
        }
        
        private void CreateControlButtons()
        {
            Panel buttonPanel = new Panel();
            buttonPanel.Dock = DockStyle.Bottom;
            buttonPanel.Height = 60;
            buttonPanel.Padding = new Padding(10);
            
            // زر الاستعادة
            btnRestoreBackup = new Button();
            btnRestoreBackup.Text = "🔄 استعادة";
            btnRestoreBackup.Size = new Size(100, 40);
            btnRestoreBackup.Location = new Point(680, 10);
            btnRestoreBackup.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnRestoreBackup.Click += BtnRestoreBackup_Click;
            buttonPanel.Controls.Add(btnRestoreBackup);
            
            // زر الحذف
            btnDeleteBackup = new Button();
            btnDeleteBackup.Text = "🗑️ حذف";
            btnDeleteBackup.Size = new Size(100, 40);
            btnDeleteBackup.Location = new Point(570, 10);
            btnDeleteBackup.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnDeleteBackup.Click += BtnDeleteBackup_Click;
            buttonPanel.Controls.Add(btnDeleteBackup);
            
            // زر التحديث
            btnRefresh = new Button();
            btnRefresh.Text = "🔄 تحديث";
            btnRefresh.Size = new Size(100, 40);
            btnRefresh.Location = new Point(460, 10);
            btnRefresh.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnRefresh.Click += BtnRefresh_Click;
            buttonPanel.Controls.Add(btnRefresh);
            
            // زر الإغلاق
            btnClose = new Button();
            btnClose.Text = "🚪 إغلاق";
            btnClose.Size = new Size(100, 40);
            btnClose.Location = new Point(350, 10);
            btnClose.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnClose.Click += BtnClose_Click;
            buttonPanel.Controls.Add(btnClose);
            
            this.Controls.Add(buttonPanel);
        }
        
        #endregion

        #region Event Handlers
        
        private void BackupsGrid_SelectionChanged(object sender, EventArgs e)
        {
            if (backupsGrid.SelectedRows.Count > 0)
            {
                var selectedRow = backupsGrid.SelectedRows[0];
                int backupId = Convert.ToInt32(selectedRow.Cells["Id"].Value);
                
                LoadBackupDetails(backupId);
            }
        }
        
        private void BtnAddCustomItem_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "إضافة ملف للنسخ الاحتياطي";
                dialog.Multiselect = true;
                
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    var clbItems = FindControl<CheckedListBox>("clbItems");
                    if (clbItems != null)
                    {
                        foreach (var file in dialog.FileNames)
                        {
                            clbItems.Items.Add(file, true);
                        }
                    }
                }
            }
        }
        
        private async void BtnCreateBackup_Click(object sender, EventArgs e)
        {
            var txtBackupName = FindControl<TextBox>("txtBackupName");
            var clbItems = FindControl<CheckedListBox>("clbItems");
            
            if (txtBackupName == null || clbItems == null)
                return;
            
            string backupName = txtBackupName.Text.Trim();
            if (string.IsNullOrEmpty(backupName))
            {
                MessageBox.Show("الرجاء إدخال اسم للنسخة الاحتياطية", "تحذير", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // جمع العناصر المحددة
            var itemsToBackup = new List<string>();
            for (int i = 0; i < clbItems.Items.Count; i++)
            {
                if (clbItems.GetItemChecked(i))
                {
                    itemsToBackup.Add(clbItems.Items[i].ToString());
                }
            }
            
            if (itemsToBackup.Count == 0)
            {
                MessageBox.Show("الرجاء اختيار عنصر واحد على الأقل للنسخ", "تحذير", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            // إنشاء النسخة الاحتياطية
            btnCreateBackup.Enabled = false;
            btnCreateBackup.Text = "⏳ جاري الإنشاء...";
            
            var result = await _backupService.CreateBackupAsync(backupName, itemsToBackup);
            
            btnCreateBackup.Enabled = true;
            btnCreateBackup.Text = "💾 إنشاء النسخة الاحتياطية";
            
            if (result.Success)
            {
                MessageBox.Show(result.Message, "نجاح", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                
                LoadBackups();
                UpdateStatistics();
            }
            else
            {
                MessageBox.Show($"فشل إنشاء النسخة الاحتياطية: {result.Error}", "خطأ", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        private void BtnRestoreBackup_Click(object sender, EventArgs e)
        {
            if (backupsGrid.SelectedRows.Count == 0)
            {
                MessageBox.Show("الرجاء اختيار نسخة احتياطية للاستعادة", "تحذير", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            var selectedRow = backupsGrid.SelectedRows[0];
            string backupPath = selectedRow.Cells["Path"].Value.ToString();
            string backupName = selectedRow.Cells["Name"].Value.ToString();
            
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = $"اختر مجلد استعادة النسخة '{backupName}'";
                dialog.ShowNewFolderButton = true;
                
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    if (MessageBox.Show($"هل تريد استعادة النسخة '{backupName}' إلى '{dialog.SelectedPath}'؟", 
                        "تأكيد الاستعادة", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        // تنفيذ الاستعادة
                        var result = _backupService.RestoreBackupAsync(backupPath, dialog.SelectedPath).Result;
                        
                        if (result.Success)
                        {
                            MessageBox.Show(result.Message, "نجاح", 
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            MessageBox.Show($"فشل الاستعادة: {result.Error}", "خطأ", 
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
        }
        
        private void BtnDeleteBackup_Click(object sender, EventArgs e)
        {
            if (backupsGrid.SelectedRows.Count == 0)
            {
                MessageBox.Show("الرجاء اختيار نسخة احتياطية للحذف", "تحذير", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            var selectedRow = backupsGrid.SelectedRows[0];
            string backupName = selectedRow.Cells["Name"].Value.ToString();
            string backupPath = selectedRow.Cells["Path"].Value.ToString();
            
            if (MessageBox.Show($"هل تريد حذف النسخة الاحتياطية '{backupName}'؟", "تأكيد الحذف",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                var result = _backupService.DeleteBackup(backupPath);
                
                if (result.Success)
                {
                    MessageBox.Show(result.Message, "نجاح", 
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    
                    LoadBackups();
                    UpdateStatistics();
                }
                else
                {
                    MessageBox.Show($"فشل الحذف: {result.Error}", "خطأ", 
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        
        private void BtnBrowseLocation_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "اختر مجلد النسخ الاحتياطي الجديد";
                dialog.ShowNewFolderButton = true;
                dialog.SelectedPath = _configService.Cleaning.BackupLocation;
                
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    var txtBackupLocation = FindControl<TextBox>("txtBackupLocation");
                    if (txtBackupLocation != null)
                    {
                        txtBackupLocation.Text = dialog.SelectedPath;
                        _configService.SetSetting("cleaning", "BackupLocation", dialog.SelectedPath);
                    }
                }
            }
        }
        
        private void NumKeepDays_ValueChanged(object sender, EventArgs e)
        {
            var numKeepDays = sender as NumericUpDown;
            if (numKeepDays != null)
            {
                _configService.SetSetting("cleaning", "KeepBackupDays", (int)numKeepDays.Value);
            }
        }
        
        private void BtnCleanupOld_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("هل تريد تنظيف جميع النسخ الاحتياطية الأقدم من الحد المحدد؟", 
                "تأكيد التنظيف", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _backupService.CleanupOldBackups();
                LoadBackups();
                UpdateStatistics();
                
                MessageBox.Show("تم تنظيف النسخ القديمة", "نجاح", 
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        
        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            LoadBackups();
            UpdateStatistics();
            _loggerService.LogInfo("تم تحديث قائمة النسخ الاحتياطية", "BackupForm");
        }
        
        private void BtnClose_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
        
        #endregion

        #region Backup Management
        
        private void LoadBackups()
        {
            _backups = _backupService.GetBackupList();
            UpdateBackupsGrid();
        }
        
        private void UpdateBackupsGrid()
        {
            backupsGrid.Rows.Clear();
            
            foreach (var backup in _backups)
            {
                backupsGrid.Rows.Add(
                    backup.Id,
                    backup.Name,
                    backup.Created.ToString("yyyy-MM-dd HH:mm"),
                    FormatFileSize(backup.Size),
                    backup.FilePath
                );
            }
        }
        
        private void LoadBackupDetails(int backupId)
        {
            var backup = _backups.Find(b => b.Id == backupId);
            
            if (backup == null)
                return;
            
            string details = $@"
اسم النسخة: {backup.Name}
مسار الملف: {backup.FilePath}
تاريخ الإنشاء: {backup.Created:yyyy-MM-dd HH:mm:ss}
حجم الملف: {FormatFileSize(backup.Size)}
            ";
            
            backupDetails.Text = details;
        }
        
        private void UpdateStatistics()
        {
            var lblStatistics = FindControl<Label>("lblStatistics");
            if (lblStatistics == null) return;
            
            var stats = _backupService.GetBackupStatistics();
            
            string statsText = $@"
📊 إحصائيات النسخ الاحتياطية:
────────────────────────────
• عدد النسخ الاحتياطية: {stats.TotalBackups}
• الحجم الإجمالي: {FormatFileSize(stats.TotalSize)}
• الموقع: {stats.BackupLocation}
            ";
            
            if (stats.OldestBackup.HasValue)
            {
                statsText += $"• أقدم نسخة: {stats.OldestBackup.Value:yyyy-MM-dd}\n";
            }
            
            if (stats.NewestBackup.HasValue)
            {
                statsText += $"• أحدث نسخة: {stats.NewestBackup.Value:yyyy-MM-dd}\n";
            }
            
            if (!string.IsNullOrEmpty(stats.Error))
            {
                statsText += $"\n⚠️ خطأ: {stats.Error}";
            }
            
            lblStatistics.Text = statsText;
        }
        
        #endregion

        #region Helper Methods
        
        private T FindControl<T>(string name) where T : Control
        {
            foreach (Control control in this.Controls)
            {
                if (control is TabControl tabControl)
                {
                    foreach (TabPage tabPage in tabControl.TabPages)
                    {
                        var found = FindControlRecursive<T>(tabPage, name);
                        if (found != null)
                            return found;
                    }
                }
            }
            return null;
        }
        
        private T FindControlRecursive<T>(Control parent, string name) where T : Control
        {
            if (parent.Name == name && parent is T typedControl)
                return typedControl;
            
            foreach (Control control in parent.Controls)
            {
                if (control.Name == name && control is T typedControl2)
                    return typedControl2;
                
                if (control.HasChildren)
                {
                    var found = FindControlRecursive<T>(control, name);
                    if (found != null)
                        return found;
                }
            }
            
            return null;
        }
        
        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "بايت", "كيلوبايت", "ميجابايت", "جيجابايت" };
            double len = bytes;
            int order = 0;
            
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            
            return string.Format("{0:0.##} {1}", len, sizes[order]);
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
                else if (control is DataGridView dgv)
                {
                    dgv.BackgroundColor = _configService.IsDarkMode ? Color.FromArgb(45, 45, 45) : Color.White;
                    dgv.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                    dgv.GridColor = _configService.IsDarkMode ? Color.FromArgb(80, 80, 80) : Color.LightGray;
                    dgv.ColumnHeadersDefaultCellStyle.BackColor = _configService.IsDarkMode ? Color.FromArgb(60, 60, 60) : Color.FromArgb(240, 240, 240);
                    dgv.ColumnHeadersDefaultCellStyle.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                    dgv.RowsDefaultCellStyle.BackColor = _configService.IsDarkMode ? Color.FromArgb(45, 45, 45) : Color.White;
                    dgv.RowsDefaultCellStyle.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                    dgv.AlternatingRowsDefaultCellStyle.BackColor = _configService.IsDarkMode ? Color.FromArgb(55, 55, 55) : Color.FromArgb(248, 248, 248);
                }
                else if (control is RichTextBox rtb)
                {
                    rtb.BackColor = _configService.IsDarkMode ? Color.FromArgb(60, 60, 60) : Color.White;
                    rtb.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                }
                else if (control is TextBox textBox)
                {
                    textBox.BackColor = _configService.IsDarkMode ? Color.FromArgb(60, 60, 60) : Color.White;
                    textBox.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                }
                else if (control is Button button && button != btnCreateBackup)
                {
                    button.BackColor = _configService.IsDarkMode ? Color.FromArgb(70, 70, 70) : SystemColors.Control;
                    button.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                }
                else if (control is Label label)
                {
                    label.BackColor = Color.Transparent;
                    label.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                }
                else if (control is CheckedListBox clb)
                {
                    clb.BackColor = _configService.IsDarkMode ? Color.FromArgb(60, 60, 60) : Color.White;
                    clb.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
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
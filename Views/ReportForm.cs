using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using SmartCleaner.Services;

namespace SmartCleaner.Views
{
    /// <summary>
    /// نافذة التقارير التفصيلية
    /// </summary>
    public partial class ReportForm : Form
    {
        #region Fields
        
        private readonly ILoggerService _loggerService;
        private readonly CleanerService _cleanerService;
        private readonly ConfigService _configService;
        
        // عناصر التحكم
        private TabControl reportTabControl;
        private DataGridView reportsGrid;
        private RichTextBox reportDetails;
        private Button btnGenerate;
        private Button btnExport;
        private Button btnDelete;
        private Button btnRefresh;
        private Button btnClose;
        
        // بيانات التقارير
        private List<ReportInfo> _reports;
        
        #endregion

        #region Constructor
        
        public ReportForm(ILoggerService loggerService, CleanerService cleanerService, ConfigService configService)
        {
            _loggerService = loggerService ?? throw new ArgumentNullException(nameof(loggerService));
            _cleanerService = cleanerService ?? throw new ArgumentNullException(nameof(cleanerService));
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
            
            InitializeComponent();
            LoadReports();
            ApplyTheme();
            
            _loggerService.LogInfo("تم فتح نافذة التقارير", "ReportForm");
        }
        
        #endregion

        #region Initialization
        
        private void InitializeComponent()
        {
            // إعدادات النافذة
            this.Text = "📊 التقارير التفصيلية";
            this.Size = new Size(900, 700);
            this.StartPosition = FormStartPosition.CenterParent;
            this.MinimumSize = new Size(700, 500);
            this.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;
            
            // إنشاء TabControl للتقرير
            CreateTabControl();
            
            // إنشاء أزرار التحكم
            CreateControlButtons();
            
            // معالج اختيار تقرير
            reportsGrid.SelectionChanged += ReportsGrid_SelectionChanged;
        }
        
        private void CreateTabControl()
        {
            reportTabControl = new TabControl();
            reportTabControl.Dock = DockStyle.Fill;
            reportTabControl.Appearance = TabAppearance.FlatButtons;
            reportTabControl.ItemSize = new Size(100, 30);
            reportTabControl.SizeMode = TabSizeMode.Fixed;
            
            // إنشاء التبويبات
            CreateReportsListTab();
            CreateReportDetailsTab();
            CreateStatisticsTab();
            
            this.Controls.Add(reportTabControl);
        }
        
        private void CreateReportsListTab()
        {
            TabPage listTab = new TabPage("قائمة التقارير");
            listTab.Padding = new Padding(10);
            
            // العنوان
            Label titleLabel = new Label();
            titleLabel.Text = "📋 التقارير المحفوظة";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.Location = new Point(10, 10);
            titleLabel.Size = new Size(300, 30);
            listTab.Controls.Add(titleLabel);
            
            // شبكة التقارير
            reportsGrid = new DataGridView();
            reportsGrid.Location = new Point(10, 50);
            reportsGrid.Size = new Size(840, 500);
            reportsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            reportsGrid.ReadOnly = true;
            reportsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            reportsGrid.AllowUserToAddRows = false;
            reportsGrid.AllowUserToDeleteRows = false;
            reportsGrid.RowHeadersVisible = false;
            reportsGrid.MultiSelect = false;
            
            // إضافة الأعمدة
            reportsGrid.Columns.Add("Id", "م");
            reportsGrid.Columns["Id"].Width = 50;
            
            reportsGrid.Columns.Add("Name", "اسم التقرير");
            reportsGrid.Columns["Name"].Width = 200;
            
            reportsGrid.Columns.Add("Date", "التاريخ");
            reportsGrid.Columns["Date"].Width = 150;
            
            reportsGrid.Columns.Add("Type", "النوع");
            reportsGrid.Columns["Type"].Width = 100;
            
            reportsGrid.Columns.Add("Size", "الحجم");
            reportsGrid.Columns["Size"].Width = 100;
            
            reportsGrid.Columns.Add("Status", "الحالة");
            reportsGrid.Columns["Status"].Width = 100;
            
            listTab.Controls.Add(reportsGrid);
            
            reportTabControl.TabPages.Add(listTab);
        }
        
        private void CreateReportDetailsTab()
        {
            TabPage detailsTab = new TabPage("تفاصيل التقرير");
            detailsTab.Padding = new Padding(10);
            
            // العنوان
            Label titleLabel = new Label();
            titleLabel.Text = "📄 تفاصيل التقرير المحدد";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.Location = new Point(10, 10);
            titleLabel.Size = new Size(300, 30);
            detailsTab.Controls.Add(titleLabel);
            
            // معلومات التقرير
            Panel infoPanel = new Panel();
            infoPanel.Location = new Point(10, 50);
            infoPanel.Size = new Size(840, 100);
            infoPanel.BorderStyle = BorderStyle.FixedSingle;
            infoPanel.Padding = new Padding(10);
            
            Label lblReportInfo = new Label();
            lblReportInfo.Name = "lblReportInfo";
            lblReportInfo.Text = "اختر تقريراً من القائمة لعرض تفاصيله";
            lblReportInfo.Location = new Point(10, 10);
            lblReportInfo.Size = new Size(800, 80);
            lblReportInfo.Font = new Font("Segoe UI", 11, FontStyle.Regular);
            infoPanel.Controls.Add(lblReportInfo);
            
            detailsTab.Controls.Add(infoPanel);
            
            // محتوى التقرير
            Label contentLabel = new Label();
            contentLabel.Text = "محتوى التقرير:";
            contentLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            contentLabel.Location = new Point(10, 160);
            contentLabel.Size = new Size(200, 30);
            detailsTab.Controls.Add(contentLabel);
            
            reportDetails = new RichTextBox();
            reportDetails.Location = new Point(10, 200);
            reportDetails.Size = new Size(840, 350);
            reportDetails.Font = new Font("Consolas", 10);
            reportDetails.ReadOnly = true;
            reportDetails.WordWrap = true;
            reportDetails.ScrollBars = RichTextBoxScrollBars.Vertical;
            detailsTab.Controls.Add(reportDetails);
            
            reportTabControl.TabPages.Add(detailsTab);
        }
        
        private void CreateStatisticsTab()
        {
            TabPage statsTab = new TabPage("الإحصائيات");
            statsTab.Padding = new Padding(10);
            
            // العنوان
            Label titleLabel = new Label();
            titleLabel.Text = "📈 إحصائيات التقارير";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.Location = new Point(10, 10);
            titleLabel.Size = new Size(300, 30);
            statsTab.Controls.Add(titleLabel);
            
            // إحصائيات عامة
            Panel statsPanel = new Panel();
            statsPanel.Location = new Point(10, 50);
            statsPanel.Size = new Size(840, 200);
            statsPanel.BorderStyle = BorderStyle.FixedSingle;
            statsPanel.Padding = new Padding(10);
            
            Label lblStats = new Label();
            lblStats.Name = "lblStats";
            lblStats.Text = "جاري تحميل الإحصائيات...";
            lblStats.Location = new Point(10, 10);
            lblStats.Size = new Size(800, 180);
            lblStats.Font = new Font("Segoe UI", 11, FontStyle.Regular);
            statsPanel.Controls.Add(lblStats);
            
            statsTab.Controls.Add(statsPanel);
            
            // مخطط إحصائي
            Label chartLabel = new Label();
            chartLabel.Text = "توزيع التقارير حسب النوع:";
            chartLabel.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            chartLabel.Location = new Point(10, 270);
            chartLabel.Size = new Size(300, 30);
            statsTab.Controls.Add(chartLabel);
            
            Panel chartPanel = new Panel();
            chartPanel.Name = "chartPanel";
            chartPanel.Location = new Point(10, 310);
            chartPanel.Size = new Size(840, 240);
            chartPanel.BorderStyle = BorderStyle.FixedSingle;
            chartPanel.BackColor = Color.White;
            statsTab.Controls.Add(chartPanel);
            
            reportTabControl.TabPages.Add(statsTab);
        }
        
        private void CreateControlButtons()
        {
            Panel buttonPanel = new Panel();
            buttonPanel.Dock = DockStyle.Bottom;
            buttonPanel.Height = 60;
            buttonPanel.Padding = new Padding(10);
            
            // زر إنشاء تقرير جديد
            btnGenerate = new Button();
            btnGenerate.Text = "🆕 إنشاء تقرير جديد";
            btnGenerate.Size = new Size(150, 40);
            btnGenerate.Location = new Point(680, 10);
            btnGenerate.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btnGenerate.BackColor = Color.FromArgb(0, 120, 215);
            btnGenerate.ForeColor = Color.White;
            btnGenerate.FlatStyle = FlatStyle.Flat;
            btnGenerate.FlatAppearance.BorderSize = 0;
            btnGenerate.Click += BtnGenerate_Click;
            buttonPanel.Controls.Add(btnGenerate);
            
            // زر تصدير
            btnExport = new Button();
            btnExport.Text = "📤 تصدير";
            btnExport.Size = new Size(100, 40);
            btnExport.Location = new Point(570, 10);
            btnExport.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnExport.Click += BtnExport_Click;
            buttonPanel.Controls.Add(btnExport);
            
            // زر حذف
            btnDelete = new Button();
            btnDelete.Text = "🗑️ حذف";
            btnDelete.Size = new Size(100, 40);
            btnDelete.Location = new Point(460, 10);
            btnDelete.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnDelete.Click += BtnDelete_Click;
            buttonPanel.Controls.Add(btnDelete);
            
            // زر تحديث
            btnRefresh = new Button();
            btnRefresh.Text = "🔄 تحديث";
            btnRefresh.Size = new Size(100, 40);
            btnRefresh.Location = new Point(350, 10);
            btnRefresh.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnRefresh.Click += BtnRefresh_Click;
            buttonPanel.Controls.Add(btnRefresh);
            
            // زر إغلاق
            btnClose = new Button();
            btnClose.Text = "🚪 إغلاق";
            btnClose.Size = new Size(100, 40);
            btnClose.Location = new Point(240, 10);
            btnClose.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnClose.Click += BtnClose_Click;
            buttonPanel.Controls.Add(btnClose);
            
            this.Controls.Add(buttonPanel);
        }
        
        #endregion

        #region Event Handlers
        
        private void ReportsGrid_SelectionChanged(object sender, EventArgs e)
        {
            if (reportsGrid.SelectedRows.Count > 0)
            {
                var selectedRow = reportsGrid.SelectedRows[0];
                int reportId = Convert.ToInt32(selectedRow.Cells["Id"].Value);
                
                LoadReportDetails(reportId);
            }
        }
        
        private void BtnGenerate_Click(object sender, EventArgs e)
        {
            using (GenerateReportDialog dialog = new GenerateReportDialog(_cleanerService, _loggerService))
            {
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    LoadReports();
                    UpdateStatistics();
                    
                    _loggerService.LogSuccess("تم إنشاء تقرير جديد", "ReportForm");
                }
            }
        }
        
        private void BtnExport_Click(object sender, EventArgs e)
        {
            if (reportsGrid.SelectedRows.Count == 0)
            {
                MessageBox.Show("اختر تقريراً للتصدير", "تحذير", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            using (SaveFileDialog saveDialog = new SaveFileDialog())
            {
                saveDialog.Filter = "ملف نصي (*.txt)|*.txt|ملف HTML (*.html)|*.html|ملف CSV (*.csv)|*.csv|ملف PDF (*.pdf)|*.pdf";
                saveDialog.Title = "تصدير التقرير";
                saveDialog.DefaultExt = "txt";
                
                if (saveDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var selectedRow = reportsGrid.SelectedRows[0];
                        int reportId = Convert.ToInt32(selectedRow.Cells["Id"].Value);
                        var report = _reports.Find(r => r.Id == reportId);
                        
                        if (report != null)
                        {
                            ExportReport(report, saveDialog.FileName);
                            _loggerService.LogSuccess($"تم تصدير التقرير إلى: {saveDialog.FileName}", "ReportForm");
                            
                            MessageBox.Show("تم تصدير التقرير بنجاح", "نجاح", 
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }
                    catch (Exception ex)
                    {
                        _loggerService.LogError($"فشل تصدير التقرير: {ex.Message}", "ReportForm");
                        MessageBox.Show($"فشل تصدير التقرير: {ex.Message}", "خطأ", 
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
        
        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (reportsGrid.SelectedRows.Count == 0)
            {
                MessageBox.Show("اختر تقريراً للحذف", "تحذير", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            
            var selectedRow = reportsGrid.SelectedRows[0];
            string reportName = selectedRow.Cells["Name"].Value.ToString();
            
            if (MessageBox.Show($"هل تريد حذف التقرير '{reportName}'؟", "تأكيد الحذف",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try
                {
                    int reportId = Convert.ToInt32(selectedRow.Cells["Id"].Value);
                    var report = _reports.Find(r => r.Id == reportId);
                    
                    if (report != null && File.Exists(report.FilePath))
                    {
                        File.Delete(report.FilePath);
                        LoadReports();
                        UpdateStatistics();
                        
                        _loggerService.LogInfo($"تم حذف التقرير: {reportName}", "ReportForm");
                    }
                }
                catch (Exception ex)
                {
                    _loggerService.LogError($"فشل حذف التقرير: {ex.Message}", "ReportForm");
                    MessageBox.Show($"فشل حذف التقرير: {ex.Message}", "خطأ", 
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        
        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            LoadReports();
            UpdateStatistics();
            _loggerService.LogInfo("تم تحديث قائمة التقارير", "ReportForm");
        }
        
        private void BtnClose_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
        
        #endregion

        #region Report Management
        
        private void LoadReports()
        {
            _reports = new List<ReportInfo>();
            
            try
            {
                string reportsPath = _configService.ReportsDirectory;
                
                if (!Directory.Exists(reportsPath))
                {
                    Directory.CreateDirectory(reportsPath);
                    return;
                }
                
                // البحث عن ملفات التقارير
                var reportFiles = Directory.GetFiles(reportsPath, "*.txt");
                int id = 1;
                
                foreach (var file in reportFiles)
                {
                    var fileInfo = new FileInfo(file);
                    var report = new ReportInfo
                    {
                        Id = id++,
                        Name = Path.GetFileNameWithoutExtension(file),
                        FilePath = file,
                        Date = fileInfo.LastWriteTime,
                        Size = fileInfo.Length,
                        Type = "نصي"
                    };
                    
                    _reports.Add(report);
                }
                
                // تحديث الشبكة
                UpdateReportsGrid();
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل تحميل التقارير: {ex.Message}", "ReportForm");
                MessageBox.Show($"فشل تحميل التقارير: {ex.Message}", "خطأ", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        private void UpdateReportsGrid()
        {
            reportsGrid.Rows.Clear();
            
            foreach (var report in _reports)
            {
                reportsGrid.Rows.Add(
                    report.Id,
                    report.Name,
                    report.Date.ToString("yyyy-MM-dd HH:mm"),
                    report.Type,
                    FormatFileSize(report.Size),
                    "✅ جاهز"
                );
            }
            
            // تحديث العنوان
            reportsGrid.Columns["Name"].HeaderText = $"اسم التقرير ({_reports.Count})";
        }
        
        private void LoadReportDetails(int reportId)
        {
            var report = _reports.Find(r => r.Id == reportId);
            
            if (report == null || !File.Exists(report.FilePath))
                return;
            
            try
            {
                // تحديث معلومات التقرير
                var lblReportInfo = FindControl<Label>("lblReportInfo");
                if (lblReportInfo != null)
                {
                    lblReportInfo.Text = $@"
اسم التقرير: {report.Name}
مسار الملف: {report.FilePath}
التاريخ: {report.Date:yyyy-MM-dd HH:mm:ss}
الحجم: {FormatFileSize(report.Size)}
النوع: {report.Type}
                    ";
                }
                
                // تحميل محتوى التقرير
                string content = File.ReadAllText(report.FilePath, System.Text.Encoding.UTF8);
                reportDetails.Text = content;
                
                // التبديل إلى تبويب التفاصيل
                reportTabControl.SelectedIndex = 1;
            }
            catch (Exception ex)
            {
                _loggerService.LogError($"فشل تحميل تفاصيل التقرير: {ex.Message}", "ReportForm");
                reportDetails.Text = $"فشل تحميل التقرير: {ex.Message}";
            }
        }
        
        private void UpdateStatistics()
        {
            var lblStats = FindControl<Label>("lblStats");
            if (lblStats == null) return;
            
            if (_reports.Count == 0)
            {
                lblStats.Text = "لا توجد تقارير متاحة.\nاستخدم زر 'إنشاء تقرير جديد' لبدء إنشاء التقارير.";
                return;
            }
            
            // حساب الإحصائيات
            long totalSize = 0;
            var reportsByType = new Dictionary<string, int>();
            var reportsByDay = new Dictionary<string, int>();
            
            foreach (var report in _reports)
            {
                totalSize += report.Size;
                
                // حسب النوع
                if (!reportsByType.ContainsKey(report.Type))
                    reportsByType[report.Type] = 0;
                reportsByType[report.Type]++;
                
                // حسب اليوم
                string day = report.Date.ToString("yyyy-MM-dd");
                if (!reportsByDay.ContainsKey(day))
                    reportsByDay[day] = 0;
                reportsByDay[day]++;
            }
            
            // بناء نص الإحصائيات
            string statsText = $@"
📊 إحصائيات التقارير:
────────────────────
• العدد الإجمالي: {_reports.Count} تقرير
• الحجم الإجمالي: {FormatFileSize(totalSize)}
• أحدث تقرير: {_reports[0].Date:yyyy-MM-dd HH:mm}
• أقدم تقرير: {_reports[_reports.Count - 1].Date:yyyy-MM-dd HH:mm}

📈 التوزيع حسب النوع:
";
            
            foreach (var kvp in reportsByType)
            {
                double percentage = (double)kvp.Value / _reports.Count * 100;
                statsText += $"  • {kvp.Key}: {kvp.Value} ({percentage:F1}%)\n";
            }
            
            lblStats.Text = statsText;
            
            // تحديث المخطط
            DrawChart(reportsByType);
        }
        
        private void DrawChart(Dictionary<string, int> reportsByType)
        {
            var chartPanel = FindControl<Panel>("chartPanel");
            if (chartPanel == null) return;
            
            // مسح الرسم السابق
            using (var graphics = chartPanel.CreateGraphics())
            {
                graphics.Clear(Color.White);
                
                if (reportsByType.Count == 0)
                    return;
                
                // حساب الأبعاد
                int margin = 20;
                int chartWidth = chartPanel.Width - margin * 2;
                int chartHeight = chartPanel.Height - margin * 2;
                int barWidth = chartWidth / reportsByType.Count - 10;
                
                // إيجاد القيمة الأعلى للمقارنة
                int maxValue = 0;
                foreach (var value in reportsByType.Values)
                {
                    if (value > maxValue)
                        maxValue = value;
                }
                
                // رسم الأعمدة
                int x = margin;
                int colorIndex = 0;
                Color[] colors = { Color.Blue, Color.Green, Color.Red, Color.Orange, Color.Purple, Color.Teal };
                
                foreach (var kvp in reportsByType)
                {
                    // حساب ارتفاع العمود
                    int barHeight = (int)((double)kvp.Value / maxValue * (chartHeight - 50));
                    int y = chartPanel.Height - margin - barHeight;
                    
                    // رسم العمود
                    Color color = colors[colorIndex % colors.Length];
                    using (var brush = new SolidBrush(color))
                    {
                        graphics.FillRectangle(brush, x, y, barWidth, barHeight);
                        graphics.DrawRectangle(Pens.Black, x, y, barWidth, barHeight);
                    }
                    
                    // كتابة القيمة
                    graphics.DrawString(kvp.Value.ToString(), 
                        new Font("Segoe UI", 9), 
                        Brushes.Black, 
                        x + barWidth / 2 - 10, 
                        y - 20);
                    
                    // كتابة النوع
                    graphics.DrawString(kvp.Key, 
                        new Font("Segoe UI", 9), 
                        Brushes.Black, 
                        x, 
                        chartPanel.Height - margin + 5);
                    
                    x += barWidth + 10;
                    colorIndex++;
                }
                
                // عنوان المخطط
                graphics.DrawString("توزيع التقارير حسب النوع", 
                    new Font("Segoe UI", 12, FontStyle.Bold), 
                    Brushes.Black, 
                    chartPanel.Width / 2 - 100, 
                    10);
            }
        }
        
        private void ExportReport(ReportInfo report, string exportPath)
        {
            string extension = Path.GetExtension(exportPath).ToLower();
            
            switch (extension)
            {
                case ".txt":
                    File.Copy(report.FilePath, exportPath, true);
                    break;
                    
                case ".html":
                    ExportAsHtml(report, exportPath);
                    break;
                    
                case ".csv":
                    ExportAsCsv(report, exportPath);
                    break;
                    
                case ".pdf":
                    // في الإصدار الحقيقي، نستخدم مكتبة مثل iTextSharp
                    ExportAsText(report, exportPath);
                    break;
                    
                default:
                    ExportAsText(report, exportPath);
                    break;
            }
        }
        
        private void ExportAsHtml(ReportInfo report, string exportPath)
        {
            string content = File.ReadAllText(report.FilePath, System.Text.Encoding.UTF8);
            
            string html = $@"
<!DOCTYPE html>
<html dir='rtl' lang='ar'>
<head>
    <meta charset='UTF-8'>
    <title>تقرير Smart Cleaner - {report.Name}</title>
    <style>
        body {{ 
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; 
            direction: rtl; 
            margin: 40px;
            background-color: #f5f5f5;
        }}
        .header {{ 
            background-color: #0078D7; 
            color: white; 
            padding: 20px; 
            border-radius: 10px;
            margin-bottom: 20px;
        }}
        .content {{ 
            background-color: white; 
            padding: 20px; 
            border-radius: 10px;
            box-shadow: 0 2px 10px rgba(0,0,0,0.1);
        }}
        .info {{ 
            background-color: #f8f9fa; 
            padding: 15px; 
            border-right: 4px solid #0078D7;
            margin-bottom: 20px;
            border-radius: 5px;
        }}
        .footer {{ 
            text-align: center; 
            margin-top: 30px; 
            color: #666; 
            font-size: 0.9em;
        }}
        pre {{ 
            background-color: #f8f9fa; 
            padding: 15px; 
            border-radius: 5px;
            overflow-x: auto;
            font-family: 'Consolas', monospace;
        }}
    </style>
</head>
<body>
    <div class='header'>
        <h1>🧹 تقرير Smart Cleaner</h1>
        <h2>{report.Name}</h2>
    </div>
    
    <div class='info'>
        <strong>معلومات التقرير:</strong><br>
        • اسم التقرير: {report.Name}<br>
        • تاريخ الإنشاء: {report.Date:yyyy-MM-dd HH:mm:ss}<br>
        • حجم الملف: {FormatFileSize(report.Size)}<br>
        • نوع التقرير: {report.Type}
    </div>
    
    <div class='content'>
        <h3>محتوى التقرير:</h3>
        <pre>{content}</pre>
    </div>
    
    <div class='footer'>
        تم إنشاء بواسطة Smart Cleaner<br>
        {DateTime.Now:yyyy-MM-dd HH:mm:ss}
    </div>
</body>
</html>
            ";
            
            File.WriteAllText(exportPath, html, System.Text.Encoding.UTF8);
        }
        
        private void ExportAsCsv(ReportInfo report, string exportPath)
        {
            string content = File.ReadAllText(report.FilePath, System.Text.Encoding.UTF8);
            var lines = content.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
            
            using (var writer = new StreamWriter(exportPath, false, System.Text.Encoding.UTF8))
            {
                writer.WriteLine("Timestamp,Level,Source,Message");
                
                foreach (var line in lines)
                {
                    var parts = line.Split(new[] { "] [" }, StringSplitOptions.None);
                    if (parts.Length >= 4)
                    {
                        string timestamp = parts[0].TrimStart('[');
                        string level = parts[1];
                        string source = parts[2];
                        string message = parts[3].Substring(3); // إزالة " - "
                        
                        writer.WriteLine($"\"{timestamp}\",\"{level}\",\"{source}\",\"{message}\"");
                    }
                }
            }
        }
        
        private void ExportAsText(ReportInfo report, string exportPath)
        {
            string content = File.ReadAllText(report.FilePath, System.Text.Encoding.UTF8);
            
            string header = $@"
========================================
🧹 تقرير Smart Cleaner
========================================
اسم التقرير: {report.Name}
تاريخ الإنشاء: {report.Date:yyyy-MM-dd HH:mm:ss}
حجم الملف: {FormatFileSize(report.Size)}
نوع التقرير: {report.Type}
========================================

";
            
            File.WriteAllText(exportPath, header + content, System.Text.Encoding.UTF8);
        }
        
        #endregion

        #region Helper Methods
        
        private T FindControl<T>(string name) where T : Control
        {
            foreach (Control control in this.Controls)
            {
                var found = FindControlRecursive<T>(control, name);
                if (found != null)
                    return found;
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
                else if (control is Panel panel && panel.Name != "chartPanel")
                {
                    panel.BackColor = _configService.IsDarkMode ? Color.FromArgb(45, 45, 45) : Color.White;
                    panel.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                }
                else if (control is Label label)
                {
                    label.BackColor = Color.Transparent;
                    label.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                }
                else if (control is Button button && button != btnGenerate)
                {
                    button.BackColor = _configService.IsDarkMode ? Color.FromArgb(70, 70, 70) : SystemColors.Control;
                    button.ForeColor = _configService.IsDarkMode ? Color.White : Color.Black;
                }
                
                if (control.HasChildren)
                {
                    ApplyThemeToControls(control.Controls);
                }
            }
        }
        
        #endregion

        #region Supporting Classes
        
        /// <summary>
        /// معلومات التقرير
        /// </summary>
        private class ReportInfo
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string FilePath { get; set; }
            public DateTime Date { get; set; }
            public long Size { get; set; }
            public string Type { get; set; }
        }
        
        #endregion
    }
    
    /// <summary>
    /// نافذة إنشاء تقرير جديد
    /// </summary>
    internal class GenerateReportDialog : Form
    {
        private readonly CleanerService _cleanerService;
        private readonly ILoggerService _loggerService;
        
        public GenerateReportDialog(CleanerService cleanerService, ILoggerService loggerService)
        {
            _cleanerService = cleanerService;
            _loggerService = loggerService;
            
            InitializeComponent();
        }
        
        private void InitializeComponent()
        {
            this.Text = "إنشاء تقرير جديد";
            this.Size = new Size(500, 400);
            this.StartPosition = FormStartPosition.CenterParent;
            this.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;
            
            // محتوى النافذة
            Label titleLabel = new Label();
            titleLabel.Text = "إنشاء تقرير جديد";
            titleLabel.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            titleLabel.Location = new Point(20, 20);
            titleLabel.Size = new Size(400, 30);
            this.Controls.Add(titleLabel);
            
            // سيتم تنفيذها في الإصدار الكامل
            MessageBox.Show("نافذة إنشاء التقارير قيد التطوير", "قريباً", 
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
using System;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;

namespace SmartCleaner.Resources
{
    /// <summary>
    /// فئة مساعدة للوصول إلى الموارد العربية
    /// </summary>
    public static class AppResources
    {
        #region Fields
        
        private static readonly string ResourcesPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "Resources");
        
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
        
        #endregion

        #region String Resources
        
        /// <summary>
        /// مدير الموارد للوصول إلى النصوص
        /// </summary>
        private static readonly System.Resources.ResourceManager ResourceManager = 
            new System.Resources.ResourceManager("SmartCleaner.Resources.Strings.Strings", typeof(AppResources).Assembly);

        /// <summary>
        /// الحصول على نص من الموارد
        /// </summary>
        public static string GetString(string key)
        {
            try
            {
                string value = ResourceManager.GetString(key);
                return value ?? key;
            }
            catch
            {
                return key; // إرجاع المفتاح نفسه في حالة الخطأ
            }
        }
        
        /// <summary>
        /// الحصول على نص مع معاملات
        /// </summary>
        public static string GetString(string key, params object[] args)
        {
            try
            {
                string format = GetString(key);
                return string.Format(format, args);
            }
            catch
            {
                return key;
            }
        }
        
        #endregion

        #region Theme Resources
        
        /// <summary>
        /// تحميل ثيم من ملف JSON
        /// </summary>
        public static ThemeConfig LoadTheme(string themeName)
        {
            try
            {
                string themePath = Path.Combine(ResourcesPath, "Themes", $"{themeName}.json");
                
                if (!File.Exists(themePath))
                {
                    // إرجاع ثيم افتراضي
                    return themeName.Contains("داكن", StringComparison.OrdinalIgnoreCase) 
                        ? CreateDefaultDarkTheme() 
                        : CreateDefaultLightTheme();
                }
                
                string json = File.ReadAllText(themePath, System.Text.Encoding.UTF8);
                return JsonSerializer.Deserialize<ThemeConfig>(json, JsonOptions);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"فشل تحميل الثيم: {ex.Message}", "خطأ", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return CreateDefaultLightTheme();
            }
        }
        
        /// <summary>
        /// حفظ الثيم إلى ملف
        /// </summary>
        public static void SaveTheme(ThemeConfig theme, string themeName)
        {
            try
            {
                string themesDir = Path.Combine(ResourcesPath, "Themes");
                if (!Directory.Exists(themesDir))
                {
                    Directory.CreateDirectory(themesDir);
                }
                
                string themePath = Path.Combine(themesDir, $"{themeName}.json");
                string json = JsonSerializer.Serialize(theme, JsonOptions);
                File.WriteAllText(themePath, json, System.Text.Encoding.UTF8);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"فشل حفظ الثيم: {ex.Message}", "خطأ", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        
        /// <summary>
        /// إنشاء ثيم فاتح افتراضي
        /// </summary>
        private static ThemeConfig CreateDefaultLightTheme()
        {
            return new ThemeConfig
            {
                ThemeName = "الوضع الفاتح",
                IsDarkMode = false,
                Colors = new ThemeColors
                {
                    Primary = "#0078D7",
                    Secondary = "#0063B1",
                    Background = "#FFFFFF",
                    Panel = "#F5F5F5",
                    Text = "#323232",
                    TextSecondary = "#666666",
                    Border = "#E0E0E0",
                    Success = "#28A745",
                    Warning = "#FFC107",
                    Error = "#DC3545",
                    Info = "#17A2B8"
                }
            };
        }
        
        /// <summary>
        /// إنشاء ثيم داكن افتراضي
        /// </summary>
        private static ThemeConfig CreateDefaultDarkTheme()
        {
            return new ThemeConfig
            {
                ThemeName = "الوضع الداكن",
                IsDarkMode = true,
                Colors = new ThemeColors
                {
                    Primary = "#0097FB",
                    Secondary = "#0086E0",
                    Background = "#1E1E1E",
                    Panel = "#2D2D2D",
                    Text = "#E0E0E0",
                    TextSecondary = "#A0A0A0",
                    Border = "#404040",
                    Success = "#20C997",
                    Warning = "#FFD43B",
                    Error = "#FA5252",
                    Info = "#15AABF"
                }
            };
        }
        
        #endregion

        #region Image Resources
        
        /// <summary>
        /// تحميل صورة من الموارد
        /// </summary>
        public static Image LoadImage(string imageName)
        {
            try
            {
                string imagePath = Path.Combine(ResourcesPath, "Images", imageName);
                
                if (File.Exists(imagePath))
                {
                    return Image.FromFile(imagePath);
                }
                
                // إرجاع صورة افتراضية إذا لم توجد الصورة
                return CreateDefaultImage();
            }
            catch
            {
                return CreateDefaultImage();
            }
        }
        
        /// <summary>
        /// إنشاء صورة افتراضية
        /// </summary>
        private static Image CreateDefaultImage()
        {
            // إنشاء صورة بسيطة كبديل
            Bitmap bitmap = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.FromArgb(0, 120, 215));
                g.DrawString("SC", new Font("Arial", 12), Brushes.White, new PointF(8, 8));
            }
            return bitmap;
        }
        
        #endregion

        #region Help Resources
        
        /// <summary>
        /// تحميل دليل المساعدة
        /// </summary>
        public static string LoadHelpGuide()
        {
            try
            {
                string helpPath = Path.Combine(ResourcesPath, "Help", "QuickGuide_ar.txt");
                
                if (File.Exists(helpPath))
                {
                    return File.ReadAllText(helpPath, System.Text.Encoding.UTF8);
                }
                
                return "دليل المساعدة غير متوفر حالياً.";
            }
            catch
            {
                return "فشل تحميل دليل المساعدة.";
            }
        }
        
        #endregion
    }

    #region Supporting Classes
    
    /// <summary>
    /// إعدادات الثيم
    /// </summary>
    public class ThemeConfig
    {
        public string ThemeName { get; set; }
        public bool IsDarkMode { get; set; }
        public ThemeColors Colors { get; set; }
        public ThemeFonts Fonts { get; set; }
        public ThemeControls Controls { get; set; }
        public ThemeAnimations Animations { get; set; }
    }
    
    /// <summary>
    /// ألوان الثيم
    /// </summary>
    public class ThemeColors
    {
        public string Primary { get; set; }
        public string Secondary { get; set; }
        public string Background { get; set; }
        public string Panel { get; set; }
        public string Text { get; set; }
        public string TextSecondary { get; set; }
        public string Border { get; set; }
        public string Success { get; set; }
        public string Warning { get; set; }
        public string Error { get; set; }
        public string Info { get; set; }
    }
    
    /// <summary>
    /// خطوط الثيم
    /// </summary>
    public class ThemeFonts
    {
        public string Primary { get; set; }
        public string Secondary { get; set; }
        public string Monospace { get; set; }
        public int BaseSize { get; set; }
        public int HeadingSize { get; set; }
        public int TitleSize { get; set; }
    }
    
    /// <summary>
    /// إعدادات عناصر التحكم
    /// </summary>
    public class ThemeControls
    {
        public int ButtonRadius { get; set; }
        public int PanelRadius { get; set; }
        public int BorderWidth { get; set; }
        public bool ShadowEnabled { get; set; }
    }
    
    /// <summary>
    /// إعدادات الحركات
    /// </summary>
    public class ThemeAnimations
    {
        public bool HoverEffect { get; set; }
        public int TransitionSpeed { get; set; }
    }
    
    /// <summary>
    /// قاموس النصوص (بديل مؤقت لملفات RESX)
    /// </summary>
    internal static class StringsDictionary
    {
        private static readonly System.Collections.Generic.Dictionary<string, string> _strings =
            new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // سيتم ملء هذا القاموس ديناميكياً من ملفات RESX
            // هذه أمثلة مؤقتة
            ["AppTitle"] = "🧹 Smart Cleaner - أداة التنظيف الذكي",
            ["WelcomeMessage"] = "مرحباً بك، {0}",
            ["StatusReady"] = "جاهز"
        };
        
        public static string GetString(string key)
        {
            return _strings.TryGetValue(key, out string value) ? value : key;
        }
    }
    
    #endregion
}
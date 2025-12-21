using System;
using System.Windows.Forms;
using SmartCleaner.Views;

namespace SmartCleaner
{
    internal static class Program
    {
        /// <summary>
        /// نقطة الدخول الرئيسية للتطبيق
        /// </summary>
        [STAThread]
        static void Main()
        {
            try
            {
                // تمكين المظهر الحديث
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                
                // دعم اللغة العربية
                SetArabicCulture();
                
                // تشغيل الواجهة الرئيسية
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                string errorMessage = $"حدث خطأ فادح أثناء بدء التشغيل:\n\n{ex.Message}\n\n{ex.StackTrace}";
                try
                {
                    MessageBox.Show(errorMessage, "خطأ في بدء التشغيل", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    System.IO.File.WriteAllText("startup_error.log", ex.ToString());
                }
                catch
                {
                    // فشل عرض الرسالة أو كتابة السجل
                }
                throw;
            }
        }
        
        /// <summary>
        /// ضبط إعدادات اللغة العربية
        /// </summary>
        static void SetArabicCulture()
        {
            try
            {
                // تعيين الثقافة العربية
                var culture = new System.Globalization.CultureInfo("ar-SA");
                System.Threading.Thread.CurrentThread.CurrentCulture = culture;
                System.Threading.Thread.CurrentThread.CurrentUICulture = culture;
            }
            catch
            {
                // تجاهل الخطأ في حالة عدم دعم الثقافة
            }
        }
    }
}
using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace AbadyPro
{
    static class Program
    {
        public const string Version = "1.0";
        public static Action<string> Log = s => { };

        public static string DataDir
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "ABADYPRO");
                Directory.CreateDirectory(d);
                return d;
            }
        }

        [STAThread]
        static void Main()
        {
            bool created;
            using (var mutex = new Mutex(true, "ABADYPRO_APP_SINGLE", out created))
            {
                if (!created)
                {
                    MessageBox.Show("برنامج ABADYPRO مفتوح بالفعل.", "ABADYPRO", MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
                    return;
                }
                // أرقام إنجليزية وتقويم ميلادي في التنسيق، والنصوص عربية
                var culture = new CultureInfo("en-US");
                CultureInfo.DefaultThreadCurrentCulture = culture;
                Thread.CurrentThread.CurrentCulture = culture;

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += (s, e) => ShowError(e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);
                Store.Load();
                Application.Run(new MainForm());
            }
        }

        static void ShowError(Exception ex)
        {
            try
            {
                File.AppendAllText(Path.Combine(DataDir, "errors.log"), DateTime.Now + "  " + ex + Environment.NewLine);
                MessageBox.Show("حدث خطأ غير متوقع:\n" + (ex == null ? "" : ex.Message), "ABADYPRO", MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
            }
            catch { }
        }

        public static bool Ask(string text, string title = "تأكيد")
        {
            return MessageBox.Show(text, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign) == DialogResult.Yes;
        }

        public static void Info(string text, string title = "ABADYPRO")
        {
            MessageBox.Show(text, title, MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
        }
    }
}

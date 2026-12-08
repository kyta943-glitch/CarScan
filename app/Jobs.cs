using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace AbadyPro
{
    class Job
    {
        public string Id, Action, Title, Status = "running", Progress = "", Summary = "";
        public readonly StringBuilder Out = new StringBuilder();
        public long FreedBytes;
        public int ExitCode;
        public DateTime Started = DateTime.Now, Ended;
        public bool NeedsRestart;
    }

    static class Jobs
    {
        static readonly ConcurrentDictionary<string, Job> All = new ConcurrentDictionary<string, Job>();

        public static readonly Dictionary<string, string> Titles = new Dictionary<string, string>
        {
            { "clean_temp", "حذف الملفات المؤقتة وسجلات الأعطال" },
            { "clean_browser", "حذف ذاكرة التخزين المؤقت للمتصفحات" },
            { "clean_updates", "حذف ملفات التحديثات القديمة" },
            { "clean_recycle", "تفريغ سلة المحذوفات" },
            { "flush_dns", "تنظيف ذاكرة DNS" },
            { "clean_all", "التنظيف الذكي الشامل" },
            { "optimize_drive", "تحسين القرص (TRIM / إلغاء التجزئة)" },
            { "power_high", "تفعيل وضع الأداء العالي" },
            { "power_balanced", "تفعيل وضع الطاقة المتوازن" },
            { "defender_update", "تحديث تعريفات الفيروسات" },
            { "defender_quick", "فحص سريع للفيروسات" },
            { "defender_full", "فحص كامل للفيروسات" },
            { "defender_remove", "حذف التهديدات المكتشفة" },
            { "defender_enable_rt", "تفعيل الحماية الفورية" },
            { "repair_sfc", "فحص وإصلاح ملفات النظام (SFC)" },
            { "repair_dism", "إصلاح صورة ويندوز (DISM)" },
            { "repair_chkdsk", "فحص القرص بحثاً عن الأخطاء (CHKDSK)" },
            { "network_reset", "إعادة ضبط الشبكة" },
            { "restore_point", "إنشاء نقطة استعادة للنظام" },
            { "restart", "إعادة تشغيل الكمبيوتر بعد دقيقة" },
            { "shutdown", "إيقاف تشغيل الكمبيوتر بعد دقيقة" },
            { "cancel_shutdown", "إلغاء إعادة التشغيل / الإيقاف" },
            { "restart_explorer", "إعادة تشغيل واجهة ويندوز (Explorer)" },
            { "firewall_on", "تفعيل جدار الحماية" },
            { "battery_report", "إنشاء تقرير صحة البطارية" },
            { "registry_fix", "تنظيف السجل (الريجستري) مع نسخة احتياطية" },
            { "clean_thumbs", "حذف ذاكرة الصور المصغرة" },
        };

        public static Job Start(string action)
        {
            if (!Titles.ContainsKey(action)) throw new Exception("أمر غير معروف: " + action);
            var running = All.Values.FirstOrDefault(j => j.Action == action && j.Status == "running");
            if (running != null) return running;
            var job = new Job { Id = Guid.NewGuid().ToString("N").Substring(0, 10), Action = action, Title = Titles[action] };
            All[job.Id] = job;
            Program.Log("بدء: " + job.Title);
            var t = new Thread(() => Exec(job)) { IsBackground = true };
            t.Start();
            return job;
        }

        public static bool AnyRunning { get { return All.Values.Any(j => j.Status == "running"); } }

        public static string Output(Job j)
        {
            lock (j.Out) return j.Out.ToString();
        }

        static void Line(Job j, string s)
        {
            if (s == null) return;
            s = s.Replace("\0", "").Trim();
            if (s.Length == 0) return;
            lock (j.Out)
            {
                j.Out.AppendLine(s);
                if (j.Out.Length > 30000) j.Out.Remove(0, j.Out.Length - 20000);
            }
            j.Progress = s;
        }

        static int Cmd(Job j, string file, string args, Encoding enc, int timeoutMs = -1)
        {
            int code = Util.Run(file, args, l => Line(j, l), enc, timeoutMs);
            j.ExitCode = code;
            return code;
        }

        static string Defender
        {
            get
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Windows Defender\MpCmdRun.exe");
                return p;
            }
        }

        static string PowerShell { get { return Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"); } }

        static void Exec(Job j)
        {
            try
            {
                switch (j.Action)
                {
                    case "clean_temp":
                        j.FreedBytes = Cleaner.CleanTemp(s => Line(j, s));
                        j.Summary = "تم تحرير " + Util.MB(j.FreedBytes) + " ميجابايت من الملفات المؤقتة.";
                        break;
                    case "clean_browser":
                        j.FreedBytes = Cleaner.CleanBrowsers(s => Line(j, s));
                        j.Summary = "تم تحرير " + Util.MB(j.FreedBytes) + " ميجابايت. (أغلق المتصفحات لتنظيف أكبر)";
                        break;
                    case "clean_updates":
                        j.FreedBytes = Cleaner.CleanUpdates(s => Line(j, s));
                        j.Summary = "تم تحرير " + Util.MB(j.FreedBytes) + " ميجابايت من ملفات التحديث القديمة.";
                        break;
                    case "clean_recycle":
                        j.FreedBytes = Cleaner.EmptyRecycleBin();
                        Line(j, "تم تفريغ سلة المحذوفات");
                        j.Summary = "تم تحرير " + Util.MB(j.FreedBytes) + " ميجابايت من سلة المحذوفات.";
                        break;
                    case "flush_dns":
                        Cmd(j, "ipconfig", "/flushdns", Util.Oem, 30000);
                        j.Summary = "تم تنظيف ذاكرة DNS — يحل كثيراً من مشاكل فتح المواقع.";
                        break;
                    case "clean_all":
                        Line(j, "1/5 الملفات المؤقتة…");
                        j.FreedBytes += Cleaner.CleanTemp(s => Line(j, s));
                        Line(j, "2/5 ذاكرة المتصفحات…");
                        j.FreedBytes += Cleaner.CleanBrowsers(s => Line(j, s));
                        Line(j, "3/5 ملفات التحديثات القديمة…");
                        j.FreedBytes += Cleaner.CleanUpdates(s => Line(j, s));
                        Line(j, "4/5 سلة المحذوفات…");
                        j.FreedBytes += Cleaner.EmptyRecycleBin();
                        Line(j, "5/5 ذاكرة DNS…");
                        Util.RunCapture("ipconfig", "/flushdns", Util.Oem, 30000);
                        j.Summary = "اكتمل التنظيف الذكي ✔ تم تحرير " + Util.MB(j.FreedBytes) + " ميجابايت.";
                        break;
                    case "optimize_drive":
                        Cmd(j, Path.Combine(Environment.SystemDirectory, "defrag.exe"), Path.GetPathRoot(Environment.SystemDirectory).TrimEnd('\\') + " /O /U", Util.Oem);
                        j.Summary = j.ExitCode == 0 ? "تم تحسين القرص بنجاح ✔" : "انتهى تحسين القرص (رمز " + j.ExitCode + ")";
                        break;
                    case "power_high":
                        Cmd(j, "powercfg", "/setactive SCHEME_MIN", Util.Oem, 30000);
                        j.Summary = j.ExitCode == 0 ? "تم تفعيل وضع الأداء العالي ✔ (يزيد استهلاك البطارية)" : "لم يتمكن من تفعيل الوضع — قد لا يكون متاحاً على هذا الجهاز.";
                        break;
                    case "power_balanced":
                        Cmd(j, "powercfg", "/setactive SCHEME_BALANCED", Util.Oem, 30000);
                        j.Summary = "تم تفعيل الوضع المتوازن ✔";
                        break;
                    case "defender_update":
                        Cmd(j, Defender, "-SignatureUpdate", Util.Oem);
                        j.Summary = j.ExitCode == 0 ? "تم تحديث تعريفات الفيروسات ✔" : "تعذّر التحديث — تأكد من اتصال الكمبيوتر بالإنترنت.";
                        break;
                    case "defender_quick":
                    case "defender_full":
                        Line(j, "جارٍ الفحص… قد يستغرق " + (j.Action == "defender_quick" ? "عدة دقائق" : "ساعة أو أكثر"));
                        Cmd(j, Defender, "-Scan -ScanType " + (j.Action == "defender_quick" ? "1" : "2"), Util.Oem);
                        long threats = Util.Wmi(@"root\Microsoft\Windows\Defender", "SELECT ThreatID FROM MSFT_MpThreat").Count;
                        j.Summary = j.ExitCode == 0 && threats == 0 ? "اكتمل الفحص: لم يُعثر على أي فيروسات ✔"
                            : j.ExitCode == 2 || threats > 0 ? "⚠ تم العثور على تهديدات (" + threats + "). استخدم «حذف التهديدات»."
                            : "انتهى الفحص (رمز " + j.ExitCode + ")";
                        break;
                    case "defender_remove":
                        Cmd(j, PowerShell, "-NoProfile -ExecutionPolicy Bypass -Command \"Remove-MpThreat\"", Util.Oem);
                        long left = Util.Wmi(@"root\Microsoft\Windows\Defender", "SELECT ThreatID FROM MSFT_MpThreat WHERE IsActive=TRUE").Count;
                        j.Summary = left == 0 ? "تم حذف التهديدات ✔" : "بقيت تهديدات نشطة (" + left + ") — أعد تشغيل الجهاز ثم افحص مرة أخرى.";
                        break;
                    case "defender_enable_rt":
                        Cmd(j, PowerShell, "-NoProfile -ExecutionPolicy Bypass -Command \"Set-MpPreference -DisableRealtimeMonitoring $false\"", Util.Oem, 60000);
                        j.Summary = "تم إرسال أمر تفعيل الحماية الفورية. إن بقيت معطلة ففعّلها يدوياً من «أمان Windows».";
                        break;
                    case "repair_sfc":
                        Line(j, "يستغرق الفحص 10–20 دقيقة تقريباً…");
                        Cmd(j, Path.Combine(Environment.SystemDirectory, "sfc.exe"), "/scannow", Encoding.Unicode);
                        j.Summary = SfcSummary(j);
                        break;
                    case "repair_dism":
                        Line(j, "يحتاج اتصالاً بالإنترنت وقد يستغرق 10–30 دقيقة…");
                        Cmd(j, Path.Combine(Environment.SystemDirectory, "dism.exe"), "/Online /Cleanup-Image /RestoreHealth", Util.Oem);
                        j.Summary = j.ExitCode == 0 ? "تم إصلاح صورة ويندوز بنجاح ✔ يُنصح بتشغيل فحص SFC بعدها." : "تعذّر إكمال الإصلاح (رمز " + j.ExitCode + ") — تأكد من الإنترنت وأعد المحاولة.";
                        break;
                    case "repair_chkdsk":
                        string drive = Path.GetPathRoot(Environment.SystemDirectory).TrimEnd('\\');
                        Cmd(j, Path.Combine(Environment.SystemDirectory, "chkdsk.exe"), drive + " /scan", Util.Oem);
                        j.Summary = j.ExitCode == 0 ? "القرص سليم ولا توجد أخطاء ✔"
                            : j.ExitCode == 1 ? "تم العثور على أخطاء وإصلاحها ✔"
                            : j.ExitCode == 2 ? "تم تنظيف بعض بيانات القرص ✔"
                            : "توجد أخطاء تحتاج إصلاحاً عند إعادة التشغيل.";
                        if (j.ExitCode == 3)
                        {
                            Util.RunCapture("cmd.exe", "/c echo Y| chkdsk " + drive + " /spotfix", Util.Oem, 60000);
                            j.NeedsRestart = true;
                            j.Summary = "توجد أخطاء في القرص — تمت جدولة إصلاحها عند إعادة التشغيل القادمة.";
                        }
                        break;
                    case "network_reset":
                        Cmd(j, "netsh", "winsock reset", Util.Oem, 60000);
                        Cmd(j, "netsh", "int ip reset", Util.Oem, 60000);
                        Cmd(j, "ipconfig", "/flushdns", Util.Oem, 30000);
                        j.NeedsRestart = true;
                        j.Summary = "تمت إعادة ضبط إعدادات الشبكة ✔ أعد تشغيل الكمبيوتر لتطبيقها. (سينقطع الاتصال بالجوال بعد إعادة التشغيل حتى يفتح البرنامج مجدداً)";
                        break;
                    case "restore_point":
                        Cmd(j, PowerShell, "-NoProfile -ExecutionPolicy Bypass -Command \"Enable-ComputerRestore -Drive '" + Path.GetPathRoot(Environment.SystemDirectory) + "' -ErrorAction SilentlyContinue; Checkpoint-Computer -Description 'ABADYPRO' -RestorePointType MODIFY_SETTINGS\"", Util.Oem, 600000);
                        j.Summary = j.ExitCode == 0 ? "تم إنشاء نقطة استعادة ✔ يمكنك الرجوع إليها إن حدثت مشكلة." : "تعذّر إنشاء نقطة الاستعادة. (ويندوز يسمح بنقطة واحدة كل 24 ساعة)";
                        break;
                    case "restart":
                        Cmd(j, "shutdown", "/r /t 60 /c \"ABADYPRO: إعادة تشغيل بعد دقيقة\"", Util.Oem, 15000);
                        j.Summary = "سيُعاد تشغيل الكمبيوتر بعد 60 ثانية. احفظ عملك.";
                        break;
                    case "shutdown":
                        Cmd(j, "shutdown", "/s /t 60 /c \"ABADYPRO: إيقاف التشغيل بعد دقيقة\"", Util.Oem, 15000);
                        j.Summary = "سيتوقف الكمبيوتر بعد 60 ثانية. احفظ عملك.";
                        break;
                    case "restart_explorer":
                        Util.RunCapture("taskkill", "/f /im explorer.exe", Util.Oem, 15000);
                        Thread.Sleep(1500);
                        System.Diagnostics.Process.Start(Path.Combine(Util.Win, "explorer.exe"));
                        Line(j, "تمت إعادة تشغيل Explorer");
                        j.Summary = "تمت إعادة تشغيل واجهة ويندوز ✔ (يحل تجمّد شريط المهام وسطح المكتب)";
                        break;
                    case "firewall_on":
                        Cmd(j, "netsh", "advfirewall set allprofiles state on", Util.Oem, 30000);
                        j.Summary = j.ExitCode == 0 ? "تم تفعيل جدار الحماية لجميع الشبكات ✔" : "تعذّر تفعيل جدار الحماية (رمز " + j.ExitCode + ")";
                        break;
                    case "battery_report":
                        string rep = Path.Combine(Program.DataDir, "battery-report.html");
                        Cmd(j, "powercfg", "/batteryreport /output \"" + rep + "\"", Util.Oem, 60000);
                        if (File.Exists(rep))
                        {
                            System.Diagnostics.Process.Start(rep);
                            j.Summary = "تم إنشاء تقرير البطارية وفتحه في المتصفح ✔";
                        }
                        else j.Summary = "تعذّر إنشاء التقرير — قد لا يحتوي الجهاز على بطارية.";
                        break;
                    case "registry_fix":
                        var issues = RegistryCleaner.Scan();
                        Line(j, "عدد المشاكل: " + issues.Count);
                        string backup = RegistryCleaner.Fix(issues, s => Line(j, s));
                        j.Summary = issues.Count == 0 ? "لا توجد مشاكل في السجل ✔" : "تم إصلاح " + issues.Count + " مشكلة ✔ النسخة الاحتياطية في: " + backup;
                        break;
                    case "clean_thumbs":
                        Util.RunCapture("taskkill", "/f /im explorer.exe", Util.Oem, 15000);
                        Thread.Sleep(1000);
                        foreach (var u in Util.UserProfiles())
                        {
                            string ex = Path.Combine(u, @"AppData\Local\Microsoft\Windows\Explorer");
                            try
                            {
                                foreach (var f in Directory.GetFiles(ex, "thumbcache_*.db"))
                                {
                                    try { long len = new FileInfo(f).Length; File.Delete(f); j.FreedBytes += len; } catch { }
                                }
                            }
                            catch { }
                        }
                        System.Diagnostics.Process.Start(Path.Combine(Util.Win, "explorer.exe"));
                        j.Summary = "تم حذف " + Util.MB(j.FreedBytes) + " ميجابايت من ذاكرة الصور المصغرة ✔";
                        break;
                    case "cancel_shutdown":
                        Cmd(j, "shutdown", "/a", Util.Oem, 15000);
                        j.Summary = "تم الإلغاء ✔";
                        break;
                }
                j.Status = "done";
            }
            catch (Exception ex)
            {
                Line(j, "خطأ: " + ex.Message);
                j.Summary = "حدث خطأ: " + ex.Message;
                j.Status = "failed";
            }
            j.Ended = DateTime.Now;
            Program.Log("انتهى: " + j.Title + " — " + j.Summary);
        }

        static string SfcSummary(Job j)
        {
            string o;
            lock (j.Out) o = j.Out.ToString().ToLowerInvariant();
            if (o.Contains("did not find any integrity violations")) return "لا توجد ملفات نظام تالفة ✔";
            if (o.Contains("successfully repaired")) { j.NeedsRestart = true; return "تم العثور على ملفات تالفة وإصلاحها ✔ أعد تشغيل الجهاز."; }
            if (o.Contains("unable to fix")) return "توجد ملفات تالفة لم يمكن إصلاحها — شغّل «إصلاح صورة ويندوز DISM» ثم أعد هذا الفحص.";
            if (o.Contains("could not perform")) return "تعذّر إجراء الفحص — أعد تشغيل الجهاز وحاول مجدداً.";
            return "اكتمل الفحص — راجع التفاصيل أدناه.";
        }
    }

    static class Cleaner
    {
        public static List<string> TempPaths()
        {
            var list = new List<string> { Path.GetTempPath(), Path.Combine(Util.Win, "Temp"), Path.Combine(Util.Win, "Minidump"), Path.Combine(Util.Win, @"Logs\CBS") };
            string pd = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            list.Add(Path.Combine(pd, @"Microsoft\Windows\WER\ReportArchive"));
            list.Add(Path.Combine(pd, @"Microsoft\Windows\WER\ReportQueue"));
            foreach (var u in Util.UserProfiles())
            {
                list.Add(Path.Combine(u, @"AppData\Local\Temp"));
                list.Add(Path.Combine(u, @"AppData\Local\CrashDumps"));
                list.Add(Path.Combine(u, @"AppData\Local\Microsoft\Windows\INetCache"));
            }
            return list.Select(p => p.TrimEnd('\\')).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        public static List<string> BrowserPaths()
        {
            var list = new List<string>();
            foreach (var u in Util.UserProfiles())
            {
                foreach (var root in new[] { @"AppData\Local\Google\Chrome\User Data", @"AppData\Local\Microsoft\Edge\User Data", @"AppData\Local\BraveSoftware\Brave-Browser\User Data" })
                {
                    string r = Path.Combine(u, root);
                    if (!Directory.Exists(r)) continue;
                    try
                    {
                        foreach (var prof in Directory.GetDirectories(r))
                        {
                            list.Add(Path.Combine(prof, @"Cache\Cache_Data"));
                            list.Add(Path.Combine(prof, "Code Cache"));
                            list.Add(Path.Combine(prof, "GPUCache"));
                        }
                    }
                    catch { }
                }
                string ff = Path.Combine(u, @"AppData\Local\Mozilla\Firefox\Profiles");
                if (Directory.Exists(ff))
                {
                    try { foreach (var prof in Directory.GetDirectories(ff)) list.Add(Path.Combine(prof, "cache2")); } catch { }
                }
            }
            return list.Where(Directory.Exists).ToList();
        }

        public static long CleanTemp(Action<string> log)
        {
            long total = 0;
            foreach (var p in TempPaths())
            {
                long f = Util.CleanDir(p);
                if (f > 0) log(Util.MB(f) + " MB ← " + p);
                total += f;
            }
            return total;
        }

        public static long CleanBrowsers(Action<string> log)
        {
            long total = 0;
            foreach (var p in BrowserPaths())
            {
                long f = Util.CleanDir(p);
                if (f > 0) log(Util.MB(f) + " MB ← " + p);
                total += f;
            }
            return total;
        }

        public static long CleanUpdates(Action<string> log)
        {
            string dir = Path.Combine(Util.Win, @"SoftwareDistribution\Download");
            log("إيقاف خدمة التحديث مؤقتاً…");
            Util.RunCapture("net", "stop wuauserv", Util.Oem, 60000);
            Util.RunCapture("net", "stop bits", Util.Oem, 60000);
            long f = Util.CleanDir(dir);
            Util.RunCapture("net", "start bits", Util.Oem, 60000);
            Util.RunCapture("net", "start wuauserv", Util.Oem, 60000);
            log(Util.MB(f) + " MB ← " + dir);
            return f;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct SHQUERYRBINFO { public int cbSize; public long i64Size; public long i64NumItems; }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHQueryRecycleBin(string pszRootPath, ref SHQUERYRBINFO info);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, uint flags);

        public static long RecycleBinSize()
        {
            try
            {
                var info = new SHQUERYRBINFO { cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO)) };
                return SHQueryRecycleBin(null, ref info) == 0 ? info.i64Size : 0;
            }
            catch { return 0; }
        }

        public static long EmptyRecycleBin()
        {
            long size = RecycleBinSize();
            try { SHEmptyRecycleBin(IntPtr.Zero, null, 0x1 | 0x2 | 0x4); } catch { }
            return size;
        }
    }
}

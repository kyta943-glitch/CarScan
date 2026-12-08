using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace AbadyPro
{
    /// تنظيف آمن للسجل: يحذف فقط الإدخالات المكسورة (التي تشير إلى ملفات غير موجودة)
    /// بعد أخذ نسخة احتياطية كاملة بصيغة .reg يمكن استرجاعها بنقرة مزدوجة.
    class RegIssue
    {
        public string Kind, Title, Detail, HivePath, ValueName; // ValueName = null يعني حذف المفتاح كاملاً
        public RegistryKey Root;
    }

    static class RegistryCleaner
    {
        static bool FileMissing(string cmd)
        {
            if (string.IsNullOrWhiteSpace(cmd)) return false;
            string file, args;
            Lists.ParseCommand(cmd, out file, out args);
            if (file.Length < 3 || file.IndexOf(':') < 0) return false; // أوامر نظام بدون مسار كامل (مثل rundll32)
            string lower = file.ToLowerInvariant();
            if (lower.Contains("rundll32") || lower.Contains("msiexec") || lower.EndsWith("cmd.exe") || lower.Contains("powershell")) return false;
            try { return !File.Exists(file); } catch { return false; }
        }

        public static List<RegIssue> Scan()
        {
            var list = new List<RegIssue>();
            // 1) إدخالات بدء تشغيل لبرامج محذوفة
            foreach (var loc in new[] { "HKCU", "HKLM", "HKLM32" })
            {
                try
                {
                    using (var k = Lists.Hive(loc, false))
                    {
                        if (k == null) continue;
                        foreach (var n in k.GetValueNames())
                        {
                            string v = Util.S(k.GetValue(n));
                            if (FileMissing(v))
                                list.Add(new RegIssue
                                {
                                    Kind = "startup", Title = "بدء تشغيل لبرنامج محذوف: " + n, Detail = v,
                                    Root = loc == "HKCU" ? Registry.CurrentUser : Registry.LocalMachine,
                                    HivePath = loc == "HKLM32" ? Lists.Run32Path : Lists.RunPath, ValueName = n
                                });
                        }
                    }
                }
                catch { }
            }
            // 2) بقايا برامج تم حذفها ولا تزال في قائمة البرامج
            foreach (var root in Lists.UninstallRoots())
            {
                try
                {
                    using (var k = root.Item2.OpenSubKey(root.Item3))
                    {
                        if (k == null) continue;
                        foreach (var sub in k.GetSubKeyNames())
                        {
                            try
                            {
                                using (var p = k.OpenSubKey(sub))
                                {
                                    string name = Util.S(p.GetValue("DisplayName"));
                                    string un = Util.S(p.GetValue("UninstallString"));
                                    if (name.Length == 0 || un.Length == 0) continue;
                                    if (un.IndexOf("msiexec", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                                    if (FileMissing(un))
                                        list.Add(new RegIssue
                                        {
                                            Kind = "uninstall", Title = "بقايا برنامج محذوف: " + name, Detail = un,
                                            Root = root.Item2, HivePath = root.Item3 + "\\" + sub, ValueName = null
                                        });
                                }
                            }
                            catch { }
                        }
                    }
                }
                catch { }
            }
            // 3) مسارات تطبيقات مسجلة لملفات غير موجودة (App Paths)
            try
            {
                const string ap = @"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths";
                using (var k = Registry.LocalMachine.OpenSubKey(ap))
                {
                    if (k != null)
                        foreach (var sub in k.GetSubKeyNames())
                        {
                            try
                            {
                                using (var p = k.OpenSubKey(sub))
                                {
                                    string v = Util.S(p.GetValue(""));
                                    if (v.Length > 0 && FileMissing(v.StartsWith("\"") ? v : "\"" + v.Trim('"') + "\""))
                                        list.Add(new RegIssue { Kind = "apppath", Title = "مسار تطبيق غير موجود: " + sub, Detail = v, Root = Registry.LocalMachine, HivePath = ap + "\\" + sub });
                                }
                            }
                            catch { }
                        }
                }
            }
            catch { }
            return list;
        }

        static string HiveName(RegistryKey r) { return r == Registry.CurrentUser ? "HKCU" : "HKLM"; }

        /// يأخذ نسخة احتياطية ثم يحذف. يعيد مسار مجلد النسخة الاحتياطية.
        public static string Fix(List<RegIssue> issues, Action<string> log)
        {
            string dir = Path.Combine(Program.DataDir, "RegistryBackup", DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
            if (issues.Count == 0) return dir;
            Directory.CreateDirectory(dir);
            int n = 0;
            var exported = new HashSet<string>();
            foreach (var i in issues)
            {
                string full = HiveName(i.Root) + "\\" + i.HivePath;
                if (exported.Add(full))
                {
                    string file = Path.Combine(dir, (++n).ToString("D3") + "_" + i.Kind + ".reg");
                    Util.RunCapture("reg", "export \"" + full + "\" \"" + file + "\" /y", Util.Oem, 30000);
                }
                try
                {
                    if (i.ValueName != null)
                    {
                        using (var k = i.Root.OpenSubKey(i.HivePath, true)) k?.DeleteValue(i.ValueName, false);
                    }
                    else
                    {
                        i.Root.DeleteSubKeyTree(i.HivePath, false);
                    }
                    log("✔ " + i.Title);
                }
                catch (Exception ex) { log("✖ " + i.Title + " — " + ex.Message); }
            }
            return dir;
        }
    }
}

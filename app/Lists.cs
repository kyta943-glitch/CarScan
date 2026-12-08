using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace AbadyPro
{
    class ThreatItem { public string Name, Severity, Resource; public bool Active, Executed; public long Level; }
    class StartupItem { public string Id, Name, Command, Location; public bool Enabled, AllUsers; }
    class ProgramItem { public string Id, Name, Publisher, Version, InstallDate; public long SizeMB; }
    class ProcItem { public int Pid; public string Name, Title; public long MemMB; public bool Protected; }

    static class Lists
    {
        // ======================= التهديدات =======================
        public static List<ThreatItem> Threats()
        {
            var list = new List<ThreatItem>();
            foreach (var t in Util.Wmi(@"root\Microsoft\Windows\Defender", "SELECT ThreatName,SeverityID,IsActive,Resources,DidThreatExecute FROM MSFT_MpThreat"))
            {
                var res = Util.V(t, "Resources") as string[];
                long sev = Util.L(Util.V(t, "SeverityID"));
                list.Add(new ThreatItem
                {
                    Name = Util.S(Util.V(t, "ThreatName")),
                    Level = sev,
                    Severity = sev >= 5 ? "شديد" : sev >= 4 ? "عالٍ" : sev >= 2 ? "متوسط" : "منخفض",
                    Active = Util.B(Util.V(t, "IsActive")),
                    Executed = Util.B(Util.V(t, "DidThreatExecute")),
                    Resource = res != null && res.Length > 0 ? res[0] : ""
                });
            }
            return list;
        }

        // ======================= بدء التشغيل =======================
        public const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string Run32Path = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";
        const string DisabledRoot = @"SOFTWARE\ABADYPRO\DisabledStartup";

        public static RegistryKey Hive(string loc, bool write)
        {
            switch (loc)
            {
                case "HKCU": return Registry.CurrentUser.OpenSubKey(RunPath, write);
                case "HKLM": return Registry.LocalMachine.OpenSubKey(RunPath, write);
                case "HKLM32": return Registry.LocalMachine.OpenSubKey(Run32Path, write);
            }
            return null;
        }

        static string StartupFolder(string loc)
        {
            return loc == "SF_ALL" ? Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup) : Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        }

        static string DisabledFolder(string loc)
        {
            string d = Path.Combine(Program.DataDir, "DisabledStartup", loc);
            Directory.CreateDirectory(d);
            return d;
        }

        public static List<StartupItem> Startup()
        {
            var list = new List<StartupItem>();
            foreach (var loc in new[] { "HKCU", "HKLM", "HKLM32" })
            {
                try
                {
                    using (var k = Hive(loc, false))
                        if (k != null)
                            foreach (var n in k.GetValueNames())
                                if (n.Length > 0) list.Add(Item(loc, n, Util.S(k.GetValue(n)), true));
                    using (var k = Registry.LocalMachine.OpenSubKey(DisabledRoot + "\\" + loc))
                        if (k != null)
                            foreach (var n in k.GetValueNames())
                                if (n.Length > 0) list.Add(Item(loc, n, Util.S(k.GetValue(n)), false));
                }
                catch { }
            }
            foreach (var loc in new[] { "SF_USER", "SF_ALL" })
            {
                try
                {
                    foreach (var f in Directory.GetFiles(StartupFolder(loc)))
                        if (!f.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)) list.Add(Item(loc, Path.GetFileName(f), f, true));
                    foreach (var f in Directory.GetFiles(DisabledFolder(loc)))
                        list.Add(Item(loc, Path.GetFileName(f), f, false));
                }
                catch { }
            }
            return list.OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        static StartupItem Item(string loc, string name, string cmd, bool enabled)
        {
            return new StartupItem
            {
                Id = loc + "|" + name,
                Name = loc.StartsWith("SF_") ? Path.GetFileNameWithoutExtension(name) : name,
                Command = cmd,
                Location = loc,
                Enabled = enabled,
                AllUsers = loc != "HKCU" && loc != "SF_USER"
            };
        }

        public static void ToggleStartup(string id, bool enable)
        {
            int bar = id.IndexOf('|');
            string loc = id.Substring(0, bar), name = id.Substring(bar + 1);
            if (loc.StartsWith("SF_"))
            {
                string from = Path.Combine(enable ? DisabledFolder(loc) : StartupFolder(loc), name);
                string to = Path.Combine(enable ? StartupFolder(loc) : DisabledFolder(loc), name);
                if (!File.Exists(from)) throw new Exception("العنصر غير موجود");
                if (File.Exists(to)) File.Delete(to);
                File.Move(from, to);
                return;
            }
            using (var run = Hive(loc, true))
            using (var dis = Registry.LocalMachine.CreateSubKey(DisabledRoot + "\\" + loc))
            {
                if (run == null) throw new Exception("تعذّر فتح السجل");
                var src = enable ? dis : run;
                var dst = enable ? run : dis;
                object val = src.GetValue(name);
                if (val == null) throw new Exception("العنصر غير موجود");
                dst.SetValue(name, val, src.GetValueKind(name));
                src.DeleteValue(name, false);
            }
        }

        // ======================= البرامج =======================
        public static IEnumerable<Tuple<string, RegistryKey, string>> UninstallRoots()
        {
            yield return Tuple.Create("LM", Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
            yield return Tuple.Create("LM32", Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall");
            yield return Tuple.Create("CU", Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
        }

        public static List<ProgramItem> Programs()
        {
            var list = new List<ProgramItem>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var root in UninstallRoots())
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
                                    if (name.Length == 0 || Util.L(p.GetValue("SystemComponent")) == 1 || p.GetValue("ParentKeyName") != null) continue;
                                    string rt = Util.S(p.GetValue("ReleaseType"));
                                    if (rt == "Update" || rt == "Hotfix" || rt == "Security Update") continue;
                                    if (Util.S(p.GetValue("UninstallString")).Length == 0) continue;
                                    if (!seen.Add(name + "|" + Util.S(p.GetValue("DisplayVersion")))) continue;
                                    string date = Util.S(p.GetValue("InstallDate"));
                                    if (date.Length == 8) date = date.Substring(0, 4) + "/" + date.Substring(4, 2) + "/" + date.Substring(6, 2);
                                    list.Add(new ProgramItem
                                    {
                                        Id = root.Item1 + "|" + sub,
                                        Name = name,
                                        Publisher = Util.S(p.GetValue("Publisher")),
                                        Version = Util.S(p.GetValue("DisplayVersion")),
                                        SizeMB = Util.L(p.GetValue("EstimatedSize")) / 1024,
                                        InstallDate = date
                                    });
                                }
                            }
                            catch { }
                        }
                    }
                }
                catch { }
            }
            return list.OrderBy(o => o.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        public static void ParseCommand(string cmd, out string file, out string args)
        {
            cmd = Environment.ExpandEnvironmentVariables(cmd.Trim());
            if (cmd.StartsWith("\""))
            {
                int end = cmd.IndexOf('"', 1);
                if (end < 0) end = cmd.Length;
                file = cmd.Substring(1, end - 1);
                args = end + 1 < cmd.Length ? cmd.Substring(end + 1).Trim() : "";
                return;
            }
            int exe = cmd.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exe > 0) { file = cmd.Substring(0, exe + 4); args = cmd.Substring(exe + 4).Trim(); return; }
            int sp = cmd.IndexOf(' ');
            if (sp > 0) { file = cmd.Substring(0, sp); args = cmd.Substring(sp + 1); return; }
            file = cmd;
            args = "";
        }

        public static string Uninstall(string id)
        {
            int bar = id.IndexOf('|');
            string hive = id.Substring(0, bar), sub = id.Substring(bar + 1);
            var root = UninstallRoots().First(r => r.Item1 == hive);
            string name, cmd;
            using (var p = root.Item2.OpenSubKey(root.Item3 + "\\" + sub))
            {
                if (p == null) throw new Exception("البرنامج غير موجود");
                name = Util.S(p.GetValue("DisplayName"));
                cmd = Util.S(p.GetValue("UninstallString"));
            }
            string file, args;
            if (cmd.IndexOf("msiexec", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                int sp = cmd.IndexOf(' ');
                file = "msiexec.exe";
                args = sp > 0 ? cmd.Substring(sp + 1).Replace("/I{", "/X{").Replace("/i{", "/X{") : "";
            }
            else ParseCommand(cmd, out file, out args);
            Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true });
            return name;
        }

        // ======================= العمليات =======================
        static readonly HashSet<string> Protected = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "system", "idle", "csrss", "wininit", "winlogon", "lsass", "smss", "services", "svchost", "dwm", "explorer",
            "fontdrvhost", "registry", "memory compression", "msmpeng", "securityhealthservice", "abadypro", "sihost", "ctfmon",
            "audiodg", "spoolsv", "searchindexer", "runtimebroker", "taskhostw", "lsaiso", "wudfhost"
        };

        public static List<ProcItem> Processes()
        {
            var list = new List<ProcItem>();
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    long mem = 0;
                    try { mem = p.WorkingSet64; } catch { }
                    string title = "";
                    try { title = p.MainWindowTitle ?? ""; } catch { }
                    list.Add(new ProcItem { Pid = p.Id, Name = p.ProcessName, MemMB = mem / 1048576, Title = title, Protected = Protected.Contains(p.ProcessName) || p.Id <= 4 });
                }
                catch { }
                finally { p.Dispose(); }
            }
            return list.OrderByDescending(o => o.MemMB).ToList();
        }

        public static string Kill(int pid)
        {
            using (var p = Process.GetProcessById(pid))
            {
                if (Protected.Contains(p.ProcessName)) throw new Exception("هذه عملية أساسية للنظام ولا يجوز إيقافها");
                string n = p.ProcessName;
                p.Kill();
                return n;
            }
        }
    }
}

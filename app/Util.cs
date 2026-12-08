using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Management;
using System.Text;

namespace AbadyPro
{
    static class Util
    {
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        static extern int GetOEMCP();

        public static Encoding Oem
        {
            get
            {
                try { return Encoding.GetEncoding(GetOEMCP()); }
                catch { return Encoding.Default; }
            }
        }

        public static int Run(string file, string args, Action<string> onLine, Encoding enc, int timeoutMs)
        {
            var psi = new ProcessStartInfo(file, args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            if (enc != null) { psi.StandardOutputEncoding = enc; psi.StandardErrorEncoding = enc; }
            using (var p = new Process { StartInfo = psi })
            {
                p.OutputDataReceived += (s, e) => { if (e.Data != null && onLine != null) onLine(e.Data); };
                p.ErrorDataReceived += (s, e) => { if (e.Data != null && onLine != null) onLine(e.Data); };
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                if (timeoutMs > 0)
                {
                    if (!p.WaitForExit(timeoutMs))
                    {
                        try { p.Kill(); } catch { }
                        return -1;
                    }
                }
                p.WaitForExit();
                return p.ExitCode;
            }
        }

        public static string RunCapture(string file, string args, Encoding enc, int timeoutMs)
        {
            var sb = new StringBuilder();
            Run(file, args, l => { lock (sb) sb.AppendLine(l); }, enc, timeoutMs);
            return sb.ToString();
        }

        public static long DirSize(string path)
        {
            long total = 0;
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return 0;
            var stack = new Stack<string>();
            stack.Push(path);
            while (stack.Count > 0)
            {
                string d = stack.Pop();
                try
                {
                    foreach (var f in Directory.GetFiles(d))
                    {
                        try { total += new FileInfo(f).Length; } catch { }
                    }
                    foreach (var sd in Directory.GetDirectories(d))
                    {
                        try { if ((File.GetAttributes(sd) & FileAttributes.ReparsePoint) == 0) stack.Push(sd); } catch { }
                    }
                }
                catch { }
            }
            return total;
        }

        /// يحذف محتويات المجلد (وليس المجلد نفسه) ويعيد عدد البايتات المحررة. الملفات المستخدمة تُترك.
        public static long CleanDir(string path)
        {
            long freed = 0;
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path)) return 0;
            try
            {
                foreach (var f in Directory.GetFiles(path))
                {
                    try
                    {
                        var fi = new FileInfo(f);
                        long len = fi.Length;
                        if ((fi.Attributes & FileAttributes.ReadOnly) != 0) fi.Attributes = FileAttributes.Normal;
                        fi.Delete();
                        freed += len;
                    }
                    catch { }
                }
                foreach (var d in Directory.GetDirectories(path))
                {
                    try
                    {
                        if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0) continue;
                        freed += CleanDir(d);
                        try { Directory.Delete(d, false); } catch { }
                    }
                    catch { }
                }
            }
            catch { }
            return freed;
        }

        public static List<Dictionary<string, object>> Wmi(string ns, string query)
        {
            var list = new List<Dictionary<string, object>>();
            try
            {
                using (var s = new ManagementObjectSearcher(ns, query))
                {
                    foreach (ManagementBaseObject o in s.Get())
                    {
                        var d = new Dictionary<string, object>();
                        foreach (var p in o.Properties)
                        {
                            object v = p.Value;
                            if (v is ManagementBaseObject) continue;
                            d[p.Name] = v;
                        }
                        list.Add(d);
                    }
                }
            }
            catch { }
            return list;
        }

        public static object V(Dictionary<string, object> d, string k)
        {
            object v;
            return d != null && d.TryGetValue(k, out v) ? v : null;
        }

        public static long L(object o)
        {
            try { return o == null ? 0 : Convert.ToInt64(o, CultureInfo.InvariantCulture); } catch { return 0; }
        }

        public static string S(object o) { return o == null ? "" : o.ToString().Trim(); }

        public static bool B(object o)
        {
            try { return o != null && Convert.ToBoolean(o, CultureInfo.InvariantCulture); } catch { return false; }
        }

        public static double MB(long bytes) { return Math.Round(bytes / 1048576.0, 1); }

        public static List<string> UserProfiles()
        {
            var list = new List<string>();
            try
            {
                string users = Path.Combine(Path.GetPathRoot(Environment.SystemDirectory), "Users");
                foreach (var d in Directory.GetDirectories(users))
                {
                    string n = Path.GetFileName(d).ToLowerInvariant();
                    if (n == "public" || n == "default" || n == "default user" || n == "all users") continue;
                    if (Directory.Exists(Path.Combine(d, "AppData"))) list.Add(d);
                }
            }
            catch { }
            return list;
        }

        public static string Win { get { return Environment.GetFolderPath(Environment.SpecialFolder.Windows); } }
    }
}

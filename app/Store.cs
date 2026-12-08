using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;

namespace AbadyPro
{
    class HistoryEntry { public DateTime Time; public int Score, Issues; public double JunkMB; }

    static class Store
    {
        static string SettingsFile { get { return Path.Combine(Program.DataDir, "settings.txt"); } }
        static string HistoryFile { get { return Path.Combine(Program.DataDir, "history.txt"); } }

        public static bool AutoScan = true;
        public static bool ConfirmActions = true;

        public static void Load()
        {
            try
            {
                if (!File.Exists(SettingsFile)) return;
                foreach (var line in File.ReadAllLines(SettingsFile))
                {
                    var kv = line.Split('=');
                    if (kv.Length != 2) continue;
                    if (kv[0] == "autoScan") AutoScan = kv[1] == "1";
                    if (kv[0] == "confirm") ConfirmActions = kv[1] == "1";
                }
            }
            catch { }
        }

        public static void Save()
        {
            try { File.WriteAllLines(SettingsFile, new[] { "autoScan=" + (AutoScan ? "1" : "0"), "confirm=" + (ConfirmActions ? "1" : "0") }); } catch { }
        }

        public static void AddHistory(Report r, PcInfo i)
        {
            try { File.AppendAllText(HistoryFile, i.ScanTime.ToString("yyyy-MM-dd HH:mm") + "|" + r.Score + "|" + r.Findings.Count + "|" + Math.Round(i.JunkMB) + Environment.NewLine); } catch { }
        }

        public static List<HistoryEntry> History()
        {
            var list = new List<HistoryEntry>();
            try
            {
                if (!File.Exists(HistoryFile)) return list;
                foreach (var line in File.ReadAllLines(HistoryFile))
                {
                    var p = line.Split('|');
                    if (p.Length < 4) continue;
                    DateTime t;
                    if (!DateTime.TryParse(p[0], out t)) continue;
                    list.Add(new HistoryEntry { Time = t, Score = int.Parse(p[1]), Issues = int.Parse(p[2]), JunkMB = double.Parse(p[3]) });
                }
            }
            catch { }
            return list.OrderByDescending(h => h.Time).Take(50).ToList();
        }

        public static void ClearHistory() { try { File.Delete(HistoryFile); } catch { } }

        /// تصدير تقرير HTML كامل إلى سطح المكتب وفتحه.
        public static string ExportReport(PcInfo i, Report r)
        {
            string E(string s) { return WebUtility.HtmlEncode(s ?? ""); }
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE html><html dir='rtl' lang='ar'><head><meta charset='utf-8'><title>تقرير ABADYPRO</title><style>")
              .Append("body{font-family:'Segoe UI',Tahoma,sans-serif;background:#07142c;color:#e8f0fa;margin:0;padding:30px}")
              .Append(".wrap{max-width:900px;margin:auto}.card{background:#0e2244;border:1px solid #1e4a86;border-radius:14px;padding:18px 22px;margin:14px 0}")
              .Append("h1{color:#2ea8ff;margin:0}h2{margin:0 0 10px;font-size:20px}.score{font-size:64px;font-weight:bold}")
              .Append("table{width:100%;border-collapse:collapse}td{padding:7px;border-bottom:1px solid #1c3a66}td:first-child{color:#9fb6d3;width:40%}")
              .Append(".f{border-right:5px solid;padding:10px 14px;margin:10px 0;background:#0b1c38;border-radius:8px}.c3{border-color:#ff4d5e}.c2{border-color:#ffb020}.c1{border-color:#2ea8ff}")
              .Append(".f b{display:block;margin-bottom:4px}small{color:#8aa3c2}</style></head><body><div class='wrap'>");
            string col = r.Score >= 90 ? "#2bd15a" : r.Score >= 75 ? "#8bd62e" : r.Score >= 55 ? "#ffb020" : "#ff4d5e";
            sb.Append("<h1>ABADYPRO — تقرير فحص الكمبيوتر</h1><small>").Append(E(i.Name)).Append(" • ").Append(i.ScanTime.ToString("yyyy/MM/dd HH:mm")).Append("</small>");
            sb.Append("<div class='card' style='text-align:center'><div class='score' style='color:").Append(col).Append("'>").Append(r.Score).Append("/100</div><h2>").Append(E(r.Verdict)).Append("</h2></div>");
            sb.Append("<div class='card'><h2>مواصفات الجهاز</h2><table>");
            void Row(string k, string v) { sb.Append("<tr><td>").Append(E(k)).Append("</td><td>").Append(E(v)).Append("</td></tr>"); }
            Row("الشركة / الموديل", i.Manufacturer + " " + i.Model);
            Row("نظام التشغيل", i.Os + " (" + i.Build + ") " + i.Arch);
            Row("المعالج", i.CpuName + " — " + i.Cores + " أنوية / " + i.Threads + " مسار");
            Row("الذاكرة", Math.Round(i.RamTotalMB / 1024.0, 1) + " جيجا (مستخدم " + i.RamUsedPct + "%)");
            Row("كرت الشاشة", string.Join("، ", i.Gpus));
            foreach (var d in i.Disks) Row("القرص " + d.Name, d.FreeGB + " جيجا فارغة من " + d.TotalGB + " (" + d.Format + ")");
            foreach (var p in i.Phys) Row("قرص فعلي", p.Model + " • " + p.Type + " • " + p.SizeGB + " جيجا • الصحة: " + (p.Health == "healthy" ? "سليم" : p.Health == "warning" ? "تحذير" : p.Health == "unhealthy" ? "تالف" : "غير معروف"));
            if (i.BatteryPresent) Row("البطارية", i.BatteryPct + "%" + (i.BatteryWear >= 0 ? " • التآكل " + i.BatteryWear + "%" : ""));
            if (i.TempC > 0) Row("الحرارة", i.TempC + "°م");
            Row("الحماية", i.DefAvailable ? (i.DefRealtime ? "Windows Defender مفعّل" : "الحماية الفورية متوقفة") + " • التهديدات: " + i.Threats : string.Join("، ", i.AvProducts));
            Row("جدار الحماية", i.FirewallOn ? "مفعّل" : "متوقف");
            Row("ملفات غير ضرورية", Engineer.Size(i.JunkMB));
            Row("برامج بدء التشغيل", i.StartupCount.ToString());
            Row("مدة التشغيل", Engineer.Uptime(i.UptimeSec));
            Row("وضع الطاقة", i.PowerPlan);
            sb.Append("</table></div><div class='card'><h2>تشخيص المهندس (").Append(r.Findings.Count).Append(" ملاحظة)</h2>");
            if (r.Findings.Count == 0) sb.Append("<p>✔ لا توجد مشاكل.</p>");
            foreach (var f in r.Findings)
                sb.Append("<div class='f c").Append(f.Sev).Append("'><b>").Append(E(f.Title)).Append("</b>").Append(E(f.Body)).Append("</div>");
            sb.Append("</div><small>تم إنشاء التقرير بواسطة ABADYPRO 1.0</small></div></body></html>");
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "ABADYPRO-تقرير-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".html");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
            Process.Start(path);
            return path;
        }
    }
}

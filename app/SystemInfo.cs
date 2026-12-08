using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using Microsoft.Win32;

namespace AbadyPro
{
    class DiskInfo
    {
        public string Name, Label, Format;
        public double TotalGB, FreeGB;
        public bool System;
        public double FreePct { get { return TotalGB > 0 ? 100 * FreeGB / TotalGB : 0; } }
        public int UsedPct { get { return TotalGB > 0 ? (int)Math.Round(100 - FreePct) : 0; } }
    }

    class PhysDisk
    {
        public string Model, Type, Health;
        public double SizeGB;
    }

    class PcInfo
    {
        public DateTime ScanTime = DateTime.Now;
        public string Name, User, Os, OsVersion, Build, Arch, Manufacturer, Model, PowerPlan = "";
        public long UptimeSec;
        public long RamTotalMB, RamFreeMB;
        public int RamUsedPct;
        public string CpuName = "";
        public int Cores, Threads, CpuMhz, CpuUsage;
        public List<string> Gpus = new List<string>();
        public List<DiskInfo> Disks = new List<DiskInfo>();
        public List<PhysDisk> Phys = new List<PhysDisk>();
        public bool BatteryPresent, Charging;
        public int BatteryPct, BatteryWear = -1;
        public double TempC = -1;
        public bool DefAvailable, DefEnabled, DefRealtime;
        public long SigAge, QuickAge, FullAge, Threats;
        public List<string> AvProducts = new List<string>();
        public bool FirewallOn = true;
        public double TempMB, BrowserMB, UpdateMB, RecycleMB;
        public int StartupCount, ProcessCount;
        public List<ProcItem> TopProcs = new List<ProcItem>();
        public bool PendingReboot;
        public double JunkMB { get { return TempMB + BrowserMB + UpdateMB + RecycleMB; } }

        public DiskInfo SystemDisk
        {
            get { return Disks.FirstOrDefault(d => d.System) ?? Disks.FirstOrDefault(); }
        }

        public double TotalStorageGB { get { return Disks.Sum(d => d.TotalGB); } }
    }

    static class SystemInfo
    {
        public static int[] Live()
        {
            int cpu = 0, ram = 0, disk = 0;
            var c = Util.Wmi(@"root\cimv2", "SELECT LoadPercentage FROM Win32_Processor");
            if (c.Count > 0) cpu = (int)c.Average(x => Util.L(Util.V(x, "LoadPercentage")));
            var os = Util.Wmi(@"root\cimv2", "SELECT TotalVisibleMemorySize,FreePhysicalMemory FROM Win32_OperatingSystem").FirstOrDefault();
            long total = Util.L(Util.V(os, "TotalVisibleMemorySize")), free = Util.L(Util.V(os, "FreePhysicalMemory"));
            if (total > 0) ram = (int)Math.Round(100.0 * (total - free) / total);
            try
            {
                var sys = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
                disk = (int)Math.Round(100.0 * (sys.TotalSize - sys.TotalFreeSpace) / sys.TotalSize);
            }
            catch { }
            return new[] { cpu, ram, disk };
        }

        public static PcInfo Collect(Action<string> progress)
        {
            if (progress == null) progress = s => { };
            var i = new PcInfo { Name = Environment.MachineName, User = Environment.UserName };

            progress("قراءة معلومات النظام…");
            var os = Util.Wmi(@"root\cimv2", "SELECT Caption,Version,BuildNumber,OSArchitecture,LastBootUpTime,TotalVisibleMemorySize,FreePhysicalMemory FROM Win32_OperatingSystem").FirstOrDefault();
            i.Os = Util.S(Util.V(os, "Caption")).Replace("Microsoft ", "");
            i.OsVersion = Util.S(Util.V(os, "Version"));
            i.Build = Util.S(Util.V(os, "BuildNumber"));
            i.Arch = Util.S(Util.V(os, "OSArchitecture"));
            try { i.UptimeSec = (long)(DateTime.Now - ManagementDateTimeConverter.ToDateTime(Util.S(Util.V(os, "LastBootUpTime")))).TotalSeconds; } catch { }
            long totalKb = Util.L(Util.V(os, "TotalVisibleMemorySize")), freeKb = Util.L(Util.V(os, "FreePhysicalMemory"));
            i.RamTotalMB = totalKb / 1024;
            i.RamFreeMB = freeKb / 1024;
            i.RamUsedPct = totalKb > 0 ? (int)Math.Round(100.0 * (totalKb - freeKb) / totalKb) : 0;

            progress("فحص المعالج وكرت الشاشة…");
            var cpus = Util.Wmi(@"root\cimv2", "SELECT Name,NumberOfCores,NumberOfLogicalProcessors,MaxClockSpeed,LoadPercentage FROM Win32_Processor");
            var c0 = cpus.FirstOrDefault();
            i.CpuName = Util.S(Util.V(c0, "Name"));
            i.Cores = (int)cpus.Sum(c => Util.L(Util.V(c, "NumberOfCores")));
            i.Threads = (int)cpus.Sum(c => Util.L(Util.V(c, "NumberOfLogicalProcessors")));
            i.CpuMhz = (int)Util.L(Util.V(c0, "MaxClockSpeed"));
            i.CpuUsage = cpus.Count == 0 ? 0 : (int)cpus.Average(c => Util.L(Util.V(c, "LoadPercentage")));
            var cs = Util.Wmi(@"root\cimv2", "SELECT Manufacturer,Model FROM Win32_ComputerSystem").FirstOrDefault();
            i.Manufacturer = Util.S(Util.V(cs, "Manufacturer"));
            i.Model = Util.S(Util.V(cs, "Model"));
            foreach (var g in Util.Wmi(@"root\cimv2", "SELECT Name FROM Win32_VideoController"))
            {
                string n = Util.S(Util.V(g, "Name"));
                if (n.Length > 0) i.Gpus.Add(n);
            }

            progress("فحص الأقراص وصحتها…");
            string sysRoot = Path.GetPathRoot(Environment.SystemDirectory);
            foreach (var dr in DriveInfo.GetDrives())
            {
                try
                {
                    if (!dr.IsReady || dr.DriveType != DriveType.Fixed) continue;
                    i.Disks.Add(new DiskInfo
                    {
                        Name = dr.Name.TrimEnd('\\'),
                        Label = dr.VolumeLabel,
                        Format = dr.DriveFormat,
                        TotalGB = Math.Round(dr.TotalSize / 1073741824.0, 1),
                        FreeGB = Math.Round(dr.TotalFreeSpace / 1073741824.0, 1),
                        System = string.Equals(dr.Name, sysRoot, StringComparison.OrdinalIgnoreCase)
                    });
                }
                catch { }
            }
            foreach (var p in Util.Wmi(@"root\Microsoft\Windows\Storage", "SELECT FriendlyName,MediaType,HealthStatus,Size FROM MSFT_PhysicalDisk"))
            {
                long mt = Util.L(Util.V(p, "MediaType")), hs = Util.L(Util.V(p, "HealthStatus"));
                i.Phys.Add(new PhysDisk
                {
                    Model = Util.S(Util.V(p, "FriendlyName")),
                    Type = mt == 3 ? "HDD" : mt == 4 ? "SSD" : mt == 5 ? "SCM" : "",
                    Health = hs == 0 ? "healthy" : hs == 1 ? "warning" : hs == 2 ? "unhealthy" : "unknown",
                    SizeGB = Math.Round(Util.L(Util.V(p, "Size")) / 1073741824.0)
                });
            }

            progress("فحص البطارية والحرارة…");
            var bat = Util.Wmi(@"root\cimv2", "SELECT EstimatedChargeRemaining,BatteryStatus FROM Win32_Battery").FirstOrDefault();
            if (bat != null)
            {
                i.BatteryPresent = true;
                i.BatteryPct = (int)Util.L(Util.V(bat, "EstimatedChargeRemaining"));
                long st = Util.L(Util.V(bat, "BatteryStatus"));
                i.Charging = st == 2 || st >= 6 && st <= 9;
                long design = Util.L(Util.V(Util.Wmi(@"root\wmi", "SELECT DesignedCapacity FROM BatteryStaticData").FirstOrDefault(), "DesignedCapacity"));
                long full = Util.L(Util.V(Util.Wmi(@"root\wmi", "SELECT FullChargedCapacity FROM BatteryFullChargedCapacity").FirstOrDefault(), "FullChargedCapacity"));
                if (design > 0 && full > 0) i.BatteryWear = (int)Math.Max(0, Math.Round(100 - 100.0 * full / design));
            }
            var temps = Util.Wmi(@"root\wmi", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature")
                .Select(t => Util.L(Util.V(t, "CurrentTemperature")) / 10.0 - 273.15).Where(t => t > 1 && t < 120).ToList();
            if (temps.Count > 0) i.TempC = Math.Round(temps.Max());

            progress("فحص الحماية من الفيروسات وجدار الحماية…");
            var mp = Util.Wmi(@"root\Microsoft\Windows\Defender", "SELECT AntivirusEnabled,RealTimeProtectionEnabled,AntivirusSignatureAge,QuickScanAge,FullScanAge FROM MSFT_MpComputerStatus").FirstOrDefault();
            if (mp != null)
            {
                i.DefAvailable = true;
                i.DefEnabled = Util.B(Util.V(mp, "AntivirusEnabled"));
                i.DefRealtime = Util.B(Util.V(mp, "RealTimeProtectionEnabled"));
                i.SigAge = Util.L(Util.V(mp, "AntivirusSignatureAge"));
                i.QuickAge = Util.L(Util.V(mp, "QuickScanAge"));
                i.FullAge = Util.L(Util.V(mp, "FullScanAge"));
                i.Threats = Util.Wmi(@"root\Microsoft\Windows\Defender", "SELECT ThreatID FROM MSFT_MpThreat").Count;
            }
            foreach (var a in Util.Wmi(@"root\SecurityCenter2", "SELECT displayName FROM AntiVirusProduct"))
            {
                string n = Util.S(Util.V(a, "displayName"));
                if (n.Length > 0) i.AvProducts.Add(n);
            }
            i.FirewallOn = FirewallEnabled();

            progress("حساب الملفات غير الضرورية…");
            i.TempMB = Util.MB(Cleaner.TempPaths().Sum(p => Util.DirSize(p)));
            i.BrowserMB = Util.MB(Cleaner.BrowserPaths().Sum(p => Util.DirSize(p)));
            i.UpdateMB = Util.MB(Util.DirSize(Path.Combine(Util.Win, @"SoftwareDistribution\Download")));
            i.RecycleMB = Util.MB(Cleaner.RecycleBinSize());

            progress("فحص البرامج والعمليات…");
            i.StartupCount = Lists.Startup().Count(s => s.Enabled);
            var procs = Lists.Processes();
            i.ProcessCount = Process.GetProcesses().Length;
            i.TopProcs = procs.Take(6).ToList();

            i.PendingReboot = KeyExists(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending")
                || KeyExists(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired");
            i.PowerPlan = PowerPlanName();
            i.ScanTime = DateTime.Now;
            progress("اكتمل الفحص");
            return i;
        }

        public static bool FirewallEnabled()
        {
            try
            {
                foreach (var prof in new[] { "StandardProfile", "PublicProfile" })
                {
                    using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\" + prof))
                    {
                        if (k != null && Util.L(k.GetValue("EnableFirewall", 1)) == 0) return false;
                    }
                }
            }
            catch { }
            return true;
        }

        public static string PowerPlanName()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes"))
                {
                    string g = Util.S(k?.GetValue("ActivePowerScheme")).ToLowerInvariant();
                    if (g.StartsWith("8c5e7fda")) return "الأداء العالي";
                    if (g.StartsWith("381b4222")) return "متوازن";
                    if (g.StartsWith("a1841308")) return "توفير الطاقة";
                    if (g.StartsWith("e9a42b02")) return "الأداء الفائق";
                    return "مخصص";
                }
            }
            catch { return ""; }
        }

        static bool KeyExists(string path)
        {
            try { using (var k = Registry.LocalMachine.OpenSubKey(path)) return k != null; }
            catch { return false; }
        }
    }
}

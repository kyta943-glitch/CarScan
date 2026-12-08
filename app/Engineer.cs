using System;
using System.Collections.Generic;
using System.Linq;

namespace AbadyPro
{
    /// "المهندس": يحلل بيانات الكمبيوتر ويعطي درجة صحة وتشخيصاً وتوصيات بالعربية.
    class Finding
    {
        public int Sev; // 1 معلومة، 2 تحذير، 3 خطير
        public string Title, Body, Action, ActionLabel;
        public Finding(int sev, string title, string body, string action = null, string label = null)
        { Sev = sev; Title = title; Body = body; Action = action; ActionLabel = label; }
    }

    class Report
    {
        public int Score;
        public string Verdict, Tip;
        public List<Finding> Findings = new List<Finding>();
        public int Count(int sev) { return Findings.Count(f => f.Sev == sev); }
    }

    static class Engineer
    {
        public const int INFO = 1, WARN = 2, CRIT = 3;

        public static string Size(double mb)
        {
            if (mb >= 1024) return (mb / 1024).ToString("0.0") + " جيجابايت";
            return Math.Round(mb) + " ميجابايت";
        }

        public static string Uptime(long sec)
        {
            long d = sec / 86400, h = sec % 86400 / 3600, m = sec % 3600 / 60;
            if (d > 0) return d + " يوم و " + h + " ساعة";
            if (h > 0) return h + " ساعة و " + m + " دقيقة";
            return m + " دقيقة";
        }

        public static Report Analyze(PcInfo i)
        {
            var r = new Report();
            var f = r.Findings;
            int score = 100;

            // القرص
            foreach (var d in i.Disks)
            {
                if (d.TotalGB <= 0) continue;
                if (d.FreePct < 10)
                {
                    score -= d.System ? 20 : 8;
                    f.Add(new Finding(d.System ? CRIT : WARN, "القرص " + d.Name + " ممتلئ تقريباً (المتبقي " + d.FreeGB.ToString("0.0") + " جيجا)",
                        "امتلاء قرص النظام يسبب بطئاً شديداً وفشل التحديثات. ويندوز يحتاج 15% على الأقل مساحة فارغة. ابدأ بالتنظيف الذكي، ثم احذف الملفات الكبيرة من «إدارة الملفات» والبرامج غير المستخدمة.",
                        "clean_all", "تنظيف ذكي"));
                }
                else if (d.FreePct < 20)
                {
                    score -= d.System ? 10 : 4;
                    f.Add(new Finding(WARN, "المساحة الفارغة في " + d.Name + " قليلة (" + Math.Round(d.FreePct) + "%)",
                        "يُفضّل أن تبقى المساحة الفارغة فوق 20% للحفاظ على السرعة.", "page_files", "الملفات الكبيرة"));
                }
            }

            // صحة الأقراص
            foreach (var p in i.Phys)
            {
                if (p.Health == "unhealthy")
                {
                    score -= 30;
                    f.Add(new Finding(CRIT, "القرص «" + p.Model + "» يُظهر علامات تلف!",
                        "ويندوز يبلّغ أن هذا القرص غير سليم. انسخ ملفاتك المهمة احتياطياً فوراً واستبدل القرص في أقرب وقت. فحص CHKDSK قد يصلح أخطاء نظام الملفات لكنه لا يصلح قرصاً يتلف فعلياً.",
                        "repair_chkdsk", "فحص القرص"));
                }
                else if (p.Health == "warning")
                {
                    score -= 15;
                    f.Add(new Finding(WARN, "تحذير في صحة القرص «" + p.Model + "»", "مؤشرات مبكرة على مشكلة. انسخ ملفاتك احتياطياً وافحص القرص.", "repair_chkdsk", "فحص القرص"));
                }
            }

            // الذاكرة
            if (i.RamUsedPct >= 90)
            {
                score -= 15;
                f.Add(new Finding(CRIT, "الذاكرة العشوائية شبه ممتلئة (" + i.RamUsedPct + "%)",
                    "عند امتلاء الذاكرة يستخدم ويندوز القرص بدلاً منها فيصبح الجهاز بطيئاً جداً. أغلق البرامج الثقيلة من «أدوات متقدمة ← العمليات» وعطّل البرامج غير الضرورية من «بدء التشغيل».",
                    "page_advanced", "العمليات"));
            }
            else if (i.RamUsedPct >= 80)
            {
                score -= 7;
                f.Add(new Finding(WARN, "استهلاك الذاكرة مرتفع (" + i.RamUsedPct + "%)", "راجع البرامج المفتوحة وأغلق ما لا تحتاجه.", "page_advanced", "العمليات"));
            }
            if (i.RamTotalMB > 0 && i.RamTotalMB < 7500)
            {
                score -= 3;
                f.Add(new Finding(INFO, "حجم الذاكرة " + Math.Round(i.RamTotalMB / 1024.0) + " جيجا فقط",
                    "ويندوز 10/11 مع المتصفح يحتاجان 8 جيجا على الأقل لعمل مريح. ترقية الذاكرة إلى 8 أو 16 جيجا من أكثر الترقيات تأثيراً وأقلها تكلفة (إن كان جهازك يدعمها)."));
            }

            // المعالج
            if (i.CpuUsage >= 85)
            {
                score -= 10;
                f.Add(new Finding(WARN, "المعالج مشغول بنسبة " + i.CpuUsage + "%",
                    "يوجد برنامج يستهلك المعالج بشدة. افتح «العمليات» لمعرفته. إن تكرر ذلك دون سبب واضح فقد يكون برنامجاً ضاراً — شغّل فحص الفيروسات.",
                    "page_advanced", "العمليات"));
            }

            // الحرارة
            if (i.TempC >= 85)
            {
                score -= 15;
                f.Add(new Finding(CRIT, "حرارة الجهاز مرتفعة جداً (" + i.TempC + "°م)",
                    "الحرارة العالية تخفض الأداء وتقصّر عمر القطع. نظّف فتحات التهوية والمراوح من الغبار، واستخدم الجهاز على سطح صلب، وفكّر في تغيير المعجون الحراري للمعالج."));
            }
            else if (i.TempC >= 75)
            {
                score -= 5;
                f.Add(new Finding(WARN, "حرارة الجهاز مرتفعة (" + i.TempC + "°م)", "تأكد أن فتحات التهوية غير مسدودة وأن المروحة تعمل."));
            }

            // الملفات غير الضرورية
            if (i.JunkMB >= 2048)
            {
                score -= 10;
                f.Add(new Finding(WARN, "ملفات غير ضرورية بحجم " + Size(i.JunkMB),
                    "ملفات مؤقتة وكاش متصفحات وتحديثات قديمة وسلة محذوفات. حذفها آمن ويحرر مساحة ويسرّع الجهاز.", "clean_all", "تنظيف الآن"));
            }
            else if (i.JunkMB >= 500)
            {
                score -= 4;
                f.Add(new Finding(INFO, "ملفات غير ضرورية بحجم " + Size(i.JunkMB), "يمكن حذفها بأمان.", "clean_all", "تنظيف"));
            }

            // بدء التشغيل
            if (i.StartupCount > 12)
            {
                score -= 8;
                f.Add(new Finding(WARN, i.StartupCount + " برنامجاً يعمل مع بدء التشغيل",
                    "كثرة البرامج التي تبدأ مع ويندوز تبطئ الإقلاع وتستهلك الذاكرة. عطّل ما لا تحتاجه فوراً (مثل برامج التحديث والدردشة).", "page_advanced", "إدارة بدء التشغيل"));
            }
            else if (i.StartupCount > 7)
            {
                score -= 3;
                f.Add(new Finding(INFO, i.StartupCount + " برامج تعمل مع بدء التشغيل", "راجعها وعطّل غير الضروري لتسريع الإقلاع.", "page_advanced", "مراجعة"));
            }

            // إعادة التشغيل
            if (i.PendingReboot)
            {
                score -= 6;
                f.Add(new Finding(WARN, "توجد تحديثات تنتظر إعادة التشغيل",
                    "ويندوز ثبّت تحديثات تحتاج إعادة تشغيل لتكتمل. التأجيل الطويل قد يسبب بطئاً وأخطاء.", "restart", "إعادة التشغيل"));
            }
            else if (i.UptimeSec > 7 * 86400)
            {
                score -= 4;
                f.Add(new Finding(INFO, "الجهاز يعمل منذ " + Uptime(i.UptimeSec) + " دون إعادة تشغيل",
                    "«إيقاف التشغيل» في ويندوز الحديث لا يعيد ضبط النظام بالكامل بسبب ميزة البدء السريع. إعادة التشغيل تنظف الذاكرة وتحل مشاكل كثيرة.", "restart", "إعادة التشغيل"));
            }

            // الحماية
            bool otherAv = i.AvProducts.Any(a => a.IndexOf("defender", StringComparison.OrdinalIgnoreCase) < 0);
            if (i.DefAvailable && i.DefEnabled)
            {
                if (i.Threats > 0)
                {
                    score -= 25;
                    f.Add(new Finding(CRIT, "تم اكتشاف " + i.Threats + " تهديد (فيروسات / برامج ضارة)!",
                        "احذفها فوراً، ثم أعد تشغيل الجهاز وشغّل فحصاً كاملاً. غيّر كلمات المرور المهمة إن كان التهديد من نوع سرقة البيانات.", "defender_remove", "حذف التهديدات"));
                }
                if (!i.DefRealtime)
                {
                    score -= 15;
                    f.Add(new Finding(CRIT, "الحماية الفورية من الفيروسات متوقفة", "الجهاز غير محمي أثناء التصفح وتنزيل الملفات.", "defender_enable_rt", "تفعيل الحماية"));
                }
                if (i.SigAge > 3)
                {
                    score -= 6;
                    f.Add(new Finding(WARN, "تعريفات الفيروسات قديمة (" + i.SigAge + " أيام)", "التعريفات القديمة لا تكتشف الفيروسات الجديدة.", "defender_update", "تحديث الآن"));
                }
                if (i.QuickAge > 14 && i.QuickAge < 10000)
                {
                    score -= 4;
                    f.Add(new Finding(INFO, "لم يُجرَ فحص للفيروسات منذ " + i.QuickAge + " يوماً", "يُنصح بفحص سريع أسبوعياً.", "defender_quick", "فحص سريع"));
                }
            }
            else if (!otherAv)
            {
                score -= 20;
                f.Add(new Finding(CRIT, "لا يوجد برنامج حماية من الفيروسات فعّال", "Windows Defender معطّل ولا يوجد برنامج حماية آخر.", "defender_enable_rt", "محاولة التفعيل"));
            }
            if (!i.FirewallOn)
            {
                score -= 10;
                f.Add(new Finding(CRIT, "جدار الحماية (Firewall) متوقف", "جدار الحماية يمنع الاتصالات الضارة من الشبكة. يجب أن يبقى مفعّلاً.", "firewall_on", "تفعيل"));
            }

            // البطارية
            if (i.BatteryPresent && i.BatteryWear >= 40)
            {
                score -= 5;
                f.Add(new Finding(WARN, "البطارية فقدت " + i.BatteryWear + "% من سعتها الأصلية",
                    "البطارية ضعفت كثيراً وتحتاج استبدالاً قريباً. لإطالة عمر البطارية الجديدة تجنّب إبقاءها 100% على الشاحن دائماً وتجنّب الحرارة.", "battery_report", "تقرير البطارية"));
            }
            else if (i.BatteryPresent && i.BatteryWear >= 20)
            {
                f.Add(new Finding(INFO, "البطارية فقدت " + i.BatteryWear + "% من سعتها", "هذا طبيعي مع الاستخدام. تجنّب الحرارة العالية لإبطاء التآكل.", "battery_report", "تقرير البطارية"));
            }

            // HDD
            if (i.Phys.Any(p => p.Type == "HDD"))
                f.Add(new Finding(INFO, "الجهاز يستخدم قرصاً تقليدياً (HDD)",
                    "الترقية إلى SSD هي أكبر تحسين للسرعة يمكن عمله: الإقلاع يصبح أسرع 3–5 مرات والبرامج تفتح فوراً.", "optimize_drive", "تحسين القرص الحالي"));

            // وضع الطاقة
            if (i.PowerPlan == "توفير الطاقة" && !i.BatteryPresent)
                f.Add(new Finding(INFO, "وضع الطاقة الحالي: توفير الطاقة", "هذا الوضع يخفض أداء المعالج. للكمبيوتر المكتبي يُفضّل الوضع المتوازن أو الأداء العالي.", "power_balanced", "الوضع المتوازن"));

            r.Findings = f.OrderByDescending(x => x.Sev).ToList();
            r.Score = Math.Max(5, Math.Min(100, score));
            r.Verdict = r.Score >= 90 ? "جهازك يعمل بشكل ممتاز" : r.Score >= 75 ? "جهازك بحالة جيدة مع بعض الملاحظات" : r.Score >= 55 ? "جهازك يحتاج صيانة" : "جهازك يحتاج تدخلاً عاجلاً";
            r.Tip = r.Count(CRIT) > 0 ? "ابدأ بحل المشاكل الحمراء أولاً — فهي الأكثر تأثيراً على جهازك." : Tips[(int)(DateTime.Now.Ticks / TimeSpan.TicksPerHour % Tips.Length)];
            return r;
        }

        public static readonly string[] Tips =
        {
            "قم بإجراء فحص دوري للحفاظ على أداء جهازك في أفضل حالاته.",
            "أنشئ «نقطة استعادة» قبل أي إصلاح كبير، لتستطيع الرجوع إن حدثت مشكلة.",
            "نظّف فتحات التهوية من الغبار كل بضعة أشهر لتجنّب ارتفاع الحرارة.",
            "لا تثبّت برامج من مواقع غير موثوقة — أغلب الفيروسات تأتي من البرامج المقرصنة.",
            "أعد تشغيل الجهاز مرة أسبوعياً على الأقل لتنظيف الذاكرة وتطبيق التحديثات.",
            "اترك 20% على الأقل من قرص النظام فارغاً ليعمل ويندوز بسرعة.",
        };
    }
}

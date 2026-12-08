package com.abady.carscan;

import java.util.ArrayList;
import java.util.List;

/** "المهندس": يربط الأعطال بقراءات الحساسات ويستنتج السبب الجذري والتوصيات. */
public final class Analyzer {
    private Analyzer() {}

    public static class Finding {
        public final int severity;
        public final String title, body;
        Finding(int s, String t, String b) { severity = s; title = t; body = b; }
    }

    public static class Report {
        public int overall; // 0 سليم، 1 بسيط، 2 متوسط، 3 خطير
        public String verdict;
        public List<Finding> findings = new ArrayList<>();
    }

    private static Double g(ScanData s, String k) { return s.live.get(k); }

    private static boolean has(List<String> codes, String... c) {
        for (String x : c) if (codes.contains(x)) return true;
        return false;
    }

    private static int countPrefix(List<String> codes, String prefix) {
        int n = 0;
        for (String c : codes) if (c.startsWith(prefix)) n++;
        return n;
    }

    public static Report analyze(ScanData s) {
        Report r = new Report();
        List<Finding> f = r.findings;
        List<String> all = s.allCodes();

        Double rpm = g(s, "0C"), ect = g(s, "05"), stft1 = g(s, "06"), ltft1 = g(s, "07"),
                stft2 = g(s, "08"), ltft2 = g(s, "09"), load = g(s, "04"), speed = g(s, "0D"),
                run = g(s, "1F"), maf = g(s, "10"), oil = g(s, "5C");
        Double volt = g(s, "42");
        if (volt == null) volt = g(s, "RV");
        if (volt == null && !Double.isNaN(s.voltage)) volt = s.voltage;
        boolean running = rpm != null && rpm > 350;

        // ---- لمبة المحرك
        if (s.milKnown && s.mil && s.stored.isEmpty() && s.pending.isEmpty())
            f.add(new Finding(2, "لمبة المحرك مضاءة بدون أكواد عامة",
                    "الكمبيوتر يبلّغ أن لمبة المحرك تعمل لكن لا توجد أكواد OBD2 عامة. غالباً العطل مخزّن في وحدة أخرى (القير، ABS، الإيرباق) تحتاج جهاز وكالة أو جهازاً يدعم أنظمة الشركة."));

        // ---- الحرارة
        if (ect != null) {
            if (ect >= 110) f.add(new Finding(3, "ارتفاع خطير في حرارة المحرك (" + Math.round(ect) + "°م)",
                    "أوقف السيارة فوراً واترك المحرك يبرد. افحص ماء الرديتر، المروحة، الثرموستات وطرمبة الماء. الاستمرار قد يتلف رأس المحرك (الوجه)."));
            else if (ect >= 102) f.add(new Finding(2, "حرارة المحرك مرتفعة (" + Math.round(ect) + "°م)",
                    "الطبيعي 85-100°م. راقب الحرارة، تأكد من مستوى الماء وعمل المروحة."));
            else if (running && run != null && run > 900 && ect < 70)
                f.add(new Finding(1, "المحرك لا يصل لحرارة التشغيل (" + Math.round(ect) + "°م)",
                        "بعد أكثر من 15 دقيقة تشغيل ما زالت الحرارة منخفضة: الثرموستات غالباً عالق مفتوح. يسبب زيادة استهلاك الوقود."));
        }
        if (oil != null && oil > 130)
            f.add(new Finding(3, "حرارة الزيت مرتفعة جداً (" + Math.round(oil) + "°م)", "خفف القيادة وافحص مستوى الزيت ونظام التبريد."));

        // ---- الكهرباء
        if (volt != null) {
            if (running) {
                if (volt < 13.0) f.add(new Finding(2, "الدينمو لا يشحن بشكل كافٍ (" + fmt(volt) + " فولت)",
                        "المحرك يعمل والجهد أقل من 13 فولت. الطبيعي 13.5-14.7. افحص الدينمو وسير الدينمو وأقطاب البطارية."));
                else if (volt > 15.0) f.add(new Finding(3, "جهد الشحن مرتفع جداً (" + fmt(volt) + " فولت)",
                        "منظم الدينمو غالباً تالف. الجهد العالي يتلف البطارية والإلكترونيات."));
            } else {
                if (volt < 11.8) f.add(new Finding(3, "البطارية فارغة تقريباً (" + fmt(volt) + " فولت)", "اشحن البطارية أو بدّلها؛ قد لا تشتغل السيارة."));
                else if (volt < 12.3) f.add(new Finding(2, "البطارية ضعيفة (" + fmt(volt) + " فولت)",
                        "البطارية السليمة المشحونة 12.5-12.8 فولت والمحرك مطفأ. افحص البطارية خصوصاً مع حرارة الصيف."));
            }
        }

        // ---- خليط الوقود
        double t1 = (stft1 != null ? stft1 : 0) + (ltft1 != null ? ltft1 : 0);
        double t2 = (stft2 != null ? stft2 : 0) + (ltft2 != null ? ltft2 : 0);
        boolean lean = has(all, "P0171", "P0174", "P2187") || t1 > 15 || t2 > 15;
        boolean rich = has(all, "P0172", "P0175") || t1 < -15 || t2 < -15;
        if (running && (t1 > 15 || t2 > 15))
            f.add(new Finding(2, "الكمبيوتر يضيف وقوداً زائداً (تعديل الوقود +" + Math.round(Math.max(t1, t2)) + "%)",
                    "المحرك يدخله هواء غير مقاس. الأسباب الأكثر شيوعاً: تهريب فاكيوم، حساس MAF متسخ، ضعف طرمبة أو فلتر البنزين."
                            + (stft1 != null && rpm != null ? " نصيحة: إذا قلّ التعديل عند رفع الدورات إلى 2500 فالسبب غالباً تهريب هواء، وإذا زاد فالسبب ضعف في ضغط البنزين." : "")));
        if (running && (t1 < -15 || t2 < -15))
            f.add(new Finding(2, "الكمبيوتر يقلل الوقود بشدة (تعديل الوقود " + Math.round(Math.min(t1, t2)) + "%)",
                    "الخليط غني: افحص البخاخات من التهريب، منظم ضغط البنزين، فلتر الهواء وحساس MAF."));
        if (has(all, "P0171") && has(all, "P0174"))
            f.add(new Finding(2, "الفقر في البنكين معاً → سبب مشترك",
                    "ظهور P0171 و P0174 معاً يعني أن السبب ليس في سلندر واحد بل مركزي: حساس MAF، ضغط البنزين، أو تهريب في منيفولد السحب الرئيسي."));

        // ---- التقطيع
        int misfires = 0;
        List<Integer> cyls = new ArrayList<>();
        for (String c : all) {
            if (c.matches("P030[1-9]|P031[0-2]")) { misfires++; cyls.add(Integer.parseInt(c.substring(3))); }
        }
        if (has(all, "P0300") || misfires >= 2) {
            String extra = lean ? " ومع وجود خليط فقير فالأرجح أن التقطيع ناتج عن تهريب هواء أو ضعف ضغط البنزين وليس من الكويلات." : "";
            f.add(new Finding(3, "تقطيع في أكثر من سلندر",
                    "التقطيع في عدة سلندرات يشير إلى سبب مشترك: بواجي قديمة، ضغط بنزين، تهريب فاكيوم، أو توقيت." + extra
                            + " لا تقُد لمسافات طويلة: الوقود غير المحترق يتلف الكتلايزر."));
        } else if (misfires == 1) {
            int cyl = cyls.get(0);
            String coil = String.format("P%04d", 350 + cyl);
            String inj = String.format("P%04d", 200 + cyl);
            String why = all.contains(coil) ? "يوجد أيضاً عطل في كويل نفس السلندر → الكويل هو السبب الأرجح."
                    : all.contains(inj) ? "يوجد أيضاً عطل في بخاخ نفس السلندر → البخاخ هو السبب الأرجح."
                    : "بدّل الكويل مع سلندر مجاور وامسح الأكواد: إذا انتقل التقطيع فالكويل هو السبب، وإلا افحص البوجي والبخاخ والضغط.";
            f.add(new Finding(3, "تقطيع في السلندر " + cyl, why));
        }

        // ---- الكتلايزر
        if (has(all, "P0420", "P0430")) {
            boolean other = misfires > 0 || has(all, "P0300") || rich || countPrefix(all, "P013") > 0 || countPrefix(all, "P015") > 0;
            f.add(new Finding(2, "ضعف كفاءة الكتلايزر",
                    other ? "يوجد أعطال أخرى (تقطيع أو خليط أو حساسات أكسجين) قد تكون هي السبب. أصلحها أولاً ثم امسح الأكواد وراقب قبل تبديل الكتلايزر المكلف."
                            : "لا توجد أعطال مرافقة: افحص تهريب العادم وحساس الأكسجين الخلفي، وإن كانا سليمين فالكتلايزر ضعف فعلاً."));
        }

        // ---- التوقيت
        if (has(all, "P0016", "P0017", "P0018", "P0019") || (has(all, "P0335", "P0336") && has(all, "P0340", "P0341")))
            f.add(new Finding(3, "اشتباه في توقيت المحرك (السير أو الجنزير)",
                    "عدم تطابق الكرنك والكامة غالباً يعني جنزيراً ممطوطاً أو سيراً قافزاً. افحص التوقيت ميكانيكياً قبل تبديل الحساسات؛ إهماله قد يسبب اصطدام البلوف."));
        if (has(all, "P0011", "P0012", "P0014", "P0010"))
            f.add(new Finding(2, "مشكلة في نظام توقيت البلوف المتغير VVT",
                    "أول خطوة: تأكد من مستوى الزيت ولزوجته الصحيحة وغيّره إن كان متسخاً، فنظام VVT يعمل بضغط الزيت."));

        // ---- الشبكة
        int u = countPrefix(all, "U");
        if (u >= 2)
            f.add(new Finding(3, "عدة أعطال اتصال بين الكمبيوترات (" + u + ")",
                    "ظهور عدة أكواد U معاً يشير إلى مشكلة مشتركة: بطارية ضعيفة، أرضي سيئ، أو تلف في أسلاك شبكة CAN. ابدأ بفحص البطارية والأرضيات."));
        if (u > 0 && (has(all, "P0562") || (volt != null && volt < 12.0)))
            f.add(new Finding(2, "الجهد المنخفض قد يكون سبب أعطال الاتصال", "عالج البطارية/الدينمو أولاً ثم امسح الأكواد، فكثير من أكواد U تختفي بعدها."));

        // ---- السلانسيه
        if (running && speed != null && speed < 2 && ect != null && ect > 80) {
            if (rpm > 1150) f.add(new Finding(1, "سلانسيه مرتفع (" + Math.round(rpm) + " دورة)", "قد يكون بسبب تهريب هواء أو بوابة تحتاج تعليم أو المكيف يعمل."));
            if (load != null && load > 45) f.add(new Finding(1, "حمل المحرك مرتفع في الوقوف (" + Math.round(load) + "%)", "قد يكون بسبب المكيف أو احتكاك داخلي أو قراءة MAF خاطئة."));
            if (maf != null && maf < 1.5) f.add(new Finding(1, "قراءة MAF منخفضة في السلانسيه (" + fmt(maf) + " غ/ث)", "قد يكون حساس MAF متسخاً؛ نظّفه ببخاخ MAF مخصص."));
        }

        // ---- القير
        if (countPrefix(all, "P07") + countPrefix(all, "P08") + countPrefix(all, "P09") > 0)
            f.add(new Finding(2, "يوجد عطل في ناقل الحركة (القير)",
                    "افحص مستوى ولون زيت القير (اللون الغامق ورائحة الاحتراق علامة سيئة). القراءة التفصيلية لكمبيوتر القير تحتاج جهازاً يدعم أنظمة الشركة."));

        // ---- الجاهزية
        if (!s.monitorsIncomplete.isEmpty() && all.isEmpty())
            f.add(new Finding(1, "بعض أنظمة المراقبة لم تكتمل (" + s.monitorsIncomplete.size() + ")",
                    "هذا طبيعي بعد مسح الأعطال أو فصل البطارية. قُد السيارة 50-100 كم بظروف متنوعة (مدينة وطريق سريع) حتى تكتمل. إذا كان أحدهم مسح الأعطال قبل بيع السيارة فهذا قد يخفي عطلاً."));
        Double sinceClear = g(s, "31");
        if (sinceClear != null && sinceClear < 100 && all.isEmpty())
            f.add(new Finding(1, "تم مسح الأعطال مؤخراً (قبل " + Math.round(sinceClear) + " كم فقط)",
                    "إذا كنت تفحص سيارة لشرائها، كن حذراً: الأعطال الممسوحة حديثاً قد تعود بعد عدة رحلات."));

        // ---- الحكم العام
        int max = 0;
        for (Finding x : f) max = Math.max(max, x.severity);
        for (String c : s.stored) max = Math.max(max, DtcDatabase.lookup(c).severity);
        for (String c : s.pending) max = Math.max(max, Math.min(2, DtcDatabase.lookup(c).severity));
        if (!s.permanent.isEmpty()) max = Math.max(max, 1);
        r.overall = max;
        switch (max) {
            case 0: r.verdict = "السيارة سليمة حسب كمبيوتر المحرك. لا توجد أعطال مسجلة والقراءات طبيعية."; break;
            case 1: r.verdict = "ملاحظات بسيطة. السيارة قابلة للقيادة بشكل طبيعي مع متابعة الملاحظات."; break;
            case 2: r.verdict = "توجد أعطال تحتاج إصلاحاً قريباً. يمكن القيادة بحذر لكن لا تؤجل الصيانة."; break;
            default: r.verdict = "توجد أعطال خطيرة! يُنصح بعدم القيادة لمسافات طويلة ومراجعة فني في أقرب وقت."; break;
        }
        return r;
    }

    private static String fmt(double v) { return String.format(java.util.Locale.US, "%.1f", v); }
}

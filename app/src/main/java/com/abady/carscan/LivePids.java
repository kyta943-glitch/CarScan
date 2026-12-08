package com.abady.carscan;

/** تعريفات الحساسات الحية (الوضع 01) وطريقة حساب كل قيمة. */
public final class LivePids {
    private LivePids() {}

    /** {PID, الاسم, الوحدة} */
    public static final String[][] DEFS = {
            {"0C", "دورات المحرك", "rpm"},
            {"0D", "السرعة", "كم/س"},
            {"05", "حرارة ماء المحرك", "°م"},
            {"42", "جهد كمبيوتر السيارة", "فولت"},
            {"04", "حِمل المحرك", "%"},
            {"11", "فتحة البوابة (الثروتل)", "%"},
            {"0F", "حرارة الهواء الداخل", "°م"},
            {"10", "تدفق الهواء MAF", "غ/ث"},
            {"0B", "ضغط المنيفولد MAP", "كيلوباسكال"},
            {"06", "تعديل الوقود القصير ب1", "%"},
            {"07", "تعديل الوقود الطويل ب1", "%"},
            {"08", "تعديل الوقود القصير ب2", "%"},
            {"09", "تعديل الوقود الطويل ب2", "%"},
            {"0E", "توقيت الشرارة", "°"},
            {"2F", "مستوى الوقود", "%"},
            {"5C", "حرارة الزيت", "°م"},
            {"46", "الحرارة الخارجية", "°م"},
            {"33", "الضغط الجوي", "كيلوباسكال"},
            {"1F", "زمن تشغيل المحرك", "ثانية"},
            {"21", "مسافة مع لمبة المحرك", "كم"},
            {"31", "مسافة منذ مسح الأعطال", "كم"},
    };

    public static String name(String pid) {
        for (String[] d : DEFS) if (d[0].equals(pid)) return d[1];
        if ("RV".equals(pid)) return "جهد البطارية";
        return pid;
    }

    public static String unit(String pid) {
        for (String[] d : DEFS) if (d[0].equals(pid)) return d[2];
        if ("RV".equals(pid)) return "فولت";
        return "";
    }

    public static Double compute(String pid, int[] d) {
        if (d == null || d.length == 0) return null;
        int a = d[0];
        int b = d.length > 1 ? d[1] : 0;
        switch (pid) {
            case "04": case "11": case "2F": return a * 100.0 / 255.0;
            case "05": case "0F": case "46": case "5C": return a - 40.0;
            case "06": case "07": case "08": case "09": return (a - 128) * 100.0 / 128.0;
            case "0B": case "0D": case "33": return (double) a;
            case "0C": return d.length > 1 ? (256 * a + b) / 4.0 : null;
            case "0E": return a / 2.0 - 64.0;
            case "10": return d.length > 1 ? (256 * a + b) / 100.0 : null;
            case "1F": case "21": case "31": return d.length > 1 ? (double) (256 * a + b) : null;
            case "42": return d.length > 1 ? (256 * a + b) / 1000.0 : null;
            default: return null;
        }
    }

    public static String format(String pid, double v) {
        switch (pid) {
            case "0C": case "0D": case "1F": case "21": case "31": case "0B": case "33":
                return String.valueOf(Math.round(v));
            case "42": case "RV": case "10":
                return String.format(java.util.Locale.US, "%.2f", v);
            default:
                return String.format(java.util.Locale.US, "%.1f", v);
        }
    }
}

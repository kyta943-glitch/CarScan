package com.abady.carscan;

import java.util.Calendar;
import java.util.HashMap;
import java.util.Map;

/** فك رقم الهيكل VIN بدون إنترنت: الشركة، بلد الصنع، سنة الصنع. */
public final class VinDecoder {
    private VinDecoder() {}

    private static final Map<String, String[]> WMI = new HashMap<>();

    private static void p(String key, String en, String ar) { WMI.put(key, new String[]{en, ar, ""}); }
    private static void s(String key, String en, String ar) { WMI.put(key, new String[]{en, ar, "suv"}); }
    private static void t(String key, String en, String ar) { WMI.put(key, new String[]{en, ar, "pickup"}); }

    static {
        // اليابان
        p("JT", "Toyota", "تويوتا"); p("JTD", "Toyota", "تويوتا"); s("JTE", "Toyota", "تويوتا"); s("JTM", "Toyota", "تويوتا");
        p("JTH", "Lexus", "لكزس"); s("JTJ", "Lexus", "لكزس"); p("JTK", "Toyota", "تويوتا"); p("JTN", "Toyota", "تويوتا");
        p("JN", "Nissan", "نيسان"); p("JN1", "Nissan", "نيسان"); s("JN8", "Nissan", "نيسان"); p("JNK", "Infiniti", "إنفينيتي"); s("JNR", "Infiniti", "إنفينيتي");
        p("JH", "Honda", "هوندا"); p("JHM", "Honda", "هوندا"); s("JHL", "Honda", "هوندا"); p("JH4", "Acura", "أكيورا");
        p("JM", "Mazda", "مازدا"); p("JF", "Subaru", "سوبارو"); p("JS", "Suzuki", "سوزوكي");
        p("JA3", "Mitsubishi", "ميتسوبيشي"); s("JA4", "Mitsubishi", "ميتسوبيشي"); p("JMB", "Mitsubishi", "ميتسوبيشي");
        p("JAA", "Isuzu", "إيسوزو"); s("JAC", "Isuzu", "إيسوزو");
        // كوريا
        p("KM", "Hyundai", "هيونداي"); p("KMH", "Hyundai", "هيونداي"); s("KM8", "Hyundai", "هيونداي"); p("KMT", "Genesis", "جينيسيس");
        p("KN", "Kia", "كيا"); p("KNA", "Kia", "كيا"); s("KND", "Kia", "كيا");
        p("KL", "Chevrolet", "شفروليه"); s("KP", "SsangYong", "سانغ يونغ");
        // أمريكا الشمالية
        p("1G1", "Chevrolet", "شفروليه"); t("1GC", "Chevrolet", "شفروليه"); s("1GN", "Chevrolet", "شفروليه"); s("3GN", "Chevrolet", "شفروليه");
        t("1GT", "GMC", "جي إم سي"); s("1GK", "GMC", "جي إم سي"); t("3GT", "GMC", "جي إم سي"); p("1GY", "Cadillac", "كاديلاك");
        p("2G1", "Chevrolet", "شفروليه"); p("3G1", "Chevrolet", "شفروليه"); t("3GC", "Chevrolet", "شفروليه");
        p("1F", "Ford", "فورد"); s("1FM", "Ford", "فورد"); t("1FT", "Ford", "فورد"); p("1FA", "Ford", "فورد");
        p("2F", "Ford", "فورد"); p("3F", "Ford", "فورد"); s("2FM", "Ford", "فورد"); p("1L", "Lincoln", "لينكون"); s("5LM", "Lincoln", "لينكون");
        p("1C3", "Chrysler", "كرايسلر"); s("1C4", "Jeep", "جيب"); t("1C6", "Ram", "رام"); s("1J", "Jeep", "جيب"); p("2C3", "Dodge", "دودج");
        p("1D", "Dodge", "دودج"); t("3C6", "Ram", "رام"); t("3D7", "Dodge Ram", "دودج رام");
        p("1N", "Nissan", "نيسان"); p("5N1", "Nissan", "نيسان"); p("1H", "Honda", "هوندا"); p("2HG", "Honda", "هوندا"); s("5FN", "Honda", "هوندا"); s("5J6", "Honda", "هوندا"); p("19U", "Acura", "أكيورا");
        p("4T", "Toyota", "تويوتا"); p("4T1", "Toyota", "تويوتا"); s("5TD", "Toyota", "تويوتا"); t("5TF", "Toyota", "تويوتا"); s("2T3", "Toyota", "تويوتا"); p("2T1", "Toyota", "تويوتا"); t("5TE", "Toyota", "تويوتا"); s("4T3", "Toyota", "تويوتا");
        p("5NP", "Hyundai", "هيونداي"); s("5NM", "Hyundai", "هيونداي"); p("5XX", "Kia", "كيا"); s("5XY", "Kia", "كيا");
        p("4S", "Subaru", "سوبارو"); p("5YJ", "Tesla", "تسلا"); s("7SA", "Tesla", "تسلا"); p("4J", "Mercedes-Benz", "مرسيدس"); s("4JG", "Mercedes-Benz", "مرسيدس");
        s("5UX", "BMW", "بي إم دبليو"); p("3VW", "Volkswagen", "فولكس فاجن"); p("1VW", "Volkswagen", "فولكس فاجن");
        p("6T1", "Toyota", "تويوتا"); p("6G", "Holden", "هولدن");
        // أوروبا
        p("WB", "BMW", "بي إم دبليو"); p("WBA", "BMW", "بي إم دبليو"); p("WBS", "BMW M", "بي إم دبليو M"); s("WBX", "BMW", "بي إم دبليو");
        p("WD", "Mercedes-Benz", "مرسيدس"); p("WDD", "Mercedes-Benz", "مرسيدس"); p("WDB", "Mercedes-Benz", "مرسيدس"); s("WDC", "Mercedes-Benz", "مرسيدس");
        p("W1K", "Mercedes-Benz", "مرسيدس"); s("W1N", "Mercedes-Benz", "مرسيدس"); p("WME", "smart", "سمارت");
        p("WV", "Volkswagen", "فولكس فاجن"); p("WVW", "Volkswagen", "فولكس فاجن"); s("WVG", "Volkswagen", "فولكس فاجن");
        p("WA", "Audi", "أودي"); p("WAU", "Audi", "أودي"); s("WA1", "Audi", "أودي"); p("WP0", "Porsche", "بورش"); s("WP1", "Porsche", "بورش");
        p("W0", "Opel", "أوبل"); p("WF", "Ford", "فورد"); p("WMW", "MINI", "ميني");
        p("VF1", "Renault", "رينو"); p("VF3", "Peugeot", "بيجو"); p("VF7", "Citroën", "ستروين"); p("VR3", "Peugeot", "بيجو"); p("VSS", "SEAT", "سيات");
        p("ZFA", "Fiat", "فيات"); p("ZAR", "Alfa Romeo", "ألفا روميو"); p("ZFF", "Ferrari", "فيراري"); p("ZHW", "Lamborghini", "لامبورغيني"); p("ZAM", "Maserati", "مازيراتي");
        s("SAL", "Land Rover", "لاند روفر"); p("SAJ", "Jaguar", "جاكوار"); p("SCB", "Bentley", "بنتلي"); p("SCA", "Rolls-Royce", "رولز رويس"); p("SHH", "Honda", "هوندا");
        p("YV", "Volvo", "فولفو"); s("YV4", "Volvo", "فولفو"); p("YS3", "Saab", "ساب"); p("TMB", "Škoda", "سكودا"); p("NMT", "Toyota", "تويوتا");
        // الصين وآسيا
        p("LVV", "Chery", "شيري"); s("LGW", "Great Wall / Haval", "جريت وول / هافال"); p("LB3", "Geely", "جيلي"); p("L6T", "Geely", "جيلي");
        p("LSJ", "MG", "إم جي"); p("LSG", "Chevrolet (SAIC-GM)", "شفروليه"); p("LS5", "Changan", "شانجان"); p("LS4", "Changan", "شانجان");
        p("LVG", "Toyota (GAC)", "تويوتا"); p("LMG", "GAC", "جي إيه سي"); p("LFV", "Volkswagen (FAW)", "فولكس فاجن"); p("LFM", "Toyota (FAW)", "تويوتا");
        p("LRW", "Tesla", "تسلا"); p("LGX", "BYD", "بي واي دي"); p("LC0", "BYD", "بي واي دي"); s("LJ1", "JAC", "جاك"); p("LDC", "Dongfeng", "دونغ فنغ");
        p("LZW", "SGMW / Wuling", "وولينغ"); s("LNB", "BAIC", "بايك"); p("LHG", "Honda (GAC)", "هوندا"); p("LTV", "Toyota (FAW)", "تويوتا");
        p("MR0", "Toyota", "تويوتا"); t("MR0", "Toyota", "تويوتا"); p("MHF", "Toyota", "تويوتا"); t("MPA", "Isuzu", "إيسوزو"); t("MMB", "Mitsubishi", "ميتسوبيشي");
        p("MNT", "Nissan", "نيسان"); p("MAL", "Hyundai", "هيونداي"); p("MA1", "Mahindra", "ماهيندرا"); p("MA3", "Suzuki", "سوزوكي"); p("MRH", "Honda", "هوندا");
        p("9BW", "Volkswagen", "فولكس فاجن");
    }

    public static String country(char c) {
        if (c == '1' || c == '4' || c == '5') return "الولايات المتحدة";
        if (c == '2') return "كندا";
        if (c == '3') return "المكسيك";
        if (c == '6') return "أستراليا";
        if (c == '7') return "نيوزيلندا";
        if (c == '8') return "أمريكا الجنوبية";
        if (c == '9') return "البرازيل";
        if (c == 'J') return "اليابان";
        if (c == 'K') return "كوريا الجنوبية";
        if (c == 'L') return "الصين";
        if (c == 'M') return "الهند / تايلاند / إندونيسيا";
        if (c == 'N') return "تركيا";
        if (c == 'S') return "المملكة المتحدة";
        if (c == 'T') return "سويسرا / التشيك";
        if (c == 'V') return "فرنسا / إسبانيا";
        if (c == 'W') return "ألمانيا";
        if (c == 'X') return "روسيا";
        if (c == 'Y') return "السويد / فنلندا";
        if (c == 'Z') return "إيطاليا";
        if (c >= 'A' && c <= 'H') return "أفريقيا";
        return "";
    }

    private static final String YEAR_CODES = "ABCDEFGHJKLMNPRSTVWXY123456789";

    public static int year(String vin) {
        if (vin == null || vin.length() < 10) return 0;
        int idx = YEAR_CODES.indexOf(vin.charAt(9));
        if (idx < 0) return 0;
        int y = 1980 + idx;
        int max = Calendar.getInstance().get(Calendar.YEAR) + 1;
        while (y + 30 <= max) y += 30;
        return y;
    }

    public static VehicleInfo decode(String vin) {
        VehicleInfo v = new VehicleInfo();
        v.vin = vin;
        v.source = "offline";
        if (vin == null || vin.length() < 3) return v;
        String[] e = WMI.get(vin.substring(0, 3));
        if (e == null) e = WMI.get(vin.substring(0, 2));
        if (e != null) {
            v.make = e[0];
            v.makeAr = e[1];
            if (!e[2].isEmpty()) v.body = e[2];
        }
        v.country = country(vin.charAt(0));
        if (vin.length() == 17) v.year = year(vin);
        return v;
    }

    public static String bodyFromClass(String bodyClass) {
        if (bodyClass == null) return null;
        String b = bodyClass.toLowerCase(java.util.Locale.ROOT);
        if (b.contains("pickup")) return "pickup";
        if (b.contains("sport utility") || b.contains("multi-purpose") || b.contains("crossover")) return "suv";
        if (b.contains("hatchback") || b.contains("wagon")) return "hatch";
        if (b.contains("van")) return "van";
        if (b.contains("sedan") || b.contains("coupe") || b.contains("convertible")) return "sedan";
        return null;
    }
}

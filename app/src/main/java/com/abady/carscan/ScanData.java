package com.abady.carscan;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;

/** نتيجة فحص كامل واحد. */
public class ScanData {
    public long time;
    public String vin;
    public VehicleInfo vehicle;
    public String protocol = "";
    public double voltage = Double.NaN;
    public boolean milKnown;
    public boolean mil;
    public int dtcCount;
    public boolean diesel;
    public List<String> stored = new ArrayList<>();
    public List<String> pending = new ArrayList<>();
    public List<String> permanent = new ArrayList<>();
    public List<String> monitorsComplete = new ArrayList<>();
    public List<String> monitorsIncomplete = new ArrayList<>();
    public LinkedHashMap<String, Double> live = new LinkedHashMap<>();

    public List<String> allCodes() {
        java.util.LinkedHashSet<String> s = new java.util.LinkedHashSet<>();
        s.addAll(stored);
        s.addAll(pending);
        s.addAll(permanent);
        return new ArrayList<>(s);
    }

    /** فك بيانات الجاهزية من PID 01 (4 بايتات). */
    public void decodeReadiness(int[] d) {
        if (d == null || d.length < 4) return;
        milKnown = true;
        mil = (d[0] & 0x80) != 0;
        dtcCount = d[0] & 0x7F;
        int b = d[1], c = d[2], dd = d[3];
        diesel = (b & 0x08) != 0;
        String[] base = {"مراقب الاحتراق (Misfire)", "مراقب نظام الوقود", "مراقب المكونات العامة"};
        for (int i = 0; i < 3; i++) {
            if ((b & (1 << i)) != 0) {
                if ((b & (1 << (i + 4))) != 0) monitorsIncomplete.add(base[i]);
                else monitorsComplete.add(base[i]);
            }
        }
        String[] spark = {"محفّز العادم (الكتلايزر)", "الكتلايزر المُسخَّن", "نظام التبخير EVAP", "نظام الهواء الثانوي",
                "مكيّف (قديم)", "حساس الأكسجين", "سخان حساس الأكسجين", "نظام EGR / VVT"};
        String[] dsl = {"محفّز NMHC", "نظام NOx / SCR", "محجوز", "ضغط التيربو",
                "محجوز", "حساس غازات العادم", "فلتر الجزيئات DPF", "نظام EGR / VVT"};
        String[] names = diesel ? dsl : spark;
        for (int i = 0; i < 8; i++) {
            if ((c & (1 << i)) != 0) {
                if (names[i].equals("محجوز")) continue;
                if ((dd & (1 << i)) != 0) monitorsIncomplete.add(names[i]);
                else monitorsComplete.add(names[i]);
            }
        }
    }
}

package com.abady.carscan;

import java.util.ArrayList;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Locale;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/** يحلّل ردود قطعة ELM327 (بدون رؤوس ATH0) إلى رسائل بايتات. */
public final class ObdParser {
    private static final Pattern FRAME = Pattern.compile("^([0-9A-F]):\\s*([0-9A-F ]+)$");
    private static final Pattern LEN = Pattern.compile("^[0-9A-F]{3}$");
    private static final Pattern HEX = Pattern.compile("^[0-9A-F]+$");

    private ObdParser() {}

    public static List<int[]> messages(String raw) {
        List<int[]> out = new ArrayList<>();
        if (raw == null) return out;
        String[] lines = raw.replace("\r", "\n").split("\n");
        StringBuilder multi = null;
        int expect = -1;
        for (String l0 : lines) {
            String l = l0.trim().toUpperCase(Locale.ROOT);
            if (l.isEmpty() || l.startsWith("SEARCHING") || l.contains("BUS INIT")) continue;
            if (LEN.matcher(l).matches()) {
                if (multi != null && multi.length() > 0) out.add(cut(hex(multi.toString()), expect));
                multi = new StringBuilder();
                expect = Integer.parseInt(l, 16);
                continue;
            }
            Matcher m = FRAME.matcher(l);
            if (m.matches()) {
                if (multi == null) multi = new StringBuilder();
                multi.append(m.group(2).replace(" ", ""));
                continue;
            }
            if (multi != null && multi.length() > 0) {
                out.add(cut(hex(multi.toString()), expect));
                multi = null;
                expect = -1;
            }
            String h = l.replace(" ", "");
            if (HEX.matcher(h).matches() && h.length() % 2 == 0) out.add(hex(h));
        }
        if (multi != null && multi.length() > 0) out.add(cut(hex(multi.toString()), expect));
        return out;
    }

    private static int[] cut(int[] b, int len) {
        if (len <= 0 || len >= b.length) return b;
        int[] r = new int[len];
        System.arraycopy(b, 0, r, 0, len);
        return r;
    }

    private static int[] hex(String h) {
        int n = h.length() / 2;
        int[] b = new int[n];
        for (int i = 0; i < n; i++) b[i] = Integer.parseInt(h.substring(i * 2, i * 2 + 2), 16);
        return b;
    }

    /** بيانات PID من الوضع 01 (بعد بايتي 41 و PID). */
    public static int[] pid(String raw, int pid) {
        for (int[] m : messages(raw)) {
            if (m.length >= 3 && m[0] == 0x41 && m[1] == pid) {
                int[] d = new int[m.length - 2];
                System.arraycopy(m, 2, d, 0, d.length);
                return d;
            }
        }
        return null;
    }

    /** أكواد الأعطال من الأوضاع 03 / 07 / 0A. respByte = 0x43 / 0x47 / 0x4A */
    public static List<String> dtcs(String raw, int respByte) {
        LinkedHashSet<String> res = new LinkedHashSet<>();
        for (int[] m : messages(raw)) {
            if (m.length < 1 || m[0] != respByte) continue;
            // في بروتوكول CAN يأتي بايت عدد الأعطال بعد بايت الرد، فيصبح الطول فردياً بعد حذف البايت الأول
            int start = ((m.length - 1) % 2 == 1) ? 2 : 1;
            for (int i = start; i + 1 < m.length; i += 2) {
                int a = m[i], b = m[i + 1];
                if (a == 0 && b == 0) continue;
                res.add(decodeDtc(a, b));
            }
        }
        return new ArrayList<>(res);
    }

    public static String decodeDtc(int a, int b) {
        char[] t = {'P', 'C', 'B', 'U'};
        return "" + t[(a >> 6) & 3] + ((a >> 4) & 3) + Integer.toHexString(a & 0xF).toUpperCase(Locale.ROOT)
                + String.format(Locale.ROOT, "%02X", b);
    }

    public static String vin(String raw) {
        StringBuilder sb = new StringBuilder();
        for (int[] m : messages(raw)) {
            if (m.length >= 3 && m[0] == 0x49 && m[1] == 0x02) {
                for (int i = 3; i < m.length; i++) {
                    int c = m[i];
                    if ((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z')) sb.append((char) c);
                }
            }
        }
        String s = sb.toString();
        if (s.length() >= 17) return s.substring(s.length() - 17);
        return s.isEmpty() ? null : s;
    }

    public static double volts(String raw) {
        if (raw == null) return Double.NaN;
        String s = raw.toUpperCase(Locale.ROOT).replace("V", "").trim();
        try { return Double.parseDouble(s); } catch (Exception e) { return Double.NaN; }
    }

    public static boolean hasMessage(String raw, int first, int second) {
        for (int[] m : messages(raw)) if (m.length >= 2 && m[0] == first && m[1] == second) return true;
        return false;
    }
}

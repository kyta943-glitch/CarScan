package com.abady.carscan;

import android.content.SharedPreferences;

import org.json.JSONArray;
import org.json.JSONObject;

import java.util.ArrayList;
import java.util.LinkedHashSet;
import java.util.List;

/** سجل الفحوصات السابقة محفوظ على الهاتف. */
public final class HistoryStore {
    private final SharedPreferences prefs;
    private static final String KEY = "history_v1";

    public HistoryStore(SharedPreferences p) { prefs = p; }

    public static class Entry {
        public long time;
        public String vin, title;
        public List<String> stored = new ArrayList<>(), pending = new ArrayList<>(), permanent = new ArrayList<>();
        public boolean cleared;
    }

    public List<Entry> all() {
        List<Entry> list = new ArrayList<>();
        try {
            JSONArray a = new JSONArray(prefs.getString(KEY, "[]"));
            for (int i = 0; i < a.length(); i++) {
                JSONObject o = a.getJSONObject(i);
                Entry e = new Entry();
                e.time = o.optLong("t");
                e.vin = o.optString("vin", "");
                e.title = o.optString("title", "");
                e.cleared = o.optBoolean("cleared", false);
                e.stored = arr(o.optJSONArray("s"));
                e.pending = arr(o.optJSONArray("p"));
                e.permanent = arr(o.optJSONArray("m"));
                list.add(e);
            }
        } catch (Exception ignored) {}
        return list;
    }

    private static List<String> arr(JSONArray a) {
        List<String> l = new ArrayList<>();
        if (a == null) return l;
        for (int i = 0; i < a.length(); i++) l.add(a.optString(i));
        return l;
    }

    public void add(ScanData s, boolean cleared) {
        try {
            JSONArray old = new JSONArray(prefs.getString(KEY, "[]"));
            JSONArray n = new JSONArray();
            JSONObject o = new JSONObject();
            o.put("t", System.currentTimeMillis());
            o.put("vin", s.vin == null ? "" : s.vin);
            o.put("title", s.vehicle == null ? "" : s.vehicle.title());
            o.put("cleared", cleared);
            o.put("s", new JSONArray(s.stored));
            o.put("p", new JSONArray(s.pending));
            o.put("m", new JSONArray(s.permanent));
            n.put(o);
            for (int i = 0; i < old.length() && i < 79; i++) n.put(old.get(i));
            prefs.edit().putString(KEY, n.toString()).apply();
        } catch (Exception ignored) {}
    }

    /** أعطال ظهرت في فحوصات سابقة لنفس السيارة ولم تعد موجودة الآن. */
    public List<String> previousCodes(String vin, List<String> current) {
        LinkedHashSet<String> set = new LinkedHashSet<>();
        for (Entry e : all()) {
            if (vin != null && !vin.isEmpty() && !e.vin.isEmpty() && !vin.equals(e.vin)) continue;
            set.addAll(e.stored);
            set.addAll(e.pending);
            set.addAll(e.permanent);
        }
        set.removeAll(current);
        return new ArrayList<>(set);
    }

    public void clear() { prefs.edit().remove(KEY).apply(); }
}

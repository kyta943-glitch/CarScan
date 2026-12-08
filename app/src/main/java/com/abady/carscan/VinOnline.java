package com.abady.carscan;

import org.json.JSONObject;

import java.io.BufferedReader;
import java.io.InputStreamReader;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;

/** إثراء بيانات السيارة (الموديل، نوع الهيكل، المحرك) من قاعدة NHTSA المجانية عند توفر الإنترنت. */
public final class VinOnline {
    private VinOnline() {}

    public static boolean enrich(VehicleInfo v) {
        if (v == null || !v.validVin()) return false;
        HttpURLConnection c = null;
        try {
            c = (HttpURLConnection) new URL("https://vpic.nhtsa.dot.gov/api/vehicles/DecodeVinValues/" + v.vin + "?format=json").openConnection();
            c.setConnectTimeout(6000);
            c.setReadTimeout(8000);
            StringBuilder sb = new StringBuilder();
            try (BufferedReader br = new BufferedReader(new InputStreamReader(c.getInputStream(), StandardCharsets.UTF_8))) {
                String line;
                while ((line = br.readLine()) != null) sb.append(line);
            }
            JSONObject o = new JSONObject(sb.toString()).getJSONArray("Results").getJSONObject(0);
            String make = clean(o.optString("Make"));
            String model = clean(o.optString("Model"));
            String year = clean(o.optString("ModelYear"));
            String bodyClass = clean(o.optString("BodyClass"));
            String disp = clean(o.optString("DisplacementL"));
            String cyl = clean(o.optString("EngineCylinders"));
            String fuel = clean(o.optString("FuelTypePrimary"));
            String trim = clean(o.optString("Trim"));
            boolean any = false;
            if (!make.isEmpty()) {
                if (v.make.isEmpty()) { v.make = cap(make); v.makeAr = ""; }
                any = true;
            }
            if (!model.isEmpty()) { v.model = model; any = true; }
            if (!trim.isEmpty()) v.trim = trim;
            if (!year.isEmpty()) try { v.year = Integer.parseInt(year); } catch (Exception ignored) {}
            String b = VinDecoder.bodyFromClass(bodyClass);
            if (b != null) v.body = b;
            StringBuilder eng = new StringBuilder();
            if (!disp.isEmpty()) {
                try { eng.append(String.format(java.util.Locale.US, "%.1f لتر", Double.parseDouble(disp))); } catch (Exception e) { eng.append(disp).append(" لتر"); }
            }
            if (!cyl.isEmpty()) eng.append(eng.length() > 0 ? " • " : "").append(cyl).append(" سلندر");
            if (eng.length() > 0) v.engine = eng.toString();
            if (!fuel.isEmpty()) v.fuel = fuel.toLowerCase(java.util.Locale.ROOT).contains("diesel") ? "ديزل" : fuel.toLowerCase(java.util.Locale.ROOT).contains("electric") ? "كهرباء" : "بنزين";
            if (any) v.source = "online";
            return any;
        } catch (Exception e) {
            return false;
        } finally {
            if (c != null) c.disconnect();
        }
    }

    private static String clean(String s) {
        if (s == null) return "";
        s = s.trim();
        return (s.equalsIgnoreCase("null") || s.equals("Not Applicable") || s.equals("0")) ? "" : s;
    }

    private static String cap(String s) {
        if (s.length() < 2) return s;
        return s.charAt(0) + s.substring(1).toLowerCase(java.util.Locale.ROOT);
    }
}

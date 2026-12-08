package com.abady.carscan;

import android.Manifest;
import android.annotation.SuppressLint;
import android.app.Activity;
import android.app.AlertDialog;
import android.bluetooth.BluetoothAdapter;
import android.bluetooth.BluetoothDevice;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.pm.PackageManager;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.provider.Settings;
import android.text.InputType;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.Button;
import android.widget.EditText;
import android.widget.GridLayout;
import android.widget.HorizontalScrollView;
import android.widget.LinearLayout;
import android.widget.ProgressBar;
import android.widget.ScrollView;
import android.widget.TextView;
import android.widget.Toast;

import java.io.IOException;
import java.text.SimpleDateFormat;
import java.util.ArrayList;
import java.util.Date;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Set;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

public class MainActivity extends Activity {
    static final int BG = 0xFF0F1720, CARD = 0xFF1B2633, CARD2 = 0xFF223142, ACC = 0xFF2EC4B6,
            RED = 0xFFE63946, ORG = 0xFFF4A261, GRN = 0xFF52B788, TXT = 0xFFE8EEF2, SUB = 0xFF9FB1C1;

    private final Handler ui = new Handler(Looper.getMainLooper());
    private final ExecutorService io = Executors.newSingleThreadExecutor();
    private volatile ObdLink link;
    private volatile boolean liveRunning = false;
    private volatile boolean busy = false;
    private ScanData scan;
    private VehicleInfo vehicle;
    private final Map<String, Integer> fails = new java.util.concurrent.ConcurrentHashMap<>();
    private final Map<String, TextView> liveViews = new HashMap<>();

    private SharedPreferences prefs;
    private HistoryStore history;
    private float dp;

    private TextView status, carName, carDetails, progressText;
    private CarView carView;
    private ProgressBar progress;
    private LinearLayout content, progressBox;
    private Button scanBtn, disconnectBtn;
    private final List<Button> tabs = new ArrayList<>();
    private int currentTab = 0;

    // =====================================================================
    @Override
    protected void onCreate(Bundle b) {
        super.onCreate(b);
        dp = getResources().getDisplayMetrics().density;
        prefs = getSharedPreferences("carscan", MODE_PRIVATE);
        history = new HistoryStore(prefs);
        getWindow().setStatusBarColor(BG);
        getWindow().setNavigationBarColor(BG);
        buildUi();
        showTab(0);
    }

    @Override
    protected void onDestroy() {
        liveRunning = false;
        ObdLink l = link;
        link = null;
        if (l != null) l.close();
        io.shutdownNow();
        super.onDestroy();
    }

    // =========================== بناء الواجهة ===========================
    private int px(float v) { return (int) (v * dp + 0.5f); }

    private GradientDrawable round(int color, float radius) {
        GradientDrawable g = new GradientDrawable();
        g.setColor(color);
        g.setCornerRadius(px(radius));
        return g;
    }

    private TextView tv(String s, float size, int color, boolean bold) {
        TextView t = new TextView(this);
        t.setText(s);
        t.setTextSize(size);
        t.setTextColor(color);
        if (bold) t.setTypeface(Typeface.DEFAULT_BOLD);
        t.setLineSpacing(0, 1.15f);
        return t;
    }

    private LinearLayout card() {
        LinearLayout c = new LinearLayout(this);
        c.setOrientation(LinearLayout.VERTICAL);
        c.setBackground(round(CARD, 16));
        c.setPadding(px(14), px(12), px(14), px(12));
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(-1, -2);
        lp.setMargins(0, px(6), 0, px(6));
        c.setLayoutParams(lp);
        return c;
    }

    private Button btn(String s, int color, View.OnClickListener l) {
        Button b = new Button(this);
        b.setText(s);
        b.setAllCaps(false);
        b.setTextColor(color == TXT || color == CARD2 ? TXT : 0xFF0F1720);
        b.setTextSize(14);
        b.setTypeface(Typeface.DEFAULT_BOLD);
        b.setBackground(round(color, 12));
        b.setPadding(px(10), px(8), px(10), px(8));
        b.setOnClickListener(l);
        return b;
    }

    private LinearLayout.LayoutParams weight(float m) {
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(0, px(48), 1f);
        lp.setMargins(px(m), 0, px(m), 0);
        return lp;
    }

    private void buildUi() {
        ScrollView sv = new ScrollView(this);
        sv.setBackgroundColor(BG);
        sv.setFillViewport(true);
        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setPadding(px(14), px(14), px(14), px(30));
        root.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);
        sv.addView(root);

        // العنوان
        LinearLayout head = new LinearLayout(this);
        head.setGravity(Gravity.CENTER_VERTICAL);
        TextView title = tv("فاحص السيارة الذكي", 22, TXT, true);
        head.addView(title, new LinearLayout.LayoutParams(0, -2, 1f));
        TextView help = tv("؟", 20, ACC, true);
        help.setGravity(Gravity.CENTER);
        help.setBackground(round(CARD, 20));
        help.setOnClickListener(v -> showHelp());
        head.addView(help, new LinearLayout.LayoutParams(px(40), px(40)));
        root.addView(head);

        status = tv("غير متصل", 13, SUB, false);
        status.setPadding(0, px(4), 0, px(6));
        root.addView(status);

        // بطاقة السيارة
        LinearLayout carCard = card();
        carView = new CarView(this);
        carView.setColor(prefs.getInt("car_color", CarView.COLORS[0]));
        carView.setOnClickListener(v -> {
            int cur = carView.getColor(), idx = 0;
            for (int i = 0; i < CarView.COLORS.length; i++) if (CarView.COLORS[i] == cur) idx = i;
            int nc = CarView.COLORS[(idx + 1) % CarView.COLORS.length];
            carView.setColor(nc);
            prefs.edit().putInt("car_color", nc).apply();
        });
        carCard.addView(carView);
        carName = tv("لم يتم التعرف على سيارة بعد", 19, TXT, true);
        carName.setGravity(Gravity.CENTER);
        carCard.addView(carName);
        carDetails = tv("وصّل قطعة OBD2 بالسيارة ثم اختر طريقة الاتصال.\n(اضغط على السيارة لتغيير لونها)", 13, SUB, false);
        carDetails.setGravity(Gravity.CENTER);
        carDetails.setPadding(0, px(4), 0, px(4));
        carCard.addView(carDetails);
        Button editModel = btn("✎ تعديل اسم الموديل", CARD2, v -> editModel());
        LinearLayout.LayoutParams elp = new LinearLayout.LayoutParams(-2, px(38));
        elp.gravity = Gravity.CENTER_HORIZONTAL;
        elp.topMargin = px(4);
        carCard.addView(editModel, elp);
        root.addView(carCard);

        // أزرار الاتصال
        LinearLayout row = new LinearLayout(this);
        row.setPadding(0, px(6), 0, px(4));
        row.addView(btn("بلوتوث", ACC, v -> onBluetooth()), weight(3));
        row.addView(btn("واي فاي", ACC, v -> onWifi()), weight(3));
        row.addView(btn("تجربة", ORG, v -> connect(new ObdLink.Demo())), weight(3));
        root.addView(row);

        LinearLayout row2 = new LinearLayout(this);
        row2.setPadding(0, px(6), 0, px(4));
        scanBtn = btn("🔍  فحص شامل للسيارة", GRN, v -> startFullScan());
        row2.addView(scanBtn, new LinearLayout.LayoutParams(0, px(54), 2.2f));
        disconnectBtn = btn("قطع", CARD2, v -> disconnect());
        LinearLayout.LayoutParams dlp = new LinearLayout.LayoutParams(0, px(54), 1f);
        dlp.setMarginStart(px(8));
        row2.addView(disconnectBtn, dlp);
        root.addView(row2);

        // شريط التقدم
        progressBox = card();
        progressText = tv("", 14, TXT, false);
        progressBox.addView(progressText);
        progress = new ProgressBar(this, null, android.R.attr.progressBarStyleHorizontal);
        progress.setMax(100);
        progressBox.addView(progress, new LinearLayout.LayoutParams(-1, px(10)));
        progressBox.setVisibility(View.GONE);
        root.addView(progressBox);

        // التبويبات
        HorizontalScrollView hs = new HorizontalScrollView(this);
        hs.setHorizontalScrollBarEnabled(false);
        LinearLayout tabRow = new LinearLayout(this);
        tabRow.setPadding(0, px(8), 0, px(4));
        String[] names = {"الأعطال", "تقرير المهندس", "البيانات الحية", "الجاهزية", "السجل"};
        for (int i = 0; i < names.length; i++) {
            final int idx = i;
            Button t = btn(names[i], CARD2, v -> showTab(idx));
            LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(-2, px(42));
            lp.setMarginEnd(px(6));
            tabRow.addView(t, lp);
            tabs.add(t);
        }
        hs.addView(tabRow);
        root.addView(hs);

        content = new LinearLayout(this);
        content.setOrientation(LinearLayout.VERTICAL);
        root.addView(content);

        setContentView(sv);
    }

    // =========================== أدوات ===========================
    private void post(Runnable r) { ui.post(r); }

    private void toast(String s) { Toast.makeText(this, s, Toast.LENGTH_LONG).show(); }

    private void setStatus(String s, int color) {
        status.setText("● " + s);
        status.setTextColor(color);
    }

    private void alert(String title, String msg) {
        if (isFinishing()) return;
        new AlertDialog.Builder(this, android.R.style.Theme_Material_Dialog_Alert)
                .setTitle(title).setMessage(msg).setPositiveButton("حسناً", null).show();
    }

    private void step(String text, int pct) {
        post(() -> {
            progressBox.setVisibility(View.VISIBLE);
            progressText.setText(text);
            progress.setProgress(pct);
        });
    }

    private void hideProgress() { post(() -> progressBox.setVisibility(View.GONE)); }

    // =========================== الاتصال ===========================
    @SuppressLint("MissingPermission")
    private void onBluetooth() {
        if (Build.VERSION.SDK_INT >= 31 && checkSelfPermission(Manifest.permission.BLUETOOTH_CONNECT) != PackageManager.PERMISSION_GRANTED) {
            requestPermissions(new String[]{Manifest.permission.BLUETOOTH_CONNECT}, 11);
            return;
        }
        BluetoothAdapter ad = BluetoothAdapter.getDefaultAdapter();
        if (ad == null) { toast("هذا الهاتف لا يدعم البلوتوث"); return; }
        if (!ad.isEnabled()) {
            toast("شغّل البلوتوث أولاً");
            try { startActivity(new Intent(BluetoothAdapter.ACTION_REQUEST_ENABLE)); } catch (Exception ignored) {}
            return;
        }
        Set<BluetoothDevice> bonded;
        try { bonded = ad.getBondedDevices(); } catch (SecurityException e) { toast("يلزم إذن البلوتوث"); return; }
        if (bonded == null || bonded.isEmpty()) {
            new AlertDialog.Builder(this, android.R.style.Theme_Material_Dialog_Alert)
                    .setTitle("لا توجد أجهزة مقترنة")
                    .setMessage("اقرن قطعة OBD2 أولاً من إعدادات البلوتوث في الهاتف.\nاسمها غالباً OBDII أو OBD2 أو V-LINK، والرمز السري عادة 1234 أو 0000.")
                    .setPositiveButton("فتح إعدادات البلوتوث", (d, w) -> startActivity(new Intent(Settings.ACTION_BLUETOOTH_SETTINGS)))
                    .setNegativeButton("إلغاء", null).show();
            return;
        }
        final List<BluetoothDevice> devs = new ArrayList<>();
        final List<String> labels = new ArrayList<>();
        for (BluetoothDevice d : bonded) {
            String n;
            try { n = d.getName(); } catch (SecurityException e) { n = null; }
            if (n == null) n = d.getAddress();
            String up = n.toUpperCase(Locale.ROOT);
            boolean obd = up.contains("OBD") || up.contains("ELM") || up.contains("LINK") || up.contains("VGATE") || up.contains("CAR") || up.contains("SCAN");
            if (obd) { devs.add(0, d); labels.add(0, "⭐ " + n); } else { devs.add(d); labels.add(n); }
        }
        new AlertDialog.Builder(this, android.R.style.Theme_Material_Dialog_Alert)
                .setTitle("اختر قطعة OBD2")
                .setItems(labels.toArray(new String[0]), (d, which) -> connect(new ObdLink.Bluetooth(devs.get(which), labels.get(which).replace("⭐ ", ""))))
                .setNegativeButton("إلغاء", null).show();
    }

    @Override
    public void onRequestPermissionsResult(int code, String[] perms, int[] res) {
        super.onRequestPermissionsResult(code, perms, res);
        if (code == 11) {
            if (res.length > 0 && res[0] == PackageManager.PERMISSION_GRANTED) onBluetooth();
            else toast("بدون إذن الأجهزة القريبة لا يمكن الاتصال بالبلوتوث");
        }
    }

    private void onWifi() {
        final EditText et = new EditText(this);
        et.setText(prefs.getString("wifi", "192.168.0.10:35000"));
        et.setTextColor(TXT);
        et.setInputType(InputType.TYPE_CLASS_TEXT);
        et.setPadding(px(18), px(12), px(18), px(12));
        new AlertDialog.Builder(this, android.R.style.Theme_Material_Dialog_Alert)
                .setTitle("اتصال واي فاي")
                .setMessage("اتصل أولاً بشبكة الواي فاي الخاصة بالقطعة (مثل WiFi_OBDII) من إعدادات الهاتف، ثم أدخل العنوان:")
                .setView(et)
                .setPositiveButton("اتصال", (d, w) -> {
                    String s = et.getText().toString().trim();
                    prefs.edit().putString("wifi", s).apply();
                    String host = s;
                    int port = 35000;
                    int i = s.lastIndexOf(':');
                    if (i > 0) {
                        host = s.substring(0, i);
                        try { port = Integer.parseInt(s.substring(i + 1)); } catch (Exception ignored) {}
                    }
                    connect(new ObdLink.Wifi(host, port));
                })
                .setNegativeButton("إلغاء", null).show();
    }

    private void connect(ObdLink l) {
        if (busy) { toast("انتظر حتى ينتهي الفحص الحالي"); return; }
        disconnect();
        setStatus("جارٍ الاتصال…", ORG);
        busy = true;
        io.execute(() -> {
            try {
                l.connect();
                link = l;
                post(() -> {
                    setStatus("متصل: " + l.name(), GRN);
                    carView.setConnected(true);
                });
                busy = false;
                doFullScan();
            } catch (Exception e) {
                busy = false;
                l.close();
                post(() -> {
                    setStatus("فشل الاتصال", RED);
                    alert("تعذّر الاتصال", (e.getMessage() == null ? "خطأ غير معروف" : e.getMessage())
                            + "\n\nتأكد من:\n• القطعة مركبة في منفذ OBD2 (تحت الطبلون جهة السائق)\n• مفتاح السيارة على وضع التشغيل ON أو المحرك يعمل\n• القطعة مقترنة بالهاتف (للبلوتوث) أو الهاتف متصل بشبكتها (للواي فاي)");
                });
            }
        });
    }

    private void disconnect() {
        liveRunning = false;
        ObdLink l = link;
        link = null;
        if (l != null) io.execute(l::close);
        setStatus("غير متصل", SUB);
        carView.setConnected(false);
        fails.clear();
    }

    // =========================== الفحص الشامل ===========================
    private void startFullScan() {
        if (link == null) { toast("اتصل بالسيارة أولاً (بلوتوث / واي فاي / تجربة)"); return; }
        if (busy) { toast("الفحص جارٍ بالفعل"); return; }
        liveRunning = false;
        io.execute(this::doFullScan);
    }

    private void initElm() throws IOException {
        ObdLink l = link;
        l.send("ATZ", 3000);
        try { Thread.sleep(600); } catch (InterruptedException ignored) {}
        for (String c : new String[]{"ATE0", "ATL0", "ATS0", "ATH0", "ATAT1", "ATSP0"}) l.send(c, 1500);
        String r = l.send("0100", 15000);
        if (!ObdParser.hasMessage(r, 0x41, 0x00)) {
            r = l.send("0100", 8000);
            if (!ObdParser.hasMessage(r, 0x41, 0x00))
                throw new IOException("القطعة متصلة لكن كمبيوتر السيارة لا يستجيب (" + r.replace("\r", " ").trim() + ").\nشغّل الإشعال (ON) أو المحرك ثم أعد الفحص.");
        }
    }

    private void doFullScan() {
        if (link == null) return;
        busy = true;
        post(() -> scanBtn.setEnabled(false));
        try {
            ObdLink l = link;
            ScanData s = new ScanData();
            s.time = System.currentTimeMillis();
            step("تهيئة القطعة والتعرف على بروتوكول السيارة…", 5);
            initElm();
            step("تحديد بروتوكول الاتصال…", 14);
            s.protocol = l.send("ATDP", 2000).replace("AUTO, ", "").trim();
            s.voltage = ObdParser.volts(l.send("ATRV", 2000));

            step("قراءة رقم الهيكل (VIN)…", 22);
            s.vin = ObdParser.vin(l.send("0902", 6000));
            VehicleInfo v = VinDecoder.decode(s.vin);
            if (v.validVin()) {
                step("التعرف على نوع السيارة وموديلها…", 30);
                VinOnline.enrich(v);
            }
            String manual = prefs.getString("model_" + (s.vin == null ? "none" : s.vin), "");
            if (!manual.isEmpty()) v.model = manual;
            s.vehicle = v;
            final VehicleInfo fv = v;
            final String proto = s.protocol;
            post(() -> showVehicle(fv, proto));

            step("فحص لمبة المحرك وأنظمة المراقبة…", 40);
            s.decodeReadiness(ObdParser.pid(l.send("0101", 3000), 0x01));
            step("قراءة الأعطال الحالية المخزنة…", 50);
            s.stored = ObdParser.dtcs(l.send("03", 6000), 0x43);
            step("قراءة الأعطال المعلّقة (قيد التكوّن)…", 60);
            s.pending = ObdParser.dtcs(l.send("07", 6000), 0x47);
            step("قراءة الأعطال الدائمة…", 68);
            s.permanent = ObdParser.dtcs(l.send("0A", 6000), 0x4A);

            step("قراءة جميع الحساسات…", 75);
            readLive(s.live, l);
            if (!Double.isNaN(s.voltage)) s.live.put("RV", s.voltage);

            step("التحليل الهندسي للأعطال…", 96);
            history.add(s, false);
            scan = s;
            post(() -> {
                hideProgress();
                int errs = s.allCodes().size();
                toast(errs == 0 ? "اكتمل الفحص: لا توجد أعطال ✔" : "اكتمل الفحص: تم العثور على " + errs + " عطل");
                showTab(errs == 0 ? 1 : 0);
            });
        } catch (Exception e) {
            hideProgress();
            post(() -> alert("توقف الفحص", e.getMessage() == null ? "انقطع الاتصال بالقطعة" : e.getMessage()));
        } finally {
            busy = false;
            post(() -> scanBtn.setEnabled(true));
        }
    }

    private void readLive(LinkedHashMap<String, Double> out, ObdLink l) throws IOException {
        for (String[] d : LivePids.DEFS) {
            if (!liveOk(d[0])) continue;
            String r = l.send("01" + d[0], 1500);
            int[] data = ObdParser.pid(r, Integer.parseInt(d[0], 16));
            Double val = LivePids.compute(d[0], data);
            if (val == null) {
                Integer f = fails.get(d[0]);
                fails.put(d[0], f == null ? 1 : f + 1);
            } else {
                fails.put(d[0], 0);
                out.put(d[0], val);
            }
        }
    }

    private boolean liveOk(String pid) {
        Integer f = fails.get(pid);
        return f == null || f < 2;
    }

    private void showVehicle(VehicleInfo v, String proto) {
        vehicle = v;
        carView.setBody(v.body);
        carName.setText(v.title());
        StringBuilder sb = new StringBuilder();
        if (!v.make.isEmpty() && !v.makeAr.isEmpty()) sb.append(v.make).append(" • ");
        sb.append(v.bodyAr());
        if (!v.trim.isEmpty()) sb.append(" • ").append(v.trim);
        if (!v.engine.isEmpty()) sb.append("\nالمحرك: ").append(v.engine);
        if (!v.fuel.isEmpty()) sb.append(" • ").append(v.fuel);
        if (!v.country.isEmpty()) sb.append("\nبلد الصنع: ").append(v.country);
        sb.append("\nرقم الهيكل: ").append(v.vin == null ? "لم تُرسله السيارة" : v.vin);
        if (proto != null && !proto.isEmpty()) sb.append("\nالبروتوكول: ").append(proto);
        if (v.model.isEmpty()) sb.append("\n(الموديل غير محدد — اتصل بالإنترنت أو اضغط تعديل)");
        carDetails.setText(sb.toString());
    }

    private void editModel() {
        final EditText et = new EditText(this);
        et.setTextColor(TXT);
        et.setHint("مثال: كامري");
        if (vehicle != null) et.setText(vehicle.model);
        et.setPadding(px(18), px(12), px(18), px(12));
        new AlertDialog.Builder(this, android.R.style.Theme_Material_Dialog_Alert)
                .setTitle("اسم الموديل")
                .setView(et)
                .setPositiveButton("حفظ", (d, w) -> {
                    String m = et.getText().toString().trim();
                    String vin = vehicle == null || vehicle.vin == null ? "none" : vehicle.vin;
                    prefs.edit().putString("model_" + vin, m).apply();
                    if (vehicle == null) vehicle = new VehicleInfo();
                    vehicle.model = m;
                    showVehicle(vehicle, scan == null ? "" : scan.protocol);
                })
                .setNegativeButton("إلغاء", null).show();
    }

    // =========================== مسح الأعطال ===========================
    private void confirmClear() {
        if (link == null) { toast("اتصل بالسيارة أولاً"); return; }
        new AlertDialog.Builder(this, android.R.style.Theme_Material_Dialog_Alert)
                .setTitle("مسح الأعطال وإطفاء لمبة المحرك")
                .setMessage("سيتم إرسال أمر المسح (Mode 04) لكمبيوتر المحرك:\n\n"
                        + "• تُمسح الأكواد المخزنة والمعلّقة وتنطفئ لمبة المحرك.\n"
                        + "• تُمسح بيانات Freeze Frame وتُصفّر أنظمة المراقبة (الجاهزية).\n"
                        + "• المسح لا يصلح العطل! إذا لم يُصلح السبب سيعود الكود.\n"
                        + "• الأعطال الدائمة لا تُمسح بالأمر، تزول وحدها بعد أن يتأكد الكمبيوتر من الإصلاح.\n\n"
                        + "يُفضّل أن يكون الإشعال ON والمحرك مطفأ.")
                .setPositiveButton("امسح الآن", (d, w) -> doClear())
                .setNegativeButton("إلغاء", null).show();
    }

    private void doClear() {
        if (busy) { toast("انتظر حتى ينتهي الفحص"); return; }
        liveRunning = false;
        io.execute(() -> {
            try {
                busy = true;
                step("إرسال أمر مسح الأعطال…", 50);
                String r = link.send("04", 6000);
                boolean ok = ObdParser.messages(r).size() > 0 && ObdParser.messages(r).get(0)[0] == 0x44;
                busy = false;
                hideProgress();
                if (!ok) {
                    post(() -> alert("لم يتم المسح", "رفض الكمبيوتر الأمر (" + r.trim() + ").\nبعض السيارات تتطلب أن يكون المحرك مطفأ والإشعال ON."));
                    return;
                }
                if (scan != null) history.add(scan, true);
                post(() -> toast("تم مسح الأعطال ✔ — جارٍ إعادة الفحص للتأكد"));
                try { Thread.sleep(1500); } catch (InterruptedException ignored) {}
                doFullScan();
            } catch (Exception e) {
                busy = false;
                hideProgress();
                post(() -> alert("خطأ", e.getMessage()));
            }
        });
    }

    // =========================== التبويبات ===========================
    private void showTab(int i) {
        currentTab = i;
        if (i != 2) liveRunning = false;
        for (int k = 0; k < tabs.size(); k++) tabs.get(k).setBackground(round(k == i ? ACC : CARD2, 12));
        for (int k = 0; k < tabs.size(); k++) tabs.get(k).setTextColor(k == i ? 0xFF0F1720 : TXT);
        content.removeAllViews();
        switch (i) {
            case 0: tabFaults(); break;
            case 1: tabReport(); break;
            case 2: tabLive(); break;
            case 3: tabReadiness(); break;
            default: tabHistory(); break;
        }
    }

    private void empty(String msg) {
        LinearLayout c = card();
        TextView t = tv(msg, 15, SUB, false);
        t.setGravity(Gravity.CENTER);
        t.setPadding(0, px(18), 0, px(18));
        c.addView(t);
        content.addView(c);
    }

    private int sevColor(int s) { return s >= 3 ? RED : s == 2 ? ORG : GRN; }

    private void section(String title, String sub) {
        TextView t = tv(title, 17, TXT, true);
        t.setPadding(px(4), px(14), px(4), 0);
        content.addView(t);
        if (sub != null) {
            TextView s = tv(sub, 12, SUB, false);
            s.setPadding(px(4), 0, px(4), px(2));
            content.addView(s);
        }
    }

    private void codeCard(String code, String tag) {
        DtcDatabase.Dtc d = DtcDatabase.lookup(code);
        LinearLayout c = card();
        LinearLayout top = new LinearLayout(this);
        top.setGravity(Gravity.CENTER_VERTICAL);
        TextView codeTv = tv(code, 18, sevColor(d.severity), true);
        codeTv.setTypeface(Typeface.MONOSPACE, Typeface.BOLD);
        top.addView(codeTv, new LinearLayout.LayoutParams(0, -2, 1f));
        TextView badge = tv(DtcDatabase.severityName(d.severity) + (tag == null ? "" : " • " + tag), 12, 0xFF0F1720, true);
        badge.setBackground(round(sevColor(d.severity), 10));
        badge.setPadding(px(10), px(3), px(10), px(3));
        top.addView(badge);
        c.addView(top);
        c.addView(tv(d.title, 15, TXT, true));
        TextView sys = tv("النظام: " + d.system, 12, SUB, false);
        c.addView(sys);
        final LinearLayout more = new LinearLayout(this);
        more.setOrientation(LinearLayout.VERTICAL);
        more.setVisibility(View.GONE);
        more.setPadding(0, px(8), 0, 0);
        more.addView(tv("الأسباب المحتملة:", 14, ACC, true));
        more.addView(tv(d.causes, 14, TXT, false));
        TextView fx = tv("الحل المقترح:", 14, ACC, true);
        fx.setPadding(0, px(6), 0, 0);
        more.addView(fx);
        more.addView(tv(d.fix, 14, TXT, false));
        if (d.generic) more.addView(tv("\n(وصف تقريبي مستنتج من تركيب الكود)", 12, SUB, false));
        c.addView(more);
        final TextView hint = tv("اضغط لعرض السبب والحل ▾", 12, ACC, false);
        hint.setPadding(0, px(4), 0, 0);
        c.addView(hint);
        c.setOnClickListener(v -> {
            boolean show = more.getVisibility() != View.VISIBLE;
            more.setVisibility(show ? View.VISIBLE : View.GONE);
            hint.setText(show ? "إخفاء ▴" : "اضغط لعرض السبب والحل ▾");
        });
        content.addView(c);
    }

    private void tabFaults() {
        if (scan == null) { empty("لم يتم الفحص بعد.\nاتصل بالسيارة ثم اضغط «فحص شامل»."); return; }
        LinearLayout sum = card();
        String mil = !scan.milKnown ? "غير معروفة" : scan.mil ? "مضاءة ⚠" : "مطفأة ✔";
        sum.addView(tv("لمبة فحص المحرك: " + mil, 16, scan.mil ? RED : GRN, true));
        sum.addView(tv("الحالية: " + scan.stored.size() + "   •   المعلّقة: " + scan.pending.size() + "   •   الدائمة: " + scan.permanent.size(), 14, TXT, false));
        sum.addView(tv("وقت الفحص: " + new SimpleDateFormat("yyyy/MM/dd  hh:mm a", new Locale("ar")).format(new Date(scan.time)), 12, SUB, false));
        content.addView(sum);

        if (!scan.stored.isEmpty()) {
            section("الأعطال الحالية", "أعطال مؤكدة ومخزنة في كمبيوتر المحرك");
            for (String c : scan.stored) codeCard(c, "حالي");
        }
        if (!scan.pending.isEmpty()) {
            section("الأعطال المعلّقة", "رصدها الكمبيوتر مرة واحدة وينتظر تكرارها لتأكيدها — إنذار مبكر");
            for (String c : scan.pending) codeCard(c, "معلّق");
        }
        if (!scan.permanent.isEmpty()) {
            section("الأعطال الدائمة", "لا تُمسح بالجهاز، تزول تلقائياً بعد تأكد الكمبيوتر من الإصلاح");
            for (String c : scan.permanent) codeCard(c, "دائم");
        }
        List<String> prev = history.previousCodes(scan.vin, scan.allCodes());
        if (!prev.isEmpty()) {
            section("أعطال سابقة", "ظهرت في فحوصات سابقة لهذه السيارة ولم تعد موجودة الآن");
            for (String c : prev) codeCard(c, "سابق");
        }
        if (scan.allCodes().isEmpty()) empty("✔ لا توجد أعطال مسجلة في كمبيوتر المحرك");

        Button clr = btn("🧹  مسح الأعطال وإطفاء لمبة المحرك", RED, v -> confirmClear());
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(-1, px(52));
        lp.topMargin = px(14);
        content.addView(clr, lp);
        content.addView(note("ملاحظة: الأجهزة العامة (ELM327) تقرأ كمبيوتر المحرك والانبعاثات وفق معيار OBD2. أنظمة الإيرباق والـ ABS وكمبيوتر القير التفصيلي تحتاج أجهزة تدعم بروتوكولات كل شركة."));
    }

    private TextView note(String s) {
        TextView t = tv(s, 12, SUB, false);
        t.setPadding(px(4), px(10), px(4), px(4));
        return t;
    }

    private void tabReport() {
        if (scan == null) { empty("لم يتم الفحص بعد."); return; }
        Analyzer.Report r = Analyzer.analyze(scan);
        LinearLayout v = card();
        v.setBackground(round(r.overall >= 3 ? 0xFF4A1E24 : r.overall == 2 ? 0xFF4A3520 : 0xFF1E3D33, 16));
        String[] titles = {"✔ السيارة سليمة", "✔ حالة جيدة", "⚠ تحتاج صيانة", "⛔ أعطال خطيرة"};
        v.addView(tv(titles[Math.min(3, r.overall)], 20, sevColor(Math.max(1, r.overall)), true));
        v.addView(tv(r.verdict, 15, TXT, false));
        content.addView(v);

        if (!r.findings.isEmpty()) section("تشخيص المهندس", "ربط الأعطال بقراءات الحساسات لاستنتاج السبب الجذري");
        for (Analyzer.Finding f : r.findings) {
            LinearLayout c = card();
            GradientDrawable g = round(CARD, 16);
            g.setStroke(px(2), sevColor(f.severity));
            c.setBackground(g);
            c.addView(tv(f.title, 15, sevColor(f.severity), true));
            c.addView(tv(f.body, 14, TXT, false));
            content.addView(c);
        }

        if (!scan.allCodes().isEmpty()) {
            section("ترتيب الإصلاح المقترح", "ابدأ بالأخطر ثم الأعطال التي قد تكون سبباً لغيرها");
            List<String> codes = scan.allCodes();
            codes.sort((a, b) -> rank(b) - rank(a));
            LinearLayout c = card();
            int n = 1;
            for (String code : codes) {
                DtcDatabase.Dtc d = DtcDatabase.lookup(code);
                c.addView(tv(n++ + ". " + code + " — " + d.title, 14, sevColor(d.severity), false));
            }
            content.addView(c);
        }

        section("قراءات رئيسية", null);
        LinearLayout c = card();
        String[] keys = {"0C", "05", "RV", "42", "06", "07", "04", "10"};
        boolean any = false;
        for (String k : keys) {
            Double val = scan.live.get(k);
            if (val == null) continue;
            any = true;
            c.addView(tv(LivePids.name(k) + ":  " + LivePids.format(k, val) + " " + LivePids.unit(k), 14, TXT, false));
        }
        if (!any) c.addView(tv("لا توجد قراءات", 14, SUB, false));
        content.addView(c);
    }

    /** الأعطال المسببة لغيرها (كهرباء، توقيت، خليط، تقطيع) تأتي أولاً. */
    private int rank(String code) {
        DtcDatabase.Dtc d = DtcDatabase.lookup(code);
        int s = d.severity * 10;
        if (code.startsWith("U") || code.equals("P0562")) s += 8;
        if (code.matches("P001[0-9]|P033[5-9]|P034[0-1]")) s += 7;
        if (code.matches("P017[1-5]|P0030|P010[0-3]")) s += 5;
        if (code.matches("P03[0-6][0-9]")) s += 4;
        if (code.matches("P04[23]0")) s -= 5;
        return s;
    }

    // ---------------------- البيانات الحية ----------------------
    private void tabLive() {
        liveViews.clear();
        Button toggle = btn(liveRunning ? "⏸ إيقاف القراءة الحية" : "▶ بدء القراءة الحية", liveRunning ? ORG : GRN, null);
        toggle.setOnClickListener(v -> {
            if (link == null) { toast("اتصل بالسيارة أولاً"); return; }
            if (liveRunning) { liveRunning = false; showTab(2); return; }
            if (busy) { toast("انتظر حتى ينتهي الفحص"); return; }
            liveRunning = true;
            showTab(2);
            startLiveLoop();
        });
        content.addView(toggle, new LinearLayout.LayoutParams(-1, px(50)));

        GridLayout grid = new GridLayout(this);
        grid.setColumnCount(2);
        grid.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);
        int w = (getResources().getDisplayMetrics().widthPixels - px(28) - px(12)) / 2;
        List<String> keys = new ArrayList<>();
        keys.add("RV");
        for (String[] d : LivePids.DEFS) keys.add(d[0]);
        for (String k : keys) {
            if (!liveOk(k) && !k.equals("RV")) continue;
            LinearLayout c = new LinearLayout(this);
            c.setOrientation(LinearLayout.VERTICAL);
            c.setBackground(round(CARD, 14));
            c.setPadding(px(10), px(10), px(10), px(10));
            c.addView(tv(LivePids.name(k), 12, SUB, false));
            Double v = scan == null ? null : scan.live.get(k);
            TextView val = tv(v == null ? "—" : LivePids.format(k, v), 24, TXT, true);
            c.addView(val);
            c.addView(tv(LivePids.unit(k), 11, SUB, false));
            GridLayout.LayoutParams lp = new GridLayout.LayoutParams();
            lp.width = w;
            lp.setMargins(px(3), px(3), px(3), px(3));
            grid.addView(c, lp);
            liveViews.put(k, val);
        }
        LinearLayout.LayoutParams glp = new LinearLayout.LayoutParams(-1, -2);
        glp.topMargin = px(8);
        content.addView(grid, glp);
        content.addView(note("القراءات تُحدّث كل ثانية تقريباً حسب سرعة القطعة. الحساسات غير المدعومة في سيارتك تُخفى تلقائياً."));
    }

    private void startLiveLoop() {
        io.execute(() -> {
            while (liveRunning && link != null) {
                try {
                    ObdLink l = link;
                    if (l == null) break;
                    LinkedHashMap<String, Double> m = new LinkedHashMap<>();
                    double rv = ObdParser.volts(l.send("ATRV", 1200));
                    if (!Double.isNaN(rv)) m.put("RV", rv);
                    readLive(m, l);
                    if (scan != null) scan.live.putAll(m);
                    post(() -> {
                        for (Map.Entry<String, Double> e : m.entrySet()) {
                            TextView t = liveViews.get(e.getKey());
                            if (t != null) {
                                t.setText(LivePids.format(e.getKey(), e.getValue()));
                                t.setTextColor(liveColor(e.getKey(), e.getValue()));
                            }
                        }
                    });
                } catch (Exception e) {
                    liveRunning = false;
                    post(() -> { toast("توقفت القراءة: " + e.getMessage()); if (currentTab == 2) showTab(2); });
                }
            }
        });
    }

    private int liveColor(String k, double v) {
        switch (k) {
            case "05": return v >= 108 ? RED : v >= 101 ? ORG : TXT;
            case "RV": case "42": return v < 12.0 ? RED : v > 15.0 ? RED : TXT;
            case "06": case "07": case "08": case "09": return Math.abs(v) > 15 ? RED : Math.abs(v) > 10 ? ORG : TXT;
            case "5C": return v > 125 ? RED : TXT;
            default: return TXT;
        }
    }

    // ---------------------- الجاهزية ----------------------
    private void tabReadiness() {
        if (scan == null) { empty("لم يتم الفحص بعد."); return; }
        if (scan.monitorsComplete.isEmpty() && scan.monitorsIncomplete.isEmpty()) { empty("السيارة لم ترسل بيانات أنظمة المراقبة."); return; }
        LinearLayout c = card();
        c.addView(tv("نوع المحرك: " + (scan.diesel ? "ديزل" : "بنزين"), 14, SUB, false));
        c.addView(tv("أنظمة المراقبة تختبر نفسها ذاتياً أثناء القيادة. «غير مكتمل» تعني أن الاختبار لم ينتهِ بعد (طبيعي بعد مسح الأعطال أو فصل البطارية).", 13, SUB, false));
        content.addView(c);
        for (String m : scan.monitorsIncomplete) content.addView(monitorRow(m, false));
        for (String m : scan.monitorsComplete) content.addView(monitorRow(m, true));
    }

    private View monitorRow(String name, boolean ok) {
        LinearLayout r = card();
        r.setOrientation(LinearLayout.HORIZONTAL);
        r.setGravity(Gravity.CENTER_VERTICAL);
        r.addView(tv(name, 15, TXT, false), new LinearLayout.LayoutParams(0, -2, 1f));
        r.addView(tv(ok ? "✔ مكتمل" : "⏳ غير مكتمل", 14, ok ? GRN : ORG, true));
        return r;
    }

    // ---------------------- السجل ----------------------
    private void tabHistory() {
        List<HistoryStore.Entry> all = history.all();
        if (all.isEmpty()) { empty("لا يوجد سجل فحوصات بعد."); return; }
        SimpleDateFormat f = new SimpleDateFormat("yyyy/MM/dd  hh:mm a", new Locale("ar"));
        for (HistoryStore.Entry e : all) {
            LinearLayout c = card();
            c.addView(tv(e.title.isEmpty() ? "سيارة" : e.title, 15, TXT, true));
            c.addView(tv(f.format(new Date(e.time)) + (e.cleared ? "   •  تم مسح الأعطال" : ""), 12, SUB, false));
            List<String> codes = new ArrayList<>(e.stored);
            for (String p : e.pending) if (!codes.contains(p)) codes.add(p);
            for (String p : e.permanent) if (!codes.contains(p)) codes.add(p);
            if (codes.isEmpty()) c.addView(tv("لا أعطال", 14, GRN, false));
            else {
                StringBuilder sb = new StringBuilder();
                for (String code : codes) sb.append(code).append(" — ").append(DtcDatabase.lookup(code).title).append("\n");
                c.addView(tv(sb.toString().trim(), 13, ORG, false));
            }
            content.addView(c);
        }
        Button clr = btn("حذف السجل", CARD2, v -> new AlertDialog.Builder(this, android.R.style.Theme_Material_Dialog_Alert)
                .setMessage("حذف جميع الفحوصات المحفوظة؟")
                .setPositiveButton("حذف", (d, w) -> { history.clear(); showTab(4); })
                .setNegativeButton("إلغاء", null).show());
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(-1, px(46));
        lp.topMargin = px(10);
        content.addView(clr, lp);
    }

    // ---------------------- المساعدة ----------------------
    private void showHelp() {
        alert("طريقة الاستخدام",
                "1) اشترِ قطعة OBD2 من نوع ELM327 (بلوتوث أو واي فاي) — متوفرة في محلات قطع الغيار والمتاجر الإلكترونية. يُفضّل الأنواع المعروفة مثل Vgate أو OBDLink.\n\n"
                        + "2) ركّبها في منفذ OBD2 تحت الطبلون جهة السائق.\n\n"
                        + "3) شغّل مفتاح السيارة على ON أو شغّل المحرك.\n\n"
                        + "4) بلوتوث: اقرن القطعة من إعدادات الهاتف (الرمز 1234 أو 0000) ثم اضغط «بلوتوث».\n"
                        + "   واي فاي: اتصل بشبكة القطعة ثم اضغط «واي فاي».\n\n"
                        + "5) يبدأ الفحص الشامل تلقائياً بعد الاتصال.\n\n"
                        + "زر «تجربة» يشغّل سيارة افتراضية لتجربة التطبيق بدون سيارة.\n\n"
                        + "ملاحظة: معرفة الموديل بالضبط تتطلب إنترنت (قاعدة بيانات أرقام الهياكل)، ويمكنك كتابته يدوياً.");
    }
}

package com.abady.carscan;

import android.annotation.SuppressLint;
import android.bluetooth.BluetoothDevice;
import android.bluetooth.BluetoothSocket;

import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.InetSocketAddress;
import java.net.Socket;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;
import java.util.Random;
import java.util.UUID;

/** وسيلة الاتصال بقطعة ELM327. */
public abstract class ObdLink {
    public abstract void connect() throws IOException;
    public abstract String send(String cmd, long timeoutMs) throws IOException;
    public abstract void close();
    public abstract String name();

    // ===================== قاعدة مشتركة للاتصال عبر Stream =====================
    public abstract static class StreamLink extends ObdLink {
        protected InputStream in;
        protected OutputStream out;

        @Override
        public synchronized String send(String cmd, long timeoutMs) throws IOException {
            if (in == null || out == null) throw new IOException("غير متصل");
            while (in.available() > 0) in.read();
            out.write((cmd + "\r").getBytes(StandardCharsets.US_ASCII));
            out.flush();
            StringBuilder sb = new StringBuilder();
            long end = System.currentTimeMillis() + timeoutMs;
            while (System.currentTimeMillis() < end) {
                if (in.available() > 0) {
                    int c = in.read();
                    if (c < 0) throw new IOException("انقطع الاتصال");
                    if (c == '>') break;
                    if (c != 0) sb.append((char) c);
                } else {
                    try { Thread.sleep(8); } catch (InterruptedException e) { throw new IOException("توقف"); }
                }
            }
            return sb.toString().trim();
        }
    }

    // ===================== بلوتوث =====================
    public static class Bluetooth extends StreamLink {
        private static final UUID SPP = UUID.fromString("00001101-0000-1000-8000-00805F9B34FB");
        private final BluetoothDevice dev;
        private BluetoothSocket sock;
        private final String label;

        public Bluetooth(BluetoothDevice dev, String label) { this.dev = dev; this.label = label; }

        @SuppressLint("MissingPermission")
        @Override
        public void connect() throws IOException {
            IOException last = null;
            // 1) اتصال غير آمن (أفضل مع القطع الصينية الرخيصة)
            try {
                sock = dev.createInsecureRfcommSocketToServiceRecord(SPP);
                sock.connect();
            } catch (IOException e) {
                last = e;
                closeQuiet();
                // 2) اتصال آمن
                try {
                    sock = dev.createRfcommSocketToServiceRecord(SPP);
                    sock.connect();
                    last = null;
                } catch (IOException e2) {
                    last = e2;
                    closeQuiet();
                    // 3) طريقة القناة 1 المباشرة
                    try {
                        sock = (BluetoothSocket) dev.getClass().getMethod("createRfcommSocket", int.class).invoke(dev, 1);
                        sock.connect();
                        last = null;
                    } catch (Exception e3) {
                        closeQuiet();
                    }
                }
            }
            if (last != null || sock == null) throw new IOException("تعذّر الاتصال بقطعة البلوتوث. تأكد أنها موصولة بالسيارة والإشعال يعمل.");
            in = sock.getInputStream();
            out = sock.getOutputStream();
        }

        private void closeQuiet() {
            try { if (sock != null) sock.close(); } catch (Exception ignored) {}
            sock = null;
        }

        @Override public void close() { closeQuiet(); in = null; out = null; }
        @Override public String name() { return "بلوتوث • " + label; }
    }

    // ===================== واي فاي =====================
    public static class Wifi extends StreamLink {
        private final String host;
        private final int port;
        private Socket sock;

        public Wifi(String host, int port) { this.host = host; this.port = port; }

        @Override
        public void connect() throws IOException {
            sock = new Socket();
            sock.connect(new InetSocketAddress(host, port), 6000);
            sock.setTcpNoDelay(true);
            in = sock.getInputStream();
            out = sock.getOutputStream();
        }

        @Override public void close() { try { if (sock != null) sock.close(); } catch (Exception ignored) {} in = null; out = null; }
        @Override public String name() { return "واي فاي • " + host + ":" + port; }
    }

    // ===================== وضع التجربة (سيارة افتراضية) =====================
    public static class Demo extends ObdLink {
        private final Random rnd = new Random();
        private final List<String> stored = new ArrayList<>();
        private final List<String> pending = new ArrayList<>();
        private final long start = System.currentTimeMillis();
        private boolean cleared = false;

        public Demo() {
            stored.add("P0171");
            stored.add("P0420");
            pending.add("P0302");
        }

        @Override public void connect() {}
        @Override public void close() {}
        @Override public String name() { return "وضع التجربة (سيارة افتراضية)"; }

        private static String hx(int v) { return String.format(Locale.ROOT, "%02X", Math.max(0, Math.min(255, v))); }

        private String dtcResp(String head, List<String> codes) {
            StringBuilder sb = new StringBuilder(head).append(hx(codes.size()));
            for (String c : codes) {
                int t = "PCBU".indexOf(c.charAt(0));
                int a = (t << 6) | ((c.charAt(1) - '0') << 4) | Integer.parseInt(c.substring(2, 3), 16);
                sb.append(hx(a)).append(c.substring(3, 5));
            }
            return sb.toString();
        }

        @Override
        public String send(String cmd, long timeoutMs) {
            try { Thread.sleep(25 + rnd.nextInt(40)); } catch (InterruptedException ignored) {}
            String c = cmd.toUpperCase(Locale.ROOT).replace(" ", "");
            if (c.equals("ATZ")) return "ELM327 v1.5";
            if (c.equals("ATRV")) return "14.1V";
            if (c.equals("ATDPN")) return "A6";
            if (c.equals("ATDP")) return "AUTO, ISO 15765-4 (CAN 11/500)";
            if (c.startsWith("AT")) return "OK";
            if (c.equals("0902")) {
                String vin = "4T1BF1FK5CU123456";
                StringBuilder sb = new StringBuilder("490201");
                for (char ch : vin.toCharArray()) sb.append(hx(ch));
                return sb.toString();
            }
            if (c.equals("03")) return dtcResp("43", stored);
            if (c.equals("07")) return dtcResp("47", pending);
            if (c.equals("0A")) return cleared ? "4A00" : "4A010171";
            if (c.equals("04")) { stored.clear(); pending.clear(); cleared = true; return "44"; }
            if (c.equals("0101")) {
                int a = (stored.isEmpty() ? 0 : 0x80) | stored.size();
                return "4101" + hx(a) + "07" + "65" + (cleared ? "65" : "04");
            }
            if (c.equals("0100")) return "4100BE3FA813";
            if (c.length() == 4 && c.startsWith("01")) {
                String pid = c.substring(2);
                int secs = (int) ((System.currentTimeMillis() - start) / 1000);
                switch (pid) {
                    case "0C": { int rpm = 740 + rnd.nextInt(60); int v = rpm * 4; return "410C" + hx(v >> 8) + hx(v & 255); }
                    case "0D": return "410D00";
                    case "05": return "4105" + hx(92 + 40 + rnd.nextInt(2));
                    case "42": { int v = 14100 + rnd.nextInt(150); return "4142" + hx(v >> 8) + hx(v & 255); }
                    case "04": return "4104" + hx(70 + rnd.nextInt(8));
                    case "11": return "4111" + hx(38 + rnd.nextInt(3));
                    case "0F": return "410F" + hx(40 + 38 + rnd.nextInt(3));
                    case "10": { int v = 320 + rnd.nextInt(30); return "4110" + hx(v >> 8) + hx(v & 255); }
                    case "0B": return "410B" + hx(32 + rnd.nextInt(4));
                    case "06": return "4106" + hx(cleared ? 128 + rnd.nextInt(4) : 136 + rnd.nextInt(5));
                    case "07": return "4107" + hx(cleared ? 129 : 144);
                    case "0E": return "410E" + hx(2 * (10 + 64) + rnd.nextInt(6));
                    case "2F": return "412F" + hx(118);
                    case "5C": return "415C" + hx(95 + 40);
                    case "46": return "4146" + hx(35 + 40);
                    case "33": return "413365";
                    case "1F": return "411F" + hx(secs >> 8) + hx(secs & 255);
                    case "21": return "41210000";
                    case "31": return cleared ? "41310000" : "413104B0";
                    default: return "NO DATA";
                }
            }
            return "?";
        }
    }
}

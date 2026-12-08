package com.abady.carscan;

import android.content.Context;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.LinearGradient;
import android.graphics.Paint;
import android.graphics.Path;
import android.graphics.RadialGradient;
import android.graphics.RectF;
import android.graphics.Shader;
import android.view.View;

/** رسم السيارة حسب نوع الهيكل ولونها. */
public class CarView extends View {
    private String body = "sedan";
    private int color = 0xFF2EC4B6;
    private boolean connected = false;
    private final Paint p = new Paint(Paint.ANTI_ALIAS_FLAG);

    public static final int[] COLORS = {0xFF2EC4B6, 0xFFE8EEF2, 0xFF1D1D1F, 0xFFC0C6CC, 0xFFB5172B, 0xFF1F4E9C, 0xFFD9A441, 0xFF5B6B3A, 0xFF7A4B2A};

    public CarView(Context c) { super(c); }

    public void setBody(String b) { body = b == null ? "sedan" : b; invalidate(); }
    public void setColor(int c) { color = c; invalidate(); }
    public int getColor() { return color; }
    public void setConnected(boolean c) { connected = c; invalidate(); }

    @Override
    protected void onMeasure(int w, int h) {
        int width = MeasureSpec.getSize(w);
        setMeasuredDimension(width, (int) (width * 0.46f));
    }

    private float[][] shape() {
        switch (body) {
            case "suv": return new float[][]{{0.03f, 0.74f}, {0.03f, 0.42f}, {0.07f, 0.25f}, {0.66f, 0.22f}, {0.78f, 0.41f}, {0.95f, 0.46f}, {0.97f, 0.56f}, {0.97f, 0.74f}};
            case "pickup": return new float[][]{{0.03f, 0.74f}, {0.03f, 0.46f}, {0.45f, 0.46f}, {0.47f, 0.25f}, {0.66f, 0.24f}, {0.76f, 0.43f}, {0.95f, 0.47f}, {0.97f, 0.57f}, {0.97f, 0.74f}};
            case "hatch": return new float[][]{{0.05f, 0.74f}, {0.05f, 0.43f}, {0.14f, 0.26f}, {0.58f, 0.25f}, {0.72f, 0.44f}, {0.93f, 0.49f}, {0.96f, 0.58f}, {0.96f, 0.74f}};
            case "van": return new float[][]{{0.03f, 0.74f}, {0.03f, 0.22f}, {0.70f, 0.20f}, {0.85f, 0.42f}, {0.96f, 0.48f}, {0.97f, 0.74f}};
            default: return new float[][]{{0.04f, 0.72f}, {0.03f, 0.55f}, {0.12f, 0.48f}, {0.27f, 0.46f}, {0.37f, 0.28f}, {0.60f, 0.27f}, {0.72f, 0.45f}, {0.92f, 0.50f}, {0.97f, 0.58f}, {0.97f, 0.72f}};
        }
    }

    private float[][] windows() {
        switch (body) {
            case "suv": return new float[][]{{0.09f, 0.28f}, {0.64f, 0.26f}, {0.74f, 0.42f}, {0.07f, 0.43f}};
            case "pickup": return new float[][]{{0.49f, 0.28f}, {0.65f, 0.27f}, {0.73f, 0.44f}, {0.48f, 0.45f}};
            case "hatch": return new float[][]{{0.15f, 0.29f}, {0.57f, 0.28f}, {0.68f, 0.44f}, {0.12f, 0.44f}};
            case "van": return new float[][]{{0.06f, 0.26f}, {0.69f, 0.25f}, {0.81f, 0.42f}, {0.06f, 0.42f}};
            default: return new float[][]{{0.385f, 0.31f}, {0.59f, 0.30f}, {0.69f, 0.455f}, {0.30f, 0.465f}};
        }
    }

    private float[] wheels() {
        switch (body) {
            case "suv": return new float[]{0.21f, 0.79f};
            case "pickup": return new float[]{0.20f, 0.80f};
            case "van": return new float[]{0.20f, 0.82f};
            default: return new float[]{0.22f, 0.79f};
        }
    }

    private static int shade(int c, float f) {
        int r = (int) Math.min(255, Color.red(c) * f), g = (int) Math.min(255, Color.green(c) * f), b = (int) Math.min(255, Color.blue(c) * f);
        return Color.rgb(r, g, b);
    }

    @Override
    protected void onDraw(Canvas cv) {
        float w = getWidth(), h = getHeight();
        float wheelY = 0.74f * h, r = 0.14f * h;

        // هالة الاتصال
        p.setShader(new RadialGradient(w / 2, h * 0.55f, w * 0.55f,
                connected ? 0x552EC4B6 : 0x22FFFFFF, 0x00000000, Shader.TileMode.CLAMP));
        cv.drawRect(0, 0, w, h, p);
        p.setShader(null);

        // الظل
        p.setColor(0x66000000);
        cv.drawOval(new RectF(w * 0.06f, wheelY + r * 0.85f, w * 0.94f, wheelY + r * 1.25f), p);

        // الهيكل
        Path body = new Path();
        float[][] s = shape();
        body.moveTo(s[0][0] * w, s[0][1] * h);
        for (int i = 1; i < s.length; i++) body.lineTo(s[i][0] * w, s[i][1] * h);
        body.close();
        p.setShader(new LinearGradient(0, 0.2f * h, 0, 0.8f * h, shade(color, 1.25f), shade(color, 0.6f), Shader.TileMode.CLAMP));
        p.setStyle(Paint.Style.FILL);
        p.setPathEffect(new android.graphics.CornerPathEffect(w * 0.03f));
        cv.drawPath(body, p);
        p.setShader(null);

        // خط جانبي
        p.setColor(0x33FFFFFF);
        p.setStrokeWidth(h * 0.012f);
        p.setStyle(Paint.Style.STROKE);
        cv.drawLine(w * 0.08f, h * 0.56f, w * 0.92f, h * 0.56f, p);
        p.setStyle(Paint.Style.FILL);

        // النوافذ
        Path win = new Path();
        float[][] q = windows();
        win.moveTo(q[0][0] * w, q[0][1] * h);
        for (int i = 1; i < q.length; i++) win.lineTo(q[i][0] * w, q[i][1] * h);
        win.close();
        p.setShader(new LinearGradient(0, q[0][1] * h, 0, q[3][1] * h, 0xFF9CC9E8, 0xFF2B4157, Shader.TileMode.CLAMP));
        cv.drawPath(win, p);
        p.setShader(null);
        p.setPathEffect(null);
        // العمود الأوسط
        p.setColor(shade(color, 0.5f));
        float midX = (q[0][0] + q[1][0]) / 2f * w;
        cv.drawRect(midX - w * 0.008f, Math.min(q[0][1], q[1][1]) * h, midX + w * 0.008f, Math.max(q[2][1], q[3][1]) * h, p);

        // الأضواء
        p.setColor(0xFFFFE08A);
        cv.drawRoundRect(new RectF(w * 0.915f, h * 0.52f, w * 0.97f, h * 0.575f), 6, 6, p);
        p.setColor(0xFFE63946);
        cv.drawRoundRect(new RectF(s[0][0] * w - 1, h * 0.50f, s[0][0] * w + w * 0.03f, h * 0.58f), 4, 4, p);

        // الكفرات
        for (float x : wheels()) {
            float cx = x * w;
            p.setColor(0xFF0B0F14);
            cv.drawCircle(cx, wheelY, r * 1.12f, p);
            p.setColor(0xFF1A1A1A);
            cv.drawCircle(cx, wheelY, r, p);
            p.setShader(new RadialGradient(cx, wheelY, r * 0.62f, 0xFFE0E4E8, 0xFF7D8790, Shader.TileMode.CLAMP));
            cv.drawCircle(cx, wheelY, r * 0.62f, p);
            p.setShader(null);
            p.setColor(0xFF3A3F45);
            for (int k = 0; k < 5; k++) {
                double ang = Math.toRadians(k * 72);
                cv.drawCircle(cx + (float) Math.cos(ang) * r * 0.36f, wheelY + (float) Math.sin(ang) * r * 0.36f, r * 0.09f, p);
            }
            p.setColor(0xFF2A2F35);
            cv.drawCircle(cx, wheelY, r * 0.14f, p);
        }
    }

}

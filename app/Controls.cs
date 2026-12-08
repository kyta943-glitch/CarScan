using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace AbadyPro
{
    static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(7, 18, 40);
        public static readonly Color Bg2 = Color.FromArgb(9, 30, 66);
        public static readonly Color Card = Color.FromArgb(13, 32, 64);
        public static readonly Color Card2 = Color.FromArgb(20, 46, 88);
        public static readonly Color Border = Color.FromArgb(30, 72, 130);
        public static readonly Color Accent = Color.FromArgb(46, 168, 255);
        public static readonly Color Text = Color.White;
        public static readonly Color Sub = Color.FromArgb(170, 192, 220);
        public static readonly Color Green = Color.FromArgb(43, 209, 90);
        public static readonly Color Orange = Color.FromArgb(255, 176, 32);
        public static readonly Color Red = Color.FromArgb(255, 77, 94);
        public static readonly Color Purple = Color.FromArgb(155, 77, 255);

        public static Font F(float size, bool bold = false) { return new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular); }
        public static Font Icon(float size) { return new Font("Segoe MDL2 Assets", size); }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d <= 1) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        public static void DrawText(Graphics g, string s, Font f, Color c, Rectangle r, bool center = false, bool vcenter = true)
        {
            var flags = TextFormatFlags.RightToLeft | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;
            flags |= center ? TextFormatFlags.HorizontalCenter : TextFormatFlags.Right;
            if (vcenter) flags |= TextFormatFlags.VerticalCenter;
            TextRenderer.DrawText(g, s, f, r, c, flags);
        }

        public static Color ScoreColor(int s) { return s < 0 ? Color.FromArgb(91, 112, 140) : s >= 90 ? Green : s >= 75 ? Color.FromArgb(139, 214, 46) : s >= 55 ? Orange : Red; }
        public static Color SevColor(int sev) { return sev >= 3 ? Red : sev == 2 ? Orange : Accent; }
    }

    /// بطاقة مستديرة الحواف.
    class Card : Panel
    {
        public Color Fill = Theme.Card;
        public Color Stroke = Theme.Border;
        public int Radius = 14;

        public Card()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Theme.Bg;
            Padding = new Padding(16, 12, 16, 12);
            RightToLeft = RightToLeft.Yes;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Theme.Smooth(e.Graphics);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = Theme.Round(r, Radius))
            using (var b = new SolidBrush(Fill))
            using (var p = new Pen(Stroke, 1.2f))
            {
                e.Graphics.FillPath(b, path);
                e.Graphics.DrawPath(p, path);
            }
        }
    }

    /// زر مستدير مرسوم.
    class RoundButton : Control
    {
        public Color Fill = Theme.Accent, Fill2 = Color.Empty, TextColor = Color.White;
        public string Glyph;
        bool hover, down;

        public RoundButton(string text, Color fill)
        {
            Text = text;
            Fill = fill;
            DoubleBuffered = true;
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.Transparent;
            Font = Theme.F(10.5f, true);
            Cursor = Cursors.Hand;
            Size = new Size(140, 38);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        static Color Shade(Color c, float f) { return Color.FromArgb(c.A, Math.Min(255, (int)(c.R * f)), Math.Min(255, (int)(c.G * f)), Math.Min(255, (int)(c.B * f))); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            float k = !Enabled ? 0.45f : down ? 0.8f : hover ? 1.15f : 1f;
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color c2 = Fill2.IsEmpty ? Shade(Fill, 0.75f) : Fill2;
            using (var path = Theme.Round(r, Math.Min(10, Height / 2f)))
            using (var b = new LinearGradientBrush(new RectangleF(0, 0, Width, Height + 1), Shade(Fill, k), Shade(c2, k), LinearGradientMode.Vertical))
                g.FillPath(b, path);
            var rect = new Rectangle(8, 0, Width - 16, Height);
            if (!string.IsNullOrEmpty(Glyph))
            {
                using (var f = Theme.Icon(Font.Size + 1))
                {
                    var gs = TextRenderer.MeasureText(Glyph, f);
                    var ts = TextRenderer.MeasureText(Text, Font);
                    int total = gs.Width + ts.Width;
                    int x = (Width + total) / 2 - gs.Width;
                    TextRenderer.DrawText(g, Glyph, f, new Rectangle(x, 0, gs.Width, Height), TextColor, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
                    TextRenderer.DrawText(g, Text, Font, new Rectangle(x - ts.Width - 2, 0, ts.Width + 4, Height), Enabled ? TextColor : Color.FromArgb(180, TextColor), TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.RightToLeft);
                }
            }
            else Theme.DrawText(g, Text, Font, Enabled ? TextColor : Color.FromArgb(180, TextColor), rect, true);
        }
    }

    /// زر القائمة الجانبية.
    class NavButton : Control
    {
        public string Glyph;
        public bool Selected;
        bool hover;

        public NavButton(string text, string glyph)
        {
            Text = text;
            Glyph = glyph;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Bg;
            Font = Theme.F(11.5f, true);
            Cursor = Cursors.Hand;
            Height = 56;
            Dock = DockStyle.Top;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            var r = new RectangleF(6, 5, Width - 12, Height - 10);
            using (var path = Theme.Round(r, 12))
            {
                if (Selected)
                {
                    using (var b = new LinearGradientBrush(r, Color.FromArgb(46, 140, 255), Color.FromArgb(18, 70, 190), LinearGradientMode.Vertical)) g.FillPath(b, path);
                    using (var p = new Pen(Color.FromArgb(120, 200, 255), 1.5f)) g.DrawPath(p, path);
                }
                else
                {
                    using (var b = new SolidBrush(hover ? Theme.Card2 : Theme.Card)) g.FillPath(b, path);
                    using (var p = new Pen(Theme.Border, 1f)) g.DrawPath(p, path);
                }
            }
            using (var f = Theme.Icon(17))
                TextRenderer.DrawText(g, Glyph, f, new Rectangle(Width - 58, 0, 40, Height), Selected ? Color.White : Theme.Accent, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            Theme.DrawText(g, Text, Font, Color.White, new Rectangle(14, 0, Width - 76, Height));
        }
    }

    /// مربع أداة ملون (مثل الواجهة).
    class Tile : Control
    {
        public Color C1, C2;
        public string Glyph, Line1, Line2;
        bool hover;

        public Tile(string glyph, string l1, string l2, Color c1, Color c2)
        {
            Glyph = glyph; Line1 = l1; Line2 = l2; C1 = c1; C2 = c2;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
            Dock = DockStyle.Fill;
            Margin = new Padding(6);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            var r = new RectangleF(1, 1, Width - 3, Height - 3);
            using (var path = Theme.Round(r, 14))
            {
                using (var b = new LinearGradientBrush(r, C1, C2, 60f)) g.FillPath(b, path);
                using (var hl = new LinearGradientBrush(r, Color.FromArgb(hover ? 70 : 40, Color.White), Color.FromArgb(0, Color.White), LinearGradientMode.Vertical)) g.FillPath(hl, path);
                using (var p = new Pen(Color.FromArgb(hover ? 200 : 90, Color.White), hover ? 2f : 1f)) g.DrawPath(p, path);
            }
            int iconH = (int)(Height * 0.42f);
            using (var f = Theme.Icon(Math.Max(16, Height * 0.2f)))
                TextRenderer.DrawText(g, Glyph, f, new Rectangle(0, (int)(Height * 0.08f), Width, iconH), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            using (var f1 = Theme.F(Math.Max(10, Math.Min(13, Height * 0.11f)), true))
            {
                Theme.DrawText(g, Line1, f1, Color.White, new Rectangle(4, (int)(Height * 0.50f), Width - 8, (int)(Height * 0.22f)), true);
                Theme.DrawText(g, Line2, f1, Color.White, new Rectangle(4, (int)(Height * 0.70f), Width - 8, (int)(Height * 0.22f)), true);
            }
        }
    }

    /// مؤشر دائري للنسبة المئوية.
    class Gauge : Control
    {
        int value;
        public Color Tint = Theme.Accent;
        public string Label;

        public Gauge(string label, Color color)
        {
            Label = label; Tint = color;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Card;
            Dock = DockStyle.Fill;
        }

        public int Value { get { return value; } set { this.value = Math.Max(0, Math.Min(100, value)); Invalidate(); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            int labelH = 24;
            float size = Math.Min(Width, Height - labelH) - 10;
            if (size < 20) return;
            float x = (Width - size) / 2, y = 4;
            float sw = Math.Max(6, size * 0.09f);
            var rect = new RectangleF(x + sw / 2, y + sw / 2, size - sw, size - sw);
            using (var p = new Pen(Color.FromArgb(28, 52, 88), sw)) g.DrawArc(p, rect, 0, 360);
            Color c = value >= 90 ? Theme.Red : value >= 75 ? Theme.Orange : Tint;
            using (var p = new Pen(c, sw) { StartCap = LineCap.Round, EndCap = LineCap.Round }) if (value > 0) g.DrawArc(p, rect, -90, 3.6f * value);
            using (var f = Theme.F(Math.Max(10, size * 0.18f), true))
                TextRenderer.DrawText(g, value + "%", f, new Rectangle((int)x, (int)y, (int)size, (int)size), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            using (var f = Theme.F(10.5f))
                TextRenderer.DrawText(g, Label, f, new Rectangle(0, Height - labelH, Width, labelH), Theme.Sub, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    /// حلقة درجة صحة الجهاز.
    class ScoreRing : Control
    {
        int score = -1;
        public bool Busy;
        float spin;
        readonly Timer timer = new Timer { Interval = 40 };

        public ScoreRing()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Card;
            timer.Tick += (s, e) => { spin = (spin + 9) % 360; Invalidate(); };
        }

        public int Score { get { return score; } set { score = value; Invalidate(); } }
        public void SetBusy(bool b) { Busy = b; timer.Enabled = b; Invalidate(); }

        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            float s = Math.Min(Width, Height) - 4, x = (Width - s) / 2, y = (Height - s) / 2;
            Color c = Busy ? Theme.Accent : Theme.ScoreColor(score);
            using (var glow = new GraphicsPath())
            {
                glow.AddEllipse(x, y, s, s);
                using (var pb = new PathGradientBrush(glow) { CenterColor = Color.FromArgb(90, c), SurroundColors = new[] { Color.FromArgb(0, c) } })
                    g.FillEllipse(pb, x, y, s, s);
            }
            float sw = s * 0.07f;
            var r = new RectangleF(x + s * 0.1f, y + s * 0.1f, s * 0.8f, s * 0.8f);
            using (var p = new Pen(Color.FromArgb(24, 50, 82), sw)) g.DrawEllipse(p, r);
            using (var p = new Pen(c, sw) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                if (Busy) g.DrawArc(p, r, spin, 90);
                else if (score >= 0) g.DrawArc(p, r, -90, 3.6f * score);
            }
            var inner = new RectangleF(x + s * 0.24f, y + s * 0.24f, s * 0.52f, s * 0.52f);
            if (!Busy && score >= 90)
            {
                using (var b = new LinearGradientBrush(inner, Color.FromArgb(90, 235, 120), Color.FromArgb(20, 150, 60), LinearGradientMode.Vertical)) g.FillEllipse(b, inner);
                using (var p = new Pen(Color.White, s * 0.06f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(p, new[] { new PointF(inner.X + inner.Width * 0.25f, inner.Y + inner.Height * 0.52f), new PointF(inner.X + inner.Width * 0.43f, inner.Y + inner.Height * 0.70f), new PointF(inner.X + inner.Width * 0.76f, inner.Y + inner.Height * 0.32f) });
            }
            else
            {
                string t = Busy ? "…" : score < 0 ? "؟" : score.ToString();
                using (var f = Theme.F(Math.Max(10, s * 0.2f), true))
                    TextRenderer.DrawText(g, t, f, Rectangle.Round(new RectangleF(x, y - s * 0.04f, s, s)), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                if (!Busy && score >= 0)
                    using (var f = Theme.F(Math.Max(8, s * 0.07f)))
                        TextRenderer.DrawText(g, "من 100", f, Rectangle.Round(new RectangleF(x, y + s * 0.18f, s, s * 0.6f)), Theme.Sub, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    /// شعار الدرع.
    class ShieldLogo : Control
    {
        public ShieldLogo()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Bg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            float w = Width, h = Height;
            using (var s = new GraphicsPath())
            {
                s.AddLine(w * .5f, h * .03f, w * .94f, h * .18f);
                s.AddBezier(w * .94f, h * .18f, w * .94f, h * .62f, w * .75f, h * .85f, w * .5f, h * .97f);
                s.AddBezier(w * .5f, h * .97f, w * .25f, h * .85f, w * .06f, h * .62f, w * .06f, h * .18f);
                s.CloseFigure();
                using (var b = new LinearGradientBrush(new RectangleF(0, 0, w, h), Color.FromArgb(46, 168, 255), Color.FromArgb(11, 60, 140), LinearGradientMode.Vertical)) g.FillPath(b, s);
                using (var p = new Pen(Color.FromArgb(127, 211, 255), w * .04f)) g.DrawPath(p, s);
            }
            using (var b = new SolidBrush(Color.FromArgb(230, 244, 255)))
            {
                using (var r = Theme.Round(new RectangleF(w * .27f, h * .30f, w * .46f, h * .28f), w * .03f)) g.FillPath(b, r);
                using (var r = Theme.Round(new RectangleF(w * .2f, h * .60f, w * .6f, h * .05f), w * .02f)) g.FillPath(b, r);
            }
            using (var b = new SolidBrush(Color.FromArgb(11, 60, 140))) g.FillRectangle(b, w * .31f, h * .34f, w * .38f, h * .2f);
            using (var b = new SolidBrush(Theme.Green)) g.FillEllipse(b, w * .57f, h * .55f, w * .26f, w * .26f);
            using (var p = new Pen(Color.White, w * .04f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLines(p, new[] { new PointF(w * .64f, h * .66f), new PointF(w * .69f, h * .71f), new PointF(w * .77f, h * .61f) });
        }
    }

    /// رسم الكمبيوتر واللابتوب في بطاقة الترحيب.
    class PcArt : Control
    {
        public PcArt()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Card;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            float h = Height, w = Math.Min(Width, h * 2.3f), ox = (Width - w) / 2;
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(ox, h * .1f, w, h * .9f);
                using (var pb = new PathGradientBrush(gp) { CenterColor = Color.FromArgb(110, 46, 140, 255), SurroundColors = new[] { Color.FromArgb(0, 46, 140, 255) } })
                    g.FillEllipse(pb, ox, h * .1f, w, h * .9f);
            }
            Func<float, float> X = f => ox + w * f;
            // البرج
            using (var b = new LinearGradientBrush(new RectangleF(X(.66f), 0, w * .15f, h), Color.FromArgb(36, 44, 60), Color.FromArgb(10, 14, 22), LinearGradientMode.Horizontal))
            using (var r = Theme.Round(new RectangleF(X(.66f), h * .08f, w * .15f, h * .80f), 6)) g.FillPath(b, r);
            using (var b = new SolidBrush(Theme.Accent)) g.FillRectangle(b, X(.79f), h * .16f, w * .006f, h * .62f);
            using (var b = new SolidBrush(Color.FromArgb(30, 60, 110))) g.FillEllipse(b, X(.70f), h * .62f, w * .07f, w * .07f);
            // الشاشة
            using (var b = new SolidBrush(Color.FromArgb(14, 20, 32)))
            using (var r = Theme.Round(new RectangleF(X(.34f), h * .04f, w * .34f, h * .62f), 6)) g.FillPath(b, r);
            var scr = new RectangleF(X(.355f), h * .08f, w * .31f, h * .54f);
            using (var b = new LinearGradientBrush(scr, Color.FromArgb(46, 140, 255), Color.FromArgb(10, 40, 120), LinearGradientMode.Vertical)) g.FillRectangle(b, scr);
            float lx = X(.475f), ly = h * .22f, ls = w * .035f, gap = w * .004f;
            using (var b = new SolidBrush(Color.FromArgb(200, 230, 255)))
            {
                g.FillRectangle(b, lx, ly, ls, ls); g.FillRectangle(b, lx + ls + gap, ly, ls, ls);
                g.FillRectangle(b, lx, ly + ls + gap, ls, ls); g.FillRectangle(b, lx + ls + gap, ly + ls + gap, ls, ls);
            }
            using (var b = new SolidBrush(Color.FromArgb(26, 34, 48)))
            {
                g.FillRectangle(b, X(.49f), h * .66f, w * .04f, h * .12f);
                g.FillRectangle(b, X(.44f), h * .78f, w * .14f, h * .04f);
            }
            // اللابتوب
            using (var b = new SolidBrush(Color.FromArgb(22, 30, 44)))
            using (var r = Theme.Round(new RectangleF(X(.06f), h * .28f, w * .31f, h * .5f), 6)) g.FillPath(b, r);
            var ls2 = new RectangleF(X(.075f), h * .315f, w * .28f, h * .43f);
            using (var b = new LinearGradientBrush(ls2, Color.FromArgb(70, 110, 255), Color.FromArgb(25, 25, 140), LinearGradientMode.ForwardDiagonal)) g.FillRectangle(b, ls2);
            using (var b = new SolidBrush(Color.FromArgb(160, 172, 190)))
                g.FillPolygon(b, new[] { new PointF(X(.04f), h * .80f), new PointF(X(.39f), h * .80f), new PointF(X(.43f), h * .9f), new PointF(X(0f), h * .9f) });
        }
    }

    /// عنوان + قيمة بسطر واحد.
    class InfoLine : Control
    {
        public string Key, Val;
        public Color ValColor = Color.White;
        public string Glyph;

        public InfoLine(string k, string v, Color c, string glyph = null)
        {
            Key = k; Val = v; ValColor = c; Glyph = glyph;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Card;
            Height = 30;
            Dock = DockStyle.Top;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int ox = 0;
            if (Glyph != null)
            {
                using (var f = Theme.Icon(11)) TextRenderer.DrawText(g, Glyph, f, new Rectangle(Width - 22, 0, 22, Height), ValColor, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
                ox = 26;
            }
            using (var f = Theme.F(10.5f)) Theme.DrawText(g, Key, f, Theme.Sub, new Rectangle(0, 0, Width - ox, Height));
            using (var f = Theme.F(10.5f, true))
                TextRenderer.DrawText(g, Val, f, new Rectangle(0, 0, Width / 2, Height), ValColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.RightToLeft | TextFormatFlags.EndEllipsis);
        }
    }

    static class UI
    {
        public static Label Lbl(string text, float size, Color color, bool bold = false, Color? back = null)
        {
            return new Label
            {
                Text = text,
                Font = Theme.F(size, bold),
                ForeColor = color,
                BackColor = back ?? Theme.Card,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                RightToLeft = RightToLeft.Yes,
                Dock = DockStyle.Top,
                UseMnemonic = false
            };
        }

        public static Label Wrap(string text, float size, Color color, Color back, int width, bool bold = false)
        {
            var l = Lbl(text, size, color, bold, back);
            l.TextAlign = ContentAlignment.TopRight;
            using (var g = Graphics.FromHwnd(IntPtr.Zero))
            {
                var sz = TextRenderer.MeasureText(g, text, l.Font, new Size(Math.Max(100, width), 2000), TextFormatFlags.WordBreak | TextFormatFlags.RightToLeft);
                l.Height = sz.Height + 6;
            }
            return l;
        }

        public static Control Spacer(int h, Color back) { return new Panel { Height = h, Dock = DockStyle.Top, BackColor = back }; }

        public static ListView List(params string[] cols)
        {
            var lv = new ListView
            {
                View = View.Details,
                FullRowSelect = true,
                GridLines = false,
                HideSelection = false,
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true,
                BackColor = Theme.Card,
                ForeColor = Color.White,
                BorderStyle = BorderStyle.None,
                Font = Theme.F(10.5f),
                Dock = DockStyle.Fill
            };
            foreach (var c in cols) lv.Columns.Add(c, 150);
            return lv;
        }
    }
}

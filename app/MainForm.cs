using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AbadyPro
{
    /// عمود تمرير عمودي يضبط عرض العناصر تلقائياً.
    class Column : FlowLayoutPanel
    {
        public Column()
        {
            FlowDirection = FlowDirection.TopDown;
            WrapContents = false;
            AutoScroll = true;
            RightToLeft = RightToLeft.Yes;
            BackColor = Theme.Bg;
            Padding = new Padding(18, 14, 18, 18);
            Dock = DockStyle.Fill;
            DoubleBuffered = true;
        }

        void Fit()
        {
            int w = ClientSize.Width - Padding.Horizontal - (VerticalScroll.Visible ? 2 : 0);
            foreach (Control c in Controls) c.Width = Math.Max(200, w);
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); Fit(); }
        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            e.Control.Margin = new Padding(0, 0, 0, 12);
            Fit();
        }
    }

    /// خلية مواصفات (أيقونة + عنوان + قيمة).
    class SpecCell : Control
    {
        public string Glyph, Title, Val;
        public SpecCell(string glyph, string title, string val)
        {
            Glyph = glyph; Title = title; Val = val;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Card;
            Dock = DockStyle.Fill;
            Margin = new Padding(2);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Smooth(g);
            using (var p = new Pen(Theme.Border)) g.DrawLine(p, 0, 10, 0, Height - 10);
            using (var f = Theme.Icon(20)) TextRenderer.DrawText(g, Glyph, f, new Rectangle(0, 2, Width, 34), Theme.Accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            using (var f = Theme.F(10.5f, true)) TextRenderer.DrawText(g, Title, f, new Rectangle(0, 36, Width, 22), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.RightToLeft);
            using (var f = Theme.F(10f)) TextRenderer.DrawText(g, Val, f, new Rectangle(2, 58, Width - 4, Height - 60), Theme.Sub, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
        }
    }

    partial class MainForm : Form
    {
        public PcInfo Info;
        public Report Rep;
        bool scanning;
        string scanStep = "";
        int page = -1;

        readonly Panel host = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Bg };
        readonly List<NavButton> navs = new List<NavButton>();
        readonly Label statusLbl;
        readonly Timer liveTimer = new Timer { Interval = 2500 };
        bool liveBusy;
        Gauge gCpu, gRam, gDisk;
        ScoreRing ring;
        Label verdictLbl, lastLbl;
        RoundButton scanBtn;

        static readonly string[][] Pages =
        {
            new[] { "الرئيسية", "" },
            new[] { "إدارة الملفات", "" },
            new[] { "تنظيف النظام", "" },
            new[] { "إصلاح المشاكل", "" },
            new[] { "إلغاء البرامج", "" },
            new[] { "حماية الجهاز", "" },
            new[] { "أدوات متقدمة", "" },
            new[] { "التقارير", "" },
        };

        public MainForm()
        {
            Text = "ABADYPRO — مدير الكمبيوتر الشامل";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            BackColor = Theme.Bg;
            ForeColor = Color.White;
            Font = Theme.F(10f);
            RightToLeft = RightToLeft.Yes;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1320, 860);
            MinimumSize = new Size(1080, 700);
            DoubleBuffered = true;

            // الشريط العلوي
            var top = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Theme.Bg2 };
            var links = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 420, FlowDirection = FlowDirection.LeftToRight, BackColor = Theme.Bg2, Padding = new Padding(10, 6, 0, 0), RightToLeft = RightToLeft.No };
            links.Controls.Add(TopLink("المساعدة", "", ShowHelp));
            links.Controls.Add(TopLink("معلومات", "", ShowAbout));
            links.Controls.Add(TopLink("الإعدادات", "", ShowSettings));
            top.Controls.Add(links);
            var hello = UI.Lbl("مرحباً " + Environment.UserName + " — جهازك في أيدٍ أمينة", 11, Theme.Sub, false, Theme.Bg2);
            hello.Dock = DockStyle.Fill;
            hello.Padding = new Padding(0, 0, 16, 0);
            top.Controls.Add(hello);
            hello.BringToFront();

            // شريط الحالة
            var status = new Panel { Dock = DockStyle.Bottom, Height = 34, BackColor = Theme.Bg2 };
            statusLbl = UI.Lbl("●  جاهز للاستخدام", 10.5f, Theme.Green, false, Theme.Bg2);
            statusLbl.Dock = DockStyle.Fill;
            statusLbl.Padding = new Padding(0, 0, 16, 0);
            var ver = UI.Lbl("★  إصدار " + Program.Version, 10.5f, Theme.Accent, false, Theme.Bg2);
            ver.Dock = DockStyle.Left;
            ver.Width = 160;
            ver.TextAlign = ContentAlignment.MiddleCenter;
            status.Controls.Add(ver);
            status.Controls.Add(statusLbl);
            statusLbl.BringToFront();

            // القائمة الجانبية
            var side = new Panel { Dock = DockStyle.Right, Width = 270, BackColor = Theme.Bg, Padding = new Padding(10, 8, 10, 10) };
            var brand = new Panel { Dock = DockStyle.Top, Height = 118, BackColor = Theme.Bg };
            var logo = new ShieldLogo { Size = new Size(84, 96), Location = new Point(170, 10) };
            var t1 = new Label { Text = "ABADYPRO", Font = Theme.F(18, true), ForeColor = Color.White, BackColor = Theme.Bg, AutoSize = false, TextAlign = ContentAlignment.MiddleRight, Bounds = new Rectangle(0, 18, 168, 34), RightToLeft = RightToLeft.Yes };
            var t2 = new Label { Text = "مدير الكمبيوتر الشامل", Font = Theme.F(11, true), ForeColor = Color.White, BackColor = Theme.Bg, AutoSize = false, TextAlign = ContentAlignment.MiddleRight, Bounds = new Rectangle(0, 52, 168, 24), RightToLeft = RightToLeft.Yes };
            var t3 = new Label { Text = "تحكم .. إصلاح .. حماية", Font = Theme.F(10), ForeColor = Theme.Accent, BackColor = Theme.Bg, AutoSize = false, TextAlign = ContentAlignment.MiddleRight, Bounds = new Rectangle(0, 76, 168, 22), RightToLeft = RightToLeft.Yes };
            brand.Controls.AddRange(new Control[] { logo, t1, t2, t3 });
            var navCard = new Card { Dock = DockStyle.Fill, Padding = new Padding(8, 10, 8, 10) };
            for (int i = 0; i < Pages.Length; i++)
            {
                int idx = i;
                var nb = new NavButton(Pages[i][0], Pages[i][1]);
                nb.Click += (s, e) => Navigate(idx);
                navs.Add(nb);
                navCard.Controls.Add(nb);
                nb.BringToFront();
            }
            side.Controls.Add(brand);
            side.Controls.Add(navCard);
            navCard.BringToFront();

            Controls.Add(top);
            top.BringToFront();
            Controls.Add(status);
            status.BringToFront();
            Controls.Add(side);
            side.BringToFront();
            Controls.Add(host);
            host.BringToFront();

            Program.Log = s => SetStatus(s, Theme.Accent);
            liveTimer.Tick += (s, e) => LiveTick();
            liveTimer.Start();

            Navigate(0);
            Shown += (s, e) => { if (Store.AutoScan) RunScan(); };
        }

        Control TopLink(string text, string glyph, Action a)
        {
            var b = new RoundButton(text, Theme.Bg2) { Glyph = glyph, Size = new Size(120, 34), Font = Theme.F(10.5f) };
            b.Fill2 = Theme.Bg2;
            b.Click += (s, e) => a();
            return b;
        }

        public void SetStatus(string s, Color c)
        {
            if (IsDisposed) return;
            if (InvokeRequired) { BeginInvoke(new Action(() => SetStatus(s, c))); return; }
            statusLbl.Text = "●  " + s;
            statusLbl.ForeColor = c;
        }

        // ======================= التنقل =======================
        public void Navigate(int idx)
        {
            page = idx;
            for (int i = 0; i < navs.Count; i++) { navs[i].Selected = i == idx; navs[i].Invalidate(); }
            gCpu = gRam = gDisk = null;
            ring = null;
            host.SuspendLayout();
            foreach (Control c in host.Controls.Cast<Control>().ToList()) c.Dispose();
            host.Controls.Clear();
            var col = new Column();
            host.Controls.Add(col);
            switch (idx)
            {
                case 0: BuildHome(col); break;
                case 1: BuildFiles(col); break;
                case 2: BuildClean(col); break;
                case 3: BuildRepair(col); break;
                case 4: BuildPrograms(col); break;
                case 5: BuildSecurity(col); break;
                case 6: BuildAdvanced(col); break;
                case 7: BuildReports(col); break;
            }
            host.ResumeLayout();
        }

        public void RefreshPage() { if (page >= 0) Navigate(page); }

        // ======================= الفحص =======================
        public void RunScan()
        {
            if (scanning) return;
            scanning = true;
            UpdateScanUi();
            SetStatus("جارٍ فحص الكمبيوتر بالكامل…", Theme.Orange);
            Task.Run(() =>
            {
                try
                {
                    var info = SystemInfo.Collect(s => { scanStep = s; SetStatus(s, Theme.Orange); });
                    var rep = Engineer.Analyze(info);
                    Store.AddHistory(rep, info);
                    BeginInvoke(new Action(() =>
                    {
                        Info = info;
                        Rep = rep;
                        scanning = false;
                        SetStatus("اكتمل الفحص — الدرجة " + rep.Score + "/100 • " + rep.Findings.Count + " ملاحظة", Theme.Green);
                        if (page == 0 || page == 2 || page == 5 || page == 7) RefreshPage();
                        else UpdateScanUi();
                    }));
                }
                catch (Exception ex)
                {
                    BeginInvoke(new Action(() =>
                    {
                        scanning = false;
                        UpdateScanUi();
                        SetStatus("تعذّر الفحص: " + ex.Message, Theme.Red);
                    }));
                }
            });
        }

        void UpdateScanUi()
        {
            if (ring != null && !ring.IsDisposed)
            {
                ring.SetBusy(scanning);
                ring.Score = Rep == null ? -1 : Rep.Score;
            }
            if (verdictLbl != null && !verdictLbl.IsDisposed)
            {
                verdictLbl.Text = scanning ? "جارٍ فحص الكمبيوتر…" : Rep == null ? "لم يتم الفحص بعد" : Rep.Verdict;
                verdictLbl.ForeColor = scanning || Rep == null ? Color.White : Theme.ScoreColor(Rep.Score);
            }
            if (lastLbl != null && !lastLbl.IsDisposed)
                lastLbl.Text = Info == null ? "اضغط «فحص الآن» لبدء الفحص الشامل" : "آخر فحص : اليوم - " + Info.ScanTime.ToString("HH:mm") + (Rep != null ? "   •   " + Rep.Findings.Count + " ملاحظة" : "");
            if (scanBtn != null && !scanBtn.IsDisposed) { scanBtn.Enabled = !scanning; scanBtn.Text = scanning ? "جارٍ الفحص…" : "فحص الآن"; }
        }

        void LiveTick()
        {
            if (liveBusy || gCpu == null) return;
            liveBusy = true;
            Task.Run(() =>
            {
                int[] v = null;
                try { v = SystemInfo.Live(); } catch { }
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        liveBusy = false;
                        if (v == null || gCpu == null || gCpu.IsDisposed) return;
                        gCpu.Value = v[0];
                        gRam.Value = v[1];
                        gDisk.Value = v[2];
                    }));
                }
                catch { liveBusy = false; }
            });
        }

        // ======================= تنفيذ المهام =======================
        public void Run(string title, params string[] actions)
        {
            if (Store.ConfirmActions && actions.Any(a => a == "restart" || a == "shutdown" || a == "defender_remove" || a == "network_reset" || a == "clean_recycle" || a == "registry_fix"))
            {
                string msg = actions.Contains("restart") ? "سيُعاد تشغيل الكمبيوتر بعد دقيقة. احفظ عملك المفتوح." :
                             actions.Contains("shutdown") ? "سيتوقف الكمبيوتر بعد دقيقة. احفظ عملك المفتوح." :
                             actions.Contains("network_reset") ? "سيتم إعادة ضبط إعدادات الشبكة وتحتاج إعادة تشغيل بعدها. متابعة؟" :
                             actions.Contains("clean_recycle") ? "تفريغ سلة المحذوفات نهائياً؟" :
                             actions.Contains("registry_fix") ? "سيتم حذف الإدخالات المكسورة من السجل بعد أخذ نسخة احتياطية. متابعة؟" :
                             "حذف جميع التهديدات المكتشفة؟";
                if (!Program.Ask(msg)) return;
            }
            var f = new JobForm(title, actions);
            f.Finished += changed => { if (changed) RunScan(); };
            f.Show(this);
        }

        public void DoFindingAction(string a)
        {
            switch (a)
            {
                case "page_files": Navigate(1); break;
                case "page_advanced": Navigate(6); break;
                default: Run(Jobs.Titles.ContainsKey(a) ? Jobs.Titles[a] : a, a); break;
            }
        }

        // ======================= عناصر مشتركة =======================
        Card PageHeader(Column col, string title, string sub, string glyph)
        {
            var c = new Card { Height = 92, Fill = Theme.Card2 };
            var g = new Label { Text = glyph, Font = Theme.Icon(26), ForeColor = Theme.Accent, BackColor = Theme.Card2, Dock = DockStyle.Right, Width = 60, TextAlign = ContentAlignment.MiddleCenter };
            var t = UI.Lbl(title, 17, Color.White, true, Theme.Card2);
            t.Height = 38;
            var s = UI.Lbl(sub, 10.5f, Theme.Sub, false, Theme.Card2);
            s.Height = 26;
            var txt = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Card2 };
            txt.Controls.Add(t); t.BringToFront();
            txt.Controls.Add(s); s.BringToFront();
            c.Controls.Add(g);
            c.Controls.Add(txt);
            txt.BringToFront();
            col.Controls.Add(c);
            return c;
        }

        static void AddTop(Control parent, Control c) { parent.Controls.Add(c); c.BringToFront(); }

        Card ActionRow(string glyph, string title, string desc, string btnText, Color color, Action onClick, int height = 92)
        {
            var c = new Card { Height = height };
            var ic = new Label { Text = glyph, Font = Theme.Icon(22), ForeColor = color, BackColor = Theme.Card, Dock = DockStyle.Right, Width = 54, TextAlign = ContentAlignment.MiddleCenter };
            var btnHost = new Panel { Dock = DockStyle.Left, Width = 170, BackColor = Theme.Card };
            var b = new RoundButton(btnText, color) { Size = new Size(150, 40), Location = new Point(8, (height - 24 - 40) / 2) };
            b.Click += (s, e) => onClick();
            btnHost.Controls.Add(b);
            if (string.IsNullOrEmpty(btnText)) btnHost.Visible = false;
            var txt = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Card };
            var t = UI.Lbl(title, 12.5f, Color.White, true);
            t.Height = 28;
            var d = UI.Lbl(desc, 10f, Theme.Sub);
            d.Dock = DockStyle.Fill;
            d.TextAlign = ContentAlignment.TopRight;
            txt.Controls.Add(t); t.BringToFront();
            txt.Controls.Add(d); d.BringToFront();
            c.Controls.Add(ic);
            c.Controls.Add(btnHost);
            c.Controls.Add(txt);
            txt.BringToFront();
            return c;
        }

        Card SectionTitle(Column col, string text)
        {
            var c = new Card { Height = 44, Fill = Theme.Bg, Stroke = Theme.Bg, Padding = new Padding(4, 6, 4, 0) };
            var l = UI.Lbl(text, 14, Color.White, true, Theme.Bg);
            l.Dock = DockStyle.Fill;
            c.Controls.Add(l);
            col.Controls.Add(c);
            return c;
        }

        Card FindingCard(Finding f)
        {
            Color col = Theme.SevColor(f.Sev);
            int h = 70 + (int)Math.Ceiling(f.Body.Length / 120.0) * 20;
            var c = ActionRow(f.Sev >= 3 ? "" : f.Sev == 2 ? "" : "", f.Title, f.Body, f.ActionLabel ?? "", col, () => { if (f.Action != null) DoFindingAction(f.Action); }, Math.Max(96, h));
            c.Stroke = col;
            return c;
        }

        // ======================= الصفحة الرئيسية =======================
        void BuildHome(Column col)
        {
            // الصف الأول: بطاقة الترحيب + بطاقة الحالة
            var row1 = Grid(new float[] { 40, 60 }, 260);
            var st = new Card { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 0), Padding = new Padding(16, 10, 16, 14) };
            ring = new ScoreRing { Dock = DockStyle.Top, Height = 112 };
            verdictLbl = UI.Lbl("", 15, Color.White, true);
            verdictLbl.Height = 34;
            verdictLbl.TextAlign = ContentAlignment.MiddleCenter;
            lastLbl = UI.Lbl("", 10.5f, Theme.Sub);
            lastLbl.Height = 24;
            lastLbl.TextAlign = ContentAlignment.MiddleCenter;
            var bh = new Panel { Dock = DockStyle.Bottom, Height = 46, BackColor = Theme.Card };
            scanBtn = new RoundButton("فحص الآن", Theme.Green) { Glyph = "", Size = new Size(230, 42), Font = Theme.F(12, true) };
            scanBtn.Fill2 = Color.FromArgb(18, 140, 50);
            bh.Resize += (s, e) => scanBtn.Location = new Point((bh.Width - scanBtn.Width) / 2, 2);
            scanBtn.Click += (s, e) => RunScan();
            bh.Controls.Add(scanBtn);
            AddTop(st, ring);
            AddTop(st, verdictLbl);
            AddTop(st, lastLbl);
            st.Controls.Add(bh);
            UpdateScanUi();
            row1.Controls.Add(st, 0, 0);

            var ban = new Card { Dock = DockStyle.Fill, Margin = new Padding(12, 0, 0, 0) };
            var s1 = UI.Lbl("جهازك في أيدٍ أمينة ..", 15, Color.White, true);
            s1.Height = 32;
            var s2 = UI.Lbl("مع أدوات احترافية لإدارة وصيانة جهازك", 12, Theme.Accent, true);
            s2.Height = 28;
            var art = new PcArt { Dock = DockStyle.Fill };
            AddTop(ban, s1);
            AddTop(ban, s2);
            AddTop(ban, art);
            row1.Controls.Add(ban, 1, 0);
            col.Controls.Add(row1);

            // المواصفات
            var spec = new Card { Height = 128, Padding = new Padding(8, 8, 8, 8) };
            var sg = Grid(new float[] { 25, 25, 25, 25 }, 0);
            sg.Dock = DockStyle.Fill;
            sg.BackColor = Theme.Card;
            sg.Controls.Add(new SpecCell("", "نظام التشغيل", Info == null ? "—" : Info.Os.Replace("Windows", "Windows ").Replace("  ", " ")), 0, 0);
            sg.Controls.Add(new SpecCell("", "التخزين", Info == null ? "—" : Math.Round(Info.TotalStorageGB) + " GB" + (Info.Phys.Count > 0 && Info.Phys[0].Type != "" ? " • " + Info.Phys[0].Type : "")), 1, 0);
            sg.Controls.Add(new SpecCell("", "المعالج", Info == null ? "—" : ShortCpu(Info)), 2, 0);
            sg.Controls.Add(new SpecCell("", "الذاكرة", Info == null ? "—" : Math.Round(Info.RamTotalMB / 1024.0) + " GB"), 3, 0);
            spec.Controls.Add(sg);
            col.Controls.Add(spec);

            // الأدوات
            var tiles = Grid(new float[] { 25, 25, 25, 25 }, 270);
            tiles.RowCount = 2;
            tiles.RowStyles.Clear();
            tiles.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            tiles.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            AddTile(tiles, 0, 0, "", "تحسين الأداء", "وسرعة الجهاز", Color.FromArgb(255, 186, 0), Color.FromArgb(224, 106, 0), () =>
            {
                if (Program.Ask("تحسين الأداء سيقوم بـ:\n• حذف الملفات المؤقتة وكاش المتصفحات\n• حذف ملفات التحديثات القديمة\n• تفريغ سلة المحذوفات وتنظيف DNS\n• تحسين القرص\n\nلن تُحذف ملفاتك الشخصية. متابعة؟", "تحسين الأداء"))
                    Run("تحسين الأداء", "clean_all", "optimize_drive");
            });
            AddTile(tiles, 1, 0, "", "إصلاح الأخطاء", "ومشاكل النظام", Color.FromArgb(155, 77, 255), Color.FromArgb(91, 33, 182), () => Navigate(3));
            AddTile(tiles, 2, 0, "", "تنظيف الملفات", "المؤقتة والغير مرغوبة", Color.FromArgb(60, 203, 74), Color.FromArgb(18, 138, 42), () => Navigate(2));
            AddTile(tiles, 3, 0, "", "إلغاء البرامج", "بشكل كامل", Color.FromArgb(45, 140, 255), Color.FromArgb(21, 70, 192), () => Navigate(4));
            AddTile(tiles, 0, 1, "", "حذف الملفات", "بشكل آمن", Color.FromArgb(255, 61, 139), Color.FromArgb(194, 24, 91), () => Navigate(1));
            AddTile(tiles, 1, 1, "", "نسخ احتياطي", "واستعادة النظام", Color.FromArgb(126, 211, 33), Color.FromArgb(46, 139, 26), ShowBackup);
            AddTile(tiles, 2, 1, "", "تنظيف سجل النظام", "والريجستري", Color.FromArgb(47, 123, 255), Color.FromArgb(30, 63, 174), () => new RegistryForm(this).ShowDialog(this));
            AddTile(tiles, 3, 1, "", "فحص الفيروسات", "والبرمجيات الضارة", Color.FromArgb(31, 209, 209), Color.FromArgb(14, 124, 134), () => Navigate(5));
            col.Controls.Add(tiles);

            // الصف الأخير
            var row4 = Grid(new float[] { 33.3f, 33.3f, 33.4f }, 210);
            var tip = new Card { Dock = DockStyle.Fill, Margin = new Padding(0) };
            var tt = UI.Lbl("نصائح مهمة", 12.5f, Theme.Orange, true);
            tt.Height = 32;
            var tx = UI.Lbl(Rep != null ? Rep.Tip : Engineer.Tips[0], 11.5f, Color.White);
            tx.Dock = DockStyle.Fill;
            tx.TextAlign = ContentAlignment.MiddleRight;
            AddTop(tip, tt);
            AddTop(tip, tx);
            row4.Controls.Add(tip, 0, 0);

            var q = new Card { Dock = DockStyle.Fill, Margin = new Padding(12, 0, 0, 0) };
            var qt = UI.Lbl("معلومات سريعة", 12.5f, Color.White, true);
            qt.Height = 32;
            AddTop(q, qt);
            if (Info != null)
            {
                bool prot = (Info.DefEnabled && Info.DefRealtime) || (!Info.DefAvailable && Info.AvProducts.Count > 0);
                AddTop(q, new InfoLine("حالة الحماية", prot ? "مفعّلة" : "تحتاج انتباه", prot ? Theme.Green : Theme.Red, prot ? "" : ""));
                var sd = Info.SystemDisk;
                AddTop(q, new InfoLine("المساحة الحرة", sd == null ? "—" : Math.Round(sd.FreeGB) + " GB", sd != null && sd.FreePct < 15 ? Theme.Red : Theme.Green, ""));
                AddTop(q, new InfoLine("ملفات غير ضرورية", Engineer.Size(Info.JunkMB), Info.JunkMB > 1024 ? Theme.Orange : Theme.Green, ""));
                AddTop(q, new InfoLine("مدة التشغيل", Engineer.Uptime(Info.UptimeSec), Color.White, ""));
            }
            else
            {
                var nq = UI.Lbl("تظهر المعلومات بعد الفحص", 11, Theme.Sub);
                nq.Dock = DockStyle.Fill;
                AddTop(q, nq);
            }
            row4.Controls.Add(q, 1, 0);

            var res = new Card { Dock = DockStyle.Fill, Margin = new Padding(12, 0, 0, 0) };
            var rt = UI.Lbl("استخدام الموارد", 12.5f, Color.White, true);
            rt.Height = 32;
            var gg = Grid(new float[] { 33.3f, 33.3f, 33.4f }, 0);
            gg.Dock = DockStyle.Fill;
            gg.BackColor = Theme.Card;
            gCpu = new Gauge("المعالج", Color.FromArgb(255, 167, 38));
            gRam = new Gauge("الذاكرة", Color.FromArgb(126, 211, 33));
            gDisk = new Gauge("القرص", Theme.Accent);
            if (Info != null) { gCpu.Value = Info.CpuUsage; gRam.Value = Info.RamUsedPct; gDisk.Value = Info.SystemDisk == null ? 0 : Info.SystemDisk.UsedPct; }
            gg.Controls.Add(gCpu, 0, 0);
            gg.Controls.Add(gRam, 1, 0);
            gg.Controls.Add(gDisk, 2, 0);
            AddTop(res, rt);
            AddTop(res, gg);
            row4.Controls.Add(res, 2, 0);
            col.Controls.Add(row4);
            LiveTick();

            // تقرير المهندس المختصر
            if (Rep != null)
            {
                SectionTitle(col, "تقرير المهندس — " + (Rep.Findings.Count == 0 ? "لا توجد مشاكل ✔" : Rep.Findings.Count + " ملاحظة"));
                foreach (var f in Rep.Findings.Take(6)) col.Controls.Add(FindingCard(f));
                if (Rep.Findings.Count > 6)
                {
                    var more = new RoundButton("عرض التقرير الكامل (" + Rep.Findings.Count + ")", Theme.Card2) { Height = 42 };
                    more.Click += (s, e) => Navigate(7);
                    col.Controls.Add(more);
                }
            }
        }

        void AddTile(TableLayoutPanel t, int c, int r, string glyph, string l1, string l2, Color c1, Color c2, Action a)
        {
            var tile = new Tile(glyph, l1, l2, c1, c2);
            tile.Click += (s, e) => a();
            t.Controls.Add(tile, c, r);
        }

        static TableLayoutPanel Grid(float[] cols, int height)
        {
            var t = new TableLayoutPanel { ColumnCount = cols.Length, RowCount = 1, RightToLeft = RightToLeft.Yes, BackColor = Theme.Bg, Margin = new Padding(0), Padding = new Padding(0) };
            if (height > 0) t.Height = height;
            foreach (var c in cols) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, c));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            return t;
        }

        static string ShortCpu(PcInfo i)
        {
            string n = i.CpuName.Replace("(R)", "").Replace("(TM)", "").Replace(" CPU", "").Replace("Processor", "");
            int at = n.IndexOf('@');
            if (at > 0) n = n.Substring(0, at);
            n = n.Replace("  ", " ").Trim();
            if (n.Length > 34) n = n.Substring(0, 34);
            return n + "\n" + i.Cores + " أنوية / " + i.Threads + " مسار";
        }

        // ======================= نوافذ مساعدة =======================
        void ShowBackup()
        {
            var f = new Form
            {
                Text = "نسخ احتياطي واستعادة النظام", Size = new Size(560, 330), StartPosition = FormStartPosition.CenterParent, BackColor = Theme.Bg,
                RightToLeft = RightToLeft.Yes, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowIcon = false
            };
            var col = new Column();
            col.Controls.Add(ActionRow("", "إنشاء نقطة استعادة الآن", "نسخة من إعدادات وملفات النظام ترجع إليها إن حدثت مشكلة (لا تشمل ملفاتك الشخصية).", "إنشاء", Theme.Green, () => { f.Close(); Run("نقطة استعادة", "restore_point"); }));
            col.Controls.Add(ActionRow("", "استعادة النظام لنقطة سابقة", "يفتح أداة استعادة النظام في ويندوز لاختيار نقطة سابقة.", "فتح", Theme.Accent, () => { f.Close(); Launch("rstrui.exe"); }));
            col.Controls.Add(ActionRow("", "نسخ ملفاتك احتياطياً", "يفتح إعدادات النسخ الاحتياطي في ويندوز (OneDrive / سجل الملفات).", "فتح", Theme.Purple, () => { f.Close(); Launch("ms-settings:backup"); }));
            f.Controls.Add(col);
            f.ShowDialog(this);
        }

        public static void Launch(string target, string args = "")
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(target, args) { UseShellExecute = true }); }
            catch (Exception ex) { Program.Info("تعذّر الفتح: " + ex.Message); }
        }

        void ShowSettings()
        {
            var f = new Form
            {
                Text = "الإعدادات", Size = new Size(460, 260), StartPosition = FormStartPosition.CenterParent, BackColor = Theme.Bg, ForeColor = Color.White,
                RightToLeft = RightToLeft.Yes, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowIcon = false, Font = Theme.F(11)
            };
            var a = new CheckBox { Text = "فحص الكمبيوتر تلقائياً عند فتح البرنامج", Checked = Store.AutoScan, Bounds = new Rectangle(20, 24, 400, 30), RightToLeft = RightToLeft.Yes };
            var b = new CheckBox { Text = "طلب تأكيد قبل العمليات الحساسة", Checked = Store.ConfirmActions, Bounds = new Rectangle(20, 60, 400, 30), RightToLeft = RightToLeft.Yes };
            var c = new RoundButton("مسح سجل الفحوصات", Theme.Card2) { Bounds = new Rectangle(220, 110, 200, 38) };
            c.Click += (s, e) => { Store.ClearHistory(); Program.Info("تم مسح السجل"); };
            var ok = new RoundButton("حفظ", Theme.Green) { Bounds = new Rectangle(20, 160, 140, 40) };
            ok.Click += (s, e) => { Store.AutoScan = a.Checked; Store.ConfirmActions = b.Checked; Store.Save(); f.Close(); };
            f.Controls.AddRange(new Control[] { a, b, c, ok });
            f.ShowDialog(this);
        }

        void ShowAbout()
        {
            Program.Info("ABADYPRO — مدير الكمبيوتر الشامل\nالإصدار " + Program.Version +
                "\n\nفحص شامل لأجزاء الكمبيوتر، تحليل هندسي بالعربية، تنظيف وإصلاح النظام، إدارة البرامج، والحماية من الفيروسات عبر Windows Defender." +
                "\n\nمجلد البيانات: " + Program.DataDir, "معلومات");
        }

        void ShowHelp()
        {
            Program.Info("طريقة الاستخدام:\n\n1) اضغط «فحص الآن» ليفحص البرنامج كل أجزاء الجهاز.\n2) راجع «تقرير المهندس» — كل مشكلة بجانبها زر لإصلاحها.\n3) استخدم الأقسام في القائمة الجانبية للتنظيف والإصلاح وإدارة البرامج.\n\nنصائح:\n• أنشئ نقطة استعادة قبل الإصلاحات الكبيرة.\n• بعض الإصلاحات (SFC و DISM) تستغرق 10–30 دقيقة.\n• البرنامج يعمل بصلاحية المسؤول لأنه يحتاجها لإصلاح النظام.", "المساعدة");
        }
    }
}

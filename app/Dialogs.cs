using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AbadyPro
{
    /// نافذة تنفيذ المهام وعرض تقدمها (تدعم تنفيذ عدة مهام متتالية).
    class JobForm : Form
    {
        readonly string[] actions;
        int index = -1;
        Job current;
        bool changed, needsRestart;
        readonly Label title, status, step;
        readonly ProgressBar bar;
        readonly TextBox output;
        readonly RoundButton closeBtn, restartBtn;
        readonly Timer timer = new Timer { Interval = 700 };
        readonly List<string> summaries = new List<string>();
        public event Action<bool> Finished;

        public JobForm(string heading, string[] acts)
        {
            actions = acts;
            Text = "ABADYPRO — " + heading;
            Size = new Size(720, 520);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Color.White;
            RightToLeft = RightToLeft.Yes;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            ShowIcon = false;
            Font = Theme.F(10.5f);

            title = UI.Lbl(heading, 15, Color.White, true, Theme.Bg);
            title.Height = 40;
            step = UI.Lbl("", 10.5f, Theme.Accent, false, Theme.Bg);
            step.Height = 24;
            status = UI.Lbl("جارٍ البدء…", 11.5f, Color.White, true, Theme.Bg);
            status.Height = 60;
            status.TextAlign = ContentAlignment.MiddleRight;
            bar = new ProgressBar { Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 30, Dock = DockStyle.Top, Height = 8 };
            output = new TextBox
            {
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, BackColor = Color.FromArgb(10, 24, 48),
                ForeColor = Color.FromArgb(190, 210, 235), BorderStyle = BorderStyle.None, Font = new Font("Consolas", 9.5f), RightToLeft = RightToLeft.No
            };
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = Theme.Bg };
            closeBtn = new RoundButton("إخفاء", Theme.Card2) { Size = new Size(140, 40), Location = new Point(12, 8) };
            closeBtn.Click += (s, e) => Close();
            restartBtn = new RoundButton("إعادة التشغيل الآن", Theme.Orange) { Size = new Size(200, 40), Location = new Point(162, 8), Visible = false };
            restartBtn.Click += (s, e) =>
            {
                if (Program.Ask("سيُعاد تشغيل الكمبيوتر بعد دقيقة. احفظ عملك. متابعة؟")) { Jobs.Start("restart"); Close(); }
            };
            bottom.Controls.AddRange(new Control[] { closeBtn, restartBtn });

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 10, 18, 6), BackColor = Theme.Bg };
            var outCard = new Card { Dock = DockStyle.Fill, Fill = Color.FromArgb(10, 24, 48), Padding = new Padding(10) };
            outCard.Controls.Add(output);
            body.Controls.Add(title); title.BringToFront();
            body.Controls.Add(step); step.BringToFront();
            body.Controls.Add(status); status.BringToFront();
            body.Controls.Add(bar); bar.BringToFront();
            var gap = UI.Spacer(10, Theme.Bg);
            body.Controls.Add(gap); gap.BringToFront();
            body.Controls.Add(outCard); outCard.BringToFront();
            Controls.Add(bottom);
            Controls.Add(body);
            body.BringToFront();

            timer.Tick += (s, e) => Poll();
            Shown += (s, e) => Next();
            FormClosed += (s, e) => timer.Stop();
        }

        void Next()
        {
            index++;
            if (index >= actions.Length) { Done(); return; }
            try
            {
                current = Jobs.Start(actions[index]);
                step.Text = actions.Length > 1 ? "الخطوة " + (index + 1) + " من " + actions.Length + ": " + current.Title : current.Title;
                timer.Start();
            }
            catch (Exception ex)
            {
                summaries.Add("✖ " + ex.Message);
                Next();
            }
        }

        void Poll()
        {
            if (current == null) return;
            string o = Jobs.Output(current);
            if (output.TextLength != o.Length)
            {
                output.Text = o;
                output.SelectionStart = output.TextLength;
                output.ScrollToCaret();
            }
            int secs = (int)((current.Status == "running" ? DateTime.Now : current.Ended) - current.Started).TotalSeconds;
            if (current.Status == "running")
            {
                status.Text = "جارٍ التنفيذ… (" + secs / 60 + ":" + (secs % 60).ToString("00") + ")\n" + Trim(current.Progress);
                status.ForeColor = Color.White;
                return;
            }
            timer.Stop();
            if (current.Action.StartsWith("clean") || current.Action.StartsWith("defender") || current.Action == "registry_fix" || current.Action == "firewall_on" || current.Action == "flush_dns") changed = true;
            if (current.NeedsRestart) needsRestart = true;
            summaries.Add((current.Status == "done" ? "✔ " : "✖ ") + current.Summary);
            Next();
        }

        static string Trim(string s) { return s != null && s.Length > 110 ? s.Substring(0, 110) + "…" : s ?? ""; }

        void Done()
        {
            bar.Style = ProgressBarStyle.Continuous;
            bar.Value = 100;
            bool fail = summaries.Any(s => s.StartsWith("✖"));
            status.Text = string.Join("\n", summaries);
            status.ForeColor = fail ? Theme.Orange : Theme.Green;
            using (var g = CreateGraphics())
                status.Height = Math.Min(160, TextRenderer.MeasureText(g, status.Text, status.Font, new Size(status.Width, 1000), TextFormatFlags.WordBreak).Height + 10);
            step.Text = "اكتمل ✔";
            closeBtn.Text = "إغلاق";
            restartBtn.Visible = needsRestart;
            Program.Log(summaries.LastOrDefault() ?? "");
            Finished?.Invoke(changed);
        }
    }

    /// نافذة تنظيف السجل (الريجستري).
    class RegistryForm : Form
    {
        readonly MainForm main;
        List<RegIssue> issues = new List<RegIssue>();

        public RegistryForm(MainForm m)
        {
            main = m;
            Text = "تنظيف سجل النظام (الريجستري)";
            Size = new Size(860, 560);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            ForeColor = Color.White;
            RightToLeft = RightToLeft.Yes;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            ShowIcon = false;

            var info = UI.Lbl("يبحث ABADYPRO عن إدخالات مكسورة فقط (برامج محذوفة لا تزال مسجلة في بدء التشغيل أو قائمة البرامج). " +
                              "قبل أي حذف تُحفظ نسخة احتياطية كاملة يمكن استرجاعها بنقرة مزدوجة على ملف .reg. لا نلمس أي إعداد يخص عمل ويندوز.", 10.5f, Theme.Sub, false, Theme.Bg);
            info.Height = 60;
            info.TextAlign = ContentAlignment.MiddleRight;
            var status = UI.Lbl("جارٍ فحص السجل…", 12, Color.White, true, Theme.Bg);
            status.Height = 34;
            var lc = new Card { Dock = DockStyle.Fill, Padding = new Padding(6) };
            var lv = UI.List("المشكلة", "التفاصيل");
            lv.Columns[0].Width = 360;
            lv.Columns[1].Width = 440;
            lc.Controls.Add(lv);
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 60, BackColor = Theme.Bg };
            var fix = new RoundButton("إصلاح الكل (مع نسخة احتياطية)", Theme.Green) { Glyph = "", Size = new Size(280, 42), Location = new Point(14, 8), Enabled = false };
            var openB = new RoundButton("مجلد النسخ الاحتياطية", Theme.Card2) { Glyph = "", Size = new Size(220, 42), Location = new Point(304, 8) };
            openB.Click += (s, e) => { System.IO.Directory.CreateDirectory(System.IO.Path.Combine(Program.DataDir, "RegistryBackup")); MainForm.Launch(System.IO.Path.Combine(Program.DataDir, "RegistryBackup")); };
            fix.Click += (s, e) => { Close(); main.Run("تنظيف السجل", "registry_fix"); };
            bottom.Controls.AddRange(new Control[] { fix, openB });

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 10, 16, 6), BackColor = Theme.Bg };
            body.Controls.Add(info); info.BringToFront();
            body.Controls.Add(status); status.BringToFront();
            body.Controls.Add(lc); lc.BringToFront();
            Controls.Add(bottom);
            Controls.Add(body);
            body.BringToFront();

            Shown += (s, e) => Task.Run(() =>
            {
                var found = RegistryCleaner.Scan();
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        issues = found;
                        lv.BeginUpdate();
                        foreach (var i in found) lv.Items.Add(new ListViewItem(new[] { i.Title, i.Detail }));
                        lv.EndUpdate();
                        status.Text = found.Count == 0 ? "✔ السجل نظيف — لا توجد إدخالات مكسورة" : "تم العثور على " + found.Count + " إدخال مكسور";
                        status.ForeColor = found.Count == 0 ? Theme.Green : Theme.Orange;
                        fix.Enabled = found.Count > 0;
                    }));
                }
                catch { }
            });
        }
    }
}

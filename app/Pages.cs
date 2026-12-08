using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AbadyPro
{
    partial class MainForm
    {
        // ======================= إدارة الملفات =======================
        void BuildFiles(Column col)
        {
            PageHeader(col, "إدارة الملفات", "اعثر على الملفات الكبيرة التي تستهلك المساحة واحذفها بأمان", "");

            var folders = new Card { Height = 150 };
            var ft = UI.Lbl("أحجام مجلداتك", 12.5f, Color.White, true);
            ft.Height = 30;
            AddTop(folders, ft);
            var fg = Grid(new float[] { 16.6f, 16.6f, 16.7f, 16.7f, 16.7f, 16.7f }, 0);
            fg.Dock = DockStyle.Fill;
            fg.BackColor = Theme.Card;
            var cells = new List<SpecCell>();
            int ci = 0;
            foreach (var f in FileTools.UserFolders())
            {
                if (ci >= 6) break;
                var cell = new SpecCell("", Path.GetFileName(f), "…");
                cell.Tag = f;
                cell.Cursor = Cursors.Hand;
                cell.Click += (s, e) => Launch((string)((Control)s).Tag);
                fg.Controls.Add(cell, ci++, 0);
                cells.Add(cell);
            }
            AddTop(folders, fg);
            col.Controls.Add(folders);
            Task.Run(() =>
            {
                foreach (var c in cells)
                {
                    long sz = Util.DirSize((string)c.Tag);
                    try { BeginInvoke(new Action(() => { if (!c.IsDisposed) { c.Val = Engineer.Size(Util.MB(sz)); c.Invalidate(); } })); } catch { }
                }
            });

            var bar = new Card { Height = 70 };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, BackColor = Theme.Card, WrapContents = false };
            var lbl = new Label { Text = "الحد الأدنى للحجم:", ForeColor = Color.White, BackColor = Theme.Card, Font = Theme.F(11), AutoSize = true, Margin = new Padding(6, 12, 6, 0) };
            var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.F(11), Width = 130, Margin = new Padding(6, 8, 6, 0), RightToLeft = RightToLeft.Yes };
            combo.Items.AddRange(new object[] { "100 ميجابايت", "500 ميجابايت", "1 جيجابايت" });
            combo.SelectedIndex = 0;
            var find = new RoundButton("ابحث الآن", Theme.Accent) { Glyph = "", Size = new Size(150, 40), Margin = new Padding(6, 2, 6, 0) };
            var openB = new RoundButton("فتح المكان", Theme.Card2) { Glyph = "", Size = new Size(140, 40), Margin = new Padding(6, 2, 6, 0) };
            var recB = new RoundButton("نقل لسلة المحذوفات", Theme.Orange) { Glyph = "", Size = new Size(190, 40), Margin = new Padding(6, 2, 6, 0) };
            var secB = new RoundButton("حذف آمن نهائي", Theme.Red) { Glyph = "", Size = new Size(170, 40), Margin = new Padding(6, 2, 6, 0) };
            flow.Controls.AddRange(new Control[] { lbl, combo, find, openB, recB, secB });
            bar.Controls.Add(flow);
            col.Controls.Add(bar);

            var status = UI.Lbl("اختر الحجم واضغط «ابحث الآن». يتم البحث في سطح المكتب والتنزيلات والمستندات والفيديو والصور والموسيقى.", 10.5f, Theme.Sub, false, Theme.Bg);
            status.Height = 26;
            col.Controls.Add(status);

            var lc = new Card { Height = 460, Padding = new Padding(6) };
            var lv = UI.List("الملف", "النوع", "الحجم", "آخر تعديل", "المكان");
            lv.Columns[0].Width = 300; lv.Columns[1].Width = 100; lv.Columns[2].Width = 110; lv.Columns[3].Width = 130; lv.Columns[4].Width = 420;
            lc.Controls.Add(lv);
            col.Controls.Add(lc);

            bool busy = false;
            find.Click += (s, e) =>
            {
                if (busy) return;
                busy = true;
                find.Enabled = false;
                long min = combo.SelectedIndex == 0 ? 100L << 20 : combo.SelectedIndex == 1 ? 500L << 20 : 1L << 30;
                lv.Items.Clear();
                status.Text = "جارٍ البحث…";
                Task.Run(() =>
                {
                    var res = FileTools.FindLarge(min, () => lv.IsDisposed, p => { try { BeginInvoke(new Action(() => { if (!status.IsDisposed) status.Text = "جارٍ البحث: " + p; })); } catch { } });
                    try
                    {
                        BeginInvoke(new Action(() =>
                        {
                            busy = false;
                            if (lv.IsDisposed) return;
                            find.Enabled = true;
                            lv.BeginUpdate();
                            foreach (var b in res)
                            {
                                var it = new ListViewItem(new[] { b.Name, FileTools.Kind(b.Ext), Engineer.Size(Util.MB(b.Size)), b.Modified.ToString("yyyy/MM/dd"), b.Folder }) { Tag = b };
                                lv.Items.Add(it);
                            }
                            lv.EndUpdate();
                            status.Text = "تم العثور على " + res.Count + " ملف بإجمالي " + Engineer.Size(Util.MB(res.Sum(r => r.Size))) + ". حدّد ملفاً أو أكثر ثم اختر الإجراء.";
                        }));
                    }
                    catch { busy = false; }
                });
            };
            Func<List<BigFile>> selected = () => lv.SelectedItems.Cast<ListViewItem>().Select(i => (BigFile)i.Tag).ToList();
            openB.Click += (s, e) =>
            {
                var sel = selected();
                if (sel.Count == 0) { Program.Info("حدّد ملفاً من القائمة أولاً"); return; }
                Launch("explorer.exe", "/select,\"" + sel[0].Path + "\"");
            };
            recB.Click += (s, e) =>
            {
                var sel = selected();
                if (sel.Count == 0) { Program.Info("حدّد ملفاً أو أكثر من القائمة أولاً"); return; }
                if (!Program.Ask("نقل " + sel.Count + " ملف إلى سلة المحذوفات؟\nيمكنك استرجاعها من السلة لاحقاً.")) return;
                int ok = 0;
                foreach (var b in sel)
                {
                    try { FileTools.ToRecycleBin(b.Path); ok++; } catch { }
                }
                foreach (ListViewItem it in lv.SelectedItems.Cast<ListViewItem>().ToList()) if (!File.Exists(((BigFile)it.Tag).Path)) lv.Items.Remove(it);
                status.Text = "تم نقل " + ok + " ملف إلى سلة المحذوفات ✔";
            };
            secB.Click += (s, e) =>
            {
                var sel = selected();
                if (sel.Count == 0) { Program.Info("حدّد ملفاً أو أكثر من القائمة أولاً"); return; }
                if (!Program.Ask("⚠ حذف آمن نهائي لـ " + sel.Count + " ملف.\n\nسيتم الكتابة فوق محتوى الملفات ثم حذفها ولا يمكن استرجاعها أبداً.\n(في أقراص SSD لا يمكن ضمان المحو الكامل بسبب طريقة عملها، لكن الملف لن يُسترجع بالطرق العادية.)\n\nهل أنت متأكد؟", "حذف آمن")) return;
                status.Text = "جارٍ الحذف الآمن…";
                Task.Run(() =>
                {
                    int ok = 0;
                    foreach (var b in sel) { try { FileTools.SecureDelete(b.Path); ok++; } catch { } }
                    try
                    {
                        BeginInvoke(new Action(() =>
                        {
                            if (lv.IsDisposed) return;
                            foreach (ListViewItem it in lv.Items.Cast<ListViewItem>().ToList()) if (!File.Exists(((BigFile)it.Tag).Path)) lv.Items.Remove(it);
                            status.Text = "تم الحذف الآمن لـ " + ok + " ملف ✔";
                        }));
                    }
                    catch { }
                });
            };
        }

        // ======================= تنظيف النظام =======================
        void BuildClean(Column col)
        {
            PageHeader(col, "تنظيف النظام", "احذف الملفات المؤقتة وغير الضرورية بأمان — ملفاتك الشخصية لا تُمس", "");
            var sum = new Card { Height = 110, Fill = Color.FromArgb(14, 46, 40), Stroke = Theme.Green };
            var st = UI.Lbl(Info == null ? "اضغط «فحص الآن» في الرئيسية لحساب الأحجام" : "يمكن تحرير " + Engineer.Size(Info.JunkMB) + " من المساحة", 16, Theme.Green, true, sum.Fill);
            st.Height = 40;
            var bh = new Panel { Dock = DockStyle.Fill, BackColor = sum.Fill };
            var all = new RoundButton("التنظيف الذكي الشامل", Theme.Green) { Glyph = "", Size = new Size(240, 42), Location = new Point(6, 4) };
            all.Click += (s, e) => Run("التنظيف الذكي", "clean_all");
            var sel = new RoundButton("تنظيف المحدد فقط", Theme.Card2) { Size = new Size(190, 42), Location = new Point(256, 4) };
            var re = new RoundButton("إعادة الحساب", Theme.Card2) { Glyph = "", Size = new Size(160, 42), Location = new Point(456, 4) };
            re.Click += (s, e) => RunScan();
            bh.Controls.AddRange(new Control[] { all, sel, re });
            AddTop(sum, st);
            AddTop(sum, bh);
            col.Controls.Add(sum);

            var checks = new List<Tuple<CheckBox, string>>();
            Action<string, string, string, double, string, bool> row = (glyph, title, desc, mb, action, def) =>
            {
                var c = new Card { Height = 84 };
                var cb = new CheckBox { Checked = def, Dock = DockStyle.Right, Width = 34, BackColor = Theme.Card, Cursor = Cursors.Hand };
                var ic = new Label { Text = glyph, Font = Theme.Icon(20), ForeColor = Theme.Green, BackColor = Theme.Card, Dock = DockStyle.Right, Width = 46, TextAlign = ContentAlignment.MiddleCenter };
                var size = new Label { Text = mb < 0 ? "" : Engineer.Size(mb), Font = Theme.F(13, true), ForeColor = mb > 500 ? Theme.Orange : Theme.Green, BackColor = Theme.Card, Dock = DockStyle.Left, Width = 150, TextAlign = ContentAlignment.MiddleCenter };
                var txt = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Card };
                var t = UI.Lbl(title, 12, Color.White, true);
                t.Height = 26;
                var d = UI.Lbl(desc, 10f, Theme.Sub);
                d.Dock = DockStyle.Fill;
                d.TextAlign = ContentAlignment.TopRight;
                AddTop(txt, t);
                AddTop(txt, d);
                c.Controls.Add(cb);
                c.Controls.Add(ic);
                c.Controls.Add(size);
                c.Controls.Add(txt);
                txt.BringToFront();
                col.Controls.Add(c);
                checks.Add(Tuple.Create(cb, action));
            };
            row("", "الملفات المؤقتة وسجلات الأعطال", "ملفات تتركها البرامج وويندوز (Temp، تقارير الأخطاء، ملفات التفريغ) ولا حاجة لها.", Info == null ? -1 : Info.TempMB, "clean_temp", true);
            row("", "ذاكرة المتصفحات المؤقتة", "Chrome و Edge و Firefox و Brave. لا تُحذف كلمات المرور أو السجل أو الإشارات. أغلق المتصفحات لنتيجة أفضل.", Info == null ? -1 : Info.BrowserMB, "clean_browser", true);
            row("", "ملفات تحديثات ويندوز القديمة", "تحديثات تم تنزيلها وتثبيتها ولم تعد لازمة.", Info == null ? -1 : Info.UpdateMB, "clean_updates", true);
            row("", "سلة المحذوفات", "تفريغ نهائي — تأكد أنها لا تحتوي شيئاً تحتاجه.", Info == null ? -1 : Info.RecycleMB, "clean_recycle", false);
            row("", "ذاكرة الصور المصغرة", "يعيد ويندوز إنشاءها تلقائياً. تحل مشكلة ظهور صور مصغرة خاطئة. (يُعاد تشغيل الواجهة لحظياً)", -1, "clean_thumbs", false);
            row("", "ذاكرة DNS", "تحل مشاكل عدم فتح بعض المواقع.", -1, "flush_dns", true);
            sel.Click += (s, e) =>
            {
                var acts = checks.Where(c => c.Item1.Checked).Select(c => c.Item2).ToArray();
                if (acts.Length == 0) { Program.Info("حدّد عنصراً واحداً على الأقل"); return; }
                Run("تنظيف المحدد", acts);
            };

            SectionTitle(col, "أدوات إضافية");
            col.Controls.Add(ActionRow("", "تحسين القرص", "TRIM لأقراص SSD وإلغاء التجزئة لأقراص HDD. آمن ويحسّن السرعة.", "تحسين", Theme.Accent, () => Run("تحسين القرص", "optimize_drive")));
            col.Controls.Add(ActionRow("", "تنظيف السجل (الريجستري)", "يبحث عن الإدخالات المكسورة لبرامج محذوفة ويزيلها بعد نسخة احتياطية كاملة.", "فحص السجل", Color.FromArgb(47, 123, 255), () => new RegistryForm(this).ShowDialog(this)));
            col.Controls.Add(ActionRow("", "أداة تنظيف القرص من ويندوز", "يفتح أداة Disk Cleanup الرسمية لمزيد من الخيارات.", "فتح", Theme.Card2, () => Launch("cleanmgr.exe")));
        }

        // ======================= إصلاح المشاكل =======================
        void BuildRepair(Column col)
        {
            PageHeader(col, "إصلاح المشاكل", "أدوات ويندوز الرسمية لإصلاح ملفات النظام والقرص والشبكة", "");
            var auto = new Card { Height = 116, Fill = Color.FromArgb(40, 22, 72), Stroke = Theme.Purple };
            var at = UI.Lbl("الإصلاح الشامل التلقائي (يُنصح به)", 14, Color.White, true, auto.Fill);
            at.Height = 32;
            var ad = UI.Lbl("ينشئ نقطة استعادة ← يصلح صورة ويندوز (DISM) ← يفحص ملفات النظام (SFC) ← ينظف DNS. قد يستغرق 20–45 دقيقة.", 10.5f, Theme.Sub, false, auto.Fill);
            ad.Height = 26;
            var ab = new Panel { Dock = DockStyle.Fill, BackColor = auto.Fill };
            var ar = new RoundButton("ابدأ الإصلاح الشامل", Theme.Purple) { Glyph = "", Size = new Size(230, 40), Location = new Point(6, 2) };
            ar.Click += (s, e) => Run("الإصلاح الشامل", "restore_point", "repair_dism", "repair_sfc", "flush_dns");
            ab.Controls.Add(ar);
            AddTop(auto, at);
            AddTop(auto, ad);
            AddTop(auto, ab);
            col.Controls.Add(auto);

            SectionTitle(col, "أدوات منفردة");
            col.Controls.Add(ActionRow("", "1. إنشاء نقطة استعادة", "نسخة احتياطية لإعدادات ويندوز ترجع إليها إن حدثت مشكلة. (ويندوز يسمح بنقطة واحدة كل 24 ساعة)", "إنشاء", Theme.Green, () => Run("نقطة استعادة", "restore_point")));
            col.Controls.Add(ActionRow("", "2. إصلاح صورة ويندوز (DISM)", "يصلح مخزن ملفات ويندوز من خوادم مايكروسوفت. يحتاج إنترنت (10–30 دقيقة).", "تشغيل", Theme.Purple, () => Run("DISM", "repair_dism")));
            col.Controls.Add(ActionRow("", "3. فحص ملفات النظام (SFC)", "يفحص كل ملفات ويندوز ويستبدل التالف منها (10–20 دقيقة).", "تشغيل", Theme.Purple, () => Run("SFC", "repair_sfc")));
            col.Controls.Add(ActionRow("", "فحص القرص (CHKDSK)", "يبحث عن أخطاء نظام الملفات ويصلحها، أو يجدول إصلاحها عند إعادة التشغيل.", "فحص", Theme.Accent, () => Run("CHKDSK", "repair_chkdsk")));
            col.Controls.Add(ActionRow("", "إعادة تشغيل واجهة ويندوز", "حل فوري لتجمّد شريط المهام أو سطح المكتب أو قائمة ابدأ.", "تشغيل", Theme.Accent, () => Run("Explorer", "restart_explorer")));
            col.Controls.Add(ActionRow("", "إعادة ضبط الشبكة", "لمشاكل الإنترنت والواي فاي المستمرة. يحتاج إعادة تشغيل.", "إعادة ضبط", Theme.Orange, () => Run("الشبكة", "network_reset")));
            col.Controls.Add(ActionRow("", "تنظيف ذاكرة DNS", "حل سريع لمشاكل عدم فتح المواقع.", "تنظيف", Theme.Accent, () => Run("DNS", "flush_dns")));
            col.Controls.Add(ActionRow("", "مستكشف أخطاء ويندوز", "يفتح أدوات استكشاف الأخطاء الرسمية (الصوت، الطابعة، التحديث…).", "فتح", Theme.Card2, () => Launch("ms-settings:troubleshoot")));
        }

        // ======================= إلغاء البرامج =======================
        void BuildPrograms(Column col)
        {
            PageHeader(col, "إلغاء البرامج", "اعرض كل البرامج المثبتة وأزل ما لا تحتاجه", "");
            var bar = new Card { Height = 70 };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, BackColor = Theme.Card, WrapContents = false };
            var search = new TextBox { Font = Theme.F(12), Width = 360, Margin = new Padding(6, 8, 6, 0), RightToLeft = RightToLeft.Yes, BackColor = Theme.Card2, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            var srch = new Label { Text = "", Font = Theme.Icon(14), ForeColor = Theme.Accent, BackColor = Theme.Card, AutoSize = true, Margin = new Padding(6, 12, 0, 0) };
            var un = new RoundButton("إلغاء التثبيت", Theme.Red) { Glyph = "", Size = new Size(170, 40), Margin = new Padding(6, 2, 6, 0) };
            var rf = new RoundButton("تحديث", Theme.Card2) { Glyph = "", Size = new Size(120, 40), Margin = new Padding(6, 2, 6, 0) };
            var cnt = new Label { Text = "", ForeColor = Theme.Sub, BackColor = Theme.Card, Font = Theme.F(10.5f), AutoSize = true, Margin = new Padding(10, 12, 6, 0) };
            flow.Controls.AddRange(new Control[] { srch, search, un, rf, cnt });
            bar.Controls.Add(flow);
            col.Controls.Add(bar);

            var lc = new Card { Height = 560, Padding = new Padding(6) };
            var lv = UI.List("البرنامج", "الناشر", "الإصدار", "الحجم", "تاريخ التثبيت");
            lv.Columns[0].Width = 380; lv.Columns[1].Width = 240; lv.Columns[2].Width = 130; lv.Columns[3].Width = 110; lv.Columns[4].Width = 130;
            lc.Controls.Add(lv);
            col.Controls.Add(lc);

            List<ProgramItem> all = new List<ProgramItem>();
            Action render = () =>
            {
                string q = search.Text.Trim();
                lv.BeginUpdate();
                lv.Items.Clear();
                foreach (var p in all)
                {
                    if (q.Length > 0 && p.Name.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 && p.Publisher.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    lv.Items.Add(new ListViewItem(new[] { p.Name, p.Publisher, p.Version, p.SizeMB > 0 ? Engineer.Size(p.SizeMB) : "", p.InstallDate }) { Tag = p });
                }
                lv.EndUpdate();
                cnt.Text = all.Count + " برنامج مثبت";
            };
            Action load = () =>
            {
                cnt.Text = "جارٍ التحميل…";
                Task.Run(() =>
                {
                    var list = Lists.Programs();
                    try { BeginInvoke(new Action(() => { if (lv.IsDisposed) return; all = list; render(); })); } catch { }
                });
            };
            search.TextChanged += (s, e) => render();
            rf.Click += (s, e) => load();
            un.Click += (s, e) =>
            {
                if (lv.SelectedItems.Count == 0) { Program.Info("حدّد برنامجاً من القائمة أولاً"); return; }
                var p = (ProgramItem)lv.SelectedItems[0].Tag;
                if (!Program.Ask("إلغاء تثبيت «" + p.Name + "»؟\n\nستظهر نافذة إلغاء التثبيت الخاصة بالبرنامج — اتبع خطواتها.", "إلغاء التثبيت")) return;
                try { Lists.Uninstall(p.Id); SetStatus("بدأ إلغاء تثبيت " + p.Name, Theme.Accent); }
                catch (Exception ex) { Program.Info("تعذّر بدء إلغاء التثبيت: " + ex.Message); }
            };
            lv.DoubleClick += (s, e) => un.PerformClickSafe();
            load();
        }

        // ======================= حماية الجهاز =======================
        void BuildSecurity(Column col)
        {
            PageHeader(col, "حماية الجهاز", "فحص الفيروسات وحذفها عبر Windows Defender الرسمي، وجدار الحماية", "");
            var row = Grid(new float[] { 50, 50 }, 250);
            var stc = new Card { Dock = DockStyle.Fill, Margin = new Padding(0) };
            var stt = UI.Lbl("حالة الحماية", 13, Color.White, true);
            stt.Height = 32;
            AddTop(stc, stt);
            if (Info == null)
            {
                var n = UI.Lbl("اضغط «فحص الآن» في الرئيسية لقراءة حالة الحماية.", 11, Theme.Sub);
                n.Dock = DockStyle.Fill;
                AddTop(stc, n);
            }
            else if (Info.DefAvailable)
            {
                AddTop(stc, new InfoLine("مكافحة الفيروسات", Info.DefEnabled ? "مفعّلة" : "متوقفة", Info.DefEnabled ? Theme.Green : Theme.Red, Info.DefEnabled ? "" : ""));
                AddTop(stc, new InfoLine("الحماية الفورية", Info.DefRealtime ? "مفعّلة" : "متوقفة", Info.DefRealtime ? Theme.Green : Theme.Red, Info.DefRealtime ? "" : ""));
                AddTop(stc, new InfoLine("عمر تعريفات الفيروسات", Info.SigAge + " يوم", Info.SigAge > 3 ? Theme.Orange : Theme.Green, ""));
                AddTop(stc, new InfoLine("آخر فحص سريع", Info.QuickAge > 10000 ? "لم يُجرَ" : "قبل " + Info.QuickAge + " يوم", Info.QuickAge > 14 ? Theme.Orange : Color.White, ""));
                AddTop(stc, new InfoLine("التهديدات المكتشفة", Info.Threats.ToString(), Info.Threats > 0 ? Theme.Red : Theme.Green, ""));
                AddTop(stc, new InfoLine("جدار الحماية", Info.FirewallOn ? "مفعّل" : "متوقف", Info.FirewallOn ? Theme.Green : Theme.Red, ""));
            }
            else
            {
                AddTop(stc, new InfoLine("Windows Defender", "غير متاح", Theme.Orange, ""));
                AddTop(stc, new InfoLine("برنامج الحماية المثبت", Info.AvProducts.Count > 0 ? Info.AvProducts[0] : "لا يوجد", Info.AvProducts.Count > 0 ? Theme.Green : Theme.Red, ""));
                AddTop(stc, new InfoLine("جدار الحماية", Info.FirewallOn ? "مفعّل" : "متوقف", Info.FirewallOn ? Theme.Green : Theme.Red, ""));
            }
            row.Controls.Add(stc, 0, 0);

            var act = new Card { Dock = DockStyle.Fill, Margin = new Padding(12, 0, 0, 0) };
            var actT = UI.Lbl("الإجراءات", 13, Color.White, true);
            actT.Height = 32;
            AddTop(act, actT);
            var ag = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, RightToLeft = RightToLeft.Yes, BackColor = Theme.Card };
            ag.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            ag.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            for (int i = 0; i < 3; i++) ag.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3f));
            Action<int, int, string, string, Color, string[]> ab = (c, r, text, glyph, color, acts) =>
            {
                var b = new RoundButton(text, color) { Glyph = glyph, Dock = DockStyle.Fill, Margin = new Padding(4) };
                b.Click += (s, e) => Run(text, acts);
                ag.Controls.Add(b, c, r);
            };
            ab(0, 0, "فحص سريع", "", Color.FromArgb(31, 190, 200), new[] { "defender_update", "defender_quick" });
            ab(1, 0, "فحص كامل", "", Color.FromArgb(20, 140, 160), new[] { "defender_update", "defender_full" });
            ab(0, 1, "تحديث التعريفات", "", Theme.Accent, new[] { "defender_update" });
            ab(1, 1, "حذف التهديدات", "", Theme.Red, new[] { "defender_remove" });
            ab(0, 2, "تفعيل الحماية الفورية", "", Theme.Green, new[] { "defender_enable_rt" });
            ab(1, 2, "تفعيل جدار الحماية", "", Theme.Green, new[] { "firewall_on" });
            AddTop(act, ag);
            row.Controls.Add(act, 1, 0);
            col.Controls.Add(row);

            SectionTitle(col, "التهديدات المسجلة");
            var lc = new Card { Height = 260, Padding = new Padding(6) };
            var lv = UI.List("التهديد", "الخطورة", "الحالة", "المسار");
            lv.Columns[0].Width = 320; lv.Columns[1].Width = 100; lv.Columns[2].Width = 140; lv.Columns[3].Width = 480;
            lc.Controls.Add(lv);
            col.Controls.Add(lc);
            Task.Run(() =>
            {
                var th = Lists.Threats();
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        if (lv.IsDisposed) return;
                        if (th.Count == 0) lv.Items.Add(new ListViewItem(new[] { "✔ لا توجد تهديدات مسجلة", "", "", "" }) { ForeColor = Theme.Green });
                        foreach (var t in th)
                            lv.Items.Add(new ListViewItem(new[] { t.Name, t.Severity, (t.Active ? "نشط" : "تمت معالجته") + (t.Executed ? " • تم تشغيله" : ""), t.Resource }) { ForeColor = t.Active ? Theme.Red : Theme.Sub });
                    }));
                }
                catch { }
            });
            col.Controls.Add(ActionRow("", "أمان Windows", "يفتح مركز أمان ويندوز الرسمي لمزيد من الإعدادات.", "فتح", Theme.Card2, () => Launch("windowsdefender:")));
        }

        // ======================= أدوات متقدمة =======================
        void BuildAdvanced(Column col)
        {
            PageHeader(col, "أدوات متقدمة", "بدء التشغيل، العمليات، الطاقة، وأدوات ويندوز للمحترفين", "");

            // بدء التشغيل
            SectionTitle(col, "برامج بدء التشغيل — أزل العلامة لتعطيل البرنامج (يمكن إرجاعه)");
            var sc = new Card { Height = 300, Padding = new Padding(6) };
            var slv = UI.List("البرنامج", "النطاق", "الأمر");
            slv.CheckBoxes = true;
            slv.Columns[0].Width = 260; slv.Columns[1].Width = 140; slv.Columns[2].Width = 640;
            sc.Controls.Add(slv);
            col.Controls.Add(sc);
            bool loading = true;
            Task.Run(() =>
            {
                var items = Lists.Startup();
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        if (slv.IsDisposed) return;
                        loading = true;
                        foreach (var it in items)
                            slv.Items.Add(new ListViewItem(new[] { it.Name, it.AllUsers ? "كل المستخدمين" : "المستخدم الحالي", it.Command }) { Tag = it, Checked = it.Enabled });
                        loading = false;
                    }));
                }
                catch { }
            });
            slv.ItemChecked += (s, e) =>
            {
                if (loading) return;
                var it = (StartupItem)e.Item.Tag;
                if (it.Enabled == e.Item.Checked) return;
                try
                {
                    Lists.ToggleStartup(it.Id, e.Item.Checked);
                    it.Enabled = e.Item.Checked;
                    SetStatus((it.Enabled ? "تم تفعيل " : "تم تعطيل ") + it.Name + " في بدء التشغيل", Theme.Green);
                }
                catch (Exception ex)
                {
                    loading = true;
                    e.Item.Checked = it.Enabled;
                    loading = false;
                    Program.Info("تعذّر التغيير: " + ex.Message);
                }
            };

            // العمليات
            SectionTitle(col, "العمليات الجارية (الأكثر استهلاكاً للذاكرة)");
            var pc = new Card { Height = 340, Padding = new Padding(6) };
            var pbar = new Panel { Dock = DockStyle.Top, Height = 48, BackColor = Theme.Card };
            var kill = new RoundButton("إيقاف البرنامج المحدد", Theme.Red) { Glyph = "", Size = new Size(210, 38), Location = new Point(6, 4) };
            var prf = new RoundButton("تحديث", Theme.Card2) { Glyph = "", Size = new Size(120, 38), Location = new Point(226, 4) };
            pbar.Controls.AddRange(new Control[] { kill, prf });
            var plv = UI.List("البرنامج", "الذاكرة", "رقم العملية", "النافذة");
            plv.Columns[0].Width = 260; plv.Columns[1].Width = 120; plv.Columns[2].Width = 110; plv.Columns[3].Width = 520;
            pc.Controls.Add(pbar);
            pc.Controls.Add(plv);
            plv.BringToFront();
            col.Controls.Add(pc);
            Action loadP = () => Task.Run(() =>
            {
                var ps = Lists.Processes().Take(60).ToList();
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        if (plv.IsDisposed) return;
                        plv.BeginUpdate();
                        plv.Items.Clear();
                        foreach (var p in ps)
                            plv.Items.Add(new ListViewItem(new[] { p.Name, Engineer.Size(p.MemMB), p.Pid.ToString(), p.Title }) { Tag = p, ForeColor = p.Protected ? Theme.Sub : p.MemMB > 1000 ? Theme.Orange : Color.White });
                        plv.EndUpdate();
                    }));
                }
                catch { }
            });
            prf.Click += (s, e) => loadP();
            kill.Click += (s, e) =>
            {
                if (plv.SelectedItems.Count == 0) { Program.Info("حدّد برنامجاً أولاً"); return; }
                var p = (ProcItem)plv.SelectedItems[0].Tag;
                if (p.Protected) { Program.Info("هذه عملية أساسية للنظام ولا يجوز إيقافها."); return; }
                if (!Program.Ask("إيقاف «" + p.Name + "» فوراً؟ أي عمل غير محفوظ فيه سيضيع.")) return;
                try { Lists.Kill(p.Pid); SetStatus("تم إيقاف " + p.Name, Theme.Green); loadP(); }
                catch (Exception ex) { Program.Info("تعذّر الإيقاف: " + ex.Message); }
            };
            loadP();

            // الطاقة
            SectionTitle(col, "الطاقة والأداء" + (Info != null && Info.PowerPlan != "" ? " — الوضع الحالي: " + Info.PowerPlan : ""));
            var pw = Grid(new float[] { 20, 20, 20, 20, 20 }, 56);
            Action<int, string, string, Color, Action> pb = (c, text, glyph, color, a) =>
            {
                var b = new RoundButton(text, color) { Glyph = glyph, Dock = DockStyle.Fill, Margin = new Padding(4) };
                b.Click += (s, e) => a();
                pw.Controls.Add(b, c, 0);
            };
            pb(0, "الأداء العالي", "", Theme.Orange, () => Run("الأداء العالي", "power_high"));
            pb(1, "الوضع المتوازن", "", Theme.Accent, () => Run("الوضع المتوازن", "power_balanced"));
            pb(2, "إعادة التشغيل", "", Theme.Card2, () => Run("إعادة التشغيل", "restart"));
            pb(3, "إيقاف التشغيل", "", Theme.Card2, () => Run("إيقاف التشغيل", "shutdown"));
            pb(4, "إلغاء الإيقاف", "", Theme.Card2, () => Run("إلغاء", "cancel_shutdown"));
            col.Controls.Add(pw);

            // أدوات ويندوز
            SectionTitle(col, "أدوات ويندوز للمحترفين");
            var tools = Grid(new float[] { 25, 25, 25, 25 }, 112);
            tools.RowCount = 2;
            tools.RowStyles.Clear();
            tools.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            tools.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            string[][] tl =
            {
                new[] { "مدير المهام", "", "taskmgr.exe" }, new[] { "إدارة الأجهزة", "", "devmgmt.msc" },
                new[] { "معلومات النظام", "", "msinfo32.exe" }, new[] { "عارض الأحداث", "", "eventvwr.msc" },
                new[] { "تحديث ويندوز", "", "ms-settings:windowsupdate" }, new[] { "إدارة الأقراص", "", "diskmgmt.msc" },
                new[] { "مراقب الموارد", "", "resmon.exe" }, new[] { "تقرير البطارية", "", "#battery" },
            };
            for (int i = 0; i < tl.Length; i++)
            {
                var t = tl[i];
                var b = new RoundButton(t[0], Theme.Card2) { Glyph = t[1], Dock = DockStyle.Fill, Margin = new Padding(4) };
                b.Click += (s, e) => { if (t[2] == "#battery") Run("تقرير البطارية", "battery_report"); else Launch(t[2]); };
                tools.Controls.Add(b, i % 4, i / 4);
            }
            col.Controls.Add(tools);
        }

        // ======================= التقارير =======================
        void BuildReports(Column col)
        {
            PageHeader(col, "التقارير", "تقرير المهندس الكامل، سجل الفحوصات، وتصدير التقرير", "");
            var top = new Card { Height = 120 };
            if (Rep == null)
            {
                var n = UI.Lbl("لا يوجد تقرير بعد — اضغط «فحص الآن».", 13, Theme.Sub);
                n.Dock = DockStyle.Fill;
                var b0 = new RoundButton("فحص الآن", Theme.Green) { Glyph = "", Dock = DockStyle.Left, Width = 180 };
                b0.Click += (s, e) => RunScan();
                top.Controls.Add(b0);
                top.Controls.Add(n);
                n.BringToFront();
            }
            else
            {
                var r = new ScoreRing { Dock = DockStyle.Right, Width = 110, Score = Rep.Score };
                var tx = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Card, Padding = new Padding(0, 0, 12, 0) };
                var v = UI.Lbl(Rep.Verdict, 16, Theme.ScoreColor(Rep.Score), true);
                v.Height = 36;
                var c = UI.Lbl("مشاكل خطيرة: " + Rep.Count(3) + "   •   تحذيرات: " + Rep.Count(2) + "   •   ملاحظات: " + Rep.Count(1), 11, Color.White);
                c.Height = 28;
                var d = UI.Lbl("تاريخ الفحص: " + Info.ScanTime.ToString("yyyy/MM/dd HH:mm") + "  •  " + Info.Manufacturer + " " + Info.Model, 10.5f, Theme.Sub);
                d.Height = 26;
                AddTop(tx, v);
                AddTop(tx, c);
                AddTop(tx, d);
                var bh = new Panel { Dock = DockStyle.Left, Width = 200, BackColor = Theme.Card };
                var exp = new RoundButton("تصدير التقرير", Theme.Accent) { Glyph = "", Size = new Size(185, 42), Location = new Point(4, 12) };
                exp.Click += (s, e) =>
                {
                    try { string p = Store.ExportReport(Info, Rep); SetStatus("تم حفظ التقرير على سطح المكتب", Theme.Green); }
                    catch (Exception ex) { Program.Info("تعذّر التصدير: " + ex.Message); }
                };
                var rs = new RoundButton("إعادة الفحص", Theme.Green) { Glyph = "", Size = new Size(185, 40), Location = new Point(4, 60) };
                rs.Click += (s, e) => RunScan();
                bh.Controls.Add(exp);
                bh.Controls.Add(rs);
                top.Controls.Add(r);
                top.Controls.Add(bh);
                top.Controls.Add(tx);
                tx.BringToFront();
            }
            col.Controls.Add(top);

            if (Rep != null)
            {
                SectionTitle(col, "تشخيص المهندس الكامل");
                if (Rep.Findings.Count == 0)
                {
                    var ok = new Card { Height = 60 };
                    var l = UI.Lbl("✔ لم أجد أي مشكلة. جهازك في حالة ممتازة!", 13, Theme.Green, true);
                    l.Dock = DockStyle.Fill;
                    ok.Controls.Add(l);
                    col.Controls.Add(ok);
                }
                foreach (var f in Rep.Findings) col.Controls.Add(FindingCard(f));

                SectionTitle(col, "مواصفات الجهاز التفصيلية");
                var spec = new Card { Height = 40 };
                Action<string, string> line = (k, v2) => AddTop(spec, new InfoLine(k, v2, Color.White));
                line("الاسم / المستخدم", Info.Name + " / " + Info.User);
                line("الشركة والموديل", Info.Manufacturer + " " + Info.Model);
                line("نظام التشغيل", Info.Os + " • إصدار " + Info.Build + " • " + Info.Arch);
                line("المعالج", Info.CpuName.Trim());
                line("الأنوية / المسارات / السرعة", Info.Cores + " / " + Info.Threads + " / " + Info.CpuMhz + " MHz");
                line("الذاكرة", Math.Round(Info.RamTotalMB / 1024.0, 1) + " GB • مستخدم " + Info.RamUsedPct + "%");
                foreach (var g in Info.Gpus) line("كرت الشاشة", g);
                foreach (var dk in Info.Disks) line("القرص " + dk.Name + " (" + dk.Format + ")", dk.FreeGB + " GB فارغة من " + dk.TotalGB + " GB");
                foreach (var p in Info.Phys) line("قرص فعلي", p.Model + " • " + p.Type + " • " + p.SizeGB + " GB • " + (p.Health == "healthy" ? "سليم" : p.Health == "warning" ? "تحذير" : p.Health == "unhealthy" ? "تالف" : "غير معروف"));
                if (Info.BatteryPresent) line("البطارية", Info.BatteryPct + "%" + (Info.Charging ? " (يشحن)" : "") + (Info.BatteryWear >= 0 ? " • التآكل " + Info.BatteryWear + "%" : ""));
                if (Info.TempC > 0) line("الحرارة", Info.TempC + "°م");
                line("مدة التشغيل", Engineer.Uptime(Info.UptimeSec));
                line("العمليات / بدء التشغيل", Info.ProcessCount + " / " + Info.StartupCount);
                line("وضع الطاقة", Info.PowerPlan);
                spec.Height = 26 + spec.Controls.Count * 30;
                col.Controls.Add(spec);
            }

            SectionTitle(col, "سجل الفحوصات السابقة");
            var hc = new Card { Height = 260, Padding = new Padding(6) };
            var hlv = UI.List("التاريخ", "الدرجة", "الملاحظات", "ملفات غير ضرورية");
            hlv.Columns[0].Width = 220; hlv.Columns[1].Width = 120; hlv.Columns[2].Width = 120; hlv.Columns[3].Width = 200;
            foreach (var h in Store.History())
                hlv.Items.Add(new ListViewItem(new[] { h.Time.ToString("yyyy/MM/dd  HH:mm"), h.Score + "/100", h.Issues.ToString(), Engineer.Size(h.JunkMB) }) { ForeColor = Theme.ScoreColor(h.Score) });
            hc.Controls.Add(hlv);
            col.Controls.Add(hc);
        }
    }

    static class ControlExt
    {
        public static void PerformClickSafe(this RoundButton b)
        {
            var m = typeof(Control).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            m?.Invoke(b, new object[] { EventArgs.Empty });
        }
    }
}

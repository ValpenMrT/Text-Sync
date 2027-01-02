// Text Sync - filmfönstret som öppnas med ▶ i listan: spelar klippet runt en rad med Windows egen mediespelare (WPF MediaElement).
// Texten ritas ovanpå av programmet och bränns inte in i klippet. Därför går det att byta mellan den synkade texten
// och originaltexten (t.ex. engelska) direkt, och en ändring i listan syns i fönstret utan att klippet görs om.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using Wpf = System.Windows;
using WpfControls = System.Windows.Controls;
using WpfMedia = System.Windows.Media;

namespace TextSync
{
    public enum PlayText { Synced, Original, Both }

    public class PlayerForm : Form
    {
        // så många sekunder kan spelas före och efter raden
        public static readonly int[] Margins = { 3, 5, 10, 20, 30, 60 };
        public const int StandardMargin = 5, StepMs = 5000, EndMs = 120;

        // Sparade inställningar: playmargin (sekunder) och playvolume (0–100). Okända värden ger standardvärdet.
        public static int ParseMargin(string s) { int v; return int.TryParse(s, out v) && Margins.Contains(v) ? v : StandardMargin; }
        public static int ParseVolume(string s) { int v; return int.TryParse(s, out v) && v >= 0 && v <= 100 ? v : 100; }

        // Texten som ska synas vid en viss tid i klippet (flera rader samtidigt visas under varandra)
        public static string TextAt(List<Cue> cues, double ms)
        {
            return cues == null ? "" : string.Join("\n", cues.Where(c => ms >= c.Start && ms < c.End).Select(c => c.Text));
        }

        // Raden längst ner och längst upp i bilden. Visas båda står originaltexten överst, så att de inte blandas ihop.
        public static void Lines(PlayText mode, string synced, string original, out string bottom, out string top)
        {
            bottom = mode == PlayText.Original ? original : synced;
            top = mode == PlayText.Both ? original : "";
        }

        readonly WpfControls.MediaElement media;
        readonly SubtitleView subs;
        readonly WpfControls.TextBlock note;
        readonly SlideBar seek, volBar;
        readonly Label timeLabel, volLabel;
        readonly Button playBtn;
        readonly RadioButton[] textBtns;
        readonly ComboBox marginCombo;
        readonly ToolTip tips = new ToolTip();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 40 };
        List<Cue> synced = new List<Cue>(), original = new List<Cue>();
        string clip;
        double clipStart, length = 1;      // klippets början i filmen och klippets längd (ms)
        bool ready, playing, ended, dragResume, hasOriginal;
        PlayText mode = PlayText.Synced;
        int savedVolume, seekTick;
        double rowFrom, rowTo;             // raden som spelas (ms från klippets början)
        public int ClipMargin;             // sekunder före och efter raden i klippet som visas

        public event Action<int> LengthChanged;      // användaren valde en annan längd
        public event Action<bool> Failed;            // Windows kunde inte spela klippet. true = mediespelaren saknas (Windows N)
        public bool Ready { get { return ready; } }
        public bool Playing { get { return playing; } }
        public double PositionMs { get { return media.Position.TotalMilliseconds; } }
        public PlayText Mode { get { return mode; } }

        public PlayerForm(Func<string, bool, Button> makeButton, Rectangle screen)
        {
            SuspendLayout();
            Text = "Text Sync"; Font = new Font("Segoe UI", 9.5F);
            BackColor = Theme.Card; ForeColor = Theme.Fg;
            ShowInTaskbar = false; MinimizeBox = false; StartPosition = FormStartPosition.Manual; KeyPreview = true;

            media = new WpfControls.MediaElement { LoadedBehavior = WpfControls.MediaState.Manual, UnloadedBehavior = WpfControls.MediaState.Manual, ScrubbingEnabled = true, Stretch = WpfMedia.Stretch.Uniform };
            subs = new SubtitleView { IsHitTestVisible = false, Style = SubStyle.Own ? SubStyle.Current : SubStyle.Recommended };
            note = new WpfControls.TextBlock { Foreground = WpfMedia.Brushes.White, FontSize = 20, TextWrapping = Wpf.TextWrapping.Wrap, TextAlignment = Wpf.TextAlignment.Center,
                HorizontalAlignment = Wpf.HorizontalAlignment.Center, VerticalAlignment = Wpf.VerticalAlignment.Center, Margin = new Wpf.Thickness(40), IsHitTestVisible = false };
            var grid = new WpfControls.Grid { Background = WpfMedia.Brushes.Black };
            grid.Children.Add(media); grid.Children.Add(subs); grid.Children.Add(note);
            grid.MouseLeftButtonDown += (s, e) => { Toggle(); seek.Focus(); };   // klick i bilden = paus, som i andra spelare
            media.MediaOpened += (s, e) =>
            {
                if (media.NaturalDuration.HasTimeSpan) length = Math.Max(1, media.NaturalDuration.TimeSpan.TotalMilliseconds);
                ready = true; note.Text = ""; ShowMark(); Tick();
            };
            media.MediaEnded += (s, e) => { media.Pause(); ended = true; SetPlaying(false); };
            media.MediaFailed += (s, e) =>
            {
                Log.Info("Windows mediespelare kunde inte spela klippet: " + (e.ErrorException != null ? e.ErrorException.Message : "okänt fel"));
                ready = false; SetPlaying(false);
                var f = Failed; bool missing = e.ErrorException is WpfMedia.InvalidWmpVersionException;
                if (f != null && IsHandleCreated) BeginInvoke(new Action(() => f(missing)));
            };
            var host = new ElementHost { Dock = DockStyle.Fill, TabStop = false, BackColor = Color.Black, Child = grid };

            seek = new SlideBar { Dock = DockStyle.Bottom, Height = 30, AccessibleName = "Plats i klippet" };
            seek.Dragging += on =>
            {
                if (!ready) return;
                if (on) { dragResume = playing || ended; media.Pause(); SetPlaying(false); }
                else if (dragResume && seek.Value < 1) Play();
            };
            seek.Changed += () => SeekTo(seek.Value * length);

            var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, Padding = new Padding(10, 2, 10, 8) };
            Func<string, int, string, Action, Button> btn = (text, w, tip, act) =>
            {
                var b = makeButton(text, false);
                b.Width = w; b.Margin = new Padding(0, 2, 6, 2);
                b.Click += (s, e) => { act(); seek.Focus(); };
                tips.SetToolTip(b, tip); bar.Controls.Add(b);
                return b;
            };
            btn("Från början", 100, "Spela klippet från början (Home)", Restart);
            btn("◀◀ 5 s", 76, "Hoppa 5 sekunder bakåt (vänsterpil)", () => Step(-StepMs)).AccessibleName = "Hoppa 5 sekunder bakåt";
            playBtn = btn("Paus", 76, "Paus eller spela (mellanslag, eller klicka i bilden)", Toggle);
            btn("5 s ▶▶", 76, "Hoppa 5 sekunder framåt (högerpil)", () => Step(StepMs)).AccessibleName = "Hoppa 5 sekunder framåt";
            timeLabel = new Label { AutoSize = true, Margin = new Padding(6, 9, 22, 0), ForeColor = Theme.Muted };
            bar.Controls.Add(timeLabel);

            // text, längd och ljud: varje grupp håller ihop när fönstret är smalt
            Func<string, FlowLayoutPanel> group = s =>
            {
                var g = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = new Padding(0, 0, 22, 0) };
                g.Controls.Add(new Label { Text = s, AutoSize = true, Margin = new Padding(0, 9, 6, 0) });
                bar.Controls.Add(g);
                return g;
            };
            var tg = group("Text:");
            textBtns = new RadioButton[3];
            for (int i = 0; i < 3; i++)
            {
                var m = (PlayText)i;
                var r = new RadioButton { Appearance = Appearance.Button, AutoSize = true, MinimumSize = new Size(76, 30), TextAlign = ContentAlignment.MiddleCenter, Margin = new Padding(0, 2, 4, 2),
                    Checked = i == 0, Cursor = Theme.Hand, UseMnemonic = false, FlatStyle = Theme.HC ? FlatStyle.System : FlatStyle.Flat };
                r.Click += (s, e) => { SetMode(m); seek.Focus(); };
                textBtns[i] = r; tg.Controls.Add(r);
            }
            var lg = group("Längd:");
            marginCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160, Margin = new Padding(0, 4, 0, 0), AccessibleName = "Så mycket spelas före och efter raden" };
            foreach (int m in Margins) marginCombo.Items.Add(m + " s före och efter");
            marginCombo.SelectedIndex = Array.IndexOf(Margins, ParseMargin(Tools.GetSetting("playmargin", "")));
            marginCombo.SelectionChangeCommitted += (s, e) =>
            {
                int v = Margins[marginCombo.SelectedIndex];
                seek.Focus();   // annars ändrar nästa piltangent längden i stället för att hoppa i filmen
                if (v == ClipMargin) return;
                Tools.SetSetting("playmargin", v.ToString());
                var h = LengthChanged; if (h != null) h(v);
            };
            tips.SetToolTip(marginCombo, "Så mycket av filmen spelas före och efter raden. Längre klipp tar längre tid att förbereda. Valet sparas.");
            lg.Controls.Add(marginCombo);
            var vg = group("Ljud:");
            savedVolume = ParseVolume(Tools.GetSetting("playvolume", ""));
            volBar = new SlideBar { Width = 130, Height = 30, Margin = new Padding(0, 2, 4, 0), Value = savedVolume / 100.0, AccessibleName = "Ljudvolym", Step = 0.05 };
            volLabel = new Label { AutoSize = true, Margin = new Padding(0, 9, 0, 0) };
            volBar.Changed += ShowVolume;
            volBar.Dragging += on => { if (!on) { SaveVolume(); seek.Focus(); } };
            tips.SetToolTip(volBar, "Ljudvolym (pil upp och pil ner). Sparas till nästa gång.");
            vg.Controls.Add(volBar); vg.Controls.Add(volLabel);

            Controls.Add(host); Controls.Add(seek); Controls.Add(bar);
            ShowVolume();
            SetLabels("Synkad text", "Originaltext", null);
            AutoScaleDimensions = new SizeF(96F, 96F); AutoScaleMode = AutoScaleMode.Dpi;
            ResumeLayout(true);

            // bilden blir tre fjärdedelar av skärmens bredd (16:9), men fönstret ryms alltid på skärmen
            Load += (s, e) =>
            {
                int w = Math.Min(MainForm.PlayWidth(screen.Width), screen.Width - 40);
                int ctl = seek.Height + bar.GetPreferredSize(new Size(w, 0)).Height;
                int h = Math.Min(w * 9 / 16 + ctl, screen.Height - 60);
                ClientSize = new Size(Math.Min(w, Math.Max(640, (h - ctl) * 16 / 9)), h);
                Location = new Point(screen.Left + Math.Max(0, (screen.Width - Width) / 2), screen.Top + Math.Max(0, (screen.Height - Height) / 2));
                MinimumSize = new Size(Math.Min(560 * DeviceDpi / 96, screen.Width), Math.Min(420 * DeviceDpi / 96, screen.Height));
                seek.Focus();
            };
            timer.Tick += (s, e) => Tick();
            timer.Start();
        }

        // ---- klippet
        // Visas medan ffmpeg klipper ut stället, eller när det inte gick
        public void ShowNote(string title, string text)
        {
            Text = title;
            CloseClip();
            note.Text = text; timeLabel.Text = ""; seek.Value = 0;
            seek.MarkFrom = seek.MarkTo = 0;
        }

        // Öppnar klippet och börjar spela. start = klippets början i filmen, rowStart och rowEnd = radens tider i filmen (ms).
        public void Open(string file, double start, double durMs, double rowStart, double rowEnd)
        {
            CloseClip();
            clip = file; clipStart = start; length = Math.Max(1, durMs);
            rowFrom = rowStart - start; rowTo = rowEnd - start; ShowMark();
            note.Text = "";
            media.Source = new Uri(file);
            Play();
        }

        // Det gröna strecket under reglaget. Räknas om när klippets riktiga längd är känd (filmen kan ta slut före klippet).
        void ShowMark() { seek.MarkFrom = rowFrom / length; seek.MarkTo = rowTo / length; seek.Invalidate(); }

        // Texterna med tider räknade från klippets början. Anropas också när en rad ändras i listan.
        public void SetCues(List<Cue> syncedCues, List<Cue> originalCues)
        {
            synced = syncedCues ?? new List<Cue>(); original = originalCues ?? new List<Cue>();
            ShowText();
        }

        // Namnen på knapparna. why = varför det inte finns någon originaltext att visa, annars null.
        public void SetLabels(string syncedName, string originalName, string why)
        {
            textBtns[0].Text = syncedName; textBtns[1].Text = originalName; textBtns[2].Text = "Båda";
            hasOriginal = why == null;
            for (int i = 1; i < 3; i++) textBtns[i].Enabled = hasOriginal;
            tips.SetToolTip(textBtns[0], "Visa texten du synkar (T växlar)");
            tips.SetToolTip(textBtns[1], "Visa texten som står under Referens i listan (T växlar)");
            tips.SetToolTip(textBtns[2], "Visar båda texterna samtidigt. Originaltexten är gul (T växlar)");
            // en avstängd knapp visar ingen tipsruta: förklaringen läggs på gruppen runt knapparna
            tips.SetToolTip(textBtns[0].Parent, why);
            SetMode(hasOriginal ? mode : PlayText.Synced);
        }

        public void SetMode(PlayText m)
        {
            mode = m;
            for (int i = 0; i < 3; i++) textBtns[i].Checked = i == (int)m;
            StyleText(); ShowText();
        }

        // Den valda knappen är blå, som Synka (i högkontrast visar Windows vilken som är nedtryckt)
        public void StyleText()
        {
            if (Theme.HC) return;
            foreach (var r in textBtns)
            {
                r.BackColor = r.Checked ? Theme.Accent : Theme.BtnBg;
                r.ForeColor = r.Checked ? Color.White : Theme.Fg;
                r.FlatAppearance.BorderColor = r.Checked ? Theme.Accent : Theme.BtnBorder;
                r.FlatAppearance.CheckedBackColor = Theme.Accent;
                r.FlatAppearance.MouseOverBackColor = r.Checked ? Theme.AccentHover : Theme.BtnHover;
            }
        }

        public void Play()
        {
            if (clip == null) return;
            if (ended) { media.Position = TimeSpan.Zero; seekTick = Environment.TickCount; ended = false; }
            media.Play(); SetPlaying(true);
        }
        public void Toggle()
        {
            if (clip == null) return;
            if (playing) { media.Pause(); SetPlaying(false); } else Play();
        }
        public void Restart() { if (clip == null) return; SeekTo(0); Play(); }
        // Efter slutet fortsätter klippet att spela när man hoppar bakåt. Är det pausat förblir det pausat.
        public void Step(double ms)
        {
            if (!ready) return;
            bool again = ended && ms < 0;
            SeekTo((ended ? length : PositionMs) + ms);
            if (again) Play();
        }

        void SeekTo(double ms)
        {
            if (!ready) return;
            ms = Math.Max(0, Math.Min(length, ms));
            ended = ms >= length - EndMs; seekTick = Environment.TickCount;
            media.Position = TimeSpan.FromMilliseconds(Math.Min(ms, Math.Max(0, length - EndMs)));
            if (ended) media.Pause();
            SetPlaying(playing && !ended);
            Tick();
        }

        void SetPlaying(bool on) { playing = on; playBtn.Text = on ? "Paus" : ended ? "Spela igen" : "Spela"; }

        void Tick()
        {
            if (!ready) return;
            // pausa strax före slutet: har Windows spelare väl stannat vid slutet glömmer den platsen man hoppar till och börjar om från 0
            // (strax efter ett hopp kan Position ännu visa den gamla platsen)
            if (playing && PositionMs >= length - EndMs && unchecked(Environment.TickCount - seekTick) > 400) { media.Pause(); ended = true; SetPlaying(false); }
            double p = ended ? length : Math.Min(length, PositionMs);
            if (!seek.IsDragging) seek.Value = p / length;
            string t = Srt.FormatTime(clipStart + p).Substring(0, 8) + "   (" + (int)(p / 1000) + " av " + (int)Math.Round(length / 1000) + " s)";
            if (timeLabel.Text != t) timeLabel.Text = t;
            ShowText();
        }

        void ShowText()
        {
            string bottom = "", top = "", raised = "";
            if (ready)
            {
                double p = PositionMs;
                // rader med {\an8} i filen visas överst, som i andra spelare
                Lines(mode, TextAt(synced.Where(c => !IsTop(c)).ToList(), p), TextAt(original, p), out bottom, out top);
                if (mode != PlayText.Original) raised = TextAt(synced.Where(IsTop).ToList(), p);
            }
            subs.Set(bottom, top, raised, mode == PlayText.Original);
        }
        static readonly Regex TopTag = new Regex(@"^\s*(?:<[^<>]*>)*\{\\an[789]\}");
        public static bool IsTop(Cue c) { return TopTag.IsMatch(c.Text); }
        // Ändrat i dialogen Textens utseende medan filmfönstret är öppet
        public void SetStyle(SubStyle s) { subs.Style = s; }

        void ShowVolume()
        {
            media.Volume = volBar.Value;
            volLabel.Text = (int)Math.Round(volBar.Value * 100) + " %";
        }
        void SaveVolume()
        {
            int v = (int)Math.Round(volBar.Value * 100);
            if (v == savedVolume) return;
            savedVolume = v; Tools.SetSetting("playvolume", v.ToString());
        }

        void CloseClip()
        {
            ready = false; ended = false; SetPlaying(false);
            subs.Set("", "", "", false);
            string old = clip; clip = null;
            media.Stop(); media.Close(); media.Source = null;
            if (old == null) return;
            // spelaren släpper filen en stund efter Close: försök några gånger (rester rensas vid en senare start, Program.CleanupTemp)
            Task.Run(() =>
            {
                for (int i = 0; i < 20 && File.Exists(old); i++) { try { File.Delete(old); } catch { Thread.Sleep(250); } }
            });
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys k)
        {
            if (k == Keys.Escape && !marginCombo.DroppedDown) { Close(); return true; }
            if (marginCombo.Focused) return base.ProcessCmdKey(ref msg, k);   // listan behöver piltangenterna själv
            if (k == Keys.Space && ActiveControl is ButtonBase) return base.ProcessCmdKey(ref msg, k);   // en knapp man har tabbat till
            if (volBar.Focused && (k == Keys.Left || k == Keys.Right)) { volBar.Nudge(k == Keys.Right ? 1 : -1); return true; }
            switch (k)
            {
                case Keys.Space: Toggle(); return true;
                case Keys.Left: Step(-StepMs); return true;
                case Keys.Right: Step(StepMs); return true;
                case Keys.Home: Restart(); return true;
                case Keys.Up: case Keys.Down: volBar.Nudge(k == Keys.Up ? 1 : -1); return true;
                case Keys.T: if (hasOriginal) SetMode((PlayText)(((int)mode + 1) % 3)); return true;
            }
            return base.ProcessCmdKey(ref msg, k);
        }

        // En dialog i huvudfönstret (t.ex. Ändra rad) stänger av det här fönstret så länge. Pausa då, annars går filmen inte att tysta.
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x000A && m.WParam == IntPtr.Zero && playing) Toggle();   // WM_ENABLE
            base.WndProc(ref m);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop(); timer.Dispose();
            SaveVolume(); CloseClip();
            tips.Dispose();
            base.OnFormClosed(e);
        }
    }

    // Undertexten ovanpå bilden, med utseendet i Style (dialogen Textens utseende). Originaltexten är ljusgul, så att det syns vilken text som visas.
    class SubtitleView : Wpf.FrameworkElement
    {
        string bottom = "", top = "", raised = ""; bool bottomIsOriginal;
        SubStyle style = SubStyle.Recommended;
        public new SubStyle Style { get { return style; } set { style = value; InvalidateVisual(); } }
        static readonly WpfMedia.Brush Yellow = Freeze(new WpfMedia.SolidColorBrush(WpfMedia.Color.FromRgb(255, 236, 140)));
        static WpfMedia.Brush Freeze(WpfMedia.Brush b) { b.Freeze(); return b; }

        // bottomText = den valda texten (på platsen i Style), topText = originaltexten när båda visas, raisedText = rader som filen själv lägger överst
        public void Set(string bottomText, string topText, string raisedText, bool originalAtBottom)
        {
            if (bottomText == bottom && topText == top && raisedText == raised && originalAtBottom == bottomIsOriginal) return;
            bottom = bottomText; top = topText; raised = raisedText; bottomIsOriginal = originalAtBottom;
            InvalidateVisual();
        }

        // Tar bort taggarna och säger var texten är kursiv (start, längd)
        public static string Italics(string text, List<Tuple<int, int>> ranges)
        {
            text = Regex.Replace(text, @"\{\\[^{}]*\}", "");   // koder som {\an8}
            var sb = new StringBuilder(); int from = -1, pos = 0;
            foreach (Match m in Regex.Matches(text, @"</?(i|b|u|s|font)\b[^>]*>", RegexOptions.IgnoreCase))
            {
                sb.Append(text, pos, m.Index - pos); pos = m.Index + m.Length;
                if (m.Value.Equals("<i>", StringComparison.OrdinalIgnoreCase)) { if (from < 0) from = sb.Length; }
                else if (m.Value.Equals("</i>", StringComparison.OrdinalIgnoreCase) && from >= 0) { if (sb.Length > from) ranges.Add(Tuple.Create(from, sb.Length - from)); from = -1; }
            }
            sb.Append(text, pos, text.Length - pos);
            if (from >= 0 && sb.Length > from) ranges.Add(Tuple.Create(from, sb.Length - from));
            return sb.ToString();
        }

        protected override void OnRender(WpfMedia.DrawingContext dc)
        {
            // står den valda texten överst läggs originaltexten längst ner, så att de inte hamnar på varandra
            bool up = style.Align >= 7;
            double used = Draw(dc, bottom, style.Align, bottomIsOriginal ? Yellow : null, 0);
            double topUsed = Draw(dc, top, up ? 2 : 8, Yellow, 0);
            Draw(dc, raised, 8, null, up ? used : topUsed);
        }

        // Ritar texten och returnerar höjden den tog. align som i SubStyle, fill = null ger färgen i Style, skip = plats som redan är upptagen vid kanten.
        double Draw(WpfMedia.DrawingContext dc, string raw, int align, WpfMedia.Brush fill, double skip)
        {
            if (string.IsNullOrEmpty(raw) || ActualWidth < 50 || ActualHeight < 50) return 0;
            var it = new List<Tuple<int, int>>();
            string text = Italics(raw, it);
            if (text.Trim().Length == 0) return 0;
            if (fill == null) fill = Freeze(new WpfMedia.SolidColorBrush(WpfMedia.Color.FromRgb(style.Color.R, style.Color.G, style.Color.B)));
            double unit = Math.Min(ActualHeight, ActualWidth * 9 / 16) / SubStyle.PlayH;   // en enhet i ASS
            var face = new WpfMedia.Typeface(new WpfMedia.FontFamily(style.Font), style.Italic ? Wpf.FontStyles.Italic : Wpf.FontStyles.Normal, style.Bold ? Wpf.FontWeights.Bold : Wpf.FontWeights.Normal, Wpf.FontStretches.Normal);
            // storleken i ASS är hela radens höjd, i WPF typsnittets fyrkant
            WpfMedia.GlyphTypeface gt; double cell = face.TryGetGlyphTypeface(out gt) && gt.Height > 0.5 ? gt.Height : 1.15;
            double size = Math.Max(9, SubStyle.BaseSize * style.Size / 100.0 * unit / cell);
#pragma warning disable 618
            var ft = new WpfMedia.FormattedText(text, CultureInfo.CurrentCulture, Wpf.FlowDirection.LeftToRight, face, size, fill);
#pragma warning restore 618
            foreach (var r in it) ft.SetFontStyle(Wpf.FontStyles.Italic, r.Item1, r.Item2);
            int col = (align - 1) % 3, row = (align - 1) / 3;
            ft.MaxTextWidth = ActualWidth * 0.9;
            ft.TextAlignment = col == 0 ? Wpf.TextAlignment.Left : col == 2 ? Wpf.TextAlignment.Right : Wpf.TextAlignment.Center;
            double edge = ActualHeight * style.Margin / 100 + skip;
            double y = row == 0 ? ActualHeight - edge - ft.Height : row == 2 ? edge : (ActualHeight - ft.Height) / 2;
            var at = new Wpf.Point(ActualWidth * 0.05, Math.Max(0, Math.Min(ActualHeight - ft.Height, y)));
            if (style.Edge == TextEdge.Box)
            {
                var box = ft.BuildHighlightGeometry(at);
                if (box != null) dc.DrawGeometry(WpfMedia.Brushes.Black, new WpfMedia.Pen(WpfMedia.Brushes.Black, 16 * unit), box);
                dc.DrawText(ft, at);
                return ft.Height;
            }
            var g = ft.BuildGeometry(at);
            if (style.Edge == TextEdge.Shadow)
            {
                var sh = g.Clone(); sh.Transform = new WpfMedia.TranslateTransform(4 * unit, 4 * unit);
                dc.PushOpacity(0.5); dc.DrawGeometry(WpfMedia.Brushes.Black, new WpfMedia.Pen(WpfMedia.Brushes.Black, 8 * unit) { LineJoin = WpfMedia.PenLineJoin.Round }, sh); dc.Pop();
            }
            dc.DrawGeometry(null, new WpfMedia.Pen(WpfMedia.Brushes.Black, Math.Max(2, 8 * unit)) { LineJoin = WpfMedia.PenLineJoin.Round }, g);
            dc.DrawGeometry(fill, null, g);
            return ft.Height;
        }
    }

    // Ett reglage som följer programmets färger: klick hoppar direkt dit man klickar. Används för platsen i klippet och för volymen.
    public class SlideBar : Control
    {
        double val; bool drag;
        public double MarkFrom, MarkTo;      // markerad del (raden man klickade på), 0–1
        public double Step = 0.05;
        public event Action Changed;         // användaren flyttade reglaget
        public event Action<bool> Dragging;  // true när musknappen trycks ner, false när den släpps
        public bool IsDragging { get { return drag; } }

        public SlideBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
            TabStop = true; Cursor = Theme.Hand; AccessibleRole = AccessibleRole.Slider;
        }

        public double Value
        {
            get { return val; }
            set { value = Math.Max(0, Math.Min(1, value)); if (value == val) return; val = value; Invalidate(); }
        }

        int Pad { get { return Math.Max(8, Height / 3); } }
        void MoveTo(int x)
        {
            Value = (x - Pad) / (double)Math.Max(1, Width - 2 * Pad);
            var h = Changed; if (h != null) h();
        }
        // ett steg med tangentbordet: räknas som en hel flytt, så att värdet sparas
        public void Nudge(int dir)
        {
            Value = Math.Round((val + dir * Step) / Step) * Step;
            var h = Changed; if (h != null) h();
            var d = Dragging; if (d != null) d(false);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus(); drag = true;
            var d = Dragging; if (d != null) d(true);
            MoveTo(e.X);
        }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (drag) MoveTo(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); EndDrag(); }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) EndDrag(); }
        void EndDrag() { if (!drag) return; drag = false; var d = Dragging; if (d != null) d(false); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int p = Pad, w = Width - 2 * p, th = Math.Max(4, Height / 7), y = (Height - th) / 2;
            float x = p + (float)(val * w);
            Color line = Theme.HC ? SystemColors.ControlDark : Theme.BtnBorder, fill = Theme.Accent;
            using (var b = new SolidBrush(line)) g.FillRectangle(b, p, y, w, th);
            using (var b = new SolidBrush(fill)) g.FillRectangle(b, p, y, x - p, th);
            if (MarkTo > MarkFrom)
            {
                float a = p + (float)(Math.Max(0, MarkFrom) * w), z = p + (float)(Math.Min(1, MarkTo) * w);
                using (var b = new SolidBrush(Theme.HC ? SystemColors.WindowText : Theme.TlSynced)) g.FillRectangle(b, a, y + th + 2, z - a, Math.Max(2, th / 2));
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float r = Height * 0.24f;
            using (var b = new SolidBrush(fill)) g.FillEllipse(b, x - r, Height / 2f - r, 2 * r, 2 * r);
            if (Focused && ShowFocusCues) using (var pen = new Pen(Theme.Fg)) g.DrawEllipse(pen, x - r - 2, Height / 2f - r - 2, 2 * r + 4, 2 * r + 4);
        }
    }
}

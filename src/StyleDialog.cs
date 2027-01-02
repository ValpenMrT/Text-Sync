// Text Sync - dialogen Textens utseende: typsnitt, storlek, stil, färg och plats, med förhandsvisning
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using Wpf = System.Windows;
using WpfControls = System.Windows.Controls;
using WpfMedia = System.Windows.Media;

namespace TextSync
{
    public class StyleDialog : Form
    {
        readonly RadioButton playerBtn, ownBtn;
        readonly ComboBox fontCombo, colorCombo, edgeCombo, placeCombo;
        readonly NumericUpDown sizeNum, marginNum;
        readonly Button std;
        readonly CheckBox boldCheck, italicCheck;
        readonly Label fontNote;
        readonly TableLayoutPanel fields;
        readonly SubtitleView view;
        readonly string sample;
        static readonly int[] PlaceOrder = { 2, 1, 3, 8, 7, 9, 5, 4, 6 };   // den vanligaste platsen först
        const string OtherColor = "Annan färg…";
        Color color, custom;   // custom = den egna färgen i listan
        bool quiet;

        public bool Own { get { return ownBtn.Checked; } }
        public SubStyle Style
        {
            get
            {
                return SubStyle.Parse(new SubStyle { Font = (string)fontCombo.SelectedItem, Size = (int)sizeNum.Value, Bold = boldCheck.Checked, Italic = italicCheck.Checked, Color = color,
                    Edge = (TextEdge)edgeCombo.SelectedIndex, Align = PlaceOrder[placeCombo.SelectedIndex], Margin = (int)marginNum.Value }.ToSetting());
            }
        }

        // info = utseendet i filen i ruta 2 (null = ingen fil vald), sampleText = en rad ur den som visas i förhandsvisningen
        public StyleDialog(bool own, SubStyle style, StyleInfo info, string sampleText)
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F); AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Textens utseende"; Font = new Font("Segoe UI", 9.5F);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent; BackColor = Theme.Card; ForeColor = Theme.Fg;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            sample = string.IsNullOrWhiteSpace(sampleText) ? "Så här ser texten ut i filmen.\n<i>Och så här ser kursiv text ut.</i>" : sampleText;
            Color muted = Theme.Dark ? Theme.Muted : SystemColors.GrayText;
            Func<string, int, Label> note = (s, left) => new Label { Text = s, AutoSize = true, ForeColor = muted, MaximumSize = new Size(560 - left, 0), Margin = new Padding(left, 0, 0, 6), UseMnemonic = false };

            var t = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Padding = new Padding(16, 12, 16, 12) };
            t.Controls.Add(new Label { Text = "Texten du synkar", AutoSize = true, Font = new Font("Segoe UI Semibold", 10F), Margin = new Padding(0, 0, 0, 2) });
            t.Controls.Add(note(info != null ? info.Text : "Ingen undertext är vald i ruta 2 än.", 0));

            view = new SubtitleView();
            var grid = new WpfControls.Grid { Background = new WpfMedia.LinearGradientBrush(WpfMedia.Color.FromRgb(70, 96, 122), WpfMedia.Color.FromRgb(150, 128, 104), 90) };
            grid.Children.Add(view);
            t.Controls.Add(new ElementHost { Size = new Size(560, 180), Margin = new Padding(0, 4, 0, 6), Child = grid, TabStop = false, AccessibleName = "Förhandsvisning" });

            playerBtn = new RadioButton { Text = "&Spelaren bestämmer, sparas som SRT (rekommenderas)", AutoSize = true, Checked = !own, Margin = new Padding(0, 2, 0, 0) };
            ownBtn = new RadioButton { Text = "&Eget utseende, sparas som ASS", AutoSize = true, Checked = own, Margin = new Padding(0, 2, 0, 0) };
            t.Controls.Add(playerBtn);
            t.Controls.Add(note("Fungerar överallt, också på TV. Storlek och typsnitt ändrar du i spelaren.", 20));
            t.Controls.Add(ownBtn);
            t.Controls.Add(note("Utseendet följer med filen och visas i till exempel VLC, Kodi och mpv. Många TV-apparater visar det inte, eller visar inte texten alls.", 20));

            fields = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 4, Margin = new Padding(20, 2, 0, 0) };
            Func<string, Label> lab = s => new Label { Text = s, AutoSize = true, Margin = new Padding(0, 7, 8, 0) };
            Func<int, string, ComboBox> combo = (w, name) => new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = w, Margin = new Padding(0, 3, 18, 3), AccessibleName = name };
            fontCombo = combo(200, "Typsnitt");
            using (var inst = new System.Drawing.Text.InstalledFontCollection())
                fontCombo.Items.AddRange(inst.Families.Select(f => f.Name).Where(n => n.Length > 0 && n[0] != '@').Distinct().Cast<object>().ToArray());
            sizeNum = new NumericUpDown { Minimum = SubStyle.MinSize, Maximum = SubStyle.MaxSize, Increment = 5, Width = 64, Margin = new Padding(0, 3, 0, 3), AccessibleName = "Storlek i procent" };
            colorCombo = combo(200, "Färg");
            edgeCombo = combo(200, "Kant"); edgeCombo.Items.AddRange(SubStyle.EdgeNames.Select(Cap).Cast<object>().ToArray());
            placeCombo = combo(200, "Plats"); placeCombo.Items.AddRange(PlaceOrder.Select(a => Cap(SubStyle.Place(a))).Cast<object>().ToArray());
            marginNum = new NumericUpDown { Minimum = 0, Maximum = SubStyle.MaxMargin, Width = 64, Margin = new Padding(0, 3, 0, 3), AccessibleName = "Avstånd till kanten i procent av bildens höjd" };
            boldCheck = new CheckBox { Text = "&Fetstil", AutoSize = true, Margin = new Padding(0, 5, 12, 0) };
            italicCheck = new CheckBox { Text = "&Kursiv", AutoSize = true, Margin = new Padding(0, 5, 0, 0) };
            var look = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = new Padding(0) };
            look.Controls.Add(boldCheck); look.Controls.Add(italicCheck);
            fields.Controls.Add(lab("&Typsnitt:"), 0, 0); fields.Controls.Add(fontCombo, 1, 0);
            fields.Controls.Add(lab("St&orlek (%):"), 2, 0); fields.Controls.Add(sizeNum, 3, 0);
            fields.Controls.Add(lab("F&ärg:"), 0, 1); fields.Controls.Add(colorCombo, 1, 1);
            fields.Controls.Add(lab("Stil:"), 2, 1); fields.Controls.Add(look, 3, 1);
            fields.Controls.Add(lab("Ka&nt:"), 0, 2); fields.Controls.Add(edgeCombo, 1, 2);
            fields.Controls.Add(lab("&Plats:"), 0, 3); fields.Controls.Add(placeCombo, 1, 3);
            fields.Controls.Add(lab("A&vstånd till kanten (%):"), 2, 3); fields.Controls.Add(marginNum, 3, 3);
            foreach (Control c in fields.Controls) c.Anchor = AnchorStyles.Left;   // annars hamnar sifferrutorna snett vid hög skalning
            t.Controls.Add(fields);
            fontNote = note("", 20); t.Controls.Add(fontNote);

            var quick = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = new Padding(0) };
            std = new Button { Text = "&Rekommenderat utseende", Width = 180, Height = 30, Margin = new Padding(0, 0, 8, 0) };
            std.Click += (s, e) => { Put(SubStyle.Recommended); };
            quick.Controls.Add(std);
            if (info != null && info.Style != null)
            {
                var from = new Button { Text = "Som i f&ilen", Width = 100, Height = 30, Margin = new Padding(0) };
                from.Click += (s, e) => { Put(info.Style); ownBtn.Checked = true; };
                quick.Controls.Add(from);
            }

            var ok = new Button { Text = "OK", Width = 90, Height = 30, DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Avbryt", Width = 90, Height = 30, DialogResult = DialogResult.Cancel };
            var btns = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Anchor = AnchorStyles.Right, Margin = new Padding(0) };
            btns.Controls.Add(ok); btns.Controls.Add(cancel);
            var bottom = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, Dock = DockStyle.Top, Margin = new Padding(0, 6, 0, 0) };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.Controls.Add(quick, 0, 0); bottom.Controls.Add(btns, 1, 0);
            t.Controls.Add(bottom);
            Controls.Add(t);
            AcceptButton = ok; CancelButton = cancel;

            Put(style);
            ownBtn.CheckedChanged += (s, e) => Show2();
            foreach (var c in new[] { fontCombo, edgeCombo, placeCombo }) c.SelectedIndexChanged += (s, e) => Show2();
            foreach (var n in new[] { sizeNum, marginNum }) n.ValueChanged += (s, e) => Show2();
            foreach (var c in new[] { boldCheck, italicCheck }) c.CheckedChanged += (s, e) => Show2();
            colorCombo.SelectionChangeCommitted += (s, e) => PickColor();
            colorCombo.SelectedIndexChanged += (s, e) =>   // också med tangentbordet
            {
                if (quiet || colorCombo.SelectedIndex < 0 || (string)colorCombo.SelectedItem == OtherColor) return;
                color = colorCombo.SelectedIndex < SubStyle.Colors.Length ? SubStyle.ColorAt(colorCombo.SelectedIndex) : custom; Show2();
            };
            Theme.Apply(this, null);
            ResumeLayout(true);
            Show2();
        }

        static string Cap(string s) { return char.ToUpper(s[0]) + s.Substring(1); }

        // Fyller i fälten. Ett typsnitt som inte finns på datorn (ur en ASS-fil) läggs till i listan.
        void Put(SubStyle s)
        {
            quiet = true;
            int f = -1;
            for (int i = 0; i < fontCombo.Items.Count; i++) if (((string)fontCombo.Items[i]).Equals(s.Font, StringComparison.OrdinalIgnoreCase)) { f = i; break; }
            if (f < 0) { f = 0; fontCombo.Items.Insert(0, s.Font); }
            fontCombo.SelectedIndex = f;
            sizeNum.Value = s.Size; marginNum.Value = s.Margin; boldCheck.Checked = s.Bold; italicCheck.Checked = s.Italic;
            edgeCombo.SelectedIndex = (int)s.Edge; placeCombo.SelectedIndex = Array.IndexOf(PlaceOrder, s.Align);
            SetColor(s.Color);
            quiet = false;
            if (view != null) Show2();
        }

        void SetColor(Color c)
        {
            bool q = quiet; quiet = true;
            color = c;
            colorCombo.Items.Clear();
            colorCombo.Items.AddRange(SubStyle.Colors.Select(Cap).Cast<object>().ToArray());
            int at = Array.IndexOf(SubStyle.Colors, SubStyle.ColorName(c));
            if (at < 0) { at = colorCombo.Items.Count; custom = c; colorCombo.Items.Add("Egen (" + SubStyle.ColorName(c) + ")"); }
            colorCombo.Items.Add(OtherColor);
            colorCombo.SelectedIndex = at;
            quiet = q;
        }

        void PickColor()
        {
            if ((string)colorCombo.SelectedItem != OtherColor) return;
            using (var d = new ColorDialog { Color = color, FullOpen = true })
                SetColor(d.ShowDialog(this) == DialogResult.OK ? Color.FromArgb(255, d.Color) : color);
            Show2();
        }

        void Show2()
        {
            if (quiet) return;
            fields.Enabled = std.Enabled = ownBtn.Checked;
            var s = ownBtn.Checked ? Style : SubStyle.Recommended;
            bool missing = false;
            if (ownBtn.Checked) try { using (var f = new FontFamily(s.Font)) { } } catch (ArgumentException) { missing = true; }
            fontNote.Text = !ownBtn.Checked ? "Bilden visar ungefär hur spelare brukar visa texten." : missing ? "Typsnittet " + s.Font + " finns inte på den här datorn, så bilden visar ett annat."
                : "Saknas typsnittet på datorn där filmen spelas visar spelaren ett liknande.";
            view.Style = s;
            view.Set(sample, "", "", false);
        }
    }
}

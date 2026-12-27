// Text Sync - dialogen Inställningar: val som görs en gång och sparas till nästa gång
// (utseende, bildfrekvensfel, text för hörselskadade, formatering). Metod och Synka står kvar i huvudfönstret.
using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

namespace TextSync
{
    public class SettingsDialog : Form
    {
        readonly ComboBox themeCombo;
        readonly CheckBox fpsCheck, hiCheck, plainCheck, meaningCheck, autoCheck;
        public bool AutoAccept { get { return autoCheck.Checked; } }
        readonly ComboBox engineCombo;
        public bool UseParakeet { get { return engineCombo.SelectedIndex == 1; } }   // text ur ljudet: 0 = Whisper, 1 = Parakeet
        readonly CheckBox claudeCapsCheck, claudeOcrCheck;
        public bool ClaudeCaps { get { return claudeCapsCheck.Checked; } }
        public bool ClaudeOcr { get { return claudeOcrCheck.Checked; } }
        readonly Label claudeInfo;
        readonly Button claudeBtn;
        ClaudeStatus claude;
        bool claudeChecking;
        public bool CompareMeaning { get { return meaningCheck.Checked; } }

        public int ThemeIndex { get { return themeCombo.SelectedIndex; } }   // 0 = som Windows, 1 = ljust, 2 = mörkt
        public bool DetectFps { get { return fpsCheck.Checked; } }
        public bool RemoveHi { get { return hiCheck.Checked; } }
        public bool StripFormatting { get { return plainCheck.Checked; } }
        public int SrtFormat { get { return Math.Max(0, formatCombo.SelectedIndex); } }   // Srt.FormatUtf8Bom, FormatUtf8 eller FormatLegacy
        readonly ComboBox formatCombo;

        // valen i listan "SRT-filen sparas för", i samma ordning som Srt.Format-konstanterna
        public static readonly string[] FormatNames = {
            "De flesta spelare – Plex, Jellyfin, VLC, Kodi, TV (UTF-8 med BOM)",
            "UTF-8 utan BOM – om första raden börjar med skräptecken",
            "Mycket gamla spelare – Windows-teckentabell efter språket" };

        // showTheme = false i högkontrastläge, där Windows färger alltid används
        public SettingsDialog(int themeIndex, bool showTheme, bool detectFps, bool removeHi, bool stripFormatting, int srtFormat, bool compareMeaning, bool autoAccept, bool useParakeet, bool claudeCaps = false, bool claudeOcr = false)
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Inställningar";
            Font = new Font("Segoe UI", 9.5F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Card; ForeColor = Theme.Fg;
            Color muted = Theme.Dark ? Theme.Muted : SystemColors.GrayText;

            var t = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Padding = new Padding(16, 12, 16, 12) };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table = t;
            Func<string, Label> head = s => new Label { Text = s, AutoSize = true, Font = new Font("Segoe UI Semibold", 10F), Margin = new Padding(0, 10, 0, 4) };
            Func<string, Label> note = s => new Label { Text = s, AutoSize = true, ForeColor = muted, MaximumSize = new Size(520, 0), Margin = new Padding(20, 0, 0, 6), UseMnemonic = false };

            themeCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170, Margin = new Padding(0, 2, 0, 0), AccessibleName = "Utseende" };
            themeCombo.Items.AddRange(new object[] { "Som Windows", "Ljust", "Mörkt" });
            themeCombo.SelectedIndex = Math.Max(0, Math.Min(2, themeIndex));
            if (showTheme)
            {
                var row = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = new Padding(0, 0, 0, 2) };
                row.Controls.Add(new Label { Text = "&Utseende:", AutoSize = true, Margin = new Padding(0, 6, 8, 0) });
                row.Controls.Add(themeCombo);
                t.Controls.Add(row);
            }

            t.Controls.Add(head("Synk"));
            fpsCheck = new CheckBox { Text = "Upptäck &bildfrekvensfel (25 ↔ 23,976 fps m.fl.)", AutoSize = true, Checked = detectFps, Margin = new Padding(0, 2, 0, 0) };
            t.Controls.Add(fpsCheck);
            t.Controls.Add(note("Ska nästan alltid vara ikryssad. Kryssa ur om synken blir fel på en text som redan har rätt hastighet."));
            meaningCheck = new CheckBox { Text = "&Jämför också vad raderna betyder (när referensen är en text)", AutoSize = true, Checked = compareMeaning, Margin = new Padding(0, 2, 0, 0) };
            t.Controls.Add(meaningCheck);
            long mb = (Tools.LlamaCpu.Size + Tools.ModelBgeM3.Size) / 1048576;
            t.Controls.Add(note("Efter den vanliga synken paras raderna ihop efter betydelse, och rader som ligger fel flyttas. " +
                (Tools.MeaningReady() ? "Verktygen finns redan på datorn." : "Första gången frågar programmet om det får hämta gratisverktyg (cirka " + mb + " MB).") +
                " Det tar längre tid första gången en text synkas. Det är nytt och bara utprovat på en film, så kontrollera resultatet."));

            autoCheck = new CheckBox { Text = "&Godkänn förslag om radindelning automatiskt (när referensen är en text)", AutoSize = true, Checked = autoAccept, Margin = new Padding(0, 2, 0, 0) };
            t.Controls.Add(autoCheck);
            t.Controls.Add(note("Rader delas, slås ihop och får repliker flyttade så att de följer referensens rader och tider (Dela?, Ihop? och Flytta?), utan att du godkänner varje förslag. " +
                "Gäller både en enskild fil och Hel säsong. I huvudfönstret ångrar Ctrl+Z, i Hel säsong Återställ…. " +
                "Delningar och sammanslagningar jämför bara tider och längd, så en delning kan ibland hamna fel."));

            t.Controls.Add(head("Text ur ljudet"));
            engineCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 500, Margin = new Padding(0, 2, 0, 4), AccessibleName = "Text ur ljudet skrivs med" };
            engineCombo.Items.AddRange(new object[] {
                "Whisper – över 90 språk, snabb med NVIDIA-grafikkort",
                "Parakeet – snabb utan grafikkort, 25 europeiska språk (rekommenderas)" });
            engineCombo.SelectedIndex = useParakeet ? 1 : 0;
            t.Controls.Add(new Label { Text = "Te&xt ur ljudet skrivs med:", AutoSize = true, Margin = new Padding(0, 2, 0, 2) });
            t.Controls.Add(engineCombo);
            long pkMb = (Tools.SherpaOnnx.Size + Tools.ModelParakeet.Size) / 1048576;
            t.Controls.Add(note("Gäller \"Skapa text ur ljudet…\" och valet Ljud C i listan Referens. Parakeet tar ett par minuter per avsnitt utan grafikkort, " +
                "där Whisper tar ungefär lika lång tid som filmen. I ett provat engelskt avsnitt blev Parakeets text och tider något bättre än Whispers. " +
                "Parakeet klarar bland annat svenska, norska, danska, finska, engelska, tyska, franska och spanska. " +
                (Tools.ParakeetNeeds().Count == 0 ? "Verktygen för Parakeet finns redan på datorn." : "Första gången frågar programmet om det får hämta Parakeet (cirka " + pkMb + " MB).")));

            // vad datorn klarar: samma val som programmet gör när Whisper körs. Sökningen efter grafikkort kan dröja några sekunder
            t.Controls.Add(head("Din dator och systemkrav"));
            var computer = note("Letar efter grafikkort…");
            t.Controls.Add(computer);
            t.Controls.Add(note(Tools.Requirements));
            ShowComputer(computer);

            t.Controls.Add(head("Texten"));
            hiCheck = new CheckBox { Text = "Ta bort text för &hörselskadade ([MUSIK], (skrattar), talarnamn)", AutoSize = true, Checked = removeHi, Margin = new Padding(0, 2, 0, 0) };
            t.Controls.Add(hiCheck);
            t.Controls.Add(note("Resultatet säger hur många rader som ändrades och togs bort."));
            plainCheck = new CheckBox { Text = "Ta bort &kursiv och annan formatering (för TV som visar <i> som text)", AutoSize = true, Checked = stripFormatting, Margin = new Padding(0, 2, 0, 0) };
            t.Controls.Add(plainCheck);
            t.Controls.Add(note("Gäller det som visas, spelas upp och sparas. Kryssar du ur rutan kommer formateringen tillbaka."));
            t.Controls.Add(note("Kodade tecken som &amp; och trasig formatering rättas alltid när en text läses in. Sådana rader är märkta ✎ i listan."));

            // Hjälp av Claude: frivilligt, och allt annat fungerar utan. Inloggningen sker i Claude Code, aldrig här (Claude.cs).
            t.Controls.Add(head("Hjälp av Claude (frivilligt)"));
            claudeCapsCheck = new CheckBox { Text = "Låt &Claude rätta texter med bara stora bokstäver", AutoSize = true, Checked = claudeCaps, Margin = new Padding(0, 2, 0, 0) };
            t.Controls.Add(claudeCapsCheck);
            claudeOcrCheck = new CheckBox { Text = "Låt Claude rätta &läsfel i bildbaserad text", AutoSize = true, Checked = claudeOcr, Margin = new Padding(0, 2, 0, 0) };
            t.Controls.Add(claudeOcrCheck);
            t.Controls.Add(note("Används genom programmet Claude Code, som du själv installerar och loggar in i. Undertexternas text skickas till Anthropic, aldrig filmen eller filnamn, " +
                "och användningen räknas på ditt eget Claude-konto. Utan Claude rättar Text Sync stora bokstäver med egna regler, och läsfelen är få."));
            var crow = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = new Padding(20, 0, 0, 6) };
            claudeBtn = new Button { Text = "Installera…", Width = 110, Height = 28, Margin = new Padding(0, 0, 8, 0), Enabled = false };
            claudeBtn.Click += (s, e) =>
            {
                if (claude == null) return;
                try { ClaudeCode.OpenSetup(claude.Installed); }
                catch (Exception ex) { Log.Error("Kunde inte öppna fönstret för Claude Code", ex); claudeInfo.Text = "Fönstret kunde inte öppnas: " + ex.Message; }
            };
            claudeInfo = new Label { Text = "Kontrollerar Claude Code…", AutoSize = true, MaximumSize = new Size(390, 0), Margin = new Padding(0, 6, 0, 0), UseMnemonic = false };
            crow.Controls.Add(claudeBtn); crow.Controls.Add(claudeInfo);
            t.Controls.Add(crow);
            Activated += (s, e) => CheckClaude();   // också när man kommer tillbaka från fönstret där man loggade in

            t.Controls.Add(head("Spara"));
            formatCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 500, Margin = new Padding(0, 2, 0, 4), AccessibleName = "SRT-filen sparas för" };
            formatCombo.Items.AddRange(FormatNames);
            formatCombo.SelectedIndex = Math.Max(0, Math.Min(FormatNames.Length - 1, srtFormat));
            t.Controls.Add(new Label { Text = "SRT-&filen sparas för:", AutoSize = true, Margin = new Padding(0, 2, 0, 2) });
            t.Controls.Add(formatCombo);
            t.Controls.Add(note("Det första valet fungerar nästan överallt. Välj det sista bara om å, ä och ö blir fel i en gammal dvd-spelare eller TV: " +
                "då sparas filen i den teckentabell som passar textens språk, och tecken som inte finns där (t.ex. ♪) byts mot liknande. Lägg in i MKV… påverkas inte."));

            // Inställningarna ligger i en ruta som rullar när dialogen inte får plats på skärmen (t.ex. en bärbar dator med 200 % skalning).
            // OK och Avbryt ligger under rutan och syns alltid. Storleken sätts i FitTo när dialogen visas.
            t.Location = new Point(0, 0);
            body = new Panel { Dock = DockStyle.Fill, AutoScroll = true, TabIndex = 0 };
            body.Controls.Add(t);
            ok = new Button { Text = "OK", Width = 90, Height = 30, DialogResult = DialogResult.OK, TabIndex = 0 };
            var cancel = new Button { Text = "Avbryt", Width = 90, Height = 30, DialogResult = DialogResult.Cancel, TabIndex = 1 };
            var btns = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Right, WrapContents = false, Margin = new Padding(0) };
            btns.Controls.Add(cancel); btns.Controls.Add(ok);
            bar = new Panel { Dock = DockStyle.Bottom, Height = 54, Padding = new Padding(16, 10, 13, 10), TabIndex = 1 };
            bar.Controls.Add(btns);
            bar.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Theme.BtnBorder });   // linje mellan inställningarna och knapparna
            Controls.Add(body);
            Controls.Add(bar);
            // Mushjulet över en lista bläddrar i dialogen i stället för att byta val i listan av misstag
            foreach (var combo in new[] { themeCombo, engineCombo, formatCombo })
            {
                var c = combo;
                c.MouseWheel += (s, e) =>
                {
                    if (c.DroppedDown) return;
                    var h = e as HandledMouseEventArgs; if (h != null) h.Handled = true;
                    if (!body.VerticalScroll.Visible) return;
                    var p = body.AutoScrollPosition;
                    body.AutoScrollPosition = new Point(-p.X, -p.Y - Math.Sign(e.Delta) * 60);
                };
            }
            AcceptButton = ok;
            CancelButton = cancel;
            Theme.Apply(this, null);   // mörkt läge: listor, knappar och titelrad
            ResumeLayout(true);
            FitTo(new Rectangle(0, 0, 100000, 100000));   // hela innehållet, om skärmen tillåter. Rätt arbetsyta sätts i OnLoad
        }

        static async void ShowComputer(Label l)
        {
            try
            {
                var gpus = await Tools.GpuScan();
                if (l.IsDisposed) return;
                string saved = Tools.GetSetting("gpu", ""); int dev;
                if (saved == "cpu") dev = -1;
                else if (!int.TryParse(saved, out dev) || gpus.All(g => g.Key != dev)) dev = gpus.Count > 0 ? gpus[0].Key : -1;
                l.Text = Tools.ComputerText(gpus, dev, Environment.ProcessorCount, Tools.RamGb(), Tools.WhisperModel);
            }
            catch (Exception ex) { Log.Info("Uppgifterna om datorn kunde inte visas: " + ex.Message); if (!l.IsDisposed) l.Text = "Uppgifterna om datorn gick inte att läsa."; }
        }

        void CheckClaude()
        {
            if (claudeChecking) return;
            claudeChecking = true;
            System.Threading.Tasks.Task.Run(() => ClaudeCode.Check()).ContinueWith(r =>
            {
                claudeChecking = false;
                if (IsDisposed || r.IsFaulted) return;
                claude = r.Result;
                claudeInfo.Text = claude.Text;
                claudeBtn.Text = !claude.Installed ? "Installera…" : claude.LoggedIn ? "Byt konto…" : "Logga in…";
                claudeBtn.Enabled = true;
            }, System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
        }

        readonly Panel body, bar;
        readonly Button ok;
        readonly TableLayoutPanel table;

        // Sant när OK-knappen ligger helt inom dialogen (används av testerna)
        internal bool OkVisible
        {
            get
            {
                Rectangle r = ok.Bounds;
                for (Control p = ok.Parent; p != null && p != this; p = p.Parent) r.Offset(p.Location);
                return ClientRectangle.Contains(r);
            }
        }
        internal bool Scrolls { get { return table.Height > body.ClientSize.Height; } }
        // Höjden dialogen behöver för att visa allt utan att rulla, med ram och titelrad
        internal int WantedHeight { get { return table.PreferredSize.Height + bar.Height + Chrome.Height; } }

        // Ramen och titelraden. Räknas ur fönstrets stil, inte som Height − ClientSize.Height: innan fönstret har visats kapar Windows
        // Height till skärmens storlek utan att ClientSize följer med, och då blir skillnaden fel (hände i testerna hos GitHub, 1024 × 768).
        Size Chrome { get { return SizeFromClientSize(Size.Empty); } }

        // Sätter dialogens storlek så att den får plats inom wa (skärmens arbetsyta): hela innehållet om det ryms,
        // annars så hög som skärmen tillåter, och då rullar inställningarna. Knapparna syns alltid.
        internal void FitTo(Rectangle wa)
        {
            Size content = table.PreferredSize, chrome = Chrome, track = SystemInformation.MaxWindowTrackSize;
            // aldrig större än arbetsytan, och aldrig större än Windows tillåter ett fönster att vara
            int maxW = Math.Max(200, Math.Min(wa.Width, track.Width) - chrome.Width);
            int maxH = Math.Max(bar.Height + 80, Math.Min(wa.Height, track.Height) - chrome.Height);
            int wantH = content.Height + bar.Height;
            int w = content.Width + (wantH > maxH ? SystemInformation.VerticalScrollBarWidth : 0);
            Size = new Size(Math.Min(w, maxW) + chrome.Width, Math.Min(wantH, maxH) + chrome.Height);
        }

        protected override void OnLoad(EventArgs e)
        {
            var wa = Screen.FromControl(Owner ?? (Control)this).WorkingArea;
            FitTo(wa);
            base.OnLoad(e);   // här läggs dialogen mitt över huvudfönstret
            Location = new Point(Math.Max(wa.Left, Math.Min(Left, wa.Right - Width)), Math.Max(wa.Top, Math.Min(Top, wa.Bottom - Height)));
        }
    }
}

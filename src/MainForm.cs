// Text Sync - användargränssnitt
using System;
using System.Collections.Generic;
using System.Diagnostics;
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
using Microsoft.Win32;

namespace TextSync
{
    public partial class MainForm : Form
    {
        // Högkontrastläge i Windows: använd systemets färger i stället för egna. Färgerna kommer från Theme (ljust/mörkt läge).
        public static readonly bool HC = Theme.HC;
        static Color Accent { get { return Theme.Accent; } }
        static Color Bg { get { return Theme.Bg; } }
        static Color Card { get { return Theme.Card; } }
        static Color Muted { get { return Theme.Muted; } }
        static Color ErrColor { get { return Theme.Err; } }
        static Color OkColor { get { return Theme.Ok; } }
        static Color RedRow { get { return Theme.RedRow; } }
        static Color TitleColor { get { return Theme.Title; } }
        static Color RefOnlyRow { get { return Theme.RefOnly; } }
        static Color PropRow { get { return Theme.Prop; } }
        // Inställningar som görs en gång (utseende, bildfrekvensfel, text för hörselskadade, formatering) ligger i dialogen Inställningar.
        // Kryssrutorna fpsCheck, hiCheck och plainCheck finns kvar som bärare av valen och deras händelser, men visas inte i fönstret.
        int themeIndex;                // 0 = som Windows, 1 = ljust, 2 = mörkt
        Button settingsBtn, seasonBtn;
        SeasonDialog seasonDlg;        // fönstret Hel säsong. Samma fönster används igen, så att listan står kvar medan programmet är öppet.
        Label optInfo;                // vilka inställningar som avviker från det vanliga, så att de syns i huvudfönstret
        public const string BackupFolder = "Text Sync original";
        internal static readonly string Caption = "Text Sync " + Program.Version;
        readonly Stack<List<Cue>> undo = new Stack<List<Cue>>(); // för att ångra ändringar av rader
        const double MatchThreshold = 0.95;   // andel rader som ska ha referenstext samtidigt
        bool[] rowMatched;             // per synkad rad: har referenstext samtidigt
        int[] rowCue;                  // listrad -> index i synced, -1 = grå referensrad utan egen synkad rad
        int[] cueRow;                  // index i synced -> listrad
        Cue[] rowRef;                  // listrad -> referensraden som visas (eller null)
        // vilka rader listan visar: 0 = alla, 1 = dölj grå rader, 2 = bara röda rader och så vidare (sparas mellan körningar, så ett nytt val läggs sist)
        const int ViewAll = 0, ViewNoGray = 1, ViewOnlyRed = 2, ViewProposals = 3, ViewFixed = 4, ViewMoved = 5, ViewOnlyGrey = 6, ViewWeak = 7, ViewOverlap = 8;
        ComboBox viewCombo; Button showAllBtn; Label viewInfo; LinkLabel acceptAllLink, meaningLink, overlapLink; CheckBox proposeCheck;
        int refOnlyTotal;              // antal grå referensrader, även de som är dolda
        // förslag på att slå ihop eller dela rader så att de följer referensens radindelning (blå rader)
        List<AlignProposal> proposals = new List<AlignProposal>();
        // inställningen "Godkänn förslag om radindelning automatiskt": förslagen godkänns direkt efter synken, också i Hel säsong
        bool autoAccept = Tools.GetSetting("autoaccept", "0") == "1";
        bool proposeQuiet;             // rutan ovanför listan ställs om av programmet, inte av användaren
        int[] cueProp;                 // index i synced -> index i proposals, -1 = inget förslag
        // ställen där två rader syns samtidigt, med förslag på rättning (Overlap.cs)
        List<OverlapItem> overlaps = new List<OverlapItem>();
        int[] cueOver;                 // index i synced -> index i overlaps, -1 = raden ligger inte över någon annan
        int[] rowProp;                 // listrad -> index i proposals för raden "→ blir" som visar hur förslaget blir, annars -1
        Font propFont;                 // kursiv stil för de raderna
        TextBox searchBox; Label searchInfo; LinkLabel searchPrev, searchNext;
        readonly HashSet<string> rejected = new HashSet<string>();   // avvisade förslag (AlignProposal.Key)
        bool refIsText;                // referensen är riktig text (inte ljud), så att raderna kan matchas
        LinkLabel undoLink;
        // besked om hur säker synken är (Bra / Kontrollera / Osäkert) och hopp mellan svaga ställen
        QualityResult quality; List<int> weakStops = new List<int>(); bool[] cueWeak;
        Label verdictLabel; LinkLabel prevWeakLink, nextWeakLink; TableLayoutPanel resBox;
        // resultatrutan: beskedet på en rad, siffrorna på nästa (chip*), varningar (notesLabel) och resten under Detaljer
        Label summaryLabel, notesLabel, chipPct, chipRed, chipWeak, chipProp, chipGrey, chipFixed, chipSeg, chipHi, chipMeaning, chipOver;
        FlowLayoutPanel chips; TableLayoutPanel detailsPanel; Panel detailsSep; Button detailsBtn;
        Label[] detailHead, detailBody;
        static readonly int[] DetailPct = { 36, 40, 24 };   // kolumnernas bredd under Detaljer
        bool detailsOpen, weakLinks, pctGood; double pctFrac;
        bool cancelling;               // Avbryt är klickad, arbetet håller på att stanna
        int busySince;                 // Environment.TickCount när arbetet började (skydd mot dubbelklick på Synka)
        readonly ToolTip tips = new ToolTip { AutoPopDelay = 20000 };
        Label gpuLabel; ComboBox gpuCombo; List<int> gpuDevices; bool gpuFilling, gpuPending;
        // ljudspår för ljudsynk och Whisper (visas bara när filmen har mer än ett ljudspår)
        Label audioLabel; ComboBox audioCombo; bool audioFilling;
        string transcriptTag = "whisper";   // märket i filnamnet när texten sparas: whisper, eller bildtext när den är läst ur bilder
        List<Cue> transcript; string transcriptLang = ""; // Whisper-text från senaste ljudsynk
        List<Cue> origSynced; OrigSrtOption origUsed; string origLang = "";    // originaltexten (t.ex. engelska) efter synk mot ljudet
        LinkLabel saveTextBtn;
        LinkLabel origLink; int refAudioIndex; string refInfoDefault = "";
        LinkLabel createLink;          // "Skapa text ur ljudet…" under ruta 1
        bool createdText;              // listan visar en text som skapades ur ljudet (Subtitler), inte en synk
        // text ur ljudet görs med Parakeet (förvalt, ägarens svar 2026-11-14) eller Whisper (Inställningar, sparas som textengine)
        bool useParakeet = Tools.GetSetting("textengine", "parakeet") == "parakeet";
        string langBeforeCreate;      // språkkoden som stod i rutan innan texten ur ljudet satte sin egen
        // ruta 2 innehåller texten ur ljudet, inte en fil
        bool TargetFromAudio { get { return tgtCues != null && tgtLoadedPath == null; } }
        bool trackQuiet; int lastTrackIndex;   // listan Referens ställs tillbaka av programmet efter Avbryt i frågan nedan

        // Texten ur ljudet finns bara i listan. Innan något tömmer listan (annat val i Referens eller Ljudspår, ny film, ny fil i ruta 2)
        // frågar programmet om en osparad text får försvinna (ägarens svar 2026-11-13). true = fortsätt.
        bool ConfirmDropAudioText()
        {
            if (!TargetFromAudio || !unsaved || result == null) return true;
            return ConfirmDialog.Ask(this, Caption,
                "Texten som skapades ur filmens ljud är inte sparad. Den försvinner om du fortsätter.\n\nKlicka Avbryt och sedan " + SaveName + " om du vill behålla den.",
                "Fortsätt utan att spara", "Avbryt");
        }

        TextBox langBox;
        Label refName, tgtName;        // filnamnen i ruta 1 och 2 (hela sökvägen står i tipsrutan)
        ComboBox trackCombo, modeCombo, encCombo;
        Label refInfo, tgtInfo, statusLabel, trackLabel;
        LinkLabel openLink, helpLink;
        LinkLabel oldLink; string oldFile;   // "Visa den gamla filen" efter Spara SRT…, och filen den visar
        CheckBox fpsCheck, hiCheck, plainCheck, meaningCheck;
        int plainCount;                // rader där formatering (kursiv m.m.) tas bort av rutan "Ta bort kursiv och annan formatering"
        string hiInfo;                 // vad som togs bort som text för hörselskadade (visas i resultatet)
        int hiUndoDepth;               // ångra-nivån där den synkade texten rensades i efterhand (0 = inte gjort)
        bool hiQuiet;                  // rutan ändras av programmet, inte av användaren
        bool meaningQuiet;             // samma sak för rutan "Jämför också vad raderna betyder"
        Button syncBtn, saveBtn, muxBtn, refBtn, tgtBtn;
        Button busyBtn;                // knappen som startade arbetet och är Avbryt så länge (null = Synka)
        ProgressBar progress;
        ListView list;
        TimelinePanel timeline;
        NumericUpDown extraNum;
        TableLayoutPanel root;
        Panel scroller;            // rutan som root ligger i: rullar när fönstret är för lågt för listan
        Action fitList;            // sätter roots storlek och gömmer tidslinjen när det är trångt (FitList i konstruktorn)
        bool fitting;

        string mkvPath;                // referens-MKV (filen hålls inte öppen)
        List<Cue> refSrtCues;          // om referensen är en SRT
        string refSup;                 // om referensen är bildbaserad undertext i en egen fil (.sup eller .idx)
        bool refHasText = true;        // false = bara tiderna i bildtexten gick att läsa
        LinkLabel styleLink;           // ruta 2: "Textens utseende: …"
        string tgtFacts = "";          // beskedet i ruta 2 utan raden om vad filen sparas som
        StyleInfo tgtStyle;            // utseendet i filen i ruta 2
        LinkLabel capsLink;            // ruta 2: "Rätta stora bokstäver…", och efter rättningen "Spara texten utan synk…"
        List<Cue> capsBefore;          // texten i ruta 2 före rättningen, för Ångra före synken
        bool capsFixed;                // texten i ruta 2 är rättad och kan sparas utan synk
        List<Cue> tgtCues;
        List<Cue> refCuesUsed;         // referens som användes vid senaste synk
        SyncResult result;
        List<Cue> synced;              // result + extra justering
        readonly Dictionary<string, List<Cue>> trackCache = new Dictionary<string, List<Cue>>();
        string refLoadedPath, tgtLoadedPath, lastOutput;
        bool busy, unsaved, encReset;
        CancellationTokenSource cts;
        Process muxProc;
        string muxPart, muxTmp;

        public MainForm()
        {
            SuspendLayout();
            Text = "Text Sync " + Program.Version;
            Font = new Font("Segoe UI", 9.5F);
            Theme.Set(Theme.WantDark(Theme.Mode));
            BackColor = Bg; ForeColor = Theme.Fg;
            MinimumSize = new Size(940, 600);
            Size = new Size(1080, 1000);
            StartPosition = FormStartPosition.Manual;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            AllowDrop = true;
            DragEnter += OnDragEnter;
            DragDrop += (s, e) => { var f = e.Data.GetData(DataFormats.FileDrop) as string[]; if (f != null) RouteFiles(f, false); };

            // Allt utom raden med Spara ligger i root, som ligger i en ruta som rullar (scroller) när fönstret är för lågt
            // för att listan ska få plats (se FitList längre ned). Raden med Spara (foot) ligger under och syns alltid.
            root = new TableLayoutPanel { Location = new Point(0, 0), ColumnCount = 1, RowCount = 6, Padding = new Padding(16, 12, 16, 0) };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // rubrik
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // referens och mål
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // banner om ny version
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // inställningar
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));     // resultat
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // förhandsvisning
            scroller = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            scroller.Controls.Add(root);
            Controls.Add(scroller);

            // --- rubrik
            var head = new Panel { Dock = DockStyle.Top, Height = 56, Margin = new Padding(0, 0, 0, 6) };
            var title = new Label { Text = "Text Sync", Font = new Font("Segoe UI Semibold", 20F), AutoSize = true, Location = new Point(0, 0), ForeColor = TitleColor };
            var sub = new Label { Text = "Synka en undertext mot en annan undertext (annat språk) som redan går i takt med filmen.", AutoSize = true, Location = new Point(3, 36), ForeColor = Muted };
            var ver = new Label { Text = "version " + Program.Version, AutoSize = true, ForeColor = Muted, Location = new Point(title.PreferredWidth + 8, 14) };
            head.Controls.Add(title); head.Controls.Add(ver); head.Controls.Add(sub);
            // Inställningar längst upp till höger: utseende (som Windows, ljust, mörkt), bildfrekvensfel, text för hörselskadade, formatering
            string tm = Theme.Mode;
            themeIndex = tm == Theme.Light ? 1 : tm == Theme.Dark_ ? 2 : 0;
            settingsBtn = MakeButton("&Inställningar…", false);
            settingsBtn.Width = 130; settingsBtn.Margin = new Padding(0);   // fast bredd: med AutoSize blev knappen dubbelt så stor vid 200 % skalning
            settingsBtn.Click += (s, e) => OpenSettings();
            head.Controls.Add(settingsBtn);
            // Hel säsong: alla avsnitt i en mapp synkas i kö (eget fönster, SeasonDialog)
            seasonBtn = MakeButton("&Hel säsong…", false);
            seasonBtn.Width = 130; seasonBtn.Margin = new Padding(0);
            seasonBtn.Click += (s, e) => OpenSeason(null);
            tips.SetToolTip(seasonBtn, "Synka alla avsnitt i en säsong på en gång. Det går också att dra in en mapp i fönstret.");
            head.Controls.Add(seasonBtn);
            head.Layout += (s, e) =>
            {
                ver.Left = title.Right + 6; ver.Top = title.Bottom - ver.Height - (int)(title.Height * 0.12);
                settingsBtn.Left = head.ClientSize.Width - settingsBtn.Width; settingsBtn.Top = 2;
                seasonBtn.Left = settingsBtn.Left - seasonBtn.Width - settingsBtn.Width / 16; seasonBtn.Top = 2;
            };
            KeyPreview = true;
            KeyDown += (s, e) =>
            {
                if (e.Control && e.KeyCode == Keys.Z && !(ActiveControl is TextBoxBase) && !(ActiveControl is NumericUpDown) && (undo.Count > 0 || (result == null && capsBefore != null)))
                { UndoChange(); e.Handled = true; }
                else if (e.KeyCode == Keys.F3 && synced != null) { NextUnmatched(); e.Handled = true; }
                else if (e.Control && e.KeyCode == Keys.F) { searchBox.Focus(); searchBox.SelectAll(); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.F4 && !e.Alt && synced != null) { JumpWeak(e.Shift ? -1 : 1); e.Handled = true; }
                else if (e.KeyCode == Keys.Escape && StopPlay()) { if (statusLabel.Text.StartsWith("▶")) SetStatus("", true); e.Handled = true; }   // Esc stoppar uppspelningen även härifrån
            };
            root.Controls.Add(head, 0, 0);

            // --- 1. referens
            // Ruta 1 och 2 står bredvid varandra. Listorna fyller rutans bredd, och den öppnade listan är så bred som den längsta raden.
            refName = MakeFileLabel(); tgtName = MakeFileLabel();
            refBtn = MakeButton("Bläddra…", false);
            refBtn.Click += (s, e) => BrowseRef();
            trackLabel = new Label { Text = "Referens:", AutoSize = true, Margin = new Padding(0, 7, 6, 0), Visible = false };
            trackCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Anchor = AnchorStyles.Left | AnchorStyles.Right, Visible = false, Margin = new Padding(0, 3, 0, 0) };
            trackCombo.DropDown += WidenDropDown;
            trackCombo.SelectedIndexChanged += (s, e) =>
            {
                if (trackQuiet) return;
                // en osparad text ur ljudet försvinner när listan töms: fråga först, och ställ tillbaka valet vid Avbryt
                if (!busy && !ConfirmDropAudioText())
                {
                    trackQuiet = true; trackCombo.SelectedIndex = Math.Min(lastTrackIndex, trackCombo.Items.Count - 1); trackQuiet = false;
                    return;
                }
                lastTrackIndex = trackCombo.SelectedIndex;
                if (!busy) ClearResult();
                UpdateGpuVisibility();
                var oo = trackCombo.SelectedItem as OrigSrtOption;
                if (oo != null) { refInfo.ForeColor = Muted; refInfo.Text = "Originaltext: " + oo.Cues.Count + " repliker – synkas mot ljudet och kontrolleras med Whisper."; }
                else if (trackCombo.SelectedItem is PgsOption && ((PgsOption)trackCombo.SelectedItem).TimesOnly && refInfo.ForeColor != ErrColor)
                    refInfo.Text = "Bara tiderna i bildtexten används. Det räcker för synken, men referenstexten visas inte i listan.";
                else if (SelectedPgs() != null && refInfo.ForeColor != ErrColor)   // språken kan ha olika stöd i Windows
                    refInfo.Text = "Bildbaserad text, " + MkvTrack.LanguageName(SelectedPgs().Language) + ". " + PgsNote(SelectedPgs().Language);
                else if (refInfoDefault.Length > 0 && refInfo.ForeColor != ErrColor) refInfo.Text = refInfoDefault;
            };
            refInfo = new Label { AutoSize = true, ForeColor = Muted, UseMnemonic = false, Text = "Klicka här eller dra in en film eller en undertext." };
            // grafikkort för Whisper (visas bara när en ljudmetod med Whisper är vald)
            gpuLabel = new Label { Text = "&Grafikkort:", AutoSize = true, Margin = new Padding(0, 7, 6, 0), Visible = false };
            gpuCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(0, 3, 0, 0), Visible = false, AccessibleName = "Grafikkort för taligenkänning" };
            gpuCombo.DropDown += WidenDropDown;
            gpuCombo.SelectedIndexChanged += (s, e) =>
            {
                if (gpuFilling || gpuDevices == null || gpuCombo.SelectedIndex < 0 || gpuCombo.SelectedIndex >= gpuDevices.Count) return;
                int dev = gpuDevices[gpuCombo.SelectedIndex];
                Audio.WhisperDevice = dev;
                Tools.SetSetting("gpu", dev < 0 ? "cpu" : dev.ToString());
            };
            // separat undertext på filmens originalspråk (t.ex. engelska), som synkas mot ljudet och kontrolleras av Whisper
            origLink = new HandLink { Text = OrigLinkText, AutoSize = true, Margin = new Padding(0, 6, 0, 0), Visible = false, LinkColor = Accent };
            origLink.LinkClicked += (s, e) => BrowseOrig();
            tips.SetToolTip(origLink, "Hjälper mest när filmen inte har någon egen text. Undertexten (t.ex. engelska) behöver inte gå i takt med filmen:\n" +
                "programmet synkar den mot ljudet, kontrollerar den med Whisper och synkar sedan din undertext mot den.\nWhisper hämtas första gången om det inte redan finns på datorn.");
            audioLabel = new Label { Text = "Lj&udspår:", AutoSize = true, Margin = new Padding(0, 7, 6, 0), Visible = false };
            audioCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(0, 3, 0, 0), Visible = false, AccessibleName = "Ljudspår för synk mot ljudet" };
            audioCombo.DropDown += WidenDropDown;
            audioCombo.SelectedIndexChanged += (s, e) =>
            {
                if (audioFilling || audioCombo.SelectedIndex < 0) return;
                if (audioCombo.SelectedIndex != refAudioIndex && !busy && !ConfirmDropAudioText())
                {
                    audioFilling = true; audioCombo.SelectedIndex = Math.Min(refAudioIndex, audioCombo.Items.Count - 1); audioFilling = false;
                    return;
                }
                SetAudioIndex(audioCombo.SelectedIndex);
            };
            // under den klickbara delen: en rad per lista (namn till vänster, listan fyller resten), sist länken för originaltext
            var rinfo = MakeRows();
            rinfo.Controls.Add(trackLabel, 0, 0); rinfo.Controls.Add(trackCombo, 1, 0);
            rinfo.Controls.Add(gpuLabel, 0, 1); rinfo.Controls.Add(gpuCombo, 1, 1);
            rinfo.Controls.Add(audioLabel, 0, 2); rinfo.Controls.Add(audioCombo, 1, 2);
            rinfo.Controls.Add(origLink, 0, 3); rinfo.SetColumnSpan(origLink, 2);
            // film utan text: Whisper lyssnar ord för ord och orden blir en undertext som visas i listan och kan sparas
            createLink = new HandLink { Text = "Skapa text ur ljudet (film utan text)…", AutoSize = true, Margin = new Padding(0, 6, 0, 0), Visible = false, LinkColor = Accent };
            createLink.LinkClicked += async (s, e) => await CreateTextFromAudio();
            tips.SetToolTip(createLink, "Programmet lyssnar på filmen och skriver en undertext på filmens språk (med Whisper eller Parakeet, se Inställningar). Texten visas i listan, där du kan rätta den och spara den bredvid filmen.");
            rinfo.Controls.Add(createLink, 0, 4); rinfo.SetColumnSpan(createLink, 2);
            Tools.GpuScan();   // letar efter NVIDIA-kort i bakgrunden redan nu, så att listan Grafikkort är klar när den behövs
            var refCard = MakeCard("1.  Referens – undertext i takt med filmen (textspår eller fil) eller filmens ljud", refName, refBtn, refInfo, rinfo, BrowseRef, LoadReference);

            // --- 2. mål
            tgtBtn = MakeButton("Bläddra…", false);
            tgtBtn.Click += (s, e) => BrowseTarget();
            tgtInfo = new Label { AutoSize = true, ForeColor = Muted, Text = TargetHint, UseMnemonic = false };   // texten kan innehålla "&amp;"
            // teckenkodning: automatisk räcker nästan alltid; manuellt val om å/ä/ö eller t.ex. kyrilliska tecken blir fel
            encCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(0, 3, 0, 0), AccessibleName = "Teckenkodning" };
            encCombo.DropDown += WidenDropDown;
            foreach (var en in Srt.Encodings) encCombo.Items.Add(en[1]);
            encCombo.SelectedIndex = 0;
            encCombo.SelectedIndexChanged += (s, e) => { if (!busy && !encReset && !string.IsNullOrEmpty(tgtLoadedPath)) LoadTarget(tgtLoadedPath); };
            var tinfo = MakeRows();
            tinfo.Controls.Add(new Label { Text = "&Teckenkodning:", AutoSize = true, Margin = new Padding(0, 7, 6, 0) }, 0, 0);
            tinfo.Controls.Add(encCombo, 1, 0);
            // visas bara när texten är skriven med stora bokstäver
            capsLink = new HandLink { AutoSize = true, Margin = new Padding(0, 6, 0, 0), Visible = false, LinkColor = Accent };
            capsLink.LinkClicked += async (s, e) => { if (busy) return; if (CapsPending()) await FixCaps(null); else if (capsFixed) SaveUnsynced(); };
            tinfo.Controls.Add(capsLink, 0, 1); tinfo.SetColumnSpan(capsLink, 2);
            // vad filen har för utseende, och vägen till dialogen där man ändrar det
            styleLink = new HandLink { AutoSize = true, Margin = new Padding(0, 6, 0, 0), LinkColor = Accent, UseMnemonic = false };
            styleLink.LinkClicked += (s, e) => OpenStyle();
            tips.SetToolTip(styleLink, "Visar vilket utseende texten i filen har. Här väljer du också typsnitt, storlek, färg och plats för texten du sparar.");
            tinfo.Controls.Add(styleLink, 0, 2); tinfo.SetColumnSpan(styleLink, 2);
            SubStyle.Load(); ShowStyleLink();
            var tgtCard = MakeCard("2.  Undertext att synka (" + Srt.FormatList + " som inte går i takt)", tgtName, tgtBtn, tgtInfo, tinfo, BrowseTarget, LoadTarget);

            // rutorna delar bredden lika och blir lika höga
            var cards = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            cards.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            refCard.Margin = new Padding(0, 0, 4, 8); tgtCard.Margin = new Padding(4, 0, 0, 8);
            cards.Controls.Add(refCard, 0, 0); cards.Controls.Add(tgtCard, 1, 0);
            root.Controls.Add(cards, 0, 1);   // rad 2 i root var tom sedan rutorna hamnade bredvid varandra: där ligger bannern om ny version

            // --- banner: en nyare version finns på GitHub (visas bara då, se UpdateCheck.CheckNewer)
            var updateBar = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top, WrapContents = true, Visible = false, BackColor = Theme.Card, Padding = new Padding(10, 6, 10, 6), Margin = new Padding(0, 0, 0, 8) };
            var updateText = new Label { AutoSize = true, Margin = new Padding(0, 3, 10, 0), Font = new Font(Font, FontStyle.Bold) };
            var updateNews = new HandLink { Text = "Vad är nytt?", AutoSize = true, Margin = new Padding(0, 3, 14, 0), LinkColor = Accent };
            var updateGet = new HandLink { Text = Installer.RunningInstalled ? "Uppdatera nu" : "Ladda ner", AutoSize = true, Margin = new Padding(0, 3, 14, 0), LinkColor = Accent };
            var updateHide = new HandLink { Text = "Inte nu", AutoSize = true, Margin = new Padding(0, 3, 0, 0), LinkColor = Accent };
            // på en egen rad under: första raden av det som är ändrat i den nya versionen
            var updateWhat = new Label { AutoSize = true, Margin = new Padding(0, 4, 0, 0), ForeColor = Muted, UseMnemonic = false, Visible = false };
            updateNews.LinkClicked += (s, e) => ShowNews();
            updateGet.LinkClicked += (s, e) => DownloadUpdate();
            updateHide.LinkClicked += (s, e) => updateBar.Visible = false;
            tips.SetToolTip(updateNews, "Visar vad som är ändrat i varje version sedan den du har.");
            tips.SetToolTip(updateGet, Installer.RunningInstalled ? "Hämtar den nya versionen, stänger Text Sync och öppnar det igen. Frågar Windows om lov: svara Ja."
                : "Öppnar webbläsaren, som laddar ner den nya filen. Stäng sedan Text Sync, starta den nya filen och klicka Installera (eller länken Installera… längst ner till höger). Sedan räcker ett klick nästa gång.");
            tips.SetToolTip(updateHide, "Döljer raden. Den visas igen nästa gång programmet startas.");
            updateBar.Controls.Add(updateText); updateBar.Controls.Add(updateNews); updateBar.Controls.Add(updateGet); updateBar.Controls.Add(updateHide);
            updateBar.SetFlowBreak(updateHide, true);
            updateBar.Controls.Add(updateWhat);
            root.Controls.Add(updateBar, 0, 2);
            Shown += (s, e) => System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                var all = UpdateCheck.Fetch();
                if (all == null) return;
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        releases = all;
                        if (!UpdateCheck.IsNewer(all[0].Version, Program.Version)) return;
                        int n = UpdateCheck.NewerCount(all, Program.Version);
                        updateText.Text = "Det finns en ny version av Text Sync: " + all[0].Version + ". Du har " + Program.Version + ".";
                        string what = UpdateCheck.FirstLine(all[0], 160);
                        if (what.Length > 0 && ".!?…".IndexOf(what[what.Length - 1]) < 0) what += ".";
                        updateWhat.Text = (what.Length > 0 ? "Nytt i " + all[0].Version + ": " + what : "") +
                            (n > 1 ? (what.Length > 0 ? "  " : "") + "Du har hoppat över " + (n - 1) + (n == 2 ? " version" : " versioner") + " – klicka Vad är nytt? för att se allt." : "");
                        updateWhat.Visible = updateWhat.Text.Length > 0;
                        updateBar.Visible = true;
                    }));
                }
                catch { }   // fönstret hann stängas
            });
            ShowFile(refName, null); ShowFile(tgtName, null);

            // --- 3. inställningar + synka
            var opts = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, WrapContents = true, Margin = new Padding(0, 4, 0, 4) };
            opts.Controls.Add(new Label { Text = "Metod:", AutoSize = true, Margin = new Padding(0, 9, 6, 0) });
            modeCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 330, Margin = new Padding(0, 5, 16, 0) };
            modeCombo.Items.AddRange(new object[] {
                "Smart (rekommenderas)",
                "Enkel – bara förskjutning/bildfrekvens",
                "Avancerad – även klipp och reklampauser" });
            modeCombo.SelectedIndex = 0;
            opts.Controls.Add(modeCombo);
            // ikryssad från början, valet sparas till nästa gång (visas i dialogen Inställningar)
            fpsCheck = new CheckBox { Text = "Upptäck bildfrekvensfel (25 ↔ 23,976 fps m.fl.)", Checked = Tools.GetSetting("fps", "1") == "1", AutoSize = true, Margin = new Padding(0, 8, 16, 0) };
            fpsCheck.CheckedChanged += (s, e) => { Tools.SetSetting("fps", fpsCheck.Checked ? "1" : "0"); UpdateOptInfo(); };
            // text för hörselskadade: inte ikryssad från början, valet sparas till nästa gång
            hiCheck = new CheckBox { Text = "Ta bort text för hörselskadade ([MUSIK], (skrattar), talarnamn)", AutoSize = true, Margin = new Padding(0, 8, 16, 0), Checked = Tools.GetSetting("removehi", "0") == "1" };
            hiCheck.CheckedChanged += (s, e) =>
            {
                Tools.SetSetting("removehi", hiCheck.Checked ? "1" : "0");
                UpdateOptInfo();
                if (hiQuiet || busy || result == null) return;
                if (hiCheck.Checked)
                {
                    // finns redan en synkad text rensas den direkt, som en ändring som går att ångra
                    int ch, rm;
                    var cleaned = Sdh.Apply(result.Output, out ch, out rm);
                    if (cleaned.Count == 0) SetStatus("Nästan allt i texten ser ut som text för hörselskadade, så ingenting togs bort.", false);
                    else if (ch + rm > 0)
                    {
                        hiInfo = Sdh.Summary(ch, rm); hiUndoDepth = undo.Count + 1;
                        Changed(cleaned, null, hiInfo + " Ctrl+Z ångrar.", "Text för hörselskadade borttagen ur den synkade texten: " + ch + " ändrade, " + rm + " borttagna");
                    }
                    else SetStatus(Sdh.Summary(0, 0), true);
                }
                else if (hiInfo != null && !hiInfo.StartsWith("Ingen")) SetStatus("Inställningen gäller från nästa synk. Synka igen för att få tillbaka texten som togs bort.", false);
            };
            // formatering: <i>, <b>, <u>, <s>, <font> och {\an8}. Inte ikryssad från början, valet sparas till nästa gång.
            // Rutan ändrar inte result.Output, utan bara det som visas, spelas upp och sparas (se RefreshPreview).
            // Därför kommer formateringen tillbaka när rutan kryssas ur.
            plainCheck = new CheckBox { Text = "Ta bort kursiv och annan formatering (för TV som visar <i> som text)", AutoSize = true, Margin = new Padding(0, 8, 16, 0), Checked = Tools.GetSetting("striptags", "0") == "1" };
            plainCheck.CheckedChanged += (s, e) =>
            {
                Tools.SetSetting("striptags", plainCheck.Checked ? "1" : "0");
                UpdateOptInfo();
                if (busy || result == null) return;
                int before = plainCount;
                RefreshPreview();
                if (before != plainCount) { unsaved = true; openLink.Visible = false; }   // bara om texten som sparas ändrades
                if (plainCheck.Checked) SetStatus(plainCount == 0 ? "Texten har ingen formatering att ta bort." : "Formatering borttagen på " + plainCount + (plainCount == 1 ? " rad" : " rader") + ". Kryssa ur rutan i Inställningar för att få tillbaka den.", plainCount == 0);
                else SetStatus("Formateringen är tillbaka.", false);
                Log.Info("Ta bort formatering: " + (plainCheck.Checked ? "på, " + plainCount + " rader" : "av"));
            };
            // betydelsejämförelsen (llama.cpp, Meaning.cs): inte ikryssad från början, gäller från nästa synk
            meaningCheck = new CheckBox { Text = "Jämför också vad raderna betyder", AutoSize = true, Checked = Tools.GetSetting("meaning", "0") == "1" };
            meaningCheck.CheckedChanged += (s, e) =>
            {
                Tools.SetSetting("meaning", meaningCheck.Checked ? "1" : "0");
                UpdateOptInfo();
                Log.Info("Jämför vad raderna betyder: " + (meaningCheck.Checked ? "på" : "av"));
                if (!busy && result != null && !meaningQuiet) SetStatus("Inställningen gäller från nästa synk. Klicka Synka för att synka om texten.", false);
            };

            // hur SRT-filen sparas (dialogen Inställningar): 0 = UTF-8 med BOM, 1 = UTF-8 utan BOM, 2 = mycket gamla spelare
            int sf;
            Srt.SaveFormat = int.TryParse(Tools.GetSetting("srtformat", "0"), out sf) && sf >= Srt.FormatUtf8Bom && sf <= Srt.FormatLegacy ? sf : Srt.FormatUtf8Bom;

            syncBtn = MakeButton("&Synka", true);
            syncBtn.Width = 120; syncBtn.Height = 34; syncBtn.Margin = new Padding(0, 2, 12, 0);
            // samma knapp är Avbryt så länge programmet arbetar (se ShowSyncButton)
            // Ett dubbelklick på Synka ska inte avbryta direkt: klick den första dryga halvsekunden efter starten räknas inte.
            syncBtn.Click += async (s, e) =>
            {
                if (!busy) await DoSync();
                else if (unchecked(Environment.TickCount - busySince) > 700) CancelWork();
            };
            opts.Controls.Add(syncBtn);
            progress = new ProgressBar { Width = 160, Height = 10, Margin = new Padding(0, 14, 10, 0), Visible = false };
            opts.Controls.Add(progress);
            statusLabel = new Label { AutoSize = true, ForeColor = Muted, Margin = new Padding(0, 9, 6, 0) };
            opts.Controls.Add(statusLabel);
            openLink = new HandLink { Text = "Visa i mappen", AutoSize = true, Margin = new Padding(0, 9, 0, 0), Visible = false, LinkColor = Accent };
            openLink.LinkClicked += (s, e) => ShowInFolder(lastOutput);
            opts.Controls.Add(openLink);
            // efter Spara SRT…: den gamla filen som ligger kvar bredvid den nya (programmet skriver aldrig över). Följer "Visa i mappen".
            oldLink = new HandLink { Text = "Visa den gamla filen", AutoSize = true, Margin = new Padding(10, 9, 0, 0), Visible = false, LinkColor = Accent };
            oldLink.LinkClicked += (s, e) => ShowInFolder(oldFile);
            tips.SetToolTip(oldLink, "Den gamla undertexten skrevs inte över och ligger kvar bredvid den nya. Ta bort den själv när du har sett att den nya är bra, så visar spelaren bara en text.");
            openLink.VisibleChanged += (s, e) => { if (!openLink.Visible) oldLink.Visible = false; };
            opts.Controls.Add(oldLink);
            undoLink = new HandLink { Text = "Ångra", AutoSize = true, Margin = new Padding(0, 9, 0, 0), Visible = false, LinkColor = Accent };
            undoLink.LinkClicked += (s, e) => UndoChange();
            opts.Controls.Add(undoLink);
            // på en egen rad under: inställningar som avviker från det vanliga, så att de inte glöms bort i dialogen
            optInfo = new Label { AutoSize = true, ForeColor = Muted, Margin = new Padding(0, 0, 0, 4), Visible = false };
            // efter synk mot ljudet: spara det Whisper hörde, eller originaltexten (t.ex. engelska) som synkades mot ljudet
            saveTextBtn = new HandLink { Text = "Spara igenkänd text…", AutoSize = true, Margin = new Padding(12, 9, 0, 0), Visible = false, LinkColor = Accent };
            saveTextBtn.LinkClicked += (s, e) => { if (!busy) SaveTranscript(); };
            opts.Controls.Add(saveTextBtn);
            var optWrap = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top, ColumnCount = 1, RowCount = 2, Margin = new Padding(0) };
            optWrap.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            optWrap.RowStyles.Add(new RowStyle(SizeType.AutoSize)); optWrap.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            optWrap.Controls.Add(opts, 0, 0); optWrap.Controls.Add(optInfo, 0, 1);
            FitFlowHeight(opts);   // annars blir det tomrum mellan den här raden och resultatet
            root.Controls.Add(optWrap, 0, 3);

            // --- resultat
            // Kompakt, så att listan får platsen:
            // rad 1: beskedet (Bra / Kontrollera / Osäkert), en mening, länkar till svaga ställen och knappen Detaljer
            // rad 2: siffrorna, med samma färger som raderna i listan
            // rad 3: varningar (visas alltid), och under Detaljer resten: hur synken gjordes, färgerna och hur man redigerar
            verdictLabel = new Label { AutoSize = true, Font = new Font("Segoe UI Semibold", 11.5F), Margin = new Padding(0, 0, 14, 0) };
            summaryLabel = new Label { Anchor = AnchorStyles.Left | AnchorStyles.Right, UseMnemonic = false, Margin = new Padding(0, 4, 14, 0) };
            FitLabelHeight(summaryLabel);
            prevWeakLink = new HandLink { Text = "◀ Föregående ställe", AutoSize = true, Margin = new Padding(0, 4, 14, 0), Visible = false, LinkColor = Accent };
            nextWeakLink = new HandLink { Text = "Nästa ställe ▶", AutoSize = true, Margin = new Padding(0, 4, 14, 0), Visible = false, LinkColor = Accent };
            prevWeakLink.LinkClicked += (s, e) => JumpWeak(-1);
            nextWeakLink.LinkClicked += (s, e) => JumpWeak(1);
            tips.SetToolTip(prevWeakLink, "Skift+F4"); tips.SetToolTip(nextWeakLink, "F4");
            detailsBtn = MakeButton("", false); detailsBtn.Width = 124; detailsBtn.Height = 26; detailsBtn.Margin = new Padding(0);
            detailsBtn.Click += (s, e) => { SetDetails(!detailsOpen); Tools.SetSetting("details", detailsOpen ? "1" : "0"); };
            var vrow = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top, ColumnCount = 5, RowCount = 2, Margin = new Padding(10, 8, 10, 0) };
            vrow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            vrow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 3; i++) vrow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            vrow.Controls.Add(verdictLabel, 0, 0); vrow.Controls.Add(summaryLabel, 1, 0); vrow.Controls.Add(prevWeakLink, 2, 0); vrow.Controls.Add(nextWeakLink, 3, 0); vrow.Controls.Add(detailsBtn, 4, 0);

            chipPct = MakeChip(null, 80); chipRed = MakeChip(() => RedRow, 15); chipWeak = MakeChip(null, 0); chipProp = MakeChip(() => PropRow, 15); chipGrey = MakeChip(() => RefOnlyRow, 15);
            chipFixed = MakeChip(null, 0); chipSeg = MakeChip(null, 0); chipHi = MakeChip(null, 0); chipMeaning = MakeChip(null, 0); chipOver = MakeChip(null, 0);
            // stapeln framför procenttalet: röd under gränsen (95 %), annars grön
            chipPct.Paint += (s, e) =>
            {
                int bw = chipPct.Padding.Left * 72 / 80, bh = Math.Max(5, chipPct.Padding.Left * 7 / 80), y = (chipPct.Height - bh) / 2 + 1;
                using (var fill = new SolidBrush(HC ? SystemColors.Highlight : pctGood ? OkColor : RedRow)) e.Graphics.FillRectangle(fill, 0, y, (int)Math.Round(bw * Math.Max(0, Math.Min(1, pctFrac))), bh);
                using (var pen = new Pen(HC ? SystemColors.WindowText : Theme.BtnBorder)) e.Graphics.DrawRectangle(pen, 0, y, bw - 1, bh - 1);
            };
            tips.SetToolTip(chipProp, "Blå rader är förslag om att slå ihop eller dela rader. Högerklicka på raden för att godkänna eller avvisa." + ChipTip);
            tips.SetToolTip(chipGrey, "Grå rader finns bara i referensen och sparas inte." + ChipTip);
            tips.SetToolTip(chipFixed, "Rader märkta ✎ rättades vid inläsningen. Håll muspekaren över raden för att se vad som stod i filen." + ChipTip);
            // ett klick på rutan visar bara de raderna i listan, som valet i Visa. Ett klick till visar alla rader igen.
            ChipShows(chipRed, ViewOnlyRed); ChipShows(chipWeak, ViewWeak); ChipShows(chipProp, ViewProposals); ChipShows(chipGrey, ViewOnlyGrey); ChipShows(chipFixed, ViewFixed); ChipShows(chipOver, ViewOverlap);
            chips = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top, WrapContents = true, Margin = new Padding(10, 6, 10, 6) };
            chips.Controls.AddRange(new Control[] { chipPct, chipRed, chipWeak, chipOver, chipProp, chipGrey, chipFixed, chipSeg, chipHi, chipMeaning });
            FitFlowHeight(chips);
            notesLabel = new Label { Anchor = AnchorStyles.Left | AnchorStyles.Right, UseMnemonic = false, ForeColor = Theme.Warn, Margin = new Padding(10, 0, 10, 6), Visible = false };
            FitLabelHeight(notesLabel);

            detailsSep = new Panel { Height = 1, Dock = DockStyle.Top, Margin = new Padding(10, 0, 10, 0), BackColor = Theme.BtnBorder, Visible = false };
            detailsPanel = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top, ColumnCount = 3, RowCount = 2, Margin = new Padding(10, 8, 10, 10), Visible = false };
            string[] heads = { "Så gjordes synken", "Färgerna i listan", "Redigera i listan" };
            detailHead = new Label[3]; detailBody = new Label[3];
            for (int i = 0; i < 3; i++)
            {
                detailsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, DetailPct[i]));
                detailHead[i] = new Label { Text = heads[i], AutoSize = true, Font = new Font("Segoe UI Semibold", 9.5F), Margin = new Padding(0, 0, 16, 4) };
                detailBody[i] = new Label { Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top, UseMnemonic = false, Margin = new Padding(0, 0, 16, 0) };
                FitLabelHeight(detailBody[i]);
                detailsPanel.Controls.Add(detailHead[i], i, 0); detailsPanel.Controls.Add(detailBody[i], i, 1);
            }
            detailBody[2].Text = "Dubbelklicka – ändra text och tid\nCtrl+D – dela raden i två\nCtrl+R – synka om markerade rader\nInsert – lägg till en rad\nDelete – ta bort raden\nCtrl+Z – ångra";

            resBox = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top, ColumnCount = 1, RowCount = 5, Margin = new Padding(0, 2, 0, 6), BackColor = Card, Visible = false };
            resBox.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            resBox.Controls.Add(vrow, 0, 0); resBox.Controls.Add(chips, 0, 1); resBox.Controls.Add(notesLabel, 0, 2); resBox.Controls.Add(detailsSep, 0, 3); resBox.Controls.Add(detailsPanel, 0, 4);
            root.Controls.Add(resBox, 0, 4);
            root.Resize += (s, e) => LayoutResult();
            SetDetails(Tools.GetSetting("details", "0") == "1");   // minns om Detaljer var utfällt

            // --- förhandsvisning
            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterWidth = 6, BackColor = Bg };
            list = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, GridLines = false, HideSelection = false, BorderStyle = BorderStyle.None };
            // Listan ritas delvis av programmet (OwnerDraw):
            // - mörkt läge: kolumnrubrikerna, eftersom Windows mörka tema ritar dem med grå text
            // - raden under muspekaren (båda lägena) och den markerade raden i mörkt läge, som annars blir grå på grå
            // Allt annat ritas av Windows som vanligt. Högkontrast ritas helt av Windows.
            list.OwnerDraw = !HC;
            int hotRow = -1;
            Action<int> redrawRow = i => { if (i >= 0 && i < list.Items.Count) list.Invalidate(list.GetItemRect(i)); };
            list.MouseMove += (s, e) =>
            {
                var it = list.GetItemAt(e.X, e.Y);
                int i = it != null ? it.Index : -1;
                list.Cursor = !busy && OnPlayCell(e.Location) != null ? Theme.Hand : Cursors.Default;   // play-knappen
                if (i == hotRow) return;
                int old = hotRow; hotRow = i;
                redrawRow(old); redrawRow(i);
            };
            list.MouseLeave += (s, e) => { int old = hotRow; hotRow = -1; redrawRow(old); };
            list.DrawColumnHeader += (s, e) =>
            {
                if (!Theme.Dark) { e.DrawDefault = true; return; }
                using (var bg = new SolidBrush(Theme.Card)) e.Graphics.FillRectangle(bg, e.Bounds);
                using (var pen = new Pen(Theme.BtnBorder))
                {
                    e.Graphics.DrawLine(pen, e.Bounds.Right - 1, e.Bounds.Top + 4, e.Bounds.Right - 1, e.Bounds.Bottom - 5);
                    e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                }
                var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine |
                    (e.Header.TextAlign == HorizontalAlignment.Right && e.ColumnIndex > 0 ? TextFormatFlags.Right : TextFormatFlags.Left);   // Windows vänsterjusterar alltid första kolumnen
                var r = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, e.Header.Text, list.Font, r, Theme.Title, flags);
            };
            // true = programmet ritar raden: markerad i mörkt läge, eller under muspekaren (och inte markerad)
            Func<ListViewItem, bool> ownRow = it => (Theme.Dark && it.Selected) || (it.Index == hotRow && !it.Selected);
            // DrawDefault = false här, så att DrawSubItem anropas för varje cell
            list.DrawItem += (s, e) => e.DrawDefault = false;
            list.DrawSubItem += (s, e) =>
            {
                bool own = ownRow(e.Item);
                // Programmet ritar alla celler (play-knappen i länkfärg, texten i radens färg), utom på en markerad rad i ljust läge, som Windows ritar
                // (play-knappen ritas alltid av programmet, eftersom cellens text är till för skärmläsare: "Spela rad 12")
                bool winSel = !own && e.Item.Selected;
                if (winSel && e.ColumnIndex != 0) { e.DrawDefault = true; return; }
                bool sel = e.Item.Selected;
                // första kolumnen får hela radens yta: begränsa till kolumnens bredd
                var b = e.ColumnIndex == 0 ? new Rectangle(e.Bounds.X, e.Bounds.Y, e.Header.Width, e.Bounds.Height) : e.Bounds;
                Color cellBg = winSel ? (list.Focused ? SystemColors.Highlight : SystemColors.Control) : !own ? e.Item.BackColor : sel ? Theme.SelBg : Theme.HotBg;
                using (var bg = new SolidBrush(cellBg)) e.Graphics.FillRectangle(bg, b);
                // fokusramen (t.ex. efter Ctrl+pil) ritade Windows förut
                if (e.Item.Focused && list.Focused && !sel)
                {
                    // en ram runt hela raden: ritas cell för cell, klippt till cellen
                    var clip = e.Graphics.Clip;
                    e.Graphics.SetClip(b);
                    ControlPaint.DrawFocusRectangle(e.Graphics, e.Item.Bounds);
                    e.Graphics.Clip = clip;
                }
                if (e.ColumnIndex == 0)
                {
                    // en triangel i länkfärgen, lite större när muspekaren är över raden
                    float h = b.Height * (e.Item.Index == hotRow ? 0.62f : 0.5f), w = h * 0.9f;
                    float x0 = b.X + (b.Width - w) / 2f, y0 = b.Y + (b.Height - h) / 2f;
                    var old = e.Graphics.SmoothingMode;
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var br = new SolidBrush(winSel ? (list.Focused ? SystemColors.HighlightText : Theme.Link) : sel ? Color.White : Theme.Link))
                        e.Graphics.FillPolygon(br, new[] { new PointF(x0, y0), new PointF(x0 + w, y0 + h / 2f), new PointF(x0, y0 + h) });
                    e.Graphics.SmoothingMode = old;
                    return;
                }
                var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix |
                    (e.Header.TextAlign == HorizontalAlignment.Right && e.ColumnIndex > 0 ? TextFormatFlags.Right : TextFormatFlags.Left);   // Windows vänsterjusterar alltid första kolumnen
                // radens egen färg (röd, blå, grå) behålls när muspekaren är över
                // samma marginaler som Windows: 6 px i första kolumnen, 2 px vänster och 3 px höger i övriga
                var tr = e.ColumnIndex == 0 ? new Rectangle(b.X + 6, b.Y, b.Width - 8, b.Height) : new Rectangle(b.X + 2, b.Y, b.Width - 5, b.Height);
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, e.Item.Font, tr, sel ? Color.White : e.Item.ForeColor, flags);
            };
            float k = 1f;
            using (var gr = CreateGraphics()) k = gr.DpiX / 96f;
            list.Columns.Add("▶", (int)(34 * k));   // play-knapp på varje rad: spelar filmen runt raden
            list.Columns.Add("#", (int)(110 * k), HorizontalAlignment.Right);   // "Dela? 12" / "Ihop? 12" på förslagsrader, ⚠ på svaga ställen, ✎ på rader som rättades vid inläsningen
            list.Columns.Add("Före synk", (int)(95 * k));
            list.Columns.Add("Synkad start", (int)(95 * k));
            list.Columns.Add("Synkad slut", (int)(95 * k));
            list.Columns.Add("Flyttad", (int)(75 * k), HorizontalAlignment.Right);
            list.Columns.Add("Synkad text", (int)(300 * k));
            list.Columns.Add("Referenstid", (int)(95 * k));
            list.Columns.Add("Referens (samtidigt)", (int)(300 * k));
            // textkolumnerna delar på bredden som blir över, så att listan inte får en vågrät rullist
            list.ClientSizeChanged += (s, e) =>
            {
                int fixedW = 0;
                foreach (ColumnHeader ch in list.Columns) if (ch.Index != 6 && ch.Index != 8) fixedW += ch.Width;
                int w = Math.Max((int)(120 * k), (list.ClientSize.Width - fixedW - 2) / 2);   // 120: i det minsta fönstret (940 brett) ryms kolumnerna utan vågrät rullist
                list.Columns[6].Width = w; list.Columns[8].Width = w;
            };
            list.SelectedIndexChanged += (s, e) =>
            {
                if (list.SelectedIndices.Count > 0 && synced != null && rowCue != null && list.SelectedIndices[0] < rowCue.Length)
                {
                    int row = list.SelectedIndices[0];
                    int ci = rowCue[row];
                    var c = ci >= 0 ? synced[ci] : rowRef[row];
                    if (c == null) return;
                    timeline.Center = (c.Start + c.End) / 2; timeline.Highlight = ci >= 0 ? c : null; timeline.Invalidate();
                }
            };
            // redigera rader: dubbelklick/Enter = ändra, Ctrl+D = dela, Insert = lägg till, Delete = ta bort, F3 = nästa röda rad, Ctrl+Z = ångra
            list.MultiSelect = true;
            list.ShowItemToolTips = true;
            list.DoubleClick += (s, e) => { if (OnPlayCell(list.PointToClient(Cursor.Position)) == null) EditSelected(); };   // inte vid dubbelklick på play-knappen
            list.MouseUp += (s, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                var it = OnPlayCell(e.Location);
                if (it != null) PlayRow(it.Index);
            };
            list.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete) { DeleteSelected(); e.Handled = true; }
                else if (e.KeyCode == Keys.Return) { EditSelected(); e.Handled = true; }
                else if (e.KeyCode == Keys.Insert) { AddRow(); e.Handled = true; }
                else if (e.Control && e.KeyCode == Keys.D) { SplitSelected(); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.Control && e.KeyCode == Keys.R) { ResyncSelected(); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.P && !e.Control && !e.Alt) { PlaySelected(); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.Control && e.KeyCode == Keys.A) { foreach (ListViewItem it in list.Items) it.Selected = true; e.Handled = true; }
            };
            var menu = new ContextMenuStrip();
            var miEdit = new ToolStripMenuItem("Ändra rad…", null, (s, e) => EditSelected()) { ShortcutKeyDisplayString = "Enter" };
            var miPlay = new ToolStripMenuItem("Spela upp i filmen", null, (s, e) => PlaySelected()) { ShortcutKeyDisplayString = "P" };
            var miSplit = new ToolStripMenuItem("Dela rad…", null, (s, e) => SplitSelected()) { ShortcutKeyDisplayString = "Ctrl+D" };
            var miResync = new ToolStripMenuItem("Synka om markerade rader", null, (s, e) => ResyncSelected()) { ShortcutKeyDisplayString = "Ctrl+R" };
            var miAdd = new ToolStripMenuItem("Lägg till rad…", null, (s, e) => AddRow()) { ShortcutKeyDisplayString = "Insert" };
            var miDel = new ToolStripMenuItem("Ta bort markerade rader", null, (s, e) => DeleteSelected()) { ShortcutKeyDisplayString = "Delete" };
            var miCaps = new ToolStripMenuItem("Rätta stora bokstäver", null, async (s, e) => await FixCaps(SelectedCues()));
            var miOver = new ToolStripMenuItem("Rätta överlappningen", null, (s, e) => FixOverlaps(SelectedCues()));
            var miNext = new ToolStripMenuItem("Gå till nästa röda rad", null, (s, e) => NextUnmatched()) { ShortcutKeyDisplayString = "F3" };
            var miUndo = new ToolStripMenuItem("Ångra", null, (s, e) => UndoChange()) { ShortcutKeyDisplayString = "Ctrl+Z" };
            var miAccept = new ToolStripMenuItem("Godkänn förslaget", null, (s, e) => AcceptProposals(SelectedProposals()));
            var miReject = new ToolStripMenuItem("Avvisa förslaget", null, (s, e) => RejectProposals(SelectedProposals()));
            var miAcceptAll = new ToolStripMenuItem("Godkänn alla förslag", null, (s, e) => AcceptProposals(proposals));
            var propSep = new ToolStripSeparator();
            menu.Items.AddRange(new ToolStripItem[] { miPlay, new ToolStripSeparator(), miEdit, miSplit, miAdd, miDel, miResync, miCaps, miOver, new ToolStripSeparator(), miNext, miUndo, propSep, miAccept, miReject, miAcceptAll });
            menu.Opening += (s, e) =>
            {
                if (synced == null || busy) { e.Cancel = true; return; }
                int n = SelectedCues().Count;
                bool refOnly = list.SelectedIndices.Count == 1 && rowCue != null && rowCue[list.SelectedIndices[0]] < 0 && !(rowProp != null && rowProp[list.SelectedIndices[0]] >= 0);
                miEdit.Text = refOnly ? "Lägg till rad här…" : "Ändra rad…";
                miEdit.Enabled = (n == 1 && list.SelectedIndices.Count == 1) || refOnly;
                // dela: en egen rad (inte grå, inte "→ blir") med minst två ord
                miSplit.Enabled = n == 1 && list.SelectedIndices.Count == 1 && LineAligner.DefaultSplit(synced[SelectedCues()[0]].Text) >= 0;
                miPlay.Enabled = list.SelectedIndices.Count == 1;
                miDel.Enabled = n > 0;
                miDel.Text = n > 1 ? "Ta bort " + n + " markerade rader" : "Ta bort markerad rad";
                // synka om: mot en text följer radindelningen med, mot ljud flyttas bara tiderna
                miResync.Enabled = n > 0;
                miResync.Text = (n > 1 ? "Synka om " + n + " markerade rader" : "Synka om markerad rad") + (refIsText && refHasText ? ", med radindelning som referensen" : "");
                int nCaps = SelectedCues().Count(i => Casing.IsCaps(result.Output[i].Text));
                miCaps.Visible = nCaps > 0;
                miCaps.Text = "Rätta stora bokstäver" + (nCaps > 1 ? " på " + nCaps + " markerade rader" : " på markerad rad");
                var selOver = SelectedCues();
                int nOver = overlaps.Count(o => o.Action != OverlapAction.ByHand && (selOver.Contains(o.First) || selOver.Contains(o.Second)));
                miOver.Visible = nOver > 0;
                miOver.Text = nOver > 1 ? "Rätta " + nOver + " överlappningar" : "Rätta överlappningen";
                miNext.Enabled = rowMatched != null && rowMatched.Any(m => !m);
                miUndo.Enabled = undo.Count > 0;
                int np = SelectedProposals().Count;
                propSep.Visible = miAccept.Visible = miReject.Visible = miAcceptAll.Visible = proposals.Count > 0;
                miAccept.Enabled = miReject.Enabled = np > 0;
                miAccept.Text = np > 1 ? "Godkänn " + np + " markerade förslag" : "Godkänn förslaget";
                miReject.Text = np > 1 ? "Avvisa " + np + " markerade förslag" : "Avvisa förslaget";
                miAcceptAll.Text = "Godkänn alla förslag (" + proposals.Count + ")";
            };
            list.ContextMenuStrip = menu;
            split.Panel1.Controls.Add(list);
            // val av vilka rader som visas (läggs till efter listan så att den dockas överst)
            var vbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Margin = new Padding(0), Padding = new Padding(0, 0, 0, 4) };
            vbar.Controls.Add(new Label { Text = "&Visa:", AutoSize = true, Margin = new Padding(0, 7, 6, 0) });
            viewCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340, Margin = new Padding(0, 3, 12, 0), AccessibleName = "Vilka rader listan visar" };
            viewCombo.Items.AddRange(new object[] {
                "Alla rader",
                "Dölj grå rader (finns bara i referensen)",
                "Bara röda rader (ingen referenstext samtidigt)",
                "Bara förslag (blå rader att slå ihop eller dela)",
                "Bara rättade rader (märkta ✎, ändrade vid inläsningen)",
                "Bara rader som betydelsejämförelsen flyttar (märkta ⇄)",
                "Bara grå rader (finns bara i referensen)",
                "Bara rader att kontrollera (märkta ⚠)",
                "Bara rader som överlappar varandra (märkta ≡)" });
            int view; if (!int.TryParse(Tools.GetSetting("view", "0"), out view) || view < 0 || view >= viewCombo.Items.Count) view = ViewAll;
            viewCombo.SelectedIndex = view;
            viewCombo.SelectedIndexChanged += (s, e) =>
            {
                Tools.SetSetting("view", viewCombo.SelectedIndex.ToString());
                showAllBtn.Visible = viewCombo.SelectedIndex != ViewAll;
                if (result != null) RefreshPreview();
            };
            vbar.Controls.Add(viewCombo);
            // ett klick tillbaka till hela listan, oavsett om urvalet gjordes i Visa eller med en ruta i resultatet
            showAllBtn = MakeButton("Visa alla rader", false); showAllBtn.Width = 120; showAllBtn.Height = 27; showAllBtn.Margin = new Padding(0, 2, 12, 0);
            showAllBtn.Visible = view != ViewAll;
            showAllBtn.Click += (s, e) => { if (busy) return; viewCombo.SelectedIndex = ViewAll; list.Focus(); };
            tips.SetToolTip(showAllBtn, "Listan visar bara en del av raderna. Klicka för att se alla igen.");
            vbar.Controls.Add(showAllBtn);
            // förslag om att dela/slå ihop rader är avstängda från början (ägarens val) och sparas mellan körningar
            proposeCheck = new CheckBox { Text = "Föreslå radindelning som referensen", AutoSize = true, Margin = new Padding(0, 6, 12, 0), Checked = Tools.GetSetting("propose", "0") == "1" };
            proposeCheck.CheckedChanged += (s, e) =>
            {
                if (proposeQuiet) return;
                Tools.SetSetting("propose", proposeCheck.Checked ? "1" : "0");
                if (result != null) RefreshPreview();
            };
            vbar.Controls.Add(proposeCheck);
            ShowAutoAccept();
            viewInfo = new Label { AutoSize = true, ForeColor = Muted, Margin = new Padding(0, 7, 12, 0) };
            vbar.Controls.Add(viewInfo);
            acceptAllLink = new HandLink { AutoSize = true, Margin = new Padding(0, 7, 0, 0), Visible = false, LinkColor = Accent };
            acceptAllLink.LinkClicked += (s, e) => AcceptProposals(proposals);
            vbar.Controls.Add(acceptAllLink);
            // rättar alla ställen där två rader syns samtidigt (syns bara när det finns något att rätta)
            overlapLink = new HandLink { AutoSize = true, Margin = new Padding(12, 7, 12, 0), Visible = false, LinkColor = Accent };
            overlapLink.LinkClicked += (s, e) => FixOverlaps(null);
            tips.SetToolTip(overlapLink, "Ändrar tiderna så att bara en text syns åt gången. Håll muspekaren över en rad märkt ≡ för att se förslaget. Ctrl+Z ångrar.");
            vbar.Controls.Add(overlapLink);
            // växlar mellan den vanliga synken och synken med betydelsejämförelsen (syns bara när jämförelsen flyttade något)
            meaningLink = new HandLink { AutoSize = true, Margin = new Padding(12, 7, 16, 0), Visible = false, LinkColor = Accent };
            meaningLink.LinkClicked += (s, e) => SwitchMeaning();
            vbar.Controls.Add(meaningLink);
            // sök i texten (Ctrl+F): Enter = nästa träff, Skift+Enter = föregående, Esc = töm
            // en egen rad i raden, så att etikett, ruta och träffar håller ihop när fönstret är smalt
            var srow = new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Margin = new Padding(0) };
            srow.Controls.Add(new Label { Text = "Sö&k:", AutoSize = true, Margin = new Padding(0, 7, 6, 0) });
            searchBox = new TextBox { Width = 200, Margin = new Padding(0, 3, 8, 0), AccessibleName = "Sök i texten" };
            searchBox.TextChanged += (s, e) => Find(0);
            searchBox.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Return) { Find(e.Shift ? -1 : 1); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Escape && searchBox.TextLength > 0) { searchBox.Clear(); list.Focus(); e.Handled = true; e.SuppressKeyPress = true; }
            };
            srow.Controls.Add(searchBox);
            searchPrev = new HandLink { Text = "Föregående", AutoSize = true, Margin = new Padding(0, 7, 8, 0), LinkColor = Accent };
            searchNext = new HandLink { Text = "Nästa", AutoSize = true, Margin = new Padding(0, 7, 8, 0), LinkColor = Accent };
            searchPrev.LinkClicked += (s, e) => Find(-1);
            searchNext.LinkClicked += (s, e) => Find(1);
            srow.Controls.Add(searchPrev); srow.Controls.Add(searchNext);
            searchInfo = new Label { AutoSize = true, ForeColor = Muted, Margin = new Padding(0, 7, 0, 0) };
            srow.Controls.Add(searchInfo);
            vbar.Controls.Add(srow);
            split.Panel1.Controls.Add(vbar);
            timeline = new TimelinePanel { Dock = DockStyle.Fill };
            split.Panel2.Controls.Add(timeline);
            split.FixedPanel = FixedPanel.Panel2;
            root.Controls.Add(split, 0, 5);
            // Litet fönster (t.ex. en bärbar dator med 200 % skalning): listan ska alltid synas.
            // 1. Räcker höjden inte till både listan och tidslinjen göms tidslinjen.
            // 2. Räcker den inte ens till listan (rubrik och ungefär åtta rader) blir root högre än fönstret, och då rullar scroller.
            // Bredden följer alltid fönstret. Raden med Spara ligger utanför och syns alltid.
            // Tidslinjens höjd (med avdelaren): när texterna ovanför växer kläms den ihop ett ögonblick, och då ska den få tillbaka höjden.
            // Drar man i avdelaren gäller den nya höjden.
            int tlWant = 0; bool dragging = false;
            split.SplitterMoving += (s, e) => dragging = true;
            split.SplitterMoved += (s, e) => { if (dragging && !fitting) tlWant = split.Height - split.SplitterDistance; dragging = false; };
            fitList = () =>
            {
                if (fitting || IsDisposed || WindowState == FormWindowState.Minimized) return;
                fitting = true;
                try
                {
                    float kk = DeviceDpi / 96f;
                    int tl = (int)(TimelineHeight * kk);
                    // två varv: visas rullisten blir rutan smalare, och då kan texter brytas om och rader bli högre
                    for (int pass = 0; pass < 2; pass++)
                    {
                        int w = scroller.ClientSize.Width, viewH = scroller.ClientSize.Height;
                        if (w <= 0 || viewH <= 0) return;
                        if (root.Width != w) root.Width = w;
                        int[] rh = root.GetRowHeights();
                        int others = root.Padding.Vertical;
                        for (int i = 0; i < rh.Length - 1; i++) others += rh[i];
                        bool hideTl;
                        int h = FitHeight(viewH, others, vbar.Height, kk, out hideTl);
                        if (root.Height != h) root.Height = h;
                        if (split.Panel2Collapsed != hideTl)
                        {
                            split.Panel2Collapsed = hideTl;
                            if (!hideTl) try { split.SplitterDistance = Math.Max(80, split.Height - tl); } catch { }
                        }
                    }
                    if (!split.Panel2Collapsed && tlWant > 0 && split.Height - split.SplitterDistance < tlWant && split.Height - tlWant >= 80)
                        try { split.SplitterDistance = split.Height - tlWant; } catch { }
                }
                finally { fitting = false; }
            };
            scroller.Resize += (s, e) => fitList();
            // Layout-händelsen kommer före själva placeringen, så radernas nya höjder läses strax efteråt
            bool fitPending = false;
            root.Layout += (s, e) =>
            {
                if (fitting || fitPending || !IsHandleCreated) return;
                fitPending = true;
                BeginInvoke(new Action(() => { fitPending = false; fitList(); }));
            };
            Shown += (s, e) => BeginInvoke(new Action(() =>
            {
                RelayoutAll(root);   // höjder som sattes medan fönstret skalades (t.ex. 200 %) ska gälla innan listan får sin plats
                tlWant = (int)(105 * k);
                try { split.SplitterDistance = Math.Max(80, split.Height - tlWant); } catch { }
                fitList();
            }));

            // --- spara
            var ctrls = new List<Control>();
            ctrls.Add(new Label { Text = "Extra justering (ms):", AutoSize = true, Margin = new Padding(0, 0, 6, 0) });
            extraNum = new NumericUpDown { Minimum = -600000, Maximum = 600000, Increment = 100, Width = 90, Margin = new Padding(0, 0, 4, 0) };
            extraNum.ValueChanged += (s, e) => { RefreshPreview(); if (result != null) unsaved = true; };
            ctrls.Add(extraNum);
            ctrls.Add(new Label { Text = "(+ = senare, − = tidigare)", AutoSize = true, ForeColor = Muted, Margin = new Padding(0, 0, 20, 0) });
            ctrls.Add(new Label { Text = "Språkkod:", AutoSize = true, Margin = new Padding(0, 0, 6, 0) });
            langBox = new TextBox { Text = "sv", Width = 50, Margin = new Padding(0, 0, 20, 0) };
            ctrls.Add(langBox);
            saveBtn = MakeButton(SaveLabel, true); saveBtn.Enabled = false; saveBtn.Width = 130; saveBtn.Height = 34; saveBtn.Margin = new Padding(0, 0, 6, 0);
            saveBtn.Click += (s, e) => SaveSrt();
            ctrls.Add(saveBtn);
            muxBtn = MakeButton("Lägg in i &MKV…", false); muxBtn.Enabled = false; muxBtn.Width = 140; muxBtn.Height = 34;
            // samma knapp är Avbryt medan MKV-filen skapas, med samma skydd mot dubbelklick som Synka
            muxBtn.Click += async (s, e) =>
            {
                if (!busy) await MuxIntoMkv();
                else if (busyBtn == muxBtn && unchecked(Environment.TickCount - busySince) > 700) CancelWork();
            };
            ctrls.Add(muxBtn);
            // tabell (FlowLayoutPanel placerar NumericUpDown fel vid hög DPI)
            var brow = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top, ColumnCount = ctrls.Count + 4, RowCount = 1, Margin = new Padding(0) };
            for (int i = 0; i < ctrls.Count; i++)
            {
                brow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                ctrls[i].Anchor = AnchorStyles.Left;
                brow.Controls.Add(ctrls[i], i, 0);
            }
            brow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 3; i++) brow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var installLink = new HandLink { Text = "Installera…", AutoSize = true, Anchor = AnchorStyles.Right, LinkColor = Accent, Margin = new Padding(3, 0, 14, 0), Visible = !Installer.RunningInstalled };
            installLink.LinkClicked += (s, e) => InstallNow();
            tips.SetToolTip(installLink, "Lägger Text Sync i Startmenyn. Sedan kan programmet uppdatera sig med ett klick.");
            brow.Controls.Add(installLink, ctrls.Count + 1, 0);
            // Nyheter: vad som är ändrat i varje version (fönstret NewsDialog). Finns alltid, också när ingen ny version finns.
            var newsLink = new HandLink { Text = "Nyheter", AutoSize = true, Anchor = AnchorStyles.Right, LinkColor = Accent, Margin = new Padding(3, 0, 14, 0) };
            newsLink.LinkClicked += (s, e) => ShowNews();
            tips.SetToolTip(newsLink, "Visar vad som är nytt i den här versionen och i de senaste versionerna.");
            brow.Controls.Add(newsLink, ctrls.Count + 2, 0);
            helpLink = new HandLink { Text = "Hjälp", AutoSize = true, Anchor = AnchorStyles.Right, LinkColor = Accent };
            helpLink.LinkClicked += (s, e) => ShowHelp();
            brow.Controls.Add(helpLink, ctrls.Count + 3, 0);
            // raden med Spara ligger under rutan som rullar, så att den alltid syns
            var foot = new Panel { Dock = DockStyle.Bottom, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(16, 8, 16, 18) };
            foot.Controls.Add(brow);
            Controls.Add(foot);

            UpdateOptInfo();
            Theme.Apply(this, null);
            Theme.ApplyMenu(list.ContextMenuStrip);
            // "Som Windows": följ med när mörkt läge slås på eller av i Windows
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            // Skalningen (t.ex. 200 %) slås på först här, när alla delar finns. Sätts den överst i konstruktorn skalas ett delträd
            // varje gång det läggs till, och en kontroll som har fått ny höjd däremellan skalas en gång till (marginaler blev 24 i stället för 12).
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ResumeLayout(true);
        }

        const int TimelineHeight = 105, MinListHeight = 190;   // vid 100 %: tidslinjen, och listans rubrik med ungefär åtta rader

        // Höjden på det som rullar (root) i ett fönster där viewH punkter syns, others är höjden på allt utom listan och tidslinjen,
        // och barH är raden Visa/Sök ovanför listan. Listan får alltid minst MinListHeight: räcker fönstret inte blir höjden större
        // än viewH, och då rullar innehållet. hideTimeline = tidslinjen göms, eftersom den inte får plats tillsammans med listan.
        internal static int FitHeight(int viewH, int others, int barH, float scale, out bool hideTimeline)
        {
            int minSplit = barH + (int)(MinListHeight * scale);
            int h = Math.Max(viewH, others + minSplit);
            hideTimeline = h - others < minSplit + (int)(TimelineHeight * scale);
            return h;
        }

        // Raden vars play-knapp (första kolumnen) ligger under punkten, annars null. HitTest tar hänsyn till rullning.
        ListViewItem OnPlayCell(Point pt)
        {
            var hit = list.HitTest(pt);
            return hit.Item != null && hit.SubItem == hit.Item.SubItems[0] ? hit.Item : null;
        }

        void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category != UserPreferenceCategory.General || Theme.Mode != Theme.Auto || IsDisposed || !IsHandleCreated) return;
            BeginInvoke(new Action(ApplyTheme));
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            base.OnFormClosed(e);
        }

        // Dialogen Inställningar. Valen läggs i de dolda kryssrutorna, vars händelser sparar dem och ändrar texten direkt
        // (text för hörselskadade som en ändring som går att ångra, formatering utan att texten i minnet ändras).
        void OpenSettings()
        {
            if (busy) return;
            using (var d = new SettingsDialog(themeIndex, !HC, fpsCheck.Checked, hiCheck.Checked, plainCheck.Checked, Srt.SaveFormat, meaningCheck.Checked, autoAccept, useParakeet, ClaudeCode.ForCaps, ClaudeCode.ForOcr))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (d.SrtFormat != Srt.SaveFormat)
                {
                    Srt.SaveFormat = d.SrtFormat;
                    Tools.SetSetting("srtformat", Srt.SaveFormat.ToString());
                    Log.Info("SRT-filen sparas för: " + SettingsDialog.FormatNames[Srt.SaveFormat]);
                    UpdateOptInfo();
                    // en fil som redan är sparad ändras inte av inställningen
                    if (synced != null && !busy) { SetStatus("Gäller nästa gång du sparar. Klicka " + SaveName + " för att spara om filen.", false); openLink.Visible = false; }
                }
                if (d.ThemeIndex != themeIndex)
                {
                    themeIndex = d.ThemeIndex;
                    Theme.Mode = themeIndex == 1 ? Theme.Light : themeIndex == 2 ? Theme.Dark_ : Theme.Auto;
                    ApplyTheme();
                }
                fpsCheck.Checked = d.DetectFps;
                hiCheck.Checked = d.RemoveHi;
                plainCheck.Checked = d.StripFormatting;
                meaningCheck.Checked = d.CompareMeaning;
                if (d.ClaudeCaps != ClaudeCode.ForCaps || d.ClaudeOcr != ClaudeCode.ForOcr)
                {
                    ClaudeCode.ForCaps = d.ClaudeCaps; ClaudeCode.ForOcr = d.ClaudeOcr;
                    Log.Info("Hjälp av Claude: stora bokstäver " + (d.ClaudeCaps ? "på" : "av") + ", läsfel i bildtext " + (d.ClaudeOcr ? "på" : "av"));
                    UpdateOptInfo();
                }
                if (d.UseParakeet != useParakeet)
                {
                    useParakeet = d.UseParakeet;
                    Tools.SetSetting("textengine", useParakeet ? "parakeet" : "whisper");
                    Log.Info("Text ur ljudet görs med: " + (useParakeet ? "Parakeet" : "Whisper"));
                    UpdateOptInfo();
                    if (result != null) SetStatus("Gäller nästa gång en text skapas ur ljudet, och nästa synk mot Ljud C.", false);
                }
                if (d.AutoAccept != autoAccept)
                {
                    autoAccept = d.AutoAccept;
                    Tools.SetSetting("autoaccept", autoAccept ? "1" : "0");
                    Log.Info("Godkänn förslag om radindelning automatiskt: " + (autoAccept ? "på" : "av"));
                    ShowAutoAccept();
                    UpdateOptInfo();
                    if (result != null)
                    {
                        // slås inställningen på godkänns förslagen i texten som visas direkt (Ctrl+Z ångrar)
                        RefreshPreview();
                        if (AutoAccept() == null)
                            SetStatus(!autoAccept ? "Förslag om radindelning godkänns inte längre automatiskt. Det som redan är gjort står kvar (Ctrl+Z ångrar)."
                                : refIsText && refHasText ? "Det finns inga förslag om radindelning att godkänna i den här texten."
                                : "Förslag om radindelning görs bara mot text, inte mot ljud.", false);
                    }
                }
            }
        }

        internal static string SaveName { get { return SaveLabel.Replace("&", ""); } }   // knappens namn i meddelanden
        static string SaveLabel { get { return SubStyle.Own ? "S&para ASS…" : "S&para SRT…"; } }

        void ShowStyleLink()
        {
            if (styleLink == null) return;
            styleLink.Text = (tgtStyle == null ? "Textens utseende" : "Utseende i filen: " + tgtStyle.Short) + (SubStyle.Own ? ". Sparas med eget utseende…" : ". Ändra…");
            if (tgtStyle == null && !SubStyle.Own) styleLink.Text = "Textens utseende…";
        }

        // Dialogen Textens utseende. Valet gäller allt som sparas sedan, också i MKV-filer och i Hel säsong.
        void OpenStyle()
        {
            if (busy) return;
            var cues = synced ?? tgtCues;
            var show = cues == null ? null : cues.FirstOrDefault(c => c.Text.Contains("\n") && c.Text.Length > 30 && !PlayerForm.IsTop(c)) ?? cues.FirstOrDefault();
            using (var d = new StyleDialog(SubStyle.Own, SubStyle.Current, tgtStyle, show == null ? null : show.Text))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                bool changed = d.Own != SubStyle.Own || (d.Own && !d.Style.Same(SubStyle.Current));
                SubStyle.Store(d.Own, d.Style);
                if (!changed) return;
                saveBtn.Text = SaveLabel;
                ShowStyleLink(); UpdateOptInfo();
                if (player != null && !player.IsDisposed) player.SetStyle(SubStyle.Own ? SubStyle.Current : SubStyle.Recommended);
                if (tgtCues != null && !TargetFromAudio) ShowTargetInfo();   // "Sparas som SRT…" stämmer kanske inte längre
                SetStatus(SubStyle.Own ? "Texten sparas nu som ASS med ditt utseende." : "Texten sparas nu som SRT, och spelaren bestämmer utseendet.", true);
                openLink.Visible = false;
            }
        }

        // Med inställningen "Godkänn förslag om radindelning automatiskt" räknas förslagen alltid, så rutan ovanför listan visar det och går inte att kryssa ur
        void ShowAutoAccept()
        {
            if (proposeCheck == null) return;
            proposeCheck.Enabled = !autoAccept;
            // rutan visas ikryssad utan att det egna valet (propose) ändras: det kommer tillbaka när inställningen slås av
            proposeQuiet = true;
            proposeCheck.Checked = autoAccept || Tools.GetSetting("propose", "0") == "1";
            proposeQuiet = false;
            proposeCheck.Text = autoAccept ? "Radindelning som referensen godkänns automatiskt (Inställningar)" : "Föreslå radindelning som referensen";
        }

        // "Inställningar: text för hörselskadade tas bort · formatering tas bort". Tomt (dolt) när allt är som vanligt.
        void UpdateOptInfo()
        {
            if (optInfo == null || fpsCheck == null || hiCheck == null || plainCheck == null) return;
            var parts = new List<string>();
            if (hiCheck.Checked) parts.Add("text för hörselskadade tas bort");
            if (plainCheck.Checked) parts.Add("kursiv och annan formatering tas bort");
            if (!fpsCheck.Checked) parts.Add("bildfrekvensfel upptäcks inte");
            if (meaningCheck != null && meaningCheck.Checked) parts.Add("radernas betydelse jämförs");
            if (autoAccept) parts.Add("radindelning som referensen godkänns automatiskt");
            if (ClaudeCode.ForCaps || ClaudeCode.ForOcr)
                parts.Add("Claude hjälper till med " + (ClaudeCode.ForCaps && ClaudeCode.ForOcr ? "stora bokstäver och läsfel i bildtext" : ClaudeCode.ForCaps ? "stora bokstäver" : "läsfel i bildtext"));
            if (useParakeet) parts.Add("text ur ljudet görs med Parakeet");
            if (SubStyle.Own) parts.Add("texten sparas som ASS med eget utseende");
            if (!SubStyle.Own && Srt.SaveFormat == Srt.FormatUtf8) parts.Add("SRT sparas som UTF-8 utan BOM");
            if (!SubStyle.Own && Srt.SaveFormat == Srt.FormatLegacy) parts.Add("SRT sparas för mycket gamla spelare");
            optInfo.Text = parts.Count == 0 ? "" : "Inställningar: " + string.Join("  ·  ", parts);
            optInfo.Visible = parts.Count > 0;
        }

        // Byt mellan ljust och mörkt medan programmet körs
        void ApplyTheme()
        {
            if (HC) return;
            bool dark = Theme.WantDark(Theme.Mode);
            if (dark == Theme.Dark) return;
            var map = Theme.Set(dark);
            SuspendLayout();
            Theme.Apply(this, map);
            Theme.ApplyMenu(list.ContextMenuStrip);
            if (player != null) { Theme.Apply(player, map); player.StyleText(); player.Invalidate(true); }
            ResumeLayout(true);
            if (result != null) RefreshPreview();   // radfärgerna i listan
            Invalidate(true);
        }

        // Fönstret får aldrig bli större än skärmen (t.ex. laptop med 150 % skalning).
        // Storlek, plats och maximerat läge från förra gången används om de finns (`window` i settings.txt),
        // annars hamnar fönstret mitt på skärmen där muspekaren är.
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            Rectangle saved, fit = Rectangle.Empty; bool max;
            bool have = Tools.ParseWindow(Tools.GetSetting("window", ""), out saved, out max);
            if (have) fit = Tools.FitWindow(saved, Screen.AllScreens.Select(s => s.WorkingArea).ToArray(), wa, MinimumSize, out wa);
            MinimumSize = new Size(Math.Min(MinimumSize.Width, wa.Width), Math.Min(MinimumSize.Height, wa.Height));
            if (have)
            {
                Bounds = fit;
                if (max) WindowState = FormWindowState.Maximized;
                return;
            }
            Size = new Size(Math.Min(Width, wa.Width), Math.Min(Height, wa.Height));
            Location = new Point(wa.Left + (wa.Width - Width) / 2, wa.Top + (wa.Height - Height) / 2);
        }

        // ------------------------------------------------------------ UI-hjälp
        // Ruta för en fil (1 Referens, 2 Undertext att synka).
        // Den övre delen (rubrik, filnamn, Bläddra och beskedet under) är klickbar överallt och öppnar Välj fil.
        // Det som ligger i extra (listor och länkar) fungerar som vanligt.
        // En fil som släpps någonstans på rutan hamnar i just den rutan, vilken sorts fil det än är.
        TableLayoutPanel MakeCard(string caption, Label name, Button btn, Label info, Control extra, Action browse, Action<string> load)
        {
            var card = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 2,
                BackColor = Card, AllowDrop = true
            };
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            card.RowStyles.Add(new RowStyle(SizeType.AutoSize)); card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            card.DragEnter += OnDragEnter;
            card.DragDrop += (s, e) =>
            {
                var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files == null || files.Length == 0) return;
                if (files.Length > 1 || LooksLikeSeason(files)) { RouteFiles(files, false); return; }   // flera filer, eller en mapp (hel säsong)
                load(files[0]);
            };

            var zone = new TableLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 3, RowCount = 3,
                BackColor = Card, Padding = new Padding(12, 8, 12, 8), Margin = new Padding(0)
            };
            zone.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            zone.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            zone.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            for (int i = 0; i < 3; i++) zone.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var cap = new Label { Text = caption, Anchor = AnchorStyles.Left | AnchorStyles.Right, Font = new Font("Segoe UI Semibold", 10F), Margin = new Padding(0) };   // luften under läggs till i FitLabelHeight: som marginal blev den dubbelt så stor i ruta 1 vid 200 % skalning
            zone.Controls.Add(cap, 0, 0); zone.SetColumnSpan(cap, 3);
            // ett litet pappersark i länkfärgen framför filnamnet
            var icon = new Panel { Size = new Size(16, 20), Margin = new Padding(1, 5, 8, 0) };
            icon.Paint += (s, e) =>
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
                float w = icon.Width - 3, h = icon.Height - 3, f = w * 0.4f, o = 1.5f;
                using (var pen = new Pen(HC ? SystemColors.WindowText : Theme.Link, Math.Max(1.2f, icon.Width / 12f)))
                {
                    g.DrawLines(pen, new[] { new PointF(o, o), new PointF(o + w - f, o), new PointF(o + w, o + f), new PointF(o + w, o + h), new PointF(o, o + h), new PointF(o, o) });
                    g.DrawLines(pen, new[] { new PointF(o + w - f, o), new PointF(o + w - f, o + f), new PointF(o + w, o + f) });
                }
            };
            btn.Margin = new Padding(0);
            zone.Controls.Add(icon, 0, 1); zone.Controls.Add(name, 1, 1); zone.Controls.Add(btn, 2, 1);
            info.Margin = new Padding(0, 6, 0, 0); info.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            zone.Controls.Add(info, 0, 2); zone.SetColumnSpan(info, 3);
            // rubriken och beskedet bryts efter rutans bredd
            FitLabelHeight(cap, 6); FitLabelHeight(info);
            card.Controls.Add(zone, 0, 0);
            if (extra != null) { extra.Dock = DockStyle.Top; extra.Margin = new Padding(12, 0, 12, 10); card.Controls.Add(extra, 0, 1); }

            // klick var som helst i den övre delen väljer fil; den lyser upp när muspekaren är över
            var parts = new Control[] { zone, cap, icon, name, info };
            Action<bool> hot = on => { if (HC) return; foreach (var c in parts) c.BackColor = on ? Theme.HotBg : Card; };
            EventHandler leave = (s, e) => { if (!zone.ClientRectangle.Contains(zone.PointToClient(Cursor.Position))) hot(false); };
            foreach (var c in parts)
            {
                c.Cursor = Theme.Hand;
                // bara vänsterklick (Click kommer för alla musknappar). Markeringen släcks efteråt: pekaren står kvar över rutan när dialogen stängs.
                c.MouseClick += (s, e) => { if (e.Button != MouseButtons.Left || busy) return; browse(); hot(false); };
                c.MouseEnter += (s, e) => hot(!busy);
                c.MouseLeave += leave;
            }
            btn.MouseLeave += leave;
            return card;
        }

        // Filnamnet i en ruta: en rad som kortas med … om den inte får plats
        Label MakeFileLabel()
        {
            return new Label { AutoSize = false, AutoEllipsis = true, UseMnemonic = false, Height = 28, Font = new Font("Segoe UI", 11F), TextAlign = ContentAlignment.MiddleLeft,
                Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(0, 0, 8, 0) };
        }

        // Visar filens namn i rutan. Hela sökvägen står i tipsrutan när muspekaren hålls över namnet.
        void ShowFile(Label name, string path)
        {
            bool has = !string.IsNullOrEmpty(path);
            string file = path;
            try { if (has) file = Path.GetFileName(path); } catch { }
            name.Text = has ? file : "Ingen fil vald";
            name.ForeColor = has ? Theme.Fg : Muted;
            tips.SetToolTip(name, has ? path : null);
            // skärmläsare: båda knapparna heter Bläddra…, så namnet säger vilken ruta det är och vilken fil som är vald
            var btn = name == refName ? refBtn : tgtBtn;
            string what = name == refName ? "Välj referens" : "Välj undertext att synka";
            name.AccessibleName = btn.AccessibleName = what + (has ? ". Vald fil: " + path : ". Ingen fil vald");
        }

        // Rader under den klickbara delen av en ruta: namn till vänster, lista som fyller resten
        static TableLayoutPanel MakeRows()
        {
            var t = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, RowCount = 5 };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 5; i++) t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            return t;
        }

        // En etikett som fyller sin cell på bredden och bryter texten efter den. Höjden räknas ut här.
        // En AutoSize-etikett i en tabell mäts ibland som om den vore några bildpunkter bred: vid 200 % skalning
        // blev ruta 1 och 2 då flera tusen bildpunkter höga och fyllde hela fönstret.
        // below = luft under texten, i bildpunkter vid 100 % skalning
        internal static void FitLabelHeight(Label l, int below = 0)
        {
            l.AutoSize = false;
            EventHandler fit = (s, e) =>
            {
                var flags = TextFormatFlags.WordBreak | (l.UseMnemonic ? TextFormatFlags.Default : TextFormatFlags.NoPrefix);
                int w = Math.Max(20, l.ClientSize.Width - l.Padding.Horizontal);
                int h = TextRenderer.MeasureText(l.Text.Length == 0 ? " " : l.Text, l.Font, new Size(w, 0), flags).Height + l.Padding.Vertical
                    + below * l.Font.Height / 18;   // följer skalningen via typsnittets höjd (cirka 18 bildpunkter vid 100 %)
                if (l.Height != h) { l.Height = h; RelayoutLater(l); }
            };
            l.SizeChanged += fit; l.TextChanged += fit; l.FontChanged += fit;
            fit(l, EventArgs.Empty);
        }

        // När höjden ändras mitt i förälderns egen layout (den har just satt bredden) räknar föräldern inte om sina rader,
        // och raden behåller den gamla höjden. Därför görs layouten om strax efteråt, hela vägen upp till fönstret.
        static void RelayoutLater(Control c)
        {
            if (!c.IsHandleCreated) return;   // före visning: RelayoutAll körs när fönstret visas
            c.BeginInvoke(new Action(() => { for (var p = c.Parent; p != null && !(p is Form); p = p.Parent) p.PerformLayout(); }));
        }

        // Gör om layouten inifrån och ut, så att varje tabell räknar sina rader efter delarnas slutliga höjd
        static void RelayoutAll(Control c)
        {
            foreach (Control ch in c.Controls) RelayoutAll(ch);
            if (c.Controls.Count > 0) c.PerformLayout();
        }

        // En FlowLayoutPanel med AutoSize i en tabell mäts som om varje del stod på en egen rad, och då blir det tomrum under den.
        // Höjden sätts därför här, efter den bredd panelen faktiskt har (flera rader bara när delarna inte får plats på en).
        static void FitFlowHeight(FlowLayoutPanel p)
        {
            p.AutoSize = false;
            EventHandler fit = (s, e) =>
            {
                int h = p.GetPreferredSize(new Size(p.ClientSize.Width, 0)).Height;
                if (p.Height != h) { p.Height = h; RelayoutLater(p); }
            };
            p.Layout += (s, e) => fit(s, e);
            p.SizeChanged += fit;
        }

        // Den öppnade listan blir så bred som sin längsta rad, även när själva rutan är smal
        static void WidenDropDown(object sender, EventArgs e)
        {
            var cb = (ComboBox)sender;
            int w = cb.Width;
            foreach (var it in cb.Items) w = Math.Max(w, TextRenderer.MeasureText(cb.GetItemText(it), cb.Font).Width + SystemInformation.VerticalScrollBarWidth + 8);
            cb.DropDownWidth = w;
        }

        // En siffra i resultatrutan ("51 förslag"). dot = färgen på rutan framför (samma som raderna i listan), pad = plats till vänster om texten.
        Label MakeChip(Func<Color> dot, int pad)
        {
            var l = new Label { AutoSize = true, UseMnemonic = false, Margin = new Padding(0, 0, 22, 2), Padding = new Padding(pad, 0, 0, 0), Visible = false };
            if (dot != null) l.Paint += (s, e) =>
            {
                int d = l.Padding.Left * 9 / 15;
                using (var b = new SolidBrush(dot())) e.Graphics.FillRectangle(b, 0, (l.Height - d) / 2 + 1, d, d);
            };
            return l;
        }

        const string ChipTip = "\nKlicka för att visa bara de raderna. Klicka igen för att visa alla.";

        // Gör en siffra i resultatrutan klickbar: listan visar bara de raderna (samma som valet view i Visa), och ett klick till visar alla igen
        void ChipShows(Label chip, int view)
        {
            chip.Cursor = Theme.Hand;
            chip.AccessibleRole = AccessibleRole.PushButton;
            chip.Click += (s, e) =>
            {
                if (busy || result == null) return;
                viewCombo.SelectedIndex = viewCombo.SelectedIndex == view ? ViewAll : view;   // listan ritas om av viewCombo.SelectedIndexChanged
            };
        }

        // Fäller ut eller ihop Detaljer i resultatrutan
        void SetDetails(bool open)
        {
            detailsOpen = open;
            detailsPanel.Visible = detailsSep.Visible = open;
            detailsBtn.Text = open ? "Dölj &detaljer  ▴" : "&Detaljer  ▾";
            LayoutResult();
        }

        // Meningen efter beskedet flyttas till en egen rad när den inte får plats bredvid. Texterna bryts av FitLabelHeight.
        void LayoutResult()
        {
            if (resBox == null || !resBox.Visible) return;
            int w = Math.Max(300, root.ClientSize.Width - root.Padding.Horizontal - 20);
            int used = verdictLabel.Width + verdictLabel.Margin.Horizontal + summaryLabel.Margin.Horizontal + detailsBtn.Width
                + (weakLinks ? prevWeakLink.Width + prevWeakLink.Margin.Horizontal + nextWeakLink.Width + nextWeakLink.Margin.Horizontal : 0);
            // meningen står bredvid beskedet när den får plats på ungefär en rad där, annars på en egen rad under
            var vrow = (TableLayoutPanel)summaryLabel.Parent;
            bool below = w - used < Math.Min(TextRenderer.MeasureText(summaryLabel.Text, summaryLabel.Font).Width + 8, w * 45 / 100);
            if (below != (vrow.GetRow(summaryLabel) == 1))
            {
                vrow.SuspendLayout();
                vrow.SetColumnSpan(summaryLabel, 1);
                vrow.SetCellPosition(summaryLabel, new TableLayoutPanelCellPosition(below ? 0 : 1, below ? 1 : 0));
                vrow.SetColumnSpan(summaryLabel, below ? 5 : 1);
                summaryLabel.Margin = below ? new Padding(0, 4, 0, 0) : new Padding(0, 4, 14, 0);
                vrow.ResumeLayout();
            }
        }

        internal Button MakeButton(string text, bool primary)
        {
            var b = new Button { Text = text, AutoSize = false, Width = 100, Height = 30, FlatStyle = FlatStyle.Flat, Cursor = Theme.Hand };
            if (HC) { b.FlatStyle = FlatStyle.System; b.UseVisualStyleBackColor = true; return b; }
            b.FlatAppearance.BorderSize = 1;
            b.Tag = primary ? "primary" : "secondary";   // Theme.Apply färgar knappen efter detta
            if (primary)
            {
                b.BackColor = Accent; b.ForeColor = Color.White; b.FlatAppearance.BorderColor = Accent;
                b.Font = new Font("Segoe UI Semibold", 9.5F);
                // inte medan Synka-knappen är Avbryt (då är den grå, se ShowSyncButton)
                b.EnabledChanged += (s, e) => { if (!"primary".Equals(b.Tag)) return; b.BackColor = b.Enabled ? Accent : Theme.BtnDisabled; b.FlatAppearance.BorderColor = b.BackColor; };
            }
            else
            {
                b.BackColor = Theme.BtnBg; b.ForeColor = Theme.Fg; b.FlatAppearance.BorderColor = Theme.BtnBorder;
            }
            return b;
        }

        void OnDragEnter(object sender, DragEventArgs e)
        {
            e.Effect = !busy && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        internal static bool IsMkv(string f) { string x = Path.GetExtension(f).ToLowerInvariant(); return x == ".mkv" || x == ".mks" || x == ".mka"; }
        internal static bool IsSubFile(string f) { return Srt.IsSubFile(f); }   // SRT, ASS, SSA och VTT

        static readonly Dictionary<string, string> Iso3 = new Dictionary<string, string> {
            {"swe","sv"},{"eng","en"},{"nor","no"},{"nob","no"},{"dan","da"},{"fin","fi"},{"ger","de"},{"deu","de"},
            {"fre","fr"},{"fra","fr"},{"spa","es"},{"ita","it"},{"dut","nl"},{"nld","nl"},{"pol","pl"} };
        internal static string Norm(string l)
        {
            if (string.IsNullOrEmpty(l)) return null;
            l = l.ToLowerInvariant(); string two;
            return Iso3.TryGetValue(l, out two) ? two : l;
        }

        // Fördela filer: MKV → referens. Två SRT → den med "rätt" språkkod (t.ex. .sv.srt) synkas,
        // den andra blir referens. Oklart → säg det tydligt.
        // Bestäm vilken fil som blir referens och vilken som synkas. ref/target = null betyder "rör inte".
        public static void PlanRoute(string[] files, string wantLang, out string refFile, out string targetFile, out string note)
        {
            string orig;
            PlanRoute(files, wantLang, out refFile, out targetFile, out orig, out note);
        }

        // Film + två SRT: den med rätt språkkod synkas, den andra blir originaltext (t.ex. engelska) som kontrolleras mot ljudet.
        public static void PlanRoute(string[] files, string wantLang, out string refFile, out string targetFile, out string origFile, out string note)
        {
            refFile = null; targetFile = null; origFile = null; note = null;
            var mkvs = files.Where(f => IsMkv(f) || Audio.IsVideo(f)).ToList();
            var srts = files.Where(IsSubFile).ToList();
            if (mkvs.Count == 0 && srts.Count == 0) { note = "Bara filmer och undertexter (" + Srt.FormatList + ") stöds."; return; }
            string want = Norm(wantLang) ?? "sv";
            if (mkvs.Count > 0) refFile = mkvs[0];
            if (srts.Count >= 2 && mkvs.Count == 0)
            {
                var two = srts.Take(2).ToList();
                int ti = two.FindIndex(f => Norm(GuessLang(f)) == want);
                if (ti < 0)
                {
                    // ingen har rätt språkkod: har en fil en annan känd språkkod blir den referens
                    int other = two.FindIndex(f => GuessLang(f) != null);
                    if (other >= 0) ti = 1 - other;
                    else
                    {
                        ti = 1;
                        note = "Kontrollera rutorna: språket gick inte att se på filnamnen, så \"" + Path.GetFileName(two[0]) + "\" blev referens.";
                    }
                }
                refFile = two[1 - ti];
                targetFile = two[ti];
            }
            else if (srts.Count >= 2)
            {
                var two = srts.Take(2).ToList();
                int ti = two.FindIndex(f => Norm(GuessLang(f)) == want);
                if (ti < 0)
                {
                    int other = two.FindIndex(f => GuessLang(f) != null);
                    if (other >= 0) ti = 1 - other;
                    else
                    {
                        ti = 1;
                        note = "Kontrollera rutorna: språket gick inte att se på filnamnen, så \"" + Path.GetFileName(two[0]) + "\" blev originaltext.";
                    }
                }
                targetFile = two[ti];
                origFile = two[1 - ti];
                if (srts.Count > 2) note = "Bara två undertexter används: \"" + Path.GetFileName(targetFile) + "\" synkas och \"" + Path.GetFileName(origFile) + "\" blir originaltext.";
            }
            else if (srts.Count >= 1)
                targetFile = srts.FirstOrDefault(f => Norm(GuessLang(f)) == want) ?? srts[0];
        }

        // En mapp, eller minst två filmer, är en hel säsong: de hamnar i fönstret Hel säsong i stället för i ruta 1 och 2
        public static bool LooksLikeSeason(string[] files)
        {
            if (files == null) return false;
            int films = 0;
            foreach (var f in files)
            {
                if (string.IsNullOrEmpty(f)) continue;
                try { if (Directory.Exists(f)) return true; } catch { }
                if (IsMkv(f) || Audio.IsVideo(f)) films++;
            }
            return films >= 2;
        }

        // Öppnar fönstret Hel säsong, med paths (mappar eller filer) tillagda i listan. Inställningarna följer huvudfönstret.
        void OpenSeason(string[] paths)
        {
            if (busy) return;
            StopPlay();
            string lang = langBox.Text.Trim().ToLowerInvariant();
            if (!Regex.IsMatch(lang, @"^[a-z]{2,3}(-[a-z0-9]{2,8})*$")) lang = "sv";
            lang = Norm(lang);   // "swe" → "sv", så att filerna heter lika hur koden än står i rutan
            // ett nytt fönster om utseendet har bytts sedan det byggdes (listan töms då, men det som är sparat går fortfarande att återställa)
            if (seasonDlg != null && (seasonDlg.IsDisposed || seasonDlg.BuiltDark != Theme.Dark)) { seasonDlg.Dispose(); seasonDlg = null; }
            if (seasonDlg == null) seasonDlg = new SeasonDialog(this);
            seasonDlg.Prepare(new SeasonOptions { Lang = lang, Mode = (SyncMode)modeCombo.SelectedIndex, DetectFramerate = fpsCheck.Checked, RemoveHi = hiCheck.Checked, StripFormatting = plainCheck.Checked, Meaning = meaningCheck.Checked, AutoAccept = autoAccept }, paths);
            Log.Info("Öppnar Hel säsong" + (paths != null ? ": " + string.Join("; ", paths) : ""));
            var res = seasonDlg.ShowDialog(this);
            // "Öppna i huvudfönstret": läs in avsnittet och synka, så att raderna går att granska
            if (res == DialogResult.OK && seasonDlg.OpenRef != null)
            {
                string rf = seasonDlg.OpenRef, tf = seasonDlg.OpenTarget;
                LoadReference(rf);
                // samma sätt att använda filmens text som i kön, så att granskningen visar samma resultat
                var shown = trackCombo.SelectedItem as MkvTrack;
                if (shown != null)
                    foreach (object o in trackCombo.Items)
                    {
                        var tc = o as TextCheckOption; var po = o as PgsOption;
                        if ((seasonDlg.UsedRef == SeasonRefMode.AutoCheck && tc != null && tc.Track == shown) || (seasonDlg.UsedRef == SeasonRefMode.AutoTimes && po != null && po.TimesOnly && po.Track == shown)) { trackCombo.SelectedItem = o; break; }
                    }
                LoadTarget(tf);
                if (seasonDlg.OpenOrig != null) AddOrig(seasonDlg.OpenOrig);
                langBox.Text = lang;   // LoadTarget gissar koden ur filnamnet ("swe"): Spara SRT… ska föreslå samma fil som säsongssynken sparade
                if (syncBtn.Enabled) BeginInvoke(new Action(async () => await DoSync()));
            }
        }

        public async void RouteFiles(string[] files, bool autoSync)
        {
            if (busy || files == null || files.Length == 0) return;
            // startas efter att dra-och-släpp är klart, så att Utforskaren inte står låst medan fönstret är öppet
            if (LooksLikeSeason(files)) { BeginInvoke(new Action(() => OpenSeason(files))); return; }
            // en .sup- eller .idx-fil (bildtext) och en undertext: bildtexten är alltid referensen
            var sup = files.Where(f => !Directory.Exists(f) && (Path.GetExtension(f).ToLowerInvariant() == ".sup" || VobSub.IsIdx(f) || VobSub.IsSub(f))).ToList();
            // .idx och .sub är ett par och räknas som en fil
            files = files.Where(f => !(sup.Contains(f) && VobSub.IsSub(f) && sup.Any(o => SamePath(o, VobSub.Partner(f))))).ToArray();
            sup = sup.Where(f => files.Contains(f)).ToList();
            if (sup.Count > 0 && !files.Any(f => IsMkv(f) || Audio.IsVideo(f)))
            {
                LoadReference(sup[0]);
                var other = files.FirstOrDefault(IsSubFile);
                if (other != null) LoadTarget(other);
                if (files.Length > (other != null ? 2 : 1)) { statusLabel.Text = "Bara två filer används: " + Path.GetFileName(sup[0]) + (other != null ? " och " + Path.GetFileName(other) : "") + "."; statusLabel.ForeColor = ErrColor; }
                if (autoSync && syncBtn.Enabled && other != null) BeginInvoke(new Action(async () => await DoSync()));
                return;
            }
            string rf, tf, of, note;
            // filmen ligger redan i ruta 1 och bara SRT-filer dras in: behåll filmen, den andra SRT:n blir originaltext
            bool keepFilm = mkvPath != null && !files.Any(f => IsMkv(f) || Audio.IsVideo(f)) && files.Count(IsSubFile) >= 2;
            PlanRoute(keepFilm ? new[] { mkvPath }.Concat(files).ToArray() : files, langBox.Text.Trim(), out rf, out tf, out of, out note);
            if (rf != null && !keepFilm) LoadReference(rf);
            if (tf != null) LoadTarget(tf);
            if (of != null)
            {
                if (mkvPath != null) AddOrig(of);
                else if (note == null) note = "\"" + Path.GetFileName(of) + "\" användes inte – filmen kunde inte läsas.";
            }
            if (sup.Count > 0 && note == null) note = "\"" + Path.GetFileName(sup[0]) + "\" användes inte, eftersom filmen är referens. Dra in den utan filmen om bildtexten ska vara referens.";
            if (note != null) { statusLabel.Text = note; statusLabel.ForeColor = ErrColor; }
            // startas efter att dra-och-släpp är klart, så att Utforskaren inte står låst om en varningsruta visas
            if (autoSync && syncBtn.Enabled && files.Length >= 2) BeginInvoke(new Action(async () => await DoSync()));
        }

        internal static string Fmt(double v, string f) { return v.ToString(f, CultureInfo.GetCultureInfo("sv-SE")); }

        internal static string FmtOffset(double ms)
        {
            string sign = ms >= 0 ? "+" : "−";
            return sign + Fmt(Math.Abs(ms) / 1000.0, "0.000") + " s";
        }

        internal static string Friendly(Exception ex)
        {
            if (ex is UserMessageException) return ex.Message;
            if (ex is AggregateException && ex.InnerException != null) return Friendly(ex.InnerException);
            if (ex is FileNotFoundException) return "Filen hittades inte.";
            if (ex is UnauthorizedAccessException) return "Text Sync har inte behörighet till filen eller mappen.";
            if (ex is IOException) return "Filen kunde inte läsas eller skrivas. Den kan vara öppen i ett annat program, eller så är disken full.";
            if (ex is InvalidDataException) return ex.Message;
            if (ex is OutOfMemoryException) return "Filen är för stor eller trasig.";
            return ex.Message;
        }

        internal static bool SamePath(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            try { return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase); }
            catch { return false; }
        }

        internal static void ShowInFolder(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try { Process.Start("explorer.exe", "/select,\"" + path + "\""); } catch { }
        }

        void SetStatus(string text, bool ok)
        {
            statusLabel.Text = text;
            statusLabel.ForeColor = ok ? OkColor : Muted;
        }


        void UpdateButtons()
        {
            if (syncBtn == null) return;
            bool haveRef = refSrtCues != null || refSup != null || (mkvPath != null && trackCombo.SelectedItem != null);
            // medan programmet arbetar är knappen som startade arbetet Avbryt (Synka om inget annat är sagt)
            var owner = busyBtn ?? syncBtn;
            // texten ur ljudet är redan i takt med filmen: en synk av den skulle bara kasta rättningarna i listan
            syncBtn.Enabled = busy ? owner == syncBtn && !cancelling : haveRef && tgtCues != null && !TargetFromAudio;
            saveBtn.Enabled = !busy && synced != null;
            muxBtn.Enabled = busy ? owner == muxBtn && !cancelling : synced != null;
            foreach (Control c in new Control[] { refBtn, tgtBtn, trackCombo, modeCombo, settingsBtn, seasonBtn, extraNum, langBox, encCombo, gpuCombo, audioCombo, origLink, createLink, capsLink, styleLink })
                if (c != null) c.Enabled = !busy;
            gpuCombo.Enabled = !busy && !gpuPending;
            UpdateCapsLink();
        }

        void SetBusy(bool b, string status)
        {
            if (b && !busy) busySince = Environment.TickCount;
            busy = b; cancelling = false;
            if (!b) busyBtn = null;
            progress.Visible = b; progress.Value = 0;
            ShowSyncButton();
            if (b) { openLink.Visible = false; undoLink.Visible = false; }
            statusLabel.ForeColor = Muted;
            statusLabel.Text = status ?? "";
            UseWaitCursor = b;
            UpdateButtons();
        }

        // Synka-knappen är Avbryt så länge programmet arbetar (synk, nedladdning, lägga in i MKV): samma knapp på samma plats,
        // grå i stället för blå. Efter ett klick står det Avbryter… och knappen går inte att klicka förrän arbetet har stannat.
        // Startades arbetet med Lägg in i MKV… är det den knappen som blir Avbryt (busyBtn), så att Avbryt finns där man just klickade.
        void ShowSyncButton()
        {
            var owner = busy ? (busyBtn ?? syncBtn) : null;
            string cancelText = cancelling ? "Avbryter…" : "■  &Avbryt";
            syncBtn.Text = owner == syncBtn ? cancelText : "&Synka";
            if (muxBtn != null) muxBtn.Text = owner == muxBtn ? cancelText : "Lägg in i &MKV…";
            if (HC) return;
            syncBtn.Tag = owner == syncBtn ? "secondary" : "primary";
            Theme.Apply(syncBtn, null);   // färgerna följer Tag
            syncBtn.ForeColor = owner == syncBtn ? Theme.Fg : Color.White;
        }

        void Progress(int p, string s)
        {
            if (IsDisposed) return;
            if (InvokeRequired) { BeginInvoke(new Action<int, string>(Progress), p, s); return; }
            progress.Value = Math.Max(0, Math.Min(100, p));
            if (s != null) statusLabel.Text = s;
        }

        void CancelWork()
        {
            if (cts != null) cts.Cancel();
            cancelling = true;
            ShowSyncButton(); (busyBtn ?? syncBtn).Enabled = false;
            statusLabel.Text = "Avbryter…";
            var p = muxProc;
            if (p != null) { try { if (!p.HasExited) p.Kill(); } catch { } }
        }

        // ------------------------------------------------------------ nyheter och ny version
        List<UpdateCheck.Release> releases;   // releaserna på GitHub, den nyaste först. null tills de har hämtats (vid start, eller när Nyheter öppnas)
        bool newsBusy;

        // Ett installerat program hämtar den nya versionen, byter ut sin fil och startar om. Annars öppnas den nya filen i webbläsaren.
        async void DownloadUpdate()
        {
            if (Installer.RunningInstalled && releases != null && releases.Count > 0 && releases[0].HasExe) { await UpdateSelf(releases[0]); return; }
            string url = releases != null && releases.Count > 0 ? releases[0].Url : UpdateCheck.ReleasesUrl;
            try { Process.Start(url); }
            catch (Exception ex)
            {
                Log.Error("Kunde inte öppna " + url, ex);
                MessageBox.Show(this, "Webbläsaren gick inte att öppna. Den nya versionen finns på:\n" + UpdateCheck.ReleasesUrl, Caption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        // Frågar om osparad text innan programmet startas om. true = fortsätt.
        bool ConfirmRestart(string okText)
        {
            return !unsaved || synced == null || ConfirmDialog.Ask(this, Caption,
                "Den synkade undertexten är inte sparad. Programmet startas om, och då försvinner den.\n\nKlicka Avbryt och sedan " + SaveName + " om du vill behålla den.", okText, "Avbryt");
        }

        async System.Threading.Tasks.Task UpdateSelf(UpdateCheck.Release r)
        {
            if (busy) { MessageBox.Show(this, "Vänta tills Text Sync är klart med det som pågår, och klicka sedan Uppdatera nu igen.", Caption, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            if (!ConfirmRestart("Uppdatera utan att spara")) return;
            string dir = Installer.InstalledDir, from = Installer.DownloadDir(dir), final = "";
            cts = new CancellationTokenSource(); var token = cts.Token;
            SetBusy(true, "Hämtar version " + r.Version + "…");
            bool done = false;
            try
            {
                await System.Threading.Tasks.Task.Run(() =>
                {
                    r = Installer.WithChecksum(r);
                    Installer.DownloadUpdate(r, from, (d, t) => Progress((int)(100 * d / Math.Max(1, t)), null), token);
                });
                token.ThrowIfCancellationRequested();
                statusLabel.Text = from == dir ? "Installerar och startar om…" : "Svara Ja när Windows frågar. Sedan startar Text Sync om…"; syncBtn.Enabled = false;   // nu går det inte att avbryta
                SaveWindowPlace();   // den nya versionen läser platsen innan den här har stängts
                await System.Threading.Tasks.Task.Run(() => Installer.SwapAndStart(dir, from, r.Sha256));
                Log.Info("Uppdaterade till " + r.Version);
                done = true;
            }
            catch (OperationCanceledException) { final = "Uppdateringen avbröts."; }
            catch (System.ComponentModel.Win32Exception ex)
            {
                MessageBox.Show(this, "Windows lät inte den nya versionen starta (" + ex.Message.TrimEnd('.') + "). Det beror oftast på Smart App Control, och kan gå över efter en stund.\n\n" +
                    "Du har kvar version " + Program.Version + ", och ingenting är ändrat.", Caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Installer.RollbackException ex)
            {
                Log.Error("Den gamla versionen kunde inte läggas tillbaka", ex);
                MessageBox.Show(this, ex.Message, Caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                Log.Error("Uppdateringen misslyckades", ex);
                MessageBox.Show(this, "Uppdateringen gick inte att göra. " + Friendly(ex) + "\n\nDu har kvar version " + Program.Version + ".", Caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally { cts = null; SetBusy(false, final); }
            if (done) { unsaved = false; Close(); }
        }

        internal void ShowUpdated() { SetStatus("✔ Text Sync är uppdaterat till version " + Program.Version + ". Klicka Nyheter för att se vad som är nytt.", true); }

        // Det nyss installerade programmet gick inte att starta
        internal static string StartFailed(Installer.Setup s, Exception ex)
        {
            if (ex is Installer.RollbackException) return ex.Message;
            string why = ex is System.ComponentModel.Win32Exception ? "Windows lät inte programmet starta (" + ex.Message.TrimEnd('.') + "). Det beror oftast på Smart App Control, och kan gå över efter en stund." : Friendly(ex);
            return s.Restored ? "Installationen gick inte att göra. " + why + "\n\nVersion " + s.BeforeVersion + " är kvar som den var."
                              : "Text Sync är installerat, men startade inte. " + why + "\n\nFörsök från Startmenyn om en stund.";
        }

        // Länken Installera… (finns bara när programmet körs utan att vara installerat)
        async void InstallNow()
        {
            if (busy) return;
            string have = Installer.InstalledDir, ver = Installer.InstalledVersion;
            if (have != null && UpdateCheck.IsNewer(ver, Program.Version))
            {
                // en gammal fil, t.ex. från ett USB-minne: byt inte ut den nyare installationen mot den
                if (!ConfirmDialog.Ask(this, Caption, "En nyare version, " + ver + ", är redan installerad. Det här är version " + Program.Version + ".\n\nVill du öppna den installerade i stället?", "Öppna " + ver, "Avbryt")
                    || !ConfirmRestart("Fortsätt utan att spara")) return;
                try { Installer.Start(have); }
                catch (Exception ex) { Log.Error("Det installerade programmet kunde inte startas", ex); MessageBox.Show(this, "Den installerade versionen gick inte att starta: " + Friendly(ex), Caption, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                unsaved = false; Close(); return;
            }
            if (!ConfirmRestart("Fortsätt utan att spara")) return;
            using (var d = new InstallDialog(false))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                SaveWindowPlace();
                Enabled = false; Exception fel = null;
                try { await System.Threading.Tasks.Task.Run(() => Installer.StartInstalled(d.Done)); } catch (Exception ex) { fel = ex; }
                Enabled = true;
                if (fel != null)
                {
                    MessageBox.Show(this, StartFailed(d.Done, fel), Caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            unsaved = false; Close();
        }

        // Fönstret Nyheter: vad som är ändrat i varje version. Listan hämtades vid start. Gick det inte då (inget nät) görs ett nytt försök här.
        void ShowNews()
        {
            if (newsBusy) return;
            if (releases != null) { OpenNews(); return; }
            newsBusy = true;
            string before = statusLabel.Text; Color beforeColor = statusLabel.ForeColor;
            if (!busy) SetStatus("Hämtar nyheterna från GitHub…", false);
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                var all = UpdateCheck.Fetch();
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        newsBusy = false;
                        if (!busy && statusLabel.Text == "Hämtar nyheterna från GitHub…") { statusLabel.Text = before; statusLabel.ForeColor = beforeColor; }
                        if (all == null)
                        {
                            MessageBox.Show(this, "Nyheterna gick inte att hämta just nu. Kontrollera att datorn har internet, eller försök igen om en stund.\n\nDe finns också på:\n" + UpdateCheck.ReleasesUrl,
                                Caption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }
                        releases = all;
                        OpenNews();
                    }));
                }
                catch { }   // fönstret hann stängas
            });
        }

        void OpenNews()
        {
            using (var d = new NewsDialog(releases, Program.Version, Installer.RunningInstalled))
                if (d.ShowDialog(this) == DialogResult.Yes) DownloadUpdate();
        }

        void ShowHelp()
        {
            var a = MessageBox.Show(this,
                "Så här gör du:\n" +
                "1. Referens: välj filmen (MKV) – eller en undertext som redan går i takt. Klicka i rutan eller dra in filen.\n" +
                "2. Välj undertexten som inte går i takt (" + Srt.FormatList + "). Den sparas som SRT, eller som ASS om du väljer ett eget utseende.\n" +
                "3. Klicka Synka. Medan programmet arbetar är samma knapp Avbryt. Beskedet ovanför listan säger om synken blev bra, och Detaljer bredvid visar förskjutningen, vad färgerna i listan betyder och hur du ändrar rader. Står det \"Kontrollera\" hoppar du mellan ställena med länkarna bredvid (märkta ⚠ i listan).\n" +
                "4. Spara SRT: sparas som Filmnamn.sv.srt bredvid filmen, så hittar spelaren den. Text Sync skriver aldrig över en fil: finns den redan föreslås Filmnamn.synkad.sv.srt.\n\n" +
                "Textens utseende (länken i ruta 2) visar vilket utseende texten i filen har. Där väljer du också eget typsnitt, storlek, färg och plats. Då sparas texten som ASS, som många TV-apparater inte visar. SRT rekommenderas därför.\n\n" +
                "Klicka på ▶ på en rad (eller tryck P) för att spela stället i filmen med texten ovanpå. Under bilden hoppar du bakåt och framåt, byter mellan din text och originaltexten (tangenten T), väljer hur långt klippet är och ställer in ljudet. Längden och ljudet sparas till nästa gång. Esc stänger filmfönstret.\n\n" +
                "Har filmen ingen engelsk text men du har en engelsk SRT som inte går i takt: klicka \"Lägg till undertext på filmens originalspråk\" " +
                "(eller dra in filmen och båda SRT-filerna). Den engelska synkas då mot filmens ljud och kontrolleras med Whisper, och sedan synkas den svenska mot den. Det är oftast säkrare än att synka mot bara ljudet.\n\n" +
                "Inställningar (knappen längst upp till höger): \"Ta bort text för hörselskadade\" tar bort [MUSIK], (skrattar) och talarnamn som JOHN: ur texten. Resultatet säger hur många rader som togs bort. " +
                "Där väljer du också ljust eller mörkt utseende. \"Jämför också vad raderna betyder\" parar ihop raderna med referenstexten efter betydelse och flyttar rader som ligger fel. Det är nytt, så kontrollera resultatet: flyttade rader är märkta ⇄, rutan Betydelse i resultatet säger om det blev bättre, och länken ovanför listan växlar mellan den vanliga synken och synken med jämförelsen. Det du ser är det som sparas. Har referensen delat replikerna på raderna på ett annat sätt föreslår programmet samma indelning (blå rader märkta \"Flytta?\").\n\n" +
                "Kodade tecken som &amp; i texten görs alltid om till riktiga tecken (&), och trasig formatering som <i> utan avslut lagas. Sådana rader är märkta ✎ i listan: håll muspekaren över raden för att se vad som stod i filen. " +
                "Visar din TV <i> som text? Kryssa i \"Ta bort kursiv och annan formatering\" i Inställningar. Kryssar du ur rutan kommer formateringen tillbaka.\n\n" +
                "Har filmen bara bildbaserad text (från Blu-ray eller dvd) läser programmet texten ur bilderna med Windows egen textigenkänning. Går det inte används bara tiderna, och synken fungerar ändå.\n\n" +
                "Är texten skriven med bara STORA BOKSTÄVER: klicka \"Rätta stora bokstäver…\" i ruta 2, helst efter synken, så hämtas namnen ur referensen. " +
                "I Inställningar kan du låta Claude göra det noggrannare med din egen prenumeration. Det är frivilligt.\n\n" +
                "Hel säsong (knappen Hel säsong… uppe till höger, eller dra in en mapp): alla avsnitt synkas i kö och varje undertext sparas bredvid sitt avsnitt. " +
                "Lägg in i MKV… i det fönstret lägger in de sparade undertexterna i en kopia av varje film. Där väljer du också om osäkra avsnitt ska sparas. Återställ… i det fönstret tar bort undertexterna som säsongssynken sparade. Filer som fanns före skrivs aldrig över. Det går även efter att programmet har stängts.\n\n" +
                "Har du ingen undertext alls: dra in filmen och klicka \"Skapa text ur ljudet (film utan text)…\". Programmet skriver ner vad som sägs på filmens språk. Läs igenom texten, rätta med dubbelklick och spara med Spara SRT…. Programmet översätter inte. " +
                "I Inställningar väljer du om texten skrivs med Whisper (snabb med NVIDIA-grafikkort) eller Parakeet (snabb utan grafikkort).\n\n" +
                "Tips: dra in båda filerna samtidigt. Rödmarkerade rader saknar engelsk text samtidigt – ofta helt i sin ordning (t.ex. utrop).\n" +
                "Kryssa i \"Föreslå radindelning som referensen\" så föreslår programmet att dela eller slå ihop rader som de engelska (blå, \"Dela?\"/\"Ihop?\") – högerklicka för att godkänna. " +
                "Under varje förslag står hur raden blir om du godkänner det (→ blir). " +
                "Med \"Godkänn förslag om radindelning automatiskt\" i Inställningar görs ändringarna direkt efter synken, också i Hel säsong (Ctrl+Z ångrar). " +
                "Vill du dela en rad själv: högerklicka på den och välj Dela rad… (Ctrl+D), och klicka i texten där den ska delas. " +
                "Ligger några rader fel: markera dem, högerklicka och välj Synka om markerade rader (Ctrl+R). De flyttas så att de passar referensen och delas som den. " +
                "Syns två rader samtidigt på något ställe varnar programmet, och raderna är märkta ≡. Håll muspekaren över raden för att se förslaget, och klicka Rätta överlappningar ovanför listan för att rätta alla (Ctrl+Z ångrar). I Hel säsong rättas de automatiskt. " +
                "Visa ovanför listan döljer grå rader eller visar bara röda eller blå. Ett klick på en färgad ruta i resultatet (t.ex. \"2 röda rader\" eller \"⚠ 14 rader att kontrollera\") gör samma sak. Knappen Visa alla rader visar hela listan igen. Sök (Ctrl+F) letar i texten, Enter hoppar till nästa träff.\n\n" +
                "Verktygen för synk mot ljudet (0,6–1,4 GB) och för betydelsejämförelsen (0,5 GB) ligger i mappen tools i " + Log.Dir + ". Mappen kan tas bort när Text Sync är stängt, och verktygen hämtas igen vid behov.\n\n" +
                "Nyheter (bredvid Hjälp) visar vad som är nytt i varje version. Är programmet installerat (länken Installera…) räcker det att klicka Uppdatera nu när det finns en ny version, och svara Ja om Windows frågar. Ta bort programmet i Windows Inställningar → Appar.\n\n" +
                "Text Sync " + Program.Version + " · MIT-licens\n" +
                "Loggfil (för felsökning): " + Log.FilePath + "\n\n" +
                "Vill du öppna mappen med loggfilen?",
                "Hjälp – " + Caption, MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (a == DialogResult.Yes)
            {
                try { Directory.CreateDirectory(Log.Dir); Process.Start("explorer.exe", "\"" + Log.Dir + "\""); } catch { }
            }
        }

        void SaveWindowPlace()
        {
            if (WindowState != FormWindowState.Minimized || !RestoreBounds.IsEmpty)
                Tools.SetSetting("window", Tools.FormatWindow(WindowState == FormWindowState.Normal ? Bounds : RestoreBounds, WindowState == FormWindowState.Maximized));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (busy)
            {
                var a = MessageBox.Show(this, "Text Sync arbetar fortfarande. Vill du avbryta och stänga?", Caption, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (a != DialogResult.Yes) { e.Cancel = true; return; }
                CancelWork();
                StopPlay();
                var p = muxProc;
                if (p != null) { try { p.WaitForExit(5000); } catch { } }
                CleanupMux(true);
            }
            else if (unsaved && synced != null)
            {
                var a = MessageBox.Show(this, "Den synkade undertexten är inte sparad. Vill du stänga ändå?", Caption, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (a != DialogResult.Yes) { e.Cancel = true; return; }
            }
            StopPlay();
            // kom ihåg storlek och plats till nästa gång. Är fönstret maximerat sparas storleken det hade före.
            SaveWindowPlace();
            base.OnFormClosing(e);
        }
    }
}

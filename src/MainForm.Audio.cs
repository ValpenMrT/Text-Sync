// Text Sync - användargränssnitt: ljudspår, grafikkort, verktyg för ljudsynk, spara igenkänd text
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
    public partial class MainForm
    {
        // ------------------------------------------------------------ ljudspår
        // Fyller listan Ljudspår. Den visas bara när filmen har mer än ett ljudspår och referensen använder ljudet.
        void FillAudio(List<Audio.AudioStream> audio)
        {
            audioFilling = true;
            audioCombo.Items.Clear();
            for (int i = 0; i < audio.Count; i++)
            {
                var s = audio[i];
                audioCombo.Items.Add("Ljudspår " + (i + 1) + ": " + MkvTrack.LanguageName(s.Language.Length > 0 ? s.Language : "und") +
                    (s.Name.Length > 0 ? " – " + s.Name : "") + (s.Default ? " (standard)" : ""));
            }
            int pick = audio.Count > 0 ? Audio.PickAudio(audio) : 0;
            if (audio.Count > 0) audioCombo.SelectedIndex = pick;
            audioFilling = false;
            SetAudioIndex(pick);
            if (audio.Count > 1) Log.Info("Ljudspår: " + audio.Count + " st, förvalt " + audioCombo.SelectedItem);
        }

        // Valt ljudspår gäller alla val i referenslistan som använder ljudet
        void SetAudioIndex(int idx)
        {
            bool changed = idx != refAudioIndex;
            refAudioIndex = idx;
            foreach (var it in trackCombo.Items)
            {
                if (it is AudioRefOption) ((AudioRefOption)it).AudioIndex = idx;
                else if (it is TextCheckOption) ((TextCheckOption)it).AudioIndex = idx;
                else if (it is OrigSrtOption) ((OrigSrtOption)it).AudioIndex = idx;
                else if (it is SpeechTextOption) ((SpeechTextOption)it).AudioIndex = idx;
            }
            if (changed && !busy) { ClearResult(); Log.Info("Ljudspår valt: " + audioCombo.SelectedItem); }
            UpdateGpuVisibility();
        }

        // ------------------------------------------------------------ grafikkort
        void UpdateGpuVisibility()
        {
            var a = trackCombo.SelectedItem as AudioRefOption;
            bool whisper = (a != null && a.Mode != AudioMode.Speech) || trackCombo.SelectedItem is TextCheckOption || trackCombo.SelectedItem is OrigSrtOption || trackCombo.SelectedItem is SpeechTextOption;
            if (whisper && gpuDevices == null) FillGpus();
            gpuLabel.Visible = gpuCombo.Visible = whisper;
            audioLabel.Visible = audioCombo.Visible = audioCombo.Items.Count > 1 && (a != null || whisper);
        }

        // NVIDIA-kort (CUDA) + processorn. Intel/AMD-grafik kan inte användas av Whisper-versionen och visas inte.
        // Sökningen görs i bakgrunden (Tools.GpuScan). Är den inte klar visas "letar…" och listan fylls när den är klar.
        void FillGpus()
        {
            var scan = Tools.GpuScan();
            if (!scan.IsCompleted)
            {
                if (gpuPending) return;
                gpuPending = true;
                gpuFilling = true;
                gpuCombo.Items.Clear(); gpuCombo.Items.Add("Grafikkort: letar…"); gpuCombo.SelectedIndex = 0; gpuCombo.Enabled = false;
                gpuFilling = false;
                scan.ContinueWith(t => { gpuPending = false; if (IsDisposed) return; gpuCombo.Enabled = !busy; FillGpus(); }, TaskScheduler.FromCurrentSynchronizationContext());
                return;
            }
            gpuFilling = true;
            gpuDevices = new List<int>();
            gpuCombo.Items.Clear();
            foreach (var g in scan.Result) { gpuDevices.Add(g.Key); gpuCombo.Items.Add("Grafikkort: " + g.Value); }
            gpuDevices.Add(-1); gpuCombo.Items.Add("Grafikkort: inget – processorn (långsamt)");
            string saved = Tools.GetSetting("gpu", "");
            int parsed; int want = saved == "cpu" ? -1 : (int.TryParse(saved, out parsed) ? parsed : gpuDevices[0]);
            int idx = gpuDevices.IndexOf(want); if (idx < 0) idx = 0;
            gpuCombo.SelectedIndex = idx;
            Audio.WhisperDevice = gpuDevices[idx];
            gpuFilling = false;
        }

        // Whisper på processorn tar lång tid: fråga först (inte om resultatet redan finns i cachen)
        bool ConfirmSlowCpu(int audioIndex, bool words) { return ConfirmSlowCpu(audioIndex, words, false); }

        // textMode = text ur ljudet (Audio.GetTextWords), som har en egen cache
        bool ConfirmSlowCpu(int audioIndex, bool words, bool textMode)
        {
            if (Audio.WhisperDevice >= 0 || mkvPath == null || (textMode ? Audio.HasTextCache(mkvPath, audioIndex) : Audio.HasWhisperCache(mkvPath, audioIndex, words))) return true;
            var a = MessageBox.Show(this,
                "Taligenkänningen (Whisper) körs på processorn, eftersom inget NVIDIA-grafikkort är valt.\n\n" +
                "Det kan ta upp till lika lång tid som filmen, men går mycket fortare på en snabb dator. Du kan avbryta när som helst, och nästa gång går det snabbt.\n\n" +
                "Vill du fortsätta?",
                Caption, MessageBoxButtons.YesNo, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1);
            Log.Info("Varning för Whisper på processorn: " + (a == DialogResult.Yes ? "fortsatte" : "avbröt"));
            return a == DialogResult.Yes;
        }

        // Väntar på sökningen efter grafikkort och ställer in det sparade valet (Audio.WhisperDevice), även när listan Grafikkort inte visas
        internal async Task PrepareGpu()
        {
            await Tools.GpuScan();
            if (gpuDevices == null) FillGpus();
        }

        // ------------------------------------------------------------ verktyg för ljudsynk
        // Frågar en gång och laddar ner det som saknas (kontrolleras mot fasta kontrollsummor).
        // owner och prog: fönstret som frågar och visar förloppet (säsongsfönstret när en hel säsong synkas), annars huvudfönstret
        internal async Task<bool> EnsureTools(bool whisper, CancellationToken token, IWin32Window owner = null, Action<int, string> prog = null, bool parakeet = false)
        {
            if (owner == null) owner = this;
            if (prog == null) prog = Progress;
            var need = new List<ToolPackage>();
            if (!Tools.IsInstalled(Tools.Ffmpeg)) need.Add(Tools.Ffmpeg);
            // bara det som behövs för valt grafikkort (eller processorn), inte allt som skulle kunna användas
            if (whisper) need.AddRange(Tools.WhisperNeeds(Audio.WhisperDevice >= 0));
            if (parakeet) need.AddRange(Tools.ParakeetNeeds());
            if (need.Count == 0) return true;
            long total = need.Sum(p => p.Size);
            long free = Tools.FreeBytes(), want = Tools.SpaceNeeded(need);
            if (free >= 0 && free < want)
            {
                Log.Info("För lite diskutrymme för verktygen: " + free / 1048576 + " MB ledigt, behöver " + want / 1048576 + " MB");
                MessageBox.Show(owner,
                    "Det finns för lite ledigt utrymme på disken " + Path.GetPathRoot(Path.GetFullPath(Tools.Root)).TrimEnd('\\') + " för verktygen som synk mot ljudet behöver.\n\n" +
                    "De behöver cirka " + Fmt(want / 1073741824.0, "0.0") + " GB under nedladdningen, men bara " + Fmt(free / 1073741824.0, "0.0") + " GB är ledigt.\n\n" +
                    "Frigör utrymme, till exempel genom att tömma Papperskorgen, och försök igen. Du kan också synka mot en undertext (textspår eller SRT) i stället" +
                    (whisper ? ", eller välja \"Ljud A – taldetektering\", som behöver mycket mindre." : "."),
                    Caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            var a = MessageBox.Show(owner,
                "Synk mot ljudet behöver några gratisverktyg som inte finns på datorn ännu:\n\n" +
                string.Join("\n", need.Select(p => "•  " + p.Name + "  (" + Fmt(p.Size / 1048576.0, "0") + " MB)")) +
                "\n\nTotalt cirka " + Fmt(total / 1048576.0, "0") + " MB. De laddas ner en gång till\n" + Tools.Root +
                "\noch kontrolleras så att de inte har ändrats.\n\nVill du ladda ner dem nu?",
                Caption, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (a != DialogResult.Yes) return false;
            long doneBefore = 0;
            foreach (var p in need)
            {
                var pkg = p; long before = doneBefore;
                await Task.Run(() => Tools.Download(pkg, (d, t) => prog((int)(100 * (before + d) / Math.Max(1, total)),
                    "Laddar ner " + pkg.Name + "… " + Fmt((before + d) / 1048576.0, "0") + " av " + Fmt(total / 1048576.0, "0") + " MB"), token,
                    pct => prog((int)(100 * (before + pkg.Size) / Math.Max(1, total)), "Packar upp " + pkg.Name + "… " + pct + " %")));
                doneBefore += p.Size;
            }
            // ffprobe finns först nu: läs ljudspåren i en film som inte är MKV, så att rätt spår väljs redan första gången
            if (need.Contains(Tools.Ffmpeg) && mkvPath != null && !IsMkv(mkvPath) && audioCombo.Items.Count == 0)
            {
                string p0 = mkvPath;
                var streams = await Task.Run(() => Audio.ListAudioStreams(p0));
                if (streams.Count > 1 && mkvPath == p0) FillAudio(streams);
            }
            return true;
        }

        // ------------------------------------------------------------ verktyg för betydelsejämförelsen
        // Frågar och laddar ner llama.cpp och språkmodellen om de saknas. Returnerar false om jämförelsen ska hoppas över
        // (synken görs då som vanligt). Svarar man nej kryssas rutan i Inställningar ur, så att frågan inte kommer vid varje synk.
        internal async Task<bool> EnsureMeaningTools(CancellationToken token, IWin32Window owner = null, Action<int, string> prog = null)
        {
            if (owner == null) owner = this;
            if (prog == null) prog = Progress;
            var need = Tools.MeaningNeeds();
            if (need.Count == 0) return true;
            long total = need.Sum(p => p.Size);
            long free = Tools.FreeBytes(), want = Tools.SpaceNeeded(need);
            if (free >= 0 && free < want)
            {
                Log.Info("För lite diskutrymme för betydelsejämförelsen: " + free / 1048576 + " MB ledigt, behöver " + want / 1048576 + " MB");
                MessageBox.Show(owner,
                    "Det finns för lite ledigt utrymme på disken " + Path.GetPathRoot(Path.GetFullPath(Tools.Root)).TrimEnd('\\') + " för verktygen som jämför vad raderna betyder.\n\n" +
                    "De behöver cirka " + Fmt(want / 1073741824.0, "0.0") + " GB under nedladdningen, men bara " + Fmt(free / 1073741824.0, "0.0") + " GB är ledigt.\n\n" +
                    "Texten synkas nu som vanligt, utan jämförelsen. Frigör utrymme och synka igen om du vill ha den.",
                    Caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            var a = MessageBox.Show(owner,
                "Du har valt \"Jämför också vad raderna betyder\" i Inställningar. Det behöver några gratisverktyg som inte finns på datorn ännu:\n\n" +
                string.Join("\n", need.Select(p => "•  " + p.Name + "  (" + Fmt(p.Size / 1048576.0, "0") + " MB)")) +
                "\n\nTotalt cirka " + Fmt(total / 1048576.0, "0") + " MB. De laddas ner en gång till\n" + Tools.Root +
                "\noch kontrolleras så att de inte har ändrats. Allt körs sedan på din egen dator.\n\n" +
                "Vill du ladda ner dem nu?\n\nSvarar du Nej synkas texten som vanligt, och rutan i Inställningar kryssas ur.",
                Caption, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (a != DialogResult.Yes)
            {
                Log.Info("Betydelsejämförelsen: nedladdningen avböjdes, rutan kryssas ur");
                meaningQuiet = true; meaningCheck.Checked = false; meaningQuiet = false;
                return false;
            }
            long doneBefore = 0;
            try
            {
                foreach (var p in need)
                {
                    var pkg = p; long before = doneBefore;
                    await Task.Run(() => Tools.Download(pkg, (d, t) => prog((int)(100 * (before + d) / Math.Max(1, total)),
                        "Laddar ner " + pkg.Name + "… " + Fmt((before + d) / 1048576.0, "0") + " av " + Fmt(total / 1048576.0, "0") + " MB"), token));
                    doneBefore += p.Size;
                }
            }
            catch (Exception ex)
            {
                if (ex is OperationCanceledException || token.IsCancellationRequested) throw new OperationCanceledException();
                // synken är redan gjord: en misslyckad nedladdning ska inte kasta bort den
                Log.Error("Verktygen för betydelsejämförelsen kunde inte laddas ner", ex);
                MessageBox.Show(owner, Friendly(ex) + "\n\nTexten synkas nu som vanligt, utan att raderna jämförs efter betydelse. Programmet frågar igen vid nästa synk.",
                    Caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        // Originaltexten (t.ex. engelska) efter synk mot ljudet: sparas som Film.en.srt bredvid filmen
        void SaveOrig()
        {
            string lang = Norm(GuessLang(origUsed.Path)) ?? (Regex.IsMatch(origLang, "^[a-z]{2,3}$") ? Norm(origLang) : null) ?? "en";
            string dir = Path.GetDirectoryName(mkvPath);
            string def = FreePath(Path.Combine(dir, Path.GetFileNameWithoutExtension(mkvPath) + "." + lang + ".srt"), "synkad");   // skriver aldrig över en fil
            using (var d = new SaveFileDialog { Title = "Spara synkad originaltext", Filter = "SRT-undertext (*.srt)|*.srt", FileName = Path.GetFileName(def), InitialDirectory = dir })
            {
                if (!AskNewFile(d)) return;
                try
                {
                    int stripped;
                    string backup = SaveWithBackup(d.FileName, origUsed.Path, plainCheck.Checked ? Markup.StripAll(origSynced, out stripped) : origSynced);
                    lastOutput = d.FileName;
                    SetStatus("✔ Originaltext sparad: " + Path.GetFileName(d.FileName) + "." + (backup != null ? "  Originalet finns kvar i mappen \"" + BackupFolder + "\"." : ""), true);
                    openLink.Visible = true;
                    Log.Info("Sparade synkad originaltext: " + d.FileName + (backup != null ? " (kopia: " + backup + ")" : ""));
                }
                catch (Exception ex)
                {
                    Log.Error("Kunde inte spara originaltext", ex);
                    MessageBox.Show(this, "Kunde inte spara: " + Friendly(ex), Caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // Film utan text: Whisper lyssnar ord för ord, och orden blir en undertext (Subtitler) som visas i listan som texten i ruta 2.
        // Referensen i listan är taldetekteringen (A), så rader där inget tal hittades blir röda. Ingenting sparas förrän Spara SRT….
        // Det som måste finnas innan text ur ljudet kan göras med den valda motorn (Inställningar). false = avbrutet.
        // Whisper: grafikkortet ska vara känt, och på processorn frågar programmet först (lång tid). Parakeet körs alltid på processorn och är snabb.
        async Task<bool> PrepareAudioText(int audioIndex, CancellationToken token)
        {
            if (useParakeet) return await EnsureTools(false, token, null, null, true);
            if (gpuDevices == null)
            {
                statusLabel.Text = "Letar efter grafikkort…";
                await Tools.GpuScan();
                FillGpus();
            }
            return ConfirmSlowCpu(audioIndex, true, true) && await EnsureTools(true, token);
        }

        async Task CreateTextFromAudio()
        {
            if (busy || mkvPath == null) return;
            if (unsaved && result != null && !ConfirmDialog.Ask(this, Caption,
                "Texten i listan är inte sparad. Den försvinner när en ny text skapas ur ljudet.", "Skapa text ändå", "Avbryt")) return;
            cts = new CancellationTokenSource();
            var token = cts.Token;
            SetBusy(true, "Förbereder…");
            string finalStatus = "";
            try
            {
                if (!await PrepareAudioText(refAudioIndex, token)) { finalStatus = "Avbrutet."; return; }
                string path = mkvPath; int ai = refAudioIndex; bool pk = useParakeet;
                var at = await Task.Run(() => Subtitler.Create(path, ai, pk, (p, s) => { token.ThrowIfCancellationRequested(); Progress(p, s); }, token));
                var subs = at.Subs; var speech = at.Speech; string wl = at.Language;
                if (subs.Count < 5) throw new InvalidDataException(at.Engine + " hörde nästan inget tal i filmen.");
                string langName = wl.Length > 0 ? MkvTrack.LanguageName(wl) : "okänt språk";
                // texten läggs i ruta 2 som om den vore inläst, men utan fil
                ClearResult();
                tgtLoadedPath = null; tgtCues = subs;
                tgtName.Text = "Text ur filmens ljud (" + langName + ")"; tgtName.ForeColor = Theme.Fg;
                tgtInfo.ForeColor = Muted; tgtInfo.Text = subs.Count + " rader, " + Duration(subs) + ". Inte sparad än.";
                langBeforeCreate = langBox.Text;   // kommer tillbaka när texten ur ljudet lämnar ruta 2
                langBox.Text = wl.Length > 0 ? wl : "und";   // okänt språk: hellre "und" än den förra texten språkkod
                result = new SyncResult
                {
                    Output = subs.Select(c => new Cue(c.Start, c.End, c.Text) { OrigStart = c.Start }).ToList(),
                    Method = "Text skapad ur filmens ljud med " + at.Engine + ", ord för ord (" + langName + ")", ScoreBefore = 1, ScoreAfter = 1
                };
                refCuesUsed = speech; refIsText = false; createdText = true;
                unsaved = true; extraNum.Value = 0; timeline.Highlight = null;
                RefreshPreview();
                finalStatus = "Text skapad ur ljudet: " + subs.Count + " rader. Läs igenom och klicka Spara SRT….";
                Log.Info("Text skapad ur ljudet med " + at.Engine + ": " + path + ", ljudspår " + ai + ", språk " + wl + ", " + subs.Count + " rader");
            }
            catch (OperationCanceledException) { finalStatus = "Avbrutet."; }
            catch (Exception ex)
            {
                Log.Error("Kunde inte skapa text ur ljudet", ex);
                MessageBox.Show(this, "Texten kunde inte skapas: " + Friendly(ex), Caption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                cts = null;
                SetBusy(false, finalStatus);
            }
        }

        void SaveTranscript()
        {
            if (origSynced != null && origUsed != null) { SaveOrig(); return; }
            if (transcript == null || transcript.Count == 0) return;
            string lang = transcriptLang.Length > 0 ? transcriptLang : "und";
            string dir = Path.GetDirectoryName(mkvPath ?? tgtLoadedPath);
            string name = Path.GetFileNameWithoutExtension(mkvPath ?? tgtLoadedPath) + "." + transcriptTag + "." + lang + ".srt";   // eget namn: skriver aldrig över en riktig undertext
            using (var d = new SaveFileDialog { Title = transcriptTag == "bildtext" ? "Spara text läst ur bilder" : "Spara igenkänd text (automatisk textning)", Filter = "SRT-undertext (*.srt)|*.srt", FileName = name, InitialDirectory = dir })
            {
                // skriver aldrig över en fil (ägarens svar 2026-11-13)
                for (int n = 2; File.Exists(Path.Combine(dir, d.FileName)) && n < 1000; n++)
                    d.FileName = Path.GetFileNameWithoutExtension(mkvPath ?? tgtLoadedPath) + "." + transcriptTag + n + "." + lang + ".srt";
                if (!AskNewFile(d)) return;
                try
                {
                    // utan "(tal)"-rader; bara det Whisper faktiskt hörde
                    SaveWithBackup(d.FileName, tgtLoadedPath, transcript);
                    lastOutput = d.FileName;
                    SetStatus("✔ " + (transcriptTag == "bildtext" ? "Text läst ur bilder" : "Igenkänd text") + " sparad: " + Path.GetFileName(d.FileName) + " (automatisk – kan innehålla fel).", true);
                    openLink.Visible = true;
                    Log.Info("Sparade " + transcriptTag + "-text: " + d.FileName);
                }
                catch (Exception ex)
                {
                    Log.Error("Kunde inte spara igenkänd text", ex);
                    MessageBox.Show(this, "Kunde inte spara: " + Friendly(ex), Caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}

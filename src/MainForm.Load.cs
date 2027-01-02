// Text Sync - användargränssnitt: inläsning av referens och undertext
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

namespace TextSync
{
    public partial class MainForm
    {
        // ------------------------------------------------------------ inläsning
        // Undertexter läses in som SRT, ASS, SSA eller WebVTT (Srt.Parse känner igen formatet på innehållet). Det som sparas är SRT, eller ASS med ett eget utseende (SubStyle.cs).
        const string TargetHint = "Klicka här eller dra in undertexten (" + Srt.FormatList + ").";
        const string NoCues = "Hittade inga repliker – är det en undertext (" + Srt.FormatList + ")?";
        const string OrigLinkText = "Lägg till undertext på filmens originalspråk…";
        // Tips när filmen saknar egen text att synka mot: en separat undertext på filmens språk är då en säkrare referens än bara ljudet.
        internal const string OrigTipLoad = "Tips: har du en undertext på filmens språk (t.ex. engelska) blir synken säkrare. Den behöver inte gå i takt. Lägg till den nedan.";
        internal const string OrigTipResult = "Tips: har du en undertext på filmens språk (t.ex. engelska) kan du lägga till den i ruta 1 och synka igen. Den behöver inte gå i takt.";
        bool origHelps;   // filmen i ruta 1 har ljud men ingen egen text att synka mot

        // Sant när filmen inte har någon vanlig text, varken som text eller som bilder. Tvingad text (bara skyltar och främmande språk) räcker inte.
        public static bool OrigHelps(IEnumerable<MkvTrack> tracks)
        {
            return !tracks.Any(t => t.IsSubtitle && (t.IsText || t.IsImage) && !t.Forced);
        }

        // Besked i ruta 2 när filen inte är en SRT: det som sparas är en SRT, och då följer inte allt med. Tomt för SRT.
        void ShowTargetInfo()
        {
            string other = OtherFormatNote(tgtLoadedPath);
            tgtInfo.Text = tgtFacts + (other.Length == 0 ? "" : (tgtFacts.EndsWith(".") ? "  " : ".  ") + other);
        }

        internal static string OtherFormatNote(string path)
        {
            string x;
            try { x = (Path.GetExtension(path) ?? "").ToLowerInvariant(); } catch { return ""; }
            if (SubStyle.Own) return "Sparas som ASS med eget utseende.";
            if (x == ".ass" || x == ".ssa") return "Sparas som SRT: typsnitt, färger och placering följer inte med.";
            if (x == ".vtt") return "Sparas som SRT.";
            return "";
        }

        void BrowseRef()
        {
            using (var d = new OpenFileDialog { Title = "Välj referens (film eller undertext)", Filter = "Film eller undertext|*.mkv;*.mks;*.mka;*.mp4;*.m4v;*.mov;*.avi;*.ts;*.m2ts;*.wmv;*.webm;*.mpg;*.sup;*.idx;*.sub;" + Srt.SubPatterns + "|Alla filer (*.*)|*.*" })
                if (d.ShowDialog(this) == DialogResult.OK) LoadReference(d.FileName);
        }

        void BrowseTarget()
        {
            using (var d = new OpenFileDialog { Title = "Välj undertexten som ska synkas", Filter = Srt.OpenFilter })
            {
                if (mkvPath != null) d.InitialDirectory = Path.GetDirectoryName(mkvPath);
                if (d.ShowDialog(this) == DialogResult.OK) LoadTarget(d.FileName);
            }
        }

        void LoadReference(string path)
        {
            if (busy || !ConfirmDropAudioText()) return;
            if (TargetFromAudio) ClearResult();   // texten ur ljudet hör till den förra filmen (frågan är redan ställd)
            path = (path ?? "").Trim().Trim('"');
            if (VobSub.IsSub(path) && File.Exists(VobSub.Partner(path))) path = VobSub.Partner(path);   // tiderna och språken står i .idx
            ShowFile(refName, path); refLoadedPath = path; playMovie = null;
            mkvPath = null; refSrtCues = null; refSup = null;
            trackCombo.Items.Clear(); trackCombo.Visible = trackLabel.Visible = false;
            audioFilling = true; audioCombo.Items.Clear(); audioFilling = false; audioLabel.Visible = audioCombo.Visible = false; refAudioIndex = 0;
            origLink.Visible = createLink.Visible = false; origLink.Text = OrigLinkText; refInfoDefault = ""; origHelps = false;
            ClearResult();
            if (path.Length == 0) { refInfo.Text = ""; return; }
            if (!File.Exists(path)) { refInfo.Text = "Filen finns inte."; refInfo.ForeColor = ErrColor; UpdateButtons(); return; }
            refInfo.ForeColor = Muted;
            try
            {
                bool video = IsMkv(path) || Audio.IsVideo(path);
                if (!video && Pgs.IsSup(path))
                {
                    refSup = path;   // bilderna läses när man klickar Synka
                    refInfoDefault = refInfo.Text = "Bildbaserad undertext (PGS). " + PgsNote("und");
                    trackCombo.Items.Add(new PgsOption()); trackCombo.Items.Add(new PgsOption { TimesOnly = true });
                    trackCombo.SelectedIndex = 0;
                    trackCombo.Visible = trackLabel.Visible = true;
                }
                else if (!video && VobSub.IsSub(path))
                    throw new UserMessageException("Filen " + Path.GetFileName(VobSub.Partner(path)) + " saknas. En dvd-text består av två filer med samma namn, .idx och .sub, och de ska ligga i samma mapp.");
                else if (!video && VobSub.IsIdx(path))
                {
                    var dvd = VobSub.Tracks(path);
                    if (dvd.Count == 0) throw new InvalidDataException(NoCues);
                    if (!File.Exists(VobSub.Partner(path))) throw new UserMessageException("Filen " + Path.GetFileName(VobSub.Partner(path)) + " saknas. En dvd-text består av två filer med samma namn, .idx och .sub, och de ska ligga i samma mapp.");
                    refSup = path;
                    foreach (var t in dvd) { trackCombo.Items.Add(t); trackCombo.Items.Add(new PgsOption { Track = t, TimesOnly = true }); }
                    var pick = dvd[PickTextTrack(dvd)];
                    refInfoDefault = refInfo.Text = "Bildbaserad undertext från dvd (VobSub). " + PgsNote(pick.Language);
                    trackCombo.SelectedItem = pick;
                    trackCombo.Visible = trackLabel.Visible = true;
                }
                else if (!video && LooksLikeText(path)) // MKV börjar alltid med byte 0x1A
                {
                    refSrtCues = Markup.FixAll(Srt.Load(path));
                    if (refSrtCues.Count == 0) { refSrtCues = null; throw new InvalidDataException(NoCues); }
                    refInfo.Text = refSrtCues.Count + " repliker, " + Duration(refSrtCues);
                }
                else
                {
                    var tracks = new List<MkvTrack>();
                    if (IsMkv(path) || !Audio.IsVideo(path))
                        using (var f = new MkvFile(path)) tracks = f.Tracks; // stäng direkt så filmen inte låses
                    mkvPath = path;
                    var subs = tracks.Where(t => t.IsSubtitle).ToList();
                    var text = subs.Where(t => t.IsText).ToList();
                    foreach (var t in text) trackCombo.Items.Add(t);
                    // ljudsynk: alltid möjlig när ljud finns. Har filmen flera ljudspår väljs ett i listan Ljudspår.
                    // bildbaserade undertexter från Blu-ray (PGS) och dvd (VobSub): tiderna är exakta, och texten läses ur bilderna
                    var pgs = subs.Where(t => t.IsImage).ToList();
                    foreach (var t in pgs) { trackCombo.Items.Add(t); trackCombo.Items.Add(new PgsOption { Track = t, TimesOnly = true }); }
                    var audio = tracks.Where(t => t.Type == 2).Select(t => new Audio.AudioStream
                    { Language = t.Language, Name = t.Name, Default = t.Default, Commentary = Audio.LooksLikeCommentary(t.Name) }).ToList();
                    foreach (var t in text.Concat(pgs).Where(x => !x.Forced))
                        trackCombo.Items.Add(new TextCheckOption { Track = t });
                    int firstAudio = trackCombo.Items.Count;
                    foreach (AudioMode m in new[] { AudioMode.Speech, AudioMode.Whisper, AudioMode.Combined })
                        trackCombo.Items.Add(new AudioRefOption { Mode = m });
                    trackCombo.Items.Add(new SpeechTextOption());   // text ur ljudet som referens (Subtitler)
                    trackCombo.Visible = trackLabel.Visible = true;
                    FillAudio(audio);
                    // andra format än MKV: ljudspåren läses med ffprobe i bakgrunden (om ffmpeg redan är nedladdat)
                    if (!IsMkv(path) && Audio.IsVideo(path) && Tools.FindFfprobe() != null)
                    {
                        string p0 = path;
                        Task.Run(() => Audio.ListAudioStreams(p0)).ContinueWith(t =>
                        {
                            if (!IsDisposed && !t.IsFaulted && t.Result.Count > 1 && refLoadedPath == p0 && mkvPath == p0 && !busy) FillAudio(t.Result);
                        }, TaskScheduler.FromCurrentSynchronizationContext());
                    }
                    origLink.Visible = createLink.Visible = audio.Count > 0 || Audio.IsVideo(path);
                    int pickPgs = pgs.Count > 0 ? PickTextTrack(pgs) : -1;
                    if (text.Count == 0 && pickPgs >= 0 && !pgs[pickPgs].Forced)
                    {
                        trackCombo.SelectedItem = pgs[pickPgs];
                        refInfo.Text = pgs.Count + (pgs.Count == 1 ? " bildbaserat textspår" : " bildbaserade textspår") + " hittades. " + PgsNote(pgs[pickPgs].Language);
                    }
                    else if (text.Count == 0)
                    {
                        // ingen textundertext: synka mot ljudet. A+B om Whisper redan finns, annars A (snabbt, ingen stor nedladdning)
                        bool whisperReady = Tools.WhisperReady();
                        trackCombo.SelectedIndex = firstAudio + (whisperReady ? 2 : 0);
                        refInfo.Text = subs.Count > 0
                            ? "Ingen undertext i filmen går att använda som referens – synkar mot filmens ljud i stället."
                            : "Ingen textundertext i filmen – synkar mot filmens ljud.";
                    }
                    else
                    {
                        trackCombo.SelectedIndex = PickTextTrack(text);
                        refInfo.Text = text.Count + " textspår hittades – eller välj synk mot ljudet i listan";
                    }
                    origHelps = origLink.Visible && OrigHelps(subs);
                    if (origHelps) refInfo.Text += "\n" + OrigTipLoad;
                    refInfoDefault = refInfo.Text;
                }
            }
            catch (Exception ex)
            {
                refInfoDefault = "";
                Log.Error("Kunde inte läsa referens " + path, ex);
                refInfo.ForeColor = ErrColor;
                refInfo.Text = "Kunde inte läsa filen: " + Friendly(ex);
                mkvPath = null; refSrtCues = null; refSup = null;
            }
            UpdateButtons();
        }

        // Besked i ruta 1 om bildtexten. Kan Windows inte läsa texten står det vad som saknas, men synken går att göra ändå.
        static string PgsNote(string lang)
        {
            string problem = Ocr.Problem(lang);
            return problem == null ? "Texten läses ur bilderna när du klickar Synka." : "Synken använder bara tiderna. " + problem;
        }

        // Förvalt textspår: engelska (eller okänt språk), inte "forced" och inte SDH/hörselskadade. Används också när en hel säsong synkas.
        internal static int PickTextTrack(List<MkvTrack> text)
        {
            Func<MkvTrack, bool> plain = t => !t.Forced && !Regex.IsMatch(t.Name, @"\b(SDH|CC|HI|forced)\b", RegexOptions.IgnoreCase);
            int pick = text.FindIndex(t => plain(t) && t.Language.StartsWith("en"));
            if (pick < 0) pick = text.FindIndex(t => plain(t) && t.Language == "und");
            if (pick < 0) pick = text.FindIndex(t => t.Language.StartsWith("en") && !t.Forced);
            if (pick < 0) pick = text.FindIndex(t => !t.Forced);
            return Math.Max(0, pick);
        }

        void BrowseOrig()
        {
            if (busy || mkvPath == null) return;
            using (var d = new OpenFileDialog { Title = "Välj undertexten på filmens originalspråk (t.ex. engelska)", Filter = Srt.OpenFilter, InitialDirectory = Path.GetDirectoryName(mkvPath) })
                if (d.ShowDialog(this) == DialogResult.OK) AddOrig(d.FileName);
        }

        // Lägger in "Separat SRT + Whisper-kontroll" i referenslistan och väljer det
        void AddOrig(string path)
        {
            if (busy || mkvPath == null) return;
            path = (path ?? "").Trim().Trim('"');
            List<Cue> cues;
            try
            {
                if (IsMkv(path) || Audio.IsVideo(path) || !LooksLikeText(path)) throw new InvalidDataException("Det måste vara en undertext (" + Srt.FormatList + ").");
                if (SamePath(path, tgtLoadedPath)) throw new InvalidDataException("Det är samma fil som undertexten som ska synkas i ruta 2. Välj undertexten på filmens originalspråk (t.ex. engelska).");
                cues = Markup.FixAll(Srt.Load(path));   // originaltexten kan också sparas, så den rättas på samma sätt
                if (cues.Count < 5) throw new InvalidDataException("Hittade nästan inga repliker (" + cues.Count + ") – är det en undertext (" + Srt.FormatList + ")?");
            }
            catch (Exception ex)
            {
                Log.Error("Kunde inte läsa originaltext " + path, ex);
                refInfo.ForeColor = ErrColor; refInfo.Text = "Undertexten på originalspråket kunde inte läsas: " + Friendly(ex);
                return;
            }
            for (int i = trackCombo.Items.Count - 1; i >= 0; i--)
                if (trackCombo.Items[i] is OrigSrtOption) trackCombo.Items.RemoveAt(i);
            int at = 0;
            while (at < trackCombo.Items.Count && !(trackCombo.Items[at] is AudioRefOption)) at++;
            var opt = new OrigSrtOption { Path = path, Cues = cues, AudioIndex = refAudioIndex };
            trackCombo.Items.Insert(at, opt);
            refInfo.ForeColor = Muted;
            trackCombo.SelectedIndex = at;   // info-raden uppdateras av SelectedIndexChanged
            origLink.Text = "Byt undertext på originalspråket…";
            Log.Info("Originaltext vald: " + path);
            UpdateButtons();
        }

        static bool LooksLikeText(string path)
        {
            if (Pgs.IsSup(path) || VobSub.IsSub(path)) return false;
            try { using (var f = File.OpenRead(path)) { int b = f.ReadByte(); return b != 0x1A; } } catch { return false; }
        }

        void LoadTarget(string path)
        {
            if (busy || !ConfirmDropAudioText()) return;
            path = (path ?? "").Trim().Trim('"');
            if (!SamePath(path, tgtLoadedPath) && encCombo.SelectedIndex != 0) { encReset = true; encCombo.SelectedIndex = 0; encReset = false; } // ny fil → automatisk igen
            // en riktig fil ersätter texten ur ljudet: språkkoden som den satte gäller inte den nya filen
            if (TargetFromAudio && langBeforeCreate != null) { langBox.Text = langBeforeCreate; langBeforeCreate = null; }
            ShowFile(tgtName, path); tgtLoadedPath = path; playMovie = null;
            tgtStyle = null; ShowStyleLink();
            tgtCues = null; capsFixed = false; capsBefore = null; ClearResult();
            if (path.Length == 0) { tgtInfo.Text = ""; return; }
            try
            {
                if (IsMkv(path) || Audio.IsVideo(path)) throw new InvalidDataException("Här ska undertexten som ska synkas ligga. Lägg filmen i ruta 1.");
                if (Pgs.IsSup(path) || VobSub.IsIdx(path) || VobSub.IsSub(path)) throw new InvalidDataException("Det här är bildbaserad text. Den kan bara vara referens, så lägg den i ruta 1.");
                // kodade tecken (&amp;) och trasiga taggar rättas alltid, redan vid inläsningen
                int fixedEnt, fixedTags, fixedGone;
                tgtCues = Markup.FixAll(Srt.Load(path, (int)Srt.Encodings[encCombo.SelectedIndex][0]), out fixedEnt, out fixedTags, out fixedGone);
                string fixedInfo = Markup.Summary(fixedEnt, fixedTags, fixedGone);
                if (fixedInfo.Length > 0) Log.Info(fixedInfo + " (" + path + ")");
                tgtInfo.ForeColor = Muted;
                tgtFacts = tgtCues.Count + " repliker, " + Duration(tgtCues) + (fixedInfo.Length > 0 ? ".  " + fixedInfo : "");
                ShowTargetInfo();
                if (tgtCues.Count == 0) { tgtInfo.ForeColor = ErrColor; tgtInfo.Text = NoCues; tgtCues = null; }
                tgtStyle = tgtCues == null ? null : StyleInfo.Read(Srt.ReadTextFile(path, (int)Srt.Encodings[encCombo.SelectedIndex][0]));
                ShowStyleLink();
                string guess = GuessLang(path);
                if (guess != null) langBox.Text = guess;
            }
            catch (Exception ex)
            {
                Log.Error("Kunde inte läsa mål " + path, ex);
                tgtInfo.ForeColor = ErrColor; tgtInfo.Text = "Kunde inte läsa filen: " + Friendly(ex);
            }
            UpdateButtons();
        }

        internal static string GuessLang(string path)
        {
            var m = Regex.Match(Path.GetFileNameWithoutExtension(path), @"[._ -]([a-z]{2,3})(?:[._ -](?:forced|sdh|cc|hi))?$", RegexOptions.IgnoreCase);
            if (!m.Success) return null;
            string c = m.Groups[1].Value.ToLowerInvariant();
            string[] known = { "sv", "swe", "en", "eng", "no", "nor", "nob", "da", "dan", "fi", "fin", "de", "ger", "deu", "fr", "fre", "fra", "es", "spa", "it", "ita", "nl", "dut", "nld", "pl", "pol" };
            return known.Contains(c) ? c : null;
        }

        static string Duration(List<Cue> c)
        {
            if (c.Count == 0) return "";
            return "slutar " + Srt.FormatTime(c[c.Count - 1].End).Substring(0, 8);
        }

        void ClearResult()
        {
            result = null; synced = null; refCuesUsed = null; refHasText = true; unsaved = false; createdText = false;
            // En text som skapades ur ljudet finns bara i listan. När listan töms (ny referens, annat val i Referens eller Ljudspår)
            // hör den inte längre till något, så ruta 2 blir tom igen och språkkoden blir den som stod där förut.
            if (TargetFromAudio)
            {
                tgtCues = null;
                if (tgtName != null) ShowFile(tgtName, "");
                if (tgtInfo != null) { tgtInfo.ForeColor = Muted; tgtInfo.Text = TargetHint; }
                if (langBox != null && langBeforeCreate != null) langBox.Text = langBeforeCreate;
                langBeforeCreate = null;
            }
            if (list != null) list.Items.Clear();
            rowCue = null; cueRow = null; rowRef = null; rowProp = null; refOnlyTotal = 0;
            if (searchInfo != null) searchInfo.Text = "";
            proposals = new List<AlignProposal>(); cueProp = null; rejected.Clear();
            if (viewInfo != null) viewInfo.Text = "";
            if (acceptAllLink != null) acceptAllLink.Visible = false;
            if (meaningLink != null) meaningLink.Visible = false;
            overlaps = new List<OverlapItem>(); cueOver = null;
            if (overlapLink != null) overlapLink.Visible = false;
            if (resBox != null) resBox.Visible = false;
            StopPlay();
            quality = null; weakStops = new List<int>(); cueWeak = null; hiInfo = null; hiUndoDepth = 0;
            if (openLink != null) openLink.Visible = false;
            undo.Clear(); rowMatched = null; transcript = null; origSynced = null; origUsed = null; if (saveTextBtn != null) saveTextBtn.Visible = false;
            if (undoLink != null) undoLink.Visible = false;
            if (timeline != null) { timeline.Ref = null; timeline.Orig = null; timeline.Synced = null; timeline.Highlight = null; timeline.Invalidate(); }
            UpdateButtons();
        }
    }
}

// Text Sync - synkar ett avsnitt i kön för en hel säsong, utan gränssnitt (parningen och återställningen finns i Season.cs)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace TextSync
{
    // Vad som används som referens för varje avsnitt
    public enum SeasonRefMode { Auto = 0, Speech = 1, Combined = 2, AutoTimes = 3, AutoCheck = 4 }   // Auto = filmens textspår, annars bildtext, annars filmens ljud. AutoTimes = samma, men av bildtext används bara tiderna. AutoCheck = samma, och texten kontrolleras mot talet med Whisper

    public class SeasonOptions
    {
        public string Lang = "sv";
        public SyncMode Mode = SyncMode.Smart;
        public bool DetectFramerate = true, RemoveHi, StripFormatting;
        public bool FixCaps;     // rätta texter som är skrivna med bara stora bokstäver
        public bool CapsClaude;  // med hjälp av Claude (Inställningar)
        public bool SaveUnsure;  // spara även avsnitt som får beskedet Osäkert (ägarens val, från början av)
        public bool MakeMkv;     // lägg också in undertexten i en kopia av filmen: "Filmnamn (Text Sync).mkv" bredvid filmen
        public SeasonRefMode Ref = SeasonRefMode.Auto;
        public bool Meaning;     // jämför också vad raderna betyder (Inställningar), när referensen är en text och verktygen finns
        public bool AutoAccept;  // godkänn förslag om radindelning automatiskt (Inställningar), när referensen är en text
        public bool WhisperOk;  // Whisper finns på datorn och ett NVIDIA-kort är valt (då används A+B i Auto när filmen saknar text)
    }

    // Done = redan synkad av en tidigare säsongssynk (filen bredvid filmen är den som programmet sparade då)
    public enum EpisodeState { Waiting, Working, Good, Check, Unsure, Failed, Restored, Done }

    public class EpisodeOutcome
    {
        public EpisodeState State = EpisodeState.Waiting;
        public string Text = "";      // beskedet i listan
        public string Detail = "";    // mer i tipsrutan
        public UndoEntry Entry;       // filen som sparades (null = inget sparat)
        public UndoRun Run;           // omgången som Entry hör till
        public string OrigUsed;       // den separata texten på filmens språk som användes som referens (null = ingen)
        public string OldPath;        // undertexten som redan fanns bredvid filmen och inte skrevs över (null = ingen)
        public string DonePath;      // filen som en tidigare säsongssynk sparade (bara när State = Done)
        public UndoEntry MkvEntry;    // MKV-kopian med undertexten inlagd (null = ingen skapad)
        public UndoRun MkvRun;        // omgången som MkvEntry hör till
        public bool Saved { get { return Entry != null && !Entry.Restored; } }
    }

    // Referensen för en film: ett textspår, eller ljudet med en metod
    public class RefChoice
    {
        public MkvTrack Track;        // null = ljudet
        public AudioMode Mode;
        public int AudioIndex;
        public bool NoText = true;    // filmen har ingen egen text att synka mot (bara MKV-filer undersöks)
        public string AudioLanguage = "";   // ljudspårets språkkod, tom när den är okänd
        public bool Audio { get { return Track == null; } }
    }

    public static class SeasonSync
    {
        // Samma val som huvudfönstret gör när en film läses in: engelskt textspår om det finns, annars ljudet.
        // Ett spår med bara tvingad text räcker inte som referens, så då används ljudet.
        public static RefChoice ChooseRef(string film, SeasonRefMode mode, bool whisperOk)
        {
            bool auto = mode == SeasonRefMode.Auto || mode == SeasonRefMode.AutoTimes || mode == SeasonRefMode.AutoCheck;
            var c = new RefChoice { Mode = mode == SeasonRefMode.Combined || mode == SeasonRefMode.AutoCheck || (auto && whisperOk) ? AudioMode.Combined : AudioMode.Speech };
            List<Audio.AudioStream> streams;
            if (MainForm.IsMkv(film))
            {
                List<MkvTrack> tracks;
                using (var f = new MkvFile(film)) tracks = f.Tracks;   // stängs direkt så att filmen inte låses
                c.NoText = MainForm.OrigHelps(tracks);
                var text = tracks.Where(t => t.IsSubtitle && t.IsText).ToList();
                if (auto && text.Count > 0)
                {
                    var pick = text[MainForm.PickTextTrack(text)];
                    if (!pick.Forced) c.Track = pick;
                }
                // ingen vanlig text: bildbaserad text (PGS eller VobSub), som är säkrare än ljudet
                var pgs = tracks.Where(t => t.IsSubtitle && t.IsImage).ToList();
                if (auto && c.Track == null && pgs.Count > 0)
                {
                    var pick = pgs[MainForm.PickTextTrack(pgs)];
                    if (!pick.Forced) c.Track = pick;
                }
                streams = tracks.Where(t => t.Type == 2).Select(t => new Audio.AudioStream
                { Language = t.Language, Name = t.Name, Default = t.Default, Commentary = Audio.LooksLikeCommentary(t.Name) }).ToList();
            }
            else streams = Audio.ListAudioStreams(film);
            if (streams.Count > 0) c.AudioIndex = Audio.PickAudio(streams);
            if (c.AudioIndex >= 0 && c.AudioIndex < streams.Count) c.AudioLanguage = streams[c.AudioIndex].Language ?? "";
            return c;
        }

        // Den separata texten på filmens språk som ska vara referens för avsnittet, eller null.
        // Har användaren valt själv gäller det. Annars bara när filmen saknar egen text, Referens står på Automatiskt och Whisper kan användas,
        // och bara en text på samma språk som ljudspåret (okänt ljudspråk: engelska först).
        public static string OrigFor(SeasonItem it, RefChoice c, SeasonRefMode mode, bool whisperOk, bool noText)
        {
            if (!it.RefIsVideo) return null;
            if (it.OrigPicked) return MainForm.SamePath(it.OrigPath, it.TargetPath) ? null : it.OrigPath;
            if (!noText || mode == SeasonRefMode.Speech || mode == SeasonRefMode.Combined || (!whisperOk && mode != SeasonRefMode.AutoCheck)) return null;
            // filmen kan ha koder som "en-US" och "nb"
            string lang = MainForm.Norm((c.AudioLanguage ?? "").Split('-')[0]);
            if (lang == "nb" || lang == "nn" || lang == "nno") lang = "no";
            var texts = it.OrigCandidates.Where(f => !MainForm.SamePath(f, it.TargetPath));   // undertexten som synkas får aldrig bli sin egen referens
            return lang == null || lang == "und" ? texts.FirstOrDefault() : texts.FirstOrDefault(f => SeasonPlan.LangOf(f) == lang);
        }

        // Knappen Originaltext… är låst medan avsnittet har en sparad undertext, som Byt undertext…
        const string OrigTip = "Tips: har du en undertext till avsnittet på filmens språk (t.ex. engelska)? Den behöver inte gå i takt med filmen. ";
        const string OrigTipSaved = OrigTip + "Klicka Återställ avsnittet, välj den med Originaltext… och synka igen.";
        const string OrigTipUnsaved = OrigTip + "Välj den med Originaltext… och synka igen.";

        // Synkar ett avsnitt och sparar resultatet via SeasonUndo (så att det går att återställa).
        // Ett osäkert resultat sparas inte. Fel kastas som undantag och visas av den som anropar.
        // getRun = ger omgången som den sparade filen ska höra till (anropas bara när något sparas)
        public static EpisodeOutcome SyncOne(SeasonItem it, SeasonOptions o, Func<UndoRun> getRun, Action<int, string> progress, CancellationToken ct)
        {
            var notes = new List<string>();
            // med MKV-kopia är synken första halvan av förloppet och kopian den andra
            bool wantMkv = o.MakeMkv && it.RefIsVideo;
            var report = progress;
            if (wantMkv) progress = (p, s) => report(p / 2, s);
            progress(0, "Läser undertexten…");
            var tgt = Markup.FixAll(Srt.Load(it.TargetPath));
            if (tgt.Count == 0) throw new InvalidDataException("Hittade inga repliker i undertexten – är det en undertext (" + Srt.FormatList + ")?");
            if (o.RemoveHi)
            {
                // tas bort före synken, som i huvudfönstret
                int ch, rm;
                var cleaned = Sdh.Apply(tgt, out ch, out rm);
                if (cleaned.Count >= 5) tgt = cleaned;
                else notes.Add("Text för hörselskadade togs inte bort, eftersom nästan allt i texten ser ut som sådan.");
            }

            List<Cue> refc = null;
            bool origHelps = false;   // filmen saknar egen text att synka mot
            bool refIsText = true, truncated = false, hasText = true;   // hasText = false: bara tiderna i bildtexten gick att läsa
            bool listened = false, checkFailed = false, split = false;   // Whisper-kontrollen av filmens text
            string origUsed = null, wrongOrig = null; bool origFailed = false;   // separat text på filmens språk
            string how;
            if (!it.RefIsVideo)
            {
                refc = Markup.FixAll(Srt.Load(it.RefPath));
                if (refc.Count < 5) throw new InvalidDataException("Referensen innehåller nästan inga repliker (" + refc.Count + ").");
                how = "undertexten " + Path.GetFileName(it.RefPath);
            }
            else
            {
                var choice = ChooseRef(it.RefPath, o.Ref, o.WhisperOk);
                how = "";
                // Separat text på filmens språk: synkas mot ljudet och kontrolleras med Whisper, som i huvudfönstret.
                // Går den inte att använda (fel språk, fel avsnitt) synkas avsnittet ändå, som om den inte fanns, och det står på raden.
                Func<string, List<Cue>> readOrig = path =>
                {
                    try
                    {
                        var cues = Markup.FixAll(Srt.Load(path));
                        if (cues.Count < 5) throw new UserMessageException("Den innehåller nästan inga repliker.");
                        SyncResult coarse; string wl;
                        var chk = TextCheck.AlignFilm(it.RefPath, choice.AudioIndex, cues, (p, s) => progress(p * 80 / 100, s), ct, out coarse, out wl);
                        // en text som bara delvis passar (annan version av filmen) är sämre än ljudet. Har användaren valt den själv används den, med beskedet Kontrollera
                        if (chk.Split && !it.OrigPicked) throw new UserMessageException("Den passar bara delvis ihop med ljudet, så den hör troligen till en annan version av filmen.");
                        origUsed = path; listened = true; split = chk.Split;
                        wrongOrig = EpisodeId.Mismatch(it.RefPath, path, "Undertexten på originalspråket", "filmen");
                        how = "originaltexten " + Path.GetFileName(path) + ", synkad mot filmens ljud";
                        notes.Add(chk.Summary("originaltexten"));
                        return chk.Corrected;
                    }
                    catch (Exception ex)
                    {
                        if (ex is OperationCanceledException || ct.IsCancellationRequested) throw;
                        Log.Error("Säsong: originaltexten " + path + " gick inte att använda", ex);
                        origFailed = true;
                        notes.Add("Originaltexten " + Path.GetFileName(path) + " användes inte: " + MainForm.Friendly(ex));
                        return null;
                    }
                };
                string orig = OrigFor(it, choice, o.Ref, o.WhisperOk, choice.NoText);
                if (orig != null) refc = readOrig(orig);
                if (refc != null) { }
                else if (choice.Track != null && choice.Track.IsImage)
                {
                    PgsText pt;
                    try { pt = Ocr.Read(it.RefPath, choice.Track, (p, s) => { ct.ThrowIfCancellationRequested(); progress(p * 40 / 100, s); }, ct, false, o.Ref == SeasonRefMode.AutoTimes); }
                    catch (InvalidDataException ex) { Log.Info("Bildtexten i " + it.RefPath + " gick inte att läsa, ljudet används: " + ex.Message); pt = new PgsText(); }
                    refc = pt.HasText ? Markup.FixAll(pt.Cues) : pt.Cues; truncated = pt.Truncated; hasText = pt.HasText;
                    how = "filmens bildtext (" + choice.Track + "), " + pt.Info;
                    if (refc.Count < 5) { refc = null; hasText = true; truncated = false; }
                    else if (!hasText && !pt.TimesOnly) notes.Add("Bara tiderna i bildtexten användes, och det räcker för synken. " + pt.Problem);
                }
                else if (choice.Track != null)
                {
                    using (var f = new MkvFile(it.RefPath))
                    {
                        var t = f.Tracks.First(x => x.Number == choice.Track.Number);
                        refc = Markup.FixAll(f.ReadSubtitles(t, p => progress(p * 40 / 100, "Läser filmens textspår… " + p + " %"), () => ct.IsCancellationRequested));
                        truncated = f.Truncated;
                    }
                    ct.ThrowIfCancellationRequested();
                    how = "filmens textspår (" + choice.Track + ")";
                    if (refc.Count < 5) refc = null;   // nästan tomt spår: använd ljudet i stället
                }
                // filmens textspår var nästan tomt: då kan en text bredvid filmen hjälpa
                if (refc == null && choice.Track != null && !origFailed)
                {
                    orig = OrigFor(it, choice, o.Ref, o.WhisperOk, true);
                    if (orig != null) refc = readOrig(orig);
                }
                if (refc != null && origUsed == null && o.Ref == SeasonRefMode.AutoCheck)
                {
                    // samma kontroll som "+ Whisper-kontroll" i huvudfönstret. Går den inte att göra synkas avsnittet ändå, och det står på raden
                    if (!hasText) { checkFailed = true; notes.Add("Whisper-kontrollen gjordes inte, eftersom texten i bilderna inte gick att läsa."); }
                    else
                        try
                        {
                            string wl;
                            var words = Audio.GetWords(it.RefPath, choice.AudioIndex, (p, s) => { ct.ThrowIfCancellationRequested(); progress(40 + p * 20 / 100, s); }, ct, out wl);
                            var chk = TextCheck.CheckFilm(refc, words, it.RefPath, choice.AudioIndex, (p, s) => progress(60 + p * 20 / 100, s), ct, wl, choice.Track.Number);
                            refc = chk.Corrected; listened = true; split = chk.Split;
                            notes.Add(chk.Summary("filmens text"));
                        }
                        catch (Exception ex)
                        {
                            if (ex is OperationCanceledException || ct.IsCancellationRequested) throw;
                            Log.Error("Säsong: Whisper-kontrollen misslyckades för " + it.RefPath, ex);
                            checkFailed = true;
                            notes.Add("Whisper-kontrollen gick inte att göra, så filmens text användes oförändrad: " + MainForm.Friendly(ex));
                        }
                }
                if (refc == null)
                {
                    var ar = Audio.GetReference(it.RefPath, new AudioRefOption { Mode = choice.Mode, AudioIndex = choice.AudioIndex },
                        (p, s) => { ct.ThrowIfCancellationRequested(); progress(p * 80 / 100, s); }, ct);
                    refc = ar.Cues; refIsText = false;
                    origHelps = choice.NoText || choice.Track != null;   // spåret fanns men var nästan tomt eller gick inte att läsa
                    how = "filmens ljud (" + (choice.Mode == AudioMode.Speech ? "A – taldetektering" : "A+B – med Whisper") + ")";
                    if (refc.Count < 5) throw new InvalidDataException("Det gick nästan inte att hitta något tal i filmens ljud.");
                }
            }

            // samma varningar som huvudfönstret visar i en ruta: här blir de en anmärkning, och avsnittet får beskedet Kontrollera
            string wrongEp = EpisodeId.Mismatch(it.RefPath, it.TargetPath, "Texten", it.RefIsVideo ? "filmen" : "referensen");
            string wrongLen = refIsText && !truncated ? EpisodeId.LengthMismatch(refc, tgt, origUsed != null ? "originaltexten" : it.RefIsVideo ? "filmens text" : "referensen") : null;
            if (wrongEp != null) notes.Add(wrongEp);
            if (wrongLen != null) notes.Add(wrongLen);
            if (wrongOrig != null) notes.Add(wrongOrig);
            if (truncated) notes.Add("Filmen verkar vara ofullständig – bara en del av referensen kunde läsas.");

            int basePct = refIsText && !listened ? 40 : 80;
            bool meaning = o.Meaning && refIsText && hasText && Tools.MeaningReady();
            int syncEnd = meaning ? (listened ? 88 : 70) : 98;
            var r = SyncEngine.Sync(refc, tgt, new SyncOptions { Mode = o.Mode, DetectFramerate = o.DetectFramerate },
                (p, s) => { ct.ThrowIfCancellationRequested(); progress(basePct + p * (syncEnd - basePct) / 100, s); });
            ct.ThrowIfCancellationRequested();
            // går jämförelsen inte att göra står det på raden, och synken är kvar som den var
            if (meaning)
            {
                Meaning.Apply(refc, r, (p, s) => { ct.ThrowIfCancellationRequested(); progress(syncEnd + p * (98 - syncEnd) / 100, s); }, ct);
                // fungerar inte verktyget (t.ex. blockerat) försöker kön inte igen för varje avsnitt: det kan ta flera minuter per försök
                if (r.Meaning != null && r.Meaning.Error != null)
                {
                    o.Meaning = false;
                    notes.Add("Resten av avsnitten i kön synkas utan betydelsejämförelsen.");
                }
            }
            var output = r.Output;
            // inställningen Godkänn förslag om radindelning automatiskt: samma förslag som i huvudfönstret, godkända före sparandet
            string lineWork = null;
            if (o.AutoAccept && refIsText && hasText)
            {
                output = LineAligner.AcceptAll(output, refc, r.Meaning != null ? r.Meaning.Moves : null, out lineWork);
                if (lineWork != null) notes.Add("Radindelning som referensen: " + lineWork + " gjordes automatiskt (Inställningar).");
            }
            int stripped;
            if (o.StripFormatting) output = Markup.StripAll(output, out stripped);
            // rader som synken lade ovanpå varandra rättas, eftersom ingen ser resultatet innan det sparas
            int overDone, overLeft, overFile;
            output = Overlaps.FixNew(output, tgt, out overDone, out overLeft, out overFile);
            if (overDone > 0) notes.Add("Två rader syntes samtidigt på " + Overlaps.Places(overDone) + ". Det rättades automatiskt.");
            if (overLeft > 0) notes.Add("Två rader syns samtidigt på " + Overlaps.Places(overLeft) + ". Öppna avsnittet i huvudfönstret och synka där för att rätta det.");
            if (overFile > 0) notes.Add("På " + Overlaps.Places(overFile) + " syntes två rader samtidigt redan i filen. De är inte ändrade.");
            var q = Quality.Assess(refc, output, r, refIsText);
            notes.AddRange(r.Notes);
            Log.Info("Säsong " + it.Title + ": ref=" + it.RefPath + " (" + how + "), mål=" + it.TargetPath + ", " + r.Method + ", " + q.LogText() + (r.Meaning != null ? ", betydelse: " + r.Meaning.LogText() : "") + (lineWork != null ? ", radindelning: " + lineWork : "") + (overDone + overLeft > 0 ? ", överlappningar: " + overDone + " rättade, " + overLeft + " kvar" : ""));

            var res = new EpisodeOutcome { OrigUsed = origUsed };
            var detail = new List<string>();
            bool unsure = q.Verdict == Verdict.Unsure;
            if ((unsure && !o.SaveUnsure) || output.Count(c => c.End > 0) == 0)
            {
                res.State = EpisodeState.Unsure;
                res.Text = "✖ Osäkert – inte sparad";
                detail.Add("Texten verkar inte passa " + (it.RefIsVideo ? "filmen" : "referensen") + ". Den kan höra till ett annat avsnitt eller en annan version. Ingenting har sparats.");
                detail.Add("Byt undertext och synka igen, eller öppna avsnittet i huvudfönstret för att se resultatet.");
                if (origHelps && !origFailed) detail.Add(OrigTipUnsaved);
            }
            else
            {
                // stora bokstäver rättas sist, när det är klart att avsnittet ska sparas. Namnen hämtas ur referensen.
                bool caps = Casing.IsCapsText(output), capsDone = false;
                if (caps && !o.FixCaps) notes.Add("Texten är skriven med bara stora bokstäver. Vill du ändra det: klicka Återställ avsnittet, kryssa i Rätta stora bokstäver och synka igen.");
                else if (caps)
                {
                    progress(98, "Rättar stora bokstäver…");
                    int nCaps, byClaude; string capsNote; bool capsProblem;
                    var capsRows = Enumerable.Range(0, output.Count).Where(i => Casing.IsCaps(output[i].Text)).ToList();
                    output = Casing.FixRows(output, capsRows, refIsText && hasText ? refc : null, o.CapsClaude, (p, s) => { ct.ThrowIfCancellationRequested(); progress(98, s); }, ct, out nCaps, out byClaude, out capsNote, out capsProblem);
                    ct.ThrowIfCancellationRequested();
                    capsDone = true;
                    notes.Add("Stora bokstäver rättade på " + nCaps + " rader. Kontrollera namnen." + (refIsText && hasText ? "" : " Referensen har ingen text att hämta namn ur, så ovanliga namn kan ha fått liten bokstav.") + (capsNote.Length > 0 ? " " + capsNote : ""));
                    // går Claude inte att använda (t.ex. gränsen är nådd) försöker kön inte igen för varje avsnitt
                    if (capsProblem) { o.CapsClaude = false; notes.Add("Resten av avsnitten i kön rättas med de egna reglerna."); }
                    Log.Info("Säsong " + it.Title + ": stora bokstäver, " + nCaps + " rader rättade, " + byClaude + " med Claude");
                }
                string wanted = it.OutputPath(o.Lang);
                string outPath = it.FreeOutputPath(o.Lang);   // skriver aldrig över en fil: finns den önskade redan får den nya ".synkad" i namnet
                if (outPath == null || MainForm.SamePath(outPath, it.RefPath)) throw new InvalidDataException("Det går inte att avgöra var undertexten ska sparas.");
                if (File.Exists(outPath)) throw new InvalidDataException("Filen " + Path.GetFileName(outPath) + " finns redan och skrivs inte över. Synka avsnittet igen.");
                int cp, replaced;
                byte[] bytes = SubStyle.FileBytes(outPath, Srt.WithMark(output), out cp, out replaced);
                res.Run = getRun();   // omgången skapas först när något ska sparas
                res.Entry = SeasonUndo.Write(res.Run, outPath, bytes, it.Title);
                bool good = q.Verdict == Verdict.Good && wrongEp == null && wrongLen == null && wrongOrig == null && !truncated && !split;
                res.State = unsure ? EpisodeState.Unsure : good ? EpisodeState.Good : EpisodeState.Check;
                res.Text = unsure ? "✖ Osäkert – sparad ändå" : good ? "✔ Bra – sparad" : "⚠ Kontrollera – sparad";
                if (capsDone) res.Text += ", stora bokstäver rättade";
                if (checkFailed) res.Text += ", utan Whisper-kontroll";
                if (origFailed) res.Text += ", utan originaltexten";
                detail.Add("Sparad: " + outPath);
                // filen som var i vägen: det önskade namnet, eller samma namn i det andra formatet (.srt och .ass)
                string old = File.Exists(wanted) ? wanted : Path.ChangeExtension(wanted, SubStyle.OtherExt(wanted));
                if (!MainForm.SamePath(outPath, wanted))
                {
                    res.OldPath = old;
                    res.Text += ", gamla filen kvar";   // syns på raden, inte bara i tipsrutan
                }
                if (!MainForm.SamePath(outPath, wanted))
                    detail.Add(Path.GetFileName(old) + " fanns redan och skrevs inte över. Spelaren visar därför båda texterna: välj den med \"synkad\" i namnet, eller ta bort den gamla filen själv (knappen Visa gamla filen).");
                if (unsure) detail.Add("Texten verkar inte passa " + (it.RefIsVideo ? "filmen" : "referensen") + ". Den kan höra till ett annat avsnitt eller en annan version. " +
                    "Den sparades ändå, eftersom Spara även osäkra avsnitt är ikryssad. Återställ avsnittet tar bort den.");
                else if (!good)
                    detail.Add(q.Sparse ? "Referensen har för lite text för att synken ska kunna bedömas. Öppna avsnittet i huvudfönstret och kontrollera några rader."
                        : "Synken är inte helt säker. Öppna avsnittet i huvudfönstret för att se de svaga ställena." + (refIsText ? "" : " Filmens ljud A+B i listan Referens är säkrare än A."));
                if (origHelps && !origFailed && res.State != EpisodeState.Good) detail.Add(OrigTipSaved);
                Log.Info("Säsong " + it.Title + ": sparad " + outPath + (res.Entry.Kept != null ? " (den gamla filen finns i " + res.Entry.Kept + ")" : ""));
            }
            if (wantMkv && res.Entry != null)
            {
                string mkvOut = MkvCopyPath(it.RefPath);
                string err = Mux(it.RefPath, output, o.Lang, mkvOut, (p, s) => report(50 + p / 2, s), ct);
                if (err == null)
                {
                    res.MkvEntry = SeasonUndo.RegisterCreated(res.Run, mkvOut, it.Title);
                    res.MkvRun = res.Run;
                    res.Text = res.Text.Replace("– sparad", SubStyle.Own ? "– ASS och MKV sparade" : "– SRT och MKV sparade");
                    detail.Add("MKV-kopia med undertexten inlagd: " + mkvOut);
                    Log.Info("Säsong " + it.Title + ": MKV skapad " + mkvOut);
                }
                else
                {
                    if (res.State == EpisodeState.Good) res.State = EpisodeState.Check;
                    res.Text = res.Text.Replace("– sparad", SubStyle.Own ? "– ASS sparad, ingen MKV" : "– SRT sparad, ingen MKV");
                    detail.Add(err);
                    Log.Info("Säsong " + it.Title + ": ingen MKV: " + err);
                }
            }
            detail.AddRange(notes);
            if (r.Meaning != null) detail.Add(r.Meaning.Summary());
            detail.Add("Referens: " + how + ".");
            detail.Add(r.Segments.Count > 1 ? "Flyttad olika mycket i " + r.Segments.Count + " delar." : "Förskjutning " + MainForm.FmtOffset(r.OffsetMs) + ".");
            detail.Add(MainForm.Fmt(Math.Floor(q.Matched * 1000) / 10, "0.#") + " % av raderna " + (refIsText ? "har referenstext samtidigt." : "ligger på tal i ljudet."));
            res.Detail = string.Join("\n", detail);
            report(100, "Klar");
            return res;
        }

        // Kopian av filmen med undertexten inlagd: "Filmnamn (Text Sync).mkv" bredvid filmen, samma namn som Lägg in i MKV… föreslår
        public static string MkvCopyPath(string film)
        {
            return Path.Combine(Path.GetDirectoryName(film), Path.GetFileNameWithoutExtension(film) + " (Text Sync).mkv");
        }

        // Knappen Lägg in i MKV… i fönstret Hel säsong: lägger in en redan sparad undertext (srtPath) i en kopia av filmen.
        // Returnerar null när kopian är skapad (entry = posten för återställning), annars en mening om varför den inte skapades.
        public static string MuxSaved(string film, string srtPath, string lang, string label, Func<UndoRun> getRun, Action<int, string> progress, CancellationToken ct, out UndoEntry entry, out UndoRun run)
        {
            entry = null; run = null;
            var cues = Markup.FixAll(Srt.Load(srtPath));
            if (cues.Count == 0) return "MKV-kopian skapades inte: undertexten " + Path.GetFileName(srtPath) + " innehåller inga repliker.";
            string outPath = MkvCopyPath(film);
            string err = Mux(film, cues, lang, outPath, progress, ct, srtPath);
            if (err != null) { Log.Info("Säsong " + label + ": ingen MKV: " + err); return err; }
            run = getRun();
            entry = SeasonUndo.RegisterCreated(run, outPath, label);
            Log.Info("Säsong " + label + ": MKV skapad " + outPath + " av " + srtPath);
            return null;
        }

        // Lägger in undertexten i en kopia av filmen med mkvmerge (MKVToolNix). Originalfilmen ändras aldrig, och en fil som redan finns skrivs aldrig över.
        // Returnerar null när kopian är skapad, annars en mening om varför den inte skapades. Avbrott kastar OperationCanceledException.
        static string Mux(string film, List<Cue> cues, string lang, string outPath, Action<int, string> progress, CancellationToken ct, string saved = null)
        {
            string exe = MainForm.FindMkvMergePublic();
            if (exe == null) return "MKV-kopian skapades inte: MKVToolNix är inte installerat.";
            if (MainForm.SamePath(film, outPath) || Path.GetFileNameWithoutExtension(film).EndsWith(" (Text Sync)", StringComparison.OrdinalIgnoreCase))
                return "MKV-kopian skapades inte: filmen är redan en kopia från Text Sync.";
            if (File.Exists(outPath)) return "MKV-kopian finns redan och skrevs inte över: " + Path.GetFileName(outPath) + ". Ta bort den filen om den ska göras om.";
            long size = new FileInfo(film).Length;
            try
            {
                var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(outPath)));
                long need = size + 200L * 1024 * 1024;
                if (drive.IsReady && drive.AvailableFreeSpace < need)
                    return "MKV-kopian skapades inte: det finns för lite plats på " + drive.Name + " (behövs " + MainForm.Fmt(need / 1073741824.0, "0.0") + " GB, ledigt " + MainForm.Fmt(drive.AvailableFreeSpace / 1073741824.0, "0.0") + " GB).";
            }
            catch { }   // t.ex. nätverkssökväg: hoppa över kontrollen
            List<MkvTrack> tracks = new List<MkvTrack>();
            if (MainForm.IsMkv(film)) using (var f = new MkvFile(film)) tracks = f.Tracks;
            string tmp = Path.Combine(Path.GetTempPath(), "TextSync_" + Guid.NewGuid().ToString("N") + (saved == null ? SubStyle.Ext : SubStyle.IsAss(saved) ? ".ass" : ".srt"));
            string part = outPath + ".part";
            var log = new System.Text.StringBuilder();
            int code = -1;
            try
            {
                if (SubStyle.IsAss(saved)) File.Copy(saved, tmp);   // en redan sparad ASS-fil läggs in som den är, med utseendet den har
                else SubStyle.SaveTemp(tmp, Srt.WithMark(cues));   // MKV kräver UTF-8, oavsett hur SRT-filen sparas
                string args = MainForm.BuildMuxArgs(tracks, film, part, lang, tmp);
                Log.Info("mkvmerge " + args);
                var psi = new System.Diagnostics.ProcessStartInfo(exe, args) { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true, StandardOutputEncoding = System.Text.Encoding.UTF8 };
                using (var p = System.Diagnostics.Process.Start(psi))
                using (ct.Register(() => { try { if (!p.HasExited) p.Kill(); } catch { } }))
                {
                    string line;
                    while ((line = p.StandardOutput.ReadLine()) != null)
                    {
                        var m = System.Text.RegularExpressions.Regex.Match(line, @"#GUI#progress\s+(\d+)%");
                        if (m.Success) progress(int.Parse(m.Groups[1].Value), "Lägger in undertexten i en kopia av filmen… " + m.Groups[1].Value + " %");
                        else if (line.StartsWith("#GUI#error") || line.StartsWith("#GUI#warning")) log.AppendLine(line.Substring(5));
                    }
                    p.WaitForExit();
                    code = p.ExitCode;
                }
                ct.ThrowIfCancellationRequested();
                if (code != 0 && code != 1)
                {
                    Log.Error("mkvmerge misslyckades (kod " + code + "):\r\n" + log, null);
                    return "MKV-kopian skapades inte: mkvmerge misslyckades. Mer står i loggen (Hjälp → loggmapp).";
                }
                if (code == 1) Log.Info("mkvmerge-varningar:\r\n" + log);
                if (File.Exists(outPath)) return "MKV-kopian finns redan och skrevs inte över: " + Path.GetFileName(outPath) + ".";
                File.Move(part, outPath);
                return null;
            }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                try { if (File.Exists(part)) File.Delete(part); } catch { }   // bara programmets egen halvfärdiga fil
            }
        }
    }
}

// Text Sync - läser texten i bildbaserade undertexter (PGS och VobSub) med textigenkänningen som finns i Windows 10 och 11.
// Inget laddas ner och inget lämnar datorn. Saknas igenkänning för språket används ändå tiderna, som är det synken behöver.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace TextSync
{
    public class PgsText
    {
        public List<Cue> Cues = new List<Cue>();
        public bool HasText;      // false = bara tiderna är lästa, raderna är tomma platshållare
        public bool Truncated;    // filmen var ofullständig
        public int Unread;        // bilder där ingen text hittades
        public string Claude;     // vad Claude gjorde, eller varför det inte gick (null = inte använd)
        public bool TimesOnly;    // användaren valde att bara använda tiderna
        public string OtherLang;  // texten är läst med ett annat språks igenkänning (null = rätt språk)
        public string Problem;    // varför texten inte gick att läsa (null = den gick att läsa)
        public string Info
        {
            get
            {
                return TimesOnly ? "bara tiderna i bildtexten, som du har valt" : !HasText ? "bara tiderna ur bildtexten, texten gick inte att läsa"
                    : "text läst ur bilder" + (Unread > 0 ? ", " + Unread + (Unread == 1 ? " bild" : " bilder") + " gick inte att läsa" : "") + (OtherLang != null ? ", " + OtherLang : "") + (Claude != null ? " (" + Claude + ")" : "");
            }
        }
    }

    // Val i referenslistan: hur en bildbaserad undertext används. Track = null betyder en .sup-fil.
    // Tider och text ur en film är spåret självt (MkvTrack), och kontroll mot talet är TextCheckOption.
    public class PgsOption
    {
        public MkvTrack Track;
        public bool TimesOnly;
        public override string ToString() { return (Track != null ? Track + "  – " : "Bildtext – ") + (TimesOnly ? "bara tiderna" : "tider och text"); }
    }

    public static class Ocr
    {
        public const string Placeholder = "(bildtext)";
        static readonly string CacheDir = Path.Combine(Log.Dir, "cache");
        const int CacheVersion = 2;   // höjs när läsningen ändras, så att gamla resultat inte används

        // Språk som skrivs med andra alfabet än det latinska: de kan bara läsas med rätt språk installerat i Windows
        static readonly HashSet<string> NonLatin = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "rus","ru","ukr","uk","bul","bg","srp","sr","mac","mkd","mk","gre","ell","el","heb","he","ara","ar","per","fas","fa","hin","hi","tha","th",
            "chi","zho","zh","yue","jpn","ja","kor","ko","tam","ta","tel","te","ben","bn","geo","kat","ka","arm","hye","hy" };

        static readonly Dictionary<string, string> Bcp = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            {"eng","en"},{"swe","sv"},{"nor","nb"},{"nob","nb"},{"no","nb"},{"dan","da"},{"fin","fi"},{"ger","de"},{"deu","de"},{"fre","fr"},{"fra","fr"},
            {"spa","es"},{"ita","it"},{"dut","nl"},{"nld","nl"},{"pol","pl"},{"por","pt"},{"rus","ru"},{"jpn","ja"},{"chi","zh"},{"zho","zh"},{"kor","ko"},
            {"tur","tr"},{"cze","cs"},{"ces","cs"},{"gre","el"},{"ell","el"},{"hun","hu"},{"ukr","uk"},{"bul","bg"},{"ara","ar"},{"rum","ro"},{"ron","ro"} };

        // Igenkänningen för språket, annars en för ett annat språk med latinska bokstäver. null = går inte att läsa på den här datorn.
        static OcrEngine Engine(string lang)
        {
            string code = (lang ?? "").Split('-')[0], bcp;
            if (!Bcp.TryGetValue(code, out bcp)) bcp = code;
            var all = OcrEngine.AvailableRecognizerLanguages.ToList();
            var hit = all.FirstOrDefault(l => string.Equals(l.LanguageTag.Split('-')[0], bcp, StringComparison.OrdinalIgnoreCase));
            if (hit == null && !NonLatin.Contains(code)) hit = all.FirstOrDefault(l => !NonLatin.Contains(l.LanguageTag.Split('-')[0]));
            return hit == null ? null : OcrEngine.TryCreateFromLanguage(hit);
        }

        // Språkkoden till ett filnamn: eng → en
        public static string ShortLang(string lang)
        {
            string code = (lang ?? "").Split('-')[0], s;
            return Bcp.TryGetValue(code, out s) ? s : code.Length > 0 ? code : "und";
        }

        // Språket som texten läses med, t.ex. sv-SE. Anropas bara när Problem har sagt att det går.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static string EngineTag(string lang) { return Engine(lang).RecognizerLanguage.LanguageTag; }

        // null = texten går att läsa. Annars en förklaring till användaren om vad som saknas. Synken går att göra ändå, med bara tiderna.
        public static string Problem(string lang)
        {
            try
            {
                if (Engine(lang) != null) return null;
                string code = (lang ?? "").Split('-')[0];
                string which = NonLatin.Contains(code) ? MkvTrack.LanguageName(lang) : "svenska eller engelska";
                return "Windows saknar textigenkänning för " + which + ". Lägg till språket i Windows: Inställningar → Tid och språk → Språk och region → Lägg till ett språk. Ta med \"Optisk teckenläsning\" om det alternativet visas.";
            }
            catch (Exception ex)   // Windows 7 och 8.1 saknar funktionen helt
            {
                Log.Info("Textigenkänningen i Windows går inte att använda: " + ex.Message);
                return "Textigenkänningen finns bara i Windows 10 och 11. Det krävs en nyare version av Windows för att läsa bildtexten.";
            }
        }

        // Läser ett bildspår (PGS eller VobSub) ur en MKV eller en .idx-fil (track), eller en .sup-fil (track = null). Resultatet sparas, så att det går fort nästa gång.
        // timesOnly = läs aldrig texten, alla rader blir platshållare.
        // claude = Claude rättar läsfel efteråt (frivilligt, Inställningar). Går det inte används texten som den är.
        public static PgsText Read(string path, MkvTrack track, Action<int, string> progress, CancellationToken ct, bool claude = false, bool timesOnly = false)
        {
            string lang = track != null ? track.Language : "und";
            if (claude && !timesOnly)
            {
                var plain = Read(path, track, (p, s) => progress(p * 7 / 10, s), ct);
                if (!plain.HasText || plain.Truncated) return plain;
                string aiFile = CacheFile(path, track, EngineTag(lang)).Replace(".srt", ".claude.srt");
                try
                {
                    if (File.Exists(aiFile)) { var saved = Srt.Load(aiFile); if (saved.Count == plain.Cues.Count) { plain.Cues = saved; plain.Claude = "läsfel rättade med Claude"; return plain; } }
                }
                catch (Exception ex) { Log.Info("Den sparade rättade bildtexten kunde inte läsas: " + ex.Message); }
                var st = ClaudeCode.Check(ct);
                if (!st.Ready) { plain.Claude = "utan hjälp av Claude: " + st.Text.TrimEnd('.'); return plain; }
                string error; int changed;
                plain.Cues = ClaudeCode.FixOcr(plain.Cues, (p, s) => progress(70 + p * 3 / 10, s), ct, out changed, out error);
                plain.Claude = error != null ? "Claude kunde inte hjälpa till: " + error : "Claude rättade läsfel på " + changed + (changed == 1 ? " rad" : " rader");
                if (error == null) try { Srt.Save(aiFile, plain.Cues); } catch (Exception ex) { Log.Info("Den rättade bildtexten kunde inte sparas i cachen: " + ex.Message); }
                return plain;
            }
            string problem = timesOnly ? null : Problem(lang);
            bool canRead = !timesOnly && problem == null;
            string tag = canRead ? EngineTag(lang) : "";
            string cache = CacheFile(path, track, tag);
            var res = new PgsText { HasText = canRead, Problem = problem, TimesOnly = timesOnly };
            // engelska läses bra med vilket latinskt språk som helst. Andra språk har bokstäver som kan bli fel (ł, ñ, ß)
            string code2 = ShortLang(lang);
            if (canRead && code2 != "und" && code2 != "en" && !tag.StartsWith(code2, StringComparison.OrdinalIgnoreCase))
                res.OtherLang = MkvTrack.LanguageName(lang) + " saknas i Windows textigenkänning, så vissa bokstäver kan vara fel";
            if (File.Exists(cache))
            {
                try
                {
                    res.Cues = Srt.Load(cache);
                    res.Unread = canRead ? res.Cues.Count(c => c.Text == Placeholder) : 0;
                    if (res.Cues.Count > 0) return res;
                }
                catch (Exception ex) { Log.Info("Den sparade bildtexten kunde inte läsas: " + ex.Message); }
            }
            List<PgsPacket> packets;
            progress(0, "Läser bildtexten…");
            byte[] priv = track != null ? track.Private : null;
            if (track == null) packets = Pgs.ReadSup(path);
            else if (VobSub.IsIdx(path)) packets = VobSub.ReadPackets(path, track);
            else
                using (var f = new MkvFile(path))
                {
                    var t = f.Tracks.First(x => x.Number == track.Number);
                    priv = t.Private;
                    // tiderna i filmens andra bildspår sparas på samma gång: Whisper-kontrollen kan ha nytta av dem (OtherTimes)
                    var others = Others(f.Tracks, t.Number).Where(o => !File.Exists(CacheFile(path, o, ""))).ToList();
                    var all = f.ReadPackets(new[] { t }.Concat(others).ToList(), p => progress(p / 2, "Läser bildtexten ur filmen… " + p + " %"), () => ct.IsCancellationRequested);
                    packets = all[t.Number];
                    res.Truncated = f.Truncated;
                    if (!f.Truncated && !ct.IsCancellationRequested) foreach (var o in others) SaveTimes(path, o, all[o.Number]);
                }
            ct.ThrowIfCancellationRequested();
            var images = track != null && track.IsVobSub ? VobSub.Parse(packets, priv) : Pgs.Parse(packets);
            packets = null;
            var texts = new string[images.Count];
            if (canRead)
            {
                ReadImages(images, texts, lang, progress, ct);
                bool english = lang.StartsWith("en", StringComparison.OrdinalIgnoreCase) || ((track == null || ShortLang(lang) == "und") && LooksEnglish(texts));
                for (int i = 0; i < texts.Length; i++) texts[i] = Tidy(texts[i], english);
            }
            for (int i = 0; i < images.Count; i++)
            {
                bool ok = !string.IsNullOrWhiteSpace(texts[i]);
                if (!ok && canRead) res.Unread++;
                res.Cues.Add(new Cue(images[i].Start, images[i].End, ok ? texts[i] : Placeholder));
            }
            // nästan inget gick att läsa (t.ex. fel språk angivet i filmen): säg det, och använd bara tiderna
            if (canRead && res.Unread * 2 > res.Cues.Count)
            {
                res.HasText = false;
                res.Problem = "Texten i bilderna gick inte att läsa. Spåret kan ha ett annat språk än det som står i filmen, eller så fungerar textigenkänningen i Windows inte.";
            }
            Log.Info("Bildtext: " + path + (track != null ? " " + track : "") + ": " + res.Cues.Count + " undertexter, " + res.Info);
            if (!res.Truncated && res.HasText == canRead && res.Cues.Count > 0)   // också bara tiderna sparas: det är filmen som tar tid att läsa
                try { Directory.CreateDirectory(CacheDir); Srt.Save(cache, res.Cues); } catch (Exception ex) { Log.Info("Bildtexten kunde inte sparas i cachen: " + ex.Message); }
            return res;
        }

        // En egen metod: Windows 7 och 8.1 saknar typerna, och då får Read inte nämna dem. En bild som inte går att läsa blir en oläst rad.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static void ReadImages(List<PgsCue> images, string[] texts, string lang, Action<int, string> progress, CancellationToken ct)
        {
            int done = 0, failed = 0;
            // en igenkänning per tråd. Några trådar räcker, så att datorn går att använda under tiden
            Parallel.ForEach(Enumerable.Range(0, images.Count), new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Math.Min(6, Environment.ProcessorCount / 2)), CancellationToken = ct },
                () => Engine(lang),
                (i, state, engine) =>
                {
                    try
                    {
                        // fungerar igenkänningen inte alls provas inte resten: då används bara tiderna
                        var g = Volatile.Read(ref failed) < 20 ? images[i].Render() : null;
                        texts[i] = g == null ? null : RecognizeSure(engine, g);
                    }
                    catch (Exception ex)
                    {
                        if (Interlocked.Increment(ref failed) <= 3) Log.Info("En bild gick inte att läsa: " + ex.Message);
                    }
                    int n = Interlocked.Increment(ref done);
                    if (n % 20 == 0) progress(50 + 50 * n / images.Count, "Läser texten i bilderna… " + n + " av " + images.Count);
                    return engine;
                }, engine => { });
            if (failed >= 20) Array.Clear(texts, 0, texts.Length);
        }

        // Bildspåren som kan hjälpa Whisper-kontrollen: inte spåret som kontrolleras och inte tvingade (de har bara några få rader).
        // Högst två, så att en Blu-ray med tjugo språk inte fyller minnet
        static List<MkvTrack> Others(List<MkvTrack> tracks, ulong number)
        {
            return tracks.Where(t => t.IsSubtitle && t.IsImage && !t.Forced && t.Number != number).Take(2).ToList();
        }

        static List<Cue> SaveTimes(string path, MkvTrack t, List<PgsPacket> packets)
        {
            var cues = new List<Cue>();
            try
            {
                cues = (t.IsVobSub ? VobSub.Parse(packets, t.Private) : Pgs.Parse(packets)).Select(i => new Cue(i.Start, i.End, Placeholder)).ToList();
                Directory.CreateDirectory(CacheDir);
                if (cues.Count > 0) Audio.SaveWhole(CacheFile(path, t, ""), cues);
            }
            catch (Exception ex) { Log.Info("Tiderna i " + t + " kunde inte läsas eller sparas: " + ex.Message); }
            return cues;
        }

        // Tiderna i filmens bildspår utom spåret number (0 = alla). Tom lista om det inte finns några eller om de inte går att läsa
        public static List<List<Cue>> OtherTimes(string path, ulong number, Action<int, string> progress, CancellationToken ct)
        {
            var res = new List<List<Cue>>();
            if (!MainForm.IsMkv(path)) return res;
            try
            {
                using (var f = new MkvFile(path))
                {
                    var left = new List<MkvTrack>();
                    foreach (var t in Others(f.Tracks, number))
                    {
                        string cache = CacheFile(path, t, "");
                        if (File.Exists(cache)) res.Add(Srt.Load(cache)); else left.Add(t);
                    }
                    if (left.Count > 0)
                    {
                        var all = f.ReadPackets(left, p => progress(p, "Läser tiderna i filmens bildtext… " + p + " %"), () => ct.IsCancellationRequested);
                        ct.ThrowIfCancellationRequested();
                        if (!f.Truncated) foreach (var t in left) res.Add(SaveTimes(path, t, all[t.Number]));
                    }
                }
            }
            catch (Exception ex)
            {
                if (ex is OperationCanceledException || ct.IsCancellationRequested) throw;
                Log.Info("Tiderna i filmens bildtext gick inte att läsa, kontrollen görs utan dem: " + ex.Message);
            }
            return res.Where(c => c.Count > 0).ToList();
        }

        static string CacheFile(string path, MkvTrack track, string engine)
        {
            var fi = new FileInfo(path);
            string key = CacheVersion + "|" + fi.FullName.ToLowerInvariant() + "|" + fi.Length + "|" + fi.LastWriteTimeUtc.Ticks + "|" + (track != null ? track.Number + track.Language : "sup") + "|" + engine;
            using (var sha = SHA256.Create())
                return Path.Combine(CacheDir, "pgs_" + BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key)), 0, 12).Replace("-", "").ToLowerInvariant() + ".srt");
        }

        // Väntar in ett anrop till Windows. Körs aldrig på gränssnittets tråd.
        static T Wait<T>(IAsyncOperation<T> op)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (op.Status == AsyncStatus.Started)
            {
                if (sw.ElapsedMilliseconds > 30000) { op.Cancel(); throw new TimeoutException("Textigenkänningen i Windows svarade inte."); }
                Thread.Sleep(1);
            }
            return op.GetResults();   // kastar om anropet misslyckades
        }

        // Bara för testerna: läser en bild med första bästa språk
        internal static string RecognizeAny(GrayImage g) { return RecognizeSure(Engine("sv"), g); }

        // Igenkänningen missar ofta ensamma korta ord ("Hey.", "No."). Då provas bilden igen två gånger bredvid sig själv,
        // och bara den vänstra kopian används.
        static string RecognizeSure(OcrEngine engine, GrayImage g)
        {
            string s = Recognize(engine, g, int.MaxValue);
            if (!string.IsNullOrWhiteSpace(s) || g.Width > 1200) return s;
            var d = new GrayImage { Width = g.Width * 2 + 200, Height = g.Height + 160 };
            d.Pixels = new byte[d.Width * d.Height];
            for (int i = 0; i < d.Pixels.Length; i++) d.Pixels[i] = 255;
            for (int y = 0; y < g.Height; y++)
            {
                System.Buffer.BlockCopy(g.Pixels, y * g.Width, d.Pixels, (y + 80) * d.Width + 80, g.Width);
                System.Buffer.BlockCopy(g.Pixels, y * g.Width, d.Pixels, (y + 80) * d.Width + 80 + g.Width, g.Width);
            }
            return Recognize(engine, d, 80 + g.Width - 12);
        }

        static string Recognize(OcrEngine engine, GrayImage g, int maxLeft)
        {
            if (g.Width > OcrEngine.MaxImageDimension || g.Height > OcrEngine.MaxImageDimension) g = Half(g);
            var w = new DataWriter();
            w.WriteBytes(g.Pixels);
            using (var bmp = SoftwareBitmap.CreateCopyFromBuffer(w.DetachBuffer(), BitmapPixelFormat.Gray8, g.Width, g.Height))
                return Join(Wait(engine.RecognizeAsync(bmp)), maxLeft);
        }

        static GrayImage Half(GrayImage g)
        {
            var h = new GrayImage { Width = g.Width / 2, Height = g.Height / 2 };
            h.Pixels = new byte[h.Width * h.Height];
            for (int y = 0; y < h.Height; y++)
                for (int x = 0; x < h.Width; x++)
                {
                    int a = 2 * y * g.Width + 2 * x;
                    h.Pixels[y * h.Width + x] = (byte)((g.Pixels[a] + g.Pixels[a + 1] + g.Pixels[a + g.Width] + g.Pixels[a + g.Width + 1]) / 4);
                }
            return h;
        }

        // Orden sorteras i rader efter läget i bilden: igenkänningen delar ibland en rad i flera delar, t.ex. efter ett replikstreck
        static string Join(OcrResult r, int maxLeft)
        {
            var rows = new List<Tuple<double, double, List<Tuple<double, string>>>>();   // överkant, underkant, orden
            foreach (var l in r.Lines)
            {
                var ws = l.Words.Where(x => x.BoundingRect.Left < maxLeft).ToList();
                if (ws.Count == 0) continue;
                double top = ws.Min(x => x.BoundingRect.Top), bottom = ws.Max(x => x.BoundingRect.Bottom);
                var into = rows.FirstOrDefault(q => Math.Min(q.Item2, bottom) - Math.Max(q.Item1, top) > 0.5 * Math.Min(q.Item2 - q.Item1, bottom - top));
                if (into == null) { into = Tuple.Create(top, bottom, new List<Tuple<double, string>>()); rows.Add(into); }
                foreach (var x in ws) into.Item3.Add(Tuple.Create(x.BoundingRect.Left, x.Text));
            }
            return string.Join("\n", rows.OrderBy(q => q.Item1).Select(q => string.Join(" ", q.Item3.OrderBy(x => x.Item1).Select(x => x.Item2))));
        }

        internal static bool LooksEnglish(IEnumerable<string> texts)
        {
            int en = 0, all = 0;
            foreach (var t in texts.Where(x => x != null)) { all++; if (Regex.IsMatch(t, @"\b(the|you|and|what|is)\b", RegexOptions.IgnoreCase)) en++; }
            return all > 0 && en * 4 > all;
        }

        // Vanliga fel i igenkänningen som går att rätta säkert
        public static string Tidy(string s, bool english)
        {
            if (string.IsNullOrEmpty(s)) return s;
            s = s.Replace('|', 'I');
            s = Regex.Replace(s, @"[ \t]+", " ");
            s = Regex.Replace(s, @" +([,.!?;:…])(?=\s|$|[.""”])", "$1");
            s = Regex.Replace(s, @"(?<=\p{L}) ?['’´`] ?(?=(?:s|t|m|d|ll|re|ve|II|Il|lI)\b)", "'");
            s = Regex.Replace(s, @"(?<=\p{Lu})l(?=\p{Lu})", "I");                       // POLlCE
            s = Regex.Replace(s, @"(?<=\p{Ll})I(?=\p{Ll})", "l");                       // peopIe
            s = Regex.Replace(s, @"(?m)^_ ?(?=\S)", "- ");   // replikstreck
            s = Regex.Replace(s, @"(?m)^(-? ?\p{Lu}[\p{Lu}\d .']{2,})(?:t|[^\p{L}\d\s.,!?:;'""\-)\]]\.?)$", "$1:");   // talarnamn på egen rad: MURPHYt → MURPHY:
            s = Regex.Replace(s, @"(?<![\p{L}\d/<:.])[\p{L}'’]*/[\p{L}/'’]*", m => Slash(m.Value));   // kursivt l: ta/ked, Al/
            if (english)
            {
                s = Regex.Replace(s, @"(?<=\b[Ii]['’])rn\b", "m");                               // I'rn
                s = Regex.Replace(s, @"\b([Ii]t|[Ll]et)ts\b", "$1's");                          // Itts, Letts
                s = Regex.Replace(s, @"(?<![\p{L}\d'’])lt(?=['’ ])", "It");                      // lt's, lt was
                s = Regex.Replace(s, @"(?<![\p{L}\d.,:$#-])1(?= (?:am|was|want|know|can|can't|could|couldn't|have|haven't|had|got|get|don't|didn't|do|did|think|thought|will|won't|would|wouldn't|should|need|love|like|just|mean|guess|said|told|see|saw|feel|hope|swear|promise|never|really|gotta)\b)", "I");
                s = Regex.Replace(s, @"(?<=\p{Ll} )W(?=(?:ith|hat|hen|here|hy|ho|as|ere|ould|ant|e|hich)\b)", "w");                             // stort och litet w ser likadana ut
                s = Regex.Replace(s, @"(?<![\p{L}\d'’])[l1](?=['’](?:m|d|ll|ve|II|Il|lI)\b)", "I");   // l'm, 1'll
                s = Regex.Replace(s, @"(?<![\p{L}\d'’.,:])l(?![\p{L}\d'’])", "I");             // l know
                s = Regex.Replace(s, @"(?<=\p{L}')(?:II|Il|lI)\b", "ll");                      // I'II
            }
            return s.Trim();
        }

        static readonly HashSet<string> RealSlash = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "and/or", "och/eller", "he/she", "she/he", "his/her", "him/her", "he/him", "she/her", "on/off", "up/down", "in/out", "in/ut", "upp/ner", "if/when", "kr/st", "tv/pc", "his/hers", "me/you", "you/me", "us/them", "av/på", "yes/no", "ja/nej", "w/o", "w/", "c/o", "km/h", "m/s", "n/a", "a/c", "b/w" };

        // Snedstreck inne i ett ord är oftast ett kursivt l. Är båda delarna egna ord (mamma/pappa) får det stå kvar.
        static string Slash(string w)
        {
            var part = w.Split('/');
            if (w.Trim('/').Length == 0 || RealSlash.Contains(w) || (part.Length == 2 && part[0].Length > 2 && part[1].Length > 2)) return w;
            if (!w.Any(char.IsLower)) return w;
            return w.Replace('/', 'l');
        }
    }
}

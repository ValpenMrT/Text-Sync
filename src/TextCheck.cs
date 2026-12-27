// Text Sync - kontrollerar ett textspår (t.ex. engelska) mot det Whisper hör i ljudet, ord för ord,
// och rättar de delar av textspåret som inte går i takt med ljudet.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace TextSync
{
    // Val i referenslistan: textspår + kontroll med Whisper
    public class TextCheckOption
    {
        public MkvTrack Track;
        public int AudioIndex;
        public override string ToString() { return Track + "  + Whisper-kontroll"; }
    }

    // Val i referenslistan: separat SRT på filmens originalspråk (t.ex. engelska) + kontroll med Whisper
    public class OrigSrtOption
    {
        public string Path;
        public List<Cue> Cues;
        public int AudioIndex;
        public override string ToString() { return "Separat SRT: " + System.IO.Path.GetFileName(Path) + "  + Whisper-kontroll"; }
    }

    // En rättning: Lines rader flyttade OffsetMs. First = den första av dem. Raderna behöver inte ligga i följd i filen
    public class CheckedRegion { public double FromMs, ToMs, OffsetMs; public int Lines, First; }

    public class TextCheckResult
    {
        public List<Cue> Corrected;           // textspåret med rättade tider
        public int Lines, Anchored, Confirmed; // antal rader / rader med ankare / ankare som stämde (±1 s)
        public List<CheckedRegion> Regions = new List<CheckedRegion>();
        public int Rejected;                  // rättningar som togs tillbaka, eftersom raderna passade talet i ljudet sämre efteråt
        public int ByImage;                   // rader som rättades först med hjälp av tiderna i filmens bildtext
        public bool Split;                    // spåret går i otakt på ett sätt som inte går att förklara med några förskjutna delar: inget är rättat
        public double MedianAbsMs;            // typisk avvikelse där det stämde
        public List<KeyValuePair<double, double>> Anchors = new List<KeyValuePair<double, double>>(); // (tid, avvikelse) för felsökning
        public string Summary() { return Summary("textspåret"); }
        public string Summary(string what)
        {
            if (Anchored < 10) return "Whisper hittade för få gemensamma ord för att kunna kontrollera " + what + " (annat språk?) – " + what + " används oförändrat.";
            if (Split) return "Whisper-kontroll: delar av " + what + " går inte i takt med talet, men det gick inte att avgöra hur mycket. Inget rättades, så granska resultatet eller synka mot filmens ljud i stället.";
            var sb = new StringBuilder();
            sb.Append("Whisper-kontroll: " + Anchored + " av " + Lines + " rader jämförda, " + Math.Round(100.0 * Confirmed / Anchored) + " % inom 1 s");
            if (Regions.Count == 0) sb.Append(" – " + what + " går i takt med ljudet.");
            else
            {
                sb.Append(" – " + Regions.Sum(r => r.Lines) + " rader rättade i " + Regions.Count + " avsnitt: ");
                sb.Append(string.Join(", ", Regions.Take(6).Select(r => Srt.FormatTime(r.FromMs).Substring(0, 8) + "–" + Srt.FormatTime(r.ToMs).Substring(0, 8) + " " +
                    (r.OffsetMs >= 0 ? "+" : "−") + (Math.Abs(r.OffsetMs) / 1000).ToString("0.0", CultureInfo.GetCultureInfo("sv-SE")) + " s")));
                if (Regions.Count > 6) sb.Append(" …");
                if (ByImage > 0) sb.Append(". " + ByImage + (ByImage == 1 ? " rad" : " rader") + " rättades med hjälp av tiderna i filmens bildtext");
            }
            return sb.ToString();
        }
    }

    public static class TextCheck
    {
        static readonly Regex Tags = new Regex(@"<[^>]*>|\{[^}]*\}|\[[^\]]*\]|\([^)]*\)");
        static readonly Regex NonWord = new Regex(@"[^\p{L}\p{Nd}]+");

        public static string[] Words(string text)
        {
            string t = Tags.Replace(text ?? "", " ").ToLowerInvariant().Replace("'", "").Replace("’", "");
            return NonWord.Split(t).Where(w => w.Length > 0).ToArray();
        }

        const double Window = 60000;   // sök ±60 s runt textspårets tid

        public static TextCheckResult Check(List<Cue> track, List<Cue> whisperWords) { return Check(track, whisperWords, null); }
        public static TextCheckResult Check(List<Cue> track, List<Cue> whisperWords, List<Iv> speech, List<List<Cue>> images = null) { return Check(track, whisperWords, speech, false, CancellationToken.None, images); }

        // Kontrollen av filmens egen text, samma i huvudfönstret och Hel säsong. Talet i ljudet läses alltid när det finns något
        // att jämföra (det tar upp till en minut för en lång film): korta fel går inte att avgöra utan det. Mätt på tre filmer
        // rättas 4–9 procentenheter färre rader i fel under 30 s om talet bara läses när orden ensamma räcker till en rättning.
        // Ställena där radens ord inte hördes lyssnar Whisper på en gång till, och filmens andra bildspår får hjälpa till med sina tider.
        // language = språket som Whisper hörde, checkedTrack = numret på spåret som kontrolleras (det kan inte vittna om sig självt)
        public static TextCheckResult CheckFilm(List<Cue> track, List<Cue> words, string path, int audioIndex, Action<int, string> progress, CancellationToken ct, string language = "", ulong checkedTrack = 0)
        {
            var res = Check(track, words, null, true, ct);   // bara ankarna: finns det något att jämföra?
            if (res.Anchored >= 10 && !res.Split)
            {
                Action<int, string> prog = (p, s) => { ct.ThrowIfCancellationRequested(); progress(p, s); };
                List<Iv> speech = null;
                try
                {
                    var sp = Audio.GetReference(path, new AudioRefOption { Mode = AudioMode.Speech, AudioIndex = audioIndex }, (p, s) => prog(p * 20 / 100, s), ct);
                    speech = sp.Cues.Select(c => new Iv(c.Start, c.End)).ToList();
                }
                catch (Exception ex)
                {
                    // Går talet inte att läsa klarar sig en text som orden ensamma inte vill ändra utan det, som förut.
                    // En rättning görs däremot aldrig utan att ha prövats mot talet
                    if (ex is OperationCanceledException || ct.IsCancellationRequested) throw;
                    res = Check(track, words, null, false, ct);
                    if (res.Regions.Count > 0) throw;
                    Log.Error("Whisper-kontroll: talet i ljudet gick inte att läsa. Orden ensamma ger ingen rättning, så texten används oförändrad", ex);
                }
                if (speech != null)
                {
                    var images = Ocr.OtherTimes(path, checkedTrack, (p, s) => prog(20 + p * 20 / 100, s), ct);
                    words = ListenAgain(track, words, path, audioIndex, language, (p, s) => prog(40 + p * 55 / 100, s), ct);
                    prog(96, "Jämför texten med ljudet…");
                    res = Check(track, words, speech, false, ct, images);
                }
                if (res.Regions.Count + res.Rejected > 0)
                    Log.Info("Whisper-kontroll: " + res.Regions.Count + " rättningar, " + res.ByImage + " rader med hjälp av bildtexten, " + res.Rejected + " togs tillbaka eftersom raderna passade talet i ljudet sämre efteråt");
            }
            res.Corrected = res.Corrected.OrderBy(c => c.Start).ToList();   // rättade avsnitt kan hamna i fel ordning
            return res;
        }

        // Whispers ord och det som hörs när ställena i Unheard spelas upp en gång till. Går det inte används orden som de är
        public static List<Cue> ListenAgain(List<Cue> track, List<Cue> words, string path, int audioIndex, string language, Action<int, string> progress, CancellationToken ct)
        {
            var spans = Unheard(track, words);
            if (spans.Count == 0) return words;
            try { return AddHeard(words, Audio.GetWordsAgain(path, audioIndex, spans, language, progress, ct)); }
            catch (Exception ex)
            {
                if (ex is OperationCanceledException || ct.IsCancellationRequested) throw;
                Log.Error("Whisper-kontroll: den andra lyssningen gick inte att göra. Den första används ensam", ex);
                return words;
            }
        }

        // Ställena där mindre än hälften av radens ord hördes inom raden, med AgainPad på var sida
        public static List<Iv> Unheard(List<Cue> track, List<Cue> words)
        {
            var heard = words.SelectMany(c => Words(c.Text).Select(w => new KeyValuePair<double, string>(c.Start, w))).OrderBy(h => h.Key).ToList();
            var at = heard.Select(h => h.Key).ToArray();
            var res = new List<Iv>();
            foreach (var c in track.OrderBy(c => c.Start))
            {
                var w = Words(c.Text); if (w.Length == 0) continue;
                var near = new HashSet<string>();
                for (int k = LowerBound(at, c.Start - 700); k < at.Length && at[k] <= c.End + 700; k++) near.Add(heard[k].Value);
                if (w.Count(near.Contains) * 2 >= w.Length) continue;
                double a = Math.Max(0, c.Start - AgainPad), b = c.End + AgainPad;
                if (res.Count > 0 && a <= res[res.Count - 1].E + 1000) res[res.Count - 1] = new Iv(res[res.Count - 1].S, Math.Max(b, res[res.Count - 1].E));
                else res.Add(new Iv(a, b));
            }
            return res;
        }

        // Ett ord som redan hördes inom en sekund läggs inte till en gång till
        public static List<Cue> AddHeard(List<Cue> words, List<Cue> again)
        {
            var have = words.SelectMany(c => Words(c.Text).Select(w => new KeyValuePair<string, double>(w, c.Start))).ToLookup(v => v.Key, v => v.Value);
            return words.Concat(again.Where(c => { var w = Words(c.Text); return w.Length > 0 && !w.Any(q => have[q].Any(s => Math.Abs(s - c.Start) < 1000)); })).ToList();
        }

        // Två steg: först rättar orden och talet ensamma, sedan får tiderna i filmens andra bildspår (images) hjälpa till med det som är
        // kvar. I ett enda steg skulle ett bildspår med samma fel som texten hindra rättningen: då rättades 38 % i stället för 87 % (17 Again)
        static TextCheckResult Check(List<Cue> track, List<Cue> whisperWords, List<Iv> speech, bool anchorsOnly, CancellationToken ct, List<List<Cue>> images = null)
        {
            var res = Pass(track, whisperWords, speech, anchorsOnly, ct, null);
            if (images == null || images.Count == 0 || speech == null || speech.Count == 0 || anchorsOnly || res.Split || res.Anchored < 10) return res;
            var order = Enumerable.Range(0, res.Corrected.Count).OrderBy(i => res.Corrected[i].Start).ToArray();
            var more = Pass(order.Select(i => res.Corrected[i]).ToList(), whisperWords, speech, false, ct, images);
            if (more.Split || more.Regions.Count == 0) return res;
            for (int k = 0; k < order.Length; k++) res.Corrected[order[k]] = more.Corrected[k];
            foreach (var r in more.Regions) { r.First = order[r.First]; res.ByImage += r.Lines; }
            res.Regions = res.Regions.Concat(more.Regions).OrderBy(r => r.FromMs).ToList();
            res.Rejected += more.Rejected;
            return res;
        }

        // speech = taldetekteringens avsnitt (A) eller null: med dem vägs talet i ljudet in i varje rättning (Solve), och en
        // rättning som talet säger emot tas tillbaka (Refuted).
        // Varje rad väger ihop allt som talar för eller emot en förskjutning: var Whisper hörde radens ord, hur raden passar talet,
        // och hur den hamnar bland grannarna. Rader som talar för samma förskjutning bildar en rättning, se Solve.
        // images = tiderna i filmens andra bildspår, eller null (se Witness).
        // anchorsOnly = bara ankarna och om spåret går att kontrollera (Anchored, Split): ingenting rättas
        static TextCheckResult Pass(List<Cue> track, List<Cue> whisperWords, List<Iv> speech, bool anchorsOnly, CancellationToken ct, List<List<Cue>> images)
        {
            // Whispers ord i tidsordning. Har en post flera ord fördelas de över postens tid. Ett ord som Whisper dragit ut över
            // en paus börjar för tidigt men slutar rätt (mätt på tre filmer), så ordets tid räknas högst MaxWord före dess slut
            var heard = new List<KeyValuePair<double, string>>(); var drawn = new HashSet<double>();
            foreach (var c in whisperWords)
            {
                var ws = Words(c.Text);
                double s = ws.Length == 1 ? Math.Max(c.Start, c.End - MaxWord) : c.Start;
                for (int k = 0; k < ws.Length; k++)
                {
                    double t = s + (c.End - s) * k / ws.Length;
                    heard.Add(new KeyValuePair<double, string>(t, ws[k]));
                    if (c.End - c.Start > LongWord * ws.Length) drawn.Add(t);
                }
            }
            heard = heard.OrderBy(h => h.Key).ToList();
            var wTime = heard.Select(h => h.Key).ToArray(); var wWord = heard.Select(h => h.Value).ToList();
            // Kring ett utdraget ord går Whispers tider inte att lita på: mätt på tre filmer ligger 7–15 % av de utdragna orden och
            // 3–13 % av deras närmaste grannar mer än 1,5 s fel, mot 0–3 % av orden minst fem steg bort. Så mycket får ordet väga
            var wTrust = new double[wTime.Length];
            for (int j = 0, last = -99; j < wTime.Length; j++) { if (drawn.Contains(wTime[j])) last = j; wTrust[j] = j - last; }
            for (int j = wTime.Length - 1, next = int.MaxValue / 2; j >= 0; j--)
            {
                if (drawn.Contains(wTime[j])) next = j;
                double far = Math.Min(wTrust[j], next - j);
                wTrust[j] = far >= 5 ? TrustFar : far >= 3 ? TrustMid : TrustNear;
            }

            var cues = track.OrderBy(c => c.Start).ToList();
            int n = cues.Count;
            var res = new TextCheckResult { Lines = n };
            var at = new List<int>(); var off = new List<double>();   // ankare: raden, och hur mycket senare Whisper hörde den (ms)
            var pos = FindAnchors(cues, wTime, wWord, at, off);
            for (int i = 0; i < at.Count; i++) res.Anchors.Add(new KeyValuePair<double, double>(cues[at[i]].Start, off[i]));
            res.Anchored = at.Count;
            res.Corrected = cues.Select(c => c.Clone()).ToList();
            if (at.Count < 10) return res;

            // Nivån för en text som går i takt: Whisper ligger 0,1–0,2 s tidigt. Medianen söks i flera steg, så att en text som
            // genomgående ligger en halv sekund före eller efter talet också hittar sin egen nivå
            double baseline = WhisperEarly;
            for (int pass = 0; pass < 4; pass++)
            {
                var close = off.Where(v => Math.Abs(v - baseline) <= 700).OrderBy(v => v).ToList();
                if (close.Count < 8) { baseline = WhisperEarly; break; }
                baseline = close[close.Count / 2];
            }
            var x = off.Select(v => v - baseline).ToArray();
            var level = Levels(x);
            res.Confirmed = x.Count(v => Math.Abs(v) <= 1000);
            var absOk = x.Select(v => Math.Abs(v)).Where(v => v <= 1000).OrderBy(v => v).ToList();
            res.MedianAbsMs = absOk.Count > 0 ? absOk[absOk.Count / 2] : 0;
            // förklarar nivåerna inte det mesta går det inte att lita på dem (t.ex. en annan version av filmen, eller fel bildfrekvens)
            if (Enumerable.Range(0, x.Length).Count(i => Math.Abs(x[i] - level[i]) <= 1000) < 0.6 * x.Length) { res.Split = true; return res; }
            if (anchorsOnly) return res;

            // så långt från ordens tid står en rad i den här filmen, mätt på raderna som går i takt
            double spread = Math.Max(250, Math.Min(500, res.MedianAbsMs / Math.Log(2)));
            var rows = Evidence(cues, wTime, wWord, wTrust, pos, baseline, spread);
            var sIv = speech != null && speech.Count > 0 ? SyncEngine.Merge(speech) : null;
            var sSt = sIv == null ? null : speech.Select(iv => iv.S).OrderBy(v => v).ToArray();
            if (sIv != null)
            {
                // texten kan genomgående ligga lite före eller efter talet: mät passformen mot talet därifrån
                double lead = Enumerable.Range(-6, 13).Select(k => k * 100.0)
                    .OrderByDescending(d => rows.Where(r => r.Voice == 1).Sum(r => SpeechFit(sIv, r.S + d, r.E + d))).ThenBy(d => Math.Abs(d)).First();
                sIv = sIv.Select(iv => new Iv(iv.S - lead, iv.E - lead)).ToArray();
                sSt = sSt.Select(v => v - lead).ToArray();
                foreach (var r in rows) r.S0 = SpeechFit(sIv, r.S, r.E);
            }

            Witness wit = null;
            if (images != null) foreach (var im in images.OrderByDescending(v => v.Count)) if ((wit = Witness.Make(im, rows)) != null) break;
            if (images != null && wit == null) return res;   // inget bildspår säger något: steget före har redan gjort resten
            if (wit != null) foreach (var r in rows) r.W0 = wit.Value(r.S);

            // Varje förskjutning över MinShift som någon rad talar tydligt för prövas kring den raden (och kring grannar som talar för samma)
            var seeds = new SortedDictionary<double, List<int>>();
            for (int i = 0; i < n; i++)
                foreach (double p in rows[i].Pk)
                {
                    double c = Math.Round(p / Step) * Step;
                    if (Math.Abs(c) <= MinShift || rows[i].Value(c, spread) - rows[i].V0 < SeedGain) continue;
                    List<int> l;
                    if (!seeds.TryGetValue(c, out l)) seeds[c] = l = new List<int>();
                    if (l.Count == 0 || l[l.Count - 1] != i) l.Add(i);
                }
            if (wit != null) wit.AddSeeds(rows, seeds);
            var lay = new Layout(rows);
            var found = new List<Block>();
            // Ett spår som är förskjutet nästan överallt ger flera hundra förskjutningar att pröva, och det kan ta en halv minut på en
            // kärna. De prövas därför samtidigt, och samlas i samma ordning som annars så att resultatet alltid blir detsamma
            var tasks = seeds.ToList(); var results = new List<Block>[tasks.Count];
            Parallel.For(0, tasks.Count, new ParallelOptions { CancellationToken = ct, MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, t =>
            {
                double c = tasks[t].Key; var idx = tasks[t].Value; var mine = results[t] = new List<Block>();
                for (int k = 0; k < idx.Count; k++)
                {
                    double pad = Around + Math.Abs(c), from = rows[idx[k]].S - pad, to = rows[idx[k]].S + pad;
                    var start = new List<int> { idx[k] };
                    for (; k + 1 < idx.Count && rows[idx[k + 1]].S - pad <= to; k++) { to = rows[idx[k + 1]].S + pad; start.Add(idx[k + 1]); }
                    // når rättningen ut till kanten av det prövade stycket prövas ett större
                    for (;;)
                    {
                        ct.ThrowIfCancellationRequested();
                        if (Solve(rows, LowerBound(rows, from), LowerBound(rows, to), c, start, spread, sIv, lay, wit, mine)) break;
                        from -= pad; to += pad; pad *= 2;
                    }
                }
            });
            foreach (var r in results) found.AddRange(r);

            // De starkaste först, och en rad rättas bara en gång
            var used = new bool[n]; var dead = new bool[n];   // dead: raden hör till en rättning som togs tillbaka
            var owner = new Block[n];                              // rättningen som raden hör till
            var queue = found.OrderByDescending(b => b.Gain).ToList();
            for (int q = 0; q < queue.Count; q++)
            {
                var b = queue[q];
                var busy = Elsewhere(b, found, used);
                if (busy != null || b.Rows.Any(i => used[i]))
                {
                    // En annan rättning har tagit, eller har bättre belägg för, några av raderna: det som är kvar ställer sig i kön
                    // efter vad det självt är värt
                    foreach (var part in Free(b, busy ?? used, dead))
                    {
                        int spot = q + 1;
                        while (spot < queue.Count && queue[spot].Gain >= part.Gain) spot++;
                        queue.Insert(spot, part);
                    }
                    continue;
                }
                // Raderna som låg om lott med de här prövades som om rättningen inte fanns: deras belägg gäller inte längre
                var taken = new List<int>();
                foreach (int i in b.Rows)
                {
                    taken.Add(i);
                    for (int j = LowerBound(rows, rows[i].S - MaxCue); j < n && rows[j].S < rows[i].E; j++) if (rows[j].E > rows[i].S) taken.Add(j);
                }
                foreach (int i in taken) used[i] = true;
                if (sIv != null && Refuted(b, rows, sIv, sSt)) { foreach (int i in taken) dead[i] = true; res.Rejected++; continue; }
                foreach (int i in b.Rows) owner[i] = b;
            }

            // Rader mellan två rättningar med samma förskjutning följer med, om inget talar för att de står rätt. Annars blir en lång
            // scen där Whisper inget hör kvar mitt i ett stort fel (60 rader i Underworld: Blood Wars)
            for (int i = 1; i < n; i++)
            {
                if (owner[i] != null || owner[i - 1] == null) continue;
                int end = i; while (end < n && owner[end] == null) end++;
                Block left = owner[i - 1], right = end < n ? owner[end] : null;
                if (right != null && right != left && Math.Abs(left.C - right.C) <= SameShift && (end - i) * GapShare <= Math.Max(left.Rows.Count, right.Rows.Count))
                {
                    var gap = new Block { C = left.C, Rows = Enumerable.Range(i, end - i).ToList() };
                    if (gap.Rows.All(j => !dead[j] && rows[j].V0 - rows[j].Value(gap.C, spread) < MinHeard) && (sIv == null || !Refuted(gap, rows, sIv, sSt)))
                        foreach (int j in gap.Rows) { owner[j] = left; left.Rows.Add(j); }
                }
                i = end;
            }
            foreach (var b in owner.Where(b => b != null).Distinct())
            {
                b.Rows.Sort();
                foreach (int i in b.Rows) { res.Corrected[i].Start += b.C; res.Corrected[i].End += b.C; }
                res.Regions.Add(new CheckedRegion { FromMs = b.Rows.Min(i => res.Corrected[i].Start), ToMs = b.Rows.Max(i => res.Corrected[i].End), OffsetMs = b.C, First = b.Rows[0], Lines = b.Rows.Count });
            }
            res.Regions = res.Regions.OrderBy(r => r.FromMs).ToList();
            return res;
        }

        // En rads belägg: var Whisper hörde radens ord, och hur raden passar talet där den står
        class Row
        {
            public double S, E;        // radens tid i filen
            public double Voice;       // hur mycket talet i ljudet säger om raden: 1 = repliker, SoundVoice för [ljud], 0 för musik
            public double[] Wt;        // ordens vikt: ovanliga ord väger tyngst
            public double[][] Dl, Tr;  // för varje ord: hur mycket senare Whisper hörde det (alla ställen inom fönstret, i ordning) och hur mycket tiden där är värd
            public double[] Pk, PkT;   // toppar: förskjutning och passform där (högst så mycket som det pålitligaste ordet är värt)
            public double V0, S0;      // belägget för att raden står rätt, och hur den passar talet där
            public double W0;          // hur raden passar bildtextens tider där den står (Witness)

            // Hur väl orden passar om raden flyttas c ms: summan över orden av vikten minus avståndet till närmaste ställe där ordet
            // hördes. trust = så mycket det pålitligaste av de orden är värt
            public double Fit(double c, out double trust)
            {
                double sum = 0; trust = 0;
                for (int q = 0; q < Wt.Length; q++)
                {
                    var d = Dl[q]; int k = LowerBound(d, c);
                    if (k == d.Length || k > 0 && c - d[k - 1] < d[k] - c) k--;
                    double near = Math.Abs(d[k] - c);
                    if (near < Wt[q] * Spread) { sum += Wt[q] - near / Spread; trust = Math.Max(trust, Tr[q][k]); }
                }
                return sum;
            }

            // Belägget för att raden ska flyttas c ms: styrkan i den bästa toppen, minus avståndet dit. En rad står sällan exakt
            // där dess ord hörs (spread), så en topp talar också för förskjutningar nära den
            public double Value(double c, double spread)
            {
                double top = 0;
                for (int k = LowerBound(Pk, c - TrustFar * spread); k < Pk.Length && Pk[k] < c + TrustFar * spread; k++)
                    top = Math.Max(top, PkT[k] - Math.Abs(Pk[k] - c) / spread);
                return top;
            }
        }

        static Row[] Evidence(List<Cue> cues, double[] times, List<string> heard, double[] trust, Dictionary<string, List<int>> pos, double baseline, double spread)
        {
            var rows = new Row[cues.Count];
            for (int i = 0; i < cues.Count; i++)
            {
                var w = Words(cues[i].Text);
                var r = rows[i] = new Row { S = cues[i].Start, E = cues[i].End, Voice = w.Length > 0 ? 1 : (cues[i].Text ?? "").IndexOfAny(new[] { '♪', '♫', '#' }) >= 0 ? 0 : SoundVoice };
                int lo = LowerBound(times, r.S - Window), hi = LowerBound(times, r.E + Window);
                double total = w.Sum(t => t.Length + 1), dur = Math.Min(r.E - r.S, 350 * w.Length), before = 0;
                var wt = new List<double>(); var dl = new List<double[]>(); var tr = new List<double[]>();
                for (int q = 0; q < w.Length; q++)
                {
                    double expect = r.S + before / total * dur + baseline;
                    before += w[q].Length + 1;
                    List<int> all;
                    if (!pos.TryGetValue(w[q], out all)) continue;
                    var hit = all.Where(j => j >= lo && j < hi).ToArray();
                    // ett ord som hörs överallt säger inget om var raden hör hemma
                    double weight = hit.Length == 0 ? 0 : Math.Log(HeardShare * 2 * Window / (2 * Spread * hit.Length));
                    if (weight < 0.2) continue;
                    wt.Add(weight); dl.Add(hit.Select(j => times[j] - expect).ToArray()); tr.Add(hit.Select(j => trust[j]).ToArray());
                }
                r.Wt = wt.ToArray(); r.Dl = dl.ToArray(); r.Tr = tr.ToArray();
                // Topparna: alla ställen där något av radens ord hördes och orden passar. Orden i en rad hörs sällan precis så
                // utspridda som raden antar, så en klunga av ställen ger en platå: hela den talar lika starkt
                var pk = new List<double>(); var pkT = new List<double>();
                foreach (double d in r.Dl.SelectMany(v => v).Distinct().OrderBy(v => v))
                {
                    double cap, fit = r.Fit(d, out cap);
                    if (fit >= MinHeard) { pk.Add(d); pkT.Add(Math.Min(fit, cap)); }
                }
                r.Pk = pk.ToArray(); r.PkT = pkT.ToArray();
                r.V0 = r.Value(0, spread);
            }
            return rows;
        }

        // En tänkt rättning: raderna Rows flyttas C ms. Gain = hur mycket mer som talar för den än emot
        // U = varje rads värde u i Solve, Heard = raden har egna belägg i orden (i samma ordning som Rows)
        class Block { public double C, Gain; public List<int> Rows; public double[] U; public bool[] Heard; }

        // ju större förskjutning, desto fler ställen att råka passa på, och korta fel på mer än FarShift är ovanliga
        static double ShiftCost(double c) { return Math.Log(Math.Abs(c) / 1000) + FarCost * Math.Max(0, Math.Log(Math.Abs(c) / FarShift)); }

        // Två fel intill varandra åt olika håll: raderna i det ena kan följa med i det andra bara för att inget talar emot det så länge
        // de står fel, och hamnar då ännu längre bort. Ett stycke av b utan en enda rad med belägg för b, där en och samma andra
        // tänkta rättning har belägg för minst Rival rader och minst hälften av raderna, hör därför till den. null = inget sådant
        // stycke, annars used med de raderna tillagda
        static bool[] Elsewhere(Block b, List<Block> found, bool[] used)
        {
            bool[] busy = null;
            for (int k = 0; k < b.Rows.Count; k++)
            {
                if (b.Heard[k]) continue;
                int end = k; while (end < b.Rows.Count && !b.Heard[end]) end++;
                int first = b.Rows[k], last = b.Rows[end - 1];
                if (end - k >= Rival)
                    foreach (var o in found)
                    {
                        if (Math.Abs(o.C - b.C) <= MinShift || o.Rows[0] > last || o.Rows[o.Rows.Count - 1] < first) continue;
                        var own = o.Rows.Where((i, q) => o.Heard[q] && i >= first && i <= last && !used[i]).ToList();
                        if (own.Count < Rival || own.Count * 2 < own[own.Count - 1] - own[0] + 1) continue;
                        if (busy == null) busy = (bool[])used.Clone();
                        for (int i = own[0]; i <= own[own.Count - 1]; i++) busy[i] = true;
                    }
                k = end;
            }
            return busy;
        }

        // Det som är kvar av en tänkt rättning när en starkare har tagit några av raderna. Två fel intill varandra ger det: raderna
        // i det ena felet följer lätt med i det andra, eftersom ingenting talar emot det så länge de står fel. Varje ledig följd av
        // rader blir en egen tänkt rättning, från den första till den sista raden med egna belägg i orden, värd radernas egna
        // värden minus två byten. Hör någon rad till en rättning som togs tillbaka blir ingenting kvar
        static IEnumerable<Block> Free(Block b, bool[] used, bool[] dead)
        {
            if (b.Rows.Any(i => dead[i])) yield break;
            for (int k = 0; k < b.Rows.Count; k++)
            {
                if (used[b.Rows[k]] || !b.Heard[k]) continue;
                int end = k, last = k;
                for (; end < b.Rows.Count && !used[b.Rows[end]]; end++) if (b.Heard[end]) last = end;
                int len = last - k + 1;
                var part = new Block { C = b.C, Rows = b.Rows.GetRange(k, len), U = b.U.Skip(k).Take(len).ToArray(), Heard = b.Heard.Skip(k).Take(len).ToArray() };
                part.Gain = part.U.Sum() - 2 * Switch - ShiftCost(b.C);
                k = end;
                if (len >= 2 && part.Gain >= MinGain) yield return part;
            }
        }

        // Hur raderna brukar ligga i just den här texten: kostnaden för två rader som överlappar, och det vanligaste avståndet
        // mellan en rads slut och nästa rads start (i de flesta texter ligger varannan rad precis ett par bildrutor efter den förra)
        class Layout
        {
            public double OverlapCost, Gap = -1, GapBonus;
            public Layout(Row[] rows)
            {
                int n = rows.Length, ov = 0, top = 0;
                var gaps = new List<double>();
                for (int i = 1; i < n; i++) { double g = rows[i].S - rows[i - 1].E; if (g <= -FullOverlap) ov++; if (g >= 0 && g < 1000) gaps.Add(g); }
                // ovanligt i en riktig text, och desto starkare belägg ju ovanligare det är i just den här
                OverlapCost = Math.Min(MaxOverlapCost, Math.Log((n + 2.0) / (ov + 1)));
                gaps.Sort();
                for (int a = 0, b = 0; a < gaps.Count; a++)
                {
                    while (b < gaps.Count && gaps[b] <= gaps[a] + 40) b++;
                    if (b - a > top) { top = b - a; Gap = gaps[a] + 20; }
                }
                double share = top / Math.Max(1.0, n - 1);
                GapBonus = Math.Max(0, Math.Min(MaxGapBonus, Math.Log(25 * share / (1 - share + 1e-9))));
            }
            // 1 när avståndet g är det vanliga, 0 när det är GapSlack ifrån
            public double Usual(double g) { return GapBonus <= 0 ? 0 : Math.Max(0, 1 - Math.Abs(g - Gap) / GapSlack); }
        }

        // Tiderna i ett av filmens andra bildspår som vittne: det hör till samma film, så dess rader börjar ofta samtidigt som textens.
        // Hur mycket det säger mäts i varje film: hur ofta en rad börjar nära en bildtext, mot samma sak på fel tid.
        // Ett bildspår kan självt gå fel. Där de hörda raderna runt omkring inte stämmer med det räknas det inte (Trusted)
        class Witness
        {
            static readonly double[] Near = { 120, 300, 700 };   // avstånd (ms) till närmaste bildtext: fyra klasser
            const double MaxWeight = 3, MinWeight = 1, Local = 0.35, SeedNeed = 7;
            double[] starts, weight, at; bool[] ok; double lead;

            int Class(double t)
            {
                int k = LowerBound(starts, t), b = 0;
                double d = Math.Min(k < starts.Length ? starts[k] - t : double.MaxValue, k > 0 ? t - starts[k - 1] : double.MaxValue);
                while (b < Near.Length && d > Near[b]) b++;
                return b;
            }

            // null = bildtexten säger inget om den här texten (för få rader, en annan indelning eller för få hörda rader att pröva den mot)
            public static Witness Make(List<Cue> image, Row[] rows)
            {
                if (image.Count < 20) return null;
                var w = new Witness { starts = image.Select(c => c.Start).OrderBy(v => v).ToArray() };
                w.lead = Enumerable.Range(-10, 21).Select(k => k * 100.0).OrderByDescending(d => rows.Count(r => w.Class(r.S + d) == 0)).ThenBy(d => Math.Abs(d)).First();
                var right = new double[Near.Length + 1]; var wrong = new double[Near.Length + 1];
                var away = new[] { -41300.0, -23700, -9100, 8300, 21900, 38900 };
                foreach (var r in rows)
                {
                    right[w.Class(r.S + w.lead)]++;
                    foreach (double d in away) wrong[w.Class(r.S + w.lead + d)] += 1.0 / away.Length;
                }
                w.weight = right.Select((v, b) => Math.Max(-MaxWeight, Math.Min(MaxWeight, Math.Log((v + 2) / (wrong[b] + 2))))).ToArray();
                return w.weight[0] >= MinWeight && w.FindTrusted(rows) ? w : null;
            }

            // Raderna som hördes tydligt på ett ställe prövar bildtexten där: stämmer den mycket sämre än i resten av filmen, bland
            // tre eller åtta sådana rader i följd, räknas den inte kring dem
            bool FindTrusted(Row[] rows)
            {
                var pts = new List<KeyValuePair<double, int>>();
                foreach (var r in rows)
                {
                    if (r.Pk.Length == 0) continue;
                    int b = 0; for (int k = 1; k < r.Pk.Length; k++) if (r.PkT[k] > r.PkT[b]) b = k;
                    double off = r.V0 >= 3 ? 0 : r.PkT[b] >= 3 && r.V0 < 1 ? r.Pk[b] : double.NaN;
                    if (!double.IsNaN(off)) pts.Add(new KeyValuePair<double, int>(r.S + off, Class(r.S + off + lead) <= 1 ? 1 : 0));
                }
                if (pts.Count < 20) return false;
                pts = pts.OrderBy(p => p.Key).ToList();
                double usual = pts.Average(p => p.Value);
                at = pts.Select(p => p.Key).ToArray(); ok = new bool[at.Length];
                for (int i = 0; i < ok.Length; i++)
                {
                    ok[i] = true;
                    foreach (int m in new[] { 3, 8 })
                        foreach (int from in new[] { i - m, i - m / 2, i })
                        {
                            int lo = Math.Max(0, from), hi = Math.Min(ok.Length, lo + m); double sum = 0;
                            for (int j = lo; j < hi; j++) sum += pts[j].Value;
                            if (sum / (hi - lo) < Local * usual) ok[i] = false;
                        }
                }
                return true;
            }

            bool Trusted(double t) { int k = LowerBound(at, t); return (k == at.Length || ok[k]) && (k == 0 || ok[k - 1]); }

            // Logaritmen av hur mycket vanligare det är att en rad som står rätt börjar så här nära en bildtext
            public double Value(double t) { return Trusted(t) ? weight[Class(t + lead)] : 0; }

            // Förskjutningar som får några rader i följd att passa bildtexten, när de inte gör det där de står
            public void AddSeeds(Row[] rows, SortedDictionary<double, List<int>> seeds)
            {
                for (int i = 0; i + 1 < rows.Length; i++)
                {
                    int end = Math.Min(rows.Length, i + 5);
                    if (rows[i].W0 >= 0 || rows.Skip(i).Take(end - i).Count(r => r.W0 < 0) < 2) continue;
                    double from = rows[i].S + lead;
                    for (int k = LowerBound(starts, from - Window); k < starts.Length && starts[k] < from + Window; k++)
                    {
                        double c = Math.Round((starts[k] - from) / Step) * Step, sum = 0, best = 0;
                        if (Math.Abs(c) <= MinShift) continue;
                        for (int j = i; j < end; j++) { sum += Value(rows[j].S + c) - rows[j].W0; best = Math.Max(best, sum); }
                        if (best < SeedNeed) continue;
                        List<int> l;
                        if (!seeds.TryGetValue(c, out l)) seeds[c] = l = new List<int>();
                        int spot = l.BinarySearch(i); if (spot < 0) l.Insert(~spot, i);
                    }
                }
            }
        }

        static double Overlap(double o) { return o <= 0 ? 0 : Math.Min(1, o / FullOverlap); }

        // Prövar antagandet att delar av spåret ska flyttas c ms. Varje rad får ett värde u: vad orden och talet säger om flytten.
        // Sedan söks den uppdelning i flyttade och orörda rader som ger mest: summan av u för de flyttade, minus en kostnad för
        // varje byte mellan flyttad och orörd längs den rättade tidsordningen, minus en kostnad för rader som överlappar varandra,
        // plus en vinst för rader som ligger på det vanliga avståndet från sin granne.
        // När en del av ett spår är förskjuten ligger dess rader ofta om lott med grannarna i filen, så uppdelningen kan inte göras
        // i filens ordning: först en Viterbi i filens ordning, sedan flyttas en rad i taget så länge det lönar sig.
        // Bara raderna first..end-1 prövas, och start = raderna som talade för c. false = rättningen når ut till styckets kant,
        // så stycket är för litet
        static bool Solve(Row[] all, int first, int end, double c, List<int> start, double spread, Iv[] sIv, Layout lay, Witness wit, List<Block> found)
        {
            int n = end - first;
            if (n < 2) return true;
            var rows = new Row[n]; Array.Copy(all, first, rows, 0, n);
            var u = new double[n]; var txt = new double[n];
            for (int i = 0; i < n; i++)
            {
                var r = rows[i];
                txt[i] = r.Value(c, spread) - r.V0;
                if (wit != null) txt[i] += wit.Value(r.S + c) - r.W0;
                u[i] = txt[i];
                if (sIv != null && r.Voice > 0) u[i] += SpeechWeight * r.Voice * (SpeechFit(sIv, r.S + c, r.E + c) - r.S0);
                // en replik utan egna belägg i orden ska ha talet för sig för att följa med
                if (r.Voice == 1 && txt[i] < MinHeard) u[i] -= KeepIn;
            }
            var m = new bool[n];   // raden är flyttad
            {
                // ett byte mellan två rader som ligger på det vanliga avståndet från varandra kostar mer: där brukar inget fel börja
                double s0 = 0, s1 = u[0] - Switch; var from0 = new bool[n]; var from1 = new bool[n];   // from: föregående rad var flyttad
                for (int i = 1; i < n; i++)
                {
                    double sw = Switch + lay.GapBonus * lay.Usual(rows[i].S - rows[i - 1].E);
                    from0[i] = s1 - sw > s0; from1[i] = s1 >= s0 - sw;
                    double n0 = from0[i] ? s1 - sw : s0, n1 = (from1[i] ? s1 : s0 - sw) + u[i];
                    s0 = n0; s1 = n1;
                }
                bool cur = s1 - Switch > s0;
                for (int i = n - 1; i >= 0; i--) { m[i] = cur; cur = cur ? from1[i] : from0[i]; }
            }
            // raderna som talar för c får börja som flyttade även när de inte bär sig själva: med grannarna kan de göra det
            foreach (int i in start) m[i - first] = true;

            double maxDur = rows.Max(r => r.E - r.S), reach = Math.Abs(c) + 15000;
            Func<bool> atEdge = () => Enumerable.Range(0, n).Any(i => m[i] && (first > 0 && rows[i].S < rows[0].S + reach || end < all.Length && rows[i].S > rows[n - 1].S - reach));
            if (atEdge()) return false;
            // Raderna i den rättade tidsordningen. Kostnaden för hur de ligger: ett byte mellan flyttad och orörd, rader som
            // överlappar, och (som vinst) rader på det vanliga avståndet från sin granne
            var f = new double[n];   // radens start i den rättade ordningen
            for (int i = 0; i < n; i++) f[i] = rows[i].S + (m[i] ? c : 0);
            var ord = Enumerable.Range(0, n).ToList();
            ord.Sort((p, q) => f[p] != f[q] ? f[p].CompareTo(f[q]) : p.CompareTo(q));
            // antal rader i ord före tiden t (rad i räknas som om den låg på t)
            Func<double, int, int> find = (t, i) =>
            {
                int lo = 0, hi = ord.Count;
                while (lo < hi) { int mid = (lo + hi) / 2, j = ord[mid]; if (f[j] < t || (f[j] == t && j < i)) lo = mid + 1; else hi = mid; }
                return lo;
            };
            Func<double, bool, double, bool, double> link = (stopA, movedA, startB, movedB) => (movedA != movedB ? Switch : 0) - lay.GapBonus * lay.Usual(startB - stopA);
            // Kostnaden för rad i om den låg på tiden x som flyttad eller orörd, bland de andra raderna där de ligger nu
            Func<int, double, bool, double> place = (i, x, mv) =>
            {
                int p = find(f[i], i), q = find(x, i);
                if (q > p) q--;                                            // platsen i ordningen utan rad i
                Func<int, int> other = t => t < 0 || t >= n - 1 ? -1 : ord[t < p ? t : t + 1];
                int before = other(q - 1), after = other(q); double stop = x + rows[i].E - rows[i].S, sum = 0;
                if (before >= 0) sum += link(f[before] + rows[before].E - rows[before].S, m[before], x, mv);
                if (after >= 0) sum += link(stop, mv, f[after], m[after]);
                if (before >= 0 && after >= 0) sum -= link(f[before] + rows[before].E - rows[before].S, m[before], f[after], m[after]);
                for (int t = q, j; (j = other(t)) >= 0 && f[j] < stop; t++) sum += lay.OverlapCost * Overlap(Math.Min(stop, f[j] + rows[j].E - rows[j].S) - f[j]);
                for (int t = q - 1, j; (j = other(t)) >= 0 && f[j] > x - maxDur; t--) sum += lay.OverlapCost * Overlap(Math.Min(stop, f[j] + rows[j].E - rows[j].S) - x);
                return sum;
            };
            // vad det ger att byta rad i mellan flyttad och orörd, och bytet
            Func<int, double> flipGain = i => (m[i] ? -u[i] : u[i]) + place(i, f[i], m[i]) - place(i, rows[i].S + (m[i] ? 0 : c), !m[i]);
            Action<int> flip = i =>
            {
                ord.RemoveAt(find(f[i], i));
                m[i] = !m[i]; f[i] = rows[i].S + (m[i] ? c : 0);
                ord.Insert(find(f[i], i), i);
            };
            // Bara rader nära en flyttad rad kan ändras. Det byte som ger mest görs först: när två rader överlappar ska den
            // med svagast belägg ge vika. Först får rättningen bara växa, sedan prövas varje rad
            var nearM = new bool[n];
            Action<int> mark = i => { for (int j = LowerBound(rows, rows[i].S - reach); j < n && rows[j].S <= rows[i].S + reach; j++) nearM[j] = true; };
            for (int i = 0; i < n; i++) if (m[i]) mark(i);
            for (int phase = 0; phase < 2; phase++)
                for (int sweep = 0; sweep < 10; sweep++)
                {
                    var can = Enumerable.Range(0, n).Where(i => nearM[i] && (phase == 1 || !m[i])).Select(i => new KeyValuePair<int, double>(i, flipGain(i)))
                        .Where(p => p.Value > 1e-9).OrderByDescending(p => p.Value).Select(p => p.Key).ToList();
                    foreach (int i in can) if (flipGain(i) > 1e-9) { flip(i); if (m[i]) mark(i); }
                    if (can.Count == 0) break;
                }
            if (atEdge()) return false;

            // Varje följd av flyttade rader i den rättade ordningen är en tänkt rättning. Den värderas för sig, utan de andra:
            // annars kan två rättningar som byter plats med varandra se ut att stödja varandra
            var runs = new List<List<int>>();
            for (int t = 0; t < n; t++)
            {
                if (!m[ord[t]]) continue;
                var run = new List<int>();
                for (; t < n && m[ord[t]]; t++) run.Add(ord[t]);
                runs.Add(run);
            }
            foreach (int i in runs.SelectMany(r => r).ToList()) flip(i);
            foreach (var run in runs)
            {
                if (!run.Any(i => txt[i] >= MinHeard)) continue;   // ingen rad med egna belägg i orden: för lite att lita på
                double gain = 0;
                foreach (int i in run) { gain += flipGain(i); flip(i); }
                // Raderna utanför den yttersta raden med egna belägg i orden är osäkra, och likaså en rad med belägg som minst
                // Bridge rader utan belägg skiljer från nästa. De prövas utifrån och in, och rättningen slutar där det ger mest:
                // varje sådan rad utan belägg i orden kostar Keep, och tillsammans ska de ge minst TailGain. Mitt i en rättning
                // går det inte att pröva så, eftersom en rad där inte kan stå kvar ensam
                for (int side = 0; side < 2; side++)
                {
                    var from = (side == 0 ? run : Enumerable.Reverse(run)).Where(i => m[i]).ToList();   // bara raderna som är kvar: den andra änden kan redan ha tagit bort några
                    int count = 0;
                    for (;;)
                    {
                        int h = count; while (h < from.Count && txt[from[h]] < MinHeard) h++;   // nästa rad med belägg
                        count = h;
                        int g = h + 1; while (g < from.Count && txt[from[g]] < MinHeard) g++;
                        if (g >= from.Count || g - h - 1 < Bridge) break;
                        count = h + 1;
                    }
                    var tail = from.Take(count).ToList();
                    var w = new List<double>();   // vad varje rad tillför, när raderna utanför den är borttagna
                    foreach (int i in tail) { w.Add(-flipGain(i)); flip(i); }
                    double sum = 0, top = TailGain; int keep = 0;
                    for (int k = tail.Count - 1; k >= 0; k--) { sum += w[k] - (txt[tail[k]] < MinHeard ? Keep : 0); if (sum > top) { top = sum; keep = tail.Count - k; } }
                    for (int k = tail.Count - 1; k >= 0; k--) { gain -= w[k]; if (k >= tail.Count - keep) { gain += flipGain(tail[k]); flip(tail[k]); } }
                }
                var b = new Block { C = c, Rows = run.Where(i => m[i]).Select(i => i + first).OrderBy(i => i).ToList() };
                b.U = b.Rows.Select(i => u[i - first]).ToArray(); b.Heard = b.Rows.Select(i => txt[i - first] >= MinHeard).ToArray();
                b.Gain = gain - ShiftCost(c);
                foreach (int i in run) if (m[i]) flip(i);
                // en enda rad är för lite att lita på, och minst en rad ska ha egna belägg i orden
                if (b.Gain >= MinGain && b.Rows.Count >= 2 && b.Rows.Any(i => txt[i - first] >= MinHeard) &&
                    (wit == null || b.Rows.Any(i => all[i].Value(c, spread) - all[i].V0 >= MinHeard) || BySpeech(b, all, sIv) >= ImageSpeech)) found.Add(b);
            }
            return true;
        }

        // Vad talet i ljudet säger om hela rättningen
        static double BySpeech(Block b, Row[] rows, Iv[] sIv)
        {
            return sIv == null ? 0 : b.Rows.Where(i => rows[i].Voice > 0).Sum(i => SpeechWeight * rows[i].Voice * (SpeechFit(sIv, rows[i].S + b.C, rows[i].E + b.C) - rows[i].S0));
        }

        // Whisper klistrar ibland ihop ord över en paus, och då pekar orden fel (Blacklist S01E05 vid 32:00: fyra rader
        // flyttades 1,8 s in i tystnad). Med taldetekteringen som facit tas en rättning tillbaka om raderna passar talet sämre efteråt.
        // Mätt på fem filmer: utsmetade ord ger −0,31 och −0,40 per rad, medan 93–98 % av de riktiga rättningarna ligger över −0,05.
        // För få rader slår måttet mer, så gränsen är vidare där: annars tas var tredje riktig rättning på två–tre rader tillbaka
        static bool Refuted(Block b, Row[] rows, Iv[] sIv, double[] sSt)
        {
            double diff = 0;
            foreach (int i in b.Rows) diff += SyncEngine.CueScore(sIv, sSt, rows[i].S + b.C, rows[i].E + b.C) - SyncEngine.CueScore(sIv, sSt, rows[i].S, rows[i].E);
            return diff <= -0.05 * b.Rows.Count - 0.35 * Math.Sqrt(b.Rows.Count);
        }

        // Hur väl en rad på tiden s–e passar talet: tal under raden och i dess början, tystnad strax före. Mätt på tre filmer skiljer
        // det rätt plats från fel nästan dubbelt så bra som SyncEngine.CueScore, som bara ser radens start och överlapp
        static double SpeechFit(Iv[] speech, double s, double e)
        {
            return Covered(speech, s, e) + Covered(speech, s, Math.Min(e, s + 700)) - Covered(speech, s - 300, s);
        }

        // andelen av a–b som är tal (speech är sammanslagen och i tidsordning)
        static double Covered(Iv[] speech, double a, double b)
        {
            if (b <= a) return 0;
            int lo = 0, hi = speech.Length;
            while (lo < hi) { int m = (lo + hi) / 2; if (speech[m].E <= a) lo = m + 1; else hi = m; }
            double sum = 0;
            for (; lo < speech.Length && speech[lo].S < b; lo++) sum += Math.Min(b, speech[lo].E) - Math.Max(a, speech[lo].S);
            return sum / (b - a);
        }

        static int LowerBound(Row[] a, double start)
        {
            int lo = 0, hi = a.Length;
            while (lo < hi) { int m = (lo + hi) / 2; if (a[m].S < start) lo = m + 1; else hi = m; }
            return lo;
        }

        // Radens plats bland Whispers ord. Alla ord på raden röstar på var raden börjar, och sällsynta ord väger tyngst. Tiden är medianen
        // över orden, eftersom ett enskilt ords tid kan vara en sekund fel. Rader som finns på flera ställen eller bara delvis hörs hoppas över.
        static Dictionary<string, List<int>> FindAnchors(List<Cue> cues, double[] times, List<string> heard, List<int> at, List<double> off)
        {
            var pos = new Dictionary<string, List<int>>();
            for (int j = 0; j < heard.Count; j++)
            {
                List<int> l;
                if (!pos.TryGetValue(heard[j], out l)) pos[heard[j]] = l = new List<int>();
                l.Add(j);
            }
            for (int i = 0; i < cues.Count; i++)
            {
                var w = Words(cues[i].Text);
                if (w.Length < 2) continue;
                int lo = LowerBound(times, cues[i].Start - Window), hi = LowerBound(times, cues[i].End + Window);
                var votes = new Dictionary<int, double>();
                for (int q = 0; q < w.Length; q++)
                {
                    List<int> all;
                    if (!pos.TryGetValue(w[q], out all)) continue;
                    var hit = all.Where(j => j >= lo && j < hi).ToList();
                    foreach (int j in hit) { double v; votes.TryGetValue(j - q, out v); votes[j - q] = v + 1.0 / hit.Count; }
                }
                if (votes.Count == 0) continue;
                // ett ord som skiljer flyttar resten ett steg: grannlägen räknas ihop
                Func<int, double> own = p => { double v; return votes.TryGetValue(p, out v) ? v : 0; };
                var sum = votes.Keys.ToDictionary(p => p, p => own(p - 1) + own(p) + own(p + 1));
                int best = votes.Keys.OrderByDescending(p => sum[p]).ThenByDescending(own).ThenBy(p => p).First();
                double second = sum.Where(p => Math.Abs(p.Key - best) > 3).Select(p => p.Value).DefaultIfEmpty(0).Max();
                if (sum[best] < 0.6 || second > 0.6 * sum[best]) continue;
                double total = w.Sum(t => t.Length + 1), dur = Math.Min(cues[i].End - cues[i].Start, 350 * w.Length), before = 0;
                var est = new List<double>();
                for (int q = 0; q < w.Length; q++)
                {
                    foreach (int d in new[] { 0, -1, 1 })
                    {
                        int j = best + d + q;
                        if (j < 0 || j >= heard.Count || heard[j] != w[q]) continue;
                        est.Add(times[j] - before / total * dur - cues[i].Start);
                        break;
                    }
                    before += w[q].Length + 1;
                }
                if (est.Count < 2 || est.Count * 2 < w.Length) continue;
                est.Sort();
                at.Add(i); off.Add(est[est.Count / 2]);
            }
            return pos;
        }

        const double WhisperEarly = -200;
        // Så mycket före och efter en rad som inte hördes lyssnar Whisper en gång till (ListenAgain). Med 3 s rättades 77 % av raderna i
        // tre filmer, med 8 s 79 % (utan ny lyssning 68 %): är raden fel ligger rätt ställe en bit bort
        const double AgainPad = 8000;
        // Whispers ord: ett ord räknas högst MaxWord före sitt slut och är utdraget över LongWord. Så mycket väger ett ord som mest
        // när det ligger minst fem, tre–fyra eller högst två ord från ett utdraget (Trust: logaritmen av hur sällan tiden är fel)
        const double MaxWord = 500, LongWord = 1000, TrustFar = 4.5, TrustMid = 3.5, TrustNear = 2.3;
        // Andelen av textens ord som Whisper hör, och det minsta som räknas som att raden hördes på ett ställe
        const double HeardShare = 0.7, MinHeard = 2;
        // Förskjutningar prövas i steg om Step, över MinShift, där en rad talar för dem med minst SeedGain, i ett stycke på Around
        // åt varje håll. Över FarShift kostar de extra (FarCost): på långt håll finns fler ställen där orden råkar passa
        const double Step = 100, MinShift = 1000, SeedGain = 2, Around = 60000, FarShift = 8000, FarCost = 3;
        // En rättning ska vinna minst MinGain, och varje byte mellan flyttad och orörd kostar Switch. Alla värden här är
        // logaritmer av sannolikhetskvoter, så de går att lägga ihop. Mätt på tre filmer i varianter utan fel (rader borttagna,
        // tider rubbade, ord borttagna): närmast en ändring kom 3,6, om man bortser från spår där 70 % av raderna saknas
        const double MinGain = 5.5, Switch = 3;
        // Två rättningar vars förskjutning skiljer högst SameShift räknas som samma fel, när den ena har minst GapShare gånger så många
        // rader som luckan mellan dem. Två korta fel som råkar vara lika stora drar då inte med sig rätta rader däremellan
        const double SameShift = 200, GapShare = 4;
        // Så många rader med belägg krävs för att ett stycke ska höra till en annan rättning. Med 3 rättades något fler rader i två fel
        // intill varandra, men upp till 116 färre när hela filmen var förskjuten
        const int Rival = 5;
        // Rader utan egna belägg i orden: en replik mitt i en rättning kostar KeepIn, en rad i rättningens ände Keep, och änden
        // ska ge minst TailGain. Bridge = så många rader utan belägg gör att raden utanför dem räknas till änden.
        // Lägre värden rättar fler rader i långa fel men flyttar också fler rader som stod rätt
        const double KeepIn = 0.15, Keep = 0.5, TailGain = 3, Bridge = 5;
        // Radernas läge: ett överlapp på FullOverlap ms kostar fullt, högst MaxOverlapCost. Det vanliga avståndet ger högst
        // MaxGapBonus och räknas inom GapSlack. MaxCue = längsta rad som söks bland grannarna
        const double FullOverlap = 400, MaxOverlapCost = 5, MaxGapBonus = 3, GapSlack = 150, MaxCue = 20000;
        // Talet i ljudet: SpeechFit gånger SpeechWeight är logaritmen av kvoten mellan rätt och fel plats (mätt på tre filmer).
        // Rader med bara [ljud] följer talet hälften så väl som repliker
        const double SpeechWeight = 1.8, SoundVoice = 0.5;
        // Säger bara bildtexten emot, och ingen rad i rättningen hördes, kan det lika gärna vara bildtexten som är fel. Då ska talet
        // ge rättningen minst så här mycket. Utan kravet flyttades rätta rader i 22 av 124 försök med fel i bildtexten, med det i inget
        const double ImageSpeech = 3;
        // Kostnaden för att byta nivå, bredden på Whispers ordtider (ms) och andelen ankare som är helt fel. Mätt i 2.4.38, se beslutsloggen
        const double SwitchCost = 9, Spread = 200, Wrong = 0.08;

        // Den mest sannolika nivån (ms) för varje ankare: 0 = i takt. Ett nivåbyte kostar, så enstaka avvikande ankare ger ingen rättning
        static double[] Levels(double[] x)
        {
            var lv = new List<double> { 0 };
            lv.AddRange(x.Where(v => Math.Abs(v) >= 700).Select(v => Math.Round(v / 200) * 200).Distinct().OrderBy(v => v));
            double floor = Math.Log(Wrong / (2 * Window)), top = Math.Log((1 - Wrong) / (2 * Spread));
            Func<double, double, double> fit = (v, l) => Math.Max(floor, top - Math.Abs(v - l) / Spread);
            int m = lv.Count;
            var score = new double[m]; var back = new int[x.Length][];
            for (int q = 0; q < m; q++) score[q] = fit(x[0], lv[q]) - (q == 0 ? 0 : SwitchCost);
            for (int i = 1; i < x.Length; i++)
            {
                int top1 = 0;
                for (int q = 1; q < m; q++) if (score[q] > score[top1]) top1 = q;
                double jump = score[top1] - SwitchCost;
                var next = new double[m]; back[i] = new int[m];
                for (int q = 0; q < m; q++)
                {
                    bool stay = score[q] >= jump;
                    back[i][q] = stay ? q : top1;
                    next[q] = (stay ? score[q] : jump) + fit(x[i], lv[q]);
                }
                score = next;
            }
            int cur = 0;
            for (int q = 1; q < m; q++) if (score[q] > score[cur]) cur = q;
            var res = new double[x.Length];
            for (int i = x.Length - 1; i >= 0; i--) { res[i] = lv[cur]; if (i > 0) cur = back[i][cur]; }
            return res;
        }

        // Whispers ord → fraser (ord med kortare paus än 400 ms emellan), som referens för den grova synken
        public static List<Cue> Phrases(List<Cue> words)
        {
            var res = new List<Cue>();
            Cue cur = null;
            foreach (var w in words.OrderBy(c => c.Start))
            {
                if (Words(w.Text).Length == 0) continue;
                if (cur != null && w.Start - cur.End < 400 && w.End - cur.Start < 8000)
                { cur.End = Math.Max(cur.End, w.End); cur.Text += " " + w.Text.Trim(); }
                else { cur = new Cue(w.Start, Math.Max(w.End, w.Start + 100), w.Text.Trim()); res.Add(cur); }
            }
            return res;
        }

        // Separat SRT på originalspråket: 1) grov synk mot Whispers fraser (förskjutning, bildfrekvens, klipp),
        // 2) ord för ord-kontroll som rättar det som fortfarande avviker. Coarse = resultatet av steg 1.
        // listenAgain = får texten efter steg 1 och ger Whispers ord med den andra lyssningen (ListenAgain), images = filmens bildspår (Ocr.OtherTimes).
        // speech = taldetekteringens avsnitt (A) eller null. A ger skarpast tider; Whispers fraser rensar bort musik och effekter (A+B).
        public static TextCheckResult AlignToAudio(List<Cue> srt, List<Cue> words, List<Iv> speech, SyncOptions opt, Action<int, string> progress, out SyncResult coarse, Func<List<Cue>, List<Cue>> listenAgain = null, List<List<Cue>> images = null, CancellationToken ct = default(CancellationToken))
        {
            var phrases = Phrases(words);
            if (phrases.Count < 20)
                throw new UserMessageException("Whisper hörde nästan inget tal i ljudet, så undertexten på originalspråket kan inte kontrolleras. Välj ett annat alternativ i listan Referens.");
            var refc = speech != null ? Audio.Combine(speech, phrases) : phrases;
            if (refc.Count < 20) refc = phrases;
            coarse = SyncEngine.Sync(refc, srt, opt, (p, s) => progress(p, "Synkar originaltexten mot ljudet… " + p + " %"));
            // en text på fel språk eller till fel film har nästan inga ord gemensamt med ljudet: då är det ingen idé att lyssna igen
            var res = Check(coarse.Output, words, null, true, ct);
            if (res.Anchored >= 10 && !res.Split)
            {
                if (listenAgain != null) words = listenAgain(coarse.Output);
                res = Check(coarse.Output, words, speech, false, ct, images);
            }
            res.Corrected = res.Corrected.OrderBy(c => c.Start).ToList();   // rättade avsnitt kan hamna i fel ordning
            if (res.Anchored < 10)
                throw new UserMessageException("Undertexten på originalspråket och det Whisper hörde har nästan inga ord gemensamt (" + res.Anchored + " rader). " +
                    "Är det rätt språk? Den ska vara på samma språk som filmens ljud, t.ex. engelska.");
            return res;
        }

        // Hela kedjan för en separat text på filmens språk: ljudet läses, Whisper lyssnar, texten synkas mot ljudet och kontrolleras ord för ord.
        // Används av huvudfönstret och Hel säsong. language = språket som Whisper hörde.
        public static TextCheckResult AlignFilm(string film, int audioIndex, List<Cue> srt, Action<int, string> progress, CancellationToken ct, out SyncResult coarse, out string language)
        {
            Action<int, string> prog = (p, s) => { ct.ThrowIfCancellationRequested(); progress(p, s); };
            var sp = Audio.GetReference(film, new AudioRefOption { Mode = AudioMode.Speech, AudioIndex = audioIndex }, (p, s) => prog(p * 20 / 100, s), ct);
            string wl;
            var words = Audio.GetWords(film, audioIndex, (p, s) => prog(20 + p * 35 / 100, s), ct, out wl);
            language = wl ?? "";
            var images = Ocr.OtherTimes(film, 0, (p, s) => prog(55 + p * 10 / 100, s), ct);
            prog(65, "Synkar originaltexten mot ljudet…");
            return AlignToAudio(srt, words, sp.Cues.Select(c => new Iv(c.Start, c.End)).ToList(), new SyncOptions { Mode = SyncMode.Smart, DetectFramerate = true },
                (p, s) => prog(65 + p * 5 / 100, s), out coarse,
                text => ListenAgain(text, words, film, audioIndex, wl, (p, s) => prog(70 + p * 28 / 100, s), ct), images, ct);
        }

        static int LowerBound(double[] a, double v)
        {
            int lo = 0, hi = a.Length;
            while (lo < hi) { int m = (lo + hi) / 2; if (a[m] < v) lo = m + 1; else hi = m; }
            return lo;
        }
    }
}

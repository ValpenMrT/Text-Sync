// Text Sync - kontrollerar ett textspår (t.ex. engelska) mot det Whisper hör i ljudet, ord för ord,
// och rättar de delar av textspåret som inte går i takt med ljudet.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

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

    public class CheckedRegion { public double FromMs, ToMs, OffsetMs; public int Lines, First; }

    public class TextCheckResult
    {
        public List<Cue> Corrected;           // textspåret med rättade tider
        public int Lines, Anchored, Confirmed; // antal rader / rader med ankare / ankare som stämde (±0,4 s)
        public List<CheckedRegion> Regions = new List<CheckedRegion>();
        public int Rejected;                  // rättningar som togs tillbaka, eftersom raderna passade talet i ljudet sämre efteråt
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
        const double Tol = 400;        // under detta räknas raden som i takt

        public static TextCheckResult Check(List<Cue> track, List<Cue> whisperWords) { return Check(track, whisperWords, null); }

        // Kontrollen av filmens egen text, samma i huvudfönstret och Hel säsong. Talet i ljudet läses bara när det finns något att rätta
        // (det tar upp till en minut för en lång film), och varje rättning prövas mot det.
        public static TextCheckResult CheckFilm(List<Cue> track, List<Cue> words, string path, int audioIndex, Action<int, string> progress, CancellationToken ct)
        {
            var res = Check(track, words);
            if (res.Regions.Count > 0)
            {
                var sp = Audio.GetReference(path, new AudioRefOption { Mode = AudioMode.Speech, AudioIndex = audioIndex }, (p, s) => { ct.ThrowIfCancellationRequested(); progress(p, s); }, ct);
                res = Check(track, words, sp.Cues.Select(c => new Iv(c.Start, c.End)).ToList());
                Log.Info("Whisper-kontroll: " + res.Regions.Count + " rättningar, " + res.Rejected + " togs tillbaka eftersom raderna passade talet i ljudet sämre efteråt");
            }
            res.Corrected = res.Corrected.OrderBy(c => c.Start).ToList();   // rättade avsnitt kan hamna i fel ordning
            return res;
        }

        // speech = taldetekteringens avsnitt (A) eller null: med dem prövas varje rättning mot talet i ljudet, se slutet av metoden
        public static TextCheckResult Check(List<Cue> track, List<Cue> whisperWords, List<Iv> speech)
        {
            // Whispers ord i tidsordning. Har en post flera ord fördelas de över postens tid
            var wTime = new List<double>(); var wWord = new List<string>();
            foreach (var c in whisperWords.OrderBy(c => c.Start))
            {
                var ws = Words(c.Text);
                for (int k = 0; k < ws.Length; k++) { wTime.Add(c.Start + (c.End - c.Start) * k / ws.Length); wWord.Add(ws[k]); }
            }

            var cues = track.OrderBy(c => c.Start).ToList();
            int n = cues.Count;
            var res = new TextCheckResult { Lines = n };
            var at = new List<int>(); var off = new List<double>();   // ankare: raden, och hur mycket senare Whisper hörde den (ms)
            FindAnchors(cues, wTime.ToArray(), wWord, at, off);
            for (int i = 0; i < at.Count; i++) res.Anchors.Add(new KeyValuePair<double, double>(cues[at[i]].Start, off[i]));
            res.Anchored = at.Count;
            res.Corrected = cues.Select(c => c.Clone()).ToList();
            if (at.Count < 10) return res;

            // Nivån för en text som går i takt: Whisper ligger 0,1–0,2 s tidigt
            var close = off.Where(v => Math.Abs(v - WhisperEarly) <= 700).OrderBy(v => v).ToList();
            double baseline = close.Count >= 8 ? close[close.Count / 2] : WhisperEarly;
            var x = off.Select(v => v - baseline).ToArray();
            var level = Levels(x);
            res.Confirmed = x.Count(v => Math.Abs(v) <= 1000);
            var absOk = x.Select(v => Math.Abs(v)).Where(v => v <= 1000).OrderBy(v => v).ToList();
            res.MedianAbsMs = absOk.Count > 0 ? absOk[absOk.Count / 2] : 0;
            // förklarar nivåerna inte det mesta går det inte att lita på dem (t.ex. en annan version av filmen, eller fel bildfrekvens)
            if (Enumerable.Range(0, x.Length).Count(i => Math.Abs(x[i] - level[i]) <= 1000) < 0.6 * x.Length) { res.Split = true; return res; }

            // delarna mellan två nivåbyten
            var sIv = speech != null && speech.Count > 0 ? SyncEngine.Merge(speech) : null;
            var sSt = sIv == null ? null : speech.Select(iv => iv.S).OrderBy(v => v).ToArray();
            int from = 0;
            for (int i = 0; i < x.Length; )
            {
                int j = i;
                while (j + 1 < x.Length && level[j + 1] == level[i]) j++;
                int to = n;
                if (j + 1 < x.Length)
                {
                    // Raderna mellan två ankare hör till den sida där de passar talet bäst. Bytet ligger oftast i ett uppehåll,
                    // och en rad som ingenting talar för att flytta står kvar (KeepRow)
                    double a = level[i], b = level[j + 1], run = 0, top = double.MinValue;
                    for (int r = at[j] + 1; r <= at[j + 1]; r++)
                    {
                        double v = run + PauseBonus * Math.Min(20000, Math.Max(0, cues[r].Start - cues[r - 1].End)) / 20000;
                        if (v > top) { top = v; to = r; }
                        if (sIv != null) run += SyncEngine.CueScore(sIv, sSt, cues[r].Start + a, cues[r].End + a) - SyncEngine.CueScore(sIv, sSt, cues[r].Start + b, cues[r].End + b);
                        run += (a == 0 ? KeepRow : 0) - (b == 0 ? KeepRow : 0);
                    }
                }
                if (level[i] != 0)
                {
                    var near = Enumerable.Range(i, j - i + 1).Select(q => x[q]).Where(v => Math.Abs(v - level[i]) <= 900).OrderBy(v => v).ToList();
                    double d = near.Count > 0 ? near[near.Count / 2] : level[i];
                    if (Math.Abs(d) > 1000 && to - from >= 2)
                    {
                        for (int r = from; r < to; r++) { res.Corrected[r].Start += d; res.Corrected[r].End += d; }
                        res.Regions.Add(new CheckedRegion { FromMs = res.Corrected[from].Start, ToMs = res.Corrected[to - 1].End, OffsetMs = d, First = from, Lines = to - from });
                    }
                }
                from = to; i = j + 1;
            }
            // Whisper klistrar ibland ihop ord över en paus, och då pekar ankarna fel (Blacklist S01E05 vid 32:00: fyra rader
            // flyttades 1,8 s in i tystnad). Med taldetekteringen som facit tas en rättning tillbaka om raderna passar talet sämre efteråt.
            // Mätt på fem filmer: utsmetade ord ger −0,31 och −0,40 per rad, medan 93–98 % av de riktiga rättningarna ligger över −0,05.
            if (sIv != null)
            {
                foreach (var r in res.Regions.ToList())
                {
                    double before = 0, after = 0;
                    for (int i = r.First; i < r.First + r.Lines; i++)
                    {
                        before += SyncEngine.CueScore(sIv, sSt, cues[i].Start, cues[i].End);
                        after += SyncEngine.CueScore(sIv, sSt, res.Corrected[i].Start, res.Corrected[i].End);
                    }
                    if (after > before - 0.05 * r.Lines) continue;
                    for (int i = r.First; i < r.First + r.Lines; i++) res.Corrected[i] = cues[i].Clone();
                    res.Regions.Remove(r);
                    res.Rejected++;
                }
            }
            return res;
        }

        // Radens plats bland Whispers ord. Alla ord på raden röstar på var raden börjar, och sällsynta ord väger tyngst. Tiden är medianen
        // över orden, eftersom ett enskilt ords tid kan vara en sekund fel. Rader som finns på flera ställen eller bara delvis hörs hoppas över.
        static void FindAnchors(List<Cue> cues, double[] times, List<string> heard, List<int> at, List<double> off)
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
        }

        const double WhisperEarly = -200;
        const double PauseBonus = 1, KeepRow = 0.1;   // i samma mått som SyncEngine.CueScore (0–1 per rad)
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
        // speech = taldetekteringens avsnitt (A) eller null. A ger skarpast tider; Whispers fraser rensar bort musik och effekter (A+B).
        public static TextCheckResult AlignToAudio(List<Cue> srt, List<Cue> words, List<Iv> speech, SyncOptions opt, Action<int, string> progress, out SyncResult coarse)
        {
            var phrases = Phrases(words);
            if (phrases.Count < 20)
                throw new UserMessageException("Whisper hörde nästan inget tal i ljudet, så undertexten på originalspråket kan inte kontrolleras. Välj ett annat alternativ i listan Referens.");
            var refc = speech != null ? Audio.Combine(speech, phrases) : phrases;
            if (refc.Count < 20) refc = phrases;
            coarse = SyncEngine.Sync(refc, srt, opt, (p, s) => progress(p, "Synkar originaltexten mot ljudet… " + p + " %"));
            var res = Check(coarse.Output, words, speech);
            res.Corrected = res.Corrected.OrderBy(c => c.Start).ToList();   // rättade avsnitt kan hamna i fel ordning
            if (res.Anchored < 10)
                throw new UserMessageException("Undertexten på originalspråket och det Whisper hörde har nästan inga ord gemensamt (" + res.Anchored + " rader). " +
                    "Är det rätt språk? Den ska vara på samma språk som filmens ljud, t.ex. engelska.");
            return res;
        }

        static int LowerBound(double[] a, double v)
        {
            int lo = 0, hi = a.Length;
            while (lo < hi) { int m = (lo + hi) / 2; if (a[m] < v) lo = m + 1; else hi = m; }
            return lo;
        }
    }
}

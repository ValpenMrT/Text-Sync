// Text Sync - rader som ligger ovanpå varandra: en rad är kvar när nästa visas, så att två texter syns samtidigt
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace TextSync
{
    public enum OverlapAction { Shorten, Delay, Merge, ByHand }

    // Ett ställe där två rader syns samtidigt, och förslaget på rättning
    public class OverlapItem
    {
        public int First, Second;     // raderna (index i listan som undersöktes). First börjar först
        public double Ms;             // så länge syns båda
        public OverlapAction Action;  // ByHand = det finns ingen säker rättning
        public bool FromFile;         // raderna låg ovanpå varandra redan i filen (t.ex. en skylt under en replik), det är troligen meningen
        public double At;             // Shorten och Delay: tiden då den första raden slutar
    }

    public static class Overlaps
    {
        public const double MinDurMs = 500;      // en rad görs aldrig kortare än så här
        public const double CharsPerSec = 20;    // så fort hinner man läsa
        public const double SmallMs = 200;       // en så här liten förkortning märks inte, även om raden går fort att läsa
        public const double MaxDelayMs = 300;    // så mycket senare får nästa rad börja
        public const double MaxMergeStartMs = 500; // så mycket tidigare får en rad visas när den slås ihop med raden före
        public const double MaxMergeMs = 7000;   // en hopslagen rad visas högst så här länge

        // Går igenom raderna i tidsordning. found = alla ställen med sina förslag. Returnerar en ny lista där förslagen som take godkänner
        // är gjorda (null = alla). Listan cues och dess rader ändras inte. Rader som slutar före minEnd sparas inte och räknas inte.
        // source = texten före synken, för att känna igen det som låg så redan i filen (FromFile).
        public static List<Cue> Run(IList<Cue> cues, Func<OverlapItem, bool> take, out List<OverlapItem> found, double minEnd = 0, IList<Cue> source = null)
        {
            found = new List<OverlapItem>();
            var ends = new Dictionary<double, double>();   // start i filen -> slut i filen
            if (source != null) foreach (var c in source) { double e; if (!ends.TryGetValue(c.Start, out e) || c.End > e) ends[c.Start] = c.End; }
            var res = new List<Cue>(); var idx = new List<int>();
            var open = new List<int>();   // raderna i res som inte har slutat än: en lång rad kan ligga över flera efter sig
            for (int i = 0; i < cues.Count; i++)
            {
                var b = cues[i];
                if (b.End <= minEnd) { res.Add(b); idx.Add(i); continue; }
                double start = b.Start; bool merged = false;
                open.RemoveAll(k => res[k].End - start < 1);
                var over = open.Where(k => Place(res[k].Text) == Place(b.Text)).ToList();
                foreach (int k in over)
                {
                    var a = res[k];
                    var it = Plan(a, b, i + 1 < cues.Count ? cues[i + 1].Start : double.MaxValue, over.Count == 1, k == res.Count - 1);
                    double e;
                    it.First = idx[k]; it.Second = i;
                    it.FromFile = !double.IsNaN(cues[it.First].OrigStart) && ends.TryGetValue(cues[it.First].OrigStart, out e) && e - cues[i].OrigStart >= 1;
                    found.Add(it);
                    if (it.Action == OverlapAction.ByHand || (take != null && !take(it))) continue;
                    if (it.Action == OverlapAction.Merge)
                    {
                        // märket ⇄ följer inte med: den hopslagna raden finns inte i den andra varianten
                        res[k] = new Cue(a.Start, Math.Max(a.End, b.End), Join(a.Text, b.Text)) { OrigStart = a.OrigStart, Raw = a.Raw ?? b.Raw };
                        merged = true; break;
                    }
                    a = a.Clone(); a.End = it.At; res[k] = a;
                    if (it.Action == OverlapAction.Delay) { b = b.Clone(); b.Start = it.At; }
                }
                if (merged) continue;
                res.Add(b); idx.Add(i); open.Add(res.Count - 1);
            }
            return res;
        }

        public static List<OverlapItem> Find(IList<Cue> cues, double minEnd = 0, IList<Cue> source = null)
        {
            List<OverlapItem> found;
            Run(cues, null, out found, minEnd, source);
            return found;
        }

        // Hel säsong: rättar tiderna där synken lade raderna ovanpå varandra. Texten ändras inte (ingen sammanslagning), eftersom ingen ser
        // resultatet innan det sparas. left = det som får rättas i huvudfönstret, fromFile = det som låg så i filen och lämnas.
        public static List<Cue> FixNew(IList<Cue> cues, IList<Cue> source, out int done, out int left, out int fromFile)
        {
            int n = 0;
            List<OverlapItem> found;
            var res = Run(cues, it => { if (it.FromFile || it.Action == OverlapAction.Merge) return false; n++; return true; }, out found, 0, source);
            done = n; fromFile = found.Count(x => x.FromFile); left = found.Count - n - fromFile;
            return res;
        }

        // Var i bilden raden visas: {\an8} (överst) krockar inte med en vanlig rad längst ner
        static string Place(string text)
        {
            if (text.IndexOf('\\') < 0) return "";
            var m = Regex.Match(text, @"\{[^}]*\\(?:pos|move)\(([^)]*)\)");
            if (m.Success) return m.Groups[1].Value;
            m = Regex.Match(text, @"\{[^}]*\\an([1-9])");
            int an = m.Success ? m.Groups[1].Value[0] - '0' : 2;
            return an >= 7 ? "överst" : an >= 4 ? "mitten" : "";
        }

        // alone = bara en rad ligger över b. last = a är raden närmast före.
        static OverlapItem Plan(Cue a, Cue b, double nextStart, bool alone, bool last)
        {
            var it = new OverlapItem { Ms = Math.Min(a.End, b.End) - b.Start, At = b.Start };
            // 1) den första raden slutar när nästa börjar, om den ändå hinner läsas
            double dur = b.Start - a.Start, needA = Need(a.Text);
            if (dur >= MinDurMs && (dur >= needA || a.End - b.Start <= SmallMs)) { it.Action = OverlapAction.Shorten; return it; }
            // 2) nästa rad börjar lite senare, så att båda hinner läsas
            double at = Math.Min(a.End, a.Start + needA);
            if (alone && at > b.Start && at - a.Start >= MinDurMs && at - b.Start <= MaxDelayMs && b.End - at >= Need(b.Text) && at <= nextStart)
            { it.Action = OverlapAction.Delay; it.At = at; return it; }
            // 3) raderna börjar nästan samtidigt och får plats tillsammans: de blir en
            if (alone && last && dur <= MaxMergeStartMs && Math.Max(a.End, b.End) - a.Start <= MaxMergeMs && Join(a.Text, b.Text) != null) { it.Action = OverlapAction.Merge; return it; }
            it.Action = OverlapAction.ByHand;
            return it;
        }
        // Tiden som behövs för att läsa texten
        static double Need(string text) { return Math.Max(MinDurMs, Markup.Strip(text).Replace("\n", " ").Trim().Length * 1000 / CharsPerSec); }

        // Två korta texter under varandra. null = de får inte plats på två rader
        static string Join(string a, string b)
        {
            a = a.Trim(); b = b.Trim();
            if (a == b) return a;
            // två korta repliker på samma gång är oftast två personer: replikstreck, som i Meaning och Align
            Func<string, bool> plain = x => x.IndexOf('\n') < 0 && !"-–—♪".Contains(Markup.Strip(x).TrimStart().FirstOrDefault());
            if (plain(a) && plain(b)) { a = "- " + a; b = "- " + b; }
            var l = (a + "\n" + b).Split('\n');
            return l.Length <= LineAligner.MaxLines && l.All(x => Markup.Strip(x).Trim().Length <= LineAligner.MaxChars) ? a + "\n" + b : null;
        }

        public static string Places(int n) { return n == 1 ? "1 ställe" : n + " ställen"; }

        // Förslaget i ord, för tipsrutan på raden. second = raden är den andra av de två. extraMs = extra justering som visas i listan.
        public static string Describe(OverlapItem it, bool second, double extraMs)
        {
            string s = "≡ " + (second ? "Raden före är kvar när den här visas" : "Raden är kvar när nästa visas") + ", så båda syns samtidigt i " + MainForm.Fmt(it.Ms / 1000, "0.00") + " s.\n";
            if (it.FromFile) s += "Raderna låg så redan i filen, så det kan vara meningen. Högerklicka om du vill rätta det.\n";
            string at = Srt.FormatTime(it.At + extraMs);
            switch (it.Action)
            {
                case OverlapAction.Shorten: return s + "Förslag: " + (second ? "raden före" : "den här raden") + " slutar " + at + ", när " + (second ? "den här" : "nästa") + " börjar.";
                case OverlapAction.Delay: return s + "Förslag: den första raden slutar och den andra börjar " + at + ", så att båda hinner läsas.";
                case OverlapAction.Merge: return s + "Förslag: de två raderna slås ihop till en.";
                default: return s + "Ingen säker rättning finns. Dubbelklicka för att ändra tiden eller texten själv.";
            }
        }
    }
}

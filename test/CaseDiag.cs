// Mäter rättningen av stora bokstäver: en vanlig text görs om till versaler, rättas och jämförs med originalet ord för ord.
// CaseDiag <text.srt> [referens.srt, eller - ] [claude]  ("claude" skickar texten till Claude och räknas på prenumerationen)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace TextSync
{
    static class CaseDiag
    {
        static int Main(string[] a)
        {
            Console.OutputEncoding = Encoding.UTF8;
            var orig = Srt.Load(a[0]).Where(c => c.Text != Ocr.Placeholder).ToList();
            var refc = a.Length > 1 && a[1] != "-" ? Srt.Load(a[1]) : null;
            var caps = orig.Select(c => new Cue(c.Start, c.End, c.Text.ToUpper(CultureInfo.GetCultureInfo("sv-SE")))).ToList();
            var names = Casing.Names(refc, caps);
            int n;
            var own = Casing.Fix(caps, null, names, out n);
            Score("Egna regler" + (refc != null ? " med referens" : ""), orig, own);
            if (a.Length > 2 && a[2] == "claude")
            {
                string err; var sw = System.Diagnostics.Stopwatch.StartNew();
                var r = ClaudeCode.FixCase(caps.Select(c => c.Text).ToList(), names.Values.Distinct().Where(x => refc != null && refc.Any(q => q.Text.Contains(x))), (p, s) => Console.WriteLine("  " + s), CancellationToken.None, out err);
                Console.WriteLine("Claude: {0:0} s, {1} av {2} rader godkända, fel: {3}", sw.Elapsed.TotalSeconds, r.Count(x => x != null), r.Length, err ?? "inget");
                Score("Claude", orig, own.Select((c, i) => new Cue(c.Start, c.End, r[i] ?? c.Text)).ToList());
            }
            return 0;
        }

        static void Score(string what, List<Cue> want, List<Cue> got)
        {
            int all = 0, ok = 0; var wrong = new Dictionary<string, int>();
            for (int i = 0; i < want.Count; i++)
            {
                var w = Regex.Matches(want[i].Text, @"[\p{L}\d'’]+"); var g = Regex.Matches(got[i].Text, @"[\p{L}\d'’]+");
                for (int k = 0; k < Math.Min(w.Count, g.Count); k++)
                {
                    all++;
                    if (w[k].Value == g[k].Value) ok++;
                    else { string key = g[k].Value + " (rätt: " + w[k].Value + ")"; int n; wrong.TryGetValue(key, out n); wrong[key] = n + 1; }
                }
            }
            Console.WriteLine("{0}: {1:0.00} % av {2} ord rätt. Vanligaste felen: {3}", what, 100.0 * ok / all, all, string.Join(", ", wrong.OrderByDescending(x => x.Value).Take(45).Select(x => x.Key + (x.Value > 1 ? " ×" + x.Value : ""))));
        }
    }
}

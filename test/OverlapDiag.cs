// Felsökning: visar rader som ligger ovanpå varandra efter varje steg i synken, för riktiga filer.
//   OverlapDiag <film.mkv> <originaltext.srt> <undertext.srt>     originaltexten synkas mot ljudet med Whisper, som i programmet
//   OverlapDiag - <referens.srt> <undertext.srt>                  referensen används som den är
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace TextSync
{
    static class OverlapDiag
    {
        static string One(string s) { s = s.Replace("\n", " / "); return s.Length > 60 ? s.Substring(0, 60) + "…" : s; }

        static void Show(string what, List<Cue> cues)
        {
            int n = 0; double max = 0;
            var rows = new List<string>();
            for (int i = 1; i < cues.Count; i++)
            {
                double o = cues[i - 1].End - cues[i].Start;
                if (o < 1) continue;
                n++; max = Math.Max(max, o);
                rows.Add(string.Format("   rad {0,4} {1}–{2}  ligger {3,5:0} ms över nästa ({4}–{5})  {6}  ||  {7}", i, Srt.FormatTime(cues[i - 1].Start), Srt.FormatTime(cues[i - 1].End).Substring(6),
                    o, Srt.FormatTime(cues[i].Start).Substring(6), Srt.FormatTime(cues[i].End).Substring(6), One(cues[i - 1].Text), One(cues[i].Text)));
            }
            Console.WriteLine("\n" + what + ": " + cues.Count + " rader, " + n + " överlappningar, störst " + max.ToString("0") + " ms");
            foreach (var r in rows) Console.WriteLine(r);
        }

        static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            if (args.Length < 3) { Console.WriteLine("Användning: OverlapDiag <film.mkv eller -> <originaltext.srt> <undertext.srt>"); return 2; }
            var refc = Markup.FixAll(Srt.Load(args[1]));
            var tgt = Markup.FixAll(Srt.Load(args[2]));
            Show("Undertexten före synk", tgt);
            if (args[0] != "-")
            {
                // Whisper på första NVIDIA-kortet som duger, som i programmet (annars tar processorn över och det tar lång tid)
                var gpus = Tools.GpuScan().Result;
                Audio.WhisperDevice = gpus.Count > 0 ? gpus[0].Key : -1;
                Console.WriteLine("Whisper körs på: " + (gpus.Count > 0 ? gpus[0].Value : "processorn"));
                SyncResult coarse; string lang;
                var chk = TextCheck.AlignFilm(args[0], 0, refc, (p, s) => { }, CancellationToken.None, out coarse, out lang);
                refc = chk.Corrected;
                Console.WriteLine("\nOriginaltexten: " + coarse.Method + ". " + chk.Summary("originaltexten"));
            }
            Show("Referensen", refc.OrderBy(c => c.Start).ToList());
            var r = SyncEngine.Sync(refc, tgt, new SyncOptions(), null);
            Console.WriteLine("\nSynk: " + r.Method + " " + r.FpsText + ", poäng " + r.ScoreAfter.ToString("0.000"));
            Show("Efter synk", r.Output);
            if (Tools.MeaningReady())
            {
                Meaning.Apply(refc, r, (p, s) => { }, CancellationToken.None);
                Console.WriteLine("\nBetydelse: " + r.Meaning.LogText());
                Show("Efter betydelsejämförelsen", r.Output);
            }
            string what;
            var all = LineAligner.AcceptAll(r.Output, refc, r.Meaning != null ? r.Meaning.Moves : null, out what);
            Show("Efter alla förslag (" + (what ?? "inga") + ")", all);
            return 0;
        }
    }
}

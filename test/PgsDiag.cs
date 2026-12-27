// Läser ett bildspår (PGS eller VobSub) i en riktig film och skriver ut raderna: PgsDiag <film.mkv, .sup eller .idx> [spårnr] [ut.srt]
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace TextSync
{
    static class PgsDiag
    {
        static int Main(string[] a)
        {
            Console.OutputEncoding = Encoding.UTF8;
            MkvTrack t = null;
            if (VobSub.IsIdx(a[0])) t = VobSub.Tracks(a[0])[0];
            else if (!Pgs.IsSup(a[0]))
                using (var f = new MkvFile(a[0]))
                {
                    foreach (var x in f.Tracks.Where(x => x.IsImage)) Console.WriteLine(x);
                    t = a.Length > 1 ? f.Tracks.First(x => x.Number == ulong.Parse(a[1])) : f.Tracks.First(x => x.IsImage);
                }
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var r = Ocr.Read(a[0], t, (p, s) => { }, CancellationToken.None);
            Console.WriteLine("{0} rader på {1:0.0} s, {2}", r.Cues.Count, sw.Elapsed.TotalSeconds, r.Info);
            // bilderna som inte gick att läsa sparas som PGM, så att de går att titta på
            if (a.Length > 3 && t == null)
            {
                sw.Restart(); var im = Pgs.Parse(Pgs.ReadSup(a[0])); Console.WriteLine("tolkning {0} ms", sw.ElapsedMilliseconds);
                sw.Restart(); foreach (var c in im) c.Render(); Console.WriteLine("bilder {0} ms", sw.ElapsedMilliseconds);
                for (int i = 0; i < im.Count; i++)
                    if (r.Cues[i].Text == Ocr.Placeholder)
                    {
                        var g = im[i].Render(); if (g == null) { Console.WriteLine("tom bild " + i); continue; }
                        using (var f = File.Create(Path.Combine(a[3], "x" + i + ".pgm"))) { var h = Encoding.ASCII.GetBytes("P5\n" + g.Width + " " + g.Height + "\n255\n"); f.Write(h, 0, h.Length); f.Write(g.Pixels, 0, g.Pixels.Length); }
                    }
            }
            if (a.Length > 2) Srt.Save(a[2], r.Cues);
            return 0;
        }
    }
}

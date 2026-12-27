// Text Sync - läser bildbaserade undertexter från Blu-ray (PGS), ur en MKV eller en .sup-fil.
// Tiderna är exakta. Texten är bilder, och görs till text av Ocr.cs.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TextSync
{
    // Ett paket ur filen: tiden och segmenten (typ, längd, innehåll) i följd
    public class PgsPacket
    {
        public double Time;            // ms
        public double Duration = -1;   // ms, -1 = okänd
        public byte[] Data;
        public PgsPacket(double t, double dur, byte[] d) { Time = t; Duration = dur; Data = d; }
    }

    // Gråskalebild för textigenkänning: svart text på vit botten, tätt beskuren med vit marginal
    public class GrayImage
    {
        public int Width, Height;
        public byte[] Pixels;
    }

    // En undertext som visas: delbilderna (RLE-kodade) och färgerna. Bilden packas upp först när den behövs.
    public class PgsCue
    {
        internal class Part { public PgsObject Obj; public int X, Y; }
        // Dvd = VobSub: hela bildpaketet ligger i Rle, och raderna börjar vid Top och Bottom
        internal class PgsObject { public int W, H, Top, Bottom; public byte[] Rle; public bool Dvd; }

        public double Start, End;
        internal List<Part> Parts = new List<Part>();
        internal byte[] Luma, Alpha;   // per färgnummer
        internal int VideoHeight;
        internal long Opacity;         // summan av täckningen: den tydligaste bilden används när texten tonas in

        internal bool SameImage(PgsCue o)
        {
            if (Parts.Count != o.Parts.Count) return false;
            for (int i = 0; i < Parts.Count; i++)
            {
                Part a = Parts[i], b = o.Parts[i];
                if (a.X != b.X || a.Y != b.Y || a.Obj.W != b.Obj.W || a.Obj.H != b.Obj.H) return false;
                if (!ReferenceEquals(a.Obj.Rle, b.Obj.Rle) && !a.Obj.Rle.SequenceEqual(b.Obj.Rle)) return false;
            }
            return true;
        }

        // null = bilden är tom (inget synligt)
        public GrayImage Render()
        {
            int x0 = Parts.Min(p => p.X), y0 = Parts.Min(p => p.Y), x1 = Parts.Max(p => p.X + p.Obj.W), y1 = Parts.Max(p => p.Y + p.Obj.H);
            int w = x1 - x0, h = y1 - y0;
            if (w <= 0 || h <= 0 || w > 8192 || h > 8192) return null;
            // ljusheten gånger täckningen: fyllningen är ljus, konturen mörk och bakgrunden genomskinlig
            var lit = new byte[w * h];
            int max = 0;
            foreach (var p in Parts)
            {
                var idx = p.Obj.Dvd ? VobSub.Decode(p.Obj) : Decode(p.Obj);
                var luma = p.Obj.Dvd ? VobSub.FixLuma(idx, p.Obj.W, p.Obj.H, Luma, Alpha) : Luma;
                for (int y = 0; y < p.Obj.H; y++)
                    for (int x = 0; x < p.Obj.W; x++)
                    {
                        int c = idx[y * p.Obj.W + x];
                        int v = luma[c] * Alpha[c] / 255;
                        if (v > max) max = v;
                        lit[(p.Y - y0 + y) * w + p.X - x0 + x] = (byte)v;
                    }
            }
            if (max < 24) return null;
            int l = w, r = -1, t = h, b = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (lit[y * w + x] * 3 > max) { if (x < l) l = x; if (x > r) r = x; if (y < t) t = y; if (y > b) b = y; }
            // små bilder (dvd-upplösning) förstoras: igenkänningen vill ha bokstäver på minst cirka 40 punkter
            int k = VideoHeight > 0 && VideoHeight < 1000 ? 2 : 1;
            const int M = 24;
            var g = new GrayImage { Width = (r - l + 1) * k + 2 * M, Height = (b - t + 1) * k + 2 * M };
            g.Pixels = new byte[g.Width * g.Height];
            for (int i = 0; i < g.Pixels.Length; i++) g.Pixels[i] = 255;
            for (int y = 0; y < (b - t + 1) * k; y++)
                for (int x = 0; x < (r - l + 1) * k; x++)
                {
                    int v;
                    if (k == 1) v = lit[(t + y) * w + l + x];
                    else
                    {
                        // mjuk förstoring: trappstegen i små bokstäver läses annars fel
                        double sx = Math.Max(0, (x + 0.5) / k - 0.5), sy = Math.Max(0, (y + 0.5) / k - 0.5);
                        int ix = (int)sx, iy = (int)sy, jx = Math.Min(ix + 1, r - l), jy = Math.Min(iy + 1, b - t);
                        double fx = sx - ix, fy = sy - iy;
                        int p0 = (t + iy) * w + l, p1 = (t + jy) * w + l;
                        v = (int)((lit[p0 + ix] * (1 - fx) + lit[p0 + jx] * fx) * (1 - fy) + (lit[p1 + ix] * (1 - fx) + lit[p1 + jx] * fx) * fy);
                    }
                    g.Pixels[(y + M) * g.Width + x + M] = (byte)(255 - Math.Min(255, v * 255 / max));
                }
            return g;
        }

        // Radlängdskodning: 0 betyder att nästa byte är en längd (och eventuellt en färg), 0 0 är radslut
        static byte[] Decode(PgsObject o)
        {
            var px = new byte[o.W * o.H];
            var d = o.Rle;
            int i = 0, x = 0, y = 0;
            while (i < d.Length && y < o.H)
            {
                int c = d[i++], n = 1;
                if (c == 0)
                {
                    if (i >= d.Length) break;
                    int f = d[i++];
                    if (f == 0) { x = 0; y++; continue; }
                    n = f & 0x3F;
                    if ((f & 0x40) != 0) { if (i >= d.Length) break; n = (n << 8) | d[i++]; }
                    if ((f & 0x80) != 0) { if (i >= d.Length) break; c = d[i++]; }
                }
                for (; n > 0 && x < o.W; n--) px[y * o.W + x++] = (byte)c;
            }
            return px;
        }
    }

    public static class Pgs
    {
        // En .sup-fil börjar med bokstäverna PG
        public static bool IsSup(string path)
        {
            try { using (var f = File.OpenRead(path)) return f.ReadByte() == 'P' && f.ReadByte() == 'G'; } catch { return false; }
        }

        public static List<PgsPacket> ReadSup(string path)
        {
            var res = new List<PgsPacket>();
            using (var r = new BinaryReader(new BufferedStream(File.OpenRead(path), 1 << 16)))
            {
                while (true)
                {
                    var h = r.ReadBytes(13);
                    if (h.Length < 13 || h[0] != 'P' || h[1] != 'G') break;   // slut, eller en avkortad fil
                    double t = (((uint)h[2] << 24) | ((uint)h[3] << 16) | ((uint)h[4] << 8) | h[5]) / 90.0;
                    int n = (h[11] << 8) | h[12];
                    var body = r.ReadBytes(n);
                    if (body.Length < n) break;
                    var seg = new byte[3 + n];
                    seg[0] = h[10]; seg[1] = h[11]; seg[2] = h[12];
                    Buffer.BlockCopy(body, 0, seg, 3, n);
                    res.Add(new PgsPacket(t, -1, seg));
                }
            }
            return res;
        }

        class Partial { public PgsCue.PgsObject Obj; public MemoryStream Buf; }

        // Gör undertexter av paketen. En trasig del hoppas över, resten läses ändå.
        public static List<PgsCue> Parse(IEnumerable<PgsPacket> packets)
        {
            var res = new List<PgsCue>();
            var objs = new Dictionary<int, PgsCue.PgsObject>();
            var parts = new Dictionary<int, Partial>();
            var pals = new Dictionary<int, byte[][]>();
            PgsCue shown = null;
            byte[] pcs = null; double pcsTime = 0, pcsDur = -1;
            foreach (var pk in packets)
            {
                var d = pk.Data;
                int i = 0;
                while (i + 3 <= d.Length)
                {
                    int type = d[i], n = (d[i + 1] << 8) | d[i + 2], p = i + 3;
                    if (p + n > d.Length) break;
                    i = p + n;
                    if (type == 0x16 && n >= 11)   // vad som ska visas
                    {
                        pcs = new byte[n]; Buffer.BlockCopy(d, p, pcs, 0, n);
                        pcsTime = pk.Time; pcsDur = pk.Duration;
                        if (pcs[7] == 0x80) { objs.Clear(); parts.Clear(); pals.Clear(); }   // ny epok: allt skickas om
                    }
                    else if (type == 0x14 && n >= 2)   // färger
                    {
                        byte[][] pal;
                        if (!pals.TryGetValue(d[p], out pal)) pals[d[p]] = pal = new[] { new byte[256], new byte[256] };
                        for (int q = p + 2; q + 5 <= p + n; q += 5) { pal[0][d[q]] = d[q + 1]; pal[1][d[q]] = d[q + 4]; }
                    }
                    else if (type == 0x15 && n >= 4) ReadObject(d, p, n, objs, parts);
                    else if (type == 0x80 && pcs != null)   // allt för den här tiden är läst
                    {
                        Show(res, ref shown, pcs, pcsTime, pcsDur, objs, pals);
                        pcs = null;
                    }
                }
            }
            if (shown != null) Close(res, shown, double.MaxValue);
            return res;
        }

        static void ReadObject(byte[] d, int p, int n, Dictionary<int, PgsCue.PgsObject> objs, Dictionary<int, Partial> parts)
        {
            int id = (d[p] << 8) | d[p + 1], flag = d[p + 3], at = p + 4;
            Partial cur;
            if ((flag & 0x80) != 0)
            {
                if (n < 11) return;
                cur = new Partial { Obj = new PgsCue.PgsObject { W = (d[p + 7] << 8) | d[p + 8], H = (d[p + 9] << 8) | d[p + 10] }, Buf = new MemoryStream() };
                parts[id] = cur; at = p + 11;
            }
            else if (!parts.TryGetValue(id, out cur)) return;
            cur.Buf.Write(d, at, p + n - at);
            if ((flag & 0x40) == 0) return;
            cur.Obj.Rle = cur.Buf.ToArray();
            objs[id] = cur.Obj; parts.Remove(id);
        }

        static void Show(List<PgsCue> res, ref PgsCue shown, byte[] pcs, double time, double dur, Dictionary<int, PgsCue.PgsObject> objs, Dictionary<int, byte[][]> pals)
        {
            var c = new PgsCue { Start = time, End = dur > 0 ? time + dur : double.NaN, VideoHeight = (pcs[2] << 8) | pcs[3] };
            byte[][] pal;
            if (pals.TryGetValue(pcs[9], out pal))
            {
                int q = 11;
                for (int k = 0; k < pcs[10] && q + 8 <= pcs.Length; k++)
                {
                    PgsCue.PgsObject o;
                    if (objs.TryGetValue((pcs[q] << 8) | pcs[q + 1], out o) && o.W > 0 && o.H > 0)
                        c.Parts.Add(new PgsCue.Part { Obj = o, X = (pcs[q + 4] << 8) | pcs[q + 5], Y = (pcs[q + 6] << 8) | pcs[q + 7] });
                    q += (pcs[q + 3] & 0x80) != 0 ? 16 : 8;
                }
                c.Luma = (byte[])pal[0].Clone(); c.Alpha = (byte[])pal[1].Clone();
                c.Opacity = c.Alpha.Sum(a => (long)a);
            }
            if (shown != null && c.Parts.Count > 0 && c.SameImage(shown))
            {
                // samma bild igen (intoning, eller en upprepning för att det ska gå att spola): samma undertext
                if (c.Opacity > shown.Opacity) { shown.Luma = c.Luma; shown.Alpha = c.Alpha; shown.Opacity = c.Opacity; }
                if (!double.IsNaN(c.End)) shown.End = c.End;
                return;
            }
            if (shown != null) Close(res, shown, time);
            shown = c.Parts.Count > 0 && c.Opacity > 0 ? c : null;
        }

        static void Close(List<PgsCue> res, PgsCue c, double next)
        {
            // slutet är när bilden tas bort. Saknas det används längden i filen, annars 4 s
            if (next < double.MaxValue) c.End = double.IsNaN(c.End) ? next : Math.Min(next, Math.Max(c.End, c.Start + 1));
            else if (double.IsNaN(c.End)) c.End = c.Start + 4000;
            if (c.End - c.Start > 15000) c.End = c.Start + 15000;
            if (c.End - c.Start >= 40) res.Add(c);
        }
    }
}

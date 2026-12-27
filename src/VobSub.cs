// Text Sync - läser bildbaserade undertexter från dvd (VobSub), ur en MKV eller ett filpar .idx + .sub.
// Bilderna blir samma sorts undertexter som PGS (Pgs.cs), så textigenkänningen är gemensam.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace TextSync
{
    public static class VobSub
    {
        public const string Codec = "S_VOBSUB";

        // .idx är en textfil med tider och färger, .sub innehåller bilderna. (.sub kan också vara en textundertext, så innehållet avgör.)
        public static bool IsIdx(string path)
        {
            try
            {
                if (!string.Equals(Path.GetExtension(path), ".idx", StringComparison.OrdinalIgnoreCase)) return false;
                using (var r = new StreamReader(path, Encoding.Default))
                    for (int i = 0; i < 60; i++)
                    {
                        string l = r.ReadLine();
                        if (l == null) return false;
                        if (l.IndexOf("VobSub index file", StringComparison.OrdinalIgnoreCase) >= 0 || l.StartsWith("palette:", StringComparison.OrdinalIgnoreCase) || l.StartsWith("timestamp:", StringComparison.OrdinalIgnoreCase)) return true;
                    }
            }
            catch { }
            return false;
        }

        public static bool IsSub(string path)
        {
            try
            {
                if (!string.Equals(Path.GetExtension(path), ".sub", StringComparison.OrdinalIgnoreCase)) return false;
                using (var f = File.OpenRead(path)) return f.ReadByte() == 0 && f.ReadByte() == 0 && f.ReadByte() == 1 && f.ReadByte() == 0xBA;
            }
            catch { return false; }
        }

        // Den andra filen i paret
        public static string Partner(string path)
        {
            return Path.ChangeExtension(path, string.Equals(Path.GetExtension(path), ".idx", StringComparison.OrdinalIgnoreCase) ? ".sub" : ".idx");
        }

        class Entry { public double Time; public long Pos; }

        // Ett spår per språk i .idx-filen. Number är ordningen i filen, från 1.
        public static List<MkvTrack> Tracks(string idx)
        {
            List<List<Entry>> entries;
            return ReadIdx(idx, out entries);
        }

        static List<MkvTrack> ReadIdx(string idx, out List<List<Entry>> entries)
        {
            var tracks = new List<MkvTrack>(); entries = new List<List<Entry>>();
            var head = new StringBuilder();
            double delay = 0;
            foreach (string line in File.ReadAllLines(idx, Encoding.Default))
            {
                string l = line.Trim();
                if (l.Length == 0 || l[0] == '#') continue;
                var m = Regex.Match(l, @"^id:\s*([A-Za-z-]*)", RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    string code = m.Groups[1].Value.ToLowerInvariant();
                    tracks.Add(new MkvTrack { Number = (ulong)tracks.Count + 1, Type = 0x11, Codec = Codec, Language = code.Length < 2 ? "und" : code, Private = Encoding.ASCII.GetBytes(head.ToString()) });
                    entries.Add(new List<Entry>()); delay = 0;
                    continue;
                }
                m = Regex.Match(l, @"^timestamp:\s*(-?)(\d+):(\d+):(\d+)[:.,](\d+)\s*,\s*filepos:\s*([0-9a-f]+)", RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    if (tracks.Count == 0)   // en fil utan språkrad
                    {
                        tracks.Add(new MkvTrack { Number = 1, Type = 0x11, Codec = Codec, Language = "und", Private = Encoding.ASCII.GetBytes(head.ToString()) });
                        entries.Add(new List<Entry>());
                    }
                    entries[entries.Count - 1].Add(new Entry { Time = Ms(m) + delay, Pos = long.Parse(m.Groups[6].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture) });
                    continue;
                }
                m = Regex.Match(l, @"^delay:\s*(-?)(\d+):(\d+):(\d+)[:.,](\d+)", RegexOptions.IgnoreCase);
                if (m.Success) { delay += Ms(m); continue; }
                if (tracks.Count == 0) head.Append(l).Append('\n');
            }
            // tomma spår visas inte
            for (int i = tracks.Count - 1; i >= 0; i--) if (entries[i].Count == 0) { tracks.RemoveAt(i); entries.RemoveAt(i); }
            return tracks;
        }

        static double Ms(Match m)
        {
            double t = ((double.Parse(m.Groups[2].Value) * 60 + double.Parse(m.Groups[3].Value)) * 60 + double.Parse(m.Groups[4].Value)) * 1000 + double.Parse(m.Groups[5].Value);
            return m.Groups[1].Value == "-" ? -t : t;
        }

        // Bildpaketen för ett spår, ur .sub-filen bredvid .idx-filen
        public static List<PgsPacket> ReadPackets(string idx, MkvTrack track)
        {
            string sub = Partner(idx);
            if (!File.Exists(sub)) throw new UserMessageException("Filen " + Path.GetFileName(sub) + " saknas. En dvd-text består av två filer med samma namn, .idx och .sub, och de ska ligga i samma mapp.");
            List<List<Entry>> entries;
            int at = ReadIdx(idx, out entries).FindIndex(t => t.Number == track.Number);
            var res = new List<PgsPacket>();
            if (at < 0) return res;
            using (var f = new FileStream(sub, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16))
                foreach (var e in entries[at].OrderBy(x => x.Time))
                {
                    var spu = ReadSpu(f, e.Pos);
                    if (spu != null) res.Add(new PgsPacket(e.Time, -1, spu));
                }
            return res;
        }

        // En undertext kan vara delad på flera paket i strömmen. null = trasig
        static byte[] ReadSpu(FileStream f, long pos)
        {
            if (pos < 0 || pos >= f.Length) return null;
            f.Position = pos;
            var buf = new MemoryStream();
            int want = -1, stream = -1;
            var h = new byte[14];
            for (int guard = 0; guard < 4000; guard++)
            {
                if (!Fill(f, h, 0, 4) || h[0] != 0 || h[1] != 0 || h[2] != 1) return null;
                if (h[3] == 0xBA)
                {
                    if (!Fill(f, h, 4, 8)) return null;
                    if ((h[4] & 0xC0) == 0x40) { if (!Fill(f, h, 12, 2)) return null; f.Position += h[13] & 7; }   // MPEG-2, annars MPEG-1 med 12 byte
                    continue;
                }
                if (h[3] == 0xB9 || !Fill(f, h, 4, 2)) return null;
                int len = (h[4] << 8) | h[5];
                if (h[3] != 0xBD) { f.Position += len; continue; }
                var d = new byte[len];
                if (!Fill(f, d, 0, len)) return null;
                if (len < 4) continue;
                int p = 3 + d[2];
                if (p >= len || (d[p] & 0xE0) != 0x20) continue;
                if (stream < 0) stream = d[p]; else if (d[p] != stream) continue;   // ett annat språk emellan
                buf.Write(d, p + 1, len - p - 1);
                if (want < 0 && buf.Length >= 2) { var b = buf.GetBuffer(); want = (b[0] << 8) | b[1]; if (want < 6) return null; }
                if (want > 0 && buf.Length >= want) { var all = buf.ToArray(); Array.Resize(ref all, want); return all; }
            }
            return null;
        }

        static bool Fill(Stream f, byte[] b, int at, int n)
        {
            while (n > 0) { int got = f.Read(b, at, n); if (got <= 0) return false; at += got; n -= got; }
            return true;
        }

        // Gör undertexter av bildpaketen. priv = rubriken ur .idx-filen (i en MKV ligger den i spåret) med bildstorlek och färger.
        public static List<PgsCue> Parse(IEnumerable<PgsPacket> packets, byte[] priv)
        {
            string head = priv == null ? "" : Encoding.ASCII.GetString(priv);
            int height = 576;
            var m = Regex.Match(head, @"size:\s*(\d+)\s*x\s*(\d+)", RegexOptions.IgnoreCase);
            if (m.Success) height = int.Parse(m.Groups[2].Value);
            var pal = new byte[16];
            m = Regex.Match(head, @"palette:\s*([0-9a-f,\s]+)", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                var cols = Regex.Matches(m.Groups[1].Value.Split('\n')[0], "[0-9a-fA-F]{6}");
                for (int i = 0; i < 16 && i < cols.Count; i++)
                {
                    int c = int.Parse(cols[i].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    pal[i] = (byte)((((c >> 16) & 255) * 299 + ((c >> 8) & 255) * 587 + (c & 255) * 114) / 1000);
                }
            }
            var res = new List<PgsCue>();
            foreach (var pk in packets)
            {
                PgsCue c = null;
                try { c = One(pk, pal, height); }
                catch (IndexOutOfRangeException) { }   // en trasig bild hoppas över, resten läses ändå
                if (c != null) res.Add(c);
            }
            // sluttiden finns oftast i bilden. Annars gäller fram till nästa text, dock högst 4 s
            for (int i = 0; i < res.Count; i++)
            {
                double next = i + 1 < res.Count ? res[i + 1].Start : double.MaxValue;
                if (double.IsNaN(res[i].End)) res[i].End = Math.Min(res[i].Start + 4000, next);
                res[i].End = Math.Min(Math.Min(res[i].End, res[i].Start + 15000), Math.Max(next, res[i].Start + 40));
            }
            return res.Where(c => c.End - c.Start >= 40).ToList();
        }

        static PgsCue One(PgsPacket pk, byte[] pal, int height)
        {
            var d = pk.Data;
            if (d.Length < 6) return null;
            int ctrl = (d[2] << 8) | d[3], x1 = 0, x2 = -1, y1 = 0, y2 = -1, top = -1, bottom = -1;
            double start = 0, stop = double.NaN;
            var luma = new byte[256]; var alpha = new byte[256];
            bool shown = false, colors = false;
            for (int guard = 0; guard < 64 && ctrl + 4 <= d.Length; guard++)
            {
                double t = ((d[ctrl] << 8) | d[ctrl + 1]) * 1024 / 90.0;
                int next = (d[ctrl + 2] << 8) | d[ctrl + 3], i = ctrl + 4;
                bool end = false;
                while (!end && i < d.Length)
                    switch (d[i++])
                    {
                        case 0: case 1: if (!shown) { start = t; shown = true; } break;
                        case 2: if (shown) stop = t; break;
                        case 3:
                            if (!colors) { luma[3] = pal[d[i] >> 4]; luma[2] = pal[d[i] & 15]; luma[1] = pal[d[i + 1] >> 4]; luma[0] = pal[d[i + 1] & 15]; colors = true; }   // senare färger är en uttoning
                            i += 2; break;
                        case 4:
                            // den tydligaste täckningen används när texten tonas in eller ut
                            var a = new[] { d[i + 1] & 15, d[i + 1] >> 4, d[i] & 15, d[i] >> 4 };
                            if (a.Sum() > alpha.Take(4).Sum(v => v / 17)) for (int k = 0; k < 4; k++) alpha[k] = (byte)(a[k] * 17);
                            i += 2; break;
                        case 5:
                            x1 = (d[i] << 4) | (d[i + 1] >> 4); x2 = ((d[i + 1] & 15) << 8) | d[i + 2];
                            y1 = (d[i + 3] << 4) | (d[i + 4] >> 4); y2 = ((d[i + 4] & 15) << 8) | d[i + 5];
                            i += 6; break;
                        case 6: top = (d[i] << 8) | d[i + 1]; bottom = (d[i + 2] << 8) | d[i + 3]; i += 4; break;
                        case 7: i += (d[i] << 8) | d[i + 1]; break;
                        default: end = true; break;   // 255 = slut på blocket
                    }
                if (next <= ctrl) break;
                ctrl = next;
            }
            int w = x2 - x1 + 1, h = y2 - y1 + 1;
            if (top < 0 || w <= 0 || h <= 0 || w > 4096 || h > 4096) return null;
            var c = new PgsCue { Start = pk.Time + start, VideoHeight = height, Luma = luma, Alpha = alpha };
            c.End = !double.IsNaN(stop) && stop > start ? pk.Time + stop : pk.Duration > 0 ? pk.Time + pk.Duration : double.NaN;
            c.Parts.Add(new PgsCue.Part { X = x1, Y = y1, Obj = new PgsCue.PgsObject { W = w, H = h, Rle = d, Dvd = true, Top = top, Bottom = bottom } });
            return c;
        }

        // Radlängdskodning i halva byte. Varannan rad ligger i var sin del av paketet.
        internal static byte[] Decode(PgsCue.PgsObject o)
        {
            var px = new byte[o.W * o.H];
            for (int field = 0; field < 2; field++)
            {
                int n = (field == 0 ? o.Top : o.Bottom) * 2, max = o.Rle.Length * 2;
                Func<int> nib = () => { if (n >= max) return 0; int b = o.Rle[n >> 1]; return (n++ & 1) == 0 ? b >> 4 : b & 15; };
                for (int y = field; y < o.H && n < max; y += 2)
                {
                    int x = 0;
                    while (x < o.W && n < max)
                    {
                        int v = nib();
                        if (v < 4) { v = (v << 4) | nib(); if (v < 16) { v = (v << 4) | nib(); if (v < 64) v = (v << 4) | nib(); } }
                        int run = v >> 2;
                        if (run == 0) run = o.W - x;   // resten av raden
                        for (; run > 0 && x < o.W; run--) px[y * o.W + x++] = (byte)(v & 3);
                    }
                    if ((n & 1) != 0) n++;   // varje rad börjar på en hel byte
                }
            }
            return px;
        }

        // Ljusheten per färgnummer, så att bokstäverna blir ljusa och konturen mörk. Färgtabellen stämmer för det mesta, men den kan saknas
        // eller vara fel, och texten kan vara mörk med ljus kontur. Konturen är färgen som gränsar mot det genomskinliga.
        internal static byte[] FixLuma(byte[] px, int w, int h, byte[] luma, byte[] alpha)
        {
            var count = new int[4]; var edge = new int[4];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int c = px[y * w + x];
                    count[c]++;
                    if (alpha[c] == 0) continue;
                    if (x == 0 || y == 0 || x == w - 1 || y == h - 1 || alpha[px[y * w + x - 1]] == 0 || alpha[px[y * w + x + 1]] == 0 || alpha[px[(y - 1) * w + x]] == 0 || alpha[px[(y + 1) * w + x]] == 0) edge[c]++;
                }
            var seen = Enumerable.Range(0, 4).Where(c => alpha[c] > 0 && count[c] > 0).ToList();
            if (seen.Count == 0) return luma;
            var res = (byte[])luma.Clone();
            if (seen.Count == 1) { res[seen[0]] = 255; return res; }
            int bright = seen.OrderByDescending(c => luma[c]).First(), dark = seen.OrderBy(c => luma[c]).First();
            if (luma[bright] - luma[dark] < 40)
            {
                int outline = seen.OrderByDescending(c => edge[c]).First(), fill = seen.Where(c => c != outline).OrderByDescending(c => count[c]).First();
                foreach (int c in seen) res[c] = (byte)(c == fill ? 255 : c == outline ? 0 : 128);
            }
            else if (seen.All(c => c == bright || edge[c] * 20 < edge[bright]) && count[dark] * 4 > count[bright])
                foreach (int c in seen) res[c] = (byte)(255 - luma[c]);
            return res;
        }
    }
}

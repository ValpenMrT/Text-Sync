// Text Sync - synkmotor
// Synkar en undertext mot en referensundertext (annat språk) genom att jämföra
// när det pratas (tidsmönstret), inte vad som sägs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace TextSync
{
    public class Cue
    {
        public double Start; // ms
        public double End;   // ms
        public string Text;
        public double OrigStart = double.NaN; // tiden i filen före synk (NaN = okänd, t.ex. en tillagd rad)
        public string Raw;                    // texten som stod i filen, om den rättades vid inläsningen (Markup.FixAll). null = inte rättad
        // Betydelsejämförelsen flyttade raden: starttiden i den andra varianten (NaN = raden är lika i båda).
        // MeaningOff = false: raden visas flyttad och MeaningAlt är tiden i den vanliga synken. true: tvärtom.
        public double MeaningAlt = double.NaN, MeaningAltEnd = double.NaN;   // start och slut i den andra varianten
        public bool MeaningOff;
        public Cue(double s, double e, string t) { Start = s; End = e; Text = t ?? ""; }
        public Cue Clone() { return new Cue(Start, End, Text) { OrigStart = OrigStart, Raw = Raw, MeaningAlt = MeaningAlt, MeaningAltEnd = MeaningAltEnd, MeaningOff = MeaningOff }; }
    }

    public struct Iv
    {
        public double S, E;
        public Iv(double s, double e) { S = s; E = e; }
    }

    // ------------------------------------------------------------------ SRT
    public static class Srt
    {
        static readonly Regex TimeRx = new Regex(
            @"(\d+):(\d{1,2}):(\d{1,2})(?:[,.:](\d{1,3}))?\s*-+>\s*(\d+):(\d{1,2}):(\d{1,2})(?:[,.:](\d{1,3}))?",
            RegexOptions.Compiled);

        // Teckenkodningar man kan välja manuellt (codepage, namn)
        public static readonly object[][] Encodings = {
            new object[] { 0, "Automatisk" },
            new object[] { 65001, "UTF-8" },
            new object[] { 1252, "Västeuropeisk (sv, en, de, fr…)" },
            new object[] { 1250, "Centraleuropeisk (pl, cs, hu, hr…)" },
            new object[] { 1251, "Kyrillisk (ru, uk, bg, sr…)" },
            new object[] { 1253, "Grekisk" },
            new object[] { 1254, "Turkisk" },
            new object[] { 1257, "Baltisk (lt, lv, et)" },
        };

        // Gissa gammal 8-bitars teckenkodning när filen inte är UTF-8.
        // Kyrilliska/grekiska texter består mest av bytes ≥ 0xC0; svenska/engelska har bara enstaka (å ä ö).
        public static int GuessLegacyCodepage(byte[] b)
        {
            int ascii = 0, high = 0, pl = 0, sv = 0, greekOnly = 0;
            foreach (byte x in b)
            {
                if ((x >= 'a' && x <= 'z') || (x >= 'A' && x <= 'Z')) ascii++;
                else if (x >= 0xC0) high++;
                // typiska polska/tjeckiska tecken i 1250 som är ovanliga i 1252: ł ą ś ź ż ę ě č ř š ž
                if (x == 0xB3 || x == 0xB9 || x == 0x9C || x == 0x9F || x == 0xBF || x == 0xEA || x == 0xEC || x == 0xE8 || x == 0xF8 || x == 0x9A || x == 0x9E) pl++;
                if (x == 0xE5 || x == 0xE4 || x == 0xF6 || x == 0xC5 || x == 0xC4 || x == 0xD6) sv++;
                if (x == 0xA2 || x == 0xB8 || x == 0xB9 || x == 0xBA || x == 0xBC || x == 0xBE || x == 0xBF) greekOnly++;
            }
            if (high > ascii) return greekOnly > high / 50 + 2 ? 1253 : 1251;
            if (pl > sv * 2 && pl > 5) return 1250;
            return 1252;
        }

        public static string ReadTextFile(string path) { return ReadTextFile(path, 0); }

        // codepage 0 = automatisk
        public static string ReadTextFile(string path, int codepage)
        {
            byte[] b = File.ReadAllBytes(path);
            if (codepage != 0)
            {
                int skip = (codepage == 65001 && b.Length >= 3 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF) ? 3 : 0;
                return Encoding.GetEncoding(codepage).GetString(b, skip, b.Length - skip);
            }
            if (b.Length >= 3 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF)
                return Encoding.UTF8.GetString(b, 3, b.Length - 3);
            if (b.Length >= 2 && b[0] == 0xFF && b[1] == 0xFE)
                return Encoding.Unicode.GetString(b, 2, b.Length - 2);
            if (b.Length >= 2 && b[0] == 0xFE && b[1] == 0xFF)
                return Encoding.BigEndianUnicode.GetString(b, 2, b.Length - 2);
            try
            {
                return new UTF8Encoding(false, true).GetString(b);
            }
            catch (DecoderFallbackException)
            {
                return Encoding.GetEncoding(GuessLegacyCodepage(b)).GetString(b);
            }
        }

        public static List<Cue> Load(string path) { return Parse(ReadTextFile(path, 0)); }
        public static List<Cue> Load(string path, int codepage) { return Parse(ReadTextFile(path, codepage)); }

        static double Ms(Group h, Group m, Group s, Group f)
        {
            double ms = 0;
            if (f.Success)
            {
                string v = f.Value;
                ms = int.Parse(v, CultureInfo.InvariantCulture);
                if (v.Length == 1) ms *= 100; else if (v.Length == 2) ms *= 10;
            }
            return ((int.Parse(h.Value) * 60.0 + int.Parse(m.Value)) * 60.0 + int.Parse(s.Value)) * 1000.0 + ms;
        }

        // Raderna i filens ordning, utan sortering efter tid. Whispers ord (ett per rad) har tider som går omlott eller är lika,
        // och då är ordningen i filen den enda som säger hur orden sades.
        public static List<Cue> LoadInOrder(string path, int codepage) { return Parse(ReadTextFile(path, codepage), true); }

        public static List<Cue> Parse(string text) { return Parse(text, false); }

        // ---- Andra undertextformat än SRT: ASS/SSA (Aegisub, fansubbar) och WebVTT (webben). De känns igen på innehållet,
        // inte på filändelsen, och läses in som vanliga rader. Programmet sparar SRT, eller ASS med ett eget utseende (SubStyle.cs).
        public static readonly string[] SubExtensions = { ".srt", ".ass", ".ssa", ".vtt" };
        public const string SubPatterns = "*.srt;*.ass;*.ssa;*.vtt";
        public const string OpenFilter = "Undertext (SRT, ASS, SSA, VTT)|" + SubPatterns + "|Alla filer (*.*)|*.*";
        public const string FormatList = "SRT, ASS, SSA eller VTT";

        public static bool IsSubFile(string path)
        {
            try { return SubExtensions.Contains((Path.GetExtension(path) ?? "").ToLowerInvariant()); } catch { return false; }
        }

        static readonly Regex AssSection = new Regex(@"^[ \t]*\[(?:Script Info|Events|V4\+? Styles)\][ \t]*\r?$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        static readonly Regex AssDialogue = new Regex(@"^[ \t]*Dialogue[ \t]*:", RegexOptions.Multiline);

        // "srt", "ass" (också SSA) eller "vtt"
        public static string DetectFormat(string text)
        {
            if (string.IsNullOrEmpty(text)) return "srt";
            int i = 0;
            while (i < text.Length && (text[i] == '﻿' || char.IsWhiteSpace(text[i]))) i++;
            if (string.CompareOrdinal(text, i, "WEBVTT", 0, 6) == 0) return "vtt";
            // en SRT vars text råkar innehålla "[Events]" och "Dialogue:" har tidrader med -->, vilket en ASS-fil aldrig har
            if (AssSection.IsMatch(text) && AssDialogue.IsMatch(text) && !TimeRx.IsMatch(text)) return "ass";
            return "srt";
        }

        static readonly Regex AssTimeRx = new Regex(@"^\s*(\d+):(\d{1,2}):(\d{1,2})(?:[.,:](\d{1,3}))?\s*$");
        static readonly Regex AssBlock = new Regex(@"\{[^{}]*\}");
        static readonly Regex AssDrawing = new Regex(@"\{[^{}]*\\p[1-9]");                    // {\p1}m 0 0 l 10 0 …: en ritad figur, ingen text
        static readonly Regex AssStyleCode = new Regex(@"\\([ibus])([01])(?=[\\}])");          // \i1 \b0 … men inte \bord2 eller \b700
        static readonly Regex AssAlign = new Regex(@"\\an([1-9])(?=[\\}])");

        // Koderna i en ASS-rad: kursiv, fetstil, understruken och genomstruken blir <i>, <b>, <u>, <s>, och {\an8} (text överst) står kvar,
        // eftersom många spelare förstår den i en SRT. Allt annat (typsnitt, färg, plats, toning) tas bort. \N är radbrytning.
        static string AssText(string t)
        {
            t = AssBlock.Replace(t, m =>
            {
                if (m.Value.IndexOf('\\') < 0) return m.Value;   // {en kommentar} utan koder: vanlig text inom klamrar står kvar
                var sb = new StringBuilder();
                var a = AssAlign.Match(m.Value);
                if (a.Success && a.Groups[1].Value != "2") sb.Append("{\\an").Append(a.Groups[1].Value).Append('}');
                foreach (Match x in AssStyleCode.Matches(m.Value))
                    sb.Append(x.Groups[2].Value == "1" ? "<" : "</").Append(x.Groups[1].Value).Append('>');
                return sb.ToString();
            });
            t = t.Replace("\\N", "\n").Replace("\\n", "\n").Replace("\\h", " ");
            return string.Join("\n", t.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0));
        }

        // ASS och SSA: raderna "Dialogue:" under [Events]. Raden "Format:" säger i vilken ordning fälten står, och Text är alltid sist
        // (texten får innehålla kommatecken). Kommentarer, ritade figurer och rader som står två gånger (samma tid och text) tas inte med.
        static List<Cue> ParseAss(string text)
        {
            var cues = new List<Cue>();
            var seen = new HashSet<string>();
            int iStart = 1, iEnd = 2, n = 10;   // Layer/Marked, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text
            bool events = false;
            foreach (string raw in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                string l = raw.Trim().TrimStart('﻿');
                if (l.StartsWith("[")) { events = l.StartsWith("[Events]", StringComparison.OrdinalIgnoreCase); continue; }
                if (!events) continue;
                if (l.StartsWith("Format:", StringComparison.OrdinalIgnoreCase))
                {
                    var f = l.Substring(7).Split(',').Select(x => x.Trim().ToLowerInvariant()).ToList();
                    int s = f.IndexOf("start"), e = f.IndexOf("end");
                    if (s >= 0 && e >= 0 && f.Count >= 3 && f[f.Count - 1] == "text") { iStart = s; iEnd = e; n = f.Count; }
                    continue;
                }
                if (!l.StartsWith("Dialogue:", StringComparison.OrdinalIgnoreCase)) continue;
                var p = l.Substring(9).Split(new[] { ',' }, n);
                if (p.Length < n) continue;
                Match ms = AssTimeRx.Match(p[iStart]), me = AssTimeRx.Match(p[iEnd]);
                if (!ms.Success || !me.Success) continue;
                double st, en;
                try
                {
                    st = Ms(ms.Groups[1], ms.Groups[2], ms.Groups[3], ms.Groups[4]);
                    en = Ms(me.Groups[1], me.Groups[2], me.Groups[3], me.Groups[4]);
                }
                catch (OverflowException) { continue; }
                if (AssDrawing.IsMatch(p[n - 1])) continue;
                string t = AssText(p[n - 1]);
                if (t.Length == 0) continue;
                if (en < st) en = st + 1000;
                if (!seen.Add(st.ToString(CultureInfo.InvariantCulture) + "|" + en.ToString(CultureInfo.InvariantCulture) + "|" + t)) continue;
                cues.Add(new Cue(st, en, t));
            }
            cues.RemoveAll(IsMark);
            cues.Sort((a, b) => a.Start.CompareTo(b.Start));
            return cues;
        }

        // WebVTT: timmarna får saknas (01:02.500), och efter tiden kan det stå inställningar (line:0 position:50%)
        static readonly Regex VttTimeRx = new Regex(
            @"^\s*(?:(\d+):)?(\d{1,2}):(\d{1,2})[.,](\d{1,3})\s+-+>\s+(?:(\d+):)?(\d{1,2}):(\d{1,2})[.,](\d{1,3})(?:\s|$)", RegexOptions.Compiled);
        // <c.gul>, <v Anna>, <lang en>, <ruby>, <rt> och tidskoder inuti raden (<00:01:02.500>). <i>, <b> och <u> står kvar.
        static readonly Regex VttTag = new Regex(@"</?(?:c|v|lang|ruby|rt)(?:[.\s][^<>]*)?>|<\d{1,2}:\d{2}(?::\d{2})?[.,]\d{3}>");

        static double VttMs(Group h, Group m, Group s, Group f)
        {
            double ms = int.Parse(f.Value, CultureInfo.InvariantCulture);
            if (f.Value.Length == 1) ms *= 100; else if (f.Value.Length == 2) ms *= 10;
            return (((h.Success ? int.Parse(h.Value) : 0) * 60.0 + int.Parse(m.Value)) * 60.0 + int.Parse(s.Value)) * 1000.0 + ms;
        }

        // WebVTT: rubriken, NOTE, STYLE och REGION hoppas över, liksom namnet som får stå på raden före tiden.
        static List<Cue> ParseVtt(string text)
        {
            var cues = new List<Cue>();
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            int i = 0;
            while (i < lines.Length)
            {
                string l = lines[i].Trim();
                if (l.StartsWith("NOTE") || l.StartsWith("STYLE") || l.StartsWith("REGION"))
                {
                    while (i < lines.Length && lines[i].Trim().Length > 0) i++;
                    continue;
                }
                Match m = VttTimeRx.Match(lines[i]);
                if (!m.Success) { i++; continue; }
                double st, en;
                try
                {
                    st = VttMs(m.Groups[1], m.Groups[2], m.Groups[3], m.Groups[4]);
                    en = VttMs(m.Groups[5], m.Groups[6], m.Groups[7], m.Groups[8]);
                }
                catch (OverflowException) { i++; continue; }
                i++;
                var sb = new List<string>();
                while (i < lines.Length && lines[i].Trim().Length > 0 && !VttTimeRx.IsMatch(lines[i]))
                {
                    string t = VttTag.Replace(lines[i], "").Trim();
                    if (t.Length > 0) sb.Add(t);
                    i++;
                }
                if (sb.Count == 0) continue;
                if (en < st) en = st + 1000;
                cues.Add(new Cue(st, en, string.Join("\n", sb)));
            }
            cues.Sort((a, b) => a.Start.CompareTo(b.Start));
            return cues;
        }

        public static List<Cue> Parse(string text, bool keepOrder)
        {
            string fmt = DetectFormat(text);
            if (fmt == "ass") return ParseAss(text);
            if (fmt == "vtt") return ParseVtt(text);
            var cues = new List<Cue>();
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            int i = 0;
            while (i < lines.Length)
            {
                Match m = TimeRx.Match(lines[i]);
                if (!m.Success) { i++; continue; }
                double st, en;
                try
                {
                    st = Ms(m.Groups[1], m.Groups[2], m.Groups[3], m.Groups[4]);
                    en = Ms(m.Groups[5], m.Groups[6], m.Groups[7], m.Groups[8]);
                }
                catch (OverflowException) { i++; continue; } // orimlig tid – hoppa över
                i++;
                var sb = new List<string>();
                while (i < lines.Length)
                {
                    string l = lines[i];
                    if (l.Trim().Length == 0) break;
                    // Saknad tomrad: nästa block börjar (nummer + tidrad)
                    if (i + 1 < lines.Length && IsIndex(l) && TimeRx.IsMatch(lines[i + 1])) break;
                    if (TimeRx.IsMatch(l)) break;
                    sb.Add(l.TrimEnd());
                    i++;
                }
                if (en < st) en = st + 1000;
                cues.Add(new Cue(st, en, string.Join("\n", sb)));
            }
            cues.RemoveAll(IsMark);
            if (!keepOrder) cues.Sort((a, b) => a.Start.CompareTo(b.Start));
            return cues;
        }

        static bool IsIndex(string l)
        {
            l = l.Trim();
            if (l.Length == 0) return false;
            foreach (char c in l) if (c < '0' || c > '9') return false;
            return true;
        }

        static readonly Regex OneTimeRx = new Regex(@"^\s*(\d{1,2}):(\d{1,2}):(\d{1,2})(?:[,.](\d{1,3}))?\s*$");

        // "00:01:23,456" → millisekunder. Används när man ändrar en rad för hand.
        public static bool TryParseTime(string s, out double ms)
        {
            ms = 0;
            var m = OneTimeRx.Match(s ?? "");
            if (!m.Success) return false;
            int mm = int.Parse(m.Groups[2].Value), ss = int.Parse(m.Groups[3].Value);
            if (mm > 59 || ss > 59) return false;
            ms = Ms(m.Groups[1], m.Groups[2], m.Groups[3], m.Groups[4]);
            return true;
        }

        public static string FormatTime(double ms)
        {
            if (ms < 0) ms = 0;
            long t = (long)Math.Round(ms);
            long h = t / 3600000; t %= 3600000;
            long m = t / 60000; t %= 60000;
            long s = t / 1000; long f = t % 1000;
            return string.Format("{0:00}:{1:00}:{2:00},{3:000}", h, m, s, f);
        }

        // Raden sist i en synkad text: "Synkad med Text Sync 2.4.46". Den visas i en tiondels sekund, en halv sekund efter sista repliken,
        // så att den bara märks när man öppnar filen för att redigera (ägarens önskemål 2027-01-01). Den tas bort när texten läses in igen,
        // så att den varken stör synken, syns i listan eller blir två.
        public const string MarkText = "Synkad med Text Sync ";
        static readonly Regex MarkRx = new Regex("^" + MarkText + @"\d+(\.\d+)*$");
        public static bool IsMark(Cue c) { return c.Text != null && MarkRx.IsMatch(c.Text.Trim()); }
        public static List<Cue> WithMark(List<Cue> cues)
        {
            var res = cues.Where(c => !IsMark(c)).ToList();
            if (res.Count == 0) return res;
            double t = res.Max(c => c.End) + 500;
            res.Add(new Cue(t, t + 100, MarkText + Program.Version));
            return res;
        }

        public static string ToSrt(List<Cue> cues)
        {
            var sb = new StringBuilder();
            int n = 1;
            foreach (var c in cues)
            {
                if (c.End <= 0) continue;
                if ((c.Text ?? "").Trim().Length == 0) continue;   // en rad utan text sparas inte (t.ex. bara formatering som togs bort)
                sb.Append(n++).Append("\r\n");
                sb.Append(FormatTime(c.Start)).Append(" --> ").Append(FormatTime(c.End)).Append("\r\n");
                sb.Append((c.Text ?? "").Replace("\r\n", "\n").Replace("\n", "\r\n")).Append("\r\n\r\n");
            }
            return sb.ToString();
        }

        public static void Save(string path, List<Cue> cues)
        {
            File.WriteAllText(path, ToSrt(cues), new UTF8Encoding(true));
        }

        // ---- Hur SRT-filen sparas åt användaren (inställningen "srtformat"). Programmets egna tillfälliga filer är alltid UTF-8 med BOM.
        // En fil har bara en teckenkodning, så valen går inte att blanda. UTF-8 med BOM är det som fungerar på flest ställen:
        // nya spelare struntar i BOM, och äldre TV-apparater behöver den för att förstå att filen är UTF-8.
        public const int FormatUtf8Bom = 0;   // de flesta spelare (förvalt)
        public const int FormatUtf8 = 1;      // UTF-8 utan BOM, för program som visar BOM som skräptecken på första raden
        public const int FormatLegacy = 2;    // mycket gamla spelare: Windows-teckentabell, vald efter texten
        public static int SaveFormat = FormatUtf8Bom;

        // teckentabeller som provas för mycket gamla spelare, i den här ordningen (den första som rymmer flest tecken väljs)
        static readonly int[] LegacyOrder = { 1252, 1250, 1251, 1253, 1254, 1257 };

        // tecken som byts mot liknande när teckentabellen saknar dem
        static readonly Dictionary<char, string> LookAlike = new Dictionary<char, string> {
            {'…', "..."}, {'“', "\""}, {'”', "\""}, {'„', "\""}, {'«', "\""}, {'»', "\""}, {'‘', "'"}, {'’', "'"}, {'‚', "'"},
            {'–', "-"}, {'—', "-"}, {'−', "-"}, {'‐', "-"}, {'‑', "-"}, {'♪', "#"}, {'♫', "#"}, {'♬', "#"}, {'♩', "#"},
            {'•', "*"}, {' ', " "}, {' ', " "}, {' ', " "}, {'​', ""}, {'‎', ""}, {'‏', ""}, {'﻿', ""} };

        public static string CodepageName(int codepage)
        {
            foreach (var e in Encodings) if ((int)e[0] == codepage) { string n = (string)e[1]; int p = n.IndexOf(" ("); return (p > 0 ? n.Substring(0, p) : n).ToLowerInvariant() + " teckentabell (Windows-" + codepage + ")"; }
            return "Windows-" + codepage;
        }

        // Gör om texten till de byte som sparas. codepage = teckentabellen som valdes (65001 = UTF-8),
        // replaced = antal tecken som inte fanns i teckentabellen och byttes mot liknande (eller mot ? när inget liknande finns).
        public static byte[] Encode(string text, int format, out int codepage, out int replaced)
        {
            codepage = 65001; replaced = 0;
            if (format != FormatLegacy)
            {
                var utf8 = new UTF8Encoding(format == FormatUtf8Bom);
                return utf8.GetPreamble().Concat(utf8.GetBytes(text)).ToArray();
            }
            text = text.Normalize(NormalizationForm.FormC);   // a + ring blir å, som finns i teckentabellen
            var counts = new Dictionary<char, int>();
            foreach (char ch in text) if (ch > 127) { int c; counts.TryGetValue(ch, out c); counts[ch] = c + 1; }
            // välj tabellen som saknar minst: västeuropeisk för svenska och engelska, kyrillisk för ryska och så vidare
            HashSet<char> missing = null; long fewest = long.MaxValue; Encoding best = null;
            foreach (int cp in LegacyOrder)
            {
                var enc = Encoding.GetEncoding(cp, EncoderFallback.ExceptionFallback, DecoderFallback.ReplacementFallback);   // utan fallback gissar Windows tyst (ł blir l)
                var miss = new HashSet<char>(); long n = 0;
                foreach (var kv in counts)
                {
                    try { enc.GetBytes(new[] { kv.Key }); }
                    catch (EncoderFallbackException) { miss.Add(kv.Key); n += kv.Value; }
                }
                if (n < fewest) { fewest = n; missing = miss; best = enc; codepage = cp; }
                if (n == 0) break;
            }
            if (missing.Count == 0) return best.GetBytes(text);
            var sb = new StringBuilder(text.Length);
            foreach (char ch in text)
            {
                if (!missing.Contains(ch)) { sb.Append(ch); continue; }
                string to;
                sb.Append(LookAlike.TryGetValue(ch, out to) ? to : "?");
                replaced++;
            }
            return best.GetBytes(sb.ToString());
        }
    }

    // ------------------------------------------------------------------ Synk
    public enum SyncMode { Smart = 0, Simple = 1, Advanced = 2 }

    public class SyncOptions
    {
        public SyncMode Mode = SyncMode.Smart;
        public bool DetectFramerate = true;
        public double MaxOffsetSec = 900;   // global sökning ±15 min
        public double LocalRangeSec = 20;   // lokal sökning ±20 s (klipp/pauser)
        public bool RefineCues = true;      // finjustera per replik (korta klipp under ungefär en minut)
    }

    public class Segment
    {
        public double FromMs;   // i synkad tid
        public double OffsetMs; // utöver global transform
    }

    public class SyncResult
    {
        public List<Cue> Output;
        public double Scale = 1;
        public string FpsText = "";
        public double OffsetMs;        // global förskjutning
        public double DriftMsPerHour;  // linjär driftkorrigering
        public List<Segment> Segments = new List<Segment>();
        public double ScoreBefore, ScoreAfter;
        public string Method = "";
        public List<string> Notes = new List<string>();
        public MeaningReport Meaning;  // betydelsejämförelsen (null = inte gjord)
    }

    public static class SyncEngine
    {
        const double Bin = 20;          // ms per sampel vid global sökning
        const double GridStep = 10000;  // ms mellan lokala mätpunkter
        const double Window = 30000;    // ± fönster för lokala mätpunkter
        const double LocalStep = 50;    // ms upplösning lokalt

        static readonly double[][] FpsPairs = {
            new double[] { 25, 23.976 }, new double[] { 23.976, 25 },
            new double[] { 24, 23.976 }, new double[] { 23.976, 24 },
            new double[] { 25, 24 },     new double[] { 24, 25 },
        };

        // ---------- hjälpare
        public static Iv[] Merge(IEnumerable<Iv> src)
        {
            var l = src.Where(x => x.E > x.S).OrderBy(x => x.S).ToList();
            var r = new List<Iv>();
            foreach (var x in l)
            {
                if (r.Count > 0 && x.S <= r[r.Count - 1].E)
                {
                    var last = r[r.Count - 1];
                    if (x.E > last.E) { last.E = x.E; r[r.Count - 1] = last; }
                }
                else r.Add(x);
            }
            return r.ToArray();
        }

        static Iv[] ToIv(List<Cue> cues, Func<double, double> f)
        {
            return Merge(cues.Select(c => new Iv(f(c.Start), f(c.End))));
        }

        static double Total(Iv[] a) { double t = 0; foreach (var x in a) t += x.E - x.S; return t; }

        public static double Overlap(Iv[] a, Iv[] b)
        {
            int i = 0, j = 0; double ov = 0;
            while (i < a.Length && j < b.Length)
            {
                double s = Math.Max(a[i].S, b[j].S), e = Math.Min(a[i].E, b[j].E);
                if (e > s) ov += e - s;
                if (a[i].E < b[j].E) i++; else j++;
            }
            return ov;
        }

        public static double Score(Iv[] a, Iv[] b)
        {
            double ta = Total(a), tb = Total(b);
            if (ta <= 0 || tb <= 0) return 0;
            return Overlap(a, b) / Math.Sqrt(ta * tb);
        }

        public static double Score(List<Cue> refc, List<Cue> tgt)
        {
            return Score(ToIv(refc, x => x), ToIv(tgt, x => x));
        }

        static double[] Signal(Iv[] iv, int n)
        {
            var a = new double[n];
            foreach (var x in iv)
            {
                double s = x.S / Bin, e = x.E / Bin;
                if (e <= 0) continue;
                if (s < 0) s = 0;
                int i0 = (int)Math.Floor(s), i1 = (int)Math.Ceiling(e);
                for (int i = i0; i < i1 && i < n; i++)
                {
                    double ov = Math.Min(e, i + 1) - Math.Max(s, i);
                    if (ov > 0) a[i] = Math.Min(1, a[i] + ov);
                }
            }
            return a;
        }

        static void FFT(double[] re, double[] im, bool inverse)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j)
                {
                    double t = re[i]; re[i] = re[j]; re[j] = t;
                    t = im[i]; im[i] = im[j]; im[j] = t;
                }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double ang = 2 * Math.PI / len * (inverse ? 1 : -1);
                int half = len >> 1;
                var wr = new double[half]; var wi = new double[half];
                for (int k = 0; k < half; k++) { wr[k] = Math.Cos(ang * k); wi[k] = Math.Sin(ang * k); }
                for (int i = 0; i < n; i += len)
                {
                    for (int k = 0; k < half; k++)
                    {
                        int a = i + k, b = a + half;
                        double xr = re[b] * wr[k] - im[b] * wi[k];
                        double xi = re[b] * wi[k] + im[b] * wr[k];
                        re[b] = re[a] - xr; im[b] = im[a] - xi;
                        re[a] += xr; im[a] += xi;
                    }
                }
            }
            if (inverse) for (int i = 0; i < n; i++) { re[i] /= n; im[i] /= n; }
        }

        static string Fmt(double v) { return v.ToString("0.###", CultureInfo.GetCultureInfo("sv-SE")); }

        // ---------- repliksstarter: översättningar börjar nästan alltid samtidigt som originalet,
        // vilket ger en mycket skarpare träff än bara "när det pratas" i tät dialog.
        const double OnsetTol = 300; // ms

        static int Nearest(double[] a, double v)
        {
            int i = Array.BinarySearch(a, v);
            if (i >= 0) return i;
            i = ~i;
            if (i == 0) return 0;
            if (i >= a.Length) return a.Length - 1;
            return (v - a[i - 1] <= a[i] - v) ? i - 1 : i;
        }

        static double OnsetKernel(double[] refSt, double t)
        {
            if (refSt.Length == 0) return 0;
            double d = Math.Abs(refSt[Nearest(refSt, t)] - t);
            return d >= OnsetTol ? 0 : 1 - d / OnsetTol;
        }

        static double Onset(double[] refSt, IEnumerable<double> starts)
        {
            double sum = 0; int n = 0;
            foreach (var s in starts) { sum += OnsetKernel(refSt, s); n++; }
            return n == 0 ? 0 : sum / n;
        }

        // kombinerad passform: överlapp + repliksstarter
        static double Fit(Iv[] refIv, double[] refSt, List<Cue> tgt, Func<double, double> f)
        {
            return 0.5 * Score(refIv, ToIv(tgt, f)) + 0.5 * Onset(refSt, tgt.Select(c => f(c.Start)));
        }

        // ---------- huvudfunktion
        // Först som vanligt (samma hastighet eller en känd bildfrekvens). Går texten i en annan hastighet, t.ex. en tv-sändning som
        // spelades upp 1,9 % fortare, prövas den också. Den väljs bara om hela synken blir klart bättre av det.
        public static SyncResult Sync(List<Cue> refCues, List<Cue> tgtCues, SyncOptions opt, Action<int, string> progress)
        {
            if (progress == null) progress = (p, s) => { };
            double fit;
            var std = SyncAt(refCues, tgtCues, opt, 0, progress, out fit);
            if (!opt.DetectFramerate) return std;
            double speed = FindSpeed(refCues, tgtCues);
            if (speed == 0) return std;
            double fit2;
            var alt = SyncAt(refCues, tgtCues, opt, speed, progress, out fit2);
            return fit2 > fit + SpeedGain ? alt : std;
        }

        const double SpeedGain = 0.02;    // så mycket bättre måste synken bli för att en ovanlig hastighet ska väljas
        const double SpeedBin = 60, SpeedStep = 0.0004, SpeedMax = 0.05;

        // Hastigheten (0,95–1,05) där texten bäst följer referensen från början till slut. 0 = samma som förut eller en känd bildfrekvens.
        public static double FindSpeed(List<Cue> refCues, List<Cue> tgtCues)
        {
            const double MaxTime = 24 * 3600000.0;
            var rIv = ToIv(refCues.Where(c => c.Start <= MaxTime).Select(c => new Cue(c.Start, Math.Min(c.End, c.Start + 15000), "")).ToList(), x => x);
            var tl = tgtCues.Where(c => c.Start <= MaxTime).ToList();
            var tIv = ToIv(tl, x => x);
            // en kort text räcker inte för att skilja en annan hastighet från ett klipp
            if (rIv.Length < 50 || tIv.Length < 50 || tIv[tIv.Length - 1].E - tIv[0].S < 600000) return 0;
            int la = (int)(rIv[rIv.Length - 1].E / SpeedBin) + 2, lb = (int)(tIv[tIv.Length - 1].E * (1 + SpeedMax) / SpeedBin) + 2;
            int n = 1; while (n < la + lb) n <<= 1;
            var ar = Centered(rIv, la, n); var ai = new double[n];
            FFT(ar, ai, false);
            Func<double, double> peak = sc =>
            {
                var br = Centered(ToIv(tl, x => x * sc), lb, n); var bi = new double[n];
                FFT(br, bi, false);
                for (int k = 0; k < n; k++)
                {
                    double r = ar[k] * br[k] + ai[k] * bi[k], im = ai[k] * br[k] - ar[k] * bi[k];
                    br[k] = r; bi[k] = im;
                }
                FFT(br, bi, true);
                return br.Max() / Math.Sqrt(sc);
            };
            int steps = (int)Math.Round(SpeedMax / SpeedStep);
            var v = new double[2 * steps + 1];
            System.Threading.Tasks.Parallel.For(0, v.Length, i => v[i] = peak(1 + (i - steps) * SpeedStep));
            int best = 0; for (int i = 1; i < v.Length; i++) if (v[i] > v[best]) best = i;
            double s = 1 + (best - steps) * SpeedStep, top = v[best];
            foreach (double d in new[] { -0.0002, -0.0001, 0.0001, 0.0002 })
            {
                double x = 1 + (best - steps) * SpeedStep + d, y = peak(x);
                if (y > top) { top = y; s = x; }
            }
            var known = new List<double> { 1 };
            foreach (var f in FpsPairs) known.Add(f[0] / f[1]);
            if (known.Any(k => Math.Abs(k - s) < 0.0006)) return 0;
            return top > 1.05 * known.Max(k => peak(k)) ? s : 0;
        }

        // "Tal pågår" med medelvärdet borträknat, så att en topp betyder att mönstret stämmer och inte bara att det pratas mycket
        static double[] Centered(Iv[] iv, int len, int n)
        {
            var a = new double[n];
            foreach (var x in iv)
                for (int i = Math.Max(0, (int)(x.S / SpeedBin)); i < len && i * SpeedBin < x.E; i++)
                    a[i] = Math.Min(1, a[i] + Math.Max(0, Math.Min(x.E / SpeedBin, i + 1) - Math.Max(x.S / SpeedBin, i)));
            double m = 0; for (int i = 0; i < len; i++) m += a[i];
            m /= len;
            for (int i = 0; i < len; i++) a[i] -= m;
            return a;
        }

        // speed = 0: samma hastighet eller en känd bildfrekvens. Annars räknas texten om med just den hastigheten.
        // fit = hur väl resultatet passar referensen (överlapp och repliksstarter)
        static SyncResult SyncAt(List<Cue> refCues, List<Cue> tgtCues, SyncOptions opt, double speed, Action<int, string> progress, out double fit)
        {
            if (refCues.Count < 5) throw new Exception("Referensen har för få repliker (" + refCues.Count + ").");
            if (tgtCues.Count < 5) throw new Exception("Undertexten som ska synkas har för få repliker (" + tgtCues.Count + ").");

            var res = new SyncResult();
            // orimliga tider (t.ex. en felaktig rad på 500 timmar) skulle annars äta upp minnet
            const double MaxTime = 24 * 3600000.0;
            int badRef = refCues.Count(c => c.Start > MaxTime);
            int badTgt = tgtCues.Count(c => c.Start > MaxTime);
            if (badRef > 0) refCues = refCues.Where(c => c.Start <= MaxTime).ToList();
            if (badTgt > 0)
            {
                tgtCues = tgtCues.Where(c => c.Start <= MaxTime).ToList();
                res.Notes.Add(badTgt + " rad(er) med orimlig tid (över 24 timmar) hoppades över.");
            }
            // väldigt långa repliker (skyltar, sångtexter) styr inte synken
            refCues = refCues.Select(c => new Cue(c.Start, Math.Min(c.End, c.Start + 15000), c.Text)).ToList();
            Iv[] refIv = ToIv(refCues, x => x);
            if (refIv.Length < 5 || ToIv(tgtCues, x => x).Length < 5)
                throw new InvalidDataException("Undertexterna har för få repliker med giltiga tider för att kunna synkas.");
            double[] refSt = refCues.Select(c => c.Start).OrderBy(x => x).ToArray();
            res.ScoreBefore = Score(refIv, ToIv(tgtCues, x => x));

            // 1) Global sökning: förskjutning (+ bildfrekvens) via korskorrelation
            progress(5, "Söker global förskjutning…");
            var scales = new List<double[]>();
            scales.Add(new double[] { speed > 0 ? speed : 1, 0, 0 });
            if (opt.DetectFramerate && speed == 0)
                foreach (var p in FpsPairs) scales.Add(new double[] { p[0] / p[1], p[0], p[1] });

            double refEnd = refIv[refIv.Length - 1].E;
            double tgtEnd = tgtCues.Max(c => c.End) * scales.Max(s => s[0]);
            int la = (int)Math.Ceiling(refEnd / Bin) + 2;
            int lb = (int)Math.Ceiling(tgtEnd / Bin) + 2;
            int N = 1; while (N < la + lb) N <<= 1;

            var ar = new double[N]; var ai = new double[N];
            Array.Copy(Signal(refIv, la), ar, la);
            FFT(ar, ai, false);

            double bestNorm = -1, bestOff = 0, bestScale = scales[0][0], norm1 = -1; int bestIdx = 0;
            double[] perScaleNorm = new double[scales.Count];
            double[] perScaleOff = new double[scales.Count];
            int maxShift = (int)(opt.MaxOffsetSec * 1000 / Bin);
            for (int si = 0; si < scales.Count; si++)
            {
                double sc = scales[si][0];
                progress(5 + 40 * si / scales.Count, "Testar " + (sc == 1 ? "samma bildfrekvens" : Fmt(scales[si][1]) + " → " + Fmt(scales[si][2]) + " fps") + "…");
                Iv[] tIv = ToIv(tgtCues, x => x * sc);
                var br = new double[N]; var bi = new double[N];
                Array.Copy(Signal(tIv, lb), br, lb);
                FFT(br, bi, false);
                for (int k = 0; k < N; k++)
                {
                    double r = ar[k] * br[k] + ai[k] * bi[k];
                    double im = ai[k] * br[k] - ar[k] * bi[k];
                    br[k] = r; bi[k] = im;
                }
                FFT(br, bi, true);
                double best = -1; int bestK = 0;
                for (int k = 0; k < N; k++)
                {
                    int shift = k < N / 2 ? k : k - N;
                    if (Math.Abs(shift) > maxShift) continue;
                    if (br[k] > best) { best = br[k]; bestK = shift; }
                }
                // finjustera exakt (1 ms) runt toppen
                double off0 = bestK * Bin, fineBest = -1, fineOff = off0;
                for (double d = off0 - 2 * Bin; d <= off0 + 2 * Bin; d += 2)
                {
                    double dd = d;
                    double s = Fit(refIv, refSt, tgtCues, x => x * sc + dd);
                    if (s > fineBest) { fineBest = s; fineOff = d; }
                }
                perScaleNorm[si] = fineBest; perScaleOff[si] = fineOff;
                if (si == 0) norm1 = fineBest;
                if (fineBest > bestNorm) { bestNorm = fineBest; bestOff = fineOff; bestScale = sc; bestIdx = si; }
            }
            // kräv tydlig vinst för att byta bildfrekvens
            if (bestIdx != 0 && bestNorm < norm1 * 1.06 + 0.01)
            {
                bestIdx = 0; bestScale = scales[0][0]; bestNorm = norm1; bestOff = perScaleOff[0];
            }
            res.Scale = bestScale;
            res.OffsetMs = bestOff;
            if (bestIdx != 0)
                res.FpsText = "Undertexten var gjord för " + Fmt(scales[bestIdx][1]) + " fps – omräknad till " + Fmt(scales[bestIdx][2]) + " fps";

            if (speed > 0)
                res.FpsText = "Undertexten var gjord för en version som går " + Math.Abs(speed - 1).ToString("0.0 %", CultureInfo.GetCultureInfo("sv-SE")) +
                    (speed > 1 ? " fortare" : " långsammare") + " än referensen – omräknad";

            double gScale = bestScale, gOff = bestOff;
            Func<double, double> gT = x => x * gScale + gOff;
            Iv[] tgtG = null; double[] tgtStG = null; double scoreGlobal = 0;
            double R = opt.LocalRangeSec * 1000;
            int K = (int)Math.Round(2 * R / LocalStep) + 1;
            List<double> grid = null; double[][] scores = null; double[] speech = null;
            double la_ = 0, lb_ = 0; int inl = 0, pts = 0;

            for (int pass = 0; pass < 2; pass++)
            {
                tgtG = ToIv(tgtCues, gT);
                tgtStG = tgtCues.Select(c => gT(c.Start)).OrderBy(x => x).ToArray();
                scoreGlobal = Fit(refIv, refSt, tgtCues, gT);

                // 2) Lokala mätpunkter
                progress(50, "Mäter lokala avvikelser…");
                double gFrom = Math.Max(0, tgtG[0].S), gTo = tgtG[tgtG.Length - 1].E;
                grid = new List<double>();
                for (double g = gFrom; g <= gTo + 1; g += GridStep) grid.Add(g);
                scores = new double[grid.Count][];
                speech = new double[grid.Count];
                for (int i = 0; i < grid.Count; i++)
                {
                    scores[i] = LocalScores(refIv, tgtG, refSt, tgtStG, grid[i], Window, R, LocalStep, K, out speech[i]);
                    if (i % 20 == 0) progress(50 + 30 * i / Math.Max(1, grid.Count), "Mäter lokala avvikelser…");
                }

                // 2a) Linjär driftkorrigering (enkel/smart)
                FitLinear(grid, scores, speech, R, K, out la_, out lb_, out inl, out pts);

                // Motsvarar driften en känd bildfrekvensomräkning (t.ex. 4,3 % = 25 → 23,976) som den globala
                // sökningen missade (vanligt med ljud som referens eller korta klipp)? Byt till exakt bildfrekvens och gör om.
                if (pass > 0 || !opt.DetectFramerate || pts < 5 || Math.Abs(la_) < 0.0005) break;
                double total = gScale * (1 + la_);
                int snap = -1;
                for (int si = 1; si < scales.Count; si++) if (Math.Abs(total - scales[si][0]) < 0.0025) snap = si;
                if (snap < 0 || Math.Abs(scales[snap][0] - gScale) < 1e-6) break;
                double newScale = scales[snap][0], guess = gOff * (1 + la_) + lb_, bestS = -1, bestO = guess;
                for (double d = guess - 1500; d <= guess + 1500; d += 20)
                {
                    double dd = d;
                    double s = Fit(refIv, refSt, tgtCues, x => x * newScale + dd);
                    if (s > bestS) { bestS = s; bestO = d; }
                }
                gScale = newScale; gOff = bestO; bestIdx = snap;
                res.Scale = gScale; res.OffsetMs = gOff;
                res.FpsText = "Undertexten var gjord för " + Fmt(scales[snap][1]) + " fps – omräknad till " + Fmt(scales[snap][2]) + " fps";
            }            if (Math.Abs(la_) > 0.02) { la_ = 0; lb_ = 0; pts = 0; } // större drift än 2 % utan känd bildfrekvens är orimlig
            List<Cue> outLinear = null; double scoreLinear = scoreGlobal;
            {
                double a = la_, b = lb_;
                Func<double, double> lt = x => { double y = gT(x); return y + a * y + b; };
                double s = Fit(refIv, refSt, tgtCues, lt);
                if (pts >= 5 && s > scoreGlobal)
                {
                    // finjustera b
                    double bb = b, best = s;
                    for (double d = b - 60; d <= b + 60; d += 5)
                    {
                        double dd = d;
                        double s2 = Fit(refIv, refSt, tgtCues, x => { double y = gT(x); return y + a * y + dd; });
                        if (s2 > best) { best = s2; bb = d; }
                    }
                    b = bb;
                    Func<double, double> lt2 = x => { double y = gT(x); return y + a * y + bb; };
                    outLinear = tgtCues.Select(c => new Cue(lt2(c.Start), lt2(c.End), c.Text)).ToList();
                    scoreLinear = best;
                    la_ = a; lb_ = b;
                }
            }
            if (outLinear == null)
            {
                outLinear = tgtCues.Select(c => new Cue(gT(c.Start), gT(c.End), c.Text)).ToList();
                la_ = 0; lb_ = 0;
            }
            double inlierFrac = pts > 0 ? (double)inl / pts : 1;

            List<Cue> output = outLinear; double scoreOut = scoreLinear;
            res.Method = "Förskjutning" + (bestIdx != 0 ? " + bildfrekvens" : speed > 0 ? " + hastighet" : "") + (la_ != 0 ? " + driftkorrigering" : "");
            res.OffsetMs = gOff + lb_;
            res.DriftMsPerHour = la_ * 3600000;

            // 2b) Styckvis (klipp/reklampauser)
            if (opt.Mode != SyncMode.Simple)
            {
                progress(82, "Letar efter klipp och pauser…");
                List<Segment> segs;
                List<Cue> outPw = Piecewise(refIv, refSt, tgtCues, gT, grid, scores, R, K, opt.RefineCues, out segs);
                double scorePw = Fit(refIv, refSt, outPw, x => x);
                bool usePw = opt.Mode == SyncMode.Advanced
                    ? scorePw > scoreOut
                    : (segs.Count > 1 && scorePw > scoreOut + 0.015 && inlierFrac < 0.9);
                if (usePw)
                {
                    output = outPw; scoreOut = scorePw;
                    res.Segments = segs;
                    res.Method = "Styckvis synk (" + segs.Count + " avsnitt)" + (bestIdx != 0 ? " + bildfrekvens" : speed > 0 ? " + hastighet" : "");
                    res.DriftMsPerHour = 0;
                    res.OffsetMs = gOff + (segs.Count > 0 ? segs[0].OffsetMs : 0);
                    for (int i = 0; i < segs.Count; i++) segs[i].OffsetMs += gOff;
                }
                else if (opt.Mode == SyncMode.Smart && inlierFrac < 0.7)
                {
                    res.Notes.Add("Delar av texten följer inte samma förskjutning. Prova metoden \"Avancerad\" om resultatet är fel.");
                }
            }

            // output[i] hör till tgtCues[i] här (sorteras först nedan) → spara tiden före synk
            if (output.Count == tgtCues.Count)
                for (int i = 0; i < output.Count; i++) { output[i].OrigStart = tgtCues[i].Start; output[i].Raw = tgtCues[i].Raw; }
            foreach (var c in output) { if (c.Start < 0) c.Start = 0; if (c.End < c.Start) c.End = c.Start; }
            output.Sort((x, y) => x.Start.CompareTo(y.Start));
            res.Output = output;
            res.ScoreAfter = Score(refIv, ToIv(output, x => x));
            if (res.ScoreAfter < 0.35)
                res.Notes.Add("Låg matchning. Kontrollera att referensen och undertexten hör till samma film/avsnitt.");
            progress(100, "Klart");
            fit = scoreOut;
            return res;
        }

        // Poäng (andel av måltextens tal som överlappar referensen) för varje förskjutning -R..R
        static double[] LocalScores(Iv[] refM, Iv[] tgt, double[] refSt, double[] tgtSt, double g, double W, double R, double step, int K, out double tgtSpeech)
        {
            var ov = OverlapScores(refM, tgt, g, W, R, step, K, out tgtSpeech);
            // repliksstarter
            var on = new double[K];
            int n = 0;
            int i0 = Array.BinarySearch(tgtSt, g - W); if (i0 < 0) i0 = ~i0;
            for (int i = i0; i < tgtSt.Length && tgtSt[i] < g + W; i++)
            {
                double ts = tgtSt[i]; n++;
                int r0 = Array.BinarySearch(refSt, ts - R - OnsetTol); if (r0 < 0) r0 = ~r0;
                for (int r = r0; r < refSt.Length && refSt[r] <= ts + R + OnsetTol; r++)
                {
                    double d0 = refSt[r] - ts;
                    int k0 = Math.Max(0, (int)Math.Ceiling((d0 - OnsetTol + R) / step));
                    int k1 = Math.Min(K - 1, (int)Math.Floor((d0 + OnsetTol + R) / step));
                    for (int k = k0; k <= k1; k++)
                    {
                        double w = 1 - Math.Abs(-R + k * step - d0) / OnsetTol;
                        if (w > 0) on[k] += w;
                    }
                }
            }
            if (n > 0) for (int k = 0; k < K; k++) ov[k] = 0.5 * ov[k] + 0.5 * Math.Min(1, on[k] / n);
            else for (int k = 0; k < K; k++) ov[k] *= 0.5;
            return ov;
        }

        static double[] OverlapScores(Iv[] refM, Iv[] tgt, double g, double W, double R, double step, int K, out double tgtSpeech)
        {
            var sc = new double[K];
            double lo = g - W, hi = g + W;
            tgtSpeech = 0;
            var tl = new List<Iv>();
            int t0 = LowerBoundE(tgt, lo);
            for (int t = t0; t < tgt.Length && tgt[t].S < hi; t++)
            {
                double s = Math.Max(tgt[t].S, lo), e = Math.Min(tgt[t].E, hi);
                if (e > s) { tl.Add(new Iv(s, e)); tgtSpeech += e - s; }
            }
            if (tgtSpeech <= 0) return sc;
            int r0 = LowerBoundE(refM, lo - R);
            for (int r = r0; r < refM.Length && refM[r].S < hi + R; r++)
            {
                double rs = refM[r].S, re = refM[r].E;
                foreach (var t in tl)
                {
                    double dmin = rs - t.E, dmax = re - t.S;
                    int k0 = Math.Max(0, (int)Math.Ceiling((dmin + R) / step));
                    int k1 = Math.Min(K - 1, (int)Math.Floor((dmax + R) / step));
                    for (int k = k0; k <= k1; k++)
                    {
                        double d = -R + k * step;
                        double ov = Math.Min(re, t.E + d) - Math.Max(rs, t.S + d);
                        if (ov > 0) sc[k] += ov;
                    }
                }
            }
            for (int k = 0; k < K; k++) sc[k] /= tgtSpeech;
            return sc;
        }

        static int LowerBoundE(Iv[] a, double v)
        {
            int lo = 0, hi = a.Length;
            while (lo < hi) { int m = (lo + hi) / 2; if (a[m].E <= v) lo = m + 1; else hi = m; }
            return lo;
        }

        static void FitLinear(List<double> grid, double[][] scores, double[] speech, double R, int K,
            out double a, out double b, out int inliers, out int points)
        {
            var xs = new List<double>(); var ys = new List<double>();
            for (int i = 0; i < grid.Count; i++)
            {
                if (speech[i] < 3000) continue;
                double[] s = scores[i];
                int bk = 0; for (int k = 1; k < K; k++) if (s[k] > s[bk]) bk = k;
                double second = 0;
                int ex = (int)(700 / LocalStep);
                for (int k = 0; k < K; k++) if (Math.Abs(k - bk) > ex && s[k] > second) second = s[k];
                if (s[bk] < 0.4 || s[bk] - second < 0.08) continue;
                xs.Add(grid[i]); ys.Add(-R + bk * LocalStep);
            }
            points = xs.Count; a = 0; b = 0; inliers = 0;
            if (points < 5) return;
            var sorted = ys.OrderBy(v => v).ToList();
            b = sorted[sorted.Count / 2];
            double[] thr = { 500, 300, 200, 150 };
            foreach (double th in thr)
            {
                double sx = 0, sy = 0, sxx = 0, sxy = 0; int n = 0;
                for (int i = 0; i < xs.Count; i++)
                {
                    if (Math.Abs(ys[i] - (a * xs[i] + b)) > th) continue;
                    sx += xs[i]; sy += ys[i]; sxx += xs[i] * xs[i]; sxy += xs[i] * ys[i]; n++;
                }
                if (n < 5) break;
                double den = n * sxx - sx * sx;
                if (Math.Abs(den) < 1e-9) { a = 0; b = sy / n; }
                else { a = (n * sxy - sx * sy) / den; b = (sy - a * sx) / n; }
                inliers = n;
            }
            // orimlig drift (> 2 %) → ignorera lutning
            if (Math.Abs(a) > 0.06) { a = 0; b = sorted[sorted.Count / 2]; }
        }

        static List<Cue> Piecewise(Iv[] refIv, double[] refSt, List<Cue> tgt, Func<double, double> gT, List<double> grid,
            double[][] scores, double R, int K, bool refine, out List<Segment> segs)
        {
            int G = grid.Count;
            const double Lambda = 0.03;   // kostnad för små steg (drift)
            const double Jump = 1.2;      // kostnad för hopp (klipp)
            const double Prior = 0.05;    // liten dragning mot 0
            var dp = new double[K]; var nd = new double[K];
            var back = new int[G][];
            for (int k = 0; k < K; k++) dp[k] = -scores[0][k] + Prior * Math.Abs(-R + k * LocalStep) / R;
            for (int i = 1; i < G; i++)
            {
                back[i] = new int[K];
                int bp = 0; for (int k = 1; k < K; k++) if (dp[k] < dp[bp]) bp = k;
                for (int k = 0; k < K; k++)
                {
                    double best = dp[k]; int arg = k;
                    if (k > 0 && dp[k - 1] + Lambda < best) { best = dp[k - 1] + Lambda; arg = k - 1; }
                    if (k < K - 1 && dp[k + 1] + Lambda < best) { best = dp[k + 1] + Lambda; arg = k + 1; }
                    if (dp[bp] + Jump < best) { best = dp[bp] + Jump; arg = bp; }
                    nd[k] = best - scores[i][k];
                    back[i][k] = arg;
                }
                var t = dp; dp = nd; nd = t;
            }
            var path = new int[G];
            int last = 0; for (int k = 1; k < K; k++) if (dp[k] < dp[last]) last = k;
            path[G - 1] = last;
            for (int i = G - 1; i > 0; i--) path[i - 1] = back[i][path[i]];
            var off = path.Select(k => -R + k * LocalStep).ToArray();

            // per replik: välj förskjutning från närmaste punkter
            var gArr = grid.ToArray();
            var outc = new List<Cue>();
            var cueOff = new double[tgt.Count];
            var mids = new double[tgt.Count];
            for (int ci = 0; ci < tgt.Count; ci++)
            {
                var c = tgt[ci];
                double mid = (gT(c.Start) + gT(c.End)) / 2;
                mids[ci] = mid;
                int i = Array.BinarySearch(gArr, mid);
                if (i < 0) i = ~i - 1;
                if (i < 0) i = 0;
                double o;
                if (i >= G - 1) o = off[G - 1];
                else if (Math.Abs(off[i] - off[i + 1]) <= LocalStep * 1.01)
                {
                    double f = (mid - gArr[i]) / (gArr[i + 1] - gArr[i]);
                    o = off[i] + (off[i + 1] - off[i]) * f;
                }
                else o = (mid - gArr[i] < gArr[i + 1] - mid) ? off[i] : off[i + 1];
                cueOff[ci] = o;
            }
            // gräns mellan två avsnitt: mätpunkterna ligger glest (10 s) och ser ±30 s,
            // så den verkliga brytpunkten kan ligga en bit från dem. Pröva alla repliker
            // ±25 s runt gränsen och välj EN brytpunkt som passar bäst.
            var boundary = new Dictionary<int, List<int>>();
            for (int i = 0; i < G - 1; i++)
            {
                if (Math.Abs(off[i] - off[i + 1]) <= LocalStep * 1.01) continue;
                double lo = gArr[i] - 25000, hi = gArr[i + 1] + 25000;
                if (i > 0 && Math.Abs(off[i - 1] - off[i]) > LocalStep * 1.01) lo = Math.Max(lo, (gArr[i - 1] + gArr[i]) / 2);
                if (i + 2 < G && Math.Abs(off[i + 1] - off[i + 2]) > LocalStep * 1.01) hi = Math.Min(hi, (gArr[i + 1] + gArr[i + 2]) / 2);
                var l = new List<int>();
                for (int ci = 0; ci < tgt.Count; ci++) if (mids[ci] >= lo && mids[ci] < hi) l.Add(ci);
                if (l.Count > 0) boundary[i] = l;
            }
            foreach (var kv in boundary)
            {
                int i = kv.Key; var idx = kv.Value; int m = idx.Count;
                var fa = idx.Select(ci => CueFit(refIv, refSt, tgt, gT, ci, off[i])).ToArray();
                var fb = idx.Select(ci => CueFit(refIv, refSt, tgt, gT, ci, off[i + 1])).ToArray();
                double tot = fb.Sum(), best = tot; int bestP = 0; double run = tot;
                for (int p = 1; p <= m; p++)
                {
                    run += fa[p - 1] - fb[p - 1];
                    if (run > best + 1e-6) { best = run; bestP = p; }
                }
                for (int j = 0; j < m; j++) cueOff[idx[j]] = j < bestP ? off[i] : off[i + 1];
            }

            // korta avsnitt (under ungefär en minut) syns inte i mätpunkterna ovan → finjustera per replik
            if (refine) RefineCues(refIv, refSt, tgt, gT, cueOff);

            // segmentlista + finjustering per avsnitt (±60 ms)
            segs = new List<Segment>();
            int startIdx = 0;
            for (int ci = 1; ci <= tgt.Count; ci++)
            {
                bool brk = ci == tgt.Count || Math.Abs(cueOff[ci] - cueOff[ci - 1]) > SegmentGap;
                if (!brk) continue;
                int a0 = startIdx, a1 = ci; // [a0, a1)
                var part = tgt.GetRange(a0, a1 - a0);
                var offs = cueOff.Skip(a0).Take(a1 - a0).ToArray();
                double bestD = 0, bestS = -1;
                double lo = part.Count > 0 ? gT(part[0].Start) - 3000 : 0;
                double hi = part.Count > 0 ? gT(part[part.Count - 1].End) + 3000 : 0;
                var refPart = Merge(refIv.Where(x => x.E > lo - R && x.S < hi + R));
                for (double d = -60; d <= 60; d += 5)
                {
                    var iv = new List<Iv>();
                    for (int j = 0; j < part.Count; j++) iv.Add(new Iv(gT(part[j].Start) + offs[j] + d, gT(part[j].End) + offs[j] + d));
                    double sc = 0.5 * Score(refPart, Merge(iv));
                    double on = 0;
                    for (int j = 0; j < part.Count; j++) on += OnsetKernel(refSt, gT(part[j].Start) + offs[j] + d);
                    sc += 0.5 * on / Math.Max(1, part.Count);
                    if (sc > bestS) { bestS = sc; bestD = d; }
                }
                for (int j = 0; j < part.Count; j++)
                    outc.Add(new Cue(gT(part[j].Start) + offs[j] + bestD, gT(part[j].End) + offs[j] + bestD, part[j].Text));
                if (part.Count > 0)
                {
                    double avg = offs.Average() + bestD;
                    segs.Add(new Segment { FromMs = gT(part[0].Start) + offs[0] + bestD, OffsetMs = avg });
                }
                startIdx = ci;
            }
            return outc;
        }

        // ---------- finjustering per replik (Viterbi över repliker i tidsordning)
        // Mätpunkterna i Piecewise ligger var 10:e s och ser ±30 s, så ett klipp som bara gäller
        // 15–60 s (t.ex. en förkortad scen) suddas ut och raderna där hamnar en till flera sekunder fel.
        // Här får varje replik en egen förskjutning inom ±RefineRange runt den nuvarande. Byte kostar Jump,
        // så det krävs flera repliker i rad som är överens. Raderna får inte heller hamna i fel ordning.
        const double RefineRange = 6000, RefineStep = 50, RefineJump = 1.0, RefinePrior = 0.1;
        const double SegmentGap = 500;   // större skillnad i förskjutning mellan två rader i följd = gräns mellan två avsnitt

        // Hur väl en rad på tiden s–e passar referensen: hälften träff på en repliksstart, hälften överlapp. refIv ska vara sammanslagen (Merge).
        public static double CueScore(Iv[] refIv, double[] refSt, double s, double e)
        {
            double on = OnsetKernel(refSt, s), ov = 0;
            if (e > s)
            {
                int r = LowerBoundE(refIv, s);
                for (; r < refIv.Length && refIv[r].S < e; r++)
                {
                    double o = Math.Min(e, refIv[r].E) - Math.Max(s, refIv[r].S);
                    if (o > 0) ov += o;
                }
                ov /= e - s;
            }
            return 0.5 * on + 0.5 * ov;
        }

        static void RefineCues(Iv[] refIv, double[] refSt, List<Cue> tgt, Func<double, double> gT, double[] cueOff)
        {
            int n = tgt.Count;
            if (n < 3) return;
            int K = (int)Math.Round(2 * RefineRange / RefineStep) + 1, mid = K / 2;
            var ord = Enumerable.Range(0, n).OrderBy(i => tgt[i].Start).ToArray();
            var S = new double[n]; var E = new double[n];
            for (int j = 0; j < n; j++) { int ci = ord[j]; S[j] = gT(tgt[ci].Start) + cueOff[ci]; E[j] = gT(tgt[ci].End) + cueOff[ci]; }
            const double Inf = 1e18;
            var dp = new double[K]; var nd = new double[K]; var pre = new double[K]; var preArg = new int[K];
            var back = new int[n][];
            Func<int, int, double> local = (j, k) =>
            {
                double d = -RefineRange + k * RefineStep;
                return -CueScore(refIv, refSt, S[j] + d, E[j] + d) + RefinePrior * Math.Abs(d) / RefineRange;
            };
            for (int k = 0; k < K; k++) dp[k] = local(0, k);
            for (int j = 1; j < n; j++)
            {
                back[j] = new int[K];
                // tillåtet: ny start för j får inte ligga före föregående rads nya slut (utöver den överlappning som redan fanns)
                double origOverlap = Math.Max(0, gT(tgt[ord[j - 1]].End) - gT(tgt[ord[j]].Start));
                double slack = S[j] - E[j - 1] + origOverlap + 100; // dPrev ≤ dCur + slack
                pre[0] = dp[0]; preArg[0] = 0;
                for (int k = 1; k < K; k++) { if (dp[k] < pre[k - 1]) { pre[k] = dp[k]; preArg[k] = k; } else { pre[k] = pre[k - 1]; preArg[k] = preArg[k - 1]; } }
                // Vid gränsen mellan två avsnitt (cueOff byter nivå) får raden utan kostnad också behålla förra radens hela förskjutning,
                // alltså höra till avsnittet före. Då kostar det ett byte att flytta gränsen några rader. Utan detta kostar det två,
                // lika mycket som en tredje, påhittad nivå, och en slumpträff mot ljudet avgör (Blacklist S01E05 vid 25:15: gränsen
                // låg tre rader för tidigt, och raderna hamnade 2,15 s fel i stället för på avsnittet före).
                double level = cueOff[ord[j]] - cueOff[ord[j - 1]];
                int same = Math.Abs(level) > SegmentGap ? (int)Math.Round(level / RefineStep) : 0;
                bool any = false;
                for (int k = 0; k < K; k++)
                {
                    int maxPrev = (int)Math.Floor((k * RefineStep + slack) / RefineStep + 1e-9);
                    double best = Inf; int arg = -1;
                    if (k <= maxPrev) { best = dp[k]; arg = k; }
                    int ks = k + same;
                    if (same != 0 && ks >= 0 && ks < K && ks <= maxPrev && dp[ks] < best) { best = dp[ks]; arg = ks; }
                    if (maxPrev >= 0)
                    {
                        int mp = Math.Min(K - 1, maxPrev);
                        if (pre[mp] + RefineJump < best) { best = pre[mp] + RefineJump; arg = preArg[mp]; }
                    }
                    if (arg < 0) { nd[k] = Inf; back[j][k] = mid; continue; }
                    nd[k] = best + local(j, k); back[j][k] = arg; any = true;
                }
                if (!any) return; // ordningen går inte att rädda inom intervallet – lämna som det är
                var t = dp; dp = nd; nd = t;
            }
            int last = 0; for (int k = 1; k < K; k++) if (dp[k] < dp[last]) last = k;
            if (dp[last] >= Inf / 2) return;
            var path = new int[n]; path[n - 1] = last;
            for (int j = n - 1; j > 0; j--) path[j - 1] = back[j][path[j]];
            for (int j = 0; j < n; j++) cueOff[ord[j]] += -RefineRange + path[j] * RefineStep;
        }

        static double CueFit(Iv[] refIv, double[] refSt, List<Cue> tgt, Func<double, double> gT, int ci, double o)
        {
            double sum = 0;
            for (int j = ci; j <= ci; j++)
            {
                double w = 1;
                double s = gT(tgt[j].Start) + o, e = gT(tgt[j].End) + o;
                sum += w * 2000 * OnsetKernel(refSt, s);
                int r = LowerBoundE(refIv, s);
                for (; r < refIv.Length && refIv[r].S < e; r++)
                {
                    double ov = Math.Min(e, refIv[r].E) - Math.Max(s, refIv[r].S);
                    if (ov > 0) sum += w * ov;
                }
            }
            return sum;
        }

        public static List<Cue> ApplyExtra(List<Cue> cues, double extraMs)
        {
            return cues.Select(c => new Cue(Math.Max(0, c.Start + extraMs), Math.Max(0, c.End + extraMs), c.Text) { OrigStart = c.OrigStart, Raw = c.Raw, MeaningAlt = c.MeaningAlt + extraMs, MeaningAltEnd = c.MeaningAltEnd + extraMs, MeaningOff = c.MeaningOff }).ToList();
        }
    }
}

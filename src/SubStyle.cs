// Text Sync - textens utseende: typsnitt, storlek, stil, färg och plats.
// En SRT-fil har ingen plats för det: där bestämmer spelaren. Ett eget utseende sparas därför som ASS, som de flesta spelare på datorn följer.
// Här finns också det som läser vilket utseende en fil redan har (StyleInfo).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace TextSync
{
    public enum TextEdge { Outline = 0, Shadow = 1, Box = 2 }

    public class SubStyle
    {
        // ASS räknar i en tänkt bild som är 1920 × 1080 stor. Spelaren skalar om till filmens riktiga storlek.
        public const int PlayW = 1920, PlayH = 1080, BaseSize = 66;
        public const int MinSize = 50, MaxSize = 200, MaxMargin = 40;

        public string Font = "Arial";     // finns i Windows och Mac, och liknande typsnitt finns i nästan alla spelare
        public int Size = 100;            // procent av den rekommenderade storleken
        public bool Bold, Italic;
        public Color Color = Color.White;
        public TextEdge Edge = TextEdge.Outline;
        public int Align = 2;             // som siffrorna på ett numeriskt tangentbord: 2 = längst ner i mitten, 8 = längst upp i mitten
        public int Margin = 5;            // avstånd till kanten i procent av bildens höjd

        public static SubStyle Recommended { get { return new SubStyle(); } }

        // Inställningen: Own = eget utseende (ASS), annars bestämmer spelaren (SRT)
        public static bool Own;
        public static SubStyle Current = new SubStyle();

        public static string Ext { get { return Own ? ".ass" : ".srt"; } }
        public static string OtherExt(string path) { return IsAss(path) ? ".srt" : ".ass"; }
        public static bool IsAss(string path) { return path != null && path.EndsWith(".ass", StringComparison.OrdinalIgnoreCase); }
        public static string SaveFilter { get { return Own ? "ASS-undertext med eget utseende (*.ass)|*.ass|SRT-undertext utan utseendet (*.srt)|*.srt" : "SRT-undertext (*.srt)|*.srt"; } }

        public SubStyle Clone() { return (SubStyle)MemberwiseClone(); }
        public bool Same(SubStyle o) { return o != null && ToSetting() == o.ToSetting(); }

        // ---- sparas i settings.txt (textstyle) som "Arial|100|0|0|FFFFFF|0|2|5"
        public string ToSetting()
        {
            return string.Join("|", CleanFont(Font), Size, Bold ? 1 : 0, Italic ? 1 : 0, Hex(Color), (int)Edge, Align, Margin);
        }
        public static SubStyle Parse(string s)
        {
            var r = new SubStyle();
            var p = (s ?? "").Split('|');
            int size, edge, align, margin, rgb;
            if (p.Length != 8 || p[0].Trim().Length == 0 || !int.TryParse(p[1], out size) || !int.TryParse(p[5], out edge) || !int.TryParse(p[6], out align) || !int.TryParse(p[7], out margin)
                || !int.TryParse(p[4], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb)) return r;
            r.Font = CleanFont(p[0]); r.Size = Clamp(size, MinSize, MaxSize); r.Bold = p[2] == "1"; r.Italic = p[3] == "1";
            r.Color = Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
            r.Edge = edge >= 0 && edge <= 2 ? (TextEdge)edge : TextEdge.Outline;
            r.Align = align >= 1 && align <= 9 ? align : 2; r.Margin = Clamp(margin, 0, MaxMargin);
            return r;
        }
        public static void Load()
        {
            Own = Tools.GetSetting("ownstyle", "0") == "1";
            Current = Parse(Tools.GetSetting("textstyle", ""));
        }
        public static void Store(bool own, SubStyle s)
        {
            Own = own; Current = s.Clone();
            Tools.SetSetting("ownstyle", own ? "1" : "0");
            Tools.SetSetting("textstyle", s.ToSetting());
            Log.Info("Textens utseende: " + (own ? "eget, " + s.Describe() : "spelaren bestämmer"));
        }

        internal static int Clamp(int v, int lo, int hi) { return Math.Max(lo, Math.Min(hi, v)); }
        public static string Hex(Color c) { return c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }
        // kommatecken skiljer fälten i ASS, och | i inställningen
        static string CleanFont(string f) { f = Regex.Replace(f ?? "", @"[,|{}\\\r\n]", "").Trim().TrimStart('@'); return f.Length == 0 ? "Arial" : f; }

        static readonly KeyValuePair<string, int>[] ColorNames = {
            new KeyValuePair<string, int>("vit", 0xFFFFFF), new KeyValuePair<string, int>("ljusgul", 0xFFEC8C), new KeyValuePair<string, int>("gul", 0xFFFF00),
            new KeyValuePair<string, int>("ljusgrå", 0xD0D0D0), new KeyValuePair<string, int>("turkos", 0x00FFFF), new KeyValuePair<string, int>("grön", 0x00FF00) };
        public static string[] Colors { get { return ColorNames.Select(k => k.Key).ToArray(); } }
        public static Color ColorAt(int i) { int v = ColorNames[i].Value; return Color.FromArgb(255, v >> 16, (v >> 8) & 255, v & 255); }
        public static string ColorName(Color c)
        {
            foreach (var k in ColorNames) if (k.Value == (c.ToArgb() & 0xFFFFFF)) return k.Key;
            return "#" + Hex(c);
        }

        static readonly string[] Places = { "längst ner till vänster", "längst ner i mitten", "längst ner till höger", "mitt i bilden till vänster", "mitt i bilden", "mitt i bilden till höger",
            "längst upp till vänster", "längst upp i mitten", "längst upp till höger" };
        public static string Place(int align) { return Places[Clamp(align, 1, 9) - 1]; }
        public static readonly string[] EdgeNames = { "svart kant", "svart kant och skugga", "svart ruta bakom" };

        // "Arial, 100 % storlek, fetstil, vit, svart kant, längst ner i mitten"
        public string Describe()
        {
            return Font + ", storlek " + Size + " %" + (Bold ? ", fetstil" : "") + (Italic ? ", kursiv" : "") + ", " + ColorName(Color) + ", " + EdgeNames[(int)Edge] + ", " + Place(Align);
        }

        // ------------------------------------------------------------ spara som ASS
        static string AssColor(Color c) { return "&H00" + c.B.ToString("X2") + c.G.ToString("X2") + c.R.ToString("X2"); }

        static string AssTime(double ms)
        {
            long cs = (long)Math.Round(Math.Max(0, ms) / 10);
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}.{3:00}", cs / 360000, cs / 6000 % 60, cs / 100 % 60, cs % 100);
        }

        static readonly Regex TagRx = new Regex(@"<(/?)([ibus])>|<font\b([^<>]*)>|</font>|\{\\an[1-9]\}", RegexOptions.IgnoreCase);
        static readonly Regex FontColor = new Regex(@"color\s*=\s*[""']?#?([0-9a-fA-F]{6})\b", RegexOptions.IgnoreCase);

        // En rads text i ASS: <i> → {\i1}, radbrytning → \N. {\an8} och färg ur <font> följer med. Övriga klamrar blir parenteser,
        // eftersom allt inom klamrar är koder i ASS och annars försvinner i spelaren.
        public string AssLine(string text)
        {
            var sb = new StringBuilder(); int pos = 0;
            string src = Regex.Replace((text ?? "").Replace("\r\n", "\n").Trim(), @"\{\\(?!an[1-9]\})[^{}]*\}", "");   // andra koder än \an hör till ett annat utseende
            Func<string, string> plain = s => s.Replace('{', '(').Replace('}', ')').Replace("\n", "\\N");
            foreach (Match m in TagRx.Matches(src))
            {
                sb.Append(plain(src.Substring(pos, m.Index - pos))); pos = m.Index + m.Length;
                if (m.Value[0] == '{') { sb.Append(m.Value); continue; }
                if (m.Groups[2].Success)
                {
                    char t = char.ToLowerInvariant(m.Groups[2].Value[0]);
                    // efter </b> gäller stilen igen, som själv kan vara fet
                    bool on = m.Groups[1].Value != "/" || (t == 'b' && Bold) || (t == 'i' && Italic);
                    sb.Append("{\\").Append(t).Append(on ? '1' : '0').Append('}');
                    continue;
                }
                if (m.Value[1] == '/') { sb.Append("{\\c}"); continue; }
                var c = FontColor.Match(m.Groups[3].Value);
                if (c.Success) { string h = c.Groups[1].Value.ToUpperInvariant(); sb.Append("{\\c&H" + h.Substring(4, 2) + h.Substring(2, 2) + h.Substring(0, 2) + "&}"); }
            }
            sb.Append(plain(src.Substring(pos)));
            return sb.ToString();
        }

        public string ToAss(List<Cue> cues)
        {
            int margin = Margin * PlayH / 100;
            string edge = Edge == TextEdge.Box ? "3,8,0" : Edge == TextEdge.Shadow ? "1,4,3" : "1,4,0";   // BorderStyle, Outline, Shadow
            var sb = new StringBuilder();
            sb.Append("[Script Info]\r\n; Sparad med Text Sync " + Program.Version + "\r\nScriptType: v4.00+\r\nPlayResX: " + PlayW + "\r\nPlayResY: " + PlayH + "\r\nWrapStyle: 0\r\nScaledBorderAndShadow: yes\r\n\r\n");
            sb.Append("[V4+ Styles]\r\nFormat: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding\r\n");
            sb.Append("Style: Default," + CleanFont(Font) + "," + (int)Math.Round(BaseSize * Size / 100.0) + "," + AssColor(Color) + ",&H000000FF,&H00000000,&H80000000," +
                (Bold ? -1 : 0) + "," + (Italic ? -1 : 0) + ",0,0,100,100,0,0," + edge + "," + Align + ",96,96," + margin + ",1\r\n\r\n");
            sb.Append("[Events]\r\nFormat: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text\r\n");
            foreach (var c in cues)
            {
                if (c.End <= 0 || (c.Text ?? "").Trim().Length == 0) continue;
                string t = AssLine(c.Text);
                if (t.Length > 0) sb.Append("Dialogue: 0," + AssTime(c.Start) + "," + AssTime(c.End) + ",Default,,0,0,0,," + t + "\r\n");
            }
            return sb.ToString();
        }

        // Det som skrivs till filen. Filändelsen avgör formatet. ASS är alltid UTF-8 med BOM: inställningen "SRT-filen sparas för" gäller bara SRT.
        public static byte[] FileBytes(string path, List<Cue> cues, out int codepage, out int replaced)
        {
            return IsAss(path) ? Srt.Encode(Current.ToAss(cues), Srt.FormatUtf8Bom, out codepage, out replaced) : Srt.Encode(Srt.ToSrt(cues), Srt.SaveFormat, out codepage, out replaced);
        }
        // Programmets tillfälliga filer (till mkvmerge och ffplay): alltid UTF-8
        public static void SaveTemp(string path, List<Cue> cues)
        {
            if (!IsAss(path)) { Srt.Save(path, cues); return; }
            int cp, rep; System.IO.File.WriteAllBytes(path, FileBytes(path, cues, out cp, out rep));
        }
    }

    // Utseendet som en undertextfil redan har
    public class StyleInfo
    {
        public string Short = "";       // på länken i ruta 2: "typsnittet väljs av spelaren"
        public string Text = "";        // hela beskedet, i dialogen
        public SubStyle Style;          // utseendet ur en ASS- eller SSA-fil, närmaste motsvarighet. null = filen har inget eget

        public static StyleInfo Read(string raw)
        {
            try
            {
                string fmt = Srt.DetectFormat(raw);
                if (fmt == "ass") { var a = ReadAss(raw); if (a != null) return a; }
                return ReadPlain(raw, fmt);
            }
            catch (Exception ex) { Log.Info("Textens utseende kunde inte läsas: " + ex.Message); return new StyleInfo { Short = "okänt", Text = "Utseendet i filen gick inte att läsa." }; }
        }

        static string Rows(int n, string one, string many) { return n + " " + (n == 1 ? one : many); }

        // Kursiva rader med mera, lika för alla format
        static List<string> Marks(List<Cue> cues)
        {
            var parts = new List<string>();
            int i = cues.Count(c => c.Text.IndexOf("<i>", StringComparison.OrdinalIgnoreCase) >= 0), b = cues.Count(c => c.Text.IndexOf("<b>", StringComparison.OrdinalIgnoreCase) >= 0),
                f = cues.Count(c => Regex.IsMatch(c.Text, @"<font\b[^<>]*color", RegexOptions.IgnoreCase)), p = cues.Count(c => Regex.IsMatch(c.Text, @"\{\\an[1-9]\}"));
            if (i > 0) parts.Add(Rows(i, "kursiv rad", "kursiva rader"));
            if (b > 0) parts.Add(Rows(b, "rad med fetstil", "rader med fetstil"));
            if (f > 0) parts.Add(Rows(f, "rad med egen färg", "rader med egen färg"));
            if (p > 0) parts.Add(Rows(p, "rad med egen plats", "rader med egen plats"));
            return parts;
        }

        static StyleInfo ReadPlain(string raw, string fmt)
        {
            var cues = Markup.FixAll(Srt.Parse(raw));
            var parts = Marks(cues);
            var faces = Regex.Matches(raw, @"<font\b[^<>]*\bface\s*=\s*(?:""([^""<>]+)""|'([^'<>]+)'|([^\s""'<>]+))", RegexOptions.IgnoreCase).Cast<Match>()
                .Select(m => m.Groups[1].Value + m.Groups[2].Value + m.Groups[3].Value).GroupBy(x => x).OrderByDescending(g => g.Count()).Select(g => g.Key).ToList();
            string marks = parts.Count > 0 ? string.Join(", ", parts) : "ingen kursiv eller annan formatering";
            string name = fmt == "vtt" ? "VTT" : "SRT";
            return new StyleInfo
            {
                Short = (faces.Count > 0 ? faces[0] : "spelaren väljer typsnitt") + (parts.Count > 0 ? ", " + parts[0] : ""),
                Text = (faces.Count > 0 ? name + "-fil som ber om typsnittet " + string.Join(", ", faces.Take(3)) + ". Få spelare följer det."
                    : name + "-fil utan eget typsnitt, storlek eller plats. Spelaren bestämmer, och brukar visa vit text med svart kant längst ner.") + " I texten: " + marks + "."
            };
        }

        static int Field(List<string> f, params string[] names) { foreach (var n in names) { int i = f.IndexOf(n); if (i >= 0) return i; } return -1; }

        static double Num(string s, double def) { double v; return double.TryParse((s ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : def; }

        // &H00BBGGRR (ASS) eller ett vanligt tal (SSA)
        static Color ParseColor(string s)
        {
            s = (s ?? "").Trim().TrimEnd('&'); long v;
            bool hex = s.StartsWith("&H", StringComparison.OrdinalIgnoreCase);
            if (!(hex ? long.TryParse(s.Substring(2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out v) : long.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v))) return Color.White;
            return Color.FromArgb(255, (int)(v & 255), (int)((v >> 8) & 255), (int)((v >> 16) & 255));
        }

        static StyleInfo ReadAss(string raw)
        {
            var styles = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            var used = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            List<string> sf = null, ef = null; string section = ""; bool ssa = false; double playH = 288;
            foreach (string line in raw.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                string l = line.Trim().TrimStart('\uFEFF');
                if (l.StartsWith("[")) { section = l.ToLowerInvariant(); if (section == "[v4 styles]") ssa = true; continue; }
                int colon = l.IndexOf(':'); if (colon < 0) continue;
                string key = l.Substring(0, colon).Trim().ToLowerInvariant(), val = l.Substring(colon + 1);
                if (section == "[script info]") { if (key == "playresy") playH = Math.Max(1, Num(val, 288)); }
                else if (section.Contains("styles]"))
                {
                    if (key == "format") sf = val.Split(',').Select(x => x.Trim().ToLowerInvariant()).ToList();
                    else if (key == "style" && sf != null) { var p = val.Split(','); int n = sf.IndexOf("name"); if (p.Length >= sf.Count && n >= 0) styles[p[n].Trim().TrimStart('*')] = p; }
                }
                else if (section == "[events]")
                {
                    if (key == "format") ef = val.Split(',').Select(x => x.Trim().ToLowerInvariant()).ToList();
                    else if (key == "dialogue" && ef != null)
                    {
                        int n = ef.IndexOf("style"); var p = val.Split(new[] { ',' }, ef.Count);
                        if (n < 0 || p.Length <= n) continue;
                        string name = p[n].Trim().TrimStart('*'); int c; used.TryGetValue(name, out c); used[name] = c + 1;
                    }
                }
            }
            if (sf == null || styles.Count == 0) return null;
            string main = used.Where(u => styles.ContainsKey(u.Key)).OrderByDescending(u => u.Value).Select(u => u.Key).FirstOrDefault() ?? styles.Keys.First();
            var s = styles[main];
            Func<string[], string> get = names => { int i = Field(sf, names); return i >= 0 ? s[i].Trim() : ""; };
            var st = new SubStyle();
            string font = get(new[] { "fontname" }); if (font.Length > 0) st.Font = font.TrimStart('@');
            double size = Num(get(new[] { "fontsize" }), 0);
            if (size > 0) st.Size = SubStyle.Clamp((int)Math.Round(size / playH * SubStyle.PlayH / SubStyle.BaseSize * 100), SubStyle.MinSize, SubStyle.MaxSize);
            st.Bold = Num(get(new[] { "bold" }), 0) != 0; st.Italic = Num(get(new[] { "italic" }), 0) != 0;
            st.Color = ParseColor(get(new[] { "primarycolour", "primarycolor" }));
            st.Edge = Num(get(new[] { "borderstyle" }), 1) == 3 ? TextEdge.Box : Num(get(new[] { "shadow" }), 0) > 0 ? TextEdge.Shadow : TextEdge.Outline;
            int al = (int)Num(get(new[] { "alignment" }), 2);
            if (ssa) al = (al & 3) + ((al & 4) != 0 ? 6 : (al & 8) != 0 ? 3 : 0);   // SSA: 1–3 nere, 5–7 uppe, 9–11 i mitten
            st.Align = al >= 1 && al <= 9 ? al : 2;
            st.Margin = SubStyle.Clamp((int)Math.Round(Num(get(new[] { "marginv" }), playH * 0.05) / playH * 100), 0, SubStyle.MaxMargin);
            int others = used.Count(u => !u.Key.Equals(main, StringComparison.OrdinalIgnoreCase));
            var parts = Marks(Srt.Parse(raw));
            return new StyleInfo
            {
                Style = SubStyle.Parse(st.ToSetting()),
                Short = st.Font + ", " + SubStyle.ColorName(st.Color) + ", " + SubStyle.Place(st.Align),
                Text = (ssa ? "SSA" : "ASS") + "-fil med eget utseende: " + st.Describe() + "." + (others > 0 ? " Det gäller de flesta raderna. Filen har " + Rows(others, "stil", "stilar") + " till." : "") +
                    (parts.Count > 0 ? " I texten: " + string.Join(", ", parts) + "." : "")
            };
        }
    }
}

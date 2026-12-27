// Text Sync - gör om undertexter med bara STORA BOKSTÄVER till vanlig skrift: stor bokstav först i meningen och i namn, annars små.
// Fungerar utan internet. Namnen hämtas ur referensen (den andra undertexten till samma film) och ur en kort lista med vanliga namn och platser.
// Med Claude påslaget (frivilligt) avgör Claude skiftläget, och reglerna här används för de rader där svaret inte går att använda.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace TextSync
{
    public static class Casing
    {
        static readonly CultureInfo Sv = CultureInfo.GetCultureInfo("sv-SE");
        static readonly Regex Tags = new Regex(@"<[^>]+>|\{[^}]*\}");
        // en tagg, en förkortning med punkter (U.S.A.), ett ord (med apostrof), ett radslut eller ett annat tecken
        static readonly Regex Token = new Regex(@"(?<tag><[^>]+>|\{[^}]*\})|(?<ab>(?<![\p{L}\d])\p{L}{1,2}(?:\.\p{L}{1,2})+(?![\p{L}\d])\.?)|(?<w>[\p{L}\p{M}\d]+(?:['’][\p{L}\d]+)*)|(?<dots>\.{2,}|…)|(?<c>[\s\S])");
        static readonly HashSet<string> SmallAbbr = Set("T.EX BL.A D.V.S M.M P.G.A S.K F.D O.D E.D M.FL O.S.V F.N F.Ö T.O.M FR.O.M M.A.O I.O.M E.M F.M A.M P.M E.G I.E");
        // punkt efter de här avslutar inte en mening
        static readonly HashSet<string> NoStop = Set("MR MRS MS DR ST PROF KL CA NR OSV RESP TEL JR SR");
        static readonly HashSet<string> Acronyms = Set("FBI CIA NSA DEA ATF NYPD LAPD SWAT USA UK EU FN DNA RNA PIN GPS SMS VD TV PC CD DVD IQ HIV AIDS MI5 MI6 KGB NASA NCIS CSI SOS UFO VIP OK SÄPO IRA IRS ID UD II III IV VII VIII");
        // ord som ofta har stor bokstav på engelska men inte är namn på svenska, eller som också är vanliga svenska ord
        static readonly HashSet<string> NotNames = Set("I I'M I'LL I'VE I'D GOD WILL MAY MAN ART BO VÅR KAN GLAD FAR MOR BROR HELL HUR DEN DET DE EN ETT ER VI NI HA SA IT US NO SO TO DO GO ON IN IS AT AN AS OR IF BE BY HE ME MY WE UP AM " +
            "AGENT GENERAL MAJOR SENATOR PRESIDENT PROFESSOR DIRECTOR SERGEANT KAPTEN DOKTOR DOCTOR INSPECTOR DETECTIVE CAPTAIN MINISTER PAPA MAMMA SIR " +
            "JAN FEB AUG SEPT OKT OCT NOV DEC APRIL AUGUST SEPTEMBER OKTOBER OCTOBER NOVEMBER DECEMBER JANUARY FEBRUARY MONDAY TUESDAY WEDNESDAY THURSDAY FRIDAY SATURDAY SUNDAY " +
            "RED HOPE LADY MISS SKY FAN BRA BARN HAN HON SEN MEN SOM ALL ALLA INTE JAG DU OM TILL FRAM HIT DIT DÄR HÄR NU NEJ JA LAG VEM VAD VAR RUM DAG TID TRE TVÅ SEX TIO LAND STAD MAT HUS BIL ARM HAND FOT RING KING QUEEN");
        // skrivs med stor bokstav på engelska
        static readonly HashSet<string> Months = Set("JAN FEB AUG SEPT OCT NOV DEC JANUARY FEBRUARY MARCH APRIL JUNE JULY AUGUST SEPTEMBER OCTOBER NOVEMBER DECEMBER MONDAY TUESDAY WEDNESDAY THURSDAY FRIDAY SATURDAY SUNDAY ENGLISH AMERICAN FRENCH GERMAN RUSSIAN SPANISH CHINESE SWEDISH");
        static readonly string[] Known = (
            "Sverige Norge Danmark Finland Island England Skottland Wales Irland Storbritannien Frankrike Tyskland Spanien Portugal Italien Grekland Turkiet Ryssland Ukraina Polen Tjeckien " +
            "Österrike Schweiz Ungern Rumänien Bulgarien Serbien Kroatien Belgien Holland Nederländerna Luxemburg Estland Lettland Litauen Europa Asien Afrika Amerika Nordamerika Sydamerika " +
            "Australien Kanada Mexiko Kuba Brasilien Argentina Colombia Venezuela Peru Kina Japan Korea Nordkorea Sydkorea Vietnam Thailand Indien Pakistan Afghanistan Irak Iran Syrien Israel " +
            "Libanon Jordanien Egypten Libyen Marocko Algeriet Tunisien Kenya Nigeria Somalia Etiopien Sudan Sydafrika Zimbabwe Stockholm Göteborg Malmö Uppsala Västerås Örebro Linköping " +
            "Helsingborg Jönköping Norrköping Lund Umeå Gävle Borås Södertälje Eskilstuna Halmstad Växjö Karlstad Sundsvall Östersund Trollhättan Luleå Kalmar Falun Skellefteå Karlskrona " +
            "Kristianstad Skövde Uddevalla Varberg Visby Gotland Öland Skåne Småland Dalarna Norrland Kiruna Borlänge Oslo Bergen Trondheim Köpenhamn Aarhus Helsingfors Reykjavik London Paris " +
            "Berlin München Hamburg Frankfurt Wien Rom Milano Venedig Neapel Florens Madrid Barcelona Lissabon Amsterdam Bryssel Genève Zürich Prag Budapest Warszawa Moskva Kiev Istanbul Aten " +
            "Dublin Edinburgh Manchester Liverpool Oxford Cambridge Washington Boston Chicago Philadelphia Detroit Miami Orlando Atlanta Dallas Houston Austin Denver Seattle Portland Vegas " +
            "Hollywood Brooklyn Manhattan Bronx Harlem Baltimore Cleveland Texas Kalifornien Florida Alaska Hawaii Nevada Arizona Colorado Virginia Georgia Ohio Michigan Montana Toronto " +
            "Montreal Vancouver Havanna Tokyo Peking Shanghai Hongkong Singapore Bangkok Bombay Delhi Bagdad Teheran Kabul Jerusalem Beirut Damaskus Kairo Tripoli Benghazi Sydney Melbourne Anna " +
            "Maria Eva Karin Kristina Lena Kerstin Ingrid Sara Emma Johanna Elisabeth Elizabeth Margareta Birgitta Linda Susanne Sofia Hanna Julia Alice Olivia Charlotte Lisa Jessica Jennifer " +
            "Michelle Rebecca Rachel Sarah Laura Kate Katie Emily Lucy Mary Margaret Helen Nancy Susan Barbara Patricia Catherine Diana Samantha Amanda Nicole Natalie Victoria Claire Megan " +
            "Hannah Alex Alexander Anders Andreas Andrew Anthony Ben Benjamin Bob Brian Carl Charles Charlie Chris Christian Christopher Daniel David Dennis Edward Eric Erik Frank Fredrik " +
            "George Gustav Henrik Henry Jack Jacob Jake Jakob James Jason Jeff Jeremy Jim Jimmy Joe Johan Johannes John Johnny Jonathan Joseph Josh Karl Kevin Lars Larry Leo Lucas Luke Magnus " +
            "Martin Matt Matthew Michael Mikael Mike Nick Nicholas Nils Olof Oscar Oskar Patrick Paul Peter Philip Richard Robert Roger Ryan Sam Samuel Scott Sean Sebastian Simon Stefan Stephen " +
            "Steve Steven Thomas Tim Tom Tommy Tony Tyler Victor Viktor Walter William Andersson Johansson Karlsson Nilsson Eriksson Larsson Olsson Persson Svensson Gustafsson Smith Johnson " +
            "Williams Jones Miller Davis Wilson Anderson Taylor Jackson Gud Jesus Kristus Allah Bibeln Koranen Kreml Pentagon Interpol Google Facebook YouTube Instagram Twitter Microsoft Apple " +
            "Volvo Saab Ikea Ferrari Mercedes Toyota Honda Mr Mrs Ms Dr Nato").Split(' ');

        static HashSet<string> Set(string s) { return new HashSet<string>(s.Split(' ')); }

        // Raden har bokstäver, och (nästan) alla är stora. "McDONALD" räknas ändå som versaler.
        public static bool IsCaps(string text)
        {
            int up = 0, low = 0;
            foreach (char c in Tags.Replace(text ?? "", "")) { if (char.IsUpper(c)) up++; else if (char.IsLower(c)) low++; }
            return up >= 2 && low * 10 <= up;
        }

        // Hela texten är skriven med stora bokstäver (enstaka rader med versaler, t.ex. skyltar, räknas inte)
        public static bool IsCapsText(IList<Cue> cues)
        {
            var with = cues.Where(c => c.Text.Count(char.IsLetter) >= 4).ToList();
            return with.Count >= 5 && with.Count(c => IsCaps(c.Text)) * 2 > with.Count;
        }

        // Namn och förkortningar: VERSALER → rätt skrivsätt. reference kan vara null.
        public static Dictionary<string, string> Names(IList<Cue> reference, IList<Cue> target)
        {
            var res = new Dictionary<string, string>();
            foreach (var n in Known) res[n.ToUpper(Sv)] = n;
            foreach (var a in Acronyms) res[a] = a;
            if (reference == null) return res;
            var caps = new Dictionary<string, Dictionary<string, int>>(); var low = new Dictionary<string, int>();
            int mid = 0, midCap = 0;
            foreach (var c in reference)
            {
                string t = Regex.Replace(Tags.Replace(c.Text, ""), @"\[[^\]]*\]|\([^)]*\)|^-?\s*[\p{Lu}\d .']+:", " ", RegexOptions.Multiline);   // ljudbeskrivningar och talarnamn har egna versaler
                if (IsCaps(t)) continue;
                bool start = true;   // en rad kan fortsätta en mening, men det går inte att veta: första ordet räknas aldrig
                foreach (Match m in Token.Matches(t))
                {
                    if (!m.Groups["w"].Success)
                    {
                        if (m.Groups["dots"].Success || ".!?\"”“:-–".IndexOf(m.Value[0]) >= 0) start = true;
                        continue;
                    }
                    string w = Regex.Replace(m.Value.Replace('’', '\''), "'s$", "");
                    bool first = start; start = false;
                    if (w.Length < 2 || !char.IsLetter(w[0])) continue;
                    string key = w.ToUpper(Sv);
                    if (char.IsLower(w[0])) { int n; low.TryGetValue(key, out n); low[key] = n + 1; if (!first) mid++; continue; }
                    if (first) continue;
                    mid++; midCap++;
                    Dictionary<string, int> f;
                    if (!caps.TryGetValue(key, out f)) caps[key] = f = new Dictionary<string, int>();
                    int k; f.TryGetValue(w, out k); f[w] = k + 1;
                }
            }
            // tyska skriver alla substantiv med stor bokstav: då säger skiftläget ingenting om namn
            if (mid == 0 || midCap * 100 > mid * 22) return res;
            var tgt = new Dictionary<string, int>();
            foreach (var c in target) foreach (Match m in Token.Matches(c.Text)) if (m.Groups["w"].Success) { string u = m.Value.ToUpper(Sv); int n; tgt.TryGetValue(u, out n); tgt[u] = n + 1; }
            foreach (var kv in caps)
            {
                int l, have, count = kv.Value.Values.Sum();
                low.TryGetValue(kv.Key, out l); tgt.TryGetValue(kv.Key, out have);
                if (NotNames.Contains(kv.Key) || l * 4 > count || have > 3 * count + 3) continue;   // mycket vanligare här än i referensen: ett vanligt ord
                res[kv.Key] = kv.Value.OrderByDescending(x => x.Value).First().Key;
            }
            return res;
        }

        // Rättar raderna (nummer i src). ai = Claude avgör skiftläget, och de egna reglerna används för rader där svaret saknas eller ändrar
        // något annat än stora och små bokstäver. reference = undertext som namnen hämtas ur, eller null.
        // note = hur det gick med Claude ("" = inte använd), problem = Claude gick inte att använda för alla rader.
        public static List<Cue> FixRows(IList<Cue> src, List<int> rows, IList<Cue> reference, bool ai, Action<int, string> progress, System.Threading.CancellationToken ct,
            out int changed, out int byClaude, out string note, out bool problem)
        {
            byClaude = 0; note = ""; problem = false;
            var names = Names(reference, src);
            var res = Fix(src, rows, names, out changed);
            if (!ai || rows.Count == 0) return res;
            progress(0, "Kontrollerar Claude Code…");
            var st = ClaudeCode.Check(ct);
            if (!st.Ready) { note = "Claude användes inte: " + st.Text + " Se Inställningar."; problem = true; return res; }
            string error;
            var known = new HashSet<string>(Names(null, src).Values);
            var ans = ClaudeCode.FixCase(rows.Select(i => src[i].Text).ToList(), names.Values.Where(n => !known.Contains(n)).Distinct(), progress, ct, out error);
            for (int k = 0; k < rows.Count; k++)
            {
                if (ans[k] == null || (IsCaps(ans[k]) && !IsCaps(res[rows[k]].Text))) continue;
                var c = src[rows[k]].Clone(); c.Text = ans[k]; res[rows[k]] = c; byClaude++;
            }
            int own = rows.Count - byClaude;
            problem = error != null;
            note = problem ? "Claude kunde inte göra " + (byClaude > 0 ? "resten" : "det") + " (" + error.TrimEnd('.') + "), så " + own + " rader är rättade med de egna reglerna."
                : "Rättat med Claude" + (own > 0 ? ", utom " + own + " rader som är rättade med de egna reglerna." : ".");
            changed = rows.Count(i => res[i].Text != src[i].Text);
            return res;
        }

        // Rättar raderna i idx (null = alla) som bara har stora bokstäver. Övriga rader lämnas som de är. changed = antal ändrade rader.
        public static List<Cue> Fix(IList<Cue> cues, ICollection<int> idx, Dictionary<string, string> names, out int changed)
        {
            bool english = Ocr.LooksEnglish(cues.Select(c => c.Text));
            var res = new List<Cue>(); changed = 0;
            bool open = false;   // förra raden slutade mitt i en mening
            for (int i = 0; i < cues.Count; i++)
            {
                var c = cues[i];
                bool cont = open && c.Start - cues[i - 1].End < 3000;
                string t = Tags.Replace(c.Text, "").TrimEnd(' ', '\n', '\r', '"', '”', '\'', '’', ')', ']', '♪');
                open = t.Length > 0 && ".!?…:".IndexOf(t[t.Length - 1]) < 0;
                if ((idx != null && !idx.Contains(i)) || !IsCaps(c.Text)) { res.Add(c); continue; }
                var n = c.Clone(); n.Text = FixText(c.Text, !cont, names, english);
                if (n.Text != c.Text) changed++;
                res.Add(n);
            }
            return res;
        }

        public static string FixText(string text, bool start, Dictionary<string, string> names, bool english)
        {
            var sb = new StringBuilder();
            bool lineStart = true, any = false; int wordsOnLine = 0; string prev = "";
            var ms = Token.Matches(text);
            for (int i = 0; i < ms.Count; i++)
            {
                var m = ms[i]; string v = m.Value;
                if (m.Groups["tag"].Success) { sb.Append(v); continue; }
                if (m.Groups["ab"].Success)
                {
                    bool small = SmallAbbr.Contains(v.TrimEnd('.').ToUpper(Sv));
                    sb.Append(small ? First(v.ToLower(Sv), start) : v);
                    start = false; lineStart = false; any = true; wordsOnLine++; prev = v; continue;
                }
                if (m.Groups["w"].Success)
                {
                    // ändelse efter kolon: FBI:S → FBI:s
                    bool suffix = prev == ":" && i >= 2 && ms[i - 2].Groups["w"].Success;
                    // en ensam konsonant är en bokstav eller ett betyg (C, D), men inte i ett stammat ord (d-det)
                    bool letter = v.Length == 1 && "BCDFGHJKLMNPQRSTVWXZ".Contains(v) && !(i + 1 < ms.Count && "-–.'’".IndexOf(ms[i + 1].Value[0]) >= 0);
                    sb.Append(suffix ? v.ToLower(Sv) : letter ? v : Word(v, start, names, english));
                    if (!suffix) wordsOnLine++;
                    start = false; lineStart = false; any = true; prev = v; continue;
                }
                sb.Append(v);
                char ch = v[0];
                if (m.Groups["dots"].Success) start = false;                       // "...och sen": fortsättning
                else if (ch == '\n') { lineStart = true; wordsOnLine = 0; }
                else if (ch == '.') { if (!NoStop.Contains(prev.ToUpper(Sv))) start = true; }
                else if (ch == '!' || ch == '?') start = true;
                else if ((ch == '-' || ch == '–' || ch == '—') && lineStart) start = true;   // replikstreck
                else if (ch == '[' || ch == '(' || ch == ']' || ch == '♪' || ch == '♫') { if (ch != '(' || !any) start = true; }
                else if (ch == ':' && wordsOnLine <= 2 && i + 1 < ms.Count && char.IsWhiteSpace(ms[i + 1].Value[0])) start = true;   // talarnamn
                else if ((ch == '"' || ch == '”' || ch == '“') && prev == ":") start = true;
                if (!char.IsWhiteSpace(ch)) { prev = v; if (ch != '-' && ch != '–' && ch != '—') lineStart = lineStart && ch != '.'; }
            }
            return sb.ToString();
        }

        static string First(string s, bool up) { return up && s.Length > 0 ? s.Substring(0, 1).ToUpper(Sv) + s.Substring(1) : s; }

        static string Word(string v, bool start, Dictionary<string, string> names, bool english)
        {
            string u = v.ToUpper(Sv).Replace('’', '\''), hit;
            if (english && (u == "I" || u.StartsWith("I'"))) return "I" + v.Substring(1).ToLower(Sv);
            if (english && Months.Contains(u)) return First(v.ToLower(Sv), true);
            if (v.Any(char.IsDigit) && v.Any(char.IsLetter) && v.Length <= 4 && !char.IsDigit(v[0])) return v;   // M4, C4
            if (names.TryGetValue(u, out hit)) return hit;
            // genitiv: ANNAS, REDDINGTON'S
            if (u.EndsWith("'S") && names.TryGetValue(u.Substring(0, u.Length - 2), out hit)) return hit + v.Substring(v.Length - 2).ToLower(Sv);
            if (u.Length > 4 && u.EndsWith("S") && names.TryGetValue(u.Substring(0, u.Length - 1), out hit)) return hit + "s";
            return First(v.ToLower(Sv), start);
        }
    }
}

using System.Collections.Generic;
using System.Text;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// Prepares Arabic text for a left-to-right glyph renderer (Unity's TextMesh draws glyphs in string order and has
    /// no shaping). Two real steps, not a character reversal:
    /// 1. Shaping: every Arabic letter becomes its contextual presentation form (isolated / initial / medial / final)
    ///    from Unicode Arabic Presentation Forms-B, following the joining type of its neighbours; lam + alef become the
    ///    mandatory ligature. Diacritics are transparent to joining.
    /// 2. Ordering: a reduced Unicode bidirectional algorithm for a right-to-left paragraph. Arabic is level 1, Latin
    ///    letters and digits level 2, neutrals take the level of their surroundings; runs are then reordered by level,
    ///    so English words and numbers inside Arabic still read left to right. Brackets are mirrored in Arabic runs.
    /// The font must contain the presentation forms (IBM Plex Sans Arabic does).
    /// </summary>
    public static class ArabicShaper
    {
        // isolated, final, initial, medial (0 = the form does not exist: the letter does not join forward)
        static readonly Dictionary<char, char[]> Forms = new Dictionary<char, char[]>
        {
            { '\u0621', new[] { '\uFE80', '\0', '\0', '\0' } },
            { '\u0622', new[] { '\uFE81', '\uFE82', '\0', '\0' } },
            { '\u0623', new[] { '\uFE83', '\uFE84', '\0', '\0' } },
            { '\u0624', new[] { '\uFE85', '\uFE86', '\0', '\0' } },
            { '\u0625', new[] { '\uFE87', '\uFE88', '\0', '\0' } },
            { '\u0626', new[] { '\uFE89', '\uFE8A', '\uFE8B', '\uFE8C' } },
            { '\u0627', new[] { '\uFE8D', '\uFE8E', '\0', '\0' } },
            { '\u0628', new[] { '\uFE8F', '\uFE90', '\uFE91', '\uFE92' } },
            { '\u0629', new[] { '\uFE93', '\uFE94', '\0', '\0' } },
            { '\u062A', new[] { '\uFE95', '\uFE96', '\uFE97', '\uFE98' } },
            { '\u062B', new[] { '\uFE99', '\uFE9A', '\uFE9B', '\uFE9C' } },
            { '\u062C', new[] { '\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0' } },
            { '\u062D', new[] { '\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4' } },
            { '\u062E', new[] { '\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8' } },
            { '\u062F', new[] { '\uFEA9', '\uFEAA', '\0', '\0' } },
            { '\u0630', new[] { '\uFEAB', '\uFEAC', '\0', '\0' } },
            { '\u0631', new[] { '\uFEAD', '\uFEAE', '\0', '\0' } },
            { '\u0632', new[] { '\uFEAF', '\uFEB0', '\0', '\0' } },
            { '\u0633', new[] { '\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4' } },
            { '\u0634', new[] { '\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8' } },
            { '\u0635', new[] { '\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC' } },
            { '\u0636', new[] { '\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0' } },
            { '\u0637', new[] { '\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4' } },
            { '\u0638', new[] { '\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8' } },
            { '\u0639', new[] { '\uFEC9', '\uFECA', '\uFECB', '\uFECC' } },
            { '\u063A', new[] { '\uFECD', '\uFECE', '\uFECF', '\uFED0' } },
            { '\u0641', new[] { '\uFED1', '\uFED2', '\uFED3', '\uFED4' } },
            { '\u0642', new[] { '\uFED5', '\uFED6', '\uFED7', '\uFED8' } },
            { '\u0643', new[] { '\uFED9', '\uFEDA', '\uFEDB', '\uFEDC' } },
            { '\u0644', new[] { '\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0' } },
            { '\u0645', new[] { '\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4' } },
            { '\u0646', new[] { '\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8' } },
            { '\u0647', new[] { '\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC' } },
            { '\u0648', new[] { '\uFEED', '\uFEEE', '\0', '\0' } },
            { '\u0649', new[] { '\uFEEF', '\uFEF0', '\0', '\0' } },
            { '\u064A', new[] { '\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4' } },
        };

        static bool IsTransparent(char c) { return (c >= '\u064B' && c <= '\u065F') || c == '\u0670'; }
        static bool IsTatweel(char c) { return c == '\u0640'; }

        /// <summary>True for any character that needs the Arabic pipeline.</summary>
        public static bool HasArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if ((c >= '\u0600' && c <= '\u06FF') || (c >= '\uFB50' && c <= '\uFEFF')) return true;
            return false;
        }

        static bool JoinsBack(char c) // can connect to the letter before it (right-joining or dual-joining)
        {
            char[] f;
            return IsTatweel(c) || (Forms.TryGetValue(c, out f) && f[1] != '\0');
        }

        static bool JoinsForward(char c) // can connect to the letter after it (dual-joining only)
        {
            char[] f;
            return IsTatweel(c) || (Forms.TryGetValue(c, out f) && f[2] != '\0');
        }

        static bool IsAlef(char c) { return c == '\u0622' || c == '\u0623' || c == '\u0625' || c == '\u0627'; }

        static char LamAlef(char alef, bool final)
        {
            switch (alef)
            {
                case '\u0622': return final ? '\uFEF6' : '\uFEF5';
                case '\u0623': return final ? '\uFEF8' : '\uFEF7';
                case '\u0625': return final ? '\uFEFA' : '\uFEF9';
                default: return final ? '\uFEFC' : '\uFEFB';
            }
        }

        /// <summary>Step 1: contextual forms in logical order.</summary>
        public static string Shape(string s)
        {
            var sb = new StringBuilder(s.Length);
            int n = s.Length;
            for (int i = 0; i < n; i++)
            {
                char c = s[i];
                char[] forms;
                if (!Forms.TryGetValue(c, out forms)) { sb.Append(c); continue; }

                int p = i - 1;
                while (p >= 0 && IsTransparent(s[p])) p--;
                int q = i + 1;
                while (q < n && IsTransparent(s[q])) q++;
                bool prevJoins = p >= 0 && JoinsForward(s[p]) && JoinsBack(c);

                if (c == '\u0644' && q < n && IsAlef(s[q]))
                {
                    sb.Append(LamAlef(s[q], prevJoins));
                    for (int k = i + 1; k < q; k++) sb.Append(s[k]); // keep any diacritics on the lam
                    i = q;
                    continue;
                }

                bool nextJoins = q < n && JoinsForward(c) && JoinsBack(s[q]);
                char form;
                if (prevJoins && nextJoins) form = forms[3];
                else if (prevJoins) form = forms[1];
                else if (nextJoins) form = forms[2];
                else form = forms[0];
                sb.Append(form == '\0' ? forms[0] : form);
            }
            return sb.ToString();
        }

        enum Kind { R, L, EN, N }

        static Kind KindOf(char c)
        {
            if (char.IsDigit(c)) return Kind.EN; // ASCII and Arabic-Indic digits: numbers read left to right
            if ((c >= '\u0600' && c <= '\u06FF') || (c >= '\uFB50' && c <= '\uFEFF')) return Kind.R;
            if (char.IsLetter(c)) return Kind.L;
            return Kind.N;
        }

        static char Mirror(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '{': return '}';
                case '}': return '{';
                case '<': return '>';
                case '>': return '<';
                case '\u00AB': return '\u00BB';
                case '\u00BB': return '\u00AB';
                default: return c;
            }
        }

        /// <summary>
        /// Step 2: visual order for one line of a right-to-left paragraph (Unicode bidirectional algorithm, reduced to
        /// what menu text needs). W7: a number after Latin text joins it. N1: a neutral between two runs of the same
        /// direction takes that direction, numbers counting as right-to-left. N2: other neutrals follow the paragraph.
        /// L2: runs at level 2 (Latin, numbers) keep their order, then the whole line reads right to left.
        /// </summary>
        public static string Order(string line)
        {
            int n = line.Length;
            if (n == 0) return line;
            var kinds = new Kind[n];
            for (int i = 0; i < n; i++) kinds[i] = KindOf(line[i]);
            // W7: a number whose nearest strong character before it is Latin becomes Latin
            var strong = Kind.R; // the paragraph direction
            for (int i = 0; i < n; i++)
            {
                if (kinds[i] == Kind.L || kinds[i] == Kind.R) strong = kinds[i];
                else if (kinds[i] == Kind.EN && strong == Kind.L) kinds[i] = Kind.L;
            }
            // N0: a bracket pair takes the direction of what it holds (right to left if anything inside is, else left
            // to right when the text before it is left to right), so "(SIL)" stays whole inside Arabic
            var open = new System.Collections.Generic.List<int>();
            for (int i = 0; i < n; i++)
            {
                char c = line[i];
                if (c == '(' || c == '[') { open.Add(i); continue; }
                if ((c != ')' && c != ']') || open.Count == 0) continue;
                int o = open[open.Count - 1];
                open.RemoveAt(open.Count - 1);
                bool hasL = false, hasR = false;
                for (int k = o + 1; k < i; k++) { if (kinds[k] == Kind.L) hasL = true; else if (kinds[k] == Kind.R || kinds[k] == Kind.EN) hasR = true; }
                var before = Kind.R;
                for (int k = o - 1; k >= 0; k--) if (kinds[k] == Kind.L || kinds[k] == Kind.R) { before = kinds[k]; break; }
                if (hasR) { kinds[o] = Kind.R; kinds[i] = Kind.R; }
                else if (hasL) { kinds[o] = before; kinds[i] = before; }
            }
            var level = new int[n];
            for (int i = 0; i < n; i++)
            {
                if (kinds[i] == Kind.R) { level[i] = 1; continue; }
                if (kinds[i] == Kind.L || kinds[i] == Kind.EN) { level[i] = 2; continue; }
                int a = i - 1; while (a >= 0 && kinds[a] == Kind.N) a--;
                int b = i + 1; while (b < n && kinds[b] == Kind.N) b++;
                bool before = a >= 0 && kinds[a] == Kind.L, after = b < n && kinds[b] == Kind.L; // EN counts as R here (N1)
                level[i] = before && after ? 2 : 1;
            }
            var chars = line.ToCharArray();
            for (int i = 0; i < n; i++) if (level[i] == 1) chars[i] = Mirror(chars[i]);
            // reverse every run at level 2, then the whole line
            int s = 0;
            while (s < n)
            {
                if (level[s] < 2) { s++; continue; }
                int e = s;
                while (e + 1 < n && level[e + 1] >= 2) e++;
                System.Array.Reverse(chars, s, e - s + 1);
                s = e + 1;
            }
            System.Array.Reverse(chars);
            return new string(chars);
        }

        /// <summary>Shapes and orders text line by line (line breaks are kept, each line is its own paragraph).</summary>
        public static string Visual(string text)
        {
            if (!HasArabic(text)) return text;
            var lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++) lines[i] = Order(Shape(lines[i]));
            return string.Join("\n", lines);
        }
    }
}

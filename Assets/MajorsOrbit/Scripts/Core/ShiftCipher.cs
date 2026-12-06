using System.Collections.Generic;
using System.Text;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// The shift (Caesar) cipher: every letter moves the same number of places along the alphabet. A historical
    /// teaching cipher — it is not secure encryption.
    /// </summary>
    public static class ShiftCipher
    {
        public static int NormalizeKey(int key) { return ((key % 26) + 26) % 26; }

        public static string Encrypt(string text, int key)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            int k = NormalizeKey(key);
            var sb = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (c >= 'A' && c <= 'Z') sb.Append((char)('A' + (c - 'A' + k) % 26));
                else if (c >= 'a' && c <= 'z') sb.Append((char)('a' + (c - 'a' + k) % 26));
                else sb.Append(c);
            }
            return sb.ToString();
        }

        public static string Decrypt(string text, int key) { return Encrypt(text, -key); }

        /// <summary>Counts of A..Z (case-insensitive).</summary>
        public static int[] LetterCounts(string text)
        {
            var counts = new int[26];
            if (text == null) return counts;
            foreach (char c in text)
            {
                if (c >= 'A' && c <= 'Z') counts[c - 'A']++;
                else if (c >= 'a' && c <= 'z') counts[c - 'a']++;
            }
            return counts;
        }

        /// <summary>The most frequent letter (upper case; ties go to the earlier letter), or '\0' with no letters.</summary>
        public static char MostCommonLetter(string text)
        {
            var counts = LetterCounts(text);
            int best = -1;
            for (int i = 0; i < 26; i++)
                if (counts[i] > 0 && (best < 0 || counts[i] > counts[best])) best = i;
            return best < 0 ? '\0' : (char)('A' + best);
        }

        /// <summary>The key that would turn plain letter <paramref name="plain"/> into cipher letter <paramref name="cipher"/>.</summary>
        public static int KeyFor(char plain, char cipher)
        {
            return NormalizeKey(char.ToUpperInvariant(cipher) - char.ToUpperInvariant(plain));
        }
    }

    public sealed class CipherMission
    {
        public string Title;
        public string Brief;
        public string Plaintext;
        public int Key;

        public CipherMission(string title, string brief, string plaintext, int key)
        {
            Title = title; Brief = brief; Plaintext = plaintext; Key = key;
        }
    }

    /// <summary>State of the "Decode the Message" activity. All output is computed from the current key.</summary>
    public sealed class CipherExercise
    {
        readonly List<CipherMission> _missions = new List<CipherMission>();
        readonly List<bool> _solved = new List<bool>();

        public int Index { get; private set; }
        public int Key { get; private set; }
        public int Attempts { get; private set; }
        public int HintLevel { get; private set; }

        public CipherExercise(IEnumerable<CipherMission> missions)
        {
            foreach (var m in missions) { _missions.Add(m); _solved.Add(false); }
            if (_missions.Count == 0) throw new System.ArgumentException("At least one mission is needed.");
        }

        /// <summary>Fictional local sample messages.</summary>
        public static CipherExercise CreateDefault()
        {
            return new CipherExercise(new[]
            {
                new CipherMission("Mission 1 — First contact", "A short note was intercepted during a training drill. Find the key and read it.", "MEET AT THE NORTH GATE AT NOON", 3),
                new CipherMission("Mission 2 — Status report", "The operations team sent a coded status line. What does it say?", "THE BACKUP SERVER IS SAFE", 7),
                new CipherMission("Mission 3 — Good habit", "A security reminder was hidden with a larger shift.", "CHANGE THE DEFAULT PASSWORD TODAY", 11),
                new CipherMission("Mission 4 — Final check", "The last message protects a rule every user should know.", "NEVER SHARE YOUR ONE TIME CODE", 19),
            });
        }

        public int Count { get { return _missions.Count; } }
        public CipherMission Current { get { return _missions[Index]; } }
        public string Ciphertext { get { return ShiftCipher.Encrypt(Current.Plaintext, Current.Key); } }
        public string Output { get { return ShiftCipher.Decrypt(Ciphertext, Key); } }
        public bool IsSolved(int index) { return index >= 0 && index < _solved.Count && _solved[index]; }
        public bool CurrentSolved { get { return _solved[Index]; } }

        public int SolvedCount
        {
            get { int n = 0; foreach (bool s in _solved) if (s) n++; return n; }
        }

        public bool AllSolved { get { return SolvedCount == _missions.Count; } }

        public void SetKey(int key) { Key = ShiftCipher.NormalizeKey(key); }
        public void StepKey(int delta) { SetKey(Key + delta); }

        /// <summary>Verifies the decoded text against the mission. Counts the attempt.</summary>
        public bool Check()
        {
            Attempts++;
            bool ok = Output == Current.Plaintext;
            if (ok) _solved[Index] = true;
            return ok;
        }

        public bool GoTo(int index)
        {
            if (index < 0 || index >= _missions.Count) return false;
            Index = index; Key = 0; HintLevel = 0;
            return true;
        }

        public bool NextMission() { return GoTo((Index + 1) % _missions.Count); }

        public void Reset()
        {
            for (int i = 0; i < _solved.Count; i++) _solved[i] = false;
            Index = 0; Key = 0; Attempts = 0; HintLevel = 0;
        }

        /// <summary>Returns the next hint (each call reveals a little more; the last one repeats).</summary>
        public string NextHint()
        {
            string hint = HintAt(HintLevel);
            if (HintLevel < 3) HintLevel++;
            return hint;
        }

        public string HintAt(int level)
        {
            string cipher = Ciphertext;
            if (level <= 0) return "Every letter was moved the same number of places. Change the key until real words appear.";
            if (level == 1)
            {
                char top = ShiftCipher.MostCommonLetter(cipher);
                if (top == '\0') return "There are no letters to count in this message.";
                return "The most common coded letter is " + top + ". In English the most common letters are E, T and A: "
                       + "if " + top + " is E the key is " + ShiftCipher.KeyFor('E', top)
                       + ", if it is T the key is " + ShiftCipher.KeyFor('T', top)
                       + ", if it is A the key is " + ShiftCipher.KeyFor('A', top) + ".";
            }
            if (level == 2) return "Look at the short words. A two-letter word is often AT, IS, TO or OF.";
            string plain = Current.Plaintext;
            int space = plain.IndexOf(' ');
            string first = space < 0 ? plain : plain.Substring(0, space);
            return "The first word decodes to " + first + ".";
        }
    }
}

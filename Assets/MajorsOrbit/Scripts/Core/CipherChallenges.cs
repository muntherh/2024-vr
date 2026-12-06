using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// A station in the Cipher Labyrinth. Each round, solved, awards one letter token. Quick mode plays round 1 only
    /// (letters S E C U R E); Full Adventure adds a harder round 2 (letters V E R I F Y). These are simplified
    /// activities for a game, not professional security training; every claim names its source in <see cref="SourceUrl"/>.
    /// </summary>
    public abstract class StationChallenge : Mission
    {
        public int Round { get; private set; }
        public int Rounds { get; private set; }
        /// <summary>Rounds solved at the first submission (puzzle accuracy).</summary>
        public int FirstTry { get; private set; }
        public int Submissions { get; private set; }
        public int HintsUsed { get; private set; }
        int _roundAttempts;
        /// <summary>The letter each round awards.</summary>
        public abstract char Letter(int round);
        public abstract string SourceUrl { get; }
        public abstract string SourceName { get; }
        /// <summary>How many rounds are solved (tokens earned so far).</summary>
        public int Solved { get; private set; }
        public bool RoundSolved { get { return Solved > Round; } }

        protected StationChallenge() { Rounds = 1; }

        public void SetRounds(int rounds)
        {
            Rounds = rounds < 1 ? 1 : rounds > 2 ? 2 : rounds;
            Reset();
        }

        public new string NextHint()
        {
            HintsUsed++;
            return base.NextHint();
        }

        /// <summary>Checks the learner's current answer. Returns true when the round is solved.</summary>
        public bool Submit()
        {
            if (RoundSolved) return true;
            Submissions++;
            _roundAttempts++;
            Attempts++;
            bool ok = Check(Round);
            if (ok)
            {
                if (_roundAttempts == 1) FirstTry++;
                Solved = Round + 1;
                if (Solved >= Rounds) Completed = true;
            }
            return ok;
        }

        /// <summary>Moves on to the next round after its token was taken. False when there is none.</summary>
        public bool NextRound()
        {
            if (!RoundSolved || Round + 1 >= Rounds) return false;
            Round++;
            _roundAttempts = 0;
            SetupRound(Round);
            return true;
        }

        /// <summary>Feedback after the last submission (why it was right or wrong).</summary>
        public string Feedback { get; protected set; }

        protected abstract bool Check(int round);
        protected abstract void SetupRound(int round);

        protected override void OnReset()
        {
            Round = 0; Solved = 0; FirstTry = 0; Submissions = 0; HintsUsed = 0; _roundAttempts = 0;
            Feedback = null;
            SetupRound(0);
        }

        /// <summary>Restores how far this station got (for checkpoints): solved rounds and the current round.</summary>
        public void RestoreProgress(int solved, int round)
        {
            int firstTry = FirstTry, submissions = Submissions, hints = HintsUsed;
            Reset();
            FirstTry = firstTry; Submissions = submissions; HintsUsed = hints;
            Solved = solved < 0 ? 0 : solved > Rounds ? Rounds : solved;
            Round = round < 0 ? 0 : round >= Rounds ? Rounds - 1 : round;
            if (Round > 0) SetupRound(Round);
            Completed = Solved >= Rounds;
        }
    }

    // ============================================================================================ 1. phishing

    public sealed class EvidenceItem
    {
        public string Label, Text, Why;
        public bool Suspicious;
        public EvidenceItem(string label, string text, bool suspicious, string why) { Label = label; Text = text; Suspicious = suspicious; Why = why; }
    }

    /// <summary>Mark every detail of the message that is evidence of phishing, then report it.</summary>
    public sealed class PhishingStation : StationChallenge
    {
        static readonly EvidenceItem[][] Messages =
        {
            new[]
            {
                new EvidenceItem("From", "IT Support <it-support@univ-helpdesk.example>", true, "The sender's domain is not the university's own domain."),
                new EvidenceItem("Subject", "URGENT: your account closes in 2 hours", true, "Pressure and a short deadline are used to rush you."),
                new EvidenceItem("Message", "Reply with your password to keep your account.", true, "Real support teams never ask for your password."),
                new EvidenceItem("Link", "Shows: portal.university.example   Opens: login-check.example.net", true, "The real address behind the link is a different site."),
                new EvidenceItem("Signature", "Library Services, extension 2214", false, "A signature on its own proves nothing either way."),
                new EvidenceItem("Date", "Tuesday, 09:41", false, "Nothing unusual about the time it was sent."),
            },
            new[]
            {
                new EvidenceItem("From", "Library <library@university.example>", false, "This is the university's own domain."),
                new EvidenceItem("Subject", "Your reserved book is ready for collection", false, "An ordinary notice, no pressure."),
                new EvidenceItem("Message", "Collect it from the front desk within 7 days.", false, "A normal request that asks for nothing secret."),
                new EvidenceItem("Link", "Shows: library.university.example   Opens: library.university.example", false, "The link goes where it says."),
                new EvidenceItem("Attachment", "Receipt.pdf.exe", true, "The file really ends in .exe: it is a program pretending to be a PDF."),
                new EvidenceItem("Signature", "Library team", false, "Nothing unusual."),
            },
        };

        public bool[] Marked = new bool[6];
        public EvidenceItem[] Items { get { return Messages[Round]; } }

        public override string Title { get { return "Suspicious Message"; } }
        public override string Objective { get { return "Select every detail that is evidence of phishing, then report the message. Leave ordinary details unmarked."; } }
        public override string Takeaway { get { return "Check who really sent a message, where links really go, what it asks for, and whether it rushes you."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Compare the sender's address with the university's real domain.",
                    "Look for pressure, requests for secrets, and links whose real address differs from the text shown.",
                    Round == 0 ? "There are four pieces of evidence: the sender, the deadline, the password request and the link." : "Only one detail is wrong here. Read the attachment's full file name.",
                };
            }
        }
        public override char Letter(int round) { return round == 0 ? 'S' : 'V'; }
        public override string SourceUrl { get { return "https://www.cisa.gov/secure-our-world/recognize-and-report-phishing"; } }
        public override string SourceName { get { return "CISA, Recognize and Report Phishing"; } }

        public void Toggle(int i) { if (!RoundSolved && i >= 0 && i < Marked.Length) Marked[i] = !Marked[i]; }

        protected override bool Check(int round)
        {
            int missed = 0, wrong = 0;
            var items = Messages[round];
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].Suspicious && !Marked[i]) missed++;
                if (!items[i].Suspicious && Marked[i]) wrong++;
            }
            if (missed == 0 && wrong == 0) { Feedback = "Correct. " + (round == 0 ? "Four separate warning signs." : "A double file extension hides a program."); return true; }
            Feedback = (missed > 0 ? missed + " piece(s) of evidence not marked. " : "") + (wrong > 0 ? wrong + " ordinary detail(s) marked as evidence." : "");
            return false;
        }

        protected override void SetupRound(int round) { Marked = new bool[Messages[round].Length]; }
    }

    // ============================================================================== 2. authentication / authorization

    public sealed class AccessCard
    {
        public string Text;
        public bool IsAuthentication;
        public AccessCard(string text, bool authn) { Text = text; IsAuthentication = authn; }
    }

    /// <summary>Sort each action: is it proving who you are (authentication) or what you may do (authorization)?</summary>
    public sealed class AccessStation : StationChallenge
    {
        static readonly AccessCard[][] Sets =
        {
            new[]
            {
                new AccessCard("Type your password at the login screen", true),
                new AccessCard("Scan your fingerprint to unlock the laptop", true),
                new AccessCard("A lecturer may edit grades; a student may not", false),
                new AccessCard("Only the IT administrator can change server settings", false),
            },
            new[]
            {
                new AccessCard("Enter the 6-digit code from your phone app", true),
                new AccessCard("Show your ID badge to the card reader", true),
                new AccessCard("Students can view their own timetable only", false),
                new AccessCard("Lab technicians can book rooms but not delete bookings", false),
                new AccessCard("The system checks your face before opening the vault", true),
                new AccessCard("Guests may use the Wi-Fi but not the file server", false),
            },
        };

        /// <summary>Per card: 0 unsorted, 1 authentication, 2 authorization.</summary>
        public int[] Choice = new int[4];
        public AccessCard[] Cards { get { return Sets[Round]; } }

        public override string Title { get { return "Who Are You? What May You Do?"; } }
        public override string Objective { get { return "Sort every action. AUTHENTICATION proves who you are. AUTHORIZATION decides what you are allowed to do."; } }
        public override string Takeaway { get { return "First the system checks who you are (authentication), then what that identity may do (authorization)."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Ask: is this action proving an identity, or giving or limiting permission?",
                    "Passwords, codes, fingerprints and badges prove identity.",
                    "Rules about who may edit, view, book or change something are authorization.",
                };
            }
        }
        public override char Letter(int round) { return 'E'; }
        public override string SourceUrl { get { return "https://csrc.nist.gov/glossary/term/authentication ; https://csrc.nist.gov/glossary/term/authorization"; } }
        public override string SourceName { get { return "NIST CSRC Glossary: authentication, authorization"; } }

        public void Cycle(int i) { if (!RoundSolved && i >= 0 && i < Choice.Length) Choice[i] = Choice[i] == 1 ? 2 : 1; }

        protected override bool Check(int round)
        {
            int unsorted = 0, wrong = 0;
            var cards = Sets[round];
            for (int i = 0; i < cards.Length; i++)
            {
                if (Choice[i] == 0) unsorted++;
                else if ((Choice[i] == 1) != cards[i].IsAuthentication) wrong++;
            }
            if (unsorted > 0) { Feedback = unsorted + " action(s) not sorted yet."; return false; }
            if (wrong > 0) { Feedback = wrong + " action(s) are in the wrong group."; return false; }
            Feedback = "Correct. Proving identity is authentication; permissions are authorization.";
            return true;
        }

        protected override void SetupRound(int round) { Choice = new int[Sets[round].Length]; }
    }

    // ================================================================================================ 3. binary

    /// <summary>
    /// Decode a 5-bit binary number into a letter: A = 1 … Z = 26, bit values 16 8 4 2 1. The rule is taught on the
    /// station itself; it is a game code, not a real character encoding such as ASCII.
    /// </summary>
    public sealed class BinaryStation : StationChallenge
    {
        static readonly char[] Answers = { 'C', 'R' };
        public int Guess { get; private set; } // 0 = A … 25 = Z

        public static string Bits(char letter)
        {
            int v = letter - 'A' + 1;
            var s = new char[5];
            for (int i = 0; i < 5; i++) s[i] = ((v >> (4 - i)) & 1) == 1 ? '1' : '0';
            return new string(s);
        }

        public string Code { get { return Bits(Answers[Round]); } }

        public override string Title { get { return "Binary Lock"; } }
        public override string Objective { get { return "Each letter has a number: A = 1, B = 2 … Z = 26. The number is shown in binary. Add the values above every 1, then dial that letter."; } }
        public override string Takeaway { get { return "Binary uses place values that double: 16, 8, 4, 2, 1. Computers store every number this way."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Write 16 8 4 2 1 above the five digits.",
                    "Add only the values that sit above a 1.",
                    Round == 0 ? "00011 = 2 + 1 = 3, and the 3rd letter is C." : "10010 = 16 + 2 = 18, and the 18th letter is R.",
                };
            }
        }
        public override char Letter(int round) { return Answers[round]; }
        public override string SourceUrl { get { return "https://docs.python.org/3/library/functions.html#int"; } }
        public override string SourceName { get { return "Python documentation, int(x, base=2) and bin()"; } }

        public void Step(int delta) { if (!RoundSolved) Guess = ((Guess + delta) % 26 + 26) % 26; }
        public char GuessLetter { get { return (char)('A' + Guess); } }

        protected override bool Check(int round)
        {
            int want = Answers[round] - 'A' + 1;
            int have = Guess + 1;
            if (have == want) { Feedback = "Correct: " + Code + " = " + want + " = " + Answers[round] + "."; return true; }
            Feedback = GuessLetter + " is letter number " + have + ". The code is " + (want > have ? "larger" : "smaller") + ".";
            return false;
        }

        protected override void SetupRound(int round) { Guess = 0; }
    }

    // ============================================================================================ 4. logic gates

    public enum LogicGate { AND, OR, XOR, NAND }

    /// <summary>Choose the gate whose truth table makes the circuit do what the requirement says.</summary>
    public sealed class LogicStation : StationChallenge
    {
        static readonly string[] Requirements =
        {
            "The lab door opens only when the badge is valid AND the PIN is correct.",
            "The warning light turns on when the two backup copies DISAGREE (one says yes, the other says no).",
        };
        static readonly LogicGate[] Answers = { LogicGate.AND, LogicGate.XOR };
        public static readonly string[] InputNames = { "Badge valid", "PIN correct" };
        public static readonly string[] InputNames2 = { "Copy 1", "Copy 2" };

        public LogicGate Chosen { get; private set; }
        public bool Tested { get; private set; }
        public string Requirement { get { return Requirements[Round]; } }

        public static bool Eval(LogicGate g, bool a, bool b)
        {
            switch (g)
            {
                case LogicGate.AND: return a && b;
                case LogicGate.OR: return a || b;
                case LogicGate.XOR: return a != b;
                default: return !(a && b);
            }
        }

        /// <summary>What the requirement asks for at each input pair (00, 01, 10, 11).</summary>
        public bool Wanted(bool a, bool b) { return Eval(Answers[Round], a, b); }

        public override string Title { get { return "Logic Gate"; } }
        public override string Objective { get { return "Pick the gate so the output column matches the requirement in all four rows of the truth table."; } }
        public override string Takeaway { get { return "Security rules are built from logic: AND needs both conditions, OR needs either, XOR needs exactly one."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Read the requirement for each row: what should happen when both inputs are 1?",
                    "AND = both. OR = at least one. XOR = exactly one. NAND = not both.",
                    Round == 0 ? "The door must stay shut if either check fails: that is AND." : "Disagree means exactly one is 1: that is XOR.",
                };
            }
        }
        public override char Letter(int round) { return round == 0 ? 'U' : 'I'; }
        public override string SourceUrl { get { return "https://docs.python.org/3/library/stdtypes.html#boolean-operations-and-or-not"; } }
        public override string SourceName { get { return "Python documentation, Boolean operations"; } }

        public void Choose(LogicGate g) { if (!RoundSolved) { Chosen = g; Tested = false; } }

        protected override bool Check(int round)
        {
            Tested = true;
            int wrongRows = 0;
            for (int r = 0; r < 4; r++)
            {
                bool a = r >= 2, b = (r & 1) == 1;
                if (Eval(Chosen, a, b) != Eval(Answers[round], a, b)) wrongRows++;
            }
            if (wrongRows == 0) { Feedback = "Correct: " + Chosen + " matches all four rows."; return true; }
            Feedback = Chosen + " gives the wrong output in " + wrongRows + " of 4 rows.";
            return false;
        }

        protected override void SetupRound(int round) { Chosen = LogicGate.OR; Tested = false; }
    }

    // ================================================================================ 5. incident response order

    /// <summary>Put five safe response actions in order (a simplified version of the incident-handling life cycle).</summary>
    public sealed class ResponseStation : StationChallenge
    {
        static readonly string[][] Correct =
        {
            new[] { "Identify the affected computer", "Disconnect it from the network", "Remove the malicious program", "Restore files from a clean backup", "Review what happened and improve" },
            new[] { "Confirm the suspicious sign-in report", "Lock the account and reset its password", "Remove the attacker's mail forwarding rule", "Return access with two-step sign-in", "Brief the team on what to watch for" },
        };
        static readonly string[] Scenarios =
        {
            "A lab computer is spreading a malicious program to others.",
            "Someone signed in to a staff email account from an unknown place.",
        };
        static readonly int[][] Shuffles = { new[] { 2, 0, 4, 1, 3 }, new[] { 3, 1, 4, 0, 2 } };

        /// <summary>The order on the board: indexes into the correct list.</summary>
        public int[] Order = new int[5];
        public int Selected = -1;
        public string Scenario { get { return Scenarios[Round]; } }
        public string Step(int slot) { return Correct[Round][Order[slot]]; }

        public override string Title { get { return "Incident Response"; } }
        public override string Objective { get { return "Put the five actions in a safe order. Select one card, then another, to swap them."; } }
        public override string Takeaway { get { return "Find the problem, contain it, remove it, recover, then learn from it."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "You cannot fix what you have not identified: start with finding the problem.",
                    "Stop it spreading before you clean it up.",
                    "Recover only after the cause is removed, and review last.",
                };
            }
        }
        public override char Letter(int round) { return round == 0 ? 'R' : 'F'; }
        public override string SourceUrl { get { return "https://csrc.nist.gov/pubs/sp/800/61/r3/final ; https://csrc.nist.gov/pubs/sp/800/61/r2/final"; } }
        public override string SourceName { get { return "NIST SP 800-61 (Computer Security Incident Handling Guide)"; } }

        /// <summary>Selects a card; selecting a second card swaps the two.</summary>
        public void Press(int slot)
        {
            if (RoundSolved || slot < 0 || slot >= 5) return;
            if (Selected < 0) { Selected = slot; return; }
            if (Selected != slot)
            {
                int t = Order[Selected]; Order[Selected] = Order[slot]; Order[slot] = t;
            }
            Selected = -1;
        }

        protected override bool Check(int round)
        {
            Selected = -1;
            int right = 0;
            for (int i = 0; i < 5; i++) if (Order[i] == i) right++;
            if (right == 5) { Feedback = "Correct. Contain first, then clean, recover and learn."; return true; }
            Feedback = right + " of 5 actions are in the right place.";
            return false;
        }

        protected override void SetupRound(int round)
        {
            Order = (int[])Shuffles[round].Clone();
            Selected = -1;
        }
    }

    // ============================================================================================ 6. integrity

    public sealed class Fingerprint
    {
        public string Name, Hash;
        public Fingerprint(string name, string hash) { Name = name; Hash = hash; }
        /// <summary>The first and last 8 hex digits, as people usually compare them.</summary>
        public string Short { get { return Hash.Substring(0, 8) + " … " + Hash.Substring(Hash.Length - 8); } }
    }

    /// <summary>
    /// Compare SHA-256 fingerprints with the published one. The fingerprints are real SHA-256 values of short
    /// fictional file names (computed with Python's hashlib), so any one changed character changes the fingerprint.
    /// </summary>
    public sealed class IntegrityStation : StationChallenge
    {
        static readonly Fingerprint[] Published =
        {
            new Fingerprint("lab-tools-installer v2.1", "100701c35ee0eabf3f2ff35d5be39e6fb56b7b999cbaab14eab3690b00ea2f01"),
            new Fingerprint("research-dataset 2026-03", "369bae54bb7702fdddd638af5a9453628499cffd2584faa6e9d620d48804f6ef"),
        };
        static readonly Fingerprint[][] Downloads =
        {
            new[]
            {
                new Fingerprint("Download from mirror A", "077728658609993271c19b040067d0ccdba19cf13049086b62cd4e32a866cfac"),
                new Fingerprint("Download from the club server", "100701c35ee0eabf3f2ff35d5be39e6fb56b7b999cbaab14eab3690b00ea2f01"),
                new Fingerprint("Download from a forum post", "d40ed4a11c29a31d8ff6016ddf4e39921cf9460b4d588b31692a6f2b5e20df2a"),
            },
            new[]
            {
                new Fingerprint("Copy on the shared drive", "369bae54bb7702fdddd638af5a9453628499cffd2584faa6e9d620d48804f6ef"),
                new Fingerprint("Copy sent by email", "4b5bede17f1ddd535aa551d5aa12c73c8bf480b8ef01885fe9b68507f5ea81d2"),
                new Fingerprint("Copy on a USB stick", "369bae54bb7702fdddd638af5a9453628499cffd2584faa6e9d620d48804f6ef"),
            },
        };
        static readonly int[] Answers = { 1, 1 };

        public int Chosen = -1;
        public Fingerprint PublishedPrint { get { return Published[Round]; } }
        public Fingerprint[] Files { get { return Downloads[Round]; } }
        public string Question { get { return Round == 0 ? "Which download is safe to install?" : "Which copy of the dataset was changed?"; } }

        public override string Title { get { return "Integrity Check"; } }
        public override string Objective { get { return "A fingerprint (SHA-256 hash) was published with the file. Compare each copy's fingerprint with it, character by character."; } }
        public override string Takeaway { get { return "If even one character of a file changes, its hash changes. Matching hashes show the file was not altered."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Compare the first eight characters of each fingerprint with the published one.",
                    "Then compare the last eight characters too: both ends must match.",
                    Round == 0 ? "Only one download starts with 100701c3 and ends with 00ea2f01." : "Two copies match the published fingerprint. The odd one out was changed.",
                };
            }
        }
        public override char Letter(int round) { return round == 0 ? 'E' : 'Y'; }
        public override string SourceUrl { get { return "https://csrc.nist.gov/pubs/fips/180-4/upd1/final ; https://docs.python.org/3/library/hashlib.html"; } }
        public override string SourceName { get { return "NIST FIPS 180-4 Secure Hash Standard; Python hashlib"; } }

        public void Choose(int i) { if (!RoundSolved && i >= 0 && i < 3) Chosen = i; }

        protected override bool Check(int round)
        {
            if (Chosen < 0) { Feedback = "Choose a copy first."; return false; }
            if (Chosen == Answers[round]) { Feedback = "Correct. " + (round == 0 ? "Only that copy matches the published fingerprint." : "Its fingerprint differs, so its content differs."); return true; }
            Feedback = round == 0 ? "That fingerprint does not match the published one: the file is not the original." : "That copy matches the published fingerprint, so it was not changed.";
            return false;
        }

        protected override void SetupRound(int round) { Chosen = -1; }
    }
}

using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    // ======================================================================================== 1. phishing

    /// <summary>A fictional message to judge. Everything here is invented training data.</summary>
    public sealed class Message
    {
        public string From, Subject, Body, Link, Attachment;
        public bool Phishing;
        /// <summary>What gives it away (or why it is fine), shown after the learner answers.</summary>
        public string[] Clues;
    }

    public sealed class PhishingMission : Mission
    {
        public static readonly Message[] Inbox =
        {
            new Message
            {
                From = "IT Helpdesk <helpdesk@university-support.example.net>",
                Subject = "URGENT: your account will be closed in 1 hour",
                Body = "We detected a problem with your mailbox. Confirm your password now or lose access today.",
                Link = "Shown: portal.university.example    Goes to: univers1ty-login.example.net/confirm",
                Attachment = "none", Phishing = true,
                Clues = new[] { "The link shows one address but goes to another, with a digit 1 in place of the letter i.", "It pushes you to act within an hour.", "No real helpdesk asks for your password by email." },
            },
            new Message
            {
                From = "Course Coordinator <coordinator@university.example>",
                Subject = "Week 6 lab moved to Room N214",
                Body = "Tuesday's lab is in N214 this week only. The timetable page has been updated.",
                Link = "Shown and goes to: university.example/timetable",
                Attachment = "none", Phishing = false,
                Clues = new[] { "The sender's address matches the organization.", "The link goes where it says.", "It asks for nothing and gives no deadline." },
            },
            new Message
            {
                From = "Prize Team <winner@free-gifts.example.org>",
                Subject = "You WON a new phone - claim today!!!",
                Body = "You were selected. Open the attached form and send your bank details to receive your prize.",
                Link = "none",
                Attachment = "claim_form.pdf.exe", Phishing = true,
                Clues = new[] { "The attachment ends in .exe: it is a program disguised as a document.", "It asks for bank details.", "A prize you never entered for is bait." },
            },
            new Message
            {
                From = "Library <library@university.example>",
                Subject = "Your book is due on Sunday",
                Body = "\"Data Structures\" is due back on Sunday. You can renew it once from your library account.",
                Link = "Shown and goes to: university.example/library",
                Attachment = "none", Phishing = false,
                Clues = new[] { "A routine reminder from the expected sender.", "The link matches the organization's own site.", "No password, payment or attachment is involved." },
            },
            new Message
            {
                From = "Dean's Office <dean.office@univeristy.example>",
                Subject = "Quick favour needed, are you available?",
                Body = "I am in a meeting and cannot call. Buy four gift cards and send me the codes. I will pay you back.",
                Link = "none",
                Attachment = "none", Phishing = true,
                Clues = new[] { "The sender's domain is misspelled: univeristy.", "Gift-card codes cannot be traced or refunded, which is why scammers ask for them.", "It invents a reason you cannot check by phone." },
            },
        };

        readonly int[] _answers = new int[Inbox.Length]; // 0 = not answered, 1 = safe, 2 = phishing

        public override string Title { get { return "Phishing investigation"; } }
        public override string Objective { get { return "Read each message and decide: safe, or phishing? Look at the sender, the link, the pressure and the attachment."; } }
        public override string Takeaway { get { return "Check who really sent it, where the link really goes, and whether it rushes you or asks for secrets."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Compare the sender's address with the organization's real name, letter by letter.",
                    "A link can show one address and go to another. Read where it goes.",
                    "Urgency, prizes, passwords, payments and odd attachments are the usual signs.",
                };
            }
        }

        public bool Answered(int i) { return _answers[i] != 0; }
        public bool SaidPhishing(int i) { return _answers[i] == 2; }
        public bool Correct(int i) { return _answers[i] != 0 && (_answers[i] == 2) == Inbox[i].Phishing; }

        public int AnsweredCount { get { int n = 0; for (int i = 0; i < _answers.Length; i++) if (_answers[i] != 0) n++; return n; } }
        public int CorrectCount { get { int n = 0; for (int i = 0; i < _answers.Length; i++) if (Correct(i)) n++; return n; } }

        /// <summary>Records a decision. Wrong answers can be changed; the mission completes when every message is judged correctly.</summary>
        public bool Answer(int i, bool phishing)
        {
            if (i < 0 || i >= Inbox.Length) return false;
            Attempts++;
            _answers[i] = phishing ? 2 : 1;
            Completed = CorrectCount == Inbox.Length;
            return Correct(i);
        }

        protected override void OnReset()
        {
            for (int i = 0; i < _answers.Length; i++) _answers[i] = 0;
        }
    }

    // ==================================================================================== 2. access control

    public sealed class AccessAttempt
    {
        public int Role, Resource;
        public string Story;
        /// <summary>True when the person needs this access to do their job.</summary>
        public bool Needed;
    }

    public sealed class AccessIssue
    {
        public AccessAttempt Attempt;
        /// <summary>True: allowed although not needed. False: blocked although needed.</summary>
        public bool OverPrivileged;
    }

    /// <summary>Least privilege: every role gets exactly the access its work needs, tested with fictional attempts.</summary>
    public sealed class AccessMission : Mission
    {
        public static readonly string[] Roles = { "Student", "Lab Technician", "Lecturer", "IT Administrator" };
        public static readonly string[] Resources = { "Course materials", "Grade records", "Lab booking system", "Server settings" };
        /// <summary>What each role does, so the right access can be reasoned out rather than guessed.</summary>
        public static readonly string[] Jobs =
        {
            "studies from the course materials",
            "prepares labs from the course materials and manages lab bookings",
            "teaches from the course materials and records grades",
            "maintains the servers and the lab booking system",
        };

        // What each role's work really needs (rows: roles, columns: resources).
        static readonly bool[,] Needed =
        {
            { true, false, false, false },
            { true, false, true, false },
            { true, true, false, false },
            { false, false, true, true },
        };

        public static readonly AccessAttempt[] Scenarios =
        {
            new AccessAttempt { Role = 0, Resource = 0, Story = "A student opens this week's slides.", Needed = true },
            new AccessAttempt { Role = 0, Resource = 1, Story = "A student tries to change a grade.", Needed = false },
            new AccessAttempt { Role = 1, Resource = 2, Story = "The lab technician reserves a lab for maintenance.", Needed = true },
            new AccessAttempt { Role = 1, Resource = 3, Story = "The lab technician's stolen password is used on the server settings.", Needed = false },
            new AccessAttempt { Role = 2, Resource = 1, Story = "A lecturer enters marks for her own course.", Needed = true },
            new AccessAttempt { Role = 2, Resource = 3, Story = "A lecturer's laptop malware tries to reach the server settings.", Needed = false },
            new AccessAttempt { Role = 3, Resource = 3, Story = "The IT administrator applies a security update.", Needed = true },
            new AccessAttempt { Role = 3, Resource = 1, Story = "The IT administrator's account is used to read grade records.", Needed = false },
        };

        readonly bool[,] _allow = new bool[4, 4];
        public readonly List<AccessIssue> Issues = new List<AccessIssue>();
        public bool Tested { get; private set; }

        public AccessMission() { OnReset(); }

        public override string Title { get { return "Access control"; } }
        public override string Objective { get { return "Give each role only the access its work needs. Switch each permission on or off, then run the access test."; } }
        public override string Takeaway { get { return "Least privilege: when an account is misused, it can only reach what that role needed anyway."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Start from the job: what must this person do every day?",
                    "Being senior or technical is not a reason to see everything. An administrator does not need to read grades.",
                    "The test shows two kinds of problem: work that was blocked, and access nobody needed.",
                };
            }
        }

        public bool Allowed(int role, int resource) { return _allow[role, resource]; }

        public void Toggle(int role, int resource)
        {
            _allow[role, resource] = !_allow[role, resource];
            Tested = false;
            Issues.Clear();
        }

        /// <summary>Runs every fictional attempt against the learner's policy and lists what went wrong.</summary>
        public int RunTest()
        {
            Attempts++;
            Issues.Clear();
            foreach (var a in Scenarios)
            {
                bool allowed = _allow[a.Role, a.Resource];
                if (allowed && !a.Needed) Issues.Add(new AccessIssue { Attempt = a, OverPrivileged = true });
                else if (!allowed && a.Needed) Issues.Add(new AccessIssue { Attempt = a, OverPrivileged = false });
            }
            // permissions nobody asked for in the test still count: the policy must match the work exactly
            int extra = 0;
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                    if (_allow[r, c] != Needed[r, c]) extra++;
            Tested = true;
            Completed = Issues.Count == 0 && extra == 0;
            return Issues.Count;
        }

        /// <summary>How many switches differ from what the work needs (shown after a test so nothing is hidden).</summary>
        public int Mismatches
        {
            get
            {
                int n = 0;
                for (int r = 0; r < 4; r++)
                    for (int c = 0; c < 4; c++)
                        if (_allow[r, c] != Needed[r, c]) n++;
                return n;
            }
        }

        protected override void OnReset()
        {
            // the starting policy is the careless one: everyone can do everything
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                    _allow[r, c] = true;
            Tested = false;
            Issues.Clear();
        }
    }

    // ================================================================================== 3. incident response

    public enum HostState { Healthy, Infected, Cleaned }

    public sealed class Workstation
    {
        public string Name, User;
        public HostState State;
        public bool Isolated;
    }

    public sealed class Alert
    {
        public string Time, Host, Text;
        /// <summary>True for alerts that look alarming but are normal activity.</summary>
        public bool Benign;
    }

    /// <summary>
    /// A simulated incident on six workstations. One is infected. The right response is to isolate it, clean it,
    /// then reconnect it. Acting on the wrong machine cuts off a healthy user; cleaning without isolating lets the
    /// infection spread to a neighbour. Nothing here touches a real network.
    /// </summary>
    public sealed class IncidentMission : Mission
    {
        public readonly List<Workstation> Hosts = new List<Workstation>();
        public readonly List<Alert> Alerts = new List<Alert>();
        public readonly List<string> Log = new List<string>();
        public int UsersCutOff { get; private set; }
        public int Spread { get; private set; }
        int _scenario, _origin;

        public IncidentMission() { OnReset(); }

        public override string Title { get { return "Incident response"; } }
        public override string Objective { get { return "Read the alerts, find the affected workstation, isolate it, clean it, then reconnect it so everyone can work again."; } }
        public override string Takeaway { get { return "Contain first, then clean, then restore. Acting on evidence protects the people who are not affected."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Several alerts name the same workstation. One alert about another machine is ordinary scheduled activity.",
                    "Isolate before cleaning: a machine that is still connected can pass the problem to its neighbour.",
                    "After cleaning, reconnect the workstation. The incident is over only when all six are healthy and online.",
                };
            }
        }

        public int HealthyOnline
        {
            get { int n = 0; foreach (var h in Hosts) if (h.State != HostState.Infected && !h.Isolated) n++; return n; }
        }

        protected override void OnReset()
        {
            _scenario = (_scenario + 1) % 3;
            _origin = new[] { 3, 1, 4 }[_scenario];
            int decoy = new[] { 1, 4, 0 }[_scenario];
            Hosts.Clear(); Alerts.Clear(); Log.Clear();
            UsersCutOff = 0; Spread = 0;
            string[] users = { "Reception", "Finance", "Lab 1", "Lab 2", "Library", "Registry" };
            for (int i = 0; i < 6; i++) Hosts.Add(new Workstation { Name = "WS-0" + (i + 1), User = users[i] });
            Hosts[_origin].State = HostState.Infected;
            string bad = Hosts[_origin].Name, ok = Hosts[decoy].Name;
            Alerts.Add(new Alert { Time = "09:02", Host = ok, Text = "Large file transfer to the backup server (scheduled nightly job, ran late)", Benign = true });
            Alerts.Add(new Alert { Time = "09:14", Host = bad, Text = "Unknown program started from a temporary folder" });
            Alerts.Add(new Alert { Time = "09:15", Host = bad, Text = "Security tool was switched off" });
            Alerts.Add(new Alert { Time = "09:17", Host = bad, Text = "Connections to an address the organization has never used" });
            Alerts.Add(new Alert { Time = "09:21", Host = bad, Text = "Hundreds of files renamed within one minute" });
            Log.Add("Incident opened. Six workstations online.");
        }

        Workstation Host(int i) { return i >= 0 && i < Hosts.Count ? Hosts[i] : null; }

        /// <summary>Every action on a still-connected infected machine gives it a chance to reach its neighbour.</summary>
        void MaybeSpread()
        {
            for (int i = 0; i < Hosts.Count; i++)
            {
                var h = Hosts[i];
                if (h.State != HostState.Infected || h.Isolated) continue;
                var next = Hosts[(i + 1) % Hosts.Count];
                if (next.State == HostState.Healthy && !next.Isolated)
                {
                    next.State = HostState.Infected;
                    Spread++;
                    Alerts.Add(new Alert { Time = "09:" + (24 + Spread * 3).ToString("00"), Host = next.Name, Text = "Unknown program started (same pattern as " + h.Name + ")" });
                    Log.Add("The infection spread from " + h.Name + " to " + next.Name + " because " + h.Name + " was still connected.");
                    return; // one step per action
                }
            }
        }

        void Finish()
        {
            foreach (var h in Hosts) if (h.State == HostState.Infected || h.Isolated) { Completed = false; return; }
            Completed = true;
            Log.Add("All six workstations are healthy and online. Incident closed.");
        }

        public string Isolate(int index)
        {
            var h = Host(index);
            if (h == null) return "Select a workstation first.";
            Attempts++;
            if (h.Isolated) return h.Name + " is already isolated.";
            h.Isolated = true;
            string msg;
            if (h.State == HostState.Infected) msg = h.Name + " isolated: it can no longer reach the others.";
            else
            {
                UsersCutOff++;
                msg = h.Name + " isolated, but nothing was wrong with it: " + h.User + " cannot work.";
                MaybeSpread();
            }
            Log.Add(msg);
            Finish();
            return msg;
        }

        public string Clean(int index)
        {
            var h = Host(index);
            if (h == null) return "Select a workstation first.";
            Attempts++;
            string msg;
            if (h.State != HostState.Infected)
            {
                msg = "Scan of " + h.Name + " found nothing. Time passed while the real problem kept running.";
                Log.Add(msg);
                MaybeSpread();
            }
            else if (!h.Isolated)
            {
                msg = "Cleaning " + h.Name + " while it is still connected: it reached a neighbour before the clean-up finished.";
                Log.Add(msg);
                MaybeSpread();
                h.State = HostState.Cleaned;
            }
            else
            {
                h.State = HostState.Cleaned;
                msg = h.Name + " cleaned and checked. It is safe to reconnect.";
                Log.Add(msg);
            }
            Finish();
            return msg;
        }

        public string Reconnect(int index)
        {
            var h = Host(index);
            if (h == null) return "Select a workstation first.";
            Attempts++;
            if (!h.Isolated) return h.Name + " is already connected.";
            string msg;
            if (h.State == HostState.Infected)
            {
                h.Isolated = false;
                msg = h.Name + " reconnected while still infected.";
                Log.Add(msg);
                MaybeSpread();
            }
            else
            {
                h.Isolated = false;
                msg = h.Name + " is back online. " + h.User + " can work again.";
                Log.Add(msg);
            }
            Finish();
            return msg;
        }
    }
}

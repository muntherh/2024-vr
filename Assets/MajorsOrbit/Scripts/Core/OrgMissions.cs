using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    public sealed class OrgUser { public string Id, Name; }
    public sealed class OrgItem { public string Code, Name; public int Owned; }

    public sealed class LoanRecord
    {
        public string Id, UserId, ItemCode;
        /// <summary>What the signed paper form says (the evidence the learner repairs the record from).</summary>
        public string FormNote;
        public bool Removed;
    }

    public sealed class RequestRecord
    {
        public string ItemCode;
        public bool Fulfilled;
        public int Days;
    }

    /// <summary>
    /// The simulated records of a university equipment-loan centre: people, equipment, active loans and last month's
    /// requests. Every number any screen shows is counted from these lists, so all screens always agree.
    /// </summary>
    public sealed class LoanCentre
    {
        public readonly List<OrgUser> Users = new List<OrgUser>();
        public readonly List<OrgItem> Items = new List<OrgItem>();
        public readonly List<LoanRecord> Loans = new List<LoanRecord>();
        public readonly List<RequestRecord> Requests = new List<RequestRecord>();

        public LoanCentre() { Reset(); }

        public void Reset()
        {
            Users.Clear(); Items.Clear(); Loans.Clear(); Requests.Clear();
            Users.Add(new OrgUser { Id = "U1", Name = "Aisha" });
            Users.Add(new OrgUser { Id = "U2", Name = "Omar" });
            Users.Add(new OrgUser { Id = "U3", Name = "Lina" });
            Users.Add(new OrgUser { Id = "U4", Name = "Yusuf" });
            Items.Add(new OrgItem { Code = "CAM", Name = "Camera", Owned = 3 });
            Items.Add(new OrgItem { Code = "LAP", Name = "Laptop", Owned = 5 });
            Items.Add(new OrgItem { Code = "TRI", Name = "Tripod", Owned = 4 });
            Items.Add(new OrgItem { Code = "MIC", Name = "Microphone", Owned = 2 });
            Items.Add(new OrgItem { Code = "VRH", Name = "VR headset", Owned = 2 });

            // active loans as typed into the system, with three data-entry problems
            Loans.Add(new LoanRecord { Id = "L1", UserId = "U1", ItemCode = "CAM", FormNote = "Aisha, camera" });
            Loans.Add(new LoanRecord { Id = "L2", UserId = "U2", ItemCode = "LAP", FormNote = "Omar, laptop" });
            Loans.Add(new LoanRecord { Id = "L3", UserId = "U3", ItemCode = "CAM", FormNote = "Lina, camera" });
            Loans.Add(new LoanRecord { Id = "L4", UserId = "U3", ItemCode = "CAM", FormNote = "same form as L3, typed twice" });
            Loans.Add(new LoanRecord { Id = "L5", UserId = "U4", ItemCode = "CAN", FormNote = "Yusuf, camera" });
            Loans.Add(new LoanRecord { Id = "L6", UserId = "U2", ItemCode = "TRI", FormNote = "Omar, tripod" });
            Loans.Add(new LoanRecord { Id = "L7", UserId = "U9", ItemCode = "MIC", FormNote = "Aisha, microphone" });

            // last month's requests: (item, fulfilled, refused because none was available, usual days out)
            AddRequests("CAM", 18, 12, 3);
            AddRequests("LAP", 39, 1, 5);
            AddRequests("TRI", 10, 0, 2);
            AddRequests("MIC", 9, 5, 2);
            AddRequests("VRH", 6, 0, 1);
        }

        void AddRequests(string code, int fulfilled, int refused, int days)
        {
            for (int i = 0; i < fulfilled; i++) Requests.Add(new RequestRecord { ItemCode = code, Fulfilled = true, Days = days + i % 2 });
            for (int i = 0; i < refused; i++) Requests.Add(new RequestRecord { ItemCode = code, Fulfilled = false });
        }

        public OrgUser User(string id) { foreach (var u in Users) if (u.Id == id) return u; return null; }
        public OrgItem Item(string code) { foreach (var i in Items) if (i.Code == code) return i; return null; }

        // ----------------------------------------------------------------------------- counted from the records

        public int OnLoan(string code)
        {
            int n = 0;
            foreach (var l in Loans) if (!l.Removed && l.ItemCode == code) n++;
            return n;
        }

        public int Available(string code)
        {
            var item = Item(code);
            return item == null ? 0 : item.Owned - OnLoan(code);
        }

        public int UnknownItemLoans { get { int n = 0; foreach (var l in Loans) if (!l.Removed && Item(l.ItemCode) == null) n++; return n; } }
        public int UnknownUserLoans { get { int n = 0; foreach (var l in Loans) if (!l.Removed && User(l.UserId) == null) n++; return n; } }

        public int DuplicateLoans
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Loans.Count; i++)
                    for (int j = i + 1; j < Loans.Count; j++)
                        if (!Loans[i].Removed && !Loans[j].Removed && Loans[i].UserId == Loans[j].UserId && Loans[i].ItemCode == Loans[j].ItemCode) n++;
                return n;
            }
        }

        public int ImpossibleStock { get { int n = 0; foreach (var i in Items) if (Available(i.Code) < 0) n++; return n; } }
        public int Problems { get { return UnknownItemLoans + UnknownUserLoans + DuplicateLoans + ImpossibleStock; } }

        public int Requested(string code) { int n = 0; foreach (var r in Requests) if (r.ItemCode == code) n++; return n; }
        public int Fulfilled(string code) { int n = 0; foreach (var r in Requests) if (r.ItemCode == code && r.Fulfilled) n++; return n; }
        public int Refused(string code) { return Requested(code) - Fulfilled(code); }

        public float AverageDays(string code)
        {
            int n = 0, sum = 0;
            foreach (var r in Requests) if (r.ItemCode == code && r.Fulfilled) { n++; sum += r.Days; }
            return n == 0 ? 0f : (float)sum / n;
        }

        public string MostRefused()
        {
            string best = null;
            foreach (var i in Items) if (best == null || Refused(i.Code) > Refused(best)) best = i.Code;
            return best;
        }
    }

    // ================================================================================ 1. design the workflow

    public enum FlowStep { Submit, Approve, CheckStock, HandOver, Record }

    public sealed class WorkflowMission : Mission
    {
        public const int Slots = 5;
        public readonly FlowStep[] Order = new FlowStep[Slots];
        public readonly List<string> Trace = new List<string>();
        public readonly List<string> Problems = new List<string>();
        public bool Ran { get; private set; }

        public WorkflowMission() { OnReset(); }

        public static string Name(FlowStep s)
        {
            switch (s)
            {
                case FlowStep.Submit: return "Submit request";
                case FlowStep.Approve: return "Supervisor approves";
                case FlowStep.CheckStock: return "Check the shelf";
                case FlowStep.HandOver: return "Hand over equipment";
                default: return "Record the loan";
            }
        }

        public override string Title { get { return "Design the workflow"; } }
        public override string Objective { get { return "A student asks to borrow a camera. Put the five steps in an order that works, then run the request through your workflow."; } }
        public override string Takeaway { get { return "A workflow is an agreed order of steps. When a step is missing or out of order, people and records stop matching reality."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Every step must appear exactly once. Look for one that is missing and one that appears twice.",
                    "Nothing should be handed over before it is approved and before someone has checked that it is on the shelf.",
                    "The loan is recorded when the equipment actually leaves, not before.",
                };
            }
        }

        public void Cycle(int slot)
        {
            if (slot < 0 || slot >= Slots) return;
            Order[slot] = (FlowStep)(((int)Order[slot] + 1) % 5);
            Ran = false; Trace.Clear(); Problems.Clear();
        }

        /// <summary>Sends the fictional request through the steps in the learner's order and reports what goes wrong.</summary>
        public bool Run()
        {
            Attempts++;
            Trace.Clear(); Problems.Clear();
            var seen = new HashSet<FlowStep>();
            for (int i = 0; i < Slots; i++)
            {
                var s = Order[i];
                string line = (i + 1) + ". " + Name(s);
                if (seen.Contains(s)) Problems.Add("\"" + Name(s) + "\" happens twice.");
                else if (i == 0 && s != FlowStep.Submit) Problems.Add("The process starts with \"" + Name(s) + "\" before anyone has asked for anything.");
                else if (s == FlowStep.HandOver && !seen.Contains(FlowStep.Approve)) Problems.Add("The camera is handed over before a supervisor approved it.");
                else if (s == FlowStep.HandOver && !seen.Contains(FlowStep.CheckStock)) Problems.Add("The camera is promised before anyone checked the shelf: there may be none.");
                else if (s == FlowStep.Record && !seen.Contains(FlowStep.HandOver)) Problems.Add("The loan is recorded before anything left the shelf: the records say Aisha has a camera she never received.");
                else if ((s == FlowStep.Approve || s == FlowStep.CheckStock) && !seen.Contains(FlowStep.Submit)) Problems.Add("\"" + Name(s) + "\" happens before the request exists.");
                seen.Add(s);
                Trace.Add(line);
            }
            for (int k = 0; k < 5; k++)
                if (!seen.Contains((FlowStep)k)) Problems.Add("\"" + Name((FlowStep)k) + "\" is missing.");
            Ran = true;
            Completed = Problems.Count == 0;
            return Completed;
        }

        protected override void OnReset()
        {
            // the workflow as the centre runs it today: a step is missing and the order is wrong
            Order[0] = FlowStep.Submit; Order[1] = FlowStep.HandOver; Order[2] = FlowStep.CheckStock; Order[3] = FlowStep.Record; Order[4] = FlowStep.Record;
            Ran = false; Trace.Clear(); Problems.Clear();
        }
    }

    // ============================================================================ 2. connect the information

    public sealed class RecordsMission : Mission
    {
        public readonly LoanCentre Centre;
        public readonly List<string> Findings = new List<string>();
        public bool Checked { get; private set; }

        // what the signed paper forms say (loan id, user, item)
        static readonly string[,] Truth =
        {
            { "L1", "U1", "CAM" }, { "L2", "U2", "LAP" }, { "L3", "U3", "CAM" },
            { "L5", "U4", "CAM" }, { "L6", "U2", "TRI" }, { "L7", "U1", "MIC" },
        };

        public RecordsMission(LoanCentre centre) { Centre = centre; }

        public override string Title { get { return "Connect the information"; } }
        public override string Objective { get { return "The loan records do not match the paper forms: a loan typed twice, an equipment code that does not exist, and a borrower nobody knows. Repair them, then check the records."; } }
        public override string Takeaway { get { return "Records are only useful when people, equipment and loans are linked correctly. One duplicate or broken link makes every count wrong."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Each loan shows what its signed paper form says. Compare the form with the record.",
                    "CAN is not an equipment code, and U9 is not a registered person. Change them to what the form says.",
                    "L4 is the same form as L3 typed twice. Remove the duplicate, not a real loan.",
                };
            }
        }

        public void CycleItem(int loan)
        {
            if (loan < 0 || loan >= Centre.Loans.Count) return;
            var l = Centre.Loans[loan];
            int at = -1;
            for (int i = 0; i < Centre.Items.Count; i++) if (Centre.Items[i].Code == l.ItemCode) at = i;
            l.ItemCode = Centre.Items[(at + 1) % Centre.Items.Count].Code;
            Touched();
        }

        public void CycleUser(int loan)
        {
            if (loan < 0 || loan >= Centre.Loans.Count) return;
            var l = Centre.Loans[loan];
            int at = -1;
            for (int i = 0; i < Centre.Users.Count; i++) if (Centre.Users[i].Id == l.UserId) at = i;
            l.UserId = Centre.Users[(at + 1) % Centre.Users.Count].Id;
            Touched();
        }

        public void ToggleRemoved(int loan)
        {
            if (loan < 0 || loan >= Centre.Loans.Count) return;
            Centre.Loans[loan].Removed = !Centre.Loans[loan].Removed;
            Touched();
        }

        void Touched()
        {
            Checked = false;
            Findings.Clear();
            Completed = false;
        }

        /// <summary>Checks the records against the integrity rules and against the paper forms.</summary>
        public bool Check()
        {
            Attempts++;
            Findings.Clear();
            var c = Centre;
            if (c.UnknownItemLoans > 0) Findings.Add(c.UnknownItemLoans + " loan(s) point to equipment that does not exist.");
            if (c.UnknownUserLoans > 0) Findings.Add(c.UnknownUserLoans + " loan(s) have a borrower who is not registered.");
            if (c.DuplicateLoans > 0) Findings.Add(c.DuplicateLoans + " loan(s) are entered twice.");
            foreach (var i in c.Items)
                if (c.Available(i.Code) < 0) Findings.Add(i.Name + ": " + c.OnLoan(i.Code) + " on loan but only " + i.Owned + " owned. Impossible.");
            if (Findings.Count == 0)
            {
                for (int t = 0; t < Truth.GetLength(0); t++)
                {
                    LoanRecord l = null;
                    foreach (var x in c.Loans) if (x.Id == Truth[t, 0]) l = x;
                    if (l == null || l.Removed) Findings.Add(Truth[t, 0] + " is a real loan (see its form) but it was removed.");
                    else if (l.UserId != Truth[t, 1] || l.ItemCode != Truth[t, 2]) Findings.Add(l.Id + " does not match its paper form: " + l.FormNote + ".");
                }
            }
            Checked = true;
            Completed = Findings.Count == 0;
            return Completed;
        }

        protected override void OnReset()
        {
            Centre.Reset();
            Checked = false;
            Findings.Clear();
        }
    }

    // ================================================================================ 3. improve a decision

    public sealed class DecisionMission : Mission
    {
        public readonly LoanCentre Centre;
        public static readonly string[] Reports =
        {
            "Requests refused (none available)",
            "Total loans last month",
            "Average days on loan",
            "Equipment list (A to Z)",
        };

        /// <summary>The report on screen (-1 = none yet) and the item chosen (null = none yet).</summary>
        public int Report { get; private set; }
        public string Choice { get; private set; }
        public string Feedback { get; private set; }

        public DecisionMission(LoanCentre centre) { Centre = centre; OnReset(); }

        public override string Title { get { return "Improve a decision"; } }
        public override string Objective { get { return "The centre can buy two more units of one kind of equipment. Choose the report that answers the question, then choose what to buy."; } }
        public override string Takeaway { get { return "The same records answer different questions. Choosing the measure that fits the decision is the skill."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "The question is where people go without. Which report shows that?",
                    "The most borrowed item is not always the one in short supply.",
                    "Look at requests that were refused because nothing was available.",
                };
            }
        }

        public void ShowReport(int report)
        {
            if (report < 0 || report >= Reports.Length) return;
            Report = report;
        }

        /// <summary>One value per item for the report on screen, counted from the request records.</summary>
        public float Value(int report, string code)
        {
            if (report == 0) return Centre.Refused(code);
            if (report == 1) return Centre.Fulfilled(code);
            if (report == 2) return Centre.AverageDays(code);
            return 0f;
        }

        public bool Choose(string code)
        {
            var item = Centre.Item(code);
            if (item == null) return false;
            Attempts++;
            Choice = code;
            string best = Centre.MostRefused();
            if (code == best)
            {
                Completed = true;
                Feedback = "Good decision. " + Centre.Refused(code) + " requests for a " + item.Name.ToLowerInvariant() + " were refused last month because none was available: that is where two more units help the most people.";
            }
            else
            {
                Completed = false;
                Feedback = item.Name + ": " + Centre.Fulfilled(code) + " loans, but only " + Centre.Refused(code) + " request(s) refused. The centre nearly always had one to give. Where were people turned away?";
            }
            return Completed;
        }

        protected override void OnReset()
        {
            Report = -1;
            Choice = null;
            Feedback = null;
        }
    }
}

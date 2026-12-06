using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>Mission 1 of the Connected Organization: order the five steps and run a request through them.</summary>
    public class WorkflowPanel : MissionPanel
    {
        WorkflowMission M { get { return (WorkflowMission)Mission; } }
        readonly List<MOButton> _slots = new List<MOButton>();
        MOLabel _result;

        protected override void BuildContent(Transform t)
        {
            Text(new Vector3(Left, 0.55f, Z1), "REQUEST:  Aisha asks to borrow a camera for Thursday", 0.032f, Accent, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < WorkflowMission.Slots; i++)
            {
                int slot = i;
                float x = -1.2f + i * 0.6f;
                Text(new Vector3(x, 0.44f, Z1), "STEP " + (i + 1), 0.026f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
                _slots.Add(Button(new Vector3(x, 0.31f, Z2), new Vector2(0.56f, 0.16f), "", () => Cycle(slot), false, 0.027f));
                if (i > 0) Text(new Vector3(x - 0.3f, 0.31f, Z1), "→", 0.05f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Bold);
            }
            Text(new Vector3(Left, 0.17f, Z1), "Select a step to change what happens there.", 0.026f, MOUI.Faint);
            Button(new Vector3(-0.95f, 0.04f, Z2), new Vector2(1.0f, 0.13f), "Run the Request", Run, true, 0.04f);
            _result = Text(new Vector3(Left, -0.08f, Z1), "", 0.031f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 2.95f);
        }

        void Cycle(int slot)
        {
            M.Cycle(slot);
            App.Audio.Tick();
            Status("");
            Changed();
        }

        void Run()
        {
            bool ok = M.Run();
            if (!ok) { App.Audio.Bad(); Status(M.Problems.Count + " problem(s) when the request ran through your workflow.", MOUI.Bad); }
            Changed();
            ((OrgCentre)World).PlayRequest(M);
        }

        public override void Refresh()
        {
            for (int i = 0; i < _slots.Count; i++) _slots[i].SetText(WorkflowMission.Name(M.Order[i]));
            if (!M.Ran) { _result.Set("Run the request to see what happens to it."); _result.Color = MOUI.Dim; return; }
            if (M.Problems.Count == 0)
            {
                _result.Set("✓  The request was submitted, approved, checked against the shelf, handed over and recorded. Aisha has her camera and the records agree.");
                _result.Color = MOUI.Good;
                return;
            }
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < M.Problems.Count && i < 5; i++) sb.Append("✗  ").Append(M.Problems[i]).Append('\n');
            _result.Set(sb.ToString().TrimEnd('\n'));
            _result.Color = MOUI.Bad;
        }
    }

    /// <summary>Mission 2: repair loan records against their paper forms; the stock counts beside them are always recounted.</summary>
    public class RecordsPanel : MissionPanel
    {
        RecordsMission M { get { return (RecordsMission)Mission; } }
        readonly List<MOButton> _user = new List<MOButton>(), _item = new List<MOButton>(), _remove = new List<MOButton>();
        readonly List<MOLabel> _note = new List<MOLabel>(), _stock = new List<MOLabel>();
        MOLabel _findings, _problems;

        protected override void BuildContent(Transform t)
        {
            Text(new Vector3(Left, 0.57f, Z1), "LOAN   BORROWER      EQUIPMENT     WHAT THE SIGNED FORM SAYS", 0.023f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            var loans = M.Centre.Loans;
            for (int i = 0; i < loans.Count; i++)
            {
                int row = i;
                float y = 0.49f - i * 0.095f;
                Text(new Vector3(Left, y, Z1), loans[i].Id, 0.03f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Mono);
                _user.Add(Button(new Vector3(-1.08f, y, Z2), new Vector2(0.4f, 0.08f), "", () => Act(() => M.CycleUser(row)), false, 0.026f));
                _item.Add(Button(new Vector3(-0.64f, y, Z2), new Vector2(0.42f, 0.08f), "", () => Act(() => M.CycleItem(row)), false, 0.026f));
                _note.Add(Text(new Vector3(-0.4f, y, Z1), "", 0.025f, MOUI.Dim));
                _remove.Add(Button(new Vector3(0.62f, y, Z2), new Vector2(0.3f, 0.08f), "", () => Act(() => M.ToggleRemoved(row)), false, 0.024f));
            }
            Text(new Vector3(0.88f, 0.57f, Z1), "STOCK (counted from loans)", 0.023f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < M.Centre.Items.Count; i++)
                _stock.Add(Text(new Vector3(0.88f, 0.48f - i * 0.085f, Z1), "", 0.026f, MOUI.Ink));
            _problems = Text(new Vector3(0.88f, 0.03f, Z1), "", 0.028f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Bold);
            Button(new Vector3(-1.0f, -0.28f, Z2), new Vector2(0.9f, 0.12f), "Check the Records", Check, true, 0.036f);
            _findings = Text(new Vector3(-0.45f, -0.22f, Z1), "", 0.028f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.9f);
        }

        void Act(System.Action change)
        {
            change();
            App.Audio.Tick();
            Status("");
            Changed();
        }

        void Check()
        {
            bool ok = M.Check();
            if (!ok) { App.Audio.Bad(); Status("The records still disagree with the forms or with each other.", MOUI.Bad); }
            Changed();
        }

        public override void Refresh()
        {
            var c = M.Centre;
            for (int i = 0; i < c.Loans.Count && i < _user.Count; i++)
            {
                var l = c.Loans[i];
                var user = c.User(l.UserId);
                var item = c.Item(l.ItemCode);
                _user[i].SetText(user != null ? user.Name : l.UserId + " ?");
                _item[i].SetText(item != null ? item.Name : l.ItemCode + " ?");
                _note[i].Set(l.Removed ? "(removed)  " + l.FormNote : l.FormNote);
                _note[i].Color = l.Removed ? MOUI.Faint : MOUI.Dim;
                _remove[i].SetText(l.Removed ? "Restore" : "Remove");
                _remove[i].SetSelected(l.Removed);
            }
            for (int i = 0; i < c.Items.Count; i++)
            {
                var it = c.Items[i];
                int free = c.Available(it.Code);
                _stock[i].Set(it.Name + ": " + it.Owned + " owned, " + c.OnLoan(it.Code) + " out, " + free + " free");
                _stock[i].Color = free < 0 ? MOUI.Bad : MOUI.Ink;
            }
            _problems.Set(c.Problems == 0 ? "No broken links found" : c.Problems + " broken link(s)");
            _problems.Color = c.Problems == 0 ? MOUI.Good : MOUI.Bad;
            if (!M.Checked) { _findings.Set("Change a borrower or equipment by selecting it. Remove only what is a true duplicate."); _findings.Color = MOUI.Dim; }
            else if (M.Findings.Count == 0) { _findings.Set("✓  Every loan matches its form, every link points to a real person and real equipment, and the stock adds up."); _findings.Color = MOUI.Good; }
            else
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < M.Findings.Count && i < 4; i++) sb.Append("✗  ").Append(M.Findings[i]).Append('\n');
                _findings.Set(sb.ToString().TrimEnd('\n'));
                _findings.Color = MOUI.Bad;
            }
        }
    }

    /// <summary>Mission 3: pick the report that answers the purchasing question, read its bars, then decide.</summary>
    public class DecisionPanel : MissionPanel
    {
        DecisionMission M { get { return (DecisionMission)Mission; } }
        readonly List<MOButton> _reports = new List<MOButton>(), _choices = new List<MOButton>();
        readonly List<Transform> _bars = new List<Transform>();
        readonly List<MOLabel> _values = new List<MOLabel>();
        MOLabel _chartTitle;
        const float ChartX = -0.55f, ChartW = 1.25f, BarBase = -0.42f, BarMax = 0.72f;

        protected override void BuildContent(Transform t)
        {
            Text(new Vector3(Left, 0.56f, Z1), "1. CHOOSE A REPORT", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < DecisionMission.Reports.Length; i++)
            {
                int report = i;
                _reports.Add(Button(new Vector3(-1.1f, 0.44f - i * 0.13f, Z2), new Vector2(0.8f, 0.11f), DecisionMission.Reports[i], () => Show(report), false, 0.024f));
            }
            _chartTitle = Text(new Vector3(ChartX, 0.56f, Z1), "", 0.03f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Bold);
            Block(new Vector3(ChartX + ChartW * 0.5f, 0f, Z1), new Vector2(ChartW + 0.1f, 1.0f), MOMat.Hex("#0d1220"));
            var items = M.Centre.Items;
            for (int i = 0; i < items.Count; i++)
            {
                float x = ChartX + 0.13f + i * (ChartW / items.Count);
                var bar = MOFactory.Quad(transform, new Vector3(x, BarBase, Z2), new Vector2(0.14f, 0.01f), MOMat.Flat(Accent), "~Bar");
                _bars.Add(bar.transform);
                _values.Add(Text(new Vector3(x, BarBase + 0.05f, Z3), "", 0.03f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Bold));
                Text(new Vector3(x, BarBase - 0.05f, Z2), items[i].Code, 0.026f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
            }
            Text(new Vector3(0.9f, 0.56f, Z1), "2. BUY TWO MORE OF", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < items.Count; i++)
            {
                string code = items[i].Code;
                _choices.Add(Button(new Vector3(1.18f, 0.44f - i * 0.13f, Z2), new Vector2(0.58f, 0.11f), items[i].Name, () => Choose(code), false, 0.028f));
            }
        }

        void Show(int report)
        {
            M.ShowReport(report);
            App.Audio.Click();
            Changed();
        }

        void Choose(string code)
        {
            bool ok = M.Choose(code);
            if (!ok) App.Audio.Bad();
            Changed();
            Status(M.Feedback, ok ? MOUI.Good : MOUI.Bad);
        }

        public override void Refresh()
        {
            var items = M.Centre.Items;
            for (int i = 0; i < _reports.Count; i++) _reports[i].SetSelected(i == M.Report);
            for (int i = 0; i < _choices.Count; i++) _choices[i].SetSelected(items[i].Code == M.Choice);
            if (M.Report < 0)
            {
                _chartTitle.Set("No report chosen yet");
                for (int i = 0; i < _bars.Count; i++) { _bars[i].gameObject.SetActive(false); _values[i].Set(""); }
                return;
            }
            _chartTitle.Set(DecisionMission.Reports[M.Report]);
            float max = 0.0001f;
            foreach (var it in items) max = Mathf.Max(max, M.Value(M.Report, it.Code));
            for (int i = 0; i < _bars.Count; i++)
            {
                float v = M.Value(M.Report, items[i].Code);
                bool list = M.Report == 3; // the alphabetical list has nothing to measure
                float h = list ? 0.01f : Mathf.Max(0.01f, v / max * BarMax);
                _bars[i].gameObject.SetActive(true);
                _bars[i].localScale = new Vector3(0.14f, h, 1f);
                var p = _bars[i].localPosition;
                p.y = BarBase + h * 0.5f;
                _bars[i].localPosition = p;
                _values[i].transform.localPosition = new Vector3(p.x, BarBase + h + 0.05f, Z3);
                _values[i].Set(list ? items[i].Name : M.Report == 2 ? v.ToString("0.0") : Mathf.RoundToInt(v).ToString());
            }
        }
    }
}

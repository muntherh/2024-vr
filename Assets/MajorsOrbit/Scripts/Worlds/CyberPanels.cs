using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>Mission 1 of the Security Lab: judge five fictional messages; the clues are explained after each answer.</summary>
    public class PhishingPanel : MissionPanel
    {
        PhishingMission M { get { return (PhishingMission)Mission; } }
        MOLabel _count, _from, _subject, _body, _link, _attachment, _verdict, _clues;
        MOButton _safe, _phish;
        int _index;

        protected override void BuildContent(Transform t)
        {
            _count = Text(new Vector3(Left, 0.57f, Z1), "", 0.03f, Accent, TextAnchor.MiddleLeft, MOFont.Mono);
            Block(new Vector3(-0.45f, 0.17f, Z1), new Vector2(2.14f, 0.7f), MOMat.Hex("#0d1418"));
            float x = -1.47f;
            string[] names = { "From", "Subject", "Message", "Link", "Attachment" };
            float[] ys = { 0.46f, 0.37f, 0.28f, 0.07f, -0.11f };
            for (int i = 0; i < names.Length; i++) Text(new Vector3(x, ys[i], Z2), names[i], 0.024f, MOUI.Faint, TextAnchor.UpperLeft, MOFont.Mono);
            _from = Text(new Vector3(x + 0.32f, 0.46f, Z2), "", 0.028f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.75f);
            _subject = Text(new Vector3(x + 0.32f, 0.37f, Z2), "", 0.03f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Bold, 1.75f);
            _body = Text(new Vector3(x + 0.32f, 0.28f, Z2), "", 0.028f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.75f);
            _link = Text(new Vector3(x + 0.32f, 0.07f, Z2), "", 0.026f, MOMat.Hex("#8fd0ff"), TextAnchor.UpperLeft, MOFont.Mono, 1.75f);
            _attachment = Text(new Vector3(x + 0.32f, -0.11f, Z2), "", 0.028f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Mono, 1.75f);

            _safe = Button(new Vector3(-1.1f, -0.33f, Z2), new Vector2(0.7f, 0.13f), "Safe", () => Answer(false), false, 0.042f);
            _phish = Button(new Vector3(-0.32f, -0.33f, Z2), new Vector2(0.7f, 0.13f), "Phishing", () => Answer(true), false, 0.042f);
            Button(new Vector3(-1.2f, -0.52f, Z2), new Vector2(0.5f, 0.1f), "Previous", () => Move(-1), false, 0.03f);
            Button(new Vector3(-0.64f, -0.52f, Z2), new Vector2(0.5f, 0.1f), "Next", () => Move(1), false, 0.03f);

            Text(new Vector3(0.72f, 0.57f, Z1), "WHAT TO NOTICE", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            _verdict = Text(new Vector3(0.72f, 0.48f, Z1), "", 0.036f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Bold, 0.78f);
            _clues = Text(new Vector3(0.72f, 0.3f, Z1), "", 0.027f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 0.78f);
        }

        void Answer(bool phishing)
        {
            bool ok = M.Answer(_index, phishing);
            if (ok) App.Audio.Good(); else App.Audio.Bad();
            Changed();
            if (!Mission.Completed)
                Status(M.AnsweredCount < PhishingMission.Inbox.Length ? "Go to the next message." : "Some answers are wrong. Read the clues and change them.", MOUI.Ink);
        }

        void Move(int step)
        {
            int n = PhishingMission.Inbox.Length;
            _index = (_index + step + n) % n;
            App.Audio.Tick();
            Refresh();
        }

        protected override void OnReset() { _index = 0; }

        public override void Refresh()
        {
            var m = PhishingMission.Inbox[_index];
            _count.Set("MESSAGE " + (_index + 1) + " OF " + PhishingMission.Inbox.Length + "     judged correctly: " + M.CorrectCount);
            _from.Set(m.From);
            _subject.Set(m.Subject);
            _body.Set(m.Body);
            _link.Set(m.Link);
            _attachment.Set(m.Attachment);
            bool answered = M.Answered(_index);
            _safe.SetSelected(answered && !M.SaidPhishing(_index));
            _phish.SetSelected(answered && M.SaidPhishing(_index));
            if (!answered)
            {
                _verdict.Set("Decide first.");
                _verdict.Color = MOUI.Dim;
                _clues.Set("The clues appear after you answer.");
                _clues.Color = MOUI.Faint;
                return;
            }
            bool ok = M.Correct(_index);
            _verdict.Set((ok ? "✓  Correct: " : "✗  Not quite: ") + (m.Phishing ? "this is phishing." : "this one is safe."));
            _verdict.Color = ok ? MOUI.Good : MOUI.Bad;
            var sb = new System.Text.StringBuilder();
            foreach (var c in m.Clues) sb.Append("•  ").Append(c).Append('\n');
            _clues.Set(sb.ToString().TrimEnd('\n'));
            _clues.Color = MOUI.Ink;
        }
    }

    /// <summary>Mission 2: a permission grid (roles by resources) and an access test that shows the consequences.</summary>
    public class AccessPanel : MissionPanel
    {
        AccessMission M { get { return (AccessMission)Mission; } }
        readonly MOButton[,] _cells = new MOButton[4, 4];
        MOLabel _results;

        protected override void BuildContent(Transform t)
        {
            for (int c = 0; c < 4; c++)
                Text(new Vector3(-0.3f + c * 0.47f, 0.54f, Z1), AccessMission.Resources[c], 0.024f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
            for (int r = 0; r < 4; r++)
            {
                float y = 0.41f - r * 0.15f;
                Text(new Vector3(Left, y + 0.025f, Z1), AccessMission.Roles[r], 0.034f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Bold);
                Text(new Vector3(Left, y - 0.03f, Z1), Cut(AccessMission.Jobs[r], 52), 0.02f, MOUI.Faint);
                for (int c = 0; c < 4; c++)
                {
                    int role = r, res = c;
                    _cells[r, c] = Button(new Vector3(-0.3f + c * 0.47f, y, Z2), new Vector2(0.42f, 0.1f), "", () => Toggle(role, res), false, 0.028f);
                }
            }
            Button(new Vector3(-1.02f, -0.28f, Z2), new Vector2(0.9f, 0.12f), "Run the Access Test", Test, true, 0.034f);
            _results = Text(new Vector3(-0.5f, -0.2f, Z1), "", 0.026f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.98f);
        }

        void Toggle(int role, int resource)
        {
            M.Toggle(role, resource);
            App.Audio.Tick();
            Status("");
            Changed();
        }

        void Test()
        {
            int issues = M.RunTest();
            if (!Mission.Completed) { App.Audio.Bad(); Status(issues > 0 ? issues + " of 8 access attempts went wrong." : "The test passed, but " + M.Mismatches + " permission(s) are still wider than the job needs.", MOUI.Bad); }
            Changed();
        }

        public override void Refresh()
        {
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                {
                    bool on = M.Allowed(r, c);
                    _cells[r, c].SetText(on ? "ALLOW" : "deny");
                    _cells[r, c].SetSelected(on);
                }
            if (!M.Tested) { _results.Set("Eight things will happen: four people doing their work, four misuses of an account. Set the permissions, then run the test."); _results.Color = MOUI.Dim; return; }
            if (M.Issues.Count == 0 && M.Mismatches == 0) { _results.Set("✓  Everyone could do their work, and every misuse was stopped."); _results.Color = MOUI.Good; return; }
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < M.Issues.Count && i < 5; i++)
            {
                var issue = M.Issues[i];
                sb.Append(issue.OverPrivileged ? "✗  NOT STOPPED: " : "✗  BLOCKED WORK: ").Append(issue.Attempt.Story).Append('\n');
            }
            if (M.Issues.Count == 0) sb.Append("Some permissions are still on that no job here needs. Switch them off: unused access is still a risk.");
            _results.Set(sb.ToString().TrimEnd('\n'));
            _results.Color = MOUI.Bad;
        }
    }

    /// <summary>Mission 3: alerts, six workstations, and three actions with visible consequences.</summary>
    public class IncidentPanel : MissionPanel
    {
        IncidentMission M { get { return (IncidentMission)Mission; } }
        readonly List<MOButton> _hosts = new List<MOButton>();
        MOLabel _alerts, _log, _working;
        int _selected = -1;

        protected override void BuildContent(Transform t)
        {
            Text(new Vector3(Left, 0.57f, Z1), "ALERTS (simulated)", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            _alerts = Text(new Vector3(Left, 0.51f, Z1), "", 0.025f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Mono, 0f);
            Text(new Vector3(Left, -0.2f, Z1), "WHAT HAPPENED", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            _log = Text(new Vector3(Left, -0.26f, Z1), "", 0.026f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.75f);

            Text(new Vector3(0.42f, 0.57f, Z1), "WORKSTATIONS: select one", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < 6; i++)
            {
                int host = i;
                var pos = new Vector3(0.68f + (i % 2) * 0.56f, 0.42f - (i / 2) * 0.2f, Z2);
                _hosts.Add(Button(pos, new Vector2(0.52f, 0.17f), "", () => Select(host), false, 0.027f));
            }
            Button(new Vector3(0.6f, -0.22f, Z2), new Vector2(0.36f, 0.11f), "Isolate", () => Do(0), false, 0.03f);
            Button(new Vector3(0.99f, -0.22f, Z2), new Vector2(0.38f, 0.11f), "Scan & Clean", () => Do(1), false, 0.026f);
            Button(new Vector3(1.37f, -0.22f, Z2), new Vector2(0.34f, 0.11f), "Reconnect", () => Do(2), false, 0.026f);
            _working = Text(new Vector3(0.42f, -0.36f, Z1), "", 0.03f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Bold, 1.08f);
        }

        void Select(int host)
        {
            _selected = host;
            App.Audio.Click();
            Refresh();
        }

        void Do(int action)
        {
            if (_selected < 0) { App.Audio.Bad(); Status("Select a workstation first.", MOUI.Warn); return; }
            int spreadBefore = M.Spread, cutBefore = M.UsersCutOff;
            string msg = action == 0 ? M.Isolate(_selected) : action == 1 ? M.Clean(_selected) : M.Reconnect(_selected);
            bool bad = M.Spread > spreadBefore || M.UsersCutOff > cutBefore;
            if (bad) App.Audio.Bad(); else App.Audio.Tick();
            Changed();
            if (!Mission.Completed) Status(msg, bad ? MOUI.Bad : MOUI.Ink);
            ((CyberLab)World).ShowIncident(M);
        }

        protected override void OnReset()
        {
            _selected = -1;
            ((CyberLab)World).ShowIncident(M);
        }

        public override void Refresh()
        {
            var sb = new System.Text.StringBuilder();
            int from = Mathf.Max(0, M.Alerts.Count - 8);
            for (int i = from; i < M.Alerts.Count; i++)
            {
                var a = M.Alerts[i];
                sb.Append(a.Time).Append("  ").Append(a.Host).Append("  ").Append(Cut(a.Text, 44)).Append('\n');
            }
            _alerts.Set(sb.ToString().TrimEnd('\n'));
            sb.Length = 0;
            for (int i = Mathf.Max(0, M.Log.Count - 3); i < M.Log.Count; i++) sb.Append(M.Log[i]).Append('\n');
            _log.Set(sb.ToString().TrimEnd('\n'));
            int working = 0;
            for (int i = 0; i < M.Hosts.Count; i++)
            {
                var h = M.Hosts[i];
                if (!h.Isolated) working++;
                string state = h.Isolated ? "ISOLATED" : "online";
                if (h.State == HostState.Cleaned) state += ", cleaned";
                _hosts[i].SetText(h.Name + "  " + h.User + "\n" + state);
                _hosts[i].SetSelected(i == _selected);
            }
            _working.Set("People able to work: " + working + " of 6\nInfection spread: " + M.Spread + " time(s)\nIncident: " + (Mission.Completed ? "CLOSED" : "OPEN"));
            _working.Color = Mission.Completed ? MOUI.Good : MOUI.Ink;
        }
    }
}

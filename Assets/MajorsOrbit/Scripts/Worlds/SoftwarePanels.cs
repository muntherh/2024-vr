using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>Mission 1 of the Software Studio: choose a block for WHEN / IF / THEN / ELSE and run the two situations.</summary>
    public class FeaturePanel : MissionPanel
    {
        FeatureMission M { get { return (FeatureMission)Mission; } }
        MOButton _when, _if, _then, _else;
        MOLabel _sentence;
        readonly List<MOLabel> _rows = new List<MOLabel>();

        protected override void BuildContent(Transform t)
        {
            string[] names = { "WHEN", "IF", "THEN", "ELSE" };
            for (int i = 0; i < 4; i++)
                Text(new Vector3(Left, 0.5f - i * 0.15f, Z1), names[i], 0.045f, Accent, TextAnchor.MiddleLeft, MOFont.Mono);
            _when = Button(new Vector3(-0.45f, 0.5f, Z2), new Vector2(1.5f, 0.12f), "", () => Act(M.CycleWhen), false, 0.038f);
            _if = Button(new Vector3(-0.45f, 0.35f, Z2), new Vector2(1.5f, 0.12f), "", () => Act(M.CycleIf), false, 0.038f);
            _then = Button(new Vector3(-0.45f, 0.2f, Z2), new Vector2(1.5f, 0.12f), "", () => Act(M.CycleThen), false, 0.038f);
            _else = Button(new Vector3(-0.45f, 0.05f, Z2), new Vector2(1.5f, 0.12f), "", () => Act(M.CycleElse), false, 0.038f);
            Text(new Vector3(Left, -0.07f, Z1), "Select a block to change it.", 0.026f, MOUI.Faint);
            _sentence = Text(new Vector3(Left, -0.14f, Z1), "", 0.034f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.75f);
            Button(new Vector3(-0.75f, -0.5f, Z2), new Vector2(0.9f, 0.13f), "Run the Program", Run, true, 0.04f);

            Text(new Vector3(0.5f, 0.55f, Z1), "WHAT HAPPENS AT THE DOOR", 0.028f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < DoorProject.FeatureCases.Length; i++)
                _rows.Add(Text(new Vector3(0.5f, 0.46f - i * 0.2f, Z1), "", 0.034f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1f));
        }

        void Act(System.Action change)
        {
            change();
            App.Audio.Tick();
            Status("");
            Changed();
            ((SoftwareStudio)World).ProgramChanged();
        }

        protected override void OnReset() { ((SoftwareStudio)World).ProgramChanged(); }

        void Run()
        {
            bool ok = M.Run();
            if (!ok) { App.Audio.Bad(); Status("The program does not do what the requirement says yet. Compare each line with the requirement.", MOUI.Bad); }
            Changed();
            ((SoftwareStudio)World).PlayDoor(M.Results);
        }

        public override void Refresh()
        {
            var p = M.Project.Program;
            _when.SetText(DoorProgram.Name(p.When));
            _if.SetText(DoorProgram.Name(p.If));
            _then.SetText(DoorProgram.Name(p.Then));
            _else.SetText(DoorProgram.Name(p.Else));
            _sentence.Set("Your program: when " + DoorProgram.Name(p.When) + ", if " + DoorProgram.Name(p.If) + " then " + DoorProgram.Name(p.Then) + ", otherwise " + DoorProgram.Name(p.Else) + ".");
            for (int i = 0; i < _rows.Count; i++)
            {
                var c = DoorProject.FeatureCases[i];
                if (i >= M.Results.Count) { _rows[i].Set(c.Name + ":\nnot run yet"); _rows[i].Color = MOUI.Dim; continue; }
                var r = M.Results[i];
                _rows[i].Set((r.Pass ? "✓  " : "✗  ") + c.Name + ":\nthe door will " + DoorProgram.Name(r.Actual) + (r.Pass ? "" : "\n(should " + DoorProgram.Name(c.Expected) + ")"));
                _rows[i].Color = r.Pass ? MOUI.Good : MOUI.Bad;
            }
        }
    }

    /// <summary>Mission 2: a readable logic flow with a planted off-by-one defect; the learner changes the comparison blocks.</summary>
    public class BugPanel : MissionPanel
    {
        BugMission M { get { return (BugMission)Mission; } }
        MOButton _low, _high;
        readonly List<MOLabel> _rows = new List<MOLabel>();

        protected override void BuildContent(Transform t)
        {
            float x = Left;
            Text(new Vector3(x, 0.52f, Z1), "WHEN a card is scanned", 0.04f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Mono);
            Text(new Vector3(x, 0.4f, Z1), "IF   the card is valid", 0.04f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Mono);
            Text(new Vector3(x, 0.26f, Z1), "AND  hour", 0.04f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Mono);
            _low = Button(new Vector3(x + 0.62f, 0.26f, Z2), new Vector2(0.24f, 0.11f), "", () => Act(M.CycleLow), false, 0.05f);
            Text(new Vector3(x + 0.8f, 0.26f, Z1), "8", 0.04f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Mono);
            Text(new Vector3(x, 0.12f, Z1), "AND  hour", 0.04f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Mono);
            _high = Button(new Vector3(x + 0.62f, 0.12f, Z2), new Vector2(0.24f, 0.11f), "", () => Act(M.CycleHigh), false, 0.05f);
            Text(new Vector3(x + 0.8f, 0.12f, Z1), "17", 0.04f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Mono);
            Text(new Vector3(x, -0.02f, Z1), "THEN open the door", 0.04f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Mono);
            Text(new Vector3(x, -0.14f, Z1), "ELSE show \"Access denied\"", 0.04f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Mono);
            Text(new Vector3(x, -0.27f, Z1), "The lab is open from 8:00 up to, but not including, 17:00.\nSelect a comparison block to change it.", 0.028f, MOUI.Faint, TextAnchor.UpperLeft);
            Button(new Vector3(-0.95f, -0.52f, Z2), new Vector2(1.0f, 0.13f), "Run the Four Cases", Run, true, 0.038f);

            Text(new Vector3(0.05f, 0.55f, Z1), "CASE                              SHOULD          DOES", 0.024f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < BugMission.Cases.Length; i++)
                _rows.Add(Text(new Vector3(0.05f, 0.44f - i * 0.17f, Z1), "", 0.03f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.45f));
        }

        void Act(System.Action change)
        {
            change();
            App.Audio.Tick();
            Status("");
            Changed();
        }

        void Run()
        {
            bool ok = M.Run();
            if (!ok)
            {
                App.Audio.Bad();
                Status(M.Attempts == 1 ? "Reproduced: at least one case fails. Now change one block and run again." : "Still failing. Read the failing rows: which hours are wrongly opened or refused?", MOUI.Bad);
            }
            Changed();
            ((SoftwareStudio)World).PlayDoor(M.Results);
            if (ok) ((SoftwareStudio)World).ProgramChanged();
        }

        public override void Refresh()
        {
            _low.SetText(DoorProgram.Symbol(M.Program.Low));
            _high.SetText(DoorProgram.Symbol(M.Program.High));
            for (int i = 0; i < _rows.Count; i++)
            {
                var c = BugMission.Cases[i];
                if (i >= M.Results.Count) { _rows[i].Set(c.Name + "\nshould " + DoorProgram.Name(c.Expected) + "   (not run yet)"); _rows[i].Color = MOUI.Dim; continue; }
                var r = M.Results[i];
                _rows[i].Set((r.Pass ? "✓  " : "✗  ") + c.Name + "\nshould " + DoorProgram.Name(c.Expected) + "   does: " + DoorProgram.Name(r.Actual));
                _rows[i].Color = r.Pass ? MOUI.Good : MOUI.Bad;
            }
        }
    }

    /// <summary>Mission 3: run the six release tests on the learner's own program; release is refused until all pass.</summary>
    public class ReleasePanel : MissionPanel
    {
        ReleaseMission M { get { return (ReleaseMission)Mission; } }
        MOButton _release;
        MOLabel _program, _score;
        readonly List<MOLabel> _rows = new List<MOLabel>();

        protected override void BuildContent(Transform t)
        {
            _program = Text(new Vector3(Left, 0.57f, Z1), "", 0.027f, MOUI.Dim, TextAnchor.UpperLeft, MOFont.Body, 2.95f);
            Text(new Vector3(Left, 0.4f, Z1), "TEST", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            Text(new Vector3(0.1f, 0.4f, Z1), "SHOULD", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            Text(new Vector3(0.8f, 0.4f, Z1), "DOES", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < DoorProject.Suite.Length; i++)
            {
                float y = 0.31f - i * 0.095f;
                _rows.Add(Text(new Vector3(Left, y, Z1), "", 0.03f, MOUI.Ink));
                _rows.Add(Text(new Vector3(0.1f, y, Z1), "", 0.03f, MOUI.Ink));
                _rows.Add(Text(new Vector3(0.8f, y, Z1), "", 0.03f, MOUI.Ink));
            }
            Button(new Vector3(-0.95f, -0.5f, Z2), new Vector2(0.95f, 0.13f), "Run All Tests", Run, true, 0.04f);
            _release = Button(new Vector3(0.1f, -0.5f, Z2), new Vector2(0.95f, 0.13f), "Release", Release, false, 0.04f);
            _score = Text(new Vector3(0.75f, -0.5f, Z1), "", 0.05f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
        }

        void Run()
        {
            int passed = M.RunTests();
            App.Audio.Click();
            Status(passed == DoorProject.Suite.Length ? "All six tests pass. The program is ready to release." : (DoorProject.Suite.Length - passed) + " test(s) fail. Fix the logic at the workbench or the debugging desk, then test again.",
                passed == DoorProject.Suite.Length ? MOUI.Good : MOUI.Bad);
            Changed();
        }

        void Release()
        {
            string refused = M.Release();
            if (refused != null) { App.Audio.Bad(); Status(refused, MOUI.Bad); Changed(); return; }
            Changed();
            ((SoftwareStudio)World).PlayRelease();
        }

        public override void Refresh()
        {
            var p = M.Project.Program;
            _program.Set("Program under test: when " + DoorProgram.Name(p.When) + ", if " + DoorProgram.Name(p.If) + " and hour " + DoorProgram.Symbol(p.Low) + " 8 and hour "
                         + DoorProgram.Symbol(p.High) + " 17, then " + DoorProgram.Name(p.Then) + ", otherwise " + DoorProgram.Name(p.Else) + ".");
            for (int i = 0; i < DoorProject.Suite.Length; i++)
            {
                var c = DoorProject.Suite[i];
                bool ran = M.Tested && i < M.Results.Count;
                var color = !ran ? MOUI.Dim : M.Results[i].Pass ? MOUI.Good : MOUI.Bad;
                _rows[i * 3].Set((ran ? (M.Results[i].Pass ? "✓  " : "✗  ") : "    ") + c.Name);
                _rows[i * 3 + 1].Set(DoorProgram.Name(c.Expected));
                _rows[i * 3 + 2].Set(ran ? DoorProgram.Name(M.Results[i].Actual) : "not run");
                for (int k = 0; k < 3; k++) _rows[i * 3 + k].Color = color;
            }
            _score.Set(M.Released ? "RELEASED" : M.Tested ? M.Passed + " / " + DoorProject.Suite.Length + " pass" : "");
            _score.Color = M.Released || (M.Tested && M.Passed == DoorProject.Suite.Length) ? MOUI.Good : MOUI.Ink;
            _release.SetEnabled(M.Tested && !M.Released);
        }
    }
}

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// Mission 4 of the Software Studio, DEBUG REACTOR: five instruction slots (sequence, an IF and a REPEAT loop), a
    /// step-by-step run with the reactor's readings, faults that say exactly where the program failed, and a safe start.
    /// </summary>
    public class ReactorPanel : MissionPanel
    {
        ReactorMission M { get { return (ReactorMission)Mission; } }
        readonly System.Collections.Generic.List<MOButton> _slots = new System.Collections.Generic.List<MOButton>();
        readonly System.Collections.Generic.List<MOLabel> _trace = new System.Collections.Generic.List<MOLabel>();
        MOLabel _gauges;

        protected override void BuildContent(Transform t)
        {
            Text(new Vector3(Left, 0.57f, Z1), "PROGRAM  (select a line to change its block)", 0.028f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < ReactorMission.Slots; i++)
            {
                int k = i;
                Text(new Vector3(Left, 0.47f - i * 0.12f, Z1), (i + 1).ToString(), 0.04f, Accent, TextAnchor.MiddleLeft, MOFont.Mono);
                _slots.Add(Button(new Vector3(-0.68f, 0.47f - i * 0.12f, Z2), new Vector2(1.45f, 0.1f), "", () => Change(k), false, 0.034f));
            }
            Button(new Vector3(-0.85f, -0.2f, Z2), new Vector2(0.9f, 0.13f), "Run the Program", Run, true, 0.04f);
            Text(new Vector3(0.18f, 0.57f, Z1), "RUN, STEP BY STEP", 0.028f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < 8; i++) _trace.Add(Text(new Vector3(0.18f, 0.48f - i * 0.075f, Z1), "", 0.028f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Body, 1.3f));
            _gauges = Text(new Vector3(0.18f, -0.2f, Z1), "", 0.03f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
        }

        void Change(int slot)
        {
            M.Cycle(slot);
            App.Audio.Tick();
            Status("");
            Changed();
        }

        void Run()
        {
            bool ok = M.Run();
            if (!ok) { App.Audio.Bad(); Status("Fault on the highlighted step. Change the program and run it again.", MOUI.Bad); }
            Changed();
            var studio = World as SoftwareStudio;
            if (studio != null) studio.ReactorResult(ok);
        }

        public override void Refresh()
        {
            int faultSlot = -1;
            if (M.Ran && M.Trace.Count > 0 && M.Trace[M.Trace.Count - 1].Error) faultSlot = M.Trace[M.Trace.Count - 1].Slot;
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].SetText(ReactorMission.Name(M.Program[i]));
                _slots[i].SetSelected(i == faultSlot);
            }
            int first = System.Math.Max(0, M.Trace.Count - _trace.Count);
            for (int i = 0; i < _trace.Count; i++)
            {
                int k = first + i;
                if (k >= M.Trace.Count) { _trace[i].Set(""); continue; }
                var st = M.Trace[k];
                _trace[i].Set((st.Slot + 1) + ".  " + st.Text);
                _trace[i].Color = st.Error ? MOUI.Bad : st.Running ? MOUI.Good : MOUI.Ink;
            }
            if (!M.Ran) { _gauges.Set("Core " + ReactorMission.StartTemperature + " °C  ·  rods 0/3  ·  valve shut  ·  coolant off"); return; }
            var last = M.Trace.Count > 0 ? M.Trace[M.Trace.Count - 1] : null;
            if (last != null)
                _gauges.Set("Core " + last.Temperature + " °C  ·  rods " + last.Rods + "/3  ·  valve " + (last.Valve ? "open" : "shut") + "  ·  coolant " + (last.Coolant ? "on" : "off") + (last.Running ? "  ·  ONLINE" : ""));
        }
    }
}

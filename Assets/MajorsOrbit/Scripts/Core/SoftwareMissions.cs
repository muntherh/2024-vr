using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    public enum DoorTrigger { CardScanned, EveryMinute, DoorCloses }
    public enum DoorCondition { CardIsValid, CardIsExpired, Always }
    public enum DoorAction { OpenDoor, ShowDenied, SoundAlarm, DoNothing }
    public enum Compare { Greater, GreaterOrEqual, Less, LessOrEqual, Equal }

    /// <summary>One situation at the lab door.</summary>
    public sealed class DoorCase
    {
        public string Name;
        public bool CardValid;
        public int Hour;
        /// <summary>What the requirement says must happen.</summary>
        public DoorAction Expected;

        public DoorCase(string name, bool cardValid, int hour, DoorAction expected)
        {
            Name = name; CardValid = cardValid; Hour = hour; Expected = expected;
        }
    }

    /// <summary>
    /// The lab-door program the learner builds from predefined blocks:
    ///   WHEN trigger  IF condition [AND hour (low) 8 AND hour (high) 17]  THEN action  ELSE action.
    /// It is interpreted by <see cref="Run"/>; no user code is ever executed.
    /// </summary>
    public sealed class DoorProgram
    {
        public DoorTrigger When = DoorTrigger.EveryMinute;
        public DoorCondition If = DoorCondition.Always;
        public DoorAction Then = DoorAction.DoNothing;
        public DoorAction Else = DoorAction.DoNothing;
        /// <summary>Opening hours check: hour (Low) 8 and hour (High) 17. Used when <see cref="UseHours"/> is on.</summary>
        public Compare Low = Compare.Greater;
        public Compare High = Compare.Less;
        public bool UseHours;

        public const int OpenHour = 8, CloseHour = 17;

        public static bool Test(int a, Compare op, int b)
        {
            switch (op)
            {
                case Compare.Greater: return a > b;
                case Compare.GreaterOrEqual: return a >= b;
                case Compare.Less: return a < b;
                case Compare.LessOrEqual: return a <= b;
                default: return a == b;
            }
        }

        public static string Symbol(Compare op)
        {
            switch (op)
            {
                case Compare.Greater: return ">";
                case Compare.GreaterOrEqual: return ">=";
                case Compare.Less: return "<";
                case Compare.LessOrEqual: return "<=";
                default: return "==";
            }
        }

        /// <summary>What the door does when a card is scanned in this situation.</summary>
        public DoorAction Run(DoorCase c)
        {
            if (When != DoorTrigger.CardScanned) return DoorAction.DoNothing; // the program never reacts to a scan
            bool ok = If == DoorCondition.Always || (If == DoorCondition.CardIsValid ? c.CardValid : !c.CardValid);
            if (UseHours) ok = ok && Test(c.Hour, Low, OpenHour) && Test(c.Hour, High, CloseHour);
            return ok ? Then : Else;
        }

        public static string Name(DoorTrigger t) { return t == DoorTrigger.CardScanned ? "a card is scanned" : t == DoorTrigger.EveryMinute ? "every minute passes" : "the door closes"; }
        public static string Name(DoorCondition c) { return c == DoorCondition.CardIsValid ? "the card is valid" : c == DoorCondition.CardIsExpired ? "the card is expired" : "always"; }
        public static string Name(DoorAction a)
        {
            return a == DoorAction.OpenDoor ? "open the door" : a == DoorAction.ShowDenied ? "show \"Access denied\"" : a == DoorAction.SoundAlarm ? "sound the alarm" : "do nothing";
        }
    }

    /// <summary>The door software shared by the three studio missions: what is built in one is tested in the next.</summary>
    public sealed class DoorProject
    {
        public readonly DoorProgram Program = new DoorProgram();

        public static readonly DoorCase[] FeatureCases =
        {
            new DoorCase("Valid card", true, 10, DoorAction.OpenDoor),
            new DoorCase("Expired card", false, 10, DoorAction.ShowDenied),
        };

        /// <summary>The release test suite. Opening hours: from 8:00 up to, but not including, 17:00.</summary>
        public static readonly DoorCase[] Suite =
        {
            new DoorCase("Valid card at 10:00", true, 10, DoorAction.OpenDoor),
            new DoorCase("Expired card at 10:00", false, 10, DoorAction.ShowDenied),
            new DoorCase("Valid card at 8:00 (opening time)", true, 8, DoorAction.OpenDoor),
            new DoorCase("Valid card at 7:00 (before opening)", true, 7, DoorAction.ShowDenied),
            new DoorCase("Valid card at 16:00 (last hour)", true, 16, DoorAction.OpenDoor),
            new DoorCase("Valid card at 17:00 (closing time)", true, 17, DoorAction.ShowDenied),
        };

        public void Reset()
        {
            Program.When = DoorTrigger.EveryMinute;
            Program.If = DoorCondition.Always;
            Program.Then = DoorAction.DoNothing;
            Program.Else = DoorAction.DoNothing;
            Program.Low = Compare.Greater;   // the planted defect: 8:00 itself is refused
            Program.High = Compare.Less;
            Program.UseHours = false;
        }

        public DoorProject() { Reset(); }
    }

    public sealed class CaseResult
    {
        public DoorCase Case;
        public DoorAction Actual;
        public bool Pass { get { return Actual == Case.Expected; } }
    }

    // ================================================================================== 1. build a feature

    public sealed class FeatureMission : Mission
    {
        public readonly DoorProject Project;
        public readonly List<CaseResult> Results = new List<CaseResult>();

        public FeatureMission(DoorProject project) { Project = project; }

        public override string Title { get { return "Build a feature"; } }
        public override string Objective { get { return "Requirement: when a card is scanned, open the door if the card is valid; otherwise show \"Access denied\". Choose a block for each step, then run it."; } }
        public override string Takeaway { get { return "A requirement becomes software as a trigger, a condition, and what to do in each case."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Read the requirement one phrase at a time: WHEN, IF, THEN, OTHERWISE.",
                    "The program must start when a card is scanned, not on a timer.",
                    "IF the card is valid THEN open the door, ELSE show \"Access denied\".",
                };
            }
        }

        public void CycleWhen() { Project.Program.When = (DoorTrigger)(((int)Project.Program.When + 1) % 3); Results.Clear(); }
        public void CycleIf() { Project.Program.If = (DoorCondition)(((int)Project.Program.If + 1) % 3); Results.Clear(); }
        public void CycleThen() { Project.Program.Then = (DoorAction)(((int)Project.Program.Then + 1) % 4); Results.Clear(); }
        public void CycleElse() { Project.Program.Else = (DoorAction)(((int)Project.Program.Else + 1) % 4); Results.Clear(); }

        /// <summary>Runs the two situations from the requirement (opening hours are not part of this feature yet).</summary>
        public bool Run()
        {
            Attempts++;
            Results.Clear();
            bool hours = Project.Program.UseHours;
            Project.Program.UseHours = false;
            bool all = true;
            foreach (var c in DoorProject.FeatureCases)
            {
                var r = new CaseResult { Case = c, Actual = Project.Program.Run(c) };
                Results.Add(r);
                if (!r.Pass) all = false;
            }
            Project.Program.UseHours = hours;
            Completed = all;
            return all;
        }

        protected override void OnReset()
        {
            // only this mission's four blocks: a fix made at the debugging desk stays in the project
            var p = Project.Program;
            p.When = DoorTrigger.EveryMinute;
            p.If = DoorCondition.Always;
            p.Then = DoorAction.DoNothing;
            p.Else = DoorAction.DoNothing;
            Results.Clear();
        }
    }

    // ================================================================================ 2. find and fix a bug

    /// <summary>
    /// A colleague added opening hours (8:00 to 17:00) to a working door program, and now someone is refused at
    /// exactly 8:00. The learner reproduces it, changes the comparison, and reruns.
    /// </summary>
    public sealed class BugMission : Mission
    {
        public readonly DoorProject Project;
        public readonly List<CaseResult> Results = new List<CaseResult>();
        // the bug report is about this program, whatever state mission 1 is in
        public readonly DoorProgram Program = new DoorProgram();

        public static readonly DoorCase[] Cases =
        {
            new DoorCase("Valid card at 8:00 (the reported problem)", true, 8, DoorAction.OpenDoor),
            new DoorCase("Valid card at 12:00", true, 12, DoorAction.OpenDoor),
            new DoorCase("Valid card at 7:00", true, 7, DoorAction.ShowDenied),
            new DoorCase("Valid card at 17:00", true, 17, DoorAction.ShowDenied),
        };

        public BugMission(DoorProject project) { Project = project; OnReset(); }

        public override string Title { get { return "Find and fix a bug"; } }
        public override string Objective { get { return "Bug report: \"The lab opens at 8:00, but my valid card was refused at exactly 8:00.\" Reproduce it, change the logic, and run again."; } }
        public override string Takeaway { get { return "Reproduce the defect first, change one thing, and rerun. Boundaries such as \"exactly 8:00\" are where defects hide."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Press Run first and find the failing case. A fix you cannot reproduce is a guess.",
                    "The lab is open from 8:00. Is 8 greater than 8?",
                    "\"hour > 8\" leaves out 8 itself. \"hour >= 8\" includes it. Closing time must stay excluded.",
                };
            }
        }

        public void CycleLow() { Program.Low = (Compare)(((int)Program.Low + 1) % 5); Results.Clear(); }
        public void CycleHigh() { Program.High = (Compare)(((int)Program.High + 1) % 5); Results.Clear(); }

        public bool Run()
        {
            Attempts++;
            Results.Clear();
            bool all = true;
            foreach (var c in Cases)
            {
                var r = new CaseResult { Case = c, Actual = Program.Run(c) };
                Results.Add(r);
                if (!r.Pass) all = false;
            }
            Completed = all;
            if (all)
            {
                // the fix goes into the shared project so the release tests use it
                Project.Program.Low = Program.Low;
                Project.Program.High = Program.High;
            }
            return all;
        }

        protected override void OnReset()
        {
            Program.When = DoorTrigger.CardScanned;
            Program.If = DoorCondition.CardIsValid;
            Program.Then = DoorAction.OpenDoor;
            Program.Else = DoorAction.ShowDenied;
            Program.UseHours = true;
            Program.Low = Compare.Greater;
            Program.High = Compare.Less;
            Results.Clear();
        }
    }

    // ================================================================================== 3. test and release

    /// <summary>
    /// Runs the release suite against the learner's own work: the feature from mission 1 with the opening-hours
    /// logic from mission 2. Release is refused until every required test passes.
    /// </summary>
    public sealed class ReleaseMission : Mission
    {
        public readonly DoorProject Project;
        public readonly List<CaseResult> Results = new List<CaseResult>();
        public bool Tested { get; private set; }
        public bool Released { get; private set; }

        public ReleaseMission(DoorProject project) { Project = project; }

        public override string Title { get { return "Test and release"; } }
        public override string Objective { get { return "Run the six release tests against the door program you built. Release it only when every test passes."; } }
        public override string Takeaway { get { return "Tests compare what should happen with what does happen. Releasing only on green protects the people who use the software."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Each row shows what should happen and what your program does. Start with the first red row.",
                    "The first two tests check the feature from mission 1. The other four check the opening hours from mission 2.",
                    "Go back to the workbench or the debugging desk, fix the logic, then run the tests again.",
                };
            }
        }

        public int Passed { get { int n = 0; foreach (var r in Results) if (r.Pass) n++; return n; } }

        public int RunTests()
        {
            Attempts++;
            Results.Clear();
            Released = false;
            bool hours = Project.Program.UseHours;
            Project.Program.UseHours = true;
            foreach (var c in DoorProject.Suite) Results.Add(new CaseResult { Case = c, Actual = Project.Program.Run(c) });
            Project.Program.UseHours = hours;
            Tested = true;
            return Passed;
        }

        /// <summary>Releases only when the last test run was all green. Returns null on success, else the reason.</summary>
        public string Release()
        {
            if (!Tested) return "Run the tests first. Nothing is released untested.";
            if (Passed < Results.Count) return (Results.Count - Passed) + " test(s) are failing. Release refused.";
            Released = true;
            Completed = true;
            return null;
        }

        /// <summary>The program changed: old results no longer describe it.</summary>
        public void Invalidate()
        {
            Tested = false;
            Released = false;
            Results.Clear();
            Completed = false;
        }

        protected override void OnReset()
        {
            Tested = false; Released = false;
            Results.Clear();
        }
    }
}

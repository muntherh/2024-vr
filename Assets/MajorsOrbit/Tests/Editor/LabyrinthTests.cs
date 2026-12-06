using NUnit.Framework;

namespace CIS.MajorsOrbit.Tests
{
    public class MazeTests
    {
        [Test]
        public void EveryRequiredPlaceIsReachableWithDoorsShut()
        {
            var maze = MazeLayout.CreateDefault();
            Assert.IsNull(maze.Validate());
            Assert.AreEqual(9, maze.Width);
            Assert.AreEqual(9, maze.Height);
        }

        [Test]
        public void StationsSitInDeadEndsAcrossAllFourSectors()
        {
            var maze = MazeLayout.CreateDefault();
            var sectors = new System.Collections.Generic.HashSet<int>();
            for (int s = 0; s < 6; s++)
            {
                var c = maze.Feature(LabyrinthGame.StationFeature(s));
                Assert.AreEqual(1, maze.OpenSides(c), "station " + (s + 1) + " is a dead end");
                sectors.Add(maze.Sector(c));
            }
            Assert.AreEqual(4, sectors.Count);
        }

        [Test]
        public void DoorsOpenAShorterWayBack()
        {
            var maze = MazeLayout.CreateDefault();
            var closed = maze.Path(maze.Feature('T'), maze.Feature('A'));
            maze.DoorsOpen = true;
            var open = maze.Path(maze.Feature('T'), maze.Feature('A'));
            Assert.IsNotNull(closed);
            Assert.IsNotNull(open);
            Assert.Less(open.Count, closed.Count);
        }

        [Test]
        public void EncounterSpawnsAreReachableAndAwayFromTheirTriggers()
        {
            var maze = MazeLayout.CreateDefault();
            maze.DoorsOpen = true;
            foreach (var w in LabyrinthPlan.Waves())
                foreach (var s in w.Spawns)
                    foreach (int t in w.TriggerCells)
                    {
                        var path = maze.Path(new MazeLayout.Cell(t / 16, t % 16), new MazeLayout.Cell(s.X, s.Y));
                        Assert.IsNotNull(path, w.Id);
                        Assert.GreaterOrEqual(path.Count - 1, 2, w.Id + ": spawn too close to its trigger");
                    }
        }
    }

    public class LabyrinthProgressTests
    {
        static LabyrinthGame SolveAll(LabyrinthMode mode)
        {
            var g = new LabyrinthGame(mode);
            int rounds = mode == LabyrinthMode.Full ? 2 : 1;
            for (int r = 0; r < rounds; r++)
                for (int s = 0; s < 6; s++)
                {
                    ForceSolve(g.Stations[s]);
                    var t = g.ReleaseToken(s);
                    Assert.IsNotNull(t);
                    Assert.IsTrue(g.Collect(t.Id));
                }
            return g;
        }

        // drives each station to its correct answer through its public controls
        static void ForceSolve(StationChallenge st)
        {
            var p = st as PhishingStation;
            if (p != null) for (int i = 0; i < p.Items.Length; i++) if (p.Items[i].Suspicious != p.Marked[i]) p.Toggle(i);
            var a = st as AccessStation;
            if (a != null) for (int i = 0; i < a.Cards.Length; i++) { a.Cycle(i); if ((a.Choice[i] == 1) != a.Cards[i].IsAuthentication) a.Cycle(i); }
            var b = st as BinaryStation;
            if (b != null) while (b.GuessLetter != b.Letter(b.Round)) b.Step(1);
            var l = st as LogicStation;
            if (l != null) l.Choose(l.Round == 0 ? LogicGate.AND : LogicGate.XOR);
            var r = st as ResponseStation;
            if (r != null)
                for (int i = 0; i < 5; i++)
                {
                    int at = System.Array.IndexOf(r.Order, i);
                    if (at != i) { r.Press(i); r.Press(at); }
                }
            var c = st as IntegrityStation;
            if (c != null) c.Choose(1);
            Assert.IsTrue(st.Submit(), st.Title + " round " + st.Round);
        }

        [Test]
        public void QuickTokensSpellSecureWithTwoSeparateEs()
        {
            var g = SolveAll(LabyrinthMode.Quick);
            Assert.AreEqual(6, g.Tokens.Count);
            var letters = new char[6];
            for (int i = 0; i < 6; i++) letters[i] = g.Tokens[i].Letter;
            CollectionAssert.AreEquivalent("SECURE".ToCharArray(), letters);
            Assert.AreNotEqual(g.Tokens[1].Id, g.Tokens[5].Id);
            Assert.AreEqual('E', g.Tokens[1].Letter);
            Assert.AreEqual('E', g.Tokens[5].Letter);
        }

        [Test]
        public void IncompleteAnswerIsNeverAccepted()
        {
            var g = SolveAll(LabyrinthMode.Quick);
            Assert.IsTrue(g.Socket(0, 0, 0));
            Assert.AreEqual(TerminalResult.Incomplete, g.SubmitTerminal());
            Assert.AreEqual(LabPhase.Exploring, g.Phase);
            Assert.IsFalse(g.TakeWeapon());
        }

        [Test]
        public void EitherEFitsEitherSlotAndTheCrateOpensOnce()
        {
            var g = SolveAll(LabyrinthMode.Quick);
            // tokens in station order: S E C U R E. Put the second E (id 5) in slot 1 and the first E (id 1) in slot 5.
            int[] order = { 0, 5, 2, 3, 4, 1 };
            for (int i = 0; i < 6; i++) Assert.IsTrue(g.Socket(0, i, order[i]));
            Assert.AreEqual(TerminalResult.Correct, g.SubmitTerminal());
            Assert.AreEqual(LabPhase.Reveal, g.Phase);
            Assert.IsFalse(g.CombatAllowed, "no combat before the weapon is taken");
            Assert.IsTrue(g.TakeWeapon());
            Assert.IsFalse(g.TakeWeapon(), "the crate gives one weapon");
            Assert.IsTrue(g.CombatAllowed);
            Assert.IsTrue(g.Maze.DoorsOpen);
        }

        [Test]
        public void WrongArrangementIsRecoverableAndHintsGrow()
        {
            var g = SolveAll(LabyrinthMode.Quick);
            int[] wrong = { 2, 0, 1, 3, 4, 5 }; // C S E U R E
            for (int i = 0; i < 6; i++) g.Socket(0, i, wrong[i]);
            string first = g.Terminal.Hint();
            Assert.AreEqual(TerminalResult.Wrong, g.SubmitTerminal());
            Assert.AreNotEqual(first, g.Terminal.Hint());
            g.UnsocketAll();
            foreach (var t in g.Tokens) Assert.AreEqual(TokenState.Carried, t.State, "tokens come back, never lost");
            int[] right = { 0, 1, 2, 3, 4, 5 };
            for (int i = 0; i < 6; i++) g.Socket(0, i, right[i]);
            Assert.AreEqual(TerminalResult.Correct, g.SubmitTerminal());
        }

        [Test]
        public void MovingATokenBetweenSlotsKeepsOneCopy()
        {
            var g = SolveAll(LabyrinthMode.Quick);
            g.Socket(0, 0, 3);
            g.Socket(0, 4, 3);
            Assert.AreEqual(-1, g.Terminal.TokenAt(0, 0));
            Assert.AreEqual(3, g.Terminal.TokenAt(0, 4));
            g.Socket(0, 4, 2); // replaces token 3, which goes back to the player
            Assert.AreEqual(TokenState.Carried, g.Token(3).State);
        }

        [Test]
        public void FullModeNeedsBothWords()
        {
            var g = SolveAll(LabyrinthMode.Full);
            Assert.AreEqual(12, g.Tokens.Count);
            string secure = "SECURE", verify = "VERIFY";
            var used = new System.Collections.Generic.HashSet<int>();
            for (int w = 0; w < 2; w++)
            {
                string word = w == 0 ? secure : verify;
                for (int i = 0; i < word.Length; i++)
                    foreach (var t in g.Tokens)
                        if (t.Letter == word[i] && !used.Contains(t.Id)) { used.Add(t.Id); g.Socket(w, i, t.Id); break; }
            }
            Assert.AreEqual(TerminalResult.Correct, g.SubmitTerminal());
        }

        [Test]
        public void TokensCannotBeCollectedBeforeTheirStationIsSolved()
        {
            var g = new LabyrinthGame(LabyrinthMode.Quick);
            Assert.IsNull(g.ReleaseToken(0));
            Assert.IsFalse(g.Collect(0));
            Assert.IsFalse(g.Stations[0].Submit(), "nothing marked yet");
        }

        [Test]
        public void RebootRestoresTheCheckpointAndRestartsUnclearedWaves()
        {
            var g = SolveAll(LabyrinthMode.Quick);
            for (int i = 0; i < 6; i++) g.Socket(0, i, i);
            g.SubmitTerminal();
            g.TakeWeapon();
            g.SaveCheckpoint(4, 0);
            var waves = LabyrinthPlan.Waves();
            Assert.IsTrue(g.ShouldStartWave(waves[0], 6, 0));
            g.WaveStarted(waves[0].Id);
            g.WaveCleared(waves[0].Id);
            g.SaveCheckpoint(6, 0);
            Assert.IsTrue(g.ShouldStartWave(waves[1], 5, 2));
            g.WaveStarted(waves[1].Id);
            Assert.IsTrue(g.Hurt(150));
            g.RestoreCheckpoint();
            Assert.AreEqual(LabyrinthGame.MaxHealth, g.Health);
            Assert.IsTrue(g.WeaponTaken);
            Assert.IsFalse(g.ShouldStartWave(waves[0], 6, 0), "a cleared wave stays cleared");
            Assert.IsTrue(g.ShouldStartWave(waves[1], 5, 2), "an unfinished wave starts again");
            Assert.AreEqual(1, g.Reboots);
        }

        [Test]
        public void GuardianAndExtractionInOrder()
        {
            var g = SolveAll(LabyrinthMode.Quick);
            Assert.IsFalse(g.EnterHall(), "not before the weapon");
            for (int i = 0; i < 6; i++) g.Socket(0, i, i);
            g.SubmitTerminal();
            g.TakeWeapon();
            Assert.IsFalse(g.Extract());
            Assert.IsTrue(g.EnterHall());
            Assert.IsFalse(g.Extract(), "not before the guardian falls");
            Assert.IsTrue(g.DefeatGuardian());
            Assert.IsTrue(g.Extract());
            var r = g.Results();
            Assert.AreEqual(6, r.TokensCollected);
            Assert.AreEqual(100, r.PuzzleAccuracy);
        }

        [Test]
        public void NoDamageBeforeTheWeapon()
        {
            var g = new LabyrinthGame(LabyrinthMode.Quick);
            Assert.IsFalse(g.Hurt(50));
            Assert.AreEqual(LabyrinthGame.MaxHealth, g.Health);
        }

        [Test]
        public void WeaponEnergyDrainsAndRecharges()
        {
            var w = new WeaponEnergy();
            int shots = 0;
            while (w.TryFire()) { shots++; w.Tick(WeaponEnergy.ShotInterval); }
            Assert.AreEqual(8, shots);
            w.Tick(WeaponEnergy.RechargeDelay + 1f);
            Assert.IsTrue(w.CanFire);
        }
    }

    public class StationTests
    {
        [Test]
        public void BinaryCodesMatchTheTaughtRule()
        {
            Assert.AreEqual("00011", BinaryStation.Bits('C'));
            Assert.AreEqual("10010", BinaryStation.Bits('R'));
            Assert.AreEqual("00001", BinaryStation.Bits('A'));
            Assert.AreEqual("11010", BinaryStation.Bits('Z'));
        }

        [Test]
        public void LogicGatesFollowTheirTruthTables()
        {
            Assert.IsTrue(LogicStation.Eval(LogicGate.AND, true, true));
            Assert.IsFalse(LogicStation.Eval(LogicGate.AND, true, false));
            Assert.IsTrue(LogicStation.Eval(LogicGate.XOR, true, false));
            Assert.IsFalse(LogicStation.Eval(LogicGate.XOR, true, true));
            Assert.IsFalse(LogicStation.Eval(LogicGate.NAND, true, true));
            Assert.IsTrue(LogicStation.Eval(LogicGate.OR, false, true));
        }

        [Test]
        public void PhishingNeedsExactlyTheEvidence()
        {
            var p = new PhishingStation();
            p.SetRounds(1);
            for (int i = 0; i < p.Items.Length; i++) p.Toggle(i); // everything marked
            Assert.IsFalse(p.Submit());
            StringAssert.Contains("ordinary", p.Feedback);
        }

        [Test]
        public void HintsAreCounted()
        {
            var s = new BinaryStation();
            s.SetRounds(1);
            s.NextHint(); s.NextHint();
            Assert.AreEqual(2, s.HintsUsed);
        }
    }

    public class ArabicTests
    {
        [Test]
        public void LettersTakeTheirContextualForms()
        {
            // "سلم": seen initial, lam medial, meem final
            Assert.AreEqual("ﺳﻠﻢ", ArabicShaper.Shape("سلم"));
        }

        [Test]
        public void LamAlefBecomesALigature()
        {
            Assert.AreEqual("ﻻ", ArabicShaper.Shape("لا"));
            Assert.AreEqual("ﻟﻼ", ArabicShaper.Shape("للا").Substring(0, 2)); // lam, then final lam-alef
        }

        [Test]
        public void NonJoiningLettersBreakTheConnection()
        {
            // "دب": dal isolated (does not join forward), beh isolated
            Assert.AreEqual("ﺩﺏ", ArabicShaper.Shape("دب"));
        }

        [Test]
        public void LatinWordsKeepTheirOrderInsideArabic()
        {
            string visual = ArabicShaper.Visual("مرحبا VR 2");
            StringAssert.Contains("VR", visual);
            StringAssert.Contains("2", visual);
            Assert.IsTrue(visual.StartsWith("VR 2"), "the English run keeps its own left-to-right order, left of the Arabic word");
        }

        [Test]
        public void NumberRangesInArabicReadRightToLeftLikeTheStandard()
        {
            // "6–10 minutes": per the Unicode bidirectional algorithm the dash between two numbers in Arabic
            // follows the paragraph, so 6 sits on the right and the range displays as 10–6
            string visual = ArabicShaper.Visual("\u062F\u0642\u064A\u0642\u0629 6\u201310");
            StringAssert.StartsWith("10\u20136", visual);
        }

        [Test]
        public void EnglishPassesThroughUntouched()
        {
            Assert.AreEqual("Hello (world)", ArabicShaper.Visual("Hello (world)"));
        }

        [Test]
        public void EveryMenuStringHasArabic()
        {
            CollectionAssert.IsEmpty(Loc.Missing());
            Assert.IsNull(GameCatalog.Validate());
        }
    }

    public class PartnerTests
    {
        [Test]
        public void TheVaultOpensWithTheCodebook()
        {
            var v = new PartnerVault(42);
            var code = v.ExpectedCode();
            for (int i = 0; i < 4; i++) v.TurnDial(i, code[i]);
            Assert.IsTrue(v.SubmitCode());
            Assert.IsTrue(v.Unplug(Codebook.CableToCut(v.Cables)));
            var want = Codebook.StationSwitches[v.Station];
            for (int i = 0; i < 4; i++) if (want[i]) v.Flip(i);
            Assert.IsTrue(v.SubmitSwitches());
            Assert.IsTrue(v.Open);
        }

        [Test]
        public void ThreeStrikesRerollTheLockButNeverEndTheGame()
        {
            var v = new PartnerVault(7);
            var code = v.ExpectedCode();
            int wrong = (code[0] + 1) % 10;
            for (int k = 0; k < 3; k++) { v.TurnDial(0, wrong - v.Dial[0]); Assert.IsFalse(v.SubmitCode()); }
            Assert.AreEqual(1, v.Rerolls);
            Assert.AreEqual(0, v.Lock);
        }

        [Test]
        public void CableRulesInOrder()
        {
            Assert.AreEqual(1, Codebook.CableToCut(new[] { 1, 2, 3, 4 }));     // no red: second
            Assert.AreEqual(3, Codebook.CableToCut(new[] { 0, 1, 2, 3 }));     // last is white: last
            Assert.AreEqual(3, Codebook.CableToCut(new[] { 0, 1, 2, 1, 4 }));  // two blues: last blue
            Assert.AreEqual(0, Codebook.CableToCut(new[] { 0, 2, 4, 1 }));     // otherwise: first
        }
    }

    public class ReactorTests
    {
        [Test]
        public void TheInheritedProgramFaults()
        {
            var m = new ReactorMission();
            Assert.IsFalse(m.Run());
            StringAssert.Contains("closed valve", m.Trace[m.Trace.Count - 1].Text);
        }

        [Test]
        public void SequenceLoopAndConditionStartTheReactor()
        {
            var m = new ReactorMission();
            var want = new[] { ReactorBlock.OpenValve, ReactorBlock.PumpCoolant, ReactorBlock.RepeatInsertRod, ReactorBlock.IfHotVent, ReactorBlock.StartReactor };
            for (int s = 0; s < ReactorMission.Slots; s++) { int guard = 0; while (m.Program[s] != want[s] && guard++ < 10) m.Cycle(s); }
            Assert.IsTrue(m.Run());
            Assert.IsTrue(m.Completed);
            Assert.AreEqual(3, m.Trace[m.Trace.Count - 1].Rods);
        }

        [Test]
        public void SkippingTheConditionOverheats()
        {
            var m = new ReactorMission();
            var want = new[] { ReactorBlock.OpenValve, ReactorBlock.PumpCoolant, ReactorBlock.RepeatInsertRod, ReactorBlock.StartReactor, ReactorBlock.Empty };
            for (int s = 0; s < ReactorMission.Slots; s++) { int guard = 0; while (m.Program[s] != want[s] && guard++ < 10) m.Cycle(s); }
            Assert.IsFalse(m.Run());
            StringAssert.Contains("too hot", m.Trace[m.Trace.Count - 1].Text);
        }
    }
}

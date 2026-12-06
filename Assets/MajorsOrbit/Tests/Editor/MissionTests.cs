using NUnit.Framework;

namespace CIS.MajorsOrbit.Tests
{
    public class NetMissionTests
    {
        [Test]
        public void TwoComputersNeedASwitch()
        {
            var m = new NetMission(1);
            Assert.IsFalse(m.Check().Success, "no cables yet");
            Assert.IsNull(m.Connect("PC-A:ETH0", "PC-B:ETH0"));
            Assert.IsTrue(m.Check().Success, "a direct cable does carry traffic");
            Assert.IsFalse(m.Completed, "but the mission asks for a switch");
            Assert.IsNotNull(m.Note);

            m.Disconnect("PC-A:ETH0");
            Assert.IsNull(m.Place("S1", NetDeviceKind.Switch));
            Assert.IsNull(m.Connect("PC-A:ETH0", "SW1:P1"));
            Assert.IsNull(m.Connect("PC-B:ETH0", "SW1:P4"));
            Assert.IsTrue(m.Check().Success);
            Assert.IsTrue(m.Completed);
        }

        [Test]
        public void ARouterBetweenTwoComputersOnOneNetworkDoesNotWork()
        {
            var m = new NetMission(1);
            m.Place("S1", NetDeviceKind.Router);
            Assert.IsNull(m.Connect("PC-A:ETH0", "R2:G0/0/0"));
            Assert.IsNull(m.Connect("PC-B:ETH0", "R2:G0/0/1"));
            Assert.IsFalse(m.Check().Success);
            Assert.IsFalse(m.Completed);
            Assert.IsTrue(m.Empty("S1"));
            Assert.IsNull(m.Sim.Device("R2"));
            Assert.AreEqual(0, m.Sim.Links.Count, "removing a device removes its cables");
        }

        [Test]
        public void TwoNetworksNeedTheRouterCable()
        {
            var m = new NetMission(2);
            Assert.IsFalse(m.Check().Success);
            Assert.IsNull(m.Connect(NetworkScenario.RouterPort, NetworkScenario.SwitchPort));
            Assert.IsTrue(m.Check().Success);
            Assert.IsTrue(m.Completed);
        }

        [Test]
        public void EachFaultIsFoundAndRepaired()
        {
            var m = new NetMission(3);

            // fault 1: wrong gateway on PC-A
            var r = m.Check();
            Assert.IsFalse(r.Success);
            Assert.AreEqual("PC-A", r.FailDevice);
            m.Cycle(m.Settings[0]);
            Assert.IsFalse(m.Check().Success, "the other wrong value does not help");
            m.Cycle(m.Settings[0]);
            Assert.AreEqual("192.0.2.1", m.Settings[0].Value);
            Assert.IsTrue(m.Check().Success);
            Assert.IsTrue(m.Completed);

            // fault 2: the server has an address on no known network
            m.Reset();
            Assert.IsFalse(m.Completed);
            r = m.Check();
            Assert.IsFalse(r.Success);
            Assert.AreEqual("R1", r.FailDevice);
            m.Cycle(m.Settings[1]);
            m.Cycle(m.Settings[1]);
            Assert.AreEqual("198.51.100.20", m.Settings[1].Value);
            Assert.IsTrue(m.Check().Success);

            // fault 3: the server's cable is unplugged
            m.Reset();
            Assert.IsFalse(m.Check().Success);
            Assert.IsNull(m.Connect("SRV:ETH0", "SW-B:P2"));
            Assert.IsTrue(m.Check().Success);
            Assert.IsTrue(m.Completed);
        }
    }

    public class CyberMissionTests
    {
        [Test]
        public void PhishingCompletesOnlyWhenEveryMessageIsJudgedCorrectly()
        {
            var m = new PhishingMission();
            for (int i = 0; i < PhishingMission.Inbox.Length; i++) m.Answer(i, true); // call everything phishing
            Assert.IsFalse(m.Completed);
            Assert.AreEqual(3, m.CorrectCount);
            for (int i = 0; i < PhishingMission.Inbox.Length; i++) Assert.IsTrue(m.Answer(i, PhishingMission.Inbox[i].Phishing));
            Assert.IsTrue(m.Completed);
            m.Reset();
            Assert.AreEqual(0, m.AnsweredCount);
            foreach (var msg in PhishingMission.Inbox) Assert.GreaterOrEqual(msg.Clues.Length, 3);
        }

        static readonly bool[,] Needed =
        {
            { true, false, false, false }, { true, false, true, false }, { true, true, false, false }, { false, false, true, true },
        };

        [Test]
        public void LeastPrivilegeIsTheOnlyPolicyThatPasses()
        {
            var m = new AccessMission();
            Assert.AreEqual(4, m.RunTest(), "allow-everything lets all four misuses through");
            Assert.IsFalse(m.Completed);

            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 4; c++)
                    if (m.Allowed(r, c) != Needed[r, c]) m.Toggle(r, c);
            Assert.AreEqual(0, m.RunTest());
            Assert.IsTrue(m.Completed);

            m.Toggle(0, 0); // a student can no longer open course materials
            Assert.AreEqual(1, m.RunTest());
            Assert.IsFalse(m.Issues[0].OverPrivileged);
            Assert.IsFalse(m.Completed);
        }

        [Test]
        public void ContainCleanRestore()
        {
            var m = new IncidentMission();
            int bad = -1;
            for (int i = 0; i < m.Hosts.Count; i++) if (m.Hosts[i].State == HostState.Infected) bad = i;
            Assert.GreaterOrEqual(bad, 0);
            m.Isolate(bad);
            m.Clean(bad);
            Assert.IsFalse(m.Completed, "still isolated");
            m.Reconnect(bad);
            Assert.IsTrue(m.Completed);
            Assert.AreEqual(0, m.Spread);
            Assert.AreEqual(0, m.UsersCutOff);
        }

        [Test]
        public void WrongOrderHasConsequences()
        {
            var m = new IncidentMission();
            int bad = -1;
            for (int i = 0; i < m.Hosts.Count; i++) if (m.Hosts[i].State == HostState.Infected) bad = i;
            int other = (bad + 3) % 6;
            m.Isolate(other);
            Assert.AreEqual(1, m.UsersCutOff);
            Assert.AreEqual(1, m.Spread, "the real problem kept running");
            m.Clean(bad);
            Assert.AreEqual(2, m.Spread, "cleaning while connected lets it reach a neighbour first");
            Assert.IsFalse(m.Completed);
            m.Reset();
            Assert.AreEqual(0, m.Spread);
            Assert.AreEqual(6, m.HealthyOnline + 1);
        }
    }

    public class AIMissionTests
    {
        [Test]
        public void PatternRounds()
        {
            var m = new PatternMission();
            for (int round = 0; round < m.Rounds; round++)
            {
                Assert.AreEqual(round, m.Round);
                Assert.IsFalse(m.RoundAnswered);
                m.NextRound();
                Assert.AreEqual(round, m.Round, "cannot skip a round without predicting");
                string feedback = m.Predict(m.Exercise.Current.Label);
                Assert.IsNotEmpty(feedback);
                m.NextRound();
            }
            Assert.IsTrue(m.Completed);
            Assert.AreEqual(4, m.Agreed);
        }

        [Test]
        public void TheModelLearnsTheLearnersLabels()
        {
            var m = new TrainMission();
            Assert.IsNull(m.Train(), "nothing is trained until every email has a label");
            for (int i = 0; i < m.Samples.Count; i++) m.SetLabel(i, 1 - m.Samples[i].Label);
            Assert.AreEqual(1, m.Train().Correct, "wrong labels give a wrong model");
            Assert.IsFalse(m.Completed);
            Assert.AreEqual(12, m.LabelsDifferent);

            for (int i = 0; i < m.Samples.Count; i++) m.SetLabel(i, m.Samples[i].Label);
            Assert.IsNull(m.Report, "changing a label discards the trained model");
            Assert.AreEqual(7, m.Train().Correct);
            Assert.IsTrue(m.Completed);
        }

        [Test]
        public void DataRepairsAreMeasuredNotStaged()
        {
            var m = new QualityMission();
            Assert.AreEqual(6, m.Baseline);
            Assert.AreEqual(6, m.Compare());
            Assert.IsFalse(m.Completed, "nothing was changed");

            for (int i = 0; i < m.Rows.Count; i++) if (m.Rows[i].Missing) m.FillMissing(i);
            Assert.AreEqual(6, m.Compare(), "filling the missing values does not move this score");
            Assert.IsFalse(m.Completed);

            for (int i = 0; i < m.Rows.Count; i++) if (m.Rows[i].Defect == RowDefect.WrongLabel) m.FlipLabel(i);
            Assert.AreEqual(7, m.Compare());
            Assert.IsTrue(m.Completed);

            m.Reset();
            m.CollectMore();
            Assert.AreEqual(18, m.Rows.Count);
            Assert.AreEqual(7, m.Compare());
            Assert.IsTrue(m.Completed);
        }
    }

    public class SoftwareMissionTests
    {
        static void BuildFeature(FeatureMission f)
        {
            f.CycleWhen(); f.CycleWhen();   // -> a card is scanned
            f.CycleIf();                    // -> the card is valid
            f.CycleThen();                  // -> open the door
            f.CycleElse(); f.CycleElse();   // -> show "Access denied"
        }

        [Test]
        public void FeatureMustMatchTheRequirement()
        {
            var project = new DoorProject();
            var f = new FeatureMission(project);
            Assert.IsFalse(f.Run());
            BuildFeature(f);
            Assert.AreEqual(DoorTrigger.CardScanned, project.Program.When);
            Assert.AreEqual(DoorAction.ShowDenied, project.Program.Else);
            Assert.IsTrue(f.Run());
            Assert.IsTrue(f.Completed);
        }

        [Test]
        public void TheBugIsReproducedThenFixed()
        {
            var project = new DoorProject();
            var b = new BugMission(project);
            Assert.IsFalse(b.Run());
            Assert.IsFalse(b.Results[0].Pass, "valid card at 8:00 is refused");
            Assert.IsTrue(b.Results[1].Pass);
            b.CycleLow();                   // > becomes >=
            Assert.IsTrue(b.Run());
            Assert.AreEqual(Compare.GreaterOrEqual, project.Program.Low, "the fix reaches the shared program");
            b.CycleHigh();                  // < becomes <= : now 17:00 is wrongly opened
            Assert.IsFalse(b.Run());
        }

        [Test]
        public void ReleaseIsRefusedUntilEveryTestPasses()
        {
            var project = new DoorProject();
            var f = new FeatureMission(project);
            var b = new BugMission(project);
            var r = new ReleaseMission(project);
            Assert.IsNotNull(r.Release(), "untested");
            Assert.Less(r.RunTests(), 6);
            Assert.IsNotNull(r.Release());
            Assert.IsFalse(r.Completed);

            BuildFeature(f);
            Assert.AreEqual(5, r.RunTests(), "only the 8:00 boundary still fails");
            b.CycleLow();
            Assert.IsTrue(b.Run());
            Assert.AreEqual(6, r.RunTests());
            Assert.IsNull(r.Release());
            Assert.IsTrue(r.Completed);
            r.Invalidate();
            Assert.IsFalse(r.Completed);
        }
    }

    public class OrgMissionTests
    {
        [Test]
        public void WorkflowFindsMissingAndMisorderedSteps()
        {
            var m = new WorkflowMission();
            Assert.IsFalse(m.Run());
            Assert.GreaterOrEqual(m.Problems.Count, 3);
            for (int i = 0; i < 3; i++) m.Cycle(1);   // hand over -> supervisor approves
            for (int i = 0; i < 4; i++) m.Cycle(3);   // record -> hand over
            Assert.AreEqual(FlowStep.Approve, m.Order[1]);
            Assert.AreEqual(FlowStep.HandOver, m.Order[3]);
            Assert.IsTrue(m.Run());

            // checking the shelf before asking the supervisor is also a workable order
            m.Cycle(1);                                // approve -> check the shelf
            for (int i = 0; i < 4; i++) m.Cycle(2);    // check the shelf -> approve
            Assert.IsTrue(m.Run());
        }

        [Test]
        public void RecordsAreRepairedAndEveryCountFollows()
        {
            var centre = new LoanCentre();
            var m = new RecordsMission(centre);
            Assert.IsFalse(m.Check());
            Assert.AreEqual(3, centre.OnLoan("CAM"));
            m.CycleItem(4);                            // L5: CAN -> CAM
            Assert.AreEqual(-1, centre.Available("CAM"), "four cameras out, three owned: the duplicate shows itself");
            m.CycleUser(6);                            // L7: U9 -> U1
            m.ToggleRemoved(3);                        // L4 is L3 typed twice
            Assert.IsTrue(m.Check());
            Assert.AreEqual(0, centre.Available("CAM"));
            Assert.AreEqual(0, centre.Problems);

            m.ToggleRemoved(3);
            m.ToggleRemoved(2);                        // removing the real loan instead of the duplicate
            Assert.IsFalse(m.Check());
        }

        [Test]
        public void TheRightReportLeadsToTheRightPurchase()
        {
            var centre = new LoanCentre();
            var m = new DecisionMission(centre);
            Assert.AreEqual("CAM", centre.MostRefused());
            Assert.AreEqual(12, centre.Refused("CAM"));
            Assert.AreEqual(39f, m.Value(1, "LAP"));
            Assert.IsFalse(m.Choose("LAP"), "most borrowed is not most needed");
            Assert.IsFalse(m.Completed);
            Assert.IsTrue(m.Choose("CAM"));
            Assert.IsTrue(m.Completed);
            Assert.AreEqual(centre.Requested("CAM"), centre.Fulfilled("CAM") + centre.Refused("CAM"));
        }
    }
}

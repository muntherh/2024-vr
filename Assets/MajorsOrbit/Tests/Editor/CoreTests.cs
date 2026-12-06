using System.Collections.Generic;
using NUnit.Framework;

namespace CIS.MajorsOrbit.Tests
{
    public class CipherTests
    {
        [TestCase("MEET AT THE NORTH GATE AT NOON", 3, "PHHW DW WKH QRUWK JDWH DW QRRQ")]
        [TestCase("THE BACKUP SERVER IS SAFE", 7, "AOL IHJRBW ZLYCLY PZ ZHML")]
        [TestCase("NEVER SHARE YOUR ONE TIME CODE", 19, "GXOXK LATKX RHNK HGX MBFX VHWX")]
        [TestCase("Hello, World!", 5, "Mjqqt, Btwqi!")]
        [TestCase("xyz ABC", 3, "abc DEF")]
        public void KnownVectors(string plain, int key, string cipher)
        {
            Assert.AreEqual(cipher, ShiftCipher.Encrypt(plain, key));
            Assert.AreEqual(plain, ShiftCipher.Decrypt(cipher, key));
        }

        [Test]
        public void RoundTripForEveryKey()
        {
            const string text = "The quick brown fox jumps over the lazy dog 123 !?";
            for (int key = -30; key <= 60; key++)
                Assert.AreEqual(text, ShiftCipher.Decrypt(ShiftCipher.Encrypt(text, key), key), "key " + key);
        }

        [Test]
        public void KeysWrapAround()
        {
            Assert.AreEqual(ShiftCipher.Encrypt("ABC", 1), ShiftCipher.Encrypt("ABC", 27));
            Assert.AreEqual(ShiftCipher.Encrypt("ABC", 25), ShiftCipher.Encrypt("ABC", -1));
            Assert.AreEqual("ABC", ShiftCipher.Encrypt("ABC", 26));
            Assert.AreEqual(string.Empty, ShiftCipher.Encrypt(null, 4));
        }

        [Test]
        public void MostCommonLetter()
        {
            Assert.AreEqual('W', ShiftCipher.MostCommonLetter("PHHW DW WKH QRUWK JDWH DW QRRQ"));
            Assert.AreEqual('\0', ShiftCipher.MostCommonLetter("123 !?"));
            Assert.AreEqual(3, ShiftCipher.KeyFor('T', 'W'));
        }

        [Test]
        public void ExerciseOnlyAcceptsTheRealKey()
        {
            var ex = CipherExercise.CreateDefault();
            Assert.AreEqual("PHHW DW WKH QRUWK JDWH DW QRRQ", ex.Ciphertext);
            for (int key = 0; key < 26; key++)
            {
                ex.SetKey(key);
                Assert.AreEqual(key == 3, ex.Check(), "key " + key);
            }
            Assert.AreEqual(26, ex.Attempts);
            Assert.IsTrue(ex.CurrentSolved);
            Assert.AreEqual(1, ex.SolvedCount);
        }

        [Test]
        public void EveryMissionCanBeSolvedAndReset()
        {
            var ex = CipherExercise.CreateDefault();
            for (int i = 0; i < ex.Count; i++)
            {
                Assert.IsTrue(ex.GoTo(i));
                Assert.AreNotEqual(ex.Current.Plaintext, ex.Output, "key 0 must not already be the answer");
                ex.SetKey(ex.Current.Key);
                Assert.IsTrue(ex.Check());
            }
            Assert.IsTrue(ex.AllSolved);
            ex.Reset();
            Assert.AreEqual(0, ex.SolvedCount);
            Assert.AreEqual(0, ex.Index);
            Assert.AreEqual(0, ex.Key);
        }

        [Test]
        public void FrequencyHintNamesTheRealKey()
        {
            var ex = CipherExercise.CreateDefault();
            for (int i = 0; i < ex.Count; i++)
            {
                ex.GoTo(i);
                StringAssert.Contains("the key is " + ex.Current.Key, ex.HintAt(1), ex.Current.Title);
            }
        }
    }

    public class ConsoleTests
    {
        static ConsoleInterpreter New() { return new ConsoleInterpreter(CipherExercise.CreateDefault()); }

        [Test]
        public void SolvesWithCommands()
        {
            var c = New();
            Assert.IsFalse(c.Run("check").Solved);
            StringAssert.Contains("MEET AT THE NORTH GATE AT NOON", c.Run("key 3").Lines[0]);
            Assert.IsTrue(c.Run("CHECK").Solved);
            c.Run("next");
            Assert.AreEqual(1, c.Exercise.Index);
            Assert.AreEqual(0, c.Exercise.Key);
        }

        [Test]
        public void EncryptsAndDecryptsFreeText()
        {
            var c = New();
            Assert.AreEqual("Mjqqt, Btwqi!", c.Run("encrypt 5 Hello, World!").Lines[0]);
            Assert.AreEqual("Hello, World!", c.Run("decrypt 5 Mjqqt, Btwqi!").Lines[0]);
        }

        [TestCase("key")]
        [TestCase("key 26")]
        [TestCase("key -1")]
        [TestCase("key abc")]
        [TestCase("key 3.5")]
        [TestCase("encrypt 4")]
        [TestCase("encrypt hello")]
        [TestCase("sudo rm -rf /")]
        [TestCase("format c:")]
        public void RejectsBadInput(string input)
        {
            var c = New();
            var reply = c.Run(input);
            Assert.IsFalse(reply.Understood);
            Assert.IsFalse(reply.Exit);
            Assert.Greater(reply.Lines.Count, 0);
            Assert.AreEqual(0, c.Exercise.Key);
        }

        [Test]
        public void EmptyLongAndExit()
        {
            var c = New();
            Assert.AreEqual(0, c.Run("   ").Lines.Count);
            Assert.AreEqual(0, c.Run(null).Lines.Count);
            Assert.IsFalse(c.Run(new string('x', 500)).Understood);
            Assert.IsTrue(c.Run("exit").Exit);
            Assert.Greater(c.Run("help").Lines.Count, 5);
        }
    }

    public class SelectionTests
    {
        [Test]
        public void WrapsAndReportsOnlyRealChanges()
        {
            var s = new OrbitSelection(5);
            int events = 0;
            s.Changed += i => events++;
            Assert.IsFalse(s.Select(0));
            Assert.IsFalse(s.Select(9));
            Assert.IsTrue(s.Previous());
            Assert.AreEqual(4, s.Index);
            Assert.IsTrue(s.Next());
            Assert.AreEqual(0, s.Index);
            Assert.IsTrue(s.Select(3));
            Assert.IsFalse(s.Select(3));
            Assert.AreEqual(3, events);
            Assert.AreEqual(2, s.Left);
            Assert.AreEqual(4, s.Right);
        }

        [Test]
        public void OffsetsAreSignedDistances()
        {
            var s = new OrbitSelection(5, 1);
            Assert.AreEqual(0, s.Offset(1));
            Assert.AreEqual(1, s.Offset(2));
            Assert.AreEqual(2, s.Offset(3));
            Assert.AreEqual(-2, s.Offset(4));
            Assert.AreEqual(-1, s.Offset(0));
        }

        [Test]
        public void CatalogIsSound()
        {
            Assert.IsNull(MajorCatalog.Validate());
            Assert.AreEqual(0, MajorCatalog.IndexOf(MajorCatalog.InformationSystems));
            Assert.AreEqual(-1, MajorCatalog.IndexOf("nope"));
        }
    }

    public class TravelTests
    {
        [Test]
        public void HappyPathAndReturn()
        {
            var t = new TravelMachine();
            int token = t.BeginPreview("network-computing");
            Assert.AreEqual(TravelState.PreviewPreparing, t.State);
            Assert.AreEqual(-1, t.BeginTravel(), "cannot travel before the preview is ready");
            Assert.IsTrue(t.PreviewReady(token));
            Assert.AreEqual(token, t.BeginTravel());
            Assert.AreEqual(-1, t.BeginTravel(), "a second press must not start a second journey");
            Assert.IsTrue(t.Arriving(token));
            Assert.IsTrue(t.Arrived(token));
            Assert.AreEqual(TravelState.InWorld, t.State);
            int back = t.BeginReturn();
            Assert.AreNotEqual(token, back);
            Assert.IsFalse(t.Returned(token), "old token");
            Assert.IsTrue(t.Returned(back));
            Assert.AreEqual(TravelState.OrbitIdle, t.State);
        }

        [Test]
        public void LatestPreviewWinsAndStaleCallbacksAreIgnored()
        {
            var t = new TravelMachine();
            int first = t.BeginPreview("network-computing");
            int second = t.BeginPreview("cyber-information-security");
            Assert.IsFalse(t.PreviewReady(first));
            Assert.AreEqual(TravelState.PreviewPreparing, t.State);
            Assert.IsTrue(t.PreviewReady(second));
            Assert.AreEqual("cyber-information-security", t.Target);
            Assert.IsTrue(t.Cancel());
            Assert.IsFalse(t.Fail(second, "late"), "cancelled token");
            Assert.AreEqual(TravelState.OrbitIdle, t.State);
        }

        [Test]
        public void FailureCanBeRetriedOrCancelled()
        {
            var t = new TravelMachine();
            int token = t.BeginPreview("network-computing");
            Assert.IsTrue(t.Fail(token, "missing scene"));
            Assert.AreEqual("missing scene", t.Error);
            int retry = t.BeginPreview("network-computing");
            Assert.Greater(retry, token);
            Assert.IsNull(t.Error);
            Assert.IsTrue(t.Cancel());
        }
    }

    public class NetworkTests
    {
        [Test]
        public void StarterTopologyFailsUntilTheMissingCableIsPlugged()
        {
            var sim = NetworkScenario.Create();
            var before = sim.Ping(NetworkScenario.Source, NetworkScenario.Target);
            Assert.IsFalse(before.Success);
            Assert.IsFalse(before.RequestDelivered);
            Assert.AreEqual("R1", before.FailDevice);
            StringAssert.Contains("no cable", before.Explanation);

            Assert.IsNull(sim.Connect(NetworkScenario.RouterPort, NetworkScenario.SwitchPort));
            var after = sim.Ping(NetworkScenario.Source, NetworkScenario.Target);
            Assert.IsTrue(after.Success, after.Explanation);
            CollectionAssert.AreEqual(new List<string>
            {
                "PC-A:ETH0", "SW-A:P1", "SW-A:P4", "R1:G0/0/0", "R1:G0/0/1", "SW-B:P1", "SW-B:P2", "SRV:ETH0",
            }, after.ForwardPath);
            Assert.AreEqual("SRV:ETH0", after.ReturnPath[0]);
            Assert.AreEqual("PC-A:ETH0", after.ReturnPath[after.ReturnPath.Count - 1]);

            Assert.IsTrue(sim.Disconnect(NetworkScenario.RouterPort));
            Assert.IsFalse(sim.Ping(NetworkScenario.Source, NetworkScenario.Target).Success);
        }

        [Test]
        public void AnyFreePortOnSwitchBWorks()
        {
            var sim = NetworkScenario.Create();
            Assert.IsNull(sim.Connect("SW-B:P4", NetworkScenario.RouterPort));
            Assert.IsTrue(NetworkScenario.IsSolved(sim));
        }

        [Test]
        public void WrongCableGivesAUsefulReason()
        {
            var sim = NetworkScenario.Create();
            Assert.IsNull(sim.Connect(NetworkScenario.RouterPort, "SW-A:P2"));
            var r = sim.Ping(NetworkScenario.Source, NetworkScenario.Target);
            Assert.IsFalse(r.Success);
            Assert.AreEqual("R1", r.FailDevice);
            StringAssert.Contains("not on that cable segment", r.Explanation);
        }

        [Test]
        public void HostNeedsItsGateway()
        {
            var sim = NetworkScenario.Create();
            sim.Connect(NetworkScenario.RouterPort, NetworkScenario.SwitchPort);
            sim.Disconnect("SW-A:P4");
            var r = sim.Ping(NetworkScenario.Source, NetworkScenario.Target);
            Assert.IsFalse(r.Success);
            Assert.AreEqual("PC-A", r.FailDevice);
            StringAssert.Contains("gateway", r.Explanation);
        }

        [Test]
        public void SameNetworkNeedsNoRouter()
        {
            var sim = NetworkScenario.Create();
            var r = sim.Ping("PC-B", "SRV");
            Assert.IsTrue(r.Success, r.Explanation);
            CollectionAssert.AreEqual(new List<string> { "PC-B:ETH0", "SW-B:P3", "SW-B:P2", "SRV:ETH0" }, r.ForwardPath);
        }

        [Test]
        public void CablingRules()
        {
            var sim = NetworkScenario.Create();
            Assert.IsNotNull(sim.Connect("R1:G0/0/1", "R1:G0/0/0"), "same device");
            Assert.IsNotNull(sim.Connect("R1:G0/0/1", "R1:G0/0/1"), "same port");
            Assert.IsNotNull(sim.Connect("R1:G0/0/1", "SW-A:P1"), "port in use");
            Assert.IsNotNull(sim.Connect("R1:G0/0/1", "NOPE:X"), "unknown port");
            Assert.IsFalse(sim.Disconnect("SW-B:P1"), "nothing to unplug");
            Assert.AreEqual(4, sim.Links.Count);
            Assert.IsFalse(sim.Ping("PC-A", "NOPE").Success);
        }

        [Test]
        public void Addresses()
        {
            uint ip;
            Assert.IsTrue(NetworkSim.TryParseIp("192.0.2.10", out ip));
            Assert.AreEqual("192.0.2.10", NetworkSim.FormatIp(ip));
            Assert.IsFalse(NetworkSim.TryParseIp("192.0.2", out ip));
            Assert.IsFalse(NetworkSim.TryParseIp("192.0.2.300", out ip));
            Assert.AreEqual(0xFFFFFF00u, NetworkSim.Mask(24));
            Assert.AreEqual(0u, NetworkSim.Mask(0));
        }
    }
}

namespace CIS.MajorsOrbit.Tests
{
    public class PatternTests
    {
        [Test]
        public void TestAccuracyDependsOnK()
        {
            var ex = new PatternExercise();
            Assert.IsTrue(ex.SetK(1));
            Assert.AreEqual(7, ex.RunTest().Correct);
            Assert.IsTrue(ex.SetK(3));
            Assert.AreEqual(6, ex.Report.Correct, "changing k re-runs the test");
            Assert.IsTrue(ex.SetK(5));
            Assert.AreEqual(6, ex.Report.Correct);
            Assert.AreEqual(8, ex.Report.Total);
            Assert.IsFalse(ex.Report.Right[5], "\"You are selected for a reward\" is missed");
        }

        [Test]
        public void BorderlineEmailFlipsWithK()
        {
            var ex = new PatternExercise();
            Assert.IsTrue(ex.UseExample(3));
            ex.SetK(1);
            Assert.AreEqual(0, ex.Current.Label);
            ex.SetK(3);
            var p = ex.Current;
            Assert.AreEqual(1, p.Label);
            Assert.AreEqual(2, p.Votes[1]);
            Assert.AreEqual(1, p.Votes[0]);
            CollectionAssert.AreEqual(new[] { 12, 23, 21 }, p.Neighbours.ConvertAll(n => n.Index));
            StringAssert.Contains("2 are spam and 1 is normal", ex.Explain(p));
        }

        [Test]
        public void ExamplesAndTieBreaks()
        {
            var ex = new PatternExercise();
            Assert.AreEqual(0, ex.Example);
            CollectionAssert.AreEqual(new[] { 0, 2, 3 }, ex.Current.Neighbours.ConvertAll(n => n.Index), "equal distances keep training order");
            ex.UseExample(2);
            Assert.AreEqual(1, ex.Current.Label);
            Assert.AreEqual(3, ex.Current.Votes[1]);
            ex.UseExample(1);
            Assert.AreEqual(0, ex.Current.Label);
        }

        [Test]
        public void PatternAreaChangesWithK()
        {
            var ex = new PatternExercise();
            ex.SetK(1); Assert.AreEqual(71, ex.SpamCells());
            ex.SetK(3); Assert.AreEqual(68, ex.SpamCells());
            ex.SetK(5); Assert.AreEqual(67, ex.SpamCells());
        }

        [Test]
        public void InputRules()
        {
            var ex = new PatternExercise();
            Assert.IsFalse(ex.SetK(2));
            Assert.IsFalse(ex.SetK(7));
            Assert.AreEqual(3, ex.K);
            ex.SetLinks(14); Assert.AreEqual(10, ex.Links);
            ex.SetCaps(-3); Assert.AreEqual(0, ex.Caps);
            Assert.AreEqual(-1, ex.Example);
            Assert.IsFalse(ex.UseExample(9));
            ex.RunTest();
            ex.Reset();
            Assert.IsNull(ex.Report);
            Assert.AreEqual(3, ex.K);
            Assert.AreEqual(0, ex.Example);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new KnnClassifier(PatternData.Training, 4));
        }
    }
}

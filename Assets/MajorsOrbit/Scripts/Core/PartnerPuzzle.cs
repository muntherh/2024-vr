using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// CIPHER PARTNERS — an asymmetric vault for two people in the same room. The headset player sees the vault (a
    /// symbol display, a status light, patch cables, a station code) but not the rules; the partner holds the printed
    /// codebook (the same tables as <see cref="Codebook"/>) but cannot see the vault. They talk to open three locks.
    /// Solo option: the codebook also appears inside the vault room. Wrong answers cost a "strike"; three strikes only
    /// re-roll the current lock, they never end the game.
    /// </summary>
    public static class Codebook
    {
        public static readonly string[] Symbols = { "TRIANGLE", "CIRCLE", "SQUARE", "DIAMOND", "PENTAGON", "HEXAGON" };
        public static readonly string[] Lights = { "GREEN", "AMBER", "BLUE" };

        /// <summary>Lock 1: digit for each symbol, by the colour of the status light (rows = light, columns = symbol).</summary>
        public static readonly int[,] SymbolDigits =
        {
            { 4, 7, 1, 9, 3, 6 },   // GREEN
            { 8, 2, 5, 0, 6, 1 },   // AMBER
            { 3, 9, 7, 4, 2, 5 },   // BLUE
        };

        public static readonly string[] CableColours = { "RED", "BLUE", "YELLOW", "WHITE", "BLACK" };

        public static readonly string[] CableRules =
        {
            "1. If there is no RED cable, unplug the SECOND cable.",
            "2. Otherwise, if the LAST cable is WHITE, unplug the LAST cable.",
            "3. Otherwise, if there is more than one BLUE cable, unplug the LAST BLUE cable.",
            "4. Otherwise, unplug the FIRST cable.",
        };

        /// <summary>Lock 2: which cable to unplug (0-based), following <see cref="CableRules"/> in order.</summary>
        public static int CableToCut(int[] cables)
        {
            bool red = false;
            int blues = 0, lastBlue = -1;
            for (int i = 0; i < cables.Length; i++)
            {
                if (cables[i] == 0) red = true;
                if (cables[i] == 1) { blues++; lastBlue = i; }
            }
            if (!red) return 1;
            if (cables[cables.Length - 1] == 3) return cables.Length - 1;
            if (blues > 1) return lastBlue;
            return 0;
        }

        /// <summary>Lock 3: switch pattern (4 switches, true = up) for each station code.</summary>
        public static readonly Dictionary<string, bool[]> StationSwitches = new Dictionary<string, bool[]>
        {
            { "KAV", new[] { true, false, true, true } },
            { "MIR", new[] { false, true, true, false } },
            { "SOL", new[] { true, true, false, false } },
            { "TEK", new[] { false, false, true, true } },
            { "ZED", new[] { true, false, false, true } },
            { "ORB", new[] { false, true, false, true } },
            { "NOX", new[] { true, true, true, false } },
            { "QUA", new[] { false, true, true, true } },
        };
    }

    public sealed class PartnerVault
    {
        public int Lock { get; private set; }       // 0..2, 3 = open
        public bool Open { get { return Lock >= 3; } }
        public int Strikes { get; private set; }
        public int TotalStrikes { get; private set; }
        public int Rerolls { get; private set; }
        public float Seconds;

        // lock 1
        public int[] ShownSymbols = new int[4];
        public int Light;
        public int[] Dial = new int[4];
        // lock 2
        public int[] Cables = new int[5];
        public int CableCount = 5;
        // lock 3
        public string Station;
        public bool[] Switches = new bool[4];

        System.Random _rng;

        public PartnerVault(int seed)
        {
            _rng = new System.Random(seed);
            Roll();
        }

        public int[] ExpectedCode()
        {
            var code = new int[4];
            for (int i = 0; i < 4; i++) code[i] = Codebook.SymbolDigits[Light, ShownSymbols[i]];
            return code;
        }

        /// <summary>New random values for the current lock (start, or after three strikes).</summary>
        void Roll()
        {
            Strikes = 0;
            if (Lock == 0)
            {
                Light = _rng.Next(3);
                for (int i = 0; i < 4; i++) ShownSymbols[i] = _rng.Next(6);
                for (int i = 0; i < 4; i++) Dial[i] = 0;
            }
            else if (Lock == 1)
            {
                CableCount = 4 + _rng.Next(2);
                Cables = new int[CableCount];
                for (int i = 0; i < CableCount; i++) Cables[i] = _rng.Next(5);
            }
            else if (Lock == 2)
            {
                var keys = new List<string>(Codebook.StationSwitches.Keys);
                Station = keys[_rng.Next(keys.Count)];
                for (int i = 0; i < 4; i++) Switches[i] = false;
            }
        }

        public void TurnDial(int i, int delta) { if (Lock == 0) Dial[i] = ((Dial[i] + delta) % 10 + 10) % 10; }
        public void Flip(int i) { if (Lock == 2) Switches[i] = !Switches[i]; }

        /// <summary>Lock 1: true when the dialled code is right.</summary>
        public bool SubmitCode()
        {
            if (Lock != 0) return false;
            var want = ExpectedCode();
            for (int i = 0; i < 4; i++) if (Dial[i] != want[i]) return Strike();
            Advance();
            return true;
        }

        /// <summary>Lock 2: unplug one cable.</summary>
        public bool Unplug(int index)
        {
            if (Lock != 1) return false;
            if (index != Codebook.CableToCut(Cables)) return Strike();
            Advance();
            return true;
        }

        /// <summary>Lock 3: true when the switches match the station's pattern.</summary>
        public bool SubmitSwitches()
        {
            if (Lock != 2) return false;
            var want = Codebook.StationSwitches[Station];
            for (int i = 0; i < 4; i++) if (Switches[i] != want[i]) return Strike();
            Advance();
            return true;
        }

        bool Strike()
        {
            Strikes++;
            TotalStrikes++;
            if (Strikes >= 3) { Rerolls++; Roll(); }
            return false;
        }

        void Advance()
        {
            Lock++;
            if (Lock < 3) Roll();
        }

        public void Restart(int seed)
        {
            _rng = new System.Random(seed);
            Lock = 0; TotalStrikes = 0; Rerolls = 0; Seconds = 0f;
            Roll();
        }
    }

    // ===================================================================================== debug reactor (SE)

    public enum ReactorBlock { Empty, OpenValve, PumpCoolant, RepeatInsertRod, IfHotVent, InsertRod, StartReactor }

    public sealed class ReactorStep
    {
        public int Slot;
        public string Text;
        public bool Error;
        public float Temperature;
        public int Rods;
        public bool Valve, Coolant, Running;
    }

    /// <summary>
    /// The start-up program for the studio's reactor, built from five blocks: sequence, a condition (IF hot → vent) and
    /// a loop (REPEAT 3 × insert rod). A constrained interpreter runs it step by step; nothing is compiled or executed
    /// from free text. The reactor starts only from a safe state; any fault stops the run with a reason.
    /// </summary>
    public sealed class ReactorMission : Mission
    {
        public const int Slots = 5;
        public const float StartTemperature = 92f, SafeTemperature = 80f;
        public readonly ReactorBlock[] Program = new ReactorBlock[Slots];
        public readonly List<ReactorStep> Trace = new List<ReactorStep>();
        public bool Ran { get; private set; }

        static readonly ReactorBlock[] Palette =
        {
            ReactorBlock.Empty, ReactorBlock.OpenValve, ReactorBlock.PumpCoolant, ReactorBlock.InsertRod,
            ReactorBlock.RepeatInsertRod, ReactorBlock.IfHotVent, ReactorBlock.StartReactor,
        };

        public ReactorMission() { OnReset(); }

        public override string Title { get { return "Debug the Reactor"; } }
        public override string Objective { get { return "Make the reactor start safely: valve open, coolant flowing, three control rods in, temperature under 80 °C, then start."; } }
        public override string Takeaway { get { return "Programs are sequences, conditions and loops. Running them step by step shows exactly where a fault happens."; } }
        protected override string[] Hints
        {
            get
            {
                return new[]
                {
                    "Run it and read the step where it stops: that line is where to look.",
                    "Coolant cannot be pumped through a closed valve, and the reactor needs three rods in. One block can insert all three.",
                    "Open valve, pump coolant, repeat 3 × insert rod, if hot → vent heat, start reactor.",
                };
            }
        }

        public static string Name(ReactorBlock b)
        {
            switch (b)
            {
                case ReactorBlock.OpenValve: return "Open coolant valve";
                case ReactorBlock.PumpCoolant: return "Pump coolant";
                case ReactorBlock.InsertRod: return "Insert 1 control rod";
                case ReactorBlock.RepeatInsertRod: return "REPEAT 3 ×  insert rod";
                case ReactorBlock.IfHotVent: return "IF temp > 80 °C  vent heat";
                case ReactorBlock.StartReactor: return "Start reactor";
                default: return "(empty)";
            }
        }

        public void Cycle(int slot)
        {
            int i = System.Array.IndexOf(Palette, Program[slot]);
            Program[slot] = Palette[(i + 1) % Palette.Length];
            Ran = false;
            Trace.Clear();
        }

        /// <summary>Runs the program. Returns true when the reactor started safely.</summary>
        public bool Run()
        {
            Attempts++;
            Ran = true;
            Trace.Clear();
            float temp = StartTemperature;
            int rods = 0;
            bool valve = false, coolant = false, running = false;
            for (int i = 0; i < Slots; i++)
            {
                var b = Program[i];
                if (b == ReactorBlock.Empty) continue;
                string text = null;
                bool error = false;
                switch (b)
                {
                    case ReactorBlock.OpenValve: valve = true; text = "Valve open."; break;
                    case ReactorBlock.PumpCoolant:
                        if (!valve) { error = true; text = "FAULT: pump started against a closed valve. Pressure alarm."; }
                        else { coolant = true; temp -= 6f; text = "Coolant flowing. Temperature " + temp + " °C."; }
                        break;
                    case ReactorBlock.InsertRod: rods++; text = "Rod " + rods + " inserted."; break;
                    case ReactorBlock.RepeatInsertRod:
                        for (int k = 0; k < 3; k++) { rods++; Trace.Add(Step(i, "Loop " + (k + 1) + " of 3: rod " + rods + " inserted.", false, temp, rods, valve, coolant, running)); }
                        continue;
                    case ReactorBlock.IfHotVent:
                        if (temp > SafeTemperature) { temp = 64f; text = "Condition true (" + StartTemperature + " is above 80): heat vented, now " + temp + " °C."; }
                        else text = "Condition false: temperature is already safe, nothing to vent.";
                        break;
                    case ReactorBlock.StartReactor:
                        if (!coolant) { error = true; text = "FAULT: started without coolant flowing."; }
                        else if (rods < 3) { error = true; text = "FAULT: only " + rods + " of 3 control rods in. Start blocked."; }
                        else if (rods > 3) { error = true; text = "FAULT: " + rods + " rods inserted; the reactor is choked and cannot start."; }
                        else if (temp > SafeTemperature) { error = true; text = "FAULT: core too hot to start (" + temp + " °C)."; }
                        else { running = true; text = "Reactor online. All checks passed."; }
                        break;
                }
                Trace.Add(Step(i, text, error, temp, rods, valve, coolant, running));
                if (error) return false;
                if (running) break;
            }
            if (!running)
            {
                Trace.Add(Step(Slots - 1, "The program ended but the reactor never started.", true, temp, rods, valve, coolant, false));
                return false;
            }
            Completed = true;
            return true;
        }

        static ReactorStep Step(int slot, string text, bool error, float temp, int rods, bool valve, bool coolant, bool running)
        {
            return new ReactorStep { Slot = slot, Text = text, Error = error, Temperature = temp, Rods = rods, Valve = valve, Coolant = coolant, Running = running };
        }

        protected override void OnReset()
        {
            // the broken program the learner inherits: wrong order, no loop
            Program[0] = ReactorBlock.PumpCoolant;
            Program[1] = ReactorBlock.OpenValve;
            Program[2] = ReactorBlock.InsertRod;
            Program[3] = ReactorBlock.StartReactor;
            Program[4] = ReactorBlock.Empty;
            Ran = false;
            Trace.Clear();
        }
    }
}

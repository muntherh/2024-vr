using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    public enum LabyrinthMode { Quick, Full }

    /// <summary>
    /// The flagship's progression. Each step can only follow the one before:
    /// Exploring (collect tokens, terminal) → Reveal (crate opens, weapon waits) → Returning (armed; encounters live)
    /// → Guardian (final fight in the hall) → Extracted (results). Combat cannot begin before the weapon is taken,
    /// the crate awards the weapon once, and skipping the reveal cannot skip the decoding.
    /// </summary>
    public enum LabPhase { Exploring, Reveal, Returning, Guardian, Extracted }

    public enum TokenState { Locked, Available, Carried, Socketed }

    public sealed class LetterToken
    {
        public int Id;
        public char Letter;
        public int Station;  // 0..5
        public int Round;    // 0 or 1
        public TokenState State;
    }

    public enum TerminalResult { Incomplete, Wrong, Correct }

    /// <summary>
    /// The decoding terminal: one blank word per fragment ("______ THE SYSTEM"). Tokens are placed into slots by id;
    /// the answer is judged by letters, so either of the two E tokens fits either E slot.
    /// </summary>
    public sealed class CipherTerminalLogic
    {
        public readonly string[] Words;
        public readonly string[] Endings;
        public readonly string[] Clues;
        readonly int[][] _slots;
        public int Attempts { get; private set; }
        public int WrongAttempts { get; private set; }
        public bool Solved { get; private set; }
        public int LastCorrectPlaces { get; private set; }

        public CipherTerminalLogic(LabyrinthMode mode)
        {
            if (mode == LabyrinthMode.Quick)
            {
                Words = new[] { "SECURE" };
                Endings = new[] { " THE SYSTEM" };
                Clues = new[] { "Protect the system. Arrange the six recovered letters to complete the instruction." };
            }
            else
            {
                Words = new[] { "SECURE", "VERIFY" };
                Endings = new[] { " THE SYSTEM", " THE DATA" };
                Clues = new[]
                {
                    "Line 1: protect the system.",
                    "Line 2: before trusting a file, check its fingerprint to ______ the data.",
                };
            }
            _slots = new int[Words.Length][];
            for (int w = 0; w < Words.Length; w++)
            {
                _slots[w] = new int[Words[w].Length];
                for (int i = 0; i < _slots[w].Length; i++) _slots[w][i] = -1;
            }
        }

        public int SlotCount(int word) { return _slots[word].Length; }
        public int TokenAt(int word, int slot) { return _slots[word][slot]; }
        public int TotalSlots { get { int n = 0; foreach (var s in _slots) n += s.Length; return n; } }

        public bool Contains(int tokenId)
        {
            foreach (var s in _slots) foreach (int t in s) if (t == tokenId) return true;
            return false;
        }

        /// <summary>Puts a token in a slot. A token already elsewhere moves; a token already in the slot goes back.</summary>
        public int Place(int word, int slot, int tokenId)
        {
            if (Solved) return -1;
            Remove(tokenId);
            int previous = _slots[word][slot];
            _slots[word][slot] = tokenId;
            return previous;
        }

        public bool Remove(int tokenId)
        {
            if (Solved) return false;
            foreach (var s in _slots)
                for (int i = 0; i < s.Length; i++)
                    if (s[i] == tokenId) { s[i] = -1; return true; }
            return false;
        }

        public int ClearSlot(int word, int slot)
        {
            if (Solved) return -1;
            int t = _slots[word][slot];
            _slots[word][slot] = -1;
            return t;
        }

        public void ClearAll()
        {
            if (Solved) return;
            foreach (var s in _slots) for (int i = 0; i < s.Length; i++) s[i] = -1;
        }

        public bool Full
        {
            get { foreach (var s in _slots) foreach (int t in s) if (t < 0) return false; return true; }
        }

        /// <summary>Judges the arrangement. An incomplete answer is never accepted.</summary>
        public TerminalResult Submit(System.Func<int, char> letterOf)
        {
            if (Solved) return TerminalResult.Correct;
            if (!Full) return TerminalResult.Incomplete;
            Attempts++;
            int right = 0, total = 0;
            for (int w = 0; w < Words.Length; w++)
                for (int i = 0; i < Words[w].Length; i++)
                {
                    total++;
                    if (letterOf(_slots[w][i]) == Words[w][i]) right++;
                }
            LastCorrectPlaces = right;
            if (right == total) { Solved = true; return TerminalResult.Correct; }
            WrongAttempts++;
            return TerminalResult.Wrong;
        }

        /// <summary>Graduated hints: more help after more wrong attempts.</summary>
        public string Hint()
        {
            if (WrongAttempts <= 0) return Clues[0];
            if (WrongAttempts == 1) return "The first word is an instruction: what do you do to a system you want to protect?";
            if (WrongAttempts == 2) return "The first word starts with S and ends with E.";
            return Words.Length == 1 ? "The answer is S-E-C-U-R-E." : "The words are S-E-C-U-R-E and V-E-R-I-F-Y.";
        }

        /// <summary>Restores a solved terminal from a checkpoint.</summary>
        public void MarkSolved() { Solved = true; }
    }

    // ================================================================================================ combat data

    public enum EnemyKind { GlitchScout, FirewallSentinel, SwarmDrone, CorruptionGuardian }

    /// <summary>Tuning for one enemy type. Times in seconds, speeds in metres per second.</summary>
    public sealed class EnemySpec
    {
        public EnemyKind Kind;
        public string Name, Description;
        public int Health;
        public float Speed, SenseRange, AttackRange, Windup, Cooldown;
        public int Damage;
        public bool Flies;

        public static EnemySpec For(EnemyKind kind, bool reduced)
        {
            EnemySpec s;
            switch (kind)
            {
                case EnemyKind.GlitchScout:
                    s = new EnemySpec { Name = "Glitch Scout", Description = "Small and quick. Two hits.", Health = 2, Speed = 2.4f, SenseRange = 12f, AttackRange = 1.6f, Windup = 0.7f, Cooldown = 1.6f, Damage = 10 };
                    break;
                case EnemyKind.FirewallSentinel:
                    s = new EnemySpec { Name = "Firewall Sentinel", Description = "Its shield blocks shots. Hit the core while the shield is down after it fires.", Health = 4, Speed = 1.1f, SenseRange = 14f, AttackRange = 9f, Windup = 1.3f, Cooldown = 2.6f, Damage = 14 };
                    break;
                case EnemyKind.SwarmDrone:
                    s = new EnemySpec { Name = "Swarm Drone", Description = "Flies along the corridors. It glows before it dives.", Health = 2, Speed = 2f, SenseRange = 12f, AttackRange = 5f, Windup = 1.1f, Cooldown = 2.4f, Damage = 10, Flies = true };
                    break;
                default:
                    s = new EnemySpec { Name = "Corruption Guardian", Description = "Destroy its three nodes, then its core. Step back when the ring glows.", Health = 10, Speed = 0.8f, SenseRange = 20f, AttackRange = 4f, Windup = 1.8f, Cooldown = 3.4f, Damage = 18 };
                    break;
            }
            s.Kind = kind;
            if (reduced)
            {
                s.Speed *= 0.75f;
                s.Windup *= 1.4f;
                s.Cooldown *= 1.3f;
                s.Damage = (s.Damage + 1) / 2;
            }
            return s;
        }
    }

    /// <summary>The energy pistol: fictional energy, not real weapon operation.</summary>
    public sealed class WeaponEnergy
    {
        public const float Max = 100f, ShotCost = 12f, RechargePerSecond = 30f, RechargeDelay = 0.45f, ShotInterval = 0.22f;
        public float Energy { get; private set; }
        float _sinceShot = 10f;

        public WeaponEnergy() { Energy = Max; }

        public bool CanFire { get { return Energy >= ShotCost && _sinceShot >= ShotInterval; } }

        public bool TryFire()
        {
            if (!CanFire) return false;
            Energy -= ShotCost;
            _sinceShot = 0f;
            return true;
        }

        public void Tick(float dt)
        {
            _sinceShot += dt;
            if (_sinceShot >= RechargeDelay) Energy = System.Math.Min(Max, Energy + RechargePerSecond * dt);
        }

        public void Refill() { Energy = Max; _sinceShot = 10f; }
    }

    public sealed class Spawn
    {
        public EnemyKind Kind;
        public int X, Y;
        public Spawn(EnemyKind kind, int x, int y) { Kind = kind; X = x; Y = y; }
    }

    /// <summary>An encounter on the way back: entering any trigger cell starts it once.</summary>
    public sealed class Wave
    {
        public string Id;
        public int[] TriggerCells; // packed as x * 16 + y
        public Spawn[] Spawns;
        public bool ReducedSkipsDrones;
    }

    public static class LabyrinthPlan
    {
        public static int Pack(int x, int y) { return x * 16 + y; }

        /// <summary>
        /// Encounters for the return journey. Spawn cells are dead ends or corners at least three cells (walking) from
        /// their triggers and out of the straight line of sight, so nothing appears beside the player.
        /// </summary>
        public static Wave[] Waves()
        {
            return new[]
            {
                new Wave { Id = "vault-exit", TriggerCells = new[] { Pack(6, 0), Pack(7, 0) },
                           Spawns = new[] { new Spawn(EnemyKind.GlitchScout, 8, 2), new Spawn(EnemyKind.GlitchScout, 8, 3) } },
                new Wave { Id = "relay-sentinel", TriggerCells = new[] { Pack(5, 2), Pack(6, 2) },
                           Spawns = new[] { new Spawn(EnemyKind.FirewallSentinel, 5, 4), new Spawn(EnemyKind.SwarmDrone, 3, 2) }, ReducedSkipsDrones = true },
                new Wave { Id = "east-run", TriggerCells = new[] { Pack(8, 3), Pack(7, 3) },
                           Spawns = new[] { new Spawn(EnemyKind.SwarmDrone, 8, 6), new Spawn(EnemyKind.GlitchScout, 7, 5) }, ReducedSkipsDrones = true },
                new Wave { Id = "gateway-swarm", TriggerCells = new[] { Pack(4, 5), Pack(4, 4) },
                           Spawns = new[] { new Spawn(EnemyKind.SwarmDrone, 2, 4), new Spawn(EnemyKind.GlitchScout, 3, 6), new Spawn(EnemyKind.SwarmDrone, 5, 5) }, ReducedSkipsDrones = true },
                new Wave { Id = "south-flank", TriggerCells = new[] { Pack(8, 6), Pack(8, 7) },
                           Spawns = new[] { new Spawn(EnemyKind.FirewallSentinel, 6, 8) } },
            };
        }
    }

    // ================================================================================================ progression

    public sealed class LabyrinthResults
    {
        public float Seconds;
        public int StationsSolvedFirstTry, StationRounds, HintsUsed, TerminalAttempts;
        public int TokensCollected, TokensTotal;
        public int EnemiesDefeated, Reboots, DamageTaken;
        public LabyrinthMode Mode;

        /// <summary>Share of challenge rounds solved at the first try (0..100).</summary>
        public int PuzzleAccuracy { get { return StationRounds == 0 ? 0 : (int)System.Math.Round(100.0 * StationsSolvedFirstTry / StationRounds); } }
    }

    /// <summary>Everything a checkpoint must bring back, by stable ids only.</summary>
    public sealed class LabCheckpoint
    {
        public LabPhase Phase;
        public int CellX, CellY;
        public TokenState[] Tokens;
        public int[] StationSolved, StationRound;
        public bool TerminalSolved, WeaponTaken;
        public List<string> ClearedWaves;
        public int Health;
    }

    public sealed class LabyrinthGame
    {
        public readonly LabyrinthMode Mode;
        public readonly MazeLayout Maze;
        public readonly StationChallenge[] Stations;
        public readonly List<LetterToken> Tokens = new List<LetterToken>();
        public readonly CipherTerminalLogic Terminal;
        public LabPhase Phase { get; private set; }
        public bool WeaponUnlocked { get; private set; }
        public bool WeaponTaken { get; private set; }
        public readonly HashSet<string> StartedWaves = new HashSet<string>();
        public readonly HashSet<string> ClearedWaves = new HashSet<string>();
        public bool GuardianDefeated { get; private set; }
        public bool Reduced;

        public const int MaxHealth = 100;
        public int Health { get; private set; }
        public float Seconds;
        public int EnemiesDefeated, Reboots, DamageTaken;
        LabCheckpoint _checkpoint;

        public LabyrinthGame(LabyrinthMode mode)
        {
            Mode = mode;
            Maze = MazeLayout.CreateDefault();
            Stations = new StationChallenge[]
            {
                new PhishingStation(), new AccessStation(), new BinaryStation(), new LogicStation(), new ResponseStation(), new IntegrityStation(),
            };
            int rounds = mode == LabyrinthMode.Full ? 2 : 1;
            foreach (var s in Stations) s.SetRounds(rounds);
            int id = 0;
            for (int r = 0; r < rounds; r++)
                for (int s = 0; s < Stations.Length; s++)
                    Tokens.Add(new LetterToken { Id = id++, Letter = Stations[s].Letter(r), Station = s, Round = r, State = TokenState.Locked });
            Terminal = new CipherTerminalLogic(mode);
            Health = MaxHealth;
            Phase = LabPhase.Exploring;
            SaveCheckpoint(Maze.Feature('A').X, Maze.Feature('A').Y);
        }

        public static char StationFeature(int station) { return (char)('1' + station); }

        public LetterToken Token(int id) { return id >= 0 && id < Tokens.Count ? Tokens[id] : null; }
        public char LetterOf(int id) { var t = Token(id); return t == null ? '?' : t.Letter; }

        public LetterToken TokenFor(int station, int round)
        {
            foreach (var t in Tokens) if (t.Station == station && t.Round == round) return t;
            return null;
        }

        public int Collected { get { int n = 0; foreach (var t in Tokens) if (t.State == TokenState.Carried || t.State == TokenState.Socketed) n++; return n; } }
        public bool AllCollected { get { return Collected == Tokens.Count; } }

        /// <summary>A station round was solved: its token appears at the station.</summary>
        public LetterToken ReleaseToken(int station)
        {
            var s = Stations[station];
            if (!s.RoundSolved) return null;
            var t = TokenFor(station, s.Round);
            if (t != null && t.State == TokenState.Locked) t.State = TokenState.Available;
            return t;
        }

        /// <summary>The player picks the token up. Then the station moves to its next round, if there is one.</summary>
        public bool Collect(int tokenId)
        {
            var t = Token(tokenId);
            if (t == null || t.State != TokenState.Available) return false;
            t.State = TokenState.Carried;
            Stations[t.Station].NextRound();
            return true;
        }

        public bool Socket(int word, int slot, int tokenId)
        {
            var t = Token(tokenId);
            if (Phase != LabPhase.Exploring || t == null || (t.State != TokenState.Carried && t.State != TokenState.Socketed)) return false;
            int previous = Terminal.Place(word, slot, tokenId);
            t.State = TokenState.Socketed;
            var p = Token(previous);
            if (p != null && p != t) p.State = TokenState.Carried;
            return true;
        }

        public bool Unsocket(int word, int slot)
        {
            int id = Terminal.ClearSlot(word, slot);
            var t = Token(id);
            if (t == null) return false;
            t.State = TokenState.Carried;
            return true;
        }

        public void UnsocketAll()
        {
            if (Terminal.Solved) return;
            Terminal.ClearAll();
            foreach (var t in Tokens) if (t.State == TokenState.Socketed) t.State = TokenState.Carried;
        }

        /// <summary>Checks the terminal. A correct answer unlocks the crate exactly once.</summary>
        public TerminalResult SubmitTerminal()
        {
            if (Phase != LabPhase.Exploring) return Terminal.Solved ? TerminalResult.Correct : TerminalResult.Incomplete;
            var r = Terminal.Submit(LetterOf);
            if (r == TerminalResult.Correct && !WeaponUnlocked)
            {
                WeaponUnlocked = true;
                Phase = LabPhase.Reveal;
                Maze.DoorsOpen = true;
            }
            return r;
        }

        /// <summary>The weapon leaves the crate. Only once; this is what starts the return journey.</summary>
        public bool TakeWeapon()
        {
            if (!WeaponUnlocked || WeaponTaken) return false;
            WeaponTaken = true;
            Phase = LabPhase.Returning;
            return true;
        }

        public bool CombatAllowed { get { return Phase == LabPhase.Returning || Phase == LabPhase.Guardian; } }

        /// <summary>A wave may start when the player is armed, it has not started before, and the cell is one of its triggers.</summary>
        public bool ShouldStartWave(Wave w, int x, int y)
        {
            if (Phase != LabPhase.Returning || StartedWaves.Contains(w.Id)) return false;
            int packed = LabyrinthPlan.Pack(x, y);
            foreach (int c in w.TriggerCells) if (c == packed) return true;
            return false;
        }

        public void WaveStarted(string id) { StartedWaves.Add(id); }
        public void WaveCleared(string id) { ClearedWaves.Add(id); }

        public bool EnterHall()
        {
            if (Phase != LabPhase.Returning) return false;
            Phase = LabPhase.Guardian;
            return true;
        }

        public bool DefeatGuardian()
        {
            if (Phase != LabPhase.Guardian) return false;
            GuardianDefeated = true;
            return true;
        }

        public bool Extract()
        {
            if (Phase != LabPhase.Guardian || !GuardianDefeated) return false;
            Phase = LabPhase.Extracted;
            return true;
        }

        /// <summary>Damage to the player. Returns true when integrity reaches zero (reboot at the last checkpoint).</summary>
        public bool Hurt(int amount)
        {
            if (!CombatAllowed || amount <= 0) return false;
            DamageTaken += amount;
            Health -= amount;
            if (Health > 0) return false;
            Health = 0;
            return true;
        }

        public void Heal(int amount) { Health = System.Math.Min(MaxHealth, Health + amount); }

        // ---------------------------------------------------------------------------------------------- checkpoints

        public void SaveCheckpoint(int cellX, int cellY)
        {
            var c = new LabCheckpoint
            {
                Phase = Phase, CellX = cellX, CellY = cellY,
                Tokens = new TokenState[Tokens.Count],
                StationSolved = new int[Stations.Length], StationRound = new int[Stations.Length],
                TerminalSolved = Terminal.Solved, WeaponTaken = WeaponTaken,
                ClearedWaves = new List<string>(ClearedWaves), Health = MaxHealth,
            };
            for (int i = 0; i < Tokens.Count; i++)
                c.Tokens[i] = Tokens[i].State == TokenState.Socketed && !Terminal.Solved ? TokenState.Carried : Tokens[i].State;
            for (int i = 0; i < Stations.Length; i++) { c.StationSolved[i] = Stations[i].Solved; c.StationRound[i] = Stations[i].Round; }
            _checkpoint = c;
        }

        public LabCheckpoint Checkpoint { get { return _checkpoint; } }

        /// <summary>
        /// Back to the last checkpoint after a reboot: tokens, stations, terminal, weapon and cleared encounters as they
        /// were; encounters started after it start again. Totals (time, defeats) keep counting.
        /// </summary>
        public void RestoreCheckpoint()
        {
            var c = _checkpoint;
            Phase = c.Phase == LabPhase.Guardian ? LabPhase.Returning : c.Phase;
            for (int i = 0; i < Tokens.Count; i++) Tokens[i].State = c.Tokens[i];
            for (int i = 0; i < Stations.Length; i++) Stations[i].RestoreProgress(c.StationSolved[i], c.StationRound[i]);
            if (!Terminal.Solved) Terminal.ClearAll();
            WeaponTaken = c.WeaponTaken;
            ClearedWaves.Clear();
            foreach (var w in c.ClearedWaves) ClearedWaves.Add(w);
            StartedWaves.Clear();
            foreach (var w in c.ClearedWaves) StartedWaves.Add(w);
            GuardianDefeated = false;
            Health = c.Health;
            Reboots++;
        }

        public LabyrinthResults Results()
        {
            var r = new LabyrinthResults
            {
                Seconds = Seconds, Mode = Mode, TerminalAttempts = Terminal.Attempts,
                TokensCollected = Collected, TokensTotal = Tokens.Count,
                EnemiesDefeated = EnemiesDefeated, Reboots = Reboots, DamageTaken = DamageTaken,
            };
            foreach (var s in Stations)
            {
                r.StationsSolvedFirstTry += s.FirstTry;
                r.StationRounds += s.Rounds;
                r.HintsUsed += s.HintsUsed;
            }
            return r;
        }
    }
}

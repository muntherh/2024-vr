using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// CIPHER PARTNERS — the two-person mode. The headset player stands at a vault console and describes what they see;
    /// the partner outside VR holds the printed codebook (Documentation/CipherPartners_Codebook.pdf, the same tables as
    /// <see cref="Codebook"/>) and tells them what to do. Three locks: a symbol code, a cable to unplug, a switch
    /// pattern. No networking is involved, so nothing can fail to connect. Solo option: the codebook on a lectern.
    /// </summary>
    public class CipherPartners : WorldBase
    {
        const float RoomW = 9f, RoomD = 8f, RoomH = 3.4f;
        PartnerVault _vault;
        Transform _console, _lockRoot, _door, _codebook;
        MOLabel _lockTitle, _lockHelp, _feedback, _timer, _strikesText;
        readonly List<Material> _lockLamps = new List<Material>();
        readonly List<Material> _strikeLamps = new List<Material>();
        GameObject _results;
        MOLabel _resultsBody;
        bool _running;
        Color _accent;

        public override IEnumerator BuildSteps()
        {
            _accent = MOMat.Hex("#2fe0b5");
            ArrivalLocal = new Vector3(0f, 0f, -2.6f);
            PreviewLocal = new Vector3(0f, 1.62f, -3.2f);
            Lighting = new LightProfile(new Vector3(0.1f, -1f, 0.4f), new Color(0.7f, 0.9f, 0.95f), 0.45f, new Color(0.1f, 0.13f, 0.16f), MOMat.Hex("#05090c"), 6f, 30f);
            Grade = MOGrade.Cyber;
            Static = Section("Static");
            var live = Section("Live");
            var ctx = new KitContext { Static = Static, Live = live, Blinker = gameObject.AddComponent<KitBlinker>(), Led = _accent };
            Kit.Room(ctx, RoomW, RoomD, RoomH, MOMat.Hex("#3a4250"), MOMat.Hex("#4a5262"), MOMat.Hex("#2a2f38"));
            Kit.CeilingPanel(ctx, new Vector3(0f, RoomH - 0.01f, 0.5f), new Vector2(2f, 0.5f), new Color(0.85f, 1f, 0.97f), 1.4f, 9f);
            Kit.Strip(Static, new Vector3(-RoomW * 0.5f + 0.1f, 0.06f, RoomD * 0.5f - 0.03f), new Vector3(RoomW * 0.5f - 0.1f, 0.06f, RoomD * 0.5f - 0.03f), _accent, 0.02f);
            Progress = 0.2f; yield return null;

            BuildDoor(live);
            Progress = 0.45f; yield return null;
            BuildConsole(live);
            Progress = 0.7f; yield return null;
            BuildCodebook(live);
            BuildResults(live);
            var info = MOFactory.Empty("How it works", live, new Vector3(3.2f, 1.65f, -1.2f)).transform;
            info.localRotation = Quaternion.Euler(0f, Facing(ArrivalLocal - new Vector3(3.2f, 0f, -1.2f)), 0f);
            MOUI.Card(info, Vector3.zero, new Vector2(1.5f, 1.05f), 0.05f, MOUI.PanelBg, _accent);
            MOUI.Label(info, new Vector3(-0.68f, 0.42f, MOUI.Z * 2f), "TWO PEOPLE", 0.07f, _accent, TextAnchor.MiddleLeft, MOFont.Display);
            MOUI.Label(info, new Vector3(-0.68f, 0.32f, MOUI.Z * 2f),
                "You see the vault. Your partner holds the printed codebook and cannot see the vault.\n\nDescribe exactly what you see. Your partner finds the rule and tells you what to do.\n\nAlone? Open the codebook on the lectern.",
                0.042f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.36f);
            var gatePos = new Vector3(-3.4f, 0f, -3.3f);
            ReturnGate(gatePos, Facing(ArrivalLocal - gatePos));
            Welcome(new Vector3(0f, 2.9f, 1.5f), 0f, "CIPHER PARTNERS", "Two people. One vault.", "Talk to each other: one sees the locks, the other holds the codebook.");
            FinishStatic();
            Progress = 1f;
        }

        void BuildDoor(Transform live)
        {
            var wallZ = RoomD * 0.5f - 0.05f;
            var frame = MOFactory.Empty("Vault door", live, new Vector3(0f, 1.55f, wallZ)).transform;
            MOFactory.Node("Frame", frame, Vector3.zero, Vector3.one, MOMesh.Annulus(1.25f, 1.45f, 64), Kit.Steel).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            _door = MOFactory.Empty("~Door", frame, new Vector3(-1.25f, 0f, -0.05f)).transform; // hinge on the left
            var leaf = MOFactory.Cyl(_door, new Vector3(1.25f, 0f, 0f), 2.5f, 0.2f, MOMat.Lit(MOMat.Hex("#59616f"), 0.65f, 0.8f), "Leaf");
            leaf.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            MOFactory.Quad(_door, new Vector3(1.25f, 0.35f, -0.11f), Vector2.one * 0.5f, MOMat.Glow(Color.white, MOMat.Tex("club")), "Club emblem");
            for (int i = 0; i < 3; i++)
            {
                var m = MOMat.Own(MOMat.Flat(MOMat.Hex("#4a1820")));
                _lockLamps.Add(m);
                MOFactory.Ball(_door, new Vector3(0.85f + i * 0.4f, -0.35f, -0.12f), 0.16f, m, "~Lock lamp");
            }
            MOUI.Label(frame, new Vector3(0f, 1.75f, -0.05f), "VAULT 3", 0.16f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
        }

        void BuildConsole(Transform live)
        {
            _console = MOFactory.Empty("Console", live, new Vector3(0f, 1.5f, 1.4f)).transform;
            _console.localRotation = Quaternion.Euler(0f, Facing(ArrivalLocal - new Vector3(0f, 0f, 1.4f)), 0f);
            MOFactory.Box(_console, new Vector3(0f, 0f, 0.03f), new Vector3(2.66f, 1.36f, 0.05f), Kit.Plastic, "Bezel");
            MOFactory.Quad(_console, Vector3.zero, new Vector2(2.6f, 1.3f), MOMat.Flat(MOMat.Hex("#060b10")), "Screen");
            MOFactory.Box(_console, new Vector3(0f, -1.0f, 0.15f), new Vector3(0.3f, 0.7f, 0.3f), Kit.Steel, "Stand");
            float z = MOUI.Z;
            _lockTitle = MOUI.Label(_console, new Vector3(-1.22f, 0.56f, z), "", 0.07f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            _timer = MOUI.Label(_console, new Vector3(1.22f, 0.56f, z), "", 0.05f, MOUI.Dim, TextAnchor.MiddleRight, MOFont.Mono);
            _lockHelp = MOUI.Label(_console, new Vector3(-1.22f, 0.47f, z), "", 0.04f, MOUI.Dim, TextAnchor.UpperLeft, MOFont.Body, 2.44f);
            _feedback = MOUI.Label(_console, new Vector3(-1.22f, -0.5f, z), "", 0.045f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Bold);
            _strikesText = MOUI.Label(_console, new Vector3(0.62f, -0.56f, z), "STRIKES", 0.035f, MOUI.Dim, TextAnchor.MiddleRight, MOFont.Mono);
            for (int i = 0; i < 3; i++)
            {
                var m = MOMat.Own(MOMat.Flat(MOMat.Hex("#2a2f38")));
                _strikeLamps.Add(m);
                MOFactory.Ball(_console, new Vector3(0.74f + i * 0.13f, -0.56f, z * 2f), 0.08f, m, "~Strike lamp");
            }
            MOUI.Button(_console, new Vector3(1.0f, 0.4f, z * 2f), new Vector2(0.4f, 0.09f), "Restart", () => { App.Audio.Click(); StartRun(); }, _accent, false, 0.035f);
        }

        void BuildCodebook(Transform live)
        {
            var lectern = MOFactory.Empty("Lectern", live, new Vector3(-3.0f, 0f, -0.2f)).transform;
            lectern.localRotation = Quaternion.Euler(0f, Facing(ArrivalLocal - new Vector3(-3.0f, 0f, -0.2f)), 0f);
            MOFactory.Box(lectern, new Vector3(0f, 0.55f, 0.1f), new Vector3(0.5f, 1.1f, 0.4f), Kit.Steel, "Stand");
            var open = MOUI.Button(lectern, new Vector3(0f, 1.25f, -0.02f), new Vector2(0.9f, 0.12f), "Solo: open the codebook", ToggleCodebook, _accent, false, 0.04f);
            open.name = "Codebook button";
            _codebook = MOFactory.Empty("Codebook", lectern, new Vector3(0f, 1.95f, -0.05f)).transform;
            MOUI.Card(_codebook, Vector3.zero, new Vector2(1.8f, 1.2f), 0.04f, MOMat.Hex("#f1ece0"), _accent);
            var ink = MOMat.Hex("#1d2433");
            float z = MOUI.Z * 2f;
            MOUI.Label(_codebook, new Vector3(-0.84f, 0.52f, z), "CODEBOOK", 0.06f, ink, TextAnchor.MiddleLeft, MOFont.Display);
            var sb = new System.Text.StringBuilder();
            sb.Append("LOCK 1  symbol → digit, by light colour\n");
            sb.Append("          ");
            for (int s = 0; s < 6; s++) sb.Append(Codebook.Symbols[s].Substring(0, 3)).Append("  ");
            sb.Append('\n');
            for (int l = 0; l < 3; l++)
            {
                sb.Append(Codebook.Lights[l].PadRight(8)).Append("  ");
                for (int s = 0; s < 6; s++) sb.Append(Codebook.SymbolDigits[l, s]).Append("    ");
                sb.Append('\n');
            }
            sb.Append("\nLOCK 2  cables (first rule that applies)\n");
            foreach (var r in Codebook.CableRules) sb.Append(r).Append('\n');
            sb.Append("\nLOCK 3  station code → switches (U up, D down)\n");
            int n = 0;
            foreach (var pair in Codebook.StationSwitches)
            {
                sb.Append(pair.Key).Append(' ');
                foreach (bool b in pair.Value) sb.Append(b ? 'U' : 'D');
                sb.Append(++n % 4 == 0 ? "\n" : "     ");
            }
            MOUI.Label(_codebook, new Vector3(-0.84f, 0.44f, z), sb.ToString(), 0.03f, ink, TextAnchor.UpperLeft, MOFont.Mono);
            _codebook.gameObject.SetActive(false);
        }

        void ToggleCodebook()
        {
            App.Audio.Click();
            _codebook.gameObject.SetActive(!_codebook.gameObject.activeSelf);
        }

        void BuildResults(Transform live)
        {
            _results = MOFactory.Empty("Results", live, new Vector3(0f, 1.6f, 0.6f));
            _results.transform.localRotation = Quaternion.Euler(0f, Facing(ArrivalLocal - new Vector3(0f, 0f, 0.6f)), 0f);
            MOUI.Card(_results.transform, Vector3.zero, new Vector2(2f, 1.1f), 0.05f, MOUI.PanelBg, _accent);
            MOUI.Label(_results.transform, new Vector3(-0.9f, 0.42f, MOUI.Z * 2f), "VAULT OPEN", 0.1f, _accent, TextAnchor.MiddleLeft, MOFont.Display);
            _resultsBody = MOUI.Label(_results.transform, new Vector3(-0.9f, 0.28f, MOUI.Z * 2f), "", 0.05f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.8f);
            MOUI.Button(_results.transform, new Vector3(-0.45f, -0.4f, MOUI.Z * 2f), new Vector2(0.8f, 0.13f), "Return to Hub", () => App.ReturnToOrbit(), _accent, true, 0.05f);
            MOUI.Button(_results.transform, new Vector3(0.45f, -0.4f, MOUI.Z * 2f), new Vector2(0.8f, 0.13f), "Play Again", StartRun, _accent, false, 0.05f);
            _results.SetActive(false);
        }

        // ------------------------------------------------------------------------------------------------- run

        public override void OnEnter()
        {
            base.OnEnter();
            StartRun();
        }

        public override void OnExit()
        {
            base.OnExit();
            _running = false;
        }

        void StartRun()
        {
            _vault = new PartnerVault(System.Environment.TickCount);
            _running = true;
            _results.SetActive(false);
            _console.gameObject.SetActive(true);
            _door.localRotation = Quaternion.identity;
            _feedback.Set("");
            BuildLock();
        }

        void Update()
        {
            if (!_running || _vault == null || _vault.Open) return;
            _vault.Seconds += Time.deltaTime;
            int s = (int)_vault.Seconds;
            _timer.Set((s / 60) + ":" + (s % 60).ToString("00"));
        }

        void BuildLock()
        {
            if (_lockRoot != null) { _lockRoot.gameObject.SetActive(false); Destroy(_lockRoot.gameObject); }
            _lockRoot = MOFactory.Empty("Lock", _console, Vector3.zero).transform;
            for (int i = 0; i < 3; i++) _lockLamps[i].color = i < _vault.Lock ? MOUI.Good : MOMat.Hex("#4a1820");
            for (int i = 0; i < 3; i++) _strikeLamps[i].color = i < _vault.Strikes ? MOUI.Bad : MOMat.Hex("#2a2f38");
            float z = MOUI.Z * 2f;
            if (_vault.Lock == 0)
            {
                _lockTitle.Set("LOCK 1 OF 3 · SYMBOL CODE");
                _lockHelp.Set("Describe the four symbols (left to right) and the colour of the light. Your partner gives you four digits.");
                for (int i = 0; i < 4; i++) Symbol(_lockRoot, new Vector3(-1.0f + i * 0.34f, 0.12f, z), _vault.ShownSymbols[i]);
                var lightColor = _vault.Light == 0 ? MOUI.Good : _vault.Light == 1 ? MOUI.Warn : MOMat.Hex("#3fb6ff");
                MOFactory.Ball(_lockRoot, new Vector3(0.4f, 0.12f, z), 0.18f, MOMat.Flat(lightColor), "Status light");
                MOUI.Label(_lockRoot, new Vector3(0.4f, -0.03f, z), "STATUS", 0.03f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
                var digits = new List<MOLabel>();
                for (int i = 0; i < 4; i++)
                {
                    int k = i;
                    float x = -1.0f + i * 0.34f;
                    var label = MOUI.Label(_lockRoot, new Vector3(x, -0.22f, z), "0", 0.11f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Mono);
                    digits.Add(label);
                    MOUI.Button(_lockRoot, new Vector3(x - 0.09f, -0.36f, z), new Vector2(0.14f, 0.08f), "-", () => { _vault.TurnDial(k, -1); digits[k].Set(_vault.Dial[k].ToString()); App.Audio.Tick(); }, _accent, false, 0.05f);
                    MOUI.Button(_lockRoot, new Vector3(x + 0.09f, -0.36f, z), new Vector2(0.14f, 0.08f), "+", () => { _vault.TurnDial(k, 1); digits[k].Set(_vault.Dial[k].ToString()); App.Audio.Tick(); }, _accent, false, 0.05f);
                }
                MOUI.Button(_lockRoot, new Vector3(0.95f, -0.22f, z), new Vector2(0.5f, 0.13f), "Enter Code", () => Result(_vault.SubmitCode()), _accent, true, 0.045f);
            }
            else if (_vault.Lock == 1)
            {
                _lockTitle.Set("LOCK 2 OF 3 · CABLES");
                _lockHelp.Set("Tell your partner the colours of the cables from top to bottom. Unplug the one they name by selecting it.");
                for (int i = 0; i < _vault.CableCount; i++)
                {
                    int k = i;
                    float y = 0.25f - i * 0.13f;
                    var colour = CableColour(_vault.Cables[i]);
                    var rod = MOFactory.Rod(_lockRoot, new Vector3(-0.9f, y, z), new Vector3(0.6f, y, z), 0.05f, MOMat.Lit(colour, 0.5f, 0.1f), "Cable");
                    MOTarget.Add(rod, () => Result(_vault.Unplug(k)), new Vector3(1.6f, 1.6f, 1.05f)).HoverScale = 1.12f;
                    MOUI.Label(_lockRoot, new Vector3(-1.05f, y, z), (i + 1).ToString(), 0.05f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
                    MOFactory.Box(_lockRoot, new Vector3(0.7f, y, z), new Vector3(0.08f, 0.08f, 0.04f), Kit.Steel, "Jack");
                }
            }
            else if (_vault.Lock == 2)
            {
                _lockTitle.Set("LOCK 3 OF 3 · STATION SWITCHES");
                _lockHelp.Set("Read the station code to your partner. Set the four switches up or down as they say, then confirm.");
                MOUI.Label(_lockRoot, new Vector3(-0.5f, 0.15f, z), "STATION  " + _vault.Station, 0.13f, _accent, TextAnchor.MiddleCenter, MOFont.Mono);
                var buttons = new List<MOButton>();
                for (int i = 0; i < 4; i++)
                {
                    int k = i;
                    MOButton b = null;
                    b = MOUI.Button(_lockRoot, new Vector3(-0.95f + i * 0.32f, -0.2f, z), new Vector2(0.26f, 0.2f), "DOWN", () =>
                    {
                        _vault.Flip(k);
                        buttons[k].SetText(_vault.Switches[k] ? "UP" : "DOWN");
                        buttons[k].SetSelected(_vault.Switches[k]);
                        App.Audio.Tick();
                    }, _accent, false, 0.045f);
                    buttons.Add(b);
                }
                MOUI.Button(_lockRoot, new Vector3(0.85f, -0.2f, z), new Vector2(0.5f, 0.13f), "Confirm", () => Result(_vault.SubmitSwitches()), _accent, true, 0.045f);
            }
        }

        static Color CableColour(int c)
        {
            switch (c)
            {
                case 0: return MOMat.Hex("#e04848");
                case 1: return MOMat.Hex("#3f7fe0");
                case 2: return MOMat.Hex("#f2c230");
                case 3: return MOMat.Hex("#f2f2f2");
                default: return MOMat.Hex("#202020");
            }
        }

        /// <summary>A symbol drawn as a flat shape (the codebook uses the same names).</summary>
        void Symbol(Transform parent, Vector3 pos, int symbol)
        {
            MOFactory.Quad(parent, pos + new Vector3(0f, 0f, 0.002f), new Vector2(0.3f, 0.3f), MOMat.Flat(MOMat.Hex("#111a24")), "Tile");
            var root = MOFactory.Empty("Symbol", parent, pos + new Vector3(0f, 0f, -0.001f)).transform;
            root.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            int segments = symbol == 0 ? 3 : symbol == 1 ? 40 : symbol == 2 || symbol == 3 ? 4 : symbol == 4 ? 5 : 6;
            float turn = symbol == 0 || symbol == 4 ? -90f : symbol == 2 ? -45f : 0f;
            var shape = MOFactory.Node("Shape", root, Vector3.zero, Vector3.one * 0.22f, MOMesh.Disc(segments), MOMat.Flat(MOMat.Hex("#eef4ff")));
            shape.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
        }

        void Result(bool ok)
        {
            if (ok)
            {
                App.Audio.Good();
                _feedback.Set("Lock released.");
                _feedback.Color = MOUI.Good;
                if (_vault.Open) { StartCoroutine(OpenVault()); return; }
            }
            else
            {
                App.Audio.Bad();
                _feedback.Set(_vault.Strikes == 0 ? "Three strikes: the lock has changed. Describe it again." : "Not that one. Check the rule together.");
                _feedback.Color = MOUI.Bad;
            }
            BuildLock();
        }

        IEnumerator OpenVault()
        {
            for (int i = 0; i < 3; i++) _lockLamps[i].color = MOUI.Good;
            App.Audio.Unlock();
            float t = 0f;
            while (t < 1.6f)
            {
                t += Time.deltaTime;
                _door.localRotation = Quaternion.Euler(0f, -100f * MOTween.Ease(MOEase.InOut, Mathf.Clamp01(t / 1.6f)), 0f);
                yield return null;
            }
            App.Audio.Win();
            int s = (int)_vault.Seconds;
            _resultsBody.Set("Time  " + (s / 60) + ":" + (s % 60).ToString("00") + "\nStrikes  " + _vault.TotalStrikes + "      Locks changed  " + _vault.Rerolls +
                             "\n\nSecurity teams work like this: one person sees the alert, another knows the procedure, and clear communication solves it.");
            _console.gameObject.SetActive(false);
            _results.SetActive(true);
            _running = false;
        }

        public override void ResetActivity()
        {
            if (_console != null) StartRun();
            if (_codebook != null) _codebook.gameObject.SetActive(false);
        }

        protected override void OnCleared()
        {
            _lockLamps.Clear(); _strikeLamps.Clear();
            _console = null; _lockRoot = null; _door = null; _codebook = null; _results = null;
            var blinker = GetComponent<KitBlinker>();
            if (blinker != null) Destroy(blinker);
        }
    }
}

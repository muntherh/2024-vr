using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// The Security Lab's Console Mode: a large world-space console (not a screen-space overlay, so both eyes see it
    /// at a comfortable distance and the head stays tracked). Activity: Decode the Message — a shift cipher.
    /// Every button sends a command to the same <see cref="ConsoleInterpreter"/> a desktop keyboard types into, and
    /// every text shown is computed by <see cref="CipherExercise"/>.
    /// </summary>
    public class SecurityConsole : MonoBehaviour
    {
        public const float W = 2.2f, H = 1.3f;
        const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        MOApp _app;
        Color _accent;
        System.Action _onExit;
        ConsoleInterpreter _shell;
        MOLabel _missionTitle, _brief, _progress, _hint, _cipher, _plainRow, _key, _output, _verdict, _log, _input;
        readonly List<MOButton> _missionButtons = new List<MOButton>();
        readonly List<string> _lines = new List<string>();
        string _typed = "";
        bool _open, _listening;

        public CipherExercise Exercise { get { return _shell.Exercise; } }
        public bool IsOpen { get { return _open; } }

        public void Build(MOApp app, Color accent, System.Action onExit)
        {
            _app = app;
            _accent = accent;
            _onExit = onExit;
            _shell = new ConsoleInterpreter(CipherExercise.CreateDefault());
            var t = transform;
            MOUI.Card(t, Vector3.zero, new Vector2(W, H), 0.05f, MOMat.Hex("#070d14"), accent);
            float z = MOUI.Z * 2f, zz = MOUI.Z * 3f;
            const float left = -1.03f, mid = -0.36f;

            MOUI.Label(t, new Vector3(left, 0.565f, z), "SECURITY CONSOLE", 0.06f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            MOUI.Label(t, new Vector3(left + 0.74f, 0.562f, z), "Decode the Message", 0.042f, accent, TextAnchor.MiddleLeft, MOFont.Body);
            MOUI.Button(t, new Vector3(0.84f, 0.565f, z), new Vector2(0.38f, 0.09f), "Exit Console", () => Run("exit"), accent, false, 0.032f);
            MOUI.Label(t, new Vector3(left, 0.492f, z), "Shift cipher: a historical teaching cipher, not secure modern encryption. Every message here is fictional training data.", 0.025f, MOUI.Faint, TextAnchor.MiddleLeft, MOFont.Body);
            MOUI.Rule(t, new Vector3(0f, 0.455f, z), W - 0.12f, MOUI.PanelEdge, 0.004f);

            // mission brief and hints
            MOUI.Label(t, new Vector3(left, 0.4f, z), "MISSION BRIEF", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            _missionTitle = MOUI.Label(t, new Vector3(left, 0.365f, z), "", 0.038f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Bold, 0.6f);
            _brief = MOUI.Label(t, new Vector3(left, 0.265f, z), "", 0.031f, MOUI.Dim, TextAnchor.UpperLeft, MOFont.Body, 0.6f);
            _progress = MOUI.Label(t, new Vector3(left, 0.065f, z), "", 0.03f, accent, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < Exercise.Count; i++)
            {
                int mission = i;
                var b = MOUI.Button(t, new Vector3(left + 0.065f + i * 0.15f, -0.01f, z), new Vector2(0.13f, 0.08f), (i + 1).ToString(), () => GoTo(mission), accent, false, 0.034f);
                _missionButtons.Add(b);
            }
            MOUI.Label(t, new Vector3(left, -0.1f, z), "HINTS", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            _hint = MOUI.Label(t, new Vector3(left, -0.135f, z), "", 0.029f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 0.6f);
            MOFactory.Quad(t, new Vector3(mid - 0.035f, 0.0f, z), new Vector2(0.004f, 0.84f), MOMat.Flat(MOUI.PanelEdge), "Divider");

            // workspace
            MOUI.Label(t, new Vector3(mid, 0.4f, z), "CODED MESSAGE", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            _cipher = MOUI.Label(t, new Vector3(mid, 0.335f, z), "", 0.056f, MOMat.Hex("#ffd27a"), TextAnchor.MiddleLeft, MOFont.Mono);
            MOUI.Label(t, new Vector3(mid, 0.24f, z), "CODED", 0.024f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            MOUI.Label(t, new Vector3(mid + 0.16f, 0.24f, z), Spaced(Alphabet), 0.03f, MOMat.Hex("#ffd27a"), TextAnchor.MiddleLeft, MOFont.Mono);
            MOUI.Label(t, new Vector3(mid, 0.195f, z), "PLAIN", 0.024f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            _plainRow = MOUI.Label(t, new Vector3(mid + 0.16f, 0.195f, z), "", 0.03f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Mono);

            MOUI.Label(t, new Vector3(mid, 0.105f, z), "KEY", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            MOUI.Button(t, new Vector3(mid + 0.1f, 0.02f, z), new Vector2(0.17f, 0.11f), "- 5", () => Step(-5), accent, false, 0.04f);
            MOUI.Button(t, new Vector3(mid + 0.29f, 0.02f, z), new Vector2(0.17f, 0.11f), "- 1", () => Step(-1), accent, false, 0.04f);
            MOFactory.Node("Key box", t, new Vector3(mid + 0.54f, 0.02f, z), Vector3.one, MOMesh.RoundedRect(0.27f, 0.15f, 0.03f), MOMat.Flat(MOMat.Hex("#0d1a26")));
            _key = MOUI.Label(t, new Vector3(mid + 0.54f, 0.02f, zz), "0", 0.1f, accent, TextAnchor.MiddleCenter, MOFont.Display);
            MOUI.Button(t, new Vector3(mid + 0.79f, 0.02f, z), new Vector2(0.17f, 0.11f), "+ 1", () => Step(1), accent, false, 0.04f);
            MOUI.Button(t, new Vector3(mid + 0.98f, 0.02f, z), new Vector2(0.17f, 0.11f), "+ 5", () => Step(5), accent, false, 0.04f);
            MOUI.Label(t, new Vector3(mid + 1.1f, 0.02f, z), "Each letter moves back\nthis many places.", 0.024f, MOUI.Faint, TextAnchor.MiddleLeft, MOFont.Body);

            MOUI.Label(t, new Vector3(mid, -0.1f, z), "OUTPUT", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            _output = MOUI.Label(t, new Vector3(mid, -0.165f, z), "", 0.056f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Mono);
            _verdict = MOUI.Label(t, new Vector3(mid, -0.235f, z), "", 0.03f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Body);

            MOUI.Button(t, new Vector3(mid + 0.21f, -0.335f, z), new Vector2(0.42f, 0.1f), "Check Answer", () => Run("check"), accent, true, 0.036f);
            MOUI.Button(t, new Vector3(mid + 0.58f, -0.335f, z), new Vector2(0.26f, 0.1f), "Hint", () => Run("hint"), accent, false, 0.034f);
            MOUI.Button(t, new Vector3(mid + 0.93f, -0.335f, z), new Vector2(0.38f, 0.1f), "Next Mission", () => Run("next"), accent, false, 0.032f);
            MOUI.Button(t, new Vector3(mid + 1.27f, -0.335f, z), new Vector2(0.24f, 0.1f), "Reset", () => Run("reset"), accent, false, 0.034f);

            // terminal
            MOFactory.Node("Terminal", t, new Vector3(0f, -0.525f, z), Vector3.one, MOMesh.RoundedRect(W - 0.1f, 0.2f, 0.025f), MOMat.Flat(MOMat.Hex("#03070b")));
            _log = MOUI.Label(t, new Vector3(left, -0.44f, zz), "", 0.024f, MOUI.Dim, TextAnchor.UpperLeft, MOFont.Mono);
            _input = MOUI.Label(t, new Vector3(left, -0.598f, zz), "", 0.028f, accent, TextAnchor.MiddleLeft, MOFont.Mono);
            MOUI.Label(t, new Vector3(1.03f, -0.598f, zz), "Keyboard: type help    Esc: exit", 0.022f, MOUI.Faint, TextAnchor.MiddleRight, MOFont.Mono);

            Refresh();
        }

        static string Spaced(string letters)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in letters) sb.Append(c).Append(' ');
            return sb.ToString();
        }

        // ---------------------------------------------------------------------------------------------- commands

        void Step(int delta)
        {
            Run("key " + ShiftCipher.NormalizeKey(Exercise.Key + delta));
        }

        void GoTo(int mission)
        {
            if (Exercise.GoTo(mission))
            {
                _app.Audio.Click();
                _hint.Set("");
                _verdict.Set("");
                Print("> mission " + (mission + 1));
                Print(Exercise.Current.Title);
                Refresh();
            }
        }

        /// <summary>Runs one console command (from a button or from the keyboard) and shows the reply.</summary>
        public void Run(string command)
        {
            string head = command.Trim().ToLowerInvariant();
            var reply = _shell.Run(command);
            if (reply.Clear) _lines.Clear();
            Print("> " + command);
            foreach (var line in reply.Lines) Print(line);

            if (reply.Exit)
            {
                Refresh();
                if (_onExit != null) _onExit();
                return;
            }
            if (!reply.Understood) _app.Audio.Bad();
            else if (head == "check")
            {
                if (reply.Solved) { _app.Audio.Win(); _verdict.Set("Correct. The key was " + Exercise.Key + "."); _verdict.Color = MOUI.Good; }
                else { _app.Audio.Bad(); _verdict.Set("Not yet — that text is not readable. Try another key or ask for a hint."); _verdict.Color = MOUI.Bad; }
            }
            else
            {
                if (head.StartsWith("hint") && reply.Lines.Count > 0) _hint.Set(reply.Lines[0]);
                if (head.StartsWith("next") || head.StartsWith("reset")) { _hint.Set(""); _verdict.Set(""); }
                if (head.StartsWith("key") || head.StartsWith("decrypt") || head.StartsWith("decode")) { _verdict.Set(""); _app.Audio.Tick(); }
                else _app.Audio.Click();
            }
            Refresh();
        }

        void Print(string line)
        {
            _lines.Add(line.Length > 110 ? line.Substring(0, 110) : line);
            while (_lines.Count > 4) _lines.RemoveAt(0);
        }

        void Refresh()
        {
            var ex = Exercise;
            _missionTitle.Set(ex.Current.Title);
            _brief.Set(ex.Current.Brief);
            _progress.Set("SOLVED " + ex.SolvedCount + " OF " + ex.Count + (ex.AllSolved ? "   ALL CLEAR" : ""));
            for (int i = 0; i < _missionButtons.Count; i++)
            {
                _missionButtons[i].SetSelected(i == ex.Index);
                _missionButtons[i].SetText(ex.IsSolved(i) ? (i + 1) + " ✓" : (i + 1).ToString());
            }
            _cipher.Set(ex.Ciphertext);
            _plainRow.Set(Spaced(ShiftCipher.Decrypt(Alphabet, ex.Key)));
            _key.Set(ex.Key.ToString());
            _output.Set(ex.Output);
            _output.Color = ex.CurrentSolved && ex.Output == ex.Current.Plaintext ? MOUI.Good : MOUI.Ink;
            _log.Set(string.Join("\n", _lines.ToArray()));
            _input.Set("> " + _typed + "_");
        }

        // ------------------------------------------------------------------------------------------ open / close

        public void Open()
        {
            _open = true;
            gameObject.SetActive(true);
            _typed = "";
            if (_lines.Count == 0) Print("Console ready. " + Exercise.Current.Title);
            Refresh();
            Listen(true);
        }

        public void Close()
        {
            _open = false;
            Listen(false);
            _typed = "";
            gameObject.SetActive(false);
        }

        /// <summary>Back to mission 1 with nothing solved (for the next visitor).</summary>
        public void ResetExercise()
        {
            Exercise.Reset();
            _lines.Clear();
            _typed = "";
            _hint.Set("");
            _verdict.Set("");
            Refresh();
        }

        void Listen(bool on)
        {
            var kb = Keyboard.current;
            if (kb == null || _listening == on) return;
            if (on) kb.onTextInput += OnText; else kb.onTextInput -= OnText;
            _listening = on;
        }

        void OnDisable() { Listen(false); }

        void OnText(char c)
        {
            if (!_open) return;
            if (c == '\b')
            {
                if (_typed.Length > 0) _typed = _typed.Substring(0, _typed.Length - 1);
            }
            else if (c == '\r' || c == '\n')
            {
                string command = _typed;
                _typed = "";
                if (command.Trim().Length > 0) { Run(command); return; }
            }
            else if (c >= ' ' && c <= '~' && _typed.Length < ConsoleInterpreter.MaxInput) _typed += c;
            _input.Set("> " + _typed + "_");
        }

        void Update()
        {
            if (!_open) return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Run("exit");
        }
    }
}

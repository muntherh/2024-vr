using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// The vault terminal: "______ THE SYSTEM" with one socket per letter, the recovered tokens on a tray beneath,
    /// Check / Clear / Hint, and graduated hints after wrong attempts. Select a token, then a socket, to place it;
    /// select a filled socket to take its token back. In front of the terminal stands the crate with the weapon.
    /// </summary>
    public class LabTerminal : MonoBehaviour
    {
        const float W = 2.7f, H = 1.6f;
        CipherLabyrinth _lab;
        Transform _ui, _crate, _lid, _clampL, _clampR, _rise;
        Material _crateGlow;
        MOLabel _feedback, _hint;
        readonly List<MOButton> _sockets = new List<MOButton>();
        readonly List<int> _socketWord = new List<int>(), _socketSlot = new List<int>();
        readonly List<MOButton> _tray = new List<MOButton>();
        int _selectedToken = -1;
        Color _accent;
        bool _built;

        void BuildStatic()
        {
            _built = true;
            _accent = CipherLabyrinth.SectorColors[4];
            var t = transform;
            MOFactory.Box(t, new Vector3(0f, 1.7f, 0.04f), new Vector3(W + 0.08f, H + 0.08f, 0.06f), Kit.Plastic, "Bezel");
            MOFactory.Quad(t, new Vector3(0f, 1.7f, 0f), new Vector2(W, H), MOMat.Flat(MOMat.Hex("#050a12")), "Screen");
            MOFactory.Quad(t, new Vector3(0f, 1.7f + H * 0.5f - 0.015f, MOUI.Z), new Vector2(W, 0.03f), MOMat.Flat(_accent), "Top bar");
            MOFactory.Quad(t, new Vector3(-W * 0.5f + 0.16f, 1.7f + H * 0.5f - 0.15f, MOUI.Z), Vector2.one * 0.2f, MOMat.Glow(Color.white, MOMat.Tex("club")), "Club emblem");
            MOUI.Label(t, new Vector3(-W * 0.5f + 0.3f, 1.7f + H * 0.5f - 0.15f, MOUI.Z), "VAULT TERMINAL", 0.08f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            // base cabinet under the screen
            MOFactory.Box(t, new Vector3(0f, 0.45f, 0.12f), new Vector3(1.6f, 0.9f, 0.3f), Kit.Steel, "Cabinet");

            // the crate, in front of the terminal
            _crate = MOFactory.Empty("Crate", t, new Vector3(0f, 0f, -1.45f)).transform;
            var dark = MOMat.Lit(MOMat.Hex("#151c2a"), 0.6f, 0.7f);
            MOFactory.Box(_crate, new Vector3(0f, 0.25f, 0f), new Vector3(1.0f, 0.5f, 0.62f), dark, "Body");
            _crateGlow = MOMat.Own(MOMat.Flat(MOMat.Hex("#1a2a33")));
            MOFactory.Box(_crate, new Vector3(0f, 0.12f, -0.312f), new Vector3(0.96f, 0.03f, 0.005f), _crateGlow, "~Strip");
            MOFactory.Quad(_crate, new Vector3(0f, 0.28f, -0.313f), Vector2.one * 0.22f, MOMat.Glow(Color.white, MOMat.Tex("club")), "Emblem");
            _lid = MOFactory.Empty("Lid pivot", _crate, new Vector3(0f, 0.5f, 0.31f)).transform;
            MOFactory.Box(_lid, new Vector3(0f, 0.04f, -0.31f), new Vector3(1.02f, 0.08f, 0.64f), dark, "~Lid");
            MOFactory.Box(_lid, new Vector3(0f, 0.085f, -0.31f), new Vector3(0.8f, 0.01f, 0.42f), _crateGlow, "~Lid strip");
            _clampL = MOFactory.Box(_crate, new Vector3(-0.42f, 0.5f, -0.33f), new Vector3(0.1f, 0.14f, 0.06f), Kit.Steel, "~Clamp").transform;
            _clampR = MOFactory.Box(_crate, new Vector3(0.42f, 0.5f, -0.33f), new Vector3(0.1f, 0.14f, 0.06f), Kit.Steel, "~Clamp").transform;
            _rise = MOFactory.Empty("Weapon rise", _crate, new Vector3(0f, 0.32f, 0f)).transform;
        }

        /// <summary>Builds the interactive part for a new run (one or two words).</summary>
        public void Init(CipherLabyrinth lab)
        {
            _lab = lab;
            if (!_built) BuildStatic();
            if (_ui != null) { _ui.gameObject.SetActive(false); Destroy(_ui.gameObject); }
            _ui = MOFactory.Empty("Terminal UI", transform, new Vector3(0f, 1.7f, MOUI.Z)).transform;
            _sockets.Clear(); _socketWord.Clear(); _socketSlot.Clear(); _tray.Clear();
            _selectedToken = -1;
            ResetCrate();

            var term = lab.Game.Terminal;
            float top = term.Words.Length == 1 ? 0.3f : 0.38f;
            MOUI.Label(_ui, new Vector3(-1.25f, 0.55f, 0f), term.Clues[0], 0.042f, MOUI.Dim, TextAnchor.UpperLeft, MOFont.Body, 1.85f);
            if (term.Clues.Length > 1) MOUI.Label(_ui, new Vector3(-1.25f, 0.47f, 0f), term.Clues[1], 0.042f, MOUI.Dim, TextAnchor.UpperLeft, MOFont.Body, 2.5f);
            for (int w = 0; w < term.Words.Length; w++)
            {
                float y = top - w * 0.3f - (term.Words.Length == 1 ? 0f : 0.06f);
                int n = term.SlotCount(w);
                float x0 = -1.2f;
                for (int i = 0; i < n; i++)
                {
                    int word = w, slot = i;
                    var b = MOUI.Button(_ui, new Vector3(x0 + i * 0.2f + 0.09f, y, MOUI.Z), new Vector2(0.17f, 0.22f), "_", () => PressSocket(word, slot), _accent, false, 0.13f);
                    _sockets.Add(b); _socketWord.Add(w); _socketSlot.Add(i);
                }
                MOUI.Label(_ui, new Vector3(x0 + n * 0.2f + 0.1f, y, MOUI.Z), term.Endings[w].Trim(), 0.13f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            }
            // the tray of recovered tokens
            MOUI.Label(_ui, new Vector3(-1.25f, -0.27f, 0f), "RECOVERED LETTERS · select one, then a socket", 0.032f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < lab.Game.Tokens.Count; i++)
            {
                int id = lab.Game.Tokens[i].Id;
                float x = -1.2f + (i % 12) * 0.2f + 0.09f;
                _tray.Add(MOUI.Button(_ui, new Vector3(x, -0.4f, MOUI.Z), new Vector2(0.17f, 0.17f), "", () => PressToken(id), _accent, false, 0.1f));
            }
            MOUI.Button(_ui, new Vector3(0.62f, -0.64f, MOUI.Z), new Vector2(0.36f, 0.12f), "Check", Check, _accent, true, 0.05f);
            MOUI.Button(_ui, new Vector3(1.04f, -0.64f, MOUI.Z), new Vector2(0.36f, 0.12f), "Clear", Clear, _accent, false, 0.045f);
            MOUI.Button(_ui, new Vector3(0.2f, -0.64f, MOUI.Z), new Vector2(0.36f, 0.12f), "Hint", Hint, _accent, false, 0.045f);
            _feedback = MOUI.Label(_ui, new Vector3(-1.25f, -0.56f, 0f), "", 0.04f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Bold, 1.25f);
            _hint = MOUI.Label(_ui, new Vector3(-1.25f, -0.68f, 0f), "", 0.034f, MOUI.Warn, TextAnchor.UpperLeft, MOFont.Body, 1.25f);
            Refresh();
        }

        void ResetCrate()
        {
            _lid.localRotation = Quaternion.identity;
            _clampL.localPosition = new Vector3(-0.42f, 0.5f, -0.33f);
            _clampR.localPosition = new Vector3(0.42f, 0.5f, -0.33f);
            _crateGlow.color = MOMat.Hex("#1a2a33");
        }

        void Update()
        {
            if (_lab != null && _lab.Game != null && _ui != null && Time.frameCount % 15 == 0) Refresh();
        }

        void PressToken(int id)
        {
            var t = _lab.Game.Token(id);
            if (t == null || _lab.Game.Terminal.Solved) return;
            if (t.State == TokenState.Socketed) { _lab.Game.Terminal.Remove(id); t.State = TokenState.Carried; _selectedToken = id; }
            else if (t.State == TokenState.Carried) _selectedToken = _selectedToken == id ? -1 : id;
            else return;
            _lab.App.Audio.Tick();
            Refresh();
        }

        void PressSocket(int word, int slot)
        {
            var g = _lab.Game;
            if (g.Terminal.Solved) return;
            if (_selectedToken >= 0)
            {
                if (g.Socket(word, slot, _selectedToken)) { _lab.App.Audio.Click(); _selectedToken = -1; }
            }
            else if (g.Terminal.TokenAt(word, slot) >= 0)
            {
                _selectedToken = g.Terminal.TokenAt(word, slot);
                g.Unsocket(word, slot);
                _lab.App.Audio.Tick();
            }
            Refresh();
        }

        void Clear()
        {
            _lab.Game.UnsocketAll();
            _selectedToken = -1;
            _feedback.Set("");
            _lab.App.Audio.Tick();
            Refresh();
        }

        void Hint()
        {
            _lab.App.Audio.Click();
            _hint.Set("Hint: " + _lab.Game.Terminal.Hint());
        }

        void Check()
        {
            var g = _lab.Game;
            if (g.Terminal.Solved) return;
            if (!g.AllCollected)
            {
                _feedback.Set("Recover all " + g.Tokens.Count + " letters first. Missing: " + (g.Tokens.Count - g.Collected) + ".");
                _feedback.Color = MOUI.Warn;
                _lab.App.Audio.Bad();
                return;
            }
            var r = g.SubmitTerminal();
            if (r == TerminalResult.Incomplete)
            {
                _feedback.Set("Every socket needs a letter before the phrase can be checked.");
                _feedback.Color = MOUI.Warn;
                _lab.App.Audio.Bad();
            }
            else if (r == TerminalResult.Wrong)
            {
                _feedback.Set(g.Terminal.LastCorrectPlaces + " of " + g.Terminal.TotalSlots + " letters are in the right place. Rearrange and check again.");
                _feedback.Color = MOUI.Bad;
                _lab.App.Audio.Bad();
                if (g.Terminal.WrongAttempts >= 2) _hint.Set("Hint: " + g.Terminal.Hint());
            }
            else
            {
                _feedback.Set("DECODED. " + PhraseText() + ". The crate is unlocking.");
                _feedback.Color = MOUI.Good;
                _hint.Set("");
                _lab.Decoded();
            }
            Refresh();
        }

        string PhraseText()
        {
            var term = _lab.Game.Terminal;
            var sb = new System.Text.StringBuilder();
            for (int w = 0; w < term.Words.Length; w++) { if (w > 0) sb.Append(" · "); sb.Append(term.Words[w]).Append(term.Endings[w]); }
            return sb.ToString();
        }

        void Refresh()
        {
            var g = _lab.Game;
            for (int i = 0; i < _sockets.Count; i++)
            {
                int id = g.Terminal.TokenAt(_socketWord[i], _socketSlot[i]);
                _sockets[i].SetText(id >= 0 ? g.LetterOf(id).ToString() : "_");
                _sockets[i].SetSelected(id >= 0);
                _sockets[i].SetEnabled(!g.Terminal.Solved || id >= 0);
            }
            for (int i = 0; i < _tray.Count; i++)
            {
                var t = g.Tokens[i];
                bool have = t.State == TokenState.Carried || t.State == TokenState.Socketed;
                _tray[i].SetText(have ? t.Letter.ToString() : "?");
                _tray[i].SetEnabled(t.State == TokenState.Carried && !g.Terminal.Solved);
                _tray[i].SetSelected(t.Id == _selectedToken);
            }
        }

        // ------------------------------------------------------------------------------------------------- crate

        /// <summary>
        /// The reveal: the crate lights, the clamps release, the lid opens and the pistol rises, ready to be taken.
        /// A select press skips to the end, but the weapon must still be taken by hand.
        /// </summary>
        public IEnumerator OpenCrate(EnergyPistol pistol)
        {
            pistol.gameObject.SetActive(true);
            pistol.PlaceInCrate(_rise);
            _crateGlow.color = CipherLabyrinth.SectorColors[4];
            float t = 0f;
            const float total = 2.6f;
            bool skip = MOTween.ReducedMotion;
            var rig = _lab.App.Rig;
            while (t < total && !skip)
            {
                t += Time.deltaTime;
                if (t > 0.3f && rig.PressedThisFrame && rig.Hover == null) skip = true;
                float clamp = Mathf.Clamp01(t / 0.5f);
                _clampL.localPosition = new Vector3(-0.42f - 0.12f * clamp, 0.5f, -0.33f);
                _clampR.localPosition = new Vector3(0.42f + 0.12f * clamp, 0.5f, -0.33f);
                float lid = MOTween.Ease(MOEase.InOut, Mathf.Clamp01((t - 0.5f) / 1f));
                _lid.localRotation = Quaternion.Euler(-105f * lid, 0f, 0f);
                float rise = MOTween.Ease(MOEase.Out, Mathf.Clamp01((t - 1.3f) / 1.2f));
                _rise.localPosition = new Vector3(0f, Mathf.Lerp(0.32f, 1.05f, rise), 0f);
                yield return null;
            }
            _clampL.localPosition = new Vector3(-0.54f, 0.5f, -0.33f);
            _clampR.localPosition = new Vector3(0.54f, 0.5f, -0.33f);
            _lid.localRotation = Quaternion.Euler(-105f, 0f, 0f);
            _rise.localPosition = new Vector3(0f, 1.05f, 0f);
            pistol.Offer();
        }
    }
}

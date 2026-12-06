using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// One station in the labyrinth: a wall panel in a dead end (instructions, the challenge, Hint, Check, feedback and
    /// the source of the idea), and a pedestal where the letter token appears when the round is solved. Selecting the
    /// token collects it (no crouching or reaching: the laser works from anywhere in the alcove).
    /// </summary>
    public class LabStation : MonoBehaviour
    {
        const float W = 1.8f, H = 1.32f;
        const float Left = -0.84f;

        CipherLabyrinth _lab;
        int _index;
        StationChallenge _ch;
        Color _color;
        Transform _panel, _content, _token;
        MOLabel _title, _round, _objective, _feedback, _hint, _source;
        MOButton _check;
        readonly List<MOButton> _buttons = new List<MOButton>();
        readonly List<MOLabel> _labels = new List<MOLabel>();
        float Z1 { get { return MOUI.Z; } }
        float Z2 { get { return MOUI.Z * 2f; } }

        public void Init(CipherLabyrinth lab, int index)
        {
            _lab = lab;
            _index = index;
            _ch = lab.Game.Stations[index];
            var maze = lab.Maze;
            var cell = maze.Feature(LabyrinthGame.StationFeature(index));
            _color = CipherLabyrinth.SectorColors[maze.Sector(cell)];

            int open = 0;
            for (int d = 0; d < 4; d++) if (maze.Open(cell, d)) { open = d; break; }
            int back = open ^ 1;
            var wallDir = new Vector3(MazeLayout.DX[back], 0f, -MazeLayout.DY[back]);
            var center = CipherLabyrinth.CellCenter(cell);
            transform.localPosition = center;
            _panel = MOFactory.Empty("Panel", transform, wallDir * (CipherLabyrinth.Cell * 0.5f - CipherLabyrinth.WallT * 0.5f - 0.04f) + Vector3.up * 1.6f).transform;
            _panel.localRotation = Quaternion.Euler(0f, WorldBase.Facing(-wallDir), 0f);
            Kit.PointLight(transform, -wallDir * 0.4f + Vector3.up * 2.6f, _color, 0.9f, 4.5f);

            MOFactory.Box(_panel, new Vector3(0f, 0f, 0.03f), new Vector3(W + 0.06f, H + 0.06f, 0.05f), Kit.Plastic, "Bezel");
            MOFactory.Quad(_panel, Vector3.zero, new Vector2(W, H), MOMat.Flat(MOMat.Hex("#07090f")), "Screen");
            MOFactory.Quad(_panel, new Vector3(0f, H * 0.5f - 0.012f, Z1), new Vector2(W, 0.024f), MOMat.Flat(_color), "Top bar");
            MOUI.Label(_panel, new Vector3(Left, 0.6f, Z1), "STATION " + (index + 1), 0.036f, _color, TextAnchor.MiddleLeft, MOFont.Mono);
            _round = MOUI.Label(_panel, new Vector3(-Left, 0.6f, Z1), "", 0.032f, MOUI.Dim, TextAnchor.MiddleRight, MOFont.Mono);
            _title = MOUI.Label(_panel, new Vector3(Left, 0.53f, Z1), _ch.Title, 0.058f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            _objective = MOUI.Label(_panel, new Vector3(Left, 0.47f, Z1), _ch.Objective, 0.034f, MOUI.Dim, TextAnchor.UpperLeft, MOFont.Body, W - 0.12f);
            _feedback = MOUI.Label(_panel, new Vector3(Left, -0.44f, Z1), "", 0.036f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Bold, 1.1f);
            _hint = MOUI.Label(_panel, new Vector3(Left, -0.53f, Z1), "", 0.03f, MOUI.Warn, TextAnchor.UpperLeft, MOFont.Body, 1.1f);
            MOUI.Button(_panel, new Vector3(0.43f, -0.5f, Z2), new Vector2(0.28f, 0.11f), "Hint", ShowHint, _color, false, 0.04f);
            _check = MOUI.Button(_panel, new Vector3(0.73f, -0.5f, Z2), new Vector2(0.28f, 0.11f), "Check", Check, _color, true, 0.04f);
            _source = MOUI.Label(_panel, new Vector3(-Left, -0.625f, Z1), "Idea from: " + _ch.SourceName + ". Simplified for a game.", 0.022f, MOUI.Faint, TextAnchor.MiddleRight, MOFont.Body);

            // pedestal for the token, in front of the panel at a comfortable height
            var ped = MOFactory.Empty("Pedestal", transform, -wallDir * 0.2f + wallDir * 0.75f).transform;
            MOFactory.Cyl(ped, new Vector3(0f, 0.5f, 0f), 0.36f, 1f, Kit.Steel, "Column");
            MOFactory.Node("Ring", ped, new Vector3(0f, 1.005f, 0f), Vector3.one, MOMesh.Annulus(0.14f, 0.18f, 32), MOMat.Glow(new Color(_color.r, _color.g, _color.b, 0.9f), null, 3010));
            _token = MOFactory.Empty("~Token", ped, new Vector3(0f, 1.3f, 0f)).transform;
            BuildContent();
            Refresh();
        }

        // ------------------------------------------------------------------------------------------------ content

        void ClearContent()
        {
            if (_content != null) { _content.gameObject.SetActive(false); Destroy(_content.gameObject); }
            _content = MOFactory.Empty("Content", _panel, Vector3.zero).transform;
            _buttons.Clear();
            _labels.Clear();
        }

        MOButton Btn(Vector3 pos, Vector2 size, string text, System.Action press, float textH = 0.032f)
        {
            var b = MOUI.Button(_content, new Vector3(pos.x, pos.y, Z2), size, text, () => { press(); _lab.App.Audio.Tick(); Refresh(); }, _color, false, textH);
            _buttons.Add(b);
            return b;
        }

        MOLabel Txt(Vector3 pos, string text, float h, Color c, TextAnchor a = TextAnchor.MiddleLeft, MOFont f = MOFont.Body, float wrap = 0f)
        {
            var l = MOUI.Label(_content, new Vector3(pos.x, pos.y, Z1), text, h, c, a, f, wrap);
            _labels.Add(l);
            return l;
        }

        void BuildContent()
        {
            ClearContent();
            _objective.Set(_ch.Objective);
            var phishing = _ch as PhishingStation;
            if (phishing != null)
            {
                for (int i = 0; i < phishing.Items.Length; i++)
                {
                    int k = i;
                    Btn(new Vector3(0f, 0.27f - i * 0.098f, 0f), new Vector2(W - 0.12f, 0.085f), "", () => phishing.Toggle(k), 0.03f);
                }
                return;
            }
            var access = _ch as AccessStation;
            if (access != null)
            {
                int n = access.Cards.Length;
                float step = n > 4 ? 0.088f : 0.12f;
                for (int i = 0; i < n; i++)
                {
                    int k = i;
                    Txt(new Vector3(Left, 0.27f - i * step, 0f), access.Cards[i].Text, 0.031f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Body, 1.08f);
                    Btn(new Vector3(0.6f, 0.27f - i * step, 0f), new Vector2(0.5f, step - 0.014f), "", () => access.Cycle(k), 0.028f);
                }
                return;
            }
            var binary = _ch as BinaryStation;
            if (binary != null)
            {
                string bits = binary.Code;
                int[] values = { 16, 8, 4, 2, 1 };
                for (int i = 0; i < 5; i++)
                {
                    float x = -0.62f + i * 0.2f;
                    Txt(new Vector3(x, 0.22f, 0f), values[i].ToString(), 0.04f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
                    MOFactory.Quad(_content, new Vector3(x, 0.08f, Z1 * 0.5f), new Vector2(0.17f, 0.2f), MOMat.Flat(bits[i] == '1' ? _color : MOMat.Hex("#1a2233")), "Bit");
                    Txt(new Vector3(x, 0.08f, 0f), bits[i].ToString(), 0.11f, bits[i] == '1' ? MOUI.Dark : MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Mono);
                }
                Txt(new Vector3(-0.42f, -0.1f, 0f), "A=1  B=2  C=3 …  Z=26", 0.034f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
                Btn(new Vector3(0.36f, 0.08f, 0f), new Vector2(0.14f, 0.14f), "-", () => binary.Step(-1), 0.07f);
                Btn(new Vector3(0.78f, 0.08f, 0f), new Vector2(0.14f, 0.14f), "+", () => binary.Step(1), 0.07f);
                Txt(new Vector3(0.57f, 0.08f, 0f), "", 0.15f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Display); // the dialled letter
                Txt(new Vector3(0.57f, -0.06f, 0f), "", 0.03f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
                return;
            }
            var logic = _ch as LogicStation;
            if (logic != null)
            {
                Txt(new Vector3(Left, 0.3f, 0f), logic.Requirement, 0.034f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Bold, W - 0.12f);
                var gates = new[] { LogicGate.AND, LogicGate.OR, LogicGate.XOR, LogicGate.NAND };
                for (int i = 0; i < 4; i++)
                {
                    var g = gates[i];
                    Btn(new Vector3(-0.6f + i * 0.4f, 0.13f, 0f), new Vector2(0.34f, 0.1f), g.ToString(), () => logic.Choose(g), 0.042f);
                }
                string[] names = logic.Round == 0 ? LogicStation.InputNames : LogicStation.InputNames2;
                Txt(new Vector3(-0.8f, 0.02f, 0f), names[0], 0.028f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
                Txt(new Vector3(-0.42f, 0.02f, 0f), names[1], 0.028f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
                Txt(new Vector3(0.0f, 0.02f, 0f), "NEEDED", 0.028f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
                Txt(new Vector3(0.4f, 0.02f, 0f), "YOUR GATE", 0.028f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
                for (int r = 0; r < 4; r++) Txt(new Vector3(-0.8f, -0.06f - r * 0.065f, 0f), "", 0.034f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Mono);
                return;
            }
            var response = _ch as ResponseStation;
            if (response != null)
            {
                Txt(new Vector3(Left, 0.31f, 0f), "Situation: " + response.Scenario, 0.032f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Bold, W - 0.12f);
                for (int i = 0; i < 5; i++)
                {
                    int k = i;
                    Btn(new Vector3(0f, 0.16f - i * 0.09f, 0f), new Vector2(W - 0.3f, 0.078f), "", () => response.Press(k), 0.03f);
                }
                return;
            }
            var integrity = _ch as IntegrityStation;
            if (integrity != null)
            {
                Txt(new Vector3(Left, 0.29f, 0f), "PUBLISHED  " + integrity.PublishedPrint.Name, 0.03f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
                Txt(new Vector3(Left, 0.22f, 0f), integrity.PublishedPrint.Short, 0.05f, _color, TextAnchor.MiddleLeft, MOFont.Mono);
                Txt(new Vector3(Left, 0.13f, 0f), integrity.Question, 0.036f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Bold);
                for (int i = 0; i < 3; i++)
                {
                    int k = i;
                    Btn(new Vector3(0f, 0.03f - i * 0.11f, 0f), new Vector2(W - 0.12f, 0.095f), "", () => integrity.Choose(k), 0.03f);
                }
            }
        }

        // ------------------------------------------------------------------------------------------------ refresh

        void Refresh()
        {
            _round.Set(_ch.Rounds > 1 ? "ROUND " + (_ch.Round + 1) + " / " + _ch.Rounds : "");
            bool solved = _ch.RoundSolved;
            _check.SetEnabled(!solved);
            var phishing = _ch as PhishingStation;
            if (phishing != null)
                for (int i = 0; i < _buttons.Count && i < phishing.Items.Length; i++)
                {
                    var it = phishing.Items[i];
                    _buttons[i].SetText((phishing.Marked[i] ? "[EVIDENCE]  " : "") + it.Label + ":  " + it.Text);
                    _buttons[i].SetSelected(phishing.Marked[i]);
                }
            var access = _ch as AccessStation;
            if (access != null)
                for (int i = 0; i < _buttons.Count; i++)
                {
                    int c = access.Choice[i];
                    _buttons[i].SetText(c == 0 ? "choose" : c == 1 ? "AUTHENTICATION" : "AUTHORIZATION");
                    _buttons[i].SetSelected(c != 0);
                }
            var binary = _ch as BinaryStation;
            if (binary != null && _labels.Count >= 2)
            {
                _labels[_labels.Count - 2].Set(binary.GuessLetter.ToString());
                _labels[_labels.Count - 1].Set("letter " + (binary.Guess + 1));
            }
            var logic = _ch as LogicStation;
            if (logic != null)
            {
                for (int i = 0; i < _buttons.Count; i++) _buttons[i].SetSelected(_buttons[i].Label.Text == logic.Chosen.ToString());
                int first = _labels.Count - 4;
                for (int r = 0; r < 4; r++)
                {
                    bool a = r >= 2, b = (r & 1) == 1;
                    bool want = logic.Wanted(a, b), have = LogicStation.Eval(logic.Chosen, a, b);
                    _labels[first + r].Set((a ? "1" : "0") + "            " + (b ? "1" : "0") + "            " + (want ? "1" : "0") + "            " + (have ? "1" : "0") + (want == have ? "   ok" : "   x"));
                    _labels[first + r].Color = want == have ? MOUI.Good : MOUI.Bad;
                }
            }
            var response = _ch as ResponseStation;
            if (response != null)
                for (int i = 0; i < _buttons.Count; i++)
                {
                    _buttons[i].SetText((i + 1) + ".  " + response.Step(i));
                    _buttons[i].SetSelected(response.Selected == i);
                }
            var integrity = _ch as IntegrityStation;
            if (integrity != null)
                for (int i = 0; i < _buttons.Count; i++)
                {
                    var f = integrity.Files[i];
                    _buttons[i].SetText(f.Name + "      " + f.Short);
                    _buttons[i].SetSelected(integrity.Chosen == i);
                }
            if (solved) foreach (var b in _buttons) b.SetEnabled(false);
        }

        void ShowHint()
        {
            _lab.App.Audio.Click();
            _hint.Set("Hint: " + _ch.NextHint());
        }

        void Check()
        {
            if (_ch.RoundSolved) return;
            bool ok = _ch.Submit();
            _feedback.Set(_ch.Feedback);
            _feedback.Color = ok ? MOUI.Good : MOUI.Bad;
            if (ok)
            {
                _lab.App.Audio.Good();
                _objective.Set(_ch.Takeaway);
                _hint.Set("");
                ShowToken();
            }
            else _lab.App.Audio.Bad();
            Refresh();
        }

        // ------------------------------------------------------------------------------------------------- token

        void ShowToken()
        {
            var t = _lab.Game.ReleaseToken(_index);
            if (t == null) return;
            for (int i = _token.childCount - 1; i >= 0; i--) Destroy(_token.GetChild(i).gameObject);
            var cube = MOFactory.Box(_token, Vector3.zero, Vector3.one * 0.2f, MOMat.Lit(MOMat.Hex("#0c1424"), 0.8f, 0.6f), "Token");
            MOFactory.Node("Glow", _token, Vector3.zero, Vector3.one * 0.5f, MOMesh.Quad(), MOMat.Glow(new Color(_color.r, _color.g, _color.b, 0.55f), MOMat.Tex("glow"), 3015)).AddComponent<FaceHead>();
            var face = MOFactory.Empty("Letter", _token, Vector3.zero);
            face.AddComponent<FaceHead>();
            MOUI.Label(face.transform, new Vector3(0f, 0f, -0.11f), t.Letter.ToString(), 0.15f, _color, TextAnchor.MiddleCenter, MOFont.Display);
            var target = MOTarget.Add(cube, () => Collect(t.Id), new Vector3(2.2f, 2.2f, 2.2f));
            target.HoverScale = 1.12f;
            var spin = _token.gameObject.GetComponent<TokenSpin>();
            if (spin == null) _token.gameObject.AddComponent<TokenSpin>();
            _token.gameObject.SetActive(true);
            _lab.Subtitle("A letter token appeared: " + t.Letter + ". Select it to collect.", 3f);
        }

        void Collect(int id)
        {
            if (!_lab.Game.Collect(id)) return;
            _lab.App.Rig.Haptic(0.4f, 0.08f);
            StartCoroutine(FlyAway());
            _lab.TokenCollected(_index);
            if (!_ch.Completed)
            {
                // Full Adventure: the second, harder round of this station
                BuildContent();
                _feedback.Set("Round 2 is ready.");
                _feedback.Color = MOUI.Ink;
                Refresh();
            }
        }

        IEnumerator FlyAway()
        {
            var spin = _token.GetComponent<TokenSpin>();
            if (spin != null) spin.enabled = false;
            var from = _token.position;
            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                var to = _lab.App.Rig.HeadPosition + Vector3.down * 0.4f;
                _token.position = Vector3.Lerp(from, to, MOTween.Ease(MOEase.InOut, t / 0.45f));
                _token.localScale = Vector3.one * Mathf.Lerp(1f, 0.2f, t / 0.45f);
                yield return null;
            }
            _token.gameObject.SetActive(false);
            if (spin != null) spin.enabled = true;
            _token.localPosition = new Vector3(0f, 1.3f, 0f);
            _token.localScale = Vector3.one;
            for (int i = _token.childCount - 1; i >= 0; i--) Destroy(_token.GetChild(i).gameObject);
        }
    }

    public class TokenSpin : MonoBehaviour
    {
        void Update()
        {
            transform.Rotate(0f, 50f * Time.deltaTime, 0f, Space.World);
            var p = transform.localPosition;
            p.y = 1.3f + Mathf.Sin(Time.time * 2f) * 0.03f;
            transform.localPosition = p;
        }
    }
}

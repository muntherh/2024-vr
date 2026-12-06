using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// The AI Lab's data wall: "Discover the Pattern". A scatter plot of fictional training emails (two clues each),
    /// the visitor's own email as a diamond with lines to its k nearest neighbours, the model's answer for every
    /// combination of clues as faint background colours, and a test panel with 8 unseen emails. Everything drawn is
    /// computed by <see cref="PatternExercise"/> on every change.
    /// </summary>
    public class PatternBoard : MonoBehaviour
    {
        public const float W = 3.6f, H = 2.0f;
        const float S = 1.3f, PX = -1.52f, PY = -0.74f; // plot size and origin (value 0,0)

        static readonly Color NormalColor = MOMat.Hex("#5cc8ff");
        static readonly Color SpamColor = MOMat.Hex("#ff7aa8");
        static readonly Color NormalCell = MOMat.Hex("#0e2a3f");
        static readonly Color SpamCell = MOMat.Hex("#3d1631");
        static readonly string[] ExampleNames = { "Group study", "Newsletter", "Free tickets", "Student offer" };

        public PatternExercise Exercise { get { return _mission.Exercise; } }

        PatternMission _mission;
        WorldBase _world;
        MOLabel _round, _hint;
        MOButton _guessNormal, _guessSpam, _next;
        readonly List<MOButton> _steppers = new List<MOButton>();
        static readonly Color NeutralCell = MOMat.Hex("#12131f");
        MOApp _app;
        Color _accent;
        readonly MeshRenderer[,] _cells = new MeshRenderer[PatternData.Max + 1, PatternData.Max + 1];
        readonly List<LineRenderer> _links = new List<LineRenderer>();
        readonly List<GameObject> _testMarks = new List<GameObject>();
        readonly List<MOLabel> _testRows = new List<MOLabel>();
        readonly List<MOButton> _examples = new List<MOButton>();
        readonly List<MOButton> _kButtons = new List<MOButton>();
        Transform _query;
        MOLabel _subject, _linksValue, _caps, _answer, _explain, _accuracy, _lesson;
        GameObject _help;

        static Vector3 Plot(float x, float y, float z)
        {
            return new Vector3(PX + x / PatternData.Max * S, PY + y / PatternData.Max * S, z);
        }

        public void Build(MOApp app, WorldBase world, Color accent, PatternMission mission)
        {
            _app = app;
            _world = world;
            _accent = accent;
            _mission = mission;
            var t = transform;
            float z1 = MOUI.Z, z2 = MOUI.Z * 2f, z3 = MOUI.Z * 3f, z4 = MOUI.Z * 4f, z5 = MOUI.Z * 5f;

            MOFactory.Box(t, new Vector3(0f, 0f, 0.03f), new Vector3(W + 0.06f, H + 0.06f, 0.05f), Kit.Plastic, "Bezel");
            MOFactory.Quad(t, Vector3.zero, new Vector2(W, H), MOMat.Flat(MOMat.Hex("#07070f")), "Screen");

            MOUI.Label(t, new Vector3(-1.72f, 0.9f, z1), "DISCOVER THE PATTERN", 0.07f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            MOUI.Label(t, new Vector3(-0.55f, 0.897f, z1), "Teach a spam filter", 0.048f, accent, TextAnchor.MiddleLeft, MOFont.Body);
            MOUI.Label(t, new Vector3(1.72f, 0.9f, z1), "Fictional emails  ·  simplified demonstration", 0.026f, MOUI.Faint, TextAnchor.MiddleRight, MOFont.Body);
            MOUI.Rule(t, new Vector3(0f, 0.835f, z1), W - 0.12f, MOUI.PanelEdge, 0.004f);

            // ---- plot ----------------------------------------------------------------------------------------
            float cell = S / PatternData.Max;
            for (int x = 0; x <= PatternData.Max; x++)
                for (int y = 0; y <= PatternData.Max; y++)
                    _cells[x, y] = MOFactory.Quad(t, Plot(x, y, z1), Vector2.one * cell, MOMat.Flat(NormalCell), "Cell").GetComponent<MeshRenderer>();
            var grid = MOMat.Flat(MOMat.Hex("#2a2d40"));
            for (int k = 0; k <= PatternData.Max; k += 2)
            {
                MOFactory.Quad(t, new Vector3(PX + k * cell, PY + S * 0.5f, z2), new Vector2(0.003f, S + cell), grid, "Grid");
                MOFactory.Quad(t, new Vector3(PX + S * 0.5f, PY + k * cell, z2), new Vector2(S + cell, 0.003f), grid, "Grid");
            }
            foreach (int k in new[] { 0, 5, 10 })
            {
                MOUI.Label(t, new Vector3(PX + k * cell, PY - cell * 0.5f - 0.03f, z2), k.ToString(), 0.026f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
                MOUI.Label(t, new Vector3(PX - cell * 0.5f - 0.03f, PY + k * cell, z2), k.ToString(), 0.026f, MOUI.Dim, TextAnchor.MiddleRight, MOFont.Mono);
            }
            MOUI.Label(t, new Vector3(PX + S * 0.5f, PY - cell * 0.5f - 0.09f, z2), PatternData.FeatureX + "  " + "→", 0.032f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Bold);
            var yLabel = MOUI.Label(t, new Vector3(PX - cell * 0.5f - 0.12f, PY + S * 0.5f, z2), PatternData.FeatureY + "  " + "→", 0.032f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Bold);
            yLabel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var dotNormal = MOMat.Glow(NormalColor, MOMat.Tex("dot"), 3110);
            var dotSpam = MOMat.Glow(SpamColor, MOMat.Tex("dot"), 3110);
            foreach (var s in PatternData.Training)
                MOFactory.Quad(t, Plot(s.Links, s.Caps, z3), Vector2.one * 0.052f, s.Label == 1 ? dotSpam : dotNormal, "Training email");
            foreach (var s in PatternData.Test)
            {
                var ring = MOFactory.Quad(t, Plot(s.Links, s.Caps, z3), Vector2.one * 0.085f, MOMat.Glow(Color.white, MOMat.Tex("ring"), 3111), "~Test email");
                ring.SetActive(false);
                _testMarks.Add(ring);
            }
            for (int i = 0; i < 5; i++)
            {
                var lr = MOFactory.Line(t, Color.white, 0.006f, false, 3112);
                lr.enabled = false;
                _links.Add(lr);
            }
            _query = MOFactory.Quad(t, Vector3.zero, Vector2.one * 0.1f, MOMat.Glow(Color.white, MOMat.Tex("diamond"), 3113), "~Your email").transform;

            // legend
            float lx = PX - 0.05f, ly = PY + S + 0.13f;
            Legend(t, lx, ly, dotNormal, "Normal (training)");
            Legend(t, lx + 0.36f, ly, dotSpam, "Spam (training)");
            Legend(t, lx + 0.7f, ly, MOMat.Glow(Color.white, MOMat.Tex("diamond"), 3113), "Your email");
            Legend(t, lx + 0.98f, ly, MOMat.Glow(Color.white, MOMat.Tex("ring"), 3111), "Test email");

            // ---- your email --------------------------------------------------------------------------------
            const float mx = -0.1f;
            _round = MOUI.Label(t, new Vector3(mx, 0.74f, z2), "", 0.028f, accent, TextAnchor.MiddleLeft, MOFont.Mono);
            _subject = MOUI.Label(t, new Vector3(mx, 0.67f, z2), "", 0.038f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Bold);
            for (int i = 0; i < ExampleNames.Length; i++)
            {
                int index = i;
                var b = MOUI.Button(t, new Vector3(0.17f + (i % 2) * 0.54f, 0.555f - (i / 2) * 0.095f, z2), new Vector2(0.52f, 0.08f), ExampleNames[i], () => Example(index), accent, false, 0.026f);
                _examples.Add(b);
            }
            // rounds: the learner predicts first, then the model answers
            _guessNormal = MOUI.Button(t, new Vector3(0.17f, 0.555f, z2), new Vector2(0.52f, 0.08f), "I think: Normal", () => Guess(0), accent, false, 0.026f);
            _guessSpam = MOUI.Button(t, new Vector3(0.71f, 0.555f, z2), new Vector2(0.52f, 0.08f), "I think: Spam", () => Guess(1), accent, false, 0.026f);
            _next = MOUI.Button(t, new Vector3(0.44f, 0.46f, z2), new Vector2(1.06f, 0.08f), "Next Email", NextRound, accent, true, 0.028f);
            _linksValue = Stepper(t, 0.33f, "Links", () => Change(-1, 0), () => Change(1, 0));
            _caps = Stepper(t, 0.22f, "CAPITAL words", () => Change(0, -1), () => Change(0, 1));
            MOUI.Label(t, new Vector3(mx, 0.11f, z2), "Neighbours (k)", 0.03f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Body);
            for (int i = 0; i < PatternExercise.AllowedK.Length; i++)
            {
                int k = PatternExercise.AllowedK[i];
                _kButtons.Add(MOUI.Button(t, new Vector3(0.5f + i * 0.15f, 0.11f, z2), new Vector2(0.13f, 0.08f), k.ToString(), () => SetK(k), accent, false, 0.034f));
            }
            _answer = MOUI.Label(t, new Vector3(mx, -0.03f, z2), "", 0.075f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            _explain = MOUI.Label(t, new Vector3(mx, -0.1f, z2), "", 0.03f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.05f);
            MOUI.Label(t, new Vector3(mx, -0.36f, z2),
                "The background colours show the model's answer for every possible email. Change k and watch the border move.",
                0.025f, MOUI.Dim, TextAnchor.UpperLeft, MOFont.Body, 1.05f);

            // ---- test the model ---------------------------------------------------------------------------
            const float rx = 1.03f;
            MOFactory.Quad(t, new Vector3(1.385f, -0.05f, z1), new Vector2(0.75f, 1.62f), MOMat.Flat(MOMat.Hex("#0c0c18")), "Test panel");
            MOUI.Label(t, new Vector3(rx, 0.74f, z2), "TEST THE MODEL", 0.028f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            MOUI.Button(t, new Vector3(1.385f, 0.645f, z2), new Vector2(0.69f, 0.09f), "Run Test on 8 New Emails", RunTest, accent, true, 0.028f);
            for (int i = 0; i < PatternData.Test.Length; i++)
                _testRows.Add(MOUI.Label(t, new Vector3(rx, 0.53f - i * 0.072f, z2), "", 0.021f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Body));
            _accuracy = MOUI.Label(t, new Vector3(rx, -0.07f, z2), "", 0.046f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Bold);
            _lesson = MOUI.Label(t, new Vector3(rx, -0.13f, z2), "", 0.021f, MOUI.Dim, TextAnchor.UpperLeft, MOFont.Body, 0.69f);

            _hint = MOUI.Label(t, new Vector3(mx, -0.5f, z2), "", 0.024f, MOUI.Warn, TextAnchor.UpperLeft, MOFont.Body, 1.05f);
            MOUI.Button(t, new Vector3(0.84f, -0.8f, z2), new Vector2(0.32f, 0.085f), "Hint", ShowHint, accent, false, 0.028f);
            MOUI.Button(t, new Vector3(1.2f, -0.8f, z2), new Vector2(0.32f, 0.085f), "Reset", ResetExercise, accent, false, 0.028f);
            MOUI.Button(t, new Vector3(1.56f, -0.8f, z2), new Vector2(0.32f, 0.085f), "How It Works", ToggleHelp, accent, false, 0.026f);

            _help = MOFactory.Empty("Help", t, new Vector3(-0.4f, 0f, z5 * 1.5f));
            MOUI.Card(_help.transform, Vector3.zero, new Vector2(2.3f, 1.25f), 0.05f, MOUI.PanelBg, accent);
            MOUI.Label(_help.transform, new Vector3(-1.05f, 0.5f, z2), "How this model learns", 0.06f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            MOUI.Label(_help.transform, new Vector3(-1.05f, 0.42f, z2),
                "1.  Every dot is a training email that a person already labelled normal or spam.\n" +
                "2.  Your email (the diamond) is described by two clues: links and CAPITAL words.\n" +
                "3.  The model finds the k training emails most similar to it and takes the majority answer.\n" +
                "4.  Testing uses 8 emails the model has never seen, to measure how often it is right.\n" +
                "5.  Small k follows single examples; larger k smooths the border. Neither is always better.\n\n" +
                "This method is called k-nearest neighbours. The emails are invented; real spam filters learn from millions of messages and many more clues, and they still make mistakes.",
                0.034f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 2.1f);
            MOUI.Button(_help.transform, new Vector3(0.9f, 0.5f, z2), new Vector2(0.28f, 0.09f), "Close", ToggleHelp, accent, false, 0.03f);
            _help.SetActive(false);

            Refresh();
        }

        static void Legend(Transform t, float x, float y, Material mat, string text)
        {
            MOFactory.Quad(t, new Vector3(x, y, MOUI.Z * 3f), Vector2.one * 0.045f, mat, "Legend mark");
            MOUI.Label(t, new Vector3(x + 0.04f, y, MOUI.Z * 2f), text, 0.022f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Body);
        }

        MOLabel Stepper(Transform t, float y, string name, System.Action minus, System.Action plus)
        {
            MOUI.Label(t, new Vector3(-0.1f, y, MOUI.Z * 2f), name, 0.03f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Body);
            _steppers.Add(MOUI.Button(t, new Vector3(0.5f, y, MOUI.Z * 2f), new Vector2(0.13f, 0.08f), "\u2212", minus, _accent, false, 0.04f));
            var value = MOUI.Label(t, new Vector3(0.65f, y, MOUI.Z * 2f), "", 0.045f, _accent, TextAnchor.MiddleCenter, MOFont.Display);
            _steppers.Add(MOUI.Button(t, new Vector3(0.8f, y, MOUI.Z * 2f), new Vector2(0.13f, 0.08f), "+", plus, _accent, false, 0.04f));
            return value;
        }

        // --------------------------------------------------------------------------------------------- actions

        void Guess(int label)
        {
            if (_mission.Completed || _mission.RoundAnswered) return;
            _mission.Predict(label);
            _app.Audio.Click();
            Refresh();
        }

        void NextRound()
        {
            if (!_mission.RoundAnswered) return;
            _mission.NextRound();
            if (_mission.Completed) _app.Audio.Win(); else _app.Audio.Tick();
            _hint.Set("");
            Refresh();
            _world.MissionChanged();
        }

        void ShowHint()
        {
            _app.Audio.Click();
            _hint.Set("Hint: " + _mission.NextHint());
        }

        void Example(int index)
        {
            if (!_mission.Completed) return;
            if (Exercise.UseExample(index)) { _app.Audio.Click(); Refresh(); }
        }

        void Change(int links, int caps)
        {
            if (!_mission.Completed) return;
            int l = Exercise.Links + links, c = Exercise.Caps + caps;
            if (l < 0 || l > PatternData.Max || c < 0 || c > PatternData.Max) { _app.Audio.Bad(); return; }
            if (links != 0) Exercise.SetLinks(l);
            if (caps != 0) Exercise.SetCaps(c);
            _app.Audio.Tick();
            Refresh();
        }

        void SetK(int k)
        {
            if (k == Exercise.K) return;
            Exercise.SetK(k);
            _app.Audio.Click();
            Refresh();
        }

        void RunTest()
        {
            Exercise.RunTest();
            _app.Audio.Win();
            Refresh();
        }

        public void ResetExercise()
        {
            _mission.Reset();
            if (_help != null) _help.SetActive(false);
            if (_hint != null) _hint.Set("");
            Refresh();
            _world.MissionChanged();
        }

        void ToggleHelp()
        {
            _app.Audio.Click();
            _help.SetActive(!_help.activeSelf);
        }

        // --------------------------------------------------------------------------------------------- drawing

        void Refresh()
        {
            var ex = Exercise;
            var model = ex.Model;
            bool free = _mission.Completed;                    // after the rounds: explore freely
            bool reveal = free || _mission.RoundAnswered;      // before the learner predicts, the model's answer stays hidden
            var normalCell = MOMat.Flat(NormalCell);
            var spamCell = MOMat.Flat(SpamCell);
            var neutral = MOMat.Flat(NeutralCell);
            for (int x = 0; x <= PatternData.Max; x++)
                for (int y = 0; y <= PatternData.Max; y++)
                    _cells[x, y].sharedMaterial = !reveal ? neutral : model.Predict(x, y).Label == 1 ? spamCell : normalCell;

            var p = ex.Current;
            var q = Plot(ex.Links, ex.Caps, MOUI.Z * 4f);
            _query.localPosition = q;
            for (int i = 0; i < _links.Count; i++)
            {
                bool on = reveal && i < p.Neighbours.Count;
                _links[i].enabled = on;
                if (!on) continue;
                var n = PatternData.Training[p.Neighbours[i].Index];
                var c = n.Label == 1 ? SpamColor : NormalColor;
                _links[i].startColor = c;
                _links[i].endColor = c;
                _links[i].SetPosition(0, new Vector3(q.x, q.y, MOUI.Z * 3.5f));
                _links[i].SetPosition(1, Plot(n.Links, n.Caps, MOUI.Z * 3.5f));
            }

            _subject.Set(ex.Example >= 0 ? "“" + PatternData.Examples[ex.Example].Subject + "”" : "Your own email");
            _round.Set(free ? "YOUR EMAIL: change it and explore" : "ROUND " + (_mission.Round + 1) + " OF " + _mission.Rounds + ": what is this email?");
            for (int i = 0; i < _examples.Count; i++)
            {
                _examples[i].gameObject.SetActive(free);
                _examples[i].SetSelected(i == ex.Example);
            }
            _guessNormal.gameObject.SetActive(!free);
            _guessSpam.gameObject.SetActive(!free);
            _guessNormal.SetSelected(_mission.Guess == 0);
            _guessSpam.SetSelected(_mission.Guess == 1);
            _next.gameObject.SetActive(!free && _mission.RoundAnswered);
            _next.SetText(_mission.Round >= _mission.Rounds - 1 ? "Finish the Rounds" : "Next Email");
            foreach (var b in _steppers) b.SetEnabled(free);
            for (int i = 0; i < _kButtons.Count; i++) _kButtons[i].SetSelected(PatternExercise.AllowedK[i] == ex.K);
            _linksValue.Set(ex.Links.ToString());
            _caps.Set(ex.Caps.ToString());
            _answer.Set(reveal ? PatternData.Classes[p.Label].ToUpperInvariant() : "?");
            _answer.Color = !reveal ? MOUI.Dim : p.Label == 1 ? SpamColor : NormalColor;
            _explain.Set(free ? ex.Explain(p) : _mission.RoundAnswered ? _mission.Feedback : "Make your own prediction first. Then the model shows its answer and its reasons.");

            var r = ex.Report;
            for (int i = 0; i < _testRows.Count; i++)
            {
                var s = PatternData.Test[i];
                _testMarks[i].SetActive(r != null);
                if (r == null) { _testRows[i].Set(""); continue; }
                bool ok = r.Right[i];
                string said = PatternData.Classes[r.Predictions[i].Label].ToLowerInvariant();
                string truth = PatternData.Classes[s.Label].ToLowerInvariant();
                _testRows[i].Set((ok ? "✓  " : "✗  ") + Trim(s.Subject, 27) + "\n     model: " + said + "   real: " + truth);
                _testRows[i].Color = ok ? MOUI.Ink : MOUI.Bad;
                _testMarks[i].GetComponent<MeshRenderer>().sharedMaterial = MOMat.Glow(ok ? (s.Label == 1 ? SpamColor : NormalColor) : MOUI.Bad, MOMat.Tex("ring"), 3111);
            }
            if (r == null)
            {
                _accuracy.Set("");
                _lesson.Set("Training: the model learns from 25 labelled emails.\nTesting: it is checked on 8 emails it has never seen. Press Run Test.");
            }
            else
            {
                _accuracy.Set(r.Correct + " of " + r.Total + " correct");
                _accuracy.Color = r.Correct == r.Total ? MOUI.Good : MOUI.Ink;
                _lesson.Set("With k = " + ex.K + " the model got " + r.Correct + " of " + r.Total + " new emails right. Red rings on the plot are its mistakes. Try another k: accuracy is measured, not promised.");
            }
        }

        static string Trim(string s, int max) { return s.Length <= max ? s : s.Substring(0, max - 1) + "…"; }
    }
}

using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// The shared frame of every mission station: number and title, the objective, a content area the mission fills,
    /// a status line, Hint and Reset, and a COMPLETE mark with the takeaway. Subclasses build their own controls in
    /// <see cref="BuildContent"/> and redraw them from the mission's state in <see cref="Refresh"/>.
    /// </summary>
    public abstract class MissionPanel : MonoBehaviour
    {
        public const float W = 3.2f, H = 1.9f;
        /// <summary>The content area subclasses may use (panel units).</summary>
        protected const float Left = -1.5f, Right = 1.5f, Top = 0.6f, Bottom = -0.6f;

        public Mission Mission { get; private set; }
        protected MOApp App;
        protected WorldBase World;
        protected Color Accent;
        protected float Z1, Z2, Z3;
        MOLabel _status, _hint, _badge;

        public void Init(MOApp app, WorldBase world, Color accent, int number, Mission mission)
        {
            App = app; World = world; Accent = accent; Mission = mission;
            Z1 = MOUI.Z; Z2 = MOUI.Z * 2f; Z3 = MOUI.Z * 3f;
            var t = transform;
            MOFactory.Box(t, new Vector3(0f, 0f, 0.03f), new Vector3(W + 0.06f, H + 0.06f, 0.05f), Kit.Plastic, "Bezel");
            MOFactory.Quad(t, Vector3.zero, new Vector2(W, H), MOMat.Flat(MOMat.Hex("#07090f")), "Screen");
            MOUI.Label(t, new Vector3(Left, 0.87f, Z1), "MISSION " + number, 0.034f, accent, TextAnchor.MiddleLeft, MOFont.Mono);
            MOUI.Label(t, new Vector3(Left + 0.42f, 0.87f, Z1), mission.Title, 0.062f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            _badge = MOUI.Label(t, new Vector3(Right, 0.87f, Z1), "", 0.04f, MOUI.Good, TextAnchor.MiddleRight, MOFont.Bold);
            MOUI.Label(t, new Vector3(Left, 0.8f, Z1), mission.Objective, 0.034f, MOUI.Dim, TextAnchor.UpperLeft, MOFont.Body, W - 0.2f);
            MOUI.Rule(t, new Vector3(0f, 0.665f, Z1), W - 0.12f, MOUI.PanelEdge, 0.004f);

            MOUI.Rule(t, new Vector3(0f, -0.655f, Z1), W - 0.12f, MOUI.PanelEdge, 0.004f);
            _status = MOUI.Label(t, new Vector3(Left, -0.69f, Z1), "", 0.036f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Bold, 2.25f);
            MOUI.Button(t, new Vector3(1.0f, -0.74f, Z2), new Vector2(0.3f, 0.09f), "Hint", ShowHint, accent, false, 0.03f);
            MOUI.Button(t, new Vector3(1.34f, -0.74f, Z2), new Vector2(0.3f, 0.09f), "Reset", ResetMission, accent, false, 0.03f);
            _hint = MOUI.Label(t, new Vector3(Left, -0.84f, Z1), "", 0.028f, MOUI.Warn, TextAnchor.UpperLeft, MOFont.Body, W - 0.2f);

            BuildContent(t);
            Refresh();
            UpdateBadge();
        }

        /// <summary>Builds the mission's own controls inside the content area.</summary>
        protected abstract void BuildContent(Transform t);

        /// <summary>Redraws the controls from the mission's current state.</summary>
        public abstract void Refresh();

        protected void Status(string text, Color color)
        {
            _status.Set(text);
            _status.Color = color;
        }

        protected void Status(string text) { Status(text, MOUI.Ink); }

        /// <summary>Call after any learner action: redraws, updates the COMPLETE mark and tells the world.</summary>
        protected void Changed()
        {
            bool was = _badge.Text.Length > 0;
            Refresh();
            UpdateBadge();
            if (Mission.Completed && !was)
            {
                App.Audio.Win();
                Status("Mission complete. " + Mission.Takeaway, MOUI.Good);
            }
            World.MissionChanged();
        }

        /// <summary>Redraws everything after the mission was changed from outside this panel.</summary>
        public void Redraw()
        {
            Refresh();
            UpdateBadge();
        }

        void UpdateBadge()
        {
            _badge.Set(Mission.Completed ? "COMPLETE  ✓" : "");
        }

        void ShowHint()
        {
            App.Audio.Click();
            _hint.Set("Hint: " + Mission.NextHint());
        }

        public void ResetMission()
        {
            Mission.Reset();
            _hint.Set("");
            Status("");
            OnReset();
            Refresh();
            UpdateBadge();
            World.MissionChanged();
        }

        /// <summary>Extra clean-up for a subclass when the mission is reset.</summary>
        protected virtual void OnReset() { }

        // ------------------------------------------------------------------------------------- small builders

        /// <summary>Smallest letter height on a mission panel (readability in the headset at the stand distance).</summary>
        public const float MinText = 0.025f;

        protected MOLabel Text(Vector3 pos, string text, float height, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, MOFont font = MOFont.Body, float wrap = 0f)
        {
            return MOUI.Label(transform, pos, text, Mathf.Max(height, MinText), color, anchor, font, wrap);
        }

        protected MOButton Button(Vector3 pos, Vector2 size, string text, System.Action onPress, bool primary = false, float textHeight = 0f)
        {
            return MOUI.Button(transform, pos, size, text, onPress, Accent, primary, textHeight);
        }

        protected GameObject Block(Vector3 pos, Vector2 size, Color color)
        {
            return MOFactory.Quad(transform, pos, size, MOMat.Flat(color), "Block");
        }

        protected static string Cut(string s, int max)
        {
            return s.Length <= max ? s : s.Substring(0, max - 1) + "…";
        }
    }
}

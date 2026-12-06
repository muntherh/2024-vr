using System.Collections;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// The observatory's portal: a rounded threshold with depth, a thin light trim, and a window that shows the
    /// destination. The window is a framed preview display fed by one camera standing at the destination's arrival
    /// point (it shifts a little with the visitor's head, which gives depth) — it is a single image, not a
    /// stereo-correct see-through portal. Travel itself is a short fade.
    /// </summary>
    public class Portal : MonoBehaviour
    {
        public const float FrameW = 1.5f, FrameH = 2.35f, WindowW = 1.3f, WindowH = 2.15f, CenterY = 1.235f;

        public enum Look { Dormant, Preparing, Ready, Failed }

        public Look State { get; private set; }

        Material _windowMat, _trimMat, _glowMat;
        MOLabel _dest, _name, _status, _sub;
        MOButton _action;
        MOTarget _window;
        Color _accent = Color.white;
        bool _hover;
        System.Action _onEnter, _onRetry;
        Transform _visual;

        public void Build(System.Action onEnter, System.Action onRetry, System.Action onHover)
        {
            _onEnter = onEnter;
            _onRetry = onRetry;
            var t = transform;
            MOFactory.Box(t, new Vector3(0f, 0.03f, 0.02f), new Vector3(1.9f, 0.06f, 0.62f), MOMat.Lit(MOMat.Hex("#131a2b"), 0.6f, 0.5f), "Plinth");
            MOFactory.Box(t, new Vector3(0f, 0.062f, -0.2f), new Vector3(1.5f, 0.006f, 0.02f), MOMat.Flat(MOMat.Hex("#2a3a5e")), "Plinth line");

            _visual = MOFactory.Empty("Threshold", t, new Vector3(0f, CenterY, 0f)).transform;
            MOFactory.Node("Frame", _visual, Vector3.zero, Vector3.one,
                MOMesh.RoundedFrame(FrameW, FrameH, 0.3f, WindowW + 0.05f, WindowH + 0.05f, 0.225f, 0.18f),
                MOMat.Lit(MOMat.Hex("#1b2436"), 0.72f, 0.85f));

            _trimMat = MOMat.Own(MOMat.Flat(Color.white));
            MOFactory.Node("Trim", _visual, new Vector3(0f, 0f, -0.088f), Vector3.one,
                MOMesh.RoundedFrame(WindowW + 0.05f, WindowH + 0.05f, 0.225f, WindowW, WindowH, 0.2f, 0.014f), _trimMat);

            _windowMat = MOMat.Own(MOMat.Flat(Color.white));
            var window = MOFactory.Node("Window", _visual, new Vector3(0f, 0f, 0.03f), Vector3.one, MOMesh.RoundedRect(WindowW, WindowH, 0.2f, 8), _windowMat);
            _window = MOTarget.Add(window, () => { if (State == Look.Ready && _onEnter != null) _onEnter(); }, new Vector3(WindowW, WindowH, 0.02f));
            _window.HoverScale = 1f;
            _window.OnHover = on =>
            {
                _hover = on;
                ApplyColors();
                if (on && State == Look.Ready && onHover != null) onHover();
            };

            _glowMat = MOMat.Own(MOMat.Glow(Color.white, MOMat.Tex("glow"), 2900));
            MOFactory.Quad(_visual, new Vector3(0f, 0f, 0.3f), new Vector2(3f, 3.9f), _glowMat, "Glow");
            var mist = MOFactory.Quad(t, new Vector3(0f, 0.07f, -0.35f), new Vector2(2.2f, 1.1f), _glowMat, "Mist");
            mist.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            float top = CenterY + FrameH * 0.5f;
            _objective = MOUI.Label(t, new Vector3(0f, top + 0.62f, 0f), "", 0.04f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Body, 2.1f);
            _meta = MOUI.Label(t, new Vector3(0f, top + 0.44f, 0f), "", 0.042f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Mono);
            _dest = MOUI.Label(t, new Vector3(0f, top + 0.3f, 0f), "", 0.05f, Color.white, TextAnchor.MiddleCenter, MOFont.Mono);
            _name = MOUI.Label(t, new Vector3(0f, top + 0.16f, 0f), "", 0.1f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Display, 1.9f);
            _status = MOUI.Label(_visual, new Vector3(0f, 0.12f, -0.01f), "", 0.062f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Bold, WindowW - 0.2f);
            _sub = MOUI.Label(_visual, new Vector3(0f, -0.1f, -0.01f), "", 0.04f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Body, WindowW - 0.2f);
            _action = MOUI.Button(_visual, new Vector3(0f, -FrameH * 0.5f + 0.34f, -0.1f), new Vector2(0.96f, 0.13f), "Enter", Act, Color.white, true, 0.048f);
            _action.gameObject.SetActive(false);
        }

        void Act()
        {
            if (State == Look.Ready && _onEnter != null) _onEnter();
            else if (State == Look.Failed && _onRetry != null) _onRetry();
        }

        GameDefinition _game;
        MOLabel _meta, _objective;

        /// <summary>The game this portal leads to (its title, specialization, time, level, players and objective are shown).</summary>
        public void SetGame(GameDefinition game) { _game = game; }

        void Caption(MajorDefinition major, int index)
        {
            _accent = MOMat.Hex(major.Accent);
            _dest.Set(Loc.Title(major).ToUpperInvariant());
            _dest.Color = _accent;
            if (_game == null)
            {
                _name.Set(major.Title.ToUpperInvariant());
                _meta.Set("");
                _objective.Set("");
            }
            else
            {
                _name.Set(Loc.Title(_game).ToUpperInvariant());
                string minutes = _game.HasModes ? _game.Minutes + " / " + _game.MinutesFull : _game.Minutes;
                string level = Loc.T(_game.Difficulty == 1 ? "game.diff1" : _game.Difficulty == 2 ? "game.diff2" : "game.diff3");
                _meta.Set(minutes + " " + Loc.T("game.minutes") + "  ·  " + level + "  ·  " + Loc.T(_game.Players == Players.Solo ? "game.solo" : "game.two"));
                _objective.Set(Loc.Objective(_game));
            }
            _action.SetAccent(_accent);
        }

        public void ShowDormant(MajorDefinition major, int index)
        {
            State = Look.Dormant;
            Caption(major, index);
            _windowMat.mainTexture = null;
            _status.Set(major.WorldName);
            _sub.Set("This world's interior is still being built. Its planet and study guide are ready to explore from orbit.");
            _action.gameObject.SetActive(false);
            ApplyColors();
        }

        public void ShowPreparing(MajorDefinition major, int index, float progress)
        {
            State = Look.Preparing;
            Caption(major, index);
            _windowMat.mainTexture = null;
            _status.Set("Preparing your destination…");
            _sub.Set(Mathf.RoundToInt(Mathf.Clamp01(progress) * 100f) + "% of " + major.WorldName + " built");
            _action.gameObject.SetActive(false);
            ApplyColors();
        }

        public void ShowReady(MajorDefinition major, int index, Texture preview)
        {
            State = Look.Ready;
            Caption(major, index);
            _windowMat.mainTexture = preview;
            _status.Set("");
            _sub.Set("");
            _action.SetText(_game != null ? Loc.T("game.enter") + ": " + Loc.Title(_game) : major.EnterLabel);
            _action.gameObject.SetActive(true);
            ApplyColors();
        }

        public void ShowFailed(MajorDefinition major, int index, string message)
        {
            State = Look.Failed;
            Caption(major, index);
            _windowMat.mainTexture = null;
            _status.Set("This world could not be prepared.");
            _sub.Set(message + "\nYou can try again, or keep exploring from orbit.");
            _action.SetText("Try Again");
            _action.gameObject.SetActive(true);
            ApplyColors();
        }

        void ApplyColors()
        {
            bool live = State == Look.Ready;
            _windowMat.color = live ? Color.white : MOMat.Hex("#050a16");
            float trim = live ? (_hover ? 1.35f : 1f) : State == Look.Preparing ? 0.6f : 0.3f;
            var c = _accent * trim;
            if (live && _hover) c = Color.Lerp(_accent, Color.white, 0.45f);
            c.a = 1f;
            _trimMat.color = c;
            _glowMat.color = new Color(_accent.r, _accent.g, _accent.b, live ? (_hover ? 0.5f : 0.36f) : 0.14f);
        }

        /// <summary>The gentle emphasis before travel: the threshold comes forward a little. The visitor's view is never moved.</summary>
        public IEnumerator Emphasis()
        {
            float seconds = MOTween.ReducedMotion ? 0f : 0.55f, t = 0f;
            var glow = _glowMat.color;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = MOTween.Ease(MOEase.InOut, t / seconds);
                _visual.localScale = Vector3.one * Mathf.Lerp(1f, 1.06f, k);
                _visual.localPosition = new Vector3(0f, CenterY, Mathf.Lerp(0f, -0.12f, k));
                _glowMat.color = new Color(glow.r, glow.g, glow.b, Mathf.Lerp(glow.a, 0.75f, k));
                yield return null;
            }
        }

        public void ResetPose()
        {
            _visual.localScale = Vector3.one;
            _visual.localPosition = new Vector3(0f, CenterY, 0f);
            ApplyColors();
        }
    }
}

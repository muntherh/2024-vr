using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// The opening (about 20 seconds), staged inside the hub in front of the visitor. The headset keeps full head
    /// tracking: nothing moves the camera; the scene itself changes. Beats: the club emblem powers on → the five
    /// specialization worlds rise → the central mystery (the blank phrase, six unknown letters, the crate) → a
    /// holographic glimpse of the corrupted maze → the title and an invitation to choose a world. Any select press
    /// skips to the end; Replay Intro runs it again from the hub. It needs no video file, so it cannot fail to load.
    /// </summary>
    public class HubIntro : MonoBehaviour
    {
        Transform _emblem, _cipher, _maze, _title, _caption;
        MOLabel _captionText, _skip;
        readonly List<Transform> _tokens = new List<Transform>();
        Material _ring, _mazeMat;
        bool _built, _skipRequested;

        public bool Playing { get; private set; }

        void Build()
        {
            _built = true;
            var accent = MOMat.Hex("#22d3b0");
            var root = transform;
            root.localPosition = new Vector3(0f, 0f, 0f);

            _emblem = MOFactory.Empty("Emblem", root, new Vector3(0f, 1.65f, 3f)).transform;
            MOFactory.Quad(_emblem, Vector3.zero, Vector2.one * 0.9f, MOMat.Glow(Color.white, MOMat.Tex("club")), "Club emblem");
            _ring = MOMat.Own(MOMat.Glow(new Color(accent.r, accent.g, accent.b, 0f), null, 3020));
            MOFactory.Node("Ring", _emblem, new Vector3(0f, 0f, 0.01f), Vector3.one, MOMesh.Annulus(0.58f, 0.62f, 96), _ring).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            MOUI.Label(_emblem, new Vector3(0f, -0.62f, 0f), "CIS  ·  SCIENTIFIC CLUB", 0.07f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);

            // the central mystery: the blank phrase, six unknown letters, the crate
            _cipher = MOFactory.Empty("Cipher", root, new Vector3(0f, 1.7f, 3.2f)).transform;
            MOUI.Label(_cipher, new Vector3(0f, 0.35f, 0f), "_ _ _ _ _ _   THE SYSTEM", 0.16f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Display);
            for (int i = 0; i < 6; i++)
            {
                var t = MOFactory.Empty("~Token", _cipher, new Vector3(-0.75f + i * 0.3f, 0f, 0f)).transform;
                MOFactory.Box(t, Vector3.zero, Vector3.one * 0.16f, MOMat.Lit(MOMat.Hex("#0c1424"), 0.8f, 0.6f), "Cube");
                MOUI.Label(t, new Vector3(0f, 0f, -0.09f), "?", 0.12f, accent, TextAnchor.MiddleCenter, MOFont.Display);
                _tokens.Add(t);
            }
            var crate = MOFactory.Empty("Crate", _cipher, new Vector3(0f, -0.62f, 0.2f)).transform;
            MOFactory.Box(crate, Vector3.zero, new Vector3(0.9f, 0.42f, 0.5f), MOMat.Lit(MOMat.Hex("#151c2a"), 0.6f, 0.7f), "Body");
            MOFactory.Box(crate, new Vector3(0f, -0.08f, -0.252f), new Vector3(0.86f, 0.025f, 0.005f), MOMat.Flat(accent), "Strip");
            MOFactory.Quad(crate, new Vector3(0f, 0.06f, -0.253f), Vector2.one * 0.18f, MOMat.Glow(Color.white, MOMat.Tex("club")), "Emblem");

            // a holographic model of the labyrinth, built from the same layout as the game
            _maze = MOFactory.Empty("Maze hologram", root, new Vector3(0f, 1.35f, 3.3f)).transform;
            _mazeMat = MOMat.Own(MOMat.Glow(new Color(1f, 0.3f, 0.42f, 0.55f), null, 3015));
            var model = MOFactory.Empty("Model", _maze, Vector3.zero).transform;
            model.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            var rows = MazeLayout.Default;
            float s = 0.085f;
            for (int gy = 0; gy < rows.Length; gy++)
                for (int gx = 0; gx < rows[gy].Length; gx++)
                {
                    char ch = rows[gy][gx];
                    if (ch != '#' && ch != 'D') continue;
                    bool alongX = gx % 2 == 1, alongZ = gy % 2 == 1;
                    var pos = new Vector3((gx - 9) * s * 0.5f, 0.03f, (9 - gy) * s * 0.5f);
                    MOFactory.Box(model, pos, new Vector3(alongX ? s : 0.008f, 0.06f, alongZ ? s : 0.008f), _mazeMat, "Wall");
                }
            MOFactory.Node("Floor", model, Vector3.zero, Vector3.one, MOMesh.Disc(48, 1f), MOMat.Glow(new Color(0.13f, 0.83f, 0.69f, 0.12f), null, 3014));

            _title = MOFactory.Empty("Title", root, new Vector3(0f, 1.75f, 3.4f)).transform;
            MOUI.Label(_title, new Vector3(0f, 0.18f, 0f), Loc.T("hub.title"), 0.32f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Display);
            MOUI.Label(_title, new Vector3(0f, -0.08f, 0f), Loc.T("hub.subtitle").ToUpperInvariant(), 0.11f, accent, TextAnchor.MiddleCenter, MOFont.Mono);
            MOUI.Label(_title, new Vector3(0f, -0.3f, 0f), Loc.T("intro.enter"), 0.07f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Body);

            _caption = MOFactory.Empty("Caption", root, new Vector3(0f, 0.85f, 3f)).transform;
            _captionText = MOUI.Label(_caption, Vector3.zero, "", 0.07f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Body);
            _skip = MOUI.Label(_caption, new Vector3(0f, -0.14f, 0f), "", 0.045f, MOUI.Faint, TextAnchor.MiddleCenter, MOFont.Body);
            foreach (var t in new[] { _emblem, _cipher, _maze, _title }) t.gameObject.SetActive(false);
        }

        /// <summary>Plays the opening. During it the hub's panel and portal step aside; any select press skips.</summary>
        public IEnumerator Play(MOApp app, bool replay)
        {
            if (!_built) Build();
            if (Playing) yield break;
            Playing = true;
            _skipRequested = false;
            app.Orbit.SetPanelsVisible(false);
            _skip.Set(Loc.T("intro.skip"));
            _caption.gameObject.SetActive(true);

            // 1. the emblem powers on
            yield return Beat(app, _emblem, 3f, "", k =>
            {
                _ring.color = new Color(0.13f, 0.83f, 0.69f, Mathf.Clamp01(k * 2f) * 0.9f);
                _emblem.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, MOTween.Ease(MOEase.Out, Mathf.Clamp01(k * 1.5f)));
            }, () => app.Audio.PowerUp());

            // 2. the five worlds rise (the real planets of the hub)
            if (!_skipRequested)
            {
                app.Orbit.PlayReveal();
                yield return Beat(app, null, 4f, "Five specializations. Five worlds.", null, null);
            }

            // 3. the mystery
            yield return Beat(app, _cipher, 4.5f, "Six letters are missing. Recover them.", k =>
            {
                for (int i = 0; i < _tokens.Count; i++)
                {
                    float local = Mathf.Clamp01(k * 2f - i * 0.12f);
                    _tokens[i].localScale = Vector3.one * MOTween.Ease(MOEase.Out, local);
                    _tokens[i].localRotation = Quaternion.Euler(0f, k * 120f + i * 20f, 0f);
                }
            }, () => app.Audio.Pickup());

            // 4. the corrupted maze
            yield return Beat(app, _maze, 4f, "Something has corrupted the facility.", k =>
            {
                _maze.localRotation = Quaternion.Euler(0f, k * 70f - 35f, 0f);
                _mazeMat.color = new Color(1f, 0.3f, 0.42f, 0.35f + 0.25f * Mathf.PingPong(k * 6f, 1f));
            }, () => app.Audio.TelegraphAt(_maze.position));

            // 5. title
            yield return Beat(app, _title, 3.5f, "", k => _title.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, MOTween.Ease(MOEase.Out, k)), () => app.Audio.Win());

            foreach (var t in new[] { _emblem, _cipher, _maze, _title }) t.gameObject.SetActive(false);
            _caption.gameObject.SetActive(false);
            app.Orbit.SetPanelsVisible(true);
            app.Orbit.Restore();
            if (!replay || !_skipRequested) app.Orbit.PlayPanelsIn();
            Playing = false;
        }

        /// <summary>One beat: shows an element, animates it for a few seconds unless skipped, then hides it.</summary>
        IEnumerator Beat(MOApp app, Transform element, float seconds, string caption, System.Action<float> step, System.Action start)
        {
            if (_skipRequested) yield break;
            if (element != null) element.gameObject.SetActive(true);
            _captionText.Set(caption);
            if (start != null) start();
            float t = 0f;
            if (MOTween.ReducedMotion) seconds *= 0.6f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                if (step != null) step(Mathf.Clamp01(t / seconds));
                if (t > 0.4f && app.Rig.PressedThisFrame) { _skipRequested = true; break; }
                yield return null;
            }
            if (step != null) step(1f);
            if (element != null && element != _title) element.gameObject.SetActive(false);
        }
    }
}

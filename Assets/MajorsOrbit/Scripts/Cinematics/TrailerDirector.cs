using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// Desktop-only trailer capture. F9 plays the promotional sequence through the real game worlds with a separate
    /// cinematic camera (never the headset view); F10 plays the same sequence framed for a 9:16 portrait Game view.
    /// Record it with Unity Recorder (Window ▸ General ▸ Recorder ▸ Recorder Window, Movie, Game View, 30 fps): see
    /// Cinematics/CAPTURE.md. Every shot shows geometry, props and logos that exist in the game; staged moments use the
    /// game's own objects (<see cref="CipherLabyrinth.Showcase"/>). Titles are kept minimal. Esc stops.
    /// </summary>
    public class TrailerDirector : MonoBehaviour
    {
        MOApp _app;
        Camera _cam;
        Transform _overlay;
        MOLabel _title, _sub;
        bool _running;
        Coroutine _routine;

        struct Shot
        {
            public string World;           // null = hub
            public Vector3 From, To, Look; // world-local
            public float Seconds;
            public string Title, Sub;
            public int Stage;              // labyrinth showcase step, -1 none
            public bool UsePreview;        // start from the world's own preview spot
        }

        public void Init(MOApp app) { _app = app; }

        void Update()
        {
            if (_app == null || _app.Rig == null || _app.Rig.XrActive) return;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            if (!_running && kb.f9Key.wasPressedThisFrame) _routine = StartCoroutine(Play(false));
            if (!_running && kb.f10Key.wasPressedThisFrame) _routine = StartCoroutine(Play(true));
            if (_running && kb.escapeKey.wasPressedThisFrame) Stop();
        }

        List<Shot> Shots()
        {
            var cyber = MajorCatalog.CyberSecurity;
            return new List<Shot>
            {
                new Shot { From = new Vector3(0f, 0.95f, 0.9f), To = new Vector3(0f, 0.85f, 1.45f), Look = new Vector3(0f, 0.72f, 2.2f), Seconds = 4f, Stage = -1 },
                new Shot { From = new Vector3(0f, 1.6f, -1.6f), To = new Vector3(0f, 1.75f, -0.2f), Look = new Vector3(0f, 3.2f, 9f), Seconds = 5f, Title = "MAJORS ORBIT", Sub = "Five specializations. Five worlds.", Stage = -1 },
                new Shot { World = MajorCatalog.NetworkComputing, UsePreview = true, Seconds = 2f, Title = "NETWORKING", Stage = -1 },
                new Shot { World = cyber, UsePreview = true, Seconds = 2f, Title = "CYBERSECURITY", Stage = -1 },
                new Shot { World = MajorCatalog.DataScienceAI, UsePreview = true, Seconds = 2f, Title = "ARTIFICIAL INTELLIGENCE", Stage = -1 },
                new Shot { World = MajorCatalog.SoftwareEngineering, UsePreview = true, Seconds = 2f, Title = "SOFTWARE ENGINEERING", Stage = -1 },
                new Shot { World = MajorCatalog.InformationSystems, UsePreview = true, Seconds = 2f, Title = "INFORMATION SYSTEMS", Stage = -1 },
                // the labyrinth: the east corridor toward a station beacon
                new Shot { World = GameCatalog.Labyrinth, From = new Vector3(12f, 1.6f, -11f), To = new Vector3(12f, 1.6f, -6.5f), Look = new Vector3(10f, 2.4f, 2f), Seconds = 4f, Title = "THE CIPHER LABYRINTH", Stage = 0 },
                // station 1, seen from the corridor
                new Shot { World = GameCatalog.Labyrinth, From = new Vector3(0.4f, 1.62f, -6f), To = new Vector3(-0.8f, 1.6f, -6f), Look = new Vector3(-4.3f, 1.55f, -6f), Seconds = 3f, Sub = "Solve security challenges to recover the letters.", Stage = -1 },
                new Shot { World = GameCatalog.Labyrinth, From = new Vector3(2.2f, 1.75f, 12.4f), To = new Vector3(0.8f, 1.7f, 12f), Look = new Vector3(-4.3f, 1.6f, 12f), Seconds = 3.5f, Sub = "Decode the phrase.", Stage = -1 },
                new Shot { World = GameCatalog.Labyrinth, From = new Vector3(-0.6f, 1.45f, 11.2f), To = new Vector3(-1.3f, 1.35f, 11.6f), Look = new Vector3(-2.85f, 1.25f, 12f), Seconds = 4f, Stage = 1 },
                new Shot { World = GameCatalog.Labyrinth, From = new Vector3(0f, 1.7f, -7.4f), To = new Vector3(0f, 1.6f, -8.2f), Look = new Vector3(0f, 1.1f, -11.5f), Seconds = 4f, Sub = "Then find your way out.", Stage = 2 },
                new Shot { World = GameCatalog.Partners, UsePreview = true, Seconds = 3f, Title = "CIPHER PARTNERS", Sub = "Play together: one sees the vault, one holds the codebook.", Stage = -1 },
                new Shot { From = new Vector3(0f, 1.7f, -0.6f), To = new Vector3(0f, 1.8f, 0.4f), Look = new Vector3(0f, 4.6f, 10.5f), Seconds = 4.5f, Title = "MAJORS ORBIT · THE CIPHER PROTOCOL", Sub = "CIS · Scientific Club, UTAS Muscat\nBuilt by Munther Al-Harasi", Stage = -1 },
            };
        }

        IEnumerator Play(bool portrait)
        {
            _running = true;
            BuildCamera(portrait);
            var shots = Shots();
            // build every world the sequence needs first, so no shot waits on loading
            foreach (var s in shots)
                if (s.World != null)
                {
                    var w = _app.WorldByKey(s.World);
                    if (w != null) yield return _app.EnsureBuilt(w);
                }
            foreach (var s in shots) yield return ShotRoutine(s, portrait);
            Stop();
        }

        IEnumerator ShotRoutine(Shot s, bool portrait)
        {
            WorldBase world = s.World == null ? null : _app.WorldByKey(s.World);
            if (s.World != null && world == null) yield break;
            _app.ShowForCapture(world);
            var lab = world as CipherLabyrinth;
            if (lab != null && s.Stage >= 0) lab.Showcase(s.Stage);
            var root = world != null ? world.transform : _app.transform;
            Vector3 from = s.From, to = s.To, look = s.Look;
            if (s.UsePreview && world != null)
            {
                var fwd = Quaternion.Euler(0f, world.PreviewYaw, 0f) * Vector3.forward;
                from = world.PreviewLocal - fwd * 0.4f;
                to = world.PreviewLocal + fwd * 0.9f;
                look = world.PreviewLocal + fwd * 6f + Vector3.down * 0.2f;
            }
            _title.Set(s.Title ?? "");
            _sub.Set(s.Sub ?? "");
            float t = 0f;
            while (t < s.Seconds && _running)
            {
                t += Time.deltaTime;
                float k = MOTween.Ease(MOEase.InOut, t / s.Seconds);
                var p = root.TransformPoint(Vector3.Lerp(from, to, k));
                var l = root.TransformPoint(look);
                _cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation((l - p).normalized, Vector3.up));
                // gentle text fade in and out (never a hard cut on words)
                float a = Mathf.Clamp01(t / 0.5f) * Mathf.Clamp01((s.Seconds - t) / 0.5f);
                _title.Color = new Color(1f, 1f, 1f, a);
                _sub.Color = new Color(0.62f, 0.69f, 0.8f, a);
                yield return null;
            }
        }

        void BuildCamera(bool portrait)
        {
            if (_cam == null)
            {
                var go = new GameObject("Trailer Camera");
                go.transform.SetParent(transform, false);
                _cam = go.AddComponent<Camera>();
                _cam.depth = 100f;
                _cam.nearClipPlane = 0.05f;
                _cam.farClipPlane = 600f;
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = MOMat.Hex("#02040b");
                _cam.stereoTargetEye = StereoTargetEyeMask.None;
                _cam.cullingMask &= ~(1 << MORig.FadeLayer);
                if (_app.Post != null) _app.Post.EnableOn(_cam);
                _overlay = MOFactory.Empty("Titles", _cam.transform, new Vector3(0f, -0.3f, 1.2f)).transform;
                _overlay.localRotation = Quaternion.identity;
            }
            _cam.gameObject.SetActive(true);
            _cam.fieldOfView = portrait ? 68f : 48f;
            for (int i = _overlay.childCount - 1; i >= 0; i--) Destroy(_overlay.GetChild(i).gameObject);
            float width = portrait ? 0.7f : 1.6f;
            _overlay.localPosition = portrait ? new Vector3(0f, -0.42f, 1.2f) : new Vector3(0f, -0.3f, 1.2f);
            _title = MOUI.Label(_overlay, new Vector3(0f, 0.04f, 0f), "", portrait ? 0.055f : 0.06f, Color.white, TextAnchor.MiddleCenter, MOFont.Display, width);
            _sub = MOUI.Label(_overlay, new Vector3(0f, -0.04f, 0f), "", portrait ? 0.03f : 0.032f, MOUI.Dim, TextAnchor.UpperCenter, MOFont.Body, width);
        }

        void Stop()
        {
            _running = false;
            if (_cam != null) _cam.gameObject.SetActive(false);
            if (_app != null && _app.CurrentWorld == null) _app.ShowForCapture(null);
        }
    }
}

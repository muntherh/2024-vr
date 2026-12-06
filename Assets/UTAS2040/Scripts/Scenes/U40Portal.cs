using System.Collections;
using System.Collections.Generic;
using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// The economy chapter at sunset: a great ring opens over the sea toward Duqm (port cranes, a refinery, a launch
    /// tower seen through it), and a rocket rises out of the ring into the evening sky on a trail of light.
    /// </summary>
    public class U40Portal : MonoBehaviour
    {
        const float Radius = 130f;

        U40App _app;
        Transform _root, _ring, _swirl, _view, _rocket, _flame, _flare;
        Material _swirlMat, _ringGlow, _viewMat;
        U40Points _trail;
        float[] _age;
        Vector3[] _vel;
        int _next;
        float _open, _launchAt = -1f;
        Vector3 _toViewer;
        Coroutine _opening;

        public float Progress { get; private set; }

        public IEnumerator Build(U40App app)
        {
            _app = app;
            var centre = U40Layout.Portal;
            var viewer = U40Layout.Route[U40Layout.PortalViewer];
            _toViewer = viewer - centre;
            _toViewer.y = 0f;
            _toViewer.Normalize();
            _root = MOFactory.Empty("Portal", transform, centre).transform;
            _root.localRotation = Quaternion.LookRotation(-_toViewer, Vector3.up); // local -Z faces the line, so quads face it

            // frame: 64 steel segments and an inner band of light
            _ring = MOFactory.Empty("Ring", _root, Vector3.zero).transform;
            var steel = MOMat.Lit(MOMat.Hex("#c9d0db"), 0.8f, 0.8f);
            int seg = 64;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                MOFactory.Rod(_ring, new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * (Radius + 4f), new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * (Radius + 4f), 5f, steel, "Frame");
            }
            MOFactory.Merge(_ring.gameObject);
            _ringGlow = MOMat.Own(MOMat.Glow(new Color(1f, 0.8f, 0.4f, 0.9f), null, 3041));
            MOFactory.Node("Band", _ring, Vector3.zero, Vector3.one, MOMesh.Annulus(Radius - 1.2f, Radius + 1.2f, 128), _ringGlow).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // through the ring: Duqm at dusk (simple silhouettes against a warm sky)
            _view = MOFactory.Empty("Duqm view", _root, new Vector3(0f, 0f, 2f)).transform;
            _viewMat = MOMat.Own(MOMat.Glow(new Color(1f, 1f, 1f, 0f), U40Build.Gradient("Duqm sky", MOMat.Hex("#ff9a52"), MOMat.Hex("#2e3d78")), 3039));
            MOFactory.Node("Sky", _view, Vector3.zero, Vector3.one * (Radius * 2f), MOMesh.Disc(96), _viewMat).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var shade = new Color(0.08f, 0.07f, 0.12f, 1f);
            var sil = MOMat.Own(MOMat.Glow(shade, null, 3040));
            float baseY = -Radius * 0.42f;
            MOFactory.Quad(_view, new Vector3(0f, baseY - 20f, -0.2f), new Vector2(Radius * 1.8f, 40f), sil, "Ground");
            // port cranes on the left
            for (int i = 0; i < 3; i++)
            {
                float x = -62f + i * 16f;
                MOFactory.Quad(_view, new Vector3(x, baseY + 18f, -0.3f), new Vector2(2.2f, 36f), sil, "Crane leg");
                MOFactory.Quad(_view, new Vector3(x + 9f, baseY + 34f, -0.3f), new Vector2(26f, 2.2f), sil, "Crane boom");
            }
            // the refinery, after the web game's Duqm Refinery: spherical tanks, distillation columns with domes and
            // platforms, a tank farm and a flare stack, with work lights coming on at dusk
            var lightMat = MOMat.Glow(new Color(1f, 0.85f, 0.55f, 1f), MOMat.Tex("glow"), 3041);
            for (int i = 0; i < 2; i++)
            {
                float x = -21f + i * 6.5f;
                MOFactory.Node("Sphere", _view, new Vector3(x, baseY + 6f, -0.3f), new Vector3(6f, 6f, 1f), MOMesh.Disc(20), sil).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                MOFactory.Quad(_view, new Vector3(x, baseY + 1.5f, -0.3f), new Vector2(4.5f, 3f), sil, "Legs");
            }
            var columns = new[] { new Vector3(-9f, 3.5f, 26f), new Vector3(-3.5f, 2.6f, 20f), new Vector3(2.5f, 4f, 31f), new Vector3(8.5f, 3f, 23f) };
            foreach (var c in columns)
            {
                MOFactory.Quad(_view, new Vector3(c.x, baseY + c.z * 0.5f, -0.3f), new Vector2(c.y, c.z), sil, "Column");
                MOFactory.Node("Dome", _view, new Vector3(c.x, baseY + c.z, -0.3f), new Vector3(c.y, c.y, 1f), MOMesh.Disc(16), sil).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                for (float y = 6f; y < c.z - 2f; y += 6f)
                {
                    MOFactory.Quad(_view, new Vector3(c.x, baseY + y, -0.3f), new Vector2(c.y + 2.4f, 0.6f), sil, "Platform");
                    MOFactory.Quad(_view, new Vector3(c.x + (c.y * 0.5f + 1.1f) * (y % 12f < 6f ? 1f : -1f), baseY + y + 0.6f, -0.4f), new Vector2(1.4f, 1.4f), lightMat, "Work light");
                }
            }
            for (int i = 0; i < 2; i++)
            {
                float x = 15f + i * 8.5f;
                MOFactory.Quad(_view, new Vector3(x, baseY + 2.8f, -0.3f), new Vector2(7.5f, 5.6f), sil, "Tank");
                MOFactory.Node("Tank roof", _view, new Vector3(x, baseY + 5.6f, -0.3f), new Vector3(7.5f, 1.6f, 1f), MOMesh.Disc(20), sil).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                MOFactory.Quad(_view, new Vector3(x + 2.6f, baseY + 6.4f, -0.4f), new Vector2(1.2f, 1.2f), lightMat, "Work light");
            }
            MOFactory.Quad(_view, new Vector3(31f, baseY + 20f, -0.3f), new Vector2(1.3f, 40f), sil, "Flare stack");
            _flare = MOFactory.Quad(_view, new Vector3(31f, baseY + 43f, -0.5f), new Vector2(4.5f, 9f), MOMat.Glow(new Color(1f, 0.62f, 0.25f, 1f), MOMat.Tex("flare"), 3043), "~Flare").transform;
            // the launch tower on the right
            MOFactory.Quad(_view, new Vector3(48f, baseY + 28f, -0.3f), new Vector2(5f, 56f), sil, "Launch tower");
            MOFactory.Quad(_view, new Vector3(56f, baseY + 22f, -0.3f), new Vector2(4f, 44f), sil, "Rocket on pad");
            MOFactory.Merge(_view.gameObject);
            Progress = 0.4f;
            yield return null;

            // the swirl at the threshold
            _swirlMat = MOMat.Own(MOMat.Glow(new Color(1f, 0.85f, 0.6f, 0f), MOMat.Tex("swirl"), 3042));
            _swirl = MOFactory.Node("Swirl", _root, new Vector3(0f, 0f, -1f), Vector3.one * (Radius * 2.05f), MOMesh.Disc(64), _swirlMat).transform;
            _swirl.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            // label under the ring
            var label = MOFactory.Empty("Label", _root, new Vector3(0f, -Radius - 22f, -2f));
            MOUI.Label(label.transform, Vector3.zero, U40Text.Ar("duqm"), 16f, Color.white, TextAnchor.MiddleCenter, MOFont.ArabicBold);

            BuildRocket();
            Progress = 1f;
            ResetState();
        }

        void BuildRocket()
        {
            _rocket = MOFactory.Empty("Rocket", transform, Vector3.zero).transform;
            var slot = U40Assets.Spawn("rocket", _rocket, Vector3.zero, 0f, 0f);
            if (slot != null)
            {
                float h = U40Build.LocalBounds(slot, _rocket).size.y;
                if (h > 1e-3f) slot.transform.localScale *= 46f / h;
                slot.transform.localPosition -= Vector3.up * 23f;
            }
            else
            {
                var white = MOMat.Lit(MOMat.Hex("#f4f5f7"), 0.6f, 0.2f);
                var dark = MOMat.Lit(MOMat.Hex("#20262f"), 0.5f, 0.4f);
                MOFactory.Cyl(_rocket, Vector3.zero, 4.2f, 38f, white, "Body");
                MOFactory.Node("Nose", _rocket, new Vector3(0f, 23f, 0f), new Vector3(4.2f, 8f, 4.2f), MOMesh.Frustum(0.02f, 20), white);
                MOFactory.Cyl(_rocket, new Vector3(0f, 12f, 0f), 4.3f, 1.2f, dark, "Band");
                for (int i = 0; i < 4; i++)
                {
                    var fin = MOFactory.Box(_rocket, Vector3.zero, new Vector3(0.4f, 6f, 3.2f), dark, "Fin");
                    fin.transform.localRotation = Quaternion.Euler(0f, i * 90f, 0f);
                    fin.transform.localPosition = fin.transform.localRotation * new Vector3(0f, -16f, 2.6f);
                }
            }
            _flame = MOFactory.Quad(_rocket, new Vector3(0f, -26f, 0f), new Vector2(9f, 16f), MOMat.Glow(new Color(1f, 0.8f, 0.45f, 1f), MOMat.Tex("flare"), 3045), "Flame").transform;
            _flame.gameObject.AddComponent<U40FaceCamera>();

            int n = _app.LowEnd ? 420 : 800;
            _trail = U40Points.Create("Rocket trail", transform, n, _app.Rig.Cam, MOMat.Tex("cloud_puff_0"), 3044);
            _age = new float[n];
            _vel = new Vector3[n];
        }

        public void ResetState()
        {
            if (_opening != null) { StopCoroutine(_opening); _opening = null; }
            _open = 0f;
            _launchAt = -1f;
            _root.localScale = Vector3.one * 0.001f;
            _root.gameObject.SetActive(false);
            _rocket.gameObject.SetActive(false);
            for (int i = 0; i < _age.Length; i++) { _age[i] = 99f; _trail.Size[i] = 0f; }
            _trail.gameObject.SetActive(false);
        }

        /// <summary>The ring unfolds over four seconds.</summary>
        public void Open()
        {
            _root.gameObject.SetActive(true);
            if (_opening != null) StopCoroutine(_opening);
            _opening = MOTween.Run(4f, k =>
            {
                _open = k;
                _root.localScale = Vector3.one * Mathf.Max(0.001f, k);
            }, MOEase.Out);
        }

        public void Launch()
        {
            _launchAt = Time.time;
            _rocket.gameObject.SetActive(true);
            _trail.gameObject.SetActive(true);
            _app.Audio.Whoosh();
        }

        Vector3 RocketAt(float t, out Vector3 dir)
        {
            // out of the ring toward the line, then pitching up and accelerating
            var start = U40Layout.Portal;
            float out1 = 30f * t;
            float climb = 1.6f * t * t + 4f * t;
            var p = start + _toViewer * out1 * (1f - U40Build.Smooth(4f, 14f, t) * 0.6f) + Vector3.up * climb;
            float dt = 0.05f;
            float t2 = t + dt;
            var q = start + _toViewer * 30f * t2 * (1f - U40Build.Smooth(4f, 14f, t2) * 0.6f) + Vector3.up * (1.6f * t2 * t2 + 4f * t2);
            dir = (q - p).normalized;
            return p;
        }

        void Update()
        {
            if (_app == null || !_root.gameObject.activeSelf) return;
            float time = Time.time;
            _swirl.localRotation = Quaternion.Euler(-90f, time * -12f, 0f);
            var sc = _swirlMat.color; sc.a = 0.55f * _open * (0.8f + 0.2f * Mathf.Sin(time * 1.3f)); _swirlMat.color = sc;
            var vc = _viewMat.color; vc.a = 0.85f * _open; _viewMat.color = vc;
            var rc = _ringGlow.color; rc.a = 0.5f + 0.4f * _open; _ringGlow.color = rc;
            float fl = 0.85f + Mathf.Sin(time * 11f) * 0.06f + Mathf.Sin(time * 23f + 1f) * 0.05f + Mathf.Sin(time * 3.7f) * 0.05f;
            _flare.localScale = new Vector3(4.5f * fl, 9f * fl, 1f);

            if (_launchAt < 0f) return;
            float t = time - _launchAt;
            Vector3 dir;
            var p = RocketAt(t, out dir);
            _rocket.localPosition = p;
            _rocket.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
            if (t > 40f) _rocket.gameObject.SetActive(false);
            else
            {
                float flick = 0.85f + 0.3f * Mathf.PerlinNoise(time * 18f, 0f);
                _flame.localScale = new Vector3(1f, flick, 1f);
                // emit three puffs a frame from the nozzle
                for (int e = 0; e < 3; e++)
                {
                    _age[_next] = 0f;
                    _trail.Pos[_next] = p - dir * (27f + e * 2f);
                    _vel[_next] = -dir * 6f + Random.insideUnitSphere * 2.5f;
                    _next = (_next + 1) % _age.Length;
                }
            }
            float dtf = Time.deltaTime;
            for (int i = 0; i < _age.Length; i++)
            {
                if (_age[i] > 14f) { _trail.Size[i] = 0f; continue; }
                _age[i] += dtf;
                _vel[i] *= 1f - 0.4f * dtf;
                _trail.Pos[i] += _vel[i] * dtf;
                float a = _age[i];
                _trail.Size[i] = 7f + a * 4.5f;
                float hot = Mathf.Clamp01(1f - a * 1.5f);
                var c = Color.Lerp(new Color(0.95f, 0.9f, 0.92f), new Color(1f, 0.78f, 0.45f), hot);
                _trail.Col[i] = U40Build.C32(c, 0.75f * Mathf.Clamp01(1f - a / 14f));
            }
        }
    }

    /// <summary>Turns a quad (flame, glint) to face the camera while keeping its own up axis.</summary>
    public class U40FaceCamera : MonoBehaviour
    {
        static Camera _cam;

        void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            var up = transform.parent != null ? transform.parent.up : Vector3.up;
            var toCam = _cam.transform.position - transform.position;
            toCam -= up * Vector3.Dot(toCam, up);
            if (toCam.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.LookRotation(-toCam.normalized, up); // quads face -Z
        }
    }
}

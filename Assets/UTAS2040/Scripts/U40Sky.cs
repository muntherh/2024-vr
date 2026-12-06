using CIS.MajorsOrbit;
using UnityEngine;
using UnityEngine.Rendering;

namespace CIS.UTAS2040
{
    /// <summary>One moment of the day: sun, sky colours, ambient light, fog, and how much of the night has fallen.</summary>
    public struct U40TimeKey
    {
        public float T, SunElev, SunAz, SunI, FogStart, FogEnd, Night;
        public Color Zenith, Horizon, Ground, Sun, AmbSky, AmbEq, AmbGround;

        public U40TimeKey(float t, float elev, float az, string zenith, string horizon, string ground, string sun, float sunI,
            string ambSky, string ambEq, string ambGround, float fogStart, float fogEnd, float night)
        {
            T = t; SunElev = elev; SunAz = az; SunI = sunI; FogStart = fogStart; FogEnd = fogEnd; Night = night;
            Zenith = MOMat.Hex(zenith); Horizon = MOMat.Hex(horizon); Ground = MOMat.Hex(ground); Sun = MOMat.Hex(sun);
            AmbSky = MOMat.Hex(ambSky); AmbEq = MOMat.Hex(ambEq); AmbGround = MOMat.Hex(ambGround);
        }

        public static U40TimeKey Lerp(U40TimeKey a, U40TimeKey b, float t)
        {
            var k = a;
            k.T = Mathf.Lerp(a.T, b.T, t);
            k.SunElev = Mathf.Lerp(a.SunElev, b.SunElev, t);
            k.SunAz = Mathf.LerpAngle(a.SunAz, b.SunAz, t);
            k.SunI = Mathf.Lerp(a.SunI, b.SunI, t);
            k.FogStart = Mathf.Lerp(a.FogStart, b.FogStart, t);
            k.FogEnd = Mathf.Lerp(a.FogEnd, b.FogEnd, t);
            k.Night = Mathf.Lerp(a.Night, b.Night, t);
            k.Zenith = Color.Lerp(a.Zenith, b.Zenith, t);
            k.Horizon = Color.Lerp(a.Horizon, b.Horizon, t);
            k.Ground = Color.Lerp(a.Ground, b.Ground, t);
            k.Sun = Color.Lerp(a.Sun, b.Sun, t);
            k.AmbSky = Color.Lerp(a.AmbSky, b.AmbSky, t);
            k.AmbEq = Color.Lerp(a.AmbEq, b.AmbEq, t);
            k.AmbGround = Color.Lerp(a.AmbGround, b.AmbGround, t);
            return k;
        }
    }

    /// <summary>
    /// The sky and the time of day. A gradient dome follows the head; the sun, moon and stars sit on a pivot that
    /// turns with the world (the world moves past the cabin, so the sky must turn with it). Morning over the campus,
    /// noon over the city, sunset over the coast, night at the summit. An equirectangular photo at
    /// Resources/UTAS2040/Tex/sky replaces the gradient by day.
    /// </summary>
    public class U40Sky : MonoBehaviour
    {
        public const float Radius = 1800f;

        // azimuth: degrees from +Z toward +X (the ride starts heading +Z, north)
        public static readonly U40TimeKey[] Keys =
        {
            new U40TimeKey(0f,   30f, 105f, "#4c8ad3", "#cfe2f1", "#a7b7c4", "#fff0d8", 1.35f, "#a4c3e3", "#cfd8de", "#8c7d68", 350f, 2600f, 0f),
            new U40TimeKey(72f,  58f, 150f, "#3b7cd0", "#d9e8f3", "#b3c2cc", "#ffffff", 1.5f,  "#a9c8e8", "#d5dde2", "#8f806b", 450f, 3000f, 0f),
            new U40TimeKey(112f, 14f, -55f, "#4a72b5", "#f2c48d", "#a88f78", "#ffd39c", 1.15f, "#90a6c7", "#e0b58f", "#7a6352", 320f, 2700f, 0.05f),
            new U40TimeKey(138f, 1f,  -68f, "#2e3d78", "#ff8c4e", "#6b4b45", "#ff9a52", 0.85f, "#56638f", "#c98163", "#4a3a38", 260f, 2500f, 0.25f),
            new U40TimeKey(165f, -8f, -78f, "#131b43", "#7a4a78", "#2a2236", "#9fb3ff", 0.28f, "#2a3460", "#4a3a5a", "#1a1622", 320f, 3200f, 0.7f),
            new U40TimeKey(195f, -24f, -90f, "#050914", "#1a2440", "#0b0f18", "#9fb3ff", 0.22f, "#18213d", "#1c2238", "#0c0e14", 450f, 3800f, 1f),
        };

        static readonly Vector3 MoonDir = Dir(38f, 160f);

        Camera _cam;
        Light _light;
        Transform _world, _pivot, _dome, _sun, _halo, _moon;
        Material _domeMat, _sunMat, _haloMat, _moonMat;
        Texture2D _gradient;
        Color32[] _px;
        U40Points _stars;
        bool _photo;
        float _lastPaint = -1f;

        public U40TimeKey Current { get; private set; }

        public static Vector3 Dir(float elevDeg, float azDeg)
        {
            float e = elevDeg * Mathf.Deg2Rad, a = azDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(e) * Mathf.Sin(a), Mathf.Sin(e), Mathf.Cos(e) * Mathf.Cos(a));
        }

        public void Init(Camera cam, Light light, Transform world, bool lowEnd)
        {
            _cam = cam; _light = light; _world = world;
            _pivot = MOFactory.Empty("Sky pivot", transform, Vector3.zero).transform;
            _px = new Color32[2 * 128];
            _gradient = new Texture2D(2, 128, TextureFormat.RGBA32, false) { name = "sky gradient", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var photo = U40Assets.Texture("sky");
            _photo = photo != null;
            if (_photo) photo.wrapMode = TextureWrapMode.Repeat;
            _domeMat = MOMat.Own(MOMat.Glow(Color.white, _photo ? (Texture)photo : _gradient, 1000));
            _dome = MOFactory.Node("Sky dome", transform, Vector3.zero, Vector3.one * Radius * 2f, MOMesh.Sphere(48, 24), _domeMat).transform;

            _haloMat = MOMat.Own(MOMat.Glow(Color.white, MOMat.Tex("glow"), 1002));
            _halo = MOFactory.Quad(_pivot, Vector3.zero, Vector2.one * 900f, _haloMat, "Sun halo").transform;
            _sunMat = MOMat.Own(MOMat.Glow(Color.white, MOMat.Tex("dot"), 1003));
            _sun = MOFactory.Quad(_pivot, Vector3.zero, Vector2.one * 120f, _sunMat, "Sun").transform;
            _moonMat = MOMat.Own(MOMat.Glow(new Color(0.85f, 0.9f, 1f, 0f), MOMat.Tex("dot"), 1003));
            _moon = MOFactory.Quad(_pivot, MoonDir * Radius * 0.9f, Vector2.one * 70f, _moonMat, "Moon").transform;
            Face(_moon);

            int n = lowEnd ? 900 : 1600;
            _stars = U40Points.Create("Stars", _pivot, n, cam, MOMat.Tex("dot"), 1001);
            _stars.Live = false;
            _stars.FaceCenter = true;
            var rnd = new System.Random(7);
            for (int i = 0; i < n; i++)
            {
                // above the horizon only, denser toward the zenith
                float y = Mathf.Pow((float)rnd.NextDouble(), 0.7f);
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt(1f - y * y);
                _stars.Pos[i] = new Vector3(Mathf.Cos(a) * r, y + 0.02f, Mathf.Sin(a) * r) * Radius * 0.95f;
                float b = (float)rnd.NextDouble();
                _stars.Size[i] = Mathf.Lerp(3f, 9f, b * b * b);
                _stars.Col[i] = U40Build.C32(Color.Lerp(new Color(0.75f, 0.85f, 1f), new Color(1f, 0.92f, 0.8f), (float)rnd.NextDouble()), 0.5f + 0.5f * b);
            }
            _stars.Opacity = 0f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            SetTime(0f);
        }

        void Face(Transform t)
        {
            var d = t.localPosition;
            if (d.sqrMagnitude > 1e-4f) t.localRotation = Quaternion.LookRotation(d.normalized, Vector3.up); // quads face -Z: the -Z side points at the centre
        }

        /// <summary>The look of the sky at <paramref name="t"/> seconds into the ride.</summary>
        public void SetTime(float t)
        {
            var keys = Keys;
            U40TimeKey k = keys[0];
            if (t >= keys[keys.Length - 1].T) k = keys[keys.Length - 1];
            else
                for (int i = 0; i < keys.Length - 1; i++)
                    if (t >= keys[i].T && t < keys[i + 1].T)
                    {
                        float u = Mathf.InverseLerp(keys[i].T, keys[i + 1].T, t);
                        k = U40TimeKey.Lerp(keys[i], keys[i + 1], u * u * (3f - 2f * u));
                        break;
                    }
            Current = k;
            Apply(k);
        }

        void Apply(U40TimeKey k)
        {
            var sunDir = Dir(k.SunElev, k.SunAz);
            bool sunUp = k.SunElev > -3f;
            var lightDir = sunUp ? sunDir : MoonDir;
            if (_world != null) _light.transform.rotation = _world.rotation * Quaternion.LookRotation(-lightDir, Vector3.up);
            _light.color = k.Sun;
            _light.intensity = k.SunI;

            RenderSettings.ambientSkyColor = k.AmbSky;
            RenderSettings.ambientEquatorColor = k.AmbEq;
            RenderSettings.ambientGroundColor = k.AmbGround;
            RenderSettings.fogColor = Color.Lerp(k.Horizon, k.Zenith, 0.15f);
            RenderSettings.fogStartDistance = k.FogStart;
            RenderSettings.fogEndDistance = k.FogEnd;

            _sun.localPosition = sunDir * Radius * 0.9f;
            _halo.localPosition = sunDir * Radius * 0.91f;
            Face(_sun); Face(_halo);
            float vis = Mathf.Clamp01((k.SunElev + 3f) / 5f);
            _sunMat.color = new Color(k.Sun.r, k.Sun.g, k.Sun.b, vis);
            _haloMat.color = new Color(k.Sun.r, k.Sun.g * 0.9f, k.Sun.b * 0.8f, vis * Mathf.Lerp(0.55f, 0.25f, Mathf.Clamp01(k.SunElev / 40f)));
            _moonMat.color = new Color(0.85f, 0.9f, 1f, k.Night);
            _stars.Opacity = Mathf.Clamp01((k.Night - 0.3f) / 0.6f);
            U40Build.SetNight(k.Night);

            if (_photo)
            {
                float day = 1f - k.Night * 0.92f;
                _domeMat.color = new Color(day * Mathf.Lerp(1f, k.Horizon.r * 1.2f, 0.35f), day * Mathf.Lerp(1f, k.Horizon.g * 1.1f, 0.35f), day, 1f);
            }
            else if (Time.unscaledTime - _lastPaint > 0.08f || _lastPaint < 0f)
            {
                _lastPaint = Time.unscaledTime;
                Paint(k);
            }
        }

        void Paint(U40TimeKey k)
        {
            for (int i = 0; i < 128; i++)
            {
                float e = -90f + 180f * i / 127f;
                Color c;
                if (e < 0f) c = Color.Lerp(k.Horizon, k.Ground, Mathf.Clamp01(-e / 14f));
                else c = Color.Lerp(k.Horizon, k.Zenith, Mathf.Pow(Mathf.Clamp01(e / 90f), 0.42f));
                c.a = 1f;
                _px[i * 2] = c; _px[i * 2 + 1] = c;
            }
            _gradient.SetPixels32(_px);
            _gradient.Apply(false);
        }

        void LateUpdate()
        {
            if (_cam == null) return;
            var head = _cam.transform.position;
            _dome.position = head;
            _pivot.position = head;
            if (_world != null) _pivot.rotation = _world.rotation;
            if (_world != null)
            {
                var k = Current;
                var lightDir = k.SunElev > -3f ? Dir(k.SunElev, k.SunAz) : MoonDir;
                _light.transform.rotation = _world.rotation * Quaternion.LookRotation(-lightDir, Vector3.up);
            }
        }
    }
}

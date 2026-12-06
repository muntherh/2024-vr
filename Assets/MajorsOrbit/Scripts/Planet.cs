using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// One planet in the orbit: a lit, textured globe that turns on a tilted axis, plus its own orbital structures.
    /// The carousel tells it where to be and how large; it eases there on its own.
    /// </summary>
    public class Planet : MonoBehaviour
    {
        [System.NonSerialized] public MajorDefinition Major;
        [System.NonSerialized] public int Index;
        [System.NonSerialized] public Transform Tilt, Body;
        /// <summary>Degrees per second around the planet's own axis.</summary>
        public float SpinSpeed = 2.2f;
        public MOTarget Target;

        struct Spinner { public Transform T; public Vector3 Axis; public float Speed; }
        readonly List<Spinner> _spinners = new List<Spinner>();
        Transform _halo, _labelRoot;
        TextMesh _label;
        Camera _cam;
        Vector3 _targetPos;
        float _targetSize = 1f, _labelAlpha = 1f, _labelTarget = 1f;
        bool _placed;

        public void Init(MajorDefinition major, int index, Camera cam)
        {
            Major = major; Index = index; _cam = cam;
        }

        public void AddSpinner(Transform t, Vector3 axis, float degreesPerSecond)
        {
            _spinners.Add(new Spinner { T = t, Axis = axis, Speed = degreesPerSecond });
        }

        public void SetBillboards(Transform halo, Transform labelRoot, TextMesh label)
        {
            _halo = halo; _labelRoot = labelRoot; _label = label;
        }

        /// <summary>Where the carousel wants this planet: position, diameter, and whether its short name shows.</summary>
        public void MoveTo(Vector3 localPos, float diameter, bool showLabel, bool instant)
        {
            _targetPos = localPos;
            _targetSize = diameter;
            _labelTarget = showLabel ? 1f : 0f;
            if (instant || !_placed || MOTween.ReducedMotion)
            {
                transform.localPosition = localPos;
                transform.localScale = Vector3.one * diameter;
                _placed = true;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float k = 1f - Mathf.Exp(-dt * 3.2f);
            transform.localPosition = Vector3.Lerp(transform.localPosition, _targetPos, k);
            float size = Mathf.Lerp(transform.localScale.x, _targetSize, k);
            transform.localScale = Vector3.one * size;

            Body.Rotate(0f, SpinSpeed * dt, 0f, Space.Self);
            for (int i = 0; i < _spinners.Count; i++)
                _spinners[i].T.Rotate(_spinners[i].Axis, _spinners[i].Speed * dt, Space.Self);

            if (_cam == null) return;
            var eye = _cam.transform.position;
            if (_halo != null)
            {
                var away = _halo.position - eye;
                if (away.sqrMagnitude > 0.0001f) _halo.rotation = Quaternion.LookRotation(away);
            }
            if (_labelRoot != null)
            {
                MOFactory.FaceViewer(_labelRoot, eye, false);
                _labelAlpha = Mathf.MoveTowards(_labelAlpha, _labelTarget, dt * 3f);
                var c = _label.color;
                if (Mathf.Abs(c.a - _labelAlpha) > 0.001f) _label.color = new Color(c.r, c.g, c.b, _labelAlpha);
            }
        }
    }

    /// <summary>
    /// Builds the five worlds. Natural terrain comes from the generated maps (Tools/gen_planets.py); the structures and
    /// orbital pieces are real 3D objects, so rings pass correctly in front of and behind each globe.
    /// The look follows the five reference renders; small surface cities are simplified.
    /// </summary>
    public static class PlanetFactory
    {
        // Land positions (latitude, longitude) taken from the generated maps, so structures stand on land.
        static readonly Dictionary<string, float[]> Land = new Dictionary<string, float[]>
        {
            { "net", new[] { 3.3f, 5.5f, -40.5f, -82.4f, -2.7f, -63f, 35.1f, -66f, 18.9f, 156f, -34.2f, 48.8f } },
            { "sec", new[] { -43.5f, -44.4f, 17.3f, 107.5f, 39.6f, 40.5f, -11.7f, 80.6f, -14.5f, -7.5f, -7.8f, -62.1f } },
            { "is", new[] { -19.2f, -34.2f, -7.1f, -129.6f, 18f, 9.8f, -27f, -79.7f, 2.7f, 140.4f, 49.3f, 60.2f } },
            { "ai", new[] { 15.7f, 129.1f, 45.8f, 105.7f, -8.5f, 0.4f, 30.1f, 68.6f, -29.3f, 71.1f, 46.3f, -57f } },
            { "se", new[] { 1.1f, 82.7f, -19.4f, 8.9f, 10.5f, -85.9f, 32.4f, -16.8f, -48.6f, -20.3f, 47.5f, 152.1f } },
        };

        public static Planet Build(MajorDefinition major, int index, Transform parent, Camera cam)
        {
            var root = MOFactory.Empty("Planet " + major.Short, parent, Vector3.zero);
            var planet = root.AddComponent<Planet>();
            planet.Init(major, index, cam);
            var accent = MOMat.Hex(major.Accent);

            var sphere = root.AddComponent<SphereCollider>();
            sphere.radius = 0.5f;

            planet.Tilt = MOFactory.Empty("Tilt", root.transform, Vector3.zero).transform;
            var body = MOFactory.Node("Body", planet.Tilt, Vector3.zero, Vector3.one, MOMesh.Sphere(72, 36),
                MOMat.Lit(Color.white, 0.22f, 0f, MOMat.Tex("planet_" + major.PlanetKey, true)));
            planet.Body = body.transform;

            // soft atmosphere around the rim (always faces the viewer, drawn behind the globe)
            var halo = MOFactory.Quad(root.transform, Vector3.zero, Vector2.one * 1.282f,
                MOMat.Glow(new Color(accent.r, accent.g, accent.b, 0.6f), MOMat.Tex("halo"), 2900), "Halo");

            var labelRoot = MOFactory.Empty("Label", root.transform, new Vector3(0f, -0.74f, 0f));
            var label = MOFactory.Text(labelRoot.transform, Vector3.zero, major.Short, 0.13f, accent, TextAnchor.MiddleCenter, MOFont.Display);
            planet.SetBillboards(halo.transform, labelRoot.transform, label);

            switch (major.PlanetKey)
            {
                case "is": InformationSystems(planet, accent); break;
                case "net": Network(planet, accent); break;
                case "sec": Cyber(planet, accent); break;
                case "ai": DataAI(planet, accent); break;
                case "se": Software(planet, accent); break;
            }
            return planet;
        }

        // ---------------------------------------------------------------------------------------------- helpers

        /// <summary>An empty object standing on the surface at a land point, with +Y pointing away from the planet.</summary>
        static Transform Site(Planet p, string key, int n)
        {
            var land = Land[key];
            var dir = MOMesh.Dir(land[n * 2], land[n * 2 + 1]);
            var site = MOFactory.Empty("Site", p.Body, dir * 0.497f).transform;
            site.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
            return site;
        }

        static Vector3 SiteDir(string key, int n)
        {
            var land = Land[key];
            return MOMesh.Dir(land[n * 2], land[n * 2 + 1]);
        }

        /// <summary>Boxes placed around a circle in the XZ plane of <paramref name="parent"/> (a belt, ring or arc).</summary>
        static void Belt(Transform parent, float radius, int count, float arcDegrees, float startDegrees, Vector3 size, float fill,
            Material mat, int lightEvery, Material lightMat)
        {
            float step = arcDegrees / count;
            float length = 2f * Mathf.PI * radius * (step / 360f) * fill;
            for (int i = 0; i < count; i++)
            {
                float a = (startDegrees + (i + 0.5f) * step) * Mathf.Deg2Rad;
                var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                var seg = MOFactory.Box(parent, radial * radius, new Vector3(size.x, size.y, length), mat, "Segment");
                seg.transform.localRotation = Quaternion.LookRotation(tangent, Vector3.up);
                if (lightEvery > 0 && i % lightEvery == 0)
                {
                    var light = MOFactory.Box(parent, radial * (radius + size.x * 0.5f + 0.001f), new Vector3(0.003f, size.y * 0.35f, length * 0.6f), lightMat, "Light");
                    light.transform.localRotation = Quaternion.LookRotation(tangent, Vector3.up);
                }
            }
        }

        static LineRenderer Circle(Transform parent, float radius, Color color, float width)
        {
            var lr = MOFactory.Line(parent, color, width, false, 3050);
            lr.loop = true;
            lr.positionCount = 72;
            for (int i = 0; i < 72; i++)
            {
                float a = i * Mathf.PI * 2f / 72f;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
            return lr;
        }

        // ------------------------------------------------------------------------------------------- five worlds

        /// <summary>Sandy gold: terraced districts, bronze equatorial belt.</summary>
        static void InformationSystems(Planet p, Color accent)
        {
            p.Tilt.localRotation = Quaternion.Euler(0f, 0f, 8f);
            p.SpinSpeed = 1.9f;
            var stone = MOMat.Lit(MOMat.Hex("#e9d2a2"), 0.25f);
            var dark = MOMat.Lit(MOMat.Hex("#a8773f"), 0.3f);
            var gold = MOMat.Flat(MOMat.Hex("#ffd27a"));
            for (int n = 0; n < 6; n++)
            {
                var site = Site(p, "is", n);
                MOFactory.Box(site, new Vector3(0f, 0.004f, 0f), new Vector3(0.07f, 0.008f, 0.07f), dark, "Terrace");
                MOFactory.Box(site, new Vector3(0f, 0.012f, 0f), new Vector3(0.048f, 0.008f, 0.048f), stone, "Terrace");
                MOFactory.Box(site, new Vector3(0.006f, 0.026f, -0.004f), new Vector3(0.016f, 0.022f, 0.016f), stone, "Hall");
                MOFactory.Box(site, new Vector3(-0.014f, 0.022f, 0.012f), new Vector3(0.01f, 0.014f, 0.012f), stone, "Block");
                MOFactory.Box(site, new Vector3(0.006f, 0.039f, -0.004f), new Vector3(0.008f, 0.004f, 0.008f), gold, "Light");
            }
            var belt = MOFactory.Empty("Belt", p.Tilt, Vector3.zero).transform;
            Belt(belt, 0.545f, 44, 360f, 0f, new Vector3(0.012f, 0.022f, 1f), 0.84f, MOMat.Lit(MOMat.Hex("#b07a3a"), 0.65f, 0.85f), 2, gold);
            p.AddSpinner(belt, Vector3.up, -3.5f);
        }

        /// <summary>Blue ocean: island relay stations, communication arcs, two crossing orbits with satellites.</summary>
        static void Network(Planet p, Color accent)
        {
            p.Tilt.localRotation = Quaternion.Euler(0f, 0f, 12f);
            p.SpinSpeed = 2.4f;
            var silver = MOMat.Lit(MOMat.Hex("#c9d3de"), 0.6f, 0.7f);
            var beacon = MOMat.Flat(MOMat.Hex("#9fe0ff"));
            const int stations = 6;
            for (int n = 0; n < stations; n++)
            {
                var site = Site(p, "net", n);
                MOFactory.Cyl(site, new Vector3(0f, 0.004f, 0f), 0.04f, 0.008f, silver, "Pad");
                MOFactory.Cyl(site, new Vector3(0f, 0.014f, 0f), 0.022f, 0.012f, silver, "Dish");
                MOFactory.Cyl(site, new Vector3(0f, 0.045f, 0f), 0.006f, 0.05f, silver, "Mast");
                MOFactory.Ball(site, new Vector3(0f, 0.072f, 0f), 0.01f, beacon, "Beacon");
            }
            // arcs join the stations in a chain (each arc has two real endpoints)
            for (int n = 0; n < stations; n++)
            {
                var a = SiteDir("net", n);
                var b = SiteDir("net", (n + 1) % stations);
                if (Vector3.Angle(a, b) > 150f) continue;
                var arc = MOFactory.Line(p.Body, new Color(0.62f, 0.88f, 1f, 0.8f), 0.0035f, false, 3040);
                arc.positionCount = 20;
                for (int i = 0; i < 20; i++)
                {
                    float t = i / 19f;
                    arc.SetPosition(i, Vector3.Slerp(a, b, t) * (0.535f + 0.075f * Mathf.Sin(t * Mathf.PI)));
                }
            }
            var panel = MOMat.Lit(MOMat.Hex("#1f55a8"), 0.7f, 0.3f);
            var tilts = new[] { new Vector3(34f, 0f, 22f), new Vector3(-38f, 40f, -16f) };
            for (int o = 0; o < 2; o++)
            {
                var orbit = MOFactory.Empty("Orbit", p.transform, Vector3.zero).transform;
                orbit.localRotation = Quaternion.Euler(tilts[o]);
                Circle(orbit, 0.7f, new Color(0.55f, 0.85f, 1f, 0.55f), 0.0028f);
                for (int s = 0; s < 3; s++)
                {
                    float a = (s * 120f + o * 47f) * Mathf.Deg2Rad;
                    var sat = MOFactory.Empty("Satellite", orbit, new Vector3(Mathf.Cos(a) * 0.7f, 0f, Mathf.Sin(a) * 0.7f)).transform;
                    sat.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                    MOFactory.Box(sat, Vector3.zero, new Vector3(0.018f, 0.018f, 0.026f), silver, "Bus");
                    MOFactory.Box(sat, new Vector3(0f, 0f, 0.034f), new Vector3(0.022f, 0.002f, 0.036f), panel, "Panel");
                    MOFactory.Box(sat, new Vector3(0f, 0f, -0.034f), new Vector3(0.022f, 0.002f, 0.036f), panel, "Panel");
                }
                p.AddSpinner(orbit, Vector3.up, o == 0 ? 7f : -5.5f);
            }
        }

        /// <summary>Dark emerald: fortified outposts, fine geodesic shell, slender tilted titanium ring.</summary>
        static void Cyber(Planet p, Color accent)
        {
            p.Tilt.localRotation = Quaternion.Euler(0f, 0f, 10f);
            p.SpinSpeed = 2f;
            var basalt = MOMat.Lit(MOMat.Hex("#454c50"), 0.35f, 0.2f);
            var teal = MOMat.Flat(MOMat.Hex("#5fffe0"));
            for (int n = 0; n < 6; n++)
            {
                var site = Site(p, "sec", n);
                MOFactory.Box(site, new Vector3(0f, 0.008f, 0f), new Vector3(0.05f, 0.016f, 0.05f), basalt, "Wall");
                MOFactory.Box(site, new Vector3(0f, 0.02f, 0f), new Vector3(0.03f, 0.014f, 0.03f), basalt, "Keep");
                MOFactory.Box(site, new Vector3(0.012f, 0.04f, 0.008f), new Vector3(0.01f, 0.04f, 0.01f), basalt, "Tower");
                MOFactory.Box(site, new Vector3(0f, 0.018f, -0.0255f), new Vector3(0.014f, 0.012f, 0.002f), teal, "Gate");
                MOFactory.Box(site, new Vector3(0.012f, 0.062f, 0.008f), new Vector3(0.006f, 0.004f, 0.006f), teal, "Light");
            }
            var shell = MOFactory.Node("Shell", p.Tilt, Vector3.zero, Vector3.one * 1.09f, MOMesh.Sphere(48, 24),
                MOMat.Glow(new Color(0.6f, 1f, 0.9f, 0.5f), MOMat.Tex("shell_sec", true), 3020));
            p.AddSpinner(shell.transform, Vector3.up, -1.2f);

            var ring = MOFactory.Empty("Ring", p.transform, Vector3.zero).transform;
            ring.localRotation = Quaternion.Euler(-16f, 0f, 14f);
            Belt(ring, 0.78f, 72, 360f, 0f, new Vector3(0.012f, 0.008f, 1f), 0.9f, MOMat.Lit(MOMat.Hex("#b4bcc4"), 0.75f, 0.9f), 6, teal);
            p.AddSpinner(ring, Vector3.up, 4f);
        }

        /// <summary>Violet minerals: crystal spires, wide delicate particulate rings.</summary>
        static void DataAI(Planet p, Color accent)
        {
            p.Tilt.localRotation = Quaternion.Euler(6f, 0f, 19f);
            p.SpinSpeed = 1.7f;
            var crystal = MOMat.Lit(MOMat.Hex("#c9a8ff"), 0.9f, 0.15f);
            var glow = MOMat.Flat(MOMat.Hex("#f0e2ff"));
            for (int n = 0; n < 6; n++)
            {
                var site = Site(p, "ai", n);
                for (int s = 0; s < 4; s++)
                {
                    float h = 0.035f + 0.02f * ((n + s * 2) % 3);
                    var offset = new Vector3((s % 2 - 0.5f) * 0.02f, 0f, (s / 2 - 0.5f) * 0.02f);
                    var spike = MOFactory.Box(site, offset + new Vector3(0f, h * 0.5f, 0f), new Vector3(0.011f, h, 0.011f), crystal, "Crystal");
                    spike.transform.localRotation = Quaternion.Euler((s % 2 - 0.5f) * 22f, 45f, (s / 2 - 0.5f) * 22f);
                }
                MOFactory.Box(site, new Vector3(0f, 0.003f, 0f), new Vector3(0.012f, 0.004f, 0.012f), glow, "Node");
            }
            var rings = MOFactory.Empty("Rings", p.Tilt, Vector3.zero).transform;
            MOFactory.Node("Ring", rings, Vector3.zero, Vector3.one, MOMesh.Annulus(0.62f, 1.02f), MOMat.Glow(new Color(1f, 1f, 1f, 0.9f), MOMat.Tex("ring_ai"), 3050));
            MOFactory.Node("Outer ring", rings, Vector3.zero, Vector3.one, MOMesh.Annulus(1.07f, 1.13f), MOMat.Glow(new Color(0.8f, 0.71f, 1f, 0.22f), null, 3050));
            p.AddSpinner(rings, Vector3.up, 1.5f);
        }

        /// <summary>Copper red: ivory modules and bridges, an orbital arc that is deliberately still being built.</summary>
        static void Software(Planet p, Color accent)
        {
            p.Tilt.localRotation = Quaternion.Euler(0f, 0f, 14f);
            p.SpinSpeed = 2.1f;
            var ivory = MOMat.Lit(MOMat.Hex("#ece3d3"), 0.4f, 0.1f);
            var steel = MOMat.Lit(MOMat.Hex("#6c5a4e"), 0.5f, 0.6f);
            var amber = MOMat.Flat(MOMat.Hex("#ffb45c"));
            for (int n = 0; n < 6; n++)
            {
                var site = Site(p, "se", n);
                MOFactory.Box(site, new Vector3(-0.02f, 0.01f, 0f), new Vector3(0.026f, 0.02f, 0.026f), ivory, "Module");
                MOFactory.Box(site, new Vector3(0.022f, 0.008f, 0.004f), new Vector3(0.02f, 0.016f, 0.02f), ivory, "Module");
                MOFactory.Box(site, new Vector3(-0.02f, 0.03f, 0f), new Vector3(0.012f, 0.022f, 0.012f), ivory, "Tower");
                MOFactory.Box(site, new Vector3(0.001f, 0.014f, 0.002f), new Vector3(0.03f, 0.003f, 0.006f), steel, "Bridge");
                MOFactory.Box(site, new Vector3(-0.02f, 0.043f, 0f), new Vector3(0.006f, 0.004f, 0.006f), amber, "Light");
            }
            var arc = MOFactory.Empty("Arc", p.transform, Vector3.zero).transform;
            arc.localRotation = Quaternion.Euler(18f, 0f, -12f);
            Belt(arc, 0.74f, 30, 250f, 20f, new Vector3(0.03f, 0.024f, 1f), 0.86f, ivory, 3, amber);
            // the two open ends: construction heads
            foreach (float deg in new[] { 20f, 270f })
            {
                float a = deg * Mathf.Deg2Rad;
                var head = MOFactory.Box(arc, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.74f, new Vector3(0.042f, 0.036f, 0.03f), steel, "Head");
                head.transform.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)), Vector3.up);
            }
            p.AddSpinner(arc, Vector3.up, 2.2f);
        }
    }
}

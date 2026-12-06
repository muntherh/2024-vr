using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// THE GATEWAY — the transition world between the orbit and a lab. A vast platform above a sea of clouds:
    /// a lit runway leads to a great ring gate, guarded by four colossal hooded statues, with floating towers in a
    /// dramatic sky. The gate's energy takes the selected major's colour. The visitor approaches in blink steps (a
    /// very short fade, then standing closer) — the camera itself is never moved — and can skip with the trigger.
    /// The platform is deliberately empty of people. Everything is built from code; the statues and towers are
    /// stylised shapes, not sculpted models.
    /// </summary>
    public class Gateway : MonoBehaviour
    {
        public bool Built { get; private set; }
        public float Progress { get; private set; }

        public LightProfile Lighting = new LightProfile(new Vector3(0.12f, -0.42f, -1f), new Color(1f, 0.92f, 0.8f), 1.55f,
            new Color(0.3f, 0.34f, 0.42f), new Color(0.7f, 0.74f, 0.8f), 70f, 430f);

        const float GateZ = 70f, GateY = 9.5f, GateR = 9f, InnerR = 6.5f;
        static readonly float[] Steps = { 30f, 52f };
        static readonly Color EnergyBlue = MOMat.Hex("#7fd0ff");

        public Vector3 StartPoint { get { return transform.TransformPoint(Vector3.zero); } }

        Camera _cam;
        Transform _sky, _static, _live, _swirlA, _swirlB, _core, _pulse;
        Material _trimMat, _swirlMatA, _swirlMatB, _fillMat, _gemMat, _pulseMat;
        Light _gateLight;
        MOLabel _dest, _title, _sub;
        readonly List<Transform> _puffs = new List<Transform>();
        readonly List<Transform> _towers = new List<Transform>();
        readonly List<Vector3> _towerBase = new List<Vector3>();
        Color _accent = EnergyBlue;
        float _time, _surge;
        bool _skipped;

        public void Init(Camera cam) { _cam = cam; }

        static Material Tiled(Material shared, Vector2 scale)
        {
            var m = MOMat.Own(shared);
            m.mainTextureScale = scale;
            return m;
        }

        // ------------------------------------------------------------------------------------------------- build

        public IEnumerator BuildSteps()
        {
            _static = MOFactory.Empty("Static", transform, Vector3.zero).transform;
            _live = MOFactory.Empty("Live", transform, Vector3.zero).transform;

            _sky = MOFactory.Node("Sky", transform, Vector3.zero, Vector3.one * 500f, MOMesh.Sphere(48, 24), MOMat.Glow(Color.white, MOMat.Tex("sky_gate", true), 1000)).transform;
            Progress = 0.1f; yield return null;

            BuildDeck();
            Progress = 0.3f; yield return null;
            BuildGate();
            Progress = 0.5f; yield return null;

            var r = new System.Random(7);
            // The four colossal statues were removed at the owner's request; the platform, towers and gate remain.
            Progress = 0.7f; yield return null;

            Tower(new Vector3(-30f, 58f, 120f), 46f, 7f, r);
            Tower(new Vector3(32f, 66f, 132f), 52f, 7.5f, r);
            Tower(new Vector3(5f, 50f, 185f), 30f, 5f, r);
            Tower(new Vector3(-14f, 40f, 212f), 18f, 3.5f, r);
            Tower(new Vector3(60f, 52f, 70f), 24f, 4f, r);
            Ship(new Vector3(-10f, 0f, 16f), 18f);
            Clouds(r);
            Progress = 0.9f; yield return null;

            MOFactory.Merge(_static.gameObject);
            Built = true;
            Progress = 1f;
        }

        void BuildDeck()
        {
            var deck = MOFactory.Node("Deck", _static, new Vector3(0f, 0f, 28f), new Vector3(64f, 110f, 1f), MOMesh.Quad(8f, 13.75f),
                MOMat.Lit(MOMat.Hex("#8c96a4"), 0.78f, 0.55f, MOMat.Tex("deck_rep", true)));
            deck.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var hull = MOMat.Lit(MOMat.Hex("#20252d"), 0.55f, 0.6f);
            MOFactory.Box(_static, new Vector3(0f, -1.55f, 28f), new Vector3(64f, 3f, 110f), hull, "Deck body");

            // runway with a central light line and amber edge lights
            MOFactory.Box(_static, new Vector3(0f, 0.03f, 31f), new Vector3(8f, 0.06f, 70f), MOMat.Lit(MOMat.Hex("#59636f"), 0.9f, 0.6f), "Runway");
            MOFactory.Box(_static, new Vector3(0f, 0.065f, 31f), new Vector3(0.42f, 0.02f, 70f), MOMat.Flat(MOMat.Hex("#d8ecff")), "Centre line");
            var amber = MOMat.Flat(MOMat.Hex("#ffb45c"));
            for (float z = -2f; z <= 64f; z += 4f)
                for (int sx = -1; sx <= 1; sx += 2)
                    MOFactory.Box(_static, new Vector3(sx * 4.2f, 0.06f, z), new Vector3(0.24f, 0.08f, 0.24f), amber, "Edge light");
            _pulseMat = MOMat.Own(MOMat.Glow(EnergyBlue, MOMat.Tex("glow"), 3020));
            _pulse = MOFactory.Quad(_live, new Vector3(0f, 0.09f, 0f), new Vector2(1.6f, 7f), _pulseMat, "Runway pulse").transform;
            _pulse.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // long side structures and the foreground armour plates around the visitor's balcony
            var lights = MOMat.Flat(MOMat.Hex("#9fd6ff"));
            for (int sx = -1; sx <= 1; sx += 2)
            {
                MOFactory.Box(_static, new Vector3(sx * 30f, 1.2f, 30f), new Vector3(4f, 2.4f, 104f), hull, "Side structure");
                MOFactory.Box(_static, new Vector3(sx * 27.96f, 1.6f, 30f), new Vector3(0.06f, 0.12f, 100f), lights, "Side light");
                MOFactory.Box(_static, new Vector3(sx * 15f, 0.45f, 30f), new Vector3(0.8f, 0.9f, 80f), hull, "Rail");
                for (int k = 0; k < 2; k++)
                {
                    var plate = MOFactory.Box(_static, new Vector3(sx * (9f + k * 7f), 0.7f + k * 0.5f, -3.5f + k * 1.5f), new Vector3(7.5f, 1.4f + k, 5f), hull, "Plate");
                    plate.transform.localRotation = Quaternion.Euler(-6f, sx * (18f + k * 10f), sx * 4f);
                }
            }
            MOUI.Label(_live, new Vector3(0f, 1.05f, 3.2f), "Press the trigger to go straight through the gate", 0.07f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Body);
        }

        void BuildGate()
        {
            var g = MOFactory.Empty("Gate", _static, new Vector3(0f, 0f, GateZ)).transform;
            var gl = MOFactory.Empty("Gate live", _live, new Vector3(0f, 0f, GateZ)).transform;
            var stone = Tiled(MOMat.Lit(MOMat.Hex("#a7a9b0"), 0.5f, 0.75f, MOMat.Tex("statue_rep", true)), new Vector2(3f, 3f));
            var dark = MOMat.Lit(MOMat.Hex("#1a1e25"), 0.55f, 0.65f);

            MOFactory.Box(g, new Vector3(0f, 0.6f, 0.5f), new Vector3(28f, 1.2f, 11f), dark, "Base");
            MOFactory.Box(g, new Vector3(0f, GateY + 0.5f, 2.1f), new Vector3(23f, 20f, 2f), dark, "Frame");
            for (int sx = -1; sx <= 1; sx += 2)
            {
                MOFactory.Box(g, new Vector3(sx * 10.6f, 7f, 0.4f), new Vector3(3.2f, 14f, 5.2f), stone, "Pylon");
                MOFactory.Box(g, new Vector3(sx * 10.6f, 14.4f, 0.4f), new Vector3(3.8f, 0.8f, 5.6f), dark, "Pylon cap");
            }
            var ring = MOFactory.Node("Ring", g, new Vector3(0f, GateY, 0f), Vector3.one,
                MOMesh.RoundedFrame(GateR * 2f, GateR * 2f, GateR, InnerR * 2f, InnerR * 2f, InnerR, 3f, 16), stone);
            ring.name = "Ring";

            _trimMat = MOMat.Own(MOMat.Flat(EnergyBlue));
            MOFactory.Node("Inner trim", gl, new Vector3(0f, GateY, -1.56f), Vector3.one,
                MOMesh.RoundedFrame(InnerR * 2f + 0.5f, InnerR * 2f + 0.5f, InnerR + 0.25f, InnerR * 2f, InnerR * 2f, InnerR, 0.12f, 16), _trimMat);
            MOFactory.Node("Outer trim", gl, new Vector3(0f, GateY, -1.56f), Vector3.one,
                MOMesh.RoundedFrame(GateR * 2f - 0.6f, GateR * 2f - 0.6f, GateR - 0.3f, GateR * 2f - 1f, GateR * 2f - 1f, GateR - 0.5f, 0.12f, 16), _trimMat);

            // chevrons around the ring, each with a light
            for (int i = 0; i < 8; i++)
            {
                float a = (22.5f + i * 45f) * Mathf.Deg2Rad;
                var pos = new Vector3(Mathf.Cos(a) * 7.8f, GateY + Mathf.Sin(a) * 7.8f, -1.9f);
                var ch = MOFactory.Box(g, pos, new Vector3(1.4f, 2.3f, 1.2f), dark, "Chevron");
                ch.transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f);
                var lamp = MOFactory.Box(gl, pos + new Vector3(0f, 0f, -0.62f), new Vector3(0.5f, 0.9f, 0.05f), _trimMat, "Chevron light");
                lamp.transform.localRotation = ch.transform.localRotation;
            }
            var key = MOFactory.Box(g, new Vector3(0f, GateY + GateR + 0.6f, -0.6f), Vector3.one * 2.6f, dark, "Keystone");
            key.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _gemMat = MOMat.Own(MOMat.Flat(EnergyBlue));
            MOFactory.Ball(gl, new Vector3(0f, GateY + GateR + 0.6f, -2.1f), 1.1f, _gemMat, "Gem");

            // the energy: an opaque deep fill, two counter-rotating swirls, a breathing core
            _fillMat = MOMat.Own(MOMat.Flat(EnergyBlue * 0.2f));
            var fill = MOFactory.Node("Energy fill", gl, new Vector3(0f, GateY, 0.2f), Vector3.one * (InnerR * 2f + 0.1f), MOMesh.Disc(64), _fillMat);
            fill.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            _swirlMatA = MOMat.Own(MOMat.Glow(EnergyBlue, MOMat.Tex("swirl"), 3100));
            _swirlMatB = MOMat.Own(MOMat.Glow(EnergyBlue, MOMat.Tex("swirl"), 3101));
            _swirlA = Spinner(gl, "Swirl A", InnerR * 2f, 0.1f, _swirlMatA);
            _swirlB = Spinner(gl, "Swirl B", InnerR * 1.6f, 0.0f, _swirlMatB);
            _core = MOFactory.Quad(gl, new Vector3(0f, GateY, -0.1f), Vector2.one, MOMat.Glow(new Color(1f, 1f, 1f, 0.85f), MOMat.Tex("glow"), 3102), "Core").transform;
            MOFactory.Quad(gl, new Vector3(0f, GateY, -0.15f), Vector2.one * 5f, MOMat.Glow(new Color(1f, 1f, 1f, 0.9f), MOMat.Tex("flare"), 3103), "Flare");
            _gateLight = Kit.PointLight(gl, new Vector3(0f, GateY, -6f), EnergyBlue, 3f, 45f);

            _dest = MOUI.Label(gl, new Vector3(0f, GateY + GateR + 5.6f, -1f), "", 1.0f, EnergyBlue, TextAnchor.MiddleCenter, MOFont.Mono);
            _title = MOUI.Label(gl, new Vector3(0f, GateY + GateR + 3.8f, -1f), "", 1.7f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Display);
            _sub = MOUI.Label(gl, new Vector3(0f, 2.2f, -6.2f), "", 0.55f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Body);
        }

        static Transform Spinner(Transform parent, string name, float diameter, float zOffset, Material mat)
        {
            var go = MOFactory.Node(name, parent, new Vector3(0f, GateY, zOffset), Vector3.one * diameter, MOMesh.Disc(64), mat);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            return go.transform;
        }

        /// <summary>A colossal hooded guardian (stylised): robe, broad shoulders, swept crest, arms at its sides, glowing seams.</summary>
        void Statue(Vector3 basePos, Vector3 facing, float height)
        {
            float s = height / 40f;
            var t = MOFactory.Empty("Statue", _static, basePos).transform;
            t.localRotation = Quaternion.LookRotation(facing.normalized, Vector3.up);
            var metal = Tiled(MOMat.Lit(MOMat.Hex("#b7b2a8"), 0.5f, 0.7f, MOMat.Tex("statue_rep", true)), new Vector2(4f, 5f));
            var seam = MOMat.Flat(MOMat.Hex("#8fd2ff"));

            MOFactory.Box(t, new Vector3(0f, -6f * s, 0f), new Vector3(13f, 12f, 13f) * s, MOMat.Lit(MOMat.Hex("#1d2129"), 0.5f, 0.6f), "Pedestal");
            MOFactory.Node("Robe", t, new Vector3(0f, 13f * s, 0f), new Vector3(9.5f, 26f, 8f) * s, MOMesh.Frustum(0.6f, 28), metal);
            MOFactory.Node("Chest", t, new Vector3(0f, 28.5f * s, 0.1f * s), new Vector3(5.7f, 5f, 4.8f) * s, MOMesh.Frustum(1.25f, 24), metal);
            var shoulders = MOFactory.Ball(t, new Vector3(0f, 31.2f * s, 0f), 1f, metal, "Shoulders");
            shoulders.transform.localScale = new Vector3(10f, 3.2f, 5f) * s;
            MOFactory.Cyl(t, new Vector3(0f, 33.4f * s, 0.3f * s), 2f * s, 3f * s, metal, "Neck");
            var head = MOFactory.Empty("Head", t, new Vector3(0f, 36f * s, 0.6f * s)).transform;
            head.localRotation = Quaternion.Euler(24f, 0f, 0f);
            var crest = MOFactory.Ball(head, new Vector3(0f, 0.6f * s, 1.4f * s), 1f, metal, "Crest");
            crest.transform.localScale = new Vector3(3f, 3.6f, 9f) * s;
            var hood = MOFactory.Ball(head, new Vector3(0f, -0.4f * s, -0.6f * s), 1f, metal, "Hood");
            hood.transform.localScale = new Vector3(3.8f, 4.6f, 4.4f) * s;

            for (int sx = -1; sx <= 1; sx += 2)
            {
                var shoulder = new Vector3(sx * 4.4f, 30.5f, 0.2f) * s;
                var hand = new Vector3(sx * 4.6f, 14f, 1.4f) * s;
                var arm = MOFactory.Node("Arm", t, (shoulder + hand) * 0.5f, new Vector3(2.4f * s, Vector3.Distance(shoulder, hand), 2.4f * s), MOMesh.Frustum(0.75f, 18), metal);
                arm.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (hand - shoulder).normalized); // narrow end at the hand
                var palm = MOFactory.Ball(t, hand + new Vector3(0f, -1f, 0f) * s, 1f, metal, "Hand");
                palm.transform.localScale = new Vector3(1.6f, 2.6f, 1.6f) * s;
            }

            // glowing seams down the front of the robe, following its taper
            foreach (float deg in new[] { -26f, -9f, 9f, 26f })
            {
                float a = (90f + deg) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var bottom = new Vector3(dir.x * 4.78f, 1.5f, dir.z * 4.02f) * s;
                var top = new Vector3(dir.x * 2.9f, 25.5f, dir.z * 2.45f) * s;
                MOFactory.Rod(t, bottom, top, 0.22f * s, seam, "Seam");
            }
            for (int i = 0; i < 6; i++)
                MOFactory.Box(t, new Vector3((i - 2.5f) * 0.9f, 29f, 2.95f) * s, Vector3.one * 0.28f * s, seam, "Chest light");
        }

        /// <summary>A floating tower: a stack of offset slabs with lit windows, a crown and a hanging spike. It drifts slowly.</summary>
        void Tower(Vector3 pos, float height, float width, System.Random r)
        {
            var t = MOFactory.Empty("Tower", _live, pos).transform;
            t.localRotation = Quaternion.Euler(0f, (float)r.NextDouble() * 360f, 0f);
            var skin = Tiled(MOMat.Lit(Color.white, 0.4f, 0.5f, MOMat.Tex("tower_rep", true)), new Vector2(1f, height / 12f));
            var dark = MOMat.Lit(MOMat.Hex("#1c2028"), 0.5f, 0.6f);
            var warm = MOMat.Flat(MOMat.Hex("#ffb45c"));
            MOFactory.Box(t, Vector3.zero, new Vector3(width, height, width * 0.8f), skin, "Core");
            for (int k = 0; k < 4; k++)
            {
                float y = ((float)r.NextDouble() - 0.5f) * height * 0.8f;
                float h = height * (0.15f + 0.25f * (float)r.NextDouble());
                var off = new Vector3(((float)r.NextDouble() - 0.5f) * width * 0.9f, y, ((float)r.NextDouble() - 0.5f) * width * 0.7f);
                MOFactory.Box(t, off, new Vector3(width * 0.6f, h, width * 0.7f), k % 2 == 0 ? skin : dark, "Slab");
                MOFactory.Box(t, off + new Vector3(0f, h * 0.3f, -width * 0.36f), new Vector3(width * 0.3f, 0.35f, 0.05f), warm, "Window band");
            }
            var spike = MOFactory.Node("Spike", t, new Vector3(0f, -height * 0.5f - width * 0.6f, 0f), new Vector3(width * 0.8f, width * 1.2f, width * 0.7f), MOMesh.Frustum(0f, 6), dark);
            spike.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);
            MOFactory.Node("Crown", t, new Vector3(0f, height * 0.5f + width * 0.4f, 0f), new Vector3(width * 0.6f, width * 0.8f, width * 0.5f), MOMesh.Frustum(0.2f, 6), dark);
            _towers.Add(t);
            _towerBase.Add(pos);
        }

        void Ship(Vector3 pos, float yaw)
        {
            var t = MOFactory.Empty("Ship", _static, pos).transform;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var hullMat = MOMat.Lit(MOMat.Hex("#3a414c"), 0.7f, 0.7f);
            var darkMat = MOMat.Lit(MOMat.Hex("#171b21"), 0.6f, 0.5f);
            var glass = MOMat.Lit(MOMat.Hex("#1b3550"), 0.95f, 0.3f);
            MOFactory.Box(t, new Vector3(0f, 1.2f, 0f), new Vector3(2.4f, 1.1f, 8.5f), hullMat, "Fuselage");
            var nose = MOFactory.Node("Nose", t, new Vector3(0f, 1.2f, 5.75f), new Vector3(2.4f, 3f, 1.1f), MOMesh.Frustum(0.2f, 12), hullMat);
            nose.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var canopy = MOFactory.Ball(t, new Vector3(0f, 1.8f, 2.3f), 1f, glass, "Canopy");
            canopy.transform.localScale = new Vector3(1.5f, 0.8f, 3f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var wing = MOFactory.Box(t, new Vector3(sx * 3.3f, 1f, -1.2f), new Vector3(4.6f, 0.18f, 3.2f), darkMat, "Wing");
                wing.transform.localRotation = Quaternion.Euler(0f, sx * 14f, -sx * 6f);
                var engine = MOFactory.Cyl(t, new Vector3(sx * 1.35f, 1.15f, -4.4f), 1.15f, 2.6f, darkMat, "Engine");
                engine.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var glow = MOFactory.Cyl(t, new Vector3(sx * 1.35f, 1.15f, -5.72f), 0.9f, 0.05f, MOMat.Flat(EnergyBlue), "Exhaust");
                glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var flare = MOFactory.Quad(_live, pos + Quaternion.Euler(0f, yaw, 0f) * new Vector3(sx * 1.35f, 1.15f, -6.2f), Vector2.one * 2.2f, MOMat.Glow(new Color(0.5f, 0.82f, 1f, 0.8f), MOMat.Tex("glow"), 3010), "Exhaust glow");
                _puffs.Add(flare.transform); // turn to face the visitor like the clouds
                MOFactory.Box(t, new Vector3(sx * 0.9f, 0.3f, 2.5f), new Vector3(0.15f, 0.6f, 0.15f), darkMat, "Strut");
                MOFactory.Box(t, new Vector3(sx * 1.4f, 0.3f, -3f), new Vector3(0.15f, 0.6f, 0.15f), darkMat, "Strut");
            }
        }

        void Clouds(System.Random r)
        {
            var mats = new Material[3];
            for (int i = 0; i < 3; i++) mats[i] = MOMat.Glow(Color.white, MOMat.Tex("cloud_puff_" + i), 2950);
            for (int i = 0; i < 46; i++)
            {
                Vector3 p;
                if (i < 30)
                {
                    float side = i % 2 == 0 ? -1f : 1f;
                    p = new Vector3(side * (34f + (float)r.NextDouble() * 30f), -6f + (float)r.NextDouble() * 9f, -20f + (float)r.NextDouble() * 150f);
                }
                else p = new Vector3(((float)r.NextDouble() - 0.5f) * 70f, -5f + (float)r.NextDouble() * 8f, 84f + (float)r.NextDouble() * 60f);
                float size = 14f + (float)r.NextDouble() * 18f;
                var q = MOFactory.Quad(_live, p, new Vector2(size, size), mats[i % 3], "Cloud");
                _puffs.Add(q.transform);
            }
        }

        // -------------------------------------------------------------------------------------------- per visit

        /// <summary>Colours the gate's energy and writes the destination above it.</summary>
        public void SetDestination(MajorDefinition major, int index)
        {
            _accent = MOMat.Hex(major.Accent);
            var light = Color.Lerp(_accent, Color.white, 0.35f);
            _trimMat.color = _accent;
            _gemMat.color = light;
            _fillMat.color = new Color(_accent.r * 0.2f, _accent.g * 0.2f, _accent.b * 0.25f, 1f);
            _swirlMatA.color = new Color(light.r, light.g, light.b, 0.95f);
            _swirlMatB.color = new Color(_accent.r, _accent.g, _accent.b, 0.7f);
            _pulseMat.color = new Color(light.r, light.g, light.b, 0.9f);
            _gateLight.color = _accent;
            _dest.Set("DESTINATION " + (index + 1).ToString("00") + " / " + MajorCatalog.All.Length.ToString("00"));
            _dest.Color = light;
            _title.Set(major.Title.ToUpperInvariant());
            _sub.Set(major.EnterLabel);
            _surge = 0f;
            _time = 0f;
        }

        IEnumerator Hold(MORig rig, float seconds)
        {
            float t = 0f;
            while (t < seconds && !_skipped)
            {
                if (rig.PressedThisFrame) _skipped = true;
                t += Time.deltaTime;
                yield return null;
            }
        }

        /// <summary>The approach: a look from the runway, two blink steps toward the gate, then the gate opens fully.</summary>
        public IEnumerator Crossing(MOApp app)
        {
            var rig = app.Rig;
            _skipped = false;
            _surge = 0f;
            yield return Hold(rig, MOTween.ReducedMotion ? 1.2f : 2f);
            if (!MOTween.ReducedMotion)
            {
                foreach (float z in Steps)
                {
                    if (_skipped) break;
                    app.Audio.Tick();
                    yield return rig.FadeTo(1f, 0.14f);
                    rig.Place(transform.TransformPoint(new Vector3(0f, 0f, z)), transform.eulerAngles.y);
                    yield return rig.FadeTo(0f, 0.2f);
                    yield return Hold(rig, 1.6f);
                }
            }
            app.Audio.Whoosh();
            float t = 0f, seconds = MOTween.ReducedMotion ? 0.2f : 1.1f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                _surge = Mathf.Clamp01(t / seconds);
                yield return null;
            }
        }

        void LateUpdate()
        {
            if (!Built) return;
            float dt = Time.deltaTime;
            _time += dt;
            var eye = _cam != null ? _cam.transform.position : transform.position;
            _sky.position = eye;

            float spin = 1f + _surge * 5f;
            _swirlA.Rotate(0f, 24f * spin * dt, 0f, Space.Self);
            _swirlB.Rotate(0f, -38f * spin * dt, 0f, Space.Self);
            _core.localScale = Vector3.one * (7f * (1f + 0.06f * Mathf.Sin(_time * 2.3f)) + _surge * 10f);
            _gateLight.intensity = 3f + _surge * 6f;
            _pulse.localPosition = new Vector3(0f, 0.09f, Mathf.Repeat(_time * 26f, 72f) - 4f);

            for (int i = 0; i < _towers.Count; i++)
            {
                _towers[i].localPosition = _towerBase[i] + new Vector3(0f, Mathf.Sin(_time * 0.3f + i * 1.7f) * 1.4f, 0f);
                _towers[i].Rotate(0f, 0.6f * dt, 0f, Space.Self);
            }
            foreach (var puff in _puffs)
            {
                var dir = puff.position - eye;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f) puff.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
        }
    }
}

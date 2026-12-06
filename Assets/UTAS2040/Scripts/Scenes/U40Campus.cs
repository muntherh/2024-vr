using System.Collections;
using System.Collections.Generic;
using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// The campus, twice. Today's UTAS Muscat (a built-in stand-in until a real scan is put in the slot
    /// "campus_today"), then the same campus in 2040: the old buildings sink into a plane of light and dissolve into
    /// thousands of points, the points stream up and over and settle on the new buildings as they rise. After that the
    /// visitor can point at any new building to see its digital twin and what it is for.
    /// </summary>
    public class U40Campus : MonoBehaviour
    {
        class Twin
        {
            public string Id;
            public GameObject Root, Wire, Hover, Card;
            public Bounds Box;
            public float Until;
        }

        U40App _app;
        Transform _today, _future, _plane;
        Material _planeMat;
        readonly List<Transform> _todayParts = new List<Transform>();
        readonly List<Transform> _futureParts = new List<Transform>();
        readonly List<Bounds> _todayBoxes = new List<Bounds>();
        readonly List<Bounds> _futureBoxes = new List<Bounds>();
        readonly List<Twin> _twins = new List<Twin>();
        readonly List<Transform> _spinners = new List<Transform>();
        readonly List<Transform> _drones = new List<Transform>();
        readonly List<Transform> _people = new List<Transform>();
        readonly List<Transform> _pods = new List<Transform>();
        U40Points _points;
        Vector3[] _a, _b, _h1, _h2;
        float[] _delay;
        Coroutine _transform;

        public float Progress { get; private set; }
        public bool Transformed { get; private set; }

        public IEnumerator Build(U40App app)
        {
            _app = app;
            _today = MOFactory.Empty("Campus today", transform, Vector3.zero).transform;
            _future = MOFactory.Empty("Campus 2040", transform, Vector3.zero).transform;

            BuildGrounds();
            Progress = 0.1f;
            yield return null;
            BuildToday();
            Progress = 0.35f;
            yield return null;
            BuildPalms();
            Progress = 0.45f;
            yield return null;
            BuildFuture();
            Progress = 0.8f;
            yield return null;
            BuildTransformation();
            Progress = 1f;
            ResetState();
        }

        // --------------------------------------------------------------------------------------------- grounds

        void BuildGrounds()
        {
            var g = MOFactory.Empty("Grounds", transform, Vector3.zero).transform;
            Flat(g, new Vector3(0f, 0.25f, 95f), new Vector2(320f, 330f), MOMat.Lit(MOMat.Hex("#d6ccb9"), 0.15f), "Campus paving");
            Flat(g, new Vector3(0f, 0.3f, 95f), new Vector2(18f, 330f), MOMat.Lit(MOMat.Hex("#b9ab95"), 0.2f), "Boulevard");
            var lawn = MOMat.Lit(MOMat.Hex("#6e9a4f"), 0.1f);
            foreach (var p in new[] { new Vector3(-24f, 0.3f, 80f), new Vector3(24f, 0.3f, 80f), new Vector3(-24f, 0.3f, 150f), new Vector3(24f, 0.3f, 150f) })
                Flat(g, p, new Vector2(18f, 50f), lawn, "Lawn");
            // the gate, with the official university logo
            var stone = MOMat.Lit(MOMat.Hex("#e4dccb"), 0.2f);
            MOFactory.Box(g, new Vector3(-10f, 5f, -20f), new Vector3(2.4f, 10f, 2.4f), stone, "Gate pillar");
            MOFactory.Box(g, new Vector3(10f, 5f, -20f), new Vector3(2.4f, 10f, 2.4f), stone, "Gate pillar");
            MOFactory.Box(g, new Vector3(0f, 10.8f, -20f), new Vector3(23f, 2.4f, 2.4f), stone, "Gate lintel");
            var logo = MOMat.Tex("utas_logo");
            if (logo != null) MOFactory.Quad(g, new Vector3(0f, 14.6f, -20.2f), U40Cabin.Aspect(logo, 4.6f), MOMat.Lit(Color.white, 0.1f, 0f, logo), "UTAS logo board");
            MOUI.Label(g, new Vector3(0f, 10.8f, -21.25f), "جامعة التقنية والعلوم التطبيقية — مسقط", 0.95f, MOMat.Hex("#24364f"), TextAnchor.MiddleCenter, MOFont.ArabicBold);
            MOFactory.Merge(g.gameObject);
        }

        static GameObject Flat(Transform parent, Vector3 pos, Vector2 size, Material mat, string name)
        {
            var q = MOFactory.Quad(parent, pos, size, mat, name);
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return q;
        }

        // ----------------------------------------------------------------------------------------------- today

        void BuildToday()
        {
            var scan = U40Assets.Spawn("campus_today", _today, new Vector3(0f, 0f, 100f), 0f, 280f);
            if (scan != null)
            {
                _todayParts.Add(scan.transform);
                _todayBoxes.Add(U40Build.LocalBounds(scan, transform));
                return;
            }
            var sand = U40Build.Facade(11, MOMat.Hex("#d8c4a2"), MOMat.Hex("#2f3a44"), 4, 3, 0.55f, 0.5f, 0f, new Vector2(12f, 10.8f));
            var white = U40Build.Facade(12, MOMat.Hex("#e8e2d4"), MOMat.Hex("#34414c"), 4, 3, 0.5f, 0.55f, 0f, new Vector2(12f, 10.8f));
            var mats = new[] { MOMat.Lit(Color.white, 0.15f, 0f, sand.Albedo), MOMat.Lit(Color.white, 0.15f, 0f, white.Albedo) };
            var parapet = MOMat.Lit(MOMat.Hex("#bba98b"), 0.1f);
            // centre x, centre z, width, height, depth, skin (the boulevard at x = 0 stays clear for the rail)
            float[,] b =
            {
                { -55, 45, 46, 14, 30, 0 }, { 55, 45, 46, 14, 30, 1 }, { -62, 112, 40, 18, 40, 1 }, { 62, 112, 40, 18, 40, 0 },
                { -52, 186, 56, 12, 34, 0 }, { 52, 186, 56, 12, 34, 1 }, { 0, 240, 72, 16, 24, 1 },
                { -118, 70, 24, 10, 60, 1 }, { 118, 70, 24, 10, 60, 0 }, { -112, 172, 30, 10, 40, 0 }, { 112, 172, 30, 10, 40, 1 },
                { -32, -4, 20, 8, 14, 0 },
            };
            for (int i = 0; i < b.GetLength(0); i++)
            {
                var size = new Vector3(b[i, 2], b[i, 3], b[i, 4]);
                var pos = new Vector3(b[i, 0], 0f, b[i, 1]);
                var part = MOFactory.Empty("Building today " + i, _today, pos).transform;
                U40Build.Building(part, Vector3.zero, size, mats[(int)b[i, 5]], sand.Tile);
                // a parapet around the roof, a little darker
                float hx = size.x * 0.5f, hz = size.z * 0.5f, y = size.y + 0.45f;
                MOFactory.Box(part, new Vector3(0f, y, -hz), new Vector3(size.x, 0.9f, 0.5f), parapet, "Parapet");
                MOFactory.Box(part, new Vector3(0f, y, hz), new Vector3(size.x, 0.9f, 0.5f), parapet, "Parapet");
                MOFactory.Box(part, new Vector3(-hx, y, 0f), new Vector3(0.5f, 0.9f, size.z), parapet, "Parapet");
                MOFactory.Box(part, new Vector3(hx, y, 0f), new Vector3(0.5f, 0.9f, size.z), parapet, "Parapet");
                MOFactory.Merge(part.gameObject);
                _todayParts.Add(part);
                _todayBoxes.Add(new Bounds(pos + Vector3.up * size.y * 0.5f, size));
            }
        }

        void BuildPalms()
        {
            var root = MOFactory.Empty("Palms", transform, Vector3.zero);
            var trunk = MOMat.Lit(MOMat.Hex("#8a6a4a"), 0.1f);
            var leaf = MOMat.Lit(MOMat.Hex("#3f7a3a"), 0.2f);
            var rnd = new System.Random(5);
            for (float z = -8f; z < 228f; z += 15f)
                foreach (float x in new[] { -12f, 12f })
                    Palm(root.transform, new Vector3(x, 0.3f, z), U40Build.Range(rnd, 8f, 11f), trunk, leaf, rnd);
            MOFactory.Merge(root);
        }

        static void Palm(Transform parent, Vector3 basePos, float height, Material trunk, Material leaf, System.Random rnd)
        {
            MOFactory.Node("Trunk", parent, basePos + Vector3.up * height * 0.5f, new Vector3(0.55f, height, 0.55f), MOMesh.Frustum(0.7f, 8), trunk);
            var top = basePos + Vector3.up * height;
            int fronds = 7;
            float turn = (float)rnd.NextDouble() * 360f;
            for (int i = 0; i < fronds; i++)
            {
                float a = turn + i * 360f / fronds;
                var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                var mid = top + dir * 2.2f + Vector3.up * 0.4f;
                var tip = top + dir * 4.3f - Vector3.up * 1.1f;
                MOFactory.Rod(parent, top, mid, 0.5f, leaf, "Frond");
                MOFactory.Rod(parent, mid, tip, 0.38f, leaf, "Frond");
            }
        }

        // ---------------------------------------------------------------------------------------------- future

        void BuildFuture()
        {
            var glass = U40Build.Facade(21, MOMat.Hex("#9fb7c8"), MOMat.Hex("#3a6788"), 6, 4, 0.86f, 0.78f, 0.55f, new Vector2(12f, 12f));
            var glassMat = U40Build.Emissive(Color.white, glass.Albedo, glass.Emission, new Color(1f, 0.9f, 0.75f), 0.9f, 0.15f, 0f, 1.6f);
            var warm = U40Build.Facade(22, MOMat.Hex("#ece6da"), MOMat.Hex("#4a6a82"), 4, 3, 0.7f, 0.62f, 0.65f, new Vector2(10f, 9f));
            var warmMat = U40Build.Emissive(Color.white, warm.Albedo, warm.Emission, new Color(1f, 0.85f, 0.6f), 0.5f, 0.1f, 0f, 1.5f);
            var dark = U40Build.Facade(23, MOMat.Hex("#1b2433"), MOMat.Hex("#0e3a4a"), 6, 4, 0.9f, 0.4f, 0.8f, new Vector2(12f, 8f));
            var darkMat = U40Build.Emissive(Color.white, dark.Albedo, dark.Emission, new Color(0.3f, 0.95f, 1f), 0.85f, 0.2f, 0.15f, 1.8f);
            var led = U40Build.Emissive(MOMat.Hex("#0b2b2b"), null, null, U40Cabin.Teal, 0.4f, 0f, 1.2f, 2.6f);
            var steel = MOMat.Lit(MOMat.Hex("#c9d0db"), 0.7f, 0.6f);
            var panel = MOMat.Lit(MOMat.Hex("#16284a"), 0.92f, 0.7f);
            var green = MOMat.Lit(MOMat.Hex("#5f9a48"), 0.15f);

            var whole = U40Assets.Spawn("campus_2040", _future, new Vector3(0f, 0f, 120f), 0f, 280f);
            if (whole != null)
            {
                _futureParts.Add(whole.transform);
                _futureBoxes.Add(U40Build.LocalBounds(whole, transform));
            }
            else
            {
                // the new buildings stand where the cabin looks after the change (it crawls from z 150 to 265),
                // the tallest one ahead on the left, within the 80 m reach of the pointer
                Part("ai_tower", new Vector3(-44f, 0f, 228f), 34f, "b.ai", p =>
                {
                    for (int i = 0; i < 18; i++)
                    {
                        var slab = U40Build.Building(p, new Vector3(0f, i * 4f, 0f), new Vector3(24f, 3.7f, 24f), glassMat, glass.Tile, i * 3.5f, "Floor");
                        MOFactory.Box(p, new Vector3(0f, i * 4f + 3.85f, 0f), new Vector3(25.2f, 0.3f, 25.2f), led, "Band").transform.localRotation = Quaternion.Euler(0f, i * 3.5f + 1.75f, 0f);
                        slab.name = "Floor " + i;
                    }
                    MOFactory.Cyl(p, new Vector3(0f, 78f, 0f), 0.5f, 12f, steel, "Mast");
                    return new Bounds(new Vector3(0f, 36f, 0f), new Vector3(34f, 72f, 34f));
                });
                Part("cyber_centre", new Vector3(52f, 0f, 120f), 40f, "b.cyber", p =>
                {
                    U40Build.Building(p, Vector3.zero, new Vector3(38f, 24f, 38f), darkMat, dark.Tile);
                    float h = 24f, s = 19f;
                    foreach (var x in new[] { -s, s })
                        foreach (var z in new[] { -s, s })
                            MOFactory.Box(p, new Vector3(x, h * 0.5f, z), new Vector3(0.6f, h, 0.6f), led, "Edge");
                    foreach (var z in new[] { -s, s }) { MOFactory.Box(p, new Vector3(0f, h, z), new Vector3(38f, 0.6f, 0.6f), led, "Edge"); MOFactory.Box(p, new Vector3(0f, 0.3f, z), new Vector3(38f, 0.6f, 0.6f), led, "Edge"); }
                    foreach (var x in new[] { -s, s }) { MOFactory.Box(p, new Vector3(x, h, 0f), new Vector3(0.6f, 0.6f, 38f), led, "Edge"); MOFactory.Box(p, new Vector3(x, 0.3f, 0f), new Vector3(0.6f, 0.6f, 38f), led, "Edge"); }
                    // a slow shield hologram above the roof
                    var shield = MOFactory.Empty("Shield", p.parent, new Vector3(0f, h + 12f, 0f)).transform; // outside the merged body: it turns
                    var holo = MOMat.Glow(new Color(0.3f, 0.95f, 1f, 0.55f), null, 3030);
                    var r1 = MOFactory.Node("Ring", shield, Vector3.zero, Vector3.one, MOMesh.Annulus(8.5f, 9.3f, 72), holo);
                    r1.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    var r2 = MOFactory.Node("Ring", shield, Vector3.zero, Vector3.one, MOMesh.Annulus(6f, 6.4f, 72), holo);
                    r2.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    MOFactory.Ball(shield, Vector3.zero, 3.2f, MOMat.Glow(new Color(0.3f, 0.95f, 1f, 0.8f), MOMat.Tex("glow"), 3031), "Core");
                    _spinners.Add(shield);
                    return new Bounds(new Vector3(0f, 18f, 0f), new Vector3(40f, 36f, 40f));
                });
                Part("robotics_dome", new Vector3(55f, 0f, 205f), 44f, "b.robot", p =>
                {
                    MOFactory.Node("Dome", p, Vector3.zero, Vector3.one * 44f, MOMesh.Sphere(48, 24), MOMat.Lit(MOMat.Hex("#a9cfe8"), 0.92f, 0.35f));
                    MOFactory.Node("Base ring", p, new Vector3(0f, 0.4f, 0f), Vector3.one, MOMesh.Annulus(21.6f, 23f, 96), led);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f;
                        var rib = MOFactory.Empty("Rib", p, Vector3.zero).transform;
                        rib.localRotation = Quaternion.Euler(0f, a, 0f);
                        MOFactory.Node("Arc", rib, Vector3.zero, new Vector3(0.6f, 44.4f, 44.4f), MOMesh.Annulus(0.497f, 0.503f, 64), steel).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    }
                    return new Bounds(new Vector3(0f, 11f, 0f), new Vector3(44f, 22f, 44f));
                });
                Part("data_centre", new Vector3(-58f, 0f, 150f), 60f, "b.data", p =>
                {
                    U40Build.Building(p, Vector3.zero, new Vector3(60f, 9f, 26f), darkMat, dark.Tile);
                    MOFactory.Box(p, new Vector3(0f, 4.5f, -13.2f), new Vector3(58f, 0.6f, 0.3f), led, "Vent light");
                    MOFactory.Box(p, new Vector3(0f, 4.5f, 13.2f), new Vector3(58f, 0.6f, 0.3f), led, "Vent light");
                    for (int x = 0; x < 6; x++)
                        for (int z = 0; z < 3; z++)
                        {
                            var pos = new Vector3(-25f + x * 10f, 13f, -8f + z * 8f);
                            MOFactory.Box(p, pos, new Vector3(9f, 0.25f, 7f), panel, "Solar panel").transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                            MOFactory.Cyl(p, pos - Vector3.up * 2f, 0.3f, 4f, steel, "Post");
                        }
                    return new Bounds(new Vector3(0f, 7f, 0f), new Vector3(60f, 14f, 26f));
                });
                Part("startup_hub", new Vector3(-52f, 0f, 70f), 40f, "b.startup", p =>
                {
                    U40Build.Building(p, Vector3.zero, new Vector3(36f, 9f, 24f), warmMat, warm.Tile);
                    U40Build.Building(p, new Vector3(7f, 9f, -3f), new Vector3(32f, 9f, 22f), warmMat, warm.Tile);
                    U40Build.Building(p, new Vector3(-5f, 18f, 1f), new Vector3(28f, 9f, 20f), warmMat, warm.Tile);
                    MOFactory.Box(p, new Vector3(-12f, 9.15f, 6f), new Vector3(10f, 0.3f, 10f), green, "Green roof");
                    MOFactory.Box(p, new Vector3(13f, 18.15f, -4f), new Vector3(8f, 0.3f, 12f), green, "Green roof");
                    MOFactory.Box(p, new Vector3(-5f, 27.15f, 1f), new Vector3(28f, 0.3f, 20f), green, "Green roof");
                    MOFactory.Box(p, new Vector3(0f, 27.4f, 0f), new Vector3(29f, 0.3f, 0.3f), led, "Roof light");
                    return new Bounds(new Vector3(0f, 13.5f, 0f), new Vector3(44f, 27f, 30f));
                });
            }

            BuildPlaza(panel, led, steel);
            BuildMovers(steel);
        }

        /// <summary>One 2040 building: a slot model if there is one, else the built-in version; selectable as a digital twin.</summary>
        void Part(string slot, Vector3 pos, float fit, string textId, System.Func<Transform, Bounds> build)
        {
            var root = MOFactory.Empty("2040 " + slot, _future, pos);
            Bounds box;
            var model = U40Assets.Spawn(slot, root.transform, Vector3.zero, 0f, fit);
            if (model != null) box = U40Build.LocalBounds(model, root.transform);
            else
            {
                var body = MOFactory.Empty("Body", root.transform, Vector3.zero);
                box = build(body.transform);
                MOFactory.Merge(body);
            }
            _futureParts.Add(root.transform);
            _futureBoxes.Add(new Bounds(pos + box.center, box.size));
            var twin = new Twin { Id = textId, Root = root, Box = box };
            MOFactory.Hit(root, box.size, box.center);
            var target = MOTarget.Add(root, () => ShowTwin(twin));
            target.HoverScale = 1f;
            target.OnHover = on => HoverTwin(twin, on);
            _twins.Add(twin);
        }

        void BuildPlaza(Material panel, Material led, Material steel)
        {
            var plaza = MOFactory.Empty("Solar plaza", _future, new Vector3(0f, 0f, 145f)).transform;
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f;
                var arm = MOFactory.Empty("Petal", plaza, Vector3.zero).transform;
                arm.localRotation = Quaternion.Euler(0f, a, 0f);
                MOFactory.Box(arm, new Vector3(0f, 12f, 21f), new Vector3(10f, 0.3f, 13f), panel, "Panel").transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                MOFactory.Box(arm, new Vector3(0f, 11.75f, 27.4f), new Vector3(10f, 0.2f, 0.25f), led, "Edge");
                MOFactory.Cyl(arm, new Vector3(0f, 6f, 17f), 0.45f, 12f, steel, "Column");
            }
            MOFactory.Merge(plaza.gameObject);
            _futureParts.Add(plaza);
            _futureBoxes.Add(new Bounds(new Vector3(0f, 12f, 145f), new Vector3(56f, 2f, 56f)));

            // students walking with their AI tutors (soft holograms)
            var holo = MOMat.Glow(new Color(0.45f, 0.95f, 1f, 0.75f), MOMat.Tex("glow"), 3040);
            var person = MOMat.Lit(MOMat.Hex("#e8e4dc"), 0.3f);
            var rnd = new System.Random(9);
            for (int i = 0; i < 14; i++)
            {
                var walker = MOFactory.Empty("~Walker", _future, new Vector3(0f, 0.3f, 145f)).transform;
                MOFactory.Cyl(walker, new Vector3(0f, 0.85f, 0f), 0.5f, 1.7f, person, "Student");
                MOFactory.Ball(walker, new Vector3(0f, 1.85f, 0f), 0.4f, person, "Head");
                MOFactory.Ball(walker, new Vector3(0.8f, 1.6f, 0.2f), 0.7f, holo, "AI tutor");
                walker.localRotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
                _people.Add(walker);
            }
        }

        void BuildMovers(Material steel)
        {
            var body = MOMat.Lit(MOMat.Hex("#f2f4f7"), 0.8f, 0.3f);
            var light = MOMat.Flat(U40Cabin.Teal);
            for (int i = 0; i < 12; i++)
            {
                var drone = MOFactory.Empty("~Drone", _future, Vector3.zero).transform;
                var slot = U40Assets.Spawn("drone", drone, Vector3.zero, 0f, 1.6f);
                if (slot == null)
                {
                    MOFactory.Box(drone, Vector3.zero, new Vector3(0.8f, 0.25f, 0.8f), body, "Body");
                    foreach (var c in new[] { new Vector3(0.7f, 0.1f, 0.7f), new Vector3(-0.7f, 0.1f, 0.7f), new Vector3(0.7f, 0.1f, -0.7f), new Vector3(-0.7f, 0.1f, -0.7f) })
                        MOFactory.Node("Rotor", drone, c, new Vector3(0.9f, 0.02f, 0.9f), MOMesh.Disc(16), MOMat.Glow(new Color(1f, 1f, 1f, 0.35f)));
                    MOFactory.Box(drone, new Vector3(0f, -0.2f, 0f), new Vector3(0.5f, 0.3f, 0.5f), MOMat.Lit(U40Cabin.Gold, 0.4f), "Parcel");
                    MOFactory.Ball(drone, new Vector3(0f, 0.18f, 0.42f), 0.15f, light, "Light");
                }
                drone.localScale = Vector3.one * 2.2f; // readable from the cabin
                _drones.Add(drone);
            }
            for (int i = 0; i < 4; i++)
            {
                var pod = MOFactory.Empty("~Shuttle", _future, Vector3.zero).transform;
                var slot = U40Assets.Spawn("shuttle", pod, Vector3.zero, 0f, 4.5f);
                if (slot == null)
                {
                    MOFactory.Node("Body", pod, new Vector3(0f, 1.3f, 0f), new Vector3(2.4f, 2.2f, 4.6f), MOMesh.Sphere(20, 10), body);
                    MOFactory.Box(pod, new Vector3(0f, 1.5f, 0f), new Vector3(2.46f, 0.7f, 3.4f), MOMat.Lit(MOMat.Hex("#1d2b3c"), 0.9f, 0.5f), "Windows");
                    MOFactory.Box(pod, new Vector3(0f, 0.5f, 0f), new Vector3(2.5f, 0.12f, 4.2f), light, "Strip");
                }
                _pods.Add(pod);
            }
        }

        // ---------------------------------------------------------------------------------------- transformation

        void BuildTransformation()
        {
            _planeMat = MOMat.Own(MOMat.Glow(new Color(0.3f, 0.95f, 1f, 0f), MOMat.Tex("glow"), 3045));
            _plane = MOFactory.Node("Time plane", transform, new Vector3(0f, 0f, 120f), new Vector3(360f, 1f, 360f), MOMesh.Disc(64), _planeMat).transform;
            _plane.gameObject.SetActive(false);

            int n = _app.LowEnd ? 1300 : 2800;
            _points = U40Points.Create("Campus data", transform, n, _app.Rig.Cam, MOMat.Tex("dot"), 3050);
            _a = new Vector3[n]; _b = new Vector3[n]; _h1 = new Vector3[n]; _h2 = new Vector3[n]; _delay = new float[n];
            var rnd = new System.Random(2040);
            float maxH = 1f;
            foreach (var b in _todayBoxes) maxH = Mathf.Max(maxH, b.max.y);
            for (int i = 0; i < n; i++)
            {
                _a[i] = U40Build.OnBoxes(_todayBoxes, rnd);
                _b[i] = U40Build.OnBoxes(_futureBoxes, rnd);
                var lateral = new Vector3(U40Build.Range(rnd, -30f, 30f), 0f, U40Build.Range(rnd, -30f, 30f));
                _h1[i] = _a[i] + Vector3.up * U40Build.Range(rnd, 28f, 60f) + lateral;
                _h2[i] = _b[i] + Vector3.up * U40Build.Range(rnd, 25f, 55f) - lateral * 0.5f;
                _delay[i] = 0.32f * (1f - Mathf.Clamp01(_a[i].y / maxH)) + U40Build.Range(rnd, 0f, 0.08f); // roofs go first
            }
            _points.gameObject.SetActive(false);
        }

        public void ResetState()
        {
            if (_transform != null) { StopCoroutine(_transform); _transform = null; }
            Transformed = false;
            _today.gameObject.SetActive(true);
            foreach (var p in _todayParts) p.localScale = Vector3.one;
            foreach (var p in _futureParts) p.localScale = new Vector3(1f, 0.001f, 1f);
            _future.gameObject.SetActive(false);
            if (_plane != null) _plane.gameObject.SetActive(false);
            if (_points != null) _points.gameObject.SetActive(false);
            foreach (var t in _twins)
            {
                if (t.Wire != null) t.Wire.SetActive(false);
                if (t.Card != null) t.Card.SetActive(false);
                if (t.Hover != null) t.Hover.SetActive(false);
                t.Until = 0f;
                var target = t.Root.GetComponent<MOTarget>();
                if (target != null) target.Interactable = false;
            }
        }

        /// <summary>2026 becomes 2040 over about eighteen seconds.</summary>
        public void BeginTransform(float seconds = 18f)
        {
            if (_transform != null) StopCoroutine(_transform);
            _transform = StartCoroutine(RunTransform(seconds));
        }

        IEnumerator RunTransform(float seconds)
        {
            _future.gameObject.SetActive(true);
            _plane.gameObject.SetActive(true);
            _points.gameObject.SetActive(true);
            int n = _points.Count;
            var sand = new Color(1f, 0.86f, 0.62f);
            var cyan = new Color(0.35f, 0.95f, 1f);
            for (float t = 0f; t <= seconds; t += Time.deltaTime)
            {
                float p = t / seconds;
                // the plane of light sinks through the old campus, then rises with the new one
                float down = U40Build.Smooth(0.02f, 0.42f, p), up = U40Build.Smooth(0.55f, 0.97f, p);
                float planeY = p < 0.5f ? Mathf.Lerp(22f, 0.6f, down) : Mathf.Lerp(0.6f, 74f, up);
                _plane.localPosition = new Vector3(0f, planeY, 120f);
                _planeMat.color = new Color(0.3f, 0.95f, 1f, 0.28f * Mathf.Sin(Mathf.Clamp01(p * 1.05f) * Mathf.PI));
                foreach (var part in _todayParts) part.localScale = new Vector3(1f, Mathf.Max(0.001f, 1f - down), 1f);
                foreach (var part in _futureParts) part.localScale = new Vector3(1f, Mathf.Max(0.001f, up), 1f);
                for (int i = 0; i < n; i++)
                {
                    float u = Mathf.Clamp01((p - _delay[i]) / 0.55f);
                    if (u <= 0f || u >= 1f) { _points.Size[i] = 0f; continue; }
                    float e = u * u * (3f - 2f * u), k = 1f - e;
                    _points.Pos[i] = k * k * k * _a[i] + 3f * k * k * e * _h1[i] + 3f * k * e * e * _h2[i] + e * e * e * _b[i];
                    float fade = Mathf.Min(1f, Mathf.Min(u, 1f - u) * 8f);
                    _points.Size[i] = (_app.LowEnd ? 1.2f : 0.9f) * fade;
                    _points.Col[i] = U40Build.C32(Color.Lerp(sand, cyan, e), 0.95f * fade);
                }
                yield return null;
            }
            foreach (var part in _todayParts) part.localScale = new Vector3(1f, 0.001f, 1f);
            foreach (var part in _futureParts) part.localScale = Vector3.one;
            _today.gameObject.SetActive(false);
            _plane.gameObject.SetActive(false);
            _points.gameObject.SetActive(false);
            Transformed = true;
            foreach (var tw in _twins)
            {
                var target = tw.Root.GetComponent<MOTarget>();
                if (target != null) target.Interactable = true;
            }
            _transform = null;
        }

        // ------------------------------------------------------------------------------------------ digital twins

        void HoverTwin(Twin t, bool on)
        {
            if (t.Hover == null)
            {
                t.Hover = MOFactory.Empty("Name", t.Root.transform, new Vector3(t.Box.center.x, t.Box.max.y + 6f, t.Box.center.z));
                MOUI.Label(t.Hover.transform, Vector3.zero, U40Text.Ar(t.Id), 3.2f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.ArabicBold);
            }
            t.Hover.SetActive(on && (t.Card == null || !t.Card.activeSelf));
        }

        void ShowTwin(Twin t)
        {
            if (t.Wire == null) BuildTwin(t);
            t.Wire.SetActive(true);
            t.Card.SetActive(true);
            if (t.Hover != null) t.Hover.SetActive(false);
            t.Until = Time.time + 9f;
            _app.Audio.Good();
            var wire = t.Wire.transform;
            MOTween.Run(0.6f, k => wire.localScale = new Vector3(1f, Mathf.Max(0.01f, k), 1f));
        }

        void BuildTwin(Twin t)
        {
            var b = t.Box;
            t.Wire = MOFactory.Empty("Digital twin", t.Root.transform, Vector3.zero);
            var w = t.Wire.transform;
            var line = MOMat.Glow(new Color(0.35f, 0.95f, 1f, 0.9f), null, 3060);
            Vector3 min = b.min - Vector3.one * 0.8f, max = b.max + Vector3.one * 0.8f;
            min.y = 0.2f;
            var c = new Vector3[8];
            for (int i = 0; i < 8; i++) c[i] = new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
            int[,] edges = { { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 }, { 0, 2 }, { 1, 3 }, { 4, 6 }, { 5, 7 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } };
            for (int e = 0; e < 12; e++) MOFactory.Rod(w, c[edges[e, 0]], c[edges[e, 1]], 0.4f, line, "Edge");
            // floor plates every 6 m and a scanning band of data
            var floor = MOMat.Glow(new Color(0.35f, 0.95f, 1f, 0.12f), null, 3055);
            for (float y = 6f; y < max.y; y += 6f)
            {
                var plate = MOFactory.Quad(w, new Vector3(b.center.x, y, b.center.z), new Vector2(max.x - min.x, max.z - min.z), floor, "Floor plate");
                plate.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            t.Card = MOFactory.Empty("Twin card", t.Root.transform, new Vector3(b.center.x, max.y + 10f, b.center.z));
            var card = t.Card.transform;
            MOUI.Card(card, Vector3.zero, new Vector2(30f, 9f), 1.2f, MOMat.Hex("#071022"), U40Cabin.Teal);
            MOUI.Label(card, new Vector3(0f, 1.8f, MOUI.Z * 30f), U40Text.Ar(t.Id), 2.6f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.ArabicBold, 28f);
            MOUI.Label(card, new Vector3(0f, -1.6f, MOUI.Z * 30f), U40Text.Ar(t.Id + ".d"), 1.5f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Arabic, 28f);
            MOUI.Label(card, new Vector3(0f, -3.4f, MOUI.Z * 30f), U40Text.En(t.Id) + " — " + U40Text.En(t.Id + ".d"), 0.85f, MOUI.Faint, TextAnchor.MiddleCenter, MOFont.Body, 28f);
        }

        // ------------------------------------------------------------------------------------------------ motion

        void Update()
        {
            if (_app == null || !_future.gameObject.activeSelf) return;
            float time = Time.time;
            var cam = _app.Rig.Cam.transform.position;
            foreach (var s in _spinners) s.localRotation = Quaternion.Euler(0f, time * 25f, 0f);
            for (int i = 0; i < _drones.Count; i++)
            {
                // figure-eight loops between the buildings
                float a = time * 0.16f + i * 0.9f;
                float cx = (i % 2 == 0 ? -1f : 1f) * (35f + (i % 3) * 12f), cz = 60f + (i % 4) * 45f;
                var p = new Vector3(cx + Mathf.Sin(a) * 26f, 18f + (i % 5) * 4f + Mathf.Sin(a * 2f) * 2f, cz + Mathf.Sin(a * 2f) * 16f);
                var v = new Vector3(Mathf.Cos(a) * 26f, 0f, Mathf.Cos(a * 2f) * 32f);
                _drones[i].localPosition = p;
                if (v.sqrMagnitude > 0.01f) _drones[i].localRotation = Quaternion.LookRotation(v.normalized, Vector3.up);
            }
            for (int i = 0; i < _people.Count; i++)
            {
                float a = time * 0.05f * (i % 2 == 0 ? 1f : -1f) + i * 0.45f;
                float r = 9f + (i % 4) * 4.5f;
                _people[i].localPosition = new Vector3(Mathf.Cos(a) * r, 0.3f, 145f + Mathf.Sin(a) * r);
                _people[i].localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + (i % 2 == 0 ? 0f : 180f), 0f);
            }
            for (int i = 0; i < _pods.Count; i++)
            {
                // a loop road around the campus: 2 x 180 m and 2 x 250 m
                float perimeter = 860f, d = Mathf.Repeat(time * 9f + i * perimeter / _pods.Count, perimeter);
                Vector3 p; float yaw;
                if (d < 250f) { p = new Vector3(-90f, 0.3f, -5f + d); yaw = 0f; }
                else if (d < 430f) { p = new Vector3(-90f + (d - 250f), 0.3f, 245f); yaw = 90f; }
                else if (d < 680f) { p = new Vector3(90f, 0.3f, 245f - (d - 430f)); yaw = 180f; }
                else { p = new Vector3(90f - (d - 680f), 0.3f, -5f); yaw = 270f; }
                _pods[i].localPosition = p;
                _pods[i].localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
            foreach (var t in _twins)
            {
                if (t.Card != null && t.Card.activeSelf)
                {
                    MOFactory.FaceViewer(t.Card.transform, cam);
                    if (time > t.Until) { t.Card.SetActive(false); t.Wire.SetActive(false); }
                }
                if (t.Hover != null && t.Hover.activeSelf) MOFactory.FaceViewer(t.Hover.transform, cam);
            }
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// The land around the line: desert plains and dunes, the mountain massif, the sea, and the energy chapter —
    /// a solar farm on the plain, an offshore wind farm and a green-hydrogen plant on the coast.
    /// </summary>
    public class U40Terrain : MonoBehaviour
    {
        const float MinX = -1500f, MaxX = 1500f, MinZ = -900f, MaxZ = 2400f;

        U40App _app;
        readonly List<Transform> _rotors = new List<Transform>();
        readonly List<GameObject> _beacons = new List<GameObject>();
        Material _sea;

        public float Progress { get; private set; }

        public IEnumerator Build(U40App app)
        {
            _app = app;
            var land = app.Land;
            int grid = app.LowEnd ? 128 : 192;
            int n = grid + 1;
            var heights = new float[n * n];
            for (int j = 0; j < n; j++)
            {
                float z = Mathf.Lerp(MinZ, MaxZ, (float)j / grid);
                for (int i = 0; i < n; i++)
                    heights[j * n + i] = land.Ground(Mathf.Lerp(MinX, MaxX, (float)i / grid), z);
                if (j % 16 == 0) { Progress = 0.6f * j / n; yield return null; }
            }
            BuildTerrain(heights, grid);
            Progress = 0.65f;
            yield return null;

            // the sea: a large glossy plane just below the shore line
            _sea = MOMat.Lit(MOMat.Hex("#1d5a73"), 0.93f, 0.1f);
            var sea = MOFactory.Quad(transform, new Vector3(0f, -0.5f, 1050f), new Vector2(6000f, 6000f), _sea, "Sea");
            sea.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            BuildSolar(land);
            Progress = 0.75f;
            yield return null;
            BuildWind();
            Progress = 0.88f;
            yield return null;
            BuildHydrogen(land);
            Progress = 1f;
        }

        // ------------------------------------------------------------------------------------------------ ground

        void BuildTerrain(float[] h, int grid)
        {
            int n = grid + 1;
            var v = new Vector3[n * n];
            var uv = new Vector2[n * n];
            var tri = new int[grid * grid * 6];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int k = j * n + i;
                    v[k] = new Vector3(Mathf.Lerp(MinX, MaxX, (float)i / grid), h[k], Mathf.Lerp(MinZ, MaxZ, (float)j / grid));
                    uv[k] = new Vector2((float)i / grid, (float)j / grid);
                }
            int t = 0;
            for (int j = 0; j < grid; j++)
                for (int i = 0; i < grid; i++)
                {
                    int a = j * n + i, b = a + 1, c = a + n, d = c + 1;
                    tri[t++] = a; tri[t++] = c; tri[t++] = d;
                    tri[t++] = a; tri[t++] = d; tri[t++] = b;
                }
            var mesh = new Mesh { name = "Terrain" };
            if (v.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.triangles = tri;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            // colour by height and slope, one texel per vertex (bilinear between them), plus a fine sand grain
            var normals = mesh.normals;
            var px = new Color32[n * n];
            Color sand = MOMat.Hex("#dcc59c"), dune = MOMat.Hex("#c9a979"), city = MOMat.Hex("#cdbd9e"), rock = MOMat.Hex("#8a7462"),
                darkRock = MOMat.Hex("#5e4f45"), shore = MOMat.Hex("#e8d9b5"), seabed = MOMat.Hex("#2d6f7c"), scrub = MOMat.Hex("#8b8a5a");
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int k = j * n + i;
                    var p = v[k];
                    float slope = 1f - normals[k].y;
                    var c = Color.Lerp(sand, dune, Mathf.PerlinNoise(p.x * 0.01f, p.z * 0.01f));
                    float urban = (1f - U40Build.Smooth(330f, 420f, Mathf.Abs(p.x))) * (1f - U40Build.Smooth(760f, 820f, p.z)) * U40Build.Smooth(-120f, -40f, p.z);
                    c = Color.Lerp(c, city, urban * 0.8f);
                    c = Color.Lerp(c, scrub, 0.25f * Mathf.PerlinNoise(p.x * 0.004f + 9f, p.z * 0.004f) * (1f - urban));
                    float up = U40Build.Smooth(25f, 90f, p.y);
                    c = Color.Lerp(c, Color.Lerp(rock, darkRock, Mathf.PerlinNoise(p.x * 0.02f, p.z * 0.02f)), Mathf.Max(up, U40Build.Smooth(0.25f, 0.5f, slope)));
                    c = Color.Lerp(c, shore, U40Build.Smooth(1.5f, -0.3f, p.y) * U40Build.Smooth(-6f, -0.5f, p.y));
                    c = Color.Lerp(c, seabed, U40Build.Smooth(-1f, -6f, p.y));
                    px[k] = c;
                }
            var tex = U40Build.MakeTex(n, n, px, "Terrain colour", false);
            var mat = MOMat.Lit(Color.white, 0.12f, 0f, tex);
            MOFactory.Node("Terrain", transform, Vector3.zero, Vector3.one, mesh, mat);
        }

        // ------------------------------------------------------------------------------------------------ energy

        void BuildSolar(U40Land land)
        {
            var root = MOFactory.Empty("Solar farm", transform, Vector3.zero);
            var panel = MOMat.Lit(MOMat.Hex("#1b2f57"), 0.93f, 0.75f);
            var frame = MOMat.Lit(MOMat.Hex("#b9c0cc"), 0.6f, 0.6f);
            int rows = 0;
            for (float z = 795f; z < 1000f; z += 9f, rows++)
                for (float x = -295f; x < -60f; x += 26f)
                {
                    float g = land.Ground(x + 12f, z);
                    var p = MOFactory.Box(root.transform, new Vector3(x + 12f, g + 1.6f, z), new Vector3(24f, 0.18f, 4.2f), panel, "Panel row");
                    p.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f); // tilted to the south sun
                    MOFactory.Box(root.transform, new Vector3(x + 12f, g + 0.7f, z), new Vector3(23f, 1.4f, 0.2f), frame, "Frame");
                }
            // a small control building with the farm's name
            float cg = land.Ground(-40f, 900f);
            U40Build.Building(root.transform, new Vector3(-40f, cg, 900f), new Vector3(14f, 6f, 10f), MOMat.Lit(MOMat.Hex("#e8e2d4"), 0.3f), Vector2.one * 10f);
            MOFactory.Merge(root);
            Label(U40Text.Ar("e.solar"), new Vector3(-180f, land.Ground(-180f, 900f) + 22f, 900f), 9f);
        }

        void BuildWind()
        {
            var root = MOFactory.Empty("Offshore wind", transform, Vector3.zero);
            var white = MOMat.Lit(MOMat.Hex("#f1f3f6"), 0.55f, 0.2f);
            var yellow = MOMat.Lit(MOMat.Hex("#f2c230"), 0.4f, 0.1f);
            var beacon = MOMat.Glow(new Color(1f, 0.15f, 0.12f, 1f), MOMat.Tex("glow"), 3040);
            int i = 0;
            for (float z = 920f; z <= 1500f; z += 145f)
                for (float x = 440f; x <= 820f; x += 125f, i++)
                {
                    float jx = (i * 37 % 19) - 9f, jz = (i * 53 % 23) - 11f;
                    var basePos = new Vector3(x + jx, -0.5f, z + jz);
                    var t = MOFactory.Empty("Turbine", root.transform, basePos).transform;
                    t.localRotation = Quaternion.Euler(0f, -90f, 0f); // rotors face west, toward the line
                    var slot = U40Assets.Spawn("wind_turbine", t, Vector3.zero, 0f, 0f);
                    if (slot != null) continue;
                    MOFactory.Cyl(t, new Vector3(0f, 5f, 0f), 7f, 10f, yellow, "Transition piece");
                    MOFactory.Node("Tower", t, new Vector3(0f, 55f, 0f), new Vector3(5f, 90f, 5f), MOMesh.Frustum(0.55f, 16), white);
                    MOFactory.Box(t, new Vector3(0f, 101f, -1.5f), new Vector3(4.2f, 4.2f, 11f), white, "Nacelle");
                    // moving parts live outside the merged root
                    var mov = MOFactory.Empty("Turbine moving", transform, basePos).transform;
                    mov.localRotation = t.localRotation;
                    var rotor = MOFactory.Empty("Rotor", mov, new Vector3(0f, 101f, 4.6f)).transform;
                    MOFactory.Ball(rotor, Vector3.zero, 3.6f, white, "Hub");
                    for (int b = 0; b < 3; b++)
                    {
                        var arm = MOFactory.Empty("Blade", rotor, Vector3.zero).transform;
                        arm.localRotation = Quaternion.Euler(0f, 0f, b * 120f);
                        MOFactory.Node("Blade", arm, new Vector3(0f, 22f, 0f), new Vector3(2.6f, 42f, 0.5f), MOMesh.Frustum(0.25f, 8), white);
                    }
                    rotor.localRotation = Quaternion.Euler(0f, 0f, i * 41f);
                    _rotors.Add(rotor);
                    var light = MOFactory.Ball(mov, new Vector3(0f, 104f, -1.5f), 2.2f, beacon, "Beacon");
                    _beacons.Add(light);
                }
            MOFactory.Merge(root);
            Label(U40Text.Ar("e.wind"), new Vector3(560f, 150f, 1150f), 12f);
        }

        void BuildHydrogen(U40Land land)
        {
            var site = new Vector3(185f, 0f, 1000f);
            site.y = Mathf.Max(0.5f, land.Ground(site.x, site.z));
            var root = MOFactory.Empty("Green hydrogen", transform, site);
            var slot = U40Assets.Spawn("hydrogen_plant", root.transform, Vector3.zero, -90f, 120f);
            if (slot == null)
            {
                var t = root.transform;
                var white = MOMat.Lit(MOMat.Hex("#eef0f2"), 0.6f, 0.3f);
                var steel = MOMat.Lit(MOMat.Hex("#a9b2bf"), 0.7f, 0.7f);
                var hall = U40Build.Facade(31, MOMat.Hex("#e9edf0"), MOMat.Hex("#2b5a6a"), 6, 2, 0.8f, 0.4f, 0.7f, new Vector2(12f, 8f));
                var hallMat = U40Build.Emissive(Color.white, hall.Albedo, hall.Emission, new Color(0.4f, 1f, 0.85f), 0.5f, 0.2f, 0.05f, 1.6f);
                var green = U40Build.Emissive(MOMat.Hex("#0d2a22"), null, null, MOMat.Hex("#4be38f"), 0.4f, 0f, 1f, 2.4f);
                MOFactory.Box(t, new Vector3(0f, -0.4f, 0f), new Vector3(150f, 1f, 90f), MOMat.Lit(MOMat.Hex("#b7b1a6"), 0.2f), "Pad");
                for (int i = 0; i < 3; i++)
                {
                    U40Build.Building(t, new Vector3(-45f + i * 32f, 0f, -22f), new Vector3(26f, 12f, 30f), hallMat, hall.Tile, 0f, "Electrolyser hall");
                    MOFactory.Box(t, new Vector3(-45f + i * 32f, 12.2f, -22f), new Vector3(26.4f, 0.4f, 30.4f), green, "Roof light");
                }
                for (int i = 0; i < 4; i++)
                {
                    var p = new Vector3(-40f + i * 24f, 10f, 24f);
                    MOFactory.Ball(t, p, 18f, white, "Storage sphere");
                    for (int k = 0; k < 4; k++)
                    {
                        float a = k * 90f + 45f;
                        var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward * 7f;
                        MOFactory.Cyl(t, new Vector3(p.x + d.x, 3f, p.z + d.z), 0.8f, 6f, steel, "Leg");
                    }
                }
                MOFactory.Rod(t, new Vector3(-58f, 3f, 6f), new Vector3(55f, 3f, 6f), 1.2f, steel, "Pipe");
                MOFactory.Rod(t, new Vector3(-58f, 4.6f, 6f), new Vector3(55f, 4.6f, 6f), 1.2f, green, "Pipe");
                // a pier out to a tanker berth
                MOFactory.Box(t, new Vector3(130f, 1.5f, 6f), new Vector3(160f, 1.2f, 8f), MOMat.Lit(MOMat.Hex("#9b9a96"), 0.2f), "Pier");
                MOFactory.Rod(t, new Vector3(55f, 3f, 6f), new Vector3(205f, 3f, 6f), 1.2f, steel, "Pier pipe");
                var hull = MOMat.Lit(MOMat.Hex("#2f4f6e"), 0.5f, 0.3f);
                MOFactory.Box(t, new Vector3(215f, 3f, 30f), new Vector3(28f, 9f, 120f), hull, "Tanker");
                MOFactory.Box(t, new Vector3(215f, 11f, -15f), new Vector3(18f, 9f, 14f), white, "Bridge");
                for (int i = 0; i < 3; i++) MOFactory.Ball(t, new Vector3(215f, 9f, 15f + i * 25f), 16f, white, "Tank");
                MOFactory.Merge(root);
            }
            Label(U40Text.Ar("e.h2"), site + new Vector3(0f, 48f, 0f), 9f);
        }

        // ------------------------------------------------------------------------------------------------ labels

        readonly List<Transform> _labels = new List<Transform>();

        /// <summary>A big floating label that turns to the cabin (Arabic; the cabin's caption board carries the English).</summary>
        void Label(string text, Vector3 pos, float height)
        {
            var go = MOFactory.Empty("Label", transform, pos);
            MOUI.Label(go.transform, Vector3.zero, text, height, Color.white, TextAnchor.MiddleCenter, MOFont.ArabicBold);
            _labels.Add(go.transform);
        }

        void Update()
        {
            if (_app == null) return;
            float spin = Time.deltaTime * 14f; // about 2.3 rpm, calm
            foreach (var r in _rotors) r.localRotation *= Quaternion.Euler(0f, 0f, spin);
            bool blink = Mathf.Repeat(Time.time, 2f) < 0.35f && _app.Sky != null && _app.Sky.Current.Night > 0.35f;
            foreach (var b in _beacons) if (b.activeSelf != blink) b.SetActive(blink);
            var cam = _app.Rig.Cam.transform.position;
            foreach (var l in _labels) MOFactory.FaceViewer(l, cam);
        }
    }
}

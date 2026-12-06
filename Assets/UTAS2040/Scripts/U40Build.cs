using System.Collections.Generic;
using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>Two textures for a building skin: the daytime surface and the windows that light up at night.</summary>
    public struct U40Facade
    {
        public Texture2D Albedo, Emission;
        /// <summary>Metres one texture repeat covers (width, height).</summary>
        public Vector2 Tile;
    }

    /// <summary>
    /// Procedural building blocks for the experience: building meshes with UVs in metres (windows keep their size on
    /// any building), facade textures, emissive materials that follow the time of day, an extruded rail, and small
    /// sampling helpers. Everything is generated at load time; nothing depends on imported files.
    /// </summary>
    public static class U40Build
    {
        struct NightMat { public Material M; public Color Base; public float Day, Night; }
        static readonly List<NightMat> NightMats = new List<NightMat>();
        static Material _emissiveBase;
        static readonly Dictionary<string, Mesh> MeshCache = new Dictionary<string, Mesh>();

        /// <summary>Forget materials from a previous run (the scene was rebuilt).</summary>
        public static void Reset() { NightMats.Clear(); MeshCache.Clear(); }

        // -------------------------------------------------------------------------------------------- materials

        static Material EmissiveBase()
        {
            if (_emissiveBase != null) return _emissiveBase;
            _emissiveBase = Resources.Load<Material>("U40_LitEmissive");
            if (_emissiveBase == null) _emissiveBase = Resources.Load<Material>("MO_Lit");
            if (_emissiveBase == null)
            {
                var s = Shader.Find("Universal Render Pipeline/Lit");
                if (s == null) s = Shader.Find("Standard");
                _emissiveBase = new Material(s);
            }
            return _emissiveBase;
        }

        /// <summary>
        /// A lit surface that also glows. <paramref name="day"/> and <paramref name="night"/> scale the glow at noon and
        /// at night (windows: 0 by day, 1 at night; LED strips: always on).
        /// </summary>
        public static Material Emissive(Color albedo, Texture albedoTex, Texture emissionTex, Color emission, float smooth, float metal, float day, float night)
        {
            var m = new Material(EmissiveBase()) { name = "U40 emissive" };
            m.color = albedo;
            if (albedoTex != null) m.mainTexture = albedoTex;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            m.EnableKeyword("_EMISSION");
            if (emissionTex != null && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", emissionTex);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            NightMats.Add(new NightMat { M = m, Base = emission, Day = day, Night = night });
            ApplyNight(NightMats[NightMats.Count - 1], 0f);
            return m;
        }

        static void ApplyNight(NightMat n, float night)
        {
            if (n.M == null || !n.M.HasProperty("_EmissionColor")) return;
            n.M.SetColor("_EmissionColor", n.Base * Mathf.Lerp(n.Day, n.Night, night));
        }

        /// <summary>0 = day, 1 = night: windows and city lights follow.</summary>
        public static void SetNight(float night)
        {
            for (int i = 0; i < NightMats.Count; i++) ApplyNight(NightMats[i], night);
        }

        // --------------------------------------------------------------------------------------------- textures

        /// <summary>
        /// A facade tile of <paramref name="cols"/> × <paramref name="rows"/> windows. Some windows are lit at night
        /// (warm or cool), the rest stay dark. Deterministic for a seed.
        /// </summary>
        public static U40Facade Facade(int seed, Color wall, Color glass, int cols, int rows, float glassW, float glassH, float litShare, Vector2 tileMetres)
        {
            const int cell = 16;
            int w = cols * cell, h = rows * cell;
            var rnd = new System.Random(seed);
            var a = new Color32[w * h];
            var e = new Color32[w * h];
            Color32 wallC = wall, glassC = glass, dark = new Color32(0, 0, 0, 255);
            for (int cy = 0; cy < rows; cy++)
                for (int cx = 0; cx < cols; cx++)
                {
                    bool lit = rnd.NextDouble() < litShare;
                    float warm = (float)rnd.NextDouble();
                    var litC = lit ? (Color32)Color.Lerp(new Color(1f, 0.78f, 0.5f), new Color(0.75f, 0.9f, 1f), warm * warm) : dark;
                    float shade = 0.85f + (float)rnd.NextDouble() * 0.3f;
                    var g = (Color32)(glass * shade);
                    g.a = 255;
                    int gx0 = Mathf.RoundToInt(cell * (1f - glassW) * 0.5f), gx1 = cell - gx0;
                    int gy0 = Mathf.RoundToInt(cell * (1f - glassH) * 0.35f), gy1 = Mathf.Min(cell, gy0 + Mathf.RoundToInt(cell * glassH));
                    for (int y = 0; y < cell; y++)
                        for (int x = 0; x < cell; x++)
                        {
                            int px = cx * cell + x, py = cy * cell + y, i = py * w + px;
                            bool isGlass = x >= gx0 && x < gx1 && y >= gy0 && y < gy1;
                            a[i] = isGlass ? g : wallC;
                            e[i] = isGlass ? litC : dark;
                        }
                }
            return new U40Facade { Albedo = MakeTex(w, h, a, "facade albedo"), Emission = MakeTex(w, h, e, "facade lights"), Tile = tileMetres };
        }

        public static Texture2D MakeTex(int w, int h, Color32[] px, string name, bool repeat = true)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = name, wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        /// <summary>A soft vertical gradient (for glow columns, scan lines, beams).</summary>
        public static Texture2D Gradient(string name, Color bottom, Color top, int h = 64)
        {
            var px = new Color32[h * 2];
            for (int y = 0; y < h; y++)
            {
                Color32 c = Color.Lerp(bottom, top, (float)y / (h - 1));
                px[y * 2] = c; px[y * 2 + 1] = c;
            }
            return MakeTex(2, h, px, name, false);
        }

        // ---------------------------------------------------------------------------------------------- meshes

        /// <summary>
        /// A box standing on its base (origin at the centre of the bottom face). UVs are in metres divided by
        /// <paramref name="tile"/>, so a facade texture repeats at its true size on every wall. No bottom face.
        /// </summary>
        public static Mesh Block(Vector3 size, Vector2 tile)
        {
            string key = "blk" + size.x.ToString("F2") + "_" + size.y.ToString("F2") + "_" + size.z.ToString("F2") + "_" + tile.x.ToString("F2") + "_" + tile.y.ToString("F2");
            Mesh cached;
            if (MeshCache.TryGetValue(key, out cached) && cached != null) return cached;
            float hx = size.x * 0.5f, hz = size.z * 0.5f, h = size.y;
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            System.Action<Vector3, Vector3, Vector3, Vector3, Vector3, float, float> face = (p0, p1, p2, p3, normal, uw, vh) =>
            {
                int b = v.Count;
                v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
                for (int k = 0; k < 4; k++) n.Add(normal);
                uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(0f, vh)); uv.Add(new Vector2(uw, vh)); uv.Add(new Vector2(uw, 0f));
                // wound so the front faces the normal
                var cross = Vector3.Cross(p1 - p0, p2 - p0);
                if (Vector3.Dot(cross, normal) >= 0f) { tri.Add(b); tri.Add(b + 1); tri.Add(b + 2); tri.Add(b); tri.Add(b + 2); tri.Add(b + 3); }
                else { tri.Add(b); tri.Add(b + 2); tri.Add(b + 1); tri.Add(b); tri.Add(b + 3); tri.Add(b + 2); }
            };
            float uX = size.x / tile.x, uZ = size.z / tile.x, vY = h / tile.y;
            face(new Vector3(-hx, 0, -hz), new Vector3(-hx, h, -hz), new Vector3(hx, h, -hz), new Vector3(hx, 0, -hz), Vector3.back, uX, vY);
            face(new Vector3(hx, 0, hz), new Vector3(hx, h, hz), new Vector3(-hx, h, hz), new Vector3(-hx, 0, hz), Vector3.forward, uX, vY);
            face(new Vector3(-hx, 0, hz), new Vector3(-hx, h, hz), new Vector3(-hx, h, -hz), new Vector3(-hx, 0, -hz), Vector3.left, uZ, vY);
            face(new Vector3(hx, 0, -hz), new Vector3(hx, h, -hz), new Vector3(hx, h, hz), new Vector3(hx, 0, hz), Vector3.right, uZ, vY);
            // the roof uses a tiny corner of the texture (a wall pixel), so it reads as a plain roof
            int r = v.Count;
            v.Add(new Vector3(-hx, h, -hz)); v.Add(new Vector3(-hx, h, hz)); v.Add(new Vector3(hx, h, hz)); v.Add(new Vector3(hx, h, -hz));
            for (int k = 0; k < 4; k++) { n.Add(Vector3.up); uv.Add(new Vector2(0.01f, 0.01f)); }
            tri.Add(r); tri.Add(r + 1); tri.Add(r + 2); tri.Add(r); tri.Add(r + 2); tri.Add(r + 3);
            var m = new Mesh { name = "U40 block" };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            MeshCache[key] = m;
            return m;
        }

        /// <summary>A building: a block mesh with a facade material, standing at <paramref name="basePos"/>.</summary>
        public static GameObject Building(Transform parent, Vector3 basePos, Vector3 size, Material mat, Vector2 tile, float yaw = 0f, string name = "Building")
        {
            var go = MOFactory.Node(name, parent, basePos, Vector3.one, Block(size, tile), mat);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        /// <summary>
        /// A box-section beam swept along a polyline (the sky rail). <paramref name="offset"/> lifts it above the points.
        /// </summary>
        public static Mesh Sweep(List<Vector3> path, float width, float height, Vector3 offset)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            var corners = new[] { new Vector2(-width * 0.5f, 0f), new Vector2(-width * 0.5f, height), new Vector2(width * 0.5f, height), new Vector2(width * 0.5f, 0f) };
            var normals = new[] { new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0f), new Vector2(0f, -1f) };
            float dist = 0f;
            for (int i = 0; i < path.Count; i++)
            {
                var fwd = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]);
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.forward;
                fwd.Normalize();
                var side = new Vector3(fwd.z, 0f, -fwd.x);
                if (i > 0) dist += Vector3.Distance(path[i], path[i - 1]);
                for (int f = 0; f < 4; f++)
                {
                    var a = corners[f];
                    var b = corners[(f + 1) % 4];
                    var nn = normals[f];
                    var normal = side * nn.x + Vector3.up * nn.y;
                    v.Add(path[i] + offset + side * a.x + Vector3.up * a.y); n.Add(normal); uv.Add(new Vector2(0f, dist / 4f));
                    v.Add(path[i] + offset + side * b.x + Vector3.up * b.y); n.Add(normal); uv.Add(new Vector2(1f, dist / 4f));
                }
            }
            for (int i = 0; i < path.Count - 1; i++)
                for (int f = 0; f < 4; f++)
                {
                    int a = i * 8 + f * 2, b = a + 1, c = a + 9, d = a + 8;
                    var normal = n[a];
                    var cross = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                    if (Vector3.Dot(cross, normal) >= 0f) { tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(a); tri.Add(c); tri.Add(d); }
                    else { tri.Add(a); tri.Add(c); tri.Add(b); tri.Add(a); tri.Add(d); tri.Add(c); }
                }
            var m = new Mesh { name = "U40 sweep" };
            if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        }

        // -------------------------------------------------------------------------------------------- sampling

        /// <summary>A random point on the sides or roof of a box standing on its base (local bounds).</summary>
        public static Vector3 OnBox(Bounds b, System.Random r)
        {
            Vector3 min = b.min, max = b.max, s = b.size;
            float side1 = s.x * s.y, side2 = s.z * s.y, roof = s.x * s.z;
            float total = 2f * side1 + 2f * side2 + roof;
            float pick = (float)r.NextDouble() * total;
            float u = (float)r.NextDouble(), w = (float)r.NextDouble();
            if (pick < side1) return new Vector3(min.x + u * s.x, min.y + w * s.y, min.z);
            pick -= side1;
            if (pick < side1) return new Vector3(min.x + u * s.x, min.y + w * s.y, max.z);
            pick -= side1;
            if (pick < side2) return new Vector3(min.x, min.y + w * s.y, min.z + u * s.z);
            pick -= side2;
            if (pick < side2) return new Vector3(max.x, min.y + w * s.y, min.z + u * s.z);
            return new Vector3(min.x + u * s.x, max.y, min.z + w * s.z);
        }

        /// <summary>Picks a box with probability proportional to its surface, then a point on it.</summary>
        public static Vector3 OnBoxes(List<Bounds> boxes, System.Random r)
        {
            if (boxes.Count == 0) return Vector3.zero;
            float total = 0f;
            foreach (var b in boxes) total += Area(b);
            float pick = (float)r.NextDouble() * total;
            foreach (var b in boxes)
            {
                float a = Area(b);
                if (pick <= a) return OnBox(b, r);
                pick -= a;
            }
            return OnBox(boxes[boxes.Count - 1], r);
        }

        static float Area(Bounds b) { var s = b.size; return 2f * s.x * s.y + 2f * s.z * s.y + s.x * s.z; }

        /// <summary>Bounds of every renderer under a root, in the coordinate space of <paramref name="space"/>.</summary>
        public static Bounds LocalBounds(GameObject root, Transform space)
        {
            var rs = root.GetComponentsInChildren<Renderer>();
            bool any = false;
            var b = new Bounds(space.InverseTransformPoint(root.transform.position), Vector3.zero);
            foreach (var r in rs)
            {
                var wb = r.bounds;
                var c = wb.center;
                var e = wb.extents;
                for (int i = 0; i < 8; i++)
                {
                    var corner = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                    var p = space.InverseTransformPoint(corner);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            return b;
        }

        public static float Range(System.Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }

        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        public static Color32 C32(Color c, float alpha = 1f)
        {
            c.a *= alpha;
            return c;
        }
    }
}

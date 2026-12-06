using System.Collections.Generic;
using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// One <see cref="U40Mesh"/> per material, all sharing the current frame: build a whole landmark, then emit it as a
    /// handful of meshes (one draw call per material).
    /// </summary>
    public class U40Batch
    {
        readonly Dictionary<Material, U40Mesh> _meshes = new Dictionary<Material, U40Mesh>();
        readonly Dictionary<Material, Vector2> _tiles = new Dictionary<Material, Vector2>();
        readonly List<Material> _order = new List<Material>();
        Vector3 _origin, _scale = Vector3.one;
        float _yaw;

        public U40Mesh this[Material mat]
        {
            get
            {
                U40Mesh m;
                if (!_meshes.TryGetValue(mat, out m))
                {
                    m = new U40Mesh();
                    Vector2 t;
                    if (_tiles.TryGetValue(mat, out t)) m.Tile = t;
                    m.Frame(_origin, _yaw, _scale);
                    _meshes[mat] = m;
                    _order.Add(mat);
                }
                return m;
            }
        }

        /// <summary>Metres per texture repeat for one material (textured stone, lattice, facades).</summary>
        public void SetTile(Material mat, Vector2 tile)
        {
            _tiles[mat] = tile;
            U40Mesh m;
            if (_meshes.TryGetValue(mat, out m)) m.Tile = tile;
        }

        public void Frame(Vector3 origin, float yaw, Vector3 scale)
        {
            _origin = origin; _yaw = yaw; _scale = scale;
            foreach (var m in _meshes.Values) m.Frame(origin, yaw, scale);
        }

        public void Frame(Vector3 origin, float yaw = 0f, float scale = 1f) { Frame(origin, yaw, Vector3.one * scale); }

        public float Yaw { get { return _yaw; } }

        public Vector3 Point(Vector3 local) { return Matrix4x4.TRS(_origin, Quaternion.Euler(0f, _yaw, 0f), _scale).MultiplyPoint3x4(local); }

        public int Vertices
        {
            get { int n = 0; foreach (var m in _meshes.Values) n += m.Vertices; return n; }
        }

        public void Emit(Transform parent, string name)
        {
            foreach (var mat in _order) _meshes[mat].Emit(parent, mat, name + " · " + mat.name);
            _meshes.Clear();
            _order.Clear();
        }
    }

    /// <summary>
    /// The architecture of Sultan Haitham City from the club's web game OMAN 2040, rebuilt for the cable car: sandstone
    /// pavilions with bilingual signs, gold lattice canopies on tree columns, curved glass corners and arcades, courtyard
    /// blocks crowned with stepped Omani merlons, solar roofs, ghaf trees and palms. Shapes keep the web game's
    /// proportions and are scaled up so they read from 60 m above. Drawn with +Z toward the front, as in the web game.
    /// </summary>
    public class U40OmaniKit
    {
        public readonly bool LowEnd;
        public Material Sand, SandD, Render, Lattice, Gold, Glass, Vault, DarkGlass, Trunk, Water, Navy, Grass, Leaf, LeafDark,
            Frond, Wood, Paving, PlazaGold, Asphalt, Sidewalk, Paint, Gravel, Solar, Cap, Strip, Slot, Red, Teal, White, Ring, Dark, Flag;
        public Material Res, Res2, Com, Health, Gov, Innov, Villa;
        readonly Dictionary<string, Material> _accents = new Dictionary<string, Material>();
        readonly Dictionary<Material, Vector2> _tiles = new Dictionary<Material, Vector2>();
        public static readonly Color GoldC = MOMat.Hex("#d6a650");

        public U40OmaniKit(bool lowEnd)
        {
            LowEnd = lowEnd;
            var sandTex = Sandstone(7, MOMat.Hex("#dcc39b"));
            Sand = Named(MOMat.Lit(Color.white, 0.18f, 0f, sandTex), "Sandstone");
            SandD = Named(MOMat.Lit(MOMat.Hex("#e0c9a6"), 0.16f, 0f, sandTex), "Sandstone dark");
            _tiles[Sand] = _tiles[SandD] = new Vector2(4.8f, 4.8f);
            Render = MOMat.Lit(MOMat.Hex("#f3eee4"), 0.12f);
            var lat = LatticeTex();
            Lattice = Named(U40Build.Emissive(Color.white, lat, lat, new Color(1f, 0.72f, 0.36f), 0.45f, 0.2f, 0f, 0.9f), "Lattice");
            _tiles[Lattice] = new Vector2(2.4f, 2.4f);
            Gold = MOMat.Lit(GoldC, 0.55f, 0.25f);
            var glassF = Facade(31, MOMat.Hex("#3a352e"), MOMat.Hex("#26404c"), MOMat.Hex("#3a352e"), 2, 4, 2, 0.8f, new Vector2(6.4f, 7f));
            Glass = Named(U40Build.Emissive(Color.white, glassF.Albedo, glassF.Emission, new Color(1f, 0.86f, 0.62f), 0.86f, 0.12f, 0.05f, 1.4f), "Glass wall");
            _tiles[Glass] = glassF.Tile;
            Vault = Named(U40Build.Emissive(MOMat.Hex("#a9d0da"), null, null, new Color(1f, 0.85f, 0.6f), 0.9f, 0.1f, 0f, 0.7f), "Glass vault");
            DarkGlass = MOMat.Lit(MOMat.Hex("#22343e"), 0.85f, 0.15f);
            Trunk = MOMat.Lit(MOMat.Hex("#eee4d0"), 0.5f, 0.15f);
            Water = Named(U40Build.Emissive(MOMat.Hex("#2f9fb4"), null, null, new Color(0.05f, 0.32f, 0.38f), 0.94f, 0.1f, 0.4f, 1.2f), "Water");
            Navy = MOMat.Lit(MOMat.Hex("#1b2a4a"), 0.35f);
            Grass = MOMat.Lit(MOMat.Hex("#76a04e"), 0.05f);
            Leaf = MOMat.Lit(MOMat.Hex("#6f9443"), 0.08f);
            LeafDark = MOMat.Lit(MOMat.Hex("#4f7a35"), 0.08f);
            Frond = MOMat.Lit(MOMat.Hex("#5f8f3a"), 0.1f);
            Wood = MOMat.Lit(MOMat.Hex("#8b6a48"), 0.2f);
            Paving = MOMat.Lit(MOMat.Hex("#e7dcc6"), 0.1f);
            PlazaGold = MOMat.Lit(MOMat.Hex("#d9b984"), 0.12f);
            Asphalt = MOMat.Lit(MOMat.Hex("#3d424a"), 0.15f);
            Sidewalk = MOMat.Lit(MOMat.Hex("#e4d6bd"), 0.1f);
            Paint = MOMat.Lit(MOMat.Hex("#f3f3f3"), 0.2f);
            Gravel = MOMat.Lit(MOMat.Hex("#c9b28a"), 0.05f);
            Solar = MOMat.Lit(MOMat.Hex("#1c3a5e"), 0.85f, 0.2f);
            Cap = MOMat.Lit(MOMat.Hex("#d9cbb0"), 0.15f);
            Strip = Named(U40Build.Emissive(MOMat.Hex("#222222"), null, null, new Color(1f, 0.95f, 0.86f), 0.3f, 0f, 1.2f, 2.6f), "LED strip");
            Slot = Named(U40Build.Emissive(MOMat.Hex("#4a3412"), null, null, new Color(1f, 0.77f, 0.42f), 0.3f, 0f, 0.3f, 2.2f), "Gold light slot");
            Red = Named(U40Build.Emissive(MOMat.Hex("#330808"), null, null, new Color(0.9f, 0.23f, 0.23f), 0.3f, 0f, 1.6f, 3f), "Red light");
            Teal = MOMat.Lit(MOMat.Hex("#2f9f97"), 0.4f);
            White = MOMat.Lit(MOMat.Hex("#f3f3ef"), 0.35f);
            Ring = Named(U40Build.Emissive(MOMat.Hex("#111111"), null, null, new Color(0.37f, 0.94f, 1f), 0.4f, 0f, 2f, 3f), "Fountain rings");
            Dark = MOMat.Lit(MOMat.Hex("#22282e"), 0.4f, 0.2f);
            Flag = MOMat.Lit(Color.white, 0.2f, 0f, FlagTex());

            // building skins from the web game's palette (sand walls, arched windows, glass offices)
            Res = Skin(101, "#e2cba6", "#33454f", "#c4a77d", 0, 4, 4, 0.5f, "Residential");
            Res2 = Skin(102, "#ecdcc0", "#2f3e48", "#cdb38b", 1, 4, 4, 0.45f, "Residential arches");
            Villa = Skin(103, "#f3ede2", "#2b3d48", "#b7895a", 0, 3, 2, 0.55f, "Villa");
            Com = Skin(104, "#d6c5a4", "#4b7a92", "#d6c5a4", 2, 4, 4, 0.65f, "Commercial");
            Health = Skin(105, "#f2f1ec", "#2f6170", "#7cc7c0", 0, 4, 4, 0.7f, "Health");
            Gov = Skin(107, "#e7d6b6", "#2b3a42", "#b89a68", 1, 4, 4, 0.4f, "Government");
            Innov = Skin(108, "#eef2f4", "#2c5a6e", "#eef2f4", 2, 4, 4, 0.75f, "Innovation");
        }

        static Material Named(Material m, string name) { m.name = name; return m; }

        Material Skin(int seed, string wall, string glass, string frame, int kind, int cols, int rows, float lit, string name)
        {
            var f = Facade(seed, MOMat.Hex(wall), MOMat.Hex(glass), MOMat.Hex(frame), kind, cols, rows, lit, new Vector2(cols * 3.2f, rows * 3.5f));
            var m = U40Build.Emissive(Color.white, f.Albedo, f.Emission, new Color(1f, 0.84f, 0.6f), kind == 2 ? 0.8f : 0.22f, kind == 2 ? 0.12f : 0.02f, 0f, 1.4f);
            m.name = name;
            _tiles[m] = f.Tile;
            return m;
        }

        /// <summary>A light that glows in a pavilion's accent colour (strips under the arcades).</summary>
        public Material Accent(Color c)
        {
            string key = ColorUtility.ToHtmlStringRGB(c);
            Material m;
            if (_accents.TryGetValue(key, out m)) return m;
            m = Named(U40Build.Emissive(c * 0.2f, null, null, c, 0.3f, 0f, 1.3f, 2.6f), "Accent " + key);
            _accents[key] = m;
            return m;
        }

        /// <summary>A batch that knows every textured material's tile size.</summary>
        public U40Batch NewBatch()
        {
            var b = new U40Batch();
            foreach (var p in _tiles) b.SetTile(p.Key, p.Value);
            return b;
        }

        // ------------------------------------------------------------------------------------------------ textures

        /// <summary>Sandstone courses: 1.2 m high, staggered joints, a little grain (one tile is 4.8 m).</summary>
        public static Texture2D Sandstone(int seed, Color baseC)
        {
            const int n = 128;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                int course = y / 32;
                for (int x = 0; x < n; x++)
                {
                    int ox = (x + (course % 2) * 32) % 64;
                    bool joint = y % 32 == 0 || ox == 0;
                    float grain = (Mathf.PerlinNoise(x * 0.09f + seed, y * 0.3f) - 0.5f) * 0.1f + (Mathf.PerlinNoise(x * 0.5f, y * 0.5f + seed) - 0.5f) * 0.05f;
                    float tone = 0.97f + grain + ((course * 7 + ox / 16) % 3) * 0.015f;
                    if (joint) tone *= 0.84f;
                    px[y * n + x] = new Color(baseC.r * tone, baseC.g * tone, baseC.b * tone, 1f);
                }
            }
            return U40Build.MakeTex(n, n, px, "sandstone");
        }

        /// <summary>A diamond lattice: gold bars with small rosettes, dark gaps (one tile is 2.4 m).</summary>
        public static Texture2D LatticeTex()
        {
            const int n = 128;
            var px = new Color32[n * n];
            Color bar = MOMat.Hex("#e0ae58"), gap = MOMat.Hex("#2e2214");
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int a = (x + y) % 32, b = (x - y + 1024) % 32;
                    float da = Mathf.Min(a, 32 - a), db = Mathf.Min(b, 32 - b);
                    // rosettes where the bars cross
                    float cx = (x % 32) - 16f, cy = (y % 32) - 16f;
                    bool rose = Mathf.Abs(Mathf.Sqrt(cx * cx + cy * cy) - 6f) < 1.6f;
                    bool on = da < 2.6f || db < 2.6f || rose;
                    float shade = 0.9f + 0.1f * Mathf.PerlinNoise(x * 0.2f, y * 0.2f);
                    px[y * n + x] = on ? bar * shade : gap;
                }
            return U40Build.MakeTex(n, n, px, "lattice");
        }

        /// <summary>The flag of Oman (without the emblem): red hoist band, white, red and green stripes.</summary>
        static Texture2D FlagTex()
        {
            const int w = 96, h = 64;
            var px = new Color32[w * h];
            Color red = MOMat.Hex("#db161b"), green = MOMat.Hex("#008000");
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = Color.white;
                    if (x < w * 0.27f || (y >= h / 3 && y < 2 * h / 3)) c = red;
                    else if (y < h / 3) c = green;
                    px[y * w + x] = c;
                }
            return U40Build.MakeTex(w, h, px, "flag", false);
        }

        /// <summary>
        /// A facade tile: kind 0 framed windows, 1 arched windows (Omani), 2 a glass curtain wall with mullions.
        /// Some windows light up at night.
        /// </summary>
        public static U40Facade Facade(int seed, Color wall, Color glass, Color frame, int kind, int cols, int rows, float litShare, Vector2 tile)
        {
            const int cell = 32;
            int w = cols * cell, h = rows * cell;
            var rnd = new System.Random(seed);
            var a = new Color32[w * h];
            var e = new Color32[w * h];
            Color32 dark = new Color32(0, 0, 0, 255);
            for (int cy = 0; cy < rows; cy++)
                for (int cx = 0; cx < cols; cx++)
                {
                    bool lit = rnd.NextDouble() < litShare;
                    float warm = (float)rnd.NextDouble();
                    Color32 litC = lit ? (Color32)Color.Lerp(new Color(1f, 0.78f, 0.5f), new Color(0.8f, 0.92f, 1f), warm * warm * warm) : dark;
                    float shade = 0.85f + (float)rnd.NextDouble() * 0.3f;
                    Color g = glass * shade; g.a = 1f;
                    for (int y = 0; y < cell; y++)
                        for (int x = 0; x < cell; x++)
                        {
                            float u = (x + 0.5f) / cell, v = (y + 0.5f) / cell;
                            int i = (cy * cell + y) * w + cx * cell + x;
                            Color c = wall;
                            bool win = false;
                            if (kind == 0)
                            {
                                bool inF = u > 0.2f && u < 0.8f && v > 0.16f && v < 0.84f;
                                win = u > 0.25f && u < 0.75f && v > 0.21f && v < 0.79f;
                                if (inF && !win) c = frame;
                            }
                            else if (kind == 1)
                            {
                                float du = u - 0.5f, dv = v - 0.6f;
                                bool inside = (u > 0.3f && u < 0.7f && v > 0.12f && v < 0.6f) || (v >= 0.6f && du * du + dv * dv < 0.04f);
                                bool inF = (u > 0.26f && u < 0.74f && v > 0.08f && v < 0.6f) || (v >= 0.6f && du * du + dv * dv < 0.0576f);
                                win = inside;
                                if (inF && !win) c = frame;
                            }
                            else
                            {
                                bool mull = u < 0.06f || v < 0.12f;
                                win = !mull;
                                c = frame;
                            }
                            a[i] = win ? (Color32)g : (Color32)c;
                            e[i] = win ? litC : dark;
                        }
                }
            return new U40Facade { Albedo = U40Build.MakeTex(w, h, a, "facade albedo"), Emission = U40Build.MakeTex(w, h, e, "facade lights"), Tile = tile };
        }

        // ------------------------------------------------------------------------------------------- small parts

        /// <summary>A vertical plane in the local XY plane at z, facing +Z (front) or -Z.</summary>
        public static void PlaneZ(U40Mesh m, float cx, float cy, float z, float w, float h, bool front = true, bool twoSided = false)
        {
            var a = new Vector3(cx - w * 0.5f, cy - h * 0.5f, z);
            var b = new Vector3(cx - w * 0.5f, cy + h * 0.5f, z);
            var c = new Vector3(cx + w * 0.5f, cy + h * 0.5f, z);
            var d = new Vector3(cx + w * 0.5f, cy - h * 0.5f, z);
            if (front) m.Quad(a, d, c, b, twoSided); else m.Quad(a, b, c, d, twoSided);
        }

        /// <summary>A vertical plane in the local ZY plane at x, facing +X (outward) or -X.</summary>
        public static void PlaneX(U40Mesh m, float x, float cy, float cz, float w, float h, bool plus = true)
        {
            var a = new Vector3(x, cy - h * 0.5f, cz - w * 0.5f);
            var b = new Vector3(x, cy + h * 0.5f, cz - w * 0.5f);
            var c = new Vector3(x, cy + h * 0.5f, cz + w * 0.5f);
            var d = new Vector3(x, cy - h * 0.5f, cz + w * 0.5f);
            if (plus) m.Quad(a, b, c, d); else m.Quad(a, d, c, b);
        }

        /// <summary>Stepped Omani merlons along a parapet from (x0,z0) to (x1,z1) on top of a roof at height y.</summary>
        public void Crenels(U40Mesh m, float x0, float z0, float x1, float z1, float y, float size = 1.5f)
        {
            float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
            float step = size * (LowEnd ? 2f : 1.5f);
            int n = Mathf.Max(1, Mathf.FloorToInt(len / step));
            float yaw = Mathf.Atan2(x1 - x0, z1 - z0) * Mathf.Rad2Deg + 90f;
            for (int q = 0; q < n; q++)
            {
                float t = (q + 0.5f) / n;
                float x = Mathf.Lerp(x0, x1, t), z = Mathf.Lerp(z0, z1, t);
                m.Box(x, y, z, size * 0.9f, size * 0.7f, size * 0.35f, yaw);
                if (!LowEnd) m.Box(x, y + size * 0.7f, z, size * 0.45f, size * 0.5f, size * 0.35f, yaw);
            }
        }

        /// <summary>Rows of tilted solar panels on a flat roof (w along x, d along z).</summary>
        public void SolarRoof(U40Batch b, float x, float z, float w, float d, float top)
        {
            int rows = Mathf.Max(1, Mathf.FloorToInt(d / 2.6f));
            for (int r = 0; r < rows; r++)
            {
                float zz = z - d * 0.5f + (r + 0.5f) * d / rows;
                b[Solar].BoxC(new Vector3(x, top + 0.75f, zz), new Vector3(w, 0.1f, 1.7f), Quaternion.Euler(-16f, 0f, 0f));
                if (!LowEnd) b[Dark].Box(x, top, zz + 0.4f, w * 0.96f, 0.6f, 0.12f);
            }
        }

        /// <summary>A flat-roofed block with a parapet cap, then solar panels, a green roof or merlons on top.</summary>
        public void Block(U40Batch b, Material skin, float x, float z, float w, float d, float h, float y0, System.Random rnd, bool merlons, int outerSides = 15)
        {
            b[skin].Box(x, y0, z, w, h, d);
            float top = y0 + h;
            b[Cap].Box(x, top, z, w + 0.5f, 0.55f, d + 0.5f);
            top += 0.55f;
            double roll = rnd.NextDouble();
            if (roll < 0.62) SolarRoof(b, x, z, w - 3f, d - 3f, top);
            else if (roll < 0.88) b[Grass].Box(x, top, z, w * 0.7f, 0.3f, d * 0.7f);
            if (merlons && top < 26f)
            {
                var m = b[skin == Villa ? White : Cap];
                float hx = w * 0.5f, hz = d * 0.5f;
                if ((outerSides & 1) != 0) Crenels(m, x - hx, z - hz, x + hx, z - hz, top);
                if ((outerSides & 2) != 0) Crenels(m, x - hx, z + hz, x + hx, z + hz, top);
                if ((outerSides & 4) != 0) Crenels(m, x - hx, z - hz, x - hx, z + hz, top);
                if ((outerSides & 8) != 0) Crenels(m, x + hx, z - hz, x + hx, z + hz, top);
            }
        }

        public void Ghaf(U40Batch b, float x, float y, float z, float s)
        {
            b[Wood].Cyl(new Vector3(x, y, z), 0.35f * s, 0.22f * s, 2.6f * s, 5, false);
            b[Leaf].Blob(new Vector3(x, y + 3.6f * s, z), new Vector3(3.4f, 1.3f, 3.4f) * s, 7, 3);
            if (!LowEnd) b[LeafDark].Blob(new Vector3(x + 0.8f * s, y + 4.3f * s, z - 0.5f * s), new Vector3(2.2f, 0.9f, 2.2f) * s, 6, 3);
        }

        public void Palm(U40Batch b, float x, float y, float z, float s)
        {
            float h = 7f * s;
            b[Wood].Cyl(new Vector3(x, y, z), 0.3f * s, 0.2f * s, h, 5, false);
            int fronds = LowEnd ? 5 : 7;
            for (int i = 0; i < fronds; i++)
            {
                float a = i * Mathf.PI * 2f / fronds;
                var tip = new Vector3(x + Mathf.Sin(a) * 3.2f * s, y + h - 1.1f * s, z + Mathf.Cos(a) * 3.2f * s);
                b[Frond].Rod(new Vector3(x, y + h + 0.2f * s, z), tip, 0.55f * s);
            }
        }

        public void RoundTree(U40Batch b, float x, float y, float z, float s)
        {
            b[Wood].Cyl(new Vector3(x, y, z), 0.25f * s, 0.18f * s, 2.4f * s, 5, false);
            b[LeafDark].Blob(new Vector3(x, y + 3.6f * s, z), new Vector3(2.1f, 2.0f, 2.1f) * s, 7, 4);
        }

        void Planter(U40Batch b, float x, float z)
        {
            b[SandD].Box(x, 0f, z, 1.6f, 0.6f, 0.9f);
            b[Leaf].Blob(new Vector3(x, 0.78f, z), new Vector3(0.7f, 0.3f, 0.4f), 6, 2);
        }

        void Banner(U40Batch b, float x, float z, Color accent)
        {
            b[Dark].Cyl(new Vector3(x, 0f, z), 0.1f, 0.1f, 6.4f, 6, false);
            b[Navy].Box(x + 0.85f, 2.1f, z, 1.5f, 3.75f, 0.06f);
            b[Accent(accent)].Box(x + 0.85f, 5.0f, z, 1.5f, 0.35f, 0.08f);
            b[Gold].Box(x + 0.85f, 5.86f, z, 1.6f, 0.08f, 0.08f);
        }

        void Pool(U40Batch b, float x, float z, float w, float d)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                b[SandD].Box(x, 0f, z + s * (d * 0.5f - 0.25f), w, 0.55f, 0.5f);
                b[SandD].Box(x + s * (w * 0.5f - 0.25f), 0f, z, 0.5f, 0.55f, d - 1f);
            }
            b[Water].Box(x, 0f, z, w - 0.9f, 0.42f, d - 0.9f);
        }

        /// <summary>
        /// A "tree" column: a tapered trunk branching into steel arms that carry an inverted-pyramid gold lattice canopy
        /// (the signature of the web game's pavilions).
        /// </summary>
        public void TreeCanopy(U40Batch b, float cx, float cz, float S = 10f, float Sd = 8f, float top = 9.6f, float tt = 5.4f, bool solar = false)
        {
            const float b0 = 0.9f;
            b[SandD].Cyl(new Vector3(cx, 0f, cz), 0.62f, 0.62f, 0.5f, 10);
            b[Trunk].Cyl(new Vector3(cx, 0f, cz), 0.42f, 0.26f, tt, 10, false);
            var tr = b[Trunk];
            for (int i = 0; i < 4; i++)
            {
                float ax = i < 2 ? 1f : -1f, az = i % 2 == 0 ? 1f : -1f;
                tr.Rod(new Vector3(cx, tt - 1.7f, cz), new Vector3(cx + ax * S * 0.27f, tt + (top - tt) * 0.5f, cz + az * Sd * 0.27f), 0.2f);
                tr.Rod(new Vector3(cx, tt - 0.7f, cz), new Vector3(cx + ax * b0, tt + 0.02f, cz + az * b0), 0.22f);
            }
            var lat = b[Lattice];
            Vector3 b00 = new Vector3(cx - b0, tt, cz - b0), b10 = new Vector3(cx + b0, tt, cz - b0), b11 = new Vector3(cx + b0, tt, cz + b0), b01 = new Vector3(cx - b0, tt, cz + b0);
            Vector3 t00 = new Vector3(cx - S * 0.5f, top, cz - Sd * 0.5f), t10 = new Vector3(cx + S * 0.5f, top, cz - Sd * 0.5f), t11 = new Vector3(cx + S * 0.5f, top, cz + Sd * 0.5f), t01 = new Vector3(cx - S * 0.5f, top, cz + Sd * 0.5f);
            lat.Quad(b00, t00, t10, b10, true);
            lat.Quad(b10, t10, t11, b11, true);
            lat.Quad(b11, t11, t01, b01, true);
            lat.Quad(b01, t01, t00, b00, true);
            lat.Quad(t00, t01, t11, t10, true);
            var g = b[Gold];
            for (int s = -1; s <= 1; s += 2)
            {
                g.Box(cx, top - 0.12f, cz + s * Sd * 0.5f, S + 0.2f, 0.24f, 0.24f);
                g.Box(cx + s * S * 0.5f, top - 0.12f, cz, 0.24f, 0.24f, Sd + 0.2f);
            }
            g.Rod(b00, t00, 0.14f); g.Rod(b10, t10, 0.14f); g.Rod(b11, t11, 0.14f); g.Rod(b01, t01, 0.14f);
            if (solar)
                for (int i = -1; i <= 1; i++)
                    b[Solar].BoxC(new Vector3(cx + i * S * 0.3f, top + 0.12f, cz), new Vector3(S * 0.28f, 0.08f, Sd * 0.85f), Quaternion.Euler(-7f, 0f, 0f));
        }

        /// <summary>An arcade: piers and round arches under a lintel, <paramref name="n"/> bays over <paramref name="span"/> metres.</summary>
        public static void Arcade(U40Mesh m, float x0, float z0, float span, float hA, int n, float pw, float depth)
        {
            float bay = span / n, r = (bay - pw) * 0.5f, sh = Mathf.Max(1.4f, hA - 0.9f - r);
            float zc = z0 + depth * 0.5f;
            for (int i = 0; i <= n; i++)
            {
                float w = i == 0 || i == n ? pw * 0.5f : pw;
                float cx = x0 + i * bay + (i == 0 ? pw * 0.25f : i == n ? -pw * 0.25f : 0f);
                m.Box(cx, 0f, zc, w, hA, depth);
            }
            const int K = 6;
            for (int i = 0; i < n; i++)
            {
                float c = x0 + (i + 0.5f) * bay;
                for (int j = 0; j < K; j++)
                {
                    float xa = c - r + j * 2f * r / K, xb = xa + 2f * r / K, xm = (xa + xb) * 0.5f - c;
                    float yb = sh + Mathf.Sqrt(Mathf.Max(0f, r * r - xm * xm));
                    if (yb < hA) m.Box((xa + xb) * 0.5f, yb, zc, xb - xa, hA - yb, depth);
                }
            }
        }

        // ------------------------------------------------------------------------------------- the landmark pavilion

        public class PavOpts
        {
            public string Id;
            public float Cw = 16f, Ww = 13f, D = 18f, H = 11f, Hw = 7f, Rc = 4f;
            public Color Accent = GoldC;
            public bool GreenRoof, SolarRoof, SolarCanopy, Canopies = true, Pool = true, Flags;
        }

        /// <summary>
        /// The parametric pavilion of the web game (Visitor Centre, Government Services, Care Centre, Sustainability,
        /// Mobility and Innovation): a sandstone centre block with a glazed entrance and a bilingual sign, curved glass
        /// corners, arcaded wings under a lattice frieze, stacked back volumes with lattice panels and gold light slots,
        /// two tree columns with lattice canopies, a fountain pool, planters and banners. Returns where the sign is.
        /// </summary>
        public void Pavilion(U40Batch b, Transform labels, Vector3 pos, float yaw, float S, float SY, PavOpts o)
        {
            float cw = o.Cw, ww = o.Ww, D = o.D, H = o.H, hw = o.Hw, rc = o.Rc, A = 2.8f, W = cw + 2f * ww, t = 0.4f, dz = D * 0.5f;
            b.Frame(pos, yaw, new Vector3(S, SY, -S));
            b[Paving].Box(0f, 0f, dz + 11f, W + 14f, 0.08f, 22f);

            // envelope
            b[Sand].Box(0f, 0f, -dz + t * 0.5f, W, hw, t);
            b[Sand].Box(0f, hw, -dz + t * 0.5f, cw, H - hw, t);
            for (int s = -1; s <= 1; s += 2)
            {
                b[Sand].Box(s * (W * 0.5f - t * 0.5f), 0f, -rc * 0.5f, t, hw, D - rc);
                b[Sand].Box(s * cw * 0.5f, hw - 0.3f, 0f, t, H - hw + 0.3f, D);
            }
            // curved glass corners
            for (int s = -1; s <= 1; s += 2)
            {
                float cx = s * (W * 0.5f - rc), cz = dz - rc, a0 = s > 0 ? 0f : 270f;
                b[Glass].Cyl(new Vector3(cx, 0f, cz), rc, rc, hw - 0.9f, 8, false, a0, a0 + 90f);
                b[Sand].Cyl(new Vector3(cx, hw - 0.9f, cz), rc + 0.22f, rc + 0.22f, 1.4f, 8, true, a0, a0 + 90f);
            }
            // wings: storefronts, roofs, arcades with a lattice frieze
            for (int s = -1; s <= 1; s += 2)
            {
                float x0 = cw * 0.5f, x1 = W * 0.5f - rc, len = x1 - x0, mx = s * (x0 + x1) * 0.5f;
                b[Glass].Box(mx, 0f, dz - 0.15f, len, hw - 0.9f, 0.12f);
                b[Sand].Box(mx, hw - 0.9f, dz - 0.2f, len, 0.9f, 0.4f);
                b[SandD].Box(mx, hw, 0f, len, 0.5f, D);
                b[SandD].Box(s * (x1 + rc * 0.5f), hw, -rc * 0.5f, rc, 0.5f, D - rc);
                float ax0 = cw * 0.5f + 0.25f, ax1 = W * 0.5f - rc - 0.2f, span = ax1 - ax0, hA = hw - 1.5f;
                int n = Mathf.Max(2, Mathf.RoundToInt(span / 3.2f));
                Arcade(b[Sand], s > 0 ? ax0 : -ax1, dz + A - 0.3f, span, hA, n, 0.75f, 0.6f);
                float amx = s * (ax0 + ax1) * 0.5f;
                b[Sand].Box(amx, hA, dz + A, span, hw + 0.7f - hA, 0.6f);
                PlaneZ(b[Lattice], amx, hA + (hw + 0.7f - hA) * 0.5f, dz + A + 0.32f, span - 0.3f, hw + 0.4f - hA);
                b[Sand].Box(amx, hw - 0.35f, dz + A * 0.5f, span, 0.35f, A + 0.3f);
                b[Accent(o.Accent)].Box(amx, hw + 0.62f, dz + A + 0.36f, span, 0.18f, 0.1f);
                if (o.GreenRoof) b[Grass].Box(mx, hw + 0.5f, -0.5f, len - 1f, 0.25f, D - 2f);
                if (o.SolarRoof) SolarRoof(b, mx, -1f, len - 2f, D - 4f, hw + 0.5f);
            }
            // centre block: piers, lintel with the sign, curtain wall and door
            float pw = 2.4f, gw = cw - 2f * pw, gh = H - 2.8f, dw = 3.6f, dh = 3.2f;
            for (int s = -1; s <= 1; s += 2) b[Sand].Box(s * (cw * 0.5f - pw * 0.5f), 0f, dz + 0.3f, pw, H + 0.6f, 1.6f);
            b[SandD].Box(0f, gh, dz + 0.3f, cw, H + 0.6f - gh, 1.6f);
            for (int s = -1; s <= 1; s += 2)
            {
                float a = dw * 0.5f, w2 = gw * 0.5f - a;
                b[Glass].Box(s * (a + w2 * 0.5f), 0f, dz - 0.05f, w2, gh, 0.1f);
            }
            b[Glass].Box(0f, dh, dz - 0.05f, dw, gh - dh, 0.1f);
            b[DarkGlass].Box(0f, 0f, dz - 0.05f, dw, dh, 0.1f);
            b[SandD].Box(0f, H, 0f, cw + 0.8f, 0.6f, D + 0.4f);
            b[Strip].Box(0f, gh - 0.14f, dz + 1.12f, cw - 1.2f, 0.14f, 0.12f);
            b[Gold].Box(0f, H + 0.6f, dz + 0.3f, cw, 0.22f, 1.7f);
            for (int s = -1; s <= 1; s += 2) b[Slot].Box(s * (cw * 0.5f - pw * 0.5f), 0.02f, dz + 1.25f, 1.2f, 0.12f, 0.3f);

            // back elevation: stacked volumes, tall lattice panels, gold light slots
            float bz = -dz - 3.5f, bh = H + 2.6f, bw = cw + 3f;
            b[Sand].Box(0f, 0f, bz, bw, bh, 7f);
            b[SandD].Box(0f, bh, bz, bw + 0.4f, 0.4f, 7.4f);
            for (int s = -1; s <= 1; s += 2)
            {
                b[Dark].Box(s * bw * 0.27f, 0.8f, bz - 3.55f, 3.2f, bh - 1.8f, 0.2f);
                PlaneZ(b[Lattice], s * bw * 0.27f, 0.8f + (bh - 1.8f) * 0.5f, bz - 3.7f, 3.0f, bh - 2f, false);
                b[Slot].Box(s * bw * 0.45f, 1.2f, bz - 3.53f, 0.3f, bh - 3f, 0.12f);
                float wx = s * (cw * 0.5f + ww * 0.5f + 0.5f);
                b[SandD].Box(wx, 0f, -dz - 2.2f, ww - 3f, hw + 1.6f, 4.4f);
                for (int q = -1; q <= 1; q += 2) b[Slot].Box(wx + q * (ww - 3f) * 0.25f, 1.4f, -dz - 4.43f, 0.26f, hw - 1.2f, 0.12f);
            }
            b[Slot].Box(0f, 1.2f, bz - 3.53f, 0.3f, bh - 3f, 0.12f);

            // front: canopies, pool, planters, banners (and flags for the government centre)
            if (o.Canopies)
                for (int s = -1; s <= 1; s += 2) TreeCanopy(b, s * (cw * 0.5f + ww * 0.5f), dz + A + 5.2f, 10f, 8f, hw + 2.6f, hw - 1.6f, o.SolarCanopy);
            if (o.Pool) Pool(b, 0f, dz + A + 9f, 11f, 4.5f);
            for (int s = -1; s <= 1; s += 2)
                for (float x = cw * 0.5f + 2f; x < W * 0.5f - rc; x += 3.6f) Planter(b, s * x, dz + A + 1.2f);
            for (int s = -1; s <= 1; s += 2) Banner(b, s * (W * 0.5f - 2.2f), dz + A + 11.5f, o.Accent);
            if (o.Flags)
                for (int s = -1; s <= 1; s += 2)
                {
                    float fx = s * (W * 0.5f - 5.5f), fz = dz + 15.5f;
                    b[Trunk].Cyl(new Vector3(fx, 0f, fz), 0.12f, 0.08f, 12f, 8, true);
                    PlaneZ(b[Flag], fx + 1.65f, 9.6f, fz, 3.3f, 2.2f, true, true);
                }

            // the bilingual sign on the lintel
            var signY = gh + (H + 0.6f - gh) * 0.5f;
            float lh = (H + 0.6f - gh) * SY;
            SignText(labels, b.Point(new Vector3(0f, signY + 0.55f, dz + 1.2f)), yaw, U40Text.Ar(o.Id), lh * 0.36f, new Color(0.98f, 0.86f, 0.6f), true);
            SignText(labels, b.Point(new Vector3(0f, signY - 0.75f, dz + 1.2f)), yaw, U40Text.En(o.Id), lh * 0.17f, new Color(0.25f, 0.18f, 0.1f), false);
        }

        /// <summary>A sign's line of text that faces the building's front.</summary>
        public static void SignText(Transform parent, Vector3 pos, float yaw, string text, float height, Color color, bool arabic)
        {
            var l = MOUI.Label(parent, pos, text, height, color, TextAnchor.MiddleCenter, arabic ? MOFont.ArabicBold : MOFont.Bold);
            l.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // ---------------------------------------------------------------------------- the commercial galleria

        /// <summary>The Commercial Centre: sandstone galleria with lattice end towers and a glass barrel vault on gold ribs.</summary>
        public void Galleria(U40Batch b, Transform labels, Vector3 pos, float yaw, float S)
        {
            float W = 50f, D = 30f, H = 11f, dz = D * 0.5f, t = 0.4f, tw = 5f, gw = W - 2f * tw;
            b.Frame(pos, yaw, new Vector3(S, S, -S));
            b[Paving].Box(0f, 0f, dz + 6f, W, 0.08f, 12f);
            b[Sand].Box(0f, 0f, -dz + t * 0.5f, W, H, t);
            for (int s = -1; s <= 1; s += 2)
            {
                b[Sand].Box(s * (W * 0.5f - t * 0.5f), 0f, 0f, t, H, D);
                for (float zz = -dz + 3f; zz < dz - 2f; zz += 4f) b[DarkGlass].Box(s * (W * 0.5f + 0.05f), 6f, zz, 0.1f, 3.8f, 1.1f);
            }
            for (float xx = -W * 0.5f + 4f; xx < W * 0.5f - 2f; xx += 4f) b[DarkGlass].Box(xx, 6f, -dz - 0.05f, 1.1f, 3.8f, 0.1f);
            for (int s = -1; s <= 1; s += 2)
            {
                b[Sand].Box(s * (W * 0.5f - tw * 0.5f), 0f, dz + 0.4f, tw, H + 2f, 1.8f);
                PlaneZ(b[Lattice], s * (W * 0.5f - tw * 0.5f), H * 0.5f + 1f, dz + 1.32f, tw - 1.2f, H - 1f);
            }
            b[Glass].Box(0f, 0f, dz - 0.05f, gw, H, 0.1f);
            b[SandD].Box(0f, H, dz + 0.4f, W, 2f, 1.8f);
            b[Strip].Box(0f, H + 1.9f, dz + 1.32f, W - 0.4f, 0.14f, 0.12f);
            // roof with the atrium and the vault
            float aw = 30f, ad = 12f, az0 = 0.5f;
            b[SandD].Box(0f, H, (az0 - ad * 0.5f - dz) * 0.5f, W, 0.6f, az0 - ad * 0.5f + dz);
            b[SandD].Box(0f, H, (az0 + ad * 0.5f + dz) * 0.5f, W, 0.6f, dz - az0 - ad * 0.5f);
            for (int s = -1; s <= 1; s += 2) b[SandD].Box(s * (aw * 0.5f + (W - aw) * 0.25f), H, az0, (W - aw) * 0.5f, 0.6f, ad);
            float r = ad * 0.5f, vy = H + 0.6f;
            var inside = new Vector3(0f, vy, az0);
            const int seg = 14;
            for (int q = 0; q < seg; q++)
            {
                float a0 = q * Mathf.PI / seg, a1 = (q + 1) * Mathf.PI / seg;
                Vector3 p0 = new Vector3(-aw * 0.5f, vy + Mathf.Sin(a0) * r, az0 + Mathf.Cos(a0) * r), p1 = new Vector3(-aw * 0.5f, vy + Mathf.Sin(a1) * r, az0 + Mathf.Cos(a1) * r);
                Vector3 p2 = new Vector3(aw * 0.5f, p1.y, p1.z), p3 = new Vector3(aw * 0.5f, p0.y, p0.z);
                b[Vault].QuadOut(p0, p1, p2, p3, inside);
                for (int s = -1; s <= 1; s += 2)
                    b[Vault].TriOut(new Vector3(s * aw * 0.5f, vy, az0), new Vector3(s * aw * 0.5f, p0.y, p0.z), new Vector3(s * aw * 0.5f, p1.y, p1.z), new Vector3(0f, vy, az0));
            }
            var g = b[Gold];
            for (int i = 0; i <= 10; i++)
            {
                float xx = -aw * 0.5f + i * aw / 10f;
                for (int q = 0; q < 8; q++)
                {
                    float a0 = q / 8f * Mathf.PI, a1 = (q + 1) / 8f * Mathf.PI;
                    g.Rod(new Vector3(xx, vy + Mathf.Sin(a0) * (r + 0.05f), az0 + Mathf.Cos(a0) * (r + 0.05f)), new Vector3(xx, vy + Mathf.Sin(a1) * (r + 0.05f), az0 + Mathf.Cos(a1) * (r + 0.05f)), 0.22f);
                }
            }
            g.Rod(new Vector3(-aw * 0.5f, vy + r + 0.1f, az0), new Vector3(aw * 0.5f, vy + r + 0.1f, az0), 0.3f);
            // entrance canopies, planters, banners
            TreeCanopy(b, 0f, dz + 6f, 13f, 8f, 9.2f, 5.4f);
            for (int s = -1; s <= 1; s += 2) TreeCanopy(b, s * 15f, dz + 5.5f, 9f, 7f, 8f, 4.8f);
            for (int s = -1; s <= 1; s += 2) foreach (float xx in new[] { 5f, 9f, 20f, 23.5f }) Planter(b, s * xx, dz + 2.2f);
            for (int s = -1; s <= 1; s += 2) Banner(b, s * (W * 0.5f - 1.6f), dz + 9.5f, GoldC);
            SignText(labels, b.Point(new Vector3(0f, H + 1.2f, dz + 1.4f)), yaw, U40Text.Ar("c.mall"), 1.15f * S, new Color(0.98f, 0.86f, 0.6f), true);
            SignText(labels, b.Point(new Vector3(-14f, H + 1.05f, dz + 1.4f)), yaw, U40Text.En("c.mall"), 0.6f * S, new Color(0.25f, 0.18f, 0.1f), false);
        }

        // ------------------------------------------------------------------------------- the referral hospital

        /// <summary>
        /// The Referral Hospital: an enterable podium, ward towers with white fins and lattice end screens, a helipad
        /// with red lights, twin lattice canopies at the drop-off and an emergency bay.
        /// </summary>
        public void Hospital(U40Batch b, Transform labels, Vector3 pos, float yaw, float S)
        {
            float W = 50f, D = 26f, ph = 6.5f, dz = D * 0.5f, t = 0.4f;
            b.Frame(pos, yaw, new Vector3(S, S, -S));
            b[Asphalt].Box(0f, 0f, dz + 7f, W + 6f, 0.08f, 14f);
            b[Paint].Box(0f, 0f, dz + 7f, W + 6f, 0.1f, 0.25f);
            b[Render].Box(0f, 0f, -dz + t * 0.5f, W, ph, t);
            for (int s = -1; s <= 1; s += 2)
            {
                b[Render].Box(s * (W * 0.5f - t * 0.5f), 0f, 0f, t, ph, D);
                b[Sand].Box(s * (W * 0.5f - 2f), 0f, dz + 0.3f, 4f, ph + 0.6f, 1.2f);
            }
            b[Glass].Box(0f, 0f, dz - 0.05f, W - 8f, ph, 0.1f);
            b[SandD].Box(0f, ph, 0f, W + 0.6f, 0.6f, D + 0.6f);
            b[Teal].Box(0f, ph - 0.6f, dz + 0.65f, W, 0.6f, 0.12f);
            b[Sand].Box(0f, ph + 0.6f, dz + 0.25f, 17f, 2.2f, 0.3f);
            b[Strip].Box(0f, ph + 2.2f, dz + 0.42f, 17f, 0.12f, 0.12f);
            // ward towers
            var towers = new[] { new Vector4(0f, -5.5f, 46f, 13f), new Vector4(16f, 6f, 13f, 12f) };
            var tops = new[] { 26f, 19f };
            for (int k = 0; k < 2; k++)
            {
                var T = towers[k]; float y1 = tops[k];
                b[Health].Box(T.x, ph + 0.6f, T.y, T.z, y1 - ph - 0.6f, T.w);
                b[SandD].Box(T.x, y1, T.y, T.z + 0.6f, 0.6f, T.w + 0.6f);
                for (float xx = T.x - T.z * 0.5f + 1.5f; xx < T.x + T.z * 0.5f - 1f; xx += 3f) b[White].Box(xx, ph + 1f, T.y + T.w * 0.5f + 0.3f, 0.4f, y1 - ph - 1.5f, 0.6f);
                for (int s = -1; s <= 1; s += 2) PlaneX(b[Lattice], T.x + s * (T.z * 0.5f + 0.06f), (ph + y1) * 0.5f + 0.3f, T.y, T.w - 2f, y1 - ph - 2.5f, s > 0);
            }
            // helipad on the tall tower
            float hy = tops[0] + 0.6f, hz = -5.5f;
            b[Dark].Cyl(new Vector3(-12f, hy, hz), 6f, 6f, 0.3f, 24);
            b[Paint].Box(-13.2f, hy + 0.3f, hz, 0.9f, 0.04f, 5f);
            b[Paint].Box(-10.8f, hy + 0.3f, hz, 0.9f, 0.04f, 5f);
            b[Paint].Box(-12f, hy + 0.3f, hz, 2.4f, 0.05f, 0.9f);
            b[Paint].Disc(new Vector3(-12f, hy + 0.31f, hz), 5.4f, 32, 5.0f);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                b[Red].Box(-12f + Mathf.Cos(a) * 5.7f, hy + 0.3f, hz + Mathf.Sin(a) * 5.7f, 0.35f, 0.18f, 0.35f);
            }
            // drop-off canopies and the emergency bay
            for (int s = -1; s <= 1; s += 2) TreeCanopy(b, s * 7f, dz + 7f, 12f, 9f, 7.4f, 4.2f);
            b[White].Box(W * 0.5f + 4f, 3.6f, 4f, 8f, 0.4f, 9f);
            for (int q = -1; q <= 1; q += 2) b[Trunk].Cyl(new Vector3(W * 0.5f + 7.5f, 0f, 4f + q * 4f), 0.15f, 0.15f, 3.6f, 8, false);
            b[Red].Box(W * 0.5f + 0.2f, 2.6f, 4f, 0.2f, 0.9f, 6f);
            for (int s = -1; s <= 1; s += 2) Banner(b, s * (W * 0.5f - 1.2f), dz + 15.5f, MOMat.Hex("#7cc7c0"));
            SignText(labels, b.Point(new Vector3(0f, ph + 1.95f, dz + 0.5f)), yaw, U40Text.Ar("c.hospital"), 0.85f * S, new Color(0.12f, 0.36f, 0.34f), true);
            SignText(labels, b.Point(new Vector3(0f, ph + 0.95f, dz + 0.5f)), yaw, U40Text.En("c.hospital"), 0.45f * S, new Color(0.2f, 0.2f, 0.2f), false);
        }

        // ------------------------------------------------------------------------------------ the smart villas

        /// <summary>A walled plot with a two-storey villa, merlons, a solar roof, a lawn, a small pool and a palm.</summary>
        public void SmartVilla(U40Batch b, float x, float z, float yaw, System.Random rnd)
        {
            b.Frame(new Vector3(x, 0f, z), yaw, 1f);
            b[Grass].Box(0f, 0f, 0f, 15.4f, 0.12f, 15.4f);
            for (int s = -1; s <= 1; s += 2)
            {
                b[Sand].Box(0f, 0f, s * 7.7f, 15.7f, 1.4f, 0.3f);
                b[Sand].Box(s * 7.7f, 0f, 0f, 0.3f, 1.4f, 15.4f);
            }
            b[Paving].Box(-3f, 0f, -5.8f, 3f, 0.16f, 4f);
            Block(b, Villa, 1.5f, 2.2f, 10f, 8f, 6.5f, 0f, rnd, true);
            b[Villa].Box(2.5f, 7.05f, 3.2f, 5.5f, 3.2f, 5f);
            b[Cap].Box(2.5f, 10.25f, 3.2f, 6f, 0.4f, 5.5f);
            if (!LowEnd)
            {
                var m = b[White];
                Crenels(m, -0.25f, 0.7f, 5.25f, 0.7f, 10.65f, 1.1f);
            }
            b[Water].Box(-4.2f, 0f, -2.5f, 4f, 0.25f, 2.6f);
            Palm(b, -5.5f, 0f, 4.5f, 0.75f);
        }

        // ------------------------------------------------------------------------- the plaza and its fountain

        /// <summary>The city centre plaza: paving rings, a basin and a tall white column (its glowing rings are built apart, they turn).</summary>
        public void Plaza(U40Batch b, Vector3 pos, float k)
        {
            b.Frame(pos, 0f, 1f);
            b[Paving].Disc(new Vector3(0f, 0.1f, 0f), 17f * k, 48);
            b[PlazaGold].Disc(new Vector3(0f, 0.14f, 0f), 10f * k, 40);
            b[Render].Cyl(new Vector3(0f, 0f, 0f), 4.4f * k, 4.4f * k, 0.9f, 32);
            b[Water].Disc(new Vector3(0f, 0.92f, 0f), 4.1f * k, 32);
            b[White].Cyl(new Vector3(0f, 0.5f, 0f), 0.7f * k, 0.25f * k, 13f * k, 6, true);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                Ghaf(b, Mathf.Sin(a) * 14.5f * k, 0f, Mathf.Cos(a) * 14.5f * k, 1.1f);
            }
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + 0.5f;
                b[Wood].Box(Mathf.Sin(a) * 12f * k, 0f, Mathf.Cos(a) * 12f * k, 2.4f, 0.5f, 0.7f, a * Mathf.Rad2Deg);
            }
        }
    }
}

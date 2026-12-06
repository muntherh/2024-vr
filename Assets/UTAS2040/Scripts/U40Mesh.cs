using System.Collections.Generic;
using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// Collects boxes, rods, quads, triangles, cylinders, tori and blobs into one mesh (one draw call per material).
    /// Shapes are given in a local frame set by <see cref="Frame"/>; a negative Z scale mirrors the frame, which lets a
    /// design drawn with +Z toward the front (as in the OMAN 2040 web game) be placed with its front facing -Z here.
    /// UVs are in metres divided by <see cref="Tile"/>, so textures keep their true size on every surface.
    /// </summary>
    public class U40Mesh
    {
        readonly List<Vector3> _v = new List<Vector3>();
        readonly List<Vector3> _n = new List<Vector3>();
        readonly List<Vector2> _uv = new List<Vector2>();
        readonly List<int> _t = new List<int>();
        Matrix4x4 _m = Matrix4x4.identity, _nm = Matrix4x4.identity;
        bool _flip;

        /// <summary>Metres per texture repeat (U, V).</summary>
        public Vector2 Tile = new Vector2(4f, 4f);

        public int Vertices { get { return _v.Count; } }

        /// <summary>Everything added next is placed at <paramref name="origin"/>, turned by <paramref name="yaw"/> degrees and scaled.</summary>
        public void Frame(Vector3 origin, float yaw, Vector3 scale)
        {
            _m = Matrix4x4.TRS(origin, Quaternion.Euler(0f, yaw, 0f), scale);
            _nm = _m.inverse.transpose;
            _flip = scale.x * scale.y * scale.z < 0f;
        }

        public void Frame(Vector3 origin, float yaw = 0f, float scale = 1f) { Frame(origin, yaw, Vector3.one * scale); }

        public Vector3 Point(Vector3 local) { return _m.MultiplyPoint3x4(local); }

        void Tri(int a, int b, int c)
        {
            if (_flip) { _t.Add(a); _t.Add(c); _t.Add(b); }
            else { _t.Add(a); _t.Add(b); _t.Add(c); }
        }

        int Vert(Vector3 local, Vector3 localNormal, Vector2 uv)
        {
            _v.Add(_m.MultiplyPoint3x4(local));
            _n.Add(_nm.MultiplyVector(localNormal).normalized);
            _uv.Add(uv);
            return _v.Count - 1;
        }

        /// <summary>A flat quad a-b-c-d, front side where a→b→c turns clockwise (Unity's front-face rule).</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool twoSided = false)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(c - a, d - a);
            n.Normalize();
            // UVs projected on the quad's own plane
            var u = (b - a).sqrMagnitude > 1e-8f ? (d - a).normalized : Vector3.right;
            var w = Vector3.Cross(n, u);
            System.Func<Vector3, Vector2> uv = p => new Vector2(Vector3.Dot(p - a, u) / Tile.x, Vector3.Dot(p - a, w) / Tile.y);
            int i0 = Vert(a, n, uv(a)), i1 = Vert(b, n, uv(b)), i2 = Vert(c, n, uv(c)), i3 = Vert(d, n, uv(d));
            Tri(i0, i1, i2); Tri(i0, i2, i3);
            if (twoSided)
            {
                int j0 = Vert(a, -n, uv(a)), j1 = Vert(b, -n, uv(b)), j2 = Vert(c, -n, uv(c)), j3 = Vert(d, -n, uv(d));
                Tri(j0, j2, j1); Tri(j0, j3, j2);
            }
        }

        /// <summary>A triangle whose front faces away from <paramref name="inside"/>.</summary>
        public void TriOut(Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, a - inside) < 0f) { var s = b; b = c; c = s; n = -n; }
            n.Normalize();
            var u = (b - a).normalized;
            var w = Vector3.Cross(n, u);
            System.Func<Vector3, Vector2> uv = p => new Vector2(Vector3.Dot(p - a, u) / Tile.x, Vector3.Dot(p - a, w) / Tile.y);
            int i0 = Vert(a, n, uv(a)), i1 = Vert(b, n, uv(b)), i2 = Vert(c, n, uv(c));
            Tri(i0, i1, i2);
        }

        /// <summary>A quad (two triangles) whose front faces away from <paramref name="inside"/>.</summary>
        public void QuadOut(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside)
        {
            TriOut(a, b, c, inside);
            TriOut(a, c, d, inside);
        }

        /// <summary>
        /// A box standing on its base: (x, y, z) is the centre of the bottom face. <paramref name="yaw"/> turns it about
        /// its own vertical axis. The bottom face is left out unless <paramref name="bottom"/> is set.
        /// </summary>
        public void Box(float x, float y, float z, float sx, float sy, float sz, float yaw = 0f, bool bottom = false)
        {
            var c = new Vector3(x, y + sy * 0.5f, z);
            BoxC(c, new Vector3(sx, sy, sz), Quaternion.Euler(0f, yaw, 0f), bottom);
        }

        /// <summary>A box by its centre, size and rotation.</summary>
        public void BoxC(Vector3 c, Vector3 size, Quaternion rot, bool bottom = true)
        {
            var hx = rot * new Vector3(size.x * 0.5f, 0f, 0f);
            var hy = rot * new Vector3(0f, size.y * 0.5f, 0f);
            var hz = rot * new Vector3(0f, 0f, size.z * 0.5f);
            Face(c - hz, -hz, hx, hy, size.x, size.y);
            Face(c + hz, hz, -hx, hy, size.x, size.y);
            Face(c - hx, -hx, -hz, hy, size.z, size.y);
            Face(c + hx, hx, hz, hy, size.z, size.y);
            Face(c + hy, hy, hx, hz, size.x, size.z);
            if (bottom) Face(c - hy, -hy, hx, -hz, size.x, size.z);
        }

        // one face: centre, outward half-axis, half-axes along U and V (U × V points... chosen so the front faces out)
        void Face(Vector3 c, Vector3 outward, Vector3 hu, Vector3 hv, float lu, float lv)
        {
            var n = outward.normalized;
            Vector3 a = c - hu - hv, b = c - hu + hv, cc = c + hu + hv, d = c + hu - hv;
            float u1 = lu / Tile.x, v1 = lv / Tile.y;
            // make the winding match the outward normal
            var cross = Vector3.Cross(b - a, cc - a);
            int i0 = Vert(a, n, new Vector2(0f, 0f)), i1 = Vert(b, n, new Vector2(0f, v1)), i2 = Vert(cc, n, new Vector2(u1, v1)), i3 = Vert(d, n, new Vector2(u1, 0f));
            if (Vector3.Dot(cross, n) >= 0f) { Tri(i0, i1, i2); Tri(i0, i2, i3); }
            else { Tri(i0, i2, i1); Tri(i0, i3, i2); }
        }

        /// <summary>A square-section beam from <paramref name="a"/> to <paramref name="b"/>.</summary>
        public void Rod(Vector3 a, Vector3 b, float thickness)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f) return;
            var rot = Quaternion.LookRotation(d / len, Mathf.Abs(d.y / len) > 0.99f ? Vector3.forward : Vector3.up);
            BoxC((a + b) * 0.5f, new Vector3(thickness, thickness, len), rot, true);
        }

        /// <summary>
        /// An upright (tapered) cylinder from <paramref name="basePos"/>, radius <paramref name="r0"/> at the bottom and
        /// <paramref name="r1"/> at the top. A partial one runs from <paramref name="a0"/> to <paramref name="a1"/> degrees,
        /// measured from +Z toward +X (x = r·sin a, z = r·cos a).
        /// </summary>
        public void Cyl(Vector3 basePos, float r0, float r1, float h, int seg = 16, bool caps = true, float a0 = 0f, float a1 = 360f)
        {
            float slope = (r0 - r1) / Mathf.Max(1e-4f, h);
            int start = _v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(a0, a1, (float)i / seg);
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                var n = (dir + Vector3.up * slope).normalized;
                float u = (a1 - a0) * Mathf.Deg2Rad * Mathf.Max(r0, r1) * i / seg / Tile.x;
                Vert(basePos + dir * r0, n, new Vector2(u, 0f));
                Vert(basePos + dir * r1 + Vector3.up * h, n, new Vector2(u, h / Tile.y));
            }
            for (int i = 0; i < seg; i++)
            {
                int b = start + i * 2;
                Tri(b, b + 3, b + 1); Tri(b, b + 2, b + 3);
            }
            if (!caps) return;
            int top = Vert(basePos + Vector3.up * h, Vector3.up, Vector2.zero);
            int ring = _v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(a0, a1, (float)i / seg);
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Vert(basePos + dir * r1 + Vector3.up * h, Vector3.up, new Vector2(dir.x * r1 / Tile.x, dir.z * r1 / Tile.y));
            }
            for (int i = 0; i < seg; i++) Tri(top, ring + i, ring + i + 1);
        }

        /// <summary>A flat disc (or ring when <paramref name="inner"/> &gt; 0) lying at height y, facing up.</summary>
        public void Disc(Vector3 centre, float radius, int seg = 32, float inner = 0f)
        {
            int start = _v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.PI * 2f * i / seg;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Vert(centre + dir * inner, Vector3.up, new Vector2(dir.x * inner, dir.z * inner) / Tile.x);
                Vert(centre + dir * radius, Vector3.up, new Vector2(dir.x * radius, dir.z * radius) / Tile.x);
            }
            for (int i = 0; i < seg; i++)
            {
                int b = start + i * 2;
                Tri(b, b + 1, b + 3); Tri(b, b + 3, b + 2);
            }
        }

        /// <summary>A ring tube in the horizontal plane (the plaza fountain's rings, the data hub halo).</summary>
        public void Torus(Vector3 centre, float radius, float tube, int seg = 48, int sides = 8)
        {
            int start = _v.Count;
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.PI * 2f * i / seg;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                for (int j = 0; j <= sides; j++)
                {
                    float b = Mathf.PI * 2f * j / sides;
                    var n = dir * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    Vert(centre + dir * radius + n * tube, n, new Vector2((float)i / seg * 8f, (float)j / sides));
                }
            }
            int row = sides + 1;
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = start + i * row + j;
                    Tri(a, a + row + 1, a + 1); Tri(a, a + row, a + row + 1);
                }
        }

        /// <summary>A low-poly ellipsoid (tree crowns, domes): 8 around, 4 up.</summary>
        public void Blob(Vector3 centre, Vector3 radii, int around = 8, int up = 4, bool half = false)
        {
            int start = _v.Count;
            int rows = up;
            float lat0 = half ? 0f : -90f;
            for (int j = 0; j <= rows; j++)
            {
                float lat = Mathf.Deg2Rad * Mathf.Lerp(lat0, 90f, (float)j / rows);
                for (int i = 0; i <= around; i++)
                {
                    float lon = Mathf.PI * 2f * i / around;
                    var n = new Vector3(Mathf.Cos(lat) * Mathf.Sin(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Cos(lon));
                    var p = centre + Vector3.Scale(n, radii);
                    Vert(p, new Vector3(n.x / radii.x, n.y / radii.y, n.z / radii.z).normalized, new Vector2((float)i / around, (float)j / rows));
                }
            }
            int r = around + 1;
            for (int j = 0; j < rows; j++)
                for (int i = 0; i < around; i++)
                {
                    int a = start + j * r + i;
                    Tri(a, a + r + 1, a + r); Tri(a, a + 1, a + r + 1);
                }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (_v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(_v); m.SetNormals(_n); m.SetUVs(0, _uv); m.SetTriangles(_t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Adds the collected mesh under <paramref name="parent"/> (nothing when empty) and clears the builder.</summary>
        public GameObject Emit(Transform parent, Material mat, string name)
        {
            if (_v.Count == 0) return null;
            var go = MOFactory.Node(name, parent, Vector3.zero, Vector3.one, ToMesh(name), mat);
            Clear();
            return go;
        }

        public void Clear() { _v.Clear(); _n.Clear(); _uv.Clear(); _t.Clear(); }
    }
}

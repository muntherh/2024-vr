using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// Procedural meshes (no imported models): cube, cylinder, sphere with a known texture mapping, rounded panels,
    /// the portal frame and rings. Every triangle is wound from the normal it should face, so nothing is inside out.
    /// </summary>
    public static class MOMesh
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        sealed class Builder
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<Vector2> UV = new List<Vector2>();
            public readonly List<int> T = new List<int>();

            public int Add(Vector3 p, Vector3 n, Vector2 uv)
            {
                V.Add(p); N.Add(n); UV.Add(uv);
                return V.Count - 1;
            }

            /// <summary>Adds a triangle whose front faces <paramref name="facing"/>.</summary>
            public void Tri(int a, int b, int c, Vector3 facing)
            {
                var n = Vector3.Cross(V[b] - V[a], V[c] - V[a]);
                if (Vector3.Dot(n, facing) < 0f) { int t = b; b = c; c = t; }
                T.Add(a); T.Add(b); T.Add(c);
            }

            public void Quad(int a, int b, int c, int d, Vector3 facing)
            {
                Tri(a, b, c, facing);
                Tri(a, c, d, facing);
            }

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(V);
                m.SetNormals(N);
                m.SetUVs(0, UV);
                m.SetTriangles(T, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        static Mesh Cached(string key, System.Func<Mesh> make)
        {
            Mesh m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;
            m = make();
            Cache[key] = m;
            return m;
        }

        /// <summary>Unit direction for a latitude / longitude in degrees, matching the planet textures.</summary>
        public static Vector3 Dir(float latDeg, float lonDeg)
        {
            float lat = latDeg * Mathf.Deg2Rad, lon = lonDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
        }

        /// <summary>Unit cube centred on the origin.</summary>
        public static Mesh Cube()
        {
            return Cached("cube", () =>
            {
                var b = new Builder();
                var axes = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
                foreach (var n in axes)
                {
                    var u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                    var w = Vector3.Cross(n, u);
                    int a = b.Add((n - u - w) * 0.5f, n, new Vector2(0f, 0f));
                    int c = b.Add((n + u - w) * 0.5f, n, new Vector2(0f, 1f));
                    int d = b.Add((n + u + w) * 0.5f, n, new Vector2(1f, 1f));
                    int e = b.Add((n - u + w) * 0.5f, n, new Vector2(1f, 0f));
                    b.Quad(a, c, d, e, n);
                }
                return b.Build("MOCube");
            });
        }

        /// <summary>Cylinder along Y: diameter 1, height 1.</summary>
        public static Mesh Cylinder(int segments = 24)
        {
            return Cached("cyl" + segments, () =>
            {
                var b = new Builder();
                for (int i = 0; i < segments; i++)
                {
                    float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                    var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                    var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                    float u0 = (float)i / segments, u1 = (float)(i + 1) / segments;
                    int p0 = b.Add(d0 * 0.5f + Vector3.down * 0.5f, d0, new Vector2(u0, 0f));
                    int p1 = b.Add(d0 * 0.5f + Vector3.up * 0.5f, d0, new Vector2(u0, 1f));
                    int p2 = b.Add(d1 * 0.5f + Vector3.up * 0.5f, d1, new Vector2(u1, 1f));
                    int p3 = b.Add(d1 * 0.5f + Vector3.down * 0.5f, d1, new Vector2(u1, 0f));
                    b.Quad(p0, p1, p2, p3, (d0 + d1) * 0.5f);
                    foreach (float y in new[] { 0.5f, -0.5f })
                    {
                        var n = new Vector3(0f, Mathf.Sign(y), 0f);
                        int c = b.Add(new Vector3(0f, y, 0f), n, new Vector2(0.5f, 0.5f));
                        int e0 = b.Add(d0 * 0.5f + Vector3.up * y, n, new Vector2(0.5f + d0.x * 0.5f, 0.5f + d0.z * 0.5f));
                        int e1 = b.Add(d1 * 0.5f + Vector3.up * y, n, new Vector2(0.5f + d1.x * 0.5f, 0.5f + d1.z * 0.5f));
                        b.Tri(c, e0, e1, n);
                    }
                }
                return b.Build("MOCylinder");
            });
        }

        /// <summary>Tapered cylinder along Y, height 1: bottom diameter 1, top diameter <paramref name="top"/> (0 = cone).</summary>
        public static Mesh Frustum(float top, int segments = 24)
        {
            return Cached("fr" + top.ToString("F3") + "_" + segments, () =>
            {
                var b = new Builder();
                float rb = 0.5f, rt = 0.5f * top;
                for (int i = 0; i < segments; i++)
                {
                    float a0 = i * Mathf.PI * 2f / segments, a1 = (i + 1) * Mathf.PI * 2f / segments;
                    var d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0));
                    var d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                    var n0 = (d0 + Vector3.up * (rb - rt)).normalized;
                    var n1 = (d1 + Vector3.up * (rb - rt)).normalized;
                    float u0 = (float)i / segments, u1 = (float)(i + 1) / segments;
                    int p0 = b.Add(d0 * rb + Vector3.down * 0.5f, n0, new Vector2(u0, 0f));
                    int p1 = b.Add(d0 * rt + Vector3.up * 0.5f, n0, new Vector2(u0, 1f));
                    int p2 = b.Add(d1 * rt + Vector3.up * 0.5f, n1, new Vector2(u1, 1f));
                    int p3 = b.Add(d1 * rb + Vector3.down * 0.5f, n1, new Vector2(u1, 0f));
                    var facing = (n0 + n1) * 0.5f;
                    if (rt > 0.0001f) b.Quad(p0, p1, p2, p3, facing);
                    else b.Tri(p0, p1, p3, facing);
                    foreach (float y in new[] { 0.5f, -0.5f })
                    {
                        float r = y > 0f ? rt : rb;
                        if (r < 0.0001f) continue;
                        var n = new Vector3(0f, Mathf.Sign(y), 0f);
                        int c = b.Add(new Vector3(0f, y, 0f), n, new Vector2(0.5f, 0.5f));
                        int e0 = b.Add(d0 * r + Vector3.up * y, n, new Vector2(0.5f + d0.x * 0.5f, 0.5f + d0.z * 0.5f));
                        int e1 = b.Add(d1 * r + Vector3.up * y, n, new Vector2(0.5f + d1.x * 0.5f, 0.5f + d1.z * 0.5f));
                        b.Tri(c, e0, e1, n);
                    }
                }
                return b.Build("MOFrustum");
            });
        }

        /// <summary>
        /// Sphere of diameter 1 with an equirectangular mapping: u runs around (longitude -180..180), v from south to
        /// north. <paramref name="inside"/> turns it inside out (for the sky).
        /// </summary>
        public static Mesh Sphere(int lon = 64, int lat = 32, bool inside = false)
        {
            return Cached("sphere" + lon + "x" + lat + inside, () =>
            {
                var b = new Builder();
                for (int j = 0; j <= lat; j++)
                {
                    float v = (float)j / lat;
                    for (int i = 0; i <= lon; i++)
                    {
                        float u = (float)i / lon;
                        var d = Dir((v - 0.5f) * 180f, u * 360f - 180f);
                        b.Add(d * 0.5f, inside ? -d : d, new Vector2(u, v));
                    }
                }
                int row = lon + 1;
                for (int j = 0; j < lat; j++)
                {
                    for (int i = 0; i < lon; i++)
                    {
                        int a = j * row + i, c = a + 1, d = a + row + 1, e = a + row;
                        var mid = (b.V[a] + b.V[c] + b.V[d] + b.V[e]) * (inside ? -1f : 1f);
                        b.Tri(a, c, d, mid);
                        b.Tri(a, d, e, mid);
                    }
                }
                return b.Build("MOSphere");
            });
        }

        /// <summary>Outline of a rounded rectangle, counter-clockwise, in the XY plane.</summary>
        static List<Vector2> RoundedLoop(float w, float h, float r, int cornerSegments)
        {
            r = Mathf.Clamp(r, 0.0001f, Mathf.Min(w, h) * 0.5f);
            var pts = new List<Vector2>();
            var centers = new[]
            {
                new Vector2(w * 0.5f - r, h * 0.5f - r), new Vector2(-w * 0.5f + r, h * 0.5f - r),
                new Vector2(-w * 0.5f + r, -h * 0.5f + r), new Vector2(w * 0.5f - r, -h * 0.5f + r),
            };
            for (int k = 0; k < 4; k++)
            {
                for (int s = 0; s <= cornerSegments; s++)
                {
                    float a = (k * 90f + s * 90f / cornerSegments) * Mathf.Deg2Rad;
                    pts.Add(centers[k] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            }
            return pts;
        }

        /// <summary>Flat rounded rectangle in the XY plane, visible from -Z (like Unity's quad). UV covers the whole shape.</summary>
        public static Mesh RoundedRect(float w, float h, float r, int cornerSegments = 6)
        {
            string key = "rr" + w.ToString("F4") + "_" + h.ToString("F4") + "_" + r.ToString("F4") + "_" + cornerSegments;
            return Cached(key, () =>
            {
                var b = new Builder();
                var loop = RoundedLoop(w, h, r, cornerSegments);
                int c = b.Add(Vector3.zero, Vector3.back, new Vector2(0.5f, 0.5f));
                foreach (var p in loop) b.Add(new Vector3(p.x, p.y, 0f), Vector3.back, new Vector2(p.x / w + 0.5f, p.y / h + 0.5f));
                for (int i = 0; i < loop.Count; i++) b.Tri(c, 1 + i, 1 + (i + 1) % loop.Count, Vector3.back);
                return b.Build("MORoundedRect");
            });
        }

        /// <summary>
        /// A rounded rectangular frame with depth (the portal): a ring between an outer and an inner rounded outline,
        /// extruded along Z and centred on Z = 0.
        /// </summary>
        public static Mesh RoundedFrame(float outerW, float outerH, float outerR, float innerW, float innerH, float innerR, float depth, int cornerSegments = 8)
        {
            string key = "rf" + outerW.ToString("F4") + outerH.ToString("F4") + outerR.ToString("F4") + innerW.ToString("F4") + innerH.ToString("F4") + innerR.ToString("F4") + depth.ToString("F4") + cornerSegments;
            return Cached(key, () =>
            {
                var b = new Builder();
                var o = RoundedLoop(outerW, outerH, outerR, cornerSegments);
                var n = RoundedLoop(innerW, innerH, innerR, cornerSegments);
                int count = o.Count;
                float zf = -depth * 0.5f, zb = depth * 0.5f;

                // front and back faces
                foreach (float z in new[] { zf, zb })
                {
                    var facing = z < 0f ? Vector3.back : Vector3.forward;
                    int start = b.V.Count;
                    for (int i = 0; i < count; i++)
                    {
                        b.Add(new Vector3(o[i].x, o[i].y, z), facing, new Vector2(o[i].x / outerW + 0.5f, o[i].y / outerH + 0.5f));
                        b.Add(new Vector3(n[i].x, n[i].y, z), facing, new Vector2(n[i].x / outerW + 0.5f, n[i].y / outerH + 0.5f));
                    }
                    for (int i = 0; i < count; i++)
                    {
                        int j = (i + 1) % count;
                        b.Quad(start + i * 2, start + j * 2, start + j * 2 + 1, start + i * 2 + 1, facing);
                    }
                }

                // outer and inner walls
                for (int wall = 0; wall < 2; wall++)
                {
                    var loop = wall == 0 ? o : n;
                    float sign = wall == 0 ? 1f : -1f;
                    int start = b.V.Count;
                    for (int i = 0; i < count; i++)
                    {
                        var prev = loop[(i + count - 1) % count];
                        var next = loop[(i + 1) % count];
                        var tangent = (next - prev).normalized;
                        var normal = new Vector3(tangent.y, -tangent.x, 0f) * sign; // outward for a counter-clockwise loop
                        b.Add(new Vector3(loop[i].x, loop[i].y, zf), normal, new Vector2((float)i / count, 0f));
                        b.Add(new Vector3(loop[i].x, loop[i].y, zb), normal, new Vector2((float)i / count, 1f));
                    }
                    for (int i = 0; i < count; i++)
                    {
                        int j = (i + 1) % count;
                        var facing = (b.N[start + i * 2] + b.N[start + j * 2]) * 0.5f;
                        b.Quad(start + i * 2, start + j * 2, start + j * 2 + 1, start + i * 2 + 1, facing);
                    }
                }
                return b.Build("MORoundedFrame");
            });
        }

        /// <summary>
        /// Flat ring in the XZ plane (around Y). u runs from the inner to the outer edge. One-sided geometry facing +Y:
        /// use it with a two-sided material.
        /// </summary>
        public static Mesh Annulus(float inner, float outer, int segments = 96)
        {
            string key = "an" + inner.ToString("F4") + "_" + outer.ToString("F4") + "_" + segments;
            return Cached(key, () =>
            {
                var b = new Builder();
                for (int i = 0; i <= segments; i++)
                {
                    float a = i * Mathf.PI * 2f / segments;
                    var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    b.Add(d * inner, Vector3.up, new Vector2(0f, (float)i / segments));
                    b.Add(d * outer, Vector3.up, new Vector2(1f, (float)i / segments));
                }
                for (int i = 0; i < segments; i++)
                    b.Quad(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2, Vector3.up);
                return b.Build("MOAnnulus");
            });
        }

        /// <summary>Flat disc in the XZ plane facing +Y, diameter 1. UV tiles by <paramref name="tiling"/>.</summary>
        public static Mesh Disc(int segments = 64, float tiling = 1f)
        {
            return Cached("disc" + segments + "_" + tiling.ToString("F3"), () =>
            {
                var b = new Builder();
                int c = b.Add(Vector3.zero, Vector3.up, new Vector2(0.5f, 0.5f) * tiling);
                for (int i = 0; i <= segments; i++)
                {
                    float a = i * Mathf.PI * 2f / segments;
                    var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.5f;
                    b.Add(d, Vector3.up, new Vector2(d.x + 0.5f, d.z + 0.5f) * tiling);
                }
                for (int i = 0; i < segments; i++) b.Tri(c, 1 + i, 2 + i, Vector3.up);
                return b.Build("MODisc");
            });
        }

        /// <summary>Unit quad in the XY plane, visible from -Z, with the texture repeated <paramref name="tiling"/> times.</summary>
        public static Mesh Quad(float tileX = 1f, float tileY = 1f)
        {
            return Cached("quad" + tileX.ToString("F3") + "_" + tileY.ToString("F3"), () =>
            {
                var b = new Builder();
                int a = b.Add(new Vector3(-0.5f, -0.5f, 0f), Vector3.back, new Vector2(0f, 0f));
                int c = b.Add(new Vector3(-0.5f, 0.5f, 0f), Vector3.back, new Vector2(0f, tileY));
                int d = b.Add(new Vector3(0.5f, 0.5f, 0f), Vector3.back, new Vector2(tileX, tileY));
                int e = b.Add(new Vector3(0.5f, -0.5f, 0f), Vector3.back, new Vector2(tileX, 0f));
                b.Quad(a, c, d, e, Vector3.back);
                return b.Build("MOQuad");
            });
        }
    }
}

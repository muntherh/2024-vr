using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>Builds every object from code: boxes, cylinders, quads, 3D text, lines. Sizes are in metres.</summary>
    public static class MOFactory
    {
        public static GameObject Empty(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        public static GameObject Node(string name, Transform parent, Vector3 localPos, Vector3 scale, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }

        public static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Material mat, string name = "Box")
        {
            return Node(name, parent, pos, size, MOMesh.Cube(), mat);
        }

        /// <summary>Upright cylinder (along Y).</summary>
        public static GameObject Cyl(Transform parent, Vector3 pos, float diameter, float height, Material mat, string name = "Cyl")
        {
            return Node(name, parent, pos, new Vector3(diameter, height, diameter), MOMesh.Cylinder(), mat);
        }

        public static GameObject Ball(Transform parent, Vector3 pos, float diameter, Material mat, string name = "Ball")
        {
            return Node(name, parent, pos, Vector3.one * diameter, MOMesh.Sphere(24, 12), mat);
        }

        /// <summary>Flat rectangle in the parent's XY plane, visible from the -Z side.</summary>
        public static GameObject Quad(Transform parent, Vector3 pos, Vector2 size, Material mat, string name = "Quad")
        {
            return Node(name, parent, pos, new Vector3(size.x, size.y, 1f), MOMesh.Quad(), mat);
        }

        /// <summary>A box between two points (rods, cable trays, arms).</summary>
        public static GameObject Rod(Transform parent, Vector3 from, Vector3 to, float thickness, Material mat, string name = "Rod")
        {
            var go = Node(name, parent, (from + to) * 0.5f, new Vector3(thickness, thickness, Vector3.Distance(from, to)), MOMesh.Cube(), mat);
            var dir = to - from;
            if (dir.sqrMagnitude > 1e-8f) go.transform.localRotation = Quaternion.LookRotation(dir.normalized, Mathf.Abs(dir.normalized.y) > 0.99f ? Vector3.forward : Vector3.up);
            return go;
        }

        /// <summary>Box collider with an explicit size in the object's local units (so the laser can hit it).</summary>
        public static BoxCollider Hit(GameObject go, Vector3 size, Vector3 center = default(Vector3))
        {
            var c = go.GetComponent<BoxCollider>();
            if (c == null) c = go.AddComponent<BoxCollider>();
            c.size = size;
            c.center = center;
            return c;
        }

        /// <summary>3D text. <paramref name="height"/> is the letter height in metres; text reads from the -Z side.</summary>
        public static TextMesh Text(Transform parent, Vector3 pos, string text, float height, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, MOFont font = MOFont.Body, int pixels = 0)
        {
            if (pixels <= 0) pixels = TextPixels(height);
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = MOMat.GetFont(font);
            tm.fontSize = pixels;
            tm.characterSize = height * 10f / pixels;
            tm.anchor = anchor;
            tm.alignment = anchor == TextAnchor.UpperLeft || anchor == TextAnchor.MiddleLeft || anchor == TextAnchor.LowerLeft ? TextAlignment.Left
                : anchor == TextAnchor.UpperRight || anchor == TextAnchor.MiddleRight || anchor == TextAnchor.LowerRight ? TextAlignment.Right
                : TextAlignment.Center;
            tm.color = color;
            tm.richText = false;
            tm.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = MOMat.Text(font);
            return tm;
        }

        /// <summary>Glyph resolution for a letter height: high enough that text stays sharp in the headset.</summary>
        public static int TextPixels(float height) { return height >= 0.12f ? 160 : 112; }

        /// <summary>Breaks text into lines no wider than <paramref name="maxWidth"/> metres at the given letter height.</summary>
        public static string Wrap(string text, float maxWidth, float height, MOFont font = MOFont.Body, int pixels = 0)
        {
            if (pixels <= 0) pixels = TextPixels(height);
            if (string.IsNullOrEmpty(text)) return string.Empty;
            var f = MOMat.GetFont(font);
            f.RequestCharactersInTexture(text + " ", pixels, FontStyle.Normal);
            float scale = height / pixels;
            var result = new System.Text.StringBuilder();
            foreach (var paragraph in text.Split('\n'))
            {
                if (result.Length > 0) result.Append('\n');
                float line = 0f;
                bool first = true;
                foreach (var word in paragraph.Split(' '))
                {
                    float w = 0f;
                    foreach (char ch in word) w += Advance(f, ch, pixels) * scale;
                    float space = Advance(f, ' ', pixels) * scale;
                    if (!first && line + space + w > maxWidth)
                    {
                        result.Append('\n');
                        line = 0f;
                        first = true;
                    }
                    if (!first) { result.Append(' '); line += space; }
                    result.Append(word);
                    line += w;
                    first = false;
                }
            }
            return result.ToString();
        }

        static float Advance(Font f, char ch, int pixels)
        {
            CharacterInfo info;
            return f.GetCharacterInfo(ch, out info, pixels) ? info.advance : pixels * 0.55f;
        }

        public static LineRenderer Line(Transform parent, Color color, float width, bool worldSpace = false, int queue = 3000)
        {
            var go = new GameObject("Line");
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = MOMat.Glow(Color.white, null, queue);
            lr.startColor = color;
            lr.endColor = color;
            lr.widthMultiplier = width;
            lr.positionCount = 2;
            lr.useWorldSpace = worldSpace;
            lr.numCapVertices = 3;
            lr.numCornerVertices = 3;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        /// <summary>A cable hanging between two points (local space of the parent).</summary>
        public static LineRenderer Cable(Transform parent, Vector3 from, Vector3 to, Color color, float width = 0.008f, float sag = 0.12f, int points = 14)
        {
            var lr = Line(parent, color, width);
            lr.sharedMaterial = MOMat.Flat(color);
            lr.positionCount = points;
            for (int i = 0; i < points; i++)
            {
                float t = (float)i / (points - 1);
                var p = Vector3.Lerp(from, to, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * sag;
                lr.SetPosition(i, p);
            }
            return lr;
        }

        /// <summary>Turns an object so its front (-Z side: quads, text, panels) faces a viewer standing at <paramref name="viewer"/>.</summary>
        public static void FaceViewer(Transform t, Vector3 viewer, bool keepUpright = true)
        {
            var dir = t.position - viewer;
            if (keepUpright) dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) t.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        /// <summary>
        /// Merges every static mesh under <paramref name="root"/> that shares a material into one mesh (far fewer draw
        /// calls). Only for decoration that never moves: objects with colliders, targets or text are left alone.
        /// </summary>
        public static void Merge(GameObject root)
        {
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var done = new List<GameObject>();
            var toRoot = root.transform.worldToLocalMatrix;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                var go = mf.gameObject;
                if (go == root || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                if (go.GetComponent<Collider>() != null || go.GetComponent<TextMesh>() != null || go.GetComponent<MOTarget>() != null) continue;
                if (go.transform.childCount > 0 || go.name.StartsWith("~")) continue; // "~" marks things that change (blinking lights)
                var r = go.GetComponent<MeshRenderer>();
                if (r == null || r.sharedMaterial == null || !r.enabled) continue;
                List<CombineInstance> list;
                if (!groups.TryGetValue(r.sharedMaterial, out list)) { list = new List<CombineInstance>(); groups[r.sharedMaterial] = list; }
                list.Add(new CombineInstance { mesh = mf.sharedMesh, transform = toRoot * go.transform.localToWorldMatrix });
                done.Add(go);
            }
            foreach (var pair in groups)
            {
                var mesh = new Mesh { name = "Merged", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                Node("Merged " + pair.Key.name, root.transform, Vector3.zero, Vector3.one, mesh, pair.Key);
            }
            foreach (var go in done) Object.Destroy(go);
        }
    }
}

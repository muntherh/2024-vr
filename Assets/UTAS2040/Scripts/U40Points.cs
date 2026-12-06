using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// A cloud of soft glowing points drawn as camera-facing quads in one mesh (one draw call): the campus turning into
    /// data, the drone show, the rocket's trail, fireworks, stars. Positions are in this object's local space.
    /// A point with size 0 is hidden. Set <see cref="Dirty"/> or leave <see cref="Live"/> on to rebuild every frame.
    /// </summary>
    public class U40Points : MonoBehaviour
    {
        public Vector3[] Pos;
        public Color32[] Col;
        public float[] Size;
        /// <summary>Rebuild every frame (moving points). Off for still clouds, which then only face the camera once.</summary>
        public bool Live = true;
        public bool Dirty = true;
        /// <summary>Each quad faces this object's origin instead of the camera (a still sky dome of stars).</summary>
        public bool FaceCenter;

        Camera _cam;
        Mesh _mesh;
        Vector3[] _v;
        Color32[] _c;
        Material _mat;

        public int Count { get { return Pos.Length; } }
        public Material Material { get { return _mat; } }

        public static U40Points Create(string name, Transform parent, int count, Camera cam, Texture tex = null, int queue = 3050)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<U40Points>();
            p.Init(count, cam, tex != null ? tex : MOMat.Tex("dot"), queue);
            return p;
        }

        void Init(int count, Camera cam, Texture tex, int queue)
        {
            _cam = cam;
            Pos = new Vector3[count];
            Col = new Color32[count];
            Size = new float[count];
            _v = new Vector3[count * 4];
            _c = new Color32[count * 4];
            var uv = new Vector2[count * 4];
            var tri = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                uv[i * 4] = new Vector2(0f, 0f);
                uv[i * 4 + 1] = new Vector2(0f, 1f);
                uv[i * 4 + 2] = new Vector2(1f, 1f);
                uv[i * 4 + 3] = new Vector2(1f, 0f);
                tri[i * 6] = i * 4; tri[i * 6 + 1] = i * 4 + 1; tri[i * 6 + 2] = i * 4 + 2;
                tri[i * 6 + 3] = i * 4; tri[i * 6 + 4] = i * 4 + 2; tri[i * 6 + 5] = i * 4 + 3;
                Col[i] = new Color32(255, 255, 255, 255);
            }
            _mesh = new Mesh { name = "U40 points" };
            if (count * 4 > 65000) _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            _mesh.MarkDynamic();
            _mesh.vertices = _v;
            _mesh.uv = uv;
            _mesh.colors32 = _c;
            _mesh.triangles = tri;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f); // never culled
            _mat = MOMat.Own(MOMat.Glow(Color.white, tex, queue));
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = _mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>Overall opacity (multiplies every point's own alpha).</summary>
        public float Opacity
        {
            set
            {
                var c = _mat.color;
                c.a = Mathf.Clamp01(value);
                _mat.color = c;
            }
        }

        void LateUpdate()
        {
            if (!Live && !Dirty) return;
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            Dirty = false;
            // camera axes in this object's space; quads face the camera's view plane (steady in both eyes)
            var right = transform.InverseTransformDirection(_cam.transform.right) * 0.5f;
            var up = transform.InverseTransformDirection(_cam.transform.up) * 0.5f;
            int n = Pos.Length;
            for (int i = 0; i < n; i++)
            {
                float s = Size[i];
                int k = i * 4;
                if (s <= 0f)
                {
                    _v[k] = _v[k + 1] = _v[k + 2] = _v[k + 3] = Vector3.zero;
                    continue;
                }
                Vector3 p = Pos[i], r = right * s, u = up * s;
                if (FaceCenter && p.sqrMagnitude > 1e-6f)
                {
                    var n0 = p.normalized;
                    var side = Vector3.Cross(Mathf.Abs(n0.y) > 0.95f ? Vector3.forward : Vector3.up, n0).normalized;
                    r = side * (0.5f * s);
                    u = Vector3.Cross(n0, side) * (0.5f * s);
                }
                _v[k] = p - r - u;
                _v[k + 1] = p - r + u;
                _v[k + 2] = p + r + u;
                _v[k + 3] = p + r - u;
                var c = Col[i];
                _c[k] = c; _c[k + 1] = c; _c[k + 2] = c; _c[k + 3] = c;
            }
            _mesh.vertices = _v;
            _mesh.colors32 = _c;
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_mat != null) Destroy(_mat);
        }
    }
}

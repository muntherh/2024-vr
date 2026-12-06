using System.Collections.Generic;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// The sky-rail line: a smooth curve (Catmull-Rom) through the control points, resampled by distance so the cabin
    /// can be placed at any metre along it. Points are the cabin floor; the rail runs <see cref="RailHeight"/> above.
    /// </summary>
    public class U40Route
    {
        public const float RailHeight = 3.4f;

        readonly List<Vector3> _p = new List<Vector3>();
        readonly List<float> _s = new List<float>();
        readonly Vector3[] _control;
        readonly float[] _controlS;

        public float Length { get; private set; }
        public int ControlCount { get { return _control.Length; } }

        public U40Route(Vector3[] control, float step = 1.5f)
        {
            _control = control;
            _controlS = new float[control.Length];
            int n = control.Length;
            _p.Add(control[0]);
            _s.Add(0f);
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 p0 = control[Mathf.Max(i - 1, 0)], p1 = control[i], p2 = control[i + 1], p3 = control[Mathf.Min(i + 2, n - 1)];
                int sub = Mathf.Max(4, Mathf.CeilToInt(Vector3.Distance(p1, p2) / step));
                for (int k = 1; k <= sub; k++)
                {
                    var q = CatmullRom(p0, p1, p2, p3, (float)k / sub);
                    _s.Add(_s[_s.Count - 1] + Vector3.Distance(_p[_p.Count - 1], q));
                    _p.Add(q);
                }
                _controlS[i + 1] = _s[_s.Count - 1];
            }
            Length = _s[_s.Count - 1];
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        /// <summary>Distance along the line at a control point.</summary>
        public float SAt(int controlIndex) { return _controlS[Mathf.Clamp(controlIndex, 0, _controlS.Length - 1)]; }

        public Vector3 Control(int i) { return _control[Mathf.Clamp(i, 0, _control.Length - 1)]; }

        int Find(float s)
        {
            int lo = 0, hi = _s.Count - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (_s[mid] <= s) lo = mid; else hi = mid;
            }
            return lo;
        }

        /// <summary>The cabin floor position at a distance along the line.</summary>
        public Vector3 Point(float s)
        {
            s = Mathf.Clamp(s, 0f, Length);
            int i = Find(s);
            if (i >= _p.Count - 1) return _p[_p.Count - 1];
            float span = _s[i + 1] - _s[i];
            return Vector3.Lerp(_p[i], _p[i + 1], span > 1e-5f ? (s - _s[i]) / span : 0f);
        }

        /// <summary>Unit direction of travel, averaged over 28 m so the heading turns smoothly.</summary>
        public Vector3 Tangent(float s)
        {
            var d = Point(s + 14f) - Point(s - 14f);
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.forward;
        }

        /// <summary>Heading in degrees (0 = +Z, 90 = +X).</summary>
        public float Yaw(float s)
        {
            var t = Tangent(s);
            return Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;
        }

        /// <summary>Evenly spaced samples (every <paramref name="spacing"/> metres) — for the rail mesh and pylons.</summary>
        public List<Vector3> Samples(float spacing)
        {
            var list = new List<Vector3>();
            int count = Mathf.Max(2, Mathf.CeilToInt(Length / spacing) + 1);
            for (int i = 0; i < count; i++) list.Add(Point(Mathf.Min(i * spacing, Length)));
            return list;
        }

        /// <summary>Horizontal distance from a point to the line, and the line's height there (coarse search).</summary>
        public float Nearest(Vector3 p, out float height, float stride = 6f)
        {
            float best = float.MaxValue;
            height = 0f;
            int step = Mathf.Max(1, Mathf.RoundToInt(stride / 1.5f));
            for (int i = 0; i < _p.Count; i += step)
            {
                float dx = _p[i].x - p.x, dz = _p[i].z - p.z;
                float d = dx * dx + dz * dz;
                if (d < best) { best = d; height = _p[i].y; }
            }
            return Mathf.Sqrt(best);
        }
    }

    /// <summary>
    /// Distance along the line as a function of time: a monotone cubic (Fritsch–Carlson) through (time, distance)
    /// keys, so the cabin never stops or reverses between keys and its speed changes smoothly.
    /// </summary>
    public class U40Profile
    {
        readonly float[] _t, _s, _m;

        public U40Profile(float[] times, float[] distances)
        {
            int n = times.Length;
            _t = times; _s = distances; _m = new float[n];
            var d = new float[n - 1];
            for (int i = 0; i < n - 1; i++) d[i] = (_s[i + 1] - _s[i]) / Mathf.Max(1e-4f, _t[i + 1] - _t[i]);
            _m[0] = d[0];
            _m[n - 1] = d[n - 2];
            for (int i = 1; i < n - 1; i++) _m[i] = d[i - 1] * d[i] <= 0f ? 0f : (d[i - 1] + d[i]) * 0.5f;
            for (int i = 0; i < n - 1; i++)
            {
                if (Mathf.Abs(d[i]) < 1e-6f) { _m[i] = 0f; _m[i + 1] = 0f; continue; }
                float a = _m[i] / d[i], b = _m[i + 1] / d[i];
                float h = a * a + b * b;
                if (h > 9f)
                {
                    float k = 3f / Mathf.Sqrt(h);
                    _m[i] = k * a * d[i];
                    _m[i + 1] = k * b * d[i];
                }
            }
            // the very first and last keys start and end at rest
            _m[0] = 0f;
            _m[n - 1] = 0f;
        }

        public float Duration { get { return _t[_t.Length - 1]; } }

        public float Distance(float time)
        {
            if (time <= _t[0]) return _s[0];
            int n = _t.Length;
            if (time >= _t[n - 1]) return _s[n - 1];
            int i = 0;
            while (i < n - 2 && time > _t[i + 1]) i++;
            float h = _t[i + 1] - _t[i], u = (time - _t[i]) / h;
            float u2 = u * u, u3 = u2 * u;
            return (2f * u3 - 3f * u2 + 1f) * _s[i] + (u3 - 2f * u2 + u) * h * _m[i] + (-2f * u3 + 3f * u2) * _s[i + 1] + (u3 - u2) * h * _m[i + 1];
        }
    }
}

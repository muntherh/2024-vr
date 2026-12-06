using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// Live counters for the AI Lab's wall displays: AI agents online, tasks completed and other figures that rise
    /// every second. They are a simulation for the exhibit (stated on the display), not real-world statistics.
    /// </summary>
    public class AgentCounters : MonoBehaviour
    {
        sealed class Counter
        {
            public MOLabel Label;
            public double Value, Rate, Jitter, Min, Max;
            public string Format, Suffix;
            public bool Walk; // a value that wanders around its start instead of only rising
            public double Center;
        }

        readonly List<Counter> _counters = new List<Counter>();
        LineRenderer _chart;
        readonly float[] _loss = new float[40];
        float _tick, _chartTick;
        int _step = 14220;
        System.Random _rnd = new System.Random(3);
        Vector2 _chartOrigin, _chartSize;

        /// <summary>A rising counter: <paramref name="rate"/> per second, with a little randomness.</summary>
        public void AddRising(MOLabel label, double start, double rate, double jitter, string format, string suffix = "")
        {
            _counters.Add(new Counter { Label = label, Value = start, Rate = rate, Jitter = jitter, Format = format, Suffix = suffix });
            Show(_counters[_counters.Count - 1]);
        }

        /// <summary>A counter that drifts around <paramref name="center"/> within ±<paramref name="range"/>.</summary>
        public void AddWandering(MOLabel label, double center, double range, string format, string suffix = "")
        {
            _counters.Add(new Counter { Label = label, Value = center, Center = center, Min = center - range, Max = center + range, Walk = true, Jitter = range * 0.08, Format = format, Suffix = suffix });
            Show(_counters[_counters.Count - 1]);
        }

        /// <summary>A small training-loss chart drawn with a line, falling as training goes on.</summary>
        public void SetChart(LineRenderer line, Vector2 origin, Vector2 size)
        {
            _chart = line;
            _chartOrigin = origin;
            _chartSize = size;
            float v = 0.9f;
            for (int i = 0; i < _loss.Length; i++)
            {
                v = Mathf.Max(0.12f, v * 0.955f + ((float)_rnd.NextDouble() - 0.5f) * 0.04f);
                _loss[i] = v;
            }
            _chart.positionCount = _loss.Length;
            DrawChart();
        }

        static void Show(Counter c)
        {
            c.Label.Set(c.Value.ToString(c.Format, CultureInfo.InvariantCulture) + c.Suffix);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (var c in _counters)
            {
                if (c.Walk)
                {
                    c.Value += ((_rnd.NextDouble() - 0.5) * 2.0 * c.Jitter + (c.Center - c.Value) * 0.02) * dt * 10.0;
                    c.Value = System.Math.Max(c.Min, System.Math.Min(c.Max, c.Value));
                }
                else c.Value += (c.Rate + (_rnd.NextDouble() - 0.5) * 2.0 * c.Jitter) * dt;
            }
            _tick += dt;
            if (_tick >= 0.1f) // refresh the text ten times a second
            {
                _tick = 0f;
                foreach (var c in _counters) Show(c);
            }
            _chartTick += dt;
            if (_chart != null && _chartTick >= 0.5f)
            {
                _chartTick = 0f;
                _step += 5;
                for (int i = 0; i < _loss.Length - 1; i++) _loss[i] = _loss[i + 1];
                float last = _loss[_loss.Length - 2];
                _loss[_loss.Length - 1] = Mathf.Clamp(last * 0.997f + ((float)_rnd.NextDouble() - 0.5f) * 0.035f, 0.08f, 1f);
                DrawChart();
            }
        }

        void DrawChart()
        {
            for (int i = 0; i < _loss.Length; i++)
            {
                float x = _chartOrigin.x + _chartSize.x * i / (_loss.Length - 1);
                float y = _chartOrigin.y + _chartSize.y * _loss[i];
                _chart.SetPosition(i, new Vector3(x, y, MOUI.Z * 2.5f));
            }
        }
    }

    /// <summary>Points of light flowing from the walls into the AI core along curved paths: data arriving to train it.</summary>
    public class DataStreams : MonoBehaviour
    {
        struct Mote
        {
            public Transform T;
            public Vector3 A, B, C;
            public float Phase, Speed;
        }

        readonly List<Mote> _motes = new List<Mote>();
        Camera _cam;

        public void Build(Camera cam, Vector3 core, float coreRadius, float hallRadius, Color color, int count)
        {
            _cam = cam;
            var r = new System.Random(23);
            var mat = MOMat.Glow(new Color(color.r, color.g, color.b, 0.9f), MOMat.Tex("dot"), 3070);
            for (int i = 0; i < count; i++)
            {
                float a = (float)(r.NextDouble() * 360.0) * Mathf.Deg2Rad;
                // start on the wall, away from the visitor's side of the hall (no motes in the visitor's face)
                var start = new Vector3(Mathf.Cos(a) * (hallRadius - 0.4f), 1f + (float)r.NextDouble() * 5f, Mathf.Sin(a) * (hallRadius - 0.4f));
                if (start.z < -2f) start.z = -start.z * 0.4f;
                var end = core + (start - core).normalized * coreRadius;
                var mid = (start + end) * 0.5f + new Vector3(0f, 1.2f + (float)r.NextDouble() * 1.5f, 0f);
                var q = MOFactory.Quad(transform, start, Vector2.one * (0.05f + (float)r.NextDouble() * 0.05f), mat, "~Data");
                _motes.Add(new Mote { T = q.transform, A = start, B = mid, C = end, Phase = (float)r.NextDouble(), Speed = 0.08f + (float)r.NextDouble() * 0.1f });
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var eye = _cam != null ? _cam.transform.position : Vector3.zero;
            for (int i = 0; i < _motes.Count; i++)
            {
                var m = _motes[i];
                m.Phase += m.Speed * dt;
                if (m.Phase > 1f) m.Phase -= 1f;
                float t = m.Phase, u = 1f - t;
                m.T.localPosition = u * u * m.A + 2f * u * t * m.B + t * t * m.C;
                var dir = m.T.position - eye;
                if (dir.sqrMagnitude > 0.0001f) m.T.rotation = Quaternion.LookRotation(dir);
                _motes[i] = m;
            }
        }
    }
}

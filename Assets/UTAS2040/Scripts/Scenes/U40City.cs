using System.Collections;
using System.Collections.Generic;
using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// The smart city the line crosses: blocks of towers with lit windows, four landmarks (a smart hospital, the digital
    /// government centre, solar homes and the port), and the data that links them — arcs of light carrying pulses, and
    /// one bright packet showing a government service done in a minute.
    /// </summary>
    public class U40City : MonoBehaviour
    {
        class Arc
        {
            public Vector3 A, B, C;
            public float Speed, Phase;
            public Color Color;
        }

        U40App _app;
        readonly List<Arc> _arcs = new List<Arc>();
        readonly List<Transform> _labels = new List<Transform>();
        readonly List<Transform> _shuttles = new List<Transform>();
        readonly List<Vector3> _shuttleA = new List<Vector3>(), _shuttleB = new List<Vector3>();
        U40Points _pulses;
        Transform _packet;
        LineRenderer _packetTrail;
        float _streams, _packetStart = -1f;
        U40Points _lamps;
        float _lampsOn = -1f;
        readonly List<Vector3> _trail = new List<Vector3>();

        public static readonly Vector3 Hospital = new Vector3(-200f, 0f, 520f);
        public static readonly Vector3 GovCentre = new Vector3(150f, 0f, 470f);
        public static readonly Vector3 Homes = new Vector3(-120f, 0f, 700f);
        public static readonly Vector3 Port = new Vector3(300f, 0f, 820f);

        public float Progress { get; private set; }

        public IEnumerator Build(U40App app)
        {
            _app = app;
            var glass = U40Build.Facade(41, MOMat.Hex("#8ea9bf"), MOMat.Hex("#2c5476"), 6, 5, 0.86f, 0.74f, 0.5f, new Vector2(14f, 14f));
            var stone = U40Build.Facade(42, MOMat.Hex("#e6dccb"), MOMat.Hex("#3a4b5a"), 4, 4, 0.6f, 0.55f, 0.45f, new Vector2(12f, 12f));
            var dark = U40Build.Facade(43, MOMat.Hex("#253041"), MOMat.Hex("#163246"), 5, 6, 0.9f, 0.5f, 0.6f, new Vector2(12f, 12f));
            var mats = new[]
            {
                U40Build.Emissive(Color.white, glass.Albedo, glass.Emission, new Color(1f, 0.88f, 0.7f), 0.88f, 0.5f, 0f, 1.5f),
                U40Build.Emissive(Color.white, stone.Albedo, stone.Emission, new Color(1f, 0.82f, 0.55f), 0.35f, 0.05f, 0f, 1.4f),
                U40Build.Emissive(Color.white, dark.Albedo, dark.Emission, new Color(0.55f, 0.85f, 1f), 0.8f, 0.5f, 0f, 1.7f),
            };
            var tiles = new[] { glass.Tile, stone.Tile, dark.Tile };
            var roof = MOMat.Lit(MOMat.Hex("#59616d"), 0.3f, 0.2f);
            var rnd = new System.Random(1970);

            var blocks = MOFactory.Empty("City blocks", transform, Vector3.zero);
            int count = 0;
            for (float bz = 310f; bz < 770f; bz += 62f)
            {
                for (float bx = -372f; bx < 372f; bx += 62f)
                {
                    // one, two or four buildings per block (50 x 50 m lots between 12 m streets)
                    int split = rnd.Next(5);
                    int parts = split == 0 ? 1 : split < 3 ? 2 : 4;
                    for (int k = 0; k < parts; k++)
                    {
                        float ox = parts == 1 ? 0f : (k % 2 == 0 ? -12.5f : 12.5f);
                        float oz = parts == 4 ? (k < 2 ? -12.5f : 12.5f) : 0f;
                        float maxW = parts == 1 ? 44f : 21f, maxD = parts == 4 ? 21f : 44f;
                        float w = maxW * U40Build.Range(rnd, 0.7f, 1f), d = maxD * U40Build.Range(rnd, 0.7f, 1f);
                        float x = bx + ox, z = bz + oz;
                        if (Reserved(x, z, w, d)) continue;
                        float g = _app.Land.Ground(x, z);
                        if (g < -0.5f) continue; // the sea
                        float centre = 1f - Mathf.Clamp01(new Vector2(x - U40Layout.CityCentre.x, z - U40Layout.CityCentre.z).magnitude / 420f);
                        float h = Mathf.Lerp(14f, 40f, (float)rnd.NextDouble()) + centre * centre * U40Build.Range(rnd, 20f, 110f);
                        // never into the line: within 45 m of it, keep 14 m below the cabin
                        float lineH;
                        float dist = app.Route.Nearest(new Vector3(x, 0f, z), out lineH, 6f) - Mathf.Max(w, d) * 0.5f;
                        if (dist < 45f) h = Mathf.Min(h, lineH - 14f - g);
                        if (dist < 9f) continue;
                        if (h < 8f) h = 8f;
                        int m = h > 60f ? (rnd.Next(2) == 0 ? 0 : 2) : rnd.Next(3);
                        float yaw = rnd.Next(4) == 0 ? U40Build.Range(rnd, -8f, 8f) : 0f;
                        U40Build.Building(blocks.transform, new Vector3(x, g, z), new Vector3(w, h, d), mats[m], tiles[m], yaw);
                        if (h > 50f && rnd.Next(2) == 0)
                            U40Build.Building(blocks.transform, new Vector3(x, g + h, z), new Vector3(w * 0.6f, h * 0.18f, d * 0.6f), mats[m], tiles[m], yaw, "Crown");
                        else MOFactory.Box(blocks.transform, new Vector3(x, g + h + 0.6f, z), new Vector3(w * 0.4f, 1.2f, d * 0.3f), roof, "Plant room");
                        count++;
                    }
                }
                Progress = 0.6f * (bz - 310f) / 460f;
                yield return null;
            }
            MOFactory.Merge(blocks);
            Debug.Log("[UTAS2040] City: " + count + " buildings.");

            BuildLandmarks(mats, tiles);
            Progress = 0.8f;
            yield return null;
            BuildStreets();
            BuildData();
            Progress = 1f;
        }

        /// <summary>Lots kept for the landmarks and the main avenue under the line.</summary>
        static bool Reserved(float x, float z, float w, float d)
        {
            foreach (var p in new[] { Hospital, GovCentre, Homes, Port })
                if (Mathf.Abs(x - p.x) < 40f + w * 0.5f && Mathf.Abs(z - p.z) < 40f + d * 0.5f) return true;
            return false;
        }

        void BuildLandmarks(Material[] mats, Vector2[] tiles)
        {
            var white = MOMat.Lit(MOMat.Hex("#f3f4f6"), 0.5f, 0.1f);
            var teal = U40Build.Emissive(MOMat.Hex("#0b2b2b"), null, null, U40Cabin.Teal, 0.4f, 0f, 1.2f, 2.6f);
            var gold = U40Build.Emissive(MOMat.Hex("#2b230b"), null, null, U40Cabin.Gold, 0.4f, 0f, 1f, 2.4f);

            // smart hospital: two white wings, a glass link, a drone pad on the roof
            var hos = Landmark("Hospital", Hospital);
            U40Build.Building(hos, new Vector3(-18f, 0f, 0f), new Vector3(22f, 30f, 50f), mats[1], tiles[1]);
            U40Build.Building(hos, new Vector3(18f, 0f, 0f), new Vector3(22f, 30f, 50f), mats[1], tiles[1]);
            U40Build.Building(hos, new Vector3(0f, 10f, 0f), new Vector3(14f, 10f, 18f), mats[0], tiles[0]);
            MOFactory.Node("Drone pad", hos, new Vector3(18f, 30.2f, 0f), new Vector3(16f, 0.2f, 16f), MOMesh.Cylinder(32), white);
            MOFactory.Node("Pad ring", hos, new Vector3(18f, 30.35f, 0f), Vector3.one, MOMesh.Annulus(6.4f, 7.2f, 48), teal);
            MOFactory.Box(hos, new Vector3(-18f, 24f, -25.3f), new Vector3(3f, 10f, 0.4f), teal, "Cross");
            MOFactory.Box(hos, new Vector3(-18f, 24f, -25.3f), new Vector3(10f, 3f, 0.4f), teal, "Cross");
            Tag(hos, "c.hospital", 46f);

            // digital government centre: a glass tower inside a ring
            var gov = Landmark("Digital government", GovCentre);
            {
                U40Build.Building(gov, Vector3.zero, new Vector3(24f, 50f, 24f), mats[0], tiles[0], 45f);
                MOFactory.Node("Ring", gov, new Vector3(0f, 34f, 0f), new Vector3(1f, 1f, 1f), MOMesh.Annulus(22f, 24f, 96), gold);
                MOFactory.Node("Ring under", gov, new Vector3(0f, 33.9f, 0f), new Vector3(1f, -1f, 1f), MOMesh.Annulus(22f, 24f, 96), gold);
                for (int i = 0; i < 4; i++)
                {
                    var a = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward * 23f;
                    MOFactory.Rod(gov, new Vector3(a.x, 0f, a.z), new Vector3(a.x, 34f, a.z), 0.8f, white, "Column");
                }
            }
            Tag(gov, "c.gov", 64f);

            // homes: rows of villas with solar roofs and small gardens
            var homes = Landmark("Solar homes", Homes);
            var house = MOMat.Lit(MOMat.Hex("#efe7d8"), 0.25f);
            var pv = MOMat.Lit(MOMat.Hex("#1b2f57"), 0.93f, 0.75f);
            var garden = MOMat.Lit(MOMat.Hex("#5f9a48"), 0.1f);
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 5; c++)
                {
                    var p = new Vector3(-36f + c * 18f, 0f, -27f + r * 18f);
                    MOFactory.Box(homes, p + new Vector3(0f, 0.15f, 0f), new Vector3(16f, 0.3f, 16f), garden, "Garden");
                    MOFactory.Box(homes, p + new Vector3(0f, 3.5f, 0f), new Vector3(10f, 7f, 9f), house, "House");
                    MOFactory.Box(homes, p + new Vector3(0f, 7.2f, 0f), new Vector3(9f, 0.25f, 8f), pv, "Solar roof");
                }
            Tag(homes, "c.home", 22f);

            // the port, on the water: a quay, cranes and stacks of containers
            var port = Landmark("Port", new Vector3(Port.x, 0f, Port.z));
            var quay = MOMat.Lit(MOMat.Hex("#9b9a96"), 0.2f);
            MOFactory.Box(port, new Vector3(0f, 0.5f, 0f), new Vector3(70f, 2f, 140f), quay, "Quay");
            var crane = MOMat.Lit(MOMat.Hex("#e0702b"), 0.4f, 0.3f);
            for (int i = 0; i < 3; i++)
            {
                float z = -40f + i * 40f;
                MOFactory.Box(port, new Vector3(30f, 18f, z - 6f), new Vector3(1.6f, 34f, 1.6f), crane, "Leg");
                MOFactory.Box(port, new Vector3(30f, 18f, z + 6f), new Vector3(1.6f, 34f, 1.6f), crane, "Leg");
                MOFactory.Box(port, new Vector3(40f, 35f, z), new Vector3(60f, 2.4f, 2.4f), crane, "Boom");
            }
            var colours = new[] { "#c0392b", "#2e86c1", "#e5e8e8", "#28b463", "#f1c40f" };
            var crnd = new System.Random(7);
            for (int x = 0; x < 4; x++)
                for (int z = 0; z < 10; z++)
                {
                    int stack = 1 + crnd.Next(3);
                    for (int y = 0; y < stack; y++)
                        MOFactory.Box(port, new Vector3(-24f + x * 7f, 2.8f + y * 2.6f, -55f + z * 12.5f), new Vector3(2.5f, 2.6f, 12f), MOMat.Lit(MOMat.Hex(colours[crnd.Next(colours.Length)]), 0.3f), "Container");
                }
            var hull = MOMat.Lit(MOMat.Hex("#273a52"), 0.5f, 0.3f);
            MOFactory.Box(port, new Vector3(62f, 2f, 0f), new Vector3(22f, 8f, 150f), hull, "Ship");
            MOFactory.Box(port, new Vector3(62f, 10f, -60f), new Vector3(18f, 10f, 14f), white, "Bridge");
            Tag(port, "c.port", 46f);
        }

        Transform Landmark(string name, Vector3 pos)
        {
            pos.y = Mathf.Max(0f, _app.Land.Ground(pos.x, pos.z));
            return MOFactory.Empty(name, transform, pos).transform;
        }

        void Tag(Transform landmark, string textId, float height)
        {
            MOFactory.Merge(landmark.gameObject);
            var go = MOFactory.Empty("Label", transform, landmark.localPosition + Vector3.up * (height + 10f));
            MOUI.Label(go.transform, Vector3.zero, U40Text.Ar(textId), 7f, Color.white, TextAnchor.MiddleCenter, MOFont.ArabicBold);
            MOUI.Label(go.transform, new Vector3(0f, -5.5f, 0f), U40Text.En(textId), 3f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Body);
            _labels.Add(go.transform);
        }

        void BuildStreets()
        {
            // avenue lights (warm, on at night) and autonomous shuttles running along the avenues
            var spots = new List<Vector3>();
            for (float z = 300f; z < 770f; z += 31f)
                foreach (float x in new[] { -217f, -93f, 93f, 217f })
                {
                    float g = _app.Land.Ground(x, z);
                    if (g >= -0.5f) spots.Add(new Vector3(x, g + 7f, z));
                }
            for (float x = -360f; x < 360f; x += 31f)
                foreach (float z in new[] { 372f, 496f, 620f, 744f })
                {
                    float g = _app.Land.Ground(x, z);
                    if (g >= -0.5f) spots.Add(new Vector3(x, g + 7f, z));
                }
            _lamps = U40Points.Create("Street lights", transform, spots.Count, _app.Rig.Cam, MOMat.Tex("glow"), 3035);
            for (int i = 0; i < spots.Count; i++)
            {
                _lamps.Pos[i] = spots[i];
                _lamps.Size[i] = 6f;
                _lamps.Col[i] = new Color32(255, 214, 150, 230);
            }
            _lamps.Live = false; // they do not move: rebuilt only when the camera turns (Dirty)
            _lamps.Opacity = 0f;

            var body = MOMat.Lit(MOMat.Hex("#f2f4f7"), 0.8f, 0.3f);
            var strip = MOMat.Flat(U40Cabin.Teal);
            for (int i = 0; i < 8; i++)
            {
                float x = i % 2 == 0 ? -93f : 93f;
                var pod = MOFactory.Empty("Shuttle", transform, Vector3.zero).transform;
                if (U40Assets.Spawn("shuttle", pod, Vector3.zero, 0f, 4.5f) == null)
                {
                    MOFactory.Node("Body", pod, new Vector3(0f, 1.3f, 0f), new Vector3(2.4f, 2.2f, 4.6f), MOMesh.Sphere(16, 8), body);
                    MOFactory.Box(pod, new Vector3(0f, 0.5f, 0f), new Vector3(2.5f, 0.12f, 4.2f), strip, "Strip");
                }
                pod.localScale = Vector3.one * 1.8f; // readable from 50 m up
                _shuttles.Add(pod);
                _shuttleA.Add(new Vector3(x + (i % 4 < 2 ? -3f : 3f), 0f, 300f));
                _shuttleB.Add(new Vector3(x + (i % 4 < 2 ? -3f : 3f), 0f, 760f));
            }
        }

        void BuildData()
        {
            var hub = GovCentre + Vector3.up * 52f;
            var colour = new Color(0.35f, 0.95f, 1f);
            foreach (var target in new[] { Hospital + Vector3.up * 34f, Homes + Vector3.up * 10f, Port + Vector3.up * 36f, U40Layout.CampusCentre + new Vector3(-46f, 76f, 0f), new Vector3(-260f, 40f, 380f), new Vector3(260f, 30f, 640f) })
            {
                var arc = new Arc { A = hub, B = target, C = (hub + target) * 0.5f + Vector3.up * (40f + Vector3.Distance(hub, target) * 0.25f), Speed = 0.22f, Phase = Random.value, Color = colour };
                _arcs.Add(arc);
                var line = MOFactory.Line(transform, new Color(0.35f, 0.95f, 1f, 0.35f), 0.7f, false, 3030);
                line.positionCount = 24;
                for (int i = 0; i < 24; i++) line.SetPosition(i, Bez(arc, i / 23f));
            }
            int perArc = 10;
            _pulses = U40Points.Create("Data pulses", transform, _arcs.Count * perArc, _app.Rig.Cam, MOMat.Tex("glow"), 3052);
            _pulses.gameObject.SetActive(false);

            // the "service in a minute" packet: from a home to the government centre and back, with a trail
            _packet = MOFactory.Ball(transform, Homes, 5f, MOMat.Glow(new Color(1f, 0.85f, 0.35f, 1f), MOMat.Tex("glow"), 3054), "Service packet").transform;
            _packetTrail = MOFactory.Line(transform, new Color(1f, 0.85f, 0.35f, 0.8f), 1.2f, false, 3053);
            _packetTrail.positionCount = 0;
            _packet.gameObject.SetActive(false);
        }

        static Vector3 Bez(Arc a, float t)
        {
            float k = 1f - t;
            return k * k * a.A + 2f * k * t * a.C + t * t * a.B;
        }

        // ------------------------------------------------------------------------------------------------- cues

        public void ResetState()
        {
            _streams = 0f;
            _packetStart = -1f;
            if (_pulses != null) _pulses.gameObject.SetActive(false);
            if (_packet != null) _packet.gameObject.SetActive(false);
            if (_packetTrail != null) _packetTrail.positionCount = 0;
            _trail.Clear();
        }

        /// <summary>The city's data starts to flow (fades in over two seconds).</summary>
        public void StartStreams()
        {
            _pulses.gameObject.SetActive(true);
            MOTween.Run(2f, k => _streams = k);
        }

        /// <summary>One request travels from a home to the digital government centre and comes back answered.</summary>
        public void SendService()
        {
            _packetStart = Time.time;
            _trail.Clear();
            _packet.gameObject.SetActive(true);
        }

        void Update()
        {
            if (_app == null) return;
            float time = Time.time;
            var cam = _app.Rig.Cam.transform.position;
            foreach (var l in _labels) MOFactory.FaceViewer(l, cam);

            float lamps = _app.Sky != null ? U40Build.Smooth(0.15f, 0.6f, _app.Sky.Current.Night) : 0f;
            if (Mathf.Abs(lamps - _lampsOn) > 0.01f) { _lamps.Opacity = lamps; _lampsOn = lamps; }
            _lamps.Dirty = lamps > 0f;

            for (int i = 0; i < _shuttles.Count; i++)
            {
                float u = Mathf.PingPong(time * 0.02f + i * 0.13f, 1f);
                bool back = Mathf.Repeat(time * 0.02f + i * 0.13f, 2f) > 1f;
                var a = _shuttleA[i]; var b = _shuttleB[i];
                var p = Vector3.Lerp(a, b, u);
                p.y = Mathf.Max(0f, _app.Land.Ground(p.x, p.z)) + 0.3f;
                _shuttles[i].localPosition = p;
                _shuttles[i].localRotation = Quaternion.Euler(0f, back ? 180f : 0f, 0f);
            }

            if (_pulses != null && _pulses.gameObject.activeSelf)
            {
                int per = _pulses.Count / Mathf.Max(1, _arcs.Count);
                for (int a = 0; a < _arcs.Count; a++)
                    for (int k = 0; k < per; k++)
                    {
                        int i = a * per + k;
                        float t = Mathf.Repeat(time * _arcs[a].Speed + _arcs[a].Phase + k / (float)per, 1f);
                        _pulses.Pos[i] = Bez(_arcs[a], t);
                        _pulses.Size[i] = 3.2f * _streams * Mathf.Sin(t * Mathf.PI);
                        _pulses.Col[i] = U40Build.C32(_arcs[a].Color, 0.9f);
                    }
            }

            if (_packetStart >= 0f)
            {
                // 0–4 s out, 4–5 s processed (flash), 5–9 s back; then it rests at the home
                float t = time - _packetStart;
                var go = new Arc { A = Homes + Vector3.up * 12f, B = GovCentre + Vector3.up * 52f };
                go.C = (go.A + go.B) * 0.5f + Vector3.up * 90f;
                Vector3 p;
                if (t < 4f) p = Bez(go, U40Build.Smooth(0f, 4f, t));
                else if (t < 5f) p = go.B;
                else p = Bez(go, 1f - U40Build.Smooth(5f, 9f, t));
                _packet.localPosition = p;
                float flash = t > 4f && t < 5f ? 1f + Mathf.Sin((t - 4f) * Mathf.PI) * 2.5f : 1f;
                _packet.localScale = Vector3.one * 5f * flash;
                if (t < 9f)
                {
                    _trail.Add(p);
                    if (_trail.Count > 40) _trail.RemoveAt(0);
                    _packetTrail.positionCount = _trail.Count;
                    _packetTrail.SetPositions(_trail.ToArray());
                }
                else
                {
                    _packetStart = -1f;
                    _packet.gameObject.SetActive(false);
                    _packetTrail.positionCount = 0;
                    _trail.Clear();
                }
            }
        }
    }
}

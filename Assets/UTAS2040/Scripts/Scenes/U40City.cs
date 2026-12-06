using System.Collections;
using System.Collections.Generic;
using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// Sultan Haitham City in 2040, as the club imagined it in its web game OMAN 2040, rebuilt under the sky rail:
    /// six districts on a street grid (courtyard homes with Omani merlons, a business centre, public services,
    /// innovation and mobility), sandstone landmark pavilions with gold lattice canopies, the plaza with its fountain
    /// of light, a wadi park and a green spine under the line. The digital government centre links them with arcs of
    /// light, and one bright packet shows a service done in a minute. Everything here is a student vision.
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
        U40OmaniKit _kit;
        readonly List<Arc> _arcs = new List<Arc>();
        readonly List<Transform> _labels = new List<Transform>();
        readonly List<Transform> _shuttles = new List<Transform>();
        readonly List<Vector3> _shuttleA = new List<Vector3>(), _shuttleB = new List<Vector3>();
        readonly List<Transform> _rings = new List<Transform>();
        U40Points _pulses;
        Transform _packet;
        LineRenderer _packetTrail;
        float _streams, _packetStart = -1f;
        U40Points _lamps;
        float _lampsOn = -1f;
        readonly List<Vector3> _trail = new List<Vector3>();
        System.Random _rnd;

        // landmarks (ground positions)
        public static readonly Vector3 Hospital = new Vector3(-195f, 0f, 520f);
        public static readonly Vector3 GovCentre = new Vector3(150f, 0f, 470f);
        public static readonly Vector3 Homes = new Vector3(-30f, 0f, 700f);
        public static readonly Vector3 Port = new Vector3(300f, 0f, 820f);
        public static readonly Vector3 Plaza = new Vector3(-80f, 0f, 520f);
        public static readonly Vector3 Visitor = new Vector3(-80f, 0f, 600f);
        public static readonly Vector3 Mall = new Vector3(-85f, 0f, 410f);
        public static readonly Vector3 Care = new Vector3(-195f, 0f, 420f);
        public static readonly Vector3 Mobility = new Vector3(140f, 0f, 380f);
        public static readonly Vector3 Innovation = new Vector3(150f, 0f, 580f);
        public static readonly Vector3 Green = new Vector3(135f, 0f, 690f);
        /// <summary>The data hub: a gold halo floating over the government centre.</summary>
        public static readonly Vector3 Hub = GovCentre + Vector3.up * 46f;

        /// <summary>Sites kept free of ordinary blocks: centre x, centre z, half width, half depth.</summary>
        static readonly Vector4[] Sites =
        {
            new Vector4(-80f, 520f, 44f, 44f),    // plaza
            new Vector4(-80f, 592f, 36f, 38f),    // visitor centre
            new Vector4(-190f, 527f, 30f, 50f),   // hospital
            new Vector4(-192f, 420f, 36f, 36f),   // care centre
            new Vector4(-85f, 400f, 38f, 32f),    // galleria
            new Vector4(140f, 470f, 38f, 38f),    // government services
            new Vector4(132f, 380f, 35f, 36f),    // mobility hub
            new Vector4(140f, 580f, 35f, 37f),    // innovation centre
            new Vector4(130f, 690f, 35f, 32f),    // sustainability pavilion
            new Vector4(-30f, 700f, 50f, 42f),    // smart villas
            new Vector4(U40Museum.Site.x, U40Museum.Site.z, U40Museum.HalfSize.x, U40Museum.HalfSize.y), // the museum
            new Vector4(300f, 820f, 42f, 76f),    // port
        };

        /// <summary>The wadi park crossing the city's southern edge (west to east).</summary>
        static readonly Vector2[] Wadi =
        {
            new Vector2(-400f, 318f), new Vector2(-320f, 300f), new Vector2(-250f, 326f), new Vector2(-180f, 306f),
            new Vector2(-110f, 332f), new Vector2(-40f, 312f), new Vector2(30f, 336f), new Vector2(100f, 314f),
            new Vector2(170f, 338f), new Vector2(240f, 316f), new Vector2(320f, 334f), new Vector2(400f, 314f),
        };

        public float Progress { get; private set; }

        /// <summary>The shared architecture kit (the museum builds with it too).</summary>
        public U40OmaniKit Kit { get { return _kit; } }

        public IEnumerator Build(U40App app)
        {
            _app = app;
            _rnd = new System.Random(1970);
            _kit = new U40OmaniKit(app.LowEnd);

            BuildGround();
            Progress = 0.1f;
            yield return null;

            // ordinary blocks, in four bands so each can be culled on its own
            int count = 0;
            for (int band = 0; band < 4; band++)
            {
                var b = _kit.NewBatch();
                for (float bz = 310f + band * 124f; bz < Mathf.Min(770f, 310f + (band + 1) * 124f); bz += 62f)
                    for (float bx = -372f; bx < 372f; bx += 62f) count += Lot(b, bx, bz);
                b.Emit(MOFactory.Empty("Blocks " + band, transform, Vector3.zero).transform, "Blocks");
                Progress = 0.1f + 0.4f * (band + 1) / 4f;
                yield return null;
            }
            Debug.Log("[UTAS2040] Sultan Haitham City: " + count + " buildings.");

            BuildLandmarks();
            Progress = 0.75f;
            yield return null;
            BuildParks();
            Progress = 0.85f;
            yield return null;
            BuildPort();
            BuildStreets();
            BuildData();
            Progress = 1f;
        }

        // ---------------------------------------------------------------------------------------- planning rules

        static bool InSite(float x, float z, float hw, float hd)
        {
            foreach (var s in Sites)
                if (Mathf.Abs(x - s.x) < s.z + hw && Mathf.Abs(z - s.y) < s.w + hd) return true;
            return false;
        }

        static float WadiDistance(float x, float z)
        {
            float best = 1e9f;
            for (int i = 0; i < Wadi.Length - 1; i++)
            {
                var a = Wadi[i]; var d = Wadi[i + 1] - a;
                float t = Mathf.Clamp01(((x - a.x) * d.x + (z - a.y) * d.y) / d.sqrMagnitude);
                float dx = x - a.x - d.x * t, dz = z - a.y - d.y * t;
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz));
            }
            return best;
        }

        /// <summary>Can a building of this footprint stand here? Returns its height limit (≤ 0: no).</summary>
        float Allowed(float x, float z, float w, float d, out float ground)
        {
            ground = _app.Land.Ground(x, z);
            if (ground < -0.5f) return 0f;                                  // the sea
            float half = Mathf.Max(w, d) * 0.5f;
            if (InSite(x, z, w * 0.5f, d * 0.5f)) return 0f;
            if (WadiDistance(x, z) - half < 18f) return 0f;
            float lineH;
            float dist = _app.Route.Nearest(new Vector3(x, 0f, z), out lineH, 6f) - half;
            if (dist < 24f) return 0f;                                      // the green spine under the line
            if (dist < 45f) return lineH - 14f - ground;                    // never into the line
            return 999f;
        }

        /// <summary>One 50 × 50 m lot. Returns how many buildings it got.</summary>
        int Lot(U40Batch b, float bx, float bz)
        {
            var k = _kit;
            float g;
            int n = 0;
            bool west = bx < -150f, east = bx > 150f, business = !west && !east && bz < 480f;
            float centre = 1f - Mathf.Clamp01(new Vector2(bx - U40Layout.CityCentre.x, bz - U40Layout.CityCentre.z).magnitude / 420f);

            if (!business && !east)
            {
                // courtyard homes (web game: courtyardLot), sand walls and arched windows, merlons on the outer parapets
                float max = Allowed(bx, bz, 46f, 46f, out g);
                if (max >= 12f)
                {
                    var skin = west ? (_rnd.Next(2) == 0 ? k.Res : k.Res2) : (_rnd.Next(2) == 0 ? k.Gov : k.Res2);
                    float h = Mathf.Min(max, 3.5f * _rnd.Next(4, 7));
                    const float w = 46f, t = 13f;
                    b.Frame(new Vector3(0f, g, 0f));
                    b[k.Paving].Box(bx, 0f, bz, 50f, 0.1f, 50f);
                    k.Block(b, skin, bx, bz - w * 0.5f + t * 0.5f, w, t, h, 0f, _rnd, true, 1 | 4 | 8);
                    k.Block(b, skin, bx, bz + w * 0.5f - t * 0.5f, w, t, Mathf.Max(7f, h - (_rnd.Next(2) == 0 ? 3.5f : 0f)), 0f, _rnd, true, 2 | 4 | 8);
                    k.Block(b, skin, bx - w * 0.5f + t * 0.5f, bz, t, w - 2f * t, Mathf.Max(7f, h - 3.5f), 0f, _rnd, true, 4);
                    float ed = (w - 2f * t - 7f) * 0.5f;
                    for (int s = -1; s <= 1; s += 2)
                        k.Block(b, skin, bx + w * 0.5f - t * 0.5f, bz + s * (3.5f + ed * 0.5f), t, ed, Mathf.Max(7f, h - 3.5f), 0f, _rnd, true, 8);
                    b[k.Grass].Box(bx, 0f, bz, w - 2f * t, 0.2f, w - 2f * t);
                    k.Ghaf(b, bx - 3f, 0f, bz, 1.1f);
                    return 5;
                }
            }

            if (business)
            {
                // business centre (web game: fillOffices): a shopping podium and a glass tower with a lit crown
                float max = Allowed(bx, bz, 40f, 40f, out g);
                if (max >= 8f)
                {
                    b.Frame(new Vector3(0f, g, 0f));
                    b[k.Paving].Box(bx, 0f, bz, 50f, 0.1f, 50f);
                    float h = Mathf.Lerp(18f, 40f, (float)_rnd.NextDouble()) + centre * centre * U40Build.Range(_rnd, 20f, 90f);
                    h = Mathf.Min(h, max);
                    float podium = Mathf.Min(7f, h);
                    k.Block(b, k.Com, bx, bz, 40f, 40f, podium, 0f, _rnd, false);
                    n++;
                    if (h > 16f)
                    {
                        float tw = U40Build.Range(_rnd, 16f, 22f);
                        float tx = bx + U40Build.Range(_rnd, -6f, 6f), tz = bz + U40Build.Range(_rnd, -6f, 6f);
                        b[k.Innov].Box(tx, podium + 0.55f, tz, tw, h - podium, tw);
                        b[k.Accent(U40Cabin.Teal)].Box(tx, h + 0.55f, tz, tw + 0.6f, 0.8f, tw + 0.6f);
                        b[k.White].Box(tx, h + 1.35f, tz, tw * 0.45f, 3.5f, tw * 0.45f);
                        b[k.Trunk].Cyl(new Vector3(tx, h + 4.85f, tz), 0.15f, 0.1f, 8f, 6, false);
                        n++;
                    }
                }
                return n;
            }

            // public services and innovation (east), or what is left of a lot near a landmark: two or four buildings
            int parts = _rnd.Next(3) == 0 ? 4 : 2;
            var skins = east ? new[] { k.Health, k.Innov, k.Com } : new[] { k.Res2, k.Com, k.Gov };
            bool paved = false;
            for (int i = 0; i < parts; i++)
            {
                float ox = i % 2 == 0 ? -12.5f : 12.5f, oz = parts == 4 ? (i < 2 ? -12.5f : 12.5f) : 0f;
                float w = 21f * U40Build.Range(_rnd, 0.8f, 1f), d = (parts == 4 ? 21f : 44f) * U40Build.Range(_rnd, 0.8f, 1f);
                float x = bx + ox, z = bz + oz;
                float max = Allowed(x, z, w, d, out g);
                if (max < 8f) continue;
                float h = Mathf.Min(max, U40Build.Range(_rnd, 10f, 26f) + centre * 12f);
                b.Frame(new Vector3(0f, g, 0f));
                if (!paved) { b[k.Paving].Box(bx, 0f, bz, 50f, 0.1f, 50f); paved = true; }
                k.Block(b, skins[_rnd.Next(skins.Length)], x, z, w, d, h, 0f, _rnd, !east);
                n++;
            }
            return n;
        }

        // ---------------------------------------------------------------------------------------- ground

        void BuildGround()
        {
            var k = _kit;
            var b = k.NewBatch();
            bool hi = !_app.LowEnd;
            // the street grid: 9 m of asphalt between 1.6 m pavements, a centre line, cut where a landmark site sits
            for (int i = 0; i < 12; i++)
            {
                float x = -341f + i * 62f;
                for (int j = 0; j < 8; j++)
                {
                    float z = 310f + j * 62f;
                    if (_app.Land.Ground(x, z) < -0.3f || InSite(x, z, 4f, 20f)) continue;
                    b[k.Asphalt].Box(x, 0.02f, z, 9f, 0.06f, 62f);
                    for (int s = -1; s <= 1; s += 2) b[k.Sidewalk].Box(x + s * 5.3f, 0.02f, z, 1.6f, 0.12f, 62f);
                    if (hi) b[k.Paint].Box(x, 0.02f, z, 0.25f, 0.08f, 54f);
                }
            }
            for (int j = 0; j < 9; j++)
            {
                float z = 279f + j * 62f;
                for (int i = 0; i < 13; i++)
                {
                    float x = -372f + i * 62f;
                    if (_app.Land.Ground(x, z) < -0.3f || InSite(x, z, 20f, 4f)) continue;
                    b[k.Asphalt].Box(x, 0.03f, z, 62f, 0.06f, 9f);
                    for (int s = -1; s <= 1; s += 2) b[k.Sidewalk].Box(x, 0.03f, z + s * 5.3f, 62f, 0.12f, 1.6f);
                    if (hi) b[k.Paint].Box(x, 0.03f, z, 54f, 0.08f, 0.25f);
                }
            }
            b.Emit(MOFactory.Empty("Streets", transform, Vector3.zero).transform, "Streets");
        }

        void BuildParks()
        {
            var k = _kit;
            var b = k.NewBatch();
            bool low = _app.LowEnd;

            // the green spine under the line: a lawn 40 m wide with a promenade and palms
            var pts = _app.Route.Samples(8f);
            Vector3 prevL = Vector3.zero, prevR = Vector3.zero, prevP0 = Vector3.zero, prevP1 = Vector3.zero;
            bool has = false;
            int palm = 0;
            for (int i = 0; i < pts.Count; i++)
            {
                var p = pts[i];
                if (p.z < 270f || p.z > 785f) { has = false; continue; }
                var next = pts[Mathf.Min(pts.Count - 1, i + 1)] - pts[Mathf.Max(0, i - 1)];
                next.y = 0f;
                var side = new Vector3(next.z, 0f, -next.x).normalized; // to the right
                float g = Mathf.Max(0f, _app.Land.Ground(p.x, p.z));
                var c = new Vector3(p.x, g + 0.16f, p.z);
                Vector3 L = c - side * 20f, R = c + side * 20f, P0 = c - side * 3f + Vector3.up * 0.04f, P1 = c + side * 3f + Vector3.up * 0.04f;
                if (has)
                {
                    b[k.Grass].Quad(prevL, L, R, prevR);
                    b[k.Paving].Quad(prevP0, P0, P1, prevP1);
                }
                if (palm++ % (low ? 4 : 2) == 0)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var q = c + side * (s * 14f);
                        k.Palm(b, q.x, g, q.z, 1f);
                    }
                prevL = L; prevR = R; prevP0 = P0; prevP1 = P1; has = true;
            }

            // the wadi park: lawns along a dry gravel bed with ghaf trees, footbridges where streets cross
            for (int i = 0; i < Wadi.Length - 1; i++)
            {
                var a = Wadi[i]; var e = Wadi[i + 1];
                var dir = (e - a).normalized;
                var side = new Vector2(dir.y, -dir.x);
                Vector3 A = new Vector3(a.x, 0.14f, a.y), E = new Vector3(e.x, 0.14f, e.y), S = new Vector3(side.x, 0f, side.y);
                // overlap the ends so the bends close
                var ext = new Vector3(dir.x, 0f, dir.y) * 4f;
                b[k.Grass].Quad(A - ext - S * 16f, E + ext - S * 16f, E + ext + S * 16f, A - ext + S * 16f);
                var up = Vector3.up * 0.04f;
                b[k.Gravel].Quad(A - ext - S * 4.5f + up, E + ext - S * 4.5f + up, E + ext + S * 4.5f + up, A - ext + S * 4.5f + up);
                float len = (e - a).magnitude;
                for (float d = 6f; d < len; d += low ? 22f : 13f)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var q = a + dir * d + side * (s * (10f + (float)_rnd.NextDouble() * 3f));
                        k.Ghaf(b, q.x, 0f, q.y, U40Build.Range(_rnd, 0.9f, 1.25f));
                    }
                // footbridges over the bed where the north–south streets cross
                for (int j = 0; j < 12; j++)
                {
                    float x = -341f + j * 62f;
                    if ((x - a.x) * (x - e.x) > 0f) continue;
                    float z = Mathf.Lerp(a.y, e.y, (x - a.x) / (e.x - a.x));
                    b[k.Paving].Box(x, 0.2f, z, 11f, 0.6f, 16f);
                    for (int s = -1; s <= 1; s += 2) b[k.Sand].Box(x + s * 5.3f, 0.8f, z, 0.4f, 0.9f, 16f);
                }
            }

            // street trees: ghaf along the north–south streets, palms along the east–west avenues
            float step = low ? 30f : 16f;
            for (int i = 0; i < 12; i++)
            {
                float x = -341f + i * 62f;
                for (float z = 290f; z < 770f; z += step)
                    for (int s = -1; s <= 1; s += 2) StreetTree(b, x + s * 7.6f, z, false);
            }
            for (int j = 1; j < 9; j++)
            {
                float z = 279f + j * 62f;
                for (float x = -395f; x < 395f; x += step)
                    for (int s = -1; s <= 1; s += 2) StreetTree(b, x, z + s * 7.6f, true);
            }
            b.Emit(MOFactory.Empty("Parks", transform, Vector3.zero).transform, "Parks");
        }

        void StreetTree(U40Batch b, float x, float z, bool palm)
        {
            float g = _app.Land.Ground(x, z);
            if (g < -0.2f || InSite(x, z, 2f, 2f) || WadiDistance(x, z) < 18f) return;
            float lineH;
            if (_app.Route.Nearest(new Vector3(x, 0f, z), out lineH, 8f) < 22f) return;
            if (palm) _kit.Palm(b, x, g, z, 0.95f); else _kit.Ghaf(b, x, g, z, 0.95f);
        }

        // ----------------------------------------------------------------------------------------- landmarks

        void BuildLandmarks()
        {
            var k = _kit;
            var labels = MOFactory.Empty("Signs", transform, Vector3.zero).transform;

            // west: the plaza and the visitor centre, the galleria, the hospital and the care centre
            var west = k.NewBatch();
            k.Plaza(west, Ground(Plaza), 2.4f);
            BuildRings(Ground(Plaza), 2.4f);
            k.Pavilion(west, labels, Ground(Visitor), 0f, 1.6f, 1.5f, new U40OmaniKit.PavOpts { Id = "c.visitor" });
            k.Galleria(west, labels, Ground(Mall), 0f, 1.35f);
            k.Hospital(west, labels, Ground(Hospital), -90f, 1.35f);
            k.Pavilion(west, labels, Ground(Care), -90f, 1.5f, 1.45f, new U40OmaniKit.PavOpts { Id = "c.care", Cw = 16f, Ww = 14f, H = 10f, Hw = 6.5f, Accent = MOMat.Hex("#2f9f97") });
            west.Emit(MOFactory.Empty("Landmarks west", transform, Vector3.zero).transform, "Landmarks");

            // east: government services with the data hub, mobility, innovation, sustainability
            var east = k.NewBatch();
            k.Pavilion(east, labels, Ground(GovCentre), 90f, 1.5f, 1.5f, new U40OmaniKit.PavOpts { Id = "c.gov", Cw = 18f, Ww = 14f, H = 12.5f, Hw = 7.5f, Accent = MOMat.Hex("#2b4d8c"), Flags = true });
            k.Pavilion(east, labels, Ground(Mobility), 90f, 1.45f, 1.45f, new U40OmaniKit.PavOpts { Id = "c.mobility", Cw = 16f, Ww = 14f, Accent = MOMat.Hex("#4fd9e3"), SolarRoof = true });
            k.Pavilion(east, labels, Ground(Innovation), 90f, 1.45f, 1.45f, new U40OmaniKit.PavOpts { Id = "c.innov", Cw = 18f, Ww = 14f, D = 20f, Accent = MOMat.Hex("#4fd9e3") });
            k.Pavilion(east, labels, Ground(Green), 90f, 1.45f, 1.45f, new U40OmaniKit.PavOpts { Id = "c.green", Cw = 14f, Ww = 13f, D = 17f, H = 10f, Hw = 6.5f, Accent = MOMat.Hex("#6aa84f"), GreenRoof = true, SolarCanopy = true });
            // the hub: a gold halo over the government centre and a beam of light up to it
            var halo = U40Build.Emissive(MOMat.Hex("#2b230b"), null, null, U40Cabin.Gold, 0.4f, 0f, 1f, 2.4f);
            east.Frame(Vector3.zero);
            east[halo].Torus(Hub, 15f, 0.9f, 64, 8);
            east[halo].Torus(Hub - Vector3.up * 1.6f, 11f, 0.45f, 48, 6);
            east.Emit(MOFactory.Empty("Landmarks east", transform, Vector3.zero).transform, "Landmarks");
            var beam = MOFactory.Quad(transform, Hub - Vector3.up * 12f, new Vector2(2.4f, 22f), MOMat.Glow(new Color(1f, 0.82f, 0.4f, 0.55f), U40Build.Gradient("hub beam", new Color(1f, 1f, 1f, 0.9f), new Color(1f, 1f, 1f, 0f)), 3031), "~Hub beam");
            beam.AddComponent<U40FaceCamera>();

            // the smart villas (the citizen's home of the service story)
            var villas = k.NewBatch();
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 5; c++)
                    k.SmartVilla(villas, Homes.x - 36f + c * 18f, Homes.z - 27f + r * 18f, (r + c) % 2 == 0 ? 0f : 180f, _rnd);
            villas.Emit(MOFactory.Empty("Smart villas", transform, Vector3.zero).transform, "Villas");

            // floating names over the main landmarks (they turn to the cabin)
            Tag(new Vector3(-60f, 0f, 330f), "c.city", 34f, 9f);
            Tag(Visitor, "c.visitor", 34f, 6f);
            Tag(Mall, "c.mall", 36f, 6f);
            Tag(Hospital, "c.hospital", 46f, 6f);
            Tag(GovCentre, "c.gov", 58f, 6f);
            Tag(Innovation, "c.innov", 32f, 5f);
            Tag(Homes, "c.home", 22f, 5f);
        }

        Vector3 Ground(Vector3 p)
        {
            p.y = Mathf.Max(0f, _app.Land.Ground(p.x, p.z));
            return p;
        }

        /// <summary>The fountain's three rings of light around the white column; they sway as they turn.</summary>
        void BuildRings(Vector3 centre, float k)
        {
            var root = MOFactory.Empty("~Fountain rings", transform, centre).transform;
            var heights = new[] { 4f, 7f, 10f };
            var radii = new[] { 1.6f, 1.25f, 0.9f };
            for (int i = 0; i < 3; i++)
            {
                var m = new U40Mesh();
                m.Torus(Vector3.zero, radii[i] * k, 0.09f * k, 48, 8);
                var go = MOFactory.Node("~Ring", root, Vector3.up * heights[i] * k, Vector3.one, m.ToMesh("ring"), _kit.Ring);
                _rings.Add(go.transform);
            }
        }

        void Tag(Vector3 at, string textId, float height, float size)
        {
            var go = MOFactory.Empty("Label", transform, Ground(at) + Vector3.up * (height + 10f));
            MOUI.Label(go.transform, Vector3.zero, U40Text.Ar(textId), size, Color.white, TextAnchor.MiddleCenter, MOFont.ArabicBold);
            MOUI.Label(go.transform, new Vector3(0f, -size * 0.8f, 0f), U40Text.En(textId), size * 0.42f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Body);
            _labels.Add(go.transform);
        }

        void BuildPort()
        {
            // the port on the water: a quay, cranes, stacks of containers and a ship
            var port = MOFactory.Empty("Port", transform, Ground(Port)).transform;
            var white = MOMat.Lit(MOMat.Hex("#f3f4f6"), 0.5f, 0.1f);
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
            MOFactory.Merge(port.gameObject);
            Tag(Port, "c.port", 46f, 6f);
        }

        void BuildStreets()
        {
            // avenue lights (warm, on at night) and autonomous shuttles running along the avenues
            var spots = new List<Vector3>();
            for (float z = 300f; z < 770f; z += 31f)
                foreach (float x in new[] { -217f, -93f, 93f, 217f })
                {
                    float g = _app.Land.Ground(x, z);
                    if (g >= -0.5f && !InSite(x, z, 2f, 2f)) spots.Add(new Vector3(x + 5.3f, g + 7f, z));
                }
            for (float x = -360f; x < 360f; x += 31f)
                foreach (float z in new[] { 403f, 527f, 651f })
                {
                    float g = _app.Land.Ground(x, z);
                    if (g >= -0.5f && !InSite(x, z, 2f, 2f)) spots.Add(new Vector3(x, g + 7f, z + 5.3f));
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
                _shuttleA.Add(new Vector3(x + (i % 4 < 2 ? -2.2f : 2.2f), 0f, 300f));
                _shuttleB.Add(new Vector3(x + (i % 4 < 2 ? -2.2f : 2.2f), 0f, 760f));
            }
        }

        void BuildData()
        {
            var colour = new Color(0.35f, 0.95f, 1f);
            var targets = new[]
            {
                Hospital + Vector3.up * 36f, Homes + Vector3.up * 12f, Port + Vector3.up * 36f, new Vector3(-44f, 78f, 228f),
                Visitor + Vector3.up * 24f, Innovation + Vector3.up * 22f, U40Museum.Apex, Care + Vector3.up * 18f,
            };
            foreach (var target in targets)
            {
                var arc = new Arc { A = Hub, B = target, C = (Hub + target) * 0.5f + Vector3.up * (40f + Vector3.Distance(Hub, target) * 0.25f), Speed = 0.22f, Phase = Random.value, Color = colour };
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

            for (int i = 0; i < _rings.Count; i++)
                _rings[i].localRotation = Quaternion.Euler(Mathf.Sin(time * 0.6f + i) * 8.6f, time * 17f * (i % 2 == 0 ? 1f : -1f), 0f);

            float lamps = _app.Sky != null ? U40Build.Smooth(0.15f, 0.6f, _app.Sky.Current.Night) : 0f;
            if (Mathf.Abs(lamps - _lampsOn) > 0.01f) { _lamps.Opacity = lamps; _lampsOn = lamps; }
            _lamps.Dirty = lamps > 0f;

            for (int i = 0; i < _shuttles.Count; i++)
            {
                float u = Mathf.PingPong(time * 0.02f + i * 0.13f, 1f);
                bool back = Mathf.Repeat(time * 0.02f + i * 0.13f, 2f) > 1f;
                var p = Vector3.Lerp(_shuttleA[i], _shuttleB[i], u);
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
                var go = new Arc { A = Homes + Vector3.up * 12f, B = Hub };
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

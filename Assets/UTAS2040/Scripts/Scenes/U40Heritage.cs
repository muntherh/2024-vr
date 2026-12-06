using System.Collections;
using System.Collections.Generic;
using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// The past and recent years at the start of the ride. An old village of mud-brick houses around the valley
    /// station, palms watered by a falaj, a fort on its hill (a great round tower inspired by Nizwa, a walled fort with
    /// round and square towers inspired by Jabreen) and watchtowers on the ridges; then, for recent years, a mosque
    /// inspired by the Sultan Qaboos Grand Mosque (the Oman Across Ages Museum stands across the line). These are
    /// artistic impressions and are labelled "inspired by", not surveyed replicas.
    /// </summary>
    public class U40Heritage : MonoBehaviour
    {
        public static readonly Vector3 Mosque = new Vector3(-135f, 0f, -240f);
        static readonly Vector2[] Falaj =
        {
            new Vector2(-92f, -446f), new Vector2(-62f, -468f), new Vector2(-30f, -486f), new Vector2(5f, -497f),
            new Vector2(40f, -506f), new Vector2(72f, -514f), new Vector2(100f, -521f),
        };
        static readonly Vector2[] Towers = { new Vector2(-292f, -505f), new Vector2(-352f, -430f), new Vector2(-268f, -398f), new Vector2(236f, -612f), new Vector2(205f, -560f) };

        U40App _app;
        U40OmaniKit _kit;
        Material _adobe, _adobeL, _orchard;
        System.Random _rnd;
        readonly List<Transform> _labels = new List<Transform>();

        public float Progress { get; private set; }

        float G(float x, float z) { return Mathf.Max(0f, _app.Land.Ground(x, z)); }

        public IEnumerator Build(U40App app)
        {
            _app = app;
            _kit = app.City != null && app.City.Kit != null ? app.City.Kit : new U40OmaniKit(app.LowEnd);
            _rnd = new System.Random(1650);
            var mud = U40OmaniKit.Sandstone(21, MOMat.Hex("#c99f70"));
            _adobe = MOMat.Lit(Color.white, 0.06f, 0f, mud);
            _adobe.name = "Adobe";
            _adobeL = MOMat.Lit(MOMat.Hex("#e6cfae"), 0.06f, 0f, mud);
            _adobeL.name = "Adobe light";
            _orchard = MOMat.Lit(MOMat.Hex("#566f37"), 0.05f);
            _orchard.name = "Orchard";

            BuildFort();
            Progress = 0.3f;
            yield return null;
            BuildVillage();
            Progress = 0.6f;
            yield return null;
            BuildOasis();
            Progress = 0.8f;
            yield return null;
            BuildMosque();

            Label(new Vector3(U40Layout.FortHill.x, G(U40Layout.FortHill.x, U40Layout.FortHill.z) + 36f, U40Layout.FortHill.z), "h.fort", 7f);
            Label(new Vector3(-40f, 24f, -610f), "h.village", 5.5f);
            Label(new Vector3(Mosque.x, 52f, Mosque.z), "r.mosque", 5.5f);
            Progress = 1f;
        }

        U40Batch NewBatch()
        {
            var b = _kit.NewBatch();
            b.SetTile(_adobe, new Vector2(4.8f, 4.8f));
            b.SetTile(_adobeL, new Vector2(4.8f, 4.8f));
            return b;
        }

        void Label(Vector3 at, string id, float size)
        {
            var go = MOFactory.Empty("Label", transform, at);
            MOUI.Label(go.transform, Vector3.zero, U40Text.Ar(id), size, Color.white, TextAnchor.MiddleCenter, MOFont.ArabicBold);
            MOUI.Label(go.transform, new Vector3(0f, -size * 0.8f, 0f), U40Text.En(id), size * 0.42f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Body);
            _labels.Add(go.transform);
        }

        void Update()
        {
            if (_app == null) return;
            var cam = _app.Rig.Cam.transform.position;
            foreach (var l in _labels) MOFactory.FaceViewer(l, cam);
        }

        // ------------------------------------------------------------------------------------------------ the fort

        void RoundTower(U40Batch b, float x, float z, float r0, float r1, float h, int merlons)
        {
            b[_adobe].Cyl(new Vector3(x, 0f, z), r0, r1, h, Mathf.Max(14, merlons), true);
            b[_adobeL].Torus(new Vector3(x, h - 0.4f, z), r1 + 0.1f, 0.35f, Mathf.Max(16, merlons), 4);
            // merlons and slots are drawn around the tower's own centre
            var m = b[_adobeL];
            for (int i = 0; i < merlons; i++)
            {
                float a = i * 360f / merlons, rad = a * Mathf.Deg2Rad, r = r1 - 0.3f;
                m.Box(x + Mathf.Sin(rad) * r, h, z + Mathf.Cos(rad) * r, 1.3f, 1.05f, 0.5f, a);
                if (!_kit.LowEnd) m.Box(x + Mathf.Sin(rad) * r, h + 1.05f, z + Mathf.Cos(rad) * r, 0.65f, 0.6f, 0.5f, a);
            }
            var d = b[_kit.Dark];
            for (int k = 0; k < 2; k++)
            {
                float y = h * (0.42f + 0.3f * k), r = Mathf.Lerp(r0, r1, y / h) + 0.04f;
                int n = Mathf.Max(6, Mathf.RoundToInt(r * 1.1f));
                for (int i = 0; i < n; i++)
                {
                    float a = (k * 0.5f + i) * 360f / n, rad = a * Mathf.Deg2Rad;
                    d.Box(x + Mathf.Sin(rad) * r, y, z + Mathf.Cos(rad) * r, 0.45f, 1.3f, 0.25f, a);
                }
            }
        }

        void BuildFort()
        {
            var hill = U40Layout.FortHill;
            float g = G(hill.x, hill.z);
            var b = NewBatch();
            b.Frame(new Vector3(hill.x, g, hill.z), 0f);
            var a = b[_adobe];
            var l = b[_adobeL];
            const float hx = 22f, hz = 17f, wh = 10f;

            // the walls: a battered base under a thinner wall, merlons along the top
            foreach (var s in new[] { -1f, 1f })
            {
                a.Box(0f, -1.5f, s * hz, hx * 2f, 4.5f, 2.8f);
                a.Box(0f, 0f, s * hz, hx * 2f, wh, 1.8f);
                if (s < 0f) a.Box(-hx, -1.5f, 0f, 2.8f, 4.5f, hz * 2f);
                else foreach (var q in new[] { -1f, 1f }) a.Box(hx, -1.5f, q * 10.5f, 2.8f, 4.5f, 13f);
                if (s < 0f) a.Box(-hx, 0f, 0f, 1.8f, wh, hz * 2f);
                l.Box(0f, wh, s * hz, hx * 2f + 0.2f, 0.35f, 2f);
                l.Box(s * hx, wh, 0f, 2f, 0.35f, hz * 2f + 0.2f);
                _kit.Crenels(l, -hx, s * (hz + 0.7f), hx, s * (hz + 0.7f), wh + 0.35f, 1.6f);
                _kit.Crenels(l, s * (hx + 0.7f), -hz, s * (hx + 0.7f), hz, wh + 0.35f, 1.6f);
            }
            // the east wall with the gate, facing the line
            a.Box(hx, 0f, -10.5f, 1.8f, wh, 13f);
            a.Box(hx, 0f, 10.5f, 1.8f, wh, 13f);
            a.Box(hx + 0.6f, 0f, 0f, 3f, wh + 2.5f, 8f);           // the gatehouse
            b[_kit.Wood].Box(hx + 2.15f, 0f, 0f, 0.2f, 4.6f, 3.2f);
            l.Box(hx + 2.15f, 4.6f, 0f, 0.25f, 0.8f, 4.2f);
            _kit.Crenels(l, hx + 2.2f, -4f, hx + 2.2f, 4f, wh + 2.5f, 1.6f);
            for (int i = 0; i < 4; i++) b[_kit.Wood].Rod(new Vector3(hx + 2f, wh - 0.6f, -3f + i * 2f), new Vector3(hx + 3.2f, wh - 0.8f, -3f + i * 2f), 0.22f); // water spouts

            // corner towers: round on one diagonal, square on the other (as at Jabreen)
            RoundTower(b, hx, hz, 5.2f, 4.4f, 15f, 14);
            RoundTower(b, -hx, -hz, 5.2f, 4.4f, 15f, 14);
            foreach (var p in new[] { new Vector2(hx, -hz), new Vector2(-hx, hz) })
            {
                a.Box(p.x, -1.5f, p.y, 8.4f, 18.5f, 8.4f);
                l.Box(p.x, 17f, p.y, 8.8f, 0.35f, 8.8f);
                _kit.Crenels(l, p.x - 4.4f, p.y - 4.4f, p.x + 4.4f, p.y - 4.4f, 17.35f, 1.5f);
                _kit.Crenels(l, p.x - 4.4f, p.y + 4.4f, p.x + 4.4f, p.y + 4.4f, 17.35f, 1.5f);
                _kit.Crenels(l, p.x - 4.4f, p.y - 4.4f, p.x - 4.4f, p.y + 4.4f, 17.35f, 1.5f);
                _kit.Crenels(l, p.x + 4.4f, p.y - 4.4f, p.x + 4.4f, p.y + 4.4f, 17.35f, 1.5f);
                for (int k = 0; k < 2; k++) b[_kit.Dark].Box(p.x + (p.x > 0f ? 4.25f : -4.25f), 8f + k * 5f, p.y, 0.25f, 1.3f, 0.45f);
            }

            // the great round tower (as at Nizwa) and the keep with its windows
            RoundTower(b, -7f, 2f, 12f, 10.8f, 24f, 30);
            a.Box(12f, 0f, -5f, 12f, 12f, 12f);
            l.Box(12f, 12f, -5f, 12.4f, 0.4f, 12.4f);
            _kit.Crenels(l, 6f, -11.2f, 18f, -11.2f, 12.4f, 1.3f);
            _kit.Crenels(l, 18.2f, -11f, 18.2f, 1f, 12.4f, 1.3f);
            for (int i = 0; i < 3; i++)
            {
                b[_kit.Dark].Box(8.5f + i * 3.5f, 4f, -11.06f, 0.9f, 1.4f, 0.12f);
                b[i == 1 ? _kit.Slot : _kit.Dark].Box(8.5f + i * 3.5f, 8f, -11.06f, 0.9f, 1.4f, 0.12f);
            }
            b[_kit.Slot].Box(hx + 2.3f, 5.6f, 0f, 0.15f, 0.25f, 3.6f); // a warm lamp over the gate

            // a path down the hill toward the village
            var path = b[_kit.Gravel];
            for (int i = 0; i < 8; i++)
            {
                float t0 = i / 8f, t1 = (i + 1) / 8f;
                Vector3 p0 = new Vector3(hx + 4f + t0 * 52f, 0f, Mathf.Sin(t0 * 5f) * 8f), p1 = new Vector3(hx + 4f + t1 * 52f, 0f, Mathf.Sin(t1 * 5f) * 8f);
                float y0 = G(hill.x + p0.x, hill.z + p0.z) - g + 0.15f, y1 = G(hill.x + p1.x, hill.z + p1.z) - g + 0.15f;
                p0.y = y0; p1.y = y1;
                var side = Vector3.Cross(Vector3.up, (p1 - p0).normalized) * 1.6f;
                path.Quad(p0 - side, p1 - side, p1 + side, p0 + side);
            }
            b.Frame(Vector3.zero, 0f);

            // watchtowers on the ridges
            foreach (var t in Towers)
            {
                float tg = G(t.x, t.y);
                b.Frame(new Vector3(t.x, tg - 0.5f, t.y), 0f);
                RoundTower(b, 0f, 0f, 3f, 2.4f, 10f, 10);
            }
            b.Frame(Vector3.zero, 0f);
            b.Emit(MOFactory.Empty("Fort", transform, Vector3.zero).transform, "Fort");
        }

        // ------------------------------------------------------------------------------------------------ village

        bool Free(float x, float z, float clear)
        {
            float h;
            if (_app.Route.Nearest(new Vector3(x, 0f, z), out h, 3f) < clear) return false;
            if (G(x, z) > 1.2f) return false;
            float ox = (x - U40Layout.Oasis.x) / 80f, oz = (z - U40Layout.Oasis.z) / 64f;
            if (ox * ox + oz * oz < 1f) return false;
            for (int i = 0; i < Falaj.Length - 1; i++)
                if (SegDist(new Vector2(x, z), Falaj[i], Falaj[i + 1]) < 5f) return false;
            return true;
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }

        void House(U40Batch b, float x, float z)
        {
            float w = U40Build.Range(_rnd, 7f, 11f), d = U40Build.Range(_rnd, 7f, 11f);
            int floors = _rnd.NextDouble() < 0.4 ? 2 : 1;
            float h = 3.6f * floors + 0.4f, yaw = (_rnd.Next(4) * 90f) + U40Build.Range(_rnd, -5f, 5f);
            b.Frame(new Vector3(x, G(x, z), z), yaw);
            b[_adobe].Box(0f, -0.3f, 0f, w, h + 0.3f, d);
            b[_adobeL].Box(0f, h, 0f, w + 0.25f, 0.55f, d + 0.25f);
            if (_rnd.NextDouble() < 0.45)
            {
                var m = b[_adobeL];
                _kit.Crenels(m, -w * 0.5f, -d * 0.5f, w * 0.5f, -d * 0.5f, h + 0.55f, 1.1f);
                if (!_kit.LowEnd) _kit.Crenels(m, -w * 0.5f, d * 0.5f, w * 0.5f, d * 0.5f, h + 0.55f, 1.1f);
            }
            b[_kit.Wood].Box(U40Build.Range(_rnd, -w * 0.25f, w * 0.25f), 0f, -d * 0.5f - 0.06f, 1.3f, 2.3f, 0.14f);
            for (int f = 0; f < floors; f++)
                for (int i = 0; i < 2; i++)
                {
                    bool lit = _rnd.NextDouble() < 0.4; // windows lit for the evening
                    b[lit ? _kit.Slot : _kit.Dark].Box((i == 0 ? -0.3f : 0.3f) * w, 1.5f + f * 3.6f, -d * 0.5f - 0.05f, 0.7f, 0.9f, 0.1f);
                    if (!_kit.LowEnd) b[_kit.Dark].Box(w * 0.5f + 0.05f, 1.5f + f * 3.6f, (i == 0 ? -0.25f : 0.25f) * d, 0.1f, 0.9f, 0.7f);
                }
            b[_kit.Wood].Rod(new Vector3(w * 0.2f, h - 0.2f, -d * 0.5f), new Vector3(w * 0.2f, h - 0.35f, -d * 0.5f - 1f), 0.2f);
        }

        void BuildVillage()
        {
            var b = NewBatch();
            int count = 0, cap = _kit.LowEnd ? 70 : 130;
            for (float z = -680f; z < -470f && count < cap; z += 13f)
                for (float x = -175f; x < 80f && count < cap; x += 13f)
                {
                    float px = x + U40Build.Range(_rnd, -2.5f, 2.5f), pz = z + U40Build.Range(_rnd, -2.5f, 2.5f);
                    float dw = Vector2.Distance(new Vector2(px, pz), new Vector2(U40Layout.Village.x, U40Layout.Village.z));
                    float de = Vector2.Distance(new Vector2(px, pz), new Vector2(42f, -628f));
                    bool inVillage = dw < 105f * (0.7f + 0.3f * (float)_rnd.NextDouble()) || de < 38f;
                    if (!inVillage || _rnd.NextDouble() < 0.12) continue;
                    if (Vector2.Distance(new Vector2(px, pz), new Vector2(0f, -560f)) < 26f) continue; // the station
                    if (!Free(px, pz, 16f)) continue;
                    House(b, px, pz);
                    count++;
                }

            // the village mosque: a small prayer hall and a short minaret
            {
                float x = -78f, z = -598f;
                b.Frame(new Vector3(x, G(x, z), z), 0f);
                b[_kit.Render].Box(0f, -0.3f, 0f, 12f, 6.3f, 11f);
                _kit.Crenels(b[_kit.Render], -6f, -5.5f, 6f, -5.5f, 6f, 1.1f);
                b[_kit.Render].Cyl(new Vector3(6.5f, 0f, -5f), 1.5f, 1.2f, 13f, 10, true);
                b[_kit.Render].Cyl(new Vector3(6.5f, 13f, -5f), 1.6f, 0.2f, 2.4f, 10, false);
                b[_kit.Slot].Box(6.5f, 10.5f, -6.25f, 0.5f, 0.9f, 0.1f);
                b[_kit.Wood].Box(0f, 0f, -5.56f, 1.6f, 2.6f, 0.14f);
            }
            b.Frame(Vector3.zero, 0f);
            b.Emit(MOFactory.Empty("Village", transform, Vector3.zero).transform, "Village");
        }

        // ------------------------------------------------------------------------------------------------ oasis

        void BuildOasis()
        {
            var b = NewBatch();
            var o = U40Layout.Oasis;
            b.Frame(new Vector3(o.x, G(o.x, o.z) + 0.06f, o.z), 0f, new Vector3(80f, 1f, 64f));
            b[_orchard].Disc(Vector3.zero, 1f, 40);
            b.Frame(Vector3.zero, 0f);
            int n = _kit.LowEnd ? 70 : 150, placed = 0;
            for (int tries = 0; tries < n * 4 && placed < n; tries++)
            {
                float a = (float)_rnd.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)_rnd.NextDouble()) * 0.95f;
                float x = o.x + Mathf.Cos(a) * r * 80f, z = o.z + Mathf.Sin(a) * r * 64f;
                float h;
                if (_app.Route.Nearest(new Vector3(x, 0f, z), out h, 3f) < 13f) continue;
                _kit.Palm(b, x, G(x, z), z, U40Build.Range(_rnd, 0.85f, 1.25f));
                placed++;
            }

            // the falaj: a narrow stone channel from the foot of the fort's hill to the palms
            for (int i = 0; i < Falaj.Length - 1; i++)
            {
                Vector2 p = Falaj[i], q = Falaj[i + 1], mid = (p + q) * 0.5f;
                float len = Vector2.Distance(p, q) + 0.6f, yaw = Mathf.Atan2(q.x - p.x, q.y - p.y) * Mathf.Rad2Deg;
                b.Frame(new Vector3(mid.x, G(mid.x, mid.y), mid.y), yaw);
                b[_kit.Water].Box(0f, 0.02f, 0f, 0.9f, 0.3f, len);
                foreach (var s in new[] { -1f, 1f }) b[_kit.SandD].Box(s * 0.7f, 0f, 0f, 0.5f, 0.5f, len);
            }
            b.Frame(Vector3.zero, 0f);
            b.Emit(MOFactory.Empty("Oasis", transform, Vector3.zero).transform, "Oasis");
        }

        // ------------------------------------------------------------------------------------------------ mosque

        void BuildMosque()
        {
            var b = NewBatch();
            var k = _kit;
            b.Frame(new Vector3(Mosque.x, G(Mosque.x, Mosque.z) + 0.6f, Mosque.z), 0f);
            var w = b[k.Render];
            b[k.Paving].Box(0f, -0.6f, 0f, 124f, 0.6f, 84f);

            // the prayer hall: white walls with tall arched windows and a gold band
            w.Box(-30f, 0f, 0f, 44f, 14f, 40f);
            b[k.Gold].Box(-30f, 13.2f, 0f, 44.4f, 0.5f, 40.4f);
            k.Crenels(w, -52f, -20f, -8f, -20f, 14f, 1f);
            k.Crenels(w, -52f, 20f, -8f, 20f, 14f, 1f);
            for (float x = -49f; x < -10f; x += 4f)
                foreach (var s in new[] { -1f, 1f })
                {
                    b[k.DarkGlass].Box(x, 3f, s * 20.06f, 1.6f, 6.4f, 0.12f);
                    b[k.DarkGlass].Box(x, 9.4f, s * 20.06f, 1f, 0.8f, 0.12f);
                }
            for (float z = -16f; z <= 16f; z += 4f) b[k.DarkGlass].Box(-7.94f, 3f, z, 0.12f, 6.4f, 1.6f);
            b[k.Slot].Box(-30f, 0.05f, -20.2f, 44f, 0.18f, 0.2f);

            // the dome on its drum, gold, with a finial
            w.Cyl(new Vector3(-30f, 14f, 0f), 12.5f, 12.5f, 5f, 32, true);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f, rad = a * Mathf.Deg2Rad;
                b[k.DarkGlass].Box(-30f + Mathf.Sin(rad) * 12.56f, 15.2f, Mathf.Cos(rad) * 12.56f, 1.2f, 2.6f, 0.1f, a);
            }
            b[k.Gold].Torus(new Vector3(-30f, 19f, 0f), 12.6f, 0.35f, 48, 6);
            b[k.Gold].Blob(new Vector3(-30f, 19f, 0f), new Vector3(12.5f, 13.5f, 12.5f), k.LowEnd ? 16 : 28, k.LowEnd ? 6 : 10, true);
            b[k.Gold].Cyl(new Vector3(-30f, 32.4f, 0f), 0.45f, 0.15f, 5f, 8, true);
            b[k.Gold].Blob(new Vector3(-30f, 34f, 0f), new Vector3(0.9f, 0.9f, 0.9f), 8, 4);

            // four slender minarets at the hall's corners
            foreach (var p in new[] { new Vector2(-52f, -20f), new Vector2(-52f, 20f), new Vector2(-8f, -20f), new Vector2(-8f, 20f) })
            {
                w.Cyl(new Vector3(p.x, 0f, p.y), 1.8f, 1.4f, 24f, 12, true);
                b[k.Gold].Torus(new Vector3(p.x, 18f, p.y), 1.9f, 0.3f, 16, 4);
                b[k.Gold].Blob(new Vector3(p.x, 24f, p.y), new Vector3(1.5f, 2.2f, 1.5f), 10, 4, true);
            }

            // the courtyard with arcades on two sides and a gate toward the line
            b[k.PlazaGold].Box(22f, 0f, 0f, 60f, 0.05f, 54f);
            b[k.Water].Box(22f, 0f, 0f, 40f, 0.22f, 2.6f);
            foreach (var s in new[] { -1f, 1f })
            {
                U40OmaniKit.Arcade(w, -8f, s > 0f ? 27f : -30f, 60f, 6.5f, 12, 1f, 3f);
                w.Box(22f, 6.5f, s * 28.5f, 60f, 0.8f, 3.6f);
                b[k.Gold].Box(22f, 7.3f, s * 30.2f, 60f, 0.25f, 0.2f);
                w.Box(52f, 0f, s * 17.5f, 2f, 7.3f, 25f);
                k.Palm(b, 6f + (s > 0f ? 0f : 5f), 0f, s * 18f, 0.95f);
                k.Palm(b, 28f + (s > 0f ? 0f : 5f), 0f, s * 18f, 0.95f);
            }
            w.Box(53f, 0f, 0f, 4f, 14f, 12f);
            b[k.DarkGlass].Box(55.06f, 0f, 0f, 0.12f, 9f, 5f);
            b[k.Gold].Box(55.08f, 9.4f, 0f, 0.14f, 0.4f, 6f);

            // the tall minaret at the courtyard's corner
            w.Box(58f, 0f, -34f, 7f, 14f, 7f);
            w.Cyl(new Vector3(58f, 14f, -34f), 2.9f, 2.3f, 40f, 16, false);
            b[k.Gold].Torus(new Vector3(58f, 34f, -34f), 3.4f, 0.5f, 24, 6);
            w.Disc(new Vector3(58f, 34.2f, -34f), 3.4f, 24);
            w.Cyl(new Vector3(58f, 54f, -34f), 2.4f, 2f, 7f, 14, true);
            b[k.Gold].Torus(new Vector3(58f, 54f, -34f), 3f, 0.45f, 24, 6);
            b[k.Gold].Blob(new Vector3(58f, 61f, -34f), new Vector3(2f, 3f, 2f), 12, 5, true);
            b[k.Gold].Cyl(new Vector3(58f, 63.8f, -34f), 0.3f, 0.1f, 3.4f, 8, true);
            b[k.Slot].Box(58f, 55f, -36.05f, 0.6f, 2f, 0.1f);

            b.Frame(Vector3.zero, 0f);
            b.Emit(MOFactory.Empty("Mosque", transform, Vector3.zero).transform, "Mosque");
        }
    }
}

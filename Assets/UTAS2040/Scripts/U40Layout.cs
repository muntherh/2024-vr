using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// Where everything is, in metres. The ride starts in an old village under a fort heading north (+Z), passes the mosque and the museum of recent years, then the campus as it is today, crosses the city, runs along
    /// the coast at sunset, then curves left up the mountains and ends at a summit station at night looking back over
    /// Muscat. Tune positions and timings here; every scene reads them.
    /// </summary>
    public static class U40Layout
    {
        /// <summary>The cabin floor along the sky rail (the rail is 3.4 m above).</summary>
        public static readonly Vector3[] Route =
        {
            new Vector3(0f, 6f, -560f),     // 0  valley station in the old village: the past
            new Vector3(0f, 9f, -530f),     // 1
            new Vector3(-6f, 26f, -470f),   // 2  climbing, the fort on its hill ahead-left
            new Vector3(-14f, 40f, -390f),  // 3  passing the fort (slow)
            new Vector3(-8f, 42f, -300f),   // 4  recent years: the mosque left, the museum right
            new Vector3(0f, 36f, -215f),    // 5
            new Vector3(0f, 24f, -130f),    // 6
            new Vector3(0f, 14f, -60f),     // 7  over the campus gate: today, 2026
            new Vector3(0f, 22f, 25f),      // 8  climbing over the boulevard
            new Vector3(0f, 34f, 95f),      // 9  the transformation (slow)
            new Vector3(0f, 40f, 175f),     // 10
            new Vector3(0f, 46f, 265f),     // 11 leaving the 2040 campus
            new Vector3(10f, 58f, 420f),    // 12 over Sultan Haitham City
            new Vector3(35f, 64f, 600f),    // 13
            new Vector3(70f, 72f, 760f),    // 14 city edge, the sea opens on the right
            new Vector3(60f, 92f, 910f),    // 15 solar farm on the left, wind farm at sea
            new Vector3(30f, 112f, 1060f),  // 16 green hydrogen on the coast, the portal ahead-right
            new Vector3(-60f, 132f, 1200f), // 17 curving left into the mountains
            new Vector3(-180f, 150f, 1260f),// 18
            new Vector3(-320f, 162f, 1290f),// 19
            new Vector3(-450f, 170f, 1240f),// 20
            new Vector3(-535f, 175f, 1160f),// 21
            new Vector3(-578f, 177f, 1075f),// 22
            new Vector3(-565f, 178f, 1000f),// 23 summit station, facing back toward the city
        };

        /// <summary>The control point the Duqm portal turns to face (green hydrogen on the coast).</summary>
        public const int PortalViewer = 16;

        /// <summary>
        /// The ride's clock: (seconds, control point index). The cabin passes each control point at that time; between
        /// them its speed changes smoothly. The first two keys are a gentle start. Past (0–30 s), recent years (30–56 s),
        /// today and the jump (56–86 s), then 2040.
        /// </summary>
        public static readonly float[] KeyTimes = { 0f, 5f, 24f, 42f, 56f, 70f, 98f, 114f, 150f, 178f, 204f, 236f, 250f };
        public static readonly int[] KeyPoints = { 0, -1, 3, 5, 7, 9, 10, 11, 14, 16, 18, 22, 23 }; // -1: two metres after the start

        public static float Arrive { get { return KeyTimes[KeyTimes.Length - 1]; } }

        // places
        public static readonly Vector3 CampusCentre = new Vector3(0f, 0f, 120f);
        public static readonly Vector3 CityCentre = new Vector3(0f, 0f, 540f);
        public static readonly Vector3 Massif = new Vector3(-600f, 0f, 1350f);
        public static readonly Vector3 Portal = new Vector3(150f, 215f, 1720f);
        /// <summary>The fort's hill (west of the line) and the old village with its oasis around the valley station.</summary>
        public static readonly Vector3 FortHill = new Vector3(-150f, 0f, -400f);
        public const float FortHillR = 85f, FortHillH = 34f, FortTop = 32f;
        public static readonly Vector3 Village = new Vector3(-40f, 0f, -575f);
        public static readonly Vector3 Oasis = new Vector3(95f, 0f, -520f);
        public const float CoastX = 200f, CoastZ = 700f, NorthSeaZ = 1720f;

        /// <summary>Raw ground height before the rail's clearance is applied (see <see cref="U40Land.Ground"/>).</summary>
        public static float RawGround(float x, float z)
        {
            // dunes on the plains, flat under the campus and the city
            float flat = (1f - U40Build.Smooth(380f, 520f, Mathf.Abs(x))) * (1f - U40Build.Smooth(780f, 900f, z));
            float dunes = (Mathf.PerlinNoise(x * 0.006f + 31f, z * 0.006f + 7f) - 0.4f) * 9f;
            float h = Mathf.Lerp(Mathf.Max(0f, dunes), 0f, flat);

            // the mountain massif in the north-west (the summit station stands on it)
            float dx = x - Massif.x, dz = z - Massif.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            float mask = U40Build.Smooth(680f, 300f, dist);
            if (mask > 0f)
            {
                float n = Fbm(x * 0.0035f, z * 0.0035f);
                float ridged = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.009f + 3f, z * 0.009f + 11f) * 2f - 1f);
                h += mask * (110f + 170f * n + 40f * ridged * ridged);
            }

            // the past: the fort's hill with a flat top, a rugged ridge behind it (watchtowers) and a lower ridge east
            {
                float fd = Mathf.Sqrt((x - FortHill.x) * (x - FortHill.x) + (z - FortHill.z) * (z - FortHill.z));
                h += FortHillH * U40Build.Smooth(FortHillR, FortTop, fd) * (fd < FortTop ? 1f : 0.85f + 0.3f * Mathf.PerlinNoise(x * 0.05f, z * 0.05f));
                float rd = Mathf.Sqrt((x + 330f) * (x + 330f) * 0.6f + (z + 470f) * (z + 470f));
                h += U40Build.Smooth(170f, 20f, rd) * (52f + 30f * Fbm(x * 0.01f + 3f, z * 0.01f));
                float ed = Mathf.Sqrt((x - 250f) * (x - 250f) + (z + 600f) * (z + 600f) * 0.5f);
                h += U40Build.Smooth(130f, 15f, ed) * (30f + 22f * Fbm(x * 0.012f, z * 0.012f + 7f));
            }

            // coastal hills just inland of the shore
            float hills = U40Build.Smooth(120f, 170f, x) * (1f - U40Build.Smooth(185f, 215f, x)) * U40Build.Smooth(760f, 860f, z);
            h += hills * 18f * Mathf.PerlinNoise(x * 0.02f, z * 0.02f);

            // the sea: east of the coast and north of the bay
            float sea = Mathf.Max(U40Build.Smooth(CoastX, CoastX + 110f, x) * U40Build.Smooth(CoastZ - 60f, CoastZ + 60f, z), U40Build.Smooth(NorthSeaZ, NorthSeaZ + 140f, z));
            return Mathf.Lerp(h, -14f, sea);
        }

        static float Fbm(float x, float z)
        {
            float sum = 0f, amp = 0.55f, f = 1f;
            for (int i = 0; i < 4; i++)
            {
                sum += Mathf.PerlinNoise(x * f + 17f * i, z * f + 5f * i) * amp;
                f *= 2.05f;
                amp *= 0.5f;
            }
            return Mathf.Clamp01(sum);
        }
    }

    /// <summary>The ground with the rail's clearance cut in: nothing natural rises within 22 m under the line.</summary>
    public class U40Land
    {
        readonly U40Route _route;
        public U40Land(U40Route route) { _route = route; }

        public float Ground(float x, float z)
        {
            float h = U40Layout.RawGround(x, z);
            if (h <= 0f) return h;
            float lineH;
            float d = _route.Nearest(new Vector3(x, 0f, z), out lineH, 9f);
            if (d > 140f) return h;
            float limit = lineH - 22f;
            float k = U40Build.Smooth(140f, 45f, d); // full clearance within 45 m, blending out by 140 m
            return Mathf.Lerp(h, Mathf.Min(h, limit), k);
        }
    }
}

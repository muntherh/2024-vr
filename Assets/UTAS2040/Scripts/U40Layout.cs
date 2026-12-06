using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// Where everything is, in metres. The ride starts at the campus heading north (+Z), crosses the city, runs along
    /// the coast at sunset, then curves left up the mountains and ends at a summit station at night looking back over
    /// Muscat. Tune positions and timings here; every scene reads them.
    /// </summary>
    public static class U40Layout
    {
        /// <summary>The cabin floor along the sky rail (the rail is 3.4 m above).</summary>
        public static readonly Vector3[] Route =
        {
            new Vector3(0f, 4f, -60f),      // 0  valley station at the campus gate
            new Vector3(0f, 6f, -30f),      // 1
            new Vector3(0f, 22f, 25f),      // 2  climbing over the boulevard
            new Vector3(0f, 34f, 95f),      // 3  the transformation (slow)
            new Vector3(0f, 40f, 175f),     // 4
            new Vector3(0f, 46f, 265f),     // 5  leaving the 2040 campus
            new Vector3(10f, 58f, 420f),    // 6  over the city
            new Vector3(35f, 64f, 600f),    // 7
            new Vector3(70f, 72f, 760f),    // 8  city edge, the sea opens on the right
            new Vector3(60f, 92f, 910f),    // 9  solar farm on the left, wind farm at sea
            new Vector3(30f, 112f, 1060f),  // 10 green hydrogen on the coast, the portal ahead-right
            new Vector3(-60f, 132f, 1200f), // 11 curving left into the mountains
            new Vector3(-180f, 150f, 1260f),// 12
            new Vector3(-320f, 162f, 1290f),// 13
            new Vector3(-450f, 170f, 1240f),// 14
            new Vector3(-535f, 175f, 1160f),// 15
            new Vector3(-578f, 177f, 1075f),// 16
            new Vector3(-565f, 178f, 1000f),// 17 summit station, facing back toward the city
        };

        /// <summary>
        /// The ride's clock: (seconds, control point index). The cabin passes each control point at that time; between
        /// them its speed changes smoothly. The first two keys are a gentle start.
        /// </summary>
        public static readonly float[] KeyTimes = { 0f, 5f, 22f, 50f, 66f, 102f, 130f, 156f, 198f, 212f };
        public static readonly int[] KeyPoints = { 0, -1, 3, 4, 5, 8, 10, 12, 16, 17 }; // -1: two metres after the start

        public static float Arrive { get { return KeyTimes[KeyTimes.Length - 1]; } }

        // places
        public static readonly Vector3 CampusCentre = new Vector3(0f, 0f, 120f);
        public static readonly Vector3 CityCentre = new Vector3(0f, 0f, 540f);
        public static readonly Vector3 Massif = new Vector3(-600f, 0f, 1350f);
        public static readonly Vector3 Portal = new Vector3(150f, 215f, 1720f);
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

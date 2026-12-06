using System.Collections;
using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>The sky rail: the beam the cabin hangs from, its pylons down to the ground or the sea, and the two stations.</summary>
    public class U40Rail : MonoBehaviour
    {
        public float Progress { get; private set; }

        public IEnumerator Build(U40App app)
        {
            var route = app.Route;
            var steel = MOMat.Lit(MOMat.Hex("#c9d0db"), 0.75f, 0.7f);
            var dark = MOMat.Lit(MOMat.Hex("#2a3242"), 0.5f, 0.5f);
            var samples = route.Samples(4f);
            MOFactory.Node("Rail beam", transform, Vector3.zero, Vector3.one, U40Build.Sweep(samples, 0.62f, 0.5f, Vector3.up * U40Route.RailHeight), steel);
            var glow = U40Build.Emissive(MOMat.Hex("#0c2a2a"), null, null, U40Cabin.Teal, 0.3f, 0f, 0.6f, 2.2f);
            MOFactory.Node("Rail light", transform, Vector3.zero, Vector3.one, U40Build.Sweep(samples, 0.12f, 0.04f, Vector3.up * (U40Route.RailHeight - 0.04f)), glow);
            Progress = 0.3f;
            yield return null;

            // pylons every ~70 m (none inside the stations)
            float spacing = 70f;
            int n = Mathf.FloorToInt(route.Length / spacing);
            var pylons = MOFactory.Empty("Pylons", transform, Vector3.zero);
            for (int i = 1; i < n; i++)
            {
                float s = i * spacing;
                if (s < 40f || s > route.Length - 30f) continue;
                var p = route.Point(s);
                var fwd = route.Tangent(s); fwd.y = 0f; fwd.Normalize();
                var side = new Vector3(fwd.z, 0f, -fwd.x);
                float ground = Mathf.Max(app.Land.Ground(p.x, p.z), -14f);
                float top = p.y + U40Route.RailHeight + 1.6f;
                // a slim column offset to one side, an arm over the rail
                var foot = new Vector3(p.x, ground, p.z) + side * 3.2f;
                var head = new Vector3(foot.x, top, foot.z);
                float h = top - ground;
                MOFactory.Node("Column", pylons.transform, (foot + head) * 0.5f, new Vector3(1.3f, h, 1.3f), MOMesh.Frustum(0.55f, 16), steel);
                MOFactory.Rod(pylons.transform, head, new Vector3(p.x, top, p.z) - side * 0.8f, 0.7f, steel, "Arm");
                MOFactory.Box(pylons.transform, new Vector3(p.x, top - 0.6f, p.z), new Vector3(1.4f, 1.2f, 1.2f), dark, "Clamp");
                if (ground < -1f) MOFactory.Cyl(pylons.transform, new Vector3(foot.x, -1f, foot.z), 6f, 3f, MOMat.Lit(MOMat.Hex("#8c939e"), 0.3f), "Footing");
                if (i % 12 == 0) yield return null;
            }
            MOFactory.Merge(pylons);
            Progress = 0.7f;
            yield return null;

            BuildStation(route, 0f, false, steel, dark, glow);
            BuildStation(route, route.Length, true, steel, dark, glow);
            Progress = 1f;
        }

        /// <summary>A station around the cabin's rest position: a deck at floor level, glass rails and a canopy over the rail.</summary>
        void BuildStation(U40Route route, float s, bool summit, Material steel, Material dark, Material glow)
        {
            var p = route.Point(s);
            float yaw = route.Yaw(s);
            var st = MOFactory.Empty(summit ? "Summit station" : "Valley station", transform, p).transform;
            st.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var deck = MOMat.Lit(MOMat.Hex(summit ? "#2b3446" : "#cdbfa8"), 0.4f, 0.1f);
            // the deck has a gap the cabin hangs in
            MOFactory.Box(st, new Vector3(-3.6f, -0.3f, 0f), new Vector3(4.4f, 0.6f, 16f), deck, "Deck L");
            MOFactory.Box(st, new Vector3(3.6f, -0.3f, 0f), new Vector3(4.4f, 0.6f, 16f), deck, "Deck R");
            MOFactory.Box(st, new Vector3(0f, -0.3f, 7f), new Vector3(2.8f, 0.6f, 2f), deck, "Deck front");
            MOFactory.Box(st, new Vector3(0f, -0.3f, -7f), new Vector3(2.8f, 0.6f, 2f), deck, "Deck back");
            var glass = MOMat.Glow(new Color(0.7f, 0.9f, 1f, 0.12f), null, 3020);
            foreach (float x in new[] { -5.7f, 5.7f })
            {
                MOFactory.Box(st, new Vector3(x, 0.55f, 0f), new Vector3(0.05f, 1.1f, 15.6f), glass, "Glass rail");
                MOFactory.Box(st, new Vector3(x, 1.12f, 0f), new Vector3(0.09f, 0.06f, 15.6f), steel, "Handrail");
            }
            // canopy on four columns
            float roofY = U40Route.RailHeight + 2.6f;
            foreach (var c in new[] { new Vector2(-5.2f, -6.5f), new Vector2(5.2f, -6.5f), new Vector2(-5.2f, 6.5f), new Vector2(5.2f, 6.5f) })
                MOFactory.Cyl(st, new Vector3(c.x, roofY * 0.5f, c.y), 0.35f, roofY, steel, "Column");
            MOFactory.Box(st, new Vector3(0f, roofY, 0f), new Vector3(12f, 0.35f, 15f), dark, "Canopy");
            MOFactory.Box(st, new Vector3(0f, roofY - 0.2f, 0f), new Vector3(11.4f, 0.04f, 14.4f), glow, "Canopy light");
            // the deck stands on a plinth down to the ground
            if (summit)
            {
                MOFactory.Box(st, new Vector3(0f, -12f, 0f), new Vector3(10f, 23f, 12f), MOMat.Lit(MOMat.Hex("#3a3f48"), 0.2f), "Plinth");
                var lights = U40Build.Emissive(MOMat.Hex("#111820"), null, null, U40Cabin.Gold, 0.2f, 0f, 0.4f, 2.5f);
                MOFactory.Box(st, new Vector3(-5.9f, -0.62f, 0f), new Vector3(0.12f, 0.06f, 15.6f), lights, "Deck lights L");
                MOFactory.Box(st, new Vector3(5.9f, -0.62f, 0f), new Vector3(0.12f, 0.06f, 15.6f), lights, "Deck lights R");
            }
            else MOFactory.Box(st, new Vector3(0f, -2.3f, 0f), new Vector3(12f, 3.4f, 17f), MOMat.Lit(MOMat.Hex("#bfae94"), 0.2f), "Plinth");
        }
    }
}

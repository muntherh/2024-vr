using System.Collections;
using CIS.MajorsOrbit;
using UnityEngine;

namespace CIS.UTAS2040
{
    /// <summary>
    /// The Oman Across Ages Museum as the club's web game OMAN 2040 rebuilt it (an artistic reconstruction): the
    /// leaning limestone blade rising to a 46 m apex, its bronze east face over a glazed link, the limestone cube with
    /// its tall glowing window standing over a reflecting pool, the bronze entrance canopy and the stepped gallery
    /// halls behind with stone fins. It belongs to recent years, so it stands east of the line between the fort and the
    /// campus, its front toward the coming cabin.
    /// Built in the web game's own coordinates (+Z toward the front), mirrored into place.
    /// </summary>
    public class U40Museum : MonoBehaviour
    {
        /// <summary>Where the web game's origin sits in the world.</summary>
        public static readonly Vector3 Origin = new Vector3(125f, 0f, -235f);
        /// <summary>The footprint's centre and half size (x, z), kept free of city blocks.</summary>
        public static readonly Vector3 Site = new Vector3(130f, 0f, -207f);
        public static readonly Vector2 HalfSize = new Vector2(84f, 76f);
        /// <summary>The top of the blade.</summary>
        public static readonly Vector3 Apex = new Vector3(147f, 46f, -222f);

        // the web game's dimensions (MUS.B, MUS.K, MUS.CUBE, MUS.SP, MUS.POOL)
        const float X0 = -74f, X1 = 22f, ZS = -8f, ZN = -50f, ApexH = 46f, Lean = 5f, NeH = 20f, Low = 0.8f, LinkH = 10f;
        const float KX0 = 22f, KX1 = 30f;
        const float CX0 = 30f, CX1 = 62f, CZ0 = -50f, CZ1 = -6f, CH = 17f;
        static readonly float[] Xs = { -74f, -51f, -28f, -5f, 18f, 40f, 62f };
        static readonly float[] Hs = { 15f, 18f, 16f, 20f, 21f, 22f };
        const float SZ0 = -96f, SZ1 = -50f;

        U40App _app;
        Transform _label;

        public float Progress { get; private set; }

        static float LeanZ(float y) { return ZS - y * Lean / ApexH; }

        public IEnumerator Build(U40App app)
        {
            _app = app;
            var kit = app.City != null && app.City.Kit != null ? app.City.Kit : new U40OmaniKit(app.LowEnd);
            var stone = MOMat.Lit(Color.white, 0.2f, 0f, Limestone());
            stone.name = "Limestone";
            var fin = MOMat.Lit(MOMat.Hex("#e2d6c0"), 0.18f);
            var slot = MOMat.Lit(MOMat.Hex("#4a4038"), 0.3f, 0.1f);
            var bronze = MOMat.Lit(Color.white, 0.45f, 0.2f, BronzeTex());
            bronze.name = "Bronze";
            var plaster = MOMat.Lit(MOMat.Hex("#efe6d6"), 0.1f);
            var win = U40OmaniKit.Facade(77, MOMat.Hex("#3a2d20"), MOMat.Hex("#4a5a60"), MOMat.Hex("#3a2d20"), 2, 4, 1, 1f, new Vector2(4.4f, 4.2f));
            var glow = U40Build.Emissive(Color.white, win.Albedo, win.Emission, new Color(1f, 0.8f, 0.52f), 0.85f, 0.1f, 0.45f, 2.2f);
            glow.name = "Museum window";

            var b = kit.NewBatch();
            b.SetTile(stone, new Vector2(6f, 6f));
            b.SetTile(bronze, new Vector2(2f, 2f));
            b.SetTile(glow, win.Tile);
            float g = Mathf.Max(0f, app.Land.Ground(Origin.x, Origin.z));
            b.Frame(Origin + Vector3.up * g, 0f, new Vector3(1f, 1f, -1f));

            // 1 · the blade: leaning limestone face rising to the apex, roof falling north and west, bronze east face
            Vector3 SWb = new Vector3(X0, 0f, ZS), SEb = new Vector3(X1, 0f, ZS), NEb = new Vector3(X1, 0f, ZN), NWb = new Vector3(X0, 0f, ZN);
            Vector3 SW = new Vector3(X0, Low, LeanZ(Low)), SE = new Vector3(X1, ApexH, ZS - Lean), NE = new Vector3(X1, NeH, ZN), NW = new Vector3(X0, Low, ZN);
            var inside = new Vector3(-20f, 4f, -30f);
            var s = b[stone];
            s.QuadOut(SWb, SEb, SE, SW, inside);
            s.TriOut(SW, SE, NE, inside); s.TriOut(SW, NE, NW, inside);
            s.QuadOut(SWb, SW, NW, NWb, inside);
            s.QuadOut(NWb, NW, NE, NEb, inside);
            Vector3 eS = new Vector3(X1, LinkH, LeanZ(LinkH)), eN = new Vector3(X1, LinkH, ZN);
            b[bronze].TriOut(eS, SE, NE, inside); b[bronze].TriOut(eS, NE, eN, inside);
            b[plaster].QuadOut(SEb, eS, eN, NEb, inside);
            b[bronze].Rod(SE + Vector3.right * 0.2f, NE + Vector3.right * 0.2f, 0.6f);
            b[kit.Slot].Box((X0 + X1) * 0.5f, 0f, ZS + 0.25f, X1 - X0, 0.18f, 0.3f);   // warm light line along the base
            Progress = 0.3f;
            yield return null;

            // 2 · the glazed link under the bronze face
            s.Box((KX0 + KX1) * 0.5f, LinkH, (ZS + ZN) * 0.5f, KX1 - KX0 + 0.4f, 0.6f, ZS - ZN);
            b[kit.Glass].Box((KX0 + KX1) * 0.5f, 0f, ZS - 0.1f, KX1 - KX0, LinkH, 0.14f);

            // 3 · the cube over the pool, with its tall glowing window
            const float wx0 = 35f, wx1 = 57f, wy0 = 2f, wy1 = 14.5f, zf = CZ1 - 0.4f;
            b[kit.Dark].Box((CX0 + CX1) * 0.5f, 0f, CZ1 - 0.9f, CX1 - CX0, 0.7f, 0.4f);
            s.Box((CX0 + wx0) * 0.5f, 0.7f, zf, wx0 - CX0, CH - 0.7f, 0.8f);
            s.Box((wx1 + CX1) * 0.5f, 0.7f, zf, CX1 - wx1, CH - 0.7f, 0.8f);
            s.Box((wx0 + wx1) * 0.5f, 0.7f, zf, wx1 - wx0, wy0 - 0.7f, 0.8f);
            s.Box((wx0 + wx1) * 0.5f, wy1, zf, wx1 - wx0, CH - wy1, 0.8f);
            b[glow].Box((wx0 + wx1) * 0.5f, wy0, zf, wx1 - wx0, wy1 - wy0, 0.3f);
            s.Box(CX0 + 0.4f, 0.7f, (CZ0 + CZ1) * 0.5f, 0.8f, CH - 0.7f, CZ1 - CZ0);
            s.Box((CX0 + CX1) * 0.5f, 0.7f, CZ0 + 0.4f, CX1 - CX0, CH - 0.7f, 0.8f);
            const float ez0 = -34f, ez1 = -20f, eh = 6.5f;
            s.Box(CX1 - 0.4f, 0.7f, (CZ0 + ez0) * 0.5f, 0.8f, CH - 0.7f, ez0 - CZ0);
            s.Box(CX1 - 0.4f, 0.7f, (ez1 + CZ1) * 0.5f, 0.8f, CH - 0.7f, CZ1 - ez1);
            s.Box(CX1 - 0.4f, eh, (ez0 + ez1) * 0.5f, 0.8f, CH - eh, ez1 - ez0);
            b[kit.Glass].Box(CX1 - 0.4f, 0f, (ez0 + ez1) * 0.5f, 0.12f, eh, ez1 - ez0);
            s.Box((CX0 + CX1) * 0.5f, CH, (CZ0 + CZ1) * 0.5f, CX1 - CX0 + 0.4f, 0.8f, CZ1 - CZ0 + 0.4f);

            // 4 · the bronze entrance canopy on slender columns, with downlights
            b[bronze].Box(CX1 + 7f, 6.6f, (ez0 + ez1) * 0.5f, 14f, 0.7f, 18f);
            foreach (float z in new[] { ez0 - 0.5f, ez1 + 0.5f }) b[bronze].Cyl(new Vector3(CX1 + 13.4f, 0f, z), 0.3f, 0.3f, 6.6f, 10, false);
            for (float x = CX1 + 2f; x < CX1 + 14f; x += 3f)
                for (float z = ez0 - 6f; z <= ez1 + 6f; z += 3f) b[kit.Strip].Box(x, 6.52f, z, 0.6f, 0.08f, 0.6f);
            Progress = 0.6f;
            yield return null;

            // 5 · the stepped gallery halls behind, north facade of stone fins and dark slots
            for (int i = 0; i < 6; i++)
            {
                float x0 = Xs[i], x1 = Xs[i + 1], cx = (x0 + x1) * 0.5f, h = Hs[i];
                s.Box(cx, 0f, (SZ0 + SZ1) * 0.5f, x1 - x0, h, SZ1 - SZ0);
                s.Box(cx, h, (SZ0 + SZ1) * 0.5f, x1 - x0 + 0.8f, 0.8f, SZ1 - SZ0 + 0.8f);
                for (float x = x0 + 2f; x < x1 - 1f; x += 4f)
                {
                    b[fin].Box(x, 0f, SZ0 - 0.7f, 0.55f, h - 1f, 1.4f);
                    if (((int)((x - x0) / 4f)) % 2 == 0 && x + 2f < x1) b[slot].Box(x + 2f, 2.5f, SZ0 - 0.05f, 1.5f, h - 5f, 0.12f);
                }
            }
            for (float z = SZ0 + 3f; z < SZ1; z += 4f) b[fin].Box(Xs[0] - 1.1f, 0f, z, 1.4f, Hs[0] - 1f, 0.55f);

            // 6 · the site: reflecting pool, lawn, walk, road, palms and ghaf trees
            const float px0 = 16f, px1 = 70f, pz0 = -5.4f, pz1 = 10f;
            for (int q = -1; q <= 1; q += 2)
            {
                s.Box((px0 + px1) * 0.5f, 0f, q > 0 ? pz1 - 0.3f : pz0 + 0.3f, px1 - px0, 0.5f, 0.6f);
                s.Box(q > 0 ? px1 - 0.3f : px0 + 0.3f, 0f, (pz0 + pz1) * 0.5f, 0.6f, 0.5f, pz1 - pz0);
            }
            b[kit.Water].Box((px0 + px1) * 0.5f, 0f, (pz0 + pz1) * 0.5f, px1 - px0 - 1.2f, 0.36f, pz1 - pz0 - 1.2f);
            b[kit.Grass].TriOut(new Vector3(X0, 0.12f, -4f), new Vector3(14f, 0.12f, -4f), new Vector3(14f, 0.12f, 46f), new Vector3(0f, -10f, 10f));
            b[kit.Paving].Box((X0 + 16f) * 0.5f, 0f, -6f, 16f - X0, 0.1f, 4f);
            b[kit.Paving].Box(76f, 0f, -36f, 16f, 0.1f, 100f);
            b[kit.Asphalt].Box(88f, 0f, -24f, 8f, 0.12f, 130f);
            for (float z = -80f; z < 40f; z += 9f) kit.Palm(b, 80.5f, 0f, z, 1f);
            for (int i = 0; i < 9; i++) kit.Ghaf(b, -60f + i * 8.5f, 0f, 2f + (i % 3) * 9f + i * 2.2f, 1.2f);
            for (float x = -70f; x < 60f; x += 10f) kit.Ghaf(b, x, 0f, SZ0 - 8f, 1.1f);

            b.Emit(MOFactory.Empty("Museum", transform, Vector3.zero).transform, "Museum");

            // the canopy's sign (faces east, toward the line) and the floating name
            var signs = MOFactory.Empty("Signs", transform, Vector3.zero).transform;
            var p = Origin + Vector3.up * g;
            U40OmaniKit.SignText(signs, p + new Vector3(CX1 + 14.15f, 7.15f, 27f), -90f, U40Text.Ar("museum.name"), 0.6f, new Color(0.97f, 0.9f, 0.78f), true);
            _label = MOFactory.Empty("Label", transform, Apex + new Vector3(-30f, 22f, 18f)).transform;
            MOUI.Label(_label, Vector3.zero, U40Text.Ar("museum.name"), 7f, Color.white, TextAnchor.MiddleCenter, MOFont.ArabicBold);
            MOUI.Label(_label, new Vector3(0f, -5.6f, 0f), U40Text.En("museum.name"), 3f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Body);
            Progress = 1f;
        }

        void Update()
        {
            if (_app == null || _label == null) return;
            MOFactory.FaceViewer(_label, _app.Rig.Cam.transform.position);
        }

        /// <summary>Large limestone panels, 1.5 × 0.75 m, staggered, each a slightly different tone (one tile is 6 m).</summary>
        static Texture2D Limestone()
        {
            const int n = 128;
            var px = new Color32[n * n];
            Color c0 = MOMat.Hex("#e9dec8");
            var rnd = new System.Random(5);
            var tones = new float[64];
            for (int i = 0; i < tones.Length; i++) tones[i] = 0.95f + (float)rnd.NextDouble() * 0.07f;
            for (int y = 0; y < n; y++)
            {
                int row = y / 16;
                for (int x = 0; x < n; x++)
                {
                    int ox = (x + (row % 2) * 16) % n;
                    bool joint = y % 16 == 0 || ox % 32 == 0;
                    float tone = tones[(row * 4 + ox / 32) % tones.Length] + (Mathf.PerlinNoise(x * 0.15f, y * 0.15f) - 0.5f) * 0.05f;
                    if (joint) tone *= 0.86f;
                    px[y * n + x] = new Color(c0.r * tone, c0.g * tone, c0.b * tone, 1f);
                }
            }
            return U40Build.MakeTex(n, n, px, "limestone");
        }

        /// <summary>Vertical bronze fins catching the light (one tile is 2 m).</summary>
        static Texture2D BronzeTex()
        {
            const int n = 64;
            var px = new Color32[n * n];
            Color lightC = MOMat.Hex("#b58150"), darkC = MOMat.Hex("#5e3d22");
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float f = (x % 8) / 7f;
                    float k = f < 0.55f ? Mathf.Lerp(0.55f, 1f, f / 0.55f) : Mathf.Lerp(1f, 0.2f, (f - 0.55f) / 0.45f);
                    k += (Mathf.PerlinNoise(x * 0.3f, y * 0.05f) - 0.5f) * 0.15f;
                    px[y * n + x] = Color.Lerp(darkC, lightC, Mathf.Clamp01(k));
                }
            return U40Build.MakeTex(n, n, px, "bronze fins");
        }
    }
}

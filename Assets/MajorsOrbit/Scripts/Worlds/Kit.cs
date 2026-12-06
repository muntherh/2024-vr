using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>Where a lab's pieces go: static decoration (merged later), live objects, blinking lights, accent colour.</summary>
    public sealed class KitContext
    {
        public Transform Static;
        public Transform Live;
        public KitBlinker Blinker;
        public Color Led;
    }

    /// <summary>Slow random blinking for equipment activity lights (one script for the whole room).</summary>
    public class KitBlinker : MonoBehaviour
    {
        readonly List<Renderer> _lights = new List<Renderer>();
        float _next;

        public void Add(Renderer r) { _lights.Add(r); }

        void Update()
        {
            if (_lights.Count == 0 || Time.time < _next) return;
            _next = Time.time + 0.09f;
            for (int i = 0; i < 3; i++)
            {
                var r = _lights[Random.Range(0, _lights.Count)];
                if (r != null) r.enabled = Random.value > 0.3f;
            }
        }
    }

    public sealed class RackBuilt
    {
        public Transform Root;
        /// <summary>Local centre height and kind of each mounted unit, bottom to top.</summary>
        public readonly List<float> UnitY = new List<float>();
        public readonly List<string> UnitKind = new List<string>();
        public const float W = 0.6f, D = 0.9f, H = 2f, FrontZ = -0.405f;

        /// <summary>The first unit of a kind at or above a height (for example a server near eye level), or -1.</summary>
        public int Find(string kind, float minY)
        {
            for (int i = 0; i < UnitY.Count; i++)
                if (UnitKind[i] == kind && UnitY[i] >= minY) return i;
            return -1;
        }
    }

    /// <summary>
    /// Laboratory building kit. Furniture and equipment are built at real-world sizes (19-inch rack units, a compact
    /// branch router, a 1U switch) from boxes plus drawn panel textures. Unless a method says otherwise, an object's
    /// front faces its local -Z, and <c>yaw</c> turns it around the vertical axis.
    /// </summary>
    public static class Kit
    {
        public const float U = 0.04445f; // one rack unit

        public static Material Steel { get { return MOMat.Lit(MOMat.Hex("#2b3039"), 0.55f, 0.7f); } }
        public static Material BlackMetal { get { return MOMat.Lit(MOMat.Hex("#15171b"), 0.5f, 0.6f); } }
        public static Material Plastic { get { return MOMat.Lit(MOMat.Hex("#1c1f25"), 0.35f, 0f); } }
        public static Material DeskTop { get { return MOMat.Lit(MOMat.Hex("#333842"), 0.5f, 0.1f); } }

        static Transform Root(string name, Transform parent, Vector3 pos, float yaw)
        {
            var t = MOFactory.Empty(name, parent, pos).transform;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        /// <summary>A closed room centred on the origin: floor, ceiling and four walls with tiling surfaces.</summary>
        public static void Room(KitContext ctx, float w, float d, float h, Color wall, Color floor, Color ceiling)
        {
            var root = MOFactory.Empty("Room", ctx.Static, Vector3.zero).transform;
            var f = MOFactory.Node("Floor", root, Vector3.zero, new Vector3(w, d, 1f), MOMesh.Quad(w / 1.2f, d / 1.2f), MOMat.Lit(floor, 0.62f, 0.15f, MOMat.Tex("floor_rep", true)));
            f.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var c = MOFactory.Node("Ceiling", root, new Vector3(0f, h, 0f), new Vector3(w, d, 1f), MOMesh.Quad(w / 0.6f, d / 0.6f), MOMat.Lit(ceiling, 0.2f, 0f, MOMat.Tex("ceil_rep", true)));
            c.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var wallMatX = MOMat.Lit(wall, 0.3f, 0.05f, MOMat.Tex("wall_rep", true));
            Wall(root, new Vector3(0f, h * 0.5f, d * 0.5f), 0f, w, h, wallMatX);
            Wall(root, new Vector3(0f, h * 0.5f, -d * 0.5f), 180f, w, h, wallMatX);
            Wall(root, new Vector3(-w * 0.5f, h * 0.5f, 0f), -90f, d, h, wallMatX);
            Wall(root, new Vector3(w * 0.5f, h * 0.5f, 0f), 90f, d, h, wallMatX);
        }

        static void Wall(Transform root, Vector3 pos, float yaw, float width, float height, Material mat)
        {
            var g = MOFactory.Node("Wall", root, pos, new Vector3(width, height, 1f), MOMesh.Quad(width / 1.2f, height / 1.2f), mat);
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>A glowing line (cove lighting, LED strips).</summary>
        public static void Strip(Transform parent, Vector3 from, Vector3 to, Color color, float thickness = 0.02f)
        {
            MOFactory.Rod(parent, from, to, thickness, MOMat.Flat(color), "Light strip");
        }

        /// <summary>Flat ceiling light panel, with a real point light under it when <paramref name="intensity"/> is above zero.</summary>
        public static void CeilingPanel(KitContext ctx, Vector3 pos, Vector2 size, Color color, float intensity, float range = 6f)
        {
            var q = MOFactory.Quad(ctx.Static, pos, size, MOMat.Flat(color), "Ceiling light");
            q.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            if (intensity > 0f) PointLight(ctx.Live, pos + new Vector3(0f, -0.45f, 0f), color, intensity, range);
        }

        public static Light PointLight(Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            var go = MOFactory.Empty("Point light", parent, pos);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>Soft contact shadow on the floor under furniture.</summary>
        public static void Shadow(KitContext ctx, Vector3 floorPos, Vector2 size)
        {
            var q = MOFactory.Quad(ctx.Static, new Vector3(floorPos.x, 0.004f, floorPos.z), size, MOMat.Glow(new Color(0f, 0f, 0f, 0.8f), MOMat.Tex("shadow"), 2600), "Shadow");
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        /// <summary>
        /// A 19-inch equipment rack (0.6 × 0.9 × 2.0 m). <paramref name="units"/> lists what is mounted from the bottom
        /// up: "s2a"/"s2b" 2U servers, "s1" 1U server, "sw" switch, "pp" patch panel, "bl" vented blank, "gap" empty.
        /// The list repeats until the rack is full.
        /// </summary>
        public static RackBuilt Rack(KitContext ctx, Vector3 pos, float yaw, string[] units)
        {
            var root = Root("Rack", ctx.Static, pos, yaw);
            var live = Root("Rack lights", ctx.Live, pos, yaw);
            const float w = RackBuilt.W, d = RackBuilt.D, h = RackBuilt.H;
            var frame = BlackMetal;
            MOFactory.Box(root, new Vector3(0f, 0.03f, 0f), new Vector3(w, 0.06f, d), frame, "Base");
            MOFactory.Box(root, new Vector3(0f, h - 0.02f, 0f), new Vector3(w, 0.04f, d), frame, "Top");
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                    MOFactory.Box(root, new Vector3(sx * (w * 0.5f - 0.0225f), h * 0.5f, sz * (d * 0.5f - 0.0225f)), new Vector3(0.045f, h - 0.1f, 0.045f), frame, "Post");
                MOFactory.Box(root, new Vector3(sx * (w * 0.5f - 0.006f), h * 0.5f, 0f), new Vector3(0.012f, h - 0.1f, d - 0.09f), frame, "Side");
                Strip(root, new Vector3(sx * (w * 0.5f - 0.05f), 0.16f, -d * 0.5f - 0.002f), new Vector3(sx * (w * 0.5f - 0.05f), h - 0.14f, -d * 0.5f - 0.002f), ctx.Led, 0.008f);
            }
            MOFactory.Box(root, new Vector3(0f, h * 0.5f, 0f), new Vector3(0.5f, h - 0.14f, d - 0.1f), MOMat.Lit(MOMat.Hex("#0b0c0f"), 0.3f, 0.2f), "Interior");

            var built = new RackBuilt { Root = root };
            float y = 0.1f;
            var green = MOMat.Flat(MOMat.Hex("#4dff8a"));
            var amber = MOMat.Flat(MOMat.Hex("#ffb23d"));
            for (int i = 0; i < 80; i++)
            {
                string kind = units[i % units.Length];
                int size = kind == "s2a" || kind == "s2b" ? 2 : 1;
                float uh = U * size;
                if (y + uh > h - 0.1f) break;
                built.UnitY.Add(y + uh * 0.5f);
                built.UnitKind.Add(kind);
                string tex = kind == "s2a" ? "panel_server2u_a" : kind == "s2b" ? "panel_server2u_b" : kind == "s1" ? "panel_server1u"
                    : kind == "sw" ? "panel_switch" : kind == "pp" ? "panel_patch" : kind == "bl" ? "panel_blank" : null;
                if (tex != null)
                {
                    MOFactory.Quad(root, new Vector3(0f, y + uh * 0.5f, RackBuilt.FrontZ), new Vector2(0.483f, uh - 0.003f), MOMat.Lit(Color.white, 0.4f, 0.15f, MOMat.Tex(tex)), "Unit " + kind);
                    if (kind != "pp" && kind != "bl")
                    {
                        for (int l = 0; l < 2; l++)
                        {
                            var led = MOFactory.Quad(live, new Vector3(0.2f - l * 0.014f, y + uh * 0.5f + 0.006f, RackBuilt.FrontZ - 0.002f), Vector2.one * 0.006f, l == 0 ? green : amber, "~Led");
                            ctx.Blinker.Add(led.GetComponent<Renderer>());
                        }
                    }
                }
                y += uh;
            }
            Shadow(ctx, pos, new Vector2(w + 0.5f, d + 0.5f));
            return built;
        }

        /// <summary>A work desk: top, two side panels, a back panel. <paramref name="pos"/> is the floor point under its centre.</summary>
        public static Transform Desk(KitContext ctx, Vector3 pos, float yaw, float w, float d, float h = 0.74f)
        {
            var root = Root("Desk", ctx.Static, pos, yaw);
            MOFactory.Box(root, new Vector3(0f, h - 0.015f, 0f), new Vector3(w, 0.03f, d), DeskTop, "Top");
            for (int sx = -1; sx <= 1; sx += 2)
                MOFactory.Box(root, new Vector3(sx * (w * 0.5f - 0.035f), (h - 0.03f) * 0.5f, 0f), new Vector3(0.03f, h - 0.03f, d - 0.08f), Steel, "Leg");
            MOFactory.Box(root, new Vector3(0f, h - 0.2f, d * 0.5f - 0.05f), new Vector3(w - 0.07f, 0.3f, 0.018f), Steel, "Back panel");
            Shadow(ctx, pos, new Vector2(w + 0.4f, d + 0.5f));
            return root;
        }

        /// <summary>An office chair. The sitter faces local +Z; <paramref name="yaw"/> 0 means facing +Z.</summary>
        public static Transform Chair(Transform parent, Vector3 pos, float yaw)
        {
            var root = Root("Chair", parent, pos, yaw);
            var fabric = MOMat.Lit(MOMat.Hex("#191b20"), 0.25f, 0f);
            MOFactory.Box(root, new Vector3(0f, 0.47f, 0f), new Vector3(0.48f, 0.07f, 0.46f), fabric, "Seat");
            MOFactory.Box(root, new Vector3(0f, 0.82f, -0.23f), new Vector3(0.44f, 0.56f, 0.06f), fabric, "Back");
            MOFactory.Box(root, new Vector3(0f, 0.52f, -0.24f), new Vector3(0.05f, 0.14f, 0.04f), Steel, "Back post");
            MOFactory.Cyl(root, new Vector3(0f, 0.27f, 0f), 0.05f, 0.34f, Steel, "Column");
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                var end = new Vector3(Mathf.Cos(a) * 0.3f, 0.07f, Mathf.Sin(a) * 0.3f);
                MOFactory.Rod(root, new Vector3(0f, 0.1f, 0f), end, 0.035f, Steel, "Leg");
                MOFactory.Cyl(root, new Vector3(end.x, 0.03f, end.z), 0.05f, 0.05f, Plastic, "Caster");
            }
            for (int sx = -1; sx <= 1; sx += 2)
            {
                MOFactory.Box(root, new Vector3(sx * 0.27f, 0.66f, -0.02f), new Vector3(0.05f, 0.03f, 0.28f), Plastic, "Arm rest");
                MOFactory.Box(root, new Vector3(sx * 0.27f, 0.57f, -0.1f), new Vector3(0.03f, 0.18f, 0.03f), Steel, "Arm post");
            }
            return root;
        }

        /// <summary>A flat monitor on a stand. <paramref name="pos"/> is the point on the desk under it. Returns its screen.</summary>
        public static GameObject Monitor(Transform parent, Vector3 pos, float yaw, float width, string screenTexture, float pitch = 0f)
        {
            var root = Root("Monitor", parent, pos, yaw);
            float h = width * 9f / 16f, cy = 0.13f + h * 0.5f;
            MOFactory.Box(root, new Vector3(0f, 0.006f, 0.03f), new Vector3(0.24f, 0.012f, 0.17f), Plastic, "Stand base");
            MOFactory.Box(root, new Vector3(0f, cy * 0.5f, 0.045f), new Vector3(0.05f, cy, 0.03f), Plastic, "Stand neck");
            var head = Root("Head", root, new Vector3(0f, cy, 0f), 0f);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            MOFactory.Box(head, new Vector3(0f, 0f, 0.012f), new Vector3(width + 0.024f, h + 0.024f, 0.022f), Plastic, "Bezel");
            return MOFactory.Quad(head, new Vector3(0f, 0f, -0.0005f), new Vector2(width, h), MOMat.Flat(Color.white, MOMat.Tex(screenTexture)), "Screen");
        }

        /// <summary>A large wall display. <paramref name="pos"/> is its centre. Returns the screen.</summary>
        public static GameObject WallScreen(Transform parent, Vector3 pos, float yaw, Vector2 size, string screenTexture)
        {
            var root = Root("Wall screen", parent, pos, yaw);
            MOFactory.Box(root, new Vector3(0f, 0f, 0.02f), new Vector3(size.x + 0.04f, size.y + 0.04f, 0.04f), Plastic, "Bezel");
            var mat = screenTexture != null ? MOMat.Flat(Color.white, MOMat.Tex(screenTexture)) : MOMat.Flat(MOMat.Hex("#060b14"));
            return MOFactory.Quad(root, new Vector3(0f, 0f, -0.001f), size, mat, "Screen");
        }

        public static Transform Keyboard(Transform parent, Vector3 pos, float yaw)
        {
            var root = Root("Keyboard", parent, pos, yaw);
            MOFactory.Box(root, new Vector3(0f, 0.008f, 0f), new Vector3(0.44f, 0.016f, 0.145f), Plastic, "Body");
            var keys = MOFactory.Quad(root, new Vector3(0f, 0.0166f, 0f), new Vector2(0.44f, 0.145f), MOMat.Lit(Color.white, 0.3f, 0f, MOMat.Tex("keyboard")), "Keys");
            keys.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return root;
        }

        public static void Mouse(Transform parent, Vector3 pos, float yaw)
        {
            var root = Root("Mouse", parent, pos, yaw);
            MOFactory.Box(root, new Vector3(0f, 0.014f, 0f), new Vector3(0.062f, 0.028f, 0.105f), Plastic, "Body");
            MOFactory.Box(root, new Vector3(0f, 0.029f, -0.03f), new Vector3(0.008f, 0.004f, 0.02f), Steel, "Wheel");
        }

        /// <summary>A desktop PC tower (0.2 × 0.44 × 0.44 m). Returns its root; its network port is on the back, top.</summary>
        public static Transform PcTower(Transform parent, Vector3 pos, float yaw)
        {
            var root = Root("PC tower", parent, pos, yaw);
            MOFactory.Box(root, new Vector3(0f, 0.22f, 0f), new Vector3(0.2f, 0.44f, 0.44f), BlackMetal, "Case");
            MOFactory.Quad(root, new Vector3(0f, 0.22f, -0.2205f), new Vector2(0.2f, 0.44f), MOMat.Lit(Color.white, 0.35f, 0.1f, MOMat.Tex("pc_front")), "Front");
            return root;
        }

        public static readonly Vector3 RouterSize = new Vector3(0.323f, 0.044f, 0.24f);

        /// <summary>
        /// A compact fixed-chassis branch router (323 × 44 × 240 mm). The I/O side — power, LAN switch ports, two WAN
        /// ports, console, USB — faces local -Z so its ports can be seen and cabled; the LED bezel is on the other side.
        /// Proportions follow a 1100-series class router; branding is neutral.
        /// </summary>
        public static Transform Router(Transform parent, Vector3 pos, float yaw)
        {
            var root = Root("Router", parent, pos, yaw);
            var s = RouterSize;
            MOFactory.Box(root, new Vector3(0f, 0.004f + s.y * 0.5f, 0f), s, MOMat.Lit(MOMat.Hex("#46586e"), 0.5f, 0.55f), "Chassis");
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    MOFactory.Box(root, new Vector3(sx * 0.13f, 0.002f, sz * 0.09f), new Vector3(0.02f, 0.004f, 0.02f), Plastic, "Foot");
            MOFactory.Quad(root, new Vector3(0f, 0.004f + s.y * 0.5f, -s.z * 0.5f - 0.0006f), new Vector2(s.x, s.y), MOMat.Lit(Color.white, 0.4f, 0.2f, MOMat.Tex("router_rear")), "IO panel");
            var front = MOFactory.Quad(root, new Vector3(0f, 0.004f + s.y * 0.5f, s.z * 0.5f + 0.0006f), new Vector2(s.x, s.y), MOMat.Lit(Color.white, 0.4f, 0.2f, MOMat.Tex("router_front")), "Bezel");
            front.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            return root;
        }

        /// <summary>Local position of a router WAN port (0 = GE 0/0/0, 1 = GE 0/0/1) on the I/O panel.</summary>
        public static Vector3 RouterPort(int wan)
        {
            float px = wan == 0 ? 679f : 771f;
            return new Vector3((px / 1024f - 0.5f) * RouterSize.x, 0.026f, -RouterSize.z * 0.5f - 0.004f);
        }

        /// <summary>A 1U Ethernet switch with 24 ports and rack ears (483 mm wide). Ports face local -Z.</summary>
        public static Transform Switch(Transform parent, Vector3 pos, float yaw)
        {
            var root = Root("Switch", parent, pos, yaw);
            MOFactory.Box(root, new Vector3(0f, 0.004f + U * 0.5f, 0f), new Vector3(0.44f, U, 0.25f), MOMat.Lit(MOMat.Hex("#27394f"), 0.45f, 0.5f), "Chassis");
            MOFactory.Quad(root, new Vector3(0f, 0.004f + U * 0.5f, -0.1256f), new Vector2(0.483f, U), MOMat.Lit(Color.white, 0.4f, 0.2f, MOMat.Tex("panel_switch")), "Ports");
            return root;
        }

        /// <summary>Local position of switch port 1..4 (the first four jacks of the top row).</summary>
        public static Vector3 SwitchPort(int port)
        {
            float px = 150f + (port - 1) * 28f + 12f;
            return new Vector3((px / 1024f - 0.5f) * 0.483f, 0.004f + U * 0.5f + (0.5f - 30f / 94f) * U, -0.13f);
        }

        /// <summary>
        /// Dust in the air: slow, faint motes that catch the light. A small touch that makes a room read as a real
        /// space. <paramref name="size"/> is the volume they float in.
        /// </summary>
        public static ParticleSystem Dust(Transform parent, Vector3 center, Vector3 size, Color color, float perSecond = 18f)
        {
            var go = MOFactory.Empty("Dust", parent, center);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.005f, 0.03f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.018f);
            main.startColor = color;
            main.maxParticles = 400;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.gravityModifier = -0.002f;
            var emission = ps.emission;
            emission.rateOverTime = perSecond;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.04f;
            noise.frequency = 0.2f;
            noise.scrollSpeed = 0.05f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = MOMat.Glow(Color.white, MOMat.Tex("dot"), 3060);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        /// <summary>A window onto a view (self-lit picture behind a frame with mullions). Front faces local -Z.</summary>
        public static Transform Window(Transform parent, Vector3 center, float yaw, Vector2 size, string viewTexture, int panes = 3)
        {
            var root = Root("Window", parent, center, yaw);
            MOFactory.Quad(root, new Vector3(0f, 0f, 0.02f), size, MOMat.Flat(Color.white, MOMat.Tex(viewTexture)), "View");
            var glass = MOMat.Glow(new Color(0.55f, 0.7f, 0.8f, 0.07f), null, 3000);
            MOFactory.Quad(root, new Vector3(0f, 0f, 0.005f), size, glass, "Glass");
            var frame = MOMat.Lit(MOMat.Hex("#15181d"), 0.5f, 0.6f);
            MOFactory.Box(root, new Vector3(0f, size.y * 0.5f, 0f), new Vector3(size.x + 0.12f, 0.08f, 0.1f), frame, "Frame");
            MOFactory.Box(root, new Vector3(0f, -size.y * 0.5f, 0f), new Vector3(size.x + 0.12f, 0.1f, 0.14f), frame, "Sill");
            for (int i = 0; i <= panes; i++)
            {
                float x = -size.x * 0.5f + size.x * i / panes;
                MOFactory.Box(root, new Vector3(x, 0f, 0f), new Vector3(0.06f, size.y, 0.08f), frame, "Mullion");
            }
            return root;
        }

        /// <summary>A soft coloured box that marks a selected piece of equipment.</summary>
        public static GameObject Highlight(Transform parent, Vector3 pos, Vector3 size, Color color)
        {
            var go = MOFactory.Box(parent, pos, size, MOMat.Glow(new Color(color.r, color.g, color.b, 0.28f), null, 3015), "~Highlight");
            go.SetActive(false);
            return go;
        }
    }
}

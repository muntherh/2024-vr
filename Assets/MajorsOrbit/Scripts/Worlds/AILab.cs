using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>Slow life for the AI core: rotating rings and a breathing glow.</summary>
    public class CoreSpin : MonoBehaviour
    {
        public Transform RingA, RingB, RingC, Glow;
        public Material Pulse;
        public Color PulseColor;
        /// <summary>Set to 1 when a model is really trained or compared: the rings quicken and the core brightens, then settle.</summary>
        public float Boost;
        float _t;

        void Update()
        {
            _t += Time.deltaTime;
            Boost = Mathf.MoveTowards(Boost, 0f, Time.deltaTime * 0.6f);
            float slow = (MOTween.ReducedMotion ? 0.3f : 1f) * (1f + Boost * 4f);
            if (RingA != null) RingA.Rotate(0f, 0f, 9f * slow * Time.deltaTime, Space.Self);
            if (RingB != null) RingB.Rotate(0f, 0f, 14f * slow * Time.deltaTime, Space.Self);
            if (RingC != null) RingC.Rotate(0f, 0f, -6f * slow * Time.deltaTime, Space.Self);
            float k = 0.75f + 0.25f * Mathf.Sin(_t * 1.6f) + Boost * 0.6f;
            if (Glow != null) Glow.localScale = Vector3.one * (5.2f + 0.5f * k);
            if (Pulse != null) Pulse.color = new Color(PulseColor.r * k, PulseColor.g * k, PulseColor.b * k, 1f);
        }
    }

    /// <summary>The guide robot's idle: it turns its head toward the visitor (within limits) and breathes.</summary>
    public class RobotIdle : MonoBehaviour
    {
        public Transform Head, Torso;
        public Camera Cam;
        float _t, _yaw;

        void Update()
        {
            _t += Time.deltaTime;
            if (Torso != null) Torso.localScale = new Vector3(1f, 1f + 0.008f * Mathf.Sin(_t * 1.2f), 1f);
            if (Head == null || Cam == null) return;
            var local = transform.InverseTransformPoint(Cam.transform.position);
            float want = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -55f, 55f);
            _yaw = Mathf.MoveTowardsAngle(_yaw, want, 60f * Time.deltaTime);
            Head.localRotation = Quaternion.Euler(0f, _yaw, 0f);
        }
    }

    /// <summary>
    /// DATA SCIENCE AND ARTIFICIAL INTELLIGENCE — the AI Lab. A round hall of violet mineral and white panels around
    /// a great AI core held in turning rings (after the user's "server sphere core" reference), compute cabinets,
    /// a dataset viewer, a guide robot, and the data wall with "Discover the Pattern": a k-nearest-neighbours spam
    /// filter on a small fictional dataset, with real training and testing.
    /// </summary>
    public class AILab : WorldBase
    {
        const float Radius = 11f, Height = 7.5f;
        static readonly Vector3 CorePos = new Vector3(0f, 3.7f, 6.4f);
        const float CoreD = 3.2f;
        // where the visitor stands to use the data wall and to read the dataset (2.4 m and 2.2 m away)
        static readonly Vector3 WallSpot = new Vector3(-3.68f, 0f, -0.86f); // 3 m from the data wall, so the whole board fits in view
        static readonly Vector3 DataPos = new Vector3(-4.6f, 1.75f, 4.4f);
        static readonly Vector3 DataSpot = new Vector3(-3.2f, 0f, 2.7f);

        PatternBoard _board;
        PatternMission _pattern;
        CoreSpin _spin;
        readonly List<MOLabel> _dataRows = new List<MOLabel>();
        MOLabel _dataPage;
        int _page;
        const int RowsPerPage = 13;

        public override IEnumerator BuildSteps()
        {
            ArrivalLocal = new Vector3(0f, 0f, -6f);
            PreviewLocal = new Vector3(0f, 1.62f, -6.6f);
            Lighting = new LightProfile(new Vector3(0.1f, -1f, 0.25f), new Color(0.86f, 0.83f, 1f), 0.5f, new Color(0.16f, 0.14f, 0.23f),
                MOMat.Hex("#140f22"), 4f, 40f);
            Grade = MOGrade.AI;
            var violet = Accent;
            var lilac = MOMat.Hex("#d9c8ff");

            Static = Section("Static");
            var live = Section("Live");
            var ctx = new KitContext { Static = Static, Live = live, Blinker = gameObject.AddComponent<KitBlinker>(), Led = violet };

            BuildHall(violet);
            Progress = 0.2f; yield return null;
            BuildCore(live, violet);
            Progress = 0.4f; yield return null;
            BuildCrystals(violet);
            BuildCounters(live, violet);
            var streams = MOFactory.Empty("Data streams", live, Vector3.zero).AddComponent<DataStreams>();
            streams.Build(App.Rig.Cam, CorePos, CoreD * 0.5f, Radius, lilac, 70);
            Kit.Dust(live, new Vector3(0f, 2.5f, 1f), new Vector3(16f, 4.5f, 16f), new Color(0.9f, 0.85f, 1f, 0.2f), 26f);
            Progress = 0.5f; yield return null;

            // compute cabinets on the right
            var units = new[] { "bl", "s2a", "s2b", "s1", "sw", "s2a", "s2b", "bl", "s1", "s2a" };
            for (int i = 0; i < 3; i++)
            {
                var pos = new Vector3(8.3f, 0f, -2.2f + i * 0.65f);
                Kit.Rack(ctx, pos, Facing(new Vector3(-1f, 0f, 0.15f)), units);
            }
            var rackInfo = InfoTag(live, new Vector3(7.75f, 2.15f, -1.55f), Facing(new Vector3(-1f, 0f, 0.15f)), "INFO  ·  Compute cabinets");
            var rackCard = new Vector3(7.4f, 1.45f, -0.45f);
            Inspectable(rackInfo, new Vector3(0.74f, 0.11f, 0.03f), Vector3.zero, "Compute cabinets",
                "Training a model means repeating the same arithmetic millions of times. Servers with many processors (often graphics processors, GPUs) do it in parallel.",
                rackCard, Facing(new Vector3(5.2f, 0f, -1.2f) - rackCard));
            Kit.PointLight(live, new Vector3(6.6f, 2.4f, -1.5f), violet, 1.1f, 5f);
            Progress = 0.6f; yield return null;

            // the data wall with the activity, on the left
            var boardPos = new Vector3(-6.3f, 2.05f, 0.6f);
            var boardRoot = MOFactory.Empty("Pattern board", transform, boardPos);
            boardRoot.transform.localRotation = Quaternion.Euler(0f, Facing(WallSpot - new Vector3(boardPos.x, 0f, boardPos.z)), 0f);
            _board = boardRoot.AddComponent<PatternBoard>();
            _pattern = new PatternMission();
            _board.Build(App, this, Accent, _pattern);
            Kit.PointLight(live, new Vector3(-4.6f, 2.6f, -0.4f), lilac, 1f, 5f);
            Progress = 0.75f; yield return null;

            // dataset viewer: the same training emails the model uses
            BuildDataset(live, DataPos);
            BuildRobot(live, new Vector3(2.6f, 0f, 3.2f), Facing(new Vector3(0f, 0f, -6f) - new Vector3(2.6f, 0f, 3.2f)) + 180f);
            Progress = 0.9f; yield return null;

            Anchor("Overview", ArrivalLocal, 0f);
            Anchor("Data Wall", WallSpot, Facing(WallSpot - new Vector3(boardPos.x, 0f, boardPos.z)));
            Anchor("Training Data", DataSpot, Facing(DataSpot - new Vector3(DataPos.x, 0f, DataPos.z)));
            Anchor("AI Core", new Vector3(0f, 0f, 1.4f), 0f);
            Anchor("Compute", new Vector3(5.2f, 0f, -1.2f), 80f);
            AddMission(_pattern, 1); // mission 1 lives on the data wall (anchor "Data Wall")
            AddMission<TrainPanel>(new TrainMission(), "Training Bench", new Vector3(6.4f, 1.75f, 2.6f), new Vector3(4.6f, 0f, 1.4f));
            Progress = 0.93f; yield return null;
            AddMission<QualityPanel>(new QualityMission(), "Data Quality Bench", new Vector3(-5.2f, 1.75f, -4.2f), new Vector3(-3.4f, 0f, -3.2f));
            Progress = 0.96f; yield return null;
            Briefing(new Vector3(2f, 1.55f, -4f), ArrivalLocal, new[] { "Data Wall", "Training Bench", "Data Quality Bench" });
            var gatePos = new Vector3(3.4f, 0f, -8.6f);
            ReturnGate(gatePos, Facing(ArrivalLocal - gatePos));
            Welcome(new Vector3(0f, 6.6f, 2.2f), 0f, "AI LAB", Major.Caption,
                "Data comes in, a model learns from it, and its predictions are tested. Start at the Data Wall on your left.");
            FinishStatic();
            Progress = 1f;
        }

        GameObject InfoTag(Transform parent, Vector3 pos, float yaw, string text)
        {
            var tag = MOFactory.Empty("Info tag", parent, pos);
            tag.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            MOUI.Panel(tag.transform, Vector3.zero, new Vector2(0.74f, 0.11f), 0.03f, MOUI.PanelBg);
            MOUI.Label(tag.transform, new Vector3(0f, 0f, MOUI.Z), text, 0.036f, Accent, TextAnchor.MiddleCenter, MOFont.Bold);
            return tag;
        }

        void BuildHall(Color violet)
        {
            var floor = MOFactory.Node("Floor", Static, Vector3.zero, new Vector3(Radius * 2f, 1f, Radius * 2f), MOMesh.Disc(72, 10f),
                MOMat.Lit(MOMat.Hex("#5d5a6c"), 0.82f, 0.4f, MOMat.Tex("deck_rep", true)));
            floor.name = "Floor";
            var ceil = MOFactory.Node("Ceiling", Static, new Vector3(0f, Height, 0f), new Vector3(Radius * 2f, 1f, Radius * 2f), MOMesh.Disc(72, 14f),
                MOMat.Lit(MOMat.Hex("#3a3746"), 0.2f, 0f, MOMat.Tex("ceil_rep", true)));
            ceil.transform.localRotation = Quaternion.Euler(180f, 0f, 0f);

            var wall = MOMat.Lit(MOMat.Hex("#57536a"), 0.35f, 0.15f, MOMat.Tex("wall_rep", true));
            var rib = MOMat.Lit(MOMat.Hex("#e3e0ea"), 0.55f, 0.2f);
            var glow = MOMat.Flat(violet);
            const int n = 48;
            float seg = 2f * Mathf.PI * Radius / n + 0.02f;
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / n;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var q = MOFactory.Node("Wall", Static, dir * Radius + Vector3.up * Height * 0.5f, new Vector3(seg, Height, 1f), MOMesh.Quad(seg / 1.2f, Height / 1.2f), wall);
                q.transform.localRotation = Quaternion.LookRotation(dir, Vector3.up);
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                var p0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * (Radius - 0.05f);
                var p1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * (Radius - 0.05f);
                MOFactory.Rod(Static, p0 + Vector3.up * 0.08f, p1 + Vector3.up * 0.08f, 0.04f, glow, "Floor light");
                MOFactory.Rod(Static, p0 + Vector3.up * (Height - 0.5f), p1 + Vector3.up * (Height - 0.5f), 0.05f, glow, "Cove light");
                if (i % 4 == 0)
                {
                    var r = MOFactory.Box(Static, dir * (Radius - 0.18f) + Vector3.up * Height * 0.5f, new Vector3(0.45f, Height, 0.3f), rib, "Rib");
                    r.transform.localRotation = Quaternion.LookRotation(dir, Vector3.up);
                }
            }
            // ceiling light ring
            MOFactory.Node("Ceiling ring", Static, new Vector3(0f, Height - 0.02f, 2f), Vector3.one, MOMesh.Annulus(4.2f, 4.5f, 72), MOMat.Glow(new Color(0.9f, 0.86f, 1f, 0.9f), null, 3005));
            MOFactory.Node("Floor ring", Static, new Vector3(0f, 0.005f, CorePos.z), Vector3.one, MOMesh.Annulus(2.5f, 2.62f, 72), MOMat.Glow(new Color(violet.r, violet.g, violet.b, 0.9f), null, 3005));
        }

        void BuildCore(Transform live, Color violet)
        {
            var white = MOMat.Lit(Color.white, 0.6f, 0.2f, MOMat.Tex("core_rep", true));
            var steel = MOMat.Lit(MOMat.Hex("#c9c6d2"), 0.65f, 0.7f);
            var dark = MOMat.Lit(MOMat.Hex("#1d1b26"), 0.5f, 0.6f);
            var bandMat = MOMat.Own(MOMat.Flat(violet));
            var spin = gameObject.AddComponent<CoreSpin>();
            _spin = spin;
            spin.Pulse = bandMat;
            spin.PulseColor = violet;

            // the bulkhead behind: a great round frame on the far wall
            var bulk = MOFactory.Empty("Bulkhead", Static, new Vector3(0f, CorePos.y, 9.9f)).transform;
            MOFactory.Node("Frame", bulk, Vector3.zero, Vector3.one, MOMesh.RoundedFrame(13.4f, 13.4f, 6.7f, 10.2f, 10.2f, 5.1f, 1.2f, 18), steel);
            MOFactory.Node("Back", bulk, new Vector3(0f, 0f, 0.55f), Vector3.one * 10.4f, MOMesh.Disc(64), dark).transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            MOFactory.Node("Frame light", bulk, new Vector3(0f, 0f, -0.62f), Vector3.one, MOMesh.RoundedFrame(10.5f, 10.5f, 5.25f, 10.2f, 10.2f, 5.1f, 0.06f, 18), MOMat.Flat(violet));
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                var block = MOFactory.Box(bulk, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 6f + new Vector3(0f, 0f, -0.7f), new Vector3(0.7f, 1.1f, 0.4f), dark, "Clamp");
                block.transform.localRotation = Quaternion.Euler(0f, 0f, i * 30f);
            }

            // pedestal under the core
            MOFactory.Cyl(Static, new Vector3(0f, 0.6f, CorePos.z), 2.4f, 1.2f, dark, "Pedestal");
            MOFactory.Node("Column", Static, new Vector3(0f, 1.6f, CorePos.z), new Vector3(1.4f, 1.6f, 1.4f), MOMesh.Frustum(0.6f, 32), steel);
            MOFactory.Cyl(Static, new Vector3(0f, 1.22f, CorePos.z), 2.42f, 0.05f, MOMat.Flat(violet), "Pedestal light");

            // the sphere with glowing bands at three latitudes
            MOFactory.Node("Core", Static, CorePos, Vector3.one * CoreD, MOMesh.Sphere(64, 32), white);
            float r = CoreD * 0.5f;
            foreach (float h in new[] { -0.55f, 0f, 0.55f })
            {
                float d = 2f * Mathf.Sqrt(r * r - h * h) + 0.03f;
                MOFactory.Node("~Band", live, CorePos + Vector3.up * h, new Vector3(d, 0.09f, d), MOMesh.Cylinder(64), bandMat);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a) * 0.82f, 0.32f * (i % 2 == 0 ? 1f : -1f), Mathf.Sin(a) * 0.82f).normalized;
                var pod = MOFactory.Ball(Static, CorePos + dir * r * 0.98f, 0.52f, steel, "Pod");
                pod.transform.localScale = new Vector3(0.62f, 0.62f, 0.62f);
            }
            var glowQuad = MOFactory.Quad(live, CorePos + new Vector3(0f, 0f, 0.6f), Vector2.one, MOMat.Glow(new Color(violet.r, violet.g, violet.b, 0.55f), MOMat.Tex("glow"), 2990), "Core glow");
            spin.Glow = glowQuad.transform;
            Kit.PointLight(live, CorePos + new Vector3(0f, 0f, -2.6f), violet, 2.4f, 10f);

            // turning rings around the core
            spin.RingA = Ring(live, "Ring A", 6.2f, 5.8f, 0.3f, steel, violet, Quaternion.identity);
            spin.RingB = Ring(live, "Ring B", 5.1f, 4.8f, 0.22f, steel, violet, Quaternion.Euler(0f, 90f, 0f));
            spin.RingC = Ring(live, "Ring C", 7.6f, 7.3f, 0.18f, steel, violet, Quaternion.Euler(18f, 0f, 0f));

            // cable bundles from the core to the bulkhead (violet, after the red bundles of the reference)
            var cable = MOMat.Lit(MOMat.Hex("#7a4fd1"), 0.55f, 0.2f);
            foreach (int side in new[] { -1, 1 })
            {
                for (int k = 0; k < 7; k++)
                {
                    float off = (k - 3) * 0.13f;
                    // from the back of the core (behind the rings) down and out to the bulkhead
                    var start = CorePos + new Vector3(side * r * 0.6f, off, r * 0.8f);
                    var mid = new Vector3(side * 2.2f, CorePos.y - 1.0f + off, 8.4f);
                    var end = new Vector3(side * 5.2f, CorePos.y + off * 2.2f - 0.3f, 9.3f);
                    MOFactory.Rod(Static, start, mid, 0.09f, cable, "Cable");
                    MOFactory.Rod(Static, mid, end, 0.09f, cable, "Cable");
                }
                var arm = MOFactory.Box(Static, new Vector3(side * 3.3f, CorePos.y + 0.2f, 7.9f), new Vector3(3.2f, 0.35f, 0.5f), steel, "Strut");
                arm.transform.localRotation = Quaternion.Euler(0f, side * 22f, 0f);
            }

            var info = InfoTag(live, new Vector3(0f, 1.45f, CorePos.z - 1.45f), 0f, "INFO  ·  The AI core");
            var card = new Vector3(1.3f, 1.55f, 2.6f);
            Inspectable(info, new Vector3(0.74f, 0.11f, 0.03f), Vector3.zero, "The AI core",
                "A symbol, not a real machine: it stands for a trained model — numbers learned from data that turn an input into a prediction. The working example is on the data wall.",
                card, Facing(new Vector3(0f, 0f, 1.4f) - card));
        }

        static Transform Ring(Transform parent, string name, float outer, float inner, float depth, Material body, Color violet, Quaternion tilt)
        {
            var holder = MOFactory.Empty(name, parent, CorePos).transform;
            holder.localRotation = tilt;
            var spinner = MOFactory.Empty("Spin", holder, Vector3.zero).transform;
            MOFactory.Node("Ring", spinner, Vector3.zero, Vector3.one, MOMesh.RoundedFrame(outer, outer, outer * 0.5f, inner, inner, inner * 0.5f, depth, 18), body);
            var light = MOMat.Flat(violet);
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f + 15f) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * ((outer + inner) * 0.25f);
                var seg = MOFactory.Box(spinner, p + new Vector3(0f, 0f, -depth * 0.5f - 0.01f), new Vector3(0.5f, 0.07f, 0.02f), light, "Ring light");
                seg.transform.localRotation = Quaternion.Euler(0f, 0f, i * 60f + 15f + 90f);
            }
            return spinner;
        }

        void BuildCrystals(Color violet)
        {
            var crystal = MOMat.Lit(MOMat.Hex("#b493ff"), 0.92f, 0.1f);
            var dark = MOMat.Lit(MOMat.Hex("#5b3f99"), 0.85f, 0.1f);
            var r = new System.Random(17);
            float[] angles = { 200f, 228f, 310f, 335f, 162f, 18f };
            foreach (float deg in angles)
            {
                float a = deg * Mathf.Deg2Rad;
                var center = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (Radius - 1.4f);
                for (int k = 0; k < 6; k++)
                {
                    float h = 0.7f + (float)r.NextDouble() * 1.9f;
                    var off = new Vector3(((float)r.NextDouble() - 0.5f) * 1.2f, 0f, ((float)r.NextDouble() - 0.5f) * 1.2f);
                    var c = MOFactory.Node("Crystal", Static, center + off + Vector3.up * h * 0.45f, new Vector3(0.32f, h, 0.32f) * (0.8f + (float)r.NextDouble() * 0.5f),
                        MOMesh.Frustum(0f, 6), k % 3 == 0 ? dark : crystal);
                    c.transform.localRotation = Quaternion.Euler(((float)r.NextDouble() - 0.5f) * 30f, (float)r.NextDouble() * 360f, ((float)r.NextDouble() - 0.5f) * 30f);
                }
                MOFactory.Node("Crystal glow", Static, center + Vector3.up * 0.01f, Vector3.one * 2.2f, MOMesh.Disc(32), MOMat.Glow(new Color(violet.r, violet.g, violet.b, 0.25f), MOMat.Tex("glow"), 3004));
            }
        }

        // --------------------------------------------------------------------------------------------- counters

        /// <summary>Two wall displays beside the core with live, simulated figures about AI agents and training.</summary>
        void BuildCounters(Transform live, Color violet)
        {
            var counters = gameObject.AddComponent<AgentCounters>();
            var lilac = MOMat.Hex("#e6dcff");
            for (int side = -1; side <= 1; side += 2)
            {
                float a = (90f - side * 48f) * Mathf.Deg2Rad;
                var pos = new Vector3(Mathf.Cos(a) * (Radius - 0.35f), 3.5f, Mathf.Sin(a) * (Radius - 0.35f));
                var root = MOFactory.Empty("Counter display", live, pos).transform;
                root.localRotation = Quaternion.Euler(0f, Facing(new Vector3(0f, 0f, -1f) - new Vector3(pos.x, 0f, pos.z)), 0f);
                MOFactory.Box(root, new Vector3(0f, 0f, 0.04f), new Vector3(3.26f, 1.86f, 0.06f), Kit.Plastic, "Bezel");
                MOFactory.Quad(root, Vector3.zero, new Vector2(3.2f, 1.8f), MOMat.Flat(MOMat.Hex("#08060f")), "Screen");
                float z = MOUI.Z * 2f;
                if (side < 0)
                {
                    MOUI.Label(root, new Vector3(-1.5f, 0.74f, z), "AI AGENTS ONLINE", 0.075f, violet, TextAnchor.MiddleLeft, MOFont.Mono);
                    var big = MOUI.Label(root, new Vector3(-1.5f, 0.42f, z), "", 0.36f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
                    counters.AddRising(big, 1284377, 23, 18, "N0");
                    MOUI.Rule(root, new Vector3(0f, 0.12f, z), 3f, MOMat.Hex("#2a2240"), 0.006f);
                    Row(root, counters, -0.08f, "Tasks completed today", 48201553, 412, 140, "N0", "", lilac);
                    Row(root, counters, -0.32f, "Messages answered by agents", 9734210, 96, 40, "N0", "", lilac);
                    Wander(root, counters, -0.56f, "Agents waiting for a person to approve", 1906, 140, "N0", "", lilac);
                }
                else
                {
                    MOUI.Label(root, new Vector3(-1.5f, 0.74f, z), "TRAINING IN PROGRESS", 0.075f, violet, TextAnchor.MiddleLeft, MOFont.Mono);
                    Row(root, counters, 0.5f, "Training step", 14220, 10, 3, "N0", "", lilac);
                    Row(root, counters, 0.26f, "Data processed", 812.40, 0.07, 0.03, "N2", " TB", lilac);
                    Wander(root, counters, 0.02f, "Predictions per second", 52000, 6000, "N0", "", lilac);
                    MOUI.Label(root, new Vector3(-1.5f, -0.22f, z), "Training loss (lower is better)", 0.045f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Body);
                    MOFactory.Quad(root, new Vector3(0f, -0.56f, MOUI.Z), new Vector2(3f, 0.5f), MOMat.Flat(MOMat.Hex("#110c1e")), "Chart");
                    var line = MOFactory.Line(root, violet, 0.012f, false, 3080);
                    counters.SetChart(line, new Vector2(-1.45f, -0.8f), new Vector2(2.9f, 0.46f));
                }
                MOUI.Label(root, new Vector3(1.5f, -0.86f, z), "Simulated counters for this exhibit, not real-world data", 0.03f, MOUI.Faint, TextAnchor.MiddleRight, MOFont.Body);
                Kit.PointLight(live, pos + new Vector3(-pos.x, 0f, -pos.z).normalized * 1.6f, violet, 0.8f, 4f);
            }
        }

        static void Row(Transform root, AgentCounters counters, float y, string name, double start, double rate, double jitter, string format, string suffix, Color color)
        {
            MOUI.Label(root, new Vector3(-1.5f, y, MOUI.Z * 2f), name, 0.06f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Body);
            var value = MOUI.Label(root, new Vector3(1.5f, y, MOUI.Z * 2f), "", 0.09f, color, TextAnchor.MiddleRight, MOFont.Display);
            counters.AddRising(value, start, rate, jitter, format, suffix);
        }

        static void Wander(Transform root, AgentCounters counters, float y, string name, double center, double range, string format, string suffix, Color color)
        {
            MOUI.Label(root, new Vector3(-1.5f, y, MOUI.Z * 2f), name, 0.06f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Body);
            var value = MOUI.Label(root, new Vector3(1.5f, y, MOUI.Z * 2f), "", 0.09f, color, TextAnchor.MiddleRight, MOFont.Display);
            counters.AddWandering(value, center, range, format, suffix);
        }

        // ---------------------------------------------------------------------------------------------- dataset

        void BuildDataset(Transform live, Vector3 pos)
        {
            var root = MOFactory.Empty("Dataset viewer", live, pos).transform;
            var look = DataSpot - new Vector3(pos.x, 0f, pos.z);
            root.localRotation = Quaternion.Euler(0f, Facing(look), 0f);
            MOFactory.Box(root, new Vector3(0f, -1.0f, 0.12f), new Vector3(0.12f, 1.5f, 0.12f), Kit.Steel, "Stand");
            MOFactory.Box(root, new Vector3(0f, 0f, 0.03f), new Vector3(2.06f, 1.36f, 0.05f), Kit.Plastic, "Bezel");
            MOFactory.Quad(root, Vector3.zero, new Vector2(2f, 1.3f), MOMat.Flat(MOMat.Hex("#07070f")), "Screen");
            float z = MOUI.Z * 2f;
            MOUI.Label(root, new Vector3(-0.95f, 0.585f, z), "TRAINING DATA", 0.05f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            MOUI.Label(root, new Vector3(0.95f, 0.585f, z), PatternData.Training.Length + " fictional emails, labelled by people", 0.028f, MOUI.Dim, TextAnchor.MiddleRight, MOFont.Body);
            MOUI.Label(root, new Vector3(-0.95f, 0.5f, z), "  #   SUBJECT                               LINKS  CAPS   LABEL", 0.026f, MOUI.Faint, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < RowsPerPage; i++)
                _dataRows.Add(MOUI.Label(root, new Vector3(-0.95f, 0.43f - i * 0.07f, z), "", 0.029f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Mono));
            _dataPage = MOUI.Label(root, new Vector3(-0.95f, -0.56f, z), "", 0.026f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Body);
            MOUI.Button(root, new Vector3(0.77f, -0.56f, z), new Vector2(0.36f, 0.09f), "Next Page", () => { _page = (_page + 1) % Pages; App.Audio.Click(); ShowPage(); }, Accent, false, 0.026f);
            ShowPage();
        }

        static int Pages { get { return (PatternData.Training.Length + RowsPerPage - 1) / RowsPerPage; } }

        void ShowPage()
        {
            for (int i = 0; i < _dataRows.Count; i++)
            {
                int n = _page * RowsPerPage + i;
                if (n >= PatternData.Training.Length) { _dataRows[i].Set(""); continue; }
                var s = PatternData.Training[n];
                string subject = s.Subject.Length > 34 ? s.Subject.Substring(0, 33) + "…" : s.Subject;
                _dataRows[i].Set((n + 1).ToString("00").PadLeft(3) + "   " + subject.PadRight(35) + s.Links.ToString().PadLeft(4) + s.Caps.ToString().PadLeft(6) + "   " + PatternData.Classes[s.Label].ToLowerInvariant());
                _dataRows[i].Color = s.Label == 1 ? MOMat.Hex("#ff9cbf") : MOMat.Hex("#a9dcff");
            }
            _dataPage.Set("Page " + (_page + 1) + " of " + Pages + ".  The model never sees the 8 test emails during training.");
        }

        // ------------------------------------------------------------------------------------------------ robot

        /// <summary>A guide robot (stylised display model built from simple shapes), facing the room.</summary>
        void BuildRobot(Transform live, Vector3 pos, float yaw)
        {
            var root = MOFactory.Empty("Guide robot", live, pos).transform;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f); // the robot's front is its local +Z
            var shell = MOMat.Lit(MOMat.Hex("#eef0f5"), 0.85f, 0.25f);
            var joint = MOMat.Lit(MOMat.Hex("#24262e"), 0.6f, 0.6f);
            var glow = MOMat.Flat(Accent);
            var visor = MOMat.Lit(MOMat.Hex("#0d0f16"), 0.95f, 0.3f);

            MOFactory.Box(root, new Vector3(0f, 0.98f, 0f), new Vector3(0.34f, 0.16f, 0.22f), joint, "Pelvis");
            var torso = MOFactory.Empty("Torso", root, new Vector3(0f, 1.08f, 0f)).transform;
            MOFactory.Cyl(torso, new Vector3(0f, 0.08f, 0f), 0.22f, 0.18f, joint, "Waist");
            MOFactory.Node("Chest", torso, new Vector3(0f, 0.33f, 0f), new Vector3(0.46f, 0.36f, 0.28f), MOMesh.Frustum(1.3f, 16), shell);
            MOFactory.Box(torso, new Vector3(0f, 0.36f, 0.165f), new Vector3(0.09f, 0.12f, 0.02f), glow, "Chest light");
            MOFactory.Cyl(torso, new Vector3(0f, 0.55f, 0f), 0.08f, 0.12f, joint, "Neck");
            var head = MOFactory.Empty("Head", torso, new Vector3(0f, 0.68f, 0f)).transform;
            var skull = MOFactory.Ball(head, Vector3.zero, 1f, shell, "Skull");
            skull.transform.localScale = new Vector3(0.22f, 0.26f, 0.25f);
            var face = MOFactory.Ball(head, new Vector3(0f, -0.01f, 0.05f), 1f, visor, "Visor");
            face.transform.localScale = new Vector3(0.18f, 0.12f, 0.17f);
            MOFactory.Box(head, new Vector3(0f, 0f, 0.136f), new Vector3(0.1f, 0.016f, 0.01f), glow, "Eyes");

            for (int sx = -1; sx <= 1; sx += 2)
            {
                var sh = new Vector3(sx * 0.29f, 1.55f, 0f);
                var el = new Vector3(sx * 0.32f, 1.27f, 0.02f);
                var wr = new Vector3(sx * 0.31f, 1.0f, 0.1f);
                MOFactory.Ball(root, sh, 0.15f, shell, "Shoulder");
                MOFactory.Rod(root, sh, el, 0.1f, shell, "Upper arm");
                MOFactory.Ball(root, el, 0.08f, joint, "Elbow");
                MOFactory.Rod(root, el, wr, 0.085f, shell, "Forearm");
                MOFactory.Box(root, (el + wr) * 0.5f + new Vector3(sx * 0.045f, 0f, 0f), new Vector3(0.008f, 0.12f, 0.02f), glow, "Arm light");
                MOFactory.Ball(root, wr + new Vector3(0f, -0.06f, 0f), 0.09f, joint, "Hand");
                var hip = new Vector3(sx * 0.11f, 0.94f, 0f);
                var knee = new Vector3(sx * 0.12f, 0.52f, 0.03f);
                var ankle = new Vector3(sx * 0.12f, 0.1f, 0f);
                MOFactory.Rod(root, hip, knee, 0.14f, shell, "Thigh");
                MOFactory.Ball(root, knee, 0.1f, joint, "Knee");
                MOFactory.Rod(root, knee, ankle, 0.11f, shell, "Shin");
                MOFactory.Box(root, knee + new Vector3(0f, -0.2f, 0.06f), new Vector3(0.02f, 0.14f, 0.008f), glow, "Shin light");
                MOFactory.Box(root, new Vector3(sx * 0.12f, 0.035f, 0.04f), new Vector3(0.12f, 0.07f, 0.24f), joint, "Foot");
            }
            Kit.Shadow(new KitContext { Static = Static }, pos, new Vector2(0.9f, 0.9f));

            var idle = root.gameObject.AddComponent<RobotIdle>();
            idle.Head = head;
            idle.Torso = torso;
            idle.Cam = App.Rig.Cam;

            var hit = MOFactory.Empty("Robot hit", root, new Vector3(0f, 0.95f, 0f));
            var card = pos + new Vector3(-0.9f, 1.55f, -0.7f);
            Inspectable(hit, new Vector3(0.7f, 1.9f, 0.5f), Vector3.zero, "Guide robot",
                "Robots combine several kinds of AI: seeing (computer vision), deciding what to do, and controlling movement. This one is a display model; the AI you can test is on the data wall.",
                card, Facing(new Vector3(0.5f, 0f, -2f) - card));
        }

        // ----------------------------------------------------------------------------------------- lifecycle

        public override void ResetActivity()
        {
            if (_board != null) _board.ResetExercise();
            _page = 0;
            if (_dataRows.Count > 0) ShowPage();
        }

        /// <summary>A model was really trained or compared: the core and its rings respond for a moment.</summary>
        public void Pulse()
        {
            if (_spin != null) _spin.Boost = 1f;
            App.Audio.PowerUp();
        }

        protected override void OnCleared()
        {
            _board = null; _pattern = null; _spin = null;
            _dataRows.Clear();
            _dataPage = null;
            foreach (var c in GetComponents<MonoBehaviour>())
                if (c is KitBlinker || c is CoreSpin || c is AgentCounters) Destroy(c);
        }
    }
}

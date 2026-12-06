using System.Collections;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>Quiet idle life for the seated analyst: breathing, a slight head movement, small typing motions.</summary>
    public class AnalystIdle : MonoBehaviour
    {
        public Transform Upper, Head, ForeLeft, ForeRight;
        float _t;

        void Update()
        {
            if (MOTween.ReducedMotion) return;
            _t += Time.deltaTime;
            if (Upper != null) Upper.localScale = new Vector3(1f, 1f + 0.006f * Mathf.Sin(_t * 1.3f), 1f + 0.01f * Mathf.Sin(_t * 1.3f));
            if (Head != null) Head.localRotation = Quaternion.Euler(2f * Mathf.Sin(_t * 0.31f), 5f * Mathf.Sin(_t * 0.23f), 0f);
            if (ForeLeft != null) ForeLeft.localRotation = Quaternion.Euler(1.6f * Mathf.Sin(_t * 9f) * Mathf.Max(0f, Mathf.Sin(_t * 0.7f)), 0f, 0f);
            if (ForeRight != null) ForeRight.localRotation = Quaternion.Euler(1.6f * Mathf.Sin(_t * 8.1f + 1f) * Mathf.Max(0f, Mathf.Sin(_t * 0.7f + 0.4f)), 0f, 0f);
        }
    }

    /// <summary>
    /// CYBER AND INFORMATION SECURITY — the security operations lab. Graphite room, emerald-cyan light, an operations
    /// wall of screens, equipment racks, operator desks, and the analyst's station: a seated analyst in a black hoodie
    /// at six monitors. Selecting the station opens Console Mode with the Decode the Message activity.
    /// The analyst is a clearly simple placeholder figure built from primitives (a rigged character model is a
    /// production asset still to be added).
    /// </summary>
    public class CyberLab : WorldBase
    {
        const float RoomW = 14f, RoomD = 9f, RoomH = 3.4f;
        static readonly Vector3 SeatLocal = new Vector3(0f, 0f, -0.35f);
        static readonly Vector3 StationLocal = new Vector3(0f, 0f, -0.6f);

        static readonly Color TileOnline = MOMat.Hex("#16312e");
        readonly System.Collections.Generic.List<Material> _tileMats = new System.Collections.Generic.List<Material>();
        readonly System.Collections.Generic.List<MOLabel> _tileTexts = new System.Collections.Generic.List<MOLabel>();
        IncidentMission _incident;
        SecurityConsole _console;
        GameObject _analyst, _chair, _prompt, _stationHit;
        bool _inConsole, _switching;
        Vector3 _beforePos;
        float _beforeYaw;

        public override IEnumerator BuildSteps()
        {
            ArrivalLocal = new Vector3(0f, 0f, -3.2f);
            PreviewLocal = new Vector3(0f, 1.62f, -3.7f);
            Lighting = new LightProfile(new Vector3(0.1f, -1f, 0.45f), new Color(0.62f, 0.86f, 0.86f), 0.38f, new Color(0.075f, 0.11f, 0.125f),
                MOMat.Hex("#071013"), 2.5f, 24f);
            Grade = MOGrade.Cyber;
            var teal = MOMat.Hex("#2fe0b5");
            var cyan = MOMat.Hex("#38c8ff");

            Static = Section("Static");
            var live = Section("Live");
            var ctx = new KitContext { Static = Static, Live = live, Blinker = gameObject.AddComponent<KitBlinker>(), Led = teal };

            // --- room ------------------------------------------------------------------------------------------
            Kit.Room(ctx, RoomW, RoomD, RoomH, MOMat.Hex("#4b525c"), MOMat.Hex("#646b76"), MOMat.Hex("#353a42"));
            for (int ix = -1; ix <= 1; ix += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                    Kit.CeilingPanel(ctx, new Vector3(ix * 2.4f, RoomH - 0.01f, iz * 1.8f - 0.6f), Vector2.one * 0.22f, new Color(0.75f, 0.95f, 0.92f), iz < 0 ? 0.9f : 0f, 6f);
            // floor guide lines toward the operations wall, as in a real operations room
            for (int sx = -1; sx <= 1; sx += 2)
                Kit.Strip(Static, new Vector3(sx * 1.75f, 0.004f, -RoomD * 0.5f + 0.2f), new Vector3(sx * 1.75f, 0.004f, RoomD * 0.5f - 0.6f), teal * 0.8f, 0.03f);
            Kit.Strip(Static, new Vector3(-RoomW * 0.5f + 0.1f, RoomH - 0.14f, RoomD * 0.5f - 0.03f), new Vector3(RoomW * 0.5f - 0.1f, RoomH - 0.14f, RoomD * 0.5f - 0.03f), teal, 0.025f);
            Kit.PointLight(live, new Vector3(0f, 2.1f, 3.4f), teal, 1.5f, 6.5f);
            Kit.PointLight(live, new Vector3(0f, 1.25f, 1.25f), cyan, 1.6f, 3.4f);
            Progress = 0.15f; yield return null;

            // --- operations wall -------------------------------------------------------------------------------
            float wallZ = RoomD * 0.5f - 0.05f;
            Kit.WallScreen(Static, new Vector3(0f, 2.05f, wallZ), 0f, new Vector2(2.9f, 1.63f), "screen_map_sec");
            Kit.WallScreen(Static, new Vector3(-2.3f, 2.47f, wallZ), 0f, new Vector2(1.4f, 0.79f), "screen_chart_sec");
            Kit.WallScreen(Static, new Vector3(-2.3f, 1.63f, wallZ), 0f, new Vector2(1.4f, 0.79f), "screen_logs_sec");
            Kit.WallScreen(Static, new Vector3(2.3f, 2.47f, wallZ), 0f, new Vector2(1.4f, 0.79f), "screen_chart_sec2");
            Kit.WallScreen(Static, new Vector3(2.3f, 1.63f, wallZ), 0f, new Vector2(1.4f, 0.79f), "screen_code_sec");
            MOUI.Label(live, new Vector3(0f, 3.27f, wallZ - 0.02f), "SECURITY OPERATIONS   ·   TRAINING SIMULATION", 0.085f, teal, TextAnchor.MiddleCenter, MOFont.Mono);
            // six workstation status tiles above the wall: they follow the incident mission
            for (int i = 0; i < 6; i++)
            {
                var m = MOMat.Own(MOMat.Flat(TileOnline));
                _tileMats.Add(m);
                var pos = new Vector3(-2.4f + i * 0.96f, 3.05f, wallZ - 0.02f);
                MOFactory.Node("~Workstation tile", live, pos, Vector3.one, MOMesh.RoundedRect(0.9f, 0.2f, 0.04f), m);
                _tileTexts.Add(MOUI.Label(live, pos + new Vector3(0f, 0f, MOUI.Z), "", 0.05f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Bold));
            }
            Progress = 0.3f; yield return null;

            // --- racks: two at the entrance like a real operations room, two in the back corners ------------------
            var unitsA = new[] { "bl", "s2a", "s1", "sw", "pp", "s2b", "bl", "s1", "s2a", "sw" };
            var unitsB = new[] { "bl", "sw", "pp", "sw", "pp", "s1", "s2b", "bl", "s2a", "s1" };
            Kit.Rack(ctx, new Vector3(-6.3f, 0f, -1.7f), Facing(Vector3.right), unitsA);
            Kit.Rack(ctx, new Vector3(6.3f, 0f, -1.7f), Facing(Vector3.left), unitsB);
            Kit.Rack(ctx, new Vector3(-6.3f, 0f, 3.2f), Facing(Vector3.right), unitsB);
            Kit.Rack(ctx, new Vector3(6.3f, 0f, 3.2f), Facing(Vector3.left), unitsA);
            Kit.Window(Static, new Vector3(-RoomW * 0.5f + 0.06f, 1.95f, 0.75f), Facing(Vector3.right), new Vector2(4f, 2.1f), "city_night", 4);
            Kit.Window(Static, new Vector3(RoomW * 0.5f - 0.06f, 1.95f, 0.75f), Facing(Vector3.left), new Vector2(4f, 2.1f), "city_night", 4);
            Kit.Dust(live, new Vector3(0f, 1.6f, 0.5f), new Vector3(RoomW - 1f, 2.8f, RoomD - 1f), new Color(0.75f, 1f, 0.95f, 0.22f), 22f);
            Progress = 0.45f; yield return null;

            // --- the analyst's station: six monitors, keyboard, the seated analyst --------------------------------
            var station = Kit.Desk(ctx, new Vector3(0f, 0f, 1.5f), 0f, 2.6f, 0.85f);
            string[] low = { "screen_logs_sec", "screen_code_sec", "screen_chart_sec" };
            string[] high = { "screen_chart_sec2", "screen_map_sec", "screen_logs_sec" };
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.6f, yaw = (i - 1) * -13f, zz = 0.2f - Mathf.Abs(i - 1) * 0.07f;
                Kit.Monitor(station, new Vector3(x, 0.74f, zz), yaw, 0.56f, low[i]);
                Kit.WallScreen(station, new Vector3(x, 0.74f + 0.13f + 0.1575f + 0.345f, zz + 0.012f), yaw, new Vector2(0.56f, 0.315f), high[i]);
                MOFactory.Box(station, new Vector3(x, 0.74f + 0.5f, zz + 0.06f), new Vector3(0.04f, 1f, 0.03f), Kit.Plastic, "Monitor arm");
            }
            Kit.Keyboard(station, new Vector3(0f, 0.74f, -0.2f), 0f);
            Kit.Mouse(station, new Vector3(0.36f, 0.74f, -0.2f), 0f);
            MOFactory.Box(station, new Vector3(-0.62f, 0.76f, -0.16f), new Vector3(0.16f, 0.04f, 0.2f), Kit.Plastic, "Desk phone");

            _chair = Kit.Chair(live, new Vector3(0f, 0f, 0.78f), 0f).gameObject;
            _analyst = BuildAnalyst(live, new Vector3(0f, 0f, 0.78f));

            // one selectable area covers the analyst and the workstation
            var hit = MOFactory.Empty("Analyst station", live, new Vector3(0f, 0.95f, 1.15f));
            MOFactory.Hit(hit, new Vector3(2.4f, 1.6f, 1.3f));
            var target = hit.AddComponent<MOTarget>();
            target.HoverScale = 1f;
            target.OnHover = on => { if (_prompt != null) _prompt.SetActive(on && !_inConsole); };
            target.OnPress = EnterConsole;
            _stationHit = hit;

            _prompt = MOFactory.Empty("Prompt", live, new Vector3(0f, 2.02f, 0.75f));
            MOUI.Card(_prompt.transform, Vector3.zero, new Vector2(1.1f, 0.24f), 0.04f, MOUI.PanelBg, teal);
            MOUI.Label(_prompt.transform, new Vector3(0f, 0.045f, MOUI.Z * 2f), "Take the Analyst Seat", 0.06f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Display);
            MOUI.Label(_prompt.transform, new Vector3(0f, -0.055f, MOUI.Z * 2f), "Bonus activity: decode a message", 0.036f, teal, TextAnchor.MiddleCenter, MOFont.Body);
            _prompt.SetActive(false);
            Progress = 0.7f; yield return null;

            // --- console (opens in front of the monitors, at a comfortable distance from the seat) ----------------
            var consoleRoot = MOFactory.Empty("Security console", transform, new Vector3(0f, 1.52f, 1.32f));
            _console = consoleRoot.AddComponent<SecurityConsole>();
            _console.Build(App, Accent, ExitConsole);
            consoleRoot.SetActive(false);
            Progress = 0.85f; yield return null;

            // --- stations, way home, welcome, inspectable equipment -----------------------------------------------
            Anchor("Entrance", ArrivalLocal, 0f);
            Anchor("Analyst Station", StationLocal, 0f);
            Anchor("Operations Wall", new Vector3(2f, 0f, 2.9f), -22f);
            AddMission<PhishingPanel>(new PhishingMission(), "Mail Desk", new Vector3(-4.7f, 1.75f, 1.3f), new Vector3(-3.1f, 0f, -0.2f));
            Progress = 0.9f; yield return null;
            AddMission<AccessPanel>(new AccessMission(), "Access Control", new Vector3(4.7f, 1.75f, 1.3f), new Vector3(3.1f, 0f, -0.2f));
            Progress = 0.94f; yield return null;
            _incident = new IncidentMission();
            AddMission<IncidentPanel>(_incident, "Incident Desk", new Vector3(-4.9f, 1.75f, -2.9f), new Vector3(-2.9f, 0f, -2f));
            ShowIncident(_incident);
            Briefing(new Vector3(1.9f, 1.55f, -1.9f), ArrivalLocal, new[] { "Mail Desk", "Access Control", "Incident Desk" });
            var gatePos = new Vector3(2.7f, 0f, -3.8f);
            ReturnGate(gatePos, Facing(ArrivalLocal - gatePos));
            Welcome(new Vector3(0f, 2.95f, 0.3f), 0f, "SECURITY LAB", Major.Caption,
                "Analysts watch, investigate and respond. Start at the Mail Desk on your left.");

            var wallInfo = InfoTag(live, new Vector3(0f, 1.13f, wallZ - 0.03f), 0f, "INFO  ·  Operations wall");
            var wallCard = new Vector3(0.7f, 1.5f, 3.75f);
            Inspectable(wallInfo, new Vector3(0.74f, 0.11f, 0.03f), Vector3.zero, "Operations wall",
                "A shared picture of the systems being protected: where alerts come from, how many, and what is being done. Everything shown here is simulated.",
                wallCard, Facing(new Vector3(2f, 0f, 2.9f) - wallCard));
            var rackInfo = InfoTag(live, new Vector3(-5.82f, 2.12f, -1.7f), Facing(Vector3.right), "INFO  ·  Security equipment");
            var rackCard = new Vector3(-5.6f, 1.45f, -0.75f);
            Inspectable(rackInfo, new Vector3(0.74f, 0.11f, 0.03f), Vector3.zero, "Security equipment",
                "Racks like these hold firewalls, log collectors and servers. Logs from every system are gathered here so unusual activity can be noticed.",
                rackCard, Facing(new Vector3(-2.9f, 0f, -2f) - rackCard));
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

        /// <summary>
        /// The seated analyst, seen mostly from behind as in the reference: black hoodie with the hood up, shoulders
        /// hunched toward the screens, hands on the keyboard, lit from the front by the monitors so the figure reads
        /// as a silhouette. Built from rounded shapes (no rigged character model is available here).
        /// Built for the chair at <paramref name="chairPos"/>, facing +Z toward the monitors.
        /// </summary>
        GameObject BuildAnalyst(Transform parent, Vector3 chairPos)
        {
            var root = MOFactory.Empty("Analyst", parent, chairPos);
            var t = root.transform;
            var hoodie = MOMat.Lit(MOMat.Hex("#0b0c0f"), 0.12f, 0f);
            var trousers = MOMat.Lit(MOMat.Hex("#121419"), 0.15f, 0f);
            var shoe = MOMat.Lit(MOMat.Hex("#18191d"), 0.35f, 0f);
            var skin = MOMat.Lit(MOMat.Hex("#3d302a"), 0.3f, 0f);
            var shadow = MOMat.Flat(MOMat.Hex("#010102"));

            // seated legs
            Oval(t, new Vector3(0f, 0.53f, -0.02f), new Vector3(0.38f, 0.17f, 0.32f), trousers, "Seat");
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var hip = new Vector3(sx * 0.1f, 0.53f, 0f);
                var knee = new Vector3(sx * 0.12f, 0.55f, 0.43f);
                var ankle = new Vector3(sx * 0.11f, 0.1f, 0.47f);
                Limb(t, hip, knee, 0.16f, 0.82f, trousers, "Thigh");
                Oval(t, knee, new Vector3(0.125f, 0.12f, 0.125f), trousers, "Knee");
                Limb(t, knee, ankle, 0.115f, 0.78f, trousers, "Shin");
                Oval(t, ankle + new Vector3(0f, -0.045f, 0.06f), new Vector3(0.105f, 0.08f, 0.26f), shoe, "Shoe");
            }

            // upper body, leaning toward the screens
            var upper = MOFactory.Empty("Upper", t, new Vector3(0f, 0.58f, -0.06f)).transform;
            upper.localRotation = Quaternion.Euler(15f, 0f, 0f);
            MOFactory.Node("Torso", upper, new Vector3(0f, 0.25f, 0f), new Vector3(0.36f, 0.5f, 0.24f), MOMesh.Frustum(1.22f, 24), hoodie);
            Oval(upper, new Vector3(0f, 0.43f, -0.035f), new Vector3(0.46f, 0.3f, 0.3f), hoodie, "Upper back");
            Oval(upper, new Vector3(0f, 0.08f, -0.01f), new Vector3(0.37f, 0.2f, 0.27f), hoodie, "Waistband");
            for (int sx = -1; sx <= 1; sx += 2)
                Oval(upper, new Vector3(sx * 0.2f, 0.47f, 0f), new Vector3(0.18f, 0.16f, 0.19f), hoodie, "Shoulder");
            MOFactory.Node("Hood drape", upper, new Vector3(0f, 0.56f, -0.025f), new Vector3(0.36f, 0.15f, 0.3f), MOMesh.Frustum(0.6f, 24), hoodie);

            var head = MOFactory.Empty("Head", upper, new Vector3(0f, 0.7f, 0.02f)).transform;
            head.localRotation = Quaternion.Euler(6f, 0f, 0f);
            Oval(head, new Vector3(0f, 0.03f, -0.015f), new Vector3(0.255f, 0.29f, 0.3f), hoodie, "Hood");
            Oval(head, new Vector3(0f, -0.07f, -0.085f), new Vector3(0.25f, 0.22f, 0.2f), hoodie, "Hood back");
            var peak = MOFactory.Node("Hood peak", head, new Vector3(0f, 0.16f, 0.025f), new Vector3(0.13f, 0.09f, 0.13f), MOMesh.Frustum(0f, 16), hoodie);
            peak.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            var opening = MOFactory.Node("Hood opening", head, new Vector3(0f, -0.005f, 0.131f), new Vector3(0.17f, 1f, 0.2f), MOMesh.Disc(24), shadow);
            opening.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Oval(head, new Vector3(0f, -0.085f, 0.1f), new Vector3(0.09f, 0.06f, 0.07f), skin, "Chin");

            var idle = root.AddComponent<AnalystIdle>();
            idle.Upper = upper;
            idle.Head = head;

            // arms in the chair's space so the hands land on the keyboard
            for (int sx = -1; sx <= 1; sx += 2)
            {
                var shoulder = new Vector3(sx * 0.21f, 1.03f, 0.07f);
                var elbow = new Vector3(sx * 0.27f, 0.86f, 0.3f);
                var wrist = new Vector3(sx * 0.13f, 0.8f, 0.49f);
                Limb(t, shoulder, elbow, 0.135f, 0.85f, hoodie, "Upper arm");
                Oval(t, elbow, new Vector3(0.12f, 0.12f, 0.12f), hoodie, "Elbow");
                var fore = MOFactory.Empty("Forearm", t, elbow).transform;
                Limb(fore, Vector3.zero, wrist - elbow, 0.115f, 0.78f, hoodie, "Sleeve");
                Oval(fore, wrist - elbow + new Vector3(0f, -0.012f, 0.045f), new Vector3(0.08f, 0.045f, 0.1f), skin, "Hand");
                if (sx < 0) idle.ForeLeft = fore; else idle.ForeRight = fore;
            }
            return root;
        }

        static GameObject Oval(Transform parent, Vector3 pos, Vector3 size, Material mat, string name)
        {
            return MOFactory.Node(name, parent, pos, size, MOMesh.Sphere(24, 12), mat);
        }

        /// <summary>A tapered limb from <paramref name="from"/> (diameter <paramref name="thick"/>) to <paramref name="to"/>.</summary>
        static GameObject Limb(Transform parent, Vector3 from, Vector3 to, float thick, float taper, Material mat, string name)
        {
            var dir = to - from;
            var go = MOFactory.Node(name, parent, (from + to) * 0.5f, new Vector3(thick, dir.magnitude, thick), MOMesh.Frustum(taper, 16), mat);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
            return go;
        }

        // ------------------------------------------------------------------------------------------ console mode

        void EnterConsole()
        {
            if (_inConsole || _switching || _console == null) return;
            StartCoroutine(SwitchConsole(true));
        }

        void ExitConsole()
        {
            if (!_inConsole || _switching) return;
            if (!gameObject.activeInHierarchy) { ApplyConsole(false); return; }
            StartCoroutine(SwitchConsole(false));
        }

        IEnumerator SwitchConsole(bool open)
        {
            _switching = true;
            App.Audio.Whoosh();
            yield return App.Rig.FadeTo(1f, 0.2f);
            ApplyConsole(open);
            yield return App.Rig.FadeTo(0f, 0.25f);
            _switching = false;
        }

        /// <summary>
        /// Opens or closes Console Mode in one step. The analyst and chair step aside so the visitor never intersects
        /// them; turning and anchors are suspended while typing; closing restores exactly where the visitor was.
        /// Head tracking is never touched.
        /// </summary>
        void ApplyConsole(bool open)
        {
            _inConsole = open;
            var rig = App.Rig;
            _analyst.SetActive(!open);
            _chair.SetActive(!open);
            _prompt.SetActive(false);
            _stationHit.SetActive(!open); // its hit area would otherwise stand between the visitor and the console
            HideCard();
            if (open)
            {
                _beforePos = rig.HomePosition;
                _beforeYaw = rig.HomeYaw;
                SetAnchorsVisible(false);
                rig.Locomotion = false;
                rig.Typing = true;
                rig.Place(transform.TransformPoint(SeatLocal), 0f);
                _console.Open();
            }
            else
            {
                _console.Close();
                rig.Locomotion = true;
                rig.Typing = false;
                SetAnchorsVisible(true);
                if (App.CurrentWorld == this) rig.Place(_beforePos, _beforeYaw);
            }
        }

        public override void OnEnter()
        {
            base.OnEnter();
            _switching = false;
        }

        public override void OnExit()
        {
            if (_inConsole) ApplyConsole(false);
            _switching = false;
            base.OnExit();
        }

        /// <summary>The wall tiles follow the incident: who is online, who is isolated, who has been cleaned.</summary>
        public void ShowIncident(IncidentMission m)
        {
            for (int i = 0; i < _tileMats.Count && i < m.Hosts.Count; i++)
            {
                var h = m.Hosts[i];
                _tileMats[i].color = h.Isolated ? MOMat.Hex("#7a5a12") : h.State == HostState.Cleaned ? MOMat.Hex("#1f6b3c") : TileOnline;
                _tileTexts[i].Set(h.Name + (h.Isolated ? "  ISOLATED" : h.State == HostState.Cleaned ? "  cleaned" : "  online"));
            }
        }

        public override void ResetActivity()
        {
            if (_console != null) _console.ResetExercise();
            if (_incident != null) ShowIncident(_incident);
        }

        protected override void OnCleared()
        {
            _console = null; _analyst = null; _chair = null; _prompt = null; _stationHit = null; _incident = null;
            _tileMats.Clear(); _tileTexts.Clear();
            _inConsole = false; _switching = false;
            var blinker = GetComponent<KitBlinker>();
            if (blinker != null) Destroy(blinker);
        }
    }
}

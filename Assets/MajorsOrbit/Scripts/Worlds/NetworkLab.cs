using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// NETWORK COMPUTING — the network laboratory. A believable lab room: three equipment racks, a bench with a
    /// router and two switches whose ports face the visitor, two PCs, real cable runs, and the topology trainer on
    /// the main display. The bench and the display share one model: plug a cable on the screen and the same cable
    /// appears between the physical ports; select a device in either place and both light up.
    /// </summary>
    public class NetworkLab : WorldBase
    {
        const float RoomW = 9f, RoomD = 8f, RoomH = 3.2f;
        const float BenchH = 0.92f, DeviceZ = 1.9f;

        TopologyScreen _screen;
        Transform _cables;
        readonly Dictionary<string, Vector3> _port = new Dictionary<string, Vector3>();      // interface id -> local position
        readonly Dictionary<string, GameObject> _highlight = new Dictionary<string, GameObject>();
        string _selected, _packetDevice;

        public override IEnumerator BuildSteps()
        {
            ArrivalLocal = new Vector3(0f, 0f, -2.6f);
            PreviewLocal = new Vector3(0f, 1.62f, -3.2f);
            Lighting = new LightProfile(new Vector3(0.15f, -1f, 0.4f), new Color(0.78f, 0.86f, 1f), 0.75f, new Color(0.18f, 0.22f, 0.3f),
                MOMat.Hex("#0d141f"), 3f, 34f);
            Grade = MOGrade.Network;
            var blue = MOMat.Hex("#3f8cff");

            Static = Section("Static");
            var live = Section("Live");
            var ctx = new KitContext { Static = Static, Live = live, Blinker = gameObject.AddComponent<KitBlinker>(), Led = blue };

            // --- room ------------------------------------------------------------------------------------------
            Kit.Room(ctx, RoomW, RoomD, RoomH, MOMat.Hex("#6f7c92"), MOMat.Hex("#8a94a6"), MOMat.Hex("#59616f"));
            for (int i = -1; i <= 1; i++)
                Kit.CeilingPanel(ctx, new Vector3(i * 2.6f, RoomH - 0.01f, -0.4f), new Vector2(1.5f, 0.32f), new Color(0.86f, 0.92f, 1f), i == 0 ? 1.5f : 1.1f, 7f);
            Kit.Strip(Static, new Vector3(-RoomW * 0.5f + 0.1f, RoomH - 0.12f, RoomD * 0.5f - 0.03f), new Vector3(RoomW * 0.5f - 0.1f, RoomH - 0.12f, RoomD * 0.5f - 0.03f), blue, 0.025f);
            Kit.Strip(Static, new Vector3(-RoomW * 0.5f + 0.1f, 0.06f, RoomD * 0.5f - 0.03f), new Vector3(RoomW * 0.5f - 0.1f, 0.06f, RoomD * 0.5f - 0.03f), blue * 0.7f, 0.018f);
            Kit.PointLight(live, new Vector3(0f, 1.6f, 2.6f), blue, 1.2f, 5f);
            Kit.Dust(live, new Vector3(0f, 1.6f, 0f), new Vector3(RoomW - 1f, 2.6f, RoomD - 1f), new Color(0.8f, 0.9f, 1f, 0.2f), 18f);
            Progress = 0.15f; yield return null;

            // --- racks on the right wall, fronts facing the room -------------------------------------------------
            float rackYaw = Facing(Vector3.left);
            var unitsA = new[] { "bl", "s2a", "s2b", "s2a", "s1", "s1", "bl", "s2b", "s2a", "bl", "pp", "sw", "bl", "s2a", "s2b", "s1", "bl" };
            var unitsB = new[] { "bl", "s2b", "s2a", "s1", "bl", "pp", "sw", "pp", "sw", "bl", "s2a", "s2b", "s2a", "s1", "s1", "bl", "bl" };
            var unitsC = new[] { "bl", "s2a", "s2a", "s2b", "bl", "s1", "s1", "s1", "bl", "pp", "sw", "bl", "s2b", "s2a", "bl", "s1", "bl" };
            Kit.Rack(ctx, new Vector3(4f, 0f, 0.55f), rackYaw, unitsA);
            var serverRack = Kit.Rack(ctx, new Vector3(4f, 0f, 1.2f), rackYaw, unitsB);
            Kit.Rack(ctx, new Vector3(4f, 0f, 1.85f), rackYaw, unitsC);
            int serverUnit = Mathf.Max(0, serverRack.Find("s2a", 1.2f)); // a 2U server near eye level plays "Server" in the exercise
            Vector3 serverFront = ToLocal(serverRack.Root.TransformPoint(new Vector3(0f, serverRack.UnitY[serverUnit], RackBuilt.FrontZ)));
            Progress = 0.4f; yield return null;

            // --- bench with router and switches (ports toward the visitor) --------------------------------------
            Kit.Desk(ctx, new Vector3(0f, 0f, 2.15f), 0f, 3.1f, 0.74f, BenchH);
            float[] benchX = { -0.95f, 0f, 0.95f };
            string[] benchId = { "SW-A", "R1", "SW-B" };
            for (int i = 0; i < 3; i++)
            {
                var pos = new Vector3(benchX[i], BenchH, DeviceZ);
                Transform dev = benchId[i] == "R1" ? Kit.Router(live, pos, 0f) : Kit.Switch(live, pos, 0f);
                MOUI.Label(live, pos + new Vector3(0f, 0.12f, 0f), TopoLabel(benchId[i]), 0.034f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Bold);
                _highlight[benchId[i]] = Kit.Highlight(live, pos + new Vector3(0f, 0.027f, 0f), new Vector3(0.52f, 0.075f, 0.3f), Accent);
                string id = benchId[i];
                MOFactory.Hit(dev.gameObject, new Vector3(0.5f, 0.09f, 0.28f), new Vector3(0f, 0.03f, 0f));
                var target = dev.gameObject.AddComponent<MOTarget>();
                target.HoverScale = 1f;
                target.OnPress = () => SelectFromRoom(id);
                if (benchId[i] == "R1")
                {
                    _port["R1:G0/0/0"] = pos + Kit.RouterPort(0);
                    _port["R1:G0/0/1"] = pos + Kit.RouterPort(1);
                }
                else
                {
                    for (int p = 1; p <= 4; p++) _port[benchId[i] + ":P" + p] = pos + Kit.SwitchPort(p);
                }
            }
            Progress = 0.55f; yield return null;

            // --- the two PCs (left and right of the bench) and the operator workstation ---------------------------
            BuildPc(ctx, live, "PC-A", new Vector3(-2.85f, 0f, 3.15f), "screen_code_net");
            BuildPc(ctx, live, "PC-B", new Vector3(2.75f, 0f, 3.15f), "screen_logs_net");

            var station = Kit.Desk(ctx, new Vector3(-4.05f, 0f, -0.2f), -90f, 2f, 0.78f);
            Kit.Monitor(station, new Vector3(-0.34f, 0.74f, 0.16f), 8f, 0.6f, "screen_chart_net");
            Kit.Monitor(station, new Vector3(0.34f, 0.74f, 0.16f), -8f, 0.6f, "screen_logs_net");
            Kit.Keyboard(station, new Vector3(0f, 0.74f, -0.14f), 0f);
            Kit.Mouse(station, new Vector3(0.36f, 0.74f, -0.14f), 0f);
            Kit.Chair(Static, new Vector3(-3.25f, 0f, -0.2f), -90f);
            Kit.WallScreen(Static, new Vector3(-RoomW * 0.5f + 0.03f, 2.2f, -1f), Facing(Vector3.right), new Vector2(1.5f, 0.84f), "screen_map_net");
            Kit.WallScreen(Static, new Vector3(-RoomW * 0.5f + 0.03f, 2.2f, 0.65f), Facing(Vector3.right), new Vector2(1.5f, 0.84f), "screen_chart_net");

            // the server in the rack: port, highlight, and a way to select it
            var rackSpace = MOFactory.Empty("Server unit", live, serverFront).transform;
            rackSpace.localRotation = Quaternion.Euler(0f, rackYaw, 0f);
            _highlight["SRV"] = Kit.Highlight(rackSpace, new Vector3(0f, 0f, -0.01f), new Vector3(0.5f, Kit.U * 2f + 0.01f, 0.03f), Accent);
            var hit = MOFactory.Empty("Server hit", rackSpace, Vector3.zero);
            MOFactory.Hit(hit, new Vector3(0.5f, Kit.U * 2f, 0.04f));
            var serverTarget = hit.AddComponent<MOTarget>();
            serverTarget.HoverScale = 1f;
            serverTarget.OnPress = () => SelectFromRoom("SRV");
            _port["SRV:ETH0"] = ToLocal(rackSpace.TransformPoint(new Vector3(-0.2f, 0f, -0.015f)));
            var tag = MOFactory.Empty("Server tag", live, serverFront + new Vector3(-0.07f, Kit.U * 2f, 0f)).transform;
            tag.localRotation = Quaternion.Euler(0f, rackYaw, 0f);
            MOUI.Label(tag, Vector3.zero, "SERVER", 0.03f, Accent, TextAnchor.MiddleCenter, MOFont.Mono);
            Progress = 0.7f; yield return null;

            // --- main display -----------------------------------------------------------------------------------
            var screenRoot = MOFactory.Empty("Topology display", transform, new Vector3(0f, 1.78f, RoomD * 0.5f - 0.08f));
            _screen = screenRoot.AddComponent<TopologyScreen>();
            _screen.Build(App, Accent);
            _screen.Changed = RedrawCables;
            _screen.DeviceSelected = id => { _selected = Physical(id); RefreshHighlights(); };
            _screen.PacketAt = id => { _packetDevice = Physical(id); RefreshHighlights(); };
            _screen.MissionChanged = MissionChanged;
            _cables = Section("Cables");
            RedrawCables();
            Progress = 0.85f; yield return null;

            // --- stations, way home, welcome --------------------------------------------------------------------
            Anchor("Overview", new Vector3(0f, 0f, -2.6f), 0f);
            Anchor("Topology Desk", new Vector3(0f, 0f, 0.55f), 0f);
            Anchor("Server Racks", new Vector3(2.45f, 0f, 1.2f), 90f);
            Anchor("Operator Station", new Vector3(-2.5f, 0f, -0.9f), -70f);
            foreach (var m in _screen.Missions) AddMission(m, 1); // all three missions are on the main display
            Briefing(new Vector3(1.9f, 1.55f, -1.2f), ArrivalLocal, new[] { "Topology Desk", "Topology Desk", "Topology Desk" });
            var gatePos = new Vector3(-3.1f, 0f, -3.3f);
            ReturnGate(gatePos, Facing(ArrivalLocal - gatePos));
            Welcome(new Vector3(0f, 2.78f, 0.6f), 0f, "NETWORK LAB", Major.Caption,
                "Devices only talk when the path between them is complete. Start at the Topology Desk, straight ahead.");

            var info = MOFactory.Empty("Rack info", live, new Vector3(3.5f, 2.12f, 1.2f));
            info.transform.localRotation = Quaternion.Euler(0f, rackYaw, 0f);
            MOUI.Panel(info.transform, Vector3.zero, new Vector2(0.7f, 0.11f), 0.03f, MOUI.PanelBg);
            MOUI.Label(info.transform, new Vector3(0f, 0f, MOUI.Z), "INFO  ·  Equipment racks", 0.036f, Accent, TextAnchor.MiddleCenter, MOFont.Bold);
            var cardPos = new Vector3(3.35f, 1.45f, -0.1f);
            Inspectable(info, new Vector3(0.7f, 0.11f, 0.03f), Vector3.zero,
                "Equipment racks", "Servers, switches and patch panels are mounted in 19-inch racks. Cables are routed and labelled so a fault can be traced quickly.",
                cardPos, Facing(new Vector3(2.45f, 0f, 1.2f) - cardPos));
            FinishStatic();
            Progress = 1f;
        }

        string TopoLabel(string id)
        {
            return id == "SW-A" ? "Switch A" : id == "SW-B" ? "Switch B" : "Router R1";
        }

        Vector3 ToLocal(Vector3 world) { return transform.InverseTransformPoint(world); }

        void BuildPc(KitContext ctx, Transform live, string id, Vector3 pos, string screen)
        {
            var desk = Kit.Desk(ctx, pos, 0f, 1.5f, 0.7f);
            Kit.Monitor(desk, new Vector3(-0.2f, 0.74f, 0.14f), 0f, 0.56f, screen);
            Kit.Keyboard(desk, new Vector3(-0.2f, 0.74f, -0.14f), 0f);
            Kit.Mouse(desk, new Vector3(0.14f, 0.74f, -0.14f), 0f);
            var towerPos = pos + new Vector3(0.52f, 0.74f, 0.05f);
            var tower = Kit.PcTower(live, towerPos, 0f);
            MOFactory.Hit(tower.gameObject, new Vector3(0.22f, 0.46f, 0.46f), new Vector3(0f, 0.22f, 0f));
            var target = tower.gameObject.AddComponent<MOTarget>();
            target.HoverScale = 1f;
            target.OnPress = () => SelectFromRoom(id);
            _highlight[id] = Kit.Highlight(live, towerPos + new Vector3(0f, 0.22f, 0f), new Vector3(0.23f, 0.47f, 0.47f), Accent);
            _port[id + ":ETH0"] = towerPos + new Vector3(0f, 0.43f, 0.215f); // rear I/O, top edge
            MOUI.Label(live, towerPos + new Vector3(0f, 0.52f, 0f), id, 0.034f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Bold);
        }

        // ------------------------------------------------------------------------------- shared state with screen

        /// <summary>
        /// The device on the bench that stands for a device on the table. A switch or router the learner places in
        /// mission 1 is shown by the bench's first switch and its router.
        /// </summary>
        static string Physical(string id)
        {
            if (id == null) return null;
            return id.Replace("SW1", "SW-A").Replace("R2", "R1");
        }

        void SelectFromRoom(string deviceId)
        {
            _selected = deviceId;
            if (_screen.Sim.Device(deviceId) != null) _screen.SelectDevice(deviceId, false);
            else if (deviceId == "SW-A" && _screen.Sim.Device("SW1") != null) _screen.SelectDevice("SW1", false);
            App.Audio.Click();
            RefreshHighlights();
        }

        void RefreshHighlights()
        {
            foreach (var pair in _highlight)
                pair.Value.SetActive(pair.Key == _selected || pair.Key == _packetDevice);
        }

        /// <summary>Draws one physical cable for every link in the model, between the real ports.</summary>
        void RedrawCables()
        {
            if (_cables == null) return;
            for (int i = _cables.childCount - 1; i >= 0; i--) Destroy(_cables.GetChild(i).gameObject);
            foreach (var link in _screen.Sim.Links)
            {
                Vector3 a, b;
                if (!_port.TryGetValue(Physical(link.A), out a) || !_port.TryGetValue(Physical(link.B), out b)) continue;
                bool original = _screen.Current.StarterLinks.Contains(NetMission.LinkKey(link.A, link.B));
                var color = original ? MOMat.Hex("#2f6fd6") : Accent;
                var lr = MOFactory.Line(_cables, color, 0.009f);
                lr.sharedMaterial = MOMat.Flat(color);
                const int n = 18;
                lr.positionCount = n;
                // cables leave the port toward the room, hang, and arrive at the other port
                float span = Vector3.Distance(a, b);
                var control = (a + b) * 0.5f + new Vector3(0f, -Mathf.Min(0.12f + span * 0.12f, 0.5f), -Mathf.Min(0.1f + span * 0.1f, 0.45f));
                for (int i = 0; i < n; i++)
                {
                    float t = i / (n - 1f), u = 1f - t;
                    lr.SetPosition(i, u * u * a + 2f * u * t * control + t * t * b);
                }
            }
        }

        public override void ResetActivity()
        {
            if (_screen != null) _screen.ResetAll();
            _selected = null;
            _packetDevice = null;
            RefreshHighlights();
        }

        protected override void OnCleared()
        {
            _port.Clear();
            _highlight.Clear();
            _screen = null;
            _cables = null;
            var blinker = GetComponent<KitBlinker>();
            if (blinker != null) Destroy(blinker);
        }
    }
}

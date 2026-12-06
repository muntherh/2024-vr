using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CIS.MajorsOrbit
{
    /// <summary>
    /// The Network Lab's topology table (shown on the main display): an original, simplified trainer in the spirit of
    /// network simulators — it is not one of them. Three missions share it: place a switch and cable two computers,
    /// join two networks through a router, and diagnose a fault. The learner picks devices from a palette, puts them
    /// on empty places, cables ports, changes a few addresses, and runs a check. Every result comes from
    /// <see cref="NetworkSim"/>: nothing passes unless the model's path really works.
    /// </summary>
    public class TopologyScreen : MonoBehaviour
    {
        public const float W = 3.4f, H = 1.9f;

        public readonly NetMission[] Missions = { new NetMission(1), new NetMission(2), new NetMission(3) };
        public NetMission Current { get { return Missions[_index]; } }
        public NetworkSim Sim { get { return Current.Sim; } }

        /// <summary>The cabling or devices changed (the room redraws its physical cables).</summary>
        public System.Action Changed;
        /// <summary>A device was selected here (null clears).</summary>
        public System.Action<string> DeviceSelected;
        /// <summary>The demonstration packet is at this device (null when it is gone).</summary>
        public System.Action<string> PacketAt;
        /// <summary>A mission was completed or reset.</summary>
        public System.Action MissionChanged;

        static readonly Color LinkBlue = MOMat.Hex("#5aa8ff");
        static readonly Color PortFree = MOMat.Hex("#34435f");
        static readonly Color CanvasBg = MOMat.Hex("#0b1526");
        static readonly Color Tile = MOMat.Hex("#0e1a2c");
        static readonly Vector2 CanvasCenter = new Vector2(-0.15f, 0.17f);
        static readonly NetDeviceKind[] Kinds = { NetDeviceKind.PC, NetDeviceKind.Switch, NetDeviceKind.Router, NetDeviceKind.Server };
        static readonly string[] KindNames = { "PC", "Switch", "Router", "Server" };
        static readonly string[] TabNames = { "1  Local network", "2  Two networks", "3  Find the fault" };

        MOApp _app;
        Color _accent;
        Transform _canvas, _dyn;
        int _index;
        readonly Dictionary<string, MeshRenderer> _ports = new Dictionary<string, MeshRenderer>();
        readonly Dictionary<string, MeshRenderer> _rings = new Dictionary<string, MeshRenderer>();
        readonly Dictionary<string, bool> _portHover = new Dictionary<string, bool>();
        readonly Dictionary<string, Vector2> _portPos = new Dictionary<string, Vector2>();
        readonly List<GameObject> _lines = new List<GameObject>();
        readonly List<MOButton> _tabs = new List<MOButton>(), _palette = new List<MOButton>(), _settingButtons = new List<MOButton>();
        readonly List<MOLabel> _settingLabels = new List<MOLabel>();
        string _selectedPort, _selectedDevice;
        int _placing = -1; // palette kind waiting for an empty place
        bool _busy;
        MOLabel _title, _cardTitle, _cardKind, _cardRole, _cardPorts, _resultHead, _resultBody, _status, _hint;
        MOButton _run;
        GameObject _helpPanel, _packet;
        Coroutine _routine;

        public bool Busy { get { return _busy; } }

        public void Build(MOApp app, Color accent)
        {
            _app = app;
            _accent = accent;
            var t = transform;
            MOFactory.Box(t, new Vector3(0f, 0f, 0.03f), new Vector3(W + 0.06f, H + 0.06f, 0.05f), Kit.Plastic, "Bezel");
            MOFactory.Quad(t, Vector3.zero, new Vector2(W, H), MOMat.Flat(MOMat.Hex("#060b14")), "Screen");
            float z1 = MOUI.Z, z2 = MOUI.Z * 2f;

            // title bar with the three missions
            MOUI.Label(t, new Vector3(-1.62f, 0.865f, z1), "TOPOLOGY TABLE", 0.066f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            _title = MOUI.Label(t, new Vector3(-0.9f, 0.862f, z1), "", 0.044f, accent, TextAnchor.MiddleLeft, MOFont.Body);
            for (int i = 0; i < 3; i++)
            {
                int mission = i;
                _tabs.Add(MOUI.Button(t, new Vector3(0.56f + i * 0.46f, 0.865f, z2), new Vector2(0.44f, 0.085f), TabNames[i], () => SelectMission(mission), accent, false, 0.024f));
            }
            MOUI.Rule(t, new Vector3(0f, 0.795f, z1), W - 0.12f, MOUI.PanelEdge, 0.004f);

            // device palette
            MOUI.Label(t, new Vector3(-1.62f, 0.72f, z1), "DEVICES", 0.03f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            for (int i = 0; i < Kinds.Length; i++)
            {
                int kind = i;
                float y = 0.56f - i * 0.25f;
                var b = MOUI.Button(t, new Vector3(-1.49f, y, z2), new Vector2(0.34f, 0.21f), "        " + KindNames[i], () => PressPalette(kind), accent, false, 0.032f);
                MOFactory.Quad(b.transform, new Vector3(-0.09f, 0f, MOUI.Z), Vector2.one * 0.12f, MOMat.Flat(Color.white, MOMat.Tex(Icon(Kinds[i]))), "Icon");
                _palette.Add(b);
            }

            // canvas
            _canvas = MOFactory.Empty("Canvas", t, new Vector3(CanvasCenter.x, CanvasCenter.y, 0f)).transform;
            MOFactory.Quad(_canvas, new Vector3(0f, 0f, z1), new Vector2(2.2f, 1.18f), MOMat.Flat(CanvasBg), "Canvas");

            // selected device card, with the settings a mission lets the learner change
            MOFactory.Quad(t, new Vector3(1.33f, 0.17f, z1), new Vector2(0.68f, 1.18f), MOMat.Flat(CanvasBg), "Card");
            MOUI.Label(t, new Vector3(1.03f, 0.7f, z2), "SELECTED DEVICE", 0.028f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
            _cardTitle = MOUI.Label(t, new Vector3(1.03f, 0.62f, z2), "", 0.055f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            _cardKind = MOUI.Label(t, new Vector3(1.03f, 0.555f, z2), "", 0.03f, accent, TextAnchor.MiddleLeft, MOFont.Mono);
            _cardRole = MOUI.Label(t, new Vector3(1.03f, 0.5f, z2), "", 0.032f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 0.6f);
            _cardPorts = MOUI.Label(t, new Vector3(1.03f, 0.3f, z2), "", 0.025f, MOUI.Dim, TextAnchor.UpperLeft, MOFont.Mono, 0f);
            for (int i = 0; i < 2; i++)
            {
                int setting = i;
                float y = -0.14f - i * 0.15f;
                _settingLabels.Add(MOUI.Label(t, new Vector3(1.03f, y + 0.058f, z2), "", 0.024f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono));
                _settingButtons.Add(MOUI.Button(t, new Vector3(1.33f, y, z2), new Vector2(0.62f, 0.075f), "", () => CycleSetting(setting), accent, false, 0.03f));
            }

            // results and controls
            MOFactory.Quad(t, new Vector3(-0.42f, -0.69f, z1), new Vector2(2.5f, 0.44f), MOMat.Flat(CanvasBg), "Results");
            _resultHead = MOUI.Label(t, new Vector3(-1.62f, -0.525f, z2), "", 0.04f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Bold);
            _status = MOUI.Label(t, new Vector3(0.78f, -0.525f, z2), "", 0.026f, MOUI.Dim, TextAnchor.MiddleRight, MOFont.Mono);
            _resultBody = MOUI.Label(t, new Vector3(-1.62f, -0.575f, z2), "", 0.032f, MOUI.Dim, TextAnchor.UpperLeft, MOFont.Body, 2.38f);
            _hint = MOUI.Label(t, new Vector3(-1.62f, -0.8f, z2), "", 0.026f, MOUI.Warn, TextAnchor.UpperLeft, MOFont.Body, 2.38f);

            _run = MOUI.Button(t, new Vector3(1.28f, -0.565f, z2), new Vector2(0.78f, 0.13f), "Run Connectivity Check", RunCheck, accent, true, 0.036f);
            MOUI.Button(t, new Vector3(1.02f, -0.72f, z2), new Vector2(0.25f, 0.1f), "Hint", ShowHint, accent, false, 0.028f);
            MOUI.Button(t, new Vector3(1.28f, -0.72f, z2), new Vector2(0.25f, 0.1f), "Reset", ResetExercise, accent, false, 0.028f);
            MOUI.Button(t, new Vector3(1.54f, -0.72f, z2), new Vector2(0.25f, 0.1f), "Help", ToggleHelp, accent, false, 0.028f);
            MOUI.Label(t, new Vector3(1.28f, -0.84f, z2), NetworkScenario.Note, 0.019f, MOUI.Faint, TextAnchor.MiddleCenter, MOFont.Body, 0.8f);

            _packet = MOFactory.Quad(_canvas, Vector3.zero, Vector2.one * 0.11f, MOMat.Glow(Color.white, MOMat.Tex("glow"), 3100), "~Packet");
            _packet.SetActive(false);

            _helpPanel = MOFactory.Empty("Help", t, new Vector3(CanvasCenter.x, CanvasCenter.y, MOUI.Z * 6f));
            MOUI.Card(_helpPanel.transform, Vector3.zero, new Vector2(1.95f, 1.05f), 0.05f, MOUI.PanelBg, accent);
            MOUI.Label(_helpPanel.transform, new Vector3(-0.88f, 0.4f, z2), "How the table works", 0.06f, MOUI.Ink, TextAnchor.MiddleLeft, MOFont.Display);
            MOUI.Label(_helpPanel.transform, new Vector3(-0.88f, 0.32f, z2),
                "Devices:  select one in the list, then select an empty place on the table.\n" +
                "Cables:  select a port, then the port at the other end. Select a plugged port to remove its cable.\n" +
                "Settings:  select a setting on the right to change it.\n" +
                "Check:  a test packet travels from PC-A and back. If it stops, the message says where and why.\n\n" +
                "A switch joins devices inside one network. A router joins different networks.\n" +
                NetworkScenario.Note, 0.036f, MOUI.Ink, TextAnchor.UpperLeft, MOFont.Body, 1.76f);
            MOUI.Button(_helpPanel.transform, new Vector3(0.72f, 0.4f, z2), new Vector2(0.26f, 0.09f), "Close", ToggleHelp, accent, false, 0.03f);
            _helpPanel.SetActive(false);

            ShowObjective();
            RebuildCanvas();
        }

        static string Icon(NetDeviceKind kind)
        {
            return kind == NetDeviceKind.PC ? "icon_pc" : kind == NetDeviceKind.Switch ? "icon_switch" : kind == NetDeviceKind.Router ? "icon_router" : "icon_server";
        }

        /// <summary>Where a device's ports sit around its tile: switches all round, routers left and right, hosts toward the middle.</summary>
        static Vector2 PortOffset(NetDevice d, int port, float nodeX)
        {
            if (d.Kind == NetDeviceKind.Switch)
                return port == 0 ? new Vector2(-0.115f, 0f) : port == 1 ? new Vector2(-0.04f, 0.115f) : port == 2 ? new Vector2(0.04f, 0.115f) : new Vector2(0.115f, 0f);
            if (d.Kind == NetDeviceKind.Router) return port == 0 ? new Vector2(-0.115f, 0f) : new Vector2(0.115f, 0f);
            return nodeX < 0f ? new Vector2(0.115f, 0f) : new Vector2(-0.115f, 0f);
        }

        // ------------------------------------------------------------------------------------- building the table

        /// <summary>Draws the current mission's devices, empty places and cables from the model.</summary>
        void RebuildCanvas()
        {
            if (_dyn != null)
            {
                _dyn.gameObject.SetActive(false); // gone at once for the laser; destroyed at the end of the frame
                Destroy(_dyn.gameObject);
            }
            _dyn = MOFactory.Empty("Topology", _canvas, Vector3.zero).transform;
            _ports.Clear(); _rings.Clear(); _portHover.Clear(); _portPos.Clear(); _lines.Clear();
            var m = Current;
            if (m.Number == 1) Zone(new Vector2(0f, 0.1f), new Vector2(1.9f, 1.0f), "ONE NETWORK   192.0.2.0/24");
            else
            {
                Zone(new Vector2(-0.67f, 0.1f), new Vector2(0.8f, 1.0f), "LAN A   192.0.2.0/24");
                Zone(new Vector2(0.67f, 0.1f), new Vector2(0.8f, 1.0f), "LAN B   198.51.100.0/24");
            }
            foreach (var n in m.Nodes) BuildNode(Sim.Device(n.DeviceId), new Vector2(n.X, n.Y));
            foreach (var s in m.Slots) BuildSlot(s);
            RefreshLinks();
            RefreshAll();
        }

        void Zone(Vector2 center, Vector2 size, string label)
        {
            MOFactory.Node("Zone", _dyn, new Vector3(center.x, center.y, MOUI.Z * 1.5f), Vector3.one, MOMesh.RoundedRect(size.x, size.y, 0.05f), MOMat.Flat(MOMat.Hex("#101f36")));
            MOUI.Label(_dyn, new Vector3(center.x - size.x * 0.5f + 0.04f, center.y + size.y * 0.5f - 0.045f, MOUI.Z * 2f), label, 0.028f, MOUI.Dim, TextAnchor.MiddleLeft, MOFont.Mono);
        }

        Vector3 PortPoint(string interfaceId, float z)
        {
            Vector2 p;
            return _portPos.TryGetValue(interfaceId, out p) ? new Vector3(p.x, p.y, z) : new Vector3(0f, 0f, z);
        }

        void BuildNode(NetDevice d, Vector2 p)
        {
            if (d == null) return;
            float z2 = MOUI.Z * 2f, z3 = MOUI.Z * 3f, z4 = MOUI.Z * 4f;
            var ring = MOFactory.Quad(_dyn, new Vector3(p.x, p.y, z2), Vector2.one * 0.185f, MOMat.Flat(Tile), "Ring " + d.Id);
            _rings[d.Id] = ring.GetComponent<MeshRenderer>();
            var icon = MOFactory.Quad(_dyn, new Vector3(p.x, p.y, z3), Vector2.one * 0.16f, MOMat.Flat(Color.white, MOMat.Tex(Icon(d.Kind))), "Node " + d.Id);
            string id = d.Id;
            var target = MOTarget.Add(icon, () => SelectDevice(id, true), new Vector3(1f, 1f, 0.02f));
            target.HoverScale = 1.06f;
            MOUI.Label(_dyn, new Vector3(p.x, p.y - 0.125f, z3), d.Label, 0.034f, MOUI.Ink, TextAnchor.MiddleCenter, MOFont.Bold);

            for (int k = 0; k < d.Interfaces.Count; k++)
            {
                var i = d.Interfaces[k];
                string portId = i.Id;
                var off = PortOffset(d, k, p.x);
                _portPos[portId] = p + off;
                var quad = MOFactory.Quad(_dyn, PortPoint(portId, z4), Vector2.one * 0.052f, MOMat.Flat(PortFree), "Port " + portId);
                _ports[portId] = quad.GetComponent<MeshRenderer>();
                _portHover[portId] = false;
                var pt = MOTarget.Add(quad, () => PressPort(portId), new Vector3(1.5f, 1.5f, 0.02f));
                pt.HoverScale = 1.25f;
                pt.OnHover = on => { if (_portHover.ContainsKey(portId)) { _portHover[portId] = on; RefreshPorts(); } };
                var labelAt = Mathf.Abs(off.y) > 0.1f ? new Vector2(0f, 0.045f) : new Vector2(0f, -0.045f);
                MOUI.Label(_dyn, PortPoint(portId, z3) + new Vector3(labelAt.x, labelAt.y, 0f), i.Name, 0.019f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Mono);
            }
        }

        void BuildSlot(NetSlot s)
        {
            string slotId = s.Id;
            if (s.DeviceId != null)
            {
                MOUI.Button(_dyn, new Vector3(s.X, s.Y - 0.25f, MOUI.Z * 3f), new Vector2(0.34f, 0.07f), "Change device", () => { _placing = -1; PlaceAt(slotId, -1); }, _accent, false, 0.022f);
                return;
            }
            var place = MOFactory.Node("Empty place", _dyn, new Vector3(s.X, s.Y, MOUI.Z * 2f), Vector3.one, MOMesh.RoundedRect(0.3f, 0.3f, 0.04f), MOMat.Flat(MOMat.Hex("#1b2f52")));
            MOUI.Label(_dyn, new Vector3(s.X, s.Y + 0.02f, MOUI.Z * 3f), "EMPTY\nPLACE", 0.034f, MOUI.Warn, TextAnchor.MiddleCenter, MOFont.Bold);
            MOUI.Label(_dyn, new Vector3(s.X, s.Y - 0.2f, MOUI.Z * 3f), "put a device here", 0.024f, MOUI.Dim, TextAnchor.MiddleCenter, MOFont.Body);
            var target = MOTarget.Add(place, () => PlaceAt(slotId, _placing), new Vector3(0.3f, 0.3f, 0.02f));
            target.HoverScale = 1.08f;
        }

        // -------------------------------------------------------------------------------------------- interaction

        void SelectMission(int index)
        {
            if (_busy || index == _index) return;
            _index = index;
            _selectedPort = null; _selectedDevice = null; _placing = -1;
            _hint.Set("");
            _app.Audio.Click();
            ShowObjective();
            RebuildCanvas();
            if (DeviceSelected != null) DeviceSelected(null);
            if (Changed != null) Changed();
        }

        void PressPalette(int kind)
        {
            if (_busy) return;
            _app.Audio.Click();
            if (Current.Slots.Count == 0)
            {
                // nothing to place in this mission: explain the device instead
                _placing = -1;
                _selectedDevice = null;
                _cardTitle.Set(KindNames[kind]);
                _cardKind.Set("DEVICE TYPE");
                _cardRole.Set(RoleOf(Kinds[kind]));
                _cardPorts.Set("");
                RefreshRings(null);
                return;
            }
            _placing = _placing == kind ? -1 : kind;
            Head(_placing < 0 ? "Nothing selected" : KindNames[kind] + " selected", MOUI.Warn);
            _resultBody.Set(_placing < 0 ? Current.Objective : "Now select the empty place on the table.");
            RefreshAll();
        }

        static string RoleOf(NetDeviceKind kind)
        {
            return kind == NetDeviceKind.PC ? "A user's endpoint for accessing services." : kind == NetDeviceKind.Switch ? "Connects devices within a local network."
                : kind == NetDeviceKind.Router ? "Connects different networks and forwards traffic between them." : "Provides a service to other devices.";
        }

        /// <summary>Puts the chosen kind of device on an empty place; kind -1 empties the place again.</summary>
        void PlaceAt(string slotId, int kind)
        {
            if (_busy) return;
            if (kind < 0)
            {
                if (!Current.Empty(slotId))
                {
                    _app.Audio.Bad();
                    Head("Select a device in the list first", MOUI.Warn);
                    _resultBody.Set("Then select the empty place.");
                    return;
                }
                _app.Audio.Tick();
                Head("Place emptied", MOUI.Ink);
                _resultBody.Set("Select a device in the list, then the empty place.");
            }
            else
            {
                Current.Place(slotId, Kinds[kind]);
                _placing = -1;
                _app.Audio.Good();
                Head(KindNames[kind] + " placed", MOUI.Ink);
                _resultBody.Set("Now cable it: select a port, then the port at the other end.");
            }
            _selectedPort = null; _selectedDevice = null;
            RebuildCanvas();
            if (Changed != null) Changed();
        }

        void PressPort(string portId)
        {
            if (_busy) return;
            var i = Sim.Interface(portId);
            if (i == null) return;
            if (Sim.LinkOf(portId) != null)
            {
                Current.Disconnect(portId);
                _selectedPort = null;
                _app.Audio.Tick();
                Invalidate("Cable removed from " + Sim.PortText(i) + ".", "Run the check to see what changed.");
                return;
            }
            if (_selectedPort == null)
            {
                _selectedPort = portId;
                _app.Audio.Click();
                Head(Sim.PortText(i) + " selected", MOUI.Warn);
                _resultBody.Set("Now select the port at the other end of the cable.");
                RefreshPorts();
                return;
            }
            if (_selectedPort == portId)
            {
                _selectedPort = null;
                _app.Audio.Tick();
                ShowObjective();
                RefreshPorts();
                return;
            }
            string from = _selectedPort;
            _selectedPort = null;
            string error = Current.Connect(from, portId);
            if (error != null)
            {
                _app.Audio.Bad();
                Head("That cable cannot be plugged", MOUI.Bad);
                _resultBody.Set(error);
                RefreshPorts();
                return;
            }
            _app.Audio.Good();
            Invalidate("Cable plugged: " + Sim.PortText(Sim.Interface(from)) + "  to  " + Sim.PortText(i), "Run the check to test it.");
        }

        void CycleSetting(int index)
        {
            if (_busy || index >= Current.Settings.Count) return;
            var s = Current.Settings[index];
            Current.Cycle(s);
            _app.Audio.Tick();
            Invalidate(s.Label + " set to " + s.Value, "Run the check to test it.");
        }

        void Invalidate(string head, string body)
        {
            Head(head, MOUI.Ink);
            _resultBody.Set(body);
            RefreshLinks();
            RefreshAll();
            if (Changed != null) Changed();
        }

        void Head(string text, Color color)
        {
            _resultHead.Set(text);
            _resultHead.Color = color;
        }

        void ShowObjective()
        {
            Head("Mission " + Current.Number + (Current.Completed ? ": complete" : ""), Current.Completed ? MOUI.Good : MOUI.Ink);
            _resultBody.Set(Current.Completed ? Current.Takeaway : Current.Objective);
        }

        void ShowHint()
        {
            _app.Audio.Click();
            _hint.Set("Hint: " + Current.NextHint());
        }

        /// <summary>Selects a device here and (when asked) tells the room so the physical device lights up too.</summary>
        public void SelectDevice(string deviceId, bool notify)
        {
            _selectedDevice = deviceId;
            ShowDevice(deviceId);
            if (notify)
            {
                _app.Audio.Click();
                if (DeviceSelected != null) DeviceSelected(deviceId);
            }
        }

        void ShowDevice(string deviceId)
        {
            var d = Sim.Device(deviceId);
            if (d == null)
            {
                _cardTitle.Set("Nothing selected");
                _cardKind.Set("");
                _cardRole.Set("Select a device on the table or on the bench to see what it does.");
                _cardPorts.Set("");
                RefreshRings(null);
                return;
            }
            _cardTitle.Set(d.Label);
            _cardKind.Set(d.Kind.ToString().ToUpperInvariant());
            _cardRole.Set(d.Role);
            var sb = new System.Text.StringBuilder();
            foreach (var i in d.Interfaces)
            {
                var link = Sim.LinkOf(i.Id);
                sb.Append(i.Name);
                if (i.HasIp) sb.Append(" ").Append(i.Ip).Append('/').Append(i.Prefix);
                sb.Append(link == null ? "  no cable" : "  to " + Sim.PortText(Sim.Interface(link.Other(i.Id)))).Append('\n');
            }
            if (!string.IsNullOrEmpty(d.Gateway)) sb.Append("gateway ").Append(d.Gateway);
            _cardPorts.Set(sb.ToString());
            RefreshRings(null);
        }

        // ---------------------------------------------------------------------------------------------- redrawing

        void RefreshAll()
        {
            _title.Set(Current.Title);
            for (int i = 0; i < _tabs.Count; i++)
            {
                _tabs[i].SetSelected(i == _index);
                _tabs[i].SetText((Missions[i].Completed ? "✓ " : "") + TabNames[i]);
            }
            for (int i = 0; i < _palette.Count; i++) _palette[i].SetSelected(i == _placing);
            for (int i = 0; i < _settingButtons.Count; i++)
            {
                bool on = i < Current.Settings.Count;
                _settingButtons[i].gameObject.SetActive(on);
                _settingLabels[i].gameObject.SetActive(on);
                if (!on) continue;
                _settingLabels[i].Set(Current.Settings[i].Label.ToUpperInvariant() + " (select to change)");
                _settingButtons[i].SetText(Current.Settings[i].Value);
            }
            RefreshPorts();
            ShowDevice(_selectedDevice);
        }

        void RefreshRings(string packetDevice)
        {
            foreach (var pair in _rings)
                if (pair.Value != null) pair.Value.sharedMaterial = MOMat.Flat(pair.Key == _selectedDevice || pair.Key == packetDevice ? _accent : Tile);
        }

        void RefreshPorts()
        {
            foreach (var pair in _ports)
            {
                if (pair.Value == null) continue;
                Color c = Sim.LinkOf(pair.Key) != null ? LinkBlue : PortFree;
                if (pair.Key == _selectedPort) c = MOUI.Warn;
                else if (_portHover[pair.Key]) c = Color.Lerp(c, Color.white, 0.45f);
                pair.Value.sharedMaterial = MOMat.Flat(c);
            }
            var last = Current.Last;
            _status.Set("CABLES " + Sim.Links.Count + "   ·   " + Current.Source + " to " + Current.Target + ": " + (last == null ? "NOT CHECKED" : last.Success ? "REACHABLE" : "UNREACHABLE"));
            _status.Color = last == null ? MOUI.Dim : last.Success ? MOUI.Good : MOUI.Bad;
        }

        void RefreshLinks()
        {
            foreach (var go in _lines) if (go != null) Destroy(go);
            _lines.Clear();
            foreach (var l in Sim.Links)
            {
                if (!_portPos.ContainsKey(l.A) || !_portPos.ContainsKey(l.B)) continue;
                bool starter = Current.StarterLinks.Contains(NetMission.LinkKey(l.A, l.B));
                var lr = MOFactory.Line(_dyn, starter ? LinkBlue : _accent, 0.012f, false, 3060);
                lr.SetPosition(0, PortPoint(l.A, MOUI.Z * 3.5f));
                lr.SetPosition(1, PortPoint(l.B, MOUI.Z * 3.5f));
                _lines.Add(lr.gameObject);
            }
        }

        // ---------------------------------------------------------------------------------------------- the check

        void RunCheck()
        {
            if (_busy) return;
            _routine = StartCoroutine(CheckRoutine());
        }

        IEnumerator CheckRoutine()
        {
            SetBusy(true);
            _selectedPort = null; _placing = -1;
            RefreshAll();
            Head("Sending a test packet from " + Current.Source + " to " + Current.Target + "…", MOUI.Ink);
            _resultBody.Set("");
            _app.Audio.Click();

            bool was = Current.Completed;
            var result = Current.Check(); // the model decides; the animation only shows it
            yield return Travel(result.ForwardPath, result.RequestDelivered);
            if (result.RequestDelivered) yield return Travel(result.ReturnPath, result.Success);
            _packet.SetActive(false);
            if (PacketAt != null) PacketAt(null);

            if (result.Success && Current.Note == null)
            {
                _app.Audio.Win();
                Head("Connected.  " + result.Summary, MOUI.Good);
                _resultBody.Set(result.Explanation + "\n" + Current.Takeaway);
            }
            else if (result.Success)
            {
                _app.Audio.Click();
                Head("Reachable, but not as the mission asks", MOUI.Warn);
                _resultBody.Set(Current.Note);
            }
            else
            {
                _app.Audio.Bad();
                Head(result.Summary, MOUI.Bad);
                _resultBody.Set(result.Explanation);
                if (result.FailDevice != null) SelectDevice(result.FailDevice, false);
            }
            SetBusy(false);
            RefreshAll();
            RefreshRings(null);
            if (Current.Completed != was && MissionChanged != null) MissionChanged();
        }

        IEnumerator Travel(List<string> path, bool complete)
        {
            if (path.Count == 0)
            {
                yield return MOTween.Wait(0.3f);
                yield break;
            }
            _packet.SetActive(true);
            float z = MOUI.Z * 4.5f;
            _packet.transform.localPosition = PortPoint(path[0], z);
            _packet.GetComponent<MeshRenderer>().sharedMaterial = MOMat.Glow(complete ? MOUI.Good : MOUI.Warn, MOMat.Tex("glow"), 3100);
            for (int i = 0; i < path.Count; i++)
            {
                var to = PortPoint(path[i], z);
                var from = _packet.transform.localPosition;
                float seconds = MOTween.ReducedMotion ? 0f : Vector3.Distance(from, to) / 0.75f;
                float t = 0f;
                while (t < seconds)
                {
                    t += Time.deltaTime;
                    _packet.transform.localPosition = Vector3.Lerp(from, to, Mathf.Clamp01(t / seconds));
                    yield return null;
                }
                _packet.transform.localPosition = to;
                var port = Sim.Interface(path[i]);
                string device = port != null ? port.DeviceId : null;
                RefreshRings(device);
                if (PacketAt != null) PacketAt(device);
                _app.Audio.Tick();
                yield return MOTween.Wait(0.12f);
            }
            if (!complete)
            {
                _packet.GetComponent<MeshRenderer>().sharedMaterial = MOMat.Glow(MOUI.Bad, MOMat.Tex("glow"), 3100);
                yield return MOTween.Wait(0.6f);
            }
        }

        /// <summary>Puts the current mission back to its start (mission 3 comes back with a different fault).</summary>
        public void ResetExercise()
        {
            StopRoutine();
            Current.Reset();
            AfterReset();
        }

        /// <summary>Resets all three missions (for the next visitor).</summary>
        public void ResetAll()
        {
            StopRoutine();
            foreach (var m in Missions) m.Reset();
            _index = 0;
            AfterReset();
        }

        void StopRoutine()
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = null;
        }

        void AfterReset()
        {
            _selectedPort = null; _selectedDevice = null; _placing = -1;
            _packet.SetActive(false);
            _helpPanel.SetActive(false);
            _hint.Set("");
            SetBusy(false);
            ShowObjective();
            RebuildCanvas();
            if (PacketAt != null) PacketAt(null);
            if (DeviceSelected != null) DeviceSelected(null);
            if (Changed != null) Changed();
            if (MissionChanged != null) MissionChanged();
        }

        void ToggleHelp()
        {
            _app.Audio.Click();
            _helpPanel.SetActive(!_helpPanel.activeSelf);
        }

        void SetBusy(bool busy)
        {
            _busy = busy;
            _run.SetEnabled(!busy);
        }

        void OnDisable()
        {
            // leaving the world mid-check must not leave the table locked
            if (_busy)
            {
                _routine = null;
                if (_packet != null) _packet.SetActive(false);
                SetBusy(false);
            }
        }
    }
}

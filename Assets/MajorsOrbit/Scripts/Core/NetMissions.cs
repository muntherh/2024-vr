using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    /// <summary>Where a device sits on the topology table (canvas units; the screen decides the scale).</summary>
    public sealed class NetNode
    {
        public string DeviceId;
        public float X, Y;
    }

    /// <summary>An empty place on the table where the learner can put a device from the palette.</summary>
    public sealed class NetSlot
    {
        public string Id;
        public float X, Y;
        /// <summary>The device now standing here, or null.</summary>
        public string DeviceId;
    }

    /// <summary>One setting the learner may change, from a short list of values (an address, a gateway).</summary>
    public sealed class NetSetting
    {
        public string Label;
        /// <summary>"gateway:PC-A" or "ip:SRV:ETH0".</summary>
        public string Target;
        public string[] Options;
        public int Index;
        public string Value { get { return Options[Index]; } }
    }

    /// <summary>
    /// A networking mission on the topology table: a small network, optional empty slots, optional settings, and a
    /// connectivity check between two hosts. The check result always comes from <see cref="NetworkSim"/>.
    /// </summary>
    public sealed class NetMission : Mission
    {
        public readonly int Number;
        public NetworkSim Sim { get; private set; }
        public readonly List<NetNode> Nodes = new List<NetNode>();
        public readonly List<NetSlot> Slots = new List<NetSlot>();
        public readonly List<NetSetting> Settings = new List<NetSetting>();
        public string Source { get; private set; }
        public string Target { get; private set; }
        public PingResult Last { get; private set; }
        /// <summary>Extra note after a check (for example: reachable, but not through a switch).</summary>
        public string Note { get; private set; }
        /// <summary>Interface pairs cabled at the start (the screen colours the learner's own cables differently).</summary>
        public readonly HashSet<string> StarterLinks = new HashSet<string>();
        int _variant;

        public NetMission(int number)
        {
            Number = number;
            Build();
        }

        public override string Title
        {
            get { return Number == 1 ? "Connect two computers" : Number == 2 ? "Join two networks" : "Find and repair the fault"; }
        }

        public override string Objective
        {
            get
            {
                if (Number == 1) return "PC-A and PC-B must talk through a switch. Put a switch on the empty place, cable both computers to it, then run the check.";
                if (Number == 2) return "PC-A cannot reach the Server on the other network. One cable is missing. Plug it, then run the check.";
                return "Everything is cabled, but PC-A cannot reach the Server. Run the check, read the reason, repair it, and check again.";
            }
        }

        public override string Takeaway
        {
            get
            {
                if (Number == 1) return "A switch joins devices inside one network, and more devices can join by plugging into it.";
                if (Number == 2) return "A router joins different networks and forwards traffic between them.";
                return "Faults are found by testing and reading the result: a cable, an address or a gateway each fails in its own way.";
            }
        }

        protected override string[] Hints
        {
            get
            {
                if (Number == 1) return new[]
                {
                    "Select Switch in the device list, then select the empty place on the table.",
                    "Select a computer's port, then a free port on the switch. Do the same for the other computer.",
                    "Both computers are on network 192.0.2.0/24, so a switch is all they need.",
                };
                if (Number == 2) return new[]
                {
                    "Look at the router. One of its two ports has no cable.",
                    "Router port G0/0/1 has the address 198.51.100.1: it belongs to LAN B.",
                    "Select R1 G0/0/1, then a free port on Switch B.",
                };
                return new[]
                {
                    "Run the check first. The message names the device where the packet stopped.",
                    "A computer reaches other networks through its gateway: the router's address on its own network. On LAN A that is 192.0.2.1.",
                    "The Server must have an address on LAN B (198.51.100.x) and a cable to Switch B.",
                };
            }
        }

        public static string LinkKey(string a, string b) { return string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a; }

        protected override void OnReset()
        {
            if (Number == 3) _variant = (_variant + 1) % 3; // a different fault each time
            Build();
        }

        void Node(string id, float x, float y) { Nodes.Add(new NetNode { DeviceId = id, X = x, Y = y }); }

        void Build()
        {
            Nodes.Clear(); Slots.Clear(); Settings.Clear(); StarterLinks.Clear();
            Last = null; Note = null;
            if (Number == 1)
            {
                Sim = new NetworkSim();
                Sim.AddDevice("PC-A", "PC-A", NetDeviceKind.PC, "A user's endpoint for accessing services.");
                Sim.AddInterface("PC-A", "ETH0", "192.0.2.10", 24);
                Sim.AddDevice("PC-B", "PC-B", NetDeviceKind.PC, "A user's endpoint for accessing services.");
                Sim.AddInterface("PC-B", "ETH0", "192.0.2.11", 24);
                Node("PC-A", -0.62f, 0.12f);
                Node("PC-B", 0.62f, 0.12f);
                Slots.Add(new NetSlot { Id = "S1", X = 0f, Y = 0.12f });
                Source = "PC-A"; Target = "PC-B";
            }
            else
            {
                Sim = NetworkScenario.Create();
                Node("PC-A", -0.88f, 0.12f); Node("SW-A", -0.46f, 0.12f); Node("R1", 0f, 0.12f);
                Node("SW-B", 0.46f, 0.12f); Node("SRV", 0.88f, 0.36f); Node("PC-B", 0.88f, -0.12f);
                Source = NetworkScenario.Source; Target = NetworkScenario.Target;
                if (Number == 3)
                {
                    Sim.Connect(NetworkScenario.RouterPort, NetworkScenario.SwitchPort);
                    Settings.Add(new NetSetting { Label = "PC-A gateway", Target = "gateway:PC-A", Options = new[] { "192.0.2.1", "192.0.2.254", "198.51.100.1" } });
                    Settings.Add(new NetSetting { Label = "Server address", Target = "ip:SRV:ETH0", Options = new[] { "198.51.100.20", "203.0.113.20", "192.0.2.20" } });
                    if (_variant == 0) Settings[0].Index = 1;
                    else if (_variant == 1) Settings[1].Index = 1;
                    else Sim.Disconnect("SRV:ETH0");
                    foreach (var s in Settings) Apply(s);
                }
            }
            foreach (var l in Sim.Links) StarterLinks.Add(LinkKey(l.A, l.B));
        }

        // ------------------------------------------------------------------------------------------ learner actions

        /// <summary>Puts a device from the palette on an empty place (replacing what stood there).</summary>
        public string Place(string slotId, NetDeviceKind kind)
        {
            NetSlot slot = null;
            foreach (var s in Slots) if (s.Id == slotId) slot = s;
            if (slot == null) return "There is no empty place there.";
            ClearSlot(slot);
            string id;
            if (kind == NetDeviceKind.Switch)
            {
                id = "SW1";
                Sim.AddDevice(id, "Switch", NetDeviceKind.Switch, "Connects devices within a local network.");
                for (int p = 1; p <= 4; p++) Sim.AddInterface(id, "P" + p);
            }
            else if (kind == NetDeviceKind.Router)
            {
                id = "R2";
                Sim.AddDevice(id, "Router", NetDeviceKind.Router, "Connects different networks and forwards traffic between them.");
                Sim.AddInterface(id, "G0/0/0", "192.0.2.1", 24);
                Sim.AddInterface(id, "G0/0/1", "198.51.100.1", 24);
            }
            else if (kind == NetDeviceKind.Server)
            {
                id = "SRV2";
                Sim.AddDevice(id, "Server", NetDeviceKind.Server, "Provides a service to other devices.");
                Sim.AddInterface(id, "ETH0", "192.0.2.20", 24);
            }
            else
            {
                id = "PC-C";
                Sim.AddDevice(id, "PC-C", NetDeviceKind.PC, "A user's endpoint for accessing services.");
                Sim.AddInterface(id, "ETH0", "192.0.2.12", 24);
            }
            slot.DeviceId = id;
            Nodes.Add(new NetNode { DeviceId = id, X = slot.X, Y = slot.Y });
            Last = null; Note = null;
            return null;
        }

        /// <summary>Takes the device off an empty-able place again.</summary>
        public bool Empty(string slotId)
        {
            foreach (var s in Slots)
            {
                if (s.Id != slotId || s.DeviceId == null) continue;
                ClearSlot(s);
                Last = null; Note = null;
                return true;
            }
            return false;
        }

        void ClearSlot(NetSlot slot)
        {
            if (slot.DeviceId == null) return;
            Sim.RemoveDevice(slot.DeviceId);
            Nodes.RemoveAll(n => n.DeviceId == slot.DeviceId);
            slot.DeviceId = null;
        }

        public string Connect(string a, string b)
        {
            string error = Sim.Connect(a, b);
            if (error == null) { Last = null; Note = null; }
            return error;
        }

        public bool Disconnect(string interfaceId)
        {
            bool removed = Sim.Disconnect(interfaceId);
            if (removed) { Last = null; Note = null; }
            return removed;
        }

        /// <summary>Moves a setting to its next value and applies it to the network.</summary>
        public void Cycle(NetSetting s)
        {
            s.Index = (s.Index + 1) % s.Options.Length;
            Apply(s);
            Last = null; Note = null;
        }

        void Apply(NetSetting s)
        {
            if (s.Target.StartsWith("gateway:")) Sim.Device(s.Target.Substring(8)).Gateway = s.Value;
            else if (s.Target.StartsWith("ip:")) Sim.Interface(s.Target.Substring(3)).Ip = s.Value;
        }

        /// <summary>Runs the connectivity check. The mission completes only when the model says the path works.</summary>
        public PingResult Check()
        {
            Attempts++;
            Last = Sim.Ping(Source, Target);
            Note = null;
            if (Last.Success)
            {
                if (Number == 1 && !PathUsesSwitch(Last.ForwardPath))
                    Note = "They can talk over a direct cable, but only these two. The mission asks for a switch, so more devices can join.";
                else Completed = true;
            }
            return Last;
        }

        bool PathUsesSwitch(List<string> path)
        {
            foreach (var id in path)
            {
                var i = Sim.Interface(id);
                if (i != null && Sim.Device(i.DeviceId).Kind == NetDeviceKind.Switch) return true;
            }
            return false;
        }
    }
}

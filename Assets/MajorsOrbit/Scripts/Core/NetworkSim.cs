using System.Collections.Generic;

namespace CIS.MajorsOrbit
{
    public enum NetDeviceKind { PC, Switch, Router, Server }

    public sealed class NetInterface
    {
        public string Id;        // "R1:G0/0/1"
        public string DeviceId;
        public string Name;      // "G0/0/1"
        public string Ip;        // null on switch ports
        public int Prefix;
        public bool HasIp { get { return !string.IsNullOrEmpty(Ip); } }
    }

    public sealed class NetDevice
    {
        public string Id;
        public string Label;
        public string Role;
        public NetDeviceKind Kind;
        public string Gateway;
        public readonly List<NetInterface> Interfaces = new List<NetInterface>();
    }

    public sealed class NetLink
    {
        public string A;
        public string B;
        public bool Has(string interfaceId) { return A == interfaceId || B == interfaceId; }
        public string Other(string interfaceId) { return A == interfaceId ? B : A; }
    }

    public sealed class PingResult
    {
        public bool Success;
        /// <summary>True when the request reached the target (the reply may still have failed).</summary>
        public bool RequestDelivered;
        public string Summary;
        public string Explanation;
        /// <summary>Device where the packet stopped, or null on success.</summary>
        public string FailDevice;
        /// <summary>Interface ids the request travelled through, in order.</summary>
        public readonly List<string> ForwardPath = new List<string>();
        public readonly List<string> ReturnPath = new List<string>();
    }

    /// <summary>
    /// A small conceptual network model for the Network Lab: devices, ports, cables and a connectivity check.
    /// It models switching inside one local network and routing between directly connected networks. It is a
    /// teaching model, not a protocol emulator, and it never sends real traffic.
    /// </summary>
    public sealed class NetworkSim
    {
        public readonly List<NetDevice> Devices = new List<NetDevice>();
        public readonly List<NetLink> Links = new List<NetLink>();
        readonly Dictionary<string, NetInterface> _interfaces = new Dictionary<string, NetInterface>();
        readonly Dictionary<string, NetDevice> _devices = new Dictionary<string, NetDevice>();

        public NetDevice AddDevice(string id, string label, NetDeviceKind kind, string role, string gateway = null)
        {
            var d = new NetDevice { Id = id, Label = label, Kind = kind, Role = role, Gateway = gateway };
            Devices.Add(d);
            _devices[id] = d;
            return d;
        }

        public NetInterface AddInterface(string deviceId, string name, string ip = null, int prefix = 0)
        {
            var d = _devices[deviceId];
            var i = new NetInterface { Id = deviceId + ":" + name, DeviceId = deviceId, Name = name, Ip = ip, Prefix = prefix };
            d.Interfaces.Add(i);
            _interfaces[i.Id] = i;
            return i;
        }

        /// <summary>Takes a device off the table together with its ports and cables.</summary>
        public bool RemoveDevice(string id)
        {
            var d = Device(id);
            if (d == null) return false;
            foreach (var i in d.Interfaces)
            {
                Links.RemoveAll(l => l.Has(i.Id));
                _interfaces.Remove(i.Id);
            }
            Devices.Remove(d);
            _devices.Remove(id);
            return true;
        }

        public NetDevice Device(string id)
        {
            NetDevice d;
            return id != null && _devices.TryGetValue(id, out d) ? d : null;
        }

        public NetInterface Interface(string id)
        {
            NetInterface i;
            return id != null && _interfaces.TryGetValue(id, out i) ? i : null;
        }

        public NetLink LinkOf(string interfaceId)
        {
            foreach (var l in Links)
                if (l.Has(interfaceId)) return l;
            return null;
        }

        /// <summary>Plugs a cable between two ports. Returns null on success, else why it is not allowed.</summary>
        public string Connect(string a, string b)
        {
            var ia = Interface(a);
            var ib = Interface(b);
            if (ia == null || ib == null) return "That port does not exist.";
            if (a == b) return "Pick two different ports.";
            if (ia.DeviceId == ib.DeviceId) return "A cable must join two different devices.";
            if (LinkOf(a) != null) return PortText(ia) + " is already in use. Remove its cable first.";
            if (LinkOf(b) != null) return PortText(ib) + " is already in use. Remove its cable first.";
            Links.Add(new NetLink { A = a, B = b });
            return null;
        }

        /// <summary>Unplugs the cable on this port. True when a cable was removed.</summary>
        public bool Disconnect(string interfaceId)
        {
            var l = LinkOf(interfaceId);
            if (l == null) return false;
            Links.Remove(l);
            return true;
        }

        public string PortText(NetInterface i) { return Device(i.DeviceId).Label + " " + i.Name; }

        // ---------------------------------------------------------------------------------------------- addresses

        public static bool TryParseIp(string text, out uint ip)
        {
            ip = 0;
            if (string.IsNullOrEmpty(text)) return false;
            var parts = text.Split('.');
            if (parts.Length != 4) return false;
            foreach (var p in parts)
            {
                int v;
                if (!int.TryParse(p, out v) || v < 0 || v > 255) return false;
                ip = (ip << 8) | (uint)v;
            }
            return true;
        }

        static uint Ip(string text)
        {
            uint ip;
            TryParseIp(text, out ip);
            return ip;
        }

        public static uint Mask(int prefix)
        {
            if (prefix <= 0) return 0u;
            if (prefix >= 32) return 0xFFFFFFFFu;
            return 0xFFFFFFFFu << (32 - prefix);
        }

        public static bool SameSubnet(uint a, uint b, int prefix)
        {
            uint m = Mask(prefix);
            return (a & m) == (b & m);
        }

        public static string FormatIp(uint ip)
        {
            return ((ip >> 24) & 255) + "." + ((ip >> 16) & 255) + "." + ((ip >> 8) & 255) + "." + (ip & 255);
        }

        public static string NetworkText(NetInterface i)
        {
            return FormatIp(Ip(i.Ip) & Mask(i.Prefix)) + "/" + i.Prefix;
        }

        // ------------------------------------------------------------------------------------------- connectivity

        /// <summary>Simulated echo request and reply between two hosts.</summary>
        public PingResult Ping(string sourceId, string targetId)
        {
            var r = new PingResult();
            var src = Device(sourceId);
            var dst = Device(targetId);
            if (src == null || dst == null)
            {
                r.Summary = "Unknown device.";
                r.Explanation = "The check needs two devices that exist in this topology.";
                return r;
            }

            string why, failDevice;
            if (!Route(src, dst, r.ForwardPath, out why, out failDevice))
            {
                r.Summary = "No reply: the request did not reach " + dst.Label + ".";
                r.Explanation = why;
                r.FailDevice = failDevice;
                return r;
            }
            r.RequestDelivered = true;
            if (!Route(dst, src, r.ReturnPath, out why, out failDevice))
            {
                r.Summary = "No reply: the request arrived, but the answer could not return.";
                r.Explanation = why;
                r.FailDevice = failDevice;
                return r;
            }
            r.Success = true;
            r.Summary = "Reply received from " + dst.Label + " (" + FirstIp(dst).Ip + ").";
            r.Explanation = PathText(r.ForwardPath);
            return r;
        }

        string PathText(List<string> path)
        {
            var names = new List<string>();
            foreach (var id in path)
            {
                string label = Device(Interface(id).DeviceId).Label;
                if (names.Count == 0 || names[names.Count - 1] != label) names.Add(label);
            }
            return "Path: " + string.Join("  >  ", names.ToArray());
        }

        static NetInterface FirstIp(NetDevice d)
        {
            foreach (var i in d.Interfaces)
                if (i.HasIp) return i;
            return null;
        }

        bool Route(NetDevice from, NetDevice to, List<string> path, out string why, out string failDevice)
        {
            why = null;
            failDevice = from.Id;
            var outIf = FirstIp(from);
            var dstIf = FirstIp(to);
            if (outIf == null) { why = from.Label + " has no IP address."; return false; }
            if (dstIf == null) { why = to.Label + " has no IP address."; failDevice = to.Id; return false; }
            uint dstIp = Ip(dstIf.Ip);
            var cur = from;

            for (int hop = 0; hop < 8; hop++)
            {
                failDevice = cur.Id;
                if (LinkOf(outIf.Id) == null)
                {
                    why = PortText(outIf) + " has no cable, so nothing can leave " + cur.Label + " toward " + NetworkText(outIf) + ".";
                    return false;
                }

                bool direct = SameSubnet(Ip(outIf.Ip), dstIp, outIf.Prefix);
                uint target;
                if (direct) target = dstIp;
                else
                {
                    if (string.IsNullOrEmpty(cur.Gateway))
                    {
                        why = to.Label + " is on another network and " + cur.Label + " has no default gateway to send it to.";
                        return false;
                    }
                    target = Ip(cur.Gateway);
                }

                var segment = new List<string>();
                if (!FindOnSegment(outIf.Id, target, segment))
                {
                    why = direct
                        ? cur.Label + " sent the packet out of " + outIf.Name + ", but " + to.Label + " (" + dstIf.Ip + ") is not on that cable segment. Check the cabling on network " + NetworkText(outIf) + "."
                        : cur.Label + " cannot reach its gateway " + cur.Gateway + " on its own network. Check the cable to the router.";
                    return false;
                }
                path.AddRange(segment);

                var arrived = Interface(segment[segment.Count - 1]);
                var dev = Device(arrived.DeviceId);
                if (dev == to) { failDevice = null; return true; }
                failDevice = dev.Id;
                if (dev.Kind != NetDeviceKind.Router)
                {
                    why = dev.Label + " is not a router, so it does not forward packets to other networks.";
                    return false;
                }

                NetInterface next = null;
                foreach (var i in dev.Interfaces)
                    if (i.HasIp && i != arrived && SameSubnet(Ip(i.Ip), dstIp, i.Prefix)) { next = i; break; }
                if (next == null)
                {
                    why = dev.Label + " has no interface on the destination network of " + dstIf.Ip + ", so it has no route.";
                    return false;
                }
                cur = dev;
                outIf = next;
            }
            why = "The packet passed through too many routers.";
            return false;
        }

        /// <summary>
        /// Searches one local network (cables and switches only) for the port that owns <paramref name="targetIp"/>.
        /// On success <paramref name="path"/> lists the ports the frame travels through, starting at the sender's.
        /// </summary>
        bool FindOnSegment(string fromInterface, uint targetIp, List<string> path)
        {
            var parent = new Dictionary<string, string>();
            var queue = new Queue<string>();
            parent[fromInterface] = null;
            queue.Enqueue(fromInterface);

            while (queue.Count > 0)
            {
                string sender = queue.Dequeue();
                var link = LinkOf(sender);
                if (link == null) continue;
                string peerId = link.Other(sender);
                if (parent.ContainsKey(peerId)) continue;
                parent[peerId] = sender;
                var peer = Interface(peerId);
                var dev = Device(peer.DeviceId);

                if (dev.Kind == NetDeviceKind.Switch)
                {
                    foreach (var port in dev.Interfaces)
                    {
                        if (parent.ContainsKey(port.Id)) continue;
                        parent[port.Id] = peerId;
                        queue.Enqueue(port.Id);
                    }
                    continue;
                }

                if (peer.HasIp && Ip(peer.Ip) == targetIp)
                {
                    var reversed = new List<string>();
                    for (string at = peerId; at != null; at = parent[at]) reversed.Add(at);
                    reversed.Reverse();
                    path.AddRange(reversed);
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>The lab's starter exercise: two small LANs joined by one router, with one cable missing.</summary>
    public static class NetworkScenario
    {
        public const string Source = "PC-A";
        public const string Target = "SRV";
        public const string RouterPort = "R1:G0/0/1";
        public const string SwitchPort = "SW-B:P1";

        public const string Goal = "PC-A cannot reach the Server. One cable is missing. Find it, connect it, then run the check.";
        public const string Takeaway = "A switch joins devices inside one network. A router joins different networks and forwards traffic between them.";
        public const string Note = "Conceptual demonstration. Addresses are documentation-only ranges. No real traffic is sent.";

        public static NetworkSim Create()
        {
            var sim = new NetworkSim();
            sim.AddDevice("PC-A", "PC-A", NetDeviceKind.PC, "A user's endpoint for accessing services.", "192.0.2.1");
            sim.AddInterface("PC-A", "ETH0", "192.0.2.10", 24);

            sim.AddDevice("SW-A", "Switch A", NetDeviceKind.Switch, "Connects devices within a local network.");
            for (int p = 1; p <= 4; p++) sim.AddInterface("SW-A", "P" + p);

            sim.AddDevice("R1", "Router R1", NetDeviceKind.Router, "Connects different networks and forwards traffic between them.");
            sim.AddInterface("R1", "G0/0/0", "192.0.2.1", 24);
            sim.AddInterface("R1", "G0/0/1", "198.51.100.1", 24);

            sim.AddDevice("SW-B", "Switch B", NetDeviceKind.Switch, "Connects devices within a local network.");
            for (int p = 1; p <= 4; p++) sim.AddInterface("SW-B", "P" + p);

            sim.AddDevice("SRV", "Server", NetDeviceKind.Server, "Provides a service to other devices.", "198.51.100.1");
            sim.AddInterface("SRV", "ETH0", "198.51.100.20", 24);

            sim.AddDevice("PC-B", "PC-B", NetDeviceKind.PC, "A user's endpoint for accessing services.", "198.51.100.1");
            sim.AddInterface("PC-B", "ETH0", "198.51.100.11", 24);

            sim.Connect("PC-A:ETH0", "SW-A:P1");
            sim.Connect("SW-A:P4", "R1:G0/0/0");
            sim.Connect("SRV:ETH0", "SW-B:P2");
            sim.Connect("PC-B:ETH0", "SW-B:P3");
            return sim;
        }

        /// <summary>Puts the starter cabling back and plugs the missing cable (used by Start Demo).</summary>
        public static void Solve(NetworkSim sim)
        {
            sim.Disconnect(RouterPort);
            sim.Disconnect(SwitchPort);
            sim.Connect(RouterPort, SwitchPort);
        }

        /// <summary>True when the cabling lets PC-A reach the Server and get an answer.</summary>
        public static bool IsSolved(NetworkSim sim) { return sim.Ping(Source, Target).Success; }
    }
}

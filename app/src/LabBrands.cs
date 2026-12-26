using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Switchsmith
{
    internal abstract class LabCli
    {
        private static readonly Dictionary<string, DemoState> files = new Dictionary<string, DemoState>();
        public string Key = "";
        public DemoState St;
        public Action<string> Out;
        public Action<List<string>> Print;
        public Action Save, Quit;
        public Action<string> Answer;
        public int PageLength = 24;

        public abstract string Prompt { get; }
        public abstract string More { get; }
        public abstract string[] Commands { get; }
        public abstract void Run(string text);
        public abstract void Leave();

        public static LabCli For(Brand b)
        {
            if (b == Brand.Aruba) return new ArubaLab();
            if (b == Brand.Huawei) return new HuaweiLab();
            if (b == Brand.Ale8 || b == Brand.Ale6) return new AleLab(b == Brand.Ale6);
            if (b == Brand.Exos) return new ExosLab();
            if (b == Brand.Procurve) return new ProcurveLab();
            if (b == Brand.Comware) return new ComwareLab();
            if (b == Brand.Dell10) return new DellLab();
            return b == Brand.Juniper ? new JuniperLab() : null;
        }

        public static void Prefill(DemoState s, SwitchModel m)
        {
            List<string> free = s.Ifs.ConvertAll(delegate(DemoIf i) { return i.Name; });
            foreach (DemoIf i in s.Ifs)
            {
                bool uplink = i.Name == m.Uplink, office = i.Name == free[4], off = i.Name == free[9];
                if (m.Brand is TagBrand) TagLab.Fill(i, uplink, office, off);
                else if (m.Brand == Brand.Comware)
                {
                    if (uplink) i.Lines.AddRange(new[] { "description Uplink-Core", "port link-type trunk", "port trunk permit vlan all" });
                    if (office) i.Lines.AddRange(new[] { "description Meeting-Room", "port access vlan 10" });
                    if (off) i.Lines.Add("shutdown");
                }
                else if (m.Brand == Brand.Dell10)
                {
                    if (uplink) i.Lines.AddRange(new[] { "description Uplink-Core", "switchport mode trunk", "switchport trunk allowed vlan 2,10,20,30,999" });
                    if (office) i.Lines.AddRange(new[] { "description Meeting-Room", "switchport access vlan 10" });
                    if (off) i.Lines.Add("shutdown");
                }
                else if (m.Brand == Brand.Aruba)
                {
                    if (uplink) i.Lines.Add("description Uplink-Core");
                    if (office) i.Lines.Add("description Meeting-Room");
                    if (!off) i.Lines.Add("no shutdown");
                    if (uplink) i.Lines.AddRange(new[] { "vlan trunk native 1", "vlan trunk allowed all" });
                    else i.Lines.Add("vlan access " + (office ? "10" : "1"));
                }
                else if (m.Brand == Brand.Huawei)
                {
                    if (uplink) i.Lines.AddRange(new[] { "description Uplink-Core", "port link-type trunk", "port trunk allow-pass vlan 2 to 4094" });
                    if (office) i.Lines.AddRange(new[] { "description Meeting-Room", "port link-type access", "port default vlan 10" });
                    if (off) i.Lines.Add("shutdown");
                }
                else if (m.Brand == Brand.Juniper)
                {
                    if (uplink) i.Lines.AddRange(new[] { "set description Uplink-Core", "set unit 0 family ethernet-switching interface-mode trunk", "set unit 0 family ethernet-switching vlan members all" });
                    if (office) i.Lines.AddRange(new[] { "set description Meeting-Room", "set unit 0 family ethernet-switching interface-mode access", "set unit 0 family ethernet-switching vlan members OFFICE" });
                    if (off) i.Lines.Add("set disable");
                }
            }
        }

        protected void Say(params string[] lines) { foreach (string l in lines) Out(l + "\r\n"); }
        protected static string[] Words(string text) { return text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); }
        protected static string Long(DemoIf i) { return Ports.Parse(i.Name).Long; }

        protected DemoIf Named(string name)
        {
            PortName p = Ports.Parse(name);
            DemoIf i = p == null ? null : St.Find(name);
            return i != null && (name.Equals(p.Long, StringComparison.OrdinalIgnoreCase) || name.Equals(p.Short, StringComparison.OrdinalIgnoreCase)) ? i : null;
        }

        protected void Store(string name, DemoState s) { lock (files) files[Key + "|" + name] = s.Clone(); }
        protected bool Remove(string name) { lock (files) return files.Remove(Key + "|" + name); }

        protected DemoState Load(string name)
        {
            DemoState s;
            lock (files) return files.TryGetValue(Key + "|" + name, out s) ? s.Clone() : null;
        }

        protected void Become(DemoState s)
        {
            St.Hostname = s.Hostname;
            St.Extra = s.Extra;
            foreach (DemoIf i in s.Ifs) St.Find(i.Name).Lines = i.Lines;
            St.Vlans.Clear();
            foreach (KeyValuePair<int, string> v in s.Vlans) St.Vlans[v.Key] = v.Value;
        }

        protected static int Vlan(string text)
        {
            int v;
            return int.TryParse(text, out v) && v >= 1 && v <= 4094 ? v : 0;
        }

        protected static SortedSet<int> Set(string text) { return new SortedSet<int>(ConfigFile.VlanList(text)); }

        protected static string Text(SortedSet<int> set, string dash, string comma)
        {
            List<string> parts = new List<string>();
            int start = 0, prev = 0;
            foreach (int v in set)
            {
                if (start > 0 && v == prev + 1) { prev = v; continue; }
                if (start > 0) parts.Add(start == prev ? "" + start : start + dash + prev);
                start = prev = v;
            }
            if (start > 0) parts.Add(start == prev ? "" + start : start + dash + prev);
            return string.Join(comma, parts.ToArray());
        }

        protected static void Put(DemoIf i, string key, string line, string[] order)
        {
            if (key != null) i.Lines.RemoveAll(delegate(string l) { return l == key || l.StartsWith(key + " "); });
            if (line == null || i.Lines.Contains(line)) return;
            int rank = Rank(line, order), at = i.Lines.Count;
            for (int k = 0; k < i.Lines.Count; k++) if (Rank(i.Lines[k], order) > rank) { at = k; break; }
            i.Lines.Insert(at, line);
        }

        private static int Rank(string line, string[] order)
        {
            for (int k = 0; k < order.Length; k++) if (line.StartsWith(order[k])) return k;
            return order.Length;
        }

        protected static string Get(DemoIf i, string key)
        {
            string l = i.Lines.Find(delegate(string s) { return s.StartsWith(key + " "); });
            return l == null ? "" : l.Substring(key.Length + 1);
        }
    }

    internal sealed class ArubaLab : LabCli
    {
        private static readonly string[] Order = { "description", "no shutdown", "shutdown", "no routing", "vlan access", "vlan trunk native", "vlan trunk allowed", "spanning-tree bpdu-guard", "spanning-tree port-type" };
        private string mode = "exec", label = "";
        private int vlan;
        private List<DemoIf> on = new List<DemoIf>();

        public override string More { get { return "-- MORE --, next page: Space, next line: Enter, quit: q"; } }

        public override string[] Commands
        {
            get
            {
                if (mode == "exec") return new[] { "configure terminal", "show interface brief", "show running-config", "show running-config interface <PORT>", "show vlan", "show version", "copy running-config checkpoint <NAME>", "checkpoint rollback <NAME>", "erase checkpoint <NAME>", "write memory", "no page", "exit" };
                if (mode == "config") return new[] { "hostname <NAME>", "vlan <ID>", "no vlan <ID>", "interface <PORT>", "interface <PORT>-<PORT>", "exit", "end" };
                if (mode == "vlan") return new[] { "name <NAME>", "exit", "end" };
                return new[] { "description <TEXT>", "shutdown", "no shutdown", "vlan access <ID>", "vlan trunk native <ID>", "vlan trunk allowed <LIST>", "spanning-tree port-type admin-edge", "spanning-tree bpdu-guard", "no <COMMAND>", "exit", "end" };
            }
        }

        public override string Prompt
        {
            get { return St.Hostname + (mode == "exec" ? "# " : mode == "config" ? "(config)# " : mode == "vlan" ? "(config-vlan-" + vlan + ")# " : label.Length > 0 ? "(config-if-<" + label + ">)# " : "(config-if)# "); }
        }

        public override void Leave() { mode = "exec"; }
        private void Bad(string word) { Say("Invalid input: " + word); }

        public override void Run(string text)
        {
            string[] w = Words(text);
            string t = string.Join(" ", w);
            if (t.StartsWith("!")) return;
            if (w[0] == "show") { Show(w, t); return; }
            if (t == "no page") { PageLength = 0; return; }
            if (t == "page") { PageLength = 24; return; }
            if (t == "write memory" || t == "copy running-config startup-config")
            {
                System.Threading.Thread.Sleep(200);
                Save();
                Say("Copying configuration: [Success]");
                return;
            }
            if (mode == "exec")
            {
                if (t == "configure terminal" || t == "configure") mode = "config";
                else if (t == "exit") Quit();
                else if (t.StartsWith("copy running-config checkpoint ") && w.Length == 4) { Store(w[3], St); Say("Copying configuration: [Success]"); }
                else if (t.StartsWith("checkpoint rollback ") && w.Length == 3)
                {
                    DemoState s = Load(w[2]);
                    if (s == null) Say("Checkpoint " + w[2] + " does not exist");
                    else { Become(s); Say("Copying configuration: [Success]"); }
                }
                else if (t.StartsWith("erase checkpoint ") && w.Length == 3) { if (!Remove(w[2])) Say("Checkpoint " + w[2] + " does not exist"); }
                else Bad(w[0]);
                return;
            }
            if (t == "end") { mode = "exec"; return; }
            if (t == "exit") { mode = mode == "config" ? "exec" : "config"; return; }
            if (w[0] == "interface" && w.Length == 2) { Interface(w[1]); return; }
            if (w[0] == "vlan" && w.Length == 2)
            {
                int v = Vlan(w[1]);
                if (v == 0) { Bad(w[1]); return; }
                if (!St.Vlans.ContainsKey(v)) St.Vlans[v] = "VLAN" + v;
                vlan = v;
                mode = "vlan";
                return;
            }
            if (mode == "config" || mode == "vlan" && w[0] != "name")
            {
                if (w[0] == "hostname" && w.Length == 2) St.Hostname = w[1];
                else if (t.StartsWith("no vlan ") && w.Length == 3 && Vlan(w[2]) > 1) St.Vlans.Remove(Vlan(w[2]));
                else Bad(w[0]);
                return;
            }
            if (mode == "vlan")
            {
                if (w.Length == 2) St.Vlans[vlan] = w[1];
                else Bad(w.Length > 2 ? w[2] : "name");
                return;
            }
            foreach (DemoIf i in on) if (!Apply(i, w, t)) return;
        }

        private void Interface(string spec)
        {
            List<string> names = new List<string>();
            foreach (string part in spec.Split(','))
            {
                string[] ends = part.Split('-');
                DemoIf a = Named(ends[0]), b = ends.Length == 2 ? Named(ends[1]) : a;
                if (a == null || b == null || ends.Length > 2) { Bad(spec); return; }
                for (int i = St.Ifs.IndexOf(a); i <= St.Ifs.IndexOf(b); i++) names.Add(St.Ifs[i].Name);
            }
            on = names.ConvertAll(delegate(string n) { return St.Find(n); });
            label = on.Count > 1 ? spec : "";
            mode = "if";
        }

        private bool Apply(DemoIf i, string[] w, string t)
        {
            bool no = w[0] == "no";
            string c = no ? t.Substring(2).Trim() : t;
            if (c == "shutdown")
            {
                i.Lines.Remove("shutdown");
                Put(i, "no shutdown", no ? "no shutdown" : null, Order);
            }
            else if (c == "description" && no || c.StartsWith("description ")) Put(i, "description", no ? null : c, Order);
            else if (c == "spanning-tree port-type admin-edge" || c == "spanning-tree bpdu-guard") Put(i, c, no ? null : c, Order);
            else if (c == "routing") { if (!no) { Say("Error: routing is not available on the lab switch"); return false; } }
            else if (Regex.IsMatch(c, @"^vlan access \d+$"))
            {
                int v = Vlan(c.Substring(12));
                if (!no && !St.Vlans.ContainsKey(v)) { Say("VLAN " + c.Substring(12) + " does not exist"); return false; }
                if (no && Get(i, "vlan access") != "" + v) { Bad(c); return false; }
                Clear(i);
                Put(i, null, "vlan access " + (no ? 1 : v), Order);
            }
            else if (Regex.IsMatch(c, @"^vlan trunk native \d+$"))
            {
                if (no) { if (Get(i, "vlan trunk allowed").Length == 0) { Clear(i); Put(i, null, "vlan access 1", Order); } else Put(i, "vlan trunk native", "vlan trunk native 1", Order); }
                else Trunk(i, "" + Vlan(c.Substring(18)), null);
            }
            else if (Regex.IsMatch(c, @"^vlan trunk allowed (all|[\d,\-]+)$"))
            {
                string list = c.Substring(19), old = Get(i, "vlan trunk allowed");
                if (!no) Trunk(i, null, list == "all" ? "all" : old == "all" ? "all" : Text(Set((old.Length > 0 ? old + "," : "") + list), "-", ","));
                else
                {
                    SortedSet<int> set = Set(old == "all" ? "1-4094" : old);
                    set.ExceptWith(Set(list == "all" ? "1-4094" : list));
                    Put(i, "vlan trunk allowed", set.Count == 0 ? null : "vlan trunk allowed " + Text(set, "-", ","), Order);
                }
            }
            else { Bad(no && w.Length > 1 ? w[1] : w[0]); return false; }
            return true;
        }

        private static void Clear(DemoIf i) { i.Lines.RemoveAll(delegate(string l) { return l.StartsWith("vlan "); }); }

        private static void Trunk(DemoIf i, string native, string allowed)
        {
            string had = Get(i, "vlan trunk native"), list = allowed ?? Get(i, "vlan trunk allowed");
            Clear(i);
            Put(i, null, "vlan trunk native " + (native ?? (had.Length > 0 ? had : "1")), Order);
            if (list.Length > 0) Put(i, null, "vlan trunk allowed " + list, Order);
        }

        private void Show(string[] w, string t)
        {
            List<string> o = new List<string>();
            string rule = new string('-', 110);
            if (t == "show version") o.AddRange(new[] { new string('-', 77), "ArubaOS-CX", "(c) Copyright 2017-2024 Hewlett Packard Enterprise Development LP", new string('-', 77), "Version      : " + St.Version, "Active Image : primary", "", "Simulated by Switchsmith" });
            else if (t == "show interface brief")
            {
                o.AddRange(new[] { rule, "Port      Native  Mode   Type           Enabled Status  Reason                  Speed   Description", "          VLAN                                                                  (Mb/s)", rule });
                foreach (DemoIf i in St.Ifs)
                {
                    bool trunk = Get(i, "vlan trunk native").Length > 0, enabled = i.Lines.Contains("no shutdown"), up = enabled && i.Link;
                    string d = Get(i, "description");
                    o.Add(i.Name.PadRight(10) + (trunk ? Get(i, "vlan trunk native") : Get(i, "vlan access")).PadRight(8) + (trunk ? "trunk" : "access").PadRight(7) + (Ports.Parse(i.Name).Number > 48 ? "SFP+SR" : "1GbT").PadRight(15)
                        + (enabled ? "yes" : "no").PadRight(8) + (up ? "up" : "down").PadRight(8) + (up ? "" : enabled ? "Waiting for link" : "Administratively down").PadRight(24) + (up ? "1000" : "--").PadRight(8) + (d.Length == 0 ? "--" : d));
                }
            }
            else if (t == "show vlan")
            {
                o.AddRange(new[] { rule, "VLAN  Name                              Status  Reason                  Type        Interfaces", rule });
                foreach (KeyValuePair<int, string> v in St.Vlans) o.Add(("" + v.Key).PadRight(6) + v.Value.PadRight(34) + "up      ok                      " + (v.Key == 1 ? "default" : "static"));
            }
            else if (t == "show running-config")
            {
                o.AddRange(new[] { "Current configuration:", "!", "!Version ArubaOS-CX " + St.Version, "hostname " + St.Hostname, "ssh server vrf default", "vlan 1" });
                foreach (KeyValuePair<int, string> v in St.Vlans) if (v.Key > 1) o.AddRange(new[] { "vlan " + v.Key, "    name " + v.Value });
                o.AddRange(new[] { "spanning-tree", "interface mgmt", "    no shutdown", "    ip dhcp" });
                foreach (DemoIf i in St.Ifs) Port(o, i);
                o.AddRange(new[] { "interface vlan 1", "    ip dhcp", "!", "https-server vrf default" });
            }
            else if (t.StartsWith("show running-config interface ") && w.Length == 4 && Named(w[3]) != null) { Port(o, Named(w[3])); o.Add("    exit"); }
            else { Bad(w.Length > 1 ? w[w.Length - 1] : "show"); return; }
            Print(o);
        }

        private static void Port(List<string> o, DemoIf i)
        {
            o.Add("interface " + i.Name);
            foreach (string l in i.Lines) o.Add("    " + l);
        }
    }

    internal sealed class HuaweiLab : LabCli
    {
        private static readonly string[] Order = { "description", "shutdown", "port link-type", "port default vlan", "port trunk pvid", "undo port trunk allow-pass", "port trunk allow-pass", "stp" };
        private string mode = "user", label = "";
        private int vlan;
        private List<DemoIf> on = new List<DemoIf>();

        public override string More { get { return "  ---- More ----"; } }

        public override string[] Commands
        {
            get
            {
                if (mode == "user") return new[] { "system-view", "display interface description", "display interface brief", "display port vlan", "display vlan", "display current-configuration", "display current-configuration interface <PORT>", "display version", "save", "screen-length 0 temporary", "quit" };
                if (mode == "system") return new[] { "sysname <NAME>", "vlan <ID>", "vlan batch <LIST>", "undo vlan <ID>", "interface <PORT>", "port-group group-member <PORT> to <PORT>", "clear configuration interface <PORT>", "quit", "return" };
                if (mode == "vlan") return new[] { "name <NAME>", "description <TEXT>", "quit", "return" };
                return new[] { "description <TEXT>", "shutdown", "undo shutdown", "port link-type access", "port link-type trunk", "port default vlan <ID>", "port trunk pvid vlan <ID>", "port trunk allow-pass vlan <LIST>", "stp edged-port enable", "undo <COMMAND>", "quit", "return" };
            }
        }

        public override string Prompt
        {
            get { return mode == "user" ? "<" + St.Hostname + ">" : "[" + St.Hostname + (mode == "system" ? "" : mode == "vlan" ? "-vlan" + vlan : "-" + label) + "]"; }
        }

        public override void Leave() { mode = "user"; }

        private bool Bad(string text, int at)
        {
            Say(new string(' ', Prompt.Length + Math.Max(0, at)) + "^", "Error: Unrecognized command found at '^' position.");
            return false;
        }

        public override void Run(string text)
        {
            string[] w = Words(text);
            string t = string.Join(" ", w);
            if (w[0] == "display") { Display(w, t); return; }
            if (t == "return" && mode != "user") { mode = "user"; return; }
            if (mode == "user")
            {
                if (t == "system-view") { Say("Enter system view, return user view with Ctrl+Z."); mode = "system"; }
                else if (t == "quit") Quit();
                else if (t == "screen-length 0 temporary") { PageLength = 0; Say("Info: The configuration takes effect on the current user terminal interface only."); }
                else if (t == "save")
                {
                    Out("The current configuration will be written to the device.\r\nAre you sure to continue?[Y/N]");
                    Answer = delegate(string a)
                    {
                        if (!a.Trim().StartsWith("y", StringComparison.OrdinalIgnoreCase)) return;
                        Save();
                        Say("Now saving the current configuration to the slot 0.", "Save the configuration successfully.");
                    };
                }
                else Bad(text, 0);
                return;
            }
            if (t == "quit") { mode = mode == "system" ? "user" : "system"; return; }
            if (w[0] == "interface" && w.Length == 2)
            {
                DemoIf i = Named(w[1]);
                if (i == null) { Say("Error: Wrong parameter found at '^' position."); return; }
                on = new List<DemoIf> { i };
                label = Long(i);
                mode = "if";
                return;
            }
            if (w[0] == "vlan" && w.Length == 2 && Vlan(w[1]) > 0)
            {
                vlan = Vlan(w[1]);
                if (!St.Vlans.ContainsKey(vlan)) St.Vlans[vlan] = "";
                mode = "vlan";
                return;
            }
            if (mode == "system") { System(w, t, text); return; }
            if (mode == "vlan")
            {
                if (w[0] == "name" && w.Length == 2) St.Vlans[vlan] = w[1];
                else if (w[0] != "description" || w.Length < 2) Bad(text, 0);
                return;
            }
            foreach (DemoIf i in on) if (!Apply(i, w, t, text)) return;
        }

        private void System(string[] w, string t, string text)
        {
            if (w[0] == "sysname" && w.Length == 2) St.Hostname = w[1];
            else if (t.StartsWith("vlan batch ")) { foreach (int v in Set(List(t.Substring(11)))) if (!St.Vlans.ContainsKey(v)) St.Vlans[v] = ""; Say("Info: This operation may take a few seconds. Please wait for a moment...done."); }
            else if (t.StartsWith("undo vlan ") && w.Length == 3 && Vlan(w[2]) > 1) St.Vlans.Remove(Vlan(w[2]));
            else if (t.StartsWith("port-group group-member ") && w.Length == 5 && w[3] == "to" && Named(w[2]) != null && Named(w[4]) != null)
            {
                int a = St.Ifs.IndexOf(Named(w[2])), b = St.Ifs.IndexOf(Named(w[4]));
                if (b < a) { Bad(text, 0); return; }
                on = St.Ifs.GetRange(a, b - a + 1);
                label = "port-group";
                mode = "group";
            }
            else if (t.StartsWith("clear configuration interface ") && w.Length == 4 && Named(w[3]) != null)
            {
                DemoIf i = Named(w[3]);
                Out("Warning: All configurations of the interface will be cleared, and its state will be shutdown. Continue? [Y/N] :");
                Answer = delegate(string a)
                {
                    if (!a.Trim().StartsWith("y", StringComparison.OrdinalIgnoreCase)) return;
                    i.Lines.Clear();
                    i.Lines.Add("shutdown");
                    Say("Info: Total " + "1 command(s) executed, 1 successful, 0 failed.");
                };
            }
            else Bad(text, 0);
        }

        private static string List(string text) { return Regex.Replace(Regex.Replace(text.Trim(), @"\s+to\s+", "-"), @"\s+", ","); }

        private static SortedSet<int> Allowed(DemoIf i)
        {
            SortedSet<int> s = Set(List(Get(i, "port trunk allow-pass vlan")));
            if (!i.Lines.Contains("undo port trunk allow-pass vlan 1")) s.Add(1);
            return s;
        }

        private bool Apply(DemoIf i, string[] w, string t, string text)
        {
            bool undo = w[0] == "undo";
            string c = undo ? t.Substring(4).Trim() : t, type = Get(i, "port link-type");
            if (undo && w.Length < 2) { Say("Error:Incomplete command found at '^' position."); return false; }
            if (c == "shutdown") Put(i, "shutdown", undo ? null : "shutdown", Order);
            else if (undo && c == "description" || !undo && c.StartsWith("description ")) Put(i, "description", undo ? null : c, Order);
            else if (c == "stp edged-port enable" && !undo || c == "stp edged-port" && undo) Put(i, "stp edged-port", undo ? null : c, Order);
            else if (Regex.IsMatch(c, undo ? "^port link-type$" : "^port link-type (access|trunk|hybrid)$"))
            {
                string next = undo ? "" : w[2];
                if (next == type) return true;
                if (i.Lines.Exists(delegate(string l) { return l.StartsWith("port ") && !l.StartsWith("port link-type") || l.StartsWith("undo port "); })) { Say("Error: Please renew the default configurations."); return false; }
                Put(i, "port link-type", undo ? null : c, Order);
            }
            else if (Regex.IsMatch(c, undo ? "^port default vlan$" : @"^port default vlan \d+$"))
            {
                if (type != "access") { Say("Error: The port link-type is not access."); return false; }
                int v = undo ? 1 : Vlan(w[3]);
                if (!St.Vlans.ContainsKey(v)) { Say("Error: The VLAN does not exist."); return false; }
                Put(i, "port default vlan", v == 1 ? null : "port default vlan " + v, Order);
            }
            else if (Regex.IsMatch(c, undo ? "^port trunk pvid vlan$" : @"^port trunk pvid vlan \d+$"))
            {
                if (type != "trunk") { Say("Error: The port link-type is not trunk."); return false; }
                Put(i, "port trunk pvid", undo || w[4] == "1" ? null : c, Order);
            }
            else if (Regex.IsMatch(c, @"^port trunk allow-pass vlan (all|\d+( to \d+)?( \d+( to \d+)?)*)$"))
            {
                if (type != "trunk") { Say("Error: The port link-type is not trunk."); return false; }
                string list = c.Substring(27);
                if (Regex.Matches(list.Replace(" to ", "-"), @"\S+").Count > 10) { Say("Error: Too many parameters found at '^' position."); return false; }
                SortedSet<int> now = Allowed(i), delta = Set(list == "all" ? "1-4094" : List(list));
                if (undo) now.ExceptWith(delta); else now.UnionWith(delta);
                Put(i, "undo port trunk allow-pass vlan", now.Contains(1) ? null : "undo port trunk allow-pass vlan 1", Order);
                now.Remove(1);
                Put(i, "port trunk allow-pass vlan", now.Count == 0 ? null : "port trunk allow-pass vlan " + Text(now, " to ", " "), Order);
            }
            else return Bad(text, 0);
            return true;
        }

        private static string Shorter(DemoIf i)
        {
            return Long(i).Replace("XGigabitEthernet", "XGE").Replace("GigabitEthernet", "GE");
        }

        private void Display(string[] w, string t)
        {
            List<string> o = new List<string>();
            if (t == "display version") o.AddRange(new[] { "Huawei Versatile Routing Platform Software", "VRP (R) software, Version 5.170 (S5735 " + St.Version + ")", "Copyright (C) 2000-2021 HUAWEI TECH Co., Ltd.", "HUAWEI " + St.Model + " Routing Switch uptime is 12 weeks, 3 days, 4 hours, 18 minutes", "Simulated by Switchsmith" });
            else if (t == "display interface description" || t == "display interface brief")
            {
                bool brief = w[2] == "brief";
                o.AddRange(new[] { "PHY: Physical", "*down: administratively down", "(l): loopback", "(s): spoofing", "(b): BFD down", "(e): ETHOAM down" });
                o.Add(brief ? "Interface                   PHY   Protocol  InUti OutUti   inErrors  outErrors" : "Interface                     PHY     Protocol Description");
                foreach (DemoIf i in St.Ifs)
                {
                    string phy = i.Lines.Contains("shutdown") ? "*down" : i.Link ? "up" : "down", line = phy == "up" ? "up" : "down";
                    o.Add(brief ? Long(i).PadRight(28) + phy.PadRight(6) + line.PadRight(8) + "     0%     0%          0          0" : (Shorter(i).PadRight(30) + phy.PadRight(8) + line.PadRight(9) + Get(i, "description")).TrimEnd());
                }
                o.Add(brief ? "NULL0                       up    up(s)        0%     0%          0          0" : "NULL0                         up      up(s)");
                o.Add(brief ? "Vlanif1                     up    up           --     --          0          0" : "Vlanif1                       up      up");
            }
            else if (t == "display port vlan")
            {
                o.AddRange(new[] { "Port                        Link Type    PVID  Trunk VLAN List", new string('-', 79) });
                foreach (DemoIf i in St.Ifs)
                {
                    string type = Get(i, "port link-type"), v = Get(i, "port default vlan");
                    o.Add(Long(i).PadRight(28) + (type.Length > 0 ? type : "auto").PadRight(13) + (v.Length > 0 ? v : "1").PadRight(6) + (type == "trunk" ? Text(Allowed(i), "-", " ") : type.Length == 0 ? "1-4094" : "-"));
                }
            }
            else if (t == "display vlan")
            {
                o.AddRange(new[] { "The total number of vlans is : " + St.Vlans.Count, new string('-', 80), "VID  Type    Ports", new string('-', 80) });
                foreach (int v in St.Vlans.Keys) o.Add(("" + v).PadRight(5) + "common");
            }
            else if (t == "display current-configuration")
            {
                o.AddRange(new[] { "!Software Version " + St.Version, "#", "sysname " + St.Hostname, "#", "vlan batch " + Text(new SortedSet<int>(new List<int>(St.Vlans.Keys).FindAll(delegate(int v) { return v > 1; })), " to ", " "), "#" });
                foreach (KeyValuePair<int, string> v in St.Vlans) if (v.Key > 1 && v.Value.Length > 0) o.AddRange(new[] { "vlan " + v.Key, " name " + v.Value });
                o.AddRange(new[] { "#", "interface Vlanif1", " ip address 10.0.1.2 255.255.255.0", "#", "interface MEth0/0/1", "#" });
                foreach (DemoIf i in St.Ifs) Port(o, i);
                o.AddRange(new[] { "interface NULL0", "#", "user-interface con 0", " authentication-mode aaa", "#", "return" });
            }
            else if (t.StartsWith("display current-configuration interface ") && w.Length == 4 && Named(w[3]) != null) { o.Add("#"); Port(o, Named(w[3])); o.Add("return"); }
            else { Bad(t, 8); return; }
            Print(o);
        }

        private static void Port(List<string> o, DemoIf i)
        {
            o.Add("interface " + Long(i));
            foreach (string l in i.Lines) o.Add(" " + l);
            o.Add("#");
        }
    }

    internal sealed class JuniperLab : LabCli
    {
        private static readonly Regex[] Known =
        {
            new Regex(@"^interfaces (ge|xe|et|mge)-\d+/\d+/\d+ (description (""[^""]*""|\S+)|disable|unit 0 family ethernet-switching( interface-mode (access|trunk)| vlan members \S+)?|unit 0 family inet address \S+)$", RegexOptions.Compiled),
            new Regex(@"^vlans [A-Za-z][\w\-]* (vlan-id \d+|description (""[^""]*""|\S+))$", RegexOptions.Compiled),
            new Regex(@"^system (host-name \S+|services ssh)$", RegexOptions.Compiled),
            new Regex(@"^protocols rstp( interface \S+( edge| no-root-port)?| bpdu-block-on-edge)?$", RegexOptions.Compiled),
        };
        private static readonly Regex Single = new Regex(@"^(.* (?:description|interface-mode|vlan-id|host-name)) \S.*$", RegexOptions.Compiled);
        private bool config;
        private string path = "";
        private List<string> draft = new List<string>();

        public override string More { get { return "---(more)---"; } }

        public override string[] Commands
        {
            get
            {
                if (!config) return new[] { "configure", "configure exclusive", "show interfaces terse", "show interfaces descriptions", "show vlans", "show configuration", "show configuration | display set", "show configuration interfaces <port> | display set", "show version", "file delete <file>", "exit" };
                return new[] { "set <statement>", "delete <statement>", "edit <path>", "top", "up", "show", "show | display set", "rename vlans <name> to <name>", "commit", "commit and-quit", "rollback 0", "save <file>", "load override <file>", "exit" };
            }
        }

        public override string Prompt
        {
            get { return "\r\n{master:0}" + (config ? "[edit" + (path.Length > 0 ? " " + path : "") + "]" : "") + "\r\nadmin@" + St.Hostname + (config ? "# " : "> "); }
        }

        public override void Leave() { }

        private static List<string> Lines(DemoState s)
        {
            List<string> o = new List<string> { "system host-name " + s.Hostname };
            foreach (string l in s.Extra) if (l.StartsWith("system ")) o.Add(l);
            foreach (DemoIf i in s.Ifs) foreach (string l in i.Lines) o.Add("interfaces " + i.Name + " " + l.Substring(4));
            foreach (string l in s.Extra) if (l.StartsWith("protocols ")) o.Add(l);
            foreach (KeyValuePair<int, string> v in s.Vlans) o.Add("vlans " + v.Value + " vlan-id " + v.Key);
            foreach (string l in s.Extra) if (l.StartsWith("vlans ")) o.Add(l);
            return o;
        }

        private static bool Under(string line, string start) { return start.Length == 0 || line == start || line.StartsWith(start + " "); }
        private string Full(string rest) { return path.Length > 0 ? path + " " + rest : rest; }

        public override void Run(string text)
        {
            string t = Regex.Replace(text.Trim(), @"\s+", " ");
            if (config) Config(t); else Operate(t);
        }

        private bool Known1(string line) { return Array.Exists(Known, delegate(Regex r) { return r.IsMatch(line); }); }

        private void Syntax(string t, bool command)
        {
            Say(new string(' ', ("admin@" + St.Hostname + "> ").Length) + "^", command ? "unknown command." : "syntax error.");
        }

        private void Operate(string t)
        {
            Match m;
            if (t == "configure" || t == "configure exclusive" || t == "configure private")
            {
                if (t.EndsWith("exclusive")) Say("warning: uncommitted changes will be discarded on exit");
                Say("Entering configuration mode");
                draft = Lines(St);
                path = "";
                config = true;
            }
            else if (t == "exit" || t == "quit") Quit();
            else if (t == "set cli screen-length 0") { PageLength = 0; Say("Screen length set to 0"); }
            else if ((m = Regex.Match(t, @"^set cli screen-width (\d+)$")).Success) Say("Screen width set to " + m.Groups[1].Value);
            else if (t == "set cli complete-on-space off") Say("Disabling complete-on-space");
            else if ((m = Regex.Match(t, @"^file delete (\S+)$")).Success) { if (!Remove(m.Groups[1].Value)) Say("rm: " + m.Groups[1].Value + ": No such file or directory"); }
            else if (t == "show version") Print(new List<string> { "fpc0:", new string('-', 74), "Hostname: " + St.Hostname, "Model: " + St.Model.ToLowerInvariant(), "Junos: " + St.Version, "JUNOS OS Kernel 64-bit", "Simulated by Switchsmith" });
            else if (t == "show interfaces terse")
            {
                List<string> o = new List<string> { "Interface               Admin Link Proto    Local                 Remote" };
                foreach (DemoIf i in St.Ifs)
                {
                    bool off = i.Lines.Contains("set disable"), up = i.Link && !off;
                    o.Add(i.Name.PadRight(24) + (off ? "down " : "up   ") + " " + (up ? "up" : "down"));
                    if (i.Lines.Exists(delegate(string l) { return l.StartsWith("set unit 0"); })) o.Add((i.Name + ".0").PadRight(24) + "up    " + (up ? "up  " : "down") + " eth-switch");
                }
                o.AddRange(new[] { "irb                     up    up", "me0                     up    down", "vme                     up    down" });
                Print(o);
            }
            else if (t == "show interfaces descriptions")
            {
                List<string> o = new List<string> { "Interface       Admin Link Description" };
                foreach (DemoIf i in St.Ifs) { string d = Get(i, "set description"); if (d.Length > 0) o.Add(i.Name.PadRight(16) + (i.Lines.Contains("set disable") ? "down " : "up   ") + " " + (i.Link ? "up  " : "down") + " " + d.Trim('"')); }
                Print(o);
            }
            else if (t == "show vlans")
            {
                List<string> o = new List<string> { "", "Routing instance        VLAN name             Tag          Interfaces" };
                foreach (KeyValuePair<int, string> v in St.Vlans) o.Add("default-switch          " + v.Value.PadRight(22) + v.Key);
                Print(o);
            }
            else if (t == "show configuration" || t.StartsWith("show configuration ")) Show(Lines(St), t.Substring(18), "", St);
            else Syntax(t, !t.StartsWith("show ") && !t.StartsWith("set "));
        }

        private void Show(List<string> lines, string rest, string under, DemoState whole)
        {
            string[] pipes = rest.Split('|');
            string where = pipes[0].Trim();
            if (under.Length > 0) where = (under + " " + where).Trim();
            List<string> got = lines.FindAll(delegate(string l) { return Under(l, where); });
            string pipe = pipes.Length > 1 ? pipes[1].Trim() : "";
            Match save = Regex.Match(pipe, @"^save (\S+)$");
            if (pipes.Length > 2 || pipe.Length > 0 && pipe != "display set" && !save.Success) { Syntax(rest, false); return; }
            if (save.Success) { Store(save.Groups[1].Value, whole); Say("Wrote " + got.Count + " lines of output to '" + save.Groups[1].Value + "'"); return; }
            Print(pipe == "display set" ? got.ConvertAll(delegate(string l) { return "set " + l; }) : Tree(got, where));
        }

        private static List<string> Parts(string line)
        {
            List<string> r = new List<string>();
            MatchCollection w = Regex.Matches(line, @"""[^""]*""|\S+");
            for (int i = 0; i < w.Count; i++)
            {
                string v = w[i].Value;
                bool pair = v == "unit" || v == "family" || v == "interface" || i == w.Count - 2;
                if (pair && i + 1 < w.Count) v += " " + w[++i].Value;
                r.Add(v);
            }
            return r;
        }

        private static List<string> Tree(List<string> lines, string under)
        {
            List<string> o = new List<string>(), open = new List<string>();
            foreach (string l in lines)
            {
                string rest = l.Length > under.Length ? l.Substring(under.Length).Trim() : "";
                if (rest.Length == 0) continue;
                List<string> parts = Parts(rest);
                int same = 0;
                while (same < open.Count && same < parts.Count - 1 && open[same] == parts[same]) same++;
                while (open.Count > same) { open.RemoveAt(open.Count - 1); o.Add(new string(' ', open.Count * 4) + "}"); }
                while (open.Count < parts.Count - 1) { o.Add(new string(' ', open.Count * 4) + parts[open.Count] + " {"); open.Add(parts[open.Count]); }
                o.Add(new string(' ', open.Count * 4) + parts[parts.Count - 1] + ";");
            }
            while (open.Count > 0) { open.RemoveAt(open.Count - 1); o.Add(new string(' ', open.Count * 4) + "}"); }
            return o;
        }

        private void Config(string t)
        {
            Match m;
            if (t == "top") path = "";
            else if (t == "up") path = path.Contains(" ") ? path.Substring(0, path.LastIndexOf(' ')) : "";
            else if ((m = Regex.Match(t, @"^edit ((interfaces|vlans|protocols|system)( \S.*)?)$")).Success && path.Length == 0) path = m.Groups[1].Value;
            else if (t == "exit configuration-mode" || t == "exit" && path.Length == 0 || t == "quit" && path.Length == 0)
            {
                if (string.Join("\n", draft.ToArray()) == string.Join("\n", Lines(St).ToArray())) { Close(); return; }
                Out("The configuration has been changed but not committed\r\nDiscard uncommitted changes? [yes,no] (yes) ");
                Answer = delegate(string a) { if (!a.Trim().StartsWith("n")) Close(); };
            }
            else if (t == "exit" || t == "quit") path = "";
            else if (t.StartsWith("set ")) Set1(Full(t.Substring(4)), t);
            else if (t.StartsWith("delete ") || t == "delete" && path.Length > 0)
            {
                string what = t == "delete" ? path : Full(t.Substring(7));
                if (draft.RemoveAll(delegate(string l) { return Under(l, what); }) == 0) Say("warning: statement not found");
            }
            else if ((m = Regex.Match(t, @"^rename vlans (\S+) to (\S+)$")).Success && path.Length == 0)
            {
                string from = "vlans " + m.Groups[1].Value + " ";
                if (!draft.Exists(delegate(string l) { return l.StartsWith(from); })) Say("error: statement not found");
                for (int i = 0; i < draft.Count; i++) if (draft[i].StartsWith(from)) draft[i] = "vlans " + m.Groups[2].Value + " " + draft[i].Substring(from.Length);
            }
            else if (t == "rollback" || t == "rollback 0") { draft = Lines(St); Say("load complete"); }
            else if (t == "commit" || t == "commit and-quit" || t == "commit check") Commit(t);
            else if ((m = Regex.Match(t, @"^load override (\S+)$")).Success)
            {
                DemoState s = Load(m.Groups[1].Value);
                if (s == null) Say("error: cannot open " + m.Groups[1].Value + ": No such file or directory");
                else { draft = Lines(s); Say("load complete"); }
            }
            else if (t == "show" || t.StartsWith("show ")) Show(draft, t.Substring(4), path, St);
            else Syntax(t, true);
        }

        private void Close()
        {
            config = false;
            path = "";
            Say("Exiting configuration mode");
        }

        private void Set1(string line, string t)
        {
            Match list = Regex.Match(line, @"^(.* vlan members) \[ (.+) \]$");
            if (list.Success)
            {
                foreach (string v in Words(list.Groups[2].Value)) Set1(list.Groups[1].Value + " " + v, t);
                return;
            }
            if (!Known1(line)) { Syntax(t, false); return; }
            Match one = Single.Match(line);
            int at = -1;
            if (one.Success)
            {
                at = draft.FindIndex(delegate(string l) { return l.StartsWith(one.Groups[1].Value + " "); });
                if (at >= 0) draft.RemoveAt(at);
                Match quoted = Regex.Match(line, @"^(.* description) ""([^""\s;]+)""$");
                if (quoted.Success) line = quoted.Groups[1].Value + " " + quoted.Groups[2].Value;
            }
            if (draft.Contains(line)) return;
            if (at >= 0) draft.Insert(at, line); else draft.Add(line);
        }

        private string Refusal()
        {
            Dictionary<string, string> ids = new Dictionary<string, string>();
            foreach (string l in draft)
            {
                Match v = Regex.Match(l, @"^vlans (\S+) vlan-id (\d+)$");
                if (!v.Success) continue;
                if (ids.ContainsValue(v.Groups[2].Value)) return "[edit vlans " + v.Groups[1].Value + "]\r\n  'vlan-id'\r\n    vlan-id " + v.Groups[2].Value + " is used by another VLAN";
                ids[v.Groups[1].Value] = v.Groups[2].Value;
            }
            Dictionary<string, int> members = new Dictionary<string, int>();
            foreach (string l in draft)
            {
                Match v = Regex.Match(l, @"^(interfaces \S+) unit 0 family ethernet-switching vlan members (\S+)$");
                if (!v.Success) continue;
                string p = v.Groups[1].Value, name = v.Groups[2].Value, head = "[edit " + p + " unit 0 family]\r\n  'ethernet-switching'\r\n    ";
                if (!ids.ContainsKey(name) && name != "all" && !Regex.IsMatch(name, @"^\d+-\d+$") && !ids.ContainsValue(name)) return head + "VLAN " + name + " is not defined";
                int n;
                members.TryGetValue(p, out n);
                members[p] = n + 1;
                if (!draft.Contains(p + " unit 0 family ethernet-switching interface-mode trunk") && (n > 0 || name == "all" || name.Contains("-"))) return head + "Access interface can be part of only one VLAN";
            }
            return null;
        }

        private void Commit(string t)
        {
            System.Threading.Thread.Sleep(150);
            string why = Refusal();
            if (why != null) { Say(why, "error: commit failed: (statements constraint check failed)"); return; }
            if (t == "commit check") { Say("configuration check succeeds"); return; }
            DemoState next = St.Clone();
            next.Extra.Clear();
            next.Vlans.Clear();
            foreach (DemoIf i in next.Ifs) i.Lines.Clear();
            foreach (string l in draft)
            {
                Match m = Regex.Match(l, @"^interfaces (\S+) (.+)$");
                DemoIf port = m.Success ? next.Find(m.Groups[1].Value) : null;
                Match v = Regex.Match(l, @"^vlans (\S+) vlan-id (\d+)$");
                if (port != null) port.Lines.Add("set " + m.Groups[2].Value);
                else if (v.Success) next.Vlans[int.Parse(v.Groups[2].Value, CultureInfo.InvariantCulture)] = v.Groups[1].Value;
                else if (l.StartsWith("system host-name ")) next.Hostname = l.Substring(17);
                else if (!m.Success) next.Extra.Add(l);
            }
            Become(next);
            draft = Lines(St);
            Save();
            Say("configuration check succeeds", "commit complete");
            if (t.EndsWith("and-quit")) Close();
        }
    }
}

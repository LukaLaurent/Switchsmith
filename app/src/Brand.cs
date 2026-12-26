using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Switchsmith
{
    internal class Brand
    {
        public static readonly Brand Cisco = new Brand();
        public static readonly Brand Arista = new AristaBrand();
        public static readonly Brand Aruba = new ArubaBrand();
        public static readonly Brand Huawei = new HuaweiBrand();
        public static readonly Brand Juniper = new JuniperBrand();
        public static readonly Brand Ale8 = new Ale8Brand();
        public static readonly Brand Ale6 = new Ale6Brand();
        public static readonly Brand Procurve = new ProcurveBrand();
        public static readonly Brand Comware = new ComwareBrand();
        public static readonly Brand Exos = new ExosBrand();
        public static readonly Brand Dell10 = new Dell10Brand();
        public static readonly Brand[] All = { Cisco, Ale8, Ale6, Aruba, Procurve, Comware, Huawei, Juniper, Exos, Dell10, Arista };

        private static readonly Regex HuaweiRx = new Regex(@"^(<[^<>\s]{1,64}>|\[[~*]?(?!edit\b|OK\]|confirm\])[A-Za-z0-9_.\-/:]{1,128}\])$", RegexOptions.Compiled);
        private static readonly Regex JuniperRx = new Regex(@"^[A-Za-z0-9_.\-]{1,32}@[A-Za-z0-9_.\-]{1,64}[>#]$", RegexOptions.Compiled);

        private static readonly Regex AleRx = new Regex(@"^[A-Za-z0-9_.\-/]{0,64}->$", RegexOptions.Compiled);
        private static readonly Regex ExosRx = new Regex(@"^(?:\* ?)?(?:Slot-\d+ )?([A-Za-z0-9_.\-]{1,64})\.\d+ [#>]$", RegexOptions.Compiled);

        public virtual string Id { get { return "cisco"; } }
        public virtual string Name { get { return "Cisco"; } }
        public virtual string DefaultMode { get { return "auto"; } }
        public virtual bool CopiesWhole { get { return true; } }
        public virtual bool VlansInConfig { get { return false; } }
        public virtual string Escape { get { return "\x1a"; } }
        protected virtual string Copy { get { return "switchsmith-before.cfg"; } }

        public static Brand Get(string id)
        {
            foreach (Brand b in All) if (b.Id == id) return b;
            return Cisco;
        }

        public static Brand Of(Host h)
        {
            if (h == null) return Cisco;
            SwitchModel m = h.Kind == "demo" ? Catalog.Find(h.DemoModel) : null;
            return m != null ? m.Brand : Get(h.Brand);
        }

        public static Brand FromPrompt(string line)
        {
            string l = (line ?? "").TrimEnd();
            if (AleRx.IsMatch(l)) return Ale8;
            if (ExosRx.IsMatch(l)) return Exos;
            return HuaweiRx.IsMatch(l) ? Huawei : JuniperRx.IsMatch(l) ? Juniper : null;
        }

        public static Brand FromVersion(string text)
        {
            if (Regex.IsMatch(text, @"^\s*Arista\b", RegexOptions.Multiline)) return Arista;
            if (Regex.IsMatch(text, @"\b(ArubaOS-CX|AOS-CX)\b")) return Aruba;
            if (Regex.IsMatch(text, @"^\s*Image stamp:", RegexOptions.Multiline)) return Procurve;
            if (Regex.IsMatch(text, @"^.*\bDell\b.*\bOS10\b", RegexOptions.Multiline)) return Dell10;
            return text.Contains("ERROR: Invalid entry") ? Ale8 : Cisco;
        }

        private static readonly KeyValuePair<string, string>[] Signs =
        {
            new KeyValuePair<string, string>("juniper", @"^(set|delete) (unit \d|interfaces |vlans |system |protocols |description|disable)"),
            new KeyValuePair<string, string>("exos", @"^(configure (vlan|ports) |create vlan |(enable|disable) ports? |unconfigure )"),
            new KeyValuePair<string, string>("ale8", @"^(interfaces port |(no )?vlan \S+ members |vlan \S+ admin-state )"),
            new KeyValuePair<string, string>("ale6", @"^(interfaces \S+ (admin|alias) |vlan \S+ (no )?(port default|802\.1q) )"),
            new KeyValuePair<string, string>("comware", @"^((undo )?port (access|trunk permit) vlan |interface range \S+ to |save force)"),
            new KeyValuePair<string, string>("huawei", @"^((undo )?port (default|trunk allow-pass) vlan |port-group |vlan batch |sysname |system-view|(undo )?port link-type |undo )"),
            new KeyValuePair<string, string>("aruba", @"^(no )?vlan (access|trunk (native|allowed)) "),
            new KeyValuePair<string, string>("procurve", @"^(no )?(un)?tagged (vlan )?[\d{]"),
            new KeyValuePair<string, string>("dell10", @"^interface (range )?ethernet ?\d+/\d+/\d+"),
            new KeyValuePair<string, string>("arista", @"^interface et(hernet)?\d+(/\d+)?$"),
            new KeyValuePair<string, string>("cisco", @"^((no )?switchport\b|(no )?spanning-tree (portfast|bpduguard|guard)|channel-group |power inline|(no )?ip dhcp snooping|authentication |mab$|storm-control |interface (range )?(gi|te|fa|twe|fo|hu)|hostname |configure terminal)"),
        };

        public static Brand FromCommands(IEnumerable<string> lines)
        {
            List<string> text = new List<string>();
            foreach (string l in lines) text.Add(Switchsmith.Cisco.Norm(l));
            foreach (KeyValuePair<string, string> sign in Signs)
                if (text.Exists(delegate(string l) { return Regex.IsMatch(l, sign.Value); })) return Get(sign.Key);
            return null;
        }

        public bool Understands(Brand other) { return other == this || other == Cisco && (this == Arista || this == Dell10); }

        public virtual string Sample { get { return "Gi1/0/1"; } }
        public virtual string Starter { get { return "description {{description}}\nswitchport mode access\nswitchport access vlan {{vlan}}\nspanning-tree portfast\nno shutdown"; } }
        public virtual bool Flat { get { return LeavePort.Length == 0; } }
        public virtual Brand Refine(Session s) { return this; }
        public virtual List<string> Exact(Session s, List<string> lines) { return lines; }

        public static string PromptName(string line)
        {
            string l = (line ?? "").TrimEnd();
            Brand b = FromPrompt(l);
            if (b == Ale8) return l.Substring(0, l.Length - 2);
            if (b == Exos) return ExosRx.Match(l).Groups[1].Value;
            if (b == Juniper) return l.Substring(l.IndexOf('@') + 1).TrimEnd('>', '#');
            return b == Huawei ? l.Trim('<', '>', '[', ']', '~', '*') : "";
        }

        public virtual bool IsError(string line) { return Switchsmith.Cisco.IsError(line); }

        public string FirstError(string output)
        {
            foreach (string l in Switchsmith.Cisco.SplitLines(output)) if (IsError(l)) return l.Trim();
            return null;
        }

        protected static string LongName(string port)
        {
            PortName p = Ports.Parse(port);
            return p == null ? port : p.Long;
        }

        protected static string Spec(string block) { return block.StartsWith("range ") ? block.Substring(6) : block; }
        protected static string Num(int v) { return v.ToString(CultureInfo.InvariantCulture); }

        public virtual void Prepare(Session s) { }
        public virtual void Leave(Session s) { s.Run("end", 8000); }
        public virtual bool InConfig(string line) { return line.Contains("("); }

        public virtual List<PortStatus> Status(Session s)
        {
            string o = s.Run("show interfaces status", 30000);
            List<PortStatus> list = Switchsmith.Cisco.ParseStatus(o);
            if (list.Count == 0) throw new InvalidOperationException(FirstError(o) ?? L.T("noPortsFound"));
            return list;
        }

        public virtual string PortLines(Session s, string port, out string error)
        {
            string o = s.Run("show running-config interface " + LongName(port), 20000);
            error = FirstError(o);
            return Switchsmith.Cisco.InterfaceBody(o);
        }

        public string PortLines(Session s, string port)
        {
            string error;
            return PortLines(s, port, out error);
        }

        public virtual string Running(Session s) { return s.Run("show running-config", 120000); }

        public virtual void AddVlans(Session s, ConfigFile f) { f.AddVlans(s.Run("show vlan brief", 30000)); }

        public virtual List<string> Ranges(List<string> ports)
        {
            return Ports.RangeCommands(ports).ConvertAll(delegate(string r) { return "range " + r; });
        }

        public virtual List<string> OpenScript { get { return new List<string> { "configure terminal" }; } }
        public virtual List<string> CloseScript { get { return new List<string> { "end" }; } }
        public virtual List<string> SaveScript { get { return new List<string> { "write memory" }; } }
        public virtual string LeavePort { get { return "exit"; } }
        public virtual List<string> ResetScript(string block) { return new List<string> { "default interface " + block }; }
        public virtual string EnterCommand(string block) { return "interface " + block; }
        public virtual string RemoveVlan(int id) { return "no vlan " + Num(id); }

        public virtual List<string> VlanScript(int id, string name)
        {
            List<string> l = new List<string> { "vlan " + Num(id) };
            if (name.Length > 0) l.Add("name " + name);
            l.Add("exit");
            return l;
        }

        public virtual void Open(Session s)
        {
            string o = s.Run("configure terminal", 10000);
            if (!s.CursorLine.Contains("(config")) throw new InvalidOperationException(FirstError(o) ?? L.T("noConfigMode"));
        }

        public virtual string AddVlan(Session s, int id, string name)
        {
            string error = FirstError(s.Run("vlan " + Num(id), 10000));
            if (error == null && name.Length > 0) error = FirstError(s.Run("name " + name, 10000));
            if (s.CursorLine.Contains("(config-vlan")) error = error ?? FirstError(s.Run("exit", 10000));
            return error;
        }

        public virtual string Reset(Session s, string block) { return FirstError(s.Run("default interface " + block, 20000)); }

        public virtual string Enter(Session s, string block)
        {
            string error = FirstError(s.Run(EnterCommand(block), 10000));
            return error == null && !s.CursorLine.Contains("(config-if") ? L.T("noIfMode") : error;
        }

        public virtual string Send(Session s, string line)
        {
            string o = s.Run(line, 15000);
            string error = FirstError(o);
            if (error == null) return null;
            bool dot1q = Switchsmith.Cisco.Norm(line) == Switchsmith.Cisco.Dot1q;
            if (dot1q && error.Contains("Invalid input")) return null;
            if (dot1q || !Switchsmith.Cisco.WantsEncapsulation(o)) return error;
            return FirstError(s.Run(Switchsmith.Cisco.Dot1q, 15000)) ?? FirstError(s.Run(line, 15000));
        }

        public virtual string Close(Session s) { s.Run("end", 10000); return null; }
        public virtual void GiveUp(Session s) { Close(s); }

        public virtual bool Save(Session s, out string output)
        {
            output = s.Run("write memory", 120000, true);
            return output.Contains("[OK]");
        }

        private string Flash(Session s)
        {
            Match m = Regex.Match(s.Run("dir", 60000), @"Directory of ([A-Za-z][A-Za-z0-9_\-]*:)");
            return (m.Success ? m.Groups[1].Value : "flash:") + Copy;
        }

        public virtual bool Keep(Session s, out string output)
        {
            output = s.Run("copy running-config " + Flash(s), 120000, true);
            return output.IndexOf("copied", StringComparison.OrdinalIgnoreCase) >= 0 && FirstError(output) == null;
        }

        public virtual bool Restore(Session s, string backup, out string output)
        {
            output = s.Run("configure replace " + Flash(s) + " force", 300000, true);
            return output.IndexOf("Rollback Done", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public virtual void DropCopy(Session s) { s.Run("delete /force " + Flash(s), 20000, true); }

        protected bool Same(Session s, string backup)
        {
            if (string.IsNullOrEmpty(backup) || !File.Exists(backup)) return true;
            ConfigDiff d = ConfigFile.Parse(File.ReadAllText(backup)).Against(ConfigFile.Parse(Running(s)));
            return d.Changed.Count == 0 && d.Missing.Count == 0;
        }

        public virtual List<string> BackLines(List<string> lines) { return lines; }
        public virtual string Check(List<string> expected, string after) { return Switchsmith.Cisco.CheckApplied(expected, after); }

        public virtual List<string> Action(string what, string value, PortFacts now)
        {
            switch (what)
            {
                case "on": return new List<string> { "no shutdown" };
                case "off": return new List<string> { "shutdown" };
                case "restart": return new List<string> { "shutdown", "no shutdown" };
                case "desc": return new List<string> { value.Length == 0 ? "no description" : "description " + value };
                case "vlan": return new List<string> { "switchport mode access", "switchport access vlan " + value };
                case "allowed": return new List<string> { "switchport trunk allowed vlan " + value };
                default: return new List<string> { "switchport mode " + what };
            }
        }

        protected static SortedSet<int> VlanSet(string text)
        {
            string t = (text ?? "").Trim();
            if (t == "all") t = "1-4094";
            t = Regex.Replace(t, @"\s+to\s+", "-");
            return new SortedSet<int>(ConfigFile.VlanList(Regex.Replace(t, @"\s+", ",")));
        }

        protected static List<string> VlanParts(IEnumerable<int> set, string between)
        {
            List<string> parts = new List<string>();
            int start = -1, prev = -1;
            foreach (int v in set)
            {
                if (start >= 0 && v == prev + 1) { prev = v; continue; }
                if (start >= 0) parts.Add(start == prev ? Num(start) : Num(start) + between + Num(prev));
                start = prev = v;
            }
            if (start >= 0) parts.Add(start == prev ? Num(start) : Num(start) + between + Num(prev));
            return parts;
        }

        protected static List<string> Extra(string wanted, PortFacts now, string between)
        {
            SortedSet<int> set = VlanSet(now != null && now.Mode == "trunk" && Regex.IsMatch(now.Vlan, @"^[\d,\- ]+$") ? now.Vlan : "all");
            set.ExceptWith(VlanSet(wanted));
            return VlanParts(set, between);
        }

        protected static List<string> Normal(string text)
        {
            List<string> r = new List<string>();
            foreach (string l in Switchsmith.Cisco.SplitLines(text)) if (l.Trim().Length > 0) r.Add(Switchsmith.Cisco.Norm(l));
            return r;
        }

        protected static string Missing(List<string> missing) { return missing.Count == 0 ? null : string.Join("\n", missing.ToArray()); }

        protected static List<string> OneByOne(List<string> ports)
        {
            return Ports.Segments(ports, false).ConvertAll(delegate(string r) { return (Ports.Parse(r) == null ? "range " : "") + r; });
        }

        protected static List<string> VlanLines(string start, List<string> parts, int most, string between)
        {
            List<string> r = new List<string>();
            for (int i = 0; i < parts.Count; i += most) r.Add(start + string.Join(between, parts.GetRange(i, Math.Min(most, parts.Count - i)).ToArray()));
            return r;
        }

        protected static bool SameVlans(List<string> expected, List<string> have, string allow, string deny, bool one)
        {
            SortedSet<int> want = new SortedSet<int>(), gone = new SortedSet<int>(), real = new SortedSet<int>();
            if (one) real.Add(1);
            foreach (string l in expected)
            {
                if (l.StartsWith(allow)) { SortedSet<int> v = VlanSet(l.Substring(allow.Length)); want.UnionWith(v); gone.ExceptWith(v); }
                else if (l.StartsWith(deny)) { SortedSet<int> v = VlanSet(l.Substring(deny.Length)); gone.UnionWith(v); want.ExceptWith(v); }
            }
            foreach (string l in have)
            {
                if (l.StartsWith(allow)) real.UnionWith(VlanSet(l.Substring(allow.Length)));
                else if (l.StartsWith(deny)) real.ExceptWith(VlanSet(l.Substring(deny.Length)));
            }
            return want.IsSubsetOf(real) && !gone.Overlaps(real);
        }
    }

    internal sealed class AristaBrand : Brand
    {
        public override string Id { get { return "arista"; } }
        public override string Name { get { return "Arista"; } }
        public override string Sample { get { return "Et1"; } }
        public override string DefaultMode { get { return "access"; } }

        public override void AddVlans(Session s, ConfigFile f) { f.AddVlans(s.Run("show vlan", 30000)); }
        public override List<string> Ranges(List<string> ports) { return OneByOne(ports); }
        public override string EnterCommand(string block) { return "interface " + Spec(block); }
        public override List<string> ResetScript(string block) { return new List<string> { "default interface " + Spec(block) }; }
        public override string Reset(Session s, string block) { return FirstError(s.Run("default interface " + Spec(block), 20000)); }

        public override bool Save(Session s, out string output)
        {
            output = s.Run("write memory", 120000, true);
            return FirstError(output) == null && Regex.IsMatch(output, @"\[OK\]|Copy completed successfully");
        }

        public override bool Keep(Session s, out string output)
        {
            output = s.Run("copy running-config flash:" + Copy, 120000, true);
            return FirstError(output) == null && output.Contains("Copy completed successfully");
        }

        public override bool Restore(Session s, string backup, out string output)
        {
            output = s.Run("configure replace flash:" + Copy, 300000, true);
            return FirstError(output) == null && Same(s, backup);
        }

        public override void DropCopy(Session s) { s.Run("delete flash:" + Copy, 20000, true); }

        public override string Check(List<string> expected, string after)
        {
            bool plain = !Normal(after).Exists(delegate(string l) { return l.StartsWith("switchport mode ") || l == "no switchport"; });
            return base.Check(plain ? expected.FindAll(delegate(string l) { return Switchsmith.Cisco.Norm(l) != "switchport mode access"; }) : expected, after);
        }
    }

    internal sealed class ArubaBrand : Brand
    {
        private const string Point = "switchsmith-before";
        private static readonly Regex BriefRx = new Regex(@"^(\d+/\d+/\d+)\s+(\S+)\s+(access|trunk|routed|--|native-tagged|native-untagged)\s+(.+?)\s+(yes|no)\s+(up|down)\s+(.*)$", RegexOptions.Compiled);
        private static readonly Regex VlanRx = new Regex(@"^(\d{1,4})\s+(\S.*?)\s+(up|down)\s", RegexOptions.Compiled);

        public override string Id { get { return "aruba"; } }
        public override string Name { get { return "Aruba CX"; } }
        public override string Sample { get { return "1/1/1"; } }
        public override string Starter { get { return "description {{description}}\nvlan access {{vlan}}\nspanning-tree port-type admin-edge\nno shutdown"; } }
        public override string DefaultMode { get { return "access"; } }

        public override bool IsError(string line)
        {
            string t = line.TrimStart();
            return t.StartsWith("Invalid input") || t.StartsWith("% ") || t.StartsWith("Error", StringComparison.OrdinalIgnoreCase)
                || Regex.IsMatch(t, @"^(VLAN|Interface|Checkpoint)\b.*\b(does not exist|not found|cannot)\b", RegexOptions.IgnoreCase);
        }

        public override void Prepare(Session s) { s.Run("no page", 8000); }

        public static List<PortStatus> ParseBrief(string output)
        {
            List<PortStatus> list = new List<PortStatus>();
            foreach (string raw in Switchsmith.Cisco.SplitLines(output))
            {
                Match m = BriefRx.Match(raw.TrimEnd());
                if (!m.Success) continue;
                PortStatus p = new PortStatus();
                p.Port = Ports.Normalize(m.Groups[1].Value);
                string mode = m.Groups[3].Value;
                p.Vlan = mode == "access" ? m.Groups[2].Value : mode == "routed" ? "routed" : mode == "--" ? "" : "trunk";
                p.Type = m.Groups[4].Value;
                bool up = m.Groups[6].Value == "up";
                p.Status = up ? "connected" : m.Groups[5].Value == "no" ? "disabled" : "notconnect";
                Match end = Regex.Match(m.Groups[7].Value, up ? @"^(\S+)\s*(.*)$" : @"^.*?(--|\d+)(?:\s+(.*))?$");
                if (end.Success)
                {
                    if (up) p.Speed = end.Groups[1].Value == "--" ? "" : end.Groups[1].Value;
                    p.Name = end.Groups[2].Value.Trim();
                    if (p.Name == "--") p.Name = "";
                }
                list.Add(p);
            }
            return list;
        }

        public override List<PortStatus> Status(Session s)
        {
            string o = s.Run("show interface brief", 30000);
            List<PortStatus> list = ParseBrief(o);
            if (list.Count == 0) throw new InvalidOperationException(FirstError(o) ?? L.T("noPortsFound"));
            return list;
        }

        public override string PortLines(Session s, string port, out string error)
        {
            string body = base.PortLines(s, port, out error);
            return string.Join("\n", Switchsmith.Cisco.SplitLines(body).FindAll(delegate(string l) { return l.Trim() != "exit"; }).ToArray());
        }

        public override void AddVlans(Session s, ConfigFile f)
        {
            foreach (string l in Switchsmith.Cisco.SplitLines(s.Run("show vlan", 30000)))
            {
                Match m = VlanRx.Match(l);
                if (m.Success) f.AddVlan(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), m.Groups[2].Value);
            }
        }

        public override List<string> Ranges(List<string> ports) { return OneByOne(ports); }

        private static string Span(string block)
        {
            List<string> ports = DeployPlan.BlockPorts(block);
            return ports.Count < 2 ? Spec(block) : ports[0] + "-" + ports[ports.Count - 1];
        }

        public override string EnterCommand(string block) { return "interface " + Span(block); }
        public override List<string> ResetScript(string block) { return new List<string> { "! " + L.F("resetEach", Span(block)) }; }

        private static bool Plain(string line)
        {
            string n = Switchsmith.Cisco.Norm(line);
            return n.Length == 0 || n == "shutdown" || n == "no shutdown" || n == "no routing" || n == "vlan access 1" || n == "exit";
        }

        public override string Reset(Session s, string block)
        {
            foreach (string port in DeployPlan.BlockPorts(block))
            {
                string error;
                List<string> lines = Switchsmith.Cisco.SplitLines(PortLines(s, port, out error));
                if (error != null) return error;
                error = Enter(s, port);
                if (error != null) return error;
                for (int i = lines.Count - 1; i >= 0; i--)
                    if (!Plain(lines[i])) s.Run(lines[i].StartsWith("no ") ? lines[i].Substring(3) : "no " + lines[i], 15000);
                s.Run("no shutdown", 15000);
                s.Run("exit", 5000);
                List<string> left = Switchsmith.Cisco.SplitLines(PortLines(s, port)).FindAll(delegate(string l) { return !Plain(l); });
                if (left.Count > 0) return L.F("resetLeft", string.Join(", ", left.ToArray()));
            }
            return null;
        }

        public override bool Save(Session s, out string output)
        {
            output = s.Run("write memory", 120000, true);
            return FirstError(output) == null && Regex.IsMatch(output, @"success|\[OK\]", RegexOptions.IgnoreCase);
        }

        public override bool Keep(Session s, out string output)
        {
            s.Run("erase checkpoint " + Point, 30000, true);
            output = s.Run("copy running-config checkpoint " + Point, 120000, true);
            return FirstError(output) == null;
        }

        public override bool Restore(Session s, string backup, out string output)
        {
            output = s.Run("checkpoint rollback " + Point, 300000, true);
            return FirstError(output) == null && Same(s, backup);
        }

        public override void DropCopy(Session s) { s.Run("erase checkpoint " + Point, 30000, true); }

        public override List<string> BackLines(List<string> lines)
        {
            List<string> r = new List<string>(lines);
            if (!r.Contains("no shutdown") && !r.Contains("shutdown")) r.Add("shutdown");
            return r;
        }

        public override List<string> Action(string what, string value, PortFacts now)
        {
            switch (what)
            {
                case "vlan": return new List<string> { "vlan access " + value };
                case "access": return new List<string> { "vlan access 1" };
                case "trunk": return new List<string> { "vlan trunk native 1", "vlan trunk allowed all" };
                case "allowed":
                    List<string> l = new List<string> { "vlan trunk allowed " + value };
                    l.AddRange(VlanLines("no vlan trunk allowed ", Extra(value, now, "-"), 20, ","));
                    return l;
                default: return base.Action(what, value, now);
            }
        }

        public override string Check(List<string> expected, string after)
        {
            List<string> have = Normal(after), want = expected.ConvertAll(delegate(string l) { return Switchsmith.Cisco.Norm(l); }), missing = new List<string>();
            bool vlans = SameVlans(want, have, "vlan trunk allowed ", "no vlan trunk allowed ", false);
            for (int i = 0; i < want.Count; i++)
            {
                string n = want[i];
                if (n.Length == 0 || n == "exit" || n == "end" || have.Contains(n)) continue;
                if (n.StartsWith("vlan trunk allowed ") || n.StartsWith("no vlan trunk allowed ")) { if (!vlans) missing.Add(expected[i]); continue; }
                if (n == "shutdown") { if (have.Contains("no shutdown")) missing.Add(expected[i]); continue; }
                if (n == "no shutdown") { if (have.Contains("shutdown")) missing.Add(expected[i]); continue; }
                if (n == "vlan access 1" && !have.Exists(delegate(string h) { return h.StartsWith("vlan "); })) continue;
                if (n.StartsWith("no "))
                {
                    string what = n.Substring(3);
                    if (have.Exists(delegate(string h) { return h == what || h.StartsWith(what + " "); })) missing.Add(expected[i]);
                    continue;
                }
                missing.Add(expected[i]);
            }
            return Missing(missing);
        }
    }

    internal class HuaweiBrand : Brand
    {
        private const string Allow = "port trunk allow-pass vlan ";
        private static readonly Regex RowRx = new Regex(@"^\s*([A-Za-z0-9]+?\d+(?:/\d+)+)(?:\([^)]*\))*\s+(\S+)\s+(\S+)\s?(.*)$", RegexOptions.Compiled);

        public override string Id { get { return "huawei"; } }
        public override string Name { get { return "Huawei"; } }
        public override bool CopiesWhole { get { return false; } }
        public override bool VlansInConfig { get { return true; } }
        public override bool IsError(string line) { return line.TrimStart().StartsWith("Error", StringComparison.Ordinal); }
        public override void Leave(Session s) { s.Run("return", 8000); }
        public override bool InConfig(string line) { return line.StartsWith("["); }

        public override void Prepare(Session s)
        {
            s.Run("screen-length 0 temporary", 8000);
        }

        public override Brand Refine(Session s)
        {
            s.Version = s.Run("display version", 20000);
            return Regex.IsMatch(s.Version, @"H3C|Comware", RegexOptions.IgnoreCase) ? Comware : Huawei;
        }

        public override string Sample { get { return "GigabitEthernet1/0/1"; } }
        public override string Starter { get { return "description {{description}}\nport link-type access\nport default vlan {{vlan}}\nstp edged-port enable\nundo shutdown"; } }

        private static string Port(string name)
        {
            Match m = Regex.Match(name, @"^(GE|XGE|Eth)(\d.*)$");
            if (!m.Success) return Ports.IsVirtual(name) ? null : Ports.Normalize(name);
            return Ports.Normalize((m.Groups[1].Value == "GE" ? "Gi" : m.Groups[1].Value == "XGE" ? "XG" : "Et") + m.Groups[2].Value);
        }

        public static List<PortStatus> ParseStatus(string description, string vlans)
        {
            Dictionary<string, string[]> modes = new Dictionary<string, string[]>();
            foreach (string l in Switchsmith.Cisco.SplitLines(vlans))
            {
                string[] w = l.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string port = w.Length < 3 ? null : Port(w[0]);
                if (port != null) modes[port] = w;
            }
            List<PortStatus> list = new List<PortStatus>();
            foreach (string l in Switchsmith.Cisco.SplitLines(description))
            {
                Match m = RowRx.Match(l.TrimEnd());
                string port = m.Success ? Port(m.Groups[1].Value) : null;
                if (port == null || m.Groups[1].Value.StartsWith("MEth")) continue;
                PortStatus p = new PortStatus();
                p.Port = port;
                p.Name = m.Groups[4].Value.Trim();
                string phy = m.Groups[2].Value;
                p.Status = phy.StartsWith("up") ? "connected" : phy.StartsWith("*") ? "disabled" : "notconnect";
                string[] v;
                if (modes.TryGetValue(port, out v)) p.Vlan = v[1] == "trunk" ? "trunk" : v[2];
                list.Add(p);
            }
            return list;
        }

        public override List<PortStatus> Status(Session s)
        {
            string o = s.Run("display interface description", 30000);
            List<PortStatus> list = ParseStatus(o, s.Run("display port vlan", 30000));
            if (list.Count == 0) throw new InvalidOperationException(FirstError(o) ?? L.T("noPortsFound"));
            return list;
        }

        public override string PortLines(Session s, string port, out string error)
        {
            string o = s.Run("display current-configuration interface " + LongName(port), 20000);
            error = FirstError(o);
            return Switchsmith.Cisco.InterfaceBody(o);
        }

        public override string Running(Session s) { return s.Run("display current-configuration", 120000); }
        public override void AddVlans(Session s, ConfigFile f) { }
        public override List<string> Ranges(List<string> ports) { return OneByOne(ports); }

        public override List<string> OpenScript { get { return new List<string> { "system-view" }; } }
        public override List<string> CloseScript { get { return new List<string> { "return" }; } }
        public override List<string> SaveScript { get { return new List<string> { "save" }; } }
        public override string LeavePort { get { return "quit"; } }
        public override string RemoveVlan(int id) { return "undo vlan " + Num(id); }

        public override List<string> VlanScript(int id, string name)
        {
            List<string> l = base.VlanScript(id, name);
            l[l.Count - 1] = "quit";
            return l;
        }

        public override List<string> ResetScript(string block)
        {
            List<string> r = new List<string>();
            foreach (string p in DeployPlan.BlockPorts(block))
                r.AddRange(new[] { "clear configuration interface " + LongName(p), "interface " + LongName(p), " undo shutdown", " quit" });
            return r;
        }

        public override string EnterCommand(string block)
        {
            List<string> ports = DeployPlan.BlockPorts(block);
            return ports.Count < 2 ? "interface " + LongName(ports.Count == 1 ? ports[0] : block) : "port-group group-member " + LongName(ports[0]) + " to " + LongName(ports[ports.Count - 1]);
        }

        public override void Open(Session s)
        {
            string o = s.Run("system-view", 10000);
            if (!InConfig(s.CursorLine)) throw new InvalidOperationException(FirstError(o) ?? L.T("noConfigMode"));
        }

        public override string AddVlan(Session s, int id, string name)
        {
            string error = FirstError(s.Run("vlan " + Num(id), 10000));
            if (error != null) return error;
            if (name.Length > 0) error = FirstError(s.Run("name " + name, 10000));
            s.Run("quit", 10000);
            return error;
        }

        public override string Reset(Session s, string block)
        {
            foreach (string p in DeployPlan.BlockPorts(block))
            {
                string error = FirstError(s.Run("clear configuration interface " + LongName(p), 20000, true)) ?? Enter(s, p);
                if (error != null) return error;
                s.Run("undo shutdown", 15000);
                s.Run("quit", 5000);
            }
            return null;
        }

        public override string Enter(Session s, string block)
        {
            string error = FirstError(s.Run(EnterCommand(block), 10000));
            return error == null && !InConfig(s.CursorLine) ? L.T("noIfMode") : error;
        }

        public override string Send(Session s, string line)
        {
            string error = FirstError(s.Run(line, 15000));
            if (error == null || !Switchsmith.Cisco.Norm(line).StartsWith("port link-type ") || error.IndexOf("default config", StringComparison.OrdinalIgnoreCase) < 0) return error;
            foreach (string l in new[] { "undo port default vlan", "undo port trunk pvid vlan", "undo port trunk allow-pass vlan all", Allow + "1", "undo port hybrid pvid vlan", "undo port hybrid vlan all" }) s.Run(l, 15000);
            return FirstError(s.Run(line, 15000));
        }

        public override string Close(Session s) { s.Run("return", 10000); return null; }

        public override bool Save(Session s, out string output)
        {
            output = s.Run("save", 120000, true);
            return FirstError(output) == null && output.IndexOf("successfully", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public override List<string> Action(string what, string value, PortFacts now)
        {
            switch (what)
            {
                case "on": return new List<string> { "undo shutdown" };
                case "restart": return new List<string> { "shutdown", "undo shutdown" };
                case "desc": return new List<string> { value.Length == 0 ? "undo description" : "description " + value };
                case "vlan": return new List<string> { "port link-type access", "port default vlan " + value };
                case "access": return new List<string> { "port link-type access" };
                case "trunk": return new List<string> { "port link-type trunk", Allow + "all" };
                case "allowed":
                    if (value == "all") return new List<string> { Allow + "all" };
                    List<string> l = VlanLines(Allow, VlanParts(VlanSet(value), " to "), 10, " ");
                    l.AddRange(VlanLines("undo " + Allow, Extra(value, now, " to "), 10, " "));
                    return l;
                default: return base.Action(what, value, now);
            }
        }

        public override string Check(List<string> expected, string after)
        {
            List<string> have = Normal(after), want = expected.ConvertAll(delegate(string l) { return Switchsmith.Cisco.Norm(l); }), missing = new List<string>();
            bool vlans = SameVlans(want, have, Allow, "undo " + Allow, true);
            for (int i = 0; i < want.Count; i++)
            {
                string n = want[i];
                if (n.Length == 0 || n == "quit" || n == "return" || n == "port default vlan 1" || have.Contains(n)) continue;
                if (n.StartsWith(Allow) || n.StartsWith("undo " + Allow)) { if (!vlans) missing.Add(expected[i]); continue; }
                if (n.StartsWith("undo "))
                {
                    string what = n.Substring(5);
                    if (have.Exists(delegate(string h) { return h == what || h.StartsWith(what + " "); })) missing.Add(expected[i]);
                    continue;
                }
                missing.Add(expected[i]);
            }
            return Missing(missing);
        }
    }

    internal sealed class JuniperBrand : Brand
    {
        private const string File1 = "switchsmith-before.conf";
        private const string Switching = "unit 0 family ethernet-switching";
        private static readonly Regex TerseRx = new Regex(@"^((?:ge|xe|et|mge)-\d+/\d+/\d+)\s+(up|down)\s+(up|down)\b", RegexOptions.Compiled);

        public override string Id { get { return "juniper"; } }
        public override string Name { get { return "Juniper"; } }
        public override string Sample { get { return "ge-0/0/0"; } }
        public override string Starter { get { return "set description \"{{description}}\"\nset unit 0 family ethernet-switching interface-mode access\nset unit 0 family ethernet-switching vlan members {{vlan}}\ndelete disable"; } }
        public override string DefaultMode { get { return "access"; } }
        public override bool VlansInConfig { get { return true; } }
        public override string Escape { get { return "top\rrollback 0\rexit configuration-mode\r"; } }

        public override bool IsError(string line)
        {
            string t = line.TrimStart();
            return t.StartsWith("error:") || t.StartsWith("syntax error") || t.StartsWith("unknown command") || t.StartsWith("missing argument") || t.StartsWith("invalid ");
        }

        public override void Leave(Session s) { throw new InvalidOperationException(L.T("leaveConfig")); }
        public override bool InConfig(string line) { return line.EndsWith("#"); }

        public override void Prepare(Session s)
        {
            s.Run("set cli screen-length 0", 8000);
            s.Run("set cli screen-width 511", 8000);
            s.Run("set cli complete-on-space off", 8000);
        }

        public static List<PortStatus> ParseStatus(string terse, string config)
        {
            ConfigFile f = ConfigFile.Parse(config);
            List<PortStatus> list = new List<PortStatus>();
            foreach (string raw in Switchsmith.Cisco.SplitLines(terse))
            {
                Match m = TerseRx.Match(raw);
                if (!m.Success) continue;
                PortStatus p = new PortStatus();
                p.Port = Ports.Normalize(m.Groups[1].Value);
                p.Status = m.Groups[2].Value == "down" ? "disabled" : m.Groups[3].Value == "up" ? "connected" : "notconnect";
                List<string> lines;
                if (!f.Ports.TryGetValue(p.Port, out lines)) lines = new List<string>();
                PortFacts now = PortFacts.Of(lines, null, Juniper, f.Vlans);
                p.Name = now.Description;
                p.Vlan = now.Mode == "access" ? now.Vlan : now.Mode;
                list.Add(p);
            }
            return list;
        }

        public override List<PortStatus> Status(Session s)
        {
            string o = s.Run("show interfaces terse", 30000);
            List<PortStatus> list = ParseStatus(o, Running(s));
            if (list.Count == 0) throw new InvalidOperationException(FirstError(o) ?? L.T("noPortsFound"));
            return list;
        }

        private static string Own(string output, string port)
        {
            List<string> lines;
            return ConfigFile.Parse(output).Ports.TryGetValue(port, out lines) ? string.Join("\n", lines.ToArray()) : "";
        }

        public override string PortLines(Session s, string port, out string error)
        {
            string o = s.Run("show configuration interfaces " + LongName(port) + " | display set", 20000);
            error = FirstError(o);
            return Own(o, port);
        }

        public override string Running(Session s) { return s.Run("show configuration | display set", 120000); }

        public override void AddVlans(Session s, ConfigFile f)
        {
            foreach (PortStatus p in ParseStatus(s.Run("show interfaces terse", 30000), ""))
                if (!f.Ports.ContainsKey(p.Port)) f.Ports[p.Port] = new List<string>();
        }
        public override List<string> Ranges(List<string> ports) { return new List<string>(ports); }

        public override List<string> OpenScript { get { return new List<string> { "configure exclusive" }; } }
        public override List<string> CloseScript { get { return new List<string> { "commit and-quit" }; } }
        public override List<string> SaveScript { get { return new List<string>(); } }
        public override string LeavePort { get { return "top"; } }
        public override List<string> ResetScript(string block) { return new List<string> { "delete interfaces " + block }; }
        public override string EnterCommand(string block) { return "edit interfaces " + block; }
        public override string RemoveVlan(int id) { return "delete vlans vlan" + Num(id); }
        private static string VlanName(int id, string name) { return name.Length > 0 ? name : "vlan" + Num(id); }
        public override List<string> VlanScript(int id, string name) { return new List<string> { "set vlans " + VlanName(id, name) + " vlan-id " + Num(id) }; }

        public override void Open(Session s)
        {
            string o = s.Run("configure exclusive", 15000);
            string error = FirstError(o);
            if (error == null && InConfig(s.CursorLine)) return;
            if (InConfig(s.CursorLine)) s.Run("exit configuration-mode", 10000);
            throw new InvalidOperationException(error ?? L.T("noConfigMode"));
        }

        public override string AddVlan(Session s, int id, string name)
        {
            string wanted = VlanName(id, name), old;
            ConfigFile f = ConfigFile.Parse(s.Run("show vlans | display set", 20000));
            if (f.Vlans.TryGetValue(id, out old)) return name.Length == 0 || old == wanted ? null : FirstError(s.Run("rename vlans " + old + " to " + wanted, 15000));
            return FirstError(s.Run("set vlans " + wanted + " vlan-id " + Num(id), 15000));
        }

        public override string Reset(Session s, string block) { return FirstError(s.Run("delete interfaces " + block, 15000)); }

        public override string Enter(Session s, string block)
        {
            string error = FirstError(s.Run(EnterCommand(block), 10000));
            return error == null && !InConfig(s.CursorLine) ? L.T("noIfMode") : error;
        }

        public override string Send(Session s, string line) { return FirstError(s.Run(line, line.StartsWith("commit") ? 180000 : 15000)); }

        public override string Close(Session s)
        {
            s.Run("top", 8000);
            string o = s.Run("commit and-quit", 180000);
            if (o.Contains("commit complete")) return null;
            GiveUp(s);
            List<string> why = Switchsmith.Cisco.SplitLines(o).FindAll(delegate(string l) { return l.Trim().Length > 0 && !l.TrimStart().StartsWith("[edit") && !l.TrimStart().StartsWith("{"); });
            return why.Count == 0 ? L.T("commitFailed") : string.Join("\n", why.GetRange(0, Math.Min(6, why.Count)).ConvertAll(delegate(string l) { return l.Trim(); }).ToArray());
        }

        public override void GiveUp(Session s)
        {
            s.Run("top", 8000);
            s.Run("rollback 0", 30000);
            s.Run("exit configuration-mode", 10000);
        }

        public override bool Save(Session s, out string output) { output = ""; return true; }

        public override bool Keep(Session s, out string output)
        {
            output = s.Run("show configuration | save " + File1, 60000);
            return FirstError(output) == null && output.Contains("Wrote ");
        }

        public override bool Restore(Session s, string backup, out string output)
        {
            Open(s);
            output = s.Run("load override " + File1, 60000);
            if (FirstError(output) != null || !output.Contains("load complete")) { GiveUp(s); return false; }
            string error = Close(s);
            if (error != null) { output += "\n" + error; return false; }
            return Same(s, backup);
        }

        public override void DropCopy(Session s) { s.Run("file delete " + File1, 20000); }

        public override List<string> Action(string what, string value, PortFacts now)
        {
            switch (what)
            {
                case "on": return new List<string> { "delete disable" };
                case "off": return new List<string> { "set disable" };
                case "restart": return new List<string> { "set disable", "commit", "delete disable" };
                case "desc": return new List<string> { value.Length == 0 ? "delete description" : "set description \"" + value.Replace("\"", "'") + "\"" };
                case "vlan": return new List<string> { "set " + Switching + " interface-mode access", "delete " + Switching + " vlan", "set " + Switching + " vlan members " + value };
                case "access": return new List<string> { "set " + Switching + " interface-mode access", "delete " + Switching + " vlan" };
                case "trunk": return new List<string> { "set " + Switching + " interface-mode trunk", "delete " + Switching + " vlan", "set " + Switching + " vlan members all" };
                default:
                    List<string> l = new List<string> { "delete " + Switching + " vlan" };
                    foreach (string part in value.Split(',')) l.Add("set " + Switching + " vlan members " + part);
                    return l;
            }
        }

        private static string Bare(string line) { return Switchsmith.Cisco.Norm(line).Replace("\"", ""); }

        public override string Check(List<string> expected, string after)
        {
            List<string> have = Normal(after).ConvertAll(delegate(string l) { return l.Replace("\"", ""); }), want = new List<string>(), gone = new List<string>(), missing = new List<string>();
            foreach (string e in expected)
            {
                string n = Bare(e);
                if (n.StartsWith("set ")) want.Add(n);
                else if (n.StartsWith("delete "))
                {
                    string what = "set " + n.Substring(7);
                    want.RemoveAll(delegate(string w) { return w == what || w.StartsWith(what + " "); });
                    gone.Add(what);
                }
            }
            foreach (string w in want) if (!have.Contains(w) && !w.Contains("[")) missing.Add(w);
            foreach (string g in gone) if (have.Exists(delegate(string h) { return (h == g || h.StartsWith(g + " ")) && !want.Contains(h); })) missing.Add("delete " + g.Substring(4));
            return Missing(missing);
        }
    }
}

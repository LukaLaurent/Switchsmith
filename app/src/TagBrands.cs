using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Switchsmith
{
    internal sealed class TagState
    {
        public string Description = "", Untagged = "";
        public bool Off;
        public readonly List<string> Tagged = new List<string>();
        public readonly List<string> Other = new List<string>();
    }

    internal abstract class TagBrand : Brand
    {
        protected const string P = "{{port}}";

        public override string DefaultMode { get { return "access"; } }
        public override bool CopiesWhole { get { return false; } }
        public override bool VlansInConfig { get { return true; } }
        public override List<string> OpenScript { get { return new List<string>(); } }
        public override List<string> CloseScript { get { return new List<string>(); } }
        public override string LeavePort { get { return ""; } }
        public override string EnterCommand(string block) { return ""; }
        public override List<string> ResetScript(string block) { return new List<string> { Note + L.F("resetEach", string.Join(", ", DeployPlan.BlockPorts(block).ToArray())) }; }
        public override List<string> Ranges(List<string> ports) { return new List<string>(ports); }
        public override bool InConfig(string line) { return false; }
        public override string Escape { get { return ""; } }
        protected virtual string Note { get { return "! "; } }
        protected virtual List<string> Pieces(string line) { return new List<string> { line }; }
        protected virtual bool LeavesOldVlan { get { return false; } }
        protected virtual string First { get { return "1"; } }
        protected virtual string ConfigCommand { get { return "show configuration snapshot"; } }

        protected abstract string On { get; }
        protected abstract string Off { get; }
        protected abstract string Describe(string text);
        protected abstract string Untag(string vlan);
        protected abstract string Tag(string vlan);
        protected abstract string Drop(string vlan);
        protected abstract string Read(string line);
        protected abstract List<PortStatus> States(Session s);
        protected virtual void Complete(ConfigFile f, string running) { }

        public override void Leave(Session s) { }
        public override void Open(Session s) { }
        public override string Enter(Session s, string block) { return null; }
        public override string Close(Session s) { return null; }
        public override string Send(Session s, string line) { return FirstError(s.Run(line, 15000)); }

        public override string Running(Session s)
        {
            string text = s.Kept;
            if (text == null)
            {
                text = s.Run(ConfigCommand, 120000);
                s.Kept = text;
                if (s.Snapshot == null) s.Snapshot = text;
            }
            return text;
        }

        protected ConfigFile Config(Session s)
        {
            string running = Running(s);
            ConfigFile f = ConfigFile.Parse(running);
            Complete(f, running);
            return f;
        }

        public override void AddVlans(Session s, ConfigFile f)
        {
            foreach (PortStatus p in States(s)) if (!f.Ports.ContainsKey(p.Port)) f.Ports[p.Port] = new List<string>();
            Complete(f, Running(s));
        }

        public override string PortLines(Session s, string port, out string error)
        {
            error = null;
            return Own(Running(s), port);
        }

        private string Own(string running, string port)
        {
            ConfigFile f = ConfigFile.Parse(running);
            if (!f.Ports.ContainsKey(port)) f.Ports[port] = new List<string>();
            Complete(f, running);
            return string.Join("\n", f.Ports[port].ToArray());
        }

        public override List<PortStatus> Status(Session s)
        {
            List<PortStatus> list = States(s);
            if (list.Count == 0) throw new InvalidOperationException(L.T("noPortsFound"));
            ConfigFile f = Config(s);
            foreach (PortStatus p in list) if (!f.Ports.ContainsKey(p.Port)) f.Ports[p.Port] = new List<string>();
            Complete(f, Running(s));
            foreach (PortStatus p in list)
            {
                PortFacts now = PortFacts.Of(f.Ports[p.Port], null, this, f.Vlans);
                if (now.Description.Length > 0) p.Name = now.Description;
                p.Vlan = now.Mode == "trunk" ? "trunk" : now.Vlan;
            }
            return list;
        }

        public TagState State(IEnumerable<string> lines)
        {
            TagState t = new TagState();
            foreach (string whole in lines) foreach (string l in Pieces(whole))
            {
                if (l.Trim().Length == 0) continue;
                string op = Read(Regex.Replace(l.Trim(), @"\s+", " "));
                if (op == null) { t.Other.Add(l.Trim()); continue; }
                string v = op.Length > 1 ? op.Substring(1).Trim('"') : "";
                if (op[0] == '+') t.Off = false;
                else if (op[0] == '-') t.Off = true;
                else if (op[0] == 'n') t.Description = v;
                else if (op[0] == 'u') { t.Untagged = v; Forget(t.Tagged, v); }
                else if (op[0] == 't') { if (Same(t.Untagged, v)) t.Untagged = ""; Forget(t.Tagged, v); t.Tagged.Add(v); }
                else { Forget(t.Tagged, v); if (Same(t.Untagged, v)) t.Untagged = ""; }
            }
            return t;
        }

        private static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        private static void Forget(List<string> l, string v) { l.RemoveAll(delegate(string x) { return Same(x, v); }); }

        private static string IdOf(string vlan, SortedDictionary<int, string> known)
        {
            if (known != null) foreach (KeyValuePair<int, string> v in known) if (Same(v.Value, vlan) && !Regex.IsMatch(vlan, @"^\d+$")) return Num(v.Key);
            return Same(vlan, "default") ? "1" : vlan;
        }

        protected virtual string Token(string id, SortedDictionary<int, string> known) { return id; }

        public PortFacts Facts(List<string> lines, PortStatus st, SortedDictionary<int, string> known)
        {
            TagState t = State(lines);
            PortFacts f = new PortFacts();
            f.Status = st == null ? "" : st.Status;
            f.Description = t.Description;
            f.Known = known;
            f.Untagged = IdOf(t.Untagged, known);
            SortedSet<int> ids = new SortedSet<int>();
            foreach (string v in t.Tagged) { int n; if (int.TryParse(IdOf(v, known), out n)) ids.Add(n); }
            f.Mode = t.Tagged.Count > 0 ? "trunk" : "access";
            f.Vlan = t.Tagged.Count > 0 ? string.Join(",", VlanParts(ids, "-").ToArray()) : f.Untagged.Length > 0 ? f.Untagged : "1";
            return f;
        }

        public override List<string> Action(string what, string value, PortFacts now)
        {
            List<string> l = new List<string>();
            SortedDictionary<int, string> known = now == null ? null : now.Known;
            string old = now == null ? "" : now.Untagged;
            SortedSet<int> have = now != null && now.Mode == "trunk" ? VlanSet(now.Vlan) : new SortedSet<int>();
            switch (what)
            {
                case "on": l.Add(On); break;
                case "off": l.Add(Off); break;
                case "restart": l.Add(Off); l.Add(On); break;
                case "desc": l.Add(Describe(value.Replace("\"", "'"))); break;
                case "vlan":
                    foreach (int v in have) if (Num(v) != value) l.Add(Drop(Token(Num(v), known)));
                    if (LeavesOldVlan && old.Length > 0 && old != value) l.Add(Drop(Token(old, known)));
                    l.Add(Untag(Token(value, known)));
                    break;
                case "access":
                    if (old.Length == 0) l.Add(Untag(First));
                    foreach (int v in have) if (old.Length > 0 || v != 1) l.Add(Drop(Token(Num(v), known)));
                    break;
                default:
                    SortedSet<int> want = new SortedSet<int>();
                    if (what == "allowed" && value != "all") want = VlanSet(value);
                    else if (known != null) foreach (int v in known.Keys) if (v > 1) want.Add(v);
                    foreach (int v in have) if (!want.Contains(v)) l.Add(Drop(Token(Num(v), known)));
                    foreach (int v in want) if (!have.Contains(v) && Num(v) != old && !(old.Length == 0 && v == 1 && what != "allowed")) l.Add(Tag(Token(Num(v), known)));
                    break;
            }
            return l;
        }

        public override List<string> BackLines(List<string> lines)
        {
            List<string> r = new List<string>(lines);
            if (NoUntagged && State(lines).Untagged.Length == 0) r.Insert(0, Drop(First));
            return r;
        }

        protected virtual bool NoUntagged { get { return true; } }

        protected virtual List<string> Undo(List<string> lines)
        {
            TagState t = State(lines);
            List<string> r = new List<string>();
            if (t.Off) r.Add(On);
            if (t.Description.Length > 0) r.Add(Describe(""));
            bool home = !Same(t.Untagged, First) && (t.Untagged.Length > 0 || NoUntagged);
            if (home && LeavesOldVlan && t.Untagged.Length > 0) r.Add(Drop(t.Untagged));
            if (home) r.Add(Untag(First));
            foreach (string v in t.Tagged) if (!home || !Same(v, First)) r.Add(Drop(v));
            return r;
        }

        public override string Reset(Session s, string block)
        {
            foreach (string port in DeployPlan.BlockPorts(block))
            {
                List<string> todo = Undo(Switchsmith.Cisco.SplitLines(Own(s.Snapshot ?? Running(s), port)));
                if (todo.Count == 0) continue;
                string error = Enter(s, port);
                foreach (string l in todo) if (error == null) error = FirstError(s.Run(l.Replace(P, port), 15000));
                if (LeavePort.Length > 0) s.Run(LeavePort, 5000);
                if (error != null) return error;
            }
            return null;
        }

        public override string Check(List<string> expected, string after)
        {
            TagState now = State(Switchsmith.Cisco.SplitLines(after));
            List<string> missing = new List<string>(), typed = expected;
            List<int> from = new List<int>();
            expected = new List<string>();
            for (int k = 0; k < typed.Count; k++) foreach (string piece in Pieces(typed[k])) { expected.Add(piece); from.Add(k); }
            for (int i = 0; i < expected.Count; i++)
            {
                string line = Regex.Replace(expected[i].Trim(), @"\s+", " "), op = line.Length == 0 ? null : Read(line);
                if (op == null) continue;
                TagState then = State(expected.GetRange(i, 1)), end = State(expected.GetRange(i, expected.Count - i));
                string v = op.Length > 1 ? op.Substring(1).Trim('"') : "";
                bool ok = true, tagged = now.Tagged.Exists(delegate(string x) { return Same(x, v); });
                if (op[0] == '+' || op[0] == '-') ok = end.Off == now.Off || end.Off != then.Off;
                else if (op[0] == 'n') ok = end.Description != then.Description || now.Description == v;
                else if (op[0] == 'u') ok = !Same(end.Untagged, v) || Same(now.Untagged, v) || now.Untagged.Length == 0 && Same(v, First);
                else if (op[0] == 't') ok = !end.Tagged.Exists(delegate(string x) { return Same(x, v); }) || tagged;
                else ok = !tagged && !Same(now.Untagged, v) || end.Tagged.Exists(delegate(string x) { return Same(x, v); }) || Same(end.Untagged, v);
                if (!ok && !missing.Contains(typed[from[i]])) missing.Add(typed[from[i]]);
            }
            return Missing(missing);
        }
    }

    internal class Ale8Brand : TagBrand
    {
        private static readonly Regex RowRx = new Regex(@"^\s*[*#]?\s*(\d+/\d+(?:/\d+)?)\s+(enable|disable)\s+(up|down)\s+(.*)$", RegexOptions.Compiled);

        public override string Id { get { return "ale8"; } }
        public override string Name { get { return "Alcatel AOS 8"; } }
        public override string Sample { get { return "1/1/1"; } }
        public override bool IsError(string line) { return line.TrimStart().StartsWith("ERROR", StringComparison.Ordinal); }
        public override List<string> SaveScript { get { return new List<string> { "write memory flash-synchro" }; } }
        protected override bool NoUntagged { get { return false; } }

        protected override string On { get { return "interfaces port " + P + " admin-state enable"; } }
        protected override string Off { get { return "interfaces port " + P + " admin-state disable"; } }
        protected override string Describe(string text) { return "interfaces port " + P + " alias \"" + text + "\""; }
        protected override string Untag(string vlan) { return "vlan " + vlan + " members port " + P + " untagged"; }
        protected override string Tag(string vlan) { return "vlan " + vlan + " members port " + P + " tagged"; }
        protected override string Drop(string vlan) { return "no vlan " + vlan + " members port " + P; }
        protected virtual string StateCommand { get { return "show interfaces alias"; } }

        public override Brand Refine(Session s)
        {
            string o = s.Run("show system", 20000);
            s.Version = o;
            return Regex.IsMatch(o, @"\s6\.\d+\.\d+\.\d+") ? Ale6 : Ale8;
        }

        protected override string Read(string l)
        {
            Match m = Regex.Match(l, @"^interfaces (?:port )?\S+ (admin-state|admin|alias) (.+)$", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.ToLowerInvariant() == "alias" ? "n" + m.Groups[2].Value : Regex.IsMatch(m.Groups[2].Value, "^(enable|up)") ? "+" : "-";
            m = Regex.Match(l, @"^vlan (\d+) (?:members port \S+ (untagged|tagged)|(port default|802\.1q) \S+.*)$", RegexOptions.IgnoreCase);
            if (m.Success) return (m.Groups[2].Value.ToLowerInvariant() == "untagged" || m.Groups[3].Value.ToLowerInvariant() == "port default" ? "u" : "t") + m.Groups[1].Value;
            m = Regex.Match(l, @"^(?:no vlan (\d+) members port|vlan (\d+) no (?:802\.1q|port default)) \S+$", RegexOptions.IgnoreCase);
            return m.Success ? "d" + m.Groups[1].Value + m.Groups[2].Value : null;
        }

        public static List<PortStatus> ParseStates(string output)
        {
            List<PortStatus> list = new List<PortStatus>();
            foreach (string l in Switchsmith.Cisco.SplitLines(output))
            {
                Match m = RowRx.Match(l.TrimEnd());
                string port = m.Success ? Ports.Normalize(m.Groups[1].Value) : null;
                if (port == null) continue;
                Match name = Regex.Match(m.Groups[4].Value, "\"(.*)\"\\s*$");
                list.Add(new PortStatus { Port = port, Name = name.Groups[1].Value, Status = m.Groups[2].Value == "disable" ? "disabled" : m.Groups[3].Value == "up" ? "connected" : "notconnect" });
            }
            return list;
        }

        protected override List<PortStatus> States(Session s) { return ParseStates(s.Run(StateCommand, 30000)); }

        public override List<string> VlanScript(int id, string name)
        {
            return new List<string> { "vlan " + Num(id) + (name.Length > 0 ? " name \"" + name + "\"" : "") };
        }

        public override string AddVlan(Session s, int id, string name) { return FirstError(s.Run(VlanScript(id, name)[0], 15000)); }

        public override bool Save(Session s, out string output)
        {
            output = s.Run("write memory flash-synchro", 180000, true);
            return FirstError(output) == null;
        }

        public override string Starter { get { return "interfaces port {{port}} alias \"{{description}}\"\nvlan {{vlan}} members port {{port}} untagged\ninterfaces port {{port}} admin-state enable"; } }
    }

    internal sealed class Ale6Brand : Ale8Brand
    {
        public override string Id { get { return "ale6"; } }
        public override string Name { get { return "Alcatel AOS 6"; } }
        public override string Sample { get { return "1/1"; } }
        protected override string On { get { return "interfaces " + P + " admin up"; } }
        protected override string Off { get { return "interfaces " + P + " admin down"; } }
        protected override string Describe(string text) { return "interfaces " + P + " alias \"" + text + "\""; }
        protected override string Untag(string vlan) { return "vlan " + vlan + " port default " + P; }
        protected override string Tag(string vlan) { return "vlan " + vlan + " 802.1q " + P; }
        protected override string Drop(string vlan) { return "vlan " + vlan + " no 802.1q " + P; }
        protected override string StateCommand { get { return "show interfaces port"; } }

        public override List<string> VlanScript(int id, string name)
        {
            return new List<string> { "vlan " + Num(id) + " enable" + (name.Length > 0 ? " name \"" + name + "\"" : "") };
        }

        public override string Starter { get { return "interfaces {{port}} alias \"{{description}}\"\nvlan {{vlan}} port default {{port}}\ninterfaces {{port}} admin up"; } }
    }

    internal sealed class ExosBrand : TagBrand
    {
        private static readonly Regex RowRx = new Regex(@"^(\d+(?::\d+)?)\s+([ED])[A-Za-z\-]+\s+(\S+)", RegexOptions.Compiled);

        public override string Id { get { return "exos"; } }
        public override string Name { get { return "Extreme EXOS"; } }
        public override string Sample { get { return "1"; } }
        protected override string Note { get { return "# "; } }
        protected override bool LeavesOldVlan { get { return true; } }
        protected override string First { get { return "Default"; } }
        protected override string ConfigCommand { get { return "show configuration"; } }
        public override List<string> SaveScript { get { return new List<string> { "save configuration" }; } }

        public override bool IsError(string line)
        {
            string t = line.TrimStart();
            return t.StartsWith("Error", StringComparison.OrdinalIgnoreCase) || t.StartsWith("%%") || t.StartsWith("Invalid ");
        }

        protected override string On { get { return "enable ports " + P; } }
        protected override string Off { get { return "disable ports " + P; } }
        protected override string Describe(string text) { return text.Length == 0 ? "unconfigure ports " + P + " description-string" : "configure ports " + P + " description-string \"" + text + "\""; }
        protected override string Untag(string vlan) { return "configure vlan " + vlan + " add ports " + P + " untagged"; }
        protected override string Tag(string vlan) { return "configure vlan " + vlan + " add ports " + P + " tagged"; }
        protected override string Drop(string vlan) { return "configure vlan " + vlan + " delete ports " + P; }

        protected override string Token(string id, SortedDictionary<int, string> known)
        {
            string name;
            int v;
            if (id == "1") return First;
            return known != null && int.TryParse(id, out v) && known.TryGetValue(v, out name) && name.Length > 0 ? name : id;
        }

        protected override string Read(string l)
        {
            Match m = Regex.Match(l, @"^(enable|disable) ports? \S+$", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.ToLowerInvariant() == "enable" ? "+" : "-";
            if (Regex.IsMatch(l, @"^unconfigure ports \S+ description-string$", RegexOptions.IgnoreCase)) return "n";
            m = Regex.Match(l, @"^configure ports \S+ description-string (.+)$", RegexOptions.IgnoreCase);
            if (m.Success) return "n" + m.Groups[1].Value;
            m = Regex.Match(l, @"^configure vlan (\S+) (add|delete) ports \S+(?: (tagged|untagged))?$", RegexOptions.IgnoreCase);
            if (!m.Success) return null;
            return (m.Groups[2].Value.ToLowerInvariant() == "delete" ? "d" : m.Groups[3].Value.ToLowerInvariant() == "tagged" ? "t" : "u") + m.Groups[1].Value;
        }

        public override void Prepare(Session s)
        {
            s.Run("disable clipaging", 8000);
            s.Version = s.Run("show switch", 20000);
        }

        public static List<PortStatus> ParseStates(string output)
        {
            List<PortStatus> list = new List<PortStatus>();
            foreach (string l in Switchsmith.Cisco.SplitLines(output))
            {
                Match m = RowRx.Match(l);
                string port = m.Success ? Ports.Normalize(m.Groups[1].Value) : null;
                if (port != null) list.Add(new PortStatus { Port = port, Status = m.Groups[2].Value == "D" ? "disabled" : m.Groups[3].Value == "active" ? "connected" : "notconnect" });
            }
            return list;
        }

        protected override List<PortStatus> States(Session s)
        {
            string o = s.Run("show ports information port-number", 30000);
            return ParseStates(FirstError(o) == null ? o : s.Run("show ports information", 30000));
        }

        protected override void Complete(ConfigFile f, string running)
        {
            Match gone = Regex.Match(running, @"^configure vlan ""?default""? delete ports (.+)$", RegexOptions.IgnoreCase | RegexOptions.Multiline);
            if (gone.Success && gone.Groups[1].Value.Trim() == "all") return;
            List<string> without = gone.Success ? Ports.Expand(gone.Groups[1].Value.Trim(), null) : new List<string>();
            foreach (KeyValuePair<string, List<string>> p in f.Ports)
                if (!without.Contains(p.Key) && State(p.Value).Untagged.Length == 0) p.Value.Add(Untag(First).Replace(P, p.Key));
        }

        public override List<string> Exact(Session s, List<string> lines)
        {
            SortedDictionary<int, string> known = Config(s).Vlans;
            return lines.ConvertAll(delegate(string l) { return Regex.Replace(l, @"^(\s*configure vlan )(\d+) ", delegate(Match m) { return m.Groups[1].Value + Token(m.Groups[2].Value, known) + " "; }, RegexOptions.IgnoreCase); });
        }

        public override string Send(Session s, string line)
        {
            string error = base.Send(s, line), op = Read(line);
            Match m = Regex.Match(line, @" add ports (\S+)");
            if (error == null || op == null || op[0] != 'u' || !m.Success || !Regex.IsMatch(error, "conflict|already", RegexOptions.IgnoreCase)) return error;
            string old = State(Switchsmith.Cisco.SplitLines(PortLines(s, m.Groups[1].Value))).Untagged;
            if (old.Length == 0) return error;
            return base.Send(s, Drop(old).Replace(P, m.Groups[1].Value)) ?? base.Send(s, line);
        }

        public override List<string> VlanScript(int id, string name)
        {
            string n = name.Length > 0 ? name : "VLAN" + Num(id);
            return new List<string> { "create vlan \"" + n + "\"", "configure vlan " + n + " tag " + Num(id) };
        }

        public override string AddVlan(Session s, int id, string name)
        {
            foreach (string l in VlanScript(id, name))
            {
                string error = FirstError(s.Run(l, 15000));
                if (error != null) return error;
            }
            return null;
        }

        public override bool Save(Session s, out string output)
        {
            output = s.Run("save configuration", 180000, true);
            return FirstError(output) == null;
        }

        public override string Starter { get { return "configure ports {{port}} description-string \"{{description}}\"\nconfigure vlan {{vlan}} add ports {{port}} untagged\nenable ports {{port}}"; } }
    }

    internal sealed class ProcurveBrand : TagBrand
    {
        private static readonly Regex RowRx = new Regex(@"^\s*((?:\d+/)?[A-L]?\d+)(?:-\S+)?\*?\s+(.*?)\s*\|\s*(?:Yes|No)\s+(Yes|No)\s+(Up|Down)\s+(\S+)", RegexOptions.Compiled);

        public override string Id { get { return "procurve"; } }
        public override string Name { get { return "Aruba AOS-S"; } }
        public override string Sample { get { return "1"; } }
        public override List<string> OpenScript { get { return new List<string> { "configure terminal" }; } }
        public override List<string> CloseScript { get { return new List<string> { "end" }; } }
        public override string LeavePort { get { return "exit"; } }
        protected override string ConfigCommand { get { return "show running-config"; } }
        public override bool InConfig(string line) { return line.Contains("("); }
        public override void Leave(Session s) { s.Run("end", 8000); }

        public override bool IsError(string line)
        {
            return Regex.IsMatch(line.TrimStart(), @"^(Invalid input|Ambiguous input|Incomplete input|Module not present|Error|Unknown VLAN|VLAN .*(not|invalid)|.*does not exist)", RegexOptions.IgnoreCase);
        }

        protected override string On { get { return "enable"; } }
        protected override string Off { get { return "disable"; } }
        protected override string Describe(string text) { return text.Length == 0 ? "no name" : "name \"" + text + "\""; }
        protected override string Untag(string vlan) { return "untagged vlan " + vlan; }
        protected override string Tag(string vlan) { return "tagged vlan " + vlan; }
        protected override string Drop(string vlan) { return "no tagged vlan " + vlan; }

        protected override List<string> Pieces(string line)
        {
            Match m = Regex.Match(line.Trim(), @"^((?:no )?(?:un)?tagged (?:vlan )?)(\d[\d,\-]*)$", RegexOptions.IgnoreCase);
            return m.Success ? ConfigFile.VlanList(m.Groups[2].Value).ConvertAll(delegate(int v) { return m.Groups[1].Value + Num(v); }) : base.Pieces(line);
        }

        protected override string Read(string l)
        {
            string n = l.ToLowerInvariant();
            if (n == "enable") return "+";
            if (n == "disable") return "-";
            if (n == "no name") return "n";
            if (n.StartsWith("name ")) return "n" + l.Substring(5);
            Match m = Regex.Match(n, @"^(no )?(tagged|untagged) (?:vlan )?(\d+)$");
            if (!m.Success) return null;
            return (m.Groups[1].Success ? "d" : m.Groups[2].Value == "tagged" ? "t" : "u") + m.Groups[3].Value;
        }

        public override void Prepare(Session s) { s.Run("no page", 8000); }

        public static List<PortStatus> ParseStates(string output)
        {
            List<PortStatus> list = new List<PortStatus>();
            foreach (string l in Switchsmith.Cisco.SplitLines(output))
            {
                Match m = RowRx.Match(l);
                string port = m.Success ? Ports.Normalize(m.Groups[1].Value) : null;
                if (port == null) continue;
                bool up = m.Groups[4].Value == "Up";
                list.Add(new PortStatus { Port = port, Type = m.Groups[2].Value, Speed = up ? m.Groups[5].Value : "", Status = m.Groups[3].Value == "No" ? "disabled" : up ? "connected" : "notconnect" });
            }
            return list;
        }

        protected override List<PortStatus> States(Session s) { return ParseStates(s.Run("show interfaces brief", 30000)); }

        private static string Span(string block)
        {
            List<string> ports = DeployPlan.BlockPorts(block);
            return ports.Count < 2 ? Spec(block) : ports[0] + "-" + ports[ports.Count - 1];
        }

        public override List<string> Ranges(List<string> ports) { return OneByOne(ports); }
        public override string EnterCommand(string block) { return "interface " + Span(block); }

        public override void Open(Session s)
        {
            string o = s.Run("configure terminal", 10000);
            if (!s.CursorLine.Contains("(config")) throw new InvalidOperationException(FirstError(o) ?? L.T("noConfigMode"));
        }

        public override string Enter(Session s, string block)
        {
            string error = FirstError(s.Run(EnterCommand(block), 10000));
            return error == null && !s.CursorLine.Contains("(eth-") ? L.T("noIfMode") : error;
        }

        public override string Close(Session s) { s.Run("end", 10000); return null; }

        protected override List<string> Undo(List<string> lines)
        {
            List<string> r = base.Undo(lines);
            foreach (string l in State(lines).Other) r.Add(l.StartsWith("no ") ? l.Substring(3) : "no " + l);
            return r;
        }

        public override List<string> BackLines(List<string> lines)
        {
            List<string> r = new List<string>(lines);
            if (State(lines).Untagged.Length == 0) r.Add("no untagged vlan 1");
            return r;
        }

        public override List<string> VlanScript(int id, string name)
        {
            List<string> l = new List<string> { "vlan " + Num(id) };
            if (name.Length > 0) l.Add("name \"" + name + "\"");
            l.Add("exit");
            return l;
        }

        public override string AddVlan(Session s, int id, string name)
        {
            string error = FirstError(s.Run("vlan " + Num(id), 10000));
            if (error == null && name.Length > 0) error = FirstError(s.Run("name \"" + name + "\"", 10000));
            if (s.CursorLine.Contains("(vlan-")) s.Run("exit", 10000);
            return error;
        }

        public override bool Save(Session s, out string output)
        {
            output = s.Run("write memory", 120000, true);
            return FirstError(output) == null;
        }

        public override string Starter { get { return "name \"{{description}}\"\nuntagged vlan {{vlan}}\nenable"; } }
    }

    internal sealed class ComwareBrand : HuaweiBrand
    {
        private const string Allow = "port trunk permit vlan ";
        private static readonly Regex RowRx = new Regex(@"^([A-Za-z]*GE\d+(?:/\d+)+)\s+(UP|DOWN|ADM|Stby)\s+(\S+)\s+(\S+)\s+([ATH]|--)\s+(\d+|--)\s?(.*)$", RegexOptions.Compiled);

        public override string Id { get { return "comware"; } }
        public override string Name { get { return "HPE Comware"; } }
        public override string DefaultMode { get { return "access"; } }
        public override bool IsError(string line) { return Regex.IsMatch(line, @"^\s*(% |Error)", RegexOptions.IgnoreCase); }
        public override Brand Refine(Session s) { return this; }
        public override void Prepare(Session s) { s.Run("screen-length disable", 8000); }

        public static List<PortStatus> ParseBrief(string output)
        {
            List<PortStatus> list = new List<PortStatus>();
            foreach (string l in Switchsmith.Cisco.SplitLines(output))
            {
                Match m = RowRx.Match(l.TrimEnd());
                string name = m.Success ? m.Groups[1].Value : "", port = !m.Success ? null : Ports.Normalize(name.StartsWith("GE") ? "Gi" + name.Substring(2) : name.StartsWith("HGE") ? "Hu" + name.Substring(3) : name);
                if (port == null) continue;
                PortStatus p = new PortStatus { Port = port, Name = m.Groups[7].Value.Trim() };
                p.Status = m.Groups[2].Value == "UP" ? "connected" : m.Groups[2].Value == "ADM" ? "disabled" : "notconnect";
                if (p.Status == "connected") p.Speed = m.Groups[3].Value;
                p.Vlan = m.Groups[5].Value == "T" ? "trunk" : m.Groups[6].Value.Trim('-');
                list.Add(p);
            }
            return list;
        }

        public override List<PortStatus> Status(Session s)
        {
            string o = s.Run("display interface brief", 30000);
            List<PortStatus> list = ParseBrief(o);
            if (list.Count == 0) throw new InvalidOperationException(FirstError(o) ?? L.T("noPortsFound"));
            return list;
        }

        public override string EnterCommand(string block)
        {
            List<string> ports = DeployPlan.BlockPorts(block);
            return ports.Count < 2 ? "interface " + LongName(ports.Count == 1 ? ports[0] : block) : "interface range " + LongName(ports[0]) + " to " + LongName(ports[ports.Count - 1]);
        }

        public override List<string> ResetScript(string block) { return new List<string> { EnterCommand(block), " default", " undo shutdown", " quit" }; }

        public override string Reset(Session s, string block)
        {
            string error = Enter(s, block) ?? FirstError(s.Run("default", 30000, true)) ?? FirstError(s.Run("undo shutdown", 15000));
            if (InConfig(s.CursorLine)) s.Run("quit", 5000);
            return error;
        }

        public override string Send(Session s, string line) { return FirstError(s.Run(line, 15000)); }
        public override List<string> SaveScript { get { return new List<string> { "save force" }; } }

        public override bool Save(Session s, out string output)
        {
            output = s.Run("save force", 120000, true);
            return FirstError(output) == null && output.IndexOf("successfully", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public override List<string> Action(string what, string value, PortFacts now)
        {
            switch (what)
            {
                case "vlan": return new List<string> { "port link-type access", "port access vlan " + value };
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
            List<string> have = Normal(after);
            bool plain = !have.Exists(delegate(string l) { return l.StartsWith("port link-type "); }), first = !have.Exists(delegate(string l) { return l.StartsWith("port access vlan "); });
            List<string> want = expected.FindAll(delegate(string l)
            {
                string n = Switchsmith.Cisco.Norm(l);
                return !(plain && n == "port link-type access" || first && n == "port access vlan 1");
            });
            string missing = base.Check(want.ConvertAll(delegate(string l) { return Translate(l); }), Translate(after));
            return missing == null ? null : missing.Replace("allow-pass", "permit");
        }

        private static string Translate(string text) { return text.Replace("port trunk permit vlan all", "port trunk permit vlan 1 to 4094").Replace("port trunk permit vlan", "port trunk allow-pass vlan"); }

        public override string Starter { get { return "description {{description}}\nport link-type access\nport access vlan {{vlan}}\nstp edged-port\nundo shutdown"; } }
    }

    internal abstract class DellBrand : Brand
    {
        public override string DefaultMode { get { return "access"; } }
        public override bool CopiesWhole { get { return false; } }
        public override bool VlansInConfig { get { return true; } }
        public override List<string> Ranges(List<string> ports) { return OneByOne(ports); }
        public override void AddVlans(Session s, ConfigFile f)
        {
            foreach (PortStatus p in Status(s)) if (!f.Ports.ContainsKey(p.Port)) f.Ports[p.Port] = new List<string>();
        }

        public override bool IsError(string line)
        {
            string t = line.TrimStart();
            return t.StartsWith("% ") || t.StartsWith("Error", StringComparison.OrdinalIgnoreCase) || t.StartsWith("Invalid ", StringComparison.OrdinalIgnoreCase) || t.StartsWith("An invalid ") || t.StartsWith("VLAN ID not found", StringComparison.OrdinalIgnoreCase);
        }

        protected void Mark(Session s, List<PortStatus> list)
        {
            ConfigFile f = ConfigFile.Parse(Running(s));
            foreach (PortStatus p in list)
            {
                List<string> lines;
                if (!f.Ports.TryGetValue(p.Port, out lines)) continue;
                if (p.Status != "connected" && lines.Contains("shutdown")) p.Status = "disabled";
                string name = PortFacts.Of(lines, null, this, f.Vlans).Description;
                if (name.Length > 0) p.Name = name;
            }
        }

        protected virtual string Short(string port) { return port; }

        protected virtual string Span(string block)
        {
            List<string> ports = DeployPlan.BlockPorts(block);
            return ports.Count < 2 ? Short(ports.Count == 1 ? ports[0] : block) : "range " + Short(ports[0]) + "-" + Ports.Parse(ports[ports.Count - 1]).Number.ToString(CultureInfo.InvariantCulture);
        }

        public override string EnterCommand(string block) { return "interface " + Span(block); }
        public override List<string> ResetScript(string block) { return new List<string> { "! " + L.F("resetEach", Spec(block)) }; }
        protected virtual bool Plain(string line) { return line == "no shutdown"; }

        public override string Reset(Session s, string block)
        {
            foreach (string port in DeployPlan.BlockPorts(block))
            {
                string error;
                List<string> lines = Switchsmith.Cisco.SplitLines(PortLines(s, port, out error)).FindAll(delegate(string l) { return l.Trim().Length > 0 && !Plain(l.Trim()); });
                if (error != null) return error;
                if (lines.Count == 0) continue;
                error = Enter(s, port);
                if (error != null) return error;
                foreach (string l in lines) s.Run(Negate(l), 15000);
                s.Run("exit", 5000);
                List<string> left = Switchsmith.Cisco.SplitLines(PortLines(s, port)).FindAll(delegate(string l) { return l.Trim().Length > 0 && !Plain(l.Trim()); });
                if (left.Count > 0) return L.F("resetLeft", string.Join(", ", left.ToArray()));
            }
            return null;
        }

        protected virtual string Negate(string line)
        {
            if (line.StartsWith("no ")) return line.Substring(3);
            if (line.StartsWith("description ")) return "no description";
            if (line.StartsWith("switchport mode ")) return "no switchport mode";
            if (line.StartsWith("switchport access vlan ")) return "no switchport access vlan";
            return line.StartsWith("switchport trunk allowed vlan ") ? "switchport trunk allowed vlan all" : "no " + line;
        }

        public override string Enter(Session s, string block)
        {
            string error = FirstError(s.Run(EnterCommand(block), 10000));
            return error == null && !Regex.IsMatch(s.CursorLine, @"\((config-if|conf-if|conf-range)") ? L.T("noIfMode") : error;
        }

        public override bool Save(Session s, out string output)
        {
            output = s.Run("write memory", 120000, true);
            return FirstError(output) == null;
        }

        public override List<string> Action(string what, string value, PortFacts now)
        {
            if (what == "desc" && value.Contains(" ")) return new List<string> { "description \"" + value.Replace("\"", "'") + "\"" };
            return base.Action(what, value, now);
        }

        public override string Check(List<string> expected, string after) { return base.Check(expected.ConvertAll(delegate(string l) { return l.Replace("\"", ""); }).FindAll(delegate(string l) { return !(Switchsmith.Cisco.Norm(l) == "switchport mode access" && after.IndexOf("switchport mode", StringComparison.Ordinal) < 0); }), after.Replace("\"", "")); }
    }

    internal sealed class Dell10Brand : DellBrand
    {
        private static readonly Regex RowRx = new Regex(@"^Eth\s?(\d+/\d+/\d+)\s+(.*?)\s*\b(up|down)\s+(\S+)\s+(\S+)\s+(A|T|-)\s+(\S+)\s*(\S*)$", RegexOptions.Compiled);

        public override string Id { get { return "dell10"; } }
        public override string Name { get { return "Dell OS10"; } }
        protected override string Short(string port) { return LongName(port).ToLowerInvariant(); }

        protected override string Span(string block)
        {
            List<string> ports = DeployPlan.BlockPorts(block);
            return ports.Count < 2 ? base.Span(block) : "range " + Short(ports[0]) + "-" + Ports.Parse(ports[ports.Count - 1]).Short.Substring(2);
        }

        protected override bool Plain(string line) { return line == "no shutdown" || line == "switchport access vlan 1" || line.StartsWith("flowcontrol "); }

        protected override string Negate(string line)
        {
            if (line.StartsWith("switchport mode trunk")) return "switchport mode access";
            if (line.StartsWith("switchport access vlan ")) return "switchport access vlan 1";
            return line == "shutdown" ? "no shutdown" : line.StartsWith("switchport trunk allowed vlan ") ? "no " + line : base.Negate(line);
        }

        public static List<PortStatus> ParseStates(string output)
        {
            List<PortStatus> list = new List<PortStatus>();
            foreach (string l in Switchsmith.Cisco.SplitLines(output))
            {
                Match m = RowRx.Match(l.TrimEnd());
                string port = m.Success ? Ports.Normalize("Et" + m.Groups[1].Value) : null;
                if (port == null) continue;
                bool up = m.Groups[3].Value == "up";
                list.Add(new PortStatus { Port = port, Name = m.Groups[2].Value, Status = up ? "connected" : "notconnect", Speed = up ? m.Groups[4].Value : "", Vlan = m.Groups[6].Value == "T" ? "trunk" : m.Groups[6].Value == "A" ? m.Groups[7].Value : "routed" });
            }
            return list;
        }

        public override List<PortStatus> Status(Session s)
        {
            string o = s.Run("show interface status", 30000);
            List<PortStatus> list = ParseStates(o);
            if (list.Count == 0) throw new InvalidOperationException(FirstError(o) ?? L.T("noPortsFound"));
            Mark(s, list);
            return list;
        }

        public override string Running(Session s)
        {
            string text = s.Kept;
            if (text == null) { text = s.Run("show running-configuration", 120000); s.Kept = text; }
            return text;
        }

        public override string PortLines(Session s, string port, out string error)
        {
            string o = s.Run("show running-configuration interface " + Short(port).Replace("ethernet", "ethernet "), 20000);
            error = FirstError(o);
            return Switchsmith.Cisco.InterfaceBody(o);
        }

        public override List<string> VlanScript(int id, string name)
        {
            List<string> l = new List<string> { "interface vlan " + Num(id) };
            if (name.Length > 0) l.Add("description \"" + name + "\"");
            l.Add("exit");
            return l;
        }

        public override string RemoveVlan(int id) { return "no interface vlan " + Num(id); }

        public override string AddVlan(Session s, int id, string name)
        {
            string error = null;
            foreach (string l in VlanScript(id, name)) error = error ?? FirstError(s.Run(l, 10000));
            return error;
        }

        public override List<string> Action(string what, string value, PortFacts now)
        {
            if (what == "vlan" && now != null && now.Mode != "trunk") return new List<string> { "switchport access vlan " + value };
            if (what != "trunk" && what != "allowed") return base.Action(what, value, now);
            SortedSet<int> have = now != null && now.Mode == "trunk" ? VlanSet(now.Vlan == "none" ? "" : now.Vlan) : new SortedSet<int>(), want = new SortedSet<int>();
            if (what == "allowed" && value != "all") want = VlanSet(value);
            else if (now != null && now.Known != null) foreach (int v in now.Known.Keys) if (v > 1) want.Add(v);
            List<string> l = new List<string>();
            if (what == "trunk") l.Add("switchport mode trunk");
            SortedSet<int> gone = new SortedSet<int>(have);
            gone.ExceptWith(want);
            want.ExceptWith(have);
            if (want.Count > 0) l.Add("switchport trunk allowed vlan " + string.Join(",", VlanParts(want, "-").ToArray()));
            if (gone.Count > 0) l.Add("no switchport trunk allowed vlan " + string.Join(",", VlanParts(gone, "-").ToArray()));
            return l;
        }

        public override string Check(List<string> expected, string after)
        {
            const string allow = "switchport trunk allowed vlan ";
            List<string> want = expected.ConvertAll(delegate(string l) { return Switchsmith.Cisco.Norm(l); });
            string rest = base.Check(expected.FindAll(delegate(string l) { return !Switchsmith.Cisco.Norm(l).Contains(allow.Trim()); }), after);
            if (SameVlans(want, Normal(after), allow, "no " + allow, false)) return rest;
            string lost = string.Join("\n", expected.FindAll(delegate(string l) { return Switchsmith.Cisco.Norm(l).Contains(allow.Trim()); }).ToArray());
            return rest == null ? lost : rest + "\n" + lost;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Switchsmith
{
    internal sealed class ConfigFile
    {
        private static readonly Regex VlanRx = new Regex(@"^vlan ([\d,\- ]+)$", RegexOptions.Compiled);
        private static readonly Regex BriefRx = new Regex(@"^(\d{1,4})\s+(\S.*?)\s+(active|suspended|act/\S+|sus/\S+)(\s|$)", RegexOptions.Compiled);

        public string Host = "", Date = "";
        public readonly SortedDictionary<int, string> Vlans = new SortedDictionary<int, string>();
        public readonly Dictionary<string, List<string>> Ports = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        public static ConfigFile Parse(string text)
        {
            ConfigFile f = new ConfigFile();
            List<string> body = null;
            List<int> vlans = null;
            int dell = 0;
            foreach (string raw in Cisco.SplitLines(text))
            {
                string line = raw.TrimEnd();
                if (line.StartsWith("! Switch: ")) { f.Host = line.Substring(10).Trim(); continue; }
                if (line.StartsWith("! Date: ")) { f.Date = line.Substring(8).Trim(); continue; }
                if (line.Length == 0) continue;
                if (line[0] == ' ')
                {
                    string l = line.Trim();
                    if (l.Length == 0 || l.StartsWith("!") || l == "exit") continue;
                    if (body != null) body.Add(l);
                    else if (vlans != null && vlans.Count == 1 && l.StartsWith("name ")) f.AddName(vlans[0], l.Substring(5).Trim().Trim('"'));
                    else if (dell > 0 && l.StartsWith("description ")) f.AddName(dell, l.Substring(12).Trim().Trim('"'));
                    else if (vlans != null && vlans.Count == 1 && (l.StartsWith("untagged ") || l.StartsWith("tagged "))) f.Each(l.Substring(l.IndexOf(' ') + 1), l.Substring(0, l.IndexOf(' ')) + " vlan " + vlans[0].ToString(CultureInfo.InvariantCulture), "", false);
                    continue;
                }
                body = null;
                vlans = null;
                dell = 0;
                Match svi = Regex.Match(line, @"^interface vlan(\d{1,4})$");
                if (svi.Success)
                {
                    dell = int.Parse(svi.Groups[1].Value, CultureInfo.InvariantCulture);
                    f.AddVlan(dell, "");
                    continue;
                }
                if (f.Flat(line)) continue;
                if (line.StartsWith("set "))
                {
                    f.Junos(line);
                    continue;
                }
                if (line.StartsWith("vlan batch "))
                {
                    foreach (int v in VlanList(Regex.Replace(Regex.Replace(line.Substring(11).Trim(), @"\s+to\s+", "-"), @"\s+", ","))) f.AddVlan(v, "");
                    continue;
                }
                if (line.StartsWith("interface ", StringComparison.OrdinalIgnoreCase))
                {
                    string name = line.Substring(10).Trim();
                    if (Switchsmith.Ports.IsVirtual(name)) continue;
                    string port = Switchsmith.Ports.Normalize(name);
                    if (port == null) continue;
                    if (!f.fromVlans.Contains(port) || !f.Ports.TryGetValue(port, out body)) body = new List<string>();
                    f.Ports[port] = body;
                    continue;
                }
                Match m = VlanRx.Match(line);
                if (!m.Success) continue;
                vlans = VlanList(m.Groups[1].Value);
                foreach (int v in vlans) f.AddVlan(v, "");
            }
            return f;
        }

        private static readonly Regex[] FlatRx =
        {
            new Regex(@"^(interfaces (?:port )?)(\d+/\S+)( (?:admin-state|admin|alias) .+)$", RegexOptions.Compiled),
            new Regex(@"^(vlan \d+ (?:members port|port default|802\.1q) )(\d+/\S+)(.*)$", RegexOptions.Compiled),
            new Regex(@"^(configure vlan \S+ add ports )(\d.*?)( (?:tagged|untagged))$", RegexOptions.Compiled),
            new Regex(@"^((?:enable|disable) ports? )(\d.*)()$", RegexOptions.Compiled),
            new Regex(@"^(configure ports )(\d.*?)( (?:description-string|display-string) .+)$", RegexOptions.Compiled),
        };
        private readonly HashSet<string> fromVlans = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private void AddName(int id, string name) { if (Vlans.ContainsKey(id)) Vlans[id] = name; }

        private void Each(string spec, string before, string after, bool withPort)
        {
            foreach (string port in Switchsmith.Ports.Expand(Regex.Replace(spec, @"\s+", ""), null))
            {
                List<string> lines;
                if (!Ports.TryGetValue(port, out lines)) { Ports[port] = lines = new List<string>(); fromVlans.Add(port); }
                lines.Add(withPort ? before + port + after : before);
            }
        }

        private bool Flat(string line)
        {
            foreach (Regex rx in FlatRx)
            {
                Match m = rx.Match(line);
                if (!m.Success) continue;
                Each(m.Groups[2].Value, m.Groups[1].Value.Replace("\"", ""), m.Groups[3].Value, true);
                return true;
            }
            Match v = Regex.Match(line, @"^vlan ([\d,\-]+) (?:(?:admin-state )?(?:enable|disable))?\s*(?:name ""?([^""]*)""?)?$");
            if (v.Success)
            {
                foreach (int id in VlanList(v.Groups[1].Value)) AddVlan(id, v.Groups[2].Value.Trim());
                return true;
            }
            v = Regex.Match(line, @"^(?:create|configure) vlan ""?([^""\s]+)""? tag (\d+)$");
            if (v.Success) AddVlan(int.Parse(v.Groups[2].Value, CultureInfo.InvariantCulture), v.Groups[1].Value);
            return v.Success;
        }

        private void Junos(string line)
        {
            Match m = Regex.Match(line, @"^set interfaces (\S+) (.+)$");
            string port = m.Success ? Switchsmith.Ports.Normalize(m.Groups[1].Value) : null;
            if (port != null)
            {
                List<string> lines;
                if (!Ports.TryGetValue(port, out lines)) Ports[port] = lines = new List<string>();
                lines.Add("set " + m.Groups[2].Value.Trim());
            }
            m = Regex.Match(line, @"^set vlans (\S+) vlan-id (\d+)$");
            if (m.Success) AddVlan(int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture), m.Groups[1].Value);
        }

        internal static List<int> VlanList(string text)
        {
            List<int> r = new List<int>();
            foreach (string part in text.Split(','))
            {
                string[] ends = part.Trim().Split('-');
                int a, b;
                if (!int.TryParse(ends[0], out a)) continue;
                if (ends.Length < 2 || !int.TryParse(ends[1], out b)) b = a;
                for (int v = a; v <= b && v <= 4094; v++) r.Add(v);
            }
            return r;
        }

        public void AddVlan(int id, string name)
        {
            if (id < 2 || id > 4094 || (id >= 1002 && id <= 1005)) return;
            string known;
            if (!Vlans.TryGetValue(id, out known) || known.Length == 0) Vlans[id] = name;
        }

        public void AddVlans(string brief)
        {
            foreach (string line in Cisco.SplitLines(brief))
            {
                Match m = BriefRx.Match(line);
                if (m.Success) AddVlan(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), m.Groups[2].Value);
            }
        }

        public string Write(string running)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("! Switchsmith backup\n! Switch: ").Append(Host).Append("\n! Date: ").Append(Date).Append("\n!\n");
            foreach (KeyValuePair<int, string> v in Vlans)
            {
                sb.Append("vlan ").Append(v.Key.ToString(CultureInfo.InvariantCulture)).Append('\n');
                if (v.Value.Length > 0) sb.Append(" name ").Append(v.Value).Append('\n');
                sb.Append("!\n");
            }
            if (running != null)
            {
                sb.Append(running.Trim()).Append('\n');
                return sb.ToString();
            }
            foreach (string port in Switchsmith.Ports.Sorted(Ports.Keys))
            {
                PortName p = Switchsmith.Ports.Parse(port);
                sb.Append("interface ").Append(p == null ? port : p.Long).Append('\n');
                foreach (string l in Ports[port]) sb.Append(' ').Append(l).Append('\n');
                sb.Append("!\n");
            }
            return sb.Append("end\n").ToString();
        }

        private static string Key(List<string> lines)
        {
            List<string> l = lines.ConvertAll(delegate(string s) { return Cisco.Norm(s); });
            l.Sort(StringComparer.Ordinal);
            return string.Join("\n", l.ToArray());
        }

        public ConfigDiff Against(ConfigFile current)
        {
            ConfigDiff d = new ConfigDiff();
            foreach (string port in Switchsmith.Ports.Sorted(Ports.Keys))
            {
                List<string> now;
                if (!current.Ports.TryGetValue(port, out now)) d.Missing.Add(port);
                else if (Key(now) == Key(Ports[port])) d.Same.Add(port);
                else d.Changed.Add(port);
            }
            foreach (KeyValuePair<int, string> v in Vlans)
            {
                string name;
                if (!current.Vlans.TryGetValue(v.Key, out name) || (v.Value.Length > 0 && v.Value != name)) d.Vlans[v.Key] = v.Value;
            }
            return d;
        }

        public DeployPlan Plan(Host host, IEnumerable<string> ports, SortedDictionary<int, string> vlans)
        {
            DeployPlan p = new DeployPlan();
            p.Host = host;
            p.TemplateName = L.T("importConfig");
            p.Kind = "import";
            p.Check = true;
            p.Reset = true;
            p.Verify = true;
            foreach (string port in Switchsmith.Ports.Sorted(ports))
            {
                p.Ports.Add(port);
                p.Lines[port] = Brand.Of(host).BackLines(new List<string>(Ports[port]));
            }
            foreach (KeyValuePair<int, string> v in vlans) p.Vlans[v.Key] = v.Value;
            return p;
        }
    }

    internal sealed class ConfigDiff
    {
        public readonly List<string> Changed = new List<string>();
        public readonly List<string> Same = new List<string>();
        public readonly List<string> Missing = new List<string>();
        public readonly SortedDictionary<int, string> Vlans = new SortedDictionary<int, string>();
    }
}

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Switchsmith
{
    internal abstract class TagLab : LabCli
    {
        private static readonly string[] Order = { "desc", "off", "untag", "tag" };

        public static void Fill(DemoIf i, bool uplink, bool office, bool off)
        {
            if (uplink) i.Lines.AddRange(new[] { "desc Uplink-Core", "tag 2,10,20,30,999" });
            if (office) i.Lines.AddRange(new[] { "desc Meeting-Room", "untag 10" });
            if (off) i.Lines.Add("off");
        }

        protected static string Desc(DemoIf i) { return Get(i, "desc"); }
        protected static bool IsOff(DemoIf i) { return i.Lines.Contains("off"); }
        protected static bool Up(DemoIf i) { return i.Link && !IsOff(i); }
        protected static int Untag(DemoIf i) { string v = Get(i, "untag"); return v.Length == 0 ? 1 : int.Parse(v); }
        protected static SortedSet<int> Tags(DemoIf i) { return Set(Get(i, "tag")); }
        protected static void SetDesc(DemoIf i, string text) { Put(i, "desc", text.Length == 0 ? null : "desc " + text, Order); }
        protected static void SetOff(DemoIf i, bool off) { Put(i, "off", off ? "off" : null, Order); }
        protected static void SetUntag(DemoIf i, int v) { Put(i, "untag", v == 1 ? null : "untag " + v, Order); }
        protected static void SetTags(DemoIf i, SortedSet<int> set) { Put(i, "tag", set.Count == 0 ? null : "tag " + Text(set, "-", ","), Order); }

        protected static void Join(DemoIf i, int v, bool tagged, int home)
        {
            SortedSet<int> set = Tags(i);
            if (tagged) { if (Untag(i) == v) SetUntag(i, home); set.Add(v); }
            else { set.Remove(v); SetUntag(i, v); }
            SetTags(i, set);
        }

        protected static bool Quit2(DemoIf i, int v, int home)
        {
            SortedSet<int> set = Tags(i);
            if (Untag(i) == v) { SetUntag(i, home); return true; }
            if (!set.Remove(v)) return false;
            SetTags(i, set);
            return true;
        }

        protected void Forget(int v, int home)
        {
            St.Vlans.Remove(v);
            foreach (DemoIf i in St.Ifs) Quit2(i, v, home);
        }

        protected List<DemoIf> Pick(string spec)
        {
            List<string> bad = new List<string>();
            List<DemoIf> r = new List<DemoIf>();
            foreach (string n in Ports.Expand(spec, bad))
            {
                DemoIf i = St.Find(n);
                if (i == null) return null;
                r.Add(i);
            }
            return bad.Count > 0 || r.Count == 0 ? null : r;
        }

        protected List<string> Members(int v, bool tagged)
        {
            return St.Ifs.FindAll(delegate(DemoIf i) { return tagged ? Tags(i).Contains(v) : Untag(i) == v; }).ConvertAll(delegate(DemoIf i) { return i.Name; });
        }
    }

    internal sealed class AleLab : TagLab
    {
        private readonly bool old;
        public AleLab(bool old) { this.old = old; }

        public override string Prompt { get { return St.Hostname + "-> "; } }
        public override string More { get { return "More? [next screen <sp>, next line <cr>, filter pattern </>, quit <q>]"; } }
        public override void Leave() { }

        public override string[] Commands
        {
            get
            {
                if (old) return new[] { "show system", "show interfaces port", "show vlan", "show vlan port", "show configuration snapshot", "vlan <ID> enable name \"<NAME>\"", "no vlan <ID>", "vlan <ID> port default <PORT>", "vlan <ID> 802.1q <PORT>", "vlan <ID> no 802.1q <PORT>", "interfaces <PORT> admin up", "interfaces <PORT> admin down", "interfaces <PORT> alias \"<TEXT>\"", "write memory flash-synchro", "exit" };
                return new[] { "show system", "show interfaces alias", "show interfaces status", "show vlan", "show vlan members", "show configuration snapshot", "vlan <ID> name \"<NAME>\"", "no vlan <ID>", "vlan <ID> members port <PORT> untagged", "vlan <ID> members port <PORT> tagged", "no vlan <ID> members port <PORT>", "interfaces port <PORT> admin-state enable", "interfaces port <PORT> admin-state disable", "interfaces port <PORT> alias \"<TEXT>\"", "write memory flash-synchro", "exit" };
            }
        }

        private void Bad(string word) { Say("ERROR: Invalid entry: \"" + word + "\"", ""); }

        public override void Run(string text)
        {
            string[] w = Words(text);
            string t = string.Join(" ", w);
            if (w[0].StartsWith("!")) return;
            if (w[0] == "show") { Show(t, w); return; }
            if (t == "exit") { Quit(); return; }
            if (t == "write memory" || t == "write memory flash-synchro")
            {
                System.Threading.Thread.Sleep(200);
                Save();
                Say("File /flash/working/" + (old ? "boot.cfg" : "vcboot.cfg") + " replaced.", "");
                return;
            }
            Match m = Regex.Match(t, "^session prompt default \"?([^\"\\s]+?)(?:->)?\"?$");
            if (m.Success) { St.Hostname = m.Groups[1].Value; return; }
            m = Regex.Match(t, old ? "^interfaces (\\S+) (admin|alias) (.+)$" : "^interfaces port (\\S+) (admin-state|alias) (.+)$");
            if (m.Success)
            {
                List<DemoIf> on = Pick(m.Groups[1].Value);
                string v = m.Groups[3].Value;
                if (on == null) { Bad(m.Groups[1].Value); return; }
                if (m.Groups[2].Value == "alias")
                {
                    if (!Regex.IsMatch(v, "^(\"[^\"]*\"|[^\\s\"]+)$")) { Bad(Words(v)[1]); return; }
                    foreach (DemoIf i in on) SetDesc(i, v.Trim('"'));
                }
                else if (v == (old ? "up" : "enable") || v == (old ? "down" : "disable")) foreach (DemoIf i in on) SetOff(i, v == "down" || v == "disable");
                else Bad(v);
                return;
            }
            m = Regex.Match(t, old ? "^vlan (\\d+) (no )?(port default|802\\.1q) (\\S+)(?: \"[^\"]*\")?$" : "^(no )?vlan (\\d+) members port (\\S+)(?: (tagged|untagged))?$");
            if (m.Success)
            {
                string id = m.Groups[old ? 1 : 2].Value, spec = m.Groups[old ? 4 : 3].Value, kind = old ? m.Groups[3].Value : m.Groups[4].Value;
                bool no = m.Groups[old ? 2 : 1].Success;
                List<DemoIf> on = Pick(spec);
                int v = Vlan(id);
                if (on == null) { Bad(spec); return; }
                if (!St.Vlans.ContainsKey(v)) { Say("ERROR: VLAN " + id + " does not exist", ""); return; }
                if (!old && !no && kind.Length == 0) { Bad("port"); return; }
                foreach (DemoIf i in on)
                    if (!no) Join(i, v, kind == "tagged" || kind == "802.1q", 1);
                    else if (!Quit2(i, v, 1)) { Say("ERROR: Port " + i.Name + " is not a member of VLAN " + id, ""); return; }
                return;
            }
            m = Regex.Match(t, old ? "^vlan ([\\d\\-]+)(?: (enable|disable))?(?: name \"?([^\"]+)\"?)?$" : "^vlan ([\\d\\-]+)(?: admin-state (enable|disable))?(?: name \"?([^\"]+)\"?)?$");
            if (m.Success)
            {
                foreach (int v in Set(m.Groups[1].Value))
                    if (m.Groups[3].Success || !St.Vlans.ContainsKey(v)) St.Vlans[v] = m.Groups[3].Success ? m.Groups[3].Value : "VLAN " + v;
                return;
            }
            m = Regex.Match(t, "^no vlan (\\d+)$");
            if (m.Success && Vlan(m.Groups[1].Value) > 1 && St.Vlans.ContainsKey(Vlan(m.Groups[1].Value))) { Forget(Vlan(m.Groups[1].Value), 1); return; }
            Bad(w[0]);
        }

        private void Show(string t, string[] w)
        {
            List<string> o = new List<string>();
            if (t == "show system")
                o.AddRange(new[] { "System:", "  Description:  Alcatel-Lucent" + (old ? "" : " Enterprise") + " " + DemoSwitch.RealModel(St.Model) + " " + St.Version + " GA, January 15, 2024.,", "  Object ID:    1.3.6.1.4.1.6486.801.1.1.2.1.17.1.1,", "  Up Time:      84 days 3 hours 12 minutes and 40 seconds,", "  Name:         " + St.Hostname + ",", "Simulated by Switchsmith" });
            else if (!old && t == "show interfaces alias")
            {
                o.AddRange(new[] { "Legends: WTR - Wait To Restore", "         WTS - Wait To Shutdown", " Chas/", " Slot/    Admin     Link    WTR   WTS   Alias", " Port     Status   Status  (sec) (msec)", "---------+---------+-------+-----+------+-----------------------------------" });
                foreach (DemoIf i in St.Ifs) o.Add("  " + i.Name.PadRight(10) + (IsOff(i) ? "disable" : "enable").PadRight(9) + (Up(i) ? "up" : "down").PadRight(8) + "0     0      \"" + Desc(i) + "\"");
            }
            else if (!old && t == "show interfaces status")
            {
                o.AddRange(new[] { " Chas/                   DETECTED-VALUES            CONFIGURED-VALUES", " Slot/  Admin Auto Speed   Duplex Pause FEC Speed   Duplex Pause FEC Link", " Port  Status Nego (Mbps)                  (Mbps)                   Trap", "------+------+----+--------+------+-----+---+--------+------+-----+---+-----" });
                foreach (DemoIf i in St.Ifs) o.Add(" " + i.Name.PadRight(8) + (IsOff(i) ? "dis" : "en") + "    en   " + (Up(i) ? "1000     Full" : "-        -   ") + "   -     DIS Auto     Auto   -     DIS dis");
            }
            else if (old && t == "show interfaces port")
            {
                o.AddRange(new[] { "Legends: WTR - Wait To Restore", "         #   - WTR Timer is Running & Port is in wait-to-restore state", "         *   - Permanent Shutdown", " Slot/    Admin     Link    Violations  Recovery   Recovery   WTR   Alias", " Port     Status   Status               Time       Max        (sec)", "---------+---------+-------+-----------+----------+----------+-----+---------" });
                foreach (DemoIf i in St.Ifs) o.Add("  " + i.Name.PadRight(9) + (IsOff(i) ? "disable" : "enable").PadRight(9) + (Up(i) ? "up" : "down").PadRight(9) + "none        300        10         0   \"" + Desc(i) + "\"");
            }
            else if (t == "show vlan")
            {
                o.AddRange(new[] { " vlan    type   admin   oper    ip    mtu          name", "------+-------+-------+------+------+------+------------------" });
                foreach (KeyValuePair<int, string> v in St.Vlans) o.Add(("" + v.Key).PadRight(8) + "std       Ena     Ena   Dis    1500    " + v.Value);
            }
            else if (t == (old ? "show vlan port" : "show vlan members"))
            {
                o.AddRange(new[] { "  vlan      port         type         status", "--------+------------+------------+--------------" });
                foreach (int v in St.Vlans.Keys)
                    foreach (DemoIf i in St.Ifs)
                        if (Untag(i) == v || Tags(i).Contains(v)) o.Add(("     " + v).PadRight(10) + i.Name.PadRight(13) + (Untag(i) == v ? "default" : "qtagged").PadRight(13) + (Up(i) ? "forwarding" : "inactive"));
            }
            else if (t == "show configuration snapshot" || t == "show configuration snapshot all") Config(o);
            else { Bad(w[w.Length - 1]); return; }
            Print(o);
        }

        private void Config(List<string> o)
        {
            string port = old ? "" : "port ";
            o.AddRange(new[] { old ? "! Chassis :" : "! Chassis:", "system name \"" + St.Hostname + "\"", "", old ? "! VLAN :" : "! Interface:" });
            if (old) Vlans(o);
            if (old) o.AddRange(new[] { "! 802.1Q :" });
            foreach (DemoIf i in St.Ifs)
            {
                if (old) foreach (int v in Tags(i)) o.Add("vlan " + v + " 802.1q " + i.Name + " \"TAG PORT " + i.Name + " VLAN " + v + "\"");
            }
            if (old) o.Add("! Interface :");
            foreach (DemoIf i in St.Ifs)
            {
                if (IsOff(i)) o.Add("interfaces " + port + i.Name + (old ? " admin down" : " admin-state disable"));
                if (Desc(i).Length > 0) o.Add("interfaces " + port + i.Name + " alias \"" + Desc(i) + "\"");
            }
            if (old) { o.AddRange(new[] { "! IP :", "ip service all" }); return; }
            o.Add("! VLAN:");
            Vlans(o);
            foreach (int v in St.Vlans.Keys)
            {
                foreach (string s in Ports.Segments(Members(v, true), false)) o.Add("vlan " + v + " members port " + s + " tagged");
            }
            o.AddRange(new[] { "! Spanning Tree:", "spantree vlan 1 admin-state enable" });
        }

        private void Vlans(List<string> o)
        {
            foreach (KeyValuePair<int, string> v in St.Vlans)
            {
                if (old) o.Add("vlan " + v.Key + " enable name \"" + v.Value + "\"");
                else { o.Add("vlan " + v.Key + " admin-state enable"); if (v.Key > 1) o.Add("vlan " + v.Key + " name \"" + v.Value + "\""); }
                if (v.Key == 1) continue;
                foreach (string s in Ports.Segments(Members(v.Key, false), false)) o.Add(old ? "vlan " + v.Key + " port default " + s : "vlan " + v.Key + " members port " + s + " untagged");
            }
        }
    }

    internal sealed class ExosLab : TagLab
    {
        private int count = 1;
        private bool dirty;

        public override string Prompt { get { return (dirty ? "* " : "") + St.Hostname + "." + count + " # "; } }
        public override string More { get { return "Press <SPACE> to continue or <Q> to quit:"; } }
        public override void Leave() { }

        public override string[] Commands
        {
            get { return new[] { "show switch", "show version", "show ports information", "show vlan", "show configuration", "create vlan \"<NAME>\" tag <ID>", "delete vlan <NAME>", "configure vlan <NAME> tag <ID>", "configure vlan <NAME> add ports <PORT> untagged", "configure vlan <NAME> add ports <PORT> tagged", "configure vlan <NAME> delete ports <PORT>", "configure ports <PORT> description-string \"<TEXT>\"", "unconfigure ports <PORT> description-string", "enable ports <PORT>", "disable ports <PORT>", "configure snmp sysname \"<NAME>\"", "save configuration", "disable clipaging", "logout" }; }
        }

        private void Bad(string word) { Say("%% Invalid input detected at '^' marker. (" + word + ")"); }

        private int Find(string name)
        {
            foreach (KeyValuePair<int, string> v in St.Vlans) if (string.Equals(v.Value, name, StringComparison.OrdinalIgnoreCase)) return v.Key;
            int id = Vlan(name);
            return St.Vlans.ContainsKey(id) ? id : 0;
        }

        private string Title(int v) { return v == 1 ? "Default" : St.Vlans[v]; }

        public override void Run(string text)
        {
            string t = string.Join(" ", Words(text));
            if (t.StartsWith("#")) return;
            count++;
            if (t.StartsWith("show ")) { Show(t); return; }
            if (t == "disable clipaging") { PageLength = 0; return; }
            if (t == "enable clipaging") { PageLength = 24; return; }
            if (t == "logout" || t == "exit" || t == "quit") { Quit(); return; }
            if (t == "save configuration" || t == "save configuration primary")
            {
                Out("The configuration file primary.cfg already exists.\r\nDo you want to save configuration to primary.cfg and overwrite it? (y/N) ");
                Answer = delegate(string a)
                {
                    if (!a.Trim().StartsWith("y", StringComparison.OrdinalIgnoreCase)) { Say("Save configuration cancelled."); return; }
                    Save();
                    dirty = false;
                    Say("Saving configuration on master ....... done!", "Configuration saved to primary.cfg successfully.");
                };
                return;
            }
            Match m = Regex.Match(t, "^(enable|disable) ports? (\\S+)$");
            if (m.Success)
            {
                List<DemoIf> on = Pick(m.Groups[2].Value);
                if (on == null) { Bad(m.Groups[2].Value); return; }
                foreach (DemoIf i in on) SetOff(i, m.Groups[1].Value == "disable");
                dirty = true;
                return;
            }
            m = Regex.Match(t, "^(?:configure ports (\\S+) description-string (\"[^\"]*\"|[^\\s\"]+)|unconfigure ports (\\S+) description-string)$");
            if (m.Success)
            {
                List<DemoIf> on = Pick(m.Groups[1].Value + m.Groups[3].Value);
                if (on == null) { Bad("ports"); return; }
                foreach (DemoIf i in on) SetDesc(i, m.Groups[2].Value.Trim('"'));
                dirty = true;
                return;
            }
            m = Regex.Match(t, "^create vlan \"?([^\"\\s]+)\"?(?: tag (\\d+))?$");
            if (m.Success)
            {
                string name = m.Groups[1].Value;
                if (Find(name) > 0) { Say("Error: VLAN " + name + " already exists."); return; }
                int id = m.Groups[2].Success ? Vlan(m.Groups[2].Value) : 4094;
                while (!m.Groups[2].Success && St.Vlans.ContainsKey(id)) id--;
                St.Vlans[id] = name;
                dirty = true;
                return;
            }
            m = Regex.Match(t, "^configure vlan \"?([^\"\\s]+)\"? tag (\\d+)$");
            if (m.Success)
            {
                int now = Find(m.Groups[1].Value), id = Vlan(m.Groups[2].Value);
                if (now == 0) { Bad(m.Groups[1].Value); return; }
                if (id == now) return;
                if (id == 0 || St.Vlans.ContainsKey(id)) { Say("Error: 802.1Q Tag " + m.Groups[2].Value + " is assigned to VLAN " + (id == 0 ? "" : Title(id)) + "."); return; }
                string name = St.Vlans[now];
                St.Vlans.Remove(now);
                St.Vlans[id] = name;
                foreach (DemoIf i in St.Ifs)
                {
                    bool tagged = Tags(i).Contains(now), un = Untag(i) == now;
                    if (tagged || un) { Quit2(i, now, 0); Join(i, id, tagged, 0); }
                }
                dirty = true;
                return;
            }
            m = Regex.Match(t, "^delete vlan \"?([^\"\\s]+)\"?$");
            if (m.Success)
            {
                int v = Find(m.Groups[1].Value);
                if (v < 2) { Bad(m.Groups[1].Value); return; }
                Forget(v, 0);
                dirty = true;
                return;
            }
            m = Regex.Match(t, "^configure vlan \"?([^\"\\s]+)\"? (add|delete) ports (.+?)(?: (tagged|untagged))?$");
            if (m.Success)
            {
                int v = Find(m.Groups[1].Value);
                List<DemoIf> on = m.Groups[3].Value == "all" ? St.Ifs : Pick(m.Groups[3].Value.Replace(" ", ""));
                if (v == 0) { Bad(m.Groups[1].Value); return; }
                if (on == null) { Bad(m.Groups[3].Value); return; }
                foreach (DemoIf i in on)
                {
                    if (m.Groups[2].Value == "delete") { Quit2(i, v, 0); continue; }
                    bool tagged = m.Groups[4].Value == "tagged";
                    if (!tagged && Untag(i) != 0 && Untag(i) != v) { Say("Error: Protocol conflict when adding untagged port " + i.Name + ". Either add this port as tagged or assign another protocol to this VLAN."); return; }
                    Join(i, v, tagged, 0);
                }
                dirty = true;
                return;
            }
            m = Regex.Match(t, "^configure snmp sysname \"?([^\"\\s]+)\"?$");
            if (m.Success) { St.Hostname = m.Groups[1].Value; dirty = true; return; }
            Bad(Words(t)[0]);
        }

        private void Show(string t)
        {
            List<string> o = new List<string>();
            if (t == "show switch") o.AddRange(new[] { "", "SysName:          " + St.Hostname, "SysLocation:", "System MAC:       00:04:96:9C:11:20", "System Type:      " + DemoSwitch.RealModel(St.Model), "", "Current State:    OPERATIONAL", "Image Selected:   primary", "Primary ver:      " + St.Version, "Simulated by Switchsmith" });
            else if (t == "show version") o.AddRange(new[] { "Switch      : 800612-00-07 1717N-41234 Rev 7 BootROM: 1.0.2.1    IMG: " + St.Version, "", "Image   : ExtremeXOS version " + St.Version + " by release-manager" });
            else if (t == "show ports information" || t == "show ports information port-number")
            {
                o.AddRange(new[] { "Port      Flags               Link      ELSM Link  Num Num  Num   Jumbo QOS     Load", "                              State     /OAM UPS   STP VLAN Proto Size  profile Master", "=====================================================================================" });
                foreach (DemoIf i in St.Ifs) o.Add(i.Name.PadRight(10) + (IsOff(i) ? "D" : "E") + "m------e--fMB---x-  " + (Up(i) ? "active" : "ready").PadRight(10) + "-/-     0   1    " + (Tags(i).Count + (Untag(i) == 0 ? 0 : 1)) + "    0    9216  none");
                o.AddRange(new[] { "=====================================================================================", "> indicates Port Display Name truncated past 8 characters", "Flags : a - Load Sharing Algorithm address-based, D - Port Disabled," });
            }
            else if (t == "show vlan")
            {
                o.AddRange(new[] { "Name            VID  Protocol Addr       Flags                         Proto  Ports  Virtual", "                                                                               Active router", "                                                                               /Total", new string('-', 95) });
                foreach (int v in St.Vlans.Keys) o.Add(Title(v).PadRight(16) + ("" + v).PadRight(5) + "--------------------------------T------------  ANY    " + St.Ifs.FindAll(delegate(DemoIf i) { return Up(i) && (Untag(i) == v || Tags(i).Contains(v)); }).Count + " /" + (Members(v, false).Count + Members(v, true).Count) + "  VR-Default");
            }
            else if (t == "show configuration")
            {
                o.AddRange(new[] { "#", "# Module devmgr configuration.", "#", "configure snmp sysName \"" + St.Hostname + "\"", "", "#", "# Module vlan configuration.", "#", "configure vlan default delete ports all" });
                foreach (int v in St.Vlans.Keys) if (v > 1) o.AddRange(new[] { "create vlan \"" + St.Vlans[v] + "\"", "configure vlan " + St.Vlans[v] + " tag " + v });
                foreach (DemoIf i in St.Ifs) if (IsOff(i)) o.Add("disable port " + i.Name);
                foreach (DemoIf i in St.Ifs) if (Desc(i).Length > 0) o.Add("configure ports " + i.Name + " description-string \"" + Desc(i) + "\"");
                foreach (int v in St.Vlans.Keys)
                {
                    List<string> tagged = Members(v, true), plain = Members(v, false);
                    if (tagged.Count > 0) o.Add("configure vlan " + Title(v) + " add ports " + Ports.Compact(tagged) + " tagged");
                    if (plain.Count > 0) o.Add("configure vlan " + Title(v) + " add ports " + Ports.Compact(plain) + " untagged");
                }
                o.AddRange(new[] { "", "#", "# Module fdb configuration.", "#" });
            }
            else { Bad(t.Substring(5)); return; }
            Print(o);
        }
    }

    internal sealed class ProcurveLab : TagLab
    {
        private string mode = "exec", label = "";
        private int vlan;
        private List<DemoIf> on = new List<DemoIf>();

        public override string Prompt { get { return St.Hostname + (mode == "exec" ? "# " : mode == "config" ? "(config)# " : mode == "vlan" ? "(vlan-" + vlan + ")# " : "(eth-" + label + ")# "); } }
        public override string More { get { return "-- MORE --, next page: Space, next line: Enter, quit: Control-C"; } }
        public override void Leave() { mode = "exec"; }

        public override string[] Commands
        {
            get
            {
                if (mode == "exec") return new[] { "configure terminal", "show interfaces brief", "show running-config", "show vlans", "show version", "write memory", "no page", "exit" };
                if (mode == "config") return new[] { "hostname \"<NAME>\"", "vlan <ID>", "no vlan <ID>", "interface <PORT>", "interface <PORT>-<PORT>", "exit", "end" };
                if (mode == "vlan") return new[] { "name \"<NAME>\"", "untagged <PORT>", "tagged <PORT>", "no tagged <PORT>", "exit", "end" };
                return new[] { "name \"<TEXT>\"", "no name", "enable", "disable", "untagged vlan <ID>", "tagged vlan <ID>", "no tagged vlan <ID>", "exit", "end" };
            }
        }

        private void Bad(string word) { Say("Invalid input: " + word); }

        public override void Run(string text)
        {
            string[] w = Words(text);
            string t = string.Join(" ", w);
            if (t.StartsWith(";") || t.StartsWith("!")) return;
            if (w[0] == "show") { Show(t, w); return; }
            if (t == "no page") { PageLength = 0; return; }
            if (t == "page") { PageLength = 24; return; }
            if (t == "write memory") { System.Threading.Thread.Sleep(200); Save(); return; }
            if (mode == "exec")
            {
                if (t == "configure terminal" || t == "configure") mode = "config";
                else if (t == "exit") Quit();
                else Bad(w.Length > 1 ? w[1] : w[0]);
                return;
            }
            if (t == "end") { mode = "exec"; return; }
            if (t == "exit") { mode = mode == "config" ? "exec" : "config"; return; }
            if (w[0] == "interface" && w.Length == 2)
            {
                List<DemoIf> found = Pick(w[1]);
                if (found == null) { Say("Module not present for port or invalid port: " + w[1]); return; }
                on = found;
                label = w[1];
                mode = "if";
                return;
            }
            Match m = Regex.Match(t, "^vlan (\\d+)$");
            if (m.Success && Vlan(w[1]) > 0)
            {
                vlan = Vlan(w[1]);
                if (!St.Vlans.ContainsKey(vlan)) St.Vlans[vlan] = "VLAN" + vlan;
                mode = "vlan";
                return;
            }
            if (mode == "config")
            {
                m = Regex.Match(t, "^hostname \"?([^\"\\s]+)\"?$");
                if (m.Success) St.Hostname = m.Groups[1].Value;
                else if (Regex.IsMatch(t, "^no vlan \\d+$") && Vlan(w[2]) > 1) Forget(Vlan(w[2]), 1);
                else Bad(w[0]);
                return;
            }
            m = Regex.Match(t, "^name (\"[^\"]+\"|[^\\s\"]+)$");
            if (mode == "vlan")
            {
                Match p = Regex.Match(t, "^(no )?(tagged|untagged) (\\S+)$");
                List<DemoIf> found = p.Success ? Pick(p.Groups[3].Value) : null;
                if (m.Success) St.Vlans[vlan] = m.Groups[1].Value.Trim('"');
                else if (found == null) Bad(w[w.Length - 1]);
                else foreach (DemoIf i in found) if (p.Groups[1].Success) Quit2(i, vlan, 0); else Join(i, vlan, p.Groups[2].Value == "tagged", 0);
                return;
            }
            if (m.Success) foreach (DemoIf i in on) SetDesc(i, m.Groups[1].Value.Trim('"'));
            else if (t == "no name") foreach (DemoIf i in on) SetDesc(i, "");
            else if (t == "enable" || t == "disable") foreach (DemoIf i in on) SetOff(i, t == "disable");
            else
            {
                m = Regex.Match(t, "^(no )?(tagged|untagged) vlan ([\\d,\\-]+)$");
                if (!m.Success) { Bad(w[0]); return; }
                foreach (int v in Set(m.Groups[3].Value))
                {
                    if (!St.Vlans.ContainsKey(v)) { Say("VLAN " + v + " does not exist."); return; }
                    foreach (DemoIf i in on)
                    {
                        bool tagged = m.Groups[2].Value == "tagged";
                        if (!m.Groups[1].Success) { Join(i, v, tagged, 0); continue; }
                        if (tagged ? !Tags(i).Contains(v) : Untag(i) != v) { Bad("" + v); return; }
                        if (Tags(i).Count + (Untag(i) == 0 ? 0 : 1) == 1) { Say("Error: port " + i.Name + " must belong to at least one VLAN."); return; }
                        Quit2(i, v, 0);
                    }
                }
            }
        }

        private void Show(string t, string[] w)
        {
            List<string> o = new List<string>();
            string sku = DemoSwitch.RealModel(St.Model);
            if (t == "show version") o.AddRange(new[] { "Image stamp:    /ws/swbuildm/rel_ajanta_qaoff/code/build/lvm(swbuildm_rel_ajanta_qaoff_rel_ajanta)", "                Oct 12 2023 09:12:11", "                " + St.Version, "                1255", "Boot Image:     Primary", "", "Simulated by Switchsmith" });
            else if (t == "show interfaces brief")
            {
                o.AddRange(new[] { "", " Status and Counters - Port Status", "", "                          | Intrusion                           MDI  Flow Bcast", "  Port         Type       | Alert     Enabled Status Mode       Mode Ctrl Limit", "  ------------ ---------- + --------- ------- ------ ---------- ---- ---- -----" });
                foreach (DemoIf i in St.Ifs) o.Add("  " + i.Name.PadRight(13) + (i.Name.IndexOf('A') >= 0 ? "10GbE-T" : "100/1000T").PadRight(11) + "| No        " + (IsOff(i) ? "No " : "Yes") + "     " + (Up(i) ? "Up  " : "Down") + "   " + (Up(i) ? "1000FDx" : "1000FDx") + "    MDIX off  0");
                o.Add("");
            }
            else if (t == "show vlans" || t == "show vlan")
            {
                o.AddRange(new[] { "", " Status and Counters - VLAN Information", "", "  VLAN ID Name                             | Status     Voice Jumbo", "  ------- -------------------------------- + ---------- ----- -----" });
                foreach (KeyValuePair<int, string> v in St.Vlans) o.Add("  " + ("" + v.Key).PadRight(8) + (v.Key == 1 ? "DEFAULT_VLAN" : v.Value).PadRight(33) + "| Port-based No    No");
            }
            else if (t == "show running-config")
            {
                o.AddRange(new[] { "", "Running configuration:", "", "; " + sku + " Configuration Editor; Created on release #" + St.Version, "; Ver #14:01.4f.f8.1d.9b.3f.bf.bb.ef.7c.59.fc.6b.fb.9f.fc.ff.ff.37.ef:91", "hostname \"" + St.Hostname + "\"", "module 1 type " + sku.ToLowerInvariant() });
                foreach (DemoIf i in St.Ifs)
                {
                    if (!IsOff(i) && Desc(i).Length == 0) continue;
                    o.Add("interface " + i.Name);
                    if (IsOff(i)) o.Add("   disable");
                    if (Desc(i).Length > 0) o.Add("   name \"" + Desc(i) + "\"");
                    o.Add("   exit");
                }
                foreach (KeyValuePair<int, string> v in St.Vlans)
                {
                    o.AddRange(new[] { "vlan " + v.Key, "   name \"" + (v.Key == 1 ? "DEFAULT_VLAN" : v.Value) + "\"" });
                    List<string> plain = Members(v.Key, false), tagged = Members(v.Key, true);
                    if (v.Key == 1)
                    {
                        List<string> gone = St.Ifs.FindAll(delegate(DemoIf i) { return Untag(i) != 1; }).ConvertAll(delegate(DemoIf i) { return i.Name; });
                        if (gone.Count > 0) o.Add("   no untagged " + Ports.Compact(gone).Replace(" ", ""));
                    }
                    if (plain.Count > 0) o.Add("   untagged " + Ports.Compact(plain).Replace(" ", ""));
                    if (tagged.Count > 0) o.Add("   tagged " + Ports.Compact(tagged).Replace(" ", ""));
                    o.Add(v.Key == 1 ? "   ip address dhcp-bootp" : "   no ip address");
                    o.Add("   exit");
                }
                o.Add("");
            }
            else { Bad(w[w.Length - 1]); return; }
            Print(o);
        }
    }

    internal sealed class ComwareLab : LabCli
    {
        private static readonly string[] Order = { "description", "port link-type", "undo port trunk permit", "port trunk permit", "port trunk pvid", "port access vlan", "shutdown", "stp" };
        private string mode = "user", label = "";
        private int vlan;
        private List<DemoIf> on = new List<DemoIf>();

        public override string Prompt { get { return mode == "user" ? "<" + St.Hostname + ">" : "[" + St.Hostname + (mode == "system" ? "" : "-" + label) + "]"; } }
        public override string More { get { return "---- More ----"; } }
        public override void Leave() { mode = "user"; }

        public override string[] Commands
        {
            get
            {
                if (mode == "user") return new[] { "system-view", "display interface brief", "display vlan brief", "display current-configuration", "display current-configuration interface <PORT>", "display version", "save", "save force", "screen-length disable", "quit" };
                if (mode == "system") return new[] { "sysname <NAME>", "vlan <ID>", "undo vlan <ID>", "interface <PORT>", "interface range <PORT> to <PORT>", "quit", "return" };
                if (mode == "vlan") return new[] { "name <NAME>", "quit", "return" };
                return new[] { "description <TEXT>", "shutdown", "undo shutdown", "port link-type access", "port link-type trunk", "port access vlan <ID>", "port trunk pvid vlan <ID>", "port trunk permit vlan <LIST>", "stp edged-port", "default", "undo <COMMAND>", "quit", "return" };
            }
        }

        private bool Bad() { Say(new string(' ', Prompt.Length) + "^", " % Unrecognized command found at '^' position."); return false; }

        public override void Run(string text)
        {
            string[] w = Words(text);
            string t = string.Join(" ", w);
            if (w[0] == "display") { Display(t, w); return; }
            if (t == "save force" || t == "save")
            {
                Save();
                Say("Validating file. Please wait...", "Saved the current configuration to mainboard device successfully.");
                return;
            }
            if (mode == "user")
            {
                if (t == "system-view") { Say("System View: return to User View with Ctrl+Z."); mode = "system"; }
                else if (t == "screen-length disable") PageLength = 0;
                else if (t == "quit") Quit();
                else Bad();
                return;
            }
            if (t == "return") { mode = "user"; return; }
            if (t == "quit") { mode = mode == "system" ? "user" : "system"; return; }
            if (w[0] == "interface" && (w.Length == 2 && Named(w[1]) != null || w.Length == 5 && w[1] == "range" && w[3] == "to" && Named(w[2]) != null && Named(w[4]) != null))
            {
                bool range = w.Length == 5;
                int a = St.Ifs.IndexOf(Named(w[range ? 2 : 1])), b = range ? St.Ifs.IndexOf(Named(w[4])) : a;
                if (b < a) { Bad(); return; }
                on = St.Ifs.GetRange(a, b - a + 1);
                label = range ? "if-range" : Long(on[0]);
                mode = "if";
                return;
            }
            if (w[0] == "vlan" && w.Length == 2 && Vlan(w[1]) > 0)
            {
                vlan = Vlan(w[1]);
                if (!St.Vlans.ContainsKey(vlan)) St.Vlans[vlan] = "VLAN " + vlan.ToString("0000");
                label = "vlan" + vlan;
                mode = "vlan";
                return;
            }
            if (mode == "system")
            {
                if (w[0] == "sysname" && w.Length == 2) St.Hostname = w[1];
                else if (Regex.IsMatch(t, "^undo vlan \\d+$") && Vlan(w[2]) > 1) St.Vlans.Remove(Vlan(w[2]));
                else Bad();
                return;
            }
            if (mode == "vlan")
            {
                if (w[0] == "name" && w.Length > 1) St.Vlans[vlan] = t.Substring(5);
                else Bad();
                return;
            }
            if (t == "default")
            {
                Out("This command will restore the default settings. Continue? [Y/N]:");
                Answer = delegate(string a) { if (a.Trim().StartsWith("y", StringComparison.OrdinalIgnoreCase)) foreach (DemoIf i in on) i.Lines.Clear(); };
                return;
            }
            foreach (DemoIf i in on) if (!Apply(i, w, t)) return;
        }

        private static string Spans(string text) { return Regex.Replace(text.Replace(" to ", "-"), "\\s+", ","); }

        private static SortedSet<int> Allowed(DemoIf i)
        {
            string l = Get(i, "port trunk permit vlan");
            if (l.Length == 0) return Set(i.Lines.Contains("undo port trunk permit vlan 1") ? "" : "1");
            return Set(l == "all" ? "1-4094" : Spans(l));
        }

        private bool Apply(DemoIf i, string[] w, string t)
        {
            bool undo = w[0] == "undo";
            string c = undo ? t.Substring(4).Trim() : t;
            bool trunk = Get(i, "port link-type") == "trunk";
            if (c == "shutdown") Put(i, "shutdown", undo ? null : c, Order);
            else if (undo && c == "description" || !undo && c.StartsWith("description ")) Put(i, "description", undo ? null : c, Order);
            else if (c == "stp edged-port") Put(i, c, undo ? null : c, Order);
            else if (Regex.IsMatch(c, undo ? "^port link-type$" : "^port link-type (access|trunk)$"))
            {
                bool next = !undo && w[2] == "trunk";
                if (next == trunk) return true;
                i.Lines.RemoveAll(delegate(string l) { return l.StartsWith("port ") || l.StartsWith("undo port "); });
                if (next) Put(i, null, c, Order);
            }
            else if (Regex.IsMatch(c, undo ? "^port access vlan$" : "^port access vlan \\d+$"))
            {
                int v = undo ? 1 : Vlan(w[3]);
                if (trunk) { Say(" % Wrong port type: the port is not an access port."); return false; }
                if (!St.Vlans.ContainsKey(v)) { Say(" % The specified VLAN does not exist."); return false; }
                Put(i, "port access vlan", v == 1 ? null : c, Order);
            }
            else if (Regex.IsMatch(c, undo ? "^port trunk pvid vlan$" : "^port trunk pvid vlan \\d+$") && trunk) Put(i, "port trunk pvid", undo || w[4] == "1" ? null : c, Order);
            else if (Regex.IsMatch(c, "^port trunk permit vlan (all|\\d+( to \\d+)?( \\d+( to \\d+)?)*)$"))
            {
                if (!trunk) { Say(" % Wrong port type: the port is not a trunk port."); return false; }
                string list = c.Substring(23);
                if (Regex.Matches(list.Replace(" to ", "-"), "\\S+").Count > 10) { Say(" % Too many parameters found at '^' position."); return false; }
                SortedSet<int> now = Allowed(i), delta = Set(list == "all" ? "1-4094" : Spans(list));
                if (undo) now.ExceptWith(delta); else now.UnionWith(delta);
                Put(i, "undo port trunk permit vlan", now.Contains(1) ? null : "undo port trunk permit vlan 1", Order);
                string all = Text(now, " to ", " ");
                Put(i, "port trunk permit vlan", now.Count == 0 || all == "1" ? null : "port trunk permit vlan " + (all == "1 to 4094" ? "all" : all), Order);
            }
            else return Bad();
            return true;
        }

        private static string Short(DemoIf i) { return i.Name.StartsWith("Gi") ? "GE" + i.Name.Substring(2) : i.Name; }

        private void Display(string t, string[] w)
        {
            List<string> o = new List<string>();
            if (t == "display version") o.AddRange(new[] { "HPE Comware Software, Version 7.1.070, Release " + St.Version, "Copyright (c) 2010-2022 Hewlett Packard Enterprise Development LP", "HPE " + DemoSwitch.RealModel(St.Model) + " uptime is 8 weeks, 2 days, 4 hours, 11 minutes", "Simulated by Switchsmith" });
            else if (t == "display interface brief")
            {
                o.AddRange(new[] { "Brief information on interfaces in route mode:", "Link: ADM - administratively down; Stby - standby", "Protocol: (s) - spoofing", "Interface            Link Protocol Primary IP      Description", "NULL0                UP   UP(s)    --", "Vlan1                UP   UP       10.0.0.12", "", "Brief information on interfaces in bridge mode:", "Link: ADM - administratively down; Stby - standby", "Speed: (a) - auto", "Duplex: (a)/A - auto; H - half; F - full", "Type: A - access; T - trunk; H - hybrid", "Interface            Link Speed   Duplex Type PVID Description" });
                foreach (DemoIf i in St.Ifs)
                {
                    bool off = i.Lines.Contains("shutdown"), up = i.Link && !off, trunk = Get(i, "port link-type") == "trunk";
                    string v = Get(i, trunk ? "port trunk pvid vlan" : "port access vlan");
                    o.Add((Short(i).PadRight(21) + (off ? "ADM" : up ? "UP" : "DOWN").PadRight(5) + (up ? "1G(a)" : "auto").PadRight(8) + (up ? "F(a)" : "A").PadRight(7) + (trunk ? "T" : "A").PadRight(5) + (v.Length > 0 ? v : "1").PadRight(5) + Get(i, "description")).TrimEnd());
                }
            }
            else if (t == "display vlan brief")
            {
                o.AddRange(new[] { "Brief information about all VLANs:", "Supported Minimum VLAN ID: 1", "Supported Maximum VLAN ID: 4094", "Default VLAN ID: 1", "VLAN ID   Name                             Port" });
                foreach (KeyValuePair<int, string> v in St.Vlans) o.Add(("" + v.Key).PadRight(10) + v.Value);
            }
            else if (t == "display current-configuration")
            {
                o.AddRange(new[] { "#", " version 7.1.070, Release " + St.Version, "#", " sysname " + St.Hostname, "#", "vlan 1", "#" });
                foreach (KeyValuePair<int, string> v in St.Vlans) if (v.Key > 1) o.AddRange(new[] { "vlan " + v.Key, " name " + v.Value, "#" });
                foreach (DemoIf i in St.Ifs) Port(o, i);
                o.AddRange(new[] { "interface Vlan-interface1", " ip address dhcp-alloc", "#", "return" });
            }
            else if (t.StartsWith("display current-configuration interface ") && w.Length == 4 && Named(w[3]) != null) { o.Add("#"); Port(o, Named(w[3])); o.Add("return"); }
            else { Bad(); return; }
            Print(o);
        }

        private static void Port(List<string> o, DemoIf i)
        {
            o.Add("interface " + Long(i));
            foreach (string l in i.Lines) o.Add(" " + l);
            o.Add("#");
        }
    }

    internal sealed class DellLab : LabCli
    {
        private static readonly string[] Order = { "description", "shutdown", "switchport mode", "switchport access vlan", "switchport trunk allowed vlan", "spanning-tree" };
        private string mode = "exec", label = "";
        private int vlan;
        private List<DemoIf> on = new List<DemoIf>();

        public override string Prompt { get { return St.Hostname + (mode == "exec" ? "# " : mode == "config" ? "(config)# " : mode == "vlan" ? "(conf-if-vl-" + vlan + ")# " : "(" + label + ")# "); } }
        public override string More { get { return "--More--"; } }
        public override void Leave() { mode = "exec"; }

        public override string[] Commands
        {
            get
            {
                if (mode == "exec") return new[] { "configure terminal", "show interface status", "show running-configuration", "show vlan", "show version", "write memory", "terminal length 0", "exit" };
                if (mode == "config") return new[] { "hostname <NAME>", "interface vlan <ID>", "no interface vlan <ID>", "interface ethernet<PORT>", "interface range ethernet<PORT>-<PORT>", "exit", "end" };
                if (mode == "vlan") return new[] { "description <TEXT>", "exit", "end" };
                return new[] { "description <TEXT>", "shutdown", "no shutdown", "switchport mode access", "switchport mode trunk", "switchport access vlan <ID>", "switchport trunk allowed vlan <LIST>", "spanning-tree port type edge", "no <COMMAND>", "exit", "end" };
            }
        }

        private bool Bad() { Say("% Error: Unrecognized command."); return false; }

        private DemoIf Eth(string name)
        {
            Match m = Regex.Match(name, "^ethernet ?(\\d+/\\d+/\\d+)$");
            return m.Success ? St.Find("Et" + m.Groups[1].Value) : null;
        }

        public override void Run(string text)
        {
            string[] w = Words(text);
            string t = string.Join(" ", w);
            if (t.StartsWith("!")) return;
            if (w[0] == "show") { Show(t); return; }
            if (mode == "exec")
            {
                if (t == "configure terminal") mode = "config";
                else if (t == "terminal length 0") PageLength = 0;
                else if (t == "write memory") { System.Threading.Thread.Sleep(200); Save(); }
                else if (t == "exit") Quit();
                else Bad();
                return;
            }
            if (t == "end") { mode = "exec"; return; }
            if (t == "exit") { mode = mode == "config" ? "exec" : "config"; return; }
            Match m = Regex.Match(t, "^(no )?interface vlan ?(\\d+)$");
            if (m.Success && Vlan(m.Groups[2].Value) > 0)
            {
                int v = Vlan(m.Groups[2].Value);
                if (m.Groups[1].Success) { if (v > 1) St.Vlans.Remove(v); return; }
                vlan = v;
                if (!St.Vlans.ContainsKey(v)) St.Vlans[v] = "";
                mode = "vlan";
                return;
            }
            m = Regex.Match(t, "^interface (range )?(ethernet ?\\d+/\\d+/\\d+)(?:-(\\d+/\\d+/\\d+))?$");
            if (m.Success)
            {
                DemoIf a = Eth(m.Groups[2].Value), b = m.Groups[3].Success ? Eth("ethernet" + m.Groups[3].Value) : a;
                if (a == null || b == null || m.Groups[3].Success != m.Groups[1].Success || St.Ifs.IndexOf(b) < St.Ifs.IndexOf(a)) { Say("% Error: Invalid interface."); return; }
                on = St.Ifs.GetRange(St.Ifs.IndexOf(a), St.Ifs.IndexOf(b) - St.Ifs.IndexOf(a) + 1);
                label = on.Count == 1 ? "conf-if-eth" + a.Name.Substring(2) : "conf-range-eth" + a.Name.Substring(2) + "-" + b.Name.Substring(2);
                mode = "if";
                return;
            }
            if (mode == "vlan")
            {
                m = Regex.Match(t, "^description (\"[^\"]+\"|[^\\s\"]+)$");
                if (m.Success) St.Vlans[vlan] = m.Groups[1].Value.Trim('"'); else Bad();
                return;
            }
            if (mode == "config")
            {
                if (w[0] == "hostname" && w.Length == 2) St.Hostname = w[1]; else Bad();
                return;
            }
            foreach (DemoIf i in on) if (!Apply(i, t)) return;
        }

        private bool Apply(DemoIf i, string t)
        {
            bool no = t.StartsWith("no ");
            string c = no ? t.Substring(3) : t;
            bool trunk = i.Lines.Contains("switchport mode trunk");
            if (c == "shutdown") Put(i, c, no ? null : c, Order);
            else if (no && c == "description" || !no && Regex.IsMatch(c, "^description (\"[^\"]+\"|[^\"]+)$"))
            {
                if (!no && c.IndexOf('"') < 0 && c.Split(' ').Length > 2) return Bad();
                Put(i, "description", no ? null : "description " + c.Substring(12).Trim('"'), Order);
            }
            else if (c.StartsWith("flowcontrol ")) return true;
            else if (c == "spanning-tree port type edge") Put(i, c, no ? null : c, Order);
            else if (!no && (c == "switchport mode access" || c == "switchport mode trunk"))
            {
                Put(i, "switchport mode", c.EndsWith("trunk") ? c : null, Order);
                if (c.EndsWith("access")) Put(i, "switchport trunk allowed vlan", null, Order);
            }
            else if (!no && Regex.IsMatch(c, "^switchport access vlan \\d+$"))
            {
                int v = Vlan(c.Substring(23));
                if (!St.Vlans.ContainsKey(v)) { Say("% Error: VLAN " + c.Substring(23) + " does not exist."); return false; }
                Put(i, "switchport access vlan", v == 1 ? null : c, Order);
            }
            else if (Regex.IsMatch(c, "^switchport trunk allowed vlan [\\d,\\-]+$"))
            {
                if (!trunk) { Say("% Error: Interface is not in trunk mode."); return false; }
                SortedSet<int> now = Set(Get(i, "switchport trunk allowed vlan")), delta = Set(c.Substring(30));
                foreach (int v in delta) if (!no && !St.Vlans.ContainsKey(v)) { Say("% Error: VLAN " + v + " does not exist."); return false; }
                if (no) now.ExceptWith(delta); else now.UnionWith(delta);
                Put(i, "switchport trunk allowed vlan", now.Count == 0 ? null : "switchport trunk allowed vlan " + Text(now, "-", ","), Order);
            }
            else return Bad();
            return true;
        }

        private void Show(string t)
        {
            List<string> o = new List<string>();
            Match one = Regex.Match(t, "^show running-configuration interface (ethernet \\d+/\\d+/\\d+)$");
            if (t == "show version") o.AddRange(new[] { "Dell EMC Networking OS10 Enterprise", "Copyright (c) 1999-2021 by Dell Inc. All Rights Reserved.", "OS Version: " + St.Version, "Build Version: " + St.Version + ".229", "System Type: " + St.Model, "Architecture: x86_64", "Up Time: 4 weeks 1 day 03:12:20", "Simulated by Switchsmith" });
            else if (t == "show interface status")
            {
                string rule = new string('-', 96);
                o.AddRange(new[] { rule, "Port            Description     Status   Speed    Duplex   Mode Vlan Tagged-Vlans", rule });
                foreach (DemoIf i in St.Ifs)
                {
                    bool up = i.Link && !i.Lines.Contains("shutdown"), trunk = i.Lines.Contains("switchport mode trunk");
                    string v = Get(i, "switchport access vlan"), d = Get(i, "description"), tags = Get(i, "switchport trunk allowed vlan");
                    o.Add(("Eth " + i.Name.Substring(2)).PadRight(16) + (d.Length > 15 ? d.Substring(0, 15) : d).PadRight(16) + (up ? "up" : "down").PadRight(9) + (up ? "10G" : "0").PadRight(9) + (up ? "full" : "auto").PadRight(9) + (trunk ? "T" : "A").PadRight(5) + (v.Length > 0 ? v : "1").PadRight(5) + (tags.Length > 0 ? tags : "-"));
                }
                o.Add(rule);
            }
            else if (t == "show vlan")
            {
                o.AddRange(new[] { "Codes: * - Default VLAN, M - Management VLAN, R - Remote Port Mirroring VLANs,", "Q: A - Access (Untagged), T - Tagged", "    NUM    Status    Description                     Q Ports" });
                foreach (KeyValuePair<int, string> v in St.Vlans) o.Add((v.Key == 1 ? "*   " : "    ") + ("" + v.Key).PadRight(7) + "Active    " + (v.Key == 1 ? "" : v.Value));
            }
            else if (t == "show running-configuration")
            {
                o.AddRange(new[] { "! Version " + St.Version, "! Last configuration change at Dec  12 09:21:04 2026", "!", "hostname " + St.Hostname, "!" });
                foreach (KeyValuePair<int, string> v in St.Vlans)
                {
                    o.Add("interface vlan" + v.Key);
                    if (v.Key > 1 && v.Value.Length > 0) o.Add(" description " + (v.Value.IndexOf(' ') < 0 ? v.Value : "\"" + v.Value + "\""));
                    o.AddRange(new[] { " no shutdown", "!" });
                }
                o.AddRange(new[] { "interface mgmt1/1/1", " no shutdown", " ip address dhcp", "!" });
                foreach (DemoIf i in St.Ifs) Port(o, i);
            }
            else if (one.Success && Eth(one.Groups[1].Value) != null) { o.Add("!"); Port(o, Eth(one.Groups[1].Value)); }
            else { Bad(); return; }
            Print(o);
        }

        private static void Port(List<string> o, DemoIf i)
        {
            o.Add("interface " + Long(i).ToLowerInvariant());
            List<string> l = new List<string>(i.Lines);
            if (!l.Contains("shutdown")) l.Insert(l.Exists(delegate(string x) { return x.StartsWith("description "); }) ? 1 : 0, "no shutdown");
            if (Get(i, "switchport access vlan").Length == 0) l.Insert(l.FindIndex(delegate(string x) { return x == "no shutdown" || x == "shutdown"; }) + (l.Contains("switchport mode trunk") ? 2 : 1), "switchport access vlan 1");
            foreach (string x in l) o.Add(" " + (x.StartsWith("description ") && x.Split(' ').Length > 2 ? "description \"" + x.Substring(12) + "\"" : x));
            o.AddRange(new[] { " flowcontrol receive off", "!" });
        }
    }
}

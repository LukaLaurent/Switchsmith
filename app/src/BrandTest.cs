using System;
using System.Collections.Generic;

namespace Switchsmith
{
    internal static partial class SelfTest
    {
        private static void TestBrands()
        {
            foreach (string p in new[] { "<HUAWEI>", "[SW-GigabitEthernet0/0/1]", "[SW-port-group]", "admin@SW-1>", "admin@SW-1#", "SW(config-if-<1/1/1-1/1/4>)#", "SW(config-if-Et1-4)#", "SW(config-vlan-10)#" }) Ok(Cisco.IsPrompt(p), "prompt " + p);
            foreach (string p in new[] { "[edit]", "[edit interfaces ge-0/0/1]", "{master:0}", "{master:0}[edit]", "Are you sure to continue?[Y/N]", "[OK]", "<a b>" }) Ok(!Cisco.IsPrompt(p), "not a prompt " + p);
            Eq(Cisco.Hostname("[~SW]"), "SW", "huawei name");
            Eq(Cisco.Hostname("admin@EX>"), "EX", "juniper name");
            Ok(!Cisco.NeedsEnable("<SW>") && !Cisco.NeedsEnable("admin@EX>") && Cisco.NeedsEnable("SW>"), "enable is only for the brands that have it");
            Eq(string.Join(" ", Ports.Expand("1/1/1-3, 1/1/49, 2/1/5-6", null).ToArray()), "1/1/1 1/1/2 1/1/3 1/1/49 2/1/5 2/1/6", "aruba ports");
            Eq(string.Join(" ", Ports.Expand("1/1/1-1/1/3", null).ToArray()), "1/1/1 1/1/2 1/1/3", "aruba range");
            Eq(string.Join(" ", Ports.Expand("ge-0/0/0-2, xe-0/2/1", null).ToArray()), "ge-0/0/0 ge-0/0/1 ge-0/0/2 xe-0/2/1", "juniper ports");
            Eq(string.Join(" ", Ports.Expand("GigabitEthernet0/0/1-2, XGigabitEthernet0/0/1, 40GE0/0/1-2, 100GE1/0/1, MultiGE0/0/1", null).ToArray()), "Gi0/0/1 Gi0/0/2 XG0/0/1 40GE0/0/1 40GE0/0/2 100GE1/0/1 MuGE0/0/1", "huawei ports");
            Eq(string.Join(" ", Ports.Expand("Gi1/0/1-2, 5, 2/0/1", null).ToArray()), "Gi1/0/1 Gi1/0/2 Gi1/0/5 Gi2/0/1", "cisco ports still read the same");
            Ok(Ports.Parse("1/0/1") == null && Ports.Parse("Gi") == null && Ports.Normalize("Et1/1") == "Et1/1" && Ports.Normalize("E1/1") == "Et1/1", "short names stay strict");

            List<PortStatus> l = ArubaBrand.ParseBrief("1/1/1     --      routed 1GbT           yes     up                              1000    --\n1/1/3     1       access 1GbT           yes     down    Waiting for link        --      --\n1/1/4     10      access 1GbT           no      down    Administratively down   --      Desk 4\nlag1      1       trunk  --             yes     up      --                      1000    --\n1/1/50    1       trunk  SFP+DAC1       yes     up                              10000   To core\n");
            Ok(l.Count == 4 && l[0].Vlan == "routed" && l[1].Status == "notconnect" && l[2].Status == "disabled" && l[2].Name == "Desk 4" && l[3].Vlan == "trunk" && l[3].Speed == "10000" && l[3].Name == "To core", "aruba table");
            l = HuaweiBrand.ParseStatus("PHY: Physical\nInterface                     PHY     Protocol Description\nGE0/0/1                       up      up       <C4> work - station 1\nGE0/0/25                      *down   down\nXGE0/0/1                      ^down   down     Core\nEth-Trunk1                    up      up\nVlanif1                       up      up\nMEth0/0/1                     down    down\n",
                "Port                        Link Type    PVID  Trunk VLAN List\nGigabitEthernet0/0/1        hybrid       1     2\nGigabitEthernet0/0/25       auto         1     1-4094\nXGigabitEthernet0/0/1       trunk        1     1-4094\n");
            Ok(l.Count == 3 && l[0].Name == "<C4> work - station 1" && l[0].Status == "connected" && l[1].Status == "disabled" && l[1].Vlan == "1" && l[2].Port == "XG0/0/1" && l[2].Vlan == "trunk", "huawei tables");
            l = Cisco.ParseStatus("Port       Name                   Status       Vlan        Duplex  Speed Type\nEt3/1/1    I am a 40G port !! Hi  connected    trunk       a-full  a-40G 40GBASE-CR4\nEt3/2/2    I am a 10G port        errdisabled  10          a-full  a-10G 40GBASE-SR\nEt3/2/5    -                      disabled     routed      a-full  a-10G 40GBASE-SR\nMa1                               connected    routed      a-full  a-1G  10/100/1000\n");
            Ok(l.Count == 3 && l[0].Vlan == "trunk" && l[1].Status == "errdisabled" && l[2].Status == "disabled", "arista table");
            ConfigFile f = ConfigFile.Parse("vlan batch 50 to 51 53\nvlan 50\n description Servers\n#\ninterface GigabitEthernet0/0/1\n port link-type access\n#\n");
            Ok(f.Vlans.Count == 3 && f.Ports["Gi0/0/1"].Count == 1, "huawei configuration");
            f = ConfigFile.Parse("interface 1/1/1\n    description TEST\n    no shutdown\n    vlan access 42\n    exit\nvlan 42\n    name TEST\n");
            Ok(f.Vlans[42] == "TEST" && f.Ports["1/1/1"].Count == 3, "aruba configuration");
            Eq(string.Join("|", Brand.Aruba.BackLines(new List<string> { "vlan access 42" }).ToArray()), "vlan access 42|shutdown", "an aruba port that was off stays off");
            Eq(string.Join("|", Brand.Huawei.Action("allowed", "10,20-22", new PortFacts { Mode = "trunk", Vlan = "1,10,30" }).ToArray()), "port trunk allow-pass vlan 10 20 to 22|undo port trunk allow-pass vlan 1 30", "huawei only removes the vlans that are there");
            Ok(Brand.Huawei.Check(new List<string> { "port trunk allow-pass vlan 10 20 to 22" }, "port trunk allow-pass vlan 10 20") != null, "a missing huawei vlan is noticed");
            Ok(Brand.Aruba.Check(new List<string> { "no shutdown" }, "shutdown\nvlan access 1") != null && Brand.Aruba.Check(new List<string> { "shutdown" }, "no shutdown") != null, "aruba port state is checked");
            Ok(Brand.Juniper.Check(new List<string> { "delete disable" }, "set disable") != null && Brand.Juniper.Check(new List<string> { "set description \"A b\"" }, "set description \"A b\"") == null, "juniper lines are checked");
        }

        private static string Show(List<PortStatus> l) { return string.Join("|", l.ConvertAll(delegate(PortStatus p) { return p.Port + "," + p.Status + "," + p.Vlan + "," + p.Name; }).ToArray()); }
        private static string Port(ConfigFile f, string port) { return f.Ports.ContainsKey(port) ? string.Join("|", f.Ports[port].ToArray()) : "missing"; }

        private static void TestFrenchBrands()
        {
            foreach (string p in new[] { "->", "Rack7_TOR-VC->", "sw1->", "X440G2-48t.12 #", "* SW-1.3 # ", "* Slot-1 Stack.7 # ", "SW-2930(eth-1/1-1/4)#", "SW(eth-A1)#", "SW(vlan-10)#", "OS10(conf-if-eth1/1/14)#", "OS10(conf-range-eth1/1/1-1/1/4)#", "OS10(conf-if-vl-10)#" }) Ok(Cisco.IsPrompt(p), "prompt " + p);
            foreach (string p in new[] { "Press any key to continue", "# Module vlan configuration.", "version 31.7.1.4", "Total: 4 #", "a -> b" }) Ok(!Cisco.IsPrompt(p), "not a prompt " + p);
            Eq(Cisco.Hostname("Rack7_TOR-VC->") + " " + Cisco.Hostname("* Slot-1 Stack.7 # "), "Rack7_TOR-VC Stack", "alcatel and extreme names");
            Ok(!Cisco.NeedsEnable("sw1->") && !Cisco.NeedsEnable("X.1 # "), "no enable on alcatel and extreme");
            Eq(string.Join(" ", Ports.Expand("1-3, 5", null).ToArray()), "1 2 3 5", "plain numbers");
            Eq(string.Join(" ", Ports.Expand("1/1-1/2,1/A1-1/A2", null).ToArray()), "1/1 1/2 1/A1 1/A2", "aruba stack ports");
            Eq(string.Join(" ", Ports.Expand("A1-A2, B3, F1", null).ToArray()), "A1 A2 B3 F1", "aruba chassis ports");
            Eq(string.Join(" ", Ports.Expand("1:1-2, 2:5", null).ToArray()), "1:1 1:2 2:5", "extreme stack ports");
            Eq(string.Join(" ", Ports.Expand("Ten-GigabitEthernet1/0/49-50, GE1/0/1", null).ToArray()), "XGE1/0/49 XGE1/0/50", "comware ports");
            Eq(string.Join(" ", Ports.Sorted(new[] { "2/1", "1/A1", "1/2", "1/10", "B1", "A2" }).ToArray()), "1/2 1/10 1/A1 A2 B1 2/1", "port order");
            Ok(Ports.Normalize("Te1/1/1") == "Te1/1/1" && Ports.Normalize("Ten1/1") == "Te1/1" && Ports.Normalize("Fort1/1") == "Fo1/1", "cisco names are still understood");

            Eq(Show(Ale8Brand.ParseStates(" 1/1/1    enable    up      0     0      \"AP hall\"\n 1/1/2    disable   down    0     0      \"\"\n")), "1/1/1,connected,,AP hall|1/1/2,disabled,,", "alcatel 8 table");
            Eq(Show(Ale8Brand.ParseStates(" *1/1     enable    up       none        300        10         0   \"Hello\"\n  1/2     enable    down     none        300        10         0   \"\"\n")), "1/1,connected,,Hello|1/2,notconnect,,", "alcatel 6 table");
            Eq(Show(ExosBrand.ParseStates("1:1     Em------e--fMB---x-  ready     -/-     0   1\n1:2       Dm------e--fMB---x-  ready     -/-\n2:1  Em------e--fMB---x-  active  -/-\n3:1  Em------e--fMB---x-  NotPresent  -/-\n")), "1:1,notconnect,,|1:2,disabled,,|2:1,connected,,|3:1,notconnect,,", "extreme table");
            Eq(Show(ProcurveBrand.ParseStates("  1/1          100/1000T  | No        Yes     Up     1000FDx    MDIX off  0\n  1/2          100/1000T  | No        No      Down   1000FDx    MDIX off  0\n  24-Trk1      100/1000T  | No        Yes     Down   1000FDx    MDIX off  0\n  A1           10GbE-T    | No        Yes     Up     10GigFD    NA   off  0\n")), "1/1,connected,,|1/2,disabled,,|24,notconnect,,|A1,connected,,", "aruba 2930 table");
            Eq(Show(ComwareBrand.ParseBrief("GE1/0/3              UP   1G(a)   F(a)   A    1    Desk 4\nGE1/0/4              ADM  auto    A      A    10\nXGE1/0/49            DOWN 10G     F      T    1    Core\nVlan1                UP   UP       10.0.0.12\n")), "Gi1/0/3,connected,1,Desk 4|Gi1/0/4,disabled,10,|XGE1/0/49,notconnect,trunk,Core", "comware table");
            Eq(Show(Dell10Brand.ParseStates("Eth 1/1/1                       up       10G      full     A    1    -\nEth 1/1/2       To core         down     0        auto     T    1    10,20\n")), "Et1/1/1,connected,1,|Et1/1/2,notconnect,trunk,To core", "dell table");

            ConfigFile f = ConfigFile.Parse("! VLAN:\nvlan 1 admin-state enable\nvlan 101-103 admin-state enable\nvlan 101 name \"Wifi guests\"\nvlan 101 members port 1/1/10-11 untagged\nvlan 102 members port 1/1/10 tagged\nvlan 102 members linkagg 1 tagged\ninterfaces port 1/1/10 admin-state disable\n");
            Ok(f.Vlans.Count == 3 && f.Vlans[101] == "Wifi guests", "alcatel vlans");
            PortFacts x = PortFacts.Of(f.Ports["1/1/10"], null, Brand.Ale8, f.Vlans);
            Eq(x.Mode + " " + x.Vlan + " " + x.Untagged, "trunk 102 101", "alcatel tagged port");
            f = ConfigFile.Parse("vlan 10 enable name \"Data\"\nvlan 10 port default 1/25\nvlan 20 enable name \"VLAN 20\"\nvlan 20 802.1q 1/25 \"TAG PORT 1/25 VLAN 20\"\ninterfaces 1/25 alias \"Up\"\n");
            x = PortFacts.Of(f.Ports["1/25"], null, Brand.Ale6, f.Vlans);
            Eq(x.Mode + " " + x.Vlan + " " + x.Untagged + " " + x.Description + " " + f.Vlans[10], "trunk 20 10 Up Data", "alcatel 6 configuration");
            f = ConfigFile.Parse("create vlan \"vlan12\"\nconfigure vlan vlan12 tag 12\nconfigure vlan vlan12 add ports 1, 3-5 tagged\nconfigure vlan Default add ports 1-2 untagged\ndisable port 3\n");
            Eq(f.Vlans[12] + " / " + Port(f, "1") + " / " + Port(f, "3"), "vlan12 / configure vlan vlan12 add ports 1 tagged|configure vlan Default add ports 1 untagged / configure vlan vlan12 add ports 3 tagged|disable port 3", "extreme configuration");
            f = ConfigFile.Parse("; JL322A Configuration Editor; Created on release #WC.16.10.0012\ninterface 1/A1\n   name \"CORE\"\n   exit\nvlan 1\n   name \"DEFAULT_VLAN\"\n   no untagged 1/48\n   untagged 1/1-1/47,1/A1-1/A4\n   exit\nvlan 20\n   name \"Voix IP\"\n   tagged 1/47-1/48\n   exit\n");
            Eq(Port(f, "1/A1") + " / " + Port(f, "1/47") + " / " + Port(f, "1/48") + " / " + f.Vlans[20], "name \"CORE\"|untagged vlan 1 / untagged vlan 1|tagged vlan 20 / tagged vlan 20 / Voix IP", "aruba 2930 configuration");
            f = ConfigFile.Parse("interface vlan10\n description Data\n no shutdown\n!\ninterface Vlan30\n description Cisco\n!\ninterface ethernet1/1/2\n switchport trunk allowed vlan 10,11\n!\n");
            Ok(f.Vlans.Count == 1 && f.Vlans[10] == "Data" && f.Ports["Et1/1/2"].Count == 1, "dell configuration");
            Eq(PortFacts.Of(new List<string> { "port link-type trunk", "undo port trunk permit vlan 1", "port trunk permit vlan 2 6 to 8" }, null, Brand.Comware, null).Vlan, "2,6-8", "comware trunk");
            Ok(Brand.FromVersion("Image stamp:    /ws/swbuildm\n                WC.16.10.0012") == Brand.Procurve && Brand.FromVersion("Dell EMC Networking OS10 Enterprise") == Brand.Dell10 && Brand.FromVersion("Cisco IOS XE Software") == Brand.Cisco, "brands from the version");
            Eq(Catalog.ModelIn("cisco WS-C2960X-24PS-L (APM86XXX) processor with 524288K bytes", Brand.Cisco) + " " + Catalog.ModelIn("  Description:  Alcatel-Lucent Enterprise OS6360-PH24 8.9.73.R03 GA,", Brand.Ale8), "WS-C2960X-24PS-L OS6360-PH24", "model from the version");

            foreach (Brand b in Brand.All)
            {
                Template t = new Template { Body = b.Starter };
                Ok(b.Understands(t.Target), b.Name + " commands are recognised");
                Ok(Cisco.Variables(b.Starter).Count == 2, b.Name + " starter values");
            }
            Ok(new Template { Body = "description {{x}}\nshutdown" }.Target == null, "simple commands fit any brand");
            Host cisco = new Host { Kind = "demo", DemoModel = "C9300-48P" }, omni = new Host { Kind = "demo", DemoModel = "OS6360-PH48" }, dell = new Host { Kind = "demo", DemoModel = "S4148T-ON" }, fresh = new Host { Kind = "ssh" };
            Template plain = new Template { Body = Brand.Cisco.Starter };
            Ok(plain.WrongFor(cisco) == null && plain.WrongFor(omni) != null && plain.WrongFor(dell) == null && plain.WrongFor(fresh) == null, "automatic brand check");
            plain.Brand = "any";
            Ok(plain.WrongFor(omni) == null, "any brand never warns");
            plain.Brand = "cisco";
            plain.Model = "WS-C2960X-24PS-L";
            Template copy = plain.Clone();
            Ok(copy.Brand == "cisco" && copy.Model == plain.Model && copy.WrongFor(cisco) != null && copy.WrongFor(dell) != null && copy.WrongFor(new Host { Kind = "demo", DemoModel = copy.Model }) == null, "chosen model is kept and checked");
            Template older = Template.FromJson(Json.ParseObj("{\"name\":\"Old\",\"body\":\"switchport mode access\"}"));
            Ok(older.Brand == "" && older.Target == Brand.Cisco, "older templates still open");
            HashSet<string> ids = new HashSet<string>();
            foreach (SwitchModel m in Catalog.Models) Ok(ids.Add(m.Id) && DemoSwitch.Factory(m.Id).Find(m.Uplink.Length > 0 ? m.Uplink : "Gi1/0/1") != null, m.Id + " can be created");
        }

        private static Template Lines(string name, params string[] lines) { return new Template { Name = name, Body = string.Join("\n", lines) }; }

        private static void TryBrand(SwitchModel m, bool buttons)
        {
            Brand b = m.Brand;
            Session s = DemoSession(m.Id);
            List<string> expected = Ports.Sorted(DemoSwitch.Factory(m.Id).Ifs.ConvertAll(delegate(DemoIf i) { return i.Name; }));
            List<PortStatus> status = Deployer.Detect(s);
            Ok(s.Brand == b, m.Id + " brand recognised");
            Eq(string.Join(" ", Ports.Sorted(status.ConvertAll(delegate(PortStatus p) { return p.Port; })).ToArray()), string.Join(" ", expected.ToArray()), m.Id + " ports");
            PortStatus up = status.Find(delegate(PortStatus p) { return p.Port == m.Uplink; });
            Ok(up.Status == "connected" && up.Vlan == "trunk" && up.Name == "Uplink-Core", m.Id + " uplink is read");
            s.EnsureEnable();

            const string junos = "set unit 0 family ethernet-switching ";
            bool listed = b is TagBrand || b == Brand.Dell10;
            string all = listed ? "2,10,20,30,999" : "1-4094", several = listed ? "10,20,999" : "10,20-22";
            Template wifi, office, wrong;
            string rename;
            if (b == Brand.Arista)
            {
                wifi = Lines("Wifi", "description Wifi hall", "switchport mode trunk", "switchport trunk allowed vlan 2,10", "no shutdown");
                office = Lines("Office", "description {{port}}", "switchport mode access", "switchport access vlan 10", "spanning-tree portfast", "no shutdown");
                wrong = Lines("Wrong", "port link-type access");
                rename = "configure terminal\nhostname RENAMED\nvlan 777\nname Lab\nexit\ninterface " + expected[2] + "\ndescription Changed\nend";
            }
            else if (b == Brand.Aruba)
            {
                wifi = Lines("Wifi", "description Wifi hall", "vlan trunk native 1", "vlan trunk allowed 2,10", "no shutdown");
                office = Lines("Office", "description {{port}}", "vlan access 10", "spanning-tree port-type admin-edge", "no shutdown");
                wrong = Lines("Wrong", "switchport mode access");
                rename = "configure terminal\nhostname RENAMED\nvlan 777\nname Lab\nexit\ninterface 1/1/3\ndescription Changed\nend";
            }
            else if (b == Brand.Huawei)
            {
                wifi = Lines("Wifi", "description Wifi hall", "port link-type trunk", "port trunk allow-pass vlan 2 10", "undo shutdown");
                office = Lines("Office", "description {{port}}", "port link-type access", "port default vlan 10", "stp edged-port enable", "undo shutdown");
                wrong = Lines("Wrong", "switchport mode access");
                rename = "system-view\nsysname RENAMED\nvlan 777\nname Lab\nquit\ninterface GigabitEthernet0/0/3\ndescription Changed\nreturn";
            }
            else if (b == Brand.Ale8)
            {
                wifi = Lines("Wifi", "interfaces port {{port}} alias \"Wifi hall\"", "vlan 2 members port {{port}} tagged", "vlan 10 members port {{port}} tagged", "interfaces port {{port}} admin-state enable");
                office = Lines("Office", "interfaces port {{port}} alias \"{{port}}\"", "vlan 10 members port {{port}} untagged", "interfaces port {{port}} admin-state enable");
                wrong = Lines("Wrong", "switchport mode access");
                rename = "session prompt default \"RENAMED->\"\nvlan 777 name \"Lab\"\ninterfaces port 1/1/3 alias \"Changed\"";
            }
            else if (b == Brand.Ale6)
            {
                wifi = Lines("Wifi", "interfaces {{port}} alias \"Wifi hall\"", "vlan 2 802.1q {{port}}", "vlan 10 802.1q {{port}}", "interfaces {{port}} admin up");
                office = Lines("Office", "interfaces {{port}} alias \"{{port}}\"", "vlan 10 port default {{port}}", "interfaces {{port}} admin up");
                wrong = Lines("Wrong", "interfaces port {{port}} admin-state enable");
                rename = "session prompt default \"RENAMED->\"\nvlan 777 enable name \"Lab\"\ninterfaces 1/3 alias \"Changed\"";
            }
            else if (b == Brand.Exos)
            {
                wifi = Lines("Wifi", "configure ports {{port}} description-string \"Wifi hall\"", "configure vlan 2 add ports {{port}} tagged", "configure vlan OFFICE add ports {{port}} tagged", "enable ports {{port}}");
                office = Lines("Office", "configure ports {{port}} description-string \"{{port}}\"", "configure vlan 10 add ports {{port}} untagged", "enable ports {{port}}");
                wrong = Lines("Wrong", "switchport mode access");
                rename = "configure snmp sysname \"RENAMED\"\ncreate vlan \"Lab\" tag 777\nconfigure ports " + expected[2] + " description-string \"Changed\"";
            }
            else if (b == Brand.Procurve)
            {
                wifi = Lines("Wifi", "name \"Wifi hall\"", "tagged vlan 2,10", "enable");
                office = Lines("Office", "name \"{{port}}\"", "untagged vlan 10", "enable");
                wrong = Lines("Wrong", "switchport mode access");
                rename = "configure terminal\nhostname \"RENAMED\"\nvlan 777\nname \"Lab\"\nexit\ninterface " + expected[2] + "\nname \"Changed\"\nend";
            }
            else if (b == Brand.Comware)
            {
                wifi = Lines("Wifi", "description Wifi hall", "port link-type trunk", "port trunk permit vlan 2 10", "undo shutdown");
                office = Lines("Office", "description {{port}}", "port link-type access", "port access vlan 10", "stp edged-port", "undo shutdown");
                wrong = Lines("Wrong", "port default vlan 10");
                rename = "system-view\nsysname RENAMED\nvlan 777\nname Lab\nquit\ninterface GigabitEthernet1/0/3\ndescription Changed\nreturn";
            }
            else if (b == Brand.Dell10)
            {
                wifi = Lines("Wifi", "description \"Wifi hall\"", "switchport mode trunk", "switchport trunk allowed vlan 2,10", "no shutdown");
                office = Lines("Office", "description {{port}}", "switchport mode access", "switchport access vlan 10", "spanning-tree port type edge", "no shutdown");
                wrong = Lines("Wrong", "vlan access 10");
                rename = "configure terminal\nhostname RENAMED\ninterface vlan 777\ndescription Lab\nexit\ninterface ethernet1/1/3\ndescription Changed\nend";
            }
            else
            {
                wifi = Lines("Wifi", "set description \"Wifi hall\"", junos + "interface-mode trunk", junos + "vlan members 2", junos + "vlan members 10", "delete disable");
                office = Lines("Office", "set description {{port}}", junos + "interface-mode access", junos + "vlan members OFFICE");
                wrong = Lines("Wrong", "switchport mode access");
                rename = "configure\nset system host-name RENAMED\nset vlans Lab vlan-id 777\nset interfaces ge-0/0/3 description Changed\ncommit and-quit";
            }
            wifi.ResetFirst = office.ResetFirst = true;

            List<string> pick = new List<string>();
            foreach (string n in expected) if (n != m.Uplink && (pick.Count < 11 || Ports.Parse(n).GroupKey != Ports.Parse(pick[pick.Count - 1]).GroupKey)) pick.Add(n);
            string running, one = pick[2];
            Deployer d, back;
            PortFacts facts;
            string after;
            if (buttons)
            {
                string clean = b.Running(s);
                d = Deploy(s, wifi, pick, "range", m, "trunk range");
                Ok(b.OpenScript.Count == 0 ? !d.Entry.Commands.Contains("interface ") && !d.Entry.Commands.Contains("{{") : d.Entry.Commands.Contains(b.OpenScript[0]), m.Id + " shows its own commands");
                facts = Read(s, pick[4]);
                Ok(facts.Mode == "trunk" && facts.Description == "Wifi hall" && ConfigFile.VlanList(facts.Vlan).Contains(10) && !ConfigFile.VlanList(facts.Vlan).Contains(30), m.Id + " trunk facts " + facts.Mode + " " + facts.Vlan + " " + facts.Description);
                back = new Deployer(s, Deployer.RollbackPlan(d.Entry, s.Host));
                back.Run();
                Eq(back.Entry.Overall, "ok", m.Id + " port roll back " + back.Entry.Summary + Why(back));
                after = b.Running(s);
                Ok(after == clean, m.Id + " ports are back" + Difference(clean, after));

                Try(s, m, "vlan", "20", one);
                facts = Read(s, one);
                Ok(facts.Mode == "access" && facts.Vlan == "20", m.Id + " vlan button " + facts.Mode + " " + facts.Vlan);
                Try(s, m, "trunk", "", one);
                facts = Read(s, one);
                Ok(facts.Mode == "trunk" && Members(facts) == Joined(all), m.Id + " trunk button " + facts.Mode + " " + facts.Vlan);
                Try(s, m, "allowed", several, one);
                facts = Read(s, one);
                Eq(Members(facts), Joined(several), m.Id + " allowed vlans");
                Try(s, m, "allowed", "10,30", one);
                Eq(Joined(Read(s, one).Vlan), "10 30", m.Id + " other allowed vlans");
                if (b is TagBrand) Eq(Read(s, one).Untagged, "20", m.Id + " untagged vlan is kept");
                Try(s, m, "allowed", "all", one);
                Eq(Members(Read(s, one)), Joined(all), m.Id + " all vlans");
                Try(s, m, "access", "", one);
                Eq(Read(s, one).Mode, "access", m.Id + " access button");
                Try(s, m, "vlan", "30", one);
                Eq(Read(s, one).Vlan, "30", m.Id + " vlan after a trunk");
                Try(s, m, "desc", "Front desk 2", one);
                Eq(Read(s, one).Description, "Front desk 2", m.Id + " description button");
                Try(s, m, "desc", "", one);
                Eq(Read(s, one).Description, "", m.Id + " description removed");
                Try(s, m, "off", "", one);
                Eq(State(s, one), "disabled", m.Id + " port off");
                Try(s, m, "on", "", one);
                Ok(State(s, one) != "disabled", m.Id + " port on");
                Try(s, m, "restart", "", one);
                Ok(State(s, one) != "disabled", m.Id + " port restarted");
                s.Dispose();
                return;
            }

            Deploy(s, office, pick, "single", m, "access one by one");
            facts = Read(s, pick[1]);
            Ok(facts.Mode == "access" && facts.Vlan == "10" && facts.Description == pick[1], m.Id + " access facts " + facts.Mode + " " + facts.Vlan + " " + facts.Description);
            ConfigFile kept = Deployer.Read(s, out running);
            ConfigFile saved = ConfigFile.Parse(kept.Write(null)), full = ConfigFile.Parse(kept.Write(running));
            Ok(saved.Ports.Count == expected.Count && saved.Vlans.Count == 5 && full.Vlans.Count == 5, m.Id + " backup files " + saved.Ports.Count + " ports, " + saved.Vlans.Count + " and " + full.Vlans.Count + " vlans");
            string before;
            Try(s, m, "vlan", "20", pick[2], pick[5], pick[6], pick[7], pick[8]);
            Eq(Read(s, pick[8]).Vlan, "20", m.Id + " several ports at once");

            ConfigDiff diff = saved.Against(Deployer.Read(s, out running));
            Ok(diff.Changed.Count == 5 && diff.Missing.Count == 0, m.Id + " differences with the backup " + diff.Changed.Count + " " + diff.Missing.Count);
            diff.Vlans[60] = "GUESTS";
            DeployPlan import = saved.Plan(s.Host, diff.Changed, diff.Vlans);
            d = new Deployer(s, import);
            d.Run();
            Ok(d.Entry.Overall == "ok" && d.Entry.VlanErrors.Count == 0, m.Id + " import " + d.Entry.Summary + string.Join(" ", d.Entry.VlanErrors.ToArray()) + Why(d));
            kept = Deployer.Read(s, out running);
            Ok(kept.Vlans.ContainsKey(60) && kept.Vlans[60] == "GUESTS" && saved.Against(kept).Changed.Count == 0, m.Id + " import is on the switch");

            before = b.Running(s);
            DeployPlan bad = DeployPlan.FromTemplate(s.Host, wrong, null, pick.GetRange(0, 2), "range");
            bad.Backup = bad.Verify = true;
            d = new Deployer(s, bad);
            d.Run();
            Ok(d.Entry.Overall != "ok" && d.Entry.Results[0].Message.Length > 0, m.Id + " a command from another brand is reported: " + d.Entry.Results[0].Message);
            Ok(s.AtPrompt && !b.InConfig(s.CursorLine) && b.Running(s) == before, m.Id + " nothing changed and the console is ready");
            if (b == Brand.Juniper)
            {
                bad = DeployPlan.FromTemplate(s.Host, Lines("Refused", "set description Oops", junos + "vlan members NOWHERE"), null, pick.GetRange(0, 2), "range");
                d = new Deployer(s, bad);
                d.Run();
                Ok(d.Entry.Overall != "ok" && d.Entry.Summary.Contains("NOWHERE"), m.Id + " a refused commit is explained: " + d.Entry.Summary);
                Ok(s.AtPrompt && !b.InConfig(s.CursorLine) && b.Running(s) == before, m.Id + " a refused commit changes nothing");
                s.Run("configure", 5000);
                s.Run("set system host-name HALF", 5000);
                string told = null;
                try { Deployer.Detect(s); } catch (Exception ex) { told = ex.Message; }
                Eq(told, L.T("leaveConfig"), m.Id + " unfinished work in the console is not lost");
                s.Run("rollback 0", 5000);
                s.Run("exit", 5000);
            }
            else if (b.OpenScript.Count > 0)
            {
                s.Run(b.OpenScript[0], 5000);
                Ok(Deployer.Detect(s).Count == expected.Count, m.Id + " leaves configuration mode by itself");
            }

            Template whole = new Template { Name = "Whole", ForSwitch = true, Body = rename };
            DeployPlan plan = DeployPlan.FromTemplate(s.Host, whole, null, new List<string>(), "single");
            plan.Backup = plan.WriteMemory = true;
            d = new Deployer(s, plan);
            d.Run();
            Ok(s.Hostname == "RENAMED" && d.Entry.WroteMemory && d.Entry.Results.TrueForAll(delegate(PortResult r) { return r.Status == "ok"; }), m.Id + " switch template " + d.Entry.Summary + Why(d));
            Eq(d.Entry.CanGoBack, b.CopiesWhole, m.Id + " says if the switch can go back");
            if (b.CopiesWhole)
            {
                back = new Deployer(s, Deployer.RollbackPlan(d.Entry, s.Host));
                back.Run();
                Eq(back.Entry.Overall, "ok", m.Id + " switch roll back " + back.Entry.Summary + Why(back));
                after = b.Running(s);
                Ok(after == before, m.Id + " switch is back" + Difference(before, after));
            }
            s.Dispose();
        }

        private static string Members(PortFacts f)
        {
            if (f.Vlan == "all") return Joined("1-4094");
            List<int> l = ConfigFile.VlanList(f.Vlan + (f.Untagged.Length > 0 ? "," + f.Untagged : ""));
            l.Sort();
            return string.Join(" ", l.ConvertAll(delegate(int v) { return v.ToString(); }).ToArray());
        }

        private static string Joined(string vlans) { return string.Join(" ", ConfigFile.VlanList(vlans).ConvertAll(delegate(int v) { return v.ToString(); }).ToArray()); }

        private static string Why(Deployer d)
        {
            foreach (PortResult r in d.Entry.Results) if (r.Status != "ok") return " [" + r.Port + " " + r.Status + " " + r.Message + "]";
            return "";
        }

        private static PortFacts Read(Session s, string port)
        {
            string running;
            ConfigFile f = Deployer.Read(s, out running);
            return PortFacts.Of(f.Ports[port], null, s.Brand, f.Vlans);
        }

        private static string State(Session s, string port)
        {
            return Deployer.Detect(s).Find(delegate(PortStatus p) { return p.Port == port; }).Status;
        }

        private static void Try(Session s, SwitchModel m, string what, string value, params string[] ports)
        {
            DeployPlan plan = DeployPlan.ForAction(s.Host, what, ports);
            foreach (string p in plan.Ports) plan.Lines[p] = s.Brand.Action(what, value, Read(s, p));
            plan.Verify = what != "restart";
            plan.WriteMemory = what != "restart";
            Deployer d = new Deployer(s, plan);
            d.Run();
            Eq(d.Entry.Overall, "ok", m.Id + " " + what + " " + value + " " + d.Entry.Summary + Why(d));
        }
    }
}

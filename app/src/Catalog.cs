using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Switchsmith
{
    internal sealed class SwitchModel
    {
        public string Id = "", Name = "", Covers = "", Software = "", Version = "", Hostname = "", Flash = "flash:", Uplink = "";
        public string[] Layout = new string[0];
        public int Members = 1, First = 1;
        public bool NeedsEncapsulation, ConsoleOnly;
        public Brand Brand = Brand.Cisco;

        public string Title
        {
            get { return L.Lang == "fr" ? Name.Replace(" stack of ", ", stack de ").Replace(" chassis", ", châssis").Replace(" pair", ", paire") : Name; }
        }

        public string Family { get { return Regex.Replace(Name, @" (stack of \d+|pair|chassis|multigigabit)$", ""); } }

        public bool OldTable { get { return Id.StartsWith("WS-") && !Id.StartsWith("WS-C3850"); } }
    }

    internal static class Catalog
    {
        public static readonly List<SwitchModel> Models = new List<SwitchModel>
        {
            new SwitchModel { Id = "C9300-48P", Name = "Catalyst 9300", Covers = "9200, 9300, 9300L", Software = "IOS XE" },
            new SwitchModel { Id = "C9300-48UXM", Name = "Catalyst 9300 multigigabit", Covers = "9300UXM, 9300UN, 9300X", Software = "IOS XE", Version = "17.9.4a", Hostname = "SW-MGIG-01",
                Layout = new[] { "Tw1/0/1-36", "Te1/0/37-48", "Te1/1/1-8", "Fo1/1/1-2", "Twe1/1/1-2", "Ap1/0/1" }, Uplink = "Te1/1/1" },
            new SwitchModel { Id = "C9200L-48P-4X", Name = "Catalyst 9200L", Covers = "9200L", Software = "IOS XE" },
            new SwitchModel { Id = "C9200L-48P-4X-STACK", Name = "Catalyst 9200L stack of 2", Covers = "9200, 9200L, 9300", Software = "IOS XE", Members = 2 },
            new SwitchModel { Id = "C9407R", Name = "Catalyst 9400 chassis", Covers = "9404R, 9407R, 9410R", Software = "IOS XE", Version = "17.9.4a", Hostname = "SW-CHASSIS-01", Flash = "bootflash:",
                Layout = new[] { "Gi1/0/1-48", "Gi2/0/1-48", "Te3/0/1-8", "Fo3/0/9-10" }, Uplink = "Te3/0/1" },
            new SwitchModel { Id = "C9500-48Y4C-STACK", Name = "Catalyst 9500 pair", Covers = "9500, 9600", Software = "IOS XE", Version = "16.12.4", Hostname = "SW-CORE-VSL", Members = 2,
                Layout = new[] { "Twe{0}/0/1-48", "Hu{0}/0/49-52" }, Uplink = "Hu1/0/49" },
            new SwitchModel { Id = "WS-C3850-48U-STACK", Name = "Catalyst 3850 stack of 4", Covers = "3650, 3850", Software = "IOS XE 3", Version = "03.06.05E", Hostname = "SW-3850", Members = 4,
                Layout = new[] { "Gi{0}/0/1-48", "Gi{0}/1/1-4", "Te{0}/1/1-4" }, Uplink = "Te1/1/1" },
            new SwitchModel { Id = "WS-C2960X-24PS-L", Name = "Catalyst 2960X", Covers = "2960S, 2960X, 2960XR, 1000", Software = "IOS 15" },
            new SwitchModel { Id = "WS-C2960-24TT-L", Name = "Catalyst 2960", Covers = "2960, 2960 Plus, 2960C, 2960L", Software = "IOS 12.2", Version = "12.2(55)SE12", Hostname = "SW-2960",
                Layout = new[] { "Fa0/1-24", "Gi0/1-2" }, Uplink = "Gi0/1" },
            new SwitchModel { Id = "WS-C3560-24PS-S", Name = "Catalyst 3560", Covers = "3560, 3560G, 3560X", Software = "IOS 12.2", Version = "12.2(55)SE12", Hostname = "SW-3560", NeedsEncapsulation = true,
                Layout = new[] { "Fa0/1-24", "Gi0/1-2" }, Uplink = "Gi0/1" },
            new SwitchModel { Id = "WS-C3750-48PS-S-STACK", Name = "Catalyst 3750 stack of 2", Covers = "3750, 3750G, 3750X", Software = "IOS 12.2", Version = "12.2(55)SE12", Hostname = "SW-3750", NeedsEncapsulation = true, Members = 2,
                Layout = new[] { "Fa{0}/0/1-48", "Gi{0}/0/1-4" }, Uplink = "Gi1/0/1" },
            new SwitchModel { Id = "WS-C4948E", Name = "Catalyst 4948E", Covers = "4500, 4900", Software = "IOS 12.2", Version = "12.2(54)SG1", Hostname = "SW-4948", NeedsEncapsulation = true, Flash = "bootflash:",
                Layout = new[] { "Gi1/1-48", "Te1/49-52" }, Uplink = "Te1/49" },
            new SwitchModel { Id = "WS-C6509-E", Name = "Catalyst 6509-E chassis", Covers = "6500, 6800", Software = "IOS 15", Version = "15.1(2)SY11", Hostname = "SW-6509", NeedsEncapsulation = true, Flash = "sup-bootdisk:",
                Layout = new[] { "Gi1/1-48", "Gi2/1-48", "Te5/4-5" }, Uplink = "Te5/4" },
            new SwitchModel { Id = "N9K-C93180YC-EX", Name = "Nexus 9000", Covers = "Nexus", Software = "NX-OS", Version = "9.3(8)", Hostname = "NX-LEAF-01", Flash = "bootflash:", ConsoleOnly = true,
                Layout = new[] { "Et1/1-54" }, Uplink = "Et1/49" },
            new SwitchModel { Id = "C1300-24T-4G", Name = "Catalyst 1300", Covers = "1200, 1300, CBS, SG", Software = "Small Business", Version = "4.1.3.36", Hostname = "SW-1300", ConsoleOnly = true,
                Layout = new[] { "Gi1/0/1-28" }, Uplink = "Gi1/0/25" },
            new SwitchModel { Id = "OS6360-PH48", Name = "OmniSwitch 6360", Covers = "6360, 6465, 6560, 6570", Software = "AOS 8", Version = "8.9.73.R03", Hostname = "SW-OMNI-01", Brand = Brand.Ale8,
                Layout = new[] { "1/1/1-52" }, Uplink = "1/1/49" },
            new SwitchModel { Id = "OS6860E-48-STACK", Name = "OmniSwitch 6860 stack of 2", Covers = "6860, 6860E, 6870, 6900, 9900", Software = "AOS 8", Version = "8.9.73.R03", Hostname = "SW-OMNI-CORE", Brand = Brand.Ale8, Members = 2,
                Layout = new[] { "{0}/1/1-52" }, Uplink = "1/1/49" },
            new SwitchModel { Id = "OS6350-24", Name = "OmniSwitch 6350", Covers = "6250, 6350", Software = "AOS 6", Version = "6.7.2.191.R04", Hostname = "SW-OMNI-6350", Brand = Brand.Ale6,
                Layout = new[] { "1/1-28" }, Uplink = "1/25" },
            new SwitchModel { Id = "OS6450-P48-STACK", Name = "OmniSwitch 6450 stack of 2", Covers = "6400, 6450, 6850E", Software = "AOS 6", Version = "6.7.2.191.R04", Hostname = "SW-OMNI-6450", Brand = Brand.Ale6, Members = 2,
                Layout = new[] { "{0}/1-50" }, Uplink = "1/49" },
            new SwitchModel { Id = "6200F-48G", Name = "Aruba CX 6200", Covers = "6000, 6100, 6200", Software = "AOS-CX", Version = "ML.10.13.1000", Hostname = "SW-CX-6200", Brand = Brand.Aruba,
                Layout = new[] { "1/1/1-52" }, Uplink = "1/1/49" },
            new SwitchModel { Id = "6300M-48G-STACK", Name = "Aruba CX 6300 stack of 2", Covers = "6300, 6400, 8320, 8325, 8360", Software = "AOS-CX", Version = "FL.10.13.1000", Hostname = "SW-ARUBA-01", Brand = Brand.Aruba, Members = 2,
                Layout = new[] { "{0}/1/1-52" }, Uplink = "1/1/49" },
            new SwitchModel { Id = "2530-48G", Name = "Aruba 2530", Covers = "2510, 2530, 2540, 2610, 2620", Software = "AOS-S", Version = "YA.16.11.0015", Hostname = "SW-2530", Brand = Brand.Procurve,
                Layout = new[] { "1-52" }, Uplink = "49" },
            new SwitchModel { Id = "2930M-48G-STACK", Name = "Aruba 2930M stack of 2", Covers = "2920, 2930F, 2930M, 3800, 3810M", Software = "AOS-S", Version = "WC.16.11.0015", Hostname = "SW-2930", Brand = Brand.Procurve, Members = 2,
                Layout = new[] { "{0}/1-48", "{0}/A1-4" }, Uplink = "1/A1" },
            new SwitchModel { Id = "5406R", Name = "Aruba 5406R chassis", Covers = "5406R, 5412R", Software = "AOS-S", Version = "KB.16.11.0015", Hostname = "SW-5406", Brand = Brand.Procurve,
                Layout = new[] { "A1-24", "B1-24", "F1-8" }, Uplink = "F1" },
            new SwitchModel { Id = "5130-48G-4SFP+", Name = "HPE 5130", Covers = "5120, 5130, 5140, 5500, 5510", Software = "Comware 7", Version = "3208P16", Hostname = "SW-HPE-01", Brand = Brand.Comware,
                Layout = new[] { "Gi1/0/1-48", "XGE1/0/49-52" }, Uplink = "XGE1/0/49" },
            new SwitchModel { Id = "5130-48G-4SFP+-STACK", Name = "HPE 5130 stack of 2", Covers = "5130, 5510, 5900, 5940", Software = "Comware 7", Version = "3208P16", Hostname = "SW-HPE-IRF", Brand = Brand.Comware, Members = 2,
                Layout = new[] { "Gi{0}/0/1-48", "XGE{0}/0/49-52" }, Uplink = "XGE1/0/49" },
            new SwitchModel { Id = "S5735-L48T4X-A", Name = "Huawei S5735", Covers = "S5700, S5720, S5735, S6720, S6730", Software = "VRP 5", Version = "V200R021C00SPC100", Hostname = "SW-HUAWEI-01", Brand = Brand.Huawei,
                Layout = new[] { "Gi0/0/1-48", "XG0/0/1-4" }, Uplink = "XG0/0/1" },
            new SwitchModel { Id = "S5735-S48T4X-STACK", Name = "Huawei S5735 stack of 2", Covers = "S5720, S5731, S5735, S6720, S6730", Software = "VRP 5", Version = "V200R021C00SPC100", Hostname = "SW-HUAWEI-STK", Brand = Brand.Huawei, First = 0, Members = 2,
                Layout = new[] { "Gi{0}/0/1-48", "XG{0}/0/1-4" }, Uplink = "XG0/0/1" },
            new SwitchModel { Id = "EX3400-48T", Name = "Juniper EX3400", Covers = "EX2300, EX3400, EX4100, EX4300, EX4400", Software = "Junos", Version = "21.4R3.15", Hostname = "SW-JUNIPER-01", Brand = Brand.Juniper,
                Layout = new[] { "ge-0/0/0-47", "xe-0/2/0-3" }, Uplink = "xe-0/2/0" },
            new SwitchModel { Id = "EX4300-48T-STACK", Name = "Juniper EX4300 stack of 2", Covers = "EX3400, EX4100, EX4300, EX4400", Software = "Junos", Version = "21.4R3.15", Hostname = "SW-JUNIPER-VC", Brand = Brand.Juniper, First = 0, Members = 2,
                Layout = new[] { "ge-{0}/0/0-47", "xe-{0}/2/0-3" }, Uplink = "xe-0/2/0" },
            new SwitchModel { Id = "X440-G2-48t", Name = "Extreme X440-G2", Covers = "X435, X440-G2, X450-G2, X460-G2", Software = "EXOS", Version = "31.7.1.4", Hostname = "SW-EXTREME-01", Brand = Brand.Exos,
                Layout = new[] { "1-52" }, Uplink = "49" },
            new SwitchModel { Id = "X465-48T-STACK", Name = "Extreme X465 stack of 2", Covers = "X460-G2, X465, X590, X620, X690", Software = "EXOS", Version = "31.7.1.4", Hostname = "SW-EXTREME-STK", Brand = Brand.Exos, Members = 2,
                Layout = new[] { "{0}:1-52" }, Uplink = "1:49" },
            new SwitchModel { Id = "S4148T-ON", Name = "Dell S4148T", Covers = "S4100, S4148, S5200, Z9264", Software = "OS10", Version = "10.5.2.3", Hostname = "SW-DELL-01", Brand = Brand.Dell10,
                Layout = new[] { "Et1/1/1-54" }, Uplink = "Et1/1/49" },
            new SwitchModel { Id = "CCS-720XP-48Y6", Name = "Arista 720XP", Covers = "710, 720, 750, 7050", Software = "EOS", Version = "4.29.2F", Hostname = "SW-ARISTA-01", Brand = Brand.Arista,
                Layout = new[] { "Et1-54" }, Uplink = "Et49" },
            new SwitchModel { Id = "CCS-755", Name = "Arista 750 chassis", Covers = "750, 7300, 7500", Software = "EOS", Version = "4.29.2F", Hostname = "SW-ARISTA-CH", Brand = Brand.Arista,
                Layout = new[] { "Et1/1-4", "Et3/1-48", "Et4/1-48" }, Uplink = "Et1/1" },
        };

        public static bool Matches(SwitchModel m, string model)
        {
            foreach (string c in m.Covers.Split(','))
                if (Regex.IsMatch(model, @"(?<![0-9])" + Regex.Escape(c.Trim()) + @"(?!\d)", RegexOptions.IgnoreCase)) return true;
            return false;
        }

        public static string ModelIn(string version, Brand brand)
        {
            string only = brand == Brand.Cisco ? @"(?im)^\s*(?:cisco|model number\s*:)\s+([A-Z0-9][A-Z0-9\-]*\d[A-Z0-9\-]*)" : @"(?i)(?<=^|\s)([A-Z0-9][A-Z0-9+\-]*\d{3}[A-Z0-9+\-]*)(?=\s|$)";
            foreach (Match found in Regex.Matches(version ?? "", only))
                if (Models.Exists(delegate(SwitchModel m) { return m.Brand == brand && Matches(m, found.Groups[1].Value); })) return found.Groups[1].Value;
            return "";
        }

        public static List<SwitchModel> Families(Brand brand)
        {
            HashSet<string> seen = new HashSet<string>();
            return Models.FindAll(delegate(SwitchModel m) { return m.Brand == brand && seen.Add(m.Family); });
        }

        public static SwitchModel Find(string id)
        {
            return Models.Find(delegate(SwitchModel m) { return m.Id == id; });
        }
    }
}

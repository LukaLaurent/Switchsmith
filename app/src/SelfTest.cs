using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Switchsmith
{
    internal static partial class SelfTest
    {
        private static int failed, passed;

        private static void Ok(bool cond, string name)
        {
            if (cond) Interlocked.Increment(ref passed);
            else { Interlocked.Increment(ref failed); Console.WriteLine("FAIL " + name); }
        }

        private static void Eq(object a, object b, string name)
        {
            bool same = Equals(a, b) || (a != null && b != null && a.ToString() == b.ToString());
            if (!same) Console.WriteLine("     expected [" + b + "] got [" + a + "]");
            Ok(same, name);
        }

        public static int SshTest(int port)
        {
            string home = Path.Combine(Path.GetTempPath(), "switchsmith-sshtest-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Program.Root = home;
            Store.Settings = new Settings();
            Store.Settings.SessionLogs = true;
            L.Lang = "en";
            try
            {
                Host h = new Host();
                h.Name = "ssh-lab";
                h.Kind = "ssh";
                h.Address = "127.0.0.1";
                h.Port = port;
                h.Username = "admin";
                h.Password = Secret.Protect("lab123");
                h.Enable = Secret.Protect("cisco");
                h.Legacy = true;
                Console.WriteLine("args: " + Ssh.Arguments(h));
                h.Legacy = false;
                int prompts = 0;
                Session s = new Session(h, 120, 30);
                s.HostKeyPrompt += delegate(string fp) { prompts++; Console.WriteLine("host key prompt: " + fp); s.AnswerHostKey(true); };
                s.Notice += delegate(string n) { Console.WriteLine("notice: " + n); };
                DateTime t0 = DateTime.Now;
                s.Start(s.NewTicket());
                try { s.WaitReady(60000); }
                catch
                {
                    Console.WriteLine("SCREEN [" + s.Term.Text(s.Term.FirstAbs, s.Term.EndAbs).TrimEnd() + "]");
                    Console.WriteLine("cursor line [" + s.CursorLine + "] col " + s.Term.CursorCol + " state " + s.State + " open " + s.IsOpen);
                    throw;
                }
                Console.WriteLine("ready in " + (int)(DateTime.Now - t0).TotalMilliseconds + " ms, prompt [" + s.CursorLine + "]");
                Ok(prompts == 1, "ssh host key asked once");
                Ok(s.CursorLine.EndsWith("#"), "ssh auto enable");
                List<PortStatus> found = Deployer.Detect(s);
                Eq(found.Count, 56, "ssh detect");
                foreach (PortStatus p in found) h.Ports.Add(new PortInfo(p.Port, p.Name));
                Template t = new Template();
                t.Name = "Office";
                t.Body = "description {{d}}\nswitchport mode access\nswitchport access vlan 10\nno shutdown";
                Dictionary<string, string> v = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                v["d"] = "Desk over ssh";
                DeployPlan plan = DeployPlan.FromTemplate(h, t, v, Ports.Expand("Gi1/0/30-36, Gi1/0/40", null), "range");
                plan.Check = true; plan.Verify = true; plan.Backup = true; plan.Reset = true;
                Deployer d = new Deployer(s, plan);
                d.Run();
                Console.WriteLine("deploy: " + d.Entry.Overall + " " + d.Entry.Summary);
                foreach (PortResult r in d.Entry.Results) if (r.Status != "ok") Console.WriteLine("  " + r.Port + " " + r.Status + " " + r.Message);
                Eq(d.Entry.Overall, "ok", "ssh deploy");
                string big = s.Run("show running-config", 30000);
                Ok(big.Contains("interface GigabitEthernet1/0/30") && big.Contains("Desk over ssh"), "ssh long output");
                s.Disconnect();
                Thread.Sleep(500);
                Session s2 = new Session(h, 120, 30);
                int prompts2 = 0;
                s2.HostKeyPrompt += delegate(string fp) { prompts2++; s2.AnswerHostKey(true); };
                s2.Start(s2.NewTicket());
                s2.WaitReady(60000);
                Ok(prompts2 == 0, "ssh known host remembered");
                s2.Dispose();
                Host own = h.Clone();
                own.AutoEnable = false; own.Compression = true; own.KeepAlive = 0; own.Timeout = 30;
                own.Kex = "ecdh-sha2-nistp256"; own.Cipher = "aes256-ctr"; own.Mac = "hmac-sha2-256";
                string keyPath = Environment.GetEnvironmentVariable("SWITCHSMITH_TESTKEY") ?? "";
                if (keyPath.Length > 0) { own.KeyFile = keyPath; own.Password = ""; }
                Session s4 = new Session(own, 120, 30);
                s4.Start(s4.NewTicket());
                s4.WaitReady(40000);
                Thread.Sleep(1500);
                Ok(s4.CursorLine.EndsWith(">"), "ssh chosen algorithms, " + (keyPath.Length > 0 ? "key file, " : "") + "no enable mode [" + s4.CursorLine + "]");
                s4.Dispose();
                Host bad = h.Clone();
                bad.Password = Secret.Protect("wrong");
                Session s3 = new Session(bad, 120, 30);
                bool rejected = false;
                s3.Notice += delegate(string n) { if (n == "password-rejected") rejected = true; };
                s3.Start(s3.NewTicket());
                DateTime end = DateTime.Now.AddSeconds(25);
                while (!rejected && DateTime.Now < end) Thread.Sleep(100);
                Ok(rejected, "ssh wrong password noticed");
                Console.WriteLine("tail: " + s3.Term.Text(s3.Term.CursorAbs - 3, s3.Term.CursorAbs + 1).Replace("\n", " | "));
                s3.Dispose();
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("CRASH " + ex);
            }
            Console.WriteLine("passed " + passed + ", failed " + failed);
            return failed == 0 ? 0 : 1;
        }

        public static int Run(string only)
        {
            string home = Path.Combine(Path.GetTempPath(), "switchsmith-selftest-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Program.Root = home;
            Store.Settings = new Settings();
            Store.Settings.SessionLogs = false;
            L.Lang = "en";
            try
            {
                Dictionary<string, Action[]> groups = new Dictionary<string, Action[]>();
                groups["basics"] = new Action[] { TestPorts, TestCisco, TestBrands, TestFrenchBrands, TestMaps, TestVt, TestDemo, TestJson, TestSwitchTemplate, TestTemplates, TestFolders };
                groups["deploy"] = new Action[] { TestDeploy, TestConfig, TestPortActions, TestStack };
                groups["links"] = new Action[] { TestReconnect, TestTelnet, TestFiles, TestSwitchFile, TestConnections, TestFacts, TestInstall };
                groups["models"] = new Action[] { TestModels };
                groups["brands"] = new Action[] { TestOtherBrands };
                if (only != null && !groups.ContainsKey(only)) only = null;
                foreach (KeyValuePair<string, Action[]> g in groups)
                    if (only == null || g.Key == only) foreach (Action test in g.Value) test();
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("CRASH " + ex);
            }
            Console.WriteLine("passed " + passed + ", failed " + failed);
            try { Directory.Delete(home, true); } catch { }
            return failed == 0 ? 0 : 1;
        }

        private static void TestPorts()
        {
            List<string> err = new List<string>();
            List<string> p = Ports.Expand("Gi1/0/1-4, Te1/1/1, 6, gigabitethernet2/0/10 - 11, po1, Fa0", err);
            Eq(string.Join(" ", p.ToArray()), "Gi1/0/1 Gi1/0/2 Gi1/0/3 Gi1/0/4 Te1/1/1 Te1/1/6 Gi2/0/10 Gi2/0/11 Po1 Fa0", "expand");
            Eq(err.Count, 0, "expand errors");
            Ports.Expand("Gi1/0/9-3, Zz1, Gi1/0/1-Te1/0/4", err);
            Eq(err.Count, 3, "expand bad");
            Eq(Ports.Expand("Gi1/0/1-4, 6-7", null).Count, 6, "prefix shorthand");
            Eq(Ports.Expand("Gi1/0/1-4, 6-7", null)[5], "Gi1/0/7", "prefix shorthand name");
            Eq(Ports.Normalize("TenGigabitEthernet1/1/2"), "Te1/1/2", "normalize long");
            Eq(Ports.Normalize("g1/0/3"), "Gi1/0/3", "normalize short");
            Eq(Ports.Normalize("Twe1/1/1"), "Twe1/1/1", "twe");
            Eq(Ports.Normalize("t1/1/1"), null, "ambiguous t");
            List<string> names = new List<string>();
            foreach (int i in new[] { 1, 2, 3, 5, 7, 8, 9, 11, 13, 15, 17 }) names.Add("Gi1/0/" + i);
            List<string> cmds = Ports.RangeCommands(names);
            Eq(cmds.Count, 2, "range chunks");
            Eq(cmds[0], "Gi1/0/1 - 3 , Gi1/0/5 , Gi1/0/7 - 9 , Gi1/0/11 , Gi1/0/13", "range text");
            Eq(Ports.Compact(new[] { "Gi1/0/2", "Gi1/0/1", "Te1/1/1", "Gi1/0/3" }), "Gi1/0/1-3, Te1/1/1", "compact");
            Eq(string.Join(",", Ports.Sorted(new[] { "Te1/1/1", "Gi2/0/1", "Gi1/0/10", "Gi1/0/2" }).ToArray()), "Gi1/0/2,Gi1/0/10,Te1/1/1,Gi2/0/1", "sort");
            Ok(Ports.IsVirtual("Vl10") && Ports.IsVirtual("Vlan1") && Ports.IsVirtual("Lo0") && !Ports.IsVirtual("Gi1/0/1") && !Ports.IsVirtual("Po1"), "virtual");
        }

        private static void TestCisco()
        {
            string status = "\nPort         Name               Status       Vlan       Duplex  Speed Type\n" +
                "Gi1/0/1      AP-Hall-01         connected    trunk      a-full a-1000 10/100/1000BaseTX\n" +
                "Gi1/0/2                         notconnect   1            auto   auto 10/100/1000BaseTX\n" +
                "Gi1/0/3      Desk with spaces   err-disabled 10           auto   auto 10/100/1000BaseTX\n" +
                "Te1/1/1                         notconnect   1            full    10G Not Present\n" +
                "Vl1                             connected    routed       auto   auto\n" +
                "Po1          Uplink             connected    trunk      a-full a-10G \n";
            List<PortStatus> l = Cisco.ParseStatus(status);
            Eq(l.Count, 5, "status count");
            Eq(l[0].Name, "AP-Hall-01", "status desc");
            Eq(l[0].Vlan, "trunk", "status vlan");
            Eq(l[2].Name, "Desk with spaces", "status spaces");
            Eq(l[2].Status, "err-disabled", "status err");
            Eq(l[4].Port, "Po1", "status po");
            Ok(Cisco.IsPrompt("SW-CORE-01#") && Cisco.IsPrompt("sw1(config-if-range)#") && Cisco.IsPrompt("Switch>") && !Cisco.IsPrompt("Password:"), "prompt");
            Eq(Cisco.Mode("sw1(config-if)#"), "config-if", "mode");
            Ok(Cisco.IsError("% Invalid input detected at '^' marker."), "error");
            List<string> vars = Cisco.Variables("description {{description}}\nswitchport access vlan {{ vlan }}\ndescription {{port}} {{vlan}}");
            Eq(string.Join(",", vars.ToArray()), "description,vlan", "variables");
            Dictionary<string, string> vals = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            vals["vlan"] = "20";
            Eq(Cisco.Render("switchport access vlan {{vlan}} {{port}}", vals, "Gi1/0/1"), "switchport access vlan 20 Gi1/0/1", "render");
            string body = Cisco.InterfaceBody("Building configuration...\n\nCurrent configuration : 105 bytes\n!\ninterface GigabitEthernet1/0/1\n description AP\n switchport mode trunk\nend\n");
            Eq(body, "description AP\nswitchport mode trunk", "interface body");
            Eq(Cisco.CheckApplied(new List<string> { "description AP", "switchport mode trunk", "no shutdown" }, body), null, "check ok");
            Ok(Cisco.CheckApplied(new List<string> { "switchport mode access" }, body) != null, "check missing");
        }

        private static void TestVt()
        {
            Vt vt = new Vt(20, 5);
            vt.Feed("hello\r\nworld");
            Eq(vt.LineText(vt.FirstAbs), "hello", "vt line");
            Eq(vt.CursorLineText(), "world", "vt cursor line");
            vt.Feed("\x1b[1;1Hxy\x1b[K");
            Eq(vt.LineText(vt.FirstAbs), "xy", "vt cup erase");
            vt.Feed("\x1b[5;1H" + new string('a', 25));
            Eq(vt.Text(vt.CursorAbs - 1, vt.CursorAbs + 1).TrimEnd('\n'), new string('a', 25), "vt wrap join");
            for (int i = 0; i < 30; i++) vt.Feed("\r\nline" + i);
            Ok(vt.EndAbs - vt.FirstAbs > 20, "vt scrollback");
            Eq(vt.CursorLineText(), "line29", "vt scrolled");
            vt.Feed("\x1b[31mred\x1b[0m");
            TermLine tl = vt.LineAt(vt.CursorAbs);
            Eq(tl.Cells[6].Fg, (byte)1, "vt sgr");
            vt.Feed("\b\b\b   \b\b\b");
            Eq(vt.CursorLineText(), "line29", "vt backspace");
            vt.Resize(40, 8);
            Eq(vt.CursorLineText(), "line29", "vt resize keeps cursor line");
            Vt edge = new Vt(10, 5);
            edge.Feed("123456789 abc\r\nx  ");
            Eq(edge.Text(edge.FirstAbs, edge.EndAbs).Split('\n')[0], "123456789 abc", "vt keeps a space at the edge");
            Random rnd = new Random(7);
            string finals = "ABCDEFGHJKLMPSTXdfhlmnrsu@";
            DateTime start = DateTime.Now;
            for (int i = 0; i < 20000; i++)
            {
                vt.Feed("\x1b[" + (rnd.Next(4) == 0 ? "?" : "") + rnd.Next(int.MaxValue) + ";" + rnd.Next(60) + finals[rnd.Next(finals.Length)] + (char)rnd.Next(1, 300));
                if (i % 97 == 0) vt.Resize(rnd.Next(5, 200), rnd.Next(2, 60));
            }
            vt.CursorLineText();
            Ok((DateTime.Now - start).TotalSeconds < 20, "vt survives line noise, " + (int)(DateTime.Now - start).TotalMilliseconds + " ms");
        }

        private static void TestStack()
        {
            Session s = DemoSession("C9200L-48P-4X-STACK");
            List<PortStatus> found = Deployer.Detect(s);
            Eq(found.Count, 104, "stack detect");
            Ok(found.Exists(delegate(PortStatus p) { return p.Port == "Gi2/0/48"; }) && found.Exists(delegate(PortStatus p) { return p.Port == "Te2/1/4"; }), "stack member 2 ports");
            string v = s.Run("show version", 10000);
            Ok(v.Contains("C9200L-48P-4X") && !v.Contains("4X-STACK") && v.Contains("     2 "), "stack show version");
            Template t = new Template();
            t.Name = "x";
            t.Body = "description Stack test\nswitchport access vlan 10";
            DeployPlan plan = DeployPlan.FromTemplate(s.Host, t, null, Ports.Expand("Gi1/0/1-3, Gi2/0/1-3, Gi2/0/10", null), "range");
            plan.Verify = true;
            Deployer d = new Deployer(s, plan);
            d.Run();
            Eq(d.Entry.Overall, "ok", "stack range deploy");
            s.Dispose();
            Session one = DemoSession("C9200L-48P-4X");
            Eq(Deployer.Detect(one).Count, 52, "9200L single detect");
            one.Dispose();
        }

        private static void TestInstall()
        {
            string dir = Path.Combine(Program.Root, "install-test");
            Directory.CreateDirectory(dir);
            string ico = Path.Combine(dir, "t.ico");
            Install.WriteIcon(ico);
            using (Icon i = new Icon(ico, 48, 48)) Eq(i.Width, 48, "ico 48");
            Program.Script = @"C:\Test Folder\app\Switchsmith.ps1";
            Program.AppRoot = @"C:\Test Folder";
            string lnk = Path.Combine(dir, "t.lnk");
            typeof(Install).GetMethod("Create", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { lnk, Program.Script, Program.AppRoot });
            Ok(File.Exists(lnk), "shortcut created");
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t);
            object sc = t.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
            string target = (string)sc.GetType().InvokeMember("TargetPath", System.Reflection.BindingFlags.GetProperty, null, sc, null);
            string args = (string)sc.GetType().InvokeMember("Arguments", System.Reflection.BindingFlags.GetProperty, null, sc, null);
            Ok(target.ToLowerInvariant().EndsWith("conhost.exe") && args.Contains("--headless") && args.Contains("Switchsmith.ps1"), "shortcut target");
        }

        private static void TestDemo()
        {
            DemoSwitch d = new DemoSwitch("t1", "C9300-48P", "cisco");
            d.BootSilently();
            string o = d.RunScript("conf t\rint range gi1/0/5 - 8 , gi1/0/10\rsw mo acc\rswitchport access vlan 30\rdesc Test port\rshut\rend\rterm len 0\rsh run int gi1/0/6\r");
            Ok(o.Contains(" switchport access vlan 30") && o.Contains(" description Test port") && o.Contains(" shutdown"), "demo range config");
            o = d.RunScript("conf t\rint gi1/0/6\rno shut\rno desc\rend\rsh run int gi1/0/6\r");
            Ok(!o.Contains(" shutdown") && !o.Contains("description"), "demo negation");
            o = d.RunScript("conf t\rint gi1/0/6\rswitchport mode trunkk\rend\r");
            Ok(o.Contains("% Invalid input"), "demo invalid");
            o = d.RunScript("conf t\rint gi1/0/6\rsw\rend\r");
            Ok(!o.Contains("%"), "demo bare switchport");
            o = d.RunScript("sh int status\r");
            Eq(Cisco.ParseStatus(o).Count, 56, "demo status ports");
            o = d.RunScript("conf t\rint range gi1/0/1-2,gi1/0/4,gi1/0/6,gi1/0/8,gi1/0/10,gi1/0/12\rend\r");
            Ok(o.Contains("Command rejected"), "demo range limit");
            o = d.RunScript("conf t\rint gi1/0/20\rswitchport trunk allowed vlan 2,4-6\rswitchport trunk allowed vlan add 10\rswitchport trunk allowed vlan remove 5\rdo sh run int gi1/0/20\rend\r");
            Ok(o.Contains("switchport trunk allowed vlan 2,4,6,10"), "demo allowed vlan");
            d = new DemoSwitch("t2", "WS-C2960X-24PS-L", "");
            d.BootSilently();
            o = d.RunScript("term len 0\rsh int status\r");
            List<PortStatus> l = Cisco.ParseStatus(o);
            Eq(l.Count, 29, "2960 status ports");
            Ok(l.Exists(delegate(PortStatus s) { return s.Port == "Fa0"; }), "2960 Fa0");
        }

        private static void TestJson()
        {
            Host h = new Host();
            h.Name = "a\"b\\c\nd";
            h.Ports.Add(new PortInfo("Gi1/0/1", "é desc"));
            Host back = Host.FromJson(Json.ParseObj(Json.Write(h.ToJson())));
            Eq(back.Name, h.Name, "json escape");
            Eq(back.Ports[0].Description, "é desc", "json unicode");
            Template t = new Template();
            t.Defaults["vlan"] = "2";
            Eq(Template.FromJson(Json.ParseObj(Json.Write(t.ToJson()))).Defaults["vlan"], "2", "json dict");
        }

        private static void TestTemplates()
        {
            Template t = new Template();
            t.Body = "description {{wifi_desc}}\nswitchport access vlan {{vlan}}";
            Eq(t.Method, "both", "template method default");
            Ok(t.ForcedMode == null && !t.OnePort && t.Ask.Count == 0, "template option defaults");
            t.Ask.Add("wifi_desc");
            t.Ask.Add("gone");
            t.Method = "range";
            Template b = Template.FromJson(Json.ParseObj(Json.Write(t.ToJson())));
            Ok(b.Ask.Contains("WIFI_DESC") && b.Method == "range", "template options saved");
            Eq(string.Join(",", b.AskedVariables.ToArray()), "wifi_desc", "asked variables");
            Eq(b.ForcedMode, "range", "range only");
            b.OnePort = true;
            Eq(b.ForcedMode, "single", "one port is single");
            Ok(Template.FromJson(Json.ParseObj(Json.Write(b.ToJson()))).OnePort, "one port saved");
            b.OnePort = false;
            b.Body = "description {{port}}";
            Eq(b.ForcedMode, "single", "port variable is single");
            Dictionary<string, string> v = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            v["vlan"] = "2";
            Eq(t.MissingValue(v), "wifi_desc", "missing value");
            Template cam = new Template();
            cam.Body = "description {{equipment}} - {{equipment.code}}{{number}}";
            VarSpec list = new VarSpec();
            list.Kind = "list";
            list.Choices.AddRange(new[] { "Camera = C", "Haut-parleur = HP", "Visiophone" });
            VarSpec num = new VarSpec();
            num.Kind = "number";
            num.Min = 1;
            num.Max = 99;
            num.Digits = 2;
            cam.Specs["equipment"] = list;
            cam.Specs["number"] = num;
            cam = Template.FromJson(Json.ParseObj(Json.Write(cam.ToJson())));
            Eq(string.Join(",", Cisco.Variables(cam.Body).ToArray()), "equipment,number", "code is not a new value");
            Ok(cam.Spec("number").Max == 99 && cam.Spec("number").Digits == 2 && cam.Spec("equipment").Choices.Count == 3, "value kinds saved");
            Dictionary<string, string> cv = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            cv["equipment"] = "camera";
            cv["number"] = "5";
            Eq(Cisco.Render(cam.Body, cam.Resolve(cv), ""), "description Camera - C05", "list code and digits");
            cv["equipment"] = "Visiophone";
            cv["number"] = "13";
            Eq(Cisco.Render(cam.Body, cam.Resolve(cv), ""), "description Visiophone - Visiophone13", "choice without code");
            Ok(list.Check("Fax") != null && list.Check("haut-parleur") == null, "list check");
            Ok(num.Check("0") != null && num.Check("100") != null && num.Check("x") != null && num.Check("42") == null, "number check");
            Eq(DeployPlan.FromTemplate(new Host(), cam, cv, new[] { "Gi1/0/1" }, "single").Lines["Gi1/0/1"][0], "description Visiophone - Visiophone13", "deploy uses kinds");
            Template plain = new Template();
            plain.Body = "description {{x.code}}";
            cv["x"] = "free";
            Eq(Cisco.Render(plain.Body, plain.Resolve(cv), ""), "description free", "code of a text value");
            Template old = Template.FromJson(Json.ParseObj("{\"name\":\"x\",\"body\":\"shutdown\"}"));
            Ok(old.Method == "both" && !old.OnePort && old.Ask.Count == 0, "older template file");
        }

        private static string LevelNames(string parent)
        {
            return string.Join(",", Store.Level(parent).ConvertAll<string>(delegate(object o) { return o is Host ? ((Host)o).Name : "[" + Store.LeafOf((string)o) + "]"; }).ToArray());
        }

        private static void TestOrder()
        {
            Store.Hosts.Clear(); Store.Folders.Clear(); Store.Order.Clear();
            foreach (string n in new[] { "c", "a", "b" }) { Host x = new Host(); x.Name = n; x.Id = "id" + n; Store.Hosts.Add(x); }
            foreach (string n in new[] { "Z", "Y", "Y/Two", "Y/One" }) Store.EnsureFolder(n);
            Eq(LevelNames(""), "[Y],[Z],a,b,c", "by name until something is moved");
            Store.Place("", new List<string> { "idb" }, "/Y", false);
            Eq(LevelNames(""), "b,[Y],[Z],a,c", "switch above the first folder");
            Store.Place("", new List<string> { "/Z" }, "idb", false);
            Eq(LevelNames(""), "[Z],b,[Y],a,c", "folder moved to the top");
            Store.Place("", new List<string> { "idb", "idc" }, "idc", true);
            Eq(LevelNames(""), "[Z],[Y],a,b,c", "several placed beside one of them");
            Store.Place("Y", new List<string> { "/Two" }, "/One", false);
            Store.RenameFolder("Y", "New");
            Eq(LevelNames("") + LevelNames("New"), "[Z],[New],a,b,c[Two],[One]", "a renamed folder keeps its place");
            JObj file = Json.ParseObj(Json.Write(SwitchFile.Write(Store.Hosts, Store.Folders, "")));
            Store.DeleteFolder("New");
            Eq(LevelNames(""), "[Z],[Two],[One],a,b,c", "the content takes the place of a deleted folder");
            Host late = new Host(); late.Name = "0"; Store.Hosts.Add(late);
            Eq(LevelNames(""), "[Z],[Two],[One],a,b,c,0", "a new switch comes last");
            Store.RenameFolder("Two", "Z/Two");
            Eq(LevelNames("") + LevelNames("Z"), "[Z],[One],a,b,c,0[Two]", "a folder leaves its old place");
            SwitchFile.Read(file).AddTo("In");
            Eq(LevelNames("In") + LevelNames("In/New"), "[Z],[New],a,b,c[Two],[One]", "an exported list keeps its order");
        }

        private static void TestFolders()
        {
            Dictionary<string, List<string>> order = new Dictionary<string, List<string>>(Store.Order);
            List<Host> hosts = new List<Host>(Store.Hosts);
            List<string> folders = new List<string>(Store.Folders);
            List<string> closed = new List<string>(Store.Collapsed);
            try
            {
                Store.Hosts.Clear(); Store.Folders.Clear(); Store.Collapsed.Clear(); Store.Order.Clear();
                Eq(Store.EnsureFolder("Site A/Floor 1"), "Site A/Floor 1", "folder made");
                Eq(Store.Folders.Count, 2, "parent folder made");
                Eq(Store.EnsureFolder("site a/floor 1"), "Site A/Floor 1", "folder name case");
                Store.EnsureFolder("Site B/Floor 1");
                Host h = new Host(); h.Name = "x"; h.Group = "Site A/Floor 1";
                Store.Hosts.Add(h);
                Store.Collapsed.Add("Site A/Floor 1");
                Ok(!Store.RenameFolder("Site A", "Site A/Floor 1/Site A"), "folder not inside itself");
                Ok(!Store.RenameFolder("Site A", "Site B"), "folder name taken");
                Ok(Store.RenameFolder("Site A", "Site B/Site A"), "folder moved");
                Eq(h.Group, "Site B/Site A/Floor 1", "switch follows folder");
                Ok(Store.Collapsed.Contains("Site B/Site A/Floor 1"), "closed state follows folder");
                Store.DeleteFolder("Site B/Site A");
                Eq(h.Group, "Site B/Floor 1 2", "deleted folder keeps content");
                Store.DeleteFolder("Site B/Floor 1 2");
                Eq(h.Group, "Site B", "switch moves up");
                Store.DeleteFolder("Site B");
                Eq(h.Group, "", "switch at top");
                Eq(string.Join(",", Store.Folders.ToArray()), "Floor 1", "folders left");
                TestOrder();
            }
            finally
            {
                Store.Hosts.Clear(); Store.Hosts.AddRange(hosts);
                Store.Folders.Clear(); Store.Folders.AddRange(folders);
                Store.Order.Clear(); foreach (KeyValuePair<string, List<string>> k in order) Store.Order[k.Key] = k.Value;
                Store.Collapsed.Clear(); foreach (string c in closed) Store.Collapsed.Add(c);
            }
        }

        private static void TestConfig()
        {
            ConfigFile v = ConfigFile.Parse("vlan 10,20-22\r\n!\r\nvlan 30\r\n name Voice\r\nvlan 1002\r\nvlan internal allocation policy ascending\r\ninterface Vlan1\r\n ip address 1.1.1.1 255.0.0.0\r\ninterface GigabitEthernet1/0/1\r\n description A\r\n!\r\nline vty 0 4\r\n login\r\n");
            Eq(string.Join(",", new List<int>(v.Vlans.Keys).ConvertAll(delegate(int i) { return i.ToString(); }).ToArray()), "10,20,21,22,30", "config vlans");
            Eq(v.Vlans[30], "Voice", "config vlan name");
            Ok(v.Ports.Count == 1 && v.Ports["Gi1/0/1"].Count == 1, "config ports");

            Session s = DemoSession("C9300-48P");
            string running;
            ConfigFile a = Deployer.Read(s, out running);
            Ok(a.Ports.Count >= 56 && a.Vlans.Count > 0, "backup read");
            string text = a.Write(null);
            Ok(!text.Contains("secret") && text.Contains("interface GigabitEthernet1/0/1"), "backup without passwords");
            Ok(a.Write(running).Contains("enable secret"), "full backup");
            ConfigFile f = ConfigFile.Parse(text.Replace("\n", "\r\n"));
            Eq(f.Host, s.Host.Name, "backup switch name");
            ConfigDiff none = f.Against(a);
            Ok(none.Changed.Count == 0 && none.Missing.Count == 0 && none.Vlans.Count == 0, "backup matches itself");
            Eq(ConfigFile.Parse(a.Write(running)).Against(a).Changed.Count, 0, "full backup matches itself");

            s.Run("configure terminal", 5000);
            s.Run("no vlan 30", 5000);
            s.Run("interface range Gi1/0/1-2", 5000);
            s.Run("description Changed", 5000);
            s.Run("shutdown", 5000);
            s.Run("end", 5000);
            ConfigFile now = Deployer.Read(s, out running);
            ConfigDiff d = f.Against(now);
            Eq(string.Join(",", d.Changed.ToArray()), "Gi1/0/1,Gi1/0/2", "changed ports found");
            Eq(d.Vlans.Count, a.Vlans.ContainsKey(30) ? 1 : 0, "missing vlan found");
            Deployer run = new Deployer(s, f.Plan(s.Host, d.Changed, d.Vlans));
            run.Run();
            Eq(SwitchesPage.Problems(run.Entry), "", "import without problems");
            d = f.Against(Deployer.Read(s, out running));
            Ok(d.Changed.Count == 0 && d.Vlans.Count == 0, "import restores");
            s.Dispose();

            Session s2 = DemoSession("WS-C2960X-24PS-L");
            d = f.Against(Deployer.Read(s2, out running));
            Ok(d.Missing.Contains("Gi1/0/48") && !d.Missing.Contains("Gi1/0/1") && !d.Changed.Contains("Gi1/0/48"), "ports of another model reported");
            s2.Dispose();
        }

        private static void TestConnections()
        {
            Host h = new Host();
            h.Kind = "ssh"; h.Name = "S"; h.Address = "10.0.0.1"; h.Username = "admin";
            string auto = Ssh.Arguments(h);
            Ok(auto.Contains("KexAlgorithms=+") && auto.Contains("ConnectTimeout=12") && auto.EndsWith("-- 10.0.0.1"), "ssh automatic arguments");
            h.Kex = "ecdh-sha2-nistp256"; h.Mac = "hmac-sha2-256"; h.Cipher = "aes256-ctr"; h.HostKey = "rsa-sha2-256";
            h.KeyFile = "C:\\my keys\\id\""; h.Compression = true; h.Timeout = 60; h.KeepAlive = 0; h.AutoEnable = false;
            h.Parity = "even"; h.DataBits = 7; h.StopBits = "2"; h.Flow = "rts";
            h = Host.FromJson(Json.ParseObj(Json.Write(h.ToJson())));
            string a = Ssh.Arguments(h);
            Ok(a.Contains("KexAlgorithms=ecdh-sha2-nistp256 ") && a.Contains("MACs=hmac-sha2-256 ") && a.Contains("Ciphers=aes256-ctr ") && a.Contains("HostKeyAlgorithms=rsa-sha2-256 "), "ssh chosen algorithms");
            Ok(a.Contains("-i \"C:\\my keys\\id\" ") && a.Contains(" -C ") && a.Contains("ConnectTimeout=60") && a.Contains("ServerAliveInterval=0"), "ssh key, compression, times");
            Ok(!h.AutoEnable && h.Parity == "even" && h.DataBits == 7 && h.StopBits == "2" && h.Flow == "rts", "advanced options saved");
            h.Kex = "x -o ProxyCommand=calc"; h.Address = "-oProxyCommand=\"calc\" x";
            a = Ssh.Arguments(h);
            Ok(!a.Contains("-o ProxyCommand") && a.EndsWith("-- -oProxyCommand=calcx"), "no option slips in through a file");
            Ok(Ssh.Choices("kex").Contains("diffie-hellman-group14-sha1") && Ssh.Choices("key").Contains("rsa-sha2-512"), "algorithm choices");

            Host r = new Host();
            r.Kind = "rdp"; r.Name = "PC"; r.Address = "pc1"; r.Port = 3389; r.RdpSize = "1920x1080"; r.RdpFull = true; r.RdpClipboard = false; r.RdpNla = false; r.RdpSound = "off";
            r = Host.FromJson(Json.ParseObj(Json.Write(r.ToJson())));
            Size z;
            Ok(r.IsRdp && r.RdpFull && !r.RdpClipboard && !r.RdpNla && r.RdpWarn && r.RdpSound == "off" && RdpView.Fixed(r, out z) && z.Width == 1920 && z.Height == 1080, "remote desktop options saved");
            Eq(r.Target, "pc1", "default remote desktop port hidden");
            r.Port = 3390;
            Eq(r.Target, "pc1:3390", "other remote desktop port shown");
            r.RdpSize = "fit";
            Ok(!RdpView.Fixed(r, out z), "fit the window");

            h.Password = Secret.Protect("Pa\"ss é1"); h.Enable = Secret.Protect("en2"); r.Password = Secret.Protect("rdp3");
            List<Host> both = new List<Host> { h, r };
            List<string> none = new List<string>();
            string bare = Json.Write(SwitchFile.Write(both, none, ""));
            Ok(!bare.Contains("password") && !bare.Contains("rdp3"), "export without passwords");
            SwitchFile open = SwitchFile.Read(Json.ParseObj(Json.Write(SwitchFile.Write(both, none, "", true, ""))));
            Ok(!open.Sealed && Secret.Reveal(open.Hosts[0].Password) == "Pa\"ss é1" && Secret.Reveal(open.Hosts[0].Enable) == "en2" && Secret.Reveal(open.Hosts[1].Password) == "rdp3" && open.Hosts[0].Password.StartsWith("aes:"), "export with readable passwords");
            string shut = Json.Write(SwitchFile.Write(both, none, "", true, "file pw"));
            Ok(!shut.Contains("rdp3") && !shut.Contains("en2\""), "encrypted export shows no password");
            SwitchFile locked = SwitchFile.Read(Json.ParseObj(shut));
            Ok(locked.Sealed && !locked.Unlock("wrong") && locked.Hosts[0].Password == "" && locked.Unlock("file pw") && !locked.Sealed, "encrypted export opens with its password only");
            Ok(Secret.Reveal(locked.Hosts[0].Password) == "Pa\"ss é1" && Secret.Reveal(locked.Hosts[1].Password) == "rdp3", "encrypted passwords come back");
            Ok(Vault.Open("AAAA", "x") == null && Vault.Open("not base64!", "x") == null, "damaged export refused");

            Template t = new Template();
            t.Body = "description {{lapi_id}}";
            VarSpec v = new VarSpec();
            v.Hint = "Enter the number";
            t.Specs["lapi_id"] = v;
            t.Specs["plain"] = new VarSpec();
            t = Template.FromJson(Json.ParseObj(Json.Write(t.ToJson())));
            Ok(t.Spec("lapi_id").Hint == "Enter the number" && !t.Specs.ContainsKey("plain"), "grey text saved");
        }

        private static void TestSwitchFile()
        {
            Host a = new Host(); a.Name = "A"; a.Group = "Site/Floor 1"; a.Password = Secret.Protect("x"); a.Enable = Secret.Protect("y"); a.Address = "10.0.0.1";
            JObj o = Json.ParseObj(Json.Write(SwitchFile.Write(new List<Host> { a }, new List<string> { "Site/Floor 1", "Site/Floor 1/Empty" }, "Site")));
            Ok(!Json.Write(o).Contains(a.Password) && !Json.Write(o).Contains("password"), "switch export without passwords");
            SwitchFile f = SwitchFile.Read(o);
            Ok(f.Hosts.Count == 1 && f.Hosts[0].Group == "Floor 1" && f.Hosts[0].Id != a.Id && f.Hosts[0].Address == "10.0.0.1", "switch file read");
            Ok(SwitchFile.Read(Json.ParseObj("{\"app\":\"Switchsmith\",\"templates\":[]}")) == null, "template file refused as switches");
            List<Host> hosts = new List<Host>(Store.Hosts);
            List<string> folders = new List<string>(Store.Folders);
            try
            {
                Store.Hosts.Clear(); Store.Folders.Clear();
                f.AddTo("New");
                SwitchFile.Read(o).AddTo("New");
                Ok(Store.Hosts[0].Group == "New/Floor 1" && Store.Hosts[1].Name == "A 2", "switches added in a folder");
                Ok(Store.FindFolder("New/Floor 1/Empty") != null, "empty folder kept");
            }
            finally
            {
                Store.Hosts.Clear(); Store.Hosts.AddRange(hosts);
                Store.Folders.Clear(); Store.Folders.AddRange(folders);
            }
        }

        private static void TestFacts()
        {
            PortFacts f = PortFacts.Of(new List<string> { "description PORT-TEST", "switchport mode access", "switchport access vlan 20" }, null);
            Ok(f.Description == "PORT-TEST" && f.Mode == "access" && f.Vlan == "20", "port facts access");
            f = PortFacts.Of(new List<string> { "switchport trunk allowed vlan 2,3", "switchport trunk allowed vlan add 9", "switchport mode trunk" }, null);
            Ok(f.Mode == "trunk" && f.Vlan == "2,3,9", "port facts trunk");
            Eq(PortFacts.Of(new List<string> { "switchport mode trunk" }, null).Vlan, "all", "port facts all vlans");
            Eq(PortFacts.Of(new List<string>(), null).Vlan, "1", "port facts default");
            Eq(PortFacts.Of(new List<string> { "no switchport" }, null).Mode, "routed", "port facts routed");
            Eq(Cisco.CheckApplied(new List<string> { "switchport trunk allowed vlan 2,3,4,9" }, "switchport trunk allowed vlan 2-4,9"), null, "allowed vlans written another way");
            Eq(Cisco.CheckApplied(new List<string> { "switchport trunk allowed vlan all" }, "switchport mode trunk"), null, "all vlans not shown");
            Ok(Cisco.CheckApplied(new List<string> { "switchport trunk allowed vlan 2" }, "switchport trunk allowed vlan 3") != null, "wrong allowed vlans found");
        }

        private static void TestPortActions()
        {
            Session s = DemoSession("C9300-48P");
            string[] two = { "Gi1/0/5", "Gi1/0/6" };
            Deployer d = new Deployer(s, DeployPlan.ForAction(s.Host, "x", two, "shutdown"));
            d.Run();
            Eq(d.Entry.Overall, "ok", "disable ports");
            Eq(Deployer.Detect(s).Find(delegate(PortStatus p) { return p.Port == "Gi1/0/5"; }).Status, "disabled", "port shows disabled");
            d = new Deployer(s, DeployPlan.ForAction(s.Host, "x", two, "no shutdown"));
            d.Run();
            Ok(Deployer.Detect(s).Find(delegate(PortStatus p) { return p.Port == "Gi1/0/5"; }).Status != "disabled", "port enabled again");
            d = new Deployer(s, DeployPlan.ForAction(s.Host, "x", two, "switchport mode access", "switchport access vlan 1"));
            d.Run();
            Eq(d.Entry.Overall, "ok", "access vlan 1");
            Ok(Deployer.PortConfig(s, new List<string>(two)).Contains("interface GigabitEthernet1/0/6"), "port configuration");
            s.Run("configure terminal", 5000);
            s.Run("interface Gi1/0/5", 5000);
            Eq(Deployer.Detect(s).Count, 56, "status read from config mode");
            s.Dispose();
        }

        private static void TestSwitchTemplate()
        {
            Template t = new Template();
            t.Name = "Whole";
            t.ForSwitch = true;
            t.Body = "configure terminal\nhostname {{host}}\nvlan {{vlan}}\nname Office\nexit\nno vlan 30\ninterface Gi1/0/5\ndescription Changed\nend\nshow clock";
            Ok(Template.FromJson(Json.ParseObj(Json.Write(t.ToJson()))).ForSwitch, "switch template saved");
            Template bare = new Template();
            bare.Body = "vlan 5";
            Eq(TemplatesPage.NeedsConfig(bare), "vlan 5", "missing configure terminal noticed");
            Ok(TemplatesPage.NeedsConfig(t) == null, "configure terminal found");
            Dictionary<string, string> v = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            v["host"] = "RENAMED";
            v["vlan"] = "777";
            Session s = DemoSession("C9300-48P");
            for (int round = 0; round < 2; round++)
            {
                DeployPlan plan = DeployPlan.FromTemplate(s.Host, t, v, new string[0], "range");
                plan.Backup = plan.WriteMemory = true;
                Ok(plan.Configures && plan.Dangerous == null && !plan.Empty, "switch plan");
                Deployer d = new Deployer(s, plan);
                d.Run();
                Eq(d.Entry.Overall, "ok", "switch template deploys " + d.Entry.Summary);
                Ok(d.Entry.CanGoBack && d.Entry.WroteMemory && File.Exists(d.Entry.Backup), "switch backup kept");
                Ok(d.Entry.Results[d.Entry.Results.Count - 1].After.Contains("CET"), "answer of a command kept");
                Ok(s.CursorLine.StartsWith("RENAMED#") && s.Run("show vlan brief", 10000).Contains("777"), "switch changed");
            }
            s.Run("configure terminal", 5000);
            s.Run("hostname SW-CORE-01", 5000);
            s.Run("end", 5000);
            t.Body = "configure terminal\nhostname BROKEN\nvlan 888\nexit\nno vlan 10\nvlan 20\nname Moved\ninterface Gi1/0/6\nshutdown\nexit\nnonsense\nvlan 889";
            DeployPlan broken = DeployPlan.FromTemplate(s.Host, t, v, new string[0], "range");
            broken.Backup = broken.WriteMemory = true;
            string vlans = s.Run("show vlan brief", 10000), config = s.Run("show running-config", 30000);
            Deployer b = new Deployer(s, broken);
            b.Run();
            Ok(b.Entry.Count("failed") == 1 && b.Entry.Count("skipped") == 1 && !b.Entry.WroteMemory && s.CursorLine.EndsWith("BROKEN#"), "stops at the first error");
            Ok(s.Run("show vlan brief", 10000) != vlans && s.Run("show running-config", 30000) != config, "the switch was changed");
            Deployer u = new Deployer(s, Deployer.RollbackPlan(b.Entry, s.Host));
            u.Run();
            Eq(u.Entry.Overall, "ok", "switch rollback " + u.Entry.Summary);
            Ok(!u.Entry.CanGoBack, "no roll back of a roll back");
            Eq(s.Run("show vlan brief", 10000), vlans, "VLANs are back");
            Eq(s.Run("show running-config", 30000), config, "configuration is back");
            t.Body = "configure terminal\nend\nreload";
            Eq(DeployPlan.FromTemplate(s.Host, t, v, new string[0], "range").Dangerous, "reload", "dangerous command noticed");
            s.Dispose();
        }

        private static Session DemoSession(string model)
        {
            Host h = new Host();
            h.Name = "Test " + model;
            h.Kind = "demo";
            h.DemoModel = model;
            h.Enable = Secret.Protect("cisco");
            Session s = new Session(h, 100, 30);
            s.Start(s.NewTicket());
            s.WaitReady(15000);
            return s;
        }

        private static void TestModels()
        {
            string real = "Port         Name               Status       Vlan       Duplex  Speed Type\n" +
                "Twe1/0/4     * Device 3 *       connected    123,1234   a-full a-1000 10/100/1000BaseTX SFP\n" +
                "Twe1/0/17    Device 5           connected    pvlan prom   full    10G SFP-10GBase-SR\n" +
                "Twe2/0/32                       monitoring   1            full    10G SFP-10GBase-SR\n" +
                "Hu1/0/25/1                      notconnect   1            auto   auto unknown\n" +
                "Fif1/0/1                        connected    trunk        full    50G QSFP\n" +
                "Fou1/0/2                        connected    trunk        full   400G QSFP\n" +
                "Ap1/0/1                         connected    1          a-full a-1000 App-hosting port\n";
            Eq(Cisco.ParseStatus(real).Count, 7, "status table of a 9500 or 9600");
            string old = "Port      Name               Status       Vlan       Duplex  Speed Type\n" +
                "Fa0/1     *** connected to U notconnect   150          auto   auto 10/100BaseTX\n" +
                "Fa0/6     suspended customer disabled     789          auto   auto 10/100BaseTX\n";
            List<PortStatus> l = Cisco.ParseStatus(old);
            Ok(l.Count == 2 && l[0].Status == "notconnect" && l[1].Status == "disabled", "status words inside a description");
            Ok(Cisco.WantsEncapsulation("Command rejected: An interface whose trunk encapsulation is \"Auto\" can not be configured to \"trunk\" mode."), "encapsulation refusal noticed");
            Session plain = DemoSession("C9300-48P");
            Template both = new Template { Name = "Both", Body = "switchport trunk encapsulation dot1q\nswitchport mode trunk" };
            Deploy(plain, both, Ports.Expand("Gi1/0/20-21", null), "range", Catalog.Find("C9300-48P"), "template written for a 3560");
            plain.Dispose();
            Eq(Ports.Normalize("Two1/0/1"), "Tw1/0/1", "two gigabit prefix");
            Eq(Ports.Normalize("FiveGigabitEthernet1/0/1"), "Fi1/0/1", "five gigabit name");

            List<Thread> jobs = new List<Thread>();
            foreach (SwitchModel each in Catalog.Models.FindAll(delegate(SwitchModel x) { return x.Brand == Brand.Cisco; }))
            {
                SwitchModel m = each;
                jobs.Add(Job(m.Id, delegate { if (m.ConsoleOnly) TryConsole(m); else TryModel(m); }));
            }
            foreach (Thread t in jobs) Ok(t.Join(170000), "model test finished");
        }

        private static Thread Job(string name, Action work)
        {
            Thread t = new Thread(delegate()
            {
                try { work(); }
                catch (Exception ex) { Ok(false, name + ": " + ex.Message); }
            });
            t.IsBackground = true;
            t.Start();
            return t;
        }

        private static void TestOtherBrands()
        {
            List<Thread> jobs = new List<Thread>();
            foreach (SwitchModel each in Catalog.Models.FindAll(delegate(SwitchModel x) { return x.Brand != Brand.Cisco; }))
            {
                SwitchModel m = each;
                jobs.Add(Job(m.Id, delegate { TryBrand(m, true); }));
                jobs.Add(Job(m.Id, delegate { TryBrand(m, false); }));
            }
            foreach (Thread t in jobs) Ok(t.Join(170000), "brand test finished");
        }

        private static string Difference(string a, string b)
        {
            List<string> x = Cisco.SplitLines(a), y = Cisco.SplitLines(b);
            for (int i = 0; i < Math.Max(x.Count, y.Count); i++)
            {
                string l = i < x.Count ? x[i] : "(none)", r = i < y.Count ? y[i] : "(none)";
                if (l != r) return ", line " + i + " [" + l + "] became [" + r + "]";
            }
            return "";
        }

        private static void TryConsole(SwitchModel m)
        {
            Session s = DemoSession(m.Id);
            DateTime start = DateTime.Now;
            string error = null;
            try { Deployer.Detect(s); } catch (Exception ex) { error = ex.Message; }
            Ok(error != null && (DateTime.Now - start).TotalSeconds < 12, m.Id + " gives up on the ports quickly: " + error);
            Ok(s.AtPrompt && s.State == SessionState.Connected, m.Id + " console still usable");
            s.Dispose();
        }

        private static Deployer Deploy(Session s, Template t, List<string> ports, string mode, SwitchModel m, string what)
        {
            DeployPlan plan = DeployPlan.FromTemplate(s.Host, t, null, ports, mode);
            plan.Backup = plan.Verify = plan.WriteMemory = true;
            Deployer d = new Deployer(s, plan);
            d.Run();
            List<string> why = new List<string>();
            foreach (PortResult r in d.Entry.Results) if (r.Status != "ok") why.Add(r.Port + " " + r.Status + " " + r.Message);
            Eq(d.Entry.Overall, "ok", m.Id + " " + what + ": " + (why.Count > 0 ? why[0] : d.Entry.Summary));
            Ok(d.Entry.WroteMemory && d.Entry.CanGoBack, m.Id + " " + what + " saved, can go back. " + d.Entry.Summary);
            return d;
        }

        private static void TryModel(SwitchModel m)
        {
            Session s = DemoSession(m.Id);
            List<string> expected = Ports.Sorted(DemoSwitch.Factory(m.Id).Ifs.ConvertAll(delegate(DemoIf i) { return i.Name; }));
            List<string> found = Ports.Sorted(Deployer.Detect(s).ConvertAll(delegate(PortStatus p) { return p.Port; }));
            Eq(string.Join(" ", found.ToArray()), string.Join(" ", expected.ToArray()), m.Id + " ports");
            List<string> pick = new List<string>();
            HashSet<string> kinds = new HashSet<string>();
            foreach (string n in found)
            {
                PortName p = Ports.Parse(n);
                if (p.Type != "Ap" && n != "Fa0" && n != m.Uplink && kinds.Add(p.GroupKey)) pick.AddRange(Ports.Expand(n + "-" + (p.Number + 1), null).FindAll(found.Contains));
            }
            s.EnsureEnable();
            string clean = s.Run("show running-config", 30000);
            Template wifi = new Template { Name = "Wifi", Body = "description Wifi\nswitchport mode trunk\nswitchport trunk allowed vlan 2\nspanning-tree portfast trunk\nno shutdown" };
            Template office = new Template { Name = "Office", Body = "description Office\nswitchport mode access\nswitchport access vlan 10\nspanning-tree portfast\nno shutdown" };
            Deployer d = Deploy(s, wifi, pick, "range", m, "trunk range");
            Ok(Deployer.PortConfig(s, pick).Split(new[] { "switchport mode trunk" }, StringSplitOptions.None).Length == pick.Count + 1, m.Id + " trunk on every port");
            Deployer back = new Deployer(s, Deployer.RollbackPlan(d.Entry, s.Host));
            back.Run();
            Eq(back.Entry.Overall, "ok", m.Id + " port roll back " + back.Entry.Summary);
            Ok(s.Run("show running-config", 30000) == clean, m.Id + " ports are back" + Difference(clean, s.Run("show running-config", 30000)));
            Deploy(s, office, pick, "single", m, "access one by one");
            string changed = s.Run("show running-config", 30000);
            ConfigFile file = ConfigFile.Parse(changed);
            Ok(file.Ports.Count == expected.Count && file.Ports[pick[0]].Contains("switchport access vlan 10"), m.Id + " backup file");
            Template whole = new Template { Name = "Whole", ForSwitch = true, Body = "configure terminal\nhostname RENAMED\nvlan 777\nname Lab\nexit\ninterface " + pick[0] + "\ndescription Changed\nend" };
            d = Deploy(s, whole, new List<string>(), "single", m, "switch template");
            back = new Deployer(s, Deployer.RollbackPlan(d.Entry, s.Host));
            back.Run();
            Eq(back.Entry.Overall, "ok", m.Id + " switch roll back " + back.Entry.Summary);
            Ok(s.Run("show running-config", 30000) == changed, m.Id + " switch is back");
            s.Dispose();
        }

        private static void TestReconnect()
        {
            Session s = DemoSession("C9200L-48P-4X");
            string caught = null, after = null;
            Thread job = new Thread(delegate()
            {
                s.BeginBusy("test");
                try { for (int i = 0; i < 400; i++) { s.Run("show clock", 5000); } }
                catch (Exception ex) { caught = ex.Message; }
                after = s.State.ToString();
                s.EndBusy();
            });
            job.IsBackground = true;
            job.Start();
            Thread.Sleep(600);
            s.Disconnect();
            s.Start(s.NewTicket());
            job.Join(5000);
            Ok(caught != null, "a job stops when its connection is replaced");
            s.WaitReady(15000);
            Ok(s.State == SessionState.Connected && s.Hostname.Length > 0, "the switch is ready again after a reconnect");
            int late = s.NewTicket();
            s.Disconnect();
            s.Start(late);
            Thread.Sleep(700);
            Ok(s.State == SessionState.Closed && !s.IsOpen, "closing wins over a connection still starting");
            for (int i = 0; i < 12; i++)
            {
                int t = s.NewTicket();
                ThreadPool.QueueUserWorkItem(delegate { s.Start(t); });
                Thread.Sleep(i * 7 % 40);
                if (i % 2 == 0) s.Disconnect();
            }
            s.WaitReady(15000);
            Ok(s.State == SessionState.Connected && s.IsOpen, "many quick reconnects end connected");
            s.Dispose();
            Host com = new Host();
            com.Name = "No cable";
            com.Kind = "serial";
            com.ComPort = "COM199";
            Session c = new Session(com, 80, 24);
            c.Start(c.NewTicket());
            Ok(c.State == SessionState.Closed && c.CloseReason == L.F("comMissing", "COM199"), "a missing console cable is explained");
            Eq(Session.Explain("exit 255", "ssh: connect to host 10.0.0.9 port 22: Connection timed out\r\n", false), L.T("failTimeout"), "no answer is explained");
            Eq(Session.Explain("exit 255", "Unable to negotiate with 10.0.0.9 port 22: no matching key exchange method found. Their offer: x\r\n", false), L.T("failAlgorithms"), "no shared encryption is explained");
            Eq(Session.Explain("exit 1", "connection timed out\na\nb\nc\nSwitch#exit", true), null, "a normal logout has no reason");
        }

        private static bool Ready(Session s)
        {
            try { s.WaitReady(15000); return true; }
            catch (Exception ex) { Console.WriteLine("  " + ex.Message); return false; }
        }

        private static void TestTelnet()
        {
            using (TelnetBox box = new TelnetBox("cisco"))
            {
                Session s = new Session(box.Host("Old"), 255, 24);
                s.Start(s.NewTicket());
                Ok(Ready(s), "telnet logs in");
                Ok(s.Run("show version", 8000).Contains("Cisco IOS"), "telnet runs commands");
                Ok(s.Hostname.Length > 0 && s.AtPrompt, "telnet reads the prompt");
                Ok(box.Saw(255, 253, 1) && box.Saw(255, 253, 3) && box.Saw(255, 251, 24) && box.Saw(255, 251, 31), "telnet accepts the usual options");
                Ok(box.Saw(255, 252, 39) && box.Saw(255, 254, 200), "telnet refuses the others");
                Ok(box.Saw(255, 250, 31, 0, 255, 255, 0, 24, 255, 240), "telnet gives the window size");
                Ok(box.Saw(255, 250, 24, 0, 88, 84, 69, 82, 77), "telnet gives the terminal type");
                Ok(box.Saw(110, 13, 0), "telnet ends lines the right way");
                s.Resize(100, 30);
                s.SendBreak();
                Thread.Sleep(200);
                Ok(box.Saw(255, 250, 31, 0, 100, 0, 30, 255, 240) && box.Saw(255, 243), "telnet follows a resize and sends a break");
                box.Last.Client.Close(0);
                for (int i = 0; i < 40 && s.State != SessionState.Closed; i++) Thread.Sleep(50);
                Ok(s.State == SessionState.Closed && s.CloseReason == L.T("failLost"), "a cut telnet connection is explained");
                s.Start(s.NewTicket());
                Ok(Ready(s), "telnet reconnects");
                s.Dispose();
            }
            using (TelnetBox box = new TelnetBox("console"))
            {
                Session s = new Session(box.Host("Adapter"), 80, 24);
                s.Start(s.NewTicket());
                Ok(Ready(s), "raw tcp wakes a quiet console");
                Ok(s.Run("show version", 8000).Contains("Cisco IOS"), "raw tcp runs commands");
                Ok(!box.Saw(255) && !box.Saw(0), "raw tcp adds nothing to what is typed");
                s.Dispose();
            }
            using (TelnetBox box = new TelnetBox("nopass"))
            {
                Session s = new Session(box.Host("No password"), 80, 24);
                s.Start(s.NewTicket());
                for (int i = 0; i < 60 && s.State != SessionState.Closed; i++) Thread.Sleep(50);
                Ok(s.State == SessionState.Closed && s.CloseReason == L.T("failOther"), "a switch that refuses telnet logins is explained");
                Host h = s.Host;
                h.Port = 1;
                s.Start(s.NewTicket());
                Ok(s.CloseReason == L.T("failRefusedPort"), "a refused telnet port is explained");
                h.Address = "10.255.255.1";
                h.Timeout = 1;
                System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
                s.Start(s.NewTicket());
                Ok((s.CloseReason == L.T("failTimeout") || s.CloseReason == L.T("failRoute")) && w.ElapsedMilliseconds < 4000, "telnet gives up in time");
                h.Timeout = 20;
                w.Restart();
                int mine = s.NewTicket();
                Thread t = new Thread(delegate() { s.Start(mine); });
                t.Start();
                Thread.Sleep(400);
                s.Disconnect();
                Ok(t.Join(3000), "a telnet connection can be cancelled");
                s.Dispose();
            }
            Eq(Session.ExplainTelnet("exit closed", "Username: x\r\nPassword: \r\n% Login invalid\r\n", false), L.T("failLogin"), "a refused telnet login is explained");
            Eq(Session.ExplainTelnet("exit closed", "Switch#exit", true), null, "a normal telnet logout has no reason");
            Host o = new Host();
            o.Kind = "telnet"; o.Address = "10.0.0.1"; o.Port = 23;
            Eq(o.Clone().Target, "10.0.0.1", "telnet port 23 is not shown");
            o.Raw = true; o.Port = 4001;
            Ok(o.Clone().Raw && o.Clone().Target == "10.0.0.1:4001", "raw tcp is saved");
        }

        private static void TestFiles()
        {
            Store.Hosts.Clear();
            Host a = new Host();
            a.Name = "First";
            Store.Hosts.Add(a);
            Store.Settings.LabV2 = true;
            Store.SaveSettings();
            Store.SaveHosts();
            a.Name = "Second";
            Store.SaveHosts();
            string path = Path.Combine(Program.DataDir, "hosts.json");
            foreach (string bad in new[] { "", "{ \"hosts\": [ { \"name\"", "\0\0\0\0" })
            {
                a = Store.Hosts[0];
                a.Name = "First";
                Store.SaveHosts();
                a.Name = "Second";
                Store.SaveHosts();
                File.WriteAllText(path, bad);
                Store.Restored = false;
                Store.Load();
                Ok(Store.Hosts.Count == 1 && Store.Restored, "a damaged list comes back from its previous copy");
            }
            Store.Hosts[0].Name = "Third";
            FileStream held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            Thread free = new Thread(delegate() { Thread.Sleep(120); held.Dispose(); });
            free.Start();
            Store.SaveHosts();
            free.Join();
            Ok(File.ReadAllText(path).Contains("Third"), "saving waits for a file in use");
            Store.Hosts.Clear();
            Store.Restored = false;
        }

        private static void TestDeploy()
        {
            Session s = DemoSession("C9300-48P");
            Ok(s.CursorLine.EndsWith("#"), "auto enable");
            List<PortStatus> found = Deployer.Detect(s);
            Eq(found.Count, 56, "detect count");
            Host h = s.Host;
            foreach (PortStatus p in found) h.Ports.Add(new PortInfo(p.Port, p.Name));

            Template t = new Template();
            t.Name = "Wifi-Hotspot";
            t.Body = "description {{description}}\nswitchport mode trunk\nswitchport trunk allowed vlan {{vlan}}\nspanning-tree portfast trunk\nno shutdown";
            Dictionary<string, string> v = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            v["description"] = "Wifi AP";
            v["vlan"] = "2";
            List<string> ports = Ports.Expand("Gi1/0/3-9, Gi1/0/11, Gi1/0/13, Gi1/0/15, Gi1/0/17, Gi1/0/47", null);
            DeployPlan plan = DeployPlan.FromTemplate(h, t, v, ports, "range");
            plan.Backup = true; plan.Check = true; plan.Verify = true; plan.WriteMemory = true;
            Deployer d = new Deployer(s, plan);
            d.Run();
            Eq(d.Entry.Overall, "ok", "range deploy overall");
            Eq(d.Entry.Count("ok"), 12, "range deploy count");
            Ok(d.Entry.WroteMemory, "write memory");
            Ok(File.Exists(d.Entry.Backup) && d.Entry.CanGoBack, "backup file");
            ConfigFile keptFile = ConfigFile.Parse(File.ReadAllText(d.Entry.Backup));
            Ok(keptFile.Ports.Count == 12 && keptFile.Ports["Gi1/0/47"].Contains("shutdown"), "backup holds the chosen ports");
            PortResult r47 = d.Entry.Results.Find(delegate(PortResult r) { return r.Port == "Gi1/0/47"; });
            Ok(r47.Before.Contains("shutdown") && !r47.After.Contains("\nshutdown") && r47.After.Contains("allowed vlan 2"), "before after captured");
            foreach (string line in Cisco.SplitLines(d.Entry.Transcript)) if (line.Contains("interface range")) { Ok(line.Contains(" , "), "range syntax sent"); break; }

            Template pr = new Template();
            pr.Name = "Printer";
            pr.Body = "description Printer {{port}}\nswitchport access vlan 30\nswitchport mode access\nswitchport trunk allowed vlan 99999";
            DeployPlan plan2 = DeployPlan.FromTemplate(h, pr, v, new[] { "Gi1/0/20", "Gi1/0/21" }, "single");
            plan2.Reset = true; plan2.Verify = true;
            Deployer d2 = new Deployer(s, plan2);
            d2.Run();
            Eq(d2.Entry.Count("failed"), 2, "single deploy catches invalid line");
            Ok(d2.Entry.Results[0].Message.Contains("99999"), "single deploy error message");
            Ok(d2.Entry.Results[0].After.Contains("description Printer Gi1/0/20"), "port variable rendered");

            DeployPlan back = Deployer.RollbackPlan(d.Entry, h);
            Ok(back.WriteMemory && back.Ports.Count == 12, "rollback saves startup when the deploy did");
            Deployer d3 = new Deployer(s, back);
            d3.Run();
            Eq(d3.Entry.Overall, "ok", "rollback overall");
            PortResult b47 = d3.Entry.Results.Find(delegate(PortResult r) { return r.Port == "Gi1/0/47"; });
            Ok(b47.After.Contains("shutdown") && b47.After.Contains("vlan 999"), "rollback restored");

            s.BeginBusy("x");
            s.RequestStop();
            bool stopped = false;
            try { s.Run("show version", 5000); } catch (StopException) { stopped = true; }
            s.EndBusy();
            Ok(stopped, "stop request");
            s.Dispose();

            Session s2 = DemoSession("WS-C2960X-24PS-L");
            Ok(s2.CursorLine.EndsWith("#") || s2.CursorLine.EndsWith(">"), "2960 prompt");
            s2.Host.Enable = "";
            List<PortStatus> f2 = Deployer.Detect(s2);
            Eq(f2.Count, 29, "2960 detect");
            string o = s2.Run("show running-config", 20000);
            Ok(o.Contains("hostname SW-FLOOR2") && o.Trim().EndsWith("end"), "long output through pager");
            s2.Dispose();
        }
    }

    internal static partial class DevRender
    {
        [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

        public static void Run(string dir, List<string> args)
        {
            Directory.CreateDirectory(dir);
            Program.Rendering = true;
            try { Application.EnableVisualStyles(); } catch { }
            try { Application.SetCompatibleTextRenderingDefault(false); } catch { }
            string[] themes = args.Contains("--dark-only") ? new[] { "dark" } : args.Contains("--light-only") ? new[] { "light" } : new[] { "light", "dark" };
            string[] langs = args.Contains("--fr") ? new[] { "en", "fr" } : new[] { "en" };
            int w = 1320, h = 840;
            int wi = args.IndexOf("--size");
            if (wi >= 0 && wi + 2 < args.Count) { w = int.Parse(args[wi + 1]); h = int.Parse(args[wi + 2]); }
            Store.Settings.WindowW = w;
            Store.Settings.WindowH = h;
            Store.Settings.Maximized = false;
            if (args.Contains("--samples") && Store.Hosts.Count == 0) 
            {
                Samples.AddHosts();
                string[] places = { "Head office/Floor 1", "Head office/Floor 2", "Head office", "Warehouse" };
                for (int i = 0; i < Store.Hosts.Count; i++) Store.Hosts[i].Group = Store.EnsureFolder(places[i % places.Length]);
                Store.SaveHosts();
            }
            if (args.Contains("--window")) { WindowCheck(); return; }
            int fi = args.IndexOf("--fallback");
            if (fi >= 0) { FallbackCheck(dir, int.Parse(args[fi + 1])); return; }
            if (args.Contains("--telnet")) { int ti = args.IndexOf("--telnet"), tp; TelnetCheck(dir, ti + 1 < args.Count && int.TryParse(args[ti + 1], out tp) ? tp : 0); return; }
            if (args.Contains("--many")) { ManyCheck(dir, args.Contains("--fr")); return; }
            int ri = args.IndexOf("--rdp");
            if (ri >= 0) { RdpCheck(dir, int.Parse(args[ri + 1])); return; }
            MainForm f = new MainForm(0);
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-32000 + 10, 10);
            f.ShowInTaskbar = false;
            f.Show();
            f.Size = new Size(Ui.D(w), Ui.D(h));
            Pump(300);
            if (args.Contains("--brand-clicks")) { int bi = args.IndexOf("--brand-clicks"), part; OtherBrandClicks(f, dir, bi + 1 < args.Count && int.TryParse(args[bi + 1], out part) ? part : -1); Sessions.CloseAll(); f.Close(); f.Dispose(); return; }
            if (args.Contains("--map")) { MapCheckUi(f, dir); return; }
            if (args.Contains("--brand-shots")) { BrandShots(f, dir); f.Close(); f.Dispose(); return; }
            Host lab = Store.Hosts.Count > 0 ? Store.Hosts[0] : null;
            if (lab != null && args.Contains("--live"))
            {
                f.Switches.Connect(lab);
                WaitFor(delegate { Session s = Sessions.For(lab.Id); return s != null && s.State == SessionState.Connected && s.AtPrompt; }, 15000);
                Pump(800);
                WaitFor(delegate { return Sessions.StatusTime.ContainsKey(lab.Id) && !Sessions.For(lab.Id).Busy; }, 15000);
                WaitFor(delegate { return Sessions.Configs.ContainsKey(lab.Id); }, 15000);
                Pump(400);
                f.Switches.Visual.SelectPorts(new[] { "Gi1/0/5" });
                Shot(f, Path.Combine(dir, "visual-one.png"));
                if (args.Contains("--perf") || args.Contains("--typing")) f.Switches.SetView(false);
                Pump(300);
                if (args.Contains("--perf"))
                {
                    TerminalView tv = FindTerm(f);
                    Session ps = Sessions.For(lab.Id);
                    System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < 20; i++) ps.UserSend("show interfaces status\r");
                    Pump(1500);
                    System.Reflection.MethodInfo op = typeof(TerminalView).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    using (Bitmap bmp = new Bitmap(tv.Width, tv.Height))
                    using (Graphics gg = Graphics.FromImage(bmp))
                    {
                        sw.Restart();
                        for (int i = 0; i < 30; i++) op.Invoke(tv, new object[] { new PaintEventArgs(gg, new Rectangle(0, 0, tv.Width, tv.Height)) });
                    }
                    Console.WriteLine("TERM size " + tv.Width + "x" + tv.Height + " cols " + ps.Term.Cols + " rows " + ps.Term.Rows);
                    Console.WriteLine("PAINT avg ms " + (sw.ElapsedMilliseconds / 30.0));
                    long start = ps.Term.CursorAbs;
                    sw.Restart();
                    for (int i = 0; i < 60; i++)
                    {
                        Key(tv, 0x0D);
                        DateTime until = DateTime.Now.AddMilliseconds(33);
                        while (DateTime.Now < until) { Application.DoEvents(); Thread.Sleep(1); }
                    }
                    long sentAt = sw.ElapsedMilliseconds;
                    long lagEnd = sentAt;
                    while (ps.Term.CursorAbs - start < 60 && sw.ElapsedMilliseconds < sentAt + 10000) { Application.DoEvents(); Thread.Sleep(1); lagEnd = sw.ElapsedMilliseconds; }
                    Console.WriteLine("ENTER x60 sent in " + sentAt + " ms, all prompts after " + lagEnd + " ms, lines " + (ps.Term.CursorAbs - start));
                }
                if (args.Contains("--typing"))
                {
                    TerminalView tv = FindTerm(f);
                    if (tv != null)
                    {
                        Type("sh vlan br\r", tv);
                        Pump(800);
                        Type("conf t\rint gi1/0/2", tv);
                        Key(tv, 0x09);
                        Type("?", tv);
                        Pump(400);
                        Type("\rdesc Typed by keys\rend\rsh run int gi1/0/2\r", tv);
                        Pump(1200);
                        Shot(f, Path.Combine(dir, "typing.png"));
                        Session ts = Sessions.For(lab.Id);
                        Console.WriteLine("TYPING " + (ts.Term.Text(ts.Term.FirstAbs, ts.Term.EndAbs).Contains("description Typed by keys") ? "OK" : "FAIL"));
                    }
                    else Console.WriteLine("TYPING no terminal");
                }
                if (args.Contains("--clicks")) { Clicks(f, lab, dir); Sessions.CloseAll(); f.Close(); f.Dispose(); return; }
                if (args.Contains("--scenario"))
                {
                    Session ses = Sessions.For(lab.Id);
                    List<PortStatus> found = null;
                    Thread t = new Thread(delegate() { try { found = Deployer.Detect(ses); } catch (Exception ex) { Log.Error("render detect: " + ex.Message); } });
                    t.Start();
                    while (t.IsAlive) Pump(50);
                    if (found != null)
                    {
                        lab.Ports.Clear();
                        foreach (PortStatus st in found) lab.Ports.Add(new PortInfo(st.Port, st.Name));
                        lab.PortsAsked = true;
                        Store.ReplaceHost(lab);
                    }
                    ses.Run("show version", 5000);
                    Template wifi = Store.Templates.Find(delegate(Template x) { return x.Name == "Wifi-Hotspot"; });
                    f.Deploy.Prepare(lab, Ports.Expand("Gi1/0/3-9, Gi1/0/11-12, Gi1/0/47", null), wifi == null ? null : wifi.Id);
                    f.SelectTab(1);
                    Pump(300);
                    Shot(f, Path.Combine(dir, "scenario-deploy-1-setup.png"));
                    f.Deploy.ShowPortsStep();
                    Pump(300);
                    Shot(f, Path.Combine(dir, "scenario-deploy-2-ports.png"));
                    f.Deploy.Prepare(lab, Ports.Expand("Gi1/0/3-9, Gi1/0/11-12, Gi1/0/47", null), wifi == null ? null : wifi.Id);
                    f.Deploy.ShowPortsStep();
                    Pump(200);
                    f.Deploy.DeployOrStop();
                    Pump(700);
                    Shot(f, Path.Combine(dir, "scenario-deploy-running.png"));
                    WaitFor(delegate { return DeployPage.Run != null && DeployPage.Run.Done; }, 60000);
                    Pump(600);
                    f.SelectTab(0);
                    f.Switches.ShowSessionFor(lab.Id);
                    Pump(4800);
                }
            }
            foreach (string theme in themes)
            {
                foreach (string lang in langs)
                {
                    L.Lang = lang;
                    Store.Settings.Language = lang;
                    Theme.Apply(theme, "dark");
                    Pump(200);
                    f.Rebuild();
                    Pump(300);
                    string prefix = Path.Combine(dir, theme + "-" + lang + "-");
                    for (int t = 0; t < 6; t++)
                    {
                        f.SelectTab(t);
                        if (t == 0 && lab != null && Sessions.For(lab.Id) != null) f.Switches.ShowSessionFor(lab.Id);
                        if (t == 0 && f.Switches.Visual != null) f.Switches.Visual.SelectPorts(Ports.Expand("Gi1/0/3-5", null));
                        f.HideToast();
                        Pump(350);
                        Shot(f, prefix + t + "-" + new[] { "switches", "deploy", "templates", "settings", "about", "map" }[t] + ".png");
                        if (t == 0 && f.Switches.Visual != null)
                        {
                            f.Switches.SetView(false);
                            Pump(300);
                            Shot(f, prefix + "0c-console.png");
                            f.Switches.SetView(true);
                        }
                        if (t == 2)
                        {
                            Template port = Store.Templates.Find(delegate(Template x) { return !x.ForSwitch; });
                            if (port != null) { f.Templates.Select(port.Id); Pump(300); Shot(f, prefix + "2b-port-template.png"); }
                        }
                        if (t == 3)
                        {
                            foreach (Control c in AllControls(f)) { ScrollPanel sp = c as ScrollPanel; if (sp != null) sp.ScrollTo(sp.Max); }
                            Pump(300);
                            Shot(f, prefix + "3b-settings-end.png");
                        }
                    }
                    if (lab != null)
                    {
                        f.SelectTab(0);
                        f.Switches.SelectHost(lab.Id);
                        Pump(300);
                        Shot(f, prefix + "0b-overview.png");
                    }
                }
            }
            if (args.Contains("--dialogs"))
            {
                foreach (string theme in themes)
                {
                    Theme.Apply(theme, "dark");
                    L.Lang = "en";
                    f.Rebuild();
                    Pump(200);
                    DialogShot(f, new HostDialog(lab), Path.Combine(dir, theme + "-dlg-host.png"));
                    DialogShot(f, new HostDialog(null), Path.Combine(dir, theme + "-dlg-host-new.png"));
                    L.Lang = args.Contains("--fr") ? "fr" : "en";
                    DialogShot(f, new TestedForm(), Path.Combine(dir, theme + "-dlg-tested.png"));
                    DialogShot(f, new TestedForm { Height = Ui.D(1230) }, Path.Combine(dir, theme + "-dlg-tested-all.png"));
                    foreach (string id in new[] { "6300M-48G-STACK", "S5735-L48T4X-A", "CCS-720XP-48Y6", "EX3400-48T", "WS-C6509-E", "C9407R", "WS-C3850-48U-STACK", "C9300-48UXM", "C9500-48Y4C-STACK", "WS-C3560-24PS-S" })
                    {
                        Form pf = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Size = new Size(Ui.D(1060), Ui.D(620)), BackColor = Theme.P.Surface };
                        Faceplate plate = new Faceplate { Dock = DockStyle.Fill, BackColor = Theme.P.Surface };
                        pf.Controls.Add(plate);
                        plate.SetPorts(DemoSwitch.Factory(id).Ifs.ConvertAll(delegate(DemoIf di) { return new PortInfo(di.Name, ""); }));
                        DialogShot(f, pf, Path.Combine(dir, theme + "-plate-" + id + ".png"));
                    }
                    Template at = Store.Templates.Find(delegate(Template x) { return x.Ask.Count > 0; });
                    if (at != null)
                    {
                        DialogShot(f, new ValuesForm(at, at.Defaults), Path.Combine(dir, theme + "-dlg-values.png"));
                        DialogShot(f, new QuickDeployForm(lab, new List<string>(new[] { "Gi1/0/5" })), Path.Combine(dir, theme + "-dlg-quick.png"));
                    }
                    DialogShot(f, new ChoiceForm(L.F("importSwitchesTitle", 6), L.T("importSwitchesText"), false), Path.Combine(dir, theme + "-dlg-import-switches.png"));
                    ExportForm ef = new ExportForm(6);
                    ef.Choose(true);
                    DialogShot(f, ef, Path.Combine(dir, theme + "-dlg-export.png"));
                    DialogShot(f, new UnlockForm(new SwitchFile()), Path.Combine(dir, theme + "-dlg-unlock.png"));
                    foreach (string k in new[] { "ssh", "telnet", "serial", "rdp" }) DialogShot(f, new AdvancedForm(new Host(), k), Path.Combine(dir, theme + "-dlg-adv-" + k + ".png"));
                    Host old = new Host();
                    old.Kind = "telnet"; old.Name = "Old switch"; old.Address = "10.0.0.9"; old.Port = 23; old.Username = "admin";
                    DialogShot(f, new HostDialog(old), Path.Combine(dir, theme + "-dlg-host-telnet.png"));
                    Host pc = new Host();
                    pc.Kind = "rdp"; pc.Name = "Server"; pc.Address = "10.0.0.8"; pc.Port = 3389; pc.Username = "OFFICE\\admin";
                    DialogShot(f, new HostDialog(pc), Path.Combine(dir, theme + "-dlg-host-rdp.png"));
                    DialogShot(f, new BackupForm(lab ?? new Host()), Path.Combine(dir, theme + "-dlg-backup.png"));
                    ConfigFile saved = new ConfigFile(), current = new ConfigFile();
                    saved.Host = "SW-FLOOR1";
                    saved.Date = "2026-12-20 14:05";
                    List<PortStatus> live = new List<PortStatus>();
                    foreach (DemoIf di in DemoSwitch.Factory("C9300-48P").Ifs)
                    {
                        saved.Ports[di.Name] = new List<string>(di.Lines);
                        current.Ports[di.Name] = new List<string>(di.Lines);
                        PortStatus ps = new PortStatus();
                        ps.Port = di.Name;
                        ps.Status = "connected";
                        ps.Vlan = di.Name == "Gi1/0/12" ? "trunk" : "10";
                        live.Add(ps);
                    }
                    for (int i = 1; i <= 24; i++) saved.Ports["Gi2/0/" + i] = new List<string>();
                    for (int i = 5; i <= 12; i++) saved.Ports["Gi1/0/" + i].Add("description Office");
                    saved.Vlans[50] = "Cameras";
                    DialogShot(f, new ImportForm(lab ?? new Host(), saved, saved.Against(current), live), Path.Combine(dir, theme + "-dlg-import.png"));
                    L.Lang = "en";
                    if (lab != null) DialogShot(f, new ChoiceForm(lab), Path.Combine(dir, theme + "-dlg-choice.png"));
                    DialogShot(f, new MessageForm("Deploy now?", "Wifi-Hotspot will be applied to 12 ports on Lab Core 9300:\nGi1/0/3-9, Gi1/0/11\n\nSwitchsmith will type 24 commands.", "rocket_launch", Theme.P.Orange, Theme.P.OrangeSoft, false, "Deploy on 12 ports", "Cancel", false), Path.Combine(dir, theme + "-dlg-confirm.png"));
                    StringBuilder cmds = new StringBuilder();
                    cmds.AppendLine("configure terminal");
                    for (int i = 1; i <= 20; i++) { cmds.AppendLine("interface Gi1/0/" + i); cmds.AppendLine(" description Wifi-Hotspot"); cmds.AppendLine(" switchport mode trunk"); cmds.AppendLine(" exit"); }
                    DialogShot(f, new CommandsForm(cmds.ToString().Replace("\r", "")), Path.Combine(dir, theme + "-dlg-commands.png"));
                    DialogShot(f, new WelcomeForm(), Path.Combine(dir, theme + "-dlg-welcome.png"));
                    Host stack = Store.Hosts.Find(delegate(Host x) { return x.DemoModel.EndsWith("-STACK"); });
                    if (stack != null)
                    {
                        stack.Ports.Clear();
                        foreach (DemoIf di in DemoSwitch.Factory(stack.DemoModel).Ifs) stack.Ports.Add(new PortInfo(di.Name, ""));
                        f.SelectTab(1);
                        f.Deploy.Prepare(stack, Ports.Expand("Gi1/0/1-6, Gi2/0/10-14", null), null);
                        f.Deploy.ShowPortsStep();
                        Pump(300);
                        Shot(f, Path.Combine(dir, theme + "-stack-ports.png"));
                    }
                    DialogShot(f, new MessageForm("Could not read the ports", "The switch did not show its prompt in time.", null, Color.Empty, Color.Empty, true, "OK", null, false), Path.Combine(dir, theme + "-dlg-problem.png"));
                    DialogShot(f, new MessageForm(L.T("updateTitle"), L.T("updateText"), "download", Theme.P.Orange, Theme.P.OrangeSoft, false, L.T("updateNow"), L.T("later"), false), Path.Combine(dir, theme + "-dlg-update.png"));
                }
            }
            Sessions.CloseAll();
            f.Close();
            f.Dispose();
        }

        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

        private static void Mouse(Control c, int msg, int x, int y, int keys)
        {
            SendMessage(c.Handle, msg, (IntPtr)keys, (IntPtr)((y << 16) | (x & 0xFFFF)));
        }

        private static void Click(Control c, int x, int y)
        {
            Mouse(c, 0x200, x, y, 0);
            Mouse(c, 0x201, x, y, 1);
            Mouse(c, 0x202, x, y, 0);
            Pump(60);
        }

        private static void Say(bool ok, string name)
        {
            Console.WriteLine((ok ? "OK    " : "FAIL  ") + name);
        }

        private static T Find<T>(Control root, Predicate<T> match) where T : Control
        {
            foreach (Control c in AllControls(root)) { T t = c as T; if (t != null && t.Visible && match(t)) return t; }
            return null;
        }

        private static int RowY(ItemList list, Predicate<object> match)
        {
            return list.Items.FindIndex(match) * Ui.D(35) + Ui.D(17) - list.Offset;
        }

        private static void Idle(Host h)
        {
            Pump(300);
            DateTime calm = DateTime.Now;
            WaitFor(delegate { Session s = Sessions.For(h.Id); if (s == null || s.Busy) calm = DateTime.Now; return DateTime.Now - calm > TimeSpan.FromMilliseconds(700); }, 15000);
            Pump(300);
        }

        private static void Clicks(MainForm f, Host lab, string dir)
        {
            ItemList list = Find<ItemList>(f.Switches, delegate(ItemList l) { return l.CanDrag != null; });
            Predicate<object> ware = delegate(object o) { FolderRow r = o as FolderRow; return r != null && r.Path == "Warehouse"; };
            int all = list.Items.Count;
            int y = RowY(list, ware);
            Click(list, Ui.D(120), y);
            Say(list.Items.Count == all && list.SelectedItem is FolderRow, "a click selects a folder without closing it");
            Click(list, Ui.D(22), y);
            Say(list.Items.Count == all - 1, "a click on the arrow closes it");
            Click(list, Ui.D(120), y);
            Mouse(list, 0x203, Ui.D(120), y, 1);
            Mouse(list, 0x202, Ui.D(120), y, 0);
            Pump(80);
            Say(list.Items.Count == all, "a double click opens it");
            Host moved = Store.Hosts.Find(delegate(Host h) { return h.Group == "Head office"; });
            int from = RowY(list, delegate(object o) { return o == moved; });
            y = RowY(list, ware);
            Mouse(list, 0x201, Ui.D(120), from, 1);
            for (int i = 1; i <= 5; i++) { Mouse(list, 0x200, Ui.D(120), from + (y - from) * i / 5, 1); Pump(20); }
            Mouse(list, 0x202, Ui.D(120), y, 0);
            Pump(100);
            Say(moved.Group == "Warehouse", "a switch is dragged into a folder");
            Action<int, int, string> drag = delegate(int a, int b, string shot)
            {
                Mouse(list, 0x201, Ui.D(120), a, 1);
                for (int i = 1; i <= 5; i++) { Mouse(list, 0x200, Ui.D(120), a + (b - a) * i / 5, 1); Pump(20); }
                if (shot != null) Shot(f, Path.Combine(dir, shot));
                Mouse(list, 0x202, Ui.D(120), b, 0);
                Pump(100);
            };
            Func<string, Predicate<object>> named = delegate(string n) { return delegate(object o) { FolderRow r = o as FolderRow; return r != null && r.Path == n; }; };
            drag(RowY(list, delegate(object o) { return o == moved; }), Ui.D(3), "drag-top.png");
            Say(list.Items[0] == moved && moved.Group == "", "a switch is dragged above the first folder");
            drag(RowY(list, ware), Ui.D(3), null);
            Say(ware(list.Items[0]) && list.Items.IndexOf(moved) > 0 && list.SelectedItem == list.Items[0], "a folder is dragged to the top");
            drag(RowY(list, named("Head office/Floor 2")), RowY(list, named("Head office/Floor 1")) - Ui.D(14), "drag-between.png");
            Say(list.Items.FindIndex(named("Head office/Floor 2")) < list.Items.FindIndex(named("Head office/Floor 1")), "folders inside a folder change places");
            drag(RowY(list, named("Head office/Floor 2")), RowY(list, ware), "drag-into.png");
            Say(Store.FindFolder("Warehouse/Floor 2") != null, "a folder is dragged into another one");
            drag(RowY(list, named("Warehouse/Floor 2")), RowY(list, named("Head office")) - Ui.D(14), null);
            Say(Store.FindFolder("Floor 2") != null && list.Items.FindIndex(named("Floor 2")) < list.Items.FindIndex(named("Head office")), "a folder comes back out");
            drag(RowY(list, named("Head office")), RowY(list, named("Head office/Floor 1")), null);
            Say(Store.FindFolder("Head office/Floor 1") != null, "a folder does not go inside itself");
            drag(RowY(list, named("Floor 2")), list.Items.Count * Ui.D(35) + Ui.D(20), null);
            Say(Store.Level("")[Store.Level("").Count - 1] as string == "Floor 2", "below the last row goes to the end");
            JObj top = null;
            foreach (JObj j in Json.ParseObj(File.ReadAllText(Path.Combine(Program.DataDir, "hosts.json"))).Objs("order")) if (j.Str("in") == "") top = j;
            Say(top != null && string.Join("|", top.Strs("items").ToArray()) == string.Join("|", Store.Keys("").ToArray()), "the order is saved");
            drag(RowY(list, named("Floor 2")), RowY(list, named("Head office")), null);

            Predicate<ItemList> panel = delegate(ItemList l) { return l != list && l.Parent is Card; };
            Click(list, Ui.D(120), RowY(list, delegate(object o) { FolderRow r = o as FolderRow; return r != null && r.Path == "Head office"; }));
            ItemList inside = Find<ItemList>(f.Switches, panel);
            Say(inside != null && inside.Items.Count == Store.Hosts.FindAll(delegate(Host h) { return h.Group.StartsWith("Head office"); }).Count, "a folder shows its switches, subfolders included");
            Shot(f, Path.Combine(dir, "clicks-folder.png"));
            f.Switches.ShowSessionFor(lab.Id);
            y = RowY(list, ware);
            Click(list, Ui.D(22), y);
            Say(f.Switches.ActiveSessionHostId == lab.Id, "the arrow does not leave the open switch");
            Click(list, Ui.D(22), RowY(list, ware));
            for (int i = 1; i <= 25; i++) { Host extra = new Host(); extra.Name = "Access " + i.ToString("00"); extra.Kind = "demo"; extra.DemoModel = "C9200L-48P-4X"; extra.Group = "Warehouse"; Store.Hosts.Add(extra); }
            Store.SaveHosts();
            Click(list, Ui.D(120), RowY(list, ware));
            inside = Find<ItemList>(f.Switches, panel);
            Say(inside != null && inside.Total > inside.Height, "a long folder scrolls");
            inside.Offset = 100000;
            Pump(100);
            Say(inside.Offset == inside.Total - inside.Height, "it scrolls to the last switch");
            Shot(f, Path.Combine(dir, "clicks-folder-long.png"));
            Host wanted = (Host)inside.Items[inside.Items.Count - 1];
            Click(inside, inside.Width - Ui.D(154), inside.Height - Ui.D(24));
            Say(f.Switches.ActiveSessionHostId == wanted.Id, "Connect in the folder opens the switch");
            Idle(wanted);
            Sessions.Close(Sessions.For(wanted.Id));
            Store.Hosts.RemoveAll(delegate(Host h) { return h.Name.StartsWith("Access "); });
            Store.Folders.Add("Empty");
            Store.SaveHosts();
            Click(list, Ui.D(120), RowY(list, delegate(object o) { FolderRow r = o as FolderRow; return r != null && r.Path == "Empty"; }));
            Shot(f, Path.Combine(dir, "clicks-folder-empty.png"));
            Say(Find<EmptyState>(f.Switches, delegate(EmptyState x) { return true; }) != null, "an empty folder says so");
            Store.DeleteFolder("Empty");
            Store.SaveHosts();

            Template video = new Template();
            video.Name = "Videosurveillance";
            video.Icon = "videocam";
            video.Body = "description {{equipment}} - {{equipment.code}}{{number}}\nswitchport mode access\nswitchport access vlan 40";
            VarSpec eq = new VarSpec();
            eq.Kind = "list";
            eq.Choices.AddRange(new[] { "Camera = C", "Haut-parleur = HP", "Visiophone = V" });
            VarSpec nb = new VarSpec();
            nb.Kind = "number";
            nb.Min = 1;
            nb.Max = 99;
            nb.Digits = 2;
            video.Specs["equipment"] = eq;
            video.Specs["number"] = nb;
            video.Ask.Add("equipment");
            video.Ask.Add("number");
            video.Defaults["equipment"] = "Camera";
            Store.Templates.Add(video);
            Store.SaveTemplates();
            DialogShot(f, new ValuesForm(video, video.Defaults), Path.Combine(dir, "clicks-values-kinds.png"));
            ValuesForm vf = new ValuesForm(video, video.Defaults);
            vf.StartPosition = FormStartPosition.Manual;
            vf.Location = new Point(-32000 + 10, 10);
            vf.ShowInTaskbar = false;
            vf.Show(f);
            Pump(300);
            ValuesPane vp = Find<ValuesPane>(vf, delegate(ValuesPane x) { return true; });
            TextField numField = Find<TextField>(vp, delegate(TextField x) { return true; });
            Dictionary<string, string> got = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            numField.Text = "150";
            Say(!vp.Read(got), "a number above the maximum is refused");
            numField.Text = "7";
            Say(vp.Read(got) && got["equipment"] == "Camera" && got["number"] == "7", "a list choice and a number are read");
            vf.Close();
            vf.Dispose();
            DialogShot(f, new VarForm("number", nb), Path.Combine(dir, "clicks-var-number.png"));
            using (VarForm lf = new VarForm("equipment", eq))
            {
                CodeBox cb = (CodeBox)AllControls(lf).Find(delegate(Control x) { return x is CodeBox; });
                Say(cb.Text == "Camera = C\nHaut-parleur = HP\nVisiophone = V", "the list dialog shows the choices");
            }
            DialogShot(f, new VarForm("equipment", eq), Path.Combine(dir, "clicks-var-list.png"));
            VarSpec grey = new VarSpec();
            grey.Hint = "Enter the number";
            DialogShot(f, new VarForm("lapi_id", grey), Path.Combine(dir, "clicks-var-text.png"));
            Template lapi = new Template();
            lapi.Name = "LAPI";
            lapi.Body = "description LAPI {{lapi_id}}";
            lapi.Specs["lapi_id"] = grey;
            lapi.Ask.Add("lapi_id");
            DialogShot(f, new ValuesForm(lapi, lapi.Defaults), Path.Combine(dir, "clicks-values-grey.png"));
            string sent = string.Join("|", f.Deploy.Preview(lab, new List<string> { "Gi1/0/20" }, video, got).Script().ToArray());
            Say(sent.StartsWith("configure terminal|interface") && sent.Contains("description Camera - C07"), "the commands can be seen before deploying on a port");
            Form typing = new Form();
            typing.StartPosition = FormStartPosition.Manual;
            typing.Location = new Point(-31000, 10);
            typing.ShowInTaskbar = false;
            CodeBox code = new CodeBox("vlan 10", false);
            code.Dock = DockStyle.Fill;
            typing.Controls.Add(code);
            typing.Show(f);
            Pump(400);
            code.Box.Select(0, 0);
            Native.SendMessage(code.Box.Handle, 0x100, new IntPtr(0x2D), new IntPtr(0x01520001));
            Native.SendMessage(code.Box.Handle, 0x101, new IntPtr(0x2D), IntPtr.Zero);
            foreach (char ch in "no ") Native.SendMessage(code.Box.Handle, 0x102, new IntPtr(ch), IntPtr.Zero);
            Pump(400);
            Say(code.Text == "no vlan 10", "the Insert key does not make typing erase text (" + code.Text + ")");
            typing.Dispose();
            f.SelectTab(2);
            f.Templates.Select(video.Id);
            Pump(400);
            Shot(f, Path.Combine(dir, "clicks-video-template.png"));
            f.SelectTab(1);
            f.Deploy.RunNow(lab, new List<string> { "Gi1/0/20" }, video, got);
            WaitFor(delegate { return DeployPage.Run != null && DeployPage.Run.Done; }, 30000);
            Pump(500);
            f.SelectTab(0);
            f.Switches.ShowSessionFor(lab.Id);
            Pump(1200);
            Idle(lab);
            Say(PortFacts.Of(Sessions.ConfigOf(lab.Id, "Gi1/0/20"), null).Description == "Camera - C07", "the port gets Camera - C07");

            f.Switches.ShowSessionFor(lab.Id);
            Idle(lab);
            Btn off = Find<Btn>(f.Switches.Visual, delegate(Btn b) { return b.Text == L.T("portOff"); });
            Say(off == null, "no port action before a port is picked");
            Faceplate plate = Find<Faceplate>(f.Switches.Visual, delegate(Faceplate p) { return true; });
            Click(plate, Ui.D(18), Ui.D(36));
            Say(f.Switches.Visual.Chosen.Count == 1, "a click picks one port");
            string port = f.Switches.Visual.Chosen[0];
            off = Find<Btn>(f.Switches.Visual, delegate(Btn b) { return b.Text == L.T("portOff"); });
            Click(off, 10, 10);
            Idle(lab);
            Say(Sessions.StatusOf(lab.Id)[port].Status == "disabled" && Sessions.ConfigOf(lab.Id, port).Contains("shutdown"), "Disable turns the port off");
            Shot(f, Path.Combine(dir, "clicks-off.png"));
            Btn on = Find<Btn>(f.Switches.Visual, delegate(Btn b) { return b.Text == L.T("portOn"); });
            Click(on, 10, 10);
            Idle(lab);
            Say(Sessions.StatusOf(lab.Id)[port].Status != "disabled", "Enable turns it on again");
            f.Switches.PortAction(Sessions.For(lab.Id), "trunk", new List<string> { port }, Sessions.StatusOf(lab.Id));
            Idle(lab);
            Say(PortFacts.Of(Sessions.ConfigOf(lab.Id, port), null).Mode == "trunk", "the mode changes to trunk");

            f.Switches.SetView(false);
            Sessions.For(lab.Id).UserSend("conf t\rint " + port + "\rdescription From console\rend\r");
            Pump(900);
            f.Switches.SetView(true);
            Idle(lab);
            Say(PortFacts.Of(Sessions.ConfigOf(lab.Id, port), null).Description == "From console", "console changes show in the visual view");

            Btn deploy = Find<Btn>(f.Switches, delegate(Btn b) { return b.Text == L.T("deploy") && !f.Switches.Visual.Contains(b); });
            Say(deploy != null, "Deploy stays in the toolbar");
            Click(deploy, 10, 10);
            Say(f.Tab == 1, "the toolbar Deploy opens the deploy page");
            Template wifi = Store.Templates.Find(delegate(Template x) { return x.Name == "Wifi-Hotspot"; });
            Dictionary<string, string> v = new Dictionary<string, string>(wifi.Defaults, StringComparer.OrdinalIgnoreCase);
            v["description"] = "Asked value";
            f.HideToast();
            f.Deploy.RunNow(lab, new List<string> { port }, wifi, v);
            WaitFor(delegate { return DeployPage.Run != null && DeployPage.Run.Done; }, 30000);
            Pump(700);
            Say(Find<Toast>(f, delegate(Toast t) { return true; }) == null, "no notification over the results");
            Shot(f, Path.Combine(dir, "clicks-results.png"));
            f.SelectTab(0);
            f.Switches.ShowSessionFor(lab.Id);
            Pump(1200);
            Idle(lab);
            Say(PortFacts.Of(Sessions.ConfigOf(lab.Id, port), null).Description == "Asked value", "the asked value is on the port");

            f.SelectTab(1);
            Btn undo = Find<Btn>(f.Deploy, delegate(Btn b) { return b.Text == L.T("rollback") && b.Visible; });
            Say(undo != null, "Roll back is offered after a deployment");
            if (undo != null) Click(undo, 10, 10);
            WaitFor(delegate { return DeployPage.Run != null && DeployPage.Run.Done; }, 30000);
            Pump(700);
            Shot(f, Path.Combine(dir, "clicks-rollback.png"));
            f.SelectTab(0);
            f.Switches.ShowSessionFor(lab.Id);
            Pump(1200);
            Idle(lab);
            Say(PortFacts.Of(Sessions.ConfigOf(lab.Id, port), null).Description == "From console", "Roll back restores the port");

            Template vlan = Store.Templates.Find(delegate(Template x) { return x.ForSwitch; });
            f.Deploy.Prepare(lab, null, vlan.Id);
            f.SelectTab(1);
            Pump(200);
            Shot(f, Path.Combine(dir, "clicks-switch-1.png"));
            f.Deploy.ShowPortsStep();
            Pump(300);
            Say(Find<Faceplate>(f.Deploy, delegate(Faceplate p) { return p.Selectable && p.Visible; }) == null, "a switch template has no ports to pick");
            Shot(f, Path.Combine(dir, "clicks-switch-2.png"));
            Click(Find<Btn>(f.Deploy, delegate(Btn b) { return b.Text == L.T("deployOnSwitch") && b.Visible; }), 10, 10);
            WaitFor(delegate { return DeployPage.Run != null && DeployPage.Run.Plan.Global && DeployPage.Run.Done; }, 30000);
            Pump(700);
            Shot(f, Path.Combine(dir, "clicks-switch-3.png"));
            Say(DeployPage.Run.Deployer.Entry.Overall == "ok", "the switch template is deployed");
            undo = Find<Btn>(f.Deploy, delegate(Btn b) { return b.Text == L.T("rollback") && b.Visible; });
            Click(undo, 10, 10);
            WaitFor(delegate { return DeployPage.Run.Plan.Undo != null && DeployPage.Run.Done; }, 30000);
            Pump(700);
            Shot(f, Path.Combine(dir, "clicks-switch-4.png"));
            Say(DeployPage.Run.Deployer.Entry.Overall == "ok", "the switch is rolled back");
            f.SelectTab(2);
            f.Templates.Select(vlan.Id);
            Pump(400);
            Shot(f, Path.Combine(dir, "clicks-switch-template.png"));

            wifi.OnePort = true;
            f.Deploy.Prepare(lab, new List<string> { "Gi1/0/1", "Gi1/0/2" }, wifi.Id);
            f.SelectTab(1);
            f.Deploy.ShowPortsStep();
            Pump(300);
            Faceplate pick = Find<Faceplate>(f.Deploy, delegate(Faceplate p) { return p.Selectable; });
            Say(pick.Single && pick.Selected.Count == 0, "a one port template refuses two ports");
            pick.SetSelection(new[] { "Gi1/0/1" });
            Click(pick, Ui.D(18) + Ui.D(42), Ui.D(36));
            Say(pick.Selected.Count == 1 && !pick.Selected.Contains("Gi1/0/1"), "picking another port replaces the first");
            Shot(f, Path.Combine(dir, "clicks-oneport.png"));
            wifi.OnePort = false;
        }

        private static void BrandShots(MainForm f, string dir)
        {
            Host omni = new Host { Name = "SW-OMNI-CORE", Kind = "demo", DemoModel = "OS6860E-48-STACK" };
            foreach (DemoIf di in DemoSwitch.Factory(omni.DemoModel).Ifs) omni.Ports.Add(new PortInfo(di.Name, ""));
            Store.Hosts.Add(omni);
            Template ale = new Template { Name = "Office phone", Body = Brand.Ale8.Starter };
            ale.Defaults["vlan"] = "20";
            ale.Defaults["description"] = "Phone";
            Template cat = new Template { Name = "Printer 9200L", Description = "Printers on the first floor", Body = Brand.Cisco.Starter, Brand = "cisco", Model = "C9200L-48P-4X-STACK" };
            cat.Defaults["vlan"] = "30";
            cat.Defaults["description"] = "Printer";
            Template hw = new Template { Name = "Huawei desk", Body = Brand.Huawei.Starter, ResetFirst = true };
            Store.ReplaceTemplate(ale);
            Store.ReplaceTemplate(cat);
            Store.ReplaceTemplate(hw);
            foreach (string lang in new[] { "en", "fr" })
            {
                L.Lang = Store.Settings.Language = lang;
                Theme.Apply(lang == "en" ? "light" : "dark", "dark");
                f.Rebuild();
                Pump(200);
                string p = Path.Combine(dir, lang + "-");
                f.SelectTab(2);
                foreach (Template t in new[] { ale, cat, hw }) { f.Templates.Select(t.Id); Pump(250); Shot(f, p + "template-" + t.Name.Replace(" ", "") + ".png"); }
                Dropdown made = (Dropdown)AllControls(f.Templates).Find(delegate(Control c) { Dropdown d = c as Dropdown; return d != null && d.Items.Exists(delegate(DropItem i) { return Equals(i.Value, "pick"); }); });
                Say(made.Items.Count >= 14 && (string)made.Value == "", "template brand list");
                f.Deploy.Prepare(omni, new List<string> { "1/1/3" }, cat.Id);
                f.SelectTab(1);
                Pump(250);
                Shot(f, p + "deploy-wrong.png");
                DialogShot(f, new HostDialog(omni), p + "dlg-lab.png");
                DialogShot(f, new MadeForForm(cat.Model, "cisco"), p + "dlg-made.png");
                DialogShot(f, new QuickDeployForm(omni, new List<string> { "1/1/3" }), p + "dlg-quick.png");
                DialogShot(f, new TestedForm(), p + "dlg-tested.png");
                DialogShot(f, new TestedForm { Height = Ui.D(2180) }, p + "dlg-tested-all.png");
            }
            foreach (SwitchModel m in Catalog.Models.FindAll(delegate(SwitchModel x) { return x.Brand != Brand.Cisco; }))
            {
                Form pf = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Size = new Size(Ui.D(1060), Ui.D(430)), BackColor = Theme.P.Surface };
                Faceplate plate = new Faceplate { Dock = DockStyle.Fill, BackColor = Theme.P.Surface };
                pf.Controls.Add(plate);
                plate.SetPorts(DemoSwitch.Factory(m.Id).Ifs.ConvertAll(delegate(DemoIf di) { return new PortInfo(di.Name, ""); }));
                DialogShot(f, pf, Path.Combine(dir, "plate-" + m.Id + ".png"));
            }
            Console.WriteLine("SHOTS done");
        }

        private static void OtherBrandClicks(MainForm f, string dir, int part)
        {
            HashSet<Brand> clicked = new HashSet<Brand>();
            foreach (SwitchModel m in Catalog.Models.FindAll(delegate(SwitchModel x) { return x.Brand != Brand.Cisco && (part < 0 || Array.IndexOf(Brand.All, x.Brand) % 3 == part); }))
            {
                Host h = new Host { Name = m.Hostname, Kind = "demo", DemoModel = m.Id };
                Store.Hosts.Add(h);
                Store.SaveHosts();
                f.SelectTab(0);
                f.Switches.Connect(h);
                WaitFor(delegate { return Sessions.For(h.Id) != null && Sessions.For(h.Id).Visual && Sessions.StatusOf(h.Id).Count > 0; }, 20000);
                Idle(h);
                Session s = Sessions.For(h.Id);
                List<string> ports = Ports.Sorted(DemoSwitch.Factory(m.Id).Ifs.ConvertAll(delegate(DemoIf i) { return i.Name; }));
                Say(s.Visual && Sessions.StatusOf(h.Id).Count == ports.Count, m.Id + " opens in the visual view");
                string one = ports[1];
                if (clicked.Add(m.Brand)) foreach (string what in new[] { "off", "on", "trunk", "access" })
                {
                    f.Switches.PortAction(s, what, new List<string> { one }, Sessions.StatusOf(h.Id));
                    Idle(h);
                    PortStatus st = Sessions.StatusOf(h.Id)[one];
                    PortFacts facts = PortFacts.Of(Sessions.ConfigOf(h.Id, one), st, s.Brand, Sessions.VlansOf(h.Id));
                    Say(what == "off" ? st.Status == "disabled" : what == "on" ? st.Status != "disabled" : facts.Mode == what, m.Id + " " + what + " from the window (" + st.Status + ", " + facts.Mode + ")");
                }
                f.HideToast();
                f.Switches.Visual.SelectPorts(new[] { m.Uplink });
                Pump(400);
                Shot(f, Path.Combine(dir, "clicks-brand-" + m.Id + ".png"));
                f.Switches.SetView(false);
                Pump(400);
                Shot(f, Path.Combine(dir, "clicks-console-" + m.Id + ".png"));
                f.Switches.SetView(true);
                Pump(300);
            }
        }

        private static List<Control> AllControls(Control c)
        {
            List<Control> r = new List<Control>();
            foreach (Control k in c.Controls) { r.Add(k); r.AddRange(AllControls(k)); }
            return r;
        }

        private static TerminalView FindTerm(Control c)
        {
            foreach (Control k in c.Controls)
            {
                if (k is TerminalView) return (TerminalView)k;
                TerminalView t = FindTerm(k);
                if (t != null) return t;
            }
            return null;
        }

        private static void Type(string text, TerminalView tv)
        {
            foreach (char ch in text)
            {
                if (ch == '\r') { Key(tv, 0x0D); continue; }
                SendMessage(tv.Handle, 0x102, (IntPtr)ch, IntPtr.Zero);
                Pump(15);
            }
        }

        private static void Key(TerminalView tv, int vk)
        {
            tv.Focus();
            Message m = Message.Create(tv.Handle, 0x100, (IntPtr)vk, IntPtr.Zero);
            if (!tv.PreProcessMessage(ref m)) SendMessage(tv.Handle, 0x100, (IntPtr)vk, IntPtr.Zero);
            Pump(30);
        }

        private static bool Sound(MainForm f, bool max)
        {
            RECT w;
            Native.GetWindowRect(f.Handle, out w);
            Size outer = new Size(w.Right - w.Left, w.Bottom - w.Top);
            Rectangle work = Screen.FromHandle(f.Handle).WorkingArea;
            Control close = f.Controls[f.Controls.Count - 1];
            foreach (Control c in AllControls(f)) if (c.Name == "close") close = c;
            Rectangle inner = f.RectangleToScreen(f.ClientRectangle);
            Rectangle x = close.RectangleToScreen(close.ClientRectangle);
            bool ok = max ? inner == work && new Rectangle(w.Left, w.Top, outer.Width, outer.Height) == work : inner.Size == outer && inner.Width < work.Width && inner.Height < work.Height;
            ok &= Native.IsZoomed(f.Handle) == max && (f.WindowState == FormWindowState.Maximized) == max;
            ok &= inner.Contains(x);
            if (!ok) Console.WriteLine("      outer " + outer + " inner " + inner + " work " + work + " close " + x + " zoomed " + Native.IsZoomed(f.Handle) + " state " + f.WindowState);
            return ok;
        }

        private static MainForm Open()
        {
            L.Lang = Store.Settings.Language;
            MainForm f = new MainForm(0);
            f.StartPosition = FormStartPosition.Manual;
            f.Show();
            Pump(400);
            return f;
        }

        private static void Held(ItemList l, int x, int y, Keys k)
        {
            ItemList.Held = k;
            Click(l, x, y);
            ItemList.Held = Keys.None;
        }

        private static void Press(Btn b)
        {
            typeof(Btn).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(b, new object[] { EventArgs.Empty });
            Pump(60);
        }

        private static void ManyCheck(string dir, bool fr)
        {
            if (fr) Store.Settings.Language = "fr";
            Theme.Apply(fr ? "dark" : "light", "dark");
            Store.Hosts.Clear();
            Store.Folders.Clear();
            for (int i = 1; i <= 12; i++)
            {
                Host h = new Host();
                h.Name = "Access " + i.ToString("00");
                h.Kind = "demo";
                h.DemoModel = "C9200L-48P-4X";
                h.Password = Secret.Protect("cisco");
                h.Group = i > 8 ? Store.EnsureFolder("Site A") : "";
                Store.Hosts.Add(h);
            }
            Store.EnsureFolder("Site B/Floor 2");
            Store.SaveHosts();
            MainForm f = Open();
            ItemList list = Find<ItemList>(f.Switches, delegate(ItemList l) { return l.CanDrag != null; });
            Predicate<ItemList> panel = delegate(ItemList l) { return l != list && l.Parent is Card; };
            Func<string, int> at = delegate(string n) { return RowY(list, delegate(object o) { Host h = o as Host; FolderRow r = o as FolderRow; return h != null ? h.Name == n : r.Path == n; }); };
            Func<string, Host> host = delegate(string n) { return Store.Hosts.Find(delegate(Host h) { return h.Name == n; }); };
            int x = Ui.D(120);
            Click(list, x, at("Access 01"));
            Held(list, x, at("Access 03"), Keys.Control);
            Held(list, x, at("Access 04"), Keys.Control);
            ItemList shown = Find<ItemList>(f.Switches, panel);
            Say(list.Marked.Count == 3 && shown != null && shown.Items.Count == 3, "Ctrl picks several switches in the list");
            Shot(f, Path.Combine(dir, "many-tree.png"));
            Click(shown, shown.Width - Ui.D(120), Ui.D(28));
            Say(Sessions.All.Count == 0, "no connect while several are picked");
            Held(list, x, at("Access 04"), Keys.Control);
            Say(list.Marked.Count == 2, "Ctrl again removes one");
            Held(list, x, at("Access 06"), Keys.Shift);
            Say(list.Marked.Count >= 3, "Shift picks a range");
            Click(list, x, at("Access 02"));
            Say(list.Marked.Count == 0 && f.Switches.SelectedHostId == host("Access 02").Id, "a plain click goes back to one");
            Held(list, x, at("Access 03"), Keys.Control);
            int from = at("Access 03"), to = at("Site B/Floor 2");
            Mouse(list, 0x201, x, from, 1);
            for (int i = 1; i <= 5; i++) { Mouse(list, 0x200, x, from + (to - from) * i / 5, 1); Pump(20); }
            Mouse(list, 0x202, x, to, 0);
            Pump(100);
            Say(host("Access 02").Group == "Site B/Floor 2" && host("Access 03").Group == "Site B/Floor 2", "dragging one moves all the picked ones");
            Click(list, x, at("Access 02"));
            Held(list, x, at("Access 03"), Keys.Control);
            Press(Find<Btn>(f.Switches, delegate(Btn b) { return b.Text == L.T("delete") && b.Kind == BtnKind.Danger; }));
            Pump(200);
            Say(host("Access 02") == null && host("Access 03") == null && Store.Hosts.Count == 10, "the picked ones are deleted, the others stay");

            Click(list, x, at("Site A"));
            shown = Find<ItemList>(f.Switches, panel);
            Mouse(shown, 0x200, shown.Width - Ui.D(16) - Ui.D(17), Ui.D(28), 0);
            Pump(80);
            Shot(f, Path.Combine(dir, "many-folder.png"));
            Held(shown, x, Ui.D(28), Keys.Control);
            Held(shown, x, Ui.D(28) + Ui.D(58), Keys.Control);
            Say(shown.Marked.Count == 2, "Ctrl picks several in the folder");
            Shot(f, Path.Combine(dir, "many-folder-picked.png"));
            Press(Find<Btn>(f.Switches, delegate(Btn b) { return b.Text == L.T("delete") && b.Kind == BtnKind.Danger; }));
            Pump(200);
            shown = Find<ItemList>(f.Switches, panel);
            Say(Store.Hosts.Count == 8 && shown.Items.Count == 2, "they are deleted from the folder");
            DialogShot(f, new MoveForm(Store.Hosts.GetRange(0, 3)), Path.Combine(dir, "many-move.png"));
            string opened = null;
            System.Windows.Forms.Timer look = new System.Windows.Forms.Timer();
            look.Interval = 200;
            look.Tick += delegate { foreach (Form w in Application.OpenForms) if (w is HostDialog) { opened = "edit"; look.Stop(); w.Close(); return; } };
            look.Start();
            Click(shown, shown.Width - Ui.D(16) - Ui.D(34) - Ui.D(20), Ui.D(28));
            Pump(500);
            look.Dispose();
            Say(opened == "edit", "the pen opens the settings of the switch");

            foreach (Host h in Store.Hosts) f.Switches.Connect(h);
            Pump(300);
            WaitFor(delegate { return Sessions.All.TrueForAll(delegate(Session s) { return s.State == SessionState.Connected && !s.Busy; }); }, 40000);
            Say(Sessions.All.Count == 8, "eight switches are open");
            Shot(f, Path.Combine(dir, "many-tabs.png"));
            Pump(1500);
            System.Diagnostics.Process me = System.Diagnostics.Process.GetCurrentProcess();
            TimeSpan used = me.TotalProcessorTime;
            Pump(4000);
            me.Refresh();
            double cpu = (me.TotalProcessorTime - used).TotalMilliseconds / 4000 * 100;
            Say(cpu < 15, "eight open switches at rest use " + cpu.ToString("0.0") + "% of one core, " + me.WorkingSet64 / 1048576 + " MB");
            SessionStrip strip = Find<SessionStrip>(f.Switches, delegate(SessionStrip q) { return true; });
            Session first = Sessions.All[0], last = Sessions.All[7];
            Say(f.Switches.ActiveSessionHostId == last.Host.Id && strip.Shows(last), "the open tab stays visible when they do not all fit");
            f.Switches.ShowSessionFor(first.Host.Id);
            Pump(200);
            Say(strip.Shows(first), "a hidden tab comes back when it is opened");
            ContextMenuStrip menu = null;
            Mouse(strip, 0x204, strip.TabX(first), Ui.D(20), 2);
            Pump(200);
            menu = SwitchesPage.LastMenu;
            Say(menu != null && menu.Visible && menu.Items[0].Text == L.T("reconnect"), "right click on a tab opens its menu");
            MenuShot(menu, Path.Combine(dir, "many-tab-menu.png"));
            DateTime started = first.Started;
            menu.Items[0].PerformClick();
            menu.Close();
            WaitFor(delegate { return first.Started > started && first.State == SessionState.Connected && !first.Busy; }, 20000);
            Say(first.State == SessionState.Connected && first.Started > started, "Reconnect brings the switch back");
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            last.BeginBusy("test");
            last.Writing = true;
            Btn all = Find<Btn>(f.Switches, delegate(Btn b) { return b.Text == L.T("closeAll"); });
            Press(all);
            long ms = sw.ElapsedMilliseconds;
            Say(Sessions.All.Count == 1 && Sessions.All[0] == last, "Close all keeps a switch being configured, " + ms + " ms");
            last.Writing = false;
            last.EndBusy();
            Press(all);
            Pump(200);
            Say(Sessions.All.Count == 0 && !all.Visible, "Close all closes everything");
            Shot(f, Path.Combine(dir, "many-closed.png"));

            Store.Hosts.Clear();
            for (int i = 0; i < 150; i++) Store.EnsureFolder("Site " + (i / 10) + "/Floor " + i);
            for (int i = 0; i < 2000; i++) { Host h = new Host(); h.Name = "Switch " + i; h.Address = "10.0." + i / 250 + "." + i % 250; h.Group = "Site " + (i % 150 / 10) + "/Floor " + i % 150; Store.Hosts.Add(h); }
            sw = System.Diagnostics.Stopwatch.StartNew();
            Store.SaveHosts();
            long save = sw.ElapsedMilliseconds;
            TextField search = Find<TextField>(f.Switches, delegate(TextField t) { return true; });
            sw = System.Diagnostics.Stopwatch.StartNew();
            search.Text = "Switch 19";
            Pump(1);
            long find = sw.ElapsedMilliseconds;
            Say(save < 400 && find < 400, "2000 switches: save and refresh " + save + " ms, search " + find + " ms");
            f.Close();
            f.Dispose();
        }

        private static void MenuShot(ContextMenuStrip m, string path)
        {
            using (Bitmap b = new Bitmap(m.Width, m.Height)) { m.DrawToBitmap(b, new Rectangle(Point.Empty, m.Size)); b.Save(path); }
        }

        private static void TelnetCheck(string dir, int other)
        {
            Theme.Apply("light", "dark");
            Store.Hosts.Clear();
            string[] names = { "cisco", "console", "linux", "silent", "badlogin", "nopass" };
            Dictionary<string, TelnetBox> boxes = new Dictionary<string, TelnetBox>();
            foreach (string n in names)
            {
                boxes[n] = new TelnetBox(n);
                Store.Hosts.Add(boxes[n].Host(n));
            }
            Store.SaveHosts();
            MainForm f = Open();
            foreach (string n in names)
            {
                Host h = Store.Hosts.Find(delegate(Host q) { return q.Name == n; });
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                f.Switches.Connect(h);
                Session s = Sessions.For(h.Id);
                bool good;
                if (n == "cisco" || n == "console")
                {
                    WaitFor(delegate { return Sessions.StatusOf(h.Id).Count > 0 && !s.Busy; }, 30000);
                    Pump(400);
                    good = s.Visual && s.State == SessionState.Connected && Sessions.StatusOf(h.Id).Count > 0;
                }
                else if (n == "linux" || n == "silent")
                {
                    WaitFor(delegate { return s.NoVisual; }, 30000);
                    Pump(400);
                    good = s.NoVisual && !s.Visual && s.State == SessionState.Connected && FindTerm(f.Switches).Visible;
                }
                else if (n == "badlogin")
                {
                    WaitFor(delegate { return s.NeedsInput && !s.Visual; }, 20000);
                    Pump(300);
                    good = s.NeedsInput && !s.Visual;
                }
                else
                {
                    WaitFor(delegate { return s.State == SessionState.Closed; }, 20000);
                    Pump(300);
                    good = s.State == SessionState.Closed && s.CloseReason == L.T("failOther");
                }
                Say(good, "telnet " + n + ": visual " + s.Visual + ", " + s.State + ", " + (s.CloseReason ?? "no reason") + ", " + sw.ElapsedMilliseconds + " ms");
                Shot(f, Path.Combine(dir, "telnet-" + n + ".png"));
            }
            Session l = Sessions.For(Store.Hosts.Find(delegate(Host q) { return q.Name == "linux"; }).Id);
            l.UserSend("hello\r");
            Pump(500);
            Say(l.Term.Text(l.Term.FirstAbs, l.Term.EndAbs).Contains("you said hello"), "typing works over telnet");
            if (other > 0)
            {
                Host h = new Host();
                h.Name = "other"; h.Kind = "telnet"; h.Address = "localhost"; h.Port = other;
                Store.Hosts.Add(h);
                f.Switches.Connect(h);
                Session s = Sessions.For(h.Id);
                WaitFor(delegate { return s.State == SessionState.Connected; }, 20000);
                s.UserSend("help\r");
                Pump(1500);
                Shot(f, Path.Combine(dir, "telnet-other.png"));
                Say(s.State == SessionState.Connected, "another telnet server");
                Console.WriteLine(s.Term.Text(s.Term.FirstAbs, s.Term.EndAbs));
            }
            while (Sessions.All.Count > 0) Sessions.Close(Sessions.All[0]);
            foreach (TelnetBox b in boxes.Values) b.Dispose();
            f.Close();
            f.Dispose();
        }

        private static void FallbackCheck(string dir, int port)
        {
            Theme.Apply("light", "dark");
            Store.Hosts.Clear();
            string[] names = { "switch", "router", "linux", "badenable", "late", "drop", "refused", "badname" };
            foreach (string n in names)
            {
                Host h = new Host();
                h.Name = n;
                h.Kind = "ssh";
                h.Address = n == "badname" ? "no-such-switch.invalid" : "127.0.0.1";
                h.Port = n == "refused" ? 1 : port;
                h.Username = n;
                h.Password = Secret.Protect("lab123");
                if (n == "switch") h.Enable = Secret.Protect("cisco");
                Store.Hosts.Add(h);
            }
            Store.SaveHosts();
            MainForm f = Open();
            foreach (string n in names)
            {
                Host h = Store.Hosts.Find(delegate(Host q) { return q.Name == n; });
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                f.Switches.Connect(h);
                Session s = Sessions.For(h.Id);
                bool good = false;
                if (n == "switch")
                {
                    WaitFor(delegate { return Sessions.StatusOf(h.Id).Count > 0 && !s.Busy; }, 45000);
                    Pump(400);
                    good = s.Visual && s.State == SessionState.Connected && Sessions.StatusOf(h.Id).Count > 0;
                }
                else if (n == "badenable")
                {
                    WaitFor(delegate { return s.NeedsInput && !s.Visual; }, 20000);
                    Pump(400);
                    bool asked = s.NeedsInput && !s.Visual && !s.Locked;
                    Shot(f, Path.Combine(dir, "fallback-badenable-ask.png"));
                    s.UserSend("cisco\r");
                    WaitFor(delegate { return s.Visual && !s.Busy && Sessions.StatusOf(h.Id).Count > 0; }, 20000);
                    Pump(300);
                    good = asked && s.Visual && Sessions.StatusOf(h.Id).Count > 0;
                }
                else if (n == "router" || n == "linux" || n == "late")
                {
                    WaitFor(delegate { return s.NoVisual; }, 45000);
                    Pump(400);
                    good = s.NoVisual && !s.Visual && s.State == SessionState.Connected && FindTerm(f.Switches) != null && FindTerm(f.Switches).Visible;
                }
                else
                {
                    WaitFor(delegate { return s.State == SessionState.Closed; }, 45000);
                    Pump(400);
                    good = s.State == SessionState.Closed && !string.IsNullOrEmpty(s.CloseReason) && !s.CloseReason.StartsWith("exit");
                }
                Say(good, n + ": visual " + s.Visual + ", " + s.State + ", " + (s.CloseReason ?? "no reason") + ", " + sw.ElapsedMilliseconds + " ms");
                Shot(f, Path.Combine(dir, "fallback-" + n + ".png"));
            }
            Session linux = Sessions.For(Store.Hosts.Find(delegate(Host q) { return q.Name == "linux"; }).Id);
            f.Switches.ShowSessionFor(linux.Host.Id);
            linux.UserSend("hello\r");
            Pump(600);
            Say(linux.Term.Text(linux.Term.FirstAbs, linux.Term.EndAbs).Contains("you said hello"), "the console works on a device that is not Cisco");
            System.Diagnostics.Stopwatch close = System.Diagnostics.Stopwatch.StartNew();
            while (Sessions.All.Count > 0) Sessions.Close(Sessions.All[0]);
            Say(close.ElapsedMilliseconds < 500, "closing real connections does not freeze the window, " + close.ElapsedMilliseconds + " ms");
            f.Close();
            f.Dispose();
        }

        private static void RdpCheck(string dir, int port)
        {
            Store.Settings.WindowW = 1320;
            Store.Settings.WindowH = 840;
            MainForm f = new MainForm(0);
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-32000 + 10, 10);
            f.ShowInTaskbar = false;
            f.Show();
            Pump(300);
            Host h = new Host();
            h.Kind = "rdp"; h.Name = "Test PC"; h.Address = "127.0.0.1"; h.Port = port; h.Username = "test"; h.Password = Secret.Protect("test"); h.RdpWarn = false;
            Host lab = new Host();
            lab.Kind = "demo"; lab.Name = "Lab"; lab.DemoModel = "C9300-48P";
            Host dead = h.Clone();
            dead.Id = "dead"; dead.Name = "Nobody"; dead.Port = 9;
            Store.Hosts.Add(h); Store.Hosts.Add(lab); Store.Hosts.Add(dead);
            Store.SaveHosts();
            if (port == 9) { DeadCheck(f, dir, dead); return; }
            f.Switches.Connect(h);
            Session s = Sessions.For(h.Id);
            WaitFor(delegate { return s.State != SessionState.Connecting; }, 25000);
            Pump(2500);
            Say(s.State == SessionState.Connected, "remote desktop connects (" + s.CloseReason + ")");
            Say(f.Deck.Visible && f.Deck.Bounds == f.Switches.RemoteBounds, "it fills the tab");
            Shot(f, Path.Combine(dir, "rdp-connected.png"));
            f.SelectTab(2);
            Pump(300);
            Say(!f.Deck.Visible && s.State == SessionState.Connected, "hidden on another page, still connected");
            f.SelectTab(0);
            f.Switches.Connect(lab);
            Pump(1500);
            Say(!f.Deck.Visible && s.State == SessionState.Connected, "a switch opens beside it");
            f.Switches.ShowSessionFor(h.Id);
            Theme.Apply(Theme.P.Dark ? "light" : "dark", "dark");
            f.Rebuild();
            Pump(1200);
            Say(f.Deck.Visible && s.State == SessionState.Connected, "still connected after a theme change");
            f.Size = new Size(1200, 760);
            Pump(900);
            Say(f.Deck.Bounds == f.Switches.RemoteBounds && s.State == SessionState.Connected, "follows the window size");
            f.Location = new Point(40, 40);
            f.Deck.For(s).GoFull();
            Pump(2000);
            Say(f.Deck.For(s).IsFull, "goes full screen");
            f.Deck.For(s).LeaveFull();
            Pump(1200);
            Say(!f.Deck.For(s).IsFull && s.State == SessionState.Connected && f.Deck.Bounds == f.Switches.RemoteBounds, "comes back from full screen");
            Shot(f, Path.Combine(dir, "rdp-after-full.png"));
            f.Deck.For(s).Stop();
            Pump(600);
            Say(s.State == SessionState.Closed && !f.Deck.Visible, "disconnects");
            Shot(f, Path.Combine(dir, "rdp-closed.png"));
            Sessions.StartAsync(s);
            WaitFor(delegate { return s.State == SessionState.Connected; }, 20000);
            Pump(800);
            Say(s.State == SessionState.Connected && f.Deck.Visible, "connects again");
            Sessions.Close(s);
            Pump(300);
            Say(Sessions.For(h.Id) == null, "the tab closes");
            Sessions.CloseAll();
            f.Close();
        }

        private static void DeadCheck(MainForm f, string dir, Host dead)
        {
            f.Switches.Connect(dead);
            Session d = Sessions.For("dead");
            WaitFor(delegate { return d.State == SessionState.Closed; }, 40000);
            Pump(500);
            Say(d.State == SessionState.Closed && !string.IsNullOrEmpty(d.CloseReason), "a computer that does not answer: " + d.CloseReason);
            Shot(f, Path.Combine(dir, "rdp-failed.png"));
            Sessions.CloseAll();
            f.Close();
        }

        private static void WindowCheck()
        {
            const int SC_MAXIMIZE = 0xF030, SC_RESTORE = 0xF120, SC_MINIMIZE = 0xF020;
            foreach (int start in new[] { 0, 1, 2 })
            {
                Rectangle work = Screen.PrimaryScreen.WorkingArea;
                Store.Settings.Maximized = start > 0;
                Store.Settings.WindowW = start == 2 ? work.Width : 1100;
                Store.Settings.WindowH = start == 2 ? work.Height : 720;
                MainForm f = new MainForm(0);
                f.Opacity = 0;
                f.ShowInTaskbar = false;
                f.Show();
                Pump(300);
                string name = start == 0 ? "normal" : start == 1 ? "maximized" : "saved too big";
                Say(Sound(f, start > 0), name + ": opens right");
                bool all = true;
                for (int i = 0; i < 6; i++)
                {
                    bool max = f.WindowState != FormWindowState.Maximized;
                    if (i % 2 == 0) f.WindowState = max ? FormWindowState.Maximized : FormWindowState.Normal;
                    else Native.SendMessage(f.Handle, Native.WM_SYSCOMMAND, new IntPtr(max ? SC_MAXIMIZE : SC_RESTORE), IntPtr.Zero);
                    Pump(120);
                    all &= Sound(f, max);
                }
                Say(all, name + ": maximize and restore");
                all = true;
                foreach (bool max in new[] { true, false })
                {
                    f.WindowState = max ? FormWindowState.Maximized : FormWindowState.Normal;
                    Pump(120);
                    Native.SendMessage(f.Handle, Native.WM_SYSCOMMAND, new IntPtr(SC_MINIMIZE), IntPtr.Zero);
                    Pump(120);
                    Native.SendMessage(f.Handle, Native.WM_SYSCOMMAND, new IntPtr(SC_RESTORE), IntPtr.Zero);
                    Pump(200);
                    all &= Sound(f, max);
                }
                Say(all, name + ": minimize and back");
                f.WindowState = FormWindowState.Maximized;
                Pump(100);
                f.Rebuild();
                Pump(200);
                bool kept = Sound(f, true);
                f.WindowState = FormWindowState.Normal;
                Pump(120);
                Say(kept && Sound(f, false), name + ": theme change while maximized");
                f.Close();
                f.Dispose();
            }
        }

        private static void DialogShot(Form owner, Form d, string path)
        {
            d.StartPosition = FormStartPosition.Manual;
            d.Location = new Point(-32000 + 10, 10);
            d.ShowInTaskbar = false;
            d.Show(owner);
            Pump(500);
            d.Refresh();
            using (Bitmap b = new Bitmap(d.Width, d.Height))
            {
                d.DrawToBitmap(b, new Rectangle(0, 0, d.Width, d.Height));
                b.Save(path, ImageFormat.Png);
            }
            d.Close();
            d.Dispose();
        }

        public static void Pump(int ms)
        {
            DateTime end = DateTime.Now.AddMilliseconds(ms);
            while (DateTime.Now < end)
            {
                Application.DoEvents();
                Thread.Sleep(15);
            }
        }

        public static void WaitFor(Func<bool> cond, int ms)
        {
            DateTime end = DateTime.Now.AddMilliseconds(ms);
            while (DateTime.Now < end && !cond()) Pump(50);
        }

        public static void Shot(Form f, string path)
        {
            f.Refresh();
            Pump(120);
            f.Refresh();
            using (Bitmap b = new Bitmap(f.Width, f.Height))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    IntPtr hdc = g.GetHdc();
                    bool ok = PrintWindow(f.Handle, hdc, 2);
                    g.ReleaseHdc(hdc);
                    if (!ok) f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height));
                }
                b.Save(path, ImageFormat.Png);
            }
        }
    }
}

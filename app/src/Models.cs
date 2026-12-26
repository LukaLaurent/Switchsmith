using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Switchsmith
{
    internal sealed class PortInfo
    {
        public string Name = "";
        public string Description = "";

        public PortInfo() { }
        public PortInfo(string name, string description) { Name = name; Description = description ?? ""; }
    }

    internal sealed class Host
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name = "";
        public string Group = "";
        public string Kind = "ssh";
        public string Address = "";
        public int Port = 22;
        public string Username = "";
        public string Password = "";
        public string Enable = "";
        public bool Legacy;
        public string ComPort = "COM1";
        public int Baud = 9600;
        public string DemoModel = "";
        public string Brand = "", Model = "";
        public bool AutoEnable = true, Compression;
        public bool Raw;
        public string KeyFile = "", Kex = "", Cipher = "", Mac = "", HostKey = "";
        public int Timeout = 12, KeepAlive = 30;
        public int DataBits = 8;
        public string Parity = "none", StopBits = "1", Flow = "none";
        public string RdpSize = "fit", RdpSound = "here";
        public bool RdpFull, RdpClipboard = true, RdpDrives, RdpPrinters, RdpAdmin, RdpNla = true, RdpWarn = true;
        public string Notes = "";
        public List<PortInfo> Ports = new List<PortInfo>();
        public bool PortsAsked;
        public DateTime LastConnected = DateTime.MinValue;

        public string Target
        {
            get
            {
                if (Kind == "serial") return ComPort + " " + Baud.ToString(CultureInfo.InvariantCulture);
                if (Kind == "demo") return L.T("demoTarget");
                return Port == DefaultPort(Kind) && !Raw || Port == 0 ? Address : Address + ":" + Port.ToString(CultureInfo.InvariantCulture);
            }
        }

        public static int DefaultPort(string kind) { return kind == "rdp" ? 3389 : kind == "telnet" ? 23 : 22; }

        public bool IsRdp { get { return Kind == "rdp"; } }

        public JObj ToJson()
        {
            JObj o = new JObj();
            o["id"] = Id; o["name"] = Name; o["group"] = Group; o["kind"] = Kind;
            o["address"] = Address; o["port"] = Port; o["username"] = Username;
            o["password"] = Password; o["enable"] = Enable; o["legacy"] = Legacy;
            o["com"] = ComPort; o["baud"] = Baud; o["demo"] = DemoModel; o["brand"] = Brand; o["model"] = Model; o["notes"] = Notes;
            o["autoEnable"] = AutoEnable; o["compression"] = Compression; o["keyFile"] = KeyFile;
            o["kex"] = Kex; o["cipher"] = Cipher; o["mac"] = Mac; o["hostKey"] = HostKey;
            o["timeout"] = Timeout; o["keepAlive"] = KeepAlive;
            o["dataBits"] = DataBits; o["parity"] = Parity; o["stopBits"] = StopBits; o["flow"] = Flow;
            if (Kind == "telnet") o["raw"] = Raw;
            if (IsRdp)
            {
                o["rdpSize"] = RdpSize; o["rdpSound"] = RdpSound; o["rdpFull"] = RdpFull; o["rdpClipboard"] = RdpClipboard;
                o["rdpDrives"] = RdpDrives; o["rdpPrinters"] = RdpPrinters; o["rdpAdmin"] = RdpAdmin; o["rdpNla"] = RdpNla; o["rdpWarn"] = RdpWarn;
            }
            o["portsAsked"] = PortsAsked;
            o["lastConnected"] = LastConnected == DateTime.MinValue ? "" : LastConnected.ToString("o", CultureInfo.InvariantCulture);
            List<object> ports = new List<object>();
            foreach (PortInfo p in Ports)
            {
                JObj j = new JObj();
                j["name"] = p.Name;
                j["description"] = p.Description;
                ports.Add(j);
            }
            o["ports"] = ports;
            return o;
        }

        public static Host FromJson(JObj o)
        {
            Host h = new Host();
            h.Load(o);
            return h;
        }

        public void Load(JObj o)
        {
            Host h = this;
            h.Id = o.Str("id", h.Id); h.Name = o.Str("name"); h.Group = o.Str("group"); h.Kind = o.Str("kind", "ssh");
            h.Address = o.Str("address"); h.Port = o.Int("port", DefaultPort(h.Kind)); h.Raw = h.Kind == "telnet" && o.Bool("raw", false); h.Username = o.Str("username");
            h.Password = o.Str("password"); h.Enable = o.Str("enable"); h.Legacy = o.Bool("legacy", false);
            h.ComPort = o.Str("com", "COM1"); h.Baud = o.Int("baud", 9600); h.DemoModel = o.Str("demo"); h.Brand = o.Str("brand"); h.Model = o.Str("model"); h.Notes = o.Str("notes");
            h.AutoEnable = o.Bool("autoEnable", true); h.Compression = o.Bool("compression", false); h.KeyFile = o.Str("keyFile");
            h.Kex = o.Str("kex"); h.Cipher = o.Str("cipher"); h.Mac = o.Str("mac"); h.HostKey = o.Str("hostKey");
            h.Timeout = Math.Max(3, Math.Min(120, o.Int("timeout", 12))); h.KeepAlive = Math.Max(0, Math.Min(3600, o.Int("keepAlive", 30)));
            h.DataBits = o.Int("dataBits", 8) == 7 ? 7 : 8; h.Parity = o.Str("parity", "none"); h.StopBits = o.Str("stopBits", "1"); h.Flow = o.Str("flow", "none");
            h.RdpSize = o.Str("rdpSize", "fit"); h.RdpSound = o.Str("rdpSound", "here"); h.RdpFull = o.Bool("rdpFull", false); h.RdpClipboard = o.Bool("rdpClipboard", true);
            h.RdpDrives = o.Bool("rdpDrives", false); h.RdpPrinters = o.Bool("rdpPrinters", false); h.RdpAdmin = o.Bool("rdpAdmin", false);
            h.RdpNla = o.Bool("rdpNla", true); h.RdpWarn = o.Bool("rdpWarn", true);
            h.PortsAsked = o.Bool("portsAsked", false);
            h.LastConnected = o.Date("lastConnected");
            h.Ports = new List<PortInfo>();
            foreach (JObj p in o.Objs("ports")) h.Ports.Add(new PortInfo(p.Str("name"), p.Str("description")));
        }

        public Host Clone()
        {
            return FromJson(Json.ParseObj(Json.Write(ToJson())));
        }

        public PortInfo FindPort(string name)
        {
            foreach (PortInfo p in Ports) if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p;
            return null;
        }
    }

    internal sealed class Template
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name = "";
        public string Description = "";
        public int Color;
        public string Icon = "settings_ethernet";
        public string Body = "";
        public bool ResetFirst;
        public string Method = "both";
        public bool OnePort;
        public bool ForSwitch;
        public string Brand = "", Model = "";
        public Dictionary<string, string> Defaults = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> Ask = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, VarSpec> Specs = new Dictionary<string, VarSpec>(StringComparer.OrdinalIgnoreCase);
        public DateTime Modified = DateTime.Now;

        public JObj ToJson()
        {
            JObj o = new JObj();
            o["id"] = Id; o["name"] = Name; o["description"] = Description; o["color"] = Color; o["icon"] = Icon;
            o["body"] = Body; o["resetFirst"] = ResetFirst;
            JObj d = new JObj();
            foreach (KeyValuePair<string, string> kv in Defaults) d[kv.Key] = kv.Value;
            o["defaults"] = d;
            List<object> ask = new List<object>();
            foreach (string a in Ask) ask.Add(a);
            o["ask"] = ask;
            JObj kinds = new JObj();
            foreach (KeyValuePair<string, VarSpec> kv in Specs) if (!kv.Value.Plain) kinds[kv.Key] = kv.Value.ToJson();
            o["kinds"] = kinds;
            o["method"] = Method;
            o["onePort"] = OnePort;
            o["scope"] = ForSwitch ? "switch" : "port";
            if (Brand.Length > 0) o["brand"] = Brand;
            if (Model.Length > 0) o["model"] = Model;
            o["modified"] = Modified.ToString("o", CultureInfo.InvariantCulture);
            return o;
        }

        public static Template FromJson(JObj o)
        {
            Template t = new Template();
            t.Id = o.Str("id", t.Id); t.Name = o.Str("name"); t.Description = o.Str("description");
            t.Color = o.Int("color", 0); t.Icon = o.Str("icon", "settings_ethernet"); t.Body = o.Str("body");
            t.ResetFirst = o.Bool("resetFirst", false);
            foreach (KeyValuePair<string, object> kv in o.Obj("defaults")) t.Defaults[kv.Key] = Convert.ToString(kv.Value, CultureInfo.InvariantCulture);
            foreach (string a in o.Strs("ask")) t.Ask.Add(a);
            foreach (KeyValuePair<string, object> kv in o.Obj("kinds"))
            {
                JObj j = kv.Value as JObj;
                if (j != null) t.Specs[kv.Key] = VarSpec.FromJson(j);
            }
            string method = o.Str("method", "both");
            t.Method = method == "range" || method == "single" ? method : "both";
            t.OnePort = o.Bool("onePort", false);
            t.ForSwitch = o.Str("scope") == "switch";
            t.Brand = o.Str("brand");
            if (t.Brand != "any" && !Array.Exists(Switchsmith.Brand.All, delegate(Brand b) { return b.Id == t.Brand; })) t.Brand = "";
            SwitchModel made = Catalog.Find(o.Str("model"));
            if (made != null && made.Brand.Id == t.Brand) t.Model = made.Id;
            DateTime m = o.Date("modified");
            if (m != DateTime.MinValue) t.Modified = m;
            return t;
        }

        public Template Clone()
        {
            return FromJson(Json.ParseObj(Json.Write(ToJson())));
        }

        public Brand Target
        {
            get { return Brand == "any" ? null : Brand.Length > 0 ? Switchsmith.Brand.Get(Brand) : Switchsmith.Brand.FromCommands(Lines); }
        }

        public string TargetName
        {
            get
            {
                SwitchModel m = Model.Length > 0 ? Catalog.Find(Model) : null;
                Brand b = Target;
                return m != null ? m.Family : b == null ? "" : b.Name;
            }
        }

        public string TargetLabel { get { return Brand.Length == 0 && Target == Switchsmith.Brand.Cisco ? "" : TargetName; } }

        public string WrongFor(Host h)
        {
            Brand want = Target;
            if (h == null || want == null || h.Kind != "demo" && h.Brand.Length == 0) return null;
            Brand have = Switchsmith.Brand.Of(h);
            if (Brand.Length > 0 ? have != want : !have.Understands(want)) return L.F("madeForOther", TargetName, have.Name);
            SwitchModel m = Model.Length > 0 ? Catalog.Find(Model) : null;
            string model = h.Kind == "demo" ? h.DemoModel : h.Model;
            if (m == null || model.Length == 0 || model == m.Id || Catalog.Matches(m, model)) return null;
            return L.F("madeForOther", m.Family, h.Kind == "demo" && Catalog.Find(model) != null ? Catalog.Find(model).Family : model);
        }

        public string ForcedMode
        {
            get
            {
                if (OnePort || Cisco.UsesPort(Body)) return "single";
                return Method == "both" ? null : Method;
            }
        }

        public List<string> AskedVariables
        {
            get { return Cisco.Variables(Body).FindAll(delegate(string v) { return Ask.Contains(v); }); }
        }

        public VarSpec Spec(string name)
        {
            VarSpec s;
            return Specs.TryGetValue(name, out s) ? s : new VarSpec();
        }

        public Dictionary<string, string> Resolve(Dictionary<string, string> values)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(values ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, VarSpec> kv in Specs)
            {
                string v;
                if (!d.TryGetValue(kv.Key, out v)) continue;
                d[kv.Key] = kv.Value.Format(v);
                if (kv.Value.Kind == "list") d[kv.Key + ".code"] = kv.Value.Code(v);
            }
            return d;
        }

        public string MissingValue(Dictionary<string, string> values)
        {
            foreach (string v in Cisco.Variables(Body))
            {
                string val;
                if (!values.TryGetValue(v, out val) || val.Length == 0) return v;
            }
            return null;
        }

        public List<string> Lines
        {
            get
            {
                List<string> r = new List<string>();
                foreach (string raw in Body.Replace("\r", "").Split('\n'))
                {
                    string s = raw.Trim();
                    if (s.Length == 0 || s.StartsWith("!")) continue;
                    r.Add(s);
                }
                return r;
            }
        }
    }

    internal sealed class VarSpec
    {
        public string Kind = "text";
        public List<string> Choices = new List<string>();
        public int? Min, Max;
        public int Digits;
        public string Hint = "";

        public bool Plain { get { return Kind == "text" && Hint.Length == 0; } }

        public JObj ToJson()
        {
            JObj o = new JObj();
            o["kind"] = Kind;
            if (Hint.Length > 0) o["hint"] = Hint;
            if (Kind == "list") o["choices"] = new List<object>(Choices.ToArray());
            if (Kind == "number")
            {
                if (Min.HasValue) o["min"] = Min.Value;
                if (Max.HasValue) o["max"] = Max.Value;
                o["digits"] = Digits;
            }
            return o;
        }

        public static VarSpec FromJson(JObj o)
        {
            VarSpec s = new VarSpec();
            string k = o.Str("kind", "text");
            s.Kind = k == "list" || k == "number" ? k : "text";
            s.Hint = o.Str("hint").Trim();
            foreach (string c in o.Strs("choices")) if (c.Trim().Length > 0) s.Choices.Add(c.Trim());
            if (o.ContainsKey("min")) s.Min = o.Int("min", 0);
            if (o.ContainsKey("max")) s.Max = o.Int("max", 0);
            s.Digits = Math.Max(0, Math.Min(6, o.Int("digits", 0)));
            return s;
        }

        public VarSpec Clone() { return FromJson(Json.ParseObj(Json.Write(ToJson()))); }

        public static string NameOf(string choice)
        {
            int i = choice.IndexOf('=');
            return (i < 0 ? choice : choice.Substring(0, i)).Trim();
        }

        public static string CodeOf(string choice)
        {
            int i = choice.IndexOf('=');
            return i < 0 ? choice.Trim() : choice.Substring(i + 1).Trim();
        }

        public List<string> Names { get { return Choices.ConvertAll(delegate(string c) { return NameOf(c); }); } }

        private string Find(string value)
        {
            return Choices.Find(delegate(string c) { return string.Equals(NameOf(c), (value ?? "").Trim(), StringComparison.CurrentCultureIgnoreCase); });
        }

        public string Check(string value)
        {
            value = (value ?? "").Trim();
            if (value.Length == 0) return null;
            if (Kind == "list") return Find(value) == null ? L.T("notInList") : null;
            if (Kind != "number") return null;
            int n;
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return L.T("numberNeeded");
            if (Min.HasValue && n < Min.Value) return L.F("numberMin", Min.Value);
            if (Max.HasValue && n > Max.Value) return L.F("numberMax", Max.Value);
            return null;
        }

        public string Range
        {
            get
            {
                if (Min.HasValue && Max.HasValue) return L.F("numberRange", Min.Value, Max.Value);
                if (Min.HasValue) return L.F("numberMin", Min.Value);
                if (Max.HasValue) return L.F("numberMax", Max.Value);
                return "";
            }
        }

        public string Format(string value)
        {
            value = (value ?? "").Trim();
            if (Kind == "list") { string c = Find(value); return c == null ? value : NameOf(c); }
            int n;
            if (Kind != "number" || !int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return value;
            string s = Math.Abs(n).ToString(CultureInfo.InvariantCulture);
            if (Digits > 0) s = s.PadLeft(Digits, '0');
            return n < 0 ? "-" + s : s;
        }

        public string Code(string value)
        {
            string c = Find(value);
            return c == null ? (value ?? "").Trim() : CodeOf(c);
        }
    }

    internal sealed class PortResult
    {
        public string Port = "";
        public string Status = "pending";
        public string Message = "";
        public string Before = "";
        public string After = "";
        public string Label = "";
        public bool Touched, Kept;
    }

    internal sealed class HistoryEntry
    {
        public string Id = Guid.NewGuid().ToString("N");
        public DateTime Time = DateTime.Now;
        public string HostId = "", HostName = "", TemplateName = "", Mode = "range", Kind = "deploy";
        public string Commands = "", Transcript = "", Backup = "", Summary = "";
        public bool WroteMemory;
        public bool Stopped;
        public List<string> VlanErrors = new List<string>();
        public bool Global, CanGoBack;
        public SortedDictionary<int, string> VlansBefore, VlansAfter;
        public List<PortResult> Results = new List<PortResult>();

        public int Count(string status)
        {
            int n = 0;
            foreach (PortResult r in Results) if (r.Status == status) n++;
            return n;
        }

        public string Overall
        {
            get
            {
                if (Results.Count == 0) return Stopped ? "stopped" : "failed";
                int ok = Count("ok"), warn = Count("warn"), fail = Count("failed");
                if (fail == 0 && warn == 0 && ok == Results.Count) return "ok";
                if (ok == 0 && warn == 0) return "failed";
                return "warn";
            }
        }

        public JObj ToJson()
        {
            JObj o = new JObj();
            o["id"] = Id; o["time"] = Time.ToString("o", CultureInfo.InvariantCulture); o["hostId"] = HostId; o["host"] = HostName;
            o["template"] = TemplateName; o["mode"] = Mode; o["kind"] = Kind; o["commands"] = Commands; o["transcript"] = Transcript;
            o["backup"] = Backup; o["summary"] = Summary; o["wroteMemory"] = WroteMemory; o["stopped"] = Stopped;
            List<object> rs = new List<object>();
            foreach (PortResult r in Results)
            {
                JObj j = new JObj();
                j["port"] = r.Port; j["status"] = r.Status; j["message"] = r.Message; j["before"] = r.Before; j["after"] = r.After;
                rs.Add(j);
            }
            o["results"] = rs;
            return o;
        }

        public static HistoryEntry FromJson(JObj o)
        {
            HistoryEntry h = new HistoryEntry();
            h.Id = o.Str("id", h.Id); h.Time = o.Date("time"); h.HostId = o.Str("hostId"); h.HostName = o.Str("host");
            h.TemplateName = o.Str("template"); h.Mode = o.Str("mode", "range"); h.Kind = o.Str("kind", "deploy");
            h.Commands = o.Str("commands"); h.Transcript = o.Str("transcript"); h.Backup = o.Str("backup"); h.Summary = o.Str("summary");
            h.WroteMemory = o.Bool("wroteMemory", false); h.Stopped = o.Bool("stopped", false);
            foreach (JObj j in o.Objs("results"))
            {
                PortResult r = new PortResult();
                r.Port = j.Str("port"); r.Status = j.Str("status", "pending"); r.Message = j.Str("message");
                r.Before = j.Str("before"); r.After = j.Str("after");
                h.Results.Add(r);
            }
            return h;
        }
    }

    internal sealed class Settings
    {
        public string Language = "en";
        public string Theme = "system";
        public string TermTheme = "dark";
        public float TermFontSize = 13f;
        public bool CopyOnSelect = true;
        public bool RightClickPaste = true;
        public bool SessionLogs;
        public bool ConfirmDeploy = true;
        public bool CheckBeforeDeploy = true;
        public bool VerifyAfterDeploy = true;
        public bool WriteMemory = true;
        public bool LabV2;
        public string DefaultMode = "range";
        public string DefaultUser = "";
        public int LineDelay = 0;
        public int WindowW, WindowH;
        public bool Maximized;
        public int SidebarW = 280;
        public int MapSize = 1, MapEvery = 30, MapWait = 1000;
        public bool MapNames = true, MapAddress, MapLock, MapPing, MapPort;
        public string MapCableColor = "teal", MapCableKind = "copper", MapTextColor = "auto";
        public int MapTextSize = 1;

        public JObj ToJson()
        {
            JObj o = new JObj();
            o["language"] = Language; o["theme"] = Theme; o["termTheme"] = TermTheme; o["termFont"] = (double)TermFontSize;
            o["copyOnSelect"] = CopyOnSelect; o["rightClickPaste"] = RightClickPaste; o["sessionLogs"] = SessionLogs;
            o["confirmDeploy"] = ConfirmDeploy; o["checkBeforeDeploy"] = CheckBeforeDeploy;
            o["verifyAfterDeploy"] = VerifyAfterDeploy; o["writeMem"] = WriteMemory; o["labV2"] = LabV2; o["defaultMode"] = DefaultMode;
            o["defaultUser"] = DefaultUser; o["lineDelay"] = LineDelay;
            o["windowW"] = WindowW; o["windowH"] = WindowH; o["maximized"] = Maximized; o["sidebarW"] = SidebarW;
            o["mapSize"] = MapSize; o["mapEvery"] = MapEvery; o["mapWait"] = MapWait; o["mapNames"] = MapNames;
            o["mapAddress"] = MapAddress; o["mapLock"] = MapLock; o["mapPing"] = MapPing;
            o["mapCableColor"] = MapCableColor; o["mapCableKind"] = MapCableKind; o["mapTextColor"] = MapTextColor; o["mapTextSize"] = MapTextSize;
            o["mapPort"] = MapPort;
            return o;
        }

        public static Settings FromJson(JObj o)
        {
            Settings s = new Settings();
            if (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr") s.Language = "fr";
            if (o.Count == 0) return s;
            s.Language = o.Str("language", s.Language) == "fr" ? "fr" : "en";
            string t = o.Str("theme", "system");
            s.Theme = t == "light" || t == "dark" ? t : "system";
            string tt = o.Str("termTheme", "dark");
            s.TermTheme = tt == "light" || tt == "theme" ? tt : "dark";
            object fs;
            if (o.TryGetValue("termFont", out fs) && fs is double) s.TermFontSize = (float)Math.Max(10, Math.Min(24, (double)fs));
            s.CopyOnSelect = o.Bool("copyOnSelect", true); s.RightClickPaste = o.Bool("rightClickPaste", true);
            s.ConfirmDeploy = o.Bool("confirmDeploy", true);
            s.CheckBeforeDeploy = o.Bool("checkBeforeDeploy", true);
            s.VerifyAfterDeploy = o.Bool("verifyAfterDeploy", true); s.WriteMemory = o.Bool("writeMem", true); s.LabV2 = o.Bool("labV2", false);
            s.DefaultMode = o.Str("defaultMode", "range") == "single" ? "single" : "range";
            s.DefaultUser = o.Str("defaultUser"); s.LineDelay = Math.Max(0, Math.Min(500, o.Int("lineDelay", 0)));
            s.WindowW = o.Int("windowW", 0); s.WindowH = o.Int("windowH", 0); s.Maximized = o.Bool("maximized", false);
            s.SidebarW = Math.Max(220, Math.Min(480, o.Int("sidebarW", 280)));
            s.MapSize = Math.Max(0, Math.Min(2, o.Int("mapSize", 1)));
            s.MapEvery = Math.Max(10, Math.Min(300, o.Int("mapEvery", 30))); s.MapWait = Math.Max(500, Math.Min(3000, o.Int("mapWait", 1000)));
            s.MapNames = o.Bool("mapNames", true); s.MapAddress = o.Bool("mapAddress", false); s.MapLock = o.Bool("mapLock", false);
            s.MapPing = o.Bool("mapPing", false);
            s.MapCableColor = MapStyle.Color(o.Str("mapCableColor"), "teal"); s.MapCableKind = MapStyle.Kind(o.Str("mapCableKind"));
            s.MapTextColor = MapStyle.Color(o.Str("mapTextColor"), "auto"); s.MapTextSize = Math.Max(0, Math.Min(2, o.Int("mapTextSize", 1)));
            s.MapPort = o.Bool("mapPort", false);
            return s;
        }
    }

    internal static class Secret
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("SwitchDeck.v1");
        private static byte[] key;
        private static readonly HashSet<string> warned = new HashSet<string>();

        private static byte[] Key
        {
            get
            {
                if (key != null) return key;
                string path = Path.Combine(Program.DataDir, "key.bin");
                try
                {
                    if (File.Exists(path))
                    {
                        byte[] k = File.ReadAllBytes(path);
                        if (k.Length == 32) { key = k; return key; }
                    }
                    byte[] fresh = new byte[32];
                    using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(fresh);
                    Directory.CreateDirectory(Program.DataDir);
                    File.WriteAllBytes(path, fresh);
                    key = fresh;
                }
                catch (Exception ex)
                {
                    Log.Error("Secret key: " + ex.Message);
                    key = new byte[32];
                }
                return key;
            }
        }

        public static string Protect(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return "";
            try
            {
                using (Aes aes = Aes.Create())
                {
                    aes.Key = Key;
                    aes.GenerateIV();
                    using (ICryptoTransform enc = aes.CreateEncryptor())
                    {
                        byte[] data = Encoding.UTF8.GetBytes(plain);
                        byte[] cipher = enc.TransformFinalBlock(data, 0, data.Length);
                        byte[] all = new byte[16 + cipher.Length];
                        Buffer.BlockCopy(aes.IV, 0, all, 0, 16);
                        Buffer.BlockCopy(cipher, 0, all, 16, cipher.Length);
                        return "aes:" + Convert.ToBase64String(all);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error("Could not protect a secret: " + ex.Message);
                return "";
            }
        }

        public static string Reveal(string stored)
        {
            if (string.IsNullOrEmpty(stored)) return "";
            try
            {
                if (stored.StartsWith("aes:"))
                {
                    byte[] all = Convert.FromBase64String(stored.Substring(4));
                    using (Aes aes = Aes.Create())
                    {
                        aes.Key = Key;
                        byte[] iv = new byte[16];
                        Buffer.BlockCopy(all, 0, iv, 0, 16);
                        aes.IV = iv;
                        using (ICryptoTransform dec = aes.CreateDecryptor())
                            return Encoding.UTF8.GetString(dec.TransformFinalBlock(all, 16, all.Length - 16));
                    }
                }
                if (stored.StartsWith("dpapi:"))
                {
                    byte[] data = ProtectedData.Unprotect(Convert.FromBase64String(stored.Substring(6)), Entropy, DataProtectionScope.CurrentUser);
                    return Encoding.UTF8.GetString(data);
                }
                return stored;
            }
            catch (Exception ex)
            {
                lock (warned)
                    if (warned.Add(stored)) Log.Warn("A saved password could not be read on this computer, type it again in the switch settings (" + ex.Message + ")");
                return "";
            }
        }

        public static bool Readable(string stored)
        {
            return string.IsNullOrEmpty(stored) || Reveal(stored).Length > 0;
        }
    }

    internal static class Store
    {
        public static Settings Settings = new Settings();
        public static readonly List<Host> Hosts = new List<Host>();
        public static readonly List<string> Folders = new List<string>();
        public static readonly Dictionary<string, List<string>> Order = new Dictionary<string, List<string>>(StringComparer.CurrentCultureIgnoreCase);
        public static readonly HashSet<string> Collapsed = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        public static readonly List<Template> Templates = new List<Template>();
        public static readonly List<HistoryEntry> History = new List<HistoryEntry>();
        public static event Action HostsChanged, TemplatesChanged, HistoryChanged;

        private static string FileOf(string name) { return Path.Combine(Program.DataDir, name); }

        public static void Load()
        {
            Settings = Settings.FromJson(Read("settings.json"));
            L.Lang = Settings.Language;
            bool first = !File.Exists(FileOf("hosts.json"));
            Hosts.Clear();
            Folders.Clear();
            Collapsed.Clear();
            Order.Clear();
            JObj saved = Read("hosts.json");
            foreach (JObj o in saved.Objs("hosts")) Hosts.Add(Host.FromJson(o));
            foreach (string f in saved.Strs("folders")) EnsureFolder(f);
            foreach (string f in saved.Strs("collapsed")) Collapsed.Add(f);
            foreach (Host h in Hosts) h.Group = EnsureFolder(h.Group);
            foreach (JObj o in saved.Objs("order")) Order[o.Str("in")] = o.Strs("items");
            Templates.Clear();
            bool firstTemplates = !File.Exists(FileOf("templates.json"));
            foreach (JObj o in Read("templates.json").Objs("templates")) Templates.Add(Template.FromJson(o));
            History.Clear();
            foreach (JObj o in Read("history.json").Objs("entries")) History.Add(HistoryEntry.FromJson(o));
            if (first || !Settings.LabV2) { Settings.LabV2 = true; SaveHosts(); SaveSettings(); }
            else
            {
                bool changed = false;
                foreach (Host h in Hosts)
                {
                    if (h.Password.StartsWith("dpapi:")) { string p = Secret.Reveal(h.Password); if (p.Length > 0) { h.Password = Secret.Protect(p); changed = true; } }
                    if (h.Enable.StartsWith("dpapi:")) { string p = Secret.Reveal(h.Enable); if (p.Length > 0) { h.Enable = Secret.Protect(p); changed = true; } }
                    if (h.Kind == "demo" && Secret.Reveal(h.Password).Length == 0 && Secret.Reveal(h.Enable).Length == 0) { h.Password = Secret.Protect("cisco"); h.Enable = ""; changed = true; }
                }
                if (changed) SaveHosts();
            }
            Maps.Load();
            if (firstTemplates) { Samples.AddTemplates(); SaveTemplates(); }
        }

        public static bool Restored;
        private static DateTime warnedAt;

        private static JObj Parse(string path)
        {
            for (int i = 0; ; i++)
            {
                try
                {
                    JObj o = Json.ParseObj(File.ReadAllText(path, Encoding.UTF8));
                    if (o.Count == 0) throw new FormatException("Empty file");
                    return o;
                }
                catch (IOException) { if (i >= 4) throw; }
                System.Threading.Thread.Sleep(80);
            }
        }

        public static JObj Read(string name)
        {
            string path = FileOf(name), copy = path + ".bak";
            try
            {
                if (File.Exists(path)) return Parse(path);
                if (!File.Exists(copy)) return new JObj();
            }
            catch (Exception ex)
            {
                Log.Error("Could not read " + name + ": " + ex.Message);
                try { File.Copy(path, path + ".broken-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true); } catch { }
            }
            try
            {
                if (!File.Exists(copy)) return new JObj();
                JObj o = Parse(copy);
                Restored = true;
                Log.Warn("Previous copy of " + name + " used");
                return o;
            }
            catch (Exception ex)
            {
                Log.Error("Could not read the previous copy of " + name + ": " + ex.Message);
                return new JObj();
            }
        }

        public static void Write(string name, object data)
        {
            string path = FileOf(name);
            try
            {
                Directory.CreateDirectory(Program.DataDir);
                string tmp = path + ".tmp";
                string text = Json.Write(data);
                for (int i = 0; ; i++)
                {
                    try
                    {
                        File.WriteAllText(tmp, text, new UTF8Encoding(false));
                        if (File.Exists(path)) File.Replace(tmp, path, path + ".bak", true);
                        else File.Move(tmp, path);
                        return;
                    }
                    catch (Exception ex)
                    {
                        if (i >= 4 || !(ex is IOException || ex is UnauthorizedAccessException)) throw;
                    }
                    System.Threading.Thread.Sleep(60);
                }
            }
            catch (Exception ex)
            {
                Log.Error("Could not save " + name + ": " + ex.Message);
                if ((DateTime.Now - warnedAt).TotalSeconds < 10) return;
                warnedAt = DateTime.Now;
                Sessions.Post(delegate { MainForm.Instance.Notify(L.T("saveFailed"), "error"); });
            }
        }

        public static void SaveSettings() { Write("settings.json", Settings.ToJson()); }

        public static void SaveHosts() { SaveHosts(true); }

        public static void SaveHosts(bool raise)
        {
            JObj o = new JObj();
            List<object> list = new List<object>();
            foreach (Host h in Hosts) list.Add(h.ToJson());
            o["hosts"] = list;
            o["folders"] = Folders.ConvertAll(delegate(string f) { return (object)f; });
            List<object> closed = new List<object>();
            foreach (string f in Collapsed) if (FindFolder(f) != null) closed.Add(f);
            o["collapsed"] = closed;
            List<object> order = new List<object>();
            foreach (string f in new List<string>(Order.Keys))
            {
                if (f.Length > 0 && FindFolder(f) == null) { Order.Remove(f); continue; }
                JObj j = new JObj();
                j["in"] = f;
                j["items"] = Keys(f).ConvertAll(delegate(string k) { return (object)k; });
                order.Add(j);
            }
            if (order.Count > 0) o["order"] = order;
            Write("hosts.json", o);
            Action a = HostsChanged;
            if (raise && a != null) a();
        }

        public static void SaveTemplates()
        {
            JObj o = new JObj();
            List<object> list = new List<object>();
            foreach (Template t in Templates) list.Add(t.ToJson());
            o["templates"] = list;
            Write("templates.json", o);
            Action a = TemplatesChanged;
            if (a != null) a();
        }

        public static void AddHistory(HistoryEntry e)
        {
            History.Insert(0, e);
            while (History.Count > 50) History.RemoveAt(History.Count - 1);
            SaveHistory();
        }

        public static void SaveHistory()
        {
            JObj o = new JObj();
            List<object> list = new List<object>();
            foreach (HistoryEntry e in History) list.Add(e.ToJson());
            o["entries"] = list;
            Write("history.json", o);
            Action a = HistoryChanged;
            if (a != null) a();
        }

        public static Host FindHost(string id)
        {
            foreach (Host h in Hosts) if (h.Id == id) return h;
            return null;
        }

        public static Template FindTemplate(string id)
        {
            foreach (Template t in Templates) if (t.Id == id) return t;
            return null;
        }

        public static void ReplaceHost(Host h)
        {
            for (int i = 0; i < Hosts.Count; i++) if (Hosts[i].Id == h.Id) { Hosts[i] = h; SaveHosts(); return; }
            Hosts.Add(h);
            SaveHosts();
        }

        public static void ReplaceTemplate(Template t)
        {
            for (int i = 0; i < Templates.Count; i++) if (Templates[i].Id == t.Id) { Templates[i] = t; SaveTemplates(); return; }
            Templates.Add(t);
            SaveTemplates();
        }

        public static void KeepCopy(string file)
        {
            string path = Path.Combine(Program.DataDir, file);
            try { if (File.Exists(path)) File.Copy(path, path + ".before-import", true); }
            catch (Exception ex) { Log.Warn("Copy of " + file + ": " + ex.Message); }
        }

        public static string CleanFolder(string name)
        {
            return (name ?? "").Replace('/', '-').Replace('\\', '-').Trim();
        }

        public static string ParentOf(string path)
        {
            int i = (path ?? "").LastIndexOf('/');
            return i < 0 ? "" : path.Substring(0, i);
        }

        public static string LeafOf(string path)
        {
            int i = (path ?? "").LastIndexOf('/');
            return i < 0 ? path ?? "" : path.Substring(i + 1);
        }

        public static string Join(string parent, string name)
        {
            return string.IsNullOrEmpty(parent) ? name : parent + "/" + name;
        }

        public static bool Inside(string path, string folder)
        {
            return string.Equals(path, folder, StringComparison.CurrentCultureIgnoreCase) || path.StartsWith(folder + "/", StringComparison.CurrentCultureIgnoreCase);
        }

        public static string FindFolder(string path)
        {
            foreach (string f in Folders) if (string.Equals(f, path, StringComparison.CurrentCultureIgnoreCase)) return f;
            return null;
        }

        public static string EnsureFolder(string path)
        {
            string built = "";
            foreach (string raw in (path ?? "").Split('/'))
            {
                string part = raw.Trim();
                if (part.Length == 0) continue;
                string next = Join(built, part);
                string known = FindFolder(next);
                if (known == null) { Folders.Add(next); known = next; }
                built = known;
            }
            return built;
        }

        public static List<string> FoldersIn(string parent)
        {
            List<string> r = Folders.FindAll(delegate(string f) { return string.Equals(ParentOf(f), parent, StringComparison.CurrentCultureIgnoreCase); });
            r.Sort(StringComparer.CurrentCultureIgnoreCase);
            return r;
        }

        public static string KeyOf(object item)
        {
            Host h = item as Host;
            return h != null ? h.Id : "/" + LeafOf((string)item);
        }

        private static int Find(List<string> keys, string key)
        {
            return keys.FindIndex(delegate(string k) { return string.Equals(k, key, StringComparison.CurrentCultureIgnoreCase); });
        }

        public static List<object> Level(string parent)
        {
            List<object> r = new List<object>();
            foreach (string f in FoldersIn(parent)) r.Add(f);
            List<Host> hosts = Hosts.FindAll(delegate(Host h) { return string.Equals(h.Group, parent, StringComparison.CurrentCultureIgnoreCase); });
            hosts.Sort(delegate(Host a, Host b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            foreach (Host h in hosts) r.Add(h);
            List<string> order;
            if (!Order.TryGetValue(parent, out order)) return r;
            Dictionary<string, object> left = new Dictionary<string, object>(StringComparer.CurrentCultureIgnoreCase);
            foreach (object o in r) left[KeyOf(o)] = o;
            List<object> placed = new List<object>();
            foreach (string k in order)
            {
                object o;
                if (!left.TryGetValue(k, out o)) continue;
                placed.Add(o);
                left.Remove(k);
            }
            foreach (object o in r) if (left.ContainsKey(KeyOf(o))) placed.Add(o);
            return placed;
        }

        public static List<string> Keys(string parent) { return Level(parent).ConvertAll<string>(KeyOf); }

        public static void Place(string parent, List<string> keys, string beside, bool after)
        {
            List<string> now = Keys(parent), next = new List<string>();
            int at = beside == null ? -1 : Find(now, beside);
            at = at < 0 ? now.Count : after ? at + 1 : at;
            for (int i = 0; i <= now.Count; i++)
            {
                if (i == at) next.AddRange(keys);
                if (i < now.Count && Find(keys, now[i]) < 0) next.Add(now[i]);
            }
            Order[parent] = next;
        }

        private static void RenameOrder(string path, string target)
        {
            List<string> beside;
            if (Order.TryGetValue(ParentOf(path), out beside))
            {
                int i = Find(beside, KeyOf(path));
                if (i >= 0 && string.Equals(ParentOf(path), ParentOf(target), StringComparison.CurrentCultureIgnoreCase)) beside[i] = KeyOf(target);
                else if (i >= 0) beside.RemoveAt(i);
            }
            foreach (string f in new List<string>(Order.Keys))
            {
                if (f.Length == 0 || !Inside(f, path)) continue;
                List<string> items = Order[f];
                Order.Remove(f);
                Order[target + f.Substring(path.Length)] = items;
            }
        }

        public static bool RenameFolder(string path, string target)
        {
            if (path == target) return true;
            if (Inside(target, path) && !string.Equals(target, path, StringComparison.CurrentCultureIgnoreCase)) return false;
            string clash = FindFolder(target);
            if (clash != null && !string.Equals(clash, path, StringComparison.CurrentCultureIgnoreCase)) return false;
            RenameOrder(path, target);
            for (int i = 0; i < Folders.Count; i++) if (Inside(Folders[i], path)) Folders[i] = target + Folders[i].Substring(path.Length);
            foreach (Host h in Hosts) if (h.Group.Length > 0 && Inside(h.Group, path)) h.Group = target + h.Group.Substring(path.Length);
            foreach (string c in new List<string>(Collapsed)) if (Inside(c, path)) { Collapsed.Remove(c); Collapsed.Add(target + c.Substring(path.Length)); }
            Maps.FolderRenamed(path, target);
            return true;
        }

        public static void DeleteFolder(string path)
        {
            string parent = ParentOf(path);
            List<object> inside = Level(path);
            List<string> beside, moved = new List<string>();
            bool arranged = Order.TryGetValue(parent, out beside);
            string key = KeyOf(path);
            int at = arranged ? Find(beside, key) : -1;
            string before = at > 0 ? beside[at - 1] : null;
            if (at >= 0) beside.RemoveAt(at);
            Order.Remove(path);
            Folders.RemoveAll(delegate(string f) { return string.Equals(f, path, StringComparison.CurrentCultureIgnoreCase); });
            Collapsed.Remove(path);
            foreach (object item in inside)
            {
                string child = item as string;
                if (child == null) { ((Host)item).Group = parent; moved.Add(KeyOf(item)); continue; }
                string name = LeafOf(child), target = Join(parent, name);
                int n = 2;
                while (FindFolder(target) != null) target = Join(parent, name + " " + n++);
                RenameFolder(child, target);
                moved.Add(KeyOf(target));
            }
            if (!arranged || at < 0 || moved.Count == 0) return;
            if (before != null) { Place(parent, moved, before, true); return; }
            List<string> rest = Keys(parent).FindAll(delegate(string k) { return Find(moved, k) < 0; });
            Place(parent, moved, rest.Count > 0 ? rest[0] : null, false);
        }

        public static string SafeName(string s)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in s) sb.Append(Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0 || c == ' ' ? '_' : c);
            string r = sb.ToString().Trim('_');
            return r.Length == 0 ? "switch" : r;
        }
    }
}

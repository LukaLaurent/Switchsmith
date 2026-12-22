using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Switchsmith
{
    internal sealed class DeployPlan
    {
        public Host Host;
        public string TemplateName = "";
        public string Mode = "range";
        public bool Reset, Backup, Check, Verify, WriteMemory;
        public string Kind = "deploy";
        public bool Global;
        public HistoryEntry Undo;
        public readonly List<string> Steps = new List<string>();
        public readonly List<string> Ports = new List<string>();
        public readonly SortedDictionary<int, string> Vlans = new SortedDictionary<int, string>();
        public readonly Dictionary<string, List<string>> Lines = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        public static DeployPlan FromTemplate(Host host, Template t, Dictionary<string, string> values, IEnumerable<string> ports, string mode)
        {
            values = t.Resolve(values);
            DeployPlan p = new DeployPlan();
            p.Host = host;
            p.TemplateName = t.Name;
            if (t.ForSwitch)
            {
                p.Global = true;
                p.Mode = "single";
                foreach (string l in t.Lines) p.Steps.Add(Cisco.Render(l, values, ""));
                return p;
            }
            p.Mode = mode;
            p.Reset = t.ResetFirst;
            foreach (string port in Switchsmith.Ports.Sorted(ports))
            {
                List<string> lines = new List<string>();
                foreach (string l in t.Lines) lines.Add(Cisco.Render(l, values, port));
                p.Ports.Add(port);
                p.Lines[port] = lines;
            }
            return p;
        }

        public static DeployPlan ForAction(Host host, string name, IEnumerable<string> ports, params string[] commands)
        {
            DeployPlan p = new DeployPlan();
            p.Host = host;
            p.TemplateName = name;
            p.Kind = "action";
            p.Verify = true;
            foreach (string port in Switchsmith.Ports.Sorted(ports))
            {
                p.Ports.Add(port);
                p.Lines[port] = new List<string>(commands);
            }
            return p;
        }

        public bool Empty { get { return Global ? Steps.Count == 0 : Ports.Count == 0; } }

        public bool Configures
        {
            get { return Steps.Exists(delegate(string s) { return Cisco.Norm(s).StartsWith("conf"); }); }
        }

        public string Dangerous
        {
            get
            {
                return Steps.Find(delegate(string s)
                {
                    string n = Cisco.Norm(s);
                    if (n.StartsWith("do ")) n = n.Substring(3);
                    foreach (string w in new[] { "reload", "erase", "write erase", "wr erase", "delete", "format", "factory-reset" })
                        if (n == w || n.StartsWith(w + " ")) return true;
                    return false;
                });
            }
        }

        public List<KeyValuePair<List<string>, List<string>>> Groups()
        {
            List<KeyValuePair<List<string>, List<string>>> groups = new List<KeyValuePair<List<string>, List<string>>>();
            if (Mode != "range")
            {
                foreach (string port in Ports) groups.Add(new KeyValuePair<List<string>, List<string>>(new List<string> { port }, Lines[port]));
                return groups;
            }
            foreach (string port in Ports)
            {
                List<string> lines = Lines[port];
                string key = string.Join("\n", lines.ToArray());
                bool added = false;
                foreach (KeyValuePair<List<string>, List<string>> g in groups)
                {
                    if (string.Join("\n", g.Value.ToArray()) == key) { g.Key.Add(port); added = true; break; }
                }
                if (!added) groups.Add(new KeyValuePair<List<string>, List<string>>(new List<string> { port }, lines));
            }
            return groups;
        }

        public List<KeyValuePair<string, List<string>>> Blocks()
        {
            List<KeyValuePair<string, List<string>>> blocks = new List<KeyValuePair<string, List<string>>>();
            foreach (KeyValuePair<List<string>, List<string>> g in Groups())
            {
                if (Mode == "range")
                {
                    foreach (string spec in Switchsmith.Ports.RangeCommands(g.Key))
                        blocks.Add(new KeyValuePair<string, List<string>>("range " + spec, g.Value));
                }
                else blocks.Add(new KeyValuePair<string, List<string>>(g.Key[0], g.Value));
            }
            return blocks;
        }

        public List<string> Script()
        {
            List<string> s = new List<string>();
            if (Global)
            {
                s.AddRange(Steps);
                if (WriteMemory) s.Add("write memory");
                return s;
            }
            s.Add("configure terminal");
            foreach (KeyValuePair<int, string> v in Vlans)
            {
                s.Add("vlan " + v.Key.ToString(CultureInfo.InvariantCulture));
                if (v.Value.Length > 0) s.Add(" name " + v.Value);
                s.Add(" exit");
            }
            foreach (KeyValuePair<string, List<string>> b in Blocks())
            {
                if (Reset) s.Add("default interface " + b.Key);
                s.Add("interface " + b.Key);
                foreach (string l in b.Value) s.Add(" " + l);
                s.Add(" exit");
            }
            s.Add("end");
            if (WriteMemory) s.Add("write memory");
            return s;
        }

        public static List<string> BlockPorts(string block)
        {
            if (!block.StartsWith("range ")) return new List<string> { block };
            return Switchsmith.Ports.Expand(block.Substring(6).Replace(" - ", "-").Replace(" , ", ","), null);
        }
    }

    internal sealed class Deployer
    {
        private readonly Session s;
        private readonly DeployPlan plan;
        private const string FlashCopy = "flash:switchsmith-before.cfg";
        private bool inConfig;
        public readonly HistoryEntry Entry = new HistoryEntry();
        public event Action<string> Step;
        public event Action<PortResult> PortChanged;

        public Deployer(Session session, DeployPlan plan)
        {
            s = session;
            this.plan = plan;
            Entry.HostId = plan.Host.Id;
            Entry.HostName = plan.Host.Name;
            Entry.TemplateName = plan.TemplateName;
            Entry.Mode = plan.Mode;
            Entry.Kind = plan.Kind;
            Entry.Commands = string.Join("\n", plan.Script().ToArray());
            Entry.Global = plan.Global;
            for (int i = 0; i < plan.Steps.Count; i++)
            {
                PortResult r = new PortResult();
                r.Port = (i + 1).ToString(CultureInfo.InvariantCulture);
                r.Label = plan.Steps[i];
                Entry.Results.Add(r);
            }
            foreach (string p in plan.Ports)
            {
                PortResult r = new PortResult();
                r.Port = p;
                Entry.Results.Add(r);
            }
        }

        private PortResult Result(string port)
        {
            foreach (PortResult r in Entry.Results) if (string.Equals(r.Port, port, StringComparison.OrdinalIgnoreCase)) return r;
            return null;
        }

        private void Say(string text)
        {
            s.SetStatus(text);
            Action<string> h = Step;
            if (h != null) h(text);
        }

        private void Mark(string port, string status, string message)
        {
            PortResult r = Result(port);
            if (r == null) return;
            r.Status = status;
            if (status == "running") r.Touched = true;
            if (message != null) r.Message = message;
            Action<PortResult> h = PortChanged;
            if (h != null) h(r);
        }

        private static string LongName(string port)
        {
            PortName p = Ports.Parse(port);
            return p == null ? port : p.Long;
        }

        public void Run()
        {
            s.BeginBusy(L.T("deploying"));
            s.Writing = true;
            s.BeginTranscript();
            inConfig = false;
            try
            {
                Say(L.T("stepReady"));
                s.WaitReady(s.State == SessionState.Connected ? 20000 : 120000);
                s.Prepare();
                s.EnsureEnable();

                if (plan.Backup) KeepCopy();
                if (plan.Global)
                {
                    if (plan.Undo != null) Restore();
                    else RunSteps();
                    return;
                }
                if (plan.Check)
                {
                    int i = 0;
                    foreach (string p in plan.Ports)
                    {
                        Say(L.F("stepRead", p, ++i, plan.Ports.Count));
                        Result(p).Before = Cisco.InterfaceBody(s.Run("show running-config interface " + LongName(p), 20000));
                    }
                }

                Say(L.T("stepConfig"));
                string o = s.Run("configure terminal", 10000);
                if (!s.CursorLine.Contains("(config")) throw new InvalidOperationException(Cisco.FirstError(o) ?? L.T("noConfigMode"));
                inConfig = true;

                foreach (KeyValuePair<int, string> v in plan.Vlans)
                {
                    string id = v.Key.ToString(CultureInfo.InvariantCulture);
                    Say(L.F("stepVlan", id));
                    string error = Cisco.FirstError(s.Run("vlan " + id, 10000));
                    if (error == null && v.Value.Length > 0) error = Cisco.FirstError(s.Run("name " + v.Value, 10000));
                    if (s.CursorLine.Contains("(config-vlan"))
                    {
                        string leaving = Cisco.FirstError(s.Run("exit", 10000));
                        if (error == null) error = leaving;
                    }
                    if (error != null) Entry.VlanErrors.Add("VLAN " + id + ": " + error);
                }

                List<KeyValuePair<string, List<string>>> blocks = plan.Blocks();
                int n = 0;
                foreach (KeyValuePair<string, List<string>> b in blocks)
                {
                    n++;
                    List<string> ports = DeployPlan.BlockPorts(b.Key);
                    foreach (string p in ports) Mark(p, "running", null);
                    Say(plan.Mode == "range" ? L.F("stepRange", Ports.Compact(ports), n, blocks.Count) : L.F("stepPort", b.Key, n, blocks.Count));
                    string error = null;
                    if (plan.Reset)
                    {
                        string r = s.Run("default interface " + b.Key, 20000);
                        error = Cisco.FirstError(r);
                    }
                    if (error == null)
                    {
                        string r = s.Run("interface " + b.Key, 10000);
                        error = Cisco.FirstError(r);
                        if (error == null && !s.CursorLine.Contains("(config-if")) error = L.T("noIfMode");
                    }
                    List<string> lineErrors = new List<string>();
                    if (error == null)
                    {
                        foreach (string line in b.Value)
                        {
                            string r = s.Run(line, 15000);
                            string e = Cisco.FirstError(r);
                            if (e != null) lineErrors.Add(line + ": " + e);
                        }
                        s.Run("exit", 5000);
                    }
                    foreach (string p in ports)
                    {
                        if (error != null) Mark(p, "failed", error);
                        else if (lineErrors.Count > 0) Mark(p, "failed", string.Join("\n", lineErrors.ToArray()));
                        else Mark(p, "applied", "");
                    }
                }
                Say(L.T("stepEnd"));
                s.Run("end", 10000);
                inConfig = false;

                if (plan.Verify)
                {
                    int i = 0;
                    foreach (string p in plan.Ports)
                    {
                        PortResult r = Result(p);
                        Say(L.F("stepVerify", p, ++i, plan.Ports.Count));
                        r.After = Cisco.InterfaceBody(s.Run("show running-config interface " + LongName(p), 20000));
                        if (r.Status == "failed") continue;
                        string missing = Cisco.CheckApplied(plan.Lines[p], r.After);
                        if (missing == null) Mark(p, "ok", "");
                        else Mark(p, "warn", L.T("notVisible") + "\n" + missing);
                    }
                }
                else foreach (PortResult r in Entry.Results) if (r.Status == "applied") Mark(r.Port, "ok", "");

                WriteStartup();
            }
            catch (StopException)
            {
                Entry.Stopped = true;
                Entry.Summary = L.T("stopped");
                SafeExit();
            }
            catch (Exception ex)
            {
                Entry.Summary = ex.Message;
                Log.Error("Deploy on " + plan.Host.Name + ": " + ex.Message);
                SafeExit();
            }
            finally
            {
                foreach (PortResult r in Entry.Results)
                {
                    if (r.Status == "pending" || r.Status == "running") Mark(r.Port, "skipped", plan.Global ? "" : Entry.Stopped ? L.T("stopped") : Entry.Summary);
                    else if (r.Status == "applied") Mark(r.Port, "ok", "");
                }
                if (plan.Backup && !plan.Global) Entry.CanGoBack = Entry.Results.Exists(delegate(PortResult r) { return r.Touched && r.Kept; });
                Entry.Transcript = s.EndTranscript();
                Entry.Time = DateTime.Now;
                s.Writing = false;
                s.EndBusy();
                Log.Info("Deploy " + Entry.TemplateName + " on " + Entry.HostName + ": " + Entry.Overall + " (" + plan.Ports.Count + " ports)");
            }
        }

        private void KeepCopy()
        {
            Say(L.T("stepBackup"));
            string running = s.Run("show running-config", 120000);
            ConfigFile all = ConfigFile.Parse(running);
            if (all.Ports.Count == 0) throw new InvalidOperationException(L.T("backupFailed") + ". " + (Cisco.FirstError(running) ?? L.T("noPortsFound")));
            ConfigFile kept = new ConfigFile();
            kept.Host = plan.Host.Name;
            kept.Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            if (!plan.Global)
            {
                foreach (string p in plan.Ports)
                {
                    List<string> lines;
                    if (!all.Ports.TryGetValue(p, out lines)) continue;
                    PortResult r = Result(p);
                    r.Before = string.Join("\n", lines.ToArray());
                    r.Kept = true;
                    kept.Ports[p] = lines;
                }
                Entry.Backup = SaveBackup(kept.Write(null));
                return;
            }
            Entry.VlansBefore = ReadVlans();
            foreach (KeyValuePair<int, string> v in Entry.VlansBefore) kept.Vlans[v.Key] = v.Value;
            Entry.Backup = SaveBackup(kept.Write(running));
            string o = s.Run("copy running-config " + FlashCopy, 120000, true);
            if (o.IndexOf("copied", StringComparison.OrdinalIgnoreCase) >= 0 && Cisco.FirstError(o) == null) Entry.CanGoBack = true;
            else
            {
                Entry.Summary = L.T("noWayBack");
                Log.Warn("Copy to flash on " + plan.Host.Name + ": " + o);
            }
        }

        private SortedDictionary<int, string> ReadVlans()
        {
            ConfigFile f = new ConfigFile();
            f.AddVlans(s.Run("show vlan brief", 30000));
            return f.Vlans;
        }

        private void RunSteps()
        {
            bool failed = false;
            for (int i = 0; i < plan.Steps.Count && !failed; i++)
            {
                PortResult r = Entry.Results[i];
                Mark(r.Port, "running", null);
                Say(L.F("stepCommand", r.Label, i + 1, plan.Steps.Count));
                inConfig = true;
                string o = s.Run(r.Label, 120000, true);
                inConfig = s.CursorLine.Contains("(");
                r.After = o.Trim();
                string error = Cisco.FirstError(o);
                failed = error != null;
                Mark(r.Port, failed ? "failed" : "applied", error ?? "");
            }
            if (inConfig) { s.Run("end", 10000); inConfig = false; }
            if (plan.Backup) Entry.VlansAfter = ReadVlans();
            if (failed) Entry.Summary = (L.T("stoppedAtError") + " " + Entry.Summary).Trim();
            else WriteStartup();
        }

        private void Restore()
        {
            PortResult whole = Entry.Results[0], vlans = Entry.Results[1];
            Mark(whole.Port, "running", null);
            Say(L.T("restoreConfig"));
            string o = s.Run("configure replace " + FlashCopy + " force", 300000, true);
            whole.After = o.Trim();
            bool ok = o.IndexOf("Rollback Done", StringComparison.OrdinalIgnoreCase) >= 0;
            Mark(whole.Port, ok ? "applied" : "failed", ok ? "" : Cisco.FirstError(o) ?? L.T("restoreFailed"));

            Mark(vlans.Port, "running", null);
            Say(L.T("restoreVlans"));
            SortedDictionary<int, string> now = ReadVlans(), before = plan.Undo.VlansBefore, after = plan.Undo.VlansAfter ?? now;
            List<string> lines = new List<string>();
            foreach (KeyValuePair<int, string> v in now)
                if (after.ContainsKey(v.Key) && !before.ContainsKey(v.Key)) lines.Add("no vlan " + v.Key.ToString(CultureInfo.InvariantCulture));
            foreach (KeyValuePair<int, string> v in before)
            {
                string changed, live;
                if (after != now && after.TryGetValue(v.Key, out changed) && changed == v.Value) continue;
                if (now.TryGetValue(v.Key, out live) && live == v.Value) continue;
                lines.Add("vlan " + v.Key.ToString(CultureInfo.InvariantCulture));
                lines.Add("name " + v.Value);
                lines.Add("exit");
            }
            List<string> errors = new List<string>();
            if (lines.Count > 0)
            {
                inConfig = true;
                s.Run("configure terminal", 10000);
                foreach (string l in lines)
                {
                    string e = Cisco.FirstError(s.Run(l, 15000));
                    if (e != null) errors.Add(l + ": " + e);
                }
                s.Run("end", 10000);
                inConfig = false;
            }
            vlans.After = string.Join("\n", lines.ToArray());
            Mark(vlans.Port, errors.Count == 0 ? "applied" : "failed", string.Join("\n", errors.ToArray()));
            if (!ok || errors.Count > 0) { Entry.WroteMemory = false; return; }
            WriteStartup();
            s.Run("delete /force " + FlashCopy, 20000, true);
        }

        private void WriteStartup()
        {
            if (!plan.WriteMemory) return;
            Say(L.T("stepWrite"));
            string w = s.Run("write memory", 120000, true);
            Entry.WroteMemory = w.Contains("[OK]");
            if (!Entry.WroteMemory) Entry.Summary = (Entry.Summary + " " + L.T("writeFailed") + " " + (Cisco.FirstError(w) ?? "")).Trim();
        }

        private void SafeExit()
        {
            if (!inConfig || s.Dropped) return;
            try
            {
                s.RawSend("\x1a");
                System.Threading.Thread.Sleep(300);
            }
            catch { }
        }

        private string SaveBackup(string cfg)
        {
            try
            {
                string dir = Path.Combine(Path.Combine(Program.DataDir, "backups"), Store.SafeName(plan.Host.Name));
                Directory.CreateDirectory(dir);
                foreach (string old in OldBackups(dir)) File.Delete(old);
                string file = Path.Combine(dir, "before-deploy_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture) + ".cfg");
                File.WriteAllText(file, cfg.Replace("\n", "\r\n"), new UTF8Encoding(false));
                return file;
            }
            catch (Exception ex)
            {
                Log.Warn("Backup: " + ex.Message);
                return "";
            }
        }

        private static List<string> OldBackups(string dir)
        {
            List<string> files = new List<string>(Directory.GetFiles(dir, "before-deploy_*.cfg"));
            files.Sort(StringComparer.Ordinal);
            int extra = files.Count - 19;
            return extra > 0 ? files.GetRange(0, extra) : new List<string>();
        }

        public static List<PortStatus> Detect(Session s)
        {
            s.BeginBusy(L.T("detecting"));
            try
            {
                s.WaitReady(s.State == SessionState.Connected ? 20000 : 120000);
                s.Prepare();
                string o = s.Run("show interfaces status", 30000);
                List<PortStatus> list = Cisco.ParseStatus(o);
                if (list.Count == 0) throw new InvalidOperationException(Cisco.FirstError(o) ?? L.T("noPortsFound"));
                return list;
            }
            finally { s.EndBusy(); }
        }

        public static string PortConfig(Session s, List<string> ports)
        {
            s.BeginBusy(L.T("readingConfig"));
            try
            {
                s.WaitReady(20000);
                s.Prepare();
                s.EnsureEnable();
                StringBuilder sb = new StringBuilder();
                foreach (string p in ports)
                {
                    string o = s.Run("show running-config interface " + LongName(p), 20000);
                    string error = Cisco.FirstError(o);
                    if (sb.Length > 0) sb.Append('\n');
                    sb.Append("interface ").Append(LongName(p)).Append('\n');
                    foreach (string l in Cisco.SplitLines(error ?? Cisco.InterfaceBody(o))) sb.Append(' ').Append(l).Append('\n');
                }
                return sb.ToString().TrimEnd('\n');
            }
            finally { s.EndBusy(); }
        }

        public static ConfigFile Read(Session s, out string running)
        {
            s.BeginBusy(L.T("readingConfig"));
            try
            {
                s.WaitReady(s.State == SessionState.Connected ? 20000 : 120000);
                s.Prepare();
                s.EnsureEnable();
                running = s.Run("show running-config", 120000);
                string error = Cisco.FirstError(running);
                ConfigFile f = ConfigFile.Parse(running);
                if (f.Ports.Count == 0) throw new InvalidOperationException(error ?? L.T("noPortsFound"));
                f.AddVlans(s.Run("show vlan brief", 30000));
                f.Host = s.Host.Name;
                f.Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                return f;
            }
            finally { s.EndBusy(); }
        }

        public static DeployPlan RollbackPlan(HistoryEntry e, Host host)
        {
            DeployPlan p = new DeployPlan();
            p.Host = host;
            p.Kind = "rollback";
            p.TemplateName = L.F("rollbackOf", e.TemplateName);
            p.Mode = "single";
            p.WriteMemory = e.WroteMemory;
            if (e.Global)
            {
                p.Global = true;
                p.Undo = e;
                p.Steps.Add(L.T("restoreConfig"));
                p.Steps.Add(L.T("restoreVlans"));
                return p;
            }
            p.Reset = true;
            p.Verify = true;
            foreach (PortResult r in e.Results)
            {
                if (r.Status == "skipped" && !r.Touched) continue;
                if (e.CanGoBack && !r.Kept) continue;
                List<string> lines = new List<string>();
                foreach (string l in Cisco.SplitLines(r.Before)) if (l.Trim().Length > 0) lines.Add(l.Trim());
                p.Ports.Add(r.Port);
                p.Lines[r.Port] = lines;
            }
            return p;
        }
    }
}

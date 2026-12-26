using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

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
        private Brand brand;
        public Brand Brand { get { return brand ?? Brand.Of(Host); } set { brand = value; } }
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
            get { return Brand.Flat || Steps.Exists(delegate(string s) { return Cisco.Norm(s).StartsWith("conf"); }); }
        }

        public string Dangerous
        {
            get
            {
                return Steps.Find(delegate(string s)
                {
                    string n = Cisco.Norm(s);
                    if (n.StartsWith("do ")) n = n.Substring(3);
                    foreach (string w in new[] { "reload", "erase", "write erase", "wr erase", "delete /", "delete flash:", "format", "factory-reset", "reboot", "reset saved-configuration", "boot system", "request system", "unconfigure switch" })
                        if (n == w || n.StartsWith(w + " ") || w.StartsWith("delete ") && n.StartsWith(w)) return true;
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
                    foreach (string spec in Brand.Ranges(g.Key)) blocks.Add(new KeyValuePair<string, List<string>>(spec, g.Value));
                }
                else blocks.Add(new KeyValuePair<string, List<string>>(g.Key[0], g.Value));
            }
            if (Brand.Flat)
                for (int i = 0; i < blocks.Count; i++)
                {
                    string port = blocks[i].Key;
                    blocks[i] = new KeyValuePair<string, List<string>>(port, blocks[i].Value.ConvertAll(delegate(string l) { return l.Replace("{{port}}", port); }));
                }
            return blocks;
        }

        public List<string> Script()
        {
            List<string> s = new List<string>();
            if (Global)
            {
                s.AddRange(Steps);
                if (WriteMemory) s.AddRange(Brand.SaveScript);
                return s;
            }
            s.AddRange(Brand.OpenScript);
            foreach (KeyValuePair<int, string> v in Vlans)
            {
                List<string> lines = Brand.VlanScript(v.Key, v.Value);
                for (int i = 0; i < lines.Count; i++) s.Add((i > 0 ? " " : "") + lines[i]);
            }
            foreach (KeyValuePair<string, List<string>> b in Blocks())
            {
                if (Reset) s.AddRange(Brand.ResetScript(b.Key));
                if (Brand.Flat) { s.AddRange(b.Value); continue; }
                s.Add(Brand.EnterCommand(b.Key));
                foreach (string l in b.Value) s.Add(" " + l);
                s.Add(" " + Brand.LeavePort);
            }
            s.AddRange(Brand.CloseScript);
            if (WriteMemory) s.AddRange(Brand.SaveScript);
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
                plan.Brand = s.Brand;
                Entry.Commands = string.Join("\n", plan.Script().ToArray());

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
                        Result(p).Before = s.Brand.PortLines(s, p);
                    }
                }

                Say(L.T("stepConfig"));
                s.Brand.Open(s);
                inConfig = true;

                foreach (KeyValuePair<int, string> v in plan.Vlans)
                {
                    string id = v.Key.ToString(CultureInfo.InvariantCulture);
                    Say(L.F("stepVlan", id));
                    string error = s.Brand.AddVlan(s, v.Key, v.Value);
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
                    if (plan.Reset) error = s.Brand.Reset(s, b.Key);
                    if (error == null) error = s.Brand.Enter(s, b.Key);
                    List<string> lineErrors = new List<string>();
                    if (error == null)
                    {
                        foreach (string line in b.Value)
                        {
                            string e = s.Brand.Send(s, line);
                            if (e != null) lineErrors.Add(line + ": " + e);
                        }
                        if (!s.Brand.Flat) s.Run(s.Brand.LeavePort, 5000);
                    }
                    foreach (string p in ports)
                    {
                        if (error != null) Mark(p, "failed", error);
                        else if (lineErrors.Count > 0) Mark(p, "failed", string.Join("\n", lineErrors.ToArray()));
                        else Mark(p, "applied", "");
                    }
                }
                Say(L.T("stepEnd"));
                string refused = s.Brand.Close(s);
                inConfig = false;
                if (refused != null)
                {
                    Entry.Summary = refused;
                    foreach (string p in plan.Ports) Mark(p, "failed", refused);
                    return;
                }

                if (plan.Verify)
                {
                    int i = 0;
                    foreach (string p in plan.Ports)
                    {
                        PortResult r = Result(p);
                        Say(L.F("stepVerify", p, ++i, plan.Ports.Count));
                        r.After = s.Brand.PortLines(s, p);
                        if (r.Status == "failed") continue;
                        string missing = s.Brand.Check(s.Brand.Exact(s, plan.Lines[p]), r.After);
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
            string running = s.Brand.Running(s);
            ConfigFile all = ConfigFile.Parse(running);
            s.Brand.AddVlans(s, all);
            if (all.Ports.Count == 0) throw new InvalidOperationException(L.T("backupFailed") + ". " + (s.Brand.FirstError(running) ?? L.T("noPortsFound")));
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
            Entry.VlansBefore = all.Vlans;
            foreach (KeyValuePair<int, string> v in Entry.VlansBefore) kept.Vlans[v.Key] = v.Value;
            Entry.Backup = SaveBackup(kept.Write(running));
            string o;
            if (!s.Brand.CopiesWhole) Entry.Summary = L.F("noWayBackBrand", s.Brand.Name);
            else if (s.Brand.Keep(s, out o)) Entry.CanGoBack = true;
            else
            {
                Entry.Summary = L.T("noWayBack");
                Log.Warn("Copy to flash on " + plan.Host.Name + ": " + o);
            }
        }

        private SortedDictionary<int, string> ReadVlans()
        {
            ConfigFile f = s.Brand.VlansInConfig ? ConfigFile.Parse(s.Brand.Running(s)) : new ConfigFile();
            s.Brand.AddVlans(s, f);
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
                inConfig = s.Brand.InConfig(s.CursorLine);
                r.After = o.Trim();
                string error = s.Brand.FirstError(o);
                failed = error != null;
                Mark(r.Port, failed ? "failed" : "applied", error ?? "");
            }
            string refused = null;
            if (inConfig)
            {
                if (failed) s.Brand.GiveUp(s);
                else refused = s.Brand.Close(s);
                inConfig = false;
            }
            if (refused != null)
            {
                failed = true;
                Mark(Entry.Results[plan.Steps.Count - 1].Port, "failed", refused);
            }
            if (plan.Backup) Entry.VlansAfter = ReadVlans();
            if (failed) Entry.Summary = (L.T("stoppedAtError") + " " + Entry.Summary).Trim();
            else WriteStartup();
        }

        private void Restore()
        {
            PortResult whole = Entry.Results[0], vlans = Entry.Results[1];
            Mark(whole.Port, "running", null);
            Say(L.T("restoreConfig"));
            string o;
            bool ok = s.Brand.Restore(s, plan.Undo.Backup, out o);
            whole.After = o.Trim();
            Mark(whole.Port, ok ? "applied" : "failed", ok ? "" : s.Brand.FirstError(o) ?? L.T("restoreFailed"));

            Mark(vlans.Port, "running", null);
            Say(L.T("restoreVlans"));
            SortedDictionary<int, string> now = ReadVlans(), before = plan.Undo.VlansBefore, after = plan.Undo.VlansAfter ?? now;
            List<string> lines = new List<string>();
            foreach (KeyValuePair<int, string> v in now)
                if (after.ContainsKey(v.Key) && !before.ContainsKey(v.Key)) lines.Add(s.Brand.RemoveVlan(v.Key));
            foreach (KeyValuePair<int, string> v in before)
            {
                string changed, live;
                if (after != now && after.TryGetValue(v.Key, out changed) && changed == v.Value) continue;
                if (now.TryGetValue(v.Key, out live) && live == v.Value) continue;
                lines.AddRange(s.Brand.VlanScript(v.Key, v.Value));
            }
            List<string> errors = new List<string>();
            if (lines.Count > 0)
            {
                inConfig = true;
                s.Brand.Open(s);
                foreach (string l in lines)
                {
                    string e = s.Brand.FirstError(s.Run(l, 15000));
                    if (e != null) errors.Add(l + ": " + e);
                }
                string refused = s.Brand.Close(s);
                if (refused != null) errors.Add(refused);
                inConfig = false;
            }
            vlans.After = string.Join("\n", lines.ToArray());
            Mark(vlans.Port, errors.Count == 0 ? "applied" : "failed", string.Join("\n", errors.ToArray()));
            if (!ok || errors.Count > 0) { Entry.WroteMemory = false; return; }
            WriteStartup();
            s.Brand.DropCopy(s);
        }

        private void WriteStartup()
        {
            if (!plan.WriteMemory) return;
            Say(L.T("stepWrite"));
            string w;
            Entry.WroteMemory = s.Brand.Save(s, out w);
            if (!Entry.WroteMemory) Entry.Summary = (Entry.Summary + " " + L.T("writeFailed") + " " + (s.Brand.FirstError(w) ?? "")).Trim();
        }

        private void SafeExit()
        {
            if (!inConfig || s.Dropped || s.Brand.Escape.Length == 0) return;
            try
            {
                s.RawSend(s.Brand.Escape);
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
                return s.Brand.Status(s);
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
                    string error;
                    string body = s.Brand.PortLines(s, p, out error);
                    if (sb.Length > 0) sb.Append('\n');
                    if (!s.Brand.Flat) sb.Append("interface ").Append(LongName(p)).Append('\n');
                    foreach (string l in Cisco.SplitLines(error ?? body)) sb.Append(s.Brand.Flat ? "" : " ").Append(l).Append('\n');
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
                running = s.Brand.Running(s);
                string error = s.Brand.FirstError(running);
                ConfigFile f = ConfigFile.Parse(running);
                s.Brand.AddVlans(s, f);
                if (f.Ports.Count == 0) throw new InvalidOperationException(error ?? L.T("noPortsFound"));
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
                p.Lines[r.Port] = Brand.Of(host).BackLines(lines);
            }
            return p;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed partial class SwitchesPage
    {
        private void Work(Session s, string failTitle, Action job)
        {
            Thread t = new Thread(delegate()
            {
                try { job(); }
                catch (StopException) { Sessions.Post(delegate { main.Notify(L.T("stopped"), "warn"); }); }
                catch (Exception ex)
                {
                    Log.Warn(failTitle + " on " + s.Host.Name + ": " + ex.Message);
                    Sessions.Post(delegate { Dialogs.Problem(main, failTitle, ex.Message); });
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private Session Ready(Host h)
        {
            Session s = Sessions.For(h.Id);
            if (s == null || s.State == SessionState.Closed)
            {
                Connect(h);
                return Sessions.For(h.Id);
            }
            if (s.Busy) { main.Notify(L.T("busyWait"), "warn"); return null; }
            return s;
        }

        public bool LoadStatus(Session s, Action<string> done)
        {
            if (s.Busy) return false;
            Sessions.Stale.Remove(s.Host.Id);
            Thread t = new Thread(delegate()
            {
                string error = null;
                List<PortStatus> found = null;
                try { found = Deployer.Detect(s); }
                catch (StopException ex) { error = ex.Message; }
                catch (Exception ex) { error = ex.Message; Log.Warn("Port status on " + s.Host.Name + ": " + ex.Message); }
                Sessions.Post(delegate
                {
                    if (found == null) return;
                    Sessions.SaveStatus(s.Host.Id, found);
                    Host h = Store.FindHost(s.Host.Id);
                    if (h != null && h.Ports.Count == 0) ApplyDetected(h.Id, found, false);
                    if (visual != null && active == s) visual.Sync();
                });
                ConfigFile config = null;
                string running;
                if (found != null && (s.Host.AutoEnable || !Cisco.NeedsEnable(s.CursorLine)))
                {
                    try { config = Deployer.Read(s, out running); }
                    catch (StopException) { }
                    catch (Exception ex) { Log.Warn("Port configuration on " + s.Host.Name + ": " + ex.Message); }
                }
                Sessions.Post(delegate
                {
                    if (found != null) Sessions.Configs[s.Host.Id] = config;
                    done(error);
                });
            });
            t.IsBackground = true;
            t.Start();
            return true;
        }

        public void PortAction(Session s, string what, List<string> ports, Dictionary<string, PortStatus> status)
        {
            if (s.Busy) { main.Notify(L.T("busyWait"), "warn"); return; }
            string where = ports.Count == 1 ? ports[0] : L.F("portsShort", ports.Count);
            PortStatus one = null;
            if (ports.Count == 1) status.TryGetValue(ports[0], out one);
            DeployPlan plan;
            if (what == "on") plan = Act(s, L.T("portOn"), ports, status, "on", "");
            else if (what == "desc")
            {
                List<string> known = ports.Count == 1 ? Sessions.ConfigOf(s.Host.Id, ports[0]) : null;
                if (known != null) Describe(s, ports, where, Facts(s, ports[0], status).Description);
                else if (one != null && one.Name.Length >= 16 && !Program.Rendering)
                {
                    Work(s, L.T("portDesc"), delegate
                    {
                        string old = one.Name;
                        string now = PortFacts.Of(Cisco.SplitLines(Deployer.PortConfig(s, ports)), one, s.Brand, null).Description;
                        if (now.Length > 0) old = now;
                        Sessions.Post(delegate { Describe(s, ports, where, old); });
                    });
                }
                else Describe(s, ports, where, one == null ? "" : one.Name);
                return;
            }
            else if (what == "vlan")
            {
                int v;
                bool trunk = ports.TrueForAll(delegate(string p) { return Facts(s, p, status).Mode == "trunk"; });
                if (trunk) { AllowVlans(s, ports, where, status); return; }
                string old = one != null && int.TryParse(one.Vlan, out v) ? one.Vlan : "";
                string text = Dialogs.Input(main, L.F("vlanOf", where), L.T("vlanHint"), old, "lan");
                if (text == null) return;
                if (!int.TryParse(text, out v) || v < 1 || v > 4094) { main.Notify(L.T("vlanBad"), "warn"); return; }
                plan = Act(s, "VLAN " + v, ports, status, "vlan", v.ToString());
            }
            else if (what == "access" || what == "trunk")
            {
                if (!SureOnTrunk(s, ports, where, status)) return;
                plan = Act(s, L.T("fieldMode") + " " + what, ports, status, what, "");
            }
            else
            {
                bool off = what == "off";
                if (!Program.Rendering && !Dialogs.Ask(main, L.F(off ? "offTitle" : "restartTitle", where), L.T(off ? "offText" : "restartText"), L.T(off ? "portOff" : "portRestart"), L.T("cancel"), off ? "power_off" : "restart_alt", true)) return;
                plan = Act(s, L.T(off ? "portOff" : "portRestart"), ports, status, off ? "off" : "restart", "");
                plan.Verify = off;
            }
            plan.WriteMemory = Store.Settings.WriteMemory && what != "restart";
            RunPlan(s, plan, L.F("actionDone", plan.TemplateName, where));
        }

        private static PortFacts Facts(Session s, string port, Dictionary<string, PortStatus> status)
        {
            PortStatus st;
            status.TryGetValue(port, out st);
            return PortFacts.Of(Sessions.ConfigOf(s.Host.Id, port), st, s.Brand, Sessions.VlansOf(s.Host.Id));
        }

        private static DeployPlan Act(Session s, string name, List<string> ports, Dictionary<string, PortStatus> status, string what, string value)
        {
            DeployPlan plan = DeployPlan.ForAction(s.Host, name, ports);
            foreach (string p in plan.Ports) plan.Lines[p] = s.Brand.Action(what, value, status == null || Sessions.ConfigOf(s.Host.Id, p) == null ? null : Facts(s, p, status));
            return plan;
        }

        private bool SureOnTrunk(Session s, List<string> ports, string where, Dictionary<string, PortStatus> status)
        {
            bool uplink = ports.Exists(delegate(string p)
            {
                PortStatus st;
                return status.TryGetValue(p, out st) && st.Status == "connected" && Facts(s, p, status).Mode == "trunk";
            });
            return !uplink || Program.Rendering || Dialogs.Ask(main, L.F("trunkTitle", where), L.T("trunkText"), L.T("continue"), L.T("cancel"), "lan", true);
        }

        private void AllowVlans(Session s, List<string> ports, string where, Dictionary<string, PortStatus> status)
        {
            string old = ports.Count == 1 ? Facts(s, ports[0], status).Vlan : "";
            string text = Dialogs.Input(main, L.F("allowedOf", where), L.T("allowedHint"), old, "lan");
            if (text == null) return;
            text = text.Replace(" ", "").ToLowerInvariant();
            if (text != "all" && (!System.Text.RegularExpressions.Regex.IsMatch(text, @"^\d+(-\d+)?(,\d+(-\d+)?)*$") || ConfigFile.VlanList(text).Count == 0)) { main.Notify(L.T("allowedBad"), "warn"); return; }
            if (!SureOnTrunk(s, ports, where, status)) return;
            DeployPlan plan = Act(s, L.T("allowedVlans"), ports, status, "allowed", text);
            plan.WriteMemory = Store.Settings.WriteMemory;
            RunPlan(s, plan, L.F("actionDone", plan.TemplateName, where));
        }

        private void Describe(Session s, List<string> ports, string where, string old)
        {
            string text = Dialogs.Input(main, L.F("descriptionOf", where), L.T("portDescHint"), old, "edit");
            if (text == null) return;
            DeployPlan plan = Act(s, L.T("portDesc"), ports, null, "desc", text.Trim());
            plan.WriteMemory = Store.Settings.WriteMemory;
            RunPlan(s, plan, L.F("actionDone", plan.TemplateName, where));
        }

        private void RunPlan(Session s, DeployPlan plan, string success)
        {
            Work(s, plan.TemplateName, delegate
            {
                Deployer d = new Deployer(s, plan);
                d.Run();
                List<PortStatus> found = null;
                if (s.State == SessionState.Connected && !d.Entry.Stopped)
                {
                    try { found = Deployer.Detect(s); }
                    catch (Exception ex) { Log.Warn("Port status on " + s.Host.Name + ": " + ex.Message); }
                }
                Sessions.Post(delegate
                {
                    if (found != null) Sessions.SaveStatus(s.Host.Id, found);
                    if (plan.Verify) Sessions.SaveResults(s.Host.Id, d.Entry);
                    if (visual != null && active == s) visual.Sync();
                    if (plan.Kind == "import" && plan.Ports.Count > 0) { Store.AddHistory(d.Entry); main.Deploy.SessionsChanged(); }
                    string problems = Problems(d.Entry);
                    if (problems.Length == 0) main.Notify(success, "ok");
                    else Dialogs.Problem(main, L.T("actionProblem"), problems);
                });
            });
        }

        internal static string Problems(HistoryEntry e)
        {
            List<string> r = new List<string>();
            if (e.Summary.Length > 0) r.Add(e.Summary);
            r.AddRange(e.VlanErrors);
            List<PortResult> bad = e.Results.FindAll(delegate(PortResult p) { return p.Status != "ok"; });
            for (int i = 0; i < bad.Count && i < 8; i++)
                r.Add(bad[i].Port + ": " + (bad[i].Message.Length > 0 ? bad[i].Message.Replace("\n", "  ") : L.ResultText(bad[i].Status)));
            if (bad.Count > 8) r.Add(L.F("andMore", bad.Count - 8));
            return string.Join("\n", r.ToArray());
        }

        public void DeployOn(Session s, List<string> ports)
        {
            if (s.Busy) { main.Notify(L.T("busyWait"), "warn"); return; }
            Host h = Store.FindHost(s.Host.Id);
            if (h == null || ports.Count == 0) return;
            using (QuickDeployForm f = new QuickDeployForm(h, ports))
            {
                if (f.ShowDialog(main) != DialogResult.OK) return;
                main.SelectTab(1);
                main.Deploy.RunNow(h, ports, f.Template, f.Values);
            }
        }

        public void Backup(Host h)
        {
            if (h == null) return;
            string choice;
            using (BackupForm f = new BackupForm(h))
            {
                if (f.ShowDialog(main) != DialogResult.OK || f.Choice == null) return;
                choice = f.Choice;
            }
            string file;
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = L.T("configFiles") + " (*.cfg)|*.cfg|" + L.T("textFiles") + " (*.txt)|*.txt";
                d.FileName = Store.SafeName(h.Name) + "_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm") + (choice == "full" ? "_full" : "") + ".cfg";
                if (d.ShowDialog(main) != DialogResult.OK) return;
                file = d.FileName;
            }
            Session s = Ready(h);
            if (s == null) return;
            Work(s, L.T("backupFailed"), delegate
            {
                string running;
                ConfigFile c = Deployer.Read(s, out running);
                File.WriteAllText(file, c.Write(choice == "full" ? running : null).Replace("\n", "\r\n"), new UTF8Encoding(false));
                Log.Info("Backup of " + s.Host.Name + ": " + c.Ports.Count + " ports, " + c.Vlans.Count + " VLANs");
                Sessions.Post(delegate { main.Notify(L.F("backupDone", c.Ports.Count, c.Vlans.Count), "ok"); });
            });
        }

        public void ImportConfig(Host h)
        {
            if (h == null) return;
            ConfigFile file;
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = L.T("configFiles") + " (*.cfg;*.txt)|*.cfg;*.txt|" + L.T("allFiles") + " (*.*)|*.*";
                if (d.ShowDialog(main) != DialogResult.OK) return;
                try
                {
                    if (new FileInfo(d.FileName).Length > 8 * 1024 * 1024) throw new InvalidOperationException(L.T("importEmpty"));
                    file = ConfigFile.Parse(File.ReadAllText(d.FileName));
                    if (file.Ports.Count == 0 && file.Vlans.Count == 0) throw new InvalidOperationException(L.T("importEmpty"));
                }
                catch (Exception ex) { Dialogs.Problem(main, L.T("importFailed"), ex.Message); return; }
            }
            Session s = Ready(h);
            if (s == null) return;
            Work(s, L.T("importConfig"), delegate
            {
                string running;
                ConfigFile now = Deployer.Read(s, out running);
                List<PortStatus> status = Deployer.Detect(s);
                ConfigDiff diff = file.Against(now);
                Sessions.Post(delegate
                {
                    Sessions.SaveStatus(s.Host.Id, status);
                    Sessions.Configs[s.Host.Id] = now;
                    using (ImportForm f = new ImportForm(s.Host, file, diff, status))
                    {
                        if (f.ShowDialog(main) != DialogResult.OK) return;
                        DeployPlan plan = f.Plan();
                        RunPlan(s, plan, L.F("importDone", plan.Ports.Count, plan.Vlans.Count));
                    }
                });
            });
        }
    }
}

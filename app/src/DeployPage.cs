using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class DeployState
    {
        public string HostId, TemplateId, Mode;
        public List<string> Ports = new List<string>();
        public bool Write;
        public int Step;
        public Dictionary<string, string> Answers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    internal sealed class DeployRun
    {
        public Deployer Deployer;
        public DeployPlan Plan;
        public Session Session;
        public string Step = "";
        public volatile bool Done;
        public string Error;
        public readonly Dictionary<string, string> Status = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public readonly object Gate = new object();
        public int Version;
    }

    internal sealed class DeployPage : Pane, IPage
    {
        public static DeployRun Run;
        private readonly MainForm main;
        private readonly StepBar steps;
        private int step;

        private readonly Card setup;
        private readonly Dropdown hostPick, templatePick;
        private readonly Label hostState, templateInfo, modeHint;
        private readonly Segmented mode;
        private readonly Check optWrite;
        private readonly Btn continueBtn, advBtn;
        private bool advanced;

        private readonly Card portsCard;
        private readonly TextField selText;
        private readonly Btn allBtn, noneBtn, backBtn, commandsBtn, deployBtn;
        private readonly Faceplate plate;
        private readonly ScrollPanel plateScroll;
        private readonly EmptyState noPorts;
        private readonly CodeBox script;
        private readonly Btn undoBtn;

        private readonly Card resultsCard;
        private readonly Bar progress;
        private readonly Label stepLabel;
        private readonly ItemList results;
        private readonly Btn stopBtn, okBtn;
        private readonly Segmented resultView;
        private readonly Faceplate resultPlate;
        private readonly ScrollPanel resultScroll;
        private readonly Label legend;

        private readonly System.Windows.Forms.Timer poll;
        private int seenVersion = -1;
        private bool syncing;
        private Host host;
        private Template template;
        private int wantedMode;
        private readonly Dictionary<string, string> answers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private bool finishedShown;

        public DeployPage(MainForm main)
        {
            this.main = main;
            Palette p = Theme.P;
            BackColor = p.Bg;

            steps = new StepBar(new[] { L.T("stepSetup"), L.T("stepPorts"), L.T("stepResults") });
            Controls.Add(steps);

            setup = new Card();
            setup.Title = L.T("setupTitle");
            setup.Icon = "tune";
            Controls.Add(setup);
            setup.Controls.Add(Caption("lblSwitch", L.T("fieldSwitch")));
            hostPick = new Dropdown();
            hostPick.Placeholder = L.T("pickSwitch");
            hostPick.Changed += delegate { SetHost(Store.FindHost(hostPick.Value as string)); };
            setup.Controls.Add(hostPick);
            hostState = Ui.Label("", Fonts.Body(12.5f * Ui.Sc), p.Muted);
            setup.Controls.Add(hostState);
            setup.Controls.Add(Caption("lblTemplate", L.T("fieldTemplate")));
            templatePick = new Dropdown();
            templatePick.Placeholder = L.T("pickTemplate");
            templatePick.Changed += delegate { SetTemplate(Store.FindTemplate(templatePick.Value as string)); };
            setup.Controls.Add(templatePick);
            templateInfo = Ui.Label("", Fonts.Body(12.5f * Ui.Sc), p.Muted);
            templateInfo.AutoSize = false;
            templateInfo.AutoEllipsis = true;
            setup.Controls.Add(templateInfo);
            setup.Controls.Add(Caption("lblMode", L.T("modeTitle")));
            mode = new Segmented(new[] { L.T("modeRange"), L.T("modeSingle") }, new[] { "select_all", "format_list_numbered" }, Store.Settings.DefaultMode == "single" ? 1 : 0);
            mode.Stretch = true;
            wantedMode = mode.SelectedIndex;
            mode.Changed += delegate { wantedMode = mode.SelectedIndex; ApplyMode(); };
            setup.Controls.Add(mode);
            modeHint = Ui.Label("", Fonts.Body(12.5f * Ui.Sc), p.Muted);
            modeHint.AutoSize = false;
            setup.Controls.Add(modeHint);
            optWrite = new Check(L.T("optWrite"), Store.Settings.WriteMemory);
            Tips.Set(optWrite, L.T("optWriteTip"));
            setup.Controls.Add(optWrite);
            advBtn = new Btn(L.T("advancedOptions"), "expand_more", BtnKind.Ghost, delegate
            {
                advanced = !advanced;
                advBtn.Icon = advanced ? "expand_less" : "expand_more";
                advBtn.Invalidate();
                Lay();
            }).Small();
            setup.Controls.Add(advBtn);
            continueBtn = new Btn(L.T("continue"), "chevron_right", BtnKind.Primary, delegate { GoTo(1); });
            setup.Controls.Add(continueBtn);

            portsCard = new Card();
            portsCard.Icon = "settings_ethernet";
            Controls.Add(portsCard);
            selText = new TextField("", "Gi1/0/1-12, Te1/1/1", "edit", false, true);
            selText.Changed += delegate { if (!syncing) TextToSelection(); };
            portsCard.Controls.Add(selText);
            allBtn = new Btn(L.T("all"), null, BtnKind.Secondary, delegate { plate.SelectAll(); }).Small();
            noneBtn = new Btn(L.T("none"), null, BtnKind.Secondary, delegate { plate.SelectNone(); }).Small();
            portsCard.Controls.Add(allBtn);
            portsCard.Controls.Add(noneBtn);
            plate = new Faceplate();
            plate.SelectionChanged += delegate { SelectionToText(); UpdateDeployButton(); };
            plateScroll = new ScrollPanel();
            plateScroll.BackColor = p.Surface;
            plateScroll.Content.Controls.Add(plate);
            portsCard.Controls.Add(plateScroll);
            noPorts = new EmptyState(L.T("noPortsTitle"), L.T("deployNoPorts"), L.T("editSwitchShort"), "edit", delegate
            {
                if (host == null) return;
                main.Switches.EditHost(host);
                Host h = Store.FindHost(host.Id);
                if (h != null) SetHost(h);
            });
            portsCard.Controls.Add(noPorts);
            script = new CodeBox("", true);
            portsCard.Controls.Add(script);
            backBtn = new Btn(L.T("back"), "chevron_left", BtnKind.Secondary, delegate { GoTo(0); });
            commandsBtn = new Btn(L.T("showCommands"), "code", BtnKind.Ghost, delegate { ShowCommands(); });
            deployBtn = new Btn(L.T("deploy"), "rocket_launch", BtnKind.Primary, delegate { StartDeploy(); });
            portsCard.Controls.Add(backBtn);
            portsCard.Controls.Add(commandsBtn);
            portsCard.Controls.Add(deployBtn);

            resultsCard = new Card();
            resultsCard.Icon = "fact_check";
            Controls.Add(resultsCard);
            progress = new Bar();
            resultsCard.Controls.Add(progress);
            stepLabel = Ui.Label("", Fonts.Body(13f * Ui.Sc), p.Muted);
            stepLabel.AutoSize = false;
            stepLabel.AutoEllipsis = true;
            resultsCard.Controls.Add(stepLabel);
            results = new ItemList();
            results.HeightOf = delegate(object o) { PortResult r = (PortResult)o; return r.Message.Length > 0 ? D(58) : D(40); };
            results.Gap = 0;
            results.PaintItem = PaintResult;
            results.EmptyNova = false;
            results.Activated += delegate(object o)
            {
                PortResult r = (PortResult)o;
                string name = r.Label.Length > 0 ? r.Label : r.Port;
                if (r.Label.Length > 0 && r.After.Length > 0)
                {
                    using (CommandsForm f = new CommandsForm(r.After, name)) f.ShowDialog(main);
                }
                else if (r.Message.Length > 0) Dialogs.Info(main, name, r.Message, Ui.StatusIcon(r.Status));
            };
            resultsCard.Controls.Add(results);
            results.Visible = false;
            resultPlate = new Faceplate();
            resultPlate.Selectable = false;
            resultPlate.PortClicked += delegate(string port)
            {
                if (Run == null) return;
                PortResult r = Run.Deployer.Entry.Results.Find(delegate(PortResult x) { return string.Equals(x.Port, port, StringComparison.OrdinalIgnoreCase); });
                if (r != null && r.Message.Length > 0) Dialogs.Info(main, r.Port, r.Message, Ui.StatusIcon(r.Status));
            };
            resultScroll = new ScrollPanel();
            resultScroll.BackColor = p.Surface;
            resultScroll.Content.Controls.Add(resultPlate);
            resultsCard.Controls.Add(resultScroll);
            legend = Ui.Label(L.T("resultsLegend"), Fonts.Body(12.5f * Ui.Sc), p.Faint);
            legend.AutoSize = false;
            legend.AutoEllipsis = true;
            resultsCard.Controls.Add(legend);
            resultView = new Segmented(new[] { L.T("viewPorts"), L.T("viewList") }, new[] { "grid_view", "view_list" }, 0);
            resultView.Changed += delegate { LayResults(); };
            resultsCard.Controls.Add(resultView);
            stopBtn = new Btn(L.T("stop"), "stop", BtnKind.Danger, delegate { StopRun(); });
            okBtn = new Btn(L.T("ok"), "check", BtnKind.Primary, delegate { ClearRun(); GoTo(0); });
            resultsCard.Controls.Add(stopBtn);
            resultsCard.Controls.Add(okBtn);
            undoBtn = new Btn(L.T("rollback"), "undo", BtnKind.Secondary, delegate { GoBack(); });
            undoBtn.Visible = false;
            resultsCard.Controls.Add(undoBtn);

            poll = new System.Windows.Forms.Timer();
            poll.Interval = 120;
            poll.Tick += delegate { Poll(); };
            poll.Start();

            FillHosts();
            FillTemplates();
            if (SortedHosts().Count > 0) SetHost(SortedHosts()[0]);
            if (Store.Templates.Count > 0) SetTemplate(SortedTemplates()[0]);
            ApplyMode();
            if (Run != null) { AttachRun(); step = 2; }
            ShowStep();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { poll.Stop(); poll.Dispose(); }
            base.Dispose(disposing);
        }

        private int D(float v) { return Ui.D(v); }

        private static Label Caption(string name, string text)
        {
            Label l = Ui.Label(text, Fonts.Strong(13f * Ui.Sc), Theme.P.Text);
            l.Name = name;
            return l;
        }

        public void Shown()
        {
            FillHosts();
            FillTemplates();
            if (host != null) { Host h = Store.FindHost(host.Id); if (h != null) SetHost(h.IsRdp ? SortedHosts().Count > 0 ? SortedHosts()[0] : null : h, true); }
            UpdateHostState();
        }

        private bool Whole { get { return template != null && template.ForSwitch; } }

        private bool Running { get { return Run != null && !Run.Done; } }

        private List<Host> SortedHosts()
        {
            List<Host> l = Store.Hosts.FindAll(delegate(Host h) { return !h.IsRdp; });
            l.Sort(delegate(Host a, Host b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            return l;
        }

        private List<Template> SortedTemplates()
        {
            List<Template> l = new List<Template>(Store.Templates);
            l.Sort(delegate(Template a, Template b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            return l;
        }

        private void FillHosts()
        {
            hostPick.Items.Clear();
            foreach (Host h in SortedHosts())
            {
                DropItem d = new DropItem(h.Name, h.Id);
                d.Sub = h.Kind == "demo" ? h.DemoModel : h.Target;
                d.Icon = SwitchesPage.KindIcon(h);
                hostPick.Items.Add(d);
            }
            hostPick.SelectValue(host == null ? null : host.Id);
        }

        private void FillTemplates()
        {
            templatePick.Items.Clear();
            foreach (Template t in SortedTemplates())
            {
                DropItem d = new DropItem(t.Name, t.Id);
                d.Dot = Theme.Accents[Math.Max(0, Math.Min(Theme.Accents.Length - 1, t.Color))];
                if (t.TargetLabel.Length > 0) d.Sub = t.TargetLabel;
                templatePick.Items.Add(d);
            }
            templatePick.SelectValue(template == null ? null : template.Id);
            if (template != null && Store.FindTemplate(template.Id) == null) SetTemplate(null);
        }

        public void TemplatesChanged()
        {
            if (IsDisposed) return;
            FillTemplates();
            if (template != null)
            {
                Template t = Store.FindTemplate(template.Id);
                if (t != null) SetTemplate(t);
            }
        }

        public void SessionsChanged()
        {
            if (IsDisposed) return;
            FillHosts();
            if (host != null)
            {
                Host h = Store.FindHost(host.Id);
                if (h != null) SetHost(h, true);
            }
        }

        public void Prepare(Host h, List<string> ports, string templateId)
        {
            if (Running) { GoTo(2); return; }
            if (Run != null) ClearRun();
            if (h != null) SetHost(Store.FindHost(h.Id) ?? h);
            if (templateId != null) SetTemplate(Store.FindTemplate(templateId));
            if (ports != null) { plate.SetSelection(ports); SelectionToText(); }
            GoTo(0);
        }

        private void SetHost(Host h) { SetHost(h, false); }

        private void SetHost(Host h, bool keepSelection)
        {
            bool changed = host == null || h == null || host.Id != h.Id;
            if (h != null && h.IsRdp) h = null;
            host = h;
            hostPick.SelectValue(h == null ? null : h.Id);
            List<string> keep = keepSelection || !changed ? new List<string>(plate.Selected) : new List<string>();
            plate.SetPorts(h == null ? new List<PortInfo>() : h.Ports);
            plate.SetSelection(keep);
            UpdateHostState();
            SelectionToText();
            UpdateContinue();
            Lay();
        }

        private void UpdateHostState()
        {
            Palette p = Theme.P;
            if (host == null) { hostState.Text = ""; return; }
            Session s = Sessions.For(host.Id);
            string text;
            Color c;
            if (s != null && s.State == SessionState.Connected) { text = L.T("hostConnected"); c = p.Success; }
            else if (s != null && s.State == SessionState.Connecting) { text = L.T("stateConnecting"); c = p.Warning; }
            else { text = L.T("hostWillConnect"); c = p.Muted; }
            if (hostState.Text != text) hostState.Text = text;
            hostState.ForeColor = c;
        }

        private void SetTemplate(Template t)
        {
            if (t == null || template == null || t.Id != template.Id) answers.Clear();
            template = t;
            templatePick.SelectValue(t == null ? null : t.Id);
            ShowTemplateInfo();
            plate.Single = t != null && t.OnePort && !t.ForSwitch;
            steps.Rename(1, L.T(Whole ? "stepCommands" : "stepPorts"));
            SelectionToText();
            ApplyMode();
            UpdateContinue();
        }

        private void ShowTemplateInfo()
        {
            Template t = template;
            string wrong = t == null ? null : t.WrongFor(host);
            templateInfo.Text = wrong ?? (t == null ? "" : t.Description.Length > 0 ? t.Description : L.F("linesCount", t.Lines.Count));
            templateInfo.ForeColor = wrong == null ? Theme.P.Muted : Theme.P.Danger;
            Tips.Set(templateInfo, wrong);
        }

        private void ApplyMode()
        {
            string forced = template == null ? null : template.ForcedMode;
            mode.SelectedIndex = forced == null ? wantedMode : forced == "range" ? 0 : 1;
            mode.Enabled = forced == null;
            modeHint.Text = forced == null ? L.T(mode.SelectedIndex == 0 ? "modeRangeHint" : "modeSingleHint")
                : template.OnePort ? L.T("onePortOnly")
                : Cisco.UsesPort(template.Body) ? L.T("portVarSingle")
                : L.T(forced == "range" ? "rangeOnly" : "singleOnly");
            Lay();
        }

        private void UpdateContinue()
        {
            continueBtn.Enabled = host != null && template != null;
            ShowTemplateInfo();
        }

        private Dictionary<string, string> Values()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (template != null) foreach (KeyValuePair<string, string> kv in template.Defaults) d[kv.Key] = kv.Value.Trim();
            foreach (KeyValuePair<string, string> kv in answers) d[kv.Key] = kv.Value;
            return d;
        }

        private DeployPlan MakePlan()
        {
            if (host == null || template == null) return null;
            DeployPlan plan = DeployPlan.FromTemplate(host, template, Values(), plate.SelectedSorted(), mode.SelectedIndex == 0 ? "range" : "single");
            plan.Backup = !plan.Global || plan.Configures;
            plan.WriteMemory = optWrite.Checked;
            return plan;
        }

        private void GoTo(int s)
        {
            if (s == 1)
            {
                if (host == null || template == null) return;
                Dictionary<string, string> vals = Values();
                foreach (string v in Cisco.Variables(template.Body))
                {
                    string val;
                    if (template.Ask.Contains(v) || (vals.TryGetValue(v, out val) && val.Length > 0)) continue;
                    Dialogs.Info(main, L.T("missingValueTitle"), L.F("missingValueText", v, template.Name), "data_object");
                    return;
                }
                if (template.AskedVariables.Count > 0 && !Program.Rendering)
                {
                    using (ValuesForm f = new ValuesForm(template, vals))
                    {
                        if (f.ShowDialog(main) != DialogResult.OK) return;
                        foreach (KeyValuePair<string, string> kv in f.Values) answers[kv.Key] = kv.Value;
                    }
                }
            }
            step = s;
            ShowStep();
        }

        private void ShowStep()
        {
            steps.Current = step;
            steps.Invalidate();
            setup.Visible = step == 0;
            portsCard.Visible = step == 1;
            resultsCard.Visible = step == 2;
            if (step == 1)
            {
                portsCard.Title = host == null ? L.T("portsTitle") : L.F(Whole ? "commandsFor" : "portsOf", host.Name);
                portsCard.Icon = Whole ? "code" : "settings_ethernet";
                if (Whole && host != null) script.Text = string.Join("\n", MakePlan().Script().ToArray());
                SelectionToText();
                UpdateDeployButton();
            }
            Lay();
        }

        private void SetCount(string text)
        {
            portsCard.Subtitle = text;
            portsCard.Invalidate(new Rectangle(0, 0, portsCard.Width, portsCard.HeaderHeight));
        }

        private void SelectionToText()
        {
            syncing = true;
            selText.Text = Ports.Compact(plate.Selected);
            selText.Error = false;
            syncing = false;
            ShowCount();
        }

        private void ShowCount()
        {
            int n = plate.Selected.Count;
            if (Whole) { SetCount(template.Name); return; }
            SetCount(n > 0 ? L.F("selectedCount", n) : plate.Single ? L.T("pickOnePort") : L.T("noneSelected"));
        }

        private void TextToSelection()
        {
            List<string> errors = new List<string>();
            List<string> names = Ports.Expand(selText.Text, errors);
            List<string> missing = new List<string>();
            if (host != null) foreach (string n in names) if (host.FindPort(n) == null) missing.Add(n);
            bool tooMany = plate.Single && names.Count > 1;
            selText.Error = errors.Count > 0 || missing.Count > 0 || tooMany;
            selText.Invalidate();
            Tips.Set(selText, tooMany ? L.T("onePortOnly") : errors.Count > 0 ? L.F("badPorts", string.Join(", ", errors.ToArray())) : missing.Count > 0 ? L.F("unknownPorts", Ports.Compact(missing)) : null);
            plate.SetSelection(names);
            ShowCount();
            UpdateDeployButton();
        }

        private void UpdateDeployButton()
        {
            if (Whole)
            {
                deployBtn.SetText(L.T("deployOnSwitch"));
                deployBtn.Enabled = true;
                LayPorts();
                return;
            }
            int n = plate.Selected.Count;
            deployBtn.SetText(n == 0 ? L.T("deploy") : n == 1 ? L.T("deployToOne") : L.F("deployTo", n));
            deployBtn.Enabled = n > 0;
            commandsBtn.Enabled = n > 0;
            LayPorts();
        }

        private void ShowCommands()
        {
            DeployPlan plan = MakePlan();
            if (plan == null || plan.Ports.Count == 0) return;
            using (CommandsForm f = new CommandsForm(string.Join("\n", plan.Script().ToArray())))
                f.ShowDialog(main);
        }

        public DeployPlan Preview(Host h, List<string> ports, Template t, Dictionary<string, string> values)
        {
            DeployPlan plan = DeployPlan.FromTemplate(h, t, values, ports, t.ForcedMode ?? (wantedMode == 0 ? "range" : "single"));
            plan.WriteMemory = optWrite.Checked;
            return plan;
        }

        public void ShowPortsStep() { GoTo(1); }

        public void RunNow(Host h, List<string> ports, Template t, Dictionary<string, string> values)
        {
            if (Running) { main.Notify(L.T("busyWait"), "warn"); GoTo(2); return; }
            if (h.Ports.Count == 0) foreach (string p in ports) h.Ports.Add(new PortInfo(p, ""));
            Prepare(h, ports, t.Id);
            foreach (string v in t.AskedVariables) if (values.ContainsKey(v)) answers[v] = values[v];
            Start(false);
        }

        public void DeployOrStop()
        {
            if (Running) StopRun();
            else StartDeploy();
        }

        private void StopRun()
        {
            if (!Running) return;
            if (Run.Session != null) Run.Session.RequestStop();
            stopBtn.Enabled = false;
            stopBtn.SetText(L.T("stopping"));
            LayResults();
        }

        private void StartDeploy() { Start(true); }

        private void Start(bool ask)
        {
            DeployPlan plan = MakePlan();
            if (plan == null || plan.Empty) return;
            Session existing = Sessions.For(host.Id);
            if (existing != null && existing.Busy) { main.Notify(L.T("busyWait"), "warn"); return; }
            string danger = plan.Dangerous;
            if (ask && (Store.Settings.ConfirmDeploy || danger != null || template.WrongFor(host) != null) && !Program.Rendering)
            {
                string text = plan.Global ? L.F("confirmSwitch", template.Name, host.Name, plan.Steps.Count) : L.F("confirmText", template.Name, plan.Ports.Count, host.Name, Ports.Compact(plan.Ports), plan.Script().Count);
                if (plan.WriteMemory) text += "\n\n" + L.T("confirmWrite");
                if (danger != null) text += "\n\n" + L.F("confirmDanger", danger);
                string wrong = template.WrongFor(host);
                if (wrong != null) text = wrong + "\n\n" + text;
                string yes = plan.Global ? L.T("deployOnSwitch") : plan.Ports.Count == 1 ? L.T("deployToOne") : L.F("deployTo", plan.Ports.Count);
                if (!Dialogs.Ask(main, L.T("confirmTitle"), text, yes, L.T("cancel"), "rocket_launch", danger != null)) return;
            }
            Launch(plan);
        }

        private void GoBack()
        {
            if (Run == null || !Run.Done || !Run.Deployer.Entry.CanGoBack) return;
            HistoryEntry e = Run.Deployer.Entry;
            Host h = Store.FindHost(e.HostId);
            if (h == null) { main.Notify(L.T("rollbackNoHost"), "warn"); return; }
            Session existing = Sessions.For(h.Id);
            if (existing != null && existing.Busy) { main.Notify(L.T("busyWait"), "warn"); return; }
            DeployPlan plan = Deployer.RollbackPlan(e, h);
            string text = e.Global ? L.F("restoreText", h.Name) : L.F("rollbackText", plan.Ports.Count, h.Name, Ports.Compact(plan.Ports));
            if (!Program.Rendering && !Dialogs.Ask(main, L.T(e.Global ? "restoreTitle" : "rollbackTitle"), text, L.T("rollback"), L.T("cancel"), "undo", true)) return;
            Launch(plan);
        }

        private void Launch(DeployPlan plan)
        {
            Host host = plan.Host;
            Session s = Sessions.For(host.Id);
            if (s == null) s = Sessions.Open(host, 120, 32);
            else if (s.State == SessionState.Closed) Sessions.StartAsync(s);
            DeployRun run = new DeployRun();
            run.Plan = plan;
            run.Session = s;
            run.Deployer = new Deployer(s, plan);
            foreach (PortResult pr in run.Deployer.Entry.Results) run.Status[pr.Port] = "pending";
            run.Deployer.Step += delegate(string st) { lock (run.Gate) { run.Step = st; run.Version++; } };
            run.Deployer.PortChanged += delegate(PortResult r) { lock (run.Gate) { run.Status[r.Port] = r.Status; run.Version++; } };
            Run = run;
            finishedShown = false;
            Thread t = new Thread(delegate()
            {
                try { run.Deployer.Run(); }
                catch (Exception ex) { run.Error = ex.Message; Log.Error("Deploy thread: " + ex); }
                finally
                {
                    run.Done = true;
                    lock (run.Gate) run.Version++;
                    Sessions.Post(delegate { Sessions.Stale.Add(s.Host.Id); });
                }
            });
            t.IsBackground = true;
            t.Start();
            AttachRun();
            step = 2;
            ShowStep();
        }

        private void AttachRun()
        {
            seenVersion = -1;
            resultsCard.Title = L.F("resultsTitle", Run.Plan.TemplateName, Run.Plan.Host.Name);
            results.SetItems(Run.Deployer.Entry.Results.ConvertAll(delegate(PortResult r) { return (object)r; }), null);
            if (host == null || host.Id != Run.Plan.Host.Id) SetHost(Store.FindHost(Run.Plan.Host.Id) ?? Run.Plan.Host);
            Host rh = Store.FindHost(Run.Plan.Host.Id) ?? Run.Plan.Host;
            List<PortInfo> shown = new List<PortInfo>(rh.Ports);
            foreach (string port in Run.Plan.Ports) if (rh.FindPort(port) == null) shown.Add(new PortInfo(port, ""));
            resultPlate.SetPorts(shown);
            resultPlate.SetSelection(new string[0]);
            if (!Run.Plan.Global) { plate.SetSelection(Run.Plan.Ports); SelectionToText(); }
            stopBtn.Enabled = true;
            stopBtn.SetText(L.T("stop"));
            Poll();
        }

        private void ClearRun()
        {
            if (Running) return;
            Run = null;
        }

        private void Poll()
        {
            UpdateHostState();
            DeployRun run = Run;
            if (run == null) return;
            int v;
            string stepText;
            Dictionary<string, string> status;
            lock (run.Gate)
            {
                v = run.Version;
                stepText = run.Step;
                status = new Dictionary<string, string>(run.Status, StringComparer.OrdinalIgnoreCase);
            }
            if (v == seenVersion && !(run.Done && !finishedShown)) return;
            seenVersion = v;
            results.Invalidate();
            resultPlate.SetResults(status);
            Dictionary<string, string> msgs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (PortResult pr in run.Deployer.Entry.Results) if (pr.Message.Length > 0) msgs[pr.Port] = pr.Message;
            resultPlate.Messages = msgs;
            int done = 0;
            foreach (string s in status.Values) if (s != "pending" && s != "running") done++;
            bool running = !run.Done;
            if (running)
            {
                progress.Color = Color.Empty;
                progress.SetIndeterminate(done == 0);
                progress.Value = status.Count == 0 ? 0 : (float)done / status.Count;
                stepLabel.Text = stepText;
                stepLabel.ForeColor = Theme.P.Muted;
            }
            else
            {
                finishedShown = true;
                progress.SetIndeterminate(false);
                progress.Value = 1;
                HistoryEntry e = run.Deployer.Entry;
                string overall = e.Overall;
                progress.Color = Ui.StatusColor(overall);
                string summary = L.F("doneSummary", e.Count("ok"), e.Count("warn"), e.Count("failed"), e.Count("skipped"));
                if (e.Summary.Length > 0) summary = e.Summary + "   " + summary;
                if (e.WroteMemory) summary += "   " + L.T("savedStartup");
                stepLabel.Text = summary;
                stepLabel.ForeColor = Ui.StatusColor(overall);
                if (main.Tab != 1) main.Notify(overall == "ok" ? OkText(e) : overall == "warn" ? L.T("deployWarn") : L.T("deployFailed"), overall == "ok" ? "ok" : overall == "warn" ? "warn" : "error");
                seenVersion = run.Version;
            }
            stopBtn.Visible = running;
            okBtn.Visible = !running;
            undoBtn.Visible = !running && run.Deployer.Entry.CanGoBack;
            LayResults();
        }

        private static string OkText(HistoryEntry e)
        {
            if (e.Kind == "rollback") return e.Global ? L.F("restoreOk", e.HostName) : L.T("rollbackOk");
            return e.Global ? L.F("deployedOn", e.TemplateName, e.HostName) : L.F("deployOk", e.TemplateName, e.Results.Count);
        }

        private void PaintResult(Graphics g, Rectangle r, object item, bool sel, bool hover)
        {
            Palette p = Theme.P;
            PortResult pr = (PortResult)item;
            string st = pr.Status;
            if (Run != null) { string s; lock (Run.Gate) { if (Run.Status.TryGetValue(pr.Port, out s)) st = s; } }
            ItemList.Row(g, r, false, hover);
            Color c = Ui.StatusColor(st);
            Icons.Draw(g, Ui.StatusIcon(st), new RectangleF(r.X + D(14), r.Y, D(22), D(40)), c, 20 * Ui.Sc, st == "ok" || st == "failed" || st == "warn");
            if (pr.Label.Length > 0)
            {
                bool plain = Run != null && Run.Plan.Undo != null;
                Ui.Text(g, pr.Label, plain ? Fonts.Body(13.5f * Ui.Sc) : Fonts.Mono(13.5f * Ui.Sc), new Rectangle(r.X + D(44), r.Y, r.Width - D(180), D(40)), p.Text, Ui.Left);
                Ui.Text(g, L.ResultText(st), Fonts.Strong(12.5f * Ui.Sc), new Rectangle(r.Right - D(126), r.Y, D(116), D(40)), c, Ui.Left);
            }
            else Ui.Text(g, pr.Port, Fonts.Mono(13.5f * Ui.Sc), new Rectangle(r.X + D(44), r.Y, D(110), D(40)), p.Text, Ui.Left);
            if (pr.Label.Length == 0) Ui.Text(g, L.ResultText(st), Fonts.Strong(12.5f * Ui.Sc), new Rectangle(r.X + D(150), r.Y, D(160), D(40)), c, Ui.Left);
            if (pr.Message.Length > 0)
                Ui.Text(g, pr.Message.Replace("\n", "   "), Fonts.Body(12.5f * Ui.Sc), new Rectangle(r.X + D(44), r.Y + D(32), r.Width - D(60), D(20)), p.Muted, Ui.Left);
        }

        public DeployState CaptureState()
        {
            DeployState s = new DeployState();
            s.HostId = host == null ? null : host.Id;
            s.TemplateId = template == null ? null : template.Id;
            s.Mode = wantedMode == 0 ? "range" : "single";
            foreach (KeyValuePair<string, string> kv in answers) s.Answers[kv.Key] = kv.Value;
            s.Ports = new List<string>(plate.Selected);
            s.Write = optWrite.Checked;
            s.Step = step;
            return s;
        }

        public void Restore(DeployState s)
        {
            if (s.HostId != null) SetHost(Store.FindHost(s.HostId));
            if (s.TemplateId != null) SetTemplate(Store.FindTemplate(s.TemplateId));
            wantedMode = s.Mode == "single" ? 1 : 0;
            foreach (KeyValuePair<string, string> kv in s.Answers) answers[kv.Key] = kv.Value;
            optWrite.Checked = s.Write;
            if (Run == null) { plate.SetSelection(s.Ports); SelectionToText(); }
            ApplyMode();
            step = Run != null ? 2 : Math.Min(1, s.Step);
            ShowStep();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Lay();
        }

        private void Lay()
        {
            if (steps == null || resultsCard == null) return;
            int pad = D(18);
            steps.Bounds = new Rectangle(pad, pad, Width - 2 * pad, D(44));
            int top = steps.Bottom + D(14);
            Rectangle area = new Rectangle(pad, top, Width - 2 * pad, Height - top - pad);
            if (setup.Visible) LaySetup(area);
            if (portsCard.Visible) { portsCard.Bounds = area; LayPorts(); }
            if (resultsCard.Visible) { resultsCard.Bounds = area; LayResults(); }
        }

        private void LaySetup(Rectangle area)
        {
            int w = Math.Min(D(560), area.Width);
            int x = D(24), iw = w - 2 * x;
            int y = setup.HeaderHeight + D(4);
            Control c = setup.Controls["lblSwitch"];
            c.Location = new Point(x, y); y += D(24);
            hostPick.Bounds = new Rectangle(x, y, iw, D(40)); y += D(46);
            hostState.Location = new Point(x, y); y += D(34);
            c = setup.Controls["lblTemplate"];
            c.Location = new Point(x, y); y += D(24);
            templatePick.Bounds = new Rectangle(x, y, iw, D(40)); y += D(46);
            templateInfo.Bounds = new Rectangle(x, y, iw, D(20)); y += D(34);
            advBtn.Location = new Point(x - D(8), y - D(4)); y += advBtn.Height + D(6);
            c = setup.Controls["lblMode"];
            c.Visible = mode.Visible = modeHint.Visible = advanced && !Whole;
            optWrite.Visible = advanced;
            if (advanced)
            {
                if (!Whole)
                {
                    c.Location = new Point(x, y); y += D(26);
                    mode.Bounds = new Rectangle(x, y, iw, D(38)); y += D(46);
                    int hh = Ui.WrapHeight(modeHint.Text, modeHint.Font, iw) + D(2);
                    modeHint.Bounds = new Rectangle(x, y, iw, hh); y += hh + D(20);
                }
                optWrite.Location = new Point(x, y); y += D(36);
            }
            y += D(8);
            continueBtn.Location = new Point(w - x - continueBtn.Width, y);
            y = continueBtn.Bottom + D(24);
            int h = Math.Min(y, area.Height);
            setup.Bounds = new Rectangle(area.X + (area.Width - w) / 2, area.Y + Math.Max(0, (area.Height - h) / 3), w, h);
        }

        private void LayPorts()
        {
            if (!portsCard.Visible) return;
            int w = portsCard.Width, h = portsCard.Height;
            bool whole = Whole;
            bool has = host != null && host.Ports.Count > 0 && !whole;
            selText.Visible = noneBtn.Visible = has;
            allBtn.Visible = has && !plate.Single;
            commandsBtn.Visible = has;
            deployBtn.Visible = has || whole;
            script.Visible = whole;
            int by = D(19);
            noneBtn.Location = new Point(w - D(16) - noneBtn.Width, by);
            allBtn.Location = new Point(noneBtn.Left - D(6) - allBtn.Width, by);
            int titleW = Math.Max(Ui.Measure(portsCard.Title ?? "", Fonts.Head(15.5f * Ui.Sc)).Width, Ui.Measure(L.F("selectedCount", 888), Fonts.Body(12.5f * Ui.Sc)).Width - D(36));
            int fieldX = D(20) + D(36) + titleW + D(24);
            selText.Bounds = new Rectangle(fieldX, D(16), Math.Max(D(120), allBtn.Left - D(12) - fieldX), D(38));
            int footer = D(64);
            int fy = h - D(18) - deployBtn.Height;
            backBtn.Location = new Point(D(18), fy);
            deployBtn.Location = new Point(w - D(18) - deployBtn.Width, fy);
            commandsBtn.Location = new Point(deployBtn.Left - D(8) - commandsBtn.Width, fy);
            int top = portsCard.HeaderHeight + D(4);
            Rectangle inner = new Rectangle(D(20), top, w - D(40), h - top - footer - D(6));
            noPorts.Visible = !has && !whole;
            plateScroll.Visible = has;
            if (whole) { script.Bounds = inner; return; }
            if (!has) { noPorts.Bounds = inner; return; }
            plateScroll.Bounds = inner;
            int need = plate.Layout2(inner.Width - D(14));
            plate.Bounds = new Rectangle(0, 0, inner.Width - D(14), need);
            plateScroll.SetContentHeight(need);
        }

        private void LayResults()
        {
            if (!resultsCard.Visible) return;
            int w = resultsCard.Width, h = resultsCard.Height;
            int top = resultsCard.HeaderHeight;
            progress.Bounds = new Rectangle(D(20), top, w - D(40), D(6));
            stepLabel.Bounds = new Rectangle(D(20), top + D(14), w - D(40), D(22));
            resultView.Location = new Point(w - D(18) - resultView.Width, D(12));
            int fy = h - D(18) - stopBtn.Height;
            stopBtn.Location = new Point(w - D(18) - stopBtn.Width, fy);
            okBtn.Location = new Point(w - D(18) - okBtn.Width, fy);
            bool whole = Run != null && Run.Plan.Global;
            bool list = whole || resultView.SelectedIndex == 1;
            resultView.Visible = !whole;
            undoBtn.Location = new Point(okBtn.Left - D(8) - undoBtn.Width, fy);
            string legendText = L.T(whole ? "answersLegend" : "resultsLegend");
            if (legend.Text != legendText) legend.Text = legendText;
            results.Visible = list;
            resultScroll.Visible = !list;
            legend.Visible = !list || whole;
            Rectangle body = new Rectangle(D(16), stepLabel.Bottom + D(10), w - D(32), fy - D(14) - stepLabel.Bottom - D(10));
            results.Bounds = body;
            legend.Bounds = new Rectangle(D(20), fy + (stopBtn.Height - D(20)) / 2, Math.Max(D(40), (Run != null && Run.Done && Run.Deployer.Entry.CanGoBack ? undoBtn : okBtn).Left - D(36)), D(20));
            Rectangle pb = new Rectangle(D(20), body.Y + D(4), w - D(40), body.Height - D(4));
            resultScroll.Bounds = pb;
            int need = resultPlate.Layout2(pb.Width - D(14));
            resultPlate.Bounds = new Rectangle(0, 0, pb.Width - D(14), need);
            resultScroll.SetContentHeight(need);
        }
    }

    internal sealed class StepBar : Painted
    {
        private readonly string[] names;
        public int Current;

        public void Rename(int index, string text)
        {
            if (names[index] == text) return;
            names[index] = text;
            Invalidate();
        }

        public StepBar(string[] names)
        {
            this.names = names;
            Cursor = Cursors.Default;
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            Font f = Fonts.Strong(13.5f * Sc);
            int dot = D(26), gap = D(10), line = D(48);
            int total = 0;
            foreach (string n in names) total += dot + gap + Ui.Measure(n, f).Width;
            total += line * (names.Length - 1) + D(16) * (names.Length - 1);
            int x = (Width - total) / 2;
            int cy = Height / 2;
            for (int i = 0; i < names.Length; i++)
            {
                bool done = i < Current, cur = i == Current;
                RectangleF c = new RectangleF(x, cy - dot / 2f, dot, dot);
                Color fill = cur ? p.Orange : done ? p.OrangeSoft : p.Surface2;
                using (SolidBrush br = new SolidBrush(fill)) g.FillEllipse(br, c);
                if (!cur && !done) using (Pen pen = new Pen(p.Border, Math.Max(1f, Sc))) g.DrawEllipse(pen, c);
                if (done) Icons.Draw(g, "check", c, p.Orange, 16 * Sc, false);
                else Ui.Text(g, (i + 1).ToString(), Fonts.Strong(12.5f * Sc), Rectangle.Round(c), cur ? p.OnOrange : p.Muted, Ui.Center);
                x += dot + gap;
                int tw = Ui.Measure(names[i], f).Width;
                Ui.Text(g, names[i], f, new Rectangle(x, 0, tw + D(4), Height), cur ? p.Text : p.Muted, Ui.Left);
                x += tw;
                if (i < names.Length - 1)
                {
                    x += D(8);
                    using (Pen pen = new Pen(done ? p.Orange : p.Border, Math.Max(1.5f, 1.5f * Sc))) g.DrawLine(pen, x, cy, x + line, cy);
                    x += line + D(8);
                }
            }
        }
    }

    internal sealed class CommandsForm : DialogForm
    {
        public CommandsForm(string text) : this(text, L.T("showCommands")) { }

        public CommandsForm(string text, string title) : base(title, "code", 640, 560)
        {
            CodeBox box = new CodeBox(text, true);
            box.Bounds = new Rectangle(Ui.D(20), Ui.D(16), Ui.D(600), Ui.D(560) - HeaderH - FooterH - Ui.D(32));
            Body.Controls.Add(box);
            AddButton(L.T("copy"), "content_copy", BtnKind.Ghost, delegate { try { Clipboard.SetText(text.Replace("\n", "\r\n")); MainForm.Instance.Notify(L.T("copied"), "ok"); } catch { } });
            AddButton(L.T("close"), "check", BtnKind.Primary, DialogResult.OK);
        }
    }
}

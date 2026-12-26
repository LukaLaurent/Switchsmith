using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class VisualView : Pane
    {
        private readonly SwitchesPage page;
        private readonly Session session;
        private readonly Card board, panel;
        private readonly Faceplate plate;
        private readonly ScrollPanel scroll;
        private readonly Btn refreshBtn, backupBtn, importBtn;
        private readonly Btn deployBtn, onBtn, offBtn, restartBtn, descPen, modePen, vlanPen;
        private readonly Label title, hint, legend, waitText;
        private readonly Label[] names, values;
        private readonly CodeBox config;
        private string configText;
        private readonly Spinner spin;
        private EmptyState problem;
        private string shown = "";
        private string error;
        private bool loading;

        public VisualView(SwitchesPage page, Session session)
        {
            this.page = page;
            this.session = session;
            Palette p = Theme.P;
            BackColor = p.Bg;
            board = new Card();
            board.Title = L.T("portsTitle");
            board.Subtitle = "";
            board.Icon = "settings_ethernet";
            Controls.Add(board);
            refreshBtn = new Btn(null, "refresh", BtnKind.Ghost, delegate { Reload(); }).Small();
            refreshBtn.Tip = L.T("refreshStatus");
            backupBtn = new Btn(L.T("backupShort"), "backup", BtnKind.Secondary, delegate { page.Backup(session.Host); }).Small();
            backupBtn.Tip = L.T("backupTip");
            importBtn = new Btn(L.T("importData"), "download", BtnKind.Secondary, delegate { page.ImportConfig(session.Host); }).Small();
            importBtn.Tip = L.T("importTip");
            board.Controls.Add(refreshBtn);
            board.Controls.Add(backupBtn);
            board.Controls.Add(importBtn);
            plate = new Faceplate();
            plate.ShowStatus = true;
            plate.PickOne = true;
            plate.SelectionChanged += delegate { ShowSelection(); };
            plate.PortMenu += delegate(Point pt) { ActionMenu(plate, pt); };
            scroll = new ScrollPanel();
            scroll.BackColor = p.Surface;
            scroll.Content.Controls.Add(plate);
            board.Controls.Add(scroll);
            legend = Ui.Label(L.T("plateLegend"), Fonts.Body(12.5f * Ui.Sc), p.Muted);
            legend.AutoSize = false;
            legend.AutoEllipsis = true;
            board.Controls.Add(legend);
            spin = new Spinner(Ui.D(26));
            board.Controls.Add(spin);
            waitText = Ui.Label("", Fonts.Body(14f * Ui.Sc), p.Muted);
            board.Controls.Add(waitText);

            panel = new Card();
            Controls.Add(panel);
            title = Ui.Label("", Fonts.Head(15.5f * Ui.Sc), p.Text);
            hint = Ui.Label(L.T("platePick"), Fonts.Body(13f * Ui.Sc), p.Muted);
            string[] keys = { "portDesc", "fieldMode", "fieldVlan", "fieldStatus" };
            names = new Label[4];
            values = new Label[4];
            for (int n = 0; n < 4; n++)
            {
                names[n] = Ui.Label(L.T(keys[n]), Fonts.Body(13f * Ui.Sc), p.Muted);
                values[n] = Ui.Label("", Fonts.Strong(13f * Ui.Sc), p.Text);
            }
            foreach (Label l in new[] { title, hint, names[0], names[1], names[2], names[3], values[0], values[1], values[2], values[3] })
            {
                l.AutoSize = false;
                l.AutoEllipsis = true;
                l.TextAlign = ContentAlignment.MiddleLeft;
                panel.Controls.Add(l);
            }
            config = new CodeBox("", true);
            config.Box.WordWrap = true;
            panel.Controls.Add(config);
            deployBtn = new Btn(L.T("deploy"), "rocket_launch", BtnKind.Primary, delegate { page.DeployOn(session, plate.SelectedSorted()); }).Small();
            restartBtn = new Btn(L.T("portRestart"), "restart_alt", BtnKind.Ghost, delegate { Act("restart"); }).Small();
            onBtn = new Btn(L.T("portOn"), "power", BtnKind.Secondary, delegate { Act("on"); }).Small();
            offBtn = new Btn(L.T("portOff"), "power_off", BtnKind.Secondary, delegate { Act("off"); }).Small();
            descPen = Pen("portDescMenu", delegate { Act("desc"); });
            modePen = Pen("modeMenu", delegate { ModeMenu(); });
            vlanPen = Pen("vlanMenu", delegate { Act("vlan"); });
            foreach (Btn b in Actions()) panel.Controls.Add(b);
            Sync();
            ShowSelection();
        }

        private static Btn Pen(string tip, EventHandler click)
        {
            Btn b = new Btn(null, "edit", BtnKind.Ghost, click).Small();
            b.Size = new Size(Ui.D(28), Ui.D(26));
            b.Tip = L.T(tip);
            return b;
        }

        private Btn[] Actions() { return new[] { deployBtn, restartBtn, onBtn, offBtn, descPen, modePen, vlanPen }; }

        public List<string> Chosen { get { return scroll.Visible ? plate.SelectedSorted() : new List<string>(); } }

        private void ModeMenu()
        {
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("modeAccess"), "settings_ethernet", delegate { Act("access"); });
            ThemedMenu.Item(m, L.T("modeTrunk"), "lan", delegate { Act("trunk"); });
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(modePen, new Point(0, modePen.Height + Ui.D(2)));
        }

        private bool Fresh
        {
            get
            {
                DateTime t;
                return Sessions.StatusTime.TryGetValue(session.Host.Id, out t) && t >= session.Started;
            }
        }

        public void Sync()
        {
            if (IsDisposed) return;
            bool ready = session.State == SessionState.Connected;
            if (ready && (!Fresh || Sessions.Stale.Contains(session.Host.Id)) && !loading && error == null && !session.Busy && Visible && session.Visual && !session.NoVisual && !session.NeedsInput) Reload();
            string state = session.State == SessionState.Closed ? "closed" : session.State == SessionState.Connecting ? "wait" : Fresh ? "ready" : error != null ? "error" : "load";
            string key = state + "|" + session.Busy + "|" + error + "|" + (Fresh ? Sessions.StatusTime[session.Host.Id].Ticks.ToString() : "") + "|" + session.CloseReason + "|" + loading + "|" + Changes;
            if (key == shown) return;
            shown = key;
            if (session.State != SessionState.Connected) { error = null; }
            if (problem != null) { board.Controls.Remove(problem); problem.Dispose(); problem = null; }
            if (state == "closed") problem = new EmptyState(L.T("stateClosed"), session.CloseReason ?? L.T("closedText"), null, null, null);
            else if (state == "error") problem = new EmptyState(L.T("detectFailed"), error, L.T("tryAgain"), "refresh", delegate { error = null; Reload(); });
            if (problem != null) board.Controls.Add(problem);
            bool board2 = state == "ready";
            if (board2)
            {
                Dictionary<string, PortStatus> st = Sessions.StatusOf(session.Host.Id);
                List<PortInfo> list = new List<PortInfo>();
                foreach (string n in Ports.Sorted(st.Keys)) list.Add(new PortInfo(n, ""));
                plate.Status = st;
                plate.SetPorts(list);
                int up = 0;
                foreach (PortStatus s in st.Values) if (s.Status == "connected") up++;
                board.Subtitle = L.F("plateSummary", st.Count, up, Sessions.StatusTime[session.Host.Id].ToString("HH:mm"));
            }
            else board.Subtitle = "";
            scroll.Visible = legend.Visible = board2;
            spin.Visible = waitText.Visible = state == "wait" || state == "load";
            waitText.Text = state == "wait" ? L.F("connectingShort", session.Host.Name) : L.T("detecting");
            bool idle = ready && !session.Busy;
            refreshBtn.Enabled = backupBtn.Enabled = importBtn.Enabled = idle;
            Lay();
            ShowSelection();
            board.Invalidate();
        }

        private string Changes
        {
            get
            {
                ConfigFile f;
                return Sessions.Configs.TryGetValue(session.Host.Id, out f) && f != null ? f.Date + f.Ports.Count : "";
            }
        }

        public void Forget()
        {
            error = null;
            shown = "";
        }

        public void Reload()
        {
            if (loading) return;
            error = null;
            loading = true;
            DateTime begun = session.Started;
            bool started = page.LoadStatus(session, delegate(string problemText)
            {
                loading = false;
                if (session.Started != begun) { Forget(); return; }
                error = Fresh ? null : problemText;
                if (error != null && error != L.T("stopped") && session.State == SessionState.Connected) page.FallBack(session, error);
                if (Fresh && problemText != null) MainForm.Instance.Notify(problemText, "warn");
                if (!IsDisposed) Sync();
            });
            if (!started) loading = false;
        }

        private static string Common(List<PortFacts> facts, Func<PortFacts, string> pick)
        {
            string first = pick(facts[0]);
            foreach (PortFacts f in facts) if (pick(f) != first) return L.T("mixed");
            return first;
        }

        private void ShowSelection()
        {
            List<string> sel = plate.SelectedSorted();
            bool some = sel.Count > 0 && scroll.Visible;
            foreach (Label l in names) l.Visible = some;
            foreach (Label l in values) l.Visible = some;
            foreach (Btn b in Actions()) b.Visible = some;
            config.Visible = some;
            hint.Visible = !some;
            if (!some) { title.Text = L.T("noneSelected"); Lay(); return; }
            Palette p = Theme.P;
            List<PortFacts> facts = new List<PortFacts>();
            List<string> text = new List<string>();
            bool read = true;
            foreach (string port in sel)
            {
                PortStatus st;
                plate.Status.TryGetValue(port, out st);
                List<string> lines = Sessions.ConfigOf(session.Host.Id, port);
                facts.Add(PortFacts.Of(lines, st, session.Brand, Sessions.VlansOf(session.Host.Id)));
                if (lines == null) { read = false; continue; }
                if (sel.Count > 1) text.Add((text.Count > 0 ? "\n" : "") + "interface " + port);
                foreach (string l in lines) text.Add(sel.Count > 1 ? " " + l : l);
            }
            PortName pn = Ports.Parse(sel[0]);
            title.Text = sel.Count > 1 ? L.F("portsSelected", sel.Count) + "   " + Ports.Compact(sel) : pn == null ? sel[0] : pn.Long;
            string desc = Common(facts, delegate(PortFacts f) { return f.Description; });
            string mode = Common(facts, delegate(PortFacts f) { return f.Mode; });
            string vlan = Common(facts, delegate(PortFacts f) { return f.Vlan; });
            string state = Common(facts, delegate(PortFacts f) { return f.Status; });
            values[0].Text = desc.Length == 0 ? L.T("noDescription") : desc;
            values[0].ForeColor = desc.Length == 0 ? p.Muted : p.Text;
            values[1].Text = mode == "access" ? L.T("modeAccess") : mode == "trunk" ? L.T("modeTrunk") : mode == "routed" ? L.T("modeRouted") : mode == "auto" ? L.T("modeAuto") : mode;
            values[2].Text = vlan == "all" ? L.T("vlansAll") : vlan.Length == 0 ? "" : vlan;
            values[3].Text = state == L.T("mixed") ? state : L.StatusText(state);
            values[3].ForeColor = state == "connected" ? p.Success : state == "err-disabled" ? p.Danger : p.Text;
            bool idle = session.State == SessionState.Connected && !session.Busy;
            foreach (Btn b in Actions()) b.Enabled = idle;
            modePen.Enabled = idle && !facts.Exists(delegate(PortFacts f) { return f.Mode == "routed"; });
            vlanPen.Enabled = modePen.Enabled && (mode == "trunk" || !facts.Exists(delegate(PortFacts f) { return f.Mode == "trunk"; }));
            onBtn.Visible = facts.Exists(delegate(PortFacts f) { return f.Status == "disabled"; });
            offBtn.Visible = facts.Exists(delegate(PortFacts f) { return f.Status != "disabled"; });
            string shownText = !read ? (loading || session.Busy ? L.T("readingConfig") : L.T("configUnread")) : text.Count == 0 ? L.T("configEmpty") : string.Join("\n", text.ToArray());
            if (shownText != configText)
            {
                configText = shownText;
                config.Highlight = read && text.Count > 0;
                config.Text = shownText;
            }
            Lay();
        }

        private void ActionMenu(Control at, Point pt)
        {
            if (!deployBtn.Enabled) return;
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("deployHere"), "rocket_launch", delegate { page.DeployOn(session, plate.SelectedSorted()); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("portOn"), "power", delegate { Act("on"); });
            ThemedMenu.Item(m, L.T("portOff"), "power_off", delegate { Act("off"); });
            ThemedMenu.Item(m, L.T("portRestart"), "restart_alt", delegate { Act("restart"); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("portDescMenu"), "edit", delegate { Act("desc"); });
            if (vlanPen.Enabled) ThemedMenu.Item(m, L.T("vlanMenu"), "lan", delegate { Act("vlan"); });
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(at, pt);
        }

        private void Act(string what)
        {
            List<string> ports = plate.SelectedSorted();
            if (ports.Count == 0) return;
            page.PortAction(session, what, ports, plate.Status);
        }

        public void SelectPorts(IEnumerable<string> names)
        {
            plate.SetSelection(names);
            ShowSelection();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Lay();
        }

        private void Lay()
        {
            if (panel == null || vlanPen == null) return;
            int gap = Ui.D(10);
            int ph = Ui.D(190);
            board.Bounds = new Rectangle(0, 0, Width, Math.Max(Ui.D(120), Height - ph - gap));
            panel.Bounds = new Rectangle(0, board.Bottom + gap, Width, ph);
            int x = board.Width - Ui.D(16);
            foreach (Btn b in new[] { refreshBtn, importBtn, backupBtn })
            {
                b.Location = new Point(x - b.Width, Ui.D(18));
                x = b.Left - Ui.D(6);
            }
            int top = board.HeaderHeight + Ui.D(6);
            int lh = Ui.D(20);
            legend.Bounds = new Rectangle(Ui.D(20), board.Height - Ui.D(14) - lh, board.Width - Ui.D(40), lh);
            int need = plate.Layout2(board.Width - Ui.D(54));
            bool room = legend.Top - top - Ui.D(8) >= need;
            legend.Visible = room && scroll.Visible;
            Rectangle inner = new Rectangle(Ui.D(20), top, board.Width - Ui.D(40), Math.Max(Ui.D(20), (room ? legend.Top - Ui.D(8) : board.Height - Ui.D(6)) - top));
            scroll.Bounds = inner;
            plate.Bounds = new Rectangle(0, 0, inner.Width - Ui.D(14), need);
            scroll.SetContentHeight(need);
            if (problem != null) problem.Bounds = new Rectangle(Ui.D(16), top, board.Width - Ui.D(32), board.Height - top - Ui.D(16));
            int total = spin.Width + Ui.D(12) + waitText.Width;
            int cy = top + (board.Height - top) / 2;
            spin.Location = new Point((board.Width - total) / 2, cy - spin.Height / 2);
            waitText.Location = new Point(spin.Right + Ui.D(12), cy - waitText.Height / 2);
            int left = Math.Max(Ui.D(330), Math.Min(Ui.D(480), panel.Width / 2 - Ui.D(20)));
            int px = Ui.D(20), nw = 0;
            title.Bounds = new Rectangle(px, Ui.D(10), left, Ui.D(26));
            hint.Bounds = new Rectangle(px, Ui.D(38), panel.Width - Ui.D(40), Ui.D(24));
            foreach (Label l in names) nw = Math.Max(nw, Ui.Measure(l.Text, l.Font).Width + Ui.D(24));
            for (int n = 0; n < 4; n++)
            {
                int y = Ui.D(40) + n * Ui.D(26);
                names[n].Bounds = new Rectangle(px, y, nw, Ui.D(26));
                int spare = n < 3 ? Ui.D(34) : (onBtn.Visible ? onBtn.Width + Ui.D(8) : 0) + (offBtn.Visible ? offBtn.Width + Ui.D(8) : 0);
                int vw = Math.Min(Ui.Measure(values[n].Text, values[n].Font).Width + Ui.D(10), left - nw - spare);
                values[n].Bounds = new Rectangle(px + nw, y, vw, Ui.D(26));
                int end = values[n].Right + Ui.D(4);
                if (n < 3) new[] { descPen, modePen, vlanPen }[n].Location = new Point(end, y);
                else
                    foreach (Btn b in new[] { onBtn, offBtn })
                    {
                        if (!b.Visible) continue;
                        b.Height = Ui.D(26);
                        b.Location = new Point(end, y);
                        end = b.Right + Ui.D(6);
                    }
            }
            deployBtn.Location = new Point(px, Ui.D(147));
            restartBtn.Location = new Point(deployBtn.Right + Ui.D(8), Ui.D(147));
            int cx = px + left + Ui.D(16);
            config.Bounds = new Rectangle(cx, Ui.D(12), panel.Width - cx - Ui.D(14), ph - Ui.D(24));
        }
    }

    internal sealed class PortFacts
    {
        public string Description = "", Mode = "auto", Vlan = "", Status = "", Untagged = "";
        public SortedDictionary<int, string> Known;

        public static PortFacts Of(List<string> lines, PortStatus st) { return Of(lines, st, Brand.Cisco, null); }

        private static string VlanId(string name, SortedDictionary<int, string> vlans)
        {
            name = name.Trim('"');
            if (vlans != null) foreach (KeyValuePair<int, string> v in vlans) if (v.Value == name) return v.Key.ToString();
            return name == "default" ? "1" : name;
        }

        public static PortFacts Of(List<string> lines, PortStatus st, Brand brand, SortedDictionary<int, string> vlans)
        {
            PortFacts f = new PortFacts();
            string seen = st == null ? "" : st.Vlan;
            f.Status = st == null ? "" : st.Status;
            if (lines == null)
            {
                f.Description = st == null ? "" : st.Name;
                f.Mode = seen == "trunk" || seen == "routed" ? seen : seen.Length > 0 ? "access" : "auto";
                f.Vlan = f.Mode == "access" ? seen : "";
                return f;
            }
            if (brand is TagBrand) return ((TagBrand)brand).Facts(lines, st, vlans);
            f.Known = vlans;
            string access = "", allowed = "";
            const string junos = "set unit 0 family ethernet-switching ";
            f.Mode = brand.DefaultMode;
            foreach (string raw in lines)
            {
                string l = Cisco.Norm(raw);
                if (l.StartsWith("description ")) f.Description = raw.Trim().Substring(12).Trim();
                else if (l == "no switchport") f.Mode = "routed";
                else if (l == "switchport mode access") f.Mode = "access";
                else if (l == "switchport mode trunk") f.Mode = "trunk";
                else if (l.StartsWith("switchport access vlan ")) access = l.Substring(23);
                else if (l.StartsWith("switchport trunk allowed vlan add ")) allowed += "," + l.Substring(34);
                else if (l.StartsWith("switchport trunk allowed vlan ")) allowed = l.Substring(30);
                else if (l.StartsWith("vlan access ")) { f.Mode = "access"; access = l.Substring(12); }
                else if (l.StartsWith("vlan trunk allowed ")) { f.Mode = "trunk"; allowed += (allowed.Length > 0 ? "," : "") + l.Substring(19); }
                else if (l.StartsWith("vlan trunk native ")) f.Mode = "trunk";
                else if (l == "port link-type access") f.Mode = "access";
                else if (l == "port link-type trunk") f.Mode = "trunk";
                else if (l == "undo portswitch" || l == "routing" || l.StartsWith("set unit 0 family inet")) f.Mode = "routed";
                else if (l.StartsWith("port default vlan ")) access = l.Substring(18);
                else if (l.StartsWith("port access vlan ")) access = l.Substring(17);
                else if (l.StartsWith("port trunk permit vlan ")) allowed += (allowed.Length > 0 ? "," : "") + l.Substring(23).Replace(" to ", "-").Replace(" ", ",");
                else if (l.StartsWith("port trunk allow-pass vlan ")) allowed += (allowed.Length > 0 ? "," : "") + l.Substring(27).Replace(" to ", "-").Replace(" ", ",");
                else if (l.StartsWith("set description ")) f.Description = raw.Trim().Substring(16).Trim().Trim('"');
                else if (l.StartsWith(junos + "interface-mode ")) f.Mode = l.Substring(junos.Length + 15);
                else if (l.StartsWith(junos + "vlan members ")) allowed += (allowed.Length > 0 ? "," : "") + VlanId(raw.Trim().Substring(junos.Length + 13), vlans);
            }
            if (brand == Brand.Juniper && f.Mode == "access") access = allowed;
            if (brand == Brand.Huawei && f.Mode == "trunk") 
            {
                bool first = !lines.Exists(delegate(string x) { return Cisco.Norm(x) == "undo port trunk allow-pass vlan 1"; });
                allowed = first && allowed == "2-4094" ? "all" : !first ? (allowed.Length == 0 ? "none" : allowed) : allowed.Length == 0 ? "1" : "1," + allowed;
            }
            if (brand == Brand.Comware && f.Mode == "trunk")
                allowed = allowed == "1-4094" ? "all" : allowed.Length > 0 ? allowed : lines.Exists(delegate(string x) { return Cisco.Norm(x) == "undo port trunk permit vlan 1"; }) ? "none" : "1";
            if (brand == Brand.Dell10)
            {
                f.Description = f.Description.Trim('"');
                if (f.Mode == "trunk" && allowed.Length == 0) allowed = "none";
            }
            if (f.Mode == "trunk") f.Vlan = allowed.Length == 0 ? "all" : allowed;
            else if (f.Mode != "routed") f.Vlan = access.Length > 0 ? access : "1";
            return f;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed partial class SwitchesPage : Pane, IPage
    {
        private readonly MainForm main;
        private readonly Pane side;
        private readonly TextField search;
        private readonly ItemList list;
        private readonly Btn addBtn, folderBtn, listMore;
        private readonly SessionStrip strip;
        private readonly Btn closeAll;
        private readonly Pane area;
        private Host selected;
        private Session active;
        private VisualView visual;
        private Segmented viewPick;
        private ScrollPanel overview;
        private Pane termPanel;
        private TerminalView term;
        private Pane toolbar, busyBar;
        private Label busyText;
        private Chip stateChip;
        private Label promptLabel;
        private Btn connBtn, moreBtn, stopBtn, quickBtn;
        private readonly System.Windows.Forms.Timer refresh;
        private readonly HashSet<Session> asked = new HashSet<Session>();

        public SwitchesPage(MainForm main)
        {
            this.main = main;
            Palette p = Theme.P;
            BackColor = p.Bg;
            side = new Pane();
            side.BackColor = p.Bg;
            Controls.Add(side);
            search = new TextField("", L.T("searchSwitches"), "search", false, false);
            search.Changed += delegate { Fill(); };
            side.Controls.Add(search);
            listMore = new Btn(null, "more_vert", BtnKind.Ghost, null);
            listMore.Click += delegate { ListMenu(listMore, new Point(0, listMore.Height + D(4))); };
            side.Controls.Add(listMore);
            list = new ItemList();
            list.HeightOf = delegate(object o) { return D(34); };
            list.PaintItem = PaintRow;
            list.Gap = 1;
            list.EmptyNova = false;
            list.SelectionChanged += delegate
            {
                Host h = list.SelectedItem as Host;
                FolderRow f = list.SelectedItem as FolderRow;
                folder = f == null ? null : f.Path;
                if (h != null) ShowHost(h);
                else if (f != null && (active == null || !OnArrow(f, list.PressAt))) OpenFolder(f);
            };
            list.ItemClicked += delegate(object o, Point pt) { FolderRow f = o as FolderRow; if (f == null) return; if (OnArrow(f, pt)) ToggleFolder(f); else if (active != null || shownFolder != f.Path) OpenFolder(f); };
            list.CanDrag = delegate { return true; };
            list.Multi = list.StartFromSelected = true;
            list.Markable = delegate(object o) { return o is Host; };
            list.MarksChanged += OnTreeMarks;
            list.Dropped += DropOn;
            list.BackgroundMenu += delegate(Point pt) { ListMenu(list, pt); };
            list.Activated += delegate(object o) { Host h = o as Host; if (h != null) Connect(h); else if (o is FolderRow) ToggleFolder((FolderRow)o); };
            list.ContextRequested += delegate(object o, Point pt) { if (list.Marked.Count > 1) ManyMenu(list, pt); else if (o is Host) HostMenu((Host)o, list, pt); else if (o is FolderRow) FolderMenu((FolderRow)o, pt); };
            side.Controls.Add(list);
            addBtn = new Btn(L.T("addSwitch"), "add", BtnKind.Secondary, delegate { AddHost(); });
            side.Controls.Add(addBtn);
            folderBtn = new Btn(null, "folder", BtnKind.Secondary, delegate { NewFolder(folder ?? ""); });
            folderBtn.Tip = L.T("newFolder");
            side.Controls.Add(folderBtn);

            strip = new SessionStrip();
            strip.Selected += delegate(Session s) { if (s == null) ShowOverview(); else ShowSession(s); };
            strip.CloseRequested += delegate(Session s) { CloseSession(s); };
            strip.MenuRequested += TabMenu;
            Controls.Add(strip);
            closeAll = new Btn(L.T("closeAll"), "close", BtnKind.Ghost, delegate { CloseSessions(Sessions.All, true); }).Small();
            closeAll.Tip = L.T("closeAllTip");
            closeAll.Visible = Sessions.All.Count > 0;
            Controls.Add(closeAll);
            area = new Pane();
            area.BackColor = p.Bg;
            Controls.Add(area);

            Store.HostsChanged += OnHostsChanged;
            Sessions.ListChanged += OnSessionsChanged;
            Sessions.StateChanged += OnSessionState;
            refresh = new System.Windows.Forms.Timer();
            refresh.Interval = 250;
            refresh.Tick += delegate { RefreshSessionUi(); };
            refresh.Start();

            Fill();
            if (Store.Hosts.Count > 0) ShowHost(FirstHost());
            else ShowOverview();
            strip.SetSessions(Sessions.All, null);
        }

        public void Detach()
        {
            Store.HostsChanged -= OnHostsChanged;
            Sessions.ListChanged -= OnSessionsChanged;
            Sessions.StateChanged -= OnSessionState;
            refresh.Stop();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { Detach(); refresh.Dispose(); }
            base.Dispose(disposing);
        }

        private int D(float v) { return Ui.D(v); }

        public string SelectedHostId { get { return selected == null ? null : selected.Id; } }

        public string ActiveSessionHostId { get { return active == null ? null : active.Host.Id; } }

        public void ShowSessionFor(string hostId)
        {
            Session s = Sessions.For(hostId);
            if (s != null) { strip.SetSessions(Sessions.All, s); ShowSession(s); }
        }

        public void SelectHost(string id)
        {
            Host h = Store.FindHost(id);
            if (h != null) ShowHost(h);
        }

        public void Shown()
        {
            if (active != null && term != null && !active.Visual) term.Focus();
        }

        public Session ActiveRemote { get { return active != null && active.Host.IsRdp ? active : null; } }

        public Rectangle RemoteBounds { get { return main.RectangleToClient(area.RectangleToScreen(new Rectangle(0, D(66), area.Width, Math.Max(0, area.Height - D(66))))); } }

        private Host FirstHost()
        {
            foreach (object o in list.Items) if (o is Host) return (Host)o;
            return Store.Hosts.Count > 0 ? Store.Hosts[0] : null;
        }

        private void OnHostsChanged()
        {
            if (IsDisposed) return;
            if (selected != null) selected = Store.FindHost(selected.Id);
            Fill();
            if (active == null) ShowOverview();
        }

        private void OnSessionsChanged()
        {
            if (IsDisposed) return;
            strip.SetSessions(Sessions.All, active);
            closeAll.Visible = Sessions.All.Count > 0;
            Lay();
            list.Invalidate();
            RefreshFolder();
            main.Deploy.SessionsChanged();
        }

        private void OnSessionState(Session s)
        {
            if (IsDisposed) return;
            list.Invalidate();
            strip.Invalidate();
            RefreshFolder();
            if (s.Host.IsRdp)
            {
                if (s != active) return;
                if (remote == null || s.State != remoteState) ShowRemote(s);
                if (s.State == SessionState.Connected) main.Deck.For(s).TakeFocus();
                return;
            }
            if (s == active) UpdateToolbar();
            if (s.State == SessionState.Connected && !asked.Contains(s))
            {
                Host h = Store.FindHost(s.Host.Id);
                if (h != null && h.Ports.Count == 0 && !h.PortsAsked && !Program.Rendering && !s.Visual && !s.NoVisual)
                {
                    asked.Add(s);
                    BeginInvoke((Action)delegate { AskPorts(s); });
                }
            }
            main.Deploy.SessionsChanged();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Lay();
        }

        private void Lay()
        {
            if (side == null) return;
            int sw = D(300);
            int pad = D(18);
            side.Bounds = new Rectangle(0, 0, sw, Height);
            listMore.Location = new Point(sw - D(8) - listMore.Width, pad + (D(40) - listMore.Height) / 2);
            search.Bounds = new Rectangle(pad, pad, listMore.Left - pad - D(4), D(40));
            folderBtn.Location = new Point(sw - D(8) - folderBtn.Width, Height - pad - folderBtn.Height);
            addBtn.Width = folderBtn.Left - D(6) - pad;
            addBtn.Location = new Point(pad, Height - pad - addBtn.Height);
            list.Bounds = new Rectangle(pad - D(6), search.Bottom + D(12), sw - pad + D(4) - D(8), addBtn.Top - search.Bottom - D(24));
            int x = sw;
            int room = Width - x - pad;
            if (Sessions.All.Count > 0)
            {
                room -= closeAll.Width + D(8);
                closeAll.Location = new Point(Width - pad - closeAll.Width, pad - D(2) + (D(44) - closeAll.Height) / 2);
            }
            strip.Bounds = new Rectangle(x, pad - D(2), room, D(44));
            area.Bounds = new Rectangle(x, strip.Bottom + D(10), Width - x - pad, Height - strip.Bottom - D(10) - pad);
            LayArea();
        }

        private void Fill()
        {
            string q = search.Text.Trim();
            List<object> items = new List<object>();
            List<Host> hosts = new List<Host>(Store.Hosts);
            hosts.Sort(delegate(Host a, Host b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            AddLevel(items, hosts, "", 0, q);
            list.EmptyTitle = q.Length > 0 ? L.T("noMatch") : null;
            list.EmptyText = null;
            addBtn.Visible = folderBtn.Visible = Store.Hosts.Count > 0 || Store.Folders.Count > 0;
            FolderRow keep = null;
            if (folder != null && !folderRows.TryGetValue(folder, out keep)) folder = null;
            list.SetItems(items, folder != null ? (object)keep : selected);
        }

        public static string KindName(Host h)
        {
            return h.IsRdp ? L.T("kindRdp") : h.Kind == "serial" ? L.T("kindSerial") : h.Kind == "demo" ? L.T("kindDemo") : h.Kind == "telnet" ? h.Raw ? L.T("kindRaw") : "Telnet" : "SSH";
        }

        public static string KindIcon(Host h)
        {
            return h.IsRdp ? "computer" : h.Kind == "serial" ? "usb" : h.Kind == "demo" ? "science" : "router";
        }

        private void ShowHost(Host h)
        {
            selected = h;
            folder = null;
            Reveal(h);
            list.SelectItem(h);
            active = null;
            strip.SetSessions(Sessions.All, null);
            ShowOverview();
        }

        private void ClearArea()
        {
            area.SuspendLayout();
            foreach (Control c in new List<Control>(ToList(area.Controls))) { area.Controls.Remove(c); c.Dispose(); }
            area.ResumeLayout();
            overview = null;
            termPanel = null;
            term = null;
            visual = null;
            folderCard = null;
            folderList = null;
            moveMany = deleteMany = null;
            picked = false;
            shownFolder = null;
            toolbar = busyBar = null;
            remote = null;
        }

        private static IEnumerable<Control> ToList(Control.ControlCollection cc)
        {
            List<Control> l = new List<Control>();
            foreach (Control c in cc) l.Add(c);
            return l;
        }

        private void ShowOverview()
        {
            active = null;
            strip.Active = null;
            strip.Invalidate();
            string before = shownFolder;
            int offset = folderList == null ? 0 : folderList.Offset;
            ClearArea();
            overview = new ScrollPanel();
            overview.BackColor = Theme.P.Bg;
            area.Controls.Add(overview);
            BuildOverview();
            LayArea();
            if (folderList != null && shownFolder == before) folderList.Offset = offset;
            main.PlaceDeck();
        }

        private void BuildOverview()
        {
            Palette p = Theme.P;
            Pane c = overview.Content;
            Host h = selected;
            if (list.Marked.Count > 1) { BuildPicked(c); return; }
            if (folder != null && Store.FindFolder(folder) == null) folder = null;
            if (folder != null) { BuildFolder(c); return; }
            if (h == null)
            {
                EmptyState es = Store.Hosts.Count == 0
                    ? new EmptyState(L.T("welcomeTitle"), L.T("welcomeText"), L.T("addSwitch"), "add", delegate { AddHost(); })
                    : new EmptyState(L.T("pickTitle"), L.T("pickText"), null, null, null);
                es.Name = "empty";
                c.Controls.Add(es);
                return;
            }
            Card head = new Card();
            head.Name = "head";
            c.Controls.Add(head);
            Glyph gl = new Glyph(KindIcon(h), D(64), p.OrangeSoft, p.Orange);
            gl.Location = new Point(D(22), D(22));
            head.Controls.Add(gl);
            Label nm = Ui.Label(h.Name, Fonts.Head(22f * Ui.Sc), p.Text);
            nm.AutoSize = false;
            nm.AutoEllipsis = true;
            nm.Name = "name";
            nm.Bounds = new Rectangle(D(100), D(20), D(300), D(36));
            head.Controls.Add(nm);
            string info = KindName(h) + "   " + (h.Kind == "demo" ? h.DemoModel : h.Target) + (h.Kind != "demo" && h.Username.Length > 0 ? "   " + h.Username : "");
            Label sub = Ui.Label(info, Fonts.Body(14f * Ui.Sc), p.Muted);
            sub.AutoSize = false;
            sub.AutoEllipsis = true;
            sub.Name = "sub";
            sub.Bounds = new Rectangle(D(102), D(58), D(300), D(24));
            head.Controls.Add(sub);
            Session s = Sessions.For(h.Id);
            bool live = s != null && s.State != SessionState.Closed;
            Btn connect = new Btn(live ? L.T(h.IsRdp ? "openSwitch" : "openTerminal") : L.T("connect"), live ? (h.IsRdp ? "computer" : "terminal") : "play_arrow", BtnKind.Primary, delegate { Connect(h); });
            connect.Name = "connect";
            Btn edit = new Btn(L.T("edit"), "edit", BtnKind.Secondary, delegate { EditHost(h); });
            edit.Name = "edit";
            Btn del = new Btn(null, "delete", BtnKind.Ghost, delegate { DeleteHost(h); });
            del.Name = "more";
            del.Tip = L.T("delete");
            head.Controls.Add(connect);
            head.Controls.Add(edit);
            head.Controls.Add(del);
        }

        private void LayArea()
        {
            if (area == null) return;
            if (overview != null)
            {
                overview.Bounds = new Rectangle(0, 0, area.Width, area.Height);
                Pane c = overview.Content;
                int w = area.Width - D(12);
                int y = 0;
                Control empty = c.Controls["empty"];
                if (empty != null)
                {
                    empty.Bounds = new Rectangle(0, 0, w, Math.Max(D(360), area.Height - D(4)));
                    overview.SetContentHeight(empty.Height);
                    return;
                }
                if (folderCard != null)
                {
                    deleteMany.Location = new Point(w - D(16) - deleteMany.Width, D(18));
                    moveMany.Location = new Point(deleteMany.Left - D(6) - moveMany.Width, D(18));
                    int full = folderCard.HeaderHeight + D(6) + folderList.Total + D(14);
                    folderCard.Bounds = new Rectangle(0, 0, w, Math.Min(full, area.Height));
                    folderList.Bounds = new Rectangle(D(12), folderCard.HeaderHeight + D(6), w - D(24), folderCard.Height - folderCard.HeaderHeight - D(20));
                    overview.SetContentHeight(folderCard.Height);
                    return;
                }
                Card head = c.Controls["head"] as Card;
                if (head != null)
                {
                    head.Bounds = new Rectangle(0, y, w, D(108));
                    Control more = head.Controls["more"], edit = head.Controls["edit"], connect = head.Controls["connect"];
                    more.Location = new Point(head.Width - D(20) - more.Width, D(35));
                    edit.Location = new Point(more.Left - D(8) - edit.Width, D(35));
                    connect.Location = new Point(edit.Left - D(10) - connect.Width, D(35));
                    int tw = Math.Max(D(100), connect.Left - D(100) - D(16));
                    head.Controls["name"].Width = tw;
                    head.Controls["sub"].Width = tw;
                    y = head.Bottom + D(8);
                }
                overview.SetContentHeight(y);
            }
            if (termPanel != null)
            {
                termPanel.Bounds = new Rectangle(0, 0, area.Width, area.Height);
                int tb = D(56);
                toolbar.Bounds = new Rectangle(0, 0, termPanel.Width, tb);
                LayToolbar();
                int top = tb + D(10);
                if (busyBar.Visible)
                {
                    busyBar.Bounds = new Rectangle(0, top, termPanel.Width, D(48));
                    LayBusy();
                    top = busyBar.Bottom + D(10);
                }
                Control frame = termPanel.Controls["frame"];
                frame.Bounds = new Rectangle(0, top, termPanel.Width, termPanel.Height - top);
                term.Bounds = new Rectangle(D(2), D(2), frame.Width - D(4), frame.Height - D(4));
                visual.Bounds = frame.Bounds;
            }
            if (remote != null)
            {
                remote.Bounds = new Rectangle(0, 0, area.Width, area.Height);
                LayRemote();
            }
            main.PlaceDeck();
        }

        private string[] promptOptions = new string[0];

        private void LayToolbar()
        {
            if (toolbar == null) return;
            int h = toolbar.Height;
            stateChip.Location = new Point(D(16), (h - stateChip.Height) / 2);
            int x = toolbar.Width - D(12);
            foreach (Control b in new Control[] { moreBtn, connBtn, quickBtn, viewPick })
            {
                b.Location = new Point(x - b.Width, (h - b.Height) / 2);
                x = b.Left - D(6);
            }
            int lh = D(22);
            int room = Math.Max(D(10), x - stateChip.Right - D(22));
            string fits = "";
            foreach (string option in promptOptions)
                if (Ui.Measure(option, promptLabel.Font).Width + D(10) <= room) { fits = option; break; }
            promptLabel.Text = fits;
            promptLabel.Bounds = new Rectangle(stateChip.Right + D(12), (h - lh) / 2, room, lh);
        }

        private void LayBusy()
        {
            Control sp = busyBar.Controls["spin"];
            sp.Location = new Point(D(16), (busyBar.Height - sp.Height) / 2);
            stopBtn.Location = new Point(busyBar.Width - D(10) - stopBtn.Width, (busyBar.Height - stopBtn.Height) / 2);
            busyText.Bounds = new Rectangle(D(48), (busyBar.Height - D(22)) / 2, Math.Max(D(10), stopBtn.Left - D(60)), D(22));
        }

        private void ShowSession(Session s)
        {
            active = s;
            folder = null;
            strip.Active = s;
            strip.Invalidate();
            selected = Store.FindHost(s.Host.Id) ?? s.Host;
            list.SelectItem(selected);
            if (s.Host.IsRdp) { ShowRemote(s); main.Deck.For(s).TakeFocus(); return; }
            ClearArea();
            Palette p = Theme.P;
            termPanel = new Pane();
            termPanel.BackColor = p.Bg;
            toolbar = new Card();
            stateChip = new Chip("", "circle", p.Surface2, p.Muted);
            toolbar.Controls.Add(stateChip);
            promptLabel = Ui.Label("", Fonts.Mono(13f * Ui.Sc), p.Muted);
            promptLabel.AutoSize = false;
            promptLabel.AutoEllipsis = true;
            promptLabel.TextAlign = ContentAlignment.MiddleLeft;
            toolbar.Controls.Add(promptLabel);
            connBtn = new Btn(L.T("disconnect"), "link_off", BtnKind.Secondary, delegate { ToggleConnection(); }).Small();
            moreBtn = new Btn(null, "more_vert", BtnKind.Ghost, null).Small();
            moreBtn.Click += delegate { TerminalMenu(); };
            quickBtn = new Btn(L.T("deploy"), "rocket_launch", BtnKind.Secondary, null).Small();
            quickBtn.Click += delegate { if (selected != null) { main.Deploy.Prepare(selected, active != null && active.Visual && visual.Chosen.Count > 0 ? visual.Chosen : null, null); main.SelectTab(1); } };
            toolbar.Controls.Add(quickBtn);
            toolbar.Controls.Add(connBtn);
            toolbar.Controls.Add(moreBtn);
            viewPick = new Segmented(new[] { L.T("viewVisual"), L.T("viewConsole") }, new[] { "grid_view", "terminal" }, s.Visual ? 0 : 1);
            viewPick.Changed += delegate { s.ConsoleForLogin = s.NoVisual = false; visual.Forget(); SetView(viewPick.SelectedIndex == 0); };
            toolbar.Controls.Add(viewPick);
            termPanel.Controls.Add(toolbar);

            busyBar = new Card();
            ((Card)busyBar).Fill = p.OrangeSoft;
            Spinner spin = new Spinner(D(22));
            spin.Name = "spin";
            busyBar.Controls.Add(spin);
            busyText = Ui.Label("", Fonts.Strong(13.5f * Ui.Sc), p.Text);
            busyText.AutoSize = false;
            busyText.AutoEllipsis = true;
            busyText.TextAlign = ContentAlignment.MiddleLeft;
            busyBar.Controls.Add(busyText);
            stopBtn = new Btn(L.T("stop"), "stop", BtnKind.Danger, delegate { if (active != null) active.RequestStop(); }).Small();
            busyBar.Controls.Add(stopBtn);
            busyBar.Visible = false;
            termPanel.Controls.Add(busyBar);

            TermFrame frame = new TermFrame();
            frame.Name = "frame";
            term = new TerminalView();
            term.FontChanged2 += delegate { };
            frame.Controls.Add(term);
            termPanel.Controls.Add(frame);
            visual = new VisualView(this, s);
            termPanel.Controls.Add(visual);
            frame.Visible = !s.Visual;
            visual.Visible = s.Visual;
            area.Controls.Add(termPanel);
            term.Session = s;
            LayArea();
            lastToolbarKey = null;
            UpdateToolbar();
            if (!s.Visual) term.Focus();
            else main.ActiveControl = null;
        }

        internal VisualView Visual { get { return visual; } }

        internal void SetView(bool on)
        {
            if (active == null || termPanel == null) return;
            active.Visual = on;
            if (on && active.Typed) Sessions.Stale.Add(active.Host.Id);
            active.Typed = false;
            viewPick.SelectedIndex = on ? 0 : 1;
            termPanel.Controls["frame"].Visible = !on;
            visual.Visible = on;
            LayArea();
            lastToolbarKey = null;
            UpdateToolbar();
            if (!on) term.Focus();
        }

        private void CheckLogin()
        {
            if (active.Visual && active.NeedsInput)
            {
                active.ConsoleForLogin = true;
                SetView(false);
                main.Notify(L.T("loginInConsole"), "info");
            }
            else if (active.ConsoleForLogin && !active.NeedsInput && active.State == SessionState.Connected && active.Hostname.Length > 0)
            {
                active.ConsoleForLogin = false;
                SetView(true);
            }
        }

        private void WatchPrompts()
        {
            foreach (Session s in Sessions.All)
            {
                if (s.Host.IsRdp || !s.LostPrompt) continue;
                s.AcceptPrompt();
                if (!s.NoVisual) FallBack(s, L.T("noPrompt"));
            }
        }

        internal void FallBack(Session s, string why)
        {
            bool shown = s.Visual;
            s.NoVisual = true;
            s.Visual = s.ConsoleForLogin = false;
            Log.Warn("Visual view not available on " + s.Host.Name + ", console shown: " + why);
            if (s != active || termPanel == null || !shown) return;
            SetView(false);
            main.Notify(L.T("visualFailed"), "info");
        }

        private void RefreshSessionUi()
        {
            WatchPrompts();
            if (active == null || termPanel == null) return;
            CheckLogin();
            UpdateToolbar();
            if (!active.Visual) return;
            try { visual.Sync(); }
            catch (Exception ex)
            {
                Log.Error("Visual view: " + ex);
                FallBack(active, ex.Message);
            }
        }

        private string lastToolbarKey;

        private void UpdateToolbar()
        {
            if (active == null || toolbar == null) return;
            Palette p = Theme.P;
            Session s = active;
            string key = s.State + "|" + s.Busy + "|" + s.Status + "|" + s.Hostname + "|" + s.CursorLine.Length;
            string prompt = s.State == SessionState.Connected ? s.CursorLine : "";
            string mode = Cisco.Mode(prompt);
            key += "|" + mode;
            if (key == lastToolbarKey) return;
            lastToolbarKey = key;
            if (s.State == SessionState.Connected)
            {
                stateChip.Back = p.SuccessSoft; stateChip.Fore = p.Success; stateChip.SetText(L.T("stateConnected"));
            }
            else if (s.State == SessionState.Connecting)
            {
                stateChip.Back = p.WarningSoft; stateChip.Fore = p.Warning; stateChip.SetText(L.T("stateConnecting"));
            }
            else
            {
                stateChip.Back = p.Surface2; stateChip.Fore = p.Muted; stateChip.SetText(L.T("stateClosed"));
            }
            string ml = mode == "user" ? L.T("modeUser") : mode == "enable" ? L.T("modeEnable") : mode.StartsWith("config") ? L.T("modeConfig") : "";
            promptOptions = s.Hostname.Length > 0 ? new[] { s.Hostname + (ml.Length > 0 ? "   " + ml : ""), s.Hostname } : new[] { s.Host.Target };
            bool open = s.State != SessionState.Closed;
            connBtn.SetText(open ? L.T("disconnect") : L.T("reconnect"));
            connBtn.Icon = open ? "link_off" : "refresh";
            connBtn.Kind = open ? BtnKind.Secondary : BtnKind.Primary;
            quickBtn.Enabled = !s.Busy;
            bool busy = s.Busy;
            if (busyBar.Visible != busy)
            {
                busyBar.Visible = busy;
                LayArea();
            }
            if (busy) busyText.Text = L.T("typing") + "   " + s.Status;
            LayToolbar();
            toolbar.Invalidate();
        }

        private void ToggleConnection()
        {
            if (active == null) return;
            if (active.State == SessionState.Closed) Sessions.StartAsync(active);
            else active.Disconnect();
            UpdateToolbar();
            if (term != null && !active.Visual) term.Focus();
        }

        public void ApplyTermFont()
        {
            if (term != null) term.SetFont();
        }

        private void TerminalMenu()
        {
            ContextMenuStrip m = ThemedMenu.Make();
            bool idle = active.State == SessionState.Connected && !active.Busy;
            if (!active.Visual)
            {
                ThemedMenu.Item(m, L.T("copyAll"), "file_copy", delegate { term.CopyAll(); main.Notify(L.T("copied"), "ok"); });
                ThemedMenu.Item(m, L.T("paste"), "content_paste", delegate { term.Paste(); });
                ThemedMenu.Item(m, L.T("clearScreen"), "clear_all", delegate { active.Term.Clear(); });
                if (active.Host.Kind == "serial" || (active.Host.Kind == "telnet" && !active.Host.Raw)) ThemedMenu.Item(m, L.T("sendBreak"), "bolt", delegate { active.SendBreak(); });
                m.Items.Add(new ToolStripSeparator());
            }
            ThemedMenu.Item(m, L.T("backupConfig"), "backup", delegate { Backup(selected); }).Enabled = idle;
            ThemedMenu.Item(m, L.T("importConfig"), "download", delegate { ImportConfig(selected); }).Enabled = idle;
            ThemedMenu.Item(m, L.T("detectPorts"), "manage_search", delegate { DetectFor(selected); }).Enabled = idle;
            ThemedMenu.Item(m, L.T("editSwitchShort"), "edit", delegate { EditHost(selected); });
            m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem close = ThemedMenu.Item(m, L.T("closeSession"), "close", delegate { CloseSession(active); });
            close.Tag = "danger";
            m.Show(moreBtn, new Point(moreBtn.Width - m.PreferredSize.Width, moreBtn.Height + D(4)));
        }

        private void CloseSession(Session s)
        {
            if (s == null) return;
            if (s.Writing)
            {
                main.Notify(L.T("busyWait"), "warn");
                return;
            }
            Sessions.Close(s);
            if (active == s) ShowOverview();
        }

        private void CloseSessions(List<Session> which, bool all)
        {
            List<Session> free = new List<Session>(which);
            int kept = free.RemoveAll(delegate(Session s) { return s.Writing; });
            int live = free.FindAll(delegate(Session s) { return s.State != SessionState.Closed; }).Count;
            if (free.Count == 0) { if (kept > 0) main.Notify(L.T("busyWait"), "warn"); return; }
            if (live > 0 && !Program.Rendering && !Dialogs.Ask(main, L.T(all ? "closeAllTitle" : "closeOthersTitle"), live == 1 ? L.T("closeOneText") : L.F("closeManyText", live), L.T("closeWord"), L.T("cancel"), "link_off", true)) return;
            bool shown = active != null && free.Contains(active);
            foreach (Session s in free) if (!s.Writing && Sessions.All.Contains(s)) Sessions.Close(s);
            if (shown) ShowOverview();
            if (kept > 0) main.Notify(L.T("closeKept"), "warn");
        }

        private void Reconnect(Session s)
        {
            if (s.Writing) { main.Notify(L.T("busyWait"), "warn"); return; }
            Sessions.Restart(s);
            if (s != active) return;
            if (s.Host.IsRdp) ShowRemote(s);
            else ShowSession(s);
        }

        private void Disconnect(Session s)
        {
            if (s.Writing) { main.Notify(L.T("busyWait"), "warn"); return; }
            if (s.Host.IsRdp) main.Deck.For(s).Stop();
            else s.Disconnect();
        }

        internal static ContextMenuStrip LastMenu;

        private void TabMenu(Session s, Point pt)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            bool open = s.State != SessionState.Closed;
            Host h = Store.FindHost(s.Host.Id);
            ThemedMenu.Item(m, L.T("reconnect"), "refresh", delegate { Reconnect(s); }).Enabled = !s.Writing;
            ThemedMenu.Item(m, L.T("disconnect"), "link_off", delegate { Disconnect(s); }).Enabled = open && !s.Writing;
            if (s.Host.IsRdp) ThemedMenu.Item(m, L.T("fullScreen"), "crop_square", delegate { ShowSession(s); main.Deck.For(s).GoFull(); }).Enabled = s.State == SessionState.Connected;
            else if (h != null)
            {
                m.Items.Add(new ToolStripSeparator());
                ThemedMenu.Item(m, L.T("deployHere"), "rocket_launch", delegate { main.Deploy.Prepare(h, null, null); main.SelectTab(1); });
                ThemedMenu.Item(m, L.T("backupConfig"), "backup", delegate { Backup(h); }).Enabled = !s.Busy;
            }
            m.Items.Add(new ToolStripSeparator());
            if (h != null) ThemedMenu.Item(m, L.T("edit"), "edit", delegate { EditHost(h); }).Enabled = !s.Writing;
            ThemedMenu.Item(m, L.T("closeWord"), "close", delegate { CloseSession(s); }).Enabled = !s.Writing;
            List<Session> others = Sessions.All.FindAll(delegate(Session x) { return x != s; });
            if (others.Count > 0) ThemedMenu.Item(m, L.T("closeOthers"), "close", delegate { CloseSessions(others, false); });
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            LastMenu = m;
            m.Show(strip, pt);
        }

        public void Connect(Host h)
        {
            if (h == null) return;
            Session s = Sessions.For(h.Id);
            if (s == null)
            {
                s = Sessions.Open(h, 120, 32);
            }
            else if (s.State == SessionState.Closed) Sessions.StartAsync(s);
            strip.SetSessions(Sessions.All, s);
            ShowSession(s);
        }

        public static void WireSession(Session s)
        {
            MainForm main = MainForm.Instance;
            s.HostKeyPrompt += delegate(string fp)
            {
                if (Program.Rendering) { s.AnswerHostKey(true); return; }
                Sessions.Post(delegate
                {
                    bool trust = Dialogs.Ask(main, L.T("hostKeyTitle"), L.F("hostKeyText", s.Host.Name, fp.Length > 0 ? fp : "?"), L.T("trust"), L.T("cancel"), "key", false);
                    s.AnswerHostKey(trust);
                });
            };
            s.Notice += delegate(string what)
            {
                Sessions.Post(delegate
                {
                    if (what == "password-rejected") main.Notify(L.T("passwordRejected"), "error");
                    else if (what == "hostkey-changed")
                    {
                        if (Dialogs.Ask(main, L.T("keyChangedTitle"), L.F("keyChangedText", s.Host.Name), L.T("forgetKey"), L.T("cancel"), "warning", true))
                        {
                            Ssh.ForgetKey(s.Host.Address);
                            if (s.Host.Port != 22) Ssh.ForgetKey("[" + s.Host.Address + "]:" + s.Host.Port);
                            Sessions.StartAsync(s);
                        }
                    }
                });
            };
        }

        private void AskPorts(Session s)
        {
            Host h = Store.FindHost(s.Host.Id);
            if (h == null) return;
            using (ChoiceForm f = new ChoiceForm(h))
            {
                DialogResult r = f.ShowDialog(main);
                h.PortsAsked = true;
                Store.ReplaceHost(h);
                if (r != DialogResult.OK) return;
                if (f.Choice == "detect") DetectFor(h);
                else EditHost(h);
            }
        }

        public void DetectFor(Host h)
        {
            if (h == null) return;
            Session s = Sessions.For(h.Id);
            if (s == null || s.State == SessionState.Closed)
            {
                Connect(h);
                s = Sessions.For(h.Id);
            }
            else if (active != s) ShowSession(s);
            if (s.Busy) { main.Notify(L.T("busyWait"), "warn"); return; }
            Session ses = s;
            Thread t = new Thread(delegate()
            {
                try
                {
                    List<PortStatus> found = Deployer.Detect(ses);
                    Sessions.Post(delegate { Sessions.SaveStatus(h.Id, found); ApplyDetected(h.Id, found, true); });
                }
                catch (Exception ex)
                {
                    Log.Warn("Detect on " + h.Name + ": " + ex.Message);
                    Sessions.Post(delegate { Dialogs.Problem(main, L.T("detectFailed"), ex.Message); });
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void ApplyDetected(string hostId, List<PortStatus> found, bool say)
        {
            Host h = Store.FindHost(hostId);
            if (h == null) return;
            h.Ports.Clear();
            foreach (PortStatus st in found) h.Ports.Add(new PortInfo(st.Port, ""));
            h.PortsAsked = true;
            Store.ReplaceHost(h);
            if (say) main.Notify(L.F("portsDetected", found.Count), "ok");
            main.Deploy.SessionsChanged();
        }

        private void HostMenu(Host h, Control at, Point pt)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            Session s = Sessions.For(h.Id);
            ThemedMenu.Item(m, s != null && s.State != SessionState.Closed ? L.T(h.IsRdp ? "openSwitch" : "openTerminal") : L.T("connect"), "play_arrow", delegate { Connect(h); });
            if (!h.IsRdp)
            {
                ThemedMenu.Item(m, L.T("deployHere"), "rocket_launch", delegate { main.Deploy.Prepare(h, null, null); main.SelectTab(1); });
                m.Items.Add(new ToolStripSeparator());
                ThemedMenu.Item(m, L.T("backupConfig"), "backup", delegate { Backup(h); });
                ThemedMenu.Item(m, L.T("importConfig"), "download", delegate { ImportConfig(h); });
            }
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("exportSwitch"), "upload", delegate { Transfer.ExportSwitches(main, new List<Host> { h }, new List<string>(), h.Group, h.Name); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("edit"), "edit", delegate { EditHost(h); });
            ThemedMenu.Item(m, L.T("duplicate"), "content_copy", delegate { Duplicate(h); });
            ThemedMenu.Item(m, L.T("moveTo"), "folder_open", delegate { MoveHosts(new List<Host> { h }); });
            m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem del = ThemedMenu.Item(m, L.T("delete"), "delete", delegate { DeleteHost(h); });
            del.Tag = "danger";
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(at, pt);
        }

        private void AddHost()
        {
            using (HostDialog d = new HostDialog(null, folder ?? ""))
            {
                if (d.ShowDialog(main) != DialogResult.OK || d.Result == null) return;
                Store.ReplaceHost(d.Result);
                ShowHost(d.Result);
                main.Notify(L.F("switchAdded", d.Result.Name), "ok");
            }
        }

        public void EditHost(Host h)
        {
            if (h == null) return;
            using (HostDialog d = new HostDialog(h))
            {
                if (d.ShowDialog(main) != DialogResult.OK || d.Result == null) return;
                Store.ReplaceHost(d.Result);
                selected = d.Result;
                Session open = Sessions.For(h.Id);
                if (open != null && open.Host.Kind != d.Result.Kind)
                {
                    bool shown = open == active;
                    Sessions.Close(open);
                    if (shown) active = null;
                }
                else if (open != null) open.Host.Load(d.Result.ToJson());
                if (active == null) ShowOverview();
                main.Notify(L.T("saved"), "ok");
            }
        }

        private void Duplicate(Host h)
        {
            Host c = h.Clone();
            c.Id = Guid.NewGuid().ToString("N");
            c.Name = L.F("copyOf", h.Name);
            c.LastConnected = DateTime.MinValue;
            Store.ReplaceHost(c);
            ShowHost(c);
        }

        private static void Forget(Host h)
        {
            Session s = Sessions.For(h.Id);
            if (s != null) Sessions.Close(s);
            Store.Hosts.Remove(h);
            if (h.Kind == "demo") DemoSwitch.Forget(h.Id);
        }

        private void DeleteHost(Host h)
        {
            if (AnyBusy(new List<Host> { h })) return;
            if (!Dialogs.Ask(main, L.T(h.IsRdp ? "deleteRdp" : "deleteSwitch"), L.F(h.IsRdp ? "deleteRdpText" : "deleteSwitchText", h.Name), L.T("delete"), L.T("cancel"), "delete", true)) return;
            Forget(h);
            Store.SaveHosts();
            selected = FirstHost();
            ShowOverview();
            main.Notify(L.F("switchDeleted", h.Name), "ok");
        }
    }

    internal sealed class TermFrame : Pane
    {
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.P.Bg);
            Icons.Smooth(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Ui.FillRound(g, r, 12 * Ui.Sc, Theme.T.Bg);
            Ui.StrokeRound(g, r, 12 * Ui.Sc, Theme.P.Dark || Theme.TermMode == "dark" ? Theme.Mix(Theme.T.Bg, Color.White, 0.08f) : Theme.P.Border, Math.Max(1f, Ui.Sc));
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            using (System.Drawing.Drawing2D.GraphicsPath p = Icons.Rounded(new RectangleF(0, 0, Width, Height), 12 * Ui.Sc))
                Region = new Region(p);
        }
    }

    internal sealed class EmptyState : Pane
    {
        private readonly string title, text;
        private readonly Btn action;

        public EmptyState(string title, string text, string actionText, string icon, EventHandler click)
        {
            this.title = title;
            this.text = text;
            BackColor = Color.Transparent;
            if (actionText != null)
            {
                action = new Btn(actionText, icon, BtnKind.Primary, click);
                Controls.Add(action);
            }
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            if (Parent != null) BackColor = Parent.BackColor == Color.Transparent ? Theme.P.Bg : Parent.BackColor;
        }

        private int ContentTop
        {
            get
            {
                int h = Ui.D(72) + Ui.D(16) + Ui.D(28) + Ui.WrapHeight(text, Fonts.Body(14f * Ui.Sc), Math.Min(Width - Ui.D(40), Ui.D(540))) + Ui.D(22) + Ui.D(40);
                return Math.Max(Ui.D(10), (Height - h) / 2);
            }
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (action == null) return;
            int tw = Math.Min(Width - Ui.D(40), Ui.D(540));
            int y = ContentTop + Ui.D(72) + Ui.D(16) + Ui.D(28) + Ui.WrapHeight(text, Fonts.Body(14f * Ui.Sc), tw) + Ui.D(22);
            int total = action.Width;
            int x = (Width - total) / 2;
            action.Location = new Point(x, y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Palette p = Theme.P;
            Icons.Smooth(g);
            int y = ContentTop;
            int s = Ui.D(72);
            Icons.NovaBadge(g, new RectangleF((Width - s) / 2f, y, s, s));
            y += s + Ui.D(16);
            Ui.Text(g, title, Fonts.Head(17f * Ui.Sc), new Rectangle(0, y, Width, Ui.D(28)), p.Text, Ui.Center);
            y += Ui.D(28);
            int tw = Math.Min(Width - Ui.D(40), Ui.D(540));
            TextRenderer.DrawText(g, text, Fonts.Body(14f * Ui.Sc), new Rectangle((Width - tw) / 2, y, tw, Ui.WrapHeight(text, Fonts.Body(14f * Ui.Sc), tw) + Ui.D(4)), p.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }
    }

    internal sealed class SessionStrip : Painted
    {
        private readonly List<Session> sessions = new List<Session>();
        public Session Active;
        public event Action<Session> Selected;
        public event Action<Session> CloseRequested;
        public event Action<Session, Point> MenuRequested;
        private readonly List<Session> hidden = new List<Session>();
        private Rectangle more = Rectangle.Empty;
        private bool overMore;
        private int first;
        private readonly List<KeyValuePair<Rectangle, Session>> tabs = new List<KeyValuePair<Rectangle, Session>>();
        private int hover = -2;
        private bool hoverClose;
        private readonly System.Windows.Forms.Timer tick;

        public SessionStrip()
        {
            Cursor = Cursors.Default;
            tick = new System.Windows.Forms.Timer();
            tick.Interval = 400;
            tick.Tick += delegate { if (sessions.Exists(delegate(Session s) { return s.Busy; })) Invalidate(); };
            tick.Start();
        }

        public void SetSessions(List<Session> all, Session active)
        {
            sessions.Clear();
            sessions.AddRange(all);
            Active = active;
            Invalidate();
        }

        private void LayoutTabs(Graphics g)
        {
            tabs.Clear();
            int x = 0;
            Font f = Fonts.Strong(13.5f * Sc);
            int ow = Ui.Measure(L.T("overview"), f).Width + D(52);
            tabs.Add(new KeyValuePair<Rectangle, Session>(new Rectangle(x, 0, ow, Height), null));
            x += ow + D(6);
            int avail = Width - x;
            hidden.Clear();
            more = Rectangle.Empty;
            int fit = Math.Max(1, (avail + D(6)) / D(140));
            int start = 0, count = sessions.Count;
            if (count > fit)
            {
                avail -= D(66);
                fit = Math.Max(1, (avail + D(6)) / D(140));
                int act = Active == null ? -1 : sessions.IndexOf(Active);
                if (act >= 0 && act < first) first = act;
                if (act >= first + fit) first = act - fit + 1;
                first = Math.Max(0, Math.Min(first, count - fit));
                start = first;
                count = fit;
            }
            else first = 0;
            int each = count == 0 ? 0 : Math.Min(D(230), Math.Max(D(60), (avail + D(6)) / count - D(6)));
            for (int i = 0; i < sessions.Count; i++)
            {
                Session s = sessions[i];
                if (i < start || i >= start + count) { hidden.Add(s); continue; }
                int w = Math.Min(each, Ui.Measure(s.Host.Name, f).Width + D(70));
                tabs.Add(new KeyValuePair<Rectangle, Session>(new Rectangle(x, 0, w, Height), s));
                x += w + D(6);
            }
            if (hidden.Count > 0) more = new Rectangle(x, 0, D(60), Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            LayoutTabs(g);
            Font f = Fonts.Strong(13.5f * Sc);
            for (int i = 0; i < tabs.Count; i++)
            {
                Rectangle r = tabs[i].Key;
                Session s = tabs[i].Value;
                bool act = s == Active;
                bool hv = hover == i;
                RectangleF rr = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1);
                if (act)
                {
                    Ui.FillRound(g, rr, 10 * Sc, p.Surface);
                    Ui.StrokeRound(g, rr, 10 * Sc, p.Border, Math.Max(1f, Sc));
                }
                else if (hv) Ui.FillRound(g, rr, 10 * Sc, p.HoverFill);
                int x = r.X + D(14);
                if (s == null)
                {
                    Icons.Draw(g, "dashboard", new RectangleF(x, r.Y, D(20), r.Height), act ? p.Orange : p.Muted, 19 * Sc, act);
                    Ui.Text(g, L.T("overview"), f, new Rectangle(x + D(26), r.Y, r.Right - x - D(30), r.Height), act ? p.Text : p.Muted, Ui.Left);
                    continue;
                }
                Color dot = s.State == SessionState.Connected ? p.Success : s.State == SessionState.Connecting ? p.Warning : p.Faint;
                if (s.Busy && DateTime.Now.Millisecond < 500) dot = p.Orange;
                float d = 9 * Sc;
                using (SolidBrush br = new SolidBrush(dot)) g.FillEllipse(br, x, r.Y + (r.Height - d) / 2f, d, d);
                Ui.Text(g, s.Host.Name, f, new Rectangle(x + D(18), r.Y, r.Width - D(18) - D(46), r.Height), act ? p.Text : p.Muted, Ui.Left);
                RectangleF cb = new RectangleF(r.Right - D(32), r.Y + (r.Height - D(24)) / 2f, D(24), D(24));
                if (hv || act)
                {
                    if (hv && hoverClose) Ui.FillRound(g, cb, 6 * Sc, p.HoverFill);
                    Icons.Draw(g, "close", cb, hv && hoverClose ? p.Text : p.Faint, 16 * Sc, false);
                }
            }
            if (more.IsEmpty) return;
            if (overMore) Ui.FillRound(g, new RectangleF(more.X + 0.5f, more.Y + 0.5f, more.Width - 1, more.Height - 1), 10 * Sc, p.HoverFill);
            Ui.Text(g, "+" + hidden.Count, f, new Rectangle(more.X + D(10), more.Y, more.Width - D(30), more.Height), p.Muted, Ui.Left);
            Icons.Draw(g, "expand_more", new RectangleF(more.Right - D(26), more.Y, D(18), more.Height), p.Muted, 17 * Sc, false);
        }

        internal bool Shows(Session s) { return tabs.Exists(delegate(KeyValuePair<Rectangle, Session> t) { return t.Value == s && t.Key.Right <= Width; }); }

        internal int TabX(Session s) { return tabs.Find(delegate(KeyValuePair<Rectangle, Session> t) { return t.Value == s; }).Key.X + D(30); }

        private void ShowHidden()
        {
            ContextMenuStrip m = ThemedMenu.Make();
            m.MaximumSize = new Size(D(420), D(460));
            foreach (Session s in hidden)
            {
                Session one = s;
                ThemedMenu.Item(m, s.Host.Name, SwitchesPage.KindIcon(s.Host), delegate { Pick(one); });
            }
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(this, new Point(more.X, Height + D(2)));
        }

        private void Pick(Session s)
        {
            Active = s;
            Invalidate();
            Action<Session> h = Selected;
            if (h != null) h(s);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = -2;
            bool hc = false;
            for (int i = 0; i < tabs.Count; i++)
            {
                if (!tabs[i].Key.Contains(e.Location)) continue;
                h = i;
                hc = tabs[i].Value != null && e.X > tabs[i].Key.Right - D(34);
            }
            bool om = more.Contains(e.Location);
            if (h != hover || hc != hoverClose || om != overMore) { hover = h; hoverClose = hc; overMore = om; Invalidate(); }
            Cursor = h >= 0 || om ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = -2;
            overMore = false;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (more.Contains(e.Location)) { ShowHidden(); return; }
            for (int i = 0; i < tabs.Count; i++)
            {
                if (!tabs[i].Key.Contains(e.Location)) continue;
                Session s = tabs[i].Value;
                if (s != null && (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && e.X > tabs[i].Key.Right - D(34))))
                {
                    Action<Session> c = CloseRequested;
                    if (c != null) c(s);
                    return;
                }
                if (s != null && e.Button == MouseButtons.Right)
                {
                    Action<Session, Point> menu = MenuRequested;
                    if (menu != null) menu(s, e.Location);
                    return;
                }
                if (e.Button == MouseButtons.Left) Pick(s);
                return;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tick.Dispose();
            base.Dispose(disposing);
        }
    }
}

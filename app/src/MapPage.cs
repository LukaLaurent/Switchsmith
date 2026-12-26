using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class MapPage : Pane, IPage
    {
        private readonly MainForm main;
        private readonly TextField search;
        public readonly ItemList List;
        private readonly Dropdown pick;
        private readonly Btn more, check, zoomOut, zoomIn, fit, tune;
        private readonly Label state;
        private readonly Card frame;
        public readonly MapCanvas Canvas;
        private readonly Card spot;
        private readonly Label spotName, spotState;
        private readonly Btn spotOpen, spotEdit, spotRemove;
        private readonly Card hint;
        private readonly Label hintText;
        private readonly Btn hintStop;
        private readonly EmptyState empty;
        private readonly Card panel;
        private readonly ScrollPanel options;
        private readonly Btn dropPicture;
        private readonly Timer timer;
        private readonly HashSet<string> closed = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        private readonly Dictionary<string, FolderRow> folders = new Dictionary<string, FolderRow>(StringComparer.CurrentCultureIgnoreCase);
        private static bool tuning;
        private bool filling;
        private bool? blankShown;

        public MapPage(MainForm main)
        {
            this.main = main;
            BackColor = Theme.P.Bg;
            search = new TextField("", L.T("searchSwitches"), "search", false, false);
            search.Changed += delegate { FillList(); };
            Controls.Add(search);
            List = new ItemList();
            List.Gap = 1;
            List.EmptyNova = false;
            List.HeightOf = delegate { return D(34); };
            List.PaintItem = PaintRow;
            List.ItemClicked += Clicked;
            List.CanDrag = delegate(object o) { return o is FolderRow || Maps.Current.Find(((Host)o).Id) == null; };
            List.DraggedOut += DraggedOut;
            Controls.Add(List);

            pick = new Dropdown();
            pick.Changed += delegate { if (!filling) Switch(Maps.All.Find(delegate(SiteMap m) { return m.Id == pick.Value as string; })); };
            Controls.Add(pick);
            more = new Btn(null, "more_vert", BtnKind.Ghost, delegate { MapMenu(); });
            more.Tip = L.T("mapMenu");
            Controls.Add(more);
            state = Ui.Label("", Fonts.Body(13f * Ui.Sc), Theme.P.Muted);
            state.AutoSize = false;
            state.TextAlign = ContentAlignment.MiddleLeft;
            state.AutoEllipsis = true;
            Controls.Add(state);
            check = new Btn(L.T("mapCheck"), "sensors", BtnKind.Secondary, delegate { CheckNow(); });
            Controls.Add(check);
            zoomOut = new Btn(null, "remove", BtnKind.Ghost, delegate { Canvas.ZoomBy(1 / 1.25f); }) { Tip = L.T("mapZoomOut") };
            zoomIn = new Btn(null, "add", BtnKind.Ghost, delegate { Canvas.ZoomBy(1.25f); }) { Tip = L.T("mapZoomIn") };
            fit = new Btn(null, "fit_screen", BtnKind.Ghost, delegate { Canvas.Fit(); }) { Tip = L.T("mapFit") };
            tune = new Btn(null, "tune", BtnKind.Ghost, delegate { ShowOptions(!tuning); }) { Tip = L.T("mapOptions") };
            foreach (Btn b in new[] { zoomOut, zoomIn, fit, tune }) Controls.Add(b);

            frame = new Card();
            Controls.Add(frame);
            Canvas = new MapCanvas();
            frame.Controls.Add(Canvas);
            Canvas.SelectionChanged += delegate { RefreshSpot(); RefreshHint(); List.Invalidate(); };
            Canvas.ViewChanged += PlaceSpot;
            Canvas.Placed += delegate { Maps.Save(); RefreshAll(); CheckSoon(); };
            Canvas.Moved += Maps.Save;
            Canvas.DeletePressed += RemoveSelected;
            Canvas.Opened += Open;
            Canvas.MenuRequested += SpotMenu;

            spot = new Card();
            spot.Visible = false;
            spot.Behind = delegate(Graphics g) { Canvas.PaintBehind(g, spot); };
            spotName = Ui.Label("", Fonts.Strong(14f * Ui.Sc), Theme.P.Text);
            spotState = Ui.Label("", Fonts.Body(12.5f * Ui.Sc), Theme.P.Muted);
            foreach (Label l in new[] { spotName, spotState }) { l.AutoSize = false; l.AutoEllipsis = true; spot.Controls.Add(l); }
            spotOpen = new Btn(L.T("connect"), "play_arrow", BtnKind.Primary, delegate { Open(One); }).Small();
            spotEdit = new Btn(null, "edit", BtnKind.Ghost, delegate { Edit(One); }).Small();
            spotEdit.Tip = L.T("edit");
            spotRemove = new Btn(null, "delete", BtnKind.Ghost, delegate { RemoveSelected(); }).Small();
            spotRemove.Tip = L.T("mapRemove");
            foreach (Btn b in new[] { spotOpen, spotEdit, spotRemove }) spot.Controls.Add(b);
            Canvas.Controls.Add(spot);

            hint = new Card();
            hint.Visible = false;
            hint.Behind = delegate(Graphics g) { Canvas.PaintBehind(g, hint); };
            hintText = Ui.Label("", Fonts.Strong(13f * Ui.Sc), Theme.P.Text);
            hintText.AutoSize = false;
            hintText.TextAlign = ContentAlignment.MiddleLeft;
            hintText.AutoEllipsis = true;
            hint.Controls.Add(hintText);
            hintStop = new Btn(null, "close", BtnKind.Ghost, delegate { Canvas.StopPlacing(); }).Small();
            hint.Controls.Add(hintStop);
            Canvas.Controls.Add(hint);
            empty = new EmptyState(L.T("mapEmpty"), L.T("mapEmptyText"), L.T("mapPicture"), "image", delegate { ChoosePicture(); });
            frame.Controls.Add(empty);

            panel = new Card();
            panel.Title = L.T("mapOptions");
            panel.Icon = "tune";
            Controls.Add(panel);
            options = new ScrollPanel();
            options.BackColor = options.Content.BackColor = Theme.P.Surface;
            panel.Controls.Add(options);
            dropPicture = new Btn(L.T("mapNoPicture"), "delete", BtnKind.Secondary, delegate { Maps.DropPicture(Maps.Current); Maps.Save(); Open(Maps.Current); }).Small();
            BuildOptions();

            timer = new Timer();
            timer.Interval = 1000;
            timer.Tick += delegate { Tick(); };
            timer.Start();
            Store.HostsChanged += HostsChanged;
            Open(Maps.Current);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { timer.Dispose(); Store.HostsChanged -= HostsChanged; }
            base.Dispose(disposing);
        }

        private static int D(float v) { return Ui.D(v); }

        private Host One
        {
            get
            {
                if (Canvas.Selected.Count != 1) return null;
                foreach (string id in Canvas.Selected) return Store.FindHost(id);
                return null;
            }
        }

        public void Shown()
        {
            RefreshAll();
            if (Store.Settings.MapAuto) CheckNow();
        }

        private void HostsChanged()
        {
            if (IsDisposed) return;
            Canvas.Selected.RemoveWhere(delegate(string id) { return Store.FindHost(id) == null; });
            RefreshAll();
        }

        public void Open(SiteMap m)
        {
            Maps.Current = m;
            filling = true;
            pick.Items.Clear();
            foreach (SiteMap x in Maps.All) pick.Items.Add(new DropItem(x.Name, x.Id) { Icon = "map" });
            pick.SelectValue(m.Id);
            pick.Invalidate();
            filling = false;
            Canvas.Show(m);
            RefreshAll();
        }

        private void Switch(SiteMap m)
        {
            if (m == null) return;
            Open(m);
            Maps.Save();
            CheckSoon();
        }

        private void RefreshAll()
        {
            FillList();
            RefreshState();
            RefreshSpot();
            RefreshHint();
            dropPicture.Enabled = Maps.Current.Picture.Length > 0;
            Canvas.Invalidate();
        }

        private List<Host> Placed
        {
            get
            {
                List<Host> l = new List<Host>();
                foreach (MapSpot s in Maps.Current.Spots)
                {
                    Host h = Store.FindHost(s.Host);
                    if (h != null) l.Add(h);
                }
                return l;
            }
        }

        private void RefreshState()
        {
            int up = 0, down = 0;
            List<Host> placed = Placed;
            foreach (Host h in placed)
            {
                Reach r = MapCheck.Of(h);
                if (r == Reach.Up) up++;
                else if (r == Reach.Down) down++;
            }
            state.Text = placed.Count == 0 ? "" : MapCheck.Running && up + down == 0 ? L.T("mapChecking") : up + down == 0 ? L.T("mapNotChecked") : L.F(down == 0 ? "mapUp" : "mapUpDown", up, down);
            Tips.Set(state, state.Text);
            check.Enabled = placed.Count > 0;
        }

        private void RefreshHint()
        {
            int n = Canvas.Placing.Count;
            hint.Visible = n > 0;
            bool blank = n == 0 && Maps.Current.Picture.Length == 0 && Placed.Count == 0;
            if (blankShown != blank) { blankShown = blank; empty.Visible = blank; Canvas.Visible = !blank; }
            if (n > 0) hintText.Text = n == 1 ? L.F("mapPlaceOne", Canvas.Placing[0].Name) : L.F("mapPlaceMany", n);
            Lay();
        }

        private void RefreshSpot()
        {
            int n = Canvas.Selected.Count;
            Host h = One;
            spot.Visible = n > 0 && Canvas.Placing.Count == 0;
            if (n == 0) return;
            spotOpen.Visible = spotEdit.Visible = h != null;
            spotName.Text = h != null ? h.Name : L.F("mapSelected", n);
            if (h != null)
            {
                Session s = Sessions.For(h.Id);
                bool open = s != null && s.State != SessionState.Closed;
                string text = L.T(open ? h.IsRdp ? "openSwitch" : "openTerminal" : "connect");
                if (spotOpen.Text != text) spotOpen.SetText(text);
                Reach r = MapCheck.Of(h);
                long ms = MapCheck.DelayOf(h);
                spotState.Text = h.Kind == "demo" ? L.T("mapLab") : h.Target + ", " + (r == Reach.Up ? ms >= 0 ? L.F("mapUpMs", ms) : L.T("mapUpOne") : L.T(r == Reach.Down ? "mapDownOne" : r == Reach.None ? "mapNone" : "mapNotChecked"));
                spotState.ForeColor = r == Reach.Down ? Theme.P.Danger : Theme.P.Muted;
            }
            else { spotState.Text = L.T("mapSelectedText"); spotState.ForeColor = Theme.P.Muted; }
            PlaceSpot();
        }

        private void PlaceSpot()
        {
            if (!spot.Visible) return;
            Host one = One;
            int buttons = one == null ? spotRemove.Width : spotOpen.Width + spotEdit.Width + spotRemove.Width + D(8);
            int text = Math.Max(Ui.Measure(spotName.Text, spotName.Font).Width, Ui.Measure(spotState.Text, spotState.Font).Width) + D(8);
            int room = Math.Min(D(520), Canvas.Width - D(24));
            bool wide = room - buttons - D(44) >= D(150);
            int w = wide ? Math.Min(room, text + buttons + D(44)) : room, h = D(wide ? 62 : 102);
            Rectangle at = new Rectangle((Canvas.Width - w) / 2, Canvas.Height - h - D(12), w, h);
            MapSpot s = one == null ? null : Maps.Current.Find(one.Id);
            if (s != null)
            {
                Rectangle marker = new Rectangle(Canvas.At(s), Size.Empty);
                marker.Inflate(D(60), Canvas.Radius + D(30));
                if (marker.IntersectsWith(at)) at.Y = D(12);
            }
            spot.Bounds = at;
            int tw = wide ? w - buttons - D(44) : w - D(32);
            spotName.Bounds = new Rectangle(D(16), D(10), tw, D(21));
            spotState.Bounds = new Rectangle(D(16), D(31), tw, D(20));
            int x = wide ? w - buttons - D(12) : D(14), y = wide ? (h - spotRemove.Height) / 2 : D(58);
            if (one != null)
            {
                spotOpen.Location = new Point(x, y);
                spotEdit.Location = new Point(spotOpen.Right + D(6), y);
                x = spotEdit.Right + D(2);
            }
            spotRemove.Location = new Point(x, y);
            spot.Invalidate();
        }

        private int AddLevel(List<object> items, string parent, int depth, string q)
        {
            int count = 0;
            foreach (object item in Store.Level(parent))
            {
                Host h = item as Host;
                if (h != null)
                {
                    if (q.Length > 0 && h.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0 && h.Address.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    items.Add(h);
                    count++;
                    continue;
                }
                string path = (string)item;
                FolderRow row;
                if (!folders.TryGetValue(path, out row)) folders[path] = row = new FolderRow();
                row.Path = path;
                row.Depth = depth;
                row.Open = q.Length > 0 || !closed.Contains(path);
                List<object> inside = new List<object>();
                bool named = q.Length > 0 && Store.LeafOf(path).IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0;
                row.Count = AddLevel(inside, path, depth + 1, named ? "" : q);
                count += row.Count;
                if (row.Count == 0) continue;
                items.Add(row);
                if (row.Open) items.AddRange(inside);
            }
            return count;
        }

        private void FillList()
        {
            List<object> items = new List<object>();
            AddLevel(items, "", 0, search.Text.Trim());
            List.EmptyTitle = L.T(Store.Hosts.Count == 0 ? "mapNoHosts" : "mapNoMatch");
            List.EmptyText = Store.Hosts.Count == 0 ? L.T("mapNoHostsText") : null;
            List.SetItems(items, null);
        }

        private static List<Host> Inside(string path)
        {
            return Store.Hosts.FindAll(delegate(Host h) { return Store.Inside(h.Group, path); });
        }

        private void PaintRow(Graphics g, Rectangle r, object item, bool sel, bool hover)
        {
            Palette p = Theme.P;
            FolderRow f = item as FolderRow;
            Host h = item as Host;
            ItemList.Row(g, r, h != null && Canvas.Selected.Contains(h.Id), hover);
            if (f != null)
            {
                int x = r.X + D(12) + Math.Min(f.Depth, 6) * D(14);
                Icons.Draw(g, f.Open ? "expand_more" : "chevron_right", new RectangleF(x, r.Y, D(18), r.Height), p.Muted, 17 * Ui.Sc, false);
                Icons.Draw(g, f.Open ? "folder_open" : "folder", new RectangleF(x + D(19), r.Y, D(20), r.Height), p.Teal, 18 * Ui.Sc, true);
                int on = 0;
                List<Host> all = Inside(f.Path);
                foreach (Host i in all) if (Maps.Current.Find(i.Id) != null) on++;
                string n = on + "/" + all.Count;
                Font small = Fonts.Body(12f * Ui.Sc);
                int nw = Ui.Measure(n, small).Width;
                Ui.Text(g, Store.LeafOf(f.Path), Fonts.Strong(13.5f * Ui.Sc), new Rectangle(x + D(46), r.Y, r.Right - x - D(46) - nw - D(26), r.Height), p.Text, Ui.Left);
                Ui.Text(g, n, small, new Rectangle(r.Right - D(16) - nw, r.Y, nw + D(2), r.Height), p.Muted, Ui.Left);
                return;
            }
            bool placed = Maps.Current.Find(h.Id) != null;
            int depth = h.Group.Length == 0 ? 0 : Math.Min(h.Group.Split('/').Length, 7);
            int ix = r.X + D(14) + depth * D(14) + (depth > 0 ? D(3) : 0);
            Icons.Draw(g, SwitchesPage.KindIcon(h), new RectangleF(ix, r.Y, D(20), r.Height), placed ? MapCanvas.ColorOf(MapCheck.Of(h)) : p.Muted, 18 * Ui.Sc, false);
            Ui.Text(g, h.Name, Fonts.Strong(13.5f * Ui.Sc), new Rectangle(ix + D(29), r.Y, r.Right - ix - D(29) - D(44), r.Height), placed ? p.Text : p.Muted, Ui.Left);
            if (placed || hover) Icons.Draw(g, placed ? "check" : "add", new RectangleF(r.Right - D(36), r.Y, D(20), r.Height), placed ? p.Muted : p.Orange, 18 * Ui.Sc, false);
        }

        private void Clicked(object item, Point pt)
        {
            FolderRow f = item as FolderRow;
            if (f != null)
            {
                int x = D(12) + Math.Min(f.Depth, 6) * D(14);
                if (pt.X < x + D(20))
                {
                    if (!closed.Remove(f.Path)) closed.Add(f.Path);
                    FillList();
                    return;
                }
            }
            List<Host> all = f != null ? Inside(f.Path) : new List<Host> { (Host)item };
            List<Host> free = all.FindAll(delegate(Host h) { return Maps.Current.Find(h.Id) == null; });
            if (free.Count > 0) { Canvas.StartPlacing(free); return; }
            Canvas.StopPlacing();
            Canvas.Choose(all.ConvertAll(delegate(Host h) { return h.Id; }));
            if (all.Count == 1) Canvas.Reveal(all[0].Id);
        }

        private void DraggedOut(object item, Point screen, bool dropped)
        {
            FolderRow f = item as FolderRow;
            if (Canvas.Placing.Count == 0)
            {
                List<Host> free = (f != null ? Inside(f.Path) : new List<Host> { (Host)item }).FindAll(delegate(Host h) { return Maps.Current.Find(h.Id) == null; });
                if (free.Count == 0) return;
                Canvas.StartPlacing(free);
            }
            Point p = Canvas.PointToClient(screen);
            bool over = Canvas.ClientRectangle.Contains(p);
            Canvas.Ghost(over ? p : new Point(-1, -1));
            if (dropped && over) Canvas.PlaceAt(p);
            if (dropped) Canvas.StopPlacing();
        }

        private void Open(Host h)
        {
            if (h == null) return;
            main.SelectTab(0);
            main.Switches.Connect(h);
        }

        private void Edit(Host h) { if (h != null) main.Switches.EditHost(h); }

        private void RemoveSelected()
        {
            if (Canvas.Selected.Count == 0) return;
            HashSet<string> gone = new HashSet<string>(Canvas.Selected);
            Maps.Current.Spots.RemoveAll(delegate(MapSpot s) { return gone.Contains(s.Host); });
            Maps.Save();
            Canvas.Choose(new string[0]);
            RefreshAll();
        }

        private void SpotMenu(Host h, Point pt)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            if (h != null && Canvas.Selected.Count < 2)
            {
                ThemedMenu.Item(m, spotOpen.Text, "play_arrow", delegate { Open(h); });
                ThemedMenu.Item(m, L.T("edit"), "edit", delegate { Edit(h); });
                m.Items.Add(new ToolStripSeparator());
            }
            if (h != null) ThemedMenu.Item(m, L.T("mapRemove"), "delete", delegate { RemoveSelected(); });
            else
            {
                ThemedMenu.Item(m, L.T("mapPicture"), "image", delegate { ChoosePicture(); });
                ThemedMenu.Item(m, L.T("mapFit"), "fit_screen", delegate { Canvas.Fit(); });
            }
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(Canvas, pt);
        }

        private void MapMenu()
        {
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("mapNew"), "add", delegate { NewMap(); });
            ThemedMenu.Item(m, L.T("rename"), "edit", delegate { Rename(); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("mapImport"), "download", delegate { ImportMap(); });
            ThemedMenu.Item(m, L.T("mapExport"), "upload", delegate { ExportMap(); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("mapDelete"), "delete", delegate { DeleteMap(); }).Tag = "danger";
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(more, new Point(0, more.Height + D(4)));
        }

        private void NewMap()
        {
            string name = Dialogs.Input(main, L.T("mapNew"), L.T("mapName"), Maps.FreeName(L.T("tabMap")), "map");
            if (string.IsNullOrEmpty(name)) return;
            SiteMap m = new SiteMap { Name = Maps.FreeName(name) };
            Maps.All.Add(m);
            Switch(m);
        }

        private void Rename()
        {
            SiteMap m = Maps.Current;
            string name = Dialogs.Input(main, L.T("rename"), L.T("mapName"), m.Name, "map");
            if (string.IsNullOrEmpty(name) || name == m.Name) return;
            m.Name = "";
            m.Name = Maps.FreeName(name);
            Switch(m);
        }

        private void DeleteMap()
        {
            SiteMap m = Maps.Current;
            if (!Dialogs.Ask(main, L.T("mapDelete"), L.F("mapDeleteText", m.Name), L.T("delete"), L.T("cancel"), "delete", true)) return;
            Maps.Remove(m);
            Open(Maps.Current);
        }

        private void ChoosePicture()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = L.T("mapPictures") + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff";
                if (d.ShowDialog(main) != DialogResult.OK) return;
                UsePicture(d.FileName);
            }
        }

        public void UsePicture(string path)
        {
            try
            {
                Maps.SetPicture(Maps.Current, File.ReadAllBytes(path));
                Maps.Save();
                Open(Maps.Current);
            }
            catch (Exception ex)
            {
                Log.Error("Map picture: " + ex.Message);
                Dialogs.Problem(main, L.T("oops"), L.T("mapBadPicture"));
            }
        }

        private void ExportMap()
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = L.T("mapFiles") + " (*.json)|*.json";
                d.FileName = Store.SafeName(Maps.Current.Name) + ".json";
                if (d.ShowDialog(main) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(d.FileName, Json.Write(Maps.Export(Maps.Current)), new UTF8Encoding(false));
                    main.Notify(L.T("mapExported"), "ok");
                }
                catch (Exception ex) { Log.Error("Map export: " + ex.Message); Dialogs.Problem(main, L.T("oops"), ex.Message); }
            }
        }

        private void ImportMap()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = L.T("mapFiles") + " (*.json)|*.json";
                if (d.ShowDialog(main) != DialogResult.OK) return;
                try
                {
                    int added;
                    SiteMap m = Maps.Import(Json.ParseObj(File.ReadAllText(d.FileName, Encoding.UTF8)), out added);
                    if (m == null) throw new FormatException(L.F("mapNotFile", Path.GetFileName(d.FileName)));
                    Open(m);
                    CheckSoon();
                    main.Notify(added == 0 ? L.F("mapImported", m.Name) : L.F("mapImportedAdded", m.Name, added), "ok");
                }
                catch (Exception ex) { Log.Error("Map import: " + ex.Message); Dialogs.Problem(main, L.T("importFailed"), ex.Message); }
            }
        }

        private void CheckSoon() { if (Store.Settings.MapAuto) CheckNow(); }

        public void CheckNow()
        {
            MapCheck.Start(Placed, Store.Settings.MapWait, Store.Settings.MapPort, delegate
            {
                Sessions.Post(delegate { if (IsDisposed) return; RefreshState(); RefreshSpot(); Canvas.Invalidate(); List.Invalidate(); });
            });
            RefreshState();
        }

        private void Tick()
        {
            if (!Visible || Parent == null || main.WindowState == FormWindowState.Minimized || !Store.Settings.MapAuto) return;
            if ((DateTime.Now - MapCheck.Last).TotalSeconds >= Store.Settings.MapEvery) CheckNow();
        }

        private void BuildOptions()
        {
            Settings s = Store.Settings;
            Pane c = options.Content;
            int w = D(300) - D(40), y = 0;
            y = Head(c, L.T("mapBackground"), y, w);
            Btn choose = new Btn(L.T("mapPicture"), "image", BtnKind.Secondary, delegate { ChoosePicture(); }).Small();
            choose.Location = new Point(0, y);
            c.Controls.Add(choose);
            y = choose.Bottom + D(8);
            dropPicture.Location = new Point(0, y);
            c.Controls.Add(dropPicture);
            y = dropPicture.Bottom + D(22);
            y = Head(c, L.T("mapMarkers"), y, w);
            y = Pick(c, L.T("mapSize"), new[] { L.T("mapSmall"), L.T("mapMedium"), L.T("mapLarge") }, s.MapSize, y, w, delegate(int i) { s.MapSize = i; });
            y = Flip(c, L.T("mapNames"), null, s.MapNames, y, w, delegate(bool v) { s.MapNames = v; });
            y = Flip(c, L.T("mapAddresses"), null, s.MapAddress, y, w, delegate(bool v) { s.MapAddress = v; });
            y = Flip(c, L.T("mapLock"), L.T("mapLockHint"), s.MapLock, y, w, delegate(bool v) { s.MapLock = v; }) + D(10);
            y = Head(c, L.T("mapPing"), y, w);
            y = Flip(c, L.T("mapAuto"), L.T("mapAutoHint"), s.MapAuto, y, w, delegate(bool v) { s.MapAuto = v; if (v) CheckNow(); });
            int[] every = { 10, 30, 60, 300 }, wait = { 500, 1000, 3000 };
            y = Pick(c, L.T("mapEvery"), new[] { "10 s", "30 s", "1 min", "5 min" }, Math.Max(0, Array.IndexOf(every, s.MapEvery)), y, w, delegate(int i) { s.MapEvery = every[i]; });
            y = Pick(c, L.T("mapWait"), new[] { "0.5 s", "1 s", "3 s" }, Math.Max(0, Array.IndexOf(wait, s.MapWait)), y, w, delegate(int i) { s.MapWait = wait[i]; });
            y = Flip(c, L.T("mapPort"), L.T("mapPortHint"), s.MapPort, y, w, delegate(bool v) { s.MapPort = v; CheckNow(); });
            options.SetContentHeight(y);
        }

        private static int Head(Pane c, string text, int y, int w)
        {
            Label l = Ui.Label(text, Fonts.Strong(12.5f * Ui.Sc), Theme.P.Muted);
            l.Location = new Point(0, y);
            c.Controls.Add(l);
            return y + D(28);
        }

        private int Flip(Pane c, string text, string more, bool value, int y, int w, Action<bool> set)
        {
            Toggle t = new Toggle(value);
            t.Location = new Point(w - t.Width, y);
            t.Changed += delegate { set(t.Checked); Store.SaveSettings(); Canvas.Invalidate(); PlaceSpot(); };
            c.Controls.Add(t);
            Label l = Ui.Label(text, Fonts.Strong(13.5f * Ui.Sc), Theme.P.Text);
            l.AutoSize = false;
            int tw = w - t.Width - D(12), h = Ui.WrapHeight(text, l.Font, tw) + D(2);
            l.Bounds = new Rectangle(0, y + D(1), tw, h);
            c.Controls.Add(l);
            y = l.Bottom;
            if (more != null)
            {
                Label m = Ui.Label(more, Fonts.Body(12.5f * Ui.Sc), Theme.P.Muted);
                m.AutoSize = false;
                m.Bounds = new Rectangle(0, y + D(2), tw, Ui.WrapHeight(more, m.Font, tw) + D(2));
                c.Controls.Add(m);
                y = m.Bottom;
            }
            return Math.Max(y, t.Bottom) + D(14);
        }

        private int Pick(Pane c, string text, string[] items, int at, int y, int w, Action<int> set)
        {
            Label l = Ui.Label(text, Fonts.Strong(13.5f * Ui.Sc), Theme.P.Text);
            l.Location = new Point(0, y);
            c.Controls.Add(l);
            Segmented s = new Segmented(items, at);
            s.Stretch = true;
            s.Bounds = new Rectangle(0, y + D(24), w, s.Height);
            s.Changed += delegate { set(s.SelectedIndex); Store.SaveSettings(); Canvas.Invalidate(); PlaceSpot(); };
            c.Controls.Add(s);
            return s.Bottom + D(16);
        }

        public void ShowOptions(bool on)
        {
            tuning = on;
            Lay();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Lay();
        }

        private void Lay()
        {
            if (options == null || empty == null || Width < 100) return;
            int m = D(18), side = D(264), bar = D(40), y = D(18);
            search.Bounds = new Rectangle(m, y, side, bar);
            List.Bounds = new Rectangle(m, y + bar + D(12), side, Height - y - bar - D(12) - m);
            int x = m + side + D(18), right = Width - m;
            pick.Bounds = new Rectangle(x, y, D(200), bar);
            more.Location = new Point(pick.Right + D(4), y + (bar - more.Height) / 2);
            int rx = right;
            tune.Kind = tuning ? BtnKind.Secondary : BtnKind.Ghost;
            foreach (Btn b in new[] { tune, fit, zoomIn, zoomOut })
            {
                rx -= b.Width;
                b.Location = new Point(rx, y + (bar - b.Height) / 2);
                b.Invalidate();
            }
            rx -= check.Width + D(8);
            check.Location = new Point(rx, y + (bar - check.Height) / 2);
            state.Bounds = new Rectangle(more.Right + D(8), y, Math.Max(0, rx - more.Right - D(16)), bar);
            Tips.Set(state, state.Text);
            int top = y + bar + D(12), pw = tuning ? D(300) : 0;
            panel.Visible = tuning;
            panel.Bounds = new Rectangle(right - D(300), top, D(300), Height - top - m);
            options.Bounds = new Rectangle(D(20), D(58), D(300) - D(26), Math.Max(10, panel.Height - D(58) - D(14)));
            frame.Bounds = new Rectangle(x, top, right - x - (tuning ? pw + D(14) : 0), Height - top - m);
            empty.Bounds = new Rectangle(D(10), D(10), frame.Width - D(20), frame.Height - D(20));
            Rectangle inner = new Rectangle(1, 1, frame.Width - 3, frame.Height - 3);
            if (Canvas.Bounds != inner)
            {
                Canvas.Bounds = inner;
                using (System.Drawing.Drawing2D.GraphicsPath p = Icons.Rounded(new RectangleF(0, 0, inner.Width, inner.Height), 13 * Ui.Sc)) Canvas.Region = new Region(p);
            }
            if (hint.Visible)
            {
                int hw = Math.Min(Canvas.Width - D(24), Ui.Measure(hintText.Text, hintText.Font).Width + D(82));
                hint.Bounds = new Rectangle((Canvas.Width - hw) / 2, D(12), hw, D(46));
                hintText.Bounds = new Rectangle(D(18), D(6), hw - D(66), D(34));
                hintStop.Location = new Point(hw - hintStop.Width - D(8), (D(46) - hintStop.Height) / 2);
            }
            PlaceSpot();
        }
    }
}

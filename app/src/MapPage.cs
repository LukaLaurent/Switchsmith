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
        private readonly Card strip, style, group;
        private readonly Btn toolCable, toolText, toolPicture;
        private readonly Dropdown kinds;
        private readonly Segmented textSize;
        private readonly Swatches cableColors, textColors;
        private readonly Btn styleEdit, styleRemove, groupRemove;
        private readonly Label groupName;
        public readonly ItemList GroupList;
        private Segmented backs;
        private readonly Card panel;
        private readonly ScrollPanel options;
        private readonly Timer timer;
        private readonly HashSet<string> closed = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        private readonly Dictionary<string, FolderRow> folders = new Dictionary<string, FolderRow>(StringComparer.CurrentCultureIgnoreCase);
        private static bool tuning;
        private bool filling;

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
            List.CanDrag = delegate(object o) { return SpotOf(o) == null; };
            List.ContextRequested += ListMenu;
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
            Canvas.SelectionChanged += delegate { RefreshCards(); List.Invalidate(); };
            Canvas.ViewChanged += PlaceCards;
            Canvas.Changed += delegate { Maps.Save(); RefreshAll(); CheckSoon(); };
            Canvas.ToolChanged += RefreshCards;
            Canvas.TextWanted += NewText;
            Canvas.DeletePressed += RemoveSelected;
            Canvas.Opened += OpenItem;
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
            hintStop = new Btn(null, "close", BtnKind.Ghost, delegate { Canvas.Stop(); }).Small();
            hint.Controls.Add(hintStop);
            Canvas.Controls.Add(hint);

            strip = Floating();
            strip.Visible = true;
            toolCable = new Btn(null, "cable", BtnKind.Ghost, delegate { Toggle(MapTool.Cable); }) { Tip = L.T("mapCable") };
            toolText = new Btn(null, "text_fields", BtnKind.Ghost, delegate { Toggle(MapTool.Text); }) { Tip = L.T("mapText") };
            toolPicture = new Btn(null, "image", BtnKind.Ghost, delegate { ChoosePicture(); }) { Tip = L.T("mapPicture") };
            foreach (Btn b in new[] { toolCable, toolText, toolPicture }) strip.Controls.Add(b);

            style = Floating();
            kinds = new Dropdown();
            foreach (string k in MapStyle.Kinds) kinds.Items.Add(new DropItem(L.T("cable_" + k), k));
            kinds.Changed += delegate { if (!filling) Restyle(); };
            textSize = new Segmented(new[] { L.T("mapSmall"), L.T("mapMedium"), L.T("mapLarge") }, 1);
            textSize.Changed += delegate { if (!filling) Restyle(); };
            cableColors = new Swatches(MapStyle.Colors);
            List<string> inks = new List<string>(MapStyle.Colors);
            inks.Insert(0, "auto");
            textColors = new Swatches(inks.ToArray());
            cableColors.Changed += Restyle;
            textColors.Changed += Restyle;
            styleEdit = new Btn(null, "edit", BtnKind.Ghost, delegate { EditText(Note); }).Small();
            styleEdit.Tip = L.T("mapEditText");
            styleRemove = new Btn(null, "delete", BtnKind.Ghost, delegate { RemoveSelected(); }).Small();
            styleRemove.Tip = L.T("mapRemove");
            foreach (Control c in new Control[] { kinds, textSize, cableColors, textColors, styleEdit, styleRemove }) style.Controls.Add(c);

            group = Floating();
            groupName = Ui.Label("", Fonts.Strong(14f * Ui.Sc), Theme.P.Text);
            groupName.AutoSize = false;
            groupName.AutoEllipsis = true;
            groupName.TextAlign = ContentAlignment.MiddleLeft;
            group.Controls.Add(groupName);
            groupRemove = new Btn(null, "delete", BtnKind.Ghost, delegate { RemoveSelected(); }).Small();
            groupRemove.Tip = L.T("mapRemove");
            group.Controls.Add(groupRemove);
            GroupList = new ItemList();
            GroupList.BackColor = Theme.P.Surface;
            GroupList.Gap = 1;
            GroupList.EmptyNova = false;
            GroupList.EmptyTitle = L.T("mapGroupEmpty");
            GroupList.HeightOf = delegate { return D(44); };
            GroupList.PaintItem = PaintInside;
            GroupList.ItemClicked += delegate(object o, Point pt) { if (pt.X > GroupList.Width - D(44)) Open((Host)o); };
            GroupList.Activated += delegate(object o) { Open(o as Host); };
            GroupList.ContextRequested += delegate(object o, Point pt) { HostMenu((Host)o, GroupList, pt); };
            group.Controls.Add(GroupList);

            panel = new Card();
            panel.Title = L.T("mapOptions");
            panel.Icon = "tune";
            Controls.Add(panel);
            options = new ScrollPanel();
            options.BackColor = options.Content.BackColor = Theme.P.Surface;
            panel.Controls.Add(options);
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

        private static Card Floating(MapCanvas canvas)
        {
            Card c = new Card { Visible = false };
            c.Behind = delegate(Graphics g) { canvas.PaintBehind(g, c); };
            canvas.Controls.Add(c);
            return c;
        }

        private Card Floating() { return Floating(Canvas); }

        private string OneId
        {
            get
            {
                if (Canvas.Selected.Count == 1) foreach (string id in Canvas.Selected) return id;
                return "";
            }
        }

        private MapSpot Spot { get { return Maps.Current.SpotOf(OneId); } }
        private MapNote Note { get { return Maps.Current.NoteOf(OneId); } }
        private MapCable Cable { get { return Maps.Current.CableOf(OneId); } }

        private Host One
        {
            get
            {
                MapSpot s = Spot;
                return s == null || s.IsFolder ? null : Store.FindHost(s.Host);
            }
        }

        private static MapSpot SpotOf(object row)
        {
            FolderRow f = row as FolderRow;
            return f != null ? Maps.Current.FindFolder(f.Path) : Maps.Current.Find(((Host)row).Id);
        }

        private static object Thing(object row)
        {
            FolderRow f = row as FolderRow;
            return f != null ? (object)f.Path : row;
        }

        public void Shown()
        {
            RefreshAll();
            CheckSoon();
        }

        private void HostsChanged()
        {
            if (IsDisposed) return;
            Canvas.Selected.RemoveWhere(delegate(string id) { MapSpot s = Maps.Current.SpotOf(id); return s != null && !s.Known; });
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
            RefreshCards();
            backs.SelectedIndex = BackIndex;
            Canvas.Invalidate();
        }

        private List<Host> Placed
        {
            get
            {
                List<Host> l = new List<Host>();
                foreach (MapSpot s in Maps.Current.Spots)
                    foreach (Host h in s.Hosts) if (!l.Contains(h)) l.Add(h);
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
            state.Text = placed.Count == 0 ? "" : MapCheck.Running && up + down == 0 ? L.T("mapChecking") : up + down == 0 ? "" : L.F(down == 0 ? "mapUp" : "mapUpDown", up, down);
            Tips.Set(state, state.Text);
            check.Enabled = placed.Count > 0;
        }

        private void RefreshHint()
        {
            string text = "";
            string folder = Canvas.Placing as string;
            Host h = Canvas.Placing as Host;
            if (Canvas.Placing != null) text = L.F("mapPlaceOne", h != null ? h.Name : Store.LeafOf(folder));
            else if (Canvas.Tool == MapTool.Text) text = L.T("mapTextHint");
            else if (Canvas.Tool == MapTool.Cable) text = Canvas.CableFrom == null ? L.T("mapCableFirst") : L.F("mapCableSecond", Canvas.CableFrom.Title);
            else if (Store.Hosts.Count > 0 && Placed.Count == 0 && !Maps.Current.Spots.Exists(delegate(MapSpot s) { return s.Known; })) text = L.T("mapStart");
            hint.Visible = text.Length > 0;
            hintStop.Visible = Canvas.Busy;
            hintText.Text = text;
        }

        private void RefreshCards()
        {
            RefreshHint();
            MapSpot s = Spot;
            MapNote n = Note;
            MapCable c = Cable;
            bool busy = Canvas.Busy;
            bool cable = Canvas.Tool == MapTool.Cable || !busy && c != null, text = Canvas.Tool == MapTool.Text || !busy && n != null;
            Look(toolCable, Canvas.Tool == MapTool.Cable);
            Look(toolText, Canvas.Tool == MapTool.Text);
            style.Visible = cable || text;
            if (style.Visible)
            {
                filling = true;
                Settings set = Store.Settings;
                kinds.Visible = cableColors.Visible = cable;
                textSize.Visible = textColors.Visible = text;
                kinds.SelectValue(busy || c == null ? set.MapCableKind : c.Kind);
                cableColors.Value = busy || c == null ? set.MapCableColor : c.Color;
                textSize.SelectedIndex = busy || n == null ? set.MapTextSize : n.Size;
                textColors.Value = busy || n == null ? set.MapTextColor : n.Color;
                textColors.Auto = Maps.Current.Back == "picture" ? Theme.Charcoal : Theme.P.Text;
                styleEdit.Visible = !busy && text;
                styleRemove.Visible = !busy;
                filling = false;
            }
            group.Visible = !busy && s != null && s.IsFolder;
            if (group.Visible)
            {
                groupName.Text = s.Title;
                List<Host> inside = s.Hosts;
                inside.Sort(delegate(Host a, Host b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
                GroupList.SetItems(inside, GroupList.SelectedItem);
            }
            RefreshSpot();
            Lay();
        }

        private static void Look(Btn b, bool on)
        {
            b.Kind = on ? BtnKind.Secondary : BtnKind.Ghost;
            b.Invalidate();
        }

        private void Restyle()
        {
            Settings set = Store.Settings;
            MapNote n = Note;
            MapCable c = Cable;
            if (Canvas.Tool == MapTool.Cable || !Canvas.Busy && c != null)
            {
                set.MapCableKind = kinds.Value as string;
                set.MapCableColor = cableColors.Value;
                if (!Canvas.Busy) { c.Kind = set.MapCableKind; c.Color = set.MapCableColor; Maps.Save(); }
            }
            else
            {
                set.MapTextSize = textSize.SelectedIndex;
                set.MapTextColor = textColors.Value;
                if (!Canvas.Busy && n != null) { n.Size = set.MapTextSize; n.Color = set.MapTextColor; Maps.Save(); }
            }
            Store.SaveSettings();
            Canvas.Invalidate();
            PlaceCards();
        }

        private void Toggle(MapTool tool)
        {
            if (Canvas.Tool == tool) Canvas.Stop();
            else Canvas.StartTool(tool, null);
        }

        private void NewText(PointF at)
        {
            string text = Dialogs.Input(main, L.T("mapText"), L.T("mapTextLabel"), "", "text_fields");
            if (string.IsNullOrEmpty(text)) return;
            AddText(text, at);
        }

        public void AddText(string text, PointF at)
        {
            MapNote n = new MapNote { Text = text, X = at.X, Y = at.Y, Color = Store.Settings.MapTextColor, Size = Store.Settings.MapTextSize };
            Maps.Current.Notes.Add(n);
            Maps.Save();
            Canvas.Stop();
            Canvas.Choose(n.Id);
        }

        private void EditText(MapNote n)
        {
            if (n == null) return;
            string text = Dialogs.Input(main, L.T("mapEditText"), L.T("mapTextLabel"), n.Text, "text_fields");
            if (string.IsNullOrEmpty(text)) return;
            n.Text = text;
            Maps.Save();
            Canvas.Invalidate();
            PlaceCards();
        }

        private void RefreshSpot()
        {
            int n = Canvas.Selected.Count;
            Host h = One;
            spot.Visible = !Canvas.Busy && (h != null || n > 1);
            if (!spot.Visible) return;
            spotOpen.Visible = spotEdit.Visible = h != null;
            spotName.Text = h != null ? h.Name : L.F("mapSelected", n);
            if (h != null)
            {
                string text = OpenText(h);
                if (spotOpen.Text != text) spotOpen.SetText(text);
                spotState.Text = StateText(h);
                spotState.ForeColor = MapCheck.Of(h) == Reach.Down ? Theme.P.Danger : Theme.P.Muted;
            }
            else { spotState.Text = L.T("mapSelectedText"); spotState.ForeColor = Theme.P.Muted; }
            PlaceCards();
        }

        private static string OpenText(Host h)
        {
            Session s = Sessions.For(h.Id);
            bool open = s != null && s.State != SessionState.Closed;
            return L.T(open ? h.IsRdp ? "openSwitch" : "openTerminal" : "connect");
        }

        private static string StateText(Host h)
        {
            if (h.Kind == "demo") return L.T("mapLab");
            Reach r = MapCheck.Of(h);
            long ms = MapCheck.DelayOf(h);
            return r == Reach.Down ? h.Target + ", " + L.T("mapDownOne") : r == Reach.Up ? h.Target + ", " + (ms >= 0 ? L.F("mapUpMs", ms) : L.T("mapUpOne")) : h.Target;
        }

        private void PaintInside(Graphics g, Rectangle r, object item, bool sel, bool hover)
        {
            Palette p = Theme.P;
            Host h = (Host)item;
            ItemList.Row(g, r, sel, hover);
            Reach state = MapCheck.Of(h);
            Icons.Draw(g, SwitchesPage.KindIcon(h), new RectangleF(r.X + D(12), r.Y, D(20), r.Height), MapCanvas.ColorOf(state), 18 * Ui.Sc, false);
            int x = r.X + D(42), w = r.Right - x - D(40);
            Ui.Text(g, h.Name, Fonts.Strong(13f * Ui.Sc), new Rectangle(x, r.Y + D(4), w, D(19)), p.Text, Ui.Left);
            Ui.Text(g, StateText(h), Fonts.Body(12f * Ui.Sc), new Rectangle(x, r.Y + D(22), w, D(18)), state == Reach.Down ? p.Danger : p.Muted, Ui.Left);
            Icons.Draw(g, "play_arrow", new RectangleF(r.Right - D(34), r.Y, D(22), r.Height), p.Orange, 20 * Ui.Sc, true);
        }

        private Rectangle DockAt(int w, int h, Point avoid)
        {
            Rectangle at = new Rectangle((Canvas.Width - w) / 2, Canvas.Height - h - D(12), w, h);
            Rectangle marker = new Rectangle(avoid, Size.Empty);
            marker.Inflate(D(60), Canvas.Radius + D(30));
            if (avoid.X >= 0 && marker.IntersectsWith(at)) at.Y = hint.Visible ? hint.Bottom + D(8) : D(12);
            return at;
        }

        private void PlaceCards()
        {
            Point none = new Point(-1, -1);
            int room = Math.Min(D(560), Canvas.Width - D(24));
            if (spot.Visible)
            {
                Host one = One;
                int buttons = one == null ? spotRemove.Width : spotOpen.Width + spotEdit.Width + spotRemove.Width + D(8);
                int text = Math.Max(Ui.Measure(spotName.Text, spotName.Font).Width, Ui.Measure(spotState.Text, spotState.Font).Width) + D(8);
                bool wide = room - buttons - D(44) >= D(150);
                int w = wide ? Math.Min(room, text + buttons + D(44)) : room, h = D(wide ? 62 : 102);
                spot.Bounds = DockAt(w, h, one == null ? none : Canvas.At(Spot));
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
            if (style.Visible)
            {
                bool cable = kinds.Visible;
                Control first = cable ? (Control)kinds : textSize, second = cable ? cableColors : textColors;
                kinds.Size = new Size(D(190), D(38));
                int buttons = (styleEdit.Visible ? styleEdit.Width : 0) + (styleRemove.Visible ? styleRemove.Width : 0);
                int all = first.Width + second.Width + buttons + D(12 + 14 + 12) + (buttons > 0 ? D(10) : 0);
                bool wide = all <= room;
                int w = wide ? all : Math.Max(first.Width + buttons + D(34), second.Width + D(24)), h = D(wide ? 58 : 100);
                Point avoid = Canvas.Busy ? none : Cable != null ? Canvas.MiddleOf(Cable) : Note != null ? Canvas.MiddleOf(Note) : none;
                style.Bounds = DockAt(w, h, avoid);
                int row = D(58);
                first.Location = new Point(D(12), (row - first.Height) / 2);
                second.Location = wide ? new Point(first.Right + D(14), (row - second.Height) / 2) : new Point(D(12), D(56));
                int x = w - D(10);
                if (styleRemove.Visible) { x -= styleRemove.Width; styleRemove.Location = new Point(x, (row - styleRemove.Height) / 2); }
                if (styleEdit.Visible) { x -= styleEdit.Width; styleEdit.Location = new Point(x, (row - styleEdit.Height) / 2); }
                style.Invalidate();
            }
            if (group.Visible)
            {
                int w = Math.Min(D(280), Canvas.Width - D(84)), most = Canvas.Height - D(24) - D(60);
                int rows = GroupList.Items.Count == 0 ? D(96) : Math.Min(most, GroupList.Total + D(2));
                MapSpot s = Spot;
                Point c = Canvas.At(s);
                int gap = Math.Max(Canvas.Radius + D(16), Math.Min(D(170), Ui.Measure(s.Title + " (" + GroupList.Items.Count + ")", Fonts.Strong(12.5f * Ui.Sc)).Width + D(14)) / 2 + D(8)), x = c.X + gap + w + D(12) <= Canvas.Width || c.X < Canvas.Width / 2 ? c.X + gap : c.X - gap - w;
                int h = rows + D(60);
                group.Bounds = new Rectangle(Math.Max(D(64), Math.Min(Canvas.Width - w - D(12), x)), Math.Max(D(12), Math.Min(Canvas.Height - h - D(12), c.Y - D(40))), w, h);
                groupName.Bounds = new Rectangle(D(18), D(8), w - D(70), D(36));
                groupRemove.Location = new Point(w - groupRemove.Width - D(10), D(10));
                GroupList.Bounds = new Rectangle(D(6), D(48), w - D(12), rows);
                group.Invalidate();
            }
            strip.Invalidate();
            if (hint.Visible) hint.Invalidate();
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

        private void PaintRow(Graphics g, Rectangle r, object item, bool sel, bool hover)
        {
            Palette p = Theme.P;
            FolderRow f = item as FolderRow;
            Host h = item as Host;
            MapSpot spotted = SpotOf(item), around = h != null && spotted == null ? Maps.Current.GroupOf(h) : null;
            ItemList.Row(g, r, spotted != null && Canvas.Selected.Contains(spotted.Id), hover);
            if (f != null)
            {
                int x = r.X + D(12) + Math.Min(f.Depth, 6) * D(14);
                Icons.Draw(g, f.Open ? "expand_more" : "chevron_right", new RectangleF(x, r.Y, D(18), r.Height), p.Muted, 17 * Ui.Sc, false);
                Icons.Draw(g, f.Open ? "folder_open" : "folder", new RectangleF(x + D(19), r.Y, D(20), r.Height), p.Teal, 18 * Ui.Sc, true);
                string n = Maps.Inside(f.Path).Count.ToString();
                Font small = Fonts.Body(12f * Ui.Sc);
                int nw = Ui.Measure(n, small).Width;
                Ui.Text(g, Store.LeafOf(f.Path), Fonts.Strong(13.5f * Ui.Sc), new Rectangle(x + D(46), r.Y, r.Right - x - D(46) - nw - D(54), r.Height), p.Text, Ui.Left);
                if (spotted != null || hover) Icons.Draw(g, spotted != null ? "check" : "add", new RectangleF(r.Right - D(36), r.Y, D(20), r.Height), spotted != null ? p.Muted : p.Orange, 18 * Ui.Sc, false);
                Ui.Text(g, n, small, new Rectangle(r.Right - D(44) - nw, r.Y, nw + D(2), r.Height), p.Muted, Ui.Left);
                return;
            }
            bool placed = spotted != null || around != null;
            int depth = h.Group.Length == 0 ? 0 : Math.Min(h.Group.Split('/').Length, 7);
            int ix = r.X + D(14) + depth * D(14) + (depth > 0 ? D(3) : 0);
            Icons.Draw(g, SwitchesPage.KindIcon(h), new RectangleF(ix, r.Y, D(20), r.Height), placed ? MapCanvas.ColorOf(MapCheck.Of(h)) : p.Muted, 18 * Ui.Sc, false);
            Ui.Text(g, h.Name, Fonts.Strong(13.5f * Ui.Sc), new Rectangle(ix + D(29), r.Y, r.Right - ix - D(29) - D(44), r.Height), placed ? p.Text : p.Muted, Ui.Left);
            if (placed || hover) Icons.Draw(g, around != null ? "folder" : placed ? "check" : "add", new RectangleF(r.Right - D(36), r.Y, D(20), r.Height), placed ? p.Muted : p.Orange, 18 * Ui.Sc, false);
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
            Show(item);
        }

        private void Show(object item)
        {
            MapSpot s = SpotOf(item);
            Host h = item as Host;
            MapSpot around = s == null && h != null ? Maps.Current.GroupOf(h) : null;
            if (s == null && around == null) { Canvas.StartPlacing(Thing(item)); return; }
            Canvas.Stop();
            GroupList.SelectItem(null);
            Canvas.Choose((s ?? around).Id);
            if (around != null) GroupList.SelectItem(h);
            Canvas.FlyTo(s ?? around);
        }

        private void ListMenu(object item, Point pt)
        {
            MapSpot s = SpotOf(item);
            Host h = item as Host;
            ContextMenuStrip m = ThemedMenu.Make();
            if (s != null || h != null && Maps.Current.GroupOf(h) != null) ThemedMenu.Item(m, L.T("mapShow"), "map", delegate { Show(item); });
            if (s == null) ThemedMenu.Item(m, L.T("mapAdd"), "add", delegate { Canvas.StartPlacing(Thing(item)); });
            else ThemedMenu.Item(m, L.T("mapRemove"), "delete", delegate { Remove(new List<string> { s.Id }); });
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(List, pt);
        }

        private void DraggedOut(object item, Point screen, bool dropped)
        {
            if (Canvas.Placing == null)
            {
                if (SpotOf(item) != null) return;
                Canvas.StartPlacing(Thing(item));
            }
            Point p = Canvas.PointToClient(screen);
            bool over = Canvas.ClientRectangle.Contains(p);
            Canvas.Ghost(over ? p : new Point(-1, -1));
            if (dropped && over) Canvas.PlaceAt(p);
            if (dropped) Canvas.Stop();
        }

        private void OpenItem(object item)
        {
            MapSpot s = item as MapSpot;
            if (item is MapNote) EditText((MapNote)item);
            else if (s != null && !s.IsFolder) Open(Store.FindHost(s.Host));
        }

        private void Open(Host h)
        {
            if (h == null) return;
            main.SelectTab(0);
            main.Switches.Connect(h);
        }

        private void Edit(Host h) { if (h != null) main.Switches.EditHost(h); }

        private void RemoveSelected() { Remove(new List<string>(Canvas.Selected)); }

        private void Remove(List<string> ids)
        {
            if (ids.Count == 0) return;
            Maps.Current.Remove(ids);
            Maps.Save();
            Canvas.Choose();
            RefreshAll();
        }

        private void HostMenu(Host h, Control over, Point pt)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, OpenText(h), "play_arrow", delegate { Open(h); });
            ThemedMenu.Item(m, L.T("edit"), "edit", delegate { Edit(h); });
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(over, pt);
        }

        private void SpotMenu(object item, Point pt)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            MapSpot s = item as MapSpot;
            MapNote n = item as MapNote;
            Host h = s == null || s.IsFolder ? null : Store.FindHost(s.Host);
            bool one = Canvas.Selected.Count < 2;
            if (h != null && one)
            {
                ThemedMenu.Item(m, OpenText(h), "play_arrow", delegate { Open(h); });
                ThemedMenu.Item(m, L.T("edit"), "edit", delegate { Edit(h); });
            }
            if (n != null && one) ThemedMenu.Item(m, L.T("mapEditText"), "edit", delegate { EditText(n); });
            if (s != null && one) ThemedMenu.Item(m, L.T("mapCableFrom"), "cable", delegate { Canvas.StartTool(MapTool.Cable, s); });
            if (item != null)
            {
                if (one && !(item is MapCable)) m.Items.Add(new ToolStripSeparator());
                ThemedMenu.Item(m, L.T("mapRemove"), "delete", delegate { RemoveSelected(); });
            }
            else
            {
                PointF at = Canvas.ToMap(pt);
                ThemedMenu.Item(m, L.T("mapCable"), "cable", delegate { Canvas.StartTool(MapTool.Cable, null); });
                ThemedMenu.Item(m, L.T("mapText"), "text_fields", delegate { NewText(new PointF((float)SiteMap.Clamp(at.X), (float)SiteMap.Clamp(at.Y))); });
                m.Items.Add(new ToolStripSeparator());
                ThemedMenu.Item(m, L.T("mapPicture"), "image", delegate { ChoosePicture(); });
                ThemedMenu.Item(m, L.T("mapFit"), "fit_screen", delegate { Canvas.Fit(); });
            }
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(Canvas, pt);
        }

        private static int BackIndex { get { return Maps.Current.Back == "grid" ? 1 : Maps.Current.Back == "picture" ? 2 : 0; } }

        private void UseBack(int i)
        {
            SiteMap m = Maps.Current;
            if (i == 2 && m.Picture.Length == 0) { ChoosePicture(); backs.SelectedIndex = BackIndex; return; }
            m.Back = i == 1 ? "grid" : i == 2 ? "picture" : "plan";
            Maps.Save();
            Open(m);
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

        private void CheckSoon() { if (Store.Settings.MapPing) CheckNow(); }

        public void CheckNow()
        {
            MapCheck.Start(Placed, Store.Settings.MapWait, Store.Settings.MapPort, delegate
            {
                Sessions.Post(delegate { if (IsDisposed) return; RefreshState(); RefreshSpot(); Canvas.Invalidate(); List.Invalidate(); GroupList.Invalidate(); });
            });
            RefreshState();
        }

        private void Tick()
        {
            if (!Visible || Parent == null || main.WindowState == FormWindowState.Minimized || !Store.Settings.MapPing) return;
            if ((DateTime.Now - MapCheck.Last).TotalSeconds >= Store.Settings.MapEvery) CheckNow();
        }

        private void BuildOptions()
        {
            Settings s = Store.Settings;
            Pane c = options.Content;
            int w = D(300) - D(40), y = 0;
            y = Head(c, L.T("mapBackground"), y, w);
            Btn choose = new Btn(L.T("mapPicture"), "image", BtnKind.Secondary, delegate { ChoosePicture(); }).Small();
            backs = new Segmented(new[] { L.T("mapBackPlan"), L.T("mapBackGrid"), L.T("mapBackPicture") }, BackIndex);
            backs.Stretch = true;
            backs.Bounds = new Rectangle(0, y, w, backs.Height);
            backs.Changed += delegate { UseBack(backs.SelectedIndex); };
            c.Controls.Add(backs);
            choose.Location = new Point(0, backs.Bottom + D(10));
            c.Controls.Add(choose);
            y = choose.Bottom + D(22);
            y = Head(c, L.T("mapMarkers"), y, w);
            y = Pick(c, L.T("mapSize"), new[] { L.T("mapSmall"), L.T("mapMedium"), L.T("mapLarge") }, s.MapSize, y, w, delegate(int i) { s.MapSize = i; });
            y = Flip(c, L.T("mapNames"), null, s.MapNames, y, w, delegate(bool v) { s.MapNames = v; });
            y = Flip(c, L.T("mapAddresses"), null, s.MapAddress, y, w, delegate(bool v) { s.MapAddress = v; });
            y = Flip(c, L.T("mapLock"), L.T("mapLockHint"), s.MapLock, y, w, delegate(bool v) { s.MapLock = v; }) + D(10);
            y = Head(c, L.T("mapPing"), y, w);
            y = Flip(c, L.T("mapAuto"), L.T("mapAutoHint"), s.MapPing, y, w, delegate(bool v) { s.MapPing = v; if (v) CheckNow(); });
            int[] every = { 10, 30, 60, 300 }, wait = { 500, 1000, 3000 };
            y = Pick(c, L.T("mapEvery"), new[] { "10 s", "30 s", "1 min", "5 min" }, Math.Max(0, Array.IndexOf(every, s.MapEvery)), y, w, delegate(int i) { s.MapEvery = every[i]; });
            y = Pick(c, L.T("mapWait"), new[] { "0.5 s", "1 s", "3 s" }, Math.Max(0, Array.IndexOf(wait, s.MapWait)), y, w, delegate(int i) { s.MapWait = wait[i]; });
            y = Flip(c, L.T("mapPort"), L.T("mapPortHint"), s.MapPort, y, w, delegate(bool v) { s.MapPort = v; CheckSoon(); });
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
            t.Changed += delegate { set(t.Checked); Store.SaveSettings(); Canvas.Invalidate(); PlaceCards(); };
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
            s.Changed += delegate { set(s.SelectedIndex); Store.SaveSettings(); Canvas.Invalidate(); PlaceCards(); };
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
            if (options == null || Width < 100) return;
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
            Rectangle inner = new Rectangle(1, 1, frame.Width - 3, frame.Height - 3);
            if (Canvas.Bounds != inner)
            {
                Canvas.Bounds = inner;
                using (System.Drawing.Drawing2D.GraphicsPath p = Icons.Rounded(new RectangleF(0, 0, inner.Width, inner.Height), 13 * Ui.Sc)) Canvas.Region = new Region(p);
            }
            int bw = toolCable.Width, by = D(6);
            foreach (Btn b in new[] { toolCable, toolText, toolPicture }) { b.Location = new Point(D(5), by); by = b.Bottom + D(2); }
            strip.Bounds = new Rectangle(D(12), D(12), bw + D(11), by + D(5));
            if (hint.Visible)
            {
                int stop = hintStop.Visible ? D(46) : 0, left = strip.Right + D(8);
                int hw = Math.Min(Canvas.Width - left - D(12), Ui.Measure(hintText.Text, hintText.Font).Width + D(40) + stop);
                hint.Bounds = new Rectangle(Math.Max(left, (Canvas.Width - hw) / 2), D(12), hw, D(46));
                hintText.Bounds = new Rectangle(D(18), D(6), hw - D(20) - stop, D(34));
                hintStop.Location = new Point(hw - hintStop.Width - D(8), (D(46) - hintStop.Height) / 2);
            }
            PlaceCards();
        }
    }
}

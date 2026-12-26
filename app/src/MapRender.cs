using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Switchsmith
{
    internal static partial class DevRender
    {
        private static string Plan(string dir)
        {
            string path = Path.Combine(dir, "plan.png");
            using (Bitmap b = new Bitmap(1800, 1100))
            using (Graphics g = Graphics.FromImage(b))
            using (Pen wall = new Pen(Color.FromArgb(70, 78, 88), 12))
            using (Pen thin = new Pen(Color.FromArgb(120, 130, 140), 6))
            using (Font f = new Font("Segoe UI", 26))
            using (SolidBrush ink = new SolidBrush(Color.FromArgb(120, 130, 140)))
            {
                g.Clear(Color.White);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.DrawRectangle(wall, 60, 60, 1680, 980);
                int[] xs = { 460, 860, 1260 };
                foreach (int x in xs) { g.DrawLine(thin, x, 60, x, 440); g.DrawLine(thin, x, 660, x, 1040); }
                foreach (int y in new[] { 440, 660 })
                    for (int i = 0; i < 4; i++) { int from = i == 0 ? 60 : xs[i - 1], to = i == 3 ? 1740 : xs[i]; g.DrawLine(thin, from, y, to - 110, y); g.DrawArc(thin, to - 200, y - 90, 180, 180, 180, 90); }
                string[] names = { "Office 1", "Office 2", "Meeting", "Server room", "Workshop", "Storage", "Reception", "Canteen" };
                for (int i = 0; i < 8; i++) g.DrawString(names[i], f, ink, (i % 4 == 0 ? 60 : xs[i % 4 - 1]) + 20, i < 4 ? 80 : 980);
                b.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
            return path;
        }

        private static void Drag(Control c, Point from, Point to)
        {
            Mouse(c, 0x200, from.X, from.Y, 0);
            Mouse(c, 0x201, from.X, from.Y, 1);
            for (int i = 1; i <= 8; i++) Mouse(c, 0x200, from.X + (to.X - from.X) * i / 8, from.Y + (to.Y - from.Y) * i / 8, 1);
            Mouse(c, 0x202, to.X, to.Y, 0);
        }

        private static ToolStrip OpenMenu()
        {
            return menuShown != null && !menuShown.IsDisposed && menuShown.Visible ? menuShown : null;
        }

        private static ToolStrip menuShown;

        private static string MenuText()
        {
            ToolStrip m = OpenMenu();
            if (m == null) return "no menu";
            List<string> l = new List<string>();
            foreach (ToolStripItem i in m.Items) if (!(i is ToolStripSeparator)) l.Add(i.Text);
            return string.Join("|", l.ToArray());
        }

        private static void MenuClick(int at)
        {
            ToolStrip m = OpenMenu();
            ToolStripItem i = m.Items[at];
            ((ContextMenuStrip)m).Close();
            i.PerformClick();
        }

        private static int ListY(ItemList l, Predicate<object> which)
        {
            int y = 0;
            foreach (object o in l.Items) { if (which(o)) return y + Ui.D(17); y += Ui.D(35); }
            return -1;
        }

        private static void MapCheckUi(MainForm f, string dir)
        {
            Store.Hosts.Clear();
            Store.Folders.Clear();
            string[] names = { "SW-CORE-01", "SW-FLOOR1-A", "SW-FLOOR1-B", "SW-FLOOR2-A", "SW-WAREHOUSE", "Supervision PC", "SW-LAB" };
            for (int i = 0; i < names.Length; i++)
            {
                Host h = new Host { Name = names[i], Address = i == 3 || i == 4 ? "switch" + i + ".invalid" : "127.0.0." + (i + 1), Kind = i == 5 ? "rdp" : i == 6 ? "demo" : "ssh", DemoModel = i == 6 ? "OS6360-PH48" : "" };
                h.Group = i == 0 || i == 5 ? "" : Store.EnsureFolder(i < 4 ? "Head office" : "Warehouse");
                if (h.IsRdp) h.Port = 3389;
                Store.Hosts.Add(h);
            }
            Store.SaveHosts();
            ThemedMenu.Made = delegate(ContextMenuStrip x) { menuShown = x; };
            f.SelectTab(5);
            Pump(300);
            MapPage page = f.Map;
            MapCanvas c = page.Canvas;
            Predicate<object> core1 = delegate(object o) { return o is Host && ((Host)o).Name == "SW-CORE-01"; }, floor = delegate(object o) { return o is Host && ((Host)o).Name == "SW-FLOOR1-A"; };
            Predicate<object> office = delegate(object o) { return o is FolderRow && ((FolderRow)o).Path == "Head office"; }, ware = delegate(object o) { return o is FolderRow && ((FolderRow)o).Path == "Warehouse"; };
            SiteMap m = Maps.Current;
            Host core = Store.Hosts[0], pc = Store.Hosts[5], lab = Store.Hosts[6];
            Point centre = new Point(c.Width / 2, c.Height / 2);
            Say(c.Visible && m.Back == "plan", "a new map shows the floor plan");
            Pump(300);
            Shot(f, Path.Combine(dir, "map-0-start.png"));

            Click(page.List, Ui.D(120), ListY(page.List, core1));
            Pump(100);
            Say(c.Placing == core, "a click on a connection starts placing it");
            Click(c, c.Width * 83 / 100, c.Height * 22 / 100);
            Pump(150);
            Say(m.Find(core.Id) != null && !c.Busy && c.Selected.Contains(m.Find(core.Id).Id), "a click on the map places it");
            Click(page.List, Ui.D(120), ListY(page.List, office));
            Mouse(c, 0x200, centre.X, centre.Y, 0);
            Pump(60);
            Shot(f, Path.Combine(dir, "map-1-placing.png"));
            Click(c, c.Width * 25 / 100, c.Height * 28 / 100);
            Pump(200);
            MapSpot group = m.FindFolder("Head office");
            Say(group != null && m.Spots.Count == 2 && page.GroupList.Visible && page.GroupList.Items.Count == 3, "a folder is one marker that shows its connections");
            Shot(f, Path.Combine(dir, "map-2-group.png"));
            Point to = page.List.PointToClient(c.PointToScreen(new Point(c.Width * 45 / 100, c.Height * 80 / 100)));
            Drag(page.List, new Point(Ui.D(120), ListY(page.List, ware)), to);
            Pump(200);
            MapSpot depot = m.FindFolder("Warehouse");
            Say(depot != null && m.Spots.Count == 3 && !c.Busy, "a folder can be dragged from the list");
            Say(MapCheck.Of(core) == Reach.Unknown && !MapCheck.Running && MapCheck.Last == DateTime.MinValue, "nothing is pinged by default");

            c.StartTool(MapTool.Cable, null);
            Store.Settings.MapCableKind = "fiber";
            Point a = c.At(m.Find(core.Id)), b = c.At(group), d = c.At(depot);
            Click(c, a.X, a.Y);
            Mouse(c, 0x200, centre.X, centre.Y, 0);
            Pump(80);
            Shot(f, Path.Combine(dir, "map-3-cable.png"));
            Click(c, b.X, b.Y);
            Say(m.Cables.Count == 1 && m.Cables[0].Kind == "fiber" && c.Tool == MapTool.Cable, "two clicks add a cable");
            Drag(c, b, d);
            Say(m.Cables.Count == 2, "a cable can be dragged from one marker to another");
            m.Cables[1].Kind = "console"; m.Cables[1].Color = "purple";
            m.Link(depot.Id, m.Find(core.Id).Id, "orange", "group");
            m.Link(depot.Id, m.Find(core.Id).Id, "green", "wireless");
            SendMessage(c.Handle, 0x100, (IntPtr)(int)Keys.Escape, IntPtr.Zero);
            Say(!c.Busy, "Escape leaves the cable tool");
            Point mid = c.MiddleOf(m.Cables[0]);
            Click(c, mid.X, mid.Y);
            Pump(100);
            Swatches colors = Find<Swatches>(page, delegate(Swatches x) { return x.Visible; });
            Say(colors != null && c.Selected.Contains(m.Cables[0].Id), "a click selects a cable and shows its settings");
            Click(colors, Ui.D(26 * 5 + 13), Ui.D(16));
            Say(m.Cables[0].Color == "red" && Store.Settings.MapCableColor == "red", "the color of a cable can be changed");
            Shot(f, Path.Combine(dir, "map-4-cables.png"));

            page.AddText("Server room", new PointF(0.85f, 0.32f));
            page.AddText("Main site", new PointF(0.5f, 0.5f));
            m.Notes[1].Size = 2; m.Notes[1].Color = "blue";
            c.Choose(m.Notes[1].Id);
            Pump(80);
            Say(m.Notes.Count == 2, "texts are added");
            Point n = c.MiddleOf(m.Notes[1]);
            Drag(c, n, new Point(n.X + Ui.D(40), n.Y + Ui.D(6)));
            Say(Math.Abs(c.MiddleOf(m.Notes[1]).X - n.X - Ui.D(40)) <= Ui.D(1), "a text can be dragged");
            Shot(f, Path.Combine(dir, "map-5-texts.png"));

            float z = c.Zoom;
            Click(page.List, Ui.D(120), ListY(page.List, core1));
            WaitFor(delegate { return !c.Flying; }, 3000);
            Point near = c.At(m.Find(core.Id));
            Say(c.Zoom > z * 2 && Math.Abs(near.X - c.Width / 2) < 3 && Math.Abs(near.Y - c.Height / 2) < 3 && c.Selected.Contains(m.Find(core.Id).Id), "a click on a placed connection zooms on it");
            Shot(f, Path.Combine(dir, "map-6-zoom.png"));
            c.Fit();
            Click(page.List, Ui.D(120), ListY(page.List, floor));
            WaitFor(delegate { return !c.Flying; }, 3000);
            Pump(100);
            Say(c.Selected.Contains(group.Id) && page.GroupList.SelectedItem == Store.Hosts[1], "a connection of a placed folder shows its folder");
            c.Fit();

            Point at = c.At(group);
            Store.Settings.MapLock = true;
            Drag(c, at, new Point(at.X + Ui.D(60), at.Y));
            Say(c.At(group) == at, "locked markers stay in place");
            Store.Settings.MapLock = false;
            m.Place(pc.Id, 0.6, 0.2);
            c.Choose(m.Find(pc.Id).Id);
            SendMessage(c.Handle, 0x100, (IntPtr)(int)Keys.Delete, IntPtr.Zero);
            Say(m.Find(pc.Id) == null && Store.Hosts.Count == 7, "Delete takes it off the map and keeps the connection");

            Mouse(page.List, 0x204, Ui.D(120), ListY(page.List, core1), 2);
            Pump(150);
            Say(MenuText() == L.T("mapShow") + "|" + L.T("mapRemove"), "right click on a placed connection: " + MenuText());
            MenuClick(1);
            Pump(150);
            Say(m.Find(core.Id) == null && m.Cables.Count == 1, "it removes the connection and its cables");
            Mouse(page.List, 0x204, Ui.D(120), ListY(page.List, core1), 2);
            Pump(150);
            Say(MenuText() == L.T("mapAdd"), "right click on another one: " + MenuText());
            MenuClick(0);
            Pump(100);
            Say(c.Placing == core, "it adds the connection");
            Click(c, c.Width * 83 / 100, c.Height * 22 / 100);
            m.Link(m.Find(core.Id).Id, group.Id, "blue", "fiber");
            m.Link(m.Find(core.Id).Id, depot.Id, "orange", "group");
            m.Cables.RemoveAt(0);
            m.Link(group.Id, depot.Id, "green", "copper");

            page.CheckNow();
            WaitFor(delegate { return !MapCheck.Running; }, 20000);
            Pump(300);
            Say(MapCheck.Of(core) == Reach.Up && MapCheck.Of(group.Hosts) == Reach.Down, "Check now shows green and red");
            c.Choose(group.Id);
            Shot(f, Path.Combine(dir, "map-7-checked.png"));

            foreach (string lang in new[] { "en", "fr" })
            {
                L.Lang = Store.Settings.Language = lang;
                Theme.Apply(lang == "en" ? "light" : "dark", "dark");
                f.Rebuild();
                Pump(300);
                page = f.Map;
                page.Canvas.Choose(group.Id);
                Shot(f, Path.Combine(dir, "map-8-" + lang + ".png"));
                page.ShowOptions(true);
                page.Canvas.Choose(m.Cables[0].Id);
                Pump(200);
                Shot(f, Path.Combine(dir, "map-9-settings-" + lang + ".png"));
                page.Canvas.Choose(m.Notes[1].Id);
                Pump(100);
                Shot(f, Path.Combine(dir, "map-10-text-" + lang + ".png"));
                page.Canvas.StartTool(MapTool.Cable, null);
                Pump(100);
                Shot(f, Path.Combine(dir, "map-11-tool-" + lang + ".png"));
                page.Canvas.Stop();
                page.ShowOptions(false);
                page.Canvas.StartTool(MapTool.Text, null);
                Pump(100);
                Shot(f, Path.Combine(dir, "map-12-texttool-" + lang + ".png"));
                page.Canvas.Stop();
            }
            page.UsePicture(Plan(dir));
            Pump(200);
            Say(m.Back == "picture" && page.Canvas.World.Width == 1800, "my own picture replaces the floor plan");
            Shot(f, Path.Combine(dir, "map-13-picture.png"));
            m.Back = "grid";
            page.Open(m);
            Shot(f, Path.Combine(dir, "map-14-grid.png"));
            m.Back = "plan";
            page.Open(m);
            if (f.Width == 1280)
            {
                L.Lang = Store.Settings.Language = "en";
                m.Name = "Head office";
                m.Notes[1].X = 0.83; m.Notes[1].Y = 0.5;
                Theme.Apply("light", "light");
                f.Rebuild();
                Pump(400);
                page = f.Map;
                page.Canvas.Choose(group.Id);
                Shot(f, Path.Combine(dir, "map-site.png"));
            }
            page.Canvas.Choose(depot.Id);
            Pump(200);
            Click(page.GroupList, page.GroupList.Width - Ui.D(20), Ui.D(20));
            WaitFor(delegate { return Sessions.For(lab.Id) != null && Sessions.For(lab.Id).Visual && Sessions.StatusOf(lab.Id).Count > 0; }, 20000);
            Idle(lab);
            Say(f.Tab == 0 && Sessions.For(lab.Id).State == SessionState.Connected, "the play button of a folder connects");

            int forms = Application.OpenForms.Count;
            f.Close();
            Say(!f.IsDisposed && f.Visible && Application.OpenForms.Count == forms, "closing stays in the same window");
            Shot(f, Path.Combine(dir, "closing.png"));
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            WaitFor(delegate { return f.IsDisposed; }, 15000);
            Say(f.IsDisposed && Sessions.All.Count == 0, "then the window closes, " + sw.ElapsedMilliseconds + " ms");
            MainForm quick = new MainForm(0) { StartPosition = FormStartPosition.Manual, Location = new Point(-32000, 10), ShowInTaskbar = false };
            quick.Show();
            quick.Close();
            Say(quick.IsDisposed, "without a session it closes at once");
        }
    }
}

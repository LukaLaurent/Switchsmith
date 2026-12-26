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
            f.SelectTab(5);
            Pump(300);
            MapPage page = f.Map;
            MapCanvas c = page.Canvas;
            Say(!c.Visible && page.Visible, "an empty map explains what to do");
            Shot(f, Path.Combine(dir, "map-0-empty.png"));
            page.UsePicture(Plan(dir));
            Pump(200);
            Say(c.Visible && c.World.Width == 1800, "the background is shown");
            SiteMap m = Maps.Current;
            Point centre = new Point(c.Width / 2, c.Height / 2);

            Click(page.List, Ui.D(120), ListY(page.List, delegate(object o) { return o is Host && ((Host)o).Name == "SW-CORE-01"; }));
            Pump(100);
            Say(c.Placing.Count == 1, "a click on a connection starts placing it");
            Mouse(c, 0x200, centre.X, centre.Y, 0);
            Pump(100);
            Shot(f, Path.Combine(dir, "map-1-placing.png"));
            Click(c, c.Width * 82 / 100, c.Height * 30 / 100);
            Pump(200);
            Host core = Store.Hosts[0];
            Say(m.Find(core.Id) != null && c.Placing.Count == 0 && c.Selected.Contains(core.Id), "a click on the map places it");

            FolderRow head = (FolderRow)page.List.Items.Find(delegate(object o) { return o is FolderRow && ((FolderRow)o).Path == "Head office"; });
            Click(page.List, Ui.D(120), ListY(page.List, delegate(object o) { return o == head; }));
            Pump(100);
            Say(c.Placing.Count == 3, "a click on a folder places all of it");
            Mouse(c, 0x200, centre.X, centre.Y, 0);
            Pump(60);
            Shot(f, Path.Combine(dir, "map-2-folder.png"));
            Click(c, c.Width * 30 / 100, c.Height * 27 / 100);
            Pump(200);
            Say(m.Spots.Count == 4 && c.Selected.Count == 3, "the folder is on the map");

            int wy = ListY(page.List, delegate(object o) { return o is FolderRow && ((FolderRow)o).Path == "Warehouse"; });
            Point to = page.List.PointToClient(c.PointToScreen(new Point(c.Width * 36 / 100, c.Height * 78 / 100)));
            Drag(page.List, new Point(Ui.D(120), wy), to);
            Pump(200);
            Say(m.Spots.Count == 6 && c.Placing.Count == 0, "a folder can be dragged from the list, " + m.Spots.Count);
            Click(page.List, Ui.D(26), wy);
            Pump(80);
            Say(c.Placing.Count == 0 && !page.List.Items.Exists(delegate(object o) { return o is Host && ((Host)o).Name == "SW-LAB"; }), "the arrow closes a folder in the list");
            Click(page.List, Ui.D(26), wy);

            MapSpot spot = m.Find(core.Id);
            Point at = c.At(spot);
            Drag(c, at, new Point(at.X - Ui.D(60), at.Y + Ui.D(50)));
            Pump(100);
            Say(Math.Abs(c.At(spot).X - at.X + Ui.D(60)) <= Ui.D(1) && Math.Abs(c.At(spot).Y - at.Y - Ui.D(50)) <= Ui.D(1), "a marker can be dragged");
            Store.Settings.MapLock = true;
            at = c.At(spot);
            Drag(c, at, new Point(at.X + Ui.D(60), at.Y));
            Say(c.At(spot) == at, "locked markers stay in place");
            Store.Settings.MapLock = false;
            WaitFor(delegate { return !MapCheck.Running; }, 20000);
            page.CheckNow();
            WaitFor(delegate { return !MapCheck.Running; }, 20000);
            Pump(300);
            Say(MapCheck.Of(core) == Reach.Up && MapCheck.Of(Store.Hosts[3]) == Reach.Down, "reachable in green, others in red");
            Shot(f, Path.Combine(dir, "map-3-full.png"));

            float z = c.Zoom;
            c.ZoomBy(1.6f);
            Pump(60);
            Point empty = new Point(c.Width / 2, c.Height - Ui.D(20));
            Drag(c, empty, new Point(empty.X + Ui.D(80), empty.Y - Ui.D(40)));
            Say(c.Zoom > z * 1.5f, "zoom and move");
            Shot(f, Path.Combine(dir, "map-4-zoom.png"));
            c.Fit();
            Say(Math.Abs(c.Zoom - z) < 0.001f, "the whole map fits again");

            c.Choose(new[] { Store.Hosts[4].Id });
            Mouse(c, 0x100, 0, 0, 0);
            SendMessage(c.Handle, 0x100, (IntPtr)(int)Keys.Delete, IntPtr.Zero);
            Pump(100);
            Say(m.Find(Store.Hosts[4].Id) == null && Store.Hosts.Count == 7, "Delete takes it off the map and keeps the connection");
            Click(page.List, Ui.D(120), ListY(page.List, delegate(object o) { return o is Host && ((Host)o).Name == "SW-WAREHOUSE"; }));
            SendMessage(c.Handle, 0x100, (IntPtr)(int)Keys.Escape, IntPtr.Zero);
            Say(c.Placing.Count == 0 && m.Spots.Count == 5, "Escape stops placing");
            m.Place(Store.Hosts[4].Id, 0.3, 0.75);

            foreach (string lang in new[] { "en", "fr" })
            {
                L.Lang = Store.Settings.Language = lang;
                Theme.Apply(lang == "en" ? "light" : "dark", "dark");
                f.Rebuild();
                Pump(300);
                page = f.Map;
                page.ShowOptions(true);
                page.Canvas.Choose(new[] { lang == "en" ? core.Id : Store.Hosts[3].Id });
                Pump(300);
                Shot(f, Path.Combine(dir, "map-5-settings-" + lang + ".png"));
                ScrollPanel sp = Find<ScrollPanel>(page, delegate(ScrollPanel x) { return x.Visible; });
                sp.ScrollTo(sp.Max);
                Store.Settings.MapAddress = true;
                Pump(150);
                Shot(f, Path.Combine(dir, "map-6-settings-end-" + lang + ".png"));
                Store.Settings.MapAddress = false;
                sp.ScrollTo(0);
                page.ShowOptions(false);
                Pump(100);
                Shot(f, Path.Combine(dir, "map-7-" + lang + ".png"));
            }
            page.Canvas.Choose(new string[0]);
            if (f.Width == 1280)
            {
                L.Lang = Store.Settings.Language = "en";
                Maps.Current.Name = "Head office";
                Theme.Apply("light", "light");
                f.Rebuild();
                Pump(400);
                page = f.Map;
                Shot(f, Path.Combine(dir, "map-site.png"));
            }
            Host lab = Store.Hosts[6];
            Point lp = page.Canvas.At(m.Find(lab.Id));
            Mouse(page.Canvas, 0x201, lp.X, lp.Y, 1);
            Mouse(page.Canvas, 0x202, lp.X, lp.Y, 0);
            Mouse(page.Canvas, 0x203, lp.X, lp.Y, 1);
            Mouse(page.Canvas, 0x202, lp.X, lp.Y, 0);
            WaitFor(delegate { return Sessions.For(lab.Id) != null && Sessions.For(lab.Id).Visual && Sessions.StatusOf(lab.Id).Count > 0; }, 20000);
            Idle(lab);
            Say(f.Tab == 0 && Sessions.For(lab.Id).State == SessionState.Connected, "a double click connects");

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

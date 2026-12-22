using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class FolderRow
    {
        public string Path = "";
        public int Depth, Count;
        public bool Open;
    }

    internal sealed partial class SwitchesPage
    {
        private readonly Dictionary<string, FolderRow> folderRows = new Dictionary<string, FolderRow>(StringComparer.CurrentCultureIgnoreCase);
        private string folder, shownFolder;
        private Card folderCard;
        private ItemList folderList;
        private bool overConnect;

        private int AddLevel(List<object> items, List<Host> hosts, string parent, int depth, string q)
        {
            int count = 0;
            foreach (string path in Store.FoldersIn(parent))
            {
                FolderRow row;
                if (!folderRows.TryGetValue(path, out row)) folderRows[path] = row = new FolderRow();
                row.Path = path;
                row.Depth = depth;
                row.Open = q.Length > 0 || !Store.Collapsed.Contains(path);
                List<object> inside = new List<object>();
                bool named = q.Length > 0 && Store.LeafOf(path).IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0;
                row.Count = AddLevel(inside, hosts, path, depth + 1, named ? "" : q);
                count += row.Count;
                if (q.Length > 0 && inside.Count == 0 && !named) continue;
                items.Add(row);
                if (row.Open) items.AddRange(inside);
            }
            foreach (Host h in hosts)
            {
                if (!string.Equals(h.Group, parent, StringComparison.CurrentCultureIgnoreCase)) continue;
                if (q.Length > 0 && h.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0 && h.Address.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                items.Add(h);
                count++;
            }
            return count;
        }

        private void PaintRow(Graphics g, Rectangle r, object item, bool sel, bool hover)
        {
            FolderRow f = item as FolderRow;
            if (f == null) { PaintHost(g, r, item, sel, hover); return; }
            Palette p = Theme.P;
            ItemList.Row(g, r, sel, hover);
            int x = r.X + D(12) + Math.Min(f.Depth, 6) * D(14);
            Icons.Draw(g, f.Open ? "expand_more" : "chevron_right", new RectangleF(x, r.Y, D(18), r.Height), p.Muted, 17 * Ui.Sc, false);
            Icons.Draw(g, f.Open ? "folder_open" : "folder", new RectangleF(x + D(19), r.Y, D(20), r.Height), sel ? p.Orange : p.Teal, 18 * Ui.Sc, true);
            string n = f.Count.ToString();
            Font small = Fonts.Body(12f * Ui.Sc);
            int nw = Ui.Measure(n, small).Width;
            int tx = x + D(46);
            Ui.Text(g, Store.LeafOf(f.Path), Fonts.Strong(13.5f * Ui.Sc), new Rectangle(tx, r.Y, r.Right - tx - nw - D(26), r.Height), p.Text, Ui.Left);
            Ui.Text(g, n, small, new Rectangle(r.Right - D(16) - nw, r.Y, nw + D(2), r.Height), p.Muted, Ui.Left);
        }

        private void PaintHost(Graphics g, Rectangle r, object item, bool sel, bool hover)
        {
            Palette p = Theme.P;
            Host h = (Host)item;
            ItemList.Row(g, r, sel, hover);
            int depth = h.Group.Length == 0 ? 0 : Math.Min(h.Group.Split('/').Length, 7);
            RectangleF ib = new RectangleF(r.X + D(14) + depth * D(14) + (depth > 0 ? D(3) : 0), r.Y + (r.Height - D(20)) / 2f, D(20), D(20));
            Icons.Draw(g, KindIcon(h), ib, sel ? p.Orange : p.Muted, 18 * Ui.Sc, false);
            Session s = Sessions.For(h.Id);
            if (s != null)
            {
                Color dot = s.State == SessionState.Connected ? p.Success : s.State == SessionState.Connecting ? p.Warning : p.Faint;
                float d = 8 * Ui.Sc;
                RectangleF dr = new RectangleF(ib.Right - d + D(3), ib.Bottom - d + D(2), d, d);
                using (SolidBrush br = new SolidBrush(sel ? p.OrangeSoft : (hover ? p.HoverFill : p.Bg))) g.FillEllipse(br, RectangleF.Inflate(dr, 2 * Ui.Sc, 2 * Ui.Sc));
                using (SolidBrush br = new SolidBrush(dot)) g.FillEllipse(br, dr);
            }
            int tx = (int)ib.Right + D(9);
            int room = r.Right - tx - D(16);
            Font strong = Fonts.Strong(13.5f * Ui.Sc), small = Fonts.Body(12f * Ui.Sc);
            int nw = Ui.Measure(h.Name, strong).Width;
            string where = h.Kind == "demo" ? L.T("labShort") : h.Kind == "serial" ? h.ComPort : h.Target;
            int ww = Ui.Measure(where, small).Width;
            bool fits = nw + ww + D(12) <= room;
            Ui.Text(g, h.Name, strong, new Rectangle(tx, r.Y, fits ? nw + D(2) : room, r.Height), p.Text, Ui.Left);
            if (fits) Ui.Text(g, where, small, new Rectangle(r.Right - D(16) - ww, r.Y, ww + D(2), r.Height), p.Muted, Ui.Left);
        }

        private void OpenFolder(FolderRow f)
        {
            folder = f.Path;
            active = null;
            strip.SetSessions(Sessions.All, null);
            ShowOverview();
        }

        private static void Collect(string path, List<object> into)
        {
            foreach (string sub in Store.FoldersIn(path)) Collect(sub, into);
            List<Host> hosts = Store.Hosts.FindAll(delegate(Host h) { return string.Equals(h.Group, path, StringComparison.CurrentCultureIgnoreCase); });
            hosts.Sort(delegate(Host a, Host b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            foreach (Host h in hosts) into.Add(h);
        }

        private void BuildFolder(Pane c)
        {
            shownFolder = folder;
            List<object> inside = new List<object>();
            Collect(folder, inside);
            if (inside.Count == 0)
            {
                EmptyState es = new EmptyState(L.T("folderEmptyTitle"), L.T("folderEmptyText"), L.T("addSwitch"), "add", delegate { AddHost(); });
                es.Name = "empty";
                c.Controls.Add(es);
                return;
            }
            folderCard = new Card();
            folderCard.Icon = "folder_open";
            folderCard.Title = folder.Replace("/", " / ");
            c.Controls.Add(folderCard);
            folderList = new ItemList();
            folderList.HeightOf = delegate { return D(56); };
            folderList.PaintItem = PaintInside;
            folderList.EmptyNova = false;
            folderList.SetItems(inside, null);
            folderList.Activated += delegate(object o) { Connect((Host)o); };
            folderList.ItemClicked += delegate(object o, Point pt) { if (pt.X >= ConnectLeft && pt.X < ConnectLeft + D(116)) Connect((Host)o); };
            folderList.ContextRequested += delegate(object o, Point pt) { HostMenu((Host)o, folderList, pt); };
            folderList.MouseMove += delegate(object o, MouseEventArgs e)
            {
                bool over = e.X >= ConnectLeft && e.X < ConnectLeft + D(116);
                if (over == overConnect) return;
                overConnect = over;
                folderList.Invalidate();
            };
            folderCard.Controls.Add(folderList);
            RefreshFolder();
        }

        private int ConnectLeft { get { return folderList.Width - D(16) - D(116) - D(6); } }

        private void RefreshFolder()
        {
            if (folderList == null) return;
            int live = 0;
            foreach (object o in folderList.Items)
            {
                Session s = Sessions.For(((Host)o).Id);
                if (s != null && s.State == SessionState.Connected) live++;
            }
            int n = folderList.Items.Count;
            bool mixed = folderList.Items.Exists(delegate(object o) { return ((Host)o).IsRdp; });
            folderCard.Subtitle = (n == 1 ? L.T(mixed ? "oneConnection" : "oneSwitch") : L.F(mixed ? "manyConnections" : "manySwitches", n)) + ", " + L.F("connectedCount", live);
            folderCard.Invalidate();
            folderList.Invalidate();
        }

        private void PaintInside(Graphics g, Rectangle r, object item, bool sel, bool hover)
        {
            Palette p = Theme.P;
            Host h = (Host)item;
            Session s = Sessions.For(h.Id);
            bool live = s != null && s.State != SessionState.Closed;
            ItemList.Row(g, r, false, hover);
            Color c = s != null && s.State == SessionState.Connected ? p.Success : live ? p.Warning : p.Muted;
            Icons.Draw(g, KindIcon(h), new RectangleF(r.X + D(16), r.Y, D(24), r.Height), c, 22 * Ui.Sc, false);
            RectangleF b = new RectangleF(ConnectLeft + 0.5f, r.Y + (r.Height - D(34)) / 2f, D(116) - 1, D(34));
            Color back = hover && overConnect ? p.Surface2 : p.Surface;
            Ui.FillRound(g, b, 10 * Ui.Sc, back);
            Ui.StrokeRound(g, b, 10 * Ui.Sc, hover && overConnect ? p.Track : p.Border, Math.Max(1f, Ui.Sc));
            Ui.Text(g, L.T(live ? "openSwitch" : "connect"), Fonts.Strong(13f * Ui.Sc), Rectangle.Round(b), p.Text, Ui.Center);
            int tx = r.X + D(54), room = ConnectLeft - tx - D(12);
            string sub = h.Kind == "demo" ? h.DemoModel : h.Target;
            if (h.Group.Length > shownFolder.Length) sub = h.Group.Substring(shownFolder.Length + 1).Replace("/", " / ") + "   " + sub;
            Ui.Text(g, h.Name, Fonts.Strong(14f * Ui.Sc), new Rectangle(tx, r.Y + D(8), room, D(21)), p.Text, Ui.Left);
            Ui.Text(g, sub, Fonts.Body(12.5f * Ui.Sc), new Rectangle(tx, r.Y + D(29), room, D(19)), p.Muted, Ui.Left);
        }

        private void Reveal(Host h)
        {
            if (h.Group.Length == 0 || list.Items.Contains(h)) return;
            bool opened = false;
            for (string p = h.Group; p.Length > 0; p = Store.ParentOf(p)) opened |= Store.Collapsed.Remove(p);
            if (!opened) return;
            Store.SaveHosts(false);
            Fill();
        }

        private bool OnArrow(FolderRow f, Point pt)
        {
            int x = D(8) + Math.Min(f.Depth, 6) * D(14);
            return pt.X >= x && pt.X < x + D(26);
        }

        private void ToggleFolder(FolderRow f)
        {
            if (search.Text.Trim().Length > 0) return;
            if (!Store.Collapsed.Remove(f.Path)) Store.Collapsed.Add(f.Path);
            folder = f.Path;
            Store.SaveHosts(false);
            Fill();
        }

        private void NewFolder(string parent)
        {
            string name = Dialogs.Input(main, L.T("newFolder"), parent.Length == 0 ? L.T("folderName") : L.F("folderNameIn", parent.Replace("/", " / ")), "", "folder");
            if (name == null) return;
            name = Store.CleanFolder(name);
            if (name.Length == 0) return;
            string path = Store.Join(parent, name);
            if (Store.FindFolder(path) != null) { main.Notify(L.T("folderExists"), "warn"); return; }
            folder = Store.EnsureFolder(path);
            Store.Collapsed.Remove(parent);
            Store.SaveHosts();
        }

        private void RenameFolder(string path)
        {
            string name = Dialogs.Input(main, L.T("renameFolder"), L.T("folderName"), Store.LeafOf(path), "folder");
            if (name == null) return;
            name = Store.CleanFolder(name);
            if (name.Length > 0) MoveFolder(path, Store.Join(Store.ParentOf(path), name));
        }

        private void MoveFolder(string path, string target)
        {
            if (!Store.RenameFolder(path, target))
            {
                main.Notify(L.T(Store.Inside(target, path) ? "folderInside" : "folderExists"), "warn");
                return;
            }
            Store.Collapsed.Remove(Store.ParentOf(target));
            folderRows.Clear();
            folder = target;
            Store.SaveHosts();
        }

        private void DeleteFolder(string path)
        {
            bool used = Store.FoldersIn(path).Count > 0 || Store.Hosts.Exists(delegate(Host h) { return h.Group.Length > 0 && Store.Inside(h.Group, path); });
            if (used && !Dialogs.Ask(main, L.T("deleteFolder"), L.F("deleteFolderText", Store.LeafOf(path)), L.T("delete"), L.T("cancel"), "delete", true)) return;
            Store.DeleteFolder(path);
            folderRows.Clear();
            folder = null;
            Store.SaveHosts();
        }

        private void MoveHost(Host h, string path)
        {
            if (string.Equals(h.Group, path, StringComparison.CurrentCultureIgnoreCase)) return;
            h.Group = Store.EnsureFolder(path);
            Store.Collapsed.Remove(h.Group);
            folder = null;
            Store.SaveHosts();
            list.SelectItem(h);
        }

        internal void DropOn(object item, object target)
        {
            if (item == target) return;
            FolderRow tf = target as FolderRow;
            Host th = target as Host;
            string path = tf != null ? tf.Path : th != null ? th.Group : "";
            Host h = item as Host;
            if (h != null) { MoveHost(h, path); return; }
            FolderRow f = item as FolderRow;
            if (f == null || string.Equals(Store.ParentOf(f.Path), path, StringComparison.CurrentCultureIgnoreCase) || string.Equals(f.Path, path, StringComparison.CurrentCultureIgnoreCase)) return;
            MoveFolder(f.Path, Store.Join(path, Store.LeafOf(f.Path)));
        }

        private void FolderMenu(FolderRow f, Point pt)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            string path = f.Path;
            ThemedMenu.Item(m, L.T("addSwitchHere"), "add", delegate { folder = path; AddHost(); });
            ThemedMenu.Item(m, L.T("newSubfolder"), "folder", delegate { NewFolder(path); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("exportFolder"), "upload", delegate
            {
                Transfer.ExportSwitches(main, Store.Hosts.FindAll(delegate(Host h) { return h.Group.Length > 0 && Store.Inside(h.Group, path); }),
                    Store.Folders.FindAll(delegate(string x) { return Store.Inside(x, path); }), Store.ParentOf(path), Store.LeafOf(path));
            });
            ThemedMenu.Item(m, L.T("importHere"), "download", delegate { ImportSwitches(path); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("rename"), "edit", delegate { RenameFolder(path); });
            ThemedMenu.Item(m, L.T("delete"), "delete", delegate { DeleteFolder(path); }).Tag = "danger";
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(list, pt);
        }

        private void ImportSwitches(string into)
        {
            SwitchFile file = Transfer.OpenSwitches(main);
            if (file == null) return;
            bool used = into.Length > 0
                ? Store.FoldersIn(into).Count > 0 || Store.Hosts.Exists(delegate(Host h) { return h.Group.Length > 0 && Store.Inside(h.Group, into); })
                : Store.Hosts.Count > 0 || Store.Folders.Count > 0;
            bool replace = false;
            if (used)
            {
                using (ChoiceForm f = new ChoiceForm(L.F("importSwitchesTitle", file.Hosts.Count), into.Length > 0 ? L.F("importSwitchesInto", into.Replace("/", " / ")) : L.T("importSwitchesText"), into.Length > 0))
                {
                    if (f.ShowDialog(main) != DialogResult.OK || f.Choice == null) return;
                    replace = f.Choice == "replace";
                }
            }
            if (replace)
            {
                Store.KeepCopy("hosts.json");
                foreach (Host h in new List<Host>(Store.Hosts)) if (into.Length == 0 || (h.Group.Length > 0 && Store.Inside(h.Group, into))) Forget(h);
                Store.Folders.RemoveAll(delegate(string x) { return into.Length == 0 || (Store.Inside(x, into) && !string.Equals(x, into, StringComparison.CurrentCultureIgnoreCase)); });
            }
            file.AddTo(into);
            folderRows.Clear();
            if (into.Length > 0) { Store.Collapsed.Remove(into); folder = into; }
            Store.SaveHosts();
            if (selected == null) selected = FirstHost();
            if (active == null || Sessions.For(active.Host.Id) == null) ShowOverview();
            Log.Info("Imported " + file.Hosts.Count + " switches");
            main.Notify(L.F("importedSwitches", file.Hosts.Count), "ok");
        }

        private void ListMenu(Control at, Point pt)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("addSwitch"), "add", delegate { folder = null; AddHost(); });
            ThemedMenu.Item(m, L.T("newFolder"), "folder", delegate { NewFolder(""); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("importSwitches"), "download", delegate { ImportSwitches(""); });
            ThemedMenu.Item(m, L.T("exportSwitches"), "upload", delegate { Transfer.ExportSwitches(main, Store.Hosts, Store.Folders, "", "Switchsmith-switches"); }).Enabled = Store.Hosts.Count > 0;
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(at, pt);
        }
    }
}

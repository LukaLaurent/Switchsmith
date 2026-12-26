using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace Switchsmith
{
    internal enum MapTool { None, Cable, Text }

    internal static class MapPlan
    {
        public static void Draw(Graphics g, RectangleF area, float k)
        {
            Palette p = Theme.P;
            GraphicsState was = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(area.X, area.Y);
            g.ScaleTransform(k, k);
            Color wall = p.Dark ? Theme.C(0x5B6673) : Theme.C(0x9AA3AE), thing = p.Dark ? Theme.C(0x39424D) : Theme.C(0xDDE1E6), room = p.Dark ? Theme.C(0x242A31) : Theme.C(0xFFFFFF);
            using (SolidBrush b = new SolidBrush(room)) g.FillRectangle(b, 60, 60, 1480, 780);
            using (Pen thick = new Pen(wall, 10))
            using (Pen thin = new Pen(wall, 6))
            using (Pen door = new Pen(wall, 2.5f))
            using (Pen line = new Pen(thing, 3))
            using (SolidBrush b = new SolidBrush(thing))
            {
                g.DrawRectangle(thick, 60, 60, 1480, 780);
                foreach (int x in new[] { 430, 800, 1170 }) g.DrawLine(thin, x, 60, x, 390);
                foreach (int x in new[] { 620, 1000, 1300 }) g.DrawLine(thin, x, 510, x, 840);
                int[] top = { 60, 430, 800, 1170, 1540 }, low = { 60, 620, 1000, 1300, 1540 };
                for (int i = 0; i < 4; i++)
                {
                    Wall(g, thin, door, top[i], top[i + 1], 390, true);
                    Wall(g, thin, door, low[i], low[i + 1], 510, false);
                }
                for (int i = 0; i < 3; i++) Desk(g, b, 110 + i * 105, 120);
                for (int i = 0; i < 3; i++) Desk(g, b, 480 + i * 105, 120);
                for (int i = 0; i < 3; i++) Desk(g, b, 480 + i * 105, 250);
                Round(g, b, 890, 160, 190, 110, 20);
                for (int i = 0; i < 4; i++) { Round(g, b, 900 + i * 45, 128, 30, 20, 8); Round(g, b, 900 + i * 45, 282, 30, 20, 8); }
                for (int i = 0; i < 4; i++)
                {
                    Round(g, b, 1230 + i * 70, 110, 50, 120, 5);
                    using (Pen slot = new Pen(room, 3)) for (int y = 126; y < 222; y += 16) g.DrawLine(slot, 1238 + i * 70, y, 1272 + i * 70, y);
                }
                for (int i = 0; i < 4; i++) { Desk(g, b, 110 + i * 120, 600); Desk(g, b, 110 + i * 120, 730); }
                for (int i = 0; i < 3; i++) { Round(g, b, 680 + i * 95, 610, 60, 60, 30); Round(g, b, 680 + i * 95, 720, 60, 60, 30); }
                for (int i = 0; i < 3; i++) Round(g, b, 1050 + i * 70, 600, 42, 190, 5);
                for (int i = 0; i < 9; i++) g.DrawLine(line, 1370 + i * 15, 590, 1370 + i * 15, 790);
                g.DrawRectangle(line, 1360, 590, 140, 200);
            }
            g.Restore(was);
        }

        private static void Wall(Graphics g, Pen wall, Pen door, int from, int to, int y, bool up)
        {
            int gap = to - 110;
            g.DrawLine(wall, from, y, gap, y);
            g.DrawLine(wall, to - 40, y, to, y);
            int end = up ? y - 70 : y + 70;
            g.DrawLine(door, gap, y, gap, end);
            g.DrawArc(door, gap - 70, y - 70, 140, 140, up ? 270 : 0, 90);
        }

        private static void Desk(Graphics g, Brush b, int x, int y)
        {
            Round(g, b, x, y, 80, 40, 6);
            Round(g, b, x + 26, y + 48, 28, 24, 10);
        }

        private static void Round(Graphics g, Brush b, float x, float y, float w, float h, float r)
        {
            using (GraphicsPath p = Icons.Rounded(new RectangleF(x, y, w, h), r)) g.FillPath(b, p);
        }
    }

    internal sealed class MapCanvas : Control
    {
        public event Action SelectionChanged, ViewChanged, Changed, ToolChanged, DeletePressed;
        public event Action<PointF> TextWanted;
        public event Action<object> Opened;
        public event Action<object, Point> MenuRequested;
        public readonly HashSet<string> Selected = new HashSet<string>();
        public object Placing { get; private set; }
        public MapTool Tool { get; private set; }
        public MapSpot CableFrom { get; private set; }
        private readonly List<Bitmap> sizes = new List<Bitmap>();
        private readonly Timer flight = new Timer { Interval = 15 };
        private SiteMap map;
        private float zoom = 1f, left, top, zoomA, zoomB;
        private PointF flyA, flyB;
        private DateTime flyStart;
        private bool fitted = true;
        private Point ghost = new Point(-1, -1), pressAt, last;
        private bool pressed, panning, dragging;
        private string hover;

        public MapCanvas()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.P.Surface;
            flight.Tick += delegate { Fly(); };
        }

        private static int D(float v) { return Ui.D(v); }

        public Size World { get { return sizes.Count > 0 ? sizes[0].Size : new Size(1600, 900); } }
        public float Zoom { get { return zoom; } }
        public bool Flying { get { return flight.Enabled; } }
        public bool Busy { get { return Placing != null || Tool != MapTool.None; } }

        public void Show(SiteMap m)
        {
            map = m;
            Selected.Clear();
            Placing = null;
            CableFrom = null;
            Tool = MapTool.None;
            Drop();
            try
            {
                if (m.Back == "picture" && m.Picture.Length > 0 && File.Exists(m.PicturePath))
                    using (MemoryStream ms = new MemoryStream(File.ReadAllBytes(m.PicturePath)))
                    using (Image im = Image.FromStream(ms))
                    {
                        Bitmap b = Maps.Copy(im, im.Width, im.Height);
                        sizes.Add(b);
                        while (Math.Max(b.Width, b.Height) > 700)
                        {
                            b = Maps.Copy(b, Math.Max(1, b.Width / 2), Math.Max(1, b.Height / 2));
                            sizes.Add(b);
                        }
                    }
            }
            catch (Exception ex) { Log.Error("Map picture: " + ex.Message); Drop(); }
            Fit();
            Raise(ToolChanged);
            Raise(SelectionChanged);
        }

        private void Drop()
        {
            foreach (Bitmap b in sizes) b.Dispose();
            sizes.Clear();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { flight.Dispose(); Drop(); }
            base.Dispose(disposing);
        }

        private static void Raise(Action a) { if (a != null) a(); }

        private float FitZoom
        {
            get
            {
                Size w = World;
                return Math.Max(0.02f, Math.Min((Width - D(80)) / (float)w.Width, (Height - D(32)) / (float)w.Height));
            }
        }

        public void Fit()
        {
            flight.Stop();
            fitted = true;
            zoom = FitZoom;
            left = D(64) + (Width - D(80) - World.Width * zoom) / 2f;
            top = (Height - World.Height * zoom) / 2f;
            Invalidate();
            Raise(ViewChanged);
        }

        public void ZoomBy(float factor) { ZoomAt(factor, new Point(Width / 2, Height / 2)); }

        private void ZoomAt(float factor, Point at)
        {
            flight.Stop();
            float to = Math.Max(FitZoom * 0.5f, Math.Min(Math.Max(4f, FitZoom * 8f), zoom * factor));
            left = at.X - (at.X - left) * to / zoom;
            top = at.Y - (at.Y - top) * to / zoom;
            zoom = to;
            fitted = false;
            Hold();
            Invalidate();
            Raise(ViewChanged);
        }

        private void Hold()
        {
            float w = World.Width * zoom, h = World.Height * zoom, m = D(80);
            left = Math.Max(m - w, Math.Min(Width - m, left));
            top = Math.Max(m - h, Math.Min(Height - m, top));
        }

        public void FlyTo(MapSpot s)
        {
            flyA = ToMap(new Point(Width / 2, Height / 2));
            flyB = new PointF((float)s.X, (float)s.Y);
            zoomA = zoom;
            zoomB = Math.Max(zoom, FitZoom * 2.4f);
            flyStart = DateTime.Now;
            fitted = false;
            flight.Start();
        }

        private void Fly()
        {
            float t = Math.Min(1f, (float)(DateTime.Now - flyStart).TotalMilliseconds / 260f);
            float e = 1f - (1f - t) * (1f - t) * (1f - t);
            zoom = zoomA + (zoomB - zoomA) * e;
            left = Width / 2f - (flyA.X + (flyB.X - flyA.X) * e) * World.Width * zoom;
            top = Height / 2f - (flyA.Y + (flyB.Y - flyA.Y) * e) * World.Height * zoom;
            if (t >= 1f) flight.Stop();
            Invalidate();
            Raise(ViewChanged);
        }

        public Point At(double x, double y)
        {
            return new Point((int)Math.Round(left + x * World.Width * zoom), (int)Math.Round(top + y * World.Height * zoom));
        }

        public Point At(MapSpot s) { return At(s.X, s.Y); }

        public PointF ToMap(Point p)
        {
            return new PointF((p.X - left) / (World.Width * zoom), (p.Y - top) / (World.Height * zoom));
        }

        public int Radius { get { return D(Store.Settings.MapSize == 0 ? 13 : Store.Settings.MapSize == 2 ? 23 : 17); } }

        private Font FontOf(MapNote n)
        {
            float px = World.Height * zoom * (n.Size == 0 ? 0.026f : n.Size == 2 ? 0.066f : 0.041f);
            return Fonts.Strong((float)Math.Round(Math.Max(6f, Math.Min(300f, px))));
        }

        private Rectangle BoundsOf(MapNote n)
        {
            Size s = Ui.Measure(n.Text, FontOf(n));
            Point c = At(n.X, n.Y);
            return new Rectangle(c.X - s.Width / 2 - D(4), c.Y - s.Height / 2 - D(2), s.Width + D(8), s.Height + D(4));
        }

        private bool Ends(MapCable c, out PointF a, out PointF b)
        {
            a = b = PointF.Empty;
            MapSpot from = map.SpotOf(c.From), to = map.SpotOf(c.To);
            if (from == null || to == null || !from.Known || !to.Known) return false;
            List<MapCable> same = map.Cables.FindAll(delegate(MapCable o) { return o.From == c.From && o.To == c.To || o.From == c.To && o.To == c.From; });
            float shift = (same.IndexOf(c) - (same.Count - 1) / 2f) * D(11);
            a = At(from);
            b = At(to);
            float dx = b.X - a.X, dy = b.Y - a.Y, len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 1) return true;
            if (string.CompareOrdinal(c.From, c.To) > 0) shift = -shift;
            float ox = -dy / len * shift, oy = dx / len * shift;
            a = new PointF(a.X + ox, a.Y + oy);
            b = new PointF(b.X + ox, b.Y + oy);
            return true;
        }

        public Point MiddleOf(MapCable c)
        {
            PointF a, b;
            Ends(c, out a, out b);
            return new Point((int)((a.X + b.X) / 2), (int)((a.Y + b.Y) / 2));
        }

        public Point MiddleOf(MapNote n) { return At(n.X, n.Y); }

        public MapSpot SpotAt(Point p)
        {
            if (map == null) return null;
            int r = Radius + D(3);
            for (int i = map.Spots.Count - 1; i >= 0; i--)
            {
                if (!map.Spots[i].Known) continue;
                Point c = At(map.Spots[i]);
                if ((c.X - p.X) * (c.X - p.X) + (c.Y - p.Y) * (c.Y - p.Y) <= r * r) return map.Spots[i];
            }
            return null;
        }

        public object HitTest(Point p)
        {
            if (map == null) return null;
            MapSpot s = SpotAt(p);
            if (s != null) return s;
            for (int i = map.Notes.Count - 1; i >= 0; i--) if (BoundsOf(map.Notes[i]).Contains(p)) return map.Notes[i];
            MapCable best = null;
            float near = D(7);
            foreach (MapCable c in map.Cables)
            {
                PointF a, b;
                if (!Ends(c, out a, out b)) continue;
                float dx = b.X - a.X, dy = b.Y - a.Y, len = dx * dx + dy * dy;
                float t = len < 1 ? 0 : Math.Max(0, Math.Min(1, ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / len));
                float ex = p.X - a.X - t * dx, ey = p.Y - a.Y - t * dy, d = (float)Math.Sqrt(ex * ex + ey * ey);
                if (d <= near) { near = d; best = c; }
            }
            return best;
        }

        public static string IdOf(object o)
        {
            MapSpot s = o as MapSpot;
            if (s != null) return s.Id;
            MapNote n = o as MapNote;
            if (n != null) return n.Id;
            MapCable c = o as MapCable;
            return c == null ? null : c.Id;
        }

        public void Choose(params string[] ids)
        {
            Selected.Clear();
            foreach (string id in ids) Selected.Add(id);
            Invalidate();
            Raise(SelectionChanged);
        }

        public void StartPlacing(object item)
        {
            Stop();
            Placing = item;
            Choose();
            Focus();
        }

        public void StartTool(MapTool tool, MapSpot from)
        {
            Stop();
            Tool = tool;
            CableFrom = from;
            Raise(ToolChanged);
            Choose();
            Focus();
        }

        public void Stop()
        {
            if (!Busy) return;
            Placing = null;
            CableFrom = null;
            Tool = MapTool.None;
            ghost = new Point(-1, -1);
            Cursor = Cursors.Default;
            Invalidate();
            Raise(ToolChanged);
            Raise(SelectionChanged);
        }

        public void Ghost(Point p)
        {
            ghost = p;
            Invalidate();
        }

        private static bool Outside(PointF at) { return at.X < 0 || at.Y < 0 || at.X > 1 || at.Y > 1; }

        public void PlaceAt(Point p)
        {
            PointF at = ToMap(p);
            if (Placing == null || Outside(at)) return;
            Host h = Placing as Host;
            MapSpot s = h != null ? map.Place(h.Id, at.X, at.Y) : map.PlaceFolder((string)Placing, at.X, at.Y);
            Stop();
            Choose(s.Id);
            Raise(Changed);
        }

        private void CableAt(MapSpot s)
        {
            if (s == null) { CableFrom = null; }
            else if (CableFrom == null) CableFrom = s;
            else if (CableFrom != s)
            {
                map.Link(CableFrom.Id, s.Id, Store.Settings.MapCableColor, Store.Settings.MapCableKind);
                CableFrom = null;
                Raise(Changed);
            }
            Raise(ToolChanged);
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (map == null || Width < 50 || Height < 50) return;
            if (fitted) Fit();
            else { Hold(); Raise(ViewChanged); }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            ZoomAt((float)Math.Pow(1.2, e.Delta / 120.0), e.Location);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            flight.Stop();
            if (map == null) return;
            if (Busy)
            {
                if (e.Button == MouseButtons.Right) { Stop(); return; }
                if (e.Button != MouseButtons.Left) return;
                if (Placing != null) PlaceAt(e.Location);
                else if (Tool == MapTool.Cable) { ghost = e.Location; CableAt(SpotAt(e.Location)); }
                else
                {
                    PointF at = ToMap(e.Location);
                    Action<PointF> t = TextWanted;
                    if (!Outside(at) && t != null) t(at);
                }
                return;
            }
            object hit = HitTest(e.Location);
            string id = IdOf(hit);
            bool ctrl = (ModifierKeys & Keys.Control) != 0;
            if (hit != null && ctrl && e.Button == MouseButtons.Left)
            {
                List<string> l = new List<string>(Selected);
                if (!l.Remove(id)) l.Add(id);
                Choose(l.ToArray());
                return;
            }
            if (hit != null && !Selected.Contains(id)) Choose(id);
            if (e.Button == MouseButtons.Right)
            {
                Action<object, Point> m = MenuRequested;
                if (m != null) m(hit, e.Location);
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            if (e.Clicks == 2 && hit != null)
            {
                Action<object> o = Opened;
                if (o != null) o(hit);
                return;
            }
            pressed = true;
            panning = hit == null || hit is MapCable;
            pressAt = last = e.Location;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (map == null) return;
            if (Busy) { Cursor = Tool == MapTool.Text ? Cursors.IBeam : Cursors.Cross; Ghost(e.Location); return; }
            if (!pressed)
            {
                string id = IdOf(HitTest(e.Location));
                Cursor = id != null ? Cursors.Hand : Cursors.Default;
                if (id != hover) { hover = id; Invalidate(); }
                return;
            }
            if (!dragging && Math.Abs(e.X - pressAt.X) < D(4) && Math.Abs(e.Y - pressAt.Y) < D(4)) return;
            if (!panning && Store.Settings.MapLock) return;
            dragging = true;
            Cursor = Cursors.SizeAll;
            int dx = e.X - last.X, dy = e.Y - last.Y;
            last = e.Location;
            if (panning)
            {
                left += dx;
                top += dy;
                fitted = false;
                Hold();
            }
            else Shift(dx / (World.Width * zoom), dy / (World.Height * zoom));
            Invalidate();
            Raise(ViewChanged);
        }

        private void Shift(double mx, double my)
        {
            List<MapSpot> spots = map.Spots.FindAll(delegate(MapSpot s) { return Selected.Contains(s.Id); });
            List<MapNote> notes = map.Notes.FindAll(delegate(MapNote n) { return Selected.Contains(n.Id); });
            foreach (MapSpot s in spots) { mx = Math.Max(-s.X, Math.Min(1 - s.X, mx)); my = Math.Max(-s.Y, Math.Min(1 - s.Y, my)); }
            foreach (MapNote n in notes) { mx = Math.Max(-n.X, Math.Min(1 - n.X, mx)); my = Math.Max(-n.Y, Math.Min(1 - n.Y, my)); }
            foreach (MapSpot s in spots) { s.X += mx; s.Y += my; }
            foreach (MapNote n in notes) { n.X += mx; n.Y += my; }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            Capture = false;
            if (Tool == MapTool.Cable && CableFrom != null && e.Button == MouseButtons.Left)
            {
                MapSpot s = SpotAt(e.Location);
                if (s != null && s != CableFrom) CableAt(s);
            }
            if (!pressed) return;
            bool moved = dragging;
            pressed = dragging = false;
            Cursor = Cursors.Default;
            if (panning && !moved && HitTest(e.Location) == null && Selected.Count > 0) Choose();
            if (!panning && moved) Raise(Changed);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = null;
            ghost = new Point(-1, -1);
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape) { if (Busy) Stop(); else Choose(); }
            else if (e.KeyCode == Keys.Delete && Selected.Count > 0) Raise(DeletePressed);
            else if (e.KeyData == (Keys.Control | Keys.A) && !Busy)
            {
                List<string> all = map.Spots.ConvertAll(delegate(MapSpot s) { return s.Id; });
                all.AddRange(map.Notes.ConvertAll(delegate(MapNote n) { return n.Id; }));
                Choose(all.ToArray());
            }
        }

        public static Color ColorOf(Reach r)
        {
            return r == Reach.Up ? Theme.P.Success : r == Reach.Down ? Theme.P.Danger : r == Reach.Unknown ? Theme.P.Teal : Theme.P.Muted;
        }

        private void Marker(Graphics g, Point c, object item, bool sel, bool over, bool faint, bool names)
        {
            Palette p = Theme.P;
            int r = Radius;
            Host h = item as Host;
            string folder = item as string;
            List<Host> inside = folder == null ? null : Maps.Inside(folder);
            Reach state = h != null ? MapCheck.Of(h) : MapCheck.Of(inside);
            Color col = faint ? p.Orange : ColorOf(state);
            if (!names || faint)
            {
                RectangleF box = new RectangleF(c.X - r, c.Y - r, 2 * r, 2 * r), ring = RectangleF.Inflate(box, D(5), D(5));
                float corner = folder != null ? r * 0.55f : r;
                if (sel || over) Ui.FillRound(g, ring, corner + D(5), Color.FromArgb(sel ? 110 : 60, p.Orange));
                Ui.FillRound(g, box, corner, p.Surface);
                Ui.StrokeRound(g, RectangleF.Inflate(box, -1, -1), corner - 1, col, 2.6f * Ui.Sc);
                Icons.Draw(g, h != null ? SwitchesPage.KindIcon(h) : "folder", box, col, r * 1.15f, folder != null);
                if (!faint && (state == Reach.Up || state == Reach.Down))
                {
                    float b = Math.Max(D(12), r * 0.8f);
                    RectangleF br = new RectangleF(c.X + r * 0.45f, c.Y - r * 1.1f, b, b);
                    using (SolidBrush s = new SolidBrush(col)) g.FillEllipse(s, br);
                    Icons.Draw(g, state == Reach.Up ? "check" : "close", br, p.Surface, b * 0.8f, true);
                }
            }
            if (!names) return;
            int y = c.Y + r + D(5);
            Settings set = Store.Settings;
            if (set.MapNames || folder != null) y = Plate(g, h != null ? h.Name : Store.LeafOf(folder) + " (" + inside.Count + ")", Fonts.Strong(12.5f * Ui.Sc), c.X, y, p.Text) + D(2);
            if (h != null && set.MapAddress && h.Kind != "demo") Plate(g, h.Target, Fonts.Body(11.5f * Ui.Sc), c.X, y, p.Muted);
        }

        private static int Plate(Graphics g, string text, Font f, int x, int y, Color c)
        {
            int w = Math.Min(D(170), Ui.Measure(text, f).Width + D(14)), h = D(20);
            Ui.FillRound(g, new RectangleF(x - w / 2, y, w, h), 6 * Ui.Sc, Theme.P.Surface);
            Ui.StrokeRound(g, new RectangleF(x - w / 2 + 0.5f, y + 0.5f, w - 1, h - 1), 6 * Ui.Sc, Theme.P.Border, 1f);
            Ui.Text(g, text, f, new Rectangle(x - w / 2 + D(6), y, w - D(10), h), c, Ui.Center);
            return y + h;
        }

        private void Line(Graphics g, PointF a, PointF b, string color, string kind, bool sel, bool over)
        {
            Color c = MapStyle.Of(color), edge = sizes.Count > 0 ? Color.White : Theme.P.Surface;
            float w = 3.4f * Ui.Sc;
            if (sel || over) Stroke(g, a, b, Color.FromArgb(sel ? 120 : 70, Theme.P.Orange), w + D(9), null);
            if (kind == "group")
            {
                Stroke(g, a, b, edge, w * 3.4f, null);
                Stroke(g, a, b, c, w * 2.6f, null);
                Stroke(g, a, b, edge, w * 0.9f, null);
                return;
            }
            Stroke(g, a, b, edge, w + D(3), null);
            if (kind == "wireless") Stroke(g, a, b, c, w * 1.25f, new[] { 0.01f, 2f });
            else if (kind == "console") Stroke(g, a, b, c, w, new[] { 3f, 2.2f });
            else Stroke(g, a, b, c, kind == "fiber" ? w * 1.5f : w, null);
            if (kind == "fiber") Stroke(g, a, b, Color.White, w * 0.45f, null);
        }

        private static void Stroke(Graphics g, PointF a, PointF b, Color c, float w, float[] dash)
        {
            using (Pen pen = new Pen(c, w) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                if (dash != null) { pen.DashPattern = dash; if (dash[0] < 1) pen.DashCap = DashCap.Round; }
                g.DrawLine(pen, a, b);
            }
        }

        private void Note(Graphics g, MapNote n)
        {
            Palette p = Theme.P;
            Rectangle r = BoundsOf(n);
            if (r.Right < 0 || r.Bottom < 0 || r.X > Width || r.Y > Height) return;
            bool sel = Selected.Contains(n.Id);
            if (sel || n.Id == hover)
            {
                RectangleF ring = RectangleF.Inflate(r, D(4), D(3));
                Ui.FillRound(g, ring, 7 * Ui.Sc, Color.FromArgb(sel ? 60 : 30, p.Orange));
                if (sel) Ui.StrokeRound(g, ring, 7 * Ui.Sc, p.Orange, 1.5f * Ui.Sc);
            }
            bool paper = sizes.Count > 0;
            Color c = n.Color == "auto" ? paper ? Theme.Charcoal : p.Text : MapStyle.Of(n.Color), halo = paper ? Color.White : p.Surface;
            Font f = FontOf(n);
            int o = Math.Max(1, D(1));
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    if (x != 0 || y != 0) Ui.Text(g, n.Text, f, new Rectangle(r.X + x * o, r.Y + y * o, r.Width, r.Height), halo, Ui.Center);
            Ui.Text(g, n.Text, f, r, c, Ui.Center);
        }

        public void PaintBehind(Graphics g, Control c)
        {
            left -= c.Left;
            top -= c.Top;
            try { Draw(g); }
            finally { left += c.Left; top += c.Top; }
        }

        protected override void OnPaint(PaintEventArgs e) { Draw(e.Graphics); }

        private void Draw(Graphics g)
        {
            Palette p = Theme.P;
            g.Clear(p.Surface2);
            if (map == null) return;
            Size w = World;
            RectangleF area = new RectangleF(left, top, w.Width * zoom, w.Height * zoom);
            if (sizes.Count > 0)
            {
                int k = 0;
                while (k + 1 < sizes.Count && sizes[k + 1].Width >= area.Width) k++;
                g.InterpolationMode = pressed || Flying ? InterpolationMode.Low : InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(sizes[k], area);
                g.PixelOffsetMode = PixelOffsetMode.Default;
            }
            else
            {
                using (SolidBrush b = new SolidBrush(p.Surface)) g.FillRectangle(b, area);
                if (map.Back != "grid") MapPlan.Draw(g, area, zoom);
                else Dots(g, area);
            }
            using (Pen pen = new Pen(p.Border)) g.DrawRectangle(pen, area.X, area.Y, area.Width, area.Height);
            Icons.Smooth(g);
            foreach (MapCable c in map.Cables)
            {
                PointF a, b;
                if (Ends(c, out a, out b)) Line(g, a, b, c.Color, c.Kind, Selected.Contains(c.Id), c.Id == hover);
            }
            if (CableFrom != null && ghost.X >= 0) Line(g, At(CableFrom), ghost, Store.Settings.MapCableColor, Store.Settings.MapCableKind, false, false);
            foreach (MapNote n in map.Notes) Note(g, n);
            MapSpot under = Tool == MapTool.Cable && ghost.X >= 0 ? SpotAt(ghost) : null;
            for (int turn = 0; turn < 4; turn++)
                foreach (MapSpot s in map.Spots)
                {
                    bool sel = Selected.Contains(s.Id) || s == CableFrom;
                    if (sel != (turn > 1) || !s.Known) continue;
                    Point c = At(s);
                    if (c.X < -D(100) || c.Y < -D(60) || c.X > Width + D(100) || c.Y > Height + D(60)) continue;
                    Marker(g, c, s.IsFolder ? (object)s.Folder : Store.FindHost(s.Host), sel, s.Id == hover || s == under, false, turn % 2 == 0);
                }
            if (Placing != null && ghost.X >= 0) Marker(g, ghost, Placing, false, true, true, true);
        }

        private void Dots(Graphics g, RectangleF area)
        {
            float step = 50 * zoom;
            while (step < D(18)) step *= 2;
            using (SolidBrush b = new SolidBrush(Theme.P.Border))
                for (float x = left + step; x < area.Right - 2 && x < Width; x += step)
                {
                    if (x < 0) continue;
                    for (float y = top + step; y < area.Bottom - 2 && y < Height; y += step) if (y >= 0) g.FillRectangle(b, x, y, D(2), D(2));
                }
        }
    }
}

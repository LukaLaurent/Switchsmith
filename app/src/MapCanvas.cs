using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class MapCanvas : Control
    {
        public event Action SelectionChanged, ViewChanged, Placed, Moved, DeletePressed;
        public event Action<Host> Opened;
        public event Action<Host, Point> MenuRequested;
        public readonly HashSet<string> Selected = new HashSet<string>();
        public List<Host> Placing = new List<Host>();
        private readonly List<Bitmap> sizes = new List<Bitmap>();
        private SiteMap map;
        private float zoom = 1f, left, top;
        private bool fitted = true;
        private Point ghost = new Point(-1, -1), pressAt, last;
        private bool pressed, panning, dragging;
        private string hover;

        public MapCanvas()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Theme.P.Surface;
        }

        private static int D(float v) { return Ui.D(v); }

        public Size World { get { return sizes.Count > 0 ? sizes[0].Size : new Size(1600, 900); } }
        public float Zoom { get { return zoom; } }

        public void Show(SiteMap m)
        {
            map = m;
            Selected.Clear();
            Placing.Clear();
            Drop();
            try
            {
                if (m.Picture.Length > 0 && File.Exists(m.PicturePath))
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
            Raise(SelectionChanged);
        }

        private void Drop()
        {
            foreach (Bitmap b in sizes) b.Dispose();
            sizes.Clear();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Drop();
            base.Dispose(disposing);
        }

        private static void Raise(Action a) { if (a != null) a(); }

        private float FitZoom
        {
            get
            {
                Size w = World;
                return Math.Max(0.02f, Math.Min((Width - D(32)) / (float)w.Width, (Height - D(32)) / (float)w.Height));
            }
        }

        public void Fit()
        {
            fitted = true;
            zoom = FitZoom;
            left = (Width - World.Width * zoom) / 2f;
            top = (Height - World.Height * zoom) / 2f;
            Invalidate();
            Raise(ViewChanged);
        }

        public void ZoomBy(float factor) { ZoomAt(factor, new Point(Width / 2, Height / 2)); }

        private void ZoomAt(float factor, Point at)
        {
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

        public void Reveal(string host)
        {
            MapSpot s = map.Find(host);
            if (s == null) return;
            Point p = At(s);
            if (!new Rectangle(D(40), D(60), Width - D(80), Height - D(120)).Contains(p))
            {
                left += Width / 2 - p.X;
                top += Height / 2 - p.Y;
                fitted = false;
                Hold();
            }
            Invalidate();
            Raise(ViewChanged);
        }

        public Point At(MapSpot s)
        {
            return new Point((int)Math.Round(left + s.X * World.Width * zoom), (int)Math.Round(top + s.Y * World.Height * zoom));
        }

        private PointF ToMap(Point p)
        {
            return new PointF((p.X - left) / (World.Width * zoom), (p.Y - top) / (World.Height * zoom));
        }

        public int Radius { get { return D(Store.Settings.MapSize == 0 ? 13 : Store.Settings.MapSize == 2 ? 23 : 17); } }

        public MapSpot HitTest(Point p)
        {
            if (map == null) return null;
            int r = Radius + D(3);
            for (int i = map.Spots.Count - 1; i >= 0; i--)
            {
                if (Store.FindHost(map.Spots[i].Host) == null) continue;
                Point c = At(map.Spots[i]);
                if ((c.X - p.X) * (c.X - p.X) + (c.Y - p.Y) * (c.Y - p.Y) <= r * r) return map.Spots[i];
            }
            return null;
        }

        public void Choose(IEnumerable<string> hosts)
        {
            Selected.Clear();
            foreach (string h in hosts) Selected.Add(h);
            Invalidate();
            Raise(SelectionChanged);
        }

        public void StartPlacing(List<Host> hosts)
        {
            Placing = hosts;
            ghost = new Point(-1, -1);
            Choose(new string[0]);
            Focus();
        }

        public void StopPlacing()
        {
            if (Placing.Count == 0) return;
            Placing = new List<Host>();
            Cursor = Cursors.Default;
            Invalidate();
            Raise(SelectionChanged);
        }

        public void Ghost(Point p)
        {
            ghost = p;
            Invalidate();
        }

        public void PlaceAt(Point p)
        {
            if (Placing.Count == 0) return;
            PointF at = ToMap(p);
            if (at.X < 0 || at.Y < 0 || at.X > 1 || at.Y > 1) return;
            List<Host> hosts = Placing;
            Placing = new List<Host>();
            int names = Store.Settings.MapNames ? D(130) : Radius * 3;
            map.PlaceGroup(hosts, at.X, at.Y, names / (World.Width * zoom), (Radius * 2 + D(44)) / (World.Height * zoom));
            Cursor = Cursors.Default;
            Choose(hosts.ConvertAll(delegate(Host h) { return h.Id; }));
            Raise(Placed);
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
            if (map == null) return;
            MapSpot s = HitTest(e.Location);
            if (Placing.Count > 0)
            {
                if (e.Button == MouseButtons.Left) PlaceAt(e.Location);
                else StopPlacing();
                return;
            }
            if (s != null && !Selected.Contains(s.Host) && (ModifierKeys & Keys.Control) == 0) Choose(new[] { s.Host });
            else if (s != null && e.Button == MouseButtons.Left && (ModifierKeys & Keys.Control) != 0)
            {
                List<string> l = new List<string>(Selected);
                if (!l.Remove(s.Host)) l.Add(s.Host);
                Choose(l);
                return;
            }
            if (e.Button == MouseButtons.Right)
            {
                Action<Host, Point> m = MenuRequested;
                if (m != null) m(s == null ? null : Store.FindHost(s.Host), e.Location);
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            if (e.Clicks == 2 && s != null)
            {
                Action<Host> o = Opened;
                if (o != null) o(Store.FindHost(s.Host));
                return;
            }
            pressed = true;
            panning = s == null;
            pressAt = last = e.Location;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (map == null) return;
            if (Placing.Count > 0) { Cursor = Cursors.Cross; Ghost(e.Location); return; }
            if (!pressed)
            {
                MapSpot s = HitTest(e.Location);
                string id = s == null ? null : s.Host;
                Cursor = s != null ? Cursors.Hand : Cursors.Default;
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
            else
            {
                double mx = dx / (World.Width * zoom), my = dy / (World.Height * zoom);
                foreach (MapSpot s in map.Spots)
                {
                    if (!Selected.Contains(s.Host)) continue;
                    mx = Math.Max(-s.X, Math.Min(1 - s.X, mx));
                    my = Math.Max(-s.Y, Math.Min(1 - s.Y, my));
                }
                foreach (MapSpot s in map.Spots) if (Selected.Contains(s.Host)) { s.X += mx; s.Y += my; }
            }
            Invalidate();
            Raise(ViewChanged);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            Capture = false;
            if (!pressed) return;
            bool moved = dragging;
            pressed = dragging = false;
            Cursor = Cursors.Default;
            if (panning && !moved && Selected.Count > 0) Choose(new string[0]);
            if (!panning && moved) Raise(Moved);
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
            if (e.KeyCode == Keys.Escape) { if (Placing.Count > 0) StopPlacing(); else Choose(new string[0]); }
            else if (e.KeyCode == Keys.Delete && Selected.Count > 0) Raise(DeletePressed);
            else if (e.KeyData == (Keys.Control | Keys.A)) Choose(map.Spots.ConvertAll(delegate(MapSpot s) { return s.Host; }));
        }

        public static Color ColorOf(Reach r)
        {
            return r == Reach.Up ? Theme.P.Success : r == Reach.Down ? Theme.P.Danger : Theme.P.Muted;
        }

        private void Marker(Graphics g, Point c, Host h, bool sel, bool over, bool faint, bool names)
        {
            Palette p = Theme.P;
            int r = Radius;
            Reach state = MapCheck.Of(h);
            Color col = faint ? p.Orange : ColorOf(state);
            if (!names || faint)
            {
            if (sel || over)
                using (SolidBrush b = new SolidBrush(Color.FromArgb(sel ? 110 : 60, p.Orange))) g.FillEllipse(b, c.X - r - D(5), c.Y - r - D(5), 2 * (r + D(5)), 2 * (r + D(5)));
            using (SolidBrush b = new SolidBrush(p.Surface)) g.FillEllipse(b, c.X - r, c.Y - r, 2 * r, 2 * r);
            using (Pen pen = new Pen(col, 2.6f * Ui.Sc)) g.DrawEllipse(pen, c.X - r + 1, c.Y - r + 1, 2 * r - 2, 2 * r - 2);
            Icons.Draw(g, SwitchesPage.KindIcon(h), new RectangleF(c.X - r, c.Y - r, 2 * r, 2 * r), col, r * 1.15f, false);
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
            if (set.MapNames) y = Plate(g, h.Name, Fonts.Strong(12.5f * Ui.Sc), c.X, y, p.Text) + D(2);
            if (set.MapAddress && h.Kind != "demo") Plate(g, h.Target, Fonts.Body(11.5f * Ui.Sc), c.X, y, p.Muted);
        }

        private static int Plate(Graphics g, string text, Font f, int x, int y, Color c)
        {
            int w = Math.Min(D(170), Ui.Measure(text, f).Width + D(14)), h = D(20);
            Ui.FillRound(g, new RectangleF(x - w / 2, y, w, h), 6 * Ui.Sc, Theme.P.Surface);
            Ui.StrokeRound(g, new RectangleF(x - w / 2 + 0.5f, y + 0.5f, w - 1, h - 1), 6 * Ui.Sc, Theme.P.Border, 1f);
            Ui.Text(g, text, f, new Rectangle(x - w / 2 + D(6), y, w - D(10), h), c, Ui.Center);
            return y + h;
        }

        public void PaintBehind(Graphics g, Control c)
        {
            System.Drawing.Drawing2D.GraphicsState was = g.Save();
            g.TranslateTransform(-c.Left, -c.Top);
            Draw(g);
            g.Restore(was);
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
                g.InterpolationMode = pressed ? InterpolationMode.Low : InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(sizes[k], area);
                g.PixelOffsetMode = PixelOffsetMode.Default;
            }
            else
            {
                using (SolidBrush b = new SolidBrush(p.Surface)) g.FillRectangle(b, area);
                float step = 50 * zoom;
                while (step < D(18)) step *= 2;
                using (SolidBrush b = new SolidBrush(p.Border))
                    for (float x = left + step; x < area.Right - 2 && x < Width; x += step)
                    {
                        if (x < 0) continue;
                        for (float y = top + step; y < area.Bottom - 2 && y < Height; y += step) if (y >= 0) g.FillRectangle(b, x, y, D(2), D(2));
                    }
            }
            using (Pen pen = new Pen(p.Border)) g.DrawRectangle(pen, area.X, area.Y, area.Width, area.Height);
            Icons.Smooth(g);
            for (int turn = 0; turn < 4; turn++)
                foreach (MapSpot s in map.Spots)
                {
                    bool sel = Selected.Contains(s.Host);
                    if (sel != (turn > 1)) continue;
                    Host h = Store.FindHost(s.Host);
                    Point c = At(s);
                    if (h == null || c.X < -D(100) || c.Y < -D(60) || c.X > Width + D(100) || c.Y > Height + D(60)) continue;
                    Marker(g, c, h, sel, s.Host == hover, false, turn % 2 == 0);
                }
            if (Placing.Count > 0 && ghost.X >= 0)
            {
                Marker(g, ghost, Placing[0], false, true, true, true);
                if (Placing.Count > 1)
                {
                    string n = Placing.Count.ToString();
                    int r = Radius, b = D(22);
                    RectangleF br = new RectangleF(ghost.X + r * 0.4f, ghost.Y - r - D(6), Math.Max(b, Ui.Measure(n, Fonts.Strong(12f * Ui.Sc)).Width + D(12)), b);
                    Ui.FillRound(g, br, b / 2f, p.Orange);
                    Ui.Text(g, n, Fonts.Strong(12f * Ui.Sc), Rectangle.Round(br), Theme.Charcoal, Ui.Center);
                }
            }
        }
    }
}

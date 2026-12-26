using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal delegate void ItemPainter(Graphics g, Rectangle r, object item, bool selected, bool hover);

    internal sealed class ItemList : Painted
    {
        public readonly List<object> Items = new List<object>();
        public Func<object, int> HeightOf;
        public Func<object, bool> Selectable;
        public ItemPainter PaintItem;
        public event EventHandler SelectionChanged;
        public event Action<object> Activated;
        public event Action<object, Point> ContextRequested;
        public event Action<object, Point> ItemClicked;
        public string EmptyTitle, EmptyText;
        public bool EmptyNova = true;
        private int selected = -1, hover = -1;
        private int offset;
        private bool dragging;
        private int dragStart, dragOffset;
        public int Gap = 2;
        public int PadTop = 0;
        public Func<object, bool> CanDrag;
        public event Action<object, object, int> Dropped;
        public event Action<object, Point, bool> DraggedOut;
        public Func<object, bool> Holds;
        public Func<object, int> IndentOf;
        public Func<object, object, int, bool> CanDrop;
        public event Action<Point> BackgroundMenu;
        public object DropTarget;
        public int DropWhere;
        private bool overList, atHome;
        private object pressed;
        private Point pressAt = new Point(-1, -1);
        private int pressClicks;
        private bool moving;
        public bool Multi, StartFromSelected;
        public Func<object, bool> Markable;
        public readonly List<object> Marked = new List<object>();
        public event Action MarksChanged;
        private object anchor;
        private bool keepMarks;
        internal static Keys Held;

        public ItemList()
        {
            Cursor = Cursors.Default;
            HeightOf = delegate { return Ui.D(52); };
            Selectable = delegate { return true; };
        }

        public int SelectedIndex
        {
            get { return selected; }
            set
            {
                selected = value;
                EnsureVisible(selected);
                Invalidate();
            }
        }

        private void RaiseMarks()
        {
            Invalidate();
            Action h = MarksChanged;
            if (h != null) h();
        }

        public void ClearMarks()
        {
            anchor = null;
            if (Marked.Count == 0) return;
            Marked.Clear();
            RaiseMarks();
        }

        private bool CanMark(object o) { return Selectable(o) && (Markable == null || Markable(o)); }

        private bool Mark(int h, Keys keys)
        {
            object item = Items[h];
            if (!Multi || (keys & (Keys.Control | Keys.Shift)) == 0 || !CanMark(item)) return false;
            if (Marked.Count == 0)
            {
                object now = StartFromSelected ? SelectedItem : null;
                if (now != null && now != item && CanMark(now)) { Marked.Add(now); anchor = now; }
            }
            int from = anchor == null ? -1 : Items.IndexOf(anchor);
            if ((keys & Keys.Shift) != 0 && from >= 0)
            {
                if ((keys & Keys.Control) == 0) Marked.Clear();
                for (int i = Math.Min(from, h); i <= Math.Max(from, h); i++)
                    if (CanMark(Items[i]) && !Marked.Contains(Items[i])) Marked.Add(Items[i]);
            }
            else
            {
                if (!Marked.Remove(item)) Marked.Add(item);
                anchor = item;
            }
            RaiseMarks();
            return true;
        }

        public void MarkAll()
        {
            Marked.Clear();
            foreach (object o in Items) if (CanMark(o)) Marked.Add(o);
            RaiseMarks();
        }

        public object SelectedItem { get { return selected >= 0 && selected < Items.Count ? Items[selected] : null; } }

        public void SelectItem(object item)
        {
            selected = item == null ? -1 : Items.IndexOf(item);
            Marked.Clear();
            anchor = null;
            EnsureVisible(selected);
            Invalidate();
        }

        public void SetItems(IEnumerable<object> items, object keepSelected)
        {
            Items.Clear();
            Items.AddRange(items);
            if (Marked.Count > 0)
            {
                HashSet<object> here = new HashSet<object>(Items);
                Marked.RemoveAll(delegate(object o) { return !here.Contains(o); });
            }
            selected = keepSelected == null ? -1 : Items.IndexOf(keepSelected);
            Clamp();
            Invalidate();
        }

        public Point PressAt { get { return pressAt; } }

        public int Offset
        {
            get { return offset; }
            set { offset = value; Clamp(); Invalidate(); }
        }

        public int Total
        {
            get
            {
                int t = PadTop;
                foreach (object o in Items) t += HeightOf(o) + D(Gap);
                return moving ? t + D(40) : t;
            }
        }

        private int Max { get { return Math.Max(0, Total - Height); } }

        private void Clamp()
        {
            offset = Math.Max(0, Math.Min(Max, offset));
        }

        private int TopOf(int index)
        {
            int y = PadTop;
            for (int i = 0; i < index; i++) y += HeightOf(Items[i]) + D(Gap);
            return y;
        }

        private void EnsureVisible(int index)
        {
            if (index < 0 || index >= Items.Count) return;
            int y = TopOf(index), h = HeightOf(Items[index]);
            if (y < offset) offset = y;
            else if (y + h > offset + Height) offset = y + h - Height;
            Clamp();
        }

        private int HitTest(Point p)
        {
            int y = PadTop - offset;
            for (int i = 0; i < Items.Count; i++)
            {
                int h = HeightOf(Items[i]);
                if (p.Y >= y && p.Y < y + h) return i;
                y += h + D(Gap);
            }
            return -1;
        }

        private void Aim(Point p)
        {
            DropTarget = null;
            DropWhere = 1;
            atHome = false;
            overList = p.X >= 0 && p.X < Width && p.Y > -D(30) && p.Y < Height + D(30);
            if (!overList) return;
            int at = Math.Max(0, Math.Min(Height - 1, p.Y)), y = PadTop - offset;
            for (int i = 0; i < Items.Count; i++)
            {
                int h = HeightOf(Items[i]) + D(Gap);
                if (at >= y + h) { y += h; continue; }
                bool holds = Holds != null && Holds(Items[i]);
                int edge = holds ? h * 3 / 10 : h / 2;
                DropTarget = Items[i];
                DropWhere = at < y + edge ? -1 : at >= y + h - edge ? 1 : 0;
                if (DropWhere == 1 && holds && i + 1 < Items.Count && IndentOf(Items[i + 1]) > IndentOf(Items[i]))
                {
                    DropTarget = Items[i + 1];
                    DropWhere = -1;
                }
                break;
            }
            atHome = DropTarget == pressed;
            if (CanDrop != null && !CanDrop(pressed, DropTarget, DropWhere)) { overList = false; DropTarget = null; }
        }

        private void PaintDrop(Graphics g, int w)
        {
            Palette p = Theme.P;
            int i = DropTarget == null ? Items.Count - 1 : Items.IndexOf(DropTarget);
            if (i < 0) return;
            int top = TopOf(i) - offset, h = HeightOf(Items[i]);
            if (DropWhere == 0)
            {
                Ui.StrokeRound(g, new RectangleF(D(6) + 0.5f, top + 0.5f, w - D(12) - 1, h - 1), 8 * Sc, p.Orange, 1.6f * Sc);
                return;
            }
            int x = DropTarget == null ? D(12) : IndentOf(DropTarget);
            float r = 3.5f * Sc, y = DropWhere < 0 ? top - D(Gap) / 2f : top + h + D(Gap) / 2f;
            y = Math.Max(r + 1, Math.Min(Height - r - 1, y));
            using (SolidBrush b = new SolidBrush(p.Orange))
            {
                g.FillEllipse(b, x, y - r, 2 * r, 2 * r);
                g.FillRectangle(b, x + r, y - Sc, w - D(12) - x - r, 2 * Sc);
            }
        }

        private bool BarVisible { get { return Max > 0; } }

        private Rectangle Thumb
        {
            get
            {
                if (Max <= 0) return Rectangle.Empty;
                int track = Height - D(8);
                int th = Math.Max(D(30), (int)((long)track * Height / Math.Max(1, Total)));
                int y = D(4) + (int)((long)(track - th) * offset / Max);
                return new Rectangle(Width - D(7), y, D(5), th);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            offset -= e.Delta / 2;
            Clamp();
            int h = HitTest(e.Location);
            hover = h;
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging)
            {
                Rectangle t = Thumb;
                int track = Height - D(8) - t.Height;
                if (track > 0) offset = dragOffset + (int)((long)(e.Y - dragStart) * Max / track);
                Clamp();
                Invalidate();
                return;
            }
            if (pressed != null && !moving && (Math.Abs(e.X - pressAt.X) > D(5) || Math.Abs(e.Y - pressAt.Y) > D(5)) && CanDrag != null && CanDrag(pressed)) moving = true;
            if (moving && DraggedOut != null)
            {
                Cursor = Cursors.SizeAll;
                hover = -1;
                DraggedOut(pressed, PointToScreen(e.Location), false);
                return;
            }
            if (moving)
            {
                if (e.Y < D(16)) offset -= D(8);
                else if (e.Y > Height - D(16)) offset += D(8);
                Clamp();
                Aim(e.Location);
                hover = -1;
                Cursor = overList || atHome ? Cursors.SizeAll : Cursors.No;
                Invalidate();
                return;
            }
            int h = HitTest(e.Location);
            if (h >= 0 && !Selectable(Items[h])) h = -1;
            if (h != hover) { hover = h; Invalidate(); }
            Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = -1;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (BarVisible && e.X >= Width - D(10))
            {
                dragging = true;
                dragStart = e.Y;
                dragOffset = offset;
                Capture = true;
                return;
            }
            int h = HitTest(e.Location);
            if (h < 0)
            {
                Action<Point> bg = BackgroundMenu;
                if (bg != null && e.Button == MouseButtons.Right) bg(e.Location);
                return;
            }
            object item = Items[h];
            if (e.Button == MouseButtons.Left && Mark(h, ModifierKeys | Held)) return;
            bool among = Marked.Count > 1 && Marked.Contains(item);
            if (among && e.Button == MouseButtons.Right)
            {
                Action<object, Point> many = ContextRequested;
                if (many != null) many(item, e.Location);
                return;
            }
            if (!among && Marked.Count > 0) { ClearMarks(); selected = -1; }
            keepMarks = among;
            if (e.Button == MouseButtons.Left)
            {
                pressed = item;
                pressAt = e.Location;
                pressClicks = e.Clicks;
                Capture = true;
            }
            if (Selectable(item) && !among)
            {
                if (h != selected)
                {
                    selected = h;
                    Invalidate();
                    EventHandler ev = SelectionChanged;
                    if (ev != null) ev(this, EventArgs.Empty);
                }
            }
            if (e.Button == MouseButtons.Right)
            {
                Action<object, Point> c = ContextRequested;
                if (c != null) c(item, e.Location);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            Capture = false;
            object item = pressed, target = DropTarget;
            int where = DropWhere;
            bool dropped = moving && overList;
            bool carried = moving && DraggedOut != null;
            bool click = item != null && !moving && pressClicks == 1;
            pressed = null;
            DropTarget = null;
            moving = overList = false;
            Cursor = Cursors.Default;
            Clamp();
            Invalidate();
            base.OnMouseUp(e);
            bool alone = keepMarks && click;
            keepMarks = false;
            if (carried) DraggedOut(item, PointToScreen(e.Location), true);
            else if (dropped && Dropped != null) Dropped(item, target, where);
            else if (alone)
            {
                ClearMarks();
                selected = Items.IndexOf(item);
                EventHandler ev = SelectionChanged;
                if (ev != null) ev(this, EventArgs.Empty);
            }
            else if (click && ItemClicked != null) ItemClicked(item, e.Location);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            int h = HitTest(e.Location);
            if (h < 0 || e.Button != MouseButtons.Left || Marked.Count > 0 || (ModifierKeys & (Keys.Control | Keys.Shift)) != 0) return;
            Action<object> a = Activated;
            if (a != null && Selectable(Items[h])) a(Items[h]);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.Enter || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Multi && e.KeyData == (Keys.Control | Keys.A)) { MarkAll(); e.Handled = true; return; }
            int dir = e.KeyCode == Keys.Up ? -1 : e.KeyCode == Keys.Down ? 1 : 0;
            if (dir != 0)
            {
                pressAt = new Point(-1, -1);
                int i = selected;
                do { i += dir; } while (i >= 0 && i < Items.Count && !Selectable(Items[i]));
                if (i >= 0 && i < Items.Count)
                {
                    ClearMarks();
                    selected = i;
                    EnsureVisible(i);
                    Invalidate();
                    EventHandler ev = SelectionChanged;
                    if (ev != null) ev(this, EventArgs.Empty);
                }
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter && SelectedItem != null && Marked.Count < 2)
            {
                Action<object> a = Activated;
                if (a != null) a(SelectedItem);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Clamp();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            if (Items.Count == 0)
            {
                PaintEmpty(g);
                return;
            }
            int y = PadTop - offset;
            int w = Width - (BarVisible ? D(10) : 0);
            for (int i = 0; i < Items.Count; i++)
            {
                int h = HeightOf(Items[i]);
                if (y + h >= 0 && y <= Height)
                {
                    Rectangle r = new Rectangle(0, y, w, h);
                    PaintItem(g, r, Items[i], Marked.Count > 1 ? Marked.Contains(Items[i]) : i == selected, i == hover);
                }
                y += h + D(Gap);
                if (y > Height) break;
            }
            if (moving && overList) PaintDrop(g, w);
            Rectangle t = Thumb;
            if (!t.IsEmpty) Ui.FillRound(g, t, t.Width / 2f, dragging ? p.Faint : p.Track);
        }

        private void PaintEmpty(Graphics g)
        {
            Palette p = Theme.P;
            if (EmptyTitle == null) return;
            int y = Math.Max(D(16), Height / 2 - D(90));
            if (EmptyNova)
            {
                int s = D(56);
                Icons.NovaBadge(g, new RectangleF((Width - s) / 2f, y, s, s));
                y += s + D(14);
            }
            Ui.Text(g, EmptyTitle, Fonts.Strong(14.5f * Sc), new Rectangle(D(12), y, Width - D(24), D(22)), p.Text, Ui.Center);
            y += D(26);
            if (EmptyText != null)
            {
                Rectangle tr = new Rectangle(D(20), y, Width - D(40), Ui.WrapHeight(EmptyText, Fonts.Body(13f * Sc), Width - D(40)) + D(4));
                TextRenderer.DrawText(g, EmptyText, Fonts.Body(13f * Sc), tr, p.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            }
        }

        public static void Row(Graphics g, Rectangle r, bool selected, bool hover)
        {
            Palette p = Theme.P;
            RectangleF rr = new RectangleF(r.X + Ui.D(6), r.Y, r.Width - Ui.D(12), r.Height);
            if (selected) Ui.FillRound(g, rr, 10 * Ui.Sc, p.OrangeSoft);
            else if (hover) Ui.FillRound(g, rr, 10 * Ui.Sc, p.HoverFill);
            if (selected)
            {
                RectangleF bar = new RectangleF(rr.X, rr.Y + rr.Height * 0.25f, 3 * Ui.Sc, rr.Height * 0.5f);
                Ui.FillRound(g, bar, 1.5f * Ui.Sc, p.Orange);
            }
        }
    }
}

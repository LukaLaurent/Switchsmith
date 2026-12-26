using System;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class Swatches : Painted
    {
        private readonly string[] names;
        private string value;
        private int over = -1;
        public Color Auto = Color.Empty;
        public event Action Changed;

        public Swatches(string[] names)
        {
            this.names = names;
            value = names[0];
            Size = new Size(names.Length * D(26), D(32));
        }

        public string Value
        {
            get { return value; }
            set { this.value = value; Invalidate(); }
        }

        private int At(int x) { return Math.Max(0, Math.Min(names.Length - 1, x / D(26))); }

        private void Pick(int i)
        {
            if (i < 0 || i >= names.Length || names[i] == value) return;
            Value = names[i];
            if (Changed != null) Changed();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button == MouseButtons.Left) Pick(At(e.X));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (At(e.X) == over) return;
            over = At(e.X);
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e) { over = -1; base.OnMouseLeave(e); }

        protected override bool IsInputKey(Keys keyData) { return keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            int i = Array.IndexOf(names, value);
            if (e.KeyCode == Keys.Left) Pick(i - 1);
            else if (e.KeyCode == Keys.Right) Pick(i + 1);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            for (int i = 0; i < names.Length; i++)
            {
                float d = D(names[i] == value || i == over ? 18 : 16), x = i * D(26) + (D(26) - d) / 2f, y = (Height - d) / 2f;
                Color c = names[i] == "auto" ? (Auto.IsEmpty ? p.Text : Auto) : MapStyle.Of(names[i]);
                using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x, y, d, d);
                if (names[i] == "auto") using (Pen edge = new Pen(p.Muted, Sc)) g.DrawEllipse(edge, x, y, d, d);
                if (names[i] == value) using (Pen ring = new Pen(p.Text, 1.8f * Sc)) g.DrawEllipse(ring, x - D(3), y - D(3), d + D(6), d + D(6));
            }
        }
    }
}

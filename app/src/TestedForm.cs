using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class TestedForm : DialogForm
    {
        private readonly ScrollPanel scroll;

        public TestedForm() : base(L.T("testedTitle"), "checklist", 620, 600)
        {
            int left = Ui.D(24), width = Ui.D(572);
            int noteH = Ui.WrapHeight(L.T("testedNote"), Fonts.Body(13f * Ui.Sc), width);
            Label note = Ui.Label(L.T("testedNote"), Fonts.Body(13f * Ui.Sc), Theme.P.Muted);
            note.AutoSize = false;
            note.Bounds = new Rectangle(left, Ui.D(14), width, noteH + Ui.D(6));
            Body.Controls.Add(note);
            scroll = new ScrollPanel();
            scroll.BackColor = scroll.Content.BackColor = Theme.P.Surface;
            Body.Controls.Add(scroll);
            Rows rows = new Rows();
            scroll.Content.Controls.Add(rows);
            Body.Resize += delegate
            {
                scroll.Bounds = new Rectangle(left, note.Bottom + Ui.D(8), Body.Width - left - Ui.D(14), Math.Max(Ui.D(40), Body.Height - note.Bottom - Ui.D(12)));
                scroll.SetContentHeight(rows.Need);
                rows.Bounds = new Rectangle(0, 0, scroll.Content.Width - Ui.D(8), rows.Need);
            };
            AddButton(L.T("close"), null, BtnKind.Primary, DialogResult.OK);
        }

        private sealed class Rows : Pane
        {
            private const int RowH = 52;

            public Rows() { BackColor = Theme.P.Surface; }

            public int Need { get { return Ui.D(RowH) * Catalog.Models.Count; } }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Palette p = Theme.P;
                int y = 0, stateW = Ui.D(110), softW = Ui.D(120);
                foreach (SwitchModel m in Catalog.Models)
                {
                    int textW = Width - stateW - softW - Ui.D(8);
                    Ui.Text(e.Graphics, m.Title, Fonts.Strong(14f * Ui.Sc), new Rectangle(0, y + Ui.D(7), textW, Ui.D(20)), p.Text, Ui.Left);
                    Ui.Text(e.Graphics, L.F("testedCovers", m.Covers), Fonts.Body(12.5f * Ui.Sc), new Rectangle(0, y + Ui.D(27), textW, Ui.D(18)), p.Muted, Ui.Left);
                    Ui.Text(e.Graphics, m.Software, Fonts.Body(13f * Ui.Sc), new Rectangle(textW + Ui.D(8), y, softW, Ui.D(RowH)), p.Muted, Ui.Left);
                    Ui.Text(e.Graphics, L.T(m.ConsoleOnly ? "testedConsole" : "testedWorks"), Fonts.Strong(13f * Ui.Sc), new Rectangle(Width - stateW, y, stateW, Ui.D(RowH)), m.ConsoleOnly ? p.Muted : p.Success, Ui.Left);
                    y += Ui.D(RowH);
                    using (Pen pen = new Pen(p.Border)) e.Graphics.DrawLine(pen, 0, y - 1, Width, y - 1);
                }
            }
        }
    }
}

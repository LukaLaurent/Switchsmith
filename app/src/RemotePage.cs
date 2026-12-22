using System;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed partial class SwitchesPage
    {
        private Pane remote;
        private SessionState remoteState;
        private Btn fullBtn;

        private void ShowRemote(Session s)
        {
            ClearArea();
            Palette p = Theme.P;
            remoteState = s.State;
            bool open = s.State != SessionState.Closed;
            remote = new Pane();
            remote.BackColor = p.Bg;
            Card bar = new Card();
            bar.Name = "bar";
            bool on = s.State == SessionState.Connected;
            stateChip = new Chip(L.T(on ? "stateConnected" : open ? "stateConnecting" : "stateClosed"), "circle", on ? p.SuccessSoft : open ? p.WarningSoft : p.Surface2, on ? p.Success : open ? p.Warning : p.Muted);
            bar.Controls.Add(stateChip);
            promptLabel = Ui.Label(s.Host.Target, Fonts.Mono(13f * Ui.Sc), p.Muted);
            promptLabel.AutoSize = false;
            promptLabel.AutoEllipsis = true;
            promptLabel.TextAlign = ContentAlignment.MiddleLeft;
            bar.Controls.Add(promptLabel);
            fullBtn = new Btn(L.T("fullScreen"), "crop_square", BtnKind.Secondary, delegate { main.Deck.For(s).GoFull(); }).Small();
            fullBtn.Enabled = on;
            connBtn = new Btn(L.T(open ? "disconnect" : "reconnect"), open ? "link_off" : "refresh", open ? BtnKind.Secondary : BtnKind.Primary, delegate
            {
                if (s.State != SessionState.Closed) main.Deck.For(s).Stop();
                else { Sessions.StartAsync(s); ShowRemote(s); }
            }).Small();
            moreBtn = new Btn(null, "more_vert", BtnKind.Ghost, null).Small();
            moreBtn.Click += delegate { RemoteMenu(s); };
            bar.Controls.Add(fullBtn);
            bar.Controls.Add(connBtn);
            bar.Controls.Add(moreBtn);
            remote.Controls.Add(bar);
            if (!open)
            {
                EmptyState es = new EmptyState(L.T("stateClosed"), s.CloseReason ?? L.T("rdpClosedText"), null, null, null);
                es.Name = "ended";
                remote.Controls.Add(es);
            }
            area.Controls.Add(remote);
            LayArea();
        }

        private void LayRemote()
        {
            Control bar = remote.Controls["bar"], ended = remote.Controls["ended"];
            bar.Bounds = new Rectangle(0, 0, remote.Width, D(56));
            stateChip.Location = new Point(D(16), (bar.Height - stateChip.Height) / 2);
            int x = bar.Width - D(12);
            foreach (Control b in new Control[] { moreBtn, connBtn, fullBtn })
            {
                b.Location = new Point(x - b.Width, (bar.Height - b.Height) / 2);
                x = b.Left - D(6);
            }
            promptLabel.Bounds = new Rectangle(stateChip.Right + D(12), (bar.Height - D(22)) / 2, Math.Max(D(10), x - stateChip.Right - D(22)), D(22));
            if (ended != null) ended.Bounds = new Rectangle(0, D(66), remote.Width, Math.Max(D(100), remote.Height - D(66)));
        }

        private void RemoteMenu(Session s)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("edit"), "edit", delegate { EditHost(Store.FindHost(s.Host.Id)); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("closeSession"), "close", delegate { CloseSession(s); }).Tag = "danger";
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(moreBtn, new Point(moreBtn.Width - m.PreferredSize.Width, moreBtn.Height + D(4)));
        }
    }
}

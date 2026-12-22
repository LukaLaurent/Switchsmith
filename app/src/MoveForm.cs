using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class MoveForm : DialogForm
    {
        private readonly Dropdown pick;

        public string Folder { get { return pick.Value as string ?? ""; } }

        public MoveForm(List<Host> hosts) : base(hosts.Count == 1 ? L.F("moveOneTitle", hosts[0].Name) : L.F("moveManyTitle", hosts.Count), "folder_open", 460, 246)
        {
            AddLabel(Body, L.T("fieldFolder"), Ui.D(24), Ui.D(20), Ui.D(412), false);
            pick = new Dropdown();
            pick.Bounds = new Rectangle(Ui.D(24), Ui.D(46), Ui.D(412), Ui.D(40));
            pick.Items.Add(new DropItem(L.T("noFolder"), ""));
            List<string> paths = new List<string>(Store.Folders);
            paths.Sort(StringComparer.CurrentCultureIgnoreCase);
            foreach (string path in paths) pick.Items.Add(new DropItem(path.Replace("/", " / "), path) { Icon = "folder" });
            string now = hosts[0].Group;
            bool same = hosts.TrueForAll(delegate(Host h) { return h.Group == now; });
            pick.SelectValue(same ? now : "");
            if (pick.SelectedIndex < 0) pick.SelectedIndex = 0;
            Body.Controls.Add(pick);
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            AddButton(L.T("moveWord"), null, BtnKind.Primary, DialogResult.OK);
        }
    }
}

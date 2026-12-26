using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO.Ports;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class HostDialog : DialogForm
    {
        private readonly Host host;
        private readonly bool isNew;
        private TextField name, address, port, user, pass, ports;
        private Segmented kind;
        private Dropdown com, baud, make, model, folder;
        private Pane sshPane, serialPane, demoPane, rdpPane;
        private Dropdown size;
        private Check startFull, clip;
        private Btn more;
        private Label userLabel, passLabel, passHint, portsLabel, portsHint;
        private int passX, userX;
        private string lastKind;
        public Host Result;

        public HostDialog(Host source) : this(source, "") { }

        public HostDialog(Host source, string inFolder)
            : base(source == null ? L.T("addSwitch") : L.F("editSwitch", source.Name), source == null ? "add" : "edit", 620, 640)
        {
            isNew = source == null;
            host = source == null ? new Host() : source.Clone();
            if (isNew) host.Group = inFolder;
            more = AddButton(L.T("advanced"), "tune", BtnKind.Ghost, delegate { Advanced(); });
            Build();
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            AddButton(isNew ? L.T("addSwitchShort") : L.T("save"), "check", BtnKind.Primary, delegate { Save(); });
        }

        private int D(float v) { return Ui.D(v); }

        private Label Caption(Control parent, string text, int x, int y)
        {
            Label l = Ui.Label(text, Fonts.Strong(13f * Ui.Sc), Theme.P.Text);
            l.Location = new Point(x, y);
            parent.Controls.Add(l);
            return l;
        }

        private TextField Field(Control parent, string label, string value, string placeholder, string icon, bool pw, bool mono, int x, int y, int w)
        {
            Caption(parent, label, x, y);
            TextField f = new TextField(value, placeholder, icon, pw, mono);
            f.Bounds = new Rectangle(x, y + D(24), w, D(40));
            parent.Controls.Add(f);
            return f;
        }

        private Label Hint(Control parent, string text, int x, int y, int w)
        {
            Label l = Ui.Label(text, Fonts.Body(12.5f * Ui.Sc), Theme.P.Muted);
            l.AutoSize = false;
            l.Bounds = new Rectangle(x, y, w, Ui.WrapHeight(text, l.Font, w) + D(2));
            parent.Controls.Add(l);
            return l;
        }

        private void Build()
        {
            Pane c = Body;
            int L0 = D(24), W = D(572), half = (W - D(16)) / 2;
            int y = D(20);
            name = Field(c, L.T("fieldName"), host.Name, L.T("phName"), "label", false, false, L0, y, half);
            Caption(c, L.T("fieldFolder"), L0 + half + D(16), y);
            folder = new Dropdown();
            folder.Bounds = new Rectangle(L0 + half + D(16), y + D(24), half, D(40));
            folder.Items.Add(new DropItem(L.T("noFolder"), ""));
            List<string> paths = new List<string>(Store.Folders);
            paths.Sort(StringComparer.CurrentCultureIgnoreCase);
            foreach (string path in paths) folder.Items.Add(new DropItem(path.Replace("/", " / "), path) { Icon = "folder" });
            folder.SelectValue(host.Group);
            if (folder.SelectedIndex < 0) folder.SelectedIndex = 0;
            c.Controls.Add(folder);
            y += D(80);
            Caption(c, L.T("fieldKind"), L0, y);
            int sel = Math.Max(0, Array.IndexOf(Kinds, host.Kind));
            kind = new Segmented(new[] { "SSH", "Telnet", L.T("kindSerial"), L.T("kindRdp"), L.T("kindDemo") }, sel);
            kind.Location = new Point(L0, y + D(24));
            kind.Changed += delegate { ShowKind(); };
            c.Controls.Add(kind);
            y += D(80);

            sshPane = new Pane { BackColor = Theme.P.Surface, Bounds = new Rectangle(0, y, D(620), D(70)) };
            address = Field(sshPane, L.T("fieldAddress"), host.Address, "10.0.1.2", "dns", false, false, L0, 0, W - D(140));
            port = Field(sshPane, L.T("fieldPort"), host.Port.ToString(), "22", null, false, false, L0 + W - D(124), 0, D(124));
            c.Controls.Add(sshPane);

            serialPane = new Pane { BackColor = Theme.P.Surface, Bounds = new Rectangle(0, y, D(620), D(70)) };
            Caption(serialPane, L.T("fieldCom"), L0, 0);
            com = new Dropdown();
            com.Bounds = new Rectangle(L0, D(24), half, D(40));
            List<string> names = new List<string>();
            try { names.AddRange(SerialPort.GetPortNames()); } catch { }
            if (!names.Contains(host.ComPort)) names.Add(host.ComPort);
            names.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string n in names) com.Items.Add(new DropItem(n, n) { Icon = "usb" });
            com.SelectValue(host.ComPort);
            serialPane.Controls.Add(com);
            Caption(serialPane, L.T("fieldBaud"), L0 + half + D(16), 0);
            baud = new Dropdown();
            baud.Bounds = new Rectangle(L0 + half + D(16), D(24), half, D(40));
            foreach (int b in new[] { 9600, 19200, 38400, 57600, 115200 }) baud.Items.Add(new DropItem(b.ToString(), b));
            baud.SelectValue(host.Baud);
            if (baud.SelectedIndex < 0) baud.SelectedIndex = 0;
            serialPane.Controls.Add(baud);
            c.Controls.Add(serialPane);

            demoPane = new Pane { BackColor = Theme.P.Surface, Bounds = new Rectangle(0, y, D(620), D(70)) };
            Caption(demoPane, L.T("fieldBrand"), L0, 0);
            Caption(demoPane, L.T("fieldModel"), L0 + half + D(16), 0);
            make = new Dropdown();
            make.Bounds = new Rectangle(L0, D(24), half, D(40));
            foreach (Brand b in Brand.All) make.Items.Add(new DropItem(b.Name, b.Id) { Icon = "router" });
            make.Changed += delegate { FillModels(null); ShowKind(); };
            demoPane.Controls.Add(make);
            model = new Dropdown();
            model.Bounds = new Rectangle(L0 + half + D(16), D(24), half, D(40));
            demoPane.Controls.Add(model);
            SwitchModel chosen = Catalog.Find(host.DemoModel) ?? Catalog.Models[0];
            make.SelectValue(chosen.Brand.Id);
            FillModels(chosen.Id);
            c.Controls.Add(demoPane);
            y += D(80);

            user = Field(c, L.T("fieldUser"), host.Username, "admin", "person", false, false, L0, y, half);
            userLabel = (Label)c.Controls[c.Controls.Count - 2];
            string pw = Secret.Reveal(host.Password);
            if (pw.Length == 0 && host.AutoEnable && (host.Kind == "serial" || host.Kind == "demo"))
            {
                pw = Secret.Reveal(host.Enable);
                host.Enable = "";
            }
            pass = Field(c, L.T("fieldPassword"), pw, null, "key", true, false, L0 + half + D(16), y, half);
            passLabel = (Label)c.Controls[c.Controls.Count - 2];
            passX = L0 + half + D(16);
            userX = L0;
            y += D(68);
            passHint = Hint(c, L.T("passwordHint"), L0, y, W);
            y += D(36);

            List<string> names2 = new List<string>();
            foreach (PortInfo p in host.Ports) names2.Add(p.Name);
            ports = Field(c, L.T("fieldPorts"), Ports.Compact(names2), "Gi1/0/1-48, Te1/1/1-4", "settings_ethernet", false, true, L0, y, W);
            portsLabel = (Label)c.Controls[c.Controls.Count - 2];
            rdpPane = new Pane { BackColor = Theme.P.Surface, Bounds = new Rectangle(0, y, D(620), D(110)) };
            Caption(rdpPane, L.T("rdpSize"), L0, 0);
            size = new Dropdown();
            size.Bounds = new Rectangle(L0, D(24), half, D(40));
            size.Items.Add(new DropItem(L.T("rdpFit"), "fit"));
            foreach (string r in new[] { "1280x720", "1366x768", "1600x900", "1920x1080", "2560x1440", "3840x2160" }) size.Items.Add(new DropItem(r.Replace("x", " x "), r));
            size.SelectValue(host.RdpSize);
            if (size.SelectedIndex < 0) size.SelectedIndex = 0;
            rdpPane.Controls.Add(size);
            startFull = new Check(L.T("rdpFull"), host.RdpFull);
            startFull.Location = new Point(L0 + half + D(16), D(16));
            rdpPane.Controls.Add(startFull);
            clip = new Check(L.T("rdpClipboard"), host.RdpClipboard);
            clip.Location = new Point(L0 + half + D(16), D(48));
            rdpPane.Controls.Add(clip);
            c.Controls.Add(rdpPane);
            y += D(68);
            portsHint = Hint(c, L.T("portsFieldHint"), L0, y, W);
            lastKind = KindValue;
            ShowKind();
        }

        private void FillModels(string id)
        {
            model.Items.Clear();
            foreach (SwitchModel m in Catalog.Models)
                if (!m.ConsoleOnly && m.Brand.Id == make.Value as string) model.Items.Add(new DropItem(m.Title, m.Id) { Sub = m.Software });
            model.SelectValue(id);
            if (model.SelectedIndex < 0) model.SelectedIndex = 0;
        }

        private static readonly string[] Kinds = { "ssh", "telnet", "serial", "rdp", "demo" };

        private string KindValue { get { return Kinds[kind.SelectedIndex]; } }

        private static bool Networked(string k) { return k == "ssh" || k == "telnet" || k == "rdp"; }

        private void ShowKind()
        {
            string k = KindValue;
            sshPane.Visible = Networked(k);
            rdpPane.Visible = k == "rdp";
            ports.Visible = portsLabel.Visible = portsHint.Visible = k != "rdp";
            more.Visible = k != "demo";
            string at = port.Text.Trim();
            if (Networked(k) && (at == "22" || at == "23" || at == "3389") && k != lastKind) port.Text = Host.DefaultPort(k).ToString();
            if (Networked(k)) lastKind = k;
            serialPane.Visible = k == "serial";
            demoPane.Visible = k == "demo";
            user.Visible = userLabel.Visible = k != "demo";
            int px = k == "demo" ? userX : passX;
            pass.Left = px;
            passLabel.Left = px;
            passHint.Text = L.T(k == "demo" ? "demoPasswordHint" : k == "rdp" ? "rdpPasswordHint" : k == "telnet" ? "telnetPasswordHint" : "passwordHint");
            Brand lab = Brand.Get(make.Value as string);
            bool open = k == "demo" && lab != Brand.Cisco && lab != Brand.Arista;
            pass.Visible = passLabel.Visible = !open;
            if (open) passHint.Text = L.T("labNoPassword");
            passHint.Top = open ? passLabel.Top : pass.Bottom + D(4);
        }

        private void Advanced()
        {
            using (AdvancedForm f = new AdvancedForm(host, KindValue)) f.ShowDialog(this);
        }

        private void Save()
        {
            bool ok = true;
            if (name.Text.Trim().Length == 0) { name.Error = true; name.Invalidate(); ok = false; }
            string k = KindValue;
            int portNo = 22;
            if (Networked(k))
            {
                if (address.Text.Trim().Length == 0 || address.Text.Trim().Contains(" ")) { address.Error = true; address.Invalidate(); ok = false; }
                if (!int.TryParse(port.Text.Trim(), out portNo) || portNo < 1 || portNo > 65535) { port.Error = true; port.Invalidate(); ok = false; }
            }
            List<string> errors = new List<string>();
            List<string> list = k == "rdp" ? new List<string>() : Ports.Expand(ports.Text, errors);
            if (errors.Count > 0)
            {
                ports.Error = true;
                ports.Invalidate();
                portsHint.Text = L.F("badPorts", string.Join(", ", errors.ToArray()));
                portsHint.ForeColor = Theme.P.Danger;
                ok = false;
            }
            if (!ok) return;
            host.Name = name.Text.Trim();
            host.Group = folder.Value as string ?? "";
            host.Kind = k;
            host.Address = address.Text.Trim();
            host.Port = portNo;
            if (k != "telnet") host.Raw = false;
            host.Legacy = true;
            host.ComPort = com.Value as string ?? "COM1";
            host.Baud = baud.Value is int ? (int)baud.Value : 9600;
            host.DemoModel = model.Value as string ?? "C9300-48P";
            host.Username = k == "demo" ? "" : user.Text.Trim();
            host.Password = Secret.Protect(pass.Text);
            if (k == "demo" || k == "rdp") host.Enable = "";
            host.RdpSize = size.Value as string ?? "fit";
            host.RdpFull = startFull.Checked;
            host.RdpClipboard = clip.Checked;
            host.Ports.Clear();
            foreach (string n in Ports.Sorted(list)) host.Ports.Add(new PortInfo(n, ""));
            if (host.Ports.Count > 0) host.PortsAsked = true;
            Result = host;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            name.Box.Focus();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class ValuesPane : ScrollPanel
    {
        private readonly List<KeyValuePair<string, TextField>> fields = new List<KeyValuePair<string, TextField>>();
        private readonly List<Label> labels = new List<Label>();
        public event EventHandler Submit;

        public ValuesPane()
        {
            BackColor = Theme.P.Surface;
        }

        public static int Needed(int count) { return count * Ui.D(74); }

        public int Count { get { return fields.Count; } }

        public void Load(Template t, Dictionary<string, string> values)
        {
            foreach (Label l in labels) { Content.Controls.Remove(l); l.Dispose(); }
            foreach (KeyValuePair<string, TextField> kv in fields) { Content.Controls.Remove(kv.Value); kv.Value.Dispose(); }
            labels.Clear();
            fields.Clear();
            if (t != null)
            {
                foreach (string v in t.AskedVariables)
                {
                    string text;
                    if (!values.TryGetValue(v, out text)) text = "";
                    Label l = Ui.Label(L.Pretty(v), Fonts.Strong(13f * Ui.Sc), Theme.P.Text);
                    TextField f = new TextField(text, null, null, false, true);
                    f.Submit += delegate { EventHandler h = Submit; if (h != null) h(this, EventArgs.Empty); };
                    Content.Controls.Add(l);
                    Content.Controls.Add(f);
                    labels.Add(l);
                    fields.Add(new KeyValuePair<string, TextField>(v, f));
                }
            }
            Lay();
        }

        private void Lay()
        {
            int need = Needed(fields.Count);
            int w = Width - (need > Height ? Ui.D(16) : 0);
            for (int i = 0; i < fields.Count; i++)
            {
                labels[i].Location = new Point(0, i * Ui.D(74));
                fields[i].Value.Bounds = new Rectangle(0, i * Ui.D(74) + Ui.D(24), w, Ui.D(40));
            }
            SetContentHeight(need);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (fields != null && fields.Count > 0) Lay();
        }

        public bool Read(Dictionary<string, string> into)
        {
            TextField bad = null;
            foreach (KeyValuePair<string, TextField> kv in fields)
            {
                string v = kv.Value.Text.Trim();
                if (v.Length == 0)
                {
                    kv.Value.Error = true;
                    kv.Value.Invalidate();
                    if (bad == null) bad = kv.Value;
                }
                into[kv.Key] = v;
            }
            if (bad != null) bad.Box.Focus();
            return bad == null;
        }

        public void FocusFirst()
        {
            if (fields.Count == 0) return;
            fields[0].Value.Box.Focus();
            fields[0].Value.Box.SelectAll();
        }
    }

    internal sealed class ValuesForm : DialogForm
    {
        private readonly ValuesPane pane;
        public readonly Dictionary<string, string> Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public ValuesForm(Template t, Dictionary<string, string> values)
            : base(t.Name, t.Icon, 480, 230)
        {
            int asked = t.AskedVariables.Count;
            Label hint = AddLabel(Body, L.T("askText"), Ui.D(24), Ui.D(18), Ui.D(432), false);
            int body = Math.Min(ValuesPane.Needed(asked), Ui.D(74 * 5));
            pane = new ValuesPane();
            pane.Bounds = new Rectangle(Ui.D(24), hint.Bottom + Ui.D(14), Ui.D(432), body);
            pane.Load(t, values);
            pane.Submit += delegate { Accept(); };
            Body.Controls.Add(pane);
            Height = HeaderH + FooterH + pane.Bottom + Ui.D(10);
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            AddButton(L.T("continue"), "chevron_right", BtnKind.Primary, delegate { Accept(); });
        }

        private void Accept()
        {
            if (!pane.Read(Values)) return;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            pane.FocusFirst();
        }
    }

    internal sealed class QuickDeployForm : DialogForm
    {
        private readonly List<string> ports;
        private readonly Dropdown pick;
        private readonly Label info;
        private readonly ValuesPane pane;
        private readonly Btn go;
        public Template Template;
        public readonly Dictionary<string, string> Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public QuickDeployForm(List<string> ports)
            : base(ports.Count == 1 ? L.F("deployOn", ports[0]) : L.F("deployTo", ports.Count), "rocket_launch", 520, 520)
        {
            this.ports = ports;
            int x = Ui.D(24), w = Ui.D(472);
            Label l = Ui.Label(L.T("fieldTemplate"), Fonts.Strong(13f * Ui.Sc), Theme.P.Text);
            l.Location = new Point(x, Ui.D(20));
            Body.Controls.Add(l);
            pick = new Dropdown();
            pick.Placeholder = L.T("pickTemplate");
            pick.Bounds = new Rectangle(x, Ui.D(44), w, Ui.D(40));
            List<Template> all = Store.Templates.FindAll(delegate(Template any) { return !any.ForSwitch; });
            all.Sort(delegate(Template a, Template b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            foreach (Template t in all)
                pick.Items.Add(new DropItem(t.Name, t.Id) { Dot = Theme.Accents[Math.Max(0, Math.Min(Theme.Accents.Length - 1, t.Color))] });
            pick.Changed += delegate { Choose(Store.FindTemplate(pick.Value as string)); };
            Body.Controls.Add(pick);
            info = Ui.Label("", Fonts.Body(12.5f * Ui.Sc), Theme.P.Muted);
            info.AutoSize = false;
            info.Bounds = new Rectangle(x, Ui.D(92), w, Ui.D(40));
            Body.Controls.Add(info);
            pane = new ValuesPane();
            pane.Bounds = new Rectangle(x, Ui.D(140), w, Ui.D(520) - HeaderH - FooterH - Ui.D(150));
            pane.Submit += delegate { Accept(); };
            Body.Controls.Add(pane);
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            go = AddButton(L.T("deploy"), "rocket_launch", BtnKind.Primary, delegate { Accept(); });
            Template first = all.Find(delegate(Template t) { return Fits(t); }) ?? (all.Count > 0 ? all[0] : null);
            pick.SelectValue(first == null ? null : first.Id);
            Choose(first);
        }

        private bool Fits(Template t) { return !t.OnePort || ports.Count == 1; }

        private void Choose(Template t)
        {
            Template = t;
            Values.Clear();
            if (t != null) foreach (KeyValuePair<string, string> kv in t.Defaults) Values[kv.Key] = kv.Value.Trim();
            pane.Load(t, Values);
            string text = t == null ? L.T("noTemplatesText") : t.Description.Length > 0 ? t.Description : L.F("linesCount", t.Lines.Count);
            bool ok = t != null;
            if (t != null && !Fits(t)) { text = L.T("onePortOnly"); ok = false; }
            else if (t != null)
            {
                string missing = t.MissingValue(Values);
                if (missing != null && !t.Ask.Contains(missing)) { text = L.F("missingValueText", missing, t.Name); ok = false; }
            }
            info.Text = text;
            info.ForeColor = ok || t == null ? Theme.P.Muted : Theme.P.Danger;
            go.Enabled = ok;
            int rows = t == null ? 0 : t.AskedVariables.Count;
            pane.Height = Math.Min(4 * Ui.D(74), ValuesPane.Needed(rows));
            pane.Visible = rows > 0;
            Height = HeaderH + FooterH + (rows > 0 ? pane.Bottom + Ui.D(8) : Ui.D(150));
        }

        private void Accept()
        {
            if (!go.Enabled || Template == null || !pane.Read(Values)) return;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            pane.FocusFirst();
        }
    }

    internal sealed class BackupForm : DialogForm
    {
        public string Choice;

        public BackupForm(Host h) : base(L.F("backupOf", h.Name), "backup", 620, 410)
        {
            AddLabel(Body, L.T("backupText"), Ui.D(24), Ui.D(20), Ui.D(572), false);
            int y = Ui.D(78);
            int w = (Ui.D(572) - Ui.D(16)) / 2;
            Add("ports", "settings_ethernet", L.T("backupPorts"), L.T("backupPortsText"), new Rectangle(Ui.D(24), y, w, Ui.D(176)), true);
            Add("full", "description", L.T("backupFull"), L.T("backupFullText"), new Rectangle(Ui.D(24) + w + Ui.D(16), y, w, Ui.D(176)), false);
            AddButton(L.T("cancel"), null, BtnKind.Ghost, DialogResult.Cancel);
        }

        private void Add(string key, string icon, string title, string text, Rectangle r, bool primary)
        {
            OptionCard c = new OptionCard(icon, title, text, primary);
            c.Bounds = r;
            c.Click += delegate { Choice = key; DialogResult = DialogResult.OK; Close(); };
            Body.Controls.Add(c);
        }
    }

    internal sealed class ImportForm : DialogForm
    {
        private readonly Host host;
        private readonly ConfigFile file;
        private readonly ConfigDiff diff;
        private readonly Faceplate plate;
        private readonly Check vlans;
        private readonly Btn go;

        public ImportForm(Host host, ConfigFile file, ConfigDiff diff, List<PortStatus> status)
            : base(L.F("importOn", host.Name), "download", 760, 620)
        {
            this.host = host;
            this.file = file;
            this.diff = diff;
            Palette p = Theme.P;
            int x = Ui.D(24), w = Ui.D(712), y = Ui.D(18);
            if (file.Host.Length > 0)
                y = AddLabel(Body, L.F("importFrom", file.Host, file.Date), x, y, w, false).Bottom + Ui.D(10);
            if (diff.Missing.Count > 0)
            {
                bool none = diff.Same.Count == 0 && diff.Changed.Count == 0;
                Label miss = AddLabel(Body, none ? L.T("importNoMatch") : L.F("importMissing", diff.Missing.Count, Short(diff.Missing)), x, y, w, false);
                miss.ForeColor = p.Danger;
                miss.Name = "missing";
                y = miss.Bottom + Ui.D(10);
            }
            if (diff.Same.Count > 0)
                y = AddLabel(Body, L.F("importSame", diff.Same.Count), x, y, w, false).Bottom + Ui.D(10);

            Dictionary<string, PortStatus> now = new Dictionary<string, PortStatus>(StringComparer.OrdinalIgnoreCase);
            foreach (PortStatus s in status) now[s.Port] = s;
            List<string> uplinks = diff.Changed.FindAll(delegate(string n)
            {
                PortStatus s;
                return now.TryGetValue(n, out s) && s.Status == "connected" && (s.Vlan == "trunk" || s.Vlan == "routed" || n.StartsWith("Po"));
            });

            plate = new Faceplate();
            plate.ShowStatus = true;
            plate.Status = now;
            plate.SetPorts(diff.Changed.ConvertAll(delegate(string n) { return new PortInfo(n, ""); }));
            plate.SetSelection(diff.Changed.FindAll(delegate(string n) { return !uplinks.Contains(n); }));
            plate.SelectionChanged += delegate { Update2(); };
            vlans = new Check(diff.Vlans.Count == 0 ? L.T("importVlansSame") : L.F("importVlans", diff.Vlans.Count), diff.Vlans.Count > 0);
            vlans.Changed += delegate { Update2(); };

            int bottom = Ui.D(620) - HeaderH - FooterH - Ui.D(16);
            if (diff.Vlans.Count > 0)
            {
                List<string> ids = new List<string>();
                foreach (int v in diff.Vlans.Keys) ids.Add(v.ToString());
                vlans.Location = new Point(x, bottom - vlans.Height);
                Tips.Set(vlans, string.Join(", ", ids.ToArray()));
                Body.Controls.Add(vlans);
                bottom = vlans.Top - Ui.D(12);
            }
            if (diff.Changed.Count > 0)
            {
                Label pickText = AddLabel(Body, L.T("importPick"), x, y, w, true);
                y = pickText.Bottom + Ui.D(8);
                if (uplinks.Count > 0)
                {
                    Label warn = AddLabel(Body, L.F("importUplinks", Short(uplinks)), x, y, w, false);
                    warn.ForeColor = p.Warning;
                    y = warn.Bottom + Ui.D(10);
                }
                ScrollPanel scroll = new ScrollPanel();
                scroll.BackColor = p.Surface;
                scroll.Bounds = new Rectangle(x, y, w, Math.Max(Ui.D(90), bottom - y));
                scroll.Content.Controls.Add(plate);
                Body.Controls.Add(scroll);
                int need = plate.Layout2(w - Ui.D(14));
                plate.Bounds = new Rectangle(0, 0, w - Ui.D(14), need);
                scroll.SetContentHeight(need);
                int spare = scroll.Height - Math.Max(need, Ui.D(90));
                if (spare > 0)
                {
                    scroll.Height -= spare;
                    if (diff.Vlans.Count > 0) vlans.Top -= spare;
                    Height -= spare;
                }
            }
            else if (diff.Vlans.Count == 0 && diff.Same.Count > 0)
                AddLabel(Body, L.T("importNothingNew"), x, y, w, true);

            Btn cmds = AddButton(L.T("showCommands"), "code", BtnKind.Ghost, delegate { ShowCommands(); });
            cmds.Name = "commands";
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            go = AddButton(L.T("importGo"), "download", BtnKind.Primary, DialogResult.OK);
            Update2();
        }

        private static string Short(List<string> ports)
        {
            string s = Ports.Compact(ports);
            return s.Length > 150 ? s.Substring(0, 147) + "..." : s;
        }

        public DeployPlan Plan()
        {
            DeployPlan p = file.Plan(host, plate.SelectedSorted(), vlans.Checked ? diff.Vlans : new SortedDictionary<int, string>());
            p.WriteMemory = Store.Settings.WriteMemory;
            return p;
        }

        private void Update2()
        {
            int n = plate.Selected.Count;
            go.SetText(n == 0 ? L.T("importGo") : n == 1 ? L.T("importOne") : L.F("importMany", n));
            go.Enabled = n > 0 || (vlans.Checked && diff.Vlans.Count > 0);
            foreach (Btn b in Buttons) if (b.Name == "commands") b.Enabled = go.Enabled;
            PerformLayout();
        }

        private void ShowCommands()
        {
            using (CommandsForm f = new CommandsForm(string.Join("\n", Plan().Script().ToArray()))) f.ShowDialog(this);
        }
    }
}

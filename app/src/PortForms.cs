using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class ValuesPane : ScrollPanel
    {
        private readonly List<KeyValuePair<string, Control>> fields = new List<KeyValuePair<string, Control>>();
        private readonly List<Label> labels = new List<Label>();
        private Template template;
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
            foreach (KeyValuePair<string, Control> kv in fields) { Content.Controls.Remove(kv.Value); kv.Value.Dispose(); }
            labels.Clear();
            fields.Clear();
            template = t;
            if (t != null)
            {
                foreach (string v in t.AskedVariables)
                {
                    string text;
                    if (!values.TryGetValue(v, out text)) text = "";
                    VarSpec spec = t.Spec(v);
                    Label l = Ui.Label(Caption(v, spec), Fonts.Strong(13f * Ui.Sc), Theme.P.Text);
                    Control c;
                    if (spec.Kind == "list")
                    {
                        Dropdown d = new Dropdown();
                        foreach (string n in spec.Names) d.Items.Add(new DropItem(n, n));
                        d.SelectValue(spec.Format(text));
                        d.Placeholder = spec.Hint;
                        if (d.SelectedIndex < 0 && d.Items.Count > 0 && spec.Hint.Length == 0) d.SelectedIndex = 0;
                        c = d;
                    }
                    else
                    {
                        TextField f = new TextField(text, spec.Hint.Length > 0 ? spec.Hint : null, spec.Kind == "number" ? "numbers" : null, false, true);
                        f.Submit += delegate { EventHandler h = Submit; if (h != null) h(this, EventArgs.Empty); };
                        c = f;
                    }
                    Content.Controls.Add(l);
                    Content.Controls.Add(c);
                    labels.Add(l);
                    fields.Add(new KeyValuePair<string, Control>(v, c));
                }
            }
            Lay();
        }

        private static string Caption(string v, VarSpec spec)
        {
            string range = spec.Kind == "number" ? spec.Range : "";
            return range.Length > 0 ? L.Pretty(v) + "   " + range : L.Pretty(v);
        }

        private void Lay()
        {
            int need = Needed(fields.Count);
            int w = Width - (need > Height ? Ui.D(16) : 0);
            for (int i = 0; i < fields.Count; i++)
            {
                labels[i].AutoSize = false;
                labels[i].AutoEllipsis = true;
                labels[i].Bounds = new Rectangle(0, i * Ui.D(74), w, Ui.D(22));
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
            Control bad = null;
            for (int i = 0; i < fields.Count; i++)
            {
                KeyValuePair<string, Control> kv = fields[i];
                VarSpec spec = template.Spec(kv.Key);
                Dropdown d = kv.Value as Dropdown;
                TextField f = kv.Value as TextField;
                string v = d != null ? (d.Value as string ?? "") : f.Text.Trim();
                string problem = v.Length == 0 ? L.T("valueNeeded") : spec.Check(v);
                labels[i].Text = problem == null ? Caption(kv.Key, spec) : L.Pretty(kv.Key) + "   " + problem;
                labels[i].ForeColor = problem == null ? Theme.P.Text : Theme.P.Danger;
                if (f != null) { f.Error = problem != null; f.Invalidate(); }
                if (problem != null && bad == null) bad = kv.Value;
                into[kv.Key] = v;
            }
            if (bad is TextField) ((TextField)bad).Box.Focus();
            else if (bad != null) bad.Focus();
            return bad == null;
        }

        public void FocusFirst()
        {
            if (fields.Count == 0) return;
            TextField f = fields[0].Value as TextField;
            if (f == null) { fields[0].Value.Focus(); return; }
            f.Box.Focus();
            f.Box.SelectAll();
        }
    }

    internal sealed class VarForm : DialogForm
    {
        private readonly Segmented kind, digits;
        private readonly CodeBox choices;
        private readonly TextField min, max, hint;
        private readonly Label choicesHint, minLabel, maxLabel, digitsLabel, digitsHint, problem;
        public VarSpec Spec;

        public VarForm(string name, VarSpec s) : base(L.F("varTitle", L.Pretty(name)), "tune", 520, 460)
        {
            int x = Ui.D(24), w = Ui.D(472);
            AddLabel(Body, L.T("varKind"), x, Ui.D(18), w, true);
            kind = new Segmented(new[] { L.T("kindText"), L.T("kindList"), L.T("kindNumber") }, new[] { "edit", "list", "numbers" }, s.Kind == "list" ? 1 : s.Kind == "number" ? 2 : 0);
            kind.Location = new Point(x, Ui.D(44));
            kind.Changed += delegate { ShowKind(); };
            Body.Controls.Add(kind);
            AddLabel(Body, L.T("varHint"), x, Ui.D(96), w, true);
            hint = new TextField(s.Hint, L.T("phVarHint"), null, false, false);
            hint.Bounds = new Rectangle(x, Ui.D(122), w, Ui.D(40));
            Body.Controls.Add(hint);
            int y = Ui.D(182);
            choicesHint = AddLabel(Body, L.F("varChoices", name), x, y, w, false);
            choices = new CodeBox(string.Join("\n", s.Choices.ToArray()), false);
            choices.Highlight = false;
            choices.Bounds = new Rectangle(x, choicesHint.Bottom + Ui.D(8), w, Ui.D(150));
            Body.Controls.Add(choices);
            minLabel = AddLabel(Body, L.T("varMin"), x, y, Ui.D(140), true);
            min = new TextField(s.Min.HasValue ? s.Min.Value.ToString() : "", L.T("phNone"), null, false, true);
            min.Bounds = new Rectangle(x, y + Ui.D(26), Ui.D(140), Ui.D(40));
            Body.Controls.Add(min);
            maxLabel = AddLabel(Body, L.T("varMax"), x + Ui.D(156), y, Ui.D(140), true);
            max = new TextField(s.Max.HasValue ? s.Max.Value.ToString() : "", L.T("phNone"), null, false, true);
            max.Bounds = new Rectangle(x + Ui.D(156), y + Ui.D(26), Ui.D(140), Ui.D(40));
            Body.Controls.Add(max);
            digitsLabel = AddLabel(Body, L.T("varDigits"), x, y + Ui.D(86), w, true);
            digits = new Segmented(new[] { L.T("digitsAny"), "2", "3", "4" }, Math.Max(0, Math.Min(3, s.Digits - 1)));
            digits.Location = new Point(x, y + Ui.D(112));
            Body.Controls.Add(digits);
            digitsHint = AddLabel(Body, L.T("varDigitsHint"), x, digits.Bottom + Ui.D(8), w, false);
            problem = AddLabel(Body, "", x, choices.Bottom + Ui.D(10), w, false);
            problem.ForeColor = Theme.P.Danger;
            Height = HeaderH + FooterH + problem.Bottom + Ui.D(14);
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            AddButton(L.T("save"), "check", BtnKind.Primary, delegate { Accept(); });
            ShowKind();
        }

        private void ShowKind()
        {
            bool list = kind.SelectedIndex == 1, number = kind.SelectedIndex == 2;
            choicesHint.Visible = choices.Visible = list;
            foreach (Control c in new Control[] { minLabel, min, maxLabel, max, digitsLabel, digits, digitsHint }) c.Visible = number;
            problem.Text = "";
            Height = HeaderH + FooterH + (list || number ? problem.Bottom + Ui.D(14) : hint.Bottom + Ui.D(24));
        }

        private bool Whole(TextField f, out int? value)
        {
            value = null;
            string t = f.Text.Trim();
            if (t.Length == 0) return true;
            int n;
            if (!int.TryParse(t, out n)) { f.Error = true; f.Invalidate(); return false; }
            value = n;
            return true;
        }

        private void Accept()
        {
            VarSpec s = new VarSpec();
            s.Hint = hint.Text.Trim();
            s.Kind = kind.SelectedIndex == 1 ? "list" : kind.SelectedIndex == 2 ? "number" : "text";
            if (s.Kind == "list")
            {
                foreach (string l in choices.Text.Replace("\r", "").Split('\n'))
                    if (VarSpec.NameOf(l).Length > 0 && !s.Names.Contains(VarSpec.NameOf(l))) s.Choices.Add(l.Trim());
                if (s.Choices.Count == 0) { problem.Text = L.T("varNoChoices"); return; }
            }
            if (s.Kind == "number")
            {
                int? a, b;
                if (!Whole(min, out a) || !Whole(max, out b)) { problem.Text = L.T("numberNeeded"); return; }
                if (a.HasValue && b.HasValue && a.Value > b.Value) { problem.Text = L.T("varBadRange"); return; }
                s.Min = a;
                s.Max = b;
                s.Digits = digits.SelectedIndex == 0 ? 0 : digits.SelectedIndex + 1;
            }
            Spec = s;
            DialogResult = DialogResult.OK;
            Close();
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
        private readonly Btn go, cmds;
        private readonly Host host;
        public Template Template;
        public readonly Dictionary<string, string> Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public QuickDeployForm(Host host, List<string> ports)
            : base(ports.Count == 1 ? L.F("deployOn", ports[0]) : L.F("deployTo", ports.Count), "rocket_launch", 520, 520)
        {
            this.ports = ports;
            this.host = host;
            int x = Ui.D(24), w = Ui.D(472);
            Label l = Ui.Label(L.T("fieldTemplate"), Fonts.Strong(13f * Ui.Sc), Theme.P.Text);
            l.Location = new Point(x, Ui.D(20));
            Body.Controls.Add(l);
            pick = new Dropdown();
            pick.Placeholder = L.T("pickTemplate");
            pick.Bounds = new Rectangle(x, Ui.D(44), w, Ui.D(40));
            List<Template> all = Store.Templates.FindAll(delegate(Template any) { return !any.ForSwitch; });
            all.Sort(delegate(Template a, Template b)
            {
                int wrong = (a.WrongFor(host) != null).CompareTo(b.WrongFor(host) != null);
                return wrong != 0 ? wrong : string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            });
            foreach (Template t in all)
                pick.Items.Add(new DropItem(t.Name, t.Id) { Sub = t.TargetLabel.Length > 0 ? t.TargetLabel : null, Dot = Theme.Accents[Math.Max(0, Math.Min(Theme.Accents.Length - 1, t.Color))] });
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
            cmds = AddButton(L.T("showCommands"), "code", BtnKind.Ghost, delegate { ShowCommands(); });
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            go = AddButton(L.T("deploy"), "rocket_launch", BtnKind.Primary, delegate { Accept(); });
            Template first = all.Find(delegate(Template t) { return Fits(t); }) ?? (all.Count > 0 ? all[0] : null);
            pick.SelectValue(first == null ? null : first.Id);
            Choose(first);
        }

        private bool Ready() { return go.Enabled && Template != null && pane.Read(Values); }

        private void ShowCommands()
        {
            if (!Ready()) return;
            using (CommandsForm f = new CommandsForm(string.Join("\n", MainForm.Instance.Deploy.Preview(host, ports, Template, Values).Script().ToArray()))) f.ShowDialog(this);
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
            string made = ok ? t.WrongFor(host) : null;
            if (made != null) info.Text = made;
            info.ForeColor = made == null && (ok || t == null) ? Theme.P.Muted : Theme.P.Danger;
            go.Enabled = cmds.Enabled = ok;
            int rows = t == null ? 0 : t.AskedVariables.Count;
            pane.Height = Math.Min(4 * Ui.D(74), ValuesPane.Needed(rows));
            pane.Visible = rows > 0;
            Height = HeaderH + FooterH + (rows > 0 ? pane.Bottom + Ui.D(8) : Ui.D(150));
        }

        private void Accept()
        {
            if (!Ready()) return;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            pane.FocusFirst();
        }
    }

    internal sealed class MadeForForm : DialogForm
    {
        private readonly Dropdown make, model;
        public string Model { get { return model.Value as string ?? ""; } }

        public MadeForForm(string chosen, string brand) : base(L.T("madeModelTitle"), "router", 460, 300)
        {
            int x = Ui.D(24), w = Ui.D(412);
            AddLabel(Body, L.T("fieldBrand"), x, Ui.D(16), w, true);
            make = new Dropdown();
            make.Bounds = new Rectangle(x, Ui.D(40), w, Ui.D(40));
            foreach (Brand b in Brand.All) make.Items.Add(new DropItem(b.Name, b.Id) { Icon = "router" });
            make.Changed += delegate { Fill(null); };
            Body.Controls.Add(make);
            AddLabel(Body, L.T("fieldModel"), x, Ui.D(92), w, true);
            model = new Dropdown();
            model.Bounds = new Rectangle(x, Ui.D(116), w, Ui.D(40));
            Body.Controls.Add(model);
            SwitchModel m = Catalog.Find(chosen);
            make.SelectValue((m != null ? m.Brand : Brand.Get(brand)).Id);
            Fill(chosen);
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            AddButton(L.T("choose"), null, BtnKind.Primary, DialogResult.OK);
        }

        private void Fill(string id)
        {
            model.Items.Clear();
            foreach (SwitchModel m in Catalog.Families(Brand.Get(make.Value as string))) model.Items.Add(new DropItem(m.Family, m.Id) { Sub = m.Software });
            model.SelectValue(id);
            if (model.SelectedIndex < 0) model.SelectedIndex = 0;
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

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class TemplatesPage : Pane, IPage
    {
        private readonly MainForm main;
        private readonly Pane side;
        private readonly TextField search;
        private readonly ItemList list;
        private readonly Btn addBtn;
        private readonly Pane area;
        private Template editing;
        private Template original;
        private bool dirty;
        private bool loading;
        private Card editor, varsCard, previewCard;
        private TextField name, description;
        private Btn exportBtn, listMenuBtn;
        private CodeBox body, preview;
        private Toggle reset;
        private Segmented method, portCount, scope;
        private int wantedMethod;
        private ScrollPanel varScroll;
        private readonly Dictionary<string, VarSpec> specs = new Dictionary<string, VarSpec>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Toggle> askToggles = new Dictionary<string, Toggle>(StringComparer.OrdinalIgnoreCase);
        private ColorPicker colors;
        private Dropdown iconPick;
        private Btn saveBtn, deployBtn, dupBtn, delBtn;
        private Label dirtyLabel, bodyHint, varsEmpty;
        private readonly Dictionary<string, TextField> varFields = new Dictionary<string, TextField>(StringComparer.OrdinalIgnoreCase);
        private readonly Timer varTimer;
        private EmptyState empty;

        public static readonly string[] IconChoices = { "settings_ethernet", "wifi", "call", "computer", "print", "videocam", "lan", "hub", "router", "dns", "security", "block", "power_off", "sensors", "devices", "storage" };

        public TemplatesPage(MainForm main)
        {
            this.main = main;
            Palette p = Theme.P;
            BackColor = p.Bg;
            side = new Pane();
            Controls.Add(side);
            search = new TextField("", L.T("searchTemplates"), "search", false, false);
            search.Changed += delegate { Fill(); };
            side.Controls.Add(search);
            listMenuBtn = new Btn(null, "more_vert", BtnKind.Ghost, null);
            listMenuBtn.Tip = L.T("importExport");
            listMenuBtn.Click += delegate { ListMenu(); };
            side.Controls.Add(listMenuBtn);
            list = new ItemList();
            list.HeightOf = delegate { return D(62); };
            list.PaintItem = PaintTemplate;
            list.EmptyTitle = L.T("noTemplatesTitle");
            list.EmptyText = L.T("noTemplatesText");
            list.SelectionChanged += delegate
            {
                Template t = list.SelectedItem as Template;
                if (t == null || (editing != null && t.Id == editing.Id)) return;
                if (!ConfirmLeave()) { list.SelectItem(FindInList(editing)); return; }
                Open(t);
            };
            list.ContextRequested += delegate(object o, Point pt) { TemplateMenu((Template)o, pt); };
            side.Controls.Add(list);
            addBtn = new Btn(L.T("newTemplate"), "add", BtnKind.Secondary, delegate { NewTemplate(); });
            side.Controls.Add(addBtn);
            area = new Pane();
            Controls.Add(area);
            varTimer = new Timer();
            varTimer.Interval = 300;
            varTimer.Tick += delegate { varTimer.Stop(); BuildVars(); ShowMethod(); UpdatePreview(); };
            Store.TemplatesChanged += OnTemplatesChanged;
            BuildEditor();
            Fill();
            if (Store.Templates.Count > 0) Open(SortedTemplates()[0]);
            else ShowEmpty();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Store.TemplatesChanged -= OnTemplatesChanged;
                varTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        private int D(float v) { return Ui.D(v); }

        public string SelectedId { get { return editing == null ? null : editing.Id; } }

        public void Select(string id)
        {
            Template t = Store.FindTemplate(id);
            if (t != null) Open(t);
        }

        public void Shown() { }

        public bool Dirty { get { return dirty; } }

        private void OnTemplatesChanged()
        {
            if (IsDisposed) return;
            Fill();
        }

        private object FindInList(Template t)
        {
            if (t == null) return null;
            foreach (object o in list.Items) if (((Template)o).Id == t.Id) return o;
            return null;
        }

        private List<Template> SortedTemplates()
        {
            List<Template> l = new List<Template>(Store.Templates);
            l.Sort(delegate(Template a, Template b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            return l;
        }

        private void Fill()
        {
            string q = search.Text.Trim();
            List<object> items = new List<object>();
            foreach (Template t in SortedTemplates())
                if (q.Length == 0 || t.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0 || t.Description.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0 || t.Body.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                    items.Add(t);
            list.EmptyTitle = q.Length > 0 ? L.T("noMatch") : L.T("noTemplatesTitle");
            list.EmptyText = q.Length > 0 ? null : L.T("noTemplatesText");
            list.SetItems(items, null);
            if (editing != null) list.SelectItem(FindInList(editing));
        }

        private void PaintTemplate(Graphics g, Rectangle r, object item, bool sel, bool hover)
        {
            Palette p = Theme.P;
            Template t = (Template)item;
            bool isEditing = editing != null && editing.Id == t.Id;
            ItemList.Row(g, r, sel, hover);
            Color accent = Theme.Accents[Math.Max(0, Math.Min(Theme.Accents.Length - 1, t.Color))];
            RectangleF ib = new RectangleF(r.X + D(16), r.Y + (r.Height - D(36)) / 2f, D(36), D(36));
            Ui.FillRound(g, ib, 10 * Ui.Sc, Theme.Mix(accent, p.Surface, p.Dark ? 0.7f : 0.82f));
            Icons.Draw(g, t.Icon, ib, accent, 20 * Ui.Sc, false);
            int tx = (int)ib.Right + D(12);
            string nm = isEditing && dirty ? (name.Text.Trim().Length > 0 ? name.Text.Trim() : t.Name) : t.Name;
            Ui.Text(g, nm, Fonts.Strong(14f * Ui.Sc), new Rectangle(tx, r.Y + D(10), r.Right - tx - D(t.ForSwitch ? 84 : 30), D(22)), p.Text, Ui.Left);
            if (t.ForSwitch) Ui.Text(g, L.T("scopeSwitch"), Fonts.Body(12f * Ui.Sc), new Rectangle(r.Right - D(80), r.Y + D(10), D(50), D(22)), p.Muted, Ui.Left);
            if (isEditing && dirty)
                using (SolidBrush br = new SolidBrush(p.Orange)) g.FillEllipse(br, r.Right - D(26), r.Y + D(17), D(8), D(8));
            int lines = t.Lines.Count;
            List<string> vars = Cisco.Variables(t.Body);
            string sub = t.Description.Length > 0 ? t.Description : L.F("linesCount", lines), target = t.TargetLabel;
            if (target.Length > 0) sub = target + ", " + sub;
            Ui.Text(g, sub, Fonts.Body(12.5f * Ui.Sc), new Rectangle(tx, r.Y + D(32), r.Right - tx - D(14), D(20)), p.Muted, Ui.Left);
        }

        private void BuildEditor()
        {
            Palette p = Theme.P;
            editor = new Card();
            area.Controls.Add(editor);
            name = new TextField("", L.T("phTemplateName"), null, false, false);
            name.Box.Font = Fonts.Head(17f * Ui.Sc);
            name.Changed += delegate { Changed(); list.Invalidate(); };
            editor.Controls.Add(name);
            iconPick = new Dropdown();
            foreach (string ic in IconChoices) iconPick.Items.Add(new DropItem(L.IconName(ic), ic) { Icon = ic, Short = "" });
            iconPick.Changed += delegate { Changed(); };
            editor.Controls.Add(iconPick);
            colors = new ColorPicker();
            colors.Changed += delegate { Changed(); };
            editor.Controls.Add(colors);
            made = new Dropdown();
            made.Changed += delegate { MadeChanged(); };
            Tips.Set(made, L.T("madeForTip"));
            editor.Controls.Add(made);
            description = new TextField("", L.T("phTemplateDesc"), "description", false, false);
            description.Changed += delegate { Changed(); };
            editor.Controls.Add(description);
            Label cmd = Ui.Label(L.T("commandsTitle"), Fonts.Head(14.5f * Ui.Sc), p.Text);
            cmd.Name = "cmdTitle";
            editor.Controls.Add(cmd);
            scope = new Segmented(new[] { L.T("scopePorts"), L.T("scopeSwitch") }, 0);
            scope.Changed += delegate { Changed(); ShowScope(); UpdatePreview(); };
            Tips.Set(scope, L.T("scopeTip"));
            editor.Controls.Add(scope);
            bodyHint = Ui.Label(L.T("commandsHint"), Fonts.Body(12.5f * Ui.Sc), p.Muted);
            editor.Controls.Add(bodyHint);
            body = new CodeBox("", false);
            body.Changed += delegate { Changed(); varTimer.Stop(); varTimer.Start(); };
            editor.Controls.Add(body);
            reset = new Toggle(false);
            reset.Changed += delegate { Changed(); UpdatePreview(); };
            editor.Controls.Add(reset);
            Label rl = Ui.Label(L.T("resetFirst"), Fonts.Body(13.5f * Ui.Sc), p.Text);
            rl.Name = "resetLabel";
            editor.Controls.Add(rl);
            Tips.Set(rl, L.T("resetFirstTip"));
            method = new Segmented(new[] { L.T("methodBoth"), L.T("modeRange"), L.T("modeSingle") }, 0);
            method.Changed += delegate { wantedMethod = method.SelectedIndex; Changed(); UpdatePreview(); };
            Tips.Set(method, L.T("methodTip"));
            editor.Controls.Add(method);
            Label ml = Ui.Label(L.T("modeTitle"), Fonts.Body(13.5f * Ui.Sc), p.Text);
            ml.Name = "methodLabel";
            editor.Controls.Add(ml);
            portCount = new Segmented(new[] { L.T("portsSeveral"), L.T("portsOne") }, 0);
            portCount.Changed += delegate { Changed(); ShowMethod(); UpdatePreview(); };
            Tips.Set(portCount, L.T("portsAllowedTip"));
            editor.Controls.Add(portCount);
            Label pl = Ui.Label(L.T("portsAllowed"), Fonts.Body(13.5f * Ui.Sc), p.Text);
            pl.Name = "portsLabel";
            editor.Controls.Add(pl);
            dirtyLabel = Ui.Label(L.T("unsaved"), Fonts.Body(12.5f * Ui.Sc), p.Orange);
            dirtyLabel.Visible = false;
            editor.Controls.Add(dirtyLabel);
            saveBtn = new Btn(L.T("save"), "save", BtnKind.Primary, delegate { Save(); });
            deployBtn = new Btn(L.T("deploy"), "rocket_launch", BtnKind.Secondary, delegate
            {
                if (dirty && !Save()) return;
                main.Deploy.Prepare(null, null, editing.Id);
                main.SelectTab(1);
            });
            dupBtn = new Btn(null, "content_copy", BtnKind.Ghost, delegate { Duplicate(editing); });
            dupBtn.Tip = L.T("duplicate");
            delBtn = new Btn(null, "delete", BtnKind.Ghost, delegate { Delete(editing); });
            delBtn.Tip = L.T("delete");
            editor.Controls.Add(saveBtn);
            editor.Controls.Add(deployBtn);
            editor.Controls.Add(dupBtn);
            exportBtn = new Btn(null, "upload", BtnKind.Ghost, delegate
            {
                if (editing == null) return;
                if (dirty && !Save()) return;
                Template t = Store.FindTemplate(editing.Id);
                if (t != null) Transfer.ExportTemplates(main, new List<Template> { t }, t.Name);
            });
            exportBtn.Tip = L.T("exportThis");
            editor.Controls.Add(exportBtn);
            editor.Controls.Add(delBtn);

            varsCard = new Card();
            varsCard.Title = L.T("variablesTitle");
            varsCard.Icon = "data_object";
            area.Controls.Add(varsCard);
            varsEmpty = Ui.Label(L.T("variablesNone"), Fonts.Body(13f * Ui.Sc), p.Muted);
            varsCard.Controls.Add(varsEmpty);
            varScroll = new ScrollPanel();
            varScroll.BackColor = p.Surface;
            varsCard.Controls.Add(varScroll);

            previewCard = new Card();
            previewCard.Title = L.T("previewTitle");
            previewCard.Icon = "code";
            area.Controls.Add(previewCard);
            preview = new CodeBox("", true);
            previewCard.Controls.Add(preview);

            ctrlKeys = true;
        }

        private bool ctrlKeys;
        private Dropdown made;
        private string madeModel = "", madeBefore = "";

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (ctrlKeys && keyData == (Keys.Control | Keys.S) && editing != null) { Save(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Lay();
        }

        private void Lay()
        {
            if (side == null) return;
            int sw = D(300), pad = D(18);
            side.Bounds = new Rectangle(0, 0, sw, Height);
            listMenuBtn.Location = new Point(sw - D(8) - listMenuBtn.Width, pad + (D(40) - listMenuBtn.Height) / 2);
            search.Bounds = new Rectangle(pad, pad, listMenuBtn.Left - pad - D(6), D(40));
            addBtn.Width = sw - pad - D(8);
            addBtn.Location = new Point(pad, Height - pad - addBtn.Height);
            list.Bounds = new Rectangle(pad - D(6), search.Bottom + D(12), sw - pad + D(4) - D(8), addBtn.Top - search.Bottom - D(24));
            area.Bounds = new Rectangle(sw, pad, Width - sw - pad, Height - 2 * pad);
            if (empty != null) { empty.Bounds = new Rectangle(0, 0, area.Width, area.Height); return; }
            int colW = Math.Max(D(270), Math.Min(D(380), area.Width / 3));
            int ew = area.Width - colW - D(16);
            editor.Bounds = new Rectangle(0, 0, ew, area.Height);
            int x = D(22), w = ew - D(44);
            int iconW = D(76);
            name.Bounds = new Rectangle(x, D(22), w, D(44));
            int ry = name.Bottom + D(12);
            description.Bounds = new Rectangle(x, ry, w, D(40));
            ry = description.Bottom + D(12);
            iconPick.Bounds = new Rectangle(x, ry, iconW, D(40));
            colors.Location = new Point(iconPick.Right + D(14), ry - D(4));
            made.Bounds = new Rectangle(colors.Right + D(14), ry, x + w - colors.Right - D(14), D(40));
            Control ct = editor.Controls["cmdTitle"];
            scope.Location = new Point(x + w - scope.Width, iconPick.Bottom + D(12));
            ct.Location = new Point(x, scope.Top + (scope.Height - ct.Height) / 2);
            bodyHint.Location = new Point(x, scope.Bottom + D(4));
            bodyHint.MaximumSize = new Size(w, 0);
            int footer = D(70);
            int by = bodyHint.Bottom + D(12);
            int resetRow = scope.SelectedIndex == 1 ? D(12) : D(128);
            body.Bounds = new Rectangle(x, by, w, Math.Max(D(90), editor.Height - by - footer - resetRow));
            reset.Location = new Point(x, body.Bottom + D(12));
            Control rl = editor.Controls["resetLabel"];
            rl.Location = new Point(reset.Right + D(10), reset.Top + (reset.Height - rl.Height) / 2);
            int oy = reset.Bottom + D(10);
            Control ml = editor.Controls["methodLabel"], pl = editor.Controls["portsLabel"];
            portCount.Location = new Point(x + w - portCount.Width, oy);
            pl.Location = new Point(x, oy + (portCount.Height - pl.Height) / 2);
            oy = portCount.Bottom + D(6);
            method.Location = new Point(x + w - method.Width, oy);
            ml.Location = new Point(x, oy + (method.Height - ml.Height) / 2);
            int fy = editor.Height - D(20) - saveBtn.Height;
            saveBtn.Location = new Point(x + w - saveBtn.Width, fy);
            deployBtn.Location = new Point(saveBtn.Left - D(8) - deployBtn.Width, fy);
            dirtyLabel.Location = new Point(deployBtn.Left - D(14) - dirtyLabel.Width, fy + (saveBtn.Height - dirtyLabel.Height) / 2);
            delBtn.Location = new Point(x - D(6), fy);
            dupBtn.Location = new Point(delBtn.Right + D(4), fy);
            exportBtn.Location = new Point(dupBtn.Right + D(4), fy);

            int cx = ew + D(16);
            int varsH = Math.Max(D(150), Math.Min(D(64) + varFields.Count * D(72) + D(6), area.Height / 2));
            if (varFields.Count == 0) varsH = D(118);
            varsCard.Bounds = new Rectangle(cx, 0, colW, varsH);
            varsEmpty.Location = new Point(D(20), varsCard.HeaderHeight);
            varsEmpty.MaximumSize = new Size(colW - D(40), 0);
            varScroll.Visible = varFields.Count > 0;
            varScroll.Bounds = new Rectangle(D(20), varsCard.HeaderHeight, colW - D(26), varsH - varsCard.HeaderHeight - D(10));
            int vneed = varFields.Count * D(72);
            int vw = colW - D(40);
            int vy = 0;
            foreach (KeyValuePair<string, TextField> kv in varFields)
            {
                Control lab = varScroll.Content.Controls["l_" + kv.Key], askLabel = varScroll.Content.Controls["a_" + kv.Key];
                Toggle ask = askToggles[kv.Key];
                askLabel.Location = new Point(vw - askLabel.Width, vy);
                ask.Location = new Point(vw - ask.Width, vy + D(27));
                lab.Bounds = new Rectangle(0, vy, Math.Max(D(40), askLabel.Left - D(8)), D(20));
                Control tune = varScroll.Content.Controls["t_" + kv.Key];
                tune.Location = new Point(ask.Left - D(8) - tune.Width, vy + D(22) + (D(38) - tune.Height) / 2);
                kv.Value.Bounds = new Rectangle(0, vy + D(22), tune.Left - D(4), D(38));
                vy += D(72);
            }
            varScroll.SetContentHeight(vneed);
            varScroll.Content.Width = colW - D(26);
            previewCard.Bounds = new Rectangle(cx, varsCard.Bottom + D(16), colW, area.Height - varsCard.Bottom - D(16));
            preview.Bounds = new Rectangle(D(16), previewCard.HeaderHeight, colW - D(32), previewCard.Height - previewCard.HeaderHeight - D(16));
            FitPreview();
        }

        private void ShowEmpty()
        {
            editing = null;
            original = null;
            editor.Visible = varsCard.Visible = previewCard.Visible = false;
            if (empty == null)
            {
                empty = new EmptyState(L.T("noTemplatesTitle"), L.T("noTemplatesBig"), L.T("newTemplate"), "add", delegate { NewTemplate(); });
                area.Controls.Add(empty);
            }
            Lay();
        }

        private void Open(Template t)
        {
            if (empty != null) { area.Controls.Remove(empty); empty.Dispose(); empty = null; }
            editor.Visible = varsCard.Visible = previewCard.Visible = true;
            loading = true;
            original = t;
            editing = t.Clone();
            name.Text = editing.Name;
            description.Text = editing.Description;
            body.Text = editing.Body;
            reset.Checked = editing.ResetFirst;
            wantedMethod = editing.Method == "range" ? 1 : editing.Method == "single" ? 2 : 0;
            portCount.SelectedIndex = editing.OnePort ? 1 : 0;
            specs.Clear();
            foreach (KeyValuePair<string, VarSpec> kv in editing.Specs) specs[kv.Key] = kv.Value.Clone();
            scope.SelectedIndex = editing.ForSwitch ? 1 : 0;
            ShowScope();
            colors.Selected = editing.Color;
            iconPick.SelectValue(editing.Icon);
            if (iconPick.SelectedIndex < 0) iconPick.SelectedIndex = 0;
            madeModel = editing.Model;
            madeBefore = editing.Model.Length > 0 ? "model:" + editing.Model : editing.Brand;
            FillMade();
            made.SelectValue(madeBefore);
            loading = false;
            SetDirty(false);
            DropVars();
            BuildVars();
            ShowMethod();
            UpdatePreview();
            list.SelectItem(FindInList(editing));
            Lay();
        }

        private void FillMade()
        {
            object now = made.Value;
            made.Items.Clear();
            Brand seen = Brand.FromCommands(new Template { Body = body.Text }.Lines);
            made.Items.Add(new DropItem(L.F("madeAuto", seen == null ? L.T("madeAny") : seen.Name), "") { Icon = "auto_awesome", Short = seen == null ? L.T("madeAnyShort") : seen.Name });
            made.Items.Add(new DropItem(L.T("madeAnyShort"), "any") { Icon = "router" });
            foreach (Brand b in Brand.All) made.Items.Add(new DropItem(b.Name, b.Id) { Icon = "router" });
            SwitchModel m = Catalog.Find(madeModel);
            if (m != null) made.Items.Add(new DropItem(m.Family, "model:" + m.Id) { Icon = "router" });
            made.Items.Add(new DropItem(L.T("madeModel"), "pick") { Icon = "tune" });
            made.SelectValue(now);
        }

        private void MadeChanged()
        {
            string v = made.Value as string ?? "";
            if (v == "pick")
            {
                using (MadeForForm f = new MadeForForm(madeModel, madeBefore))
                {
                    if (f.ShowDialog(main) == DialogResult.OK) madeModel = f.Model;
                    else { made.SelectValue(madeBefore); return; }
                }
                FillMade();
                v = "model:" + madeModel;
                made.SelectValue(v);
            }
            madeBefore = v;
            Brand now = v.StartsWith("model:") ? Catalog.Find(madeModel).Brand : v == "" || v == "any" ? null : Brand.Get(v);
            string typed = body.Text.Replace("\r\n", "\n").Trim();
            if (now != null && scope.SelectedIndex == 0 && typed != now.Starter && Array.Exists(Brand.All, delegate(Brand b) { return b.Starter == typed; }))
            {
                body.Text = now.Starter;
                BuildVars();
                ShowMethod();
            }
            Changed();
        }

        private void Changed()
        {
            if (loading || editing == null) return;
            SetDirty(true);
            UpdatePreview();
        }

        private void SetDirty(bool d)
        {
            dirty = d;
            dirtyLabel.Visible = d;
            saveBtn.Enabled = d;
            list.Invalidate();
        }

        private void ShowScope()
        {
            bool whole = scope.SelectedIndex == 1;
            foreach (Control c in new Control[] { reset, method, portCount, editor.Controls["resetLabel"], editor.Controls["methodLabel"], editor.Controls["portsLabel"] })
                c.Visible = !whole;
            editor.Controls["cmdTitle"].Text = L.T(whole ? "switchCommandsTitle" : "commandsTitle");
            ShowHint();
            Lay();
        }

        private void ShowHint()
        {
            Brand b = editing == null ? null : Current().Target;
            string text = L.T(scope.SelectedIndex == 1 ? "switchCommandsHint" : b != null && b.Flat ? "flatCommandsHint" : "commandsHint");
            if (bodyHint.Text == text) return;
            bodyHint.Text = text;
            Lay();
        }

        private void ShowMethod()
        {
            bool free = portCount.SelectedIndex == 0 && !Cisco.UsesPort(body.Text);
            method.Enabled = free;
            method.SelectedIndex = free ? wantedMethod : 2;
        }

        private void DropVars()
        {
            foreach (KeyValuePair<string, TextField> kv in varFields)
            {
                foreach (Control c in new Control[] { varScroll.Content.Controls["l_" + kv.Key], varScroll.Content.Controls["a_" + kv.Key], varScroll.Content.Controls["t_" + kv.Key], askToggles[kv.Key], kv.Value })
                {
                    varScroll.Content.Controls.Remove(c);
                    c.Dispose();
                }
            }
            varFields.Clear();
            askToggles.Clear();
        }

        private void BuildVars()
        {
            if (editing == null) return;
            List<string> vars = Cisco.Variables(body.Text);
            Dictionary<string, string> keep = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, TextField> kv in varFields) keep[kv.Key] = kv.Value.Text;
            HashSet<string> asked = new HashSet<string>(editing.Ask, StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, Toggle> kv in askToggles) if (kv.Value.Checked) asked.Add(kv.Key); else asked.Remove(kv.Key);
            bool same = vars.Count == varFields.Count;
            if (same) foreach (string v in vars) if (!varFields.ContainsKey(v)) same = false;
            if (!same)
            {
                DropVars();
                foreach (string v in vars)
                {
                    string def;
                    if (!keep.TryGetValue(v, out def) && !editing.Defaults.TryGetValue(v, out def)) def = "";
                    Label lab = Ui.Label(VarCaption(v), Fonts.Strong(12.5f * Ui.Sc), Theme.P.Text);
                    lab.Name = "l_" + v;
                    lab.AutoSize = false;
                    lab.AutoEllipsis = true;
                    varScroll.Content.Controls.Add(lab);
                    Label askLabel = Ui.Label(L.T("askLabel"), Fonts.Body(12.5f * Ui.Sc), Theme.P.Muted);
                    askLabel.Name = "a_" + v;
                    varScroll.Content.Controls.Add(askLabel);
                    Toggle ask = new Toggle(asked.Contains(v));
                    ask.Changed += delegate { Changed(); };
                    ask.Tip = L.T("askTip");
                    Tips.Set(askLabel, L.T("askTip"));
                    varScroll.Content.Controls.Add(ask);
                    string name = v;
                    Btn tune = new Btn(null, "tune", BtnKind.Ghost, delegate { EditVar(name); }).Small();
                    tune.Name = "t_" + v;
                    tune.Tip = L.T("varTypeTip");
                    varScroll.Content.Controls.Add(tune);
                    askToggles[v] = ask;
                    TextField f = new TextField(def, L.T("phDefault"), null, false, true);
                    f.Changed += delegate { Changed(); };
                    varScroll.Content.Controls.Add(f);
                    varFields[v] = f;
                }
            }
            varsEmpty.Visible = vars.Count == 0;
            if (Cisco.UsesPort(body.Text)) varsEmpty.Text = L.T("variablesPortOnly");
            else varsEmpty.Text = L.T("variablesNone");
            Lay();
        }

        private string VarCaption(string v)
        {
            VarSpec s;
            if (!specs.TryGetValue(v, out s) || s.Kind == "text") return L.Pretty(v);
            return L.Pretty(v) + "   " + L.T(s.Kind == "list" ? "kindList" : "kindNumber");
        }

        private void EditVar(string v)
        {
            VarSpec s;
            if (!specs.TryGetValue(v, out s)) s = new VarSpec();
            using (VarForm f = new VarForm(v, s))
            {
                if (f.ShowDialog(main) != DialogResult.OK) return;
                specs[v] = f.Spec;
            }
            TextField field = varFields[v];
            if (f2(v) && specs[v].Check(field.Text) != null) field.Text = specs[v].Names[0];
            varScroll.Content.Controls["l_" + v].Text = VarCaption(v);
            Changed();
        }

        private bool f2(string v) { return specs[v].Kind == "list"; }

        private Dictionary<string, string> Values()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, TextField> kv in varFields) d[kv.Key] = kv.Value.Text;
            return d;
        }

        private void UpdatePreview()
        {
            if (editing == null || preview == null) return;
            Template t = Current();
            if (madeBody != t.Body) { madeBody = t.Body; FillMade(); }
            Brand b = t.Target ?? Brand.Cisco;
            ShowHint();
            List<string> lines = new List<string>();
            if (t.ForSwitch)
            {
                foreach (string l in t.Lines) lines.Add(Cisco.Render(l, t.Resolve(Values()), ""));
                preview.Text = string.Join("\n", lines.ToArray());
                FitPreview();
                return;
            }
            bool range = t.ForcedMode != "single" && b.Sample.StartsWith("Gi1");
            string where = range ? "range Gi1/0/1-4" : b.Sample;
            if (t.ResetFirst) lines.AddRange(b.ResetScript(where));
            if (!b.Flat) lines.Add(b.EnterCommand(where));
            Dictionary<string, string> vals = t.Resolve(Values());
            foreach (string l in t.Lines) lines.Add((b.Flat ? "" : " ") + Cisco.Render(l, vals, b.Sample));
            if (!b.Flat) lines.Add(" " + b.LeavePort);
            preview.Text = string.Join("\n", lines.ToArray());
            FitPreview();
        }

        private void FitPreview()
        {
            if (preview == null || preview.Box.ClientSize.Width <= 0) return;
            int widest = 0;
            using (Font f = new Font(Fonts.Mono(13f * Ui.Sc).FontFamily, 13f * Ui.Sc, GraphicsUnit.Pixel))
                foreach (string l in preview.Text.Split('\n')) widest = Math.Max(widest, TextRenderer.MeasureText(l, f, Size.Empty, TextFormatFlags.NoPadding).Width);
            float size = 13f;
            int room = preview.Box.ClientSize.Width - D(8);
            if (widest > room) size = Math.Max(11f, 13f * room / widest);
            if (Math.Abs(preview.Box.Font.Size - size * Ui.Sc) > 0.05f) preview.Box.Font = Fonts.Mono(size * Ui.Sc);
        }

        private string madeBody;

        private Template Current()
        {
            Template t = editing.Clone();
            t.Name = name.Text.Trim();
            t.Description = description.Text.Trim();
            t.Body = body.Text.Replace("\r\n", "\n").TrimEnd();
            t.ResetFirst = reset.Checked;
            t.Color = colors.Selected;
            t.Icon = iconPick.Value as string ?? "settings_ethernet";
            t.Method = wantedMethod == 1 ? "range" : wantedMethod == 2 ? "single" : "both";
            t.OnePort = portCount.SelectedIndex == 1;
            t.ForSwitch = scope.SelectedIndex == 1;
            t.Model = madeBefore.StartsWith("model:") ? madeBefore.Substring(6) : "";
            t.Brand = t.Model.Length > 0 ? Catalog.Find(t.Model).Brand.Id : madeBefore;
            t.Ask.Clear();
            foreach (KeyValuePair<string, Toggle> kv in askToggles) if (kv.Value.Checked) t.Ask.Add(kv.Key);
            t.Defaults.Clear();
            foreach (KeyValuePair<string, string> kv in Values()) if (kv.Value.Length > 0) t.Defaults[kv.Key] = kv.Value;
            t.Specs.Clear();
            foreach (string v in Cisco.Variables(t.Body))
            {
                VarSpec s;
                if (specs.TryGetValue(v, out s) && !s.Plain) t.Specs[v] = s.Clone();
            }
            return t;
        }

        private bool Save()
        {
            if (editing == null) return false;
            Template t = Current();
            if (t.Name.Length == 0) { name.Error = true; name.Invalidate(); name.Box.Focus(); main.Notify(L.T("nameNeeded"), "warn"); return false; }
            if (t.Lines.Count == 0) { main.Notify(L.T("commandsNeeded"), "warn"); body.Box.Focus(); return false; }
            foreach (Template other in Store.Templates)
                if (other.Id != t.Id && string.Equals(other.Name, t.Name, StringComparison.CurrentCultureIgnoreCase))
                {
                    name.Error = true; name.Invalidate();
                    main.Notify(L.T("nameTaken"), "warn");
                    return false;
                }
            if (t.ForSwitch)
            {
                if (Cisco.UsesPort(t.Body)) { main.Notify(L.T("portInSwitch"), "warn"); body.Box.Focus(); return false; }
                string lost = NeedsConfig(t);
                if (lost != null && Dialogs.Ask(main, L.T("needConfTitle"), L.F("needConfText", lost), L.T("addThem"), L.T("saveAnyway"), "terminal", false))
                {
                    body.Text = "configure terminal\n" + t.Body + "\nend";
                    t = Current();
                }
            }
            foreach (KeyValuePair<string, VarSpec> kv in t.Specs)
            {
                string def;
                string wrong = t.Defaults.TryGetValue(kv.Key, out def) ? kv.Value.Check(def) : null;
                if (wrong == null) continue;
                main.Notify(L.F("badDefault", L.Pretty(kv.Key), wrong), "warn");
                return false;
            }
            if (!t.ForSwitch && t.Target != null && t.Target.Flat && !Cisco.UsesPort(t.Body)) { main.Notify(L.F("portNeeded", t.Target.Name), "warn"); body.Box.Focus(); return false; }
            string bad = t.ForSwitch ? null : BadLine(t);
            if (bad != null && !Dialogs.Ask(main, L.T("checkCommands"), L.F("badLineText", bad), L.T("saveAnyway"), L.T("cancel"), "warning", false)) return false;
            t.Modified = DateTime.Now;
            Store.ReplaceTemplate(t);
            editing = t.Clone();
            original = t;
            SetDirty(false);
            Fill();
            main.Notify(L.F("templateSaved", t.Name), "ok");
            main.Deploy.TemplatesChanged();
            return true;
        }

        internal static string NeedsConfig(Template t)
        {
            Brand made = t.Target;
            if (made != null && (made.Flat || made.OpenScript[0] != "configure terminal")) return null;
            string[] config = { "vlan", "interface", "hostname", "ip", "no", "ntp", "snmp-server", "logging", "banner", "line", "username", "spanning-tree", "aaa", "vtp", "name", "service", "lldp", "cdp" };
            foreach (string l in t.Lines)
            {
                string first = Cisco.Norm(l).Split(' ')[0];
                if (first.StartsWith("conf")) return null;
                if (Array.IndexOf(config, first) >= 0) return l;
            }
            return null;
        }

        private static string BadLine(Template t)
        {
            if (t.Target != null && t.Target.Flat) return null;
            foreach (string l in t.Lines)
            {
                string n = Cisco.Norm(l);
                if (n.StartsWith("interface ") || n == "end" || n.StartsWith("conf") || n == "exit" || n.StartsWith("write") || n.StartsWith("copy ")) return l;
            }
            return null;
        }

        public bool ConfirmLeave()
        {
            if (!dirty || editing == null) return true;
            if (Dialogs.Ask(main, L.T("unsavedTitle"), L.F("unsavedText", name.Text.Trim().Length > 0 ? name.Text.Trim() : editing.Name), L.T("discard"), L.T("keepEditing"), "edit", true))
            {
                SetDirty(false);
                return true;
            }
            return false;
        }

        private void NewTemplate()
        {
            if (!ConfirmLeave()) return;
            Template t = new Template();
            t.Name = UniqueName(L.T("newTemplateName"));
            t.Body = Brand.Cisco.Starter;
            t.Defaults["description"] = "";
            t.Defaults["vlan"] = "10";
            t.Color = Store.Templates.Count % Theme.Accents.Length;
            Store.ReplaceTemplate(t);
            Fill();
            Open(t);
            name.Box.Focus();
            name.Box.SelectAll();
        }

        private static string UniqueName(string baseName)
        {
            string n = baseName;
            int i = 2;
            while (Store.Templates.Exists(delegate(Template t) { return string.Equals(t.Name, n, StringComparison.CurrentCultureIgnoreCase); })) n = baseName + " " + i++;
            return n;
        }

        private void Duplicate(Template t)
        {
            if (t == null) return;
            if (!ConfirmLeave()) return;
            Template src = Store.FindTemplate(t.Id) ?? t;
            Template c = src.Clone();
            c.Id = Guid.NewGuid().ToString("N");
            c.Name = UniqueName(L.F("copyOf", src.Name));
            Store.ReplaceTemplate(c);
            Fill();
            Open(c);
            main.Deploy.TemplatesChanged();
        }

        private void Delete(Template t)
        {
            if (t == null) return;
            Template src = Store.FindTemplate(t.Id);
            if (src == null) return;
            if (!Dialogs.Ask(main, L.T("deleteTemplate"), L.F("deleteTemplateText", src.Name), L.T("delete"), L.T("cancel"), "delete", true)) return;
            Store.Templates.Remove(src);
            Store.SaveTemplates();
            SetDirty(false);
            Fill();
            List<Template> all = SortedTemplates();
            if (all.Count > 0) Open(all[0]); else ShowEmpty();
            main.Notify(L.F("templateDeleted", src.Name), "ok");
            main.Deploy.TemplatesChanged();
        }

        private void ListMenu()
        {
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("exportAll"), "upload", delegate
            {
                if (!ConfirmLeave()) return;
                Transfer.ExportTemplates(main, SortedTemplates(), "Switchsmith-templates");
            }).Enabled = Store.Templates.Count > 0;
            ThemedMenu.Item(m, L.T("importTemplates"), "download", delegate
            {
                if (!ConfirmLeave()) return;
                Template t = Transfer.ImportTemplates(main);
                Fill();
                if (t != null) Open(t);
            });
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(listMenuBtn, new Point(0, listMenuBtn.Height + D(4)));
        }

        private void TemplateMenu(Template t, Point pt)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("deploy"), "rocket_launch", delegate { main.Deploy.Prepare(null, null, t.Id); main.SelectTab(1); });
            ThemedMenu.Item(m, L.T("duplicate"), "content_copy", delegate { Duplicate(t); });
            ThemedMenu.Item(m, L.T("exportThis"), "upload", delegate { Transfer.ExportTemplates(main, new List<Template> { t }, t.Name); });
            m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem del = ThemedMenu.Item(m, L.T("delete"), "delete", delegate { Delete(t); });
            del.Tag = "danger";
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(list, pt);
        }
    }

    internal sealed class ColorPicker : Painted
    {
        private int selected;
        private int hover = -1;
        public event EventHandler Changed;

        public ColorPicker()
        {
            Size = new Size(D(4 * 28), D(48));
            Cursor = Cursors.Hand;
        }

        public int Selected
        {
            get { return selected; }
            set { selected = value; Invalidate(); }
        }

        private const int PerRow = 4;

        private RectangleF Dot(int i)
        {
            int row = i / PerRow, col = i % PerRow;
            return new RectangleF(col * D(28) + D(5), row * D(24) + D(4), D(16), D(16));
        }

        private int Hit(Point p)
        {
            for (int i = 0; i < Theme.Accents.Length; i++) if (RectangleF.Inflate(Dot(i), D(5), D(1)).Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = Hit(e.Location);
            if (h != hover) { hover = h; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int h = Hit(e.Location);
            if (h < 0 || h == selected) return;
            selected = h;
            Invalidate();
            EventHandler c = Changed;
            if (c != null) c(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            for (int i = 0; i < Theme.Accents.Length; i++)
            {
                RectangleF r = Dot(i);
                if (i == selected)
                {
                    using (Pen pen = new Pen(Theme.Accents[i], 2f * Sc)) g.DrawEllipse(pen, RectangleF.Inflate(r, 2.5f * Sc, 2.5f * Sc));
                }
                using (SolidBrush br = new SolidBrush(i == hover && i != selected ? Theme.Mix(Theme.Accents[i], Color.White, 0.2f) : Theme.Accents[i]))
                    g.FillEllipse(br, i == selected ? RectangleF.Inflate(r, -1.5f * Sc, -1.5f * Sc) : r);
            }
        }
    }
}

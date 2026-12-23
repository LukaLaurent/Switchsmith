using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Switchsmith
{
    internal static class Transfer
    {
        public static void ExportTemplates(MainForm main, List<Template> templates, string fileName)
        {
            if (templates.Count == 0) return;
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = L.T("templateFiles") + " (*.json)|*.json";
                d.FileName = Store.SafeName(fileName) + ".json";
                if (d.ShowDialog(main) != DialogResult.OK) return;
                try
                {
                    JObj o = new JObj();
                    o["app"] = "Switchsmith";
                    o["kind"] = "templates";
                    o["version"] = Program.Version;
                    List<object> list = new List<object>();
                    foreach (Template t in templates) list.Add(t.ToJson());
                    o["templates"] = list;
                    File.WriteAllText(d.FileName, Json.Write(o), new UTF8Encoding(false));
                    Log.Info("Exported " + templates.Count + " templates to " + d.FileName);
                    main.Notify(templates.Count == 1 ? L.F("exportedOne", templates[0].Name) : L.F("exportedMany", templates.Count), "ok");
                }
                catch (Exception ex)
                {
                    Log.Error("Export: " + ex.Message);
                    Dialogs.Problem(main, L.T("oops"), ex.Message);
                }
            }
        }

        public static Template ImportTemplates(MainForm main)
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = L.T("templateFiles") + " (*.json)|*.json";
                d.Multiselect = true;
                if (d.ShowDialog(main) != DialogResult.OK) return null;
                Template last = null;
                int added = 0;
                try
                {
                    foreach (string file in d.FileNames)
                    {
                        JObj o = Json.ParseObj(File.ReadAllText(file, Encoding.UTF8));
                        if (o.Str("app") != "Switchsmith" && o.Str("app") != "SwitchDeck") throw new FormatException(L.F("notTemplateFile", Path.GetFileName(file)));
                        foreach (JObj j in o.Objs("templates"))
                        {
                            Template t = Template.FromJson(j);
                            if (t.Name.Trim().Length == 0) continue;
                            if (Store.FindTemplate(t.Id) != null) t.Id = Guid.NewGuid().ToString("N");
                            string baseName = t.Name;
                            int n = 2;
                            while (Store.Templates.Exists(delegate(Template x) { return string.Equals(x.Name, t.Name, StringComparison.CurrentCultureIgnoreCase); }))
                                t.Name = baseName + " " + n++;
                            Store.Templates.Add(t);
                            last = t;
                            added++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log.Error("Import: " + ex.Message);
                    Dialogs.Problem(main, L.T("importFailed"), ex.Message);
                }
                if (added > 0)
                {
                    Store.SaveTemplates();
                    main.Deploy.TemplatesChanged();
                    Log.Info("Imported " + added + " templates");
                    main.Notify(L.F("importedTemplates", added), "ok");
                }
                return last;
            }
        }

        public static void ExportSwitches(MainForm main, List<Host> hosts, List<string> folders, string root, string fileName)
        {
            bool secrets = false;
            string filePassword = "";
            if (hosts.Exists(delegate(Host h) { return Secret.Reveal(h.Password).Length > 0 || Secret.Reveal(h.Enable).Length > 0; }))
            {
                using (ExportForm f = new ExportForm(hosts.Count))
                {
                    if (f.ShowDialog(main) != DialogResult.OK) return;
                    secrets = f.WithPasswords;
                    filePassword = f.FilePassword;
                }
            }
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = L.T("switchFiles") + " (*.json)|*.json";
                d.FileName = Store.SafeName(fileName) + ".json";
                if (d.ShowDialog(main) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(d.FileName, Json.Write(SwitchFile.Write(hosts, folders, root, secrets, filePassword)), new UTF8Encoding(false));
                    Log.Info("Exported " + hosts.Count + " connections" + (!secrets ? "" : filePassword.Length > 0 ? ", passwords encrypted" : ", passwords readable"));
                    main.Notify(L.F(secrets ? "exportedWithPasswords" : "exportedSwitches", hosts.Count), "ok");
                }
                catch (Exception ex)
                {
                    Log.Error("Export: " + ex.Message);
                    Dialogs.Problem(main, L.T("oops"), ex.Message);
                }
            }
        }

        public static SwitchFile OpenSwitches(MainForm main)
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = L.T("switchFiles") + " (*.json)|*.json";
                if (d.ShowDialog(main) != DialogResult.OK) return null;
                try
                {
                    SwitchFile f = SwitchFile.Read(Json.ParseObj(File.ReadAllText(d.FileName, Encoding.UTF8)));
                    if (f == null) throw new FormatException(L.F("notSwitchFile", Path.GetFileName(d.FileName)));
                    if (f.Sealed)
                        using (UnlockForm u = new UnlockForm(f))
                            if (u.ShowDialog(main) != DialogResult.OK) return null;
                    return f;
                }
                catch (Exception ex)
                {
                    Log.Error("Import: " + ex.Message);
                    Dialogs.Problem(main, L.T("importFailed"), ex.Message);
                    return null;
                }
            }
        }
    }

    internal sealed class SwitchFile
    {
        public readonly List<Host> Hosts = new List<Host>();
        public readonly List<string> Folders = new List<string>();

        private static string Relative(string path, string root)
        {
            if (root.Length == 0 || path.Length == 0) return path;
            return path.Length > root.Length ? path.Substring(root.Length + 1) : "";
        }

        private readonly List<Host> all = new List<Host>();
        private readonly List<JObj> order = new List<JObj>();
        private string sealedText = "";

        public bool Sealed { get { return sealedText.Length > 0; } }

        public static JObj Write(List<Host> hosts, List<string> folders, string root) { return Write(hosts, folders, root, false, ""); }

        public static JObj Write(List<Host> hosts, List<string> folders, string root, bool secrets, string filePassword)
        {
            JObj o = new JObj();
            o["app"] = "Switchsmith";
            o["kind"] = "switches";
            o["version"] = Program.Version;
            o["folders"] = folders.ConvertAll(delegate(string f) { return (object)Relative(f, root); });
            List<object> list = new List<object>();
            foreach (Host h in hosts)
            {
                JObj j = h.ToJson();
                foreach (string k in new[] { "id", "password", "enable", "lastConnected" }) j.Remove(k);
                j["group"] = Relative(h.Group, root);
                list.Add(j);
            }
            o["hosts"] = list;
            List<object> order = new List<object>();
            foreach (string f in Store.Order.Keys)
            {
                if (f != root && !folders.Contains(f)) continue;
                List<object> items = new List<object>();
                foreach (object item in Store.Level(f))
                {
                    int at = item is Host ? hosts.IndexOf((Host)item) : -1;
                    if (at >= 0) items.Add("#" + at);
                    else if (item is string && folders.Contains((string)item)) items.Add(Store.KeyOf(item));
                }
                if (items.Count < 2) continue;
                JObj j = new JObj();
                j["in"] = Relative(f, root);
                j["items"] = items;
                order.Add(j);
            }
            if (order.Count > 0) o["order"] = order;
            if (!secrets) return o;
            List<object> kept = new List<object>();
            for (int i = 0; i < hosts.Count; i++)
            {
                JObj j = filePassword.Length > 0 ? new JObj() : (JObj)list[i];
                j["password"] = Secret.Reveal(hosts[i].Password);
                j["enable"] = Secret.Reveal(hosts[i].Enable);
                kept.Add(j);
            }
            if (filePassword.Length > 0)
            {
                JObj s = new JObj();
                s["secrets"] = kept;
                o["sealed"] = Vault.Seal(Json.Write(s), filePassword);
            }
            return o;
        }

        public static SwitchFile Read(JObj o)
        {
            if (o.Str("app") != "Switchsmith" || o.Str("kind") != "switches") return null;
            SwitchFile f = new SwitchFile();
            foreach (JObj j in o.Objs("hosts"))
            {
                Host h = Host.FromJson(j);
                h.Id = Guid.NewGuid().ToString("N");
                h.Password = Secret.Protect(h.Password);
                h.Enable = Secret.Protect(h.Enable);
                f.all.Add(h);
                if (h.Name.Trim().Length > 0) f.Hosts.Add(h);
            }
            f.Folders.AddRange(o.Strs("folders"));
            f.order.AddRange(o.Objs("order"));
            f.sealedText = o.Str("sealed");
            return f;
        }

        public bool Unlock(string filePassword)
        {
            string text = Vault.Open(sealedText, filePassword);
            if (text == null) return false;
            int i = 0;
            foreach (JObj j in Json.ParseObj(text).Objs("secrets"))
            {
                if (i >= all.Count) break;
                all[i].Password = Secret.Protect(j.Str("password"));
                all[i].Enable = Secret.Protect(j.Str("enable"));
                i++;
            }
            sealedText = "";
            return true;
        }

        public void AddTo(string into)
        {
            foreach (string f in Folders) Store.EnsureFolder(Store.Join(into, f));
            foreach (Host h in Hosts)
            {
                h.Group = Store.EnsureFolder(h.Group.Length == 0 ? into : Store.Join(into, h.Group));
                string name = h.Name;
                int n = 2;
                while (Store.Hosts.Exists(delegate(Host x) { return x.Group == h.Group && string.Equals(x.Name, h.Name, StringComparison.CurrentCultureIgnoreCase); })) h.Name = name + " " + n++;
                Store.Hosts.Add(h);
            }
            foreach (JObj o in order)
            {
                string parent = Store.EnsureFolder(Store.Join(into, o.Str("in")).TrimEnd('/'));
                List<string> keys = new List<string>();
                foreach (string k in o.Strs("items"))
                {
                    int i;
                    if (!k.StartsWith("#")) keys.Add(k);
                    else if (int.TryParse(k.Substring(1), out i) && i >= 0 && i < all.Count) keys.Add(all[i].Id);
                }
                List<string> here = Store.Keys(parent);
                keys.RemoveAll(delegate(string k) { return !here.Exists(delegate(string x) { return string.Equals(x, k, StringComparison.CurrentCultureIgnoreCase); }); });
                Store.Place(parent, keys, null, true);
            }
        }
    }
}

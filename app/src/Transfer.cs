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
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = L.T("switchFiles") + " (*.json)|*.json";
                d.FileName = Store.SafeName(fileName) + ".json";
                if (d.ShowDialog(main) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(d.FileName, Json.Write(SwitchFile.Write(hosts, folders, root)), new UTF8Encoding(false));
                    Log.Info("Exported " + hosts.Count + " switches");
                    main.Notify(L.F("exportedSwitches", hosts.Count), "ok");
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

        public static JObj Write(List<Host> hosts, List<string> folders, string root)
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
                h.Password = h.Enable = "";
                if (h.Name.Trim().Length > 0) f.Hosts.Add(h);
            }
            f.Folders.AddRange(o.Strs("folders"));
            return f;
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
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Switchsmith
{
    internal sealed class MapSpot
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Host = "", Folder = "";
        public double X, Y;
        public bool IsFolder { get { return Folder.Length > 0; } }
        public bool Known { get { return IsFolder ? Store.FindFolder(Folder) != null : Store.FindHost(Host) != null; } }

        public string Title
        {
            get
            {
                if (IsFolder) return Store.LeafOf(Folder);
                Host h = Store.FindHost(Host);
                return h == null ? "" : h.Name;
            }
        }

        public List<Host> Hosts
        {
            get
            {
                if (IsFolder) return Maps.Inside(Folder);
                Host h = Store.FindHost(Host);
                return h == null ? new List<Host>() : new List<Host> { h };
            }
        }
    }

    internal sealed class MapNote
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Text = "", Color = "auto";
        public int Size = 1;
        public double X, Y;
    }

    internal sealed class MapCable
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string From = "", To = "", Color = "teal", Kind = "copper";
    }

    internal static class MapStyle
    {
        public static readonly string[] Colors = { "teal", "blue", "green", "yellow", "orange", "red", "purple", "grey" };
        public static readonly string[] Kinds = { "copper", "fiber", "group", "wireless", "console" };

        public static Color Of(string name)
        {
            switch (name)
            {
                case "blue": return Theme.C(0x3B82F6);
                case "green": return Theme.C(0x2F9E63);
                case "yellow": return Theme.C(0xDDAA0C);
                case "orange": return Theme.C(0xF28C28);
                case "red": return Theme.C(0xDC4A4A);
                case "purple": return Theme.C(0x8B5CF6);
                case "grey": return Theme.C(0x8A929C);
                default: return Theme.C(0x3E8F98);
            }
        }

        public static string Color(string name, string other) { return Array.IndexOf(Colors, name) >= 0 ? name : other; }
        public static string Kind(string name) { return Array.IndexOf(Kinds, name) >= 0 ? name : "copper"; }
    }

    internal sealed class SiteMap
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name = "";
        public string Picture = "";
        public string Back = "plan";
        public readonly List<MapSpot> Spots = new List<MapSpot>();
        public readonly List<MapNote> Notes = new List<MapNote>();
        public readonly List<MapCable> Cables = new List<MapCable>();

        public string PicturePath { get { return Picture.Length == 0 ? "" : Path.Combine(Maps.Folder, Picture); } }

        public MapSpot Find(string host)
        {
            return Spots.Find(delegate(MapSpot s) { return s.Host.Length > 0 && s.Host == host; });
        }

        public MapSpot FindFolder(string path)
        {
            return Spots.Find(delegate(MapSpot s) { return s.IsFolder && string.Equals(s.Folder, path, StringComparison.CurrentCultureIgnoreCase); });
        }

        public MapSpot SpotOf(string id) { return Spots.Find(delegate(MapSpot s) { return s.Id == id; }); }
        public MapNote NoteOf(string id) { return Notes.Find(delegate(MapNote n) { return n.Id == id; }); }
        public MapCable CableOf(string id) { return Cables.Find(delegate(MapCable c) { return c.Id == id; }); }

        public MapSpot GroupOf(Host h)
        {
            MapSpot best = null;
            foreach (MapSpot s in Spots) if (s.IsFolder && h.Group.Length > 0 && Store.Inside(h.Group, s.Folder) && (best == null || s.Folder.Length > best.Folder.Length)) best = s;
            return best;
        }

        public static double Clamp(double v) { return Math.Max(0, Math.Min(1, v)); }

        public MapSpot Place(string host, double x, double y)
        {
            MapSpot s = Find(host);
            if (s == null) Spots.Add(s = new MapSpot { Host = host });
            s.X = Clamp(x);
            s.Y = Clamp(y);
            return s;
        }

        public MapSpot PlaceFolder(string path, double x, double y)
        {
            MapSpot s = FindFolder(path);
            if (s == null) Spots.Add(s = new MapSpot { Folder = path });
            s.X = Clamp(x);
            s.Y = Clamp(y);
            return s;
        }

        public MapCable Link(string from, string to, string color, string kind)
        {
            if (from == to || SpotOf(from) == null || SpotOf(to) == null) return null;
            MapCable c = new MapCable { From = from, To = to, Color = MapStyle.Color(color, "teal"), Kind = MapStyle.Kind(kind) };
            Cables.Add(c);
            return c;
        }

        public void Remove(ICollection<string> ids)
        {
            Spots.RemoveAll(delegate(MapSpot s) { return ids.Contains(s.Id); });
            Notes.RemoveAll(delegate(MapNote n) { return ids.Contains(n.Id); });
            Cables.RemoveAll(delegate(MapCable c) { return ids.Contains(c.Id); });
            DropLooseCables();
        }

        public void DropLooseCables()
        {
            Cables.RemoveAll(delegate(MapCable c) { return SpotOf(c.From) == null || SpotOf(c.To) == null; });
        }

        public JObj ToJson()
        {
            JObj o = new JObj();
            o["id"] = Id; o["name"] = Name; o["picture"] = Picture; o["back"] = Back;
            List<object> l = new List<object>();
            foreach (MapSpot s in Spots)
            {
                JObj j = new JObj();
                j["id"] = s.Id;
                if (s.IsFolder) j["folder"] = s.Folder; else j["host"] = s.Host;
                j["x"] = s.X; j["y"] = s.Y;
                l.Add(j);
            }
            o["spots"] = l;
            o["cables"] = Cables.ConvertAll(delegate(MapCable c)
            {
                JObj j = new JObj();
                j["id"] = c.Id; j["from"] = c.From; j["to"] = c.To; j["color"] = c.Color; j["kind"] = c.Kind;
                return (object)j;
            });
            o["texts"] = NotesJson();
            return o;
        }

        public List<object> NotesJson()
        {
            return Notes.ConvertAll(delegate(MapNote n)
            {
                JObj j = new JObj();
                j["text"] = n.Text; j["x"] = n.X; j["y"] = n.Y; j["color"] = n.Color; j["size"] = n.Size;
                return (object)j;
            });
        }

        public void ReadNotes(JObj o)
        {
            foreach (JObj j in o.Objs("texts"))
            {
                string text = j.Str("text").Trim();
                if (text.Length == 0) continue;
                Notes.Add(new MapNote { Text = text.Length > 200 ? text.Substring(0, 200) : text, X = Clamp(Maps.Number(j, "x")), Y = Clamp(Maps.Number(j, "y")), Color = MapStyle.Color(j.Str("color"), "auto"), Size = Math.Max(0, Math.Min(2, j.Int("size", 1))) });
            }
        }

        public static string BackOf(JObj o, bool picture)
        {
            string b = o.Str("back");
            return b == "grid" || b == "plan" ? b : picture ? "picture" : "plan";
        }

        public static SiteMap FromJson(JObj o)
        {
            SiteMap m = new SiteMap();
            string id = o.Str("id");
            if (id.Length > 0) m.Id = id;
            m.Name = o.Str("name", L.T("tabMap"));
            m.Picture = Path.GetFileName(o.Str("picture"));
            m.Back = BackOf(o, m.Picture.Length > 0);
            foreach (JObj j in o.Objs("spots"))
            {
                string folder = j.Str("folder"), host = j.Str("host"), key = j.Str("id");
                if (folder.Length == 0 && host.Length == 0) continue;
                MapSpot s = folder.Length > 0 ? m.PlaceFolder(folder, Maps.Number(j, "x"), Maps.Number(j, "y")) : m.Place(host, Maps.Number(j, "x"), Maps.Number(j, "y"));
                if (key.Length > 0) s.Id = key;
            }
            foreach (JObj j in o.Objs("cables")) m.Link(j.Str("from"), j.Str("to"), j.Str("color"), j.Str("kind"));
            m.ReadNotes(o);
            return m;
        }
    }

    internal static class Maps
    {
        public const int MaxSide = 3200;
        public static readonly List<SiteMap> All = new List<SiteMap>();
        private static string current = "";

        public static string Folder { get { return Path.Combine(Program.DataDir, "maps"); } }

        public static SiteMap Current
        {
            get
            {
                SiteMap m = All.Find(delegate(SiteMap x) { return x.Id == current; });
                if (m != null) return m;
                if (All.Count == 0) All.Add(new SiteMap { Name = L.T("firstMap") });
                current = All[0].Id;
                return All[0];
            }
            set { current = value.Id; }
        }

        public static double Number(JObj o, string key)
        {
            object v;
            if (!o.TryGetValue(key, out v) || v == null) return 0.5;
            try
            {
                double d = Convert.ToDouble(v, System.Globalization.CultureInfo.InvariantCulture);
                return double.IsNaN(d) || double.IsInfinity(d) ? 0.5 : d;
            }
            catch { return 0.5; }
        }

        public static void Load()
        {
            All.Clear();
            JObj o = Store.Read("maps.json");
            foreach (JObj j in o.Objs("maps")) All.Add(SiteMap.FromJson(j));
            current = o.Str("current");
        }

        public static void Save()
        {
            JObj o = new JObj();
            o["current"] = Current.Id;
            List<object> l = new List<object>();
            foreach (SiteMap m in All)
            {
                m.Spots.RemoveAll(delegate(MapSpot s) { return !s.Known; });
                m.DropLooseCables();
                l.Add(m.ToJson());
            }
            o["maps"] = l;
            Store.Write("maps.json", o);
        }

        public static List<Host> Inside(string path)
        {
            return Store.Hosts.FindAll(delegate(Host h) { return h.Group.Length > 0 && Store.Inside(h.Group, path); });
        }

        public static void FolderRenamed(string path, string target)
        {
            bool changed = false;
            foreach (SiteMap m in All)
                foreach (MapSpot s in m.Spots)
                    if (s.IsFolder && Store.Inside(s.Folder, path)) { s.Folder = target + s.Folder.Substring(path.Length); changed = true; }
            if (changed) Save();
        }

        public static string FreeName(string name)
        {
            string free = name;
            for (int n = 2; All.Exists(delegate(SiteMap m) { return string.Equals(m.Name, free, StringComparison.CurrentCultureIgnoreCase); }); n++) free = name + " " + n;
            return free;
        }

        public static void Remove(SiteMap m)
        {
            DropPicture(m);
            All.Remove(m);
            Save();
        }

        public static void DropPicture(SiteMap m)
        {
            string path = m.PicturePath;
            m.Picture = "";
            if (m.Back == "picture") m.Back = "plan";
            try { if (path.Length > 0 && File.Exists(path)) File.Delete(path); }
            catch (Exception ex) { Log.Warn("Map picture: " + ex.Message); }
        }

        public static void SetPicture(SiteMap m, byte[] data)
        {
            string name = Guid.NewGuid().ToString("N");
            byte[] kept = data;
            using (MemoryStream ms = new MemoryStream(data))
            using (Image im = Image.FromStream(ms))
            {
                string ext = im.RawFormat.Equals(ImageFormat.Png) ? ".png" : im.RawFormat.Equals(ImageFormat.Jpeg) ? ".jpg" : "";
                if (ext.Length == 0 || Math.Max(im.Width, im.Height) > MaxSide)
                {
                    float k = Math.Min(1f, MaxSide / (float)Math.Max(im.Width, im.Height));
                    using (Bitmap b = Copy(im, Math.Max(1, (int)(im.Width * k)), Math.Max(1, (int)(im.Height * k))))
                    using (MemoryStream to = new MemoryStream()) { b.Save(to, ImageFormat.Png); kept = to.ToArray(); }
                    ext = ".png";
                }
                name += ext;
            }
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(Path.Combine(Folder, name), kept);
            DropPicture(m);
            m.Picture = name;
            m.Back = "picture";
        }

        public static Bitmap Copy(Image im, int w, int h)
        {
            Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(b))
            using (ImageAttributes edge = new ImageAttributes())
            {
                edge.SetWrapMode(WrapMode.TileFlipXY);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(im, new Rectangle(0, 0, w, h), 0, 0, im.Width, im.Height, GraphicsUnit.Pixel, edge);
            }
            return b;
        }

        public static JObj Export(SiteMap m)
        {
            List<Host> hosts = new List<Host>();
            List<object> spots = new List<object>();
            List<string> ids = new List<string>();
            foreach (MapSpot s in m.Spots)
            {
                if (!s.Known) continue;
                foreach (Host h in s.Hosts) if (!hosts.Contains(h)) hosts.Add(h);
                JObj j = new JObj();
                if (s.IsFolder) j["folder"] = s.Folder;
                else j["at"] = hosts.IndexOf(s.Hosts[0]);
                j["x"] = s.X; j["y"] = s.Y;
                spots.Add(j);
                ids.Add(s.Id);
            }
            List<object> cables = new List<object>();
            foreach (MapCable c in m.Cables)
            {
                if (!ids.Contains(c.From) || !ids.Contains(c.To)) continue;
                JObj j = new JObj();
                j["from"] = ids.IndexOf(c.From); j["to"] = ids.IndexOf(c.To); j["color"] = c.Color; j["kind"] = c.Kind;
                cables.Add(j);
            }
            JObj o = new JObj();
            o["app"] = "Switchsmith";
            o["kind"] = "map";
            o["version"] = Program.Version;
            o["name"] = m.Name;
            o["hosts"] = SwitchFile.Write(hosts, new List<string>(), "")["hosts"];
            o["spots"] = spots;
            o["cables"] = cables;
            o["texts"] = m.NotesJson();
            o["back"] = m.Back;
            if (m.Back == "picture" && m.Picture.Length > 0 && File.Exists(m.PicturePath)) o["picture"] = Convert.ToBase64String(File.ReadAllBytes(m.PicturePath));
            return o;
        }

        private static bool Same(Host a, Host b)
        {
            if (a.Kind != b.Kind) return false;
            if (a.Kind == "demo") return a.DemoModel == b.DemoModel && string.Equals(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            if (a.Kind == "serial") return a.ComPort == b.ComPort && string.Equals(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            return a.Port == b.Port && string.Equals(a.Address, b.Address, StringComparison.OrdinalIgnoreCase);
        }

        public static SiteMap Import(JObj o, out int added)
        {
            added = 0;
            if (o.Str("app") != "Switchsmith" || o.Str("kind") != "map") return null;
            SiteMap m = new SiteMap { Name = FreeName(o.Str("name", L.T("tabMap"))) };
            string picture = o.Str("picture");
            if (picture.Length > 0) SetPicture(m, Convert.FromBase64String(picture));
            m.Back = SiteMap.BackOf(o, m.Picture.Length > 0);
            List<string> ids = new List<string>();
            foreach (JObj j in o.Objs("hosts"))
            {
                Host h = Host.FromJson(j);
                Host known = Store.Hosts.Find(delegate(Host x) { return Same(x, h); });
                if (known != null) { ids.Add(known.Id); continue; }
                h.Id = Guid.NewGuid().ToString("N");
                h.Password = h.Kind == "demo" ? Secret.Protect("cisco") : "";
                h.Enable = "";
                h.Group = Store.EnsureFolder(h.Group);
                Store.Hosts.Add(h);
                ids.Add(h.Id);
                added++;
            }
            List<string> spots = new List<string>();
            foreach (JObj j in o.Objs("spots"))
            {
                int at = j.Int("at", -1);
                string folder = j.Str("folder");
                MapSpot s = folder.Length > 0 ? m.PlaceFolder(Store.EnsureFolder(folder), Number(j, "x"), Number(j, "y")) : at >= 0 && at < ids.Count ? m.Place(ids[at], Number(j, "x"), Number(j, "y")) : null;
                spots.Add(s == null ? "" : s.Id);
            }
            foreach (JObj j in o.Objs("cables"))
            {
                int from = j.Int("from", -1), to = j.Int("to", -1);
                if (from >= 0 && to >= 0 && from < spots.Count && to < spots.Count) m.Link(spots[from], spots[to], j.Str("color"), j.Str("kind"));
            }
            m.ReadNotes(o);
            All.Add(m);
            Current = m;
            if (added > 0 || m.Spots.Exists(delegate(MapSpot s) { return s.IsFolder; })) Store.SaveHosts();
            Save();
            return m;
        }
    }

    internal enum Reach { Unknown, None, Up, Down }

    internal static class MapCheck
    {
        private sealed class Job
        {
            public string Id, Address;
            public int Port;
        }

        private static readonly object gate = new object();
        private static readonly Dictionary<string, Reach> states = new Dictionary<string, Reach>();
        private static readonly Dictionary<string, long> delays = new Dictionary<string, long>();
        private static int left;
        public static DateTime Last = DateTime.MinValue;
        public static bool Running { get { lock (gate) return left > 0; } }

        public static bool Checkable(Host h) { return h.Kind == "demo" || h.Kind != "serial" && h.Address.Trim().Length > 0; }

        public static Reach Of(Host h)
        {
            if (!Checkable(h)) return Reach.None;
            Reach r;
            lock (gate) return states.TryGetValue(h.Id, out r) ? r : Reach.Unknown;
        }

        public static Reach Of(List<Host> hosts)
        {
            bool up = false;
            foreach (Host h in hosts)
            {
                Reach r = Of(h);
                if (r == Reach.Down) return r;
                if (r == Reach.Up) up = true;
            }
            return up ? Reach.Up : Reach.Unknown;
        }

        public static long DelayOf(Host h)
        {
            long ms;
            lock (gate) return delays.TryGetValue(h.Id, out ms) ? ms : -1;
        }

        public static bool Start(List<Host> hosts, int timeout, bool port, Action changed)
        {
            Queue<Job> jobs = new Queue<Job>();
            foreach (Host h in hosts) if (h.Kind != "demo" && Checkable(h)) jobs.Enqueue(new Job { Id = h.Id, Address = h.Address.Trim(), Port = h.Port });
            int workers = Math.Min(16, jobs.Count);
            lock (gate)
            {
                if (left > 0) return false;
                left = workers;
                foreach (Host h in hosts) if (h.Kind == "demo") states[h.Id] = Reach.Up;
            }
            Last = DateTime.Now;
            for (int i = 0; i < workers; i++)
            {
                Thread t = new Thread(delegate()
                {
                    try
                    {
                        while (true)
                        {
                            Job j;
                            lock (jobs) { if (jobs.Count == 0) break; j = jobs.Dequeue(); }
                            long ms;
                            bool up = Test(j.Address, j.Port, timeout, port, out ms);
                            lock (gate) { states[j.Id] = up ? Reach.Up : Reach.Down; delays[j.Id] = ms; }
                            if (changed != null) changed();
                        }
                    }
                    finally
                    {
                        lock (gate) left--;
                        if (changed != null) changed();
                    }
                });
                t.IsBackground = true;
                t.Start();
            }
            if (workers == 0 && changed != null) changed();
            return true;
        }

        public static bool Test(string address, int port, int timeout, bool tryPort, out long ms)
        {
            ms = -1;
            for (int i = 0; i < 2; i++)
            {
                try
                {
                    using (Ping p = new Ping())
                    {
                        PingReply r = p.Send(address, timeout);
                        if (r.Status == IPStatus.Success) { ms = r.RoundtripTime; return true; }
                    }
                }
                catch (Exception ex) { if (!(ex is PingException || ex is SocketException || ex is ArgumentException || ex is InvalidOperationException)) throw; break; }
            }
            if (!tryPort || port < 1 || port > 65535) return false;
            try
            {
                using (TcpClient c = new TcpClient())
                {
                    IAsyncResult a = c.BeginConnect(address, port, null, null);
                    if (!a.AsyncWaitHandle.WaitOne(timeout)) return false;
                    c.EndConnect(a);
                    return true;
                }
            }
            catch (Exception ex) { if (!(ex is SocketException || ex is ArgumentException || ex is ObjectDisposedException || ex is InvalidOperationException)) throw; return false; }
        }
    }
}

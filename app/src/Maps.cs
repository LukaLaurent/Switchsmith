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
        public string Host = "";
        public double X, Y;
    }

    internal sealed class SiteMap
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name = "";
        public string Picture = "";
        public readonly List<MapSpot> Spots = new List<MapSpot>();

        public string PicturePath { get { return Picture.Length == 0 ? "" : Path.Combine(Maps.Folder, Picture); } }

        public MapSpot Find(string host)
        {
            return Spots.Find(delegate(MapSpot s) { return s.Host == host; });
        }

        public void Place(string host, double x, double y)
        {
            MapSpot s = Find(host);
            if (s == null) Spots.Add(s = new MapSpot { Host = host });
            s.X = Math.Max(0, Math.Min(1, x));
            s.Y = Math.Max(0, Math.Min(1, y));
        }

        public void PlaceGroup(List<Host> hosts, double x, double y, double stepX, double stepY)
        {
            int cols = (int)Math.Ceiling(Math.Sqrt(hosts.Count)), rows = (int)Math.Ceiling(hosts.Count / (double)Math.Max(1, cols));
            if (cols > 1) stepX = Math.Min(stepX, 0.92 / (cols - 1));
            if (rows > 1) stepY = Math.Min(stepY, 0.92 / (rows - 1));
            double w = stepX * (cols - 1), h = stepY * (rows - 1);
            double left = hosts.Count == 1 ? x : Math.Max(0.04, Math.Min(0.96 - w, x - w / 2)), top = hosts.Count == 1 ? y : Math.Max(0.04, Math.Min(0.96 - h, y - h / 2));
            for (int i = 0; i < hosts.Count; i++) Place(hosts[i].Id, left + stepX * (i % cols), top + stepY * (i / cols));
        }

        public JObj ToJson()
        {
            JObj o = new JObj();
            o["id"] = Id; o["name"] = Name; o["picture"] = Picture;
            List<object> l = new List<object>();
            foreach (MapSpot s in Spots)
            {
                JObj j = new JObj();
                j["host"] = s.Host; j["x"] = s.X; j["y"] = s.Y;
                l.Add(j);
            }
            o["spots"] = l;
            return o;
        }

        public static SiteMap FromJson(JObj o)
        {
            SiteMap m = new SiteMap();
            string id = o.Str("id");
            if (id.Length > 0) m.Id = id;
            m.Name = o.Str("name", L.T("tabMap"));
            m.Picture = Path.GetFileName(o.Str("picture"));
            foreach (JObj j in o.Objs("spots")) m.Place(j.Str("host"), Maps.Number(j, "x"), Maps.Number(j, "y"));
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
                m.Spots.RemoveAll(delegate(MapSpot s) { return Store.FindHost(s.Host) == null; });
                l.Add(m.ToJson());
            }
            o["maps"] = l;
            Store.Write("maps.json", o);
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
            foreach (MapSpot s in m.Spots)
            {
                Host h = Store.FindHost(s.Host);
                if (h == null) continue;
                JObj j = new JObj();
                j["at"] = hosts.Count; j["x"] = s.X; j["y"] = s.Y;
                spots.Add(j);
                hosts.Add(h);
            }
            JObj o = new JObj();
            o["app"] = "Switchsmith";
            o["kind"] = "map";
            o["version"] = Program.Version;
            o["name"] = m.Name;
            o["hosts"] = SwitchFile.Write(hosts, new List<string>(), "")["hosts"];
            o["spots"] = spots;
            if (m.Picture.Length > 0 && File.Exists(m.PicturePath)) o["picture"] = Convert.ToBase64String(File.ReadAllBytes(m.PicturePath));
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
            foreach (JObj j in o.Objs("spots"))
            {
                int at = j.Int("at", -1);
                if (at >= 0 && at < ids.Count) m.Place(ids[at], Number(j, "x"), Number(j, "y"));
            }
            All.Add(m);
            Current = m;
            if (added > 0) Store.SaveHosts();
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
            if (h.Kind == "demo") return Reach.Up;
            if (!Checkable(h)) return Reach.None;
            Reach r;
            lock (gate) return states.TryGetValue(h.Id, out r) ? r : Reach.Unknown;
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

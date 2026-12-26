using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Switchsmith
{
    internal static partial class SelfTest
    {
        private static byte[] Picture(int w, int h, ImageFormat f)
        {
            using (Bitmap b = new Bitmap(w, h))
            using (MemoryStream ms = new MemoryStream())
            {
                using (Graphics g = Graphics.FromImage(b)) g.Clear(Color.SteelBlue);
                b.Save(ms, f);
                return ms.ToArray();
            }
        }

        private static void TestMaps()
        {
            Store.Hosts.Clear();
            Store.Folders.Clear();
            Maps.All.Clear();
            for (int i = 0; i < 7; i++) Store.Hosts.Add(new Host { Name = "SW-" + i, Address = "10.9.0." + i, Group = i < 5 ? Store.EnsureFolder(i < 3 ? "Site/A" : "Site") : "", Password = Secret.Protect("hunter-secret"), Enable = Secret.Protect("hunter-secret") });
            SiteMap m = Maps.Current;
            Ok(Maps.All.Count == 1 && m.Name.Length > 0, "a first map exists");
            m.PlaceGroup(Store.Hosts, 0.99, 0.01, 0.2, 0.2);
            HashSet<string> seen = new HashSet<string>();
            Ok(m.Spots.Count == 7 && m.Spots.TrueForAll(delegate(MapSpot s) { return s.X >= 0 && s.X <= 1 && s.Y >= 0 && s.Y <= 1 && seen.Add(s.X.ToString("0.000") + s.Y.ToString("0.000")); }), "a folder is placed inside the map without overlaps");
            m.Place(Store.Hosts[0].Id, 5, -3);
            Ok(m.Spots.Count == 7 && m.Find(Store.Hosts[0].Id).X == 1 && m.Find(Store.Hosts[0].Id).Y == 0, "a marker stays on the map");
            Maps.SetPicture(m, Picture(400, 200, ImageFormat.Bmp));
            string first = m.PicturePath;
            Ok(first.EndsWith(".png") && File.Exists(first), "a bitmap background is converted");
            Maps.SetPicture(m, Picture(5000, 1000, ImageFormat.Jpeg));
            using (Image im = Image.FromFile(m.PicturePath)) Eq(im.Width + "x" + im.Height, "3200x640", "a big background is reduced");
            Ok(!File.Exists(first), "the old background is removed");
            string kept = m.Picture;
            bool refused = false;
            try { Maps.SetPicture(m, new byte[] { 1, 2, 3 }); } catch (ArgumentException) { refused = true; }
            Ok(refused && m.Picture == kept && File.Exists(m.PicturePath), "a broken picture changes nothing");
            m.Place(Store.Hosts[1].Id, 0.25, 0.75);
            Maps.Save();
            string id = m.Id;
            Maps.Load();
            m = Maps.Current;
            Ok(m.Id == id && m.Spots.Count == 7 && Math.Abs(m.Find(Store.Hosts[1].Id).X - 0.25) < 1e-9 && m.Picture == kept, "a map is saved and read again");

            string text = Json.Write(Maps.Export(m));
            Ok(!text.Contains("hunter") && !text.Contains("\"password\"") && !text.Contains("\"enable\"") && !text.Contains(Store.Hosts[0].Password), "an exported map has no passwords");
            int added;
            SiteMap again = Maps.Import(Json.ParseObj(text), out added);
            Ok(added == 0 && again.Spots.Count == 7 && again.Name != m.Name && Store.Hosts.Count == 7 && again.Picture != m.Picture && File.Exists(again.PicturePath), "importing here reuses the connections");
            Store.Hosts.Clear();
            Store.Folders.Clear();
            Maps.All.Clear();
            again = Maps.Import(Json.ParseObj(text), out added);
            Host b1 = Store.Hosts.Find(delegate(Host h) { return h.Name == "SW-1"; });
            Ok(added == 7 && Store.Hosts.Count == 7 && b1.Group == "Site/A" && b1.Password == "" && Math.Abs(again.Find(b1.Id).Y - 0.75) < 1e-9, "importing elsewhere adds the connections, folders and positions");
            Ok(Maps.Import(Json.ParseObj("{\"app\":\"Switchsmith\",\"kind\":\"switches\"}"), out added) == null, "another file is refused");
            SiteMap odd = Maps.Import(Json.ParseObj("{\"app\":\"Switchsmith\",\"kind\":\"map\",\"name\":\"Odd\",\"hosts\":[],\"spots\":[{\"at\":9,\"x\":1,\"y\":1},{\"at\":\"x\"}]}"), out added);
            Ok(odd != null && odd.Spots.Count == 0, "odd positions are ignored");
            Store.Hosts.Remove(b1);
            Maps.Save();
            Ok(again.Find(b1.Id) == null && again.Spots.Count == 6, "a deleted connection leaves the map");
            string gone = again.PicturePath;
            Maps.Remove(again);
            Ok(!File.Exists(gone), "a deleted map removes its background");

            long ms;
            Ok(MapCheck.Test("127.0.0.1", 22, 1000, false, out ms) && ms >= 0, "this computer answers a ping");
            Ok(!MapCheck.Test("switchsmith-test.invalid", 22, 500, true, out ms), "an unknown name is not reachable");
            TcpListener l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            int port = ((IPEndPoint)l.LocalEndpoint).Port;
            Ok(!MapCheck.Test("", port, 500, false, out ms), "an empty address is not reachable");
            l.Stop();
            Host up = new Host { Address = "127.0.0.1" }, down = new Host { Address = "switchsmith-test.invalid" }, lab = new Host { Kind = "demo" }, serial = new Host { Kind = "serial" };
            Ok(MapCheck.Of(up) == Reach.Unknown && MapCheck.Of(lab) == Reach.Up && MapCheck.Of(serial) == Reach.None, "state before a check");
            MapCheck.Start(new List<Host> { up, down, lab, serial }, 500, false, null);
            DateTime end = DateTime.Now.AddSeconds(15);
            while (MapCheck.Running && DateTime.Now < end) Thread.Sleep(30);
            Ok(MapCheck.Of(up) == Reach.Up && MapCheck.Of(down) == Reach.Down && !MapCheck.Running, "green and red after a check");
            Store.Hosts.Clear();
            Store.Folders.Clear();
            Maps.All.Clear();
        }
    }
}

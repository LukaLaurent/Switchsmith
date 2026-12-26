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
            Ok(m.Back == "plan" && !new Settings().MapPing && !Settings.FromJson(Json.ParseObj("{\"mapAuto\":true}")).MapPing, "a map starts with the floor plan and without ping");
            foreach (Host h in Store.Hosts) if (h.Group.Length == 0 || h.Name == "SW-1") m.Place(h.Id, 0.4, 0.4);
            MapSpot site = m.PlaceFolder("Site", 0.5, 0.5);
            Ok(m.Spots.Count == 4 && site.Hosts.Count == 5 && site.Title == "Site" && m.PlaceFolder("site", 0.6, 0.5) == site, "a folder is one marker holding its connections");
            Ok(m.GroupOf(Store.Hosts[0]) == site && m.GroupOf(Store.Hosts[6]) == null, "the folder marker of a connection is found");
            m.Place(Store.Hosts[0].Id, 0.1, 0.1);
            MapCable link = m.Link(site.Id, m.Find(Store.Hosts[0].Id).Id, "red", "fiber");
            Ok(link != null && m.Link(site.Id, site.Id, "red", "fiber") == null && m.Link(site.Id, "gone", "red", "fiber") == null, "a cable needs two different ends");
            Ok(m.Link(site.Id, m.Find(Store.Hosts[1].Id).Id, "pink", "rope").Kind == "copper" && m.Cables[1].Color == "teal", "an unknown cable style gets the default");
            m.Notes.Add(new MapNote { Text = "Rack \u00e9t\u00e9 1", X = 0.2, Y = 0.3, Size = 2, Color = "blue" });
            m.Place(Store.Hosts[0].Id, 5, -3);
            Ok(m.Spots.Count == 5 && m.Find(Store.Hosts[0].Id).X == 1 && m.Find(Store.Hosts[0].Id).Y == 0, "a marker stays on the map");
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
            Ok(m.Id == id && m.Back == "picture" && m.Spots.Count == 5 && m.Cables.Count == 2 && m.Cables[0].Kind == "fiber" && m.Cables[0].Color == "red" && m.SpotOf(m.Cables[0].From).Folder == "Site" && m.Notes.Count == 1 && m.Notes[0].Size == 2 && m.Notes[0].Color == "blue" && Math.Abs(m.Find(Store.Hosts[1].Id).X - 0.25) < 1e-9 && m.Picture == kept, "a map is saved and read again");

            string text = Json.Write(Maps.Export(m));
            Ok(!text.Contains("hunter") && !text.Contains("\"password\"") && !text.Contains("\"enable\"") && !text.Contains(Store.Hosts[0].Password), "an exported map has no passwords");
            int added;
            SiteMap again = Maps.Import(Json.ParseObj(text), out added);
            Ok(added == 0 && again.Spots.Count == 5 && again.Cables.Count == 2 && again.Notes.Count == 1 && again.Cables[0].From != m.Cables[0].From && again.Name != m.Name && Store.Hosts.Count == 7 && again.Picture != m.Picture && File.Exists(again.PicturePath), "importing here reuses the connections");
            Store.Hosts.Clear();
            Store.Folders.Clear();
            Maps.All.Clear();
            again = Maps.Import(Json.ParseObj(text), out added);
            Host b1 = Store.Hosts.Find(delegate(Host h) { return h.Name == "SW-1"; });
            Ok(again.FindFolder("Site") != null && again.FindFolder("Site").Hosts.Count == 5 && again.SpotOf(again.Cables[0].To).Title == "SW-0" && again.Notes[0].Text == "Rack \u00e9t\u00e9 1" && added == 7 && Store.Hosts.Count == 7 && b1.Group == "Site/A" && b1.Password == "" && Math.Abs(again.Find(b1.Id).Y - 0.75) < 1e-9, "importing elsewhere adds the connections, folders and positions");
            Ok(Maps.Import(Json.ParseObj("{\"app\":\"Switchsmith\",\"kind\":\"switches\"}"), out added) == null, "another file is refused");
            SiteMap odd = Maps.Import(Json.ParseObj("{\"app\":\"Switchsmith\",\"kind\":\"map\",\"name\":\"Odd\",\"hosts\":[],\"spots\":[{\"at\":9,\"x\":1,\"y\":1},{\"at\":\"x\"}]}"), out added);
            Ok(odd != null && odd.Spots.Count == 0, "odd positions are ignored");
            Store.Hosts.Remove(b1);
            Maps.Save();
            Ok(again.Find(b1.Id) == null && again.Spots.Count == 4 && again.Cables.Count == 1, "a deleted connection leaves the map");
            Store.RenameFolder("Site", "Head office");
            Ok(again.FindFolder("Head office") != null && again.FindFolder("Head office").Hosts.Count == 4, "a renamed folder stays on the map");
            Store.DeleteFolder("Head office");
            Maps.Save();
            Ok(again.Spots.Count == 3 && again.Cables.Count == 0, "a deleted folder leaves the map with its cables");
            SiteMap old = SiteMap.FromJson(Json.ParseObj("{\"id\":\"a\",\"name\":\"Old\",\"picture\":\"\",\"spots\":[{\"host\":\"" + Store.Hosts[0].Id + "\",\"x\":0.5,\"y\":0.5}]}"));
            Ok(old.Spots.Count == 1 && old.Spots[0].Id.Length > 0 && old.Back == "plan", "a map of the previous version still opens");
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
            Ok(MapCheck.Of(up) == Reach.Unknown && MapCheck.Of(lab) == Reach.Unknown && MapCheck.Of(serial) == Reach.None, "state before a check");
            MapCheck.Start(new List<Host> { up, down, lab, serial }, 500, false, null);
            DateTime end = DateTime.Now.AddSeconds(15);
            while (MapCheck.Running && DateTime.Now < end) Thread.Sleep(30);
            Ok(MapCheck.Of(up) == Reach.Up && MapCheck.Of(down) == Reach.Down && MapCheck.Of(lab) == Reach.Up && !MapCheck.Running, "green and red after a check");
            Ok(MapCheck.Of(new List<Host> { up, down }) == Reach.Down && MapCheck.Of(new List<Host> { up, serial }) == Reach.Up && MapCheck.Of(new List<Host>()) == Reach.Unknown, "a folder is red when one of its connections does not answer");
            Store.Hosts.Clear();
            Store.Folders.Clear();
            Maps.All.Clear();
        }
    }
}

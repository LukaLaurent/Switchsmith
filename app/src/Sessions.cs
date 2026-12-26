using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;

namespace Switchsmith
{
    internal static class Sessions
    {
        public static readonly List<Session> All = new List<Session>();
        public static readonly Dictionary<string, Dictionary<string, PortStatus>> StatusCache = new Dictionary<string, Dictionary<string, PortStatus>>();
        public static readonly Dictionary<string, DateTime> StatusTime = new Dictionary<string, DateTime>();
        public static readonly Dictionary<string, ConfigFile> Configs = new Dictionary<string, ConfigFile>();
        public static readonly HashSet<string> Stale = new HashSet<string>();
        public static event Action ListChanged;
        public static event Action<Session> StateChanged;

        public static int OpenCount
        {
            get
            {
                int n = 0;
                foreach (Session s in All) if (s.State != SessionState.Closed) n++;
                return n;
            }
        }

        public static Session For(string hostId)
        {
            foreach (Session s in All) if (s.Host.Id == hostId) return s;
            return null;
        }

        public static Session Open(Host host, int cols, int rows)
        {
            Session existing = For(host.Id);
            if (existing != null)
            {
                if (existing.State == SessionState.Closed) StartAsync(existing);
                return existing;
            }
            Session s = new Session(host, cols, rows);
            SessionState last = SessionState.Connecting;
            s.Changed += delegate
            {
                if (s.State != last)
                {
                    last = s.State;
                    Action<Session> h = StateChanged;
                    if (h != null) Post(delegate { h(s); });
                }
            };
            SwitchesPage.WireSession(s);
            All.Add(s);
            Raise();
            StartAsync(s);
            return s;
        }

        public static void StartAsync(Session s)
        {
            if (s.Host.IsRdp)
            {
                s.State = SessionState.Connecting;
                Post(delegate { if (All.Contains(s)) MainForm.Instance.Deck.For(s).Start(); });
                return;
            }
            if (s.State == SessionState.Closed)
            {
                s.State = SessionState.Connecting;
                s.Started = DateTime.Now;
            }
            int ticket = s.NewTicket();
            Thread t = new Thread(delegate()
            {
                try { s.Start(ticket); }
                catch (Exception ex)
                {
                    Log.Error("Session start: " + ex);
                    s.Disconnect();
                    s.SetState(SessionState.Closed, ex.Message);
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        public static void Restart(Session s)
        {
            if (s.Host.IsRdp) MainForm.Instance.Deck.For(s).Stop();
            else s.Disconnect();
            StartAsync(s);
        }

        public static void Close(Session s)
        {
            if (s.Host.IsRdp) MainForm.Instance.Deck.Close(s);
            s.Disconnect();
            s.Dispose();
            All.Remove(s);
            Raise();
        }

        public static void CloseAll()
        {
            CloseAll(All.ToArray());
            All.Clear();
        }

        public static void CloseAll(Session[] open)
        {
            foreach (Session s in open)
            {
                try { s.Dispose(); } catch { }
            }
            DateTime end = DateTime.Now.AddSeconds(8);
            foreach (Session s in open) s.WaitClosed(Math.Max(50, Math.Min(4000, (int)(end - DateTime.Now).TotalMilliseconds)));
        }

        private static void Raise()
        {
            Action h = ListChanged;
            if (h != null) h();
        }

        public static void Post(Action a)
        {
            MainForm f = MainForm.Instance;
            if (f == null || f.IsDisposed || !f.IsHandleCreated) return;
            try { f.BeginInvoke(a); } catch { }
        }

        public static void SaveStatus(string hostId, List<PortStatus> list)
        {
            Dictionary<string, PortStatus> d = new Dictionary<string, PortStatus>(StringComparer.OrdinalIgnoreCase);
            foreach (PortStatus p in list) d[p.Port] = p;
            StatusCache[hostId] = d;
            StatusTime[hostId] = DateTime.Now;
        }

        public static List<string> ConfigOf(string hostId, string port)
        {
            ConfigFile f;
            List<string> l;
            return Configs.TryGetValue(hostId, out f) && f != null && f.Ports.TryGetValue(port, out l) ? l : null;
        }

        public static SortedDictionary<int, string> VlansOf(string hostId)
        {
            ConfigFile f;
            return Configs.TryGetValue(hostId, out f) && f != null ? f.Vlans : null;
        }

        public static void SaveResults(string hostId, HistoryEntry e)
        {
            ConfigFile f;
            if (!Configs.TryGetValue(hostId, out f) || f == null) return;
            foreach (PortResult r in e.Results)
            {
                if (r.Status != "ok" && r.Status != "warn") continue;
                List<string> l = new List<string>();
                foreach (string line in Cisco.SplitLines(r.After)) if (line.Trim().Length > 0) l.Add(line.Trim());
                f.Ports[r.Port] = l;
            }
        }

        public static Dictionary<string, PortStatus> StatusOf(string hostId)
        {
            Dictionary<string, PortStatus> d;
            return StatusCache.TryGetValue(hostId, out d) ? d : new Dictionary<string, PortStatus>(StringComparer.OrdinalIgnoreCase);
        }
    }
}

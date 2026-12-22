using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Switchsmith
{
    internal sealed class TelnetBox : IDisposable
    {
        private readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        private readonly string mode;
        private readonly object gate = new object();
        public readonly List<byte> Got = new List<byte>();
        public TcpClient Last;

        public TelnetBox(string mode)
        {
            this.mode = mode;
            listener.Start();
            Thread t = new Thread(delegate()
            {
                try
                {
                    while (true)
                    {
                        TcpClient c = listener.AcceptTcpClient();
                        Last = c;
                        ThreadPool.QueueUserWorkItem(delegate { try { Serve(c); } catch { } c.Close(); });
                    }
                }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }

        public int Port { get { return ((IPEndPoint)listener.LocalEndpoint).Port; } }

        public Host Host(string name)
        {
            Host h = new Host();
            h.Name = name; h.Kind = "telnet"; h.Address = "127.0.0.1"; h.Port = Port;
            h.Raw = mode == "console" || mode == "silent";
            h.Username = "admin"; h.Password = Secret.Protect("lab123"); h.Enable = Secret.Protect("cisco");
            return h;
        }

        public bool Saw(params byte[] what)
        {
            lock (Got)
            {
                for (int i = 0; i + what.Length <= Got.Count; i++)
                {
                    int j = 0;
                    while (j < what.Length && Got[i + j] == what[j]) j++;
                    if (j == what.Length) return true;
                }
            }
            return false;
        }

        private void Put(TcpClient c, string s) { Put(c, Encoding.GetEncoding(28591).GetBytes(s)); }

        private void Put(TcpClient c, byte[] b)
        {
            lock (gate) foreach (byte x in b) c.GetStream().WriteByte(x);
        }

        private int Key(TcpClient c)
        {
            while (true)
            {
                int b = One(c);
                if (b != 255) { if (b != 0) return b; continue; }
                int v = One(c);
                if (v == 250) { int p = 0, q = One(c); while (q >= 0 && !(p == 255 && q == 240)) { p = q; q = One(c); } }
                else if (v > 250 && v < 255) One(c);
                else if (v < 0) return -1;
            }
        }

        private int One(TcpClient c)
        {
            int b = c.GetStream().ReadByte();
            if (b >= 0) lock (Got) Got.Add((byte)b);
            return b;
        }

        private string Line(TcpClient c, bool echo)
        {
            StringBuilder sb = new StringBuilder();
            while (true)
            {
                int k = Key(c);
                if (k < 0) throw new InvalidOperationException();
                if (k == 13) { Put(c, "\r\n"); return sb.ToString(); }
                sb.Append((char)k);
                if (echo) Put(c, ((char)k).ToString());
            }
        }

        private void Serve(TcpClient c)
        {
            c.NoDelay = true;
            if (mode == "silent") { while (One(c) >= 0) { } return; }
            if (mode == "console") { while (One(c) != 13) { } Shell(c); return; }
            if (mode == "nopass") { Put(c, "\r\n\r\nPassword required, but none set\r\n"); return; }
            if (mode == "linux")
            {
                Put(c, "\xff\xfb\x01Welcome\r\nuser@box:~$ ");
                while (true) Put(c, "you said " + Line(c, true) + "\r\nuser@box:~$ ");
            }
            Put(c, new byte[] { 255, 251, 1, 255, 251, 3, 255, 253, 24, 255, 253, 31, 255, 253, 39, 255, 251, 200, 255, 250, 24, 1, 255, 240 });
            Put(c, "\r\n\r\nUser Access Verification\r\n\r\n");
            for (int i = 0; i < 3; i++)
            {
                Put(c, "Username: ");
                string u = Line(c, true);
                Put(c, "Password: ");
                if (Line(c, false) == "lab123" && u == "admin" && mode == "cisco") { Shell(c); return; }
                Put(c, "% Login invalid\r\n\r\n");
            }
        }

        private void Shell(TcpClient c)
        {
            DemoSwitch d = new DemoSwitch("telnet-" + mode, "C9300-48P", "cisco");
            bool quit = false;
            d.Output = delegate(string s) { try { Put(c, Encoding.ASCII.GetBytes(s)); } catch { } };
            d.Quit = delegate { quit = true; };
            d.Boot();
            while (!quit)
            {
                int k = Key(c);
                if (k < 0) return;
                d.Key((char)k);
            }
        }

        public void Dispose()
        {
            listener.Stop();
            if (Last != null) Last.Close();
        }
    }
}

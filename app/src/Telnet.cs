using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Switchsmith
{
    internal sealed class TelnetTransport : ITransport
    {
        private const byte Se = 240, Brk = 243, Sb = 250, Will = 251, Wont = 252, Do = 253, Dont = 254, Iac = 255;
        private const byte Echo = 1, GoAhead = 3, TermType = 24, WindowSize = 31;
        private readonly Host host;
        private readonly bool raw;
        private readonly bool[] mine = new bool[256], theirs = new bool[256];
        private readonly List<byte> sub = new List<byte>();
        private readonly object writeGate = new object(), socketGate = new object();
        private Socket socket;
        private volatile bool open, disposed;
        private int closedFlag, step, cols = 80, rows = 24;
        private byte verb;
        private bool afterReturn;
        public event Action<byte[], int> Data;
        public event Action<string> Closed;

        public TelnetTransport(Host host)
        {
            this.host = host;
            raw = host.Raw;
        }

        public bool IsOpen { get { return open; } }
        public bool LocalEcho { get { return false; } }

        public void Start(int cols, int rows)
        {
            this.cols = cols;
            this.rows = rows;
            try { Connect(); }
            catch (SocketException ex)
            {
                Log.Warn("Telnet " + host.Target + ": " + ex.SocketErrorCode);
                throw new InvalidOperationException(Reason(ex), ex);
            }
            open = true;
            Thread t = new Thread(ReadLoop);
            t.IsBackground = true;
            t.Name = "telnet-read";
            t.Start();
        }

        private void Connect()
        {
            string name = host.Address.Trim();
            IPAddress one;
            IPAddress[] all = IPAddress.TryParse(name, out one) ? new[] { one } : Dns.GetHostAddresses(name);
            DateTime end = DateTime.Now.AddSeconds(host.Timeout);
            SocketException last = null;
            foreach (IPAddress a in all)
            {
                int left = (int)(end - DateTime.Now).TotalMilliseconds;
                if (left <= 0) break;
                Socket s = new Socket(a.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
                lock (socketGate)
                {
                    if (disposed) { s.Close(); throw new SocketException((int)SocketError.OperationAborted); }
                    socket = s;
                }
                try
                {
                    IAsyncResult r = s.BeginConnect(a, host.Port, null, null);
                    if (!r.AsyncWaitHandle.WaitOne(left)) throw new SocketException((int)SocketError.TimedOut);
                    s.EndConnect(r);
                    s.NoDelay = true;
                    s.SendTimeout = 5000;
                    KeepAlive(s);
                    return;
                }
                catch (SocketException ex) { last = ex; s.Close(); }
                catch (ObjectDisposedException) { throw new SocketException((int)SocketError.OperationAborted); }
            }
            throw last ?? new SocketException((int)(all.Length == 0 ? SocketError.HostNotFound : SocketError.TimedOut));
        }

        private void KeepAlive(Socket s)
        {
            if (host.KeepAlive <= 0) return;
            try
            {
                byte[] b = new byte[12];
                BitConverter.GetBytes(1).CopyTo(b, 0);
                BitConverter.GetBytes(host.KeepAlive * 1000).CopyTo(b, 4);
                BitConverter.GetBytes(3000).CopyTo(b, 8);
                s.IOControl(IOControlCode.KeepAliveValues, b, null);
            }
            catch (Exception ex) { Log.Info("Keep alive: " + ex.Message); }
        }

        private static string Reason(SocketException ex)
        {
            switch (ex.SocketErrorCode)
            {
                case SocketError.HostNotFound:
                case SocketError.NoData:
                case SocketError.TryAgain: return L.T("failName");
                case SocketError.TimedOut: return L.T("failTimeout");
                case SocketError.ConnectionRefused: return L.T("failRefusedPort");
                case SocketError.HostUnreachable:
                case SocketError.NetworkUnreachable:
                case SocketError.AddressNotAvailable: return L.T("failRoute");
                case SocketError.ConnectionReset:
                case SocketError.ConnectionAborted: return L.T("failLost");
                default: return ex.Message;
            }
        }

        private void ReadLoop()
        {
            byte[] buf = new byte[8192], clean = new byte[8192];
            string reason = "exit closed";
            while (open)
            {
                int n;
                try { n = socket.Receive(buf); }
                catch (SocketException) { reason = L.T("failLost"); break; }
                catch (ObjectDisposedException) { reason = null; break; }
                if (n <= 0) break;
                int m = 0;
                if (raw)
                {
                    clean = buf;
                    m = n;
                }
                else for (int i = 0; i < n; i++) if (Take(buf[i])) clean[m++] = buf[i];
                Action<byte[], int> d = Data;
                if (m > 0 && d != null) d(clean, m);
            }
            Finish(reason);
        }

        private bool Take(byte b)
        {
            switch (step)
            {
                case 1:
                    step = 0;
                    if (b == Iac) { afterReturn = false; return true; }
                    if (b >= Will) { verb = b; step = 2; }
                    else if (b == Sb) { sub.Clear(); step = 3; }
                    return false;
                case 2:
                    step = 0;
                    Negotiate(verb, b);
                    return false;
                case 3:
                    if (b == Iac) step = 4;
                    else if (sub.Count < 256) sub.Add(b);
                    return false;
                case 4:
                    if (b == Iac)
                    {
                        if (sub.Count < 256) sub.Add(b);
                        step = 3;
                        return false;
                    }
                    step = 0;
                    if (b == Se && sub.Count >= 2 && sub[0] == TermType && sub[1] == 1) SendType();
                    return false;
            }
            if (b == Iac) { step = 1; return false; }
            bool filler = b == 0 && afterReturn;
            afterReturn = b == 13;
            return !filler;
        }

        private void Negotiate(byte what, byte option)
        {
            if (what == Will)
            {
                if (option != Echo && option != GoAhead) Send(Iac, Dont, option);
                else if (!theirs[option]) { theirs[option] = true; Send(Iac, Do, option); }
            }
            else if (what == Wont)
            {
                if (theirs[option]) { theirs[option] = false; Send(Iac, Dont, option); }
            }
            else if (what == Do)
            {
                if (option != GoAhead && option != TermType && option != WindowSize) Send(Iac, Wont, option);
                else if (!mine[option])
                {
                    Send(Iac, Will, option);
                    mine[option] = true;
                    if (option == WindowSize) SendSize();
                }
            }
            else if (mine[option]) { mine[option] = false; Send(Iac, Wont, option); }
        }

        private void SendType()
        {
            List<byte> l = new List<byte> { Iac, Sb, TermType, 0 };
            l.AddRange(Encoding.ASCII.GetBytes("XTERM-256COLOR"));
            l.Add(Iac);
            l.Add(Se);
            Send(l.ToArray());
        }

        private void SendSize()
        {
            List<byte> l = new List<byte> { Iac, Sb, WindowSize };
            foreach (int v in new[] { cols >> 8, cols & 255, rows >> 8, rows & 255 })
            {
                l.Add((byte)v);
                if (v == Iac) l.Add(Iac);
            }
            l.Add(Iac);
            l.Add(Se);
            Send(l.ToArray());
        }

        private void Send(params byte[] data)
        {
            if (!open) return;
            try
            {
                lock (writeGate)
                {
                    int at = 0;
                    while (at < data.Length) at += socket.Send(data, at, data.Length - at, SocketFlags.None);
                }
            }
            catch (Exception ex) { Log.Warn("telnet write: " + ex.Message); }
        }

        public void Write(byte[] data)
        {
            if (raw) { Send(data); return; }
            List<byte> l = new List<byte>(data.Length + 4);
            for (int i = 0; i < data.Length; i++)
            {
                l.Add(data[i]);
                if (data[i] == Iac) l.Add(Iac);
                else if (data[i] == 13 && (i + 1 >= data.Length || data[i + 1] != 10)) l.Add(0);
            }
            Send(l.ToArray());
        }

        public void Resize(int cols, int rows)
        {
            if (this.cols == cols && this.rows == rows) return;
            this.cols = cols;
            this.rows = rows;
            if (mine[WindowSize]) SendSize();
        }

        public void SendBreak()
        {
            if (!raw) Send(Iac, Brk);
        }

        private void Finish(string reason)
        {
            if (Interlocked.Exchange(ref closedFlag, 1) != 0) return;
            open = false;
            Action<string> c = Closed;
            if (c != null) c(reason);
        }

        public void Dispose()
        {
            open = false;
            disposed = true;
            lock (socketGate)
            {
                if (socket != null)
                {
                    try { if (socket.Connected) socket.Shutdown(SocketShutdown.Both); } catch { }
                    try { socket.Close(); } catch { }
                }
            }
            Finish(null);
        }
    }
}

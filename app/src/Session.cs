using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Switchsmith
{
    internal enum SessionState { Connecting, Connected, Closed }

    internal sealed class StopException : Exception
    {
        public StopException() : base(L.T("stopped")) { }
    }

    internal sealed class Session : IDisposable
    {
        private static readonly Regex Ansi = new Regex(@"\x1b\[[0-9;?]*[ -/]*[@-~]|\x1b\][^\x07\x1b]*(\x07|\x1b\\)|\x1b[()][0-9A-Za-z]|\x1b[=>78DEMc]", RegexOptions.Compiled);
        private static readonly Regex HostKeyRx = new Regex(@"continue connecting \(yes/no(/\[fingerprint\])?\)\?\s*$", RegexOptions.Compiled);
        private static readonly Regex PasswordRx = new Regex(@"(?i)(password|passcode)\s*:\s*$", RegexOptions.Compiled);
        private static readonly Regex PassphraseRx = new Regex(@"(?i)^enter passphrase for key .*:\s*$", RegexOptions.Compiled);
        private static readonly Regex RefusedRx = new Regex(@"(?i)login (invalid|incorrect|failed)|authentication failed|bad passwords|access denied|permission denied", RegexOptions.Compiled);
        private static readonly Regex UserRx = new Regex(@"(?i)(username|login)\s*:\s*$", RegexOptions.Compiled);

        public readonly Host Host;
        public readonly Vt Term;
        private ITransport transport;
        private readonly object startGate = new object();
        private int ticket;
        private Thread closing;
        private volatile bool keyWaiting, heard, broken;
        private volatile int drops, busyDrops;
        private readonly Decoder decoder = Encoding.UTF8.GetDecoder();
        private readonly StringBuilder tail = new StringBuilder();
        private DateTime lastData = DateTime.Now;
        private int passwordsSent, enableSent, usersSent;
        private bool hostKeyAsked, enableTried, keyChanged;
        private bool prepared;
        private volatile bool busy;
        private volatile bool stopRequested;
        private StreamWriter logWriter;
        private readonly object logGate = new object();
        private readonly StringBuilder transcript = new StringBuilder();
        private bool capture;

        public SessionState State = SessionState.Connecting;
        public string Hostname = "";
        public string CloseReason;
        public bool Visual = true;
        public bool ConsoleForLogin;
        public bool Typed;
        public bool NoVisual;
        public volatile bool Writing;
        public volatile bool NeedsInput;
        private volatile bool enabling;
        public string Status = "";
        public DateTime Started = DateTime.Now;

        public event Action Changed;
        public event Action<string> HostKeyPrompt;
        public event Action<string> Notice;

        public Session(Host host, int cols, int rows)
        {
            Host = host;
            Term = new Vt(cols, rows);
            Term.Reply += delegate(string s) { RawSend(s); };
        }

        public bool Busy { get { return busy; } }
        public bool Locked { get { return busy && !NeedsInput; } }

        private string EnableSecret
        {
            get
            {
                string e = Secret.Reveal(Host.Enable);
                return e.Length > 0 ? e : Secret.Reveal(Host.Password);
            }
        }
        public void SetState(SessionState state, string reason)
        {
            State = state;
            CloseReason = reason;
            if (state == SessionState.Connecting) Started = DateTime.Now;
            Raise();
        }

        public bool IsOpen { get { return transport != null && transport.IsOpen; } }
        public bool HostKeyChanged { get { return keyChanged; } }

        public int NewTicket() { return Interlocked.Increment(ref ticket); }

        private bool Old(int mine) { return Thread.VolatileRead(ref ticket) != mine; }

        private void Drop(ITransport t)
        {
            if (t == null) return;
            Thread before = closing;
            Thread c = new Thread(delegate()
            {
                if (before != null) before.Join(5000);
                try { t.Dispose(); } catch (Exception ex) { Log.Info("Closing " + Host.Name + ": " + ex.Message); }
            });
            c.IsBackground = true;
            closing = c;
            c.Start();
        }

        public void WaitClosed(int ms)
        {
            Thread c = closing;
            if (c != null) c.Join(ms);
        }

        public void Start(int mine)
        {
            lock (startGate)
            {
                if (Old(mine)) return;
                Drop(transport);
                transport = null;
            }
            WaitClosed(6000);
            if (Old(mine)) return;
            tail.Length = 0;
            decoder.Reset();
            answeredAbs = -1;
            keyWaiting = heard = broken = false;
            lastData = DateTime.Now;
            NoVisual = false;
            Hostname = "";
            State = SessionState.Connecting;
            CloseReason = null;
            passwordsSent = enableSent = usersSent = 0;
            hostKeyAsked = enableTried = keyChanged = prepared = false;
            NeedsInput = false;
            Started = DateTime.Now;
            OpenLog();
            Banner(L.F("connectingTo", Host.Name, Host.Target));
            ITransport t = null;
            try
            {
                if (Host.Kind == "serial") t = new SerialTransport(Host);
                else if (Host.Kind == "demo") t = new DemoTransport(new DemoSwitch(Host.Id, Host.DemoModel, EnableSecret));
                else if (Host.Address.Trim().Length == 0) throw new InvalidOperationException(L.T("noAddress"));
                else if (Host.Kind == "telnet") t = new TelnetTransport(Host);
                else
                {
                    string exe = Ssh.Exe;
                    if (exe == null) throw new InvalidOperationException(L.T("noSsh"));
                    t = new ConPtyTransport(exe, Ssh.Arguments(Host));
                }
                ITransport own = t;
                t.Data += delegate(byte[] b, int n) { if (transport == own) OnData(b, n); };
                t.Closed += delegate(string why)
                {
                    lock (startGate) { if (transport != own) return; transport = null; }
                    Drop(own);
                    OnClosed(why);
                };
                lock (startGate)
                {
                    if (Old(mine)) return;
                    transport = t;
                }
                t.Start(Term.Cols, Term.Rows);
                if (Old(mine)) { Drop(t); return; }
                if (Host.Kind == "serial")
                {
                    State = SessionState.Connected;
                    Thread.Sleep(200);
                    RawSend("\r");
                }
                if (Host.Kind == "telnet")
                {
                    lastData = DateTime.Now;
                    ThreadPool.QueueUserWorkItem(delegate { WakeUp(mine); });
                }
                Log.Info("Session opened: " + Host.Name + " (" + Host.Kind + " " + Host.Target + ")");
            }
            catch (Exception ex)
            {
                Drop(t);
                if (Old(mine)) return;
                lock (startGate) transport = null;
                Log.Error("Could not connect to " + Host.Name + ": " + ex.Message);
                string why = Host.Kind != "serial" ? ex.Message
                    : ex is UnauthorizedAccessException ? L.F("comBusy", Host.ComPort)
                    : ex is IOException || ex is ArgumentException ? L.F("comMissing", Host.ComPort) : ex.Message;
                CloseReason = why;
                drops++;
                State = SessionState.Closed;
                Banner(L.F("connectFailed", why));
                lock (logGate) CloseLog();
            }
            Raise();
        }

        private void WakeUp(int mine)
        {
            for (int i = 0; i < 2; i++)
            {
                Thread.Sleep(2000);
                if (Old(mine) || State != SessionState.Connecting || CursorLine.Length > 0) return;
                if ((DateTime.Now - lastData).TotalMilliseconds > 1500) RawSend("\r");
            }
        }

        private void Banner(string text)
        {
            Term.Feed("\x1b[0m\r\n\x1b[38;5;208m" + text + "\x1b[0m\r\n");
            Raise();
        }

        private void OpenLog()
        {
            lock (logGate)
            {
                CloseLog();
                if (!Store.Settings.SessionLogs) return;
                try
                {
                    string dir = Path.Combine(Program.LogsDir, "sessions");
                    Directory.CreateDirectory(dir);
                    string file = Path.Combine(dir, Store.SafeName(Host.Name) + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".log");
                    logWriter = new StreamWriter(file, true, new UTF8Encoding(false));
                    logWriter.AutoFlush = true;
                    logWriter.WriteLine("# " + Host.Name + " " + Host.Target + " " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                }
                catch (Exception ex) { Log.Warn("Session log: " + ex.Message); logWriter = null; }
            }
        }

        private void CloseLog()
        {
            if (logWriter != null)
            {
                try { logWriter.Dispose(); } catch { }
                logWriter = null;
            }
        }

        private void OnData(byte[] buf, int n)
        {
            char[] chars = new char[decoder.GetCharCount(buf, 0, n)];
            decoder.GetChars(buf, 0, n, chars, 0);
            string s = new string(chars);
            lastData = DateTime.Now;
            heard = true;
            Term.Feed(s);
            string plain = Ansi.Replace(s, "");
            lock (logGate)
            {
                if (logWriter != null)
                {
                    try { logWriter.Write(plain.Replace("\r\n", "\n").Replace("\r", "").Replace("\n", Environment.NewLine)); } catch { }
                }
                if (capture && transcript.Length < 400000) transcript.Append(plain.Replace("\r", ""));
            }
            tail.Append(plain);
            if (tail.Length > 600) tail.Remove(0, tail.Length - 600);
            try { Watch(); }
            catch (Exception ex)
            {
                if (!broken) Log.Error("Reading " + Host.Name + ": " + ex);
                broken = true;
            }
            Raise();
        }

        private static bool Asks(string line)
        {
            return PasswordRx.IsMatch(line) || PassphraseRx.IsMatch(line) || UserRx.IsMatch(line) || HostKeyRx.IsMatch(line);
        }

        public bool LostPrompt
        {
            get
            {
                if (State != SessionState.Connecting || NeedsInput || keyWaiting || !IsOpen) return false;
                double idle = (DateTime.Now - lastData).TotalSeconds;
                string line = CursorLine;
                if (heard && line.Length > 0 && !Asks(line)) return idle > 6;
                return idle > (Host.Kind == "telnet" ? 10 : Host.Timeout + 20);
            }
        }

        public void AcceptPrompt()
        {
            if (State != SessionState.Connecting || (CursorLine.Length == 0 && Host.Kind != "telnet") || Asks(CursorLine)) return;
            State = SessionState.Connected;
            Host.LastConnected = DateTime.Now;
            Log.Info("No Cisco prompt on " + Host.Name + ", console only");
            Raise();
        }

        internal static string ExplainTelnet(string reason, string text, bool wasConnected)
        {
            if (reason == null || !reason.StartsWith("exit ")) return reason;
            if (wasConnected) return null;
            return L.T(RefusedRx.IsMatch(text) ? "failLogin" : "failOther");
        }

        internal static string Explain(string reason, string text, bool wasConnected)
        {
            if (reason == null || !reason.StartsWith("exit ")) return reason;
            List<string> last = Cisco.SplitLines(text).FindAll(delegate(string l) { return l.Trim().Length > 0; });
            if (last.Count > 3) last.RemoveRange(0, last.Count - 3);
            string low = string.Join(" ", last.ToArray()).ToLowerInvariant();
            if (low.Contains("permission denied")) return L.T("failLogin");
            if (low.Contains("could not resolve")) return L.T("failName");
            if (low.Contains("timed out") || low.Contains("timeout, server")) return L.T(wasConnected ? "failLost" : "failTimeout");
            if (low.Contains("connection refused")) return L.T("failRefused");
            if (low.Contains("no route to host") || low.Contains("unreachable")) return L.T("failRoute");
            if (low.Contains("host key verification failed")) return L.T("failKey");
            if (low.Contains("no matching ")) return L.T("failAlgorithms");
            if (low.Contains("connection reset") || low.Contains("connection closed by") || low.Contains("closed by remote host") || low.Contains("broken pipe")) return L.T("failLost");
            return wasConnected ? null : L.T("failOther");
        }

        private long answeredAbs = -1;

        private void Watch()
        {
            string t = tail.ToString();
            long curAbs = Term.CursorAbs;
            string lastLine = Term.CursorLineText();
            if (t.Contains("REMOTE HOST IDENTIFICATION HAS CHANGED") && !keyChanged)
            {
                keyChanged = true;
                Action<string> nt = Notice;
                if (nt != null) nt("hostkey-changed");
            }
            if (Host.Kind == "ssh" && !hostKeyAsked && (HostKeyRx.IsMatch(lastLine) || HostKeyRx.IsMatch(t.TrimEnd())))
            {
                hostKeyAsked = keyWaiting = true;
                answeredAbs = curAbs;
                string fp = "";
                Match m = Regex.Match(t, @"key fingerprint is (\S+?)\.?\s");
                if (m.Success) fp = m.Groups[1].Value;
                Match kt = Regex.Match(t, @"(\S+) key fingerprint is");
                if (kt.Success) fp = kt.Groups[1].Value + " " + fp;
                Action<string> h = HostKeyPrompt;
                if (h != null) ThreadPool.QueueUserWorkItem(delegate { h(fp); });
                else RawSend("no\r");
                return;
            }
            bool fresh = curAbs != answeredAbs;
            if (fresh && UserRx.IsMatch(lastLine) && lastLine.Length < 40 && usersSent < 2 && Host.Username.Length > 0 && Host.Kind != "ssh")
            {
                answeredAbs = curAbs;
                usersSent++;
                RawSend(Host.Username + "\r");
                return;
            }
            if (fresh && UserRx.IsMatch(lastLine) && lastLine.Length < 40 && Host.Kind != "ssh") NeedsInput = true;
            if (fresh && Host.Kind == "ssh" && PassphraseRx.IsMatch(lastLine))
            {
                answeredAbs = curAbs;
                NeedsInput = true;
                return;
            }
            if (fresh && PasswordRx.IsMatch(lastLine) && lastLine.Length < 80)
            {
                answeredAbs = curAbs;
                bool enablePrompt = (enableTried || !Host.AutoEnable) && State == SessionState.Connected;
                if (enablePrompt)
                {
                    if (enableSent == 0 && !enabling && Host.AutoEnable)
                    {
                        enableSent++;
                        RawSend(EnableSecret + "\r");
                    }
                    else if (!enabling) NeedsInput = true;
                    return;
                }
                string pw = Secret.Reveal(Host.Password);
                if (passwordsSent == 0 && pw.Length > 0)
                {
                    passwordsSent++;
                    RawSend(pw + "\r");
                    return;
                }
                NeedsInput = true;
                if (passwordsSent == 1)
                {
                    passwordsSent++;
                    Action<string> nt = Notice;
                    if (nt != null) nt("password-rejected");
                }
                return;
            }
            string trimmed = lastLine.TrimEnd();
            if (Cisco.IsPrompt(trimmed))
            {
                if (State != SessionState.Connected)
                {
                    State = SessionState.Connected;
                    Host.LastConnected = DateTime.Now;
                }
                NeedsInput = false;
                Hostname = Cisco.Hostname(trimmed);
                if (Cisco.NeedsEnable(trimmed) && !enableTried && Host.AutoEnable && EnableSecret.Length > 0 && !busy)
                {
                    enableTried = true;
                    RawSend("enable\r");
                }
                else if (!trimmed.EndsWith(">") && !enableTried) enableTried = true;
            }
        }

        public void AnswerHostKey(bool trust)
        {
            keyWaiting = false;
            lastData = DateTime.Now;
            RawSend(trust ? "yes\r" : "no\r");
        }

        private void OnClosed(string reason)
        {
            bool was = State == SessionState.Connected;
            string raw = reason;
            reason = Host.Kind == "telnet" ? ExplainTelnet(reason, tail.ToString(), was) : Explain(reason, tail.ToString(), was);
            drops++;
            NeedsInput = keyWaiting = false;
            CloseReason = reason;
            State = SessionState.Closed;
            Banner(reason == null ? L.T("connectionClosed") : L.F("connectionClosedWhy", reason));
            lock (logGate) CloseLog();
            Log.Info("Session closed: " + Host.Name + (raw == null ? "" : " (" + raw + ")"));
            Raise();
        }

        private void Raise()
        {
            Action c = Changed;
            if (c != null) c();
        }

        public void RawSend(string s)
        {
            ITransport t = transport;
            if (t == null || !t.IsOpen) return;
            t.Write(Encoding.UTF8.GetBytes(s));
        }

        public void UserSend(string s)
        {
            if (Locked) return;
            Typed = true;
            if (s.IndexOf('\r') >= 0) NeedsInput = false;
            RawSend(s);
        }

        public void Resize(int cols, int rows)
        {
            Term.Resize(cols, rows);
            ITransport t = transport;
            if (t != null) t.Resize(cols, rows);
        }

        public void SendBreak()
        {
            ITransport t = transport;
            if (t != null) t.SendBreak();
        }

        public void Disconnect()
        {
            Cut();
            NeedsInput = keyWaiting = false;
            if (State != SessionState.Closed)
            {
                CloseReason = null;
                State = SessionState.Closed;
                Log.Info("Session closed: " + Host.Name);
                Banner(L.T("connectionClosed"));
                lock (logGate) CloseLog();
            }
            Raise();
        }

        private void Cut()
        {
            ITransport t;
            lock (startGate)
            {
                NewTicket();
                drops++;
                t = transport;
                transport = null;
            }
            Drop(t);
        }

        public bool Dropped { get { return drops != busyDrops; } }

        public void Dispose()
        {
            Cut();
            lock (logGate) CloseLog();
        }

        private readonly System.Threading.SemaphoreSlim turn = new System.Threading.SemaphoreSlim(1, 1);

        public void BeginBusy(string status)
        {
            turn.Wait();
            busyDrops = drops;
            busy = true;
            Kept = Snapshot = null;
            stopRequested = false;
            Status = status;
            Raise();
        }

        public void EndBusy()
        {
            busy = false;
            Status = "";
            turn.Release();
            Raise();
        }

        public void SetStatus(string status)
        {
            Status = status;
            Raise();
        }

        public void RequestStop() { stopRequested = true; }
        public bool StopRequested { get { return stopRequested; } }

        public void BeginTranscript()
        {
            lock (logGate) { transcript.Length = 0; capture = true; }
        }

        public string EndTranscript()
        {
            lock (logGate)
            {
                capture = false;
                string r = transcript.ToString();
                transcript.Length = 0;
                return r;
            }
        }

        private void Check()
        {
            if (stopRequested) throw new StopException();
            if (busy && Dropped) throw new InvalidOperationException(CloseReason ?? L.T("notConnected"));
            if (State == SessionState.Connecting && (DateTime.Now - Started).TotalSeconds < 120) return;
            if (!IsOpen) throw new InvalidOperationException(State == SessionState.Closed && CloseReason != null ? CloseReason : L.T("notConnected"));
        }

        public string CursorLine { get { return Term.CursorLineText().TrimEnd(); } }

        public bool AtPrompt
        {
            get
            {
                string l = CursorLine;
                return Cisco.IsPrompt(l) && Term.CursorCol >= l.Length;
            }
        }

        public void WaitReady(int timeoutMs)
        {
            DateTime end = DateTime.Now.AddMilliseconds(timeoutMs), last = DateTime.Now.AddSeconds(120);
            bool nudged = false;
            while (true)
            {
                Check();
                if (NeedsInput)
                {
                    if (DateTime.Now > last) throw new TimeoutException(L.T("noPrompt"));
                    end = DateTime.Now.AddMilliseconds(timeoutMs);
                    Thread.Sleep(40);
                    continue;
                }
                if (State == SessionState.Connected && AtPrompt && (DateTime.Now - lastData).TotalMilliseconds > 250)
                {
                    if (!Cisco.NeedsEnable(CursorLine) || !Host.AutoEnable || EnableSecret.Length == 0 || enableSent > 0 || (DateTime.Now - lastData).TotalMilliseconds > 2500)
                        return;
                }
                if (!nudged && State == SessionState.Connected && (DateTime.Now - lastData).TotalMilliseconds > 1500 && !AtPrompt && !Asks(CursorLine))
                {
                    nudged = true;
                    RawSend("\x15\r");
                }
                if (DateTime.Now > end) throw new TimeoutException(L.T("noPrompt"));
                Thread.Sleep(40);
            }
        }

        private static readonly Regex YesRx = new Regex(@"[\[(]y/n[\])]\s*:?\??$", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        public Brand Brand = Brand.Cisco;
        public string Kept, Snapshot, Version = "";

        public void Prepare()
        {
            Brand b = prepared ? Brand : Brand.FromPrompt(CursorLine) ?? Brand.Cisco;
            if (b.InConfig(CursorLine)) b.Leave(this);
            if (prepared) return;
            if (b == Brand.Cisco)
            {
                Run("terminal length 0", 8000);
                Run("terminal width 512", 8000);
                Version = Run("show version", 20000);
                b = Brand.FromVersion(Version);
            }
            b = b.Refine(this);
            b.Prepare(this);
            Brand = b;
            Host.Brand = b.Id;
            string model = Catalog.ModelIn(Version, b);
            if (model.Length > 0) Host.Model = model;
            Host saved = Store.FindHost(Host.Id);
            if (saved != null) { saved.Brand = b.Id; saved.Model = Host.Model; }
            prepared = true;
        }

        public void EnsureEnable()
        {
            string l = CursorLine;
            if (!Cisco.NeedsEnable(l) || prepared && Brand is TagBrand && Brand != Brand.Procurve) return;
            string secret = EnableSecret;
            enabling = true;
            try { Enable(secret); }
            finally { enabling = false; }
        }

        private void Enable(string secret)
        {
            long start = Term.CursorAbs;
            RawSend("enable\r");
            DateTime end = DateTime.Now.AddSeconds(10);
            bool sent = false;
            while (DateTime.Now < end)
            {
                Check();
                Thread.Sleep(50);
                string cur = CursorLine;
                if (PasswordRx.IsMatch(cur) && !sent)
                {
                    if (secret.Length == 0) { RawSend("\x03"); throw new InvalidOperationException(L.T("needEnable")); }
                    sent = true;
                    enableSent++;
                    RawSend(secret + "\r");
                    continue;
                }
                if (Term.CursorAbs > start && AtPrompt && (DateTime.Now - lastData).TotalMilliseconds > 150)
                {
                    if (CursorLine.EndsWith("#")) return;
                    throw new InvalidOperationException(L.T("enableRejected"));
                }
            }
            throw new TimeoutException(L.T("noPrompt"));
        }

        public string Run(string command, int timeoutMs)
        {
            return Run(command, timeoutMs, false);
        }

        public string Run(string command, int timeoutMs, bool confirm)
        {
            Check();
            if (!command.StartsWith("show ")) Kept = null;
            long start = Term.CursorAbs;
            int delay = Store.Settings.LineDelay;
            if (delay > 0) Thread.Sleep(delay);
            RawSend(command + "\r");
            DateTime end = DateTime.Now.AddMilliseconds(timeoutMs);
            DateTime sentAt = DateTime.Now;
            while (true)
            {
                Thread.Sleep(25);
                Check();
                string cur = CursorLine;
                double idle = (DateTime.Now - lastData).TotalMilliseconds;
                if (cur.EndsWith("--More--") || cur.StartsWith("More: <space>") || cur.StartsWith("-- MORE --") || cur.EndsWith("---- More ----") || cur.StartsWith("---(more") || cur.StartsWith("More?") || cur.StartsWith("Press <SPACE> to continue"))
                {
                    RawSend(" ");
                    continue;
                }
                if (confirm && idle > 250 && (cur.EndsWith("[confirm]") || cur.EndsWith("]?") || cur.EndsWith("[yes/no]:") || YesRx.IsMatch(cur)))
                {
                    RawSend(cur.EndsWith("[yes/no]:") ? "yes\r" : YesRx.IsMatch(cur) ? "y\r" : "\r");
                    end = DateTime.Now.AddMilliseconds(timeoutMs);
                    continue;
                }
                if (Term.CursorAbs > start && AtPrompt && idle > 120 && (DateTime.Now - sentAt).TotalMilliseconds > 60)
                {
                    long stop = Term.CursorAbs;
                    string text = Term.Text(start, stop);
                    List<string> lines = Cisco.SplitLines(text);
                    int skip = 0;
                    for (int i = 0; i < lines.Count; i++)
                    {
                        if (lines[i].Contains(command.Length > 20 ? command.Substring(0, 20) : command)) { skip = i + 1; break; }
                    }
                    StringBuilder sb = new StringBuilder();
                    for (int i = skip; i < lines.Count; i++)
                    {
                        string l = lines[i].Replace("--More--", "").TrimEnd();
                        sb.Append(l).Append('\n');
                    }
                    return sb.ToString().TrimEnd('\n');
                }
                if (DateTime.Now > end) throw new TimeoutException(L.F("timeoutOn", command));
            }
        }
    }
}

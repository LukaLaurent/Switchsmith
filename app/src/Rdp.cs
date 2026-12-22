using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ComTypes = System.Runtime.InteropServices.ComTypes;

namespace Switchsmith
{
    [ComVisible(true), Guid("336D5562-EFA8-482E-8CB3-C5C0FC7A7DB6"), InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
    public interface IRdpEvents
    {
        [DispId(2)] void OnConnected();
        [DispId(3)] void OnLoginComplete();
        [DispId(4)] void OnDisconnected(int reason);
        [DispId(5)] void OnEnterFullScreenMode();
        [DispId(6)] void OnLeaveFullScreenMode();
        [DispId(10)] void OnFatalError(int code);
        [DispId(22)] void OnLogonError(int code);
    }

    [ComVisible(true), ClassInterface(ClassInterfaceType.None), ComDefaultInterface(typeof(IRdpEvents))]
    public sealed class RdpSink : IRdpEvents
    {
        internal Action<string, int> Heard;
        private void Say(string what, int code) { Action<string, int> h = Heard; if (h != null) h(what, code); }
        public void OnConnected() { Say("connected", 0); }
        public void OnLoginComplete() { Say("login", 0); }
        public void OnDisconnected(int reason) { Say("closed", reason); }
        public void OnEnterFullScreenMode() { Say("full", 0); }
        public void OnLeaveFullScreenMode() { Say("window", 0); }
        public void OnFatalError(int code) { Say("fatal", code); }
        public void OnLogonError(int code) { Say("logon", code); }
    }

    [ComImport, Guid("302D8188-0052-4807-806A-362B628F9AC5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IRdpExtended
    {
        void SetProperty([MarshalAs(UnmanagedType.BStr)] string name, [In] ref object value);
        [return: MarshalAs(UnmanagedType.Struct)]
        object GetProperty([MarshalAs(UnmanagedType.BStr)] string name);
    }

    internal sealed class RdpControl : AxHost
    {
        private static readonly string[] Ids = { "a0c63c30-f08d-4ab4-907c-34905d770c7d", "8b918b82-7985-4c24-89df-c33ad2bbfbcd", "a3bc03a0-041d-42e3-ad22-882b7865c9c5" };
        private readonly RdpSink sink = new RdpSink();
        private ComTypes.IConnectionPoint point;
        private int cookie;

        public RdpControl(string id) : base(id) { }

        public static string Available()
        {
            foreach (string id in Ids)
            {
                try
                {
                    using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey("CLSID\\{" + id + "}\\InprocServer32"))
                        if (k != null) return id;
                }
                catch { }
            }
            return null;
        }

        public Action<string, int> Heard { set { sink.Heard = value; } }

        protected override void CreateSink()
        {
            ComTypes.IConnectionPointContainer c = (ComTypes.IConnectionPointContainer)GetOcx();
            Guid g = typeof(IRdpEvents).GUID;
            c.FindConnectionPoint(ref g, out point);
            point.Advise(sink, out cookie);
        }

        protected override void DetachSink()
        {
            try { if (point != null) point.Unadvise(cookie); } catch { }
            point = null;
        }

        public object Ocx { get { return GetOcx(); } }

        public static object Get(object o, string name)
        {
            return o.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, null, CultureInfo.InvariantCulture);
        }

        public static void Set(object o, string name, object value)
        {
            o.GetType().InvokeMember(name, BindingFlags.SetProperty, null, o, new[] { value }, CultureInfo.InvariantCulture);
        }

        public static object Call(object o, string name, params object[] args)
        {
            return o.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, args, CultureInfo.InvariantCulture);
        }
    }

    internal sealed class RdpView : Pane
    {
        private readonly Session session;
        private RdpControl ax;
        private readonly Timer settle;
        private Size asked;
        private bool loggedIn, leaving, full;
        private int logonError, tries;

        public RdpView(Session session)
        {
            this.session = session;
            BackColor = Theme.T.Bg;
            settle = new Timer();
            settle.Interval = 500;
            settle.Tick += delegate { settle.Stop(); FitNow(); };
        }

        public bool Live { get { return ax != null && session.State == SessionState.Connected; } }

        public static bool Fixed(Host h, out Size size)
        {
            size = Size.Empty;
            string[] p = h.RdpSize.Split('x');
            int w, t;
            if (p.Length != 2 || !int.TryParse(p[0], out w) || !int.TryParse(p[1], out t)) return false;
            size = Even(new Size(w, t));
            return true;
        }

        private static Size Even(Size s)
        {
            return new Size(Math.Max(640, Math.Min(8192, s.Width)) & ~1, Math.Max(480, Math.Min(8192, s.Height)) & ~1);
        }

        private Size Wanted
        {
            get
            {
                Size s;
                if (Fixed(session.Host, out s)) return s;
                return Even(full ? Screen.FromControl(this).Bounds.Size : ClientSize);
            }
        }

        public void Start()
        {
            Drop();
            Host h = session.Host;
            loggedIn = leaving = full = false;
            logonError = tries = 0;
            session.SetState(SessionState.Connecting, null);
            try
            {
                string id = RdpControl.Available();
                if (id == null) throw new InvalidOperationException(L.T("noRdp"));
                if (h.Address.Trim().Length == 0) throw new InvalidOperationException(L.T("noAddress"));
                ax = new RdpControl(id);
                ax.Dock = DockStyle.Fill;
                ax.Heard = Heard;
                Controls.Add(ax);
                MainForm.Instance.PlaceDeck();
                ax.CreateControl();
                if (ax.Ocx == null && ax.Handle == IntPtr.Zero) throw new InvalidOperationException(L.T("noRdp"));
                object o = ax.Ocx;
                string user = h.Username.Trim(), domain = "";
                int slash = user.IndexOf('\\');
                if (slash > 0) { domain = user.Substring(0, slash); user = user.Substring(slash + 1); }
                RdpControl.Set(o, "Server", h.Address.Trim());
                RdpControl.Set(o, "UserName", user);
                RdpControl.Set(o, "Domain", domain);
                RdpControl.Set(o, "ColorDepth", 32);
                asked = Wanted;
                RdpControl.Set(o, "DesktopWidth", asked.Width);
                RdpControl.Set(o, "DesktopHeight", asked.Height);
                RdpControl.Set(o, "FullScreenTitle", h.Name);
                object a = RdpControl.Get(o, "AdvancedSettings9");
                RdpControl.Set(a, "RDPPort", h.Port);
                RdpControl.Set(a, "EnableCredSspSupport", h.RdpNla);
                RdpControl.Set(a, "AuthenticationLevel", h.RdpWarn ? 2 : 0);
                RdpControl.Set(a, "RedirectClipboard", h.RdpClipboard);
                RdpControl.Set(a, "RedirectDrives", h.RdpDrives);
                RdpControl.Set(a, "RedirectPrinters", h.RdpPrinters);
                RdpControl.Set(a, "RedirectSmartCards", false);
                RdpControl.Set(a, "ConnectToAdministerServer", h.RdpAdmin);
                RdpControl.Set(a, "SmartSizing", true);
                RdpControl.Set(a, "EnableAutoReconnect", true);
                RdpControl.Set(a, "MaxReconnectAttempts", 5);
                RdpControl.Set(a, "GrabFocusOnConnect", false);
                RdpControl.Set(a, "DisplayConnectionBar", true);
                RdpControl.Set(a, "PinConnectionBar", false);
                RdpControl.Set(a, "ContainerHandledFullScreen", 0);
                Optional(delegate { RdpControl.Set(RdpControl.Get(o, "SecuredSettings3"), "AudioRedirectionMode", h.RdpSound == "there" ? 1 : h.RdpSound == "off" ? 2 : 0); });
                Optional(delegate { RdpControl.Set(RdpControl.Get(o, "SecuredSettings3"), "KeyboardHookMode", 2); });
                Optional(delegate { Extended(o, "DesktopScaleFactor", Scale100); Extended(o, "DeviceScaleFactor", (uint)100); });
                string pw = Secret.Reveal(h.Password);
                if (pw.Length > 0) RdpControl.Set(a, "ClearTextPassword", pw);
                RdpControl.Call(o, "Connect");
                Log.Info("Remote desktop opened: " + h.Name + " (" + h.Target + ")");
            }
            catch (Exception ex)
            {
                Exception real = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                Log.Error("Remote desktop " + h.Name + ": " + real.Message);
                session.SetState(SessionState.Closed, real.Message);
                Drop();
            }
        }

        private static uint Scale100 { get { return (uint)Math.Max(100, Math.Min(500, (int)Math.Round(Ui.Sc * 100))); } }

        private static void Optional(Action a)
        {
            try { a(); } catch (Exception ex) { Log.Info("Remote desktop option: " + (ex.InnerException ?? ex).Message); }
        }

        private static void Extended(object o, string name, uint value)
        {
            object v = value;
            ((IRdpExtended)o).SetProperty(name, ref v);
        }

        private void Heard(string what, int code)
        {
            if (IsDisposed || !IsHandleCreated) return;
            BeginInvoke((Action)delegate { if (!IsDisposed) React(what, code); });
        }

        private void React(string what, int code)
        {
            if (what == "connected") session.SetState(SessionState.Connected, null);
            else if (what == "login")
            {
                loggedIn = true;
                session.Host.LastConnected = DateTime.Now;
                if (session.Host.RdpFull) GoFull();
                else FitNow();
            }
            else if (what == "logon") logonError = code;
            else if (what == "full" || what == "window")
            {
                full = what == "full";
                settle.Stop();
                settle.Start();
            }
            else if (what == "fatal") Finish(L.F("rdpFatal", code));
            else if (what == "closed") Finish(leaving ? null : Reason(code));
        }

        private string Reason(int code)
        {
            int extended = 0;
            object o = null;
            try { o = ax.Ocx; extended = Convert.ToInt32(RdpControl.Get(o, "ExtendedDisconnectReason"), CultureInfo.InvariantCulture); } catch { }
            Log.Info("Remote desktop " + session.Host.Name + " ended: " + code + " " + extended + " " + logonError);
            if (code == 1 || code == 2 || extended == 11 || extended == 12) return null;
            if (code == 3 && loggedIn && extended == 0) return null;
            string text = "";
            try { text = Convert.ToString(RdpControl.Call(o, "GetErrorDescription", (uint)code, (uint)extended)); } catch { }
            return text.Trim().Length > 0 ? text.Trim() : L.F("rdpFailed", code);
        }

        private void Finish(string reason)
        {
            if (session.State == SessionState.Closed) return;
            session.SetState(SessionState.Closed, reason);
            BeginInvoke((Action)Drop);
        }

        private void Drop()
        {
            settle.Stop();
            RdpControl old = ax;
            ax = null;
            if (old == null) return;
            old.Heard = null;
            Controls.Remove(old);
            try { old.Dispose(); } catch (Exception ex) { Log.Info("Remote desktop cleanup: " + ex.Message); }
        }

        public void Stop()
        {
            leaving = true;
            try { if (ax != null) RdpControl.Call(ax.Ocx, "Disconnect"); } catch { }
            if (session.State != SessionState.Closed) session.SetState(SessionState.Closed, null);
            Drop();
        }

        public bool IsFull { get { return full && Live && Convert.ToBoolean(RdpControl.Get(ax.Ocx, "FullScreen")); } }

        public void LeaveFull() { if (Live) RdpControl.Set(ax.Ocx, "FullScreen", false); }

        public void GoFull()
        {
            if (!Live) return;
            try
            {
                Size s;
                if (!Fixed(session.Host, out s)) { full = true; FitNow(); }
                RdpControl.Set(ax.Ocx, "FullScreen", true);
            }
            catch (Exception ex) { full = false; Log.Warn("Remote desktop full screen: " + (ex.InnerException ?? ex).Message); }
        }

        public void TakeFocus()
        {
            if (Live && Visible) ax.Focus();
        }

        private void FitNow()
        {
            if (!Live || !loggedIn) return;
            Size s = Wanted;
            if (s == asked || ClientSize.Width < 50) return;
            try
            {
                RdpControl.Call(ax.Ocx, "UpdateSessionDisplaySettings", (uint)s.Width, (uint)s.Height, (uint)0, (uint)0, (uint)0, Scale100, (uint)100);
                asked = s;
                tries = 0;
            }
            catch (Exception ex)
            {
                if (++tries < 6) { settle.Stop(); settle.Start(); return; }
                asked = s;
                tries = 0;
                Log.Info("Remote desktop size: " + (ex.InnerException ?? ex).Message);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (settle == null || !Live || full) return;
            settle.Stop();
            settle.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { Drop(); settle.Dispose(); }
            base.Dispose(disposing);
        }
    }

    internal sealed class RdpDeck : Pane
    {
        private readonly Dictionary<Session, RdpView> views = new Dictionary<Session, RdpView>();

        public RdpDeck() { Visible = false; }

        public RdpView For(Session s)
        {
            RdpView v;
            if (views.TryGetValue(s, out v)) return v;
            v = new RdpView(s);
            v.Visible = false;
            v.Bounds = new Rectangle(0, 0, Math.Max(640, Width), Math.Max(480, Height));
            views[s] = v;
            Controls.Add(v);
            v.CreateControl();
            return v;
        }

        public void Close(Session s)
        {
            RdpView v;
            if (!views.TryGetValue(s, out v)) return;
            views.Remove(s);
            v.Stop();
            Controls.Remove(v);
            v.Dispose();
        }

        public void Show(Session s, Rectangle r)
        {
            bool on = s != null && s.State != SessionState.Closed && r.Width > 0 && r.Height > 0;
            if (!on) { if (Visible) Visible = false; return; }
            if (Bounds != r) Bounds = r;
            RdpView v = For(s);
            Size z = ClientSize;
            if (v.Bounds.Size != z || v.Left != 0) v.Bounds = new Rectangle(Point.Empty, z);
            foreach (RdpView x in views.Values) if (x.Visible != (x == v)) x.Visible = x == v;
            if (!Visible) Visible = true;
        }
    }
}

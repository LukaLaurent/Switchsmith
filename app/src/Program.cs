using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Switchsmith")]
[assembly: AssemblyVersion("1.8.0.0")]

namespace Switchsmith
{
    public static class Program
    {
        private static readonly string Id = "Local\\Switchsmith-6c1e2f94" + (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("SWITCHSMITH_HOME")) ? "" : "-test");
        internal static string Script;
        internal static string Root;
        internal static bool IsExe;
        internal static string PackageFamily;
        internal static Action<MainForm> Ready = null;

        internal static bool Packaged { get { return PackageFamily != null; } }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern int GetCurrentPackageFamilyName(ref uint length, StringBuilder name);

        private static string FindPackage()
        {
            try
            {
                uint len = 256;
                StringBuilder sb = new StringBuilder((int)len);
                return GetCurrentPackageFamilyName(ref len, sb) == 0 && sb.Length > 0 ? sb.ToString() : null;
            }
            catch { return null; }
        }

        public static int RunFromExe(string exe, string[] args)
        {
            IsExe = true;
            PackageFamily = FindPackage();
            string home = Environment.GetEnvironmentVariable("SWITCHSMITH_HOME");
            if (Packaged) home = Path.Combine(Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages"), PackageFamily), "LocalState");
            try { return Run(exe, args, Path.GetDirectoryName(exe), home); }
            finally { CloseSplash(); }
        }

        private static void Migrate()
        {
            try
            {
                string to = DataDir;
                if (File.Exists(Path.Combine(to, "hosts.json")) || File.Exists(Path.Combine(to, "templates.json"))) return;
                string programs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs");
                string from = null;
                foreach (string name in Packaged ? new[] { "Switchsmith", "SwitchDeck" } : new[] { "SwitchDeck" })
                {
                    string d = Path.Combine(Path.Combine(programs, name), "data");
                    if (string.Equals(Path.GetFullPath(d).TrimEnd('\\'), Path.GetFullPath(to).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) continue;
                    if (File.Exists(Path.Combine(d, "hosts.json")) || File.Exists(Path.Combine(d, "templates.json"))) { from = d; break; }
                }
                if (from == null) return;
                Directory.CreateDirectory(to);
                foreach (string f in Directory.GetFiles(from))
                {
                    string n = Path.GetFileName(f);
                    if (n.EndsWith(".tmp") || n.Contains(".broken-")) continue;
                    File.Copy(f, Path.Combine(to, n), false);
                }
                Log.Info("Switches and templates copied from " + from);
            }
            catch (Exception ex) { Log.Warn("Migrate: " + ex.Message); }
        }
        internal static bool Rendering;

        public static string Version
        {
            get { Version v = typeof(Program).Assembly.GetName().Version; return v.Major + "." + v.Minor + "." + v.Build; }
        }

        internal static string DataDir { get { return Path.Combine(Root, "data"); } }
        internal static string LogsDir { get { return Path.Combine(Root, "logs"); } }
        internal static string AssetsDir { get { return Path.Combine(AppRoot, "assets"); } }
        internal static string AppRoot;

        private static Form splash;

        public static void CloseSplash()
        {
            Form f = splash;
            splash = null;
            if (f == null) return;
            try { f.Close(); f.Dispose(); } catch { }
        }

        public static int RunFromScript(string scriptPath, string[] args)
        {
            return RunFromScript(scriptPath, args, null);
        }

        public static int RunFromScript(string scriptPath, string[] args, object splashForm)
        {
            object o = splashForm;
            if (o != null && !(o is Form))
            {
                PropertyInfo pi = o.GetType().GetProperty("BaseObject");
                if (pi != null) o = pi.GetValue(o, null);
            }
            splash = o as Form;
            try { return Run(scriptPath, args); }
            finally { CloseSplash(); }
        }

        internal static bool Uninstalling;
        private static bool telling;
        private static string told;
        private static DateTime toldAt;

        private static void Finish(bool uninstall)
        {
            if (!uninstall)
            {
                try { Sessions.CloseAll(); } catch { }
                Log.Info("Switchsmith closed");
                return;
            }
            using (SplashForm sp = new SplashForm(L.T("uninstalling")))
            {
                sp.Show();
                sp.Refresh();
                DateTime start = DateTime.Now;
                Thread t = new Thread(delegate()
                {
                    try { Sessions.CloseAll(); } catch { }
                    try { Install.Uninstall(); } catch (Exception ex) { Log.Error("Uninstall: " + ex.Message); }
                });
                t.IsBackground = true;
                t.Start();
                while (t.IsAlive || (DateTime.Now - start).TotalMilliseconds < 900)
                {
                    Application.DoEvents();
                    Thread.Sleep(15);
                }
                sp.Close();
            }
            Log.Info("Switchsmith uninstalled");
        }

        private static int Run(string scriptPath, string[] args)
        {
            return Run(scriptPath, args, Path.GetDirectoryName(Path.GetDirectoryName(scriptPath)), Environment.GetEnvironmentVariable("SWITCHSMITH_HOME"));
        }

        private static int Run(string scriptPath, string[] args, string appRoot, string home)
        {
            Script = scriptPath;
            AppRoot = appRoot;
            Root = string.IsNullOrEmpty(home) ? AppRoot : home;
            try { Native.SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { }

            List<string> a = new List<string>(args ?? new string[0]);
            int si = a.IndexOf("--store-images");
            if (si >= 0 && si + 1 < a.Count) { Install.WriteStoreImages(a[si + 1]); return 0; }
            if (Packaged || string.IsNullOrEmpty(home)) Migrate();
            if (a.Contains("--exit")) { Signal(Id + "-exit"); return 0; }
            int wa = a.IndexOf("--write-assets");
            if (wa >= 0 && wa + 1 < a.Count) { Install.WriteAssets(a[wa + 1]); return 0; }
            int test = a.IndexOf("--selftest");
            if (test >= 0) return SelfTest.Run(test + 1 < a.Count ? a[test + 1] : null);
            int sshi = a.IndexOf("--sshtest");
            if (sshi >= 0 && sshi + 1 < a.Count) return SelfTest.SshTest(int.Parse(a[sshi + 1]));
            if (a.Contains("--demo-shell")) return DemoShell(a);
            Fonts.Load(Path.Combine(AssetsDir, "fonts"));
            Store.Load();
            L.Lang = Store.Settings.Language;
            Theme.Apply(Store.Settings.Theme, Store.Settings.TermTheme);
            int render = a.IndexOf("--render-ui");
            if (render >= 0 && render + 1 < a.Count) { DevRender.Run(a[render + 1], a); return 0; }

            bool created;
            using (Mutex mutex = new Mutex(true, Id, out created))
            {
                if (a.Contains("--uninstall"))
                {
                    if (!created)
                    {
                        Signal(Id + "-exit");
                        try { created = mutex.WaitOne(20000); }
                        catch (AbandonedMutexException) { created = true; }
                    }
                    try { Application.EnableVisualStyles(); } catch { }
                    CloseSplash();
                    if (!Dialogs.Ask(null, L.T("uninstallTitle"), Install.UninstallText(), L.T("uninstall"), L.T("cancel"), "delete", true)) return 0;
                    Finish(true);
                    return 0;
                }
                if (!created && a.Contains("--wait"))
                {
                    try { created = mutex.WaitOne(20000); }
                    catch (AbandonedMutexException) { created = true; }
                }
                if (!created)
                {
                    CloseSplash();
                    Signal(Id + "-show");
                    return 0;
                }
                try { Application.EnableVisualStyles(); } catch { }
                try { Application.SetCompatibleTextRenderingDefault(false); } catch { }
                try { Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException); } catch { }
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    Log.Error("Unhandled: " + e.Exception);
                    if (telling || (e.Exception.Message == told && (DateTime.Now - toldAt).TotalMinutes < 5)) return;
                    telling = true;
                    told = e.Exception.Message;
                    try { Dialogs.Problem(MainForm.Instance, L.T("oops"), told); } catch { }
                    toldAt = DateTime.Now;
                    telling = false;
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) { Log.Error("Fatal: " + e.ExceptionObject); };
                Log.Info("Switchsmith " + Version + " started");

                using (EventWaitHandle show = new EventWaitHandle(false, EventResetMode.AutoReset, Id + "-show"))
                using (EventWaitHandle exit = new EventWaitHandle(false, EventResetMode.AutoReset, Id + "-exit"))
                {
                    if (!Packaged && Install.NeedsWelcome)
                    {
                        string launched = null;
                        using (WelcomeForm w = new WelcomeForm())
                        {
                            CloseSplash();
                            w.ShowDialog();
                            launched = w.InstalledScript;
                        }
                        if (launched != null)
                        {
                            mutex.ReleaseMutex();
                            Install.Launch(launched);
                            return 0;
                        }
                    }
                    else if (!Packaged) Install.Refresh();
                    MainForm form = new MainForm(0);
                    if (Store.Restored) form.Shown += delegate { form.Notify(L.T("restoredCopy"), "warn"); };
                    form.Shown += delegate { CloseSplash(); if (Ready != null) Ready(form); };
                    Thread watcher = new Thread(delegate()
                    {
                        try
                        {
                            WaitHandle[] handles = { show, exit };
                            while (true)
                            {
                                int i = WaitHandle.WaitAny(handles);
                                if (form.IsDisposed) return;
                                if (i == 0) form.BeginInvoke((Action)delegate
                                {
                                    if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
                                    form.Activate();
                                    Native.SetForegroundWindow(form.Handle);
                                });
                                else { form.BeginInvoke((Action)delegate { Program.Rendering = true; form.Close(); }); return; }
                            }
                        }
                        catch { }
                    });
                    watcher.IsBackground = true;
                    watcher.Start();
                    Application.Run(form);
                }
                Finish(Uninstalling);
                try { mutex.ReleaseMutex(); } catch { }
            }
            return 0;
        }

        private static int DemoShell(List<string> a)
        {
            Store.Settings = new Settings();
            int mi = a.IndexOf("--model");
            string model = mi >= 0 && mi + 1 < a.Count ? a[mi + 1] : "C9300-48P";
            DemoSwitch d = new DemoSwitch("shell-" + model, model, "cisco");
            Stream stdout = Console.OpenStandardOutput();
            object gate = new object();
            d.Output = delegate(string s)
            {
                byte[] b = Encoding.ASCII.GetBytes(s);
                lock (gate) { stdout.Write(b, 0, b.Length); stdout.Flush(); }
            };
            bool quit = false;
            d.Quit = delegate { quit = true; };
            d.Boot();
            Stream stdin = Console.OpenStandardInput();
            byte[] buf = new byte[1024];
            while (!quit)
            {
                int n = stdin.Read(buf, 0, buf.Length);
                if (n <= 0) break;
                for (int i = 0; i < n && !quit; i++) d.Key((char)buf[i]);
            }
            return 0;
        }

        private static void Signal(string name)
        {
            try { Native.AllowSetForegroundWindow(-1); } catch { }
            try
            {
                using (EventWaitHandle ev = EventWaitHandle.OpenExisting(name)) ev.Set();
            }
            catch { }
        }
    }

    internal static class Log
    {
        private static readonly object gate = new object();

        public static void Info(string message) { Write("INFO", message); }
        public static void Warn(string message) { Write("WARN", message); }
        public static void Error(string message) { Write("ERROR", message); }

        private static string current;

        private static void Prune()
        {
            try
            {
                DateTime limit = DateTime.Now.Date.AddDays(-13);
                foreach (string f in Directory.GetFiles(Program.LogsDir, "Switchsmith*.log"))
                {
                    string n = Path.GetFileNameWithoutExtension(f);
                    DateTime d = DateTime.MinValue;
                    bool dated = n.Length == 21 && DateTime.TryParseExact(n.Substring(11), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out d);
                    if (dated ? d < limit : File.GetLastWriteTime(f) < limit) File.Delete(f);
                }
            }
            catch { }
        }

        private static void Write(string level, string message)
        {
            try
            {
                lock (gate)
                {
                    if (Program.Root == null) return;
                    Directory.CreateDirectory(Program.LogsDir);
                    string path = Path.Combine(Program.LogsDir, "Switchsmith-" + DateTime.Now.ToString("yyyy-MM-dd") + ".log");
                    if (path != current) { current = path; Prune(); }
                    File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + level + " " + message + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch { }
        }
    }

    internal static class Samples
    {
        public static void AddHosts()
        {
            Host a = new Host();
            a.Name = "Lab Core 9300";
            a.Kind = "demo";
            a.DemoModel = "C9300-48P";
            a.Password = Secret.Protect("cisco");
            Store.Hosts.Add(a);
            Host b = new Host();
            b.Name = "Lab Floor 2960X";
            b.Kind = "demo";
            b.DemoModel = "WS-C2960X-24PS-L";
            b.Password = Secret.Protect("cisco");
            Store.Hosts.Add(b);
            AddC9200();
        }

        public static void AddC9200()
        {
            Host a = new Host();
            a.Name = "Lab Access 9200L";
            a.Kind = "demo";
            a.DemoModel = "C9200L-48P-4X";
            a.Password = Secret.Protect("cisco");
            Store.Hosts.Add(a);
            Host b = new Host();
            b.Name = "Lab Stack 9200L";
            b.Kind = "demo";
            b.DemoModel = "C9200L-48P-4X-STACK";
            b.Password = Secret.Protect("cisco");
            Store.Hosts.Add(b);
        }

        public static void AddTemplates()
        {
            Add("Wifi-Hotspot", L.T("sampleWifi"), 0, "wifi",
                "description {{description}}\nswitchport mode trunk\nswitchport trunk allowed vlan {{vlan}}\nspanning-tree portfast trunk\nno shutdown",
                new[] { "description", "Wifi-Hotspot", "vlan", "2" }, false).Ask.Add("description");
            Add("Printer", L.T("samplePrinter"), 3, "print",
                "description Printer {{port}}\nswitchport mode access\nswitchport access vlan {{vlan}}\nspanning-tree portfast\nno shutdown",
                new[] { "vlan", "30" }, true);
            Template vlan = Add("New-VLAN", L.T("sampleVlan"), 1, "lan",
                "configure terminal\nvlan {{vlan}}\nname {{name}}\nend",
                new[] { "vlan", "20", "name", "Office" }, false);
            vlan.ForSwitch = true;
            vlan.Ask.Add("vlan");
            vlan.Ask.Add("name");
        }

        private static Template Add(string name, string desc, int color, string icon, string body, string[] defaults, bool reset)
        {
            Template t = new Template();
            t.Name = name;
            t.Description = desc;
            t.Color = color;
            t.Icon = icon;
            t.Body = body;
            t.ResetFirst = reset;
            for (int i = 0; i + 1 < defaults.Length; i += 2) t.Defaults[defaults[i]] = defaults[i + 1];
            Store.Templates.Add(t);
            return t;
        }
    }
}

using System;
using System.Diagnostics;
using System.Threading;
using Windows.Foundation;
using Windows.Services.Store;

namespace Switchsmith
{
    internal static class StoreUpdate
    {
        public static void Check(MainForm form)
        {
            if (!Program.Packaged) return;
            Thread t = new Thread(delegate()
            {
                try
                {
                    Thread.Sleep(1500);
                    StoreContext ctx = StoreContext.GetDefault();
                    var op = ctx.GetAppAndOptionalStorePackageUpdatesAsync();
                    DateTime end = DateTime.Now.AddSeconds(60);
                    while (op.Status == AsyncStatus.Started && DateTime.Now < end) Thread.Sleep(200);
                    if (op.Status != AsyncStatus.Completed) { Log.Info("Store update check: " + op.Status); return; }
                    int count = op.GetResults().Count;
                    Log.Info("Store updates: " + count);
                    if (count == 0 || form.IsDisposed) return;
                    form.BeginInvoke((Action)delegate { Offer(form); });
                }
                catch (Exception e) { Log.Info("Store update check: " + e.Message); }
            });
            t.IsBackground = true;
            t.Start();
        }

        public static void Offer(MainForm form)
        {
            if (!Dialogs.Ask(form, L.T("updateTitle"), L.T("updateText"), L.T("updateNow"), L.T("later"), "download", false)) return;
            try { Process.Start("ms-windows-store://pdp/?ProductId=9NPR7KD8WMZ4"); } catch (Exception e) { Log.Info("Store link: " + e.Message); }
        }
    }
}

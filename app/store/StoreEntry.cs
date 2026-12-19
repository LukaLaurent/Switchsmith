using System;

namespace SwitchDeck
{
    internal static class Entry
    {
        [STAThread]
        private static int Main(string[] args)
        {
            return Program.RunFromExe(typeof(Entry).Assembly.Location, args);
        }
    }
}

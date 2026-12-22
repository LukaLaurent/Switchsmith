using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace Switchsmith
{
    internal static class Vault
    {
        private const int Rounds = 200000;

        private static byte[] Keys(string password, byte[] salt)
        {
            using (Rfc2898DeriveBytes d = new Rfc2898DeriveBytes(Encoding.UTF8.GetBytes(password), salt, Rounds, HashAlgorithmName.SHA256)) return d.GetBytes(64);
        }

        public static string Seal(string text, string password)
        {
            byte[] salt = new byte[16], iv = new byte[16];
            using (RandomNumberGenerator r = RandomNumberGenerator.Create()) { r.GetBytes(salt); r.GetBytes(iv); }
            byte[] keys = Keys(password, salt), key = new byte[32], sign = new byte[32];
            Buffer.BlockCopy(keys, 0, key, 0, 32);
            Buffer.BlockCopy(keys, 32, sign, 0, 32);
            List<byte> all = new List<byte>();
            all.AddRange(salt);
            all.AddRange(iv);
            using (Aes aes = Aes.Create())
            {
                aes.Key = key;
                aes.IV = iv;
                byte[] data = Encoding.UTF8.GetBytes(text);
                using (ICryptoTransform t = aes.CreateEncryptor()) all.AddRange(t.TransformFinalBlock(data, 0, data.Length));
            }
            using (HMACSHA256 h = new HMACSHA256(sign)) all.AddRange(h.ComputeHash(all.ToArray()));
            return Convert.ToBase64String(all.ToArray());
        }

        public static string Open(string box, string password)
        {
            try
            {
                byte[] all = Convert.FromBase64String(box);
                if (all.Length < 80) return null;
                byte[] salt = new byte[16], iv = new byte[16], key = new byte[32], sign = new byte[32];
                Buffer.BlockCopy(all, 0, salt, 0, 16);
                Buffer.BlockCopy(all, 16, iv, 0, 16);
                byte[] keys = Keys(password, salt);
                Buffer.BlockCopy(keys, 0, key, 0, 32);
                Buffer.BlockCopy(keys, 32, sign, 0, 32);
                using (HMACSHA256 h = new HMACSHA256(sign))
                {
                    byte[] want = h.ComputeHash(all, 0, all.Length - 32);
                    int diff = 0;
                    for (int i = 0; i < 32; i++) diff |= want[i] ^ all[all.Length - 32 + i];
                    if (diff != 0) return null;
                }
                using (Aes aes = Aes.Create())
                {
                    aes.Key = key;
                    aes.IV = iv;
                    using (ICryptoTransform t = aes.CreateDecryptor()) return Encoding.UTF8.GetString(t.TransformFinalBlock(all, 32, all.Length - 64));
                }
            }
            catch (FormatException) { return null; }
            catch (CryptographicException) { return null; }
        }
    }

    internal sealed class ExportForm : DialogForm
    {
        private readonly Check with;
        private readonly TextField first, second;
        private readonly Label firstLabel, secondLabel, hint, problem;
        public bool WithPasswords;
        public string FilePassword = "";

        public ExportForm(int count) : base(L.F("exportTitle", count), "upload", 520, 400)
        {
            int x = Ui.D(24), w = Ui.D(472), half = (w - Ui.D(16)) / 2;
            with = new Check(L.T("withPasswords"), false);
            with.Location = new Point(x, Ui.D(20));
            with.Changed += delegate { Arrange(); };
            Body.Controls.Add(with);
            firstLabel = AddLabel(Body, L.T("filePassword"), x, Ui.D(62), half, true);
            first = new TextField("", null, "key", true, false);
            first.Bounds = new Rectangle(x, Ui.D(88), half, Ui.D(40));
            Body.Controls.Add(first);
            secondLabel = AddLabel(Body, L.T("filePasswordAgain"), x + half + Ui.D(16), Ui.D(62), half, true);
            second = new TextField("", null, "key", true, false);
            second.Bounds = new Rectangle(x + half + Ui.D(16), Ui.D(88), half, Ui.D(40));
            Body.Controls.Add(second);
            hint = AddLabel(Body, L.T("filePasswordHint"), x, Ui.D(138), w, false);
            problem = AddLabel(Body, L.T("filePasswordDiffer"), x, hint.Bottom + Ui.D(8), w, false);
            problem.ForeColor = Theme.P.Danger;
            first.Changed += delegate { problem.Visible = false; };
            second.Changed += delegate { problem.Visible = false; };
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            AddButton(L.T("exportGo"), "upload", BtnKind.Primary, delegate { Accept(); });
            Arrange();
        }

        private void Arrange()
        {
            foreach (Control c in new Control[] { firstLabel, first, secondLabel, second, hint }) c.Visible = with.Checked;
            problem.Visible = false;
            Height = HeaderH + FooterH + (with.Checked ? problem.Bottom : with.Bottom) + Ui.D(14);
        }

        public void Choose(bool on) { with.Checked = on; Arrange(); }

        private void Accept()
        {
            if (with.Checked)
            {
                if (first.Text != second.Text) { problem.Visible = true; return; }
                if (first.Text.Length == 0 && !Dialogs.Ask(this, L.T("exportOpenTitle"), L.T("exportOpenText"), L.T("exportAnyway"), L.T("cancel"), "warning", true)) return;
                FilePassword = first.Text;
            }
            WithPasswords = with.Checked;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    internal sealed class UnlockForm : DialogForm
    {
        private readonly TextField field;

        public UnlockForm(SwitchFile file) : base(L.T("unlockTitle"), "key", 500, 280)
        {
            Label text = AddLabel(Body, L.T("unlockText"), Ui.D(24), Ui.D(20), Ui.D(452), false);
            field = new TextField("", null, "key", true, false);
            field.Bounds = new Rectangle(Ui.D(24), text.Bottom + Ui.D(8), Ui.D(452), Ui.D(40));
            Body.Controls.Add(field);
            Label bad = AddLabel(Body, L.T("unlockBad"), Ui.D(24), field.Bottom + Ui.D(8), Ui.D(452), false);
            bad.ForeColor = Theme.P.Danger;
            bad.Visible = false;
            Height = HeaderH + FooterH + bad.Bottom + Ui.D(10);
            EventHandler go = delegate
            {
                if (file.Unlock(field.Text)) { DialogResult = DialogResult.OK; Close(); return; }
                bad.Visible = true;
                field.Error = true;
                field.Invalidate();
            };
            field.Submit += go;
            AddButton(L.T("cancel"), null, BtnKind.Ghost, DialogResult.Cancel);
            AddButton(L.T("unlockSkip"), null, BtnKind.Secondary, DialogResult.OK);
            AddButton(L.T("importWord"), "download", BtnKind.Primary, go);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            field.Box.Focus();
        }
    }

    internal sealed class AdvancedForm : DialogForm
    {
        private readonly List<Action> save = new List<Action>();
        private readonly int half = Ui.D(278);
        private TextField keyFile;
        private Label keyBad;
        private int y = Ui.D(20);

        public AdvancedForm(Host h, string kind) : base(L.T("advancedTitle"), "tune", 620, 600)
        {
            if (kind == "rdp") Remote(h);
            else
            {
                Flag("autoEnable", h.AutoEnable, delegate(bool v) { h.AutoEnable = v; });
                TextField enable = new TextField(Secret.Reveal(h.Enable), L.T("phSame"), "key", true, false);
                Place(0, "fieldEnable", enable);
                save.Add(delegate { h.Enable = Secret.Protect(enable.Text); });
                if (kind == "ssh") Ssh2(h); else if (kind == "telnet") Telnet(h); else Serial(h);
            }
            Height = HeaderH + FooterH + y + Ui.D(8);
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            AddButton(L.T("save"), "check", BtnKind.Primary, delegate { Accept(); });
        }

        private void Accept()
        {
            if (keyFile != null && keyFile.Text.Trim().Length > 0 && !File.Exists(keyFile.Text.Trim().Trim('"')))
            {
                keyFile.Error = true;
                keyFile.Invalidate();
                keyBad.Text = L.T("fieldKeyFile") + "   " + L.T("keyMissing");
                keyBad.ForeColor = Theme.P.Danger;
                return;
            }
            foreach (Action a in save) a();
            DialogResult = DialogResult.OK;
            Close();
        }

        private Label Place(int column, string label, Control c)
        {
            int x = Ui.D(24) + column * (half + Ui.D(16));
            Label l = AddLabel(Body, L.T(label), x, y, half, true);
            c.Bounds = new Rectangle(x, y + Ui.D(26), half, Ui.D(40));
            Body.Controls.Add(c);
            return l;
        }

        private void Next() { y += Ui.D(80); }

        private void Flag(string label, bool value, Action<bool> keep)
        {
            Check c = new Check(L.T(label), value);
            c.Location = new Point(Ui.D(24), y);
            Body.Controls.Add(c);
            save.Add(delegate { keep(c.Checked); });
            y += Ui.D(38);
        }

        private void Pick(int column, string label, string value, Action<string> keep, params string[] pairs)
        {
            Dropdown d = new Dropdown();
            for (int i = 0; i + 1 < pairs.Length; i += 2) d.Items.Add(new DropItem(pairs[i + 1], pairs[i]));
            d.SelectValue(value);
            if (d.SelectedIndex < 0) d.SelectedIndex = 0;
            Place(column, label, d);
            save.Add(delegate { keep(d.Value as string ?? ""); });
        }

        private static string[] Algorithms(string what)
        {
            List<string> l = new List<string> { "", L.T("automatic") };
            foreach (string s in Ssh.Choices(what)) { l.Add(s); l.Add(s); }
            return l.ToArray();
        }

        private static string[] Seconds(bool canBeOff, int current, params int[] values)
        {
            List<string> l = new List<string>();
            if (canBeOff) { l.Add("0"); l.Add(L.T("off")); }
            List<int> all = new List<int>(values);
            if (current > 0 && !all.Contains(current)) { all.Add(current); all.Sort(); }
            foreach (int v in all) { l.Add(v.ToString()); l.Add(L.F("seconds", v)); }
            return l.ToArray();
        }

        private void Ssh2(Host h)
        {
            keyFile = new TextField(h.KeyFile, L.T("phKeyFile"), null, false, false);
            keyBad = Place(1, "fieldKeyFile", keyFile);
            Btn browse = new Btn(null, "folder", BtnKind.Secondary, delegate
            {
                using (OpenFileDialog d = new OpenFileDialog())
                {
                    d.Filter = L.T("allFiles") + " (*.*)|*.*";
                    string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".ssh");
                    if (Directory.Exists(dir)) d.InitialDirectory = dir;
                    if (d.ShowDialog(this) == DialogResult.OK) keyFile.Text = d.FileName;
                }
            });
            browse.Tip = L.T("browse");
            browse.Size = new Size(Ui.D(40), Ui.D(40));
            keyFile.Width = half - Ui.D(46);
            browse.Location = new Point(keyFile.Right + Ui.D(6), keyFile.Top);
            Body.Controls.Add(browse);
            save.Add(delegate { h.KeyFile = keyFile.Text.Trim().Trim('"'); });
            Next();
            Pick(0, "fieldKex", h.Kex, delegate(string v) { h.Kex = v; }, Algorithms("kex"));
            Pick(1, "fieldMac", h.Mac, delegate(string v) { h.Mac = v; }, Algorithms("mac"));
            Next();
            Pick(0, "fieldCipher", h.Cipher, delegate(string v) { h.Cipher = v; }, Algorithms("cipher"));
            Pick(1, "fieldHostKey", h.HostKey, delegate(string v) { h.HostKey = v; }, Algorithms("key"));
            Next();
            Label note = AddLabel(Body, L.T("sshNote"), Ui.D(24), y - Ui.D(6), Ui.D(572), false);
            y = note.Bottom + Ui.D(14);
            Times(h);
            Flag("compression", h.Compression, delegate(bool v) { h.Compression = v; });
        }

        private void Times(Host h)
        {
            Pick(0, "fieldTimeout", h.Timeout.ToString(), delegate(string v) { h.Timeout = int.Parse(v); }, Seconds(false, h.Timeout, 5, 12, 30, 60));
            Pick(1, "fieldAlive", h.KeepAlive.ToString(), delegate(string v) { h.KeepAlive = int.Parse(v); }, Seconds(true, h.KeepAlive, 10, 30, 60, 300));
            Next();
        }

        private void Telnet(Host h)
        {
            Next();
            Times(h);
            Flag("rawTcp", h.Raw, delegate(bool v) { h.Raw = v; });
            Label note = AddLabel(Body, L.T("rawNote"), Ui.D(24), y - Ui.D(6), Ui.D(572), false);
            y = note.Bottom + Ui.D(14);
        }

        private void Serial(Host h)
        {
            Next();
            Pick(0, "fieldDataBits", h.DataBits.ToString(), delegate(string v) { h.DataBits = int.Parse(v); }, "8", "8", "7", "7");
            Pick(1, "fieldParity", h.Parity, delegate(string v) { h.Parity = v; }, "none", L.T("parityNone"), "even", L.T("parityEven"), "odd", L.T("parityOdd"));
            Next();
            Pick(0, "fieldStopBits", h.StopBits, delegate(string v) { h.StopBits = v; }, "1", "1", "2", "2");
            Pick(1, "fieldFlow", h.Flow, delegate(string v) { h.Flow = v; }, "none", L.T("flowNone"), "xon", "XON/XOFF", "rts", "RTS/CTS");
            Next();
        }

        private void Remote(Host h)
        {
            Pick(0, "rdpSound", h.RdpSound, delegate(string v) { h.RdpSound = v; }, "here", L.T("soundHere"), "there", L.T("soundThere"), "off", L.T("soundOff"));
            Next();
            Flag("rdpDrives", h.RdpDrives, delegate(bool v) { h.RdpDrives = v; });
            Flag("rdpPrinters", h.RdpPrinters, delegate(bool v) { h.RdpPrinters = v; });
            Flag("rdpAdmin", h.RdpAdmin, delegate(bool v) { h.RdpAdmin = v; });
            Flag("rdpNla", h.RdpNla, delegate(bool v) { h.RdpNla = v; });
            Flag("rdpWarn", h.RdpWarn, delegate(bool v) { h.RdpWarn = v; });
        }
    }
}

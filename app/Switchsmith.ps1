$ErrorActionPreference = 'Stop'
$scriptPath = $MyInvocation.MyCommand.Path
$splash = $null
$argList = @($args)
$quiet = @('--selftest', '--sshtest', '--render-ui', '--exit', '--demo-shell', '--write-assets', '--store-images') | Where-Object { $argList -contains $_ }

function Show-Splash {
    $existing = $null
    if ([System.Threading.Mutex]::TryOpenExisting('Local\Switchsmith-6c1e2f94', [ref]$existing)) { $existing.Dispose(); return $null }
    $ab = [AppDomain]::CurrentDomain.DefineDynamicAssembly((New-Object Reflection.AssemblyName 'SwitchsmithSplash'), 'Run')
    $tb = $ab.DefineDynamicModule('SwitchsmithSplash').DefineType('SwitchsmithSplash.Native', 'Public,Class')
    [void]$tb.DefinePInvokeMethod('SetProcessDpiAwarenessContext', 'user32.dll', 'Public,Static,PinvokeImpl', 'Standard', [bool], [Type[]]@([IntPtr]), 'Winapi', 'Auto')
    [void]$tb.DefinePInvokeMethod('DwmSetWindowAttribute', 'dwmapi.dll', 'Public,Static,PinvokeImpl', 'Standard', [int], [Type[]]@([IntPtr], [int], [int].MakeByRefType(), [int]), 'Winapi', 'Auto')
    $native = $tb.CreateType()
    try { [void]$native::SetProcessDpiAwarenessContext([IntPtr](-4)) } catch { }
    $root = Split-Path -Parent (Split-Path -Parent $scriptPath)
    $assets = Join-Path $root 'assets'
    $g = [System.Drawing.Graphics]::FromHwnd([IntPtr]::Zero)
    $sc = $g.DpiX / 96.0
    $g.Dispose()
    $fonts = New-Object System.Drawing.Text.PrivateFontCollection
    foreach ($f in 'Poppins-SemiBold.ttf', 'Inter-Regular.ttf') {
        $p = Join-Path $assets ('fonts\' + $f)
        if (Test-Path $p) { $fonts.AddFontFile($p) }
    }
    $head = 'Segoe UI Semibold'; $body = 'Segoe UI'
    foreach ($fam in $fonts.Families) {
        if ($fam.Name -like '*Poppins*') { $head = $fam }
        if ($fam.Name -like '*Inter*') { $body = $fam }
    }
    $charcoal = [System.Drawing.Color]::FromArgb(32, 37, 43)
    $form = New-Object System.Windows.Forms.Form
    $form.FormBorderStyle = 'None'
    $form.StartPosition = 'CenterScreen'
    $form.ShowInTaskbar = $true
    $form.Text = 'Switchsmith'
    $form.BackColor = $charcoal
    $form.ClientSize = New-Object System.Drawing.Size ([int](360 * $sc)), ([int](250 * $sc))
    $ico = Join-Path $assets 'icon.ico'
    if (Test-Path $ico) { $form.Icon = New-Object System.Drawing.Icon $ico }
    $logoPath = Join-Path $assets 'logo.png'
    if (Test-Path $logoPath) {
        $logo = New-Object System.Windows.Forms.PictureBox
        $logo.SizeMode = 'Zoom'
        $logo.Image = [System.Drawing.Image]::FromFile($logoPath)
        $logo.Size = New-Object System.Drawing.Size ([int](72 * $sc)), ([int](72 * $sc))
        $logo.Location = New-Object System.Drawing.Point ([int](($form.ClientSize.Width - $logo.Width) / 2)), ([int](40 * $sc))
        $form.Controls.Add($logo)
    }
    $title = New-Object System.Windows.Forms.Label
    $title.UseCompatibleTextRendering = $true
    $title.Text = 'Switchsmith'
    $title.ForeColor = [System.Drawing.Color]::FromArgb(245, 243, 239)
    $title.Font = New-Object System.Drawing.Font($head, [single](20 * $sc), [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
    $title.TextAlign = 'MiddleCenter'
    $title.SetBounds(0, [int](122 * $sc), $form.ClientSize.Width, [int](34 * $sc))
    $form.Controls.Add($title)
    $sub = New-Object System.Windows.Forms.Label
    $sub.UseCompatibleTextRendering = $true
    $sub.Text = if ([Globalization.CultureInfo]::CurrentUICulture.TwoLetterISOLanguageName -eq 'fr') { 'Chargement...' } else { 'Loading...' }
    $sub.ForeColor = [System.Drawing.Color]::FromArgb(163, 170, 177)
    $sub.Font = New-Object System.Drawing.Font($body, [single](13 * $sc), [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
    $sub.TextAlign = 'MiddleCenter'
    $sub.SetBounds(0, [int](158 * $sc), $form.ClientSize.Width, [int](22 * $sc))
    $form.Controls.Add($sub)
    $novaPath = Join-Path $assets 'nova.png'
    $powered = New-Object System.Windows.Forms.Label
    $powered.UseCompatibleTextRendering = $true
    $powered.Text = 'Powered by Nova'
    $powered.ForeColor = [System.Drawing.Color]::FromArgb(111, 118, 126)
    $powered.Font = New-Object System.Drawing.Font($body, [single](11.5 * $sc), [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
    $powered.AutoSize = $true
    $form.Controls.Add($powered)
    $pw = $powered.PreferredWidth
    $nw = [int](18 * $sc)
    $x = [int](($form.ClientSize.Width - $pw - $nw - 6 * $sc) / 2)
    $y = [int](212 * $sc)
    if (Test-Path $novaPath) {
        $nova = New-Object System.Windows.Forms.PictureBox
        $nova.SizeMode = 'Zoom'
        $nova.Image = [System.Drawing.Image]::FromFile($novaPath)
        $nova.SetBounds($x, $y, $nw, $nw)
        $form.Controls.Add($nova)
        $x += $nw + [int](6 * $sc)
    }
    $powered.Location = New-Object System.Drawing.Point $x, ([int]($y + ($nw - $powered.PreferredHeight) / 2))
    $form.Show()
    try {
        $round = 2
        [void]$native::DwmSetWindowAttribute($form.Handle, 33, [ref]$round, 4)
        $dark = 1
        [void]$native::DwmSetWindowAttribute($form.Handle, 20, [ref]$dark, 4)
    } catch { }
    $form.Refresh()
    [System.Windows.Forms.Application]::DoEvents()
    return $form
}

$sources = @(
@'
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Switchsmith
{
    internal sealed class PortStatus
    {
        public string Port = "", Name = "", Status = "", Vlan = "", Duplex = "", Speed = "", Type = "";
    }

    internal static class Cisco
    {
        public static readonly Regex PromptRx = new Regex(@"^([A-Za-z0-9_.:\-/]{1,64})(\((config[^)]*)\))?([>#])\s?$", RegexOptions.Compiled);
        private static readonly Regex VarRx = new Regex(@"\{\{\s*([A-Za-z_][A-Za-z0-9_\-]*)(\.code)?\s*\}\}", RegexOptions.Compiled);
        private static readonly string[] StatusWords = { "connected", "notconnect", "disabled", "err-disabled", "inactive", "monitoring", "suspended", "sfpAbsent", "xcvrAbsent", "noXcvr", "faulty", "notpresent", "routed" };

        public static bool IsPrompt(string line)
        {
            if (line == null) return false;
            return PromptRx.IsMatch(line.TrimEnd());
        }

        public static string Mode(string promptLine)
        {
            Match m = PromptRx.Match((promptLine ?? "").TrimEnd());
            if (!m.Success) return "";
            if (m.Groups[3].Success) return m.Groups[3].Value;
            return m.Groups[4].Value == "#" ? "enable" : "user";
        }

        public static string Hostname(string promptLine)
        {
            Match m = PromptRx.Match((promptLine ?? "").TrimEnd());
            return m.Success ? m.Groups[1].Value : "";
        }

        public static bool IsError(string line)
        {
            string t = line.TrimStart();
            if (t.StartsWith("% ") || t.StartsWith("%Error") || t.StartsWith("%Invalid")) return !t.StartsWith("% Note") && !t.StartsWith("% Warning");
            return t.StartsWith("Command rejected") || t.StartsWith("Command authorization failed");
        }

        public static string FirstError(string output)
        {
            foreach (string l in SplitLines(output)) if (IsError(l)) return l.Trim();
            return null;
        }

        public static List<string> SplitLines(string text)
        {
            List<string> r = new List<string>();
            if (string.IsNullOrEmpty(text)) return r;
            foreach (string l in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')) r.Add(l);
            return r;
        }

        public static List<PortStatus> ParseStatus(string output)
        {
            List<PortStatus> list = new List<PortStatus>();
            List<string> lines = SplitLines(output);
            int nameCol = -1, statusCol = -1;
            foreach (string raw in lines)
            {
                string line = raw.TrimEnd();
                if (line.Length == 0) continue;
                if (line.StartsWith("Port") && line.Contains("Status"))
                {
                    nameCol = line.IndexOf("Name", StringComparison.Ordinal);
                    statusCol = line.IndexOf("Status", StringComparison.Ordinal);
                    continue;
                }
                if (statusCol < 0) continue;
                int sp = line.IndexOf(' ');
                if (sp <= 0) continue;
                string port = line.Substring(0, sp);
                if (Ports.IsVirtual(port)) continue;
                string norm = Ports.Normalize(port);
                if (norm == null) continue;
                int at = FindStatus(line, statusCol);
                if (at < 0) continue;
                PortStatus s = new PortStatus();
                s.Port = norm;
                int ns = nameCol > sp ? nameCol : sp;
                s.Name = at > ns ? line.Substring(ns, at - ns).Trim() : "";
                string[] rest = line.Substring(at).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (rest.Length > 0) s.Status = rest[0];
                if (rest.Length > 1) s.Vlan = rest[1];
                if (rest.Length > 2) s.Duplex = rest[2];
                if (rest.Length > 3) s.Speed = rest[3];
                if (rest.Length > 4) s.Type = string.Join(" ", rest, 4, rest.Length - 4);
                list.Add(s);
            }
            return list;
        }

        private static int FindStatus(string line, int col)
        {
            int best = -1, bestDist = int.MaxValue;
            foreach (string w in StatusWords)
            {
                int i = 0;
                while ((i = line.IndexOf(w, i, StringComparison.Ordinal)) >= 0)
                {
                    bool startOk = i == 0 || line[i - 1] == ' ';
                    int end = i + w.Length;
                    bool endOk = end >= line.Length || line[end] == ' ';
                    if (startOk && endOk)
                    {
                        int d = Math.Abs(i - col);
                        if (d < bestDist) { bestDist = d; best = i; }
                    }
                    i = end;
                }
            }
            return bestDist <= 24 ? best : -1;
        }

        public static string InterfaceBody(string output)
        {
            StringBuilder sb = new StringBuilder();
            bool inside = false;
            foreach (string raw in SplitLines(output))
            {
                string line = raw.TrimEnd();
                if (!inside)
                {
                    if (line.StartsWith("interface ", StringComparison.OrdinalIgnoreCase)) inside = true;
                    continue;
                }
                if (line == "end" || line == "!" || (line.Length > 0 && line[0] != ' ')) break;
                if (line.Trim().Length == 0) continue;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(line.Trim());
            }
            return sb.ToString();
        }

        public static List<string> Variables(string body)
        {
            List<string> r = new List<string>();
            foreach (Match m in VarRx.Matches(body ?? ""))
            {
                string n = m.Groups[1].Value;
                bool dup = false;
                foreach (string e in r) if (string.Equals(e, n, StringComparison.OrdinalIgnoreCase)) dup = true;
                if (!dup && !string.Equals(n, "port", StringComparison.OrdinalIgnoreCase)) r.Add(n);
            }
            return r;
        }

        public static bool UsesPort(string body)
        {
            foreach (Match m in VarRx.Matches(body ?? "")) if (string.Equals(m.Groups[1].Value, "port", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static string Render(string line, Dictionary<string, string> values, string port)
        {
            return VarRx.Replace(line, delegate(Match m)
            {
                string n = m.Groups[1].Value;
                if (string.Equals(n, "port", StringComparison.OrdinalIgnoreCase)) return port ?? "";
                string v;
                if (values != null && values.TryGetValue(n + m.Groups[2].Value, out v)) return v ?? "";
                if (values != null && m.Groups[2].Success && values.TryGetValue(n, out v)) return v ?? "";
                return "";
            });
        }

        public static string Norm(string line)
        {
            return Regex.Replace((line ?? "").Trim().ToLowerInvariant(), @"\s+", " ");
        }

        public static List<int> AllowedVlans(IEnumerable<string> lines)
        {
            List<int> r = new List<int>();
            const string start = "switchport trunk allowed vlan ";
            foreach (string l in lines)
            {
                string n = Norm(l);
                if (n.StartsWith(start + "add ")) r.AddRange(ConfigFile.VlanList(n.Substring(start.Length + 4)));
                else if (n.StartsWith(start) && char.IsDigit(n[start.Length])) { r.Clear(); r.AddRange(ConfigFile.VlanList(n.Substring(start.Length))); }
            }
            r.Sort();
            return r;
        }

        private static bool SameAllowed(List<string> expected, List<string> have)
        {
            List<int> a = AllowedVlans(expected), b = AllowedVlans(have);
            if (a.Count == 0 || a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        public static string CheckApplied(List<string> expected, string after)
        {
            List<string> have = new List<string>();
            foreach (string l in SplitLines(after)) if (l.Trim().Length > 0) have.Add(Norm(l));
            List<string> missing = new List<string>();
            foreach (string e in expected)
            {
                string n = Norm(e);
                if (n.Length == 0) continue;
                if (n.StartsWith("default ") || n.StartsWith("do ") || n == "exit" || n == "end") continue;
                if (n == "no shutdown" || n == "no shut")
                {
                    if (have.Contains("shutdown")) missing.Add(e);
                    continue;
                }
                if (n.StartsWith("no "))
                {
                    string what = n.Substring(3);
                    foreach (string h in have) if (h == what || h.StartsWith(what + " ")) { missing.Add(e); break; }
                    continue;
                }
                if (n.StartsWith("shut")) n = "shutdown";
                if (have.Contains(n)) continue;
                if (n == "switchport access vlan 1" && !have.Exists(delegate(string h) { return h.StartsWith("switchport access vlan "); })) continue;
                if (n == "switchport trunk allowed vlan all" && !have.Exists(delegate(string h) { return h.StartsWith("switchport trunk allowed vlan "); })) continue;
                if (n.StartsWith("switchport trunk allowed vlan ") && SameAllowed(expected, have)) continue;
                missing.Add(e);
            }
            return missing.Count == 0 ? null : string.Join("\n", missing.ToArray());
        }

        public static string ShortIfName(string full)
        {
            string n = Ports.Normalize(full);
            return n ?? full;
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Switchsmith
{
    internal sealed class ConfigFile
    {
        private static readonly Regex VlanRx = new Regex(@"^vlan ([\d,\- ]+)$", RegexOptions.Compiled);
        private static readonly Regex BriefRx = new Regex(@"^(\d{1,4})\s+(\S.*?)\s+(active|suspended|act/\S+|sus/\S+)(\s|$)", RegexOptions.Compiled);

        public string Host = "", Date = "";
        public readonly SortedDictionary<int, string> Vlans = new SortedDictionary<int, string>();
        public readonly Dictionary<string, List<string>> Ports = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        public static ConfigFile Parse(string text)
        {
            ConfigFile f = new ConfigFile();
            List<string> body = null;
            List<int> vlans = null;
            foreach (string raw in Cisco.SplitLines(text))
            {
                string line = raw.TrimEnd();
                if (line.StartsWith("! Switch: ")) { f.Host = line.Substring(10).Trim(); continue; }
                if (line.StartsWith("! Date: ")) { f.Date = line.Substring(8).Trim(); continue; }
                if (line.Length == 0) continue;
                if (line[0] == ' ')
                {
                    string l = line.Trim();
                    if (l.Length == 0 || l.StartsWith("!")) continue;
                    if (body != null) body.Add(l);
                    else if (vlans != null && vlans.Count == 1 && l.StartsWith("name ")) f.Vlans[vlans[0]] = l.Substring(5).Trim();
                    continue;
                }
                body = null;
                vlans = null;
                if (line.StartsWith("interface ", StringComparison.OrdinalIgnoreCase))
                {
                    string name = line.Substring(10).Trim();
                    if (Switchsmith.Ports.IsVirtual(name)) continue;
                    string port = Switchsmith.Ports.Normalize(name);
                    if (port == null) continue;
                    body = new List<string>();
                    f.Ports[port] = body;
                    continue;
                }
                Match m = VlanRx.Match(line);
                if (!m.Success) continue;
                vlans = VlanList(m.Groups[1].Value);
                foreach (int v in vlans) f.AddVlan(v, "");
            }
            return f;
        }

        internal static List<int> VlanList(string text)
        {
            List<int> r = new List<int>();
            foreach (string part in text.Split(','))
            {
                string[] ends = part.Trim().Split('-');
                int a, b;
                if (!int.TryParse(ends[0], out a)) continue;
                if (ends.Length < 2 || !int.TryParse(ends[1], out b)) b = a;
                for (int v = a; v <= b && v <= 4094; v++) r.Add(v);
            }
            return r;
        }

        private void AddVlan(int id, string name)
        {
            if (id < 2 || id > 4094 || (id >= 1002 && id <= 1005)) return;
            string known;
            if (!Vlans.TryGetValue(id, out known) || known.Length == 0) Vlans[id] = name;
        }

        public void AddVlans(string brief)
        {
            foreach (string line in Cisco.SplitLines(brief))
            {
                Match m = BriefRx.Match(line);
                if (m.Success) AddVlan(int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), m.Groups[2].Value);
            }
        }

        public string Write(string running)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("! Switchsmith backup\n! Switch: ").Append(Host).Append("\n! Date: ").Append(Date).Append("\n!\n");
            foreach (KeyValuePair<int, string> v in Vlans)
            {
                sb.Append("vlan ").Append(v.Key.ToString(CultureInfo.InvariantCulture)).Append('\n');
                if (v.Value.Length > 0) sb.Append(" name ").Append(v.Value).Append('\n');
                sb.Append("!\n");
            }
            if (running != null)
            {
                sb.Append(running.Trim()).Append('\n');
                return sb.ToString();
            }
            foreach (string port in Switchsmith.Ports.Sorted(Ports.Keys))
            {
                PortName p = Switchsmith.Ports.Parse(port);
                sb.Append("interface ").Append(p == null ? port : p.Long).Append('\n');
                foreach (string l in Ports[port]) sb.Append(' ').Append(l).Append('\n');
                sb.Append("!\n");
            }
            return sb.Append("end\n").ToString();
        }

        private static string Key(List<string> lines)
        {
            List<string> l = lines.ConvertAll(delegate(string s) { return Cisco.Norm(s); });
            l.Sort(StringComparer.Ordinal);
            return string.Join("\n", l.ToArray());
        }

        public ConfigDiff Against(ConfigFile current)
        {
            ConfigDiff d = new ConfigDiff();
            foreach (string port in Switchsmith.Ports.Sorted(Ports.Keys))
            {
                List<string> now;
                if (!current.Ports.TryGetValue(port, out now)) d.Missing.Add(port);
                else if (Key(now) == Key(Ports[port])) d.Same.Add(port);
                else d.Changed.Add(port);
            }
            foreach (KeyValuePair<int, string> v in Vlans)
            {
                string name;
                if (!current.Vlans.TryGetValue(v.Key, out name) || (v.Value.Length > 0 && v.Value != name)) d.Vlans[v.Key] = v.Value;
            }
            return d;
        }

        public DeployPlan Plan(Host host, IEnumerable<string> ports, SortedDictionary<int, string> vlans)
        {
            DeployPlan p = new DeployPlan();
            p.Host = host;
            p.TemplateName = L.T("importConfig");
            p.Kind = "import";
            p.Check = true;
            p.Reset = true;
            p.Verify = true;
            foreach (string port in Switchsmith.Ports.Sorted(ports))
            {
                p.Ports.Add(port);
                p.Lines[port] = new List<string>(Ports[port]);
            }
            foreach (KeyValuePair<int, string> v in vlans) p.Vlans[v.Key] = v.Value;
            return p;
        }
    }

    internal sealed class ConfigDiff
    {
        public readonly List<string> Changed = new List<string>();
        public readonly List<string> Same = new List<string>();
        public readonly List<string> Missing = new List<string>();
        public readonly SortedDictionary<int, string> Vlans = new SortedDictionary<int, string>();
    }
}
'@,
@'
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
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Switchsmith
{
    internal static class Ui
    {
        public static float Sc = 1f;

        public static int D(float v) { return (int)Math.Round(v * Sc); }

        public const TextFormatFlags Left = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        public const TextFormatFlags Center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        public const TextFormatFlags Right = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        public const TextFormatFlags Wrap = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl;

        public static Size Measure(string s, Font f)
        {
            return TextRenderer.MeasureText(s ?? "", f, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }

        public static int WrapHeight(string s, Font f, int width)
        {
            return TextRenderer.MeasureText(s ?? "", f, new Size(width, 0), Wrap).Height;
        }

        public static void Text(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags flags)
        {
            TextRenderer.DrawText(g, s ?? "", f, r, c, flags);
        }

        public static void FillRound(Graphics g, RectangleF r, float radius, Color c)
        {
            using (GraphicsPath p = Icons.Rounded(r, radius))
            using (SolidBrush br = new SolidBrush(c))
                g.FillPath(br, p);
        }

        public static void StrokeRound(Graphics g, RectangleF r, float radius, Color c, float width)
        {
            using (GraphicsPath p = Icons.Rounded(r, radius))
            using (Pen pen = new Pen(c, width))
                g.DrawPath(pen, p);
        }

        public static void Shadow(Graphics g, RectangleF r, float radius, float depth)
        {
            Color baseC = Theme.P.Shadow;
            int steps = 6;
            for (int i = steps; i >= 1; i--)
            {
                float grow = depth * i / steps;
                int a = (int)(baseC.A * (1f - (float)(i - 1) / steps) / steps * 1.6f);
                RectangleF rr = new RectangleF(r.X - grow * 0.6f, r.Y - grow * 0.3f + depth * 0.35f, r.Width + grow * 1.2f, r.Height + grow * 1.2f);
                FillRound(g, rr, radius + grow, Color.FromArgb(Math.Max(0, Math.Min(255, a)), baseC.R, baseC.G, baseC.B));
            }
        }

        public static Label Label(string text, Font font, Color fore)
        {
            Label l = new Label();
            l.AutoSize = true;
            l.UseMnemonic = false;
            l.Margin = Padding.Empty;
            l.Padding = Padding.Empty;
            l.Font = font;
            l.ForeColor = fore;
            l.BackColor = Color.Transparent;
            l.Text = text;
            return l;
        }

        public static void DarkScroll(Control c)
        {
            try
            {
                if (c.IsHandleCreated) Native.SetWindowTheme(c.Handle, Theme.P.Dark ? "DarkMode_Explorer" : "Explorer", null);
                else c.HandleCreated += delegate { Native.SetWindowTheme(c.Handle, Theme.P.Dark ? "DarkMode_Explorer" : "Explorer", null); };
            }
            catch { }
        }

        public static Color StatusColor(string status)
        {
            Palette p = Theme.P;
            switch (status)
            {
                case "ok": case "connected": return p.Success;
                case "warn": case "applied": return p.Warning;
                case "failed": case "err-disabled": return p.Danger;
                case "running": return p.Orange;
                default: return p.Faint;
            }
        }

        public static string StatusIcon(string status)
        {
            switch (status)
            {
                case "ok": return "check_circle";
                case "warn": return "warning";
                case "failed": return "error";
                case "running": return "pending";
                case "applied": return "check";
                case "skipped": return "block";
                case "stopped": return "stop";
                default: return "radio_button_unchecked";
            }
        }
    }

    internal class Pane : Panel
    {
        public Pane()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            BackColor = Theme.P.Bg;
        }
    }

    internal class Card : Pane
    {
        public string Title;
        public string Icon;
        public string Subtitle;
        public Color Fill = Color.Empty;
        public readonly List<int> Dividers = new List<int>();
        public int HeaderHeight { get { return Title == null ? 0 : Ui.D(Subtitle == null ? 54 : 68); } }

        public Card()
        {
            BackColor = Theme.P.Surface;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Palette p = Theme.P;
            Color under = Parent != null ? Parent.BackColor : p.Bg;
            g.Clear(under);
            Icons.Smooth(g);
            float sc = Ui.Sc;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color fill = Fill.IsEmpty ? p.Surface : Fill;
            Ui.FillRound(g, r, 14 * sc, fill);
            Ui.StrokeRound(g, r, 14 * sc, p.Border, Math.Max(1f, sc));
            if (Title != null)
            {
                int x = Ui.D(20);
                if (Icon != null)
                {
                    RectangleF ib = new RectangleF(x, Ui.D(15), Ui.D(26), Ui.D(26));
                    Ui.FillRound(g, ib, 7 * sc, p.OrangeSoft);
                    Icons.Draw(g, Icon, ib, p.Orange, 18 * sc, false);
                    x += Ui.D(36);
                }
                int right = Width - Ui.D(20);
                Ui.Text(g, Title, Fonts.Head(15.5f * sc), new Rectangle(x, Ui.D(14), right - x, Ui.D(28)), p.Text, Ui.Left);
                if (Subtitle != null)
                    Ui.Text(g, Subtitle, Fonts.Body(12.5f * sc), new Rectangle(Ui.D(20), Ui.D(42), right - Ui.D(20), Ui.D(18)), p.Muted, Ui.Left);
            }
            g.SmoothingMode = SmoothingMode.None;
            using (Pen pen = new Pen(p.Border, Math.Max(1f, (float)Math.Floor(sc))))
                foreach (int y in Dividers) g.DrawLine(pen, Ui.D(20), y, Width - Ui.D(20), y);
        }

        public Rectangle Inner
        {
            get
            {
                int pad = Ui.D(20);
                int top = HeaderHeight > 0 ? HeaderHeight : pad;
                return new Rectangle(pad, top, Width - 2 * pad, Height - top - pad);
            }
        }
    }

    internal abstract class Painted : Control
    {
        protected bool Hover, Pressed;
        public string Tip;

        protected Painted()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
        }

        protected float Sc { get { return Ui.Sc; } }
        protected int D(float v) { return Ui.D(v); }

        protected Color Under
        {
            get
            {
                Control c = Parent;
                while (c != null && c.BackColor.A < 255) c = c.Parent;
                return c != null ? c.BackColor : Theme.P.Bg;
            }
        }

        protected Color ClearColor { get { return Under; } }

        protected Graphics Prepare(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(ClearColor);
            Icons.Smooth(g);
            return g;
        }

        protected bool ShowRing { get { return Focused && ShowFocusCues; } }

        protected void Ring(Graphics g, RectangleF r, float radius)
        {
            using (GraphicsPath path = Icons.Rounded(r, radius))
            using (Pen pen = new Pen(Color.FromArgb(120, Theme.P.Orange), 2f * Sc))
                g.DrawPath(pen, path);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            Hover = true;
            Invalidate();
            if (Tip != null) Tips.Show(this, Tip);
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            Hover = false;
            Pressed = false;
            Invalidate();
            if (Tip != null) Tips.Hide(this);
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { Pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { Pressed = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    }

    internal static class Tips
    {
        private static ToolTip tip;

        private static ToolTip Get()
        {
            if (tip == null)
            {
                tip = new ToolTip();
                tip.OwnerDraw = true;
                tip.InitialDelay = 450;
                tip.ReshowDelay = 100;
                tip.AutoPopDelay = 8000;
                tip.Popup += delegate(object s, PopupEventArgs e)
                {
                    Size sz = TextRenderer.MeasureText(tip.GetToolTip(e.AssociatedControl), Fonts.Body(12.5f * Ui.Sc), new Size(Ui.D(320), 0), Ui.Wrap);
                    e.ToolTipSize = new Size(sz.Width + Ui.D(20), sz.Height + Ui.D(12));
                };
                tip.Draw += delegate(object s, DrawToolTipEventArgs e)
                {
                    Palette p = Theme.P;
                    Color bg = p.Dark ? Theme.C(0x2A3038) : Theme.Charcoal;
                    using (SolidBrush br = new SolidBrush(bg)) e.Graphics.FillRectangle(br, e.Bounds);
                    Rectangle r = new Rectangle(Ui.D(10), Ui.D(6), e.Bounds.Width - Ui.D(20), e.Bounds.Height - Ui.D(12));
                    TextRenderer.DrawText(e.Graphics, e.ToolTipText, Fonts.Body(12.5f * Ui.Sc), r, Theme.OffWhite, Ui.Wrap);
                };
            }
            return tip;
        }

        public static void Show(Control c, string text)
        {
            Get().SetToolTip(c, text);
        }

        public static void Hide(Control c)
        {
            if (tip != null) tip.Hide(c);
        }

        public static void Set(Control c, string text)
        {
            Get().SetToolTip(c, text);
        }
    }

    internal enum BtnKind { Primary, Secondary, Ghost, Danger, Teal }

    internal sealed class Btn : Painted
    {
        public BtnKind Kind;
        public string Icon;
        public bool Compact;
        public bool IconOnly;

        public Btn(string text, string icon, BtnKind kind, EventHandler click)
        {
            Kind = kind;
            Icon = icon;
            Text = text ?? "";
            IconOnly = string.IsNullOrEmpty(text);
            if (click != null) Click += click;
            Fit();
        }

        public Btn Small()
        {
            Compact = true;
            Fit();
            return this;
        }

        public void Fit()
        {
            Font f = Fonts.Strong((Compact ? 13f : 13.5f) * Sc);
            int h = D(Compact ? 32 : 38);
            if (IconOnly) { Size = new Size(h, h); return; }
            int w = Ui.Measure(Text, f).Width + D(Compact ? 24 : 32);
            if (!string.IsNullOrEmpty(Icon)) w += D(Compact ? 22 : 26);
            if (!Compact) w = Math.Max(w, D(string.IsNullOrEmpty(Icon) ? 92 : 100));
            Size = new Size(w, h);
        }

        public void SetText(string text)
        {
            Text = text;
            Fit();
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnClick(EventArgs e)
        {
            if (!Enabled) return;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color fill, text, border = Color.Empty;
            bool hv = Hover && Enabled;
            switch (Kind)
            {
                case BtnKind.Primary:
                    fill = hv ? p.OrangeHover : p.Orange; text = p.OnOrange; break;
                case BtnKind.Teal:
                    fill = hv ? Theme.Mix(p.Teal, Color.Black, 0.12f) : p.Teal; text = p.Dark ? Theme.C(0x16191D) : Color.White; break;
                case BtnKind.Danger:
                    fill = hv ? Theme.Mix(p.DangerSoft, p.Danger, 0.15f) : p.DangerSoft; text = p.Danger; break;
                case BtnKind.Ghost:
                    fill = hv ? p.HoverFill : Color.Empty; text = hv ? p.Text : p.Muted; break;
                default:
                    fill = hv ? p.HoverFill : p.Surface; text = p.Text; border = p.Border; break;
            }
            if (Pressed && Enabled && !fill.IsEmpty) fill = Theme.Mix(fill, p.Dark ? Color.White : Color.Black, 0.06f);
            if (!Enabled)
            {
                if (!fill.IsEmpty) fill = Kind == BtnKind.Primary || Kind == BtnKind.Teal ? Theme.Mix(fill, Under, 0.55f) : fill;
                text = Theme.Mix(text, Under, 0.55f);
            }
            float rad = 10 * Sc;
            if (!fill.IsEmpty) Ui.FillRound(g, r, rad, fill);
            if (!border.IsEmpty) Ui.StrokeRound(g, r, rad, border, Math.Max(1f, Sc));
            Font f = Fonts.Strong((Compact ? 13f : 13.5f) * Sc);
            float ip = (Compact ? 18f : 20f) * Sc;
            if (IconOnly)
            {
                Icons.Draw(g, Icon, r, text, ip, false);
            }
            else
            {
                int tw = Ui.Measure(Text, f).Width;
                int total = tw + (string.IsNullOrEmpty(Icon) ? 0 : D(Compact ? 22 : 26));
                int x = (Width - total) / 2;
                if (!string.IsNullOrEmpty(Icon))
                {
                    Icons.Draw(g, Icon, new RectangleF(x - D(1), 0, D(Compact ? 18 : 20), Height), text, ip, false);
                    x += D(Compact ? 22 : 26);
                }
                Ui.Text(g, Text, f, new Rectangle(x, 0, tw + D(2), Height), text, Ui.Left);
            }
            if (ShowRing) Ring(g, RectangleF.Inflate(r, -1, -1), rad);
        }
    }

    internal sealed class Toggle : Painted
    {
        private bool on;
        public event EventHandler Changed;

        public Toggle(bool value)
        {
            on = value;
            Size = new Size(D(46), D(28));
        }

        public bool Checked
        {
            get { return on; }
            set { if (on != value) { on = value; Invalidate(); } }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!Enabled) return;
            Focus();
            Flip();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { Flip(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        private void Flip()
        {
            on = !on;
            Invalidate();
            EventHandler h = Changed;
            if (h != null) h(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            float m = 2 * Sc;
            RectangleF track = new RectangleF(m, m, Width - 2 * m - 1, Height - 2 * m - 1);
            Color fill = on ? (Hover ? p.OrangeHover : p.Orange) : (Hover ? p.Faint : p.Track);
            if (!Enabled) fill = Theme.Mix(fill, Under, 0.5f);
            Ui.FillRound(g, track, track.Height / 2f, fill);
            float k = track.Height - 6 * Sc;
            float kx = on ? track.Right - 3 * Sc - k : track.X + 3 * Sc;
            using (SolidBrush br = new SolidBrush(on ? Theme.Charcoal : Color.White))
                g.FillEllipse(br, kx, track.Y + 3 * Sc, k, k);
            if (ShowRing) Ring(g, RectangleF.Inflate(track, 2 * Sc, 2 * Sc), track.Height / 2f + 2 * Sc);
        }
    }

    internal sealed class Check : Painted
    {
        private bool on;
        public event EventHandler Changed;

        public Check(string text, bool value)
        {
            on = value;
            Text = text;
            Font f = Fonts.Body(13.5f * Sc);
            Size = new Size(D(28) + Ui.Measure(text, f).Width + D(4), D(26));
        }

        public bool Checked
        {
            get { return on; }
            set { if (on != value) { on = value; Invalidate(); } }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            on = !on;
            Invalidate();
            EventHandler h = Changed;
            if (h != null) h(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            RectangleF box = new RectangleF(D(1), (Height - D(20)) / 2f, D(20), D(20));
            if (on) Ui.FillRound(g, box, 6 * Sc, Hover ? p.OrangeHover : p.Orange);
            else
            {
                Ui.FillRound(g, box, 6 * Sc, p.Surface2);
                Ui.StrokeRound(g, box, 6 * Sc, Hover ? p.Faint : p.Track, 1.4f * Sc);
            }
            if (on) Icons.Draw(g, "check", box, p.OnOrange, 16 * Sc, false);
            Ui.Text(g, Text, Fonts.Body(13.5f * Sc), new Rectangle(D(28), 0, Width - D(28), Height), p.Text, Ui.Left);
        }
    }

    internal sealed class Segmented : Painted
    {
        private string[] items;
        private string[] icons;
        private int[] widths;
        private int selected, hover = -1;
        public event EventHandler Changed;
        public bool Stretch;

        public Segmented(string[] items, int selected) : this(items, null, selected) { }

        public Segmented(string[] items, string[] icons, int selected)
        {
            this.items = items;
            this.icons = icons;
            this.selected = selected;
            Measure();
        }

        private void Measure()
        {
            widths = new int[items.Length];
            int total = D(8);
            for (int i = 0; i < items.Length; i++)
            {
                widths[i] = Ui.Measure(items[i], Fonts.Strong(13f * Sc)).Width + D(26);
                if (icons != null && icons[i] != null) widths[i] += D(22);
                total += widths[i];
            }
            Size = new Size(total, D(36));
        }

        public int SelectedIndex
        {
            get { return selected; }
            set { if (value != selected) { selected = value; Invalidate(); } }
        }

        private RectangleF Segment(int i)
        {
            if (Stretch)
            {
                float w = (Width - 8 * Sc) / items.Length;
                return new RectangleF(4 * Sc + i * w, 4 * Sc, w, Height - 8 * Sc - 1);
            }
            float x = 4 * Sc;
            for (int j = 0; j < i; j++) x += widths[j];
            return new RectangleF(x, 4 * Sc, widths[i], Height - 8 * Sc - 1);
        }

        private int HitTest(Point pt)
        {
            for (int i = 0; i < items.Length; i++) if (Segment(i).Contains(pt)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = HitTest(e.Location);
            if (h != hover) { hover = h; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { hover = -1; base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled) return;
            int h = HitTest(e.Location);
            if (h >= 0) Select(h);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Left || keyData == Keys.Right || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left && selected > 0) { Select(selected - 1); e.Handled = true; }
            else if (e.KeyCode == Keys.Right && selected < items.Length - 1) { Select(selected + 1); e.Handled = true; }
            base.OnKeyDown(e);
        }

        private void Select(int i)
        {
            if (i == selected) return;
            selected = i;
            Invalidate();
            EventHandler h = Changed;
            if (h != null) h(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            RectangleF box = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Ui.FillRound(g, box, 10 * Sc, p.Surface2);
            Ui.StrokeRound(g, box, 10 * Sc, p.Border, Math.Max(1f, Sc));
            Font f = Fonts.Strong(13f * Sc);
            for (int i = 0; i < items.Length; i++)
            {
                RectangleF r = Segment(i);
                Color text = p.Muted;
                if (i == selected)
                {
                    Ui.FillRound(g, r, 7 * Sc, Enabled ? p.Orange : Theme.Mix(p.Orange, Under, 0.5f));
                    text = p.OnOrange;
                }
                else if (i == hover && Enabled)
                {
                    Ui.FillRound(g, r, 7 * Sc, p.HoverFill);
                    text = p.Text;
                }
                Rectangle tr = Rectangle.Round(r);
                if (icons != null && icons[i] != null)
                {
                    int tw = Ui.Measure(items[i], f).Width + D(22);
                    int x = tr.X + (tr.Width - tw) / 2;
                    Icons.Draw(g, icons[i], new RectangleF(x, tr.Y, D(18), tr.Height), text, 17 * Sc, false);
                    Ui.Text(g, items[i], f, new Rectangle(x + D(22), tr.Y, tw, tr.Height), text, Ui.Left);
                }
                else Ui.Text(g, items[i], f, tr, text, Ui.Center);
            }
            if (ShowRing) Ring(g, RectangleF.Inflate(box, -1, -1), 10 * Sc);
        }
    }

    internal sealed class TabPill : Painted
    {
        public bool Selected;
        public string Icon;

        public TabPill(string text, string icon, bool selected)
        {
            Selected = selected;
            Icon = icon;
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Text = text;
            Fit();
        }

        private string savedIcon;

        public void SetCompact(bool compact)
        {
            if (compact && Icon != null) { savedIcon = Icon; Icon = null; }
            else if (!compact && Icon == null && savedIcon != null) { Icon = savedIcon; savedIcon = null; }
            Fit();
            Invalidate();
        }

        private void Fit()
        {
            Font f = Fonts.Strong(14f * Sc);
            Size s = Ui.Measure(Text, f);
            Size = new Size(s.Width + D(26) + (Icon != null ? D(26) : 0), D(36));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
            if (Selected || Hover) Ui.FillRound(g, r, 10 * Sc, Selected ? p.OrangeSoft : p.HoverFill);
            Color c = Selected || Hover ? p.Text : p.Muted;
            int x = D(13);
            if (Icon != null)
            {
                Icons.Draw(g, Icon, new RectangleF(x, 0, D(20), Height), Selected ? p.Orange : c, 19 * Sc, Selected);
                x += D(26);
            }
            Ui.Text(g, Text, Fonts.Strong(14f * Sc), new Rectangle(x, 0, Width - x, Height), c, Ui.Left);
            if (Selected)
            {
                float bw = Width * 0.36f;
                Ui.FillRound(g, new RectangleF((Width - bw) / 2f, Height - 4 * Sc, bw, 3 * Sc), 1.5f * Sc, p.Orange);
            }
        }
    }

    internal sealed class NovaLink : Painted
    {
        private readonly string title, sub;

        public NovaLink(string title, string sub)
        {
            this.title = title;
            this.sub = sub;
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            AccessibleName = "novafox.fr";
            AccessibleRole = AccessibleRole.Link;
            int tw = Math.Max(Ui.Measure(title, Fonts.Strong(14.5f * Sc)).Width, Ui.Measure(sub, Fonts.Body(12.5f * Sc)).Width);
            Size = new Size(D(14) + D(36) + D(12) + tw + D(22), D(62));
            Click += delegate { try { System.Diagnostics.Process.Start("https://novafox.fr"); } catch (Exception ex) { Log.Warn("Could not open novafox.fr: " + ex.Message); } };
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = Icons.Rounded(r, 14 * Sc))
            using (SolidBrush br = new SolidBrush(Hover ? p.Surface2 : p.Surface))
            using (Pen pen = new Pen(Hover ? p.Orange : p.Border, Math.Max(1f, Sc)))
            {
                g.FillPath(br, path);
                g.DrawPath(pen, path);
            }
            RectangleF ib = new RectangleF(D(14), (Height - D(36)) / 2f, D(36), D(36));
            Icons.Nova(g, ib);
            int tx = (int)ib.Right + D(12);
            Ui.Text(g, title, Fonts.Strong(14.5f * Sc), new Rectangle(tx, D(11), Width - tx - D(10), D(22)), p.Text, Ui.Left);
            Ui.Text(g, sub, Fonts.Body(12.5f * Sc), new Rectangle(tx, D(32), Width - tx - D(10), D(20)), p.Muted, Ui.Left);
            if (ShowRing) Ring(g, RectangleF.Inflate(r, -1, -1), 14 * Sc);
        }
    }

    internal sealed class Chip : Painted
    {
        public Color Back, Fore;
        public string Icon;

        public Chip(string text, string icon, Color back, Color fore)
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Default;
            Icon = icon;
            Back = back;
            Fore = fore;
            SetText(text);
        }

        public void SetText(string text)
        {
            Text = text;
            Font f = Fonts.Strong(12f * Sc);
            Size = new Size(Ui.Measure(text, f).Width + D(20) + (Icon != null ? D(20) : 0), D(26));
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
            Ui.FillRound(g, r, r.Height / 2f, Back);
            int x = D(10);
            if (Icon != null)
            {
                Icons.Draw(g, Icon, new RectangleF(x - D(2), 0, D(18), Height), Fore, 15 * Sc, true);
                x += D(19);
            }
            Ui.Text(g, Text, Fonts.Strong(12f * Sc), new Rectangle(x, 0, Width - x, Height), Fore, Ui.Left);
        }
    }

    internal sealed class Glyph : Painted
    {
        public string Icon;
        public Color Back, Fore;

        public Glyph(string icon, int size, Color back, Color fore)
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Default;
            Icon = icon;
            Back = back;
            Fore = fore;
            Size = new Size(size, size);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
            if (!Back.IsEmpty) Ui.FillRound(g, r, Width * 0.28f, Back);
            Icons.Draw(g, Icon, r, Fore, Width * 0.56f, false);
        }
    }

    internal sealed class ImageBox : Painted
    {
        private readonly Image image;

        public ImageBox(Image image)
        {
            this.image = image;
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Default;
            Size = image.Size;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            g.DrawImage(image, 0, 0, image.Width, image.Height);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) image.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class NovaBox : Painted
    {
        public NovaBox(int size)
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Default;
            Size = new Size(size, size);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Icons.NovaBadge(g, new RectangleF(0, 0, Width - 1, Height - 1));
        }
    }

    internal sealed class Bar : Painted
    {
        private float value;
        public bool Indeterminate;
        private float phase;
        private readonly Timer timer;
        public Color Color = Color.Empty;

        public Bar()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Default;
            Height = D(6);
            timer = new Timer();
            timer.Interval = 30;
            timer.Tick += delegate { phase = (phase + 0.02f) % 1.4f; Invalidate(); };
        }

        public float Value
        {
            get { return value; }
            set { this.value = Math.Max(0, Math.Min(1, value)); Invalidate(); }
        }

        public void SetIndeterminate(bool on)
        {
            Indeterminate = on;
            timer.Enabled = on && Visible;
            Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            timer.Enabled = Indeterminate && Visible;
            base.OnVisibleChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
            Ui.FillRound(g, r, r.Height / 2f, p.Dark ? p.Surface2 : p.HoverFill);
            Color c = Color.IsEmpty ? p.Orange : Color;
            if (Indeterminate)
            {
                float w = r.Width * 0.3f;
                float x = r.X + (phase - 0.3f) * r.Width;
                RectangleF seg = RectangleF.Intersect(new RectangleF(x, r.Y, w, r.Height), r);
                if (seg.Width > 0) Ui.FillRound(g, seg, r.Height / 2f, c);
            }
            else if (value > 0)
            {
                Ui.FillRound(g, new RectangleF(r.X, r.Y, Math.Max(r.Height, r.Width * value), r.Height), r.Height / 2f, c);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class Spinner : Painted
    {
        private float angle;
        private readonly Timer timer;
        public Color Color = Color.Empty;

        public Spinner(int size)
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.Default;
            Size = new Size(size, size);
            timer = new Timer();
            timer.Interval = 30;
            timer.Tick += delegate { angle = (angle + 12) % 360; Invalidate(); };
            timer.Start();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            timer.Enabled = Visible;
            base.OnVisibleChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            float w = Math.Max(2f, Width * 0.12f);
            RectangleF r = new RectangleF(w, w, Width - 2 * w - 1, Height - 2 * w - 1);
            using (Pen bg = new Pen(Theme.Mix(Color.IsEmpty ? p.Orange : Color, Under, 0.75f), w))
                g.DrawEllipse(bg, r);
            using (Pen pen = new Pen(Color.IsEmpty ? p.Orange : Color, w))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawArc(pen, r, angle, 100);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class Splitter2 : Control
    {
        public event Action<int> Dragged;
        private bool down;
        private int startX;

        public Splitter2()
        {
            Cursor = Cursors.SizeWE;
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            down = true;
            startX = e.X;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!down) return;
            Action<int> h = Dragged;
            if (h != null) h(e.X - startX);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            down = false;
            Capture = false;
        }
    }

    internal sealed class ThemedMenu : ToolStripProfessionalRenderer
    {
        public ThemedMenu() : base(new MenuColors()) { RoundedEdges = false; }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? (e.Item.Tag as string == "danger" ? Theme.P.Danger : Theme.P.Text) : Theme.P.Faint;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            Rectangle r = new Rectangle(Ui.D(4), 1, e.Item.Width - Ui.D(8), e.Item.Height - 2);
            Icons.Smooth(e.Graphics);
            Ui.FillRound(e.Graphics, r, 6 * Ui.Sc, Theme.P.HoverFill);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen pen = new Pen(Theme.P.Border)) e.Graphics.DrawRectangle(pen, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (Pen pen = new Pen(Theme.P.Border)) e.Graphics.DrawLine(pen, Ui.D(10), y, e.Item.Width - Ui.D(10), y);
        }

        protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
        {
            string icon = e.Item.ImageKey;
            if (string.IsNullOrEmpty(icon)) return;
            Icons.Draw(e.Graphics, icon, e.ImageRectangle, e.Item.Tag as string == "danger" ? Theme.P.Danger : Theme.P.Muted, 18 * Ui.Sc, false);
        }

        private sealed class MenuColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Theme.P.Surface; } }
            public override Color MenuBorder { get { return Theme.P.Border; } }
            public override Color MenuItemBorder { get { return Color.Transparent; } }
            public override Color ImageMarginGradientBegin { get { return Theme.P.Surface; } }
            public override Color ImageMarginGradientMiddle { get { return Theme.P.Surface; } }
            public override Color ImageMarginGradientEnd { get { return Theme.P.Surface; } }
            public override Color SeparatorDark { get { return Theme.P.Border; } }
            public override Color SeparatorLight { get { return Theme.P.Border; } }
        }

        public static ContextMenuStrip Make()
        {
            ContextMenuStrip m = new ContextMenuStrip();
            m.Renderer = new ThemedMenu();
            m.BackColor = Theme.P.Surface;
            m.ShowImageMargin = true;
            m.Padding = new Padding(0, Ui.D(4), 0, Ui.D(4));
            m.ImageScalingSize = new Size(Ui.D(20), Ui.D(20));
            m.Font = Fonts.Body(13.5f * Ui.Sc);
            return m;
        }

        public static ToolStripMenuItem Item(ContextMenuStrip m, string text, string icon, EventHandler click)
        {
            ToolStripMenuItem it = new ToolStripMenuItem(text);
            it.ImageKey = icon;
            it.Image = Blank;
            it.Font = Fonts.Body(13.5f * Ui.Sc);
            it.Padding = new Padding(Ui.D(4), Ui.D(5), Ui.D(18), Ui.D(5));
            if (click != null) it.Click += click;
            m.Items.Add(it);
            return it;
        }

        private static Bitmap blank;
        private static Bitmap Blank
        {
            get
            {
                if (blank == null) blank = new Bitmap(Ui.D(20), Ui.D(20));
                return blank;
            }
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace Switchsmith
{
    internal sealed class DemoIf
    {
        public string Name;
        public List<string> Lines = new List<string>();
        public bool Link;

        public DemoIf Clone()
        {
            DemoIf d = new DemoIf();
            d.Name = Name;
            d.Lines = new List<string>(Lines);
            d.Link = Link;
            return d;
        }
    }

    internal sealed class DemoState
    {
        public string Hostname;
        public string Model;
        public string Serial;
        public string Version;
        public List<DemoIf> Ifs = new List<DemoIf>();
        public SortedDictionary<int, string> Vlans = new SortedDictionary<int, string>();

        public DemoState Clone()
        {
            DemoState s = new DemoState();
            s.Hostname = Hostname; s.Model = Model; s.Serial = Serial; s.Version = Version;
            foreach (DemoIf i in Ifs) s.Ifs.Add(i.Clone());
            foreach (KeyValuePair<int, string> kv in Vlans) s.Vlans[kv.Key] = kv.Value;
            return s;
        }

        public DemoIf Find(string name)
        {
            string n = Ports.Normalize(name);
            if (n == null) return null;
            foreach (DemoIf i in Ifs) if (string.Equals(i.Name, n, StringComparison.OrdinalIgnoreCase)) return i;
            return null;
        }

        public JObj ToJson()
        {
            JObj o = new JObj();
            o["hostname"] = Hostname; o["model"] = Model; o["serial"] = Serial; o["version"] = Version;
            List<object> ifs = new List<object>();
            foreach (DemoIf i in Ifs)
            {
                JObj j = new JObj();
                j["name"] = i.Name;
                j["link"] = i.Link;
                j["lines"] = new List<object>(i.Lines.ToArray());
                ifs.Add(j);
            }
            o["interfaces"] = ifs;
            JObj v = new JObj();
            foreach (KeyValuePair<int, string> kv in Vlans) v[kv.Key.ToString(CultureInfo.InvariantCulture)] = kv.Value;
            o["vlans"] = v;
            return o;
        }

        public static DemoState FromJson(JObj o)
        {
            DemoState s = new DemoState();
            s.Hostname = o.Str("hostname", "Switch"); s.Model = o.Str("model"); s.Serial = o.Str("serial"); s.Version = o.Str("version");
            foreach (JObj j in o.Objs("interfaces"))
            {
                DemoIf i = new DemoIf();
                i.Name = j.Str("name");
                i.Link = j.Bool("link", false);
                i.Lines = j.Strs("lines");
                s.Ifs.Add(i);
            }
            foreach (KeyValuePair<string, object> kv in o.Obj("vlans"))
            {
                int id;
                if (int.TryParse(kv.Key, out id)) s.Vlans[id] = Convert.ToString(kv.Value, CultureInfo.InvariantCulture);
            }
            return s;
        }
    }

    internal sealed class DemoSwitch
    {
        private static readonly Dictionary<string, DemoState> running = new Dictionary<string, DemoState>();
        private readonly string id;
        private readonly string model;
        private readonly string enableSecret;
        private DemoState st;
        public Action<string> Output;
        public Action Quit;
        public int Latency = 25;

        private string mode = "user";
        private List<DemoIf> current = new List<DemoIf>();
        private string currentLabel = "";
        private int vlanEditing;
        private readonly StringBuilder line = new StringBuilder();
        private readonly List<string> history = new List<string>();
        private int histPos = -1;
        private int escState;
        private bool lastCr;
        private int termLength = 24, termWidth = 80;
        private bool askingEnable;
        private Action onEnter;
        private static readonly Dictionary<string, DemoState> flash = new Dictionary<string, DemoState>();
        private int enableTries;
        private Queue<string> pager;
        private bool pagerActive;

        public DemoSwitch(string id, string model, string enableSecret)
        {
            this.id = id;
            this.model = string.IsNullOrEmpty(model) ? "C9300-48P" : model;
            this.enableSecret = enableSecret ?? "";
        }

        private static string StartupFile(string id) { return Path.Combine(Path.Combine(Program.DataDir, "demo"), Store.SafeName(id) + ".json"); }

        public static void Forget(string id)
        {
            lock (running) running.Remove(id);
            try { File.Delete(StartupFile(id)); } catch { }
        }

        public void Boot()
        {
            lock (running)
            {
                if (!running.TryGetValue(id, out st))
                {
                    st = LoadStartup() ?? Factory(model);
                    running[id] = st;
                }
            }
            Out("\r\n");
            Out("User Access Verification\r\n\r\n");
            Thread.Sleep(120);
            Out("*** " + st.Model + " lab switch, simulated by Switchsmith ***\r\n\r\n");
            Prompt();
        }

        private DemoState LoadStartup()
        {
            try
            {
                string f = StartupFile(id);
                if (!File.Exists(f)) return null;
                return DemoState.FromJson(Json.ParseObj(File.ReadAllText(f, Encoding.UTF8)));
            }
            catch (Exception ex)
            {
                Log.Warn("Demo startup config: " + ex.Message);
                return null;
            }
        }

        private void SaveStartup()
        {
            try
            {
                string f = StartupFile(id);
                Directory.CreateDirectory(Path.GetDirectoryName(f));
                File.WriteAllText(f, Json.Write(st.ToJson()), new UTF8Encoding(false));
            }
            catch (Exception ex) { Log.Warn("Demo save: " + ex.Message); }
        }

        public static DemoState Factory(string model)
        {
            DemoState s = new DemoState();
            Random rnd = new Random(model.GetHashCode());
            s.Model = model;
            s.Vlans[1] = "default";
            s.Vlans[2] = "WIFI";
            s.Vlans[10] = "OFFICE";
            s.Vlans[20] = "VOICE";
            s.Vlans[30] = "PRINTERS";
            s.Vlans[999] = "PARKING";
            if (model.StartsWith("WS-C2960"))
            {
                s.Hostname = "SW-FLOOR2";
                s.Serial = "FOC1932X0" + rnd.Next(10, 99) + "K";
                s.Version = "15.2(7)E9";
                for (int i = 1; i <= 24; i++) s.Ifs.Add(Make("Gi1/0/" + i, rnd.NextDouble() < 0.55));
                for (int i = 25; i <= 28; i++) s.Ifs.Add(Make("Gi1/0/" + i, i == 25));
                s.Ifs.Add(Make("Fa0", false));
                s.Find("Fa0").Lines.Add("no ip address");
                s.Find("Gi1/0/25").Lines.AddRange(new[] { "description Uplink-Core", "switchport mode trunk" });
                s.Find("Gi1/0/3").Lines.AddRange(new[] { "description Printer-2F", "switchport access vlan 30", "switchport mode access" });
            }
            else if (model.StartsWith("C9200L"))
            {
                int members = StackSize(model);
                s.Hostname = members > 1 ? "SW-STACK-01" : "SW-ACCESS-01";
                s.Serial = "JAE2511" + rnd.Next(1000, 9999);
                s.Version = "17.9.5";
                for (int m = 1; m <= members; m++)
                {
                    for (int i = 1; i <= 48; i++) s.Ifs.Add(Make("Gi" + m + "/0/" + i, rnd.NextDouble() < 0.5));
                    for (int i = 1; i <= 4; i++) s.Ifs.Add(Make("Te" + m + "/1/" + i, i == 1));
                }
                s.Find("Te1/1/1").Lines.AddRange(new[] { "description Uplink-Core", "switchport mode trunk" });
                if (members > 1) s.Find("Te2/1/1").Lines.AddRange(new[] { "description Uplink-Core-B", "switchport mode trunk" });
                s.Find("Gi1/0/5").Lines.AddRange(new[] { "description Meeting-Room", "switchport access vlan 10", "switchport mode access", "spanning-tree portfast" });
            }
            else
            {
                s.Hostname = "SW-CORE-01";
                s.Serial = "FOC2245Y" + rnd.Next(100, 999) + "L";
                s.Version = "17.9.4a";
                for (int i = 1; i <= 48; i++) s.Ifs.Add(Make("Gi1/0/" + i, rnd.NextDouble() < 0.6));
                for (int i = 1; i <= 8; i++) s.Ifs.Add(Make("Te1/1/" + i, i <= 2));
                s.Find("Gi1/0/1").Lines.AddRange(new[] { "description AP-Hall-01", "switchport trunk allowed vlan 2", "switchport mode trunk", "spanning-tree portfast trunk" });
                s.Find("Gi1/0/2").Lines.AddRange(new[] { "description AP-Hall-02", "switchport trunk allowed vlan 2", "switchport mode trunk", "spanning-tree portfast trunk" });
                s.Find("Gi1/0/10").Lines.AddRange(new[] { "description Reception-PC", "switchport access vlan 10", "switchport mode access", "spanning-tree portfast" });
                s.Find("Gi1/0/47").Lines.AddRange(new[] { "description Unused", "switchport access vlan 999", "switchport mode access", "shutdown" });
                s.Find("Te1/1/1").Lines.AddRange(new[] { "description Uplink-Floor2", "switchport mode trunk" });
            }
            return s;
        }

        public static int StackSize(string model)
        {
            return model != null && model.EndsWith("-STACK") ? 2 : 1;
        }

        public static string RealModel(string model)
        {
            return model != null && model.EndsWith("-STACK") ? model.Substring(0, model.Length - 6) : model;
        }

        private static DemoIf Make(string name, bool link)
        {
            DemoIf d = new DemoIf();
            d.Name = name;
            d.Link = link;
            return d;
        }

        private void Out(string s)
        {
            Action<string> o = Output;
            if (o != null) o(s);
        }

        private string PromptText
        {
            get
            {
                string h = st.Hostname;
                switch (mode)
                {
                    case "user": return h + ">";
                    case "enable": return h + "#";
                    case "config": return h + "(config)#";
                    case "if": return h + "(config-if)#";
                    case "range": return h + "(config-if-range)#";
                    case "vlan": return h + "(config-vlan)#";
                    default: return h + "#";
                }
            }
        }

        private void Prompt()
        {
            Out(PromptText);
        }

        public void Key(char c)
        {
            if (pagerActive)
            {
                PagerKey(c);
                return;
            }
            if (escState == 1) { escState = c == '[' || c == 'O' ? 2 : 0; return; }
            if (escState == 2)
            {
                escState = 0;
                if (c == 'A') History(-1);
                else if (c == 'B') History(1);
                else if (c >= '0' && c <= '9') escState = 3;
                return;
            }
            if (escState == 3) { if (c == '~' || char.IsLetter(c)) escState = 0; return; }
            if (askingEnable)
            {
                EnableKey(c);
                return;
            }
            if (c == '\n' && lastCr) { lastCr = false; return; }
            lastCr = c == '\r';
            if (onEnter != null)
            {
                if (c != '\r' && c != '\n') return;
                Action a = onEnter;
                onEnter = null;
                Out("\r\n");
                a();
                if (onEnter == null) Prompt();
                return;
            }
            switch (c)
            {
                case '\x1b': escState = 1; return;
                case '\r':
                case '\n':
                    {
                        Out("\r\n");
                        string cmd = line.ToString();
                        line.Length = 0;
                        histPos = -1;
                        if (cmd.Trim().Length > 0)
                        {
                            history.Add(cmd);
                            if (history.Count > 30) history.RemoveAt(0);
                        }
                        if (Latency > 0 && cmd.Trim().Length > 0) Thread.Sleep(Latency);
                        Execute(cmd);
                        if (!askingEnable && !pagerActive && onEnter == null) Prompt();
                        return;
                    }
                case '\b':
                case '\x7f':
                    if (line.Length > 0) { line.Length--; Out("\b \b"); }
                    return;
                case '\x15':
                    while (line.Length > 0) { line.Length--; Out("\b \b"); }
                    return;
                case '\x03':
                    line.Length = 0;
                    Out("^C\r\n");
                    if (mode != "user" && mode != "enable") mode = "enable";
                    Prompt();
                    return;
                case '\x1a':
                    line.Length = 0;
                    Out("^Z\r\n");
                    if (mode != "user" && mode != "enable") mode = "enable";
                    Prompt();
                    return;
                case '\x1e':
                    return;
                case '\x10': History(-1); return;
                case '\x0e': History(1); return;
                case '\t':
                    Complete();
                    return;
                case '?':
                    Out("?\r\n");
                    Help(line.ToString());
                    Prompt();
                    Out(line.ToString());
                    return;
            }
            if (c < ' ') return;
            line.Append(c);
            Out(c.ToString());
        }

        private void History(int dir)
        {
            if (history.Count == 0) return;
            if (histPos < 0) histPos = history.Count;
            histPos = Math.Max(0, Math.Min(history.Count, histPos + dir));
            while (line.Length > 0) { line.Length--; Out("\b \b"); }
            if (histPos < history.Count)
            {
                line.Append(history[histPos]);
                Out(history[histPos]);
            }
        }

        private void EnableKey(char c)
        {
            if (c == '\n' && lastCr) { lastCr = false; return; }
            lastCr = c == '\r';
            if (c == '\r' || c == '\n')
            {
                Out("\r\n");
                string pw = line.ToString();
                line.Length = 0;
                if (pw == enableSecret)
                {
                    askingEnable = false;
                    mode = "enable";
                    Prompt();
                }
                else if (++enableTries >= 3)
                {
                    askingEnable = false;
                    Out("% Bad secrets\r\n\r\n");
                    Prompt();
                }
                else Out("Password: ");
                return;
            }
            if (c == '\b' || c == '\x7f') { if (line.Length > 0) line.Length--; return; }
            if (c >= ' ') line.Append(c);
        }

        private void PagerKey(char c)
        {
            Out("\r          \r");
            if (c == ' ') ShowPage(termLength - 1);
            else if (c == '\r' || c == '\n') ShowPage(1);
            else
            {
                pager = null;
                pagerActive = false;
                Prompt();
            }
        }

        private void Print(List<string> lines)
        {
            if (termLength <= 0 || lines.Count < termLength)
            {
                StringBuilder sb = new StringBuilder();
                foreach (string l in lines) sb.Append(l).Append("\r\n");
                Out(sb.ToString());
                return;
            }
            pager = new Queue<string>(lines);
            ShowPage(termLength - 1);
        }

        private void ShowPage(int n)
        {
            StringBuilder sb = new StringBuilder();
            while (n-- > 0 && pager != null && pager.Count > 0) sb.Append(pager.Dequeue()).Append("\r\n");
            Out(sb.ToString());
            if (pager != null && pager.Count > 0)
            {
                pagerActive = true;
                Out(" --More-- ");
            }
            else
            {
                bool was = pagerActive;
                pager = null;
                pagerActive = false;
                if (was) Prompt();
            }
        }

        private sealed class Node
        {
            public string Word;
            public string Kind;
            public string Help;
            public List<Node> Next = new List<Node>();
            public bool Final;
            public Node(string word, string kind, string help) { Word = word; Kind = kind; Help = help; }
        }

        private static readonly Dictionary<string, Node> trees = new Dictionary<string, Node>();

        private static Node Tree(string treeMode)
        {
            lock (trees)
            {
                Node root;
                if (trees.TryGetValue(treeMode, out root)) return root;
                root = new Node("", "", "");
                foreach (string spec in Grammar(treeMode)) AddSpec(root, spec);
                trees[treeMode] = root;
                return root;
            }
        }

        private static void AddSpec(Node root, string spec)
        {
            string[] parts = spec.Split('|');
            string[] words = parts[0].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            Node n = root;
            for (int i = 0; i < words.Length; i++)
            {
                string w = words[i];
                string kind = w.StartsWith("<") ? w.Trim('<', '>') : "";
                string help = i == words.Length - 1 && parts.Length > 1 ? parts[1] : "";
                Node found = null;
                foreach (Node c in n.Next) if (c.Word == w) found = c;
                if (found == null)
                {
                    found = new Node(w, kind, help);
                    n.Next.Add(found);
                }
                else if (help.Length > 0 && found.Help.Length == 0) found.Help = help;
                n = found;
            }
            n.Final = true;
        }

        private static IEnumerable<string> Grammar(string m)
        {
            if (m == "user" || m == "enable")
            {
                yield return "enable|Turn on privileged commands";
                yield return "exit|Exit from the EXEC";
                yield return "logout|Exit from the EXEC";
                yield return "ping <word>|Send echo messages";
                yield return "show version|System hardware and software status";
                yield return "show clock|Display the system clock";
                yield return "show interfaces status|Show interface line status";
                yield return "show interfaces <if>|Interface status and configuration";
                yield return "show interfaces <if> status|Show interface line status";
                yield return "show vlan brief|VTP all VLAN status in brief";
                yield return "show ip interface brief|Brief summary of IP status and configuration";
                yield return "show inventory|Show the physical inventory";
                yield return "terminal length <num>|Set number of lines on a screen";
                yield return "terminal width <num>|Set width of the display terminal";
                yield return "terminal no length|Set number of lines on a screen";
                if (m == "enable")
                {
                    yield return "disable|Turn off privileged commands";
                    yield return "configure terminal|Configure from the terminal";
                    yield return "show running-config|Current operating configuration";
                    yield return "show running-config interface <if>|Show interface configuration";
                    yield return "show startup-config|Contents of startup configuration";
                    yield return "write memory|Write to NV memory";
                    yield return "copy running-config startup-config|Update (merge with) configuration";
                    yield return "copy running-config <word>|Copy to a file";
                    yield return "configure replace <word> force|Replace the running-config with a new config file";
                    yield return "delete /force <word>|Delete a file";
                    yield return "reload|Halt and perform a cold restart";
                }
                yield break;
            }
            if (m == "config")
            {
                yield return "interface <if>|Select an interface to configure";
                yield return "interface range <range>|interface range command";
                yield return "default interface <if>|Set an interface to its default configuration";
                yield return "default interface range <range>|interface range command";
                yield return "hostname <word>|Set system's network name";
                yield return "vlan <num>|VLAN commands";
                yield return "no vlan <num>|VLAN commands";
                yield return "end|Exit from configure mode";
                yield return "exit|Exit from configure mode";
                yield return "do <rest>|To run exec commands in config mode";
                yield break;
            }
            if (m == "vlan")
            {
                yield return "name <word>|Ascii name of the VLAN";
                yield return "exit|Apply changes, bump revision number, and exit mode";
                yield return "end|Exit from configure mode";
                yield return "do <rest>|To run exec commands in config mode";
                yield break;
            }
            foreach (string pre in new[] { "", "no " })
            {
                yield return pre + "description <rest>|Interface specific description";
                yield return pre + "shutdown|Shutdown the selected interface";
                yield return pre + "switchport|Set switching mode characteristics";
                yield return pre + "switchport mode access|Set trunking mode to ACCESS unconditionally";
                yield return pre + "switchport mode trunk|Set trunking mode to TRUNK unconditionally";
                yield return pre + "switchport mode dynamic auto|Set trunking mode dynamic negotiation parameter to AUTO";
                yield return pre + "switchport mode dynamic desirable|Set trunking mode dynamic negotiation parameter to DESIRABLE";
                yield return pre + "switchport access vlan <vlan>|Set VLAN when interface is in access mode";
                yield return pre + "switchport voice vlan <vlan>|Vlan for voice traffic";
                yield return pre + "switchport trunk native vlan <vlan>|Set native VLAN when interface is in trunking mode";
                yield return pre + "switchport trunk allowed vlan <vlans>|Set allowed VLANs when interface is in trunking mode";
                yield return pre + "switchport trunk allowed vlan add <vlans>|add VLANs to the current list";
                yield return pre + "switchport trunk allowed vlan remove <vlans>|remove VLANs from the current list";
                yield return pre + "switchport trunk allowed vlan all|all VLANs";
                yield return pre + "switchport trunk allowed vlan none|no VLANs";
                yield return pre + "switchport trunk encapsulation dot1q|Interface uses only 802.1q trunking encapsulation";
                yield return pre + "switchport nonegotiate|Device will not engage in negotiation protocol on this interface";
                yield return pre + "switchport port-security|Security related command";
                yield return pre + "switchport port-security maximum <num>|Max secure addresses";
                yield return pre + "switchport port-security violation shutdown|Security violation shutdown mode";
                yield return pre + "switchport port-security violation restrict|Security violation restrict mode";
                yield return pre + "switchport port-security mac-address sticky|Configure dynamic secure addresses as sticky";
                yield return pre + "spanning-tree portfast|Spanning tree portfast options";
                yield return pre + "spanning-tree portfast trunk|Enable portfast on the interface even in trunk mode";
                yield return pre + "spanning-tree portfast edge|Enable portfast edge on the interface";
                yield return pre + "spanning-tree portfast edge trunk|Enable portfast edge on the interface even in trunk mode";
                yield return pre + "spanning-tree bpduguard enable|Enable BPDU guard for this interface";
                yield return pre + "spanning-tree bpduguard disable|Disable BPDU guard for this interface";
                yield return pre + "spanning-tree guard root|Set guard mode to root guard on interface";
                yield return pre + "spanning-tree guard loop|Set guard mode to loop guard on interface";
                yield return pre + "speed auto|Enable AUTO speed configuration";
                yield return pre + "speed 10|Force 10 Mbps operation";
                yield return pre + "speed 100|Force 100 Mbps operation";
                yield return pre + "speed 1000|Force 1000 Mbps operation";
                yield return pre + "duplex auto|Enable AUTO duplex configuration";
                yield return pre + "duplex full|Force full duplex operation";
                yield return pre + "duplex half|Force half-duplex operation";
                yield return pre + "power inline auto|Automatically detect and power inline devices";
                yield return pre + "power inline never|Never apply inline power";
                yield return pre + "storm-control broadcast level <word>|Set storm suppression level on this interface";
                yield return pre + "storm-control multicast level <word>|Set storm suppression level on this interface";
                yield return pre + "channel-group <num> mode active|Enable LACP unconditionally";
                yield return pre + "channel-group <num> mode passive|Enable LACP only if a LACP device is detected";
                yield return pre + "channel-group <num> mode on|Enable Etherchannel only";
                yield return pre + "cdp enable|Enable CDP on interface";
                yield return pre + "lldp transmit|Enable LLDP transmission on interface";
                yield return pre + "lldp receive|Enable LLDP reception on interface";
                yield return pre + "ip dhcp snooping trust|DHCP Snooping trust config";
                yield return pre + "load-interval <num>|Specify interval for load calculation for an interface";
                yield return pre + "mls qos trust cos|cos keyword";
                yield return pre + "mls qos trust dscp|dscp keyword";
                yield return pre + "auto qos voip cisco-phone|Trust the QoS marking of Cisco IP Phone";
                yield return pre + "udld port|Enable UDLD protocol on this interface";
                yield return pre + "logging event link-status|UPDOWN and CHANGE messages";
            }
            foreach (string s in new[] { "description", "switchport mode", "switchport access vlan", "switchport voice vlan", "switchport trunk native vlan",
                "switchport trunk allowed vlan", "switchport trunk encapsulation", "switchport port-security maximum", "switchport port-security violation",
                "spanning-tree portfast", "spanning-tree bpduguard", "spanning-tree guard", "speed", "duplex", "power inline", "storm-control broadcast level",
                "storm-control multicast level", "channel-group", "load-interval", "mls qos trust" })
                yield return "no " + s;
            yield return "interface <if>|Select an interface to configure";
            yield return "interface range <range>|interface range command";
            yield return "default interface <if>|Set an interface to its default configuration";
            yield return "exit|Exit from interface configuration mode";
            yield return "end|Exit from configure mode";
            yield return "do <rest>|To run exec commands in config mode";
        }

        private sealed class ParseResult
        {
            public List<string> Words = new List<string>();
            public List<string> Values = new List<string>();
            public string Error;
            public int ErrorAt = -1;
            public Node Last;
        }

        private ParseResult ParseCmd(string text, Node root)
        {
            ParseResult r = new ParseResult();
            List<KeyValuePair<int, string>> tokens = Tokens(text);
            Node n = root;
            for (int t = 0; t < tokens.Count; t++)
            {
                string tok = tokens[t].Value;
                List<Node> lit = new List<Node>();
                Node param = null;
                foreach (Node c in n.Next)
                {
                    if (c.Kind.Length == 0)
                    {
                        if (c.Word.Equals(tok, StringComparison.OrdinalIgnoreCase)) { lit.Clear(); lit.Add(c); break; }
                        if (c.Word.StartsWith(tok, StringComparison.OrdinalIgnoreCase)) lit.Add(c);
                    }
                    else if (param == null && Accepts(c.Kind, tok)) param = c;
                }
                if (lit.Count > 1)
                {
                    r.Error = "% Ambiguous command:  \"" + text.Trim() + "\"";
                    return r;
                }
                Node next = lit.Count == 1 ? lit[0] : param;
                if (next == null)
                {
                    r.Error = "invalid";
                    r.ErrorAt = tokens[t].Key;
                    return r;
                }
                if (next.Kind == "rest" || next.Kind == "range")
                {
                    r.Words.Add(next.Word);
                    string rest = text.Substring(tokens[t].Key).Trim();
                    r.Values.Add(rest);
                    n = next;
                    break;
                }
                r.Words.Add(next.Kind.Length == 0 ? next.Word : next.Word);
                r.Values.Add(next.Kind.Length == 0 ? next.Word : tok);
                n = next;
            }
            r.Last = n;
            if (!n.Final) r.Error = "% Incomplete command.";
            return r;
        }

        private static List<KeyValuePair<int, string>> Tokens(string text)
        {
            List<KeyValuePair<int, string>> r = new List<KeyValuePair<int, string>>();
            int i = 0;
            while (i < text.Length)
            {
                while (i < text.Length && text[i] == ' ') i++;
                if (i >= text.Length) break;
                int s = i;
                while (i < text.Length && text[i] != ' ') i++;
                r.Add(new KeyValuePair<int, string>(s, text.Substring(s, i - s)));
            }
            return r;
        }

        private bool Accepts(string kind, string tok)
        {
            int v;
            switch (kind)
            {
                case "num": return int.TryParse(tok, out v);
                case "vlan": return int.TryParse(tok, out v) && v >= 1 && v <= 4094;
                case "vlans":
                    foreach (char ch in tok) if (!char.IsDigit(ch) && ch != ',' && ch != '-') return false;
                    foreach (string part in tok.Split(',', '-'))
                    {
                        int n;
                        if (!int.TryParse(part, out n) || n < 1 || n > 4094) return false;
                    }
                    return tok.Length > 0;
                case "if": return st.Find(tok) != null || (tok.Length > 0 && char.IsLetter(tok[0]) && Ports.Parse(tok) != null);
                case "range": return tok.Length > 0 && char.IsLetter(tok[0]);
                case "word": case "rest": return tok.Length > 0;
            }
            return false;
        }

        private void Invalid(string text, int at)
        {
            Out(new string(' ', PromptText.Length + Math.Max(0, at)) + "^\r\n");
            Out("% Invalid input detected at '^' marker.\r\n\r\n");
        }

        private string TreeMode
        {
            get
            {
                if (mode == "range") return "if";
                return mode;
            }
        }

        private void Execute(string raw)
        {
            string text = raw.TrimEnd();
            if (text.Trim().Length == 0) return;
            if (text.TrimStart().StartsWith("!")) return;
            string pipe = null;
            int bar = text.IndexOf(" | ", StringComparison.Ordinal);
            if (bar > 0) { pipe = text.Substring(bar + 3).Trim(); text = text.Substring(0, bar); }
            ParseResult p = ParseCmd(text, Tree(TreeMode));
            if (p.Error == "invalid" && mode == "vlan")
            {
                ParseResult global = ParseCmd(text, Tree("config"));
                if (global.Error == null) { mode = "config"; p = global; }
            }
            if (p.Error == "invalid") { Invalid(text, p.ErrorAt); return; }
            if (p.Error != null) { Out(p.Error + "\r\n\r\n"); return; }
            string first = p.Words[0];
            if (first == "do")
            {
                string saved = mode;
                mode = "enable";
                Execute(p.Values[1] + (pipe != null ? " | " + pipe : ""));
                mode = saved;
                return;
            }
            if (mode == "user" || mode == "enable") Exec(p, pipe);
            else if (mode == "config") Config(p);
            else if (mode == "vlan") VlanMode(p);
            else IfMode(p, text);
        }

        private void Exec(ParseResult p, string pipe)
        {
            string w0 = p.Words[0];
            switch (w0)
            {
                case "enable":
                    if (mode == "enable") return;
                    if (enableSecret.Length == 0) { mode = "enable"; return; }
                    askingEnable = true;
                    enableTries = 0;
                    Out("Password: ");
                    return;
                case "disable": mode = "user"; return;
                case "exit":
                case "logout":
                    Out("\r\n");
                    Action q = Quit;
                    if (q != null) q();
                    return;
                case "delete":
                    lock (flash) flash.Remove(id + "|" + p.Values[2]);
                    return;
                case "configure":
                    if (p.Words[1] == "replace")
                    {
                        DemoState from;
                        lock (flash) flash.TryGetValue(id + "|" + p.Values[2], out from);
                        if (from == null) { Out("%Error opening " + p.Values[2] + " (No such file or directory)\r\n"); return; }
                        from = from.Clone();
                        st.Hostname = from.Hostname;
                        foreach (DemoIf i in from.Ifs) st.Find(i.Name).Lines = i.Lines;
                        Thread.Sleep(300);
                        Out("Total number of passes: 1\r\nRollback Done\r\n\r\n");
                        return;
                    }
                    Out("Enter configuration commands, one per line.  End with CNTL/Z.\r\n");
                    mode = "config";
                    return;
                case "terminal":
                    if (p.Words[1] == "length") termLength = Math.Max(0, int.Parse(p.Values[2]));
                    else if (p.Words[1] == "width") termWidth = Math.Max(0, int.Parse(p.Values[2]));
                    else termLength = 24;
                    return;
                case "write":
                case "copy":
                    if (w0 == "copy" && p.Words[2] != "startup-config")
                    {
                        string target = p.Values[2], key = id + "|" + target;
                        Action save = delegate
                        {
                            lock (flash) flash[key] = st.Clone();
                            Out("14872 bytes copied in 0.412 secs (36097 bytes/sec)\r\n");
                        };
                        Out("Destination filename [" + target.Substring(target.IndexOf(':') + 1) + "]? ");
                        onEnter = delegate
                        {
                            bool there;
                            lock (flash) there = flash.ContainsKey(key);
                            if (!there) { save(); return; }
                            Out("%Warning:There is a file already existing with this name \r\nDo you want to over write? [confirm]");
                            onEnter = save;
                        };
                        return;
                    }
                    if (w0 == "copy") Out("Destination filename [startup-config]? \r\n");
                    Out("Building configuration...\r\n");
                    Thread.Sleep(400);
                    SaveStartup();
                    Out("[OK]\r\n");
                    return;
                case "reload":
                    Out("% Reload is disabled on the Switchsmith lab switch.\r\n");
                    return;
                case "ping":
                    Out("Type escape sequence to abort.\r\nSending 5, 100-byte ICMP Echos to " + p.Values[1] + ", timeout is 2 seconds:\r\n");
                    for (int i = 0; i < 5; i++) { Thread.Sleep(90); Out("!"); }
                    Out("\r\nSuccess rate is 100 percent (5/5), round-trip min/avg/max = 1/1/2 ms\r\n");
                    return;
                case "show":
                    Print(Filter(Show(p), pipe));
                    return;
            }
        }

        private static List<string> Filter(List<string> lines, string pipe)
        {
            if (pipe == null) return lines;
            string[] w = pipe.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
            if (w.Length < 2) return lines;
            List<string> r = new List<string>();
            string what = w[1];
            bool inc = "include".StartsWith(w[0], StringComparison.OrdinalIgnoreCase);
            bool exc = "exclude".StartsWith(w[0], StringComparison.OrdinalIgnoreCase);
            bool sec = "section".StartsWith(w[0], StringComparison.OrdinalIgnoreCase);
            bool inSec = false;
            foreach (string l in lines)
            {
                bool has = l.IndexOf(what, StringComparison.OrdinalIgnoreCase) >= 0;
                if (inc && has) r.Add(l);
                else if (exc && !has) r.Add(l);
                else if (sec)
                {
                    if (l.Length > 0 && l[0] != ' ') inSec = has;
                    if (inSec) r.Add(l);
                }
            }
            return r;
        }

        private List<string> Show(ParseResult p)
        {
            List<string> o = new List<string>();
            string w1 = p.Words[1];
            if (w1 == "version")
            {
                bool old = st.Model.StartsWith("WS-");
                if (old)
                {
                    o.Add("Cisco IOS Software, C2960X Software (C2960X-UNIVERSALK9-M), Version " + st.Version + ", RELEASE SOFTWARE (fc1)");
                    o.Add("Technical Support: http://www.cisco.com/techsupport");
                }
                else
                {
                    o.Add("Cisco IOS XE Software, Version " + st.Version);
                    o.Add("Cisco IOS Software [Cupertino], Catalyst L3 Switch Software (CAT9K_IOSXE), Version " + st.Version + ", RELEASE SOFTWARE (fc3)");
                }
                o.Add("");
                o.Add(st.Hostname + " uptime is 12 weeks, 3 days, 4 hours, 18 minutes");
                o.Add("System image file is \"flash:packages.conf\"");
                o.Add("");
                o.Add("cisco " + RealModel(st.Model) + " (" + (old ? "APM86XXX" : "X86") + ") processor with 1361248K bytes of memory.");
                o.Add("Processor board ID " + st.Serial);
                o.Add(st.Ifs.Count + " Ethernet interfaces");
                o.Add("");
                o.Add("Switch Ports Model              SW Version        SW Image");
                o.Add("------ ----- -----              ----------        ----------");
                int members = StackSize(st.Model);
                for (int m = 1; m <= members; m++)
                    o.Add((m == 1 ? "*" : " ") + "    " + m + " " + (st.Ifs.Count / members).ToString().PadRight(5) + " " + RealModel(st.Model).PadRight(18) + " " + st.Version.PadRight(17) + " " + (old ? "C2960X-UNIVERSALK9-M" : "CAT9K_LITE_IOSXE"));
                o.Add("");
                o.Add("Configuration register is 0x102");
                return o;
            }
            if (w1 == "clock") { o.Add("*" + DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + " CET " + DateTime.Now.ToString("ddd MMM d yyyy", CultureInfo.InvariantCulture)); return o; }
            if (w1 == "inventory")
            {
                o.Add("NAME: \"c" + st.Model.Substring(st.Model.StartsWith("WS-") ? 4 : 1, 4) + "xx Stack\", DESCR: \"c" + st.Model + " Stack\"");
                o.Add("PID: " + st.Model.PadRight(18) + ", VID: V02  , SN: " + st.Serial);
                o.Add("");
                return o;
            }
            if (w1 == "vlan")
            {
                o.Add("");
                o.Add("VLAN Name                             Status    Ports");
                o.Add("---- -------------------------------- --------- -------------------------------");
                foreach (KeyValuePair<int, string> kv in st.Vlans)
                {
                    List<string> members = new List<string>();
                    foreach (DemoIf i in st.Ifs)
                        if (Value(i, "switchport mode") != "trunk" && AccessVlan(i) == kv.Key && i.Name != "Fa0") members.Add(i.Name);
                    string ports = Ports.Compact(members);
                    o.Add(kv.Key.ToString().PadRight(5) + kv.Value.PadRight(33) + "active    " + (ports.Length > 31 ? ports.Substring(0, 28) + "..." : ports));
                }
                return o;
            }
            if (w1 == "ip")
            {
                o.Add("Interface              IP-Address      OK? Method Status                Protocol");
                o.Add("Vlan1                  10.0.1." + (st.Model.StartsWith("WS-") ? "12" : "2") + "        YES NVRAM  up                    up");
                foreach (DemoIf i in st.Ifs)
                {
                    bool up = Status(i) == "connected";
                    o.Add(Ports.Parse(i.Name).Long.PadRight(23) + "unassigned      YES unset  " + (Has(i, "shutdown") ? "administratively down down" : (up ? "up                    up" : "down                  down")));
                }
                return o;
            }
            if (w1 == "interfaces")
            {
                if (p.Words.Count == 3 && p.Words[2] == "status") return StatusTable(st.Ifs);
                DemoIf one = st.Find(p.Values[2]);
                if (one == null) { o.Add("                        ^"); o.Add("% Invalid input detected at '^' marker."); return o; }
                if (p.Words.Count > 3) { List<DemoIf> l = new List<DemoIf>(); l.Add(one); return StatusTable(l); }
                PortName pn = Ports.Parse(one.Name);
                string state = Has(one, "shutdown") ? "administratively down, line protocol is down (disabled)" : (Status(one) == "connected" ? "up, line protocol is up (connected)" : "down, line protocol is down (notconnect)");
                o.Add(pn.Long + " is " + state);
                o.Add("  Hardware is " + (pn.Type == "Te" ? "Ten Gigabit Ethernet" : "Gigabit Ethernet") + ", address is 00a3.d1f" + (pn.Number % 10) + "." + (8000 + pn.Number).ToString("x4"));
                string d = Value(one, "description");
                if (d.Length > 0) o.Add("  Description: " + d);
                o.Add("  MTU 1500 bytes, BW 1000000 Kbit/sec, DLY 10 usec,");
                o.Add("  Full-duplex, 1000Mb/s, media type is 10/100/1000BaseTX");
                return o;
            }
            if (w1 == "running-config" || w1 == "startup-config")
            {
                DemoState src = w1 == "running-config" ? st : (LoadStartup() ?? st);
                if (p.Words.Count > 2)
                {
                    DemoIf one = src.Find(p.Values[3]);
                    if (one == null) { o.Add("                                ^"); o.Add("% Invalid input detected at '^' marker."); return o; }
                    StringBuilder body = new StringBuilder();
                    body.Append("interface " + Ports.Parse(one.Name).Long + "\n");
                    foreach (string l in one.Lines) body.Append(" " + l + "\n");
                    o.Add("Building configuration...");
                    o.Add("");
                    o.Add("Current configuration : " + (body.Length + 4) + " bytes");
                    o.Add("!");
                    o.Add("interface " + Ports.Parse(one.Name).Long);
                    foreach (string l in one.Lines) o.Add(" " + l);
                    o.Add("end");
                    o.Add("");
                    return o;
                }
                o.Add("Building configuration...");
                o.Add("");
                o.Add("Current configuration : 14872 bytes");
                o.Add("!");
                o.Add("version " + src.Version.Split('(')[0].Split('.')[0] + "." + (src.Version.Contains(".") ? src.Version.Split('.')[1].Split('(')[0] : "2"));
                o.Add("service timestamps debug datetime msec");
                o.Add("service timestamps log datetime msec");
                o.Add("service password-encryption");
                o.Add("!");
                o.Add("hostname " + src.Hostname);
                o.Add("!");
                o.Add("enable secret 9 $9$Q2xhdWRlU3dpdGNoRGVjaw$lab");
                o.Add("!");
                o.Add("spanning-tree mode rapid-pvst");
                o.Add("spanning-tree extend system-id");
                o.Add("!");
                foreach (KeyValuePair<int, string> kv in src.Vlans)
                {
                    if (kv.Key == 1) continue;
                    o.Add("vlan " + kv.Key);
                    o.Add(" name " + kv.Value);
                    o.Add("!");
                }
                foreach (DemoIf i in src.Ifs)
                {
                    o.Add("interface " + Ports.Parse(i.Name).Long);
                    foreach (string l in i.Lines) o.Add(" " + l);
                    o.Add("!");
                }
                o.Add("interface Vlan1");
                o.Add(" ip address 10.0.1." + (src.Model.StartsWith("WS-") ? "12" : "2") + " 255.255.255.0");
                o.Add("!");
                o.Add("ip ssh version 2");
                o.Add("!");
                o.Add("line con 0");
                o.Add(" stopbits 1");
                o.Add("line vty 0 15");
                o.Add(" login local");
                o.Add(" transport input ssh");
                o.Add("!");
                o.Add("end");
                o.Add("");
                return o;
            }
            return o;
        }

        private List<string> StatusTable(List<DemoIf> list)
        {
            List<string> o = new List<string>();
            o.Add("");
            o.Add("Port         Name               Status       Vlan       Duplex  Speed Type");
            foreach (DemoIf i in list)
            {
                string status = Status(i);
                string vlan = i.Name == "Fa0" ? "routed" : (Value(i, "switchport mode") == "trunk" ? "trunk" : AccessVlan(i).ToString());
                bool up = status == "connected";
                PortName pn = Ports.Parse(i.Name);
                string type = pn.Type == "Te" ? (up ? "SFP-10GBase-SR" : "Not Present") : (i.Name == "Fa0" ? "10/100BaseTX" : (pn.Number > 24 && st.Model.StartsWith("WS-") ? (up ? "1000BaseSX SFP" : "Not Present") : "10/100/1000BaseTX"));
                string desc = Value(i, "description");
                if (desc.Length > 18) desc = desc.Substring(0, 18);
                o.Add(i.Name.PadRight(13) + desc.PadRight(19) + status.PadRight(13) + vlan.PadRight(11) + (up ? "a-full" : "  auto").PadRight(8) + (up ? (pn.Type == "Te" ? " a-10G" : "a-1000") : "  auto").PadRight(6) + " " + type);
            }
            return o;
        }

        private string Status(DemoIf i)
        {
            if (Has(i, "shutdown")) return "disabled";
            return i.Link ? "connected" : "notconnect";
        }

        private static bool Has(DemoIf i, string line)
        {
            foreach (string l in i.Lines) if (l == line) return true;
            return false;
        }

        private static string Value(DemoIf i, string key)
        {
            foreach (string l in i.Lines) if (l.StartsWith(key + " ")) return l.Substring(key.Length + 1);
            return "";
        }

        private static int AccessVlan(DemoIf i)
        {
            int v;
            return int.TryParse(Value(i, "switchport access vlan"), out v) ? v : 1;
        }

        private void Config(ParseResult p)
        {
            string w0 = p.Words[0];
            switch (w0)
            {
                case "end": mode = "enable"; return;
                case "exit": mode = "enable"; return;
                case "hostname": st.Hostname = p.Values[1]; return;
                case "vlan":
                    vlanEditing = int.Parse(p.Values[1]);
                    if (vlanEditing < 1 || vlanEditing > 4094) { Out("% Invalid VLAN\r\n"); return; }
                    if (!st.Vlans.ContainsKey(vlanEditing)) st.Vlans[vlanEditing] = "VLAN" + vlanEditing.ToString("0000");
                    mode = "vlan";
                    return;
                case "no":
                    {
                        int v = int.Parse(p.Values[2]);
                        if (v != 1) st.Vlans.Remove(v);
                        return;
                    }
                case "interface":
                case "default":
                    Interfaces(p);
                    return;
            }
        }

        private void VlanMode(ParseResult p)
        {
            string w0 = p.Words[0];
            if (w0 == "name") st.Vlans[vlanEditing] = p.Values[1];
            else if (w0 == "end") mode = "enable";
            else mode = "config";
        }

        private void Interfaces(ParseResult p)
        {
            bool isDefault = p.Words[0] == "default";
            int at = isDefault ? 2 : 1;
            bool range = p.Words.Count > at && p.Words[at] == "range";
            List<DemoIf> targets = new List<DemoIf>();
            if (range)
            {
                string spec = p.Values[at + 1];
                List<string> errors = new List<string>();
                string cleaned = spec.Replace(" - ", "-").Replace(" -", "-").Replace("- ", "-");
                List<string> names = Ports.Expand(cleaned, errors);
                if (errors.Count > 0 || names.Count == 0) { Out("% Command rejected: Bad interface range command\r\n"); return; }
                int segments = cleaned.Split(',').Length;
                if (segments > 5) { Out("% Command rejected: Bad interface range command\r\n"); return; }
                foreach (string n in names)
                {
                    DemoIf i = st.Find(n);
                    if (i == null) { Out("% Command rejected: Bad interface range command\r\n"); return; }
                    targets.Add(i);
                }
                currentLabel = cleaned;
            }
            else
            {
                DemoIf i = st.Find(p.Values[at]);
                if (i == null)
                {
                    Out("                    ^\r\n% Invalid input detected at '^' marker.\r\n\r\n");
                    return;
                }
                targets.Add(i);
            }
            if (isDefault)
            {
                foreach (DemoIf i in targets)
                {
                    i.Lines.Clear();
                    if (i.Name == "Fa0") i.Lines.Add("no ip address");
                    Out("Interface " + Ports.Parse(i.Name).Long + " set to default configuration\r\n");
                }
                return;
            }
            current = targets;
            mode = range ? "range" : "if";
        }

        private void IfMode(ParseResult p, string text)
        {
            string w0 = p.Words[0];
            if (w0 == "exit") { mode = "config"; return; }
            if (w0 == "end") { mode = "enable"; return; }
            if (w0 == "interface" || w0 == "default") { Interfaces(p); return; }
            bool neg = w0 == "no";
            List<string> words = new List<string>(neg ? p.Values.GetRange(1, p.Values.Count - 1) : p.Values);
            string cmd = string.Join(" ", words.ToArray());
            foreach (DemoIf i in current)
            {
                if (i.Name == "Fa0" && cmd.StartsWith("switchport")) { Out("% Invalid input detected at '^' marker.\r\n"); return; }
                Apply(i, words, neg);
            }
        }

        private static readonly string[] ValueKeys =
        {
            "description", "switchport mode", "switchport access vlan", "switchport voice vlan", "switchport trunk native vlan",
            "switchport trunk allowed vlan", "switchport trunk encapsulation", "switchport port-security maximum",
            "switchport port-security violation", "spanning-tree portfast", "spanning-tree bpduguard", "spanning-tree guard",
            "speed", "duplex", "power inline", "storm-control broadcast level", "storm-control multicast level", "channel-group",
            "load-interval", "mls qos trust"
        };

        private void Apply(DemoIf i, List<string> words, bool neg)
        {
            string cmd = string.Join(" ", words.ToArray());
            string key = null;
            foreach (string k in ValueKeys) if (cmd == k || cmd.StartsWith(k + " ")) { if (key == null || k.Length > key.Length) key = k; }
            if (neg)
            {
                if (cmd == "switchport") { i.Lines.RemoveAll(delegate(string l) { return l.StartsWith("switchport"); }); return; }
                string k2 = key ?? cmd;
                i.Lines.RemoveAll(delegate(string l) { return l == k2 || l.StartsWith(k2 + " "); });
                if (cmd == "cdp enable") Insert(i, "no cdp enable");
                if (cmd == "lldp transmit" || cmd == "lldp receive") Insert(i, "no " + cmd);
                return;
            }
            if (cmd == "cdp enable") { i.Lines.Remove("no cdp enable"); return; }
            if (cmd == "lldp transmit" || cmd == "lldp receive") { i.Lines.Remove("no " + cmd); return; }
            if (cmd == "switchport") return;
            if (cmd == "spanning-tree bpduguard disable") { i.Lines.RemoveAll(delegate(string l) { return l.StartsWith("spanning-tree bpduguard"); }); return; }
            if (cmd == "speed auto" || cmd == "duplex auto" || cmd == "power inline auto")
            {
                string k3 = key;
                i.Lines.RemoveAll(delegate(string l) { return l.StartsWith(k3 + " "); });
                return;
            }
            if (key == "switchport trunk allowed vlan" && words.Count >= 5 && (words[4] == "add" || words[4] == "remove"))
            {
                string existing = Value(i, "switchport trunk allowed vlan");
                SortedSet<int> set = VlanSet(existing.Length == 0 ? "1-4094" : existing);
                SortedSet<int> delta = VlanSet(words.Count > 5 ? words[5] : "");
                if (words[4] == "add") set.UnionWith(delta); else set.ExceptWith(delta);
                cmd = "switchport trunk allowed vlan " + VlanText(set);
            }
            else if (key == "switchport trunk allowed vlan" && words.Count == 5 && words[4] == "all")
            {
                i.Lines.RemoveAll(delegate(string l) { return l.StartsWith("switchport trunk allowed vlan"); });
                return;
            }
            else if (key == "switchport trunk allowed vlan" && words.Count >= 5)
            {
                cmd = "switchport trunk allowed vlan " + (words[4] == "none" ? "none" : VlanText(VlanSet(words[4])));
            }
            if (key == "switchport access vlan" || key == "switchport voice vlan")
            {
                int v = int.Parse(words[words.Count - 1]);
                if (!st.Vlans.ContainsKey(v))
                {
                    st.Vlans[v] = "VLAN" + v.ToString("0000");
                    Out("% Access VLAN does not exist. Creating vlan " + v + "\r\n");
                }
            }
            if (key != null)
            {
                string k4 = key;
                i.Lines.RemoveAll(delegate(string l) { return l == k4 || l.StartsWith(k4 + " "); });
            }
            else if (i.Lines.Contains(cmd)) return;
            if (cmd == "shutdown" && !i.Lines.Contains("shutdown")) { i.Lines.Add("shutdown"); return; }
            Insert(i, cmd);
        }

        private static readonly string[] Order =
        {
            "description", "switchport trunk encapsulation", "switchport trunk native vlan", "switchport trunk allowed vlan",
            "switchport access vlan", "switchport mode", "switchport nonegotiate", "switchport voice vlan", "switchport port-security",
            "load-interval", "speed", "duplex", "power inline", "storm-control", "auto qos", "mls qos", "channel-group", "cdp", "lldp",
            "udld", "logging", "spanning-tree portfast", "spanning-tree bpduguard", "spanning-tree guard", "ip dhcp", "shutdown"
        };

        private static int Rank(string l)
        {
            string t = l.StartsWith("no ") ? l.Substring(3) : l;
            for (int k = 0; k < Order.Length; k++) if (t.StartsWith(Order[k])) return k;
            return Order.Length - 1;
        }

        private static void Insert(DemoIf i, string cmd)
        {
            int r = Rank(cmd);
            int at = i.Lines.Count;
            for (int k = 0; k < i.Lines.Count; k++) if (Rank(i.Lines[k]) > r) { at = k; break; }
            i.Lines.Insert(at, cmd);
        }

        private static SortedSet<int> VlanSet(string text)
        {
            SortedSet<int> s = new SortedSet<int>();
            foreach (string part in text.Split(','))
            {
                string[] ab = part.Split('-');
                int a, b;
                if (ab.Length == 1 && int.TryParse(ab[0], out a)) s.Add(a);
                else if (ab.Length == 2 && int.TryParse(ab[0], out a) && int.TryParse(ab[1], out b))
                    for (int v = a; v <= b && v <= 4094; v++) s.Add(v);
            }
            return s;
        }

        private static string VlanText(SortedSet<int> set)
        {
            List<string> parts = new List<string>();
            int start = -1, prev = -1;
            foreach (int v in set)
            {
                if (start < 0) { start = prev = v; continue; }
                if (v == prev + 1) { prev = v; continue; }
                parts.Add(start == prev ? start.ToString() : start + "-" + prev);
                start = prev = v;
            }
            if (start >= 0) parts.Add(start == prev ? start.ToString() : start + "-" + prev);
            return string.Join(",", parts.ToArray());
        }

        private void Complete()
        {
            string text = line.ToString();
            if (text.EndsWith(" ") || text.Length == 0) return;
            int lastSpace = text.LastIndexOf(' ');
            string before = lastSpace >= 0 ? text.Substring(0, lastSpace + 1) : "";
            string partial = text.Substring(lastSpace + 1);
            Node n = Tree(TreeMode);
            if (before.Trim().Length > 0)
            {
                ParseResult p = ParseCmd(before, n);
                if (p.Error == "invalid" || p.Last == null) return;
                n = p.Last;
            }
            string match = null;
            int count = 0;
            foreach (Node c in n.Next)
                if (c.Kind.Length == 0 && c.Word.StartsWith(partial, StringComparison.OrdinalIgnoreCase)) { match = c.Word; count++; }
            if (count != 1)
            {
                PortName pn = Ports.Parse(partial);
                if (pn == null) return;
                bool ifParam = false;
                foreach (Node c in n.Next) if (c.Kind == "if") ifParam = true;
                if (!ifParam) return;
                match = pn.Long;
            }
            string add = match + " ";
            for (int k = 0; k < partial.Length; k++) Out("\b");
            Out(add + new string(' ', Math.Max(0, partial.Length - add.Length)));
            if (partial.Length > add.Length) Out(new string('\b', partial.Length - add.Length));
            line.Length = before.Length;
            line.Append(add);
        }

        private void Help(string text)
        {
            Node n = Tree(TreeMode);
            string partial = "";
            if (!text.EndsWith(" ") && text.Length > 0)
            {
                int ls = text.LastIndexOf(' ');
                partial = text.Substring(ls + 1);
                text = ls >= 0 ? text.Substring(0, ls + 1) : "";
            }
            if (text.Trim().Length > 0)
            {
                ParseResult p = ParseCmd(text, n);
                if (p.Error == "invalid" || p.Last == null)
                {
                    Out("% Unrecognized command\r\n");
                    return;
                }
                n = p.Last;
            }
            List<string> rows = new List<string>();
            foreach (Node c in n.Next)
            {
                if (!c.Word.StartsWith(partial, StringComparison.OrdinalIgnoreCase) && c.Kind.Length == 0) continue;
                string label = c.Kind.Length == 0 ? c.Word : KindLabel(c.Kind);
                string help = c.Help.Length > 0 ? c.Help : HelpFor(c);
                rows.Add("  " + label.PadRight(22) + help);
            }
            if (partial.Length > 0 && rows.Count > 0)
            {
                StringBuilder sb = new StringBuilder();
                foreach (Node c in n.Next) if (c.Kind.Length == 0 && c.Word.StartsWith(partial, StringComparison.OrdinalIgnoreCase)) sb.Append(c.Word).Append("  ");
                Out(sb.ToString().TrimEnd() + "\r\n\r\n");
                return;
            }
            if (n.Final) rows.Add("  <cr>");
            Out(string.Join("\r\n", rows.ToArray()) + "\r\n\r\n");
        }

        private static string KindLabel(string kind)
        {
            switch (kind)
            {
                case "vlan": return "<1-4094>";
                case "num": return "<0-4294967295>";
                case "if": return "<interface>";
                case "range": return "<interface range>";
                case "vlans": return "WORD";
                default: return "LINE";
            }
        }

        private static string HelpFor(Node c)
        {
            foreach (Node k in c.Next) if (k.Help.Length > 0) return k.Help;
            return "";
        }

        public string RunScript(string text)
        {
            StringBuilder sb = new StringBuilder();
            Output = delegate(string s) { sb.Append(s); };
            Latency = 0;
            foreach (char c in text) Key(c);
            return sb.ToString();
        }

        public void BootSilently()
        {
            st = Factory(model);
            mode = "enable";
        }

        public DemoState State { get { return st; } }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Switchsmith
{
    internal sealed class DeployPlan
    {
        public Host Host;
        public string TemplateName = "";
        public string Mode = "range";
        public bool Reset, Backup, Check, Verify, WriteMemory;
        public string Kind = "deploy";
        public bool Global;
        public HistoryEntry Undo;
        public readonly List<string> Steps = new List<string>();
        public readonly List<string> Ports = new List<string>();
        public readonly SortedDictionary<int, string> Vlans = new SortedDictionary<int, string>();
        public readonly Dictionary<string, List<string>> Lines = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        public static DeployPlan FromTemplate(Host host, Template t, Dictionary<string, string> values, IEnumerable<string> ports, string mode)
        {
            values = t.Resolve(values);
            DeployPlan p = new DeployPlan();
            p.Host = host;
            p.TemplateName = t.Name;
            if (t.ForSwitch)
            {
                p.Global = true;
                p.Mode = "single";
                foreach (string l in t.Lines) p.Steps.Add(Cisco.Render(l, values, ""));
                return p;
            }
            p.Mode = mode;
            p.Reset = t.ResetFirst;
            foreach (string port in Switchsmith.Ports.Sorted(ports))
            {
                List<string> lines = new List<string>();
                foreach (string l in t.Lines) lines.Add(Cisco.Render(l, values, port));
                p.Ports.Add(port);
                p.Lines[port] = lines;
            }
            return p;
        }

        public static DeployPlan ForAction(Host host, string name, IEnumerable<string> ports, params string[] commands)
        {
            DeployPlan p = new DeployPlan();
            p.Host = host;
            p.TemplateName = name;
            p.Kind = "action";
            p.Verify = true;
            foreach (string port in Switchsmith.Ports.Sorted(ports))
            {
                p.Ports.Add(port);
                p.Lines[port] = new List<string>(commands);
            }
            return p;
        }

        public bool Empty { get { return Global ? Steps.Count == 0 : Ports.Count == 0; } }

        public bool Configures
        {
            get { return Steps.Exists(delegate(string s) { return Cisco.Norm(s).StartsWith("conf"); }); }
        }

        public string Dangerous
        {
            get
            {
                return Steps.Find(delegate(string s)
                {
                    string n = Cisco.Norm(s);
                    if (n.StartsWith("do ")) n = n.Substring(3);
                    foreach (string w in new[] { "reload", "erase", "write erase", "wr erase", "delete", "format", "factory-reset" })
                        if (n == w || n.StartsWith(w + " ")) return true;
                    return false;
                });
            }
        }

        public List<KeyValuePair<List<string>, List<string>>> Groups()
        {
            List<KeyValuePair<List<string>, List<string>>> groups = new List<KeyValuePair<List<string>, List<string>>>();
            if (Mode != "range")
            {
                foreach (string port in Ports) groups.Add(new KeyValuePair<List<string>, List<string>>(new List<string> { port }, Lines[port]));
                return groups;
            }
            foreach (string port in Ports)
            {
                List<string> lines = Lines[port];
                string key = string.Join("\n", lines.ToArray());
                bool added = false;
                foreach (KeyValuePair<List<string>, List<string>> g in groups)
                {
                    if (string.Join("\n", g.Value.ToArray()) == key) { g.Key.Add(port); added = true; break; }
                }
                if (!added) groups.Add(new KeyValuePair<List<string>, List<string>>(new List<string> { port }, lines));
            }
            return groups;
        }

        public List<KeyValuePair<string, List<string>>> Blocks()
        {
            List<KeyValuePair<string, List<string>>> blocks = new List<KeyValuePair<string, List<string>>>();
            foreach (KeyValuePair<List<string>, List<string>> g in Groups())
            {
                if (Mode == "range")
                {
                    foreach (string spec in Switchsmith.Ports.RangeCommands(g.Key))
                        blocks.Add(new KeyValuePair<string, List<string>>("range " + spec, g.Value));
                }
                else blocks.Add(new KeyValuePair<string, List<string>>(g.Key[0], g.Value));
            }
            return blocks;
        }

        public List<string> Script()
        {
            List<string> s = new List<string>();
            if (Global)
            {
                s.AddRange(Steps);
                if (WriteMemory) s.Add("write memory");
                return s;
            }
            s.Add("configure terminal");
            foreach (KeyValuePair<int, string> v in Vlans)
            {
                s.Add("vlan " + v.Key.ToString(CultureInfo.InvariantCulture));
                if (v.Value.Length > 0) s.Add(" name " + v.Value);
                s.Add(" exit");
            }
            foreach (KeyValuePair<string, List<string>> b in Blocks())
            {
                if (Reset) s.Add("default interface " + b.Key);
                s.Add("interface " + b.Key);
                foreach (string l in b.Value) s.Add(" " + l);
                s.Add(" exit");
            }
            s.Add("end");
            if (WriteMemory) s.Add("write memory");
            return s;
        }

        public static List<string> BlockPorts(string block)
        {
            if (!block.StartsWith("range ")) return new List<string> { block };
            return Switchsmith.Ports.Expand(block.Substring(6).Replace(" - ", "-").Replace(" , ", ","), null);
        }
    }

    internal sealed class Deployer
    {
        private readonly Session s;
        private readonly DeployPlan plan;
        private const string FlashCopy = "flash:switchsmith-before.cfg";
        private bool inConfig;
        public readonly HistoryEntry Entry = new HistoryEntry();
        public event Action<string> Step;
        public event Action<PortResult> PortChanged;

        public Deployer(Session session, DeployPlan plan)
        {
            s = session;
            this.plan = plan;
            Entry.HostId = plan.Host.Id;
            Entry.HostName = plan.Host.Name;
            Entry.TemplateName = plan.TemplateName;
            Entry.Mode = plan.Mode;
            Entry.Kind = plan.Kind;
            Entry.Commands = string.Join("\n", plan.Script().ToArray());
            Entry.Global = plan.Global;
            for (int i = 0; i < plan.Steps.Count; i++)
            {
                PortResult r = new PortResult();
                r.Port = (i + 1).ToString(CultureInfo.InvariantCulture);
                r.Label = plan.Steps[i];
                Entry.Results.Add(r);
            }
            foreach (string p in plan.Ports)
            {
                PortResult r = new PortResult();
                r.Port = p;
                Entry.Results.Add(r);
            }
        }

        private PortResult Result(string port)
        {
            foreach (PortResult r in Entry.Results) if (string.Equals(r.Port, port, StringComparison.OrdinalIgnoreCase)) return r;
            return null;
        }

        private void Say(string text)
        {
            s.SetStatus(text);
            Action<string> h = Step;
            if (h != null) h(text);
        }

        private void Mark(string port, string status, string message)
        {
            PortResult r = Result(port);
            if (r == null) return;
            r.Status = status;
            if (status == "running") r.Touched = true;
            if (message != null) r.Message = message;
            Action<PortResult> h = PortChanged;
            if (h != null) h(r);
        }

        private static string LongName(string port)
        {
            PortName p = Ports.Parse(port);
            return p == null ? port : p.Long;
        }

        public void Run()
        {
            s.BeginBusy(L.T("deploying"));
            s.Writing = true;
            s.BeginTranscript();
            inConfig = false;
            try
            {
                Say(L.T("stepReady"));
                s.WaitReady(s.State == SessionState.Connected ? 20000 : 120000);
                s.Prepare();
                s.EnsureEnable();

                if (plan.Backup) KeepCopy();
                if (plan.Global)
                {
                    if (plan.Undo != null) Restore();
                    else RunSteps();
                    return;
                }
                if (plan.Check)
                {
                    int i = 0;
                    foreach (string p in plan.Ports)
                    {
                        Say(L.F("stepRead", p, ++i, plan.Ports.Count));
                        Result(p).Before = Cisco.InterfaceBody(s.Run("show running-config interface " + LongName(p), 20000));
                    }
                }

                Say(L.T("stepConfig"));
                string o = s.Run("configure terminal", 10000);
                if (!s.CursorLine.Contains("(config")) throw new InvalidOperationException(Cisco.FirstError(o) ?? L.T("noConfigMode"));
                inConfig = true;

                foreach (KeyValuePair<int, string> v in plan.Vlans)
                {
                    string id = v.Key.ToString(CultureInfo.InvariantCulture);
                    Say(L.F("stepVlan", id));
                    string error = Cisco.FirstError(s.Run("vlan " + id, 10000));
                    if (error == null && v.Value.Length > 0) error = Cisco.FirstError(s.Run("name " + v.Value, 10000));
                    if (s.CursorLine.Contains("(config-vlan"))
                    {
                        string leaving = Cisco.FirstError(s.Run("exit", 10000));
                        if (error == null) error = leaving;
                    }
                    if (error != null) Entry.VlanErrors.Add("VLAN " + id + ": " + error);
                }

                List<KeyValuePair<string, List<string>>> blocks = plan.Blocks();
                int n = 0;
                foreach (KeyValuePair<string, List<string>> b in blocks)
                {
                    n++;
                    List<string> ports = DeployPlan.BlockPorts(b.Key);
                    foreach (string p in ports) Mark(p, "running", null);
                    Say(plan.Mode == "range" ? L.F("stepRange", Ports.Compact(ports), n, blocks.Count) : L.F("stepPort", b.Key, n, blocks.Count));
                    string error = null;
                    if (plan.Reset)
                    {
                        string r = s.Run("default interface " + b.Key, 20000);
                        error = Cisco.FirstError(r);
                    }
                    if (error == null)
                    {
                        string r = s.Run("interface " + b.Key, 10000);
                        error = Cisco.FirstError(r);
                        if (error == null && !s.CursorLine.Contains("(config-if")) error = L.T("noIfMode");
                    }
                    List<string> lineErrors = new List<string>();
                    if (error == null)
                    {
                        foreach (string line in b.Value)
                        {
                            string r = s.Run(line, 15000);
                            string e = Cisco.FirstError(r);
                            if (e != null) lineErrors.Add(line + ": " + e);
                        }
                        s.Run("exit", 5000);
                    }
                    foreach (string p in ports)
                    {
                        if (error != null) Mark(p, "failed", error);
                        else if (lineErrors.Count > 0) Mark(p, "failed", string.Join("\n", lineErrors.ToArray()));
                        else Mark(p, "applied", "");
                    }
                }
                Say(L.T("stepEnd"));
                s.Run("end", 10000);
                inConfig = false;

                if (plan.Verify)
                {
                    int i = 0;
                    foreach (string p in plan.Ports)
                    {
                        PortResult r = Result(p);
                        Say(L.F("stepVerify", p, ++i, plan.Ports.Count));
                        r.After = Cisco.InterfaceBody(s.Run("show running-config interface " + LongName(p), 20000));
                        if (r.Status == "failed") continue;
                        string missing = Cisco.CheckApplied(plan.Lines[p], r.After);
                        if (missing == null) Mark(p, "ok", "");
                        else Mark(p, "warn", L.T("notVisible") + "\n" + missing);
                    }
                }
                else foreach (PortResult r in Entry.Results) if (r.Status == "applied") Mark(r.Port, "ok", "");

                WriteStartup();
            }
            catch (StopException)
            {
                Entry.Stopped = true;
                Entry.Summary = L.T("stopped");
                SafeExit();
            }
            catch (Exception ex)
            {
                Entry.Summary = ex.Message;
                Log.Error("Deploy on " + plan.Host.Name + ": " + ex.Message);
                SafeExit();
            }
            finally
            {
                foreach (PortResult r in Entry.Results)
                {
                    if (r.Status == "pending" || r.Status == "running") Mark(r.Port, "skipped", plan.Global ? "" : Entry.Stopped ? L.T("stopped") : Entry.Summary);
                    else if (r.Status == "applied") Mark(r.Port, "ok", "");
                }
                if (plan.Backup && !plan.Global) Entry.CanGoBack = Entry.Results.Exists(delegate(PortResult r) { return r.Touched && r.Kept; });
                Entry.Transcript = s.EndTranscript();
                Entry.Time = DateTime.Now;
                s.Writing = false;
                s.EndBusy();
                Log.Info("Deploy " + Entry.TemplateName + " on " + Entry.HostName + ": " + Entry.Overall + " (" + plan.Ports.Count + " ports)");
            }
        }

        private void KeepCopy()
        {
            Say(L.T("stepBackup"));
            string running = s.Run("show running-config", 120000);
            ConfigFile all = ConfigFile.Parse(running);
            if (all.Ports.Count == 0) throw new InvalidOperationException(L.T("backupFailed") + ". " + (Cisco.FirstError(running) ?? L.T("noPortsFound")));
            ConfigFile kept = new ConfigFile();
            kept.Host = plan.Host.Name;
            kept.Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            if (!plan.Global)
            {
                foreach (string p in plan.Ports)
                {
                    List<string> lines;
                    if (!all.Ports.TryGetValue(p, out lines)) continue;
                    PortResult r = Result(p);
                    r.Before = string.Join("\n", lines.ToArray());
                    r.Kept = true;
                    kept.Ports[p] = lines;
                }
                Entry.Backup = SaveBackup(kept.Write(null));
                return;
            }
            Entry.VlansBefore = ReadVlans();
            foreach (KeyValuePair<int, string> v in Entry.VlansBefore) kept.Vlans[v.Key] = v.Value;
            Entry.Backup = SaveBackup(kept.Write(running));
            string o = s.Run("copy running-config " + FlashCopy, 120000, true);
            if (o.IndexOf("copied", StringComparison.OrdinalIgnoreCase) >= 0 && Cisco.FirstError(o) == null) Entry.CanGoBack = true;
            else
            {
                Entry.Summary = L.T("noWayBack");
                Log.Warn("Copy to flash on " + plan.Host.Name + ": " + o);
            }
        }

        private SortedDictionary<int, string> ReadVlans()
        {
            ConfigFile f = new ConfigFile();
            f.AddVlans(s.Run("show vlan brief", 30000));
            return f.Vlans;
        }

        private void RunSteps()
        {
            bool failed = false;
            for (int i = 0; i < plan.Steps.Count && !failed; i++)
            {
                PortResult r = Entry.Results[i];
                Mark(r.Port, "running", null);
                Say(L.F("stepCommand", r.Label, i + 1, plan.Steps.Count));
                inConfig = true;
                string o = s.Run(r.Label, 120000, true);
                inConfig = s.CursorLine.Contains("(");
                r.After = o.Trim();
                string error = Cisco.FirstError(o);
                failed = error != null;
                Mark(r.Port, failed ? "failed" : "applied", error ?? "");
            }
            if (inConfig) { s.Run("end", 10000); inConfig = false; }
            if (plan.Backup) Entry.VlansAfter = ReadVlans();
            if (failed) Entry.Summary = (L.T("stoppedAtError") + " " + Entry.Summary).Trim();
            else WriteStartup();
        }

        private void Restore()
        {
            PortResult whole = Entry.Results[0], vlans = Entry.Results[1];
            Mark(whole.Port, "running", null);
            Say(L.T("restoreConfig"));
            string o = s.Run("configure replace " + FlashCopy + " force", 300000, true);
            whole.After = o.Trim();
            bool ok = o.IndexOf("Rollback Done", StringComparison.OrdinalIgnoreCase) >= 0;
            Mark(whole.Port, ok ? "applied" : "failed", ok ? "" : Cisco.FirstError(o) ?? L.T("restoreFailed"));

            Mark(vlans.Port, "running", null);
            Say(L.T("restoreVlans"));
            SortedDictionary<int, string> now = ReadVlans(), before = plan.Undo.VlansBefore, after = plan.Undo.VlansAfter ?? now;
            List<string> lines = new List<string>();
            foreach (KeyValuePair<int, string> v in now)
                if (after.ContainsKey(v.Key) && !before.ContainsKey(v.Key)) lines.Add("no vlan " + v.Key.ToString(CultureInfo.InvariantCulture));
            foreach (KeyValuePair<int, string> v in before)
            {
                string changed, live;
                if (after != now && after.TryGetValue(v.Key, out changed) && changed == v.Value) continue;
                if (now.TryGetValue(v.Key, out live) && live == v.Value) continue;
                lines.Add("vlan " + v.Key.ToString(CultureInfo.InvariantCulture));
                lines.Add("name " + v.Value);
                lines.Add("exit");
            }
            List<string> errors = new List<string>();
            if (lines.Count > 0)
            {
                inConfig = true;
                s.Run("configure terminal", 10000);
                foreach (string l in lines)
                {
                    string e = Cisco.FirstError(s.Run(l, 15000));
                    if (e != null) errors.Add(l + ": " + e);
                }
                s.Run("end", 10000);
                inConfig = false;
            }
            vlans.After = string.Join("\n", lines.ToArray());
            Mark(vlans.Port, errors.Count == 0 ? "applied" : "failed", string.Join("\n", errors.ToArray()));
            if (!ok || errors.Count > 0) { Entry.WroteMemory = false; return; }
            WriteStartup();
            s.Run("delete /force " + FlashCopy, 20000, true);
        }

        private void WriteStartup()
        {
            if (!plan.WriteMemory) return;
            Say(L.T("stepWrite"));
            string w = s.Run("write memory", 120000, true);
            Entry.WroteMemory = w.Contains("[OK]");
            if (!Entry.WroteMemory) Entry.Summary = (Entry.Summary + " " + L.T("writeFailed") + " " + (Cisco.FirstError(w) ?? "")).Trim();
        }

        private void SafeExit()
        {
            if (!inConfig || s.Dropped) return;
            try
            {
                s.RawSend("\x1a");
                System.Threading.Thread.Sleep(300);
            }
            catch { }
        }

        private string SaveBackup(string cfg)
        {
            try
            {
                string dir = Path.Combine(Path.Combine(Program.DataDir, "backups"), Store.SafeName(plan.Host.Name));
                Directory.CreateDirectory(dir);
                foreach (string old in OldBackups(dir)) File.Delete(old);
                string file = Path.Combine(dir, "before-deploy_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture) + ".cfg");
                File.WriteAllText(file, cfg.Replace("\n", "\r\n"), new UTF8Encoding(false));
                return file;
            }
            catch (Exception ex)
            {
                Log.Warn("Backup: " + ex.Message);
                return "";
            }
        }

        private static List<string> OldBackups(string dir)
        {
            List<string> files = new List<string>(Directory.GetFiles(dir, "before-deploy_*.cfg"));
            files.Sort(StringComparer.Ordinal);
            int extra = files.Count - 19;
            return extra > 0 ? files.GetRange(0, extra) : new List<string>();
        }

        public static List<PortStatus> Detect(Session s)
        {
            s.BeginBusy(L.T("detecting"));
            try
            {
                s.WaitReady(s.State == SessionState.Connected ? 20000 : 120000);
                s.Prepare();
                string o = s.Run("show interfaces status", 30000);
                List<PortStatus> list = Cisco.ParseStatus(o);
                if (list.Count == 0) throw new InvalidOperationException(Cisco.FirstError(o) ?? L.T("noPortsFound"));
                return list;
            }
            finally { s.EndBusy(); }
        }

        public static string PortConfig(Session s, List<string> ports)
        {
            s.BeginBusy(L.T("readingConfig"));
            try
            {
                s.WaitReady(20000);
                s.Prepare();
                s.EnsureEnable();
                StringBuilder sb = new StringBuilder();
                foreach (string p in ports)
                {
                    string o = s.Run("show running-config interface " + LongName(p), 20000);
                    string error = Cisco.FirstError(o);
                    if (sb.Length > 0) sb.Append('\n');
                    sb.Append("interface ").Append(LongName(p)).Append('\n');
                    foreach (string l in Cisco.SplitLines(error ?? Cisco.InterfaceBody(o))) sb.Append(' ').Append(l).Append('\n');
                }
                return sb.ToString().TrimEnd('\n');
            }
            finally { s.EndBusy(); }
        }

        public static ConfigFile Read(Session s, out string running)
        {
            s.BeginBusy(L.T("readingConfig"));
            try
            {
                s.WaitReady(s.State == SessionState.Connected ? 20000 : 120000);
                s.Prepare();
                s.EnsureEnable();
                running = s.Run("show running-config", 120000);
                string error = Cisco.FirstError(running);
                ConfigFile f = ConfigFile.Parse(running);
                if (f.Ports.Count == 0) throw new InvalidOperationException(error ?? L.T("noPortsFound"));
                f.AddVlans(s.Run("show vlan brief", 30000));
                f.Host = s.Host.Name;
                f.Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                return f;
            }
            finally { s.EndBusy(); }
        }

        public static DeployPlan RollbackPlan(HistoryEntry e, Host host)
        {
            DeployPlan p = new DeployPlan();
            p.Host = host;
            p.Kind = "rollback";
            p.TemplateName = L.F("rollbackOf", e.TemplateName);
            p.Mode = "single";
            p.WriteMemory = e.WroteMemory;
            if (e.Global)
            {
                p.Global = true;
                p.Undo = e;
                p.Steps.Add(L.T("restoreConfig"));
                p.Steps.Add(L.T("restoreVlans"));
                return p;
            }
            p.Reset = true;
            p.Verify = true;
            foreach (PortResult r in e.Results)
            {
                if (r.Status == "skipped" && !r.Touched) continue;
                if (e.CanGoBack && !r.Kept) continue;
                List<string> lines = new List<string>();
                foreach (string l in Cisco.SplitLines(r.Before)) if (l.Trim().Length > 0) lines.Add(l.Trim());
                p.Ports.Add(r.Port);
                p.Lines[r.Port] = lines;
            }
            return p;
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class DeployState
    {
        public string HostId, TemplateId, Mode;
        public List<string> Ports = new List<string>();
        public bool Write;
        public int Step;
        public Dictionary<string, string> Answers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    internal sealed class DeployRun
    {
        public Deployer Deployer;
        public DeployPlan Plan;
        public Session Session;
        public string Step = "";
        public volatile bool Done;
        public string Error;
        public readonly Dictionary<string, string> Status = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public readonly object Gate = new object();
        public int Version;
    }

    internal sealed class DeployPage : Pane, IPage
    {
        public static DeployRun Run;
        private readonly MainForm main;
        private readonly StepBar steps;
        private int step;

        private readonly Card setup;
        private readonly Dropdown hostPick, templatePick;
        private readonly Label hostState, templateInfo, modeHint;
        private readonly Segmented mode;
        private readonly Check optWrite;
        private readonly Btn continueBtn, advBtn;
        private bool advanced;

        private readonly Card portsCard;
        private readonly TextField selText;
        private readonly Btn allBtn, noneBtn, backBtn, commandsBtn, deployBtn;
        private readonly Faceplate plate;
        private readonly ScrollPanel plateScroll;
        private readonly EmptyState noPorts;
        private readonly CodeBox script;
        private readonly Btn undoBtn;

        private readonly Card resultsCard;
        private readonly Bar progress;
        private readonly Label stepLabel;
        private readonly ItemList results;
        private readonly Btn stopBtn, okBtn;
        private readonly Segmented resultView;
        private readonly Faceplate resultPlate;
        private readonly ScrollPanel resultScroll;
        private readonly Label legend;

        private readonly System.Windows.Forms.Timer poll;
        private int seenVersion = -1;
        private bool syncing;
        private Host host;
        private Template template;
        private int wantedMode;
        private readonly Dictionary<string, string> answers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private bool finishedShown;

        public DeployPage(MainForm main)
        {
            this.main = main;
            Palette p = Theme.P;
            BackColor = p.Bg;

            steps = new StepBar(new[] { L.T("stepSetup"), L.T("stepPorts"), L.T("stepResults") });
            Controls.Add(steps);

            setup = new Card();
            setup.Title = L.T("setupTitle");
            setup.Icon = "tune";
            Controls.Add(setup);
            setup.Controls.Add(Caption("lblSwitch", L.T("fieldSwitch")));
            hostPick = new Dropdown();
            hostPick.Placeholder = L.T("pickSwitch");
            hostPick.Changed += delegate { SetHost(Store.FindHost(hostPick.Value as string)); };
            setup.Controls.Add(hostPick);
            hostState = Ui.Label("", Fonts.Body(12.5f * Ui.Sc), p.Muted);
            setup.Controls.Add(hostState);
            setup.Controls.Add(Caption("lblTemplate", L.T("fieldTemplate")));
            templatePick = new Dropdown();
            templatePick.Placeholder = L.T("pickTemplate");
            templatePick.Changed += delegate { SetTemplate(Store.FindTemplate(templatePick.Value as string)); };
            setup.Controls.Add(templatePick);
            templateInfo = Ui.Label("", Fonts.Body(12.5f * Ui.Sc), p.Muted);
            templateInfo.AutoSize = false;
            templateInfo.AutoEllipsis = true;
            setup.Controls.Add(templateInfo);
            setup.Controls.Add(Caption("lblMode", L.T("modeTitle")));
            mode = new Segmented(new[] { L.T("modeRange"), L.T("modeSingle") }, new[] { "select_all", "format_list_numbered" }, Store.Settings.DefaultMode == "single" ? 1 : 0);
            mode.Stretch = true;
            wantedMode = mode.SelectedIndex;
            mode.Changed += delegate { wantedMode = mode.SelectedIndex; ApplyMode(); };
            setup.Controls.Add(mode);
            modeHint = Ui.Label("", Fonts.Body(12.5f * Ui.Sc), p.Muted);
            modeHint.AutoSize = false;
            setup.Controls.Add(modeHint);
            optWrite = new Check(L.T("optWrite"), Store.Settings.WriteMemory);
            Tips.Set(optWrite, L.T("optWriteTip"));
            setup.Controls.Add(optWrite);
            advBtn = new Btn(L.T("advancedOptions"), "expand_more", BtnKind.Ghost, delegate
            {
                advanced = !advanced;
                advBtn.Icon = advanced ? "expand_less" : "expand_more";
                advBtn.Invalidate();
                Lay();
            }).Small();
            setup.Controls.Add(advBtn);
            continueBtn = new Btn(L.T("continue"), "chevron_right", BtnKind.Primary, delegate { GoTo(1); });
            setup.Controls.Add(continueBtn);

            portsCard = new Card();
            portsCard.Icon = "settings_ethernet";
            Controls.Add(portsCard);
            selText = new TextField("", "Gi1/0/1-12, Te1/1/1", "edit", false, true);
            selText.Changed += delegate { if (!syncing) TextToSelection(); };
            portsCard.Controls.Add(selText);
            allBtn = new Btn(L.T("all"), null, BtnKind.Secondary, delegate { plate.SelectAll(); }).Small();
            noneBtn = new Btn(L.T("none"), null, BtnKind.Secondary, delegate { plate.SelectNone(); }).Small();
            portsCard.Controls.Add(allBtn);
            portsCard.Controls.Add(noneBtn);
            plate = new Faceplate();
            plate.SelectionChanged += delegate { SelectionToText(); UpdateDeployButton(); };
            plateScroll = new ScrollPanel();
            plateScroll.BackColor = p.Surface;
            plateScroll.Content.Controls.Add(plate);
            portsCard.Controls.Add(plateScroll);
            noPorts = new EmptyState(L.T("noPortsTitle"), L.T("deployNoPorts"), L.T("editSwitchShort"), "edit", delegate
            {
                if (host == null) return;
                main.Switches.EditHost(host);
                Host h = Store.FindHost(host.Id);
                if (h != null) SetHost(h);
            });
            portsCard.Controls.Add(noPorts);
            script = new CodeBox("", true);
            portsCard.Controls.Add(script);
            backBtn = new Btn(L.T("back"), "chevron_left", BtnKind.Secondary, delegate { GoTo(0); });
            commandsBtn = new Btn(L.T("showCommands"), "code", BtnKind.Ghost, delegate { ShowCommands(); });
            deployBtn = new Btn(L.T("deploy"), "rocket_launch", BtnKind.Primary, delegate { StartDeploy(); });
            portsCard.Controls.Add(backBtn);
            portsCard.Controls.Add(commandsBtn);
            portsCard.Controls.Add(deployBtn);

            resultsCard = new Card();
            resultsCard.Icon = "fact_check";
            Controls.Add(resultsCard);
            progress = new Bar();
            resultsCard.Controls.Add(progress);
            stepLabel = Ui.Label("", Fonts.Body(13f * Ui.Sc), p.Muted);
            stepLabel.AutoSize = false;
            stepLabel.AutoEllipsis = true;
            resultsCard.Controls.Add(stepLabel);
            results = new ItemList();
            results.HeightOf = delegate(object o) { PortResult r = (PortResult)o; return r.Message.Length > 0 ? D(58) : D(40); };
            results.Gap = 0;
            results.PaintItem = PaintResult;
            results.EmptyNova = false;
            results.Activated += delegate(object o)
            {
                PortResult r = (PortResult)o;
                string name = r.Label.Length > 0 ? r.Label : r.Port;
                if (r.Label.Length > 0 && r.After.Length > 0)
                {
                    using (CommandsForm f = new CommandsForm(r.After, name)) f.ShowDialog(main);
                }
                else if (r.Message.Length > 0) Dialogs.Info(main, name, r.Message, Ui.StatusIcon(r.Status));
            };
            resultsCard.Controls.Add(results);
            results.Visible = false;
            resultPlate = new Faceplate();
            resultPlate.Selectable = false;
            resultPlate.PortClicked += delegate(string port)
            {
                if (Run == null) return;
                PortResult r = Run.Deployer.Entry.Results.Find(delegate(PortResult x) { return string.Equals(x.Port, port, StringComparison.OrdinalIgnoreCase); });
                if (r != null && r.Message.Length > 0) Dialogs.Info(main, r.Port, r.Message, Ui.StatusIcon(r.Status));
            };
            resultScroll = new ScrollPanel();
            resultScroll.BackColor = p.Surface;
            resultScroll.Content.Controls.Add(resultPlate);
            resultsCard.Controls.Add(resultScroll);
            legend = Ui.Label(L.T("resultsLegend"), Fonts.Body(12.5f * Ui.Sc), p.Faint);
            legend.AutoSize = false;
            legend.AutoEllipsis = true;
            resultsCard.Controls.Add(legend);
            resultView = new Segmented(new[] { L.T("viewPorts"), L.T("viewList") }, new[] { "grid_view", "view_list" }, 0);
            resultView.Changed += delegate { LayResults(); };
            resultsCard.Controls.Add(resultView);
            stopBtn = new Btn(L.T("stop"), "stop", BtnKind.Danger, delegate { StopRun(); });
            okBtn = new Btn(L.T("ok"), "check", BtnKind.Primary, delegate { ClearRun(); GoTo(0); });
            resultsCard.Controls.Add(stopBtn);
            resultsCard.Controls.Add(okBtn);
            undoBtn = new Btn(L.T("rollback"), "undo", BtnKind.Secondary, delegate { GoBack(); });
            undoBtn.Visible = false;
            resultsCard.Controls.Add(undoBtn);

            poll = new System.Windows.Forms.Timer();
            poll.Interval = 120;
            poll.Tick += delegate { Poll(); };
            poll.Start();

            FillHosts();
            FillTemplates();
            if (SortedHosts().Count > 0) SetHost(SortedHosts()[0]);
            if (Store.Templates.Count > 0) SetTemplate(SortedTemplates()[0]);
            ApplyMode();
            if (Run != null) { AttachRun(); step = 2; }
            ShowStep();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { poll.Stop(); poll.Dispose(); }
            base.Dispose(disposing);
        }

        private int D(float v) { return Ui.D(v); }

        private static Label Caption(string name, string text)
        {
            Label l = Ui.Label(text, Fonts.Strong(13f * Ui.Sc), Theme.P.Text);
            l.Name = name;
            return l;
        }

        public void Shown()
        {
            FillHosts();
            FillTemplates();
            if (host != null) { Host h = Store.FindHost(host.Id); if (h != null) SetHost(h.IsRdp ? SortedHosts().Count > 0 ? SortedHosts()[0] : null : h, true); }
            UpdateHostState();
        }

        private bool Whole { get { return template != null && template.ForSwitch; } }

        private bool Running { get { return Run != null && !Run.Done; } }

        private List<Host> SortedHosts()
        {
            List<Host> l = Store.Hosts.FindAll(delegate(Host h) { return !h.IsRdp; });
            l.Sort(delegate(Host a, Host b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            return l;
        }

        private List<Template> SortedTemplates()
        {
            List<Template> l = new List<Template>(Store.Templates);
            l.Sort(delegate(Template a, Template b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            return l;
        }

        private void FillHosts()
        {
            hostPick.Items.Clear();
            foreach (Host h in SortedHosts())
            {
                DropItem d = new DropItem(h.Name, h.Id);
                d.Sub = h.Kind == "demo" ? h.DemoModel : h.Target;
                d.Icon = SwitchesPage.KindIcon(h);
                hostPick.Items.Add(d);
            }
            hostPick.SelectValue(host == null ? null : host.Id);
        }

        private void FillTemplates()
        {
            templatePick.Items.Clear();
            foreach (Template t in SortedTemplates())
            {
                DropItem d = new DropItem(t.Name, t.Id);
                d.Dot = Theme.Accents[Math.Max(0, Math.Min(Theme.Accents.Length - 1, t.Color))];
                templatePick.Items.Add(d);
            }
            templatePick.SelectValue(template == null ? null : template.Id);
            if (template != null && Store.FindTemplate(template.Id) == null) SetTemplate(null);
        }

        public void TemplatesChanged()
        {
            if (IsDisposed) return;
            FillTemplates();
            if (template != null)
            {
                Template t = Store.FindTemplate(template.Id);
                if (t != null) SetTemplate(t);
            }
        }

        public void SessionsChanged()
        {
            if (IsDisposed) return;
            FillHosts();
            if (host != null)
            {
                Host h = Store.FindHost(host.Id);
                if (h != null) SetHost(h, true);
            }
        }

        public void Prepare(Host h, List<string> ports, string templateId)
        {
            if (Running) { GoTo(2); return; }
            if (Run != null) ClearRun();
            if (h != null) SetHost(Store.FindHost(h.Id) ?? h);
            if (templateId != null) SetTemplate(Store.FindTemplate(templateId));
            if (ports != null) { plate.SetSelection(ports); SelectionToText(); }
            GoTo(0);
        }

        private void SetHost(Host h) { SetHost(h, false); }

        private void SetHost(Host h, bool keepSelection)
        {
            bool changed = host == null || h == null || host.Id != h.Id;
            if (h != null && h.IsRdp) h = null;
            host = h;
            hostPick.SelectValue(h == null ? null : h.Id);
            List<string> keep = keepSelection || !changed ? new List<string>(plate.Selected) : new List<string>();
            plate.SetPorts(h == null ? new List<PortInfo>() : h.Ports);
            plate.SetSelection(keep);
            UpdateHostState();
            SelectionToText();
            UpdateContinue();
            Lay();
        }

        private void UpdateHostState()
        {
            Palette p = Theme.P;
            if (host == null) { hostState.Text = ""; return; }
            Session s = Sessions.For(host.Id);
            string text;
            Color c;
            if (s != null && s.State == SessionState.Connected) { text = L.T("hostConnected"); c = p.Success; }
            else if (s != null && s.State == SessionState.Connecting) { text = L.T("stateConnecting"); c = p.Warning; }
            else { text = L.T("hostWillConnect"); c = p.Muted; }
            if (hostState.Text != text) hostState.Text = text;
            hostState.ForeColor = c;
        }

        private void SetTemplate(Template t)
        {
            if (t == null || template == null || t.Id != template.Id) answers.Clear();
            template = t;
            templatePick.SelectValue(t == null ? null : t.Id);
            templateInfo.Text = t == null ? "" : (t.Description.Length > 0 ? t.Description : L.F("linesCount", t.Lines.Count));
            plate.Single = t != null && t.OnePort && !t.ForSwitch;
            steps.Rename(1, L.T(Whole ? "stepCommands" : "stepPorts"));
            SelectionToText();
            ApplyMode();
            UpdateContinue();
        }

        private void ApplyMode()
        {
            string forced = template == null ? null : template.ForcedMode;
            mode.SelectedIndex = forced == null ? wantedMode : forced == "range" ? 0 : 1;
            mode.Enabled = forced == null;
            modeHint.Text = forced == null ? L.T(mode.SelectedIndex == 0 ? "modeRangeHint" : "modeSingleHint")
                : template.OnePort ? L.T("onePortOnly")
                : Cisco.UsesPort(template.Body) ? L.T("portVarSingle")
                : L.T(forced == "range" ? "rangeOnly" : "singleOnly");
            Lay();
        }

        private void UpdateContinue()
        {
            continueBtn.Enabled = host != null && template != null;
        }

        private Dictionary<string, string> Values()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (template != null) foreach (KeyValuePair<string, string> kv in template.Defaults) d[kv.Key] = kv.Value.Trim();
            foreach (KeyValuePair<string, string> kv in answers) d[kv.Key] = kv.Value;
            return d;
        }

        private DeployPlan MakePlan()
        {
            if (host == null || template == null) return null;
            DeployPlan plan = DeployPlan.FromTemplate(host, template, Values(), plate.SelectedSorted(), mode.SelectedIndex == 0 ? "range" : "single");
            plan.Backup = !plan.Global || plan.Configures;
            plan.WriteMemory = optWrite.Checked;
            return plan;
        }

        private void GoTo(int s)
        {
            if (s == 1)
            {
                if (host == null || template == null) return;
                Dictionary<string, string> vals = Values();
                foreach (string v in Cisco.Variables(template.Body))
                {
                    string val;
                    if (template.Ask.Contains(v) || (vals.TryGetValue(v, out val) && val.Length > 0)) continue;
                    Dialogs.Info(main, L.T("missingValueTitle"), L.F("missingValueText", v, template.Name), "data_object");
                    return;
                }
                if (template.AskedVariables.Count > 0 && !Program.Rendering)
                {
                    using (ValuesForm f = new ValuesForm(template, vals))
                    {
                        if (f.ShowDialog(main) != DialogResult.OK) return;
                        foreach (KeyValuePair<string, string> kv in f.Values) answers[kv.Key] = kv.Value;
                    }
                }
            }
            step = s;
            ShowStep();
        }

        private void ShowStep()
        {
            steps.Current = step;
            steps.Invalidate();
            setup.Visible = step == 0;
            portsCard.Visible = step == 1;
            resultsCard.Visible = step == 2;
            if (step == 1)
            {
                portsCard.Title = host == null ? L.T("portsTitle") : L.F(Whole ? "commandsFor" : "portsOf", host.Name);
                portsCard.Icon = Whole ? "code" : "settings_ethernet";
                if (Whole && host != null) script.Text = string.Join("\n", MakePlan().Script().ToArray());
                SelectionToText();
                UpdateDeployButton();
            }
            Lay();
        }

        private void SetCount(string text)
        {
            portsCard.Subtitle = text;
            portsCard.Invalidate(new Rectangle(0, 0, portsCard.Width, portsCard.HeaderHeight));
        }

        private void SelectionToText()
        {
            syncing = true;
            selText.Text = Ports.Compact(plate.Selected);
            selText.Error = false;
            syncing = false;
            ShowCount();
        }

        private void ShowCount()
        {
            int n = plate.Selected.Count;
            if (Whole) { SetCount(template.Name); return; }
            SetCount(n > 0 ? L.F("selectedCount", n) : plate.Single ? L.T("pickOnePort") : L.T("noneSelected"));
        }

        private void TextToSelection()
        {
            List<string> errors = new List<string>();
            List<string> names = Ports.Expand(selText.Text, errors);
            List<string> missing = new List<string>();
            if (host != null) foreach (string n in names) if (host.FindPort(n) == null) missing.Add(n);
            bool tooMany = plate.Single && names.Count > 1;
            selText.Error = errors.Count > 0 || missing.Count > 0 || tooMany;
            selText.Invalidate();
            Tips.Set(selText, tooMany ? L.T("onePortOnly") : errors.Count > 0 ? L.F("badPorts", string.Join(", ", errors.ToArray())) : missing.Count > 0 ? L.F("unknownPorts", Ports.Compact(missing)) : null);
            plate.SetSelection(names);
            ShowCount();
            UpdateDeployButton();
        }

        private void UpdateDeployButton()
        {
            if (Whole)
            {
                deployBtn.SetText(L.T("deployOnSwitch"));
                deployBtn.Enabled = true;
                LayPorts();
                return;
            }
            int n = plate.Selected.Count;
            deployBtn.SetText(n == 0 ? L.T("deploy") : n == 1 ? L.T("deployToOne") : L.F("deployTo", n));
            deployBtn.Enabled = n > 0;
            commandsBtn.Enabled = n > 0;
            LayPorts();
        }

        private void ShowCommands()
        {
            DeployPlan plan = MakePlan();
            if (plan == null || plan.Ports.Count == 0) return;
            using (CommandsForm f = new CommandsForm(string.Join("\n", plan.Script().ToArray())))
                f.ShowDialog(main);
        }

        public DeployPlan Preview(Host h, List<string> ports, Template t, Dictionary<string, string> values)
        {
            DeployPlan plan = DeployPlan.FromTemplate(h, t, values, ports, t.ForcedMode ?? (wantedMode == 0 ? "range" : "single"));
            plan.WriteMemory = optWrite.Checked;
            return plan;
        }

        public void ShowPortsStep() { GoTo(1); }

        public void RunNow(Host h, List<string> ports, Template t, Dictionary<string, string> values)
        {
            if (Running) { main.Notify(L.T("busyWait"), "warn"); GoTo(2); return; }
            if (h.Ports.Count == 0) foreach (string p in ports) h.Ports.Add(new PortInfo(p, ""));
            Prepare(h, ports, t.Id);
            foreach (string v in t.AskedVariables) if (values.ContainsKey(v)) answers[v] = values[v];
            Start(false);
        }

        public void DeployOrStop()
        {
            if (Running) StopRun();
            else StartDeploy();
        }

        private void StopRun()
        {
            if (!Running) return;
            if (Run.Session != null) Run.Session.RequestStop();
            stopBtn.Enabled = false;
            stopBtn.SetText(L.T("stopping"));
            LayResults();
        }

        private void StartDeploy() { Start(true); }

        private void Start(bool ask)
        {
            DeployPlan plan = MakePlan();
            if (plan == null || plan.Empty) return;
            Session existing = Sessions.For(host.Id);
            if (existing != null && existing.Busy) { main.Notify(L.T("busyWait"), "warn"); return; }
            string danger = plan.Dangerous;
            if (ask && (Store.Settings.ConfirmDeploy || danger != null) && !Program.Rendering)
            {
                string text = plan.Global ? L.F("confirmSwitch", template.Name, host.Name, plan.Steps.Count) : L.F("confirmText", template.Name, plan.Ports.Count, host.Name, Ports.Compact(plan.Ports), plan.Script().Count);
                if (plan.WriteMemory) text += "\n\n" + L.T("confirmWrite");
                if (danger != null) text += "\n\n" + L.F("confirmDanger", danger);
                string yes = plan.Global ? L.T("deployOnSwitch") : plan.Ports.Count == 1 ? L.T("deployToOne") : L.F("deployTo", plan.Ports.Count);
                if (!Dialogs.Ask(main, L.T("confirmTitle"), text, yes, L.T("cancel"), "rocket_launch", danger != null)) return;
            }
            Launch(plan);
        }

        private void GoBack()
        {
            if (Run == null || !Run.Done || !Run.Deployer.Entry.CanGoBack) return;
            HistoryEntry e = Run.Deployer.Entry;
            Host h = Store.FindHost(e.HostId);
            if (h == null) { main.Notify(L.T("rollbackNoHost"), "warn"); return; }
            Session existing = Sessions.For(h.Id);
            if (existing != null && existing.Busy) { main.Notify(L.T("busyWait"), "warn"); return; }
            DeployPlan plan = Deployer.RollbackPlan(e, h);
            string text = e.Global ? L.F("restoreText", h.Name) : L.F("rollbackText", plan.Ports.Count, h.Name, Ports.Compact(plan.Ports));
            if (!Program.Rendering && !Dialogs.Ask(main, L.T(e.Global ? "restoreTitle" : "rollbackTitle"), text, L.T("rollback"), L.T("cancel"), "undo", true)) return;
            Launch(plan);
        }

        private void Launch(DeployPlan plan)
        {
            Host host = plan.Host;
            Session s = Sessions.For(host.Id);
            if (s == null) s = Sessions.Open(host, 120, 32);
            else if (s.State == SessionState.Closed) Sessions.StartAsync(s);
            DeployRun run = new DeployRun();
            run.Plan = plan;
            run.Session = s;
            run.Deployer = new Deployer(s, plan);
            foreach (PortResult pr in run.Deployer.Entry.Results) run.Status[pr.Port] = "pending";
            run.Deployer.Step += delegate(string st) { lock (run.Gate) { run.Step = st; run.Version++; } };
            run.Deployer.PortChanged += delegate(PortResult r) { lock (run.Gate) { run.Status[r.Port] = r.Status; run.Version++; } };
            Run = run;
            finishedShown = false;
            Thread t = new Thread(delegate()
            {
                try { run.Deployer.Run(); }
                catch (Exception ex) { run.Error = ex.Message; Log.Error("Deploy thread: " + ex); }
                finally
                {
                    run.Done = true;
                    lock (run.Gate) run.Version++;
                    Sessions.Post(delegate { Sessions.Stale.Add(s.Host.Id); });
                }
            });
            t.IsBackground = true;
            t.Start();
            AttachRun();
            step = 2;
            ShowStep();
        }

        private void AttachRun()
        {
            seenVersion = -1;
            resultsCard.Title = L.F("resultsTitle", Run.Plan.TemplateName, Run.Plan.Host.Name);
            results.SetItems(Run.Deployer.Entry.Results.ConvertAll(delegate(PortResult r) { return (object)r; }), null);
            if (host == null || host.Id != Run.Plan.Host.Id) SetHost(Store.FindHost(Run.Plan.Host.Id) ?? Run.Plan.Host);
            Host rh = Store.FindHost(Run.Plan.Host.Id) ?? Run.Plan.Host;
            List<PortInfo> shown = new List<PortInfo>(rh.Ports);
            foreach (string port in Run.Plan.Ports) if (rh.FindPort(port) == null) shown.Add(new PortInfo(port, ""));
            resultPlate.SetPorts(shown);
            resultPlate.SetSelection(new string[0]);
            if (!Run.Plan.Global) { plate.SetSelection(Run.Plan.Ports); SelectionToText(); }
            stopBtn.Enabled = true;
            stopBtn.SetText(L.T("stop"));
            Poll();
        }

        private void ClearRun()
        {
            if (Running) return;
            Run = null;
        }

        private void Poll()
        {
            UpdateHostState();
            DeployRun run = Run;
            if (run == null) return;
            int v;
            string stepText;
            Dictionary<string, string> status;
            lock (run.Gate)
            {
                v = run.Version;
                stepText = run.Step;
                status = new Dictionary<string, string>(run.Status, StringComparer.OrdinalIgnoreCase);
            }
            if (v == seenVersion && !(run.Done && !finishedShown)) return;
            seenVersion = v;
            results.Invalidate();
            resultPlate.SetResults(status);
            Dictionary<string, string> msgs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (PortResult pr in run.Deployer.Entry.Results) if (pr.Message.Length > 0) msgs[pr.Port] = pr.Message;
            resultPlate.Messages = msgs;
            int done = 0;
            foreach (string s in status.Values) if (s != "pending" && s != "running") done++;
            bool running = !run.Done;
            if (running)
            {
                progress.Color = Color.Empty;
                progress.SetIndeterminate(done == 0);
                progress.Value = status.Count == 0 ? 0 : (float)done / status.Count;
                stepLabel.Text = stepText;
                stepLabel.ForeColor = Theme.P.Muted;
            }
            else
            {
                finishedShown = true;
                progress.SetIndeterminate(false);
                progress.Value = 1;
                HistoryEntry e = run.Deployer.Entry;
                string overall = e.Overall;
                progress.Color = Ui.StatusColor(overall);
                string summary = L.F("doneSummary", e.Count("ok"), e.Count("warn"), e.Count("failed"), e.Count("skipped"));
                if (e.Summary.Length > 0) summary = e.Summary + "   " + summary;
                if (e.WroteMemory) summary += "   " + L.T("savedStartup");
                stepLabel.Text = summary;
                stepLabel.ForeColor = Ui.StatusColor(overall);
                if (main.Tab != 1) main.Notify(overall == "ok" ? OkText(e) : overall == "warn" ? L.T("deployWarn") : L.T("deployFailed"), overall == "ok" ? "ok" : overall == "warn" ? "warn" : "error");
                seenVersion = run.Version;
            }
            stopBtn.Visible = running;
            okBtn.Visible = !running;
            undoBtn.Visible = !running && run.Deployer.Entry.CanGoBack;
            LayResults();
        }

        private static string OkText(HistoryEntry e)
        {
            if (e.Kind == "rollback") return e.Global ? L.F("restoreOk", e.HostName) : L.T("rollbackOk");
            return e.Global ? L.F("deployedOn", e.TemplateName, e.HostName) : L.F("deployOk", e.TemplateName, e.Results.Count);
        }

        private void PaintResult(Graphics g, Rectangle r, object item, bool sel, bool hover)
        {
            Palette p = Theme.P;
            PortResult pr = (PortResult)item;
            string st = pr.Status;
            if (Run != null) { string s; lock (Run.Gate) { if (Run.Status.TryGetValue(pr.Port, out s)) st = s; } }
            ItemList.Row(g, r, false, hover);
            Color c = Ui.StatusColor(st);
            Icons.Draw(g, Ui.StatusIcon(st), new RectangleF(r.X + D(14), r.Y, D(22), D(40)), c, 20 * Ui.Sc, st == "ok" || st == "failed" || st == "warn");
            if (pr.Label.Length > 0)
            {
                bool plain = Run != null && Run.Plan.Undo != null;
                Ui.Text(g, pr.Label, plain ? Fonts.Body(13.5f * Ui.Sc) : Fonts.Mono(13.5f * Ui.Sc), new Rectangle(r.X + D(44), r.Y, r.Width - D(180), D(40)), p.Text, Ui.Left);
                Ui.Text(g, L.ResultText(st), Fonts.Strong(12.5f * Ui.Sc), new Rectangle(r.Right - D(126), r.Y, D(116), D(40)), c, Ui.Left);
            }
            else Ui.Text(g, pr.Port, Fonts.Mono(13.5f * Ui.Sc), new Rectangle(r.X + D(44), r.Y, D(110), D(40)), p.Text, Ui.Left);
            if (pr.Label.Length == 0) Ui.Text(g, L.ResultText(st), Fonts.Strong(12.5f * Ui.Sc), new Rectangle(r.X + D(150), r.Y, D(160), D(40)), c, Ui.Left);
            if (pr.Message.Length > 0)
                Ui.Text(g, pr.Message.Replace("\n", "   "), Fonts.Body(12.5f * Ui.Sc), new Rectangle(r.X + D(44), r.Y + D(32), r.Width - D(60), D(20)), p.Muted, Ui.Left);
        }

        public DeployState CaptureState()
        {
            DeployState s = new DeployState();
            s.HostId = host == null ? null : host.Id;
            s.TemplateId = template == null ? null : template.Id;
            s.Mode = wantedMode == 0 ? "range" : "single";
            foreach (KeyValuePair<string, string> kv in answers) s.Answers[kv.Key] = kv.Value;
            s.Ports = new List<string>(plate.Selected);
            s.Write = optWrite.Checked;
            s.Step = step;
            return s;
        }

        public void Restore(DeployState s)
        {
            if (s.HostId != null) SetHost(Store.FindHost(s.HostId));
            if (s.TemplateId != null) SetTemplate(Store.FindTemplate(s.TemplateId));
            wantedMode = s.Mode == "single" ? 1 : 0;
            foreach (KeyValuePair<string, string> kv in s.Answers) answers[kv.Key] = kv.Value;
            optWrite.Checked = s.Write;
            if (Run == null) { plate.SetSelection(s.Ports); SelectionToText(); }
            ApplyMode();
            step = Run != null ? 2 : Math.Min(1, s.Step);
            ShowStep();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Lay();
        }

        private void Lay()
        {
            if (steps == null || resultsCard == null) return;
            int pad = D(18);
            steps.Bounds = new Rectangle(pad, pad, Width - 2 * pad, D(44));
            int top = steps.Bottom + D(14);
            Rectangle area = new Rectangle(pad, top, Width - 2 * pad, Height - top - pad);
            if (setup.Visible) LaySetup(area);
            if (portsCard.Visible) { portsCard.Bounds = area; LayPorts(); }
            if (resultsCard.Visible) { resultsCard.Bounds = area; LayResults(); }
        }

        private void LaySetup(Rectangle area)
        {
            int w = Math.Min(D(560), area.Width);
            int x = D(24), iw = w - 2 * x;
            int y = setup.HeaderHeight + D(4);
            Control c = setup.Controls["lblSwitch"];
            c.Location = new Point(x, y); y += D(24);
            hostPick.Bounds = new Rectangle(x, y, iw, D(40)); y += D(46);
            hostState.Location = new Point(x, y); y += D(34);
            c = setup.Controls["lblTemplate"];
            c.Location = new Point(x, y); y += D(24);
            templatePick.Bounds = new Rectangle(x, y, iw, D(40)); y += D(46);
            templateInfo.Bounds = new Rectangle(x, y, iw, D(20)); y += D(34);
            advBtn.Location = new Point(x - D(8), y - D(4)); y += advBtn.Height + D(6);
            c = setup.Controls["lblMode"];
            c.Visible = mode.Visible = modeHint.Visible = advanced && !Whole;
            optWrite.Visible = advanced;
            if (advanced)
            {
                if (!Whole)
                {
                    c.Location = new Point(x, y); y += D(26);
                    mode.Bounds = new Rectangle(x, y, iw, D(38)); y += D(46);
                    int hh = Ui.WrapHeight(modeHint.Text, modeHint.Font, iw) + D(2);
                    modeHint.Bounds = new Rectangle(x, y, iw, hh); y += hh + D(20);
                }
                optWrite.Location = new Point(x, y); y += D(36);
            }
            y += D(8);
            continueBtn.Location = new Point(w - x - continueBtn.Width, y);
            y = continueBtn.Bottom + D(24);
            int h = Math.Min(y, area.Height);
            setup.Bounds = new Rectangle(area.X + (area.Width - w) / 2, area.Y + Math.Max(0, (area.Height - h) / 3), w, h);
        }

        private void LayPorts()
        {
            if (!portsCard.Visible) return;
            int w = portsCard.Width, h = portsCard.Height;
            bool whole = Whole;
            bool has = host != null && host.Ports.Count > 0 && !whole;
            selText.Visible = noneBtn.Visible = has;
            allBtn.Visible = has && !plate.Single;
            commandsBtn.Visible = has;
            deployBtn.Visible = has || whole;
            script.Visible = whole;
            int by = D(19);
            noneBtn.Location = new Point(w - D(16) - noneBtn.Width, by);
            allBtn.Location = new Point(noneBtn.Left - D(6) - allBtn.Width, by);
            int titleW = Math.Max(Ui.Measure(portsCard.Title ?? "", Fonts.Head(15.5f * Ui.Sc)).Width, Ui.Measure(L.F("selectedCount", 888), Fonts.Body(12.5f * Ui.Sc)).Width - D(36));
            int fieldX = D(20) + D(36) + titleW + D(24);
            selText.Bounds = new Rectangle(fieldX, D(16), Math.Max(D(120), allBtn.Left - D(12) - fieldX), D(38));
            int footer = D(64);
            int fy = h - D(18) - deployBtn.Height;
            backBtn.Location = new Point(D(18), fy);
            deployBtn.Location = new Point(w - D(18) - deployBtn.Width, fy);
            commandsBtn.Location = new Point(deployBtn.Left - D(8) - commandsBtn.Width, fy);
            int top = portsCard.HeaderHeight + D(4);
            Rectangle inner = new Rectangle(D(20), top, w - D(40), h - top - footer - D(6));
            noPorts.Visible = !has && !whole;
            plateScroll.Visible = has;
            if (whole) { script.Bounds = inner; return; }
            if (!has) { noPorts.Bounds = inner; return; }
            plateScroll.Bounds = inner;
            int need = plate.Layout2(inner.Width - D(14));
            plate.Bounds = new Rectangle(0, 0, inner.Width - D(14), need);
            plateScroll.SetContentHeight(need);
        }

        private void LayResults()
        {
            if (!resultsCard.Visible) return;
            int w = resultsCard.Width, h = resultsCard.Height;
            int top = resultsCard.HeaderHeight;
            progress.Bounds = new Rectangle(D(20), top, w - D(40), D(6));
            stepLabel.Bounds = new Rectangle(D(20), top + D(14), w - D(40), D(22));
            resultView.Location = new Point(w - D(18) - resultView.Width, D(12));
            int fy = h - D(18) - stopBtn.Height;
            stopBtn.Location = new Point(w - D(18) - stopBtn.Width, fy);
            okBtn.Location = new Point(w - D(18) - okBtn.Width, fy);
            bool whole = Run != null && Run.Plan.Global;
            bool list = whole || resultView.SelectedIndex == 1;
            resultView.Visible = !whole;
            undoBtn.Location = new Point(okBtn.Left - D(8) - undoBtn.Width, fy);
            string legendText = L.T(whole ? "answersLegend" : "resultsLegend");
            if (legend.Text != legendText) legend.Text = legendText;
            results.Visible = list;
            resultScroll.Visible = !list;
            legend.Visible = !list || whole;
            Rectangle body = new Rectangle(D(16), stepLabel.Bottom + D(10), w - D(32), fy - D(14) - stepLabel.Bottom - D(10));
            results.Bounds = body;
            legend.Bounds = new Rectangle(D(20), fy + (stopBtn.Height - D(20)) / 2, Math.Max(D(40), (Run != null && Run.Done && Run.Deployer.Entry.CanGoBack ? undoBtn : okBtn).Left - D(36)), D(20));
            Rectangle pb = new Rectangle(D(20), body.Y + D(4), w - D(40), body.Height - D(4));
            resultScroll.Bounds = pb;
            int need = resultPlate.Layout2(pb.Width - D(14));
            resultPlate.Bounds = new Rectangle(0, 0, pb.Width - D(14), need);
            resultScroll.SetContentHeight(need);
        }
    }

    internal sealed class StepBar : Painted
    {
        private readonly string[] names;
        public int Current;

        public void Rename(int index, string text)
        {
            if (names[index] == text) return;
            names[index] = text;
            Invalidate();
        }

        public StepBar(string[] names)
        {
            this.names = names;
            Cursor = Cursors.Default;
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            Font f = Fonts.Strong(13.5f * Sc);
            int dot = D(26), gap = D(10), line = D(48);
            int total = 0;
            foreach (string n in names) total += dot + gap + Ui.Measure(n, f).Width;
            total += line * (names.Length - 1) + D(16) * (names.Length - 1);
            int x = (Width - total) / 2;
            int cy = Height / 2;
            for (int i = 0; i < names.Length; i++)
            {
                bool done = i < Current, cur = i == Current;
                RectangleF c = new RectangleF(x, cy - dot / 2f, dot, dot);
                Color fill = cur ? p.Orange : done ? p.OrangeSoft : p.Surface2;
                using (SolidBrush br = new SolidBrush(fill)) g.FillEllipse(br, c);
                if (!cur && !done) using (Pen pen = new Pen(p.Border, Math.Max(1f, Sc))) g.DrawEllipse(pen, c);
                if (done) Icons.Draw(g, "check", c, p.Orange, 16 * Sc, false);
                else Ui.Text(g, (i + 1).ToString(), Fonts.Strong(12.5f * Sc), Rectangle.Round(c), cur ? p.OnOrange : p.Muted, Ui.Center);
                x += dot + gap;
                int tw = Ui.Measure(names[i], f).Width;
                Ui.Text(g, names[i], f, new Rectangle(x, 0, tw + D(4), Height), cur ? p.Text : p.Muted, Ui.Left);
                x += tw;
                if (i < names.Length - 1)
                {
                    x += D(8);
                    using (Pen pen = new Pen(done ? p.Orange : p.Border, Math.Max(1.5f, 1.5f * Sc))) g.DrawLine(pen, x, cy, x + line, cy);
                    x += line + D(8);
                }
            }
        }
    }

    internal sealed class CommandsForm : DialogForm
    {
        public CommandsForm(string text) : this(text, L.T("showCommands")) { }

        public CommandsForm(string text, string title) : base(title, "code", 640, 560)
        {
            CodeBox box = new CodeBox(text, true);
            box.Bounds = new Rectangle(Ui.D(20), Ui.D(16), Ui.D(600), Ui.D(560) - HeaderH - FooterH - Ui.D(32));
            Body.Controls.Add(box);
            AddButton(L.T("copy"), "content_copy", BtnKind.Ghost, delegate { try { Clipboard.SetText(text.Replace("\n", "\r\n")); MainForm.Instance.Notify(L.T("copied"), "ok"); } catch { } });
            AddButton(L.T("close"), "check", BtnKind.Primary, DialogResult.OK);
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal class DialogForm : Form
    {
        protected readonly Pane Body;
        protected readonly Pane Footer;
        private readonly string title;
        private readonly string icon;
        private readonly Color iconColor, iconBack;
        protected readonly List<Btn> Buttons = new List<Btn>();
        public bool Nova;

        public DialogForm(string title, string icon, int width, int height)
        {
            this.title = title;
            this.icon = icon;
            iconColor = Theme.P.Orange;
            iconBack = Theme.P.OrangeSoft;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = false;
            KeyPreview = true;
            DoubleBuffered = true;
            BackColor = Theme.P.Surface;
            Text = title;
            Size = new Size(Ui.D(width), Ui.D(height));
            Body = new Pane();
            Body.BackColor = Theme.P.Surface;
            Footer = new Pane();
            Footer.BackColor = Theme.P.Surface;
            Controls.Add(Body);
            Controls.Add(Footer);
            Footer.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Theme.P.Border)) e.Graphics.DrawLine(pen, 0, 0, Footer.Width, 0);
            };
            MouseDown += Drag;
            Body.MouseDown += Drag;
        }

        public DialogForm(string title, string icon, int width, int height, Color fore, Color back) : this(title, icon, width, height)
        {
            iconColor = fore;
            iconBack = back;
        }

        protected int HeaderH { get { return Ui.D(64); } }
        protected int FooterH { get { return Ui.D(68); } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;
                return cp;
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            if (Owner == null && StartPosition == FormStartPosition.CenterParent)
            {
                Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
                StartPosition = FormStartPosition.Manual;
                Location = new Point(work.Left + (work.Width - Width) / 2, work.Top + (work.Height - Height) / 2);
            }
            base.OnLoad(e);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int round = 2;
                Native.DwmSetWindowAttribute(Handle, 33, ref round, 4);
                Color c = Theme.P.Border;
                int colorRef = c.R | (c.G << 8) | (c.B << 16);
                Native.DwmSetWindowAttribute(Handle, 34, ref colorRef, 4);
                int dark = Theme.P.Dark ? 1 : 0;
                Native.DwmSetWindowAttribute(Handle, 20, ref dark, 4);
            }
            catch { }
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (Body == null) return;
            Body.Bounds = new Rectangle(0, HeaderH, ClientSize.Width, ClientSize.Height - HeaderH - FooterH);
            Footer.Bounds = new Rectangle(0, ClientSize.Height - FooterH, ClientSize.Width, FooterH);
            int x = Footer.Width - Ui.D(24);
            for (int i = Buttons.Count - 1; i >= 0; i--)
            {
                Btn b = Buttons[i];
                b.Location = new Point(x - b.Width, (FooterH - b.Height) / 2);
                x = b.Left - Ui.D(10);
            }
        }

        protected Btn AddButton(string text, string ic, BtnKind kind, DialogResult result)
        {
            Btn b = new Btn(text, ic, kind, delegate { DialogResult = result; Close(); });
            Buttons.Add(b);
            Footer.Controls.Add(b);
            PerformLayout();
            return b;
        }

        protected Btn AddButton(string text, string ic, BtnKind kind, EventHandler click)
        {
            Btn b = new Btn(text, ic, kind, click);
            Buttons.Add(b);
            Footer.Controls.Add(b);
            PerformLayout();
            return b;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            Palette p = Theme.P;
            Icons.Smooth(g);
            int x = Ui.D(24);
            if (Nova)
            {
                Icons.NovaBadge(g, new RectangleF(x, Ui.D(16), Ui.D(34), Ui.D(34)));
                x += Ui.D(46);
            }
            else if (icon != null)
            {
                RectangleF ib = new RectangleF(x, Ui.D(18), Ui.D(30), Ui.D(30));
                Ui.FillRound(g, ib, 8 * Ui.Sc, iconBack);
                Icons.Draw(g, icon, ib, iconColor, 20 * Ui.Sc, false);
                x += Ui.D(42);
            }
            Ui.Text(g, title, Fonts.Head(17f * Ui.Sc), new Rectangle(x, Ui.D(14), ClientSize.Width - x - Ui.D(60), Ui.D(38)), p.Text, Ui.Left);
            using (Pen pen = new Pen(p.Border)) g.DrawLine(pen, 0, HeaderH - 1, ClientSize.Width, HeaderH - 1);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        private void Drag(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || e.Y > HeaderH && sender == this) return;
            if (sender == Body) return;
            Native.ReleaseCapture();
            Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, new IntPtr(Native.HTCAPTION), IntPtr.Zero);
        }

        protected Label AddLabel(Control parent, string text, int x, int y, int width, bool strong)
        {
            Label l = Ui.Label(text, strong ? Fonts.Strong(13.5f * Ui.Sc) : Fonts.Body(13.5f * Ui.Sc), strong ? Theme.P.Text : Theme.P.Muted);
            l.AutoSize = false;
            l.Location = new Point(x, y);
            l.Size = new Size(width, Ui.WrapHeight(text, l.Font, width) + Ui.D(2));
            parent.Controls.Add(l);
            return l;
        }
    }

    internal static class Dialogs
    {
        public static bool Ask(IWin32Window owner, string title, string text, string ok, string cancel, string icon, bool danger)
        {
            Palette p = Theme.P;
            using (DialogForm f = new MessageForm(title, text, icon, danger ? p.Danger : p.Orange, danger ? p.DangerSoft : p.OrangeSoft, false, ok, cancel, danger))
                return f.ShowDialog(owner) == DialogResult.OK;
        }

        public static void Problem(IWin32Window owner, string title, string text)
        {
            using (DialogForm f = new MessageForm(title, text, null, Color.Empty, Color.Empty, true, L.T("ok"), null, false))
                f.ShowDialog(owner);
        }

        public static void Info(IWin32Window owner, string title, string text, string icon)
        {
            using (DialogForm f = new MessageForm(title, text, icon, Theme.P.Teal, Theme.P.TealSoft, false, L.T("ok"), null, false))
                f.ShowDialog(owner);
        }

        public static string Input(IWin32Window owner, string title, string label, string value, string icon)
        {
            using (InputForm f = new InputForm(title, label, value, icon))
                return f.ShowDialog(owner) == DialogResult.OK ? f.Value : null;
        }
    }

    internal sealed class MessageForm : DialogForm
    {
        public MessageForm(string title, string text, string icon, Color fore, Color back, bool nova, string ok, string cancel, bool danger)
            : base(title, icon, 480, 220, fore, back)
        {
            Nova = nova;
            int w = Ui.D(480) - Ui.D(48);
            int th = Ui.WrapHeight(text, Fonts.Body(14f * Ui.Sc), w);
            Height = HeaderH + FooterH + Ui.D(44) + th;
            Label l = Ui.Label(text, Fonts.Body(14f * Ui.Sc), Theme.P.Text);
            l.AutoSize = false;
            l.Bounds = new Rectangle(Ui.D(24), Ui.D(22), w, th + Ui.D(4));
            Body.Controls.Add(l);
            if (cancel != null) AddButton(cancel, null, BtnKind.Secondary, DialogResult.Cancel);
            Btn b = AddButton(ok, null, danger ? BtnKind.Danger : BtnKind.Primary, DialogResult.OK);
            AcceptButton2 = b;
        }

        private Btn AcceptButton2;

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (AcceptButton2 != null) AcceptButton2.Focus();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { DialogResult = DialogResult.OK; Close(); e.Handled = true; return; }
            base.OnKeyDown(e);
        }
    }

    internal sealed class InputForm : DialogForm
    {
        private readonly TextField field;
        public string Value { get { return field.Text.Trim(); } }

        public InputForm(string title, string label, string value, string icon) : base(title, icon, 460, 230)
        {
            AddLabel(Body, label, Ui.D(24), Ui.D(20), Ui.D(412), false);
            field = new TextField(value, null, null, false, false);
            field.Bounds = new Rectangle(Ui.D(24), Ui.D(48), Ui.D(412), Ui.D(40));
            field.Submit += delegate { DialogResult = DialogResult.OK; Close(); };
            Body.Controls.Add(field);
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            AddButton(L.T("save"), null, BtnKind.Primary, DialogResult.OK);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            field.Box.Focus();
            field.Box.SelectAll();
        }
    }

    internal sealed class ChoiceForm : DialogForm
    {
        public string Choice;

        public ChoiceForm(Host h) : base(L.F("portsAskTitle", h.Name), "settings_ethernet", 620, 410)
        {
            AddLabel(Body, L.T("portsAskText"), Ui.D(24), Ui.D(20), Ui.D(572), false);
            int y = Ui.D(78);
            int w = (Ui.D(572) - Ui.D(16)) / 2;
            Body.Controls.Add(Option("detect", "manage_search", L.T("portsAskDetect"), L.T("portsAskDetectText"), new Rectangle(Ui.D(24), y, w, Ui.D(176)), true));
            Body.Controls.Add(Option("manual", "edit", L.T("portsAskManual"), L.T("portsAskManualText"), new Rectangle(Ui.D(24) + w + Ui.D(16), y, w, Ui.D(176)), false));
            AddButton(L.T("later"), null, BtnKind.Ghost, DialogResult.Cancel);
        }

        public ChoiceForm(string title, string text, bool inFolder) : base(title, "download", 620, 410)
        {
            AddLabel(Body, text, Ui.D(24), Ui.D(20), Ui.D(572), false);
            int y = Ui.D(78);
            int w = (Ui.D(572) - Ui.D(16)) / 2;
            Body.Controls.Add(Option("add", "add", L.T("importAdd"), L.T("importAddText"), new Rectangle(Ui.D(24), y, w, Ui.D(176)), true));
            Body.Controls.Add(Option("replace", "refresh", L.T("importReplace"), L.T(inFolder ? "importReplaceFolderText" : "importReplaceText"), new Rectangle(Ui.D(24) + w + Ui.D(16), y, w, Ui.D(176)), false));
            AddButton(L.T("cancel"), null, BtnKind.Ghost, DialogResult.Cancel);
        }

        private Control Option(string key, string ic, string title, string text, Rectangle r, bool primary)
        {
            OptionCard c = new OptionCard(ic, title, text, primary);
            c.Bounds = r;
            c.Click += delegate { Choice = key; DialogResult = DialogResult.OK; Close(); };
            return c;
        }
    }

    internal sealed class OptionCard : Painted
    {
        private readonly string icon, title, text;
        private readonly bool primary;

        public OptionCard(string icon, string title, string text, bool primary)
        {
            this.icon = icon;
            this.title = title;
            this.text = text;
            this.primary = primary;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Ui.FillRound(g, r, 14 * Sc, Hover ? (primary ? p.OrangeSoft : p.HoverFill) : p.Surface2);
            Ui.StrokeRound(g, r, 14 * Sc, Hover ? p.Orange : p.Border, Hover ? 1.6f * Sc : Math.Max(1f, Sc));
            RectangleF ib = new RectangleF(D(18), D(18), D(40), D(40));
            Ui.FillRound(g, ib, 10 * Sc, primary ? p.Orange : p.TealSoft);
            Icons.Draw(g, icon, ib, primary ? p.OnOrange : p.Teal, 24 * Sc, false);
            Ui.Text(g, title, Fonts.Head(15f * Sc), new Rectangle(D(18), D(66), Width - D(36), D(24)), p.Text, Ui.Left);
            TextRenderer.DrawText(g, text, Fonts.Body(13f * Sc), new Rectangle(D(18), D(94), Width - D(36), Height - D(100)), p.Muted, Ui.Wrap);
            if (ShowRing) Ring(g, RectangleF.Inflate(r, -1, -1), 14 * Sc);
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class Faceplate : Painted
    {
        private sealed class Slot
        {
            public string Name;
            public PortName P;
            public Rectangle R;
        }

        private sealed class Section
        {
            public string Label;
            public Rectangle R;
            public List<Slot> Slots = new List<Slot>();
        }

        private readonly List<Section> sections = new List<Section>();
        private readonly List<Slot> order = new List<Slot>();
        private List<PortInfo> ports = new List<PortInfo>();
        public readonly HashSet<string> Selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, PortStatus> Status = new Dictionary<string, PortStatus>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> Results = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> Messages = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public event Action<string> PortClicked;
        public event Action<Point> PortMenu;
        public bool Selectable = true;
        public bool ShowStatus;
        public bool PickOne;
        private bool single;
        public event EventHandler SelectionChanged;
        private Slot hover;
        private Slot anchor;
        private bool painting, paintAdd;
        private int laidWidth = -1;
        private readonly Timer pulse;
        private int pulseStep;

        public Faceplate()
        {
            Cursor = Cursors.Default;
            pulse = new Timer();
            pulse.Interval = 60;
            pulse.Tick += delegate { pulseStep = (pulseStep + 1) % 20; Invalidate(); };
        }

        public bool Single
        {
            get { return single; }
            set
            {
                single = value;
                if (single && Selected.Count > 1) SelectNone();
            }
        }

        private int PortW { get { return D(36); } }
        private int PortH { get { return D(30); } }
        private int Gap { get { return D(6); } }

        public void SetPorts(List<PortInfo> list)
        {
            ports = list ?? new List<PortInfo>();
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (PortInfo p in ports) names.Add(p.Name);
            Selected.RemoveWhere(delegate(string n) { return !names.Contains(n); });
            laidWidth = -1;
            Layout2(Width);
            Invalidate();
        }

        public List<string> SelectedSorted()
        {
            return Ports.Sorted(Selected);
        }

        public void SetResults(Dictionary<string, string> results)
        {
            Results = results;
            bool running = false;
            foreach (string v in results.Values) if (v == "running") running = true;
            pulse.Enabled = running;
            Invalidate();
        }

        public int Layout2(int width)
        {
            sections.Clear();
            order.Clear();
            Dictionary<string, Section> byKey = new Dictionary<string, Section>();
            List<Slot> slots = new List<Slot>();
            foreach (PortInfo pi in ports)
            {
                Slot s = new Slot();
                s.Name = pi.Name;
                s.P = Ports.Parse(pi.Name);
                slots.Add(s);
            }
            slots.Sort(delegate(Slot a, Slot b)
            {
                if (a.P == null && b.P == null) return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                if (a.P == null) return 1;
                if (b.P == null) return -1;
                return a.P.CompareTo(b.P);
            });
            List<Section> groups = new List<Section>();
            foreach (Slot s in slots)
            {
                string key = s.P == null ? "?" : s.P.GroupKey;
                Section sec;
                if (!byKey.TryGetValue(key, out sec))
                {
                    sec = new Section();
                    sec.Label = s.P == null ? L.T("otherPorts") : s.P.Type + s.P.Prefix.TrimEnd('/');
                    byKey[key] = sec;
                    groups.Add(sec);
                }
                sec.Slots.Add(s);
                order.Add(s);
            }
            if (width <= 0) { laidWidth = -1; return 0; }
            int x = 0, y = 0, rowH = 0;
            int labelH = D(22);
            int maxCols = Math.Max(2, (width + Gap) / (PortW + Gap));
            int perChunk = maxCols * 2;
            foreach (Section grp in groups)
            {
                int totalCols = (grp.Slots.Count + 1) / 2;
                int chunks = Math.Max(1, (totalCols + maxCols - 1) / maxCols);
                int colsPer = (totalCols + chunks - 1) / chunks;
                perChunk = colsPer * 2;
                for (int start = 0; start < grp.Slots.Count; start += perChunk)
                {
                    List<Slot> chunk = grp.Slots.GetRange(start, Math.Min(perChunk, grp.Slots.Count - start));
                    int ccols = (chunk.Count + 1) / 2;
                    int w = ccols * (PortW + Gap) - Gap;
                    int h = labelH + PortH * 2 + Gap;
                    if (x > 0 && x + w > width)
                    {
                        x = 0;
                        y += rowH + D(14);
                        rowH = 0;
                    }
                    Section part = new Section();
                    part.Label = start == 0 ? grp.Label : "";
                    part.R = new Rectangle(x, y, w, h);
                    part.Slots = chunk;
                    for (int i = 0; i < chunk.Count; i++)
                    {
                        int col = i / 2, row = i % 2;
                        chunk[i].R = new Rectangle(x + col * (PortW + Gap), y + labelH + row * (PortH + Gap), PortW, PortH);
                    }
                    sections.Add(part);
                    x += w + D(22);
                    rowH = Math.Max(rowH, h);
                }
            }
            laidWidth = width;
            return order.Count == 0 ? 0 : y + rowH + D(4);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width != laidWidth) Layout2(Width);
        }

        private Slot HitTest(Point p)
        {
            foreach (Slot s in order) if (Rectangle.Inflate(s.R, D(2), D(2)).Contains(p)) return s;
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Slot s = HitTest(e.Location);
            if (s != hover)
            {
                hover = s;
                Invalidate();
                if (s != null)
                {
                    Tips.Set(this, TipFor(s.Name));
                }
                else Tips.Set(this, null);
            }
            Cursor = s != null && (Selectable || PortClicked != null) ? Cursors.Hand : Cursors.Default;
            if (painting && s != null && Selectable)
            {
                bool changed = paintAdd ? Selected.Add(s.Name) : Selected.Remove(s.Name);
                if (changed) Raise();
            }
            base.OnMouseMove(e);
        }

        private string TipFor(string name)
        {
            List<string> parts = new List<string>();
            PortName pn = Ports.Parse(name);
            parts.Add(pn != null ? pn.Long : name);
            foreach (PortInfo p in ports) if (p.Name == name && p.Description.Length > 0) parts.Add(p.Description);
            PortStatus st;
            if (Status.TryGetValue(name, out st))
            {
                if (st.Name.Length > 0 && !parts.Contains(st.Name)) parts.Add(st.Name);
                parts.Add(L.StatusText(st.Status) + (st.Vlan.Length > 0 ? ", " + (st.Vlan == "trunk" ? L.T("trunk") : "VLAN " + st.Vlan) : ""));
            }
            string r;
            if (Results.TryGetValue(name, out r)) parts.Add(L.ResultText(r));
            string msg;
            if (Messages.TryGetValue(name, out msg) && msg.Length > 0) parts.Add(msg);
            return string.Join("\n", parts.ToArray());
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = null;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Slot s = HitTest(e.Location);
            if (e.Button == MouseButtons.Right && s != null && Selectable && PortMenu != null)
            {
                if (!Selected.Contains(s.Name))
                {
                    Selected.Clear();
                    Selected.Add(s.Name);
                    anchor = s;
                    Raise();
                }
                PortMenu(e.Location);
                return;
            }
            if (e.Button != MouseButtons.Left || s == null) return;
            if (!Selectable)
            {
                Action<string> pc = PortClicked;
                if (pc != null) pc(s.Name);
                return;
            }
            if (single)
            {
                bool had = Selected.Contains(s.Name);
                Selected.Clear();
                if (!had) Selected.Add(s.Name);
                anchor = s;
                Raise();
                return;
            }
            if (PickOne && (ModifierKeys & (Keys.Shift | Keys.Control)) == 0)
            {
                bool only = Selected.Count == 1 && Selected.Contains(s.Name);
                Selected.Clear();
                if (!only) Selected.Add(s.Name);
                anchor = s;
                paintAdd = true;
                painting = !only;
                Capture = true;
                Raise();
                return;
            }
            if ((ModifierKeys & Keys.Shift) != 0 && anchor != null)
            {
                int a = order.IndexOf(anchor), b = order.IndexOf(s);
                if (a > b) { int t = a; a = b; b = t; }
                for (int i = a; i <= b; i++) Selected.Add(order[i].Name);
                Raise();
                return;
            }
            paintAdd = !Selected.Contains(s.Name);
            if (paintAdd) Selected.Add(s.Name); else Selected.Remove(s.Name);
            anchor = s;
            painting = true;
            Capture = true;
            Raise();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            painting = false;
            Capture = false;
            base.OnMouseUp(e);
        }

        private void Raise()
        {
            Invalidate();
            EventHandler h = SelectionChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        public void SelectAll()
        {
            foreach (Slot s in order) Selected.Add(s.Name);
            Raise();
        }

        public void SelectNone()
        {
            Selected.Clear();
            Raise();
        }

        public void SelectWhere(Func<string, PortStatus, bool> test)
        {
            Selected.Clear();
            foreach (Slot s in order)
            {
                PortStatus st;
                Status.TryGetValue(s.Name, out st);
                if (test(s.Name, st)) Selected.Add(s.Name);
            }
            Raise();
        }

        public void SetSelection(IEnumerable<string> names)
        {
            Selected.Clear();
            HashSet<string> have = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Slot s in order) have.Add(s.Name);
            foreach (string n in names) if (have.Contains(n)) Selected.Add(n);
            if (single && Selected.Count > 1) Selected.Clear();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            if (laidWidth != Width) Layout2(Width);
            foreach (Section sec in sections)
            {
                if (!string.IsNullOrEmpty(sec.Label))
                {
                    Ui.Text(g, sec.Label, Fonts.Strong(12f * Sc), new Rectangle(sec.R.X, sec.R.Y, Math.Max(sec.R.Width, D(80)), D(18)), p.Muted, Ui.Left);
                    string sp = sec.Slots.Count > 0 && sec.Slots[0].P != null ? Ports.Speed(sec.Slots[0].P.Type) : "";
                    if (sp.Length > 0)
                    {
                        int lw = Ui.Measure(sec.Label, Fonts.Strong(12f * Sc)).Width;
                        Ui.Text(g, sp, Fonts.Body(11.5f * Sc), new Rectangle(sec.R.X + lw + D(6), sec.R.Y, D(60), D(18)), p.Faint, Ui.Left);
                    }
                }
                foreach (Slot s in sec.Slots) PaintPort(g, s);
            }
        }

        private void PaintPort(Graphics g, Slot s)
        {
            Palette p = Theme.P;
            bool sel = Selected.Contains(s.Name);
            bool hv = hover == s && Selectable;
            PortStatus st;
            Status.TryGetValue(s.Name, out st);
            string result;
            Results.TryGetValue(s.Name, out result);
            RectangleF r = new RectangleF(s.R.X + 0.5f, s.R.Y + 0.5f, s.R.Width - 1, s.R.Height - 1);
            bool disabled = st != null && (st.Status == "disabled");
            Color fill = sel ? (hv ? p.OrangeHover : p.Orange) : (hv ? p.HoverFill : p.Surface2);
            Color border = sel ? p.Orange : (hv ? p.Faint : p.Border);
            Color text = sel ? p.OnOrange : (disabled ? p.Faint : p.Text);
            if (ShowStatus && st != null && !sel)
            {
                Color sc = st.Status == "connected" ? p.Success : st.Status == "err-disabled" ? p.Danger : Color.Empty;
                if (!sc.IsEmpty)
                {
                    fill = Theme.Mix(sc, p.Surface, hv ? 0.62f : p.Dark ? 0.72f : 0.8f);
                    border = sc;
                }
            }
            if (result != null && !sel)
            {
                Color rc = Ui.StatusColor(result);
                if (result == "running") rc = Theme.Mix(p.Orange, p.Surface2, (float)Math.Abs(10 - pulseStep) / 14f);
                fill = Theme.Mix(rc, p.Surface, p.Dark ? 0.72f : 0.8f);
                border = rc;
            }
            Ui.FillRound(g, r, 6 * Sc, fill);
            Ui.StrokeRound(g, r, 6 * Sc, border, (result != null || sel) ? 1.5f * Sc : Math.Max(1f, Sc));
            bool sfp = s.P != null && (s.P.Type == "Te" || s.P.Type == "Twe" || s.P.Type == "Fo" || s.P.Type == "Hu");
            if (!sfp && s.P != null && s.P.Type != "Po")
            {
                float nw = r.Width * 0.36f, nh = D(4);
                RectangleF notch = new RectangleF(r.X + (r.Width - nw) / 2f, r.Bottom - nh - D(2), nw, nh);
                Ui.FillRound(g, notch, 1.5f * Sc, sel ? Color.FromArgb(70, Theme.Charcoal) : (p.Dark ? Theme.Mix(p.Border, fill, 0.2f) : p.Border));
            }
            else if (sfp)
            {
                RectangleF bar = new RectangleF(r.X + D(5), r.Bottom - D(6), r.Width - D(10), D(2));
                Ui.FillRound(g, bar, 1 * Sc, sel ? Color.FromArgb(70, Theme.Charcoal) : p.Border);
            }
            string label = s.P != null ? s.P.Number.ToString() : s.Name;
            Font f = Fonts.Strong((label.Length > 2 ? 10.5f : 11.5f) * Sc);
            Ui.Text(g, label, f, new Rectangle(s.R.X, s.R.Y - D(3), s.R.Width, s.R.Height), text, Ui.Center);
            if (st != null)
            {
                Color led = st.Status == "connected" ? p.Success : st.Status == "err-disabled" ? p.Danger : Color.Empty;
                if (!led.IsEmpty)
                {
                    float d = 6 * Sc;
                    using (SolidBrush br = new SolidBrush(led)) g.FillEllipse(br, r.Right - d - D(3), r.Y + D(3), d, d);
                }
                if (disabled && !sel)
                {
                    using (Pen pen = new Pen(Color.FromArgb(120, p.Faint), Math.Max(1f, Sc)))
                        g.DrawLine(pen, r.X + D(5), r.Bottom - D(5), r.Right - D(5), r.Y + D(5));
                }
            }
            if (result == "ok" || result == "failed" || result == "warn")
            {
                float d = 13 * Sc;
                RectangleF b = new RectangleF(r.Right - d + D(4), r.Y - D(5), d, d);
                using (SolidBrush br = new SolidBrush(Ui.StatusColor(result))) g.FillEllipse(br, b);
                Icons.Draw(g, result == "ok" ? "check" : result == "warn" ? "priority_high" : "close", b, Color.White, 10 * Sc, false);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) pulse.Dispose();
            base.Dispose(disposing);
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO.Ports;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class HostDialog : DialogForm
    {
        private readonly Host host;
        private readonly bool isNew;
        private TextField name, address, port, user, pass, ports;
        private Segmented kind;
        private Dropdown com, baud, model, folder;
        private Pane sshPane, serialPane, demoPane, rdpPane;
        private Dropdown size;
        private Check startFull, clip;
        private Btn more;
        private Label userLabel, passLabel, passHint, portsLabel, portsHint;
        private int passX, userX;
        private string lastKind;
        public Host Result;

        public HostDialog(Host source) : this(source, "") { }

        public HostDialog(Host source, string inFolder)
            : base(source == null ? L.T("addSwitch") : L.F("editSwitch", source.Name), source == null ? "add" : "edit", 620, 640)
        {
            isNew = source == null;
            host = source == null ? new Host() : source.Clone();
            if (isNew) host.Group = inFolder;
            more = AddButton(L.T("advanced"), "tune", BtnKind.Ghost, delegate { Advanced(); });
            Build();
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            AddButton(isNew ? L.T("addSwitchShort") : L.T("save"), "check", BtnKind.Primary, delegate { Save(); });
        }

        private int D(float v) { return Ui.D(v); }

        private Label Caption(Control parent, string text, int x, int y)
        {
            Label l = Ui.Label(text, Fonts.Strong(13f * Ui.Sc), Theme.P.Text);
            l.Location = new Point(x, y);
            parent.Controls.Add(l);
            return l;
        }

        private TextField Field(Control parent, string label, string value, string placeholder, string icon, bool pw, bool mono, int x, int y, int w)
        {
            Caption(parent, label, x, y);
            TextField f = new TextField(value, placeholder, icon, pw, mono);
            f.Bounds = new Rectangle(x, y + D(24), w, D(40));
            parent.Controls.Add(f);
            return f;
        }

        private Label Hint(Control parent, string text, int x, int y, int w)
        {
            Label l = Ui.Label(text, Fonts.Body(12.5f * Ui.Sc), Theme.P.Muted);
            l.AutoSize = false;
            l.Bounds = new Rectangle(x, y, w, Ui.WrapHeight(text, l.Font, w) + D(2));
            parent.Controls.Add(l);
            return l;
        }

        private void Build()
        {
            Pane c = Body;
            int L0 = D(24), W = D(572), half = (W - D(16)) / 2;
            int y = D(20);
            name = Field(c, L.T("fieldName"), host.Name, L.T("phName"), "label", false, false, L0, y, half);
            Caption(c, L.T("fieldFolder"), L0 + half + D(16), y);
            folder = new Dropdown();
            folder.Bounds = new Rectangle(L0 + half + D(16), y + D(24), half, D(40));
            folder.Items.Add(new DropItem(L.T("noFolder"), ""));
            List<string> paths = new List<string>(Store.Folders);
            paths.Sort(StringComparer.CurrentCultureIgnoreCase);
            foreach (string path in paths) folder.Items.Add(new DropItem(path.Replace("/", " / "), path) { Icon = "folder" });
            folder.SelectValue(host.Group);
            if (folder.SelectedIndex < 0) folder.SelectedIndex = 0;
            c.Controls.Add(folder);
            y += D(80);
            Caption(c, L.T("fieldKind"), L0, y);
            int sel = Math.Max(0, Array.IndexOf(Kinds, host.Kind));
            kind = new Segmented(new[] { "SSH", "Telnet", L.T("kindSerial"), L.T("kindRdp"), L.T("kindDemo") }, sel);
            kind.Location = new Point(L0, y + D(24));
            kind.Changed += delegate { ShowKind(); };
            c.Controls.Add(kind);
            y += D(80);

            sshPane = new Pane { BackColor = Theme.P.Surface, Bounds = new Rectangle(0, y, D(620), D(70)) };
            address = Field(sshPane, L.T("fieldAddress"), host.Address, "10.0.1.2", "dns", false, false, L0, 0, W - D(140));
            port = Field(sshPane, L.T("fieldPort"), host.Port.ToString(), "22", null, false, false, L0 + W - D(124), 0, D(124));
            c.Controls.Add(sshPane);

            serialPane = new Pane { BackColor = Theme.P.Surface, Bounds = new Rectangle(0, y, D(620), D(70)) };
            Caption(serialPane, L.T("fieldCom"), L0, 0);
            com = new Dropdown();
            com.Bounds = new Rectangle(L0, D(24), half, D(40));
            List<string> names = new List<string>();
            try { names.AddRange(SerialPort.GetPortNames()); } catch { }
            if (!names.Contains(host.ComPort)) names.Add(host.ComPort);
            names.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string n in names) com.Items.Add(new DropItem(n, n) { Icon = "usb" });
            com.SelectValue(host.ComPort);
            serialPane.Controls.Add(com);
            Caption(serialPane, L.T("fieldBaud"), L0 + half + D(16), 0);
            baud = new Dropdown();
            baud.Bounds = new Rectangle(L0 + half + D(16), D(24), half, D(40));
            foreach (int b in new[] { 9600, 19200, 38400, 57600, 115200 }) baud.Items.Add(new DropItem(b.ToString(), b));
            baud.SelectValue(host.Baud);
            if (baud.SelectedIndex < 0) baud.SelectedIndex = 0;
            serialPane.Controls.Add(baud);
            c.Controls.Add(serialPane);

            demoPane = new Pane { BackColor = Theme.P.Surface, Bounds = new Rectangle(0, y, D(620), D(70)) };
            Caption(demoPane, L.T("fieldModel"), L0, 0);
            model = new Dropdown();
            model.Bounds = new Rectangle(L0, D(24), W, D(40));
            model.Items.Add(new DropItem("Catalyst 9300 48 ports", "C9300-48P") { Sub = "IOS XE", Icon = "router" });
            model.Items.Add(new DropItem("Catalyst 2960X 24 ports", "WS-C2960X-24PS-L") { Sub = "IOS 15", Icon = "router" });
            model.Items.Add(new DropItem("Catalyst 9200L 48 ports", "C9200L-48P-4X") { Sub = "IOS XE", Icon = "router" });
            model.Items.Add(new DropItem("Catalyst 9200L stack of 2", "C9200L-48P-4X-STACK") { Sub = "IOS XE", Icon = "router" });
            model.SelectValue(string.IsNullOrEmpty(host.DemoModel) ? "C9300-48P" : host.DemoModel);
            demoPane.Controls.Add(model);
            c.Controls.Add(demoPane);
            y += D(80);

            user = Field(c, L.T("fieldUser"), host.Username, "admin", "person", false, false, L0, y, half);
            userLabel = (Label)c.Controls[c.Controls.Count - 2];
            string pw = Secret.Reveal(host.Password);
            if (pw.Length == 0 && host.AutoEnable && (host.Kind == "serial" || host.Kind == "demo"))
            {
                pw = Secret.Reveal(host.Enable);
                host.Enable = "";
            }
            pass = Field(c, L.T("fieldPassword"), pw, null, "key", true, false, L0 + half + D(16), y, half);
            passLabel = (Label)c.Controls[c.Controls.Count - 2];
            passX = L0 + half + D(16);
            userX = L0;
            y += D(68);
            passHint = Hint(c, L.T("passwordHint"), L0, y, W);
            y += D(36);

            List<string> names2 = new List<string>();
            foreach (PortInfo p in host.Ports) names2.Add(p.Name);
            ports = Field(c, L.T("fieldPorts"), Ports.Compact(names2), "Gi1/0/1-48, Te1/1/1-4", "settings_ethernet", false, true, L0, y, W);
            portsLabel = (Label)c.Controls[c.Controls.Count - 2];
            rdpPane = new Pane { BackColor = Theme.P.Surface, Bounds = new Rectangle(0, y, D(620), D(110)) };
            Caption(rdpPane, L.T("rdpSize"), L0, 0);
            size = new Dropdown();
            size.Bounds = new Rectangle(L0, D(24), half, D(40));
            size.Items.Add(new DropItem(L.T("rdpFit"), "fit"));
            foreach (string r in new[] { "1280x720", "1366x768", "1600x900", "1920x1080", "2560x1440", "3840x2160" }) size.Items.Add(new DropItem(r.Replace("x", " x "), r));
            size.SelectValue(host.RdpSize);
            if (size.SelectedIndex < 0) size.SelectedIndex = 0;
            rdpPane.Controls.Add(size);
            startFull = new Check(L.T("rdpFull"), host.RdpFull);
            startFull.Location = new Point(L0 + half + D(16), D(16));
            rdpPane.Controls.Add(startFull);
            clip = new Check(L.T("rdpClipboard"), host.RdpClipboard);
            clip.Location = new Point(L0 + half + D(16), D(48));
            rdpPane.Controls.Add(clip);
            c.Controls.Add(rdpPane);
            y += D(68);
            portsHint = Hint(c, L.T("portsFieldHint"), L0, y, W);
            lastKind = KindValue;
            ShowKind();
        }

        private static readonly string[] Kinds = { "ssh", "telnet", "serial", "rdp", "demo" };

        private string KindValue { get { return Kinds[kind.SelectedIndex]; } }

        private static bool Networked(string k) { return k == "ssh" || k == "telnet" || k == "rdp"; }

        private void ShowKind()
        {
            string k = KindValue;
            sshPane.Visible = Networked(k);
            rdpPane.Visible = k == "rdp";
            ports.Visible = portsLabel.Visible = portsHint.Visible = k != "rdp";
            more.Visible = k != "demo";
            string at = port.Text.Trim();
            if (Networked(k) && (at == "22" || at == "23" || at == "3389") && k != lastKind) port.Text = Host.DefaultPort(k).ToString();
            if (Networked(k)) lastKind = k;
            serialPane.Visible = k == "serial";
            demoPane.Visible = k == "demo";
            user.Visible = userLabel.Visible = k != "demo";
            int px = k == "demo" ? userX : passX;
            pass.Left = px;
            passLabel.Left = px;
            passHint.Text = L.T(k == "demo" ? "demoPasswordHint" : k == "rdp" ? "rdpPasswordHint" : k == "telnet" ? "telnetPasswordHint" : "passwordHint");
        }

        private void Advanced()
        {
            using (AdvancedForm f = new AdvancedForm(host, KindValue)) f.ShowDialog(this);
        }

        private void Save()
        {
            bool ok = true;
            if (name.Text.Trim().Length == 0) { name.Error = true; name.Invalidate(); ok = false; }
            string k = KindValue;
            int portNo = 22;
            if (Networked(k))
            {
                if (address.Text.Trim().Length == 0 || address.Text.Trim().Contains(" ")) { address.Error = true; address.Invalidate(); ok = false; }
                if (!int.TryParse(port.Text.Trim(), out portNo) || portNo < 1 || portNo > 65535) { port.Error = true; port.Invalidate(); ok = false; }
            }
            List<string> errors = new List<string>();
            List<string> list = k == "rdp" ? new List<string>() : Ports.Expand(ports.Text, errors);
            if (errors.Count > 0)
            {
                ports.Error = true;
                ports.Invalidate();
                portsHint.Text = L.F("badPorts", string.Join(", ", errors.ToArray()));
                portsHint.ForeColor = Theme.P.Danger;
                ok = false;
            }
            if (!ok) return;
            host.Name = name.Text.Trim();
            host.Group = folder.Value as string ?? "";
            host.Kind = k;
            host.Address = address.Text.Trim();
            host.Port = portNo;
            if (k != "telnet") host.Raw = false;
            host.Legacy = true;
            host.ComPort = com.Value as string ?? "COM1";
            host.Baud = baud.Value is int ? (int)baud.Value : 9600;
            host.DemoModel = model.Value as string ?? "C9300-48P";
            host.Username = k == "demo" ? "" : user.Text.Trim();
            host.Password = Secret.Protect(pass.Text);
            if (k == "demo" || k == "rdp") host.Enable = "";
            host.RdpSize = size.Value as string ?? "fit";
            host.RdpFull = startFull.Checked;
            host.RdpClipboard = clip.Checked;
            host.Ports.Clear();
            foreach (string n in Ports.Sorted(list)) host.Ports.Add(new PortInfo(n, ""));
            if (host.Ports.Count > 0) host.PortsAsked = true;
            Result = host;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            name.Box.Focus();
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Windows.Forms;

namespace Switchsmith
{
    internal static class Icons
    {
        private static readonly Dictionary<string, int> map = new Dictionary<string, int>
        {
            { "router", 0xE328 }, { "lan", 0xEB2F }, { "dns", 0xE875 }, { "settings_ethernet", 0xE8BE },
            { "terminal", 0xEB8E }, { "add", 0xE145 }, { "delete", 0xE872 }, { "edit", 0xE150 },
            { "content_copy", 0xE14D }, { "content_paste", 0xE14F }, { "search", 0xE8B6 }, { "folder", 0xE2C7 },
            { "folder_open", 0xE2C8 }, { "rocket_launch", 0xEB9B }, { "bolt", 0xEA0B }, { "play_arrow", 0xE037 },
            { "stop", 0xE047 }, { "check", 0xE5CA }, { "check_circle", 0xE86C }, { "close", 0xE14C },
            { "error", 0xE000 }, { "warning", 0xE002 }, { "info", 0xE88E }, { "sync", 0xE627 },
            { "refresh", 0xE5D5 }, { "cable", 0xEFE6 }, { "usb", 0xE1E0 }, { "key", 0xE73C },
            { "lock", 0xE88D }, { "lock_open", 0xE898 }, { "visibility", 0xE417 }, { "visibility_off", 0xE8F5 },
            { "save", 0xE161 }, { "upload", 0xE2C6 }, { "download", 0xE171 }, { "history", 0xE28E },
            { "description", 0xE873 }, { "tune", 0xE429 }, { "settings", 0xE8B8 }, { "link", 0xE157 },
            { "link_off", 0xE16F }, { "power", 0xE63C }, { "power_off", 0xE646 }, { "expand_more", 0xE5CF },
            { "expand_less", 0xE5CE }, { "chevron_right", 0xE409 }, { "chevron_left", 0xE408 }, { "more_vert", 0xE5D4 },
            { "select_all", 0xE162 }, { "deselect", 0xEBB6 }, { "filter_list", 0xE152 }, { "label", 0xE892 },
            { "wifi", 0xE63E }, { "videocam", 0xE04B }, { "print", 0xE555 }, { "call", 0xE0B0 },
            { "computer", 0xE30A }, { "devices", 0xE1B1 }, { "hub", 0xE9F4 }, { "list", 0xE896 },
            { "grid_view", 0xE9B0 }, { "dashboard", 0xE871 }, { "backup", 0xE864 }, { "undo", 0xE166 },
            { "schedule", 0xE192 }, { "speed", 0xE9E4 }, { "sensors", 0xE51E }, { "auto_awesome", 0xE65F },
            { "science", 0xEA4B }, { "layers", 0xE53B }, { "code", 0xE86F }, { "keyboard", 0xE312 },
            { "help", 0xE887 }, { "article", 0xEF42 }, { "drag_indicator", 0xE945 }, { "person", 0xE7FD },
            { "shield", 0xE75B }, { "vpn_key", 0xE0DA }, { "storage", 0xE1DB }, { "memory", 0xE322 },
            { "radio_button_checked", 0xE837 }, { "radio_button_unchecked", 0xE836 }, { "circle", 0xEF4A }, { "pending", 0xEF64 },
            { "hourglass_empty", 0xE88B }, { "task_alt", 0xE2E6 }, { "cancel", 0xE5C9 }, { "block", 0xE033 },
            { "open_in_new", 0xE895 }, { "logout", 0xE9BA }, { "login", 0xEA77 }, { "note_add", 0xE89C },
            { "file_copy", 0xE173 }, { "clear_all", 0xE0B8 }, { "manage_search", 0xF02F }, { "checklist", 0xE6B1 },
            { "view_list", 0xE8EF }, { "construction", 0xEA3C }, { "device_hub", 0xE335 }, { "security", 0xE32A },
            { "tag", 0xE9EF }, { "minimize", 0xE931 }, { "crop_square", 0xE3C1 }, { "filter_none", 0xE3E0 },
            { "check_box", 0xE834 }, { "check_box_outline_blank", 0xE835 }, { "indeterminate_check_box", 0xE909 }, { "arrow_drop_down", 0xE5C5 },
            { "arrow_upward", 0xE5D8 }, { "arrow_downward", 0xE5DB }, { "swap_horiz", 0xE8D4 }, { "bookmark", 0xE866 },
            { "palette", 0xE3B7 }, { "dark_mode", 0xE51C }, { "light_mode", 0xE518 }, { "translate", 0xE8E2 },
            { "data_object", 0xEAD3 }, { "playlist_add", 0xE03B }, { "playlist_play", 0xE05F }, { "format_list_numbered", 0xE242 },
            { "keyboard_return", 0xE31B }, { "monitor_heart", 0xEAA2 }, { "fact_check", 0xF0C5 }, { "rule", 0xF1C2 },
            { "difference", 0xEB7D }, { "compare_arrows", 0xE915 }, { "wrap_text", 0xE25B }, { "text_fields", 0xE262 },
            { "pin", 0xF045 }, { "numbers", 0xEAC7 }, { "priority_high", 0xE645 }, { "restart_alt", 0xF053 },
            { "unfold_more", 0xE5D7 }, { "open_in_full", 0xF1CE },
        };

        public static string Glyph(string name)
        {
            int cp;
            if (name != null && map.TryGetValue(name, out cp)) return char.ConvertFromUtf32(cp);
            return "";
        }

        public static void Draw(Graphics g, string name, RectangleF r, Color c, float px, bool fill)
        {
            string s = Glyph(name);
            if (s.Length == 0 || !Fonts.HasSymbols) return;
            Font f = Fonts.Symbol(px, fill);
            int cx = (int)Math.Round(r.X + r.Width / 2f), cy = (int)Math.Round(r.Y + r.Height / 2f);
            int box = (int)Math.Ceiling(px) + 8;
            TextRenderer.DrawText(g, s, f, new Rectangle(cx - box / 2, cy - box / 2, box, box), c,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoClipping);
        }

        public static GraphicsPath Rounded(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        public static Bitmap App(int size)
        {
            Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                Smooth(g);
                g.Clear(Color.Transparent);
                float s = size / 512f;
                using (GraphicsPath bg = Rounded(new RectangleF(0, 0, size, size), 112 * s))
                using (SolidBrush br = new SolidBrush(Theme.Charcoal))
                    g.FillPath(br, bg);
                float w = 76, h = 68, gap = 22;
                float x0 = 256 - (4 * w + 3 * gap) / 2f;
                float[] ys = { 150, 150 + h + 28 };
                bool[,] on = { { true, true, false, true }, { false, true, true, false } };
                for (int row = 0; row < 2; row++)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        RectangleF r = new RectangleF((x0 + i * (w + gap)) * s, ys[row] * s, w * s, h * s);
                        Color c = on[row, i] ? Theme.Orange : Theme.C(0x5B6672);
                        using (GraphicsPath p = Rounded(r, 16 * s))
                        using (SolidBrush br = new SolidBrush(c))
                            g.FillPath(br, p);
                        if (size >= 32)
                        {
                            float nw = r.Width * 0.4f, nh = r.Height * 0.26f;
                            RectangleF notch = new RectangleF(r.X + (r.Width - nw) / 2f, r.Bottom - nh, nw, nh + 0.5f);
                            using (SolidBrush br = new SolidBrush(Theme.Charcoal)) g.FillRectangle(br, notch);
                        }
                    }
                }
                RectangleF bar = new RectangleF(x0 * s, 356 * s, (4 * w + 3 * gap) * s, 22 * s);
                using (GraphicsPath p = Rounded(bar, 11 * s))
                using (SolidBrush br = new SolidBrush(Color.FromArgb(110, Theme.OffWhite)))
                    g.FillPath(br, p);
            }
            return b;
        }

        public static Icon MakeIcon(int size)
        {
            using (Bitmap bmp = App(size))
            {
                IntPtr h = bmp.GetHicon();
                try
                {
                    using (Icon tmp = Icon.FromHandle(h)) return (Icon)tmp.Clone();
                }
                finally { Native.DestroyIcon(h); }
            }
        }

        private static readonly string[] NovaPaths =
        {
            "F28C28|M52 92C44 60 46 34 58 22C72 30 88 50 96 70Z",
            "F28C28|M148 92C156 60 154 34 142 22C128 30 112 50 104 70Z",
            "20252B|M60 80C56 60 58 44 63 36C72 44 80 56 86 68Z",
            "20252B|M140 80C144 60 142 44 137 36C128 44 120 56 114 68Z",
            "F28C28|M100 58C140 58 172 80 170 112C168 136 130 160 100 174C70 160 32 136 30 112C28 80 60 58 100 58Z",
            "F5F3EF|clip|M100 180C82 168 50 150 36 124C58 128 80 122 100 136C120 122 142 128 164 124C150 150 118 168 100 180Z",
            "F5F3EF|M100 74C101 81 103 83 110 84C103 85 101 87 100 94C99 87 97 85 90 84C97 83 99 81 100 74Z",
        };

        private static GraphicsPath ParsePath(string d)
        {
            GraphicsPath p = new GraphicsPath();
            List<float> nums = new List<float>();
            char cmd = ' ';
            PointF cur = PointF.Empty;
            int i = 0;
            while (true)
            {
                bool end = i >= d.Length;
                char ch = end ? 'Z' : d[i];
                if (end || char.IsLetter(ch))
                {
                    if (cmd == 'M' && nums.Count >= 2) { cur = new PointF(nums[0], nums[1]); p.StartFigure(); }
                    else if (cmd == 'C')
                    {
                        for (int k = 0; k + 5 < nums.Count; k += 6)
                        {
                            PointF c1 = new PointF(nums[k], nums[k + 1]), c2 = new PointF(nums[k + 2], nums[k + 3]), e = new PointF(nums[k + 4], nums[k + 5]);
                            p.AddBezier(cur, c1, c2, e);
                            cur = e;
                        }
                    }
                    nums.Clear();
                    if (end) break;
                    cmd = ch;
                    if (cmd == 'Z') p.CloseFigure();
                    i++;
                    continue;
                }
                if (ch == ' ' || ch == ',') { i++; continue; }
                int s = i;
                i++;
                while (i < d.Length && (char.IsDigit(d[i]) || d[i] == '.')) i++;
                nums.Add(float.Parse(d.Substring(s, i - s), CultureInfo.InvariantCulture));
            }
            return p;
        }

        public static void Nova(Graphics g, RectangleF r)
        {
            Smooth(g);
            GraphicsState state = g.Save();
            float scale = Math.Min(r.Width / 160f, r.Height / 168f);
            g.TranslateTransform(r.X + (r.Width - 160 * scale) / 2f, r.Y + (r.Height - 168 * scale) / 2f);
            g.ScaleTransform(scale, scale);
            g.TranslateTransform(-20, -14);
            using (GraphicsPath head = ParsePath(NovaPaths[4].Split('|')[1]))
            {
                foreach (string spec in NovaPaths)
                {
                    string[] parts = spec.Split('|');
                    Color c = Theme.C(int.Parse(parts[0], NumberStyles.HexNumber));
                    using (GraphicsPath path = ParsePath(parts[parts.Length - 1]))
                    using (SolidBrush br = new SolidBrush(c))
                    {
                        if (parts.Length == 3)
                        {
                            Region old = g.Clip;
                            g.SetClip(head, CombineMode.Intersect);
                            g.FillPath(br, path);
                            g.Clip = old;
                        }
                        else g.FillPath(br, path);
                    }
                }
            }
            using (SolidBrush dark = new SolidBrush(Theme.Charcoal))
            using (SolidBrush white = new SolidBrush(Color.White))
            {
                g.FillEllipse(dark, 76 - 7, 110 - 9, 14, 18);
                g.FillEllipse(dark, 124 - 7, 110 - 9, 14, 18);
                g.FillEllipse(white, 78.5f - 2.4f, 106 - 2.4f, 4.8f, 4.8f);
                g.FillEllipse(white, 126.5f - 2.4f, 106 - 2.4f, 4.8f, 4.8f);
                g.FillEllipse(dark, 100 - 9, 163 - 6.5f, 18, 13);
            }
            g.Restore(state);
        }

        public static void NovaBadge(Graphics g, RectangleF r)
        {
            Smooth(g);
            using (GraphicsPath p = Rounded(r, r.Width * 0.22f))
            using (SolidBrush br = new SolidBrush(Theme.Charcoal))
                g.FillPath(br, p);
            float pad = r.Width * 0.16f;
            Nova(g, RectangleF.Inflate(r, -pad, -pad));
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class PlainBox : TextBox
    {
        public string Hint = "";

        private void DrawHint(Graphics g)
        {
            Color a = Theme.P.Faint, b = Theme.P.Muted;
            TextRenderer.DrawText(g, Hint, Font, new Rectangle(0, 0, ClientSize.Width, ClientSize.Height), Color.FromArgb((a.R + b.R) / 2, (a.G + b.G) / 2, (a.B + b.B) / 2), BackColor,
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.Top);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x7C && m.LParam != IntPtr.Zero)
            {
                int which = m.WParam.ToInt32();
                int next = System.Runtime.InteropServices.Marshal.ReadInt32(m.LParam, 4);
                if (which == -20) System.Runtime.InteropServices.Marshal.WriteInt32(m.LParam, 4, next & ~0x7000);
                else if (which == -16) System.Runtime.InteropServices.Marshal.WriteInt32(m.LParam, 4, next & ~3);
            }
            base.WndProc(ref m);
            if ((m.Msg != 0x0F && m.Msg != 0x318) || Hint.Length == 0 || TextLength > 0) return;
            if (m.Msg == 0x0F) using (Graphics g = Graphics.FromHwnd(Handle)) DrawHint(g);
            else if (m.Msg == 0x318) using (Graphics g = Graphics.FromHdc(m.WParam)) DrawHint(g);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            if (Hint.Length > 0 && TextLength < 2) Invalidate();
        }
    }

    internal sealed class TextField : Painted
    {
        public readonly TextBox Box;
        public string Icon;
        private readonly bool password;
        private bool reveal;
        public event EventHandler Changed;
        public event EventHandler Submit;
        public bool Error;

        public TextField(string text, string placeholder, string icon, bool password, bool mono)
        {
            Icon = icon;
            this.password = password;
            Cursor = Cursors.IBeam;
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Box = new PlainBox();
            Box.AutoSize = false;
            Box.BorderStyle = BorderStyle.None;
            Box.Font = mono ? Fonts.Mono(13.5f * Sc) : Fonts.Body(14f * Sc);
            Box.BackColor = Theme.P.Surface2;
            Box.ForeColor = Theme.P.Text;
            Box.Text = text ?? "";
            if (password) Box.UseSystemPasswordChar = true;
            Box.TextChanged += delegate { Error = false; Invalidate(); EventHandler h = Changed; if (h != null) h(this, EventArgs.Empty); };
            Box.GotFocus += delegate { Invalidate(); };
            Box.LostFocus += delegate { Invalidate(); };
            Box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    EventHandler h = Submit;
                    if (h != null) h(this, EventArgs.Empty);
                }
            };
            Controls.Add(Box);
            Size = new Size(D(260), D(38));
            BackColor = Theme.P.Surface2;
            ((PlainBox)Box).Hint = placeholder ?? "";
        }

        public override string Text
        {
            get { return Box == null ? "" : Box.Text; }
            set { if (Box != null) Box.Text = value; }
        }

        private int LeftPad { get { return string.IsNullOrEmpty(Icon) ? D(12) : D(38); } }
        private int RightPad { get { return password ? D(38) : D(12); } }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (Box == null) return;
            int h = Box.PreferredHeight;
            int before = Box.Width;
            Box.Bounds = new Rectangle(LeftPad, (Height - h) / 2, Math.Max(10, Width - LeftPad - RightPad), h + D(4));
            if (Box.Width != before) ShowStart();
        }

        private void ShowStart()
        {
            if (!Box.IsHandleCreated) return;
            int start = Box.SelectionStart, length = Box.SelectionLength;
            Box.Select(0, 0);
            Box.ScrollToCaret();
            if (!Box.Focused) return;
            Box.Select(start, length);
            Box.ScrollToCaret();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (password && e.X > Width - D(36))
            {
                reveal = !reveal;
                Box.UseSystemPasswordChar = !reveal;
                Invalidate();
                return;
            }
            Box.Focus();
            Box.SelectionStart = Box.TextLength;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Cursor = password && e.X > Width - D(36) ? Cursors.Hand : Cursors.IBeam;
            base.OnMouseMove(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            RectangleF r = new RectangleF(Sc * 0.5f, Sc * 0.5f, Width - Sc - 1, Height - Sc - 1);
            bool focus = Box.Focused;
            Ui.FillRound(g, r, 10 * Sc, p.Surface2);
            Color border = Error ? p.Danger : focus ? p.Orange : (Hover ? p.Faint : p.Border);
            Ui.StrokeRound(g, r, 10 * Sc, border, focus || Error ? 1.6f * Sc : Math.Max(1f, Sc));
            if (focus && !Error) Ui.StrokeRound(g, RectangleF.Inflate(r, -2 * Sc, -2 * Sc), 8 * Sc, Color.FromArgb(40, p.Orange), 2 * Sc);
            if (!string.IsNullOrEmpty(Icon)) Icons.Draw(g, Icon, new RectangleF(D(10), 0, D(22), Height), focus ? p.Orange : p.Faint, 19 * Sc, false);
            if (password) Icons.Draw(g, reveal ? "visibility_off" : "visibility", new RectangleF(Width - D(32), 0, D(22), Height), p.Faint, 19 * Sc, false);
        }

        public void Retheme()
        {
            Box.BackColor = Theme.P.Surface2;
            Box.ForeColor = Theme.P.Text;
        }
    }

    internal sealed class DropItem
    {
        public string Text;
        public string Sub;
        public string Icon;
        public Color Dot = Color.Empty;
        public object Value;

        public DropItem(string text, object value) { Text = text; Value = value; }
    }

    internal sealed class Dropdown : Painted
    {
        public readonly List<DropItem> Items = new List<DropItem>();
        private int selected = -1;
        public string Placeholder = "";
        public event EventHandler Changed;
        private ContextMenuStrip menu;

        public Dropdown()
        {
            Size = new Size(D(260), D(40));
        }

        public int SelectedIndex
        {
            get { return selected; }
            set { selected = value; Invalidate(); }
        }

        public DropItem Selected { get { return selected >= 0 && selected < Items.Count ? Items[selected] : null; } }

        public object Value { get { DropItem d = Selected; return d == null ? null : d.Value; } }

        public void SelectValue(object v)
        {
            selected = -1;
            for (int i = 0; i < Items.Count; i++) if (Equals(Items[i].Value, v)) selected = i;
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!Enabled || Items.Count == 0) return;
            Focus();
            Open();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter || e.KeyCode == Keys.F4) { Open(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        private void Open()
        {
            if (menu != null) menu.Dispose();
            menu = ThemedMenu.Make();
            menu.MinimumSize = new Size(Width, 0);
            menu.MaximumSize = new Size(Math.Max(Width, D(420)), D(460));
            for (int i = 0; i < Items.Count; i++)
            {
                int index = i;
                DropItem d = Items[i];
                ToolStripMenuItem it = ThemedMenu.Item(menu, d.Sub == null ? d.Text : d.Text + "   " + d.Sub, d.Icon, delegate
                {
                    if (selected != index)
                    {
                        selected = index;
                        Invalidate();
                        EventHandler h = Changed;
                        if (h != null) h(this, EventArgs.Empty);
                    }
                });
                if (!d.Dot.IsEmpty)
                {
                    Color c = d.Dot;
                    it.ImageKey = null;
                    it.Paint += delegate(object s, PaintEventArgs pe)
                    {
                        Icons.Smooth(pe.Graphics);
                        float sz = 10 * Sc;
                        using (SolidBrush br = new SolidBrush(c)) pe.Graphics.FillEllipse(br, D(12), (it.Height - sz) / 2f, sz, sz);
                    };
                }
                if (i == selected) it.Font = Fonts.Strong(13.5f * Sc);
            }
            menu.Show(this, new Point(0, Height + D(4)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            RectangleF r = new RectangleF(Sc * 0.5f, Sc * 0.5f, Width - Sc - 1, Height - Sc - 1);
            Ui.FillRound(g, r, 10 * Sc, Hover && Enabled ? p.HoverFill : p.Surface2);
            Ui.StrokeRound(g, r, 10 * Sc, Focused ? p.Orange : p.Border, Focused ? 1.6f * Sc : Math.Max(1f, Sc));
            DropItem d = Selected;
            int x = D(12);
            if (d != null && !d.Dot.IsEmpty)
            {
                float sz = 10 * Sc;
                using (SolidBrush br = new SolidBrush(d.Dot)) g.FillEllipse(br, x, (Height - sz) / 2f, sz, sz);
                x += D(20);
            }
            else if (d != null && d.Icon != null)
            {
                Icons.Draw(g, d.Icon, new RectangleF(x - D(1), 0, D(20), Height), p.Muted, 19 * Sc, false);
                x += D(26);
            }
            Color tc = Enabled ? p.Text : p.Faint;
            if (d == null) Ui.Text(g, Placeholder, Fonts.Body(14f * Sc), new Rectangle(x, 0, Width - x - D(36), Height), p.Faint, Ui.Left);
            else
            {
                Font f = Fonts.Body(14f * Sc);
                int tw = Ui.Measure(d.Text, f).Width;
                Ui.Text(g, d.Text, f, new Rectangle(x, 0, Width - x - D(36), Height), tc, Ui.Left);
                if (d.Sub != null && x + tw + D(10) < Width - D(60))
                    Ui.Text(g, d.Sub, Fonts.Body(12.5f * Sc), new Rectangle(x + tw + D(10), 0, Width - x - tw - D(46), Height), p.Faint, Ui.Left);
            }
            Icons.Draw(g, "expand_more", new RectangleF(Width - D(32), 0, D(22), Height), p.Muted, 20 * Sc, false);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && menu != null) menu.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class CodeBox : Painted
    {
        public readonly RichTextBox Box;
        private bool highlighting;
        private readonly Timer hl;
        public event EventHandler Changed;
        public bool Highlight = true;

        public CodeBox(string text, bool readOnly)
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.IBeam;
            Box = new RichTextBox();
            Box.BorderStyle = BorderStyle.None;
            Box.Font = Fonts.Mono(13f * Sc);
            Box.ReadOnly = readOnly;
            Box.DetectUrls = false;
            Box.WordWrap = readOnly;
            Box.AcceptsTab = false;
            Box.ScrollBars = RichTextBoxScrollBars.None;
            Box.BackColor = Theme.P.Surface2;
            Box.ForeColor = Theme.P.Text;
            Box.Text = text ?? "";
            Box.ShortcutsEnabled = true;
            Box.VScroll += delegate { Invalidate(); };
            Box.Resize += delegate { Invalidate(); };
            Box.MouseWheel += delegate(object o, MouseEventArgs me) { ScrollY = ScrollY - me.Delta / 120 * 3 * Box.Font.Height; };
            Box.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if ((e.Control && e.KeyCode == Keys.V) || (e.Shift && e.KeyCode == Keys.Insert))
                {
                    e.SuppressKeyPress = true;
                    if (!Box.ReadOnly && Clipboard.ContainsText()) Box.SelectedText = Clipboard.GetText().Replace("\r\n", "\n").Replace("\t", " ");
                }
                else if (e.KeyCode == Keys.Insert && !e.Control) e.SuppressKeyPress = true;
                else if (e.Control && !e.Alt && LayoutKey(e.KeyCode)) e.SuppressKeyPress = true;
            };
            Box.GotFocus += delegate { Invalidate(); };
            Box.LostFocus += delegate { Invalidate(); };
            hl = new Timer();
            hl.Interval = 180;
            hl.Tick += delegate { hl.Stop(); Paint2(); };
            Box.TextChanged += delegate
            {
                if (highlighting) return;
                if (Highlight) { hl.Stop(); hl.Start(); }
                EventHandler h = Changed;
                if (h != null) h(this, EventArgs.Empty);
            };
            Controls.Add(Box);
            Box.HandleCreated += delegate { Box.BeginInvoke((Action)Paint2); };
        }

        public override string Text
        {
            get { return Box == null ? "" : Box.Text; }
            set
            {
                if (Box == null) return;
                highlighting = true;
                Box.Text = value ?? "";
                highlighting = false;
                Paint2();
            }
        }

        public static bool LayoutKey(Keys k)
        {
            if (k >= Keys.D0 && k <= Keys.D9) return true;
            return k >= Keys.A && k <= Keys.Z && k != Keys.A && k != Keys.C && k != Keys.X && k != Keys.Z && k != Keys.Y && k != Keys.S;
        }

        public void SetColors(Color back, Color fore)
        {
            Box.BackColor = back;
            Box.ForeColor = fore;
            Invalidate();
            Paint2();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (Box != null) Box.Bounds = new Rectangle(D(12), D(10), Math.Max(10, Width - D(30)), Math.Max(10, Height - D(16)));
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, ref POINT p);

        private int ScrollY
        {
            get
            {
                if (!Box.IsHandleCreated) return 0;
                POINT pt = new POINT();
                SendMessage(Box.Handle, 0x04DD, IntPtr.Zero, ref pt);
                return pt.Y;
            }
            set
            {
                if (!Box.IsHandleCreated) return;
                POINT pt = new POINT();
                pt.Y = Math.Max(0, value);
                SendMessage(Box.Handle, 0x04DE, IntPtr.Zero, ref pt);
                Invalidate();
            }
        }

        private int ContentHeight
        {
            get
            {
                if (!Box.IsHandleCreated || Box.TextLength == 0) return 0;
                Point last = Box.GetPositionFromCharIndex(Box.TextLength - 1);
                return last.Y + ScrollY + Box.Font.Height + D(4);
            }
        }

        private Rectangle Thumb
        {
            get
            {
                int content = ContentHeight, view = Box.ClientSize.Height;
                if (content <= view || view <= 0) return Rectangle.Empty;
                int track = Height - D(16);
                int th = Math.Max(D(28), (int)((long)track * view / content));
                int max = content - view;
                int y = D(8) + (int)((long)(track - th) * Math.Min(max, ScrollY) / Math.Max(1, max));
                return new Rectangle(Width - D(13), y, D(5), th);
            }
        }

        private bool dragging;
        private int dragStart, dragScroll;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Rectangle t = Thumb;
            if (!t.IsEmpty && e.X >= Width - D(18))
            {
                dragging = true;
                dragStart = e.Y;
                dragScroll = ScrollY;
                if (e.Y < t.Top || e.Y > t.Bottom)
                {
                    int max = ContentHeight - Box.ClientSize.Height;
                    dragScroll = (int)((long)(e.Y - t.Height / 2 - D(8)) * max / Math.Max(1, Height - D(16) - t.Height));
                    ScrollY = dragScroll;
                }
                Capture = true;
                return;
            }
            Box.Focus();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = e.X >= Width - D(18) ? Cursors.Default : Cursors.IBeam;
            if (!dragging) return;
            Rectangle t = Thumb;
            int track = Height - D(16) - t.Height;
            int max = ContentHeight - Box.ClientSize.Height;
            if (track > 0) ScrollY = dragScroll + (int)((long)(e.Y - dragStart) * max / track);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            Capture = false;
            base.OnMouseUp(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            ScrollY = ScrollY - e.Delta / 120 * 3 * Box.Font.Height;
            base.OnMouseWheel(e);
        }

        private static readonly Regex Var = new Regex(@"\{\{\s*[A-Za-z_][A-Za-z0-9_\-]*(\.code)?\s*\}\}", RegexOptions.Compiled);
        private static readonly Regex Comment = new Regex(@"(?m)^\s*!.*$", RegexOptions.Compiled);
        private static readonly Regex Neg = new Regex(@"(?m)^\s*(no|default)\b", RegexOptions.Compiled);
        private static readonly Regex Err = new Regex(@"(?m)^\s*%.*$", RegexOptions.Compiled);
        private static readonly Regex Head = new Regex(@"(?m)^(configure terminal|interface .*|end|write memory|\s*exit)$", RegexOptions.Compiled);

        public void Paint2()
        {
            if (!Box.IsHandleCreated || !Highlight) return;
            highlighting = true;
            int ss = Box.SelectionStart, sl = Box.SelectionLength;
            try
            {
                Native.SetRedraw(Box.Handle, false);
                Box.SelectAll();
                if (Box.SelectionAlignment != HorizontalAlignment.Left) Box.SelectionAlignment = HorizontalAlignment.Left;
                Box.SelectionColor = Box.ForeColor;
                Box.SelectionBackColor = Box.BackColor;
                string t = Box.Text;
                Palette p = Theme.P;
                foreach (Match m in Head.Matches(t)) Color(m.Index, m.Length, p.Teal);
                foreach (Match m in Neg.Matches(t)) Color(m.Index, m.Length, p.Danger);
                foreach (Match m in Var.Matches(t)) Color(m.Index, m.Length, p.Orange);
                foreach (Match m in Comment.Matches(t)) Color(m.Index, m.Length, p.Faint);
                foreach (Match m in Err.Matches(t)) Color(m.Index, m.Length, p.Danger);
            }
            finally
            {
                Box.Select(ss, sl);
                Native.SetRedraw(Box.Handle, true);
                Box.Invalidate();
                highlighting = false;
            }
        }

        private void Color(int start, int len, Color c)
        {
            Box.Select(start, len);
            Box.SelectionColor = c;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            RectangleF r = new RectangleF(Sc * 0.5f, Sc * 0.5f, Width - Sc - 1, Height - Sc - 1);
            Ui.FillRound(g, r, 12 * Sc, Box.BackColor);
            bool focus = Box.Focused && !Box.ReadOnly;
            Ui.StrokeRound(g, r, 12 * Sc, focus ? p.Orange : p.Border, focus ? 1.6f * Sc : Math.Max(1f, Sc));
            Rectangle t = Thumb;
            if (!t.IsEmpty) Ui.FillRound(g, t, t.Width / 2f, dragging ? p.Faint : p.Track);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) hl.Dispose();
            base.Dispose(disposing);
        }
    }

    internal class ScrollPanel : Pane
    {
        public readonly Pane Content;
        private int offset;
        private bool dragging;
        private int dragStart, dragOffset;
        private bool hoverBar;

        public ScrollPanel()
        {
            Content = new Pane();
            Content.BackColor = BackColor;
            Controls.Add(Content);
            Content.MouseWheel += delegate(object s, MouseEventArgs e) { Scroll(-e.Delta); };
        }

        public int Max { get { return Math.Max(0, Content.Height - Height); } }

        public void SetContentHeight(int h)
        {
            Content.Bounds = new Rectangle(0, -offset, Width - (h > Height ? D(10) : 0), h);
            Clamp();
            Invalidate();
        }

        private int D(float v) { return Ui.D(v); }

        public new void Scroll(int delta)
        {
            offset += delta / 2;
            Clamp();
        }

        public void ScrollTo(int y)
        {
            offset = y;
            Clamp();
        }

        private void Clamp()
        {
            offset = Math.Max(0, Math.Min(Max, offset));
            if (Content.Top != -offset) Content.Top = -offset;
            Invalidate();
        }

        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            if (Content != null) Content.BackColor = BackColor;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Scroll(-e.Delta);
            base.OnMouseWheel(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Content != null)
            {
                Content.Width = Width - (Content.Height > Height ? D(10) : 0);
                Clamp();
            }
        }

        private Rectangle Thumb
        {
            get
            {
                if (Max <= 0) return Rectangle.Empty;
                int track = Height - D(8);
                int th = Math.Max(D(30), (int)((long)track * Height / Content.Height));
                int y = D(4) + (int)((long)(track - th) * offset / Max);
                return new Rectangle(Width - D(8), y, D(5), th);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Rectangle t = Thumb;
            if (t.IsEmpty) return;
            Icons.Smooth(e.Graphics);
            Ui.FillRound(e.Graphics, t, t.Width / 2f, hoverBar || dragging ? Theme.P.Faint : Theme.P.Track);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Rectangle t = Thumb;
            if (!t.IsEmpty && e.X >= Width - D(12))
            {
                dragging = true;
                dragStart = e.Y;
                dragOffset = offset;
                if (e.Y < t.Top || e.Y > t.Bottom)
                {
                    offset = (int)((long)(e.Y - t.Height / 2) * Max / Math.Max(1, Height - t.Height));
                    dragOffset = offset;
                    Clamp();
                }
                Capture = true;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool hb = e.X >= Width - D(12);
            if (hb != hoverBar) { hoverBar = hb; Invalidate(); }
            if (dragging)
            {
                Rectangle t = Thumb;
                int track = Height - D(8) - t.Height;
                if (track > 0) offset = dragOffset + (int)((long)(e.Y - dragStart) * Max / track);
                Clamp();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            Capture = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hoverBar = false;
            Invalidate();
            base.OnMouseLeave(e);
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Switchsmith
{
    internal static class Install
    {
        private static string TestHome { get { string h = Environment.GetEnvironmentVariable("SWITCHSMITH_HOME"); return string.IsNullOrEmpty(h) ? null : h; } }
        private static string Local { get { return Program.Packaged ? Path.Combine(Program.Root, "local") : TestHome != null ? Path.Combine(TestHome, "local") : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); } }
        public static string LocalDir { get { return Path.Combine(Local, "Switchsmith"); } }
        public static string DefaultTarget { get { return Path.Combine(Path.Combine(Local, "Programs"), "Switchsmith"); } }
        private static string FlagPath { get { return Path.Combine(LocalDir, "install.json"); } }
        public static string IconPath { get { return Path.Combine(LocalDir, "Switchsmith.ico"); } }
        public static string DesktopPath { get { return Path.Combine(TestHome != null ? Path.Combine(TestHome, "desktop") : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Switchsmith.lnk"); } }
        public static string StartMenuPath { get { return Path.Combine(TestHome != null ? Path.Combine(TestHome, "startmenu") : Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Switchsmith.lnk"); } }

        public static bool HasDesktop { get { return File.Exists(DesktopPath); } }
        public static bool HasStartMenu { get { return File.Exists(StartMenuPath); } }

        public static bool NeedsWelcome
        {
            get { return !File.Exists(FlagPath) && !HasDesktop && !HasStartMenu; }
        }

        public static bool IsInstalledCopy
        {
            get { return string.Equals(Path.GetFullPath(Program.AppRoot).TrimEnd('\\'), Path.GetFullPath(DefaultTarget).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase); }
        }

        private static string UninstallKey { get { return @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Switchsmith" + (TestHome != null ? "-Test" : ""); } }

        public static void Register(string target, string script)
        {
            try
            {
                string sys = Environment.SystemDirectory;
                string ico = Path.Combine(Path.Combine(target, "assets"), "icon.ico");
                using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(UninstallKey))
                {
                    k.SetValue("DisplayName", "Switchsmith");
                    k.SetValue("DisplayVersion", Program.Version);
                    k.SetValue("DisplayIcon", File.Exists(ico) ? ico : IconPath);
                    k.SetValue("InstallLocation", target);
                    k.SetValue("UninstallString", "\"" + Path.Combine(sys, "conhost.exe") + "\" --headless \"" + Path.Combine(sys, @"WindowsPowerShell\v1.0\powershell.exe") +
                        "\" -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + script + "\" --uninstall");
                    k.SetValue("NoModify", 1, Microsoft.Win32.RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, Microsoft.Win32.RegistryValueKind.DWord);
                    k.SetValue("EstimatedSize", 2048, Microsoft.Win32.RegistryValueKind.DWord);
                }
                Log.Info("Registered in Apps");
            }
            catch (Exception ex) { Log.Warn("Register: " + ex.Message); }
        }

        public static string InstalledFolder
        {
            get
            {
                try
                {
                    using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(UninstallKey))
                    {
                        string loc = k == null ? null : k.GetValue("InstallLocation") as string;
                        if (!string.IsNullOrEmpty(loc) && Directory.Exists(loc)) return loc;
                    }
                }
                catch { }
                return Directory.Exists(DefaultTarget) ? DefaultTarget : null;
            }
        }

        public static bool RunningFromInstall
        {
            get
            {
                string f = InstalledFolder;
                return f != null && string.Equals(Path.GetFullPath(Program.AppRoot).TrimEnd('\\'), Path.GetFullPath(f).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
            }
        }

        public static string UninstallText()
        {
            string f = InstalledFolder;
            string t = f != null ? L.F("uninstallText", f) : L.T("uninstallTextNoCopy");
            if (!RunningFromInstall) t += "\n\n" + L.F("uninstallTextHere", Program.AppRoot);
            return t;
        }

        public static void Uninstall()
        {
            string folder = InstalledFolder;
            bool self = RunningFromInstall;
            try { Remove(DesktopPath); } catch (Exception ex) { Log.Warn(ex.Message); }
            try { Remove(StartMenuPath); } catch (Exception ex) { Log.Warn(ex.Message); }
            try { Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch (Exception ex) { Log.Warn(ex.Message); }
            try { Directory.Delete(LocalDir, true); } catch (Exception ex) { Log.Warn("Local folder: " + ex.Message); }
            List<string> targets = new List<string>();
            if (Directory.Exists(LocalDir)) targets.Add(LocalDir);
            if (folder != null && !self)
            {
                try { Directory.Delete(folder, true); Log.Info("Removed " + folder); }
                catch (Exception ex) { Log.Warn("Installed folder: " + ex.Message); targets.Add(folder); }
            }
            if (folder != null && self) targets.Add(folder);
            if (targets.Count == 0) return;
            string list = "";
            foreach (string t in targets) list += (list.Length > 0 ? "," : "") + "'" + t.Replace("'", "''") + "'";
            string sys = Environment.SystemDirectory;
            string cmd = "$p = " + Process.GetCurrentProcess().Id + "; try { Wait-Process -Id $p -Timeout 60 } catch { }; Start-Sleep -Milliseconds 500; " +
                         "foreach ($f in @(" + list + ")) { for ($i = 0; $i -lt 10 -and (Test-Path -LiteralPath $f); $i++) { Remove-Item -LiteralPath $f -Recurse -Force -ErrorAction SilentlyContinue; Start-Sleep -Milliseconds 500 } }";
            ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(sys, "conhost.exe"),
                "--headless \"" + Path.Combine(sys, @"WindowsPowerShell\v1.0\powershell.exe") + "\" -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command \"" + cmd.Replace("\"", "\\\"") + "\"");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WorkingDirectory = Path.GetTempPath();
            Process.Start(psi);
        }

        public static void MarkAsked()
        {
            try
            {
                Directory.CreateDirectory(LocalDir);
                JObj o = new JObj();
                o["asked"] = true;
                o["script"] = Program.Script ?? "";
                o["time"] = DateTime.Now.ToString("o");
                File.WriteAllText(FlagPath, Json.Write(o));
            }
            catch (Exception ex) { Log.Warn("Install flag: " + ex.Message); }
        }

        public static void Refresh()
        {
            try
            {
                if (HasDesktop) Create(DesktopPath, Program.Script, Program.AppRoot);
                if (HasStartMenu) Create(StartMenuPath, Program.Script, Program.AppRoot);
            }
            catch (Exception ex) { Log.Warn("Shortcut refresh: " + ex.Message); }
        }

        public static void Set(bool desktop, bool startMenu)
        {
            Set(desktop, startMenu, Program.Script, Program.AppRoot);
        }

        public static void Set(bool desktop, bool startMenu, string script, string root)
        {
            if (desktop) Create(DesktopPath, script, root); else Remove(DesktopPath);
            if (Program.Packaged) return;
            if (startMenu) Create(StartMenuPath, script, root); else Remove(StartMenuPath);
        }

        public static string CopyTo(string target)
        {
            string src = Program.AppRoot;
            Directory.CreateDirectory(target);
            Directory.CreateDirectory(Path.Combine(target, "app"));
            File.Copy(Path.Combine(src, "Switchsmith.cmd"), Path.Combine(target, "Switchsmith.cmd"), true);
            File.Copy(Program.Script, Path.Combine(Path.Combine(target, "app"), "Switchsmith.ps1"), true);
            CopyDir(Path.Combine(src, "assets"), Path.Combine(target, "assets"), true);
            string dataSrc = Path.Combine(Program.Root, "data");
            string dataDst = Path.Combine(target, "data");
            if (Directory.Exists(dataSrc) && !Directory.Exists(dataDst)) CopyDir(dataSrc, dataDst, false);
            Log.Info("Installed to " + target);
            return Path.Combine(Path.Combine(target, "app"), "Switchsmith.ps1");
        }

        private static void CopyDir(string from, string to, bool overwrite)
        {
            if (!Directory.Exists(from)) return;
            Directory.CreateDirectory(to);
            foreach (string f in Directory.GetFiles(from))
            {
                string name = Path.GetFileName(f);
                if (name.EndsWith(".tmp")) continue;
                File.Copy(f, Path.Combine(to, name), overwrite);
            }
            foreach (string d in Directory.GetDirectories(from)) CopyDir(d, Path.Combine(to, Path.GetFileName(d)), overwrite);
        }

        public static void Launch(string script)
        {
            string sys = Environment.SystemDirectory;
            ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(sys, "conhost.exe"),
                "--headless \"" + Path.Combine(sys, @"WindowsPowerShell\v1.0\powershell.exe") + "\" -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + script + "\" --wait");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WorkingDirectory = Path.GetDirectoryName(Path.GetDirectoryName(script));
            Process.Start(psi);
            Log.Info("Started installed copy: " + script);
        }

        private static void Remove(string lnk)
        {
            if (!File.Exists(lnk)) return;
            File.Delete(lnk);
            Log.Info("Shortcut removed: " + lnk);
        }

        private static void Create(string lnk, string script, string root)
        {
            Directory.CreateDirectory(LocalDir);
            Directory.CreateDirectory(Path.GetDirectoryName(lnk));
            WriteIcon(IconPath);
            string sys = Environment.SystemDirectory;
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t);
            try
            {
                object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                Type st = sc.GetType();
                if (Program.Packaged)
                {
                    st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe") });
                    st.InvokeMember("Arguments", BindingFlags.SetProperty, null, sc, new object[] { "shell:AppsFolder\\" + Program.PackageFamily + "!Switchsmith" });
                    st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Program.DataDir });
                }
                else
                {
                    st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { Path.Combine(sys, "conhost.exe") });
                    st.InvokeMember("Arguments", BindingFlags.SetProperty, null, sc, new object[] {
                        "--headless \"" + Path.Combine(sys, @"WindowsPowerShell\v1.0\powershell.exe") + "\" -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + script + "\"" });
                    st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { root });
                }
                st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "Switchsmith" });
                st.InvokeMember("WindowStyle", BindingFlags.SetProperty, null, sc, new object[] { Program.Packaged ? 1 : 7 });
                st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { IconPath + ",0" });
                st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
                Marshal.FinalReleaseComObject(sc);
            }
            finally { Marshal.FinalReleaseComObject(shell); }
            Log.Info("Shortcut created: " + lnk);
        }

        public static void WriteStoreImages(string dir)
        {
            Directory.CreateDirectory(dir);
            Tile(dir, "StoreLogo.png", 50, 50, 1f);
            Tile(dir, "Square44x44Logo.png", 44, 44, 1f);
            foreach (int s in new[] { 16, 20, 24, 30, 32, 36, 40, 48, 60, 64, 72, 80, 96, 256 })
            {
                Tile(dir, "Square44x44Logo.targetsize-" + s + ".png", s, s, 1f);
                Tile(dir, "Square44x44Logo.targetsize-" + s + "_altform-unplated.png", s, s, 1f);
                Tile(dir, "Square44x44Logo.targetsize-" + s + "_altform-lightunplated.png", s, s, 1f);
            }
            Tile(dir, "SmallTile.png", 71, 71, 0.8f);
            Tile(dir, "Square150x150Logo.png", 150, 150, 0.66f);
            Tile(dir, "Wide310x150Logo.png", 310, 150, 0.66f);
            Tile(dir, "LargeTile.png", 310, 310, 0.66f);
            Tile(dir, "SplashScreen.png", 620, 300, 0.5f);
            using (Bitmap b = Icons.App(300)) b.Save(Path.Combine(dir, "store-logo-300.png"), ImageFormat.Png);
        }

        private static void Tile(string dir, string name, int w, int h, float part)
        {
            int s = (int)Math.Round(Math.Min(w, h) * part);
            using (Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(b))
            using (Bitmap icon = Icons.App(s))
            {
                g.Clear(Color.Transparent);
                Icons.Smooth(g);
                g.DrawImage(icon, (w - s) / 2, (h - s) / 2, s, s);
                b.Save(Path.Combine(dir, name), ImageFormat.Png);
            }
        }

        public static void WriteIcon(string path)
        {
            int[] sizes = { 16, 24, 32, 48, 64, 256 };
            List<byte[]> images = new List<byte[]>();
            foreach (int s in sizes)
            {
                using (Bitmap b = Icons.App(s))
                using (MemoryStream ms = new MemoryStream())
                {
                    b.Save(ms, ImageFormat.Png);
                    images.Add(ms.ToArray());
                }
            }
            using (FileStream fs = File.Create(path))
            using (BinaryWriter w = new BinaryWriter(fs))
            {
                w.Write((short)0);
                w.Write((short)1);
                w.Write((short)sizes.Length);
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                    w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                    w.Write((byte)0);
                    w.Write((byte)0);
                    w.Write((short)1);
                    w.Write((short)32);
                    w.Write(images[i].Length);
                    w.Write(offset);
                    offset += images[i].Length;
                }
                foreach (byte[] img in images) w.Write(img);
            }
        }

        public static void WriteAssets(string dir)
        {
            Directory.CreateDirectory(dir);
            using (Bitmap b = Icons.App(256)) b.Save(Path.Combine(dir, "logo.png"), ImageFormat.Png);
            using (Bitmap b = new Bitmap(128, 128, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.Clear(Color.Transparent);
                    Icons.Nova(g, new RectangleF(0, 0, 128, 128));
                }
                b.Save(Path.Combine(dir, "nova.png"), ImageFormat.Png);
            }
            WriteIcon(Path.Combine(dir, "icon.ico"));
        }
    }

    internal sealed class WelcomeForm : DialogForm
    {
        private readonly Check desktop, startMenu;
        private readonly OptionRow installRow, hereRow;
        private readonly Label pathLabel;
        private readonly Btn changeBtn;
        private string target = Install.DefaultTarget;
        public string InstalledScript;

        public WelcomeForm() : base(L.T("welcomeInstallTitle"), null, 560, 560)
        {
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            Icon = Icons.MakeIcon(Math.Max(32, Ui.D(32)));
            Palette p = Theme.P;
            int L0 = Ui.D(24), W = Ui.D(512);
            ImageBox logo = new ImageBox(Icons.App(Ui.D(56)));
            logo.Location = new Point(L0, Ui.D(20));
            Body.Controls.Add(logo);
            Label name = Ui.Label("Switchsmith", Fonts.Head(21f * Ui.Sc), p.Text);
            name.Location = new Point(Ui.D(96), Ui.D(18));
            Body.Controls.Add(name);
            AddLabel(Body, L.T("about"), Ui.D(98), Ui.D(52), Ui.D(430), false);

            int y = Ui.D(100);
            bool already = Install.IsInstalledCopy;
            installRow = new OptionRow(L.T("installHereTitle"), L.T("installHereText"), true);
            installRow.Bounds = new Rectangle(L0, y, W, Ui.D(104));
            installRow.Click += delegate { Pick(true); };
            Body.Controls.Add(installRow);
            pathLabel = Ui.Label(target, Fonts.Mono(12f * Ui.Sc), p.Muted);
            pathLabel.AutoSize = false;
            pathLabel.AutoEllipsis = true;
            pathLabel.BackColor = Color.Transparent;
            pathLabel.Bounds = new Rectangle(Ui.D(48), Ui.D(68), W - Ui.D(160), Ui.D(22));
            installRow.Controls.Add(pathLabel);
            changeBtn = new Btn(L.T("change"), "folder_open", BtnKind.Ghost, delegate { ChangeTarget(); }).Small();
            changeBtn.Location = new Point(W - changeBtn.Width - Ui.D(12), Ui.D(62));
            installRow.Controls.Add(changeBtn);
            y = installRow.Bottom + Ui.D(10);
            hereRow = new OptionRow(L.T("runHereTitle"), L.T("runHereText"), false);
            hereRow.Bounds = new Rectangle(L0, y, W, Ui.D(70));
            hereRow.Click += delegate { Pick(false); };
            Body.Controls.Add(hereRow);
            y = hereRow.Bottom + Ui.D(20);
            if (already)
            {
                installRow.Visible = hereRow.Visible = false;
                y = Ui.D(100);
            }

            desktop = new Check(L.T("shortcutDesktop"), true);
            desktop.Location = new Point(L0, y);
            Body.Controls.Add(desktop);
            startMenu = new Check(L.T("shortcutStart"), true);
            startMenu.Location = new Point(L0, y + Ui.D(32));
            Body.Controls.Add(startMenu);
            if (already) Height = Height - Ui.D(194);
            Pick(!already);

            AddButton(L.T("notNow"), null, BtnKind.Ghost, delegate { Install.MarkAsked(); DialogResult = DialogResult.Cancel; Close(); });
            AddButton(L.T("continue"), "check", BtnKind.Primary, delegate { Confirm(); });
        }

        private bool install;

        private void Pick(bool inst)
        {
            install = inst;
            installRow.Selected = inst;
            hereRow.Selected = !inst;
            installRow.Invalidate();
            hereRow.Invalidate();
            changeBtn.Enabled = inst;
        }

        private void ChangeTarget()
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.Description = L.T("pickInstallFolder");
                d.SelectedPath = Path.GetDirectoryName(target);
                if (d.ShowDialog(this) != DialogResult.OK) return;
                target = Path.GetFileName(d.SelectedPath).Equals("Switchsmith", StringComparison.OrdinalIgnoreCase) ? d.SelectedPath : Path.Combine(d.SelectedPath, "Switchsmith");
                pathLabel.Text = target;
                Pick(true);
            }
        }

        private void Confirm()
        {
            try
            {
                if (install && installRow.Visible)
                {
                    string script = Install.CopyTo(target);
                    Install.Set(desktop.Checked, startMenu.Checked, script, target);
                    Install.MarkAsked();
                    InstalledScript = script;
                    Install.Register(target, script);
                }
                else
                {
                    Install.Set(desktop.Checked, startMenu.Checked);
                    Install.MarkAsked();
                }
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                Log.Error("Install: " + ex.Message);
                Dialogs.Problem(this, L.T("installFailed"), ex.Message);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (DialogResult != DialogResult.OK) Install.MarkAsked();
            base.OnFormClosed(e);
        }
    }

    internal sealed class OptionRow : Painted
    {
        private readonly string title, text;
        public bool Selected;

        public OptionRow(string title, string text, bool selected)
        {
            this.title = title;
            this.text = text;
            Selected = selected;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Ui.FillRound(g, r, 12 * Sc, Selected ? p.OrangeSoft : (Hover ? p.HoverFill : p.Surface2));
            Ui.StrokeRound(g, r, 12 * Sc, Selected ? p.Orange : p.Border, Selected ? 1.6f * Sc : Math.Max(1f, Sc));
            Icons.Draw(g, Selected ? "radio_button_checked" : "radio_button_unchecked", new RectangleF(D(14), D(14), D(22), D(22)), Selected ? p.Orange : p.Faint, 20 * Sc, false);
            Ui.Text(g, title, Fonts.Strong(14f * Sc), new Rectangle(D(48), D(13), Width - D(60), D(24)), p.Text, Ui.Left);
            Ui.Text(g, text, Fonts.Body(12.5f * Sc), new Rectangle(D(48), D(37), Width - D(60), D(22)), p.Muted, Ui.Left);
        }
    }
}
'@,
@'
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Switchsmith
{
    internal sealed class JObj : Dictionary<string, object>
    {
        public JObj() : base(StringComparer.Ordinal) { }

        public string Str(string key, string fallback)
        {
            object v;
            if (TryGetValue(key, out v) && v != null) return Convert.ToString(v, CultureInfo.InvariantCulture);
            return fallback;
        }

        public string Str(string key) { return Str(key, ""); }

        public int Int(string key, int fallback)
        {
            object v;
            if (TryGetValue(key, out v) && v is double) return (int)(double)v;
            int r;
            if (v is string && int.TryParse((string)v, out r)) return r;
            return fallback;
        }

        public bool Bool(string key, bool fallback)
        {
            object v;
            if (TryGetValue(key, out v) && v is bool) return (bool)v;
            return fallback;
        }

        public DateTime Date(string key)
        {
            DateTime d;
            if (DateTime.TryParse(Str(key), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out d)) return d;
            return DateTime.MinValue;
        }

        public List<object> Arr(string key)
        {
            object v;
            if (TryGetValue(key, out v) && v is List<object>) return (List<object>)v;
            return new List<object>();
        }

        public JObj Obj(string key)
        {
            object v;
            if (TryGetValue(key, out v) && v is JObj) return (JObj)v;
            return new JObj();
        }

        public IEnumerable<JObj> Objs(string key)
        {
            foreach (object o in Arr(key)) if (o is JObj) yield return (JObj)o;
        }

        public List<string> Strs(string key)
        {
            List<string> r = new List<string>();
            foreach (object o in Arr(key)) if (o != null) r.Add(Convert.ToString(o, CultureInfo.InvariantCulture));
            return r;
        }
    }

    internal static class Json
    {
        public static object Parse(string s)
        {
            int i = 0;
            object v = Value(s, ref i);
            return v;
        }

        public static JObj ParseObj(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return new JObj();
            object v = Parse(s);
            return v as JObj ?? new JObj();
        }

        private static void Ws(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        private static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            if (i >= s.Length) throw new FormatException("Unexpected end");
            char c = s[i];
            if (c == '{')
            {
                JObj o = new JObj();
                i++;
                Ws(s, ref i);
                if (i < s.Length && s[i] == '}') { i++; return o; }
                while (true)
                {
                    Ws(s, ref i);
                    string key = Str(s, ref i);
                    Ws(s, ref i);
                    if (i >= s.Length || s[i] != ':') throw new FormatException("Expected : at " + i);
                    i++;
                    o[key] = Value(s, ref i);
                    Ws(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == '}') { i++; return o; }
                    throw new FormatException("Expected , or } at " + i);
                }
            }
            if (c == '[')
            {
                List<object> a = new List<object>();
                i++;
                Ws(s, ref i);
                if (i < s.Length && s[i] == ']') { i++; return a; }
                while (true)
                {
                    a.Add(Value(s, ref i));
                    Ws(s, ref i);
                    if (i < s.Length && s[i] == ',') { i++; continue; }
                    if (i < s.Length && s[i] == ']') { i++; return a; }
                    throw new FormatException("Expected , or ] at " + i);
                }
            }
            if (c == '"') return Str(s, ref i);
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (i == start) throw new FormatException("Unexpected character at " + i);
            return double.Parse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        private static string Str(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException("Expected string at " + i);
            i++;
            StringBuilder sb = new StringBuilder();
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
            throw new FormatException("Unterminated string");
        }

        public static string Write(object v)
        {
            StringBuilder sb = new StringBuilder();
            Write(sb, v, 0);
            return sb.ToString();
        }

        private static void Indent(StringBuilder sb, int n)
        {
            sb.Append('\n');
            sb.Append(' ', n * 2);
        }

        private static void Write(StringBuilder sb, object v, int depth)
        {
            if (v == null) { sb.Append("null"); return; }
            if (v is string) { Quote(sb, (string)v); return; }
            if (v is bool) { sb.Append((bool)v ? "true" : "false"); return; }
            if (v is DateTime) { Quote(sb, ((DateTime)v).ToString("o", CultureInfo.InvariantCulture)); return; }
            if (v is int || v is long || v is double || v is float)
            {
                sb.Append(Convert.ToString(v, CultureInfo.InvariantCulture));
                return;
            }
            IDictionary d = v as IDictionary;
            if (d != null)
            {
                if (d.Count == 0) { sb.Append("{}"); return; }
                sb.Append('{');
                bool first = true;
                foreach (DictionaryEntry e in d)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    Indent(sb, depth + 1);
                    Quote(sb, Convert.ToString(e.Key, CultureInfo.InvariantCulture));
                    sb.Append(": ");
                    Write(sb, e.Value, depth + 1);
                }
                Indent(sb, depth);
                sb.Append('}');
                return;
            }
            IEnumerable list = v as IEnumerable;
            if (list != null)
            {
                bool any = false;
                bool simple = true;
                foreach (object o in list)
                {
                    any = true;
                    if (o is IDictionary || (o is IEnumerable && !(o is string))) simple = false;
                }
                if (!any) { sb.Append("[]"); return; }
                sb.Append('[');
                bool first = true;
                foreach (object o in list)
                {
                    if (!first) sb.Append(simple ? ", " : ",");
                    first = false;
                    if (!simple) Indent(sb, depth + 1);
                    Write(sb, o, depth + 1);
                }
                if (!simple) Indent(sb, depth);
                sb.Append(']');
                return;
            }
            Quote(sb, v.ToString());
        }

        private static void Quote(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Switchsmith
{
    internal static class L
    {
        public static string Lang = "en";

        private static readonly Dictionary<string, string[]> texts = new Dictionary<string, string[]>
        {
            { "tabSwitches", new[] { "Switches", "Switchs" } },
            { "tabTemplates", new[] { "Templates", "Modèles" } },
            { "tabDeploy", new[] { "Deploy", "Déployer" } },
            { "tabHistory", new[] { "History", "Historique" } },
            { "tabSettings", new[] { "Settings", "Paramètres" } },
            { "tabAbout", new[] { "About", "À propos" } },
            { "tabConnection", new[] { "Connection", "Connexion" } },
            { "tabPorts", new[] { "Ports", "Ports" } },

            { "ok", new[] { "OK", "OK" } },
            { "cancel", new[] { "Cancel", "Annuler" } },
            { "save", new[] { "Save", "Enregistrer" } },
            { "saved", new[] { "Saved", "Enregistré" } },
            { "add", new[] { "Add", "Ajouter" } },
            { "edit", new[] { "Edit", "Modifier" } },
            { "delete", new[] { "Delete", "Supprimer" } },
            { "duplicate", new[] { "Duplicate", "Dupliquer" } },
            { "copy", new[] { "Copy", "Copier" } },
            { "paste", new[] { "Paste", "Coller" } },
            { "copied", new[] { "Copied to the clipboard", "Copié dans le presse-papiers" } },
            { "selectAll", new[] { "Select all", "Tout sélectionner" } },
            { "copyAll", new[] { "Copy everything", "Tout copier" } },
            { "clearScreen", new[] { "Clear the screen", "Effacer l'écran" } },
            { "copyOf", new[] { "{0} copy", "{0} copie" } },
            { "later", new[] { "Not now", "Plus tard" } },
            { "replace", new[] { "Replace", "Remplacer" } },
            { "keepMine", new[] { "Keep my list", "Garder ma liste" } },
            { "discard", new[] { "Discard changes", "Abandonner" } },
            { "keepEditing", new[] { "Keep editing", "Continuer" } },
            { "stop", new[] { "Stop", "Arrêter" } },
            { "stopping", new[] { "Stopping", "Arrêt en cours" } },
            { "stopped", new[] { "Stopped by you", "Arrêté par toi" } },
            { "all", new[] { "All", "Tous" } },
            { "none", new[] { "None", "Aucun" } },
            { "trust", new[] { "Trust and connect", "Faire confiance" } },
            { "quit", new[] { "Close Switchsmith", "Fermer Switchsmith" } },
            { "quitTitle", new[] { "Close Switchsmith?", "Fermer Switchsmith ?" } },
            { "quitText", new[] { "{0} connection(s) are still open. They will be closed.", "{0} connexion(s) encore ouverte(s). Elles seront fermées." } },
            { "oops", new[] { "Something went wrong", "Un problème est survenu" } },
            { "today", new[] { "Today", "Aujourd'hui" } },
            { "yesterday", new[] { "Yesterday", "Hier" } },
            { "noMatch", new[] { "Nothing matches", "Aucun résultat" } },

            { "searchSwitches", new[] { "Search", "Rechercher" } },
            { "addSwitch", new[] { "Add a connection", "Ajouter une connexion" } },
            { "addSwitchShort", new[] { "Add", "Ajouter" } },
            { "editSwitch", new[] { "Edit {0}", "Modifier {0}" } },
            { "editSwitchShort", new[] { "Edit this switch", "Modifier ce switch" } },
            { "noSwitchesTitle", new[] { "No switches yet", "Aucun switch" } },
            { "noSwitchesText", new[] { "Add your first switch to get started.", "Ajoute ton premier switch pour commencer." } },
            { "noGroup", new[] { "Other", "Autres" } },
            { "welcomeTitle", new[] { "Welcome to Switchsmith", "Bienvenue dans Switchsmith" } },
            { "pickTitle", new[] { "Pick a connection", "Choisis une connexion" } },
            { "pickText", new[] { "Select one in the list to connect or see its details.", "Sélectionnes-en une dans la liste pour t'y connecter ou voir ses détails." } },
            { "welcomeText", new[] { "Add a switch or a remote computer, then connect to it.", "Ajoute un switch ou un ordinateur distant, puis connecte-toi." } },
            { "connect", new[] { "Connect", "Connexion" } },
            { "openTerminal", new[] { "Open terminal", "Ouvrir le terminal" } },
            { "disconnect", new[] { "Disconnect", "Déconnecter" } },
            { "reconnect", new[] { "Reconnect", "Reconnecter" } },
            { "overview", new[] { "Overview", "Vue d'ensemble" } },
            { "neverConnected", new[] { "Never connected", "Jamais connecté" } },
            { "lastConnected", new[] { "Last connected {0}", "Dernière connexion le {0}" } },
            { "legacyChip", new[] { "Legacy SSH", "SSH ancien" } },
            { "portsTitle", new[] { "Ports", "Ports" } },
            { "portsNone", new[] { "No ports registered yet", "Aucun port enregistré" } },
            { "portsSummary", new[] { "{0} ports   {1}", "{0} ports   {1}" } },
            { "portsShort", new[] { "{0} ports", "{0} ports" } },
            { "statusAt", new[] { "Status read at {0}", "État lu à {0}" } },
            { "detectPorts", new[] { "Detect ports", "Détecter les ports" } },
            { "refreshStatus", new[] { "Refresh status", "Actualiser l'état" } },
            { "editPorts", new[] { "Edit ports", "Modifier les ports" } },
            { "deploySelected", new[] { "Deploy", "Déployer" } },
            { "deployCount", new[] { "Deploy on {0} ports", "Déployer sur {0} ports" } },
            { "plateHint", new[] { "Click ports to select them, then deploy a template on them.", "Clique sur des ports pour les sélectionner, puis déploie un modèle." } },
            { "noPortsTitle", new[] { "No ports yet", "Aucun port" } },
            { "noPortsText", new[] { "Switchsmith can read them from the switch, or you can type them yourself.", "Switchsmith peut les lire sur le switch, ou tu peux les saisir toi-même." } },
            { "addManually", new[] { "Add them myself", "Les saisir moi-même" } },
            { "deployHere", new[] { "Deploy here", "Déployer ici" } },
            { "sendBreak", new[] { "Send break", "Envoyer un break" } },
            { "openSessionLogs", new[] { "Open session logs", "Ouvrir les journaux de session" } },
            { "moveTo", new[] { "Move to a folder", "Déplacer vers un dossier" } },
            { "moveWord", new[] { "Move", "Déplacer" } },
            { "moveOneTitle", new[] { "Move {0}", "Déplacer {0}" } },
            { "moveManyTitle", new[] { "Move {0} connections", "Déplacer {0} connexions" } },
            { "movedOne", new[] { "{0} moved: {1}", "{0} déplacé : {1}" } },
            { "movedMany", new[] { "{0} moved: {1}", "{0} déplacés : {1}" } },
            { "pickedSwitches", new[] { "{0} switches selected", "{0} switchs sélectionnés" } },
            { "pickedConnections", new[] { "{0} connections selected", "{0} connexions sélectionnées" } },
            { "markedCount", new[] { "Selected: {0}", "Sélection : {0}" } },
            { "exportPicked", new[] { "Export the selection", "Exporter la sélection" } },
            { "deleteManyTitle", new[] { "Delete these {0} connections?", "Supprimer ces {0} connexions ?" } },
            { "deleteManyText", new[] { "They will be removed from Switchsmith with their saved ports, and disconnected if they are open. Nothing changes on the switches or computers themselves.", "Elles seront retirées de Switchsmith avec leurs ports enregistrés, et déconnectées si elles sont ouvertes. Rien ne change sur les switchs ou les ordinateurs." } },
            { "deletedMany", new[] { "{0} connections deleted", "{0} connexions supprimées" } },
            { "closeAll", new[] { "Close all", "Tout fermer" } },
            { "closeAllTip", new[] { "Close all the connections", "Fermer toutes les connexions" } },
            { "closeWord", new[] { "Close", "Fermer" } },
            { "closeOthers", new[] { "Close the others", "Fermer les autres" } },
            { "closeAllTitle", new[] { "Close all the connections?", "Fermer toutes les connexions ?" } },
            { "closeOthersTitle", new[] { "Close the other connections?", "Fermer les autres connexions ?" } },
            { "closeOneText", new[] { "1 connection is still open. It will be disconnected.", "1 connexion est encore ouverte. Elle sera déconnectée." } },
            { "closeManyText", new[] { "{0} connections are still open. They will be disconnected.", "{0} connexions sont encore ouvertes. Elles seront déconnectées." } },
            { "closeKept", new[] { "A switch is still being configured, its connection stays open", "Un switch est en cours de configuration, sa connexion reste ouverte" } },
            { "visualFailed", new[] { "Visual view not available here, console opened instead", "Vue visuelle indisponible ici, console ouverte à la place" } },
            { "comBusy", new[] { "{0} is already used by another program.", "{0} est déjà utilisé par un autre programme." } },
            { "comMissing", new[] { "{0} was not found. Check that the cable is plugged in.", "{0} est introuvable. Vérifie que le câble est branché." } },
            { "failLogin", new[] { "The username or password was refused.", "Le nom d'utilisateur ou le mot de passe a été refusé." } },
            { "failName", new[] { "This name was not found on the network. Check the address.", "Ce nom est introuvable sur le réseau. Vérifie l'adresse." } },
            { "failTimeout", new[] { "No answer from this address. Check that it is right and that the switch is reachable.", "Aucune réponse à cette adresse. Vérifie qu'elle est correcte et que le switch est joignable." } },
            { "failRefused", new[] { "The switch refused the connection. SSH may be turned off, or on another port.", "Le switch a refusé la connexion. SSH est peut-être désactivé, ou sur un autre port." } },
            { "failRefusedPort", new[] { "The connection was refused. Telnet may be turned off, or on another port.", "La connexion a été refusée. Telnet est peut-être désactivé, ou sur un autre port." } },
            { "failRoute", new[] { "This address cannot be reached from this PC.", "Cette adresse n'est pas joignable depuis ce PC." } },
            { "failKey", new[] { "The key of the switch was not accepted.", "La clé du switch n'a pas été acceptée." } },
            { "failAlgorithms", new[] { "The switch and this PC share no encryption method. Try Automatic in the advanced options.", "Le switch et ce PC n'ont aucune méthode de chiffrement commune. Essaie Automatique dans les options avancées." } },
            { "failLost", new[] { "The connection was lost.", "La connexion a été perdue." } },
            { "failOther", new[] { "The connection failed. The console shows the details.", "La connexion a échoué. La console donne les détails." } },
            { "saveFailed", new[] { "Could not save your changes. Check the free space on the disk.", "Impossible d'enregistrer. Vérifie l'espace libre sur le disque." } },
            { "restoredCopy", new[] { "A damaged file was replaced with its previous copy", "Un fichier abîmé a été remplacé par sa copie précédente" } },
            { "closeSession", new[] { "Close this session", "Fermer la session" } },
            { "busyWait", new[] { "Switchsmith is still typing on this switch. Wait or stop it first.", "Switchsmith écrit encore sur ce switch. Attends ou arrête-le." } },
            { "stateConnected", new[] { "Connected", "Connecté" } },
            { "stateConnecting", new[] { "Connecting", "Connexion" } },
            { "stateClosed", new[] { "Disconnected", "Déconnecté" } },
            { "modeUser", new[] { "User mode", "Mode utilisateur" } },
            { "modeEnable", new[] { "Privileged mode", "Mode privilégié" } },
            { "modeConfig", new[] { "Configuration mode", "Mode configuration" } },
            { "typing", new[] { "Switchsmith is typing.", "Switchsmith écrit." } },
            { "switchAdded", new[] { "{0} added", "{0} ajouté" } },
            { "switchDeleted", new[] { "{0} deleted", "{0} supprimé" } },
            { "deleteSwitch", new[] { "Delete this switch?", "Supprimer ce switch ?" } },
            { "deleteSwitchText", new[] { "{0} and its saved ports will be removed from Switchsmith. Nothing changes on the switch itself.", "{0} et ses ports enregistrés seront retirés de Switchsmith. Rien ne change sur le switch." } },

            { "hostKeyTitle", new[] { "New switch key", "Nouvelle clé de switch" } },
            { "hostKeyText", new[] { "This is the first SSH connection to {0}. Check that its key fingerprint is the one you expect:\n\n{1}\n\nSwitchsmith will remember it for next time.", "C'est la première connexion SSH à {0}. Vérifie que l'empreinte de sa clé est bien celle attendue :\n\n{1}\n\nSwitchsmith la retiendra pour la suite." } },
            { "keyChangedTitle", new[] { "The switch key changed", "La clé du switch a changé" } },
            { "keyChangedText", new[] { "{0} answered with a different SSH key than last time. This is normal after a switch replacement or a new key, but it can also be a sign of an attack. Forget the old key and connect again?", "{0} a répondu avec une clé SSH différente de la dernière fois. C'est normal après un remplacement ou une nouvelle clé, mais cela peut aussi signaler une attaque. Oublier l'ancienne clé et se reconnecter ?" } },
            { "forgetKey", new[] { "Forget old key", "Oublier l'ancienne clé" } },
            { "passwordRejected", new[] { "The saved password was refused. Type it in the terminal or edit the switch.", "Le mot de passe enregistré a été refusé. Tape-le dans le terminal ou modifie le switch." } },
            { "connectingTo", new[] { "Switchsmith: connecting to {0} ({1})", "Switchsmith : connexion à {0} ({1})" } },
            { "connectFailed", new[] { "Switchsmith: could not connect. {0}", "Switchsmith : connexion impossible. {0}" } },
            { "connectionClosed", new[] { "Switchsmith: connection closed.", "Switchsmith : connexion fermée." } },
            { "connectionClosedWhy", new[] { "Switchsmith: connection closed ({0}).", "Switchsmith : connexion fermée ({0})." } },
            { "noSsh", new[] { "The Windows SSH client was not found. Add it in Settings, Apps, Optional features, OpenSSH Client.", "Le client SSH de Windows est introuvable. Ajoute-le dans Paramètres, Applications, Fonctionnalités facultatives, Client OpenSSH." } },
            { "noAddress", new[] { "This switch has no address.", "Ce switch n'a pas d'adresse." } },
            { "notConnected", new[] { "The connection to the switch was lost.", "La connexion au switch a été perdue." } },
            { "noPrompt", new[] { "The switch did not show its prompt in time.", "Le switch n'a pas affiché son invite à temps." } },
            { "needEnable", new[] { "This switch needs an enable secret. Add it in the switch settings.", "Ce switch demande un mot de passe enable. Ajoute-le dans les réglages du switch." } },
            { "enableRejected", new[] { "The enable secret was refused.", "Le mot de passe enable a été refusé." } },
            { "timeoutOn", new[] { "No answer from the switch after: {0}", "Pas de réponse du switch après : {0}" } },
            { "noConfigMode", new[] { "The switch did not enter configuration mode.", "Le switch n'est pas entré en mode configuration." } },
            { "noIfMode", new[] { "The switch did not open the interface.", "Le switch n'a pas ouvert l'interface." } },
            { "noPortsFound", new[] { "No ports were found in the switch answer.", "Aucun port trouvé dans la réponse du switch." } },
            { "detecting", new[] { "Reading the port list", "Lecture de la liste des ports" } },
            { "detectFailed", new[] { "Could not read the ports", "Impossible de lire les ports" } },
            { "portsDetected", new[] { "{0} ports detected and saved", "{0} ports détectés et enregistrés" } },
            { "statusUpdated", new[] { "Port status updated", "État des ports mis à jour" } },
            { "replacePortsTitle", new[] { "Replace the port list?", "Remplacer la liste des ports ?" } },
            { "replacePortsText", new[] { "This switch has {0} saved ports and the switch reports {1}. Replace the saved list with what the switch reports?", "Ce switch a {0} ports enregistrés et le switch en annonce {1}. Remplacer la liste par celle du switch ?" } },

            { "portsAskTitle", new[] { "Ports of {0}", "Ports de {0}" } },
            { "portsAskText", new[] { "Switchsmith needs the list of ports to deploy templates. How do you want to add them?", "Switchsmith a besoin de la liste des ports pour déployer des modèles. Comment veux-tu les ajouter ?" } },
            { "portsAskDetect", new[] { "Detect automatically", "Détection automatique" } },
            { "portsAskDetectText", new[] { "Switchsmith runs show interfaces status and saves every physical port.", "Switchsmith lance show interfaces status et enregistre chaque port physique." } },
            { "portsAskManual", new[] { "Add them myself", "Les saisir moi-même" } },
            { "portsAskManualText", new[] { "Type them in the switch settings, with ranges like Gi1/0/1-48.", "Saisis-les dans les réglages du switch, avec des plages comme Gi1/0/1-48." } },

            { "fieldName", new[] { "Name", "Nom" } },
            { "fieldGroup", new[] { "Group", "Groupe" } },
            { "fieldKind", new[] { "Connection", "Connexion" } },
            { "fieldAddress", new[] { "Address", "Adresse" } },
            { "fieldPort", new[] { "Port", "Port" } },
            { "fieldCom", new[] { "COM port", "Port COM" } },
            { "fieldBaud", new[] { "Speed", "Vitesse" } },
            { "fieldModel", new[] { "Model", "Modèle" } },
            { "fieldUser", new[] { "Username", "Utilisateur" } },
            { "fieldPassword", new[] { "Password", "Mot de passe" } },
            { "fieldEnable", new[] { "Enable password", "Mot de passe enable" } },
            { "phName", new[] { "SW-CORE-01", "SW-COEUR-01" } },
            { "phGroup", new[] { "Building A", "Bâtiment A" } },
            { "phEnable", new[] { "Optional", "Facultatif" } },
            { "kindSerial", new[] { "Serial console", "Console série" } },
            { "kindDemo", new[] { "Lab switch", "Switch de test" } },
            { "demoTarget", new[] { "Simulated lab switch", "Switch de test simulé" } },
            { "legacySsh", new[] { "Older switch (legacy SSH)", "Switch ancien (SSH ancien)" } },
            { "legacyTip", new[] { "Turns on the older SSH algorithms that switches on IOS 12 and early IOS 15 still use.", "Active les anciens algorithmes SSH encore utilisés par les switchs en IOS 12 et premières IOS 15." } },
            { "ciscoDefault", new[] { "Cisco default", "Par défaut Cisco" } },
            { "serialHint", new[] { "8 data bits, no parity, 1 stop bit, no flow control.", "8 bits de données, sans parité, 1 bit d'arrêt, sans contrôle de flux." } },
            { "demoHint", new[] { "A simulated Catalyst for trying Switchsmith safely.", "Un Catalyst simulé pour essayer Switchsmith sans risque." } },
            { "resetLab", new[] { "Reset lab switch", "Réinitialiser" } },
            { "resetLabText", new[] { "The lab switch goes back to its factory configuration. Its saved configuration is erased.", "Le switch de test revient à sa configuration d'usine. Sa configuration enregistrée est effacée." } },
            { "loginTitle", new[] { "Login", "Identifiants" } },
            { "secretsHint", new[] { "Passwords are encrypted for your Windows account only.", "Les mots de passe sont chiffrés pour ton compte Windows uniquement." } },
            { "addPorts", new[] { "Add ports", "Ajouter des ports" } },
            { "addPortsHint", new[] { "Separate with commas. Ranges work: Gi1/0/1-48, Te1/1/1-4, Po1", "Sépare par des virgules. Les plages marchent : Gi1/0/1-48, Te1/1/1-4, Po1" } },
            { "badPorts", new[] { "Not understood: {0}", "Non compris : {0}" } },
            { "portsAdded", new[] { "{0} ports added", "{0} ports ajoutés" } },
            { "noPortsDialog", new[] { "Add ports above, or connect and let Switchsmith detect them.", "Ajoute des ports ci-dessus, ou connecte-toi et laisse Switchsmith les détecter." } },
            { "noPortsShort", new[] { "No ports", "Aucun port" } },
            { "portCount", new[] { "{0} ports   {1}", "{0} ports   {1}" } },
            { "removeAll", new[] { "Remove all", "Tout retirer" } },
            { "removeAllText", new[] { "Remove the {0} saved ports from this switch?", "Retirer les {0} ports enregistrés de ce switch ?" } },
            { "noDescription", new[] { "No description", "Sans description" } },
            { "descriptionOf", new[] { "Description of {0}", "Description de {0}" } },
            { "descriptionHint", new[] { "Shown next to the port in Switchsmith.", "Affichée à côté du port dans Switchsmith." } },
            { "otherPorts", new[] { "Other", "Autres" } },
            { "trunk", new[] { "trunk", "trunk" } },

            { "searchTemplates", new[] { "Search templates", "Rechercher un modèle" } },
            { "newTemplate", new[] { "New template", "Nouveau modèle" } },
            { "newTemplateName", new[] { "New template", "Nouveau modèle" } },
            { "noTemplatesTitle", new[] { "No templates yet", "Aucun modèle" } },
            { "noTemplatesText", new[] { "Create one for each kind of port you set up.", "Crée-en un pour chaque type de port que tu configures." } },
            { "noTemplatesBig", new[] { "A template is a named port configuration, like Wifi-Hotspot: trunk mode with VLAN 2.", "Un modèle est une configuration de port nommée, comme Wifi-Hotspot : mode trunk avec le VLAN 2." } },
            { "phTemplateName", new[] { "Template name", "Nom du modèle" } },
            { "phTemplateDesc", new[] { "What is this port for?", "À quoi sert ce port ?" } },
            { "commandsTitle", new[] { "Interface commands", "Commandes d'interface" } },
            { "commandsHint", new[] { "One command per line, as typed inside the interface. Use {{name}} for a value set on the right, and {{port}} for the port name. Lines starting with ! are notes.", "Une commande par ligne, comme dans l'interface. Utilise {{nom}} pour une valeur réglée à droite, et {{port}} pour le nom du port. Les lignes commençant par ! sont des notes." } },
            { "resetFirst", new[] { "Reset the port before applying", "Réinitialiser le port avant" } },
            { "resetFirstTip", new[] { "Sends default interface first, so old settings do not stay behind.", "Envoie d'abord default interface, pour ne pas garder d'anciens réglages." } },
            { "unsaved", new[] { "Unsaved changes", "Modifications non enregistrées" } },
            { "deploy", new[] { "Deploy", "Déployer" } },
            { "variablesTitle", new[] { "Default values", "Valeurs par défaut" } },
            { "variablesNone", new[] { "This template has no values to fill. Add {{name}} in a command to create one.", "Ce modèle n'a aucune valeur à remplir. Ajoute {{nom}} dans une commande pour en créer une." } },
            { "variablesPortOnly", new[] { "Only {{port}} is used. It is filled with each port name.", "Seul {{port}} est utilisé. Il prend le nom de chaque port." } },
            { "defaultFor", new[] { "Default for {0}", "Valeur par défaut de {0}" } },
            { "phDefault", new[] { "Empty", "Vide" } },
            { "previewTitle", new[] { "Preview", "Aperçu" } },
            { "linesCount", new[] { "{0} commands", "{0} commandes" } },
            { "nameNeeded", new[] { "Give the template a name", "Donne un nom au modèle" } },
            { "nameTaken", new[] { "Another template already has this name", "Un autre modèle porte déjà ce nom" } },
            { "commandsNeeded", new[] { "Add at least one command", "Ajoute au moins une commande" } },
            { "checkCommands", new[] { "Check this command", "Vérifie cette commande" } },
            { "badLineText", new[] { "\"{0}\" is not an interface command. Switchsmith already enters and leaves the interface and configuration mode for you.", "\"{0}\" n'est pas une commande d'interface. Switchsmith entre et sort déjà de l'interface et du mode configuration pour toi." } },
            { "saveAnyway", new[] { "Save anyway", "Enregistrer quand même" } },
            { "templateSaved", new[] { "{0} saved", "{0} enregistré" } },
            { "templateDeleted", new[] { "{0} deleted", "{0} supprimé" } },
            { "deleteTemplate", new[] { "Delete this template?", "Supprimer ce modèle ?" } },
            { "deleteTemplateText", new[] { "{0} will be deleted. Ports already configured with it keep their configuration.", "{0} sera supprimé. Les ports déjà configurés avec lui gardent leur configuration." } },
            { "unsavedTitle", new[] { "Unsaved changes", "Modifications non enregistrées" } },
            { "unsavedText", new[] { "{0} has changes that are not saved.", "{0} a des modifications non enregistrées." } },

            { "setupTitle", new[] { "Setup", "Préparation" } },
            { "fieldSwitch", new[] { "Switch", "Switch" } },
            { "fieldTemplate", new[] { "Template", "Modèle" } },
            { "pickSwitch", new[] { "Choose a switch", "Choisis un switch" } },
            { "pickTemplate", new[] { "Choose a template", "Choisis un modèle" } },
            { "hostConnected", new[] { "Connected", "Connecté" } },
            { "hostWillConnect", new[] { "Switchsmith connects when you deploy", "Switchsmith se connecte au déploiement" } },
            { "valuesTitle", new[] { "Values", "Valeurs" } },
            { "modeTitle", new[] { "How to send it", "Méthode d'envoi" } },
            { "modeRange", new[] { "Range", "Plage" } },
            { "modeSingle", new[] { "One by one", "Un par un" } },
            { "modeRangeHint", new[] { "Uses interface range, so all ports get the commands at once. Fastest.", "Utilise interface range : tous les ports reçoivent les commandes d'un coup. Le plus rapide." } },
            { "modeSingleHint", new[] { "Opens each port in turn. Slower, but a problem on one port does not stop the others.", "Ouvre chaque port l'un après l'autre. Plus lent, mais un problème sur un port n'arrête pas les autres." } },
            { "portVarSingle", new[] { "This template uses {{port}}, so it is sent one port at a time.", "Ce modèle utilise {{port}}, il est donc envoyé port par port." } },
            { "optionsTitle", new[] { "Safety", "Sécurité" } },
            { "optReset", new[] { "Reset ports first", "Réinitialiser les ports avant" } },
            { "optCheck", new[] { "Read current config first", "Lire la config actuelle avant" } },
            { "optCheckTip", new[] { "Saves each port's configuration before the change, so you can roll back from History.", "Garde la configuration de chaque port avant le changement, pour pouvoir revenir en arrière depuis l'historique." } },
            { "optBackup", new[] { "Back up the running config", "Sauvegarder la running config" } },
            { "optBackupTip", new[] { "Saves the full running configuration to the backups folder before changing anything.", "Enregistre toute la configuration dans le dossier des sauvegardes avant tout changement." } },
            { "optVerify", new[] { "Check the result after", "Vérifier le résultat après" } },
            { "optVerifyTip", new[] { "Reads each port again and checks that every command is in its configuration.", "Relit chaque port et vérifie que chaque commande est dans sa configuration." } },
            { "optWrite", new[] { "Save to startup config", "Enregistrer en startup config" } },
            { "optWriteTip", new[] { "Runs write memory at the end, so the change survives a reboot.", "Lance write memory à la fin, pour que le changement survive à un redémarrage." } },
            { "freePorts", new[] { "Free ports", "Ports libres" } },
            { "freePortsTip", new[] { "Selects the ports with nothing plugged in.", "Sélectionne les ports sur lesquels rien n'est branché." } },
            { "refreshStatusTip", new[] { "Read the live status of every port", "Lire l'état actuel de chaque port" } },
            { "noneSelected", new[] { "No port selected", "Aucun port sélectionné" } },
            { "selectedCount", new[] { "{0} selected", "{0} sélectionnés" } },
            { "unknownPorts", new[] { "Not on this switch: {0}", "Absent de ce switch : {0}" } },
            { "deployNoPorts", new[] { "This switch has no saved ports yet. Add them in its settings, or connect once and let Switchsmith read them.", "Ce switch n'a pas encore de ports enregistrés. Ajoute-les dans ses réglages, ou connecte-toi une fois pour que Switchsmith les lise." } },
            { "goToSwitch", new[] { "Open the switch", "Ouvrir le switch" } },
            { "viewPreview", new[] { "Commands", "Commandes" } },
            { "viewResults", new[] { "Results", "Résultats" } },
            { "viewCommands", new[] { "Commands", "Commandes" } },
            { "viewTranscript", new[] { "Transcript", "Transcription" } },
            { "viewBefore", new[] { "Before and after", "Avant et après" } },
            { "previewPickSwitch", new[] { "Choose a switch to see the commands", "Choisis un switch pour voir les commandes" } },
            { "previewPickTemplate", new[] { "Choose a template to see the commands", "Choisis un modèle pour voir les commandes" } },
            { "previewPickPorts", new[] { "Select ports to see the commands", "Sélectionne des ports pour voir les commandes" } },
            { "deployTo", new[] { "Deploy on {0} ports", "Déployer sur {0} ports" } },
            { "deployToOne", new[] { "Deploy on 1 port", "Déployer sur 1 port" } },
            { "deployAgain", new[] { "Deploy again", "Redéployer" } },
            { "fillValue", new[] { "Fill in {0}", "Remplis {0}" } },
            { "confirmTitle", new[] { "Deploy now?", "Déployer maintenant ?" } },
            { "confirmText", new[] { "{0} will be applied to {1} ports on {2}:\n{3}\n\nSwitchsmith will type {4} commands.", "{0} sera appliqué à {1} ports sur {2} :\n{3}\n\nSwitchsmith tapera {4} commandes." } },
            { "confirmWrite", new[] { "The change is then saved to the startup configuration.", "Le changement sera ensuite enregistré dans la configuration de démarrage." } },
            { "noResultsTitle", new[] { "No results yet", "Pas encore de résultats" } },
            { "noResultsText", new[] { "They show up here while Switchsmith deploys.", "Ils s'affichent ici pendant le déploiement." } },
            { "openHistory", new[] { "History", "Historique" } },
            { "rollback", new[] { "Roll back", "Revenir en arrière" } },
            { "newDeploy", new[] { "New", "Nouveau" } },
            { "doneSummary", new[] { "{0} done, {2} failed, {3} skipped", "{0} faits, {2} en échec, {3} ignorés" } },
            { "savedStartup", new[] { "Saved to startup", "Enregistré en startup" } },
            { "deployOk", new[] { "{0} deployed on {1} ports", "{0} déployé sur {1} ports" } },
            { "deployWarn", new[] { "Deployed, some ports need a look", "Déployé, certains ports sont à vérifier" } },
            { "deployFailed", new[] { "The deployment did not complete", "Le déploiement n'a pas abouti" } },
            { "deploying", new[] { "Deploying", "Déploiement" } },
            { "stepReady", new[] { "Waiting for the switch prompt", "Attente de l'invite du switch" } },
            { "stepBackup", new[] { "Backing up the running configuration", "Sauvegarde de la configuration" } },
            { "stepRead", new[] { "Reading {0} ({1} of {2})", "Lecture de {0} ({1} sur {2})" } },
            { "stepConfig", new[] { "Entering configuration mode", "Passage en mode configuration" } },
            { "stepRange", new[] { "Configuring {0} ({1} of {2})", "Configuration de {0} ({1} sur {2})" } },
            { "stepPort", new[] { "Configuring {0} ({1} of {2})", "Configuration de {0} ({1} sur {2})" } },
            { "stepEnd", new[] { "Leaving configuration mode", "Sortie du mode configuration" } },
            { "stepVerify", new[] { "Checking {0} ({1} of {2})", "Vérification de {0} ({1} sur {2})" } },
            { "stepWrite", new[] { "Saving to startup config", "Enregistrement en startup config" } },
            { "notVisible", new[] { "Not found in the running config:", "Introuvable dans la running config :" } },
            { "writeFailed", new[] { "write memory did not confirm.", "write memory n'a pas confirmé." } },

            { "searchHistory", new[] { "Switch, template or port", "Switch, modèle ou port" } },
            { "noHistoryTitle", new[] { "Nothing deployed yet", "Rien de déployé" } },
            { "noHistoryText", new[] { "Every deployment is listed here.", "Chaque déploiement est listé ici." } },
            { "noHistoryBig", new[] { "Each deployment is recorded here with its commands, the switch answers and the port configuration before and after.", "Chaque déploiement est enregistré ici avec ses commandes, les réponses du switch et la configuration des ports avant et après." } },
            { "goDeploy", new[] { "Go to Deploy", "Aller à Déployer" } },
            { "openBackup", new[] { "Backup", "Sauvegarde" } },
            { "clickDetails", new[] { "Double-click for details", "Double-clic pour le détail" } },
            { "before", new[] { "Before", "Avant" } },
            { "after", new[] { "After", "Après" } },
            { "emptyConfig", new[] { "Default configuration", "Configuration par défaut" } },
            { "notRead", new[] { "Not read", "Non lu" } },
            { "noTranscript", new[] { "No transcript was recorded.", "Aucune transcription enregistrée." } },
            { "deleteEntry", new[] { "Delete this entry?", "Supprimer cette entrée ?" } },
            { "deleteEntryText", new[] { "It is removed from History. Nothing changes on the switch.", "Elle sera retirée de l'historique. Rien ne change sur le switch." } },
            { "rollbackTitle", new[] { "Roll back these ports?", "Revenir en arrière sur ces ports ?" } },
            { "rollbackText", new[] { "{0} ports on {1} will be reset and get back the configuration they had before:\n{2}", "{0} ports sur {1} seront réinitialisés et retrouveront leur configuration d'avant :\n{2}" } },
            { "rollbackEmpty", new[] { "{0} ports had no configuration recorded before, so they go back to default.", "{0} ports n'avaient aucune configuration enregistrée : ils reviennent à la configuration par défaut." } },
            { "rollbackNoHost", new[] { "This switch is no longer in Switchsmith.", "Ce switch n'est plus dans Switchsmith." } },
            { "rollbackNothing", new[] { "Nothing to roll back", "Rien à annuler" } },
            { "rollbackOf", new[] { "Roll back of {0}", "Retour arrière de {0}" } },
            { "rollbackStarted", new[] { "Rolling back", "Retour arrière en cours" } },
            { "rollbackOk", new[] { "Ports rolled back", "Ports restaurés" } },
            { "rollbackIssues", new[] { "Roll back finished with issues, see History", "Retour arrière terminé avec des problèmes, voir l'historique" } },

            { "setAppearance", new[] { "Appearance", "Apparence" } },
            { "setTerminal", new[] { "Terminal", "Terminal" } },
            { "setDeploy", new[] { "Deploy defaults", "Déploiement par défaut" } },
            { "setFolders", new[] { "Folders", "Dossiers" } },
            { "stepSetup", new[] { "Setup", "Préparation" } },
            { "stepPorts", new[] { "Ports", "Ports" } },
            { "stepResults", new[] { "Results", "Résultats" } },
            { "continue", new[] { "Continue", "Continuer" } },
            { "closing", new[] { "Closing...", "Fermeture..." } },
            { "uninstalling", new[] { "Uninstalling...", "Désinstallation..." } },
            { "uninstall", new[] { "Uninstall", "Désinstaller" } },
            { "uninstallRow", new[] { "Uninstall Switchsmith", "Désinstaller Switchsmith" } },
            { "uninstallRowHint", new[] { "Removes Switchsmith from this PC.", "Retire Switchsmith de ce PC." } },
            { "uninstallTitle", new[] { "Uninstall Switchsmith?", "Désinstaller Switchsmith ?" } },
            { "uninstallText", new[] { "This removes the shortcuts, the cache and the installed copy in {0}, with its switches and templates. Export your templates first if you want to keep them.", "Cela retire les raccourcis, le cache et la copie installée dans {0}, avec ses switchs et modèles. Exporte tes modèles avant si tu veux les garder." } },
            { "uninstallTextNoCopy", new[] { "This removes the shortcuts and the cache from this PC.", "Cela retire les raccourcis et le cache de ce PC." } },
            { "uninstallTextHere", new[] { "The folder you are running it from is not deleted: {0}", "Le dossier depuis lequel il est lancé n'est pas supprimé : {0}" } },
            { "installHereTitle", new[] { "Install on this PC (recommended)", "Installer sur ce PC (recommandé)" } },
            { "installHereText", new[] { "Switchsmith is copied here, so you can delete the downloaded folder.", "Switchsmith est copié ici, tu pourras supprimer le dossier téléchargé." } },
            { "runHereTitle", new[] { "Run from this folder", "Lancer depuis ce dossier" } },
            { "runHereText", new[] { "Nothing is copied. Keep this folder where it is.", "Rien n'est copié. Garde ce dossier à sa place." } },
            { "change", new[] { "Change", "Modifier" } },
            { "pickInstallFolder", new[] { "Where should Switchsmith be installed?", "Où installer Switchsmith ?" } },
            { "installFailed", new[] { "Could not install Switchsmith", "Impossible d'installer Switchsmith" } },
            { "welcomeInstallTitle", new[] { "Welcome to Switchsmith", "Bienvenue dans Switchsmith" } },
            { "welcomeInstallText", new[] { "Set up Switchsmith on this PC", "Installer Switchsmith sur ce PC" } },
            { "welcomeInstallHint", new[] { "Nothing is copied: the shortcuts open Switchsmith from where it is now. You can change this later in Settings.", "Rien n'est copié : les raccourcis ouvrent Switchsmith là où il se trouve. Tu pourras changer cela plus tard dans les Paramètres." } },
            { "shortcutDesktop", new[] { "Shortcut on the desktop", "Raccourci sur le bureau" } },
            { "shortcutStart", new[] { "Switchsmith in the Start menu", "Switchsmith dans le menu Démarrer" } },
            { "setShortcuts", new[] { "This PC", "Ce PC" } },
            { "notNow", new[] { "Not now", "Pas maintenant" } },
            { "installOpen", new[] { "Install and open", "Installer et ouvrir" } },
            { "viewPorts", new[] { "Ports", "Ports" } },
            { "viewList", new[] { "List", "Liste" } },
            { "resultsLegend", new[] { "Green: applied. Red: failed, click it to see why.", "Vert : appliqué. Rouge : en échec, clique pour voir pourquoi." } },
            { "advancedOptions", new[] { "Advanced options", "Options avancées" } },
            { "back", new[] { "Back", "Retour" } },
            { "close", new[] { "Close", "Fermer" } },
            { "showCommands", new[] { "Commands", "Commandes" } },
            { "portsOf", new[] { "Ports of {0}", "Ports de {0}" } },
            { "resultsTitle", new[] { "{0} on {1}", "{0} sur {1}" } },
            { "otherPorts2", new[] { "Other ports", "Autres ports" } },
            { "quitOne", new[] { "A session is still open. Closing Switchsmith disconnects it.", "Une session est encore ouverte. Fermer Switchsmith la déconnecte." } },
            { "quitMany", new[] { "{0} sessions are still open. Closing Switchsmith disconnects them.", "{0} sessions sont encore ouvertes. Fermer Switchsmith les déconnecte." } },
            { "importExport", new[] { "Import and export", "Importer et exporter" } },
            { "exportThis", new[] { "Export this template", "Exporter ce modèle" } },
            { "exportAll", new[] { "Export all templates", "Exporter tous les modèles" } },
            { "importTemplates", new[] { "Import templates", "Importer des modèles" } },
            { "templateFiles", new[] { "Switchsmith templates", "Modèles Switchsmith" } },
            { "exportedOne", new[] { "{0} exported", "{0} exporté" } },
            { "exportedMany", new[] { "{0} templates exported", "{0} modèles exportés" } },
            { "importedTemplates", new[] { "{0} templates imported", "{0} modèles importés" } },
            { "notTemplateFile", new[] { "{0} is not a Switchsmith file.", "{0} n'est pas un fichier Switchsmith." } },
            { "missingValueTitle", new[] { "A value is missing", "Une valeur manque" } },
            { "missingValueText", new[] { "{0} has no value in the template {1}. Set it in the Templates tab, then deploy again.", "{0} n'a pas de valeur dans le modèle {1}. Renseigne-la dans l'onglet Modèles, puis redéploie." } },
            { "fieldPorts", new[] { "Ports", "Ports" } },
            { "portsFieldHint", new[] { "Ranges work, like Gi1/0/1-48, Te1/1/1-4. Leave empty and Switchsmith offers to read them on the first connection.", "Les plages marchent, comme Gi1/0/1-48, Te1/1/1-4. Laisse vide et Switchsmith proposera de les lire à la première connexion." } },
            { "passwordHint", new[] { "Also used as the enable secret.", "Sert aussi de mot de passe enable." } },
            { "telnetPasswordHint", new[] { "Also the enable secret. Telnet does not encrypt it: prefer SSH when you can.", "Sert aussi de mot de passe enable. Non chiffré en Telnet : préfère SSH." } },
            { "demoPasswordHint", new[] { "Enable secret of the lab switch. The default is cisco.", "Mot de passe enable du switch de test. Par défaut : cisco." } },
            { "setData", new[] { "Switches and templates", "Switchs et modèles" } },
            { "exportTitle", new[] { "Export the list ({0})", "Exporter la liste ({0})" } },
            { "exportHint", new[] { "Saves your switches and templates to one file, without any password. Handy for a backup or a colleague.", "Enregistre tes switchs et modèles dans un fichier, sans aucun mot de passe. Pratique pour une sauvegarde ou un collègue." } },
            { "exportData", new[] { "Export", "Exporter" } },
            { "importTitle", new[] { "Import", "Importer" } },
            { "importHint", new[] { "Adds the switches and templates from an export file. Nothing you already have is replaced.", "Ajoute les switchs et modèles d'un fichier d'export. Rien de ce que tu as n'est remplacé." } },
            { "importData", new[] { "Import", "Importer" } },
            { "exported", new[] { "{0} switches and {1} templates exported", "{0} switchs et {1} modèles exportés" } },
            { "imported", new[] { "{0} switches and {1} templates added", "{0} switchs et {1} modèles ajoutés" } },
            { "importFailed", new[] { "This file could not be read", "Impossible de lire ce fichier" } },
            { "importNothing", new[] { "Everything in this file is already in Switchsmith", "Tout ce fichier est déjà dans Switchsmith" } },
            { "quickCommands", new[] { "Commands", "Commandes" } },
            { "writeTitle", new[] { "Save the configuration?", "Enregistrer la configuration ?" } },
            { "writeText", new[] { "write memory copies the running configuration of {0} to its startup configuration.", "write memory copie la configuration en cours de {0} dans sa configuration de démarrage." } },
            { "writeNow", new[] { "Save it", "Enregistrer" } },
            { "imported2", new[] { "imported", "importé" } },
            { "language", new[] { "Language", "Langue" } },
            { "theme", new[] { "Theme", "Thème" } },
            { "light", new[] { "Light", "Clair" } },
            { "system", new[] { "System", "Système" } },
            { "dark", new[] { "Dark", "Sombre" } },
            { "followTheme", new[] { "Same as app", "Comme l'appli" } },
            { "termColors", new[] { "Terminal colors", "Couleurs du terminal" } },
            { "termColorsHint", new[] { "A dark terminal is easier to read for long sessions.", "Un terminal sombre est plus reposant sur de longues sessions." } },
            { "termSize", new[] { "Terminal text size", "Taille du texte" } },
            { "termSizeHint", new[] { "Ctrl + and Ctrl - also work inside the terminal.", "Ctrl + et Ctrl - marchent aussi dans le terminal." } },
            { "copyOnSelect", new[] { "Copy on select", "Copier à la sélection" } },
            { "copyOnSelectHint", new[] { "Selected text goes straight to the clipboard, like PuTTY.", "Le texte sélectionné va directement dans le presse-papiers, comme PuTTY." } },
            { "rightPaste", new[] { "Right-click pastes", "Clic droit pour coller" } },
            { "rightPasteHint", new[] { "Ctrl + right-click opens the menu instead.", "Ctrl + clic droit ouvre le menu à la place." } },
            { "sessionLogs", new[] { "Save session logs", "Enregistrer les sessions" } },
            { "sessionLogsHint", new[] { "Keeps a text file of every terminal session in the logs folder.", "Garde un fichier texte de chaque session dans le dossier des journaux." } },
            { "defaultUser", new[] { "Default username", "Utilisateur par défaut" } },
            { "defaultUserHint", new[] { "Filled in when you add a switch.", "Prérempli à l'ajout d'un switch." } },
            { "defaultMode", new[] { "Default method", "Méthode par défaut" } },
            { "defaultModeHint", new[] { "Range is faster, one by one is safer.", "La plage est plus rapide, un par un plus sûr." } },
            { "confirmDeploy", new[] { "Ask before deploying", "Demander avant de déployer" } },
            { "confirmDeployHint", new[] { "Shows a summary of what will change.", "Affiche un résumé de ce qui va changer." } },
            { "lineDelay", new[] { "Pause between commands", "Pause entre les commandes" } },
            { "lineDelayHint", new[] { "Helps slow serial links and busy switches.", "Aide sur les liaisons série lentes et les switchs chargés." } },
            { "logsFolder", new[] { "Logs", "Journaux" } },
            { "sessionLogsFolder", new[] { "Session logs", "Sessions" } },
            { "backupsFolder", new[] { "Backups", "Sauvegardes" } },
            { "dataFolder", new[] { "Data", "Données" } },

            { "version", new[] { "Version {0}", "Version {0}" } },
            { "about", new[] { "Connect to your Cisco switches and push saved port templates in a few clicks.", "Connecte-toi à tes switchs Cisco et déploie des modèles de port en quelques clics." } },
            { "feat1", new[] { "SSH, Telnet, serial console and a lab switch for practice", "SSH, Telnet, console série et un switch de test pour s'entraîner" } },
            { "feat2", new[] { "A terminal with copy on select and right-click paste", "Un terminal avec copie à la sélection et collage au clic droit" } },
            { "feat3", new[] { "Port templates you write once and reuse", "Des modèles de port écrits une fois et réutilisés" } },
            { "feat4", new[] { "Deploy on a range of ports or one port at a time", "Déploiement sur une plage de ports ou port par port" } },
            { "novaSub", new[] { "More apps and games on novafox.fr", "Plus d'applis et de jeux sur novafox.fr" } },

            { "newFolder", new[] { "New folder", "Nouveau dossier" } },
            { "newSubfolder", new[] { "New subfolder", "Nouveau sous-dossier" } },
            { "updateTitle", new[] { "Update available", "Mise à jour disponible" } },
            { "updateText", new[] { "A new version of Switchsmith is ready in the Microsoft Store.", "Une nouvelle version de Switchsmith est prête dans le Microsoft Store." } },
            { "updateNow", new[] { "Update", "Mettre à jour" } },
            { "oneConnection", new[] { "1 connection", "1 connexion" } },
            { "manyConnections", new[] { "{0} connections", "{0} connexions" } },
            { "exportedWithPasswords", new[] { "List exported ({0}), with passwords", "Liste exportée ({0}), avec les mots de passe" } },
            { "kindRdp", new[] { "Remote desktop", "Bureau à distance" } },
            { "deleteRdp", new[] { "Delete this connection?", "Supprimer cette connexion ?" } },
            { "deleteRdpText", new[] { "{0} will be removed from Switchsmith. Nothing changes on the computer itself.", "{0} sera retiré de Switchsmith. Rien ne change sur l'ordinateur." } },
            { "rdpPasswordHint", new[] { "Leave it empty to be asked when connecting. For a domain, write DOMAIN\\user.", "Laisse vide pour le saisir à la connexion. Pour un domaine, écris DOMAINE\\utilisateur." } },
            { "rdpSize", new[] { "Resolution", "Résolution" } },
            { "rdpFit", new[] { "Fit the window", "Adaptée à la fenêtre" } },
            { "rdpFull", new[] { "Open in full screen", "Ouvrir en plein écran" } },
            { "rdpClipboard", new[] { "Shared copy and paste", "Copier-coller partagé" } },
            { "fullScreen", new[] { "Full screen", "Plein écran" } },
            { "noRdp", new[] { "The Remote Desktop part of Windows is missing on this PC.", "Le composant Bureau à distance de Windows manque sur ce PC." } },
            { "rdpFatal", new[] { "Remote Desktop stopped working (error {0}).", "Le Bureau à distance s'est arrêté (erreur {0})." } },
            { "rdpFailed", new[] { "The connection ended (code {0}).", "La connexion s'est terminée (code {0})." } },
            { "rdpClosedText", new[] { "The session is over. You can connect again at any time.", "La session est terminée. Tu peux te reconnecter quand tu veux." } },
            { "advanced", new[] { "Advanced", "Avancé" } },
            { "advancedTitle", new[] { "Advanced options", "Options avancées" } },
            { "autoEnable", new[] { "Go to enable mode automatically", "Passer en mode enable automatiquement" } },
            { "phSame", new[] { "Same as the password", "Même mot de passe" } },
            { "fieldKeyFile", new[] { "SSH key file", "Fichier de clé SSH" } },
            { "phKeyFile", new[] { "None", "Aucun" } },
            { "browse", new[] { "Browse", "Parcourir" } },
            { "keyMissing", new[] { "This file does not exist.", "Ce fichier n'existe pas." } },
            { "fieldKex", new[] { "Key exchange (SHA)", "Échange de clés (SHA)" } },
            { "fieldCipher", new[] { "Encryption", "Chiffrement" } },
            { "fieldMac", new[] { "Integrity (SHA)", "Intégrité (SHA)" } },
            { "fieldHostKey", new[] { "Switch key type", "Type de clé du switch" } },
            { "automatic", new[] { "Automatic", "Automatique" } },
            { "sshNote", new[] { "Automatic works with recent and old switches. Always SSH version 2: Windows no longer supports version 1.", "Automatique convient aux switchs récents et anciens. Toujours SSH version 2 : Windows ne gère plus la version 1." } },
            { "fieldTimeout", new[] { "Connection timeout", "Délai de connexion" } },
            { "fieldAlive", new[] { "Keep alive", "Maintien de connexion" } },
            { "seconds", new[] { "{0} seconds", "{0} secondes" } },
            { "off", new[] { "Off", "Désactivé" } },
            { "kindRaw", new[] { "Raw TCP", "TCP brut" } },
            { "rawTcp", new[] { "Raw TCP", "TCP brut" } },
            { "rawNote", new[] { "Sends only what you type, without the Telnet commands. For serial to network adapters.", "Envoie seulement ce que tu tapes, sans les commandes Telnet. Pour les adaptateurs série vers réseau." } },
            { "compression", new[] { "Compress the traffic", "Compresser les échanges" } },
            { "fieldDataBits", new[] { "Data bits", "Bits de données" } },
            { "fieldParity", new[] { "Parity", "Parité" } },
            { "fieldStopBits", new[] { "Stop bits", "Bits d'arrêt" } },
            { "fieldFlow", new[] { "Flow control", "Contrôle de flux" } },
            { "parityNone", new[] { "None", "Aucune" } },
            { "parityEven", new[] { "Even", "Paire" } },
            { "parityOdd", new[] { "Odd", "Impaire" } },
            { "flowNone", new[] { "None", "Aucun" } },
            { "rdpSound", new[] { "Sound", "Son" } },
            { "soundHere", new[] { "Play on this PC", "Sur ce PC" } },
            { "soundThere", new[] { "Play on the remote computer", "Sur l'ordinateur distant" } },
            { "soundOff", new[] { "No sound", "Pas de son" } },
            { "rdpDrives", new[] { "Share the drives of this PC", "Partager les disques de ce PC" } },
            { "rdpPrinters", new[] { "Share the printers of this PC", "Partager les imprimantes de ce PC" } },
            { "rdpAdmin", new[] { "Administration session", "Session d'administration" } },
            { "rdpNla", new[] { "Network Level Authentication (recommended)", "Authentification au niveau du réseau (conseillé)" } },
            { "rdpWarn", new[] { "Warn when the computer cannot be verified", "Prévenir si l'ordinateur ne peut pas être vérifié" } },
            { "varHint", new[] { "Text shown in grey when asking", "Texte affiché en gris à la demande" } },
            { "phVarHint", new[] { "Example: enter the number of the camera", "Exemple : saisis le numéro de la caméra" } },
            { "withPasswords", new[] { "Include the saved passwords", "Inclure les mots de passe enregistrés" } },
            { "filePassword", new[] { "Password for the file", "Mot de passe du fichier" } },
            { "filePasswordAgain", new[] { "Type it again", "Retape-le" } },
            { "filePasswordHint", new[] { "The passwords are encrypted with it, and it is asked when importing. Without one, anyone who opens the file can read them.", "Il chiffre les mots de passe et sera demandé à l'import. Sans lui, toute personne qui ouvre le fichier peut les lire." } },
            { "filePasswordDiffer", new[] { "The two passwords are different.", "Les deux mots de passe sont différents." } },
            { "exportOpenTitle", new[] { "Export readable passwords?", "Exporter des mots de passe lisibles ?" } },
            { "exportOpenText", new[] { "Anyone who opens this file will see every password in it. Add a password for the file to protect them.", "Toute personne qui ouvre ce fichier verra tous les mots de passe. Ajoute un mot de passe au fichier pour les protéger." } },
            { "exportAnyway", new[] { "Export anyway", "Exporter quand même" } },
            { "exportGo", new[] { "Export", "Exporter" } },
            { "unlockTitle", new[] { "This list has passwords", "Cette liste contient des mots de passe" } },
            { "unlockText", new[] { "Type the password of the file to import them.", "Tape le mot de passe du fichier pour les importer." } },
            { "unlockSkip", new[] { "Without passwords", "Sans mots de passe" } },
            { "unlockBad", new[] { "Wrong password.", "Mot de passe incorrect." } },
            { "importWord", new[] { "Import", "Importer" } },
            { "kindText", new[] { "Text", "Texte" } },
            { "kindList", new[] { "List", "Liste" } },
            { "kindNumber", new[] { "Number", "Nombre" } },
            { "varTitle", new[] { "Value {0}", "Valeur {0}" } },
            { "varTypeTip", new[] { "Text, list or number", "Texte, liste ou nombre" } },
            { "varKind", new[] { "Kind of value", "Type de valeur" } },
            { "varChoices", new[] { "One choice per line. To add a short code, write Camera = C, then {{{{{0}.code}}}} gives C.", "Un choix par ligne. Pour ajouter un code court, écris Camera = C, puis {{{{{0}.code}}}} donne C." } },
            { "varMin", new[] { "Minimum", "Minimum" } },
            { "varMax", new[] { "Maximum", "Maximum" } },
            { "phNone", new[] { "None", "Aucun" } },
            { "varDigits", new[] { "Digits", "Chiffres" } },
            { "digitsAny", new[] { "As typed", "Comme tapé" } },
            { "varDigitsHint", new[] { "With 2 digits, 5 becomes 05 and 13 stays 13.", "Avec 2 chiffres, 5 devient 05 et 13 reste 13." } },
            { "varNoChoices", new[] { "Add at least one choice.", "Ajoute au moins un choix." } },
            { "varBadRange", new[] { "The minimum is above the maximum.", "Le minimum est plus grand que le maximum." } },
            { "numberNeeded", new[] { "Type a whole number", "Tape un nombre entier" } },
            { "numberMin", new[] { "At least {0}", "Au moins {0}" } },
            { "numberMax", new[] { "At most {0}", "Au plus {0}" } },
            { "numberRange", new[] { "{0} to {1}", "De {0} à {1}" } },
            { "notInList", new[] { "Pick one of the choices", "Choisis un des choix" } },
            { "valueNeeded", new[] { "Needed", "Obligatoire" } },
            { "badDefault", new[] { "Default of {0}: {1}", "Valeur par défaut de {0} : {1}" } },
            { "folderEmptyTitle", new[] { "This folder is empty", "Ce dossier est vide" } },
            { "folderEmptyText", new[] { "Add a connection, or drag some onto the folder in the list.", "Ajoute une connexion, ou glisses-en sur le dossier dans la liste." } },
            { "oneSwitch", new[] { "1 switch", "1 switch" } },
            { "manySwitches", new[] { "{0} switches", "{0} switchs" } },
            { "connectedCount", new[] { "{0} connected", "{0} en ligne" } },
            { "openSwitch", new[] { "Open", "Ouvrir" } },
            { "folderName", new[] { "Folder name", "Nom du dossier" } },
            { "folderNameIn", new[] { "Folder name, inside {0}", "Nom du dossier, dans {0}" } },
            { "folderExists", new[] { "A folder already has this name here", "Un dossier porte déjà ce nom ici" } },
            { "folderInside", new[] { "A folder cannot go inside itself", "Un dossier ne peut pas aller dans lui-même" } },
            { "rename", new[] { "Rename", "Renommer" } },
            { "renameFolder", new[] { "Rename the folder", "Renommer le dossier" } },
            { "deleteFolder", new[] { "Delete this folder?", "Supprimer ce dossier ?" } },
            { "deleteFolderText", new[] { "{0} is removed. What it contains is kept and moves up one level.", "{0} sera supprimé. Son contenu est gardé et remonte d'un niveau." } },
            { "addSwitchHere", new[] { "Add a connection here", "Ajouter une connexion ici" } },
            { "fieldFolder", new[] { "Folder", "Dossier" } },
            { "noFolder", new[] { "No folder", "Aucun dossier" } },
            { "labShort", new[] { "Lab", "Test" } },
            { "viewVisual", new[] { "Visual", "Visuel" } },
            { "viewConsole", new[] { "Console", "Console" } },
            { "loginInConsole", new[] { "Log in here, the visual view comes back after", "Connecte-toi ici, la vue visuelle revient ensuite" } },
            { "connectingShort", new[] { "Connecting to {0}", "Connexion à {0}" } },
            { "closedText", new[] { "The connection to the switch is closed.", "La connexion au switch est fermée." } },
            { "tryAgain", new[] { "Try again", "Réessayer" } },
            { "plateSummary", new[] { "{0} ports, {1} connected, read at {2}", "{0} ports, {1} branchés, lus à {2}" } },
            { "plateLegend", new[] { "Green: connected. Red: blocked. Crossed out: disabled.", "Vert : branché. Rouge : bloqué. Barré : désactivé." } },
            { "platePick", new[] { "Click a port to act on it. Hold Ctrl or drag to pick several.", "Clique sur un port pour agir dessus. Ctrl ou glisser pour en choisir plusieurs." } },
            { "portsSelected", new[] { "{0} ports selected", "{0} ports sélectionnés" } },
            { "portOn", new[] { "Enable", "Activer" } },
            { "portOff", new[] { "Disable", "Désactiver" } },
            { "portRestart", new[] { "Restart the port", "Redémarrer le port" } },
            { "portDesc", new[] { "Description", "Description" } },
            { "portDescMenu", new[] { "Change the description", "Modifier la description" } },
            { "portDescHint", new[] { "Leave empty to remove it", "Laisse vide pour la retirer" } },
            { "vlanOf", new[] { "VLAN of {0}", "VLAN de {0}" } },
            { "vlanHint", new[] { "Access VLAN, from 1 to 4094", "VLAN d'accès, de 1 à 4094" } },
            { "vlanBad", new[] { "A VLAN is a number from 1 to 4094", "Un VLAN est un nombre de 1 à 4094" } },
            { "offTitle", new[] { "Disable {0}?", "Désactiver {0} ?" } },
            { "offText", new[] { "Anything plugged in there loses its connection until you enable it again.", "Ce qui est branché dessus perd sa connexion jusqu'à la réactivation." } },
            { "restartTitle", new[] { "Restart {0}?", "Redémarrer {0} ?" } },
            { "restartText", new[] { "The port is shut down, then enabled again. Anything plugged in there is cut for a few seconds.", "Le port est éteint puis réactivé. Ce qui est branché dessus est coupé quelques secondes." } },
            { "actionDone", new[] { "{0}: done on {1}", "{0} : fait sur {1}" } },
            { "actionProblem", new[] { "Some of it did not work", "Une partie n'a pas marché" } },
            { "andMore", new[] { "and {0} more", "et {0} de plus" } },
            { "deployOn", new[] { "Deploy on {0}", "Déployer sur {0}" } },
            { "readingConfig", new[] { "Reading the configuration", "Lecture de la configuration" } },
            { "stepVlan", new[] { "Creating VLAN {0}", "Création du VLAN {0}" } },
            { "backupConfig", new[] { "Back up the configuration", "Sauvegarder la configuration" } },
            { "importConfig", new[] { "Import a configuration", "Importer une configuration" } },
            { "backupShort", new[] { "Back up", "Sauvegarder" } },
            { "backupTip", new[] { "Save the configuration of this switch to a file", "Enregistrer la configuration de ce switch dans un fichier" } },
            { "importTip", new[] { "Put a saved configuration back on this switch", "Remettre une configuration enregistrée sur ce switch" } },
            { "backupOf", new[] { "Back up {0}", "Sauvegarder {0}" } },
            { "backupText", new[] { "What should the file contain? Both kinds can be imported again later.", "Que doit contenir le fichier ? Les deux peuvent être réimportés plus tard." } },
            { "backupPorts", new[] { "Ports and VLANs", "Ports et VLAN" } },
            { "backupPortsText", new[] { "The configuration of every port and the list of VLANs. No passwords.", "La configuration de chaque port et la liste des VLAN. Sans mot de passe." } },
            { "backupFull", new[] { "Everything", "Tout" } },
            { "backupFullText", new[] { "The whole running configuration. It contains the switch's users and password hashes, keep it private.", "Toute la running config. Elle contient les utilisateurs et mots de passe hachés du switch, garde-la privée." } },
            { "backupDone", new[] { "Backup saved: {0} ports, {1} VLANs", "Sauvegarde enregistrée : {0} ports, {1} VLAN" } },
            { "backupFailed", new[] { "The backup did not complete", "La sauvegarde n'a pas abouti" } },
            { "configFiles", new[] { "Switch configuration", "Configuration de switch" } },
            { "textFiles", new[] { "Text file", "Fichier texte" } },
            { "allFiles", new[] { "All files", "Tous les fichiers" } },
            { "importEmpty", new[] { "No port or VLAN was found in this file.", "Aucun port ni VLAN trouvé dans ce fichier." } },
            { "importOn", new[] { "Import on {0}", "Importer sur {0}" } },
            { "importFrom", new[] { "Backup of {0}, saved {1}.", "Sauvegarde de {0}, enregistrée le {1}." } },
            { "importNoMatch", new[] { "None of the ports in this file exist on this switch. Check that it is the right model.", "Aucun port de ce fichier n'existe sur ce switch. Vérifie que c'est le bon modèle." } },
            { "importMissing", new[] { "{0} ports of this file are not on this switch and will be skipped: {1}", "{0} ports de ce fichier n'existent pas sur ce switch et seront ignorés : {1}" } },
            { "importSame", new[] { "{0} ports already have this configuration.", "{0} ports ont déjà cette configuration." } },
            { "importPick", new[] { "These ports are different. Pick the ones to replace.", "Ces ports sont différents. Choisis ceux à remplacer." } },
            { "importUplinks", new[] { "In use as uplinks, so not selected: {0}. Changing them can cut your connection.", "Utilisés comme liens montants, donc non sélectionnés : {0}. Les modifier peut couper ta connexion." } },
            { "importVlans", new[] { "Add or rename {0} VLANs", "Ajouter ou renommer {0} VLAN" } },
            { "importVlansSame", new[] { "The VLANs already match", "Les VLAN correspondent déjà" } },
            { "importNothingNew", new[] { "This switch already matches the file. There is nothing to import.", "Ce switch correspond déjà au fichier. Il n'y a rien à importer." } },
            { "importGo", new[] { "Import", "Importer" } },
            { "importOne", new[] { "Import 1 port", "Importer 1 port" } },
            { "importMany", new[] { "Import {0} ports", "Importer {0} ports" } },
            { "importDone", new[] { "Import done: {0} ports, {1} VLANs", "Import terminé : {0} ports, {1} VLAN" } },
            { "askLabel", new[] { "Ask", "Demander" } },
            { "askTip", new[] { "Ask for this value at each deployment. The default is filled in.", "Demande cette valeur à chaque déploiement. La valeur par défaut est préremplie." } },
            { "askText", new[] { "Fill in the values for this deployment.", "Remplis les valeurs pour ce déploiement." } },
            { "methodBoth", new[] { "Either", "Au choix" } },
            { "methodTip", new[] { "How this template may be sent to the switch.", "Comment ce modèle peut être envoyé au switch." } },
            { "portsAllowed", new[] { "Ports per deployment", "Ports par déploiement" } },
            { "portsSeveral", new[] { "Several", "Plusieurs" } },
            { "portsOne", new[] { "Only one", "Un seul" } },
            { "portsAllowedTip", new[] { "Choose Only one when each port needs its own values.", "Choisis Un seul quand chaque port a ses propres valeurs." } },
            { "onePortOnly", new[] { "This template is deployed on one port at a time.", "Ce modèle se déploie sur un seul port à la fois." } },
            { "pickOnePort", new[] { "Pick one port", "Choisis un port" } },
            { "rangeOnly", new[] { "This template is always sent as a range.", "Ce modèle est toujours envoyé en plage." } },
            { "singleOnly", new[] { "This template is always sent one port after the other.", "Ce modèle est toujours envoyé un port après l'autre." } },

            { "fieldMode", new[] { "Mode", "Mode" } },
            { "fieldVlan", new[] { "VLAN", "VLAN" } },
            { "fieldStatus", new[] { "Status", "État" } },
            { "modeAccess", new[] { "Access", "Access" } },
            { "modeTrunk", new[] { "Trunk", "Trunk" } },
            { "modeRouted", new[] { "Routed", "Routé" } },
            { "modeAuto", new[] { "Automatic", "Automatique" } },
            { "modeMenu", new[] { "Change the mode", "Modifier le mode" } },
            { "vlanMenu", new[] { "Change the VLAN", "Modifier le VLAN" } },
            { "mixed", new[] { "Mixed", "Différents" } },
            { "vlansAll", new[] { "All", "Tous" } },
            { "configUnread", new[] { "The configuration could not be read.\nIt needs enable mode: check the enable password.", "La configuration n'a pas pu être lue.\nIl faut le mode enable : vérifie le mot de passe enable." } },
            { "configEmpty", new[] { "This port has the default configuration.", "Ce port a la configuration par défaut." } },
            { "trunkTitle", new[] { "Change {0}?", "Modifier {0} ?" } },
            { "trunkText", new[] { "This trunk is in use. If your connection to the switch goes through it, you can lose access.", "Ce trunk est utilisé. Si ta connexion au switch passe par lui, tu peux perdre l'accès." } },
            { "allowedOf", new[] { "VLANs allowed on {0}", "VLAN autorisés sur {0}" } },
            { "allowedVlans", new[] { "Allowed VLANs", "VLAN autorisés" } },
            { "allowedHint", new[] { "For example 10,20-25, or all", "Par exemple 10,20-25, ou all" } },
            { "allowedBad", new[] { "Write VLAN numbers like 10,20-25, or all", "Écris des numéros de VLAN comme 10,20-25, ou all" } },
            { "switchFiles", new[] { "Switchsmith switches", "Switchs Switchsmith" } },
            { "exportSwitch", new[] { "Export", "Exporter" } },
            { "exportFolder", new[] { "Export this folder", "Exporter ce dossier" } },
            { "exportSwitches", new[] { "Export the whole list", "Exporter toute la liste" } },
            { "importSwitches", new[] { "Import a list", "Importer une liste" } },
            { "importHere", new[] { "Import switches here", "Importer des switchs ici" } },
            { "exportedSwitches", new[] { "List exported ({0}), without passwords", "Liste exportée ({0}), sans mot de passe" } },
            { "importedSwitches", new[] { "List imported ({0})", "Liste importée ({0})" } },
            { "notSwitchFile", new[] { "{0} is not a list of switches exported from Switchsmith.", "{0} n'est pas une liste de switchs exportée depuis Switchsmith." } },
            { "importSwitchesTitle", new[] { "Import a list ({0})", "Importer une liste ({0})" } },
            { "importSwitchesText", new[] { "Your list is not empty. What should happen to it?", "Ta liste n'est pas vide. Que faut-il en faire ?" } },
            { "importSwitchesInto", new[] { "They go in {0}, which is not empty. What should happen to its content?", "Ils vont dans {0}, qui n'est pas vide. Que faut-il faire de son contenu ?" } },
            { "importAdd", new[] { "Add to the list", "Ajouter à la liste" } },
            { "importAddText", new[] { "Keeps everything you have and adds the content of the file.", "Garde tout ce que tu as et ajoute le contenu du fichier." } },
            { "importReplace", new[] { "Replace everything", "Tout remplacer" } },
            { "importReplaceText", new[] { "Removes all your connections, folders and saved passwords, then loads the file.", "Supprime toutes tes connexions, dossiers et mots de passe enregistrés, puis charge le fichier." } },
            { "importReplaceFolderText", new[] { "Removes the connections, folders and saved passwords inside this folder, then loads the file.", "Supprime les connexions, dossiers et mots de passe enregistrés de ce dossier, puis charge le fichier." } },
            { "sampleGroup", new[] { "Lab", "Labo" } },
            { "sampleWifi", new[] { "Wifi access point, trunk with the Wifi VLAN", "Borne Wifi, trunk avec le VLAN Wifi" } },
            { "sampleVlan", new[] { "Creates a VLAN on the switch", "Crée un VLAN sur le switch" } },
            { "stepCommand", new[] { "{0} ({1} of {2})", "{0} ({1} sur {2})" } },
            { "stepCommands", new[] { "Commands", "Commandes" } },
            { "stoppedAtError", new[] { "Stopped at the first error, nothing was saved to startup.", "Arrêté à la première erreur, rien n'a été enregistré en startup." } },
            { "noWayBack", new[] { "The switch refused a copy of its configuration, so rolling back is not possible.", "Le switch a refusé une copie de sa configuration, le retour en arrière n'est pas possible." } },
            { "restoreConfig", new[] { "Put the configuration back", "Remettre la configuration" } },
            { "restoreVlans", new[] { "Put the VLANs back", "Remettre les VLAN" } },
            { "restoreFailed", new[] { "The switch could not put its configuration back.", "Le switch n'a pas pu remettre sa configuration." } },
            { "restoreTitle", new[] { "Roll back this switch?", "Revenir en arrière sur ce switch ?" } },
            { "restoreText", new[] { "The whole configuration of {0} goes back to how it was before this deployment. Anything changed since then is lost too.", "Toute la configuration de {0} revient à son état d'avant ce déploiement. Ce qui a été changé depuis est perdu aussi." } },
            { "restoreOk", new[] { "{0} is back to its earlier configuration", "{0} a retrouvé sa configuration d'avant" } },
            { "deployOnSwitch", new[] { "Deploy on the switch", "Déployer sur le switch" } },
            { "deployedOn", new[] { "{0} deployed on {1}", "{0} déployé sur {1}" } },
            { "commandsFor", new[] { "Commands for {0}", "Commandes pour {0}" } },
            { "confirmSwitch", new[] { "{0} will be typed on {1}: {2} commands for the whole switch.", "{0} sera tapé sur {1} : {2} commandes pour tout le switch." } },
            { "confirmDanger", new[] { "Careful: \"{0}\" can restart the switch or erase data. Rolling back will not undo it.", "Attention : \"{0}\" peut redémarrer le switch ou effacer des données. Le retour en arrière ne l'annulera pas." } },
            { "answersLegend", new[] { "Click a command to see what the switch answered.", "Clique sur une commande pour voir la réponse du switch." } },
            { "scopePorts", new[] { "Ports", "Ports" } },
            { "scopeSwitch", new[] { "Switch", "Switch" } },
            { "scopeTip", new[] { "Ports: the commands go to each port you pick. Switch: they are typed once, for the whole switch.", "Ports : les commandes vont sur chaque port choisi. Switch : elles sont tapées une fois, pour tout le switch." } },
            { "switchCommandsTitle", new[] { "Switch commands", "Commandes du switch" } },
            { "switchCommandsHint", new[] { "One command per line, typed at the Switch# prompt. Start with configure terminal to change the configuration. Use {{name}} for a value set on the right.", "Une commande par ligne, tapée à l'invite Switch#. Commence par configure terminal pour changer la configuration. Utilise {{nom}} pour une valeur réglée à droite." } },
            { "portInSwitch", new[] { "{{port}} only works in a port template", "{{port}} ne marche que dans un modèle de ports" } },
            { "needConfTitle", new[] { "Add configure terminal?", "Ajouter configure terminal ?" } },
            { "needConfText", new[] { "\"{0}\" only works in configuration mode. Switchsmith can add configure terminal at the start and end at the end.", "\"{0}\" ne marche qu'en mode configuration. Switchsmith peut ajouter configure terminal au début et end à la fin." } },
            { "addThem", new[] { "Add them", "Ajouter" } },
            { "samplePrinter", new[] { "Network printer, named after its port", "Imprimante réseau, nommée d'après son port" } },
        };

        public static string T(string key)
        {
            string[] v;
            if (!texts.TryGetValue(key, out v)) return key;
            return Lang == "fr" ? v[1] : v[0];
        }

        public static string F(string key, params object[] args)
        {
            try { return string.Format(CultureInfo.CurrentCulture, T(key), args); }
            catch (FormatException) { return T(key); }
        }

        public static bool Has(string key) { return texts.ContainsKey(key); }

        public static string StatusText(string status)
        {
            bool fr = Lang == "fr";
            switch (status)
            {
                case "connected": return fr ? "Branché" : "Connected";
                case "notconnect": return fr ? "Rien de branché" : "Nothing plugged in";
                case "disabled": return fr ? "Éteint (shutdown)" : "Shut down";
                case "err-disabled": return fr ? "Bloqué (err-disabled)" : "Blocked (err-disabled)";
                case "inactive": return fr ? "Inactif" : "Inactive";
                default: return status;
            }
        }

        public static string ResultText(string result)
        {
            bool fr = Lang == "fr";
            switch (result)
            {
                case "ok": return fr ? "Appliqué" : "Applied";
                case "warn": return fr ? "À vérifier" : "Check it";
                case "failed": return fr ? "Échec" : "Failed";
                case "running": return fr ? "En cours" : "In progress";
                case "applied": return fr ? "Envoyé" : "Sent";
                case "skipped": return fr ? "Ignoré" : "Skipped";
                case "pending": return fr ? "En attente" : "Waiting";
                default: return result;
            }
        }

        public static string Pretty(string variable)
        {
            string s = variable.Replace('_', ' ').Replace('-', ' ').Trim();
            if (s.Length == 0) return variable;
            s = s.Replace("vlan", "VLAN").Replace("Vlan", "VLAN");
            return char.ToUpper(s[0], CultureInfo.CurrentCulture) + s.Substring(1);
        }

        public static string IconName(string icon)
        {
            bool fr = Lang == "fr";
            switch (icon)
            {
                case "settings_ethernet": return fr ? "Port" : "Port";
                case "wifi": return "Wifi";
                case "call": return fr ? "Téléphone" : "Phone";
                case "computer": return "PC";
                case "print": return fr ? "Imprimante" : "Printer";
                case "videocam": return fr ? "Caméra" : "Camera";
                case "lan": return fr ? "Réseau" : "Network";
                case "hub": return "Hub";
                case "router": return "Switch";
                case "dns": return fr ? "Serveur" : "Server";
                case "security": return fr ? "Sécurité" : "Security";
                case "block": return fr ? "Bloqué" : "Blocked";
                case "power_off": return fr ? "Éteint" : "Off";
                case "sensors": return fr ? "Capteur" : "Sensor";
                case "devices": return fr ? "Appareils" : "Devices";
                case "storage": return fr ? "Stockage" : "Storage";
                default: return icon;
            }
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal delegate void ItemPainter(Graphics g, Rectangle r, object item, bool selected, bool hover);

    internal sealed class ItemList : Painted
    {
        public readonly List<object> Items = new List<object>();
        public Func<object, int> HeightOf;
        public Func<object, bool> Selectable;
        public ItemPainter PaintItem;
        public event EventHandler SelectionChanged;
        public event Action<object> Activated;
        public event Action<object, Point> ContextRequested;
        public event Action<object, Point> ItemClicked;
        public string EmptyTitle, EmptyText;
        public bool EmptyNova = true;
        private int selected = -1, hover = -1;
        private int offset;
        private bool dragging;
        private int dragStart, dragOffset;
        public int Gap = 2;
        public int PadTop = 0;
        public Func<object, bool> CanDrag;
        public event Action<object, object, int> Dropped;
        public Func<object, bool> Holds;
        public Func<object, int> IndentOf;
        public Func<object, object, int, bool> CanDrop;
        public event Action<Point> BackgroundMenu;
        public object DropTarget;
        public int DropWhere;
        private bool overList, atHome;
        private object pressed;
        private Point pressAt = new Point(-1, -1);
        private int pressClicks;
        private bool moving;
        public bool Multi, StartFromSelected;
        public Func<object, bool> Markable;
        public readonly List<object> Marked = new List<object>();
        public event Action MarksChanged;
        private object anchor;
        private bool keepMarks;
        internal static Keys Held;

        public ItemList()
        {
            Cursor = Cursors.Default;
            HeightOf = delegate { return Ui.D(52); };
            Selectable = delegate { return true; };
        }

        public int SelectedIndex
        {
            get { return selected; }
            set
            {
                selected = value;
                EnsureVisible(selected);
                Invalidate();
            }
        }

        private void RaiseMarks()
        {
            Invalidate();
            Action h = MarksChanged;
            if (h != null) h();
        }

        public void ClearMarks()
        {
            anchor = null;
            if (Marked.Count == 0) return;
            Marked.Clear();
            RaiseMarks();
        }

        private bool CanMark(object o) { return Selectable(o) && (Markable == null || Markable(o)); }

        private bool Mark(int h, Keys keys)
        {
            object item = Items[h];
            if (!Multi || (keys & (Keys.Control | Keys.Shift)) == 0 || !CanMark(item)) return false;
            if (Marked.Count == 0)
            {
                object now = StartFromSelected ? SelectedItem : null;
                if (now != null && now != item && CanMark(now)) { Marked.Add(now); anchor = now; }
            }
            int from = anchor == null ? -1 : Items.IndexOf(anchor);
            if ((keys & Keys.Shift) != 0 && from >= 0)
            {
                if ((keys & Keys.Control) == 0) Marked.Clear();
                for (int i = Math.Min(from, h); i <= Math.Max(from, h); i++)
                    if (CanMark(Items[i]) && !Marked.Contains(Items[i])) Marked.Add(Items[i]);
            }
            else
            {
                if (!Marked.Remove(item)) Marked.Add(item);
                anchor = item;
            }
            RaiseMarks();
            return true;
        }

        public void MarkAll()
        {
            Marked.Clear();
            foreach (object o in Items) if (CanMark(o)) Marked.Add(o);
            RaiseMarks();
        }

        public object SelectedItem { get { return selected >= 0 && selected < Items.Count ? Items[selected] : null; } }

        public void SelectItem(object item)
        {
            selected = item == null ? -1 : Items.IndexOf(item);
            Marked.Clear();
            anchor = null;
            EnsureVisible(selected);
            Invalidate();
        }

        public void SetItems(IEnumerable<object> items, object keepSelected)
        {
            Items.Clear();
            Items.AddRange(items);
            if (Marked.Count > 0)
            {
                HashSet<object> here = new HashSet<object>(Items);
                Marked.RemoveAll(delegate(object o) { return !here.Contains(o); });
            }
            selected = keepSelected == null ? -1 : Items.IndexOf(keepSelected);
            Clamp();
            Invalidate();
        }

        public Point PressAt { get { return pressAt; } }

        public int Offset
        {
            get { return offset; }
            set { offset = value; Clamp(); Invalidate(); }
        }

        public int Total
        {
            get
            {
                int t = PadTop;
                foreach (object o in Items) t += HeightOf(o) + D(Gap);
                return moving ? t + D(40) : t;
            }
        }

        private int Max { get { return Math.Max(0, Total - Height); } }

        private void Clamp()
        {
            offset = Math.Max(0, Math.Min(Max, offset));
        }

        private int TopOf(int index)
        {
            int y = PadTop;
            for (int i = 0; i < index; i++) y += HeightOf(Items[i]) + D(Gap);
            return y;
        }

        private void EnsureVisible(int index)
        {
            if (index < 0 || index >= Items.Count) return;
            int y = TopOf(index), h = HeightOf(Items[index]);
            if (y < offset) offset = y;
            else if (y + h > offset + Height) offset = y + h - Height;
            Clamp();
        }

        private int HitTest(Point p)
        {
            int y = PadTop - offset;
            for (int i = 0; i < Items.Count; i++)
            {
                int h = HeightOf(Items[i]);
                if (p.Y >= y && p.Y < y + h) return i;
                y += h + D(Gap);
            }
            return -1;
        }

        private void Aim(Point p)
        {
            DropTarget = null;
            DropWhere = 1;
            atHome = false;
            overList = p.X >= 0 && p.X < Width && p.Y > -D(30) && p.Y < Height + D(30);
            if (!overList) return;
            int at = Math.Max(0, Math.Min(Height - 1, p.Y)), y = PadTop - offset;
            for (int i = 0; i < Items.Count; i++)
            {
                int h = HeightOf(Items[i]) + D(Gap);
                if (at >= y + h) { y += h; continue; }
                bool holds = Holds != null && Holds(Items[i]);
                int edge = holds ? h * 3 / 10 : h / 2;
                DropTarget = Items[i];
                DropWhere = at < y + edge ? -1 : at >= y + h - edge ? 1 : 0;
                if (DropWhere == 1 && holds && i + 1 < Items.Count && IndentOf(Items[i + 1]) > IndentOf(Items[i]))
                {
                    DropTarget = Items[i + 1];
                    DropWhere = -1;
                }
                break;
            }
            atHome = DropTarget == pressed;
            if (CanDrop != null && !CanDrop(pressed, DropTarget, DropWhere)) { overList = false; DropTarget = null; }
        }

        private void PaintDrop(Graphics g, int w)
        {
            Palette p = Theme.P;
            int i = DropTarget == null ? Items.Count - 1 : Items.IndexOf(DropTarget);
            if (i < 0) return;
            int top = TopOf(i) - offset, h = HeightOf(Items[i]);
            if (DropWhere == 0)
            {
                Ui.StrokeRound(g, new RectangleF(D(6) + 0.5f, top + 0.5f, w - D(12) - 1, h - 1), 8 * Sc, p.Orange, 1.6f * Sc);
                return;
            }
            int x = DropTarget == null ? D(12) : IndentOf(DropTarget);
            float r = 3.5f * Sc, y = DropWhere < 0 ? top - D(Gap) / 2f : top + h + D(Gap) / 2f;
            y = Math.Max(r + 1, Math.Min(Height - r - 1, y));
            using (SolidBrush b = new SolidBrush(p.Orange))
            {
                g.FillEllipse(b, x, y - r, 2 * r, 2 * r);
                g.FillRectangle(b, x + r, y - Sc, w - D(12) - x - r, 2 * Sc);
            }
        }

        private bool BarVisible { get { return Max > 0; } }

        private Rectangle Thumb
        {
            get
            {
                if (Max <= 0) return Rectangle.Empty;
                int track = Height - D(8);
                int th = Math.Max(D(30), (int)((long)track * Height / Math.Max(1, Total)));
                int y = D(4) + (int)((long)(track - th) * offset / Max);
                return new Rectangle(Width - D(7), y, D(5), th);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            offset -= e.Delta / 2;
            Clamp();
            int h = HitTest(e.Location);
            hover = h;
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging)
            {
                Rectangle t = Thumb;
                int track = Height - D(8) - t.Height;
                if (track > 0) offset = dragOffset + (int)((long)(e.Y - dragStart) * Max / track);
                Clamp();
                Invalidate();
                return;
            }
            if (pressed != null && !moving && (Math.Abs(e.X - pressAt.X) > D(5) || Math.Abs(e.Y - pressAt.Y) > D(5)) && CanDrag != null && CanDrag(pressed)) moving = true;
            if (moving)
            {
                if (e.Y < D(16)) offset -= D(8);
                else if (e.Y > Height - D(16)) offset += D(8);
                Clamp();
                Aim(e.Location);
                hover = -1;
                Cursor = overList || atHome ? Cursors.SizeAll : Cursors.No;
                Invalidate();
                return;
            }
            int h = HitTest(e.Location);
            if (h >= 0 && !Selectable(Items[h])) h = -1;
            if (h != hover) { hover = h; Invalidate(); }
            Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = -1;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (BarVisible && e.X >= Width - D(10))
            {
                dragging = true;
                dragStart = e.Y;
                dragOffset = offset;
                Capture = true;
                return;
            }
            int h = HitTest(e.Location);
            if (h < 0)
            {
                Action<Point> bg = BackgroundMenu;
                if (bg != null && e.Button == MouseButtons.Right) bg(e.Location);
                return;
            }
            object item = Items[h];
            if (e.Button == MouseButtons.Left && Mark(h, ModifierKeys | Held)) return;
            bool among = Marked.Count > 1 && Marked.Contains(item);
            if (among && e.Button == MouseButtons.Right)
            {
                Action<object, Point> many = ContextRequested;
                if (many != null) many(item, e.Location);
                return;
            }
            if (!among && Marked.Count > 0) { ClearMarks(); selected = -1; }
            keepMarks = among;
            if (e.Button == MouseButtons.Left)
            {
                pressed = item;
                pressAt = e.Location;
                pressClicks = e.Clicks;
                Capture = true;
            }
            if (Selectable(item) && !among)
            {
                if (h != selected)
                {
                    selected = h;
                    Invalidate();
                    EventHandler ev = SelectionChanged;
                    if (ev != null) ev(this, EventArgs.Empty);
                }
            }
            if (e.Button == MouseButtons.Right)
            {
                Action<object, Point> c = ContextRequested;
                if (c != null) c(item, e.Location);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            Capture = false;
            object item = pressed, target = DropTarget;
            int where = DropWhere;
            bool dropped = moving && overList;
            bool click = item != null && !moving && pressClicks == 1;
            pressed = null;
            DropTarget = null;
            moving = overList = false;
            Cursor = Cursors.Default;
            Clamp();
            Invalidate();
            base.OnMouseUp(e);
            bool alone = keepMarks && click;
            keepMarks = false;
            if (dropped && Dropped != null) Dropped(item, target, where);
            else if (alone)
            {
                ClearMarks();
                selected = Items.IndexOf(item);
                EventHandler ev = SelectionChanged;
                if (ev != null) ev(this, EventArgs.Empty);
            }
            else if (click && ItemClicked != null) ItemClicked(item, e.Location);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            int h = HitTest(e.Location);
            if (h < 0 || e.Button != MouseButtons.Left || Marked.Count > 0 || (ModifierKeys & (Keys.Control | Keys.Shift)) != 0) return;
            Action<object> a = Activated;
            if (a != null && Selectable(Items[h])) a(Items[h]);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Up || keyData == Keys.Down || keyData == Keys.Enter || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Multi && e.KeyData == (Keys.Control | Keys.A)) { MarkAll(); e.Handled = true; return; }
            int dir = e.KeyCode == Keys.Up ? -1 : e.KeyCode == Keys.Down ? 1 : 0;
            if (dir != 0)
            {
                pressAt = new Point(-1, -1);
                int i = selected;
                do { i += dir; } while (i >= 0 && i < Items.Count && !Selectable(Items[i]));
                if (i >= 0 && i < Items.Count)
                {
                    ClearMarks();
                    selected = i;
                    EnsureVisible(i);
                    Invalidate();
                    EventHandler ev = SelectionChanged;
                    if (ev != null) ev(this, EventArgs.Empty);
                }
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter && SelectedItem != null && Marked.Count < 2)
            {
                Action<object> a = Activated;
                if (a != null) a(SelectedItem);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Clamp();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            if (Items.Count == 0)
            {
                PaintEmpty(g);
                return;
            }
            int y = PadTop - offset;
            int w = Width - (BarVisible ? D(10) : 0);
            for (int i = 0; i < Items.Count; i++)
            {
                int h = HeightOf(Items[i]);
                if (y + h >= 0 && y <= Height)
                {
                    Rectangle r = new Rectangle(0, y, w, h);
                    PaintItem(g, r, Items[i], Marked.Count > 1 ? Marked.Contains(Items[i]) : i == selected, i == hover);
                }
                y += h + D(Gap);
                if (y > Height) break;
            }
            if (moving && overList) PaintDrop(g, w);
            Rectangle t = Thumb;
            if (!t.IsEmpty) Ui.FillRound(g, t, t.Width / 2f, dragging ? p.Faint : p.Track);
        }

        private void PaintEmpty(Graphics g)
        {
            Palette p = Theme.P;
            if (EmptyTitle == null) return;
            int y = Math.Max(D(16), Height / 2 - D(90));
            if (EmptyNova)
            {
                int s = D(56);
                Icons.NovaBadge(g, new RectangleF((Width - s) / 2f, y, s, s));
                y += s + D(14);
            }
            Ui.Text(g, EmptyTitle, Fonts.Strong(14.5f * Sc), new Rectangle(D(12), y, Width - D(24), D(22)), p.Text, Ui.Center);
            y += D(26);
            if (EmptyText != null)
            {
                Rectangle tr = new Rectangle(D(20), y, Width - D(40), Ui.WrapHeight(EmptyText, Fonts.Body(13f * Sc), Width - D(40)) + D(4));
                TextRenderer.DrawText(g, EmptyText, Fonts.Body(13f * Sc), tr, p.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            }
        }

        public static void Row(Graphics g, Rectangle r, bool selected, bool hover)
        {
            Palette p = Theme.P;
            RectangleF rr = new RectangleF(r.X + Ui.D(6), r.Y, r.Width - Ui.D(12), r.Height);
            if (selected) Ui.FillRound(g, rr, 10 * Ui.Sc, p.OrangeSoft);
            else if (hover) Ui.FillRound(g, rr, 10 * Ui.Sc, p.HoverFill);
            if (selected)
            {
                RectangleF bar = new RectangleF(rr.X, rr.Y + rr.Height * 0.25f, 3 * Ui.Sc, rr.Height * 0.5f);
                Ui.FillRound(g, bar, 1.5f * Ui.Sc, p.Orange);
            }
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class MainForm : Form
    {
        public const int MinW = 1060, MinH = 700;
        public static MainForm Instance;
        private int tab;
        private Pane header;
        private Pane content;
        private Bitmap logo;
        private readonly List<TabPill> pills = new List<TabPill>();
        private Btn maxBtn;
        public SwitchesPage Switches;
        public TemplatesPage Templates;
        public DeployPage Deploy;
        private Control current;
        private readonly Toast toast;
        public readonly RdpDeck Deck;
        private bool building;

        public MainForm(int startTab)
        {
            Instance = this;
            tab = startTab;
            Ui.Sc = DpiAtCursor() / 96f;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            KeyPreview = true;
            Text = "Switchsmith";
            Icon = Icons.MakeIcon(Math.Max(32, Ui.D(32)));
            Settings s = Store.Settings;
            Rectangle work = Screen.FromPoint(Cursor.Position).WorkingArea;
            int w = s.WindowW > 0 ? Math.Max(Ui.D(MinW), s.WindowW) : Math.Min(work.Width - Ui.D(40), Ui.D(1320));
            int h = s.WindowH > 0 ? Math.Max(Ui.D(MinH), s.WindowH) : Math.Min(work.Height - Ui.D(40), Ui.D(840));
            if (w >= work.Width - Ui.D(24) && h >= work.Height - Ui.D(24))
            {
                w = Math.Min(work.Width - Ui.D(80), Ui.D(1320));
                h = Math.Min(work.Height - Ui.D(80), Ui.D(840));
            }
            w = Math.Min(w, work.Width);
            h = Math.Min(h, work.Height);
            Bounds = new Rectangle(work.Left + (work.Width - w) / 2, work.Top + (work.Height - h) / 2, w, h);
            if (s.Maximized) WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(Ui.D(MinW), Ui.D(MinH));
            toast = new Toast();
            Deck = new RdpDeck();
            Controls.Add(Deck);
            Theme.Changed += delegate { if (!IsDisposed) BeginInvoke((Action)Rebuild); };
            Build();
        }

        private static float DpiAtCursor()
        {
            try
            {
                POINT p;
                Native.GetCursorPos(out p);
                IntPtr m = Native.MonitorFromPoint(p, 2);
                uint dx, dy;
                if (Native.GetDpiForMonitor(m, 0, out dx, out dy) == 0) return dx;
            }
            catch { }
            return 96;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x00040000 | 0x00020000 | 0x00010000 | 0x00080000;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyFrame();
        }

        private void ApplyFrame()
        {
            try
            {
                int round = 2;
                Native.DwmSetWindowAttribute(Handle, 33, ref round, 4);
                Color c = Theme.P.Border;
                int colorRef = c.R | (c.G << 8) | (c.B << 16);
                Native.DwmSetWindowAttribute(Handle, 34, ref colorRef, 4);
                int dark = Theme.P.Dark ? 1 : 0;
                Native.DwmSetWindowAttribute(Handle, 20, ref dark, 4);
            }
            catch { }
        }

        private const int ResizeBorder = 6;

        private void KeepTaskbar(IntPtr param)
        {
            WINDOWPOS w = (WINDOWPOS)Marshal.PtrToStructure(param, typeof(WINDOWPOS));
            if ((w.Flags & 1) != 0 || !Native.IsZoomed(Handle)) return;
            POINT middle = new POINT();
            middle.X = w.X + w.Width / 2;
            middle.Y = w.Y + w.Height / 2;
            MONITORINFO mi = new MONITORINFO();
            mi.Size = Marshal.SizeOf(typeof(MONITORINFO));
            if (!Native.GetMonitorInfo(Native.MonitorFromPoint(middle, 2), ref mi)) return;
            w.X = mi.Work.Left;
            w.Y = mi.Work.Top;
            w.Width = mi.Work.Right - mi.Work.Left;
            w.Height = mi.Work.Bottom - mi.Work.Top;
            w.Flags &= ~2u;
            Marshal.StructureToPtr(w, param, false);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_WINDOWPOSCHANGING) KeepTaskbar(m.LParam);
            if (m.Msg == Native.WM_NCCALCSIZE && m.WParam != IntPtr.Zero)
            {
                if (Native.IsZoomed(Handle))
                {
                    NCCALCSIZE_PARAMS nc = (NCCALCSIZE_PARAMS)Marshal.PtrToStructure(m.LParam, typeof(NCCALCSIZE_PARAMS));
                    IntPtr mon = Native.MonitorFromWindow(Handle, 2);
                    MONITORINFO mi = new MONITORINFO();
                    mi.Size = Marshal.SizeOf(typeof(MONITORINFO));
                    if (Native.GetMonitorInfo(mon, ref mi)) nc.R0 = mi.Work;
                    Marshal.StructureToPtr(nc, m.LParam, false);
                }
                m.Result = IntPtr.Zero;
                return;
            }
            if (m.Msg == 0x86)
            {
                m.Result = (IntPtr)1;
                return;
            }
            if (m.Msg == 0x85 || m.Msg == 0xAE || m.Msg == 0xAF)
            {
                m.Result = IntPtr.Zero;
                return;
            }
            if (m.Msg == Native.WM_NCHITTEST)
            {
                base.WndProc(ref m);
                if (Native.IsZoomed(Handle)) return;
                int x = (short)(m.LParam.ToInt32() & 0xFFFF), y = (short)((m.LParam.ToInt32() >> 16) & 0xFFFF);
                Point p = PointToClient(new Point(x, y));
                int b = Ui.D(ResizeBorder);
                bool l = p.X < b, r = p.X >= ClientSize.Width - b, t = p.Y < b, bo = p.Y >= ClientSize.Height - b;
                if (t && l) m.Result = (IntPtr)Native.HTTOPLEFT;
                else if (t && r) m.Result = (IntPtr)Native.HTTOPRIGHT;
                else if (bo && l) m.Result = (IntPtr)Native.HTBOTTOMLEFT;
                else if (bo && r) m.Result = (IntPtr)Native.HTBOTTOMRIGHT;
                else if (l) m.Result = (IntPtr)Native.HTLEFT;
                else if (r) m.Result = (IntPtr)Native.HTRIGHT;
                else if (t) m.Result = (IntPtr)Native.HTTOP;
                else if (bo) m.Result = (IntPtr)Native.HTBOTTOM;
                return;
            }
            if (m.Msg == Native.WM_DPICHANGED)
            {
                float next = (m.WParam.ToInt32() & 0xFFFF) / 96f;
                RECT r = (RECT)Marshal.PtrToStructure(m.LParam, typeof(RECT));
                if (Math.Abs(next - Ui.Sc) > 0.01f)
                {
                    Ui.Sc = next;
                    MinimumSize = new Size(Ui.D(MinW), Ui.D(MinH));
                    Bounds = new Rectangle(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
                    Rebuild();
                }
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (header == null || building) return;
            LayoutShell();
            if (maxBtn != null) { maxBtn.Icon = WindowState == FormWindowState.Maximized ? "filter_none" : "crop_square"; maxBtn.Invalidate(); }
        }

        public void Rebuild()
        {
            if (IsDisposed) return;
            Build();
        }

        public int Tab { get { return tab; } }

        public void SelectTab(int i)
        {
            if (i == tab && current != null) return;
            tab = i;
            toast.Reposition(this);
            for (int k = 0; k < pills.Count; k++) { pills[k].Selected = k == i; pills[k].Invalidate(); }
            ShowPage();
        }

        private void Build()
        {
            building = true;
            SuspendLayout();
            Palette p = Theme.P;
            BackColor = p.Bg;
            string selHost = Switches != null ? Switches.SelectedHostId : null;
            string selSession = Switches != null ? Switches.ActiveSessionHostId : null;
            string selTemplate = Templates != null ? Templates.SelectedId : null;
            DeployState deployState = Deploy != null ? Deploy.CaptureState() : null;
            List<Control> old = new List<Control>();
            foreach (Control c in Controls) old.Add(c);
            foreach (Control c in old) { if (c == Deck) continue; Controls.Remove(c); if (c != toast) c.Dispose(); }
            pills.Clear();
            current = null;
            if (logo != null) logo.Dispose();
            logo = Icons.App(Ui.D(30));

            header = new Pane();
            header.BackColor = p.Bg;
            header.Paint += PaintHeader;
            header.MouseDown += Drag;
            header.DoubleClick += delegate { ToggleMax(); };

            string[] names = { L.T("tabSwitches"), L.T("tabDeploy"), L.T("tabTemplates"), L.T("tabSettings"), L.T("tabAbout") };
            string[] icons = { "dns", "rocket_launch", "layers", "settings", "info" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                TabPill t = new TabPill(names[i], icons[i], i == tab);
                t.Click += delegate { SelectTab(index); };
                header.Controls.Add(t);
                pills.Add(t);
            }
            Btn min = new Btn(null, "minimize", BtnKind.Ghost, delegate { WindowState = FormWindowState.Minimized; }).Small();
            maxBtn = new Btn(null, WindowState == FormWindowState.Maximized ? "filter_none" : "crop_square", BtnKind.Ghost, delegate { ToggleMax(); }).Small();
            Btn close = new Btn(null, "close", BtnKind.Ghost, delegate { Close(); }).Small();
            min.Name = "min"; maxBtn.Name = "max"; close.Name = "close";
            header.Controls.Add(min);
            header.Controls.Add(maxBtn);
            header.Controls.Add(close);

            content = new Pane();
            content.BackColor = p.Bg;

            Controls.Add(content);
            Controls.Add(header);

            if (Switches != null) Switches.Detach();
            Switches = new SwitchesPage(this);
            Templates = new TemplatesPage(this);
            Deploy = new DeployPage(this);
            if (selHost != null) Switches.SelectHost(selHost);
            if (selSession != null) Switches.ShowSessionFor(selSession);
            if (selTemplate != null) Templates.Select(selTemplate);
            if (deployState != null) Deploy.Restore(deployState);
            ResumeLayout();
            building = false;
            LayoutShell();
            ShowPage();
            if (IsHandleCreated) ApplyFrame();
            Controls.Add(toast);
            toast.BringToFront();
            Invalidate(true);
        }

        private void LayoutShell()
        {
            if (header == null) return;
            int hh = Ui.D(64);
            header.Bounds = new Rectangle(0, 0, ClientSize.Width, hh);
            int x = Ui.D(64) + Ui.Measure("Switchsmith", Fonts.Head(18f * Ui.Sc)).Width + Ui.D(22);
            int buttons = Ui.D(14) + 3 * Ui.D(34) + Ui.D(18);
            foreach (TabPill t in pills) t.SetCompact(false);
            int need = 0;
            foreach (TabPill t in pills) need += t.Width + Ui.D(2);
            if (x + need > header.Width - buttons) foreach (TabPill t in pills) t.SetCompact(true);
            foreach (TabPill t in pills)
            {
                t.Location = new Point(x, (hh - t.Height) / 2);
                x = t.Right + Ui.D(2);
            }
            int rx = header.Width - Ui.D(14);
            foreach (string n in new[] { "close", "max", "min" })
            {
                Control c = header.Controls[n];
                if (c == null) continue;
                c.Location = new Point(rx - c.Width, (hh - c.Height) / 2);
                rx = c.Left - Ui.D(2);
            }
            content.Bounds = new Rectangle(0, hh, ClientSize.Width, ClientSize.Height - hh);
            if (current != null) current.Bounds = new Rectangle(0, 0, content.Width, content.Height);
            toast.Reposition(this);
            PlaceDeck();
        }

        public void PlaceDeck()
        {
            if (Deck == null || building || Switches == null) return;
            Session s = tab == 0 && current == Switches ? Switches.ActiveRemote : null;
            Deck.Show(s, s == null ? Rectangle.Empty : Switches.RemoteBounds);
        }

        private void ShowPage()
        {
            Control next;
            switch (tab)
            {
                case 0: next = Switches; break;
                case 1: next = Deploy; break;
                case 2: next = Templates; break;
                case 3: next = new SettingsPage(this); break;
                default: next = new AboutPage(); break;
            }
            if (current == next) return;
            content.SuspendLayout();
            if (current != null)
            {
                content.Controls.Remove(current);
                if (current is SettingsPage || current is AboutPage) current.Dispose();
            }
            current = next;
            current.Bounds = new Rectangle(0, 0, content.Width, content.Height);
            content.Controls.Add(current);
            content.ResumeLayout();
            IPage page = current as IPage;
            PlaceDeck();
            if (page != null) page.Shown();
        }

        private void PaintHeader(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Palette p = Theme.P;
            Icons.Smooth(g);
            g.DrawImage(logo, Ui.D(22), (header.Height - logo.Height) / 2);
            Ui.Text(g, "Switchsmith", Fonts.Head(18f * Ui.Sc), new Rectangle(Ui.D(62), 0, Ui.D(200), header.Height), p.Text, Ui.Left);
            using (Pen pen = new Pen(p.Border, Math.Max(1f, (float)Math.Floor(Ui.Sc))))
                g.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
        }

        private void ToggleMax()
        {
            WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
        }

        private void Drag(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || e.Clicks > 1) return;
            Native.ReleaseCapture();
            Native.SendMessage(Handle, Native.WM_NCLBUTTONDOWN, new IntPtr(Native.HTCAPTION), IntPtr.Zero);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Tab) || keyData == (Keys.Control | Keys.Shift | Keys.Tab))
            {
                int dir = (keyData & Keys.Shift) != 0 ? -1 : 1;
                SelectTab((tab + dir + 5) % 5);
                return true;
            }
            if (keyData >= (Keys.Control | Keys.D1) && keyData <= (Keys.Control | Keys.D5))
            {
                SelectTab((int)(keyData & Keys.KeyCode) - (int)Keys.D1);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public void Notify(string text, string kind)
        {
            toast.Show(this, text, kind);
        }

        public void HideToast()
        {
            toast.Visible = false;
        }

        public static void OpenFolder(string path)
        {
            try
            {
                Directory.CreateDirectory(path);
                Process.Start("explorer.exe", "\"" + path + "\"");
            }
            catch (Exception ex) { Log.Error("Could not open folder: " + ex.Message); }
        }

        public static void OpenFile(string path)
        {
            try { Process.Start("explorer.exe", "/select,\"" + path + "\""); }
            catch (Exception ex) { Log.Error("Could not open file: " + ex.Message); }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            int open = Sessions.OpenCount;
            if (open > 0 && e.CloseReason == CloseReason.UserClosing && !Program.Rendering && !Program.Uninstalling)
            {
                if (!Dialogs.Ask(this, L.T("quitTitle"), open == 1 ? L.T("quitOne") : L.F("quitMany", open), L.T("quit"), L.T("cancel"), "power_off", true))
                {
                    e.Cancel = true;
                    return;
                }
            }
            Settings s = Store.Settings;
            s.Maximized = WindowState == FormWindowState.Maximized;
            if (WindowState == FormWindowState.Normal) { s.WindowW = Width; s.WindowH = Height; }
            if (!Program.Rendering) Store.SaveSettings();
            Hide();
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && logo != null) logo.Dispose();
            base.Dispose(disposing);
        }
    }

    internal interface IPage
    {
        void Shown();
    }

    internal sealed class Toast : Painted
    {
        private string text = "";
        private string kind = "ok";
        private readonly Timer hide;

        public Toast()
        {
            Visible = false;
            Cursor = Cursors.Default;
            hide = new Timer();
            hide.Interval = 4000;
            hide.Tick += delegate { hide.Stop(); Visible = false; };
            Click += delegate { Visible = false; };
        }

        public void Show(Form f, string text, string kind)
        {
            this.text = text;
            this.kind = kind ?? "ok";
            Font ft = Fonts.Strong(13.5f * Sc);
            Width = Math.Min(D(520), Ui.Measure(text, ft).Width + D(70));
            Height = D(48);
            using (System.Drawing.Drawing2D.GraphicsPath path = Icons.Rounded(new RectangleF(0, 0, Width, Height), 12 * Sc))
                Region = new Region(path);
            Reposition(f);
            Visible = true;
            BringToFront();
            Invalidate();
            hide.Stop();
            hide.Start();
        }

        public void Reposition(Form f)
        {
            Location = new Point(f.ClientSize.Width - Width - D(24), f.ClientSize.Height - Height - D(24) - (MainForm.Instance != null && MainForm.Instance.Tab == 1 ? D(64) : 0));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Palette p = Theme.P;
            Color bg = p.Dark ? Theme.C(0x2A3038) : Theme.Charcoal;
            g.Clear(bg);
            Icons.Smooth(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Ui.FillRound(g, r, 12 * Sc, bg);
            Color ic = kind == "error" ? p.Danger : kind == "warn" ? p.Warning : kind == "info" ? Theme.C(0x93BFC4) : p.Success;
            Icons.Draw(g, kind == "error" ? "error" : kind == "warn" ? "warning" : kind == "info" ? "info" : "check_circle", new RectangleF(D(14), 0, D(24), Height), ic, 21 * Sc, true);
            Ui.Text(g, text, Fonts.Strong(13.5f * Sc), new Rectangle(D(46), 0, Width - D(60), Height), Theme.OffWhite, Ui.Left);
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Switchsmith
{
    internal sealed class PortInfo
    {
        public string Name = "";
        public string Description = "";

        public PortInfo() { }
        public PortInfo(string name, string description) { Name = name; Description = description ?? ""; }
    }

    internal sealed class Host
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name = "";
        public string Group = "";
        public string Kind = "ssh";
        public string Address = "";
        public int Port = 22;
        public string Username = "";
        public string Password = "";
        public string Enable = "";
        public bool Legacy;
        public string ComPort = "COM1";
        public int Baud = 9600;
        public string DemoModel = "";
        public bool AutoEnable = true, Compression;
        public bool Raw;
        public string KeyFile = "", Kex = "", Cipher = "", Mac = "", HostKey = "";
        public int Timeout = 12, KeepAlive = 30;
        public int DataBits = 8;
        public string Parity = "none", StopBits = "1", Flow = "none";
        public string RdpSize = "fit", RdpSound = "here";
        public bool RdpFull, RdpClipboard = true, RdpDrives, RdpPrinters, RdpAdmin, RdpNla = true, RdpWarn = true;
        public string Notes = "";
        public List<PortInfo> Ports = new List<PortInfo>();
        public bool PortsAsked;
        public DateTime LastConnected = DateTime.MinValue;

        public string Target
        {
            get
            {
                if (Kind == "serial") return ComPort + " " + Baud.ToString(CultureInfo.InvariantCulture);
                if (Kind == "demo") return L.T("demoTarget");
                return Port == DefaultPort(Kind) && !Raw || Port == 0 ? Address : Address + ":" + Port.ToString(CultureInfo.InvariantCulture);
            }
        }

        public static int DefaultPort(string kind) { return kind == "rdp" ? 3389 : kind == "telnet" ? 23 : 22; }

        public bool IsRdp { get { return Kind == "rdp"; } }

        public JObj ToJson()
        {
            JObj o = new JObj();
            o["id"] = Id; o["name"] = Name; o["group"] = Group; o["kind"] = Kind;
            o["address"] = Address; o["port"] = Port; o["username"] = Username;
            o["password"] = Password; o["enable"] = Enable; o["legacy"] = Legacy;
            o["com"] = ComPort; o["baud"] = Baud; o["demo"] = DemoModel; o["notes"] = Notes;
            o["autoEnable"] = AutoEnable; o["compression"] = Compression; o["keyFile"] = KeyFile;
            o["kex"] = Kex; o["cipher"] = Cipher; o["mac"] = Mac; o["hostKey"] = HostKey;
            o["timeout"] = Timeout; o["keepAlive"] = KeepAlive;
            o["dataBits"] = DataBits; o["parity"] = Parity; o["stopBits"] = StopBits; o["flow"] = Flow;
            if (Kind == "telnet") o["raw"] = Raw;
            if (IsRdp)
            {
                o["rdpSize"] = RdpSize; o["rdpSound"] = RdpSound; o["rdpFull"] = RdpFull; o["rdpClipboard"] = RdpClipboard;
                o["rdpDrives"] = RdpDrives; o["rdpPrinters"] = RdpPrinters; o["rdpAdmin"] = RdpAdmin; o["rdpNla"] = RdpNla; o["rdpWarn"] = RdpWarn;
            }
            o["portsAsked"] = PortsAsked;
            o["lastConnected"] = LastConnected == DateTime.MinValue ? "" : LastConnected.ToString("o", CultureInfo.InvariantCulture);
            List<object> ports = new List<object>();
            foreach (PortInfo p in Ports)
            {
                JObj j = new JObj();
                j["name"] = p.Name;
                j["description"] = p.Description;
                ports.Add(j);
            }
            o["ports"] = ports;
            return o;
        }

        public static Host FromJson(JObj o)
        {
            Host h = new Host();
            h.Load(o);
            return h;
        }

        public void Load(JObj o)
        {
            Host h = this;
            h.Id = o.Str("id", h.Id); h.Name = o.Str("name"); h.Group = o.Str("group"); h.Kind = o.Str("kind", "ssh");
            h.Address = o.Str("address"); h.Port = o.Int("port", DefaultPort(h.Kind)); h.Raw = h.Kind == "telnet" && o.Bool("raw", false); h.Username = o.Str("username");
            h.Password = o.Str("password"); h.Enable = o.Str("enable"); h.Legacy = o.Bool("legacy", false);
            h.ComPort = o.Str("com", "COM1"); h.Baud = o.Int("baud", 9600); h.DemoModel = o.Str("demo"); h.Notes = o.Str("notes");
            h.AutoEnable = o.Bool("autoEnable", true); h.Compression = o.Bool("compression", false); h.KeyFile = o.Str("keyFile");
            h.Kex = o.Str("kex"); h.Cipher = o.Str("cipher"); h.Mac = o.Str("mac"); h.HostKey = o.Str("hostKey");
            h.Timeout = Math.Max(3, Math.Min(120, o.Int("timeout", 12))); h.KeepAlive = Math.Max(0, Math.Min(3600, o.Int("keepAlive", 30)));
            h.DataBits = o.Int("dataBits", 8) == 7 ? 7 : 8; h.Parity = o.Str("parity", "none"); h.StopBits = o.Str("stopBits", "1"); h.Flow = o.Str("flow", "none");
            h.RdpSize = o.Str("rdpSize", "fit"); h.RdpSound = o.Str("rdpSound", "here"); h.RdpFull = o.Bool("rdpFull", false); h.RdpClipboard = o.Bool("rdpClipboard", true);
            h.RdpDrives = o.Bool("rdpDrives", false); h.RdpPrinters = o.Bool("rdpPrinters", false); h.RdpAdmin = o.Bool("rdpAdmin", false);
            h.RdpNla = o.Bool("rdpNla", true); h.RdpWarn = o.Bool("rdpWarn", true);
            h.PortsAsked = o.Bool("portsAsked", false);
            h.LastConnected = o.Date("lastConnected");
            h.Ports = new List<PortInfo>();
            foreach (JObj p in o.Objs("ports")) h.Ports.Add(new PortInfo(p.Str("name"), p.Str("description")));
        }

        public Host Clone()
        {
            return FromJson(Json.ParseObj(Json.Write(ToJson())));
        }

        public PortInfo FindPort(string name)
        {
            foreach (PortInfo p in Ports) if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p;
            return null;
        }
    }

    internal sealed class Template
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name = "";
        public string Description = "";
        public int Color;
        public string Icon = "settings_ethernet";
        public string Body = "";
        public bool ResetFirst;
        public string Method = "both";
        public bool OnePort;
        public bool ForSwitch;
        public Dictionary<string, string> Defaults = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> Ask = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, VarSpec> Specs = new Dictionary<string, VarSpec>(StringComparer.OrdinalIgnoreCase);
        public DateTime Modified = DateTime.Now;

        public JObj ToJson()
        {
            JObj o = new JObj();
            o["id"] = Id; o["name"] = Name; o["description"] = Description; o["color"] = Color; o["icon"] = Icon;
            o["body"] = Body; o["resetFirst"] = ResetFirst;
            JObj d = new JObj();
            foreach (KeyValuePair<string, string> kv in Defaults) d[kv.Key] = kv.Value;
            o["defaults"] = d;
            List<object> ask = new List<object>();
            foreach (string a in Ask) ask.Add(a);
            o["ask"] = ask;
            JObj kinds = new JObj();
            foreach (KeyValuePair<string, VarSpec> kv in Specs) if (!kv.Value.Plain) kinds[kv.Key] = kv.Value.ToJson();
            o["kinds"] = kinds;
            o["method"] = Method;
            o["onePort"] = OnePort;
            o["scope"] = ForSwitch ? "switch" : "port";
            o["modified"] = Modified.ToString("o", CultureInfo.InvariantCulture);
            return o;
        }

        public static Template FromJson(JObj o)
        {
            Template t = new Template();
            t.Id = o.Str("id", t.Id); t.Name = o.Str("name"); t.Description = o.Str("description");
            t.Color = o.Int("color", 0); t.Icon = o.Str("icon", "settings_ethernet"); t.Body = o.Str("body");
            t.ResetFirst = o.Bool("resetFirst", false);
            foreach (KeyValuePair<string, object> kv in o.Obj("defaults")) t.Defaults[kv.Key] = Convert.ToString(kv.Value, CultureInfo.InvariantCulture);
            foreach (string a in o.Strs("ask")) t.Ask.Add(a);
            foreach (KeyValuePair<string, object> kv in o.Obj("kinds"))
            {
                JObj j = kv.Value as JObj;
                if (j != null) t.Specs[kv.Key] = VarSpec.FromJson(j);
            }
            string method = o.Str("method", "both");
            t.Method = method == "range" || method == "single" ? method : "both";
            t.OnePort = o.Bool("onePort", false);
            t.ForSwitch = o.Str("scope") == "switch";
            DateTime m = o.Date("modified");
            if (m != DateTime.MinValue) t.Modified = m;
            return t;
        }

        public Template Clone()
        {
            return FromJson(Json.ParseObj(Json.Write(ToJson())));
        }

        public string ForcedMode
        {
            get
            {
                if (OnePort || Cisco.UsesPort(Body)) return "single";
                return Method == "both" ? null : Method;
            }
        }

        public List<string> AskedVariables
        {
            get { return Cisco.Variables(Body).FindAll(delegate(string v) { return Ask.Contains(v); }); }
        }

        public VarSpec Spec(string name)
        {
            VarSpec s;
            return Specs.TryGetValue(name, out s) ? s : new VarSpec();
        }

        public Dictionary<string, string> Resolve(Dictionary<string, string> values)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(values ?? new Dictionary<string, string>(), StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, VarSpec> kv in Specs)
            {
                string v;
                if (!d.TryGetValue(kv.Key, out v)) continue;
                d[kv.Key] = kv.Value.Format(v);
                if (kv.Value.Kind == "list") d[kv.Key + ".code"] = kv.Value.Code(v);
            }
            return d;
        }

        public string MissingValue(Dictionary<string, string> values)
        {
            foreach (string v in Cisco.Variables(Body))
            {
                string val;
                if (!values.TryGetValue(v, out val) || val.Length == 0) return v;
            }
            return null;
        }

        public List<string> Lines
        {
            get
            {
                List<string> r = new List<string>();
                foreach (string raw in Body.Replace("\r", "").Split('\n'))
                {
                    string s = raw.Trim();
                    if (s.Length == 0 || s.StartsWith("!")) continue;
                    r.Add(s);
                }
                return r;
            }
        }
    }

    internal sealed class VarSpec
    {
        public string Kind = "text";
        public List<string> Choices = new List<string>();
        public int? Min, Max;
        public int Digits;
        public string Hint = "";

        public bool Plain { get { return Kind == "text" && Hint.Length == 0; } }

        public JObj ToJson()
        {
            JObj o = new JObj();
            o["kind"] = Kind;
            if (Hint.Length > 0) o["hint"] = Hint;
            if (Kind == "list") o["choices"] = new List<object>(Choices.ToArray());
            if (Kind == "number")
            {
                if (Min.HasValue) o["min"] = Min.Value;
                if (Max.HasValue) o["max"] = Max.Value;
                o["digits"] = Digits;
            }
            return o;
        }

        public static VarSpec FromJson(JObj o)
        {
            VarSpec s = new VarSpec();
            string k = o.Str("kind", "text");
            s.Kind = k == "list" || k == "number" ? k : "text";
            s.Hint = o.Str("hint").Trim();
            foreach (string c in o.Strs("choices")) if (c.Trim().Length > 0) s.Choices.Add(c.Trim());
            if (o.ContainsKey("min")) s.Min = o.Int("min", 0);
            if (o.ContainsKey("max")) s.Max = o.Int("max", 0);
            s.Digits = Math.Max(0, Math.Min(6, o.Int("digits", 0)));
            return s;
        }

        public VarSpec Clone() { return FromJson(Json.ParseObj(Json.Write(ToJson()))); }

        public static string NameOf(string choice)
        {
            int i = choice.IndexOf('=');
            return (i < 0 ? choice : choice.Substring(0, i)).Trim();
        }

        public static string CodeOf(string choice)
        {
            int i = choice.IndexOf('=');
            return i < 0 ? choice.Trim() : choice.Substring(i + 1).Trim();
        }

        public List<string> Names { get { return Choices.ConvertAll(delegate(string c) { return NameOf(c); }); } }

        private string Find(string value)
        {
            return Choices.Find(delegate(string c) { return string.Equals(NameOf(c), (value ?? "").Trim(), StringComparison.CurrentCultureIgnoreCase); });
        }

        public string Check(string value)
        {
            value = (value ?? "").Trim();
            if (value.Length == 0) return null;
            if (Kind == "list") return Find(value) == null ? L.T("notInList") : null;
            if (Kind != "number") return null;
            int n;
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return L.T("numberNeeded");
            if (Min.HasValue && n < Min.Value) return L.F("numberMin", Min.Value);
            if (Max.HasValue && n > Max.Value) return L.F("numberMax", Max.Value);
            return null;
        }

        public string Range
        {
            get
            {
                if (Min.HasValue && Max.HasValue) return L.F("numberRange", Min.Value, Max.Value);
                if (Min.HasValue) return L.F("numberMin", Min.Value);
                if (Max.HasValue) return L.F("numberMax", Max.Value);
                return "";
            }
        }

        public string Format(string value)
        {
            value = (value ?? "").Trim();
            if (Kind == "list") { string c = Find(value); return c == null ? value : NameOf(c); }
            int n;
            if (Kind != "number" || !int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return value;
            string s = Math.Abs(n).ToString(CultureInfo.InvariantCulture);
            if (Digits > 0) s = s.PadLeft(Digits, '0');
            return n < 0 ? "-" + s : s;
        }

        public string Code(string value)
        {
            string c = Find(value);
            return c == null ? (value ?? "").Trim() : CodeOf(c);
        }
    }

    internal sealed class PortResult
    {
        public string Port = "";
        public string Status = "pending";
        public string Message = "";
        public string Before = "";
        public string After = "";
        public string Label = "";
        public bool Touched, Kept;
    }

    internal sealed class HistoryEntry
    {
        public string Id = Guid.NewGuid().ToString("N");
        public DateTime Time = DateTime.Now;
        public string HostId = "", HostName = "", TemplateName = "", Mode = "range", Kind = "deploy";
        public string Commands = "", Transcript = "", Backup = "", Summary = "";
        public bool WroteMemory;
        public bool Stopped;
        public List<string> VlanErrors = new List<string>();
        public bool Global, CanGoBack;
        public SortedDictionary<int, string> VlansBefore, VlansAfter;
        public List<PortResult> Results = new List<PortResult>();

        public int Count(string status)
        {
            int n = 0;
            foreach (PortResult r in Results) if (r.Status == status) n++;
            return n;
        }

        public string Overall
        {
            get
            {
                if (Results.Count == 0) return Stopped ? "stopped" : "failed";
                int ok = Count("ok"), warn = Count("warn"), fail = Count("failed");
                if (fail == 0 && warn == 0 && ok == Results.Count) return "ok";
                if (ok == 0 && warn == 0) return "failed";
                return "warn";
            }
        }

        public JObj ToJson()
        {
            JObj o = new JObj();
            o["id"] = Id; o["time"] = Time.ToString("o", CultureInfo.InvariantCulture); o["hostId"] = HostId; o["host"] = HostName;
            o["template"] = TemplateName; o["mode"] = Mode; o["kind"] = Kind; o["commands"] = Commands; o["transcript"] = Transcript;
            o["backup"] = Backup; o["summary"] = Summary; o["wroteMemory"] = WroteMemory; o["stopped"] = Stopped;
            List<object> rs = new List<object>();
            foreach (PortResult r in Results)
            {
                JObj j = new JObj();
                j["port"] = r.Port; j["status"] = r.Status; j["message"] = r.Message; j["before"] = r.Before; j["after"] = r.After;
                rs.Add(j);
            }
            o["results"] = rs;
            return o;
        }

        public static HistoryEntry FromJson(JObj o)
        {
            HistoryEntry h = new HistoryEntry();
            h.Id = o.Str("id", h.Id); h.Time = o.Date("time"); h.HostId = o.Str("hostId"); h.HostName = o.Str("host");
            h.TemplateName = o.Str("template"); h.Mode = o.Str("mode", "range"); h.Kind = o.Str("kind", "deploy");
            h.Commands = o.Str("commands"); h.Transcript = o.Str("transcript"); h.Backup = o.Str("backup"); h.Summary = o.Str("summary");
            h.WroteMemory = o.Bool("wroteMemory", false); h.Stopped = o.Bool("stopped", false);
            foreach (JObj j in o.Objs("results"))
            {
                PortResult r = new PortResult();
                r.Port = j.Str("port"); r.Status = j.Str("status", "pending"); r.Message = j.Str("message");
                r.Before = j.Str("before"); r.After = j.Str("after");
                h.Results.Add(r);
            }
            return h;
        }
    }

    internal sealed class Settings
    {
        public string Language = "en";
        public string Theme = "system";
        public string TermTheme = "dark";
        public float TermFontSize = 13f;
        public bool CopyOnSelect = true;
        public bool RightClickPaste = true;
        public bool SessionLogs;
        public bool ConfirmDeploy = true;
        public bool CheckBeforeDeploy = true;
        public bool VerifyAfterDeploy = true;
        public bool WriteMemory = true;
        public bool LabV2;
        public string DefaultMode = "range";
        public string DefaultUser = "";
        public int LineDelay = 0;
        public int WindowW, WindowH;
        public bool Maximized;
        public int SidebarW = 280;

        public JObj ToJson()
        {
            JObj o = new JObj();
            o["language"] = Language; o["theme"] = Theme; o["termTheme"] = TermTheme; o["termFont"] = (double)TermFontSize;
            o["copyOnSelect"] = CopyOnSelect; o["rightClickPaste"] = RightClickPaste; o["sessionLogs"] = SessionLogs;
            o["confirmDeploy"] = ConfirmDeploy; o["checkBeforeDeploy"] = CheckBeforeDeploy;
            o["verifyAfterDeploy"] = VerifyAfterDeploy; o["writeMem"] = WriteMemory; o["labV2"] = LabV2; o["defaultMode"] = DefaultMode;
            o["defaultUser"] = DefaultUser; o["lineDelay"] = LineDelay;
            o["windowW"] = WindowW; o["windowH"] = WindowH; o["maximized"] = Maximized; o["sidebarW"] = SidebarW;
            return o;
        }

        public static Settings FromJson(JObj o)
        {
            Settings s = new Settings();
            if (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr") s.Language = "fr";
            if (o.Count == 0) return s;
            s.Language = o.Str("language", s.Language) == "fr" ? "fr" : "en";
            string t = o.Str("theme", "system");
            s.Theme = t == "light" || t == "dark" ? t : "system";
            string tt = o.Str("termTheme", "dark");
            s.TermTheme = tt == "light" || tt == "theme" ? tt : "dark";
            object fs;
            if (o.TryGetValue("termFont", out fs) && fs is double) s.TermFontSize = (float)Math.Max(10, Math.Min(24, (double)fs));
            s.CopyOnSelect = o.Bool("copyOnSelect", true); s.RightClickPaste = o.Bool("rightClickPaste", true);
            s.ConfirmDeploy = o.Bool("confirmDeploy", true);
            s.CheckBeforeDeploy = o.Bool("checkBeforeDeploy", true);
            s.VerifyAfterDeploy = o.Bool("verifyAfterDeploy", true); s.WriteMemory = o.Bool("writeMem", true); s.LabV2 = o.Bool("labV2", false);
            s.DefaultMode = o.Str("defaultMode", "range") == "single" ? "single" : "range";
            s.DefaultUser = o.Str("defaultUser"); s.LineDelay = Math.Max(0, Math.Min(500, o.Int("lineDelay", 0)));
            s.WindowW = o.Int("windowW", 0); s.WindowH = o.Int("windowH", 0); s.Maximized = o.Bool("maximized", false);
            s.SidebarW = Math.Max(220, Math.Min(480, o.Int("sidebarW", 280)));
            return s;
        }
    }

    internal static class Secret
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("SwitchDeck.v1");
        private static byte[] key;
        private static readonly HashSet<string> warned = new HashSet<string>();

        private static byte[] Key
        {
            get
            {
                if (key != null) return key;
                string path = Path.Combine(Program.DataDir, "key.bin");
                try
                {
                    if (File.Exists(path))
                    {
                        byte[] k = File.ReadAllBytes(path);
                        if (k.Length == 32) { key = k; return key; }
                    }
                    byte[] fresh = new byte[32];
                    using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(fresh);
                    Directory.CreateDirectory(Program.DataDir);
                    File.WriteAllBytes(path, fresh);
                    key = fresh;
                }
                catch (Exception ex)
                {
                    Log.Error("Secret key: " + ex.Message);
                    key = new byte[32];
                }
                return key;
            }
        }

        public static string Protect(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return "";
            try
            {
                using (Aes aes = Aes.Create())
                {
                    aes.Key = Key;
                    aes.GenerateIV();
                    using (ICryptoTransform enc = aes.CreateEncryptor())
                    {
                        byte[] data = Encoding.UTF8.GetBytes(plain);
                        byte[] cipher = enc.TransformFinalBlock(data, 0, data.Length);
                        byte[] all = new byte[16 + cipher.Length];
                        Buffer.BlockCopy(aes.IV, 0, all, 0, 16);
                        Buffer.BlockCopy(cipher, 0, all, 16, cipher.Length);
                        return "aes:" + Convert.ToBase64String(all);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error("Could not protect a secret: " + ex.Message);
                return "";
            }
        }

        public static string Reveal(string stored)
        {
            if (string.IsNullOrEmpty(stored)) return "";
            try
            {
                if (stored.StartsWith("aes:"))
                {
                    byte[] all = Convert.FromBase64String(stored.Substring(4));
                    using (Aes aes = Aes.Create())
                    {
                        aes.Key = Key;
                        byte[] iv = new byte[16];
                        Buffer.BlockCopy(all, 0, iv, 0, 16);
                        aes.IV = iv;
                        using (ICryptoTransform dec = aes.CreateDecryptor())
                            return Encoding.UTF8.GetString(dec.TransformFinalBlock(all, 16, all.Length - 16));
                    }
                }
                if (stored.StartsWith("dpapi:"))
                {
                    byte[] data = ProtectedData.Unprotect(Convert.FromBase64String(stored.Substring(6)), Entropy, DataProtectionScope.CurrentUser);
                    return Encoding.UTF8.GetString(data);
                }
                return stored;
            }
            catch (Exception ex)
            {
                lock (warned)
                    if (warned.Add(stored)) Log.Warn("A saved password could not be read on this computer, type it again in the switch settings (" + ex.Message + ")");
                return "";
            }
        }

        public static bool Readable(string stored)
        {
            return string.IsNullOrEmpty(stored) || Reveal(stored).Length > 0;
        }
    }

    internal static class Store
    {
        public static Settings Settings = new Settings();
        public static readonly List<Host> Hosts = new List<Host>();
        public static readonly List<string> Folders = new List<string>();
        public static readonly Dictionary<string, List<string>> Order = new Dictionary<string, List<string>>(StringComparer.CurrentCultureIgnoreCase);
        public static readonly HashSet<string> Collapsed = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        public static readonly List<Template> Templates = new List<Template>();
        public static readonly List<HistoryEntry> History = new List<HistoryEntry>();
        public static event Action HostsChanged, TemplatesChanged, HistoryChanged;

        private static string FileOf(string name) { return Path.Combine(Program.DataDir, name); }

        public static void Load()
        {
            Settings = Settings.FromJson(Read("settings.json"));
            L.Lang = Settings.Language;
            bool first = !File.Exists(FileOf("hosts.json"));
            Hosts.Clear();
            Folders.Clear();
            Collapsed.Clear();
            Order.Clear();
            JObj saved = Read("hosts.json");
            foreach (JObj o in saved.Objs("hosts")) Hosts.Add(Host.FromJson(o));
            foreach (string f in saved.Strs("folders")) EnsureFolder(f);
            foreach (string f in saved.Strs("collapsed")) Collapsed.Add(f);
            foreach (Host h in Hosts) h.Group = EnsureFolder(h.Group);
            foreach (JObj o in saved.Objs("order")) Order[o.Str("in")] = o.Strs("items");
            Templates.Clear();
            bool firstTemplates = !File.Exists(FileOf("templates.json"));
            foreach (JObj o in Read("templates.json").Objs("templates")) Templates.Add(Template.FromJson(o));
            History.Clear();
            foreach (JObj o in Read("history.json").Objs("entries")) History.Add(HistoryEntry.FromJson(o));
            if (first || !Settings.LabV2) { Settings.LabV2 = true; SaveHosts(); SaveSettings(); }
            else
            {
                bool changed = false;
                foreach (Host h in Hosts)
                {
                    if (h.Password.StartsWith("dpapi:")) { string p = Secret.Reveal(h.Password); if (p.Length > 0) { h.Password = Secret.Protect(p); changed = true; } }
                    if (h.Enable.StartsWith("dpapi:")) { string p = Secret.Reveal(h.Enable); if (p.Length > 0) { h.Enable = Secret.Protect(p); changed = true; } }
                    if (h.Kind == "demo" && Secret.Reveal(h.Password).Length == 0 && Secret.Reveal(h.Enable).Length == 0) { h.Password = Secret.Protect("cisco"); h.Enable = ""; changed = true; }
                }
                if (changed) SaveHosts();
            }
            if (firstTemplates) { Samples.AddTemplates(); SaveTemplates(); }
        }

        public static bool Restored;
        private static DateTime warnedAt;

        private static JObj Parse(string path)
        {
            for (int i = 0; ; i++)
            {
                try
                {
                    JObj o = Json.ParseObj(File.ReadAllText(path, Encoding.UTF8));
                    if (o.Count == 0) throw new FormatException("Empty file");
                    return o;
                }
                catch (IOException) { if (i >= 4) throw; }
                System.Threading.Thread.Sleep(80);
            }
        }

        private static JObj Read(string name)
        {
            string path = FileOf(name), copy = path + ".bak";
            try
            {
                if (File.Exists(path)) return Parse(path);
                if (!File.Exists(copy)) return new JObj();
            }
            catch (Exception ex)
            {
                Log.Error("Could not read " + name + ": " + ex.Message);
                try { File.Copy(path, path + ".broken-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), true); } catch { }
            }
            try
            {
                if (!File.Exists(copy)) return new JObj();
                JObj o = Parse(copy);
                Restored = true;
                Log.Warn("Previous copy of " + name + " used");
                return o;
            }
            catch (Exception ex)
            {
                Log.Error("Could not read the previous copy of " + name + ": " + ex.Message);
                return new JObj();
            }
        }

        private static void Write(string name, object data)
        {
            string path = FileOf(name);
            try
            {
                Directory.CreateDirectory(Program.DataDir);
                string tmp = path + ".tmp";
                string text = Json.Write(data);
                for (int i = 0; ; i++)
                {
                    try
                    {
                        File.WriteAllText(tmp, text, new UTF8Encoding(false));
                        if (File.Exists(path)) File.Replace(tmp, path, path + ".bak", true);
                        else File.Move(tmp, path);
                        return;
                    }
                    catch (Exception ex)
                    {
                        if (i >= 4 || !(ex is IOException || ex is UnauthorizedAccessException)) throw;
                    }
                    System.Threading.Thread.Sleep(60);
                }
            }
            catch (Exception ex)
            {
                Log.Error("Could not save " + name + ": " + ex.Message);
                if ((DateTime.Now - warnedAt).TotalSeconds < 10) return;
                warnedAt = DateTime.Now;
                Sessions.Post(delegate { MainForm.Instance.Notify(L.T("saveFailed"), "error"); });
            }
        }

        public static void SaveSettings() { Write("settings.json", Settings.ToJson()); }

        public static void SaveHosts() { SaveHosts(true); }

        public static void SaveHosts(bool raise)
        {
            JObj o = new JObj();
            List<object> list = new List<object>();
            foreach (Host h in Hosts) list.Add(h.ToJson());
            o["hosts"] = list;
            o["folders"] = Folders.ConvertAll(delegate(string f) { return (object)f; });
            List<object> closed = new List<object>();
            foreach (string f in Collapsed) if (FindFolder(f) != null) closed.Add(f);
            o["collapsed"] = closed;
            List<object> order = new List<object>();
            foreach (string f in new List<string>(Order.Keys))
            {
                if (f.Length > 0 && FindFolder(f) == null) { Order.Remove(f); continue; }
                JObj j = new JObj();
                j["in"] = f;
                j["items"] = Keys(f).ConvertAll(delegate(string k) { return (object)k; });
                order.Add(j);
            }
            if (order.Count > 0) o["order"] = order;
            Write("hosts.json", o);
            Action a = HostsChanged;
            if (raise && a != null) a();
        }

        public static void SaveTemplates()
        {
            JObj o = new JObj();
            List<object> list = new List<object>();
            foreach (Template t in Templates) list.Add(t.ToJson());
            o["templates"] = list;
            Write("templates.json", o);
            Action a = TemplatesChanged;
            if (a != null) a();
        }

        public static void AddHistory(HistoryEntry e)
        {
            History.Insert(0, e);
            while (History.Count > 50) History.RemoveAt(History.Count - 1);
            SaveHistory();
        }

        public static void SaveHistory()
        {
            JObj o = new JObj();
            List<object> list = new List<object>();
            foreach (HistoryEntry e in History) list.Add(e.ToJson());
            o["entries"] = list;
            Write("history.json", o);
            Action a = HistoryChanged;
            if (a != null) a();
        }

        public static Host FindHost(string id)
        {
            foreach (Host h in Hosts) if (h.Id == id) return h;
            return null;
        }

        public static Template FindTemplate(string id)
        {
            foreach (Template t in Templates) if (t.Id == id) return t;
            return null;
        }

        public static void ReplaceHost(Host h)
        {
            for (int i = 0; i < Hosts.Count; i++) if (Hosts[i].Id == h.Id) { Hosts[i] = h; SaveHosts(); return; }
            Hosts.Add(h);
            SaveHosts();
        }

        public static void ReplaceTemplate(Template t)
        {
            for (int i = 0; i < Templates.Count; i++) if (Templates[i].Id == t.Id) { Templates[i] = t; SaveTemplates(); return; }
            Templates.Add(t);
            SaveTemplates();
        }

        public static void KeepCopy(string file)
        {
            string path = Path.Combine(Program.DataDir, file);
            try { if (File.Exists(path)) File.Copy(path, path + ".before-import", true); }
            catch (Exception ex) { Log.Warn("Copy of " + file + ": " + ex.Message); }
        }

        public static string CleanFolder(string name)
        {
            return (name ?? "").Replace('/', '-').Replace('\\', '-').Trim();
        }

        public static string ParentOf(string path)
        {
            int i = (path ?? "").LastIndexOf('/');
            return i < 0 ? "" : path.Substring(0, i);
        }

        public static string LeafOf(string path)
        {
            int i = (path ?? "").LastIndexOf('/');
            return i < 0 ? path ?? "" : path.Substring(i + 1);
        }

        public static string Join(string parent, string name)
        {
            return string.IsNullOrEmpty(parent) ? name : parent + "/" + name;
        }

        public static bool Inside(string path, string folder)
        {
            return string.Equals(path, folder, StringComparison.CurrentCultureIgnoreCase) || path.StartsWith(folder + "/", StringComparison.CurrentCultureIgnoreCase);
        }

        public static string FindFolder(string path)
        {
            foreach (string f in Folders) if (string.Equals(f, path, StringComparison.CurrentCultureIgnoreCase)) return f;
            return null;
        }

        public static string EnsureFolder(string path)
        {
            string built = "";
            foreach (string raw in (path ?? "").Split('/'))
            {
                string part = raw.Trim();
                if (part.Length == 0) continue;
                string next = Join(built, part);
                string known = FindFolder(next);
                if (known == null) { Folders.Add(next); known = next; }
                built = known;
            }
            return built;
        }

        public static List<string> FoldersIn(string parent)
        {
            List<string> r = Folders.FindAll(delegate(string f) { return string.Equals(ParentOf(f), parent, StringComparison.CurrentCultureIgnoreCase); });
            r.Sort(StringComparer.CurrentCultureIgnoreCase);
            return r;
        }

        public static string KeyOf(object item)
        {
            Host h = item as Host;
            return h != null ? h.Id : "/" + LeafOf((string)item);
        }

        private static int Find(List<string> keys, string key)
        {
            return keys.FindIndex(delegate(string k) { return string.Equals(k, key, StringComparison.CurrentCultureIgnoreCase); });
        }

        public static List<object> Level(string parent)
        {
            List<object> r = new List<object>();
            foreach (string f in FoldersIn(parent)) r.Add(f);
            List<Host> hosts = Hosts.FindAll(delegate(Host h) { return string.Equals(h.Group, parent, StringComparison.CurrentCultureIgnoreCase); });
            hosts.Sort(delegate(Host a, Host b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            foreach (Host h in hosts) r.Add(h);
            List<string> order;
            if (!Order.TryGetValue(parent, out order)) return r;
            Dictionary<string, object> left = new Dictionary<string, object>(StringComparer.CurrentCultureIgnoreCase);
            foreach (object o in r) left[KeyOf(o)] = o;
            List<object> placed = new List<object>();
            foreach (string k in order)
            {
                object o;
                if (!left.TryGetValue(k, out o)) continue;
                placed.Add(o);
                left.Remove(k);
            }
            foreach (object o in r) if (left.ContainsKey(KeyOf(o))) placed.Add(o);
            return placed;
        }

        public static List<string> Keys(string parent) { return Level(parent).ConvertAll<string>(KeyOf); }

        public static void Place(string parent, List<string> keys, string beside, bool after)
        {
            List<string> now = Keys(parent), next = new List<string>();
            int at = beside == null ? -1 : Find(now, beside);
            at = at < 0 ? now.Count : after ? at + 1 : at;
            for (int i = 0; i <= now.Count; i++)
            {
                if (i == at) next.AddRange(keys);
                if (i < now.Count && Find(keys, now[i]) < 0) next.Add(now[i]);
            }
            Order[parent] = next;
        }

        private static void RenameOrder(string path, string target)
        {
            List<string> beside;
            if (Order.TryGetValue(ParentOf(path), out beside))
            {
                int i = Find(beside, KeyOf(path));
                if (i >= 0 && string.Equals(ParentOf(path), ParentOf(target), StringComparison.CurrentCultureIgnoreCase)) beside[i] = KeyOf(target);
                else if (i >= 0) beside.RemoveAt(i);
            }
            foreach (string f in new List<string>(Order.Keys))
            {
                if (f.Length == 0 || !Inside(f, path)) continue;
                List<string> items = Order[f];
                Order.Remove(f);
                Order[target + f.Substring(path.Length)] = items;
            }
        }

        public static bool RenameFolder(string path, string target)
        {
            if (path == target) return true;
            if (Inside(target, path) && !string.Equals(target, path, StringComparison.CurrentCultureIgnoreCase)) return false;
            string clash = FindFolder(target);
            if (clash != null && !string.Equals(clash, path, StringComparison.CurrentCultureIgnoreCase)) return false;
            RenameOrder(path, target);
            for (int i = 0; i < Folders.Count; i++) if (Inside(Folders[i], path)) Folders[i] = target + Folders[i].Substring(path.Length);
            foreach (Host h in Hosts) if (h.Group.Length > 0 && Inside(h.Group, path)) h.Group = target + h.Group.Substring(path.Length);
            foreach (string c in new List<string>(Collapsed)) if (Inside(c, path)) { Collapsed.Remove(c); Collapsed.Add(target + c.Substring(path.Length)); }
            return true;
        }

        public static void DeleteFolder(string path)
        {
            string parent = ParentOf(path);
            List<object> inside = Level(path);
            List<string> beside, moved = new List<string>();
            bool arranged = Order.TryGetValue(parent, out beside);
            string key = KeyOf(path);
            int at = arranged ? Find(beside, key) : -1;
            string before = at > 0 ? beside[at - 1] : null;
            if (at >= 0) beside.RemoveAt(at);
            Order.Remove(path);
            Folders.RemoveAll(delegate(string f) { return string.Equals(f, path, StringComparison.CurrentCultureIgnoreCase); });
            Collapsed.Remove(path);
            foreach (object item in inside)
            {
                string child = item as string;
                if (child == null) { ((Host)item).Group = parent; moved.Add(KeyOf(item)); continue; }
                string name = LeafOf(child), target = Join(parent, name);
                int n = 2;
                while (FindFolder(target) != null) target = Join(parent, name + " " + n++);
                RenameFolder(child, target);
                moved.Add(KeyOf(target));
            }
            if (!arranged || at < 0 || moved.Count == 0) return;
            if (before != null) { Place(parent, moved, before, true); return; }
            List<string> rest = Keys(parent).FindAll(delegate(string k) { return Find(moved, k) < 0; });
            Place(parent, moved, rest.Count > 0 ? rest[0] : null, false);
        }

        public static string SafeName(string s)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in s) sb.Append(Array.IndexOf(Path.GetInvalidFileNameChars(), c) >= 0 || c == ' ' ? '_' : c);
            string r = sb.ToString().Trim('_');
            return r.Length == 0 ? "switch" : r;
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class MoveForm : DialogForm
    {
        private readonly Dropdown pick;

        public string Folder { get { return pick.Value as string ?? ""; } }

        public MoveForm(List<Host> hosts) : base(hosts.Count == 1 ? L.F("moveOneTitle", hosts[0].Name) : L.F("moveManyTitle", hosts.Count), "folder_open", 460, 246)
        {
            AddLabel(Body, L.T("fieldFolder"), Ui.D(24), Ui.D(20), Ui.D(412), false);
            pick = new Dropdown();
            pick.Bounds = new Rectangle(Ui.D(24), Ui.D(46), Ui.D(412), Ui.D(40));
            pick.Items.Add(new DropItem(L.T("noFolder"), ""));
            List<string> paths = new List<string>(Store.Folders);
            paths.Sort(StringComparer.CurrentCultureIgnoreCase);
            foreach (string path in paths) pick.Items.Add(new DropItem(path.Replace("/", " / "), path) { Icon = "folder" });
            string now = hosts[0].Group;
            bool same = hosts.TrueForAll(delegate(Host h) { return h.Group == now; });
            pick.SelectValue(same ? now : "");
            if (pick.SelectedIndex < 0) pick.SelectedIndex = 0;
            Body.Controls.Add(pick);
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            AddButton(L.T("moveWord"), null, BtnKind.Primary, DialogResult.OK);
        }
    }
}
'@,
@'
using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Switchsmith
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    internal struct COORD
    {
        public short X, Y;
        public COORD(short x, short y) { X = x; Y = y; }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct STARTUPINFO
    {
        public int cb;
        public string lpReserved, lpDesktop, lpTitle;
        public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
        public short wShowWindow, cbReserved2;
        public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct STARTUPINFOEX
    {
        public STARTUPINFO StartupInfo;
        public IntPtr lpAttributeList;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PROCESS_INFORMATION
    {
        public IntPtr hProcess, hThread;
        public int dwProcessId, dwThreadId;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct MONITORINFO
    {
        public int Size;
        public RECT Monitor;
        public RECT Work;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MINMAXINFO
    {
        public POINT Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct WINDOWPOS
    {
        public IntPtr Window, After;
        public int X, Y, Width, Height;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NCCALCSIZE_PARAMS
    {
        public RECT R0, R1, R2;
        public IntPtr Pos;
    }

    internal static class Native
    {
        public const int WM_NCLBUTTONDOWN = 0xA1, HTCAPTION = 2, WM_DPICHANGED = 0x2E0, WM_NCHITTEST = 0x84, WM_NCCALCSIZE = 0x83;
        public const int WM_GETMINMAXINFO = 0x24, WM_SETREDRAW = 0x0B, WM_SYSCOMMAND = 0x112, WM_WINDOWPOSCHANGING = 0x46;
        public const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14, HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17, HTCLIENT = 1;
        public const uint EXTENDED_STARTUPINFO_PRESENT = 0x00080000, CREATE_UNICODE_ENVIRONMENT = 0x400;
        public static readonly IntPtr PROC_THREAD_ATTRIBUTE_PSEUDOCONSOLE = new IntPtr(0x00020016);

        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int processId);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hwnd, int cmd);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT p, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("shcore.dll")] public static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] public static extern int SetWindowTheme(IntPtr hwnd, string app, string idList);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] public static extern int AddFontResourceEx(string file, uint flags, IntPtr reserved);
        [DllImport("user32.dll")] public static extern int GetCaretBlinkTime();
        [DllImport("user32.dll")] public static extern bool MessageBeep(uint type);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern int CreatePseudoConsole(COORD size, SafeFileHandle input, SafeFileHandle output, uint flags, out IntPtr pc);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern int ResizePseudoConsole(IntPtr pc, COORD size);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern void ClosePseudoConsole(IntPtr pc);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CreatePipe(out SafeFileHandle read, out SafeFileHandle write, IntPtr attributes, int size);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool InitializeProcThreadAttributeList(IntPtr list, int count, int flags, ref IntPtr size);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool UpdateProcThreadAttribute(IntPtr list, uint flags, IntPtr attribute, IntPtr value, IntPtr size, IntPtr previous, IntPtr returnSize);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern void DeleteProcThreadAttributeList(IntPtr list);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool CreateProcess(string app, string cmd, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr env, string dir, ref STARTUPINFOEX si, out PROCESS_INFORMATION pi);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool TerminateProcess(IntPtr h, uint code);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern uint WaitForSingleObject(IntPtr h, uint ms);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GetExitCodeProcess(IntPtr h, out uint code);

        public static void SetRedraw(IntPtr hwnd, bool on)
        {
            SendMessage(hwnd, WM_SETREDRAW, new IntPtr(on ? 1 : 0), IntPtr.Zero);
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class ValuesPane : ScrollPanel
    {
        private readonly List<KeyValuePair<string, Control>> fields = new List<KeyValuePair<string, Control>>();
        private readonly List<Label> labels = new List<Label>();
        private Template template;
        public event EventHandler Submit;

        public ValuesPane()
        {
            BackColor = Theme.P.Surface;
        }

        public static int Needed(int count) { return count * Ui.D(74); }

        public int Count { get { return fields.Count; } }

        public void Load(Template t, Dictionary<string, string> values)
        {
            foreach (Label l in labels) { Content.Controls.Remove(l); l.Dispose(); }
            foreach (KeyValuePair<string, Control> kv in fields) { Content.Controls.Remove(kv.Value); kv.Value.Dispose(); }
            labels.Clear();
            fields.Clear();
            template = t;
            if (t != null)
            {
                foreach (string v in t.AskedVariables)
                {
                    string text;
                    if (!values.TryGetValue(v, out text)) text = "";
                    VarSpec spec = t.Spec(v);
                    Label l = Ui.Label(Caption(v, spec), Fonts.Strong(13f * Ui.Sc), Theme.P.Text);
                    Control c;
                    if (spec.Kind == "list")
                    {
                        Dropdown d = new Dropdown();
                        foreach (string n in spec.Names) d.Items.Add(new DropItem(n, n));
                        d.SelectValue(spec.Format(text));
                        d.Placeholder = spec.Hint;
                        if (d.SelectedIndex < 0 && d.Items.Count > 0 && spec.Hint.Length == 0) d.SelectedIndex = 0;
                        c = d;
                    }
                    else
                    {
                        TextField f = new TextField(text, spec.Hint.Length > 0 ? spec.Hint : null, spec.Kind == "number" ? "numbers" : null, false, true);
                        f.Submit += delegate { EventHandler h = Submit; if (h != null) h(this, EventArgs.Empty); };
                        c = f;
                    }
                    Content.Controls.Add(l);
                    Content.Controls.Add(c);
                    labels.Add(l);
                    fields.Add(new KeyValuePair<string, Control>(v, c));
                }
            }
            Lay();
        }

        private static string Caption(string v, VarSpec spec)
        {
            string range = spec.Kind == "number" ? spec.Range : "";
            return range.Length > 0 ? L.Pretty(v) + "   " + range : L.Pretty(v);
        }

        private void Lay()
        {
            int need = Needed(fields.Count);
            int w = Width - (need > Height ? Ui.D(16) : 0);
            for (int i = 0; i < fields.Count; i++)
            {
                labels[i].AutoSize = false;
                labels[i].AutoEllipsis = true;
                labels[i].Bounds = new Rectangle(0, i * Ui.D(74), w, Ui.D(22));
                fields[i].Value.Bounds = new Rectangle(0, i * Ui.D(74) + Ui.D(24), w, Ui.D(40));
            }
            SetContentHeight(need);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (fields != null && fields.Count > 0) Lay();
        }

        public bool Read(Dictionary<string, string> into)
        {
            Control bad = null;
            for (int i = 0; i < fields.Count; i++)
            {
                KeyValuePair<string, Control> kv = fields[i];
                VarSpec spec = template.Spec(kv.Key);
                Dropdown d = kv.Value as Dropdown;
                TextField f = kv.Value as TextField;
                string v = d != null ? (d.Value as string ?? "") : f.Text.Trim();
                string problem = v.Length == 0 ? L.T("valueNeeded") : spec.Check(v);
                labels[i].Text = problem == null ? Caption(kv.Key, spec) : L.Pretty(kv.Key) + "   " + problem;
                labels[i].ForeColor = problem == null ? Theme.P.Text : Theme.P.Danger;
                if (f != null) { f.Error = problem != null; f.Invalidate(); }
                if (problem != null && bad == null) bad = kv.Value;
                into[kv.Key] = v;
            }
            if (bad is TextField) ((TextField)bad).Box.Focus();
            else if (bad != null) bad.Focus();
            return bad == null;
        }

        public void FocusFirst()
        {
            if (fields.Count == 0) return;
            TextField f = fields[0].Value as TextField;
            if (f == null) { fields[0].Value.Focus(); return; }
            f.Box.Focus();
            f.Box.SelectAll();
        }
    }

    internal sealed class VarForm : DialogForm
    {
        private readonly Segmented kind, digits;
        private readonly CodeBox choices;
        private readonly TextField min, max, hint;
        private readonly Label choicesHint, minLabel, maxLabel, digitsLabel, digitsHint, problem;
        public VarSpec Spec;

        public VarForm(string name, VarSpec s) : base(L.F("varTitle", L.Pretty(name)), "tune", 520, 460)
        {
            int x = Ui.D(24), w = Ui.D(472);
            AddLabel(Body, L.T("varKind"), x, Ui.D(18), w, true);
            kind = new Segmented(new[] { L.T("kindText"), L.T("kindList"), L.T("kindNumber") }, new[] { "edit", "list", "numbers" }, s.Kind == "list" ? 1 : s.Kind == "number" ? 2 : 0);
            kind.Location = new Point(x, Ui.D(44));
            kind.Changed += delegate { ShowKind(); };
            Body.Controls.Add(kind);
            AddLabel(Body, L.T("varHint"), x, Ui.D(96), w, true);
            hint = new TextField(s.Hint, L.T("phVarHint"), null, false, false);
            hint.Bounds = new Rectangle(x, Ui.D(122), w, Ui.D(40));
            Body.Controls.Add(hint);
            int y = Ui.D(182);
            choicesHint = AddLabel(Body, L.F("varChoices", name), x, y, w, false);
            choices = new CodeBox(string.Join("\n", s.Choices.ToArray()), false);
            choices.Highlight = false;
            choices.Bounds = new Rectangle(x, choicesHint.Bottom + Ui.D(8), w, Ui.D(150));
            Body.Controls.Add(choices);
            minLabel = AddLabel(Body, L.T("varMin"), x, y, Ui.D(140), true);
            min = new TextField(s.Min.HasValue ? s.Min.Value.ToString() : "", L.T("phNone"), null, false, true);
            min.Bounds = new Rectangle(x, y + Ui.D(26), Ui.D(140), Ui.D(40));
            Body.Controls.Add(min);
            maxLabel = AddLabel(Body, L.T("varMax"), x + Ui.D(156), y, Ui.D(140), true);
            max = new TextField(s.Max.HasValue ? s.Max.Value.ToString() : "", L.T("phNone"), null, false, true);
            max.Bounds = new Rectangle(x + Ui.D(156), y + Ui.D(26), Ui.D(140), Ui.D(40));
            Body.Controls.Add(max);
            digitsLabel = AddLabel(Body, L.T("varDigits"), x, y + Ui.D(86), w, true);
            digits = new Segmented(new[] { L.T("digitsAny"), "2", "3", "4" }, Math.Max(0, Math.Min(3, s.Digits - 1)));
            digits.Location = new Point(x, y + Ui.D(112));
            Body.Controls.Add(digits);
            digitsHint = AddLabel(Body, L.T("varDigitsHint"), x, digits.Bottom + Ui.D(8), w, false);
            problem = AddLabel(Body, "", x, choices.Bottom + Ui.D(10), w, false);
            problem.ForeColor = Theme.P.Danger;
            Height = HeaderH + FooterH + problem.Bottom + Ui.D(14);
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            AddButton(L.T("save"), "check", BtnKind.Primary, delegate { Accept(); });
            ShowKind();
        }

        private void ShowKind()
        {
            bool list = kind.SelectedIndex == 1, number = kind.SelectedIndex == 2;
            choicesHint.Visible = choices.Visible = list;
            foreach (Control c in new Control[] { minLabel, min, maxLabel, max, digitsLabel, digits, digitsHint }) c.Visible = number;
            problem.Text = "";
            Height = HeaderH + FooterH + (list || number ? problem.Bottom + Ui.D(14) : hint.Bottom + Ui.D(24));
        }

        private bool Whole(TextField f, out int? value)
        {
            value = null;
            string t = f.Text.Trim();
            if (t.Length == 0) return true;
            int n;
            if (!int.TryParse(t, out n)) { f.Error = true; f.Invalidate(); return false; }
            value = n;
            return true;
        }

        private void Accept()
        {
            VarSpec s = new VarSpec();
            s.Hint = hint.Text.Trim();
            s.Kind = kind.SelectedIndex == 1 ? "list" : kind.SelectedIndex == 2 ? "number" : "text";
            if (s.Kind == "list")
            {
                foreach (string l in choices.Text.Replace("\r", "").Split('\n'))
                    if (VarSpec.NameOf(l).Length > 0 && !s.Names.Contains(VarSpec.NameOf(l))) s.Choices.Add(l.Trim());
                if (s.Choices.Count == 0) { problem.Text = L.T("varNoChoices"); return; }
            }
            if (s.Kind == "number")
            {
                int? a, b;
                if (!Whole(min, out a) || !Whole(max, out b)) { problem.Text = L.T("numberNeeded"); return; }
                if (a.HasValue && b.HasValue && a.Value > b.Value) { problem.Text = L.T("varBadRange"); return; }
                s.Min = a;
                s.Max = b;
                s.Digits = digits.SelectedIndex == 0 ? 0 : digits.SelectedIndex + 1;
            }
            Spec = s;
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    internal sealed class ValuesForm : DialogForm
    {
        private readonly ValuesPane pane;
        public readonly Dictionary<string, string> Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public ValuesForm(Template t, Dictionary<string, string> values)
            : base(t.Name, t.Icon, 480, 230)
        {
            int asked = t.AskedVariables.Count;
            Label hint = AddLabel(Body, L.T("askText"), Ui.D(24), Ui.D(18), Ui.D(432), false);
            int body = Math.Min(ValuesPane.Needed(asked), Ui.D(74 * 5));
            pane = new ValuesPane();
            pane.Bounds = new Rectangle(Ui.D(24), hint.Bottom + Ui.D(14), Ui.D(432), body);
            pane.Load(t, values);
            pane.Submit += delegate { Accept(); };
            Body.Controls.Add(pane);
            Height = HeaderH + FooterH + pane.Bottom + Ui.D(10);
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            AddButton(L.T("continue"), "chevron_right", BtnKind.Primary, delegate { Accept(); });
        }

        private void Accept()
        {
            if (!pane.Read(Values)) return;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            pane.FocusFirst();
        }
    }

    internal sealed class QuickDeployForm : DialogForm
    {
        private readonly List<string> ports;
        private readonly Dropdown pick;
        private readonly Label info;
        private readonly ValuesPane pane;
        private readonly Btn go, cmds;
        private readonly Host host;
        public Template Template;
        public readonly Dictionary<string, string> Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public QuickDeployForm(Host host, List<string> ports)
            : base(ports.Count == 1 ? L.F("deployOn", ports[0]) : L.F("deployTo", ports.Count), "rocket_launch", 520, 520)
        {
            this.ports = ports;
            this.host = host;
            int x = Ui.D(24), w = Ui.D(472);
            Label l = Ui.Label(L.T("fieldTemplate"), Fonts.Strong(13f * Ui.Sc), Theme.P.Text);
            l.Location = new Point(x, Ui.D(20));
            Body.Controls.Add(l);
            pick = new Dropdown();
            pick.Placeholder = L.T("pickTemplate");
            pick.Bounds = new Rectangle(x, Ui.D(44), w, Ui.D(40));
            List<Template> all = Store.Templates.FindAll(delegate(Template any) { return !any.ForSwitch; });
            all.Sort(delegate(Template a, Template b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            foreach (Template t in all)
                pick.Items.Add(new DropItem(t.Name, t.Id) { Dot = Theme.Accents[Math.Max(0, Math.Min(Theme.Accents.Length - 1, t.Color))] });
            pick.Changed += delegate { Choose(Store.FindTemplate(pick.Value as string)); };
            Body.Controls.Add(pick);
            info = Ui.Label("", Fonts.Body(12.5f * Ui.Sc), Theme.P.Muted);
            info.AutoSize = false;
            info.Bounds = new Rectangle(x, Ui.D(92), w, Ui.D(40));
            Body.Controls.Add(info);
            pane = new ValuesPane();
            pane.Bounds = new Rectangle(x, Ui.D(140), w, Ui.D(520) - HeaderH - FooterH - Ui.D(150));
            pane.Submit += delegate { Accept(); };
            Body.Controls.Add(pane);
            cmds = AddButton(L.T("showCommands"), "code", BtnKind.Ghost, delegate { ShowCommands(); });
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            go = AddButton(L.T("deploy"), "rocket_launch", BtnKind.Primary, delegate { Accept(); });
            Template first = all.Find(delegate(Template t) { return Fits(t); }) ?? (all.Count > 0 ? all[0] : null);
            pick.SelectValue(first == null ? null : first.Id);
            Choose(first);
        }

        private bool Ready() { return go.Enabled && Template != null && pane.Read(Values); }

        private void ShowCommands()
        {
            if (!Ready()) return;
            using (CommandsForm f = new CommandsForm(string.Join("\n", MainForm.Instance.Deploy.Preview(host, ports, Template, Values).Script().ToArray()))) f.ShowDialog(this);
        }

        private bool Fits(Template t) { return !t.OnePort || ports.Count == 1; }

        private void Choose(Template t)
        {
            Template = t;
            Values.Clear();
            if (t != null) foreach (KeyValuePair<string, string> kv in t.Defaults) Values[kv.Key] = kv.Value.Trim();
            pane.Load(t, Values);
            string text = t == null ? L.T("noTemplatesText") : t.Description.Length > 0 ? t.Description : L.F("linesCount", t.Lines.Count);
            bool ok = t != null;
            if (t != null && !Fits(t)) { text = L.T("onePortOnly"); ok = false; }
            else if (t != null)
            {
                string missing = t.MissingValue(Values);
                if (missing != null && !t.Ask.Contains(missing)) { text = L.F("missingValueText", missing, t.Name); ok = false; }
            }
            info.Text = text;
            info.ForeColor = ok || t == null ? Theme.P.Muted : Theme.P.Danger;
            go.Enabled = cmds.Enabled = ok;
            int rows = t == null ? 0 : t.AskedVariables.Count;
            pane.Height = Math.Min(4 * Ui.D(74), ValuesPane.Needed(rows));
            pane.Visible = rows > 0;
            Height = HeaderH + FooterH + (rows > 0 ? pane.Bottom + Ui.D(8) : Ui.D(150));
        }

        private void Accept()
        {
            if (!Ready()) return;
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            pane.FocusFirst();
        }
    }

    internal sealed class BackupForm : DialogForm
    {
        public string Choice;

        public BackupForm(Host h) : base(L.F("backupOf", h.Name), "backup", 620, 410)
        {
            AddLabel(Body, L.T("backupText"), Ui.D(24), Ui.D(20), Ui.D(572), false);
            int y = Ui.D(78);
            int w = (Ui.D(572) - Ui.D(16)) / 2;
            Add("ports", "settings_ethernet", L.T("backupPorts"), L.T("backupPortsText"), new Rectangle(Ui.D(24), y, w, Ui.D(176)), true);
            Add("full", "description", L.T("backupFull"), L.T("backupFullText"), new Rectangle(Ui.D(24) + w + Ui.D(16), y, w, Ui.D(176)), false);
            AddButton(L.T("cancel"), null, BtnKind.Ghost, DialogResult.Cancel);
        }

        private void Add(string key, string icon, string title, string text, Rectangle r, bool primary)
        {
            OptionCard c = new OptionCard(icon, title, text, primary);
            c.Bounds = r;
            c.Click += delegate { Choice = key; DialogResult = DialogResult.OK; Close(); };
            Body.Controls.Add(c);
        }
    }

    internal sealed class ImportForm : DialogForm
    {
        private readonly Host host;
        private readonly ConfigFile file;
        private readonly ConfigDiff diff;
        private readonly Faceplate plate;
        private readonly Check vlans;
        private readonly Btn go;

        public ImportForm(Host host, ConfigFile file, ConfigDiff diff, List<PortStatus> status)
            : base(L.F("importOn", host.Name), "download", 760, 620)
        {
            this.host = host;
            this.file = file;
            this.diff = diff;
            Palette p = Theme.P;
            int x = Ui.D(24), w = Ui.D(712), y = Ui.D(18);
            if (file.Host.Length > 0)
                y = AddLabel(Body, L.F("importFrom", file.Host, file.Date), x, y, w, false).Bottom + Ui.D(10);
            if (diff.Missing.Count > 0)
            {
                bool none = diff.Same.Count == 0 && diff.Changed.Count == 0;
                Label miss = AddLabel(Body, none ? L.T("importNoMatch") : L.F("importMissing", diff.Missing.Count, Short(diff.Missing)), x, y, w, false);
                miss.ForeColor = p.Danger;
                miss.Name = "missing";
                y = miss.Bottom + Ui.D(10);
            }
            if (diff.Same.Count > 0)
                y = AddLabel(Body, L.F("importSame", diff.Same.Count), x, y, w, false).Bottom + Ui.D(10);

            Dictionary<string, PortStatus> now = new Dictionary<string, PortStatus>(StringComparer.OrdinalIgnoreCase);
            foreach (PortStatus s in status) now[s.Port] = s;
            List<string> uplinks = diff.Changed.FindAll(delegate(string n)
            {
                PortStatus s;
                return now.TryGetValue(n, out s) && s.Status == "connected" && (s.Vlan == "trunk" || s.Vlan == "routed" || n.StartsWith("Po"));
            });

            plate = new Faceplate();
            plate.ShowStatus = true;
            plate.Status = now;
            plate.SetPorts(diff.Changed.ConvertAll(delegate(string n) { return new PortInfo(n, ""); }));
            plate.SetSelection(diff.Changed.FindAll(delegate(string n) { return !uplinks.Contains(n); }));
            plate.SelectionChanged += delegate { Update2(); };
            vlans = new Check(diff.Vlans.Count == 0 ? L.T("importVlansSame") : L.F("importVlans", diff.Vlans.Count), diff.Vlans.Count > 0);
            vlans.Changed += delegate { Update2(); };

            int bottom = Ui.D(620) - HeaderH - FooterH - Ui.D(16);
            if (diff.Vlans.Count > 0)
            {
                List<string> ids = new List<string>();
                foreach (int v in diff.Vlans.Keys) ids.Add(v.ToString());
                vlans.Location = new Point(x, bottom - vlans.Height);
                Tips.Set(vlans, string.Join(", ", ids.ToArray()));
                Body.Controls.Add(vlans);
                bottom = vlans.Top - Ui.D(12);
            }
            if (diff.Changed.Count > 0)
            {
                Label pickText = AddLabel(Body, L.T("importPick"), x, y, w, true);
                y = pickText.Bottom + Ui.D(8);
                if (uplinks.Count > 0)
                {
                    Label warn = AddLabel(Body, L.F("importUplinks", Short(uplinks)), x, y, w, false);
                    warn.ForeColor = p.Warning;
                    y = warn.Bottom + Ui.D(10);
                }
                ScrollPanel scroll = new ScrollPanel();
                scroll.BackColor = p.Surface;
                scroll.Bounds = new Rectangle(x, y, w, Math.Max(Ui.D(90), bottom - y));
                scroll.Content.Controls.Add(plate);
                Body.Controls.Add(scroll);
                int need = plate.Layout2(w - Ui.D(14));
                plate.Bounds = new Rectangle(0, 0, w - Ui.D(14), need);
                scroll.SetContentHeight(need);
                int spare = scroll.Height - Math.Max(need, Ui.D(90));
                if (spare > 0)
                {
                    scroll.Height -= spare;
                    if (diff.Vlans.Count > 0) vlans.Top -= spare;
                    Height -= spare;
                }
            }
            else if (diff.Vlans.Count == 0 && diff.Same.Count > 0)
                AddLabel(Body, L.T("importNothingNew"), x, y, w, true);

            Btn cmds = AddButton(L.T("showCommands"), "code", BtnKind.Ghost, delegate { ShowCommands(); });
            cmds.Name = "commands";
            AddButton(L.T("cancel"), null, BtnKind.Secondary, DialogResult.Cancel);
            go = AddButton(L.T("importGo"), "download", BtnKind.Primary, DialogResult.OK);
            Update2();
        }

        private static string Short(List<string> ports)
        {
            string s = Ports.Compact(ports);
            return s.Length > 150 ? s.Substring(0, 147) + "..." : s;
        }

        public DeployPlan Plan()
        {
            DeployPlan p = file.Plan(host, plate.SelectedSorted(), vlans.Checked ? diff.Vlans : new SortedDictionary<int, string>());
            p.WriteMemory = Store.Settings.WriteMemory;
            return p;
        }

        private void Update2()
        {
            int n = plate.Selected.Count;
            go.SetText(n == 0 ? L.T("importGo") : n == 1 ? L.T("importOne") : L.F("importMany", n));
            go.Enabled = n > 0 || (vlans.Checked && diff.Vlans.Count > 0);
            foreach (Btn b in Buttons) if (b.Name == "commands") b.Enabled = go.Enabled;
            PerformLayout();
        }

        private void ShowCommands()
        {
            using (CommandsForm f = new CommandsForm(string.Join("\n", Plan().Script().ToArray()))) f.ShowDialog(this);
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Switchsmith
{
    internal sealed class PortName : IComparable<PortName>
    {
        public string Type = "";
        public string Prefix = "";
        public int Number;
        public int[] Parts = new int[0];

        public string Short { get { return Type + Prefix + Number.ToString(CultureInfo.InvariantCulture); } }
        public string Long { get { return Ports.LongType(Type) + Prefix + Number.ToString(CultureInfo.InvariantCulture); } }
        public string GroupKey { get { return Type + Prefix; } }
        public int Member { get { return Parts.Length > 1 ? Parts[0] : 1; } }

        public int CompareTo(PortName o)
        {
            int m = Member.CompareTo(o.Member);
            if (m != 0) return m;
            int ta = Ports.TypeOrder(Type), tb = Ports.TypeOrder(o.Type);
            if (ta != tb) return ta.CompareTo(tb);
            int n = Math.Min(Parts.Length, o.Parts.Length);
            for (int i = 0; i < n; i++) if (Parts[i] != o.Parts[i]) return Parts[i].CompareTo(o.Parts[i]);
            return Parts.Length.CompareTo(o.Parts.Length);
        }
    }

    internal static class Ports
    {
        private static readonly string[][] Types =
        {
            new[] { "Fa", "FastEthernet" },
            new[] { "Gi", "GigabitEthernet" },
            new[] { "Tw", "TwoGigabitEthernet" },
            new[] { "Fi", "FiveGigabitEthernet" },
            new[] { "Te", "TenGigabitEthernet" },
            new[] { "Twe", "TwentyFiveGigE" },
            new[] { "Fo", "FortyGigabitEthernet" },
            new[] { "Hu", "HundredGigE" },
            new[] { "Ap", "AppGigabitEthernet" },
            new[] { "Et", "Ethernet" },
            new[] { "Po", "Port-channel" },
        };

        private static readonly string[] Virtual = { "vl", "vlan", "lo", "loopback", "tu", "tunnel", "nu", "null", "bd", "bdi", "mgmt" };

        private static readonly Regex NameRx = new Regex(@"^\s*([A-Za-z][A-Za-z\-]*)\s*(\d+(?:/\d+)*)\s*$", RegexOptions.Compiled);
        private static readonly Regex RangeRx = new Regex(@"^\s*([A-Za-z][A-Za-z\-]*)\s*((?:\d+/)*)(\d+)\s*-\s*(?:([A-Za-z][A-Za-z\-]*)\s*((?:\d+/)*))?(\d+)\s*$", RegexOptions.Compiled);

        public static string LongType(string shortType)
        {
            foreach (string[] t in Types) if (t[0] == shortType) return t[1];
            return shortType;
        }

        public static int TypeOrder(string shortType)
        {
            for (int i = 0; i < Types.Length; i++) if (Types[i][0] == shortType) return i;
            return 99;
        }

        public static string ResolveType(string word)
        {
            if (string.IsNullOrEmpty(word)) return null;
            string w = word.Trim();
            foreach (string[] t in Types) if (string.Equals(t[0], w, StringComparison.OrdinalIgnoreCase)) return t[0];
            foreach (string[] t in Types) if (string.Equals(t[1], w, StringComparison.OrdinalIgnoreCase)) return t[0];
            string found = null;
            foreach (string[] t in Types)
            {
                if (t[1].StartsWith(w, StringComparison.OrdinalIgnoreCase))
                {
                    if (found != null && found != t[0]) return null;
                    found = t[0];
                }
            }
            return found;
        }

        public static bool IsVirtual(string word)
        {
            Match m = Regex.Match(word ?? "", @"^[A-Za-z\-]+");
            string w = m.Value.ToLowerInvariant();
            foreach (string v in Virtual) if (w == v || (w.Length >= 2 && v.StartsWith(w))) return true;
            return false;
        }

        public static PortName Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            Match m = NameRx.Match(text);
            if (!m.Success) return null;
            string type = ResolveType(m.Groups[1].Value);
            if (type == null) return null;
            return Make(type, m.Groups[2].Value);
        }

        private static PortName Make(string type, string numbers)
        {
            string[] bits = numbers.Split('/');
            PortName p = new PortName();
            p.Type = type;
            p.Parts = new int[bits.Length];
            for (int i = 0; i < bits.Length; i++)
            {
                int v;
                if (!int.TryParse(bits[i], NumberStyles.None, CultureInfo.InvariantCulture, out v)) return null;
                p.Parts[i] = v;
            }
            p.Number = p.Parts[p.Parts.Length - 1];
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < bits.Length - 1; i++) sb.Append(p.Parts[i].ToString(CultureInfo.InvariantCulture)).Append('/');
            p.Prefix = sb.ToString();
            return p;
        }

        public static string Normalize(string text)
        {
            PortName p = Parse(text);
            return p == null ? null : p.Short;
        }

        public static List<string> Expand(string spec, List<string> errors)
        {
            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(spec)) return result;
            string lastType = null;
            foreach (string rawPart in spec.Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string part = rawPart.Trim();
                if (part.Length == 0) continue;
                if (char.IsDigit(part[0]) && lastType != null && part.IndexOf('/') < 0) part = lastType + part;
                else if (char.IsDigit(part[0]) && lastType != null) part = Regex.Match(lastType, @"^[A-Za-z\-]+").Value + part;
                Match r = RangeRx.Match(part);
                if (r.Success)
                {
                    string type = ResolveType(r.Groups[1].Value);
                    string prefix = r.Groups[2].Value;
                    if (r.Groups[4].Success && r.Groups[4].Value.Length > 0)
                    {
                        string type2 = ResolveType(r.Groups[4].Value);
                        if (type2 != type || (r.Groups[5].Value.Length > 0 && r.Groups[5].Value != prefix)) type = null;
                    }
                    else if (r.Groups[5].Value.Length > 0 && r.Groups[5].Value != prefix) type = null;
                    int a = int.Parse(r.Groups[3].Value, CultureInfo.InvariantCulture);
                    int b = int.Parse(r.Groups[6].Value, CultureInfo.InvariantCulture);
                    if (type == null || b < a || b - a > 512)
                    {
                        if (errors != null) errors.Add(part);
                        continue;
                    }
                    lastType = type + prefix;
                    for (int i = a; i <= b; i++)
                    {
                        PortName p = Make(type, prefix + i.ToString(CultureInfo.InvariantCulture));
                        if (p != null && seen.Add(p.Short)) result.Add(p.Short);
                    }
                    continue;
                }
                PortName one = Parse(part);
                if (one == null)
                {
                    if (errors != null) errors.Add(part);
                    continue;
                }
                lastType = one.Type + one.Prefix;
                if (seen.Add(one.Short)) result.Add(one.Short);
            }
            return result;
        }

        public static List<string> Sorted(IEnumerable<string> names)
        {
            List<PortName> list = new List<PortName>();
            List<string> bad = new List<string>();
            foreach (string n in names)
            {
                PortName p = Parse(n);
                if (p != null) list.Add(p); else bad.Add(n);
            }
            list.Sort();
            List<string> r = new List<string>();
            foreach (PortName p in list) r.Add(p.Short);
            r.AddRange(bad);
            return r;
        }

        public static List<string> Segments(IEnumerable<string> names, bool iosStyle)
        {
            List<PortName> list = new List<PortName>();
            foreach (string n in names)
            {
                PortName p = Parse(n);
                if (p != null) list.Add(p);
            }
            list.Sort();
            List<string> segs = new List<string>();
            int i = 0;
            while (i < list.Count)
            {
                int j = i;
                while (j + 1 < list.Count && list[j + 1].GroupKey == list[i].GroupKey && list[j + 1].Number == list[j].Number + 1) j++;
                if (j == i) segs.Add(list[i].Short);
                else segs.Add(list[i].Short + (iosStyle ? " - " : "-") + list[j].Number.ToString(CultureInfo.InvariantCulture));
                i = j + 1;
            }
            return segs;
        }

        public static string Compact(IEnumerable<string> names)
        {
            return string.Join(", ", Segments(names, false).ToArray());
        }

        public static List<string> RangeCommands(IEnumerable<string> names)
        {
            List<string> segs = Segments(names, true);
            List<string> cmds = new List<string>();
            for (int i = 0; i < segs.Count; i += 5)
            {
                int n = Math.Min(5, segs.Count - i);
                cmds.Add(string.Join(" , ", segs.GetRange(i, n).ToArray()));
            }
            return cmds;
        }

        public static string Speed(string type)
        {
            switch (type)
            {
                case "Fa": return "100M";
                case "Gi": return "1G";
                case "Tw": return "2.5G";
                case "Fi": return "5G";
                case "Te": return "10G";
                case "Twe": return "25G";
                case "Fo": return "40G";
                case "Hu": return "100G";
                default: return "";
            }
        }
    }
}
'@,
@'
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
[assembly: AssemblyVersion("1.6.1.0")]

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
            using (SplashForm sp = new SplashForm(uninstall ? L.T("uninstalling") : L.T("closing")))
            {
                sp.Show();
                sp.Refresh();
                DateTime start = DateTime.Now;
                Thread t = new Thread(delegate()
                {
                    try { Sessions.CloseAll(); } catch { }
                    if (uninstall) { try { Install.Uninstall(); } catch (Exception ex) { Log.Error("Uninstall: " + ex.Message); } }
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
            Log.Info(uninstall ? "Switchsmith uninstalled" : "Switchsmith closed");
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
            if (a.Contains("--selftest")) return SelfTest.Run();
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
'@,
@'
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
'@,
@'
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed partial class SwitchesPage
    {
        private Pane remote;
        private SessionState remoteState;
        private Btn fullBtn;

        private void ShowRemote(Session s)
        {
            ClearArea();
            Palette p = Theme.P;
            remoteState = s.State;
            bool open = s.State != SessionState.Closed;
            remote = new Pane();
            remote.BackColor = p.Bg;
            Card bar = new Card();
            bar.Name = "bar";
            bool on = s.State == SessionState.Connected;
            stateChip = new Chip(L.T(on ? "stateConnected" : open ? "stateConnecting" : "stateClosed"), "circle", on ? p.SuccessSoft : open ? p.WarningSoft : p.Surface2, on ? p.Success : open ? p.Warning : p.Muted);
            bar.Controls.Add(stateChip);
            promptLabel = Ui.Label(s.Host.Target, Fonts.Mono(13f * Ui.Sc), p.Muted);
            promptLabel.AutoSize = false;
            promptLabel.AutoEllipsis = true;
            promptLabel.TextAlign = ContentAlignment.MiddleLeft;
            bar.Controls.Add(promptLabel);
            fullBtn = new Btn(L.T("fullScreen"), "crop_square", BtnKind.Secondary, delegate { main.Deck.For(s).GoFull(); }).Small();
            fullBtn.Enabled = on;
            connBtn = new Btn(L.T(open ? "disconnect" : "reconnect"), open ? "link_off" : "refresh", open ? BtnKind.Secondary : BtnKind.Primary, delegate
            {
                if (s.State != SessionState.Closed) main.Deck.For(s).Stop();
                else { Sessions.StartAsync(s); ShowRemote(s); }
            }).Small();
            moreBtn = new Btn(null, "more_vert", BtnKind.Ghost, null).Small();
            moreBtn.Click += delegate { RemoteMenu(s); };
            bar.Controls.Add(fullBtn);
            bar.Controls.Add(connBtn);
            bar.Controls.Add(moreBtn);
            remote.Controls.Add(bar);
            if (!open)
            {
                EmptyState es = new EmptyState(L.T("stateClosed"), s.CloseReason ?? L.T("rdpClosedText"), null, null, null);
                es.Name = "ended";
                remote.Controls.Add(es);
            }
            area.Controls.Add(remote);
            LayArea();
        }

        private void LayRemote()
        {
            Control bar = remote.Controls["bar"], ended = remote.Controls["ended"];
            bar.Bounds = new Rectangle(0, 0, remote.Width, D(56));
            stateChip.Location = new Point(D(16), (bar.Height - stateChip.Height) / 2);
            int x = bar.Width - D(12);
            foreach (Control b in new Control[] { moreBtn, connBtn, fullBtn })
            {
                b.Location = new Point(x - b.Width, (bar.Height - b.Height) / 2);
                x = b.Left - D(6);
            }
            promptLabel.Bounds = new Rectangle(stateChip.Right + D(12), (bar.Height - D(22)) / 2, Math.Max(D(10), x - stateChip.Right - D(22)), D(22));
            if (ended != null) ended.Bounds = new Rectangle(0, D(66), remote.Width, Math.Max(D(100), remote.Height - D(66)));
        }

        private void RemoteMenu(Session s)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("edit"), "edit", delegate { EditHost(Store.FindHost(s.Host.Id)); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("closeSession"), "close", delegate { CloseSession(s); }).Tag = "danger";
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(moreBtn, new Point(moreBtn.Width - m.PreferredSize.Width, moreBtn.Height + D(4)));
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Switchsmith
{
    internal static class SelfTest
    {
        private static int failed, passed;

        private static void Ok(bool cond, string name)
        {
            if (cond) passed++;
            else { failed++; Console.WriteLine("FAIL " + name); }
        }

        private static void Eq(object a, object b, string name)
        {
            bool same = Equals(a, b) || (a != null && b != null && a.ToString() == b.ToString());
            if (!same) Console.WriteLine("     expected [" + b + "] got [" + a + "]");
            Ok(same, name);
        }

        public static int SshTest(int port)
        {
            string home = Path.Combine(Path.GetTempPath(), "switchsmith-sshtest-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Program.Root = home;
            Store.Settings = new Settings();
            Store.Settings.SessionLogs = true;
            L.Lang = "en";
            try
            {
                Host h = new Host();
                h.Name = "ssh-lab";
                h.Kind = "ssh";
                h.Address = "127.0.0.1";
                h.Port = port;
                h.Username = "admin";
                h.Password = Secret.Protect("lab123");
                h.Enable = Secret.Protect("cisco");
                h.Legacy = true;
                Console.WriteLine("args: " + Ssh.Arguments(h));
                h.Legacy = false;
                int prompts = 0;
                Session s = new Session(h, 120, 30);
                s.HostKeyPrompt += delegate(string fp) { prompts++; Console.WriteLine("host key prompt: " + fp); s.AnswerHostKey(true); };
                s.Notice += delegate(string n) { Console.WriteLine("notice: " + n); };
                DateTime t0 = DateTime.Now;
                s.Start(s.NewTicket());
                try { s.WaitReady(60000); }
                catch
                {
                    Console.WriteLine("SCREEN [" + s.Term.Text(s.Term.FirstAbs, s.Term.EndAbs).TrimEnd() + "]");
                    Console.WriteLine("cursor line [" + s.CursorLine + "] col " + s.Term.CursorCol + " state " + s.State + " open " + s.IsOpen);
                    throw;
                }
                Console.WriteLine("ready in " + (int)(DateTime.Now - t0).TotalMilliseconds + " ms, prompt [" + s.CursorLine + "]");
                Ok(prompts == 1, "ssh host key asked once");
                Ok(s.CursorLine.EndsWith("#"), "ssh auto enable");
                List<PortStatus> found = Deployer.Detect(s);
                Eq(found.Count, 56, "ssh detect");
                foreach (PortStatus p in found) h.Ports.Add(new PortInfo(p.Port, p.Name));
                Template t = new Template();
                t.Name = "Office";
                t.Body = "description {{d}}\nswitchport mode access\nswitchport access vlan 10\nno shutdown";
                Dictionary<string, string> v = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                v["d"] = "Desk over ssh";
                DeployPlan plan = DeployPlan.FromTemplate(h, t, v, Ports.Expand("Gi1/0/30-36, Gi1/0/40", null), "range");
                plan.Check = true; plan.Verify = true; plan.Backup = true; plan.Reset = true;
                Deployer d = new Deployer(s, plan);
                d.Run();
                Console.WriteLine("deploy: " + d.Entry.Overall + " " + d.Entry.Summary);
                foreach (PortResult r in d.Entry.Results) if (r.Status != "ok") Console.WriteLine("  " + r.Port + " " + r.Status + " " + r.Message);
                Eq(d.Entry.Overall, "ok", "ssh deploy");
                string big = s.Run("show running-config", 30000);
                Ok(big.Contains("interface GigabitEthernet1/0/30") && big.Contains("Desk over ssh"), "ssh long output");
                s.Disconnect();
                Thread.Sleep(500);
                Session s2 = new Session(h, 120, 30);
                int prompts2 = 0;
                s2.HostKeyPrompt += delegate(string fp) { prompts2++; s2.AnswerHostKey(true); };
                s2.Start(s2.NewTicket());
                s2.WaitReady(60000);
                Ok(prompts2 == 0, "ssh known host remembered");
                s2.Dispose();
                Host own = h.Clone();
                own.AutoEnable = false; own.Compression = true; own.KeepAlive = 0; own.Timeout = 30;
                own.Kex = "ecdh-sha2-nistp256"; own.Cipher = "aes256-ctr"; own.Mac = "hmac-sha2-256";
                string keyPath = Environment.GetEnvironmentVariable("SWITCHSMITH_TESTKEY") ?? "";
                if (keyPath.Length > 0) { own.KeyFile = keyPath; own.Password = ""; }
                Session s4 = new Session(own, 120, 30);
                s4.Start(s4.NewTicket());
                s4.WaitReady(40000);
                Thread.Sleep(1500);
                Ok(s4.CursorLine.EndsWith(">"), "ssh chosen algorithms, " + (keyPath.Length > 0 ? "key file, " : "") + "no enable mode [" + s4.CursorLine + "]");
                s4.Dispose();
                Host bad = h.Clone();
                bad.Password = Secret.Protect("wrong");
                Session s3 = new Session(bad, 120, 30);
                bool rejected = false;
                s3.Notice += delegate(string n) { if (n == "password-rejected") rejected = true; };
                s3.Start(s3.NewTicket());
                DateTime end = DateTime.Now.AddSeconds(25);
                while (!rejected && DateTime.Now < end) Thread.Sleep(100);
                Ok(rejected, "ssh wrong password noticed");
                Console.WriteLine("tail: " + s3.Term.Text(s3.Term.CursorAbs - 3, s3.Term.CursorAbs + 1).Replace("\n", " | "));
                s3.Dispose();
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("CRASH " + ex);
            }
            Console.WriteLine("passed " + passed + ", failed " + failed);
            return failed == 0 ? 0 : 1;
        }

        public static int Run()
        {
            string home = Path.Combine(Path.GetTempPath(), "switchsmith-selftest-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Program.Root = home;
            Store.Settings = new Settings();
            Store.Settings.SessionLogs = false;
            L.Lang = "en";
            try
            {
                TestPorts();
                TestCisco();
                TestVt();
                TestDemo();
                TestJson();
                TestSwitchTemplate();
                TestDeploy();
                TestReconnect();
                TestTelnet();
                TestFiles();
                TestTemplates();
                TestFolders();
                TestConfig();
                TestPortActions();
                TestSwitchFile();
                TestConnections();
                TestFacts();
                TestStack();
                TestInstall();
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine("CRASH " + ex);
            }
            Console.WriteLine("passed " + passed + ", failed " + failed);
            try { Directory.Delete(home, true); } catch { }
            return failed == 0 ? 0 : 1;
        }

        private static void TestPorts()
        {
            List<string> err = new List<string>();
            List<string> p = Ports.Expand("Gi1/0/1-4, Te1/1/1, 6, gigabitethernet2/0/10 - 11, po1, Fa0", err);
            Eq(string.Join(" ", p.ToArray()), "Gi1/0/1 Gi1/0/2 Gi1/0/3 Gi1/0/4 Te1/1/1 Te1/1/6 Gi2/0/10 Gi2/0/11 Po1 Fa0", "expand");
            Eq(err.Count, 0, "expand errors");
            Ports.Expand("Gi1/0/9-3, Zz1, Gi1/0/1-Te1/0/4", err);
            Eq(err.Count, 3, "expand bad");
            Eq(Ports.Expand("Gi1/0/1-4, 6-7", null).Count, 6, "prefix shorthand");
            Eq(Ports.Expand("Gi1/0/1-4, 6-7", null)[5], "Gi1/0/7", "prefix shorthand name");
            Eq(Ports.Normalize("TenGigabitEthernet1/1/2"), "Te1/1/2", "normalize long");
            Eq(Ports.Normalize("g1/0/3"), "Gi1/0/3", "normalize short");
            Eq(Ports.Normalize("Twe1/1/1"), "Twe1/1/1", "twe");
            Eq(Ports.Normalize("t1/1/1"), null, "ambiguous t");
            List<string> names = new List<string>();
            foreach (int i in new[] { 1, 2, 3, 5, 7, 8, 9, 11, 13, 15, 17 }) names.Add("Gi1/0/" + i);
            List<string> cmds = Ports.RangeCommands(names);
            Eq(cmds.Count, 2, "range chunks");
            Eq(cmds[0], "Gi1/0/1 - 3 , Gi1/0/5 , Gi1/0/7 - 9 , Gi1/0/11 , Gi1/0/13", "range text");
            Eq(Ports.Compact(new[] { "Gi1/0/2", "Gi1/0/1", "Te1/1/1", "Gi1/0/3" }), "Gi1/0/1-3, Te1/1/1", "compact");
            Eq(string.Join(",", Ports.Sorted(new[] { "Te1/1/1", "Gi2/0/1", "Gi1/0/10", "Gi1/0/2" }).ToArray()), "Gi1/0/2,Gi1/0/10,Te1/1/1,Gi2/0/1", "sort");
            Ok(Ports.IsVirtual("Vl10") && Ports.IsVirtual("Vlan1") && Ports.IsVirtual("Lo0") && !Ports.IsVirtual("Gi1/0/1") && !Ports.IsVirtual("Po1"), "virtual");
        }

        private static void TestCisco()
        {
            string status = "\nPort         Name               Status       Vlan       Duplex  Speed Type\n" +
                "Gi1/0/1      AP-Hall-01         connected    trunk      a-full a-1000 10/100/1000BaseTX\n" +
                "Gi1/0/2                         notconnect   1            auto   auto 10/100/1000BaseTX\n" +
                "Gi1/0/3      Desk with spaces   err-disabled 10           auto   auto 10/100/1000BaseTX\n" +
                "Te1/1/1                         notconnect   1            full    10G Not Present\n" +
                "Vl1                             connected    routed       auto   auto\n" +
                "Po1          Uplink             connected    trunk      a-full a-10G \n";
            List<PortStatus> l = Cisco.ParseStatus(status);
            Eq(l.Count, 5, "status count");
            Eq(l[0].Name, "AP-Hall-01", "status desc");
            Eq(l[0].Vlan, "trunk", "status vlan");
            Eq(l[2].Name, "Desk with spaces", "status spaces");
            Eq(l[2].Status, "err-disabled", "status err");
            Eq(l[4].Port, "Po1", "status po");
            Ok(Cisco.IsPrompt("SW-CORE-01#") && Cisco.IsPrompt("sw1(config-if-range)#") && Cisco.IsPrompt("Switch>") && !Cisco.IsPrompt("Password:"), "prompt");
            Eq(Cisco.Mode("sw1(config-if)#"), "config-if", "mode");
            Ok(Cisco.IsError("% Invalid input detected at '^' marker."), "error");
            List<string> vars = Cisco.Variables("description {{description}}\nswitchport access vlan {{ vlan }}\ndescription {{port}} {{vlan}}");
            Eq(string.Join(",", vars.ToArray()), "description,vlan", "variables");
            Dictionary<string, string> vals = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            vals["vlan"] = "20";
            Eq(Cisco.Render("switchport access vlan {{vlan}} {{port}}", vals, "Gi1/0/1"), "switchport access vlan 20 Gi1/0/1", "render");
            string body = Cisco.InterfaceBody("Building configuration...\n\nCurrent configuration : 105 bytes\n!\ninterface GigabitEthernet1/0/1\n description AP\n switchport mode trunk\nend\n");
            Eq(body, "description AP\nswitchport mode trunk", "interface body");
            Eq(Cisco.CheckApplied(new List<string> { "description AP", "switchport mode trunk", "no shutdown" }, body), null, "check ok");
            Ok(Cisco.CheckApplied(new List<string> { "switchport mode access" }, body) != null, "check missing");
        }

        private static void TestVt()
        {
            Vt vt = new Vt(20, 5);
            vt.Feed("hello\r\nworld");
            Eq(vt.LineText(vt.FirstAbs), "hello", "vt line");
            Eq(vt.CursorLineText(), "world", "vt cursor line");
            vt.Feed("\x1b[1;1Hxy\x1b[K");
            Eq(vt.LineText(vt.FirstAbs), "xy", "vt cup erase");
            vt.Feed("\x1b[5;1H" + new string('a', 25));
            Eq(vt.Text(vt.CursorAbs - 1, vt.CursorAbs + 1).TrimEnd('\n'), new string('a', 25), "vt wrap join");
            for (int i = 0; i < 30; i++) vt.Feed("\r\nline" + i);
            Ok(vt.EndAbs - vt.FirstAbs > 20, "vt scrollback");
            Eq(vt.CursorLineText(), "line29", "vt scrolled");
            vt.Feed("\x1b[31mred\x1b[0m");
            TermLine tl = vt.LineAt(vt.CursorAbs);
            Eq(tl.Cells[6].Fg, (byte)1, "vt sgr");
            vt.Feed("\b\b\b   \b\b\b");
            Eq(vt.CursorLineText(), "line29", "vt backspace");
            vt.Resize(40, 8);
            Eq(vt.CursorLineText(), "line29", "vt resize keeps cursor line");
            Random rnd = new Random(7);
            string finals = "ABCDEFGHJKLMPSTXdfhlmnrsu@";
            DateTime start = DateTime.Now;
            for (int i = 0; i < 20000; i++)
            {
                vt.Feed("\x1b[" + (rnd.Next(4) == 0 ? "?" : "") + rnd.Next(int.MaxValue) + ";" + rnd.Next(60) + finals[rnd.Next(finals.Length)] + (char)rnd.Next(1, 300));
                if (i % 97 == 0) vt.Resize(rnd.Next(5, 200), rnd.Next(2, 60));
            }
            vt.CursorLineText();
            Ok((DateTime.Now - start).TotalSeconds < 20, "vt survives line noise, " + (int)(DateTime.Now - start).TotalMilliseconds + " ms");
        }

        private static void TestStack()
        {
            Session s = DemoSession("C9200L-48P-4X-STACK");
            List<PortStatus> found = Deployer.Detect(s);
            Eq(found.Count, 104, "stack detect");
            Ok(found.Exists(delegate(PortStatus p) { return p.Port == "Gi2/0/48"; }) && found.Exists(delegate(PortStatus p) { return p.Port == "Te2/1/4"; }), "stack member 2 ports");
            string v = s.Run("show version", 10000);
            Ok(v.Contains("C9200L-48P-4X") && !v.Contains("4X-STACK") && v.Contains("     2 "), "stack show version");
            Template t = new Template();
            t.Name = "x";
            t.Body = "description Stack test\nswitchport access vlan 10";
            DeployPlan plan = DeployPlan.FromTemplate(s.Host, t, null, Ports.Expand("Gi1/0/1-3, Gi2/0/1-3, Gi2/0/10", null), "range");
            plan.Verify = true;
            Deployer d = new Deployer(s, plan);
            d.Run();
            Eq(d.Entry.Overall, "ok", "stack range deploy");
            s.Dispose();
            Session one = DemoSession("C9200L-48P-4X");
            Eq(Deployer.Detect(one).Count, 52, "9200L single detect");
            one.Dispose();
        }

        private static void TestInstall()
        {
            string dir = Path.Combine(Program.Root, "install-test");
            Directory.CreateDirectory(dir);
            string ico = Path.Combine(dir, "t.ico");
            Install.WriteIcon(ico);
            using (Icon i = new Icon(ico, 48, 48)) Eq(i.Width, 48, "ico 48");
            Program.Script = @"C:\Test Folder\app\Switchsmith.ps1";
            Program.AppRoot = @"C:\Test Folder";
            string lnk = Path.Combine(dir, "t.lnk");
            typeof(Install).GetMethod("Create", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { lnk, Program.Script, Program.AppRoot });
            Ok(File.Exists(lnk), "shortcut created");
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t);
            object sc = t.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
            string target = (string)sc.GetType().InvokeMember("TargetPath", System.Reflection.BindingFlags.GetProperty, null, sc, null);
            string args = (string)sc.GetType().InvokeMember("Arguments", System.Reflection.BindingFlags.GetProperty, null, sc, null);
            Ok(target.ToLowerInvariant().EndsWith("conhost.exe") && args.Contains("--headless") && args.Contains("Switchsmith.ps1"), "shortcut target");
        }

        private static void TestDemo()
        {
            DemoSwitch d = new DemoSwitch("t1", "C9300-48P", "cisco");
            d.BootSilently();
            string o = d.RunScript("conf t\rint range gi1/0/5 - 8 , gi1/0/10\rsw mo acc\rswitchport access vlan 30\rdesc Test port\rshut\rend\rterm len 0\rsh run int gi1/0/6\r");
            Ok(o.Contains(" switchport access vlan 30") && o.Contains(" description Test port") && o.Contains(" shutdown"), "demo range config");
            o = d.RunScript("conf t\rint gi1/0/6\rno shut\rno desc\rend\rsh run int gi1/0/6\r");
            Ok(!o.Contains(" shutdown") && !o.Contains("description"), "demo negation");
            o = d.RunScript("conf t\rint gi1/0/6\rswitchport mode trunkk\rend\r");
            Ok(o.Contains("% Invalid input"), "demo invalid");
            o = d.RunScript("conf t\rint gi1/0/6\rsw\rend\r");
            Ok(!o.Contains("%"), "demo bare switchport");
            o = d.RunScript("sh int status\r");
            Eq(Cisco.ParseStatus(o).Count, 56, "demo status ports");
            o = d.RunScript("conf t\rint range gi1/0/1-2,gi1/0/4,gi1/0/6,gi1/0/8,gi1/0/10,gi1/0/12\rend\r");
            Ok(o.Contains("Command rejected"), "demo range limit");
            o = d.RunScript("conf t\rint gi1/0/20\rswitchport trunk allowed vlan 2,4-6\rswitchport trunk allowed vlan add 10\rswitchport trunk allowed vlan remove 5\rdo sh run int gi1/0/20\rend\r");
            Ok(o.Contains("switchport trunk allowed vlan 2,4,6,10"), "demo allowed vlan");
            d = new DemoSwitch("t2", "WS-C2960X-24PS-L", "");
            d.BootSilently();
            o = d.RunScript("term len 0\rsh int status\r");
            List<PortStatus> l = Cisco.ParseStatus(o);
            Eq(l.Count, 29, "2960 status ports");
            Ok(l.Exists(delegate(PortStatus s) { return s.Port == "Fa0"; }), "2960 Fa0");
        }

        private static void TestJson()
        {
            Host h = new Host();
            h.Name = "a\"b\\c\nd";
            h.Ports.Add(new PortInfo("Gi1/0/1", "é desc"));
            Host back = Host.FromJson(Json.ParseObj(Json.Write(h.ToJson())));
            Eq(back.Name, h.Name, "json escape");
            Eq(back.Ports[0].Description, "é desc", "json unicode");
            Template t = new Template();
            t.Defaults["vlan"] = "2";
            Eq(Template.FromJson(Json.ParseObj(Json.Write(t.ToJson()))).Defaults["vlan"], "2", "json dict");
        }

        private static void TestTemplates()
        {
            Template t = new Template();
            t.Body = "description {{wifi_desc}}\nswitchport access vlan {{vlan}}";
            Eq(t.Method, "both", "template method default");
            Ok(t.ForcedMode == null && !t.OnePort && t.Ask.Count == 0, "template option defaults");
            t.Ask.Add("wifi_desc");
            t.Ask.Add("gone");
            t.Method = "range";
            Template b = Template.FromJson(Json.ParseObj(Json.Write(t.ToJson())));
            Ok(b.Ask.Contains("WIFI_DESC") && b.Method == "range", "template options saved");
            Eq(string.Join(",", b.AskedVariables.ToArray()), "wifi_desc", "asked variables");
            Eq(b.ForcedMode, "range", "range only");
            b.OnePort = true;
            Eq(b.ForcedMode, "single", "one port is single");
            Ok(Template.FromJson(Json.ParseObj(Json.Write(b.ToJson()))).OnePort, "one port saved");
            b.OnePort = false;
            b.Body = "description {{port}}";
            Eq(b.ForcedMode, "single", "port variable is single");
            Dictionary<string, string> v = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            v["vlan"] = "2";
            Eq(t.MissingValue(v), "wifi_desc", "missing value");
            Template cam = new Template();
            cam.Body = "description {{equipment}} - {{equipment.code}}{{number}}";
            VarSpec list = new VarSpec();
            list.Kind = "list";
            list.Choices.AddRange(new[] { "Camera = C", "Haut-parleur = HP", "Visiophone" });
            VarSpec num = new VarSpec();
            num.Kind = "number";
            num.Min = 1;
            num.Max = 99;
            num.Digits = 2;
            cam.Specs["equipment"] = list;
            cam.Specs["number"] = num;
            cam = Template.FromJson(Json.ParseObj(Json.Write(cam.ToJson())));
            Eq(string.Join(",", Cisco.Variables(cam.Body).ToArray()), "equipment,number", "code is not a new value");
            Ok(cam.Spec("number").Max == 99 && cam.Spec("number").Digits == 2 && cam.Spec("equipment").Choices.Count == 3, "value kinds saved");
            Dictionary<string, string> cv = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            cv["equipment"] = "camera";
            cv["number"] = "5";
            Eq(Cisco.Render(cam.Body, cam.Resolve(cv), ""), "description Camera - C05", "list code and digits");
            cv["equipment"] = "Visiophone";
            cv["number"] = "13";
            Eq(Cisco.Render(cam.Body, cam.Resolve(cv), ""), "description Visiophone - Visiophone13", "choice without code");
            Ok(list.Check("Fax") != null && list.Check("haut-parleur") == null, "list check");
            Ok(num.Check("0") != null && num.Check("100") != null && num.Check("x") != null && num.Check("42") == null, "number check");
            Eq(DeployPlan.FromTemplate(new Host(), cam, cv, new[] { "Gi1/0/1" }, "single").Lines["Gi1/0/1"][0], "description Visiophone - Visiophone13", "deploy uses kinds");
            Template plain = new Template();
            plain.Body = "description {{x.code}}";
            cv["x"] = "free";
            Eq(Cisco.Render(plain.Body, plain.Resolve(cv), ""), "description free", "code of a text value");
            Template old = Template.FromJson(Json.ParseObj("{\"name\":\"x\",\"body\":\"shutdown\"}"));
            Ok(old.Method == "both" && !old.OnePort && old.Ask.Count == 0, "older template file");
        }

        private static string LevelNames(string parent)
        {
            return string.Join(",", Store.Level(parent).ConvertAll<string>(delegate(object o) { return o is Host ? ((Host)o).Name : "[" + Store.LeafOf((string)o) + "]"; }).ToArray());
        }

        private static void TestOrder()
        {
            Store.Hosts.Clear(); Store.Folders.Clear(); Store.Order.Clear();
            foreach (string n in new[] { "c", "a", "b" }) { Host x = new Host(); x.Name = n; x.Id = "id" + n; Store.Hosts.Add(x); }
            foreach (string n in new[] { "Z", "Y", "Y/Two", "Y/One" }) Store.EnsureFolder(n);
            Eq(LevelNames(""), "[Y],[Z],a,b,c", "by name until something is moved");
            Store.Place("", new List<string> { "idb" }, "/Y", false);
            Eq(LevelNames(""), "b,[Y],[Z],a,c", "switch above the first folder");
            Store.Place("", new List<string> { "/Z" }, "idb", false);
            Eq(LevelNames(""), "[Z],b,[Y],a,c", "folder moved to the top");
            Store.Place("", new List<string> { "idb", "idc" }, "idc", true);
            Eq(LevelNames(""), "[Z],[Y],a,b,c", "several placed beside one of them");
            Store.Place("Y", new List<string> { "/Two" }, "/One", false);
            Store.RenameFolder("Y", "New");
            Eq(LevelNames("") + LevelNames("New"), "[Z],[New],a,b,c[Two],[One]", "a renamed folder keeps its place");
            JObj file = Json.ParseObj(Json.Write(SwitchFile.Write(Store.Hosts, Store.Folders, "")));
            Store.DeleteFolder("New");
            Eq(LevelNames(""), "[Z],[Two],[One],a,b,c", "the content takes the place of a deleted folder");
            Host late = new Host(); late.Name = "0"; Store.Hosts.Add(late);
            Eq(LevelNames(""), "[Z],[Two],[One],a,b,c,0", "a new switch comes last");
            Store.RenameFolder("Two", "Z/Two");
            Eq(LevelNames("") + LevelNames("Z"), "[Z],[One],a,b,c,0[Two]", "a folder leaves its old place");
            SwitchFile.Read(file).AddTo("In");
            Eq(LevelNames("In") + LevelNames("In/New"), "[Z],[New],a,b,c[Two],[One]", "an exported list keeps its order");
        }

        private static void TestFolders()
        {
            Dictionary<string, List<string>> order = new Dictionary<string, List<string>>(Store.Order);
            List<Host> hosts = new List<Host>(Store.Hosts);
            List<string> folders = new List<string>(Store.Folders);
            List<string> closed = new List<string>(Store.Collapsed);
            try
            {
                Store.Hosts.Clear(); Store.Folders.Clear(); Store.Collapsed.Clear(); Store.Order.Clear();
                Eq(Store.EnsureFolder("Site A/Floor 1"), "Site A/Floor 1", "folder made");
                Eq(Store.Folders.Count, 2, "parent folder made");
                Eq(Store.EnsureFolder("site a/floor 1"), "Site A/Floor 1", "folder name case");
                Store.EnsureFolder("Site B/Floor 1");
                Host h = new Host(); h.Name = "x"; h.Group = "Site A/Floor 1";
                Store.Hosts.Add(h);
                Store.Collapsed.Add("Site A/Floor 1");
                Ok(!Store.RenameFolder("Site A", "Site A/Floor 1/Site A"), "folder not inside itself");
                Ok(!Store.RenameFolder("Site A", "Site B"), "folder name taken");
                Ok(Store.RenameFolder("Site A", "Site B/Site A"), "folder moved");
                Eq(h.Group, "Site B/Site A/Floor 1", "switch follows folder");
                Ok(Store.Collapsed.Contains("Site B/Site A/Floor 1"), "closed state follows folder");
                Store.DeleteFolder("Site B/Site A");
                Eq(h.Group, "Site B/Floor 1 2", "deleted folder keeps content");
                Store.DeleteFolder("Site B/Floor 1 2");
                Eq(h.Group, "Site B", "switch moves up");
                Store.DeleteFolder("Site B");
                Eq(h.Group, "", "switch at top");
                Eq(string.Join(",", Store.Folders.ToArray()), "Floor 1", "folders left");
                TestOrder();
            }
            finally
            {
                Store.Hosts.Clear(); Store.Hosts.AddRange(hosts);
                Store.Folders.Clear(); Store.Folders.AddRange(folders);
                Store.Order.Clear(); foreach (KeyValuePair<string, List<string>> k in order) Store.Order[k.Key] = k.Value;
                Store.Collapsed.Clear(); foreach (string c in closed) Store.Collapsed.Add(c);
            }
        }

        private static void TestConfig()
        {
            ConfigFile v = ConfigFile.Parse("vlan 10,20-22\r\n!\r\nvlan 30\r\n name Voice\r\nvlan 1002\r\nvlan internal allocation policy ascending\r\ninterface Vlan1\r\n ip address 1.1.1.1 255.0.0.0\r\ninterface GigabitEthernet1/0/1\r\n description A\r\n!\r\nline vty 0 4\r\n login\r\n");
            Eq(string.Join(",", new List<int>(v.Vlans.Keys).ConvertAll(delegate(int i) { return i.ToString(); }).ToArray()), "10,20,21,22,30", "config vlans");
            Eq(v.Vlans[30], "Voice", "config vlan name");
            Ok(v.Ports.Count == 1 && v.Ports["Gi1/0/1"].Count == 1, "config ports");

            Session s = DemoSession("C9300-48P");
            string running;
            ConfigFile a = Deployer.Read(s, out running);
            Ok(a.Ports.Count >= 56 && a.Vlans.Count > 0, "backup read");
            string text = a.Write(null);
            Ok(!text.Contains("secret") && text.Contains("interface GigabitEthernet1/0/1"), "backup without passwords");
            Ok(a.Write(running).Contains("enable secret"), "full backup");
            ConfigFile f = ConfigFile.Parse(text.Replace("\n", "\r\n"));
            Eq(f.Host, s.Host.Name, "backup switch name");
            ConfigDiff none = f.Against(a);
            Ok(none.Changed.Count == 0 && none.Missing.Count == 0 && none.Vlans.Count == 0, "backup matches itself");
            Eq(ConfigFile.Parse(a.Write(running)).Against(a).Changed.Count, 0, "full backup matches itself");

            s.Run("configure terminal", 5000);
            s.Run("no vlan 30", 5000);
            s.Run("interface range Gi1/0/1-2", 5000);
            s.Run("description Changed", 5000);
            s.Run("shutdown", 5000);
            s.Run("end", 5000);
            ConfigFile now = Deployer.Read(s, out running);
            ConfigDiff d = f.Against(now);
            Eq(string.Join(",", d.Changed.ToArray()), "Gi1/0/1,Gi1/0/2", "changed ports found");
            Eq(d.Vlans.Count, a.Vlans.ContainsKey(30) ? 1 : 0, "missing vlan found");
            Deployer run = new Deployer(s, f.Plan(s.Host, d.Changed, d.Vlans));
            run.Run();
            Eq(SwitchesPage.Problems(run.Entry), "", "import without problems");
            d = f.Against(Deployer.Read(s, out running));
            Ok(d.Changed.Count == 0 && d.Vlans.Count == 0, "import restores");
            s.Dispose();

            Session s2 = DemoSession("WS-C2960X-24PS-L");
            d = f.Against(Deployer.Read(s2, out running));
            Ok(d.Missing.Contains("Gi1/0/48") && !d.Missing.Contains("Gi1/0/1") && !d.Changed.Contains("Gi1/0/48"), "ports of another model reported");
            s2.Dispose();
        }

        private static void TestConnections()
        {
            Host h = new Host();
            h.Kind = "ssh"; h.Name = "S"; h.Address = "10.0.0.1"; h.Username = "admin";
            string auto = Ssh.Arguments(h);
            Ok(auto.Contains("KexAlgorithms=+") && auto.Contains("ConnectTimeout=12") && auto.EndsWith("-- 10.0.0.1"), "ssh automatic arguments");
            h.Kex = "ecdh-sha2-nistp256"; h.Mac = "hmac-sha2-256"; h.Cipher = "aes256-ctr"; h.HostKey = "rsa-sha2-256";
            h.KeyFile = "C:\\my keys\\id\""; h.Compression = true; h.Timeout = 60; h.KeepAlive = 0; h.AutoEnable = false;
            h.Parity = "even"; h.DataBits = 7; h.StopBits = "2"; h.Flow = "rts";
            h = Host.FromJson(Json.ParseObj(Json.Write(h.ToJson())));
            string a = Ssh.Arguments(h);
            Ok(a.Contains("KexAlgorithms=ecdh-sha2-nistp256 ") && a.Contains("MACs=hmac-sha2-256 ") && a.Contains("Ciphers=aes256-ctr ") && a.Contains("HostKeyAlgorithms=rsa-sha2-256 "), "ssh chosen algorithms");
            Ok(a.Contains("-i \"C:\\my keys\\id\" ") && a.Contains(" -C ") && a.Contains("ConnectTimeout=60") && a.Contains("ServerAliveInterval=0"), "ssh key, compression, times");
            Ok(!h.AutoEnable && h.Parity == "even" && h.DataBits == 7 && h.StopBits == "2" && h.Flow == "rts", "advanced options saved");
            h.Kex = "x -o ProxyCommand=calc"; h.Address = "-oProxyCommand=\"calc\" x";
            a = Ssh.Arguments(h);
            Ok(!a.Contains("-o ProxyCommand") && a.EndsWith("-- -oProxyCommand=calcx"), "no option slips in through a file");
            Ok(Ssh.Choices("kex").Contains("diffie-hellman-group14-sha1") && Ssh.Choices("key").Contains("rsa-sha2-512"), "algorithm choices");

            Host r = new Host();
            r.Kind = "rdp"; r.Name = "PC"; r.Address = "pc1"; r.Port = 3389; r.RdpSize = "1920x1080"; r.RdpFull = true; r.RdpClipboard = false; r.RdpNla = false; r.RdpSound = "off";
            r = Host.FromJson(Json.ParseObj(Json.Write(r.ToJson())));
            Size z;
            Ok(r.IsRdp && r.RdpFull && !r.RdpClipboard && !r.RdpNla && r.RdpWarn && r.RdpSound == "off" && RdpView.Fixed(r, out z) && z.Width == 1920 && z.Height == 1080, "remote desktop options saved");
            Eq(r.Target, "pc1", "default remote desktop port hidden");
            r.Port = 3390;
            Eq(r.Target, "pc1:3390", "other remote desktop port shown");
            r.RdpSize = "fit";
            Ok(!RdpView.Fixed(r, out z), "fit the window");

            h.Password = Secret.Protect("Pa\"ss é1"); h.Enable = Secret.Protect("en2"); r.Password = Secret.Protect("rdp3");
            List<Host> both = new List<Host> { h, r };
            List<string> none = new List<string>();
            string bare = Json.Write(SwitchFile.Write(both, none, ""));
            Ok(!bare.Contains("password") && !bare.Contains("rdp3"), "export without passwords");
            SwitchFile open = SwitchFile.Read(Json.ParseObj(Json.Write(SwitchFile.Write(both, none, "", true, ""))));
            Ok(!open.Sealed && Secret.Reveal(open.Hosts[0].Password) == "Pa\"ss é1" && Secret.Reveal(open.Hosts[0].Enable) == "en2" && Secret.Reveal(open.Hosts[1].Password) == "rdp3" && open.Hosts[0].Password.StartsWith("aes:"), "export with readable passwords");
            string shut = Json.Write(SwitchFile.Write(both, none, "", true, "file pw"));
            Ok(!shut.Contains("rdp3") && !shut.Contains("en2\""), "encrypted export shows no password");
            SwitchFile locked = SwitchFile.Read(Json.ParseObj(shut));
            Ok(locked.Sealed && !locked.Unlock("wrong") && locked.Hosts[0].Password == "" && locked.Unlock("file pw") && !locked.Sealed, "encrypted export opens with its password only");
            Ok(Secret.Reveal(locked.Hosts[0].Password) == "Pa\"ss é1" && Secret.Reveal(locked.Hosts[1].Password) == "rdp3", "encrypted passwords come back");
            Ok(Vault.Open("AAAA", "x") == null && Vault.Open("not base64!", "x") == null, "damaged export refused");

            Template t = new Template();
            t.Body = "description {{lapi_id}}";
            VarSpec v = new VarSpec();
            v.Hint = "Enter the number";
            t.Specs["lapi_id"] = v;
            t.Specs["plain"] = new VarSpec();
            t = Template.FromJson(Json.ParseObj(Json.Write(t.ToJson())));
            Ok(t.Spec("lapi_id").Hint == "Enter the number" && !t.Specs.ContainsKey("plain"), "grey text saved");
        }

        private static void TestSwitchFile()
        {
            Host a = new Host(); a.Name = "A"; a.Group = "Site/Floor 1"; a.Password = Secret.Protect("x"); a.Enable = Secret.Protect("y"); a.Address = "10.0.0.1";
            JObj o = Json.ParseObj(Json.Write(SwitchFile.Write(new List<Host> { a }, new List<string> { "Site/Floor 1", "Site/Floor 1/Empty" }, "Site")));
            Ok(!Json.Write(o).Contains(a.Password) && !Json.Write(o).Contains("password"), "switch export without passwords");
            SwitchFile f = SwitchFile.Read(o);
            Ok(f.Hosts.Count == 1 && f.Hosts[0].Group == "Floor 1" && f.Hosts[0].Id != a.Id && f.Hosts[0].Address == "10.0.0.1", "switch file read");
            Ok(SwitchFile.Read(Json.ParseObj("{\"app\":\"Switchsmith\",\"templates\":[]}")) == null, "template file refused as switches");
            List<Host> hosts = new List<Host>(Store.Hosts);
            List<string> folders = new List<string>(Store.Folders);
            try
            {
                Store.Hosts.Clear(); Store.Folders.Clear();
                f.AddTo("New");
                SwitchFile.Read(o).AddTo("New");
                Ok(Store.Hosts[0].Group == "New/Floor 1" && Store.Hosts[1].Name == "A 2", "switches added in a folder");
                Ok(Store.FindFolder("New/Floor 1/Empty") != null, "empty folder kept");
            }
            finally
            {
                Store.Hosts.Clear(); Store.Hosts.AddRange(hosts);
                Store.Folders.Clear(); Store.Folders.AddRange(folders);
            }
        }

        private static void TestFacts()
        {
            PortFacts f = PortFacts.Of(new List<string> { "description PORT-TEST", "switchport mode access", "switchport access vlan 20" }, null);
            Ok(f.Description == "PORT-TEST" && f.Mode == "access" && f.Vlan == "20", "port facts access");
            f = PortFacts.Of(new List<string> { "switchport trunk allowed vlan 2,3", "switchport trunk allowed vlan add 9", "switchport mode trunk" }, null);
            Ok(f.Mode == "trunk" && f.Vlan == "2,3,9", "port facts trunk");
            Eq(PortFacts.Of(new List<string> { "switchport mode trunk" }, null).Vlan, "all", "port facts all vlans");
            Eq(PortFacts.Of(new List<string>(), null).Vlan, "1", "port facts default");
            Eq(PortFacts.Of(new List<string> { "no switchport" }, null).Mode, "routed", "port facts routed");
            Eq(Cisco.CheckApplied(new List<string> { "switchport trunk allowed vlan 2,3,4,9" }, "switchport trunk allowed vlan 2-4,9"), null, "allowed vlans written another way");
            Eq(Cisco.CheckApplied(new List<string> { "switchport trunk allowed vlan all" }, "switchport mode trunk"), null, "all vlans not shown");
            Ok(Cisco.CheckApplied(new List<string> { "switchport trunk allowed vlan 2" }, "switchport trunk allowed vlan 3") != null, "wrong allowed vlans found");
        }

        private static void TestPortActions()
        {
            Session s = DemoSession("C9300-48P");
            string[] two = { "Gi1/0/5", "Gi1/0/6" };
            Deployer d = new Deployer(s, DeployPlan.ForAction(s.Host, "x", two, "shutdown"));
            d.Run();
            Eq(d.Entry.Overall, "ok", "disable ports");
            Eq(Deployer.Detect(s).Find(delegate(PortStatus p) { return p.Port == "Gi1/0/5"; }).Status, "disabled", "port shows disabled");
            d = new Deployer(s, DeployPlan.ForAction(s.Host, "x", two, "no shutdown"));
            d.Run();
            Ok(Deployer.Detect(s).Find(delegate(PortStatus p) { return p.Port == "Gi1/0/5"; }).Status != "disabled", "port enabled again");
            d = new Deployer(s, DeployPlan.ForAction(s.Host, "x", two, "switchport mode access", "switchport access vlan 1"));
            d.Run();
            Eq(d.Entry.Overall, "ok", "access vlan 1");
            Ok(Deployer.PortConfig(s, new List<string>(two)).Contains("interface GigabitEthernet1/0/6"), "port configuration");
            s.Run("configure terminal", 5000);
            s.Run("interface Gi1/0/5", 5000);
            Eq(Deployer.Detect(s).Count, 56, "status read from config mode");
            s.Dispose();
        }

        private static void TestSwitchTemplate()
        {
            Template t = new Template();
            t.Name = "Whole";
            t.ForSwitch = true;
            t.Body = "configure terminal\nhostname {{host}}\nvlan {{vlan}}\nname Office\nexit\nno vlan 30\ninterface Gi1/0/5\ndescription Changed\nend\nshow clock";
            Ok(Template.FromJson(Json.ParseObj(Json.Write(t.ToJson()))).ForSwitch, "switch template saved");
            Template bare = new Template();
            bare.Body = "vlan 5";
            Eq(TemplatesPage.NeedsConfig(bare), "vlan 5", "missing configure terminal noticed");
            Ok(TemplatesPage.NeedsConfig(t) == null, "configure terminal found");
            Dictionary<string, string> v = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            v["host"] = "RENAMED";
            v["vlan"] = "777";
            Session s = DemoSession("C9300-48P");
            for (int round = 0; round < 2; round++)
            {
                DeployPlan plan = DeployPlan.FromTemplate(s.Host, t, v, new string[0], "range");
                plan.Backup = plan.WriteMemory = true;
                Ok(plan.Configures && plan.Dangerous == null && !plan.Empty, "switch plan");
                Deployer d = new Deployer(s, plan);
                d.Run();
                Eq(d.Entry.Overall, "ok", "switch template deploys " + d.Entry.Summary);
                Ok(d.Entry.CanGoBack && d.Entry.WroteMemory && File.Exists(d.Entry.Backup), "switch backup kept");
                Ok(d.Entry.Results[d.Entry.Results.Count - 1].After.Contains("CET"), "answer of a command kept");
                Ok(s.CursorLine.StartsWith("RENAMED#") && s.Run("show vlan brief", 10000).Contains("777"), "switch changed");
            }
            s.Run("configure terminal", 5000);
            s.Run("hostname SW-CORE-01", 5000);
            s.Run("end", 5000);
            t.Body = "configure terminal\nhostname BROKEN\nvlan 888\nexit\nno vlan 10\nvlan 20\nname Moved\ninterface Gi1/0/6\nshutdown\nexit\nnonsense\nvlan 889";
            DeployPlan broken = DeployPlan.FromTemplate(s.Host, t, v, new string[0], "range");
            broken.Backup = broken.WriteMemory = true;
            string vlans = s.Run("show vlan brief", 10000), config = s.Run("show running-config", 30000);
            Deployer b = new Deployer(s, broken);
            b.Run();
            Ok(b.Entry.Count("failed") == 1 && b.Entry.Count("skipped") == 1 && !b.Entry.WroteMemory && s.CursorLine.EndsWith("BROKEN#"), "stops at the first error");
            Ok(s.Run("show vlan brief", 10000) != vlans && s.Run("show running-config", 30000) != config, "the switch was changed");
            Deployer u = new Deployer(s, Deployer.RollbackPlan(b.Entry, s.Host));
            u.Run();
            Eq(u.Entry.Overall, "ok", "switch rollback " + u.Entry.Summary);
            Ok(!u.Entry.CanGoBack, "no roll back of a roll back");
            Eq(s.Run("show vlan brief", 10000), vlans, "VLANs are back");
            Eq(s.Run("show running-config", 30000), config, "configuration is back");
            t.Body = "configure terminal\nend\nreload";
            Eq(DeployPlan.FromTemplate(s.Host, t, v, new string[0], "range").Dangerous, "reload", "dangerous command noticed");
            s.Dispose();
        }

        private static Session DemoSession(string model)
        {
            Host h = new Host();
            h.Name = "Test " + model;
            h.Kind = "demo";
            h.DemoModel = model;
            h.Enable = Secret.Protect("cisco");
            Session s = new Session(h, 100, 30);
            s.Start(s.NewTicket());
            s.WaitReady(15000);
            return s;
        }

        private static void TestReconnect()
        {
            Session s = DemoSession("C9200L-48P-4X");
            string caught = null, after = null;
            Thread job = new Thread(delegate()
            {
                s.BeginBusy("test");
                try { for (int i = 0; i < 400; i++) { s.Run("show clock", 5000); } }
                catch (Exception ex) { caught = ex.Message; }
                after = s.State.ToString();
                s.EndBusy();
            });
            job.IsBackground = true;
            job.Start();
            Thread.Sleep(600);
            s.Disconnect();
            s.Start(s.NewTicket());
            job.Join(5000);
            Ok(caught != null, "a job stops when its connection is replaced");
            s.WaitReady(15000);
            Ok(s.State == SessionState.Connected && s.Hostname.Length > 0, "the switch is ready again after a reconnect");
            int late = s.NewTicket();
            s.Disconnect();
            s.Start(late);
            Thread.Sleep(700);
            Ok(s.State == SessionState.Closed && !s.IsOpen, "closing wins over a connection still starting");
            for (int i = 0; i < 12; i++)
            {
                int t = s.NewTicket();
                ThreadPool.QueueUserWorkItem(delegate { s.Start(t); });
                Thread.Sleep(i * 7 % 40);
                if (i % 2 == 0) s.Disconnect();
            }
            s.WaitReady(15000);
            Ok(s.State == SessionState.Connected && s.IsOpen, "many quick reconnects end connected");
            s.Dispose();
            Host com = new Host();
            com.Name = "No cable";
            com.Kind = "serial";
            com.ComPort = "COM199";
            Session c = new Session(com, 80, 24);
            c.Start(c.NewTicket());
            Ok(c.State == SessionState.Closed && c.CloseReason == L.F("comMissing", "COM199"), "a missing console cable is explained");
            Eq(Session.Explain("exit 255", "ssh: connect to host 10.0.0.9 port 22: Connection timed out\r\n", false), L.T("failTimeout"), "no answer is explained");
            Eq(Session.Explain("exit 255", "Unable to negotiate with 10.0.0.9 port 22: no matching key exchange method found. Their offer: x\r\n", false), L.T("failAlgorithms"), "no shared encryption is explained");
            Eq(Session.Explain("exit 1", "connection timed out\na\nb\nc\nSwitch#exit", true), null, "a normal logout has no reason");
        }

        private static bool Ready(Session s)
        {
            try { s.WaitReady(15000); return true; }
            catch (Exception ex) { Console.WriteLine("  " + ex.Message); return false; }
        }

        private static void TestTelnet()
        {
            using (TelnetBox box = new TelnetBox("cisco"))
            {
                Session s = new Session(box.Host("Old"), 255, 24);
                s.Start(s.NewTicket());
                Ok(Ready(s), "telnet logs in");
                Ok(s.Run("show version", 8000).Contains("Cisco IOS"), "telnet runs commands");
                Ok(s.Hostname.Length > 0 && s.AtPrompt, "telnet reads the prompt");
                Ok(box.Saw(255, 253, 1) && box.Saw(255, 253, 3) && box.Saw(255, 251, 24) && box.Saw(255, 251, 31), "telnet accepts the usual options");
                Ok(box.Saw(255, 252, 39) && box.Saw(255, 254, 200), "telnet refuses the others");
                Ok(box.Saw(255, 250, 31, 0, 255, 255, 0, 24, 255, 240), "telnet gives the window size");
                Ok(box.Saw(255, 250, 24, 0, 88, 84, 69, 82, 77), "telnet gives the terminal type");
                Ok(box.Saw(110, 13, 0), "telnet ends lines the right way");
                s.Resize(100, 30);
                s.SendBreak();
                Thread.Sleep(200);
                Ok(box.Saw(255, 250, 31, 0, 100, 0, 30, 255, 240) && box.Saw(255, 243), "telnet follows a resize and sends a break");
                box.Last.Client.Close(0);
                for (int i = 0; i < 40 && s.State != SessionState.Closed; i++) Thread.Sleep(50);
                Ok(s.State == SessionState.Closed && s.CloseReason == L.T("failLost"), "a cut telnet connection is explained");
                s.Start(s.NewTicket());
                Ok(Ready(s), "telnet reconnects");
                s.Dispose();
            }
            using (TelnetBox box = new TelnetBox("console"))
            {
                Session s = new Session(box.Host("Adapter"), 80, 24);
                s.Start(s.NewTicket());
                Ok(Ready(s), "raw tcp wakes a quiet console");
                Ok(s.Run("show version", 8000).Contains("Cisco IOS"), "raw tcp runs commands");
                Ok(!box.Saw(255) && !box.Saw(0), "raw tcp adds nothing to what is typed");
                s.Dispose();
            }
            using (TelnetBox box = new TelnetBox("nopass"))
            {
                Session s = new Session(box.Host("No password"), 80, 24);
                s.Start(s.NewTicket());
                for (int i = 0; i < 60 && s.State != SessionState.Closed; i++) Thread.Sleep(50);
                Ok(s.State == SessionState.Closed && s.CloseReason == L.T("failOther"), "a switch that refuses telnet logins is explained");
                Host h = s.Host;
                h.Port = 1;
                s.Start(s.NewTicket());
                Ok(s.CloseReason == L.T("failRefusedPort"), "a refused telnet port is explained");
                h.Address = "10.255.255.1";
                h.Timeout = 1;
                System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew();
                s.Start(s.NewTicket());
                Ok((s.CloseReason == L.T("failTimeout") || s.CloseReason == L.T("failRoute")) && w.ElapsedMilliseconds < 4000, "telnet gives up in time");
                h.Timeout = 20;
                w.Restart();
                int mine = s.NewTicket();
                Thread t = new Thread(delegate() { s.Start(mine); });
                t.Start();
                Thread.Sleep(400);
                s.Disconnect();
                Ok(t.Join(3000), "a telnet connection can be cancelled");
                s.Dispose();
            }
            Eq(Session.ExplainTelnet("exit closed", "Username: x\r\nPassword: \r\n% Login invalid\r\n", false), L.T("failLogin"), "a refused telnet login is explained");
            Eq(Session.ExplainTelnet("exit closed", "Switch#exit", true), null, "a normal telnet logout has no reason");
            Host o = new Host();
            o.Kind = "telnet"; o.Address = "10.0.0.1"; o.Port = 23;
            Eq(o.Clone().Target, "10.0.0.1", "telnet port 23 is not shown");
            o.Raw = true; o.Port = 4001;
            Ok(o.Clone().Raw && o.Clone().Target == "10.0.0.1:4001", "raw tcp is saved");
        }

        private static void TestFiles()
        {
            Store.Hosts.Clear();
            Host a = new Host();
            a.Name = "First";
            Store.Hosts.Add(a);
            Store.Settings.LabV2 = true;
            Store.SaveSettings();
            Store.SaveHosts();
            a.Name = "Second";
            Store.SaveHosts();
            string path = Path.Combine(Program.DataDir, "hosts.json");
            foreach (string bad in new[] { "", "{ \"hosts\": [ { \"name\"", "\0\0\0\0" })
            {
                a = Store.Hosts[0];
                a.Name = "First";
                Store.SaveHosts();
                a.Name = "Second";
                Store.SaveHosts();
                File.WriteAllText(path, bad);
                Store.Restored = false;
                Store.Load();
                Ok(Store.Hosts.Count == 1 && Store.Restored, "a damaged list comes back from its previous copy");
            }
            Store.Hosts[0].Name = "Third";
            FileStream held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            Thread free = new Thread(delegate() { Thread.Sleep(120); held.Dispose(); });
            free.Start();
            Store.SaveHosts();
            free.Join();
            Ok(File.ReadAllText(path).Contains("Third"), "saving waits for a file in use");
            Store.Hosts.Clear();
            Store.Restored = false;
        }

        private static void TestDeploy()
        {
            Session s = DemoSession("C9300-48P");
            Ok(s.CursorLine.EndsWith("#"), "auto enable");
            List<PortStatus> found = Deployer.Detect(s);
            Eq(found.Count, 56, "detect count");
            Host h = s.Host;
            foreach (PortStatus p in found) h.Ports.Add(new PortInfo(p.Port, p.Name));

            Template t = new Template();
            t.Name = "Wifi-Hotspot";
            t.Body = "description {{description}}\nswitchport mode trunk\nswitchport trunk allowed vlan {{vlan}}\nspanning-tree portfast trunk\nno shutdown";
            Dictionary<string, string> v = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            v["description"] = "Wifi AP";
            v["vlan"] = "2";
            List<string> ports = Ports.Expand("Gi1/0/3-9, Gi1/0/11, Gi1/0/13, Gi1/0/15, Gi1/0/17, Gi1/0/47", null);
            DeployPlan plan = DeployPlan.FromTemplate(h, t, v, ports, "range");
            plan.Backup = true; plan.Check = true; plan.Verify = true; plan.WriteMemory = true;
            Deployer d = new Deployer(s, plan);
            d.Run();
            Eq(d.Entry.Overall, "ok", "range deploy overall");
            Eq(d.Entry.Count("ok"), 12, "range deploy count");
            Ok(d.Entry.WroteMemory, "write memory");
            Ok(File.Exists(d.Entry.Backup) && d.Entry.CanGoBack, "backup file");
            ConfigFile keptFile = ConfigFile.Parse(File.ReadAllText(d.Entry.Backup));
            Ok(keptFile.Ports.Count == 12 && keptFile.Ports["Gi1/0/47"].Contains("shutdown"), "backup holds the chosen ports");
            PortResult r47 = d.Entry.Results.Find(delegate(PortResult r) { return r.Port == "Gi1/0/47"; });
            Ok(r47.Before.Contains("shutdown") && !r47.After.Contains("\nshutdown") && r47.After.Contains("allowed vlan 2"), "before after captured");
            foreach (string line in Cisco.SplitLines(d.Entry.Transcript)) if (line.Contains("interface range")) { Ok(line.Contains(" , "), "range syntax sent"); break; }

            Template pr = new Template();
            pr.Name = "Printer";
            pr.Body = "description Printer {{port}}\nswitchport access vlan 30\nswitchport mode access\nswitchport trunk allowed vlan 99999";
            DeployPlan plan2 = DeployPlan.FromTemplate(h, pr, v, new[] { "Gi1/0/20", "Gi1/0/21" }, "single");
            plan2.Reset = true; plan2.Verify = true;
            Deployer d2 = new Deployer(s, plan2);
            d2.Run();
            Eq(d2.Entry.Count("failed"), 2, "single deploy catches invalid line");
            Ok(d2.Entry.Results[0].Message.Contains("99999"), "single deploy error message");
            Ok(d2.Entry.Results[0].After.Contains("description Printer Gi1/0/20"), "port variable rendered");

            DeployPlan back = Deployer.RollbackPlan(d.Entry, h);
            Ok(back.WriteMemory && back.Ports.Count == 12, "rollback saves startup when the deploy did");
            Deployer d3 = new Deployer(s, back);
            d3.Run();
            Eq(d3.Entry.Overall, "ok", "rollback overall");
            PortResult b47 = d3.Entry.Results.Find(delegate(PortResult r) { return r.Port == "Gi1/0/47"; });
            Ok(b47.After.Contains("shutdown") && b47.After.Contains("vlan 999"), "rollback restored");

            s.BeginBusy("x");
            s.RequestStop();
            bool stopped = false;
            try { s.Run("show version", 5000); } catch (StopException) { stopped = true; }
            s.EndBusy();
            Ok(stopped, "stop request");
            s.Dispose();

            Session s2 = DemoSession("WS-C2960X-24PS-L");
            Ok(s2.CursorLine.EndsWith("#") || s2.CursorLine.EndsWith(">"), "2960 prompt");
            s2.Host.Enable = "";
            List<PortStatus> f2 = Deployer.Detect(s2);
            Eq(f2.Count, 29, "2960 detect");
            string o = s2.Run("show running-config", 20000);
            Ok(o.Contains("hostname SW-FLOOR2") && o.Trim().EndsWith("end"), "long output through pager");
            s2.Dispose();
        }
    }

    internal static class DevRender
    {
        [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

        public static void Run(string dir, List<string> args)
        {
            Directory.CreateDirectory(dir);
            Program.Rendering = true;
            try { Application.EnableVisualStyles(); } catch { }
            try { Application.SetCompatibleTextRenderingDefault(false); } catch { }
            string[] themes = args.Contains("--dark-only") ? new[] { "dark" } : args.Contains("--light-only") ? new[] { "light" } : new[] { "light", "dark" };
            string[] langs = args.Contains("--fr") ? new[] { "en", "fr" } : new[] { "en" };
            int w = 1320, h = 840;
            int wi = args.IndexOf("--size");
            if (wi >= 0 && wi + 2 < args.Count) { w = int.Parse(args[wi + 1]); h = int.Parse(args[wi + 2]); }
            Store.Settings.WindowW = w;
            Store.Settings.WindowH = h;
            Store.Settings.Maximized = false;
            if (args.Contains("--samples") && Store.Hosts.Count == 0) 
            {
                Samples.AddHosts();
                string[] places = { "Head office/Floor 1", "Head office/Floor 2", "Head office", "Warehouse" };
                for (int i = 0; i < Store.Hosts.Count; i++) Store.Hosts[i].Group = Store.EnsureFolder(places[i % places.Length]);
                Store.SaveHosts();
            }
            if (args.Contains("--window")) { WindowCheck(); return; }
            int fi = args.IndexOf("--fallback");
            if (fi >= 0) { FallbackCheck(dir, int.Parse(args[fi + 1])); return; }
            if (args.Contains("--telnet")) { int ti = args.IndexOf("--telnet"), tp; TelnetCheck(dir, ti + 1 < args.Count && int.TryParse(args[ti + 1], out tp) ? tp : 0); return; }
            if (args.Contains("--many")) { ManyCheck(dir, args.Contains("--fr")); return; }
            int ri = args.IndexOf("--rdp");
            if (ri >= 0) { RdpCheck(dir, int.Parse(args[ri + 1])); return; }
            MainForm f = new MainForm(0);
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-32000 + 10, 10);
            f.ShowInTaskbar = false;
            f.Show();
            f.Size = new Size(Ui.D(w), Ui.D(h));
            Pump(300);
            Host lab = Store.Hosts.Count > 0 ? Store.Hosts[0] : null;
            if (lab != null && args.Contains("--live"))
            {
                f.Switches.Connect(lab);
                WaitFor(delegate { Session s = Sessions.For(lab.Id); return s != null && s.State == SessionState.Connected && s.AtPrompt; }, 15000);
                Pump(800);
                WaitFor(delegate { return Sessions.StatusTime.ContainsKey(lab.Id) && !Sessions.For(lab.Id).Busy; }, 15000);
                WaitFor(delegate { return Sessions.Configs.ContainsKey(lab.Id); }, 15000);
                Pump(400);
                f.Switches.Visual.SelectPorts(new[] { "Gi1/0/5" });
                Shot(f, Path.Combine(dir, "visual-one.png"));
                if (args.Contains("--perf") || args.Contains("--typing")) f.Switches.SetView(false);
                Pump(300);
                if (args.Contains("--perf"))
                {
                    TerminalView tv = FindTerm(f);
                    Session ps = Sessions.For(lab.Id);
                    System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < 20; i++) ps.UserSend("show interfaces status\r");
                    Pump(1500);
                    System.Reflection.MethodInfo op = typeof(TerminalView).GetMethod("OnPaint", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    using (Bitmap bmp = new Bitmap(tv.Width, tv.Height))
                    using (Graphics gg = Graphics.FromImage(bmp))
                    {
                        sw.Restart();
                        for (int i = 0; i < 30; i++) op.Invoke(tv, new object[] { new PaintEventArgs(gg, new Rectangle(0, 0, tv.Width, tv.Height)) });
                    }
                    Console.WriteLine("TERM size " + tv.Width + "x" + tv.Height + " cols " + ps.Term.Cols + " rows " + ps.Term.Rows);
                    Console.WriteLine("PAINT avg ms " + (sw.ElapsedMilliseconds / 30.0));
                    long start = ps.Term.CursorAbs;
                    sw.Restart();
                    for (int i = 0; i < 60; i++)
                    {
                        Key(tv, 0x0D);
                        DateTime until = DateTime.Now.AddMilliseconds(33);
                        while (DateTime.Now < until) { Application.DoEvents(); Thread.Sleep(1); }
                    }
                    long sentAt = sw.ElapsedMilliseconds;
                    long lagEnd = sentAt;
                    while (ps.Term.CursorAbs - start < 60 && sw.ElapsedMilliseconds < sentAt + 10000) { Application.DoEvents(); Thread.Sleep(1); lagEnd = sw.ElapsedMilliseconds; }
                    Console.WriteLine("ENTER x60 sent in " + sentAt + " ms, all prompts after " + lagEnd + " ms, lines " + (ps.Term.CursorAbs - start));
                }
                if (args.Contains("--typing"))
                {
                    TerminalView tv = FindTerm(f);
                    if (tv != null)
                    {
                        Type("sh vlan br\r", tv);
                        Pump(800);
                        Type("conf t\rint gi1/0/2", tv);
                        Key(tv, 0x09);
                        Type("?", tv);
                        Pump(400);
                        Type("\rdesc Typed by keys\rend\rsh run int gi1/0/2\r", tv);
                        Pump(1200);
                        Shot(f, Path.Combine(dir, "typing.png"));
                        Session ts = Sessions.For(lab.Id);
                        Console.WriteLine("TYPING " + (ts.Term.Text(ts.Term.FirstAbs, ts.Term.EndAbs).Contains("description Typed by keys") ? "OK" : "FAIL"));
                    }
                    else Console.WriteLine("TYPING no terminal");
                }
                if (args.Contains("--clicks")) { Clicks(f, lab, dir); Sessions.CloseAll(); f.Close(); f.Dispose(); return; }
                if (args.Contains("--scenario"))
                {
                    Session ses = Sessions.For(lab.Id);
                    List<PortStatus> found = null;
                    Thread t = new Thread(delegate() { try { found = Deployer.Detect(ses); } catch (Exception ex) { Log.Error("render detect: " + ex.Message); } });
                    t.Start();
                    while (t.IsAlive) Pump(50);
                    if (found != null)
                    {
                        lab.Ports.Clear();
                        foreach (PortStatus st in found) lab.Ports.Add(new PortInfo(st.Port, st.Name));
                        lab.PortsAsked = true;
                        Store.ReplaceHost(lab);
                    }
                    ses.Run("show version", 5000);
                    Template wifi = Store.Templates.Find(delegate(Template x) { return x.Name == "Wifi-Hotspot"; });
                    f.Deploy.Prepare(lab, Ports.Expand("Gi1/0/3-9, Gi1/0/11-12, Gi1/0/47", null), wifi == null ? null : wifi.Id);
                    f.SelectTab(1);
                    Pump(300);
                    Shot(f, Path.Combine(dir, "scenario-deploy-1-setup.png"));
                    f.Deploy.ShowPortsStep();
                    Pump(300);
                    Shot(f, Path.Combine(dir, "scenario-deploy-2-ports.png"));
                    f.Deploy.Prepare(lab, Ports.Expand("Gi1/0/3-9, Gi1/0/11-12, Gi1/0/47", null), wifi == null ? null : wifi.Id);
                    f.Deploy.ShowPortsStep();
                    Pump(200);
                    f.Deploy.DeployOrStop();
                    Pump(700);
                    Shot(f, Path.Combine(dir, "scenario-deploy-running.png"));
                    WaitFor(delegate { return DeployPage.Run != null && DeployPage.Run.Done; }, 60000);
                    Pump(600);
                    f.SelectTab(0);
                    f.Switches.ShowSessionFor(lab.Id);
                    Pump(4800);
                }
            }
            foreach (string theme in themes)
            {
                foreach (string lang in langs)
                {
                    L.Lang = lang;
                    Store.Settings.Language = lang;
                    Theme.Apply(theme, "dark");
                    Pump(200);
                    f.Rebuild();
                    Pump(300);
                    string prefix = Path.Combine(dir, theme + "-" + lang + "-");
                    for (int t = 0; t < 5; t++)
                    {
                        f.SelectTab(t);
                        if (t == 0 && lab != null && Sessions.For(lab.Id) != null) f.Switches.ShowSessionFor(lab.Id);
                        if (t == 0 && f.Switches.Visual != null) f.Switches.Visual.SelectPorts(Ports.Expand("Gi1/0/3-5", null));
                        f.HideToast();
                        Pump(350);
                        Shot(f, prefix + t + "-" + new[] { "switches", "deploy", "templates", "settings", "about" }[t] + ".png");
                        if (t == 0 && f.Switches.Visual != null)
                        {
                            f.Switches.SetView(false);
                            Pump(300);
                            Shot(f, prefix + "0c-console.png");
                            f.Switches.SetView(true);
                        }
                        if (t == 2)
                        {
                            Template port = Store.Templates.Find(delegate(Template x) { return !x.ForSwitch; });
                            if (port != null) { f.Templates.Select(port.Id); Pump(300); Shot(f, prefix + "2b-port-template.png"); }
                        }
                        if (t == 3)
                        {
                            foreach (Control c in AllControls(f)) { ScrollPanel sp = c as ScrollPanel; if (sp != null) sp.ScrollTo(sp.Max); }
                            Pump(300);
                            Shot(f, prefix + "3b-settings-end.png");
                        }
                    }
                    if (lab != null)
                    {
                        f.SelectTab(0);
                        f.Switches.SelectHost(lab.Id);
                        Pump(300);
                        Shot(f, prefix + "0b-overview.png");
                    }
                }
            }
            if (args.Contains("--dialogs"))
            {
                foreach (string theme in themes)
                {
                    Theme.Apply(theme, "dark");
                    L.Lang = "en";
                    f.Rebuild();
                    Pump(200);
                    DialogShot(f, new HostDialog(lab), Path.Combine(dir, theme + "-dlg-host.png"));
                    DialogShot(f, new HostDialog(null), Path.Combine(dir, theme + "-dlg-host-new.png"));
                    L.Lang = args.Contains("--fr") ? "fr" : "en";
                    Template at = Store.Templates.Find(delegate(Template x) { return x.Ask.Count > 0; });
                    if (at != null)
                    {
                        DialogShot(f, new ValuesForm(at, at.Defaults), Path.Combine(dir, theme + "-dlg-values.png"));
                        DialogShot(f, new QuickDeployForm(lab, new List<string>(new[] { "Gi1/0/5" })), Path.Combine(dir, theme + "-dlg-quick.png"));
                    }
                    DialogShot(f, new ChoiceForm(L.F("importSwitchesTitle", 6), L.T("importSwitchesText"), false), Path.Combine(dir, theme + "-dlg-import-switches.png"));
                    ExportForm ef = new ExportForm(6);
                    ef.Choose(true);
                    DialogShot(f, ef, Path.Combine(dir, theme + "-dlg-export.png"));
                    DialogShot(f, new UnlockForm(new SwitchFile()), Path.Combine(dir, theme + "-dlg-unlock.png"));
                    foreach (string k in new[] { "ssh", "telnet", "serial", "rdp" }) DialogShot(f, new AdvancedForm(new Host(), k), Path.Combine(dir, theme + "-dlg-adv-" + k + ".png"));
                    Host old = new Host();
                    old.Kind = "telnet"; old.Name = "Old switch"; old.Address = "10.0.0.9"; old.Port = 23; old.Username = "admin";
                    DialogShot(f, new HostDialog(old), Path.Combine(dir, theme + "-dlg-host-telnet.png"));
                    Host pc = new Host();
                    pc.Kind = "rdp"; pc.Name = "Server"; pc.Address = "10.0.0.8"; pc.Port = 3389; pc.Username = "OFFICE\\admin";
                    DialogShot(f, new HostDialog(pc), Path.Combine(dir, theme + "-dlg-host-rdp.png"));
                    DialogShot(f, new BackupForm(lab ?? new Host()), Path.Combine(dir, theme + "-dlg-backup.png"));
                    ConfigFile saved = new ConfigFile(), current = new ConfigFile();
                    saved.Host = "SW-FLOOR1";
                    saved.Date = "2026-12-20 14:05";
                    List<PortStatus> live = new List<PortStatus>();
                    foreach (DemoIf di in DemoSwitch.Factory("C9300-48P").Ifs)
                    {
                        saved.Ports[di.Name] = new List<string>(di.Lines);
                        current.Ports[di.Name] = new List<string>(di.Lines);
                        PortStatus ps = new PortStatus();
                        ps.Port = di.Name;
                        ps.Status = "connected";
                        ps.Vlan = di.Name == "Gi1/0/12" ? "trunk" : "10";
                        live.Add(ps);
                    }
                    for (int i = 1; i <= 24; i++) saved.Ports["Gi2/0/" + i] = new List<string>();
                    for (int i = 5; i <= 12; i++) saved.Ports["Gi1/0/" + i].Add("description Office");
                    saved.Vlans[50] = "Cameras";
                    DialogShot(f, new ImportForm(lab ?? new Host(), saved, saved.Against(current), live), Path.Combine(dir, theme + "-dlg-import.png"));
                    L.Lang = "en";
                    if (lab != null) DialogShot(f, new ChoiceForm(lab), Path.Combine(dir, theme + "-dlg-choice.png"));
                    DialogShot(f, new MessageForm("Deploy now?", "Wifi-Hotspot will be applied to 12 ports on Lab Core 9300:\nGi1/0/3-9, Gi1/0/11\n\nSwitchsmith will type 24 commands.", "rocket_launch", Theme.P.Orange, Theme.P.OrangeSoft, false, "Deploy on 12 ports", "Cancel", false), Path.Combine(dir, theme + "-dlg-confirm.png"));
                    StringBuilder cmds = new StringBuilder();
                    cmds.AppendLine("configure terminal");
                    for (int i = 1; i <= 20; i++) { cmds.AppendLine("interface Gi1/0/" + i); cmds.AppendLine(" description Wifi-Hotspot"); cmds.AppendLine(" switchport mode trunk"); cmds.AppendLine(" exit"); }
                    DialogShot(f, new CommandsForm(cmds.ToString().Replace("\r", "")), Path.Combine(dir, theme + "-dlg-commands.png"));
                    DialogShot(f, new WelcomeForm(), Path.Combine(dir, theme + "-dlg-welcome.png"));
                    Host stack = Store.Hosts.Find(delegate(Host x) { return x.DemoModel.EndsWith("-STACK"); });
                    if (stack != null)
                    {
                        stack.Ports.Clear();
                        foreach (DemoIf di in DemoSwitch.Factory(stack.DemoModel).Ifs) stack.Ports.Add(new PortInfo(di.Name, ""));
                        f.SelectTab(1);
                        f.Deploy.Prepare(stack, Ports.Expand("Gi1/0/1-6, Gi2/0/10-14", null), null);
                        f.Deploy.ShowPortsStep();
                        Pump(300);
                        Shot(f, Path.Combine(dir, theme + "-stack-ports.png"));
                    }
                    DialogShot(f, new MessageForm("Could not read the ports", "The switch did not show its prompt in time.", null, Color.Empty, Color.Empty, true, "OK", null, false), Path.Combine(dir, theme + "-dlg-problem.png"));
                    DialogShot(f, new MessageForm(L.T("updateTitle"), L.T("updateText"), "download", Theme.P.Orange, Theme.P.OrangeSoft, false, L.T("updateNow"), L.T("later"), false), Path.Combine(dir, theme + "-dlg-update.png"));
                }
            }
            Sessions.CloseAll();
            f.Close();
            f.Dispose();
        }

        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);

        private static void Mouse(Control c, int msg, int x, int y, int keys)
        {
            SendMessage(c.Handle, msg, (IntPtr)keys, (IntPtr)((y << 16) | (x & 0xFFFF)));
        }

        private static void Click(Control c, int x, int y)
        {
            Mouse(c, 0x200, x, y, 0);
            Mouse(c, 0x201, x, y, 1);
            Mouse(c, 0x202, x, y, 0);
            Pump(60);
        }

        private static void Say(bool ok, string name)
        {
            Console.WriteLine((ok ? "OK    " : "FAIL  ") + name);
        }

        private static T Find<T>(Control root, Predicate<T> match) where T : Control
        {
            foreach (Control c in AllControls(root)) { T t = c as T; if (t != null && t.Visible && match(t)) return t; }
            return null;
        }

        private static int RowY(ItemList list, Predicate<object> match)
        {
            return list.Items.FindIndex(match) * Ui.D(35) + Ui.D(17) - list.Offset;
        }

        private static void Idle(Host h)
        {
            Pump(300);
            WaitFor(delegate { Session s = Sessions.For(h.Id); return s != null && !s.Busy; }, 15000);
            Pump(300);
        }

        private static void Clicks(MainForm f, Host lab, string dir)
        {
            ItemList list = Find<ItemList>(f.Switches, delegate(ItemList l) { return l.CanDrag != null; });
            Predicate<object> ware = delegate(object o) { FolderRow r = o as FolderRow; return r != null && r.Path == "Warehouse"; };
            int all = list.Items.Count;
            int y = RowY(list, ware);
            Click(list, Ui.D(120), y);
            Say(list.Items.Count == all && list.SelectedItem is FolderRow, "a click selects a folder without closing it");
            Click(list, Ui.D(22), y);
            Say(list.Items.Count == all - 1, "a click on the arrow closes it");
            Click(list, Ui.D(120), y);
            Mouse(list, 0x203, Ui.D(120), y, 1);
            Mouse(list, 0x202, Ui.D(120), y, 0);
            Pump(80);
            Say(list.Items.Count == all, "a double click opens it");
            Host moved = Store.Hosts.Find(delegate(Host h) { return h.Group == "Head office"; });
            int from = RowY(list, delegate(object o) { return o == moved; });
            y = RowY(list, ware);
            Mouse(list, 0x201, Ui.D(120), from, 1);
            for (int i = 1; i <= 5; i++) { Mouse(list, 0x200, Ui.D(120), from + (y - from) * i / 5, 1); Pump(20); }
            Mouse(list, 0x202, Ui.D(120), y, 0);
            Pump(100);
            Say(moved.Group == "Warehouse", "a switch is dragged into a folder");
            Action<int, int, string> drag = delegate(int a, int b, string shot)
            {
                Mouse(list, 0x201, Ui.D(120), a, 1);
                for (int i = 1; i <= 5; i++) { Mouse(list, 0x200, Ui.D(120), a + (b - a) * i / 5, 1); Pump(20); }
                if (shot != null) Shot(f, Path.Combine(dir, shot));
                Mouse(list, 0x202, Ui.D(120), b, 0);
                Pump(100);
            };
            Func<string, Predicate<object>> named = delegate(string n) { return delegate(object o) { FolderRow r = o as FolderRow; return r != null && r.Path == n; }; };
            drag(RowY(list, delegate(object o) { return o == moved; }), Ui.D(3), "drag-top.png");
            Say(list.Items[0] == moved && moved.Group == "", "a switch is dragged above the first folder");
            drag(RowY(list, ware), Ui.D(3), null);
            Say(ware(list.Items[0]) && list.Items.IndexOf(moved) > 0 && list.SelectedItem == list.Items[0], "a folder is dragged to the top");
            drag(RowY(list, named("Head office/Floor 2")), RowY(list, named("Head office/Floor 1")) - Ui.D(14), "drag-between.png");
            Say(list.Items.FindIndex(named("Head office/Floor 2")) < list.Items.FindIndex(named("Head office/Floor 1")), "folders inside a folder change places");
            drag(RowY(list, named("Head office/Floor 2")), RowY(list, ware), "drag-into.png");
            Say(Store.FindFolder("Warehouse/Floor 2") != null, "a folder is dragged into another one");
            drag(RowY(list, named("Warehouse/Floor 2")), RowY(list, named("Head office")) - Ui.D(14), null);
            Say(Store.FindFolder("Floor 2") != null && list.Items.FindIndex(named("Floor 2")) < list.Items.FindIndex(named("Head office")), "a folder comes back out");
            drag(RowY(list, named("Head office")), RowY(list, named("Head office/Floor 1")), null);
            Say(Store.FindFolder("Head office/Floor 1") != null, "a folder does not go inside itself");
            drag(RowY(list, named("Floor 2")), list.Items.Count * Ui.D(35) + Ui.D(20), null);
            Say(Store.Level("")[Store.Level("").Count - 1] as string == "Floor 2", "below the last row goes to the end");
            JObj top = null;
            foreach (JObj j in Json.ParseObj(File.ReadAllText(Path.Combine(Program.DataDir, "hosts.json"))).Objs("order")) if (j.Str("in") == "") top = j;
            Say(top != null && string.Join("|", top.Strs("items").ToArray()) == string.Join("|", Store.Keys("").ToArray()), "the order is saved");
            drag(RowY(list, named("Floor 2")), RowY(list, named("Head office")), null);

            Predicate<ItemList> panel = delegate(ItemList l) { return l != list && l.Parent is Card; };
            Click(list, Ui.D(120), RowY(list, delegate(object o) { FolderRow r = o as FolderRow; return r != null && r.Path == "Head office"; }));
            ItemList inside = Find<ItemList>(f.Switches, panel);
            Say(inside != null && inside.Items.Count == Store.Hosts.FindAll(delegate(Host h) { return h.Group.StartsWith("Head office"); }).Count, "a folder shows its switches, subfolders included");
            Shot(f, Path.Combine(dir, "clicks-folder.png"));
            f.Switches.ShowSessionFor(lab.Id);
            y = RowY(list, ware);
            Click(list, Ui.D(22), y);
            Say(f.Switches.ActiveSessionHostId == lab.Id, "the arrow does not leave the open switch");
            Click(list, Ui.D(22), RowY(list, ware));
            for (int i = 1; i <= 25; i++) { Host extra = new Host(); extra.Name = "Access " + i.ToString("00"); extra.Kind = "demo"; extra.DemoModel = "C9200L-48P-4X"; extra.Group = "Warehouse"; Store.Hosts.Add(extra); }
            Store.SaveHosts();
            Click(list, Ui.D(120), RowY(list, ware));
            inside = Find<ItemList>(f.Switches, panel);
            Say(inside != null && inside.Total > inside.Height, "a long folder scrolls");
            inside.Offset = 100000;
            Pump(100);
            Say(inside.Offset == inside.Total - inside.Height, "it scrolls to the last switch");
            Shot(f, Path.Combine(dir, "clicks-folder-long.png"));
            Host wanted = (Host)inside.Items[inside.Items.Count - 1];
            Click(inside, inside.Width - Ui.D(154), inside.Height - Ui.D(24));
            Say(f.Switches.ActiveSessionHostId == wanted.Id, "Connect in the folder opens the switch");
            Idle(wanted);
            Sessions.Close(Sessions.For(wanted.Id));
            Store.Hosts.RemoveAll(delegate(Host h) { return h.Name.StartsWith("Access "); });
            Store.Folders.Add("Empty");
            Store.SaveHosts();
            Click(list, Ui.D(120), RowY(list, delegate(object o) { FolderRow r = o as FolderRow; return r != null && r.Path == "Empty"; }));
            Shot(f, Path.Combine(dir, "clicks-folder-empty.png"));
            Say(Find<EmptyState>(f.Switches, delegate(EmptyState x) { return true; }) != null, "an empty folder says so");
            Store.DeleteFolder("Empty");
            Store.SaveHosts();

            Template video = new Template();
            video.Name = "Videosurveillance";
            video.Icon = "videocam";
            video.Body = "description {{equipment}} - {{equipment.code}}{{number}}\nswitchport mode access\nswitchport access vlan 40";
            VarSpec eq = new VarSpec();
            eq.Kind = "list";
            eq.Choices.AddRange(new[] { "Camera = C", "Haut-parleur = HP", "Visiophone = V" });
            VarSpec nb = new VarSpec();
            nb.Kind = "number";
            nb.Min = 1;
            nb.Max = 99;
            nb.Digits = 2;
            video.Specs["equipment"] = eq;
            video.Specs["number"] = nb;
            video.Ask.Add("equipment");
            video.Ask.Add("number");
            video.Defaults["equipment"] = "Camera";
            Store.Templates.Add(video);
            Store.SaveTemplates();
            DialogShot(f, new ValuesForm(video, video.Defaults), Path.Combine(dir, "clicks-values-kinds.png"));
            ValuesForm vf = new ValuesForm(video, video.Defaults);
            vf.StartPosition = FormStartPosition.Manual;
            vf.Location = new Point(-32000 + 10, 10);
            vf.ShowInTaskbar = false;
            vf.Show(f);
            Pump(300);
            ValuesPane vp = Find<ValuesPane>(vf, delegate(ValuesPane x) { return true; });
            TextField numField = Find<TextField>(vp, delegate(TextField x) { return true; });
            Dictionary<string, string> got = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            numField.Text = "150";
            Say(!vp.Read(got), "a number above the maximum is refused");
            numField.Text = "7";
            Say(vp.Read(got) && got["equipment"] == "Camera" && got["number"] == "7", "a list choice and a number are read");
            vf.Close();
            vf.Dispose();
            DialogShot(f, new VarForm("number", nb), Path.Combine(dir, "clicks-var-number.png"));
            using (VarForm lf = new VarForm("equipment", eq))
            {
                CodeBox cb = (CodeBox)AllControls(lf).Find(delegate(Control x) { return x is CodeBox; });
                Say(cb.Text == "Camera = C\nHaut-parleur = HP\nVisiophone = V", "the list dialog shows the choices");
            }
            DialogShot(f, new VarForm("equipment", eq), Path.Combine(dir, "clicks-var-list.png"));
            VarSpec grey = new VarSpec();
            grey.Hint = "Enter the number";
            DialogShot(f, new VarForm("lapi_id", grey), Path.Combine(dir, "clicks-var-text.png"));
            Template lapi = new Template();
            lapi.Name = "LAPI";
            lapi.Body = "description LAPI {{lapi_id}}";
            lapi.Specs["lapi_id"] = grey;
            lapi.Ask.Add("lapi_id");
            DialogShot(f, new ValuesForm(lapi, lapi.Defaults), Path.Combine(dir, "clicks-values-grey.png"));
            string sent = string.Join("|", f.Deploy.Preview(lab, new List<string> { "Gi1/0/20" }, video, got).Script().ToArray());
            Say(sent.StartsWith("configure terminal|interface") && sent.Contains("description Camera - C07"), "the commands can be seen before deploying on a port");
            Form typing = new Form();
            typing.StartPosition = FormStartPosition.Manual;
            typing.Location = new Point(-31000, 10);
            typing.ShowInTaskbar = false;
            CodeBox code = new CodeBox("vlan 10", false);
            code.Dock = DockStyle.Fill;
            typing.Controls.Add(code);
            typing.Show(f);
            Pump(400);
            code.Box.Select(0, 0);
            Native.SendMessage(code.Box.Handle, 0x100, new IntPtr(0x2D), new IntPtr(0x01520001));
            Native.SendMessage(code.Box.Handle, 0x101, new IntPtr(0x2D), IntPtr.Zero);
            foreach (char ch in "no ") Native.SendMessage(code.Box.Handle, 0x102, new IntPtr(ch), IntPtr.Zero);
            Pump(400);
            Say(code.Text == "no vlan 10", "the Insert key does not make typing erase text (" + code.Text + ")");
            typing.Dispose();
            f.SelectTab(2);
            f.Templates.Select(video.Id);
            Pump(400);
            Shot(f, Path.Combine(dir, "clicks-video-template.png"));
            f.SelectTab(1);
            f.Deploy.RunNow(lab, new List<string> { "Gi1/0/20" }, video, got);
            WaitFor(delegate { return DeployPage.Run != null && DeployPage.Run.Done; }, 30000);
            Pump(500);
            f.SelectTab(0);
            f.Switches.ShowSessionFor(lab.Id);
            Pump(1200);
            Idle(lab);
            Say(PortFacts.Of(Sessions.ConfigOf(lab.Id, "Gi1/0/20"), null).Description == "Camera - C07", "the port gets Camera - C07");

            f.Switches.ShowSessionFor(lab.Id);
            Idle(lab);
            Btn off = Find<Btn>(f.Switches.Visual, delegate(Btn b) { return b.Text == L.T("portOff"); });
            Say(off == null, "no port action before a port is picked");
            Faceplate plate = Find<Faceplate>(f.Switches.Visual, delegate(Faceplate p) { return true; });
            Click(plate, Ui.D(18), Ui.D(36));
            Say(f.Switches.Visual.Chosen.Count == 1, "a click picks one port");
            string port = f.Switches.Visual.Chosen[0];
            off = Find<Btn>(f.Switches.Visual, delegate(Btn b) { return b.Text == L.T("portOff"); });
            Click(off, 10, 10);
            Idle(lab);
            Say(Sessions.StatusOf(lab.Id)[port].Status == "disabled" && Sessions.ConfigOf(lab.Id, port).Contains("shutdown"), "Disable turns the port off");
            Shot(f, Path.Combine(dir, "clicks-off.png"));
            Btn on = Find<Btn>(f.Switches.Visual, delegate(Btn b) { return b.Text == L.T("portOn"); });
            Click(on, 10, 10);
            Idle(lab);
            Say(Sessions.StatusOf(lab.Id)[port].Status != "disabled", "Enable turns it on again");
            f.Switches.PortAction(Sessions.For(lab.Id), "trunk", new List<string> { port }, Sessions.StatusOf(lab.Id));
            Idle(lab);
            Say(PortFacts.Of(Sessions.ConfigOf(lab.Id, port), null).Mode == "trunk", "the mode changes to trunk");

            f.Switches.SetView(false);
            Sessions.For(lab.Id).UserSend("conf t\rint " + port + "\rdescription From console\rend\r");
            Pump(900);
            f.Switches.SetView(true);
            Idle(lab);
            Say(PortFacts.Of(Sessions.ConfigOf(lab.Id, port), null).Description == "From console", "console changes show in the visual view");

            Btn deploy = Find<Btn>(f.Switches, delegate(Btn b) { return b.Text == L.T("deploy") && !f.Switches.Visual.Contains(b); });
            Say(deploy != null, "Deploy stays in the toolbar");
            Click(deploy, 10, 10);
            Say(f.Tab == 1, "the toolbar Deploy opens the deploy page");
            Template wifi = Store.Templates.Find(delegate(Template x) { return x.Name == "Wifi-Hotspot"; });
            Dictionary<string, string> v = new Dictionary<string, string>(wifi.Defaults, StringComparer.OrdinalIgnoreCase);
            v["description"] = "Asked value";
            f.HideToast();
            f.Deploy.RunNow(lab, new List<string> { port }, wifi, v);
            WaitFor(delegate { return DeployPage.Run != null && DeployPage.Run.Done; }, 30000);
            Pump(700);
            Say(Find<Toast>(f, delegate(Toast t) { return true; }) == null, "no notification over the results");
            Shot(f, Path.Combine(dir, "clicks-results.png"));
            f.SelectTab(0);
            f.Switches.ShowSessionFor(lab.Id);
            Pump(1200);
            Idle(lab);
            Say(PortFacts.Of(Sessions.ConfigOf(lab.Id, port), null).Description == "Asked value", "the asked value is on the port");

            f.SelectTab(1);
            Btn undo = Find<Btn>(f.Deploy, delegate(Btn b) { return b.Text == L.T("rollback") && b.Visible; });
            Say(undo != null, "Roll back is offered after a deployment");
            if (undo != null) Click(undo, 10, 10);
            WaitFor(delegate { return DeployPage.Run != null && DeployPage.Run.Done; }, 30000);
            Pump(700);
            Shot(f, Path.Combine(dir, "clicks-rollback.png"));
            f.SelectTab(0);
            f.Switches.ShowSessionFor(lab.Id);
            Pump(1200);
            Idle(lab);
            Say(PortFacts.Of(Sessions.ConfigOf(lab.Id, port), null).Description == "From console", "Roll back restores the port");

            Template vlan = Store.Templates.Find(delegate(Template x) { return x.ForSwitch; });
            f.Deploy.Prepare(lab, null, vlan.Id);
            f.SelectTab(1);
            Pump(200);
            Shot(f, Path.Combine(dir, "clicks-switch-1.png"));
            f.Deploy.ShowPortsStep();
            Pump(300);
            Say(Find<Faceplate>(f.Deploy, delegate(Faceplate p) { return p.Selectable && p.Visible; }) == null, "a switch template has no ports to pick");
            Shot(f, Path.Combine(dir, "clicks-switch-2.png"));
            Click(Find<Btn>(f.Deploy, delegate(Btn b) { return b.Text == L.T("deployOnSwitch") && b.Visible; }), 10, 10);
            WaitFor(delegate { return DeployPage.Run != null && DeployPage.Run.Plan.Global && DeployPage.Run.Done; }, 30000);
            Pump(700);
            Shot(f, Path.Combine(dir, "clicks-switch-3.png"));
            Say(DeployPage.Run.Deployer.Entry.Overall == "ok", "the switch template is deployed");
            undo = Find<Btn>(f.Deploy, delegate(Btn b) { return b.Text == L.T("rollback") && b.Visible; });
            Click(undo, 10, 10);
            WaitFor(delegate { return DeployPage.Run.Plan.Undo != null && DeployPage.Run.Done; }, 30000);
            Pump(700);
            Shot(f, Path.Combine(dir, "clicks-switch-4.png"));
            Say(DeployPage.Run.Deployer.Entry.Overall == "ok", "the switch is rolled back");
            f.SelectTab(2);
            f.Templates.Select(vlan.Id);
            Pump(400);
            Shot(f, Path.Combine(dir, "clicks-switch-template.png"));

            wifi.OnePort = true;
            f.Deploy.Prepare(lab, new List<string> { "Gi1/0/1", "Gi1/0/2" }, wifi.Id);
            f.SelectTab(1);
            f.Deploy.ShowPortsStep();
            Pump(300);
            Faceplate pick = Find<Faceplate>(f.Deploy, delegate(Faceplate p) { return p.Selectable; });
            Say(pick.Single && pick.Selected.Count == 0, "a one port template refuses two ports");
            pick.SetSelection(new[] { "Gi1/0/1" });
            Click(pick, Ui.D(18) + Ui.D(42), Ui.D(36));
            Say(pick.Selected.Count == 1 && !pick.Selected.Contains("Gi1/0/1"), "picking another port replaces the first");
            Shot(f, Path.Combine(dir, "clicks-oneport.png"));
            wifi.OnePort = false;
        }

        private static List<Control> AllControls(Control c)
        {
            List<Control> r = new List<Control>();
            foreach (Control k in c.Controls) { r.Add(k); r.AddRange(AllControls(k)); }
            return r;
        }

        private static TerminalView FindTerm(Control c)
        {
            foreach (Control k in c.Controls)
            {
                if (k is TerminalView) return (TerminalView)k;
                TerminalView t = FindTerm(k);
                if (t != null) return t;
            }
            return null;
        }

        private static void Type(string text, TerminalView tv)
        {
            foreach (char ch in text)
            {
                if (ch == '\r') { Key(tv, 0x0D); continue; }
                SendMessage(tv.Handle, 0x102, (IntPtr)ch, IntPtr.Zero);
                Pump(15);
            }
        }

        private static void Key(TerminalView tv, int vk)
        {
            tv.Focus();
            Message m = Message.Create(tv.Handle, 0x100, (IntPtr)vk, IntPtr.Zero);
            if (!tv.PreProcessMessage(ref m)) SendMessage(tv.Handle, 0x100, (IntPtr)vk, IntPtr.Zero);
            Pump(30);
        }

        private static bool Sound(MainForm f, bool max)
        {
            RECT w;
            Native.GetWindowRect(f.Handle, out w);
            Size outer = new Size(w.Right - w.Left, w.Bottom - w.Top);
            Rectangle work = Screen.FromHandle(f.Handle).WorkingArea;
            Control close = f.Controls[f.Controls.Count - 1];
            foreach (Control c in AllControls(f)) if (c.Name == "close") close = c;
            Rectangle inner = f.RectangleToScreen(f.ClientRectangle);
            Rectangle x = close.RectangleToScreen(close.ClientRectangle);
            bool ok = max ? inner == work && new Rectangle(w.Left, w.Top, outer.Width, outer.Height) == work : inner.Size == outer && inner.Width < work.Width && inner.Height < work.Height;
            ok &= Native.IsZoomed(f.Handle) == max && (f.WindowState == FormWindowState.Maximized) == max;
            ok &= inner.Contains(x);
            if (!ok) Console.WriteLine("      outer " + outer + " inner " + inner + " work " + work + " close " + x + " zoomed " + Native.IsZoomed(f.Handle) + " state " + f.WindowState);
            return ok;
        }

        private static MainForm Open()
        {
            L.Lang = Store.Settings.Language;
            MainForm f = new MainForm(0);
            f.StartPosition = FormStartPosition.Manual;
            f.Show();
            Pump(400);
            return f;
        }

        private static void Held(ItemList l, int x, int y, Keys k)
        {
            ItemList.Held = k;
            Click(l, x, y);
            ItemList.Held = Keys.None;
        }

        private static void Press(Btn b)
        {
            typeof(Btn).GetMethod("OnClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(b, new object[] { EventArgs.Empty });
            Pump(60);
        }

        private static void ManyCheck(string dir, bool fr)
        {
            if (fr) Store.Settings.Language = "fr";
            Theme.Apply(fr ? "dark" : "light", "dark");
            Store.Hosts.Clear();
            Store.Folders.Clear();
            for (int i = 1; i <= 12; i++)
            {
                Host h = new Host();
                h.Name = "Access " + i.ToString("00");
                h.Kind = "demo";
                h.DemoModel = "C9200L-48P-4X";
                h.Password = Secret.Protect("cisco");
                h.Group = i > 8 ? Store.EnsureFolder("Site A") : "";
                Store.Hosts.Add(h);
            }
            Store.EnsureFolder("Site B/Floor 2");
            Store.SaveHosts();
            MainForm f = Open();
            ItemList list = Find<ItemList>(f.Switches, delegate(ItemList l) { return l.CanDrag != null; });
            Predicate<ItemList> panel = delegate(ItemList l) { return l != list && l.Parent is Card; };
            Func<string, int> at = delegate(string n) { return RowY(list, delegate(object o) { Host h = o as Host; FolderRow r = o as FolderRow; return h != null ? h.Name == n : r.Path == n; }); };
            Func<string, Host> host = delegate(string n) { return Store.Hosts.Find(delegate(Host h) { return h.Name == n; }); };
            int x = Ui.D(120);
            Click(list, x, at("Access 01"));
            Held(list, x, at("Access 03"), Keys.Control);
            Held(list, x, at("Access 04"), Keys.Control);
            ItemList shown = Find<ItemList>(f.Switches, panel);
            Say(list.Marked.Count == 3 && shown != null && shown.Items.Count == 3, "Ctrl picks several switches in the list");
            Shot(f, Path.Combine(dir, "many-tree.png"));
            Click(shown, shown.Width - Ui.D(120), Ui.D(28));
            Say(Sessions.All.Count == 0, "no connect while several are picked");
            Held(list, x, at("Access 04"), Keys.Control);
            Say(list.Marked.Count == 2, "Ctrl again removes one");
            Held(list, x, at("Access 06"), Keys.Shift);
            Say(list.Marked.Count >= 3, "Shift picks a range");
            Click(list, x, at("Access 02"));
            Say(list.Marked.Count == 0 && f.Switches.SelectedHostId == host("Access 02").Id, "a plain click goes back to one");
            Held(list, x, at("Access 03"), Keys.Control);
            int from = at("Access 03"), to = at("Site B/Floor 2");
            Mouse(list, 0x201, x, from, 1);
            for (int i = 1; i <= 5; i++) { Mouse(list, 0x200, x, from + (to - from) * i / 5, 1); Pump(20); }
            Mouse(list, 0x202, x, to, 0);
            Pump(100);
            Say(host("Access 02").Group == "Site B/Floor 2" && host("Access 03").Group == "Site B/Floor 2", "dragging one moves all the picked ones");
            Click(list, x, at("Access 02"));
            Held(list, x, at("Access 03"), Keys.Control);
            Press(Find<Btn>(f.Switches, delegate(Btn b) { return b.Text == L.T("delete") && b.Kind == BtnKind.Danger; }));
            Pump(200);
            Say(host("Access 02") == null && host("Access 03") == null && Store.Hosts.Count == 10, "the picked ones are deleted, the others stay");

            Click(list, x, at("Site A"));
            shown = Find<ItemList>(f.Switches, panel);
            Mouse(shown, 0x200, shown.Width - Ui.D(16) - Ui.D(17), Ui.D(28), 0);
            Pump(80);
            Shot(f, Path.Combine(dir, "many-folder.png"));
            Held(shown, x, Ui.D(28), Keys.Control);
            Held(shown, x, Ui.D(28) + Ui.D(58), Keys.Control);
            Say(shown.Marked.Count == 2, "Ctrl picks several in the folder");
            Shot(f, Path.Combine(dir, "many-folder-picked.png"));
            Press(Find<Btn>(f.Switches, delegate(Btn b) { return b.Text == L.T("delete") && b.Kind == BtnKind.Danger; }));
            Pump(200);
            shown = Find<ItemList>(f.Switches, panel);
            Say(Store.Hosts.Count == 8 && shown.Items.Count == 2, "they are deleted from the folder");
            DialogShot(f, new MoveForm(Store.Hosts.GetRange(0, 3)), Path.Combine(dir, "many-move.png"));
            string opened = null;
            System.Windows.Forms.Timer look = new System.Windows.Forms.Timer();
            look.Interval = 200;
            look.Tick += delegate { foreach (Form w in Application.OpenForms) if (w is HostDialog) { opened = "edit"; look.Stop(); w.Close(); return; } };
            look.Start();
            Click(shown, shown.Width - Ui.D(16) - Ui.D(34) - Ui.D(20), Ui.D(28));
            Pump(500);
            look.Dispose();
            Say(opened == "edit", "the pen opens the settings of the switch");

            foreach (Host h in Store.Hosts) f.Switches.Connect(h);
            Pump(300);
            WaitFor(delegate { return Sessions.All.TrueForAll(delegate(Session s) { return s.State == SessionState.Connected && !s.Busy; }); }, 40000);
            Say(Sessions.All.Count == 8, "eight switches are open");
            Shot(f, Path.Combine(dir, "many-tabs.png"));
            Pump(1500);
            System.Diagnostics.Process me = System.Diagnostics.Process.GetCurrentProcess();
            TimeSpan used = me.TotalProcessorTime;
            Pump(4000);
            me.Refresh();
            double cpu = (me.TotalProcessorTime - used).TotalMilliseconds / 4000 * 100;
            Say(cpu < 15, "eight open switches at rest use " + cpu.ToString("0.0") + "% of one core, " + me.WorkingSet64 / 1048576 + " MB");
            SessionStrip strip = Find<SessionStrip>(f.Switches, delegate(SessionStrip q) { return true; });
            Session first = Sessions.All[0], last = Sessions.All[7];
            Say(f.Switches.ActiveSessionHostId == last.Host.Id && strip.Shows(last), "the open tab stays visible when they do not all fit");
            f.Switches.ShowSessionFor(first.Host.Id);
            Pump(200);
            Say(strip.Shows(first), "a hidden tab comes back when it is opened");
            ContextMenuStrip menu = null;
            Mouse(strip, 0x204, strip.TabX(first), Ui.D(20), 2);
            Pump(200);
            menu = SwitchesPage.LastMenu;
            Say(menu != null && menu.Visible && menu.Items[0].Text == L.T("reconnect"), "right click on a tab opens its menu");
            MenuShot(menu, Path.Combine(dir, "many-tab-menu.png"));
            DateTime started = first.Started;
            menu.Items[0].PerformClick();
            menu.Close();
            WaitFor(delegate { return first.Started > started && first.State == SessionState.Connected && !first.Busy; }, 20000);
            Say(first.State == SessionState.Connected && first.Started > started, "Reconnect brings the switch back");
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            last.BeginBusy("test");
            last.Writing = true;
            Btn all = Find<Btn>(f.Switches, delegate(Btn b) { return b.Text == L.T("closeAll"); });
            Press(all);
            long ms = sw.ElapsedMilliseconds;
            Say(Sessions.All.Count == 1 && Sessions.All[0] == last, "Close all keeps a switch being configured, " + ms + " ms");
            last.Writing = false;
            last.EndBusy();
            Press(all);
            Pump(200);
            Say(Sessions.All.Count == 0 && !all.Visible, "Close all closes everything");
            Shot(f, Path.Combine(dir, "many-closed.png"));

            Store.Hosts.Clear();
            for (int i = 0; i < 150; i++) Store.EnsureFolder("Site " + (i / 10) + "/Floor " + i);
            for (int i = 0; i < 2000; i++) { Host h = new Host(); h.Name = "Switch " + i; h.Address = "10.0." + i / 250 + "." + i % 250; h.Group = "Site " + (i % 150 / 10) + "/Floor " + i % 150; Store.Hosts.Add(h); }
            sw = System.Diagnostics.Stopwatch.StartNew();
            Store.SaveHosts();
            long save = sw.ElapsedMilliseconds;
            TextField search = Find<TextField>(f.Switches, delegate(TextField t) { return true; });
            sw = System.Diagnostics.Stopwatch.StartNew();
            search.Text = "Switch 19";
            Pump(1);
            long find = sw.ElapsedMilliseconds;
            Say(save < 400 && find < 400, "2000 switches: save and refresh " + save + " ms, search " + find + " ms");
            f.Close();
            f.Dispose();
        }

        private static void MenuShot(ContextMenuStrip m, string path)
        {
            using (Bitmap b = new Bitmap(m.Width, m.Height)) { m.DrawToBitmap(b, new Rectangle(Point.Empty, m.Size)); b.Save(path); }
        }

        private static void TelnetCheck(string dir, int other)
        {
            Theme.Apply("light", "dark");
            Store.Hosts.Clear();
            string[] names = { "cisco", "console", "linux", "silent", "badlogin", "nopass" };
            Dictionary<string, TelnetBox> boxes = new Dictionary<string, TelnetBox>();
            foreach (string n in names)
            {
                boxes[n] = new TelnetBox(n);
                Store.Hosts.Add(boxes[n].Host(n));
            }
            Store.SaveHosts();
            MainForm f = Open();
            foreach (string n in names)
            {
                Host h = Store.Hosts.Find(delegate(Host q) { return q.Name == n; });
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                f.Switches.Connect(h);
                Session s = Sessions.For(h.Id);
                bool good;
                if (n == "cisco" || n == "console")
                {
                    WaitFor(delegate { return Sessions.StatusOf(h.Id).Count > 0 && !s.Busy; }, 30000);
                    Pump(400);
                    good = s.Visual && s.State == SessionState.Connected && Sessions.StatusOf(h.Id).Count > 0;
                }
                else if (n == "linux" || n == "silent")
                {
                    WaitFor(delegate { return s.NoVisual; }, 30000);
                    Pump(400);
                    good = s.NoVisual && !s.Visual && s.State == SessionState.Connected && FindTerm(f.Switches).Visible;
                }
                else if (n == "badlogin")
                {
                    WaitFor(delegate { return s.NeedsInput && !s.Visual; }, 20000);
                    Pump(300);
                    good = s.NeedsInput && !s.Visual;
                }
                else
                {
                    WaitFor(delegate { return s.State == SessionState.Closed; }, 20000);
                    Pump(300);
                    good = s.State == SessionState.Closed && s.CloseReason == L.T("failOther");
                }
                Say(good, "telnet " + n + ": visual " + s.Visual + ", " + s.State + ", " + (s.CloseReason ?? "no reason") + ", " + sw.ElapsedMilliseconds + " ms");
                Shot(f, Path.Combine(dir, "telnet-" + n + ".png"));
            }
            Session l = Sessions.For(Store.Hosts.Find(delegate(Host q) { return q.Name == "linux"; }).Id);
            l.UserSend("hello\r");
            Pump(500);
            Say(l.Term.Text(l.Term.FirstAbs, l.Term.EndAbs).Contains("you said hello"), "typing works over telnet");
            if (other > 0)
            {
                Host h = new Host();
                h.Name = "other"; h.Kind = "telnet"; h.Address = "localhost"; h.Port = other;
                Store.Hosts.Add(h);
                f.Switches.Connect(h);
                Session s = Sessions.For(h.Id);
                WaitFor(delegate { return s.State == SessionState.Connected; }, 20000);
                s.UserSend("help\r");
                Pump(1500);
                Shot(f, Path.Combine(dir, "telnet-other.png"));
                Say(s.State == SessionState.Connected, "another telnet server");
                Console.WriteLine(s.Term.Text(s.Term.FirstAbs, s.Term.EndAbs));
            }
            while (Sessions.All.Count > 0) Sessions.Close(Sessions.All[0]);
            foreach (TelnetBox b in boxes.Values) b.Dispose();
            f.Close();
            f.Dispose();
        }

        private static void FallbackCheck(string dir, int port)
        {
            Theme.Apply("light", "dark");
            Store.Hosts.Clear();
            string[] names = { "switch", "router", "linux", "badenable", "late", "drop", "refused", "badname" };
            foreach (string n in names)
            {
                Host h = new Host();
                h.Name = n;
                h.Kind = "ssh";
                h.Address = n == "badname" ? "no-such-switch.invalid" : "127.0.0.1";
                h.Port = n == "refused" ? 1 : port;
                h.Username = n;
                h.Password = Secret.Protect("lab123");
                if (n == "switch") h.Enable = Secret.Protect("cisco");
                Store.Hosts.Add(h);
            }
            Store.SaveHosts();
            MainForm f = Open();
            foreach (string n in names)
            {
                Host h = Store.Hosts.Find(delegate(Host q) { return q.Name == n; });
                System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
                f.Switches.Connect(h);
                Session s = Sessions.For(h.Id);
                bool good = false;
                if (n == "switch")
                {
                    WaitFor(delegate { return Sessions.StatusOf(h.Id).Count > 0 && !s.Busy; }, 45000);
                    Pump(400);
                    good = s.Visual && s.State == SessionState.Connected && Sessions.StatusOf(h.Id).Count > 0;
                }
                else if (n == "badenable")
                {
                    WaitFor(delegate { return s.NeedsInput && !s.Visual; }, 20000);
                    Pump(400);
                    bool asked = s.NeedsInput && !s.Visual && !s.Locked;
                    Shot(f, Path.Combine(dir, "fallback-badenable-ask.png"));
                    s.UserSend("cisco\r");
                    WaitFor(delegate { return s.Visual && !s.Busy && Sessions.StatusOf(h.Id).Count > 0; }, 20000);
                    Pump(300);
                    good = asked && s.Visual && Sessions.StatusOf(h.Id).Count > 0;
                }
                else if (n == "router" || n == "linux" || n == "late")
                {
                    WaitFor(delegate { return s.NoVisual; }, 45000);
                    Pump(400);
                    good = s.NoVisual && !s.Visual && s.State == SessionState.Connected && FindTerm(f.Switches) != null && FindTerm(f.Switches).Visible;
                }
                else
                {
                    WaitFor(delegate { return s.State == SessionState.Closed; }, 45000);
                    Pump(400);
                    good = s.State == SessionState.Closed && !string.IsNullOrEmpty(s.CloseReason) && !s.CloseReason.StartsWith("exit");
                }
                Say(good, n + ": visual " + s.Visual + ", " + s.State + ", " + (s.CloseReason ?? "no reason") + ", " + sw.ElapsedMilliseconds + " ms");
                Shot(f, Path.Combine(dir, "fallback-" + n + ".png"));
            }
            Session linux = Sessions.For(Store.Hosts.Find(delegate(Host q) { return q.Name == "linux"; }).Id);
            f.Switches.ShowSessionFor(linux.Host.Id);
            linux.UserSend("hello\r");
            Pump(600);
            Say(linux.Term.Text(linux.Term.FirstAbs, linux.Term.EndAbs).Contains("you said hello"), "the console works on a device that is not Cisco");
            System.Diagnostics.Stopwatch close = System.Diagnostics.Stopwatch.StartNew();
            while (Sessions.All.Count > 0) Sessions.Close(Sessions.All[0]);
            Say(close.ElapsedMilliseconds < 500, "closing real connections does not freeze the window, " + close.ElapsedMilliseconds + " ms");
            f.Close();
            f.Dispose();
        }

        private static void RdpCheck(string dir, int port)
        {
            Store.Settings.WindowW = 1320;
            Store.Settings.WindowH = 840;
            MainForm f = new MainForm(0);
            f.StartPosition = FormStartPosition.Manual;
            f.Location = new Point(-32000 + 10, 10);
            f.ShowInTaskbar = false;
            f.Show();
            Pump(300);
            Host h = new Host();
            h.Kind = "rdp"; h.Name = "Test PC"; h.Address = "127.0.0.1"; h.Port = port; h.Username = "test"; h.Password = Secret.Protect("test"); h.RdpWarn = false;
            Host lab = new Host();
            lab.Kind = "demo"; lab.Name = "Lab"; lab.DemoModel = "C9300-48P";
            Host dead = h.Clone();
            dead.Id = "dead"; dead.Name = "Nobody"; dead.Port = 9;
            Store.Hosts.Add(h); Store.Hosts.Add(lab); Store.Hosts.Add(dead);
            Store.SaveHosts();
            if (port == 9) { DeadCheck(f, dir, dead); return; }
            f.Switches.Connect(h);
            Session s = Sessions.For(h.Id);
            WaitFor(delegate { return s.State != SessionState.Connecting; }, 25000);
            Pump(2500);
            Say(s.State == SessionState.Connected, "remote desktop connects (" + s.CloseReason + ")");
            Say(f.Deck.Visible && f.Deck.Bounds == f.Switches.RemoteBounds, "it fills the tab");
            Shot(f, Path.Combine(dir, "rdp-connected.png"));
            f.SelectTab(2);
            Pump(300);
            Say(!f.Deck.Visible && s.State == SessionState.Connected, "hidden on another page, still connected");
            f.SelectTab(0);
            f.Switches.Connect(lab);
            Pump(1500);
            Say(!f.Deck.Visible && s.State == SessionState.Connected, "a switch opens beside it");
            f.Switches.ShowSessionFor(h.Id);
            Theme.Apply(Theme.P.Dark ? "light" : "dark", "dark");
            f.Rebuild();
            Pump(1200);
            Say(f.Deck.Visible && s.State == SessionState.Connected, "still connected after a theme change");
            f.Size = new Size(1200, 760);
            Pump(900);
            Say(f.Deck.Bounds == f.Switches.RemoteBounds && s.State == SessionState.Connected, "follows the window size");
            f.Location = new Point(40, 40);
            f.Deck.For(s).GoFull();
            Pump(2000);
            Say(f.Deck.For(s).IsFull, "goes full screen");
            f.Deck.For(s).LeaveFull();
            Pump(1200);
            Say(!f.Deck.For(s).IsFull && s.State == SessionState.Connected && f.Deck.Bounds == f.Switches.RemoteBounds, "comes back from full screen");
            Shot(f, Path.Combine(dir, "rdp-after-full.png"));
            f.Deck.For(s).Stop();
            Pump(600);
            Say(s.State == SessionState.Closed && !f.Deck.Visible, "disconnects");
            Shot(f, Path.Combine(dir, "rdp-closed.png"));
            Sessions.StartAsync(s);
            WaitFor(delegate { return s.State == SessionState.Connected; }, 20000);
            Pump(800);
            Say(s.State == SessionState.Connected && f.Deck.Visible, "connects again");
            Sessions.Close(s);
            Pump(300);
            Say(Sessions.For(h.Id) == null, "the tab closes");
            Sessions.CloseAll();
            f.Close();
        }

        private static void DeadCheck(MainForm f, string dir, Host dead)
        {
            f.Switches.Connect(dead);
            Session d = Sessions.For("dead");
            WaitFor(delegate { return d.State == SessionState.Closed; }, 40000);
            Pump(500);
            Say(d.State == SessionState.Closed && !string.IsNullOrEmpty(d.CloseReason), "a computer that does not answer: " + d.CloseReason);
            Shot(f, Path.Combine(dir, "rdp-failed.png"));
            Sessions.CloseAll();
            f.Close();
        }

        private static void WindowCheck()
        {
            const int SC_MAXIMIZE = 0xF030, SC_RESTORE = 0xF120, SC_MINIMIZE = 0xF020;
            foreach (int start in new[] { 0, 1, 2 })
            {
                Rectangle work = Screen.PrimaryScreen.WorkingArea;
                Store.Settings.Maximized = start > 0;
                Store.Settings.WindowW = start == 2 ? work.Width : 1100;
                Store.Settings.WindowH = start == 2 ? work.Height : 720;
                MainForm f = new MainForm(0);
                f.Opacity = 0;
                f.ShowInTaskbar = false;
                f.Show();
                Pump(300);
                string name = start == 0 ? "normal" : start == 1 ? "maximized" : "saved too big";
                Say(Sound(f, start > 0), name + ": opens right");
                bool all = true;
                for (int i = 0; i < 6; i++)
                {
                    bool max = f.WindowState != FormWindowState.Maximized;
                    if (i % 2 == 0) f.WindowState = max ? FormWindowState.Maximized : FormWindowState.Normal;
                    else Native.SendMessage(f.Handle, Native.WM_SYSCOMMAND, new IntPtr(max ? SC_MAXIMIZE : SC_RESTORE), IntPtr.Zero);
                    Pump(120);
                    all &= Sound(f, max);
                }
                Say(all, name + ": maximize and restore");
                all = true;
                foreach (bool max in new[] { true, false })
                {
                    f.WindowState = max ? FormWindowState.Maximized : FormWindowState.Normal;
                    Pump(120);
                    Native.SendMessage(f.Handle, Native.WM_SYSCOMMAND, new IntPtr(SC_MINIMIZE), IntPtr.Zero);
                    Pump(120);
                    Native.SendMessage(f.Handle, Native.WM_SYSCOMMAND, new IntPtr(SC_RESTORE), IntPtr.Zero);
                    Pump(200);
                    all &= Sound(f, max);
                }
                Say(all, name + ": minimize and back");
                f.WindowState = FormWindowState.Maximized;
                Pump(100);
                f.Rebuild();
                Pump(200);
                bool kept = Sound(f, true);
                f.WindowState = FormWindowState.Normal;
                Pump(120);
                Say(kept && Sound(f, false), name + ": theme change while maximized");
                f.Close();
                f.Dispose();
            }
        }

        private static void DialogShot(Form owner, Form d, string path)
        {
            d.StartPosition = FormStartPosition.Manual;
            d.Location = new Point(-32000 + 10, 10);
            d.ShowInTaskbar = false;
            d.Show(owner);
            Pump(500);
            d.Refresh();
            using (Bitmap b = new Bitmap(d.Width, d.Height))
            {
                d.DrawToBitmap(b, new Rectangle(0, 0, d.Width, d.Height));
                b.Save(path, ImageFormat.Png);
            }
            d.Close();
            d.Dispose();
        }

        public static void Pump(int ms)
        {
            DateTime end = DateTime.Now.AddMilliseconds(ms);
            while (DateTime.Now < end)
            {
                Application.DoEvents();
                Thread.Sleep(15);
            }
        }

        public static void WaitFor(Func<bool> cond, int ms)
        {
            DateTime end = DateTime.Now.AddMilliseconds(ms);
            while (DateTime.Now < end && !cond()) Pump(50);
        }

        public static void Shot(Form f, string path)
        {
            f.Refresh();
            Pump(120);
            f.Refresh();
            using (Bitmap b = new Bitmap(f.Width, f.Height))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    IntPtr hdc = g.GetHdc();
                    bool ok = PrintWindow(f.Handle, hdc, 2);
                    g.ReleaseHdc(hdc);
                    if (!ok) f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height));
                }
                b.Save(path, ImageFormat.Png);
            }
        }
    }
}
'@,
@'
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
                if (trimmed.EndsWith(">") && !enableTried && Host.AutoEnable && EnableSecret.Length > 0 && !busy)
                {
                    enableTried = true;
                    RawSend("enable\r");
                }
                else if (trimmed.EndsWith("#") && !enableTried) enableTried = true;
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
                    if (!CursorLine.EndsWith(">") || !Host.AutoEnable || EnableSecret.Length == 0 || enableSent > 0 || (DateTime.Now - lastData).TotalMilliseconds > 2500)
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

        public void Prepare()
        {
            if (CursorLine.Contains("(")) Run("end", 8000);
            if (prepared) return;
            Run("terminal length 0", 8000);
            Run("terminal width 512", 8000);
            prepared = true;
        }

        public void EnsureEnable()
        {
            string l = CursorLine;
            if (l.EndsWith("#")) return;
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
                if (cur.EndsWith("--More--") || cur.Trim() == "--More--")
                {
                    RawSend(" ");
                    continue;
                }
                if (confirm && idle > 250 && (cur.EndsWith("[confirm]") || cur.EndsWith("]?") || cur.EndsWith("[yes/no]:")))
                {
                    RawSend(cur.EndsWith("[yes/no]:") ? "yes\r" : "\r");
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
'@,
@'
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
            Session[] open = All.ToArray();
            foreach (Session s in open)
            {
                try { s.Dispose(); } catch { }
            }
            foreach (Session s in open) s.WaitClosed(4000);
            All.Clear();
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
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class SettingsPage : Pane, IPage
    {
        private readonly MainForm main;
        private readonly ScrollPanel scroll;
        private readonly List<Card> cards = new List<Card>();
        private readonly List<List<Row>> rows = new List<List<Row>>();

        private sealed class Row
        {
            public string Title, Hint;
            public Control Control;
            public Label TitleLabel, HintLabel;
        }

        public SettingsPage(MainForm main)
        {
            this.main = main;
            BackColor = Theme.P.Bg;
            scroll = new ScrollPanel();
            scroll.BackColor = Theme.P.Bg;
            Controls.Add(scroll);
            Settings s = Store.Settings;

            Card look = AddCard(L.T("setAppearance"), "palette");
            Segmented lang = new Segmented(new[] { "English", "Français" }, s.Language == "fr" ? 1 : 0);
            lang.Changed += delegate { string v = lang.SelectedIndex == 1 ? "fr" : "en"; BeginInvoke((Action)delegate { s.Language = v; L.Lang = v; Store.SaveSettings(); main.Rebuild(); main.SelectTab(3); }); };
            AddRow(look, L.T("language"), null, lang);
            string[] modes = { "light", "system", "dark" };
            Segmented theme = new Segmented(new[] { L.T("light"), L.T("system"), L.T("dark") }, new[] { "light_mode", "computer", "dark_mode" }, Array.IndexOf(modes, s.Theme));
            theme.Changed += delegate { string v = modes[theme.SelectedIndex]; BeginInvoke((Action)delegate { s.Theme = v; Store.SaveSettings(); Theme.Apply(v, s.TermTheme); }); };
            AddRow(look, L.T("theme"), null, theme);
            string[] tmodes = { "dark", "light", "theme" };
            Segmented tt = new Segmented(new[] { L.T("dark"), L.T("light"), L.T("followTheme") }, Math.Max(0, Array.IndexOf(tmodes, s.TermTheme)));
            tt.Changed += delegate { string v = tmodes[tt.SelectedIndex]; BeginInvoke((Action)delegate { s.TermTheme = v; Store.SaveSettings(); Theme.Apply(s.Theme, v); }); };
            AddRow(look, L.T("termColors"), L.T("termColorsHint"), tt);
            float[] sizes = { 12, 13, 14, 16, 18 };
            int si = Array.IndexOf(sizes, s.TermFontSize);
            Segmented ts = new Segmented(new[] { "12", "13", "14", "16", "18" }, si < 0 ? 2 : si);
            ts.Changed += delegate { s.TermFontSize = sizes[ts.SelectedIndex]; Store.SaveSettings(); main.Switches.ApplyTermFont(); };
            AddRow(look, L.T("termSize"), L.T("termSizeHint"), ts);

            Card term = AddCard(L.T("setTerminal"), "terminal");
            AddToggle(term, L.T("copyOnSelect"), L.T("copyOnSelectHint"), s.CopyOnSelect, delegate(bool v) { s.CopyOnSelect = v; });
            AddToggle(term, L.T("rightPaste"), L.T("rightPasteHint"), s.RightClickPaste, delegate(bool v) { s.RightClickPaste = v; });

            Card dep = AddCard(L.T("setDeploy"), "rocket_launch");
            Segmented dm = new Segmented(new[] { L.T("modeRange"), L.T("modeSingle") }, s.DefaultMode == "single" ? 1 : 0);
            dm.Changed += delegate { s.DefaultMode = dm.SelectedIndex == 1 ? "single" : "range"; Store.SaveSettings(); };
            AddRow(dep, L.T("defaultMode"), L.T("defaultModeHint"), dm);
            AddToggle(dep, L.T("confirmDeploy"), L.T("confirmDeployHint"), s.ConfirmDeploy, delegate(bool v) { s.ConfirmDeploy = v; });
            AddToggle(dep, L.T("optWrite"), L.T("optWriteTip"), s.WriteMemory, delegate(bool v) { s.WriteMemory = v; });
            int[] delays = { 0, 50, 150, 300 };
            int di = Array.IndexOf(delays, s.LineDelay);
            Segmented dl = new Segmented(new[] { L.T("none"), "50 ms", "150 ms", "300 ms" }, di < 0 ? 0 : di);
            dl.Changed += delegate { s.LineDelay = delays[dl.SelectedIndex]; Store.SaveSettings(); };
            AddRow(dep, L.T("lineDelay"), L.T("lineDelayHint"), dl);

            Card pc = AddCard(L.T("setShortcuts"), "computer");
            Toggle tDesk = new Toggle(Install.HasDesktop);
            tDesk.Changed += delegate { ApplyShortcuts(tDesk.Checked, null); };
            AddRow(pc, L.T("shortcutDesktop"), null, tDesk);
            if (!Program.Packaged)
            {
                Toggle tStart = new Toggle(Install.HasStartMenu);
                tStart.Changed += delegate { ApplyShortcuts(null, tStart.Checked); };
                AddRow(pc, L.T("shortcutStart"), null, tStart);
                Btn un = new Btn(L.T("uninstall"), "delete", BtnKind.Danger, delegate
                {
                    if (!Dialogs.Ask(main, L.T("uninstallTitle"), Install.UninstallText(), L.T("uninstall"), L.T("cancel"), "delete", true)) return;
                    Program.Uninstalling = true;
                    main.Close();
                }).Small();
                AddRow(pc, L.T("uninstallRow"), L.T("uninstallRowHint"), un);
            }

            Card folders = AddCard(L.T("setFolders"), "folder_open");
            Pane btns = new Pane();
            btns.BackColor = Theme.P.Surface;
            string[] names = { L.T("logsFolder"), L.T("dataFolder") };
            string[] paths = { Program.LogsDir, Program.DataDir };
            int x = 0;
            for (int i = 0; i < names.Length; i++)
            {
                string path = paths[i];
                Btn b = new Btn(names[i], "folder_open", BtnKind.Secondary, delegate { MainForm.OpenFolder(path); }).Small();
                b.Location = new Point(x, 0);
                btns.Controls.Add(b);
                x = b.Right + Ui.D(8);
            }
            btns.Size = new Size(x, Ui.D(34));
            folders.Controls.Add(btns);
            rows[rows.Count - 1].Add(new Row { Control = btns });
            Lay();
        }

        private int D(float v) { return Ui.D(v); }

        private void ApplyShortcuts(bool? desktop, bool? startMenu)
        {
            try
            {
                Install.Set(desktop ?? Install.HasDesktop, startMenu ?? Install.HasStartMenu);
                main.Notify(L.T("saved"), "ok");
            }
            catch (Exception ex) { Dialogs.Problem(main, L.T("oops"), ex.Message); }
        }

        public void Shown() { }

        private Card AddCard(string title, string icon)
        {
            Card c = new Card();
            c.Title = title;
            c.Icon = icon;
            scroll.Content.Controls.Add(c);
            cards.Add(c);
            rows.Add(new List<Row>());
            return c;
        }

        private void AddRow(Card card, string title, string hint, Control control)
        {
            Row r = new Row { Title = title, Hint = hint, Control = control };
            r.TitleLabel = Ui.Label(title, Fonts.Strong(14f * Ui.Sc), Theme.P.Text);
            card.Controls.Add(r.TitleLabel);
            if (hint != null)
            {
                r.HintLabel = Ui.Label(hint, Fonts.Body(12.5f * Ui.Sc), Theme.P.Muted);
                card.Controls.Add(r.HintLabel);
            }
            card.Controls.Add(control);
            rows[cards.IndexOf(card)].Add(r);
        }

        private void AddToggle(Card card, string title, string hint, bool value, Action<bool> set)
        {
            Toggle t = new Toggle(value);
            t.Changed += delegate { set(t.Checked); Store.SaveSettings(); };
            AddRow(card, title, hint, t);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Lay();
        }

        private void Lay()
        {
            if (scroll == null) return;
            scroll.Bounds = new Rectangle(0, 0, Width, Height);
            int maxW = D(860);
            int w = Math.Min(maxW, Width - D(48) - D(12));
            int x = Math.Max(D(24), (Width - D(12) - w) / 2);
            int y = D(24);
            for (int c = 0; c < cards.Count; c++)
            {
                Card card = cards[c];
                int ry = card.HeaderHeight;
                card.Dividers.Clear();
                card.Bounds = new Rectangle(x, y, w, D(100));
                for (int i = 0; i < rows[c].Count; i++)
                {
                    Row r = rows[c][i];
                    if (r.TitleLabel == null)
                    {
                        r.Control.Location = new Point(D(20), ry);
                        ry += r.Control.Height + D(20);
                        continue;
                    }
                    int ctlW = r.Control.Width;
                    int textW = w - D(60) - ctlW;
                    int hintH = r.HintLabel != null ? Ui.WrapHeight(r.Hint, r.HintLabel.Font, Math.Max(D(80), textW)) : 0;
                    int h = Math.Max(D(56), D(20) + r.TitleLabel.PreferredHeight + (hintH > 0 ? hintH + D(4) : 0) + D(18));
                    if (i > 0) card.Dividers.Add(ry);
                    if (r.HintLabel != null)
                    {
                        int block = r.TitleLabel.PreferredHeight + D(4) + hintH;
                        int ty = ry + (h - block) / 2;
                        r.TitleLabel.Location = new Point(D(20), ty);
                        r.HintLabel.MaximumSize = new Size(Math.Max(D(80), textW), 0);
                        r.HintLabel.Location = new Point(D(20), ty + r.TitleLabel.PreferredHeight + D(4));
                    }
                    else r.TitleLabel.Location = new Point(D(20), ry + (h - r.TitleLabel.PreferredHeight) / 2);
                    r.Control.Location = new Point(w - D(20) - ctlW, ry + (h - r.Control.Height) / 2);
                    ry += h;
                }
                card.Height = ry + D(6);
                y = card.Bottom + D(18);
            }
            scroll.SetContentHeight(y + D(6));
        }
    }

    internal sealed class AboutPage : Pane, IPage
    {
        private readonly NovaLink nova;

        public AboutPage()
        {
            BackColor = Theme.P.Bg;
            nova = new NovaLink("NovaFox", L.T("novaSub"));
            Controls.Add(nova);
        }

        public void Shown() { }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            Palette p = Theme.P;
            Icons.Smooth(g);
            int w = Width;
            int cardW = Math.Min(Ui.D(560), w - Ui.D(48));
            int textW = cardW - Ui.D(80);
            int aboutH = Ui.WrapHeight(L.T("about"), Fonts.Body(15f * Ui.Sc), textW);
            int featH = 0;
            string[] feats = { L.T("feat1"), L.T("feat2"), L.T("feat3"), L.T("feat4") };
            foreach (string f in feats) featH += Math.Max(Ui.D(28), Ui.WrapHeight(f, Fonts.Body(13.5f * Ui.Sc), textW - Ui.D(36)) + Ui.D(10));
            int total = Ui.D(96) + Ui.D(18) + Ui.D(34) + Ui.D(26) + Ui.D(20) + aboutH + Ui.D(26) + featH + Ui.D(30) + nova.Height;
            int y = Math.Max(Ui.D(28), (Height - total) / 2);
            using (Bitmap icon = Icons.App(Ui.D(96))) g.DrawImage(icon, (w - icon.Width) / 2, y);
            y += Ui.D(96) + Ui.D(18);
            Ui.Text(g, "Switchsmith", Fonts.Head(26f * Ui.Sc), new Rectangle(0, y, w, Ui.D(34)), p.Text, Ui.Center);
            y += Ui.D(34);
            Ui.Text(g, L.F("version", Program.Version), Fonts.Body(13.5f * Ui.Sc), new Rectangle(0, y, w, Ui.D(22)), p.Muted, Ui.Center);
            y += Ui.D(26) + Ui.D(20);
            int tx = (w - textW) / 2;
            TextRenderer.DrawText(g, L.T("about"), Fonts.Body(15f * Ui.Sc), new Rectangle(tx, y, textW, aboutH + Ui.D(4)), p.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            y += aboutH + Ui.D(26);
            string[] icons = { "dns", "terminal", "layers", "rocket_launch" };
            for (int i = 0; i < feats.Length; i++)
            {
                int fh = Math.Max(Ui.D(28), Ui.WrapHeight(feats[i], Fonts.Body(13.5f * Ui.Sc), textW - Ui.D(36)) + Ui.D(10));
                RectangleF ib = new RectangleF(tx, y + Ui.D(1), Ui.D(24), Ui.D(24));
                Ui.FillRound(g, ib, 7 * Ui.Sc, p.OrangeSoft);
                Icons.Draw(g, icons[i], ib, p.Orange, 16 * Ui.Sc, false);
                TextRenderer.DrawText(g, feats[i], Fonts.Body(13.5f * Ui.Sc), new Rectangle(tx + Ui.D(36), y + Ui.D(3), textW - Ui.D(36), fh), p.Muted, Ui.Wrap);
                y += fh;
            }
            y += Ui.D(30);
            Point at = new Point((w - nova.Width) / 2, y);
            if (nova.Location != at) nova.Location = at;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }
    }
}
'@,
@'
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class SplashForm : Form
    {
        private readonly string text;
        private Bitmap logo;

        public SplashForm(string text)
        {
            this.text = text;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            Text = "Switchsmith";
            BackColor = Theme.Charcoal;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(Ui.D(360), Ui.D(250));
            try { Icon = Icons.MakeIcon(Math.Max(32, Ui.D(32))); } catch { }
            logo = Icons.App(Ui.D(72));
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int round = 2;
                Native.DwmSetWindowAttribute(Handle, 33, ref round, 4);
                int dark = 1;
                Native.DwmSetWindowAttribute(Handle, 20, ref dark, 4);
            }
            catch { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Icons.Smooth(g);
            int w = ClientSize.Width;
            g.DrawImage(logo, (w - logo.Width) / 2, Ui.D(40));
            Ui.Text(g, "Switchsmith", Fonts.Head(20f * Ui.Sc), new Rectangle(0, Ui.D(122), w, Ui.D(34)), Theme.OffWhite, Ui.Center);
            Ui.Text(g, text, Fonts.Body(13f * Ui.Sc), new Rectangle(0, Ui.D(158), w, Ui.D(22)), Theme.C(0xA3AAB1), Ui.Center);
            Font f = Fonts.Body(11.5f * Ui.Sc);
            string p = "Powered by Nova";
            int pw = Ui.Measure(p, f).Width, nw = Ui.D(18);
            int x = (w - pw - nw - Ui.D(6)) / 2, y = Ui.D(212);
            Icons.Nova(g, new RectangleF(x, y, nw, nw));
            Ui.Text(g, p, f, new Rectangle(x + nw + Ui.D(6), y, pw + Ui.D(4), nw), Theme.C(0x6F767E), Ui.Left);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && logo != null) { logo.Dispose(); logo = null; }
            base.Dispose(disposing);
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed partial class SwitchesPage
    {
        private void Work(Session s, string failTitle, Action job)
        {
            Thread t = new Thread(delegate()
            {
                try { job(); }
                catch (StopException) { Sessions.Post(delegate { main.Notify(L.T("stopped"), "warn"); }); }
                catch (Exception ex)
                {
                    Log.Warn(failTitle + " on " + s.Host.Name + ": " + ex.Message);
                    Sessions.Post(delegate { Dialogs.Problem(main, failTitle, ex.Message); });
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private Session Ready(Host h)
        {
            Session s = Sessions.For(h.Id);
            if (s == null || s.State == SessionState.Closed)
            {
                Connect(h);
                return Sessions.For(h.Id);
            }
            if (s.Busy) { main.Notify(L.T("busyWait"), "warn"); return null; }
            return s;
        }

        public bool LoadStatus(Session s, Action<string> done)
        {
            if (s.Busy) return false;
            Sessions.Stale.Remove(s.Host.Id);
            Thread t = new Thread(delegate()
            {
                string error = null;
                List<PortStatus> found = null;
                try { found = Deployer.Detect(s); }
                catch (StopException ex) { error = ex.Message; }
                catch (Exception ex) { error = ex.Message; Log.Warn("Port status on " + s.Host.Name + ": " + ex.Message); }
                Sessions.Post(delegate
                {
                    if (found == null) return;
                    Sessions.SaveStatus(s.Host.Id, found);
                    Host h = Store.FindHost(s.Host.Id);
                    if (h != null && h.Ports.Count == 0) ApplyDetected(h.Id, found, false);
                    if (visual != null && active == s) visual.Sync();
                });
                ConfigFile config = null;
                string running;
                if (found != null && (s.Host.AutoEnable || !s.CursorLine.EndsWith(">")))
                {
                    try { config = Deployer.Read(s, out running); }
                    catch (StopException) { }
                    catch (Exception ex) { Log.Warn("Port configuration on " + s.Host.Name + ": " + ex.Message); }
                }
                Sessions.Post(delegate
                {
                    if (found != null) Sessions.Configs[s.Host.Id] = config;
                    done(error);
                });
            });
            t.IsBackground = true;
            t.Start();
            return true;
        }

        public void PortAction(Session s, string what, List<string> ports, Dictionary<string, PortStatus> status)
        {
            if (s.Busy) { main.Notify(L.T("busyWait"), "warn"); return; }
            string where = ports.Count == 1 ? ports[0] : L.F("portsShort", ports.Count);
            PortStatus one = null;
            if (ports.Count == 1) status.TryGetValue(ports[0], out one);
            DeployPlan plan;
            if (what == "on") plan = DeployPlan.ForAction(s.Host, L.T("portOn"), ports, "no shutdown");
            else if (what == "desc")
            {
                List<string> known = ports.Count == 1 ? Sessions.ConfigOf(s.Host.Id, ports[0]) : null;
                if (known != null) Describe(s, ports, where, PortFacts.Of(known, one).Description);
                else if (one != null && one.Name.Length >= 16 && !Program.Rendering)
                {
                    Work(s, L.T("portDesc"), delegate
                    {
                        string old = one.Name;
                        foreach (string l in Cisco.SplitLines(Deployer.PortConfig(s, ports)))
                            if (l.Trim().StartsWith("description ")) old = l.Trim().Substring(12);
                        Sessions.Post(delegate { Describe(s, ports, where, old); });
                    });
                }
                else Describe(s, ports, where, one == null ? "" : one.Name);
                return;
            }
            else if (what == "vlan")
            {
                int v;
                bool trunk = ports.TrueForAll(delegate(string p) { return Facts(s, p, status).Mode == "trunk"; });
                if (trunk) { AllowVlans(s, ports, where, status); return; }
                string old = one != null && int.TryParse(one.Vlan, out v) ? one.Vlan : "";
                string text = Dialogs.Input(main, L.F("vlanOf", where), L.T("vlanHint"), old, "lan");
                if (text == null) return;
                if (!int.TryParse(text, out v) || v < 1 || v > 4094) { main.Notify(L.T("vlanBad"), "warn"); return; }
                plan = DeployPlan.ForAction(s.Host, "VLAN " + v, ports, "switchport mode access", "switchport access vlan " + v);
            }
            else if (what == "access" || what == "trunk")
            {
                if (!SureOnTrunk(s, ports, where, status)) return;
                plan = DeployPlan.ForAction(s.Host, L.T("fieldMode") + " " + what, ports, "switchport mode " + what);
            }
            else
            {
                bool off = what == "off";
                if (!Program.Rendering && !Dialogs.Ask(main, L.F(off ? "offTitle" : "restartTitle", where), L.T(off ? "offText" : "restartText"), L.T(off ? "portOff" : "portRestart"), L.T("cancel"), off ? "power_off" : "restart_alt", true)) return;
                plan = off
                    ? DeployPlan.ForAction(s.Host, L.T("portOff"), ports, "shutdown")
                    : DeployPlan.ForAction(s.Host, L.T("portRestart"), ports, "shutdown", "no shutdown");
                plan.Verify = off;
            }
            plan.WriteMemory = Store.Settings.WriteMemory && what != "restart";
            RunPlan(s, plan, L.F("actionDone", plan.TemplateName, where));
        }

        private static PortFacts Facts(Session s, string port, Dictionary<string, PortStatus> status)
        {
            PortStatus st;
            status.TryGetValue(port, out st);
            return PortFacts.Of(Sessions.ConfigOf(s.Host.Id, port), st);
        }

        private bool SureOnTrunk(Session s, List<string> ports, string where, Dictionary<string, PortStatus> status)
        {
            bool uplink = ports.Exists(delegate(string p)
            {
                PortStatus st;
                return status.TryGetValue(p, out st) && st.Status == "connected" && Facts(s, p, status).Mode == "trunk";
            });
            return !uplink || Program.Rendering || Dialogs.Ask(main, L.F("trunkTitle", where), L.T("trunkText"), L.T("continue"), L.T("cancel"), "lan", true);
        }

        private void AllowVlans(Session s, List<string> ports, string where, Dictionary<string, PortStatus> status)
        {
            string old = ports.Count == 1 ? Facts(s, ports[0], status).Vlan : "";
            string text = Dialogs.Input(main, L.F("allowedOf", where), L.T("allowedHint"), old, "lan");
            if (text == null) return;
            text = text.Replace(" ", "").ToLowerInvariant();
            if (text != "all" && (!System.Text.RegularExpressions.Regex.IsMatch(text, @"^\d+(-\d+)?(,\d+(-\d+)?)*$") || ConfigFile.VlanList(text).Count == 0)) { main.Notify(L.T("allowedBad"), "warn"); return; }
            if (!SureOnTrunk(s, ports, where, status)) return;
            DeployPlan plan = DeployPlan.ForAction(s.Host, L.T("allowedVlans"), ports, "switchport trunk allowed vlan " + text);
            plan.WriteMemory = Store.Settings.WriteMemory;
            RunPlan(s, plan, L.F("actionDone", plan.TemplateName, where));
        }

        private void Describe(Session s, List<string> ports, string where, string old)
        {
            string text = Dialogs.Input(main, L.F("descriptionOf", where), L.T("portDescHint"), old, "edit");
            if (text == null) return;
            DeployPlan plan = DeployPlan.ForAction(s.Host, L.T("portDesc"), ports, text.Trim().Length == 0 ? "no description" : "description " + text.Trim());
            plan.WriteMemory = Store.Settings.WriteMemory;
            RunPlan(s, plan, L.F("actionDone", plan.TemplateName, where));
        }

        private void RunPlan(Session s, DeployPlan plan, string success)
        {
            Work(s, plan.TemplateName, delegate
            {
                Deployer d = new Deployer(s, plan);
                d.Run();
                List<PortStatus> found = null;
                if (s.State == SessionState.Connected && !d.Entry.Stopped)
                {
                    try { found = Deployer.Detect(s); }
                    catch (Exception ex) { Log.Warn("Port status on " + s.Host.Name + ": " + ex.Message); }
                }
                Sessions.Post(delegate
                {
                    if (found != null) Sessions.SaveStatus(s.Host.Id, found);
                    if (plan.Verify) Sessions.SaveResults(s.Host.Id, d.Entry);
                    if (visual != null && active == s) visual.Sync();
                    if (plan.Kind == "import" && plan.Ports.Count > 0) { Store.AddHistory(d.Entry); main.Deploy.SessionsChanged(); }
                    string problems = Problems(d.Entry);
                    if (problems.Length == 0) main.Notify(success, "ok");
                    else Dialogs.Problem(main, L.T("actionProblem"), problems);
                });
            });
        }

        internal static string Problems(HistoryEntry e)
        {
            List<string> r = new List<string>();
            if (e.Summary.Length > 0) r.Add(e.Summary);
            r.AddRange(e.VlanErrors);
            List<PortResult> bad = e.Results.FindAll(delegate(PortResult p) { return p.Status != "ok"; });
            for (int i = 0; i < bad.Count && i < 8; i++)
                r.Add(bad[i].Port + ": " + (bad[i].Message.Length > 0 ? bad[i].Message.Replace("\n", "  ") : L.ResultText(bad[i].Status)));
            if (bad.Count > 8) r.Add(L.F("andMore", bad.Count - 8));
            return string.Join("\n", r.ToArray());
        }

        public void DeployOn(Session s, List<string> ports)
        {
            if (s.Busy) { main.Notify(L.T("busyWait"), "warn"); return; }
            Host h = Store.FindHost(s.Host.Id);
            if (h == null || ports.Count == 0) return;
            using (QuickDeployForm f = new QuickDeployForm(h, ports))
            {
                if (f.ShowDialog(main) != DialogResult.OK) return;
                main.SelectTab(1);
                main.Deploy.RunNow(h, ports, f.Template, f.Values);
            }
        }

        public void Backup(Host h)
        {
            if (h == null) return;
            string choice;
            using (BackupForm f = new BackupForm(h))
            {
                if (f.ShowDialog(main) != DialogResult.OK || f.Choice == null) return;
                choice = f.Choice;
            }
            string file;
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = L.T("configFiles") + " (*.cfg)|*.cfg|" + L.T("textFiles") + " (*.txt)|*.txt";
                d.FileName = Store.SafeName(h.Name) + "_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm") + (choice == "full" ? "_full" : "") + ".cfg";
                if (d.ShowDialog(main) != DialogResult.OK) return;
                file = d.FileName;
            }
            Session s = Ready(h);
            if (s == null) return;
            Work(s, L.T("backupFailed"), delegate
            {
                string running;
                ConfigFile c = Deployer.Read(s, out running);
                File.WriteAllText(file, c.Write(choice == "full" ? running : null).Replace("\n", "\r\n"), new UTF8Encoding(false));
                Log.Info("Backup of " + s.Host.Name + ": " + c.Ports.Count + " ports, " + c.Vlans.Count + " VLANs");
                Sessions.Post(delegate { main.Notify(L.F("backupDone", c.Ports.Count, c.Vlans.Count), "ok"); });
            });
        }

        public void ImportConfig(Host h)
        {
            if (h == null) return;
            ConfigFile file;
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = L.T("configFiles") + " (*.cfg;*.txt)|*.cfg;*.txt|" + L.T("allFiles") + " (*.*)|*.*";
                if (d.ShowDialog(main) != DialogResult.OK) return;
                try
                {
                    if (new FileInfo(d.FileName).Length > 8 * 1024 * 1024) throw new InvalidOperationException(L.T("importEmpty"));
                    file = ConfigFile.Parse(File.ReadAllText(d.FileName));
                    if (file.Ports.Count == 0 && file.Vlans.Count == 0) throw new InvalidOperationException(L.T("importEmpty"));
                }
                catch (Exception ex) { Dialogs.Problem(main, L.T("importFailed"), ex.Message); return; }
            }
            Session s = Ready(h);
            if (s == null) return;
            Work(s, L.T("importConfig"), delegate
            {
                string running;
                ConfigFile now = Deployer.Read(s, out running);
                List<PortStatus> status = Deployer.Detect(s);
                ConfigDiff diff = file.Against(now);
                Sessions.Post(delegate
                {
                    Sessions.SaveStatus(s.Host.Id, status);
                    Sessions.Configs[s.Host.Id] = now;
                    using (ImportForm f = new ImportForm(s.Host, file, diff, status))
                    {
                        if (f.ShowDialog(main) != DialogResult.OK) return;
                        DeployPlan plan = f.Plan();
                        RunPlan(s, plan, L.F("importDone", plan.Ports.Count, plan.Vlans.Count));
                    }
                });
            });
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed partial class SwitchesPage : Pane, IPage
    {
        private readonly MainForm main;
        private readonly Pane side;
        private readonly TextField search;
        private readonly ItemList list;
        private readonly Btn addBtn, folderBtn, listMore;
        private readonly SessionStrip strip;
        private readonly Btn closeAll;
        private readonly Pane area;
        private Host selected;
        private Session active;
        private VisualView visual;
        private Segmented viewPick;
        private ScrollPanel overview;
        private Pane termPanel;
        private TerminalView term;
        private Pane toolbar, busyBar;
        private Label busyText;
        private Chip stateChip;
        private Label promptLabel;
        private Btn connBtn, moreBtn, stopBtn, quickBtn;
        private readonly System.Windows.Forms.Timer refresh;
        private readonly HashSet<Session> asked = new HashSet<Session>();

        public SwitchesPage(MainForm main)
        {
            this.main = main;
            Palette p = Theme.P;
            BackColor = p.Bg;
            side = new Pane();
            side.BackColor = p.Bg;
            Controls.Add(side);
            search = new TextField("", L.T("searchSwitches"), "search", false, false);
            search.Changed += delegate { Fill(); };
            side.Controls.Add(search);
            listMore = new Btn(null, "more_vert", BtnKind.Ghost, null);
            listMore.Click += delegate { ListMenu(listMore, new Point(0, listMore.Height + D(4))); };
            side.Controls.Add(listMore);
            list = new ItemList();
            list.HeightOf = delegate(object o) { return D(34); };
            list.PaintItem = PaintRow;
            list.Gap = 1;
            list.EmptyNova = false;
            list.SelectionChanged += delegate
            {
                Host h = list.SelectedItem as Host;
                FolderRow f = list.SelectedItem as FolderRow;
                folder = f == null ? null : f.Path;
                if (h != null) ShowHost(h);
                else if (f != null && (active == null || !OnArrow(f, list.PressAt))) OpenFolder(f);
            };
            list.ItemClicked += delegate(object o, Point pt) { FolderRow f = o as FolderRow; if (f == null) return; if (OnArrow(f, pt)) ToggleFolder(f); else if (active != null || shownFolder != f.Path) OpenFolder(f); };
            list.CanDrag = delegate { return true; };
            list.Multi = list.StartFromSelected = true;
            list.Markable = delegate(object o) { return o is Host; };
            list.MarksChanged += OnTreeMarks;
            list.Holds = delegate(object o) { return o is FolderRow; };
            list.IndentOf = IndentOf;
            list.CanDrop = CanDrop;
            list.Dropped += DropOn;
            list.BackgroundMenu += delegate(Point pt) { ListMenu(list, pt); };
            list.Activated += delegate(object o) { Host h = o as Host; if (h != null) Connect(h); else if (o is FolderRow) ToggleFolder((FolderRow)o); };
            list.ContextRequested += delegate(object o, Point pt) { if (list.Marked.Count > 1) ManyMenu(list, pt); else if (o is Host) HostMenu((Host)o, list, pt); else if (o is FolderRow) FolderMenu((FolderRow)o, pt); };
            side.Controls.Add(list);
            addBtn = new Btn(L.T("addSwitch"), "add", BtnKind.Secondary, delegate { AddHost(); });
            side.Controls.Add(addBtn);
            folderBtn = new Btn(null, "folder", BtnKind.Secondary, delegate { NewFolder(folder ?? ""); });
            folderBtn.Tip = L.T("newFolder");
            side.Controls.Add(folderBtn);

            strip = new SessionStrip();
            strip.Selected += delegate(Session s) { if (s == null) ShowOverview(); else ShowSession(s); };
            strip.CloseRequested += delegate(Session s) { CloseSession(s); };
            strip.MenuRequested += TabMenu;
            Controls.Add(strip);
            closeAll = new Btn(L.T("closeAll"), "close", BtnKind.Ghost, delegate { CloseSessions(Sessions.All, true); }).Small();
            closeAll.Tip = L.T("closeAllTip");
            closeAll.Visible = Sessions.All.Count > 0;
            Controls.Add(closeAll);
            area = new Pane();
            area.BackColor = p.Bg;
            Controls.Add(area);

            Store.HostsChanged += OnHostsChanged;
            Sessions.ListChanged += OnSessionsChanged;
            Sessions.StateChanged += OnSessionState;
            refresh = new System.Windows.Forms.Timer();
            refresh.Interval = 250;
            refresh.Tick += delegate { RefreshSessionUi(); };
            refresh.Start();

            Fill();
            if (Store.Hosts.Count > 0) ShowHost(FirstHost());
            else ShowOverview();
            strip.SetSessions(Sessions.All, null);
        }

        public void Detach()
        {
            Store.HostsChanged -= OnHostsChanged;
            Sessions.ListChanged -= OnSessionsChanged;
            Sessions.StateChanged -= OnSessionState;
            refresh.Stop();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { Detach(); refresh.Dispose(); }
            base.Dispose(disposing);
        }

        private int D(float v) { return Ui.D(v); }

        public string SelectedHostId { get { return selected == null ? null : selected.Id; } }

        public string ActiveSessionHostId { get { return active == null ? null : active.Host.Id; } }

        public void ShowSessionFor(string hostId)
        {
            Session s = Sessions.For(hostId);
            if (s != null) { strip.SetSessions(Sessions.All, s); ShowSession(s); }
        }

        public void SelectHost(string id)
        {
            Host h = Store.FindHost(id);
            if (h != null) ShowHost(h);
        }

        public void Shown()
        {
            if (active != null && term != null && !active.Visual) term.Focus();
        }

        public Session ActiveRemote { get { return active != null && active.Host.IsRdp ? active : null; } }

        public Rectangle RemoteBounds { get { return main.RectangleToClient(area.RectangleToScreen(new Rectangle(0, D(66), area.Width, Math.Max(0, area.Height - D(66))))); } }

        private Host FirstHost()
        {
            foreach (object o in list.Items) if (o is Host) return (Host)o;
            return Store.Hosts.Count > 0 ? Store.Hosts[0] : null;
        }

        private void OnHostsChanged()
        {
            if (IsDisposed) return;
            if (selected != null) selected = Store.FindHost(selected.Id);
            Fill();
            if (active == null) ShowOverview();
        }

        private void OnSessionsChanged()
        {
            if (IsDisposed) return;
            strip.SetSessions(Sessions.All, active);
            closeAll.Visible = Sessions.All.Count > 0;
            Lay();
            list.Invalidate();
            RefreshFolder();
            main.Deploy.SessionsChanged();
        }

        private void OnSessionState(Session s)
        {
            if (IsDisposed) return;
            list.Invalidate();
            strip.Invalidate();
            RefreshFolder();
            if (s.Host.IsRdp)
            {
                if (s != active) return;
                if (remote == null || s.State != remoteState) ShowRemote(s);
                if (s.State == SessionState.Connected) main.Deck.For(s).TakeFocus();
                return;
            }
            if (s == active) UpdateToolbar();
            if (s.State == SessionState.Connected && !asked.Contains(s))
            {
                Host h = Store.FindHost(s.Host.Id);
                if (h != null && h.Ports.Count == 0 && !h.PortsAsked && !Program.Rendering && !s.Visual && !s.NoVisual)
                {
                    asked.Add(s);
                    BeginInvoke((Action)delegate { AskPorts(s); });
                }
            }
            main.Deploy.SessionsChanged();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Lay();
        }

        private void Lay()
        {
            if (side == null) return;
            int sw = D(300);
            int pad = D(18);
            side.Bounds = new Rectangle(0, 0, sw, Height);
            listMore.Location = new Point(sw - D(8) - listMore.Width, pad + (D(40) - listMore.Height) / 2);
            search.Bounds = new Rectangle(pad, pad, listMore.Left - pad - D(4), D(40));
            folderBtn.Location = new Point(sw - D(8) - folderBtn.Width, Height - pad - folderBtn.Height);
            addBtn.Width = folderBtn.Left - D(6) - pad;
            addBtn.Location = new Point(pad, Height - pad - addBtn.Height);
            list.Bounds = new Rectangle(pad - D(6), search.Bottom + D(12), sw - pad + D(4) - D(8), addBtn.Top - search.Bottom - D(24));
            int x = sw;
            int room = Width - x - pad;
            if (Sessions.All.Count > 0)
            {
                room -= closeAll.Width + D(8);
                closeAll.Location = new Point(Width - pad - closeAll.Width, pad - D(2) + (D(44) - closeAll.Height) / 2);
            }
            strip.Bounds = new Rectangle(x, pad - D(2), room, D(44));
            area.Bounds = new Rectangle(x, strip.Bottom + D(10), Width - x - pad, Height - strip.Bottom - D(10) - pad);
            LayArea();
        }

        private void Fill()
        {
            string q = search.Text.Trim();
            List<object> items = new List<object>();
            AddLevel(items, "", 0, q);
            list.EmptyTitle = q.Length > 0 ? L.T("noMatch") : null;
            list.EmptyText = null;
            addBtn.Visible = folderBtn.Visible = Store.Hosts.Count > 0 || Store.Folders.Count > 0;
            FolderRow keep = null;
            if (folder != null && !folderRows.TryGetValue(folder, out keep)) folder = null;
            list.SetItems(items, folder != null ? (object)keep : selected);
        }

        public static string KindName(Host h)
        {
            return h.IsRdp ? L.T("kindRdp") : h.Kind == "serial" ? L.T("kindSerial") : h.Kind == "demo" ? L.T("kindDemo") : h.Kind == "telnet" ? h.Raw ? L.T("kindRaw") : "Telnet" : "SSH";
        }

        public static string KindIcon(Host h)
        {
            return h.IsRdp ? "computer" : h.Kind == "serial" ? "usb" : h.Kind == "demo" ? "science" : "router";
        }

        private void ShowHost(Host h)
        {
            selected = h;
            folder = null;
            Reveal(h);
            list.SelectItem(h);
            active = null;
            strip.SetSessions(Sessions.All, null);
            ShowOverview();
        }

        private void ClearArea()
        {
            area.SuspendLayout();
            foreach (Control c in new List<Control>(ToList(area.Controls))) { area.Controls.Remove(c); c.Dispose(); }
            area.ResumeLayout();
            overview = null;
            termPanel = null;
            term = null;
            visual = null;
            folderCard = null;
            folderList = null;
            moveMany = deleteMany = null;
            picked = false;
            shownFolder = null;
            toolbar = busyBar = null;
            remote = null;
        }

        private static IEnumerable<Control> ToList(Control.ControlCollection cc)
        {
            List<Control> l = new List<Control>();
            foreach (Control c in cc) l.Add(c);
            return l;
        }

        private void ShowOverview()
        {
            active = null;
            strip.Active = null;
            strip.Invalidate();
            string before = shownFolder;
            int offset = folderList == null ? 0 : folderList.Offset;
            ClearArea();
            overview = new ScrollPanel();
            overview.BackColor = Theme.P.Bg;
            area.Controls.Add(overview);
            BuildOverview();
            LayArea();
            if (folderList != null && shownFolder == before) folderList.Offset = offset;
            main.PlaceDeck();
        }

        private void BuildOverview()
        {
            Palette p = Theme.P;
            Pane c = overview.Content;
            Host h = selected;
            if (list.Marked.Count > 1) { BuildPicked(c); return; }
            if (folder != null && Store.FindFolder(folder) == null) folder = null;
            if (folder != null) { BuildFolder(c); return; }
            if (h == null)
            {
                EmptyState es = Store.Hosts.Count == 0
                    ? new EmptyState(L.T("welcomeTitle"), L.T("welcomeText"), L.T("addSwitch"), "add", delegate { AddHost(); })
                    : new EmptyState(L.T("pickTitle"), L.T("pickText"), null, null, null);
                es.Name = "empty";
                c.Controls.Add(es);
                return;
            }
            Card head = new Card();
            head.Name = "head";
            c.Controls.Add(head);
            Glyph gl = new Glyph(KindIcon(h), D(64), p.OrangeSoft, p.Orange);
            gl.Location = new Point(D(22), D(22));
            head.Controls.Add(gl);
            Label nm = Ui.Label(h.Name, Fonts.Head(22f * Ui.Sc), p.Text);
            nm.AutoSize = false;
            nm.AutoEllipsis = true;
            nm.Name = "name";
            nm.Bounds = new Rectangle(D(100), D(20), D(300), D(36));
            head.Controls.Add(nm);
            string info = KindName(h) + "   " + (h.Kind == "demo" ? h.DemoModel : h.Target) + (h.Kind != "demo" && h.Username.Length > 0 ? "   " + h.Username : "");
            Label sub = Ui.Label(info, Fonts.Body(14f * Ui.Sc), p.Muted);
            sub.AutoSize = false;
            sub.AutoEllipsis = true;
            sub.Name = "sub";
            sub.Bounds = new Rectangle(D(102), D(58), D(300), D(24));
            head.Controls.Add(sub);
            Session s = Sessions.For(h.Id);
            bool live = s != null && s.State != SessionState.Closed;
            Btn connect = new Btn(live ? L.T(h.IsRdp ? "openSwitch" : "openTerminal") : L.T("connect"), live ? (h.IsRdp ? "computer" : "terminal") : "play_arrow", BtnKind.Primary, delegate { Connect(h); });
            connect.Name = "connect";
            Btn edit = new Btn(L.T("edit"), "edit", BtnKind.Secondary, delegate { EditHost(h); });
            edit.Name = "edit";
            Btn del = new Btn(null, "delete", BtnKind.Ghost, delegate { DeleteHost(h); });
            del.Name = "more";
            del.Tip = L.T("delete");
            head.Controls.Add(connect);
            head.Controls.Add(edit);
            head.Controls.Add(del);
        }

        private void LayArea()
        {
            if (area == null) return;
            if (overview != null)
            {
                overview.Bounds = new Rectangle(0, 0, area.Width, area.Height);
                Pane c = overview.Content;
                int w = area.Width - D(12);
                int y = 0;
                Control empty = c.Controls["empty"];
                if (empty != null)
                {
                    empty.Bounds = new Rectangle(0, 0, w, Math.Max(D(360), area.Height - D(4)));
                    overview.SetContentHeight(empty.Height);
                    return;
                }
                if (folderCard != null)
                {
                    deleteMany.Location = new Point(w - D(16) - deleteMany.Width, D(18));
                    moveMany.Location = new Point(deleteMany.Left - D(6) - moveMany.Width, D(18));
                    int full = folderCard.HeaderHeight + D(6) + folderList.Total + D(14);
                    folderCard.Bounds = new Rectangle(0, 0, w, Math.Min(full, area.Height));
                    folderList.Bounds = new Rectangle(D(12), folderCard.HeaderHeight + D(6), w - D(24), folderCard.Height - folderCard.HeaderHeight - D(20));
                    overview.SetContentHeight(folderCard.Height);
                    return;
                }
                Card head = c.Controls["head"] as Card;
                if (head != null)
                {
                    head.Bounds = new Rectangle(0, y, w, D(108));
                    Control more = head.Controls["more"], edit = head.Controls["edit"], connect = head.Controls["connect"];
                    more.Location = new Point(head.Width - D(20) - more.Width, D(35));
                    edit.Location = new Point(more.Left - D(8) - edit.Width, D(35));
                    connect.Location = new Point(edit.Left - D(10) - connect.Width, D(35));
                    int tw = Math.Max(D(100), connect.Left - D(100) - D(16));
                    head.Controls["name"].Width = tw;
                    head.Controls["sub"].Width = tw;
                    y = head.Bottom + D(8);
                }
                overview.SetContentHeight(y);
            }
            if (termPanel != null)
            {
                termPanel.Bounds = new Rectangle(0, 0, area.Width, area.Height);
                int tb = D(56);
                toolbar.Bounds = new Rectangle(0, 0, termPanel.Width, tb);
                LayToolbar();
                int top = tb + D(10);
                if (busyBar.Visible)
                {
                    busyBar.Bounds = new Rectangle(0, top, termPanel.Width, D(48));
                    LayBusy();
                    top = busyBar.Bottom + D(10);
                }
                Control frame = termPanel.Controls["frame"];
                frame.Bounds = new Rectangle(0, top, termPanel.Width, termPanel.Height - top);
                term.Bounds = new Rectangle(D(2), D(2), frame.Width - D(4), frame.Height - D(4));
                visual.Bounds = frame.Bounds;
            }
            if (remote != null)
            {
                remote.Bounds = new Rectangle(0, 0, area.Width, area.Height);
                LayRemote();
            }
            main.PlaceDeck();
        }

        private string[] promptOptions = new string[0];

        private void LayToolbar()
        {
            if (toolbar == null) return;
            int h = toolbar.Height;
            stateChip.Location = new Point(D(16), (h - stateChip.Height) / 2);
            int x = toolbar.Width - D(12);
            foreach (Control b in new Control[] { moreBtn, connBtn, quickBtn, viewPick })
            {
                b.Location = new Point(x - b.Width, (h - b.Height) / 2);
                x = b.Left - D(6);
            }
            int lh = D(22);
            int room = Math.Max(D(10), x - stateChip.Right - D(22));
            string fits = "";
            foreach (string option in promptOptions)
                if (Ui.Measure(option, promptLabel.Font).Width + D(10) <= room) { fits = option; break; }
            promptLabel.Text = fits;
            promptLabel.Bounds = new Rectangle(stateChip.Right + D(12), (h - lh) / 2, room, lh);
        }

        private void LayBusy()
        {
            Control sp = busyBar.Controls["spin"];
            sp.Location = new Point(D(16), (busyBar.Height - sp.Height) / 2);
            stopBtn.Location = new Point(busyBar.Width - D(10) - stopBtn.Width, (busyBar.Height - stopBtn.Height) / 2);
            busyText.Bounds = new Rectangle(D(48), (busyBar.Height - D(22)) / 2, Math.Max(D(10), stopBtn.Left - D(60)), D(22));
        }

        private void ShowSession(Session s)
        {
            active = s;
            folder = null;
            strip.Active = s;
            strip.Invalidate();
            selected = Store.FindHost(s.Host.Id) ?? s.Host;
            list.SelectItem(selected);
            if (s.Host.IsRdp) { ShowRemote(s); main.Deck.For(s).TakeFocus(); return; }
            ClearArea();
            Palette p = Theme.P;
            termPanel = new Pane();
            termPanel.BackColor = p.Bg;
            toolbar = new Card();
            stateChip = new Chip("", "circle", p.Surface2, p.Muted);
            toolbar.Controls.Add(stateChip);
            promptLabel = Ui.Label("", Fonts.Mono(13f * Ui.Sc), p.Muted);
            promptLabel.AutoSize = false;
            promptLabel.AutoEllipsis = true;
            promptLabel.TextAlign = ContentAlignment.MiddleLeft;
            toolbar.Controls.Add(promptLabel);
            connBtn = new Btn(L.T("disconnect"), "link_off", BtnKind.Secondary, delegate { ToggleConnection(); }).Small();
            moreBtn = new Btn(null, "more_vert", BtnKind.Ghost, null).Small();
            moreBtn.Click += delegate { TerminalMenu(); };
            quickBtn = new Btn(L.T("deploy"), "rocket_launch", BtnKind.Secondary, null).Small();
            quickBtn.Click += delegate { if (selected != null) { main.Deploy.Prepare(selected, active != null && active.Visual && visual.Chosen.Count > 0 ? visual.Chosen : null, null); main.SelectTab(1); } };
            toolbar.Controls.Add(quickBtn);
            toolbar.Controls.Add(connBtn);
            toolbar.Controls.Add(moreBtn);
            viewPick = new Segmented(new[] { L.T("viewVisual"), L.T("viewConsole") }, new[] { "grid_view", "terminal" }, s.Visual ? 0 : 1);
            viewPick.Changed += delegate { s.ConsoleForLogin = s.NoVisual = false; visual.Forget(); SetView(viewPick.SelectedIndex == 0); };
            toolbar.Controls.Add(viewPick);
            termPanel.Controls.Add(toolbar);

            busyBar = new Card();
            ((Card)busyBar).Fill = p.OrangeSoft;
            Spinner spin = new Spinner(D(22));
            spin.Name = "spin";
            busyBar.Controls.Add(spin);
            busyText = Ui.Label("", Fonts.Strong(13.5f * Ui.Sc), p.Text);
            busyText.AutoSize = false;
            busyText.AutoEllipsis = true;
            busyText.TextAlign = ContentAlignment.MiddleLeft;
            busyBar.Controls.Add(busyText);
            stopBtn = new Btn(L.T("stop"), "stop", BtnKind.Danger, delegate { if (active != null) active.RequestStop(); }).Small();
            busyBar.Controls.Add(stopBtn);
            busyBar.Visible = false;
            termPanel.Controls.Add(busyBar);

            TermFrame frame = new TermFrame();
            frame.Name = "frame";
            term = new TerminalView();
            term.FontChanged2 += delegate { };
            frame.Controls.Add(term);
            termPanel.Controls.Add(frame);
            visual = new VisualView(this, s);
            termPanel.Controls.Add(visual);
            frame.Visible = !s.Visual;
            visual.Visible = s.Visual;
            area.Controls.Add(termPanel);
            term.Session = s;
            LayArea();
            lastToolbarKey = null;
            UpdateToolbar();
            if (!s.Visual) term.Focus();
            else main.ActiveControl = null;
        }

        internal VisualView Visual { get { return visual; } }

        internal void SetView(bool on)
        {
            if (active == null || termPanel == null) return;
            active.Visual = on;
            if (on && active.Typed) Sessions.Stale.Add(active.Host.Id);
            active.Typed = false;
            viewPick.SelectedIndex = on ? 0 : 1;
            termPanel.Controls["frame"].Visible = !on;
            visual.Visible = on;
            LayArea();
            lastToolbarKey = null;
            UpdateToolbar();
            if (!on) term.Focus();
        }

        private void CheckLogin()
        {
            if (active.Visual && active.NeedsInput)
            {
                active.ConsoleForLogin = true;
                SetView(false);
                main.Notify(L.T("loginInConsole"), "info");
            }
            else if (active.ConsoleForLogin && !active.NeedsInput && active.State == SessionState.Connected && active.Hostname.Length > 0)
            {
                active.ConsoleForLogin = false;
                SetView(true);
            }
        }

        private void WatchPrompts()
        {
            foreach (Session s in Sessions.All)
            {
                if (s.Host.IsRdp || !s.LostPrompt) continue;
                s.AcceptPrompt();
                if (!s.NoVisual) FallBack(s, L.T("noPrompt"));
            }
        }

        internal void FallBack(Session s, string why)
        {
            bool shown = s.Visual;
            s.NoVisual = true;
            s.Visual = s.ConsoleForLogin = false;
            Log.Warn("Visual view not available on " + s.Host.Name + ", console shown: " + why);
            if (s != active || termPanel == null || !shown) return;
            SetView(false);
            main.Notify(L.T("visualFailed"), "info");
        }

        private void RefreshSessionUi()
        {
            WatchPrompts();
            if (active == null || termPanel == null) return;
            CheckLogin();
            UpdateToolbar();
            if (!active.Visual) return;
            try { visual.Sync(); }
            catch (Exception ex)
            {
                Log.Error("Visual view: " + ex);
                FallBack(active, ex.Message);
            }
        }

        private string lastToolbarKey;

        private void UpdateToolbar()
        {
            if (active == null || toolbar == null) return;
            Palette p = Theme.P;
            Session s = active;
            string key = s.State + "|" + s.Busy + "|" + s.Status + "|" + s.Hostname + "|" + s.CursorLine.Length;
            string prompt = s.State == SessionState.Connected ? s.CursorLine : "";
            string mode = Cisco.Mode(prompt);
            key += "|" + mode;
            if (key == lastToolbarKey) return;
            lastToolbarKey = key;
            if (s.State == SessionState.Connected)
            {
                stateChip.Back = p.SuccessSoft; stateChip.Fore = p.Success; stateChip.SetText(L.T("stateConnected"));
            }
            else if (s.State == SessionState.Connecting)
            {
                stateChip.Back = p.WarningSoft; stateChip.Fore = p.Warning; stateChip.SetText(L.T("stateConnecting"));
            }
            else
            {
                stateChip.Back = p.Surface2; stateChip.Fore = p.Muted; stateChip.SetText(L.T("stateClosed"));
            }
            string ml = mode == "user" ? L.T("modeUser") : mode == "enable" ? L.T("modeEnable") : mode.StartsWith("config") ? L.T("modeConfig") : "";
            promptOptions = s.Hostname.Length > 0 ? new[] { s.Hostname + (ml.Length > 0 ? "   " + ml : ""), s.Hostname } : new[] { s.Host.Target };
            bool open = s.State != SessionState.Closed;
            connBtn.SetText(open ? L.T("disconnect") : L.T("reconnect"));
            connBtn.Icon = open ? "link_off" : "refresh";
            connBtn.Kind = open ? BtnKind.Secondary : BtnKind.Primary;
            quickBtn.Enabled = !s.Busy;
            bool busy = s.Busy;
            if (busyBar.Visible != busy)
            {
                busyBar.Visible = busy;
                LayArea();
            }
            if (busy) busyText.Text = L.T("typing") + "   " + s.Status;
            LayToolbar();
            toolbar.Invalidate();
        }

        private void ToggleConnection()
        {
            if (active == null) return;
            if (active.State == SessionState.Closed) Sessions.StartAsync(active);
            else active.Disconnect();
            UpdateToolbar();
            if (term != null && !active.Visual) term.Focus();
        }

        public void ApplyTermFont()
        {
            if (term != null) term.SetFont();
        }

        private void TerminalMenu()
        {
            ContextMenuStrip m = ThemedMenu.Make();
            bool idle = active.State == SessionState.Connected && !active.Busy;
            if (!active.Visual)
            {
                ThemedMenu.Item(m, L.T("copyAll"), "file_copy", delegate { term.CopyAll(); main.Notify(L.T("copied"), "ok"); });
                ThemedMenu.Item(m, L.T("paste"), "content_paste", delegate { term.Paste(); });
                ThemedMenu.Item(m, L.T("clearScreen"), "clear_all", delegate { active.Term.Clear(); });
                if (active.Host.Kind == "serial" || (active.Host.Kind == "telnet" && !active.Host.Raw)) ThemedMenu.Item(m, L.T("sendBreak"), "bolt", delegate { active.SendBreak(); });
                m.Items.Add(new ToolStripSeparator());
            }
            ThemedMenu.Item(m, L.T("backupConfig"), "backup", delegate { Backup(selected); }).Enabled = idle;
            ThemedMenu.Item(m, L.T("importConfig"), "download", delegate { ImportConfig(selected); }).Enabled = idle;
            ThemedMenu.Item(m, L.T("detectPorts"), "manage_search", delegate { DetectFor(selected); }).Enabled = idle;
            ThemedMenu.Item(m, L.T("editSwitchShort"), "edit", delegate { EditHost(selected); });
            m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem close = ThemedMenu.Item(m, L.T("closeSession"), "close", delegate { CloseSession(active); });
            close.Tag = "danger";
            m.Show(moreBtn, new Point(moreBtn.Width - m.PreferredSize.Width, moreBtn.Height + D(4)));
        }

        private void CloseSession(Session s)
        {
            if (s == null) return;
            if (s.Writing)
            {
                main.Notify(L.T("busyWait"), "warn");
                return;
            }
            Sessions.Close(s);
            if (active == s) ShowOverview();
        }

        private void CloseSessions(List<Session> which, bool all)
        {
            List<Session> free = new List<Session>(which);
            int kept = free.RemoveAll(delegate(Session s) { return s.Writing; });
            int live = free.FindAll(delegate(Session s) { return s.State != SessionState.Closed; }).Count;
            if (free.Count == 0) { if (kept > 0) main.Notify(L.T("busyWait"), "warn"); return; }
            if (live > 0 && !Program.Rendering && !Dialogs.Ask(main, L.T(all ? "closeAllTitle" : "closeOthersTitle"), live == 1 ? L.T("closeOneText") : L.F("closeManyText", live), L.T("closeWord"), L.T("cancel"), "link_off", true)) return;
            bool shown = active != null && free.Contains(active);
            foreach (Session s in free) if (!s.Writing && Sessions.All.Contains(s)) Sessions.Close(s);
            if (shown) ShowOverview();
            if (kept > 0) main.Notify(L.T("closeKept"), "warn");
        }

        private void Reconnect(Session s)
        {
            if (s.Writing) { main.Notify(L.T("busyWait"), "warn"); return; }
            Sessions.Restart(s);
            if (s != active) return;
            if (s.Host.IsRdp) ShowRemote(s);
            else ShowSession(s);
        }

        private void Disconnect(Session s)
        {
            if (s.Writing) { main.Notify(L.T("busyWait"), "warn"); return; }
            if (s.Host.IsRdp) main.Deck.For(s).Stop();
            else s.Disconnect();
        }

        internal static ContextMenuStrip LastMenu;

        private void TabMenu(Session s, Point pt)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            bool open = s.State != SessionState.Closed;
            Host h = Store.FindHost(s.Host.Id);
            ThemedMenu.Item(m, L.T("reconnect"), "refresh", delegate { Reconnect(s); }).Enabled = !s.Writing;
            ThemedMenu.Item(m, L.T("disconnect"), "link_off", delegate { Disconnect(s); }).Enabled = open && !s.Writing;
            if (s.Host.IsRdp) ThemedMenu.Item(m, L.T("fullScreen"), "crop_square", delegate { ShowSession(s); main.Deck.For(s).GoFull(); }).Enabled = s.State == SessionState.Connected;
            else if (h != null)
            {
                m.Items.Add(new ToolStripSeparator());
                ThemedMenu.Item(m, L.T("deployHere"), "rocket_launch", delegate { main.Deploy.Prepare(h, null, null); main.SelectTab(1); });
                ThemedMenu.Item(m, L.T("backupConfig"), "backup", delegate { Backup(h); }).Enabled = !s.Busy;
            }
            m.Items.Add(new ToolStripSeparator());
            if (h != null) ThemedMenu.Item(m, L.T("edit"), "edit", delegate { EditHost(h); }).Enabled = !s.Writing;
            ThemedMenu.Item(m, L.T("closeWord"), "close", delegate { CloseSession(s); }).Enabled = !s.Writing;
            List<Session> others = Sessions.All.FindAll(delegate(Session x) { return x != s; });
            if (others.Count > 0) ThemedMenu.Item(m, L.T("closeOthers"), "close", delegate { CloseSessions(others, false); });
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            LastMenu = m;
            m.Show(strip, pt);
        }

        public void Connect(Host h)
        {
            if (h == null) return;
            Session s = Sessions.For(h.Id);
            if (s == null)
            {
                s = Sessions.Open(h, 120, 32);
            }
            else if (s.State == SessionState.Closed) Sessions.StartAsync(s);
            strip.SetSessions(Sessions.All, s);
            ShowSession(s);
        }

        public static void WireSession(Session s)
        {
            MainForm main = MainForm.Instance;
            s.HostKeyPrompt += delegate(string fp)
            {
                if (Program.Rendering) { s.AnswerHostKey(true); return; }
                Sessions.Post(delegate
                {
                    bool trust = Dialogs.Ask(main, L.T("hostKeyTitle"), L.F("hostKeyText", s.Host.Name, fp.Length > 0 ? fp : "?"), L.T("trust"), L.T("cancel"), "key", false);
                    s.AnswerHostKey(trust);
                });
            };
            s.Notice += delegate(string what)
            {
                Sessions.Post(delegate
                {
                    if (what == "password-rejected") main.Notify(L.T("passwordRejected"), "error");
                    else if (what == "hostkey-changed")
                    {
                        if (Dialogs.Ask(main, L.T("keyChangedTitle"), L.F("keyChangedText", s.Host.Name), L.T("forgetKey"), L.T("cancel"), "warning", true))
                        {
                            Ssh.ForgetKey(s.Host.Address);
                            if (s.Host.Port != 22) Ssh.ForgetKey("[" + s.Host.Address + "]:" + s.Host.Port);
                            Sessions.StartAsync(s);
                        }
                    }
                });
            };
        }

        private void AskPorts(Session s)
        {
            Host h = Store.FindHost(s.Host.Id);
            if (h == null) return;
            using (ChoiceForm f = new ChoiceForm(h))
            {
                DialogResult r = f.ShowDialog(main);
                h.PortsAsked = true;
                Store.ReplaceHost(h);
                if (r != DialogResult.OK) return;
                if (f.Choice == "detect") DetectFor(h);
                else EditHost(h);
            }
        }

        public void DetectFor(Host h)
        {
            if (h == null) return;
            Session s = Sessions.For(h.Id);
            if (s == null || s.State == SessionState.Closed)
            {
                Connect(h);
                s = Sessions.For(h.Id);
            }
            else if (active != s) ShowSession(s);
            if (s.Busy) { main.Notify(L.T("busyWait"), "warn"); return; }
            Session ses = s;
            Thread t = new Thread(delegate()
            {
                try
                {
                    List<PortStatus> found = Deployer.Detect(ses);
                    Sessions.Post(delegate { Sessions.SaveStatus(h.Id, found); ApplyDetected(h.Id, found, true); });
                }
                catch (Exception ex)
                {
                    Log.Warn("Detect on " + h.Name + ": " + ex.Message);
                    Sessions.Post(delegate { Dialogs.Problem(main, L.T("detectFailed"), ex.Message); });
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private void ApplyDetected(string hostId, List<PortStatus> found, bool say)
        {
            Host h = Store.FindHost(hostId);
            if (h == null) return;
            h.Ports.Clear();
            foreach (PortStatus st in found) h.Ports.Add(new PortInfo(st.Port, ""));
            h.PortsAsked = true;
            Store.ReplaceHost(h);
            if (say) main.Notify(L.F("portsDetected", found.Count), "ok");
            main.Deploy.SessionsChanged();
        }

        private void HostMenu(Host h, Control at, Point pt)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            Session s = Sessions.For(h.Id);
            ThemedMenu.Item(m, s != null && s.State != SessionState.Closed ? L.T(h.IsRdp ? "openSwitch" : "openTerminal") : L.T("connect"), "play_arrow", delegate { Connect(h); });
            if (!h.IsRdp)
            {
                ThemedMenu.Item(m, L.T("deployHere"), "rocket_launch", delegate { main.Deploy.Prepare(h, null, null); main.SelectTab(1); });
                m.Items.Add(new ToolStripSeparator());
                ThemedMenu.Item(m, L.T("backupConfig"), "backup", delegate { Backup(h); });
                ThemedMenu.Item(m, L.T("importConfig"), "download", delegate { ImportConfig(h); });
            }
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("exportSwitch"), "upload", delegate { Transfer.ExportSwitches(main, new List<Host> { h }, new List<string>(), h.Group, h.Name); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("edit"), "edit", delegate { EditHost(h); });
            ThemedMenu.Item(m, L.T("duplicate"), "content_copy", delegate { Duplicate(h); });
            ThemedMenu.Item(m, L.T("moveTo"), "folder_open", delegate { MoveHosts(new List<Host> { h }); });
            m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem del = ThemedMenu.Item(m, L.T("delete"), "delete", delegate { DeleteHost(h); });
            del.Tag = "danger";
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(at, pt);
        }

        private void AddHost()
        {
            using (HostDialog d = new HostDialog(null, folder ?? ""))
            {
                if (d.ShowDialog(main) != DialogResult.OK || d.Result == null) return;
                Store.ReplaceHost(d.Result);
                ShowHost(d.Result);
                main.Notify(L.F("switchAdded", d.Result.Name), "ok");
            }
        }

        public void EditHost(Host h)
        {
            if (h == null) return;
            using (HostDialog d = new HostDialog(h))
            {
                if (d.ShowDialog(main) != DialogResult.OK || d.Result == null) return;
                Store.ReplaceHost(d.Result);
                selected = d.Result;
                Session open = Sessions.For(h.Id);
                if (open != null && open.Host.Kind != d.Result.Kind)
                {
                    bool shown = open == active;
                    Sessions.Close(open);
                    if (shown) active = null;
                }
                else if (open != null) open.Host.Load(d.Result.ToJson());
                if (active == null) ShowOverview();
                main.Notify(L.T("saved"), "ok");
            }
        }

        private void Duplicate(Host h)
        {
            Host c = h.Clone();
            c.Id = Guid.NewGuid().ToString("N");
            c.Name = L.F("copyOf", h.Name);
            c.LastConnected = DateTime.MinValue;
            Store.ReplaceHost(c);
            ShowHost(c);
        }

        private static void Forget(Host h)
        {
            Session s = Sessions.For(h.Id);
            if (s != null) Sessions.Close(s);
            Store.Hosts.Remove(h);
            if (h.Kind == "demo") DemoSwitch.Forget(h.Id);
        }

        private void DeleteHost(Host h)
        {
            if (AnyBusy(new List<Host> { h })) return;
            if (!Dialogs.Ask(main, L.T(h.IsRdp ? "deleteRdp" : "deleteSwitch"), L.F(h.IsRdp ? "deleteRdpText" : "deleteSwitchText", h.Name), L.T("delete"), L.T("cancel"), "delete", true)) return;
            Forget(h);
            Store.SaveHosts();
            selected = FirstHost();
            ShowOverview();
            main.Notify(L.F("switchDeleted", h.Name), "ok");
        }
    }

    internal sealed class TermFrame : Pane
    {
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : Theme.P.Bg);
            Icons.Smooth(g);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Ui.FillRound(g, r, 12 * Ui.Sc, Theme.T.Bg);
            Ui.StrokeRound(g, r, 12 * Ui.Sc, Theme.P.Dark || Theme.TermMode == "dark" ? Theme.Mix(Theme.T.Bg, Color.White, 0.08f) : Theme.P.Border, Math.Max(1f, Ui.Sc));
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            using (System.Drawing.Drawing2D.GraphicsPath p = Icons.Rounded(new RectangleF(0, 0, Width, Height), 12 * Ui.Sc))
                Region = new Region(p);
        }
    }

    internal sealed class EmptyState : Pane
    {
        private readonly string title, text;
        private readonly Btn action;

        public EmptyState(string title, string text, string actionText, string icon, EventHandler click)
        {
            this.title = title;
            this.text = text;
            BackColor = Color.Transparent;
            if (actionText != null)
            {
                action = new Btn(actionText, icon, BtnKind.Primary, click);
                Controls.Add(action);
            }
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            if (Parent != null) BackColor = Parent.BackColor == Color.Transparent ? Theme.P.Bg : Parent.BackColor;
        }

        private int ContentTop
        {
            get
            {
                int h = Ui.D(72) + Ui.D(16) + Ui.D(28) + Ui.WrapHeight(text, Fonts.Body(14f * Ui.Sc), Math.Min(Width - Ui.D(40), Ui.D(540))) + Ui.D(22) + Ui.D(40);
                return Math.Max(Ui.D(10), (Height - h) / 2);
            }
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (action == null) return;
            int tw = Math.Min(Width - Ui.D(40), Ui.D(540));
            int y = ContentTop + Ui.D(72) + Ui.D(16) + Ui.D(28) + Ui.WrapHeight(text, Fonts.Body(14f * Ui.Sc), tw) + Ui.D(22);
            int total = action.Width;
            int x = (Width - total) / 2;
            action.Location = new Point(x, y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Palette p = Theme.P;
            Icons.Smooth(g);
            int y = ContentTop;
            int s = Ui.D(72);
            Icons.NovaBadge(g, new RectangleF((Width - s) / 2f, y, s, s));
            y += s + Ui.D(16);
            Ui.Text(g, title, Fonts.Head(17f * Ui.Sc), new Rectangle(0, y, Width, Ui.D(28)), p.Text, Ui.Center);
            y += Ui.D(28);
            int tw = Math.Min(Width - Ui.D(40), Ui.D(540));
            TextRenderer.DrawText(g, text, Fonts.Body(14f * Ui.Sc), new Rectangle((Width - tw) / 2, y, tw, Ui.WrapHeight(text, Fonts.Body(14f * Ui.Sc), tw) + Ui.D(4)), p.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }
    }

    internal sealed class SessionStrip : Painted
    {
        private readonly List<Session> sessions = new List<Session>();
        public Session Active;
        public event Action<Session> Selected;
        public event Action<Session> CloseRequested;
        public event Action<Session, Point> MenuRequested;
        private readonly List<Session> hidden = new List<Session>();
        private Rectangle more = Rectangle.Empty;
        private bool overMore;
        private int first;
        private readonly List<KeyValuePair<Rectangle, Session>> tabs = new List<KeyValuePair<Rectangle, Session>>();
        private int hover = -2;
        private bool hoverClose;
        private readonly System.Windows.Forms.Timer tick;

        public SessionStrip()
        {
            Cursor = Cursors.Default;
            tick = new System.Windows.Forms.Timer();
            tick.Interval = 400;
            tick.Tick += delegate { if (sessions.Exists(delegate(Session s) { return s.Busy; })) Invalidate(); };
            tick.Start();
        }

        public void SetSessions(List<Session> all, Session active)
        {
            sessions.Clear();
            sessions.AddRange(all);
            Active = active;
            Invalidate();
        }

        private void LayoutTabs(Graphics g)
        {
            tabs.Clear();
            int x = 0;
            Font f = Fonts.Strong(13.5f * Sc);
            int ow = Ui.Measure(L.T("overview"), f).Width + D(52);
            tabs.Add(new KeyValuePair<Rectangle, Session>(new Rectangle(x, 0, ow, Height), null));
            x += ow + D(6);
            int avail = Width - x;
            hidden.Clear();
            more = Rectangle.Empty;
            int fit = Math.Max(1, (avail + D(6)) / D(140));
            int start = 0, count = sessions.Count;
            if (count > fit)
            {
                avail -= D(66);
                fit = Math.Max(1, (avail + D(6)) / D(140));
                int act = Active == null ? -1 : sessions.IndexOf(Active);
                if (act >= 0 && act < first) first = act;
                if (act >= first + fit) first = act - fit + 1;
                first = Math.Max(0, Math.Min(first, count - fit));
                start = first;
                count = fit;
            }
            else first = 0;
            int each = count == 0 ? 0 : Math.Min(D(230), Math.Max(D(60), (avail + D(6)) / count - D(6)));
            for (int i = 0; i < sessions.Count; i++)
            {
                Session s = sessions[i];
                if (i < start || i >= start + count) { hidden.Add(s); continue; }
                int w = Math.Min(each, Ui.Measure(s.Host.Name, f).Width + D(70));
                tabs.Add(new KeyValuePair<Rectangle, Session>(new Rectangle(x, 0, w, Height), s));
                x += w + D(6);
            }
            if (hidden.Count > 0) more = new Rectangle(x, 0, D(60), Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            Palette p = Theme.P;
            LayoutTabs(g);
            Font f = Fonts.Strong(13.5f * Sc);
            for (int i = 0; i < tabs.Count; i++)
            {
                Rectangle r = tabs[i].Key;
                Session s = tabs[i].Value;
                bool act = s == Active;
                bool hv = hover == i;
                RectangleF rr = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1);
                if (act)
                {
                    Ui.FillRound(g, rr, 10 * Sc, p.Surface);
                    Ui.StrokeRound(g, rr, 10 * Sc, p.Border, Math.Max(1f, Sc));
                }
                else if (hv) Ui.FillRound(g, rr, 10 * Sc, p.HoverFill);
                int x = r.X + D(14);
                if (s == null)
                {
                    Icons.Draw(g, "dashboard", new RectangleF(x, r.Y, D(20), r.Height), act ? p.Orange : p.Muted, 19 * Sc, act);
                    Ui.Text(g, L.T("overview"), f, new Rectangle(x + D(26), r.Y, r.Right - x - D(30), r.Height), act ? p.Text : p.Muted, Ui.Left);
                    continue;
                }
                Color dot = s.State == SessionState.Connected ? p.Success : s.State == SessionState.Connecting ? p.Warning : p.Faint;
                if (s.Busy && DateTime.Now.Millisecond < 500) dot = p.Orange;
                float d = 9 * Sc;
                using (SolidBrush br = new SolidBrush(dot)) g.FillEllipse(br, x, r.Y + (r.Height - d) / 2f, d, d);
                Ui.Text(g, s.Host.Name, f, new Rectangle(x + D(18), r.Y, r.Width - D(18) - D(46), r.Height), act ? p.Text : p.Muted, Ui.Left);
                RectangleF cb = new RectangleF(r.Right - D(32), r.Y + (r.Height - D(24)) / 2f, D(24), D(24));
                if (hv || act)
                {
                    if (hv && hoverClose) Ui.FillRound(g, cb, 6 * Sc, p.HoverFill);
                    Icons.Draw(g, "close", cb, hv && hoverClose ? p.Text : p.Faint, 16 * Sc, false);
                }
            }
            if (more.IsEmpty) return;
            if (overMore) Ui.FillRound(g, new RectangleF(more.X + 0.5f, more.Y + 0.5f, more.Width - 1, more.Height - 1), 10 * Sc, p.HoverFill);
            Ui.Text(g, "+" + hidden.Count, f, new Rectangle(more.X + D(10), more.Y, more.Width - D(30), more.Height), p.Muted, Ui.Left);
            Icons.Draw(g, "expand_more", new RectangleF(more.Right - D(26), more.Y, D(18), more.Height), p.Muted, 17 * Sc, false);
        }

        internal bool Shows(Session s) { return tabs.Exists(delegate(KeyValuePair<Rectangle, Session> t) { return t.Value == s && t.Key.Right <= Width; }); }

        internal int TabX(Session s) { return tabs.Find(delegate(KeyValuePair<Rectangle, Session> t) { return t.Value == s; }).Key.X + D(30); }

        private void ShowHidden()
        {
            ContextMenuStrip m = ThemedMenu.Make();
            m.MaximumSize = new Size(D(420), D(460));
            foreach (Session s in hidden)
            {
                Session one = s;
                ThemedMenu.Item(m, s.Host.Name, SwitchesPage.KindIcon(s.Host), delegate { Pick(one); });
            }
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(this, new Point(more.X, Height + D(2)));
        }

        private void Pick(Session s)
        {
            Active = s;
            Invalidate();
            Action<Session> h = Selected;
            if (h != null) h(s);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = -2;
            bool hc = false;
            for (int i = 0; i < tabs.Count; i++)
            {
                if (!tabs[i].Key.Contains(e.Location)) continue;
                h = i;
                hc = tabs[i].Value != null && e.X > tabs[i].Key.Right - D(34);
            }
            bool om = more.Contains(e.Location);
            if (h != hover || hc != hoverClose || om != overMore) { hover = h; hoverClose = hc; overMore = om; Invalidate(); }
            Cursor = h >= 0 || om ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hover = -2;
            overMore = false;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (more.Contains(e.Location)) { ShowHidden(); return; }
            for (int i = 0; i < tabs.Count; i++)
            {
                if (!tabs[i].Key.Contains(e.Location)) continue;
                Session s = tabs[i].Value;
                if (s != null && (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && e.X > tabs[i].Key.Right - D(34))))
                {
                    Action<Session> c = CloseRequested;
                    if (c != null) c(s);
                    return;
                }
                if (s != null && e.Button == MouseButtons.Right)
                {
                    Action<Session, Point> menu = MenuRequested;
                    if (menu != null) menu(s, e.Location);
                    return;
                }
                if (e.Button == MouseButtons.Left) Pick(s);
                return;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) tick.Dispose();
            base.Dispose(disposing);
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class FolderRow
    {
        public string Path = "";
        public int Depth, Count;
        public bool Open;
    }

    internal sealed partial class SwitchesPage
    {
        private readonly Dictionary<string, FolderRow> folderRows = new Dictionary<string, FolderRow>(StringComparer.CurrentCultureIgnoreCase);
        private string folder, shownFolder;
        private Card folderCard;
        private ItemList folderList;
        private Btn moveMany, deleteMany;
        private bool picked;
        private int overZone;

        private int AddLevel(List<object> items, string parent, int depth, string q)
        {
            int count = 0;
            foreach (object item in Store.Level(parent))
            {
                Host h = item as Host;
                if (h != null)
                {
                    if (q.Length > 0 && h.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) < 0 && h.Address.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    items.Add(h);
                    count++;
                    continue;
                }
                string path = (string)item;
                FolderRow row;
                if (!folderRows.TryGetValue(path, out row)) folderRows[path] = row = new FolderRow();
                row.Path = path;
                row.Depth = depth;
                row.Open = q.Length > 0 || !Store.Collapsed.Contains(path);
                List<object> inside = new List<object>();
                bool named = q.Length > 0 && Store.LeafOf(path).IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0;
                row.Count = AddLevel(inside, path, depth + 1, named ? "" : q);
                count += row.Count;
                if (q.Length > 0 && inside.Count == 0 && !named) continue;
                items.Add(row);
                if (row.Open) items.AddRange(inside);
            }
            return count;
        }

        private void PaintRow(Graphics g, Rectangle r, object item, bool sel, bool hover)
        {
            FolderRow f = item as FolderRow;
            if (f == null) { PaintHost(g, r, item, sel, hover); return; }
            Palette p = Theme.P;
            ItemList.Row(g, r, sel, hover);
            int x = r.X + D(12) + Math.Min(f.Depth, 6) * D(14);
            Icons.Draw(g, f.Open ? "expand_more" : "chevron_right", new RectangleF(x, r.Y, D(18), r.Height), p.Muted, 17 * Ui.Sc, false);
            Icons.Draw(g, f.Open ? "folder_open" : "folder", new RectangleF(x + D(19), r.Y, D(20), r.Height), sel ? p.Orange : p.Teal, 18 * Ui.Sc, true);
            string n = f.Count.ToString();
            Font small = Fonts.Body(12f * Ui.Sc);
            int nw = Ui.Measure(n, small).Width;
            int tx = x + D(46);
            Ui.Text(g, Store.LeafOf(f.Path), Fonts.Strong(13.5f * Ui.Sc), new Rectangle(tx, r.Y, r.Right - tx - nw - D(26), r.Height), p.Text, Ui.Left);
            Ui.Text(g, n, small, new Rectangle(r.Right - D(16) - nw, r.Y, nw + D(2), r.Height), p.Muted, Ui.Left);
        }

        private void PaintHost(Graphics g, Rectangle r, object item, bool sel, bool hover)
        {
            Palette p = Theme.P;
            Host h = (Host)item;
            ItemList.Row(g, r, sel, hover);
            int depth = h.Group.Length == 0 ? 0 : Math.Min(h.Group.Split('/').Length, 7);
            RectangleF ib = new RectangleF(r.X + D(14) + depth * D(14) + (depth > 0 ? D(3) : 0), r.Y + (r.Height - D(20)) / 2f, D(20), D(20));
            Icons.Draw(g, KindIcon(h), ib, sel ? p.Orange : p.Muted, 18 * Ui.Sc, false);
            Session s = Sessions.For(h.Id);
            if (s != null)
            {
                Color dot = s.State == SessionState.Connected ? p.Success : s.State == SessionState.Connecting ? p.Warning : p.Faint;
                float d = 8 * Ui.Sc;
                RectangleF dr = new RectangleF(ib.Right - d + D(3), ib.Bottom - d + D(2), d, d);
                using (SolidBrush br = new SolidBrush(sel ? p.OrangeSoft : (hover ? p.HoverFill : p.Bg))) g.FillEllipse(br, RectangleF.Inflate(dr, 2 * Ui.Sc, 2 * Ui.Sc));
                using (SolidBrush br = new SolidBrush(dot)) g.FillEllipse(br, dr);
            }
            int tx = (int)ib.Right + D(9);
            int room = r.Right - tx - D(16);
            Font strong = Fonts.Strong(13.5f * Ui.Sc), small = Fonts.Body(12f * Ui.Sc);
            int nw = Ui.Measure(h.Name, strong).Width;
            string where = h.Kind == "demo" ? L.T("labShort") : h.Kind == "serial" ? h.ComPort : h.Target;
            int ww = Ui.Measure(where, small).Width;
            bool fits = nw + ww + D(12) <= room;
            Ui.Text(g, h.Name, strong, new Rectangle(tx, r.Y, fits ? nw + D(2) : room, r.Height), p.Text, Ui.Left);
            if (fits) Ui.Text(g, where, small, new Rectangle(r.Right - D(16) - ww, r.Y, ww + D(2), r.Height), p.Muted, Ui.Left);
        }

        private void OpenFolder(FolderRow f)
        {
            folder = f.Path;
            active = null;
            strip.SetSessions(Sessions.All, null);
            ShowOverview();
        }

        private static void Collect(string path, List<object> into)
        {
            foreach (object item in Store.Level(path))
                if (item is Host) into.Add(item);
                else Collect((string)item, into);
        }

        private List<Host> Picks
        {
            get
            {
                List<Host> r = new List<Host>();
                List<object> from = list.Marked.Count > 1 ? list.Marked : folderList == null ? new List<object>() : folderList.Marked;
                foreach (object o in from) if (o is Host) r.Add((Host)o);
                return r;
            }
        }

        private void OnTreeMarks()
        {
            if (list.Marked.Count == 0) return;
            if (list.Marked.Count == 1) { ShowHost((Host)list.Marked[0]); return; }
            folder = null;
            strip.SetSessions(Sessions.All, null);
            ShowOverview();
        }

        private void BuildPicked(Pane c)
        {
            picked = true;
            BuildList(c, new List<object>(list.Marked), "checklist", "");
        }

        private void BuildFolder(Pane c)
        {
            shownFolder = folder;
            List<object> inside = new List<object>();
            Collect(folder, inside);
            if (inside.Count == 0)
            {
                EmptyState es = new EmptyState(L.T("folderEmptyTitle"), L.T("folderEmptyText"), L.T("addSwitch"), "add", delegate { AddHost(); });
                es.Name = "empty";
                c.Controls.Add(es);
                return;
            }
            BuildList(c, inside, "folder_open", folder.Replace("/", " / "));
        }

        private void BuildList(Pane c, List<object> inside, string icon, string title)
        {
            folderCard = new Card();
            folderCard.Icon = icon;
            folderCard.Title = title;
            c.Controls.Add(folderCard);
            deleteMany = new Btn(L.T("delete"), "delete", BtnKind.Danger, delegate { DeleteHosts(Picks); }).Small();
            moveMany = new Btn(L.T("moveTo"), "folder_open", BtnKind.Secondary, delegate { MoveHosts(Picks); }).Small();
            folderCard.Controls.Add(moveMany);
            folderCard.Controls.Add(deleteMany);
            folderList = new ItemList();
            folderList.HeightOf = delegate { return D(56); };
            folderList.PaintItem = PaintInside;
            folderList.EmptyNova = false;
            folderList.SetItems(inside, null);
            folderList.Activated += delegate(object o) { Connect((Host)o); };
            folderList.Multi = !picked;
            overZone = 0;
            folderList.MarksChanged += delegate { RefreshFolder(); LayArea(); };
            folderList.ItemClicked += delegate(object o, Point pt)
            {
                int z = ZoneAt(pt.X);
                Host h = (Host)o;
                if (z == 1) Connect(h);
                else if (z == 2) EditHost(h);
                else if (z == 3) DeleteHost(h);
            };
            folderList.ContextRequested += delegate(object o, Point pt) { if (Picks.Count > 1) ManyMenu(folderList, pt); else HostMenu((Host)o, folderList, pt); };
            folderList.MouseMove += delegate(object o, MouseEventArgs e) { SetZone(ZoneAt(e.X)); };
            folderList.MouseLeave += delegate { SetZone(0); };
            folderCard.Controls.Add(folderList);
            RefreshFolder();
        }

        private int ConnectLeft { get { return DeleteLeft - D(38) - D(8) - D(116); } }
        private int DeleteLeft { get { return folderList.Width - D(16) - D(34); } }

        private int ZoneAt(int x)
        {
            if (Picks.Count > 1) return 0;
            if (x >= ConnectLeft && x < ConnectLeft + D(116)) return 1;
            if (x >= DeleteLeft - D(38) && x < DeleteLeft - D(4)) return 2;
            return x >= DeleteLeft && x < DeleteLeft + D(34) ? 3 : 0;
        }

        private void SetZone(int z)
        {
            if (z == overZone || folderList == null) return;
            overZone = z;
            Tips.Set(folderList, z == 2 ? L.T("edit") : z == 3 ? L.T("delete") : null);
            folderList.Invalidate();
        }

        private void RefreshFolder()
        {
            if (folderList == null) return;
            int live = 0;
            foreach (object o in folderList.Items)
            {
                Session s = Sessions.For(((Host)o).Id);
                if (s != null && s.State == SessionState.Connected) live++;
            }
            int n = folderList.Items.Count;
            bool mixed = folderList.Items.Exists(delegate(object o) { return ((Host)o).IsRdp; });
            int marked = Picks.Count;
            moveMany.Visible = deleteMany.Visible = marked > 0;
            if (picked) folderCard.Title = L.F(mixed ? "pickedConnections" : "pickedSwitches", n);
            if (picked) folderCard.Subtitle = L.F("connectedCount", live);
            else if (marked > 0) folderCard.Subtitle = L.F("markedCount", marked);
            else folderCard.Subtitle = (n == 1 ? L.T(mixed ? "oneConnection" : "oneSwitch") : L.F(mixed ? "manyConnections" : "manySwitches", n)) + ", " + L.F("connectedCount", live);
            folderCard.Invalidate();
            folderList.Invalidate();
        }

        private void PaintInside(Graphics g, Rectangle r, object item, bool sel, bool hover)
        {
            Palette p = Theme.P;
            Host h = (Host)item;
            Session s = Sessions.For(h.Id);
            bool live = s != null && s.State != SessionState.Closed;
            int marked = Picks.Count;
            ItemList.Row(g, r, !picked && folderList.Marked.Contains(item), hover);
            Color c = s != null && s.State == SessionState.Connected ? p.Success : live ? p.Warning : p.Muted;
            Icons.Draw(g, KindIcon(h), new RectangleF(r.X + D(16), r.Y, D(24), r.Height), c, 22 * Ui.Sc, false);
            int right = r.Right - D(24);
            if (marked < 2)
            {
                right = ConnectLeft;
                RowButton(g, r, DeleteLeft - D(38), "edit", hover && overZone == 2);
                RowButton(g, r, DeleteLeft, "delete", hover && overZone == 3);
                bool over = hover && overZone == 1;
                RectangleF b = new RectangleF(ConnectLeft + 0.5f, r.Y + (r.Height - D(34)) / 2f, D(116) - 1, D(34));
                Color back = over ? p.Surface2 : p.Surface;
                Ui.FillRound(g, b, 10 * Ui.Sc, back);
                Ui.StrokeRound(g, b, 10 * Ui.Sc, over ? p.Track : p.Border, Math.Max(1f, Ui.Sc));
                Ui.Text(g, L.T(live ? "openSwitch" : "connect"), Fonts.Strong(13f * Ui.Sc), Rectangle.Round(b), p.Text, Ui.Center);
            }
            int tx = r.X + D(54), room = right - tx - D(12);
            string sub = h.Kind == "demo" ? h.DemoModel : h.Target;
            int skip = string.IsNullOrEmpty(shownFolder) ? 0 : shownFolder.Length + 1;
            if (h.Group.Length > skip) sub = h.Group.Substring(skip).Replace("/", " / ") + "   " + sub;
            Ui.Text(g, h.Name, Fonts.Strong(14f * Ui.Sc), new Rectangle(tx, r.Y + D(8), room, D(21)), p.Text, Ui.Left);
            Ui.Text(g, sub, Fonts.Body(12.5f * Ui.Sc), new Rectangle(tx, r.Y + D(29), room, D(19)), p.Muted, Ui.Left);
        }

        private void RowButton(Graphics g, Rectangle r, int x, string icon, bool over)
        {
            Palette p = Theme.P;
            RectangleF b = new RectangleF(x + 0.5f, r.Y + (r.Height - D(34)) / 2f, D(34) - 1, D(34));
            if (over) Ui.FillRound(g, b, 10 * Ui.Sc, icon == "delete" ? p.DangerSoft : p.Surface2);
            Icons.Draw(g, icon, b, !over ? p.Muted : icon == "delete" ? p.Danger : p.Text, 19 * Ui.Sc, false);
        }

        private void ManyMenu(Control at, Point pt)
        {
            List<Host> hosts = Picks;
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("moveTo"), "folder_open", delegate { MoveHosts(hosts); });
            ThemedMenu.Item(m, L.T("exportPicked"), "upload", delegate { Transfer.ExportSwitches(main, hosts, new List<string>(), "", "Switchsmith-switches"); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("delete"), "delete", delegate { DeleteHosts(hosts); }).Tag = "danger";
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(at, pt);
        }

        private void MoveHosts(List<Host> hosts)
        {
            if (hosts.Count == 0) return;
            string path;
            if (Store.Folders.Count == 0)
            {
                string name = Dialogs.Input(main, L.T("newFolder"), L.T("folderName"), "", "folder");
                path = name == null ? "" : Store.CleanFolder(name);
                if (path.Length == 0) return;
            }
            else
                using (MoveForm f = new MoveForm(hosts))
                {
                    if (f.ShowDialog(main) != DialogResult.OK) return;
                    path = f.Folder;
                }
            MoveTo(hosts, path);
        }

        private void MoveTo(List<Host> hosts, string path)
        {
            string to = Store.EnsureFolder(path);
            foreach (Host h in hosts) h.Group = to;
            Store.Collapsed.Remove(to);
            Store.SaveHosts();
            string where = to.Length == 0 ? L.T("noFolder") : to.Replace("/", " / ");
            main.Notify(hosts.Count == 1 ? L.F("movedOne", hosts[0].Name, where) : L.F("movedMany", hosts.Count, where), "ok");
        }

        private void DeleteHosts(List<Host> hosts)
        {
            if (hosts.Count == 0) return;
            if (hosts.Count == 1) { DeleteHost(hosts[0]); return; }
            if (AnyBusy(hosts)) return;
            if (!Program.Rendering && !Dialogs.Ask(main, L.F("deleteManyTitle", hosts.Count), L.T("deleteManyText"), L.T("delete"), L.T("cancel"), "delete", true)) return;
            if (AnyBusy(hosts)) return;
            foreach (Host h in hosts) Forget(h);
            Store.SaveHosts();
            if (selected == null) { selected = FirstHost(); if (active == null) ShowOverview(); }
            main.Notify(L.F("deletedMany", hosts.Count), "ok");
        }

        private bool AnyBusy(List<Host> hosts)
        {
            bool busy = hosts.Exists(delegate(Host h) { Session s = Sessions.For(h.Id); return s != null && s.Writing; });
            if (busy) main.Notify(L.T("busyWait"), "warn");
            return busy;
        }

        private void Reveal(Host h)
        {
            if (h.Group.Length == 0 || list.Items.Contains(h)) return;
            bool opened = false;
            for (string p = h.Group; p.Length > 0; p = Store.ParentOf(p)) opened |= Store.Collapsed.Remove(p);
            if (!opened) return;
            Store.SaveHosts(false);
            Fill();
        }

        private bool OnArrow(FolderRow f, Point pt)
        {
            int x = D(8) + Math.Min(f.Depth, 6) * D(14);
            return pt.X >= x && pt.X < x + D(26);
        }

        private void ToggleFolder(FolderRow f)
        {
            if (search.Text.Trim().Length > 0) return;
            if (!Store.Collapsed.Remove(f.Path)) Store.Collapsed.Add(f.Path);
            folder = f.Path;
            Store.SaveHosts(false);
            Fill();
        }

        private void NewFolder(string parent)
        {
            string name = Dialogs.Input(main, L.T("newFolder"), parent.Length == 0 ? L.T("folderName") : L.F("folderNameIn", parent.Replace("/", " / ")), "", "folder");
            if (name == null) return;
            name = Store.CleanFolder(name);
            if (name.Length == 0) return;
            string path = Store.Join(parent, name);
            if (Store.FindFolder(path) != null) { main.Notify(L.T("folderExists"), "warn"); return; }
            folder = Store.EnsureFolder(path);
            Store.Collapsed.Remove(parent);
            Store.SaveHosts();
        }

        private void RenameFolder(string path)
        {
            string name = Dialogs.Input(main, L.T("renameFolder"), L.T("folderName"), Store.LeafOf(path), "folder");
            if (name == null) return;
            name = Store.CleanFolder(name);
            if (name.Length > 0) MoveFolder(path, Store.Join(Store.ParentOf(path), name));
        }

        private void MoveFolder(string path, string target)
        {
            if (Relocate(path, target)) Store.SaveHosts();
        }

        private bool Relocate(string path, string target)
        {
            if (!Store.RenameFolder(path, target))
            {
                main.Notify(L.T(Store.Inside(target, path) ? "folderInside" : "folderExists"), "warn");
                return false;
            }
            Store.Collapsed.Remove(Store.ParentOf(target));
            folderRows.Clear();
            folder = target;
            return true;
        }

        private void DeleteFolder(string path)
        {
            bool used = Store.FoldersIn(path).Count > 0 || Store.Hosts.Exists(delegate(Host h) { return h.Group.Length > 0 && Store.Inside(h.Group, path); });
            if (used && !Dialogs.Ask(main, L.T("deleteFolder"), L.F("deleteFolderText", Store.LeafOf(path)), L.T("delete"), L.T("cancel"), "delete", true)) return;
            Store.DeleteFolder(path);
            folderRows.Clear();
            folder = null;
            Store.SaveHosts();
        }

        private static string PlaceOf(object target, int where)
        {
            FolderRow f = target as FolderRow;
            if (f != null) return where == 0 ? f.Path : Store.ParentOf(f.Path);
            return target == null ? "" : ((Host)target).Group;
        }

        private static string KeyOf(object row)
        {
            FolderRow f = row as FolderRow;
            return row == null ? null : Store.KeyOf(f != null ? (object)f.Path : row);
        }

        private int IndentOf(object row)
        {
            Host h = row as Host;
            int depth = h == null ? ((FolderRow)row).Depth : h.Group.Length == 0 ? 0 : h.Group.Split('/').Length;
            return D(12) + Math.Min(depth, 7) * D(14);
        }

        private bool CanDrop(object item, object target, int where)
        {
            if (item == target) return false;
            FolderRow f = item as FolderRow;
            return f == null || target == null || !Store.Inside(PlaceOf(target, where), f.Path);
        }

        internal void DropOn(object item, object target, int where)
        {
            if (!CanDrop(item, target, where)) return;
            string path = PlaceOf(target, where), beside = KeyOf(target);
            FolderRow f = item as FolderRow;
            Host h = item as Host;
            if (f != null)
            {
                string from = f.Path, to = Store.Join(path, Store.LeafOf(from));
                bool stays = string.Equals(Store.ParentOf(from), path, StringComparison.CurrentCultureIgnoreCase);
                if (where == 0 && stays) return;
                if (!stays && !Relocate(from, to)) return;
                if (where != 0) Store.Place(path, new List<string> { Store.KeyOf(to) }, beside, where > 0);
                Store.SaveHosts();
                return;
            }
            List<Host> many = Picks;
            if (many.Count > 1 && many.Contains(h)) many.Sort(delegate(Host a, Host b) { return list.Items.IndexOf(a).CompareTo(list.Items.IndexOf(b)); });
            else many = new List<Host> { h };
            bool changes = many.Exists(delegate(Host x) { return !string.Equals(x.Group, path, StringComparison.CurrentCultureIgnoreCase); });
            if (where == 0 && !changes) return;
            if (changes) foreach (Host x in many) x.Group = path;
            if (where != 0) Store.Place(path, many.ConvertAll<string>(Store.KeyOf), beside, where > 0);
            if (many.Count > 1 && changes) { MoveTo(many, path); return; }
            Store.Collapsed.Remove(path);
            if (many.Count == 1) folder = null;
            Store.SaveHosts();
            if (many.Count == 1) list.SelectItem(h);
        }

        private void FolderMenu(FolderRow f, Point pt)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            string path = f.Path;
            ThemedMenu.Item(m, L.T("addSwitchHere"), "add", delegate { folder = path; AddHost(); });
            ThemedMenu.Item(m, L.T("newSubfolder"), "folder", delegate { NewFolder(path); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("exportFolder"), "upload", delegate
            {
                Transfer.ExportSwitches(main, Store.Hosts.FindAll(delegate(Host h) { return h.Group.Length > 0 && Store.Inside(h.Group, path); }),
                    Store.Folders.FindAll(delegate(string x) { return Store.Inside(x, path); }), Store.ParentOf(path), Store.LeafOf(path));
            });
            ThemedMenu.Item(m, L.T("importHere"), "download", delegate { ImportSwitches(path); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("rename"), "edit", delegate { RenameFolder(path); });
            ThemedMenu.Item(m, L.T("delete"), "delete", delegate { DeleteFolder(path); }).Tag = "danger";
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(list, pt);
        }

        private void ImportSwitches(string into)
        {
            SwitchFile file = Transfer.OpenSwitches(main);
            if (file == null) return;
            bool used = into.Length > 0
                ? Store.FoldersIn(into).Count > 0 || Store.Hosts.Exists(delegate(Host h) { return h.Group.Length > 0 && Store.Inside(h.Group, into); })
                : Store.Hosts.Count > 0 || Store.Folders.Count > 0;
            bool replace = false;
            if (used)
            {
                using (ChoiceForm f = new ChoiceForm(L.F("importSwitchesTitle", file.Hosts.Count), into.Length > 0 ? L.F("importSwitchesInto", into.Replace("/", " / ")) : L.T("importSwitchesText"), into.Length > 0))
                {
                    if (f.ShowDialog(main) != DialogResult.OK || f.Choice == null) return;
                    replace = f.Choice == "replace";
                }
            }
            if (replace)
            {
                Store.KeepCopy("hosts.json");
                foreach (Host h in new List<Host>(Store.Hosts)) if (into.Length == 0 || (h.Group.Length > 0 && Store.Inside(h.Group, into))) Forget(h);
                foreach (string x in new List<string>(Store.Order.Keys)) if (into.Length == 0 || (x.Length > 0 && Store.Inside(x, into))) Store.Order.Remove(x);
                Store.Folders.RemoveAll(delegate(string x) { return into.Length == 0 || (Store.Inside(x, into) && !string.Equals(x, into, StringComparison.CurrentCultureIgnoreCase)); });
            }
            file.AddTo(into);
            folderRows.Clear();
            if (into.Length > 0) { Store.Collapsed.Remove(into); folder = into; }
            Store.SaveHosts();
            if (selected == null) selected = FirstHost();
            if (active == null || Sessions.For(active.Host.Id) == null) ShowOverview();
            Log.Info("Imported " + file.Hosts.Count + " switches");
            main.Notify(L.F("importedSwitches", file.Hosts.Count), "ok");
        }

        private void ListMenu(Control at, Point pt)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("addSwitch"), "add", delegate { folder = null; AddHost(); });
            ThemedMenu.Item(m, L.T("newFolder"), "folder", delegate { NewFolder(""); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("importSwitches"), "download", delegate { ImportSwitches(""); });
            ThemedMenu.Item(m, L.T("exportSwitches"), "upload", delegate { Transfer.ExportSwitches(main, Store.Hosts, Store.Folders, "", "Switchsmith-switches"); }).Enabled = Store.Hosts.Count > 0;
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(at, pt);
        }
    }
}
'@,
@'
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
'@,
@'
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
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class TemplatesPage : Pane, IPage
    {
        private readonly MainForm main;
        private readonly Pane side;
        private readonly TextField search;
        private readonly ItemList list;
        private readonly Btn addBtn;
        private readonly Pane area;
        private Template editing;
        private Template original;
        private bool dirty;
        private bool loading;
        private Card editor, varsCard, previewCard;
        private TextField name, description;
        private Btn exportBtn, listMenuBtn;
        private CodeBox body, preview;
        private Toggle reset;
        private Segmented method, portCount, scope;
        private int wantedMethod;
        private ScrollPanel varScroll;
        private readonly Dictionary<string, VarSpec> specs = new Dictionary<string, VarSpec>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Toggle> askToggles = new Dictionary<string, Toggle>(StringComparer.OrdinalIgnoreCase);
        private ColorPicker colors;
        private Dropdown iconPick;
        private Btn saveBtn, deployBtn, dupBtn, delBtn;
        private Label dirtyLabel, bodyHint, varsEmpty;
        private readonly Dictionary<string, TextField> varFields = new Dictionary<string, TextField>(StringComparer.OrdinalIgnoreCase);
        private readonly Timer varTimer;
        private EmptyState empty;

        public static readonly string[] IconChoices = { "settings_ethernet", "wifi", "call", "computer", "print", "videocam", "lan", "hub", "router", "dns", "security", "block", "power_off", "sensors", "devices", "storage" };

        public TemplatesPage(MainForm main)
        {
            this.main = main;
            Palette p = Theme.P;
            BackColor = p.Bg;
            side = new Pane();
            Controls.Add(side);
            search = new TextField("", L.T("searchTemplates"), "search", false, false);
            search.Changed += delegate { Fill(); };
            side.Controls.Add(search);
            listMenuBtn = new Btn(null, "more_vert", BtnKind.Ghost, null);
            listMenuBtn.Tip = L.T("importExport");
            listMenuBtn.Click += delegate { ListMenu(); };
            side.Controls.Add(listMenuBtn);
            list = new ItemList();
            list.HeightOf = delegate { return D(62); };
            list.PaintItem = PaintTemplate;
            list.EmptyTitle = L.T("noTemplatesTitle");
            list.EmptyText = L.T("noTemplatesText");
            list.SelectionChanged += delegate
            {
                Template t = list.SelectedItem as Template;
                if (t == null || (editing != null && t.Id == editing.Id)) return;
                if (!ConfirmLeave()) { list.SelectItem(FindInList(editing)); return; }
                Open(t);
            };
            list.ContextRequested += delegate(object o, Point pt) { TemplateMenu((Template)o, pt); };
            side.Controls.Add(list);
            addBtn = new Btn(L.T("newTemplate"), "add", BtnKind.Secondary, delegate { NewTemplate(); });
            side.Controls.Add(addBtn);
            area = new Pane();
            Controls.Add(area);
            varTimer = new Timer();
            varTimer.Interval = 300;
            varTimer.Tick += delegate { varTimer.Stop(); BuildVars(); ShowMethod(); UpdatePreview(); };
            Store.TemplatesChanged += OnTemplatesChanged;
            BuildEditor();
            Fill();
            if (Store.Templates.Count > 0) Open(SortedTemplates()[0]);
            else ShowEmpty();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Store.TemplatesChanged -= OnTemplatesChanged;
                varTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        private int D(float v) { return Ui.D(v); }

        public string SelectedId { get { return editing == null ? null : editing.Id; } }

        public void Select(string id)
        {
            Template t = Store.FindTemplate(id);
            if (t != null) Open(t);
        }

        public void Shown() { }

        public bool Dirty { get { return dirty; } }

        private void OnTemplatesChanged()
        {
            if (IsDisposed) return;
            Fill();
        }

        private object FindInList(Template t)
        {
            if (t == null) return null;
            foreach (object o in list.Items) if (((Template)o).Id == t.Id) return o;
            return null;
        }

        private List<Template> SortedTemplates()
        {
            List<Template> l = new List<Template>(Store.Templates);
            l.Sort(delegate(Template a, Template b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
            return l;
        }

        private void Fill()
        {
            string q = search.Text.Trim();
            List<object> items = new List<object>();
            foreach (Template t in SortedTemplates())
                if (q.Length == 0 || t.Name.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0 || t.Description.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0 || t.Body.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                    items.Add(t);
            list.EmptyTitle = q.Length > 0 ? L.T("noMatch") : L.T("noTemplatesTitle");
            list.EmptyText = q.Length > 0 ? null : L.T("noTemplatesText");
            list.SetItems(items, null);
            if (editing != null) list.SelectItem(FindInList(editing));
        }

        private void PaintTemplate(Graphics g, Rectangle r, object item, bool sel, bool hover)
        {
            Palette p = Theme.P;
            Template t = (Template)item;
            bool isEditing = editing != null && editing.Id == t.Id;
            ItemList.Row(g, r, sel, hover);
            Color accent = Theme.Accents[Math.Max(0, Math.Min(Theme.Accents.Length - 1, t.Color))];
            RectangleF ib = new RectangleF(r.X + D(16), r.Y + (r.Height - D(36)) / 2f, D(36), D(36));
            Ui.FillRound(g, ib, 10 * Ui.Sc, Theme.Mix(accent, p.Surface, p.Dark ? 0.7f : 0.82f));
            Icons.Draw(g, t.Icon, ib, accent, 20 * Ui.Sc, false);
            int tx = (int)ib.Right + D(12);
            string nm = isEditing && dirty ? (name.Text.Trim().Length > 0 ? name.Text.Trim() : t.Name) : t.Name;
            Ui.Text(g, nm, Fonts.Strong(14f * Ui.Sc), new Rectangle(tx, r.Y + D(10), r.Right - tx - D(t.ForSwitch ? 84 : 30), D(22)), p.Text, Ui.Left);
            if (t.ForSwitch) Ui.Text(g, L.T("scopeSwitch"), Fonts.Body(12f * Ui.Sc), new Rectangle(r.Right - D(80), r.Y + D(10), D(50), D(22)), p.Muted, Ui.Left);
            if (isEditing && dirty)
                using (SolidBrush br = new SolidBrush(p.Orange)) g.FillEllipse(br, r.Right - D(26), r.Y + D(17), D(8), D(8));
            int lines = t.Lines.Count;
            List<string> vars = Cisco.Variables(t.Body);
            string sub = t.Description.Length > 0 ? t.Description : L.F("linesCount", lines);
            Ui.Text(g, sub, Fonts.Body(12.5f * Ui.Sc), new Rectangle(tx, r.Y + D(32), r.Right - tx - D(14), D(20)), p.Muted, Ui.Left);
        }

        private void BuildEditor()
        {
            Palette p = Theme.P;
            editor = new Card();
            area.Controls.Add(editor);
            name = new TextField("", L.T("phTemplateName"), null, false, false);
            name.Box.Font = Fonts.Head(17f * Ui.Sc);
            name.Changed += delegate { Changed(); list.Invalidate(); };
            editor.Controls.Add(name);
            iconPick = new Dropdown();
            foreach (string ic in IconChoices) iconPick.Items.Add(new DropItem(L.IconName(ic), ic) { Icon = ic });
            iconPick.Changed += delegate { Changed(); };
            editor.Controls.Add(iconPick);
            colors = new ColorPicker();
            colors.Changed += delegate { Changed(); };
            editor.Controls.Add(colors);
            description = new TextField("", L.T("phTemplateDesc"), "description", false, false);
            description.Changed += delegate { Changed(); };
            editor.Controls.Add(description);
            Label cmd = Ui.Label(L.T("commandsTitle"), Fonts.Head(14.5f * Ui.Sc), p.Text);
            cmd.Name = "cmdTitle";
            editor.Controls.Add(cmd);
            scope = new Segmented(new[] { L.T("scopePorts"), L.T("scopeSwitch") }, 0);
            scope.Changed += delegate { Changed(); ShowScope(); UpdatePreview(); };
            Tips.Set(scope, L.T("scopeTip"));
            editor.Controls.Add(scope);
            bodyHint = Ui.Label(L.T("commandsHint"), Fonts.Body(12.5f * Ui.Sc), p.Muted);
            editor.Controls.Add(bodyHint);
            body = new CodeBox("", false);
            body.Changed += delegate { Changed(); varTimer.Stop(); varTimer.Start(); };
            editor.Controls.Add(body);
            reset = new Toggle(false);
            reset.Changed += delegate { Changed(); UpdatePreview(); };
            editor.Controls.Add(reset);
            Label rl = Ui.Label(L.T("resetFirst"), Fonts.Body(13.5f * Ui.Sc), p.Text);
            rl.Name = "resetLabel";
            editor.Controls.Add(rl);
            Tips.Set(rl, L.T("resetFirstTip"));
            method = new Segmented(new[] { L.T("methodBoth"), L.T("modeRange"), L.T("modeSingle") }, 0);
            method.Changed += delegate { wantedMethod = method.SelectedIndex; Changed(); UpdatePreview(); };
            Tips.Set(method, L.T("methodTip"));
            editor.Controls.Add(method);
            Label ml = Ui.Label(L.T("modeTitle"), Fonts.Body(13.5f * Ui.Sc), p.Text);
            ml.Name = "methodLabel";
            editor.Controls.Add(ml);
            portCount = new Segmented(new[] { L.T("portsSeveral"), L.T("portsOne") }, 0);
            portCount.Changed += delegate { Changed(); ShowMethod(); UpdatePreview(); };
            Tips.Set(portCount, L.T("portsAllowedTip"));
            editor.Controls.Add(portCount);
            Label pl = Ui.Label(L.T("portsAllowed"), Fonts.Body(13.5f * Ui.Sc), p.Text);
            pl.Name = "portsLabel";
            editor.Controls.Add(pl);
            dirtyLabel = Ui.Label(L.T("unsaved"), Fonts.Body(12.5f * Ui.Sc), p.Orange);
            dirtyLabel.Visible = false;
            editor.Controls.Add(dirtyLabel);
            saveBtn = new Btn(L.T("save"), "save", BtnKind.Primary, delegate { Save(); });
            deployBtn = new Btn(L.T("deploy"), "rocket_launch", BtnKind.Secondary, delegate
            {
                if (dirty && !Save()) return;
                main.Deploy.Prepare(null, null, editing.Id);
                main.SelectTab(1);
            });
            dupBtn = new Btn(null, "content_copy", BtnKind.Ghost, delegate { Duplicate(editing); });
            dupBtn.Tip = L.T("duplicate");
            delBtn = new Btn(null, "delete", BtnKind.Ghost, delegate { Delete(editing); });
            delBtn.Tip = L.T("delete");
            editor.Controls.Add(saveBtn);
            editor.Controls.Add(deployBtn);
            editor.Controls.Add(dupBtn);
            exportBtn = new Btn(null, "upload", BtnKind.Ghost, delegate
            {
                if (editing == null) return;
                if (dirty && !Save()) return;
                Template t = Store.FindTemplate(editing.Id);
                if (t != null) Transfer.ExportTemplates(main, new List<Template> { t }, t.Name);
            });
            exportBtn.Tip = L.T("exportThis");
            editor.Controls.Add(exportBtn);
            editor.Controls.Add(delBtn);

            varsCard = new Card();
            varsCard.Title = L.T("variablesTitle");
            varsCard.Icon = "data_object";
            area.Controls.Add(varsCard);
            varsEmpty = Ui.Label(L.T("variablesNone"), Fonts.Body(13f * Ui.Sc), p.Muted);
            varsCard.Controls.Add(varsEmpty);
            varScroll = new ScrollPanel();
            varScroll.BackColor = p.Surface;
            varsCard.Controls.Add(varScroll);

            previewCard = new Card();
            previewCard.Title = L.T("previewTitle");
            previewCard.Icon = "code";
            area.Controls.Add(previewCard);
            preview = new CodeBox("", true);
            previewCard.Controls.Add(preview);

            ctrlKeys = true;
        }

        private bool ctrlKeys;

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (ctrlKeys && keyData == (Keys.Control | Keys.S) && editing != null) { Save(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Lay();
        }

        private void Lay()
        {
            if (side == null) return;
            int sw = D(300), pad = D(18);
            side.Bounds = new Rectangle(0, 0, sw, Height);
            listMenuBtn.Location = new Point(sw - D(8) - listMenuBtn.Width, pad + (D(40) - listMenuBtn.Height) / 2);
            search.Bounds = new Rectangle(pad, pad, listMenuBtn.Left - pad - D(6), D(40));
            addBtn.Width = sw - pad - D(8);
            addBtn.Location = new Point(pad, Height - pad - addBtn.Height);
            list.Bounds = new Rectangle(pad - D(6), search.Bottom + D(12), sw - pad + D(4) - D(8), addBtn.Top - search.Bottom - D(24));
            area.Bounds = new Rectangle(sw, pad, Width - sw - pad, Height - 2 * pad);
            if (empty != null) { empty.Bounds = new Rectangle(0, 0, area.Width, area.Height); return; }
            int colW = Math.Max(D(270), Math.Min(D(380), area.Width / 3));
            int ew = area.Width - colW - D(16);
            editor.Bounds = new Rectangle(0, 0, ew, area.Height);
            int x = D(22), w = ew - D(44);
            int iconW = D(150);
            name.Bounds = new Rectangle(x, D(22), w, D(44));
            int ry = name.Bottom + D(12);
            description.Bounds = new Rectangle(x, ry, w, D(40));
            ry = description.Bottom + D(12);
            iconPick.Bounds = new Rectangle(x, ry, iconW, D(40));
            colors.Location = new Point(iconPick.Right + D(14), ry - D(4));
            Control ct = editor.Controls["cmdTitle"];
            scope.Location = new Point(x + w - scope.Width, iconPick.Bottom + D(12));
            ct.Location = new Point(x, scope.Top + (scope.Height - ct.Height) / 2);
            bodyHint.Location = new Point(x, scope.Bottom + D(4));
            bodyHint.MaximumSize = new Size(w, 0);
            int footer = D(70);
            int by = bodyHint.Bottom + D(12);
            int resetRow = scope.SelectedIndex == 1 ? D(12) : D(128);
            body.Bounds = new Rectangle(x, by, w, Math.Max(D(90), editor.Height - by - footer - resetRow));
            reset.Location = new Point(x, body.Bottom + D(12));
            Control rl = editor.Controls["resetLabel"];
            rl.Location = new Point(reset.Right + D(10), reset.Top + (reset.Height - rl.Height) / 2);
            int oy = reset.Bottom + D(10);
            Control ml = editor.Controls["methodLabel"], pl = editor.Controls["portsLabel"];
            portCount.Location = new Point(x + w - portCount.Width, oy);
            pl.Location = new Point(x, oy + (portCount.Height - pl.Height) / 2);
            oy = portCount.Bottom + D(6);
            method.Location = new Point(x + w - method.Width, oy);
            ml.Location = new Point(x, oy + (method.Height - ml.Height) / 2);
            int fy = editor.Height - D(20) - saveBtn.Height;
            saveBtn.Location = new Point(x + w - saveBtn.Width, fy);
            deployBtn.Location = new Point(saveBtn.Left - D(8) - deployBtn.Width, fy);
            dirtyLabel.Location = new Point(deployBtn.Left - D(14) - dirtyLabel.Width, fy + (saveBtn.Height - dirtyLabel.Height) / 2);
            delBtn.Location = new Point(x - D(6), fy);
            dupBtn.Location = new Point(delBtn.Right + D(4), fy);
            exportBtn.Location = new Point(dupBtn.Right + D(4), fy);

            int cx = ew + D(16);
            int varsH = Math.Max(D(150), Math.Min(D(64) + varFields.Count * D(72) + D(6), area.Height / 2));
            if (varFields.Count == 0) varsH = D(118);
            varsCard.Bounds = new Rectangle(cx, 0, colW, varsH);
            varsEmpty.Location = new Point(D(20), varsCard.HeaderHeight);
            varsEmpty.MaximumSize = new Size(colW - D(40), 0);
            varScroll.Visible = varFields.Count > 0;
            varScroll.Bounds = new Rectangle(D(20), varsCard.HeaderHeight, colW - D(26), varsH - varsCard.HeaderHeight - D(10));
            int vneed = varFields.Count * D(72);
            int vw = colW - D(40);
            int vy = 0;
            foreach (KeyValuePair<string, TextField> kv in varFields)
            {
                Control lab = varScroll.Content.Controls["l_" + kv.Key], askLabel = varScroll.Content.Controls["a_" + kv.Key];
                Toggle ask = askToggles[kv.Key];
                askLabel.Location = new Point(vw - askLabel.Width, vy);
                ask.Location = new Point(vw - ask.Width, vy + D(27));
                lab.Bounds = new Rectangle(0, vy, Math.Max(D(40), askLabel.Left - D(8)), D(20));
                Control tune = varScroll.Content.Controls["t_" + kv.Key];
                tune.Location = new Point(ask.Left - D(8) - tune.Width, vy + D(22) + (D(38) - tune.Height) / 2);
                kv.Value.Bounds = new Rectangle(0, vy + D(22), tune.Left - D(4), D(38));
                vy += D(72);
            }
            varScroll.SetContentHeight(vneed);
            varScroll.Content.Width = colW - D(26);
            previewCard.Bounds = new Rectangle(cx, varsCard.Bottom + D(16), colW, area.Height - varsCard.Bottom - D(16));
            preview.Bounds = new Rectangle(D(16), previewCard.HeaderHeight, colW - D(32), previewCard.Height - previewCard.HeaderHeight - D(16));
            FitPreview();
        }

        private void ShowEmpty()
        {
            editing = null;
            original = null;
            editor.Visible = varsCard.Visible = previewCard.Visible = false;
            if (empty == null)
            {
                empty = new EmptyState(L.T("noTemplatesTitle"), L.T("noTemplatesBig"), L.T("newTemplate"), "add", delegate { NewTemplate(); });
                area.Controls.Add(empty);
            }
            Lay();
        }

        private void Open(Template t)
        {
            if (empty != null) { area.Controls.Remove(empty); empty.Dispose(); empty = null; }
            editor.Visible = varsCard.Visible = previewCard.Visible = true;
            loading = true;
            original = t;
            editing = t.Clone();
            name.Text = editing.Name;
            description.Text = editing.Description;
            body.Text = editing.Body;
            reset.Checked = editing.ResetFirst;
            wantedMethod = editing.Method == "range" ? 1 : editing.Method == "single" ? 2 : 0;
            portCount.SelectedIndex = editing.OnePort ? 1 : 0;
            specs.Clear();
            foreach (KeyValuePair<string, VarSpec> kv in editing.Specs) specs[kv.Key] = kv.Value.Clone();
            scope.SelectedIndex = editing.ForSwitch ? 1 : 0;
            ShowScope();
            colors.Selected = editing.Color;
            iconPick.SelectValue(editing.Icon);
            if (iconPick.SelectedIndex < 0) iconPick.SelectedIndex = 0;
            loading = false;
            SetDirty(false);
            DropVars();
            BuildVars();
            ShowMethod();
            UpdatePreview();
            list.SelectItem(FindInList(editing));
            Lay();
        }

        private void Changed()
        {
            if (loading || editing == null) return;
            SetDirty(true);
            UpdatePreview();
        }

        private void SetDirty(bool d)
        {
            dirty = d;
            dirtyLabel.Visible = d;
            saveBtn.Enabled = d;
            list.Invalidate();
        }

        private void ShowScope()
        {
            bool whole = scope.SelectedIndex == 1;
            foreach (Control c in new Control[] { reset, method, portCount, editor.Controls["resetLabel"], editor.Controls["methodLabel"], editor.Controls["portsLabel"] })
                c.Visible = !whole;
            editor.Controls["cmdTitle"].Text = L.T(whole ? "switchCommandsTitle" : "commandsTitle");
            bodyHint.Text = L.T(whole ? "switchCommandsHint" : "commandsHint");
            Lay();
        }

        private void ShowMethod()
        {
            bool free = portCount.SelectedIndex == 0 && !Cisco.UsesPort(body.Text);
            method.Enabled = free;
            method.SelectedIndex = free ? wantedMethod : 2;
        }

        private void DropVars()
        {
            foreach (KeyValuePair<string, TextField> kv in varFields)
            {
                foreach (Control c in new Control[] { varScroll.Content.Controls["l_" + kv.Key], varScroll.Content.Controls["a_" + kv.Key], varScroll.Content.Controls["t_" + kv.Key], askToggles[kv.Key], kv.Value })
                {
                    varScroll.Content.Controls.Remove(c);
                    c.Dispose();
                }
            }
            varFields.Clear();
            askToggles.Clear();
        }

        private void BuildVars()
        {
            if (editing == null) return;
            List<string> vars = Cisco.Variables(body.Text);
            Dictionary<string, string> keep = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, TextField> kv in varFields) keep[kv.Key] = kv.Value.Text;
            HashSet<string> asked = new HashSet<string>(editing.Ask, StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, Toggle> kv in askToggles) if (kv.Value.Checked) asked.Add(kv.Key); else asked.Remove(kv.Key);
            bool same = vars.Count == varFields.Count;
            if (same) foreach (string v in vars) if (!varFields.ContainsKey(v)) same = false;
            if (!same)
            {
                DropVars();
                foreach (string v in vars)
                {
                    string def;
                    if (!keep.TryGetValue(v, out def) && !editing.Defaults.TryGetValue(v, out def)) def = "";
                    Label lab = Ui.Label(VarCaption(v), Fonts.Strong(12.5f * Ui.Sc), Theme.P.Text);
                    lab.Name = "l_" + v;
                    lab.AutoSize = false;
                    lab.AutoEllipsis = true;
                    varScroll.Content.Controls.Add(lab);
                    Label askLabel = Ui.Label(L.T("askLabel"), Fonts.Body(12.5f * Ui.Sc), Theme.P.Muted);
                    askLabel.Name = "a_" + v;
                    varScroll.Content.Controls.Add(askLabel);
                    Toggle ask = new Toggle(asked.Contains(v));
                    ask.Changed += delegate { Changed(); };
                    ask.Tip = L.T("askTip");
                    Tips.Set(askLabel, L.T("askTip"));
                    varScroll.Content.Controls.Add(ask);
                    string name = v;
                    Btn tune = new Btn(null, "tune", BtnKind.Ghost, delegate { EditVar(name); }).Small();
                    tune.Name = "t_" + v;
                    tune.Tip = L.T("varTypeTip");
                    varScroll.Content.Controls.Add(tune);
                    askToggles[v] = ask;
                    TextField f = new TextField(def, L.T("phDefault"), null, false, true);
                    f.Changed += delegate { Changed(); };
                    varScroll.Content.Controls.Add(f);
                    varFields[v] = f;
                }
            }
            varsEmpty.Visible = vars.Count == 0;
            if (Cisco.UsesPort(body.Text)) varsEmpty.Text = L.T("variablesPortOnly");
            else varsEmpty.Text = L.T("variablesNone");
            Lay();
        }

        private string VarCaption(string v)
        {
            VarSpec s;
            if (!specs.TryGetValue(v, out s) || s.Kind == "text") return L.Pretty(v);
            return L.Pretty(v) + "   " + L.T(s.Kind == "list" ? "kindList" : "kindNumber");
        }

        private void EditVar(string v)
        {
            VarSpec s;
            if (!specs.TryGetValue(v, out s)) s = new VarSpec();
            using (VarForm f = new VarForm(v, s))
            {
                if (f.ShowDialog(main) != DialogResult.OK) return;
                specs[v] = f.Spec;
            }
            TextField field = varFields[v];
            if (f2(v) && specs[v].Check(field.Text) != null) field.Text = specs[v].Names[0];
            varScroll.Content.Controls["l_" + v].Text = VarCaption(v);
            Changed();
        }

        private bool f2(string v) { return specs[v].Kind == "list"; }

        private Dictionary<string, string> Values()
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, TextField> kv in varFields) d[kv.Key] = kv.Value.Text;
            return d;
        }

        private void UpdatePreview()
        {
            if (editing == null || preview == null) return;
            Template t = Current();
            List<string> lines = new List<string>();
            if (t.ForSwitch)
            {
                foreach (string l in t.Lines) lines.Add(Cisco.Render(l, t.Resolve(Values()), ""));
                preview.Text = string.Join("\n", lines.ToArray());
                FitPreview();
                return;
            }
            string where = t.ForcedMode == "single" ? "Gi1/0/1" : "range Gi1/0/1-4";
            lines.Add("interface " + where);
            Dictionary<string, string> vals = t.Resolve(Values());
            foreach (string l in t.Lines) lines.Add(" " + Cisco.Render(l, vals, "Gi1/0/1"));
            lines.Add(" exit");
            if (t.ResetFirst) lines.Insert(0, "default interface " + where);
            preview.Text = string.Join("\n", lines.ToArray());
            FitPreview();
        }

        private void FitPreview()
        {
            if (preview == null || preview.Box.ClientSize.Width <= 0) return;
            int widest = 0;
            using (Font f = new Font(Fonts.Mono(13f * Ui.Sc).FontFamily, 13f * Ui.Sc, GraphicsUnit.Pixel))
                foreach (string l in preview.Text.Split('\n')) widest = Math.Max(widest, TextRenderer.MeasureText(l, f, Size.Empty, TextFormatFlags.NoPadding).Width);
            float size = 13f;
            int room = preview.Box.ClientSize.Width - D(8);
            if (widest > room) size = Math.Max(11f, 13f * room / widest);
            if (Math.Abs(preview.Box.Font.Size - size * Ui.Sc) > 0.05f) preview.Box.Font = Fonts.Mono(size * Ui.Sc);
        }

        private Template Current()
        {
            Template t = editing.Clone();
            t.Name = name.Text.Trim();
            t.Description = description.Text.Trim();
            t.Body = body.Text.Replace("\r\n", "\n").TrimEnd();
            t.ResetFirst = reset.Checked;
            t.Color = colors.Selected;
            t.Icon = iconPick.Value as string ?? "settings_ethernet";
            t.Method = wantedMethod == 1 ? "range" : wantedMethod == 2 ? "single" : "both";
            t.OnePort = portCount.SelectedIndex == 1;
            t.ForSwitch = scope.SelectedIndex == 1;
            t.Ask.Clear();
            foreach (KeyValuePair<string, Toggle> kv in askToggles) if (kv.Value.Checked) t.Ask.Add(kv.Key);
            t.Defaults.Clear();
            foreach (KeyValuePair<string, string> kv in Values()) if (kv.Value.Length > 0) t.Defaults[kv.Key] = kv.Value;
            t.Specs.Clear();
            foreach (string v in Cisco.Variables(t.Body))
            {
                VarSpec s;
                if (specs.TryGetValue(v, out s) && !s.Plain) t.Specs[v] = s.Clone();
            }
            return t;
        }

        private bool Save()
        {
            if (editing == null) return false;
            Template t = Current();
            if (t.Name.Length == 0) { name.Error = true; name.Invalidate(); name.Box.Focus(); main.Notify(L.T("nameNeeded"), "warn"); return false; }
            if (t.Lines.Count == 0) { main.Notify(L.T("commandsNeeded"), "warn"); body.Box.Focus(); return false; }
            foreach (Template other in Store.Templates)
                if (other.Id != t.Id && string.Equals(other.Name, t.Name, StringComparison.CurrentCultureIgnoreCase))
                {
                    name.Error = true; name.Invalidate();
                    main.Notify(L.T("nameTaken"), "warn");
                    return false;
                }
            if (t.ForSwitch)
            {
                if (Cisco.UsesPort(t.Body)) { main.Notify(L.T("portInSwitch"), "warn"); body.Box.Focus(); return false; }
                string lost = NeedsConfig(t);
                if (lost != null && Dialogs.Ask(main, L.T("needConfTitle"), L.F("needConfText", lost), L.T("addThem"), L.T("saveAnyway"), "terminal", false))
                {
                    body.Text = "configure terminal\n" + t.Body + "\nend";
                    t = Current();
                }
            }
            foreach (KeyValuePair<string, VarSpec> kv in t.Specs)
            {
                string def;
                string wrong = t.Defaults.TryGetValue(kv.Key, out def) ? kv.Value.Check(def) : null;
                if (wrong == null) continue;
                main.Notify(L.F("badDefault", L.Pretty(kv.Key), wrong), "warn");
                return false;
            }
            string bad = t.ForSwitch ? null : BadLine(t);
            if (bad != null && !Dialogs.Ask(main, L.T("checkCommands"), L.F("badLineText", bad), L.T("saveAnyway"), L.T("cancel"), "warning", false)) return false;
            t.Modified = DateTime.Now;
            Store.ReplaceTemplate(t);
            editing = t.Clone();
            original = t;
            SetDirty(false);
            Fill();
            main.Notify(L.F("templateSaved", t.Name), "ok");
            main.Deploy.TemplatesChanged();
            return true;
        }

        internal static string NeedsConfig(Template t)
        {
            string[] config = { "vlan", "interface", "hostname", "ip", "no", "ntp", "snmp-server", "logging", "banner", "line", "username", "spanning-tree", "aaa", "vtp", "name", "service", "lldp", "cdp" };
            foreach (string l in t.Lines)
            {
                string first = Cisco.Norm(l).Split(' ')[0];
                if (first.StartsWith("conf")) return null;
                if (Array.IndexOf(config, first) >= 0) return l;
            }
            return null;
        }

        private static string BadLine(Template t)
        {
            foreach (string l in t.Lines)
            {
                string n = Cisco.Norm(l);
                if (n.StartsWith("interface ") || n == "end" || n.StartsWith("conf") || n == "exit" || n.StartsWith("write") || n.StartsWith("copy ")) return l;
            }
            return null;
        }

        public bool ConfirmLeave()
        {
            if (!dirty || editing == null) return true;
            if (Dialogs.Ask(main, L.T("unsavedTitle"), L.F("unsavedText", name.Text.Trim().Length > 0 ? name.Text.Trim() : editing.Name), L.T("discard"), L.T("keepEditing"), "edit", true))
            {
                SetDirty(false);
                return true;
            }
            return false;
        }

        private void NewTemplate()
        {
            if (!ConfirmLeave()) return;
            Template t = new Template();
            t.Name = UniqueName(L.T("newTemplateName"));
            t.Body = "description {{description}}\nswitchport mode access\nswitchport access vlan {{vlan}}\nspanning-tree portfast\nno shutdown";
            t.Defaults["description"] = "";
            t.Defaults["vlan"] = "10";
            t.Color = Store.Templates.Count % Theme.Accents.Length;
            Store.ReplaceTemplate(t);
            Fill();
            Open(t);
            name.Box.Focus();
            name.Box.SelectAll();
        }

        private static string UniqueName(string baseName)
        {
            string n = baseName;
            int i = 2;
            while (Store.Templates.Exists(delegate(Template t) { return string.Equals(t.Name, n, StringComparison.CurrentCultureIgnoreCase); })) n = baseName + " " + i++;
            return n;
        }

        private void Duplicate(Template t)
        {
            if (t == null) return;
            if (!ConfirmLeave()) return;
            Template src = Store.FindTemplate(t.Id) ?? t;
            Template c = src.Clone();
            c.Id = Guid.NewGuid().ToString("N");
            c.Name = UniqueName(L.F("copyOf", src.Name));
            Store.ReplaceTemplate(c);
            Fill();
            Open(c);
            main.Deploy.TemplatesChanged();
        }

        private void Delete(Template t)
        {
            if (t == null) return;
            Template src = Store.FindTemplate(t.Id);
            if (src == null) return;
            if (!Dialogs.Ask(main, L.T("deleteTemplate"), L.F("deleteTemplateText", src.Name), L.T("delete"), L.T("cancel"), "delete", true)) return;
            Store.Templates.Remove(src);
            Store.SaveTemplates();
            SetDirty(false);
            Fill();
            List<Template> all = SortedTemplates();
            if (all.Count > 0) Open(all[0]); else ShowEmpty();
            main.Notify(L.F("templateDeleted", src.Name), "ok");
            main.Deploy.TemplatesChanged();
        }

        private void ListMenu()
        {
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("exportAll"), "upload", delegate
            {
                if (!ConfirmLeave()) return;
                Transfer.ExportTemplates(main, SortedTemplates(), "Switchsmith-templates");
            }).Enabled = Store.Templates.Count > 0;
            ThemedMenu.Item(m, L.T("importTemplates"), "download", delegate
            {
                if (!ConfirmLeave()) return;
                Template t = Transfer.ImportTemplates(main);
                Fill();
                if (t != null) Open(t);
            });
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(listMenuBtn, new Point(0, listMenuBtn.Height + D(4)));
        }

        private void TemplateMenu(Template t, Point pt)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("deploy"), "rocket_launch", delegate { main.Deploy.Prepare(null, null, t.Id); main.SelectTab(1); });
            ThemedMenu.Item(m, L.T("duplicate"), "content_copy", delegate { Duplicate(t); });
            ThemedMenu.Item(m, L.T("exportThis"), "upload", delegate { Transfer.ExportTemplates(main, new List<Template> { t }, t.Name); });
            m.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem del = ThemedMenu.Item(m, L.T("delete"), "delete", delegate { Delete(t); });
            del.Tag = "danger";
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(list, pt);
        }
    }

    internal sealed class ColorPicker : Painted
    {
        private int selected;
        private int hover = -1;
        public event EventHandler Changed;

        public ColorPicker()
        {
            Size = new Size(D(4 * 28), D(48));
            Cursor = Cursors.Hand;
        }

        public int Selected
        {
            get { return selected; }
            set { selected = value; Invalidate(); }
        }

        private const int PerRow = 4;

        private RectangleF Dot(int i)
        {
            int row = i / PerRow, col = i % PerRow;
            return new RectangleF(col * D(28) + D(5), row * D(24) + D(4), D(16), D(16));
        }

        private int Hit(Point p)
        {
            for (int i = 0; i < Theme.Accents.Length; i++) if (RectangleF.Inflate(Dot(i), D(5), D(1)).Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = Hit(e.Location);
            if (h != hover) { hover = h; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int h = Hit(e.Location);
            if (h < 0 || h == selected) return;
            selected = h;
            Invalidate();
            EventHandler c = Changed;
            if (c != null) c(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = Prepare(e);
            for (int i = 0; i < Theme.Accents.Length; i++)
            {
                RectangleF r = Dot(i);
                if (i == selected)
                {
                    using (Pen pen = new Pen(Theme.Accents[i], 2f * Sc)) g.DrawEllipse(pen, RectangleF.Inflate(r, 2.5f * Sc, 2.5f * Sc));
                }
                using (SolidBrush br = new SolidBrush(i == hover && i != selected ? Theme.Mix(Theme.Accents[i], Color.White, 0.2f) : Theme.Accents[i]))
                    g.FillEllipse(br, i == selected ? RectangleF.Inflate(r, -1.5f * Sc, -1.5f * Sc) : r);
            }
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class TerminalView : Control
    {
        private Session session;
        private readonly System.Windows.Forms.Timer tick;
        private readonly System.Windows.Forms.Timer resize;
        private long seenVersion = -1;
        private int cellW;
        private int cellH;
        private Font font, fontBold;
        private int back;
        private bool blink = true;
        private int blinkCount;
        private bool selecting, hasSel;
        private long selA, selB;
        private int selCA, selCB;
        private bool draggingBar;
        private int barStart, barOffset;
        public event Action FontChanged2;

        public TerminalView()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Cursor = Cursors.IBeam;
            TabStop = true;
            tick = new System.Windows.Forms.Timer();
            tick.Interval = 16;
            tick.Tick += OnTick;
            tick.Start();
            resize = new System.Windows.Forms.Timer();
            resize.Interval = 140;
            resize.Tick += delegate { resize.Stop(); ApplySize(); };
            SetFont();
        }

        public Session Session
        {
            get { return session; }
            set
            {
                session = value;
                back = 0;
                hasSel = false;
                seenVersion = -1;
                ScheduleResize();
                Invalidate();
            }
        }

        public void SetFont()
        {
            float px = Store.Settings.TermFontSize * Ui.Sc;
            font = Fonts.Mono(px);
            fontBold = Fonts.MonoBold(px);
            FreeFonts();
            hFont = font.ToHfont();
            hFontBold = fontBold.ToHfont();
            Size s = TextRenderer.MeasureText("MMMMMMMMMMMMMMMMMMMM", font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            cellW = Math.Max(1, (int)Math.Round(s.Width / 20f));
            cellH = Math.Max(1, font.Height + (int)Math.Round(Ui.Sc));
            ScheduleResize();
            Invalidate();
        }

        private IntPtr hFont, hFontBold;

        private void FreeFonts()
        {
            if (hFont != IntPtr.Zero) { Gdi.DeleteObject(hFont); hFont = IntPtr.Zero; }
            if (hFontBold != IntPtr.Zero) { Gdi.DeleteObject(hFontBold); hFontBold = IntPtr.Zero; }
        }

        private int PadX { get { return Ui.D(8); } }
        private int PadY { get { return Ui.D(6); } }

        public int ColsFit { get { return Math.Max(20, (Width - PadX * 2 - Ui.D(8)) / Math.Max(1, cellW)); } }
        public int RowsFit { get { return Math.Max(5, (Height - PadY * 2) / Math.Max(1, cellH)); } }

        private void ScheduleResize()
        {
            resize.Stop();
            resize.Start();
        }

        private void ApplySize()
        {
            if (session == null || Width < 50 || Height < 50) return;
            if (session.Term.Cols != ColsFit || session.Term.Rows != RowsFit) session.Resize(ColsFit, RowsFit);
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ScheduleResize();
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (session == null || !Visible) return;
            long v = session.Term.Version;
            if (v != seenVersion)
            {
                seenVersion = v;
                if (back > 0 && !selecting && !draggingBar) back = 0;
                Invalidate();
            }
            if (++blinkCount >= 33)
            {
                blinkCount = 0;
                blink = !blink;
                if (Focused) Invalidate();
            }
        }

        private Color Fg(byte c, bool bold)
        {
            TermPalette t = Theme.T;
            if (c == Vt.DefColor) return t.Fg;
            if (bold && c < 8) c = (byte)(c + 8);
            return t.Ansi[c % 16];
        }

        private Color Bg(byte c)
        {
            TermPalette t = Theme.T;
            if (c == Vt.DefColor) return t.Bg;
            return t.Ansi[c % 16];
        }

        private long TopAbs(Vt vt)
        {
            long end = vt.EndAbs;
            long top = end - vt.Rows - back;
            return Math.Max(vt.FirstAbs, top);
        }

        private static int Ref(Color c) { return c.R | (c.G << 8) | (c.B << 16); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            TermPalette tp = Theme.T;
            g.Clear(tp.Bg);
            if (session == null) return;
            Vt vt = session.Term;
            int rows, cols, cursorCol;
            long top, cursorAbs, total;
            bool cursorVisible;
            Cell[][] snap;
            lock (vt.Gate)
            {
                rows = vt.Rows;
                cols = vt.Cols;
                back = (int)Math.Max(0, Math.Min(back, vt.EndAbs - vt.Rows - vt.FirstAbs));
                top = TopAbs(vt);
                cursorAbs = vt.CursorAbs;
                cursorCol = vt.CursorCol;
                cursorVisible = vt.CursorVisible;
                total = vt.EndAbs - vt.FirstAbs;
                snap = new Cell[rows][];
                for (int r = 0; r < rows; r++)
                {
                    TermLine line = vt.LineAt(top + r);
                    if (line == null) continue;
                    int n = Math.Min(cols, line.Cells.Length);
                    Cell[] copy = new Cell[n];
                    Array.Copy(line.Cells, copy, n);
                    snap[r] = copy;
                }
            }
            long sa = selA, sb = selB;
            int sca = selCA, scb = selCB;
            if (sb < sa || (sb == sa && scb < sca)) { long t = sa; sa = sb; sb = t; int tc = sca; sca = scb; scb = tc; }
            bool showCursor = cursorVisible && session.State != SessionState.Closed && cursorAbs - top >= 0 && cursorAbs - top < rows;
            int cr = (int)(cursorAbs - top);
            bool solidCursor = showCursor && Focused && blink && !session.Locked;
            List<Rectangle> underlines = null;
            List<Color> underlineColors = null;
            int defBg = Ref(tp.Bg);
            IntPtr hdc = g.GetHdc();
            try
            {
                IntPtr oldFont = Gdi.SelectObject(hdc, hFont);
                Gdi.SetBkMode(hdc, 2);
                char[] buf = new char[Math.Max(cols, 1) + 1];
                int[] dx = new int[Math.Max(cols, 1) + 1];
                for (int i = 0; i < dx.Length; i++) dx[i] = cellW;
                IntPtr curFont = hFont;
                for (int r = 0; r < rows; r++)
                {
                    Cell[] line = snap[r];
                    if (line == null) continue;
                    long abs = top + r;
                    int y = PadY + r * cellH;
                    int n = line.Length;
                    int c = 0;
                    while (c < n)
                    {
                        Cell first = line[c];
                        bool selFirst = hasSel && InSel(abs, c, sa, sca, sb, scb);
                        bool curFirst = solidCursor && r == cr && c == cursorCol;
                        int start = c;
                        int len = 0;
                        bool blank = true;
                        while (c < n)
                        {
                            Cell x = line[c];
                            bool sel = hasSel && InSel(abs, c, sa, sca, sb, scb);
                            bool cur = solidCursor && r == cr && c == cursorCol;
                            if (c > start && (x.Fg != first.Fg || x.Bg != first.Bg || x.A != first.A || sel != selFirst || cur || curFirst)) break;
                            char ch = x.C == '\0' ? ' ' : x.C;
                            if (ch != ' ') blank = false;
                            buf[len++] = ch;
                            c++;
                            if (curFirst) break;
                        }
                        bool inv = (first.A & Vt.Inverse) != 0;
                        bool bold = (first.A & Vt.Bold) != 0;
                        Color fg = Fg(first.Fg, bold), bg = Bg(first.Bg);
                        if (inv) { Color t = fg; fg = bg; bg = t; }
                        if ((first.A & Vt.DimA) != 0) fg = Theme.Mix(fg, bg, 0.4f);
                        if (selFirst) bg = tp.Selection;
                        if (curFirst) { bg = tp.Cursor; fg = tp.Bg; }
                        int bgRef = Ref(bg);
                        if (blank && bgRef == defBg) continue;
                        IntPtr want = bold ? hFontBold : hFont;
                        if (want != curFont) { Gdi.SelectObject(hdc, want); curFont = want; }
                        Gdi.SetTextColor(hdc, Ref(fg));
                        Gdi.SetBkColor(hdc, bgRef);
                        RECT rc;
                        rc.Left = PadX + start * cellW;
                        rc.Top = y;
                        rc.Right = rc.Left + len * cellW;
                        rc.Bottom = y + cellH;
                        Gdi.ExtTextOutW(hdc, rc.Left, y + (cellH - font.Height) / 2, 2 | 4, ref rc, buf, (uint)len, dx);
                        if ((first.A & Vt.Underline) != 0)
                        {
                            if (underlines == null) { underlines = new List<Rectangle>(); underlineColors = new List<Color>(); }
                            underlines.Add(new Rectangle(rc.Left, rc.Bottom - 2, rc.Right - rc.Left, 1));
                            underlineColors.Add(fg);
                        }
                    }
                    if (hasSel && n < cols && abs >= sa && abs < sb)
                    {
                        Gdi.SetBkColor(hdc, Ref(tp.Selection));
                        RECT rc;
                        rc.Left = PadX + n * cellW; rc.Top = y; rc.Right = rc.Left + cellW; rc.Bottom = y + cellH;
                        Gdi.ExtTextOutW(hdc, rc.Left, y, 2, ref rc, buf, 0, dx);
                    }
                }
                if (solidCursor && (snap[cr] == null || cursorCol >= snap[cr].Length))
                {
                    Gdi.SetBkColor(hdc, Ref(tp.Cursor));
                    RECT rc;
                    rc.Left = PadX + Math.Min(cursorCol, cols - 1) * cellW; rc.Top = PadY + cr * cellH; rc.Right = rc.Left + cellW; rc.Bottom = rc.Top + cellH;
                    Gdi.ExtTextOutW(hdc, rc.Left, rc.Top, 2, ref rc, buf, 0, dx);
                }
                Gdi.SelectObject(hdc, oldFont);
            }
            finally { g.ReleaseHdc(hdc); }
            if (underlines != null)
                for (int i = 0; i < underlines.Count; i++)
                    using (SolidBrush br = new SolidBrush(underlineColors[i])) g.FillRectangle(br, underlines[i]);
            if (showCursor && !solidCursor && !Focused)
            {
                Rectangle cur = new Rectangle(PadX + Math.Min(cursorCol, cols - 1) * cellW, PadY + cr * cellH, cellW, cellH);
                using (Pen pen = new Pen(Theme.Mix(tp.Cursor, tp.Bg, 0.3f))) g.DrawRectangle(pen, cur.X, cur.Y, cur.Width - 1, cur.Height - 1);
            }
            if (total > rows)
            {
                lock (vt.Gate)
                {
                    Rectangle t = ThumbRect(vt);
                    Icons.Smooth(g);
                    Ui.FillRound(g, t, t.Width / 2f, Theme.Mix(tp.Fg, tp.Bg, draggingBar ? 0.55f : 0.78f));
                }
            }
        }

        private Rectangle ThumbRect(Vt vt)
        {
            long total = vt.EndAbs - vt.FirstAbs;
            int track = Height - Ui.D(12);
            int th = Math.Max(Ui.D(28), (int)((long)track * vt.Rows / Math.Max(1, total)));
            long maxBack = Math.Max(1, total - vt.Rows);
            int y = Ui.D(6) + (int)((track - th) * (maxBack - back) / maxBack);
            return new Rectangle(Width - Ui.D(8), y, Ui.D(5), th);
        }

        private static bool InSel(long abs, int col, long sa, int sca, long sb, int scb)
        {
            if (abs < sa || abs > sb) return false;
            if (abs == sa && col < sca) return false;
            if (abs == sb && col > scb) return false;
            return true;
        }

        private void CellAt(Point p, out long abs, out int col)
        {
            Vt vt = session.Term;
            long top = TopAbs(vt);
            int r = Math.Max(0, Math.Min(vt.Rows - 1, (p.Y - PadY) / Math.Max(1, cellH)));
            abs = top + r;
            col = Math.Max(0, Math.Min(vt.Cols - 1, (p.X - PadX) / Math.Max(1, cellW)));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (session == null) return;
            Vt vt = session.Term;
            if (e.Button == MouseButtons.Left && e.X >= Width - Ui.D(12) && vt.EndAbs - vt.FirstAbs > vt.Rows)
            {
                draggingBar = true;
                barStart = e.Y;
                barOffset = back;
                Capture = true;
                return;
            }
            if (e.Button == MouseButtons.Left)
            {
                long a; int c;
                CellAt(e.Location, out a, out c);
                if (e.Clicks == 2)
                {
                    SelectWord(a, c);
                    return;
                }
                if (e.Clicks >= 3)
                {
                    selA = selB = a; selCA = 0; selCB = vt.Cols - 1; hasSel = true;
                    Invalidate();
                    CopyIfWanted();
                    return;
                }
                selA = selB = a;
                selCA = selCB = c;
                selecting = true;
                hasSel = false;
                Capture = true;
                Invalidate();
            }
            else if (e.Button == MouseButtons.Right)
            {
                if (Store.Settings.RightClickPaste && (ModifierKeys & Keys.Control) == 0)
                {
                    if (hasSel && !Store.Settings.CopyOnSelect) { Copy(); return; }
                    Paste();
                }
                else ShowMenu(e.Location);
            }
            else if (e.Button == MouseButtons.Middle) Paste();
            base.OnMouseDown(e);
        }

        private void SelectWord(long a, int c)
        {
            string t = session.Term.LineText(a);
            if (c >= t.Length || t[c] == ' ') return;
            int s = c, en = c;
            while (s > 0 && t[s - 1] != ' ') s--;
            while (en < t.Length - 1 && t[en + 1] != ' ') en++;
            selA = selB = a; selCA = s; selCB = en; hasSel = true;
            Invalidate();
            CopyIfWanted();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (session == null) return;
            if (draggingBar)
            {
                Vt vt = session.Term;
                Rectangle t = ThumbRect(vt);
                long total = vt.EndAbs - vt.FirstAbs;
                int track = Height - Ui.D(12) - t.Height;
                if (track > 0) back = (int)Math.Max(0, Math.Min(total - vt.Rows, barOffset - (long)(e.Y - barStart) * (total - vt.Rows) / track));
                Invalidate();
                return;
            }
            Cursor = e.X >= Width - Ui.D(12) ? Cursors.Default : Cursors.IBeam;
            if (!selecting) return;
            if (e.Y < 0 && back < session.Term.EndAbs) back++;
            if (e.Y > Height && back > 0) back--;
            long a; int c;
            CellAt(e.Location, out a, out c);
            selB = a; selCB = c;
            hasSel = selA != selB || selCA != selCB;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (draggingBar) { draggingBar = false; Capture = false; Invalidate(); return; }
            if (selecting)
            {
                selecting = false;
                Capture = false;
                CopyIfWanted();
            }
            base.OnMouseUp(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (session == null) return;
            Vt vt = session.Term;
            int lines = e.Delta / 40;
            back = (int)Math.Max(0, Math.Min(vt.EndAbs - vt.Rows - vt.FirstAbs, back + lines));
            Invalidate();
        }

        private void CopyIfWanted()
        {
            if (hasSel && Store.Settings.CopyOnSelect) Copy();
        }

        public void Copy()
        {
            if (!hasSel || session == null) return;
            string t = session.Term.SelectionText(selA, selCA, selB, selCB);
            if (t.Length > 0)
            {
                try { Clipboard.SetText(t); } catch { }
            }
        }

        public void CopyAll()
        {
            if (session == null) return;
            string t = session.Term.Text(session.Term.FirstAbs, session.Term.EndAbs).TrimEnd();
            try { if (t.Length > 0) Clipboard.SetText(t.Replace("\n", "\r\n")); } catch { }
        }

        public void SelectAll()
        {
            if (session == null) return;
            Vt vt = session.Term;
            selA = vt.FirstAbs; selCA = 0; selB = vt.EndAbs - 1; selCB = vt.Cols - 1; hasSel = true;
            Invalidate();
        }

        public void Paste()
        {
            if (session == null || session.Locked) return;
            string t;
            try { t = Clipboard.ContainsText() ? Clipboard.GetText() : ""; } catch { return; }
            if (t.Length == 0) return;
            back = 0;
            hasSel = false;
            string norm = t.Replace("\r\n", "\n").Replace('\r', '\n');
            string[] lines = norm.Split('\n');
            Session s = session;
            if (lines.Length <= 1) { s.UserSend(norm); return; }
            Thread th = new Thread(delegate()
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    if (i == lines.Length - 1 && lines[i].Length == 0) break;
                    s.UserSend(lines[i] + (i < lines.Length - 1 ? "\r" : ""));
                    Thread.Sleep(Math.Max(25, Store.Settings.LineDelay));
                }
            });
            th.IsBackground = true;
            th.Start();
        }

        private void ShowMenu(Point p)
        {
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("copy"), "content_copy", delegate { Copy(); }).Enabled = hasSel;
            ThemedMenu.Item(m, L.T("paste"), "content_paste", delegate { Paste(); });
            ThemedMenu.Item(m, L.T("selectAll"), "select_all", delegate { SelectAll(); });
            ThemedMenu.Item(m, L.T("copyAll"), "file_copy", delegate { CopyAll(); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("clearScreen"), "clear_all", delegate { if (session != null) session.Term.Clear(); });
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(this, p);
        }

        protected override bool IsInputKey(Keys keyData) { return true; }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!Focused || session == null) return base.ProcessCmdKey(ref msg, keyData);
            Keys key = keyData & Keys.KeyCode;
            bool ctrl = (keyData & Keys.Control) != 0, shift = (keyData & Keys.Shift) != 0, alt = (keyData & Keys.Alt) != 0;
            if (ctrl && shift && key == Keys.C) { Copy(); return true; }
            if (ctrl && shift && key == Keys.V) { Paste(); return true; }
            if (ctrl && !shift && key == Keys.V) { Paste(); return true; }
            if (ctrl && !shift && key == Keys.C && hasSel) { Copy(); hasSel = false; Invalidate(); return true; }
            if (ctrl && shift && key == Keys.D6) { Send("\x1e"); return true; }
            if (ctrl && key == Keys.Oemplus) { Zoom(1); return true; }
            if (ctrl && key == Keys.OemMinus) { Zoom(-1); return true; }
            if (shift && key == Keys.PageUp) { back += session.Term.Rows - 1; Invalidate(); return true; }
            if (shift && key == Keys.PageDown) { back = Math.Max(0, back - session.Term.Rows + 1); Invalidate(); return true; }
            bool app = session.Term.AppCursorKeys;
            string seq = null;
            switch (key)
            {
                case Keys.Up: seq = app ? "\x1bOA" : "\x1b[A"; break;
                case Keys.Down: seq = app ? "\x1bOB" : "\x1b[B"; break;
                case Keys.Right: seq = app ? "\x1bOC" : "\x1b[C"; break;
                case Keys.Left: seq = app ? "\x1bOD" : "\x1b[D"; break;
                case Keys.Home: seq = "\x1b[H"; break;
                case Keys.End: seq = "\x1b[F"; break;
                case Keys.Delete: seq = "\x1b[3~"; break;
                case Keys.Insert: if (shift) { Paste(); return true; } seq = "\x1b[2~"; break;
                case Keys.PageUp: seq = "\x1b[5~"; break;
                case Keys.PageDown: seq = "\x1b[6~"; break;
                case Keys.Tab: seq = shift ? "\x1b[Z" : "\t"; break;
                case Keys.Enter: seq = "\r"; break;
                case Keys.Escape: seq = "\x1b"; break;
                case Keys.Back: seq = ctrl ? "\x17" : "\x7f"; break;
                case Keys.F1: seq = "\x1bOP"; break;
                case Keys.F2: seq = "\x1bOQ"; break;
                case Keys.F3: seq = "\x1bOR"; break;
                case Keys.F4: if (alt) return base.ProcessCmdKey(ref msg, keyData); seq = "\x1bOS"; break;
            }
            if (seq != null)
            {
                if (alt && seq.Length == 1) seq = "\x1b" + seq;
                Send(seq);
                return true;
            }
            if (ctrl && !alt && key >= Keys.A && key <= Keys.Z)
            {
                Send(((char)(key - Keys.A + 1)).ToString());
                return true;
            }
            if (ctrl && !alt && (key == Keys.OemOpenBrackets)) { Send("\x1b"); return true; }
            if (ctrl && !alt && (key == Keys.Space || key == Keys.D2)) { Send("\0"); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (session == null) return;
            char c = e.KeyChar;
            if (c >= ' ' && c != '\x7f')
            {
                Send(c.ToString());
                e.Handled = true;
            }
        }

        private void Send(string s)
        {
            if (session == null) return;
            if (session.Locked) { Native.MessageBeep(0); return; }
            back = 0;
            if (hasSel && !selecting) { hasSel = false; Invalidate(); }
            blink = true;
            blinkCount = 0;
            session.UserSend(s);
        }

        private void Zoom(int dir)
        {
            float next = Math.Max(10, Math.Min(24, Store.Settings.TermFontSize + dir));
            if (next == Store.Settings.TermFontSize) return;
            Store.Settings.TermFontSize = next;
            Store.SaveSettings();
            SetFont();
            Action h = FontChanged2;
            if (h != null) h();
        }

        protected override void OnGotFocus(EventArgs e) { blink = true; Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                tick.Dispose();
                resize.Dispose();
            }
            FreeFonts();
            base.Dispose(disposing);
        }
    }

    internal static class Gdi
    {
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] public static extern int SetTextColor(IntPtr hdc, int color);
        [DllImport("gdi32.dll")] public static extern int SetBkColor(IntPtr hdc, int color);
        [DllImport("gdi32.dll")] public static extern int SetBkMode(IntPtr hdc, int mode);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] public static extern bool ExtTextOutW(IntPtr hdc, int x, int y, uint options, ref RECT rect, char[] text, uint count, int[] dx);
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using Microsoft.Win32;

namespace Switchsmith
{
    internal sealed class Palette
    {
        public bool Dark;
        public Color Bg, Surface, Surface2, Border, Track, HoverFill, Text, Muted, Faint;
        public Color Orange, OrangeHover, OrangeSoft, OnOrange;
        public Color Teal, TealSoft, Success, SuccessSoft, Warning, WarningSoft, Danger, DangerSoft;
        public Color Shadow;
    }

    internal sealed class TermPalette
    {
        public Color Bg, Fg, Dim, Cursor, Selection, Bar;
        public Color[] Ansi = new Color[16];
    }

    internal static class Theme
    {
        public static Palette P = Make(false);
        public static TermPalette T = MakeTerm(true);
        public static event Action Changed;

        public static Color C(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }

        public static readonly Color Charcoal = C(0x20252B);
        public static readonly Color Orange = C(0xF28C28);
        public static readonly Color OffWhite = C(0xF5F3EF);
        public static readonly Color TealBase = C(0x527C82);

        public static readonly Color[] Accents =
        {
            C(0xF28C28), C(0x527C82), C(0x3E9B6A), C(0xE0A526), C(0xD64545), C(0x7A6FC7), C(0x3D8BD1), C(0x9AA0A6)
        };

        public static Palette Make(bool dark)
        {
            Palette p = new Palette();
            p.Dark = dark;
            p.Orange = Orange;
            p.OnOrange = Charcoal;
            if (!dark)
            {
                p.Bg = C(0xF5F3EF); p.Surface = C(0xFFFFFF); p.Surface2 = C(0xFAF9F7); p.Border = C(0xE5E7EB);
                p.Track = C(0xD3D6DB); p.HoverFill = C(0xEFECE7);
                p.Text = C(0x20252B); p.Muted = C(0x5E656D); p.Faint = C(0x9AA0A6);
                p.OrangeHover = C(0xE07B18); p.OrangeSoft = C(0xFDEEDD);
                p.Teal = C(0x527C82); p.TealSoft = C(0xE4EDEE);
                p.Success = C(0x3E9B6A); p.SuccessSoft = C(0xE2F2E9);
                p.Warning = C(0xC98E12); p.WarningSoft = C(0xFBF1D9);
                p.Danger = C(0xD64545); p.DangerSoft = C(0xFBE4E4);
                p.Shadow = Color.FromArgb(26, 32, 37, 43);
            }
            else
            {
                p.Bg = C(0x16191D); p.Surface = C(0x20252B); p.Surface2 = C(0x2A3038); p.Border = C(0x343B44);
                p.Track = C(0x434B55); p.HoverFill = C(0x2C323A);
                p.Text = C(0xF5F3EF); p.Muted = C(0xA3AAB1); p.Faint = C(0x6F767E);
                p.OrangeHover = C(0xF59D47); p.OrangeSoft = C(0x3A2D21);
                p.Teal = C(0x6A979D); p.TealSoft = C(0x243337);
                p.Success = C(0x52B582); p.SuccessSoft = C(0x1F3229);
                p.Warning = C(0xE0A526); p.WarningSoft = C(0x3A3120);
                p.Danger = C(0xE36A6A); p.DangerSoft = C(0x3D2426);
                p.Shadow = Color.FromArgb(90, 0, 0, 0);
            }
            return p;
        }

        public static TermPalette MakeTerm(bool dark)
        {
            TermPalette t = new TermPalette();
            if (dark)
            {
                t.Bg = C(0x14171B); t.Fg = C(0xE6E3DD); t.Dim = C(0x7D848C); t.Cursor = Orange;
                t.Selection = Color.FromArgb(255, 0x3E, 0x4A, 0x57); t.Bar = C(0x1B1F24);
                int[] a = { 0x1E2227, 0xE36A6A, 0x52B582, 0xE0A526, 0x5A9BD8, 0xB48EE0, 0x6A979D, 0xD8D5CF,
                            0x5E656D, 0xF08A8A, 0x7DCFA2, 0xF2C45A, 0x86B8EA, 0xCDB0F0, 0x93BFC4, 0xFFFFFF };
                for (int i = 0; i < 16; i++) t.Ansi[i] = C(a[i]);
            }
            else
            {
                t.Bg = C(0xFFFFFF); t.Fg = C(0x20252B); t.Dim = C(0x8A9098); t.Cursor = C(0xE07B18);
                t.Selection = C(0xFBDDBD); t.Bar = C(0xFAF9F7);
                int[] a = { 0x20252B, 0xC13B3B, 0x2E8257, 0xA57409, 0x2F6FB0, 0x7A4FB8, 0x456A70, 0x8A9098,
                            0x5E656D, 0xD64545, 0x3E9B6A, 0xC98E12, 0x3D8BD1, 0x9466D1, 0x527C82, 0x20252B };
                for (int i = 0; i < 16; i++) t.Ansi[i] = C(a[i]);
            }
            return t;
        }

        public static string Mode = "system";
        public static string TermMode = "dark";

        public static void Apply(string mode, string termMode)
        {
            Mode = mode;
            TermMode = termMode;
            bool dark = mode == "dark" || (mode == "system" && SystemIsDark());
            P = Make(dark);
            T = MakeTerm(termMode == "dark" || (termMode == "theme" && dark));
            Action h = Changed;
            if (h != null) h();
        }

        public static bool SystemIsDark()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    return v is int && (int)v == 0;
                }
            }
            catch { return false; }
        }

        public static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }
    }

    internal static class Fonts
    {
        private static readonly Dictionary<string, Font> cache = new Dictionary<string, Font>();
        private static readonly PrivateFontCollection pfc = new PrivateFontCollection();
        private static readonly Dictionary<string, FontFamily> families = new Dictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase);
        private static string head, body, strong, mono, monoBold, symbols, symbolsFill;
        private static bool loaded;

        public static void Load(string dir)
        {
            if (loaded) return;
            loaded = true;
            string[] files = { "Poppins-SemiBold.ttf", "Poppins-Medium.ttf", "Inter-Regular.ttf", "Inter-SemiBold.ttf",
                               "JetBrainsMono-Regular.ttf", "JetBrainsMono-Bold.ttf", "Symbols.ttf", "Symbols-Fill.ttf" };
            foreach (string f in files)
            {
                string path = Path.Combine(dir, f);
                if (!File.Exists(path)) continue;
                try
                {
                    Native.AddFontResourceEx(path, 0x10, IntPtr.Zero);
                    pfc.AddFontFile(path);
                }
                catch (Exception ex) { Log.Warn("Font " + f + ": " + ex.Message); }
            }
            foreach (FontFamily fam in pfc.Families) families[fam.Name] = fam;
            head = Pick("SD Poppins SemiBold", "Segoe UI Semibold");
            body = Pick("SD Inter", "Segoe UI");
            strong = Pick("SD Inter SemiBold", "Segoe UI Semibold");
            mono = Pick("SD JetBrains Mono", "Consolas");
            monoBold = Pick("SD JetBrains Mono Bold", "Consolas");
            symbols = Pick("SD Symbols", null);
            symbolsFill = Pick("SD Symbols Fill", symbols);
        }

        public static bool HasSymbols { get { return symbols != null; } }

        private static string Pick(string name, string fallback)
        {
            return families.ContainsKey(name) ? name : fallback;
        }

        public static Font Head(float px) { return Get(head ?? "Segoe UI Semibold", px); }
        public static Font Body(float px) { return Get(body ?? "Segoe UI", px); }
        public static Font Strong(float px) { return Get(strong ?? "Segoe UI Semibold", px); }
        public static Font Mono(float px) { return Get(mono ?? "Consolas", px); }
        public static Font MonoBold(float px) { return Get(monoBold ?? "Consolas", px); }
        public static Font Symbol(float px, bool fill) { return Get((fill ? symbolsFill : symbols) ?? "Segoe UI Symbol", px); }

        private static Font Get(string family, float px)
        {
            px = (float)Math.Round(px, 1);
            string key = family + "|" + px;
            Font f;
            lock (cache)
            {
                if (!cache.TryGetValue(key, out f))
                {
                    FontFamily fam;
                    if (families.TryGetValue(family, out fam)) f = new Font(fam, px, FontStyle.Regular, GraphicsUnit.Pixel);
                    else f = new Font(family, px, FontStyle.Regular, GraphicsUnit.Pixel);
                    cache[key] = f;
                }
            }
            return f;
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Switchsmith
{
    internal static class Transfer
    {
        public static void ExportTemplates(MainForm main, List<Template> templates, string fileName)
        {
            if (templates.Count == 0) return;
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = L.T("templateFiles") + " (*.json)|*.json";
                d.FileName = Store.SafeName(fileName) + ".json";
                if (d.ShowDialog(main) != DialogResult.OK) return;
                try
                {
                    JObj o = new JObj();
                    o["app"] = "Switchsmith";
                    o["kind"] = "templates";
                    o["version"] = Program.Version;
                    List<object> list = new List<object>();
                    foreach (Template t in templates) list.Add(t.ToJson());
                    o["templates"] = list;
                    File.WriteAllText(d.FileName, Json.Write(o), new UTF8Encoding(false));
                    Log.Info("Exported " + templates.Count + " templates to " + d.FileName);
                    main.Notify(templates.Count == 1 ? L.F("exportedOne", templates[0].Name) : L.F("exportedMany", templates.Count), "ok");
                }
                catch (Exception ex)
                {
                    Log.Error("Export: " + ex.Message);
                    Dialogs.Problem(main, L.T("oops"), ex.Message);
                }
            }
        }

        public static Template ImportTemplates(MainForm main)
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = L.T("templateFiles") + " (*.json)|*.json";
                d.Multiselect = true;
                if (d.ShowDialog(main) != DialogResult.OK) return null;
                Template last = null;
                int added = 0;
                try
                {
                    foreach (string file in d.FileNames)
                    {
                        JObj o = Json.ParseObj(File.ReadAllText(file, Encoding.UTF8));
                        if (o.Str("app") != "Switchsmith" && o.Str("app") != "SwitchDeck") throw new FormatException(L.F("notTemplateFile", Path.GetFileName(file)));
                        foreach (JObj j in o.Objs("templates"))
                        {
                            Template t = Template.FromJson(j);
                            if (t.Name.Trim().Length == 0) continue;
                            if (Store.FindTemplate(t.Id) != null) t.Id = Guid.NewGuid().ToString("N");
                            string baseName = t.Name;
                            int n = 2;
                            while (Store.Templates.Exists(delegate(Template x) { return string.Equals(x.Name, t.Name, StringComparison.CurrentCultureIgnoreCase); }))
                                t.Name = baseName + " " + n++;
                            Store.Templates.Add(t);
                            last = t;
                            added++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Log.Error("Import: " + ex.Message);
                    Dialogs.Problem(main, L.T("importFailed"), ex.Message);
                }
                if (added > 0)
                {
                    Store.SaveTemplates();
                    main.Deploy.TemplatesChanged();
                    Log.Info("Imported " + added + " templates");
                    main.Notify(L.F("importedTemplates", added), "ok");
                }
                return last;
            }
        }

        public static void ExportSwitches(MainForm main, List<Host> hosts, List<string> folders, string root, string fileName)
        {
            bool secrets = false;
            string filePassword = "";
            if (hosts.Exists(delegate(Host h) { return Secret.Reveal(h.Password).Length > 0 || Secret.Reveal(h.Enable).Length > 0; }))
            {
                using (ExportForm f = new ExportForm(hosts.Count))
                {
                    if (f.ShowDialog(main) != DialogResult.OK) return;
                    secrets = f.WithPasswords;
                    filePassword = f.FilePassword;
                }
            }
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = L.T("switchFiles") + " (*.json)|*.json";
                d.FileName = Store.SafeName(fileName) + ".json";
                if (d.ShowDialog(main) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(d.FileName, Json.Write(SwitchFile.Write(hosts, folders, root, secrets, filePassword)), new UTF8Encoding(false));
                    Log.Info("Exported " + hosts.Count + " connections" + (!secrets ? "" : filePassword.Length > 0 ? ", passwords encrypted" : ", passwords readable"));
                    main.Notify(L.F(secrets ? "exportedWithPasswords" : "exportedSwitches", hosts.Count), "ok");
                }
                catch (Exception ex)
                {
                    Log.Error("Export: " + ex.Message);
                    Dialogs.Problem(main, L.T("oops"), ex.Message);
                }
            }
        }

        public static SwitchFile OpenSwitches(MainForm main)
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = L.T("switchFiles") + " (*.json)|*.json";
                if (d.ShowDialog(main) != DialogResult.OK) return null;
                try
                {
                    SwitchFile f = SwitchFile.Read(Json.ParseObj(File.ReadAllText(d.FileName, Encoding.UTF8)));
                    if (f == null) throw new FormatException(L.F("notSwitchFile", Path.GetFileName(d.FileName)));
                    if (f.Sealed)
                        using (UnlockForm u = new UnlockForm(f))
                            if (u.ShowDialog(main) != DialogResult.OK) return null;
                    return f;
                }
                catch (Exception ex)
                {
                    Log.Error("Import: " + ex.Message);
                    Dialogs.Problem(main, L.T("importFailed"), ex.Message);
                    return null;
                }
            }
        }
    }

    internal sealed class SwitchFile
    {
        public readonly List<Host> Hosts = new List<Host>();
        public readonly List<string> Folders = new List<string>();

        private static string Relative(string path, string root)
        {
            if (root.Length == 0 || path.Length == 0) return path;
            return path.Length > root.Length ? path.Substring(root.Length + 1) : "";
        }

        private readonly List<Host> all = new List<Host>();
        private readonly List<JObj> order = new List<JObj>();
        private string sealedText = "";

        public bool Sealed { get { return sealedText.Length > 0; } }

        public static JObj Write(List<Host> hosts, List<string> folders, string root) { return Write(hosts, folders, root, false, ""); }

        public static JObj Write(List<Host> hosts, List<string> folders, string root, bool secrets, string filePassword)
        {
            JObj o = new JObj();
            o["app"] = "Switchsmith";
            o["kind"] = "switches";
            o["version"] = Program.Version;
            o["folders"] = folders.ConvertAll(delegate(string f) { return (object)Relative(f, root); });
            List<object> list = new List<object>();
            foreach (Host h in hosts)
            {
                JObj j = h.ToJson();
                foreach (string k in new[] { "id", "password", "enable", "lastConnected" }) j.Remove(k);
                j["group"] = Relative(h.Group, root);
                list.Add(j);
            }
            o["hosts"] = list;
            List<object> order = new List<object>();
            foreach (string f in Store.Order.Keys)
            {
                if (f != root && !folders.Contains(f)) continue;
                List<object> items = new List<object>();
                foreach (object item in Store.Level(f))
                {
                    int at = item is Host ? hosts.IndexOf((Host)item) : -1;
                    if (at >= 0) items.Add("#" + at);
                    else if (item is string && folders.Contains((string)item)) items.Add(Store.KeyOf(item));
                }
                if (items.Count < 2) continue;
                JObj j = new JObj();
                j["in"] = Relative(f, root);
                j["items"] = items;
                order.Add(j);
            }
            if (order.Count > 0) o["order"] = order;
            if (!secrets) return o;
            List<object> kept = new List<object>();
            for (int i = 0; i < hosts.Count; i++)
            {
                JObj j = filePassword.Length > 0 ? new JObj() : (JObj)list[i];
                j["password"] = Secret.Reveal(hosts[i].Password);
                j["enable"] = Secret.Reveal(hosts[i].Enable);
                kept.Add(j);
            }
            if (filePassword.Length > 0)
            {
                JObj s = new JObj();
                s["secrets"] = kept;
                o["sealed"] = Vault.Seal(Json.Write(s), filePassword);
            }
            return o;
        }

        public static SwitchFile Read(JObj o)
        {
            if (o.Str("app") != "Switchsmith" || o.Str("kind") != "switches") return null;
            SwitchFile f = new SwitchFile();
            foreach (JObj j in o.Objs("hosts"))
            {
                Host h = Host.FromJson(j);
                h.Id = Guid.NewGuid().ToString("N");
                h.Password = Secret.Protect(h.Password);
                h.Enable = Secret.Protect(h.Enable);
                f.all.Add(h);
                if (h.Name.Trim().Length > 0) f.Hosts.Add(h);
            }
            f.Folders.AddRange(o.Strs("folders"));
            f.order.AddRange(o.Objs("order"));
            f.sealedText = o.Str("sealed");
            return f;
        }

        public bool Unlock(string filePassword)
        {
            string text = Vault.Open(sealedText, filePassword);
            if (text == null) return false;
            int i = 0;
            foreach (JObj j in Json.ParseObj(text).Objs("secrets"))
            {
                if (i >= all.Count) break;
                all[i].Password = Secret.Protect(j.Str("password"));
                all[i].Enable = Secret.Protect(j.Str("enable"));
                i++;
            }
            sealedText = "";
            return true;
        }

        public void AddTo(string into)
        {
            foreach (string f in Folders) Store.EnsureFolder(Store.Join(into, f));
            foreach (Host h in Hosts)
            {
                h.Group = Store.EnsureFolder(h.Group.Length == 0 ? into : Store.Join(into, h.Group));
                string name = h.Name;
                int n = 2;
                while (Store.Hosts.Exists(delegate(Host x) { return x.Group == h.Group && string.Equals(x.Name, h.Name, StringComparison.CurrentCultureIgnoreCase); })) h.Name = name + " " + n++;
                Store.Hosts.Add(h);
            }
            foreach (JObj o in order)
            {
                string parent = Store.EnsureFolder(Store.Join(into, o.Str("in")).TrimEnd('/'));
                List<string> keys = new List<string>();
                foreach (string k in o.Strs("items"))
                {
                    int i;
                    if (!k.StartsWith("#")) keys.Add(k);
                    else if (int.TryParse(k.Substring(1), out i) && i >= 0 && i < all.Count) keys.Add(all[i].Id);
                }
                List<string> here = Store.Keys(parent);
                keys.RemoveAll(delegate(string k) { return !here.Exists(delegate(string x) { return string.Equals(x, k, StringComparison.CurrentCultureIgnoreCase); }); });
                Store.Place(parent, keys, null, true);
            }
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Ports;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Switchsmith
{
    internal interface ITransport : IDisposable
    {
        event Action<byte[], int> Data;
        event Action<string> Closed;
        void Start(int cols, int rows);
        void Write(byte[] data);
        void Resize(int cols, int rows);
        void SendBreak();
        bool IsOpen { get; }
        bool LocalEcho { get; }
    }

    internal sealed class ConPtyTransport : ITransport
    {
        private readonly string app, args;
        private IntPtr pc = IntPtr.Zero;
        private PROCESS_INFORMATION pi;
        private FileStream input, output;
        private Thread reader, waiter;
        private readonly ManualResetEvent drained = new ManualResetEvent(false);
        private volatile bool open;
        private int closedFlag;
        private readonly object writeGate = new object();
        public event Action<byte[], int> Data;
        public event Action<string> Closed;

        public ConPtyTransport(string app, string args)
        {
            this.app = app;
            this.args = args;
        }

        public bool IsOpen { get { return open; } }
        public bool LocalEcho { get { return false; } }

        public void Start(int cols, int rows)
        {
            SafeFileHandle inRead, inWrite, outRead, outWrite;
            if (!Native.CreatePipe(out inRead, out inWrite, IntPtr.Zero, 0)) throw new Win32Exception();
            if (!Native.CreatePipe(out outRead, out outWrite, IntPtr.Zero, 0)) throw new Win32Exception();
            int hr = Native.CreatePseudoConsole(new COORD((short)Math.Max(20, cols), (short)Math.Max(5, rows)), inRead, outWrite, 0, out pc);
            if (hr != 0) throw new Win32Exception(hr);
            inRead.Dispose();
            outWrite.Dispose();

            IntPtr size = IntPtr.Zero;
            Native.InitializeProcThreadAttributeList(IntPtr.Zero, 1, 0, ref size);
            IntPtr list = Marshal.AllocHGlobal(size);
            try
            {
                if (!Native.InitializeProcThreadAttributeList(list, 1, 0, ref size)) throw new Win32Exception();
                if (!Native.UpdateProcThreadAttribute(list, 0, Native.PROC_THREAD_ATTRIBUTE_PSEUDOCONSOLE, pc, (IntPtr)IntPtr.Size, IntPtr.Zero, IntPtr.Zero))
                    throw new Win32Exception();
                STARTUPINFOEX si = new STARTUPINFOEX();
                si.StartupInfo.cb = Marshal.SizeOf(typeof(STARTUPINFOEX));
                si.StartupInfo.dwFlags = 0x100;
                si.lpAttributeList = list;
                string cmd = "\"" + app + "\" " + args;
                if (!Native.CreateProcess(null, cmd, IntPtr.Zero, IntPtr.Zero, false, Native.EXTENDED_STARTUPINFO_PRESENT, IntPtr.Zero, Path.GetDirectoryName(app), ref si, out pi))
                    throw new Win32Exception();
                Native.DeleteProcThreadAttributeList(list);
            }
            finally { Marshal.FreeHGlobal(list); }

            input = new FileStream(inWrite, FileAccess.Write, 1);
            output = new FileStream(outRead, FileAccess.Read, 1);
            open = true;
            reader = new Thread(ReadLoop);
            reader.IsBackground = true;
            reader.Name = "pty-read";
            waiter = new Thread(WaitLoop);
            waiter.IsBackground = true;
            waiter.Name = "pty-wait";
            waiter.Start();
            reader.Start();
        }

        private void ReadLoop()
        {
            byte[] buf = new byte[16384];
            try
            {
                while (true)
                {
                    int n = output.Read(buf, 0, buf.Length);
                    if (n <= 0) break;
                    Action<byte[], int> d = Data;
                    if (d != null) d(buf, n);
                }
            }
            catch (Exception ex) { if (open) Log.Info("pty read ended: " + ex.Message); }
            drained.Set();
            waiter.Join(2500);
            Finish(null);
        }

        private void WaitLoop()
        {
            try
            {
                Native.WaitForSingleObject(pi.hProcess, 0xFFFFFFFF);
                uint code;
                Native.GetExitCodeProcess(pi.hProcess, out code);
                Thread.Sleep(150);
                ClosePc();
                drained.WaitOne(1500);
                Finish(code == 0 ? null : "exit " + code);
            }
            catch { }
        }

        private void ClosePc()
        {
            IntPtr h = Interlocked.Exchange(ref pc, IntPtr.Zero);
            if (h != IntPtr.Zero)
            {
                Thread t = new Thread(delegate() { try { Native.ClosePseudoConsole(h); } catch { } });
                t.IsBackground = true;
                t.Start();
                t.Join(3000);
            }
        }

        private void Finish(string reason)
        {
            if (Interlocked.Exchange(ref closedFlag, 1) != 0) return;
            open = false;
            Action<string> c = Closed;
            if (c != null) c(reason);
        }

        public void Write(byte[] data)
        {
            if (!open) return;
            try
            {
                lock (writeGate)
                {
                    input.Write(data, 0, data.Length);
                    input.Flush();
                }
            }
            catch (Exception ex) { Log.Warn("pty write: " + ex.Message); }
        }

        public void Resize(int cols, int rows)
        {
            IntPtr h = pc;
            if (h != IntPtr.Zero) Native.ResizePseudoConsole(h, new COORD((short)Math.Max(20, cols), (short)Math.Max(5, rows)));
        }

        public void SendBreak() { }

        public void Dispose()
        {
            open = false;
            try { if (pi.hProcess != IntPtr.Zero) Native.TerminateProcess(pi.hProcess, 1); } catch { }
            ClosePc();
            try { if (input != null) input.Dispose(); } catch { }
            try { if (output != null) output.Dispose(); } catch { }
            try
            {
                if (pi.hProcess != IntPtr.Zero) Native.CloseHandle(pi.hProcess);
                if (pi.hThread != IntPtr.Zero) Native.CloseHandle(pi.hThread);
            }
            catch { }
            pi = new PROCESS_INFORMATION();
            Finish(null);
        }
    }

    internal static class Ssh
    {
        private static HashSet<string> kex, ciphers, keys, macs;

        public static string Exe
        {
            get
            {
                string p = Path.Combine(Environment.SystemDirectory, @"OpenSSH\ssh.exe");
                if (File.Exists(p)) return p;
                string sysnative = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Sysnative\OpenSSH\ssh.exe");
                return File.Exists(sysnative) ? sysnative : null;
            }
        }

        public static string KeyGen
        {
            get
            {
                string p = Path.Combine(Environment.SystemDirectory, @"OpenSSH\ssh-keygen.exe");
                return File.Exists(p) ? p : null;
            }
        }

        public static string KnownHosts { get { return Path.Combine(Program.DataDir, "known_hosts"); } }

        private static HashSet<string> Query(string what)
        {
            HashSet<string> r = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Exe, "-Q " + what);
                psi.UseShellExecute = false;
                psi.RedirectStandardOutput = true;
                psi.CreateNoWindow = true;
                using (Process p = Process.Start(psi))
                {
                    string all = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(3000);
                    foreach (string l in all.Split('\n')) if (l.Trim().Length > 0) r.Add(l.Trim());
                }
            }
            catch (Exception ex) { Log.Warn("ssh -Q " + what + ": " + ex.Message); }
            return r;
        }

        private static string Plus(HashSet<string> have, params string[] wanted)
        {
            List<string> ok = new List<string>();
            foreach (string w in wanted) if (have.Contains(w)) ok.Add(w);
            return ok.Count == 0 ? null : "+" + string.Join(",", ok.ToArray());
        }

        private static void Load()
        {
            if (kex != null) return;
            ciphers = Query("cipher"); keys = Query("HostKeyAlgorithms"); macs = Query("mac"); kex = Query("kex");
        }

        public static List<string> Choices(string what)
        {
            Load();
            List<string> l = new List<string>(what == "kex" ? kex : what == "cipher" ? ciphers : what == "mac" ? macs : keys);
            l.RemoveAll(delegate(string s) { return s.Contains("-cert-") || s.StartsWith("sk-") || s.Contains("webauthn") || s == "ssh-dss" || s.Contains("md5"); });
            return l;
        }

        private static string Pick(string chosen, string what, string automatic)
        {
            return chosen.Length > 0 && Choices(what).Contains(chosen) ? chosen : automatic;
        }

        public static string Arguments(Host h)
        {
            StringBuilder sb = new StringBuilder();
            Directory.CreateDirectory(Program.DataDir);
            sb.Append("-o \"UserKnownHostsFile=" + KnownHosts + "\" ");
            sb.Append("-o StrictHostKeyChecking=ask -o ConnectTimeout=" + h.Timeout + " -o ServerAliveInterval=" + h.KeepAlive + " -o ServerAliveCountMax=3 ");
            sb.Append("-o NumberOfPasswordPrompts=3 -o PreferredAuthentications=" + (h.KeyFile.Length > 0 ? "publickey,keyboard-interactive,password " : "keyboard-interactive,password,publickey "));
            string keyFile = h.KeyFile.Replace("\"", "").Trim().TrimEnd('\\');
            if (keyFile.Length > 0) sb.Append("-i \"" + keyFile + "\" -o IdentitiesOnly=yes ");
            if (h.Compression) sb.Append("-C ");
            sb.Append("-o HashKnownHosts=no -o LogLevel=INFO ");
            if (h.Kind == "ssh")
            {
                Load();
                string k = Plus(kex, "diffie-hellman-group14-sha1", "diffie-hellman-group-exchange-sha1", "diffie-hellman-group1-sha1");
                string c = Plus(ciphers, "aes128-cbc", "aes256-cbc", "3des-cbc");
                string hk = Plus(keys, "ssh-rsa");
                string m = Plus(macs, "hmac-sha1", "hmac-sha1-96");
                string user = hk;
                k = Pick(h.Kex, "kex", k);
                c = Pick(h.Cipher, "cipher", c);
                m = Pick(h.Mac, "mac", m);
                hk = Pick(h.HostKey, "key", hk);
                if (k != null) sb.Append("-o KexAlgorithms=" + k + " ");
                if (c != null) sb.Append("-o Ciphers=" + c + " ");
                if (hk != null) sb.Append("-o HostKeyAlgorithms=" + hk + " ");
                if (user != null) sb.Append("-o PubkeyAcceptedAlgorithms=" + user + " ");
                if (m != null) sb.Append("-o MACs=" + m + " ");
            }
            if (h.Port > 0 && h.Port != 22) sb.Append("-p " + h.Port + " ");
            if (h.Username.Length > 0) sb.Append("-l \"" + h.Username.Replace("\"", "") + "\" ");
            sb.Append("-- " + System.Text.RegularExpressions.Regex.Replace(h.Address, "[\\s\"]", ""));
            return sb.ToString();
        }

        public static void ForgetKey(string address)
        {
            try
            {
                if (KeyGen == null || !File.Exists(KnownHosts)) return;
                ProcessStartInfo psi = new ProcessStartInfo(KeyGen, "-R \"" + address + "\" -f \"" + KnownHosts + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi)) p.WaitForExit(5000);
                Log.Info("Removed saved key for " + address);
            }
            catch (Exception ex) { Log.Warn("ssh-keygen -R: " + ex.Message); }
        }
    }

    internal sealed class SerialTransport : ITransport
    {
        private readonly Host host;
        private SerialPort port;
        private volatile bool open;
        private int closedFlag;
        public event Action<byte[], int> Data;
        public event Action<string> Closed;

        public SerialTransport(Host host) { this.host = host; }

        public bool IsOpen { get { return open; } }
        public bool LocalEcho { get { return false; } }

        public void Start(int cols, int rows)
        {
            port = new SerialPort(host.ComPort, host.Baud,
                host.Parity == "even" ? Parity.Even : host.Parity == "odd" ? Parity.Odd : Parity.None,
                host.DataBits, host.StopBits == "2" ? StopBits.Two : StopBits.One);
            port.Handshake = host.Flow == "xon" ? Handshake.XOnXOff : host.Flow == "rts" ? Handshake.RequestToSend : Handshake.None;
            port.DtrEnable = true;
            if (host.Flow != "rts") port.RtsEnable = true;
            port.ReadTimeout = 500;
            port.WriteTimeout = 2000;
            port.Encoding = Encoding.GetEncoding(28591);
            port.Open();
            open = true;
            Thread t = new Thread(ReadLoop);
            t.IsBackground = true;
            t.Name = "serial-read";
            t.Start();
        }

        private void ReadLoop()
        {
            byte[] buf = new byte[4096];
            string reason = null;
            while (open)
            {
                try
                {
                    int n = port.BaseStream.Read(buf, 0, buf.Length);
                    if (n > 0)
                    {
                        Action<byte[], int> d = Data;
                        if (d != null) d(buf, n);
                    }
                }
                catch (TimeoutException) { }
                catch (IOException ex) { if (open) reason = ex.Message; break; }
                catch (InvalidOperationException ex) { if (open) reason = ex.Message; break; }
                catch (UnauthorizedAccessException ex) { if (open) reason = ex.Message; break; }
            }
            Finish(reason);
        }

        private void Finish(string reason)
        {
            if (Interlocked.Exchange(ref closedFlag, 1) != 0) return;
            open = false;
            Action<string> c = Closed;
            if (c != null) c(reason);
        }

        public void Write(byte[] data)
        {
            if (!open) return;
            try { port.Write(data, 0, data.Length); }
            catch (Exception ex) { Log.Warn("serial write: " + ex.Message); }
        }

        public void Resize(int cols, int rows) { }

        public void SendBreak()
        {
            if (!open) return;
            try
            {
                port.BreakState = true;
                Thread.Sleep(400);
                port.BreakState = false;
            }
            catch (Exception ex) { Log.Warn("serial break: " + ex.Message); }
        }

        public void Dispose()
        {
            open = false;
            try { if (port != null) { port.Close(); port.Dispose(); } } catch { }
            Finish(null);
        }
    }

    internal sealed class DemoTransport : ITransport
    {
        private readonly DemoSwitch device;
        private readonly Queue<byte[]> inbox = new Queue<byte[]>();
        private readonly AutoResetEvent signal = new AutoResetEvent(false);
        private volatile bool open;
        private int closedFlag;
        public event Action<byte[], int> Data;
        public event Action<string> Closed;

        public DemoTransport(DemoSwitch device)
        {
            this.device = device;
        }

        public bool IsOpen { get { return open; } }
        public bool LocalEcho { get { return false; } }

        public void Start(int cols, int rows)
        {
            open = true;
            device.Output = Emit;
            device.Quit = delegate { Finish(null); };
            Thread t = new Thread(Loop);
            t.IsBackground = true;
            t.Name = "demo-switch";
            t.Start();
        }

        private void Emit(string s)
        {
            if (!open) return;
            byte[] b = Encoding.UTF8.GetBytes(s);
            Action<byte[], int> d = Data;
            if (d != null) d(b, b.Length);
        }

        private void Loop()
        {
            try
            {
                Thread.Sleep(350);
                device.Boot();
                while (open)
                {
                    signal.WaitOne(200);
                    while (open)
                    {
                        byte[] b;
                        lock (inbox)
                        {
                            if (inbox.Count == 0) break;
                            b = inbox.Dequeue();
                        }
                        foreach (byte x in b) { if (!open) break; device.Key((char)x); }
                    }
                }
            }
            catch (Exception ex) { Log.Error("Demo switch: " + ex); Finish(ex.Message); }
        }

        private void Finish(string reason)
        {
            if (Interlocked.Exchange(ref closedFlag, 1) != 0) return;
            open = false;
            Action<string> c = Closed;
            if (c != null) c(reason);
        }

        public void Write(byte[] data)
        {
            if (!open) return;
            lock (inbox) inbox.Enqueue((byte[])data.Clone());
            signal.Set();
        }

        public void Resize(int cols, int rows) { }
        public void SendBreak() { }

        public void Dispose()
        {
            open = false;
            signal.Set();
            Finish(null);
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Switchsmith
{
    internal sealed class VisualView : Pane
    {
        private readonly SwitchesPage page;
        private readonly Session session;
        private readonly Card board, panel;
        private readonly Faceplate plate;
        private readonly ScrollPanel scroll;
        private readonly Btn refreshBtn, backupBtn, importBtn;
        private readonly Btn deployBtn, onBtn, offBtn, restartBtn, descPen, modePen, vlanPen;
        private readonly Label title, hint, legend, waitText;
        private readonly Label[] names, values;
        private readonly CodeBox config;
        private string configText;
        private readonly Spinner spin;
        private EmptyState problem;
        private string shown = "";
        private string error;
        private bool loading;

        public VisualView(SwitchesPage page, Session session)
        {
            this.page = page;
            this.session = session;
            Palette p = Theme.P;
            BackColor = p.Bg;
            board = new Card();
            board.Title = L.T("portsTitle");
            board.Subtitle = "";
            board.Icon = "settings_ethernet";
            Controls.Add(board);
            refreshBtn = new Btn(null, "refresh", BtnKind.Ghost, delegate { Reload(); }).Small();
            refreshBtn.Tip = L.T("refreshStatus");
            backupBtn = new Btn(L.T("backupShort"), "backup", BtnKind.Secondary, delegate { page.Backup(session.Host); }).Small();
            backupBtn.Tip = L.T("backupTip");
            importBtn = new Btn(L.T("importData"), "download", BtnKind.Secondary, delegate { page.ImportConfig(session.Host); }).Small();
            importBtn.Tip = L.T("importTip");
            board.Controls.Add(refreshBtn);
            board.Controls.Add(backupBtn);
            board.Controls.Add(importBtn);
            plate = new Faceplate();
            plate.ShowStatus = true;
            plate.PickOne = true;
            plate.SelectionChanged += delegate { ShowSelection(); };
            plate.PortMenu += delegate(Point pt) { ActionMenu(plate, pt); };
            scroll = new ScrollPanel();
            scroll.BackColor = p.Surface;
            scroll.Content.Controls.Add(plate);
            board.Controls.Add(scroll);
            legend = Ui.Label(L.T("plateLegend"), Fonts.Body(12.5f * Ui.Sc), p.Muted);
            legend.AutoSize = false;
            legend.AutoEllipsis = true;
            board.Controls.Add(legend);
            spin = new Spinner(Ui.D(26));
            board.Controls.Add(spin);
            waitText = Ui.Label("", Fonts.Body(14f * Ui.Sc), p.Muted);
            board.Controls.Add(waitText);

            panel = new Card();
            Controls.Add(panel);
            title = Ui.Label("", Fonts.Head(15.5f * Ui.Sc), p.Text);
            hint = Ui.Label(L.T("platePick"), Fonts.Body(13f * Ui.Sc), p.Muted);
            string[] keys = { "portDesc", "fieldMode", "fieldVlan", "fieldStatus" };
            names = new Label[4];
            values = new Label[4];
            for (int n = 0; n < 4; n++)
            {
                names[n] = Ui.Label(L.T(keys[n]), Fonts.Body(13f * Ui.Sc), p.Muted);
                values[n] = Ui.Label("", Fonts.Strong(13f * Ui.Sc), p.Text);
            }
            foreach (Label l in new[] { title, hint, names[0], names[1], names[2], names[3], values[0], values[1], values[2], values[3] })
            {
                l.AutoSize = false;
                l.AutoEllipsis = true;
                l.TextAlign = ContentAlignment.MiddleLeft;
                panel.Controls.Add(l);
            }
            config = new CodeBox("", true);
            config.Box.WordWrap = true;
            panel.Controls.Add(config);
            deployBtn = new Btn(L.T("deploy"), "rocket_launch", BtnKind.Primary, delegate { page.DeployOn(session, plate.SelectedSorted()); }).Small();
            restartBtn = new Btn(L.T("portRestart"), "restart_alt", BtnKind.Ghost, delegate { Act("restart"); }).Small();
            onBtn = new Btn(L.T("portOn"), "power", BtnKind.Secondary, delegate { Act("on"); }).Small();
            offBtn = new Btn(L.T("portOff"), "power_off", BtnKind.Secondary, delegate { Act("off"); }).Small();
            descPen = Pen("portDescMenu", delegate { Act("desc"); });
            modePen = Pen("modeMenu", delegate { ModeMenu(); });
            vlanPen = Pen("vlanMenu", delegate { Act("vlan"); });
            foreach (Btn b in Actions()) panel.Controls.Add(b);
            Sync();
            ShowSelection();
        }

        private static Btn Pen(string tip, EventHandler click)
        {
            Btn b = new Btn(null, "edit", BtnKind.Ghost, click).Small();
            b.Size = new Size(Ui.D(28), Ui.D(26));
            b.Tip = L.T(tip);
            return b;
        }

        private Btn[] Actions() { return new[] { deployBtn, restartBtn, onBtn, offBtn, descPen, modePen, vlanPen }; }

        public List<string> Chosen { get { return scroll.Visible ? plate.SelectedSorted() : new List<string>(); } }

        private void ModeMenu()
        {
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("modeAccess"), "settings_ethernet", delegate { Act("access"); });
            ThemedMenu.Item(m, L.T("modeTrunk"), "lan", delegate { Act("trunk"); });
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(modePen, new Point(0, modePen.Height + Ui.D(2)));
        }

        private bool Fresh
        {
            get
            {
                DateTime t;
                return Sessions.StatusTime.TryGetValue(session.Host.Id, out t) && t >= session.Started;
            }
        }

        public void Sync()
        {
            if (IsDisposed) return;
            bool ready = session.State == SessionState.Connected;
            if (ready && (!Fresh || Sessions.Stale.Contains(session.Host.Id)) && !loading && error == null && !session.Busy && Visible && session.Visual && !session.NoVisual && !session.NeedsInput) Reload();
            string state = session.State == SessionState.Closed ? "closed" : session.State == SessionState.Connecting ? "wait" : Fresh ? "ready" : error != null ? "error" : "load";
            string key = state + "|" + session.Busy + "|" + error + "|" + (Fresh ? Sessions.StatusTime[session.Host.Id].Ticks.ToString() : "") + "|" + session.CloseReason + "|" + loading + "|" + Changes;
            if (key == shown) return;
            shown = key;
            if (session.State != SessionState.Connected) { error = null; }
            if (problem != null) { board.Controls.Remove(problem); problem.Dispose(); problem = null; }
            if (state == "closed") problem = new EmptyState(L.T("stateClosed"), session.CloseReason ?? L.T("closedText"), null, null, null);
            else if (state == "error") problem = new EmptyState(L.T("detectFailed"), error, L.T("tryAgain"), "refresh", delegate { error = null; Reload(); });
            if (problem != null) board.Controls.Add(problem);
            bool board2 = state == "ready";
            if (board2)
            {
                Dictionary<string, PortStatus> st = Sessions.StatusOf(session.Host.Id);
                List<PortInfo> list = new List<PortInfo>();
                foreach (string n in Ports.Sorted(st.Keys)) list.Add(new PortInfo(n, ""));
                plate.Status = st;
                plate.SetPorts(list);
                int up = 0;
                foreach (PortStatus s in st.Values) if (s.Status == "connected") up++;
                board.Subtitle = L.F("plateSummary", st.Count, up, Sessions.StatusTime[session.Host.Id].ToString("HH:mm"));
            }
            else board.Subtitle = "";
            scroll.Visible = legend.Visible = board2;
            spin.Visible = waitText.Visible = state == "wait" || state == "load";
            waitText.Text = state == "wait" ? L.F("connectingShort", session.Host.Name) : L.T("detecting");
            bool idle = ready && !session.Busy;
            refreshBtn.Enabled = backupBtn.Enabled = importBtn.Enabled = idle;
            Lay();
            ShowSelection();
            board.Invalidate();
        }

        private string Changes
        {
            get
            {
                ConfigFile f;
                return Sessions.Configs.TryGetValue(session.Host.Id, out f) && f != null ? f.Date + f.Ports.Count : "";
            }
        }

        public void Forget()
        {
            error = null;
            shown = "";
        }

        public void Reload()
        {
            if (loading) return;
            error = null;
            loading = true;
            DateTime begun = session.Started;
            bool started = page.LoadStatus(session, delegate(string problemText)
            {
                loading = false;
                if (session.Started != begun) { Forget(); return; }
                error = Fresh ? null : problemText;
                if (error != null && error != L.T("stopped") && session.State == SessionState.Connected) page.FallBack(session, error);
                if (Fresh && problemText != null) MainForm.Instance.Notify(problemText, "warn");
                if (!IsDisposed) Sync();
            });
            if (!started) loading = false;
        }

        private static string Common(List<PortFacts> facts, Func<PortFacts, string> pick)
        {
            string first = pick(facts[0]);
            foreach (PortFacts f in facts) if (pick(f) != first) return L.T("mixed");
            return first;
        }

        private void ShowSelection()
        {
            List<string> sel = plate.SelectedSorted();
            bool some = sel.Count > 0 && scroll.Visible;
            foreach (Label l in names) l.Visible = some;
            foreach (Label l in values) l.Visible = some;
            foreach (Btn b in Actions()) b.Visible = some;
            config.Visible = some;
            hint.Visible = !some;
            if (!some) { title.Text = L.T("noneSelected"); Lay(); return; }
            Palette p = Theme.P;
            List<PortFacts> facts = new List<PortFacts>();
            List<string> text = new List<string>();
            bool read = true;
            foreach (string port in sel)
            {
                PortStatus st;
                plate.Status.TryGetValue(port, out st);
                List<string> lines = Sessions.ConfigOf(session.Host.Id, port);
                facts.Add(PortFacts.Of(lines, st));
                if (lines == null) { read = false; continue; }
                if (sel.Count > 1) text.Add((text.Count > 0 ? "\n" : "") + "interface " + port);
                foreach (string l in lines) text.Add(sel.Count > 1 ? " " + l : l);
            }
            PortName pn = Ports.Parse(sel[0]);
            title.Text = sel.Count > 1 ? L.F("portsSelected", sel.Count) + "   " + Ports.Compact(sel) : pn == null ? sel[0] : pn.Long;
            string desc = Common(facts, delegate(PortFacts f) { return f.Description; });
            string mode = Common(facts, delegate(PortFacts f) { return f.Mode; });
            string vlan = Common(facts, delegate(PortFacts f) { return f.Vlan; });
            string state = Common(facts, delegate(PortFacts f) { return f.Status; });
            values[0].Text = desc.Length == 0 ? L.T("noDescription") : desc;
            values[0].ForeColor = desc.Length == 0 ? p.Muted : p.Text;
            values[1].Text = mode == "access" ? L.T("modeAccess") : mode == "trunk" ? L.T("modeTrunk") : mode == "routed" ? L.T("modeRouted") : mode == "auto" ? L.T("modeAuto") : mode;
            values[2].Text = vlan == "all" ? L.T("vlansAll") : vlan.Length == 0 ? "" : vlan;
            values[3].Text = state == L.T("mixed") ? state : L.StatusText(state);
            values[3].ForeColor = state == "connected" ? p.Success : state == "err-disabled" ? p.Danger : p.Text;
            bool idle = session.State == SessionState.Connected && !session.Busy;
            foreach (Btn b in Actions()) b.Enabled = idle;
            modePen.Enabled = idle && !facts.Exists(delegate(PortFacts f) { return f.Mode == "routed"; });
            vlanPen.Enabled = modePen.Enabled && (mode == "trunk" || !facts.Exists(delegate(PortFacts f) { return f.Mode == "trunk"; }));
            onBtn.Visible = facts.Exists(delegate(PortFacts f) { return f.Status == "disabled"; });
            offBtn.Visible = facts.Exists(delegate(PortFacts f) { return f.Status != "disabled"; });
            string shownText = !read ? (loading || session.Busy ? L.T("readingConfig") : L.T("configUnread")) : text.Count == 0 ? L.T("configEmpty") : string.Join("\n", text.ToArray());
            if (shownText != configText)
            {
                configText = shownText;
                config.Highlight = read && text.Count > 0;
                config.Text = shownText;
            }
            Lay();
        }

        private void ActionMenu(Control at, Point pt)
        {
            if (!deployBtn.Enabled) return;
            ContextMenuStrip m = ThemedMenu.Make();
            ThemedMenu.Item(m, L.T("deployHere"), "rocket_launch", delegate { page.DeployOn(session, plate.SelectedSorted()); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("portOn"), "power", delegate { Act("on"); });
            ThemedMenu.Item(m, L.T("portOff"), "power_off", delegate { Act("off"); });
            ThemedMenu.Item(m, L.T("portRestart"), "restart_alt", delegate { Act("restart"); });
            m.Items.Add(new ToolStripSeparator());
            ThemedMenu.Item(m, L.T("portDescMenu"), "edit", delegate { Act("desc"); });
            if (vlanPen.Enabled) ThemedMenu.Item(m, L.T("vlanMenu"), "lan", delegate { Act("vlan"); });
            m.Closed += delegate { BeginInvoke((Action)m.Dispose); };
            m.Show(at, pt);
        }

        private void Act(string what)
        {
            List<string> ports = plate.SelectedSorted();
            if (ports.Count == 0) return;
            page.PortAction(session, what, ports, plate.Status);
        }

        public void SelectPorts(IEnumerable<string> names)
        {
            plate.SetSelection(names);
            ShowSelection();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Lay();
        }

        private void Lay()
        {
            if (panel == null || vlanPen == null) return;
            int gap = Ui.D(10);
            int ph = Ui.D(190);
            board.Bounds = new Rectangle(0, 0, Width, Math.Max(Ui.D(120), Height - ph - gap));
            panel.Bounds = new Rectangle(0, board.Bottom + gap, Width, ph);
            int x = board.Width - Ui.D(16);
            foreach (Btn b in new[] { refreshBtn, importBtn, backupBtn })
            {
                b.Location = new Point(x - b.Width, Ui.D(18));
                x = b.Left - Ui.D(6);
            }
            int top = board.HeaderHeight + Ui.D(6);
            int lh = Ui.D(20);
            legend.Bounds = new Rectangle(Ui.D(20), board.Height - Ui.D(14) - lh, board.Width - Ui.D(40), lh);
            int need = plate.Layout2(board.Width - Ui.D(54));
            bool room = legend.Top - top - Ui.D(8) >= need;
            legend.Visible = room && scroll.Visible;
            Rectangle inner = new Rectangle(Ui.D(20), top, board.Width - Ui.D(40), Math.Max(Ui.D(20), (room ? legend.Top - Ui.D(8) : board.Height - Ui.D(6)) - top));
            scroll.Bounds = inner;
            plate.Bounds = new Rectangle(0, 0, inner.Width - Ui.D(14), need);
            scroll.SetContentHeight(need);
            if (problem != null) problem.Bounds = new Rectangle(Ui.D(16), top, board.Width - Ui.D(32), board.Height - top - Ui.D(16));
            int total = spin.Width + Ui.D(12) + waitText.Width;
            int cy = top + (board.Height - top) / 2;
            spin.Location = new Point((board.Width - total) / 2, cy - spin.Height / 2);
            waitText.Location = new Point(spin.Right + Ui.D(12), cy - waitText.Height / 2);
            int left = Math.Max(Ui.D(330), Math.Min(Ui.D(480), panel.Width / 2 - Ui.D(20)));
            int px = Ui.D(20), nw = 0;
            title.Bounds = new Rectangle(px, Ui.D(10), left, Ui.D(26));
            hint.Bounds = new Rectangle(px, Ui.D(38), panel.Width - Ui.D(40), Ui.D(24));
            foreach (Label l in names) nw = Math.Max(nw, Ui.Measure(l.Text, l.Font).Width + Ui.D(24));
            for (int n = 0; n < 4; n++)
            {
                int y = Ui.D(40) + n * Ui.D(26);
                names[n].Bounds = new Rectangle(px, y, nw, Ui.D(26));
                int spare = n < 3 ? Ui.D(34) : (onBtn.Visible ? onBtn.Width + Ui.D(8) : 0) + (offBtn.Visible ? offBtn.Width + Ui.D(8) : 0);
                int vw = Math.Min(Ui.Measure(values[n].Text, values[n].Font).Width + Ui.D(10), left - nw - spare);
                values[n].Bounds = new Rectangle(px + nw, y, vw, Ui.D(26));
                int end = values[n].Right + Ui.D(4);
                if (n < 3) new[] { descPen, modePen, vlanPen }[n].Location = new Point(end, y);
                else
                    foreach (Btn b in new[] { onBtn, offBtn })
                    {
                        if (!b.Visible) continue;
                        b.Height = Ui.D(26);
                        b.Location = new Point(end, y);
                        end = b.Right + Ui.D(6);
                    }
            }
            deployBtn.Location = new Point(px, Ui.D(147));
            restartBtn.Location = new Point(deployBtn.Right + Ui.D(8), Ui.D(147));
            int cx = px + left + Ui.D(16);
            config.Bounds = new Rectangle(cx, Ui.D(12), panel.Width - cx - Ui.D(14), ph - Ui.D(24));
        }
    }

    internal sealed class PortFacts
    {
        public string Description = "", Mode = "auto", Vlan = "", Status = "";

        public static PortFacts Of(List<string> lines, PortStatus st)
        {
            PortFacts f = new PortFacts();
            string seen = st == null ? "" : st.Vlan;
            f.Status = st == null ? "" : st.Status;
            if (lines == null)
            {
                f.Description = st == null ? "" : st.Name;
                f.Mode = seen == "trunk" || seen == "routed" ? seen : seen.Length > 0 ? "access" : "auto";
                f.Vlan = f.Mode == "access" ? seen : "";
                return f;
            }
            string access = "", allowed = "";
            foreach (string raw in lines)
            {
                string l = Cisco.Norm(raw);
                if (l.StartsWith("description ")) f.Description = raw.Trim().Substring(12).Trim();
                else if (l == "no switchport") f.Mode = "routed";
                else if (l == "switchport mode access") f.Mode = "access";
                else if (l == "switchport mode trunk") f.Mode = "trunk";
                else if (l.StartsWith("switchport access vlan ")) access = l.Substring(23);
                else if (l.StartsWith("switchport trunk allowed vlan add ")) allowed += "," + l.Substring(34);
                else if (l.StartsWith("switchport trunk allowed vlan ")) allowed = l.Substring(30);
            }
            if (f.Mode == "trunk") f.Vlan = allowed.Length == 0 ? "all" : allowed;
            else if (f.Mode != "routed") f.Vlan = access.Length > 0 ? access : "1";
            return f;
        }
    }
}
'@,
@'
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Switchsmith
{
    internal struct Cell
    {
        public char C;
        public byte Fg, Bg, A;
    }

    internal sealed class TermLine
    {
        public Cell[] Cells;
        public bool Wrapped;

        public TermLine(int cols) { Cells = new Cell[Math.Max(1, cols)]; Clear(0, Cells.Length, Vt.Default); }

        public void Ensure(int cols)
        {
            if (Cells.Length >= cols) return;
            int old = Cells.Length;
            Array.Resize(ref Cells, cols);
            Clear(old, cols, Vt.Default);
        }

        public void Clear(int from, int to, Cell blank)
        {
            to = Math.Min(to, Cells.Length);
            for (int i = Math.Max(0, from); i < to; i++) Cells[i] = blank;
        }

        public string Text(int cols)
        {
            int n = Math.Min(cols, Cells.Length);
            int end = n;
            while (end > 0 && (Cells[end - 1].C == '\0' || Cells[end - 1].C == ' ')) end--;
            StringBuilder sb = new StringBuilder(end);
            for (int i = 0; i < end; i++) sb.Append(Cells[i].C == '\0' ? ' ' : Cells[i].C);
            return sb.ToString();
        }
    }

    internal sealed class Vt
    {
        public const byte DefColor = 255;
        public const byte Bold = 1, Underline = 2, Inverse = 4, DimA = 8;
        public static readonly Cell Default = new Cell { C = '\0', Fg = DefColor, Bg = DefColor, A = 0 };

        private readonly object gate = new object();
        private List<TermLine> lines = new List<TermLine>();
        private List<TermLine> savedMain;
        private int savedMainRow, savedMainCol;
        private int rows, cols;
        private int row, col;
        private bool wrapPending;
        private int top, bottom;
        private byte fg = DefColor, bg = DefColor, attr;
        private int saveRow, saveCol;
        private byte saveFg = DefColor, saveBg = DefColor, saveAttr;
        private bool autoWrap = true, originMode, lineDraw, altScreen;
        private int state;
        private readonly StringBuilder seq = new StringBuilder();
        private readonly StringBuilder osc = new StringBuilder();
        private long trimmed;
        private long version;
        public int MaxScrollback = 8000;
        public bool CursorVisible = true;
        public bool AppCursorKeys;
        public bool BracketedPaste;
        public string Title = "";
        public event Action<string> Reply;

        public Vt(int cols, int rows)
        {
            this.cols = Math.Max(10, cols);
            this.rows = Math.Max(3, rows);
            for (int i = 0; i < this.rows; i++) lines.Add(new TermLine(this.cols));
            top = 0;
            bottom = this.rows - 1;
        }

        public object Gate { get { return gate; } }
        public int Rows { get { return rows; } }
        public int Cols { get { return cols; } }
        public long Version { get { lock (gate) return version; } }
        public long Trimmed { get { lock (gate) return trimmed; } }
        public int LineCount { get { lock (gate) return lines.Count; } }
        public bool AltScreen { get { lock (gate) return altScreen; } }

        private int ScreenTop { get { return lines.Count - rows; } }

        public long CursorAbs { get { lock (gate) return trimmed + ScreenTop + row; } }
        public int CursorCol { get { lock (gate) return col; } }
        public long FirstAbs { get { lock (gate) return trimmed; } }
        public long EndAbs { get { lock (gate) return trimmed + lines.Count; } }

        public TermLine LineAt(long abs)
        {
            long i = abs - trimmed;
            if (i < 0 || i >= lines.Count) return null;
            return lines[(int)i];
        }

        public string LineText(long abs)
        {
            lock (gate)
            {
                TermLine l = LineAt(abs);
                return l == null ? "" : l.Text(cols);
            }
        }

        public string CursorLineText()
        {
            lock (gate)
            {
                TermLine l = lines[ScreenTop + row];
                return l.Text(cols);
            }
        }

        public string Text(long fromAbs, long toAbs)
        {
            lock (gate)
            {
                StringBuilder sb = new StringBuilder();
                long from = Math.Max(fromAbs, trimmed);
                long to = Math.Min(toAbs, trimmed + lines.Count);
                for (long a = from; a < to; a++)
                {
                    TermLine l = lines[(int)(a - trimmed)];
                    sb.Append(l.Text(cols));
                    if (!l.Wrapped) sb.Append('\n');
                }
                return sb.ToString();
            }
        }

        public string SelectionText(long a1, int c1, long a2, int c2)
        {
            lock (gate)
            {
                if (a2 < a1 || (a2 == a1 && c2 < c1)) { long ta = a1; a1 = a2; a2 = ta; int tc = c1; c1 = c2; c2 = tc; }
                StringBuilder sb = new StringBuilder();
                for (long a = Math.Max(a1, trimmed); a <= a2 && a < trimmed + lines.Count; a++)
                {
                    TermLine l = lines[(int)(a - trimmed)];
                    string t = l.Text(cols);
                    int s = a == a1 ? Math.Min(c1, t.Length) : 0;
                    int e = a == a2 ? Math.Min(c2 + 1, t.Length) : t.Length;
                    if (e > s) sb.Append(t, s, e - s);
                    if (a != a2 && !l.Wrapped) sb.Append("\r\n");
                }
                return sb.ToString();
            }
        }

        public void Resize(int newCols, int newRows)
        {
            lock (gate)
            {
                newCols = Math.Max(10, newCols);
                newRows = Math.Max(3, newRows);
                if (newCols == cols && newRows == rows) return;
                long cursorAbs = ScreenTop + row;
                cols = newCols;
                if (newRows > rows)
                {
                    int need = newRows - lines.Count;
                    for (int i = 0; i < need; i++) lines.Add(new TermLine(cols));
                }
                else if (newRows < rows)
                {
                    int drop = rows - newRows;
                    while (drop > 0 && lines.Count > newRows && lines.Count - 1 > cursorAbs && lines[lines.Count - 1].Text(cols).Length == 0)
                    {
                        lines.RemoveAt(lines.Count - 1);
                        drop--;
                    }
                }
                rows = newRows;
                while (lines.Count < rows) lines.Add(new TermLine(cols));
                row = (int)Math.Max(0, Math.Min(rows - 1, cursorAbs - ScreenTop));
                col = Math.Min(col, cols - 1);
                top = 0;
                bottom = rows - 1;
                wrapPending = false;
                version++;
            }
        }

        public void Clear()
        {
            lock (gate)
            {
                TermLine cur = lines[ScreenTop + row];
                lines.Clear();
                for (int i = 0; i < rows - 1; i++) lines.Add(new TermLine(cols));
                lines.Add(cur);
                trimmed = 0;
                row = rows - 1;
                version++;
            }
        }

        public void Feed(string s)
        {
            lock (gate)
            {
                foreach (char ch in s)
                {
                    try { Put(ch); }
                    catch (ArgumentException) { Recover(); }
                    catch (IndexOutOfRangeException) { Recover(); }
                }
                version++;
            }
        }

        private void Recover()
        {
            state = 0;
            seq.Length = osc.Length = 0;
            while (lines.Count < rows) lines.Add(new TermLine(cols));
            top = 0;
            bottom = rows - 1;
            row = Math.Max(0, Math.Min(rows - 1, row));
            col = Math.Max(0, Math.Min(cols - 1, col));
            wrapPending = false;
        }

        private void Put(char ch)
        {
            switch (state)
            {
                case 0:
                    if (ch == '\x1b') { state = 1; return; }
                    if (ch < ' ' || ch == '\x7f') { Control(ch); return; }
                    Print(ch);
                    return;
                case 1:
                    Escape(ch);
                    return;
                case 2:
                    if (ch >= '@' && ch <= '~' && !(seq.Length == 0 && (ch == '?' || ch == '>' || ch == '=' || ch == '<')))
                    {
                        Csi(seq.ToString(), ch);
                        seq.Length = 0;
                        state = 0;
                    }
                    else if (ch == '\x1b') { seq.Length = 0; state = 1; }
                    else if (ch < ' ') Control(ch);
                    else if (seq.Length < 64) seq.Append(ch);
                    return;
                case 3:
                    if (ch == '\x07') { EndOsc(); return; }
                    if (ch == '\x1b') { state = 4; return; }
                    if (osc.Length < 512) osc.Append(ch);
                    return;
                case 4:
                    if (ch == '\\') EndOsc(); else { state = 3; }
                    return;
                case 5:
                    lineDraw = ch == '0';
                    state = 0;
                    return;
                case 6:
                    state = 0;
                    return;
            }
        }

        private void EndOsc()
        {
            string o = osc.ToString();
            osc.Length = 0;
            state = 0;
            int semi = o.IndexOf(';');
            if (semi > 0)
            {
                string code = o.Substring(0, semi);
                if (code == "0" || code == "2") Title = o.Substring(semi + 1);
            }
        }

        private void Control(char ch)
        {
            switch (ch)
            {
                case '\r': col = 0; wrapPending = false; break;
                case '\n':
                case '\x0b':
                case '\x0c': LineFeed(); break;
                case '\b': if (col > 0) col--; wrapPending = false; break;
                case '\t':
                    {
                        int next = (col / 8 + 1) * 8;
                        col = Math.Min(cols - 1, next);
                        break;
                    }
                case '\x07': break;
                case '\x0e': lineDraw = true; break;
                case '\x0f': lineDraw = false; break;
            }
        }

        private void Escape(char ch)
        {
            state = 0;
            switch (ch)
            {
                case '[': state = 2; seq.Length = 0; break;
                case ']': state = 3; osc.Length = 0; break;
                case '(': state = 5; break;
                case ')': case '*': case '+': case '#': case '%': state = 6; break;
                case '7': SaveCursor(); break;
                case '8': RestoreCursor(); break;
                case 'D': LineFeed(); break;
                case 'E': col = 0; LineFeed(); break;
                case 'M': ReverseIndex(); break;
                case 'c': ResetAll(); break;
                case '=': case '>': break;
                case 'P': case '^': case '_': state = 3; osc.Length = 0; break;
            }
        }

        private void ResetAll()
        {
            fg = bg = DefColor; attr = 0;
            top = 0; bottom = rows - 1;
            autoWrap = true; originMode = false; lineDraw = false;
            EraseDisplay(2);
            row = col = 0;
        }

        private TermLine Cur
        {
            get
            {
                TermLine l = lines[ScreenTop + row];
                l.Ensure(cols);
                return l;
            }
        }

        private Cell Blank
        {
            get { Cell c = Default; c.Bg = bg; return c; }
        }

        private static char LineDrawChar(char ch)
        {
            switch (ch)
            {
                case 'j': return '┘';
                case 'k': return '┐';
                case 'l': return '┌';
                case 'm': return '└';
                case 'n': return '┼';
                case 'q': return '─';
                case 't': return '├';
                case 'u': return '┤';
                case 'v': return '┴';
                case 'w': return '┬';
                case 'x': return '│';
                case 'a': return '▒';
                case '`': return '◆';
                case '~': return '·';
                default: return ch;
            }
        }

        private void Print(char ch)
        {
            if (lineDraw) ch = LineDrawChar(ch);
            if (wrapPending)
            {
                if (autoWrap)
                {
                    Cur.Wrapped = true;
                    col = 0;
                    LineFeed();
                }
                wrapPending = false;
            }
            TermLine l = Cur;
            Cell c;
            c.C = ch;
            c.Fg = fg;
            c.Bg = bg;
            c.A = attr;
            l.Cells[col] = c;
            if (col >= cols - 1) wrapPending = true;
            else col++;
        }

        private void LineFeed()
        {
            wrapPending = false;
            if (row == bottom) ScrollUp(1);
            else if (row < rows - 1) row++;
        }

        private void ReverseIndex()
        {
            wrapPending = false;
            if (row == top) ScrollDown(1);
            else if (row > 0) row--;
        }

        private void ScrollUp(int n)
        {
            for (int k = 0; k < n; k++)
            {
                if (top == 0 && bottom == rows - 1 && !altScreen)
                {
                    TermLine nl = new TermLine(cols);
                    if (bg != DefColor) nl.Clear(0, cols, Blank);
                    lines.Add(nl);
                    Trim();
                }
                else
                {
                    int st = ScreenTop;
                    lines.RemoveAt(st + top);
                    TermLine nl = new TermLine(cols);
                    lines.Insert(st + bottom, nl);
                }
            }
        }

        private void ScrollDown(int n)
        {
            for (int k = 0; k < n; k++)
            {
                int st = ScreenTop;
                lines.RemoveAt(st + bottom);
                lines.Insert(st + top, new TermLine(cols));
            }
        }

        private void Trim()
        {
            int max = MaxScrollback + rows;
            if (lines.Count > max + 200)
            {
                int drop = lines.Count - max;
                lines.RemoveRange(0, drop);
                trimmed += drop;
            }
        }

        private void SaveCursor()
        {
            saveRow = row; saveCol = col; saveFg = fg; saveBg = bg; saveAttr = attr;
        }

        private void RestoreCursor()
        {
            row = Math.Min(saveRow, rows - 1); col = Math.Min(saveCol, cols - 1); fg = saveFg; bg = saveBg; attr = saveAttr;
            wrapPending = false;
        }

        private static int Arg(string[] a, int i, int def)
        {
            if (i >= a.Length || a[i].Length == 0) return def;
            int v;
            return int.TryParse(a[i], NumberStyles.None, CultureInfo.InvariantCulture, out v) ? Math.Min(v, 9999) : def;
        }

        private void Csi(string p, char final)
        {
            bool priv = p.StartsWith("?");
            if (priv || p.StartsWith(">") || p.StartsWith("=")) p = p.Substring(1);
            int sp = p.IndexOf(' ');
            if (sp >= 0) p = p.Substring(0, sp);
            string[] a = p.Length == 0 ? new string[0] : p.Split(';');
            int n = Math.Max(1, Arg(a, 0, 1));
            switch (final)
            {
                case 'A': row = Math.Max(row < top ? 0 : top, row - n); wrapPending = false; break;
                case 'B': row = Math.Min(row > bottom ? rows - 1 : bottom, row + n); wrapPending = false; break;
                case 'C': col = Math.Min(cols - 1, col + n); wrapPending = false; break;
                case 'D': col = Math.Max(0, col - n); wrapPending = false; break;
                case 'E': row = Math.Min(rows - 1, row + n); col = 0; wrapPending = false; break;
                case 'F': row = Math.Max(0, row - n); col = 0; wrapPending = false; break;
                case 'G': case '`': col = Math.Max(0, Math.Min(cols - 1, n - 1)); wrapPending = false; break;
                case 'd': row = Math.Max(0, Math.Min(rows - 1, n - 1 + (originMode ? top : 0))); wrapPending = false; break;
                case 'H':
                case 'f':
                    {
                        int r = Math.Max(1, Arg(a, 0, 1)) - 1 + (originMode ? top : 0);
                        int c = Math.Max(1, Arg(a, 1, 1)) - 1;
                        row = Math.Max(0, Math.Min(rows - 1, r));
                        col = Math.Max(0, Math.Min(cols - 1, c));
                        wrapPending = false;
                        break;
                    }
                case 'J': EraseDisplay(Arg(a, 0, 0)); break;
                case 'K': EraseLine(Arg(a, 0, 0)); break;
                case 'X': Cur.Clear(col, col + n, Blank); break;
                case '@':
                    {
                        TermLine l = Cur;
                        for (int i = cols - 1; i >= col + n; i--) l.Cells[i] = l.Cells[i - n];
                        l.Clear(col, Math.Min(cols, col + n), Blank);
                        break;
                    }
                case 'P':
                    {
                        TermLine l = Cur;
                        for (int i = col; i < cols; i++) l.Cells[i] = i + n < cols ? l.Cells[i + n] : Blank;
                        break;
                    }
                case 'L':
                    if (row >= top && row <= bottom)
                        for (int k = 0; k < n; k++)
                        {
                            int st = ScreenTop;
                            lines.RemoveAt(st + bottom);
                            lines.Insert(st + row, new TermLine(cols));
                        }
                    break;
                case 'M':
                    if (row >= top && row <= bottom)
                        for (int k = 0; k < n; k++)
                        {
                            int st = ScreenTop;
                            lines.RemoveAt(st + row);
                            lines.Insert(st + bottom, new TermLine(cols));
                        }
                    break;
                case 'S': ScrollUp(n); break;
                case 'T': if (!priv) ScrollDown(n); break;
                case 'm': Sgr(a); break;
                case 'r':
                    {
                        int t = Math.Max(1, Arg(a, 0, 1)) - 1;
                        int b = Arg(a, 1, rows) - 1;
                        if (b > rows - 1 || b <= 0) b = rows - 1;
                        if (t < b) { top = t; bottom = b; }
                        row = originMode ? top : 0;
                        col = 0;
                        break;
                    }
                case 's': SaveCursor(); break;
                case 'u': RestoreCursor(); break;
                case 'h': case 'l': Mode(a, priv, final == 'h'); break;
                case 'n':
                    if (Arg(a, 0, 0) == 6) Send("\x1b[" + (row + 1) + ";" + (col + 1) + "R");
                    else if (Arg(a, 0, 0) == 5) Send("\x1b[0n");
                    break;
                case 'c':
                    if (!priv) Send("\x1b[?1;2c");
                    break;
                case 't': break;
            }
        }

        private void Send(string s)
        {
            Action<string> r = Reply;
            if (r != null) r(s);
        }

        private void Mode(string[] a, bool priv, bool on)
        {
            foreach (string s in a)
            {
                int m = Arg(new[] { s }, 0, -1);
                if (!priv) continue;
                switch (m)
                {
                    case 1: AppCursorKeys = on; break;
                    case 6: originMode = on; row = on ? top : 0; col = 0; break;
                    case 7: autoWrap = on; break;
                    case 25: CursorVisible = on; break;
                    case 2004: BracketedPaste = on; break;
                    case 47:
                    case 1047:
                    case 1049:
                        SetAlt(on);
                        break;
                }
            }
        }

        private void SetAlt(bool on)
        {
            if (on == altScreen) return;
            if (on)
            {
                savedMain = lines;
                savedMainRow = row; savedMainCol = col;
                lines = new List<TermLine>();
                for (int i = 0; i < rows; i++) lines.Add(new TermLine(cols));
                altScreen = true;
                row = col = 0;
            }
            else
            {
                lines = savedMain ?? new List<TermLine>();
                while (lines.Count < rows) lines.Add(new TermLine(cols));
                savedMain = null;
                altScreen = false;
                row = Math.Min(savedMainRow, rows - 1); col = Math.Min(savedMainCol, cols - 1);
            }
            top = 0; bottom = rows - 1;
        }

        private void Sgr(string[] a)
        {
            if (a.Length == 0) { fg = bg = DefColor; attr = 0; return; }
            for (int i = 0; i < a.Length; i++)
            {
                int v = Arg(a, i, 0);
                if (v == 0) { fg = bg = DefColor; attr = 0; }
                else if (v == 1) attr |= Bold;
                else if (v == 2) attr |= DimA;
                else if (v == 4) attr |= Underline;
                else if (v == 7) attr |= Inverse;
                else if (v == 22) attr &= unchecked((byte)~(Bold | DimA));
                else if (v == 24) attr &= unchecked((byte)~Underline);
                else if (v == 27) attr &= unchecked((byte)~Inverse);
                else if (v >= 30 && v <= 37) fg = (byte)(v - 30);
                else if (v == 39) fg = DefColor;
                else if (v >= 40 && v <= 47) bg = (byte)(v - 40);
                else if (v == 49) bg = DefColor;
                else if (v >= 90 && v <= 97) fg = (byte)(v - 90 + 8);
                else if (v >= 100 && v <= 107) bg = (byte)(v - 100 + 8);
                else if (v == 38 || v == 48)
                {
                    byte c = DefColor;
                    if (Arg(a, i + 1, 0) == 5) { c = Map256(Arg(a, i + 2, 0)); i += 2; }
                    else if (Arg(a, i + 1, 0) == 2) { c = MapRgb(Arg(a, i + 2, 0), Arg(a, i + 3, 0), Arg(a, i + 4, 0)); i += 4; }
                    if (v == 38) fg = c; else bg = c;
                }
            }
        }

        private static byte Map256(int n)
        {
            if (n < 16) return (byte)n;
            if (n >= 232)
            {
                int g = (n - 232) * 10 + 8;
                return MapRgb(g, g, g);
            }
            n -= 16;
            int r = n / 36, gg = (n / 6) % 6, b = n % 6;
            return MapRgb(r == 0 ? 0 : r * 40 + 55, gg == 0 ? 0 : gg * 40 + 55, b == 0 ? 0 : b * 40 + 55);
        }

        private static readonly int[] Std = { 0x000000, 0xCD0000, 0x00CD00, 0xCDCD00, 0x0000EE, 0xCD00CD, 0x00CDCD, 0xE5E5E5,
                                              0x7F7F7F, 0xFF0000, 0x00FF00, 0xFFFF00, 0x5C5CFF, 0xFF00FF, 0x00FFFF, 0xFFFFFF };

        private static byte MapRgb(int r, int g, int b)
        {
            int best = 7;
            long bestD = long.MaxValue;
            for (int i = 0; i < 16; i++)
            {
                int cr = (Std[i] >> 16) & 255, cg = (Std[i] >> 8) & 255, cb = Std[i] & 255;
                long d = (long)(cr - r) * (cr - r) + (long)(cg - g) * (cg - g) + (long)(cb - b) * (cb - b);
                if (d < bestD) { bestD = d; best = i; }
            }
            return (byte)best;
        }

        private void EraseLine(int mode)
        {
            TermLine l = Cur;
            if (mode == 0) { l.Clear(col, cols, Blank); l.Wrapped = false; }
            else if (mode == 1) l.Clear(0, col + 1, Blank);
            else { l.Clear(0, cols, Blank); l.Wrapped = false; }
        }

        private void EraseDisplay(int mode)
        {
            int st = ScreenTop;
            if (mode == 0)
            {
                EraseLine(0);
                for (int r = row + 1; r < rows; r++) { lines[st + r] = new TermLine(cols); }
            }
            else if (mode == 1)
            {
                EraseLine(1);
                for (int r = 0; r < row; r++) lines[st + r] = new TermLine(cols);
            }
            else if (mode == 2 || mode == 3)
            {
                if (mode == 3 && !altScreen)
                {
                    int drop = ScreenTop;
                    lines.RemoveRange(0, drop);
                    trimmed += drop;
                    st = 0;
                }
                bool any = false;
                if (!altScreen && mode == 2)
                    for (int r = 0; r < rows; r++) if (lines[st + r].Text(cols).Length > 0) { any = true; break; }
                if (any)
                {
                    for (int r = 0; r < rows; r++) lines.Add(new TermLine(cols));
                    Trim();
                }
                else
                {
                    st = ScreenTop;
                    for (int r = 0; r < rows; r++) lines[st + r] = new TermLine(cols);
                }
            }
        }
    }
}
'@
)

try {
    Add-Type -AssemblyName System.Windows.Forms, System.Drawing
    if (-not $quiet) { try { $splash = Show-Splash } catch { $splash = $null } }
    $joined = [string]::Join("`n", [string[]]$sources)
    $sha = [Security.Cryptography.SHA256]::Create()
    $hash = [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($joined))).Replace('-', '').Substring(0, 24)
    $cacheDir = Join-Path $env:LOCALAPPDATA 'Switchsmith\cache'
    $cacheFile = Join-Path $cacheDir ($hash + '.bin')
    $assembly = $null
    if (Test-Path $cacheFile) {
        try { $assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($cacheFile)) } catch { $assembly = $null }
    }
    if ($null -eq $assembly) {
        $provider = New-Object Microsoft.CSharp.CSharpCodeProvider
        $cp = New-Object System.CodeDom.Compiler.CompilerParameters
        $out = Join-Path ([IO.Path]::GetTempPath()) ('Switchsmith-' + [Guid]::NewGuid().ToString('N') + '.dll')
        $cp.GenerateInMemory = $false
        $cp.GenerateExecutable = $false
        $cp.OutputAssembly = $out
        $cp.CompilerOptions = '/optimize+'
        foreach ($r in 'System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Security.dll') {
            [void]$cp.ReferencedAssemblies.Add($r)
        }
        if ($splash) { [System.Windows.Forms.Application]::DoEvents() }
        $result = $provider.CompileAssemblyFromSource($cp, [string[]]$sources)
        if ($result.Errors.HasErrors) {
            $msg = ($result.Errors | Where-Object { -not $_.IsWarning } | Select-Object -First 5 | ForEach-Object { $_.ToString() }) -join "`n"
            throw "Switchsmith could not start:`n$msg"
        }
        $bytes = [IO.File]::ReadAllBytes($out)
        Remove-Item $out -ErrorAction SilentlyContinue
        Remove-Item ([IO.Path]::ChangeExtension($out, '.pdb')) -ErrorAction SilentlyContinue
        try {
            New-Item -ItemType Directory -Force $cacheDir | Out-Null
            Get-ChildItem $cacheDir -Filter *.bin -ErrorAction SilentlyContinue | Remove-Item -ErrorAction SilentlyContinue
            [IO.File]::WriteAllBytes($cacheFile, $bytes)
        } catch { }
        $assembly = [Reflection.Assembly]::Load($bytes)
    }
    if ($splash) { [System.Windows.Forms.Application]::DoEvents() }
    $program = $assembly.GetType('Switchsmith.Program')
    $method = $program.GetMethod('RunFromScript', [Type[]]@([string], [string[]], [object]))
    $splashObj = $null
    if ($splash) { $splashObj = $splash.psobject.BaseObject }
    $code = $method.Invoke($null, [object[]]@($scriptPath, [string[]]$args, $splashObj))
    exit $code
}
catch {
    $err = $_.Exception
    while ($err.InnerException) { $err = $err.InnerException }
    if ($splash) { try { $splash.Close() } catch { } }
    try {
        $logDir = Join-Path (Split-Path -Parent (Split-Path -Parent $scriptPath)) 'logs'
        New-Item -ItemType Directory -Force $logDir | Out-Null
        Add-Content -Path (Join-Path $logDir 'Switchsmith.log') -Value ((Get-Date -Format 'yyyy-MM-dd HH:mm:ss.fff') + ' ERROR launcher: ' + $err.ToString())
    } catch { }
    if (-not $quiet) { [System.Windows.Forms.MessageBox]::Show($err.Message, 'Switchsmith', 'OK', 'Error') | Out-Null }
    else { Write-Host $err.ToString() }
    exit 1
}

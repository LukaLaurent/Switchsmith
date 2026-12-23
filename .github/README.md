# Switchsmith

Made by **NovaFox**.

Connect to your Cisco switches and push saved port templates in a few clicks.
Save a port configuration once, for example **Wifi-Hotspot** (trunk mode with VLAN 2), then deploy it on a range of
ports or one port at a time. Switchsmith types the commands for you.
Remote computers fit in the same list: open them with Remote Desktop, in a tab beside your switches.

Made for Windows 11 and Cisco Catalyst switches running IOS or IOS XE.

## Start it

Download the repository (green **Code** button, then **Download ZIP**), unzip it anywhere, and double-click
**`Switchsmith.cmd`**.

The first time, Switchsmith offers to install itself on the PC (it copies itself to
`%LOCALAPPDATA%\Programs\Switchsmith`, no admin rights needed) and to add a desktop and Start menu shortcut.
You can also run it straight from the downloaded folder.

Switchsmith runs through Windows' own PowerShell (`app\Switchsmith.ps1` contains the whole program), so it works
even on PCs where Smart App Control blocks unsigned `.exe` files. No console window appears.

## Switches

- Add a switch with a name, a connection type, its IP or hostname and port, a username and a password.
  The password is also used as the enable secret, unless you set another one in Advanced.
- Connection types: **SSH** (the OpenSSH client built into Windows), **Telnet**, **serial console** (USB or RJ45 console cable)
  and **lab switch**, a simulated Catalyst to try Switchsmith without real hardware. The list starts empty:
  pick Lab switch when adding one to practice.
- **Advanced** holds the rest. SSH: stay out of enable mode, another enable password, a key file, the key exchange,
  encryption, integrity and key type to use, timeout, keep alive and compression. Serial: data bits, parity, stop bits
  and flow control. Telnet: timeout, keep alive and **Raw TCP**, for serial to network adapters. SSH is always version 2, because the Windows client no longer has version 1.
- Each connection opens in its own tab with a terminal: copy on select, right-click paste, Tab completion,
  `?` help and Ctrl+Shift+6, like PuTTY. Right-click a tab to reconnect, disconnect or close it. **Close all** is on the
  right of the tabs.
- Two views, with a switch at the top of the tab. **Visual** shows the ports of the switch and their state. Click a port
  to see its description, mode, VLAN, status and configuration, change them with the pen, enable or disable the port,
  or deploy a template on it. Select several ports with Ctrl or by dragging. **Console** is the terminal.
  It opens by itself on a device whose ports cannot be read.
- **Folders** organize the list: create them with the folder button, drag switches and folders into them, double-click
  to open. Drop between two rows to choose the order: a line shows where it goes. Selecting a folder lists all its switches on the right, ready to connect, edit or delete. Hold Ctrl or Shift to
  select several switches, in the list or in a folder, then move or delete them together. Right-click a folder or a switch to export it to a file, or to import a file.
- An exported list leaves the passwords out unless you include them. Give the file a password to encrypt them
  (AES-256): it is asked when importing. Without one, anyone who opens the file can read them.
- **Back up** saves the ports and VLANs of a switch, or its whole configuration, to a file. **Import** compares a file
  with the switch, lists the ports that do not exist on it, and lets you pick the ports to replace.
- Telnet does not encrypt anything, passwords included. Use SSH when the switch supports it.
- Older switches that only offer old SSH algorithms are handled automatically.

## Remote desktop

- Add a connection of type **Remote desktop** with an address, a port, a username (`DOMAIN\user` for a domain) and a
  password. It opens in a tab, using the Remote Desktop part of Windows.
- Choose the resolution (fit the window, or a fixed size), full screen and shared copy and paste. **Advanced** adds sound,
  drives, printers, the administration session, Network Level Authentication and the identity warning.
- The remote computer must allow Remote Desktop.

## Templates

A template is a list of interface commands, for example:

```
description Wifi-Hotspot
switchport mode trunk
switchport trunk allowed vlan 2
spanning-tree portfast trunk
no shutdown
```

Values written as `{{vlan}}` have a default in the template. Turn on **Ask** beside one to be asked for it at each
deployment. `{{port}}` is replaced by each port name.
The settings button beside a value makes it a list (pick one of your choices) or a number (with a minimum, a maximum
and a number of digits, so 5 can become 05). A list choice written `Camera = C` also gives `{{name.code}}`, here C, so
`description {{equipment}} - {{equipment.code}}{{number}}` becomes `Camera - C05`.
The same button sets the text shown in grey in the empty field when the value is asked.
A template can reset the port first with `default interface`, be limited to one port per deployment, and be limited to
one way of sending: as a range or one port at a time.

A template is for **Ports** or for the whole **Switch**. Switch template commands are typed once at the `Switch#` prompt,
so they start with `configure terminal` when they change the configuration. They stop at the first error.
A new install comes with three examples: Wifi-Hotspot and Printer for ports, New-VLAN for the switch.
Templates can be exported one by one or all together, and imported on another PC.

## Deploy

1. **Setup**: choose the switch and the template.
2. **Ports**: click the ports on the picture of the switch, or type a range. A switch template shows its commands instead.
3. **Results**: Switchsmith connects, types the commands and shows every port in green or red.

Before each deployment, Switchsmith saves the current configuration of the chosen ports in `data\backups`, and
**Roll back** on the results puts it back. For a switch template it saves the whole configuration, with a copy on the switch
(`flash:switchsmith-before.cfg`) that Roll back restores with `configure replace`. The 20 latest backups of each switch are kept.

Advanced options: **Range** uses `interface range` (5 ranges per command, as IOS allows), **One by one** opens each
port in turn so a problem on one port does not stop the others. **Save to startup config** runs `write memory`
at the end. **Commands** shows exactly what will be sent before you deploy, here and when deploying from the visual view.

## Settings

English or Français, Light, System or Dark theme, terminal colors and text size, deploy defaults, desktop and
Start menu shortcuts, and **Uninstall**. Switchsmith also appears in Windows Settings, Apps, after an install.

## Files

- Connections, templates and settings: `data\`
- Logs: `logs\`, one file per day, kept 14 days

Saved passwords are encrypted with a key stored in `data\key.bin`, so the `data` folder works from any PC,
for example on a network share. Keep that folder private.

## Command line

```
powershell -ExecutionPolicy Bypass -File app\Switchsmith.ps1 [--exit] [--uninstall] [--selftest]
```

`--exit` closes a running Switchsmith, `--uninstall` removes it from this PC, `--selftest` runs the built-in tests
against the lab switches.

## Build

```
powershell -ExecutionPolicy Bypass -File app\build.ps1
```

This uses the C# compiler built into Windows (.NET Framework 4.8), so no SDK is needed. Sources are in `app\src\`.
The build checks that everything compiles, then writes `app\Switchsmith.ps1` and `Switchsmith.cmd`.

## License

MIT, see [LICENSE](LICENSE). Fonts in `assets\fonts` are under the SIL Open Font License.

# Switchsmith

Made by **NovaFox**.

Connect to your switches and push saved port templates in a few clicks.
Save a port configuration once, for example **Wifi-Hotspot** (trunk mode with VLAN 2), then deploy it on a range of
ports or one port at a time. Switchsmith types the commands for you.
Remote computers fit in the same list: open them with Remote Desktop, in a tab beside your switches.

Made for Windows 11. Works with Cisco Catalyst, Alcatel-Lucent OmniSwitch, Aruba, HPE, Huawei, Juniper, Extreme, Dell and
Arista switches. The [tested list](#tested-switches) says how each one was checked.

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
  and **lab switch**, a simulated switch to try Switchsmith without real hardware. Choose its brand and model,
  stacks and chassis included. The list starts empty: pick Lab switch when adding one to practice.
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

## Map

- A map starts with a simple floor plan. Choose your own picture as the background, or a plain grid. You can have several maps.
- Click a connection on the left, then the map, to place it. Dragging works too. A folder becomes one marker: click it to see its
  connections and open them.
- Click a placed connection in the list to zoom on it. Right-click one to add it to the map or remove it.
- Link markers with **cables** (copper, fiber, link aggregation, wireless or console) in the color you want, and add **texts**.
- Click a marker to connect, edit or remove it, double-click to connect. Hold Ctrl to select several and move them together.
- **Check now** pings the connections of the map: **green** answers, **red** does not. A folder is red when one of its connections
  does not answer. Turn on **Check automatically** in the map settings to repeat it while the tab is open. Some switches block ping:
  turn on **Try the port too**. Serial connections are not checked.
- The settings button at the top right has the background, marker size, names, addresses, position lock and how often to check.
- Export a map to a file with its background, cables, texts and connections, and import it on another PC. Passwords are never included.

## Tested switches

One switch of each kind is simulated and goes through port reading, deployment on a range and one by one, backup and roll back.
The other models of a row use the same commands. These are simulations, so a real switch can still behave differently.
**Console only** means the terminal works, without the visual view and templates.

| Tested | Models | Software | Result |
| --- | --- | --- | --- |
| Catalyst 9300 | 9200, 9300, 9300L | IOS XE | Works |
| Catalyst 9300 multigigabit | 9300UXM, 9300UN, 9300X | IOS XE | Works |
| Catalyst 9200L | 9200L | IOS XE | Works |
| Catalyst 9200L stack of 2 | 9200, 9200L, 9300 | IOS XE | Works |
| Catalyst 9400 chassis | 9404R, 9407R, 9410R | IOS XE | Works |
| Catalyst 9500 pair | 9500, 9600 | IOS XE | Works |
| Catalyst 3850 stack of 4 | 3650, 3850 | IOS XE 3 | Works |
| Catalyst 2960X | 2960S, 2960X, 2960XR, 1000 | IOS 15 | Works |
| Catalyst 2960 | 2960, 2960 Plus, 2960C, 2960L | IOS 12.2 | Works |
| Catalyst 3560 | 3560, 3560G, 3560X | IOS 12.2 | Works |
| Catalyst 3750 stack of 2 | 3750, 3750G, 3750X | IOS 12.2 | Works |
| Catalyst 4948E | 4500, 4900 | IOS 12.2 | Works |
| Catalyst 6509-E chassis | 6500, 6800 | IOS 15 | Works |
| Nexus 9000 | Nexus | NX-OS | Console only |
| Catalyst 1300 | 1200, 1300, CBS, SG | Small Business | Console only |
| OmniSwitch 6360 | 6360, 6465, 6560, 6570 | AOS 8 | Works, no whole switch roll back |
| OmniSwitch 6860 stack of 2 | 6860, 6860E, 6870, 6900, 9900 | AOS 8 | Works, no whole switch roll back |
| OmniSwitch 6350 | 6250, 6350 | AOS 6 | Works, no whole switch roll back |
| OmniSwitch 6450 stack of 2 | 6400, 6450, 6850E | AOS 6 | Works, no whole switch roll back |
| Aruba CX 6200 | 6000, 6100, 6200 | AOS-CX | Works |
| Aruba CX 6300 stack of 2 | 6300, 6400, 8320, 8325, 8360 | AOS-CX | Works |
| Aruba 2530 | 2510, 2530, 2540, 2610, 2620 | AOS-S | Works, no whole switch roll back |
| Aruba 2930M stack of 2 | 2920, 2930F, 2930M, 3800, 3810M | AOS-S | Works, no whole switch roll back |
| Aruba 5406R chassis | 5406R, 5412R | AOS-S | Works, no whole switch roll back |
| HPE 5130 | 5120, 5130, 5140, 5500, 5510 | Comware 7 | Works, no whole switch roll back |
| HPE 5130 stack of 2 | 5130, 5510, 5900, 5940 | Comware 7 | Works, no whole switch roll back |
| Huawei S5735 | S5700, S5720, S5735, S6720, S6730 | VRP 5 | Works, no whole switch roll back |
| Huawei S5735 stack of 2 | S5720, S5731, S5735, S6720, S6730 | VRP 5 | Works, no whole switch roll back |
| Juniper EX3400 | EX2300, EX3400, EX4100, EX4300, EX4400 | Junos | Works |
| Juniper EX4300 stack of 2 | EX3400, EX4100, EX4300, EX4400 | Junos | Works |
| Extreme X440-G2 | X435, X440-G2, X450-G2, X460-G2 | EXOS | Works, no whole switch roll back |
| Extreme X465 stack of 2 | X460-G2, X465, X590, X620, X690 | EXOS | Works, no whole switch roll back |
| Dell S4148T | S4100, S4148, S5200, Z9264 | OS10 | Works, no whole switch roll back |
| Arista 720XP | 710, 720, 750, 7050 | EOS | Works |
| Arista 750 chassis | 750, 7300, 7500 | EOS | Works |

Switchsmith recognises the brand when it connects and uses its own commands for the port buttons, backups and roll backs.
Templates are sent as written, so each brand needs templates in its own commands. On Juniper, port template lines are
written from the port itself, for example `set description Office`. Alcatel and Extreme have no port mode, so each line is
a full command with `{{port}}`, for example `interfaces port {{port}} admin-state enable`.

The list is also in the app, under **About**. Each one marked Works can be added as a lab switch.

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
The list beside the colors says which switch a template is **made for**. It is automatic, found from the commands, and you can
choose any brand, one brand or a specific model instead. Deploying on another kind of switch shows a warning first.
Templates can be exported one by one or all together, and imported on another PC.

## Deploy

1. **Setup**: choose the switch and the template.
2. **Ports**: click the ports on the picture of the switch, or type a range. A switch template shows its commands instead.
3. **Results**: Switchsmith connects, types the commands and shows every port in green or red.

Before each deployment, Switchsmith saves the current configuration of the chosen ports in `data\backups`, and
**Roll back** on the results puts it back. For a switch template it saves the whole configuration, with a copy on the switch
(`switchsmith-before.cfg`, on its default storage) that Roll back restores with `configure replace`. The 20 latest backups of each switch are kept.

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
powershell -ExecutionPolicy Bypass -File app\Switchsmith.ps1 [--exit] [--uninstall] [--selftest [basics|deploy|links|models|brands]]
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

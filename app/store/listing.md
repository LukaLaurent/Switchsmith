# Switchsmith on the Microsoft Store

Everything to paste into Partner Center. Images are in `data\store\listing\`.

## 1. Product identity

Reserve the name "Switchsmith", then open Product management, Product identity. Check the three values against `app\store\identity.json`:

| Partner Center | identity.json |
|---|---|
| Package/Identity/Name | `name` |
| Package/Identity/Publisher | `publisher` |
| Package/Properties/PublisherDisplayName | `publisherDisplayName` |

The publisher is the same as Hemfold, Hindreel, Linewatch and ScreenCycle. Only the name needs checking (expected `NovaFox.Switchsmith`). Then build:

```
powershell -ExecutionPolicy Bypass -File app\store\build-store.ps1
```

Upload `data\store\Switchsmith-<version>.msix` in Packages. Leave it unsigned: the Store signs it.

## 2. Pricing and availability

- Price: Free
- Markets: all
- Visibility: Private audience first for a test install, then Public

## 3. Properties

- Category: Developer tools. Subcategory: none
- Privacy policy: https://novafox.fr/privacy/
- Website: https://novafox.fr/apps/switchsmith/
- Support contact: https://novafox.fr/contact/
- System requirements: Windows 10 version 2004 or later, 64 bit
- Product declarations: none of the boxes apply

## 4. Age ratings

Answer the questionnaire like this. Expected result: 3+ / Everyone.

- Category: Utility, productivity, communication or other
- Does the app let users interact or exchange content: No
- Does the app share the user's location: No
- Does the app allow digital purchases: No
- Is the app a web browser or search engine: No
- Does the app show unrestricted internet content: No

## 5. Store listing, English (United States)

**Description**

Configure your Cisco switches without typing the same commands again and again. Save a port configuration once, for example a Wifi access point on a trunk with VLAN 2, then deploy it on a range of ports or one port at a time. Switchsmith types the commands for you and shows every port in green or red.

Connect over SSH or with a console cable. Each switch opens in its own tab with a terminal that works like the one you know: copy on select, right-click paste, Tab completion and ? help. Click the ports on a picture of the switch, or type a range such as Gi1/0/1-48.

No switch at hand? Add a lab switch: a simulated Catalyst to learn and try everything safely.

Free, no account, no ads. Your switches and passwords stay on your PC, encrypted.

Works with Catalyst switches running IOS or IOS XE. Cisco and Catalyst are trademarks of Cisco Systems, Inc. Switchsmith is not made by or affiliated with Cisco.

**What's new in this version**

First Store release: a new look, an empty switch list to start, and lab switches to practice.

**Product features**

- SSH and serial console connections, each in its own tab
- A terminal like PuTTY: copy on select, right-click paste, Tab and ? help
- Port templates with values, a live preview, import and export
- Deploy on a range or one port at a time, then save to the startup config
- Click the ports on a picture of the switch or type a range
- Lab switches to practice without hardware
- Passwords saved encrypted on your PC
- English and French, light, dark or system theme

**Screenshots**: `screenshot-1.png`, `screenshot-2.png`, `screenshot-3.png` (1600 x 900)

**Store logo (1:1)**: `store-logo-300.png`

**Short description**: Connect to your Cisco switches and push saved port templates in a few clicks.

**Search terms**: cisco, switch, ssh, serial console, network, vlan, catalyst

**Copyright**: © 2026 NovaFox

## 6. Store listing, French (France)

**Description**

Configure tes switchs Cisco sans retaper les mêmes commandes encore et encore. Enregistre une configuration de port une fois, par exemple une borne Wifi en trunk avec le VLAN 2, puis déploie-la sur une plage de ports ou port par port. Switchsmith tape les commandes pour toi et affiche chaque port en vert ou en rouge.

Connecte-toi en SSH ou avec un câble console. Chaque switch s'ouvre dans son propre onglet avec un terminal qui marche comme celui que tu connais : copie à la sélection, collage au clic droit, complétion avec Tab et aide avec ?. Clique sur les ports sur l'image du switch, ou tape une plage comme Gi1/0/1-48.

Pas de switch sous la main ? Ajoute un switch de test : un Catalyst simulé pour apprendre et tout essayer sans risque.

Gratuit, sans compte, sans publicité. Tes switchs et tes mots de passe restent sur ton PC, chiffrés.

Fonctionne avec les switchs Catalyst sous IOS ou IOS XE. Cisco et Catalyst sont des marques de Cisco Systems, Inc. Switchsmith n'est ni fait par Cisco ni affilié à Cisco.

**Nouveautés de cette version**

Première version sur le Store : un nouveau look, une liste de switchs vide au départ et des switchs de test pour t'entraîner.

**Fonctionnalités**

- Connexions SSH et console série, chacune dans son onglet
- Un terminal comme PuTTY : copie à la sélection, collage au clic droit, Tab et aide avec ?
- Modèles de port avec valeurs, aperçu en direct, import et export
- Déploiement par plage ou port par port, puis enregistrement dans la startup config
- Clique sur les ports sur l'image du switch ou tape une plage
- Switchs de test pour t'entraîner sans matériel
- Mots de passe enregistrés chiffrés sur ton PC
- Anglais et français, thème clair, sombre ou système

**Captures d'écran** : `screenshot-fr-1.png`, `screenshot-fr-2.png`, `screenshot-fr-3.png`

**Description courte** : Connecte-toi à tes switchs Cisco et déploie tes modèles de port en quelques clics.

**Mots clés** : cisco, switch, ssh, console série, réseau, vlan, catalyst

## 7. Submission options, Notes for certification

Paste this in "Notes for certification":

Switchsmith is a desktop (Win32) app packaged as MSIX for network administrators who manage Cisco switches. No hardware is needed to test it. Start Switchsmith and click "Add a switch". Choose the connection type "Lab switch", pick any model, type a name such as Test and save. Click "Open terminal": a simulated switch answers (try "show version" or "show interfaces status"). Click "Deploy", choose the template "Wifi-Hotspot", click Continue, click a few ports, then "Deploy on N ports": every port turns green. Settings has English and French and the light and dark themes. Real switches use SSH through the OpenSSH client built into Windows, or a USB serial console cable; the app makes no other network requests.

**Restricted capability justification (runFullTrust)**: Switchsmith is a Win32 desktop app. It needs full trust to run the OpenSSH client built into Windows (ssh.exe) through a pseudo console and to open serial COM ports for console cables, which only work from a desktop process.

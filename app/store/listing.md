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

Configure your network switches without typing the same commands again and again. Save a port configuration once, for example a Wifi access point on a trunk with VLAN 2, then deploy it on a range of ports or one port at a time. Switchsmith types the commands for you and shows every port in green or red.

Connect over SSH, Telnet or with a console cable. Each switch opens in its own tab with a picture of its ports: click one to see its description, mode, VLAN and configuration, change them, turn it on or off, or deploy a template on it. Prefer typing? Switch to the console, a terminal that works like the one you know.

Organize your switches in folders, back up the ports and VLANs of a switch to a file, and import them again later. Switchsmith tells you when a port of the file does not exist on the switch.

Remote computers fit in the same list: Remote Desktop connections open in a tab beside your switches.

Place your switches on a map: use the floor plan included or your own picture, add connections and folders, link them with cables, write texts, and check which ones answer, in green, and which do not, in red.

No switch at hand? Add a lab switch: a simulated switch of the brand and model you choose, to learn and try everything safely.

Free, no account, no ads. Your switches and passwords stay on your PC, encrypted.

Works with Cisco Catalyst, Alcatel-Lucent OmniSwitch, Aruba, HPE, Huawei, Juniper, Extreme, Dell and Arista switches. Each kind was tested on a simulated switch, and the list of models is in About. Brand names belong to their owners. Switchsmith is not made by or affiliated with any of them.

**What's new in this version**

- Map: place your connections and folders on a floor plan or your own picture, link them with cables, add texts, and check which ones answer, in green or red. Maps can be exported and imported
- Works with more brands: Alcatel-Lucent OmniSwitch, Aruba, HPE, Huawei, Juniper, Extreme, Dell and Arista
- Lab switches of every brand, with stacks and chassis
- Templates know which brand or model they are made for, and you are warned before using one on another switch
- The list of tested switches, in About
- A small notice while the app closes, instead of a separate window

**Product features**

- SSH, Telnet, serial console and Remote Desktop connections, each in its own tab
- A visual view of the ports with their state, settings and configuration
- Folders to organize switches, with export and import
- Maps with your own background, cables, texts and a ping check of every connection
- Back up and import the configuration of ports and VLANs
- A terminal like PuTTY: copy on select, right-click paste, Tab and ? help
- Port templates with values asked at each deployment (text, list or number), a live preview, import and export
- Deploy on a range, one port at a time or the whole switch, then save to the startup config
- Roll back a deployment in one click
- Click the ports on a picture of the switch or type a range
- Lab switches to practice without hardware
- Passwords saved encrypted on your PC
- English and French, light, dark or system theme

**Screenshots**: `screenshot-1.png`, `screenshot-2.png`, `screenshot-3.png` (1600 x 900)

**Store logo (1:1)**: `store-logo-300.png`

**Short description**: Connect to your network switches and push saved port templates in a few clicks.

**Search terms**: cisco, switch, ssh, telnet, serial console, remote desktop, vlan, catalyst

**Copyright**: © 2026 NovaFox

## 6. Store listing, French (France)

**Description**

Configure tes switchs réseau sans retaper les mêmes commandes encore et encore. Enregistre une configuration de port une fois, par exemple une borne Wifi en trunk avec le VLAN 2, puis déploie-la sur une plage de ports ou port par port. Switchsmith tape les commandes pour toi et affiche chaque port en vert ou en rouge.

Connecte-toi en SSH, en Telnet ou avec un câble console. Chaque switch s'ouvre dans son propre onglet avec une image de ses ports : clique sur l'un d'eux pour voir sa description, son mode, son VLAN et sa configuration, les modifier, l'activer ou le désactiver, ou y déployer un modèle. Tu préfères taper ? Passe à la console, un terminal qui marche comme celui que tu connais.

Range tes switchs dans des dossiers, sauvegarde les ports et les VLAN d'un switch dans un fichier, et réimporte-les plus tard. Switchsmith te prévient quand un port du fichier n'existe pas sur le switch.

Tes ordinateurs distants vont dans la même liste : les connexions Bureau à distance s'ouvrent dans un onglet à côté de tes switchs.

Place tes switchs sur une carte : utilise le plan inclus ou ta propre image, ajoute des connexions et des dossiers, relie-les avec des câbles, écris des textes, et vérifie ceux qui répondent, en vert, et ceux qui ne répondent pas, en rouge.

Pas de switch sous la main ? Ajoute un switch de test : un switch simulé de la marque et du modèle de ton choix, pour apprendre et tout essayer sans risque.

Gratuit, sans compte, sans publicité. Tes switchs et tes mots de passe restent sur ton PC, chiffrés.

Fonctionne avec les switchs Cisco Catalyst, Alcatel-Lucent OmniSwitch, Aruba, HPE, Huawei, Juniper, Extreme, Dell et Arista. Chaque type a été testé sur un switch simulé, et la liste des modèles est dans À propos. Les noms de marque appartiennent à leurs propriétaires. Switchsmith n'est ni fait par eux ni affilié à eux.

**Nouveautés de cette version**

- Carte : place tes connexions et tes dossiers sur un plan ou ta propre image, relie-les avec des câbles, ajoute des textes, et vérifie ceux qui répondent, en vert ou en rouge. Les cartes s'exportent et s'importent
- Marche avec plus de marques : Alcatel-Lucent OmniSwitch, Aruba, HPE, Huawei, Juniper, Extreme, Dell et Arista
- Des switchs de test de toutes ces marques, avec des stacks et des châssis
- Les modèles savent pour quelle marque ou quel switch ils sont faits, et tu es prévenu avant d'en utiliser un sur un autre switch
- La liste des switchs testés, dans À propos
- Une petite notification quand l'appli se ferme, au lieu d'une fenêtre à part

**Fonctionnalités**

- Connexions SSH, Telnet, console série et Bureau à distance, chacune dans son onglet
- Vue visuelle des ports avec leur état, leurs réglages et leur configuration
- Dossiers pour ranger les switchs, avec export et import
- Cartes avec ton propre fond, des câbles, des textes et un ping de chaque connexion
- Sauvegarde et import de la configuration des ports et des VLAN
- Un terminal comme PuTTY : copie à la sélection, collage au clic droit, Tab et aide avec ?
- Modèles de port avec valeurs demandées au déploiement (texte, liste ou nombre), aperçu en direct, import et export
- Déploiement par plage, port par port ou sur tout le switch, puis enregistrement dans la startup config
- Retour en arrière en un clic après un déploiement
- Clique sur les ports sur l'image du switch ou tape une plage
- Switchs de test pour t'entraîner sans matériel
- Mots de passe enregistrés chiffrés sur ton PC
- Anglais et français, thème clair, sombre ou système

**Captures d'écran** : `screenshot-fr-1.png`, `screenshot-fr-2.png`, `screenshot-fr-3.png`

**Description courte** : Connecte-toi à tes switchs réseau et déploie tes modèles de port en quelques clics.

**Mots clés** : cisco, switch, ssh, telnet, console série, bureau à distance, vlan, catalyst

## 7. Submission options, Notes for certification

Paste this in "Notes for certification":

Switchsmith is a desktop (Win32) app packaged as MSIX for network administrators who manage network switches. No hardware is needed to test it. Start Switchsmith and click "Add a connection". Choose the connection type "Lab switch", pick any model, type a name such as Test and save. Click "Connect": the ports of a simulated switch appear. Click a port to see its settings, or click "Console" at the top and try "show version". Open the "Deploy" tab, choose the template "Wifi-Hotspot", click Continue, accept the proposed description, click a few ports, then "Deploy on N ports": every port turns green. "Roll back" returns the ports to their earlier configuration. Settings has English and French and the light and dark themes. Real switches use SSH through the OpenSSH client built into Windows, a Telnet connection made by the app itself, or a USB serial console cable. The connection type "Remote desktop" uses the Remote Desktop control of Windows (mstscax.dll) to open a computer the user chose. Apart from these connections, the app only asks the Store whether an update is available.

**Restricted capability justification (runFullTrust)**: Switchsmith is a Win32 desktop app. It needs full trust to run the OpenSSH client built into Windows (ssh.exe) through a pseudo console to open serial COM ports for console cables, and to host the Remote Desktop control of Windows, which only work from a desktop process.

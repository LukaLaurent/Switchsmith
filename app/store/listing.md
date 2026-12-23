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

Connect over SSH, Telnet or with a console cable. Each switch opens in its own tab with a picture of its ports: click one to see its description, mode, VLAN and configuration, change them, turn it on or off, or deploy a template on it. Prefer typing? Switch to the console, a terminal that works like the one you know.

Organize your switches in folders, back up the ports and VLANs of a switch to a file, and import them again later. Switchsmith tells you when a port of the file does not exist on the switch.

Remote computers fit in the same list: Remote Desktop connections open in a tab beside your switches.

No switch at hand? Add a lab switch: a simulated Catalyst to learn and try everything safely.

Free, no account, no ads. Your switches and passwords stay on your PC, encrypted.

Works with Catalyst switches running IOS or IOS XE. Cisco and Catalyst are trademarks of Cisco Systems, Inc. Switchsmith is not made by or affiliated with Cisco.

**What's new in this version**

- Drag switches and folders anywhere in the list, to the top too, and your order is kept
- The taskbar stays visible when the window is maximized
- Telnet connections for older switches and console servers, with a raw TCP option for serial to network adapters
- Select several switches with Ctrl or Shift, then move or delete them together
- Edit and delete buttons beside each switch of a folder
- Right-click a tab to reconnect, disconnect or close it, and close all the connections at once
- When the visual view cannot read a device, the console opens instead
- Clear reasons when a connection fails, and steadier reconnections
- A damaged list is recovered from its previous copy
- Remote Desktop connections in the same list, opened in a tab or full screen, with resolution, sound, copy and paste, drives and printers
- Advanced options for SSH and serial: no enable mode, key file, algorithms, timeout, parity and more
- Export your list with its passwords, encrypted by a password you choose
- See the commands before deploying on a port from the visual view
- Add a hint in grey to the values your templates ask for
- The Insert key no longer makes typing erase your text in templates
- The window goes back to its size correctly after being maximized
- Template values can be a list of choices or a number, like Camera - C05
- The Store version tells you when an update is ready

**Product features**

- SSH, Telnet, serial console and Remote Desktop connections, each in its own tab
- A visual view of the ports with their state, settings and configuration
- Folders to organize switches, with export and import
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

**Short description**: Connect to your Cisco switches and push saved port templates in a few clicks.

**Search terms**: cisco, switch, ssh, telnet, serial console, remote desktop, vlan, catalyst

**Copyright**: © 2026 NovaFox

## 6. Store listing, French (France)

**Description**

Configure tes switchs Cisco sans retaper les mêmes commandes encore et encore. Enregistre une configuration de port une fois, par exemple une borne Wifi en trunk avec le VLAN 2, puis déploie-la sur une plage de ports ou port par port. Switchsmith tape les commandes pour toi et affiche chaque port en vert ou en rouge.

Connecte-toi en SSH, en Telnet ou avec un câble console. Chaque switch s'ouvre dans son propre onglet avec une image de ses ports : clique sur l'un d'eux pour voir sa description, son mode, son VLAN et sa configuration, les modifier, l'activer ou le désactiver, ou y déployer un modèle. Tu préfères taper ? Passe à la console, un terminal qui marche comme celui que tu connais.

Range tes switchs dans des dossiers, sauvegarde les ports et les VLAN d'un switch dans un fichier, et réimporte-les plus tard. Switchsmith te prévient quand un port du fichier n'existe pas sur le switch.

Tes ordinateurs distants vont dans la même liste : les connexions Bureau à distance s'ouvrent dans un onglet à côté de tes switchs.

Pas de switch sous la main ? Ajoute un switch de test : un Catalyst simulé pour apprendre et tout essayer sans risque.

Gratuit, sans compte, sans publicité. Tes switchs et tes mots de passe restent sur ton PC, chiffrés.

Fonctionne avec les switchs Catalyst sous IOS ou IOS XE. Cisco et Catalyst sont des marques de Cisco Systems, Inc. Switchsmith n'est ni fait par Cisco ni affilié à Cisco.

**Nouveautés de cette version**

- Glisse les switchs et les dossiers où tu veux dans la liste, tout en haut aussi, et ton ordre est gardé
- La barre des tâches reste visible quand la fenêtre est agrandie
- Des connexions Telnet pour les switchs anciens et les serveurs de console, avec une option TCP brut pour les adaptateurs série vers réseau
- Sélectionne plusieurs switchs avec Ctrl ou Maj, puis déplace-les ou supprime-les ensemble
- Boutons modifier et supprimer à côté de chaque switch d'un dossier
- Clic droit sur un onglet pour reconnecter, déconnecter ou fermer, et fermeture de toutes les connexions d'un coup
- Quand la vue visuelle ne peut pas lire un appareil, la console s'ouvre à la place
- Des raisons claires quand une connexion échoue, et des reconnexions plus fiables
- Une liste abîmée est récupérée depuis sa copie précédente
- Des connexions Bureau à distance dans la même liste, ouvertes dans un onglet ou en plein écran, avec résolution, son, copier-coller, disques et imprimantes
- Des options avancées pour SSH et série : sans mode enable, fichier de clé, algorithmes, délai, parité et plus
- Export de ta liste avec ses mots de passe, chiffrés par un mot de passe de ton choix
- Vois les commandes avant de déployer sur un port depuis la vue visuelle
- Ajoute une indication en gris aux valeurs demandées par tes modèles
- La touche Inser n'efface plus ton texte quand tu écris dans un modèle
- La fenêtre reprend bien sa taille après avoir été agrandie
- Les valeurs des modèles peuvent être une liste de choix ou un nombre, comme Camera - C05
- La version du Store te prévient quand une mise à jour est prête

**Fonctionnalités**

- Connexions SSH, Telnet, console série et Bureau à distance, chacune dans son onglet
- Vue visuelle des ports avec leur état, leurs réglages et leur configuration
- Dossiers pour ranger les switchs, avec export et import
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

**Description courte** : Connecte-toi à tes switchs Cisco et déploie tes modèles de port en quelques clics.

**Mots clés** : cisco, switch, ssh, telnet, console série, bureau à distance, vlan, catalyst

## 7. Submission options, Notes for certification

Paste this in "Notes for certification":

Switchsmith is a desktop (Win32) app packaged as MSIX for network administrators who manage Cisco switches. No hardware is needed to test it. Start Switchsmith and click "Add a connection". Choose the connection type "Lab switch", pick any model, type a name such as Test and save. Click "Connect": the ports of a simulated switch appear. Click a port to see its settings, or click "Console" at the top and try "show version". Open the "Deploy" tab, choose the template "Wifi-Hotspot", click Continue, accept the proposed description, click a few ports, then "Deploy on N ports": every port turns green. "Roll back" returns the ports to their earlier configuration. Settings has English and French and the light and dark themes. Real switches use SSH through the OpenSSH client built into Windows, a Telnet connection made by the app itself, or a USB serial console cable. The connection type "Remote desktop" uses the Remote Desktop control of Windows (mstscax.dll) to open a computer the user chose. Apart from these connections, the app only asks the Store whether an update is available.

**Restricted capability justification (runFullTrust)**: Switchsmith is a Win32 desktop app. It needs full trust to run the OpenSSH client built into Windows (ssh.exe) through a pseudo console to open serial COM ports for console cables, and to host the Remote Desktop control of Windows, which only work from a desktop process.

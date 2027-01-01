# Guide du joueur – Archipelago pour The Escapists 2

Ce guide explique comment installer le mod, créer sa partie Archipelago et jouer.
Pour compiler le mod vous-même, voir le [README](../README.md).

> Le mod est en développement. Il a été testé en jeu sur un serveur Archipelago local.
> Pour archipelago.gg, le mod passe par un relais TLS 1.2 intégré (voir [Dépannage](#dépannage)).

## Sommaire

1. [Ce qu'il faut](#1-ce-quil-faut)
2. [Installer le mod dans le jeu](#2-installer-le-mod-dans-le-jeu)
3. [Installer l'APWorld](#3-installer-lapworld)
4. [Créer son YAML](#4-créer-son-yaml)
5. [Générer et héberger la partie](#5-générer-et-héberger-la-partie)
6. [Se connecter en jeu](#6-se-connecter-en-jeu)
7. [Jouer](#7-jouer)
8. [Dépannage](#dépannage)
9. [Désinstaller](#9-désinstaller)

## 1. Ce qu'il faut

- **The Escapists 2** sur PC (Steam).
- **Archipelago 0.6.7 ou plus récent** : [github.com/ArchipelagoMW/Archipelago/releases](https://github.com/ArchipelagoMW/Archipelago/releases).
- **BepInEx 5.4.23, version x86** : [github.com/BepInEx/BepInEx/releases](https://github.com/BepInEx/BepInEx/releases),
  fichier `BepInEx_win_x86_5.4.23.x.zip`.
  The Escapists 2 est un jeu **32 bits** : la version x64 de BepInEx ne se charge pas.
- **Les fichiers du mod**, sur la page *Releases* de ce dépôt :
  - `TE2Archipelago` : le dossier du plugin (5 fichiers `.dll`) ;
  - `the_escapists_2.apworld` : la définition du jeu pour Archipelago.

  Si aucune version n'est encore publiée, le [README](../README.md#compiler) explique comment les produire.

## 2. Installer le mod dans le jeu

1. Ouvrez le dossier du jeu : dans Steam, clic droit sur The Escapists 2 → *Gérer* → *Parcourir les fichiers locaux*.
   Il contient `TheEscapists2.exe`.
2. Décompressez l'archive BepInEx x86 **dans ce dossier**. Vous devez obtenir, à côté de `TheEscapists2.exe` :
   `winhttp.dll`, `doorstop_config.ini` et un dossier `BepInEx`.
3. Lancez le jeu une fois, attendez le menu principal, puis quittez. BepInEx crée alors ses sous-dossiers
   (`BepInEx/plugins`, `BepInEx/config`) et un journal `BepInEx/LogOutput.log`.
4. Copiez le dossier `TE2Archipelago` dans `BepInEx/plugins/`.
   Résultat : `BepInEx/plugins/TE2Archipelago/TE2Archipelago.dll` (+ 4 autres `.dll`).
5. Relancez le jeu. En haut à droite de l'écran doit apparaître **« AP : déconnecté [F10] »** :
   le mod est chargé.

## 3. Installer l'APWorld

Seule la personne qui **génère** la partie a besoin de l'APWorld. Les joueurs qui se connectent n'en ont pas besoin.

- Double-cliquez sur `the_escapists_2.apworld` : le lanceur Archipelago propose de l'installer ;
- ou copiez-le à la main dans le dossier `custom_worlds` d'Archipelago
  (sous Windows, par défaut : `C:\ProgramData\Archipelago\custom_worlds`).

Relancez ensuite le lanceur Archipelago. *The Escapists 2* apparaît dans la liste des jeux de l'outil *Options Creator*.

## 4. Créer son YAML

Le YAML décrit votre partie. Vous pouvez le créer avec l'*Options Creator* du lanceur Archipelago,
ou partir de cet exemple :

```yaml
name: MonPseudo            # nom du slot : à retaper à l'identique dans le jeu
game: The Escapists 2
description: Ma partie The Escapists 2

The Escapists 2:
  # Prisons incluses dans la partie
  center_perks: true
  rattlesnake_springs: true
  kapow_camp: false
  hmp_offshore: false
  fort_tundra: false
  area_17: false
  uss_anomaly: false
  cougar_creek_railroad: true
  hms_orca: false
  air_force_con: false

  # Stats : un check tous les N points d'entraînement, et chaque objet Progressive relève le plafond de N
  strength_step: 10
  stamina_step: 10
  intellect_step: 10

  # Pourcentage d'objets de remplissage remplacés par des pièges
  trap_chance: 5

  # Condition de victoire
  goal: different_prisons
  unique_escapes_required: 4
  prisons_required: 2
  multiplayer_escapes: false

  # DeathLink (optionnel)
  death_link: false
```

### Toutes les options

| Option | Valeurs | Défaut | Effet |
|---|---|---|---|
| `center_perks` | `true` / `false` | `true` | Center Perks 2.0 dans la partie |
| `rattlesnake_springs` | `true` / `false` | `false` | Rattlesnake Springs |
| `kapow_camp` | `true` / `false` | `false` | K.A.P.O.W Camp |
| `hmp_offshore` | `true` / `false` | `false` | H.M.P. Offshore |
| `fort_tundra` | `true` / `false` | `false` | Fort Tundra |
| `area_17` | `true` / `false` | `false` | Area 17 |
| `uss_anomaly` | `true` / `false` | `false` | U.S.S. Anomaly |
| `cougar_creek_railroad` | `true` / `false` | `true` | Cougar Creek Railroad (transport) |
| `hms_orca` | `true` / `false` | `false` | H.M.S. Orca (transport) |
| `air_force_con` | `true` / `false` | `false` | Air Force Con (transport) |
| `glorious_regime` | `true` / `false` | `false` | Glorious Regime (DLC) |
| `wicked_ward` | `true` / `false` | `false` | Wicked Ward (DLC) |
| `santas_shakedown` | `true` / `false` | `false` | Santa's Shakedown (DLC) |
| `big_top_breakout` | `true` / `false` | `false` | Big Top Breakout (DLC) |
| `dungeons_and_duct_tape` | `true` / `false` | `false` | Dungeons & Duct Tape (DLC) |
| `snow_way_out` | `true` / `false` | `false` | Snow Way Out (DLC) |
| `strength_step` | 0 à 100 | 10 | Pas de la Force. **0** : Force au maximum dès le départ, pas de checks de Force |
| `stamina_step` | 0 à 100 | 10 | Pas de la Vitesse (« Stamina » dans Archipelago, Cardio dans le jeu) |
| `intellect_step` | 0 à 100 | 10 | Pas de l'Intellect |
| `trap_chance` | 0 à 100 | 5 | % d'objets de remplissage remplacés par des pièges |
| `goal` | `unique_escapes`, `different_prisons`, `complete_prisons` | `unique_escapes` | Condition de victoire (voir ci-dessous) |
| `unique_escapes_required` | 0 à 52 | 1 | Nombre d'évasions différentes pour `unique_escapes` |
| `prisons_required` | 1 à 10 | 3 | Nombre de prisons pour `different_prisons` / `complete_prisons` |
| `multiplayer_escapes` | `true` / `false` | `false` | Ajoute les évasions coop comme checks (13 au total) |
| `death_link` | `true` / `false` | `false` | DeathLink : être assommé fait « mourir » les autres joueurs DeathLink, et inversement |

Les prisons **DLC** ne doivent être activées que si vous possédez le DLC correspondant : elles ajoutent leurs bureaux,
leurs évasions (périmètre + évasion solo, plus l'évasion coop si `multiplayer_escapes`) et leur objet *Prison Unlock*,
ainsi que les plans que ces évasions demandent. Les métiers propres aux DLC ne sont pas encore des checks.

Il faut au moins une prison activée. Les nombres trop grands sont ramenés au maximum possible
(nombre de prisons activées, nombre d'évasions existantes).

### Conditions de victoire

| `goal` | Pour gagner |
|---|---|
| `unique_escapes` | réussir `unique_escapes_required` évasions différentes |
| `different_prisons` | s'évader au moins une fois de `prisons_required` prisons différentes |
| `complete_prisons` | réussir **toutes** les évasions de `prisons_required` prisons |

Le périmètre et les évasions spéciales comptent toujours. Les évasions **multijoueur** ne comptent que si
`multiplayer_escapes: true` ; elles demandent de jouer en coop à deux joueurs ou plus.

## 5. Générer et héberger la partie

1. Placez les YAML de tous les joueurs (tous jeux confondus) dans le dossier `Players` d'Archipelago.
2. Lancez **Generate** depuis le lanceur. Une archive `AP_….zip` apparaît dans le dossier `output`.
3. Hébergez-la :
   - **en ligne** : sur [archipelago.gg](https://archipelago.gg), *Host Game*, envoyez l'archive ; la page de la room
     donne l'adresse à utiliser (par exemple `archipelago.gg:38281`) ;
   - **en local** : lancez **Host** (ArchipelagoServer) depuis le lanceur et choisissez l'archive ;
     l'adresse est `localhost:38281` (ou l'IP de la machine pour les autres joueurs).

## 6. Se connecter en jeu

1. Lancez The Escapists 2. La fenêtre **Archipelago** s'affiche (touche **F10** pour l'afficher ou la masquer).
2. Remplissez :
   - **Serveur** : l'adresse de la room, par exemple `archipelago.gg:38281` ;
   - **Slot** : le `name` de votre YAML, exactement ;
   - **Mot de passe** : celui de la room, sinon laissez vide ;
   - **DeathLink** : déjà activé si votre YAML contient `death_link: true`; sinon vous pouvez le cocher ici (voir plus bas).
3. Cliquez sur **Se connecter**. En haut à droite : « AP : connecté (MonPseudo) ».

Ces réglages sont enregistrés dans `BepInEx/config/fr.archipelago.te2.cfg`.
Mettez `ConnexionAuto = true` dans ce fichier pour vous connecter automatiquement à chaque lancement.

## 7. Jouer

### Les prisons

Vous commencez avec **une prison débloquée au hasard** parmi celles de votre YAML. Les autres restent
verrouillées dans le menu *Campagne* (message « Archipelago : … Prison Unlock requis ») jusqu'à ce que vous
receviez leur objet **Prison Unlock**. Les prisons absentes de la partie affichent « prison absente de ce seed ».

Les checks ne partent qu'en **solo ou en coop** (pas en Versus), et seulement depuis une prison débloquée.
Les prisons hors Archipelago (DLC, tutoriel, prisons personnalisées) restent jouables mais n'envoient rien.

### Ce qui envoie un check

| Action | Location | Détail |
|---|---|---|
| Ouvrir un bureau pour la première fois | `<Prison> Desk N` | Tous les bureaux comptent : détenus, gardes, infirmerie, maintenance, le vôtre |
| Atteindre le quota d'un métier | `Job: <métier>` | Une fois par métier, quelle que soit la prison |
| S'entraîner (salle de sport, bibliothèque) | `Strength/Stamina/Intellect Stat: N` | Un check à chaque palier (30, 40, 50… puis `Max`) |
| S'évader | `Escape: <évasion> (<Prison>)` | Périmètre, évasions spéciales, évasions coop si activées |

Les bureaux sont numérotés selon leur position sur la carte (par étage, puis de haut en bas, puis de gauche à droite).
À chaque ouverture, le chat affiche son numéro (« Bureau 8 : check envoyé » ou « déjà visité »).

**Guide des bureaux** : appuyez sur **F9** pour être guidé vers le bureau non visité le plus proche. Une flèche
d'objectif (comme pour les quêtes) pointe vers lui, avec l'indicateur d'étage, et un bandeau en haut de l'écran
donne la distance, la direction et l'étage (« Bureau 8 — 23 cases au nord-ouest — étage : Niveau 2 »). Une fois le
bureau ouvert, le guide passe tout seul au suivant ; **F9** de nouveau pour arrêter. Dans la fenêtre **F10**, la
section *Guide des bureaux* permet aussi de viser un numéro précis.

Le fichier `BepInEx/config/TE2Archipelago/dump_desks_<prison>.txt` (touche **F8** en prison) liste chaque bureau avec
sa position et son propriétaire.

### Ce que vous recevez

| Objet | Effet |
|---|---|
| `… Prison Unlock` | Débloque une prison dans le menu *Campagne* |
| `Blueprint: …` | Débloque une recette. Sans le plan, la recette est grisée et le craft refusé (« Plan verrouillé ») |
| `Progressive Strength / Stamina / Intellect` | Relève de `step` points le plafond de la stat |
| Objets ordinaires (Soap, Sock, Cookie…) | Livrés dans votre inventaire, sinon dans votre bureau |
| Pièges | *Max Heat* (chaleur au maximum), *Lockdown* (confinement), *Cell Search* (un garde fouille votre bureau), *Butterfingers* (vous lâchez l'objet en main) |

Un objet reçu hors d'une prison, ou quand l'inventaire et le bureau sont pleins, attend : il arrive dès que vous êtes
en prison avec une place libre. Chaque objet n'est livré qu'une fois, même si vous changez de prison.

### Les stats

Chaque stat démarre à **30**. L'entraînement fait monter une **progression** partagée entre toutes les prisons :
c'est elle qui déclenche les checks de stats. Votre stat réelle vaut
`min(progression, 30 + objets Progressive reçus × step)`.

Exemple avec `intellect_step: 10` et un seul *Progressive Intellect* : si vous lisez jusqu'à 70 de progression,
vous validez les checks 40, 50, 60 et 70, mais votre Intellect réel reste plafonné à 40. Au prochain
*Progressive Intellect*, il passe directement à 50.

### Suivre la partie

- Les messages Archipelago s'affichent dans le fil de discussion du jeu, préfixés par **[AP]** :
  objets trouvés et reçus (avec l'expéditeur et la prison), pièges, évasions validées.
- En haut à droite de l'écran, une pastille indique l'état de la connexion, votre slot et le nombre de prisons dont vous vous
  êtes évadé (« évadé de 3/7 »).
- La fenêtre **F10** (thème sombre) montre :
  - l'**objectif** et sa barre de progression ;
  - les **prisons de la partie**, chacune avec son état (*Évadé* en vert, *Débloquée* en bleu, *Verrouillée* en gris), le nombre
    d'évasions réussies (« 2/3 ») et la liste de ses évasions, cochées quand elles sont faites ;
  - les trois **stats** : la valeur actuelle (barre pleine), la progression d'entraînement (barre pâle) et le plafond (trait blanc) ;
  - les objets en attente de livraison, le guide des bureaux et un champ pour envoyer des commandes au serveur
    (par exemple `!hint Blueprint: Fake Audio Equipment`).

### PopTracker automatique

Avec le pack PopTracker connecté au même slot que le jeu, le tracker ouvre tout seul le plan de la prison et de l'étage où vous êtes
(niveaux, conduits, sous-sol) et revient à la carte générale au menu. Bouton « Suivi automatique » du tracker pour le couper, ou
`SuiviTracker = false` dans `BepInEx/config/fr.archipelago.te2.cfg` pour que le mod ne publie plus la position.

### DeathLink

Option **DeathLink** activée (`death_link: true` dans le YAML, ou case cochée dans la fenêtre) : quand vous êtes assommé, tous les joueurs DeathLink de la partie « meurent » ;
quand l'un d'eux meurt, vous êtes assommé (seulement si vous êtes en prison).

## Dépannage

| Problème | Solution |
|---|---|
| Pas de texte « AP » en haut à droite | BepInEx n'est pas chargé : vérifiez que c'est la version **x86** et que `winhttp.dll` est à côté de `TheEscapists2.exe`. Regardez `BepInEx/LogOutput.log` |
| « Connexion refusée » | Nom de slot ou mot de passe incorrect |
| « Connexion impossible : serveur injoignable » | Adresse ou port incorrect, ou room fermée (sur archipelago.gg, une room inactive se ferme : rouvrez sa page) |
| « Connection timed out » avec archipelago.gg | Version du mod antérieure au relais TLS : mettez le plugin à jour (5 `.dll`, dont `BouncyCastle.Crypto.dll`) |
| « certificat TLS refusé » | Le certificat du serveur n'est pas valide pour cette adresse. Pour un serveur privé avec certificat auto-signé uniquement : `VerifierCertificat = false` dans `fr.archipelago.te2.cfg` |
| « Objets en attente » | Libérez une place dans l'inventaire ou le bureau |
| « Objet inconnu du jeu, ignoré » | Le nom Archipelago ne correspond à aucun objet du jeu : appuyez sur F8, cherchez l'objet dans `dump_items.txt` et ajoutez une ligne `Nom Archipelago = nom d'asset` dans `BepInEx/config/TE2Archipelago/item_overrides.txt` |
| Prison reçue mais toujours verrouillée | Faites défiler les prisons du menu *Campagne* pour rafraîchir l'affichage |
| « Évasion non reconnue » | Envoyez la ligne `Évasion détectée : …` de `LogOutput.log` aux développeurs |

Le fichier `BepInEx/config/TE2Archipelago/slot_<seed>_<slot>.txt` garde votre progression d'entraînement et les
objets déjà livrés. Ne le supprimez pas en cours de partie : les objets ordinaires seraient livrés une seconde fois.

## 9. Désinstaller

Dans le dossier du jeu, supprimez `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `changelog.txt`
et le dossier `BepInEx`. Le jeu redevient vanilla ; vos sauvegardes du jeu ne sont pas touchées.

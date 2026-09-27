# Rétro-ingénierie de The Escapists 2

Version analysée : build Steam de décembre 2024, **Unity 5.5.0p4, Mono (pas IL2CPP), exécutable 32 bits**.
`Assembly-CSharp.dll` n'est pas obfusqué ; il a été décompilé avec `ilspycmd` (non redistribué).

## Plateforme de mod

- BepInEx 5 **x86** + HarmonyX. Le plugin cible `net35` (profil .NET 3.5 de Unity 5.5).
- `Archipelago.MultiClient.Net` 6.7.1 fournit une version net35 (avec `websocket-sharp` et `Newtonsoft.Json`).
- `Assembly-CSharp` embarque sa propre copie de `Newtonsoft.Json` : le plugin évite d'utiliser Newtonsoft directement
  (ambiguïté de types à la compilation). La sauvegarde locale est un simple fichier texte.
- Le Mono de Unity 5.5 ne sait faire que TLS 1.0 : `wss://` échoue, et archipelago.gg refuse `ws://`
  (« Connection timed out »). Le plugin ouvre donc un relais local (`src/Net/TlsRelay.cs`) : websocket-sharp parle en
  clair à `127.0.0.1`, le relais chiffre en TLS 1.2 avec BouncyCastle 1.8.9 (dernière version compatible .NET 3.5 ;
  suites ECDHE uniquement) et le certificat est vérifié par l'API Windows `crypt32` (chaîne, dates, nom d'hôte).
  Un serveur sans TLS (serveur local) est détecté en moins de 200 ms et joint directement en `ws://`.
- Avis de sécurité BouncyCastle 1.8.9 : CVE-2024-30171 vise le déchiffrement RSA côté serveur (et l'échange RSA est
  désactivé) ; CVE-2024-30172 concerne Ed25519, non utilisé ; CVE-2024-29857 permet à un serveur malveillant de faire
  tourner le processeur avec un certificat piégé (déni de service de la connexion uniquement).

## Points d'accroche utilisés

| Besoin | Classe / méthode | Remarques |
|---|---|---|
| Prison courante | `LevelScript.GetCurrentLevelInfo().m_PrisonEnum` | enum `LevelScript.PRISON_ENUM` |
| Entrée dans un niveau | `GlobalStart.EnteredLevelEvent` (statique) | déclenché juste avant le mode `IN_LEVEL` |
| Joueur local | `Gamer.GetPrimaryGamer().m_PlayerObject` | |
| Évasion | `EscapePrisonFunctionality.RPC_EscapePrison(int cutsceneIndex, EscapeMethod escapeMethod, int viewId)` | champ `m_bEscapeInProgress` pour ne compter qu'une fois |
| Bureaux | `DeskInteraction.TryOpenDesk()` (privée), `m_interactingCharacter`, `m_MenuToOpen` | `InventoryMenus.Cutlrey` = plateaux, exclus |
| Métiers | `JobsManager.RPC_IncrementQuotaAchieved(int jobType, …)`, `BaseJob.QuotaAchieved/QuotaTarget/Employee` | |
| Entraînement | `GymInteraction.UpdateInteraction` (force, cardio), `StudyInteraction.UpdateInteraction` (intellect) | seules sources de gain de stat du jeu |
| Stats | `CharacterStats.IncreaseStrengthRPC/IncreaseCardioRPC/IncreaseIntellectRPC(float)` | pas de dégradation (seule la chaleur baisse) |
| Recettes | `CraftManager.GetCurrentRecipes()`, `HasItemsForRecipe(int, …)`, `GetRecipeIDFromItems`, `GetCraftingIndiciesForRecipe` | la dernière est la validation côté hôte |
| Créer un objet | `ItemManager.AssignItemRPC(ownerViewId, itemDataId, callback, ref reqId)` puis `ItemContainer.AddItemRPC(item)` | même chemin que les PNJ qui donnent un objet |
| Objets du jeu | `ItemData` (ScriptableObject) : `m_ItemDataID`, `name`, `m_ItemLocalizationTag` | `Localization.Get(tag, out s, GameSupportedLanguages.English)` |
| Fil de discussion | `HUDMenuFlow.Instance.m_PlayersHUDData[i].m_ChatFeedHUD.AddFeedMessage(string)` | texte riche Unity (`<color=#…>`) |
| Menu des prisons | `CampaignFrontendMenu.UpdateLockStatus()` (privée), `SaveSlotController.isLocked` | le jeu verrouille déjà certaines prisons par « clés » |
| Assommé | `Player.SetIsKnockedOut(bool, Character)` ; `Character.DamageSelf(self, dmg)` pour assommer | |
| Pièges | `CharacterStats.SetHeat`, `SolitaryManager.TriggerLockdown()`, `Character.DropEquipedItem`, `DeskEventManager.GetInvestigateObjectEvent()` + `AICharacter.AddEvent` | la fouille reprend le mécanisme de l'appel |
| Craft réussi (futur craftsanity) | `CraftManager.OnItemCrafted` (événement statique), `CraftManager.HaveCraftedRecipe` | |

## Prisons

| Enum du jeu | Nom APWorld |
|---|---|
| `Centre_Perks` | Center Perks 2.0 |
| `OldWestFort` | Rattlesnake Springs |
| `POW_Camp` | K.A.P.O.W Camp |
| `Oil_Rig` | H.M.P. Offshore |
| `Gulag_Prison` | Fort Tundra |
| `Area_17` | Area 17 |
| `Space_Prison` | U.S.S. Anomaly |
| `Transport_Train` / `Transport_Boat` / `Transport_Plane` | Cougar Creek Railroad / H.M.S. Orca / Air Force Con |
| `Dictator`, `DLC02`…`DLC06`, `Tutorial` | hors APWorld pour l'instant |

## Évasions (enum `EscapeMethod`)

Source : les textes du jeu dans `resources.assets` (non compressé). `EscapeMethods.<Méthode>` donne le nom de chaque
méthode et `Text.Milestone.<Prison>.EscapeN` la liste des évasions de chaque prison. Le périmètre utilise `NothingSpecial`.

| Prison | Solo | Multijoueur (option `multiplayer_escapes`) |
|---|---|---|
| Center Perks 2.0 | Perimeter Breakout, Meet The Crew (`Documentary`) ✔ testé | Last Post (`Crate`) |
| Rattlesnake Springs | Perimeter Breakout, Zip It Up (`Zipline`) | Take Out The Trash (`MultiplayerTrashBag`) |
| K.A.P.O.W Camp | Perimeter Breakout, Speed McQueen (`Motorcycle`) | Glide To Victory (`Glider`) |
| H.M.P. Offshore | Perimeter Breakout, Trash Talk (`SingleplayerTrashBag`), Swimming With Dolphins (`Dolphin`) | Bad Intentions (`Submarine`) |
| Fort Tundra | Perimeter Breakout, Rock-Hammer Hard Place (`Sewers`) | Fun With Jeeps (`StolenJeep`) |
| Area 17 | Perimeter Breakout, I'm Only Human (`HumanDisguise`) | Alien Technology (`UFO`) |
| U.S.S. Anomaly | Perimeter Breakout, Race From Space (`Jetpack`) | Peas In A Pod (`EscapePod`) |
| Cougar Creek Railroad | My Little Phoney (`HorseEscape`), Hooked On You (`GrappleGantry`) | Do The Locomotive (`TakeControlLocomotive`), Loose Caboose (`DisconnectGuardsCar`) |
| H.M.S. Orca | Scuba Doo (`ScubaGear`), Wave Goodbye! (`StolenJetski`) | Masters Of Illusion (`Boat_StolenHelicopter`), Taking Back Control (`TakeControlOfShip`) |
| Air Force Con | Passport To Freedom (`ForceEmergencyLanding`), Plane Crazy (`Parachute`) | Regain Control (`TakeControlPlane`), Plane Sailing (`LifeRaft`) |
| Glorious Regime (`Dictator`) | Perimeter Breakout, Cold Case (`FeignDeath`) | Get to da' chopper! (`Dictator_StolenHelicopter`) |
| Wicked Ward (`DLC02`, textes « Halloween ») | Perimeter Breakout, A Grave Affair (`DLC02_Single`) | Monster Mash (`DLC02_MultiPlayer`) |
| DLC03 | Perimeter Breakout, Top Of The Naughty List (`DLC03_Single`) | It's Behind You! (`DLC03_Multi`) |
| DLC04 | Perimeter Breakout, It's A Long Shot (`DLC04_Single`) | Wind Up Merchant (`DLC04_Multi`) |
| DLC05 | Perimeter Breakout, Tis But A Scratch (`DLC05_Single`) | Siege The Day (`DLC05_Multi`) |
| DLC06 | Perimeter Breakout, "It's not a Toy, It's a collectable" (`DLC06_Single`) | Batteries Not Included (`DLC06_Multi`) |

Les prisons DLC ne sont pas encore dans l'APWorld. La liste servira quand elles y seront ajoutées.
Chaque évasion reste aussi écrite dans `BepInEx/LogOutput.log` (`Évasion détectée : prison=… méthode=…`).

## À vérifier en jeu

- Nombre de bureaux par prison (le client les numérote par position, dump F8 → `dump_desks_<prison>.txt`).
  L'APWorld attend 36/38/27/34/36/33/28/7/15/12 ; le journal signale tout écart. Center Perks 2.0 : 36 ✔.
  Rattlesnake Springs : 37 trouvés avec l'ancienne recherche (objets actifs seulement) ; la nouvelle inclut les bureaux
  désactivés, à revérifier.
- Correspondance des noms d'objets : `dump_items.txt` indique pour chaque plan l'objet du jeu trouvé ou `INTROUVABLE`.
  Corriger via `BepInEx/config/TE2Archipelago/item_overrides.txt` (`Nom AP = nom d'asset` ou ID).
- `JobType.Electrician` ↔ `Job: Engineering`.
- Valeur de départ des stats dans chaque prison (le client aligne sur 30 + objets reçus).
- Livraison d'objets quand l'inventaire est plein (repli sur le bureau du joueur).

# Remarques sur l'APWorld (worlds/the_escapists_2)

## Modifications faites dans `apworld/` (version 0.1.0)

- Option `goal` : `unique_escapes` (défaut, comportement d'origine), `different_prisons`, `complete_prisons`,
  avec `prisons_required` (1–10). Événements « <Prison> Escaped » (Or des évasions) ou « <Prison> Completed »
  (And des évasions) selon la fin choisie.
- Option `multiplayer_escapes` (défaut : non) : 13 évasions coop en locations (IDs bloc prison + 151/152).
  Les 3 plans d'armes déjà réservés (IDs 49–51) passent en progression pour *Masters Of Illusion*.
  Prérequis provisoires des évasions coop des prisons normales : outils du périmètre.
- Règles des évasions regroupées dans une table (`build_escape_rules`) et prisons décrites dans `data.py` ;
  logique des évasions existantes inchangée. Suppression de la variable globale `max_escapes_possible`.
- Entrée « Menu to Kapow Camp » renommée « Menu to KAPOW Camp » (alignée sur le nom de la région).
- `slot_data` : ajout de `goal`, `prisons_required`, `multiplayer_escapes`.
- `unique_escapes_required` monte jusqu'à 34 (21 évasions solo + 13 coop).

- DeathLink (version 0.2.1) : option standard `death_link` du YAML, transmise dans le `slot_data` ; le client l'applique automatiquement (la case de la fenêtre F10 reste utilisable en plus).
- Prisons DLC (version 0.2.0) : 6 options, 6 objets *Prison Unlock* (IDs 56–61), 15 plans (IDs 62–76), locations par bloc de
  1000 (11 à 16 : bureaux `+n`, solo `+100+n`, coop `+150+n`). `slot_data` contient maintenant la clé `blueprints`
  (liste des plans de la partie) et les 6 options DLC. `Blueprint: Super Knuckle Duster` devient progression quand
  Wicked Ward est activée. Le périmètre des DLC suit le tableur ; leurs évasions coop utilisent les outils du périmètre.
  39 configurations générées (chaque DLC seule, toutes, avec coop, avec chaque fin) : toutes finissables.

- Comptes de bureaux corrigés d'après les relevés F8 en jeu : Rattlesnake Springs 38 -> 37 et K.A.P.O.W Camp 27 -> 26
  (les bureaux 38 et 27 n'existent pas). **Encore à confirmer par un relevé F8**, les fichiers du jeu donnant : U.S.S. Anomaly 27
  (déclaré 28), H.M.P. Offshore 35 (34), Fort Tundra 38 (36), Cougar Creek Railroad 9 (7).

Tests : 5 configurations × 3 seeds générées sans erreur, toutes finissables.

## Relecture de l'APWorld d'origine

Relecture du commit `248c8f2` (« Patched Logic with stats and escapes ») de
[BigCelery842906/TE2Archipelago](https://github.com/BigCelery842906/TE2Archipelago). Une génération de test
(5 prisons normales + 2 de transport) passe : 210 locations, `slot_data` conforme à ce qu'attend le client.

## Ce que le client utilise

- Noms de locations et d'objets : identiques caractère pour caractère (vérifié par script, 512 locations / 85 objets).
- `slot_data` : les 10 bascules de prisons, `strength_step`, `stamina_step`, `intellect_step`, `unique_escapes_required`.
- Clés optionnelles déjà lues par le client si l'APWorld les ajoute : `blueprints` (liste) et `death_link` (0/1).

## Ajouts proposés

**1. Liste des plans présents dans la partie.** Sans elle, le client verrouille *tous* les plans connus, y compris
ceux qui ne sont jamais mis dans le pool (par exemple les clés en plastique quand aucune prison activée n'en a besoin).

```python
def fill_slot_data(self) -> Mapping[str, Any]:
    data = self.options.as_dict("center_perks", "cougar_creek_railroad", "rattlesnake_springs", "kapow_camp",
                                "hms_orca", "hmp_offshore", "fort_tundra", "area_17", "air_force_con",
                                "uss_anomaly", "strength_step", "stamina_step", "intellect_step",
                                "unique_escapes_required", "death_link")  # death_link : voir point 2
    pool = [item.name for item in self.multiworld.itempool if item.player == self.player]
    pool += [item.name for item in self.multiworld.precollected_items[self.player]]
    data["blueprints"] = sorted({name for name in pool if name.startswith("Blueprint: ")})
    return data
```

**2. DeathLink** (prévu dans le tableur : « Get Knocked out ») : `from Options import DeathLink`, puis `death_link: DeathLink`
dans `TheEscapists2Options`.

## Points relevés

- `rules.max_escapes_possible` est une variable de module. Avec deux joueurs TE2 dans le même multiworld, elle ne tient
  que parce que `set_rules` est appelé monde par monde ; la stocker sur l'instance du monde serait plus sûr.
- `"Escape: Meet the Crew (Center Perks 2.0)"` vaut `BASE_LOCATION_ID + 100 + 2` (il manque `+ 1000`). Pas de collision
  aujourd'hui, mais la numérotation n'est pas cohérente avec les autres prisons. Changer l'ID casserait les parties existantes :
  à faire avant une première version publique.
- Double espace dans `"Escape: Swimming With Dolphins  (H.M.P. Offshore)"` et `"Escape: Trash Talk  (H.M.P. Offshore)"`.
  Le client reprend ces noms tels quels ; à corriger des deux côtés en même temps.
- Les locations de stats ne demandent que l'accès à une prison normale. C'est cohérent avec une progression d'entraînement
  « virtuelle » (le choix fait dans le client) : il faut garder cette interprétation, sinon la logique devient fausse.
- `Blueprint: Cake` est déclaré mais jamais créé ; d'après le tableur, *Swimming With Dolphins* demande pourtant un gâteau
  (la règle actuelle ne l'exige pas).
- *Wave Goodbye* (H.M.S. Orca) n'a aucune condition ; le tableur mentionne « Tubing and Bolts ».
- Nombre de bureaux : marqué TODO pour Cougar Creek Railroad ; tous les comptes restent à vérifier en jeu (dump F8 du client).
- `archipelago.json` : `minimum_ap_version` et `world_version` valent `0.0.1`.
- Prisons DLC (Glorious Regime, Wicked Ward, Big Top Breakout, Dungeons & Duct Tape, Snow Way Out, Santa's Shakedown) et
  tutoriel : le tableur les décrit mais l'APWorld ne les inclut pas encore. Leurs enums côté jeu sont `Dictator`, `DLC02`…`DLC06`, `Tutorial`.

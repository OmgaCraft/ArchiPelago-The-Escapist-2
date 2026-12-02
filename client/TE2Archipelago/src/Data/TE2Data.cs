using System.Collections.Generic;

namespace TE2Archipelago.Data
{
    /// <summary>
    /// Correspondance entre une prison du jeu et ses noms côté APWorld.
    /// Les chaînes doivent être IDENTIQUES à celles de worlds/the_escapists_2 (locations.py / items.py).
    /// </summary>
    public sealed class PrisonInfo
    {
        public LevelScript.PRISON_ENUM GameEnum;
        public string ApName;
        public string UnlockItem;
        public string SlotDataKey;
        public bool IsTransport;
        public bool Dlc;
        public int DeskCount;
        public string PerimeterEscape;

        public string DeskLocation(int index)
        {
            return ApName + " Desk " + index;
        }
    }

    public static class TE2Data
    {
        public const string GameName = "The Escapists 2";

        public static readonly PrisonInfo[] Prisons =
        {
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.Centre_Perks, ApName = "Center Perks 2.0", UnlockItem = "Center Perks 2.0 Prison Unlock", SlotDataKey = "center_perks", DeskCount = 36, PerimeterEscape = "Escape: Perimeter Breakout (Center Perks 2.0)" },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.OldWestFort, ApName = "Rattlesnake Springs", UnlockItem = "Rattlesnake Springs Prison Unlock", SlotDataKey = "rattlesnake_springs", DeskCount = 37, PerimeterEscape = "Escape: Perimeter Breakout (Rattlesnake Springs)" },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.POW_Camp, ApName = "K.A.P.O.W Camp", UnlockItem = "K.A.P.O.W Camp Prison Unlock", SlotDataKey = "kapow_camp", DeskCount = 26, PerimeterEscape = "Escape: Perimeter Breakout (K.A.P.O.W Camp)" },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.Oil_Rig, ApName = "H.M.P. Offshore", UnlockItem = "H.M.P. Offshore Prison Unlock", SlotDataKey = "hmp_offshore", DeskCount = 34, PerimeterEscape = "Escape: Perimeter Breakout (H.M.P. Offshore)" },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.Gulag_Prison, ApName = "Fort Tundra", UnlockItem = "Fort Tundra Prison Unlock", SlotDataKey = "fort_tundra", DeskCount = 36, PerimeterEscape = "Escape: Perimeter Breakout (Fort Tundra)" },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.Area_17, ApName = "Area 17", UnlockItem = "Area 17 Prison Unlock", SlotDataKey = "area_17", DeskCount = 33, PerimeterEscape = "Escape: Perimeter Breakout (Area 17)" },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.Space_Prison, ApName = "U.S.S. Anomaly", UnlockItem = "U.S.S. Anomaly Prison Unlock", SlotDataKey = "uss_anomaly", DeskCount = 28, PerimeterEscape = "Escape: Perimeter Breakout (U.S.S. Anomaly)" },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.Transport_Train, ApName = "Cougar Creek Railroad", UnlockItem = "Cougar Creek Railroad Prison Unlock", SlotDataKey = "cougar_creek_railroad", IsTransport = true, DeskCount = 7 },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.Transport_Boat, ApName = "H.M.S. Orca", UnlockItem = "H.M.S. Orca Prison Unlock", SlotDataKey = "hms_orca", IsTransport = true, DeskCount = 15 },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.Transport_Plane, ApName = "Air Force Con", UnlockItem = "Air Force Con Prison Unlock", SlotDataKey = "air_force_con", IsTransport = true, DeskCount = 12 },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.Dictator, ApName = "Glorious Regime", UnlockItem = "Glorious Regime Prison Unlock", SlotDataKey = "glorious_regime", Dlc = true, DeskCount = 38, PerimeterEscape = "Escape: Perimeter Breakout (Glorious Regime)" },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.DLC02, ApName = "Wicked Ward", UnlockItem = "Wicked Ward Prison Unlock", SlotDataKey = "wicked_ward", Dlc = true, DeskCount = 31, PerimeterEscape = "Escape: Perimeter Breakout (Wicked Ward)" },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.DLC03, ApName = "Santa's Shakedown", UnlockItem = "Santa's Shakedown Prison Unlock", SlotDataKey = "santas_shakedown", Dlc = true, DeskCount = 28, PerimeterEscape = "Escape: Perimeter Breakout (Santa's Shakedown)" },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.DLC04, ApName = "Big Top Breakout", UnlockItem = "Big Top Breakout Prison Unlock", SlotDataKey = "big_top_breakout", Dlc = true, DeskCount = 37, PerimeterEscape = "Escape: Perimeter Breakout (Big Top Breakout)" },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.DLC05, ApName = "Dungeons & Duct Tape", UnlockItem = "Dungeons & Duct Tape Prison Unlock", SlotDataKey = "dungeons_and_duct_tape", Dlc = true, DeskCount = 52, PerimeterEscape = "Escape: Perimeter Breakout (Dungeons & Duct Tape)" },
            new PrisonInfo { GameEnum = LevelScript.PRISON_ENUM.DLC06, ApName = "Snow Way Out", UnlockItem = "Snow Way Out Prison Unlock", SlotDataKey = "snow_way_out", Dlc = true, DeskCount = 30, PerimeterEscape = "Escape: Perimeter Breakout (Snow Way Out)" },
        };

        public static PrisonInfo GetPrison(LevelScript.PRISON_ENUM prison)
        {
            for (int i = 0; i < Prisons.Length; i++)
            {
                if (Prisons[i].GameEnum == prison)
                {
                    return Prisons[i];
                }
            }
            return null;
        }

        public static PrisonInfo GetPrisonByUnlockItem(string itemName)
        {
            for (int i = 0; i < Prisons.Length; i++)
            {
                if (Prisons[i].UnlockItem == itemName)
                {
                    return Prisons[i];
                }
            }
            return null;
        }

        // Évasions spéciales (solo et multijoueur). Clé = prison + méthode d'évasion (enum EscapeMethod du jeu).
        // Source : textes du jeu (EscapeMethods.<Méthode> et Text.Milestone.<Prison>.EscapeN dans resources.assets).
        // Les évasions multijoueur n'existent comme locations que si l'option multiplayer_escapes est activée.
        private static readonly Dictionary<int, string> SpecialEscapes = new Dictionary<int, string>
        {
            { Key(LevelScript.PRISON_ENUM.Centre_Perks, EscapeMethod.Documentary), "Escape: Meet the Crew (Center Perks 2.0)" },
            { Key(LevelScript.PRISON_ENUM.Centre_Perks, EscapeMethod.Crate), "Escape: Last Post (Center Perks 2.0)" },
            { Key(LevelScript.PRISON_ENUM.OldWestFort, EscapeMethod.Zipline), "Escape: Zip It Up (Rattlesnake Springs)" },
            { Key(LevelScript.PRISON_ENUM.OldWestFort, EscapeMethod.MultiplayerTrashBag), "Escape: Take Out The Trash (Rattlesnake Springs)" },
            { Key(LevelScript.PRISON_ENUM.POW_Camp, EscapeMethod.Motorcycle), "Escape: Speed McQueen (K.A.P.O.W Camp)" },
            { Key(LevelScript.PRISON_ENUM.POW_Camp, EscapeMethod.Glider), "Escape: Glide To Victory (K.A.P.O.W Camp)" },
            { Key(LevelScript.PRISON_ENUM.Oil_Rig, EscapeMethod.Dolphin), "Escape: Swimming With Dolphins  (H.M.P. Offshore)" },
            { Key(LevelScript.PRISON_ENUM.Oil_Rig, EscapeMethod.SingleplayerTrashBag), "Escape: Trash Talk  (H.M.P. Offshore)" },
            { Key(LevelScript.PRISON_ENUM.Oil_Rig, EscapeMethod.Submarine), "Escape: Bad Intentions (H.M.P. Offshore)" },
            { Key(LevelScript.PRISON_ENUM.Gulag_Prison, EscapeMethod.Sewers), "Escape: Rock-hammer Hard Place (Fort Tundra)" },
            { Key(LevelScript.PRISON_ENUM.Gulag_Prison, EscapeMethod.StolenJeep), "Escape: Fun With Jeeps (Fort Tundra)" },
            { Key(LevelScript.PRISON_ENUM.Area_17, EscapeMethod.HumanDisguise), "Escape: I'm Only Human (Area 17)" },
            { Key(LevelScript.PRISON_ENUM.Area_17, EscapeMethod.UFO), "Escape: Alien Technology (Area 17)" },
            { Key(LevelScript.PRISON_ENUM.Space_Prison, EscapeMethod.Jetpack), "Escape: Race From Space (U.S.S. Anomaly)" },
            { Key(LevelScript.PRISON_ENUM.Space_Prison, EscapeMethod.EscapePod), "Escape: Peas In A Pod (U.S.S. Anomaly)" },
            { Key(LevelScript.PRISON_ENUM.Transport_Train, EscapeMethod.HorseEscape), "Escape: My Little Phoney (Cougar Creek Railroad)" },
            { Key(LevelScript.PRISON_ENUM.Transport_Train, EscapeMethod.GrappleGantry), "Escape: Hooked On You (Cougar Creek Railroad)" },
            { Key(LevelScript.PRISON_ENUM.Transport_Train, EscapeMethod.TakeControlLocomotive), "Escape: Do The Locomotive (Cougar Creek Railroad)" },
            { Key(LevelScript.PRISON_ENUM.Transport_Train, EscapeMethod.DisconnectGuardsCar), "Escape: Loose Caboose (Cougar Creek Railroad)" },
            { Key(LevelScript.PRISON_ENUM.Transport_Boat, EscapeMethod.ScubaGear), "Escape: Scuba Doo (H.M.S. Orca)" },
            { Key(LevelScript.PRISON_ENUM.Transport_Boat, EscapeMethod.StolenJetski), "Escape: Wave Goodbye (H.M.S. Orca)" },
            { Key(LevelScript.PRISON_ENUM.Transport_Boat, EscapeMethod.Boat_StolenHelicopter), "Escape: Masters Of Illusion (H.M.S. Orca)" },
            { Key(LevelScript.PRISON_ENUM.Transport_Boat, EscapeMethod.TakeControlOfShip), "Escape: Taking Back Control (H.M.S. Orca)" },
            { Key(LevelScript.PRISON_ENUM.Transport_Plane, EscapeMethod.ForceEmergencyLanding), "Escape: Passport To Freedom (Air Force Con)" },
            { Key(LevelScript.PRISON_ENUM.Transport_Plane, EscapeMethod.Parachute), "Escape: Plane Crazy (Air Force Con)" },
            { Key(LevelScript.PRISON_ENUM.Transport_Plane, EscapeMethod.TakeControlPlane), "Escape: Regain Control (Air Force Con)" },
            { Key(LevelScript.PRISON_ENUM.Transport_Plane, EscapeMethod.LifeRaft), "Escape: Plane Sailing (Air Force Con)" },
            // DLC (noms officiels : EscapeMethods.* / Text.Milestone.DLC0x.* dans les textes du jeu)
            { Key(LevelScript.PRISON_ENUM.Dictator, EscapeMethod.FeignDeath), "Escape: Cold Case (Glorious Regime)" },
            { Key(LevelScript.PRISON_ENUM.Dictator, EscapeMethod.Dictator_StolenHelicopter), "Escape: Get To Da' Chopper (Glorious Regime)" },
            { Key(LevelScript.PRISON_ENUM.DLC02, EscapeMethod.DLC02_Single), "Escape: A Grave Affair (Wicked Ward)" },
            { Key(LevelScript.PRISON_ENUM.DLC02, EscapeMethod.DLC02_MultiPlayer), "Escape: Monster Mash (Wicked Ward)" },
            { Key(LevelScript.PRISON_ENUM.DLC03, EscapeMethod.DLC03_Single), "Escape: Top Of The Naughty List (Santa's Shakedown)" },
            { Key(LevelScript.PRISON_ENUM.DLC03, EscapeMethod.DLC03_Multi), "Escape: It's Behind You (Santa's Shakedown)" },
            { Key(LevelScript.PRISON_ENUM.DLC04, EscapeMethod.DLC04_Single), "Escape: It's A Long Shot (Big Top Breakout)" },
            { Key(LevelScript.PRISON_ENUM.DLC04, EscapeMethod.DLC04_Multi), "Escape: Wind Up Merchant (Big Top Breakout)" },
            { Key(LevelScript.PRISON_ENUM.DLC05, EscapeMethod.DLC05_Single), "Escape: Tis But A Scratch (Dungeons & Duct Tape)" },
            { Key(LevelScript.PRISON_ENUM.DLC05, EscapeMethod.DLC05_Multi), "Escape: Siege The Day (Dungeons & Duct Tape)" },
            { Key(LevelScript.PRISON_ENUM.DLC06, EscapeMethod.DLC06_Single), "Escape: It's Not A Toy (Snow Way Out)" },
            { Key(LevelScript.PRISON_ENUM.DLC06, EscapeMethod.DLC06_Multi), "Escape: Batteries Not Included (Snow Way Out)" },
        };

        private static int Key(LevelScript.PRISON_ENUM prison, EscapeMethod method)
        {
            return (int)prison * 1000 + (int)method;
        }

        /// <summary>Nom de location AP pour une évasion, ou null si elle ne rapporte rien.</summary>
        public static string GetEscapeLocation(LevelScript.PRISON_ENUM prison, EscapeMethod method)
        {
            if (SpecialEscapes.TryGetValue(Key(prison, method), out string special))
            {
                return special;
            }
            PrisonInfo info = GetPrison(prison);
            if (info != null && !info.IsTransport && !EscapePrisonFunctionality.IsEscapeSpecial(method))
            {
                return info.PerimeterEscape;
            }
            return null;
        }

        public static bool IsEscapeLocation(string locationName)
        {
            return locationName != null && locationName.StartsWith("Escape: ");
        }

        /// <summary>"Escape: Swimming With Dolphins  (H.M.P. Offshore)" -> "Swimming With Dolphins".</summary>
        public static string GetEscapeShortName(string locationName)
        {
            string text = locationName.StartsWith("Escape: ") ? locationName.Substring("Escape: ".Length) : locationName;
            int open = text.LastIndexOf('(');
            if (open > 0)
            {
                text = text.Substring(0, open);
            }
            while (text.Contains("  "))
            {
                text = text.Replace("  ", " ");
            }
            return text.Trim();
        }

        /// <summary>"Escape: Zip It Up (Rattlesnake Springs)" -> "Rattlesnake Springs".</summary>
        public static string GetEscapePrisonName(string locationName)
        {
            int open = locationName.LastIndexOf('(');
            int close = locationName.LastIndexOf(')');
            return open >= 0 && close > open ? locationName.Substring(open + 1, close - open - 1) : string.Empty;
        }

        // JobType du jeu -> location "Job: ...". Electrician = "Engineering" côté APWorld (À VÉRIFIER).
        public static readonly Dictionary<JobType, string> JobLocations = new Dictionary<JobType, string>
        {
            { JobType.Woodwork, "Job: Woodwork" },
            { JobType.Shoemaker, "Job: Shoemaker" },
            { JobType.Blacksmith, "Job: Blacksmith" },
            { JobType.Mining, "Job: Mining" },
            { JobType.Plumbing, "Job: Plumbing" },
            { JobType.Electrician, "Job: Engineering" },
            { JobType.Kitchen, "Job: Kitchen" },
            { JobType.Farming, "Job: Farming" },
            { JobType.WasteDisposal, "Job: Waste Disposal" },
            { JobType.MailSorting, "Job: Mail Sorting" },
            { JobType.CanineCarer, "Job: Canine Carer" },
            { JobType.Painting, "Job: Painting" },
        };

        public const string ProgressiveStrength = "Progressive Strength";
        public const string ProgressiveStamina = "Progressive Stamina";
        public const string ProgressiveIntellect = "Progressive Intellect";

        public const string BlueprintPrefix = "Blueprint: ";

        public const string TrapMaxHeat = "Max Heat Trap";
        public const string TrapCellSearch = "Cell Search Trap";
        public const string TrapLockdown = "Lockdown Trap";
        public const string TrapButterfingers = "Butterfingers Trap";

        public static bool IsTrap(string itemName)
        {
            return itemName == TrapMaxHeat || itemName == TrapCellSearch || itemName == TrapLockdown || itemName == TrapButterfingers;
        }

        /// <summary>
        /// Tous les plans (blueprints) déclarés dans items.py. Utilisé si le slot_data ne fournit pas
        /// la liste exacte des plans présents dans la partie.
        /// </summary>
        public static readonly string[] AllBlueprints =
        {
            "Blueprint: Fake Audio Equipment", "Blueprint: Pretend Carrot", "Blueprint: Grappling Hook",
            "Blueprint: Complete Crossbow", "Blueprint: Makeshift Rocket Thruster", "Blueprint: Makeshift Ladder",
            "Blueprint: Fishing Rod", "Blueprint: Breathable Trash Bag", "Blueprint: Bed Dummy",
            "Blueprint: Guard Outfit", "Blueprint: Security Pass", "Blueprint: Plastic Red Key",
            "Blueprint: Plastic Cyan Key", "Blueprint: Key Mould Red", "Blueprint: Key Mould Cyan",
            "Blueprint: Makeshift Harness", "Blueprint: Parachute", "Blueprint: Lightweight Cutters",
            "Blueprint: Contraband Pouch", "Blueprint: Makeshift Breathing Apparatus", "Blueprint: Energy Module",
            "Blueprint: Multitool", "Blueprint: Tool Handle", "Blueprint: Flimsy Pickaxe",
            "Blueprint: Lightweight Pickaxe", "Blueprint: Sturdy Pickaxe", "Blueprint: Flimsy Cutters",
            "Blueprint: Sturdy Cutters", "Blueprint: Flimsy Shovel", "Blueprint: Lightweight Shovel",
            "Blueprint: Sturdy Shovel", "Blueprint: Durable Contraband Pouch", "Blueprint: Fake Wall Block",
            "Blueprint: Fake Vent Cover", "Blueprint: Sheet Rope", "Blueprint: Timber Brace",
            "Blueprint: Super Metal Baton", "Blueprint: Super Knuckle Duster", "Blueprint: Super Whip",
            "Blueprint: Makeshift Stungun", "Blueprint: Gun Maker Kit", "Blueprint: Moulded Gun",
            "Blueprint: Fake Gun",
            "Blueprint: Heart Rate Slower", "Blueprint: Infirmary Outfit", "Blueprint: Pretend Flower", "Blueprint: Padded Inmate Outfit", "Blueprint: Axe", "Blueprint: Mince Pie", "Blueprint: Letter To Santa", "Blueprint: Cardboard Box", "Blueprint: Makeshift Launcher", "Blueprint: Makeshift Helmet", "Blueprint: Makeshift Sword", "Blueprint: Makeshift Chest Plate", "Blueprint: Makeshift Greaves", "Blueprint: Makeshift Gauntlets", "Blueprint: Wooden Oar",
        };
    }
}

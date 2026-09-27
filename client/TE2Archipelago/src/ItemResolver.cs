using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace TE2Archipelago
{
    /// <summary>
    /// Associe un nom d'objet Archipelago ("Soap", "Blueprint: Flimsy Pickaxe"...) à un ItemData du jeu.
    /// Ordre : fichier item_overrides.txt, puis correspondance exacte, puis mêmes mots dans un autre ordre.
    /// </summary>
    public static class ItemResolver
    {
        private static readonly Dictionary<string, ItemData> s_Cache = new Dictionary<string, ItemData>();
        private static readonly HashSet<string> s_ReportedMissing = new HashSet<string>();
        private static Dictionary<string, string> s_Overrides;

        public static string OverridesPath
        {
            get { return Path.Combine(Plugin.DataDirectory, "item_overrides.txt"); }
        }

        public static void ClearCache()
        {
            s_Cache.Clear();
        }

        public static string StripBlueprint(string apName)
        {
            return apName.StartsWith(Data.TE2Data.BlueprintPrefix) ? apName.Substring(Data.TE2Data.BlueprintPrefix.Length) : apName;
        }

        /// <summary>Tous les ItemData chargés (ce sont des ScriptableObject, présents dès que le jeu tourne).</summary>
        public static List<ItemData> AllItemData()
        {
            List<ItemData> list = new List<ItemData>();
            foreach (UnityEngine.Object obj in Resources.FindObjectsOfTypeAll(typeof(ItemData)))
            {
                ItemData data = obj as ItemData;
                if (data != null)
                {
                    list.Add(data);
                }
            }
            return list;
        }

        public static ItemData Resolve(string apName)
        {
            if (string.IsNullOrEmpty(apName))
            {
                return null;
            }
            ItemData cached;
            if (s_Cache.TryGetValue(apName, out cached) && cached != null)
            {
                return cached;
            }
            List<ItemData> all = AllItemData();
            if (all.Count == 0)
            {
                // Données du jeu pas encore chargées (menu principal) : on réessaiera plus tard.
                return null;
            }
            ItemData found = ResolveUncached(apName, all);
            if (found != null)
            {
                s_Cache[apName] = found;
            }
            else if (s_ReportedMissing.Add(apName))
            {
                Plugin.Log.LogWarning("Aucun objet du jeu ne correspond à \"" + apName + "\". Ajoutez une ligne dans " + OverridesPath);
            }
            return found;
        }

        private static ItemData ResolveUncached(string apName, List<ItemData> all)
        {
            LoadOverrides();
            string wanted = StripBlueprint(apName);
            string overrideTarget;
            if (s_Overrides.TryGetValue(apName, out overrideTarget) || s_Overrides.TryGetValue(wanted, out overrideTarget))
            {
                int id;
                bool byId = int.TryParse(overrideTarget, out id);
                foreach (ItemData data in all)
                {
                    if (byId ? data.m_ItemDataID == id : string.Equals(data.name, overrideTarget, StringComparison.OrdinalIgnoreCase))
                    {
                        return data;
                    }
                }
                Plugin.Log.LogWarning("Override \"" + apName + " = " + overrideTarget + "\" : cible introuvable.");
            }

            string wantedKey = Normalize(wanted);
            string wantedTokens = SortedTokens(wanted);
            ItemData tokenMatch = null;
            foreach (ItemData data in all)
            {
                foreach (string candidate in CandidateNames(data))
                {
                    if (Normalize(candidate) == wantedKey)
                    {
                        return data;
                    }
                    if (tokenMatch == null && SortedTokens(candidate) == wantedTokens)
                    {
                        tokenMatch = data;
                    }
                }
            }
            return tokenMatch;
        }

        private static IEnumerable<string> CandidateNames(ItemData data)
        {
            yield return GameBridge.GetItemEnglishName(data);
            yield return data.name;
            string tag = data.m_ItemLocalizationTag ?? string.Empty;
            int dot = tag.LastIndexOf('.');
            if (dot >= 0 && dot + 1 < tag.Length)
            {
                yield return tag.Substring(dot + 1);
            }
        }

        public static string Normalize(string value)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in value ?? string.Empty)
            {
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(char.ToLowerInvariant(c));
                }
            }
            return sb.ToString();
        }

        /// <summary>"Plastic Key (Red)" et "Plastic Red Key" donnent tous deux "key plastic red".</summary>
        private static string SortedTokens(string value)
        {
            List<string> tokens = new List<string>();
            StringBuilder current = new StringBuilder();
            string text = SplitCamelCase(value ?? string.Empty);
            foreach (char c in text)
            {
                if (char.IsLetterOrDigit(c))
                {
                    current.Append(char.ToLowerInvariant(c));
                }
                else if (current.Length > 0)
                {
                    tokens.Add(current.ToString());
                    current.Length = 0;
                }
            }
            if (current.Length > 0)
            {
                tokens.Add(current.ToString());
            }
            tokens.Sort(StringComparer.Ordinal);
            return string.Join(" ", tokens.ToArray());
        }

        private static string SplitCamelCase(string value)
        {
            StringBuilder sb = new StringBuilder(value.Length + 8);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (i > 0 && char.IsUpper(c) && char.IsLower(value[i - 1]))
                {
                    sb.Append(' ');
                }
                sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>Fichier "Nom AP = nom d'asset ou ID numérique", une correspondance par ligne, # pour commenter.</summary>
        private static void LoadOverrides()
        {
            if (s_Overrides != null)
            {
                return;
            }
            s_Overrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string path = OverridesPath;
            try
            {
                if (!File.Exists(path))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllText(path,
                        "# Correspondances manuelles : Nom de l'objet Archipelago = nom d'asset du jeu (ou ID numérique)\n" +
                        "# Les noms d'asset et IDs sont listés par le dump (touche F8 en jeu, fichier dump_items.txt).\n" +
                        "# Exemple :\n" +
                        "# Pretend Carrot = FakeCarrot\n");
                    return;
                }
                foreach (string raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#"))
                    {
                        continue;
                    }
                    int sep = line.IndexOf('=');
                    if (sep <= 0)
                    {
                        continue;
                    }
                    s_Overrides[line.Substring(0, sep).Trim()] = line.Substring(sep + 1).Trim();
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Lecture de " + path + " impossible : " + e);
            }
        }
    }
}

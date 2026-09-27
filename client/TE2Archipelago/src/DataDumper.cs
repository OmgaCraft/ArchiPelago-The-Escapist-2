using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TE2Archipelago.Data;
using TE2Archipelago.Patches;
using UnityEngine;

namespace TE2Archipelago
{
    /// <summary>
    /// Outil de recherche (touche F8) : écrit la liste des objets, recettes et bureaux de la prison courante.
    /// Sert à compléter les tables (item_overrides.txt, nombre de bureaux, évasions) à partir du vrai jeu.
    /// </summary>
    public static class DataDumper
    {
        public static void DumpAll()
        {
            try
            {
                string items = DumpItems();
                string recipes = DumpRecipes();
                string desks = DumpDesks();
                GameBridge.ShowChat("Dump écrit : " + Path.GetFileName(items) + ", " + Path.GetFileName(recipes) + (desks != null ? ", " + Path.GetFileName(desks) : string.Empty));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Dump impossible : " + e);
            }
        }

        private static string DumpItems()
        {
            List<ItemData> all = ItemResolver.AllItemData();
            all.Sort((a, b) => a.m_ItemDataID.CompareTo(b.m_ItemDataID));
            StringBuilder sb = new StringBuilder();
            sb.Append("# id\tasset\tlocalization_tag\tenglish_name\tcontraband\tprison_mask\n");
            foreach (ItemData data in all)
            {
                sb.Append(data.m_ItemDataID).Append('\t')
                  .Append(data.name).Append('\t')
                  .Append(data.m_ItemLocalizationTag).Append('\t')
                  .Append(GameBridge.GetItemEnglishName(data)).Append('\t')
                  .Append(data.m_bIsContraband ? "yes" : "no").Append('\t')
                  .Append((int)data.m_PrisonMask).Append('\n');
            }
            sb.Append("\n# Résolution des noms Archipelago\n");
            foreach (string blueprint in TE2Data.AllBlueprints)
            {
                ItemData resolved = ItemResolver.Resolve(blueprint);
                sb.Append(blueprint).Append(" -> ").Append(resolved != null ? resolved.name + " (" + resolved.m_ItemDataID + ")" : "INTROUVABLE").Append('\n');
            }
            return Write("dump_items.txt", sb.ToString());
        }

        private static string DumpRecipes()
        {
            CraftManager manager = CraftManager.GetInstance();
            StringBuilder sb = new StringBuilder();
            if (manager == null || manager.GetAllRecipes() == null)
            {
                sb.Append("# CraftManager indisponible : lancez le dump depuis une prison.\n");
                return Write("dump_recipes.txt", sb.ToString());
            }
            sb.Append("# product_id\tproduct\tintellect\thidden\tingredients\tlocked_by_ap\n");
            foreach (CraftManager.Recipe recipe in manager.GetAllRecipes())
            {
                if (recipe == null || recipe.m_Product == null)
                {
                    continue;
                }
                List<string> ingredients = new List<string>();
                foreach (ItemData ingredient in recipe.m_Ingredients)
                {
                    if (ingredient != null)
                    {
                        ingredients.Add(GameBridge.GetItemEnglishName(ingredient));
                    }
                }
                sb.Append(recipe.m_Product.m_ItemDataID).Append('\t')
                  .Append(GameBridge.GetItemEnglishName(recipe.m_Product)).Append('\t')
                  .Append(recipe.m_Intellect).Append('\t')
                  .Append(recipe.m_bHidden ? "yes" : "no").Append('\t')
                  .Append(string.Join(" + ", ingredients.ToArray())).Append('\t')
                  .Append(Plugin.State.IsRecipeLocked(recipe) ? "LOCKED" : string.Empty).Append('\n');
            }
            return Write("dump_recipes.txt", sb.ToString());
        }

        private static string DumpDesks()
        {
            if (!GameBridge.IsInLevel)
            {
                return null;
            }
            DeskTracker.Reset();
            List<DeskInteraction> desks = DeskTracker.OrderedDesks();
            LevelScript.PRISON_ENUM prison = GameBridge.CurrentPrison;
            PrisonInfo info = TE2Data.GetPrison(prison);
            StringBuilder sb = new StringBuilder();
            sb.Append("# Prison : ").Append(prison).Append(info != null ? " (" + info.ApName + ", APWorld attend " + info.DeskCount + " bureaux)" : string.Empty).Append('\n');
            sb.Append("# index\tx\ty\tz\towner\tname_override\tgameobject\n");
            for (int i = 0; i < desks.Count; i++)
            {
                DeskInteraction desk = desks[i];
                Vector3 p = desk.transform.position;
                Character owner = desk.GetOwner();
                string ownerName = owner != null && owner.m_CharacterCustomisation != null ? owner.m_CharacterCustomisation.m_DisplayName : "-";
                sb.Append(i + 1).Append('\t')
                  .Append(p.x.ToString("0.00")).Append('\t').Append(p.y.ToString("0.00")).Append('\t').Append(p.z.ToString("0.00")).Append('\t')
                  .Append(ownerName).Append('\t')
                  .Append(string.IsNullOrEmpty(desk.m_DeskNameOverrideTag) ? "-" : desk.m_DeskNameOverrideTag).Append('\t')
                  .Append(desk.gameObject.name).Append('\n');
            }
            return Write("dump_desks_" + prison + ".txt", sb.ToString());
        }

        private static string Write(string fileName, string content)
        {
            string path = Path.Combine(Plugin.DataDirectory, fileName);
            Directory.CreateDirectory(Plugin.DataDirectory);
            File.WriteAllText(path, content);
            Plugin.Log.LogInfo("Dump : " + path);
            return path;
        }
    }
}

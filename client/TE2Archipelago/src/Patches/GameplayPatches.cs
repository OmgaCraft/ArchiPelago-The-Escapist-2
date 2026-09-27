using System;
using System.Collections.Generic;
using HarmonyLib;
using TE2Archipelago.Data;
using UnityEngine;

namespace TE2Archipelago.Patches
{
    /// <summary>
    /// Stats : seuls les gains issus de l'entraînement (salle de sport, bibliothèque) sont interceptés.
    /// Ils font avancer la progression virtuelle (checks) et sont plafonnés par les objets Progressive.
    /// </summary>
    public static class StatPatches
    {
        private static int s_TrainingDepth;
        private static int s_ProgrammaticDepth;

        /// <summary>Encadre un changement de stat voulu par le mod (non intercepté).</summary>
        public sealed class ProgrammaticChange : IDisposable
        {
            public ProgrammaticChange()
            {
                s_ProgrammaticDepth++;
            }

            public void Dispose()
            {
                s_ProgrammaticDepth--;
            }
        }

        [HarmonyPatch(typeof(GymInteraction), nameof(GymInteraction.UpdateInteraction))]
        internal static class GymScope
        {
            private static void Prefix() { s_TrainingDepth++; }
            private static Exception Finalizer(Exception __exception) { s_TrainingDepth--; return __exception; }
        }

        [HarmonyPatch(typeof(StudyInteraction), nameof(StudyInteraction.UpdateInteraction))]
        internal static class StudyScope
        {
            private static void Prefix() { s_TrainingDepth++; }
            private static Exception Finalizer(Exception __exception) { s_TrainingDepth--; return __exception; }
        }

        private static void Filter(CharacterStats stats, ApStat stat, ref float amount, float current)
        {
            if (s_TrainingDepth == 0 || s_ProgrammaticDepth > 0 || amount <= 0f)
            {
                return;
            }
            Player local = GameBridge.LocalPlayer;
            if (local == null || !ReferenceEquals(local.m_CharacterStats, stats))
            {
                return;
            }
            amount = Plugin.State.OnTraining(stat, amount, current);
        }

        [HarmonyPatch(typeof(CharacterStats), nameof(CharacterStats.IncreaseStrengthRPC))]
        internal static class StrengthPatch
        {
            private static void Prefix(CharacterStats __instance, ref float amount) { Filter(__instance, ApStat.Strength, ref amount, __instance.Strength); }
        }

        [HarmonyPatch(typeof(CharacterStats), nameof(CharacterStats.IncreaseCardioRPC))]
        internal static class CardioPatch
        {
            private static void Prefix(CharacterStats __instance, ref float amount) { Filter(__instance, ApStat.Stamina, ref amount, __instance.Cardio); }
        }

        [HarmonyPatch(typeof(CharacterStats), nameof(CharacterStats.IncreaseIntellectRPC))]
        internal static class IntellectPatch
        {
            private static void Prefix(CharacterStats __instance, ref float amount) { Filter(__instance, ApStat.Intellect, ref amount, __instance.Intellect); }
        }
    }

    /// <summary>
    /// Plans : une recette dont le produit est un plan Archipelago non reçu ne peut pas être fabriquée.
    /// Trois verrous : affichage (grisé), identification de la recette, validation finale du craft.
    /// </summary>
    public static class CraftingPatches
    {
        private static bool s_InCraftClick;
        private static readonly Dictionary<int, float> s_LastWarning = new Dictionary<int, float>();

        private static bool IsLocked(CraftManager manager, int recipeIndex)
        {
            List<CraftManager.Recipe> recipes = manager.GetCurrentRecipes();
            return recipes != null && recipeIndex >= 0 && recipeIndex < recipes.Count && Plugin.State.IsRecipeLocked(recipes[recipeIndex]);
        }

        private static void WarnLocked(CraftManager.Recipe recipe)
        {
            int id = recipe.m_Product.m_ItemDataID;
            float last;
            if (s_LastWarning.TryGetValue(id, out last) && Time.realtimeSinceStartup - last < 5f)
            {
                return;
            }
            s_LastWarning[id] = Time.realtimeSinceStartup;
            GameBridge.ShowChat(GameBridge.Colored("Plan verrouillé : " + GameBridge.GetItemEnglishName(recipe.m_Product) + " (à recevoir via Archipelago)", GameBridge.ColorWarn));
        }

        [HarmonyPatch(typeof(CraftManager), nameof(CraftManager.HasItemsForRecipe), new[] { typeof(int), typeof(ItemContainer), typeof(int[]), typeof(bool) },
            new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Ref, ArgumentType.Normal })]
        internal static class HasItemsForRecipeContainerPatch
        {
            private static void Postfix(CraftManager __instance, int recipeIndex, ref bool __result)
            {
                if (__result && IsLocked(__instance, recipeIndex))
                {
                    __result = false;
                }
            }
        }

        [HarmonyPatch(typeof(CraftManager), nameof(CraftManager.HasItemsForRecipe), new[] { typeof(int), typeof(ItemData[]), typeof(int[]), typeof(bool) },
            new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Ref, ArgumentType.Normal })]
        internal static class HasItemsForRecipeItemsPatch
        {
            private static void Postfix(CraftManager __instance, int recipeIndex, ref bool __result)
            {
                if (__result && IsLocked(__instance, recipeIndex))
                {
                    __result = false;
                }
            }
        }

        [HarmonyPatch(typeof(CraftManager), nameof(CraftManager.GetRecipeIDFromItems))]
        internal static class RecipeIdPatch
        {
            private static void Postfix(CraftManager __instance, ref int __result)
            {
                if (__result < 0 || !IsLocked(__instance, __result))
                {
                    return;
                }
                if (s_InCraftClick)
                {
                    WarnLocked(__instance.GetCurrentRecipes()[__result]);
                }
                __result = -1;
            }
        }

        [HarmonyPatch(typeof(CraftingMenu), nameof(CraftingMenu.OnCraftClicked))]
        internal static class CraftClickScope
        {
            private static void Prefix() { s_InCraftClick = true; }
            private static Exception Finalizer(Exception __exception) { s_InCraftClick = false; return __exception; }
        }

        /// <summary>Dernier verrou, côté "serveur" (hôte) : refuse le craft.</summary>
        [HarmonyPatch(typeof(CraftManager), nameof(CraftManager.GetCraftingIndiciesForRecipe))]
        internal static class CraftValidationPatch
        {
            private static bool Prefix(CraftManager.Recipe recipe, ref bool __result)
            {
                if (!Plugin.State.IsRecipeLocked(recipe))
                {
                    return true;
                }
                WarnLocked(recipe);
                __result = false;
                return false;
            }
        }
    }

    /// <summary>Menu Campagne : une prison Archipelago non débloquée ne peut pas être lancée.</summary>
    [HarmonyPatch(typeof(CampaignFrontendMenu), "UpdateLockStatus")]
    internal static class CampaignLockPatch
    {
        private static void Postfix(CampaignFrontendMenu __instance)
        {
            if (!Plugin.State.HasSlot || __instance.m_PlaylistCarousel == null || __instance.m_PlaylistCarousel.m_Options == null
                || __instance.m_PlaylistCarousel.m_Options.Count == 0)
            {
                return;
            }
            PlaylistData selected = __instance.m_PlaylistCarousel.GetSelectedItem();
            if (selected == null || selected.m_Prisons == null || selected.m_Prisons.Count == 0 || selected.m_Prisons[0].m_PrisonData == null
                || selected.m_Prisons[0].m_PrisonData.m_LevelInfo == null)
            {
                return;
            }
            LevelScript.PRISON_ENUM prisonEnum = selected.m_Prisons[0].m_PrisonData.m_LevelInfo.m_PrisonEnum;
            PrisonInfo prison = TE2Data.GetPrison(prisonEnum);
            if (prison == null)
            {
                return;
            }
            bool locked = !Plugin.State.IsPrisonAllowed(prisonEnum);
            if (__instance.m_ContinueButtonController != null) __instance.m_ContinueButtonController.isLocked = locked;
            if (__instance.m_NewGameButtonController != null) __instance.m_NewGameButtonController.isLocked = locked;
            if (__instance.m_LoadButtonController != null) __instance.m_LoadButtonController.isLocked = locked;
            if (__instance.m_KeysRequiredText != null)
            {
                __instance.m_KeysRequiredText.gameObject.SetActive(locked);
                if (locked)
                {
                    __instance.m_KeysRequiredText.text = Plugin.State.IsPrisonEnabled(prison)
                        ? "Archipelago : " + prison.UnlockItem + " requis"
                        : "Archipelago : prison absente de ce seed";
                }
            }
        }
    }
}

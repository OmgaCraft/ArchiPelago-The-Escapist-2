using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TE2Archipelago.Data;
using UnityEngine;

namespace TE2Archipelago.Patches
{
    /// <summary>Évasion : EscapePrisonFunctionality.RPC_EscapePrison est appelé une fois par évasion réussie.</summary>
    [HarmonyPatch(typeof(EscapePrisonFunctionality), "RPC_EscapePrison")]
    internal static class EscapePatch
    {
        private static void Prefix(bool ___m_bEscapeInProgress, EscapeMethod escapeMethod)
        {
            if (___m_bEscapeInProgress)
            {
                return;
            }
            LevelScript.PRISON_ENUM prison = GameBridge.CurrentPrison;
            Plugin.Log.LogInfo("Évasion détectée : prison=" + prison + " méthode=" + escapeMethod + " (" + (int)escapeMethod + ")");
            if (!Plugin.State.CanSendChecksHere())
            {
                return;
            }
            string location = TE2Data.GetEscapeLocation(prison, escapeMethod);
            if (location == null)
            {
                GameBridge.ShowChat(GameBridge.Colored("Évasion non reconnue (" + prison + " / " + escapeMethod + ") : merci de la signaler.", GameBridge.ColorWarn));
                return;
            }
            Plugin.State.SendLocation(location);
            GameBridge.ShowChat(GameBridge.Colored(location, GameBridge.ColorGood) + " — objectif : " + Plugin.State.LastGoalProgress.Describe());
        }
    }

    /// <summary>
    /// Numérotation stable des bureaux d'une prison : tri par position dans le niveau
    /// (les bureaux sont des objets fixes, leur propriétaire change d'une partie à l'autre).
    /// </summary>
    public static class DeskTracker
    {
        private static Dictionary<int, int> s_IndexByInstance;
        private static List<DeskInteraction> s_Ordered;

        public static void Reset()
        {
            s_IndexByInstance = null;
            s_Ordered = null;
        }

        public static List<DeskInteraction> OrderedDesks()
        {
            if (s_Ordered == null)
            {
                Build();
            }
            return s_Ordered;
        }

        public static int GetIndex(DeskInteraction desk)
        {
            if (s_IndexByInstance == null)
            {
                Build();
            }
            int index;
            return s_IndexByInstance.TryGetValue(desk.GetInstanceID(), out index) ? index : -1;
        }

        private static void Build()
        {
            s_Ordered = new List<DeskInteraction>();
            // FindObjectsOfTypeAll inclut les bureaux désactivés (zones cachées, étages masqués) ;
            // scene.IsValid() écarte les prefabs chargés en mémoire qui ne font pas partie du niveau.
            foreach (UnityEngine.Object obj in Resources.FindObjectsOfTypeAll(typeof(DeskInteraction)))
            {
                DeskInteraction desk = obj as DeskInteraction;
                if (desk != null && desk.gameObject.scene.IsValid() && desk.m_MenuToOpen == DeskInteraction.InventoryMenus.Desk)
                {
                    s_Ordered.Add(desk);
                }
            }
            s_Ordered.Sort(CompareByPosition);
            s_IndexByInstance = new Dictionary<int, int>();
            for (int i = 0; i < s_Ordered.Count; i++)
            {
                s_IndexByInstance[s_Ordered[i].GetInstanceID()] = i + 1;
            }
            PrisonInfo prison = TE2Data.GetPrison(GameBridge.CurrentPrison);
            if (prison != null && prison.DeskCount != s_Ordered.Count)
            {
                Plugin.Log.LogWarning(prison.ApName + " : " + s_Ordered.Count + " bureaux trouvés, l'APWorld en attend " + prison.DeskCount + ".");
            }
        }

        private static int CompareByPosition(DeskInteraction a, DeskInteraction b)
        {
            Vector3 pa = a.transform.position;
            Vector3 pb = b.transform.position;
            int c = Mathf.RoundToInt(pa.z * 10f).CompareTo(Mathf.RoundToInt(pb.z * 10f));
            if (c != 0) return c;
            c = Mathf.RoundToInt(pa.y * 10f).CompareTo(Mathf.RoundToInt(pb.y * 10f));
            if (c != 0) return -c; // de haut en bas
            return Mathf.RoundToInt(pa.x * 10f).CompareTo(Mathf.RoundToInt(pb.x * 10f));
        }
    }

    /// <summary>Bureau : check à la première ouverture de chaque bureau par le joueur.</summary>
    [HarmonyPatch(typeof(DeskInteraction), "TryOpenDesk")]
    internal static class DeskOpenPatch
    {
        private static void Postfix(DeskInteraction __instance, Character ___m_interactingCharacter)
        {
            if (!GameBridge.IsLocalPlayer(___m_interactingCharacter) || __instance.m_MenuToOpen != DeskInteraction.InventoryMenus.Desk)
            {
                return;
            }
            PrisonInfo prison = TE2Data.GetPrison(GameBridge.CurrentPrison);
            int index = DeskTracker.GetIndex(__instance);
            if (prison == null || index <= 0 || index > prison.DeskCount || !Plugin.State.HasSlot)
            {
                return;
            }
            bool newCheck = Plugin.State.CanSendChecksHere() && !DeskGuide.IsDeskChecked(prison, index);
            if (newCheck)
            {
                Plugin.State.SendLocation(prison.DeskLocation(index));
            }
            DeskGuide.OnDeskOpened(index, newCheck);
        }
    }

    /// <summary>Métier : check quand le quota de la journée est atteint par le joueur.</summary>
    [HarmonyPatch(typeof(JobsManager), "RPC_IncrementQuotaAchieved")]
    internal static class JobQuotaPatch
    {
        private static readonly MethodInfo GetJobFromType = AccessTools.Method(typeof(JobsManager), "GetJobFromType");

        private static void Postfix(JobsManager __instance, int jobType)
        {
            BaseJob job = GetJobFromType.Invoke(__instance, new object[] { (JobType)jobType }) as BaseJob;
            if (job == null || !GameBridge.IsLocalPlayer(job.Employee) || job.QuotaAchieved < job.QuotaTarget)
            {
                return;
            }
            string location;
            if (!TE2Data.JobLocations.TryGetValue((JobType)jobType, out location))
            {
                Plugin.Log.LogInfo("Quota atteint pour un métier sans location : " + (JobType)jobType);
                return;
            }
            if (Plugin.State.CanSendChecksHere())
            {
                Plugin.State.SendLocation(location);
            }
        }
    }

    /// <summary>DeathLink : le joueur local est assommé.</summary>
    [HarmonyPatch(typeof(Player), nameof(Player.SetIsKnockedOut))]
    internal static class KnockOutPatch
    {
        private static void Postfix(Player __instance, bool knockedOut)
        {
            if (knockedOut && GameBridge.IsInLevel && GameBridge.IsLocalPlayer(__instance))
            {
                Plugin.State.OnLocalPlayerKnockedOut();
            }
        }
    }
}

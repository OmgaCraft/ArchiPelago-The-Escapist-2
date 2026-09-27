using System;
using System.Collections.Generic;
using TE2Archipelago.Data;
using TE2Archipelago.Patches;
using UnityEngine;

namespace TE2Archipelago
{
    /// <summary>
    /// Guide vers un bureau Archipelago : flèche d'objectif du jeu (ArrowManager, comme pour les quêtes)
    /// et ligne d'information en haut de l'écran (distance, direction, étage).
    /// </summary>
    public static class DeskGuide
    {
        private static int s_TargetIndex;
        private static bool s_NearestMode;
        private static int s_ArrowId = -1;
        private static string s_Status = string.Empty;
        private static float s_NextRefresh;

        public static bool IsActive
        {
            get { return s_TargetIndex > 0; }
        }

        public static string Status
        {
            get { return s_Status; }
        }

        /// <summary>Guide vers le bureau numéro <paramref name="deskIndex"/> de la prison actuelle.</summary>
        public static void GuideTo(int deskIndex)
        {
            s_NearestMode = false;
            Start(deskIndex);
        }

        /// <summary>Guide vers le bureau non visité le plus proche (puis le suivant, automatiquement).</summary>
        public static void GuideToNearestUnchecked()
        {
            s_NearestMode = true;
            int nearest = FindNearestUnchecked();
            if (nearest <= 0)
            {
                Stop();
                GameBridge.ShowChat(GameBridge.Colored("Tous les bureaux de cette prison sont déjà visités.", GameBridge.ColorGood));
                return;
            }
            Start(nearest);
        }

        public static void Stop()
        {
            CancelArrow();
            s_TargetIndex = 0;
            s_NearestMode = false;
            s_Status = string.Empty;
        }

        /// <summary>Appelé à l'ouverture d'un bureau par le joueur.</summary>
        public static void OnDeskOpened(int deskIndex, bool newCheck)
        {
            PrisonInfo prison = TE2Data.GetPrison(GameBridge.CurrentPrison);
            if (prison != null && deskIndex > 0)
            {
                GameBridge.ShowChat("Bureau " + deskIndex + (newCheck ? GameBridge.Colored(" : check envoyé", GameBridge.ColorGood) : " : déjà visité"));
            }
            if (deskIndex != s_TargetIndex)
            {
                return;
            }
            if (s_NearestMode)
            {
                GuideToNearestUnchecked();
            }
            else
            {
                Stop();
            }
        }

        public static void OnLevelChanged()
        {
            s_ArrowId = -1;
            s_TargetIndex = 0;
            s_NearestMode = false;
            s_Status = string.Empty;
        }

        public static void Update()
        {
            if (!IsActive || Time.realtimeSinceStartup < s_NextRefresh)
            {
                return;
            }
            s_NextRefresh = Time.realtimeSinceStartup + 0.2f;
            if (!GameBridge.IsInLevel)
            {
                OnLevelChanged();
                return;
            }
            DeskInteraction desk = GetDesk(s_TargetIndex);
            Player player = GameBridge.LocalPlayer;
            if (desk == null || player == null)
            {
                s_Status = string.Empty;
                return;
            }
            s_Status = Describe(s_TargetIndex, desk, player);
        }

        private static void Start(int deskIndex)
        {
            PrisonInfo prison = TE2Data.GetPrison(GameBridge.CurrentPrison);
            DeskInteraction desk = GetDesk(deskIndex);
            Player player = GameBridge.LocalPlayer;
            if (!GameBridge.IsInLevel || prison == null || desk == null || player == null)
            {
                GameBridge.ShowChat(GameBridge.Colored("Bureau " + deskIndex + " introuvable ici (" + DeskTracker.OrderedDesks().Count + " bureaux dans cette prison).", GameBridge.ColorWarn));
                return;
            }
            CancelArrow();
            s_TargetIndex = deskIndex;
            ArrowManager arrows = ArrowManager.GetInstance();
            FloorManager floors = FloorManager.GetInstance();
            if (arrows != null && player.m_NetView != null)
            {
                Vector3 target = desk.transform.position;
                int floorIndex = floors != null ? floors.FindFloorIndexAtZ(target.z) : -1;
                s_ArrowId = arrows.SetArrowTargetRPC(player.m_NetView, ArrowManager.ArrowType.ObjectiveArrow, target, -1, true, floorIndex);
            }
            s_NextRefresh = 0f;
            Update();
            string state = IsDeskChecked(prison, deskIndex) ? " (déjà visité)" : string.Empty;
            GameBridge.ShowChat("Guide vers le bureau " + deskIndex + state + " : " + s_Status);
        }

        private static void CancelArrow()
        {
            Player player = GameBridge.LocalPlayer;
            if (s_ArrowId >= 0 && ArrowManager.GetInstance() != null && player != null && player.m_NetView != null)
            {
                try
                {
                    ArrowManager.GetInstance().CancelArrow(player.m_NetView, s_ArrowId);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("Flèche de guidage : " + e.Message);
                }
            }
            s_ArrowId = -1;
        }

        private static DeskInteraction GetDesk(int deskIndex)
        {
            List<DeskInteraction> desks = DeskTracker.OrderedDesks();
            return deskIndex >= 1 && deskIndex <= desks.Count ? desks[deskIndex - 1] : null;
        }

        public static bool IsDeskChecked(PrisonInfo prison, int deskIndex)
        {
            ApClient client = Plugin.Client;
            if (!client.IsConnected)
            {
                return false;
            }
            long id = client.GetLocationId(prison.DeskLocation(deskIndex));
            return id < 0 || client.IsLocationChecked(id);
        }

        private static int FindNearestUnchecked()
        {
            PrisonInfo prison = TE2Data.GetPrison(GameBridge.CurrentPrison);
            Player player = GameBridge.LocalPlayer;
            if (prison == null || player == null || !GameBridge.IsInLevel)
            {
                return 0;
            }
            List<DeskInteraction> desks = DeskTracker.OrderedDesks();
            Vector3 from = player.transform.position;
            int best = 0;
            float bestScore = float.MaxValue;
            for (int i = 0; i < desks.Count && i < prison.DeskCount; i++)
            {
                if (desks[i] == null || IsDeskChecked(prison, i + 1))
                {
                    continue;
                }
                Vector3 to = desks[i].transform.position;
                // Changer d'étage coûte cher : on préfère finir l'étage en cours.
                float score = Vector2.Distance(new Vector2(from.x, from.y), new Vector2(to.x, to.y)) + Mathf.Abs(to.z - from.z) * 8f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i + 1;
                }
            }
            return best;
        }

        private static string Describe(int deskIndex, DeskInteraction desk, Player player)
        {
            Vector3 to = desk.transform.position;
            Vector3 from = player.transform.position;
            float dx = to.x - from.x;
            float dy = to.y - from.y;
            int distance = Mathf.RoundToInt(Mathf.Sqrt(dx * dx + dy * dy));

            FloorManager floors = FloorManager.GetInstance();
            FloorManager.Floor targetFloor = floors != null ? floors.FindFloorAtZ(to.z) : null;
            FloorManager.Floor playerFloor = player.CurrentFloor;
            bool sameFloor = targetFloor == null || targetFloor == playerFloor;

            string where = distance <= 1 ? "juste ici" : distance + " cases " + Direction(dx, dy);
            string floor = sameFloor
                ? "même étage"
                : "étage : " + FloorName(targetFloor) + " (tu es : " + FloorName(playerFloor) + ")";
            return "Bureau " + deskIndex + " — " + where + " — " + floor;
        }

        private static string Direction(float dx, float dy)
        {
            string[] names = { "à l'est", "au nord-est", "au nord", "au nord-ouest", "à l'ouest", "au sud-ouest", "au sud", "au sud-est" };
            float angle = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            int sector = Mathf.RoundToInt(angle / 45f);
            sector = ((sector % 8) + 8) % 8;
            return names[sector];
        }

        private static string FloorName(FloorManager.Floor floor)
        {
            if (floor == null)
            {
                return "?";
            }
            string localized;
            if (Localization.Get("Text.MapFloorname." + floor.m_FloorType + floor.m_FloorUINumber, out localized) && !string.IsNullOrEmpty(localized))
            {
                return localized;
            }
            return floor.m_FloorName;
        }
    }
}

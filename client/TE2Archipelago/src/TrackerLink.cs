using System;
using Archipelago.MultiClient.Net;
using TE2Archipelago.Data;
using UnityEngine;

namespace TE2Archipelago
{
    /// <summary>
    /// Publie la prison et l'étage du joueur dans le stockage de données Archipelago, pour que le PopTracker ouvre tout seul
    /// le bon plan. Clé : "te2_position_[équipe]_[slot]" ; valeur : "[clé slot_data de la prison]|[étage du jeu]", ou "menu".
    /// </summary>
    public static class TrackerLink
    {
        private const float Interval = 0.3f;
        private const string Menu = "menu";

        private static ArchipelagoSession s_Session;
        private static string s_Published;
        private static float s_NextCheck;

        public static void Update()
        {
            if (Time.realtimeSinceStartup < s_NextCheck)
            {
                return;
            }
            s_NextCheck = Time.realtimeSinceStartup + Interval;

            ApClient client = Plugin.Client;
            if (!client.IsConnected)
            {
                s_Session = null;
                return;
            }
            if (!ReferenceEquals(s_Session, client.Session))
            {
                s_Session = client.Session; // nouvelle connexion : tout renvoyer
                s_Published = null;
            }
            string position = CurrentPosition();
            if (position == null || position == s_Published)
            {
                return;
            }
            s_Published = position;
            try
            {
                s_Session.DataStorage["te2_position_" + s_Session.ConnectionInfo.Team + "_" + client.SlotNumber] = position;
            }
            catch (Exception e)
            {
                // Purement visuel : un échec ne doit jamais gêner la partie.
                Plugin.Log.LogWarning("Suivi du tracker : " + e.Message);
            }
        }

        /// <summary>Position à publier, ou null quand elle n'est pas encore connue (chargement, joueur pas encore placé).</summary>
        private static string CurrentPosition()
        {
            if (!GameBridge.IsInLevel)
            {
                return Menu;
            }
            PrisonInfo prison = TE2Data.GetPrison(GameBridge.CurrentPrison);
            if (prison == null)
            {
                return Menu;
            }
            Player player = GameBridge.LocalPlayer;
            FloorManager.Floor floor = player != null ? player.CurrentFloor : null;
            return floor != null ? prison.SlotDataKey + "|" + floor.m_FloorName : null;
        }
    }
}

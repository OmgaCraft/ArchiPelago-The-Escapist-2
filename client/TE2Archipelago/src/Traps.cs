using System;
using System.Collections.Generic;
using TE2Archipelago.Data;
using UnityEngine;

namespace TE2Archipelago
{
    /// <summary>Effets des pièges reçus. Appelés uniquement quand le joueur est dans une prison.</summary>
    public static class Traps
    {
        public static void Apply(string trapName)
        {
            Player player = GameBridge.LocalPlayer;
            if (player == null)
            {
                return;
            }
            try
            {
                switch (trapName)
                {
                    case TE2Data.TrapMaxHeat:
                        player.m_CharacterStats.SetHeat(100f);
                        break;
                    case TE2Data.TrapLockdown:
                        if (SolitaryManager.GetInstance() != null)
                        {
                            SolitaryManager.GetInstance().TriggerLockdown();
                        }
                        break;
                    case TE2Data.TrapButterfingers:
                        player.DropEquipedItem(player.transform.position);
                        break;
                    case TE2Data.TrapCellSearch:
                        SendGuardToPlayerDesk(player);
                        break;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Piège " + trapName + " : " + e);
            }
        }

        /// <summary>Même mécanique que la fouille de l'appel : un garde va inspecter le bureau du joueur.</summary>
        private static void SendGuardToPlayerDesk(Player player)
        {
            List<DeskInteraction> desks = DeskInteraction.GetPlayerDesks();
            DeskInteraction playerDesk = null;
            if (desks != null)
            {
                foreach (DeskInteraction desk in desks)
                {
                    if (desk != null && ReferenceEquals(desk.GetOwner(), player))
                    {
                        playerDesk = desk;
                        break;
                    }
                }
            }
            DeskEventManager events = playerDesk != null ? playerDesk.GetComponent<DeskEventManager>() : null;
            if (events == null)
            {
                player.m_CharacterStats.IncreaseHeat(50f);
                return;
            }
            AICharacter_Guard closest = null;
            float bestDistance = float.MaxValue;
            foreach (AICharacter_Guard guard in UnityEngine.Object.FindObjectsOfType<AICharacter_Guard>())
            {
                if (guard == null || !guard.isActiveAndEnabled)
                {
                    continue;
                }
                float distance = (guard.transform.position - playerDesk.transform.position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    closest = guard;
                }
            }
            if (closest == null)
            {
                player.m_CharacterStats.IncreaseHeat(50f);
                return;
            }
            closest.AddEvent(events.GetInvestigateObjectEvent());
        }
    }
}

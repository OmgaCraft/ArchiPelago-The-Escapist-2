using System;
using System.Collections.Generic;
using UnityEngine;

namespace TE2Archipelago
{
    /// <summary>Accès centralisé à l'état du jeu (tout doit être appelé sur le thread principal Unity).</summary>
    public static class GameBridge
    {
        public const string ColorAp = "C98BFF";
        public const string ColorItem = "7FD4FF";
        public const string ColorGood = "7CFF7C";
        public const string ColorWarn = "FFB347";

        public static bool IsInLevel
        {
            get
            {
                GlobalStart gs = GlobalStart.GetInstance();
                return gs != null && gs.GetMode() == GlobalStart.GLOBALSTART_MODE.IN_LEVEL && LevelScript.GetInstance() != null;
            }
        }

        public static LevelScript.PRISON_ENUM CurrentPrison
        {
            get
            {
                PrisonData.LevelInfo info = LevelScript.GetCurrentLevelInfo();
                return info != null ? info.m_PrisonEnum : LevelScript.PRISON_ENUM.Unassigned;
            }
        }

        /// <summary>Les checks ne comptent qu'en solo / coop, jamais en Versus.</summary>
        public static bool IsArchipelagoGameMode
        {
            get
            {
                ConfigManager config = ConfigManager.GetInstance();
                return config == null || config.gameType != PrisonConfig.ConfigType.Versus;
            }
        }

        public static Player LocalPlayer
        {
            get
            {
                Gamer gamer = Gamer.GetPrimaryGamer();
                return gamer != null ? gamer.m_PlayerObject : null;
            }
        }

        public static bool IsLocalPlayer(Character character)
        {
            if (character == null)
            {
                return false;
            }
            Player local = LocalPlayer;
            return local != null && ReferenceEquals(local, character);
        }

        public static string Colored(string text, string hexColor)
        {
            return "<color=#" + hexColor + ">" + text + "</color>";
        }

        /// <summary>Affiche un message dans le fil de discussion en jeu (et le journal BepInEx).</summary>
        public static void ShowChat(string message)
        {
            Plugin.Log.LogInfo("[Chat] " + StripTags(message));
            Plugin.Instance.PushOverlayMessage(message);
            HUDMenuFlow hud = HUDMenuFlow.Instance;
            if (hud == null || hud.m_PlayersHUDData == null)
            {
                return;
            }
            string line = Colored("[AP] ", ColorAp) + message;
            for (int i = 0; i < hud.m_PlayersHUDData.Count; i++)
            {
                HUDMenuFlow.PlayerHUDData data = hud.m_PlayersHUDData[i];
                if (data != null && data.m_PlayerBindingID != CameraManager.PlayerBindingID.CM_PBID_UNSET && data.m_ChatFeedHUD != null)
                {
                    data.m_ChatFeedHUD.AddFeedMessage(line);
                }
            }
        }

        public static string StripTags(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }
            System.Text.StringBuilder sb = new System.Text.StringBuilder(text.Length);
            bool inTag = false;
            foreach (char c in text)
            {
                if (c == '<') inTag = true;
                else if (c == '>') inTag = false;
                else if (!inTag) sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>
        /// Crée un objet du jeu et le place dans l'inventaire du joueur, sinon dans son bureau.
        /// onDone(true) si l'objet a été livré.
        /// </summary>
        public static void GiveItem(ItemData data, Action<bool> onDone)
        {
            Player player = LocalPlayer;
            ItemManager manager = ItemManager.GetInstance();
            if (player == null || manager == null || data == null || player.m_NetView == null)
            {
                onDone(false);
                return;
            }
            ItemContainer target = null;
            if (player.m_ItemContainer != null && !player.m_ItemContainer.IsVisibleFull())
            {
                target = player.m_ItemContainer;
            }
            else
            {
                ItemContainer desk = GetPlayerDeskContainer(player);
                if (desk != null && !desk.IsVisibleFull())
                {
                    target = desk;
                }
            }
            if (target == null)
            {
                onDone(false);
                return;
            }
            int requestId = -1;
            manager.AssignItemRPC(player.m_NetView.viewID, data.m_ItemDataID, (item, eventId) =>
            {
                bool ok = false;
                try
                {
                    if (item != null)
                    {
                        ok = target.AddItemRPC(item);
                        if (!ok)
                        {
                            ItemManager.GetInstance().RequestReleaseItem(item);
                        }
                    }
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError("Livraison de " + data.name + " impossible : " + e);
                }
                onDone(ok);
            }, ref requestId);
        }

        public static ItemContainer GetPlayerDeskContainer(Player player)
        {
            List<DeskInteraction> desks = DeskInteraction.GetPlayerDesks();
            if (desks == null)
            {
                return null;
            }
            foreach (DeskInteraction desk in desks)
            {
                if (desk != null && ReferenceEquals(desk.GetOwner(), player))
                {
                    return desk.m_LinkedItemContainer;
                }
            }
            return null;
        }

        /// <summary>Nom anglais d'un objet (indépendant de la langue du jeu), sinon le nom localisé.</summary>
        public static string GetItemEnglishName(ItemData data)
        {
            if (data == null)
            {
                return string.Empty;
            }
            string localized;
            if (Localization.Get(data.m_ItemLocalizationTag, out localized, Localization.GameSupportedLanguages.English) && !string.IsNullOrEmpty(localized))
            {
                return localized;
            }
            if (Localization.Get(data.m_ItemLocalizationTag, out localized) && !string.IsNullOrEmpty(localized))
            {
                return localized;
            }
            return data.name;
        }
    }
}

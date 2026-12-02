using System;
using System.Collections.Generic;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.Models;
using TE2Archipelago.Data;
using UnityEngine;

namespace TE2Archipelago
{
    /// <summary>
    /// Règles Archipelago appliquées au jeu : prisons débloquées, plans, stats, livraisons, checks, objectif.
    /// Toutes les méthodes s'exécutent sur le thread principal.
    /// </summary>
    public sealed class ApState
    {
        private readonly HashSet<string> m_ReceivedUnlocks = new HashSet<string>();
        private readonly HashSet<string> m_ReceivedBlueprints = new HashSet<string>();
        private readonly HashSet<string> m_LockableBlueprints = new HashSet<string>();
        private readonly HashSet<int> m_LockedProductIds = new HashSet<int>();
        private bool m_LockedProductsDirty = true;

        private int m_ProgStrength;
        private int m_ProgStamina;
        private int m_ProgIntellect;

        private bool m_Delivering;
        private float m_NextDeliveryTime;
        private bool m_WarnedInventoryFull;
        private float m_NextSaveTime;
        private bool m_SaveDirty;

        public float IgnoreKnockoutUntil;

        private ApClient Client
        {
            get { return Plugin.Client; }
        }

        private SlotSave Save
        {
            get { return Client.Save; }
        }

        /// <summary>Vrai tant qu'aucune partie Archipelago n'a été chargée : le jeu reste vanilla.</summary>
        public bool HasSlot
        {
            get { return Client.Save != null; }
        }

        // ------------------------------------------------------------------ connexion / objets

        public void OnConnected()
        {
            m_LockableBlueprints.Clear();
            List<string> fromSlotData = Client.GetSlotDataStringList("blueprints");
            IEnumerable<string> lockable = fromSlotData ?? (IEnumerable<string>)TE2Data.AllBlueprints;
            foreach (string blueprint in lockable)
            {
                m_LockableBlueprints.Add(blueprint);
            }
            if (fromSlotData == null)
            {
                Plugin.Log.LogInfo("slot_data sans clé \"blueprints\" : tous les plans connus sont verrouillés jusqu'à leur réception.");
            }

            int before = Save.ProcessedItemCount;
            SyncReceivedItems();
            int received = Save.ProcessedItemCount - before;
            if (before > 0 && received > 0)
            {
                GameBridge.ShowChat(received + " objet(s) reçu(s) pendant votre absence.");
            }

            FlushPendingChecks();
            EvaluateStatLocations();
            EvaluateGoal();
        }

        public void SyncReceivedItems()
        {
            if (!Client.IsConnected || Save == null)
            {
                return;
            }
            ItemInfo[] items = CopyReceivedItems();

            m_ReceivedUnlocks.Clear();
            m_ReceivedBlueprints.Clear();
            m_ProgStrength = m_ProgStamina = m_ProgIntellect = 0;
            foreach (ItemInfo item in items)
            {
                string name = item.ItemName;
                if (name == null) continue;
                if (TE2Data.GetPrisonByUnlockItem(name) != null) m_ReceivedUnlocks.Add(name);
                else if (name.StartsWith(TE2Data.BlueprintPrefix)) m_ReceivedBlueprints.Add(name);
                else if (name == TE2Data.ProgressiveStrength) m_ProgStrength++;
                else if (name == TE2Data.ProgressiveStamina) m_ProgStamina++;
                else if (name == TE2Data.ProgressiveIntellect) m_ProgIntellect++;
            }

            if (items.Length > Save.ProcessedItemCount)
            {
                for (int i = Save.ProcessedItemCount; i < items.Length; i++)
                {
                    string name = items[i].ItemName ?? string.Empty;
                    string sender = PlayerName(items[i]);
                    if (IsConsumable(name))
                    {
                        Save.PendingDeliveries.Add(new SlotSave.PendingDelivery { ItemName = name, Sender = sender });
                    }
                    else
                    {
                        PrisonInfo prison = TE2Data.GetPrisonByUnlockItem(name);
                        if (prison != null)
                        {
                            GameBridge.ShowChat(GameBridge.Colored("Prison débloquée : " + prison.ApName, GameBridge.ColorGood));
                        }
                    }
                }
                Save.ProcessedItemCount = items.Length;
                Save.Save();
            }

            m_LockedProductsDirty = true;
            ApplyStatsToPlayer();
        }

        private ItemInfo[] CopyReceivedItems()
        {
            try
            {
                List<ItemInfo> list = new List<ItemInfo>(Client.Session.Items.AllItemsReceived);
                return list.ToArray();
            }
            catch (InvalidOperationException)
            {
                // Collection modifiée par le thread réseau : un nouvel événement relancera la synchro.
                return new ItemInfo[0];
            }
        }

        private static bool IsConsumable(string itemName)
        {
            return TE2Data.GetPrisonByUnlockItem(itemName) == null
                && !itemName.StartsWith(TE2Data.BlueprintPrefix)
                && itemName != TE2Data.ProgressiveStrength
                && itemName != TE2Data.ProgressiveStamina
                && itemName != TE2Data.ProgressiveIntellect;
        }

        private string PlayerName(ItemInfo item)
        {
            try
            {
                return item.Player != null ? item.Player.Name : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        public void OnServerMessage(LogMessage message)
        {
            ItemSendLogMessage itemMessage = message as ItemSendLogMessage;
            if (itemMessage != null && !itemMessage.IsRelatedToActivePlayer)
            {
                return;
            }
            GameBridge.ShowChat(message.ToString());
        }

        // ------------------------------------------------------------------ prisons

        public bool IsPrisonEnabled(PrisonInfo prison)
        {
            // Un seed sans la clé (APWorld antérieur) : les prisons DLC sont absentes, les autres présentes.
            return Client.GetSlotDataInt(prison.SlotDataKey, prison.Dlc ? 0 : 1) != 0;
        }

        /// <summary>Le joueur a-t-il le droit de lancer cette prison ? (vrai hors Archipelago)</summary>
        public bool IsPrisonAllowed(LevelScript.PRISON_ENUM prisonEnum)
        {
            if (!HasSlot)
            {
                return true;
            }
            PrisonInfo prison = TE2Data.GetPrison(prisonEnum);
            if (prison == null)
            {
                return true;
            }
            return IsPrisonEnabled(prison) && m_ReceivedUnlocks.Contains(prison.UnlockItem);
        }

        /// <summary>Les checks ne partent que depuis une prison Archipelago débloquée.</summary>
        public bool CanSendChecksHere()
        {
            if (!HasSlot || !GameBridge.IsInLevel || !GameBridge.IsArchipelagoGameMode)
            {
                return false;
            }
            PrisonInfo prison = TE2Data.GetPrison(GameBridge.CurrentPrison);
            return prison != null && IsPrisonAllowed(prison.GameEnum);
        }

        // ------------------------------------------------------------------ plans (recettes)

        public bool IsRecipeLocked(CraftManager.Recipe recipe)
        {
            if (!HasSlot || recipe == null || recipe.m_Product == null)
            {
                return false;
            }
            if (m_LockedProductsDirty)
            {
                RebuildLockedProducts();
            }
            return m_LockedProductIds.Contains(recipe.m_Product.m_ItemDataID);
        }

        private void RebuildLockedProducts()
        {
            if (ItemResolver.AllItemData().Count == 0)
            {
                return; // objets du jeu pas encore chargés : on garde le cache "sale"
            }
            m_LockedProductIds.Clear();
            foreach (string blueprint in m_LockableBlueprints)
            {
                if (m_ReceivedBlueprints.Contains(blueprint))
                {
                    continue;
                }
                ItemData product = ItemResolver.Resolve(blueprint);
                if (product != null)
                {
                    m_LockedProductIds.Add(product.m_ItemDataID);
                }
            }
            m_LockedProductsDirty = false;
        }

        public void MarkRecipesDirty()
        {
            m_LockedProductsDirty = true;
        }

        // ------------------------------------------------------------------ stats

        private int StepFor(ApStat stat)
        {
            switch (stat)
            {
                case ApStat.Strength: return Client.GetSlotDataInt("strength_step", 10);
                case ApStat.Stamina: return Client.GetSlotDataInt("stamina_step", 10);
                default: return Client.GetSlotDataInt("intellect_step", 10);
            }
        }

        private int ProgressiveCount(ApStat stat)
        {
            switch (stat)
            {
                case ApStat.Strength: return m_ProgStrength;
                case ApStat.Stamina: return m_ProgStamina;
                default: return m_ProgIntellect;
            }
        }

        /// <summary>Progression d'entraînement (celle qui déclenche les checks), même au-delà du plafond.</summary>
        public float TrainedValue(ApStat stat)
        {
            return Save != null ? GetTrained(stat) : StatRules.BaseStat;
        }

        /// <summary>Valeur que la stat du jeu doit avoir : progression limitée par le plafond.</summary>
        public float RealValue(ApStat stat)
        {
            return Save != null ? TargetValue(stat) : StatRules.BaseStat;
        }

        public float GetCap(ApStat stat)
        {
            return StatRules.Cap(StepFor(stat), ProgressiveCount(stat));
        }

        private float GetTrained(ApStat stat)
        {
            switch (stat)
            {
                case ApStat.Strength: return Save.TrainedStrength;
                case ApStat.Stamina: return Save.TrainedStamina;
                default: return Save.TrainedIntellect;
            }
        }

        private void SetTrained(ApStat stat, float value)
        {
            value = Mathf.Min(value, StatRules.MaxStat);
            switch (stat)
            {
                case ApStat.Strength: Save.TrainedStrength = value; break;
                case ApStat.Stamina: Save.TrainedStamina = value; break;
                default: Save.TrainedIntellect = value; break;
            }
            m_SaveDirty = true;
        }

        /// <summary>Valeur que la stat réelle doit avoir : l'entraînement accumulé, limité par le plafond.</summary>
        private float TargetValue(ApStat stat)
        {
            int step = StepFor(stat);
            if (step <= 0)
            {
                return StatRules.MaxStat;
            }
            return Mathf.Min(GetCap(stat), GetTrained(stat));
        }

        /// <summary>
        /// Appelé à chaque répétition d'entraînement (salle de sport / bibliothèque).
        /// Retourne le gain réellement appliqué à la stat du jeu.
        /// </summary>
        public float OnTraining(ApStat stat, float gain, float currentValue)
        {
            if (!HasSlot)
            {
                return gain;
            }
            if (gain > 0f && CanSendChecksHere() && !TE2Data.GetPrison(GameBridge.CurrentPrison).IsTransport)
            {
                SetTrained(stat, GetTrained(stat) + gain);
                SendLocations(StatRules.ReachedLocations(stat, StepFor(stat), GetTrained(stat)));
            }
            float target = TargetValue(stat);
            return Mathf.Max(0f, Mathf.Min(gain, target - currentValue));
        }

        public void EvaluateStatLocations()
        {
            if (!HasSlot)
            {
                return;
            }
            foreach (ApStat stat in new[] { ApStat.Strength, ApStat.Stamina, ApStat.Intellect })
            {
                SendLocations(StatRules.ReachedLocations(stat, StepFor(stat), GetTrained(stat)));
            }
        }

        /// <summary>Aligne les stats du joueur sur (entraînement, plafond Archipelago).</summary>
        public void ApplyStatsToPlayer()
        {
            if (!HasSlot || !GameBridge.IsInLevel)
            {
                return;
            }
            Player player = GameBridge.LocalPlayer;
            if (player == null || player.m_CharacterStats == null)
            {
                return;
            }
            CharacterStats stats = player.m_CharacterStats;
            using (new Patches.StatPatches.ProgrammaticChange())
            {
                AdjustStat(ApStat.Strength, stats.Strength, stats.IncreaseStrengthRPC);
                AdjustStat(ApStat.Stamina, stats.Cardio, stats.IncreaseCardioRPC);
                AdjustStat(ApStat.Intellect, stats.Intellect, stats.IncreaseIntellectRPC);
            }
        }

        private void AdjustStat(ApStat stat, float current, Action<float> increase)
        {
            float target = TargetValue(stat);
            if (Mathf.Abs(target - current) >= 0.5f)
            {
                increase(target - current);
            }
        }

        // ------------------------------------------------------------------ checks

        public void SendLocation(string locationName)
        {
            SendLocations(new[] { locationName });
        }

        public void SendLocations(IEnumerable<string> locationNames)
        {
            if (!HasSlot)
            {
                return;
            }
            List<long> ids = new List<long>();
            foreach (string name in locationNames)
            {
                if (!Client.IsConnected)
                {
                    if (!Save.PendingChecks.Contains(name))
                    {
                        Save.PendingChecks.Add(name);
                        m_SaveDirty = true;
                    }
                    continue;
                }
                long id = Client.GetLocationId(name);
                if (id < 0)
                {
                    Plugin.Log.LogDebug("Location absente de ce slot : " + name);
                    continue;
                }
                if (!Client.IsLocationChecked(id) && !ids.Contains(id))
                {
                    ids.Add(id);
                    Plugin.Log.LogInfo("Check : " + name);
                }
            }
            if (ids.Count > 0)
            {
                Client.CompleteLocations(ids);
                EvaluateGoal(ids);
            }
        }

        private void FlushPendingChecks()
        {
            if (Save.PendingChecks.Count == 0)
            {
                return;
            }
            List<string> pending = new List<string>(Save.PendingChecks);
            Save.PendingChecks.Clear();
            SendLocations(pending);
            Save.Save();
        }

        public enum GoalType
        {
            UniqueEscapes = 0,
            DifferentPrisons = 1,
            CompletePrisons = 2,
        }

        public struct GoalProgress
        {
            public GoalType Type;
            public int Current;
            public int Required;

            public string Describe()
            {
                switch (Type)
                {
                    case GoalType.DifferentPrisons: return Current + "/" + Required + " prison(s) quittée(s)";
                    case GoalType.CompletePrisons: return Current + "/" + Required + " prison(s) complétée(s)";
                    default: return Current + "/" + Required + " évasion(s) unique(s)";
                }
            }
        }

        /// <summary>
        /// Progression vers l'objectif choisi dans le YAML (option goal de l'APWorld).
        /// Les évasions de la partie sont lues dans la liste des locations du slot : les évasions
        /// multijoueur n'y figurent que si l'option est activée, elles comptent donc automatiquement.
        /// </summary>
        public GoalProgress ComputeGoalProgress(ICollection<long> justChecked = null)
        {
            GoalProgress progress = new GoalProgress
            {
                Type = (GoalType)Client.GetSlotDataInt("goal", 0),
            };
            progress.Required = progress.Type == GoalType.UniqueEscapes
                ? Client.GetSlotDataInt("unique_escapes_required", 1)
                : Client.GetSlotDataInt("prisons_required", 1);
            if (!Client.IsConnected)
            {
                return progress;
            }

            Dictionary<string, int> escapesPerPrison = new Dictionary<string, int>();
            Dictionary<string, int> checkedPerPrison = new Dictionary<string, int>();
            ICollection<long> checkedIds = Client.Session.Locations.AllLocationsChecked;
            int uniqueEscapes = 0;
            foreach (long id in Client.Session.Locations.AllLocations)
            {
                string name = Client.Session.Locations.GetLocationNameFromId(id, TE2Data.GameName);
                if (!TE2Data.IsEscapeLocation(name))
                {
                    continue;
                }
                string prison = TE2Data.GetEscapePrisonName(name);
                int count;
                escapesPerPrison.TryGetValue(prison, out count);
                escapesPerPrison[prison] = count + 1;
                if (checkedIds.Contains(id) || (justChecked != null && justChecked.Contains(id)))
                {
                    uniqueEscapes++;
                    checkedPerPrison.TryGetValue(prison, out count);
                    checkedPerPrison[prison] = count + 1;
                }
            }

            switch (progress.Type)
            {
                case GoalType.DifferentPrisons:
                    progress.Current = checkedPerPrison.Count;
                    break;
                case GoalType.CompletePrisons:
                    foreach (KeyValuePair<string, int> prison in checkedPerPrison)
                    {
                        if (prison.Value >= escapesPerPrison[prison.Key])
                        {
                            progress.Current++;
                        }
                    }
                    break;
                default:
                    progress.Current = uniqueEscapes;
                    break;
            }
            return progress;
        }

        /// <summary>Dernière progression calculée (affichée dans la fenêtre F10).</summary>
        public GoalProgress LastGoalProgress { get; private set; }

        public void EvaluateGoal(ICollection<long> justChecked = null)
        {
            if (!Client.IsConnected || Save == null)
            {
                return;
            }
            GoalProgress progress = ComputeGoalProgress(justChecked);
            LastGoalProgress = progress;
            RefreshPrisonSummaries(justChecked);
            if (!Save.GoalSent && progress.Current >= progress.Required)
            {
                Client.SendGoal();
                Save.GoalSent = true;
                Save.Save();
                GameBridge.ShowChat(GameBridge.Colored("Objectif atteint : " + progress.Describe() + " !", GameBridge.ColorGood));
            }
        }

        /// <summary>Une prison de la partie avec ses évasions (faites ou non), pour l'affichage.</summary>
        public sealed class PrisonSummary
        {
            public PrisonInfo Prison;
            public readonly List<KeyValuePair<string, bool>> Escapes = new List<KeyValuePair<string, bool>>();

            public int Done
            {
                get
                {
                    int count = 0;
                    foreach (KeyValuePair<string, bool> escape in Escapes)
                    {
                        if (escape.Value) count++;
                    }
                    return count;
                }
            }

            /// <summary>S'être évadé au moins une fois de cette prison (n'importe quelle évasion).</summary>
            public bool Escaped
            {
                get { return Done > 0; }
            }
        }

        public List<PrisonSummary> PrisonSummaries { get; private set; }

        public int PrisonsEscapedCount
        {
            get
            {
                int count = 0;
                if (PrisonSummaries != null)
                {
                    foreach (PrisonSummary summary in PrisonSummaries)
                    {
                        if (summary.Escaped) count++;
                    }
                }
                return count;
            }
        }

        private void RefreshPrisonSummaries(ICollection<long> justChecked)
        {
            List<PrisonSummary> list = new List<PrisonSummary>();
            Dictionary<string, PrisonSummary> byName = new Dictionary<string, PrisonSummary>();
            foreach (PrisonInfo prison in TE2Data.Prisons)
            {
                if (IsPrisonEnabled(prison))
                {
                    PrisonSummary summary = new PrisonSummary { Prison = prison };
                    list.Add(summary);
                    byName[prison.ApName] = summary;
                }
            }
            List<long> ids = new List<long>(Client.Session.Locations.AllLocations);
            ids.Sort();
            ICollection<long> checkedIds = Client.Session.Locations.AllLocationsChecked;
            foreach (long id in ids)
            {
                string name = Client.Session.Locations.GetLocationNameFromId(id, TE2Data.GameName);
                if (!TE2Data.IsEscapeLocation(name))
                {
                    continue;
                }
                PrisonSummary summary;
                if (byName.TryGetValue(TE2Data.GetEscapePrisonName(name), out summary))
                {
                    bool done = checkedIds.Contains(id) || (justChecked != null && justChecked.Contains(id));
                    summary.Escapes.Add(new KeyValuePair<string, bool>(TE2Data.GetEscapeShortName(name), done));
                }
            }
            PrisonSummaries = list;
        }

        // ------------------------------------------------------------------ livraisons

        public void Update()
        {
            if (!HasSlot)
            {
                return;
            }
            if (m_SaveDirty && Time.realtimeSinceStartup >= m_NextSaveTime)
            {
                m_SaveDirty = false;
                m_NextSaveTime = Time.realtimeSinceStartup + 5f;
                Save.Save();
            }
            if (m_Delivering || Save.PendingDeliveries.Count == 0 || Time.realtimeSinceStartup < m_NextDeliveryTime)
            {
                return;
            }
            if (!GameBridge.IsInLevel || GameBridge.LocalPlayer == null || !GameBridge.IsArchipelagoGameMode)
            {
                return;
            }
            DeliverNext();
        }

        private void DeliverNext()
        {
            SlotSave.PendingDelivery next = Save.PendingDeliveries[0];
            string from = string.IsNullOrEmpty(next.Sender) ? string.Empty : " (de " + next.Sender + ")";

            if (TE2Data.IsTrap(next.ItemName))
            {
                FinishDelivery();
                Traps.Apply(next.ItemName);
                GameBridge.ShowChat(GameBridge.Colored("Piège : " + next.ItemName + from, GameBridge.ColorWarn));
                return;
            }

            ItemData data = ItemResolver.Resolve(next.ItemName);
            if (data == null)
            {
                FinishDelivery();
                if (next.ItemName == "Coins" && GameBridge.LocalPlayer.m_CharacterStats != null)
                {
                    GameBridge.LocalPlayer.m_CharacterStats.IncreaseMoney(10f);
                    GameBridge.ShowChat("Reçu : 10$" + from);
                }
                else
                {
                    GameBridge.ShowChat(GameBridge.Colored("Objet inconnu du jeu, ignoré : " + next.ItemName, GameBridge.ColorWarn));
                }
                return;
            }

            m_Delivering = true;
            GameBridge.GiveItem(data, ok =>
            {
                m_Delivering = false;
                if (ok)
                {
                    m_WarnedInventoryFull = false;
                    FinishDelivery();
                    string prison = TE2Data.GetPrison(GameBridge.CurrentPrison) != null ? TE2Data.GetPrison(GameBridge.CurrentPrison).ApName : "prison";
                    GameBridge.ShowChat("Reçu : " + GameBridge.Colored(next.ItemName, GameBridge.ColorItem) + from + " → " + prison);
                }
                else
                {
                    m_NextDeliveryTime = Time.realtimeSinceStartup + 10f;
                    if (!m_WarnedInventoryFull)
                    {
                        m_WarnedInventoryFull = true;
                        GameBridge.ShowChat(GameBridge.Colored("Inventaire et bureau pleins : " + Save.PendingDeliveries.Count + " objet(s) en attente.", GameBridge.ColorWarn));
                    }
                }
            });
        }

        private void FinishDelivery()
        {
            Save.PendingDeliveries.RemoveAt(0);
            Save.Save();
            m_NextDeliveryTime = Time.realtimeSinceStartup + 0.5f;
        }

        // ------------------------------------------------------------------ niveau / DeathLink

        public void OnEnteredLevel()
        {
            ItemResolver.ClearCache();
            m_LockedProductsDirty = true;
            Patches.DeskTracker.Reset();
            DeskGuide.OnLevelChanged();
            ApplyStatsToPlayer();
            m_NextDeliveryTime = Time.realtimeSinceStartup + 3f;
            PrisonInfo prison = TE2Data.GetPrison(GameBridge.CurrentPrison);
            if (HasSlot && prison != null && !IsPrisonAllowed(prison.GameEnum))
            {
                GameBridge.ShowChat(GameBridge.Colored(prison.ApName + " n'est pas débloquée : aucun check ne sera envoyé ici.", GameBridge.ColorWarn));
            }
        }

        public void OnLocalPlayerKnockedOut()
        {
            if (!Client.IsConnected || !Client.DeathLinkEnabled || Time.realtimeSinceStartup < IgnoreKnockoutUntil)
            {
                return;
            }
            string prison = TE2Data.GetPrison(GameBridge.CurrentPrison) != null ? TE2Data.GetPrison(GameBridge.CurrentPrison).ApName : "prison";
            Client.SendDeathLink(Client.SlotName + " a été assommé à " + prison);
        }

        public void OnDeathLinkReceived(DeathLink link)
        {
            string cause = string.IsNullOrEmpty(link.Cause) ? link.Source + " est mort." : link.Cause;
            GameBridge.ShowChat(GameBridge.Colored("DeathLink : " + cause, GameBridge.ColorWarn));
            Player player = GameBridge.LocalPlayer;
            if (!GameBridge.IsInLevel || player == null || player.GetIsKnockedOut())
            {
                return;
            }
            IgnoreKnockoutUntil = Time.realtimeSinceStartup + 10f;
            player.DamageSelf(player, 1000f);
        }

        // ------------------------------------------------------------------ affichage

        public string DescribeStats()
        {
            if (!HasSlot)
            {
                return string.Empty;
            }
            return string.Format("Force {0:0}/{1:0}  Vitesse {2:0}/{3:0}  Intellect {4:0}/{5:0}",
                GetTrained(ApStat.Strength), GetCap(ApStat.Strength),
                GetTrained(ApStat.Stamina), GetCap(ApStat.Stamina),
                GetTrained(ApStat.Intellect), GetCap(ApStat.Intellect));
        }

        public int PendingDeliveryCount
        {
            get { return Save != null ? Save.PendingDeliveries.Count : 0; }
        }

        public IEnumerable<string> UnlockedPrisonNames()
        {
            foreach (PrisonInfo prison in TE2Data.Prisons)
            {
                if (m_ReceivedUnlocks.Contains(prison.UnlockItem) && IsPrisonEnabled(prison))
                {
                    yield return prison.ApName;
                }
            }
        }
    }
}

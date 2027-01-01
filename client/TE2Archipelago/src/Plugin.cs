using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace TE2Archipelago
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "fr.archipelago.te2";
        public const string PluginName = "The Escapists 2 Archipelago";
        public const string PluginVersion = "0.1.0";

        public static Plugin Instance { get; private set; }
        public static ManualLogSource Log { get; private set; }
        public static ApClient Client { get; private set; }
        public static ApState State { get; private set; }
        public static string DataDirectory { get; private set; }

        private static readonly object s_QueueLock = new object();
        private static readonly Queue<Action> s_MainThreadQueue = new Queue<Action>();

        private ConfigEntry<string> m_Server;
        private ConfigEntry<string> m_Slot;
        private ConfigEntry<string> m_Password;
        private ConfigEntry<bool> m_DeathLink;
        private ConfigEntry<bool> m_TrackerFollow;
        private ConfigEntry<bool> m_AutoConnect;
        private ConfigEntry<bool> m_VerifyCertificate;
        private ConfigEntry<KeyCode> m_WindowKey;
        private ConfigEntry<KeyCode> m_DumpKey;
        private ConfigEntry<KeyCode> m_GuideKey;
        private string m_GuideField = string.Empty;

        private bool m_ShowWindow = true;
        private Rect m_WindowRect = new Rect(20f, 60f, 380f, 10f);
        private string m_ServerField;
        private string m_SlotField;
        private string m_PasswordField;
        private string m_CommandField = string.Empty;
        private float m_ReapplyStatsAt = -1f;

        private readonly List<KeyValuePair<float, string>> m_Overlay = new List<KeyValuePair<float, string>>();

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            DataDirectory = Path.Combine(Paths.ConfigPath, "TE2Archipelago");
            Directory.CreateDirectory(DataDirectory);

            m_Server = Config.Bind("Connexion", "Serveur", "archipelago.gg:38281", "Adresse du serveur Archipelago (hôte:port).");
            m_Slot = Config.Bind("Connexion", "Slot", "Joueur1", "Nom du slot (champ name du YAML).");
            m_Password = Config.Bind("Connexion", "MotDePasse", string.Empty, "Mot de passe de la room (vide si aucun).");
            m_DeathLink = Config.Bind("Options", "DeathLink", false, "Être assommé envoie un DeathLink ; un DeathLink reçu vous assomme.");
            m_TrackerFollow = Config.Bind("Options", "SuiviTracker", true, "Publie la prison et l'étage actuels pour que le PopTracker affiche tout seul le bon plan.");
            m_AutoConnect = Config.Bind("Connexion", "ConnexionAuto", false, "Se connecter automatiquement au lancement du jeu avec les paramètres ci-dessus.");
            m_VerifyCertificate = Config.Bind("Connexion", "VerifierCertificat", true, "Vérifier le certificat TLS du serveur (à ne désactiver que pour un serveur privé avec certificat auto-signé).");
            Net.TlsRelay.LogInfo = message => Log.LogInfo(message);
            Net.TlsRelay.LogWarning = message => Log.LogWarning(message);
            m_WindowKey = Config.Bind("Touches", "FenetreArchipelago", KeyCode.F10, "Affiche/masque la fenêtre de connexion.");
            m_DumpKey = Config.Bind("Touches", "DumpDonnees", KeyCode.F8, "Écrit les listes d'objets, recettes et bureaux dans BepInEx/config/TE2Archipelago.");
            m_GuideKey = Config.Bind("Touches", "GuideBureau", KeyCode.F9, "Guide vers le bureau non visité le plus proche (appuyer de nouveau pour arrêter).");
            m_ServerField = m_Server.Value;
            m_SlotField = m_Slot.Value;
            m_PasswordField = m_Password.Value;

            Client = new ApClient();
            State = new ApState();

            GlobalStart.EnteredLevelEvent += OnEnteredLevel;
            Harmony harmony = new Harmony(PluginGuid);
            harmony.PatchAll(typeof(Plugin).Assembly);
            List<string> patched = new List<string>();
            foreach (System.Reflection.MethodBase method in harmony.GetPatchedMethods())
            {
                patched.Add(method.DeclaringType.Name + "." + method.Name);
            }
            Log.LogInfo(PluginName + " " + PluginVersion + " chargé. Méthodes patchées (" + patched.Count + ") : " + string.Join(", ", patched.ToArray()));

            if (m_AutoConnect.Value)
            {
                m_ShowWindow = false;
                Client.Connect(m_Server.Value, m_Slot.Value, m_Password.Value, m_DeathLink.Value, m_VerifyCertificate.Value);
            }
        }

        private void OnDestroy()
        {
            GlobalStart.EnteredLevelEvent -= OnEnteredLevel;
            Client.Disconnect();
        }

        private void OnEnteredLevel()
        {
            // L'événement part juste avant le passage en mode IN_LEVEL : on traite à la frame suivante.
            RunOnMainThread(() => State.OnEnteredLevel());
            // Les stats sauvegardées de la prison peuvent être restaurées juste après l'entrée dans le niveau.
            m_ReapplyStatsAt = Time.realtimeSinceStartup + 5f;
        }

        public static void RunOnMainThread(Action action)
        {
            lock (s_QueueLock)
            {
                s_MainThreadQueue.Enqueue(action);
            }
        }

        private void Update()
        {
            while (true)
            {
                Action action;
                lock (s_QueueLock)
                {
                    if (s_MainThreadQueue.Count == 0)
                    {
                        break;
                    }
                    action = s_MainThreadQueue.Dequeue();
                }
                try
                {
                    action();
                }
                catch (Exception e)
                {
                    Log.LogError(e);
                }
            }

            if (m_ReapplyStatsAt > 0f && Time.realtimeSinceStartup >= m_ReapplyStatsAt)
            {
                m_ReapplyStatsAt = -1f;
                State.ApplyStatsToPlayer();
            }

            try
            {
                State.Update();
            }
            catch (Exception e)
            {
                Log.LogError(e);
            }

            if (Input.GetKeyDown(m_WindowKey.Value))
            {
                m_ShowWindow = !m_ShowWindow;
            }
            if (Input.GetKeyDown(m_DumpKey.Value))
            {
                DataDumper.DumpAll();
            }
            if (Input.GetKeyDown(m_GuideKey.Value))
            {
                if (DeskGuide.IsActive)
                {
                    DeskGuide.Stop();
                    GameBridge.ShowChat("Guide arrêté.");
                }
                else
                {
                    DeskGuide.GuideToNearestUnchecked();
                }
            }
            DeskGuide.Update();
            if (m_TrackerFollow.Value)
            {
                TrackerLink.Update();
            }
        }

        public void PushOverlayMessage(string message)
        {
            m_Overlay.Add(new KeyValuePair<float, string>(Time.realtimeSinceStartup + 10f, message));
            if (m_Overlay.Count > 8)
            {
                m_Overlay.RemoveAt(0);
            }
        }

        private Vector2 m_PrisonScroll;

        private void OnGUI()
        {
            Ui.Build();
            DrawStatusLine();
            DrawGuideLine();
            if (!GameBridge.IsInLevel)
            {
                DrawOverlay();
            }
            if (m_ShowWindow)
            {
                m_WindowRect = GUILayout.Window(0x7E2A, m_WindowRect, DrawWindow, GUIContent.none, Ui.Window, GUILayout.Width(450f));
            }
        }

        private static void StatusPill(out string text, out Color color)
        {
            switch (Client.State)
            {
                case ApClient.ConnectionState.Connected:
                    text = "Connecté";
                    color = Ui.Good;
                    break;
                case ApClient.ConnectionState.Connecting:
                    text = "Connexion…";
                    color = Ui.Warn;
                    break;
                default:
                    text = "Déconnecté";
                    color = Ui.Bad;
                    break;
            }
        }

        private void DrawStatusLine()
        {
            string status;
            Color dot;
            StatusPill(out status, out dot);
            string label = Ui.Colored("●", dot) + " " + status;
            if (Client.IsConnected)
            {
                label += "  ·  " + Client.SlotName;
                if (State.PrisonSummaries != null && State.PrisonSummaries.Count > 0)
                {
                    label += "  ·  " + Ui.Colored("évadé de " + State.PrisonsEscapedCount + "/" + State.PrisonSummaries.Count, Ui.Good);
                }
            }
            label += "   " + Ui.Colored("[" + m_WindowKey.Value + "]", Ui.Muted);
            Vector2 size = Ui.Pill.CalcSize(new GUIContent(label));
            GUI.Box(new Rect(Screen.width - size.x - 28f, 8f, size.x + 20f, 28f), label, Ui.Pill);
        }

        private void DrawGuideLine()
        {
            if (!DeskGuide.IsActive || string.IsNullOrEmpty(DeskGuide.Status) || !GameBridge.IsInLevel)
            {
                return;
            }
            string text = DeskGuide.Status + "   " + Ui.Colored("[" + m_GuideKey.Value + " : arrêter]", Ui.Muted);
            Vector2 size = Ui.Banner.CalcSize(new GUIContent(text));
            GUI.Box(new Rect((Screen.width - size.x) / 2f - 14f, 46f, size.x + 28f, size.y + 10f), text, Ui.Banner);
        }

        private void DrawOverlay()
        {
            float now = Time.realtimeSinceStartup;
            m_Overlay.RemoveAll(entry => entry.Key < now);
            float y = Screen.height - 24f;
            for (int i = m_Overlay.Count - 1; i >= 0; i--)
            {
                string text = m_Overlay[i].Value;
                Vector2 size = Ui.Toast.CalcSize(new GUIContent(text));
                y -= size.y + 10f;
                GUI.Box(new Rect(20f, y, Mathf.Min(size.x + 24f, Screen.width - 40f), size.y + 8f), text, Ui.Toast);
                y -= 4f;
            }
        }

        private void DrawWindow(int id)
        {
            string status;
            Color dot;
            StatusPill(out status, out dot);
            GUILayout.BeginHorizontal();
            GUILayout.Label("ARCHIPELAGO", Ui.Title);
            GUILayout.Label(Ui.Colored("The Escapists 2", Ui.Muted), Ui.Label);
            GUILayout.FlexibleSpace();
            GUILayout.Label(Ui.Colored("●", dot) + " " + status, Ui.Label);
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);

            if (Client.IsConnected)
            {
                DrawGameSection();
            }
            else
            {
                DrawConnectionForm();
            }

            GUILayout.Space(4f);
            GUILayout.Label(Ui.Colored(m_GuideKey.Value + " guide des bureaux   ·   F8 relevé des données   ·   " + m_WindowKey.Value + " masquer", Ui.Muted), Ui.Small);
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 44f));
        }

        private void DrawConnectionForm()
        {
            bool busy = Client.State == ApClient.ConnectionState.Connecting;
            GUILayout.BeginVertical(Ui.CardBox);
            GUI.enabled = !busy;
            GUILayout.Label("SERVEUR", Ui.Heading);
            m_ServerField = GUILayout.TextField(m_ServerField ?? string.Empty, Ui.Field);
            GUILayout.Label("SLOT", Ui.Heading);
            m_SlotField = GUILayout.TextField(m_SlotField ?? string.Empty, Ui.Field);
            GUILayout.Label("MOT DE PASSE", Ui.Heading);
            m_PasswordField = GUILayout.PasswordField(m_PasswordField ?? string.Empty, '*', Ui.Field);
            GUILayout.Space(4f);
            string deathLink = m_DeathLink.Value ? Ui.Colored("DeathLink : activé", Ui.Good) : Ui.Colored("DeathLink : désactivé", Ui.Muted);
            if (GUILayout.Button(deathLink, Ui.Button))
            {
                m_DeathLink.Value = !m_DeathLink.Value;
            }
            GUI.enabled = true;
            GUILayout.EndVertical();

            GUI.enabled = !busy;
            if (GUILayout.Button(busy ? "Connexion…" : "Se connecter", Ui.ButtonPrimary))
            {
                m_Server.Value = m_ServerField;
                m_Slot.Value = m_SlotField;
                m_Password.Value = m_PasswordField;
                Client.Connect(m_ServerField, m_SlotField, m_PasswordField, m_DeathLink.Value, m_VerifyCertificate.Value);
            }
            GUI.enabled = true;
            if (!string.IsNullOrEmpty(Client.LastError))
            {
                GUILayout.Label(Ui.Colored("Erreur : " + Client.LastError, Ui.Bad), Ui.Small);
            }
        }

        private void DrawGameSection()
        {
            // Objectif
            ApState.GoalProgress goal = State.LastGoalProgress;
            GUILayout.BeginVertical(Ui.CardBox);
            GUILayout.Label("OBJECTIF", Ui.Heading);
            bool done = goal.Required > 0 && goal.Current >= goal.Required;
            Ui.Bar(goal.Required > 0 ? (float)goal.Current / goal.Required : 0f, goal.Describe(), done ? Ui.Good : Ui.AccentDark, 24f);
            GUILayout.EndVertical();

            // Prisons : états et évasions faites
            List<ApState.PrisonSummary> prisons = State.PrisonSummaries ?? new List<ApState.PrisonSummary>();
            GUILayout.BeginVertical(Ui.CardBox);
            GUILayout.Label("PRISONS  ·  ÉVADÉ DE " + State.PrisonsEscapedCount + " SUR " + prisons.Count, Ui.Heading);
            m_PrisonScroll = GUILayout.BeginScrollView(m_PrisonScroll, GUILayout.Height(Mathf.Min(prisons.Count * 50f + 6f, 260f)));
            foreach (ApState.PrisonSummary summary in prisons)
            {
                bool unlocked = State.IsPrisonAllowed(summary.Prison.GameEnum);
                Color color = summary.Escaped ? Ui.Good : unlocked ? Ui.Info : Ui.Muted;
                string state = summary.Escaped ? "Évadé" : unlocked ? "Débloquée" : "Verrouillée";
                GUILayout.BeginVertical(Ui.Row);
                GUILayout.BeginHorizontal();
                Ui.Swatch(color);
                GUILayout.Label(Ui.Colored(summary.Prison.ApName, unlocked || summary.Escaped ? Ui.Text : Ui.Muted), Ui.Label);
                GUILayout.FlexibleSpace();
                GUILayout.Label(Ui.Colored(state, color) + "   " + summary.Done + "/" + summary.Escapes.Count, Ui.Label);
                GUILayout.EndHorizontal();
                List<string> names = new List<string>();
                foreach (KeyValuePair<string, bool> escape in summary.Escapes)
                {
                    names.Add(escape.Value ? Ui.Colored("√ " + escape.Key, Ui.Good) : Ui.Colored(escape.Key, Ui.Muted));
                }
                GUILayout.Label(string.Join("  ·  ", names.ToArray()), Ui.Small);
                GUILayout.EndVertical();
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            // Stats
            GUILayout.BeginVertical(Ui.CardBox);
            GUILayout.Label("STATS  ·  actuelle / progression  ·  | = plafond", Ui.Heading);
            Ui.StatBar("Force", State.RealValue(ApStat.Strength), State.TrainedValue(ApStat.Strength), State.GetCap(ApStat.Strength), Ui.Bad);
            Ui.StatBar("Vitesse", State.RealValue(ApStat.Stamina), State.TrainedValue(ApStat.Stamina), State.GetCap(ApStat.Stamina), Ui.Warn);
            Ui.StatBar("Intellect", State.RealValue(ApStat.Intellect), State.TrainedValue(ApStat.Intellect), State.GetCap(ApStat.Intellect), Ui.Info);
            GUILayout.EndVertical();

            if (State.PendingDeliveryCount > 0)
            {
                GUILayout.Label(Ui.Colored(State.PendingDeliveryCount + " objet(s) en attente de livraison", Ui.Warn), Ui.Label);
            }

            if (GameBridge.IsInLevel)
            {
                GUILayout.BeginVertical(Ui.CardBox);
                GUILayout.Label("GUIDE DES BUREAUX", Ui.Heading);
                GUILayout.BeginHorizontal();
                m_GuideField = GUILayout.TextField(m_GuideField ?? string.Empty, Ui.Field, GUILayout.Width(56f));
                int deskNumber;
                if (GUILayout.Button("Guider", Ui.Button) && int.TryParse(m_GuideField, out deskNumber))
                {
                    DeskGuide.GuideTo(deskNumber);
                }
                if (GUILayout.Button("Plus proche", Ui.ButtonPrimary))
                {
                    DeskGuide.GuideToNearestUnchecked();
                }
                if (DeskGuide.IsActive && GUILayout.Button("Arrêter", Ui.Button))
                {
                    DeskGuide.Stop();
                }
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();
            }

            GUILayout.BeginHorizontal();
            m_CommandField = GUILayout.TextField(m_CommandField ?? string.Empty, Ui.Field);
            if (GUILayout.Button("Envoyer", Ui.Button, GUILayout.Width(90f)) && !string.IsNullOrEmpty(m_CommandField))
            {
                Client.Session.Say(m_CommandField);
                m_CommandField = string.Empty;
            }
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Se déconnecter", Ui.ButtonDanger))
            {
                Client.Disconnect();
            }
        }
    }
}

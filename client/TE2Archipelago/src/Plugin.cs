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
        }

        public void PushOverlayMessage(string message)
        {
            m_Overlay.Add(new KeyValuePair<float, string>(Time.realtimeSinceStartup + 10f, message));
            if (m_Overlay.Count > 8)
            {
                m_Overlay.RemoveAt(0);
            }
        }

        private void OnGUI()
        {
            DrawStatusLine();
            DrawGuideLine();
            if (!GameBridge.IsInLevel)
            {
                DrawOverlay();
            }
            if (m_ShowWindow)
            {
                m_WindowRect = GUILayout.Window(0x7E2A, m_WindowRect, DrawWindow, "Archipelago – The Escapists 2");
            }
        }

        private void DrawStatusLine()
        {
            string status;
            switch (Client.State)
            {
                case ApClient.ConnectionState.Connected: status = "AP : connecté (" + Client.SlotName + ")"; break;
                case ApClient.ConnectionState.Connecting: status = "AP : connexion…"; break;
                default: status = "AP : déconnecté"; break;
            }
            GUI.Label(new Rect(Screen.width - 330f, 5f, 320f, 22f), status + "  [" + m_WindowKey.Value + "]");
        }

        private void DrawGuideLine()
        {
            if (!DeskGuide.IsActive || string.IsNullOrEmpty(DeskGuide.Status) || !GameBridge.IsInLevel)
            {
                return;
            }
            string text = DeskGuide.Status + "   [" + m_GuideKey.Value + " : arrêter]";
            GUIStyle style = new GUIStyle(GUI.skin.box);
            style.fontSize = 16;
            style.alignment = TextAnchor.MiddleCenter;
            Vector2 size = style.CalcSize(new GUIContent(text));
            GUI.Box(new Rect((Screen.width - size.x) / 2f - 10f, 8f, size.x + 20f, size.y + 8f), text, style);
        }

        private void DrawOverlay()
        {
            float now = Time.realtimeSinceStartup;
            m_Overlay.RemoveAll(entry => entry.Key < now);
            float y = Screen.height - 30f - m_Overlay.Count * 22f;
            foreach (KeyValuePair<float, string> entry in m_Overlay)
            {
                GUI.Label(new Rect(20f, y, Screen.width - 40f, 22f), entry.Value);
                y += 22f;
            }
        }

        private void DrawWindow(int id)
        {
            bool connected = Client.IsConnected;
            GUI.enabled = !connected && Client.State != ApClient.ConnectionState.Connecting;
            GUILayout.Label("Serveur");
            m_ServerField = GUILayout.TextField(m_ServerField ?? string.Empty);
            GUILayout.Label("Slot");
            m_SlotField = GUILayout.TextField(m_SlotField ?? string.Empty);
            GUILayout.Label("Mot de passe");
            m_PasswordField = GUILayout.PasswordField(m_PasswordField ?? string.Empty, '*');
            m_DeathLink.Value = GUILayout.Toggle(m_DeathLink.Value, " DeathLink");
            GUI.enabled = true;

            if (!connected)
            {
                GUI.enabled = Client.State != ApClient.ConnectionState.Connecting;
                if (GUILayout.Button(Client.State == ApClient.ConnectionState.Connecting ? "Connexion…" : "Se connecter"))
                {
                    m_Server.Value = m_ServerField;
                    m_Slot.Value = m_SlotField;
                    m_Password.Value = m_PasswordField;
                    Client.Connect(m_ServerField, m_SlotField, m_PasswordField, m_DeathLink.Value, m_VerifyCertificate.Value);
                }
                GUI.enabled = true;
                if (!string.IsNullOrEmpty(Client.LastError))
                {
                    GUILayout.Label("Erreur : " + Client.LastError);
                }
            }
            else
            {
                GUILayout.Label("Objectif : " + State.LastGoalProgress.Describe());
                GUILayout.Label("Prisons : " + string.Join(", ", new List<string>(State.UnlockedPrisonNames()).ToArray()));
                GUILayout.Label(State.DescribeStats());
                if (State.PendingDeliveryCount > 0)
                {
                    GUILayout.Label(State.PendingDeliveryCount + " objet(s) en attente de livraison");
                }
                if (GameBridge.IsInLevel)
                {
                    GUILayout.Label("Guide des bureaux");
                    GUILayout.BeginHorizontal();
                    m_GuideField = GUILayout.TextField(m_GuideField ?? string.Empty, GUILayout.Width(50f));
                    int deskNumber;
                    if (GUILayout.Button("Guider") && int.TryParse(m_GuideField, out deskNumber))
                    {
                        DeskGuide.GuideTo(deskNumber);
                    }
                    if (GUILayout.Button("Plus proche (" + m_GuideKey.Value + ")"))
                    {
                        DeskGuide.GuideToNearestUnchecked();
                    }
                    if (DeskGuide.IsActive && GUILayout.Button("Arrêter"))
                    {
                        DeskGuide.Stop();
                    }
                    GUILayout.EndHorizontal();
                }
                GUILayout.BeginHorizontal();
                m_CommandField = GUILayout.TextField(m_CommandField ?? string.Empty);
                if (GUILayout.Button("Envoyer", GUILayout.Width(80f)) && !string.IsNullOrEmpty(m_CommandField))
                {
                    Client.Session.Say(m_CommandField);
                    m_CommandField = string.Empty;
                }
                GUILayout.EndHorizontal();
                if (GUILayout.Button("Se déconnecter"))
                {
                    Client.Disconnect();
                }
            }
            GUILayout.Label(m_GuideKey.Value + " : guide vers le bureau non visité le plus proche · F8 : dump des données");
            GUI.DragWindow();
        }
    }
}

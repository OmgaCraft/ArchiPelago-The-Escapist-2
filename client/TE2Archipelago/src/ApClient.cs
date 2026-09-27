using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using TE2Archipelago.Data;
using TE2Archipelago.Net;

namespace TE2Archipelago
{
    /// <summary>
    /// Connexion au serveur Archipelago. Les événements réseau arrivent sur un autre thread :
    /// tout ce qui touche au jeu est renvoyé sur le thread principal via Plugin.RunOnMainThread.
    /// </summary>
    public sealed class ApClient
    {
        public enum ConnectionState
        {
            Disconnected,
            Connecting,
            Connected,
        }

        public ConnectionState State { get; private set; }
        public string LastError { get; private set; }
        public ArchipelagoSession Session { get; private set; }
        public string SlotName { get; private set; }
        public int SlotNumber { get; private set; }
        public Dictionary<string, object> SlotData { get; private set; }
        public SlotSave Save { get; private set; }
        public bool DeathLinkEnabled { get; private set; }

        private DeathLinkService m_DeathLink;
        private volatile TlsRelay m_Relay;
        private readonly Dictionary<string, long> m_LocationIds = new Dictionary<string, long>();

        public bool IsConnected
        {
            get { return State == ConnectionState.Connected && Session != null; }
        }

        public void Connect(string server, string slot, string password, bool deathLink, bool verifyCertificate)
        {
            if (State == ConnectionState.Connecting)
            {
                return;
            }
            Disconnect();
            State = ConnectionState.Connecting;
            LastError = null;
            Thread thread = new Thread(() => ConnectWorker(server.Trim(), slot.Trim(), password, deathLink, verifyCertificate));
            thread.IsBackground = true;
            thread.Name = "TE2Archipelago-Connect";
            thread.Start();
        }

        private void ConnectWorker(string server, string slot, string password, bool deathLink, bool verifyCertificate)
        {
            try
            {
                ArchipelagoSession session = ArchipelagoSessionFactory.CreateSession(new Uri(ResolveEndpoint(server, verifyCertificate)));
                session.Items.ItemReceived += helper =>
                {
                    while (helper.Any())
                    {
                        helper.DequeueItem();
                    }
                    Plugin.RunOnMainThread(() => Plugin.State.SyncReceivedItems());
                };
                session.MessageLog.OnMessageReceived += message => Plugin.RunOnMainThread(() => Plugin.State.OnServerMessage(message));
                session.Socket.SocketClosed += reason => Plugin.RunOnMainThread(() => OnSocketClosed(session, reason));

                LoginResult result = session.TryConnectAndLogin(TE2Data.GameName, slot, ItemsHandlingFlags.AllItems, null, null, null,
                    string.IsNullOrEmpty(password) ? null : password, true);

                if (!result.Successful)
                {
                    DisposeRelay();
                    LoginFailure failure = (LoginFailure)result;
                    string errors = failure.Errors != null && failure.Errors.Length > 0 ? string.Join(" / ", failure.Errors) : "raison inconnue";
                    Plugin.RunOnMainThread(() =>
                    {
                        State = ConnectionState.Disconnected;
                        LastError = errors;
                        GameBridge.ShowChat(GameBridge.Colored("Connexion refusée : " + errors, GameBridge.ColorWarn));
                    });
                    return;
                }

                LoginSuccessful success = (LoginSuccessful)result;
                Plugin.RunOnMainThread(() => OnConnected(session, success, slot, deathLink));
            }
            catch (Exception e)
            {
                DisposeRelay();
                Plugin.RunOnMainThread(() =>
                {
                    State = ConnectionState.Disconnected;
                    LastError = e.Message;
                    Plugin.Log.LogError("Connexion impossible : " + e);
                    GameBridge.ShowChat(GameBridge.Colored("Connexion impossible : " + e.Message, GameBridge.ColorWarn));
                });
            }
        }

        private void OnConnected(ArchipelagoSession session, LoginSuccessful success, string slot, bool deathLink)
        {
            Session = session;
            SlotName = slot;
            SlotNumber = success.Slot;
            SlotData = success.SlotData ?? new Dictionary<string, object>();
            m_LocationIds.Clear();

            string seed = session.RoomState.Seed ?? "unknown";
            string file = "slot_" + SafeFileName(seed) + "_" + SafeFileName(slot) + ".txt";
            Save = SlotSave.Load(Path.Combine(Plugin.DataDirectory, file));

            // Option du client, ou option "death_link" du YAML si l'APWorld l'ajoute un jour au slot_data.
            DeathLinkEnabled = deathLink || GetSlotDataInt("death_link", 0) != 0;
            m_DeathLink = DeathLinkProvider.CreateDeathLinkService(session);
            m_DeathLink.OnDeathLinkReceived += link => Plugin.RunOnMainThread(() => Plugin.State.OnDeathLinkReceived(link));
            if (DeathLinkEnabled)
            {
                m_DeathLink.EnableDeathLink();
            }

            State = ConnectionState.Connected;
            Plugin.Log.LogInfo("Connecté en tant que " + slot + " (slot " + SlotNumber + ", seed " + seed + ")");
            GameBridge.ShowChat(GameBridge.Colored("Connecté à Archipelago en tant que " + slot, GameBridge.ColorGood));
            Plugin.State.OnConnected();
        }

        private void OnSocketClosed(ArchipelagoSession session, string reason)
        {
            if (!ReferenceEquals(session, Session))
            {
                return;
            }
            State = ConnectionState.Disconnected;
            LastError = string.IsNullOrEmpty(reason) ? "connexion fermée" : reason;
            GameBridge.ShowChat(GameBridge.Colored("Déconnecté d'Archipelago (" + LastError + ")", GameBridge.ColorWarn));
        }

        public void Disconnect()
        {
            ArchipelagoSession session = Session;
            Session = null;
            m_DeathLink = null;
            State = ConnectionState.Disconnected;
            if (session == null)
            {
                DisposeRelay();
                return;
            }
            try
            {
                Archipelago.MultiClient.Net.Helpers.ArchipelagoSocketHelper socket = session.Socket as Archipelago.MultiClient.Net.Helpers.ArchipelagoSocketHelper;
                if (socket != null)
                {
                    socket.DisconnectAsync();
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Erreur à la déconnexion : " + e.Message);
            }
            DisposeRelay();
        }

        private void DisposeRelay()
        {
            TlsRelay relay = m_Relay;
            m_Relay = null;
            if (relay != null)
            {
                relay.Dispose();
            }
        }

        /// <summary>
        /// Adresse websocket à donner à MultiClient. Le Mono du jeu ne sait pas faire TLS 1.2 : si le serveur parle TLS
        /// (archipelago.gg), on passe par un relais local BouncyCastle ; sinon (serveur local, ws://) connexion directe.
        /// Un certificat refusé est une erreur : jamais de repli silencieux vers une connexion non chiffrée.
        /// </summary>
        private string ResolveEndpoint(string server, bool verifyCertificate)
        {
            string scheme;
            string host;
            int port;
            ParseServer(server, out scheme, out host, out port);
            string direct = "ws://" + host + ":" + port;
            if (scheme == "ws")
            {
                return direct;
            }
            try
            {
                TlsRelay.Probe(host, port, verifyCertificate);
            }
            catch (TlsCertificateException)
            {
                throw;
            }
            catch (TimeoutException)
            {
                throw new Exception("serveur injoignable (" + host + ":" + port + ")");
            }
            catch (System.Net.Sockets.SocketException e)
            {
                throw new Exception("serveur injoignable (" + host + ":" + port + ") : " + e.Message);
            }
            catch (Exception e)
            {
                if (scheme == "wss")
                {
                    throw new Exception("le serveur n'accepte pas TLS : " + e.Message);
                }
                Plugin.Log.LogInfo("Pas de TLS sur " + host + ":" + port + ", connexion directe en ws://");
                return direct;
            }
            TlsRelay relay = new TlsRelay(host, port, verifyCertificate);
            relay.Start();
            m_Relay = relay;
            return relay.LocalUri;
        }

        private static void ParseServer(string server, out string scheme, out string host, out int port)
        {
            string rest = server.Trim();
            scheme = null;
            int schemeEnd = rest.IndexOf("://", StringComparison.Ordinal);
            if (schemeEnd >= 0)
            {
                scheme = rest.Substring(0, schemeEnd).ToLowerInvariant();
                rest = rest.Substring(schemeEnd + 3);
            }
            rest = rest.TrimEnd('/');
            port = 38281;
            host = rest;
            int colon = rest.LastIndexOf(':');
            int parsed;
            if (colon > 0 && int.TryParse(rest.Substring(colon + 1), out parsed))
            {
                port = parsed;
                host = rest.Substring(0, colon);
            }
        }

        /// <summary>ID de location dans cette partie, ou -1 si elle n'existe pas pour ce slot.</summary>
        public long GetLocationId(string locationName)
        {
            if (Session == null)
            {
                return -1;
            }
            long id;
            if (!m_LocationIds.TryGetValue(locationName, out id))
            {
                id = Session.Locations.GetLocationIdFromName(TE2Data.GameName, locationName);
                if (id >= 0 && !Session.Locations.AllLocations.Contains(id))
                {
                    id = -1;
                }
                m_LocationIds[locationName] = id;
            }
            return id;
        }

        public bool IsLocationChecked(long id)
        {
            return Session != null && Session.Locations.AllLocationsChecked.Contains(id);
        }

        public void CompleteLocations(List<long> ids)
        {
            if (Session == null || ids.Count == 0)
            {
                return;
            }
            Session.Locations.CompleteLocationChecks(ids.ToArray());
        }

        public void SendGoal()
        {
            if (Session != null)
            {
                Session.SetGoalAchieved();
            }
        }

        public void SendDeathLink(string cause)
        {
            if (m_DeathLink != null && DeathLinkEnabled)
            {
                m_DeathLink.SendDeathLink(new DeathLink(SlotName, cause));
            }
        }

        public int GetSlotDataInt(string key, int fallback)
        {
            object value;
            if (SlotData == null || !SlotData.TryGetValue(key, out value) || value == null)
            {
                return fallback;
            }
            try
            {
                return Convert.ToInt32(value);
            }
            catch
            {
                int parsed;
                return int.TryParse(value.ToString(), out parsed) ? parsed : fallback;
            }
        }

        /// <summary>Liste de chaînes du slot_data (JArray côté Newtonsoft), lue sans dépendre de Newtonsoft.</summary>
        public List<string> GetSlotDataStringList(string key)
        {
            object value;
            if (SlotData == null || !SlotData.TryGetValue(key, out value) || value == null)
            {
                return null;
            }
            System.Collections.IEnumerable enumerable = value as System.Collections.IEnumerable;
            if (enumerable == null || value is string)
            {
                return null;
            }
            List<string> list = new List<string>();
            foreach (object entry in enumerable)
            {
                if (entry != null)
                {
                    list.Add(entry.ToString());
                }
            }
            return list;
        }

        private static string SafeFileName(string value)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            char[] chars = value.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (Array.IndexOf(invalid, chars[i]) >= 0 || chars[i] == ' ')
                {
                    chars[i] = '_';
                }
            }
            return new string(chars);
        }
    }
}

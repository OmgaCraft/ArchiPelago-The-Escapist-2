using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Crypto.Tls;
using Org.BouncyCastle.Security;

namespace TE2Archipelago.Net
{
    /// <summary>Le serveur a présenté un certificat refusé : on ne se rabat jamais sur une connexion non chiffrée.</summary>
    public sealed class TlsCertificateException : IOException
    {
        public TlsCertificateException(string message) : base(message)
        {
        }
    }

    /// <summary>
    /// Relais local : le client Archipelago (websocket-sharp) se connecte en clair à 127.0.0.1,
    /// le relais retransmet les octets au vrai serveur dans une connexion TLS 1.2 gérée par BouncyCastle.
    /// Nécessaire car le Mono de Unity 5.5 ne sait faire que TLS 1.0, refusé par archipelago.gg.
    /// </summary>
    public sealed class TlsRelay : IDisposable
    {
        public static Action<string> LogInfo = message => { };
        public static Action<string> LogWarning = message => { };

        private const int ConnectTimeoutMs = 10000;

        private readonly string m_Host;
        private readonly int m_Port;
        private readonly bool m_VerifyCertificate;
        private readonly List<TcpClient> m_Clients = new List<TcpClient>();
        private TcpListener m_Listener;
        private volatile bool m_Stopped;

        public int LocalPort { get; private set; }

        public string LocalUri
        {
            get { return "ws://127.0.0.1:" + LocalPort; }
        }

        public TlsRelay(string host, int port, bool verifyCertificate)
        {
            m_Host = host;
            m_Port = port;
            m_VerifyCertificate = verifyCertificate;
        }

        /// <summary>Ouvre une connexion TLS de test. Lève une exception si le serveur est injoignable ou refuse TLS.</summary>
        public static void Probe(string host, int port, bool verifyCertificate)
        {
            TcpClient tcp = ConnectTcp(host, port);
            try
            {
                tcp.ReceiveTimeout = ConnectTimeoutMs;
                TlsClientProtocol tls = Handshake(tcp.GetStream(), host, verifyCertificate);
                tls.Close();
            }
            finally
            {
                Close(tcp);
            }
        }

        public void Start()
        {
            m_Listener = new TcpListener(IPAddress.Loopback, 0);
            m_Listener.Start();
            LocalPort = ((IPEndPoint)m_Listener.LocalEndpoint).Port;
            Thread thread = new Thread(AcceptLoop);
            thread.IsBackground = true;
            thread.Name = "TE2Archipelago-TlsRelay";
            thread.Start();
            LogInfo("Relais TLS 1.2 : 127.0.0.1:" + LocalPort + " -> " + m_Host + ":" + m_Port);
        }

        public void Dispose()
        {
            m_Stopped = true;
            try
            {
                if (m_Listener != null)
                {
                    m_Listener.Stop();
                }
            }
            catch
            {
            }
            lock (m_Clients)
            {
                foreach (TcpClient client in m_Clients)
                {
                    Close(client);
                }
                m_Clients.Clear();
            }
        }

        private void AcceptLoop()
        {
            while (!m_Stopped)
            {
                TcpClient local;
                try
                {
                    local = m_Listener.AcceptTcpClient();
                }
                catch
                {
                    if (m_Stopped)
                    {
                        return;
                    }
                    continue;
                }
                Thread thread = new Thread(() => Serve(local));
                thread.IsBackground = true;
                thread.Start();
            }
        }

        private void Serve(TcpClient local)
        {
            TcpClient remote = null;
            TlsClientProtocol tls = null;
            try
            {
                local.NoDelay = true;
                remote = ConnectTcp(m_Host, m_Port);
                Track(local);
                Track(remote);
                tls = Handshake(remote.GetStream(), m_Host, m_VerifyCertificate);
                Stream secure = tls.Stream;
                Stream plain = local.GetStream();
                TcpClient remoteClient = remote;
                Thread upstream = new Thread(() => Pump(plain, secure, local, remoteClient));
                upstream.IsBackground = true;
                upstream.Start();
                Pump(secure, plain, local, remote);
            }
            catch (Exception e)
            {
                if (!m_Stopped)
                {
                    LogWarning("Relais TLS : " + e.Message);
                }
            }
            finally
            {
                Close(local);
                Close(remote);
                if (tls != null)
                {
                    try
                    {
                        tls.Close();
                    }
                    catch
                    {
                    }
                }
            }
        }

        private void Track(TcpClient client)
        {
            lock (m_Clients)
            {
                m_Clients.Add(client);
            }
        }

        private static void Pump(Stream from, Stream to, TcpClient a, TcpClient b)
        {
            byte[] buffer = new byte[16384];
            try
            {
                int read;
                while ((read = from.Read(buffer, 0, buffer.Length)) > 0)
                {
                    to.Write(buffer, 0, read);
                    to.Flush();
                }
            }
            catch
            {
                // Fin de connexion d'un côté ou de l'autre.
            }
            finally
            {
                Close(a);
                Close(b);
            }
        }

        private static TcpClient ConnectTcp(string host, int port)
        {
            TcpClient tcp = new TcpClient();
            tcp.NoDelay = true;
            IAsyncResult pending = tcp.BeginConnect(host, port, null, null);
            if (!pending.AsyncWaitHandle.WaitOne(ConnectTimeoutMs, false))
            {
                Close(tcp);
                throw new TimeoutException("pas de réponse de " + host + ":" + port);
            }
            tcp.EndConnect(pending);
            return tcp;
        }

        private static TlsClientProtocol Handshake(Stream network, string host, bool verifyCertificate)
        {
            TlsClientProtocol protocol = new TlsClientProtocol(network, new SecureRandom());
            ApTlsClient client = new ApTlsClient(host, verifyCertificate);
            try
            {
                protocol.Connect(client);
            }
            catch (Exception)
            {
                if (client.CertificateError != null)
                {
                    throw new TlsCertificateException(client.CertificateError);
                }
                throw;
            }
            return protocol;
        }

        private static void Close(TcpClient client)
        {
            if (client == null)
            {
                return;
            }
            try
            {
                client.Close();
            }
            catch
            {
            }
        }

        private sealed class ApTlsClient : DefaultTlsClient
        {
            private readonly string m_Host;
            private readonly bool m_Verify;

            public string CertificateError;

            public ApTlsClient(string host, bool verify)
            {
                m_Host = host;
                m_Verify = verify;
            }

            /// <summary>
            /// ECDHE uniquement (confidentialité persistante, pas d'échange de clé RSA : écarte le type d'attaque
            /// CVE-2024-30171 visant BouncyCastle 1.8.9, dernière version compatible .NET 3.5).
            /// </summary>
            public override int[] GetCipherSuites()
            {
                return new int[]
                {
                    CipherSuite.TLS_ECDHE_ECDSA_WITH_AES_128_GCM_SHA256,
                    CipherSuite.TLS_ECDHE_RSA_WITH_AES_128_GCM_SHA256,
                    CipherSuite.TLS_ECDHE_ECDSA_WITH_AES_256_GCM_SHA384,
                    CipherSuite.TLS_ECDHE_RSA_WITH_AES_256_GCM_SHA384,
                    CipherSuite.TLS_ECDHE_ECDSA_WITH_AES_128_CBC_SHA256,
                    CipherSuite.TLS_ECDHE_RSA_WITH_AES_128_CBC_SHA256,
                };
            }

            public override IDictionary GetClientExtensions()
            {
                IDictionary extensions = TlsExtensionsUtilities.EnsureExtensionsInitialised(base.GetClientExtensions());
                IPAddress ignored;
                if (!IPAddress.TryParse(m_Host, out ignored))
                {
                    // SNI : indispensable pour les serveurs qui hébergent plusieurs domaines.
                    ArrayList names = new ArrayList();
                    names.Add(new ServerName(NameType.host_name, m_Host));
                    TlsExtensionsUtilities.AddServerNameExtension(extensions, new ServerNameList(names));
                }
                return extensions;
            }

            public override TlsAuthentication GetAuthentication()
            {
                return new Authentication(this);
            }

            private sealed class Authentication : TlsAuthentication
            {
                private readonly ApTlsClient m_Owner;

                public Authentication(ApTlsClient owner)
                {
                    m_Owner = owner;
                }

                public void NotifyServerCertificate(Certificate serverCertificate)
                {
                    if (!m_Owner.m_Verify)
                    {
                        return;
                    }
                    List<byte[]> chain = new List<byte[]>();
                    foreach (X509CertificateStructure certificate in serverCertificate.GetCertificateList())
                    {
                        chain.Add(certificate.GetDerEncoded());
                    }
                    uint error;
                    switch (WindowsCertificateValidator.Validate(chain, m_Owner.m_Host, out error))
                    {
                        case WindowsCertificateValidator.Result.Valid:
                            return;
                        case WindowsCertificateValidator.Result.Unavailable:
                            LogWarning("Vérification du certificat indisponible sur ce système : connexion acceptée sans vérification.");
                            return;
                        default:
                            m_Owner.CertificateError = "certificat TLS refusé pour " + m_Owner.m_Host + " : " + WindowsCertificateValidator.DescribeError(error);
                            throw new TlsFatalAlert(AlertDescription.bad_certificate);
                    }
                }

                public TlsCredentials GetClientCredentials(CertificateRequest certificateRequest)
                {
                    return null;
                }
            }
        }
    }
}

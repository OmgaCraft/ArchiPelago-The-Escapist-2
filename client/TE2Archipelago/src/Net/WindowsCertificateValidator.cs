using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TE2Archipelago.Net
{
    /// <summary>
    /// Vérifie un certificat de serveur TLS avec le magasin de certificats de Windows (crypt32),
    /// comme le ferait un navigateur : chaîne jusqu'à une autorité de confiance, dates, nom d'hôte.
    /// Le Mono de Unity 5.5 n'a pas de magasin de confiance utilisable, d'où l'appel direct à l'API Windows.
    /// </summary>
    public static class WindowsCertificateValidator
    {
        public enum Result
        {
            Valid,
            Invalid,
            Unavailable,
        }

        private const uint EncodingType = 0x00010001; // X509_ASN_ENCODING | PKCS_7_ASN_ENCODING
        private const uint CertStoreAddAlways = 4;
        private const uint AuthTypeServer = 2;
        private static readonly IntPtr CertStoreProvMemory = new IntPtr(2);
        private static readonly IntPtr CertChainPolicySsl = new IntPtr(4);

        [StructLayout(LayoutKind.Sequential)]
        private struct CertEnhKeyUsage
        {
            public uint cUsageIdentifier;
            public IntPtr rgpszUsageIdentifier;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct CertUsageMatch
        {
            public uint dwType;
            public CertEnhKeyUsage Usage;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct CertChainPara
        {
            public uint cbSize;
            public CertUsageMatch RequestedUsage;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct CertChainPolicyPara
        {
            public uint cbSize;
            public uint dwFlags;
            public IntPtr pvExtraPolicyPara;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct CertChainPolicyStatus
        {
            public uint cbSize;
            public uint dwError;
            public int lChainIndex;
            public int lElementIndex;
            public IntPtr pvExtraPolicyStatus;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SslExtraCertChainPolicyPara
        {
            public uint cbSize;
            public uint dwAuthType;
            public uint fdwChecks;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string pwszServerName;
        }

        [DllImport("crypt32.dll", SetLastError = true)]
        private static extern IntPtr CertOpenStore(IntPtr lpszStoreProvider, uint dwEncodingType, IntPtr hCryptProv, uint dwFlags, IntPtr pvPara);

        [DllImport("crypt32.dll", SetLastError = true)]
        private static extern bool CertCloseStore(IntPtr hCertStore, uint dwFlags);

        [DllImport("crypt32.dll", SetLastError = true)]
        private static extern bool CertAddEncodedCertificateToStore(IntPtr hCertStore, uint dwCertEncodingType, byte[] pbCertEncoded, uint cbCertEncoded, uint dwAddDisposition, IntPtr ppCertContext);

        [DllImport("crypt32.dll", SetLastError = true)]
        private static extern IntPtr CertCreateCertificateContext(uint dwCertEncodingType, byte[] pbCertEncoded, uint cbCertEncoded);

        [DllImport("crypt32.dll", SetLastError = true)]
        private static extern bool CertFreeCertificateContext(IntPtr pCertContext);

        [DllImport("crypt32.dll", SetLastError = true)]
        private static extern bool CertGetCertificateChain(IntPtr hChainEngine, IntPtr pCertContext, IntPtr pTime, IntPtr hAdditionalStore,
            ref CertChainPara pChainPara, uint dwFlags, IntPtr pvReserved, out IntPtr ppChainContext);

        [DllImport("crypt32.dll", SetLastError = true)]
        private static extern void CertFreeCertificateChain(IntPtr pChainContext);

        [DllImport("crypt32.dll", SetLastError = true)]
        private static extern bool CertVerifyCertificateChainPolicy(IntPtr pszPolicyOID, IntPtr pChainContext,
            ref CertChainPolicyPara pPolicyPara, ref CertChainPolicyStatus pPolicyStatus);

        /// <param name="chainDer">Certificats envoyés par le serveur, le certificat du serveur en premier (encodage DER).</param>
        /// <param name="error">Code d'erreur Windows en cas d'échec (ex. 0x800B010F : nom d'hôte différent).</param>
        public static Result Validate(IList<byte[]> chainDer, string hostName, out uint error)
        {
            error = 0;
            if (chainDer == null || chainDer.Count == 0)
            {
                error = 0x800B0100; // TRUST_E_NOSIGNATURE : aucun certificat
                return Result.Invalid;
            }
            IntPtr store = IntPtr.Zero;
            IntPtr leaf = IntPtr.Zero;
            IntPtr chain = IntPtr.Zero;
            IntPtr extraPara = IntPtr.Zero;
            try
            {
                store = CertOpenStore(CertStoreProvMemory, 0, IntPtr.Zero, 0, IntPtr.Zero);
                for (int i = 1; i < chainDer.Count; i++)
                {
                    CertAddEncodedCertificateToStore(store, EncodingType, chainDer[i], (uint)chainDer[i].Length, CertStoreAddAlways, IntPtr.Zero);
                }
                leaf = CertCreateCertificateContext(EncodingType, chainDer[0], (uint)chainDer[0].Length);
                if (leaf == IntPtr.Zero)
                {
                    error = (uint)Marshal.GetLastWin32Error();
                    return Result.Invalid;
                }

                CertChainPara chainPara = new CertChainPara();
                chainPara.cbSize = (uint)Marshal.SizeOf(typeof(CertChainPara));
                if (!CertGetCertificateChain(IntPtr.Zero, leaf, IntPtr.Zero, store, ref chainPara, 0, IntPtr.Zero, out chain))
                {
                    error = (uint)Marshal.GetLastWin32Error();
                    return Result.Invalid;
                }

                SslExtraCertChainPolicyPara ssl = new SslExtraCertChainPolicyPara();
                ssl.cbSize = (uint)Marshal.SizeOf(typeof(SslExtraCertChainPolicyPara));
                ssl.dwAuthType = AuthTypeServer;
                ssl.pwszServerName = hostName;
                extraPara = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SslExtraCertChainPolicyPara)));
                Marshal.StructureToPtr(ssl, extraPara, false);

                CertChainPolicyPara policyPara = new CertChainPolicyPara();
                policyPara.cbSize = (uint)Marshal.SizeOf(typeof(CertChainPolicyPara));
                policyPara.pvExtraPolicyPara = extraPara;
                CertChainPolicyStatus status = new CertChainPolicyStatus();
                status.cbSize = (uint)Marshal.SizeOf(typeof(CertChainPolicyStatus));
                if (!CertVerifyCertificateChainPolicy(CertChainPolicySsl, chain, ref policyPara, ref status))
                {
                    error = (uint)Marshal.GetLastWin32Error();
                    return Result.Invalid;
                }
                error = status.dwError;
                return status.dwError == 0 ? Result.Valid : Result.Invalid;
            }
            catch (DllNotFoundException)
            {
                return Result.Unavailable;
            }
            catch (EntryPointNotFoundException)
            {
                return Result.Unavailable;
            }
            finally
            {
                if (extraPara != IntPtr.Zero)
                {
                    Marshal.DestroyStructure(extraPara, typeof(SslExtraCertChainPolicyPara));
                    Marshal.FreeHGlobal(extraPara);
                }
                if (chain != IntPtr.Zero) CertFreeCertificateChain(chain);
                if (leaf != IntPtr.Zero) CertFreeCertificateContext(leaf);
                if (store != IntPtr.Zero) CertCloseStore(store, 0);
            }
        }

        public static string DescribeError(uint error)
        {
            switch (error)
            {
                case 0x800B010F: return "le certificat ne correspond pas au nom du serveur";
                case 0x800B0101: return "certificat expiré ou pas encore valide";
                case 0x800B0109: return "autorité de certification non reconnue";
                case 0x800B010A: return "chaîne de certificats incomplète";
                case 0x80092010: return "certificat révoqué";
                default: return "erreur 0x" + error.ToString("X8");
            }
        }
    }
}

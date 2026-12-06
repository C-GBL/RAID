using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RAID_DM
{
    /// <summary>
    /// A root certificate that exists only on this machine. It lets the interceptor
    /// read HTTPS responses so that downloads can be recognised. The private key is
    /// generated locally, encrypted with DPAPI for the current user and never leaves
    /// the computer.
    /// </summary>
    internal sealed class CertificateAuthority : IDisposable
    {
        private const string SubjectName = "CN=RAID Local Root CA, O=RAID Download Accelerator";

        private readonly X509Certificate2 _root;
        private readonly RSA _leafKey;
        private readonly ConcurrentDictionary<string, Lazy<X509Certificate2>> _cache =
            new ConcurrentDictionary<string, Lazy<X509Certificate2>>(StringComparer.OrdinalIgnoreCase);

        private static string KeyFile
        {
            get { return Path.Combine(AppSettings.DataDir, "root-ca.bin"); }
        }

        private CertificateAuthority(X509Certificate2 root)
        {
            _root = root;
            _leafKey = CreateKey();
        }

        /// <summary>
        /// True when the root exists and Windows trusts it for the current user.
        /// </summary>
        public static bool IsInstalled()
        {
            if (!File.Exists(KeyFile)) return false;
            try
            {
                using (X509Certificate2 root = LoadRoot())
                using (var store = new X509Store(StoreName.Root, StoreLocation.CurrentUser))
                {
                    store.Open(OpenFlags.ReadOnly);
                    return store.Certificates.Find(X509FindType.FindByThumbprint, root.Thumbprint, false).Count > 0;
                }
            }
            catch (CryptographicException)
            {
                return false;
            }
        }

        /// <summary>
        /// Creates the root when needed and adds it to the trusted roots of the current
        /// user. Windows asks the user to confirm. Returns false when that is declined.
        /// </summary>
        public static bool Install()
        {
            if (!File.Exists(KeyFile)) CreateRoot();
            try
            {
                using (X509Certificate2 root = LoadRoot())
                using (var publicOnly = new X509Certificate2(root.Export(X509ContentType.Cert)))
                using (var store = new X509Store(StoreName.Root, StoreLocation.CurrentUser))
                {
                    store.Open(OpenFlags.ReadWrite);
                    store.Add(publicOnly);
                }
            }
            catch (CryptographicException)
            {
                return false;
            }
            return IsInstalled();
        }

        /// <summary>
        /// Removes the root from the trusted roots and deletes its private key.
        /// </summary>
        public static void Uninstall()
        {
            using (var store = new X509Store(StoreName.Root, StoreLocation.CurrentUser))
            {
                store.Open(OpenFlags.ReadWrite);
                foreach (X509Certificate2 cert in store.Certificates.Find(X509FindType.FindBySubjectDistinguishedName, SubjectName, false))
                {
                    store.Remove(cert);
                }
            }
            if (File.Exists(KeyFile)) File.Delete(KeyFile);
        }

        /// <summary>
        /// Loads the root for signing. With requireTrusted set, returns null unless
        /// Windows trusts the root.
        /// </summary>
        public static CertificateAuthority Load(bool requireTrusted)
        {
            if (requireTrusted && !IsInstalled()) return null;
            if (!File.Exists(KeyFile)) CreateRoot();
            return new CertificateAuthority(LoadRoot());
        }

        /// <summary>
        /// Returns a server certificate for the host, signed by the local root.
        /// </summary>
        public X509Certificate2 GetCertificate(string host)
        {
            return _cache.GetOrAdd(host, h => new Lazy<X509Certificate2>(() => CreateLeaf(h))).Value;
        }

        private X509Certificate2 CreateLeaf(string host)
        {
            string commonName = host.Length <= 64 && host.IndexOfAny(new[] { ',', '=', '+', '"', ';', '<', '>', '\\' }) < 0 ? host : "RAID";
            var request = new CertificateRequest("CN=" + commonName, _leafKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

            var san = new SubjectAlternativeNameBuilder();
            IPAddress address;
            if (IPAddress.TryParse(host, out address)) san.AddIpAddress(address);
            else san.AddDnsName(host);
            request.CertificateExtensions.Add(san.Build());
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(
                X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
                new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") }, false));

            byte[] serial = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(serial);
            }
            serial[0] &= 0x7F;

            DateTimeOffset notBefore = DateTimeOffset.UtcNow.AddDays(-2);
            DateTimeOffset notAfter = DateTimeOffset.UtcNow.AddDays(390);
            if (notAfter > _root.NotAfter) notAfter = _root.NotAfter;

            using (X509Certificate2 unsigned = request.Create(_root, notBefore, notAfter, serial))
            using (X509Certificate2 withKey = unsigned.CopyWithPrivateKey(_leafKey))
            {
                // SChannel needs the key in a real key container, so round trip through PFX.
                return new X509Certificate2(withKey.Export(X509ContentType.Pfx, ""), "", X509KeyStorageFlags.UserKeySet);
            }
        }

        private static void CreateRoot()
        {
            using (RSA key = CreateKey())
            {
                var request = new CertificateRequest(SubjectName, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
                request.CertificateExtensions.Add(new X509KeyUsageExtension(
                    X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
                request.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(request.PublicKey, false));

                using (X509Certificate2 cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddYears(10)))
                {
                    byte[] pfx = cert.Export(X509ContentType.Pfx, "");
                    File.WriteAllBytes(KeyFile, ProtectedData.Protect(pfx, null, DataProtectionScope.CurrentUser));
                }
            }
        }

        private static X509Certificate2 LoadRoot()
        {
            byte[] pfx = ProtectedData.Unprotect(File.ReadAllBytes(KeyFile), null, DataProtectionScope.CurrentUser);
            return new X509Certificate2(pfx, "", X509KeyStorageFlags.UserKeySet);
        }

        private static RSA CreateKey()
        {
            var parameters = new CngKeyCreationParameters
            {
                ExportPolicy = CngExportPolicies.AllowExport | CngExportPolicies.AllowPlaintextExport
            };
            parameters.Parameters.Add(new CngProperty("Length", BitConverter.GetBytes(2048), CngPropertyOptions.None));
            return new RSACng(CngKey.Create(CngAlgorithm.Rsa, null, parameters));
        }

        public void Dispose()
        {
            foreach (var entry in _cache.Values)
            {
                if (entry.IsValueCreated) entry.Value.Dispose();
            }
            _cache.Clear();
            _leafKey.Dispose();
            _root.Dispose();
        }
    }
}

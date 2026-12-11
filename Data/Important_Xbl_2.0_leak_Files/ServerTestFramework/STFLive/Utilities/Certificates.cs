using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Xml;
//using System.Security.Cryptography.X509Certificates;
using X509Certificate2 = System.Security.Cryptography.X509Certificates.X509Certificate2;
using X509Certificate2Collection = System.Security.Cryptography.X509Certificates.X509Certificate2Collection;
using ServerTestFramework.Database;
using System.Runtime.InteropServices;
using ServerTestFramework.LiveService.Auth.Asn;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Crypto.Prng;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Pkcs;
using Org.BouncyCastle.Asn1;


namespace ServerTestFramework.Utilities
{
    public class Certificates
    {
        private static bool certificatesInitialized = false;
        private static object installLock = new object();

        // Installs some certificates on the system
        public static void InstallCertificates()
        {
            lock (installLock)
            {
                if (!certificatesInitialized)
                {
                    Global.RO.Info("Installing certificates...");
                    if (!File.Exists("certimp.exe"))
                    {
                        ConsoleX.WriteLine(CC.YELLOW, "Certimp.exe is not in your path and certificates can not be installed.");
                    }
                    else
                    {
                        XmlNodeList certs = Global.Config.SelectNodes("/stf/config/certificates/*[@install='yes']");
                        if (certs != null)
                        {
                            foreach (XmlNode cert in certs)
                            {
                                CertificateEntry.CertType type = cert.Value == "pkcs12" ? CertificateEntry.CertType.PKCS12 : CertificateEntry.CertType.X509;
                                byte[] data = null;
                                string pass = "test2";

                                try
                                {
                                    data = Convert.FromBase64String(cert.InnerText);
                                    if (cert.Attributes["password"] != null)
                                        pass = cert.Attributes["password"].Value;
                                }
                                catch (Exception)
                                {
                                    Global.RO.Warn("Invalid certificate element found in xml.");
                                    continue;
                                }

                                string tempFileName = type == CertificateEntry.CertType.PKCS12 ? "temp.pfx" : "temp.cer";
                                FileStream fs = File.OpenWrite(tempFileName);
                                fs.Write(data, 0, data.Length);
                                fs.Close();

                                string arg = "certificate:" + tempFileName + " password:" + pass + " site:2";
                                ProcessStartInfo psi = new ProcessStartInfo("certimp.exe", arg);
                                psi.RedirectStandardOutput = true;
                                psi.RedirectStandardError = true;
                                psi.UseShellExecute = false;
                                psi.CreateNoWindow = true;
                                Process p = Process.Start(psi);
                                p.WaitForExit();

                                File.Delete(tempFileName);
                            }
                        }
                    }

                    certificatesInitialized = true;
                }
            }
        }

        public static void InstallClientCertificate(string certFile, string password)
        {
            InstallClientCertificate(new X509Certificate2(certFile, password, System.Security.Cryptography.X509Certificates.X509KeyStorageFlags.Exportable));
        }

        public static void InstallClientCertificate(X509Certificate2 certificate)
        {
            System.Security.Cryptography.X509Certificates.X509Store store = null;

            try
            {
                store = new System.Security.Cryptography.X509Certificates.X509Store(
                    System.Security.Cryptography.X509Certificates.StoreName.My,
                    System.Security.Cryptography.X509Certificates.StoreLocation.LocalMachine);
                store.Open(System.Security.Cryptography.X509Certificates.OpenFlags.ReadWrite);

                store.Add(certificate);
            }
            finally
            {
                if (store != null)
                {
                    store.Close();
                }
            }
        }

        /// <summary>
        /// Creates a certificate collection from the certificates stored in a PKCS7 (P7B) blob.
        /// </summary>
        /// <param name="pkcs7">The bytes of a PKCS7 package.</param>
        /// <returns>An X509CertificateCollection containing the certificates from the PKCS7 blob.</returns>
        public static X509Certificate2Collection OpenPKCS7 (byte[] pkcs7)
        {
            X509Certificate2Collection ans = new X509Certificate2Collection();

            // load the bytes into an ASN tree
            long parsedLength;
            Compound.AsnValueParser.ThrowOnBadAsn = false;
            AsnValueBase value = Compound.AsnValueParser.Parse(pkcs7, 0, pkcs7.Length, out parsedLength);

            if (value == null)
            {
                throw new CertificateException("Could not parse the PKCS7 blob.");
            }

            // verify expected format, which is:
            // sequence [
            //   oid 1.2.840.113549.1.7.2
            //   sequence
            //     [2] oid 1.2.840.113549.1.7.1
            //     [3] certs
            // ]
            Compound.ExplicitTagLengthValue etlv = null;
            Compound.Sequence seq = null;
            Compound.Sequence seq2 = null;
            Raw.Oid oid = null;

            seq = GetNextValue<Compound.Sequence>(value);
            if (seq == null || seq.Values == null || seq.Values.Length < 2) goto bad_format;

            oid = GetNextValue<Raw.Oid>(seq.Values[0]);
            if (oid == null || oid.ToString() != "1.2.840.113549.1.7.2") goto bad_format;

            etlv = seq.Values[1] as Compound.ExplicitTagLengthValue;
            if (etlv == null) goto bad_format;

            seq = etlv.Value as Compound.Sequence;
            if (seq == null || seq.Values == null || seq.Values.Length < 4) goto bad_format;

            seq2 = GetNextValue<Compound.Sequence>(seq.Values[2]);
            if (seq2 == null || seq2.Values == null || seq2.Values.Length < 1) goto bad_format;

            oid = GetNextValue<Raw.Oid>(seq2.Values[0]);
            if (oid == null || oid.ToString() != "1.2.840.113549.1.7.1") goto bad_format;

            seq2 = GetNextValue<Compound.Sequence>(seq.Values[3]);
            if (seq2 == null || seq2.Values == null) goto bad_format;

            // now pull the certificates out of the sequence
            foreach (AsnValueBase cert in seq2.Values)
            {
                ans.Add(new X509Certificate2(cert.GetBytes()));
            }

            return ans;

        bad_format:
            throw new CertificateException("PKCS7 blob is not expected format.  This is probably because we are wrong.");
        }

        // Gets the next value from the current one
        private static T GetNextValue<T> (AsnValueBase value) where T : AsnValueBase
        {
            Compound.TagLengthValue tlv = value as Compound.TagLengthValue;
            if (tlv == null) return null;

            return (tlv.Value as T);
        }

        public class CertificateException : Exception
        {
            public CertificateException (string message) : base(message) { }
        }
    }

    public class CertificateGenerator
    {
        public AsymmetricCipherKeyPair KeyPair { get; set; }
        public X509V3CertificateGenerator Generator { get; set; }

        public CertificateGenerator(String subject) : this(subject, 1024) { }

        public CertificateGenerator(String subject, Int32 keySize) : this(subject, 1024, true) { }

        public CertificateGenerator(String subject, Boolean addDefaultKeyUsage) : this(subject, 1024, addDefaultKeyUsage) { }

        public CertificateGenerator(String subject, Int32 keySize, Boolean addDefaultKeyUsage)
        {
            KeyPair = CreateKeyPair(keySize);
            Generator = CreateGenerator(subject, KeyPair);

            if (addDefaultKeyUsage)
            {
                SetKeyUsage();
                SetExtendedKeyUsage();
            }
        }

        public void SetSubjectName(String subject)
        {
            Generator.SetSubjectDN(new X509Name(subject));
        }

        /// <summary>
        /// Sets the key usage to a default set:
        ///     Digital Signature, Non Repudiation, Key Encipherment, Data Encipherment
        /// </summary>
        public void SetKeyUsage()
        {
            SetKeyUsage(KeyUsage.DigitalSignature | KeyUsage.NonRepudiation | KeyUsage.KeyEncipherment | KeyUsage.DataEncipherment);
        }
        
        public void SetKeyUsage(Int32 keyUsage)
        {
            Generator.AddExtension(X509Extensions.KeyUsage, true, new KeyUsage(keyUsage));
        }

        /// <summary>
        /// Set the default extened key usage flags: 
        ///     Server Auth, Client Auth
        /// </summary>
        public void SetExtendedKeyUsage()
        {
            //SetExtendedKeyUsage(KeyPurposeID.IdKPServerAuth, KeyPurposeID.IdKPClientAuth);
            Generator.AddExtension(X509Extensions.ExtendedKeyUsage.Id, false,
                new ExtendedKeyUsage(KeyPurposeID.IdKPServerAuth, KeyPurposeID.IdKPClientAuth));
        }

        /// <summary>
        /// Set the extended key usage to a specific set of key purposes
        /// </summary>
        /// <param name="keyPurposeIds">A list of key purpose ids for the key usage</param>
        /// <remarks>
        /// This method is not exposed, because if you try to call one of the other signatures
        /// even though you're not using the KeyPurposeID it still requires you to have a ref
        /// to the BouncyCastle assembly at compile time (maybe to resolve the correct method
        /// to call or something).  I might add this in later.
        /// </remarks>
        public void SetExtendedKeyUsage(params KeyPurposeID[] keyPurposeIds)
        {
            Generator.AddExtension(X509Extensions.ExtendedKeyUsage.Id, false,
                new ExtendedKeyUsage(keyPurposeIds));
        }

        /// <summary>
        /// Sets the Extended Key Usage to a set of custom purposes
        /// </summary>
        /// <param name="keyUsages"></param>
        public void SetExtendedKeyUsage(params String[] keyUsages)
        {
            Generator.AddExtension(X509Extensions.ExtendedKeyUsage, false,
                new ExtendedKeyUsage(keyUsages.Select(ku => new DerObjectIdentifier(ku))));
        }

        public void AddExtension(String oid, Boolean critical, String extensionValue)
        {
            AddExtension(oid, critical, new DerObjectIdentifier(extensionValue).GetDerEncoded());
        }

        public void AddExtension(String oid, Boolean critical, Byte[] extensionValue)
        {
            Generator.AddExtension(oid, critical, extensionValue);
        }

        public X509Certificate2 Generate()
        {
            return Generate("XSig Test Certificate");
        }

        public X509Certificate2 Generate(String friendlyName)
        {
            return ConvertToWindows(Generator.Generate(KeyPair.Private), KeyPair, friendlyName);
        }

        public X509Certificate2 Generate(String friendlyName, String issuerPath)
        {
            return Generate(friendlyName, issuerPath, "");
        }

        public X509Certificate2 Generate(String friendlyName, String issuerPath, String password)
        {
            using (FileStream issuerStream = File.OpenRead(issuerPath))
            {
                return Generate(friendlyName, issuerStream, password);
            }
        }

        public X509Certificate2 Generate(String friendlyName, Stream issuerCertStream, String password)
        {
            Pkcs12Store store = new Pkcs12Store();
            store.Load(issuerCertStream, password.ToCharArray());

            // There should only be one that we care about for now
            var alias = store.Aliases.OfType<String>().First();
            var cert = store.GetCertificate(alias);
            var privateKey = store.GetKey(alias).Key;

            Generator.SetIssuerDN(cert.Certificate.SubjectDN);
            //Generator.SetIssuerUniqueID(cert.Certificate.SubjectUniqueID.);

            return ConvertToWindows(Generator.Generate(privateKey), KeyPair, friendlyName);
        }

        public static AsymmetricCipherKeyPair CreateKeyPair(Int32 keySize)
        {
            RsaKeyPairGenerator keyGen = new RsaKeyPairGenerator();
            keyGen.Init(
                new KeyGenerationParameters(
                    new SecureRandom(new CryptoApiRandomGenerator()),
                    2048));

            return keyGen.GenerateKeyPair();
        }

        public static X509V3CertificateGenerator CreateGenerator(String subject, AsymmetricCipherKeyPair keyPair)
        {
            X509Name name = new X509Name(subject);

            X509V3CertificateGenerator gen = new X509V3CertificateGenerator();

            gen.SetSubjectDN(name);
            gen.SetIssuerDN(name);
            gen.SetSerialNumber(BigInteger.ProbablePrime(120, new Random()));
            gen.SetNotBefore(DateTime.UtcNow.AddDays(-1));
            gen.SetNotAfter(DateTime.UtcNow.AddYears(1));
            gen.SetSignatureAlgorithm("SHA1WithRSA");
            gen.SetPublicKey(keyPair.Public);

            return gen;
        }

        public static X509Certificate2 ConvertToWindows(Org.BouncyCastle.X509.X509Certificate newCert, AsymmetricCipherKeyPair kp, String friendlyName)
        {
            var tempStorePwd = "XblRocks!";

            var tempStore = new Pkcs12Store();
            var certEntry = new X509CertificateEntry(newCert);

            // Store the certificate and key in the temp store
            tempStore.SetCertificateEntry(friendlyName, certEntry);
            tempStore.SetKeyEntry(friendlyName, new AsymmetricKeyEntry(kp.Private), new[] { certEntry });

            // Write out the cert store to a memory stream
            using (var s = new MemoryStream())
            {
                tempStore.Save(s, tempStorePwd.ToCharArray(), new SecureRandom(new CryptoApiRandomGenerator()));

                // Then read the memory stream back into a .NET X509Certificate2
                return new X509Certificate2(s.GetBuffer(), tempStorePwd, 
                    System.Security.Cryptography.X509Certificates.X509KeyStorageFlags.Exportable);
            }
        }
    }
}
using System;
using System.Collections.Specialized;
using System.Security.Cryptography;

using xonline.common.xcrypto;
using xonline.common.health;


namespace xonline.server.xcrypto.fd
{
    internal class NCipher : IHealthBlock
    {
        public ResourceTypeEnum ResourceType { get { return ResourceTypeEnum.Remote; } }

        public void DoCheck(HealthBlockManager blockManager, NameValueCollection blockParams, HealthReport report)
        {
            CryptoKeyCache.TestCryptoKeyCache();

            byte[] hash = GenerateHash();

            EContainerClasses[] containerClasses = new EContainerClasses[] {EContainerClasses.Drm, EContainerClasses.Asset };
            foreach (EContainerClasses containerClass in containerClasses)
            {
                CryptoKey key = CryptoKeyCache.Cache.GetCryptoKey(containerClass);

                try
                {
                    if (!TestSigningKey(key, hash))
                    {
                        report.HealthStatus = HealthStatusEnum.Red;
                        report.ErrorDetails = String.Format("Unable to sign and verify signature with container class {0}.", containerClass);
                        return;
                    }
                }
                catch (CryptographicException ce)
                {
                    report.HealthStatus = HealthStatusEnum.Red;
                    report.ErrorDetails = String.Format("Error accessing container class {0}.\r\n{1}", containerClass, ce.ToString());
                    return;
                }
            }

            report.HealthStatus = HealthStatusEnum.Green;
        }

        private static byte[] GenerateHash()
        {
            Random rand = new Random();
            byte[] data = new byte[1024];
            rand.NextBytes(data);
            SHA1Managed sha1 = new SHA1Managed();
            return sha1.ComputeHash(data);
        }

        private static bool TestSigningKey(CryptoKey key, byte[] hash)
        {
            byte[] sig = key.Sign(hash);
            return key.VerifySignature(hash, sig);
        }
    }
}

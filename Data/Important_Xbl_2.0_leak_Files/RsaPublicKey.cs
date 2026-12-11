using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace xonline.common.service
{
    [ComVisible(false)]
    public class RsaPublicKey : IDisposable
    {
        private RSACryptoServiceProvider _csp = new RSACryptoServiceProvider();
        private int _keyVersion;

        public RsaPublicKey(ServiceKeyType keyType)
        {
            ServiceKey serviceKey = ServiceKey.GetLatest(keyType);

            _keyVersion = serviceKey.KeyVersion;
            _csp.ImportCspBlob(serviceKey.Key);
        }

        public RsaPublicKey(ServiceKeyType keyType, int keyVersion)
        {
            ServiceKey serviceKey = ServiceKey.Get(keyType, keyVersion);

            _keyVersion = serviceKey.KeyVersion;
            _csp.ImportCspBlob(serviceKey.Key);
        }

        public RsaPublicKey(int keyVersion, byte[] cspBlob)
        {
            _keyVersion = keyVersion;
            _csp.ImportCspBlob(cspBlob);
        }

        public byte[] Encrypt(byte[] buffer)
        {
            return _csp.Encrypt(buffer, false);
        }

        public int KeyVersion
        {
            get { return _keyVersion; }
        }

        public void  Dispose()
        {
            _csp.Clear();
        }
    }
}
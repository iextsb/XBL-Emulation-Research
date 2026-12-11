using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace xonline.common.service
{
    [ComVisible(false)]
    public class RsaPrivateKey : IDisposable
    {
        private RSACryptoServiceProvider _csp = new RSACryptoServiceProvider();

        public RsaPrivateKey(ServiceKeyType keyType) {
            Init(ServiceKey.GetLatest(keyType));
        }

        public RsaPrivateKey(ServiceKeyType keyType, int keyVersion) {
            Init(ServiceKey.Get(keyType, keyVersion));
        }

        private void Init(ServiceKey serviceKey)
        {
            try {
                _csp.ImportCspBlob(serviceKey.Key);
            }
            catch (Exception e)
            {
                throw new XRLException(
                    HResult.XONLINE_E_SERVICE_KEY_IMPORT_ERROR, XEvent.Id.SERVICE_KEY_IMPORT_ERROR,
                    "Error importing service key, keyType = " + ((int) serviceKey.KeyType) +
                    ", keyVersion = " + serviceKey.KeyVersion, e
                );
            }
        }

        public byte[] Decrypt(byte[] buffer)
        {
            return _csp.Decrypt(buffer, false);
        }

        public void  Dispose()
        {
            _csp.Clear();
        }
    }
}
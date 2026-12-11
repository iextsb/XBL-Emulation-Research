using System;
using System.Security.Cryptography;

using xonline.common.xcrypto;

namespace xonline.server.xcrypto.fd
{
    public class KeyInfo
    {
        protected const string c_nCipherProvider = "nCipher Enhanced Cryptographic Provider";
        protected const string c_CAPIProvider = "Microsoft Enhanced Cryptographic Provider v1.0";
        protected const int AT_KEYEXCHANGE = 1;
        protected const int AT_SIGNATURE = 2;        

        public static KeyInfo[] CryptoKeys = new KeyInfo[] {
            new KeyInfo( EContainerClasses.Drm,
                         XCryptoKeyType.Production,
                         c_nCipherProvider,
                         "Drm",
                         AT_SIGNATURE),

            new KeyInfo( EContainerClasses.Asset,
                         XCryptoKeyType.Production,
                         c_nCipherProvider,
                         "Assets",
                         AT_SIGNATURE),

            new KeyInfo( EContainerClasses.XMacs,
                         XCryptoKeyType.Production,
                         c_nCipherProvider,
                         "masterxmacskey",
                         AT_KEYEXCHANGE),

            new KeyInfo( EContainerClasses.XMacsTest,
                         XCryptoKeyType.Production,
                         c_nCipherProvider,
                         "masterxmacskeytest",
                         AT_KEYEXCHANGE), // Test key for allowing devkits to prod.  This should use nCipher, no need for blobs.

            new KeyInfo( EContainerClasses.Token,
                         XCryptoKeyType.Production,
                         c_nCipherProvider,
                         "SNTokens",
                         AT_KEYEXCHANGE),

            new KeyInfo( EContainerClasses.Drm,
                         XCryptoKeyType.Test,
                         c_CAPIProvider,
                         "DrmTest",
                         AT_SIGNATURE,
                         TestKeyBlobs.testDrmKeyPrvSig),

            new KeyInfo( EContainerClasses.Asset,
                         XCryptoKeyType.Test,
                         c_CAPIProvider,
                         "DrmTest",
                         AT_SIGNATURE,
                         TestKeyBlobs.testDrmKeyPrvSig),  // In test, we do use the same keys for asset and drm.

            new KeyInfo( EContainerClasses.Token,
                         XCryptoKeyType.Test,
                         c_CAPIProvider,
                         "DrmTest",
                         AT_KEYEXCHANGE,
                         TestKeyBlobs.testDrmKeyPrvEnc),  // In test, we do use the same keys for asset, drm, and token

            new XMacsTestKeyInfo(), // This is for testing, but it could use nCipher or CAPI so it's a special case.
            };

        public KeyInfo( EContainerClasses containerClass,
                        XCryptoKeyType keyType,
                        string provider,
                        string container,
                        int keyNumber,
                        params byte[][] keyList)
        {
            _containerClass = containerClass;
            _keyType = keyType;
            _provider = provider;
            _container = container;
            _keyNumber = keyNumber;
            _keyList = keyList;
        }

        public string DebugString()
        {
            return String.Format("Container class:{0} KeyType:{1} Provider:{2}, Container:{3}, KeyNumber:{4}",
                        Enum.GetName(typeof(EContainerClasses), _containerClass),
                        Enum.GetName(typeof(XCryptoKeyType), _keyType),
                        _provider,
                        _container,
                        _keyNumber
                    );
        }

        public EContainerClasses ContainerClass { get { return _containerClass; } }
        public XCryptoKeyType KeyType { get { return _keyType; } }
        public virtual string Provider { get { return _provider; } }
        public string Container { get { return _container; } }
        public int KeyNumber { get { return _keyNumber; } }
        public virtual byte[][] Keys { get { return _keyList; } }

        private EContainerClasses _containerClass;
        private XCryptoKeyType _keyType;
        private string _provider;
        private string _container;
        private int _keyNumber;
        private byte[][] _keyList;
    }

    public class XMacsTestKeyInfo : KeyInfo
    {
        public XMacsTestKeyInfo() : 
            base( EContainerClasses.XMacsTest,
                  XCryptoKeyType.Test,
                  null,
                  "masterxmacskeytest",
                  AT_KEYEXCHANGE,
                  null )
        {
        }

        private byte[][] _keyList = { TestKeyBlobs.testXMacsKeyPrvEnc, TestKeyBlobs.testXMacsKeyPubEnc };

        public override string Provider 
        { 
            get { return CryptoSettings.UseNCipher ? c_nCipherProvider : c_CAPIProvider; }
        }

        public override byte[][] Keys
        {
            get { return CryptoSettings.UseNCipher ? null : _keyList; }
        }
    }
}

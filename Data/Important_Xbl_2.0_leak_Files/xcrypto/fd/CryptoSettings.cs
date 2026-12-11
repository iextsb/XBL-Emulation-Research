using System;
using xonline.common.config;
using xonline.common.xcrypto;
using xonline.common.service;

namespace xonline.server.xcrypto.fd
{
    public static class CryptoSettings
    {
        public static void CacheCurrentSettings()
        {
            _useNCipher = KeyTypeSettingsUtil.UseNCipher;
            _useTestKey = KeyTypeSettingsUtil.UseTestKey;
            _useXMacsKey = KeyTypeSettingsUtil.UseXMacsKey;

            ValidateSettings();
        }

        private static void ValidateSettings()
        {
            if (!_useNCipher && !_useTestKey)
            {
                throw new XRLException( HResult.XONLINE_E_XCRYPTO_CONFIG_ERROR, 
                                        XEvent.Id.XCRYPTO_CONFIG_ERROR, 
                                        "We're using production keys, but not nCipher. This cannot possibly be intended." );
            }
        }

        public static bool UseNCipher { get { return _useNCipher; } }
        public static bool UseTestKey { get { return _useTestKey; } }
        public static bool UseXMacsKey { get { return _useXMacsKey; } }

        private static bool _useNCipher = false;
        private static bool _useTestKey = false;
        private static bool _useXMacsKey = false;
    }
}

using System;
using System.Collections.Generic;

using xonline.common.mgmt;
using xonline.common.config;
using xonline.common.xcrypto;
using xonline.common.service;
using xonline.common.protocol;

namespace xonline.server.xcrypto.fd
{
    class CryptoKeyCache
    {
        public static CryptoKeyCache Cache
        {
            get
            {
                if (_singleton == null)
                {
                    lock(_lockObj)
                    {
                        if (_singleton == null)
                        {
                           _singleton = CryptoKeyCache.CreateInstance();
                        }
                    }
                }
                return _singleton;
            }
        }

        private static CryptoKeyCache CreateInstance()
        {
            try
            {
                XCryptoMgmt.Init();
                CryptoSettings.CacheCurrentSettings();
                CryptoKeyCache cache = new CryptoKeyCache();

                Xom.NtEvent(XEvent.Id.XCRYPTO_INIT_SUCCESS, "CryptoKeyCache successfully created.");
                return cache;
            }
            catch(Exception e)
            {
                throw new XRLException( HResult.XONLINE_E_XCRYPTO_CACHE_ERROR, 
                                        XEvent.Id.XCRYPTO_CONFIG_ERROR, 
                                        e, 
                                        "Error creating new CryptoKeyCache. This is most likely a configuration issue. See inner exception for more detail." );
            }
        }

        private CryptoKeyCache()
        {
            _disposed = false;
            _keyCache = CryptoKeyFactory.CreateKeys();
        }

        public static void TestCryptoKeyCache()
        {
            CryptoKeyCache ckc = Cache;
        }

        public static void RefreshCache()
        {
            CryptoKeyCache oldCache;

            lock(_lockObj)
            {
                oldCache = _singleton;
                _singleton = CryptoKeyCache.CreateInstance();
            }

            try
            {
                if (oldCache != null)
                {
                    oldCache.Dispose();
                }
            }
            catch(Exception e)
            {
                throw new XRLException( HResult.XONLINE_E_XCRYPTO_ERROR, 
                                        XEvent.Id.XCRYPTO_GENERIC_ERROR, 
                                        e, 
                                        "Failed to dispose old CryptoKeyCache after refreshing.  See inner exception for more detail." );
            }

            Xom.NtEvent(XEvent.Id.XCRYPTO_INIT_SUCCESS, "CryptoKeyCache successfully refreshed.");            
        }

        public void InsertKey(EContainerClasses containerClass, CryptoKey ck)
        {
            _keyCache.Add(containerClass, ck);
        }

        public CryptoKey GetCryptoKey(EContainerClasses containerClass)
        {
            return _keyCache[containerClass];
        }

        // Implement the Dispose pattern without implementing IDisposable. Since we
        // are currently implemented as a singleton we don't want to let people
        // call Dispose on us. We only need this for initialization and tear-down.
        private void Dispose()
        {
            Dispose(true);
        }

        private void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    foreach (CryptoKey ck in _keyCache.Values)
                    {
                        ck.Dispose();
                    }
                }
                _disposed = true;
            }
        }

        private static volatile CryptoKeyCache _singleton;
        private static object _lockObj = new object();
        private bool _disposed;

        private Dictionary<EContainerClasses, CryptoKey> _keyCache;
    }
}

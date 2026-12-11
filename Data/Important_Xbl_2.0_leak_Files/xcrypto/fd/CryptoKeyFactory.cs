using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using xonline.common.service;
using xonline.common.xcrypto;

namespace xonline.server.xcrypto.fd
{
    public static class CryptoKeyFactory
    {
        public static Dictionary<EContainerClasses, CryptoKey> CreateKeys()
        {
            List<XCryptoKeyType> keyTypes = DetermineKeyTypes();
            Dictionary<EContainerClasses, CryptoKey> createdKeys = new Dictionary<EContainerClasses,CryptoKey>();

            foreach(KeyInfo ki in KeyInfo.CryptoKeys)
            {
                if(keyTypes.Contains(ki.KeyType))
                {
                    EContainerClasses container = ki.ContainerClass;

                    // Special XMacs Rules.
                    if( container == EContainerClasses.XMacs ||
                        container == EContainerClasses.XMacsTest )
                    {
                        // If the setting isn't there, don't make it.
                        if(!CryptoSettings.UseXMacsKey)
                            continue;

                        // If there's no production XMacs key, we want to make
                        // the test one look like the real one.
                        if(container == EContainerClasses.XMacsTest &&
                           !keyTypes.Contains(XCryptoKeyType.Production))
                        {
                            container = EContainerClasses.XMacs;
                        }
                    }

                    try
                    {
                        InstallKeyBlobs(ki);
                        createdKeys.Add(container, new CryptoKey(ki));
                    }
                    catch(Exception e)
                    {
                        throw new XRLException( HResult.XONLINE_E_XCRYPTO_ERROR, 
                                                XEvent.Id.XCRYPTO_GENERIC_ERROR,
                                                e, 
                                                "Failed to create crypto key, see inner exception for details. Key Info: {0}", 
                                                ki.DebugString() );
                    }
                }
            }

            return createdKeys;
        }

        private static List<XCryptoKeyType> DetermineKeyTypes()
        {
            List<XCryptoKeyType> types = new List<XCryptoKeyType>();

            if(CryptoSettings.UseNCipher)
            {
                types.Add(XCryptoKeyType.Production);
            }

            if(CryptoSettings.UseTestKey)
            {
                types.Add(XCryptoKeyType.Test);
            }

            return types;
        }

        private static void InstallKeyBlobs(KeyInfo ki)
        {
            // This is copied from KeyBase, but yeah.  I feel bad.
            const int PROV_RSA_FULL = 1;

            if( ki.Keys.Length > 0 )
            {
                // Get the provider and delete it--if it exists, this will 
                // delete it and if not, this will do nothing.
                CspParameters cspParams = new CspParameters();
                cspParams.ProviderName = ki.Provider; 
                cspParams.ProviderType = PROV_RSA_FULL;
                cspParams.KeyContainerName = ki.Container;
                cspParams.KeyNumber = ki.KeyNumber;
                cspParams.Flags = CspProviderFlags.NoPrompt | CspProviderFlags.UseMachineKeyStore;

                using (RSACryptoServiceProvider provider = new RSACryptoServiceProvider(cspParams))
                {
                    provider.PersistKeyInCsp = false;
                }

                // Now get the provider, and persists it, and add the blobs.
                using (RSACryptoServiceProvider provider = new RSACryptoServiceProvider(cspParams))
                {
                    provider.PersistKeyInCsp = true;

                    foreach (byte[] blob in ki.Keys)
                    {
                        provider.ImportCspBlob(blob);
                    }
                }
            }
        }
    }
}

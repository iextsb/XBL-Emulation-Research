using System;
using System.Security.Cryptography;

using xonline.common.service;

namespace xonline.server.xcrypto.fd
{
    public class CryptoKey : IDisposable
    {
        public CryptoKey(KeyInfo ki)
        {
            _disposed = false;

            CspParameters cspParams = new CspParameters();
            cspParams.ProviderName = ki.Provider;
            cspParams.KeyContainerName = ki.Container;
            cspParams.KeyNumber = ki.KeyNumber;
            cspParams.ProviderType = PROV_RSA_FULL;
            cspParams.Flags = CspProviderFlags.NoPrompt | CspProviderFlags.UseMachineKeyStore | CspProviderFlags.UseExistingKey;

            try
            {
                // As long as this is the last thing we do, we don't need to worry about disposing during our constructor
                // since this is the only thing we actually dispose.
                _provider = new RSACryptoServiceProvider(cspParams);
            }
            catch (Exception e)
            {
                throw new XRLException( HResult.XONLINE_E_XCRYPTO_KEY_ERROR,
                                        XEvent.Id.XCRYPTO_CRYPTO_KEY_ERROR, 
                                        e, 
                                        "Error loading RSACryptoServiceProvider: Unable to load KeyNumber:{0} in container '{1}', using provider '{2}'", 
                                        cspParams.KeyNumber, 
                                        cspParams.KeyContainerName, 
                                        cspParams.ProviderName);
            }
        }

        public byte[] Sign(byte[] sha1)
        {
            VerifyByteArrayLen(sha1, 20, true, "sha1");

            byte[] signature = _provider.SignHash(sha1, SHA_OID);

            // http://msdn.microsoft.com/en-us/library/system.security.cryptography.rsacryptoserviceprovider.aspx
            // *Interoperation with the Microsoft Cryptographic API (CAPI)*
            // Unlike the RSA implementation in unmanaged CAPI, the RSACryptoServiceProvider class reverses the
            // order of an encrypted array of bytes after encryption and before decryption. By default, data 
            // encrypted by the RSACryptoServiceProvider class cannot be decrypted by the CAPI CryptDecrypt 
            // function and data encrypted by the CAPI CryptEncrypt method cannot be decrypted by the 
            // RSACryptoServiceProvider class.
            //
            // Since we used to implement this with p/Invoke calls into the native CAPI, we reverse the signature
            // in both sign and verify. This makes it work with both the native and managed versions.
            Array.Reverse(signature);

            return signature;
        }

        public bool VerifySignature(byte[] sha1, byte[] sig)
        {
            VerifyByteArrayLen(sha1, 20, true, "sha1");

            // http://msdn.microsoft.com/en-us/library/system.security.cryptography.rsacryptoserviceprovider.aspx
            // *Interoperation with the Microsoft Cryptographic API (CAPI)*
            // Unlike the RSA implementation in unmanaged CAPI, the RSACryptoServiceProvider class reverses the
            // order of an encrypted array of bytes after encryption and before decryption. By default, data 
            // encrypted by the RSACryptoServiceProvider class cannot be decrypted by the CAPI CryptDecrypt 
            // function and data encrypted by the CAPI CryptEncrypt method cannot be decrypted by the 
            // RSACryptoServiceProvider class.
            //
            // Since we used to implement this with p/Invoke calls into the native CAPI, we reverse the signature
            // in both sign and verify. This makes it work with both the native and managed versions.
            //
            // We don't want to muck with the caller's array...
            byte[] localSig = new byte[sig.Length];
            Array.Copy(sig, localSig, sig.Length);
            Array.Reverse(localSig);
            sig = null; // Now we will throw an exception if we use this in the future, rather than having a subtle bug.

            // In light of CL 582970, this line is what the equivalent of what would cause DC requests in that bug
            // so instead of specifying the SHA1_OID, passing in null, as that is the default.
            return _provider.VerifyHash(sha1, null, localSig);
        }

        public byte[] Decrypt(byte[] cipher)
        {
            // NOTE: This may or may not apply. I'm guessing it does--we'll see.
            //
            // http://msdn.microsoft.com/en-us/library/system.security.cryptography.rsacryptoserviceprovider.aspx
            // *Interoperation with the Microsoft Cryptographic API (CAPI)*
            // Unlike the RSA implementation in unmanaged CAPI, the RSACryptoServiceProvider class reverses the
            // order of an encrypted array of bytes after encryption and before decryption. By default, data 
            // encrypted by the RSACryptoServiceProvider class cannot be decrypted by the CAPI CryptDecrypt 
            // function and data encrypted by the CAPI CryptEncrypt method cannot be decrypted by the 
            // RSACryptoServiceProvider class.
            //
            // Since we used to implement this with p/Invoke calls into the native CAPI, we reverse the signature
            // in both sign and verify. This makes it work with both the native and managed versions.
            //
            // We don't want to muck with the caller's array...
            byte[] localCipher = (byte[])cipher.Clone();
            Array.Reverse(localCipher);
            cipher = null; // Now we will throw an exception if we use this in the future, rather than having a subtle bug.

            return _provider.Decrypt(localCipher, true /*fOAEP--controls padding; not positive this is correct*/);
        }

        public byte[] Encrypt(byte[] data)
        {
            // NOTE: This may or may not apply. I'm guessing it does--we'll see.
            //
            // http://msdn.microsoft.com/en-us/library/system.security.cryptography.rsacryptoserviceprovider.aspx
            // *Interoperation with the Microsoft Cryptographic API (CAPI)*
            // Unlike the RSA implementation in unmanaged CAPI, the RSACryptoServiceProvider class reverses the
            // order of an encrypted array of bytes after encryption and before decryption. By default, data 
            // encrypted by the RSACryptoServiceProvider class cannot be decrypted by the CAPI CryptDecrypt 
            // function and data encrypted by the CAPI CryptEncrypt method cannot be decrypted by the 
            // RSACryptoServiceProvider class.
            //
            // Since we used to implement this with p/Invoke calls into the native CAPI, we reverse the signature
            // in both encrypt and decrypt. This makes it work with both the native and managed versions.
            //
            // We don't want to muck with the caller's array...
            byte[] localData = (byte[])data.Clone();
            data = null; // Now we will throw an exception if we use this in the future, rather than having a subtle bug.

            byte[] encryptedArray = _provider.Encrypt(localData, true);
            Array.Reverse(encryptedArray);

            return encryptedArray;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        ~CryptoKey()
        {
            Dispose(false);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (_provider != null)
                {
                    _provider.Clear();
                }
                _disposed = true;
            }
        }

        private void VerifyByteArrayLen(byte[] bytes, int minLen, bool exact, string name)
        {
            if (exact)
            {
                if (bytes.Length != minLen)
                {
                    throw new XRLExceptionWithoutEvent( HResult.E_INVALIDARG, 
                                                        "{0} has length of {1}, but it must be exactly {2}.", 
                                                        name, 
                                                        bytes.Length, 
                                                        minLen );
                }
            }
            else
            {
                if (bytes.Length < minLen)
                {
                    throw new XRLExceptionWithoutEvent( HResult.E_INVALIDARG, 
                                                        "{0} has length of {1}, but it must be at least {2}.", 
                                                        name, 
                                                        bytes.Length, 
                                                        minLen );
                }
            }
        }

        private const int PROV_RSA_FULL = 1;
        private static string SHA_OID = CryptoConfig.MapNameToOID("SHA1");
        private readonly RSACryptoServiceProvider _provider;
        private bool _disposed;            
    }
}



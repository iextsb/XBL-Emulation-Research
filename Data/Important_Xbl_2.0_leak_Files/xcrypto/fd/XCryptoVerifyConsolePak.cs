using System;
using System.Web;
using System.IO;
using System.Security.Cryptography;
using System.Runtime.InteropServices;

using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.utilities2;

namespace xonline.server.xcrypto.fd
{
    internal sealed class XCryptoVerifyConsolePak : XCryptoOperationBase<XCryptoVerifyConsolePakRequest>
    {
        protected override XRLObject2 PerformCryptoAction(XCryptoVerifyConsolePakRequest request, CryptoKey ck)
        {
            XCryptoVerifyConsolePakResponse response = new XCryptoVerifyConsolePakResponse();

            // Get the Sha1 hash of the consoleid and append it with the first 4 bytes of
            // itself, giving us 24 bytes.  Encrypt that with the master activation key
            // (in the nCipher device). This gives us the primary activation key. However, 
            // the console only uses the first 16 bytes of this when encrypting things.
            byte[] hash = ClearPakFromConsoleId(request.consoleId);
            byte[] pak = EncryptWithMasterActivationKey(hash);
            Array.Resize(ref pak, USED_PAK_SIZE);

            // Only do the encryption if we are supposed to do the real pak test. I'm 
            // doing this test after we call into native side we we get "end-do-end" 
            // testing.
            if (Config.GetBoolSetting(Setting.xcrypto_DoRealPakTest))
            {
                try
                {
                    // Encrypt the clear data with the pak and compare it with the encrypted
                    // data. This will tell us whether the appropriate pak was used for this 
                    // request.
                    byte[] pakEncryptedByUs = EncryptWithPak(request.clear.data, pak);
                    response.verified = ArrayUtil.CompareArrays(pakEncryptedByUs, request.pakEncrypted.data);
                }
                finally
                {
                    Array.Clear(pak, 0, pak.Length);
                }
            }
            else
            {
                response.verified = true;
            }
            return response;
        }

        private static byte[] ClearPakFromConsoleId(UInt64 consoleId)
        {
            SHA1 sha1 = new SHA1Managed();
            byte[]  hash = sha1.ComputeHash(BitConverter.GetBytes(consoleId));
            int origSize = hash.Length;
            Array.Resize(ref hash, WHOLE_PAK_SIZE);
            Array.ConstrainedCopy(hash, 0, hash, origSize, WHOLE_PAK_SIZE - origSize);
            return hash;
        }

        private static byte[] EncryptWithMasterActivationKey(byte[] hash)
        {
            byte[] cipher = new byte[hash.Length];
            UInt32 cipherLen = 0;

            // TODO: Real KeyApp, KeyName and keyType and encryptType
            UInt32 ret = NCW_EncryptBlobWithKey(KEY_APP, KEY_NAME, KEY_TYPE, ENCRYPT_TYPE, hash, (UInt32)hash.Length, cipher, ref cipherLen, (UInt32)cipher.Length);
            if (ret != 0)
            {
                throw new XRLException( HResult.XONLINE_E_XCRYPTO_NCIPHER_ERROR,
                                        XEvent.Id.XCRYPTO_NCIPHER_ERROR,                                
                                        "NCW_EncryptBlobWithKey failed with NCERROR error code of {0}.", 
                                        ret );
            }
            if (cipherLen != cipher.Length)
            {
                throw new XRLException( HResult.XONLINE_E_XCRYPTO_NCIPHER_ERROR,
                                        XEvent.Id.XCRYPTO_NCIPHER_ERROR,
                                        "Cipherlenth mismatch with NCW_EncryptBlobWithKey. Expected size = {0}; Returned size = {0}", 
                                        cipher.Length, 
                                        cipherLen );
            }
            return cipher;
        }

        [DllImport("NCipherWrap.dll", BestFitMapping = false, ThrowOnUnmappableChar = true)]
        private static extern UInt32 NCW_EncryptBlobWithKey(
            [MarshalAs(UnmanagedType.LPStr)]
            string szKeyApp,
            [MarshalAs(UnmanagedType.LPStr)]
            string szKeyName,
            Int32 keyType,
            Int32 encryptType,
            byte[] pbPlainText,
            UInt32 cbPlainText,
            byte[] pbCipherText,
            ref UInt32 pcbCipherText,
            UInt32 cbCipherTextBuffer);
        private const string KEY_APP = "xbox";
        private const string KEY_NAME = "MasterActivationKey";
        private const Int32 KEY_TYPE = 3; // NCKEY_TYPE_SYMMETRIC
        private const Int32 ENCRYPT_TYPE = 2; // NCENCRYPT_TYPE_3DES

        private static byte[] EncryptWithPak(byte[] clear, byte[] pak)
        {
            using (SymmetricAlgorithm sa = new RijndaelManaged())
            {
                sa.Padding = PaddingMode.None;
                sa.Mode = CipherMode.ECB;

                using (ICryptoTransform encryptor = sa.CreateEncryptor(pak, new byte[sa.IV.Length]))
                {
                    byte[] encrypted = new byte[clear.Length];
                    using (MemoryStream ms = new MemoryStream(encrypted))
                    {
                        using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                        {
                            cs.Write(clear, 0, clear.Length);
                        }
                    }
                    return encrypted;
                }
            }
        }

        const int WHOLE_PAK_SIZE = 24;
        const int USED_PAK_SIZE = 16;
    }
}


using System.Security.Cryptography;

namespace ServerTestFramework.LiveService.Auth
{
    public class XmacsKeys
    {
        static XmacsKeys()
        {
            AuthClientBase.InitializeKerbClient();
        }

        /// <summary> Encrypts data using the default xmacs public key. </summary>
        public static byte[] Encrypt(byte[] data)
        {
            if (XmacsClient.UseXmacsTestKey())
            {
                return EncryptWithTestKey(data);
            }
            else
            {
                return EncryptWithRealKey(data);
            }
        }

        /// <summary> Encrypts data using the test xmacs public key. </summary>
        public static byte[] EncryptWithTestKey(byte[] data)
        {
            byte []outBuff=new byte[256];
            System.Array.Copy(data, 0, outBuff, 0, data.Length);

            uint encDataUsed=(uint)data.Length;
            kcl_EncryptWithXmacsTestKey(outBuff, ref encDataUsed, (uint)outBuff.Length);

            if ((int)encDataUsed!=outBuff.Length)
            {
                throw new System.Exception("Encrypted data is a different length than the buffer. (Should this ever happen?)");
            }

            return outBuff;
        }

        /// <summary> Encrypts data using the real xmacs public key. </summary>
        public static byte[] EncryptWithRealKey(byte[] data)
        {
            byte []outBuff=new byte[256];
            System.Array.Copy(data, 0, outBuff, 0, data.Length);

            uint encDataUsed=(uint)data.Length;
            kcl_EncryptWithXmacsKey(outBuff, ref encDataUsed, (uint)outBuff.Length);

            if ((int)encDataUsed!=outBuff.Length)
            {
                throw new System.Exception("Encrypted data is a different length than the buffer. (Should this ever happen?)");
            }

            return outBuff;
        }

        //kerbclient calls (return value is pointless, .NET throws if nonzero)
        [System.Runtime.InteropServices.DllImport("kerbclient2.dll", EntryPoint="kcl_EncryptWithXmacsTestKey", PreserveSig=false)]
        private static extern uint kcl_EncryptWithXmacsTestKey(
            byte[]   pbMessage,
            ref uint cbMessage,
            uint     pbMessageMaxSize);

        [System.Runtime.InteropServices.DllImport("kerbclient2.dll", EntryPoint="kcl_EncryptWithXmacsKey", PreserveSig=false)]
        private static extern uint kcl_EncryptWithXmacsKey(
            byte[]   pbMessage,
            ref uint cbMessage,
            uint     pbMessageMaxSize);
    };

    public class ConsoleKeys
    {
        static ConsoleKeys()
        {
            AuthClientBase.InitializeKerbClient();
        }

        /// <summary> Does a SHA1 hash on certificateData (must be a XE_CONSOLE_CERTIFICATE), and generates a signature from that using the xenon test master signing key. </summary>
        public static byte[] GenerateCertificateSignature(byte[] data)
        {
            byte []outBuff=new byte[256];
            uint buffUsed=(uint)outBuff.Length;
            kcl_GenerateConsoleCertificateSignature(data, outBuff, ref buffUsed);

            if ((int)buffUsed!=outBuff.Length)
            {
                throw new System.Exception("Signature data is a different length than the buffer. (Should this ever happen?)");
            }

            return outBuff;
        }

        /// <summary> Signs data from a sha1 hash using the common test xenon console key and returns it. </summary>
        public static byte[] SignHashWithConsoleKey(byte[] shaHashedData)
        {
            byte []outBuff=new byte[128];
            uint buffUsed=(uint)outBuff.Length;
            kcl_SignHashWithConsoleKey(shaHashedData, (uint)shaHashedData.Length, outBuff, ref buffUsed);

            if ((int)buffUsed!=outBuff.Length)
            {
                throw new System.Exception("Signature data is a different length than the buffer. (Should this ever happen?)");
            }

            return outBuff;
        }

        /// <summary> Signs data from a sha1 hash using a specific xenon console key and returns it. </summary>
        public static byte[] SignHashWithConsoleCspBlob(byte[] shaHashedData, byte []rsaCspBlob)
        {
            byte []outBuff=new byte[128];
            uint buffUsed=(uint)outBuff.Length;
            kcl_SignHashWithConsoleCspBlob(shaHashedData, (uint)shaHashedData.Length, rsaCspBlob, (uint)rsaCspBlob.Length, outBuff, ref buffUsed);

            if ((int)buffUsed!=outBuff.Length)
            {
                throw new System.Exception("Signature data is a different length than the buffer. (Should this ever happen?)");
            }

            return outBuff;
        }

        /// <summary> Generates a csp blob representing a new public/private console key pair that is used in the xenon console certificate. </summary>
        public static byte[] GenerateConsoleKeyPairCspBlob(out byte []exponent, out byte []modulus)
        {
            byte []outBuff=new byte[2048];
            uint buffUsed=(uint)outBuff.Length;

            exponent=new byte[4];
            modulus=new byte[128];
            kcl_GenerateConsoleKeyPairCspBlob(outBuff, ref buffUsed, exponent, modulus);

            System.Array.Resize(ref outBuff, (int)buffUsed);

            return outBuff;
        }

        //kerbclient calls (return value is pointless, .NET throws if nonzero)
        [System.Runtime.InteropServices.DllImport("kerbclient2.dll", EntryPoint="kcl_GenerateConsoleCertificateSignature", PreserveSig=false)]
        private static extern uint kcl_GenerateConsoleCertificateSignature(
            byte []pCertificate,
            byte []pSignatureBuffer,
            ref uint signatureBufferLength);

        [System.Runtime.InteropServices.DllImport("kerbclient2.dll", EntryPoint="kcl_SignHashWithConsoleKey", PreserveSig=false)]
        private static extern uint kcl_SignHashWithConsoleKey(
            byte []pbSha1,
            uint cbSha1,
            byte []pbSignature,
            ref uint pcbSignature);

        [System.Runtime.InteropServices.DllImport("kerbclient2.dll", EntryPoint="kcl_SignHashWithConsoleCspBlob", PreserveSig=false)]
        private static extern uint kcl_SignHashWithConsoleCspBlob(
            byte []pbSha1,
            uint cbSha1,
            byte []pbCspBlob,
            uint cbCspBlob,
            byte []pbSignature,
            ref uint pcbSignature);

        [System.Runtime.InteropServices.DllImport("kerbclient2.dll", EntryPoint="kcl_GenerateConsoleKeyPairCspBlob", PreserveSig=false)]
        private static extern uint kcl_GenerateConsoleKeyPairCspBlob(
            byte []pbCspBlob,
            ref uint pcbCspBlob,
            byte []pbPublicKeyExponent,
            byte []pbPublicKeyModulus);
    };

    public class KdcCrypto
    {
        static KdcCrypto()
        {
            AuthClientBase.InitializeKerbClient();
        }

        public const uint TIMESTAMP_SALT                  = 1;
        public const uint TICKET_SALT                     = 2;
        public const uint AS_REP_SALT                     = 3;
        public const uint TGS_REQ_SESSKEY_SALT            = 4;
        public const uint TGS_REQ_SUBKEY_SALT             = 5;
        public const uint TGS_REQ_AP_REQ_AUTH_CKSUM_SALT  = 6;
        public const uint TGS_REQ_AP_REQ_AUTH_SALT        = 7;
        public const uint TGS_REP_SALT                    = 8;
        public const uint TGS_REP_SUBKEY_SALT             = 9;
        public const uint AP_REQ_AUTH_CKSUM_SALT          = 10;
        public const uint AP_REQ_AUTH_SALT                = 11;
        public const uint AP_REP_SALT                     = 12;
        public const uint PRIV_SALT                       = 13;
        public const uint CRED_SALT                       = 14;
        public const uint SAFE_SALT                       = 15;
        public const uint NON_SALT                        = 16;
        public const uint NON_CKSUM_SALT                  = 17;
        public const uint ERROR_SALT                      = 18;
        public const uint KDC_ISSUED_CKSUM_SALT           = 19;
        public const uint MANDATORY_TKT_EXT_CKSUM_SALT    = 20;
        public const uint AUTH_DATA_TKT_EXT_CKSUM_SALT    = 21;
        public const uint PA_COMPOUND_IDENTITY_SALT       = 1024;
        public const uint KDC_REQ_NONCE_CKSUM_SALT        = 1026;
        public const uint PA_CLIENT_VER_SALT              = 1027;
        public const uint PA_XBOX_SERVICE_REQUEST_SALT    = 1201;
        public const uint PA_XBOX_SERVICE_ADDRESS_SALT    = 1202;
        public const uint PA_XBOX_ACCOUNT_CREATION_SALT   = 1203;
        public const uint PA_PC_ACCOUNT_CREATION_SALT     = 1204;
        public const uint PA_PC_ACCOUNT_CREATION_REP_SALT = 1205;
        public const uint PA_PASSPORT_AUTHENTICATION_SALT = 1206;

        public const int HmacCryptoOverhead = 24; //24 bytes of overhead for encryption/checksum

        /// <summary> Encrypts data using "rc4 hmac". </summary>
        public static byte[] RC4HMACEncrypt(byte []data, byte []key, uint saltType)
        {
            byte []outBuff=new byte[data.Length+HmacCryptoOverhead];
            uint outBuffSize=(uint)outBuff.Length;
            kcl_RC4HmacEncrypt(key, (uint)key.Length, saltType, data, (uint)data.Length, outBuff, ref outBuffSize);

            if ((int)outBuffSize!=outBuff.Length)
            {
                throw new System.Exception("Output data is a different length than the passed in buffer. (Should this ever happen?)");
            }

            return outBuff;
        }

        /// <summary> Decrypts data using "rc4 hmac", key and salt. </summary>
        public static byte[] RC4HMACDecrypt(byte []data, byte []key, uint saltType)
        {
            byte []outBuff=new byte[data.Length-HmacCryptoOverhead];
            uint outBuffSize=(uint)outBuff.Length;
            kcl_RC4HmacDecrypt(key, (uint)key.Length, saltType, data, (uint)data.Length, outBuff, ref outBuffSize);

            if ((int)outBuffSize!=outBuff.Length)
            {
                throw new System.Exception("Output data is a different length than the passed in buffer. (Should this ever happen?)");
            }

            return outBuff;
        }

        /// <summary> Decrypts data using a key, salt, and an nonce. </summary>
        public static byte[] RC4HMACDecryptUsingNonce(byte []data, byte []key, uint nonce, uint saltType)
        {
            byte []outBuff=new byte[data.Length-HmacCryptoOverhead];
            uint outBuffSize=(uint)outBuff.Length;
            kcl_RC4HMacDecryptUsingNonceAndKey(outBuff, ref outBuffSize, data, (uint)data.Length,  key, (uint)key.Length, nonce, saltType);

            if ((int)outBuffSize!=outBuff.Length)
            {
                throw new System.Exception("Output data is a different length than the passed in buffer. (Should this ever happen?)");
            }

            return outBuff;
        }

        /// <summary> Encrypts data using a key, salt, and an nonce. </summary>
        public static byte[] RC4HMACEncryptUsingNonce(byte []data, byte []key, uint nonce, uint saltType)
        {
            byte []outBuff=new byte[data.Length+HmacCryptoOverhead];
            uint outBuffSize=(uint)outBuff.Length;
            kcl_RC4HMacEncryptUsingNonceAndKey(outBuff, ref outBuffSize, data, (uint)data.Length,  key, (uint)key.Length, nonce, saltType);

            if ((int)outBuffSize!=outBuff.Length)
            {
                throw new System.Exception("Output data is a different length than the passed in buffer. (Should this ever happen?)");
            }

            return outBuff;
        }

        /// <summary> Generates a signature, using a key and an nonce. </summary>
        public static byte[] GenerateHMAC4SignatureUsingNonceAndKey(byte []data, byte []key, uint nonce)
        {
            byte []sig=new byte[20];
            kcl_GenerateSignatureUsingNonceAndKey(sig, (uint)sig.Length, data, (uint)data.Length, key, (uint)key.Length, nonce);
            return sig;
        }

        /// <summary> Computes a compound identity key used for the askdc when the compound identity preauth is present. </summary>
        public static byte[] ComputeCompoundIdentityKey(byte []clientKey, byte []sessionKey)
        {
            byte []outBuff=new byte[16];
            uint outBuffSize=(uint)outBuff.Length;
            kcl_ComputeCompoundIdentityKey(clientKey, (uint)clientKey.Length, sessionKey, (uint)sessionKey.Length, outBuff, ref outBuffSize);

            if ((int)outBuffSize!=outBuff.Length)
            {
                throw new System.Exception("Output data is a different length than the passed in buffer. (Should this ever happen?)");
            }

            return outBuff;
        }

        /// <summary> Computes a principal key used to encrypt the pc account creation preauth, from the passport ticket session key and the pc nonce. </summary>
        public static byte[] ComputePCPrincipalKey(byte []sessionKey, ulong pcNOnce)
        {
            byte []nonceBytes=System.BitConverter.GetBytes(pcNOnce);

            byte []outBuff=new byte[16];
            uint outBuffSize=(uint)outBuff.Length;
            kcl_ComputePCPrincipalKey(sessionKey, (uint)sessionKey.Length, nonceBytes, (uint)nonceBytes.Length, outBuff, ref outBuffSize);

            if ((int)outBuffSize!=outBuff.Length)
            {
                throw new System.Exception("Output data is a different length than the passed in buffer. (Should this ever happen?)");
            }

            return outBuff;
        }

        // --

        //kerbclient calls (return value is pointless, .NET throws if nonzero)
        [System.Runtime.InteropServices.DllImport("kerbclient2.dll", EntryPoint="kcl_RC4HmacEncrypt", PreserveSig=false)]
        private static extern uint kcl_RC4HmacEncrypt(
            byte[] pbKey,
            uint KeySize,
            uint MessageType,
            byte []pbInput,
            uint cbInput,
            byte[] pbOutput,
            ref uint pcbOutput);

        [System.Runtime.InteropServices.DllImport("kerbclient2.dll", EntryPoint="kcl_RC4HmacDecrypt", PreserveSig=false)]
        private static extern uint kcl_RC4HmacDecrypt(
            byte[] pbKey,
            uint KeySize,
            uint MessageType,
            byte []pbInput,
            uint cbInput,
            byte[] pbOutput,
            ref uint pcbOutput);

        [System.Runtime.InteropServices.DllImport("kerbclient2.dll", EntryPoint="kcl_RC4HMacEncryptUsingNonceAndKey", PreserveSig=false)]
        private static extern uint kcl_RC4HMacEncryptUsingNonceAndKey(
            byte[] outData,
            ref uint inoutDataLength,
            byte[] data,
            uint dataLength,
            byte[] keyBytes,
            uint keyLength,
            uint nonce,
            uint messageType);

        [System.Runtime.InteropServices.DllImport("kerbclient2.dll", EntryPoint="kcl_RC4HMacDecryptUsingNonceAndKey", PreserveSig=false)]
        private static extern uint kcl_RC4HMacDecryptUsingNonceAndKey(
            byte[] outData,
            ref uint inoutDataLength,
            byte[] data,
            uint dataLength,
            byte[] keyBytes,
            uint keyLength,
            uint nonce,
            uint messageType);

        [System.Runtime.InteropServices.DllImport("kerbclient2.dll", EntryPoint="kcl_GenerateSignatureUsingNonceAndKey", PreserveSig=false)]
        private static extern uint kcl_GenerateSignatureUsingNonceAndKey(
            byte[] outSignature,
            uint outSignatureLength,
            byte[] data,
            uint dataLength,
            byte[] keyBytes,
            uint keyLength,
            uint nonce);

        [System.Runtime.InteropServices.DllImport("kerbclient2.dll", EntryPoint="kcl_ComputeCompoundIdentityKey", PreserveSig=false)]
        private static extern uint kcl_ComputeCompoundIdentityKey(
            byte []pbClientKey,
            uint cbClientKey,
            byte []pbSessionKey,
            uint cbSessionKey,
            byte []pbCompoundKey,
            ref uint pcbCompoundKey);

        [System.Runtime.InteropServices.DllImport("kerbclient2.dll", EntryPoint="kcl_ComputePCPrincipalKey", PreserveSig=false)]
        private static extern uint kcl_ComputePCPrincipalKey(
            byte []pbSessionKey,
            uint cbSessionKey,
            byte []pbPCNonce,
            uint cbPCNOnce,
            byte []pbPrincipalKey,
            ref uint pcbPrincipalKey);
    }
}

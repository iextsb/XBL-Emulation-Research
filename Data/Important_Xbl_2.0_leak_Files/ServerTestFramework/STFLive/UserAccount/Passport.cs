using System;
using System.Collections;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Text;
using System.Web.Services.Protocols;
using System.Xml;

using xonline.common.config;
using xonline.common.service;

//using xonline.common.config;
//using xonline.common.mgmt;
//using xonline.common.service;
//using xonline.common.billing.passport;

namespace ServerTestFramework.LiveService.UserAccount
{
    // Standard Passport client implementation
    public class PassportTestClient
    {
        private static class PassportServiceData
        {
            private static object InitializationLock = new object();
            private static volatile bool _initialized = false;
            public static bool Initialized
            {
                get
                {
                    return _initialized;
                }
            }

            public static UInt32 PublicExponent;
            public static byte[] Modulus;
            public static byte[] Digest = new byte[XOn.XONLINE_PASSPORT_PUBLIC_KEY_DIGEST_LEN];
            public static string LoginTokenRequest;
            public static string LoginTokenRequestMsn;

            public static void Initialize()
            {
                if (!_initialized)
                {
                    lock (InitializationLock)
                    {
                        if (!_initialized)
                        {
                            UacsCommon.XePassportGetEncryptedProxyParameters(XOn.XONLINE_PASSPORT_LOGIN_MESSENGER_SERVICE_ID,
                               out PublicExponent, out Modulus, out Digest, out LoginTokenRequestMsn);
                            UacsCommon.XePassportGetEncryptedProxyParameters(XOn.XONLINE_PASSPORT_LOGIN_XBOXLIVE_SERVICE_ID, 
                                out PublicExponent, out Modulus, out Digest, out LoginTokenRequest);
                            _initialized = true;
                        }
                    }
                }
            }
        }

        public void Init()
        {
            PassportServiceData.Initialize();
        }

        public void GenerateEncryptedLoginParts(
            string passw,
            out byte[] encSesKey,
            out byte[] encPassw,
            out byte[] encReq
            )
        {
            _GenerateEncryptedLoginParts(
                        passw,
                        XOn.XONLINE_PASSPORT_LOGIN_XBOXLIVE_SERVICE_ID,
                        out encSesKey,
                        out encPassw,
                        out encReq);
        }

        // not used
        public void GenerateEncryptedLoginPartsMsn(
            string passw,
            out byte[] encSesKey,
            out byte[] encPassw,
            out byte[] encReq
            )
        {
            _GenerateEncryptedLoginParts(
                        passw,
                        XOn.XONLINE_PASSPORT_LOGIN_MESSENGER_SERVICE_ID,
                        out encSesKey,
                        out encPassw,
                        out encReq);
        }
        
        public void GenerateEncryptedLoginPartsMsnCustom(
            string passw,
            out byte[] encSesKey,
            out byte[] encPassw,
            out byte[] encReq
            )
        {
            _GenerateEncryptedLoginParts(
                        passw,
                        -1,
                        out encSesKey,
                        out encPassw,
                        out encReq);
        }
        
        private void _GenerateEncryptedLoginParts(
            string passw,
            int serviceId,
            out byte[] encSesKey,
            out byte[] encPassw,
            out byte[] encReq
            )
        {
            SHA1Managed shafn = new SHA1Managed();

            // Generate a random session key
            RandomNumberGenerator rand = RandomNumberGenerator.Create();
            byte[] _sessionKey = new byte[24];
            rand.GetBytes(_sessionKey);
            
            // Use Iv = 0
            byte[] iv = new byte[8]; 

            // Encript session key using passport public key
            encSesKey = EncryptWithPassportPublicKey(_sessionKey);

            // Format timestamp
            DateTime now = DateTime.UtcNow;
            byte[] timestamp = Encoding.UTF8.GetBytes(now.ToString("yyyy-MM-ddTHH:mm:ssZ"));

            // Calculate password message using the following scheme:
            // shaPassw = SHA1_hash(Password + timestamp + SHA1_hash(PP public key))
            // PasswordCiphervalue= Base64(Encrypt-SessionKey_S(shaPassw+timestamp))
            BinaryWriter bw = new BinaryWriter(new MemoryStream(256));
            bw.Write(Encoding.UTF8.GetBytes(passw));
            bw.Write(timestamp);
            bw.Write(PassportServiceData.Digest);
            byte[] passwblob = ((MemoryStream)bw.BaseStream).ToArray();
            byte[] shaPassw = shafn.ComputeHash(passwblob);

            bw = new BinaryWriter(new MemoryStream(256));
            bw.Write(shaPassw);
            bw.Write(timestamp);
            byte[] shaTsBlob = ((MemoryStream)bw.BaseStream).ToArray(); 
            
            byte[] encShaTsBlob = EncryptWith3Des(_sessionKey, iv, shaTsBlob);
            encPassw = encShaTsBlob;

            // Request
            switch(serviceId)
            {
                case -1:
                    string _loginTokenRequestMsnCustom = string.Format(_loginTokenRequestTemplate, Config.GetSetting(Setting.passport_siteAddressMsn), "?id=730&amp;tw=40&amp;fs=1&amp;kpp=1&amp;kv=4&amp;ver=2.1.6000.1&amp;rn=bzYirt7s");
                    encReq = EncryptWith3Des(_sessionKey, iv, Encoding.UTF8.GetBytes(_loginTokenRequestMsnCustom));
                    break;
                case XOn.XONLINE_PASSPORT_LOGIN_MESSENGER_SERVICE_ID:
                    encReq = EncryptWith3Des(_sessionKey, iv, Encoding.UTF8.GetBytes(PassportServiceData.LoginTokenRequestMsn));
                    break;
                default :
                    encReq = EncryptWith3Des(_sessionKey, iv, Encoding.UTF8.GetBytes(PassportServiceData.LoginTokenRequest));
                    break;
            }
        }

        public void GenerateEncryptedCredentials(
            string oldPassword,
            string newPassword,
            string secretAnswer,
            out byte[] encryptedCredentials
            )
        {
            byte[] binOldPassword  = Encoding.ASCII.GetBytes(oldPassword);
            byte[] binPassword     = Encoding.ASCII.GetBytes(newPassword);
            byte[] binSecretAnswer = Encoding.Unicode.GetBytes(secretAnswer);

            BinaryWriter bw = new BinaryWriter(new MemoryStream(200));
            bw.Write((byte)1); // Version of the encryption scheme
            bw.Write((byte)1); // Version of the format of the plaintext string
            bw.Write((byte)binPassword.Length); // Size of password in bytes
            bw.Write(binPassword); // Password in ascii
            bw.Write((byte)binSecretAnswer.Length); // Size of secret-answer in bytes
            bw.Write(binSecretAnswer); // secret-answer in unicode
            bw.Write((byte)binOldPassword.Length); // Size of old-password.
            bw.Write(binOldPassword); // old-password in ascii

            byte[] credentials = ((MemoryStream)bw.BaseStream).ToArray();

            // Encrypt 
            encryptedCredentials = EncryptWithPassportPublicKey(credentials);
        }

        static protected byte[] EncryptWith3Des(byte[] key, byte[] iv, byte[] data)
        {
            TripleDESCryptoServiceProvider tdes = new TripleDESCryptoServiceProvider();
            MemoryStream ms = new MemoryStream(1024);
            CryptoStream cs = new CryptoStream(ms, tdes.CreateEncryptor(key, iv), CryptoStreamMode.Write);
            cs.Write(data, 0, data.Length);
            cs.Close();
            return ms.ToArray();
        }

        protected byte[] EncryptWithPassportPublicKey(byte[] data)
        {
            byte[] _modulus = PassportServiceData.Modulus;
            uint _pubexp = PassportServiceData.PublicExponent;
            // Managed RSA provider expects key data in big endian order
            byte[] rmodulus = DuplicateAndReverse(_modulus);
            byte[] rpubexp  = new byte[] { 
                                             (byte) ((_pubexp & 0xFF000000)>>24),
                                             (byte) ((_pubexp & 0xFF0000)>>16),
                                             (byte) ((_pubexp & 0xFF00)>>8),
                                             (byte) (_pubexp & 0xFF)
                                         };

            // Load up key            
            RSACryptoServiceProvider rsa = new RSACryptoServiceProvider();
            RSAParameters keyInfo = new RSAParameters();
            keyInfo.Modulus  = rmodulus;
            keyInfo.Exponent = rpubexp;
            rsa.ImportParameters(keyInfo);

            // Calculate the max size of message bytes that can be encrypted
            // in one block of cipher text and the number of blocks necessary
            // to encrypt the whole thing
            int msgblocksize  = _modulus.Length - 2 - 2 * 20;
            int blockcount    = (data.Length / msgblocksize) + ((data.Length % msgblocksize) != 0 ? 1 : 0);
            
            // Encrypt
            MemoryStream ciphertext = new MemoryStream(blockcount * _modulus.Length);
            byte[] msgblock = new byte[msgblocksize];
            int dataleft = data.Length;
            for(int i=0; i < blockcount; i++)
            {
                int size = Math.Min(dataleft, msgblocksize);
                if(size != msgblock.Length)
                    msgblock = new byte[size];

                Buffer.BlockCopy(data, i * msgblocksize, msgblock, 0, size);
                byte[] cipherblock = rsa.Encrypt(msgblock, true);
                Array.Reverse(cipherblock);
                ciphertext.Write(cipherblock, 0, cipherblock.Length);
                dataleft -= size;
            }

            return ciphertext.ToArray();
        }

        // Copy buffer and reverse it at the same time
        protected byte[] DuplicateAndReverse(byte[] bin)
        {
            byte[] rdup = new byte[bin.Length];
            
            int rduplength = rdup.Length;
            for(int i=0; i < bin.Length; i++)
            {
                rdup[rduplength - i - 1] = bin[i];
            }

            return rdup;
        }
        

        protected string _loginTokenRequestTemplate = 
            "<ps:EncryptedRequest"+
            "    xmlns:ps='http://schemas.microsoft.com/Passport/SoapServices/EncProxyV1'"+
            "    xmlns:wst='http://schemas.xmlsoap.org/ws/2004/04/trust'"+
            "    xmlns:wsp='http://schemas.xmlsoap.org/ws/2002/12/policy'"+
            "    xmlns:wsa='http://schemas.xmlsoap.org/ws/2004/03/addressing'"+
            "    xmlns:wsse='http://schemas.xmlsoap.org/ws/2003/06/secext'>"+
            "    <wst:RequestSecurityToken>"+
            "        <wst:RequestType>"+
            "            http://schemas.xmlsoap.org/ws/2004/04/security/trust/Issue"+
            "        </wst:RequestType>"+
            "        <wsp:AppliesTo>"+
            "            <wsa:EndpointReference>"+
            "                <wsa:Address>{0}</wsa:Address>"+
            "            </wsa:EndpointReference>"+
            "        </wsp:AppliesTo>"+
            "        <wsse:PolicyReference URI='{1}'/>"+
            "    </wst:RequestSecurityToken>"+
            "</ps:EncryptedRequest>";
    }
}

using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web;
using System.Web.Caching;
using System.Web.Services;
using System.Web.Services.Protocols;
using System.Xml;
using System.Xml.Serialization;

using STF.common.config;
using STF.common.mgmt;
using STF.common.service;
using STF.common.utilities;

namespace STF.common.crypto
{
    public class MusicnetToken
    {
        private static RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider();


        public static string GetMusicNetAuthToken(ulong userPuid)
        {
            return GetMusicNetAuthToken(userPuid.ToString("x"));
        }


        public static string GetMusicNetAuthToken(string customerId)
        {
            // get timestamp
            string utcNow = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ssUTC");

            // generate random salt
            int saltLength = Config.GetIntSetting("crux_MusicNetTokenSaltLen");
            byte[] salt = new byte[saltLength];
            rng.GetBytes(salt);

            // generate random IV
            byte[] iv = new byte[16];
            rng.GetBytes(iv);

            // build the encrypted token
            string token = GetMusicNetAuthToken(customerId, utcNow, salt, iv);

            return token;
        }


        public static string GetMusicNetAuthToken(string customerId, string utcNow, byte[] salt, byte[] iv)
        {
            int keyType = Config.GetIntSetting("crux_MusicNetAESKeyType");
            int keyVersion = Config.GetIntSetting("crux_MusicNetAESKeyVer");

            byte[] key = null;

            // get the raw MusicNet key
            try
            {
                key = CryptoReader.GetKey(keyType, keyVersion);
            }
            catch (Exception e)
            {
                HResult hr = HResult.XONLINE_E_UODB_KEY_NOT_FOUND;

                string msg = "GetMusicNetAuthToken: failed to load MusicNet key from UODB.  Verify that xkeymgr been run to add key type 20 to UODB.\r\nException: " + e;

                Xom.Trace(XomAreaName.cryptotools, LogLevel.L_ERROR, msg );

                throw new XRLException( hr, XEvent.Id.CRUX_MUSICNET_KEY_LOAD_ERROR, msg );
            }

            string authToken = GetMusicNetAuthToken(key, customerId, utcNow, salt, iv);
            
            return authToken;
        }


        public static string GetMusicNetAuthToken(byte[] key, string customerId, string utcNow, byte[] salt, byte[] iv)
        {
            Xom.Trace(XomAreaName.cryptotools, LogLevel.L_LOW, "ArgoSignIn.GetMusicNetAuthToken: generating authtoken for user: 0x" + customerId);

            string token =
                  Config.GetSetting("crux_MusicNetTokenMagicString") // "TKN"
                + customerId                                         // xuid
                + "|"
                + utcNow;

            Xom.Trace(XomAreaName.cryptotools, LogLevel.L_LOW, "GetMusicNetAuthToken: token: " + token);

            byte[] payload = Encoding.ASCII.GetBytes(token);

            // plaintext is composed of the salt + payload
            byte[] plainText = new byte[salt.Length + payload.Length];

            // first, the salt
            salt.CopyTo(plainText, 0);

            // next, the payload itself
            payload.CopyTo(plainText, salt.Length);

            // encrypt the plain text
            byte[] cipherText = null;
            AesUtil.Encrypt(plainText, key, iv, out cipherText);

            // token = Base64.Encode(iv + cipherText)

            byte[] tokenBytes = new byte[iv.Length + cipherText.Length];
            iv.CopyTo(tokenBytes, 0);
            cipherText.CopyTo(tokenBytes, iv.Length);

            string authToken = Convert.ToBase64String(tokenBytes);

            return authToken;
        }
    }
}

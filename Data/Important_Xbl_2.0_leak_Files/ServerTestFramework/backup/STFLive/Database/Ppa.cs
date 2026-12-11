using System;
using System.Security.Cryptography;
using System.Text;
using System.IO;

namespace ServerTestFramework.Database
{
    public class Ppa
    {
        public const int XONLINE_GAMERTAG_SIZE = 16;
        public static SHA1 sha = new SHA1Managed();

        private static byte[] MakeHashableName(string s)
        {
            byte[] tempbytes = new ASCIIEncoding().GetBytes(s.ToUpper());

            byte[] data = new byte[16];
            tempbytes.CopyTo(data, 0);

            return data;
        }

        public static byte[] CalculateNameSha(string s)
        {
            return sha.ComputeHash(MakeHashableName(s));
        }

        public static byte[] CalculateVoucherSha(string s)
        {
            // Format:  nnnnn-nnnnn-nnnnn-nnnnn-nnnnn\0
            // Must be unicode, not ascii
            // Don't forget the null terminator
            // Must be uppercase
            // Must have "-" every 5 characters
            byte[] data = new UnicodeEncoding().GetBytes(s.ToUpper() + "\0");
            return sha.ComputeHash(data);
        }

        public static byte[] GenSppa1(string name, byte[] key)
        {
            byte[] hashablename = MakeHashableName(name);

            // Compute SPPA1
            HMACSHA1 hmac = new HMACSHA1(key);
            CryptoStream cs = new CryptoStream(Stream.Null, hmac, CryptoStreamMode.Write);
            cs.Write(hashablename, 0, hashablename.Length);
            cs.Close();

            SHA1 sha = new SHA1Managed();
            byte[] shahmac = sha.ComputeHash(hmac.Hash);
            hmac.Clear();
            sha.Clear();
            return shahmac;
        }

        public static byte[] GenPpa2(string name, byte[] key)
        {
            byte[] hashablename = MakeHashableName(name);
            byte[] doublename = new byte[32];
            hashablename.CopyTo(doublename, 0);
            hashablename.CopyTo(doublename, 16);

            HMACSHA1 hmac = new HMACSHA1(key);
            byte[] longppa2 = hmac.ComputeHash(doublename);
            hmac.Clear();

            byte[] ppa2 = new byte[8];
            for (int i = 0; i < 8; i++)
                ppa2[i] = longppa2[i];

            return ppa2;
        }

        private static byte[] TruncateBytes(byte[] b, int length)
        {
            byte[] t = new byte[length];
            for (int i = 0; i < t.Length; i++)
            {
                t[i] = b[i];
            }
            return t;
        }

        public static byte[] DecryptKeyWithKek(byte[] iv, byte[] encData)
        {

            byte[] kek = ServerTestFramework.LiveService.Auth.ServiceKeys.GetServiceKey(ServerTestFramework.LiveService.Auth.ServiceKeys.Key_KEK);
            RijndaelManaged aes = new RijndaelManaged();
            aes.BlockSize = 128;
            aes.KeySize = 256;
            aes.Padding = PaddingMode.None;

            // create a buffer for the raw data
            byte[] rawKey = new byte[encData.Length];

            MemoryStream ms = new MemoryStream(rawKey);
            ICryptoTransform cryptTrans = aes.CreateDecryptor(kek, iv);
            CryptoStream cs = new CryptoStream(ms, cryptTrans, CryptoStreamMode.Write);
            cs.Write(encData, 0, encData.Length);
            cs.Close();
            return rawKey;
        }

        public static byte[] DecryptKey(byte[] kek, byte[] iv, byte[] encData)
        {

            RijndaelManaged aes = new RijndaelManaged();
            aes.BlockSize = 128;
            aes.KeySize = 256;
            aes.Padding = PaddingMode.None;
            // create a buffer for the raw data
            byte[] rawKey = new byte[encData.Length];

            MemoryStream ms = new MemoryStream(rawKey);
            ICryptoTransform cryptTrans = aes.CreateDecryptor(kek, iv);
            CryptoStream cs = new CryptoStream(ms, cryptTrans, CryptoStreamMode.Write);
            cs.Write(encData, 0, encData.Length);
            cs.Close();
            return rawKey;
        }

        public static void GenerateKey(byte[] kek, byte[] rawkey, out byte[] iv, out byte[] enckey)
        {
            RijndaelManaged aes = new RijndaelManaged();
            aes.BlockSize = 128;
            aes.KeySize = 256;
            aes.Padding = PaddingMode.None;
            aes.GenerateIV();
            iv = aes.IV;
            //iv = unhex("00000000000000000000000000000000");

            enckey = new byte[16];
            MemoryStream keystream = new MemoryStream(enckey);
            CryptoStream cs = new CryptoStream(keystream, aes.CreateEncryptor(kek, iv), CryptoStreamMode.Write);
            cs.Write(rawkey, 0, 16);
            cs.Close();
        }

        private static byte[] unhex(string s)
        {
            byte[] hex = new byte[s.Length / 2];
            for (int i = 0; i < s.Length / 2; i++)
            {
                hex[i] = (byte)((unhex(s[i*2]) << 4) + unhex(s[i*2+1]));
            }
            return hex;
        }

        private static byte unhex(char c)
        {
            if (c >= '0' && c <= '9')
                return (byte)(c - '0');
            else if (c >= 'a' && c <= 'z')
                return (byte)(c - 'a' + 10);
            else if (c >= 'A' && c <= 'Z')
                return (byte)(c - 'A' + 10);
            return 0;
        }
    }
}

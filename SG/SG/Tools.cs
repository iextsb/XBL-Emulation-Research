using System.Security.Cryptography;

namespace SG
{
    public class Tools
    {
        public static byte[] AESEncrypt(byte[] key, byte[] iv, byte[] data)
        {
            Aes aes = Aes.Create();

            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.None;

            aes.KeySize = 128;
            aes.BlockSize = 128;

            aes.Key = key;
            aes.IV = iv;

            return aes.CreateEncryptor().TransformFinalBlock(data, 0, data.Length);
        }

        public static byte[] AESDecrypt(byte[] key, byte[] iv, byte[] data)
        {
            Aes aes = Aes.Create();

            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.None;

            aes.KeySize = 128;
            aes.BlockSize = 128;

            aes.Key = key;
            aes.IV = iv;

            return aes.CreateDecryptor().TransformFinalBlock(data, 0, data.Length);
        }

        public static byte[] RC4(byte[] key, byte[] data)
        {
            int[] S = new int[256];

            for (int x = 0; x < 256; x++)
            {
                S[x] = x;
            }

            int[] T = new int[256];

            if (key.Length == 256)
            {
                Buffer.BlockCopy(key, 0, T, 0, key.Length);
            }
            else
            {
                for (int x = 0; x < 256; x++)
                {
                    T[x] = key[x % key.Length];
                }
            }

            int i = 0;
            int j = 0;

            for (i = 0; i < 256; i++)
            {
                j = (j + S[i] + T[i]) % 256;

                int Temp = S[i];
                S[i] = S[j];
                S[j] = Temp;
            }

            i = j = 0;
            byte[] Result = new byte[data.Length];

            for (int x = 0; x < data.Length; x++)
            {
                i = (i + 1) % 256;
                j = (j + S[i]) % 256;

                int Temp = S[i];
                S[i] = S[j];
                S[j] = Temp;

                int K = S[(S[i] + S[j]) % 256];
                Result[x] = (byte)(data[x] ^ K);
            }

            return Result;
        }

        public static byte[] RC4HmacEncrypt(byte[] key, byte[] decdata, int length, int salt)
        {
            HMACMD5 hMACMD5 = new HMACMD5(key);

            byte[] Key1 = hMACMD5.ComputeHash(BitConverter.GetBytes(salt), 0, 4);

            byte[] Confounder = { 0xF1, 0x58, 0xC9, 0x2E, 0x95, 0x42, 0x2C, 0x66 };

            byte[] Data = new byte[length + 8];
            Buffer.BlockCopy(Confounder, 0, Data, 0, 8);
            Buffer.BlockCopy(decdata, 0, Data, 8, length);

            hMACMD5.Key = Key1;
            byte[] Hash = hMACMD5.ComputeHash(Data);
            byte[] Key2 = hMACMD5.ComputeHash(Hash);

            byte[] EncData = new byte[length + 0x18];
            Buffer.BlockCopy(Hash, 0, EncData, 0, 0x10);
            Buffer.BlockCopy(RC4(Key2, Data), 0, EncData, 0x10, length + 8);

            return EncData;
        }

        public static byte[] RC4HmacDecrypt(byte[] key, byte[] encdata, int length, int salt)
        {
            HMACMD5 hMACMD5 = new HMACMD5(key);

            byte[] Key1 = hMACMD5.ComputeHash(BitConverter.GetBytes(salt), 0, 4);

            byte[] Hash = new byte[0x10];
            Buffer.BlockCopy(encdata, 0, Hash, 0, 0x10);

            byte[] Data = new byte[length - 0x10];
            Buffer.BlockCopy(encdata, 0x10, Data, 0, length - 0x10);

            hMACMD5.Key = Key1;
            byte[] Key2 = hMACMD5.ComputeHash(Hash);

            byte[] DecData = new byte[length - 0x18];
            Buffer.BlockCopy(RC4(Key2, Data), 8, DecData, 0, length - 0x18);

            return DecData;
        }
    }
}

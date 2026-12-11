using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace xonline.common.service
{
    [ComVisible(false)]
    public class SymmetricKey : IDisposable
    {
        private Rijndael _rijndael = new RijndaelManaged();

        public SymmetricKey()
        {
            _rijndael.Mode    = CipherMode.CBC;
            _rijndael.KeySize = 128;

            _rijndael.GenerateKey();
            _rijndael.GenerateIV();
        }

        public SymmetricKey(byte[] key, byte[] iv)
        {
            _rijndael.Mode    = CipherMode.CBC;
            _rijndael.KeySize = 128;
            _rijndael.Key     = key;
            _rijndael.IV      = iv;
        }

        public byte[] Key {
            get { return _rijndael.Key; }
        }

        public byte[] IV {
            get { return _rijndael.IV; }
        }

        public string Encrypt(string s)
        {
            return Convert.ToBase64String(Encrypt(Encoding.ASCII.GetBytes(s)));
        }

        public byte[] Encrypt(byte[] buffer)
        {
            using (MemoryStream memoryStream = new MemoryStream())
            {
                using (ICryptoTransform cryptoTransform = _rijndael.CreateEncryptor())
                {
                    using (CryptoStream cryptoStream = new CryptoStream(memoryStream, cryptoTransform, CryptoStreamMode.Write))
                    {
                        cryptoStream.Write(buffer, 0, buffer.Length);
                        cryptoStream.FlushFinalBlock();
                    }
                }

                return memoryStream.ToArray();
            }
        }

        public byte[] Decrypt(byte[] buffer)
        {
            using (MemoryStream memoryStream = new MemoryStream(buffer))
            {
                return Decrypt(memoryStream);
            }
        }

        public byte[] Decrypt(Stream stream)
        {
            using (ICryptoTransform cryptoTransform = _rijndael.CreateDecryptor())
            {
                using (CryptoStream cryptoStream = new CryptoStream(stream, cryptoTransform, CryptoStreamMode.Read))
                {
                    using (MemoryStream memoryStream = new MemoryStream())
                    {
                        int bytesRead;
                        byte[] tempBuffer = new byte[256];

                        while ((bytesRead = cryptoStream.Read(tempBuffer, 0, tempBuffer.Length)) > 0)
                        {
                            memoryStream.Write(tempBuffer, 0, bytesRead);
                        }

                        return memoryStream.ToArray();
                    }
                }
            }
        }

        void IDisposable.Dispose()
        {
            _rijndael.Clear();
        }
    }
}

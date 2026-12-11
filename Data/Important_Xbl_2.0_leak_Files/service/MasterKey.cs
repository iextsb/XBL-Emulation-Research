using System;
using System.IO;
using System.Security.Cryptography;

using xonline.common.exceptions;

namespace xonline.common.service
{
    public class MasterKey : IDisposable
    {
        private const int ENCRYPTED_BLOCK_SIZE   = 256;
        private const int UNENCRYPTED_BLOCK_SIZE = 128;

        int _masterKeyVersion;
        RSACryptoServiceProvider _cryptoServiceProvider;

        public MasterKey(int masterKeyVersion)
        {
            _masterKeyVersion = masterKeyVersion;

            CspParameters parameters = new CspParameters();
            parameters.Flags = CspProviderFlags.UseMachineKeyStore | CspProviderFlags.UseExistingKey;
            parameters.KeyContainerName = ContainerName(masterKeyVersion);

            try {
                _cryptoServiceProvider = new RSACryptoServiceProvider(parameters);
            } catch (Exception e) {
                throw new XblException(HResult.XONLINE_E_MASTER_KEY_ERROR, e, "Error getting master key, version = {0}", masterKeyVersion);
            }
        }

        public int MasterKeyVersion
        {
            get { return _masterKeyVersion; }
        }

        public byte[] Decrypt(byte[] encryptedBytes)
        {
            
            byte[] tempBytes;

            using (MemoryStream inputStream = new MemoryStream(encryptedBytes)) {
                using (BinaryReader binaryReader = new BinaryReader(inputStream)) {
                    using (MemoryStream outputStream = new MemoryStream()) {
                        
                        while ((tempBytes = binaryReader.ReadBytes(ENCRYPTED_BLOCK_SIZE)).Length > 0) {

                            // the native code writes bytes in the reverse order
                            // of managed code.  reverse bytes for compatibility

                            Array.Reverse(tempBytes);

                            // decrypt the bytes using the provider and then we
                            // write to the stream so we can get one big  array

                            tempBytes = _cryptoServiceProvider.Decrypt(tempBytes, false);
                            outputStream.Write(tempBytes, 0, tempBytes.Length);
                        }

                        return outputStream.ToArray();
                    }
                }
            }
        }
        
        public byte[] Encrypt(byte[] unencryptedBytes)
        {
            byte[] tempBytes;

            using (MemoryStream inputStream = new MemoryStream(unencryptedBytes)) {
                using (BinaryReader binaryReader = new BinaryReader(inputStream)) {
                    using (MemoryStream outputStream = new MemoryStream()) {

                        while ((tempBytes = binaryReader.ReadBytes(UNENCRYPTED_BLOCK_SIZE)).Length > 0)
                        {
                            tempBytes = _cryptoServiceProvider.Encrypt(tempBytes, false);

                            // the native code writes bytes in the reverse order
                            // of managed code.  reverse bytes for compatibility

                            Array.Reverse(tempBytes);
                            outputStream.Write(tempBytes, 0, tempBytes.Length);
                        }

                        return outputStream.ToArray();
                    }
                }
            }
        }




        public void Dispose()
        {
            _cryptoServiceProvider.Clear();
        }

        private static string ContainerName(int masterKeyVersion)
        {
            return "XOMasterKey" + masterKeyVersion;
        }

        public static byte[] Decrypt(int masterKeyVersion, byte[] buffer)
        {
            using (MasterKey masterKey = new MasterKey(masterKeyVersion))
            {
                return masterKey.Decrypt(buffer);
            }
        }

        public static byte[] Encrypt(int masterKeyVersion, byte[] buffer)
        {
            using (MasterKey masterKey = new MasterKey(masterKeyVersion))
            {
                return masterKey.Encrypt(buffer);
            }
        }
    }
}

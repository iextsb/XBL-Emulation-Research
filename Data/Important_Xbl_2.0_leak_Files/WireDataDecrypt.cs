using System;
using System.IO;
using System.Runtime.InteropServices;

using xonline.common.service;

namespace xonline.core.wiredata
{
    [ComVisible(false)]
    public static class WireDataDecrypt
    {
        static WireDataDecrypt()
        {
        }

        public static BinaryReader Read(
            WireData             wireData,
            WireDataReadDelegate readDelegate,
            BinaryReader         binaryReader
        )
        {
            try
            {
                int keyVersion = binaryReader.ReadInt32();

                // after the key version is the encrypted symmetric
                // key components.  use our private key to  decrypt

                byte[] encryptedBuffer = new byte[256];
                binaryReader.Read(encryptedBuffer, 0, 256);

                RsaPrivateKey privateKey = new RsaPrivateKey(ServiceKeyType.WIREDATA_PRIVATE_KEY, keyVersion);
                byte[] unencryptedBuffer = privateKey.Decrypt(encryptedBuffer);

                // take the unencrypted buffer  and  pull  out  the
                // pieces of the symmetric key then instantiate  it

                using (MemoryStream skMemoryStream = new MemoryStream(unencryptedBuffer))
                {
                    using (BinaryReader skBinaryReader = new BinaryReader(skMemoryStream))
                    {
                        int length = skBinaryReader.ReadInt32();

                        byte[] key = new byte[length];
                        if (skBinaryReader.Read(key, 0, length) != length) throw new EndOfStreamException();

                        length = skBinaryReader.ReadInt32();
                        byte[] iv = new byte[length];

                        if (skBinaryReader.Read(iv, 0, length) != length) throw new EndOfStreamException();

                        using (SymmetricKey symmetricKey = new SymmetricKey(key, iv))
                        {
                            unencryptedBuffer = symmetricKey.Decrypt(binaryReader.BaseStream);
                        }
                    }
                }

                MemoryStream wdMemoryStream = new MemoryStream(unencryptedBuffer);
                return new BinaryReader(wdMemoryStream);
            }
            catch (EndOfStreamException)
            {
                throw;
            }
            catch (Exception e)
            {
                throw new XRLException(
                    HResult.XONLINE_E_DECRYPTION_ERROR,
                    XEvent.Id.WIREDATA_DECRYPTION_ERROR,
                    e, "Error decrypting wiredata buffer"
                );
            }

        }
    }
}

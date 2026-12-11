using System.IO;
using System.Runtime.InteropServices;

using xonline.common.service;

namespace xonline.core.wiredata
{
    [ComVisible(false)]
    public static class WireDataEncrypt
    {
        static WireDataEncrypt()
        {
        }

        public static void Write(
            WireData              wireData,
            WireDataWriteDelegate writeDelegate,
            BinaryWriter          binaryWriter
        )
        {
            using (RsaPublicKey publicKey = new RsaPublicKey(ServiceKeyType.WIREDATA_PUBLIC_KEY))
            {
                Write(wireData, writeDelegate, binaryWriter, publicKey);
            }
        }

        public static void Write(
            WireData              wireData,
            WireDataWriteDelegate writeDelegate,
            BinaryWriter          binaryWriter,
            RsaPublicKey          publicKey
        )
        {
            binaryWriter.Write(publicKey.KeyVersion);

            // create a memory stream and write  the  symmetric
            // key components into it before encrypting it  all

            using (SymmetricKey symmetricKey = new SymmetricKey())
            {
                using (MemoryStream skMemoryStream = new MemoryStream())
                {
                    using (BinaryWriter skBinaryWriter = new BinaryWriter(skMemoryStream))
                    {
                        skBinaryWriter.Write(symmetricKey.Key.Length);
                        skBinaryWriter.Write(symmetricKey.Key);
                        skBinaryWriter.Write(symmetricKey.IV.Length);
                        skBinaryWriter.Write(symmetricKey.IV);
                    }

                    // using the latest public key, we encrypt the
                    // memory stream containing our symmetric  key

                    binaryWriter.Write(publicKey.Encrypt(skMemoryStream.ToArray()));
                }

                // now use the symmetric key to write  out  the
                // original wiredata request/respsonse  message

                using (MemoryStream wdMemoryStream = new MemoryStream())
                {
                    using (BinaryWriter wdBinaryWriter = new BinaryWriter(wdMemoryStream))
                    {
                        writeDelegate(wireData, wdBinaryWriter);
                    }

                    binaryWriter.Write(symmetricKey.Encrypt(wdMemoryStream.ToArray()));
                }
            }
        }
    }

}

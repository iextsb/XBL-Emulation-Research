using System;
using System.Linq;

using ServerTestFramework;
using ServerTestFramework.LiveService.XCrypto;
using ServerTestFramework.Utilities;

using xonline.common.protocol;
using xonline.common.service;

namespace XCrypto.Functional
{
    [TestGroup, Owner("BenRan"), TestFrequency("Regression")]
    public class Encryption : TestNode
    {
        public static String ClearText = "CCE71BA2197E16285914AF08C06158C03F74CC8708ED68A79858F7E092DE1840AB052BF4FFB35F6A77BC30D7307F89B320C8C0981AD555DE7F730AC18636957AFB6E5DBA3564C18B1461104BBD907718CF43BFCA1E7F26D6B04C758BA89EE34126B5DCC1";
        public static String CipherText = "9B84099FE96F48A142211943901515DCC5DAC24068B7DF53B7F60879E69988003553D5F2CF7AF40CA6CFE86A036D79FD0E0D09513C45F8018676363B90804711C4F9D6095AEE0BBEB0C32123B95E5C52150FC73B17A33779614F5EA491D8D2755F46AF5A6FCD8A09E751FBF855144D1BDE08B0FFC20EDD2B04900C5B61D58D1FD5A2295E67157F797060559168EC86C9B99C093E76307EC5425203BD1FDD3EC0E66D578E06105905161764F725AA03E8E4367E057EE4E57FBAAD604385565EED03B6C4E814E2C1BB8672FC0BE7F9958178C5A8CF68C140F84FC22533C19443E68EFB39D4D8372B0B716AA22EF744C2DDEC187E14DC60A6C66E56FFA972FAF046";

        [TestCase, TestCasePriority(1)]
        [Description("Request the service to encrypt and then decrypt a blob and checks that it's the same")]
        [CompoundCase("BVT", 100)]
        [CompoundCase("MinimumBlobSize", 1)]
        [CompoundCase("MaximumBlobSize", 214)]
        public class EncryptionRoundTrip : TestNode
        {
            public override void Run()
            {
                EncryptDecryptVerify(Convert.ToInt32(MyValues[0]));

                Global.RO.Success("Encryption round trip successful");
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Encrypt and then decrypt an array full of zeros")]
        public class EmptyBlob : TestNode
        {
            public override void Run()
            {
                EncryptDecryptVerify(new Byte[100]);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Attempt to encrypt an array of zero bytes")]
        public class EncryptZeroLengthBlob : TestNode
        {
            public override void Run()
            {
                Encrypt(new Byte[0], HResult.XONLINE_E_XCRYPTO_REQUEST_FAILED);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Attempt to encrypt a blob that's too large")]
        [CompoundCase("MaxSizePlus1", 215, BugID = 217119, BugDatabase = "ISSAll")]
        [CompoundCase("MaxSizePlus2", 216)]
        [CompoundCase("WayTooLarge", 1024)]
        public class EncryptTooLargeBlob : TestNode
        {
            public override void Run()
            {
                // The maximum size of a blob to encrypt is equal to the modulus - 2 - 2*hashLen
                // This is 256 - 2 - (2*20) = 214
                Encrypt(RandomEx.GlobalRandGen.GenerateRandomBlob(Convert.ToInt32(MyValues[0])), HResult.XONLINE_E_XCRYPTO_REQUEST_FAILED);
            }
        }

        [TestCase, TestCasePriority(2)]
        public class EncryptMultipleTimes : TestNode
        {
            public override void Run()
            {
                Byte[] clear = RandomEx.GlobalRandGen.GenerateRandomBlob(100);

                Int32 count = 5;
                Byte[][] encryptedData = new Byte[count][];
                for (int i = 0; i < count; i++)
                {
                    encryptedData[i] = Encrypt(clear);
                }

                // Compare all of the encrypted values together to make sure they are different
                for (int i = 0; i < count - 1; i++)
                {
                    for (int j = i + 1; j < count; j++)
                    {
                        if (ArrayEx.Compare(encryptedData[i], encryptedData[j]))
                        {
                            throw new UnexpectedTestResultException("Blob was encrypted the same way more than once");
                        }
                    }
                }
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Attempt to decrypt a blob that's too large")]
        public class DecryptArbitraryData : TestNode
        {
            public override void Run()
            {
                Decrypt(RandomEx.GlobalRandGen.GenerateRandomBlob(100), HResult.XONLINE_E_XCRYPTO_REQUEST_FAILED);
            }
        }

        public static void EncryptDecryptVerify(Int32 size)
        {
            EncryptDecryptVerify(RandomEx.GlobalRandGen.GenerateRandomBlob(size));
        }

        public static void EncryptDecryptVerify(Byte[] clear)
        {
            Byte[] cipher = Encrypt(clear);
            Byte[] decrypted = Decrypt(cipher);
            
            // Ensure that the data recieved was the same as the original encrypted data
            ValueCheck.Test("DecryptedResponse", clear, decrypted);
        }

        public static Byte[] Encrypt(Byte[] clear)
        {
            return Encrypt(clear, HResult.S_OK);
        }

        public static Byte[] Encrypt(Byte[] clear, UInt32 expectedResult)
        {
            XRLXCryptoEncrypt encrypt = new XRLXCryptoEncrypt();
            encrypt.Request.containerClass = 5;
            encrypt.Request.clear = new XCryptoData(clear);

            if (encrypt.Execute())
            {
                if (encrypt.XErr != expectedResult)
                {
                    throw new UnexpectedTestResultException("Encrypt request succeeded.  Expected: " + (HResult)expectedResult);
                }

                Global.RO.Success("Encrypt request succeeded");
                return encrypt.Response.cipher.data;
            }
            else
            {
                if (encrypt.XErr != expectedResult)
                {
                    throw new UnexpectedTestResultException("Encrypt failed with unexpected error: " + encrypt.GetDumpString());
                }

                Global.RO.Success("Encrypt failed with expected error.");
                return null;
            }

        }

        public static Byte[] Decrypt(Byte[] cipher)
        {
            return Decrypt(cipher, HResult.S_OK);
        }

        public static Byte[] Decrypt(Byte[] cipher, UInt32 expectedResult)
        {
            XRLXCryptoDecrypt decrypt = new XRLXCryptoDecrypt();
            decrypt.Request.containerClass = 5;
            decrypt.Request.cipher = new XCryptoData(cipher);

            if (decrypt.Execute())
            {
                if (decrypt.XErr != expectedResult)
                {
                    throw new UnexpectedTestResultException("Encrypt request succeeded.  Expected: " + (HResult)expectedResult);
                }

                Global.RO.Success("Decrypt request succeeded");
                return decrypt.Response.clear.data;
            }
            else
            {
                if (decrypt.XErr != expectedResult)
                {
                    throw new UnexpectedTestResultException("Encrypt failed with unexpected error: " + decrypt.GetDumpString());
                }
                Global.RO.Success("Decrypt failed with expected error.");
                return null;
            }

            
        }
    }
}
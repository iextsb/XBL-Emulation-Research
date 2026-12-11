using System;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.LiveService.XCrypto;
using xonline.common.protocol;

namespace XCrypto.Functional
{
    // =====================================================================
    // [VerifyConsolePAK] 
    //      There is no simple way to verify the console PAK without
    //  sending the data in the clear to the server. The way 
    //  we do it using xCrypto can be a bit confusing so I am going 
    //  to describe the situation to the best of my knowledge up
    //  front.
    // ---------------------------------------------------------------------
    //      The PAK is the console Primary Activation Key. This data is 
    //  going to be used to identify a console for IPTV(Carbon). It is 
    //  fair to assume that the PAK is unique per console, and cannot 
    //  easily be derived by the end user. 
    //      The PAK is actually just a hash of the consoleId that is
    //  encrypted with the super secret private master key.
    // ---------------------------------------------------------------------
    //      VerifyConsolePAK can verify that the console PAK is the 
    //  same as what is was originally assigned by following a series of
    //  steps and data calculations.
    //
    //  1. The console needs to verify that the PAK is valid before
    //      allowing a user to perform a certain task. This decision 
    //      is to be made by the Live service.
    //  2. The console takes a chunk of data, and calculates a hash of 
    //      that data.
    //  3. The first 16 bytes of that data are then encrypted with the 
    //      console PAK.
    //  4. A request is made to Live containing the consoleID, encrypted
    //      hash, and data chunk in the clear.
    //  5. The Live service then takes that clear data and calculates
    //      its own hash.
    //  6. The Live hash, ConsoleId, and encrypted hash are sent to xCrypto.
    //  7. xCrypto calculates the PAK based on the received ConsoleId.
    //  8. xCrypto then encrypts the first 16 Bytes of the in the clear
    //      hash from the request, and compares it to the encrypted
    //      hash received from the console.
    //  9. If the hashes match, a response of valid is sent to the client.
    //      If then do not, a response of invalid is sent to the client.
    // 
    // =====================================================================


    // Test data from the console.
    //
    // ConsoleId: 008307777346
    //
    // ConsolePAK[24]: 0xB8, 0xC7, 0xC5, 0xF0, 0x36, 0x7E, 0xEB, 0x6F, 
    //  0xA7,0x6C, 0x3D, 0xB2, 0x81, 0x9D, 0x69, 0x71, 0x53, 0x79, 0xD0, 
    //  0x76, 0xC6, 0x51, 0x85, 0xC0
    //  
    // Clear Data[128]: 0xF4,0x2A,0x54,0x1C,0x3A,0xE9,0x59,0xA3,0xD7,0xD8,
    //  0x48,0x8D,0x4A,0x87,0xD8,0x70,0xFD,0x17,0x3D,0x14,0x47,0xCE,0x70,
    //  0xC4,0x57,0x44,0x07,0xA9,0x82,0x5F,0xEA,0x4D,0x9C,0x6A,0x96,0x76,
    //  0xB4,0xEB,0xB8,0x9C,0x37,0xFF,0x9E,0x6B,0xD1,0xCC,0xFF,0x71,0x83,
    //  0x0E,0xC4,0x9E,0x21,0xBB,0x09,0x79,0x7B,0xBC,0xFB,0xE3,0xD8,0xA7,
    //  0xD6,0x9A,0x9C,0xE7,0x72,0xCB,0x14,0x9C,0xE8,0x66,0x24,0xFD,0xFA,
    //  0x5A,0xFF,0x39,0xB7,0x1E,0xF1,0xA9,0x9B,0xF3,0xFA,0x84,0x57,0x72,
    //  0xB9,0x19,0xDD,0xCD,0xFB,0x1E,0xB9,0x98,0xE2,0x3A,0xB1,0xF0,0x37,
    //  0xC5,0xC8,0x30,0x29,0x07,0x4E,0x51,0x1D,0xCD,0x59,0x3C,0xF4,0x45,
    //  0xE5,0xBB,0xB5,0xF4,0x29,0xC6,0x3B,0xEB,0x97,0xA1,0xD1,0x1E,0x5C,
    //  0x72
    //
    // Hash Data PreEncrypt[20]: 0xCE,0xCC,0xEB,0xFB,0x0D,0x38,0x1F,0x8C,
    //  0xD1,0xFB,0x0F,0xCB,0x62,0xAC,0x48,0xC2,0x87,0x7B,0x45,0x46
    //
    // Hash Data PostEncrypt[16]: 0xA0,0x42,0x0A,0x09,0x85,0x49,0xAD,0xFD,
    //  0xAB,0x4D,0xEC,0x85,0x8C,0x05,0x33,0x91 (Trimmed)
    //
    [TestGroup]
    public class VerifyConsolePak : TestNode
    {
        public static UInt64 consoleId = 008307777346;
        public static byte[] clearHashTrimmed = new byte[] { 0xCE, 0xCC, 0xEB, 0xFB, 0x0D, 0x38, 0x1F, 0x8C, 0xD1, 0xFB, 0x0F, 0xCB, 0x62, 0xAC, 0x48, 0xC2 };
        public static byte[] consoleEncryptedHash = new byte[] { 0xA0, 0x42, 0x0A, 0x09, 0x85, 0x49, 0xAD, 0xFD, 0xAB, 0x4D, 0xEC, 0x85, 0x8C, 0x05, 0x33, 0x91 };

        [TestCase, Description("Mainline testcase. Sends a request to verify that the PAK used to encrypt some blob is valid for that ConsoleId")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(1)]
        public class P_VerifyConsolePAK_BVT : TestNode
        {
            public override void PreRun()
            {
                if (!Global.XEnv.GetBoolSetting("xcrypto_DoRealPakTest"))
                {
                    Global.RO.Warn("Real PAK Test is not enabled, this test will just verify that we can call the API, not that it's working properly.");
                }
            }

            public override void Run()
            {
                XRLXCryptoVerifyConsolePak verifyPak = new XRLXCryptoVerifyConsolePak();

                verifyPak.Request.consoleId = consoleId;
                verifyPak.Request.containerClass = 1;
                verifyPak.Request.clear = new XCryptoData(clearHashTrimmed, clearHashTrimmed.Length);
                verifyPak.Request.pakEncrypted = new XCryptoData(consoleEncryptedHash, consoleEncryptedHash.Length);

                if (!verifyPak.Execute())
                {
                    throw new UnexpectedTestResultException("VerifyConsolePAK request failed: " + verifyPak.GetDumpString());
                }

                Global.RO.Success("VerifyConsolePAK request succeeded: {0}", verifyPak.Response.verified);
            }
        }

        [CompoundCase("TotalInvalidBlob", new Byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0a, 0x0b, 0x0c, 0x0d, 0x0e, 0x0f })]
        [CompoundCase("BlobTooShort", new Byte[] { 0x11, 0x22, 0x33, 0x44 })]
        [CompoundCase("BlobTooLong", new Byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0a, 0x0b, 0x0c, 0x0d, 0x0e, 0x0f, 0x10, 0x11 })]
        [CompoundCase("ZeroLengthBlob", new Byte[0])]
        [CompoundCase("ZeroFilledBlob", new Byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 })]
        [TestCase, Description("Sends a request with an invalid PAK and verifies that the request fails")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(2)]
        public class InvalidPAKEncryptedBlob : TestNode
        {
            public override void PreRun()
            {
                if (!Global.XEnv.GetBoolSetting("xcrypto_DoRealPakTest"))
                {
                    throw new DidNotExecuteException("The actual PAK test is not enabled in this environment so these tests will fail.");
                }
            }

            public override void Run()
            {
                // Use an 'invalid' PAK, so generate fake data
                byte[] invalidEncryptedHash = (Byte[])MyValues[0];

                XRLXCryptoVerifyConsolePak verifyPak = new XRLXCryptoVerifyConsolePak();

                verifyPak.Request.consoleId = consoleId;
                verifyPak.Request.containerClass = 1;
                verifyPak.Request.clear = new XCryptoData(clearHashTrimmed, clearHashTrimmed.Length);
                verifyPak.Request.pakEncrypted = new XCryptoData(invalidEncryptedHash, invalidEncryptedHash.Length);

                if (!verifyPak.Execute())
                {
                    throw new UnexpectedTestResultException("VerifyConsolePAK request failed: " + verifyPak.GetDumpString());
                }

                if (verifyPak.Response.verified)
                {
                    throw new UnexpectedTestResultException("VerifyConsolePAK succeeded unexpectedly.");
                }

                Global.RO.Success("VerifyConsolePAK failed as expected.");
            }
        }

        [TestCase, Description("Sends a request with an invalid PAK and verifies that the request fails")]
        [Owner("BenRan"), TestFrequency("Regression"), TestCasePriority(2)]
        public class N_InvalidContainerClass : TestNode
        {
            public override void PreRun()
            {
                if (!Global.XEnv.GetBoolSetting("xcrypto_DoRealPakTest"))
                {
                    throw new DidNotExecuteException("The actual PAK test is not enabled in this environment so these tests will fail.");
                }
            }

            public override void Run()
            {
                XRLXCryptoVerifyConsolePak verifyPak = new XRLXCryptoVerifyConsolePak();

                verifyPak.Request.consoleId = consoleId;
                verifyPak.Request.containerClass = 2;
                verifyPak.Request.clear = new XCryptoData(clearHashTrimmed, clearHashTrimmed.Length);
                verifyPak.Request.pakEncrypted = new XCryptoData(consoleEncryptedHash, consoleEncryptedHash.Length);

                if (!verifyPak.Execute())
                {
                    throw new UnexpectedTestResultException("VerifyConsolePAK request failed: " + verifyPak.GetDumpString());
                }

                if (verifyPak.Response.verified)
                {
                    throw new UnexpectedTestResultException("VerifyConsolePAK succeeded unexpectedly.");
                }

                Global.RO.Success("VerifyConsolePAK failed as expected.");
            }
        }
    }
}

namespace XCrypto.Stress
{
    [TestGroup]
    public class VerifyConsolePak_Stress : TestNode
    {
        public static UInt64 consoleId = 008307777346;
        public static byte[] clearHashTrimmed = new byte[] { 0xCE, 0xCC, 0xEB, 0xFB, 0x0D, 0x38, 0x1F, 0x8C, 0xD1, 0xFB, 0x0F, 0xCB, 0x62, 0xAC, 0x48, 0xC2 };
        public static byte[] consoleEncryptedHash = new byte[] { 0xA0, 0x42, 0x0A, 0x09, 0x85, 0x49, 0xAD, 0xFD, 0xAB, 0x4D, 0xEC, 0x85, 0x8C, 0x05, 0x33, 0x91 };

        [StressTest, Owner("BenRan"), TestFrequency("Full"), Description("Stress tests for CryptoVerifyConsolePAK")]
        public class CryptoVerifyConsolePAK : TestNode
        {
            public override void Run()
            {
                XRLXCryptoVerifyConsolePak verifyPak = new XRLXCryptoVerifyConsolePak();

                verifyPak.Request.consoleId = consoleId;
                verifyPak.Request.containerClass = 1;
                verifyPak.Request.clear = new XCryptoData(clearHashTrimmed, clearHashTrimmed.Length);
                verifyPak.Request.pakEncrypted = new XCryptoData(consoleEncryptedHash, consoleEncryptedHash.Length);

                if (!verifyPak.Execute())
                {
                    throw new UnexpectedTestResultException("VerifyConsolePak request failed: " + verifyPak.GetDumpString());
                }
            }
        }
    }
}
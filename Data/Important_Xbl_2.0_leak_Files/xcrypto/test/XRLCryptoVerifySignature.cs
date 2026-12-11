using System;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using xonline.common.protocol;
using ServerTestFramework.LiveService.XCrypto;
using xonline.common.service;

namespace XCrypto.Functional
{
    [TestGroup]
    public class XCryptoVerifySignature : TestNode
    {
        // Fake hash for sign request
        public static Byte[] sha1 = {0x01, 0x02, 0x03, 0x04,
                                     0x01, 0x02, 0x03, 0x04,
                                     0x01, 0x02, 0x03, 0x04,
                                     0x01, 0x02, 0x03, 0x04,
                                     0x01, 0x02, 0x03, 0x04};

        // Expected signed responses
        static public Byte[] _sigTest = Hexer.unhex("2F5F9826C3925155189345373BBAE183D630ECC31C67E78CB496486DADDD35946F0B14E4FD6B6C72138D71F7508C706F76C3547CC8CFF5BE6500A9CCC474F8DED773A71BA5F84DCA01A65BCAFB03B0BE6AB31E7A2D4333E906C220E9AE9911E1EFCB5F0B25CEF904CF0D083CC40233427AA93A7A761BA5889202ECB9EA8C3F90013764325F37E63DB5FB87AA2DFEBBABAC3C8F39E3C3A280CDDE06AC009EB79614739D3DBC2A60626BD75AEB272BBAEEAF770BE4C0DCE532A0D3B005C37B4B2280D37D59CED6F865632DFC1648B50288AFCADDD6476094DE8485D821CDBBB0A6E34B78CD8179D474C6E694E980592A184CC4818F88EB39D6504BB943ACB01684");
        static public Byte[] _sigNCipher = Hexer.unhex("12A8C585ECB0342DC6B46DF395FB6079BB526DD712E2120F1746B79AD5AFE9FEBAF4B368218DED769F56A2971B4D829143722530D26CDBC4E55980893CDD7FC68154D9B303C4BA9CDFD720179DBDE4667856B6C754852CC8E94566CC7E4F2FDA1DC5A7663637D6A36062CAEF55FBC581CC8DC7991B292E38C4F1A4897DA8BBA8A8D27A9DD5BCF7B60229567BB8953075B4F77DB5052DDE6551A32B0BE62442F491A0F10633FED5027321B5912A95CC3D1CB9B12135039D365792858B7EC0631AB37C8E657DBBAE36381222DFE887B421D4E6C47A1FEFE46A638CA70635274AE259D3B54168EE05792D05747BBC8B500206334B791375994DD4369CAC39AADD3F");

        [TestCase, Owner("BenRan"), TestFrequency("Regression"), Description("Take a valid signature and verify that it is valid against the service")]
        public class VerifySignatureBVT : TestNode
        {
            public override void Run()
            {
                XRLXCryptoVerifySignature verifySig = new XRLXCryptoVerifySignature();

                // Check the test key first
                if (VerifySignature(sha1, _sigTest))
                {
                    Global.RO.Success("XCryptoVerifySignature succeeded with test key.");
                }
                else // Try the nCipher key.
                {
                    if(VerifySignature(sha1, _sigNCipher))
                    {
                        Global.RO.Success("XCryptoVerifySignature succeeded with nCipher key.");
                    }
                }
            }
        }

        [TestCase, Owner("BenRan")]
        [CompoundCase("ZeroHash", new Byte[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, HResult.S_OK)]
        [CompoundCase("IncorrectHash", new Byte[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 }, HResult.S_OK)]
        [CompoundCase("TooShortHash", new Byte[] { 1, 2, 3, 4, 1, 2, 3, 4, 1, 2, 3, 4 }, HResult.XONLINE_E_XCRYPTO_REQUEST_FAILED)]
        [CompoundCase("TooLongHash", new Byte[] { 1, 2, 3, 4, 1, 2, 3, 4, 1, 2, 3, 4, 1, 2, 3, 4, 1, 2, 3, 4, 1, 2, 3, 4 }, HResult.XONLINE_E_XCRYPTO_REQUEST_FAILED)]
        [CompoundCase("EmptyHash", new Byte[0], HResult.XONLINE_E_XCRYPTO_REQUEST_FAILED)]
        public class InvalidHash : TestNode
        {
            public override void Run()
            {
                Byte[] hash = (Byte[])MyValues[0];
                UInt32 expectedResult = Convert.ToUInt32(MyValues[1]);

                VerifySignature(hash, _sigTest, expectedResult);
            }
        }

        public static Boolean VerifySignature(Byte[] hash, Byte[] signature)
        {
            return VerifySignature(hash, signature, HResult.S_OK, 1);
        }

        public static Boolean VerifySignature(Byte[] hash, Byte[] signature, UInt32 expectedResult)
        {
            return VerifySignature(hash, signature, expectedResult, 1);
        }

        public static Boolean VerifySignature(Byte[] hash, Byte[] signature, UInt32 expectedResult, UInt32 containerClass)
        {
            XRLXCryptoVerifySignature verifySig = new XRLXCryptoVerifySignature();
            verifySig.Request.sha1 = new XCryptoData(hash);
            verifySig.Request.sig = new XCryptoData(signature);
            verifySig.Request.containerClass = containerClass;

            if (verifySig.Execute())
            {
                if (verifySig.XErr != expectedResult)
                {
                    throw new UnexpectedTestResultException("VerifySignature request succeeded.  Expected: " + (HResult)expectedResult);
                }

                Global.RO.Success("VerifySignature request succeeded");
                return verifySig.Response.verified;
            }
            else
            {
                if (verifySig.XErr != expectedResult)
                {
                    throw new UnexpectedTestResultException("VerifySignature failed with unexpected error: " + verifySig.GetDumpString());
                }

                Global.RO.Success("VerifySignature failed with expected error.");
                return false;
            }
        }
    }
}

namespace XCrypto.Stress
{
    [TestGroup]
    public class XCryptoVerifySignature_Stress : TestNode
    {
        public static Byte[] _sigTest = null;
        public static Byte[] _sigNCipher = null;
        public static Byte[] _sigToCompare = null;

        public static Byte[] sha1 = {0x01, 0x02, 0x03, 0x04,
                       0x01, 0x02, 0x03, 0x04,
                       0x01, 0x02, 0x03, 0x04,
                       0x01, 0x02, 0x03, 0x04,
                       0x01, 0x02, 0x03, 0x04};

        [StressTest, Owner("BenRan"), TestFrequency("Full")]
        public class CryptoVerifySignature : TestNode
        {
            public override void PreRun()
            {
                _sigTest = Hexer.unhex("2F5F9826C3925155189345373BBAE183D630ECC31C67E78CB496486DADDD35946F0B14E4FD6B6C72138D71F7508C706F76C3547CC8CFF5BE6500A9CCC474F8DED773A71BA5F84DCA01A65BCAFB03B0BE6AB31E7A2D4333E906C220E9AE9911E1EFCB5F0B25CEF904CF0D083CC40233427AA93A7A761BA5889202ECB9EA8C3F90013764325F37E63DB5FB87AA2DFEBBABAC3C8F39E3C3A280CDDE06AC009EB79614739D3DBC2A60626BD75AEB272BBAEEAF770BE4C0DCE532A0D3B005C37B4B2280D37D59CED6F865632DFC1648B50288AFCADDD6476094DE8485D821CDBBB0A6E34B78CD8179D474C6E694E980592A184CC4818F88EB39D6504BB943ACB01684");
                _sigNCipher = Hexer.unhex("12A8C585ECB0342DC6B46DF395FB6079BB526DD712E2120F1746B79AD5AFE9FEBAF4B368218DED769F56A2971B4D829143722530D26CDBC4E55980893CDD7FC68154D9B303C4BA9CDFD720179DBDE4667856B6C754852CC8E94566CC7E4F2FDA1DC5A7663637D6A36062CAEF55FBC581CC8DC7991B292E38C4F1A4897DA8BBA8A8D27A9DD5BCF7B60229567BB8953075B4F77DB5052DDE6551A32B0BE62442F491A0F10633FED5027321B5912A95CC3D1CB9B12135039D365792858B7EC0631AB37C8E657DBBAE36381222DFE887B421D4E6C47A1FEFE46A638CA70635274AE259D3B54168EE05792D05747BBC8B500206334B791375994DD4369CAC39AADD3F");

                //
                // Run one to see which key is turned on. In the future 
                // we should look for the override and use that.
                //
                XRLXCryptoVerifySignature verifySig = new XRLXCryptoVerifySignature();

                // Check the NCipherKey
                if (_sigToCompare == null)
                {
                    verifySig.Request.sha1 = new XCryptoData(sha1, sha1.Length);
                    verifySig.Request.sig = new XCryptoData(_sigNCipher, _sigNCipher.Length);
                    verifySig.Request.containerClass = 1;
                    if (verifySig.Execute())
                    {
                        if (verifySig.Response.verified)
                        {
                            Global.RO.Fatal("CryptoVerifySignature: Using NCipher");
                            _sigToCompare = _sigNCipher;
                        }
                    }
                }
                
                // Check the TestKey
                if (_sigToCompare == null)
                {
                    verifySig.Request.sha1 = new XCryptoData(sha1, sha1.Length);
                    verifySig.Request.sig = new XCryptoData(_sigTest, _sigTest.Length);
                    verifySig.Request.containerClass = 1;
                    if (verifySig.Execute())
                    {
                        if (verifySig.Response.verified)
                        {
                            Global.RO.Fatal("CryptoVerifySignature: Using TestKey");
                            _sigToCompare = _sigTest;
                        }
                    }
                }

                if (_sigToCompare == null)
                {
                    Global.RO.Error("CryptoVerifySignature: Signature of returned blob did not match expected. This is most likely a key problem or an npdb configuration issue. Check that commonconfig has the correct npdb value.");
                }
            }

            public override void Run()
            {
                XRLXCryptoVerifySignature verifySig = new XRLXCryptoVerifySignature();

                verifySig.Request.sha1 = new XCryptoData(sha1, sha1.Length);
                verifySig.Request.sig = new XCryptoData(_sigToCompare, _sigToCompare.Length);
                verifySig.Request.containerClass = 1;

                if (!verifySig.Execute())
                {
                    throw new UnexpectedTestResultException("VerifySignature request failed: " + verifySig.GetDumpString());
                }

                if (!verifySig.Response.verified)
                {
                    throw new UnexpectedTestResultException("VerifySignature returned an unexpected response.");
                }
            }
        }
    }
}
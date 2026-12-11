using System;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.LiveService.XCrypto;
using ServerTestFramework.Utilities;
using xonline.common.protocol;

namespace XCrypto.Functional
{
    [TestGroup]
    public class XCryptoSign : TestNode
    {
        static public string _sigTest = "2F5F9826C3925155189345373BBAE183D630ECC31C67E78CB496486DADDD35946F0B14E4FD6B6C72138D71F7508C706F76C3547CC8CFF5BE6500A9CCC474F8DED773A71BA5F84DCA01A65BCAFB03B0BE6AB31E7A2D4333E906C220E9AE9911E1EFCB5F0B25CEF904CF0D083CC40233427AA93A7A761BA5889202ECB9EA8C3F90013764325F37E63DB5FB87AA2DFEBBABAC3C8F39E3C3A280CDDE06AC009EB79614739D3DBC2A60626BD75AEB272BBAEEAF770BE4C0DCE532A0D3B005C37B4B2280D37D59CED6F865632DFC1648B50288AFCADDD6476094DE8485D821CDBBB0A6E34B78CD8179D474C6E694E980592A184CC4818F88EB39D6504BB943ACB01684";
        static public string _sigNCipher = "12A8C585ECB0342DC6B46DF395FB6079BB526DD712E2120F1746B79AD5AFE9FEBAF4B368218DED769F56A2971B4D829143722530D26CDBC4E55980893CDD7FC68154D9B303C4BA9CDFD720179DBDE4667856B6C754852CC8E94566CC7E4F2FDA1DC5A7663637D6A36062CAEF55FBC581CC8DC7991B292E38C4F1A4897DA8BBA8A8D27A9DD5BCF7B60229567BB8953075B4F77DB5052DDE6551A32B0BE62442F491A0F10633FED5027321B5912A95CC3D1CB9B12135039D365792858B7EC0631AB37C8E657DBBAE36381222DFE887B421D4E6C47A1FEFE46A638CA70635274AE259D3B54168EE05792D05747BBC8B500206334B791375994DD4369CAC39AADD3F";
        
        [TestCase, Owner("BenRan"), TestFrequency("Regression"), Description("Request the service to sign some random data and verifiy that the call succeeds")]
        public class CryptoSignBVT : TestNode
        {
            public override void Run()
            {
                XRLXCryptoSign sign = new XRLXCryptoSign();
                //
                // Random Fake sha1 to sign
                //
                Byte[] sha1 = {0x01, 0x02, 0x03, 0x04,
                               0x01, 0x02, 0x03, 0x04,
                               0x01, 0x02, 0x03, 0x04,
                               0x01, 0x02, 0x03, 0x04,
                               0x01, 0x02, 0x03, 0x04};

                sign.Request.sha1 = new XCryptoData(sha1, sha1.Length);
                sign.Request.containerClass = 1;

                Global.RO.Info("Executing XCryptoSign request...");

                if (!sign.Execute())
                {
                    throw new UnexpectedTestResultException("XCryptoSign request failed: " + sign.GetDumpString());
                }

                //
                // Check to make sure the result was valid against test key or ncipher key
                //
                if (_sigNCipher == Hexer.tohex(sign.Response.sig.data))
                {
                    Global.RO.Success("CryptoSign: Verified against nCipher key");
                }
                else if (_sigTest == Hexer.tohex(sign.Response.sig.data))
                {
                    Global.RO.Success("CryptoSign: Verified against test key");
                }
                else
                {
                    StringBuilder sb = new StringBuilder();
                    sb.Append("XCryptoSign response blob did not match an expected value.");
                    sb.AppendLine(" This is most likely a key problem or an npdb configuration issue. Check that commonconfig has the correct npdb value.");
                    sb.AppendLine("Expected Response (Test): " + _sigTest); 
                    sb.AppendLine("or (nCipher): " + _sigNCipher);
                    sb.AppendLine("Actual: " + Hexer.tohex(sign.Response.sig.data));

                    throw new UnexpectedTestResultException(sb.ToString());
                }
            }
        }
    }
}

namespace XCrypto.Stress
{
    [TestGroup]
    public class XCryptoSign_Stress : TestNode
    {
        static public string _sigTest = "2F5F9826C3925155189345373BBAE183D630ECC31C67E78CB496486DADDD35946F0B14E4FD6B6C72138D71F7508C706F76C3547CC8CFF5BE6500A9CCC474F8DED773A71BA5F84DCA01A65BCAFB03B0BE6AB31E7A2D4333E906C220E9AE9911E1EFCB5F0B25CEF904CF0D083CC40233427AA93A7A761BA5889202ECB9EA8C3F90013764325F37E63DB5FB87AA2DFEBBABAC3C8F39E3C3A280CDDE06AC009EB79614739D3DBC2A60626BD75AEB272BBAEEAF770BE4C0DCE532A0D3B005C37B4B2280D37D59CED6F865632DFC1648B50288AFCADDD6476094DE8485D821CDBBB0A6E34B78CD8179D474C6E694E980592A184CC4818F88EB39D6504BB943ACB01684";
        static public string _sigNCipher = "12A8C585ECB0342DC6B46DF395FB6079BB526DD712E2120F1746B79AD5AFE9FEBAF4B368218DED769F56A2971B4D829143722530D26CDBC4E55980893CDD7FC68154D9B303C4BA9CDFD720179DBDE4667856B6C754852CC8E94566CC7E4F2FDA1DC5A7663637D6A36062CAEF55FBC581CC8DC7991B292E38C4F1A4897DA8BBA8A8D27A9DD5BCF7B60229567BB8953075B4F77DB5052DDE6551A32B0BE62442F491A0F10633FED5027321B5912A95CC3D1CB9B12135039D365792858B7EC0631AB37C8E657DBBAE36381222DFE887B421D4E6C47A1FEFE46A638CA70635274AE259D3B54168EE05792D05747BBC8B500206334B791375994DD4369CAC39AADD3F";
        static public string _sigToCompare = null;

        [StressTest, Owner("BenRan"), TestFrequency("Full")]
        public class CryptoSign : TestNode
        {
            // Fake sha1 to sign
            static Byte[] sha1 = {0x01, 0x02, 0x03, 0x04,
                                  0x01, 0x02, 0x03, 0x04,
                                  0x01, 0x02, 0x03, 0x04,
                                  0x01, 0x02, 0x03, 0x04,
                                  0x01, 0x02, 0x03, 0x04};
            XCryptoData cryptoData = null;

            public override void PreRun()
            {
                cryptoData = new XCryptoData(sha1, sha1.Length);
                
                XRLXCryptoSign sign = new XRLXCryptoSign();
                sign.Request.sha1 = cryptoData;
                sign.Request.containerClass = 1;

                if (sign.Execute())
                {
                    String respSig = Hexer.tohex(sign.Response.sig.data);

                    if (_sigNCipher == respSig)
                    {
                        Global.RO.Info("CryptoSign: Using NCipher");
                        _sigToCompare = _sigNCipher;
                    }
                    if (_sigTest == respSig)
                    {
                        Global.RO.Info("CryptoSign: Using TestKey");
                        _sigToCompare = _sigTest;
                    }
                }
                
            }
            public override void Run()
            {
                XRLXCryptoSign sign = new XRLXCryptoSign();
                sign.Request.sha1 = cryptoData;
                sign.Request.containerClass = 1;

                if (!sign.Execute())
                {
                    throw new UnexpectedTestResultException("XCryptoSign Failed: " + sign.GetDumpString());
                }
                if (_sigToCompare != Hexer.tohex(sign.Response.sig.data))
                {
                    StringBuilder sb = new StringBuilder();
                    sb.Append("XCryptoSign response blob did not match an expected value.");
                    sb.AppendLine(" This is most likely a key problem or an npdb configuration issue. Check that commonconfig has the correct npdb value.");
                    sb.AppendLine("Expected Response (Test): " + _sigTest);
                    sb.AppendLine("or (nCipher): " + _sigNCipher);
                    sb.AppendLine("Actual: " + Hexer.tohex(sign.Response.sig.data));

                    throw new UnexpectedTestResultException(sb.ToString());
                }
            }
        }
    }
}
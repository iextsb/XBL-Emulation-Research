using System;

using xonline.common.service;

namespace xonline.common.protocol
{
    public class XCryptoRequestBase : XRLObject2
    {
        public uint containerClass;
    }

    public class XCryptoData : WireData
    {
        [WireInfo(Min=1)]
        public uint dataLength;

        [WireInfo(SizeParam="dataLength")]
        public byte[] data;

        public XCryptoData()
        {
        }

        public XCryptoData(byte[] data)
            : this(data, data.Length)
        {
        }

        public XCryptoData(byte[] data, int dataLength)
        {
            this.data = data;
            this.dataLength = (uint)dataLength;
        }
    }

    public class XCryptoSignRequest : XCryptoRequestBase
    {
        public XCryptoData sha1;

        public override string Xrl { get { return "/xcrypto/XCryptoSign.ashx"; } }
    }

    public class XCryptoSignResponse : XRLObject2
    {
        public XCryptoData sig;
    }


    public class XCryptoVerifySignatureRequest : XCryptoRequestBase
    {
        public XCryptoData sha1;

        public XCryptoData sig;

        public override string Xrl { get { return "/xcrypto/XCryptoVerifySignature.ashx"; } }
    }

    public class XCryptoVerifySignatureResponse : XRLObject2
    {
        public bool verified;
    }


    public class XCryptoVerifyConsolePakRequest : XCryptoRequestBase
    {
        public const int DATA_SIZE = 16;

        public UInt64 consoleId;

        public XCryptoData clear;

        public XCryptoData pakEncrypted;

        public override string Xrl { get { return "/xcrypto/XCryptoVerifyConsolePak.ashx"; } }
    }

    public class XCryptoVerifyConsolePakResponse : XRLObject2
    {
        public bool verified;
    }

    public class XCryptoDecryptRequest : XCryptoRequestBase
    {
        public XCryptoData cipher;

        public override string Xrl { get { return "/xcrypto/XCryptoDecrypt.ashx"; } }
    }

    public class XCryptoDecryptResponse : XRLObject2
    {
        public XCryptoData clear;
    }

    public class XCryptoEncryptRequest : XCryptoRequestBase
    {
        public XCryptoData clear;

        public override string Xrl { get { return "/xcrypto/XCryptoEncrypt.ashx"; } }
    }

    public class XCryptoEncryptResponse : XRLObject2
    {
        public XCryptoData cipher;
    }
}

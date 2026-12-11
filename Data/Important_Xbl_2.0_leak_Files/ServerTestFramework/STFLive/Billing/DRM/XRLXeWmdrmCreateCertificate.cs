using System.IO;

using ServerTestFramework.LiveService;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Billing.DRM
{
    public class XRLXeWmdrmCreateCertificateRequest : XRLPayload
    {
        public XRLXeWmdrmCreateCertificateRequest ()
        {
            ServiceId = XOService.DRM;
        }


        public const int DEVICE_PUBLIC_KEY_LEN = 40;

        [XRLPayloadFld(Serialize=false)]
        public uint keyLength;


        //[WireInfo(Min=0, Max=0)]
        public uint flags;


        //[WireInfo(ArraySize=DEVICE_PUBLIC_KEY_LEN)]
        [WireInfo(SizeParam="keyLength")]
        public byte[] devicePublicKey;


        [XRLPayloadFld(Serialize=false)]
        public XRLXeWmdrmCreateCertificateReply reply = null;


        protected override void ReadResponse (MemoryStream responseStream)
        {
            reply = new XRLXeWmdrmCreateCertificateReply();
            reply.ReadStream(responseStream);
        }


        private string serviceName = "/xbos/XeWmdrmCreateCertificate.ashx";
        public string ServiceName
        {
            get { return serviceName; }
            set { serviceName = value; }
        }
        protected override string GetServiceName ()
        {
            return serviceName;
        }


        public override bool Execute ()
        {
            return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering));
        }
    }

    public class XRLXeWmdrmCreateCertificateReply : XRLPayload
    {
        public const int DEVICE_CERTIFICATE_BLOCK_MAX_COUNT = 2;


        //[WireInfo(Min=1, Max=DEVICE_CERTIFICATE_BLOCK_MAX_COUNT)]
        public ushort certBlockCount;


        [WireInfo(SizeParam="certBlockCount")]
        public XRLXeWmdrmCertificateBlock[] certBlocks;
    }

    public class XRLXeWmdrmCertificateBlock : XRLPayload
    {
        public const int DEVICE_CERTIFICATE_BLOCK_MAX_LEN = 3000;


        //[WireInfo(Min=1, Max=DEVICE_CERTIFICATE_BLOCK_MAX_LEN)]
        public ushort certBlockLength;


        [WireInfo(SizeParam="certBlockLength")]
        public byte[] certBlock;
    }
}
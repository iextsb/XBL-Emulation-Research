using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
    public class XRLWMID : XRLPayload
    {
        public ushort wmidLength;
        
        [WireInfo(SizeParam="wmidLength")]
        public string wmid;
        
        public uint videoType;
    }

    public class XRLXeOfferPurchaseVideoResponse : XRLPayload
    {
        public ushort wmidCount;

        [WireInfo(SizeParam="wmidCount")]
        public XRLWMID [] wmids;
    }

    public class XRLXeOfferPurchaseVideoRequest : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong userPuid;

        [XRLPayloadFld(IsMPuid=true)]
        public ulong machinePuid;

        public XRLWMID wmid;
        
        public uint expectedPrice;

        public uint paymentType;

        public ushort paymentInstrumentIDLength;

        [WireInfo(SizeParam="paymentInstrumentIDLength")]
        public string paymentInstrumentID;

        public ushort billingTokenLength;

        [WireInfo(SizeParam="billingTokenLength")]
        public string billingToken;

        public XRLXeOfferPurchaseVideoRequest()
        {
            this.paymentType = (uint)PaymentTypeEnum.Points;
            this.paymentInstrumentID = "";
            this.billingToken = "";
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeOfferPurchaseVideo.ashx";
        }

        public bool Execute(out XRLXeOfferPurchaseVideoResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeOfferPurchaseVideoResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeOfferPurchaseVideoResponse Response)
        {
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            Response=null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    Response = new XRLXeOfferPurchaseVideoResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);
                    
                    uRet = true;
                }
            }

            return uRet;
        }
    }
}

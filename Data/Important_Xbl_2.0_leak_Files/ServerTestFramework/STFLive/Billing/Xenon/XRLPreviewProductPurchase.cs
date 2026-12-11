using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
    public class OfferProductInfo : XRLPayload
    {
        public Guid offerId;

        public int productTypeId;
    }
   
    public class XRLPreviewProductPurchase : XRLPayload
    {
        [XRLPayloadFld(IsUPuid = true)]
        public ulong userPuid;

        [XRLPayloadFld(IsMPuid = true)]
        public ulong machinePuid;

        public uint offersLength;

        [WireInfo(SizeParam = "offersLength")]
        public OfferProductInfo[] offers;

        [WireInfo(HexString = true)]
        public uint paymentType;

        public ushort paymentInstrumentIDLength;

        [WireInfo(SizeParam = "paymentInstrumentIDLength")]
        public string paymentInstrumentID;

        public uint storeId = 1;

        public ushort billingTokenLength = 0;

        [WireInfo(SizeParam = "billingTokenLength")]
        public string billingToken = string.Empty;

        public XRLPreviewProductPurchase()
        {
            SetDefaults();
        }

        public XRLPreviewProductPurchase(uint schemaVersion, bool useHttpAuth)
        {
            SetDefaults();
            this.SchemaVersion = schemaVersion;
            this.UseHttpAuth = useHttpAuth;
        }

        public void SetDefaults()
        {
            // default values:
            this.machinePuid = XbosUser.DefaultMachinePuid;
            this.paymentType = (uint)PaymentTypeEnum.Points;
            this.paymentInstrumentID = "";
            this.billingToken = "";
        }

        protected override string GetServiceName()
        {
            return "/xbos/PreviewProductPurchase.ashx";
        }

        public bool Execute(out XRLXePreviewProductPurchaseResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXePreviewProductPurchaseResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXePreviewProductPurchaseResponse Response)
        {
            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            Response = null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    Response = new XRLXePreviewProductPurchaseResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXePreviewProductPurchaseResponse : XRLPayload
    {
        public Guid offerId;

        public double offerPrice;

        public PreviewSubscriptionProductInfo previewSubscriptionInfo;

        public int taxTypeId;
    }

    public class PreviewSubscriptionProductInfo : XRLPayload
    {
        public Guid subscriptionId;

        public bool autoRenewal;

        public double nextChargeAmount;

        public DateTime nextChargeDate;

        public double netPrice;

        public double discount;

        public int timeExtendedinMonths;

        public Guid defaultRenewalOfferId = Guid.Empty;
    }
}

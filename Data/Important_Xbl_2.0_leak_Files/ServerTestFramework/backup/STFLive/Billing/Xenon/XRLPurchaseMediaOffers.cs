using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{

    public class OfferMediaTypeExpectedPrice : XRLPayload
    {
        public Guid OfferId;
        public int MediaTypeId;
        public uint ExpectedPriceWhole;
        public uint ExpectedPriceFractional;
    }
    public class SubscriptionPurchaseInfo : XRLPayload
    {
        public uint subscriptionTimeExtendedInMonths = 0;
    }
    public class XRLPurchaseMediaOffers : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;

        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid;

        public uint OffersLength;

        [WireInfo(SizeParam = "OffersLength")]
        public OfferMediaTypeExpectedPrice[] Offers;

        public uint PaymentType;
        public ushort PaymentInstrumentIDLength;
        [WireInfo(SizeParam="PaymentInstrumentIDLength")]
        public string PaymentInstrumentID;
        public ushort BillingTokenLength;
        [WireInfo(SizeParam="BillingTokenLength")]
        public string BillingToken;

        [WireInfo(MinSchemaVersion = "3.3")]
        public uint StoreId = 1;

        [WireInfo(MinSchemaVersion = "6.4")]
        public SubscriptionPurchaseInfo SubscriptionPurchaseInfo = null;

        [WireInfo(MinSchemaVersion = "6.9")]
        public Guid TrackingGuid = Guid.Empty;

        public XRLPurchaseMediaOffers()
        {
            SetDefaults();
        }

        public XRLPurchaseMediaOffers(uint schemaVersion, bool useHttpAuth)
        {
            SetDefaults();
            this.SchemaVersion = schemaVersion;
            this.UseHttpAuth = useHttpAuth;
        }

        public void SetDefaults()
        {
            // default values:
            this.MachinePuid = XbosUser.DefaultMachinePuid;
            this.PaymentType = (uint)PaymentTypeEnum.Points;
            this.PaymentInstrumentID = "";
            this.BillingToken = "";
            this.SubscriptionPurchaseInfo = new SubscriptionPurchaseInfo();
        }

        public void CopyMembers(XRLPurchaseMediaOffers old)
        {
            this.UserPuid = old.UserPuid;
            this.MachinePuid = old.MachinePuid;
            this.PaymentType = old.PaymentType;
            this.PaymentInstrumentIDLength = old.PaymentInstrumentIDLength;
            this.PaymentInstrumentID = old.PaymentInstrumentID;
            this.BillingTokenLength = old.BillingTokenLength;
            this.BillingToken = old.BillingToken;
            this.SubscriptionPurchaseInfo = old.SubscriptionPurchaseInfo;

            this.OffersLength = old.OffersLength;
            if (old.Offers != null)
                this.Offers = (OfferMediaTypeExpectedPrice[])old.Offers.Clone();
            else
                this.Offers = null;

            this.SchemaVersion = old.SchemaVersion;
            this.UseHttpAuth = old.UseHttpAuth;
        }

        protected override string GetServiceName()
        {
            return "/xbos/PurchaseMediaOffers.ashx";
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering));
        }

        public override bool Execute(LiveServer sServer)
        {
            return Execute(sServer.EPDefault);
        }

        public override bool Execute(IPEndPoint endPoint)
        {
            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    uRet = true;
                }
            }

            return uRet;
        }
    }
}

using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
    public class MusicItem : XRLPayload
    {
        public ushort MnetIDLength;
        [WireInfo(SizeParam = "MnetIDLength")]
        public string MnetID;

        public uint ComponentType;

        public ushort ArtistNameLength;
        [WireInfo(SizeParam = "ArtistNameLength")]
        public string ArtistName;

        public ushort TitleFieldLength;
        [WireInfo(SizeParam = "TitleFieldLength")]
        public string TitleField;

        public int RetailPriceInPoints;
        public decimal RetailPriceInCurrency;
        public decimal WholesalePriceInCurrency;
    }

    public class XRLXeOfferPurchaseMusicRequest : XRLPayload
    {
        [XRLPayloadFld(IsUPuid = true)]
        public ulong UserPuid;

        public ushort IpAddressLength;
        [WireInfo(SizeParam = "IpAddressLength")]
        public string IpAddress;

        public ushort ExternalOrderIDLength;
        [WireInfo(SizeParam = "ExternalOrderIDLength")]
        public string ExternalOrderID;

        public ushort ItemCount;
        [WireInfo(SizeParam = "ItemCount")]
        public MusicItem[] Items;

        public uint PaymentType;

        public ushort PaymentInstrumentIDLength;
        [WireInfo(SizeParam = "PaymentInstrumentIDLength")]
        public string PaymentInstrumentID;

        public ushort BillingTokenLength;
        [WireInfo(SizeParam = "BillingTokenLength")]
        public string BillingToken;

        public XRLXeOfferPurchaseMusicRequest()
        {
            // default values:
            this.IpAddress = "10.20.2.81";
            this.PaymentType = (uint)PaymentTypeEnum.Points;
            this.PaymentInstrumentID = "";
            this.BillingToken = "";
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeOfferPurchaseMusic.ashx";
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
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    uRet = true;
                }
            }

            return uRet;
        }
    }
}

using System;
using System.Net;
using System.IO;
using xonline.common.config;
using xonline.common.protocol;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeGetUserSubscriptionDetails : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid;
        public ulong OfferId;
        public ushort InstanceIdLength = 0;
        [WireInfo(SizeParam="InstanceIdLength")]
        public string InstanceId = "";
        
        public XRLXeGetUserSubscriptionDetails()
        {
            this.MachinePuid = 0xfa00000012341234;            
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeGetUserSubscriptionDetails.ashx";
        }

        public bool Execute(out XRLXeGetUserSubscriptionDetailsResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeGetUserSubscriptionDetailsResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeGetUserSubscriptionDetailsResponse Response)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXeGetUserSubscriptionDetailsResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeGetUserSubscriptionDetailsResponse : XRLPayload
    {
        public ushort SubscriptionIdLength = 0;
        [WireInfo(SizeParam="SubscriptionIdLength")]
        public string SubscriptionId = "";
        [WireInfo(Max = XeGetUserSubscriptionDetailsResponse.maxDescriptionLength)]
        public ushort DescriptionLength = 0;
        [WireInfo(SizeParam="DescriptionLength")]
        public string Description = "";
        public byte CurrentOfferStatus;

        [WireInfo(MinSchemaVersion = "4.3")]
        public bool delayedCancel;
        [WireInfo(Max = XeGetUserSubscriptionDetailsResponse.maxFriendlyNameLength)]
        public ushort FriendlyNameLength = 0;
        [WireInfo(SizeParam="FriendlyNameLength")]
        public string FriendlyName = "";
        public byte AnniversaryDate;
        public DateTime PurchaseDate = DateTime.UtcNow;
        public DateTime ActivationDate = DateTime.UtcNow;
        public DateTime EndDate = DateTime.UtcNow;
        public byte HasViolations;
        public uint RenewalGracePeriod;
        public byte RenewalOfferStatus;
        public ulong RenewalOfferId;
        public UserSubscriptionDetailsData CurrentOfferDetails;
        public UserSubscriptionDetailsData RenewalOfferDetails;
        public PaymentInstrumentInfoEx PaymentInstrument;
    }

    public class UserSubscriptionDetailsData : XRLPayload
    {   
        public uint WholePart;
        public byte FractionalPart;
        public byte CurrencyFormat;
        public ushort IsoCodeLength;
        [WireInfo(SizeParam="IsoCodeLength")]
        public string IsoCode;
        public ushort FormattedPriceLength;
        [WireInfo(SizeParam="FormattedPriceLength")]
        public string FormattedPrice;
        public uint OfferingDetails;
    }

    
}

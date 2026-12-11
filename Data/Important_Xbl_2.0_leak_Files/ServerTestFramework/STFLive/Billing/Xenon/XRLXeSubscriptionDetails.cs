using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;


namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeSubscriptionDetails : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid;
        public byte CountryID;
        public ushort LanguageID;
        public ulong OfferID;
        public uint PaymentType; // credit card, token, points, etc
        public byte TierRequired;
        public byte RatingSystem;

		
		public XRLXeSubscriptionDetails()
		{
            // this.UserPuid, is required
			this.MachinePuid = XbosUser.DefaultMachinePuid;
			this.CountryID = 103;
			this.LanguageID = 1;
            this.OfferID = Offers.GetBaseOfferId(Offers.BaseOffers.GoldPP1Year);    // gold PP 1 year
            this.PaymentType = (uint)PaymentTypeEnum.Token;
            this.TierRequired = 6;
            this.RatingSystem = 0;  // ESRB
		}

        protected override string GetServiceName()
        {
            return "/xbos/XeSubscriptionDetails.ashx";
        }

        public bool Execute(out XRLXeSubscriptionDetailsResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeSubscriptionDetailsResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeSubscriptionDetailsResponse Response)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXeSubscriptionDetailsResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeSubscriptionDetailsResponse : XRLPayload
    {
        public BasicSubscriptionInfo BasicInfo;
    }
}
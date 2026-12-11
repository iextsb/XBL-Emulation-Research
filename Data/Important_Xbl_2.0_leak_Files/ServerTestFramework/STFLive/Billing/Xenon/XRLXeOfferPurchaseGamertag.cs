using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeOfferPurchaseGamertag : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        [XRLPayloadFld(IsCountryId=true)]
        public byte CountryID;
        public ushort LanguageID;
		[XRLPayloadFld(IsTier=true)]
        public byte Tier;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid;
        public ulong OfferID;
        public uint PaymentType;
        public ushort BillingTokenLength;
        [WireInfo(SizeParam="BillingTokenLength")]
        public string BillingToken;
        public ushort GamertagLength;
        [WireInfo(SizeParam="GamertagLength")]
        public string Gamertag;

        public XRLXeOfferPurchaseGamertag()
        {
            this.CountryID = 103;   // US
            this.LanguageID = 1;    // en
            this.Tier = 3;          // silver
            this.MachinePuid = XbosUser.DefaultMachinePuid;
            this.OfferID = Offers.GetBaseOfferId(Offers.BaseOffers.GamertagChange);
            this.PaymentType = (uint)PaymentTypeEnum.Points;
            this.BillingToken = "";
            this.Gamertag = "";
        }

        public void CopyMembers(XRLXeOfferPurchaseGamertag old)
        {
            this.UserPuid = old.UserPuid;
            this.CountryID = old.CountryID;
            this.LanguageID = old.LanguageID;
            this.Tier = old.Tier;
            this.MachinePuid = old.MachinePuid;
            this.OfferID = old.OfferID;
            this.PaymentType = old.PaymentType;
            this.BillingToken = old.BillingToken;
            this.Gamertag = old.Gamertag;
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeOfferPurchaseGamertag.ashx";
        }

        public override bool Execute()
        {
            XRLXeOfferPurchaseGamertagResponse reply;
            return Execute(out reply);
        }

        public bool Execute(out XRLXeOfferPurchaseGamertagResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeOfferPurchaseGamertagResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeOfferPurchaseGamertagResponse Response)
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
                    Response = new XRLXeOfferPurchaseGamertagResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }

        protected override void ReadResponse(MemoryStream responseStream)
        {
        }
    }

    public class XRLXeOfferPurchaseGamertagResponse : XRLPayload
    {
        public byte NewKeyLength;
        [WireInfo(SizeParam="NewKeyLength")]
        public byte [] NewKey;
    }
}
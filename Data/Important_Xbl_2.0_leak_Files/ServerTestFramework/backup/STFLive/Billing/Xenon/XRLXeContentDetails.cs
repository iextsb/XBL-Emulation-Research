using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;


namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeContentDetails : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        public byte CountryId;
        public ushort LanguageId;

        [WireInfo(MinSchemaVersion = "2.0")]
        public ushort Offers;        // count of offers

        [WireInfo(SizeParam = "Offers", MinSchemaVersion = "2.0")]
        public ulong[] OfferIDs;

        [WireInfo(MaxSchemaVersion = "1.0")]
        public ulong OfferId;

        public uint PaymentType; // credit card, token, points, etc
        public byte TierRequired;
        public byte RatingSystem;

        public XRLXeContentDetails()
        {
            SetDefaults();
        }

        public XRLXeContentDetails(uint schemaVersion, bool useHttpAuth)
        {
            SetDefaults();
            this.SchemaVersion = schemaVersion;
            this.UseHttpAuth = useHttpAuth;
        }

        private void SetDefaults()
        {
            // setup some default values
            this.CountryId = 103;
            this.LanguageId = 1;
            this.PaymentType = (uint)PaymentTypeEnum.Points;
            this.TierRequired = 3;
            this.RatingSystem = 0;  // ESRB
       }

        public void CopyMembers(XRLXeContentDetails old)
        {
            this.UserPuid = old.UserPuid;
            this.CountryId = old.CountryId;
            this.LanguageId = old.LanguageId;
            this.OfferId = old.OfferId;
            this.PaymentType = old.PaymentType;
            this.TierRequired = old.TierRequired;
            this.RatingSystem = old.RatingSystem;

            this.Offers = old.Offers;
            if (old.OfferIDs != null)
                this.OfferIDs = (ulong[])old.OfferIDs.Clone();
            else
                this.OfferIDs = null;

            this.SchemaVersion = old.SchemaVersion;
            this.UseHttpAuth = old.UseHttpAuth;
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeContentDetails.ashx";
        }

        public bool Execute(out XRLXeContentDetailsResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeContentDetailsResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeContentDetailsResponse Response)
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
                    Response = new XRLXeContentDetailsResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeContentDetailsResponse : XRLPayload
    {
        [WireInfo(MinSchemaVersion = "2.0")]
        public ushort OffersReturned;

        [WireInfo(SizeParam = "OffersReturned", MinSchemaVersion = "2.0")]
        public BasicContentInfo[] Infos;

        [WireInfo(MaxSchemaVersion = "1.0")]
        public BasicContentInfo BasicInfo;
    }
}
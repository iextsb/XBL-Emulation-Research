using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;


namespace ServerTestFramework.LiveService.Billing
{
    public class XRLInGameContentAvailable : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        public byte CountryID;
        public ushort LiveLanguageID;
        public byte TierRequired;
        [XRLPayloadFld(IsTitleId=true)]
        public uint TitleID;
        public DateTime lastViewed;
        [WireInfo(HexString = true, MinSchemaVersion = "5.5")]
        public uint avatarBodyTypes;  // Avatar Body Types 

        public XRLInGameContentAvailable()
        {
            SetDefaults();

            this.Slot.SetClientType(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.Xenon);
        }

        public XRLInGameContentAvailable(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType clientType)
        {
            SetDefaults();

            this.Slot.SetClientType(clientType);
        }

        private void SetDefaults()
        {
            // setup some default values
            this.CountryID = 103;
            this.LiveLanguageID = 1;
            this.TierRequired = 3;
            this.lastViewed = DateTime.UtcNow;
            this.SchemaVersion = WireData.MakeSchemaVersion(5, 1);
        }


        protected override string GetServiceName()
        {
            return "/xbos/InGameContentAvailable.ashx";
        }

        public bool Execute(out XRLInGameContentAvailableResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLInGameContentAvailableResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLInGameContentAvailableResponse Response)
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
                    Response = new XRLInGameContentAvailableResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLInGameContentAvailableResponse : XRLPayload
    {
        public byte NewOffersLength = 32;
        [WireInfo(SizeParam="NewOffersLength")]
        public uint [] NewOffers;
        public byte TotalOffersLength = 32;
        [WireInfo(SizeParam="TotalOffersLength")]
        public uint [] TotalOffers;
    }
}

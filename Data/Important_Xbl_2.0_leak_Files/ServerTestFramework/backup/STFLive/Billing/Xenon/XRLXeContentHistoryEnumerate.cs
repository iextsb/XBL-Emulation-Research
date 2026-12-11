using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeContentHistoryEnumerate : XRLPayload
    {
        public static byte QueryForIsAcquirable      = 0x01;

        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;

        [WireInfo(MinSchemaVersion = "3.0")]
        public ulong MachinePuid;
        public byte CountryID;
        public ushort LanguageID;
        public uint OfferType; // content, points bundle, gamertag, etc
        public byte RequestFlags; // userPlayedGameFilter, userHasPurchasedFilter
        public int StartingIndex;
        public int MaxResults;

        // set all default values
        public XRLXeContentHistoryEnumerate()
        {
            SetDefaults();
        }

        public XRLXeContentHistoryEnumerate(bool useHttpAuth)
        {
            this.UseHttpAuth = useHttpAuth;
            SetDefaults();
        }

        public XRLXeContentHistoryEnumerate(uint schemaVersion, bool useHttpAuth)
        {
            SetDefaults();
            this.SchemaVersion = schemaVersion;
            this.UseHttpAuth = useHttpAuth;
        }

        private void SetDefaults()
        {
            this.UserPuid = 0;          // a valid user puid should be passed in
            this.CountryID = 103;       // US
            this.LanguageID = 1;        // English
            this.StartingIndex = 0;     // zero based
            this.MaxResults = 30;       // client uses this value
            this.OfferType = 0xffffffff;        // all offer types
            this.RequestFlags = 0;              // no flag is set
            this.MachinePuid = 0xfa00000012341234; // xenon machine puid
        }

        public void CopyMembers(XRLXeContentHistoryEnumerate old)
        {
            this.UserPuid = old.UserPuid;
            this.CountryID = old.CountryID;
            this.LanguageID = old.LanguageID;
            this.OfferType = old.OfferType;
            this.RequestFlags = old.RequestFlags;
            this.StartingIndex = old.StartingIndex;
            this.MaxResults = old.MaxResults;
            this.MachinePuid = old.MachinePuid;
            
            this.SchemaVersion = old.SchemaVersion;
            this.UseHttpAuth = old.UseHttpAuth;
        }

        public bool isAcquirableOnlyFilter
        {
            get
            {
                return IsFlagSet(QueryForIsAcquirable, RequestFlags);
            }
            set
            {
                SetFlag(QueryForIsAcquirable, value, ref RequestFlags);
            }
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeContentHistoryEnumerate.ashx";
        }

        public bool Execute(out XRLXeContentHistoryEnumerateResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeContentHistoryEnumerateResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeContentHistoryEnumerateResponse Response)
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
                    Response = new XRLXeContentHistoryEnumerateResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeContentHistoryEnumerateResponse : XRLPayload
    {
        public ushort OffersReturned;
        [WireInfo(SizeParam="OffersReturned")]
        public XRLBasicContentHistoryInfo[] Offers;
        public uint OffersTotal;
    }
}

using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeContentEnumerate2 : XRLPayload
    {
        public static byte NoRating                    = 0xff;
        
        public static byte UserPlayedGameFilter        = 0x01;    // not used
        public static byte UserHasPurchasedFilter      = 0x02;    //       -- This path is only used by Spring06 (and earlier) versions of the Console Flash, and so has been removed.
                                                                                        //      -- Purchase history has been split out into its own API XeContentHistoryEnumerate
        public static byte NewContentOnlyFilter        = 0x04;
        public static byte MatchRequiredTierFilter     = 0x08;

        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        public byte CountryID;
        public ushort LanguageID;
        public ushort GameRating;
        public uint OfferType; // content, points bundle, gamertag, etc
        public uint PaymentType; // credit card, token, points, etc
        public byte TierRequired;
        // [XRLPayloadFld(IsTitleId=true)]
        public uint TitleID;
        public uint TitleCategories;
        public byte RequestFlags; // userPlayedGameFilter, userHasPurchasedFilter
        public int StartingIndex;
        public int MaxResults;
        public int GenreID;

        // set all default values
        public XRLXeContentEnumerate2()
        {
            SetDefaults();
        }

        public XRLXeContentEnumerate2(uint schemaVersion, bool useHttpAuth)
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
            this.GameRating = 0x00ff;   // US, Allow all games
            this.TierRequired = 3;      // silver
            this.GenreID = 0;           // root genres, across all product type ids (product type id = 0)
            this.OfferType = 0xffffffff;        // all offer types
            this.RequestFlags = 0;              // no flag is set
            this.PaymentType = 0xffffffff;      // all payment types
            this.TitleID = 0;                   // all titles
            this.TitleCategories = 0xffffffff;  // not used
        }

        public void CopyMembers(XRLXeContentEnumerate2 old)
        {
            this.UserPuid = old.UserPuid;
            this.CountryID = old.CountryID;
            this.LanguageID = old.LanguageID;
            this.GameRating = old.GameRating;
            this.OfferType = old.OfferType;
            this.PaymentType = old.PaymentType;
            this.TierRequired = old.TierRequired;
            this.TitleID = old.TitleID;
            this.TitleCategories = old.TitleCategories;
            this.RequestFlags = old.RequestFlags;
            this.StartingIndex = old.StartingIndex;
            this.MaxResults = old.MaxResults;
            this.GenreID = old.GenreID;

            this.SchemaVersion = old.SchemaVersion;
            this.UseHttpAuth = old.UseHttpAuth;
        }

        public bool userPlayedGameFilter
        {
            get
            {
                return IsFlagSet(UserPlayedGameFilter, RequestFlags);
            }
            set
            {
                SetFlag(UserPlayedGameFilter, value, ref RequestFlags);
            }
        }

        public bool userHasPurchasedFilter
        {
            get
            {
                return IsFlagSet(UserHasPurchasedFilter, RequestFlags);
            }
            set
            {
                SetFlag(UserHasPurchasedFilter, value, ref RequestFlags);
            }
        }

        public bool newContentOnlyFilter
        {
            get
            {
                return IsFlagSet(NewContentOnlyFilter, RequestFlags);
            }
            set
            {
                SetFlag(NewContentOnlyFilter, value, ref RequestFlags);
            }
        }

        public bool matchRequiredTierFilter
        {
            get
            {
                return IsFlagSet(MatchRequiredTierFilter, RequestFlags);
            }
            set
            {
                SetFlag(MatchRequiredTierFilter, value, ref RequestFlags);
            }
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeContentEnumerate2.ashx";
        }

        public bool Execute(out XRLXeContentEnumerateResponse2 Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeContentEnumerateResponse2 Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeContentEnumerateResponse2 Response)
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
                    Response = new XRLXeContentEnumerateResponse2();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeContentEnumerateResponse2 : XRLPayload
    {
        public ushort OffersReturned;
        [WireInfo(SizeParam="OffersReturned")]
        public BasicContentInfo[] Offers;
        public uint OffersTotal;
    }
}
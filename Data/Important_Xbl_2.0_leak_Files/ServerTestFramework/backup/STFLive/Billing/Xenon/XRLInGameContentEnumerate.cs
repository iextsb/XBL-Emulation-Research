using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Billing
{
    public class XRLInGameContentEnumerate : XRLPayload
    {
        public static byte HideUnratedContentFilter    = 0x01;    

        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid;
        public byte CountryID;
        public ushort LiveLanguageID;
        public ushort EmsGameRating;
        public uint OfferType; // content, points bundle, gamertag, etc
        public byte TierRequired;
        // [XRLPayloadFld(IsTitleId=true)]
        public uint TitleID;
        public uint TitleCategories;
        public byte RequestFlags; // userPlayedGameFilter, userHasPurchasedFilter
        [WireInfo(MinSchemaVersion = "5.1")]
        public ushort offerIdsLength;
        [WireInfo(SizeParam = "offerIdsLength", MinSchemaVersion = "5.1")]
        public ulong[] offerIDs;

        [WireInfo(HexString = true, MinSchemaVersion = "5.5")]
        public uint avatarBodyTypes;  // Avatar Body Types 
        
        public int StartingIndex;
        public int MaxResults;

        // set all default values
        public XRLInGameContentEnumerate()
        {
            SetDefaults();
        }

        public XRLInGameContentEnumerate(uint schemaVersion, bool useHttpAuth)
        {
            SetDefaults();
            this.SchemaVersion = schemaVersion;
            this.UseHttpAuth = useHttpAuth;
        }

        public XRLInGameContentEnumerate(uint schemaVersion, bool useHttpAuth, ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType clientType)
        {
            SetDefaults();
            this.SchemaVersion = schemaVersion;
            this.UseHttpAuth = useHttpAuth;

            // override with different ClientType machine puid
            RandomEx rand = new RandomEx();
            this.MachinePuid = rand.GenerateRandomMachineId(clientType);
        }

        private void SetDefaults()
        {
            this.UserPuid = 0;          // a valid user puid should be passed in
            this.CountryID = 103;       // US
            this.LiveLanguageID = 1;        // English
            this.StartingIndex = 0;     // zero based
            this.MaxResults = 30;       // client uses this value
            this.EmsGameRating = 0x00ff;   // US, Allow all games
            this.TierRequired = 3;      // silver
            this.OfferType = 0xffffffff;        // all offer types
            this.RequestFlags = 0;              // no flag is set
            this.TitleID = 0;                   // all titles
            this.TitleCategories = 0xffffffff;  // not used
            this.offerIDs = new ulong[0];
            this.offerIdsLength = 0;

            // default to a valid Xenon machine puid
            RandomEx rand = new RandomEx();
            this.MachinePuid = rand.GenerateRandomMachineId(ServerTestFramework.LiveService.FakeSG.CSGInfo.ClientType.Xenon);
        }

        public void CopyMembers(XRLInGameContentEnumerate old)
        {
            this.UserPuid = old.UserPuid;
            this.MachinePuid = old.MachinePuid;
            this.CountryID = old.CountryID;
            this.LiveLanguageID = old.LiveLanguageID;
            this.EmsGameRating = old.EmsGameRating;
            this.OfferType = old.OfferType;
            this.TierRequired = old.TierRequired;
            this.TitleID = old.TitleID;
            this.TitleCategories = old.TitleCategories;
            this.RequestFlags = old.RequestFlags;
            this.StartingIndex = old.StartingIndex;
            this.MaxResults = old.MaxResults;
            if (old.offerIDs != null)
                this.offerIDs = (ulong[])old.offerIDs.Clone();
            else
                this.offerIDs = null;
            this.offerIdsLength = old.offerIdsLength;

            this.SchemaVersion = old.SchemaVersion;
            this.UseHttpAuth = old.UseHttpAuth;
        }

        public bool hideUnratedContentFilter
        {
            get
            {
                return IsFlagSet(HideUnratedContentFilter, RequestFlags);
            }
            set
            {
                SetFlag(HideUnratedContentFilter, value, ref RequestFlags);
            }
        }

        protected override string GetServiceName()
        {
            return "/xbos/InGameContentEnumerate.ashx";
        }

        public bool Execute(out XRLInGameContentEnumerateResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLInGameContentEnumerateResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLInGameContentEnumerateResponse Response)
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
                    Response = new XRLInGameContentEnumerateResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLInGameContentEnumerateResponse : XRLPayload
    {
        public ushort OffersReturned;
        [WireInfo(SizeParam="OffersReturned")]
        public InGameContentInfo[] Offers;
        public uint OffersTotal;
    }
    
    public class InGameContentInfo : XRLPayload
    {
        static ushort UserHasPurchased          = 0x0001;
        static ushort IsAcquirable              = 0x0002;
        static ushort IsUnrestricted            = 0x0004;
        static ushort IsUnrated                 = 0x0008;

        public InGameContentInfo()
        {
            ResponseFlags = 0;
        }

        public ulong OfferID;

        public ushort OfferNameLength;
        [WireInfo(SizeParam="OfferNameLength", NullTerminated=true)]
        public string OfferName;
        public uint OfferType;
        [WireInfo(ArraySize=(int)XOn.XONLINE_CONTENT_ID_LEN)]
        public byte[] ContentId;
        
        public uint LicenseMask;

        public uint TitleID;
        public uint TitleCategory;
        public ushort TitleNameLength;
        [WireInfo(SizeParam="TitleNameLength", NullTerminated=true)]
        public string TitleName;
        public byte TierRequired;
        public ushort EmsGameRating;
        public ushort ResponseFlags; // userHasPurchased, userHasViewed
        public uint PackageSize;
        public uint InstallSize;
        public int SellTextLength;
        [WireInfo(SizeParam="SellTextLength", NullTerminated=true)]
        public string SellText;

        public uint AssetID;
        public uint PurchaseQuantity;

        public byte PricesLength;
        [WireInfo(SizeParam="PricesLength")]
        public InGameOfferPrice[] Prices;
        
        public bool userHasPurchased
        {
            get
            {
                return IsFlagSet(UserHasPurchased, ResponseFlags);
            }
            set
            {
                SetFlag(UserHasPurchased, value, ref ResponseFlags);
            }
        }

        public bool isAcquirable
        {
            get
            {
                return IsFlagSet(IsAcquirable, ResponseFlags);
            }
            set
            {
                SetFlag(IsAcquirable, value, ref ResponseFlags);
            }
        }

        public bool isUnrestricted
        {
            get
            {
                return IsFlagSet(IsUnrestricted, ResponseFlags);
            }
            set
            {
                SetFlag(IsUnrestricted, value, ref ResponseFlags);
            }
        }

        public bool isUnrated
        {
            get
            {
                return IsFlagSet(IsUnrated, ResponseFlags);
            }
            set
            {
                SetFlag(IsUnrated, value, ref ResponseFlags);
            }
        }
    }


    public class InGameOfferPrice : XRLPayload
    {
        public uint PaymentType;
        public int Price;
        public ushort PriceTextLength;
        [WireInfo(SizeParam="PriceTextLength")]
        public string PriceText;
    }

}

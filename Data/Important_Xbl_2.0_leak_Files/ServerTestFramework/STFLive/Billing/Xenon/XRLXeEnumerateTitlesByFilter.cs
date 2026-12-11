using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeEnumerateTitlesByFilter : XRLPayload
    {
        static ushort QueryForNew = 0x0001;
        static ushort QueryForPlayed = 0x0002;

        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        public byte CountryId;
        public ushort LanguageId;
        public uint StartIndex;
        public uint MaxCount;
        public ushort GameRating;
        public byte TierRequired;
        public int GenreId = 0;
        public uint OfferType = 0;
        public ushort RequestFlags; // new content filter, games played filter

        // set all default values
        public XRLXeEnumerateTitlesByFilter()
        {
            this.UserPuid = 0;          // a valid user puid should be passed in
            this.CountryId = 103;       // US
            this.LanguageId = 1;        // English
            this.StartIndex = 0;        // zero based
            this.MaxCount = 30;         // client uses this value
            this.GameRating = 0x3fff;   // no parental control
            this.TierRequired = 3;      // silver
            this.GenreId = 0;           // root genres, across all product type ids (product type id = 0)
            this.OfferType = 0xffffffff;// all offer types
            this.RequestFlags = 0;      // no flag is set
        }

        public void CopyMembers(XRLXeEnumerateTitlesByFilter old)
        {
            this.UserPuid = old.UserPuid;
            this.CountryId = old.CountryId;
            this.LanguageId = old.LanguageId;
            this.GameRating = old.GameRating;
            this.OfferType = old.OfferType;
            this.TierRequired = old.TierRequired;
            this.RequestFlags = old.RequestFlags;
            this.StartIndex = old.StartIndex;
            this.MaxCount = old.MaxCount;
            this.GenreId = old.GenreId;

            this.SchemaVersion = old.SchemaVersion;
            this.UseHttpAuth = old.UseHttpAuth;
        }

        public bool GamesWithNewContentFilter
        {
            get
            {
                return IsFlagSet(QueryForNew, RequestFlags);
            }
            set
            {
                SetFlag(QueryForNew, value, ref RequestFlags);
            }
        }

        public bool GamesPlayedFilter
        {
            get
            {
                return IsFlagSet(QueryForPlayed, RequestFlags);
            }
            set
            {
                SetFlag(QueryForPlayed, value, ref RequestFlags);
            }
        }


        protected override string GetServiceName()
        {
            return "/xbos/XeEnumerateTitlesByFilter.ashx";
        }

        public bool Execute(out XRLXeEnumerateTitlesByFilterResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeEnumerateTitlesByFilterResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeEnumerateTitlesByFilterResponse Response)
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
                    Response = new XRLXeEnumerateTitlesByFilterResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeEnumerateTitlesByFilterResponse : XRLPayload
    {
        public uint TitlesReturned = 0;
        [WireInfo(SizeParam="TitlesReturned")]
        public EnumeratedTitleInfo [] Titles;
        public uint TotalTitleCount = 0;
    }

    public class EnumeratedTitleInfo : XRLPayload
    {
        public ushort TitleNameLength;
        [WireInfo(SizeParam="TitleNameLength")]
        public string TitleName;
        public uint TitleId;
        public bool Played;     // not used
        public uint PurchasedContentCount;  // not used. It was remove from the 2006 spring release.
        public uint TotalContentCount;
        public bool NewContentExists;
    }
}

using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeBannerGetList : XRLPayload
    {
        public enum BannerListLevel : byte
        {
            BannerOnly = 1,
            HotList = 2
        }

        public enum BannerType : byte
        {
            Min = 0,
            Live_Blade_Billboard = 0,
            Live_Blade_Marketplace = 1,
            Marketplace_Storefront = 2,
            V1_Marketplace_Demos_and_Game_Videos = 3,
            V1_Marketplace_Games = 4,
            V1_Marketplace_Themes_and_Gamer_Pictures = 5,
            Games_Blade_Arcade_Banner = 6,
            V1_Marketplace_Arcade = 7,
            V1_Marketplace_Game_Demos = 8,
            V1_Marketplace_Trailers_and_Game_Videos = 9,
            V1_Marketplace_Gamer_Pictures = 10,
            V1_Marketplace_Media_and_Entertainment = 11,
            MediaMarketplace_Video_Main_Large = 12,
            MediaMarketplace_Video_Main_Small = 13,
            MediaMarketplace_Video_Movies_Main = 14,
            MediaMarketplace_Video_TV_Main = 15,
            MediaMarketplace_Video_Music_Videos_Main = 16,
            MediaMarketplace_Video_Viral_Main_Top = 17,
            MediaMarketplace_Video_Viral_Main_Middle = 18,
            MediaMarketpalce_Video_Viral_Main_Bottom = 19,
            V2_Marketplace_Demos_and_Game_Videos = 20,
            V2_Marketplace_Games = 21,
            V2_Marketplace_Themes_and_Gamer_Pictures = 22,
            V2_Marketplace_Arcade = 23,
            V2_Marketplace_Game_Demos = 24,
            V2_Marketplace_Trailers_and_Game_Videos = 25,
            V2_Marketplace_Gamer_Pictures = 26,
            V2_Marketplace_Media_and_Entertainment = 27,
            V2_Marketplace_Game_Trailers = 28,
            V2_Marketplace_Gaming_Community = 29,
            V2_Marketplace_Game_Tips_and_Support_Videos = 30,
            // Added in Spring 2007
            V2_Games_Blade_Title_Promo = 31,
            V2_Marketplace_Games_Small = 32,
            V2_Marketplace_Game_Arcade_Small = 33,
            V2_Marketplace_GameDemos_Small = 34,
            V2_Marketplace_ThemesGamerPic_Small = 35,
            V2_Marketplace_Video_GameVideo_US_Small = 36,
            V2_Marketplace_Video_GameVideo_US_Large = 37,
            V2_Marketplace_Video_NonUS_Small = 38,
            V2_Marketplace_Video_GameVideo_NonUS_Small = 39,
            // Begin Future Slots
            V2_Marketplace_Future_Banner_A = 40,
            V2_Marketplace_Future_Banner_B = 41,
            V2_Marketplace_Future_Banner_C = 42,
            V2_Marketplace_Future_Banner_D = 43,
            V2_Marketplace_Future_Banner_E = 44,
            V2_Marketplace_Future_Banner_F = 45,
            V2_Marketplace_Future_Banner_G = 46,
            V2_Marketplace_Future_Banner_H = 47,
            // End Future Slots
            Max,
        }

        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        public uint LangId;
        public byte Level;
        public int  StartingIndex;
        public int  MaxResults;

        public XRLXeBannerGetList()
        {
            SetDefaults();
        }

        public XRLXeBannerGetList(uint schemaVersion)
        {
            SetDefaults();
            this.SchemaVersion = schemaVersion;
        }

        private void SetDefaults()
        {
            // init some dummy values
            this.LangId = 1;
            this.Level = (byte)BannerListLevel.BannerOnly;
            this.StartingIndex = 0;
            this.MaxResults = 10;
        }
        
        protected override string GetServiceName()
        {
            return "/xbos/XeBannerGetList.ashx";
        }

        // *************************************************
        // BASE LIST REQUESTS
        // *************************************************
        public bool Execute(out XRLXeBannerGetListResponse_BaseList Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeBannerGetListResponse_BaseList Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeBannerGetListResponse_BaseList Response)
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
                    Response = new XRLXeBannerGetListResponse_BaseList();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }

        // *************************************************
        // HOT LIST REQUESTS
        // *************************************************
        public bool Execute(out XRLXeBannerGetListResponse_HotList Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeBannerGetListResponse_HotList Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeBannerGetListResponse_HotList Response)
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
                    Response = new XRLXeBannerGetListResponse_HotList();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }

    }


    // *************************************************
    // RESPONSE OBJECTS
    // *************************************************
    public class XRLXeBannerGetListResponse_BaseList : XRLPayload
    {
        public DateTime Expires;   // how long can the list be cached by client
        public int CultureId;
        public ushort BannerCountTotal = 0;
        public ushort BannerCount = 0;
        [WireInfo(SizeParam="BannerCount")]
        public BannerBaseListEntry[] BannerList = null;  // can be BannerHotListEntry[]
    }

    public class XRLXeBannerGetListResponse_HotList : XRLPayload
    {
        public DateTime Expires;   // how long can the list be cached by client
        public int CultureId;
        public ushort BannerCountTotal = 0;
        public ushort BannerCount = 0;
        [WireInfo(SizeParam="BannerCount")]
        public BannerHotListEntry[] HotList = null;
    }


    public class BannerBaseListEntry : XRLPayload
    {
        public byte BannerType;
        public bool IsMyGame;  // whether banner shows on personalized pages
        public ushort Width;
        public ushort Height;
        public ushort PathLength;
        [WireInfo(SizeParam="PathLength")]
        public string Path;
    }

    public class BannerHotListEntry : XRLPayload
    {
        public byte BannerType;
        public bool IsMyGame;  // whether banner shows on personalized pages
        public ushort Width;
        public ushort Height;
        public ushort PathLength;
        [WireInfo(SizeParam="PathLength")]
        public string Path;
        public uint TitleId;
        public ushort TitleNameLength;
        [WireInfo(SizeParam="TitleNameLength")]
        public string TitleName;
        public ulong OfferId;
        public ushort OfferNameLength;
        [WireInfo(SizeParam="OfferNameLength")]
        public string OfferNameName;
        public OfferPrice Price;
        public DateTime DateApproved;
    }
}

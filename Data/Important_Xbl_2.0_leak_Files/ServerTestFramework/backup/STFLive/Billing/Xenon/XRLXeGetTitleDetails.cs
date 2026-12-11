using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;


namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeGetTitleDetails : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        [XRLPayloadFld(IsTitleId=true)]
        public uint TitleId;
        public byte CountryId;
        public ushort LanguageId;
        public byte TierRequired;

        public XRLXeGetTitleDetails()
        {
            this.CountryId = 103;   // US
            this.LanguageId = 1;    // en
            this.TierRequired = 3;  // silver
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeGetTitleDetails.ashx";
        }

        public bool Execute(out XRLXeGetTitleDetailsResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeGetTitleDetailsResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeGetTitleDetailsResponse Response)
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
                    Response = new XRLXeGetTitleDetailsResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeGetTitleDetailsResponse : XRLPayload
    {
        public ushort GameRating;
        public ushort TitleLength;
        [WireInfo(SizeParam="TitleLength")]
        public string Title;
        public ushort SellTextLength;
        [WireInfo(SizeParam="SellTextLength")]
        public string SellText;
        public ushort DeveloperLength;
        [WireInfo(SizeParam="DeveloperLength")]
        public string Developer;
        public ushort PublisherLength;
        [WireInfo(SizeParam="PublisherLength")]
        public string Publisher;
        public ushort GenreLength;
        [WireInfo(SizeParam="GenreLength")]
        public string Genre;
        public bool SubscriptionContent;
        public bool ThemeContent;
        public bool DemoContent;
        public bool TrailerContent;
        public bool Played;
    }
}

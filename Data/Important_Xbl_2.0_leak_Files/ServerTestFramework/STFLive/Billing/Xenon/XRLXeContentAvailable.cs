using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;


namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeContentAvailable : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;
        public byte CountryID;
        public byte TierRequired;
        [XRLPayloadFld(IsTitleId=true)]
        public uint TitleID;

        public XRLXeContentAvailable()
        {
            // setup some default values
            this.CountryID = 103;
            this.TierRequired = 3;
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeContentAvailable.ashx";
        }

        public bool Execute(out XRLXeContentAvailableResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeContentAvailableResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeContentAvailableResponse Response)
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
                    Response = new XRLXeContentAvailableResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeContentAvailableResponse : XRLPayload
    {
        public byte NewOffersLength = 32;
        [WireInfo(SizeParam="NewOffersLength")]
        public uint [] NewOffers;
        public byte TotalOffersLength = 32;
        [WireInfo(SizeParam="TotalOffersLength")]
        public uint [] TotalOffers;
    }
}

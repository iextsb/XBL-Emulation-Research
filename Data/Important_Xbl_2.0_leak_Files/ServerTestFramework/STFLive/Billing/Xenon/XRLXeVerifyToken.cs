using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;


namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeVerifyToken : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;

        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid;

        public ushort BillingTokenLength;
        [WireInfo(SizeParam="BillingTokenLength")]

        public string BillingToken;

        public uint StoreId = 1;

        protected override string GetServiceName()
        {
            return "/xbos/XeVerifyToken.ashx";
        }

        public bool Execute(out XRLXeVerifyTokenResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeVerifyTokenResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeVerifyTokenResponse Response)
        {
            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXeVerifyTokenResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XeXboxOfferInfo : XRLPayload
    {
        public ulong OfferId;
        public uint OfferTypeId;
    }

    public class XeEmsOfferInfo : XRLPayload
    {
        public Guid OfferId;
        public Guid MediaId;
        public uint MediaTypeId;
    }

    public enum OfferCatalogTypeEnum
    {
        Unknown     = 0,
        Xbox        = 1,
        Ems         = 2
    }

    public class XRLXeVerifyTokenResponse : XRLPayload
    {
        public ushort OfferCatalogType;
        public XeXboxOfferInfo XboxOfferInfo;
        public XeEmsOfferInfo EmsOfferInfo;
    }

}

using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;


namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeOfferingVerifyToken : XRLPayload
    {
		public byte CountryId;
		public ushort VoucherLength;
		[WireInfo(SizeParam="VoucherLength")]
		public string Voucher;
        [XRLPayloadFld(MinSchemaVersion="4.2", IsUPuid=true)]
        public ulong userPuid = 0;

        public XRLXeOfferingVerifyToken()
        {
            this.CountryId = 103; // US
        }


        protected override string GetServiceName()
        {
            return "/xbos/XeOfferingVerifyToken.ashx";
        }

        public bool Execute(out XRLXeOfferingVerifyTokenResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeOfferingVerifyTokenResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeOfferingVerifyTokenResponse Response)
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
                    Response = new XRLXeOfferingVerifyTokenResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeOfferingVerifyTokenResponse : XRLPayload
    {
		public ulong OfferId;
		public uint OfferTypeId;
    }
}

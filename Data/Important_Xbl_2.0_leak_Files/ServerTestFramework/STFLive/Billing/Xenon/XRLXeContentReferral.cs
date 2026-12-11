using System;
using System.Net;
using System.IO;
using xonline.common.config;
using xonline.common.service;


namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeContentReferral : XRLPayload
    {

        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserId;
        [WireInfo(ArraySize=(int)XOn.XONLINE_CONTENT_ID_LEN)]
        public byte[] ContentId;

        protected override string GetServiceName()
        {
            return "/xbos/XeContentReferral.ashx";
        }

        public bool Execute(out XRLXeContentReferralResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeContentReferralResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeContentReferralResponse Response)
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
                    Response = new XRLXeContentReferralResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeContentReferralResponse : XRLPayload
    {
        public uint PackageSize;
        public uint InstallSize;
        [WireInfo(ArraySize=(int)XOn.XONLINE_CONTENT_SYMMETRIC_KEY_LEN)]
        public byte[] SymKey;
        [WireInfo(ArraySize=(int)XOn.XONLINE_CONTENT_PUBLIC_KEY_LEN)]
        public byte[] PubKey;
        public ushort LocationsCount;
        [WireInfo(SizeParam="LocationsCount")]
        public XeContentReferralLocation[] Locations;
    }

    public class XeContentReferralLocation : XRLPayload
    {
        public ushort Rank;
        public ushort XrlLength;
        [WireInfo(SizeParam="XrlLength")]
        public string Xrl;
    }

}
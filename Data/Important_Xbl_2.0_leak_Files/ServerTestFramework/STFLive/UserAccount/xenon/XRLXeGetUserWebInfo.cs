using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeGetUserWebInfo : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;

        [WireInfo(MinSchemaVersion = "4.0")]
        public uint ServiceType = (uint)ServiceTypeEnum.XboxLive;

        public XRLXeGetUserWebInfo()
        {
            // need to use HTTP auth for web-only requests
            UseHttpAuth = true;

            // need to be the web_title_id to use this SPI
            Slot.titleId = XOn.WEB_TITLE_ID;
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeGetUserWebInfo.ashx";
        }

        public bool Execute(out XRLXeGetUserWebInfoResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs_int), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeGetUserWebInfoResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeGetUserWebInfoResponse Response)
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
                    Response = new XRLXeGetUserWebInfoResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeGetUserWebInfoResponse : XRLPayload
    {
        [WireInfo(Serialize = false)]
        public static DateTime DummyMinDate = new DateTime(1900, 1, 1);

        [WireInfo(ArraySize = XOn.PRIVILEGE_DWORD_LENGTH)]
        public uint[] UserPrivileges;
        public uint Tier;
        public DateTime LastWebActivity;
        public int ParentalControlGroupId;

        [WireInfo(MinSchemaVersion = "2.0")]
        public byte UserType;

        [WireInfo(MinSchemaVersion = "4.0")]
        public bool BillingUnavailable;

        [WireInfo(MinSchemaVersion = "4.0")]
        public bool IsLightweight;

        [WireInfo(MinSchemaVersion = "5.5")]
        public ushort BillingAccountIdLength;

        [WireInfo(MinSchemaVersion = "5.5", SizeParam="BillingAccountIdLength")]
        public string BillingAccountId;

        [WireInfo(MinSchemaVersion="6.1")]
        public bool isFreeGamertagChangeEligible;

        [WireInfo(MinSchemaVersion="6.6")]
        public DateTime lastMigratedDate;   

        [WireInfo(MinSchemaVersion="6.6")]
        public DateTime migrationEligibilityDate;    

        [WireInfo(MinSchemaVersion="6.6")]
        public bool isMigrationEligible;    

        [WireInfo(MinSchemaVersion="6.8")]
        public bool isParentallyControlled;    
    }

}

using System;
using System.Net;
using System.IO;
using xonline.common.config;
using ServerTestFramework.Database;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeGetAccountInfo : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong  UserPuid;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong  MachinePuid;

        public XRLXeGetAccountInfo()
        {
            MachinePuid = MachineEditor.CreateNew().Id;
        }
        
        protected override string GetServiceName()
        {
            return "/xuacs/XeGetAccountInfo.ashx";
        }

        public bool Execute(out XRLXeGetAccountInfoResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeGetAccountInfoResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeGetAccountInfoResponse Response)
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
                    Response = new XRLXeGetAccountInfoResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeGetAccountInfoResponse : XRLPayload
    {
        public ushort FirstNameLength;
        [WireInfo(SizeParam="FirstNameLength")]
        public string FirstName;
        public ushort LastNameLength;
        [WireInfo(SizeParam="LastNameLength")]
        public string LastName;
        public DateTime Birthdate;
        public ushort EmailLength;
        [WireInfo(SizeParam="EmailLength")]
        public string Email;
        public AddressInfoData AddressInfo;
        public PhoneInfoData PhoneInfo;
        public ushort LanguageId;
        public byte CountryId;
        public byte MsftOptIn;
        public byte PartnerOptIn;

        [WireInfo(MinSchemaVersion = "3.2")]
        public byte IsLightweight;
    }

}

using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeUserGetAccountInfoRequest : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong  UserPuid;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong  MachinePuid;
        [XRLPayloadFld(IsTitleId=true)]
        public uint   TitleId;

        public XRLXeUserGetAccountInfoRequest()
        {
            MachinePuid = 0xfa00000012341234;
            TitleId     = XOn.XENON_DASH_TITLE_ID;
        }
        
        protected override string GetServiceName()
        {
            return "/xuacs/XeUserGetAccountInfo.ashx";
        }

        public bool Execute(out XRLXeUserGetAccountInfoResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeUserGetAccountInfoResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeUserGetAccountInfoResponse Response)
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
                    Response = new XRLXeUserGetAccountInfoResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeUserGetAccountInfoResponse : XRLPayload
    {
        public ushort FirstNameLength;
        
        [WireInfo(SizeParam="FirstNameLength")]
        public string FirstName;
        
        public ushort LastNameLength;
        
        [WireInfo(SizeParam="LastNameLength")]
        public string LastName;
        
        public AddressInfoData AddressInfo;
        
        public ushort EmailLength;
        
        [WireInfo(SizeParam="EmailLength")]
        public string Email;
        
        public ushort LanguageId;
        
        public byte   CountryId;
        
        public byte   Age;
    }
}

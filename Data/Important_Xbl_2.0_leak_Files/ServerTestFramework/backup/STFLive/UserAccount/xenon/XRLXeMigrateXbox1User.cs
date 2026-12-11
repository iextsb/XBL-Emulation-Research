using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeMigrateXbox1User : XRLPayload
    {
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedUserPassportPuid;
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedParentPassportPuid;
        public ulong OfflineXuid;
        public ushort UserPassportMemberNameLength;
        [WireInfo(SizeParam="UserPassportMemberNameLength")]
        public string UserPassportMemberName;
        public uint TitleId;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong MachinePuid;
        public ushort LanguageId;
        public ushort ReservedBytesLength = 0;
        [WireInfo(SizeParam="ReservedBytesLength")]
        public byte[] ReservedBytes;



        public XRLXeMigrateXbox1User()
        {
            this.MachinePuid = 0xfa00000012341234;
            this.TitleId = XOn.XENON_DASH_TITLE_ID;
            this.LanguageId = 1;
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeMigrateXbox1User.ashx";
        }

        public bool Execute(out XRLXeMigrateXbox1UserResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeMigrateXbox1UserResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeMigrateXbox1UserResponse Response)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            Response=null;
            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    Response = new XRLXeMigrateXbox1UserResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeMigrateXbox1UserResponse : XRLPayload
    {
        public ulong UserPuid;
        [WireInfo(ArraySize=(int)XOn.XONLINE_KEY_LENGTH)]
        public byte[] XenonKey;
        public ushort GamerTagLength;
        [WireInfo(SizeParam="GamerTagLength")]
        public string GamerTag;
        public ushort DomainLength;
        [WireInfo(SizeParam="DomainLength")]
        public string Domain;
        public ushort RealmLength;
        [WireInfo(SizeParam="RealmLength")]
        public string Realm;
        public int ParentalControlGroupId;
        public int CultureId;
    }
}

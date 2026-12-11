using System;
using System.Net;
using System.IO;
using xonline.common.config;



namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeSetAccountInfo : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong  UserPuid;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong  MachinePuid = 0xfa00000012341234;
        public ushort FirstNameLength = 0;
        [WireInfo(SizeParam="FirstNameLength")]
        public string FirstName;
        public ushort LastNameLength = 0;
        [WireInfo(SizeParam="LastNameLength")]
        public string LastName;
        public DateTime Birthdate;
        public ushort EmailLength;
        [WireInfo(SizeParam="EmailLength")]
        public string Email;
        public AddressInfoData AddressInfo;
        public PhoneInfoData PhoneInfo;
        public ushort LanguageId;
        public byte MsftOptIn;
        public byte PartnerOptIn;

        public XRLXeSetAccountInfo()
        {
            this.Slot.titleId = XOn.WEB_TITLE_ID;
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeSetAccountInfo.ashx";
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
        }

        public override bool Execute(LiveServer sServer)
        {
            return Execute(sServer.EPDefault);
        }

        public override bool Execute(IPEndPoint endPoint)
        {
            MemoryStream reqStream = new MemoryStream( 512 );
            WriteStream( reqStream );

            bool uRet = false;
            bool bRet=InternalExecute(endPoint,reqStream);

            if(bRet)
            {
                if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
                {
                    uRet = true;
                }
            }

            return uRet;
        }
    }
}
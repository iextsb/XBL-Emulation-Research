using System;
using System.Net;
using System.IO;
using xonline.common.config;
using ServerTestFramework.Database;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeSwitchUserPassport : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong  UserPuid;
        [XRLPayloadFld(IsMPuid=true)]
        public ulong  MachinePuid = MachineEditor.CreateNew().Id;
        public uint   TitleId;
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedOldUserPassportPuid;
        public ushort OldUserPassportMemberNameLength;
        [WireInfo(SizeParam="OldUserPassportMemberNameLength")]
        public string OldUserPassportMemberName;
        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedNewUserPassportPuid;
        public ushort NewUserPassportMemberNameLength;
        [WireInfo(SizeParam="NewUserPassportMemberNameLength")]
        public string NewUserPassportMemberName;
        public bool   TransferBalance = true;
        public ushort ReservedBytesLength = 0;
        [WireInfo(SizeParam="ReservedBytesLength")]
        public byte[] ReservedBytes;

        
        public XRLXeSwitchUserPassport()
        {
            this.TitleId = XOn.XENON_DASH_TITLE_ID;
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeSwitchUserPassport.ashx";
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

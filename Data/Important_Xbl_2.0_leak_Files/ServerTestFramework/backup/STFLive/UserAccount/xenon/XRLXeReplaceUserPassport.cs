using System;
using System.Net;
using System.IO;
using xonline.common.config;
using ServerTestFramework.Database;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeReplaceUserPassport : XRLPayload
    {
        [XRLPayloadFld(IsUPuid = true)]
        public ulong UserPuid;
        [XRLPayloadFld(IsMPuid = true)]
        public ulong MachinePuid;
        public uint TitleId;
        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] SignedNewUserPassportPuid;
        public ushort NewUserPassportMemberNameLength;
        [WireInfo(SizeParam = "NewUserPassportMemberNameLength")]
        public string NewUserPassportMemberName;
        public bool TransferBalance;

        public XRLXeReplaceUserPassport()
        {
            this.MachinePuid = MachineEditor.CreateNew().Id;
            this.TitleId = XOn.XENON_DASH_TITLE_ID;
            this.TransferBalance = true;
        }

        protected override string GetServiceName()
        {
            return "/xuacs/XeReplaceUserPassport.ashx";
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
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    uRet = true;
                }
            }

            return uRet;
        }
    }
}

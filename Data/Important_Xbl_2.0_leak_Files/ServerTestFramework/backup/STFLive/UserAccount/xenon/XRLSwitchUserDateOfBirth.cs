using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLSwitchUserDateOfBirth : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserPuid;

        public DateTime newDateOfBirth;

        [WireInfo(ArraySize=XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedNewOwnerPassportPuid;

        public bool   TransferBalance = true;

        
        public XRLSwitchUserDateOfBirth()
        {
        }

        protected override string GetServiceName()
        {
            return "/xuacs/SwitchUserDateOfBirth.ashx";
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

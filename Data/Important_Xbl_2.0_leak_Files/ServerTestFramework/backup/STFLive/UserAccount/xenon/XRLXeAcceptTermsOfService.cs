using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeAcceptTermsOfService : XRLPayload
    {
        [XRLPayloadFld(IsUPuid=true)]
        public ulong userPuid = 0;        
        [XRLPayloadFld(IsMPuid=true)]
        public ulong machinePuid = 0;        
        public uint titleId = 0;        
        public uint serviceType = 0;
        
        public XRLXeAcceptTermsOfService()
        {
            this.titleId = 0xFFFD0000; // Zune Title ID by default
        }

        protected override string GetServiceName()
        {
            return "/xuacs/AcceptTermsOfService.ashx";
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

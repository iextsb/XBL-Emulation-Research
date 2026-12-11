using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLMergeUserEntitlementsRequest : XRLPayload
    {
        [XRLPayloadFld(IsUPuid = true)]
        public ulong srcUserPuid;

        [XRLPayloadFld(IsUPuid = true)]
        public ulong destUserPuid;

        public PassportToken signedUserPassportPuidToDrop;
        public PassportToken signedUserPassportPuidToKeep;

        public bool transferPoints;

        public Guid trackingGuid;


        protected override string GetServiceName()
        {
            return "/xuacs/MergeUserEntitlements.ashx";
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs_int));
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

using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeFamilySubscriptionRemoveGoldUser : XRLPayload
    {
        [XRLPayloadFld(IsMPuid = true)]
        public ulong machinePuid;

        // The xuid of the dependent
        [XRLPayloadFld(IsUPuid = true)]
        public ulong userPuid;

        // The xuid of the owner
        [XRLPayloadFld(IsUPuid = true)]
        public ulong ownerPuid;

        public XRLXeFamilySubscriptionRemoveGoldUser()
        {
        }

        protected override string GetServiceName()
        {
            return "/xuacs/FamilySubscriptionRemoveGoldUser.ashx";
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
            int class_size = this.Size();
            MemoryStream memory_stream = new MemoryStream(class_size);
            WriteStream(memory_stream);

            Console.WriteLine("XRLXeFamilySubscriptionRemoveGoldUser Called...");

            byte[] httpHeader = GenerateHttpHeader(endPoint, memory_stream);
            System.Text.ASCIIEncoding AE = new System.Text.ASCIIEncoding();

            Console.WriteLine("HTTP Header: {0}", new string(AE.GetChars(httpHeader)));

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, memory_stream);

            Console.WriteLine("XRLXeFamilySubscriptionRemoveGoldUser Internal Execute Returned {0}", bRet);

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

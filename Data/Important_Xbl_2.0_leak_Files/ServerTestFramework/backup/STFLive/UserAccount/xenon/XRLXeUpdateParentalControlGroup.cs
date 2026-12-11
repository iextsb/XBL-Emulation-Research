using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeUpdateParentalControlGroupRequest : XRLPayload
    {
        // The target user to update
        [XRLPayloadFld(IsUPuid = true)]
        public ulong    UserPuid           =0;

        // The new parental control group to set on the target user.
        public int parentalControlGroupId;

        // 0 if there's no owner passport token, 1 if there is.
        [WireInfo(Max=1)]
        public ushort ownerPassportLength;

        // The passport token of the target's owner
        [WireInfo(SizeParam = "ownerPassportLength")]
        public PassportToken[] ownerPassport;

        protected override string GetServiceName()
        {
            return "/xuacs/UpdateParentalControlGroup.ashx";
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

            Console.WriteLine("XRLXeUpdateParentalControlGroupRequest Called...");

            byte[] httpHeader = GenerateHttpHeader(endPoint, memory_stream);
            System.Text.ASCIIEncoding AE = new System.Text.ASCIIEncoding();

            Console.WriteLine("HTTP Header: {0}", new string(AE.GetChars(httpHeader)));

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, memory_stream);

            Console.WriteLine("XRLXeUpdateParentalControlGroupRequest Internal Execute Returned {0}", bRet);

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

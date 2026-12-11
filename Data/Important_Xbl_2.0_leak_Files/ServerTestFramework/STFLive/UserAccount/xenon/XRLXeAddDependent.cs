using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeAddDependentRequest : XRLPayload
    {
        [XRLPayloadFld(IsMPuid = true)]
        public ulong machinePuid;

        // The xuid of the new dependent
        [XRLPayloadFld(IsUPuid = true)]
        public ulong userPuid;

        // The xuid of the new owner. This user must be signed in.
        [XRLPayloadFld(IsUPuid = true)]
        public ulong ownerPuid = 0;

        // The passport credentials of the old owner. If the dependent was an independent
        // account, this will be the passport of the dependent. If the dependent was owned
        // by another account and is being transferred, this is the old owner.
        [WireInfo(ArraySize = XOn.XONLINE_PASSPORT_SESSION_TOKEN_LEN)]
        public byte[] signedOldOwnerPassportPuid;

        public XRLXeAddDependentRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/xuacs/AddDependent.ashx";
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

            Console.WriteLine("XRLXeAddDependentRequest Called...");

            byte[] httpHeader = GenerateHttpHeader(endPoint, memory_stream);
            System.Text.ASCIIEncoding AE = new System.Text.ASCIIEncoding();

            Console.WriteLine("HTTP Header: {0}", new string(AE.GetChars(httpHeader)));

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, memory_stream);

            Console.WriteLine("XRLXeAddDependentRequest Internal Execute Returned {0}", bRet);

            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    uRet = true;
                }
            }
            return uRet;
        }



        public void SetSGSlotMachinePuid(ulong machinePuid)
        {
            ManualPopulateSlot();
            Slot.machinePuid = machinePuid;
        }
    }
}

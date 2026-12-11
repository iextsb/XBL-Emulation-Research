using System;
using System.Net;
using System.IO;
using xonline.common.config;


namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLXeFamilySubscriptionGoldUserCount : XRLPayload
    {
        // The xuid of the new dependent
        [XRLPayloadFld(IsUPuid = true)]
        public ulong userPuid;

        public XRLXeFamilySubscriptionGoldUserCount()
        {
        }

        protected override string GetServiceName()
        {
            return "/xuacs/FamilySubscriptionGoldUserCount.ashx";
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
        }

        public bool Execute(out XRLXeFamilySubscriptionGoldUserCountResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLXeFamilySubscriptionGoldUserCountResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeFamilySubscriptionGoldUserCountResponse Response)
        {
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            Response = null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    Response = new XRLXeFamilySubscriptionGoldUserCountResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLXeFamilySubscriptionGoldUserCountResponse : XRLPayload
    {
        public ushort total;
        public ushort available;
    }
}

using System;
using System.Net;
using System.IO;
using xonline.common.config;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.UserAccount;


namespace ServerTestFramework.LiveService.TestFD
{
    public class XRLGrantAchievementsRequest : XRLPayload
    {
        [WireInfo(Min = 0)]
        public ulong xuid;

        [WireInfo(Min = 0)]
        public ushort platformType;

        [WireInfo(Min = 0)]
        public uint numberOfUniqueTitles;

        [WireInfo(Min = 0)]
        public uint percentageOfAchievementsToGrant;

        //
        // Helpers for client & widget code
        //

        public XRLGrantAchievementsRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/testfd/GrantAchievements.ashx";
        }

        public bool Execute(out XRLGrantAchievementsResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.testfd), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLGrantAchievementsResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLGrantAchievementsResponse Response)
        {
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            // to support schema version
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

            bool uRet = false;
            bool bRet = InternalExecute(endPoint, reqStream);

            Response = null;
            if (bRet)
            {
                if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                {
                    Response = new XRLGrantAchievementsResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLGrantAchievementsResponse : XRLPayload
    {
        [WireInfo(Min = 0)]
        public uint returnValue;
    }
}
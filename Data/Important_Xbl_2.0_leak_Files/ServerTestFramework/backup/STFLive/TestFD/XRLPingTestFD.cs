using System;
using System.Net;
using System.IO;
using xonline.common.config;

namespace ServerTestFramework.LiveService.TestFD
{
    public class XRLPingTestFD : XRLPayload
    {
        public int accessRequested;

        public XRLPingTestFD()
        {
        }

        protected override string GetServiceName()
        {
            return "/testfd/PingTestFD.ashx";
        }

        public bool Execute(out XRLPingTestFDResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.testfd), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLPingTestFDResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLPingTestFDResponse Response)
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
                    Response = new XRLPingTestFDResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLPingTestFDResponse : XRLPayload
    {
        public bool accessGranted;

        public int testFDMajorVersion = 0;

        public int testFDMinorVersion = 0;
    }
}

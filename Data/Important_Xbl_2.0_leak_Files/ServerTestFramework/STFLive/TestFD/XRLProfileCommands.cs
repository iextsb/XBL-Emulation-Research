using System;
using System.Net;
using System.IO;
using xonline.common.config;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.UserAccount;




namespace ServerTestFramework.LiveService.TestFD
{
    public class XRLMarkCheaterRequest : XRLPayload
    {
        [WireInfo(Min = 0)]
        public ulong xuid;

        public XRLMarkCheaterRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/testfd/MarkCheater.ashx";
        }

        public bool Execute(out XRLMarkCheaterResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.testfd), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLMarkCheaterResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLMarkCheaterResponse Response)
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
                    Response = new XRLMarkCheaterResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLMarkCheaterResponse : XRLPayload
    {
        [WireInfo(Min = 0)]
        public uint returnValue;
    }

    public class XRLSetWatermarkRequest : XRLPayload
    {
        [WireInfo(Min = 0)]
        public ulong xuid;

        public uint flags;

        public XRLSetWatermarkRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/testfd/SetWatermark.ashx";
        }

        public bool Execute(out XRLSetWatermarkResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.testfd), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLSetWatermarkResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLSetWatermarkResponse Response)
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
                    Response = new XRLSetWatermarkResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLSetWatermarkResponse : XRLPayload
    {
        [WireInfo(Min = 0)]
        public uint returnValue;
    }


    public class XRLSetTenureRequest : XRLPayload
    {
        [WireInfo(Min = 0)]
        public ulong xuid;

        public ushort years;

        public ushort months;

        public XRLSetTenureRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/testfd/SetTenure.ashx";
        }

        public bool Execute(out XRLSetTenureResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.testfd), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLSetTenureResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLSetTenureResponse Response)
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
                    Response = new XRLSetTenureResponse();
                    Response.SchemaVersion = this.SchemaVersion;
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    Response.ReadStream(respBuff);

                    uRet = true;
                }
            }

            return uRet;
        }
    }

    public class XRLSetTenureResponse : XRLPayload
    {
        [WireInfo(Min = 0)]
        public uint returnValue;
    }

}

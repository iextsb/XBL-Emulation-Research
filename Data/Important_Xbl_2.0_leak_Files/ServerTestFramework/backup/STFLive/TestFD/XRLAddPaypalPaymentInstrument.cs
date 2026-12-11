using System;
using System.Net;
using System.IO;
using xonline.common.config;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.UserAccount;

namespace ServerTestFramework.LiveService.TestFD
{
    public class XRLAddPaypalPaymentInstrumentRequest : XRLPayload
    {
        public ulong userPuid;

        //
        // Helpers for client & widget code
        //

        public XRLAddPaypalPaymentInstrumentRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/testfd/AddPaypalPaymentInstrument.ashx";
        }

        public bool Execute(out XRLAddPaypalPaymentInstrumentResponse Response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.testfd), out Response);
        }

        public bool Execute(LiveServer sServer, out XRLAddPaypalPaymentInstrumentResponse Response)
        {
            return Execute(sServer.EPDefault, out Response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLAddPaypalPaymentInstrumentResponse Response)
        {
            bool uRet = false;
            using (MemoryStream reqStream = new MemoryStream(512))
            {
                WriteStream(reqStream);

                // to support schema version
                if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                {
                    this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";
                }

                bool bRet = InternalExecute(endPoint, reqStream);
                Response = null;
                if (bRet)
                {
                    if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
                    {
                        Response = new XRLAddPaypalPaymentInstrumentResponse();
                        Response.SchemaVersion = this.SchemaVersion;
                        MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                        Response.ReadStream(respBuff);
                        uRet = true;
                    }
                }
            }
            return uRet;
        }
    }

    public class XRLAddPaypalPaymentInstrumentResponse : XRLPayload
    {
        public uint returnValue;

        public uint paymentInstrumentIdLength;

        [WireInfo(SizeParam = "paymentInstrumentIdLength")]
        public string paymentInstrumentId;
    }
}
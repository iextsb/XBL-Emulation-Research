using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeAcquireVideoContentURLRequest : XRLPayload
    {
        [XRLPayloadFld(IsUPuid = true)]
        public ulong userPuid;
        public byte countryID;
        public ushort languageID;
        public byte tier;
        [XRLPayloadFld(IsMPuid = true)]
        public ulong machinePuid;
        public XRLWMID wmid;

        public XRLXeAcquireVideoContentURLRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeAcquireVideoContentURL.ashx";
        }

        public bool Execute(out XRLXeAcquireVideoContentURLResponse response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering),out response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeAcquireVideoContentURLResponse response)
        {
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            response = null;

            if(InternalExecute(endPoint,reqStream))
            {
                if(xAct.httpStatus == HttpStatusCode.OK && xAct.XErr == 0)
                {
                    response = new XRLXeAcquireVideoContentURLResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    response.ReadStream(respBuff);
                    return true;
                }
            }
            return false;
        }

    }

    public class XRLXeAcquireVideoContentURLResponse : XRLPayload
    {
        public ushort contentURLLength;
        [WireInfo(SizeParam="contentURLLength")]
        public string contentURL;
    }
}

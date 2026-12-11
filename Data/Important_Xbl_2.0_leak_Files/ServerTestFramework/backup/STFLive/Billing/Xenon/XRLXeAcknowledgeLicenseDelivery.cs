using System;
using System.IO;
using System.Net;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
    public class XRLXeAcknowledgeLicenseDeliveryRequest : XRLPayload
    {
        [XRLPayloadFld(IsUPuid = true)]
        public ulong userPuid;
        [XRLPayloadFld(IsMPuid = true)]
        public ulong machinePuid;
        public XRLWMID wmid;

        public XRLXeAcknowledgeLicenseDeliveryRequest()
        {
        }

        protected override string GetServiceName()
        {
            return "/xbos/XeAcknowledgeLicenseDelivery.ashx";
        }

        public bool Execute(out XRLXeAcknowledgeLicenseDeliveryResponse response)
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering),out response);
        }

        public bool Execute(IPEndPoint endPoint, out XRLXeAcknowledgeLicenseDeliveryResponse response)
        {
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            response = null;

            if(InternalExecute(endPoint,reqStream))
            {
                if(xAct.httpStatus == HttpStatusCode.OK && xAct.XErr == 0)
                {
                    response = new XRLXeAcknowledgeLicenseDeliveryResponse();
                    MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
                    response.ReadStream(respBuff);
                    return true;
                }
            }
            return false;
        }
    }

    public class XRLXeAcknowledgeLicenseDeliveryResponse : XRLPayload
    {
    }
}

using System;
using System.IO;
using System.Net;
using ServerTestFramework.LiveService;
using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Signature
{
    public class XRLXmstvCreateCertificate : XRLPayload<XmstvCreateCertificateRequest, XmstvCreateCertificateResponse>
    {
        public static readonly Int32 RSAPUB_2048_SIZE = 272;
        public static readonly Int32 SHA_DIGEST_SIZE = 20;

        public XRLXmstvCreateCertificate()
        {
            this.ServiceId = XOService.Signature_Server;
        }

        protected override void SetServices()
        {
            Slot.ClearServices();
            Slot.AddService(ServiceId);
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xsig));
        }
    }
}

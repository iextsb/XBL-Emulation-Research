using System;
using System.Collections.Generic;
using System.Text;
using xonline.common.service;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Signature
{
    public class XRLGetAAInfo : XRLPayload<GetAAInfoRequest, GetAAInfoResponse>
    {
        public bool Execute(ulong passportPuid, ulong liveXuid)
        {
            Request.PassportPuid = passportPuid;
            Request.LiveXuid = liveXuid;

            return Execute();
        }

        public override bool Execute()
        {
            Request.SchemaVersion = WireData.MakeSchemaVersion(1, 1);
            Request.IpAddressInternet = null;

            return base.Execute(Global.XEnv.GetVirtualInterface(Interface.xsig_int));
        }

        protected override void SetServices()
        {
            Slot.ClearServices();
            Slot.AddService(XOService.Signature_Server);
        }
    }
}

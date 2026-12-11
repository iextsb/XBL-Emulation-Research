using xonline.common.service;
using xonline.common.config;

using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;

using xonline.common.protocol;

namespace ServerTestFramework.LiveService.Signature
{
    public class XRLUpdateLicenseTransferState: XRLPayload<UpdateLicenseTransferStateRequest>
    {
        public Puid MachinePuid { get; set; }

        public XRLUpdateLicenseTransferState()
        {
            MachinePuid = 0;
            UseHttpAuth = true;
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(UseHttpAuth ? Interface.xsig_int : Interface.xsig));
        }

        public override void PopulateSlot(ref CSGInfo slot)
        {
            base.PopulateSlot(ref slot);

            slot.machinePuid = MachinePuid;
            slot.userPuid0 = Request.userPuid;
        }

        protected override void SetServices()
        {
            Slot.ClearServices();
            Slot.AddService(XOService.Signature_Server);
        }
    }

    public class XRLGetLicenseTransferState: XRLPayload<GetLicenseTransferStateRequest, GetLicenseTransferStateResponse>
    {
        public Puid MachinePuid { get; set; }

        public XRLGetLicenseTransferState()
        {
            MachinePuid = 0;
            UseHttpAuth = true;
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(UseHttpAuth ? Interface.xsig_int : Interface.xsig));
        }

        public override void PopulateSlot(ref CSGInfo slot)
        {
            base.PopulateSlot(ref slot);

            slot.machinePuid = MachinePuid;
            slot.userPuid0 = Request.userPuid;
        }

        protected override void SetServices()
        {
            Slot.ClearServices();
            Slot.AddService(XOService.Signature_Server);
        }
    }
}

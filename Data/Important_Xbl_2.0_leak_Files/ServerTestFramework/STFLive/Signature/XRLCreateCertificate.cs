using xonline.common.service;
using xonline.common.config;

using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;

using xonline.common.protocol;

namespace ServerTestFramework.LiveService.Signature
{
    public class XRLCreateCertificate: XRLPayload<CreateCertificateRequest, CreateCertificateResponse>
    {
        private static ulong cachedMachine=0;

        /// <summary>
        /// Perform the create request, creating a machine if required
        /// </summary>
        /// <returns>True if the request is successful, False otherwise.</returns>
        public override bool Execute()
        {
            if (cachedMachine==0)
            {
                XmacsClient xmacs=new XmacsClient(new AuthContext(AuthContext.ClientTypes.Xenon));
                xmacs.SignInXmacs();
                cachedMachine=xmacs.GetMachinePuid();
            }

            return Execute(cachedMachine);
        }

        /// <summary>
        /// Perform the acquire request using the provided machine puid.
        /// </summary>
        /// <param name="machinePuid">The machine to perform the request as</param>
        /// <returns>True if the request is successful, False otherwise.</returns>
        public bool Execute(ulong machinePuid)
        {
            cachedMachine = machinePuid;

            return Execute(Global.XEnv.GetVirtualInterface(Interface.xsig));
        }

        /// <summary>
        /// Populate the SGInfo slot with the appropriate information from the request
        /// </summary>
        /// <param name="slot">The slot to populate</param>
        /// <remarks>
        /// The machine puid that is created or passed in is cached and is 
        /// not set into the SG object unless this method is called so if 
        /// ManualSlotSetup is true, then the values in the slot will not
        /// be overridden.
        /// </remarks>
        public override void PopulateSlot(ref CSGInfo slot)
        {
            slot.userPuid0 = Request.userPuid;
            slot.machinePuid = cachedMachine;

            slot.SetClientType(CSGInfo.ClientInfo.ToClientType(slot.machinePuid));

            base.PopulateSlot(ref slot);
        }

        /// <summary>
        /// Sets the appropriate services on the request.  For this request we only 
        /// need the Signature service.
        /// </summary>
        protected override void SetServices()
        {
            Slot.ClearServices();
            Slot.AddService(XOService.Signature_Server);
        }
    }
}

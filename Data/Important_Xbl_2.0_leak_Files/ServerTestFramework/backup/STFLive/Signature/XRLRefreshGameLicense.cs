using System;
using xonline.common.service;
using xonline.common.config;
using System.Net;
using System.IO;
using System.Collections;
using System.Security.Cryptography;
using System.Globalization;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;

using xonline.common.protocol;

namespace ServerTestFramework.LiveService.Signature
{
    /// <summary>
    /// A XRLPayload class to perfrom a RefreshGameLicense request and read the response
    /// </summary>
    public class XRLRefreshGameLicense : XRLPayload<RefreshGameLicenseRequest, RefreshGameLicenseResponse>
    {
        /// <summary>
        /// Perform the refresh request.
        /// </summary>
        /// <returns>True if the request is successful, False otherwise.</returns>
        public override bool Execute()
        {
            return base.Execute(Global.XEnv.GetVirtualInterface(Interface.xsig));
        }

        /// <summary>
        /// Populate the SGInfo slot with the appropriate information from the request
        /// </summary>
        /// <param name="slot">The slot to populate</param>
        public override void PopulateSlot(ref CSGInfo slot)
        {
            slot.machinePuid = Request.machineId;
            slot.userPuid0 = Request.userId;

            slot.SetClientType(CSGInfo.ClientInfo.ToClientType(Request.machineId));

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

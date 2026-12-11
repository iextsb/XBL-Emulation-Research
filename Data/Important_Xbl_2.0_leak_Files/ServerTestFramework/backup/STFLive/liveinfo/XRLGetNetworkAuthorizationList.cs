using System;
using System.Collections;
using ServerTestFramework;

using xonline.common.protocol;
using xonline.common.config;

namespace ServerTestFramework.LiveService.LiveInfo
{
    /// <summary>
    /// Wraps the GetNetworkAuthorizationList which provides a set of endpoints that 
    /// a title is able to connect to and some additional metadata about them.
    /// </summary>
    public class XRLGetNetworkAuthorizationList : XRLPayload<GetNetworkAuthorizationListRequest, GetNetworkAuthorizationListResponse>
    {
        /// <summary>
        /// Represents the title that the request is being made from
        /// </summary>
        public UInt32 TitleId { get; set; }

        /// <summary>
        /// Create an empty GetNetworkAuthorizationList request
        /// </summary>
        public XRLGetNetworkAuthorizationList() { }

        /// <summary>
        /// Create a GetNetworkAuthorizationList request for the given title id
        /// </summary>
        /// <param name="titleId">The title to request an authorization list for</param>
        public XRLGetNetworkAuthorizationList(UInt32 titleId)
        {
            this.TitleId = titleId;
        }

        /// <summary>
        /// Execute a GetNetworkAuthorizationList request against the default LiveInfo interface
        /// </summary>
        /// <returns></returns>
        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(Interface.liveinfo));
        }

        public override void PopulateSlot(ref ServerTestFramework.LiveService.FakeSG.CSGInfo slot)
        {
            base.PopulateSlot(ref slot);

            slot.titleId = this.TitleId;
        }

        protected override void SetServices()
        {
            Slot.ClearServices();
            Slot.AddService(XOService.Liveinfo);
        }
    }
}
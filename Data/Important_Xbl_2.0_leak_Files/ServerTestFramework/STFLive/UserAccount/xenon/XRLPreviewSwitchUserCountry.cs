using xonline.common.config;
using xonline.common.protocol.useraccount;
using xonline.common.service;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLPreviewSwitchUserCountry : XRLPayload<PreviewSwitchUserCountryRequest, PreviewSwitchUserCountryResponse>
    {
        public XRLPreviewSwitchUserCountry()
        {
        }

        public override bool Execute()
        {
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs_int));
        }
    }
}

using xonline.common.service;
using xonline.common.config;

using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.Database;

using xonline.common.protocol;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class XRLGetSubscriptionInfo: XRLPayload<GetSubscriptionInfoRequest, GetSubscriptionInfoResponse>
    {
        public bool AutoSGInfo=true;
        private static ulong cachedMachine=0;

        //Do the request using it, creating a new machine puid to use if not already done.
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

        //Do the request from an existing machine account
        public bool Execute(ulong machinePuid)
        {
            if (AutoSGInfo)
            {
                ManualSlotSetup=true;
                SetDefaultValidSGInfo(machinePuid, Request.userPuid, ref Slot);
            }

            return Execute(Global.XEnv.GetVirtualInterface(Interface.xuacs));
        }

        //Sets fields in SGInfo needed to make a valid request
        public static void SetDefaultValidSGInfo(ulong machinePuid, ulong userPuid, ref CSGInfo sgInfo)
        {
            sgInfo.machinePuid=machinePuid;
            sgInfo.userPuid3=userPuid;
            sgInfo.ClearServices();
            sgInfo.AddService(XOService.User_Account);

            if (machinePuid>=0xfa00000000000000 && machinePuid<=0xfaffffffffffffff)
            {
                sgInfo.SetClientType(CSGInfo.ClientType.Xenon);
            }
            else if (machinePuid>=0xfb00000000000000 && machinePuid<=0xfbffffffffffffff)
            {
                sgInfo.SetClientType(CSGInfo.ClientType.PC);
            }
        }
    }
}

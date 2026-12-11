using System;

using xonline.common.config;
using xonline.common.protocol;

namespace ServerTestFramework.LiveService.TestFD
{
    public class XRLReflect : XRLPayload<TestFdReflectorRequest, TestFdReflectorResponse>
    {
        protected override void SetServices ()
        {
            base.SetServices();
            Slot.AddService(XOService.TestFD);
        }

        public bool Execute (TestFdReflectorRequest.Caller callerValue, TestFdReflectorRequest.Action actionValue, int param)
        {
            Request.CallerValue = callerValue;
            Request.ActionValue = actionValue;
            Request.Param = param;

            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.testfd));
        }
    }
}

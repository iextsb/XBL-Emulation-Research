using ServerTestFramework;

namespace ServerTestFramework.LiveService.TestFdXsts
{
    public abstract class MixedClientBase: TestFdXstsClientBase
    {
        public abstract void PlatformsPC();
        public abstract void PlatformsPC_WebConfigXbox360();
        public abstract void TitlesFFFE07D2();
        public abstract void TitlesFFFE07D2_WebConfigFFFE07D1();
        public abstract void Privileges253();
        public abstract void Privileges254();
        public abstract void Privileges254_WebConfig255();
        public abstract void RequiresClaimLion();
        public abstract void RequiresClaimLion_WebConfigTiger();

        public static MixedClientBase CreateClient(ProtocolToUse protocol, bool useAuthSg)
        {
            MixedClientBase client;

            if (protocol==ProtocolToUse.Soap)
            {
                client=new ServerTestFramework.LiveService.TestFdXsts.Soap.MixedClient();
            }
            else if (protocol==ProtocolToUse.Wcf)
            {
                client=new ServerTestFramework.LiveService.TestFdXsts.Wcf.MixedClient();
            }
            else
            {
                throw new System.Exception("Unhandled protocol: "+protocol);
            }

            if (useAuthSg) //override default endpoint which directly hits testfd
            {
                client.EndPoint=Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.authsg);
            }

            return client;
        }
    };
};

using ServerTestFramework;

namespace ServerTestFramework.LiveService.TestFdXsts
{
    public abstract class WebConfigClientBase: TestFdXstsClientBase
    {
        public abstract void Platforms_Xbox360();
        public abstract void Titles_FFFE07D1();
        public abstract void Privileges_254();
        public abstract void RequiresClaim_Tiger();
        public abstract void EqualsAgeGroup_OldEnough();
        public abstract void GreaterThanInteger_13();
        public abstract void LessThanInteger_13();
        public abstract void SimpleAnd();
        public abstract void SimpleOr();
        public abstract void SimpleNot();
        public abstract void ComplexAndOrNot();

        public static WebConfigClientBase CreateClient(ProtocolToUse protocol, bool useAuthSg)
        {
            WebConfigClientBase client;

            if (protocol==ProtocolToUse.Soap)
            {
                client=new ServerTestFramework.LiveService.TestFdXsts.Soap.WebConfigClient();
            }
            else if (protocol==ProtocolToUse.Wcf)
            {
                client=new ServerTestFramework.LiveService.TestFdXsts.Wcf.WebConfigClient();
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

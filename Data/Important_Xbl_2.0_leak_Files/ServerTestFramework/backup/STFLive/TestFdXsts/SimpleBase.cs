using ServerTestFramework;

namespace ServerTestFramework.LiveService.TestFdXsts
{
    public abstract class SimpleClientBase: TestFdXstsClientBase
    {
        abstract public string Echo(string s);
        abstract public string GetTokenClaimsString();

        public static SimpleClientBase CreateClient(ProtocolToUse protocol, bool useAuthSg)
        {
            SimpleClientBase client;

            if (protocol==ProtocolToUse.Soap)
            {
                client=new ServerTestFramework.LiveService.TestFdXsts.Soap.SimpleClient();
            }
            else if (protocol==ProtocolToUse.Wcf)
            {
                client=new ServerTestFramework.LiveService.TestFdXsts.Wcf.SimpleClient();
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
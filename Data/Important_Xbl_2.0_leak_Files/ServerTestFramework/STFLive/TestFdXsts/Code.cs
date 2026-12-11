using ServerTestFramework;

namespace ServerTestFramework.LiveService.TestFdXsts
{
    public abstract class CodeClientBase: TestFdXstsClientBase
    {
        public abstract string CallVerifyOperator(string method, string claimType, string value, string overrideIssuer);
        public abstract string CallFindClaim(string claimType, string overrideIssuer);

        public static CodeClientBase CreateClient(ProtocolToUse protocol, bool useAuthSg)
        {
            CodeClientBase client;

            if (protocol==ProtocolToUse.Soap)
            {
                client=new ServerTestFramework.LiveService.TestFdXsts.Soap.CodeClient();
            }
            else if (protocol==ProtocolToUse.Wcf)
            {
                client=new ServerTestFramework.LiveService.TestFdXsts.Wcf.CodeClient();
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

using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.TestFdXsts.Soap
{
    public class MixedClient: MixedClientBase
    {
        public MixedClient()
        {
            EndPoint=Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.testfdxstssoap_int);
        }

        //
        // Mixed tests
        //
        public override void PlatformsPC()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("Mixed", "PlatformsPC", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void PlatformsPC_WebConfigXbox360()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("Mixed", "PlatformsPC_WebConfigXbox360", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate() { SoapHttpClient.SendReceive(request, EndPoint); });
        }

        public override void TitlesFFFE07D2()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("Mixed", "TitlesFFFE07D2", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void TitlesFFFE07D2_WebConfigFFFE07D1()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("Mixed", "TitlesFFFE07D2_WebConfigFFFE07D1", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate() { SoapHttpClient.SendReceive(request, EndPoint); });
        }

        public override void Privileges253()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("Mixed", "Privileges253", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void Privileges254()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("Mixed", "Privileges254", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate() { SoapHttpClient.SendReceive(request, EndPoint); });
        }

        public override void Privileges254_WebConfig255()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("Mixed", "Privileges254_WebConfig255", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate() { SoapHttpClient.SendReceive(request, EndPoint); });
        }

        public override void RequiresClaimLion()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("Mixed", "RequiresClaimLion", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void RequiresClaimLion_WebConfigTiger()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("Mixed", "RequiresClaimLion_WebConfigTiger", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate() { SoapHttpClient.SendReceive(request, EndPoint); });
        }
    };
};

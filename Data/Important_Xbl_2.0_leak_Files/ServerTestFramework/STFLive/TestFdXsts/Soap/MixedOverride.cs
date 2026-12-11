using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.TestFdXsts.Soap
{
    public class MixedOverrideClient: MixedOverrideClientBase
    {
        public MixedOverrideClient()
        {
            EndPoint=Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.testfdxstssoap_int);
        }

        //
        // Mixed tests
        //
        public override void PlatformsPC()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("MixedOverride", "PlatformsPC", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void PlatformsPC_WebConfigXbox360()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("MixedOverride", "PlatformsPC_WebConfigXbox360", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate() { SoapHttpClient.SendReceive(request, EndPoint); });
        }

        public override void TitlesFFFE07D2()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("MixedOverride", "TitlesFFFE07D2", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void TitlesFFFE07D2_WebConfigFFFE07D1()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("MixedOverride", "TitlesFFFE07D2_WebConfigFFFE07D1", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate() { SoapHttpClient.SendReceive(request, EndPoint); });
        }

        public override void Privileges252()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("MixedOverride", "Privileges252", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void Privileges254()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("MixedOverride", "Privileges254", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate() { SoapHttpClient.SendReceive(request, EndPoint); });
        }

        public override void Privileges254_WebConfig255()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("MixedOverride", "Privileges254_WebConfig255", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate() { SoapHttpClient.SendReceive(request, EndPoint); });
        }

        public override void RequiresClaimLion()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("MixedOverride", "RequiresClaimLion", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void RequiresClaimLion_WebConfigTiger()
        {
            HttpClient.Request request = SoapHttpClient.BuildRequest("MixedOverride", "RequiresClaimLion_WebConfigTiger", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate() { SoapHttpClient.SendReceive(request, EndPoint); });
        }
    };
};

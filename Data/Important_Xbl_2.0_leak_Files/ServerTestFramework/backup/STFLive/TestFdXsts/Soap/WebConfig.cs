using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.TestFdXsts.Soap
{
    public class WebConfigClient: WebConfigClientBase
    {
        public WebConfigClient()
        {
            EndPoint=Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.testfdxstssoap_int);
        }

        public override void Platforms_Xbox360()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("WebConfig", "Platforms_Xbox360", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void Titles_FFFE07D1()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("WebConfig", "Titles_FFFE07D1", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void Privileges_254()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("WebConfig", "Privileges_254", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void RequiresClaim_Tiger()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("WebConfig", "RequiresClaim_Tiger", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void EqualsAgeGroup_OldEnough()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("WebConfig", "EqualsAgeGroup_OldEnough", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void GreaterThanInteger_13()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("WebConfig", "GreaterThanInteger_13", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void LessThanInteger_13()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("WebConfig", "LessThanInteger_13", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void SimpleAnd()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("WebConfig", "SimpleAnd", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void SimpleOr()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("WebConfig", "SimpleOr", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void SimpleNot()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("WebConfig", "SimpleNot", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }

        public override void ComplexAndOrNot()
        {
            HttpClient.Request request=SoapHttpClient.BuildRequest("WebConfig", "ComplexAndOrNot", null, AdditionalHeaders.ToArray(), EndPoint);
            ExecuteAndHandleHttpResponse(delegate(){SoapHttpClient.SendReceive(request, EndPoint);});
        }
    };
};

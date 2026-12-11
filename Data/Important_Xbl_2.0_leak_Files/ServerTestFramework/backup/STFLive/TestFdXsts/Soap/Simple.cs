using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.TestFdXsts.Soap
{
    public class SimpleClient: SimpleClientBase
    {
        public SimpleClient()
        {
            EndPoint=Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.testfdxstssoap_int);
        }

        public HttpClient.Request GenerateEchoRequest(string s)
        {
            SoapParameters soapParams=new SoapParameters();
            soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("s", s));

            return SoapHttpClient.BuildRequest("Simple", "Echo", soapParams, AdditionalHeaders.ToArray(), EndPoint);
        }

        public override string Echo(string s)
        {
            HttpClient.Request request=GenerateEchoRequest(s);
            HttpClient.Response response=null;
            ExecuteAndHandleHttpResponse(delegate()
            {
                response=SoapHttpClient.SendReceive(request, EndPoint);
            });
            return SoapHttpClient.ParseResponse(response, "Echo");
        }

        public override string GetTokenClaimsString()
        {
            SoapParameters soapParams=new SoapParameters();

            HttpClient.Request request=SoapHttpClient.BuildRequest("Simple", "GetTokenClaimsString", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            HttpClient.Response response=null;
            ExecuteAndHandleHttpResponse(delegate()
            {
                response=SoapHttpClient.SendReceive(request, EndPoint);
            });
            return SoapHttpClient.ParseResponse(response, "GetTokenClaimsString");
        }
    };
};
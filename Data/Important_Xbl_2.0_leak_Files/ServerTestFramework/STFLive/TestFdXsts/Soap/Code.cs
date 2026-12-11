using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.TestFdXsts.Soap
{
    public class CodeClient: CodeClientBase
    {
        public CodeClient()
        {
            EndPoint=Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.testfdxstssoap_int);
        }

        public override string CallVerifyOperator(string method, string claimType, string value, string overrideIssuer)
        {
            SoapParameters soapParams=new SoapParameters();
            soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("method", method));
            if (claimType!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("claimType", claimType));
            }
            if (value!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("value", value));
            }
            if (overrideIssuer!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("overrideIssuer", overrideIssuer));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Code", "CallVerifyOperator", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            HttpClient.Response response=null;
            ExecuteAndHandleHttpResponse(delegate()
            {
                response=SoapHttpClient.SendReceive(request, EndPoint);
            });
            return SoapHttpClient.ParseResponse(response, "CallVerifyOperator");
        }

        public override string CallFindClaim(string claimType, string overrideIssuer)
        {
            SoapParameters soapParams=new SoapParameters();
            if (claimType!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("claimType", claimType));
            }
            if (overrideIssuer!=null)
            {
                soapParams.Add(new System.Collections.Generic.KeyValuePair<string, string>("overrideIssuer", overrideIssuer));
            }

            HttpClient.Request request=SoapHttpClient.BuildRequest("Code", "CallFindClaim", soapParams, AdditionalHeaders.ToArray(), EndPoint);
            HttpClient.Response response=null;
            ExecuteAndHandleHttpResponse(delegate()
            {
                response=SoapHttpClient.SendReceive(request, EndPoint);
            });
            return SoapHttpClient.ParseResponse(response, "CallFindClaim");
        }
    };
};

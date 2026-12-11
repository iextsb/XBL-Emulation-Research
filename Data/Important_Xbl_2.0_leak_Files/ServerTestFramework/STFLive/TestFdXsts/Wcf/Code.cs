using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.TestFdXsts.Wcf
{
    internal class CodeWsdlWrapper: ServerTestFramework.LiveService.TestFdXstsWcf.Wsdl.Code.Code
    {
        System.Collections.Generic.List<string> AdditionalHeaders;

        public CodeWsdlWrapper(System.Collections.Generic.List<string> headers, System.Net.IPEndPoint endpoint)
        {
            AdditionalHeaders=headers;
            Url="http://"+endpoint+"/testfdxstswcf/Code.svc";
        }

        protected override System.Net.WebRequest GetWebRequest(System.Uri uri)
        {
            System.Net.WebRequest req=base.GetWebRequest(uri);

            if (AdditionalHeaders!=null)
            {
                foreach (string s in AdditionalHeaders)
                {
                    int indexOfSplitter=s.IndexOf(":");
                    string left=s.Substring(0, indexOfSplitter);
                    string right=s.Substring(indexOfSplitter+1);
                    req.Headers.Add(left, right);
                }
            }

            return req;
        }

        protected override System.Net.WebResponse GetWebResponse(System.Net.WebRequest request)
        {
            System.Net.WebResponse response=base.GetWebResponse(request);
            if (response is System.Net.HttpWebResponse)
            {
                WcfCommon.VerifyResponse((System.Net.HttpWebResponse)response);
            }
            return response;
        }
    };

    public class CodeClient: CodeClientBase
    {
        public CodeClient()
        {
            EndPoint=Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.testfdxstswcf_int);
        }

        public override string CallVerifyOperator(string method, string claimType, string value, string overrideIssuer)
        {
            using (CodeWsdlWrapper client=new CodeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                string ret=null;
                ExecuteAndHandleHttpResponse(delegate()
                {
                    ret=client.CallVerifyOperator(method, claimType, value, overrideIssuer);
                });
                return ret;
            }
        }

        public override string CallFindClaim(string claimType, string overrideIssuer)
        {
            using (CodeWsdlWrapper client=new CodeWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                string ret=null;
                ExecuteAndHandleHttpResponse(delegate()
                {
                    ret=client.CallFindClaim(claimType, overrideIssuer);
                });
                return ret;
            }
        }
    };
};

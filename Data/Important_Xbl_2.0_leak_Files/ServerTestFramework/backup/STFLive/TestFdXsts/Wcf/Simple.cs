using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.TestFdXsts.Wcf
{
    internal class SimpleWsdlWrapper: ServerTestFramework.LiveService.TestFdXstsWcf.Wsdl.Simple.Simple
    {
        System.Collections.Generic.List<string> AdditionalHeaders;

        public SimpleWsdlWrapper(System.Collections.Generic.List<string> headers, System.Net.IPEndPoint endpoint)
        {
            AdditionalHeaders=headers;
            Url="http://"+endpoint+"/testfdxstswcf/Simple.svc";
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

    public class SimpleClient: SimpleClientBase
    {
        public SimpleClient()
        {
            EndPoint=Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.testfdxstswcf_int);
        }

        public override string Echo(string s)
        {
            using (SimpleWsdlWrapper client=new SimpleWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                string ret=null;
                ExecuteAndHandleHttpResponse(delegate()
                {
                    ret=client.Echo(s);
                });
                return ret;
            }
        }

        public override string GetTokenClaimsString()
        {
            using (SimpleWsdlWrapper client=new SimpleWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                string ret=null;
                ExecuteAndHandleHttpResponse(delegate()
                {
                    ret=client.GetTokenClaimsString();
                });
                return ret;
            }
        }
    };
};

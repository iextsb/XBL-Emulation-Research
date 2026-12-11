using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.TestFdXsts.Wcf
{
    internal class WebConfigWsdlWrapper: ServerTestFramework.LiveService.TestFdXstsWcf.Wsdl.WebConfig.WebConfig
    {
        System.Collections.Generic.List<string> AdditionalHeaders;

        public WebConfigWsdlWrapper(System.Collections.Generic.List<string> headers, System.Net.IPEndPoint endpoint)
        {
            AdditionalHeaders=headers;
            Url="http://"+endpoint+"/testfdxstswcf/WebConfig.svc";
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

    public class WebConfigClient: WebConfigClientBase
    {
        public WebConfigClient()
        {
            EndPoint=Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.testfdxstswcf_int);
        }

        public override void Platforms_Xbox360()
        {
            using (WebConfigWsdlWrapper client=new WebConfigWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Platforms_Xbox360();
                });
            }
        }

        public override void Titles_FFFE07D1()
        {
            using (WebConfigWsdlWrapper client=new WebConfigWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Titles_FFFE07D1();
                });
            }
        }

        public override void Privileges_254()
        {
            using (WebConfigWsdlWrapper client=new WebConfigWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Privileges_254();
                });
            }
        }

        public override void RequiresClaim_Tiger()
        {
            using (WebConfigWsdlWrapper client=new WebConfigWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.RequiresClaim_Tiger();
                });
            }
        }

        public override void EqualsAgeGroup_OldEnough()
        {
            using (WebConfigWsdlWrapper client=new WebConfigWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.EqualsAgeGroup_OldEnough();
                });
            }
        }

        public override void GreaterThanInteger_13()
        {
            using (WebConfigWsdlWrapper client=new WebConfigWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.GreaterThanInteger_13();
                });
            }
        }

        public override void LessThanInteger_13()
        {
            using (WebConfigWsdlWrapper client=new WebConfigWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.LessThanInteger_13();
                });
            }
        }

        public override void SimpleAnd()
        {
            using (WebConfigWsdlWrapper client=new WebConfigWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.SimpleAnd();
                });
            }
        }

        public override void SimpleOr()
        {
            using (WebConfigWsdlWrapper client=new WebConfigWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.SimpleOr();
                });
            }
        }

        public override void SimpleNot()
        {
            using (WebConfigWsdlWrapper client=new WebConfigWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.SimpleNot();
                });
            }
        }

        public override void ComplexAndOrNot()
        {
            using (WebConfigWsdlWrapper client=new WebConfigWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.ComplexAndOrNot();
                });
            }
        }
    };
};

using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.TestFdXsts.Wcf
{
    internal class MixedWsdlWrapper: ServerTestFramework.LiveService.TestFdXstsWcf.Wsdl.Mixed.Mixed
    {
        System.Collections.Generic.List<string> AdditionalHeaders;

        public MixedWsdlWrapper(System.Collections.Generic.List<string> headers, System.Net.IPEndPoint endpoint)
        {
            AdditionalHeaders=headers;
            Url="http://"+endpoint+"/testfdxstswcf/Mixed.svc";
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

    public class MixedClient: MixedClientBase
    {
        public MixedClient()
        {
            EndPoint=Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.testfdxstswcf_int);
        }

        public override void PlatformsPC()
        {
            using (MixedWsdlWrapper client=new MixedWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.PlatformsPC();
                });
            }
        }

        public override void PlatformsPC_WebConfigXbox360()
        {
            using (MixedWsdlWrapper client = new MixedWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.PlatformsPC_WebConfigXbox360();
                });
            }
        }

        public override void TitlesFFFE07D2()
        {
            using (MixedWsdlWrapper client=new MixedWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.TitlesFFFE07D2();
                });
            }
        }

        public override void TitlesFFFE07D2_WebConfigFFFE07D1()
        {
            using (MixedWsdlWrapper client = new MixedWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.TitlesFFFE07D2_WebConfigFFFE07D1();
                });
            }
        }

        public override void Privileges253()
        {
            using (MixedWsdlWrapper client=new MixedWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Privileges253();
                });
            }
        }

        public override void Privileges254()
        {
            using (MixedWsdlWrapper client = new MixedWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Privileges254();
                });
            }
        }

        public override void Privileges254_WebConfig255()
        {
            using (MixedWsdlWrapper client = new MixedWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Privileges254_WebConfig255();
                });
            }
        }

        public override void RequiresClaimLion()
        {
            using (MixedWsdlWrapper client=new MixedWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.RequiresClaimLion();
                });
            }
        }

        public override void RequiresClaimLion_WebConfigTiger()
        {
            using (MixedWsdlWrapper client = new MixedWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.RequiresClaimLion_WebConfigTiger();
                });
            }
        }
    };
};

using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.LiveService.TestFdXsts.Wcf
{
    internal class MixedOverrideWsdlWrapper: ServerTestFramework.LiveService.TestFdXstsWcf.Wsdl.MixedOverride.MixedOverride
    {
        System.Collections.Generic.List<string> AdditionalHeaders;

        public MixedOverrideWsdlWrapper(System.Collections.Generic.List<string> headers, System.Net.IPEndPoint endpoint)
        {
            AdditionalHeaders=headers;
            Url="http://"+endpoint+"/testfdxstswcf/MixedOverride.svc";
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

    public class MixedOverrideClient: MixedOverrideClientBase
    {
        public MixedOverrideClient()
        {
            EndPoint=Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.testfdxstswcf_int);
        }

        public override void PlatformsPC()
        {
            using (MixedOverrideWsdlWrapper client=new MixedOverrideWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.PlatformsPC();
                });
            }
        }

        public override void PlatformsPC_WebConfigXbox360()
        {
            using (MixedOverrideWsdlWrapper client = new MixedOverrideWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.PlatformsPC_WebConfigXbox360();
                });
            }
        }

        public override void TitlesFFFE07D2()
        {
            using (MixedOverrideWsdlWrapper client=new MixedOverrideWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.TitlesFFFE07D2();
                });
            }
        }

        public override void TitlesFFFE07D2_WebConfigFFFE07D1()
        {
            using (MixedOverrideWsdlWrapper client = new MixedOverrideWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.TitlesFFFE07D2_WebConfigFFFE07D1();
                });
            }
        }

        public override void Privileges252()
        {
            using (MixedOverrideWsdlWrapper client=new MixedOverrideWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Privileges252();
                });
            }
        }

        public override void Privileges254()
        {
            using (MixedOverrideWsdlWrapper client = new MixedOverrideWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Privileges254();
                });
            }
        }

        public override void Privileges254_WebConfig255()
        {
            using (MixedOverrideWsdlWrapper client = new MixedOverrideWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.Privileges254_WebConfig255();
                });
            }
        }

        public override void RequiresClaimLion()
        {
            using (MixedOverrideWsdlWrapper client=new MixedOverrideWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.RequiresClaimLion();
                });
            }
        }

        public override void RequiresClaimLion_WebConfigTiger()
        {
            using (MixedOverrideWsdlWrapper client = new MixedOverrideWsdlWrapper(AdditionalHeaders, EndPoint))
            {
                ExecuteAndHandleHttpResponse(delegate()
                {
                    client.RequiresClaimLion_WebConfigTiger();
                });
            }
        }
    };
};

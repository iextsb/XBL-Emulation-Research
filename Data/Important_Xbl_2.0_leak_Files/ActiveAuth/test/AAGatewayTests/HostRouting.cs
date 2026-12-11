using System;
using System.IO;
using System.Net;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.Utilities;

using xonline.common.protocol;
using PirateSGTest;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using ServerTestFramework.LiveService;
using System.Collections.Generic;

namespace AAGatewayTests
{
    [TestGroup]
    class HostRouting : TestNode
    {
        public const string TestFDRoutingHost = "testfd.xboxlive.test";

        bool ?prevHttpClientVerbose=null;

        public override void PreRun()
        {
            //add or update the multisetting for routing for testfd
            StaticNpdb.ExecuteNonQuery("delete from t_multisetting_overrides where vc_multisetting='authsg_hostNameMappings' and vc_value like '"+TestFDRoutingHost+"%'");
            string testFdVipIp=Global.XEnv.GetVirtualInterface("testfd").ToString();
            string settingValue=TestFDRoutingHost+","+testFdVipIp;
            StaticNpdb.ExecuteNonQuery("insert into t_multisetting_overrides (vc_environment, vc_component, i_site_id, vc_server, vc_multisetting, vc_value) values ('"+Global.XEnv.GetEnv()+"', 'ALL', -1, 'ALL', 'authsg_hostNameMappings', '"+settingValue+"')");

            AAGatewayTestBase.ConfigCacheRefresh();

            //set httpclient to verbose
            prevHttpClientVerbose = HttpClient.Verbose;
            HttpClient.Verbose = true;
        }

        public override void PostRun()
        {
            //restore httpclient verbose level
            if (prevHttpClientVerbose != null)
            {
                HttpClient.Verbose = (bool)prevHttpClientVerbose;
                prevHttpClientVerbose = null;
            }
        }

        [TestCase, TestCasePriority(1), Description("Simple call directly to TestFD to verify it's working; if it is not working then the other tests here are not valid.")]
        public class P_SanityCheck_TestFdDirect : AAGatewayTestBase
        {
            protected override void AAExecute()
            {
                HttpClient client = new HttpClient(Global.XEnv.GetVirtualInterface("testfd"));

                HttpClient.Request request = new HttpClient.Request(TestFDRoutingHost, TestFDReflectNoAuthSgPath);
                request.Method = "POST";
                // required for a POST to pass XRLScan
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                // put our request onto the first few bytes
                TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();

                tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                tfd_req.ActionValue = TestFdReflectorRequest.Action.ReturnStatusAndResponseBody;
                tfd_req.Param = 200;

                request.SetContentLengthAndBody(tfd_req.ToArray());

                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                ValueCheck.Test("HTTP Response status code", 200, response.Status);
                ValueCheck.Test("HTTP Response status reason", "Reflector 200", response.Reason);
                ValueCheck.Test("HTTP Response body", "Special TestFD Response Body", response.ContentString);
            }
        }

        [TestCase/* Old(BugID = 128241, BugDatabase = "TFS: ISS All")*/]
        [TestCasePriority(1), Description("Simple call to the reflector through AuthSG using the routing method.")]
        public class P_MainlineReflectSuccess : AAGatewayTestBase
        {
            protected override void AAExecute()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(TestFDRoutingHost, TestFDReflectNoAuthSgPath);
                request.Method = "POST";
                // required for a POST to pass XRLScan
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                // put our request onto the first few bytes
                TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();

                tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                tfd_req.ActionValue = TestFdReflectorRequest.Action.ReturnStatusAndResponseBody;
                tfd_req.Param = 200;

                request.SetContentLengthAndBody(tfd_req.ToArray());

                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                ValueCheck.Test("HTTP Response status code", 200, response.Status);
                ValueCheck.Test("HTTP Response status reason", "Reflector 200", response.Reason);
                ValueCheck.Test("HTTP Response body", "Special TestFD Response Body", response.ContentString);
            }
        }
        
        [TestCase, TestCasePriority(1), Description("Simple validation for various SLS regex routing rules.")]
        public class RegexSLSRouting : AAGatewayTestBase
        {
            protected override void AAExecute()
            {

                string path = "/system/multiplayer/sessions/" + ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateNumberString(1);
                PirateSGTest.SharedStressTests.CachedTicket ct = PirateSGTest.SharedStressTests.GetCachedPassportTicket(PirateSGTest.SharedStressTests.TicketCache.Xsts);

                if (ct == null || ct.Ticket == null)
                {
                    throw new DidNotExecuteException("Could not retrieve a cached ticket.");
                }

                HttpWebResponse response = null;
                try
                {
                    var headers = new Dictionary<string,string>();
                    headers.Add("Authorization", "XBL2.0 x=" + ct.Ticket);
                    Global.RO.Info("Trying " + path);
                    response = HttpWebRequestHelper.PrepareAndExecute("https", SharedSetup.SSLHost, SharedSetup.SSLPort, path,null, null, null, "GET", headers);
                }
                finally
                {
                    if (response != null)
                    {
                        ValueCheck.Test("HTTP Response status code", 404, (int)response.StatusCode);
                        response.Close();
                    }
                }
            }
        }


        [TestCase/*Old (BugID = 128241, BugDatabase = "TFS: ISS All")*/]
        [TestCasePriority(1), Description("AuthSG allows error details through only when using routing method.")]
        [CompoundCase("{0}", 400)]
        [CompoundCase("{0}", 401)]
        [CompoundCase("{0}", 402)]
        [CompoundCase("{0}", 403)]
        [CompoundCase("{0}", 404)]
        [CompoundCase("{0}", 500)]
        [CompoundCase("{0}", 501)]
        [CompoundCase("{0}", 502)]
        [CompoundCase("{0}", 503)]
        public class P_MainlineReflectError : AAGatewayTestBase
        {
            protected override void AAExecute()
            {
                int httpStatus=(int)MyValues[0];

                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(TestFDRoutingHost, TestFDReflectNoAuthSgPath);
                request.Method = "POST";
                // required for a POST to pass XRLScan
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                // put our request onto the first few bytes
                TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();

                tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                tfd_req.ActionValue = TestFdReflectorRequest.Action.ReturnStatusAndResponseBody;
                tfd_req.Param = httpStatus;

                request.SetContentLengthAndBody(tfd_req.ToArray());

                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                ValueCheck.Test("HTTP Response status code", httpStatus, response.Status);
                ValueCheck.Test("HTTP Response status reason", "Reflector "+httpStatus, response.Reason);
                ValueCheck.Test("HTTP Response body", "Special TestFD Response Body", response.ContentString);
            }
        }
    }
}

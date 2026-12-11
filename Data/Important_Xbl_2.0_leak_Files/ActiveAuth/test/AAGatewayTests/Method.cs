using System;
using System.Linq;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.Utilities;

using PirateSGTest;

namespace AAGatewayTests
{
    [TestGroup]
    class Method : TestNode
    {
        public static readonly String VerbsReflectPath = AAGatewayTestBase.TestFDReflectFolderPath + "authsg/Verbs/";

        public override void PreRun()
        {
            SharedSetup.ConfigureUri(AAGatewayTestBase.TestFDReflectPath, false);
            SharedSetup.ConfigureUri(VerbsReflectPath, false);
            SharedSetup.Reload();
        }

        [TestCase, TestCasePriority(2)]
        [Description("")]
        [CompoundCase("GET", "GET")]
        [CompoundCase("PUT", "PUT")]
        [CompoundCase("PUTTER", "PUTTER")]
        [CompoundCase("POST", "POST")]
        [CompoundCase("DELETE", "DELETE")]
        [CompoundCase("TwoVerbs", "GET,PUT")]
        [CompoundCase("TwoVerbsReversed", "PUT,GET")]
        [CompoundCase("DuplicateVerb", "PUT,PUT,PUT,PUT,PUT,PUT,PUT,PUT")]
        [CompoundCase("InvalidVerbs", "GET,PUT,DEL,POS")]
        public class Verbs : AAGatewayTestBase
        {
            public readonly string[] KnownVerbs = new string[] { "GET", "PUT", "DELETE", "POST" };

            String verbs;

            public override void PreRun()
            {
                verbs = (String)MyValues[0];
                String updateVerbsSql = String.Format(
                    @"update t_xrl_virtual_interface_mappings set [vc_http_verbs] = '{0}'
                      where vc_xrl = '{1}' and vc_virtual_interface='testfd'",
                    verbs, VerbsReflectPath);

                Global.RO.Info("Setting verbs list to " + verbs);
                AAGatewayTestBase.ExecuteSQL(updateVerbsSql);

                // Now run the following command on all of the TestFD servers, on the TestFD 
                // IIS processes, but on against the XRLScan subprocess.
                String text = null;
                ManagementConsole.ExecuteOnAllProcess(xonline.common.config.Interface.testfd, null, "testfd", "xrlscan reload_mappings", out text);
                //ExecuteXmgmtCmdWithFailure("e %PID%:xrlscan reload_mappings", "testfd");
            }

            public override void Run()
            {
                foreach (String verb in new String[] { "GET", "PUT", "POST", "DELETE", "BREW", "PUTTER" })
                {
                    HttpClient client = new HttpClient(AAGatewayServer);
                    HttpClient.Request request = new HttpClient.Request(
                        DefaultHost,
                        VerbsReflectPath);
                    request.Method = verb;

                    if (verb == "POST" || verb == "PUT")
                    {
                        // required to pass XRLScan
                        request.OtherHeaders.AddLast("Content-Type: text/xml");
                        request.ContentLength = "0";
                    }

                    Global.RO.Info("Checking {0}...", verb);

                    SendRequestPassXRLScan(client, request);
                    HttpClient.Response response = client.GetResponse();

                    string[] configuredVerbs = verbs.Split(' ', ',');

                    if (configuredVerbs.Contains(verb))
                    {
                        CheckResponseAgainstRequest(response, request);
                    }
                    else
                    {
                        // check for known bug where a configured verb is a known verb + extra (PUT => PUTTER)
                        if (KnownVerbs.Where(kv => configuredVerbs.Any(cv => cv.StartsWith(kv))).Contains(verb))
                        {
                            try
                            {
                                // this had better work in the bug case
                                CheckResponseAgainstRequest(response, request);
                                // and since it did thats the bug
                                throw new KnownBugException(71699, "TFS: ISS All");
                            }
                            catch (AAGatewayException)
                            {
                                // fall through to the non-bug case
                            }
                        }

                        CheckResponseForXRLScanBlock(response);
                    }
                }
            }
        }

        [TestCase, TestCasePriority(1)]
        [Description("Use the GET method for a request.")]
        public class P_Method_GET : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient.Request request;
                HttpClient.Response response = StandardXRLTestExecute(TestFDReflectPath, out request);

                CheckResponseAgainstRequest(response, request);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Use the POST method for a request.")]
        public class P_Method_POST : AAGatewayTestBase
        {
            protected override void AAExecute()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = "POST";
                // required for a POST to pass XRLScan
                request.OtherHeaders.AddLast("Content-Type: text/xml");
                request.ContentLength = "0";

                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseAgainstRequest(response, request);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Use the PUT method for a request.")]
        public class P_Method_PUT : AAGatewayTestBase
        {
            protected override void AAExecute()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = "PUT";
                // required for a PUT to pass XRLScan
                request.OtherHeaders.AddLast("Content-Type: text/xml");
                request.ContentLength = "0";

                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseAgainstRequest(response, request);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Use the DELETE method for a request.")]
        public class P_Method_DELETE : AAGatewayTestBase
        {
            protected override void AAExecute()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = "DELETE";
                //request.OtherHeaders.AddLast("Content-Type: text/xml");
                //request.ContentLength = "0";

                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseAgainstRequest(response, request);
            }
        }

        [TestCase, TestCasePriority(3)]
        [Description("Use the HEAD method for a request.  XRLScan blocks unless the global flag is set, so set it and see what happens.")]
        public class N_Method_HEAD : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = "HEAD";

                SettingState state = null;

                try
                {
                    state = Global.XEnv.OverrideSetting("ALL", "ALL", xonline.common.config.Setting.xrlscan_allowHead, "true");

                    // refresh xrlscan (reload_mappings also gets the setting directly from the database...)
                    ExecuteXmgmtCmdWithFailure("e %PID%:xrlscan reload_mappings");

                    SendRequestPassXRLScan(client, request);
                    HttpClient.Response response = client.GetResponse(false);

                    CheckResponseForGatewayUnknownMethod(response, request);
                }
                finally
                {
                    if (state != null)
                    {
                        Global.XEnv.RestoreOverrideSettingState(state);
                        ExecuteXmgmtCmdWithFailure("e %PID%:xrlscan reload_mappings");
                    }
                }
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("No HTTP method will be given; the Gateway should not even see this request.")]
        public class N_Method_Missing : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = "";

                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseForBadRequest(response);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Use an invalid HTTP method. This test expects the XEvent.Id.AAGW_HACK_UNKNOWN_HTTP_METHOD event. (at least, it would if it weren't blocked by IIS)")]
        public class N_Method_Invalid : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = "XBL";

                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseForXRLScanBlock(response);
            }
        }
    }
}

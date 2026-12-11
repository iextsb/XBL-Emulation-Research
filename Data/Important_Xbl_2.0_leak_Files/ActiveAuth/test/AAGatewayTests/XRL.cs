using System;
using System.Collections.Generic;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using PirateSGTest;
using System.Net;
using ServerTestFramework.LiveService;

namespace AAGatewayTests
{
    [TestGroup]
    class XRL : TestNode
    {
        public const string BaseSvc = "/testfd/reflect.ashx";
        public const string BasePath = "/testfd/Reflect/";
                                           //0---------1---------2---------3---------4---------5---------6---
        // should NOT end in /             //0123456789012345678901234567890123456789012345678901234567890123
        public const string MaxLengthPath = "/testfd/Reflect/authsg/This/Is/64/Chars/Long/I/Counted/It/Myself";
        public const string DirectoryPath = "/testfd/Reflect/authsg/Directory/";
        public const string SpaceWithHexEscapePath = "/testfd/Reflect/authsg/HasEscape%20Space";
        public const string SpacePath = "/testfd/Reflect/authsg/Has Space";
        public const string AmpersandPath = "/testfd/Reflect/authsg/Has&Ampersand";

        public const string TestFDReflectPathPlusSlash = AAGatewayTestBase.TestFDReflectPath + "/";
        public const string DirectoryPathMinusSlash = "/testfd/Reflect/authsg/Directory";
        public const string MaxLengthPathPlusOne = "/testfd/Reflect/authsg/This/Is/64/Chars/Long/I/Counted/It/Myselfx";
        public const string WildcardPath = "/testfd/Reflect/authsg/Wildcard/";
        public const string WildcardSubpath = WildcardPath + "Subpath/";

        /// <summary>bool that controls the pre run.</summary>
        private static bool XrlPreRunSucceeded = false;

        // Add required XRLs for 
        public override void PreRun ()
        {
            if (!XrlPreRunSucceeded)
            {
                // Special entry for that allows us through XRLScan
                AAGatewayTestBase.MapFromGatewayToVirtualInterfaceDEPRECATED(AAGatewayTestBase.TestFDReflectFolderPath + "authsg/",
                    "authsg", false);

                SharedSetup.ConfigureUri(BaseSvc, false);
                SharedSetup.ConfigureUri(BasePath, false);
                SharedSetup.ConfigureUri(MaxLengthPath, false);
                SharedSetup.ConfigureUri(DirectoryPath, false);
                SharedSetup.ConfigureUri(SpaceWithHexEscapePath, false);
                SharedSetup.ConfigureUri(SpacePath, false);
                SharedSetup.ConfigureUri(AmpersandPath, false);
                SharedSetup.ConfigureUri(
                    new ServerTestFramework.LiveService.Auth.ActiveAuthHttpConfig.PolicyEntry { Path = WildcardPath, },
                    true);

                // These need to be maped through the module so that we hit the gateway when calling them
                AAGatewayTestBase.SetModulePolicyDEPRECATED(AAGatewayTestBase.TestFDNoReflectPath);
                AAGatewayTestBase.SetModulePolicyDEPRECATED(TestFDReflectPathPlusSlash);
                AAGatewayTestBase.SetModulePolicyDEPRECATED(DirectoryPathMinusSlash);
                AAGatewayTestBase.SetModulePolicyDEPRECATED(MaxLengthPathPlusOne);
                AAGatewayTestBase.SetModulePolicyDEPRECATED(WildcardSubpath);

                AAGatewayTestBase.Reload();
                AAGatewayTestBase.ReloadModule();
                AAGatewayTestBase.ReloadXrlscan();

                XrlPreRunSucceeded = true;
            }
        }

        [TestCase, TestCasePriority(1)]
        [Description("All we are trying to do here is get through XRLScan and hit the gateway.")]
        public class N_Mainline : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDNoReflectPath);

                HttpClient client = new HttpClient(AAGatewayServer);
                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseForGatewayUnknownService(response, request);
            }
        }

        [TestCase, TestCasePriority(1)]
        [Description("All we are trying to do here is get through XRLScan, the gateway, XRLScan again, the FD " +
            "reflector, back out the gateway, and back here.  That's all.")]
        public class P_Mainline : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient.Response response = StandardXRLTestExecute(TestFDReflectPath);

                // check for Good
                CheckResponseForStatus(response, 200);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("The requested XRL will be 64 characters long, which is the maximum length of the database field that stores the XRLs.")]
        public class P_XRL_Long_64 : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient.Request request;
                HttpClient.Response response = StandardXRLTestExecute(MaxLengthPath,
                    out request);

                CheckResponseAgainstRequest(response, request);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("The requested XRL will be 64 characters long, with a 64 character query string.")]
        public class P_XRL_Long_64_Query_64 : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    MaxLengthPath + "?" + MaxLengthPath);
                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseAgainstRequest(response, request);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Requests an XRL with and without a trailing /. This is only valid on directories in HTTP " +
            "(and it might actually just be handled by the client when given a specific error code), so I'm not " +
            "sure that we should actually handle this case as the same XRL.")]
        public class P_XRL_Variant_No_Slash_Mapped : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                string no_slash = TestFDReflectPath;
                string slash = TestFDReflectPathPlusSlash;

                HttpClient client = new HttpClient(AAGatewayServer);

                // try the good one first (no slash)
                HttpClient.Request request = new HttpClient.Request(DefaultHost, no_slash);
                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseAgainstRequest(response, request);

                // and now the bad (slash)
                request.URI = slash;
                SendRequestPassXRLScan(client, request);
                response = client.GetResponse();

                CheckResponseForGatewayUnknownService(response, request);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Requests an XRL with and without a trailing /. This is only valid on directories in HTTP " +
            "(and it might actually just be handled by the client when given a specific error code), so I'm not " +
            "sure that we should actually handle this case as the same XRL.")]
        public class P_XRL_Variant_Slash_Mapped : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                string no_slash = DirectoryPathMinusSlash;
                string slash = DirectoryPath;

                HttpClient client = new HttpClient(AAGatewayServer);

                // try the good one first (slash)
                HttpClient.Request request = new HttpClient.Request(DefaultHost, slash);
                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseAgainstRequest(response, request);

                // and now the bad (no slash)
                request.URI = no_slash;
                SendRequestPassXRLScan(client, request);
                response = client.GetResponse();

                CheckResponseForGatewayUnknownService(response, request);
            }
        }

        [TestCase(BugID = 109563), TestCasePriority(2)]
        [Description("Use HTTP escape characters (%XX) to construct both valid and invalid XRLs.")]
        public class P_XRL_Escape_Space_DB : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    SpaceWithHexEscapePath  + "?q=t");
                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseAgainstRequest(response, request);
            }
        }

        [TestCase/*Old (BugID = 109563)*/, TestCasePriority(2)]
        [Description("Use HTTP escape characters (%XX) to construct both valid and invalid XRLs.")]
        public class N_XRL_Escape_Space_Request : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                PirateSGTest.SharedStressTests.CachedTicket ct = PirateSGTest.SharedStressTests.GetCachedPassportTicket(PirateSGTest.SharedStressTests.TicketCache.Xsts);

                if (ct == null || ct.Ticket == null)
                {
                    throw new DidNotExecuteException("Could not retrieve a cached ticket.");
                }

                HttpWebResponse response = null;
                try
                {
                    var headers = new Dictionary<string, string>();
                    headers.Add("Authorization", "XBL2.0 x=" + ct.Ticket);
                    response = HttpWebRequestHelper.PrepareAndExecute("https", SharedSetup.SSLHost, SharedSetup.SSLPort, SpacePath.Replace(" ", "%20"), "q=t", null, null, "GET", headers);
                }
                finally
                {
                    if (response != null)
                    {
                        CheckResponseForModuleBlock(response);
                        response.Close();
                    }
                }
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Test if an & works in the path.")]
        public class N_XRL_Has_Ampersand : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    AmpersandPath.Replace("&", "%26"));
                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseForBadRequest(response);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Use HTTP escape characters (%XX) to construct both valid and invalid XRLs.")]
        public class P_XRL_Escape_Path : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    EscapeString(DirectoryPath).Replace(EscapeString("/"), "/") + "?q=t");
                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();

                // set URI back
                request.URI = Uri.UnescapeDataString(request.URI);

                CheckResponseAgainstRequest(response, request);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Use HTTP escape characters (%XX) to construct both valid and invalid XRLs.")]
        public class P_XRL_Escape_Path_Dir : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    "/" + EscapeString(DirectoryPath.Substring(1)) + "?q=t");
                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();

                // set URI back
                request.URI = Uri.UnescapeDataString(request.URI);

                CheckResponseAgainstRequest(response, request);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Use HTTP escape characters (%XX) to construct both valid and invalid XRLs.")]
        public class P_XRL_Escape_Entire_Path : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    EscapeString(DirectoryPath) + "?q=t");
                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();

                // set URI back
                request.URI = Uri.UnescapeDataString(request.URI);

                // Can't begin URI with a %
                CheckResponseForBadRequest(response);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Sends only the question mark part of the query string.  " +
            "Allows the request to hit the gateway, but not the FD behind it.")]
        public class P_XRL_Escape_Query_String_QMark_Only : AAGatewayTestBase
        {
            protected override void AAExecute()
            {
                PirateSGTest.SharedStressTests.CachedTicket ct = PirateSGTest.SharedStressTests.GetCachedPassportTicket(PirateSGTest.SharedStressTests.TicketCache.Xsts);

                if (ct == null || ct.Ticket == null)
                {
                    throw new DidNotExecuteException("Could not retrieve a cached ticket.");
                }

                HttpWebResponse response = null;
                try
                {
                    var headers = new Dictionary<string, string>();
                    headers.Add("Authorization", "XBL2.0 x=" + ct.Ticket);
                    var uri = String.Format("https://{0}:{1}/{2}?", SharedSetup.SSLHost, SharedSetup.SSLPort, SpacePath.Replace(" ", "%20"));
                    var request = HttpWebRequestHelper.Prepare(new Uri(uri), null, null, "GET", headers);
                    response = HttpWebRequestHelper.Execute(request);
                }
                finally
                {
                    if (response != null)
                    {
                        CheckResponseForStatus(response, 404);
                        response.Close();
                    }
                }
            }
        }
        

        [TestCase, TestCasePriority(3)]
        [Description("Sends only the question mark part of the query string.  " +
            "Allows the request to hit the gateway, but not the FD behind it.  " +
            "What will doing this 1000 times do?")]
        [Ignore]
        public class P_XRL_Escape_Query_String_QMark_Only_DoS : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    SpacePath.Replace(" ", "%20") + "?");

                for (int i = 0; i < 1000; ++i)
                {
                    HttpClient client = new HttpClient(AAGatewayServer);
                    client.SendRequestAsync(request);
                    System.Threading.Thread.Sleep(10);
                }
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Go up one directory in the path to a valid XRL. For example, /foo/bar/../page.aspx where both /foo/bar/ and /foo/page.aspx are mapped.")]
        public class P_XRL_Directory_Up : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    BasePath + ".." + TestFDReflectPath.Substring(TestFDReflectPath.LastIndexOf('/'))); 
                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();

                // set this to what we should get
                request.URI = TestFDReflectPath;

                // XrlScan now normalizes this so it is accepted instead of being blocked with 404.
                CheckResponseForStatus(response, 200);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Request an XRL that's underneath a path that has been wildcarded (allow partial match)")]
        public class P_XRL_Wildcard : AAGatewayTestBase
        {
            protected override void AAExecute()
            {
                HttpClient.Response response;
                
                // Make the request to the path that exists in the service lookup
                Global.RO.Info("Making request to " + WildcardPath);
                response = StandardXRLTestExecute(WildcardPath);
                CheckResponseForStatus(response, 200);    

                // Now make the request to a sub path which should be allowed by partial match
                Global.RO.Info("Making request to " + WildcardSubpath);
                response = StandardXRLTestExecute(WildcardSubpath);
                CheckResponseForStatus(response, 200);

                //HttpClient.Request request = new HttpClient.Request(AAGatewayServer.Address.ToString(), WildcardSvc + "/MyMethod");
                //HttpClient client = new HttpClient(AAGatewayServer);
                //request.OtherHeaders.AddLast("SOAPAction: urn:blah:/MyMethod");
                //SendRequestPassXRLScan(client, request);
                //HttpClient.Response response = client.GetResponse();

                // check for Good
                //CheckResponseForStatus(response, 200);                
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("The requested XRL will not be valid. This should not even be seen by the Gateway.")]
        public class N_XRL_Invalid : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    "\\NXRLInvalid");
                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseForBadRequest(response);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("The request will not contain an XRL. This test expects the XEvent.Id.AAGW_HACK_URL event. (at least, it would if it weren't blocked by IIS)")]
        public class N_XRL_Empty : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    "");
                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseForBadRequest(response);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("The requested XRL will be 65 characters long, with the first 64 being a valid, mapped XRL. This should have the same result as an unmapped XRL.")]
        public class N_XRL_Long_65 : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    MaxLengthPathPlusOne);
                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseForGatewayUnknownService(response, request);
            }
        }

        [TestCase(BugDatabase = "Xbox 360 Console Software", BugID = 175307), TestCasePriority(2)]
        [Description("The requested XRL will be 1025 characters.")]
        public class N_XRL_Long_1025 : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                string path64 = MaxLengthPath;

                for (int i = 0; i < 4; ++i)
                {
                    path64 = path64 + path64;
                }

                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    path64 + "h");
                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();

                // Implement CheckResponseForGatewayUnknownService here to check for a bug
                int status = 404;

                if (response == null)
                {
                    throw new AAGatewayException("Response is null.");
                }

                if (response.Status == 400)
                {
                    throw new KnownBugException(175307, "Xbox 360 Console Software");
                }

                if (response.Status != status)
                {
                    Global.RO.Debug(response.ToString());
                    throw new AAGatewayException("Expecting status {0}, got status {1} [{2}].  See debug output " +
                        "for full response.", status, response.Status, response.Reason);
                }
            }
        }

        [TestCase, TestCasePriority(1), Description("AuthSG strips out error details for normal XRL calls.")]
        [CompoundCase("{0}", 400)]
        [CompoundCase("{0}", 401)]
        [CompoundCase("{0}", 402)]
        [CompoundCase("{0}", 403)]
        [CompoundCase("{0}", 404)]
        [CompoundCase("{0}", 500)]
        [CompoundCase("{0}", 501)]
        [CompoundCase("{0}", 502)]
        [CompoundCase("{0}", 503)]
        public class P_ErrorTextNotForwarded : AAGatewayTestBase
        {
            bool ?prevHttpClientVerbose=null;

            public override void PreRun()
            {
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

            protected override void AAExecute()
            {
                int httpStatus=(int)MyValues[0];

                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost, TestFDReflectPath);
                request.Method = "POST";
                // required for a POST to pass XRLScan
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                // put our request onto the first few bytes
                xonline.common.protocol.TestFdReflectorRequest tfd_req = new xonline.common.protocol.TestFdReflectorRequest();

                tfd_req.CallerValue = xonline.common.protocol.TestFdReflectorRequest.Caller.AuthSG;
                tfd_req.ActionValue = xonline.common.protocol.TestFdReflectorRequest.Action.ReturnStatusAndResponseBody;
                tfd_req.Param = httpStatus;

                request.SetContentLengthAndBody(tfd_req.ToArray());

                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                ValueCheck.Test("HTTP Response status code", httpStatus, response.Status);
                //ValueCheck.TestDifferent("HTTP Response status reason", "Reflector "+httpStatus, response.Reason); //we don't care that this makes it through?
                ValueCheck.TestDifferent("HTTP Response body", "Special TestFD Response Body", response.ContentString);
            }
        }
    }
}

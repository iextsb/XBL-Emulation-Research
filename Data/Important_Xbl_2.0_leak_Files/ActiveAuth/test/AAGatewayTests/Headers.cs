using System;
using System.Collections;
using System.Collections.Generic;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;

using PirateSGTest;

namespace AAGatewayTests
{
    [TestGroup]
    class Headers : TestNode
    {
        /// <summary>
        /// The test base used by header tests.
        /// </summary>
        public class HeaderTestBase : AAGatewayTestBase
        {
            /// <summary>The policy key to use for our header tests.</summary>
            public const string HeaderPolicyKey = TestFDReflectFolderPath + "authsg/Headers";

            /// <summary>The instance of our header test policy.</summary>
            public const string HeaderInstance = "activeauth";

            /// <summary>The policy that we use for this group.</summary>
            private ActiveAuthHttpConfig.PolicyEntry Policy { get; set; }

            public override void PreRun ()
            {
                string currentEnv = Config.Environment;

                Policy = ActiveAuthHttpConfig.GetPolicyEntry(HeaderPolicyKey, currentEnv, HeaderInstance);

                if (Policy == null)
                {
                    Policy = new ActiveAuthHttpConfig.PolicyEntry()
                    {
                        Path = HeaderPolicyKey,
                        Environment = currentEnv,
                        Instance = HeaderInstance
                    };

                    SharedSetup.ConfigureUri(Policy);
                    SharedSetup.Reload();
                }
            }

            /// <summary>
            /// Sets both of the allowlist headers settings.
            /// </summary>
            /// <param name="value">The value to set it to.</param>
            public void SetSetting (string value)
            {
                Policy.AllowListHeadersIncoming = value;
                Policy.AllowListHeadersOutgoing = value;
                ActiveAuthHttpConfig.SetPolicyEntry(Policy);

                ReloadWithFail();
            }

            /// <summary>
            /// Sets the in allowlist headers setting.
            /// </summary>
            /// <param name="value">The value to set it to.</param>
            /// <param name="refresh">True to refresh; false to not.</param>
            public void SetInSetting (string value, bool refresh)
            {
                Policy.AllowListHeadersIncoming = value;
                ActiveAuthHttpConfig.SetPolicyEntry(Policy);

                if (refresh)
                {
                    ReloadWithFail();
                }
            }

            /// <summary>
            /// Sets the out allowlist headers setting.
            /// </summary>
            /// <param name="value">The value to set it to.</param>
            /// <param name="refresh">True to refresh; false to not.</param>
            public void SetOutSetting (string value, bool refresh)
            {
                Policy.AllowListHeadersOutgoing = value;
                ActiveAuthHttpConfig.SetPolicyEntry(Policy);

                if (refresh)
                {
                    ReloadWithFail();
                }
            }

            /// <summary>These headers are likely to be included by the gateway in the proxied request.</summary>
            protected List<string> RequestHeaders = new List<string>(new string[] { 
                "content-length", "connection", "host", "sgipport", "serverport", "expect", "authz", "content-type", "authorization"
            });
            /// <summary>These headers are likely to be included by the gateway in the proxied response.</summary>
            protected List<string> ResponseHeaders = new List<string>(new string[] { 
                "date", "server", "cache-control", "content-type", "content-length", "x-err", "x-powered-by"
            });
            /// <summary>These headers are the ones in the ingoing allowlist.</summary>
            protected List<string> HeadersAllowlistIn = new List<string>(new string[] { "cache-control" });
            /// <summary>These headers are the ones in the outgoing allowlist.</summary>
            protected List<string> HeadersAllowlistOut = new List<string>(new string[] { "cache-control" });

            /// <summary>
            /// Checks the request value of a header against the value seen by the server.
            /// </summary>
            protected virtual void CheckRequestValueAgainstReflectedRequestValue (string name, string requestValue, string reflectedRequestValue)
            {
                ValueCheck.Test("Header [" + name + "] reflected request value", requestValue, reflectedRequestValue);
            }

            /// <summary>
            /// Checks the request value of a header against the value in the response.
            /// </summary>
            protected virtual void CheckRequestValueAgainstResponseValue (string name, string requestValue, string responseValue)
            {
                ValueCheck.Test("Header [" + name + "] response value", requestValue, responseValue);
            }

            /// <summary>
            /// Checks the response against the given request to verify that it was reflected properly.
            /// Additionally checks that only the allowed headers were returned.
            /// </summary>
            /// <param name="response">The response from the request.</param>
            /// <param name="request">The request that generated the response.</param>
            public new void CheckResponseAgainstRequest (HttpClient.Response response, HttpClient.Request request)
            {
                TestFdReflectorResponse reflected =
                    AAGatewayTestBase.CheckResponseAgainstRequest(response, request, false);

                // get the header list from the request
                Dictionary<string, string> request_headers = new Dictionary<string, string>();

                foreach (string header_line in request.OtherHeaders)
                {
                    int pos = header_line.IndexOf(':');
                    if (pos == -1)
                    {
                        throw new AAGatewayException("Request header did not contain a colon: " + header_line);
                    }

                    request_headers.Add(header_line.Substring(0, pos).Trim().ToLower(), header_line.Substring(pos + 1).Trim());
                }

                // check the headers in the reflected request
                Dictionary<string, string> header_check = new Dictionary<string, string>(request_headers);

                foreach (TestFdReflectorResponse.NameValuePairCollection.NameValuePair header_line in reflected.HttpRequest.Headers.Array)
                {
                    string header = header_line.Name.ToLower();

                    if (!(RequestHeaders.Contains(header) || HeadersAllowlistIn.Contains(header)))
                    {
                        throw new AAGatewayException("Found an unexpected header in the reflected request: " + header);
                    }
                    else
                    {
                        if (header_check.ContainsKey(header))
                        {
                            CheckRequestValueAgainstReflectedRequestValue(header, header_check[header], header_line.Value);
                            header_check.Remove(header);
                        }
                    }
                }

                // did any get dropped
                foreach (KeyValuePair<string, string> header in header_check)
                {
                    if (HeadersAllowlistIn.Contains(header.Key))
                    {
                        throw new AAGatewayException("A header in the request was not in the reflected request: " + header.Key);
                    }
                }

                // check the headers in the response
                header_check = new Dictionary<string, string>(request_headers);

                foreach (KeyValuePair<string, string> kvp in response.Headers)
                {
                    string header = kvp.Key.ToLower();

                    // if NOT:
                    //  Direct response header OR
                    //  (Allowed in OR Added by AASG) AND Allowed Out
                    if (!(ResponseHeaders.Contains(header) ||
                          ((HeadersAllowlistIn.Contains(header) || RequestHeaders.Contains(header)) && 
                            HeadersAllowlistOut.Contains(header))))
                    {
                        throw new AAGatewayException("Found an unexpected header in the response: " + kvp.Key);
                    }
                    else
                    {
                        if (header_check.ContainsKey(header))
                        {
                            CheckRequestValueAgainstResponseValue(header, header_check[header], kvp.Value);
                            header_check.Remove(header);
                        }
                    }
                }

                // did any get dropped
                foreach (KeyValuePair<string, string> header in header_check)
                {
                    if (HeadersAllowlistIn.Contains(header.Key) && HeadersAllowlistOut.Contains(header.Key))
                    {
                        throw new AAGatewayException("A header in the request was not in the response: " + header.Key);
                    }
                }
            }

            /// <summary>
            /// Executes the header test send/receive.  Does not do any verification.
            /// </summary>
            /// <param name="headers">The headers to include in the request.</param>
            public void StandardHeaderTestExecuteNoVerification (IEnumerable<string> headers, out HttpClient.Request request,
                out HttpClient.Response response)
            {
                StandardHeaderTestExecuteNoVerification(headers, null, out request, out response);
            }

            /// <summary>
            /// Executes the header test send/receive.  Does not do any verification.
            /// </summary>
            /// <param name="headers">The headers to include in the request.</param>
            public void StandardHeaderTestExecuteNoVerification (IEnumerable<string> headers, IDictionary<string, string> values, 
                out HttpClient.Request request, out HttpClient.Response response)
            {
                request = new HttpClient.Request(DefaultHost,
                    HeaderPolicyKey);
                request.Method = "POST";
                request.OtherHeaders.AddLast("Content-type: text/xml");

                TestFdReflectorRequest refreq = new TestFdReflectorRequest();
                refreq.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                refreq.ActionValue = TestFdReflectorRequest.Action.ReflectHeaders;

                request.SetContentLengthAndBody(refreq.ToArray());

                foreach (string s in headers)
                {
                    string headerValue = null;

                    if (values == null || !values.TryGetValue(s, out headerValue))
                    {
                        headerValue = "Value of " + s;
                    }

                    request.OtherHeaders.AddLast(s + ": " + headerValue);
                }

                request.OtherHeaders.AddLast("Always-blocked: Added by StandardHeaderTestExecute");

                HttpClient client = new HttpClient(AAGatewayServer);
                SendRequestPassXRLScan(client, request);

                response = client.GetResponse();
            }

            /// <summary>
            /// Executes the header test send/receive.
            /// </summary>
            /// <param name="headers">The headers to include in the request.</param>
            public void StandardHeaderTestExecute (IEnumerable<string> headers)
            {
                StandardHeaderTestExecute(headers, null);
            }

            /// <summary>
            /// Executes the header test send/receive.
            /// </summary>
            /// <param name="headers">The headers to include in the request.</param>
            /// <param name="values">The dictionary of values to use.</param>
            public void StandardHeaderTestExecute (IEnumerable<string> headers, IDictionary<string, string> values)
            {
                HttpClient.Request request;
                HttpClient.Response response;
                StandardHeaderTestExecuteNoVerification(headers, values, out request, out response);

                try
                {
                    CheckResponseAgainstRequest(response, request);
                }
                catch (Exception)
                {
                    if (request != null)
                    {
                        Global.RO.Debug("****** Request ******:\n" + request);
                    }

                    if (response != null)
                    {
                        Global.RO.Debug("****** Response ******:\n" + response);
                    }

                    throw;
                }
            }

            /// <summary>
            /// Sets up the allowlists.
            /// </summary>
            /// <param name="headers">The allowlist.</param>
            public void SetupAllowlist (string[] headers)
            {
                HeadersAllowlistIn.Clear();
                HeadersAllowlistIn.AddRange(headers);
                HeadersAllowlistOut.Clear();
                HeadersAllowlistOut.AddRange(headers);

                string header_list = string.Join(";", headers);
                SetSetting(header_list);
            }

            /// <summary>
            /// Sets up the allowlists.
            /// </summary>
            /// <param name="inHeaders">The in allowlist.</param>
            /// <param name="outHeaders">The out allowlist.</param>
            public void SetupAllowlist (string[] inHeaders, string[] outHeaders)
            {
                SetupInAllowlist(inHeaders, false);
                SetupOutAllowlist(outHeaders, true);
            }

            /// <summary>
            /// Sets up the in allowlist.
            /// </summary>
            /// <param name="headers">The allowlist.</param>
            /// <param name="refresh">True to refresh; false to not.</param>
            public void SetupInAllowlist (string[] headers, bool refresh)
            {
                HeadersAllowlistIn.Clear();
                HeadersAllowlistIn.AddRange(headers);

                string header_list = string.Join(";", headers);
                SetInSetting(header_list, refresh);
            }

            /// <summary>
            /// Sets up the out allowlist.
            /// </summary>
            /// <param name="headers">The allowlist.</param>
            /// <param name="refresh">True to refresh; false to not.</param>
            public void SetupOutAllowlist (string[] headers, bool refresh)
            {
                HeadersAllowlistOut.Clear();
                HeadersAllowlistOut.AddRange(headers);

                string header_list = string.Join(";", headers);
                SetOutSetting(header_list, refresh);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("An empty header allowlist, to ensure that no headers beyond the standard are copied over.")]
        public class P_Whitelist_Empty : HeaderTestBase
        {
            protected override void AAExecute ()
            {
                SetupAllowlist(new string[0]);
                StandardHeaderTestExecute(new string[0]);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("A null header allowlist, to ensure that the defaults get applied.")]
        public class P_Whitelist_Null_Uses_Defaults : HeaderTestBase
        {
            protected override void AAExecute ()
            {
                string currentEnv = Config.Environment.ToLower();

                // get the defaults for the instance
                ActiveAuthHttpConfig.PolicyEntry defaultsPolicy =
                    ActiveAuthHttpConfig.GetPolicyEntry("ALL", currentEnv, currentEnv == "xblob" ? "ALL" : HeaderInstance);

                if (defaultsPolicy == null)
                {
                    throw new DidNotExecuteException("Could not find the ALL policy for instance " + HeaderInstance);
                }

                // parse out the headers and store them
                string[] inHeaders = defaultsPolicy.AllowListHeadersIncoming.Split(new char[] { ',', ';' });
                string[] outHeaders = defaultsPolicy.AllowListHeadersOutgoing.Split(new char[] { ',', ';' });

                HeadersAllowlistIn.Clear();
                HeadersAllowlistIn.AddRange(inHeaders);
                HeadersAllowlistOut.Clear();
                HeadersAllowlistOut.AddRange(outHeaders);

                // null out the headers in the policy
                SetSetting(null);

                StandardHeaderTestExecute(inHeaders);
            }
        }

        [TestCase, TestCasePriority(3)]
        [Description("The whitelist will contain N headers. All headers will need to pass through.")]
        [CompoundCase("100", 100)] //Old BugID = 36920, BugDatabase = "Xbox 360 Console Software"
        [CompoundCase("Max", 1099)] //Old BugID = 36920, BugDatabase = "Xbox 360 Console Software"
        public class P_Whitelist_N : HeaderTestBase
        {
            protected override void AAExecute ()
            {
                string[] list = new string[(int) MyValues[0]];

                for (int i = 0; i < list.Length; ++i)
                {
                    string temp = "";
                    int val = i;

                    do
                    {
                        temp += (char) ((int) 'a' + (val % 26));
                        val = val / 26;
                    } while (val > 0);

                    list[i] = temp;
                }

                SetupAllowlist(list);
                StandardHeaderTestExecute(list);
            }
        }

        [TestCase(BugID = 106236), TestCasePriority(2)]
        [Description("The whitelist will contain a duplicate header entry.")]
        public class N_Whitelist_Duplicate : HeaderTestBase
        {
            protected override void AAExecute ()
            {
                SetupAllowlist(new string[] { "non-duplicate", "duplicate", "duplicate", "not-duplicate" });
                StandardHeaderTestExecute(new string[] { "non-duplicate", "duplicate", "not-duplicate" });
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("The whitelist will contain a header that will already be in the proxied request. Will attempting to add it for a request fail?")]
        public class Edge_Whitelist_Contains_Standard_Header : HeaderTestBase
        {
            protected override void AAExecute ()
            {
                SetupAllowlist(new string[] { "content-type", "content-length" });
                StandardHeaderTestExecute(new string[] { "non-duplicate", "duplicate", "not-duplicate" });
            }
        }

        [TestCase, TestCasePriority(3)]
        [Description("The whitelist will contain few headers. We will send N.")]
        [CompoundCase("10", 10)]
        [CompoundCase("100", 100, BugID = 36920, BugDatabase = "Xbox 360 Console Software")]
        [CompoundCase("1000", 1000, BugID = 36920, BugDatabase = "Xbox 360 Console Software")]
        [CompoundCase("2000", 2000, BugID = 36920, BugDatabase = "Xbox 360 Console Software")]
        public class P_Header_Overload : HeaderTestBase
        {
            protected override void AAExecute ()
            {
                SetupAllowlist(RequestHeaders.ToArray());

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    HeaderPolicyKey);

                for (int i = 0; i < (int) MyValues[0]; ++i)
                {
                    string temp = "";
                    int val = i;

                    do
                    {
                        temp += (char) ((int) 'a' + (val % 26));
                        val = val / 26;
                    } while (val > 0);

                    request.OtherHeaders.AddLast(temp + ": 0");
                }

                HttpClient client = new HttpClient(AAGatewayServer);
                SendRequestPassXRLScan(client, request);
                CheckResponseAgainstRequest(client.GetResponse(), request);
            }
        }

        [TestCase/*Old (BugID = 114256)*/, TestCasePriority(1)]
        [Description("The content-type header should pass through for responses.")]
        public class P_Header_ContentType_Response : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = "POST";
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                TestFdReflectorRequest refreq = new TestFdReflectorRequest();
                refreq.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                refreq.ActionValue = TestFdReflectorRequest.Action.ResponseXMLContentType;

                request.SetContentLengthAndBody(refreq.ToArray());

                HttpClient client = new HttpClient(AAGatewayServer);
                client.SendRequest(request);
                HttpClient.Response resp = client.GetResponse();

                // we will check the header
                CheckResponseAgainstRequest(resp, request, false);

                foreach (KeyValuePair<string, string> kvp in resp.Headers)
                {
                    if (kvp.Key.ToLower() == "content-type")
                    {
                        if (kvp.Value.StartsWith("text/xml"))
                        {
                            return;
                        }
                        else
                        {
                            throw new AAGatewayException("Content-type should have been 'text/xml', it was '{0}'", 
                                kvp.Value);
                        }
                    }
                }

                throw new AAGatewayException("Did not find header 'content-type'");
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("The whitelist will contain an internal header, which is not allowed.")]
        public class N_Whitelist_Internal : HeaderTestBase
        {
            protected override void AAExecute ()
            {
                SetupAllowlist(new string[] { XHttpHdr.SUBJECTNAME });
                // the AAGateway should reject this header because it is internal
                // clear our client side list as well
                HeadersAllowlistIn.Clear();
                HeadersAllowlistOut.Clear();
                // if the header makes it through to the reflector, we will fail because
                // our whitelist doesn't contain it anymore
                StandardHeaderTestExecute(new string[] { XHttpHdr.SUBJECTNAME });
            }
        }

        [TestCase, TestCasePriority(1)]
        [Description("The in allowlist will block the header, while the out allow list allows it.  Send it in.")]
        public class NotAllowedIn_AllowedOut_SendIn : HeaderTestBase
        {
            protected override void AAExecute ()
            {
                SetupAllowlist(
                    new string[] { "allowed" }, 
                    new string[] { "allowed", "allowedaut" });
                StandardHeaderTestExecute(new string[] { "allowed", "allowedaut" });
            }
        }

        [TestCase, TestCasePriority(1)]
        [Description("The out allowlist will block the header, while the in allow list allows it.  Send it in.")]
        public class AllowedIn_NotAllowedOut_SendIn : HeaderTestBase
        {
            protected override void AAExecute ()
            {
                SetupAllowlist(
                    new string[] { "allowed", "notallowedout" },
                    new string[] { "allowed" });
                StandardHeaderTestExecute(new string[] { "allowed", "notallowedout" });
            }
        }

        [TestGroup, TestCasePriority(2)]
        [Description("Send the special headers in that require special handling. " +
            "Excludes Content-Length, Content-Type, Host, and User-Agent because these are already included on every request.")]
        public class SpecialHeaders : TestNode
        {

            [TestCase]
            [CompoundCase("{0}", "accept", "text/xml,text/html")]
            [CompoundCase("{0}", "if-modified-since", "Thu, 28 Jul 2011 10:54:00 GMT")]
            [CompoundCase("{0}", "referer", "http://aagatewaytests")]
            // Need to create a separate group for Transfer-Encoding / TE
            //[CompoundCase("{0} - {1}", "transfer-encoding", "chunked")]
            //[CompoundCase("{0} - {1}", "transfer-encoding", "identity")]
            //[CompoundCase("{0} - {1}", "transfer-encoding", "gzip")]
            //[CompoundCase("{0} - {1}", "transfer-encoding", "compress")]
            //[CompoundCase("{0} - {1}", "transfer-encoding", "deflate")]
            [Description("These headers make it through unmodified.")]
            public class Allowed : HeaderTestBase
            {
                protected override void AAExecute ()
                {
                    Dictionary<string, string> dict = new Dictionary<string, string>();
                    dict.Add((string)MyValues[0], (string)MyValues[1]);

                    SetupAllowlist(new string[] { (string)MyValues[0] });
                    StandardHeaderTestExecute(dict.Keys, dict);
                }
            }

            [TestCase]
            [CompoundCase("{0}", "connection", "Keep-alive")]
            [CompoundCase("{0}", "date", "Thu, 28 Jul 2011 10:54:00 GMT")]
            [Description("These headers are dropped by the gateway.")]
            public class Blocked : HeaderTestBase
            {
                protected override void AAExecute ()
                {
                    Dictionary<string, string> dict = new Dictionary<string, string>();
                    dict.Add((string)MyValues[0], (string)MyValues[1]);

                    SetupAllowlist(new string[] { (string)MyValues[0] });

                    HeadersAllowlistIn.Clear();
                    HeadersAllowlistOut.Clear();

                    StandardHeaderTestExecute(dict.Keys, dict);
                }

                protected override void CheckRequestValueAgainstReflectedRequestValue (string name, string requestValue, string reflectedRequestValue)
                {
                    // do nothing, in case the gateway adds either header
                }

                protected override void CheckRequestValueAgainstResponseValue (string name, string requestValue, string responseValue)
                {
                    // do nothing, in case the gateway adds either header
                }
            }

            [TestCase]
            [Description("The expect header can get added to by the server.")]
            public class Expect : HeaderTestBase
            {
                protected string HeaderName = "expect";
                protected string HeaderValue = "Test=false";

                protected override void AAExecute ()
                {
                    Dictionary<string, string> dict = new Dictionary<string, string>();
                    dict.Add(HeaderName, HeaderValue);

                    SetupAllowlist(new string[] { HeaderName });
                    StandardHeaderTestExecute(dict.Keys, dict);
                }

                protected override void CheckRequestValueAgainstReflectedRequestValue (string name, string requestValue, string reflectedRequestValue)
                {
                    CheckValues(name, requestValue, reflectedRequestValue);
                }

                protected override void CheckRequestValueAgainstResponseValue (string name, string requestValue, string responseValue)
                {
                    CheckValues(name, requestValue, responseValue);
                }

                protected void CheckValues (string name, string request, string response)
                {
                    if (name == HeaderName)
                    {
                        string[] vals = response.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                        foreach (string s in vals)
                        {
                            if (HeaderValue == s.Trim())
                            {
                                return;
                            }
                        }

                        throw new AAGatewayException("Did not find the expected value [" + HeaderValue + "] in the " + HeaderName + " header.");
                    }
                    else
                    {
                        base.CheckRequestValueAgainstReflectedRequestValue(name, request, response);
                    }
                }
            }

            [TestCase]
            [Description("Tests the Range header.")]
            [CompoundCase("{0}", "100", null, BugID=73375, BugDatabase="ISS All")]
            [CompoundCase("{0}", "100-200", null, BugID=73375, BugDatabase="ISS All")]
            [CompoundCase("{0}", "bytes=100-200;bytes=300-400", null, BugID=73375, BugDatabase="ISS All")]
            [CompoundCase("{0}", "=100", null, BugID=73375, BugDatabase="ISS All")]
            [CompoundCase("{0}", "=100-200", null, BugID=73375, BugDatabase="ISS All")]
            [CompoundCase("{0}", "bytes=100", null, BugID=73375, BugDatabase="ISS All")]
            [CompoundCase("{0}", "bytes=-", null, BugID=73375, BugDatabase="ISS All")]
            [CompoundCase("{0}", "bytes=200-100", null, BugID=73375, BugDatabase="ISS All")]
            [CompoundCase("{0}", "bytes=100-200,400-300", null, BugID=73375, BugDatabase="ISS All")]
            [CompoundCase("{0}", "bytes=400-300,100-200", null, BugID=73375, BugDatabase="ISS All")]
            [CompoundCase("{0}", "bytes=100-200,300", null, BugID=73375, BugDatabase="ISS All")]
            [CompoundCase("{0}", "bytes=a-b", null, BugID=73375, BugDatabase="ISS All")]
            [CompoundCase("{0}", "bytes=100-quark", null, BugID=73375, BugDatabase="ISS All")]
            [CompoundCase("{0}", "bytes=100-200")]
            [CompoundCase("{0}", "bytes=100-200,", "bytes=100-200")]
            [CompoundCase("{0}", "bytes=100-200,300-400")]
            [CompoundCase("{0}", "bytes=300-400,100-200")]
            [CompoundCase("{0}", "bytes=100-")]
            [CompoundCase("{0}", "bytes=-100")]
            [CompoundCase("{0}", "bytes=100-100")]
            [CompoundCase("{0}", "bytes=100-200,200-300")]
            [CompoundCase("{0}", "bytes=100-200,150-250")]
            [CompoundCase("{0}", "bytes=0-100,100-")]
            [CompoundCase("{0}", "bytes=0-")]
            [CompoundCase("{0}", "cows=100-200")]
            public class Range : HeaderTestBase
            {
                protected string HeaderName = "range";
                protected string HeaderValue;
                protected string ExpectedHeaderValue;

                public override void PreRun ()
                {
                    base.PreRun();

                    HeaderValue = (string)MyValues[0];
                    ExpectedHeaderValue = (MyValues.Length > 1 ? (string)MyValues[1] : HeaderValue);
                }

                protected override void AAExecute ()
                {
                    Dictionary<string, string> dict = new Dictionary<string, string>();
                    dict.Add(HeaderName, HeaderValue);

                    SetupAllowlist(new string[] { HeaderName });

                    StandardHeaderTestExecute(dict.Keys, dict);
                }

                protected override void CheckRequestValueAgainstReflectedRequestValue (string name, string requestValue, string reflectedRequestValue)
                {
                    CheckValues(name, requestValue, reflectedRequestValue);
                }

                protected override void CheckRequestValueAgainstResponseValue (string name, string requestValue, string responseValue)
                {
                    CheckValues(name, requestValue, responseValue);
                }

                protected void CheckValues (string name, string request, string response)
                {
                    if (name == HeaderName)
                    {
                        if (ExpectedHeaderValue == null)
                        {
                            throw new KnownBugException(73375, "TFS: ISS All");
                        }

                        ValueCheck.Test(HeaderName + " value", ExpectedHeaderValue, response);
                    }
                    else
                    {
                        base.CheckRequestValueAgainstReflectedRequestValue(name, request, response);
                    }
                }
            }

        }
    }
}

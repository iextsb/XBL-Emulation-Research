using System;
using System.Collections.Generic;

using ServerTestFramework;
using ServerTestFramework.Utilities;

using AATest;

using xonline.common.protocol;

namespace AAGatewayTests
{
    [TestGroup]
    class Special : TestNode
    {
        [TestCase, TestCasePriority(2)]
        [Description("Sends two posts, one after the other.")]
        public class P_Double_Post : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = "POST";
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                TestFdReflectorRequest refreq = new TestFdReflectorRequest();
                refreq.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                refreq.ActionValue = TestFdReflectorRequest.Action.ResponseWait;
                refreq.Param = 200;

                request.SetContentLengthAndBody(refreq.ToArray());

                HttpClient client = new HttpClient(AAGatewayServer);
                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                // check for Good
                CheckResponseForStatus(response, 200);

                // send again on a new connection
                client = new HttpClient(AAGatewayServer);

                client.SendRequest(request);
                response = client.GetResponse();

                CheckResponseForStatus(response, 200);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("From the datacenter service, send all HTTP error codes. This is to verify that they can be passed through.")]
        [CompoundCase("100 [Continue]", 100)]
        [CompoundCase("101 [Switching Protocols]", 101)]
        [CompoundCase("199 [Not Defined]", 199)]
        [CompoundCase("200 [OK]", 200)]
        [CompoundCase("201 [Created]", 201)]
        [CompoundCase("202 [Accepted]", 202)]
        [CompoundCase("203 [Non-Authoritative Information]", 203)]
        [CompoundCase("204 [No Content]", 204)]
        [CompoundCase("205 [Reset Content]", 205)]
        [CompoundCase("206 [Partial Content]", 206)]
        [CompoundCase("299 [Not Defined]", 299)]
        [CompoundCase("300 [Multiple Choices]", 300)]
        [CompoundCase("301 [Moved Permanently]", 301)]
        [CompoundCase("302 [Found]", 302)]
        [CompoundCase("303 [See Other]", 303)]
        [CompoundCase("304 [Not Modified]", 304)]
        [CompoundCase("305 [Use Proxy]", 305)]
        [CompoundCase("306 [Unused]", 306)]
        [CompoundCase("307 [Temporary Redirect]", 307)]
        [CompoundCase("399 [Not Defined]", 399)]
        [CompoundCase("400 [Bad Request]", 400)]
        [CompoundCase("401 [Unauthorized]", 401)] //Old BugID = 209
        [CompoundCase("402 [Payment Required]", 402)]
        [CompoundCase("403 [Forbidden]", 403)]
        [CompoundCase("404 [Not Found]", 404)]
        [CompoundCase("405 [Method Not Allowed]", 405)]
        [CompoundCase("406 [Not Acceptable]", 406)]
        [CompoundCase("407 [Proxy Authentication Required]", 407)]
        [CompoundCase("408 [Request Timeout]", 408)]
        [CompoundCase("409 [Conflict]", 409)]
        [CompoundCase("410 [Gone]", 410)]
        [CompoundCase("411 [Length Required]", 411)]
        [CompoundCase("412 [Precondition Failed]", 412)]
        [CompoundCase("413 [Request Entity Too Large]", 413)]
        [CompoundCase("414 [Request-URI Too Long]", 414)]
        [CompoundCase("415 [Unsupported Media Type]", 415)]
        [CompoundCase("416 [Requested Range Not Satisfiable]", 416)]
        [CompoundCase("417 [Expectation Failed]", 417)]
        [CompoundCase("499 [Not Defined]", 499)]
        [CompoundCase("500 [Internal Server Error]", 500)]
        [CompoundCase("501 [Not Implemented]", 501)]
        [CompoundCase("502 [Bad Gateway]", 502)]
        [CompoundCase("503 [Service Unavailable]", 503)]
        [CompoundCase("504 [Gateway Timeout]", 504)]
        [CompoundCase("505 [HTTP Version Not Supported]", 505)]
        [CompoundCase("599 [Not Defined]", 599)]
        public class P_HTTP_Error_Codes : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                int Status = (int) MyValues[0];

                HttpClient.Request request = new HttpClient.Request(DefaultHost, 
                    TestFDReflectPath);
                request.Method = "POST";
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                TestFdReflectorRequest refreq = new TestFdReflectorRequest();
                refreq.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                refreq.ActionValue = TestFdReflectorRequest.Action.ReturnStatus;
                refreq.Param = Status;

                request.SetContentLengthAndBody(refreq.ToArray());

                HttpClient client = new HttpClient(AAGatewayServer);
                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                if (Status == 100)
                {
                    // 100 will cause the gateway to wait until it eventually times out
                    CheckResponseForStatus(response, 504);
                }
                else
                {
                    CheckResponseForStatus(response, Status, "Reflector " + Status.ToString());
                }
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Close the socket after sending a long running request.")]
        public class P_Request_Cancel : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = "POST";
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                TestFdReflectorRequest refreq = new TestFdReflectorRequest();
                refreq.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                refreq.ActionValue = TestFdReflectorRequest.Action.ResponseWait;
                refreq.Param = 1000;

                request.SetContentLengthAndBody(refreq.ToArray());

                HttpClient client = new HttpClient(AAGatewayServer);
                SendRequestPassXRLScan(client, request);
                
                // close the socket
                client.Socket.Close();

                CheckForNastyEvents(request);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Close the socket on the FD, see what the gateway does.")]
        public class P_Request_Cancel_FD : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = "POST";
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                TestFdReflectorRequest refreq = new TestFdReflectorRequest();
                refreq.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                refreq.ActionValue = TestFdReflectorRequest.Action.NoResponse;

                request.SetContentLengthAndBody(refreq.ToArray());

                HttpClient client = new HttpClient(AAGatewayServer);
                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckForNastyEvents(request);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Reflector will wait for longer than the timeout of the server.")]
        public class P_Request_Timeout : AAGatewayTestBase
        {
            HttpClient.Response response;
            System.Threading.AutoResetEvent autoResetEvent = new System.Threading.AutoResetEvent(false);

            public override void PreRun ()
            {
                base.PreRun();

                response = null;
                autoResetEvent.Reset();
            }

            protected override void AAExecute ()
            {
                int timeout = xonline.common.config.Config.GetIntSetting("authsg_timeoutInSeconds");
                Global.RO.Debug("Timeout is {0} seconds, sleeping the reflector for {1}", timeout, timeout + 2);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = "POST";
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                TestFdReflectorRequest refreq = new TestFdReflectorRequest();
                refreq.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                refreq.ActionValue = TestFdReflectorRequest.Action.ResponseWait;
                refreq.Param = (timeout + 2) * 1000;

                request.SetContentLengthAndBody(refreq.ToArray());

                HttpClient client = new HttpClient(AAGatewayServer);
                SendRequestPassXRLScan(client, request);
                client.GetResponseAsync(true, GetResp);

                autoResetEvent.WaitOne(refreq.Param + 10000, false);

                CheckResponseForGatewayTimeout(response);
            }

            protected void GetResp (HttpClient.Response resp)
            {
                response = resp;
                autoResetEvent.Set();
            }
        }
    }
}

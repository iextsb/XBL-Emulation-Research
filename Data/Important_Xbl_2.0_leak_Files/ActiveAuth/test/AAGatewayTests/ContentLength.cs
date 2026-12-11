using System;
using System.IO;

using ServerTestFramework;
using ServerTestFramework.Utilities;

using xonline.common.protocol;

namespace AAGatewayTests
{
    [TestGroup]
    [CompoundCase("{0}", "POST")]
    [CompoundCase("{0}", "PUT")]
    class ContentLength: TestNode
    {
        public override void PreRun()
        {
            CreateContextData();
            SetContextData("Verb", MyValues[0]);
        }

        [TestCase, TestCasePriority(1)]
        [Description("The header and the body will match.")]
        [CompoundCase("0 B", 0)]
        [CompoundCase("1 B", 1)]
        [CompoundCase("600 B", 600)]
        [CompoundCase("1 MB", 1024 * 1024)]
        [CompoundCase("2 MB", 2 * 1024 * 1024)]
        [CompoundCase("3 MB", 3 * 1024 * 1024)]
        [CompoundCase("4 MB", 4 * 1024 * 1024)]
        public class P_ContentLength_Matching : AAGatewayTestBase
        {
            protected override void AAExecute()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = (string)GetContextData("Verb");
                // required to pass XRLScan
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                byte[] bits = new byte[(int) MyValues[0]];
                (new Random()).NextBytes(bits);

                // put our request onto the first few bytes
                TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();

                if (bits.Length >= tfd_req.Size())
                {
                    tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                    tfd_req.ActionValue = TestFdReflectorRequest.Action.Reflect;
                    tfd_req.WriteStream(new MemoryStream(bits));
                }

                request.SetContentLengthAndBody(bits);

                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseAgainstRequest(response, request); //these are all valid
            }
        }

        [TestCase, TestCasePriority(1)]
        [Description("The header and the body will match but be too large.  These all expect 413.")]
        [CompoundCase("4 MB + 1", 4 * 1024 * 1024 + 1)]
        [CompoundCase("5 MB", 5 * 1024 * 1024)]
        [CompoundCase("6 MB", 6 * 1024 * 1024)]
        [CompoundCase("7 MB", 7 * 1024 * 1024)]
        [CompoundCase("8 MB", 8 * 1024 * 1024)]
        public class N_ContentLength_Matching : AAGatewayTestBase
        {
            protected override void AAExecute()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = (string)GetContextData("Verb");
                // required to pass XRLScan
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                byte[] bits = new byte[(int) MyValues[0]];
                (new Random()).NextBytes(bits);

                // put our request onto the first few bytes
                TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();

                if (bits.Length >= tfd_req.Size())
                {
                    tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                    tfd_req.ActionValue = TestFdReflectorRequest.Action.Reflect;
                    tfd_req.WriteStream(new MemoryStream(bits));
                }

                request.SetContentLengthAndBody(bits);

                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseForStatus(response, 413); //IIS default config blocks more than 4MB
            }
        }

        [TestCase, TestCasePriority(1)]
        [Description("The response body will be large.")]
        [CompoundCase("0 B", 0)]
        [CompoundCase("1 KB", 1)]
        [CompoundCase("600 KB", 600)]
        [CompoundCase("1 MB", 1024)]
        [CompoundCase("2 MB", 2 * 1024)]
        [CompoundCase("3 MB", 3 * 1024)]
        [CompoundCase("4 MB", 4 * 1024)]
        [CompoundCase("4 MB + 1 KB", 4 * 1024 + 1)]
        [CompoundCase("5 MB", 5 * 1024)]
        [CompoundCase("6 MB", 6 * 1024)]
        [CompoundCase("7 MB", 7 * 1024)]
        [CompoundCase("8 MB", 8 * 1024)]
        public class P_ContentLength_Response : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                int bytes_requested = ((int)MyValues[0]) * 1024;

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = (string)GetContextData("Verb");
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();
                tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                tfd_req.ActionValue = TestFdReflectorRequest.Action.OutputBody;
                tfd_req.Param = bytes_requested;

                request.SetContentLengthAndBody((byte[])tfd_req);

                HttpClient client = new HttpClient(AAGatewayServer);
                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseForStatus(response, 200);
                CheckResponseForContentLength(response, bytes_requested);
            }
        }

        [TestCase, TestCasePriority(2)]
        [Description("Less interesting mismatch, this will work but not pass the body through. " +
            "It may cause the server to process another request though, as the remaining body will still be read in.")]
        public class P_ContentLength_0_Body_100 : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = (string)GetContextData("Verb");
                // required to pass XRLScan
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                request.ContentLength = "0";
                request.Content = new byte[100];
                (new Random()).NextBytes(request.Content);

                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                // we expect nothing back
                request.Content = null;

                CheckResponseAgainstRequest(response, request);

                // Do another request to see if we can
                request.Nullify();
                response = StandardXRLTestExecute(TestFDReflectPath, out request);

                CheckResponseAgainstRequest(response, request);
            }
        }

        [TestCase, TestCasePriority(3)]
        [Description("This is invalid, and should not be seen by the Gateway.")]
        public class N_ContentLength_Neg1_Body_0 : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = (string)GetContextData("Verb");
                // required to pass XRLScan
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                request.ContentLength = "-1";

                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                CheckResponseForBadRequest(response);
            }
        }

        [TestCase, TestCasePriority(3)]
        [Description("The header and the body will not match.")]
        [CompoundCase("L 11B B 10B", 11, 10)]
        [CompoundCase("L 1MB B 1B", 1024 * 1024, 1)]
        [CompoundCase("L 8MB B 1B", 8000000, 1)]
        public class N_ContentLength_Missing_Body : AAGatewayTestBase
        {
            protected override void AAExecute ()
            {
                HttpClient client = new HttpClient(AAGatewayServer);

                HttpClient.Request request = new HttpClient.Request(DefaultHost,
                    TestFDReflectPath);
                request.Method = (string)GetContextData("Verb");
                // required to pass XRLScan
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                int content_length = (int)(MyValues[0]);
                request.ContentLength = content_length.ToString();
                request.Content = new byte[(int) (MyValues[1])];
                (new Random()).NextBytes(request.Content);

                // put our request onto the first few bytes
                TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();

                if (request.Content.Length >= tfd_req.Size())
                {
                    tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                    tfd_req.ActionValue = TestFdReflectorRequest.Action.Reflect;
                    tfd_req.WriteStream(new MemoryStream(request.Content));
                }

                SendRequestPassXRLScan(client, request);
                HttpClient.Response response = client.GetResponse();

                if (content_length > (4 * 1024 * 1024))
                {
                    // More than 4MB == broke
                    CheckResponseForStatus(response, 413);
                }
                else
                {
                    CheckResponseForClientTimeout(response);
                }
            }
        }
    }
}

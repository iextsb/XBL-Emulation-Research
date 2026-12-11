using System;
using System.Net;
using System.Net.Cache;
using System.Net.Sockets;

using ServerTestFramework;
using ServerTestFramework.LiveService.XSTS;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;

using AAGatewayTests;

using xonline.common.protocol;

#pragma warning disable 420 //a reference to a volatile field will not be treated as volatile

namespace PirateSGTest
{
    [TestGroup]
    public partial class SharedStressTests : TestNode
    {
        public const int MaxAsyncRequests=25000; //each generally consumes 1 port on the client, if we get much more than this we'll run out of ports
        public volatile static int AsyncRequestsInProgress=0;

        public const string StressVariantBasePath = "/testfd/Reflect/authsg/stress/variant";
        public const int StressVariantCount = 100;

        public static string GetStressVariantPath ()
        {
            return StressVariantBasePath + RandomEx.GlobalRandGen.Next(StressVariantCount).ToString();
        }

        [StressTest(TargetTPS = 0)]
        public class Evil_Headers_2000 : TestNode
        {
            private byte[] requestWith2000Headers = null;

            public override void PreRun ()
            {
                HttpClient.Request request = new HttpClient.Request(
                    AAGatewayTestBase.DefaultHost, AAGatewayTestBase.TestFDReflectPath);

                for (int i = 0; i < 2000; ++i)
                {
                    request.OtherHeaders.AddLast(String.Format("Header{0}: 0", i));
                }

                requestWith2000Headers = request.ToBytes();
            }


            public override void Run()
            {
                HttpClient client = new HttpClient(AAGatewayTestBase.AAGatewayServer);
                client.SendRequest(requestWith2000Headers);

                HttpClient.Response response = client.GetResponse();
                VerifyResponseCode(response, 200);

                if (!CheckResponseAgainstURL(response, AAGatewayTestBase.TestFDReflectPath))
                {
                    throw new UnexpectedTestResultException();
                }
            }
        }

        [StressTest(TargetTPS = 0.001f)]
        public class Reload : TestNode
        {
            public override void Run()
            {
                AAGatewayTestBase.ReloadWithFail();
            }
        }

        [StressTest(TargetTPS = 10)]
        public class Varied_URL : TestNode
        {
            public override void Run()
            {
                HttpClient client = new HttpClient(AAGatewayTestBase.AAGatewayServer);
                HttpClient.Request request = new HttpClient.Request(
                    AAGatewayTestBase.DefaultHost, GetStressVariantPath());

                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();
                VerifyResponseCode(response, 200);
                if (!CheckResponseAgainstURL(response, request.URI))
                {
                    throw new UnexpectedTestResultException();
                }
            }
        }

        [StressTest(TargetTPS=0)]
        [Description("Reflector will wait for longer than the timeout of the server.")]
        public class Request_Timeout : TestNode
        {
            protected static int timeout = 0;

            public override void OneTimeSetup()
            {
                timeout = xonline.common.config.Config.GetIntSetting("authsg_timeoutInSeconds");
                Global.RO.Debug("Timeout is {0} seconds, sleeping the reflector for {1}", timeout, timeout + 2);
            }

            public override void Run()
            {
                HttpClient.Request request = new HttpClient.Request(
                    AAGatewayTestBase.DefaultHost,
                    AAGatewayTestBase.TestFDReflectPath);
                request.Method = "POST";
                request.OtherHeaders.AddLast("Content-Type: text/xml");

                TestFdReflectorRequest refreq = new TestFdReflectorRequest();
                refreq.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                refreq.ActionValue = TestFdReflectorRequest.Action.ResponseWait;
                refreq.Param = (timeout + 2) * 1000;

                request.SetContentLengthAndBody(refreq.ToArray());

                HttpClient client = new HttpClient(AAGatewayTestBase.AAGatewayServer);
                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();

                AAGatewayTestBase.CheckResponseForGatewayTimeout(response);
            }
        }

        [StressTest(TargetTPS=1)]
        [Description("Make a request through the AuthSG with an XSTS Token")]
        public class Request_XSTSToken : TestNode
        {
            public override void Run()
            {
                CachedTicket ct = SharedStressTests.GetCachedPassportTicket(TicketCache.Xsts);

                if (ct == null || ct.Ticket == null)
                {
                    throw new DidNotExecuteException("Could not retrieve a cached ticket.");
                }

                HttpClient client = new HttpClient(AAGatewayTestBase.AAGatewayServer);
                HttpClient.Request request = new HttpClient.Request(
                    AAGatewayTestBase.DefaultHost, GetStressVariantPath());

                request.OtherHeaders.AddLast("Authorization: XBL2.0 x=" + ct.Ticket);

                client.SendRequest(request);
                HttpClient.Response response = client.GetResponse();
                VerifyResponseCode(response, 200);
                if (!CheckResponseAgainstURL(response, request.URI))
                {
                    throw new UnexpectedTestResultException("Expected requsest to succeed.");
                }
            }
        }

        [StressTest(TargetTPS = 1)]
        [Description("Make a request through the AuthSG with an XSTS Token and SSL")]
        public class Request_XSTSToken_SSL : TestNode
        {
            public override void Run ()
            {
                CachedTicket ct = SharedStressTests.GetCachedPassportTicket(TicketCache.Xsts);

                if (ct == null || ct.Ticket == null)
                {
                    throw new DidNotExecuteException("Could not retrieve a cached ticket.");
                }

                // put info into C#'s requester
                string requestString = "https://" + SharedSetup.SSLHost + ":" + SharedSetup.SSLPort +
                    GetStressVariantPath();
                HttpWebRequest netreq = (HttpWebRequest)WebRequest.Create(requestString);
                netreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
                netreq.UserAgent = "STFLive.NET/0.1";
                netreq.KeepAlive = false;
                netreq.Headers.Add("Authorization: XBL2.0 x=" + ct.Ticket);

                // add testfd request data
                netreq.Method = "POST";
                netreq.ContentType = "text/xml";

                TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();
                tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                tfd_req.ActionValue = TestFdReflectorRequest.Action.Reflect;

                byte[] postData = tfd_req.ToArray();
                netreq.ContentLength = postData.Length;

                using (System.IO.Stream stream = netreq.GetRequestStream())
                {
                    stream.Write(postData, 0, postData.Length);
                }

                //try the request
                using (WebResponse netresp = netreq.GetResponse())
                {
                    // do nothing
                }
            }
        }

        [StressTest, Description("Add 20 random headers to the request.")]
        public class TwentyRandomHeaders: TestNode
        {
            public override void Run()
            {
                //send
                HttpClient client=new HttpClient(AAGatewayTestBase.AAGatewayServer);
                HttpClient.Request request=new HttpClient.Request(AAGatewayTestBase.DefaultHost, AAGatewayTestBase.TestFDReflectPath);
                request.Method="POST";
                request.OtherHeaders.AddLast("Content-Type: text/xml"); //xrlscan will block it without this

                for (int i=0; i<20; ++i)
                {
                    string headerName="X"+ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomAlphaNumericString(10, 50);
                    string headerValue=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomAlphaNumericString(3, 7);
                    request.OtherHeaders.AddLast(headerName+": "+headerValue);
                }

                TestFdReflectorRequest refreq=new TestFdReflectorRequest();
                refreq.CallerValue=TestFdReflectorRequest.Caller.AuthSG;
                refreq.ActionValue=TestFdReflectorRequest.Action.ResponseWait;
                refreq.Param=0;

                request.SetContentLengthAndBody(refreq.ToArray());
                client.SendRequest(request);

                //receieve
                HttpClient.Response response=client.GetResponse();
                VerifyResponseCode(response, 200);
            }
        }

        [StressTest, Description("Send a POST request for 0 bytes.")]
        public class Post0Bytes: TestNode
        {
            public override void Run()
            {
                //send
                HttpClient client=new HttpClient(AAGatewayTestBase.AAGatewayServer);
                HttpClient.Request request=new HttpClient.Request(AAGatewayTestBase.DefaultHost, AAGatewayTestBase.TestFDReflectPath);
                request.Method="POST";
                request.OtherHeaders.AddLast("Content-Type: text/xml"); //xrlscan will block it without this

                request.SetContentLengthAndBody(new byte[0]);
                client.SendRequest(request);

                //receieve
                HttpClient.Response response=client.GetResponse();
                VerifyResponseCode(response, 200);
            }
        }

        [StressTest]
        [CompoundCase("{0}{1}ms", "POST", 0)]
        [CompoundCase("{0}{1}ms", "POST", 1000)]
        [CompoundCase("{0}{1}ms", "POST", 10000)]
        [CompoundCase("{0}{1}ms", "POST", 100000)]
        [CompoundCase("{0}{1}ms", "GET", 0)]
        [CompoundCase("{0}{1}ms", "GET", 1000)]
        [CompoundCase("{0}{1}ms", "GET", 10000)]
        [CompoundCase("{0}{1}ms", "GET", 100000)]
        [Description("This is an async stress test that instructs the remote server (testfd in this case) behind the authsg to sleep for some amount of time before responding.")]
        public class AsyncServerDelay: AsyncStressTestNode
        {
            class AsyncData
            {
                public AsyncStressTracking Tracker;
                public HttpClient Client;
                public System.DateTime SendTime;
                public int ExpectedServerCode;
            };

            public override void Begin(AsyncStressTracking tracker)
            {
                if (AsyncRequestsInProgress>MaxAsyncRequests)
                {
                    End(new DidNotExecuteException("Too many requests in progress."), tracker);
                    return;
                }

                //setup and send request
                string verb=(string)MyValues[0];
                int serverSleepInMs=(int)MyValues[1];

                HttpClient client=new HttpClient(AAGatewayTestBase.AAGatewayServer);
                HttpClient.Request request=new HttpClient.Request(AAGatewayTestBase.DefaultHost, AAGatewayTestBase.TestFDReflectPath);
                request.Method=verb;
                if (verb=="POST" || verb=="PUT")
                {
                    request.OtherHeaders.AddLast("Content-Type: text/xml"); //xrlscan will block it without this
                }

                TestFdReflectorRequest refreq=new TestFdReflectorRequest();
                refreq.CallerValue=TestFdReflectorRequest.Caller.AuthSG;
                refreq.ActionValue=TestFdReflectorRequest.Action.ResponseWait;
                refreq.Param=serverSleepInMs;

                request.SetContentLengthAndBody(refreq.ToArray());
                client.SendRequest(request);

                //setup callback for async completion
                AsyncData ad=new AsyncData();
                ad.Tracker=tracker;
                ad.Client=client;
                ad.SendTime=System.DateTime.UtcNow;
                if (serverSleepInMs<60000)
                {
                    ad.ExpectedServerCode=200;
                }
                else
                {
                    ad.ExpectedServerCode=504;
                }
                client.BeginGetResponse(HandleResponse, ad);
                System.Threading.Interlocked.Increment(ref AsyncRequestsInProgress);
            }

            public void HandleResponse(IAsyncResult iar)
            {
                System.Threading.Interlocked.Decrement(ref AsyncRequestsInProgress);

                AsyncData ad=(AsyncData)iar.AsyncState;
                try
                {
                    HttpClient.Response response=ad.Client.EndGetResponse(iar);

                    if (response==null)
                    {
                        End(new UnexpectedTestResultException("Server returned no response after "+(System.DateTime.UtcNow-ad.SendTime).TotalMilliseconds+"ms"), ad.Tracker);
                        return;
                    }

                    if (response.Status!=ad.ExpectedServerCode)
                    {
                        End(new UnexpectedTestResultException("Expected "+ad.ExpectedServerCode+", but server returned: "+response.Status+" "+response.Reason+", after "+(System.DateTime.UtcNow-ad.SendTime).TotalMilliseconds+"ms"), ad.Tracker);
                        return;
                    }
                }
                catch (System.Exception e)
                {
                    End(e, ad.Tracker);
                    return;
                }

                End(ad.Tracker);
            }
        }

        [StressTest]
        [CompoundCase("{0}{1}ms", "POST", 0)]
        [CompoundCase("{0}{1}ms", "POST", 1000)]
        [CompoundCase("{0}{1}ms", "POST", 10000)]
        [CompoundCase("{0}{1}ms", "POST", 100000)]
        [CompoundCase("{0}{1}ms", "GET", 0)]
        [CompoundCase("{0}{1}ms", "GET", 1000)]
        [CompoundCase("{0}{1}ms", "GET", 10000)]
        [CompoundCase("{0}{1}ms", "GET", 100000)]
        [Description("This is an async stress test where the client sends part of the request, sleeps a while, then sends the request of the request.")]
        public class AsyncClientDelay: AsyncStressTestNode
        {
            class RequestState
            {
                public AsyncStressTestNode Test;
                public AsyncStressTracking Tracker;
                public HttpClient Client;
                public byte []LastByteToSend;
                public System.DateTime TimeAfterWhichToSendTheLastByte;
                public System.DateTime SendTime;
                public int ExpectedServerCode;
            }

            static TimedQueue<RequestState> clientsInProcess=new TimedQueue<RequestState>();
            static int WorkerThreadCount=System.Environment.ProcessorCount/2;
            volatile static int threadsRunning=0;
            volatile static bool isRunning=false;

            static object setupLock=new object();

            public override void PreRun()
            {
                //create threads
                lock (setupLock)
                {
                    if (isRunning)
                    {
                        return;
                    }

                    isRunning=true;
                }

                threadsRunning=WorkerThreadCount;
                Global.RO.Debug("Creating "+WorkerThreadCount+" threads for AsyncClientDelay stress.");
                for (int i=0; i<WorkerThreadCount; ++i)
                {
                    ThreadMaker.CreateThread(WorkerThreadProc).Start();
                }
            }

            public override void PostRun()
            {
                //tell threads to end, then wait for them to end
                lock (setupLock)
                {
                    if (!isRunning)
                    {
                        return;
                    }

                    isRunning=false;
                }

                Global.RO.Debug("Waiting on AsyncClientDelay stress threads to end...");
                while (threadsRunning>0)
                {
                    System.Threading.Thread.Sleep(100);
                }
                Global.RO.Debug("All AsyncClientDelay async receiving stress threads ended.");
            }

            static void WorkerThreadProc()
            {
                while (isRunning || clientsInProcess.Count>0)
                {
                    RequestState t=clientsInProcess.PopFront();
                    if (t==null)
                    {
                        System.Threading.Thread.Sleep(100);
                        continue;
                    }

                    bool finishedSend=false;
                    System.Exception err=WorkerThreadProc_ProcessClient(t, ref finishedSend);

                    if (err!=null)
                    {
                        System.Threading.Interlocked.Decrement(ref AsyncRequestsInProgress);
                        t.Test.End(err, t.Tracker);
                    }
                    else if (finishedSend)
                    {
                        System.Threading.Interlocked.Decrement(ref AsyncRequestsInProgress);
                        t.Test.End(t.Tracker);
                    }
                    else
                    {
                        clientsInProcess.PushBack(t);
                    }
                }

                System.Threading.Interlocked.Decrement(ref threadsRunning);
            }

            static System.Exception WorkerThreadProc_ProcessClient(RequestState t, ref bool finishedSend)
            {
                try
                {
                    if (System.DateTime.UtcNow<t.TimeAfterWhichToSendTheLastByte)
                    {
                        finishedSend=false;
                        return null;
                    }

                    //send the last byte
                    t.Client.Socket.Send(t.LastByteToSend);

                    //set callback for async completion
                    t.Client.BeginGetResponse(HandleResponse, t);
                    finishedSend=true;
                    return null;
                }
                catch (System.Exception e)
                {
                    finishedSend=true;
                    return e;
                }
            }

            public static void HandleResponse(IAsyncResult iar)
            {
                System.Threading.Interlocked.Decrement(ref AsyncRequestsInProgress);

                RequestState t=(RequestState)iar.AsyncState;
                try
                {
                    HttpClient.Response response=t.Client.EndGetResponse(iar);

                    if (response==null)
                    {
                        t.Test.End(new UnexpectedTestResultException("Server returned no response after "+(System.DateTime.UtcNow-t.SendTime).TotalMilliseconds+"ms"), t.Tracker);
                        return;
                    }

                    if (response.Status!=t.ExpectedServerCode)
                    {
                        t.Test.End(new UnexpectedTestResultException("Expected "+t.ExpectedServerCode+", but server returned: "+response.Status+" "+response.Reason+", after "+(System.DateTime.UtcNow-t.SendTime).TotalMilliseconds+"ms"), t.Tracker);
                        return;
                    }
                }
                catch (System.Exception e)
                {
                    t.Test.End(e, t.Tracker);
                    return;
                }

                t.Test.End(t.Tracker);
            }

            public override void Begin(AsyncStressTracking tracker)
            {
                if (AsyncRequestsInProgress>MaxAsyncRequests)
                {
                    End(new DidNotExecuteException("Too many requests in progress."), tracker);
                    return;
                }

                //setup and prepare request
                string verb=(string)MyValues[0];
                int clientSleepInMs=(int)MyValues[1];

                HttpClient client=new HttpClient(AAGatewayTestBase.AAGatewayServer);
                HttpClient.Request request=new HttpClient.Request(AAGatewayTestBase.DefaultHost, AAGatewayTestBase.TestFDReflectPath);
                request.Method=verb;
                if (verb=="POST" || verb=="PUT")
                {
                    request.OtherHeaders.AddLast("Content-Type: text/xml"); //xrlscan will block it without this
                }

                TestFdReflectorRequest refreq=new TestFdReflectorRequest();
                refreq.CallerValue=TestFdReflectorRequest.Caller.AuthSG;
                refreq.ActionValue=TestFdReflectorRequest.Action.ResponseWait;
                refreq.Param=0; //server sleep time in ms

                request.SetContentLengthAndBody(refreq.ToArray());

                //break the request up into parts
                byte []reqbytes=request.ToBytes();
                uint part0Len=(uint)reqbytes.Length-1;
                uint part1Len=(uint)1;
                byte []part0=new byte[part0Len];
                byte []part1=new byte[part1Len];
                Array.Copy(reqbytes, 0, part0, 0, part0Len);
                Array.Copy(reqbytes, part0Len, part1, 0, part1Len);

                //disable the nagle algorithm, to guarentee that both halves of the request go out in different packets
                client.Socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.NoDelay, true);

                //send the first part of the request (all but 1 byte)
                client.Connect();
                client.Socket.Send(part0);

                //queue the last byte to be sent later
                RequestState state=new RequestState();
                state.Test=this;
                state.Tracker=tracker;
                state.Client=client;
                state.LastByteToSend=part1;
                state.TimeAfterWhichToSendTheLastByte=System.DateTime.UtcNow+new System.TimeSpan(0, 0, 0, 0, clientSleepInMs);
                state.SendTime=System.DateTime.UtcNow;
                if (clientSleepInMs<60000)
                {
                    state.ExpectedServerCode=200;
                }
                else
                {
                    state.ExpectedServerCode=408;
                }
                clientsInProcess.PushBack(state);
                System.Threading.Interlocked.Increment(ref AsyncRequestsInProgress);
            }
        }

        [StressTest]
        [CompoundCase("{0} wait", "POST", false)]
        [CompoundCase("{0} wait", "GET", false)]
        [CompoundCase("{0} close", "POST", true)]
        [CompoundCase("{0} close ", "GET", true)]
        [Description("This is an async stress test where the client sends part of the request but never sends the rest of the request.  Server should return 408.  In one set we just close the socket immediately.")]
        public class AsyncClientNeverSendsLastByte: AsyncStressTestNode
        {
            class AsyncData
            {
                public AsyncStressTracking Tracker;
                public HttpClient Client;
                public System.DateTime SendTime;
            };

            public override void Begin(AsyncStressTracking tracker)
            {
                if (AsyncRequestsInProgress>MaxAsyncRequests)
                {
                    End(new DidNotExecuteException("Too many requests in progress."), tracker);
                    return;
                }

                //setup and build request
                string verb=(string)MyValues[0];

                HttpClient client=new HttpClient(AAGatewayTestBase.AAGatewayServer);
                HttpClient.Request request=new HttpClient.Request(AAGatewayTestBase.DefaultHost, AAGatewayTestBase.TestFDReflectPath);
                request.Method=verb;
                if (verb=="POST" || verb=="PUT")
                {
                    request.OtherHeaders.AddLast("Content-Type: text/xml"); //xrlscan will block it without this
                }

                TestFdReflectorRequest refreq=new TestFdReflectorRequest();
                refreq.CallerValue=TestFdReflectorRequest.Caller.AuthSG;
                refreq.ActionValue=TestFdReflectorRequest.Action.ResponseWait;
                refreq.Param=0;

                request.SetContentLengthAndBody(refreq.ToArray());

                //break the request up into parts
                byte []reqbytes=request.ToBytes();
                uint part0Len=(uint)reqbytes.Length-1;
                uint part1Len=(uint)1;
                byte []part0=new byte[part0Len];
                byte []part1=new byte[part1Len];
                Array.Copy(reqbytes, 0, part0, 0, part0Len);
                Array.Copy(reqbytes, part0Len, part1, 0, part1Len);

                //disable the nagle algorithm, to guarentee that both halves of the request go out in different packets
                client.Socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.NoDelay, true);

                //send the first part of the request (all but 1 byte)
                client.Connect();
                client.Socket.Send(part0);

                //decide whether to close the socket and call it done
                bool closeSocketAndEnd=(bool)MyValues[1];
                if (closeSocketAndEnd)
                {
                    client.Socket.Close();
                    End(tracker);
                    return;
                }

                //setup callback for async completion
                AsyncData ad=new AsyncData();
                ad.Tracker=tracker;
                ad.Client=client;
                ad.SendTime=System.DateTime.UtcNow;
                client.BeginGetResponse(HandleResponse, ad);
                System.Threading.Interlocked.Increment(ref AsyncRequestsInProgress);
            }

            public void HandleResponse(IAsyncResult iar)
            {
                System.Threading.Interlocked.Decrement(ref AsyncRequestsInProgress);

                AsyncData ad=(AsyncData)iar.AsyncState;
                try
                {
                    HttpClient.Response response=ad.Client.EndGetResponse(iar);
                    if (response==null)
                    {
                        End(new UnexpectedTestResultException("Server returned no response after "+(System.DateTime.UtcNow-ad.SendTime).TotalMilliseconds+"ms"), ad.Tracker);
                        return;
                    }

                    if (response.Status!=408)
                    {
                        End(new UnexpectedTestResultException("Expected 408, but server returned: "+response.Status+" "+response.Reason+", after "+(System.DateTime.UtcNow-ad.SendTime).TotalMilliseconds+"ms"), ad.Tracker);
                        return;
                    }
                }
                catch (System.Exception e)
                {
                    End(e, ad.Tracker);
                    return;
                }

                End(ad.Tracker);
            }
        }

        // -- WORK IN PROGRESS BELOW -- NEEDS CLEANED UP STILL --
        
        
        
        
        
        
        
        public class TempCopiedFromPolicyEnforcementTests
        {
            public static System.Security.Cryptography.X509Certificates.X509Certificate2 XstsSigningCertificate
            {
                get
                {
                    if (_xstsSigningCertificate==null)
                    {
                        _xstsSigningCertificate=ServerTestFramework.LiveService.XSTS.XstsUtil.GetXstsSigningCertificate();
                    }

                    return _xstsSigningCertificate;
                }
            }

            public static void ClearCaches()
            {
                _xstsSigningCertificate=null;
            }

            private static System.Security.Cryptography.X509Certificates.X509Certificate2 _xstsSigningCertificate=null;

            // --

            public static ServerTestFramework.LiveService.XSTS.XSTSSaml2Token CreateDefaultSaml2Token()
            {
                ServerTestFramework.LiveService.XSTS.XSTSSaml2Token generatedToken=new ServerTestFramework.LiveService.XSTS.XSTSSaml2Token(TempCopiedFromPolicyEnforcementTests.XstsSigningCertificate);
                generatedToken.Assertion.Conditions.AudienceRestrictions.Clear();
                generatedToken.Assertion.Conditions.AudienceRestrictions.Add(new Microsoft.IdentityModel.Tokens.Saml2.Saml2AudienceRestriction(new System.Uri("http://testfdxsts")));
                return generatedToken;
            }
        };

        //default/xbl20 b_ssl must be set to 0
        [StressTest, Description("Send a POST request for a URL that's using hostname routing.")]
        [CompoundCase("StaticURL", false)]
        [CompoundCase("ChangingURL", true)]
        public class PostUsingHostRouting: TestNode
        {
            public const string TestFDRoutingHost = "testfd.xboxlive.test";

            public override void PreRun()
            {
                //TODO: Make this play nicer... check if it's already ther... don't delete.. etc...
                //add or update the multisetting for routing for testfd
                StaticNpdb.ExecuteNonQuery("delete from t_multisetting_overrides where vc_multisetting='authsg_hostNameMappings' and vc_value like '"+TestFDRoutingHost+"%'");
                string testFdVipIp=Global.XEnv.GetVirtualInterface("testfd").ToString();
                string settingValue=TestFDRoutingHost+","+testFdVipIp;
                StaticNpdb.ExecuteNonQuery("insert into t_multisetting_overrides (vc_environment, vc_component, i_site_id, vc_server, vc_multisetting, vc_value) values ('"+Global.XEnv.GetEnv()+"', 'ALL', -1, 'ALL', 'authsg_hostNameMappings', '"+settingValue+"')");

                AAGatewayTestBase.ConfigCacheRefresh();
            }

            public override void Run()
            {
                bool useVaryingUrl=(bool)MyValues[0];

                HttpClient client = new HttpClient(AAGatewayTestBase.AAGatewayServer);

                HttpClient.Request request=new HttpClient.Request(TestFDRoutingHost, AAGatewayTestBase.TestFDReflectNoAuthSgPath);
                if (useVaryingUrl)
                {
                    request.URI+="/"+ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomAlphaNumericString(10, 20);
                }

                request.Method="POST";
                request.OtherHeaders.AddLast("Content-Type: text/xml"); //required for a POST to pass XRLScan

                //need this to get past aamodule
                string stsToken=TempCopiedFromPolicyEnforcementTests.CreateDefaultSaml2Token().ToString();
                request.OtherHeaders.AddLast("Authorization: XBL2.0 x="+stsToken);

                //
                TestFdReflectorRequest tfd_req=new TestFdReflectorRequest();

                tfd_req.CallerValue=TestFdReflectorRequest.Caller.AuthSG;
                tfd_req.ActionValue=TestFdReflectorRequest.Action.ReturnStatusAndResponseBody;
                tfd_req.Param=200;

                request.SetContentLengthAndBody(tfd_req.ToArray());

                client.SendRequest(request);
                HttpClient.Response response=client.GetResponse();

                ValueCheck.Test("HTTP Response status code", 200, response.Status);
                ValueCheck.Test("HTTP Response status reason", "Reflector 200", response.Reason);
                ValueCheck.Test("HTTP Response body", "Special TestFD Response Body", response.ContentString);
            }
        }

        //default/xbl20 b_ssl must be set to 0
        [StressTest]
        public class ClobberSlsWithRandomnessNewTokens: TestNode
        {
            public override void Run()
            {
                HttpClient client = new HttpClient(AAGatewayTestBase.AAGatewayServer);

                HttpClient.Request request=new HttpClient.Request("services.xboxlive.com", "/users/xuid("+ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomAlphaNumericString(10, 20)+")/beacons/titles");

                request.Method="PUT";
                request.OtherHeaders.AddLast("Content-Type: text/xml"); //required to pass XRLScan

                //need this to get past aamodule
                string stsToken=TempCopiedFromPolicyEnforcementTests.CreateDefaultSaml2Token().ToString();
                request.OtherHeaders.AddLast("Authorization: XBL2.0 x="+stsToken);

                //
                request.SetContentLengthAndBody("Sorry if this kills your service.");
                client.SendRequest(request);
            }
        }

        //default/xbl20 b_ssl must be set to 0
        [StressTest]
        public class ClobberSlsWithRandomnessReuseTokens: TestNode
        {
            static string stsToken;

            public override void PreRun()
            {
                stsToken=TempCopiedFromPolicyEnforcementTests.CreateDefaultSaml2Token().ToString();
            }

            public override void Run()
            {
                HttpClient client = new HttpClient(AAGatewayTestBase.AAGatewayServer);

                HttpClient.Request request=new HttpClient.Request("services.xboxlive.com", "/users/xuid("+ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomAlphaNumericString(10, 20)+")/beacons/titles");

                request.Method="PUT";
                request.OtherHeaders.AddLast("Content-Type: text/xml"); //required to pass XRLScan

                //need this to get past aamodule
                request.OtherHeaders.AddLast("Authorization: XBL2.0 x="+stsToken);

                //
                request.SetContentLengthAndBody("Sorry if this kills your service.");
                client.SendRequest(request);
            }
        }

    } //class SharedStressTests
}

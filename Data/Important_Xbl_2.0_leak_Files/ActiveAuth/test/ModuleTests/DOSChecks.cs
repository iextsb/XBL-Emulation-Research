using System;
using System.Data.SqlClient;
using System.Net;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Net.Cache;
using System.Text;

using ServerTestFramework;
using ServerTestFramework.Runner;
using ServerTestFramework.Utilities;
using ServerTestFramework.Utilities.AsyncUtils;
using ServerTestFramework.LiveService.Auth;

using AATest;

namespace PirateSGTest
{
    [TestGroup, TestFrequency("Regression"), Owner("JohnMcP")]
    public class DOSChecks: ActiveAuthTestBaseGroup
    {
        [TestGroupSetup]
        public static void Setup ()
        {
            AntiDosSettingUtils.SaveInitial();
        }

        [TestGroupTearDown]
        public static void Teardown ()
        {
            AntiDosSettingUtils.RevertToInitial();
        }

        /*//TODO: populate these dynamically based on the environment
        public static string RelayAddress="10.198.102.210"; //client 17 has the relay
        public static ushort RelayPort=30345;               //port 30345 relays to xeaasgiis001.

        // --

        //
        [TestCase, Description("Makes a couple hundred quick requests on a site with no dos protection and then verifies that a request succeeds")]
        public class NoDos: ActiveAuthTestBase
        {
            //sends out a request, but never checks on it
            public static void SimpleRequestMaker(uint num, object request)
            {
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                http.SendRequest((HttpClient.Request)request);
            }

            protected override void Execute()
            {
                //do 200, 10ms apart
                HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_DOS["NODOS"]);
                ParallelRunner.Run(SimpleRequestMaker, 200, 40, req, 10);

                //check 1
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                http.SendRequest(req);
                ResponseVerification.CheckResponse(http.GetResponse(), 200, true);

                ResultCode = TEST_RESULTS.PASSED;
            }
        };

        //
        [TestCase, AsyncGroup(0), Description("Verifies that a simple request through the relay works.")]
        public class RelayTest: ActiveAuthTestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(RelayAddress,RelayPort);
                HttpClient.Request req=new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(),TESTURI_DOS["NOAUTH"]);

                //send request
                http.SendRequest(req);
                HttpClient.Response res=http.GetResponse();
                if (res.Status!=200) throw new UnexpectedTestResultException("Response was not 200, was "+res.Status);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //
        [TestCase, AsyncGroup(0), Description("Run stress over DoS threshold using a relay while running stress under the threshold locally.")]
        public class LocalStressAndRelayDoS: ActiveAuthTestBase
        {
            //locally run stress case (this will stop the scheduler at a certain point)
            public class StressTestMe: StressTestBase
            {
                protected override void Execute()
                {
                    //run control
                    if (endingMode)
                    {
                        ResultCode=TEST_RESULTS.NOT_EXECUTED;

                        if ((DateTime.Now - endModeStartDate)>new TimeSpan(0,0,5))
                        {
                            Global.RO.Debug("Stopping stress scheduler...");
                            scheduler.Stop();
                        }

                        return;
                    }

                    if (numMeRequests>100) //10s of time at 10tps
                    {
                        Global.RO.Debug("Waiting 5s for remaining requests to finish up.");
                        endingMode=true;
                        endModeStartDate=DateTime.Now;
                    }

                    //
                    System.Threading.Interlocked.Increment(ref numMeRequests);
                    HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(),ActiveAuthHttpConfig.GetServerPort());
                    HttpClient.Request req=new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(),TESTURI_DOS["NOAUTH"]);

                    //send request
                    http.SendRequest(req);
                    HttpClient.Response res=http.GetResponse();
                    if (res==null) throw new UnexpectedTestResultException("No response(me).");
                    if (res.Status!=200) throw new UnexpectedTestResultException("Response(me) was not 200, was "+res.Status);

                    System.Threading.Interlocked.Increment(ref numMeSuccesses);
                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

            //relay stress case
            public class StressTestRelay: StressTestBase
            {
                protected override void Execute()
                {
                    if (endingMode)
                    {
                        ResultCode=TEST_RESULTS.NOT_EXECUTED;
                        return;
                    }

                    System.Threading.Interlocked.Increment(ref numRelayRequests);

                    HttpClient http=new HttpClient(RelayAddress,RelayPort);
                    HttpClient.Request req=new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(),TESTURI_DOS["NOAUTH"]);

                    //setup post data
                    req.Method="POST";
                    req.SetContentLengthAndBody(Reflector.CreateReflectorRequestBody(Reflector.RequestParameters.ResponseWait,(byte)(10))); //1s
                    req.OtherHeaders.AddLast("Content-Type: text/xml");

                    //send request
                    try
                    {
                        http.SendRequest(req);
                    }
                    catch
                    {
                        System.Threading.Interlocked.Increment(ref numRelaySendErrors);
                        throw;
                    }

                    HttpClient.Response res=http.GetResponse();
                    if (res.Status!=200) throw new UnexpectedTestResultException("Response(relay) was not 200, was "+res.Status);

                    System.Threading.Interlocked.Increment(ref numRelaySuccesses);
                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

            //stuff shared by all threads
            protected static StressSchedulerTPS scheduler;
            protected static int numMeRequests=0;
            protected static int numMeSuccesses=0;
            protected static int numRelayRequests=0;
            protected static int numRelaySuccesses=0;
            protected static int numRelaySendErrors=0;
            protected static bool endingMode=false;

            protected static System.DateTime endModeStartDate;

            //functional case
            protected override void Execute()
            {
                numMeRequests=0;
                numMeSuccesses=0;
                numRelayRequests=0;
                numRelaySuccesses=0;
                numRelaySendErrors=0;
                endingMode=false;

                //setup a list of stress jobs
                TestResultCollection results=new TestResultCollection();
                StressJobList jobs=new StressJobList();

                StressJob j0=new StressJob("DosTests", typeof(StressTestMe), results);
                j0.TargetTPS=10;
                jobs.AddJob(j0);

                StressJob j1=new StressJob("DosTests", typeof(StressTestRelay), results);
                j1.TargetTPS=10;
                jobs.AddJob(j1);

                //run the tps stress scheduler
                StressSettingsTPS settings=new StressSettingsTPS();
                settings.ReserveHighTPSThreadRatio=0.5f;
                settings.MaxThreads=200;
                scheduler=new StressSchedulerTPS();
                scheduler.Initialize(null, null, jobs, settings);
                try
                {
                    Global.RO.Debug("Starting stress scheduler...");
                    scheduler.Run(); //this is a blocking call
                }
                catch
                {
                    Global.RO.Debug("Stopping stress scheduler (exception)...");
                    scheduler.Stop();
                    scheduler=null;
                    throw;
                }
                scheduler=null;

                //verify the results of each job
                Global.RO.Info("Results for me:\n Requests total: "+numMeRequests+"\n Requests succeeded: "+numMeSuccesses);
                Global.RO.Info("Results for relay:\n Requests total: "+numRelayRequests+"\n Requests succeeded: "+numRelaySuccesses+"\n Send Errors: "+numRelaySendErrors);

                if (numMeRequests<100) throw new UnexpectedTestResultException("Non enough me requests total.");
                if (numMeSuccesses<numMeRequests) throw new UnexpectedTestResultException("Some me requests failed.");

                if (numRelayRequests<90) throw new UnexpectedTestResultException("Not enough relay requests total");
                if (numRelaySendErrors==0) throw new UnexpectedTestResultException("No relay requests failed to send.");
                if (numRelaySendErrors<40) throw new UnexpectedTestResultException("Not enough relay requests failed to send.");
                if (numRelaySuccesses>60) throw new UnexpectedTestResultException("Too many relay requests succeeded.");

                ResultCode = TEST_RESULTS.PASSED;
            }
        }*/



        /*
        //sends out a ssl http request, but never checks on it
        public static void SSLRequestMaker(uint num, object request)
        {
            HttpClient.Request req=(HttpClient.Request)request;

            //put out info into C#'s
            string requestString = "https://"+AAModuleSuite.DefaultIFDReflectorIP+":"+AAModuleSuite.DefaultIFDReflectorPort+req.URI;
            HttpWebRequest netreq = (HttpWebRequest)WebRequest.Create(requestString);
            netreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
            netreq.UserAgent = "STFLive.NET/0.1";
            
            //send it, swalling their garbage
            try
            {
                netreq.GetResponse();
            }
            catch (Exception e)
            {
                Global.RO.Debug(".NET http request threw(prolly ok):"+e.Message);
            }
        }

        //
        public static void ByteMultiRequestMaker(uint num, object bytes)
        {
            for (int i=0; i<100; ++i)
            {
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                http.SendRequest((byte[])bytes);
            }
        }        

        //
        [TestCase, Description("Makes a couple hundred quick requests on a site with dos protection and then verifies that a request gets no response")]
        [CompoundCase("NoAuth NoTicket",   "NOAUTH", false)]
        [CompoundCase("NoAuth WithTicket", "NOAUTH", true)]
        [CompoundCase("Auth NoTicket",     "AUTH",   false)]
        [CompoundCase("Auth WithTicket",   "AUTH",   true)]
        public class DosHit: ActiveAuthTestBase
        {
            protected override void Execute()
            {
                //do 200, 10ms apart
                HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_DOS[(string)MyValues[0]]);
                if ((bool)MyValues[1]) //add in a ticket
                {
                    string ticket=AuthClientBase.GetAAPassportTicket("xbltest-065e4793-94ff-456b-8f98-daa33bca40e6@example.com", "as13as13!!we421", "MBI");
                    req.OtherHeaders.AddFirst("Authorization: WLID1.0 t="+ticket);
                }

                ParallelRunner.Run(SimpleRequestMaker, 200, 200, req, 10);

                //check one
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                http.SendRequest(req);
                if (http.GetResponse()!=null) throw new Exception("Did NOT expect a response.");

                ResultCode = TEST_RESULTS.PASSED;
            }
        };

        //
        [TestCase, Description("Makes a couple hundred quick requests on a ssl site with dos protection and then verifies that a request gets no response")]
        public class SSL: ActiveAuthTestBase
        {
            protected override void Execute()
            {
                //check one, it should work
                HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_DOS["SSL"]);
                string requestString = "https://"+AAModuleSuite.DefaultIFDReflectorIP+":"+AAModuleSuite.DefaultIFDReflectorPort+req.URI;
                HttpWebRequest netreq = (HttpWebRequest)WebRequest.Create(requestString);
                netreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
                netreq.UserAgent = "STFLive.NET/0.1";

                netreq.GetResponse();

                //do 200, 10ms apart
                ParallelRunner.Run(SSLRequestMaker, 200, 200, req, 20);

                //check one, it should throw
                requestString = "https://"+AAModuleSuite.DefaultIFDReflectorIP+":"+AAModuleSuite.DefaultIFDReflectorPort+req.URI;
                netreq = (HttpWebRequest)WebRequest.Create(requestString);
                netreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
                netreq.UserAgent = "STFLive.NET/0.1";
                
                //it should throw since
                try
                {
                    netreq.GetResponse();
                }
                catch (WebException e)
                {
                    ResultCode = TEST_RESULTS.PASSED;
                    Global.RO.Info("Exception(expected one) from .NET on final request: "+e.Message);
                    return;
                }

                ResultCode = TEST_RESULTS.FAILED;
            }
        };

        //
        [TestCase, Ignore, Description("Makes a couple hundred quick requests on a site with dos protection and then verifies that a request gets no response")]
        public class IncompleteRequestFlood: ActiveAuthTestBase
        {
            protected override void Execute()
            {
                //send only the first line.. then.. nothing
                HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_DOS["NOAUTH"]);
                req.Host=null;
                req.UserAgent=null;
                List<byte> reqBytes=new List<byte>(req.ToBytes());
                reqBytes.RemoveRange(reqBytes.Count-2, 2); //cut off the closing second \r\n
                ParallelRunner.Run(ByteMultiRequestMaker, 1000, 500, reqBytes.ToArray(), 0);

                //check one
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_DOS["NOAUTH"]);
                http.SendRequest(req);
                ResponseVerification.CheckResponse(http.GetResponse(), 200, true);

                ResultCode = TEST_RESULTS.PASSED;
            }
        };*/

        [TestCase]
        [CompoundCase("Nothing", null, null, null, null, null, true, null)]
        [CompoundCase("Tracking Backwards", "10, 20", null, null, null, null, true, null)]
        [CompoundCase("Throttling Backwards", null, "20, 60", null, null, null, true, null)]
        [CompoundCase("Blocking Backwards", null, null, "90, 100", null, null, true, null)]
        [CompoundCase("Tracking 3", "30, 20, 10", null, null, null, null, true, null)]
        [CompoundCase("Throttling 1", null, "60", null, null, null, true, null)]
        [CompoundCase("Blocking 0", null, null, "", null, null, true, null)]
        [CompoundCase("Tracking Neg", "-1", null, null, null, null, true, null)]
        [CompoundCase("Thresholds Equal", "50", "50", "50", null, null, true, null)]
        [CompoundCase("Thresholds Reversed", "100, 90", "60, 20", "20, 10", null, null, true, null)]
        [CompoundCase("Threshold Order Check", null, "40, 20", "50, 40", null, null, true, null)]
        [CompoundCase("MaxRecords Neg", null, null, null, "-10000", null, true, null)]
        [CompoundCase("MaxRecords Zero", null, null, null, "0", null, true, null)]
        [CompoundCase("MaxRecords One", null, null, null, "1", null, true, null)]
        [CompoundCase("MaxRecords Billion", null, null, null, "1000000000", null, true, null)]
        [CompoundCase("BanTime Neg", null, null, null, null, "-5", true, null)]
        [CompoundCase("BanTime Zero", null, null, null, null, "0", true, null)]
        [CompoundCase("BanTime One", null, null, null, null, "1", true, null)]
        [CompoundCase("BanTime Two Minutes", null, null, null, null, "120", true, null)]
        [CompoundCase("Ips Simple Valid", null, null, null, null, null, true, new string[] { "ip=1.0.0.0" })]
        [CompoundCase("Ips Complex Valid", null, null, null, null, null, true, new string[] { "ip=2.0.0.0;ipEnd=3.0.0.0;count=10000" })]
        [CompoundCase("Ips Bad", null, null, null, null, null, true, new string[] { "ip=1.0.0.A" })]
        [CompoundCase("Ips Duplicate", null, null, null, null, null, true, new string[] { "ip=1.0.0.1", "ip=1.0.0.1" })]
        [CompoundCase("Ips Singular Range", null, null, null, null, null, true, new string[] { "ip=1.0.0.2;ipEnd=1.0.0.2" })]
        [CompoundCase("Ips Bad Param", null, null, null, null, null, true, new string[] { "ip=1.0.0.3;bad=badder" })]
        [CompoundCase("Ips Max Range", null, null, null, null, null, true, new string[] { "ip=0.0.0.0;ipEnd=255.255.255.255" })]
        [CompoundCase("Ips Overlap", null, null, null, null, null, true, new string[] { "ip=5.6.7.8;ipEnd=6.7.8.9", "ip=6.7.8.8;ipEnd=7.8.9.10" })]
        [CompoundCase("Ips Range Reversed", null, null, null, null, null, true, new string[] { "ipEnd=0.0.0.0;ip=255.255.255.255" })]
        //[CompoundCase("", null, null, null, null, null, true, null)]
        public class AntiDosSettings : TestNode
        {
            protected static string[] AuthSGServers = null;

            public override void PreRun()
            {
                AuthSGServers = Global.XEnv.GetServerListByInterface("authsg");
            }

            public override void Run()
            {
                Events event_check = new Events();
                event_check.Servers = AuthSGServers;

                if (!event_check.Init())
                {
                    throw new UnexpectedTestResultException("Our event object did not initialize properly.");
                }

                AntiDosSettingUtils.ApplySettings((MyValues[0] == null ? null : MyValues[0].ToString()),
                    (MyValues[1] == null ? null : MyValues[1].ToString()),
                    (MyValues[2] == null ? null : MyValues[2].ToString()),
                    (MyValues[3] == null ? null : MyValues[3].ToString()),
                    (MyValues[4] == null ? null : MyValues[4].ToString()), 
                    (bool) MyValues[5], (string[]) MyValues[6]);

                // have to wait a full minute to ensure that the settings made it there... sigh
                System.Threading.Thread.Sleep(60000);

                // make a simple request to check that the server is still there
                SimpleHttpRequests.SimpleGet();

                if (event_check.TestForChange("rejected by this component", false))
                {
                    Global.RO.Warn("One or more settings were rejected.");
                }

                if (event_check.TestForChange(".NET Runtime"))
                {
                    throw new UnexpectedTestResultException("The text '.Net Runtime' was found in an event on a server after we made a setting change and a request.");
                }
            }
        }
    }
}
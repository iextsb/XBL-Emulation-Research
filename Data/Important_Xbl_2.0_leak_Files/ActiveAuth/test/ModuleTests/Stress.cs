using System;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;

using AATest;

namespace PirateSGTest
{
    [TestGroup]
    public partial class SharedStressTests: TestNode
    {
        //auth required and auth of an xbl user used, but no aainfo lookup
        [StressTest, StressInstantiate]
        public class AuthPostAuthXblUser_NoAAInfo : TestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(),ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), "/AAIFDReflector/test/stress/auth");

                CachedTicket ct = GetCachedPassportTicket(true);
                if (ct == null)
                {
                    ResultCode = TEST_RESULTS.NOT_EXECUTED;
                    return;
                }

                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + ct.Ticket);

                //setup post data
                req.Method="POST";
                req.SetContentLengthAndBody(Reflector.CreateReflectorRequestBody(Reflector.RequestParameters.NoAAInfoLookup));
                req.OtherHeaders.AddLast("Content-Type: text/xml");

                //send request
                http.SendRequest(req);
                HttpClient.Response res=http.GetResponse();
                VerifyResponseCode(res,200);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //watches the eventlog for events that shouldn't happen
        //Fails ONLY if event is detected
        [StressTest(TargetTPS=0.005f)]
        public class WatchForBadEvents: TestNode
        {
            private static EventMonitor monitor=null;

            public override void PreRun()
            {
                if (monitor==null)
                {
                    monitor=new EventMonitor(
                        Global.XEnv.GetServerListByInterface(AAModuleSuite.IFDReflectorInterface),
                        new string[]{
                            "XBanc.Insert() caught exception",
                            "XBanc.Query() caught exception",
                            "Buffer cannot be null",
                            "object reference not set to an instance of an object",
                            "Cannot access a disposed object"},
                        null,
                        "_aam_stress_events.txt");
                }
            }

            public override void PostRun()
            {
                monitor=null;
            }

            public override void Run()
            {
                string []res=monitor.Poll();
                if (res!=null)
                {
                    foreach (string s in res)
                    {
                        Global.RO.Error("Bad event detected: "+s);
                    }
                    throw new UnexpectedTestResultException("Bad events detected.");
                }
            }
        }
    }
}

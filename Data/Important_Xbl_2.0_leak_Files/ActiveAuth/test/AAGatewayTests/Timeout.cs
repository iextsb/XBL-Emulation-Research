using System;
using System.Net.Sockets;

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
    class Timeout: TestNode
    {
        //There are two timeouts in the AuthSG:
        //  authsg_requestTimeoutSeconds - the time it takes for the client to send it's request to the authsg + the authsg to forward that request to a backend server
        //  authsg_gatewayTimeoutSeconds - the time it takes for the backend server to respond to the authsg + the authsg to forward that response to the client

        // helpers

        const int responseTimeAllowedVarianceInMs=984;

        public static void MakeTestFDDelayedReflectRequest(int delayInMsOnServer, int delayInMsOnClient, out HttpClient.Response response, out int responseTimeInMs)
        {
            HttpClient client=new HttpClient(AAGatewayTestBase.AAGatewayServer);
            HttpClient.Request request=new HttpClient.Request(AAGatewayTestBase.DefaultHost, AAGatewayTestBase.TestFDReflectPath);
            request.Method="POST";
            request.OtherHeaders.AddLast("Content-Type: text/xml"); //xrlscan will block it without this

            TestFdReflectorRequest refreq=new TestFdReflectorRequest();
            refreq.CallerValue=TestFdReflectorRequest.Caller.AuthSG;
            refreq.ActionValue=TestFdReflectorRequest.Action.ResponseWait;
            refreq.Param=delayInMsOnServer;

            request.SetContentLengthAndBody(refreq.ToArray());

            System.DateTime startTime=System.DateTime.UtcNow;
            if (delayInMsOnClient>0) //we will delay before sending the last byte of the body
            {
                //split the request up
                byte []reqbytes=request.ToBytes();
                uint part0Len=(uint)reqbytes.Length-1;
                uint part1Len=(uint)1;
                byte []part0=new byte[part0Len];
                byte []part1=new byte[part1Len];
                Array.Copy(reqbytes, 0, part0, 0, part0Len);
                Array.Copy(reqbytes, part0Len, part1, 0, part1Len);

                //disable the nagle algorithm, to guarentee that both halves of the request go out in different packets
                client.Socket.SetSocketOption(SocketOptionLevel.Tcp, SocketOptionName.NoDelay, true);

                //send both halves with a delay between them
                client.Connect();
                client.Socket.Send(part0);
                System.Threading.Thread.Sleep(delayInMsOnClient);
                client.Socket.Send(part1);
            }
            else //no delay, just send it all
            {
                client.SendRequest(request);
            }
            response=client.GetResponse();
            System.DateTime endTime=System.DateTime.UtcNow;
            responseTimeInMs=(int)((endTime-startTime).TotalMilliseconds);
        }

        public static void VerifyResponseCode(HttpClient.Response response, int? expectedCode)
        {
            if (expectedCode==null) //expect no response
            {
                if (response!=null)
                {
                    throw new UnexpectedTestResultException("Expected no response.  Got a response of: "+response.Status+" "+response.Reason);
                }
                return;
            }

            if (response==null && expectedCode!=null)
            {
                throw new UnexpectedTestResultException("Expected a response of: "+expectedCode+".  Got no response.");
            }

            if ((int)expectedCode!=response.Status)
            {
                throw new UnexpectedTestResultException("Expected a response of: "+expectedCode+".  Got a response of: "+response.Status+" "+response.Reason);
            }
        }

        public static void VerifyResponseTime(int gotTimeInMs, int expectedTimeInMs)
        {
            VerifyResponseTime(gotTimeInMs, expectedTimeInMs, responseTimeAllowedVarianceInMs);
        }

        public static void VerifyResponseTime(int gotTimeInMs, int expectedTimeInMs, int allowedVarianceInMs)
        {
            int diff=Math.Abs(gotTimeInMs-expectedTimeInMs);
            if (diff>allowedVarianceInMs)
            {
                throw new UnexpectedTestResultException("Expected request to take: "+expectedTimeInMs+"ms (+-"+allowedVarianceInMs+"ms).  Actual time: "+gotTimeInMs+"ms");
            }
        }

        // setup/cleanup

        protected static SettingState orig_authsg_requestTimeoutSeconds=null;
        protected static SettingState orig_authsg_gatewayTimeoutSeconds=null;

        public override void PreRun()
        {
            //look at the current setting state so we know what to restore to
            orig_authsg_requestTimeoutSeconds=Global.XEnv.GetOverrideSettingState("ALL", "ALL", Setting.authsg_requestTimeoutSeconds, 1);
            orig_authsg_gatewayTimeoutSeconds=Global.XEnv.GetOverrideSettingState("ALL", "ALL", Setting.authsg_gatewayTimeoutSeconds, 1);
        }

        public override void PostRun()
        {
            //restore the settings to their original values
            if (orig_authsg_requestTimeoutSeconds!=null)
            {
                Global.RO.Debug("Restoring authsg_requestTimeoutSeconds");
                Global.XEnv.RestoreOverrideSettingState(orig_authsg_requestTimeoutSeconds);
                orig_authsg_requestTimeoutSeconds=null;
            }

            if (orig_authsg_gatewayTimeoutSeconds!=null)
            {
                Global.RO.Debug("Restoring authsg_gatewayTimeoutSeconds");
                Global.XEnv.RestoreOverrideSettingState(orig_authsg_gatewayTimeoutSeconds);
                orig_authsg_gatewayTimeoutSeconds=null;
            }

            AAGatewayTestBase.ConfigCacheRefresh();
        }

        // pre test

        [TestCase, Description("This sends out a burst of requests to TestFD through AuthSG to make sure IIS is alive and ready everywhere, since these tests are somewhat timing dependent.")]
        public class WakeUpIIS: TestNode
        {
            public override void Run()
            {
                HttpClient.Response dummyResponse;
                int dummyTime;
                for (int i=0; i<50; ++i)
                {
                    MakeTestFDDelayedReflectRequest(i, i, out dummyResponse, out dummyTime);
                }
                Global.RO.Debug("Requests complete.");

                System.Threading.Thread.Sleep(1000); //give iis a chance to calm back down
            }
        }

        // tests

        [TestGroup, Description("authsg_requestTimeoutSeconds and authsg_gatewayTimeoutSeconds are equal, at 5 seconds each."), AsyncThreadDelay(250)]
        public class BothTimeouts5Seconds: TestNode
        {
            public override void PreRun()
            {
                int settingRequestSeconds=5;
                Global.RO.Debug("Setting authsg_requestTimeoutSeconds to: "+settingRequestSeconds);
                Global.XEnv.OverrideSetting("ALL", "ALL", Setting.authsg_requestTimeoutSeconds, settingRequestSeconds.ToString());

                int settingGatewaySeconds=5;
                Global.RO.Debug("Setting authsg_gatewayTimeoutSeconds to: "+settingGatewaySeconds);
                Global.XEnv.OverrideSetting("ALL", "ALL", Setting.authsg_gatewayTimeoutSeconds, settingGatewaySeconds.ToString());

                AAGatewayTestBase.ConfigCacheRefresh();

                System.Threading.Thread.Sleep(1000); //this is weird, but requests that occur very quickly after a reload take longer to complete.  delay here so that that doesn't affect the actual tests.
            }

            [TestCase]
            public void NoDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(0, 0, out response, out timeToRespond);
                VerifyResponseCode(response, 200);
                VerifyResponseTime(timeToRespond, 0);
            }

            [TestCase, AsyncGroup(1)]
            public void Client4SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(0, 4000, out response, out timeToRespond);
                VerifyResponseCode(response, 200);
                VerifyResponseTime(timeToRespond, 4000);
            }

            [TestCase, AsyncGroup(1)]
            public void Server4SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(4000, 0, out response, out timeToRespond);
                VerifyResponseCode(response, 200);
                VerifyResponseTime(timeToRespond, 4000);
            }

            [TestCase, AsyncGroup(1)]
            public void Both4SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(4000, 4000, out response, out timeToRespond);
                VerifyResponseCode(response, 200);
                VerifyResponseTime(timeToRespond, 8000);
            }

            [TestCase, AsyncGroup(1)]
            public void Client6SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(0, 6000, out response, out timeToRespond);
                VerifyResponseCode(response, 408);
                VerifyResponseTime(timeToRespond, 6000); //note that it should have actually occured after 5 seconds but our tests slept for 6 seconds
            }

            [TestCase, AsyncGroup(1)]
            public void Server6SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(6000, 0, out response, out timeToRespond);
                VerifyResponseCode(response, 504);
                VerifyResponseTime(timeToRespond, 5000); //gateway should return after 5 seconds even though testfd is still sleeping
            }

            [TestCase, AsyncGroup(1)]
            public void Both6SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(6000, 6000, out response, out timeToRespond);
                VerifyResponseCode(response, 408); //we will hit the client time out, testfd won't even get the request
                VerifyResponseTime(timeToRespond, 6000);
            }

            [TestCase, AsyncGroup(1)]
            public void Client4SecondDelayServer6SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(6000, 4000, out response, out timeToRespond);
                VerifyResponseCode(response, 504); //we will hit the server time out
                VerifyResponseTime(timeToRespond, 9000); //4 second client + 5 second timeout on server
            }
        } //class BothTimeouts5Seconds

        [TestGroup, Description("Leave the timeouts at the default (should be 60 seconds each)."), AsyncThreadDelay(250)]
        public class BothTimeouts60Seconds: TestNode
        {
            public override void PreRun()
            {
                int settingRequestSeconds=60;
                Global.RO.Debug("Setting authsg_requestTimeoutSeconds to: "+settingRequestSeconds);
                Global.XEnv.OverrideSetting("ALL", "ALL", Setting.authsg_requestTimeoutSeconds, settingRequestSeconds.ToString());

                int settingGatewaySeconds=60;
                Global.RO.Debug("Setting authsg_gatewayTimeoutSeconds to: "+settingGatewaySeconds);
                Global.XEnv.OverrideSetting("ALL", "ALL", Setting.authsg_gatewayTimeoutSeconds, settingGatewaySeconds.ToString());

                AAGatewayTestBase.ConfigCacheRefresh();

                System.Threading.Thread.Sleep(1000); //this is weird, but requests that occur very quickly after a reload take longer to complete.  delay here so that that doesn't affect the actual tests.
            }

            [TestCase]
            public void NoDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(0, 0, out response, out timeToRespond);
                VerifyResponseCode(response, 200);
                VerifyResponseTime(timeToRespond, 0);
            }

            [TestCase, AsyncGroup(1)]
            public void Client1SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(0, 1000, out response, out timeToRespond);
                VerifyResponseCode(response, 200);
                VerifyResponseTime(timeToRespond, 1000);
            }

            [TestCase, AsyncGroup(1)]
            public void Server1SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(1000, 0, out response, out timeToRespond);
                VerifyResponseCode(response, 200);
                VerifyResponseTime(timeToRespond, 1000);
            }

            [TestCase, AsyncGroup(1)]
            public void Client59SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(0, 59000, out response, out timeToRespond);
                VerifyResponseCode(response, 200);
                VerifyResponseTime(timeToRespond, 59000);
            }

            [TestCase, AsyncGroup(1)]
            public void Server59SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(59000, 0, out response, out timeToRespond);
                VerifyResponseCode(response, 200);
                VerifyResponseTime(timeToRespond, 59000);
            }

            [TestCase, AsyncGroup(1)]
            public void Both59SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(59000, 59000, out response, out timeToRespond);
                VerifyResponseCode(response, 200);
                VerifyResponseTime(timeToRespond, 59000+59000, responseTimeAllowedVarianceInMs*2);
            }

            [TestCase, AsyncGroup(1)]
            public void Client61SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(0, 61000, out response, out timeToRespond);
                VerifyResponseCode(response, 408);
                VerifyResponseTime(timeToRespond, 61000); //note that it should have actually occured after 60 seconds but our tests slept for 6 seconds
            }

            [TestCase, AsyncGroup(1)]
            public void Server61SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(61000, 0, out response, out timeToRespond);
                VerifyResponseCode(response, 504);
                VerifyResponseTime(timeToRespond, 60000); //gateway should return after 60 seconds even though testfd is still sleeping
            }

            [TestCase, AsyncGroup(1)]
            public void Client59SecondDelayServer61SecondDelay()
            {
                HttpClient.Response response;
                int timeToRespond;
                MakeTestFDDelayedReflectRequest(61000, 59000, out response, out timeToRespond);
                VerifyResponseCode(response, 504); //we will hit the server time out
                VerifyResponseTime(timeToRespond, 61000+59000, responseTimeAllowedVarianceInMs*2);
            }
        }
    }
}

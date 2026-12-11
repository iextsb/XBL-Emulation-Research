using System;
using System.Net;
using System.Collections.Generic;
using System.Net.Sockets;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Auth;
using AATest;

namespace PirateSGTest
{
    [TestGroup, TestCasePriority(3)]
    public class BadnessTests: ActiveAuthTestBaseGroup
    {
        [TestCase, Ignore, Description("Manual logfile check needed.  This is to help test bug 104565.  Makes a request then crashes the reflector.")]
        public void ManualCheckBug104565_LogThenThrow()
        {
            //Make Request
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,"/AAIFDReflector/test/bug104565/throw1");
            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 200, true, true, req);

            //Tell the reflector to crash
            req.URI="/AAIFDReflector/test/bug104565/throw2";
            req.SetContentLengthAndBody(Reflector.CreateReflectorRequestBody(Reflector.RequestParameters.ThrowUnhandledException));
            http.SendRequest(req);

            ResponseVerification.CheckResponse(http.GetResponse(), 500);

            //Now.. you.. yes you.. the guy reading this.  Go check the log for the above path and 404.
        }

        [TestCase, Ignore, Description("Manual logfile check needed.  This is to help test bug 104565.  Makes a request then tells the reflector to close the process.")]
        public void ManualCheckBug104565_LogThenExit()
        {
            //Make Request
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,"/AAIFDReflector/test/bug104565/exit1");
            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 200, true, true, req);

            //Tell the reflector to crash
            req.URI="/AAIFDReflector/test/bug104565/exit2";
            req.SetContentLengthAndBody(Reflector.CreateReflectorRequestBody(Reflector.RequestParameters.Exit));
            http.SendRequest(req);

            if (http.GetResponse()!=null)
            {
                throw new System.Exception("Did not expect a response from the second request... it should have closed the reflector process.");
            }

            //Now.. you.. yes you.. the guy reading this.  Go check the log for the above path and 404.
        }

        //they decided that module won't do filtering
        /*[TestCase, Description("AuthZ should never reach the back side of the module if it goes in the front")]
        [CompoundCase("1", "Authz: 123")]
        [CompoundCase("2", "AuthZ: 123")]
        [CompoundCase("3", "authz: 123")]
        [CompoundCase("4", "authZ: 123")]
        [CompoundCase("5", "AUTHZ: 123")]
        [CompoundCase("6", " Authz : 123")]
        [CompoundCase("7", "%20Authz%20: 123")]
        [CompoundCase("8", "Au%74hz: 123")]
        public class AuthzBlocking: ActiveAuthTestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);
                req.OtherHeaders.AddFirst((string)MyValues[0]);
                http.SendRequest(req);

                HttpClient.Response res=http.GetResponse();
                ResponseVerification.CheckResponse(res, 200);

                AAReflectorResponse reflres=AAReflectorResponse.Create(res);
                foreach (string s in reflres.HttpRequest.OtherHeaders)
                {
                    if (s.ToLower().Contains("authz"))
                    {
                        throw new System.Exception("authz was reflected back for case:\n"+(string)MyValues[0]);
                    }
                }

                ResultCode = TEST_RESULTS.PASSED;
            }
        }*/
    }
}
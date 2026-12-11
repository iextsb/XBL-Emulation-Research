using System;
using System.Net;
using System.Collections.Generic;
using System.Net.Sockets;

using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.UserAccount;

namespace PirateSGTest
{
    [TestGroup, AsyncThreadDelay(250), AsyncThreadCount(25)]
    public class PassportTests: ActiveAuthTestBaseGroup
    {
        public static string PassportUserName=null;
        public static string PassportUserPW=null;
        public static ulong PassportUserPuid = 0;
        public static ulong PassportLiveXuid = 0;

        [TestGroupSetup]
        public void GroupSetup()
        {
            if (PassportUserName==null)
            {
                Global.RO.Debug("Creating a global cached passport user.");
                KdcUser user=AuthContext.MakeNewGenericUser(true, false);
                PassportUserName=user.Passport.UserName;
                PassportUserPW=user.Passport.Password;
                PassportUserPuid=user.Passport.Puid;
                PassportLiveXuid=user.UserID;

                Global.RO.Debug("Waiting on XCache to pick it up...");
                System.Threading.Thread.Sleep(11000);
            }

            //Sanity check since I've seen some weird behaviour lately...
            object val=UodbWS.ExecuteSQLScalar("select bi_user_puid from t_user_passport_puids where bi_user_passport_puid="+(long)PassportUserPuid, PassportUserPuid);
            if (val==null || val==DBNull.Value)
            {
                throw new UnexpectedTestResultException("Cached passport user creation is not working correctly.  This must be fixed prior to running any of the passport tests.");
            }
            Global.RO.Debug("Cached user passport puid: "+(long)PassportUserPuid);
            Global.RO.Debug("Cached user xbox puid: "+val);
        }

        /// <summary>Backing for NonXuidUserName.</summary>
        private static string _NonXuidUserName = null;
        /// <summary>Backing for NonXuidUserPW.</summary>
        private static string _NonXuidUserPW = null;
        /// <summary>Lock for CreateNonXuidUser.</summary>
        private static object _NonXuidUserLock = new object();

        /// <summary>Creates a passport account not associated with Live.</summary>
        private static void CreateNonXuidUser ()
        {
            lock (_NonXuidUserLock)
            {
                if (_NonXuidUserName == null || _NonXuidUserPW == null)
                {
                    UacsCommon.PassportUser ppu = (new UacsCommon()).CreatePassportUser();
                    _NonXuidUserName = ppu.MemberName;
                    _NonXuidUserPW = ppu.Password;
                }
            }
        }

        /// <summary>Passport account not associated with Live: Name.</summary>
        public static string NonXuidUserName
        {
            get
            {
                if (_NonXuidUserName == null) { CreateNonXuidUser(); }
                return _NonXuidUserName;
            }
        }

        /// <summary>Passport account not associated with Live: Password.</summary>
        public static string NonXuidUserPW
        {
            get
            {
                if (_NonXuidUserPW == null) { CreateNonXuidUser(); }
                return _NonXuidUserPW;
            }
        }

        //
        [TestCase, AsyncGroup(1), Description("Tries every combination of the different policies against what the server expects")]
        public class TicketPolicy: ActiveAuthTestBase
        {
            protected override void EditInstances(ref System.Collections.Generic.List<CompoundCaseAttribute> instances)
            {
                //string []methods={"GET","POST","HEAD"}; //xrlscan prevents us from testing HEAD
                string []methods={"GET","POST"};

                //generate matrix of combinations
                foreach (KeyValuePair<string,string> us in TESTURI_AUTH)
                {
                    foreach (KeyValuePair<string,string> them in TESTURI_AUTH)
                    {
                        foreach (string method in methods)
                        {
                            if (!us.Key.Contains("SSL") && !(us.Key.Contains("NONE") && them.Key.Contains("NONE")))
                                instances.Add(new CompoundCaseAttribute("Ticket="+us.Key+" Required="+them.Key+" Method="+method, us.Key, them.Key, method));
                        }
                    }
                }
            }

            protected override void Execute()
            {
                string ticketPolicy=(string)MyValues[0]; //used to get ticket
                string serverPolicy=(string)MyValues[1]; //the version the server expects to be used
                string method=(string)MyValues[2];

                //get ticket
                string ticket=null;
                if (ticketPolicy!="NONE") ticket=AuthClientBase.GetAAPassportTicket(PassportUserName, PassportUserPW, ticketPolicy);

                //make request
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH[serverPolicy]);
                req.Method=method;

                if (method=="POST")
                {
                    req.SetContentLengthAndBody("Here's some content.");
                    req.OtherHeaders.AddLast("Content-Type: text/xml");
                }

                if (ticket!=null) req.OtherHeaders.AddFirst("Authorization: WLID1.0 t="+ticket);

                for (int pass=0; pass<2; ++pass) //we may want to check twice with a delay
                {
                    Global.RO.Debug("Making request...");
                    http.SendRequest(req);

                    //check response
                    HttpClient.Response res=http.GetResponse();

                    if (res!=null && res.GetHeaders("WWW-Authenticate").Length!=0) //check out the wlid header details if it gave us one
                    {
                        Dictionary<string,string> fields=ActiveAuthHttpClient.ParseWLIDHeader(res.GetSingleHeader("WWW-Authenticate"));
                        if (fields["policy"].ToUpper()!=serverPolicy)
                            throw new Exception("Server returned the wrong policy: "+fields["policy"]);
                    }

                    if (pass==0) //normal 1 pass for most
                    {
                        if (ticketPolicy==serverPolicy)
                            ResponseVerification.CheckResponse(res, 200, true);
                        else if (serverPolicy=="NONE")
                        {
                            ResponseVerification.CheckResponse(res, 200, true);
                            break;
                        }
                        else
                        {
                            if (serverPolicy.Contains("HBI") && !ticketPolicy.Contains("HBI")) //new RPS6 behaviour requires an HBI ticket for HBI calls regardless of ticket age
                            {
                                ResponseVerification.CheckResponse(res, 401);
                                ActiveAuthHttpClient.CheckWLIDHeader(res);
                            }
                            else if (ticketPolicy=="NONE" && !serverPolicy.Contains("SSL"))
                            {
                                ResponseVerification.CheckResponse(res, 401);
                                ActiveAuthHttpClient.CheckWLIDHeader(res);
                            }
                            else if (serverPolicy.Contains("SSL") && !ticketPolicy.Contains("SSL")) //if server requires ssl-obtained, but ticket wasn't
                                ResponseVerification.CheckResponse(res, 403);
                            else
                                ResponseVerification.CheckResponse(res, 200, true);
                        }
                    }
                    else //second pass for HBI_60SECTEST cases only
                    {
                        if (serverPolicy.Contains("HBI_60SECTEST"))
                        {
                            ResponseVerification.CheckResponse(res, 401);
                            ActiveAuthHttpClient.CheckWLIDHeader(res);
                        }
                        else if (serverPolicy.Contains("SSL") && !ticketPolicy.Contains("SSL")) //if server requires ssl-obtained, but ticket wasn't
                            ResponseVerification.CheckResponse(res, 403);
                        else
                            ResponseVerification.CheckResponse(res, 200);
                        break;
                    }

                    //verify backend context
                    if (res.Status==200)
                    {
                        AAReflectorResponse reflData=AAReflectorResponse.Create(res);
                        ResponseVerification.VerifyOriginalRequest(reflData, req);

                        if (serverPolicy.Contains("LBI") || serverPolicy.Contains("MBI") ||serverPolicy.Contains("HBI"))
                        {
                            ResponseVerification.CheckPassportContext(reflData, true);
                        }
                    }

                    //only HBI_60SECTEST needs a second attempt after 1 minute which should fail then
                    if (!(ticketPolicy.Contains("HBI_60SECTEST") || serverPolicy.Contains("HBI_60SECTEST"))) break;

                    Global.RO.Debug("Sleeping for a minute to verify HBI_60SECTEST ticket expiration.");
                    System.Threading.Thread.Sleep(65*1000);
                }

                ResultCode = TEST_RESULTS.PASSED;
            }
        };

        //
        [TestCase]
        public void Get_PassportNoAuth()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["MBI"]);

            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 401);
        }

        //
        [TestCase, Ignore, Description("old kdc key... should not work for aa")]
        public class Get_PassportAuth_MBI_KEY_OLD: ActiveAuthTestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["MBI"]);

                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t="+AuthClientBase.GetAAPassportTicket(PassportUserName, PassportUserPW, "MBI_KEY_OLD"));

                http.SendRequest(req);
                ResponseVerification.CheckResponse(http.GetResponse(), 500);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [TestCase, Description("HBI ticket expiration test."), AsyncGroup(1), Ignore("Because it takes 6 minutes to run")]
        public void ExpiredHBITicket()
        {
            string ticket=AuthClientBase.GetAAPassportTicket(PassportUserName, PassportUserPW, "HBI");

            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["HBI"]);
            req.OtherHeaders.AddFirst("Authorization: WLID1.0 t="+ticket);

            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 200);

            //it expires in 5 minutes
            Global.RO.Debug("Waiting 6 minutes for ticket to expire.");
            System.Threading.Thread.Sleep(6*60*1000);

            http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 401);
        }

        //
        [TestCase, Description("Invalid Authorization lines")]
        [CompoundCase("NoTicket", "WLID1.0", 401)]
        [CompoundCase("NoTicketBlob", "WLID1.0 t=", 500)]
        [CompoundCase("WrongAuth Basic", "Basic", 401)]
        [CompoundCase("WrongAuth Negotiate", "Negotiate", 401)]
        [CompoundCase("WrongAuth NTLM", "NTLM", 401)]
        [CompoundCase("InvalidAuthType", "SuperFancyAuthOfDoom", 401)]
        [CompoundCase("InvalidAuthTypeWithParam", "SuperFancyAuthOfDoom Greatness=Rar", 401)]
        [CompoundCase("BadTicketBlob", "WLID1.0 t=AGreatFakeTicketBlob=", 500)]
        [CompoundCase("Blank", "", 401)]
        public class Get_PassportAuth_Invalid: ActiveAuthTestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["MBI"]);

                req.OtherHeaders.AddFirst("Authorization: "+(string)MyValues[0]);

                http.SendRequest(req);
                ResponseVerification.CheckResponse(http.GetResponse(), (uint)(int)MyValues[1]);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //
        [TestCase]
        public void Get_PassportAuth_GarbageHeader_10MB()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["MBI"]);

            string bigBlob="abcdefghij";
            while (bigBlob.Length<1000*1000*10)
                bigBlob+=bigBlob;

            req.OtherHeaders.AddFirst("Authorization: "+bigBlob);

            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 400);
        }

        //
        [TestCase]
        public void Get_PassportAuth_GarbageWLIDHeader_10MB()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["MBI"]);

            string bigBlob="abcdefghij";
            while (bigBlob.Length<1000*1000*10)
                bigBlob+=bigBlob;
            bigBlob+="=";

            req.OtherHeaders.AddFirst("Authorization: WLID1.0 t="+bigBlob);

            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 400);
        }

        //
        [TestCase]
        [CompoundCase("Valid",  true, false)]
        [CompoundCase("DupeHeader",  true, true)]
        [CompoundCase("InvalidAuth",false, false)]
        public class NoAuthThenAuth: ActiveAuthTestBase
        {
            protected override void Execute()
            {
                bool validRequest=(bool)MyValues[0];
                bool dupeHeader=(bool)MyValues[1];

                //send request without any auth info
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["MBI"]);

                http.SendRequest(req);

                //verify error code and the presense of a header telling us to authenticate
                HttpClient.Response res=http.GetResponse();
                ResponseVerification.CheckResponse(res, 401);

                ActiveAuthHttpClient.CheckWLIDHeader(res);
                Dictionary<string,string> fields=ActiveAuthHttpClient.ParseWLIDHeader(res.GetSingleHeader("WWW-Authenticate"));
                Global.RO.Debug("Policy returned is "+fields["policy"]);

                //send request with correct info
                string ticket;
                if (validRequest) ticket=AuthClientBase.GetAAPassportTicket(PassportUserName, PassportUserPW, fields["policy"]);
                else ticket="Rar=";
                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t="+ticket);
                if (dupeHeader) req.OtherHeaders.AddFirst("Authorization: WLID1.0 t="+ticket);
                http.SendRequest(req);

                res=http.GetResponse();
                ResponseVerification.CheckResponse(res, (uint)(validRequest?200:500));

                if (validRequest)
                {
                    if (res.GetHeaders("WWW-Authenticate").Length!=0)
                    {
                        throw new Exception("Did not expect a WWW-Authenticate header.");
                    }

                    AAReflectorResponse reflData=AAReflectorResponse.Create(res);
                    ResponseVerification.VerifyOriginalRequest(reflData, req);

                    string []vals=reflData.GetContextValues("AAInfo_IpAddressInternet");
                    ValueCheck.Test("AAInfo_IpAddressInternet context count", 1, vals.Length);

                    vals=reflData.GetContextValues("AAInfo_PassportPuid");
                    ValueCheck.Test("AAInfo_PassportPuid context count", 1, vals.Length);
                }

                ResultCode = TEST_RESULTS.PASSED;
            }
        };

        //
        [TestCase, Description("Verifies that a regular passport ticket for the xsts delegation passport site cannot be used, since that site is only for delegation tokens.")]
        public class XstsPassportNotValid: ActiveAuthTestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, TEST_URI_REQUIRES_XUID);

                string ticket=AuthClientBase.GetAAPassportTicket(PassportUserName, PassportUserPW, "MBI", "xsts.test.xboxlive.com");
                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t="+ticket);
                http.SendRequest(req);

                HttpClient.Response res=http.GetResponse();
                ResponseVerification.CheckResponse(res, (uint)(401));

                ResultCode = TEST_RESULTS.PASSED;
            }
        };

        /// <summary>
        /// These tests revolve around the b_requires_xuid functionality.
        /// </summary>
        [TestGroup]
        public class RequiresXuid : ActiveAuthTestBaseGroup
        {
            [TestCase, Description("A Passport only user attempts to connect when a Xuid is required and is blocked.")]
            public class PassportOnly : ActiveAuthTestBase
            {
                protected override void Execute ()
                {
                    // get ticket
                    string ticket = AuthClientBase.GetAAPassportTicket(NonXuidUserName, NonXuidUserPW, "LBI");

                    // make request
                    HttpClient http = new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                    HttpClient.Request req = new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, TEST_URI_REQUIRES_XUID);

                    req.Method = "POST";
                    req.SetContentLengthAndBody("Here's some content.");
                    req.OtherHeaders.AddLast("Content-Type: text/xml");

                    req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + ticket);

                    http.SendRequest(req);

                    // check response
                    HttpClient.Response res = http.GetResponse();

                    ResponseVerification.CheckResponse(res, 400);

                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

            [TestCase, Description("An Xbox user attempts to connect when a Xuid is required and is allowed.")]
            public class ValidXuid : ActiveAuthTestBase
            {
                protected override void Execute ()
                {
                    // get ticket
                    string ticket = AuthClientBase.GetAAPassportTicket(PassportUserName, PassportUserPW, "LBI");

                    // make request
                    HttpClient http = new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                    HttpClient.Request req = new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, TEST_URI_REQUIRES_XUID);

                    req.Method = "POST";
                    req.SetContentLengthAndBody("Here's some content.");
                    req.OtherHeaders.AddLast("Content-Type: text/xml");

                    req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + ticket);

                    http.SendRequest(req);

                    // check response
                    HttpClient.Response res = http.GetResponse();

                    ResponseVerification.CheckResponse(res, 200);

                    // check that the puid is correct
                    AAReflectorResponse refl_res = AAReflectorResponse.Create(res);
                    if (refl_res.AAInfo.PassportPuid != PassportUserPuid)
                    {
                        throw new ModuleTestException("Expected AAInfo.PassportPuid to be 0x{0:X}, got 0x{1:X}.",
                            PassportUserPuid, refl_res.AAInfo.PassportPuid);
                    }
                    if (refl_res.AAInfo.LiveXuid != PassportLiveXuid)
                    {
                        throw new ModuleTestException("Expected AAInfo.LiveXuid to be 0x{0:X}, got 0x{1:X}.",
                            PassportLiveXuid, refl_res.AAInfo.LiveXuid);
                    }

                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

            [TestCase, Description("An Xbox user attempts to connect when a Xuid is required and is allowed, using the XSTS site id.  Xsts site is not in aamodule_rpsSiteNames and so this should fail.")]
            public class XSTSSite : ActiveAuthTestBase
            {
                protected override void Execute ()
                {
                    // get ticket
                    string ticket = AuthClientBase.GetAAPassportTicket(PassportUserName, PassportUserPW, "LBI", "xsts.test.xboxlive.com");

                    // make request
                    HttpClient http = new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                    HttpClient.Request req = new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, TEST_URI_REQUIRES_XUID);

                    req.Method = "POST";
                    req.SetContentLengthAndBody("Here's some content.");
                    req.OtherHeaders.AddLast("Content-Type: text/xml");

                    req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + ticket);

                    http.SendRequest(req);

                    // check response
                    HttpClient.Response res = http.GetResponse();

                    ResponseVerification.CheckResponse(res, 401);

                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

            [TestCase, Description("Attempt to insert an invalid policy, which should fail.")]
            public class InvalidPolicy_NoRequiresAuth_RequiresXuid : ActiveAuthTestBase
            {
                protected override void Execute ()
                {
                    try
                    {
                        ActiveAuthHttpConfig.SetPolicyEntry(TEST_URI_REQUIRES_XUID_INVALID, false, null, false, false, true, false, 0, 0);
                    }
                    // check both types of exceptions, just in case
                    catch (ServerTestFramework.Database.DatabaseException exc)
                    {
                        if (!exc.Message.Contains("ck_activeauth_requiresxuid_valid"))
                        {
                            throw;
                        }
                    }
                    catch (System.Data.SqlClient.SqlException exc)
                    {
                        if (!exc.Message.Contains("ck_activeauth_requiresxuid_valid"))
                        {
                            throw;
                        }
                    }

                    ResultCode = TEST_RESULTS.PASSED;
                }
            }
        }

        /// <summary>
        /// These are functional tests for ActiveAuth throttling.
        /// </summary>
        [TestGroup]
        public class Throttling : ActiveAuthTestBaseGroup
        {
            public struct PassportInfo
            {
                public string Username;
                public string Password;
                public string Ticket;
                public ulong Puid;
            }

            public static PassportInfo[] Users = null;

            [TestGroupSetup]
            public void Setup ()
            {
                // Create new users
                Users = new PassportInfo[2];
                UacsCommon uacs = new UacsCommon();

                for (int i = 0; i < 2; ++i)
                {
                    UacsCommon.PassportUser ppu = uacs.CreatePassportUser();
                    Users[i].Username = ppu.MemberName;
                    Users[i].Password = ppu.Password;
                    Users[i].Puid = ppu.PassportPuid;

                    Users[i].Ticket = AuthClientBase.GetAAPassportTicket(ppu.MemberName, ppu.Password, "LBI");
                }
            }

            /// <summary>
            /// Test base for the throttling functions.
            /// </summary>
            public class ThrottleTestBase : ActiveAuthTestBase
            {
                public void MakeCall (string username, string password, string url, uint responsecode)
                {
                    // get ticket
                    string ticket = AuthClientBase.GetAAPassportTicket(username, password, "LBI");

                    // make request
                    HttpClient http = new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                    HttpClient.Request req = new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, url);

                    req.Method = "POST";
                    req.SetContentLengthAndBody("Here's some content.");
                    req.OtherHeaders.AddLast("Content-Type: text/xml");

                    req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + ticket);

                    http.SendRequest(req);

                    // check response
                    HttpClient.Response res = http.GetResponse();

                    ResponseVerification.CheckResponse(res, responsecode);
                }

                /// <summary>
                /// Makes a call, adding data to the throttle history.
                /// </summary>
                /// <returns>
                /// True if the call _should_ have succeeded; false if not.
                /// DOES NOT INDICATE IF THE CALL ACTUALLY SUCCEEDED.
                /// </returns>
                public bool MakeThrottledCall (int user, string url)
                {
                    // get our tracker
                    ThrottleHistoryTracker tracker = ThrottleHistoryTracker.GetOrCreate(Users[user].Puid.ToString(), url);

                    // create request
                    HttpClient http = new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                    HttpClient.Request req = new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, url);

                    req.Method = "POST";
                    req.SetContentLengthAndBody("Here's some content.");
                    req.OtherHeaders.AddLast("Content-Type: text/xml");

                    req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + Users[user].Ticket);

                    uint responsecode = tracker.Increment();
                    http.SendRequest(req);

                    // check response
                    HttpClient.Response res = http.GetResponse();

                    ResponseVerification.CheckResponse(res, responsecode);

                    return (responsecode == ThrottleHistoryTracker.HttpResponseGood);
                }

                /// <summary>
                /// Makes a call, adding data to the throttle history.
                /// First sleeps the expected amount of time necessary for the call to be able to succeed.
                /// </summary>
                public void MakeThrottledCallWhenPossible (int user, string url)
                {
                    // get our tracker
                    ThrottleHistoryTracker tracker = ThrottleHistoryTracker.GetOrCreate(Users[user].Puid.ToString(), url);

                    // sleep for the amount of time required
                    int sleeptime = (int)(tracker.PenaltyTime * 1000.0);
                    Global.RO.Debug("Sleeping for {0} ms", sleeptime);
                    System.Threading.Thread.Sleep(sleeptime);

                    // create request
                    HttpClient http = new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                    HttpClient.Request req = new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, url);

                    req.Method = "POST";
                    req.SetContentLengthAndBody("Here's some content.");
                    req.OtherHeaders.AddLast("Content-Type: text/xml");

                    req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + Users[user].Ticket);

                    uint responsecode = tracker.Increment();
                    if (responsecode != ThrottleHistoryTracker.HttpResponseGood)
                    {
                        throw new ModuleTestException("We should expect to succeed here.");
                    }
                    http.SendRequest(req);

                    // check response
                    HttpClient.Response res = http.GetResponse();

                    ResponseVerification.CheckResponse(res, ThrottleHistoryTracker.HttpResponseGood);
                }
            }

            [TestCase, Description("Call a url with a throttle halflife of 0, should fail the XBanc call and allow us.")]
            public class Halflife_Zero : ThrottleTestBase
            {
                protected override void Execute ()
                {
                    MakeCall(Users[0].Username, Users[0].Password, TEST_URI_THROTTLE_HL_0, ThrottleHistoryTracker.HttpResponseGood);
                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

            [TestCase, Description("Call a url with a throttle threshold of 0, should always block us.")]
            public class Threshold_Zero : ThrottleTestBase
            {
                protected override void Execute ()
                {
                    MakeCall(Users[0].Username, Users[0].Password, TEST_URI_THROTTLE_TH_0, ThrottleHistoryTracker.HttpResponseBlocked);
                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

            [TestCase, Description("Call a url with a realistic throttle policy, the first call should always work.")]
            [CompoundCase(TEST_URI_THROTTLE_HL_10_TH_4, TEST_URI_THROTTLE_HL_10_TH_4)]
            [CompoundCase(TEST_URI_THROTTLE_HL_20_TH_6, TEST_URI_THROTTLE_HL_20_TH_6)]
            public class CallOnce : ThrottleTestBase
            {
                protected override void Execute ()
                {
                    if (!MakeThrottledCall(0, (string)MyValues[0]))
                    {
                        throw new ModuleTestException("We shouldn't have expected to be blocked...");
                    }
                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

            [TestCase, Description("Call until we expect to be blocked, make sure that last one is blocked.")]
            [CompoundCase(TEST_URI_THROTTLE_HL_10_TH_4, TEST_URI_THROTTLE_HL_10_TH_4)]
            [CompoundCase(TEST_URI_THROTTLE_HL_20_TH_6, TEST_URI_THROTTLE_HL_20_TH_6)]
            public class PredictBlock : ThrottleTestBase
            {
                protected override void Execute ()
                {
                    while (MakeThrottledCall(0, (string)MyValues[0])) ;

                    // check another url, we shouldn't be blocked there
                    if (!MakeThrottledCall(0, TEST_URI_THROTTLE_HL_1_TH_10))
                    {
                        throw new ModuleTestException("We shouldn't have expected to be blocked on the other url...");
                    }

                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

            [TestCase, Description("Call as fast as we can 10 times.  Then check that one quick one after is blocked.")]
            [CompoundCase(TEST_URI_THROTTLE_HL_10_TH_4, TEST_URI_THROTTLE_HL_10_TH_4)]
            [CompoundCase(TEST_URI_THROTTLE_HL_20_TH_6, TEST_URI_THROTTLE_HL_20_TH_6)]
            public class Sustain : ThrottleTestBase
            {
                protected override void Execute ()
                {
                    for (int i = 0; i < 10; ++i)
                    {
                        MakeThrottledCallWhenPossible(0, (string)MyValues[0]);
                    }

                    if (MakeThrottledCall(0, (string)MyValues[0]))
                    {
                        throw new ModuleTestException("We should have expected to be blocked...");
                    }
                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

            [TestCase, Description("Call 10 times after we have been blocked, make sure other user is ok.")]
            [CompoundCase(TEST_URI_THROTTLE_HL_10_TH_4, TEST_URI_THROTTLE_HL_10_TH_4)]
            [CompoundCase(TEST_URI_THROTTLE_HL_20_TH_6, TEST_URI_THROTTLE_HL_20_TH_6)]
            public class Overcall_OtherUserOk : ThrottleTestBase
            {
                protected override void Execute ()
                {
                    // first call until we should be blocked
                    while (MakeThrottledCall(0, (string)MyValues[0])) ;

                    // then 10 more times
                    for (int i = 0; i < 10; ++i)
                    {
                        if (MakeThrottledCall(0, (string)MyValues[0]))
                        {
                            throw new ModuleTestException("We should have expected to be blocked...");
                        }
                    }

                    // other user should be ok
                    if (!MakeThrottledCall(1, (string)MyValues[0]))
                    {
                        throw new ModuleTestException("We shouldn't have expected to be blocked with other user...");
                    }

                    // check another url, we shouldn't be blocked there
                    if (!MakeThrottledCall(0, TEST_URI_THROTTLE_HL_1_TH_10))
                    {
                        throw new ModuleTestException("We shouldn't have expected to be blocked on the other url...");
                    }

                    ResultCode = TEST_RESULTS.PASSED;
                }
            }

            [TestCase, Description("Call 10 times after we have been blocked, make sure new ticket doesn't unblock us.")]
            [CompoundCase(TEST_URI_THROTTLE_HL_10_TH_4, TEST_URI_THROTTLE_HL_10_TH_4)]
            [CompoundCase(TEST_URI_THROTTLE_HL_20_TH_6, TEST_URI_THROTTLE_HL_20_TH_6)]
            public class Overcall_NewTicketStillBlocked : ThrottleTestBase
            {
                protected override void Execute ()
                {
                    // first call until we should be blocked
                    while (MakeThrottledCall(0, (string)MyValues[0])) ;

                    // then 10 more times
                    for (int i = 0; i < 10; ++i)
                    {
                        if (MakeThrottledCall(0, (string)MyValues[0]))
                        {
                            throw new ModuleTestException("We should have expected to be blocked...");
                        }
                    }

                    // get a new ticket
                    string new_ticket = AuthClientBase.GetAAPassportTicket(Users[0].Username, Users[0].Password, "LBI");
                    if (new_ticket == Users[0].Ticket)
                    {
                        throw new ModuleTestException("New ticket is the same, this test won't work.");
                    }
                    Users[0].Ticket = new_ticket;

                    // still blocked
                    if (MakeThrottledCall(0, (string)MyValues[0]))
                    {
                        throw new ModuleTestException("We should have expected to be blocked...");
                    }

                    ResultCode = TEST_RESULTS.PASSED;
                }
            }
        }

        [TestGroup]
        public class DelegationTokens: TestNode
        {
            public static void OverrideAppIdList(System.Array appIds)
            {
                Global.XEnv.ClearMultisettingOverride("aamodule_rpsDelegationAppIdAllowList");

                if (appIds.Length==0)
                {
                    Global.RO.Debug("Removed AppId whitelist override.");
                }
                else
                {
                    Global.RO.Debug("Changing AppId whitelist override to:");
                    foreach (object appId in appIds)
                    {
                        Global.RO.Debug("  "+appId);
                        Global.XEnv.AddMultisettingOverride("aamodule_rpsDelegationAppIdAllowList", appId.ToString());
                    }
                }

                AAModuleSuite.AAModuleRefresh();
            }

            MultisettingState originalSettingState=null;

            public override void PreRun()
            {
                originalSettingState=Global.XEnv.GetMultisettingOverrideState("aamodule_rpsDelegationAppIdAllowList");
            }

            public override void PostRun()
            {
                if (originalSettingState!=null)
                {
                    Global.XEnv.RestoreMultisettingOverrideState(originalSettingState);
                    originalSettingState=null;
                }
            }

            // --

            [TestCase, Description("An Xbox user attempts to connect when a Xuid is required and is allowed, using delegation token.")]
            [CompoundCase("xbox.basic",          "xbox.basic", "xsts.test.xboxlive.com",   true)]
            [CompoundCase("xbox.bad",            "xbox.bad",   "xsts.test.xboxlive.com",   false)]
            [CompoundCase("xbox.basic_badsite0", "xbox.basic", "kdc.xboxlive.com",         false)]
            [CompoundCase("xbox.basic_badsite1", "xbox.basic", "kdc.xblob.xboxlive.com",   false)]
            [CompoundCase("xbox.basic_badsite2", "xbox.basic", "kdc.test.xboxlive.com",    false)]
            [CompoundCase("xbox.basic_badsite3", "xbox.basic", "xuacs.xboxlive.com",       false)]
            [CompoundCase("xbox.basic_badsite4", "xbox.basic", "xuacs.xblob.xboxlive.com", false)]
            [CompoundCase("xbox.basic_badsite5", "xbox.basic", "xuacs.test.xboxlive.com",  false)]
            [CompoundCase("xbox.basic_badsite6", "xbox.basic", "live.test.xbox.com",       false)]
            [CompoundCase("xbox.basic_badsite7", "xbox.basic", "live.stress.xbox.com",     false)]
            [CompoundCase("xbox.basic_badsite8", "xbox.basic", "live.dev.xbox.com",        false)]
            public class Mainlines: TestNode
            {
                public override void PreRun()
                {
                    OverrideAppIdList(new ulong[]{12345});
                }

                public override void Run()
                {
                    string offerDotAction = (string)MyValues[0];
                    string rpsSite = (string)MyValues[1];
                    bool expectSuccess = (bool)MyValues[2];

                    // get ticket
                    string ticket = AuthClientBase.GetAAPassportDelegationTicketSelfGen(PassportUserName, (long)PassportUserPuid, rpsSite, offerDotAction, 12345, null);

                    // make request
                    HttpClient http = new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                    HttpClient.Request req = new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, TEST_URI_REQUIRES_XUID);

                    req.Method = "POST";
                    req.SetContentLengthAndBody("Here's some content.");
                    req.OtherHeaders.AddLast("Content-Type: text/xml");

                    req.OtherHeaders.AddFirst("Authorization: WLID1.0 d=" + ticket);

                    http.SendRequest(req);

                    // check response
                    HttpClient.Response res = http.GetResponse();
                    if (res != null)
                    {
                        Global.RO.Debug("Response: "+res.Status);
                    }

                    if (expectSuccess)
                    {
                        ResponseVerification.CheckResponse(res, 200);

                        // check that the puid is correct
                        AAReflectorResponse refl_res = AAReflectorResponse.Create(res);
                        if (refl_res.AAInfo.PassportPuid != PassportUserPuid)
                        {
                            throw new ModuleTestException("Expected AAInfo.PassportPuid to be 0x{0:X}, got 0x{1:X}.",
                                PassportUserPuid, refl_res.AAInfo.PassportPuid);
                        }
                        if (refl_res.AAInfo.LiveXuid != PassportLiveXuid)
                        {
                            throw new ModuleTestException("Expected AAInfo.LiveXuid to be 0x{0:X}, got 0x{1:X}.",
                                PassportLiveXuid, refl_res.AAInfo.LiveXuid);
                        }
                    }
                    else
                    {
                        ResponseVerification.CheckResponse(res, 401);
                    }
                }
            }

            [TestCase, Description("A valid whitelist is set.  Try different App Ids.")]
            [CompoundCase("Valid {0}",   (ulong)0x0000000000000001, true)]
            [CompoundCase("Valid {0}",   (ulong)0x0000000100000000, true)]
            [CompoundCase("Valid {0}",   (ulong)0x1000000000000000, true)]
            [CompoundCase("Valid {0}",   (ulong)0x8000000000000000, true)]
            [CompoundCase("Valid {0}",   (ulong)0xffffffffffffffff, true)]
            [CompoundCase("Invalid {0}", (ulong)0x0000000000000002, false)]
            [CompoundCase("Invalid {0}", (ulong)0x0000000100000001, false)]
            [CompoundCase("Invalid {0}", (ulong)0x1000000010000000, false)]
            [CompoundCase("Invalid {0}", (ulong)0x9000000000000000, false)]
            [CompoundCase("Invalid {0}", (ulong)0x0fffffffffffffff, false)]
            [CompoundCase("Invalid {0}", (ulong)0xfffffffffffffff0, false)]
            [CompoundCase("Invalid {0}", (ulong)0x00000000ffffffff, false)]
            [CompoundCase("Invalid {0}", (ulong)0xffffffff00000000, false)]
            [CompoundCase("Invalid {0}", (ulong)0x0000000000000000, false)]
            public class AppIdWhitelist: TestNode
            {
                public override void PreRun()
                {
                    OverrideAppIdList(new ulong[]{0x0000000000000001, 0x0000000100000000, 0x1000000000000000, 0x8000000000000000, 0xffffffffffffffff});
                }

                public override void Run()
                {
                    long appId=unchecked((long)(ulong)MyValues[0]);
                    bool expectSuccess=(bool)MyValues[1];

                    //get ticket
                    string ticket=AuthClientBase.GetAAPassportDelegationTicketSelfGen(PassportUserName, (long)PassportUserPuid, "xsts.test.xboxlive.com", "xbox.basic", appId, null);

                    //make request
                    HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                    HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, TEST_URI_REQUIRES_XUID);

                    req.Method="POST";
                    req.SetContentLengthAndBody("Here's some content.");
                    req.OtherHeaders.AddLast("Content-Type: text/xml");

                    req.OtherHeaders.AddFirst("Authorization: WLID1.0 d="+ticket);

                    http.SendRequest(req);

                    //check response
                    HttpClient.Response res=http.GetResponse();
                    if (res!=null)
                    {
                        Global.RO.Debug("Response: "+res.Status);
                    }

                    if (expectSuccess)
                    {
                        ResponseVerification.CheckResponse(res, 200);
                    }
                    else
                    {
                        ResponseVerification.CheckResponse(res, 401);
                    }
                }
            }

            [TestCase, Description("AppId whitelist has invalid entries.  The valid entry should still work.")]
            [CompoundCase("Valid {0}",   (ulong)1, true)]
            [CompoundCase("Invalid {0}", (ulong)0, false)]
            [CompoundCase("Invalid {0}", (ulong)2, false)]
            [CompoundCase("Invalid {0}", (ulong)10, false)]
            public class AppIdListWhitelistInvalidEntries: TestNode
            {
                public override void PreRun()
                {
                    OverrideAppIdList(new string[]{"Here", "are", "a", "bunch", "of", "bad", "entries", "where", "1", "of", "them", "is", "actually", "valid."});
                }

                public override void Run()
                {
                    long appId=unchecked((long)(ulong)MyValues[0]);
                    bool expectSuccess=(bool)MyValues[1];

                    //get ticket
                    string ticket=AuthClientBase.GetAAPassportDelegationTicketSelfGen(PassportUserName, (long)PassportUserPuid, "xsts.test.xboxlive.com", "xbox.basic", appId, null);

                    //make request
                    HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                    HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, TEST_URI_REQUIRES_XUID);

                    req.Method="POST";
                    req.SetContentLengthAndBody("Here's some content.");
                    req.OtherHeaders.AddLast("Content-Type: text/xml");

                    req.OtherHeaders.AddFirst("Authorization: WLID1.0 d=" + ticket);

                    http.SendRequest(req);

                    //check response
                    HttpClient.Response res=http.GetResponse();
                    if (res!=null)
                    {
                        Global.RO.Debug("Response: "+res.Status);
                    }

                    if (expectSuccess)
                    {
                        ResponseVerification.CheckResponse(res, 200);
                    }
                    else
                    {
                        ResponseVerification.CheckResponse(res, 401);
                    }
                }
            }

            [TestCase, Description("Validates that an expired delegation token is not accepted.")]
            public class ExpiredToken: TestNode
            {
                public override void PreRun()
                {
                    OverrideAppIdList(new ulong[]{123456});
                }

                public override void Run()
                {
                    //get ticket
                    string ticket=AuthClientBase.GetAAPassportDelegationTicketSelfGen(PassportUserName, (long)PassportUserPuid, "xsts.test.xboxlive.com", "xbox.basic", 123456, System.DateTime.UtcNow-new System.TimeSpan(0, 10, 0));

                    //make request
                    HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                    HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, TEST_URI_REQUIRES_XUID);

                    req.Method="POST";
                    req.SetContentLengthAndBody("Here's some content.");
                    req.OtherHeaders.AddLast("Content-Type: text/xml");

                    req.OtherHeaders.AddFirst("Authorization: WLID1.0 d=" + ticket);

                    http.SendRequest(req);

                    //check response
                    HttpClient.Response res=http.GetResponse();
                    if (res!=null)
                    {
                        Global.RO.Debug("Response: "+res.Status);
                    }

                    ResponseVerification.CheckResponse(res, 401);
                }
            }

            [TestCase, Description("Validates that an RPS Ticket cannot pretend to be a delegation token.")]
            public class RPSTicketInsteadOfDelegationToken: TestNode
            {
                public override void Run()
                {
                    //get ticket
                    string ticket=AuthClientBase.GetAAPassportTicket(PassportUserName, PassportUserPW, "LBI");

                    //make request
                    HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                    HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, TEST_URI_REQUIRES_XUID);

                    req.Method="POST";
                    req.SetContentLengthAndBody("Here's some content.");
                    req.OtherHeaders.AddLast("Content-Type: text/xml");

                    req.OtherHeaders.AddFirst("Authorization: WLID1.0 d=" + ticket);

                    http.SendRequest(req);

                    //check response
                    HttpClient.Response res=http.GetResponse();
                    if (res!=null)
                    {
                        Global.RO.Debug("Response: "+res.Status);
                    }

                    ResponseVerification.CheckResponse(res, 401);
                }
            }

            [TestCase, Description("Validates that a delegation token cannot pretend to be an RPS ticket.")]
            public class DelegationTokenInsteadOfRPSTicket: TestNode
            {
                public override void PreRun()
                {
                    OverrideAppIdList(new ulong[]{123456});
                }

                public override void Run()
                {
                    //get ticket
                    string ticket=AuthClientBase.GetAAPassportDelegationTicketSelfGen(PassportUserName, (long)PassportUserPuid, "xsts.test.xboxlive.com", "xbox.basic", 123456, null);

                    //make request
                    HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                    HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, TEST_URI_REQUIRES_XUID);

                    req.Method="POST";
                    req.SetContentLengthAndBody("Here's some content.");
                    req.OtherHeaders.AddLast("Content-Type: text/xml");

                    req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + ticket);

                    http.SendRequest(req);

                    //check response
                    HttpClient.Response res=http.GetResponse();
                    if (res!=null)
                    {
                        Global.RO.Debug("Response: "+res.Status);
                    }

                    ResponseVerification.CheckResponse(res, 401);
                }
            }

        }
    }
}

//These tests are shared by both the gateway test suite and the module test suite.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.UserAccount;
using ServerTestFramework.STS;

using xonline.common.config;
using xonline.common.protocol;
using xonline.common.service;

namespace PirateSGTest
{
    [TestGroup, Owner("johnmcp"), TestCasePriority(1)]
    [CompoundCase("GET", "GET")]
    [CompoundCase("POST", "POST")]
    public class SharedAAInfoTests: TestNode
    {
        //a valid passport user that's not a member of xbl
        public static readonly string NON_XBL_PASSPORT_NAME="xbltest-non-user@hotmail-int.com";
        public static readonly string NON_XBL_PASSPORT_PW="pyfgcrl";

        private static string _non_xbl_ticket = null;
        private static DateTime _non_xbl_ticket_got = DateTime.MinValue;
        private static readonly TimeSpan _non_xbl_ticket_expires = new TimeSpan(1, 0, 0);

        public static string NonXblPassportTicket
        {
            get
            {
                if ((DateTime.UtcNow - _non_xbl_ticket_got) > _non_xbl_ticket_expires)
                {
                    _non_xbl_ticket = AuthClientBase.GetAAPassportTicket(NON_XBL_PASSPORT_NAME, NON_XBL_PASSPORT_PW, "MBI");
                    _non_xbl_ticket_got = DateTime.UtcNow;
                }

                return _non_xbl_ticket;
            }
        }

        public const string SimplePath = "/testfd/Reflect/authsg/aainfo/simple";
        public const string AuthPath = "/testfd/Reflect/authsg/aainfo/auth";
        public const string SamlPath = "/testfd/Reflect/authsg/aainfo/saml";

        public const string TestFDQueryString = "?caller=authsg";

        // Properties that are allowed to have exceptions
        private static List<string> ExceptionalProperties = null;

        #region Setup And Utils

        /// <summary>
        /// Adds the TestFD Reflect parameters as a query string.
        /// </summary>
        public static void AddGetDataToRequest (HttpClient.Request req)
        {
            req.URI += TestFDQueryString;
        }

        //adds an acceptable POST content and headers to a request
        public static void AddPostDataToRequest(HttpClient.Request req)
        {
            req.Method="POST";

            TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();
            tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
            tfd_req.ActionValue = TestFdReflectorRequest.Action.Reflect;

            req.SetContentLengthAndBody(tfd_req.ToArray());
            req.OtherHeaders.AddLast("Content-Type: text/xml"); //xrlscan will be a @#$^% and block us without this
        }

        //
        [TestGroupSetup]
        public void GroupSetup()
        {
            if (ExceptionalProperties == null)
            {
                ExceptionalProperties = new List<string>();
                ExceptionalProperties.Add("GamerTag");
                ExceptionalProperties.Add("PlatformType");
                ExceptionalProperties.Add("CountryId");
            }

            //configure URIs to use
            SharedSetup.ConfigureUri(SimplePath, false);
            SharedSetup.ConfigureUri(AuthPath, true);
            SharedSetup.ConfigureUri(new ActiveAuthHttpConfig.PolicyEntry() { Path=SamlPath, AuthRequired=true, AuthHeader="XBL1.0" });

            SharedSetup.Reload();
        }

        #endregion //Setup And Utils


        #region Verification Logic

        public class AuthData
        {
            public enum AuthType
            {
                None, Passport, Saml
            }

            public AuthType Authorization = AuthType.None;
            public bool IsXblUser = false;
            public STSUtil.GetSecurityTicketParameters SamlTokenValues = null;
            public string CertDeviceId = null;
        }

        //Verifies that all the basics about a response are valid. (reflResponse is created from response if null)
        public static void VerifyResponseBasics(HttpClient.Request requestSent, HttpClient.Response response, ref TestFdReflectorResponse reflResponse)
        {
            //make reflResponse if needed
            if (response.Status==200)
            {
                if (reflResponse == null)
                {
                    reflResponse = new TestFdReflectorResponse();
                    reflResponse.ReadBytes(response.ContentBytes);
                }
            }

            //check some http basics
            ResponseVerification.CheckResponse(response);

            //check that the reflection contained what we sent
            if (reflResponse!=null && requestSent!=null)
            {
                ResponseVerification.VerifyOriginalRequest(reflResponse, requestSent);
            }
        }

        //Verifies that the extra headers that the module tacks on are present and sane
        public static void VerifyExtraHeaders (TestFdReflectorResponse reflResponse)
        {
#if !GatewayTests
            bool gotSGIPPort=false;
            bool gotServerPort=false;
#endif

            //check the headers (existance and super simple sanity)
            foreach (string s in reflResponse.HttpRequest.Headers.Dict.Keys)
            {
                if (s == "SGIPPort")
                {
#if !GatewayTests
                    gotSGIPPort = true;
#endif

                    string[] split = reflResponse.HttpRequest.Headers.Dict["SGIPPort"].Split(new char[] { ':' });
                    if (split.Length!=2)
                    {
                        Global.RO.Fatal(""+split.Length);
                        throw new UnexpectedTestResultException("SGIPPort header not in the expected format:\n"+s);
                    }

                    if (split[0].Trim().Length<7 || split[0].Trim().Length>15)
                    {
                        throw new UnexpectedTestResultException("IP portion of header seems wrong:\n"+s);
                    }

                    if (split[1].Trim().Length<1 || split[1].Trim().Length>5)
                    {
                        throw new UnexpectedTestResultException("Port portion of header seems wrong:\n"+s);
                    }

                    if (split[1].Trim()=="0")
                    {
                        throw new UnexpectedTestResultException("Port is 0 in header:\n"+s);
                    }
                }

                if (s == "ServerPort")
                {
#if !GatewayTests
                    gotServerPort = true;
#endif

                    ushort headerPort = ushort.Parse(reflResponse.HttpRequest.Headers.Dict["ServerPort"].Trim());
#if GatewayTests
                    ValueCheck.Test("ServerPort header value", AAGatewayTests.AAGatewayInfo.ReflectorPort, headerPort);
#else
                    ValueCheck.Test("ServerPort header value", ActiveAuthHttpConfig.GetServerPort(), headerPort);
#endif
                }
            }

#if !GatewayTests
            //
            if (!gotSGIPPort)
            {
                throw new UnexpectedTestResultException("Reflected headers did not contain SGIPPort");
            }

            if (!gotServerPort)
            {
                throw new UnexpectedTestResultException("Reflected headers did not contain ServerPort");
            }
#endif
        }

        //verifies AAInfo is sane
        public static void VerifyAAInfo (TestFdReflectorResponse reflResponse, AuthData authData)
        {
            Dictionary<string, string> aainfo = reflResponse.CallerSpecific.Dict;

            // pull out some values
            bool IsAAInfoAvailable = aainfo["IsActiveAuthAvailable"].ToLower() == "true";
            bool IsUserValid = aainfo["IsUserValid"].ToLower() == "true";

            //aa info being available should always be the opposite of whether it was a null value
            ValueCheck.Test("aainfo_available = !aainfo_nullity", !IsAAInfoAvailable,
                aainfo["IsAAInfoNull"].ToLower() == "true");

            //were there exceptions? never should be
            foreach (string key in aainfo.Keys)
            {
                if (key.EndsWith("Exception"))
                {
                    // 9 == "Exception".Length
                    if (!ExceptionalProperties.Contains(key.Substring(0, key.Length - 9)))
                    {
                        throw new UnexpectedTestResultException("Exception returned from reflector (" + key + "): \n" + aainfo[key]);
                    }
                }
            }

            //
            if (!IsAAInfoAvailable)
            {
                throw new UnexpectedTestResultException("We should always get AAInfo if the module lets us through.");
            }
            else
            {
#if GatewayTests
                ValueCheck.Test("AAInfo.IsMiddleTier for Gateway tests", "true", aainfo["IsMiddleTier"].ToLower());
                ValueCheck.Test("AAInfo.IsInternetTier for Gateway tests", "false", aainfo["IsInternetTier"].ToLower());
#elif ModuleTests
                ValueCheck.Test("AAInfo.IsMiddleTier for Module tests", "false", aainfo["IsMiddleTier"].ToLower());
                ValueCheck.Test("AAInfo.IsInternetTier for Module tests", "true", aainfo["IsInternetTier"].ToLower());
#endif

                //sanity checks on the IPs
                IPAddress inetIP = IPAddress.Parse(aainfo["IpAddressInternet"]);

                IPAddress origIP = IPAddress.Parse(aainfo["OriginatingIP"]);

                bool foundLocalIP = false;
                foreach (IPAddress ourIP in Dns.GetHostEntry("").AddressList)
                {
                    if (ourIP.Equals(inetIP))
                    {
                        foundLocalIP = true;
                    }
                }

                if (!foundLocalIP)
                {
                    throw new UnexpectedTestResultException("AAInfo.IpAddressInternet address was not one of the local client IPs.");
                }

#if ModuleTests
                if (!inetIP.Equals(origIP))
                {
                    throw new UnexpectedTestResultException("AAInfo Originating IP should have been the same as the Internet IP");
                }
#endif

                if (authData.Authorization == AuthData.AuthType.Passport)
                {
                    // check times from ticket; we don't know exact answers, but we can enforce some logical things
                    DateTime Now = DateTime.UtcNow;
                    DateTime IssueInstant = DateTime.Parse(aainfo["IssueInstant"]);
                    DateTime NotAfter = DateTime.Parse(aainfo["NotAfter"]);

                    if (IssueInstant >= NotAfter)
                    {
                        throw new UnexpectedTestResultException("AAInfo.IssueInstant is >= AAInfo.NotAfter");
                    }

                    // allow 5 minute time skew between client and server
                    if (Now.AddMinutes(5) <= IssueInstant)
                    {
                        throw new UnexpectedTestResultException("AAInfo.IssueInstant is after DateTime.UtcNow");
                    }

                    // allow 5 minute time skew between client and server
                    if (Now.AddMinutes(-5) >= NotAfter)
                    {
                        throw new UnexpectedTestResultException("AAInfo.NotAfter is before DateTime.UtcNow");
                    }
                    
                    // we should always have a PUID
                    if (aainfo["PassportPuid"] == "0")
                    {
                        throw new UnexpectedTestResultException("AAInfo.PassportPuid was 0");
                    }
                    
                    // make sure CID isn't PUID (at least, I think this should always be the case)
                    if (aainfo["PassportPuid"] == aainfo["PassportCId"])
                    {
                        throw new UnexpectedTestResultException("AAInfo.PassportPuid is equal to AAInfo.PassportCId");
                    }

                    // make sure gamertag and platform aren't present (aka, are exceptions)
                    if (!aainfo.ContainsKey("GamerTagException") || 
                        !aainfo["GamerTagException"].Contains(typeof(XRLExceptionWithoutEvent).FullName))
                    {
                        throw new UnexpectedTestResultException("AAInfo.GamerTag should throw an XRLExceptionWithoutEvent for WLID authorization.");
                    }

                    if (!aainfo.ContainsKey("PlatformTypeException") ||
                        !aainfo["PlatformTypeException"].Contains(typeof(XRLExceptionWithoutEvent).FullName))
                    {
                        throw new UnexpectedTestResultException("AAInfo.PlatformType should throw an XRLExceptionWithoutEvent for WLID authorization.");
                    }

                    //check on whether live-specific user stuff is correct
                    if (authData.IsXblUser)
                    {
                        if (!IsUserValid)
                        {
                            throw new UnexpectedTestResultException("AAInfo.IsUserValid was false for an Xbox Live user");
                        }

                        // sort of a double check since IsUserValid does this too
                        if (aainfo["LiveXuid"] == "0")
                        {
                            throw new UnexpectedTestResultException("AAInfo.LiveXuid was 0 when user was an Xbox Live user");
                        }
                        if (aainfo["LiveXuidFromXCache"] == "0")
                        {
                            throw new UnexpectedTestResultException("AAInfo.LiveXuidFromXCache was 0 when user was an xbox live user");
                        }
                        ValueCheck.Test("aainfo.LiveXuid == aainfo.LiveXuidFromXCache", aainfo["LiveXuidFromXCache"], aainfo["LiveXuid"]);

                        if (aainfo["CountryId"] == "0")
                        {
                            throw new UnexpectedTestResultException("AAInfo.CountryId was 0 when user was valid");
                        }

                        if (aainfo["HasPrivilege"].Length == 0)
                        {
                            throw new UnexpectedTestResultException("AAInfo has no priveleges for an xbox live user");
                        }
                    }
                    else
                    {
                        if (IsUserValid)
                        {
                            throw new UnexpectedTestResultException("AAInfo.IsUserValid was true for a NON-Xbox Live user");
                        }

                        if (aainfo["LiveXuid"] != "0")
                        {
                            throw new UnexpectedTestResultException("AAInfo.LiveXuid was " + aainfo["LiveXuid"] + " when user was NOT an xbox live user");
                        }
                        if (aainfo["LiveXuidFromXCache"] != "0")
                        {
                            throw new UnexpectedTestResultException("AAInfo.LiveXuidFromXCache was " + aainfo["LiveXuidFromXCache"] +
                                " when user was NOT an xbox live user");
                        }

                        if (aainfo["CountryId"] != "0")
                        {
                            throw new UnexpectedTestResultException("AAInfo.CountryId was " + aainfo["CountryId"] + " for a NON xbox live user");
                        }

                        if (aainfo["HasPrivilege"].Length != 0)
                        {
                            throw new UnexpectedTestResultException("AAInfo had '" + aainfo["HasPrivilege"] + "' priveleges for a NON xbox live user");
                        }
                    }
                }
                else if (authData.Authorization == AuthData.AuthType.Saml)
                {
                    STSUtil.GetSecurityTicketParameters gstp = authData.SamlTokenValues;

                    ValueCheck.Test("AAInfo.IssueInstant", gstp.NotBefore, System.DateTime.Parse(aainfo["IssueInstant"]), new System.TimeSpan(0, 0, 1));
                    ValueCheck.Test("AAInfo.NotAfter", gstp.NotAfter, System.DateTime.Parse(aainfo["NotAfter"]), new System.TimeSpan(0, 0, 1));
                    ValueCheck.Test("AAInfo.PassportPuid", gstp.Puid0.ToString(), aainfo["PassportPuid"]);
                    ValueCheck.Test("AAInfo.PassportCId", gstp.CID0.ToString(), aainfo["PassportCId"]);
                    ValueCheck.Test("AAInfo.GamerTag", gstp.Gamertag0.ToString(), aainfo["GamerTag"]);
                    ValueCheck.Test("AAInfo.PlatformType", gstp.PlatformType.ToString(), aainfo["PlatformType"]);
                    ValueCheck.Test("AAInfo.LiveXuid", gstp.Xuid0.ToString(), aainfo["LiveXuid"]);
                    ValueCheck.Test("AAInfo.IsUserValid", gstp.GenerateUserClaims && (gstp.Xuid0 != "0"), IsUserValid);
                    ValueCheck.Test("AAInfo.HasPrivilege", gstp.Privileges0.ToString(), aainfo["HasPrivilege"]);
                    ValueCheck.Test("AAInfo.LiveXuidFromXCache", gstp.Xuid0.ToString(), aainfo["LiveXuidFromXCache"]);

                    if (!aainfo.ContainsKey("CountryIdException") ||
                        !aainfo["CountryIdException"].Contains(typeof(XRLExceptionWithoutEvent).FullName))
                    {
                        throw new UnexpectedTestResultException("AAInfo.CountryId should throw an XRLExceptionWithoutEvent for XBL authorization.");
                    }
                }

                // cert thumbprint should match exactly (sort of, null -> "")
                ValueCheck.Test("AAInfo.CertDeviceId", (authData.CertDeviceId ?? ""), aainfo["CertDeviceId"]);

                //should always exist in an asp.net/http environment
                ValueCheck.Test("AAInfo.Current", "exists", aainfo["AAInfoCurrent"]);
            }
        }

        //Does all verification possible
        public static void VerifyEverythingPossible (int expectedStatus, HttpClient.Request requestSent, HttpClient.Response response, bool hasAAInfo, bool isXboxUser)
        {
            AuthData ad = new AuthData();
            ad.Authorization = (hasAAInfo ? AuthData.AuthType.Passport : AuthData.AuthType.None);
            ad.IsXblUser = isXboxUser;

            VerifyEverythingPossible(expectedStatus, requestSent, response, ad);
        }

        public static void VerifyEverythingPossible (int expectedStatus, HttpClient.Request requestSent, HttpClient.Response response, AuthData authData)
        {
            if (response == null)
            {
                throw new UnexpectedTestResultException("Expected a response.");
            }

            if (expectedStatus != response.Status)
            {
                throw new UnexpectedTestResultException("Expected " + expectedStatus + " but got " + response.Status + ": " + response.Reason);
            }

            VerifyEverythingPossible(requestSent, response, authData);
        }

        public static void VerifyEverythingPossible (HttpClient.Request requestSent, HttpClient.Response response, AuthData authData)
        {
            //basics
            TestFdReflectorResponse reflResponse = null;

            VerifyResponseBasics(requestSent, response, ref reflResponse);
            VerifyExtraHeaders(reflResponse);
            VerifyFlowtoken(requestSent, reflResponse);
            //aainfo and context checks
            if (reflResponse!=null)
            {
                VerifyAAInfo(reflResponse, authData);
                ResponseVerification.CheckPassportContext(reflResponse, authData.Authorization != AuthData.AuthType.None);
            }
        }

        public static void VerifyFlowtoken (HttpClient.Request requestSent, TestFdReflectorResponse reflResponse)
        {
            // if no request comes in to verify, we will just bail
            if (requestSent == null)
            {
                return;
            }

            //Get the received flowtoken
            string receivedStr = reflResponse.CallerSpecific.Dict["FlowToken"];
            if (receivedStr.StartsWith("FT"))
                receivedStr = receivedStr.Substring(2);

            ulong receivedVal;
            ulong expectedVal = 0; //Default

            if (!ulong.TryParse(receivedStr, out receivedVal))
            {
                throw new Exception("We got a junk flowtoken. Received: " + receivedStr);
            }

            foreach (string s in requestSent.OtherHeaders)
            {
                if (s.StartsWith("X-Floken:"))
                {

                    //Prepare the expected flowtoken
                    string[] kvp = s.Split(':');
                    string sentStr = kvp[1];

                    //Clean up the "FT"s
                    if (sentStr.StartsWith("FT"))
                        sentStr = sentStr.Substring(2);

                    //Parse out the numbers

                    if (!ulong.TryParse(sentStr, out expectedVal))
                    {
                        //Default
                        expectedVal = 0;
                    }


                    break;
                }
            }

            //In the case that nothing was sent, we validate that it is the default, 0.
            //This default might change and break stuff later oh no!
            if (receivedVal != expectedVal)
                throw new Exception(String.Format("Was looking for flowtoken: {0}, Obtained flowtoken:{1}",
                                                expectedVal.ToString("X16"), receivedVal.ToString("X16")));

        }

        #endregion //Verification Logic


        #region Tests

        [TestCase, Description("Simple flowtoken test case with groovy vibes.")]
        [CompoundCase("NoAuthRequired_FlowToken", "01311986")]
        [CompoundCase("NoAuthRequired_NoFlowToken", "")]
        [CompoundCase("NoAuthRequired_BadFlowToken", "JeepersCreepers.")]
        [CompoundCase("NoAuthRequired_NegativeFlowToken", "-1")]
        public class NoAuthRequired_FlowtokenCases : TestBase
        {
            protected override void Execute ()
            {
                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SimplePath);
                if ((string)Parent.Parent.MyValues[0] == "GET") AddGetDataToRequest(req);
                if ((string)Parent.Parent.MyValues[0] == "POST") AddPostDataToRequest(req);
                req.OtherHeaders.AddFirst(String.Format("X-Floken:{0}", MyValues[0].ToString()));

                http.SendRequest(req);
                VerifyEverythingPossible(200, req, http.GetResponse(), false, false);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [TestCase, Description("Simple Positive normal test case with good vibes")]
        public class NoAuthRequired_NoPassport: TestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SimplePath);
                if ((string)Parent.MyValues[0] == "GET") AddGetDataToRequest(req);
                if ((string)Parent.MyValues[0]=="POST") AddPostDataToRequest(req);

                http.SendRequest(req);
                VerifyEverythingPossible(200, req, http.GetResponse(), false, false);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [TestCase, Description("Simple Positive normal test case with good vibes")]
        public class NoAuthRequired_WithPassport: TestBase
        {
            protected override void Execute()
            {
                Global.RO.Debug("Making user...");
                KdcUser user=AuthContext.MakeNewGenericUser(true, true);
                string ticket=AuthClientBase.GetAAPassportTicket(user.Passport.UserName, user.Passport.Password, "MBI");

                //
                Global.RO.Debug("Doing request...");
                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SimplePath);
                if ((string)Parent.MyValues[0] == "GET") AddGetDataToRequest(req);
                if ((string)Parent.MyValues[0]=="POST") AddPostDataToRequest(req);
                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t="+ticket);

                http.SendRequest(req);
                VerifyEverythingPossible(200, req, http.GetResponse(), false, false);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [TestCase, Description("Valid passport, but the user isn't an xbox live user.")]
        public class AuthRequired_NonXblUser: TestBase
        {
            protected override void Execute()
            {
                ActiveAuthHttpClient client=new ActiveAuthHttpClient();
                client.PassportName=NON_XBL_PASSPORT_NAME;
                client.PassportPassword=NON_XBL_PASSPORT_PW;

                TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();
                tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                tfd_req.ActionValue = TestFdReflectorRequest.Action.Reflect;

                HttpClient.Response res;
                if ((string)Parent.MyValues[0] == "POST") res = client.PostPageRequest(AuthPath, tfd_req.ToArray(), "text/xml");
                else res = client.GetPageResponse(AuthPath + TestFDQueryString);
                
                VerifyEverythingPossible(200, null, res, true, false);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [TestCase, Description("Valid passport and user is an xbl user.")]
        public class AuthRequired_XblUser: TestBase
        {
            protected override void Execute()
            {
                Global.RO.Debug("Making user...");
                KdcUser user=AuthContext.MakeNewGenericUser(true, true);

                //
                Global.RO.Debug("Doing request...");
                ActiveAuthHttpClient client=new ActiveAuthHttpClient();
                client.PassportName=user.Passport.UserName;
                client.PassportPassword=user.Passport.Password;

                TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();
                tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                tfd_req.ActionValue = TestFdReflectorRequest.Action.Reflect;

                HttpClient.Response res;
                if ((string)Parent.MyValues[0] == "POST") res = client.PostPageRequest(AuthPath, tfd_req.ToArray(), "text/xml");
                else res = client.GetPageResponse(AuthPath + TestFDQueryString);
                
                VerifyEverythingPossible(200, null, res, true, true);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [TestCase, Description("Make a user... sign them into the kdc and activeauth... and verify that the priveleges match")]
        [CompoundCase("Silver", false)]
        [CompoundCase("Gold", true)]
        public class CompareToXkdcPrivileges: TestBase
        {
            protected override void Execute()
            {
                bool isGold=(bool)MyValues[0];

                //our crazy user
                Global.RO.Debug("Making "+(isGold?"gold":"silver")+" user...");
                KdcUser user=AuthContext.MakeNewGenericUser(true, isGold);

                //do activeauth
                Global.RO.Debug("Doing activeauth request...");
                ActiveAuthHttpClient client=new ActiveAuthHttpClient();
                client.PassportName=user.Passport.UserName;
                client.PassportPassword=user.Passport.Password;

                TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();
                tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                tfd_req.ActionValue = TestFdReflectorRequest.Action.Reflect;

                HttpClient.Response aares;
                if ((string)Parent.Parent.MyValues[0] == "POST") aares = client.PostPageRequest(AuthPath, tfd_req.ToArray(), "text/xml");
                else aares = client.GetPageResponse(AuthPath + TestFDQueryString);
                
                VerifyEverythingPossible(200, null, aares, true, true);
                TestFdReflectorResponse reflResponse = new TestFdReflectorResponse();
                reflResponse.ReadBytes(aares.ContentBytes);
                Dictionary<string, string> aainfo = reflResponse.CallerSpecific.Dict;

                //do kdc
                Global.RO.Debug("Doing xkdc request...");
                AuthContext ctx=new AuthContext(AuthContext.ClientTypes.Xenon);
                ctx.SetUser(user, 0);
                ctx.SetTitle(0xFFFF0072, 0, 0); //a title with no t_title_priveleges
                XkdcClient xkdc=new XkdcClient(ctx);
                xkdc.SignInXkdc();
                XkdcResult kdcres=ctx.ServiceCtxXe.GetXkdcResult();

                //now compare privileges
                ResultCode = TEST_RESULTS.PASSED;

                string[] privs = aainfo["HasPrivilege"].Split(',');

                for (int i=128; i<256; ++i)
                {
                    string ps = i.ToString();
                    bool hasp = false;
                    foreach (string p in privs)
                    {
                        if (p == ps)
                        {
                            hasp = true;
                            break;
                        }
                    }

                    if (kdcres.HasPrivilege(0, i) && !hasp)
                    {
                        ResultCode = TEST_RESULTS.FAILED;
                        Global.RO.Error("xkdc result has privilege "+i+" set but AAInfo doesn't.");
                    }

                    if (!kdcres.HasPrivilege(0, i) && hasp)
                    {
                        ResultCode = TEST_RESULTS.FAILED;
                        Global.RO.Error("AAInfo has privilege "+i+" set but xkdc result doesn't doesn't.");
                    }
                }
            }
        }

        [TestCase, Description("Verify that AAInfo data is correct when given a SAML token.")]
        [CompoundCase("Authorization", "Authorization")]
        [CompoundCase("X-Authorization", "X-Authorization")]
        public class BasicSAML : TestNode
        {
            public override void Run()
            {
                STSUtil.GetSecurityTicketParameters gstp = new STSUtil.GetSecurityTicketParameters();
                gstp.Certificate = STSUtil.GetStsSigningCertificate();
                string token = STSUtil.GetSecurityTicket(gstp);

                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SamlPath);
                if ((string)Parent.Parent.MyValues[0] == "GET") AddGetDataToRequest(req);
                if ((string)Parent.Parent.MyValues[0] == "POST") AddPostDataToRequest(req);
                req.OtherHeaders.AddFirst(MyValues[0].ToString() + ": XBL1.0 x=" + token);

                http.SendRequest(req);
                VerifyEverythingPossible(200, req, http.GetResponse(), new AuthData() { Authorization=AuthData.AuthType.Saml, SamlTokenValues=gstp });
            }
        }

        [TestCase, Description("Valid, self-generated passport, but the user isn't an xbox live user.")]
        public class TicketGen_NonXblUser : TestNode
        {
            public override void Run()
            {
                string ticket = AuthClientBase.GetAAPassportTicketSelfGen(NON_XBL_PASSPORT_NAME, unchecked((long)(XOn.XboxId.UserBase - 1)));

                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), AuthPath);
                if ((string)Parent.MyValues[0] == "GET") AddGetDataToRequest(req);
                if ((string)Parent.MyValues[0] == "POST") AddPostDataToRequest(req);
                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + ticket);

                http.SendRequest(req);
                VerifyEverythingPossible(200, req, http.GetResponse(), true, false);
            }
        }

        [TestCase, Description("Valid, self-generated passport, and the user is an xbox live user.")]
        public class TicketGen_XblUser : TestNode
        {
            public override void Run()
            {
                ServerTestFramework.Database.UserEditor ue = ServerTestFramework.Database.UserEditor.CreateNew();
                ue.LinkPassport((ulong)ue.UserPassportPuid);
                string ticket = AuthClientBase.GetAAPassportTicketSelfGen(ue.Gamertag, ue.UserPassportPuid);

                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), AuthPath);
                if ((string)Parent.MyValues[0] == "GET") AddGetDataToRequest(req);
                if ((string)Parent.MyValues[0] == "POST") AddPostDataToRequest(req);
                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + ticket);

                http.SendRequest(req);
                VerifyEverythingPossible(200, req, http.GetResponse(), true, true);
            }
        }

        [TestCase, Description("An xbox user with a generated ticket from varying WLID sites.")]
        [CompoundCase("{0}", "kdc.xblob.xboxlive.com")]
        [CompoundCase("{0}", "xuacs.xblob.xboxlive.com")]
        [CompoundCase("{0}", "kdc.xboxlive.com")]
        [CompoundCase("{0}", "xuacs.cert.xboxlive.com")]
        [CompoundCase("{0}", "kdc.test.xboxlive.com")]
        [CompoundCase("{0}", "xuacs.test.xboxlive.com")]
        [CompoundCase("{0}", "live.test.xbox.com")]
        [CompoundCase("{0}", "live.dev.xbox.com")]
        [CompoundCase("{0}", "live.stress2.xbox.com")]
        [CompoundCase("{0}", "live.stress.xbox.com")]
        [CompoundCase("{0}", "live.part.xbox.com")]
        [CompoundCase("{0}", "live.cert.xbox.com")]
        public class TicketGen_Multisite : TestNode
        {
            public override void Run ()
            {
                // get our WLID site and the valid ones
                string rpsSite = (string)MyValues[0];
                string[] validAASites = Global.XEnv.MultiSettingRead(MultiSetting.aamodule_rpsSiteNames);
                IEnumerable<uint> validAASiteNumbers = validAASites.Select(site => AuthClientBase.ConvertSiteNameToNumber(site));
                bool siteIsValid = validAASiteNumbers.Contains(AuthClientBase.ConvertSiteNameToNumber(rpsSite));

                ServerTestFramework.Database.UserEditor ue = ServerTestFramework.Database.UserEditor.CreateNew();
                ue.LinkPassport((ulong)ue.UserPassportPuid);
                string ticket = AuthClientBase.GetAAPassportTicketSelfGen(ue.Gamertag, ue.UserPassportPuid, rpsSite);

                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), AuthPath);
                if ((string)Parent.Parent.MyValues[0] == "GET") AddGetDataToRequest(req);
                if ((string)Parent.Parent.MyValues[0] == "POST") AddPostDataToRequest(req);
                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + ticket);

                http.SendRequest(req);
                HttpClient.Response resp = http.GetResponse();

                if (siteIsValid)
                {
                    VerifyEverythingPossible(200, req, resp, true, true);
                }
                else
                {
                    ValueCheck.TestNotNull("HTTP Response", resp);
                    ValueCheck.Test("HTTP Response Status", 401, resp.Status);
                }
            }
        }

        #endregion //Tests
    };
};

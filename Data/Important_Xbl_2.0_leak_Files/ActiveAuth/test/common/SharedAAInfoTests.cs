//These tests are shared by both the gateway test suite and the module test suite.

using System;
using System.Net;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.UserAccount;

namespace PirateSGTest
{
    [TestGroup, Owner("LukeL"), TestCasePriority(1)]
    [CompoundCase("GET", "GET")]
    [CompoundCase("POST", "POST")]
    public class SharedAAInfoTests : TestNode
    {
        //a valid passport user that's not a member of xbl
        public static readonly string NON_XBL_PASSPORT_NAME = "xbltest-non-user@hotmail-int.com";
        public static readonly string NON_XBL_PASSPORT_PW = "pyfgcrl";

        //URIs used by tests
#if !GatewayTests
        public const string SHARED_URI_SIMPLE="/AAIFDReflector/test/aainfo/simple";
        public const string SHARED_URI_AUTH="/AAIFDReflector/test/aainfo/auth";
#else
        public const string SHARED_URI_SIMPLE="/test/aainfo/simple";
        public const string SHARED_URI_AUTH="/test/aainfo/auth";
#endif

        #region Setup And Utils

        //adds an acceptable POST content and headers to a request
        public static void AddPostDataToRequest (HttpClient.Request req)
        {
            req.Method = "POST";
            req.SetContentLengthAndBody("Postin' a string.  Stringin' a web.  Webbin' a post.");
            req.OtherHeaders.AddLast("Content-Type: text/xml"); //xrlscan will be a @#$^% and block us without this
        }

        //
        [TestGroupSetup]
        public void GroupSetup ()
        {
            //configure URIs to use
            SharedSetup.ConfigureUri(SHARED_URI_SIMPLE, false);
            SharedSetup.ConfigureUri(SHARED_URI_AUTH, true);

            SharedSetup.Reload();
        }

        #endregion //Setup And Utils


        #region Verification Logic

        //Verifies that all the basics about a response are valid. (reflResponse is created from response if null)
        public static void VerifyResponseBasics (HttpClient.Request requestSent, HttpClient.Response response, AAReflectorResponse reflResponse)
        {
            //make reflResponse if needed
            if (response.Status == 200)
            {
                if (reflResponse == null) reflResponse = AAReflectorResponse.Create(response);
            }

            //check some http basics
            ResponseVerification.CheckResponse(response);

            //check that the reflection contained what we sent
            if (reflResponse != null && requestSent != null)
            {
                ResponseVerification.VerifyOriginalRequest(reflResponse, requestSent);
            }
        }

        //Verifies that the extra headers that the module tacks on are present and sane
        public static void VerifyExtraHeaders (AAReflectorResponse reflResponse)
        {
#if !GatewayTests
            bool gotSGIPPort = false;
            bool gotServerPort = false;
#endif

            //check the headers (existance and super simple sanity)
            foreach (string s in reflResponse.HttpRequest.OtherHeaders)
            {
                if (s.StartsWith("SGIPPort:"))
                {
#if !GatewayTests
                    gotSGIPPort = true;
#endif

                    string[] split = s.Split(new char[] { ':' });
                    if (split.Length != 3)
                    {
                        Global.RO.Fatal("" + split.Length);
                        throw new UnexpectedTestResultException("SGIPPort header not in the expected format:\n" + s);
                    }

                    if (split[1].Trim().Length < 7 || split[1].Trim().Length > 15)
                    {
                        throw new UnexpectedTestResultException("IP portion of header seems wrong:\n" + s);
                    }

                    if (split[2].Trim().Length < 1 || split[2].Trim().Length > 5)
                    {
                        throw new UnexpectedTestResultException("Port portion of header seems wrong:\n" + s);
                    }

                    if (split[2].Trim() == "0")
                    {
                        throw new UnexpectedTestResultException("Port is 0 in header:\n" + s);
                    }
                }

                if (s.StartsWith("ServerPort"))
                {
#if !GatewayTests
                    gotServerPort = true;
#endif

                    string[] split = s.Split(new char[] { ':' });
                    if (split.Length != 2)
                    {
                        throw new UnexpectedTestResultException("ServerPort header not in the expected format:\n" + s);
                    }

                    ushort headerPort = ushort.Parse(split[1].Trim());
#if GatewayTests
                    ValueCheck.Test("ServerPort header value", AAGatewayTests.AAGatewayTestBase.ReflectorPort, headerPort);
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
        public static void VerifyAAInfo (AAReflectorResponse reflResponse, bool isXboxUser)
        {
            ReflectedAAInfo aainfo = reflResponse.AAInfo;

            //aa info being available should always be the opposite of whether it was a null value
            ValueCheck.Test("aainfo_available = !aainfo_nullity", !aainfo.IsAAInfoAvailable, aainfo.IsAAInfoNull);

            //were there exceptions? never should be
            if (aainfo.ReturnedExceptions != null)
            {
                throw new UnexpectedTestResultException("Exceptions returned from reflector: \n" + aainfo.ReturnedExceptions);
            }

            //
            if (aainfo.IsAAInfoAvailable)
            {
#if GatewayTests
                ValueCheck.IsTrue(aainfo.IsMiddleTier, "AAInfo.IsMiddleTier for Gateway tests");
                ValueCheck.IsFalse(aainfo.IsInternetTier, "AAInfo.IsInternetTier for Gateway tests");
#elif ModuleTests
                ValueCheck.IsTrue(aainfo.IsInternetTier, "AAInfo.IsInternetTier for Module tests");
                ValueCheck.IsFalse(aainfo.IsMiddleTier, "AAInfo.IsMiddleTier for Module tests");
#endif

                //sanity checks on the IPs
                IPAddress inetIP = IPAddress.Parse(aainfo.IpAddressInternet);

                IPAddress origIP = IPAddress.Parse(aainfo.OriginatingIP);

#if ModuleTests
                if (!inetIP.Equals(origIP))
                {
                    throw new UnexpectedTestResultException("AAInfo Originating IP should have been the same as the Internet IP");
                }
#endif

                //check on the user stuff
                if (aainfo.IsUserValid)
                {
                    if (aainfo.PassportPuid == 0)
                    {
                        throw new UnexpectedTestResultException("AAInfo.PassportPuid was 0 when user was valid");
                    }

                    //check on whether live-specific user stuff is correct
                    if (isXboxUser)
                    {
                        if (aainfo.LiveXuid == 0)
                        {
                            throw new UnexpectedTestResultException("AAInfo.LiveXuid was 0 when user was an xbox live user");
                        }
                        if (aainfo.LiveXuidFromXCache == 0)
                        {
                            throw new UnexpectedTestResultException("AAInfo.LiveXuidFromXCache was 0 when user was an xbox live user");
                        }
                        ValueCheck.Test("aainfo.LiveXuid == aainfo.LiveXuidFromXCache", aainfo.LiveXuidFromXCache, aainfo.LiveXuid);

                        if (aainfo.CountryId == 0)
                        {
                            throw new UnexpectedTestResultException("AAInfo.CountryId was 0 when user was valid");
                        }

                        if (aainfo.Privileges.Length == 0)
                        {
                            throw new UnexpectedTestResultException("AAInfo has no priveleges for an xbox live user");
                        }
                    }
                }

                //if there is no user or no xbl user, check that we have no stuff
                if (!aainfo.IsUserValid || (aainfo.IsUserValid && !isXboxUser))
                {
                    if (aainfo.LiveXuid != 0)
                    {
                        throw new UnexpectedTestResultException("AAInfo.LiveXuid was " + aainfo.LiveXuid + " when user was NOT an xbox live user");
                    }
                    if (aainfo.LiveXuidFromXCache != 0)
                    {
                        throw new UnexpectedTestResultException("AAInfo.LiveXuidFromXCache was " + aainfo.LiveXuid + " when user was NOT an xbox live user");
                    }

                    if (aainfo.CountryId != 0)
                    {
                        throw new UnexpectedTestResultException("AAInfo.CountryId was " + aainfo.CountryId + " for a NON xbox live user");
                    }

                    if (aainfo.Privileges.Length != 0)
                    {
                        throw new UnexpectedTestResultException("AAInfo had " + aainfo.Privileges.Length + " priveleges for a NON xbox live user");
                    }
                }

                //should always exist in an asp.net/http environment
                ValueCheck.Test("AAInfo.Current", "exists", aainfo.AAInfoCurrent);
            }
        }

        //Does all verification possible
        public static void VerifyEverythingPossible (int expectedStatus, HttpClient.Request requestSent, HttpClient.Response response, bool isPassport, bool isXboxUser)
        {
            if (response == null)
            {
                throw new UnexpectedTestResultException("Expected a response.");
            }

            if (expectedStatus != response.Status)
            {
                throw new UnexpectedTestResultException("Expected " + expectedStatus + " but got " + response.Status + ": " + response.Reason);
            }

            VerifyEverythingPossible(requestSent, response, isPassport, isXboxUser);
        }
        public static void VerifyEverythingPossible (HttpClient.Request requestSent, HttpClient.Response response, bool isPassport, bool isXboxUser)
        {
            //basics
            AAReflectorResponse reflResponse = AAReflectorResponse.Create(response);
            VerifyResponseBasics(requestSent, response, reflResponse);
            VerifyExtraHeaders(reflResponse);

            //passport means having aainfo
            /*if (!isPassport) //no it doesn't
            {
                if (reflResponse.AAInfo.IsAAInfoAvailable || !reflResponse.AAInfo.IsAAInfoNull)
                {
                    throw new UnexpectedTestResultException("We did not use passport auth, but got AAInfo.  That shouldn't happen.");
                }
            }
            else
            {
                if (!reflResponse.AAInfo.IsAAInfoAvailable || reflResponse.AAInfo.IsAAInfoNull)
                {
                    throw new UnexpectedTestResultException("We used passport auth, but did not get AAInfo.  That shouldn't happen.");
                }
            }*/

            //aainfo and context checks
            if (reflResponse != null)
            {
                VerifyAAInfo(reflResponse, isXboxUser);
                ResponseVerification.CheckPassportContext(reflResponse, isPassport);

#if !GatewayTests
                //context must match aainfo for passport puid
                if (isPassport)
                {
                    ulong conPuid = ulong.Parse((reflResponse.GetContextValues("AAInfo_PassportPuid")[0]).Trim());
                    ulong aaiPuid = reflResponse.AAInfo.PassportPuid;

                    if (conPuid != aaiPuid)
                    {
                        throw new UnexpectedTestResultException("passport puid did not match, between context and aainfo");
                    }
                }
                else //didn't use passport
                {
                    if (reflResponse.AAInfo.PassportPuid != 0)
                    {
                        throw new UnexpectedTestResultException("AAInfo.PassportPuid was " + reflResponse.AAInfo.PassportPuid + " when user was not valid");
                    }
                }
#endif
            }
        }

        #endregion //Verification Logic


        #region Tests

        [TestCase, Description("Simple Positive normal test case with good vibes")]
        public class NoAuthRequired_NoPassport : TestBase
        {
            protected override void Execute ()
            {
                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SHARED_URI_SIMPLE);
                if ((string)Parent.MyValues[0] == "POST") AddPostDataToRequest(req);

                http.SendRequest(req);
                VerifyEverythingPossible(200, req, http.GetResponse(), false, false);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [TestCase, Description("Simple Positive normal test case with good vibes")]
        public class NoAuthRequired_WithPassport : TestBase
        {
            protected override void Execute ()
            {
                Global.RO.Debug("Making user...");
                KdcUser user = AuthContext.MakeNewGenericUser(true, true);
                string ticket = AuthClientBase.GetAAPassportTicket(user.Passport.UserName, user.Passport.Password, "MBI");

                //
                Global.RO.Debug("Doing request...");
                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SHARED_URI_SIMPLE);
                if ((string)Parent.MyValues[0] == "POST") AddPostDataToRequest(req);
                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + ticket);

                http.SendRequest(req);
                VerifyEverythingPossible(200, req, http.GetResponse(), false, false);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [TestCase, Description("Valid passport, but the user isn't an xbox live user.")]
        public class AuthRequired_NonXblUser : TestBase
        {
            protected override void Execute ()
            {
                ActiveAuthHttpClient client = new ActiveAuthHttpClient();
                client.PassportName = NON_XBL_PASSPORT_NAME;
                client.PassportPassword = NON_XBL_PASSPORT_PW;

                HttpClient.Response res;
                if ((string)Parent.MyValues[0] == "POST") res = client.PostPageRequest(SHARED_URI_AUTH, new byte[] { 1, 2, 3 }, "text/xml");
                else res = client.GetPageResponse(SHARED_URI_AUTH);

                VerifyEverythingPossible(200, null, res, true, false);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [TestCase, Description("Valid passport and user is an xbl user.")]
        public class AuthRequired_XblUser : TestBase
        {
            protected override void Execute ()
            {
                Global.RO.Debug("Making user...");
                KdcUser user = AuthContext.MakeNewGenericUser(true, true);

                //
                Global.RO.Debug("Doing request...");
                ActiveAuthHttpClient client = new ActiveAuthHttpClient();
                client.PassportName = user.Passport.UserName;
                client.PassportPassword = user.Passport.Password;

                HttpClient.Response res;
                if ((string)Parent.MyValues[0] == "POST") res = client.PostPageRequest(SHARED_URI_AUTH, new byte[] { 1, 2, 3 }, "text/xml");
                else res = client.GetPageResponse(SHARED_URI_AUTH);

                VerifyEverythingPossible(200, null, res, true, true);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [TestCase, Description("Make a user... sign them into the kdc and activeauth... and verify that the priveleges match")]
        [CompoundCase("Silver", false)]
        [CompoundCase("Gold", true)]
        public class CompareToXkdcPrivileges : TestBase
        {
            protected override void Execute ()
            {
                bool isGold = (bool)MyValues[0];

                //our crazy user
                Global.RO.Debug("Making " + (isGold ? "gold" : "silver") + " user...");
                KdcUser user = AuthContext.MakeNewGenericUser(true, isGold);

                System.Threading.Thread.Sleep(5000);

                //do activeauth
                Global.RO.Debug("Doing activeauth request...");
                ActiveAuthHttpClient client = new ActiveAuthHttpClient();
                client.PassportName = user.Passport.UserName;
                client.PassportPassword = user.Passport.Password;

                HttpClient.Response aares;
                if ((string)Parent.Parent.MyValues[0] == "POST") aares = client.PostPageRequest(SHARED_URI_AUTH, new byte[] { 1, 2, 3 }, "text/xml");
                else aares = client.GetPageResponse(SHARED_URI_AUTH);

                VerifyEverythingPossible(200, null, aares, true, true);
                AAReflectorResponse reflResponse = AAReflectorResponse.Create(aares);
                ReflectedAAInfo aainfo = reflResponse.AAInfo;

                //do kdc
                Global.RO.Debug("Doing xkdc request...");
                AuthContext ctx = new AuthContext(AuthContext.ClientTypes.Xenon);
                ctx.SetUser(user, 0);
                ctx.SetTitle(0xFFFF0072, 0, 0); //a title with no t_title_priveleges
                XkdcClient xkdc = new XkdcClient(ctx);
                xkdc.SignInXkdc();
                XkdcResult kdcres = ctx.ServiceCtxXe.GetXkdcResult();

                //now compare privileges
                ResultCode = TEST_RESULTS.PASSED;

                for (int i = 128; i < 256; ++i)
                {
                    if (kdcres.HasPrivilege(0, i) && !aainfo.HasPrivilege(i))
                    {
                        ResultCode = TEST_RESULTS.FAILED;
                        Global.RO.Error("xkdc result has privilege " + i + " set but AAInfo doesn't.");
                    }

                    if (!kdcres.HasPrivilege(0, i) && aainfo.HasPrivilege(i))
                    {
                        ResultCode = TEST_RESULTS.FAILED;
                        Global.RO.Error("AAInfo has privilege " + i + " set but xkdc result doesn't doesn't.");
                    }
                }
            }
        }

        #endregion //Tests
    };
};

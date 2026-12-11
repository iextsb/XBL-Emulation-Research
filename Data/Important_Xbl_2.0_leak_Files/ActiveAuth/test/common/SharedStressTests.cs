//These tests are shared by both the gateway test suite and the module test suite.

using System;
using System.Net;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Net.Cache;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.Utilities.AsyncUtils;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.UserAccount;
using ServerTestFramework.LiveService.XSTS;

using AATest;

using xonline.common.protocol;

using Microsoft.IdentityModel.Tokens.Saml2;
using Microsoft.XboxLive.Auth.Claims;

namespace PirateSGTest
{
    public partial class SharedStressTests: TestNode
    {
        #region Setup

        public const string StressPrependPath = "/testfd/Reflect/authsg/stress/";
        public const string SimpleStressPath = StressPrependPath + "simple";
        public const string SslStressPath = StressPrependPath + "ssl";
        public const string AuthStressPath = StressPrependPath + "auth";
        public const string SamlAuthStressPath = StressPrependPath + "samlauth";
        public const string RequiresXuidStressPath = StressPrependPath + "requiresxuid";
        public const string Throttle10By4StressPath = StressPrependPath + "throttle10by4";

        //premade data
        private static int largeDataSize = 40 * 1024;
        public static byte[] largeDataUpAndDown; //the request body blob
        public static byte[] reqSimplelargeDataUpAndDown; //the full binaryized request

        //your suite's InitializeStress function should call this
        public static void SetupStress()
        {
            //SSL tests use .NET's web client.  That thing restricts us to 2 connections at once by default... which is rediculous
            ServicePointManager.DefaultConnectionLimit = 10000;
            ServicePointManager.ServerCertificateValidationCallback += SharedSSLTests.AllGood;

            //premade data chunks to set up
            largeDataUpAndDown = new byte[largeDataSize];

            TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();
            tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
            tfd_req.ActionValue = TestFdReflectorRequest.Action.OutputBody;
            tfd_req.Param = largeDataSize;

            tfd_req.WriteStream(new System.IO.MemoryStream(largeDataUpAndDown));

            HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SimpleStressPath);
            req.Method = "POST";
            req.ContentLength = largeDataUpAndDown.Length.ToString();
            req.Content = largeDataUpAndDown;
            req.OtherHeaders.AddLast("Content-Type: text/xml"); //xrlscan will be a @#$^% and block us without this
            reqSimplelargeDataUpAndDown = req.ToBytes();

            //configure URIs to use
            SharedSetup.ConfigureUri(SimpleStressPath, false);
            SharedSetup.ConfigureUri(SslStressPath, false, true);
            SharedSetup.ConfigureUri(AuthStressPath, true);
            SharedSetup.ConfigureUri(new ActiveAuthHttpConfig.PolicyEntry() 
                { Path = SamlAuthStressPath, AuthRequired = true, AuthHeader = "XBL1.0", SSLRequired = true, RequiresClientCert = true });
            SharedSetup.ConfigureUri(StressPrependPath + "sslauth", true, true);
            SharedSetup.ConfigureUri(StressPrependPath + "antidos", false, false, true);
            SharedSetup.ConfigureUri(RequiresXuidStressPath, true, "MBI", false, false, true, false, 0, 0);
            SharedSetup.ConfigureUri(Throttle10By4StressPath, true, "MBI", false, false, false, true, 10, 4);

            if (!ThrottleHistoryTracker.TEST_POLICIES.ContainsKey(Throttle10By4StressPath))
            {
                ThrottleHistoryTracker.TEST_POLICIES.Add(Throttle10By4StressPath,
                    new ActiveAuthHttpConfig.PolicyEntry(Throttle10By4StressPath, true, "MBI", false, false, false, true, 10, 4));
            }

#if GatewayTests
            for (int i = 0; i < StressVariantCount; ++i)
            {
                SharedSetup.ConfigureUri(StressVariantBasePath + i.ToString(), false);
            }
#endif

            SharedSetup.Reload();
        }

        public static void EndStress ()
        {
            ServicePointManager.ServerCertificateValidationCallback -= SharedSSLTests.AllGood;
        }

        #endregion //Setup

        #region PassportCache

        //represents an entry in passport ticket cache
        public class CachedTicket
        {
            public string Ticket;
            public string UserName;
            public string Password;
            public long Puid;
            public DateTime LastUseTime;
            public DateTime ExpireTime;
        };

        //
        public static TimeSpan PPCacheMinExpireTime=new TimeSpan(2,0,0); //At 2 hours there's a chance we'll toss it out
        public static TimeSpan PPCacheMaxExpireTime=new TimeSpan(3,0,0); //By 3 hours we'll have tossed it out for sure
        
        public static TimeSpan PPCacheUseTime=new TimeSpan(0,0,2);   //Single cached ticket used no more than once every this often

        public static CachedTicket GetCachedPassportTicket (bool realUser)
        {
            return GetCachedPassportTicket(realUser ? TicketCache.XblUser : TicketCache.NonUser);
        }

        public static CachedTicket GetCachedPassportTicket (TicketCache ticketCache)
        {
            LinkedList<CachedTicket> cache = null;
            
            switch (ticketCache)
            {
                case TicketCache.XblUser: cache = TicketCacheXblUser; break;
                case TicketCache.NonUser: cache = TicketCacheNonUser; break;
                case TicketCache.Saml: cache = TicketCacheSaml; break;
                case TicketCache.Xsts: cache = TicketCacheXsts; break;
            }

            CachedTicket ct = null;
            bool new_realuser = false;
            DateTime now = DateTime.UtcNow;

            //the cache is sorted such that the oldest-used are at the front
            lock (cache)
            {
                //go through the cache starting at the front and look for one that we can use
                if (cache.Count > 0)
                {
                    CachedTicket t = cache.First.Value;

                    //if it's expired, toss it out
                    if (now > t.ExpireTime)
                    {
                        Global.RO.Debug("Ticket Expired - Refreshing cache. t="+t.Ticket.Substring(0,8)+"...");
                        cache.RemoveFirst();
                        ct = t;
                        goto ticketRefresh;
                    }

                    //if it's use time is too soon, our cache isn't big enough
                    if (now - t.LastUseTime < PPCacheUseTime)
                    {
                        // this attempts to make the 30 second wait for real users not screw up the 'sorted' list
                        cache.RemoveFirst();
                        cache.AddLast(t);
                    }
                    else
                    {
                        //else this one is right for use, so move it to the end
                        cache.RemoveFirst();
                        t.LastUseTime = now;
                        cache.AddLast(t);
                        return t;
                    }
                }
            }

            //couldn't find a cached one to use, so get a new one
            switch (ticketCache)
            {
                case TicketCache.XblUser:
                {
                    new_realuser = true;
                    ServerTestFramework.Database.UserEditor ue = ServerTestFramework.Database.UserEditor.CreateNew();
                    ue.LinkPassport((ulong)ue.UserPassportPuid);

                    ct = new CachedTicket();
                    ct.Puid = ue.UserPassportPuid;
                    ct.UserName = "SelfGen" + ct.Puid.ToString() + "@live-int.com";
                    ct.Password = "doesnt really have a password";
                }
                break;

                case TicketCache.NonUser:
                {
                    // a non user is just a random puid and name
                    ct = new CachedTicket();
                    ct.Puid = unchecked((long)RandomEx.GlobalRandGen.GenerateRandomPuid());
                    ct.UserName = "SelfGen" + ct.Puid.ToString() + "@live-int.com";
                    ct.Password = "doesnt really have a password";
                }
                break;

                case TicketCache.Saml:
                case TicketCache.Xsts:
                {
                    ct = new CachedTicket();
                }
                break;
            }

        ticketRefresh:
            // because we may have just waited a long time for creating a user
            now = DateTime.UtcNow;

            switch (ticketCache)
            {
                case TicketCache.XblUser:
                case TicketCache.NonUser:
                    ct.Ticket = AuthClientBase.GetAAPassportTicketSelfGen(ct.UserName, ct.Puid);
                    break;

                case TicketCache.Saml:
                    {
                        ServerTestFramework.STS.STSUtil.GetSecurityTicketParameters gstp = 
                            new ServerTestFramework.STS.STSUtil.GetSecurityTicketParameters();
                        gstp.Certificate = SamlSigningCertificate;
                        gstp.DeviceID = SSLAuthSaml.GetCertDeviceId();
                        gstp.NotAfter = DateTime.UtcNow.AddHours(4);
                        ct.Ticket = ServerTestFramework.STS.STSUtil.GetSecurityTicket(gstp);
                    }
                    break;

                case TicketCache.Xsts:
                    {
                        XSTSSaml2Token token = new XSTSSaml2Token(XstsUtil.GetXstsSigningCertificate());

                        token.GenerateXboxLiveClaims();

                        // randomize title id and platform
                        foreach (Saml2Attribute attr in ((Saml2AttributeStatement)token.Assertion.Statements[0]).Attributes)
                        {
                            if (attr.Name == AuthClaimTypes.TitleId)
                            {
                                attr.Values.Clear();
                                attr.Values.Add((0xFFFE0000 + RandomEx.GlobalRandGen.Next(100)).ToString());
                            }
                            else if (attr.Name == AuthClaimTypes.DeviceType)
                            {
                                attr.Values.Clear();
                                switch (RandomEx.GlobalRandGen.Next(4))
                                {
                                    case 0: attr.Values.Add(AuthDeviceTypes.PC); break;
                                    case 1: attr.Values.Add(AuthDeviceTypes.Web); break;
                                    case 2: attr.Values.Add(AuthDeviceTypes.WindowsPhone7); break;
                                    default: attr.Values.Add(AuthDeviceTypes.Xbox360); break;
                                }
                            }
                        }

                        token.Assertion.IssueInstant = DateTime.UtcNow;
                        token.Assertion.Conditions.AudienceRestrictions.Clear();
                        token.Assertion.Conditions.AudienceRestrictions.Add(
                            new Microsoft.IdentityModel.Tokens.Saml2.Saml2AudienceRestriction(
                                new Uri("http://testfdxsts")));
                        token.Assertion.Conditions.NotBefore = DateTime.UtcNow.AddMinutes(-5);
                        token.Assertion.Conditions.NotOnOrAfter = DateTime.UtcNow.AddHours(4);
                        token.Encrypt = true;

                        ct.Ticket = token.ToString();
                    }
                    break;
            }
            ct.ExpireTime = now + PPCacheMinExpireTime + new System.TimeSpan(0, 0, 
                (int)((float)ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextDouble() * 
                (PPCacheMaxExpireTime.TotalSeconds - PPCacheMinExpireTime.TotalSeconds)));
            ct.LastUseTime = now.AddSeconds(new_realuser ? 30.0 : 0.0);

            //Global.RO.Debug("Now="+System.DateTime.Now+"  Expire="+newTicket.ExpireTime);

            lock (cache)
            {
                cache.AddLast(ct);
            }

            return (new_realuser ? null : ct);
        }

        //ticket cache lists
        protected static LinkedList<CachedTicket> TicketCacheXblUser=new LinkedList<CachedTicket>();
        protected static LinkedList<CachedTicket> TicketCacheNonUser=new LinkedList<CachedTicket>();
        protected static LinkedList<CachedTicket> TicketCacheSaml = new LinkedList<CachedTicket>();
        protected static LinkedList<CachedTicket> TicketCacheXsts = new LinkedList<CachedTicket>();

        public enum TicketCache
        {
            XblUser,
            NonUser,
            Saml,
            Xsts
        }

        private static System.Security.Cryptography.X509Certificates.X509Certificate2 _SigningCertificate = null;

        public static System.Security.Cryptography.X509Certificates.X509Certificate2 SamlSigningCertificate
        {
            get
            {
                if (_SigningCertificate == null)
                {
                    _SigningCertificate = ServerTestFramework.STS.STSUtil.GetStsSigningCertificate();
                }

                return _SigningCertificate;
            }
        }

        #endregion //PassportCache

        #region Verification

        //
        public static void VerifyResponseCode (HttpClient.Response res, uint code)
        {
            if (res == null)
            {
                throw new System.Exception("No response.");
            }
            else if (res.Status != code)
            {
                throw new System.Exception("Expected " + code + " but got " + res.Status + " (" + res.Reason + ")");
            }
        }

        /// <summary>
        /// Checks the URL in the response against the given string.
        /// </summary>
        /// <param name="response">The response to check.</param>
        /// <param name="url">The string to check against.</param>
        /// <returns>True if all is good, false if not.</returns>
        public static bool CheckResponseAgainstURL (HttpClient.Response response, string url)
        {
            if (response == null)
            {
                Global.RO.Error("Response was null");
                return false;
            }

            // stress response?
            if (response.ContentBytes.Length == url.Length)
            {
                string temp_url = (new ByteEncoding()).GetString(response.ContentBytes);

                if (temp_url == url)
                {
                    return true;
                }
                else
                {
                    Global.RO.Error("Response body URL ({0}) did not match given URL ({1})", temp_url, url);
                    return false;
                }
            }
            else // normal reflection
            {
                if (response.ContentBytes == null)
                {
                    Global.RO.Error("Response body was not a proper reflected response");
                    return false;
                }

                TestFdReflectorResponse ref_resp = new TestFdReflectorResponse();
                ref_resp.ReadBytes(response.ContentBytes);

                if (ref_resp.HttpRequest.URLAndQueryString == url)
                {
                    return true;
                }
                else
                {
                    Global.RO.Error("Response reflection body URL ({0}) did not match given URL ({1})", 
                        ref_resp.HttpRequest.URLAndQueryString, url);
                    return false;
                }
            }
        }

        #endregion

        #region Tests

        //single get with 1 client connection
        [StressInstantiate, StressTest(TargetTPS = 8)]
        public class Get: TestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SimpleStressPath);

                http.SendRequest(req);
                HttpClient.Response res=http.GetResponse();
                VerifyResponseCode(res, 200);
                if (!CheckResponseAgainstURL(res, req.URI))
                {
                    ResultCode = TEST_RESULTS.FAILED;
                    return;
                }

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //10 gets with 1 client connection
        [StressInstantiate, StressTest(TargetTPS = 4)]
        public class Get10: TestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SimpleStressPath);

                for (int i=0; i<10; ++i)
                {
                    http.SendRequest(req);
                    HttpClient.Response res=http.GetResponse();
                    VerifyResponseCode(res, 200);
                    if (!CheckResponseAgainstURL(res, req.URI))
                    {
                        ResultCode = TEST_RESULTS.FAILED;
                        return;
                    }
                }

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //single get with 1 client connection - url contains a query string
        [StressInstantiate, StressTest(TargetTPS = 8)]
        public class GetQuery: TestBase
        {
            protected override void Execute()
            {
                //gen a random query string (400 = max query length contfigured for reflector xrlscan evilness)
                string baseUri = SimpleStressPath + "?";
                int maxQueryLen=400-baseUri.Length;
                string qstring=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomUpperAlphaNumericString(1,maxQueryLen);

                //do request
                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req=new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), baseUri+qstring);

                http.SendRequest(req);
                HttpClient.Response res=http.GetResponse();
                VerifyResponseCode(res, 200);
                if (!CheckResponseAgainstURL(res, req.URI))
                {
                    ResultCode = TEST_RESULTS.FAILED;
                    return;
                }

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [StressInstantiate, StressTest(TargetTPS = 8)]
        public class Post: TestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SimpleStressPath);

                TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();
                tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                tfd_req.ActionValue = TestFdReflectorRequest.Action.Reflect;

                //setup post data
                req.Method="POST";
                byte[] bytes = new byte[ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.Next(tfd_req.Size(), 2048)];
                ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextBytes(bytes);

                tfd_req.WriteStream(new System.IO.MemoryStream(bytes));

                req.SetContentLengthAndBody(bytes);
                req.OtherHeaders.AddLast("Content-Type: text/xml");

                //send
                http.SendRequest(req);
                HttpClient.Response res=http.GetResponse();
                VerifyResponseCode(res, 200);
                if (!CheckResponseAgainstURL(res, req.URI))
                {
                    ResultCode = TEST_RESULTS.FAILED;
                    return;
                }

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [StressTest]
        public class PostWith100msDelay: TestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SimpleStressPath);

                //setup post data
                req.Method = "POST";

                TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();
                tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                tfd_req.ActionValue = TestFdReflectorRequest.Action.ResponseWait;
                tfd_req.Param = 100;

                byte[] bytes = tfd_req.ToArray();

                req.SetContentLengthAndBody(bytes);
                req.OtherHeaders.AddLast("Content-Type: text/xml");

                //send
                http.SendRequest(req);
                HttpClient.Response res=http.GetResponse();
                VerifyResponseCode(res, 200);
                if (!CheckResponseAgainstURL(res, req.URI))
                {
                    ResultCode = TEST_RESULTS.FAILED;
                    return;
                }

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //single get with 1 client
        [StressInstantiate, StressTest(TargetTPS = 5)]
        public class SimpleGetBadAddress: TestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req=new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), "/test/thisdoesnotexist");

                http.SendRequest(req);
                HttpClient.Response res=http.GetResponse();
                VerifyResponseCode(res, 404);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //post and retrieve 100k
        [StressInstantiate, StressTest(TargetTPS = 2)]
        public class SimpleLargeData: TestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());

                http.SendRequest(reqSimplelargeDataUpAndDown);
                HttpClient.Response res=http.GetResponse();
                VerifyResponseCode(res, 200);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //auth required but not used
        [StressInstantiate, StressTest(TargetTPS = 2)]
        public class AuthGetNoAuth: TestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), AuthStressPath);

                http.SendRequest(req);
                HttpClient.Response res=http.GetResponse();
                VerifyResponseCode(res, 401);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //auth required and auth of an xbl user used
        [StressInstantiate, StressTest(TargetTPS = 10)]
        public class AuthGetAuthXblUser: TestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), AuthStressPath);

                CachedTicket ct = GetCachedPassportTicket(true);
                if (ct == null)
                {
                    ResultCode = TEST_RESULTS.NOT_EXECUTED;
                    return;
                }

                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + ct.Ticket);

                http.SendRequest(req);
                HttpClient.Response res=http.GetResponse();
                VerifyResponseCode(res, 200);
                if (!CheckResponseAgainstURL(res, req.URI))
                {
                    ResultCode = TEST_RESULTS.FAILED;
                    return;
                }

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //auth required and auth of a non-xbl user used
        [StressInstantiate, StressTest(TargetTPS = 4)]
        public class AuthGetAuthNonUser: TestBase
        {
            protected override void Execute()
            {
                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), AuthStressPath);
                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + GetCachedPassportTicket(false).Ticket);

                http.SendRequest(req);
                HttpClient.Response res=http.GetResponse();
                VerifyResponseCode(res, 200);
                if (!CheckResponseAgainstURL(res, req.URI))
                {
                    ResultCode = TEST_RESULTS.FAILED;
                    return;
                }

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        [StressTest]
        [Description("Use a SAML token for auth.")]
        public class SSLAuthXblUser : TestNode
        {
            public override void Run()
            {
                // get saml auth token
                CachedTicket ct = GetCachedPassportTicket(true);
                if (ct == null)
                {
                    throw new DidNotExecuteException("No cached tickets to use.");
                }
                string token = ct.Ticket;

                // put info into C#'s requester
                string requestString = "https://" + SharedSetup.SSLHost + ":" + SharedSetup.SSLPort + AuthStressPath;
                HttpWebRequest netreq = (HttpWebRequest)WebRequest.Create(requestString);
                netreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
                netreq.UserAgent = "STFLive.NET/0.1";
                netreq.Headers.Add("Authorization: WLID1.0 t=" + token);
                netreq.KeepAlive = false;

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

        [StressTest]
        [Description("Use a SAML token for auth.")]
        public class SSLAuthSaml : TestNode
        {
            private static X509Certificate2 Certificate = null;
            private static X509Certificate2Collection CertificateChain = null;

            static SSLAuthSaml ()
            {
                // load cert
                System.Reflection.Assembly asm = System.Reflection.Assembly.GetExecutingAssembly();
                System.IO.Stream certStream = asm.GetManifestResourceStream("certs.WM7Official.pfx");
                System.IO.BinaryReader certReader = new System.IO.BinaryReader(certStream);
                byte[] certBytes = certReader.ReadBytes((int)(certStream.Length));
                Certificate = new X509Certificate2(certBytes, "udc");

                // load store
                System.IO.Stream p7bStream = asm.GetManifestResourceStream("certs.WM7Official.p7b");
                System.IO.BinaryReader p7bReader = new System.IO.BinaryReader(p7bStream);
                byte[] p7bBytes = p7bReader.ReadBytes((int)(p7bStream.Length));
                CertificateChain = Certificates.OpenPKCS7(p7bBytes);
            }

            public static string GetCertDeviceId ()
            {
                return PirateSGTest.SharedSSLTests.ClientCertSSLUtil.GetCertDeviceId(Certificate);
            }

            public string GetSamlToken ()
            {
                return GetCachedPassportTicket(TicketCache.Saml).Ticket;
            }

            public override void PreRun ()
            {
                PirateSGTest.SharedSSLTests.ClientCertSSLUtil.AddCertChainToStore(CertificateChain);
            }

            public override void PostRun ()
            {
                PirateSGTest.SharedSSLTests.ClientCertSSLUtil.RemoveCertChainFromStore(CertificateChain);
            }

            public override void Run()
            {
                // get saml auth token
                string token = GetSamlToken();

                // put info into C#'s requester
                string requestString = "https://" + SharedSetup.SSLHost + ":" + SharedSetup.SSLPort + SamlAuthStressPath;
                HttpWebRequest netreq = (HttpWebRequest)WebRequest.Create(requestString);
                netreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
                netreq.UserAgent = "STFLive.NET/0.1";
                netreq.Headers.Add("Authorization: XBL1.0 x=" + token);
                netreq.KeepAlive = false;

                if (Certificate != null)
                {
                    netreq.ClientCertificates.Add(Certificate);
                }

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

        // xuid required and auth of an xbl user used
        [StressInstantiate, StressTest(TargetTPS = 10)]
        public class RequiresXuidGetXblUser : TestBase
        {
            protected override void Execute ()
            {
                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), RequiresXuidStressPath);

                CachedTicket ct = GetCachedPassportTicket(true);
                if (ct == null)
                {
                    ResultCode = TEST_RESULTS.NOT_EXECUTED;
                    return;
                }

                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + ct.Ticket);

                http.SendRequest(req);
                HttpClient.Response res = http.GetResponse();
                VerifyResponseCode(res, 200);
                if (!CheckResponseAgainstURL(res, req.URI))
                {
                    ResultCode = TEST_RESULTS.FAILED;
                    return;
                }

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        // xuid required and auth of a non-xbl user used
        [StressInstantiate, StressTest(TargetTPS = 4)]
        public class RequiresXuidGetNonUser : TestBase
        {
            protected override void Execute ()
            {
                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), RequiresXuidStressPath);
                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + GetCachedPassportTicket(false).Ticket);

                http.SendRequest(req);
                HttpClient.Response res = http.GetResponse();
                VerifyResponseCode(res, 400);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        // make requests against a throttled API
        [StressInstantiate, StressTest(TargetTPS = 10)]
        public class Throttled : TestBase
        {
            protected override void Execute ()
            {
                // get a user/ticket
                CachedTicket ct = GetCachedPassportTicket(false);

                // get our tracker
                ThrottleHistoryTracker tracker = ThrottleHistoryTracker.GetOrCreate(ct.Puid.ToString(), Throttle10By4StressPath);

                // see if we should back off a bit, overcalling won't help any
                double penalty = tracker.PenaltyTime;
                if (penalty > 10.0 && penalty > (ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextDouble() * 20.0 + 10.0))
                {
                    // bump it so that the next time we even attempt to use this, it works
                    // asynchronous sleep!
                    ct.LastUseTime = DateTime.UtcNow.AddSeconds(penalty - PPCacheUseTime.TotalSeconds);
                    ResultCode = TEST_RESULTS.NOT_EXECUTED;
                    return;
                }

                // create request
                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), Throttle10By4StressPath);
                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + ct.Ticket);

                uint responsecode = tracker.Increment();
                http.SendRequest(req);

                // check response
                HttpClient.Response res = http.GetResponse();

                VerifyResponseCode(res, responsecode);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //single get with 1 client connection using ssl
        //TODO: All the ssl stuff needs cleaned up
        [StressInstantiate, StressTest(TargetTPS = 8)]
        public class SSLGet1: TestBase
        {
            protected override void Execute()
            {
                bool sslRequired=true;

                //put info into C#'s requester
                string requestString = "https://" + SharedSetup.SSLHost + ":" + SharedSetup.SSLPort +
                    (sslRequired ? SslStressPath : SimpleStressPath);
                
                //Global.RO.Debug("Request string: "+requestString);
                HttpWebRequest netreq = (HttpWebRequest)WebRequest.Create(requestString);
                netreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
                netreq.UserAgent = "STFLive.NET/0.1";
                netreq.KeepAlive = false;

                //try the request
                WebResponse netresp=netreq.GetResponse();

                //.NET will have a cow if we don't do this and SSL through their clunky client stops working
                netresp.GetResponseStream().Close();

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //10 gets with 1 client connection using ssl
        //TODO: All the ssl stuff needs cleaned up
        [StressInstantiate, StressTest(TargetTPS = 4)]
        public class SSLGet10: TestBase
        {
            protected override void Execute()
            {
                bool sslRequired=true;

                //put info into C#'s requester
                string requestString = "https://" + SharedSetup.SSLHost + ":" + SharedSetup.SSLPort +
                    (sslRequired ? SslStressPath : SimpleStressPath);
                
                //Global.RO.Debug("Request string: "+requestString);
                HttpWebRequest netreq = (HttpWebRequest)WebRequest.Create(requestString);
                netreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
                netreq.UserAgent = "STFLive.NET/0.1";

                for (int i=0; i<10; ++i)
                {
                    if (i == 9)
                    {
                        netreq.KeepAlive = false;
                    }

                    //try the request
                    WebResponse netresp=netreq.GetResponse();

                    //.NET will have a cow if we don't do this and SSL through their clunky client stops working
                    netresp.GetResponseStream().Close();
                }

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //
        //TODO: All the ssl stuff needs cleaned up
        [StressInstantiate, StressTest(TargetTPS = 2)]
        public class SSLLargeData: TestBase
        {
            protected override void Execute()
            {
                bool sslRequired=true;

                //put info into C#'s requester
                string requestString = "https://" + SharedSetup.SSLHost + ":" + SharedSetup.SSLPort +
                    (sslRequired ? SslStressPath : SimpleStressPath);
                
                //Global.RO.Debug("Request string: "+requestString);
                HttpWebRequest netreq = (HttpWebRequest)WebRequest.Create(requestString);
                netreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
                netreq.UserAgent = "STFLive.NET/0.1";
                netreq.Method="POST";
                netreq.ContentType="text/xml";
                netreq.ContentLength=largeDataUpAndDown.Length;
                netreq.KeepAlive = false;

                netreq.GetRequestStream().Write(largeDataUpAndDown, 0, largeDataUpAndDown.Length);

                //try the request
                WebResponse netresp=netreq.GetResponse();

                byte []rawRespData=new byte[100*1024];
                int bytesRet=netresp.GetResponseStream().Read(rawRespData, 0, 100*1024);
                netresp.GetResponseStream().Close();

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //debug case: spit out stats
#if GatewayTests
        [StressInstantiate, StressTest(TargetTPS = 0)]
#else
        [StressInstantiate, StressTest(TargetTPS=0.1f)]
#endif
        public class DebugSpew: TestBase
        {
            protected override void Execute()
            {
                Global.RO.Debug("TicketCacheXblUser size: " + TicketCacheXblUser.Count);
                Global.RO.Debug("TicketCacheNonUser size: " + TicketCacheNonUser.Count);
                Global.RO.Debug("TicketCacheSaml size   : " + TicketCacheSaml.Count);
                Global.RO.Debug("TicketCacheXsts size   : " + TicketCacheXsts.Count);

                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //watches the eventlog for a crash event
        //Fails ONLY if the .NET crash line shows up in the event log.
        [StressInstantiate, StressTest(TargetTPS=0.0025f)]
        public class WatchForCrash: TestNode
        {
            private static EventMonitor monitor=null;

            public override void PreRun()
            {
                if (monitor==null)
                {
                    monitor=new EventMonitor(
                        SharedSetup.ServerList,
                        new string[]{""}, //any event
                        ".NET Runtime 2.0 Error Reporting", //in this source
                        "_aa_stress_events.txt"); //log to here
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
                    throw new UnexpectedTestResultException("!-!-! Crash detected in eventlog !-!-!");
                }
            }
        }

        #endregion //Tests
    }
}

using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Cache;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;

using ServerTestFramework;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.STS;
using ServerTestFramework.Utilities;

using xonline.common.protocol;

namespace PirateSGTest
{
    [TestGroup, Owner("johnmcp"), TestCasePriority(1)]
	public class Policy : TestNode
    {
        #region Setup And Utils

        public const string SimplePath = "/testfd/Reflect/authsg/policy/simple";
        public const string RequiresXuidPath = "/testfd/Reflect/authsg/policy/requiresxuid";
        public const string WLIDPath = "/testfd/Reflect/authsg/policy/wlid";
        public const string RequiresMachinePath = "/testfd/Reflect/authsg/policy/requiresmachinepath";
        public const string RequiresCertPath = "/testfd/Reflect/authsg/policy/requirescertpath";

        public const string TestFDQueryString = "?caller=authsg";

        public override void PreRun ()
        {
            // flush this between runs in case the environment changes
            _SigningCertificate = null;

            //configure URIs to use
            SharedSetup.ConfigureUri(new ActiveAuthHttpConfig.PolicyEntry() 
                { Path = SimplePath, AuthRequired = true, AuthHeader = "XBL1.0" });
            SharedSetup.ConfigureUri(new ActiveAuthHttpConfig.PolicyEntry() 
                { Path = RequiresXuidPath, AuthRequired = true, AuthHeader = "XBL1.0", RequiresXuid = true });
            SharedSetup.ConfigureUri(new ActiveAuthHttpConfig.PolicyEntry() 
                { Path = WLIDPath, AuthRequired = true, AuthHeader = "WLID1.0" });
            SharedSetup.ConfigureUri(new ActiveAuthHttpConfig.PolicyEntry() 
                { Path = RequiresMachinePath, AuthRequired = true, AuthHeader = "XBL1.0", RequiresMachineId = true });
            SharedSetup.ConfigureUri(new ActiveAuthHttpConfig.PolicyEntry() 
                { Path = RequiresCertPath, AuthRequired = true, AuthHeader = "XBL1.0", SSLRequired = true, RequiresClientCert = true });

            SharedSetup.Reload();

            System.Net.ServicePointManager.ServerCertificateValidationCallback += RemoteCertAcceptor;
        }

        public override void PostRun ()
        {
            // its safe to always remove, does nothing if its not there
            System.Net.ServicePointManager.ServerCertificateValidationCallback -= RemoteCertAcceptor;
        }

        /// <summary>
        /// Adds the TestFD Reflect parameters as a query string.
        /// </summary>
        public static void AddGetDataToRequest (HttpClient.Request req)
        {
            req.URI += TestFDQueryString;
        }

        //adds an acceptable POST content and headers to a request
        public static void AddPostDataToRequest (HttpClient.Request req)
        {
            req.Method = "POST";

            TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();
            tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
            tfd_req.ActionValue = TestFdReflectorRequest.Action.Reflect;

            req.SetContentLengthAndBody(tfd_req.ToArray());
            req.OtherHeaders.AddLast("Content-Type: text/xml"); //xrlscan will be a @#$^% and block us without this
        }

        private static X509Certificate2 _SigningCertificate = null;

        public static X509Certificate2 SigningCertificate
        {
            get
            {
                if (_SigningCertificate == null)
                {
                    _SigningCertificate = STSUtil.GetStsSigningCertificate();
                }

                return _SigningCertificate;
            }
        }

        #endregion

        #region Verification

        public static void CheckStatus (int expectedStatus, HttpClient.Response response)
        {
            if (response == null)
            {
                throw new UnexpectedTestResultException("Expected a response.");
            }

            if (expectedStatus != response.Status)
            {
                throw new UnexpectedTestResultException("Expected " + expectedStatus + " but got " + response.Status + ": " + response.Reason);
            }
        }

        #endregion

        #region Helpers

        private static bool RemoteCertAcceptor (object sender, System.Security.Cryptography.X509Certificates.X509Certificate certificate,
            System.Security.Cryptography.X509Certificates.X509Chain chain, System.Net.Security.SslPolicyErrors sslPolicyErrors)
        {
            return true; // **** Always accept
        }

        private class LocalCertPicker
        {
            private X509Certificate _cert;

            public LocalCertPicker (X509Certificate cert) { _cert = cert; }

            public LocalCertificateSelectionCallback PickMyCertDelegate
            {
                get
                {
                    return new LocalCertificateSelectionCallback(PickMyCert);
                }
            }

            public X509Certificate PickMyCert (object sender, string targetHost, X509CertificateCollection localCertificates,
                X509Certificate remoteCertificate, string[] acceptableIssuers)
            {
                return _cert;
            }
        }

        public static void InitiateSSLWithCert (string url, X509Certificate certificate)
        {
            // Use this bit of .Net specific trickery to enable our use of whatever client certificate we want in
            // HttpWebRequest.  See this documentation on SslStream http://msdn.microsoft.com/en-us/library/ms145057.aspx
            // The Note down below mentions this "technique" of caching an SSL state
            TcpClient tcp = new TcpClient(SharedSetup.SSLHost, SharedSetup.SSLPort);
            SslStream ssl = new SslStream(tcp.GetStream(), false, RemoteCertAcceptor, (new LocalCertPicker(certificate)).PickMyCertDelegate);
            ssl.AuthenticateAsClient(SharedSetup.SSLHost, new X509CertificateCollection(new X509Certificate[] { certificate }),
                System.Security.Authentication.SslProtocols.Default, false);

            // create a request that we don't care about
            HttpClient.Request req = new HttpClient.Request(SharedSetup.SSLHost + ":" + SharedSetup.SSLPort, url);

            ssl.Write(req.ToBytes());
            ssl.Flush();
            // this read is necessary to force the client certificate
            ssl.Read(new byte[1], 0, 1);
            ssl.Close();
        }

        #endregion

        [TestCase, Description("Policy requires WLID, send XBL.")]
        public class RequireWLID_UseXBL : TestNode
        {
            public override void Run()
            {
                STSUtil.GetSecurityTicketParameters gstp = new STSUtil.GetSecurityTicketParameters();
                gstp.Certificate = SigningCertificate;
                string token = STSUtil.GetSecurityTicket(gstp);

                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), WLIDPath);
                AddPostDataToRequest(req);
                req.OtherHeaders.AddFirst("Authorization: XBL1.0 x=" + token);

                http.SendRequest(req);
                CheckStatus(401, http.GetResponse());
            }
        }

        [TestCase, Description("Policy requires XBL, send WLID.")]
        public class RequireXBL_UseWLID : TestNode
        {
            public override void Run()
            {
                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SimplePath);
                AddPostDataToRequest(req);
                req.OtherHeaders.AddFirst("Authorization: WLID1.0 t=" + SharedAAInfoTests.NonXblPassportTicket);

                http.SendRequest(req);
                CheckStatus(401, http.GetResponse());
            }
        }

        [TestCase, Description("Policy requires XUID, send machine only.")]
        public class RequireXuid : TestNode
        {
            public override void Run()
            {
                STSUtil.GetSecurityTicketParameters gstp = new STSUtil.GetSecurityTicketParameters();
                gstp.Certificate = SigningCertificate;
                gstp.GenerateUserClaims = false;
                string token = STSUtil.GetSecurityTicket(gstp);

                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), RequiresXuidPath);
                AddPostDataToRequest(req);
                req.OtherHeaders.AddFirst("Authorization: XBL1.0 x=" + token);

                http.SendRequest(req);
                CheckStatus(400, http.GetResponse());
            }
        }

        [TestCase(BugDatabase = "Xbox 360 Console Software", BugID = 136106), Description("Policy requires Machine, send partner ticket.")]
        public class RequireMachine : TestNode
        {
            public override void Run()
            {
                STSUtil.GetPartnerSecurityTicketParameters gpstp = new STSUtil.GetPartnerSecurityTicketParameters();
                gpstp.Certificate = SigningCertificate;
                string token = STSUtil.GetPartnerSecurityTicket(gpstp);

                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), RequiresMachinePath);
                AddPostDataToRequest(req);
                req.OtherHeaders.AddFirst("Authorization: XBL1.0 x=" + token);

                http.SendRequest(req);

                // implement CheckStatus here so we can intercept 500s for a known bug exception
                int expectedStatus = 401;
                HttpClient.Response response = http.GetResponse();

                if (response == null)
                {
                    throw new UnexpectedTestResultException("Expected a response.");
                }

                // there should potentially be more checking here to make sure that its our exact 500
                if (response.Status == 500)
                {
                    throw new KnownBugException(136106, "Xbox 360 Console Software");
                }

                if (expectedStatus != response.Status)
                {
                    throw new UnexpectedTestResultException("Expected " + expectedStatus + " but got " + response.Status + ": " + response.Reason);
                }
            }
        }

        [TestCase, Description("Use a different cert than the ticket was created for.")]
        public class CertDeviceMismatch : TestNode
        {
            public override void Run()
            {
                // create security token
                STSUtil.GetSecurityTicketParameters gstp = new STSUtil.GetSecurityTicketParameters();
                gstp.Certificate = SigningCertificate;
                string token = STSUtil.GetSecurityTicket(gstp);

                // get client cert
                System.IO.Stream certStream =
                    System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(@"certs.StsFDTest_MultiEKU.pfx");
                System.IO.BinaryReader certReader = new System.IO.BinaryReader(certStream);
                byte[] certBytes = certReader.ReadBytes((int)(certStream.Length));
                X509Certificate2 certificate = new X509Certificate2(certBytes);

                // hackery!
                InitiateSSLWithCert(RequiresCertPath, certificate);

                //put info into C#'s requester
                string requestString = "https://" + SharedSetup.SSLHost + ":" + SharedSetup.SSLPort +
                    RequiresCertPath;

                Global.RO.Debug("Request string: " + requestString);
                HttpWebRequest netreq = (HttpWebRequest)WebRequest.Create(requestString);
                netreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
                netreq.UserAgent = "STFLive.NET/0.1";
                netreq.Headers.Add("Authorization: XBL1.0 x=" + token);
                netreq.ClientCertificates.Add(certificate);

                netreq.Method = "POST";
                netreq.ContentType = "text/xml";

                TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();
                tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                tfd_req.ActionValue = TestFdReflectorRequest.Action.Reflect;

                byte[] postData = tfd_req.ToArray();
                netreq.ContentLength = postData.Length;
                netreq.GetRequestStream().Write(postData, 0, postData.Length);

                //try the request
                WebResponse netresp = null;
                try
                {
                    netresp = netreq.GetResponse();
                    throw new UnexpectedTestResultException("Request was successful, it should have been denied.");
                }
                catch (WebException we)
                {
                    int status = (int)(((HttpWebResponse)we.Response).StatusCode);

                    if (status != 401)
                    {
                        throw;
                    }
                }
            }
        }

        [TestCase, Description("Use a local cert to sign the SAML token.")]
        public class SelfSignedSaml : TestNode
        {
            public override void Run()
            {
                System.IO.Stream certStream =
                    System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(@"certs.StsFDTest_TestEKU.pfx");
                System.IO.BinaryReader certReader = new System.IO.BinaryReader(certStream);
                byte[] certBytes = certReader.ReadBytes((int)(certStream.Length));
                X509Certificate2 certificate = new X509Certificate2(certBytes);

                STSUtil.GetSecurityTicketParameters gstp = new STSUtil.GetSecurityTicketParameters();
                gstp.Certificate = certificate;
                string token = STSUtil.GetSecurityTicket(gstp);

                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SimplePath);
                AddPostDataToRequest(req);
                req.OtherHeaders.AddFirst("Authorization: XBL1.0 x=" + token);

                http.SendRequest(req);
                CheckStatus(401, http.GetResponse());
            }
        }
	}
}

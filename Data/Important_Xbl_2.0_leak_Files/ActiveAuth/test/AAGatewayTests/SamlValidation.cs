using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens;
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
using xonline.common.service;

namespace PirateSGTest
{
    [TestGroup, Owner("johnmcp"), TestCasePriority(1)]
	public class SamlValidation : TestNode
    {
        #region Setup And Utils

        public const string SimplePath = "/testfd/Reflect/authsg/samlvalidation/simple";

        public const string TestFDQueryString = "?caller=authsg";

        public override void PreRun ()
        {
            // flush this between runs in case the environment changes
            _SigningCertificate = null;

            //configure URIs to use
            SharedSetup.ConfigureUri(new ActiveAuthHttpConfig.PolicyEntry() 
                { Path = SimplePath, AuthRequired = true, AuthHeader = "XBL1.0" });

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

        public class SamlValidationTestNode : TestNode
        {
            private STSUtil.GetSecurityTicketParameters _GetSecurityTicketParameters;

            public STSUtil.GetSecurityTicketParameters GetSecurityTicketParameters
            {
                get
                {
                    return _GetSecurityTicketParameters;
                }
            }

            public override void Run()
            {
                _GetSecurityTicketParameters = new STSUtil.GetSecurityTicketParameters();
                _GetSecurityTicketParameters.Certificate = SigningCertificate;

                RunTest();
            }

            public virtual void RunTest ()
            {
            }

            public void DoRequest (string path, int status)
            {
                string token = STSUtil.GetSecurityTicket(GetSecurityTicketParameters);

                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), path);
                AddPostDataToRequest(req);
                req.OtherHeaders.AddFirst("Authorization: XBL1.0 x=" + token);

                http.SendRequest(req);
                CheckStatus(status, http.GetResponse());
            }
        }

        [TestCase, Description("A standard SAML token.  Should work.")]
        public class Mainline : SamlValidationTestNode
        {
            public override void RunTest ()
            {
                DoRequest(SimplePath, 200);
            }
        }

        [TestCase, Description("Issuer is not us.")]
        public class Issuer : SamlValidationTestNode
        {
            public override void RunTest ()
            {
                GetSecurityTicketParameters.Issuer = "http://www.microsoft.com";
                DoRequest(SimplePath, 401);
            }
        }

        [TestCase, Description("Ticket not yet valid.")]
        public class NotYetValid : SamlValidationTestNode
        {
            public override void RunTest ()
            {
                GetSecurityTicketParameters.NotBefore = DateTime.UtcNow.AddHours(1);
                GetSecurityTicketParameters.NotAfter = DateTime.UtcNow.AddHours(2);
                DoRequest(SimplePath, 401);
            }
        }

        [TestCase, Description("Ticket has expired.")]
        public class Expired : SamlValidationTestNode
        {
            public override void RunTest ()
            {
                GetSecurityTicketParameters.NotBefore = DateTime.UtcNow.AddHours(-2);
                GetSecurityTicketParameters.NotAfter = DateTime.UtcNow.AddHours(-1);
                DoRequest(SimplePath, 401);
            }
        }

        [TestCase, Description("Ticket uses thumbprint signing.")]
        public class SigningCredentials_Thumbprint : SamlValidationTestNode
        {
            public override void RunTest ()
            {
                X509Certificate2 cert = GetSecurityTicketParameters.Certificate;
                GetSecurityTicketParameters.Credentials = new SigningCredentials(new X509AsymmetricSecurityKey(cert), 
                    SecurityAlgorithms.RsaSha1Signature, SecurityAlgorithms.Sha1Digest, 
                    new SecurityKeyIdentifier(new X509ThumbprintKeyIdentifierClause(cert)));
                DoRequest(SimplePath, 401);
            }
        }

        [TestCase, Description("Ticket audience is not ours.")]
        public class UnexpectedAudience : SamlValidationTestNode
        {
            public override void RunTest ()
            {
                GetSecurityTicketParameters.Audience = "http://www.contoso.com/";
                DoRequest(SimplePath, 401);
            }
        }

        [TestCase, Description("Ticket begin time is skewed into the future.")]
        public class ForwardSkew : SamlValidationTestNode
        {
            public override void RunTest ()
            {
                GetSecurityTicketParameters.NotBefore = DateTime.UtcNow.AddSeconds(30);
                DoRequest(SimplePath, 200);
            }
        }

        [TestCase, Description("Just an ordinary SAML token.  But its no ordinary SAML token!")]
        public class Tampered : SamlValidationTestNode
        {
            public override void RunTest ()
            {
                string token = STSUtil.GetSecurityTicket(GetSecurityTicketParameters);

                // verify that it works first
                {
                    HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                    HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SimplePath);
                    AddPostDataToRequest(req);
                    req.OtherHeaders.AddFirst("Authorization: XBL1.0 x=" + token);

                    http.SendRequest(req);
                    CheckStatus(200, http.GetResponse());
                }

                // now change something
                {
                    token = token.Replace(GetSecurityTicketParameters.Xuid0, (XOn.XboxId.UserBase + 101).ToString());

                    HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                    HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SimplePath);
                    AddPostDataToRequest(req);
                    req.OtherHeaders.AddFirst("Authorization: XBL1.0 x=" + token);

                    http.SendRequest(req);
                    CheckStatus(401, http.GetResponse());
                }
            }
        }

        [TestCase, Description("The SAML token has bad XML.")]
        public class InvalidXml : SamlValidationTestNode
        {
            public override void RunTest ()
            {
                string token = STSUtil.GetSecurityTicket(GetSecurityTicketParameters);
                token = "A" + token.Substring(1);

                HttpClient http = new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SimplePath);
                AddPostDataToRequest(req);
                req.OtherHeaders.AddFirst("Authorization: XBL1.0 x=" + token);

                http.SendRequest(req);
                CheckStatus(401, http.GetResponse());
            }
        }

        [TestCase, Description("The SAML token is just plain bad (actually its the token base64 encoded).")]
        public class Garbage : SamlValidationTestNode
        {
            public override void RunTest ()
            {
                string token = STSUtil.GetSecurityTicket(GetSecurityTicketParameters);
                token = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(token));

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

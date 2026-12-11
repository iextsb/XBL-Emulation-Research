//These tests are shared by both the gateway test suite and the module test suite.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Net;
using System.Net.Cache;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;
using ServerTestFramework.Utilities.AsyncUtils;
using xonline.common.protocol;

namespace PirateSGTest
{
#if GatewayTests
    [TestGroup, Owner("johnmcp"), EnvRequirement("TestFD"), TestCasePriority(1)]
#else
    [TestGroup, Owner("LukeL"), EnvRequirement("AAPirateSGCertificates"), TestCasePriority(2)]
#endif
    [CompoundCase("GET (HTTPS)", "GET", "https")]
    [CompoundCase("POST (HTTPS)", "POST", "https")]
    [CompoundCase("GET (LB)", "GET", "headers")]
    [CompoundCase("POST (LB)", "POST", "headers")]
    public class SharedSSLTests: TestNode
    {
        public const string SslPath = "/testfd/Reflect/authsg/ssl/ssl";
        public const string NoSslPath = "/testfd/Reflect/authsg/ssl/nossl";
        public const string SslCertPath = "/testfd/Reflect/authsg/ssl/sslcert";

        public const string TestFDQueryString = "?caller=authsg";

        public static Boolean AllGood(Object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors sslPolicyErrors)
        {
            // Always accept the server certificate
            return true;
        }

        public override void PreRun ()
        {
            //configure URIs to use
            SharedSetup.ConfigureUri(SslPath, false, true);
            SharedSetup.ConfigureUri(NoSslPath, false);
            SharedSetup.ConfigureUri(new ActiveAuthHttpConfig.PolicyEntry { 
                Path = SslCertPath, RequiresClientCert = true, SSLRequired = true,
                AuthRequired=true, AuthPolicy="MBI", AuthHeader="WLID1.0"
            });

            SharedSetup.Reload();

            // Always ignore the server cert, what do we care for functional/regression tests?
            // Also, lets us use the virtual interface rather than a set of names in this DLL.
            ServicePointManager.ServerCertificateValidationCallback += AllGood;
        }

        public override void PostRun ()
        {
            // its safe to always remove, does nothing if its not there
            ServicePointManager.ServerCertificateValidationCallback -= AllGood;
        }

        // -- tests

        [TestCase, Description("Make a request that requires ssl, without using ssl")]
        public class NotUsingSSL_SSLRequired: TestNode
        {
            public override void Run()
            {
                HttpClient http=new HttpClient(ActiveAuthHttpConfig.GetServerName(), ActiveAuthHttpConfig.GetServerPort());
                HttpClient.Request req = new HttpClient.Request(ActiveAuthHttpConfig.GetServerName(), SslPath);
                if ((string)Parent.MyValues[0]=="POST") SharedAAInfoTests.AddPostDataToRequest(req);

                http.SendRequest(req);
                ResponseVerification.CheckResponse(http.GetResponse(),403);
            }
        }

        //We gotta use .NET's clunky thing for this...
        [TestCase, Description("Make a request that requires ssl, using ssl")]
        [CompoundCase("SSLNotRequired",false)]
        [CompoundCase("SSLRequired",true)]
        public class UsingSSL: TestNode
        {
            public override void Run()
            {
                for (int i = 1; i <= 10; i++)
                {
                    Global.RO.Debug("Making request {0}of 10...", i);
                    bool sslRequired = (bool)MyValues[0];

                    String method = (string)Parent.Parent.MyValues[0];
                    Boolean useHttps = (string)Parent.Parent.MyValues[1] == "https";

                    UriBuilder requestUri = new UriBuilder();
                    requestUri.Scheme = useHttps ? "https" : "http";
                    requestUri.Host = SharedSetup.SSLHost;
                    requestUri.Port = useHttps ? SharedSetup.SSLPort :
                        Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.authsg).Port;
                    requestUri.Path = sslRequired ? SslPath : NoSslPath;

                    Global.RO.Debug("Request string: " + requestUri.ToString());
                    HttpWebRequest netreq = (HttpWebRequest)WebRequest.Create(requestUri.Uri);
                    netreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
                    netreq.UserAgent = "STFLive.NET/0.1";

                    if (!useHttps)
                    {
                        netreq.Headers.Add("X-LB-Is-Ssl", "true");
                    }

                    if (method == "POST")
                    {
                        netreq.Method = "POST";
                        netreq.ContentType = "text/xml";

                        TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();
                        tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                        tfd_req.ActionValue = TestFdReflectorRequest.Action.Reflect;

                        byte[] postData = tfd_req.ToArray();
                        netreq.ContentLength = postData.Length;
                        netreq.GetRequestStream().Write(postData, 0, postData.Length);
                    }

                    //try the request
                    WebResponse netresp = netreq.GetResponse();

                    //validate (if we get here it was 200)
                    //TODO: Do multiple reads and check returns to handle arbitrary sized responses

                    byte[] rawRespData = new byte[256 * 1024];
                    int bytesRet = netresp.GetResponseStream().Read(rawRespData, 0, rawRespData.Length);
                    byte[] respData = new byte[bytesRet];
                    System.Buffer.BlockCopy(rawRespData, 0, respData, 0, bytesRet);

                    TestFdReflectorResponse tfd_rep = new TestFdReflectorResponse();
                    if (tfd_rep.ReadBytes(respData) == null)
                    {
                        throw new UnexpectedTestResultException("Response was not from the reflector.");
                    }
                }
            }
        }

        /// <summary>
        /// A test base that sets up the use of a client certificate that has been specified.
        /// </summary>
        public class ClientCertSSLUtil
        {
            public static void AddCertChainToStore (X509Certificate2Collection chain)
            {
                X509Store store = new X509Store(StoreName.CertificateAuthority, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadWrite);
                store.AddRange(chain);
                store.Close();
            }

            public static void RemoveCertChainFromStore (X509Certificate2Collection chain)
            {
                X509Store store = new X509Store(StoreName.CertificateAuthority, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadWrite);
                store.RemoveRange(chain);
                store.Close();
            }

            public static void SetupSSLConnection (X509Certificate2 cert)
            {
                // Use this bit of .Net specific trickery to enable our use of whatever client certificate we want in
                // HttpWebRequest.  See this documentation on SslStream http://msdn.microsoft.com/en-us/library/ms145057.aspx
                // The Note down below mentions this "technique" of caching an SSL state
                TcpClient tcp = new TcpClient(SharedSetup.SSLHost, SharedSetup.SSLPort);
                SslStream ssl = new SslStream(tcp.GetStream(), false, AllGood, (new MyCertPicker(cert)).PickMyCert);
                ssl.AuthenticateAsClient(SharedSetup.SSLHost, new X509CertificateCollection(new X509Certificate[] { cert }),
                    System.Security.Authentication.SslProtocols.Default, false);

                // create a request that we don't care about
                HttpClient.Request req = new HttpClient.Request(SharedSetup.SSLHost + ":" + SharedSetup.SSLPort, SslCertPath);

                ssl.Write(req.ToBytes());
                ssl.Flush();
                // this read is necessary to force the client certificate
                ssl.Read(new byte[1], 0, 1);
                ssl.Close();
            }

            private class MyCertPicker
            {
                private X509Certificate2 Certificate = null;

                public MyCertPicker (X509Certificate2 cert)
                {
                    Certificate = cert;
                }

                public X509Certificate PickMyCert (object sender, string targetHost, X509CertificateCollection localCertificates,
                    X509Certificate remoteCertificate, string[] acceptableIssuers)
                {
                    return Certificate;
                }
            }

            public static string GetCertDeviceId (X509Certificate2 cert)
            {
                // extract device id from subject
                string subject = cert.Subject;
                string subjectToken = xonline.common.config.Config.GetSetting(xonline.common.config.Setting.aamodule_sts_deviceId_cert_subject_prefix);
                string deviceId = null;

                int index = subject.IndexOf(subjectToken);

                if (index == -1)
                {
                    deviceId = cert.Thumbprint;
                }
                else
                {
                    int end = subject.IndexOf(',', index);
                    end = (end == -1 ? subject.Length : end);
                    if (subject[end - 1] == '"') { --end; }
                    deviceId = subject.Substring(index + subjectToken.Length, end - (index + subjectToken.Length));
                }

                return deviceId;
            }

            public static string XCN_OID_ENHANCED_KEY_USAGE = "2.5.29.37";

            public static string GetEkuList (X509Certificate2 cert)
            {
                foreach (X509Extension ext in cert.Extensions)
                {
                    if (XCN_OID_ENHANCED_KEY_USAGE == ext.Oid.Value)
                    {
                        X509EnhancedKeyUsageExtension ekuExt = (X509EnhancedKeyUsageExtension)ext;

                        return string.Join(",", 
                            ekuExt.EnhancedKeyUsages.OfType<System.Security.Cryptography.Oid>().Select(o => o.Value).ToArray());
                    }
                }

                return null;
            }
        }

#if GatewayTests
        [TestCase, Description("Make a request against a URL that requires client certificates.")]
        [CompoundCase("None", null, null, 403)]
        [CompoundCase("Not in CTL", "StsFDTest_NonCTLEKU.pfx", null, 403)]
        [CompoundCase("No EKU", "StsFDTest_NoEKU.pfx", null, 403)]
        [CompoundCase("Child EKU", "StsFDTest_ChildEKU.pfx", null, 403)]
        [CompoundCase("Multi EKU", "StsFDTest_MultiEKU.pfx", null, 200)]
        [CompoundCase("Retail EKU", "StsFDTest_RetEKU.pfx", null, "1.3.6.1.4.1.311.71.1.2")]
        [CompoundCase("Test EKU", "StsFDTest_TestEKU.pfx", null, "1.3.6.1.4.1.311.71.1.1")]
        [CompoundCase("Dev EKU", "StsFDTest_DevEKU.pfx", null, 403)]
        [CompoundCase("Bad Subject", "StsFDTest_BadSubject.pfx", null, 200)]
        // When the Test EKU is not enabled, this will get a 403, but the major point is to test that a real cert works through the CTL, etc
        [CompoundCase("WM7 Official", "WM7Official.pfx", "udc", "1.3.6.1.4.1.311.71.1.1")]
        public class ClientCertificate : TestNode
        {
            private X509Certificate2 Certificate = null;
            private X509Certificate2Collection CertificateChain = null;
            private bool UseHttps = true;

            public override void PreRun (RUN_TYPE runType)
            {
                string certName = (string)MyValues[0];
                string certPass = (string)MyValues[1];

                if (certName != null)
                {
                    Assembly asm = Assembly.GetExecutingAssembly();
                    Stream certStream = asm.GetManifestResourceStream(@"certs." + certName);
                    BinaryReader certReader = new BinaryReader(certStream);
                    byte[] certBytes = certReader.ReadBytes((int)(certStream.Length));
                    if (certPass == null)
                    {
                        Certificate = new X509Certificate2(certBytes);
                    }
                    else
                    {
                        Certificate = new X509Certificate2(certBytes, certPass);
                    }

                    // check for chain to add to cert
                    string certNameP7b = "certs." + certName.Substring(0, certName.Length - 4) + ".p7b";
                    System.IO.Stream p7bStream = null;
                    try
                    {
                        p7bStream = asm.GetManifestResourceStream(certNameP7b);
                    }
                    catch (System.IO.FileNotFoundException)
                    {
                    }

                    if (p7bStream != null)
                    {
                        System.IO.BinaryReader p7bReader = new System.IO.BinaryReader(p7bStream);
                        byte[] p7bBytes = p7bReader.ReadBytes((int)(p7bStream.Length));
                        X509Certificate2Collection p7b = Certificates.OpenPKCS7(p7bBytes);

                        // add the chain to the local store
                        ClientCertSSLUtil.AddCertChainToStore(p7b);

                        CertificateChain = p7b;
                    }

                    // check for using SSL
                    UseHttps = (string)Parent.Parent.MyValues[1] == "https";

                    if (UseHttps)
                    {
                        ClientCertSSLUtil.SetupSSLConnection(Certificate);
                    }
                }
            }

            public override void PostRun ()
            {
                Certificate = null;

                if (CertificateChain != null)
                {
                    // remove the chain from the local store
                    ClientCertSSLUtil.RemoveCertChainFromStore(CertificateChain);

                    CertificateChain = null;
                }
            }

            public override void Run()
            {
                string method = (string)Parent.Parent.MyValues[0];
                object expectObject = MyValues[2];
                int expectVal = 403;

                // for special expect, we need to check the environment
                string certEku = expectObject as string;
                if (certEku != null)
                {
                    string[] allowedEkus = xonline.common.config.Config.GetMultiSetting(xonline.common.config.MultiSetting.aamodule_XblEnhancedKeyUsages);

                    foreach (string eku in allowedEkus)
                    {
                        if (eku == certEku)
                        {
                            expectVal = 200;
                            break;
                        }
                    }

                    if (expectVal == 403)
                    {
                        Global.RO.Warn("Specified EKU is not enabled, test expects failure (403): " + certEku);
                    }
                }
                else
                {
                    expectVal = (int)expectObject;
                }

                UriBuilder requestUri = new UriBuilder();
                requestUri.Scheme = UseHttps ? "https" : "http";
                requestUri.Host = SharedSetup.SSLHost;
                requestUri.Port = UseHttps ? SharedSetup.SSLPort :
                    Global.XEnv.GetVirtualInterface(xonline.common.config.VirtualInterface.authsg).Port;
                requestUri.Path = SslCertPath;
                if (method == "GET")
                {
                    requestUri.Query = TestFDQueryString.TrimStart('?');
                }

                Global.RO.Debug("Request string: " + requestUri.ToString());
                HttpWebRequest netreq = (HttpWebRequest)WebRequest.Create(requestUri.Uri);
                netreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
                netreq.UserAgent = "STFLive.NET/0.1";
                netreq.Headers.Add("Authorization: WLID1.0 t=" + SharedAAInfoTests.NonXblPassportTicket);

                if (Certificate != null)
                {
                    if (UseHttps)
                    {
                        netreq.ClientCertificates.Add(Certificate);
                    }
                    else
                    {
                        netreq.Headers.Add("X-LB-Cert-Subject-Name", Certificate.Subject);
                        netreq.Headers.Add("X-LB-Cert-Thumbprint", Certificate.Thumbprint);
                        netreq.Headers.Add("X-LB-Cert-EKU-List", ClientCertSSLUtil.GetEkuList(Certificate));
                    }
                }

                if (!UseHttps)
                {
                    netreq.Headers.Add("X-LB-Is-Ssl", "true");
                }

                if (method == "POST")
                {
                    netreq.Method = "POST";
                    netreq.ContentType = "text/xml";

                    TestFdReflectorRequest tfd_req = new TestFdReflectorRequest();
                    tfd_req.CallerValue = TestFdReflectorRequest.Caller.AuthSG;
                    tfd_req.ActionValue = TestFdReflectorRequest.Action.Reflect;

                    byte[] postData = tfd_req.ToArray();
                    netreq.ContentLength = postData.Length;
                    netreq.GetRequestStream().Write(postData, 0, postData.Length);
                }

                //try the request
                WebResponse netresp = null;
                try
                {
                    netresp = netreq.GetResponse();
                }
                catch (WebException we)
                {
                    int status = (int)(((HttpWebResponse)we.Response).StatusCode);

                    if (status != expectVal || expectVal == 200)
                    {
                        throw;
                    }

                    Global.RO.Success("Recieved expected web exception.");
                    return;
                }

                if (expectVal != 200)
                {
                    throw new UnexpectedTestResultException("Expected HTTP " + expectVal + " via exception");
                }

                //validate (if we get here it was 200)
                //TODO: Do multiple reads and check returns to handle arbitrary sized responses

                byte[] rawRespData = new byte[256 * 1024];
                int bytesRet = netresp.GetResponseStream().Read(rawRespData, 0, 256 * 1024);
                byte[] respData = new byte[bytesRet];
                System.Buffer.BlockCopy(rawRespData, 0, respData, 0, bytesRet);

                TestFdReflectorResponse tfd_rep = new TestFdReflectorResponse();
                if (tfd_rep.ReadBytes(respData) == null)
                {
                    throw new UnexpectedTestResultException("Response was not from the reflector.");
                }

                // verify that the thumbprint is correct
                Dictionary<string, string> caller_spec = tfd_rep.CallerSpecific.Dict;
                if (!caller_spec.ContainsKey("CertDeviceId"))
                {
                    throw new UnexpectedTestResultException("Response did not contain the certificate device id.");
                }

                // extract device id from subject
                string deviceId = ClientCertSSLUtil.GetCertDeviceId(Certificate);

                if (caller_spec["CertDeviceId"] != deviceId)
                {
                    throw new UnexpectedTestResultException(
                        String.Format("Response device id [{0}] did not match our certificate[{1}].",
                            caller_spec["CertDeviceId"], deviceId));
                }
            }
        }
#endif
    }
}

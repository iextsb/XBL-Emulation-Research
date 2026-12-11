using System;
using System.Threading;
using System.Diagnostics;
using System.Net;
using System.Net.Cache;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IdentityModel.Tokens;
using System.IdentityModel.Selectors;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.ServiceModel.Security;
using System.Text;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using System.Net.Sockets;
using System.Net.Security;

using xonline.common.service;
using xonline.common.utilities2;
using xonline.common.config;

using Microsoft.XboxLive.Auth.Claims;

using Microsoft.IdentityModel.Claims;
using Microsoft.IdentityModel.Protocols.WSTrust;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.Tokens.Saml2;
using Microsoft.IdentityModel.SecurityTokenService;

using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.LiveService.Auth.RPSTicketGen;
using ServerTestFramework.LiveService.Auth;

namespace ServerTestFramework.LiveService.XSTS
{
    public static class XstsUtil
    {
        private const string XstsCertificateIdentifier = "xsts.xboxlive.com";
        private const string RelyingPartyCertificateIdentifier = "cert.internal_relying_party";        
        
        private static X509Certificate2 XSTSSigningCert;
        private static X509Certificate2 XboxLiveEncryptingCert;
        
        /// <summary>
        /// Gets the XSTS signing certificate as defined by the site.xml file.
        /// </summary>
        /// <returns>An X509Certificate2 containing the certificate.</returns>
        public static X509Certificate2 GetXstsSigningCertificate()
        {
            if (XSTSSigningCert == null)
            {
                XSTSSigningCert = GetCertificateFromSecureShare(XstsCertificateIdentifier);
            }

            return XSTSSigningCert;
        }

        /// <summary>
        /// Gets the relyinfg party encrypting certificate as defined by the site.xml file.
        /// </summary>
        /// <returns>An X509Certificate2 containing the certificate.</returns>
        public static X509Certificate2 GetXstsEncryptingCertificate()
        {
            if (XboxLiveEncryptingCert == null)
            {
                XboxLiveEncryptingCert = GetCertificateFromSecureShare(RelyingPartyCertificateIdentifier);
            }
            
            return XboxLiveEncryptingCert;            
        }

        /// <summary>
        /// Gets the XSTS signing certificate as defined by the site.xml file.
        /// </summary>
        /// <returns>An X509Certificate2 containing the certificate.</returns>
        public static X509Certificate2 GetCertificateFromSecureShare(string identifier)
        {
            // find site.xml
            string secure_unc = Config.GetSetting(Setting.setup_secureUNC);
            string site_xml_path = Path.Combine(secure_unc, "site.xml");

            if (!File.Exists(site_xml_path))
            {
                throw new InvalidOperationException("Cannot find site.xml in secure share (" + site_xml_path + ").");
            }

            XmlDocument site_xml = new XmlDocument();

            //Pre-reading site.xml to avoid locking it. This is to alleviate file locking concerns in shared test environments. (request from the deployment team)
            //I'm not sure if XmlLoad keeps a lock on the file or not for the lifetime of the object, so just read the string just in case. 
            site_xml.LoadXml(File.ReadAllText(site_xml_path)); 

            // get cert xml elements
            XmlNode cert_element = site_xml.SelectSingleNode("/Site/Certificates/SSLCert[@Identifier='" +
                identifier + "']");

            if (cert_element == null)
            {
                throw new InvalidDataException("Cannot find the STS SSLCert in site.xml (" + site_xml_path + ").");
            }

            XmlNode file_attr = cert_element.SelectSingleNode("@File");

            if (file_attr == null)
            {
                throw new InvalidDataException("Cannot find the STS SSLCert in site.xml (" + site_xml_path + ").");
            }

            XmlNode password_element = cert_element.SelectSingleNode("Password");

            // bring it together
            string cert_path = Path.Combine(secure_unc, file_attr.Value);
            
            string password = (password_element == null ? "" : password_element.InnerText);            

            //Again, to alleviate concerns about file locking in environments, just guarantee a quick read of the data (request from the deployment team).            
            X509Certificate2 cert = new X509Certificate2(File.ReadAllBytes(cert_path), password);

            return cert;
        }

        /// <summary>
        /// Removes the master key via xkeymgr.exe
        /// </summary>
        public static void RemoveMasterKey()
        {
            ProcessStartInfo info = new ProcessStartInfo("xkeymgr.exe", "removemk 1");
            Process ps = Process.Start(info);
            ps.WaitForExit();
            ps.Close();
        }

        /// <summary>
        /// Checks to see if the master key is already installed on the client
        /// </summary>
        /// <returns>true of installed otherwise false</returns>
        public static bool IsMasterKeyInstalled()
        {
            bool keyInstalled = true;
            ProcessStartInfo info = new ProcessStartInfo("xkeymgr.exe", "dumpmk 1");
            info.RedirectStandardError = true;
            info.UseShellExecute = false;
            Process ps = Process.Start(info);
            ps.WaitForExit();
            string szerr = ps.StandardError.ReadToEnd();
            if (szerr.Contains("0x80090016"))
            {
                keyInstalled = false;
            }
            ps.Close();
            return keyInstalled;
        }

        /// <summary>
        /// Installs the master key on the local client
        /// </summary>
        public static void InstallMasterKey()
        {
            string secure_unc = Config.GetSetting(Setting.setup_secureUNC);
            string masterKeyPath = Path.Combine(secure_unc, "MasterKeyV1.prv");

            ProcessStartInfo info = new ProcessStartInfo("xkeymgr.exe", "storemk " + masterKeyPath);
            Process ps = Process.Start(info);
            ps.WaitForExit();
            ps.Close();
        }
    }
    
    public class XSTSSaml2Token
    {
        // Constants
        const String DEFAULTISSUERNAME = "xsts.xboxlive.com";
        const String DEFAULTSUBJECTURI = "urn:oasis:names:tc:SAML:2.0:cm:bearer";
        const String DEFAULTAPPLIESTOADDRESS = "http://localhost/CacheService/CacheService.svc";
        const double DEFAULTNOTONORAFTER = 4; 

        // Members
        private X509Certificate2 m_SigningCert; 
        private X509Certificate2 m_EncryptingCert; 

        private X509AsymmetricSecurityKey m_EncryptingKey = null;
        private Saml2SecurityToken m_SecurityToken = null;

        /// <summary>
        /// Expose the assertion directly in case someone wants to fudge around with it manually,
        /// especially for negative test cases.        
        /// </summary>
        public Saml2Assertion Assertion
        {
            get
            {
                return m_SecurityToken.Assertion;
            }            
        }

        public bool Encrypt
        {
            get;
            set;
        }


        /// <summary>
        /// Class representing XSTS Saml2 Token.  A default token will be generated.
        /// </summary>
        /// <param name="signingKey">Saml2Token signing key</param>
        public XSTSSaml2Token(X509Certificate2 signingCert, X509Certificate2 encryptingCert)
        {            
            m_SigningCert = signingCert;
            m_EncryptingCert = encryptingCert;

            // Initialize Security Token
            SetDefaultSecurityToken();
            SetCredentials();
        }

        /// <summary>
        /// Class representing XSTS Saml2 Token.  A default token will be generated.
        /// </summary>
        /// <param name="signingKey">Saml2Token signing key</param>
        public XSTSSaml2Token(X509Certificate2 signingCert) : this(signingCert, XstsUtil.GetXstsEncryptingCertificate())
        {            
        }

        /// <summary>
        /// Makes up some claims and values
        /// </summary>
        public void GenerateClaims()
        {
            m_SecurityToken = new Saml2SecurityToken(new Saml2Assertion(new Saml2NameIdentifier(DEFAULTISSUERNAME)));

            // Default Assertions and claims
            m_SecurityToken.Assertion.Subject = new Saml2Subject(new Saml2SubjectConfirmation(new System.Uri(DEFAULTSUBJECTURI)));

            this.AddAttribute(AuthClaimTypes.DeviceId, "FA00FFFFFFFFFFFF", ClaimValueTypes.HexBinary);
            this.AddAttribute(AuthClaimTypes.FlowToken, "2775B7313111D777", ClaimValueTypes.HexBinary);
            this.AddAttribute(AuthClaimTypes.PartnerXuid, "4CBFC226D066EF9357AF0AD81B669092B04F4B6A", ClaimValueTypes.HexBinary);

            this.AddAttribute(AuthClaimTypes.DeviceType, "Xbox360", ClaimValueTypes.String);
            this.AddAttribute(AuthClaimTypes.AgeGroup, "Adult", ClaimValueTypes.String);
            this.AddAttribute(AuthClaimTypes.Gamertag, "MyFirstTokenGamertag", ClaimValueTypes.String);
            this.AddAttribute(AuthClaimTypes.Status, "Ok", ClaimValueTypes.String);
            this.AddAttribute(AuthClaimTypes.Tier, "Gold", ClaimValueTypes.String);

            this.AddAttribute(AuthClaimTypes.TitleId, "4294836224", ClaimValueTypes.Integer);
            this.AddAttribute(AuthClaimTypes.TitleVersion, "1", ClaimValueTypes.Integer);
            this.AddAttribute(AuthClaimTypes.Country, "103", ClaimValueTypes.Integer);
            this.AddAttribute(AuthClaimTypes.Language, "1", ClaimValueTypes.Integer);
            this.AddAttribute(AuthClaimTypes.Puid, "985160461755820", ClaimValueTypes.Integer);
            this.AddAttribute(AuthClaimTypes.Xuid, "2533274790395915", ClaimValueTypes.Integer);

            this.AddAttribute(AuthClaimTypes.ClientIpPort, "10.124.130.54:65535", AuthClaimValueTypes.IpAddress);

            this.AddAttribute(AuthClaimTypes.Privileges, "255", AuthClaimValueTypes.IntegerArray);            
            

            // Default Assertion Conditions
            Saml2Conditions conditions = new Saml2Conditions();
            conditions.NotBefore = DateTime.Now;
            conditions.NotOnOrAfter = DateTime.Now.AddHours(DEFAULTNOTONORAFTER);
            conditions.AudienceRestrictions.Add(new Saml2AudienceRestriction(new System.Uri(DEFAULTAPPLIESTOADDRESS)));

            // Apply Defaults to Security Token
            m_SecurityToken.Assertion.Conditions = conditions;
            SetCredentials();
        }

        /// <summary>
        /// Makes up some claims and values, specifically claims that are for the http://xboxlive.com applies to.
        /// </summary>
        public void GenerateXboxLiveClaims ()
        {
            m_SecurityToken = new Saml2SecurityToken(new Saml2Assertion(new Saml2NameIdentifier(DEFAULTISSUERNAME)));

            // Default Assertions and claims
            m_SecurityToken.Assertion.Subject = new Saml2Subject(new Saml2SubjectConfirmation(new System.Uri(DEFAULTSUBJECTURI)));

            this.AddAttribute(AuthClaimTypes.DeviceId, "FA00FFFFFFFFFFFF", ClaimValueTypes.HexBinary);
            this.AddAttribute(AuthClaimTypes.DeviceType, "Xbox360", ClaimValueTypes.String);

            this.AddAttribute(AuthClaimTypes.FlowToken, "2775B7313111D777", ClaimValueTypes.HexBinary);

            this.AddAttribute(AuthClaimTypes.TitleId, "4294836224", ClaimValueTypes.Integer);
            this.AddAttribute(AuthClaimTypes.TitleVersion, "1", ClaimValueTypes.Integer);

            this.AddAttribute(AuthClaimTypes.AgeGroup, "Adult", ClaimValueTypes.String);
            this.AddAttribute(AuthClaimTypes.ClientIpPort, "10.124.130.54:65535", AuthClaimValueTypes.IpAddress);
            this.AddAttribute(AuthClaimTypes.Country, "103", ClaimValueTypes.Integer);
            this.AddAttribute(AuthClaimTypes.Gamertag, "MyFirstGamertag", ClaimValueTypes.String);
            this.AddAttribute(AuthClaimTypes.Language, "1", ClaimValueTypes.Integer);
            this.AddAttribute(AuthClaimTypes.Privileges, 
                "220,221,223,224,225,226,227,228,229,230,231,232,233,234,235,236,237,238,239,240,241,242,243,245,246,247,248,249,250,251,252,253,254,255",
                AuthClaimValueTypes.IntegerArray);
            this.AddAttribute(AuthClaimTypes.Puid, "985160461755820", ClaimValueTypes.Integer);
            this.AddAttribute(AuthClaimTypes.Status, "Ok", ClaimValueTypes.String);
            this.AddAttribute(AuthClaimTypes.Tier, "Gold", ClaimValueTypes.String);
            this.AddAttribute(AuthClaimTypes.Xuid, "2533274790395915", ClaimValueTypes.Integer);

            // Default Assertion Conditions
            Saml2Conditions conditions = new Saml2Conditions();
            conditions.NotBefore = DateTime.Now;
            conditions.NotOnOrAfter = DateTime.Now.AddHours(DEFAULTNOTONORAFTER);
            conditions.AudienceRestrictions.Add(new Saml2AudienceRestriction(new System.Uri(DEFAULTAPPLIESTOADDRESS)));

            // Apply Defaults to Security Token
            m_SecurityToken.Assertion.Conditions = conditions;
            SetCredentials();
        }

        /// <summary>
        /// Private method to set the default security token
        /// </summary>
        private void SetDefaultSecurityToken()
        {
            m_SecurityToken = new Saml2SecurityToken(new Saml2Assertion(new Saml2NameIdentifier(DEFAULTISSUERNAME)));

            // Default Assertions
            m_SecurityToken.Assertion.Subject = new Saml2Subject(new Saml2SubjectConfirmation(new System.Uri(DEFAULTSUBJECTURI)));

            // Default Assertion Conditions
            Saml2Conditions conditions = new Saml2Conditions();
            conditions.NotBefore = DateTime.Now;
            conditions.NotOnOrAfter = DateTime.Now.AddHours(DEFAULTNOTONORAFTER);
            conditions.AudienceRestrictions.Add(new Saml2AudienceRestriction(new System.Uri(DEFAULTAPPLIESTOADDRESS)));

            // Apply Defaults to Security Token
            m_SecurityToken.Assertion.Conditions = conditions;            
        }        

        private void SetCredentials()
        {
            X509SecurityToken token = new X509SecurityToken(m_SigningCert);
            SecurityKeyIdentifierClause signingSkic = token.CreateKeyIdentifierClause<X509IssuerSerialKeyIdentifierClause>();
            SecurityKeyIdentifier signingSki = new SecurityKeyIdentifier(signingSkic);        
            
            if (Encrypt && m_EncryptingCert != null)
            {
                SecurityKeyIdentifierClause encryptingClause = new X509RawDataKeyIdentifierClause(m_EncryptingCert);
                SecurityKeyIdentifier encryptingSki = new SecurityKeyIdentifier(encryptingClause);
                m_EncryptingKey = (X509AsymmetricSecurityKey)encryptingSki.CreateKey();
            }            

            if (m_SecurityToken != null)
            {
                m_SecurityToken.Assertion.SigningCredentials = new X509SigningCredentials(m_SigningCert, signingSki);
                if (Encrypt && m_EncryptingCert != null)
                    m_SecurityToken.Assertion.EncryptingCredentials = new EncryptedKeyEncryptingCredentials(m_EncryptingCert);
            }
        }        

        /// <summary>
        /// Add an existing Saml2Attribute to the token
        /// </summary>
        /// <param name="attribute">The Saml2Attribute to be added</param>
        public void AddAttribute(Saml2Attribute attribute)
        {
            if (m_SecurityToken == null)
            {
                throw new Exception("Cannot add attributes to a null Security Token (m_SecurityToken is null)");
            }

            //Let's use one statement for now. This may change in the future 
            //but for now one statement encompasses all of our claims.
            if (m_SecurityToken.Assertion.Statements.Count > 0)
                ((Saml2AttributeStatement)m_SecurityToken.Assertion.Statements[0]).Attributes.Add(attribute);
            else
                m_SecurityToken.Assertion.Statements.Add(new Saml2AttributeStatement(attribute));            
        }

        /// <summary>
        /// Add a Saml2Attribute via a name/value pair
        /// </summary>
        /// <param name="name">name to be added</param>
        /// <param name="value">value to be added</param>
        public void AddAttribute(String name, String value)
        {
            AddAttribute(new Saml2Attribute(name, value));
        }

        /// <summary>
        /// Add a Saml2Attribute via a name
        /// </summary>
        /// <param name="name">name to be added</param>
        /// <param name="value">value to be added</param>
        public void AddAttribute(String name)
        {
            AddAttribute(new Saml2Attribute(name));
        }

        /// <summary>
        /// Add a Saml2Attribute via a name/value pair + type
        /// </summary>
        /// <param name="name">name to be added</param>
        /// <param name="value">value to be added</param>
        public void AddAttribute(String name, String value, string type)
        {
            Saml2Attribute attr = new Saml2Attribute(name, value);
            attr.AttributeValueXsiType = type;
            AddAttribute(attr);
        }

        /// <summary> Adds an attribute and automatically determines and sets the type based on the attribute name. </summary>
        public void AddAutoTypedAttribute(string name, string value)
        {
            string type = Microsoft.XboxLive.Auth.Claims.AuthClaimTypes.ValueTypes.Get(name);
            if (type == null)
            {
                Global.RO.Debug("Unknown type for claim attribute name " + name + ".  Defaulting to string.");
                type = ClaimValueTypes.String;
            }

            AddAttribute(name, value, type);
        }

        /// <summary>
        /// Convert the XSTSSaml2Token to a String
        /// </summary>
        /// <returns>XElement parsed String</returns>
        public override String ToString()
        {
            Saml2SecurityTokenHandler tokenHandler = new Saml2SecurityTokenHandler();
            SetCredentials();
            StringBuilder tokenString = new StringBuilder();
            tokenHandler.WriteToken(new XmlTextWriter(new StringWriter(tokenString)), m_SecurityToken);

            return tokenString.ToString();
        }       
    }

    public class XSTSAASG
    {        
        static string requestBase;
        public static X509Certificate2 RelyingPartyCert = XstsUtil.GetXstsEncryptingCertificate();
        public string RPUrl;
        public string SneakyXBL20;
        public string AuthorizationHdr;

        public HttpStatusCode StatusCode;
        public string XErr;

        const string xmacsRpsSite = "kdc.test.xboxlive.com"; //default to test environments
	    const string XSTS_PATH = "/XSts/xsts.svc/IWSTrust13";

        #region WP7ClientCert config
        private X509Certificate2 ClientCertificate;
        public bool UseSSL { get; set; }
        public bool UseCert { get; set; }
        public static bool _CertCheckDisabled { get; set; }
        public static RemoteCertificateValidationCallback AllGood = null;
        #endregion 

        private string clientCertNameOverride = "_default_";
        private bool clientCertNameOverriden;        
        public string ClientCertNameOverride
        {
            get
            {
                return clientCertNameOverride;
            }

            set
            {
                clientCertNameOverriden = true;
                clientCertNameOverride = value;
            }
        }

        private string clientCertThumbprintOverride = "_default_";
        private bool clientCertThumbprintOverriden;
        public string ClientCertThumbprintOverride
        {
            get
            {
                return clientCertThumbprintOverride;
            }

            set
            {
                clientCertThumbprintOverriden = true;
                clientCertThumbprintOverride = value;
            }
        }

        static XSTSAASG()
        {
            AllGood = delegate(object sender, System.Security.Cryptography.X509Certificates.X509Certificate certificate,
                                            System.Security.Cryptography.X509Certificates.X509Chain chain,
                                            System.Net.Security.SslPolicyErrors sslPolicyErrors)
            {
                return true; // **** Always accept
            };
        }

        public XSTSAASG()
        {
            UseSSL = false;
            UseCert = false;

            if (String.IsNullOrEmpty(requestBase))
            {
                using (FileStream fs = new FileStream(@"SuitesData\XSTS\issuerequestbase.xml", FileMode.Open))
                using (StreamReader sr = new StreamReader(fs))
                {
                    requestBase = sr.ReadToEnd();
                }
            }
        }

        private string GetRequestUrl()
        {
            string url;
            IPEndPoint viIP;
                        
            viIP = Global.XEnv.GetVirtualInterface(Interface.authsg);
            url = "http://" + viIP.ToString() + XSTS_PATH;
            
            return url;
        }

        public string SendHTTPRequest(RSTGenerator gen, string memberName, long puid, X509Certificate2 clientCertificate)
        {
            ClientCertificate = clientCertificate;

            //Customize this later if tests require it.
            UseSSL = clientCertificate != null;
            UseCert = UseSSL;
            //@@

            String reqUrl = GetRequestUrl();
            string ticket = GetPassportTicketSelfGen(memberName, puid);

            NameValueCollection headers = new NameValueCollection();

            if (!gen.UseDelegationToken)
            {
                if (!String.IsNullOrEmpty(SneakyXBL20))
                {
                    headers.Add("Authorization", "XBL2.0 x=" + SneakyXBL20);
                }
                else if (!String.IsNullOrEmpty(AuthorizationHdr))
                {
                    headers.Add("Authorization", string.Format(AuthorizationHdr, ticket));
                }
                else
                {
                    headers.Add("Authorization", "WLID1.0 t=" + ticket);
                    AAInfoWrapper info = new AAInfoWrapper();

                    AAInfo.MarshallToHeaders(headers, info);
                }
            }
            
            if (gen.UseDelegationToken || clientCertNameOverriden || clientCertThumbprintOverriden)
            {
	            headers.Add(XHttpHdr.LOADBALANCER_ISSSL, "true");

                if (clientCertNameOverriden && ClientCertNameOverride != "_default_")
                {
                    if (ClientCertNameOverride != null)
                    {
                        headers.Add(XHttpHdr.CERT_SUBJECT, ClientCertNameOverride);                        
                    }
                }
                else 
                {
                    headers.Add(XHttpHdr.CERT_SUBJECT, RelyingPartyCert.SubjectName.Name);                    
                }

                if (clientCertThumbprintOverriden && ClientCertThumbprintOverride != "_default_")
                {
                    if (ClientCertThumbprintOverride != null)
                    {
                        headers.Add(XHttpHdr.CERT_THUMBPRINT, ClientCertThumbprintOverride);
                    }
                }
                else
                {
                    headers.Add(XHttpHdr.CERT_THUMBPRINT, RelyingPartyCert.Thumbprint);
                }
            }

            if (!String.IsNullOrEmpty(RPUrl))
            {
                gen.AppliesTo = new System.ServiceModel.EndpointAddress(RPUrl);
            }

            string rst = String.Format(requestBase, Guid.NewGuid(), XSTS_PATH, gen.BuildRST());            

            byte[] content = System.Text.ASCIIEncoding.ASCII.GetBytes(rst);

            return PostRequest(reqUrl, "POST", content, true, headers);
        }

        public WebRequest GetWebRequestForAA(Uri uri)
        {
            // override uri to point at the AuthSG virtual interface
            string scheme_part = uri.GetLeftPart(UriPartial.Scheme);
            IPEndPoint authsg_ipe = Global.XEnv.GetVirtualInterface(VirtualInterface.authsg);
            if (UseSSL)
            {
                scheme_part = scheme_part.Replace(Uri.UriSchemeHttp, Uri.UriSchemeHttps);
                authsg_ipe = Global.XEnv.GetVirtualInterface(VirtualInterface.authsg_ssl);

                // Also, disable certificate checking
                if (!_CertCheckDisabled)
                {
                    System.Net.ServicePointManager.ServerCertificateValidationCallback +=
                        delegate(object sender, System.Security.Cryptography.X509Certificates.X509Certificate certificate,
                                                System.Security.Cryptography.X509Certificates.X509Chain chain,
                                                System.Net.Security.SslPolicyErrors sslPolicyErrors)
                        {
                            return true; // **** Always accept
                        };
                    _CertCheckDisabled = true;
                }
            }

            string authsg_vi = authsg_ipe.ToString();
            string new_uri = scheme_part + authsg_vi + uri.PathAndQuery;
            Uri newUri = new Uri(new_uri);

            HttpWebRequest ans = WebRequest.Create(newUri) as HttpWebRequest;

            if (UseSSL && UseCert)
            {
                
                {
                    // Use this bit of .Net specific trickery to enable our use of whatever client certificate we want in
                    // HttpWebRequest.  See this documentation on SslStream http://msdn.microsoft.com/en-us/library/ms145057.aspx
                    // The Note down below mentions this "technique" of caching an SSL state
                    TcpClient tcp = new TcpClient(authsg_ipe.Address.ToString(), authsg_ipe.Port);
                    SslStream ssl = new SslStream(tcp.GetStream(), false, AllGood, PickMyCert);
                    ssl.AuthenticateAsClient(authsg_ipe.Address.ToString(), new X509CertificateCollection(new X509Certificate[] { ClientCertificate }),
                        System.Security.Authentication.SslProtocols.Default, false);

                    // create a request that we don't care about
                    HttpClient.Request req = new HttpClient.Request(authsg_vi, uri.PathAndQuery);

                    ssl.Write(req.ToBytes());
                    ssl.Flush();
                    // this read is necessary to force the client certificate
                    ssl.Read(new byte[1], 0, 1);
                    ssl.Close();
                }
                
                ans.ClientCertificates.Add(ClientCertificate);
            }
            return ans;
        }        

        private X509Certificate PickMyCert(object sender, string targetHost, X509CertificateCollection localCertificates,
            X509Certificate remoteCertificate, string[] acceptableIssuers)
        {
            return ClientCertificate;
        }

        public string GetPassportTicketSelfGen(string memberName, long puid)
        {
            return AuthClientBase.GetAAPassportTicketSelfGen(memberName, puid);
        }

        /// <summary>
        /// Posts an HTTP request to a given endpoint.
        /// </summary>
        /// <param name="url"></param>
        /// <param name="method"></param>
        /// <param name="content"></param>
        /// <param name="fKeepAlive"></param>
        /// <returns></returns>
        private string PostRequest(string url, string method, byte[] content, bool fKeepAlive, NameValueCollection headers)
        {            
            try
            {                
                HttpWebRequest webreq = (HttpWebRequest)GetWebRequestForAA(new Uri(url));
                Global.RO.Debug("HTTP Request: {0}", webreq.RequestUri.ToString());
                webreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
                webreq.UserAgent = "XSTSTest/0.1";

                webreq.KeepAlive = fKeepAlive;
                webreq.Method = method;
                webreq.Timeout = 20000;
                webreq.ContentType = "application/soap+xml; charset=utf-8"; // @@@?                                
                webreq.ContentLength = content == null ? 0 : content.Length;

                if (headers != null)
                    webreq.Headers.Add(headers);                
                
                //IFLC header                
                if (!String.IsNullOrEmpty(webreq.Address.Query))
                {
                    byte[] queryStringBytes = System.Text.Encoding.UTF8.GetBytes(webreq.Address.Query.Substring(1));
                    MemoryStream streamQuery = new MemoryStream(queryStringBytes);
                    string sig = LogCollectorCrypto.CreateSignature(streamQuery);
                    webreq.Headers.Add("X-IFLCDIGEST", sig);
                }


                // Set all headers prior to this!
                if (content != null)
                {
                    // This initiates the send, btw                    
                    webreq.GetRequestStream().Write(content, 0, content.Length);
                }

                // Finish and get response
                HttpWebResponse webresp = (HttpWebResponse)webreq.GetResponse();

                // Read body
                StreamReader sr = new StreamReader(webresp.GetResponseStream());
                string contentResponse = sr.ReadToEnd();

                StatusCode = webresp.StatusCode;
                XErr = webresp.Headers["X-Err"];

                webresp.Close();
                sr.Close();

                return contentResponse;
            }
            catch (WebException we)
            {
                // We throw, so no need to print this
                // ro.Error("Got WebException:\n{0}", we.ToString());
                Global.RO.Warn("WebException: {0}, Status {1}", we.Message, we.Status);

                if (we.Response != null)
                {
                    StreamReader sr = null;
                    try
                    {
                        Global.RO.Debug("WebException Response headers:\n{0}", we.Response.Headers);

                        //                     sr = new StreamReader(we.Response.GetResponseStream());
                        //                     String s = sr.ReadToEnd();

                    }
                    finally
                    {
                        we.Response.Close();
                        if (sr != null)
                            sr.Close();
                    }
                }

                throw;
            }
        }
        /// <summary>
        /// This class exposes the protected fields of an AAInfo object for writing.
        /// Ripped right out of sts test and modified for my convenience.
        /// </summary>
        public class AAInfoWrapper : xonline.common.service.AAInfo
        {
            // Expose the constructor
            public AAInfoWrapper()
                : base()
            {
                _ipAddressInternet = "";
                _certDeviceId = "";
                _samlToken = "";
            }

            // These properties are serialized to the AuthZ header
            public new ulong PassportPuid { get { return _passportPuid; } set { _passportPuid = value; } }
            public new string IpAddressInternet { set { _ipAddressInternet = value; } }
            public new Floken FlowToken { set { _flowToken = value; } }
            public new ulong? LiveXuid { set { _liveXuid = value; } }
            public new ulong PassportCId { get { return _passportCId; } set { _passportCId = value; } }
            public new DateTime NotAfter { get { return _notAfterDateTime; } set { _notAfterDateTime = value; } }
            public new DateTime IssueInstant { get { return _issueInstantDateTime; } set { _issueInstantDateTime = value; } }
            public new string CertDeviceId { get { return _certDeviceId; } set { _certDeviceId = value; } }
            public string SamlToken { get { return _samlToken; } set { _samlToken = value; } }

            // These properties are not serialized
            public xonline.common.service.XblSamlToken SamlSecurityToken { set { _xblSamlToken = value; } }
            public new System.Net.IPAddress OriginatingIP { set { _originatingIP = value; } }
            public new byte? CountryId { set { _countryId = value; } }
            public new System.Collections.BitArray UserPrivileges { set { _userPrivileges = value; } }

            #region AAInfo Abstract Members

            // No need to implement these.

            protected override void PopulateLiveXuid()
            {
                throw new NotImplementedException();
            }

            protected override void PopulateUserInfo()
            {
                throw new NotImplementedException();
            }

            protected override void PopulateUserPrivileges()
            {
                throw new NotImplementedException();
            }

            #endregion
        }
    }

    public class LogCollectorCrypto
    {

        private static readonly byte[] keyMask = new byte[] 
        {
            0xbb, 0xe9, 0x98, 0x69, 0xb9, 0x8d, 0xc8, 0xfd, 
            0x8a, 0x69, 0x19, 0xb9, 0x09, 0x88, 0xc8, 0xfd,
            0x2b, 0x09, 0xd9, 0x69, 0x39, 0xa9
        };
        private static readonly byte[] protectedKey = new byte[]
        {
            0xa7, 0x80, 0xa9, 0x04, 0x22, 0x4f, 0xd6, 0x1e, 0x03, 0x5f, 0x51, 0x02, 0xae, 0x34, 0xcb, 0x7a
        };

        private static byte[] GetKey()
        {
            byte[] signingKey = new byte[protectedKey.Length];

            for (int i = 0; i < protectedKey.Length; i++)
            {
                signingKey[i] = (byte)(keyMask[i] ^ protectedKey[i]);
            }

            return signingKey;
        }

        public static bool VerifySignature(byte[] signature, Stream content)
        {
            using (HMACSHA1 hasher = new HMACSHA1(GetKey()))
            {
                content.Seek(0, SeekOrigin.Begin);
                byte[] computedSignature = hasher.ComputeHash(content);

                if (computedSignature.Length != signature.Length)
                {
                    return false;
                }

                for (uint currentByte = 0; currentByte < computedSignature.Length; ++currentByte)
                {
                    if (signature[currentByte] != computedSignature[currentByte])
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        public static string CreateSignature(Stream content)
        {
            using (HMACSHA1 hasher = new HMACSHA1(GetKey()))
            {
                byte[] computedSignature = hasher.ComputeHash(content);

                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                foreach (byte chunk in computedSignature)
                {
                    sb.Append(chunk.ToString("X2"));
                }

                return sb.ToString();
            }
        }
    }

    public class SimpleXSTSClient
    {
        private Uri audienceUri;
        private Saml2SecurityToken token;
        private string tokenString;
        private KdcUser user;
        public int UserIndex
        {
            get;
            set;
        }        
        
        public SimpleXSTSClient()
        {
            UserIndex = 0;        
        }

        public string GetClaimValue(string claimType)
        {
            if (token != null && token is Saml2SecurityToken)
            {
                Saml2SecurityToken t = (Saml2SecurityToken)token;
                List<Saml2Statement> statements = new List<Saml2Statement>(t.Assertion.Statements);

                if (statements.Count > 1 || statements.Count < 0)
                    throw new Exception("Expected only 1 SAML statement. Found " + statements.Count);
                foreach (Saml2Statement statement in statements)
                {
                    if (statement is Saml2AttributeStatement)
                    {
                        Saml2AttributeStatement attribStatement = (Saml2AttributeStatement)statement;

                        foreach (Saml2Attribute attrib in attribStatement.Attributes)
                            if (attrib.Name == claimType)
                                return attrib.Values[0];
                    }
                }
            }
            return null;
        }

        #region Token Getting/Creating helpers
        /// <summary>
        /// Gets a token from the STS. Grabs a string then parses it. 
        /// Some useful references:     
        /// WSTrust13Constants.RequestTypes.X    
        /// WSTrust13Constants.KeyTypes.X    
        /// Microsoft.IdentityModel.Tokens.SecurityTokenTypes.X    
        /// </summary>
        /// <returns></returns>
        public SecurityToken GetTokenFromSTS(RSTGenerator gen)
        {            
            string tokenString = GetTokenStringFromSTS(gen);        
            return ParseToken(tokenString);
        }

        public string GetTokenStringFromSTS(RSTGenerator gen)
        {
            if (user == null)
            {
                user = new KdcUser();
                user.CreateUser(false);
            }

            return GetTokenStringFromSTS(gen, user);
        }

        public string GetTokenStringFromSTS(RSTGenerator gen, KdcUser user)
        {
            if (this.user != user)
                this.user = user;

            CSGInfo slot = GetSlot();
            slot.SetUserPuid(0, user.UserID);
            tokenString = GetTokenStringFromSTS(gen, slot, 0);
            //Store the parsed token.
            token = ParseToken(tokenString);
            return tokenString;
        }       

        /// <summary>
        /// Generates a request to the STS, fills in some values for the SGInfo, then grabs the token as a string. 
        /// Not the full response, just the token. Some useful references:     
        /// WSTrust13Constants.RequestTypes.X    
        /// WSTrust13Constants.KeyTypes.X    
        /// Microsoft.IdentityModel.Tokens.SecurityTokenTypes.X    
        /// </summary>
        /// <returns></returns>
        public string GetTokenStringFromSTS(RSTGenerator gen, CSGInfo slot, int userIndex)
        {
            string tokenString = null;
            string responseXml;

            audienceUri = gen.AppliesTo.Uri;           
            
            XSTSIssueXRL xrl = new XSTSIssueXRL();            
            
            
            slot.SetTier(0, XOn.XONLINE_TIER_GOLD);
            slot.SetRegionInfo(XOn.XONLINE_COUNTRY_UNITED_STATES, XOn.XC_LANGUAGE_ENGLISH);
            

            xrl.RPUrl = gen.AppliesTo.Uri.ToString();            

            Puid p = (Puid)slot.GetUserPuid(UserIndex); //For formatting
            if (null == gen.AdditionalContext)
            {
                gen.AdditionalContext = new AdditionalContext();
                if (gen.XuidOverride == null)
                    gen.AdditionalContext.Items.Add(new ContextItem(new Uri(AuthClaimTypes.Xuid), p.ToString()));
                else
                    gen.AdditionalContext.Items.Add(new ContextItem(new Uri(AuthClaimTypes.Xuid), gen.XuidOverride));
            }

            xrl.RstGen = gen;
            xrl.Slot = slot;
            xrl.ManualSlotSetup = true;
            xrl.Execute();

            byte[] contents;

            if (xrl.xAct.ResponseContents == null)
                contents = xrl.xAct.ErrorContents;
            else
                contents = xrl.xAct.ResponseContents;

            using (MemoryStream ms = new MemoryStream(contents))
            using (StreamReader rdr = new StreamReader(ms))
            {
                responseXml = rdr.ReadToEnd();
            }
            

            XDocument responseXmlDoc = XDocument.Parse(responseXml);
            var descendants = responseXmlDoc.Descendants("{urn:oasis:names:tc:SAML:2.0:assertion}Assertion");
            
            if (descendants.Count() < 1)
                descendants = responseXmlDoc.Descendants("{urn:oasis:names:tc:SAML:2.0:assertion}EncryptedAssertion");
            
            if (descendants.Count() > 0)
            {
                tokenString = descendants.ElementAt(0).ToString(SaveOptions.DisableFormatting);
                Global.RO.Debug(GetFormattedXMLString(tokenString));
            }

            if (tokenString != null) //LOLWUT STF BUG - need to investigate. If I log a null logging seems to stop...
            {
                Global.RO.Debug(tokenString);
            }

            if (tokenString == null)
            {
                Global.RO.Debug("The token was null.");
                throw new Exception(responseXml);
            }                   

            return tokenString;
        }

        public CSGInfo GetSlot()
        {
            CSGInfo slot = new CSGInfo();
            slot.Initialize();
            slot.machinePuid = 0xFA00FFFFFFFFFFFF;
            slot.ClearServices();
            slot.AddService((int)XOService.Vortex);
            slot.AddService((int)XOService.XSts);
            slot.SetPrivilege((int)XOn.XPRIVILEGE_ADD_FRIEND);
            return slot;
        }

         /// <summary>
        /// Turns the token string into a proper SecurityToken object.
        /// </summary>
        /// <param name="xmlString"></param>
        /// <returns></returns>
        public static Saml2SecurityToken ParseToken(string xmlString)
        {
            Saml2SecurityToken token = null;

            using (MemoryStream tokenStream = new MemoryStream())
            using (StreamWriter wr = new StreamWriter(tokenStream))
            {
                wr.Write(xmlString);
                wr.Flush();
                tokenStream.Position = 0;

                List<Saml2SecurityToken> tokens = new List<Saml2SecurityToken>();
                Saml2SecurityTokenHandler h = new Saml2SecurityTokenHandler();
                h.Configuration = new Microsoft.IdentityModel.Tokens.SecurityTokenHandlerConfiguration();

                SecurityTokenHandlerCollection collection = SecurityTokenHandlerCollection.CreateDefaultSecurityTokenHandlerCollection();

                // Create the service token resolver from the service certificate.
                List<SecurityToken> serviceTokens = new List<SecurityToken>();
                // This service certificate is considered to have been defined elsewhere
                serviceTokens.Add(new X509SecurityToken(XstsUtil.GetXstsEncryptingCertificate()));
                SecurityTokenResolver serviceResolver = SecurityTokenResolver.CreateDefaultSecurityTokenResolver(serviceTokens.AsReadOnly(), false);

                h.Configuration.ServiceTokenResolver = serviceResolver;

                // Create the issuer  token resolver from the service certificate.
                List<SecurityToken> issuerTokens = new List<SecurityToken>();
                issuerTokens.Add(new X509SecurityToken(XstsUtil.GetXstsSigningCertificate()));
                SecurityTokenResolver issuerResolver = SecurityTokenResolver.CreateDefaultSecurityTokenResolver(issuerTokens.AsReadOnly(), false);
                h.Configuration.IssuerTokenResolver = issuerResolver;


                token = (Saml2SecurityToken)h.ReadToken(XmlReader.Create(new StringReader(xmlString)));

                //SecurityTokenResolver outOfBandTokenResolver = SecurityTokenResolver.CreateDefaultSecurityTokenResolver(new ReadOnlyCollection<Saml2SecurityToken>(tokens), true);

                //using (XmlReader r = XmlReader.Create(tokenStream))
                //{
                //    token = (Saml2SecurityToken)WSSecurityTokenSerializer.DefaultInstance.ReadToken(r, outOfBandTokenResolver);
                //}
            }
            return token;
        }

        public static RSTGenerator CreateDefaultRST()
        {
            RSTGenerator gen = new RSTGenerator();

            gen.ReplyTo = "http://www.w3.org/2005/08/addressing/anonymous";
            gen.AppliesTo = new System.ServiceModel.EndpointAddress("http://xboxlive.com");
            gen.RequestType = WSTrust13Constants.RequestTypes.Issue;
            gen.TokenType = Microsoft.IdentityModel.Tokens.SecurityTokenTypes.OasisWssSaml2TokenProfile11;
            gen.KeyType = WSTrust13Constants.KeyTypes.Bearer;

            return gen;
        }

        public static string GetFormattedXMLString(string xml)
        {
            XDocument formattedXmlDoc = XDocument.Parse(xml);
            return formattedXmlDoc.ToString();
        }

        #endregion        
    }

    public static class UserCreator
    {
        public static int UserCreateCount = 10;
        public static TimeSpan UserCreateTimeout = TimeSpan.FromMinutes(5);
        public static Queue<KdcUser> sharedUsers = new Queue<KdcUser>();
        public static Int32 totalUsersCreated = 0;

        private static AutoResetEvent userAvailable = new AutoResetEvent(false);
        private static Boolean creatingUsers = false;
        private static Boolean createUsersFailed = false;

        /// <summary>
        /// Provides an easy way to create a bunch of users at the 'same' time so 
        /// that we don't have to wait 30 seconds each time a user is created, we 
        /// just wait in batches.  
        /// </summary>
        /// <param name="createGoldUser">If true, Gold users will be created</param>
        /// <returns>A valid IUser if the creation was successful</returns>
        public static KdcUser GetSharedUser()
        {
            KdcUser newUser = null;

            do
            {
                // If there are no users and nobody is creating users
                if (sharedUsers.Count == 0 && !creatingUsers)
                {
                    if (createUsersFailed)
                    {
                        // This indicates a fatal failure in the user creation thread
                        // This is to allow optimistic retry if we run the tests again later.
                        createUsersFailed = false;
                        throw new UnexpectedTestResultException("Create users thread failed to create any users.");
                    }
                    else
                    {
                        Global.RO.Info("Starting background thread to create users...");

                        // Starting a background thread to create some users
                        new Thread(new ThreadStart(CreateSharedUsers)).Start();

                        // Yield to the new user creation thread
                        Thread.Sleep(100);
                    }
                }

                // We'll wait for the user queue for some length of time 
                // before giving up. This will occur if we just can't create
                // a user, or if the creation thread deadlocked.
                if (Monitor.TryEnter(sharedUsers, UserCreateTimeout))
                {
                    try
                    {
                        if (sharedUsers.Count > 0)
                        {
                            Global.RO.Debug("Got a new user from the queue.");
                            newUser = sharedUsers.Dequeue();
                        }
                    }
                    finally
                    {
                        Monitor.Exit(sharedUsers);
                    }

                    if (newUser == null)
                    {
                        // We didn't get a user yet, but it's probably being 
                        // created so just wait a bit before checking again.
                        Global.RO.Debug("No user available yet.");
                        userAvailable.WaitOne(10000, false);
                    }
                }
                else
                {
                    // This means that we were unable to acquire the lock 
                    // after the given timeout.
                    throw new UnexpectedTestResultException(
                        "Unable to acquire user queue lock.  This indicates a problem creating users.");
                }

            } while (newUser == null);

            return newUser;
        }

        private static void CreateSharedUsers()
        {
            Int32 retriesLeft = 3;
            Int32 usersBeingCreated = 0;
            Int32 xcacheRefreshIntervalMs = 5000;

            try
            {
                creatingUsers = true;

                for (int i = 0; i < UserCreateCount; i++)
                {
                    Global.RO.Debug("Creating user ({0})...", i);
                    try
                    {
                        DateTime startTime = DateTime.UtcNow;
                        Interlocked.Increment(ref usersBeingCreated);

                        KdcUser newUser = new KdcUser();
                        newUser.CreateUser(false);

                        TimeSpan dur = DateTime.UtcNow - startTime;
                        Int32 durMs = (int)dur.TotalMilliseconds;
                        Global.RO.Info("User created in {0}ms.", durMs);

                        // Now we've successfully created a user, spawn a thread to
                        // wait until the user is ready, then queue it up.
                        new Thread((ThreadStart)(() =>
                        {
                            try
                            {
                                Int32 sleepDuration = xcacheRefreshIntervalMs;
                                Global.RO.Info("Sleeping for {0}s until they are picked up by XCache", (Int32)(sleepDuration / 1000));
                                Thread.Sleep(sleepDuration);

                                Interlocked.Increment(ref totalUsersCreated);
                                Global.RO.Debug("User ready, adding to queue ({0})...", totalUsersCreated);
                                ReturnSharedUser(newUser);
                            }
                            finally
                            {
                                // Now we're done creating the user (or we failed)
                                Interlocked.Decrement(ref usersBeingCreated);
                            }

                            // Yield to somebody else so they can get the lock and grab the now ready user
                            System.Threading.Thread.Sleep(0);
                        })).Start();
                    }
                    catch
                    {
                        // We failed user creation, we need to decrement the users being created count
                        Interlocked.Decrement(ref usersBeingCreated);

                        // If we didn't manage to create any users yet
                        if (sharedUsers.Count == 0)
                        {
                            // and there are no retries left
                            if (--retriesLeft < 0)
                            {
                                // Then throw the exception out
                                throw;
                            }
                            else
                            {
                                i--;
                                Global.RO.Warn("User creation failed.  {0} Retries left", retriesLeft);
                            }
                        }
                        else
                        {
                            // But if we made at least one user, then return that user and 
                            // stop creating users for new.  It's probably a transient error 
                            // and we'll try again next time someone asks for a user
                            Global.RO.Warn("Failed to create a user, after at least one was created. Probably a transient error");
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // If we're throwing an exception, the user 
                // creation failed so signal that to the users
                createUsersFailed = true;

                // Hmm, STF doesn't catch this exception, just dump it out
                Global.RO.Error("User creation failed.");
                Global.RO.Error(ex.ToString());
                //throw;
            }
            finally
            {
                // We don't want somebody else to come in and try to create some 
                // users, so wait here until the other requests complete
                while (usersBeingCreated > 0)
                {
                    Thread.Sleep(1000);
                }
                Global.RO.Debug("Finished creating users.");

                creatingUsers = false;
            }
        }

        public static void ReturnSharedUser(KdcUser user)
        {
            if (user != null)
            {
                lock (sharedUsers)
                {
                    sharedUsers.Enqueue(user);
                }
                userAvailable.Set();
            }
        }
    }
}

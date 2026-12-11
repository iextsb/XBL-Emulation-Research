using System;
using System.Threading;
using System.Net;
using System.IO;
using System.Text;
using System.Security.Cryptography;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// Summary description for PassportFuzzer.
    /// </summary>
        public class PassportFuzzer
        {
            public static int PortNumer = 25130;

            internal static string _myurl;
            private HttpListener _listener;
            private Object _delock = new object();
            private bool _hasConnection;
            private object _connectionLock = new object();
            private Thread _thread;
            
            private WebExceptionStatus _desiredException;
            public WebExceptionStatus DesiredException
            {
                get { lock (_delock) return _desiredException; }
                set { lock (_delock) _desiredException = value; }
            }

            //Constructor
            public PassportFuzzer(string url)
            {
                _myurl = url;

                if (_listener != null)
                {
                    _listener.Prefixes.Clear();
                    _listener.Abort();
                    ((IDisposable)_listener).Dispose();
                    _listener = null;
                }
                _listener = new HttpListener();
                _listener.Prefixes.Add(_myurl + "/");

            }

            public  void StartFuzzer()
            {
                _thread = ThreadMaker.CreateThread(this.Bind);
                _thread.Start();
            }

            public  void StopFuzzer()
            {
                // Stop listening
                lock (_delock)
                {
                    try
                    {
                        _listener.Stop();
                        _listener.Close();
                    }
                    catch { }
                }

                _thread.Abort();
                System.Threading.Thread.Sleep(10*1000);
            }

            public void Bind()
            {
                Global.RO.Info("Starting httplistener on " + _myurl);
                _listener.Start();
                while (_listener.IsListening)
                {
                    HttpListenerContext context = _listener.GetContext();
                    SetConnection();
                    RequestProcessor rp = new RequestProcessor(context, _desiredException);
                    Thread request = ThreadMaker.CreateThread(rp.Process);
                    request.Start();
                }
            }

            private void SetConnection()
            {
                lock (_connectionLock)
                {
                    _hasConnection = true;
                }
            }

            public bool GotConnection()
            {
                bool res;
                lock (_connectionLock)
                {
                    res = _hasConnection;
                    _hasConnection = false;
                }
                return res;
            }

            public class RequestProcessor
            {
                private HttpListenerContext _context;
                private WebExceptionStatus _desiredException;

                public RequestProcessor(HttpListenerContext context, WebExceptionStatus desiredException)
                {
                    _desiredException = desiredException;
                    _context = context;
                }

                public void Process()
                {
                    Thread.Sleep(100);
                    _context.Response.ContentType = "text/xml";
                    Global.RO.Debug("Got listener from: {0} RawURL: [{1}]", _context.Request.RemoteEndPoint, _context.Request.RawUrl);
                    try
                    {
                        if(_desiredException == WebExceptionStatus.ReceiveFailure)
                        {
                            _context.Response.Abort();
                        }
                        else if(_desiredException == WebExceptionStatus.Timeout)
                        {
                            Thread.Sleep(60000);
                        }
                        else if(_desiredException == WebExceptionStatus.Success)
                        {
                            string baseXML = GetBaseXML(_context.Request.RawUrl);
                            _context.Response.ContentType = "text/xml";
                            string xml = string.Format(baseXML, _myurl);
                            _context.Response.ContentEncoding = Encoding.ASCII;
                            _context.Response.ContentLength64 = xml.Length;
                            BinaryWriter writer = new BinaryWriter(_context.Response.OutputStream);
                            writer.Write(Encoding.ASCII.GetBytes(xml));
                        }
                        else
                        {
                            string baseXML = GetBaseXML(_context.Request.RawUrl);
                            _context.Response.ContentType = "text/xml";
                            string xml = string.Format(baseXML, _myurl);
                            _context.Response.ContentEncoding = Encoding.ASCII;
                            _context.Response.ContentLength64 = xml.Length;
                            BinaryWriter writer = new BinaryWriter(_context.Response.OutputStream);
                            writer.Write(Encoding.ASCII.GetBytes(xml));
                        }
                    }
                    catch (Exception e)
                    {
                        Global.RO.Warn("unhandled exception:\r\n" + e.ToString());
                    }
                    try
                    {
                        _context.Response.Close();
                    }
                    catch (Exception e)
                    {
                        Global.RO.Warn("unhandled exception:\r\n" + e.ToString());
                    }

                }

                private  string GetBaseXML(string rawUrl)
                {
                    string baseXML=null;
                    string siteAddress = Global.XEnv.GetSetting("passport_siteAddress");
                    
                    switch(rawUrl)
                    {
                        case "/Login":
                            baseXML = "<Envelope xmlns='http://schemas.xmlsoap.org/soap/envelope/' xmlns:ps='http://schemas.microsoft.com/Passport/SoapServices/EncProxyV1'>"+
                                                "<Header><psf:pp xmlns:psf='http://schemas.microsoft.com/Passport/SoapServices/SOAPFault'>"+
                                                "<ps:TokenResponse id='" + siteAddress + "'><psf:reqstatus>0x00000000</psf:reqstatus><psf:reqdetail></psf:reqdetail></ps:TokenResponse></psf:pp><ps:PUID>00030000836B01CA</ps:PUID>" +
                                                "<wsse:Security xmlns:wsse=\"http://schemas.xmlsoap.org/ws/2003/06/secext\" xmlns:wssc=\"http://schemas.xmlsoap.org/ws/2004/04/sc\">"+
                                                "<Timestamp xmlns=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-utility-1.0.xsd\" Id=\"TS\"><Created>2008-12-11T18:13:00Z</Created><Expires>2008-12-11T18:18:00Z</Expires></Timestamp>"+
                                                "<wssc:DerivedKeyToken Id=\"SignKey\"><wsse:SecurityTokenReference><wsse:Reference URI=\"#SymToken\"></wsse:Reference></wsse:SecurityTokenReference>"+
                                                "<wssc:Nonce>yBsep31TifZASCB8nM6+RfEilOKIIE9r/EpuGijl63A=</wssc:Nonce></wssc:DerivedKeyToken><wssc:DerivedKeyToken Id=\"EncKey\"><wsse:SecurityTokenReference><wsse:Reference URI=\"#SymToken\"></wsse:Reference></wsse:SecurityTokenReference><wssc:Nonce>zKjgJhME0MWbpwoETB0zkePk349C3VSNtBjky4qs88g=</wssc:Nonce></wssc:DerivedKeyToken><Signature xmlns=\"http://www.w3.org/2000/09/xmldsig#\"><SignedInfo><CanonicalizationMethod Algorithm=\"http://www.w3.org/2001/10/xml-exc-c14n#\"></CanonicalizationMethod><SignatureMethod Algorithm=\"http://www.w3.org/2000/09/xmldsig#hmac-sha1\"></SignatureMethod><Reference URI=\"#RSTR\"><Transforms><Transform Algorithm=\"http://www.w3.org/2001/10/xml-exc-c14n#\"></Transform></Transforms><DigestMethod Algorithm=\"http://www.w3.org/2000/09/xmldsig#sha1\"></DigestMethod><DigestValue>/1VV9dyKbaBrU/Zl2QUOPFL6mCA=</DigestValue></Reference><Reference URI=\"#TS\"><Transforms><Transform Algorithm=\"http://www.w3.org/2001/10/xml-exc-c14n#\"></Transform></Transforms><DigestMethod Algorithm=\"http://www.w3.org/2000/09/xmldsig#sha1\"></DigestMethod><DigestValue>AhIIeblWuZ5eJYp2cqany8kB0xo=</DigestValue></Reference></SignedInfo><SignatureValue>c036Qaq/rYC9ekvo8oTrGjOgkgE=</SignatureValue><KeyInfo><wsse:SecurityTokenReference><wsse:Reference URI=\"#SignKey\"></wsse:Reference></wsse:SecurityTokenReference></KeyInfo></Signature></wsse:Security></Header><Body><EncryptedData xmlns=\"http://www.w3.org/2001/04/xmlenc#\" Id=\"RSTR\" Type=\"http://www.w3.org/2001/04/xmlenc#Element\"><EncryptionMethod Algorithm=\"http://www.w3.org/2001/04/xmlenc#tripledes-cbc\"></EncryptionMethod><KeyInfo><wsse:SecurityTokenReference xmlns:wsse=\"http://schemas.xmlsoap.org/ws/2003/06/secext\"><wsse:Reference URI=\"#EncKey\"></wsse:Reference></wsse:SecurityTokenReference></KeyInfo>"+
                                                "<CipherData><CipherValue>eqxsjA+hKSChlaf9BR1d5Y6H4Qm1Z970AVlq7kyZkJdzC8O1uNa4maY4vvw4oMLrx9ezB2qGfz3MAjawqeTyjjg3cebEapbtWtnEgz0jRag0cD5jX+8toBBjXol/FN3vg5hD8/SehNU3bM6pwOqv8VhKP5eZfiXhv7yZNJRPxwwrj7v8TIstHwR0SIjIkQUO1/L9aj+YkeSibfU3olzo10bm041ebZ2zMwTDplrmBOituU68i26wwIQSHakXXsqYLXIjg7Gcs4w2RXPWRKEGJArVsPR5dthZiXS2yAWO8OwP32rMX2nDleYdbhqosTNL/3HPdxxh43dLKxQ5Sc27tOs3BkWq5/Vs1TMZM6gk7Ih72WTjHaSCa1rt9/378M0LL9qSmjaSLhCbiN1nqwBYVEQQ7NPOofE7hRQbb0Rh8h9/yrpgOXy7NESl/TBdjQZxQ1VGwaOXFlD9o1M91RQNXeaZK5iBSAEF1w6rmaXgDQrMcNxlU2OOphRPO4+d/5Ab2QrSYf3FRJWEgt0HID2di8Sikz6BHphHbVunKgnhj47jwb7uUIlE4ywnL4JpJKnBlI/+MqJxpnBt8wv9YdwLMVgDWgzo2UQFr+2epyx4WqRYdDYHY3lMt3KlP7Huxlh6bjVopkqpUwLSWmczjHACUkr5GGvmbvaL+Mv9kTsGvoGzvUmt8DR4pfS8VNxQShzGMG3dputQKO/MkKbXJlHuzXvtwrgCwvB521LQs3KzqnTvINQ9qpSFON5owRaNdcmUDzG/lxnz7n06L8cAxQM9Jxa9PI9Lmul+MFb594tMZudmcMgMqFOOkXlt9zaH86Of0NFONYfyDNPfj/5z4wUhNIdrjjasKKJvMd2+Gowsf9OpHkvjx2eSCwrxKgHloAoYgV4HoLByiFd244uoflaWRfrY4vOXkCvrOqj1H1MYqTYiBboDcTgYNbdIKDLIQN3QiCLHWURFNveh+CEBGOvdBXvuO/+3xKlukWUP5ijNtiHYV8kVBJo/xo6zBEH7MukRcJeF3zSmjCwQ/upog1ucbYajguWx2LWuLhEfISWYhdTURBT+D803Uu073ggYRpZLKSr7UUMsPVIUiTqCI1hur3BzPhuLnJmMhYn7yt2Z5r5j+QKJUfo19KmSDiDPpQBhxDWvz7PZLwZNq7hi3JBW9MoIcg3YVjOEciAgGbbQ5Oh4tCClt3WmEHSB4FYyiIVA/zxZKMD/JkJC5aLV7U+NQoCnDXGLjPW3jToNnnELmgwYQWnpApq7A2H4r0386DOp4eFPNEisihaoemdrS3RDsTLT1Fef3xXqYExcylOA+kWY0WlyCVfFMA9eV0/ClxN4EejB8QvVZBIYcref9sKMoXJg5BtLF3oi9WObTG9paUoP2vWvl9uJePWClgaiTGZz84q/32lgwXh0X7Pkxp48Z/oVt9kSGcEJTjGjvBPeEZ0wS20gWzWBLUlTMDP8s6C/Y5NYN9/S6vCiYAF+pXRUpNM/VcfTqcvq</CipherValue></CipherData></EncryptedData></Body></Envelope>\r\n";
                            break;

                            case "/fakedpartner.xml":
                            baseXML = "<Partner ValidUntil=\"12/12/2010\" Version=\"2007.07.10.00.05.31\">  <PassportNetwork>  <Domain Name=\"default\" DomainSuffix=\"default\">  <Id>1</Id>  <DefaultLCID>0409</DefaultLCID>  <AcceptanceMarkHorzGIF LCID=\"lang_replace\">{0}/%L/mppnacceptancemarkhorz.gif</AcceptanceMarkHorzGIF>  <AcceptanceMarkVertGIF LCID=\"lang_replace\">{0}/%L/mppnacceptancemarkvert.gif</AcceptanceMarkVertGIF>  <AccountInfo LCID=\"lang_replace\">{0}/editprof.srf?lc=%L</AccountInfo>  <AccountServicesCred LCID=\"lang_replace\">{0}/credentials.srf?lc=%L</AccountServicesCred>  <AccountServicesMSN LCID=\"lang_replace\">{0}/?lc=%L</AccountServicesMSN>  <AccountServicesMSNCustomerSupport LCID=\"lang_replace\">{0}/customersupport.srf?lc=%L</AccountServicesMSNCustomerSupport>  <AccountServicesMSNPrivacySecurity LCID=\"lang_replace\">{0}/privacysecurity.srf?lc=%L</AccountServicesMSNPrivacySecurity>  <AccountServicesMSNXDA LCID=\"lang_replace\">{0}/loginmsn.srf?lc=%L</AccountServicesMSNXDA>  <AccountServicesMyKids LCID=\"lang_replace\">{0}/mykids.srf?lc=%L</AccountServicesMyKids>  <AccountServicesPP LCID=\"lang_replace\">{0}/?lc=%L</AccountServicesPP>  <AccountServicesPPCustomerSupport LCID=\"lang_replace\">{0}/customersupport.srf?lc=%L</AccountServicesPPCustomerSupport>  <AccountServicesPPPrivacySecurity LCID=\"lang_replace\">{0}/privacysecurity.srf?lc=%L</AccountServicesPPPrivacySecurity>  <AccountServicesProfile LCID=\"lang_replace\">{0}/profile.srf?lc=%L</AccountServicesProfile>  <Accrual LCID=\"lang_replace\">{0}/regprofileaccrual.srf?lc=%L</Accrual>  <MarketingOptOut LCID=\"lang_replace\">{0}/MarketingPreference.srf?lc=%L</MarketingOptOut>"+  
                                            "<AddAltEmail LCID=\"lang_replace\">{0}/AddAltEmail.srf?lc=%L</AddAltEmail>  <AgeBasedSiteConsent LCID=\"lang_replace\">{0}/ParentsIntro.srf?lc=%L</AgeBasedSiteConsent>  <Association LCID=\"lang_replace\">{0}</Association>  <AssociationServer LCID=\"lang_replace\">{0}/AssociationServer.srf</AssociationServer>  <AssociationServerPK LCID=\"lang_replace\">{0}/pksecure/AssociationServerPK.srf</AssociationServerPK>  <AssociationServerWSDL LCID=\"lang_replace\">{0}/AssociationServerWSDL.srf</AssociationServerWSDL>  <Auth LCID=\"lang_replace\">{0}/login.srf?lc=%L</Auth>  <PPAuth LCID=\"lang_replace\">{0}/login.srf?lc=%L</PPAuth>  <Auth1dot4 LCID=\"lang_replace\">{0}/login2.srf?lc=%L</Auth1dot4>  <AuthSecure LCID=\"lang_replace\">{0}/ppsecure/secure.srf?lc=%L</AuthSecure>  <PPAuthSecure LCID=\"lang_replace\">{0}/ppsecure/secure.srf?lc=%L</PPAuthSecure>  <AuthZ LCID=\"lang_replace\">{0}</AuthZ>  <AuthZServer LCID=\"lang_replace\">{0}/AuthorizationServer.srf</AuthZServer>  <AuthZServerPK LCID=\"lang_replace\">{0}/pksecure/AuthorizationServerPK.srf</AuthZServerPK>  <AuthZServerWSDL LCID=\"lang_replace\">{0}/AuthorizationServerWSDL.srf</AuthZServerWSDL>  <BrandName LCID=\"lang_replace\">Windows Live ID</BrandName>  <CertAuth LCID=\"lang_replace\">{0}/pksecure/certlogin.srf</CertAuth>  <ChangeAltEmail LCID=\"lang_replace\">{0}/ChangeAltEmail.srf?lc=%L</ChangeAltEmail>  <ChangeMemName LCID=\"lang_replace\">{0}/ChangeName.srf?lc=%L</ChangeMemName>  <ChangePassword LCID=\"lang_replace\">{0}/ChangePW.srf?lc=%L</ChangePassword>  <ChangeSecretQ LCID=\"lang_replace\">{0}/ChangeSQ.srf?lc=%L</ChangeSecretQ>  <CollectTOU LCID=\"lang_replace\">{0}/regprofileaccrual.srf?lc=%L</CollectTOU>  <Consent LCID=\"lang_replace\">{0}</Consent>  <ConsentServer LCID=\"lang_replace\">{0}/ConsentServer.srf</ConsentServer>  <ConsentServerPK LCID=\"lang_replace\">{0}/pksecure/ConsentServerPK.srf</ConsentServerPK>  <ConsentServerWSDL LCID=\"lang_replace\">{0}/ConsentServerWSDL.srf</ConsentServerWSDL>  <CookieDomain LCID=\"lang_replace\"></CookieDomain>  <COPPAPOLICY LCID=\"lang_replace\">{0}/ppnetworkhome.srf?lc=%L</COPPAPOLICY>  <COPPARelRequestResponse LCID=\"lang_replace\">{0}/ParentsIntro.srf?lc=%L</COPPARelRequestResponse>  <CustomerService LCID=\"lang_replace\">{0}/gls.srf?lc=%L&amp;urlID=ContactUs</CustomerService>  <DAExpireCookie LCID=\"lang_replace\">{0}/expirecookie.srf</DAExpireCookie>"+
                                            "<DefaultReturn LCID=\"lang_replace\">{0}/?lc=%L</DefaultReturn>  <DefaultLogoutReturn LCID=\"lang_replace\">{0}/gls.srf?urlID=msnhome&amp;lc=%L</DefaultLogoutReturn>  <DefaultSiteId LCID=\"lang_replace\">3</DefaultSiteId>  <DelegatedAdmin LCID=\"lang_replace\">{0}/DelegatedAdmin.wsdl</DelegatedAdmin>  <DigestLogin LCID=\"lang_replace\">{0}/digest.srf</DigestLogin>  <EditProfile LCID=\"lang_replace\">{0}/editprof.srf?lc=%L</EditProfile> 	<EmailPwdReset LCID=\"lang_replace\">{0}/resetpw.srf?lc=%L</EmailPwdReset> 	<EmailValidation LCID=\"lang_replace\">{0}/emailverify.srf?lc=%L</EmailValidation> 	<EmailValidationUI LCID=\"lang_replace\">{0}/emailval.srf?lc=%L</EmailValidationUI> 	<EncryptedProxiedAuth LCID=\"lang_replace\">{0}/proxyrst.srf?lc=%L</EncryptedProxiedAuth> 	<RSAPublicKey LCID=\"lang_replace\">{0}/ppsecure/JSPublicKey.srf</RSAPublicKey> 	<RSAJscript LCID=\"lang_replace\">{0}/ppsecure/js/PPRSAEnc.js</RSAJscript> 	<ForceHIP LCID=\"lang_replace\">{0}/forcehip.srf?lc=%L</ForceHIP> 	<HIPAudio LCID=\"lang_replace\">{0}/hipaudio.srf?lc=%L</HIPAudio> 	<HotmailCloseAccount LCID=\"lang_replace\">{0}/cgi-bin/sbox?rru=Accountclose</HotmailCloseAccount> 	<HotmailSupport LCID=\"lang_replace\">{0}/gls.srf?urlID=contactUs&amp;lc=%L</HotmailSupport> 	<KidsPassport LCID=\"lang_replace\">{0}/?lc=%L</KidsPassport> 	<LogoUrl LCID=\"lang_replace\">{0}/clientlogo.bmp</LogoUrl> 	<Logout LCID=\"lang_replace\">{0}/logout.srf?lc=%L</Logout> 	<PPLogout LCID=\"lang_replace\">{0}/logout.srf?lc=%L</PPLogout> 	<Mail LCID=\"lang_replace\">2</Mail> 	<ManageConsent LCID=\"lang_replace\">{0}/?lc=%L</ManageConsent> 	<MD5Auth LCID=\"lang_replace\">{0}/ppsecure/md5auth.srf?lc=%L</MD5Auth>"+ 	
                                            "<MD5Silent LCID=\"lang_replace\">{0}/md5silent.srf?lc=%L</MD5Silent> 	<MemSvc LCID=\"lang_replace\">702</MemSvc> 	<MessengerSupport LCID=\"lang_replace\">False</MessengerSupport> 	<MExists LCID=\"lang_replace\">{0}/md5silent.srf?lc=%L</MExists> 	<MobilePin LCID=\"lang_replace\">{0}/mobilecreds.srf?lc=%L</MobilePin> 	<MPP LCID=\"lang_replace\">{0}/</MPP> 	<MPPEdit LCID=\"lang_replace\">{0}/Edit.asp?lc=%L</MPPEdit> 	<NexusRedir LCID=\"lang_replace\">{0}/redir.asp</NexusRedir> 	<PaneHelpBase LCID=\"lang_replace\">{0}/</PaneHelpBase> 	<PaneHelpWLBase LCID=\"lang_replace\">{0}/</PaneHelpWLBase> 	<PassportHome LCID=\"lang_replace\">{0}/?lc=%L</PassportHome> 	<PassportImages LCID=\"lang_replace\">{0}/%L</PassportImages> 	<PassportInformationCenter LCID=\"lang_replace\">{0}/?lc=%L</PassportInformationCenter> 	<PassportNetworkHome LCID=\"lang_replace\">{0}/ppnetworkhome.srf?lc=%L</PassportNetworkHome> 	<PassportSettings LCID=\"lang_replace\">{0}</PassportSettings> 	<PassportSettingsServer LCID=\"lang_replace\">{0}/PPSettingsServer.srf</PassportSettingsServer> 	<PassportSettingsServerPK LCID=\"lang_replace\">{0}/pksecure/PPSettingsServerPK.srf</PassportSettingsServerPK> 	<PassportSettingsServerWSDL LCID=\"lang_replace\">{0}/PPSettingsServerWSDL.srf</PassportSettingsServerWSDL> 	<PassportSupport LCID=\"lang_replace\">{0}/gls.srf?urlID=contactUsPPN&amp;lc=%L</PassportSupport> 	<PasswordReset LCID=\"lang_replace\">{0}/resetpw.srf?lc=%L</PasswordReset> 	<PinPost LCID=\"lang_replace\">{0}/ppsecure/pinpost.srf?lc=%L</PinPost> 	<PinReg LCID=\"lang_replace\">{0}/pinreset.srf?lc=%L</PinReg> 	<PinReset LCID=\"lang_replace\">{0}/pinreset.srf?lc=%L</PinReset> 	<Post LCID=\"lang_replace\">{0}/ppsecure/post.srf?lc=%L</Post> 	<PPPost LCID=\"lang_replace\">{0}/ppsecure/post.srf?lc=%L</PPPost> 	<PostUpdate LCID=\"lang_replace\">{0}/ppsecure/silent.srf?lc=%L</PostUpdate> 	<PPDelete LCID=\"lang_replace\">{0}/closepassport.srf?lc=%L</PPDelete> 	<PrivacyPolicy LCID=\"lang_replace\">{0}/PPPrivacyStatement.srf?lc=%L</PrivacyPolicy> 	<PrivacyText LCID=\"lang_replace\">{0}/privacytext.srf?lc=%L</PrivacyText> 	<ProxyAuth LCID=\"lang_replace\">{0}/ppsecure/ClientProxy.srf?lc=%L</ProxyAuth> 	<Reauth LCID=\"lang_replace\">{0}/ppsecure/silent.srf?lc=%L</Reauth> 	<Registration LCID=\"lang_replace\">{0}/reg.srf?lc=%L</Registration> 	<RemoveAltEmail LCID=\"lang_replace\">{0}/RemoveAltEmail.srf?lc=%L</RemoveAltEmail>"+
                                            "<RemPassport LCID=\"lang_replace\"></RemPassport> 	<RevalidateEmailUrl LCID=\"lang_replace\">{0}/reval.srf?lc=%L</RevalidateEmailUrl> 	<SecureSigninGIF LCID=\"lang_replace\">{0}/%L/signin.gif</SecureSigninGIF> 	<SecureSigninLogo><![CDATA[<IMG SRC=\"{0}/1033/signin.gif\" CLASS=\"PassportSignIn\" BORDER=\"0\" ALT=\"Sign in to Windows Live ID\" ID=\"idSI\"/>]]></SecureSigninLogo> 	<SecureSigninLogoDefault LCID=\"lang_replace\"><![CDATA[<IMG SRC=\"{0}/%L/signin.gif\" CLASS=\"PassportSignIn\" BORDER=\"0\" ALT=\"Windows Live ID\" ID=\"idSI\"/>]]></SecureSigninLogoDefault> 	<SecureSignoutGIF LCID=\"lang_replace\">{0}/%L/signout.gif</SecureSignoutGIF> 	<SecureSignoutLogo><![CDATA[<IMG SRC=\"{0}/1033/signout.gif\" CLASS=\"PassportSignOut\" BORDER=\"0\" ALT=\"Sign out of Windows Live ID\" ID=\"idSO\"/>]]></SecureSignoutLogo> 	<SecureSignoutLogoDefault LCID=\"lang_replace\"><![CDATA[<IMG SRC=\"{0}/%L/signout.gif\" CLASS=\"PassportSignOut\" BORDER=\"0\" ALT=\"Windows Live ID\" ID=\"idSO\"/>]]></SecureSignoutLogoDefault> 	<SAPIAuthZ LCID=\"lang_replace\">{0}</SAPIAuthZ> 	<ServiceAPIAuthZServer LCID=\"lang_replace\">{0}/PPSAAuthz.srf</ServiceAPIAuthZServer> 	<ServiceAPIAuthZServerPK LCID=\"lang_replace\">{0}/pksecure/PPSAAuthzPK.srf</ServiceAPIAuthZServerPK> 	<ServiceAPIAuthZServerWSDL LCID=\"lang_replace\">{0}/PPSAAuthzWSDL.srf</ServiceAPIAuthZServerWSDL> 	<SAPICred LCID=\"lang_replace\">{0}</SAPICred> 	<ServiceAPICredentialServer LCID=\"lang_replace\">{0}/PPSACredential.srf</ServiceAPICredentialServer> 	<ServiceAPICredentialServerPK LCID=\"lang_replace\">{0}/pksecure/PPSACredentialPK.srf</ServiceAPICredentialServerPK> 	<ServiceAPICredentialServerWSDL LCID=\"lang_replace\">{0}/PPSACredentialWSDL.srf</ServiceAPICredentialServerWSDL> 	<SAPICSRExtProf LCID=\"lang_replace\">{0}</SAPICSRExtProf> 	<ServiceAPICSRExtProfileServer LCID=\"lang_replace\">{0}/PPSACSRExtProf.srf</ServiceAPICSRExtProfileServer> 	<ServiceAPICSRExtProfileServerPK LCID=\"lang_replace\">{0}/pksecure/PPSACSRExtProfPK.srf</ServiceAPICSRExtProfileServerPK> 	<ServiceAPICSRExtProfileServerWSDL LCID=\"lang_replace\">{0}/PPSACSRExtProfWSDL.srf</ServiceAPICSRExtProfileServerWSDL> 	<SAPINS LCID=\"lang_replace\">{0}</SAPINS> 	<ServiceAPINameSpaceServer LCID=\"lang_replace\">{0}/PPSANamespace.srf</ServiceAPINameSpaceServer> 	<ServiceAPINameSpaceServerPK LCID=\"lang_replace\">{0}/pksecure/PPSANamespacePK.srf</ServiceAPINameSpaceServerPK> 	<ServiceAPINameSpaceServerWSDL LCID=\"lang_replace\">{0}/PPSANamespaceWSDL.srf</ServiceAPINameSpaceServerWSDL>"+ 	
                                            "<AppIDServiceAPIServer LCID=\"lang_replace\">{0}/AppIDService.srf</AppIDServiceAPIServer> 	<AppIDServiceAPIServerPK LCID=\"lang_replace\">{0}/pksecure/AppIDServicePK.srf</AppIDServiceAPIServerPK> 	<AppIDServiceAPIServerWSDL LCID=\"lang_replace\">{0}/AppIDServiceWSDL.srf</AppIDServiceAPIServerWSDL> 	<SAPIProf LCID=\"lang_replace\">{0}</SAPIProf> 	<ServiceAPIProfileServer LCID=\"lang_replace\">{0}/PPSAProfile.srf</ServiceAPIProfileServer> 	<ServiceAPIProfileServerPK LCID=\"lang_replace\">{0}/pksecure/PPSAProfilePK.srf</ServiceAPIProfileServerPK> 	<ServiceAPIProfileServerWSDL LCID=\"lang_replace\">{0}/PPSAProfileWSDL.srf</ServiceAPIProfileServerWSDL> 	<SAPIRep LCID=\"lang_replace\">{0}</SAPIRep> 	<ServiceAPIReportServer LCID=\"lang_replace\">{0}/PPSACSR.srf</ServiceAPIReportServer> 	<ServiceAPIReportServerPK LCID=\"lang_replace\">{0}/pksecure/PPSACSRPK.srf</ServiceAPIReportServerPK> 	<ServiceAPIReportServerWSDL LCID=\"lang_replace\">{0}/PPSACSRWSDL.srf</ServiceAPIReportServerWSDL> 	<SAPISite LCID=\"lang_replace\">{0}</SAPISite> 	<ServiceAPISiteServer LCID=\"lang_replace\">{0}/PPSASite.srf</ServiceAPISiteServer> 	<ServiceAPISiteServerPK LCID=\"lang_replace\">{0}/pksecure/PPSASitePK.srf</ServiceAPISiteServerPK> 	<ServiceAPISiteServerWSDL LCID=\"lang_replace\">{0}/PPSASiteWSDL.srf</ServiceAPISiteServerWSDL> 	<HIPSOAPServer LCID=\"lang_replace\">{0}</HIPSOAPServer> 	<HIPSOAPServerPK LCID=\"lang_replace\">{0}/pksecure/HIPServerPK.srf</HIPSOAPServerPK> 	<HIPSOAPServerWSDL LCID=\"lang_replace\">{0}/HIPServerWSDL.srf</HIPSOAPServerWSDL>"+ 	
                                            "<ServiceClass1RegistrationAuthority LCID=\"lang_replace\">{0}</ServiceClass1RegistrationAuthority> 	<ServiceClass1RegistrationAuthorityApprove LCID=\"lang_replace\">{0}/pksecure/Cls1RA.srf</ServiceClass1RegistrationAuthorityApprove> 	<ServiceClass1RegistrationAuthorityProvision LCID=\"lang_replace\">{0}/ppsecure/Cls1RA.srf</ServiceClass1RegistrationAuthorityProvision> 	<ServiceClass1RegistrationAuthorityWSDL LCID=\"lang_replace\">{0}/Cls1RAWSDL.srf</ServiceClass1RegistrationAuthorityWSDL> 	<SigninGIF LCID=\"lang_replace\">{0}/%L/signin.gif</SigninGIF> 	<SigninLogo><![CDATA[<IMG SRC=\"{0}/1033/signin.gif\" CLASS=\"PassportSignIn\" BORDER=\"0\" ALT=\"Sign in to Windows Live ID\" ID=\"idSI\"/>]]></SigninLogo> 	<SigninLogoDefault LCID=\"lang_replace\"><![CDATA[<IMG SRC=\"{0}/%L/signin.gif\" CLASS=\"PassportSignIn\" BORDER=\"0\" ALT=\"Windows Live ID\" ID=\"idSI\"/>]]></SigninLogoDefault> 	<SignoutGIF LCID=\"lang_replace\">{0}/%L/signout.gif</SignoutGIF> 	<SignoutIconUrl LCID=\"lang_replace\">{0}/signouticon.bmp</SignoutIconUrl> 	<SignoutLogo><![CDATA[<IMG SRC=\"{0}/1033/signout.gif\" CLASS=\"PassportSignOut\" BORDER=\"0\" ALT=\"Sign out of Windows Live ID\" ID=\"idSO\"/>]]></SignoutLogo> 	<SignoutLogoDefault LCID=\"lang_replace\"><![CDATA[<IMG SRC=\"{0}/%L/signout.gif\" CLASS=\"PassportSignOut\" BORDER=\"0\" ALT=\"Windows Live ID\" ID=\"idSO\"/>]]></SignoutLogoDefault> 	<SupplementalAuthUrl LCID=\"lang_replace\"></SupplementalAuthUrl> 	<TermsOfUse LCID=\"lang_replace\">{0}/PPTOU.srf?lc=%L</TermsOfUse> 	<TermsOfUseText LCID=\"lang_replace\">{0}/termsofusetext.srf?lc=%L</TermsOfUseText>"+ 	
                                            "<TexasConsentResponse LCID=\"lang_replace\">{0}/fwlink/?linkid=8698</TexasConsentResponse> 	<TexasPCPage LCID=\"lang_replace\">{0}/fwlink/?linkid=8710</TexasPCPage> 	<Update LCID=\"lang_replace\"><![CDATA[<IMG SRC=\"{0}/update.srf$1&lc=%L\" BORDER=\"0\" ALT=\"Windows Live ID\"/>]]></Update> 	<UpdateSecure LCID=\"lang_replace\">{0}/update.srf</UpdateSecure> 	<WirelessAuth LCID=\"lang_replace\">{0}/login.srf?lc=%L</WirelessAuth> 	<WirelessPost LCID=\"lang_replace\"></WirelessPost> 	<WirelessReauth LCID=\"lang_replace\">{0}/ppsecure/silent.srf?lc=%L</WirelessReauth> 	<WirelessRegistration LCID=\"lang_replace\">{0}/reg.srf?lc=%L</WirelessRegistration> 	<XMLEditPassword LCID=\"lang_replace\">{0}/ppsecure/MSRV_ChangePW_ClientPost.srf</XMLEditPassword> 	<XMLLogin LCID=\"lang_replace\">{0}/ppsecure/clientpost.srf</XMLLogin> 	<XMLLogout LCID=\"lang_replace\">{0}/logoutxml.srf</XMLLogout> 	<MobileXMLLogin LCID=\"lang_replace\">{0}/mobilelogin.srf</MobileXMLLogin> 	<MobileXMLLogout LCID=\"lang_replace\">{0}/mobilelogout.srf</MobileXMLLogout> 	<XMLProfileRequest LCID=\"lang_replace\">{0}/ppsecure/ClientProfileRequest.srf</XMLProfileRequest> 	<XMLRegistration LCID=\"lang_replace\">{0}/clientreg.srf</XMLRegistration> 	<XMLResetPassword LCID=\"lang_replace\">{0}/ppsecure/MSRV_ResetPW_ClientPost.srf</XMLResetPassword> 	<XMLUpdate LCID=\"lang_replace\">{0}/ClientEditProf.srf</XMLUpdate> 	<LWAAuth LCID=\"lang_replace\">{0}/wlogin.srf</LWAAuth> 	<MobileServerAuth LCID=\"lang_replace\">{0}/login.srf?lc=%L</MobileServerAuth> 	<MobileServerLogout LCID=\"lang_replace\">{0}/logout.srf?lc=%L</MobileServerLogout> 	<MobileServerReg LCID=\"lang_replace\">{0}/ac?lc=%L</MobileServerReg> 	<MobilePost LCID=\"lang_replace\">{0}/ppsecure/post.srf?lc=%L</MobilePost> 	<MobileReg LCID=\"lang_replace\">{0}/MobileReg.srf?lc=%L</MobileReg> 	</Domain> 	</PassportNetwork> 	<Schemata> 	<Schema Name=\"core\" Version=\"1\"> 	<Attribute Name=\"memberName\" Type=\"text\" Access=\"ro\"/> 	<Attribute Name=\"memberIdLow\" Type=\"long\" Access=\"ro\"/> 	<Attribute Name=\"memberIdHigh\" Type=\"long\" Access=\"ro\"/> 	<Attribute Name=\"profileVersion\" Type=\"long\" Access=\"ro\"/> 	<Attribute Name=\"country\" Type=\"char\" Access=\"ro\" Size=\"2\"/> 	<Attribute Name=\"postalCode\" Type=\"text\" Access=\"ro\"/> 	<Attribute Name=\"region\" Type=\"long\" Access=\"ro\"/> 	<Attribute Name=\"city\" Type=\"long\" Access=\"ro\"/> 	<Attribute Name=\"lang_preference\" Type=\"word\" Access=\"ro\"/>"+
                                            "<Attribute Name=\"bday_precision\" Type=\"byte\" Access=\"ro\"/> 	<Attribute Name=\"birthdate\" Type=\"date\" Access=\"ro\"/> 	<Attribute Name=\"gender\" Type=\"char\" Access=\"ro\" Size=\"1\"/> 	<Attribute Name=\"preferredEmail\" Type=\"text\" Access=\"ro\"/> 	<Attribute Name=\"nickname\" Type=\"text\" Access=\"ro\"/> 	<Attribute Name=\"accessibility\" Type=\"byte\" Access=\"ro\"/> 	<Attribute Name=\"wallet\" Type=\"long\"/> 	<Attribute Name=\"directory\" Type=\"long\"/> 	<Attribute Name=\"\" Type=\"byte\"/> 	<Attribute Name=\"flags\" Type=\"long\"/> 	<Attribute Name=\"Firstname\" Type=\"text\" Access=\"ro\"/> 	<Attribute Name=\"Lastname\" Type=\"text\" Access=\"ro\"/> 	<Attribute Name=\"timezone\" Type=\"word\" Access=\"ro\"/> 	<Attribute Name=\"occupation\" Type=\"text\" Access=\"ro\"/> 	</Schema> 	</Schemata> 	<TicketSchemata> 	<Schema Name=\"core\" Version=\"3\"> 	<Attribute Name=\"DA-Skew\" Type=\"long\"/> 	<Attribute Name=\"CredInfo\" Type=\"long\"/> 	<Attribute Name=\"PassportFlags\" Type=\"long\"/> 	<Attribute Name=\"PinTime\" Type=\"long\"/> 	<Attribute Name=\"SiteCtxt\" Type=\"text\"/> 	<Attribute Name=\"CertIssuer\" Type=\"text\"/> 	<Attribute Name=\"MemberName\" Type=\"text\"/> 	<Attribute Name=\"CIDL\" Type=\"long\"/> 	<Attribute Name=\"CIDH\" Type=\"long\"/> 	</Schema> 	</TicketSchemata> 	<GenInfo> 	<DateTime>YYYY/MM/DD HH:MM:SS of run: 2007/07/10 00:05:31</DateTime> 	<InputFile>Input file run: file:///F:/pp50/Output/RELEASE/i386/setup/msi/Config/ClusterSpecific/int/PartnerXML/PartnerTemplate.xml</InputFile> 	<Server>Run on Server: PASSBLD08</Server> 	<EXEPath>Path to EXE: F:\\pp50\\passport\\Config\\Tools\\XMLGen\\XMLGen.wsf</EXEPath> 	<EnvOutput>Environments made in the run: int</EnvOutput> 	<Who>Who made the run: REDMOND\\ppbuild</Who> 	</GenInfo> </Partner>";
                            break;

                            default:
                            baseXML = "<SOAP:Envelope xmlns:SOAP=\"http://schemas.xmlsoap.org/soap/envelope/\"><SOAP:Body><GetSigninNamesAndCIDsForNetIDsResponse><pbstrCredXML><NETID2Name><SigninName NetID=\"0003000080091C04\" CID=\"5d0f2e073583de53\">someone@microsoft.com</SigninName></NETID2Name></pbstrCredXML></GetSigninNamesAndCIDsForNetIDsResponse></SOAP:Body></SOAP:Envelope>";
                            break;
                    }

                    return baseXML;
                }
            
            }


            private static string RequestToString(HttpListenerRequest request)
            {
                Stream stream = request.InputStream;
                long length = request.ContentLength64;
                return OutStreamToString(stream, length);

            }

            private static string OutStreamToString(Stream stream, long length)
            {
                Encoding encode = System.Text.Encoding.GetEncoding("utf-8");
                // Pipes the stream to a higher level stream reader with the required encoding format. 
                StreamReader readStream = new StreamReader(stream, encode);
                char[] read = new char[length];
                int count = readStream.Read(read, 0, read.Length);
                //respData = Encoding.UTF8.GetString(read);
                return new String(read, 0, count);
            }



        }
}

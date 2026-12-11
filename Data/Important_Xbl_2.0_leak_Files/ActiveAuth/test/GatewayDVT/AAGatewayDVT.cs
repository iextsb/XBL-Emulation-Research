using System;
using System.Net;
using System.Net.Cache;
using System.Net.Security;
using System.Web;
using System.Web.Hosting;
using System.IO;
using System.Security.Cryptography.X509Certificates;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.UserAccount;

using xonline.common.config;

namespace AAGatewayDVT
{

public class AAGatewayDVTTestBaseGroup : TestNode
{
    protected static Report           ro           = new Report("DVT");
    protected XblUser                 _CachedUser  = null;
    protected UacsCommon2             _uacs        = new UacsCommon2();

    [TestGroupSetup]
    public void Setup()
    {
        ro.Info("Enabling SSL callback to blindly accept all bad server certificates");
        ServicePointManager.ServerCertificateValidationCallback =
                    new RemoteCertificateValidationCallback(ValidateServerCertificate);

        //ServicePointManager.Expect100Continue = false;
    }

    // ------------------------------------------------------------------------
    //
    // ------------------------------------------------------------------------
    protected XblUser NewUser(bool fForceNew)
    {
        if (_CachedUser != null && !fForceNew)
            return _CachedUser;

        ro.Debug("Creating new user");
        XblUserSettings userSettings = new XblUserSettings(
            UserType.Silver,
            true);         // use real passport?
        userSettings.CountryId = XeUser.Country.US;
        XblUser u = _uacs.CreateUser(userSettings);
        ro.Debug("Created user @@@foo");

        _CachedUser = u;
        return u;
    }

    // ------------------------------------------------------------------------
    //
    // ------------------------------------------------------------------------
    protected string GetTicket(XblUser u, string policy)
    {
        // policy is LBI, MBI, MBI_SSL, etc
        PassportInfo ppi = _uacs.GetUserPassportInfo(u);
        //XblUserSettings settings = uacs.GetUserSetting(u);
        ro.Debug("Retrieving {0} ticket for {1} (0x{2:X})", policy, ppi.MemberName, ppi.PassportPuid);
        string ticket = AuthClientBase.GetAAPassportTicket(ppi.MemberName, ppi.Password, policy);
        return ticket;
    }

    // ------------------------------------------------------------------------
    //
    // ------------------------------------------------------------------------
    protected string BuildUrl(string xrlPath, bool fSsl)
    {
        // If using SSL, the name we use here in the URL must match what the 
        // certificate was issued to. Typically this is of the form 
        // "activeauth.test.xboxlive.com" for testnet. It seems this DNS name isn't 
        // necessarily set up, so we may need to use the IP directly. If that's the 
        // case, then we have to ignore SSL errors about an untrusted server.

        // We're assuming things aren't right and going straight to the IP. Only way 
        // to do it for an xblob, anyway.

        string url;
        IPEndPoint viIP;
        if (fSsl)
        {
            viIP = Global.XEnv.GetVirtualInterface(VirtualInterface.authsg_ssl);
            url = "https://" + viIP.ToString() + xrlPath;
        }
        else
        {
            viIP = Global.XEnv.GetVirtualInterface(VirtualInterface.authsg);
            url = "http://" + viIP.ToString() + xrlPath;
        }

        // @@@ hack hack hitting prod!
        //url = "https://activeauth.xboxlive.com" + xrlPath;

        ro.Debug(url);
        return url;

#if false
        // Assuming things are right
        Global.XEnv.GetVirtualInterface(VirtualInterface.xqry)
            string curr_env = Global.XEnv.GetEnv().ToLower();
        if      (curr_env == "stressnet")  return "activeauth.stress.xboxlive.com";
        else if (curr_env == "testnet")    return "activeauth.test.xboxlive.com";
        else if (curr_env == "stressnet2") return "activeauth.stress2.xboxlive.com";
        else
        {
            Global.RO.Warn("SSLHost: We are not coded for environment: " + Global.XEnv.GetEnv() + ", so defaulting to StressNet server.");
            return "activeauth.stress.xboxlive.com";
        }
#endif
    }


    // ------------------------------------------------------------------------
    //
    // ------------------------------------------------------------------------
    private static void ShowServicePointProperties(ServicePoint sp)
    {
        ro.Debug ("ServicePoint: HashCode = " + sp.GetHashCode());

        // Display the ServicePoint Internet resource address.
        ro.Debug ("ServicePoint: Address = {0} ", sp.Address.ToString ());

        // Display the date and time that the ServicePoint was last 
        // connected to a host.
        ro.Debug ("ServicePoint: IdleSince = " + sp.IdleSince.ToString ());

        // Display the maximum length of time that the ServicePoint instance  
        // is allowed to maintain an idle connection to an Internet  
        // resource before it is recycled for use in another connection.
        ro.Debug ("ServicePoint: MaxIdleTime = " + sp.MaxIdleTime);

        ro.Debug ("ServicePoint: ConnectionName = " + sp.ConnectionName);

        // Display the maximum number of connections allowed on this 
        // ServicePoint instance.
        ro.Debug ("ServicePoint: ConnectionLimit = " + sp.ConnectionLimit);

        // Display the number of connections associated with this 
        // ServicePoint instance.
        ro.Debug ("ServicePoint: CurrentConnections = " + sp.CurrentConnections);

        if (sp.Certificate == null)
            ro.Debug ("ServicePoint: Certificate = (null)");
        else
            ro.Debug ("ServicePoint: Certificate = " + sp.Certificate.ToString ());

        if (sp.ClientCertificate == null)
            ro.Debug ("ServicePoint: ClientCertificate = (null)");
        else
            Console. WriteLine ("ServicePoint: ClientCertificate = " + sp.ClientCertificate.ToString ());

        ro.Debug ("ServicePoint: ProtocolVersion = " + sp.ProtocolVersion.ToString ());
        ro.Debug ("ServicePoint: SupportsPipelining = " + sp.SupportsPipelining);
        ro.Debug ("ServicePoint: UseNagleAlgorithm = " + sp.UseNagleAlgorithm.ToString ());
        ro.Debug ("ServicePoint: Expect 100-continue = " + sp.Expect100Continue.ToString ());
    }


    // ------------------------------------------------------------------------
    //
    // ------------------------------------------------------------------------
    protected string PostRequest(string url, string passportTicket, string content, bool fKeepAlive)
    {
        try
        {
            HttpWebRequest webreq = (HttpWebRequest)WebRequest.Create(url);
            webreq.CachePolicy = new RequestCachePolicy(RequestCacheLevel.BypassCache);
            webreq.UserAgent = "AAGatewayDVT/0.1";

            webreq.KeepAlive = fKeepAlive;
            webreq.Method = "POST";
            webreq.ContentType = "application/x-www-form-urlencoded"; //"text/xml";
            webreq.ContentLength = content == null ? 0 : content.Length;

            // GetUserAuthorization, and probably others, requires the X-ClientType 
            // header.
            webreq.Headers.Add("X-ClientType", "panorama");

            if (passportTicket != null)
            {
                webreq.Headers.Add("Authorization", "WLID1.0 t=" + passportTicket);
            }

            // Set all headers prior to this!
            if (!String.IsNullOrEmpty(content))
            {
                // This initiates the send, btw
                StreamWriter sw = new StreamWriter(webreq.GetRequestStream(), System.Text.Encoding.ASCII);
                sw.Write(content);
                sw.Close();
            }

            ro.Debug("Request headers:\n{0}", webreq.Headers);

            // Finish and get response
            HttpWebResponse webresp = (HttpWebResponse)webreq.GetResponse();

            ro.Debug("Response headers:\n{0}", webresp.Headers);

            // Read body
            StreamReader sr = new StreamReader(webresp.GetResponseStream());
            string contentResponse = sr.ReadToEnd();

            webresp.Close();
            sr.Close();

            // Extra info about connection used
            ShowServicePointProperties(webreq.ServicePoint);

            //ro.Debug("Response (first 500 bytes):\n{0}", contentResponse.Substring(0, 
            //500));

            return contentResponse;
        }
        catch (WebException we)
        {
            // We throw, so no need to print this
            // ro.Error("Got WebException:\n{0}", we.ToString());
            ro.Warn("WebException: {0}, Status {1}", we.Message, we.Status);

            if (we.Response != null)
            {
                StreamReader sr = null;
                try
                {
                    ro.Debug("WebException Response headers:\n{0}", we.Response.Headers);

                    sr = new StreamReader(we.Response.GetResponseStream());
                    String s = sr.ReadToEnd();

                    // IIS can be very verbose...
                    //ro.Debug("WebException Response:\n{0}", s);

                    if (s.Contains("<Exception>"))
                    {
                        return s;
                    }
                    else
                    {
                        if (we.Response.Headers != null)
                        {
                            string[] headers = we.Response.Headers.GetValues("WWW-Authenticate");
                            if (headers != null && headers.Length > 0)
                            {
                                throw new UnauthorizedAccessException("WWW-Authenticate: " + headers[0]);
                            }
                        }
                    }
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

    // ------------------------------------------------------------------------
    // The following method is invoked by the RemoteCertificateValidationDelegate.
    // ------------------------------------------------------------------------
    public static bool ValidateServerCertificate(
        object sender,
        X509Certificate certificate,
        X509Chain chain,
        SslPolicyErrors sslPolicyErrors)
    {
        if (sslPolicyErrors == SslPolicyErrors.None)
            return true;

        ro.Warn("Certificate error (ignoring): {0}", sslPolicyErrors);

        // Always allow this client to communicate with "bad" servers.
        return true;
    }


}

[TestGroup, DVT]
public class GFWLSimulation : AAGatewayDVTTestBaseGroup
{
    protected const string _xrlGUA = "/xuacs/useraccount.asmx/GetUserAuthorization";
    protected const bool   _sslGUA = true;

    // These are kinda hacky, but I don't know how to put an option on the menu

    [TestCase]
    public void EnableExpect100ContinueHeader()
    {
        ServicePointManager.Expect100Continue = true;
    }
    
    [TestCase]
    public void DisableExpect100ContinueHeader()
    {
        ServicePointManager.Expect100Continue = false;
    }
        
        


    [TestCase, Description("Foo")]
    public void GetUserAuthorization_FirstReqRight()
    {
        XblUser u = NewUser(false);
        string  t = GetTicket(u, "MBI_SSL");
        string  requestStr = "serviceType=1&titleId=0";
        string  responseStr = PostRequest(BuildUrl(_xrlGUA, _sslGUA), t, requestStr, true);
    }

    [TestCase, Description("Foo")]
    public void GetUserAuthorization_FirstReqNoTicket()
    {
        XblUser u = NewUser(false);
        string  requestStr = "serviceType=1&titleId=0";
        try
        {
            string  responseStr = PostRequest(BuildUrl(_xrlGUA, _sslGUA), null, requestStr, true);
        }
        catch (UnauthorizedAccessException e)
        {
            ro.Info("Got expected error back: {0}", e.Message);
        }
    }

    [TestCase, Description("Foo")]
    public void GetUserAuthorization_FirstReqNoTicket_SecondReqRight()
    {
        XblUser u = NewUser(false);
        string  t = GetTicket(u, "MBI_SSL");
        string  requestStr = "serviceType=1&titleId=0";
        string  responseStr;
        
        try
        {
            // No ticket
            responseStr = PostRequest(BuildUrl(_xrlGUA, _sslGUA), null, requestStr, true);
        }
        catch (UnauthorizedAccessException)
        {
            // Expected to succeed
            responseStr = PostRequest(BuildUrl(_xrlGUA, _sslGUA), t, requestStr, true);
        }
    }

    [TestCase, Description("Foo")]
    public void GetUserAuthorization_FirstReqNoTicket_SecondReqRight_NoSsl()
    {
        XblUser u = NewUser(false);
        string  t = GetTicket(u, "MBI");
        string  requestStr = "serviceType=1&titleId=0";
        string  responseStr;
        
        try
        {
            // No ticket
            responseStr = PostRequest(BuildUrl(_xrlGUA, false), null, requestStr, true);
        }
        catch (UnauthorizedAccessException)
        {
            // Expected to succeed
            responseStr = PostRequest(BuildUrl(_xrlGUA, false), t, requestStr, true);
        }
    }

    [TestCase, Description("Foo")]
    public void GetUserAuthorization_FirstReqNoTicket_SecondReqRight_NoKeepAlive()
    {
        XblUser u = NewUser(false);
        string  t = GetTicket(u, "MBI_SSL");
        string  requestStr = "serviceType=1&titleId=0";
        string  responseStr;
        
        try
        {
            // No ticket
            responseStr = PostRequest(BuildUrl(_xrlGUA, _sslGUA), null, requestStr, false);
        }
        catch (UnauthorizedAccessException)
        {
            // Expected to succeed
            responseStr = PostRequest(BuildUrl(_xrlGUA, _sslGUA), t, requestStr, false);
        }
    }


}



}

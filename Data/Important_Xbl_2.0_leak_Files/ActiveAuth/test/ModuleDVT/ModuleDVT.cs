using System;
using System.Net;
using System.Web;
using System.Web.Hosting;
using System.IO;

using xonline.common.diagnostics;
using xonline.common.protocol;
using xonline.common.service;
using xonline.common.stfutil;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.UserAccount;

namespace ModuleDVT
{

public class ModuleDVTTestBaseGroup : TestNode
{
    protected const ulong             c_ppuid      = 0x0102030405060708;
    protected const string            c_internetip = "10.20.30.40";
    protected const ulong             c_xuid       = 0x1112131415161718;

    protected XblUser                 _CachedUser  = null;
    
    protected UacsCommon2    uacs         = new UacsCommon2();

    // -------------------------------------------------------------------------
    // MarshallAAInfoToContext - yanked from AuthUtils.cs in ActiveAuthModule
    // -------------------------------------------------------------------------
    public static void MarshallToContext(
        HttpContext ctx, 
        ulong       passportPuid, 
        string      ipAddressInternet)
    {
        MarshallToContext(ctx, passportPuid, ipAddressInternet, 0);
    }

    public static void MarshallToContext(
        HttpContext ctx, 
        ulong       passportPuid, 
        string      ipAddressInternet,
        ulong       xuid)
    {
        ctx.Items[AAInfo.c_CtxKey_PassportPuid]      = passportPuid;
        ctx.Items[AAInfo.c_CtxKey_IpAddressInternet] = ipAddressInternet;
        if (xuid != 0)
        {
            ctx.Items[AAInfo.c_CtxKey_LiveXuid] = xuid;
        }
    }

    protected HttpContext NewHttpContext()
    {
        StringWriter output = new StringWriter();
        SimpleWorkerRequest request = new SimpleWorkerRequest(
            "/app",     // virtual dir
            "c:\app",   // physical dir
            "/page",    // page
            null,       // query
            output);   // output
        HttpContext.Current = new HttpContext(request);
        return HttpContext.Current;
    }

    protected XblUser NewUser()
    {
        if (_CachedUser != null)
            return _CachedUser;

        XblUserSettings userSettings = new XblUserSettings(
            UserType.Silver,
            true);         // use real passport?
        userSettings.CountryId = XeUser.Country.US;
        XblUser u = uacs.CreateUser(userSettings);

        _CachedUser = u;
        return u;
    }

    protected void AreEqual(AAInfo aa1, AAInfo aa2)
    {
        Assert.IsTrue(aa1 != null, " - AAInfo1");
        Assert.IsTrue(aa2 != null, " - AAInfo2");
        Assert.AreEqual(aa1.PassportPuid, aa2.PassportPuid, " - PassportPuid");
        Assert.AreEqual(aa1.IpAddressInternet, aa2.IpAddressInternet, " - IpAddressInternet");
        Assert.AreEqual(aa1.LiveXuid, aa2.LiveXuid, " - LiveXuid");
        Assert.AreEqual(aa1.CountryId, aa2.CountryId, " - CountryId");
        for (int i = 0; i < 256; i++)
        {
            Assert.IsTrue(aa1.HasPrivilege(i) == aa2.HasPrivilege(i), " - Privilege" + i.ToString());
        }
    }

    protected void AreEqual(AAInfo aa, XblUser u)
    {
        PassportInfo ppi = uacs.GetUserPassportInfo(u);
        XblUserSettings settings = uacs.GetUserSetting(u);

        Assert.IsTrue(aa != null, " - AAInfo");
        Assert.IsTrue(u != null, " - XblUser");
        Assert.AreEqual(aa.PassportPuid, ppi.PassportPuid, " - PassportPuid");
        Assert.IsTrue(aa.IsUserValid, " - IsUserValid");
        Assert.AreEqual(aa.LiveXuid, u.Puid, " - LiveXuid");
        Assert.AreEqual(aa.CountryId, (byte)settings.CountryId, " - CountryId");
        Assert.IsTrue(aa.HasPrivilege(252), " - Privilege 252 (valid)");
        Assert.IsTrue(!aa.HasPrivilege(100), " - Privilege 100 (invalid)");
    }
}

[TestGroup, DVT, Owner("dvt"), TestFrequency("Regression")]
public class AAInfoMiddleTierTests : ModuleDVTTestBaseGroup
{
    [TestCase]
    public void MarshallContext()
    {
        NewHttpContext(); 
        AAInfo aa = AAInfoMiddleTier.NewLocalInstance(0, null, null);
        
        Assert.IsTrue(!AAInfo.IsActiveAuthAvailable, " - !Available");
        MarshallToContext(HttpContext.Current, c_ppuid, c_internetip);
        
        Assert.IsTrue(AAInfo.TryMarshallFromContext(HttpContext.Current, ref aa));
        Assert.IsTrue(AAInfo.IsActiveAuthAvailable, " - Available");
        Assert.AreEqual(aa.PassportPuid, c_ppuid);
        Assert.AreEqual(aa.IpAddressInternet, c_internetip);

        Assert.IsTrue(AAInfo.IsInternetTier, " - internet tier");
        Assert.IsTrue(!AAInfo.IsMiddleTier, " - not middle tier");
    }

    [TestCase]
    public void MarshallContextWithXuid()
    {
        NewHttpContext(); 
        AAInfo aa = AAInfoMiddleTier.NewLocalInstance(0, null, null);
        
        Assert.IsTrue(!AAInfo.IsActiveAuthAvailable, " - !Available");
        MarshallToContext(HttpContext.Current, c_ppuid, c_internetip, c_xuid);
        
        Assert.IsTrue(AAInfo.TryMarshallFromContext(HttpContext.Current, ref aa));
        Assert.IsTrue(AAInfo.IsActiveAuthAvailable, " - Available");
        Assert.AreEqual(aa.PassportPuid, c_ppuid);
        Assert.AreEqual(aa.IpAddressInternet, c_internetip);
        Assert.AreEqual(aa.LiveXuid, c_xuid);

        Assert.IsTrue(AAInfo.IsInternetTier, " - internet tier");
        Assert.IsTrue(!AAInfo.IsMiddleTier, " - not middle tier");
    }

    [TestCase]
    public void MarshallHeadersWebClient()
    {
        AAInfo aa1 = AAInfoMiddleTier.NewLocalInstance(c_ppuid, null, c_internetip);
        AAInfo aa2 = AAInfoMiddleTier.NewLocalInstance(0, null, null);

        // The Marshall call fails. Can't Set headers. Bummer for testing.
        //NewHttpContext();
        //AAInfo.MarshallToHeaders(HttpContext.Current.Request.Headers, aa1);
        //Assert.IsTrue(AAInfo.TryMarshallFromHeaders(HttpContext.Current.Request.Headers, ref aa2));
        
        HttpContext.Current = null;
        WebClient client = new WebClient();
        AAInfo.MarshallToHeaders(client.Headers, aa1);
        Assert.IsTrue(AAInfo.TryMarshallFromHeaders(client.Headers, ref aa2));
        
        Assert.AreEqual(aa1.PassportPuid, aa2.PassportPuid, " - PassportPuid");
        Assert.AreEqual(aa1.IpAddressInternet, aa2.IpAddressInternet, " - IpAddressInternet");

        // Can't really test headers, unfortunately, without being able to set headers in 
        // HttpContext.Current.Request
        //Assert.IsTrue(!AAInfo.IsInternetTier, " - not internet tier");
        //Assert.IsTrue(AAInfo.IsMiddleTier, " - middle tier");
    }

    [TestCase]
    public void TestCurrent()
    {
        AAInfo aa;
        NewHttpContext();
      
        // Not in cache, context, or headers
        Assert.IsTrue(AAInfoMiddleTier.Current == null);
        Assert.IsTrue(HttpContext.Current.Items[typeof(AAInfoMiddleTier).AssemblyQualifiedName] == null);
        
        MarshallToContext(HttpContext.Current, c_ppuid, c_internetip);
       
        // From local context (2/3)
        aa = AAInfoMiddleTier.Current;

        // AAInfoMiddleTier no longer will grab from the context; it MUST grab from the 
        // http headers. Since we can't set the http headers in the HttpContext.Current 
        // location, we can't test this. Bummer. 
#if false
        Assert.IsTrue(aa != null);
        Assert.AreEqual(aa.PassportPuid, c_ppuid);
        Assert.AreEqual(aa.IpAddressInternet, c_internetip);

        // From cache (1/3)
        MarshallToContext(HttpContext.Current, c_ppuid + 1, c_internetip + "1");  // marshall bogus info
        Assert.IsTrue(HttpContext.Current.Items[typeof(AAInfoMiddleTier).AssemblyQualifiedName] != null);
        aa = AAInfoMiddleTier.Current;
        Assert.IsTrue(aa != null);
        // Should match old values, not new ones
        Assert.AreEqual(aa.PassportPuid, c_ppuid);
        Assert.AreEqual(aa.IpAddressInternet, c_internetip);
#else
        Assert.IsTrue(aa == null);
#endif 
    }

    [TestCase, Ignore]
    public void TestAllUserInfoFields()
    {
        AAInfo aa;
        NewHttpContext();
        XblUser u = NewUser();
        PassportInfo ppi = uacs.GetUserPassportInfo(u);
        XblUserSettings settings = uacs.GetUserSetting(u);
       
        // Insert into context
        MarshallToContext(HttpContext.Current, ppi.PassportPuid, c_internetip);

        // Pull out
        aa = AAInfoMiddleTier.Current;
        aa.UseXBanc = false;
        
        AreEqual(aa, u);
    }

    [TestCase, Ignore]
    public void TestInvalidUser()
    {
        AAInfo aa;
        NewHttpContext();
      
        // Insert into context
        MarshallToContext(HttpContext.Current, c_ppuid, c_internetip);
       
        // Pull out
        aa = AAInfoMiddleTier.Current;
       
        Assert.IsTrue(!aa.IsUserValid, " - !IsUserValid");
        Assert.AreEqual(aa.LiveXuid, 0, " - LiveXuid == 0");
        Assert.AreEqual(aa.CountryId, 0, " - CountryId == 0");
        Assert.IsTrue(!aa.HasPrivilege(252), " - Privilege 252 (valid)");
    }

    [TestCase]
    public void TestXBancFakeUser()
    {
        // Test a fake user
        AAInfo aa1 = AAInfoMiddleTier.NewLocalInstance(c_ppuid, c_xuid, c_internetip);
        aa1.UseXBanc = true;
        
        AAInfo aa2 = AAInfoMiddleTier.NewLocalInstance(c_ppuid, c_xuid, c_internetip);
        aa2.UseXBanc = true;

        AreEqual(aa1, aa2);
    }

    [TestCase, Ignore]
    public void TestXBancRealUser()
    {
        AAInfo aa1;
        NewHttpContext();
        XblUser u = NewUser();
        PassportInfo ppi = uacs.GetUserPassportInfo(u);
        XblUserSettings settings = uacs.GetUserSetting(u);
       
        // Insert into context
        MarshallToContext(HttpContext.Current, ppi.PassportPuid, c_internetip);

        // Pull out
        aa1 = AAInfoMiddleTier.Current;
        aa1.UseXBanc = true;
        AreEqual(aa1, u);

        // Create another object, see if it grabs from xbanc correctly
        AAInfo aa2 = AAInfoMiddleTier.NewLocalInstance(ppi.PassportPuid, u.Puid, c_internetip);
        aa2.UseXBanc = true;
        AreEqual(aa1, aa2);
    }

}

[TestGroup, DVT, Owner("dvt"), TestFrequency("Regression")]
public class AAInfoInternetTierTests : ModuleDVTTestBaseGroup
{
    [TestCase]
    public void MarshallContext()
    {
        NewHttpContext(); 
        AAInfo aa = AAInfoInternetTier.NewLocalInstance(0, null, null);
        
        Assert.IsTrue(!AAInfo.IsActiveAuthAvailable, " - !Available");
        MarshallToContext(HttpContext.Current, c_ppuid, c_internetip);
        
        Assert.IsTrue(AAInfo.TryMarshallFromContext(HttpContext.Current, ref aa));
        Assert.IsTrue(AAInfo.IsActiveAuthAvailable, " - Available");
        Assert.AreEqual(aa.PassportPuid, c_ppuid);
        Assert.AreEqual(aa.IpAddressInternet, c_internetip);

        Assert.IsTrue(AAInfo.IsInternetTier, " - internet tier");
        Assert.IsTrue(!AAInfo.IsMiddleTier, " - not middle tier");
    }

    [TestCase]
    public void MarshallContextWithXuid()
    {
        NewHttpContext(); 
        AAInfo aa = AAInfoInternetTier.NewLocalInstance(0, null, null);
        
        Assert.IsTrue(!AAInfo.IsActiveAuthAvailable, " - !Available");
        MarshallToContext(HttpContext.Current, c_ppuid, c_internetip, c_xuid);
        
        Assert.IsTrue(AAInfo.TryMarshallFromContext(HttpContext.Current, ref aa));
        Assert.IsTrue(AAInfo.IsActiveAuthAvailable, " - Available");
        Assert.AreEqual(aa.PassportPuid, c_ppuid);
        Assert.AreEqual(aa.IpAddressInternet, c_internetip);
        Assert.AreEqual(aa.LiveXuid, c_xuid);

        Assert.IsTrue(AAInfo.IsInternetTier, " - internet tier");
        Assert.IsTrue(!AAInfo.IsMiddleTier, " - not middle tier");
    }

    [TestCase]
    public void MarshallHeadersWebClient()
    {
        HttpContext.Current = null;
        WebClient client = new WebClient();
        AAInfo aa1 = AAInfoInternetTier.NewLocalInstance(c_ppuid, null, c_internetip);
        AAInfo aa2 = AAInfoInternetTier.NewLocalInstance(0, null, null);
        
        AAInfo.MarshallToHeaders(client.Headers, aa1);

        Assert.IsTrue(AAInfo.TryMarshallFromHeaders(client.Headers, ref aa2));
        Assert.AreEqual(aa1.PassportPuid, aa2.PassportPuid, " - PassportPuid");
        Assert.AreEqual(aa1.IpAddressInternet, aa2.IpAddressInternet, " - IpAddressInternet");
   
        // Can't really test headers, unfortunately
        //Assert.IsTrue(!AAInfo.IsInternetTier, " - not internet tier");
        //Assert.IsTrue(AAInfo.IsMiddleTier, " - middle tier");
    }

    [TestCase]
    public void MarshallHeadersWebClientWithXuid()
    {
        HttpContext.Current = null;
        WebClient client = new WebClient();
        AAInfo aa1 = AAInfoInternetTier.NewLocalInstance(c_ppuid, c_xuid, c_internetip);
        AAInfo aa2 = AAInfoInternetTier.NewLocalInstance(0, null, null);
        
        AAInfo.MarshallToHeaders(client.Headers, aa1);

        Assert.IsTrue(AAInfo.TryMarshallFromHeaders(client.Headers, ref aa2));
        Assert.AreEqual(aa1.PassportPuid, aa2.PassportPuid, " - PassportPuid");
        Assert.AreEqual(aa1.IpAddressInternet, aa2.IpAddressInternet, " - IpAddressInternet");
        Assert.AreEqual(aa1.LiveXuid, aa2.LiveXuid, " - Xuid");
    }

    [TestCase]
    public void TestCurrent()
    {
        AAInfo aa;
        NewHttpContext();
      
        // Not in cache, context, or headers
        Assert.IsTrue(AAInfoInternetTier.Current == null);
        Assert.IsTrue(HttpContext.Current.Items[typeof(AAInfoInternetTier).AssemblyQualifiedName] == null);
        
        MarshallToContext(HttpContext.Current, c_ppuid, c_internetip);
       
        // From local context (2/3)
        aa = AAInfoInternetTier.Current;
        Assert.IsTrue(aa != null);
        Assert.AreEqual(aa.PassportPuid, c_ppuid);
        Assert.AreEqual(aa.IpAddressInternet, c_internetip);

        // From cache (1/3)
        MarshallToContext(HttpContext.Current, c_ppuid + 1, c_internetip + "1");  // marshall bogus info
        aa = AAInfoInternetTier.Current;
        Assert.IsTrue(aa != null);
        // Should match old values, not new ones
        Assert.AreEqual(aa.PassportPuid, c_ppuid);
        Assert.AreEqual(aa.IpAddressInternet, c_internetip);
    }

    [TestCase]
    public void TestAllUserInfoFields()
    {
        AAInfo aa;
        NewHttpContext();
        XblUser u = NewUser();
        PassportInfo ppi = uacs.GetUserPassportInfo(u);
        XblUserSettings settings = uacs.GetUserSetting(u);
       
        // Insert into context
        MarshallToContext(HttpContext.Current, ppi.PassportPuid, c_internetip);

        // Pull out
        aa = AAInfoInternetTier.Current;
        
        AreEqual(aa, u);
    }


    [TestCase]
    public void TestInvalidUser()
    {
        AAInfo aa;
        NewHttpContext();
      
        // Insert into context
        MarshallToContext(HttpContext.Current, c_ppuid, c_internetip);
       
        // Pull out
        aa = AAInfoInternetTier.Current;
       
        Assert.IsTrue(!aa.IsUserValid, " - !IsUserValid");
        Assert.AreEqual(aa.LiveXuid, 0, " - LiveXuid == 0");
        Assert.AreEqual(aa.CountryId, 0, " - CountryId == 0");
        Assert.IsTrue(!aa.HasPrivilege(252), " - Privilege 252 (valid)");
    }

    [TestCase]
    public void TestXBancFakeUser()
    {
        // Test a fake user
        AAInfo aa1 = AAInfoInternetTier.NewLocalInstance(c_ppuid, c_xuid, c_internetip);
        aa1.UseXBanc = true;
        
        AAInfo aa2 = AAInfoInternetTier.NewLocalInstance(c_ppuid, c_xuid, c_internetip);
        aa2.UseXBanc = true;

        AreEqual(aa1, aa2);
    }

    [TestCase]
    public void TestXBancRealUser()
    {
        AAInfo aa1;
        NewHttpContext();
        XblUser u = NewUser();
        PassportInfo ppi = uacs.GetUserPassportInfo(u);
        XblUserSettings settings = uacs.GetUserSetting(u);
       
        // Insert into context
        MarshallToContext(HttpContext.Current, ppi.PassportPuid, c_internetip);

        // Pull out
        aa1 = AAInfoInternetTier.Current;
        aa1.UseXBanc = true;
        AreEqual(aa1, u);

        // Create another object, see if it grabs from xbanc correctly
        AAInfo aa2 = AAInfoInternetTier.NewLocalInstance(ppi.PassportPuid, u.Puid, c_internetip);
        aa2.UseXBanc = true;
        AreEqual(aa1, aa2);
    }


}



}

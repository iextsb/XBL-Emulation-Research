using System;
using System.Net;
using System.Collections.Generic;
using System.Net.Sockets;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Auth;

namespace PirateSGTest
{
    [TestGroup, AsyncThreadDelay(400), AsyncThreadCount(50), TestCasePriority(2)]
    public class UrlPolicyVariations: ActiveAuthTestBaseGroup
    {
        //Xrlscan  is preventing us from testing many of these (commented out).  It would really be nice to be able to test these.
        [TestCase, Description("Various url tests")]
        [CompoundCase("Valid", "", 200)]
        [CompoundCase("SpaceSlash", " /", 400)]
        //[CompoundCase("Colon", ":", 400)]
        //[CompoundCase("Semicolon", ";", 404)]
        [CompoundCase("Percent", "%", 400)]
        [CompoundCase("SlashPercent", "/%", 400)]
        [CompoundCase("Quote", "\"", 400)]
        [CompoundCase("SlashQuote", "/\"", 400)]
        //[CompoundCase("LB", "\n", 400)]
        //[CompoundCase("RB", "\r", 400)]
        [CompoundCase("RBLB", "\r", 400)]
        [CompoundCase("Nullchar", "\0", 400)]
        [CompoundCase("SimpleQuery", "?someparam=1", 200)]
        [CompoundCase("LongQuery", "?test&verylongstring&extremelongstring&pyfgcrlaoeuidhtnsqjkxb&absurdlylongstring&thisisgettinglong&sillylongstring&long&lennnn129", 200)]
        [CompoundCase("LongURL126", "/AAIFDReflector/test/verylongstring/extremelongstring/pyfgcxb/absurdlylongstring/thisisgettinglong/sillylongstring/long/len126", 200, false)]
        [CompoundCase("LongURL126Query", "/AAIFDReflector/test/verylongstring/extremelongstring/pyfgcxb/absurdlylongstring/thisisgettinglong/sillylongstring/long/len126?butitisaquery=1", 200, false)]
        [CompoundCase("LongURL127", "/AAIFDReflector/test/verylongstring/extremelongstring/pyfgcxb/absurdlylongstring/thisisgettinglong/sillylongstring/long/lenn127", 200, false)]
        [CompoundCase("LongURL127Query", "/AAIFDReflector/test/verylongstring/extremelongstring/pyfgcxb/absurdlylongstring/thisisgettinglong/sillylongstring/long/lenn127?butitisaquery=1", 200, false)]
        [CompoundCase("LongURL128", "/AAIFDReflector/test/verylongstring/extremelongstring/pyfgcxb/absurdlylongstring/thisisgettinglong/sillylongstring/long/lennn128", 200, false)]
        [CompoundCase("LongURL128Query", "/AAIFDReflector/test/verylongstring/extremelongstring/pyfgcxb/absurdlylongstring/thisisgettinglong/sillylongstring/long/lennn128?butitisaquery=1", 200, false)]

        public class SubPaths: ActiveAuthTestBase
        {
            protected override void EditInstances(ref System.Collections.Generic.List<CompoundCaseAttribute> instances)
            {
                //generate matrix of cases - xrlscan block most of this unfortunately, so it can't be tasted
                /*string []goodChars={"/","?","#"};
                Dictionary<string,string> charNames=new Dictionary<string,string>();
                charNames.Add("/","Slash");
                charNames.Add("?","Quest");
                charNames.Add("#","Pound");

                foreach (string a in goodChars)
                {
                    //decide on expected response as we build it
                    int ares=400; //most are bad
                    if (a=="/") ares=200; //trailing slashes are ignored
                    if (a=="?") ares=200; //ok for just this

                    instances.Add(new CompoundCaseAttribute(charNames[a], a, ares));

                    if (a=="?") ares=404; //adding more is now not found

                    foreach (string b in goodChars)
                    {
                        int bres=ares;
                        if (ares==200 && b=="#") bres=400; //pound badifies it

                        instances.Add(new CompoundCaseAttribute(charNames[a]+charNames[b], a+b, bres));

                        if (ares==200 && b=="?") bres=404; //adding more now is not found

                        foreach (string c in goodChars)
                        {   
                            int cres=bres;
                            if (bres==200 && c=="#") cres=400; //pound badifies it
            
                            instances.Add(new CompoundCaseAttribute(charNames[a]+charNames[b]+charNames[c], a+b+c, cres));
                        }
                    }
                }*/
            }

            protected override void Execute()
            {
                bool prefixDefault=true;
                if (MyValues.Length>2 && (bool)MyValues[2]==false) prefixDefault=false;

                string uri=(prefixDefault?TESTURI_AUTH["NONE"]:"")+(string)MyValues[0];
                HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
                HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,uri);
                http.SendRequest(req);

                HttpClient.Response res=http.GetResponse();
                ResponseVerification.CheckResponse(res, (uint)(int)MyValues[1]);
                if (res.GetHeaders("WWW-Authenticate").Length!=0) throw new Exception("Did not expect a WWW-Authenticate header to be returned.");

                Global.RO.Debug("Response was "+res.Status);
                ResultCode = TEST_RESULTS.PASSED;
            }
        }

        //
        [TestCase, Description("Configures 2 new paths, where 1 name is just the other ending in a /, then tries both.")]
        public void TwoSimilarPaths()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);

            //new add 2 new entries
            Global.RO.Info("Adding 2 new policies (one with no auth, one with mbi required)...");
            ActiveAuthHttpConfig.PolicyEntry entry=new ActiveAuthHttpConfig.PolicyEntry();
            entry.Path="/AAIFDReflector/test/random/"+ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomUpperAlphaNumericString(10);
            ActiveAuthHttpConfig.SetPolicyEntry(entry);
            string path0=entry.Path;
            
            entry.Path+="/";
            entry.AuthRequired=true;
            entry.AuthPolicy="MBI";
            ActiveAuthHttpConfig.SetPolicyEntry(entry);
            string path1=entry.Path;

            AAModuleSuite.AAModuleReload();

            //try both now
            HttpClient.Request req0=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,path0);
            HttpClient.Request req1=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,path1);
            
            Global.RO.Info("Trying "+path0+" (no auth)");
            http.SendRequest(req0);
            ResponseVerification.CheckResponse(http.GetResponse(), 200, true, true, req0);

            Global.RO.Info("Trying "+path1+" (auth)");
            http.SendRequest(req1);
            ResponseVerification.CheckResponse(http.GetResponse(), 401);
        }

        //
        [TestCase, Description("Configures regex path, then tries positive and negative cases.")]
        public void RegexPath()
        {
            HttpClient http = new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);

            string path0 = "/AAIFDReflector/test/random/" + ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomUpperAlphaNumericString(10);
            string path1 = "/AAIFDReflector/badpath/random/" + ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomUpperAlphaNumericString(10);

            //new regex entry
            Global.RO.Info("Adding regex policies ...");
            ActiveAuthHttpConfig.PolicyEntry entry = new ActiveAuthHttpConfig.PolicyEntry();
            entry.Path = "/AAIFDReflector/test/random/[^/]+$";
            entry.AuthRequired = false;
            entry.RegexOrder = 1;
            ActiveAuthHttpConfig.SetPolicyEntry(entry);
            // Add a second regex entry
            entry.Path = "/AAIFDReflector/test/random2/[^/]+$";
            ActiveAuthHttpConfig.SetPolicyEntry(entry);

            AAModuleSuite.AAModuleReload();

            //try the good path
            HttpClient.Request req0 = new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, path0);

            Global.RO.Info("Trying " + path0);
            http.SendRequest(req0);
            ResponseVerification.CheckResponse(http.GetResponse(), 200, true, true, req0);

            //try the bad path
            HttpClient.Request req1 = new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP, path1);

            Global.RO.Info("Trying " + path1);
            http.SendRequest(req1);
            ResponseVerification.CheckResponse(http.GetResponse(), 404);
        }

        //
        [TestCase, Description("configures a new path, tries it, then removes it and tries it again")]
        public void AddThenRemove()
        {
            //add a new policy and try it
            Global.RO.Info("Adding a new policy...");
            ActiveAuthHttpConfig.PolicyEntry entry=new ActiveAuthHttpConfig.PolicyEntry();
            entry.Path="/AAIFDReflector/test/random/"+ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomUpperAlphaNumericString(7);
            ActiveAuthHttpConfig.SetPolicyEntry(entry);
            AAModuleSuite.AAModuleReload();

            Global.RO.Info("Trying it...");
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);
            HttpClient.Request req=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,entry.Path);
            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 200, true, true, req);
            
            //remove the policy and try it again
            Global.RO.Info("Removing the policy...");
            ActiveAuthHttpConfig.RemovePolicyEntry(entry.Path);
            AAModuleSuite.AAModuleReload();

            Global.RO.Info("Trying it...");
            http.SendRequest(req);
            ResponseVerification.CheckResponse(http.GetResponse(), 404);            
        }

        //
        [TestCase, Description("Seperates 2 requests with a null character to try to hide the second one")]
        public void NullcharHiddenRequest()
        {
            HttpClient http=new HttpClient(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);

            //start with a second request for an auth resource since we need to know it's length
            HttpClient.Request req2=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["MBI"]);
            byte []req2Bytes=req2.ToBytes();

            //make some padding data to fill in the rest
            int padLen=req2Bytes.Length+1;
            byte []junkBody=new byte[padLen];
            for (int i=0; i<junkBody.Length; ++i)
                junkBody[i]=(byte)'r';

            //now construct the first request for a non-auth resource
            HttpClient.Request req1=new HttpClient.Request(AAModuleSuite.DefaultIFDReflectorIP,TESTURI_AUTH["NONE"]);
            
            //now piece them together...
            List<byte> reqBytes=new List<byte>(req1.ToBytes());
            reqBytes.RemoveRange(reqBytes.Count-2, 2); //cut off the closing second \r\n
            reqBytes.Add((byte)0); //add a null
            reqBytes.AddRange(req2Bytes); //add our auth request in here
            reqBytes.AddRange(junkBody); //now the junk decoy body

            //check response
            http.SendRequest(reqBytes.ToArray());
            ResponseVerification.CheckResponse(http.GetResponse(), 400);

            //do we also get another response...?
            if (http.GetResponse(false)!=null) throw new Exception("We should not have gotten a second response.");
        }
    }
}

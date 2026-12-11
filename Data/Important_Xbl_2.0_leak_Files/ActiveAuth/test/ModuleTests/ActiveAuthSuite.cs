using System;
using System.Collections.Generic;
using System.Net;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Database;

[assembly: RootNode(typeof(PirateSGTest.AAModuleSuite))]

/*
The AAReflector MUST be set up on the websg box and the first pool box before running these tests, or everything will fail terribly.
See http://xblwiki/default.aspx/XboxLive/ActiveAuthReflector.html for details.
We need to find an automated way to set up the iis portion sometime.
*/

namespace PirateSGTest
{
    [Owner("LukeL"), TestFrequency("Daily"), EnvRequirement("AAIFDReflector"), TestCasePriority(1)]
    public class AAModuleSuite: TestNode
    {
        //default ifd reflector name and port
        public static readonly string IFDReflectorInterface="aaifdreflector";
        public static string DefaultIFDReflectorIP=""; //set on init
        public static ushort DefaultIFDReflectorPort=0; //set on init

        public static readonly string IFDReflectorInterface_SSL="aaifdreflector_ssl";
        public static string DefaultIFDReflectorIP_SSL=""; //set on init
        public static ushort DefaultIFDReflectorPort_SSL=0; //set on init

        //
        public override void PreRun(RUN_TYPE runType)
        {
            //setup options
            HttpClient.Verbose=false; //default to off... Options.cs can turn on

            //setup passport
            AuthClientBase.InitializePassportIDCRL();

            //setup cached server ip and port
            IPEndPoint ep=Global.XEnv.GetVirtualInterface(IFDReflectorInterface);
            DefaultIFDReflectorIP=ep.Address.ToString();
            DefaultIFDReflectorPort=(ushort)ep.Port;
            Global.RO.Debug("Default "+IFDReflectorInterface+": "+DefaultIFDReflectorIP+":"+DefaultIFDReflectorPort);

            //SSL tests were broken by a change to the aagateway tests.  For now I'm just making non-SSL part of the install since it's far easier.  Temporarily disabling SSL stuff.
            /*ep=Global.XEnv.GetVirtualInterface(IFDReflectorInterface_SSL);
            DefaultIFDReflectorIP_SSL=ep.Address.ToString();
            DefaultIFDReflectorPort_SSL=(ushort)ep.Port;
            Global.RO.Debug("Default "+IFDReflectorInterface_SSL+": "+DefaultIFDReflectorIP_SSL+":"+DefaultIFDReflectorPort_SSL);*/

            //override the "general test client" to use reflector
            ActiveAuthHttpConfig.OverrideServer(AAModuleSuite.DefaultIFDReflectorIP, AAModuleSuite.DefaultIFDReflectorPort);

            //setup test policies
            try
            {
                //add TESTURI_AUTH set
                foreach (KeyValuePair<string,string> pair in ActiveAuthTestBaseGroup.TESTURI_AUTH)
                {
                    ActiveAuthHttpConfig.PolicyEntry entry=new ActiveAuthHttpConfig.PolicyEntry();
                    entry.Path=pair.Value;
                    entry.AuthRequired=(pair.Key.Contains("NONE")?false:true);
                    entry.AuthPolicy=(pair.Key.Contains("NONE")?null:pair.Key);
                    entry.SSLRequired=(pair.Value.ToUpper().Contains("SSL"));
                    entry.AntiDOS=false;
                    ActiveAuthHttpConfig.SetPolicyEntry(entry);
                }

                //add TESTURI_DOS policies
                ActiveAuthHttpConfig.SetPolicyEntry(new ActiveAuthHttpConfig.PolicyEntry(ActiveAuthTestBaseGroup.TESTURI_DOS["NODOS"],  false, null, false, false));
                ActiveAuthHttpConfig.SetPolicyEntry(new ActiveAuthHttpConfig.PolicyEntry(ActiveAuthTestBaseGroup.TESTURI_DOS["NOAUTH"], false, null, false, true));
                ActiveAuthHttpConfig.SetPolicyEntry(new ActiveAuthHttpConfig.PolicyEntry(ActiveAuthTestBaseGroup.TESTURI_DOS["AUTH"],   true, "MBI", false, true));
                ActiveAuthHttpConfig.SetPolicyEntry(new ActiveAuthHttpConfig.PolicyEntry(ActiveAuthTestBaseGroup.TESTURI_DOS["SSL"],    false, null, true,  true));

                //badness tests
                ActiveAuthHttpConfig.SetPolicyEntry(new ActiveAuthHttpConfig.PolicyEntry("/AAIFDReflector/test/bug104565/throw1",  false, null, false, false));
                ActiveAuthHttpConfig.SetPolicyEntry(new ActiveAuthHttpConfig.PolicyEntry("/AAIFDReflector/test/bug104565/throw2",  false, null, false, false));
                ActiveAuthHttpConfig.SetPolicyEntry(new ActiveAuthHttpConfig.PolicyEntry("/AAIFDReflector/test/bug104565/exit1",   false, null, false, false));
                ActiveAuthHttpConfig.SetPolicyEntry(new ActiveAuthHttpConfig.PolicyEntry("/AAIFDReflector/test/bug104565/exit2",   false, null, false, false));

                //misc
                ActiveAuthHttpConfig.SetPolicyEntry(new ActiveAuthHttpConfig.PolicyEntry(ActiveAuthTestBaseGroup.TESTURI_NONE,    false, null, false, false));
                ActiveAuthHttpConfig.SetPolicyEntry(new ActiveAuthHttpConfig.PolicyEntry(ActiveAuthTestBaseGroup.TESTURI_LONG126, false, null, false, false));
                ActiveAuthHttpConfig.SetPolicyEntry(new ActiveAuthHttpConfig.PolicyEntry(ActiveAuthTestBaseGroup.TESTURI_LONG127, false, null, false, false));
                ActiveAuthHttpConfig.SetPolicyEntry(new ActiveAuthHttpConfig.PolicyEntry(ActiveAuthTestBaseGroup.TESTURI_LONG128, false, null, false, false));

                // Requires Xuid and Throttling
                ActiveAuthHttpConfig.SetPolicyEntry(ActiveAuthTestBaseGroup.TEST_URI_REQUIRES_XUID, true, "LBI", false, false, true, false, 0, 0);
                ActiveAuthHttpConfig.SetPolicyEntry(ActiveAuthTestBaseGroup.TEST_URI_THROTTLE_HL_0, true, "LBI", false, false, false, true, 0, 2);
                ActiveAuthHttpConfig.SetPolicyEntry(ActiveAuthTestBaseGroup.TEST_URI_THROTTLE_TH_0, true, "LBI", false, false, false, true, 10, 0);

                foreach (ActiveAuthHttpConfig.PolicyEntry pe in ThrottleHistoryTracker.TEST_POLICIES.Values)
                {
                    ActiveAuthHttpConfig.SetPolicyEntry(pe);
                }

                //
                AAModuleReload();
            }
            catch (Exception e)
            {
                Global.RO.Fatal("Failed to set up policies in NPDB.  Most tests will probably not work.");
                Global.RO.Error("Exception: "+e.Message+"\n"+e.StackTrace);
            }

            if (runType==RUN_TYPE.STRESS)
            {
                SharedStressTests.SetupStress();
            }
        }

        public override void PostRun(RUN_TYPE runType)
        {
            if (runType == RUN_TYPE.STRESS)
            {
                SharedStressTests.EndStress();
            }

            DefaultIFDReflectorIP="";
            DefaultIFDReflectorPort=0;
        }

        /// <summary>
        /// Does an xmgmtc reload command on aamodule (to cause the policies to be reloaded)
        /// </summary>
        public static void AAModuleReload()
        {
            Global.RO.Info("Reloading aamodule ("+IFDReflectorInterface+").  This will fail(ok) if no appdomains are currently running...");

            string output;
            if (!ServerTestFramework.LiveService.ManagementConsole.ExecuteOnAllIISProcess(IFDReflectorInterface, IFDReflectorInterface, "aamodule reload", out output))
            {
                Global.RO.Warn("ExecuteOnIISProcess returned failed:\n"+output);
            }
            else
            {
                Global.RO.Debug(output);
            }
        }

        /// <summary>
        /// Does an xmgmtc config cache refresh on aamodule (to cause the settings to be updated)
        /// </summary>
        public static void AAModuleRefresh()
        {
            Global.RO.Info("Reloading aamodule ("+IFDReflectorInterface+").  This will fail(ok) if no appdomains are currently running...");

            string output;
            if (!ServerTestFramework.LiveService.ManagementConsole.ExecuteOnAllIISProcess(IFDReflectorInterface, IFDReflectorInterface, "aamodule configcacherefresh", out output))
            {
                Global.RO.Warn("ExecuteOnIISProcess returned failed:\n"+output);
            }
            else
            {
                Global.RO.Debug(output);
            }
        }
    };
}

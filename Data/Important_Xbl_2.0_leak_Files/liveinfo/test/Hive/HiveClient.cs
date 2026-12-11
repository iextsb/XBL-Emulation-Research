using System;
using System.Collections;
using System.Threading;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Xml;
using System.Net;

using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.LiveService.Billing;
using ServerTestFramework.LiveService.LiveInfo;
using ServerTestFramework.LiveService.Billing.WebBilling;
using ServerTestFramework.Database;

using xonline.common.config;

using xonline.server.liveinfo.client;

namespace Hive.Client
{
    [TestGroup]
    public class LiveHiveClient : TestNode
    {
        [TestCase, Description("Test client lib GetSettings by getting all xenon settings.")]
        [Owner("chrisban"), TestFrequency("Weekly"), TestCasePriority(1)]
        public class ClientGetSettings : TestNode
        {
            public override void Run()
            {
                // Get all the Xenon settings across all builds.
                LiveInfoConfig config = new LiveInfoConfig();
                config.Build = null;
                config.Qfe = null;
                config.BetaGroupId = Guid.Empty;
                config.Platform = LiveInfoConfig.PlatformType.xenon;

                LiveInfoClient.GetSettings(config);
            }
        }

        [TestCase, Description("Test Set / Remove Settinsg")]
        [Owner("chrisban"), TestFrequency("Weekly"), TestCasePriority(1)]
        public class ClientSetRemoveSettings : TestNode
        {
            public override void Run()
            {
                bool bPassing = false;

                LiveInfoConfig config = new LiveInfoConfig();
                config.Build = 12345;
                config.Qfe = 12345;
                config.BetaGroupId = Guid.NewGuid();
                config.Platform = LiveInfoConfig.PlatformType.xenon;

                LiveInfoSetting set = new LiveInfoSetting();
                set.Name = "ClientLibTestSetting-TEST";
                set.Value = "1";

                // Set a setting.
                LiveInfoClient.SetSetting(config, set);

                // Make sure it takes effect
                LiveInfoClient.RefreshFrontdoors();

                // Make sure we get it.
                List<LiveInfoSetting> lis = LiveInfoClient.GetSettings(config);

                if(lis.Count == 0)
                {
                    throw new UnexpectedTestResultException("GetSettings didn't return any settings for this config, but we just added one!");
                }

                Global.RO.Info("Found settings...");

                foreach(LiveInfoSetting setting in lis)
                {
                    if(setting.Name == set.Name)
                    {
                        bPassing = true;

                        if(setting.Value == set.Value)
                        {
                            Global.RO.Success("Found the setting we made!");
                        }
                        else
                        {
                            Global.RO.Error("Found the setting we made, but it didn't have the value we expected.  Value is {0}", setting.Value);
                        }
                    }
                }

                if(!bPassing)
                {
                    throw new UnexpectedTestResultException("Unable to find added settings.");
                }


                Global.RO.Success("We found the setting!  Now removing it.");
                LiveInfoClient.RemoveSetting(config, set);
                LiveInfoClient.RefreshFrontdoors();
            }
        }
    }
}

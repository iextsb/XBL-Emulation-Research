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

namespace Hive.Stress
{
    [TestGroup]
    public class LiveHiveStress : TestNode
    {
        /// <summary>
        /// Stress test for GetLiveConfig. This test validates that the server can meet
        /// meet expected TPS (Transactions Per Second) by continually running the test
        /// based on the criteria set in the GUI. 
        /// </summary>
        /// 
        /// <remarks>
        ///     <scenarios>
        ///     <b>Stress:</b> A request is made over and over and the results are validated
        ///     to ensure quality and efficiency of the GetLiveInfo API.
        ///     </scenarios>
        ///
        ///     <section name="Notes">
        ///     This test fills the database with over 1000 fake settings to make the
        ///     calls more realistic. Most of our testing is done with very few settings
        ///     in the database. This way we can tell how we will perform with less 
        ///     optimal database/setting configuration
        ///     </section>
        ///
        ///     <dependencies>
        ///     None.
        ///     </dependencies>
        /// </remarks>
        [StressTest(TargetTPS = 1800), Owner("BenRan")]
        public class GetLiveConfigXRL : Hive.Functional.HiveTestNode
        {
            public string expected = "";
            public ServerTestFramework.XeGenericBlock[] blocks = null;
            public uint configLen = 0;
            public override void PreRun(RUN_TYPE runType)
            {
                //
                // Fill the database with settings some valid, some dummy
                // Only if there are no settings now.
                //
                Npdb npdb = new Npdb();
                npdb.ConnectToServer();
                string sql = "SELECT * from t_live_registry_settings WHERE vc_client_config ='stress'";
                System.Data.SqlClient.SqlDataReader reader;

                npdb.ReadData(sql, out reader);
                if (!reader.HasRows)
                {
                    Utils.EmptyConfigDatabase("", "dummy");
                    Utils.EmptyConfigDatabase("", "dummy2");
                    Utils.EmptyConfigDatabase("", "stress");
                    Utils.FillConfigDatabase(500, "dummy", 50, 7777, 1, Utils.NO_GROUP);
                    Utils.FillConfigDatabase(500, "dummy2", 50, 7777, 1, Utils.NO_GROUP);
                    Utils.FillConfigDatabase(280, "stress", 100, 7777, 1, Utils.NO_GROUP);
                    Utils.ReloadLiveRegistry();
                }
                reader.Close();

                //
                // Make the first request to get the correct config string
                // Set the Build and QFE correctly
                //
                XRLGetLiveConfig xrl=CreateXRL("stress");
                xrl.SetClientVersion(2, 0, 7777, 1);
                ExecuteXrl(xrl);

                //
                // Convert the config block to the string to store for 
                // validation.
                //
                expected = xrl.Response.config;
                Global.RO.Success(expected);
                Global.RO.Info("Result Length: {0}", expected.Length);
            }

            public override void Run()
            {
                XRLGetLiveConfig xrl=CreateXRL("stress");
                xrl.SetClientVersion(2, 0, 7777, 1);
                ExecuteXrl(xrl);

                ValueCheck.Test("config value", expected, xrl.Response.config);
            }

            public override void PostRun(RUN_TYPE runType)
            {
                //
                // Clean up all the junk that was inserted into the database
                //
                Utils.EmptyConfigDatabase("", "dummy");
                Utils.EmptyConfigDatabase("", "dummy2");
                Utils.EmptyConfigDatabase("", "stress");
                Utils.ReloadLiveRegistry();
            }
        }
    }
}
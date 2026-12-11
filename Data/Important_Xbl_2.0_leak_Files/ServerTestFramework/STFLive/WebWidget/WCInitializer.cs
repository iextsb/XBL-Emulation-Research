using System;
using System.Collections;
using System.Data.SqlClient;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;
using ServerTestFramework;
using ServerTestFramework.WebWidget;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService;
using xonline.common.config;
using ServerTestFramework.LiveService.UserAccount;

namespace ServerTestFramework.WebWidget
{
    public class Initializer
    {
        private static Initializer init = new Initializer();

        public static void Initialize()
        {
            if (init != null)
            {
                if (init.LoadDB())
                {
                    // We need to hit the sites to load the assemblies before attempting reload
                    //init.HitWebCaches(); jacobr- deprecated health.ashx can do this now
//                  init.ReloadWebCaches();
                }
                init = null;
            }
        }

        private bool LoadDB()
        {
            // Establish a connection to the NPDB
            SqlConnection conn = new SqlConnection("Data Source="+Global.XEnv.GetServerListByInterface(Interface.npdb)[0]+";Integrated Security =true;Initial Catalog=webdb");          
            
            try
            {
                ConsoleX.Write("Connecting to NPDB...");
                conn.Open();
                ConsoleX.ClearLine();

                int count = (int)new SqlCommand("select count(*) from webdb..t_title_info where i_title_id = 0xc0fe1000", conn).ExecuteScalar();
                if (count > 0)
                {
                    ConsoleX.WriteLine("Data has already been loaded for WCTest.");
                    return false;
                }

                ConsoleX.WriteLine("Loading WCTest data into the database...");

                RunQueries(conn);
            }
            catch (SqlException e)
            {
                ConsoleX.WriteLine(CC.YELLOW, "Failed to load data for WCTest.\n" + e.Message);
            }
            finally
            {
                conn.Close();
            }

            return true;
        }

        private void Q(SqlConnection conn, string s)
        {
            new SqlCommand(s, conn).ExecuteNonQuery();
        }

        private void Q(SqlConnection conn, string s, params object[] args)
        {
            new SqlCommand(string.Format(s, args), conn).ExecuteNonQuery();
        }

        private void RunQueries(SqlConnection conn)
        {
            // Titles
            Q(conn, "insert into t_title_info (i_title_id, ti_esrb_rating, i_cluster_id, vc_default_locale) values (0xc0fe7000, 2, 1, N'en-US')");
            Q(conn, "insert into t_title_info (i_title_id, ti_esrb_rating, i_cluster_id, vc_default_locale) values (0xc0fe3000, 2, 1, N'en-US')");
            Q(conn, "insert into t_title_info (i_title_id, ti_esrb_rating, i_cluster_id, vc_default_locale) values (0xc0fe1000, 2, 1, N'en-US')");
            Q(conn, "insert into t_title_info (i_title_id, ti_esrb_rating, i_cluster_id, vc_default_locale) values (0xc0fe0000, 2, 1, N'en-US')");
            Q(conn, "insert into t_title_info (i_title_id, ti_esrb_rating, i_cluster_id, vc_default_locale) values (0xc0feA000, 2, 1, N'en-US')");  // No one has access to this title

            // Title Names
            foreach (string[] lang in GetLanguages())
                Q(conn, "insert into t_title_name_info (i_title_id, vc_locale_id, vc_display_name) values (0xc0fe1000, N'{0}', N'WCTestTitle1 in {1}')", lang[0], lang[1]);
            Q(conn, "insert into t_title_name_info (i_title_id, vc_locale_id, vc_display_name) values (0xc0fe7000, N'en-US', N'WCTestTitle2 permission 7')");
            Q(conn, "insert into t_title_name_info (i_title_id, vc_locale_id, vc_display_name) values (0xc0fe3000, N'en-US', N'WCTestTitle3 permission 3')");
            Q(conn, "insert into t_title_name_info (i_title_id, vc_locale_id, vc_display_name) values (0xc0fe0000, N'en-US', N'WCTestTitle4 permission 0')");
            Q(conn, "insert into t_title_name_info (i_title_id, vc_locale_id, vc_display_name) values (0xc0feA000, N'en-US', N'WCTestTitle5 no permissions')");

            // Partner Groups
            Q(conn, "insert into t_partner_groups (i_partner_group_id, vc_description) values (3, N'WCTest Group 1')");

            // Partners
            Q(conn, "insert into t_partners (i_partner_id, i_partner_group_id, vc_subject_name, i_cred_type, vc_description) values (44, 3, N'WCTest1', 1, N'WCTest client 1')");
            Q(conn, "insert into t_partners (i_partner_id, i_partner_group_id, vc_subject_name, i_cred_type, vc_description) values (45, 3, N'WCTest2', 1, N'WCTest client 2')");
            Q(conn, "insert into t_partners (i_partner_id, i_partner_group_id, vc_subject_name, i_cred_type, vc_description) values (46, 3, N'WCTest3', 1, N'WCTest client 3')");  // Only has permission to GetLBDetailsRaw
            Q(conn, "insert into t_partners (i_partner_id, i_partner_group_id, vc_subject_name, i_cred_type, vc_description) values (47, 3, N'WCTest4', 1, N'WCTest client 4')");  // Using different permissions for the same user on a different partner
            Q(conn, "insert into t_partners (i_partner_id, i_partner_group_id, vc_subject_name, i_cred_type, vc_description) values (48, 3, N'WCTest5', 1, N'WCTest client 5')");  // No IPs allowed

            string[] apis = GetAPIs();
            // Partner Allowed APIs
            foreach (string api in apis)
                Q(conn, "insert into t_partner_allowed_apis (i_partner_id, vc_api_name) values (44, N'{0}')", api);
            foreach (string api in apis)
                if (api != "Stats.EnumerateLBRaw")
                    Q(conn, "insert into t_partner_allowed_apis (i_partner_id, vc_api_name) values (45, N'{0}')", api);
            Q(conn, "insert into t_partner_allowed_apis (i_partner_id, vc_api_name) values (46, N'Stats.EnumerateLBRaw')");
            Q(conn, "insert into t_partner_allowed_apis (i_partner_id, vc_api_name) values (47, N'GeneralInfo.GetTitleList')");
            Q(conn, "insert into t_partner_allowed_apis (i_partner_id, vc_api_name) values (48, N'GeneralInfo.GetTitleList')");

            // Partner Allowed titles
            Q(conn, "insert into t_partner_allowed_titles (i_partner_id, i_title_id, i_title_privilege) values (44, 0xc0fe7000, 7)");
            Q(conn, "insert into t_partner_allowed_titles (i_partner_id, i_title_id, i_title_privilege) values (44, 0xc0fe3000, 3)");
            Q(conn, "insert into t_partner_allowed_titles (i_partner_id, i_title_id, i_title_privilege) values (44, 0xc0fe1000, 1)");
            Q(conn, "insert into t_partner_allowed_titles (i_partner_id, i_title_id, i_title_privilege) values (44, 0xc0fe0000, 0)");
            Q(conn, "insert into t_partner_allowed_titles (i_partner_id, i_title_id, i_title_privilege) values (45, 0xc0fe1000, 1)");
            Q(conn, "insert into t_partner_allowed_titles (i_partner_id, i_title_id, i_title_privilege) values (46, 0xc0fe1000, 1)");
            Q(conn, "insert into t_partner_allowed_titles (i_partner_id, i_title_id, i_title_privilege) values (47, 0xc0fe1000, 0)");
            Q(conn, "insert into t_partner_allowed_titles (i_partner_id, i_title_id, i_title_privilege) values (48, 0xc0fe1000, 0)");

            // Partner IPs
            Q(conn, "insert into t_partner_ips (i_partner_id, i_ip, i_mask) values (44, 0x{0}, 0x{1})", Hexer.IPHex("10.10.1.242"), Hexer.IPHex("0.0.0.0")); // from any 10.12.x.x
            Q(conn, "insert into t_partner_ips (i_partner_id, i_ip, i_mask) values (45, 0x{0}, 0x{1})", Hexer.IPHex("10.10.1.24"), Hexer.IPHex("255.255.255.255")); // only from 10.10.1.242
            Q(conn, "insert into t_partner_ips (i_partner_id, i_ip, i_mask) values (45, 0x{0}, 0x{1})", Hexer.IPHex("157.56.13.40"), Hexer.IPHex("255.255.255.255")); // only from 157.56.13.40
            Q(conn, "insert into t_partner_ips (i_partner_id, i_ip, i_mask) values (45, 0x{0}, 0x{1})", Hexer.IPHex("172.27.130.121"), Hexer.IPHex("255.255.255.255")); // only from 172.27.130.121
            Q(conn, "insert into t_partner_ips (i_partner_id, i_ip, i_mask) values (45, 0x{0}, 0x{1})", Hexer.IPHex("10.12.0.0"), Hexer.IPHex("255.255.0.0")); // from any 10.12.x.x
            Q(conn, "insert into t_partner_ips (i_partner_id, i_ip, i_mask) values (46, 0x{0}, 0x{1})", Hexer.IPHex("10.10.1.242"), Hexer.IPHex("0.0.0.0")); // from any 10.12.x.x
            Q(conn, "insert into t_partner_ips (i_partner_id, i_ip, i_mask) values (47, 0x{0}, 0x{1})", Hexer.IPHex("10.10.1.242"), Hexer.IPHex("0.0.0.0")); // from any 10.12.x.x

            // Leaderboards
            for (int j = 0; j < 10; j++)
                Q(conn, "insert into t_leaderboard_info (i_title_id, i_lb_id, ti_reset_type, i_entries_per_cache_line, i_expiration_seconds) values (0xC0FE1000, {0}, 0, 100, 900)", j);

            foreach (string[] lang in GetLanguages())
                Q(conn, "insert into t_leaderboard_name_info (i_title_id, i_lb_id, vc_locale_id, vc_display_name) values (0xC0FE1000, 0, '{0}', N'WCTest LB1 in {1}')", lang[0], lang[1]);

            for (int j = 1; j < 10; j++)
                Q(conn, "insert into t_leaderboard_name_info (i_title_id, i_lb_id, vc_locale_id, vc_display_name) values (0xC0FE1000, {0}, 'en-US', N'WCTest LB{0}')", j);

            // Leaderboard #0 attributes in other languages
            Q(conn, "insert into t_leaderboard_formatted_attribute_info (i_title_id, i_lb_id, vc_name, i_type, vc_formula) values (0xC0FE1000, 0, 'ID-WCT-0', 0, 'attr[0]')");
            foreach (string[] lang in GetLanguages())
                Q(conn, "insert into t_leaderboard_formatted_attribute_name_info (i_title_id, i_lb_id, vc_name, vc_locale_id, vc_display_name) values (0xC0FE1000, 0, 'ID-WCT-0', '{0}', N'ID-WCT-0 in {1}')", lang[0], lang[1]);

            // Leaderboard #1-9 attributes
            for (int j = 1; j < 10; j++)
            {
                for (int i = 0; i < 11; i++)
                {
                    Q(conn, "insert into t_leaderboard_formatted_attribute_info (i_title_id, i_lb_id, vc_name, i_type, vc_formula) values (0xC0FE1000, {0}, 'ID-WCT-{0}-{1}', {1}, 'attr[{1}]')", j, i);
                    Q(conn, "insert into t_leaderboard_formatted_attribute_name_info (i_title_id, i_lb_id, vc_name, vc_locale_id, vc_display_name) values (0xC0FE1000, {0}, 'ID-WCT-{0}-{1}', 'en-US', N'WCTest LB{0} type {2}')", j, i, AttrType(i));
                }
            }
        }

        private string[] GetAPIs()
        {
            ArrayList al = new ArrayList();

            al.Add("GeneralInfo.GetTitleList");
            al.Add("Presence.GetFriends");
            al.Add("Presence.GetRecentPlayers");
            al.Add("Stats.EnumerateLB");
            al.Add("Stats.EnumerateLBRaw");
            al.Add("Stats.GetLBDetailsForGamerTags");
            al.Add("Stats.GetLBForGamerTags");
            al.Add("Stats.GetLBList");
            al.Add("Stats.GetLBNearGamerTag");
            al.Add("UserAccount.GetUserAuthorization");
            al.Add("UserAccount.GetUserSettings");
            al.Add("UserAccount.LinkedGamerTags");
            al.Add("UserAccount.LinkUser");

            return (string[])al.ToArray(typeof(string));
        }

        private string[][] GetLanguages()
        {
            return new string[][] {
                                     new string[] {"en-US", "English"},
                                     new string[] {"zh-CH", "??"},
                                     new string[] {"jp-JP", "???"},
                                     new string[] {"sr-SR", "??????"},
                                     new string[] {"es-SP", "Español"}};
        }

        private string AttrType(int i)
        {
            return ((ServerTestFramework.Web.Stats.AttributeUnit)i).ToString();
        }
/* DEPRECATE--jacobr
        public void HitWebCaches()
        {
            ConsoleX.Write("Verifing WebCaches are started...");

            // HACK!!!  - Quick fix shotgun blast
            // Loop using list of IP's for Utility Widget becuase it includes all.
            // If any widgets get more than one server this breaks because the widget-util
            // in stf.xml lists VIPs
            foreach (string serverIP in Global.Env.UtilityWebCacheServer.TextFront)
            {
                LiveServer server = new LiveServer("webcache", serverIP);

                uint validSeconds;
                UacsCommon uacs = new UacsCommon();
                Owner owner = uacs.GenerateOwner();
                ulong puid = 0;  // we could generate a new account first but we don't need to for this to work

                try {new WCGeneralInfo(server).GetTitleList(out validSeconds);}
                catch {}

                try {new WCUserAccount(server).LinkUser(puid, true, owner);} catch {}

                try {new WCPresence(IPEndPoint.Parse(serverIP)).GetFriends(puid, owner.gamertag, out validSeconds);} catch {}

                try {new WCStats(server).GetLBList(0xC0FE1000, out validSeconds);} catch {}
            }

            ConsoleX.ClearLine();
        }
*/

/* Depricate: WCUtilWrapper moved to Stftests\WCUtilTest - a-jolyn 09/19/2005

        public void ReloadWebCaches()
        {
            ConsoleX.Write("Reloading WebCaches.");

            ArrayList threads = new ArrayList();
            // HACK!!!  - Quick fix shotgun blast
            // Loop using list of IP's for Utility Widget becuase it includes all.
            // If any widgets get more than one server this breaks because the widget-util
            // in stf.xml lists VIPs
            foreach (IPEndPoint address in Global.Env.UtilityWebCacheServer.EPFront)
            {
                foreach (string widget in new string[] {"wcusers", "wcgeneral", "wcsignature", "WCUtilWrapper"})
                {
                    threads.Add(Reloader.Run(address.Address, widget, "ReloadTitles", @"Title reload complete. We now have \d+ titles loaded"));
                    threads.Add(Reloader.Run(address.Address, widget, "ReloadPartners", @"Partner reload complete. We now have \d+ partners loaded"));
                }
            }

            int numCompleted = 0;
            while (numCompleted < threads.Count)
            {
                ConsoleX.ClearLine();
                ConsoleX.Write("Reloading WebCaches.  " + numCompleted + "/" + threads.Count + " completed.");
                numCompleted = 0;
                foreach (Thread t in threads)
                    if (t.ThreadState == ThreadState.Stopped)
                        numCompleted++;
                Thread.Sleep(500);
            }

            ConsoleX.ClearLine();
            ConsoleX.Write("Reloading WCUtilWrappers.");
            new ServerTestFramework.Web.UtilWrapper.WCUtilWrapper().ReloadTitlesAndPartners();

            ConsoleX.ClearLine();
            ConsoleX.WriteLine("WebCaches reloaded.");
        }
*/
        class Reloader
        {
            private IPAddress address;
            private string widget;
            private string command;
            private string expected;

            private Reloader(IPAddress address, string widget, string command, string expected)
            {
                this.address = address;
                this.widget = widget;
                this.command = command;
                this.expected = expected;
            }

            private void Reload()
            {
                try
                {
                    string response = ManagementConsole.Execute(address.ToString(), "e :" + widget + " " + command);
                    if (!new Regex(expected).Match(response).Success)
                        throw new UnexpectedTestResultException("WebCache xmgmt " + command + " failed.");
                }
                catch (ApplicationException)
                {
                }
            }

            public static Thread Run(IPAddress address, string widget, string command, string expected)
            {
                Reloader rel = new Reloader(address, widget, command, expected);
                Thread t = ThreadMaker.CreateThread(rel.Reload);
                t.Start();
                return t;
            }
        }
    }
}


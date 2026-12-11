using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService.UserAccount;
using xonline.common.config;

namespace ServerTestFramework.STFTools
{
    abstract public class ToolsTestBase : TestBase 
    {
        // Prop XBOX 1 Title: livetitle /deployxbox /xboxpath:"4D530064.xbox" /ltcpath:"4D530064_LTC.xml" /xscpath:"4D530064.xsc" /xmspath:"4D530064.xms"
        void PropXbox1Title(uint TitleID, string XBoxPath, string LTCPath, string XSCPath, string XMSPath)
        {
            LiveTitle liveTitle = new LiveTitle();
            liveTitle.XBOXPath = XBoxPath;
            liveTitle.LTCPath = LTCPath;
            liveTitle.XSCPath = XSCPath;
            liveTitle.XMSPath = XMSPath;
            liveTitle.DeployXbox1Title(TitleID);
        }

        /// <summary>
        /// Create a user.  Returns a UODB.Database.UserInfo, defined in UtilityClasses.cs
        /// </summary>
        /// <returns>A UserInfo, defined in UODB.cs</returns>
        public UserInfo CreateUser()
        {
            XeUser user = new XeUser(true);
            ulong puid = user.Create();
            UserInfo uInfo;
            UodbWS.GetUserInfo(puid, out uInfo);
            Global.RO.Info("Account created is " + puid);
            return uInfo;
        }

        #region Offer functions
        /// <summary>
        /// Removes an offer from the system, reversing LiveOffer
        /// </summary>
        /// <param name="OfferId">OfferId of the offer to be removed</param>
        public void OfferRemove(ulong OfferId)
        {
            ServerTestFramework.LiveService.Billing.ContentOfferLoader.CleanOffers(OfferId);
        }
        #endregion

        #region Content Functions
        /// <summary>
        /// Removes Content from a site.  Does not report failure content is missing.
        /// </summary>
        /// <param name="titleId"></param>
        /// <param name="contentId"></param>
        /// <param name="site"></param>
        public static void ContentRemove(uint titleId, string contentId, int site)
        {
            string contentFilePath = ContentGetPath(titleId, contentId, site);
            if (File.Exists(contentFilePath))
            {
                Console.WriteLine("Found old content download package, deleting {0}", contentFilePath);
                File.Delete(contentFilePath);
            }
        }

        /// <summary>
        /// Checks to see if a content package is uploaded to a site
        /// </summary>
        /// <param name="titleId"></param>
        /// <param name="contentId"></param>
        /// <param name="site"></param>
        /// <returns>True if package is present</returns>
        public static bool ContentVerify(uint titleId, string contentId, int site)
        {
            string contentFilePath = ContentGetPath(titleId, contentId, site);
            if (!File.Exists(contentFilePath))
            {
                Console.WriteLine("Content package failed to copy to location:");
                Console.WriteLine(contentFilePath);
                return false;
            }
            return true;
        }

        /// <summary>
        /// Returns the expected path to the package stored in the content download directory
        /// </summary>
        /// <param name="titleId"></param>
        /// <param name="contentId"></param>
        /// <param name="site"></param>
        /// <returns></returns>
        private static string ContentGetPath(uint titleId, string contentId, int site)
        {
            IVirtualInterfaceInfo info;
            info = Config.GetVirtualInterface(VirtualInterface.download, site);

            string contentDownloadLocation = ContentGetDownloadShare(site);
            string contentFilePath = Path.Combine(contentDownloadLocation, titleId.ToString("x"));
            contentFilePath = Path.Combine(contentFilePath, contentId + ".xcp");
            return contentFilePath;
        }

        /// <summary>
        /// Returns a UNC path to the share where content downloads are stored.  These are
        /// referred to by site.
        /// </summary>
        /// <remarks>
        /// This code is directly lifted from the LiveContent tool's DownloadServerList.cs
        /// </remarks>
        /// <param name="siteNum">The ID of the content download site.</param>
        private static string ContentGetDownloadShare(int siteNum)
        {
            string[] serverList = null;
            serverList = Config.GetServerListByInterface(Interface.download_share);

            //Names not yet cached
            for (int c = 0; c < serverList.Length; c++)
            {
                IInterfaceInfo info;
                string shareName;
                int siteId;

                info = Config.GetInterface(serverList[c], Interface.download_share);
                Config.GetServerInfo(serverList[c], out siteId);

                if (siteNum == siteId)
                {
                    shareName = String.Format("\\\\{0}{1}\\",
                        info.IPAddressString,
                        info.Sharename);

                    if ((null == shareName) || (0 == shareName.Length))
                    {
                        throw new Exception("Invalid share name found when searching for content download server!");
                    }

                    if ('\\' != shareName[shareName.Length - 1])
                        shareName += "\\";
                    return shareName;
                }
            }
            //no matches!
            throw new Exception("No share name found when searching for content download server!");
        }
        #endregion

        #region Stats Functions
        /// <summary>
        /// Removes all leaderboards for the Title
        /// </summary>
        /// <param name="TitleID">unique TitleID in hex 0xXXXXXXXX</param>
        /// <returns>output of the LiveStats tool</returns>
        public static string StatsRemove(uint TitleID)
        {
            LiveStats liveStats = new LiveStats();
            liveStats.DeleteLeaderboards(TitleID);
            return liveStats.Output;
        }

        /// <summary>
        /// Deploys Xbox1 Leaderboards
        /// </summary>
        /// <param name="TitleID">unique TitleID in hex 0xXXXXXXXX</param>
        /// <param name="force">determines whether to use /force</param>
        /// <returns>output of the LiveStats tool</returns>
        public static string StatsDeployXbox1Stats(uint TitleID, bool force)
        {
            LiveStats liveStats = new LiveStats();
            liveStats.DeployXbox1Leaderboard(TitleID, force);
            return liveStats.Output;
        }

        /// <summary>
        /// Deploys Xbox 360 Leaderboards
        /// </summary>
        /// <param name="TitleID">unique TitleID in hex 0xXXXXXXXX</param>
        /// <param name="force">determines whether to use /force</param>
        /// <returns>output of the LiveStats tool</returns>
        public static string StatsDeployXbox360Stats(uint TitleID, bool force)
        {
            LiveStats liveStats = new LiveStats();
            liveStats.DeployXbox360Leaderboard(TitleID, force);
            return liveStats.Output;
        }

        /// <summary>
        /// Deploy Web Only Leaderboards
        /// </summary>
        /// <param name="TitleID">unique TitleID in hex 0xXXXXXXXX</param>
        /// <returns>output of the LiveStats tool</returns>
        public static string StatsDeployWebOnlyLeaderboard(uint TitleID)
        {
            LiveStats liveStats = new LiveStats();
            liveStats.DeployWebOnlyLeaderboard(TitleID);
            return liveStats.Output;
        }

        /// <summary>
        /// Move a single or ALL leaderboards from one server to another
        /// </summary>
        /// <param name="TitleID">unique TitleID in hex 0xXXXXXXXX</param>
        /// <param name="LeaderboardId">unique ID for a leaderboard</param>
        /// <param name="SourceServer">name of source server of the leaderboard</param>
        /// <param name="DestServer">name of the destination server</param>
        /// <returns>output of the LiveStats tool</returns>
        public static string StatsMoveLeaderboard(uint TitleID, int LeaderboardId, string SourceServer, string DestServer)
        {
            LiveStats liveStats = new LiveStats();
            liveStats.MoveLeaderboard(TitleID, LeaderboardId, SourceServer, DestServer);
            return liveStats.Output;
        }

        /// <summary>
        /// Returns the Leaderboard Configuration of a Title
        /// </summary>
        /// <param name="TitleID">unique TitleID in hex 0xXXXXXXXX</param>
        /// <returns>array of strings, each string is a leaderboard information</returns>
        public static string[] StatsReportConfiguration(uint TitleID)
        {
            LiveStats liveStats = new LiveStats();
            return liveStats.ReportConfiguration(TitleID);
        }

        /// <summary>
        /// Resets the Leaderboard data for a specific Leaderboard
        /// </summary>
        /// <param name="TitleID">unique TitleID in hex 0xXXXXXXXX</param>
        /// <param name="LeaderboardId">unique ID of the leaderboard</param>
        /// <returns>output of the LiveStats tool</returns>
        public static string StatsResetLeaderboard(uint TitleID, int LeaderboardId)
        {
            LiveStats liveStats = new LiveStats();
            liveStats.ResetLeaderboard(TitleID, LeaderboardId);
            return liveStats.Output;
        }

        /// <summary>
        /// Resets the leaderboard data for all leaderboards of a title
        /// </summary>
        /// <param name="TitleID">unique TitleID in hex 0xXXXXXXXX</param>
        /// <returns>output of the LiveStats tool</returns>
        public static string StatsResetAllLeaderboards(uint TitleID)
        {
            LiveStats liveStats = new LiveStats();
            liveStats.ResetAllLeaderboards(TitleID);
            return liveStats.Output;
        }

        /// <summary>
        /// Reloads the stats front door
        /// </summary>
        /// <returns>output of the LiveStats tool</returns>
        public static string StatsReloadFrontDoor()
        {
            LiveStats liveStats = new LiveStats();
            liveStats.ReloadFrontDoor();
            return liveStats.Output;
        }

        /// <summary>
        /// Reloads the stats web front door
        /// </summary>
        /// <returns>output of the LiveStats tool</returns>
        public static string StatsReloadWebStats()
        {
            LiveStats liveStats = new LiveStats();
            liveStats.ReloadWebStats();
            return liveStats.Output;
        }
        #endregion

        #region Match Functions
        /// <summary>
        /// Used for clearing out the XMatch Databases for a specific titleID
        /// Currently p_match_title_delete in npdb only works for xbox 1 titles, when that is 
        /// fixed to also do 360 titles, we can use that instead of duplicating that effort in
        /// ClearMatchConfiguration.  
        /// </summary>
        /// <param name="titleID">The TitleID to have it's Tables and SP's removed from XMatch DB</param>
        public static void MatchClearAllDB(uint titleID)
        {
            Database.XMatch matchDB = new ServerTestFramework.Database.XMatch();

            string[] servers = Config.GetServerListByInterface(Interface.xmatch);
            if (servers[0].Trim() != "")
            {
                foreach (string server in servers)
                {
                    matchDB.ConnectToServer(server);
                    matchDB.ClearMatchConfiguration(titleID);
                    matchDB.Close();
                }
            }
        }
        #endregion

        #region SystemCheck Functions
        /// <summary>
        /// Runs systemcheck against an inputfile and outputs the result (xml) file
        /// </summary>
        /// <param name="ConfigFile">inputfile with 1 healthcheck url per line</param>
        /// <param name="OutputFile">output file with the returns from the health urls</param>
        /// <param name="Threads">number of threads to run checks in parallel (must be positive)</param>
        /// <param name="Timeout">time before the systemcheck tool gives up</param>
        /// <returns>output of the sytemcheck tool</returns>
        public static string SystemCheckRunSystemCheck(string ConfigFile, string OutputFile, string Threads, string Timeout)
        {
            SystemCheck sysCheckTool = new SystemCheck();
            sysCheckTool.ConfigFilePath = ConfigFile;
            sysCheckTool.OutFilePath = OutputFile;
            sysCheckTool.CallUrl(Threads, Timeout);

            return sysCheckTool.Output;
        }

        /// <summary>
        /// Runs systemcheck against an inputfile and outputs the result (xml) file with default threads and timeout
        /// </summary>
        /// <param name="ConfigFile">inputfile with 1 healthcheck url per line</param>
        /// <param name="OutputFile">output file with the returns from the health urls</param>
        /// <returns>output of the sytemcheck tool</returns>
        public static string SystemCheckRunSystemCheck(string ConfigFile, string OutputFile)
        {
            SystemCheck sysCheckTool = new SystemCheck();
            sysCheckTool.ConfigFilePath = ConfigFile;
            sysCheckTool.OutFilePath = OutputFile;
            sysCheckTool.CallUrl();

            return sysCheckTool.Output;
        }

        /// <summary>
        /// Reloads all frontdoors
        /// </summary>
        /// <returns>output of the sytemcheck tool</returns>
        public static string SystemCheckReloadFrontDoors()
        {
            SystemCheck sysCheckTool = new ServerTestFramework.STFTools.SystemCheck();
            sysCheckTool.Reloadfd();

            return sysCheckTool.Output;
        }

        /// <summary>
        /// Reloads all frontdoors (times out if no response after Timeout)
        /// </summary>
        /// <param name="Timeout">time before the systemcheck tool gives up</param>
        /// <returns>output of the sytemcheck tool</returns>
        public static string SystemCheckReloadFrontDoors(string Timeout)
        {
            SystemCheck sysCheckTool = new ServerTestFramework.STFTools.SystemCheck();
            sysCheckTool.Reloadfd(Timeout);

            return sysCheckTool.Output;
        }
        #endregion

    }
}

using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Serialization;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Database;
using ServerTestFramework.Utilities;
using ServerTestFramework.STFTools.ConfigFiles;
using xonline.common.config;
using xonline.common.protocol;

namespace ServerTestFramework.STFTools
{
    /// <summary>
    /// Utility class for running the LiveTitle tool.
    /// </summary>
    public class LiveTitle
    {
        const string DefaultLiveTitlePath = "D:\\webroot\\xbltools";

        private string _ltcPath = "";
        private string _xlastPath = "";
        private string _xscPath = "";
        private string _xboxPath = "";
        private string _xmsPath = "";
        private string _marketplacePath = "";
        private string _lbServer = "";
        private string _matchServers = "";
        private ProcessWrapper _liveTitleProcess;
        private Report _report;

        public LiveTitle()
        {
            _liveTitleProcess = new ProcessWrapper("LiveTitle", Path.Combine(DefaultLiveTitlePath, "LiveTitle.exe"));
            _liveTitleProcess.SetEnvironmentVariable("XBL_CONFIG_SERVER", Global.CurrentEnvironment.NpdbIp);
            _liveTitleProcess.Verbose = true;
            _report = new Report("LiveTitle");

            try
            {
                string [] servers = Global.XEnv.GetServerListByInterface(Interface.lbsvr);
                if (servers.Length > 0)
                {
                    _lbServer = servers[0];
                }
                else
                {
                    _report.Warn("The leaderboard server list is empty!");
                }

                servers = Global.XEnv.GetServerListByInterface(Interface.xmatch);
                if (servers.Length > 0)
                {
                    _matchServers = servers[0];
                }
                else
                {
                    _report.Warn("The matchmaking server list is empty!");
                }
            }
            catch (Exception e)
            {
                _report.Error("Exception while populating server list: " + e.Message);
            }
        }

        public LiveTitle(string liveTitlePath) : this()
        {
            LiveTitlePath = liveTitlePath;
        }

        /// <summary>
        /// Gets or sets the fully-qualified name of the LiveTitle executable.
        /// </summary>
        public string LiveTitlePath
        {
            get { return _liveTitleProcess.ExecutablePath; }
            set
            {
                _liveTitleProcess.ExecutablePath = Path.GetFullPath(value);
                _liveTitleProcess.WorkingDirectory = Path.GetDirectoryName(_liveTitleProcess.ExecutablePath);
            }
        }

        /// <summary>
        /// Gets or sets the working directory for LiveTitle
        /// </summary>
        public string WorkingDirectory
        {
            get { return _liveTitleProcess.WorkingDirectory; }
            set
            {
                if (value != null)
                {
                    _liveTitleProcess.WorkingDirectory = Path.GetFullPath(value);
                }
                else
                {
                    _liveTitleProcess.WorkingDirectory = null;
                }
            }
        }

        /// <summary>
        /// Gets or sets the fully-qualified name of the LTC file used during title 
        /// deployment.
        /// </summary>
        public string LTCPath
        {
            get { return _ltcPath; }
            set
            {
                if (value != null)
                {
                    _ltcPath = Path.GetFullPath(value);
                }
                else
                {
                    _ltcPath = "";
                }
            }
        }

        /// <summary>
        /// Xbox 360 LTC file creation and title deployment.
        /// </summary>
        public string XlastPath
        {
            get { return _xlastPath; }
            set
            {
                if (value != null)
                {
                    _xlastPath = Path.GetFullPath(value);
                }
                else
                {
                    _xlastPath = "";
                }
            }
        }

        /// <summary>
        /// Gets or sets the fully-qualified name of the Marketplace file used to deploy a Marketplace-only title.
        /// </summary>
        public string MarketplacePath
        {
            get { return _marketplacePath; }
            set
            {
                if (value != null)
                {
                    _marketplacePath = Path.GetFullPath(value);
                }
                else
                {
                    _marketplacePath = "";
                }
            }
        }

        /// <summary>
        /// Gets or sets the fully-qualified name of the XSC file used during Xbox1 LTC 
        /// file creation and title deployment.
        /// </summary>
        public string XSCPath
        {
            get { return _xscPath; }
            set
            {
                if (value != null)
                {
                    _xscPath = Path.GetFullPath(value);
                }
                else
                {
                    _xscPath = "";
                }
            }
        }

        /// <summary>
        /// Gets or sets the fully-qualified name of the XBOX file used during Xbox1 LTC 
        /// file creation and title deployment.
        /// </summary>
        public string XBOXPath
        {
            get { return _xboxPath; }
            set
            {
                if (value != null)
                {
                    _xboxPath = Path.GetFullPath(value);
                }
                else
                {
                    _xboxPath = "";
                }
            }
        }

        /// <summary>
        /// Gets or sets the fully-qualified name of the XMS file used during Xbox1 title 
        /// deployment (optional).
        /// </summary>
        public string XMSPath
        {
            get { return _xmsPath; }
            set
            {
                if (value != null)
                {
                    _xmsPath = Path.GetFullPath(value);
                }
                else
                {
                    _xmsPath = "";
                }
            }
        }

        /// <summary>
        /// Gets or sets the leaderboard server used during LTC file creation.
        /// </summary>
        public string LeaderboardServer
        {
            get { return _lbServer; }
            set { _lbServer = value; }
        }

        /// <summary>
        /// Gets or sets the semi-colon delimited list of match servers used during LTC 
        /// file creation.
        /// </summary>
        public string MatchServers
        {
            get { return _matchServers; }
            set { _matchServers = value; }
        }

        /// <summary>
        /// Gets the output text from the most recent run of LiveTitle.
        /// </summary>
        public string Output
        {
            get { return _liveTitleProcess.Output; }
        }

        /// <summary>
        /// Exposes the Execution Timeout value for the underlying Process wrapper.
        /// </summary>
        public int ExecutionTimeout
        {
            get { return _liveTitleProcess.ExecutionTimeout; }
            set { _liveTitleProcess.ExecutionTimeout = value; }
        }

        /// <summary>
        /// Runs LiveTitle to create an LTC file for an Xbox 360 title.
        /// </summary>
        public void CreateXbox360LTCFile()
        {
            CreateXbox360LTCFile(0, 0);
        }

        /// <summary>
        /// Runs LiveTitle with a title id and a disc id to create an LTC file for an Xbox 360 title.
        /// </summary>
        /// <param name="titleId">Title ID to specify with the /titleid parameter. Optional.</param>
        /// <param name="discId">Disc ID to specify with the /discid parameter. Optional.</param>
        public void CreateXbox360LTCFile(uint titleId, uint discId)
        {
            int exitCode;
            StringBuilder arguments = new StringBuilder();
            
            arguments.AppendFormat("/livetitledefault /xlastpath:{0} /lbs:{1} /matchsvr:{2}",
                _xlastPath, _lbServer, _matchServers);
            if (titleId != 0)
            {
                arguments.AppendFormat(" /titleid:0x{0:x}", titleId);
            }

            if (discId != 0)
            {
                arguments.AppendFormat(" /discid:0x{0:x}", discId);
            }

            exitCode = _liveTitleProcess.Run(arguments.ToString());
            if (exitCode == 0)
            {
                _ltcPath = GetLTCPath(_liveTitleProcess.Output);
            }
            else
            {
                throw new LiveTitleException("LiveTitle failed to create the LTC file.", _liveTitleProcess.Output);
            }
        }

        /// <summary>
        /// DeployXbox360Title will run LiveTitle with the /deploy command-line argument.  
        /// If the
        /// LTCPath property does not point to an existing LTC file, then 
        /// CreateXbox360LTCFile
        /// will be called first to generate the LTC file before trying to deploy.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <param name="deployImages">
        /// Flag indicating whether the /images argument should appear on the command 
        /// line.
        /// It is highly recommended that this be set to True for initial deployments.
        /// </param>
        /// <param name="contentUpdate">
        /// Flag indicating whether the /contentupdate argument should be added to the 
        /// command line.
        /// </param>
        /// <param name="version">
        /// Initial version of the title.
        /// </param>
        public void DeployXbox360Title(uint titleId, bool deployImages, bool contentUpdate, uint version)
        {
            int exitCode;
            StringBuilder arguments = new StringBuilder();
            
            // Make sure the LTC file exists - if not, create one
            if (!File.Exists(_ltcPath))
            {
                CreateXbox360LTCFile(0, 0);
            }

            arguments.AppendFormat("/deploy /xlastpath:{0} /ltcpath:{1}", _xlastPath, _ltcPath);
            if (deployImages)
            {
                arguments.Append(" /images");
            }
            if (contentUpdate)
            {
                arguments.Append(" /contentupdate");
            }
            arguments.AppendFormat(" /version:0x{0:X8}", version);

            exitCode = _liveTitleProcess.Run(arguments.ToString());
            if (exitCode != 0)
            {
                throw new LiveTitleException("Xbox 360 Title deployment failed.", _liveTitleProcess.Output);
            }

            // Validate the data has made it into NPDB
            ValidateTitleData(titleId);
        }

        /// <summary>
        /// Deploys an Xbox 360 title without the optional /version parameter.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <param name="deployImages">Images parameter flag</param>
        /// <param name="contentUpdate">Content Update parameter flag</param>
        public void DeployXbox360Title(uint titleId, bool deployImages, bool contentUpdate)
        {
            int exitCode;
            StringBuilder arguments = new StringBuilder();

            // Make sure the LTC file exists - if not, create one
            if (!File.Exists(_ltcPath))
            {
                CreateXbox360LTCFile(0, 0);
            }

            arguments.AppendFormat("/deploy /xlastpath:{0} /ltcpath:{1}", _xlastPath, _ltcPath);
            if (deployImages)
            {
                arguments.Append(" /images");
            }
            if (contentUpdate)
            {
                arguments.Append(" /contentupdate");
            }

            exitCode = _liveTitleProcess.Run(arguments.ToString());
            if (exitCode != 0)
            {
                throw new LiveTitleException("Xbox 360 Title deployment failed.", _liveTitleProcess.Output);
            }

            // Validate the data has made it into NPDB
            ValidateTitleData(titleId);
        }

        /// <summary>
        /// Deploys an Xbox 360 title with images.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        public void DeployXbox360Title(uint titleId)
        {
            DeployXbox360Title(titleId, true, false);
        }

        /// <summary>
        /// Creates an LTC file for an Xbox1 title.
        /// </summary>
        public void CreateXbox1LTCFile()
        {
            int exitCode;
            StringBuilder arguments = new StringBuilder();

            arguments.AppendFormat("/xboxdefault /xboxpath:{0} /lbs:{1}", _xboxPath, _lbServer);
            if (_xscPath.Length > 0)
            {
                arguments.AppendFormat(" /xscpath:{0}", _xscPath);
            }

            if (_matchServers != null && _matchServers.Length > 0)
            {
                arguments.AppendFormat(" /matchsvr:{0}", _matchServers);
            }

            exitCode = _liveTitleProcess.Run(arguments.ToString());
            if (exitCode == 0)
            {
                _ltcPath = GetLTCPath(_liveTitleProcess.Output);
            }
            else
            {
                throw new LiveTitleException("LiveTitle failed to create the LTC file.", _liveTitleProcess.Output);
            }
        }

        /// <summary>
        /// Deploys an Xbox1 title, creating the default LTC file, if needed.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        public void DeployXbox1Title(uint titleId)
        {
            if (!File.Exists(_ltcPath))
            {
                CreateXbox1LTCFile();
            }

            StringBuilder arguments = new StringBuilder();
            arguments.AppendFormat("/deployxbox /xboxpath:{0} /ltcpath:{1}", _xboxPath, _ltcPath);
            if (_xscPath.Length > 0)
            {
                arguments.AppendFormat(" /xscpath:{0}", _xscPath);
            }
            if (_xmsPath.Length > 0)
            {
                arguments.AppendFormat(" /xmspath:{0}", _xmsPath);
            }

            if (_liveTitleProcess.Run(arguments.ToString()) != 0)
            {
                throw new LiveTitleException("Xbox1 title deployment failed.", _liveTitleProcess.Output);
            }

            // Verify the data made it into NPDB
            ValidateTitleData(titleId);
        }
        public void DeployXbox1Title(uint titleId, uint version)
        {
            if (!File.Exists(_ltcPath))
            {
                CreateXbox1LTCFile();
            }

            StringBuilder arguments = new StringBuilder();
            arguments.AppendFormat("/deployxbox /xboxpath:{0} /ltcpath:{1}", _xboxPath, _ltcPath);
            if (_xscPath.Length > 0)
            {
                arguments.AppendFormat(" /xscpath:{0}", _xscPath);
            }
            if (_xmsPath.Length > 0)
            {
                arguments.AppendFormat(" /xmspath:{0}", _xmsPath);
            }
            arguments.AppendFormat(" /version:0x{0:X8}", version);

            if (_liveTitleProcess.Run(arguments.ToString()) != 0)
            {
                throw new LiveTitleException("Xbox1 title deployment failed.", _liveTitleProcess.Output);
            }

            // Verify the data made it into NPDB
            ValidateTitleData(titleId);
        }

        /// <summary>
        /// Deploys an Xbox 360 Marketplace-only title.
        /// </summary>
        /// <param name="titleId">Title Id</param>
        /// <param name="images">
        /// Flag indicating whether the /images parameter should appear on the command line.
        /// </param>
        public void DeployMarketplaceOnlyTitle(uint titleId, bool images)
        {
            StringBuilder arguments = new StringBuilder();
            arguments.AppendFormat("/deploy /marketplacepath:{0}", _marketplacePath);
            if (images)
            {
                arguments.Append(" /images");
            }

            if (_liveTitleProcess.Run(arguments.ToString()) != 0)
            {
                throw new LiveTitleException("Marketplace-only title deployment failed.", _liveTitleProcess.Output);
            }
        }

        /// <summary>
        /// Locks the game configuration for an Xbox 360 title.
        /// </summary>
        public void LockTitle()
        {
            if (_liveTitleProcess.Run(String.Format("/lock /xlastpath:{0}", _xlastPath)) != 0)
            {
                throw new LiveTitleException("Locking " + _xlastPath + " failed.", _liveTitleProcess.Output);
            }
        }

        /// <summary>
        /// Reports the existing versions for the specified title id.
        /// </summary>
        /// <param name="titleId">The title id</param>
        /// <returns>An array of version strings in the form "base,update,beta"</returns>
        public string [] ReportTitleVersion(uint titleId)
        {
            string [] baseVersions = null;
            Regex r = new Regex(titleId.ToString() + "( )+[0-9]+( )+[0-9]+( )+[0-9]+");
            int i = 0;

            if (_liveTitleProcess.Run(String.Format("/reportver /titleid:0x{0:X}", titleId)) == 0)
            {
                MatchCollection matches = r.Matches(_liveTitleProcess.Output);
                baseVersions = new string[matches.Count];
                foreach (Match row in matches)
                {
                    string[] version = row.Value.Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    baseVersions[i++] = String.Format("{0}:{1},{2},{3}", version[0], version[1], version[2], version[3]);
                }
            }
            else
            {
                throw new LiveTitleException("Version reporting failed.", _liveTitleProcess.Output);
            }

            return baseVersions;
        }

        /// <summary>
        /// Adds a base version entry to UODB for the specified title.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <param name="baseVersion">New base version to add for this title</param>
        /// <param name="consoleType">The console type. May be Xbox1, Xenon, or PC</param>
        public void AddTitleBaseVersion(uint titleId, uint baseVersion, ConsoleTypeEnum consoleType)
        {
            if (_liveTitleProcess.Run(String.Format("/addbasever /titleid:0x{0:x} /version:0x{1:x} /platform:{2}",
                titleId, baseVersion, consoleType.ToString())) != 0)
            {
                throw new LiveTitleException("Adding a base version failed.", _liveTitleProcess.Output);
            }
        }

        /// <summary>
        /// Deletes a base version entry from UODB for the specified title.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <param name="baseVersion">Base version to remove</param>
        /// <param name="consoleType">The console type. May be Xbox1, Xenon, or PC</param>
        public void DeleteTitleBaseVersion(uint titleId, uint baseVersion, ConsoleTypeEnum consoleType)
        {
            if (_liveTitleProcess.Run(String.Format("/delbasever /titleid:0x{0:x} /version:0x{1:x} /platform:{2}",
                titleId, baseVersion, consoleType.ToString())) != 0)
            {
                throw new LiveTitleException("Deleting a base version failed.", _liveTitleProcess.Output);
            }
        }

        /// <summary>
        /// Adds a base version entry to UODB for the specified title.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <param name="baseVersion">New base version to add for this title</param>
        /// <param name="consoleType">The console type. May be Xbox1, Xenon, or PC</param>
        public static void AddBaseVersion(uint titleId, uint version, ConsoleTypeEnum consoleType)
        {
            ProcessWrapper liveTitle = new ProcessWrapper("LiveTitle", LiveTitle.DefaultLiveTitlePath);
            if (liveTitle.Run(String.Format("/delbasever /titleid:0x{0:x} /version:0x{1:x} /platform:{2}",
                titleId, version, consoleType.ToString())) != 0)
            {
                throw new LiveTitleException("Deleting a base version failed.", liveTitle.Output);
            }
        }

        /// <summary>
        /// Deletes a base version entry from UODB for the specified title.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <param name="baseVersion">Base version to remove</param>
        /// <param name="consoleType">The console type. May be Xbox1, Xenon, or PC</param>
        public static void DeleteBaseVersion(uint titleId, uint version, ConsoleTypeEnum consoleType)
        {
            ProcessWrapper liveTitle = new ProcessWrapper("LiveTitle", LiveTitle.DefaultLiveTitlePath);
            if (liveTitle.Run(String.Format("/delbasever /titleid:0x{0:x} /version:0x{1:x} /platform:{2}",
                titleId, version, consoleType.ToString())) != 0)
            {
                throw new LiveTitleException("Deleting a base version failed.", liveTitle.Output);
            }
        }

        /// <summary>
        /// Props a title.  If no path is specified it will be copied from titlevault.
        /// </summary>
        public static void PropTitle(uint titleID, uint version, AuthContext.ClientTypes clientType)
        {
            PropTitle(titleID, version, clientType, null);
        }
        public static void PropTitle(uint titleID, uint version, AuthContext.ClientTypes clientType, string filePath)
        {
            //fix path
            string titleStringNo0x = String.Format("{0:X8}", titleID);

            if (filePath == null || filePath.Length == 0)
            {
                // Retrieve the path to the current environment's Titlevault
                filePath = Config.GetSetting(Setting.titlevault_root);
                if (filePath == null || filePath.Length == 0)
                {
                    throw new LiveTitleException("Unable to get the path to the TitleVault in the " + Global.CurrentEnvironment.Environment + " environment.");
                }
                filePath = Path.Combine(filePath, titleStringNo0x);
            }

            // Check the existence of this title's directory in Titlevault
            if (!Directory.Exists(filePath))
            {
                throw new LiveTitleException("No files exist in the Titlevault for title id 0x" + titleStringNo0x);
            }

            // Copy the title files to a local temp directory (because you're not allowed to prop from Titlevault)
            string tempTitlePath = "LiveTitleTempFiles\\title\\" + titleStringNo0x + "\\";
            System.IO.Directory.CreateDirectory(tempTitlePath);
            int numCopied = 0;
            foreach (string fname in System.IO.Directory.GetFiles(filePath))
            {
                string baseFName = System.IO.Path.GetFileName(fname);
                string srcFile = filePath + "\\" + baseFName;
                string dstFile = tempTitlePath + baseFName;
                //Global.RO.Debug("copying file: "+srcFile+" TO "+dstFile);
                System.IO.File.Copy(srcFile, dstFile, true);
                ++numCopied;
            }
            if (numCopied == 0)
            {
                throw new LiveTitleException("Could not find files for title " + titleStringNo0x + " to prop from " + filePath);
            }
            else
            {
                Global.RO.Debug("Copied " + numCopied + " files for title " + titleStringNo0x + " to a local temp store.");
            }

            //deploy it
            LiveTitle lt = new LiveTitle();
            lt.LTCPath = tempTitlePath + titleStringNo0x + ".ltc";
            lt.XlastPath = tempTitlePath + titleStringNo0x + ".xlast";
            //lt.XSCPath=tempTitlePath+titleStringNo0x+".xsc";
            lt.XBOXPath = tempTitlePath + titleStringNo0x + ".xbox";
            lt.XMSPath = tempTitlePath + titleStringNo0x + ".xms";

            if (clientType == AuthContext.ClientTypes.Xenon)
            {
                lt.DeployXbox360Title(titleID, true, true, version);
            }
            else if (clientType == AuthContext.ClientTypes.Xbox)
            {
                lt.DeployXbox1Title(titleID, version);
            }
            else if (clientType == AuthContext.ClientTypes.Panorama)
            {
                lt.DeployXbox360Title(titleID, true, true, version);
            }
            else
            {
                throw new LiveTitleException("Unhandled platform type specified when trying to deploy title " + titleStringNo0x);
            }

            //
            Global.RO.Debug("Propped title 0x" + titleStringNo0x + " version " + version + ".");
        }

        /// <summary>
        /// Checks if a title is propped.
        /// </summary>
        public static bool CheckIfTitleIsPropped(uint titleID)
        {
            bool isPropped=false;
            try
            {
                string query="select count(*) from t_titles WHERE i_title_id="+(int)titleID;
                int rows=(int)UodbWS.ExecuteSQLSelectCount(query);
                if (rows!=0) isPropped=true;
            }
            catch (Exception e)
            {
                Global.RO.Error("UodbWS.ExecuteSQLSelectCount threw while trying to check title "+titleID+": "+e.Message+"\nWill assume this indicates that it is not propped.");
            }
            return isPropped;
        }
        public static bool CheckIfTitleIsPropped(uint titleID, uint version)
        {
            //see if the title is there at all
            bool isPropped=CheckIfTitleIsPropped(titleID);            

            //if it is, is this version propped?
            if (isPropped)
            {
                try
                {
                    string query="select count(*) from t_title_versions WHERE i_title_id="+(int)titleID+" and i_base_version="+(int)version;
                    int rows=(int)UodbWS.ExecuteSQLSelectCount(query);
                    if (rows==0) isPropped=false;
                }
                catch (Exception e)
                {
                    Global.RO.Error("UodbWS.ExecuteSQLSelectCount threw while trying to check version "+version+" of title "+titleID+": "+e.Message+"\nWill assume this indicates that it is not propped.");
                    isPropped=false;
                }
            }

            return isPropped;
        }

        /// <summary>
        /// Checks if a title is propped, and if not, props it.  If no path is specified it will be copied from stressnet titlevault.
        /// </summary>
        public static void CheckAndPropTitle(uint titleID, uint version, AuthContext.ClientTypes clientType, string filePath)
        {
            if (!CheckIfTitleIsPropped(titleID,version))
            {
                Global.RO.Debug("Title 0x{0:X8} version "+version+" is not propped.  Will try to prop it.", titleID);
                PropTitle(titleID,version,clientType,filePath);
            }
            else
            {
                Global.RO.Debug("Title 0x{0:X8} version "+version+" is already propped.", titleID);
            }
        }

        /// <summary>
        /// Performs basic validation that the title deployment succeeded.
        /// </summary>
        private void ValidateTitleData(uint titleId)
        {
            NpdbUtility npdb = new NpdbUtility();
            LiveTitleConfigRow ltcRow;
            GameConfigRow gcRow;

            npdb.ConnectToServer();
            try
            {
                npdb.GetGameConfig(titleId, out gcRow);
                ltcRow = npdb.GetLiveTitleConfig(titleId);

                if (gcRow == null || ltcRow == null)
                {
                    throw new LiveTitleException("Unable to get title data from NPDB.", _liveTitleProcess.Output);
                }
            }
            catch (DatabaseException dEx)
            {
                throw new LiveTitleException("Unable to verify title data.", _liveTitleProcess.Output, dEx);
            }
            finally
            {
                npdb.Close();
            }
        }

        private string GetLTCPath(string liveTitleOutput)
        {
            Regex reg = new Regex("[0-9a-fA-F]{8}_ltc.xml");
            Match match = reg.Match(liveTitleOutput);
            string ltcPath = "";

            if (match.Success)
            {
                // The LTC file is created in the current directory

                ltcPath = Path.Combine(_liveTitleProcess.WorkingDirectory, match.Value);
                if (!File.Exists(ltcPath))
                {
                    throw new LiveTitleException("Unable to find the LTC file at " + ltcPath);
                }
            }
            else
            {
                throw new LiveTitleException("Unable to find the LTC file name in the LiveTitle output.",
                    liveTitleOutput);
            }

            return ltcPath;
        }
    }

    public class LiveTitleException : ProcessException
    {
        public LiveTitleException() : base("LiveTitle") {}
        public LiveTitleException(string message) : base("LiveTitle", message) {}
        public LiveTitleException(string message, Exception innerException) : base("LiveTitle", message, innerException) {}
        public LiveTitleException(string message, string liveTitleOutput) : base("LiveTitle", message, liveTitleOutput) {}
        public LiveTitleException(string message, string liveTitleOutput, Exception innerException) :
            base("LiveTitle", liveTitleOutput, message, innerException) {}

        public override string Message
        {
            get { return string.Format("{0}\r\nLiveTitle Output:\r\n{1}\r\nEnd LiveTitle Output\r\n",
                      base.Message, base.ProcessOutput); }
        }

    }
}

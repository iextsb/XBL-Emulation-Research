using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.STFTools
{
    /// <summary>
    /// Utility class for running the LiveMatch tool.
    /// </summary>
    public class LiveMatch : ClientToolBase
    {
        private string _scriptFile = "";
        private bool _noReloadFrontDoors = false;
        private int _typeID = -1;
        private int _modeID = -1;
        private int _rrID = -1;

        public LiveMatch() : base(Path.Combine(DefaultBasePath, "LiveMatch.exe")) { }
        public LiveMatch(string liveMatchPath) : base(liveMatchPath) { }
        public LiveMatch(string liveMatchPath, bool isRemote) : base(liveMatchPath, isRemote) { }
        public LiveMatch(string liveMatchPath, bool isRemote, string remoteServer) : base(liveMatchPath, isRemote, remoteServer) { }

        /// <summary>
        /// Gets or sets the name of the SQL file generated when using the /script option.
        /// </summary>
        public string ScriptFile
        {
            get { return _scriptFile; }
            set { _scriptFile = (value == null ? "" : value); }
        }

        /// <summary>
        /// Gets or sets the typeid
        /// </summary>
        public int TypeID
        {
            get { return _typeID; }
            set { _typeID = value; }
        }

        /// <summary>
        /// Gets or sets the modeid
        /// </summary>
        public int ModeID
        {
            get { return _modeID; }
            set { _modeID = value; }
        }

        /// <summary>
        /// Gets or sets the rrid
        /// </summary>
        public int RRID
        {
            get { return _rrID; }
            set { _rrID = value; }
        }

        /// <summary>
        /// Turn on or off the /noreload option.  Defaults at false so that it does not use switch.
        /// </summary>
        public bool NoReloadFrontDoors
        {
            get { return _noReloadFrontDoors; }
            set { _noReloadFrontDoors = value; }
        }

        /// <summary>
        /// Deploys the matchmaking database(s) for the current title.
        /// </summary>
        /// <param name="dropTable">
        /// Flag indicating whether to drop the current match table.
        /// </param>
        /// <param name="scriptSQL">
        /// Flag indicating whether to write the SQL commands to a local file instead of to the databases.
        /// The name of the file can be specified using the ScriptFile property.
        /// </param>
        public void DeployMatchServer(uint titleId, bool dropTable, bool scriptSQL, bool removeMode , string newModeServer)
        {
            StringBuilder arguments = new StringBuilder(128);

            arguments.AppendFormat("/DeployMatch /titleid:0x{0:x}", titleId);

            if (dropTable)
            {
                arguments.Append(" /droptable");
            }

            if (scriptSQL)
            {
                arguments.AppendFormat(" /script:{0}", _scriptFile);
            }

            // If the _noReloadFrontDoors is true, then specify /noreload
            if (_noReloadFrontDoors)
            {
                arguments.Append(" /noreload");
            }

            if (removeMode)
            {
                arguments.Append(" /removemode");
            }

            if ((newModeServer != null) && (newModeServer != ""))
            {
                arguments.AppendFormat(" /newmodeserver:{0}", newModeServer);
            }

            RunThrowOnFailure<LiveMatchException>(arguments.ToString(), "Matchmaking configuration failed.");
        }


        /// <summary>
        /// Used for different migrations for an interface bucket
        /// </summary>
        /// <param name="titleID">TitleId used for migration</param>
        /// <param name="migrationState">
        /// 0 = StartMigrationForBucket
        /// 1 = MigrationStatusForBucket
        /// 2 = ExpediteMigrationForBucket
        /// 3 = EndMigrationForBucket
        /// </param>
        /// <param name="destServerName">Destination server, only required for StartMigrationForBucket</param>
        public void MatchMigrationBucket(uint titleID, int migrationState, string destServerName)
        {
            StringBuilder arguments = new StringBuilder(128);

            arguments.AppendFormat("/titleid:0x{0:x}", titleID);

            switch (migrationState)
            {
                case 0:
                    arguments.Append(" /StartMigrationForBucket");
                    break;
                case 1:
                    arguments.Append(" /MigrationStatusForBucket");
                    break;
                case 2:
                    arguments.Append(" /ExpediteMigrationForBucket");
                    break;
                case 3:
                    arguments.Append(" /EndMigrationForBucket");
                    break;
                default:
                    break;
            }

            if (_typeID != -1)
            {
                arguments.AppendFormat(" /type:{0}", _typeID);
            }

            if (_modeID != -1)
            {
                arguments.AppendFormat(" /mode:{0}", _modeID);
            }

            if (_rrID != -1)
            {
                arguments.AppendFormat(" /rrid:{0}", _rrID);
            }

            if ((destServerName != null) && (destServerName != ""))
            {
                arguments.AppendFormat(" /dest:{0}", destServerName);
            }

            RunThrowOnFailure<LiveMatchException>(arguments.ToString(), "Matchmaking configuration failed.");
        }

        /// <summary>
        /// Used for different title migrations
        /// </summary>
        /// <param name="titleID">TitleId used for migration</param>
        /// <param name="migrationState">
        /// 0 = StartMigrationForTitle
        /// 1 = MigrationStatusForTitle
        /// 2 = ExpediteMigrationForTitle
        /// 3 = EndMigrationForTitle
        /// </param>
        /// <param name="destServerName">Destination server, only required for StartMigrationForBucket</param>
        public void MatchMigrationTitle(uint titleID, int migrationState, string sourceServerName, string destServerName)
        {
            StringBuilder arguments = new StringBuilder(128);

            arguments.AppendFormat("/titleid:0x{0:x}", titleID);

            switch (migrationState)
            {
                case 0:
                    arguments.Append(" /StartMigrationForTitle");
                    break;
                case 1:
                    arguments.Append(" /MigrationStatusForTitle");
                    break;
                case 2:
                    arguments.Append(" /ExpediteMigrationForTitle");
                    break;
                case 3:
                    arguments.Append(" /EndMigrationForTitle");
                    break;
                default:
                    break;
            }

            if ((sourceServerName != null) && (sourceServerName != ""))
            {
                arguments.AppendFormat(" /source:{0}", sourceServerName);
            }

            if ((destServerName != null) && (destServerName != ""))
            {
                arguments.AppendFormat(" /dest:{0}", destServerName);
            }

            RunThrowOnFailure<LiveMatchException>(arguments.ToString(), "Matchmaking configuration failed.");
        }

        #region ServerMigrationCutForFall
        /*
        /// <summary>
        /// Used for different migrations for a server migration
        /// </summary>
        /// <param name="titleID">TitleId used for migration</param>
        /// <param name="migrationState">
        /// 0 = StartMigrationForServer
        /// 1 = MigrationStatusForServer
        /// 2 = ExpediteMigrationForServer
        /// 3 = EndMigrationForServer
        /// </param>
        /// <param name="destServerName">Destination server, only required for StartMigrationForServer</param>
        public void MatchMigrationServer(uint titleID, int migrationState, string sourceServerName, string destServerName)
        {
            StringBuilder arguments = new StringBuilder(128);

            arguments.AppendFormat("/titleid:0x{0:x}", titleID);

            switch (migrationState)
            {
                case 0:
                    arguments.Append(" /StartMigrationForServer");
                    break;
                case 1:
                    arguments.Append(" /MigrationStatusForServer");
                    break;
                case 2:
                    arguments.Append(" /ExpediteMigrationForServer");
                    break;
                case 3:
                    arguments.Append(" /EndMigrationForServer");
                    break;
                default:
                    break;
            }

            if ((sourceServerName != null) && (sourceServerName != ""))
            {
                arguments.AppendFormat(" /source:{0}", sourceServerName);
            }

            if ((destServerName != null) && (destServerName != ""))
            {
                arguments.AppendFormat(" /dest:{0}", destServerName);
            }

            if (_liveMatchProcess.Run(arguments.ToString()) != 0)
                throw new LiveMatchException("Matchmaking configuration failed.", _liveMatchProcess.Output);
        }
        */
        #endregion

        /// <summary>
        /// Used for adding a RR bucket to an existing type/mode
        /// </summary>
        /// <param name="titleID">TitleId used for migration</param>
        /// <param name="serverName">The server that is going to be added for round robin</param>
        public void MatchAddRRBucket(uint titleID, string serverName)
        {
            StringBuilder arguments = new StringBuilder(128);

            arguments.AppendFormat("/AddRRBucket /titleid:0x{0:x}", titleID);

            if (_typeID != -1)
            {
                arguments.AppendFormat(" /type:{0}", _typeID);
            }

            if (_modeID != -1)
            {
                arguments.AppendFormat(" /mode:{0}", _modeID);
            }

            if ((serverName != null) && (serverName != ""))
            {
                arguments.AppendFormat(" /server:{0}", serverName);
            }

            RunThrowOnFailure<LiveMatchException>(arguments.ToString(), "Matchmaking configuration failed.");
        }

        /// <summary>
        /// Used to begin draining the top round robined bucket.  Draining buckets no longer add
        /// sessions to them.
        /// </summary>
        /// <param name="titleID">TitleId used for migration</param>
        public void MatchDrainTopRRBucket(uint titleID)
        {
            StringBuilder arguments = new StringBuilder(128);

            arguments.AppendFormat("/drainTopRRBucket /titleid:0x{0:x}", titleID);

            if (_typeID != -1)
            {
                arguments.AppendFormat(" /type:{0}", _typeID);
            }

            if (_modeID != -1)
            {
                arguments.AppendFormat(" /mode:{0}", _modeID);
            }

            RunThrowOnFailure<LiveMatchException>(arguments.ToString(), "Matchmaking configuration failed.");
        }

        /// <summary>
        /// Used to begin draining the top round robined bucket.  Draining buckets no longer add
        /// sessions to them.
        /// </summary>
        /// <param name="titleID">TitleId used for migration</param>
        public void MatchRemoveTopRRBucket(uint titleID, bool force)
        {
            StringBuilder arguments = new StringBuilder(128);

            arguments.AppendFormat("/removeTopRRBucket /titleid:0x{0:x}", titleID);

            if (_typeID != -1)
            {
                arguments.AppendFormat(" /type:{0}", _typeID);
            }

            if (_modeID != -1)
            {
                arguments.AppendFormat(" /mode:{0}", _modeID);
            }

            if (force)
            {
                arguments.Append(" /force");
            }

            RunThrowOnFailure<LiveMatchException>(arguments.ToString(), "Matchmaking configuration failed.");
        }


        /// <summary>
        /// Adds a new matchmaking server.
        /// </summary>
        /// <param name="serverName">
        /// Name of the server to which matchmaking tables and queries will be added.
        /// </param>
        public void AddMatchServer(uint xboxtitleID, string serverName)
        {
            RunThrowOnFailure<LiveMatchException>(String.Format("/titleid:0x{0:x} /add:{1}", xboxtitleID, serverName), "Failed to add match server.");
        }

        /// <summary>
        /// Deletes an existing matchmaking server.
        /// </summary>
        /// <param name="serverName">
        /// Name of the server to remove from the match titles table.
        /// </param>
        public void DeleteMatchServer(uint xboxtitleID, string serverName)
        {
            RunThrowOnFailure<LiveMatchException>(String.Format("/titleid:0x{0:x} /delete:{1}", xboxtitleID, serverName), "Failed to delete match server.");
        }

        /// <summary>
        /// Allows direct passing of Arguments on command line to LiveMatch, primarily used for negative testing.
        /// </summary>
        /// <param name="arguments">String to pass to LiveMatch</param>
        public void RunLiveMatch(string arguments)
        {
            RunThrowOnFailure<LiveMatchException>(arguments, "LiveMatch failed");
        }

        /// <summary>
        /// Static method for running Live Match with the default settings of titleid and the droptable option.
        /// </summary>
        /// <param name="titleID">The TitleID to which you want to run LiveMatch for</param>
        public static void RunLiveMatchDefault(uint titleID)
        {
            LiveMatch liveMatch = new LiveMatch();
            liveMatch.RunThrowOnFailure<LiveMatchException>(String.Format("/titleid:0x{0:x} /droptable", titleID), "Live Match Default failed.");
        }

    }

    public class LiveMatchException : ProcessException
    {
        public LiveMatchException(string message, string output) : base("LiveMatch", message, output) {}
    }
}

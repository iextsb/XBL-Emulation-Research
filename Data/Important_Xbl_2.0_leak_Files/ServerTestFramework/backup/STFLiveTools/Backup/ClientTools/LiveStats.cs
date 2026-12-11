using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Collections;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.STFTools
{
    /// <summary>
    /// Utility class for running the LiveStats tool.
    /// </summary>
    public class LiveStats
    {
	    // Some commands allow the leaderboard id to be "ALL".
	    // Use this constant to specify that value.
	    public const int ALL_LEADERBOARDS = -1;
        const string DefaultLiveStatsPath = "D:\\webroot\\xbltools";

        private ProcessWrapper _liveStatsProcess;
        private Report _report;

		public LiveStats()
		{
            _liveStatsProcess = new ProcessWrapper("LiveStats", Path.Combine(DefaultLiveStatsPath, "LiveStats.exe"));
            _report = new Report("LiveStats");
        }

		public LiveStats(string liveStatsPath) : this()
		{
			_liveStatsProcess.ExecutablePath = Path.GetFullPath(liveStatsPath);
		}

		/// <summary>
		/// Gets or sets the fully-qualified name of the LiveStats executable.
		/// </summary>
		public string LiveStatsPath
		{
			get { return _liveStatsProcess.ExecutablePath; }
            set
            {
                _liveStatsProcess.ExecutablePath = Path.GetFullPath(value);
                _liveStatsProcess.WorkingDirectory = Path.GetDirectoryName(_liveStatsProcess.ExecutablePath);
            }
        }

        /// <summary>
        /// Gets or sets the working directory for LiveStats
        /// </summary>
        public string WorkingDirectory
        {
            get { return _liveStatsProcess.WorkingDirectory; }
            set
            {
                if (value != null)
                {
                    _liveStatsProcess.WorkingDirectory = Path.GetFullPath(value);
                }
                else
                {
                    _liveStatsProcess.WorkingDirectory = null;
                }
            }
        }

        /// <summary>
        /// Gets or sets the number of milliseconds to allow LiveStats to run before killing the process.
        /// </summary>
        public int Timeout
        {
            get { return _liveStatsProcess.ExecutionTimeout; }
            set { _liveStatsProcess.ExecutionTimeout = value; }
        }

        /// <summary>
        /// Gets the output text from the most recent run of LiveStats.
        /// </summary>
        public string Output
        {
            get { return _liveStatsProcess.Output; }
        }

		/// <summary>
		/// Deploys the leaderboards for an Xbox1 title.
		/// </summary>
		/// <param name="force">Flag indicating whether or not to include the /force argument.</param>
		public void DeployXbox1Leaderboard(uint titleId, bool force)
		{
			string arguments = String.Format("/deployxboxlb /titleid:0x{0:x8}", titleId);

			if (force)
				arguments += " /force";

			if (_liveStatsProcess.Run(arguments) != 0)
				throw new LiveStatsException("Deploying an Xbox1 leaderboard failed.", _liveStatsProcess.Output);
		}

		/// <summary>
		/// Deploys the leaderboards for an Xbox 360 title.
		/// </summary>
		/// <param name="force">Flag indicating whether or not to include the /force argument.</param>
		public void DeployXbox360Leaderboard(uint titleId, bool force)
		{
			string arguments = String.Format("/deploylb /titleid:0x{0:x8}", titleId);

			if (force)
				arguments += " /force";

			if (_liveStatsProcess.Run(arguments) != 0)
				throw new LiveStatsException("Deploying an Xbox 360 leaderboard failed.", _liveStatsProcess.Output);
		}

		/// <summary>
		/// Deletes the leaderboards from the Web DB and re-deploys them.
		/// </summary>
		public void DeployWebOnlyLeaderboard(uint titleId)
		{
			if (_liveStatsProcess.Run(String.Format("/deploywebdbonlylb /titleid:0x{0:x8}", titleId)) != 0)
				throw new LiveStatsException("Deploying to Web only failed.", _liveStatsProcess.Output);
		}

		/// <summary>
		/// Moves one or all leaderboards from one server to another.
		/// </summary>
		/// <param name="leaderboardId">
		/// ID of the leaderboard to move. Use the ALL_LEADERBOARDS constant to move all leaderboards.
		/// </param>
		/// <param name="sourceServer">
		/// The name of the server on which the leaderboard currently resides.
		/// </param>
		/// <param name="destServer">
		/// The name of the server to which the leaderboard will be moved.
		/// </param>
		public void MoveLeaderboard(uint titleId, int leaderboardId, string sourceServer, string destServer)
		{
			if (_liveStatsProcess.Run(String.Format("/movelb /titleid:0x{0:x8} /lbid:{1} /source:{2} /dest:{3}",
				titleId, (leaderboardId == ALL_LEADERBOARDS ? "ALL" : leaderboardId.ToString()),
				sourceServer, destServer)) != 0)
			{
				throw new LiveStatsException("Leaderboard move failed.", _liveStatsProcess.Output);
			}
		}

        /// <summary>
        /// Reports the leaderboard configuration for a title.
        /// </summary>
        /// <param name="leaderboardId">
        /// The ID of the leaderboard to report.
        /// </param>
        public string[] ReportConfiguration(uint titleId)
		{
            ArrayList lbArray = new ArrayList();
            string [] returnString;
            int stringEndLoc;

            if (_liveStatsProcess.Run(String.Format("/reportconfiguration /titleid:0x{0:x8}",
                titleId)) != 0)
            {
                throw new LiveStatsException("Report Configuration failed.", _liveStatsProcess.Output);
            }

            // Parse the output for the leaderboard information
            if (_liveStatsProcess.Output.IndexOf("No leaderboards are configured in NPDB for titleID") > 0)
                return null;
            string parseOutput = _liveStatsProcess.Output;
            if (parseOutput.IndexOf("ServerName") < 0)
            {
                // Couldn't find the list of leaderboards
                return null;
            }

            // Find the Start of the Leadboard List and End, We're includind the Column header bar for now. To remove just skip the first line.
            parseOutput = parseOutput.Substring(parseOutput.IndexOf("ServerName"));
            parseOutput = parseOutput.Substring(0, parseOutput.LastIndexOf("Succesfully Executed reportconfiguration") - 2); // -2 to remove the blank line at the end
            //_report.Debug("Leaderboard List:{0}{1}", Environment.NewLine, parseOutput);

            // Find the End of the first leaderboard line and start getting entries
            stringEndLoc = parseOutput.IndexOf(Environment.NewLine);
            while (stringEndLoc > 0) // Once the first char is new line we're at the end of the list or we're at the end
            {
                // Get the First line and add it to the array list
                lbArray.Add(parseOutput.Substring(0, stringEndLoc));
                //_report.Debug("Entry {0}: {1}", lbArray.Count, lbArray[lbArray.Count-1]);

                // Trim the First line out of the remaining string and get the next End of Line Char loc
                parseOutput = parseOutput.Substring(stringEndLoc + 2);
                stringEndLoc = parseOutput.IndexOf(Environment.NewLine);
            }

            returnString = (string []) lbArray.ToArray(typeof(string));
            return returnString;
		}

		/// <summary>
		/// Resets the data for a single leaderboard.
		/// </summary>
		/// <param name="leaderboardId">
		/// The ID of the leaderboard to reset.
		/// </param>
		public void ResetLeaderboard(uint titleId, int leaderboardId)
		{
			if (_liveStatsProcess.Run(String.Format("/resetlb /titleid:0x{0:x8} /lbid:{1}",
				titleId, (leaderboardId == ALL_LEADERBOARDS ? "ALL" : leaderboardId.ToString()))) != 0)
			{
				throw new LiveStatsException("Reset leaderboard failed.", _liveStatsProcess.Output);
			}
		}

		/// <summary>
		/// Resets the data for all leaderboards in the current title.
		/// </summary>
		public void ResetAllLeaderboards(uint titleId)
		{
			if (_liveStatsProcess.Run(String.Format("/resettitle /titleid:0x{0:x8}", titleId)) != 0)
				throw new LiveStatsException("Reset all leaderboards failed.", _liveStatsProcess.Output);
		}

		/// <summary>
		/// Deletes all stats data and leaderboard definitions for the current title.
		/// </summary>
		public void DeleteLeaderboards(uint titleId)
		{
			if (_liveStatsProcess.Run(String.Format("/deletetitle /titleid:0x{0:x8}", titleId)) != 0)
				throw new LiveStatsException("Delete leaderboards failed.", _liveStatsProcess.Output);
		}

		/// <summary>
		/// Reloads the Stats front door.
		/// </summary>
		public void ReloadFrontDoor()
		{
			if (_liveStatsProcess.Run("/reloadfrontdoor") != 0)
				throw new LiveStatsException("Reload front door failed.", _liveStatsProcess.Output);
		}

		/// <summary>
		/// Reloads the Web stats front door.
		/// </summary>
		public void ReloadWebStats()
		{
			if (_liveStatsProcess.Run("/reloadwebstats") != 0)
				throw new LiveStatsException("Reload web stats failed.", _liveStatsProcess.Output);
		}

        /// <summary>
        /// Sets up a clean clips CRON job for the specified Xbox360 title id
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <param name="hoursFromNow">The number of hours to wait before running the CRON job.</param>
        public void CleanClip(uint titleId, int hoursFromNow)
        {
            if (_liveStatsProcess.Run(string.Format("/cleanclip /titleid:0x{0:x8} /hoursfromnow:{1}",
                titleId, hoursFromNow)) != 0)
            {
                throw new LiveStatsException("CleanClip failed.", _liveStatsProcess.Output);
            }
        }

        /// <summary>
        /// Sets up a clean clips CRON job for the specified Xbox1 title id
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <param name="hoursFromNow">The number of hours to wait before running the CRON job.</param>
        public void CleanXboxClip(uint titleId, int hoursFromNow)
        {
            if (_liveStatsProcess.Run(string.Format("/cleanxboxclip /titleid:0x{0:x8} /hoursfromnow:{1}",
                titleId, hoursFromNow)) != 0)
            {
                throw new LiveStatsException("CleanXboxClip failed.", _liveStatsProcess.Output);
            }
        }

        public void SetToReadOnly(uint titleId, int leaderboardId, string server)
        {
            StringBuilder args = new StringBuilder();

            args.AppendFormat("/settoreadonly /titleid:0x{0:x8} /lbid:{1} /server:{2}", titleId,
                leaderboardId == LiveStats.ALL_LEADERBOARDS ? "ALL" : leaderboardId.ToString(), server);
            if (_liveStatsProcess.Run(args.ToString()) != 0)
            {
                throw new LiveStatsException("SetToReadOnly failed.", _liveStatsProcess.Output);
            }
        }

        public void SetToReadWrite(uint titleId, int leaderboardId, string server)
        {
            StringBuilder args = new StringBuilder();

            args.AppendFormat("/settoreadwrite /titleid:0x{0:x8} /lbid:{1} /server:{2}", titleId,
                leaderboardId == LiveStats.ALL_LEADERBOARDS ? "ALL" : leaderboardId.ToString(), server);
            if (_liveStatsProcess.Run(args.ToString()) != 0)
            {
                throw new LiveStatsException("SetToReadWrite failed.", _liveStatsProcess.Output);
            }
        }

        public void Unload(uint titleId, int leaderboardId, string server)
        {
            StringBuilder args = new StringBuilder();

            args.AppendFormat("/unload /titleid:0x{0:x8} /lbid:{1} /server:{2}", titleId,
                leaderboardId == LiveStats.ALL_LEADERBOARDS ? "ALL" : leaderboardId.ToString(), server);
            if (_liveStatsProcess.Run(args.ToString()) != 0)
            {
                throw new LiveStatsException("Unload failed.", _liveStatsProcess.Output);
            }
        }

        public void Load(uint titleId, int leaderboardId, string server)
        {
            StringBuilder args = new StringBuilder();

            args.AppendFormat("/load /titleid:0x{0:x8} /lbid:{1} /server:{2}", titleId,
                leaderboardId == LiveStats.ALL_LEADERBOARDS ? "ALL" : leaderboardId.ToString(), server);
            if (_liveStatsProcess.Run(args.ToString()) != 0)
            {
                throw new LiveStatsException("Load failed.", _liveStatsProcess.Output);
            }
        }
	}

	public class LiveStatsException : ProcessException
	{
		public LiveStatsException() : base("LiveStats") {}
		public LiveStatsException(string message) : base("LiveStats", message) {}
		public LiveStatsException(string message, Exception innerException) : base("LiveStats", message, innerException) {}
		public LiveStatsException(string message, string output) : base("LiveStats", message, output) {}
		public LiveStatsException(string message, string output, Exception innerException) :
			base("LiveStats", message, output, innerException) {}

        public override string Message
        {
            get { return string.Format("{0}\r\nLiveStats Output:\r\n{1}\r\nEnd LiveStats Output\r\n",
                      base.Message, base.ProcessOutput); }
        }
	}
}

/*
TODO: 
	- Add 585207D1 Peg PC subscription to Positive Tests
	- add BitFilter Neg case: Filter set to 0 should error as well as multiple set (Schema error)
	- add Mis-sized PNG case
*/
using System;
using System.IO;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;

namespace ServerTestFramework.STFTools
{
	/// <summary>
	/// Utility class for running the LiveOffer tool.
	/// </summary>
	public class LiveOffer
	{
		private ProcessWrapper _liveOfferProcess;
		private const string _defaultLiveOfferPath = "D:\\webroot\\xbltools";
		public enum dbType {all, uodb, productdb, noflag};
		public bool noTransaction;

		public LiveOffer()
		{
			_liveOfferProcess = new ProcessWrapper("LiveOffer", Path.Combine(_defaultLiveOfferPath, "LiveOffer.exe"));
		}

		public LiveOffer(string liveOfferPath) : this()
		{
			_liveOfferProcess.ExecutablePath = Path.GetFullPath(liveOfferPath);
		}

		public string Output
		{
			get { return _liveOfferProcess.Output; }
		}

		/// <summary>
		/// Returns the appropriate string for the given dbType.
		/// </summary>
		public string DbTypeToString(dbType db) 
		{
            // Attribute not currently supported by LiveOffer. May come-back someday.
            /*
			switch (db) 
			{
				case dbType.uodb:
					return "-targetdb:uodb";
				case dbType.productdb:
					return "-targetdb:productdb";
				case dbType.all:
					return "-targetdb:all";
				case dbType.noflag:
			}
			throw new LiveOfferException("Invalid type(" + db + ") given to LiveOffer.cs::DbTypeToString");
            */

            return "";
		}
		/// <summary>
		/// Reloads the front doors.  Offers are cached and will not be seen unless the 
		/// this occurs--however, LiveOffer will by default reload the front doors after
		/// every prop.
		/// </summary>
		public void ReloadFrontDoors() 
		{
			string arguments = "-action:reload";
			if (_liveOfferProcess.Run(arguments) != 0) /* || (grep some kind of error string in output) */
				throw new LiveOfferException("Reload of front doors failed.", _liveOfferProcess.Output);			
		}
		/// <summary>
		/// Checks if the given XML file follows the format given in the file LiveOffer.xsd
		/// </summary>
		/// <param name="filePath">File to be validated.</param>
		public void Validate360Offer(string filePath) 
		{
			string arguments = String.Format("-action:validate -file:{0}", filePath);
			if (_liveOfferProcess.Run(arguments) != 0) /* || (grep some kind of error string in output) */
				throw new LiveOfferException("Xbox 360 offer validation failed.", _liveOfferProcess.Output);
		}

		/// <summary>
		/// Checks if the given XML file follows the format given in the file Xbox1Offer.xsd
		/// </summary>
		/// <param name="filePath">File to be validated.</param>
		public void ValidateXboxOffer(string filePath)
		{
			string arguments = String.Format("-action:validatexbox -file:{0}", filePath);
			if (_liveOfferProcess.Run(arguments) != 0) /* || (grep some kind of error string in output) */
				throw new LiveOfferException("Xbox offer validation failed.", _liveOfferProcess.Output);
		}

        /// <summary>
        /// Checks if a offer is propped.
        /// </summary>
        public static bool CheckIfOfferIsPropped(ulong offerID)
        {
            bool isPropped = false;
            try
            {
                string query = "select count(*) from t_offers WHERE bi_offer_id=" + (long)offerID;
                int rows = (int)UodbWS.ExecuteSQLSelectCount(query);
                if (rows != 0) isPropped = true;
            }
            catch (Exception e)
            {
                Global.RO.Error("UodbWS.ExecuteSQLSelectCount threw while trying to check offer " + offerID.ToString("x") + ": " + e.Message + "\nWill assume this indicates that it is not propped.");
            }
            return isPropped;
        }

		/// <summary>
		/// Places an Xbox360 offer file on the Live service.  This populates a large number of tables 
		/// that begin with uodb..t_offer.
		/// </summary>
		/// <param name="filePath">Path to the offer file.</param>
		/// <param name="titleId">Titleid the offer is related to.</param>
		/// <param name="targetDBs">Flag determining which DBs should be updated</param>
		/// <param name="overwriteDMPSettings">If they exist, clobber existing DMP settings.</param>
		public void Prop360Offer(string filePath, uint titleId, dbType targetDBs, bool overwriteDMPSettings) 
		{
			string arguments = String.Format("-action:prop -file:{0} -titleid:{1:x} {2} {3} {4}", filePath, titleId,
				DbTypeToString(targetDBs), overwriteDMPSettings ? "-overwriteDMPSettings" : "", noTransaction ? "-noTransaction":"");
			int res = _liveOfferProcess.Run(arguments);
			if (res != 0) /* || (grep some kind of error string in output) */
				{
				throw new LiveOfferException(String.Format("Prop of Xbox 360 offer failed. ({0})",res), _liveOfferProcess.Output);
				}
		}

		/// <summary>
		/// Places an Xbox1 offer file on the Live service.  This populates a distinctly different set of tables
		/// than in the XBox360 case.
		/// </summary>
		/// <param name="filePath">Path to the offer file.</param>
		/// <param name="titleId">Titleid the offer is related to.</param>
		/// <param name="targetDBs">Flag determining which DBs should be updated</param>
		/// <param name="overwriteDMPSettings">If they exist, clobber existing DMP settings.</param>
		public void PropXboxOffer(string filePath, uint titleId, dbType targetDBs, bool overwriteDMPSettings) 
		{
			string arguments = String.Format("-action:propxbox -file:{0} -titleid:{1:x} {2} {3} {4}", filePath, titleId,
				DbTypeToString(targetDBs), overwriteDMPSettings ? "-overwriteDMPSettings" : "", noTransaction ? "-noTransaction":"");
			if (_liveOfferProcess.Run(arguments) != 0) /* || (grep some kind of error string in output) */
				throw new LiveOfferException("Prop of Xbox offer failed.", _liveOfferProcess.Output);
		}

		/// <summary>
		/// Removes an offer from the Live service.  Requires an offerid.  This is only available on the
		/// debug build of LiveOffer.
		/// </summary>
		/// <param name="offerid">The offerId to remove.</param>
		public void NukeOffer(ulong offerid) {
			string arguments = String.Format("-action:nukeOffer -offerid:{0:x}", offerid);
			if (_liveOfferProcess.Run(arguments) != 0) /* || (grep some kind of error string in output) */
				throw new LiveOfferException("Prop of Xbox offer failed.", _liveOfferProcess.Output);
		}

		/// <summary>
		/// Removes all offers from the Live service under a certain title.  Requires a titleid.  This
		/// is only available on the debug build of LiveOffer.
		/// </summary>
		/// <param name="titleid">The titleId whose offers will be removed.</param>
		public void NukeAllOffers(uint titleid) {
			string arguments = String.Format("-action:nukeAllOffers -titleid:{0:x}", titleid);
			if (_liveOfferProcess.Run(arguments) != 0) /* || (grep some kind of error string in output) */
				throw new LiveOfferException("Prop of Xbox offer failed.", _liveOfferProcess.Output);
		}
		//automation for "nukealloffersforalltitles" is deliberately not included"
	}

	public class LiveOfferException : ProcessException
	{
		public LiveOfferException() : base("LiveOffer") {}
		public LiveOfferException(string message) : base("LiveOffer", message) {}
		public LiveOfferException(string message, Exception innerException) : base("LiveOffer", message, innerException) {}
		public LiveOfferException(string message, string output) : base("LiveOffer", message, output) {}
		public LiveOfferException(string message, string output, Exception innerException) :
			base("LiveOffer", message, output, innerException) {}
	}
}

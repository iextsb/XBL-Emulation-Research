using System;
using System.IO;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.STFTools
{
	/// <summary>
	/// Utility class for running the LiveContent tool.
	/// </summary>
	public class LiveContent
	{
		
		private ProcessWrapper _liveContentProcess;
		const string _defaultLiveContentPath = "D:\\webroot\\xbltools";
	
		//Info about the files to be propped
		private string _packagePath = "";
		private uint _titleId = 0;
		private string _offerPath = "";
		private ulong _offerId = 0;
		private string _offerPath2 = "";
		private ulong _offerId2 = 0;

		//flag arguments
		private string _isDefaultOffer = "";
	        private string _useDefaultOffer = "";
		private const string _overwrite = "/overwrite";  //This should always be on.
		private string _sites = "/site:1";
		private string _startDateFlag = "";
		private string _endDateFlag = "";
		private string _shares = "";
		private string _xrls = "";
		
		public enum updateType {selective, global, noflag};
		private string _updateFlag = "";
			
		public enum dbType {all, uodb, productdb, noflag};
		private string _targetFlag = "";

        public enum platformType { xbox1, xenon, pc };

		public LiveContent()
		{
			_liveContentProcess = new ProcessWrapper("LiveContent", Path.Combine(_defaultLiveContentPath, "LiveContent.exe"));
		}

		/// <summary>
		/// Define a non-default location for the LiveContent exe.  This location includes the exe in the path.
		/// </summary>
		/// <param name="liveContentPath">
		/// Path to the executable, including the exe filename.
		/// </param>
		public LiveContent(string liveContentPath) : this()
		{
			_liveContentProcess.ExecutablePath = Path.GetFullPath(liveContentPath);
		}

		public int Timeout {
			get { return _liveContentProcess.ExecutionTimeout; }
			set { _liveContentProcess.ExecutionTimeout = value; }
		}

		/// <summary>
		/// Gets the output after the LiveContent process has been run.
		/// </summary>
		public string Output
		{
			get { return _liveContentProcess.Output; }
		}

		/// <summary>
		/// Gets or sets the /_isDefaultOffer flag for a future run of LiveContent.
		/// </summary>
		public bool IsDefaultOffer
		{
			get { return (_isDefaultOffer != "");  }
			set { _isDefaultOffer = value ? "/isdefaultOffer:yes" : ""; }
		}

        /// <summary>
        /// Gets or sets the /usedefaultoffer flag for a future run of LiveContent
        /// </summary>
        public bool UseDefaultOffer
        {
            get { return (_useDefaultOffer != ""); }
            set { _useDefaultOffer = value ? "/usedefaultoffer" : ""; }
        }

		/// <summary>
		/// Gets or sets the site flag for a future run of LiveContent.
		/// </summary>
		public string Sites
		{
			get { return _sites;  }
			set { _sites = value; }
		}

		/// <summary>
		/// Gets or sets the start date flag for a future run of LiveContent.
		/// </summary>
		public string StartDateFlag
		{
			get { return _startDateFlag;  }
			set { _startDateFlag = value; }
		}

		/// <summary>
		/// Gets or sets the end date flag for a future run of LiveContent.
		/// </summary>
		public string EndDateFlag
		{
			get { return _endDateFlag;  }
			set { _endDateFlag = value; }
		}

		/// <summary>
		/// Gets or sets the _shares flag for a future run of LiveContent.
		/// </summary>
		public string Shares
		{
			get { return _shares;  }
			set { _shares = value; }
		}

		/// <summary>
		/// Gets or sets the _sites flag for a future run of LiveContent.
		/// </summary>
		public string Xrls
		{
			get { return _xrls;  }
			set { _xrls = value; }
		}

		/// <summary>
		/// Sets the update flag for a future run of LiveContent.
		/// </summary>
		/// <param name="type">
		/// Possible choices for the /update: option.
		/// </param>
		public void setUpdateFlag(updateType type)
		{
			switch (type) 
			{
				case updateType.selective:
					_updateFlag = "/update:selective";
					break;
				case updateType.global:
					_updateFlag = "/update:full";
					break;
				case updateType.noflag:
					_updateFlag= "";
					break;
			}
		}

		/// <summary>
		/// Sets the package and associated titleID for a future run of LiveContent.
		/// </summary>
		/// <param name="path">
		/// File path which will be passed in the /package: argument.
		/// </param>
		/// <param name="_titleId">
		/// OfferId which will be passed in the /titleid: argument.
		/// </param>
		public void SetPackageFile(string path, uint _titleId) 
		{
			_packagePath = path;
			this._titleId=_titleId;
		}
		
		/// <summary>
		/// Sets the optional first offer and its associated offerID
		/// for a future run of LiveContent.
		/// </summary>
		/// <param name="path">
		/// File path which will be passed in the /offerfile: argument.
		/// </param>
		/// <param name="_offerId">
		/// OfferId which will be passed in the /offerid: argument.
		/// </param>
		public void SetOfferFile(string path, ulong _offerId) 
		{
			_offerPath = path;
			this._offerId = _offerId;
		}

		/// <summary>
		/// Sets the optional second offer and its associated offerID
		/// for a future run of LiveContent.
		/// </summary>
		/// <param name="path">
		/// File path which will be passed in the /offerfile2: argument.
		/// </param>
		/// <param name="_offerId">
		/// OfferId which will be passed in the /offerid2: argument.
		/// </param>
		public void SetOfferFile2(string path, ulong _offerId)
		{
			_offerPath2 = path;
			this._offerId2=_offerId;
		}

		/// <summary>
		/// Sets the _targetFlag string from the given dbType.
		/// </summary>
		/// <param name="selectedDB">
		/// Possible choices for the /targetDB: option.
		/// </param>
		public void setTargetFlag(dbType selectedDB) 
		{
			switch (selectedDB)
			{
				case dbType.uodb:
					_targetFlag = "/targetdb:uodb";
					break;
				case dbType.productdb:
					_targetFlag = "/targetdb:productdb";
					break;
				case dbType.all:
					_targetFlag = "/targetdb:all";
					break;
				case dbType.noflag:
					_targetFlag = "";
					break;
			}
		}
		/// <summary>
		/// Returns a combined string of all the flags used when propping 
		/// content(and not autoupdates).  If in the future flags are added, they should be 
		/// added to this string as well.
		/// </summary>
		private string CombineFlagsForContent() 
		{
			return _isDefaultOffer + " " +
		        _useDefaultOffer + " " +
				_overwrite + " " +
				_sites + " " +
				_startDateFlag + " " +
				_endDateFlag + " " +
				_updateFlag + " " +
				_targetFlag;
		}

		/// <summary>
		/// Expects SetPackageFile to be set.  Optionally expects SetOfferFile, SetOfferFile2, 
		/// IsDefaultOffer, etc. to be called to set other parameters.  WARNING:Content files
		/// require an offer file, and should not be run without them.
		/// </summary>
		public void Deploy360Package() 
		{
			string arguments = "/action:build ";
			if ((_packagePath== "") || (_titleId == 0)) 
			{
				//TODO: error out somehow.
			} 
			else { arguments += String.Format("/package:{0} /titleid:0x{1:x} ", _packagePath, _titleId); }

			if (_offerPath != "" && !UseDefaultOffer) 
			{
				arguments += String.Format("/offerfile:{0} /offerid:{1:x} ", _offerPath, _offerId);
			}

			if (_offerPath2 != "" && !UseDefaultOffer)
			{
				arguments += String.Format("/offerfile2:{0} /offerid2:{1:x} ", _offerPath2, _offerId2);
			}
			arguments += CombineFlagsForContent();

			if (_liveContentProcess.Run(arguments) != 0) /* || (grep some kind of error string in output) */
				throw new LiveContentException("Prop of Xbox360 Content or AutoUpdate failed.", _liveContentProcess.Output);			
		}

		/// <summary>
		/// Expects SetPackageFile to be set.  Optionally expects SetOfferFile and
		/// IsDefaultOffer to be called to set other parameters.
		/// </summary>
		public void DeployXbox1Content() 
		{
			string arguments = "/action:xbox1content ";

			if ((_packagePath== "") || (_titleId == 0)) 
			{
				//TODO: error out somehow.
			} 
			else { arguments += String.Format("/package:{0} /titleid:0x{1:x} ", _packagePath, _titleId); }

			if (_offerPath != "") 
			{
				arguments += String.Format("/offerfile:{0} /offerid:{1:x} ", _offerPath, _offerId);
			}
			arguments += CombineFlagsForContent();

			if (_liveContentProcess.Run(arguments) != 0) /* || (grep some kind of error string in output) */
				throw new LiveContentException("Prop of Xbox1 Content failed.", _liveContentProcess.Output);			
		}		

		/// <summary>
		/// Deploys an xbox1 AutoUpdate.  This expects SetPackageFile to be called beforehand.
		/// Arguments it does not use will be dropped.
		/// </summary>
		public void DeployXbox1AutoUpdate() 
		{
			string arguments = "/action:xbox1update ";
			if ((_packagePath== "") || (_titleId == 0)) 
			{
				//TODO: error out somehow.
			} 
			else { arguments += String.Format("/package:{0} /titleid:0x{1:x} " + _sites + " " + _updateFlag + " ", _packagePath, _titleId); }
			arguments += _overwrite + " ";
		
			if (_liveContentProcess.Run(arguments) != 0) /* || (grep some kind of error string in output) */
				throw new LiveContentException("Prop of Xbox1 AutoUpdate failed.", _liveContentProcess.Output);			
		}

		/// <summary>
		/// Converts a selective update into a global autoupdate.
		/// </summary>
		/// <param name="_titleId">
		/// The titleid to apply this change.
		/// </param>
		/// <param name="oldVersion">
		/// The version number that the selective update begins.
		/// </param>
		/// <param name="newVersion">
		/// The version number to which the selective update will update.
		/// </param>
        /// <param name="platform">
        /// The platform this update applies.
        /// </param>
        public void MakeAutoUpdateFull(uint titleId, uint oldVersion, uint newVersion, platformType platform) 
		{
			string arguments = "/action:makefull ";
			arguments += String.Format("/titleid:0x{0:x} /package:{1:x}{2:x} ", titleId, Hex8(oldVersion), Hex8(newVersion));
            switch (platform)
            {
                case platformType.xbox1:
                    arguments += "/platform:xbox1 ";
                    break;
                case platformType.xenon:
                    arguments += "/platform:xenon ";
                    break;
                case platformType.pc:
                    arguments += "/platform:pc ";
                    break;
            }
			arguments += _sites;
			if (_liveContentProcess.Run(arguments) != 0) /* || (grep some kind of error string in output) */
				throw new LiveContentException("Attempt to make selective update a global one failed.", _liveContentProcess.Output);
		}

        /// <summary>
        /// Makes a zero paded hex value.  ie 00000101
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        private string Hex8(uint value)
        {
            string newVal;
            newVal = String.Format("0000000{0:x}", value);
            return newVal.Substring(newVal.Length - 8);
        }

		/// <summary>
		/// Runs LiveContent with a string of command-line arguments and nothing else.
		/// </summary>
		/// <param name="arguments">
		/// String of command line arguments.
		/// </param>
		public void RunWithOnlyStringArguments(string arguments) 
		{
			if (_liveContentProcess.Run(arguments) != 0) /* || (grep some kind of error string in output) */
				throw new LiveContentException("Run with specific user arguments failed.", _liveContentProcess.Output);			
		}
	}
	
	public class LiveContentException : ProcessException
	{
		public LiveContentException() : base("LiveContent") {}
		public LiveContentException(string message) : base("LiveContent", message) {}
		public LiveContentException(string message, Exception innerException) : base("LiveContent", message, innerException) {}
		public LiveContentException(string message, string output) : base("LiveContent", message, output) {}
		public LiveContentException(string message, string output, Exception innerException) :
			base("LiveContent", message, output, innerException) {}
	}
}

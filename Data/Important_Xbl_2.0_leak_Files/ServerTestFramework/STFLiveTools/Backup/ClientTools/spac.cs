using System;
using System.IO;
using System.Text;

using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.STFTools
{
    public enum SPACReturnCode
    {
        Success = 0,
        BadUsage,
        NonFatalError,
        FatalError
    };

	/// <summary>
	/// Utility class that runs the SPA Compiler (SPAC) tool.
	/// </summary>
	/// <remarks>
	/// Unlike many of the other tools, SPAC supports multiple return codes. Therefore, all the
	/// methods that execute SPAC will not raise exceptions on failure, but rather simply return
	/// the exit code from the tool itself. It is the caller's responsibility to check this code
	/// and take the appropriate action.
	/// </remarks>
	public class SPAC
	{
        const string DefaultSpacPath = @"D:\webroot\xbltools";

        private ProcessWrapper _spacProcess;
        private string _xlastPath;
        private string _headerFile;
        private string _spaFile;
        private string _configOverrideFile;
        private bool _noLogo;
        private bool _verbose;
        private bool _noSpa;
        private bool _noHeader;
        private string _unCompileOutFile;

        /// <summary>
        /// Creates a SPAC object and initializes the process wrapper to the default SPAC path.
        /// </summary>
		public SPAC()
		{
            _spacProcess = new ProcessWrapper("SPAC", Path.Combine(DefaultSpacPath, "spac.exe"));

            // Set the values for the default command line
            _noLogo = true;
            _verbose = true;
            _noSpa = false;
            _noHeader = false;
		}

        /// <summary>
        /// Gets or sets the full path of the SPAC executable.
        /// </summary>
        public string SpacPath
        {
            get { return _spacProcess.ExecutablePath; }
            set
            {
                _spacProcess.ExecutablePath = Path.GetFullPath(value);
                _spacProcess.WorkingDirectory = Path.GetDirectoryName(value);
            }
        }

        /// <summary>
        /// Gets or sets the name of the working directory under which SPAC will be run.
        /// </summary>
        public string WorkingDirectory
        {
            get { return _spacProcess.WorkingDirectory; }
            set
            {
                if (value != null)
                {
                    _spacProcess.WorkingDirectory = Path.GetFullPath(value);
                }
                else
                {
                    _spacProcess.WorkingDirectory = null;
                }
            }
        }

        /// <summary>
        /// Gets or sets the name of the XLAST file to compile.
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
                    _xlastPath = null;
                }
            }
        }

        /// <summary>
        /// Gets or sets the optional name of the header file that SPAC outputs when compiling an XLAST file.
        /// </summary>
        public string HeaderFile
        {
            get { return _headerFile; }
            set
            {
                if (value != null)
                {
                    _headerFile = Path.GetFullPath(value);
                }
                else
                {
                    _headerFile = null;
                }
            }
        }

        /// <summary>
        /// Gets or sets the optional name of the SPA file that SPAC outputs when compiling an XLAST file.
        /// </summary>
        public string SpaFile
        {
            get { return _spaFile; }
            set
            {
                if (value != null)
                {
                    _spaFile = Path.GetFullPath(value);
                }
                else
                {
                    _spaFile = null;  
                }
            }
        }

        /// <summary>
        /// Gets or sets the optional name of a file containing configuration overrides.
        /// </summary>
        public string ConfigOverrideFile
        {
            get { return _configOverrideFile; }
            set
            {
                if (value != null)
                {
                    _configOverrideFile = Path.GetFullPath(value);
                }
                else
                {
                    _configOverrideFile = null;
                }
            }
        }

		
        /// <summary>
        /// Gets or sets the name of the decompiled output file 
        /// </summary>
        public string UncompileOutputFile
        {
            get { return _unCompileOutFile; }
            set
            {
                if (value != null)
                {
                    _unCompileOutFile = Path.GetFullPath(value);
                }
                else
                {
                    _unCompileOutFile = null;
                }
            }
        }


        /// <summary>
        /// Gets the output text of SPAC.
        /// </summary>
        public string Output
        {
            get { return _spacProcess.Output; }
        }

        /// <summary>
        /// Gets or sets the default value for the -nologo option.
        /// </summary>
        public bool NoLogo
        {
            get { return _noLogo; }
            set { _noLogo = value; }
        }

        /// <summary>
        /// Gets or sets the default value of the -verbose option.
        /// </summary>
        public bool Verbose
        {
            get { return _verbose; }
            set { _verbose = value; }
        }

        /// <summary>
        /// Gets or sets the default value of the -nospa option.
        /// </summary>
        public bool NoSpa
        {
            get { return _noSpa; }
            set { _noSpa = value; }
        }

        /// <summary>
        /// Gets or sets the default value of the -noh option.
        /// </summary>
        public bool NoHeader
        {
            get { return _noHeader; }
            set { _noHeader = value; }
        }

        /// <summary>
        /// Compiles an XLAST file using the default parameter values.
        /// </summary>
        /// <returns>
        /// One of the four possible SPAC return codes:
        ///     0       Success
        ///     1       Bad Usage
        ///     2       Non-Fatal Error
        ///     3       Fatal Error
        /// </returns>
        public SPACReturnCode Compile()
        {
            return Compile(_noLogo, _verbose, _noSpa, _noHeader);
        }

        /// <summary>
        /// Allows the default nospa and noh parameter values to be overridden when compiling an XLAST file.
        /// </summary>
        /// <param name="noSpa">Flag indicating whether or not a SPA file should be generated.</param>
        /// <param name="noHeader">Flag indicating whether or not a SPA.H file should be generated.</param>
        /// <returns>
        /// One of the four possible SPAC return codes:
        ///     0       Success
        ///     1       Bad Usage
        ///     2       Non-Fatal Error
        ///     3       Fatal Error
        /// </returns>
        public SPACReturnCode Compile(bool noSpa, bool noHeader)
        {
            return Compile(_noLogo, _verbose, noSpa, noHeader);
        }

        /// <summary>
        /// Allows all the default flag parameter values to be overridden when compiling an XLAST file.
        /// </summary>
        /// <param name="noLogo">Flag indicating whether the copyright message is printed when SPAC is run.</param>
        /// <param name="verbose">Flag specifying whether the compile output should be normal or verbose.</param>
        /// <param name="noSpa">Flag indicating whether or not a SPA file should be generated.</param>
        /// <param name="noHeader">Flag indicating whether or not a SPA.H file should be generated.</param>
        /// <returns>
        /// One of the four possible SPAC return codes:
        ///     0       Success
        ///     1       Bad Usage
        ///     2       Non-Fatal Error
        ///     3       Fatal Error
        /// </returns>
        public SPACReturnCode Compile(bool noLogo, bool verbose, bool noSpa, bool noHeader)
        {
            StringBuilder args = new StringBuilder();

            if (noLogo) args.Append("/nologo ");
            if (verbose) args.Append("/verbose ");
            if (noSpa) args.Append("/nospa ");
            if (noHeader) args.Append("/noh ");
            if (_spaFile != null && _spaFile.Length > 0) args.AppendFormat("/o {0} ", _spaFile);
            if (_headerFile != null && _headerFile.Length > 0) args.AppendFormat("/h {0} ", _headerFile);
            if (_configOverrideFile != null && _configOverrideFile.Length > 0) args.AppendFormat("/config {0} ", _configOverrideFile);

            args.Append(_xlastPath);

            return (SPACReturnCode)_spacProcess.Run(args.ToString());
        }

		
        /// <summary>
        /// UnCompiles a SPA file using the default parameter values.
        /// </summary>
        /// <returns>
        /// One of the four possible SPAC return codes:
        ///     0       Success
        ///     1       Bad Usage
        ///     2       Non-Fatal Error
        ///     3       Fatal Error
        /// </returns>
        public SPACReturnCode UnCompile()
        {
              StringBuilder args = new StringBuilder();

        	if (_spaFile != null && _spaFile.Length > 0) args.AppendFormat("/u {0} ", _spaFile);
		if (_unCompileOutFile != null && _unCompileOutFile.Length > 0) args.AppendFormat("/o {0}", _unCompileOutFile);
              return (SPACReturnCode)_spacProcess.Run(args.ToString());
        }


        /// <summary>
        /// Executes SPAC to output the XSD file it is using to validate XLAST files.
        /// </summary>
        /// <param name="xsdFile">Name of the XSD file to create.</param>
        /// <returns>
        /// One of the four possible SPAC return codes:
        ///     0       Success
        ///     1       Bad Usage
        ///     2       Non-Fatal Error
        ///     3       Fatal Error
        /// </returns>
        public SPACReturnCode OutputXSD(string xsdFile)
        {
            return (SPACReturnCode)_spacProcess.Run("/nologo /xsd " + xsdFile);
        }

        /// <summary>
        /// Reports the version information of a given SPA file.
        /// </summary>
        /// <param name="spaFile">Name of the SPA file for which version information is to be reported.</param>
        /// <returns>
        /// One of the four possible SPAC return codes:
        ///     0       Success
        ///     1       Bad Usage
        ///     2       Non-Fatal Error
        ///     3       Fatal Error
        /// 
        /// The version information will be found in the output text.
        /// </returns>
        public SPACReturnCode ReportSPAVersion(string spaFile)
        {
            return (SPACReturnCode)_spacProcess.Run("/nologo /u " + spaFile);
        }
	}
/*
    public class SPACException : ProcessException
    {
        public SPACException() : base("SPAC") {}
        public SPACException(string message) : base("SPAC", message) {}
        public SPACException(string message, Exception innerException) : base("SPAC", message, innerException) {}
        public SPACException(string message, string spacOutput) : base("SPAC", message, spacOutput) {}
        public SPACException(string message, string spacOutput, Exception innerException) :
            base("SPAC", spacOutput, message, innerException) {}

        public override string Message
        {
            get 
            {
                return string.Format("{0}\r\nSPAC Output:\r\n{1}\r\nEnd SPAC Output\r\n",
                      base.Message, base.ProcessOutput);
            }
        }

    }
*/
}

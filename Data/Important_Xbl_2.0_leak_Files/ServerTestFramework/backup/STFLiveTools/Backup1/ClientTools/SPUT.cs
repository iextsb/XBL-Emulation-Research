using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.STFTools
{
	/// <summary>
	/// Utility class for running SPUT.
	/// </summary>
	public class SPUT
	{
        const string DefaultSPUTPath = "D:\\webroot\\xbltools";

        private ProcessWrapper _SPUTProcess;
        private string _csvFile = "";

        public SPUT()
		{
            _SPUTProcess = new ProcessWrapper("SPUT", Path.Combine(DefaultSPUTPath, "SPUT.exe"));
        }

        public SPUT(string toolPath) : this()
        {
        _SPUTProcess.ExecutablePath = Path.GetFullPath(toolPath);
        }

        /// <summary>
        /// Gets or sets path to SPUT
        /// </summary>
        public string SPUTPath
        {
            get { return _SPUTProcess.ExecutablePath; }
            set { _SPUTProcess.ExecutablePath = value; }
        }

        /// <summary>
        /// Gets or sets the CSV File to use when running SPUT.  Can be NULL.
        /// </summary>
        public string CSVFile
        {
            get { return _csvFile; }
            set { _csvFile = value; }
        }

        /// <summary>
        /// Gets the output text from the most recent run of SPUT.
        /// </summary>
        public string Output
        {
            get { return _SPUTProcess.Output; }
        }

        /// <summary>
        /// Writes the titleID for the specified serialNum to the table
        /// </summary>
        /// <param name="serialNum">The serial number of the Xbox</param>
        /// <param name="titleID">The title ID or value to set.  Must have length of 1,4 or 8.</param>
        public void ChangeTitleID(string serialNum, string titleID)
        {
            string args = String.Format("/serialNum:{0} /titleid:{1}", serialNum, titleID);
            if (_SPUTProcess.Run(args) != 0)
            {
                throw new SPUTException("SPUT Failed.", _SPUTProcess.Output);
            }
        }

        /// <summary>
        /// Lookup the titleID associated with an xbox.
        /// </summary>
        /// <param name="serialNum">The serial number of the Xbox</param>
        /// <returns>Output returned from SPUT.</returns>
        public string DumpTitleID(string serialNum)
        {
            string titleID;
            string args = String.Format("/serialNum:{0} /dump", serialNum);
            if (_SPUTProcess.Run(args) != 0)
            {
                throw new SPUTException("SPUT Failed.", _SPUTProcess.Output);
            }
            titleID = _SPUTProcess.Output;
            titleID = titleID.Substring(titleID.IndexOf(":")+1).Trim();
            return titleID;
        }

        /// <summary>
        /// Runs SPUT specifying CSV File
        /// </summary>
        /// <param name="fileName">CSV file to be used</param>
        public void RunSPUTFile(string fileName)
        {
            RunSPUTFile(fileName, null);
        }

        /// <summary>
        /// Runs SPUT specifying File that is set in CSVFIle Property
        /// </summary>
        public void RunSPUTFile()
        {
            RunSPUTFile(_csvFile, null);
        }

        /// <summary>
        /// Runs SPUT specifying File and TitleID to use
        /// </summary>
        /// <param name="fileName">CSV File of Serial numbers</param>
        /// <param name="titleID">Title ID to use or override</param>
        public void RunSPUTFile(string fileName, string titleID)
        {
            string args;
            if (titleID == null)
            {
                args = String.Format("/file:{0}", fileName);
            }
            else
            {
                args = String.Format("/file:{0} /titleid:{1}", fileName, titleID);
            }

            if (_SPUTProcess.Run(args) != 0)
            {
                throw new SPUTException("SPUT Failed.", _SPUTProcess.Output);
            }
        }

        /// <summary>
        /// Allows running SPUT with custom argument string.
        /// Mainly used for negative testing.
        /// </summary>
        /// <param name="arguments">Argument string to be used when calling SPUT.</param>
        public void RunSPUT(string arguments)
        {
            if (_SPUTProcess.Run(arguments) != 0)
            {
                throw new SPUTException("SPUT Failed.", _SPUTProcess.Output);
            }
        }

	}

    public class SPUTException : ProcessException
    {
        public SPUTException() : base("SPUT") {}
        public SPUTException(string message) : base("SPUT", message) {}
        public SPUTException(string message, Exception innerException) : base("SPUT", message, innerException) {}
        public SPUTException(string message, string output) : base("SPUT", message, output) {}
        public SPUTException(string message, string output, Exception innerException) :
            base("SPUT", message, output, innerException) {}
    }
}

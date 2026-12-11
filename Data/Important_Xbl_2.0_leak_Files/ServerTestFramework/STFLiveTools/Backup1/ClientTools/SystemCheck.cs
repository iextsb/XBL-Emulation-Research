using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Collections;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.STFTools
{
    /// <summary>
    /// Utility class for running the SystemCheck tool.
    /// </summary>
    public class SystemCheck
    {
        const string DefaultSystemCheckPath = "D:\\webroot\\xbltools";
        const string DefaultThreads = "5";
        const string DefaultTimeout = "60000";

        private string _configfilePath = "";
        private string _outfilePath = "";
        private ProcessWrapper _systemCheckProcess;
        private Report _report;

        public SystemCheck()
        {
            _systemCheckProcess = new ProcessWrapper("SystemCheck", Path.Combine(DefaultSystemCheckPath, "SystemCheck.exe"));
            _report = new Report("SystemCheck");
        }

        public SystemCheck(string systemCheckPath)
            : this()
        {
            SystemCheckPath = systemCheckPath;
        }

        /// <summary>
        /// Gets or sets the fully-qualified name of the SystemCheck executable.
        /// </summary>
        public string SystemCheckPath
        {
            get { return _systemCheckProcess.ExecutablePath; }
            set
            {
                _systemCheckProcess.ExecutablePath = Path.GetFullPath(value);
                _systemCheckProcess.WorkingDirectory = Path.GetDirectoryName(_systemCheckProcess.ExecutablePath);
            }
        }

        /// <summary>
        /// Gets or sets the working directory for SystemCheck
        /// </summary>
        public string WorkingDirectory
        {
            get { return _systemCheckProcess.WorkingDirectory; }
            set
            {
                if (value != null)
                {
                    _systemCheckProcess.WorkingDirectory = Path.GetFullPath(value);
                }
                else
                {
                    _systemCheckProcess.WorkingDirectory = null;
                }
            }
        }

        /// <summary>
        /// Gets or sets the number of milliseconds to allow LiveStats to run before killing the process.
        /// </summary>
        public int Timeout
        {
            get { return _systemCheckProcess.ExecutionTimeout; }
            set { _systemCheckProcess.ExecutionTimeout = value; }
        }

        /// <summary>
        /// Gets or sets the fully-qualified name of the Config file used during SystemCheck running 
        /// </summary>
        public string ConfigFilePath
        {
            get { return _configfilePath; }
            set
            {
                if (value != null)
                {
                    _configfilePath = Path.GetFullPath(value);
                }
                else
                {
                    _configfilePath = "";
                }
            }
        }

        /// <summary>
        /// Gets or sets the fully-qualified name of the Output file used during SystemCheck running 
        /// </summary>
        public string OutFilePath
        {
            get { return _outfilePath; }
            set
            {
                if (value != null)
                {
                    _outfilePath = Path.GetFullPath(value);
                }
                else
                {
                    _outfilePath = "";
                }
            }
        }

        /// <summary>
        /// Gets the output text from the most recent run of SystemCheck.
        /// </summary>
        public string Output
        {
            get { return _systemCheckProcess.Output; }
        }

        /// <summary>
        /// Runs SystemCheck with /reloadfd parameter to reload the front doord.
        /// </summary>
        public void Reloadfd()
        {
            Reloadfd("");
        }

        /// <summary>
        /// Runs SystemCheck with /reloadfd parameter to reload the front doord.
        /// </summary>
        /// <param name="timeout">timeout (in ms) to specify with the /timeout parameter. Optional.</param>
        public void Reloadfd(string timeout)
        {
            int exitCode;
            StringBuilder arguments = new StringBuilder();

            arguments.AppendFormat("/reloadfd");

            if (timeout != "")
            {
                arguments.AppendFormat(" /timeout:{0}", timeout);
            }

            exitCode = _systemCheckProcess.Run(arguments.ToString());
            if (exitCode == 0)
            {
                _report.Debug(_systemCheckProcess.Output);
            }
            else
            {
                throw new SystemCheckException("SystemCheck failed to Reload the Front Doors.", _systemCheckProcess.Output);
            }
        }

        /// <summary>
        /// Runs SystemCheck with a configfile and outputfile.
        /// </summary>
        public void CallUrl()
        {
            CallUrl(DefaultThreads, DefaultTimeout);
        }

        /// <summary>
        /// Runs SystemCheck with a configfile and outputfile.
        /// </summary>
        /// <param name="threads"># of threads to speciffy with the /threads parameter. Optional.</param>
        /// <param name="timeout">timeout (in ms) to specify with the /timeout parameter. Optional.</param>
        public void CallUrl(uint threads, uint timeout)
        {
            CallUrl(threads.ToString(), timeout.ToString());
        }

        /// <summary>
        /// Runs SystemCheck with a configfile, # of threads, timout, and outputfile.
        /// </summary>
        /// <param name="threads"># of threads to speciffy with the /threads parameter. Optional.</param>
        /// <param name="timeout">timeout (in ms) to specify with the /timeout parameter. Optional.</param>
        public void CallUrl(string threads, string timeout)
        {
            int exitCode;
            StringBuilder arguments = new StringBuilder();

            arguments.AppendFormat("/configfile:{0} /threads:{1} /timeout:{2}", _configfilePath, threads, timeout);

            if (_outfilePath != "")
            {
                arguments.AppendFormat(" /outfile:{0}", _outfilePath);
            }

            exitCode = _systemCheckProcess.Run(arguments.ToString());
            // SystemCheck returns 1 on success and -1 on failure.
            if (exitCode != 1)
            {
                throw new SystemCheckException("SystemCheck failed to run.", _systemCheckProcess.Output);
            }
        }


    }

    public class SystemCheckException : ProcessException
    {
        public SystemCheckException() : base("SystemCheck") { }
        public SystemCheckException(string message) : base("SystemCheck", message) { }
        public SystemCheckException(string message, Exception innerException) : base("SystemCheck", message, innerException) { }
        public SystemCheckException(string message, string output) : base("SystemCheck", message, output) { }
        public SystemCheckException(string message, string output, Exception innerException)
            :
            base("SystemCheck", message, output, innerException) { }

        public override string Message
        {
            get
            {
                return string.Format("{0}\r\nSystemCheck Output:\r\n{1}\r\nEnd SystemCheck Output\r\n",
                    base.Message, base.ProcessOutput);
            }
        }
    }
}
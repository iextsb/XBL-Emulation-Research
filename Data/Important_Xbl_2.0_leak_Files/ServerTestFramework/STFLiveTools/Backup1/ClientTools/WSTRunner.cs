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
    /// Utility class for running the WSTRunner tool.
    /// </summary>
    public class WSTRunner
    {
        const string DefaultWSTRunnerPath = "D:\\webroot\\xbltools";

        private string _manifestPath = "";
        private string _deploymentPath = "";
        private ProcessWrapper _wstRunnerProcess;
        private Report _report;

        public WSTRunner()
        {
            _wstRunnerProcess = new ProcessWrapper("WSTRunner", Path.Combine(DefaultWSTRunnerPath, "WSTRunner.exe"));
            //_wstRunnerProcess.SetEnvironmentVariable("XBL_CONFIG_SERVER", Global.DefaultNpdbSetting.ip);
            _wstRunnerProcess.Verbose = true;
            _report = new Report("WSTRunner");
        }

        public WSTRunner(string wstRunnerPath)
            : this()
        {
            WSTRunnerPath = wstRunnerPath;
        }

        /// <summary>
        /// Gets or sets the fully-qualified name of the WSTRunner executable.
        /// </summary>
        public string WSTRunnerPath
        {
            get { return _wstRunnerProcess.ExecutablePath; }
            set
            {
                _wstRunnerProcess.ExecutablePath = Path.GetFullPath(value);
                _wstRunnerProcess.WorkingDirectory = Path.GetDirectoryName(_wstRunnerProcess.ExecutablePath);
            }
        }

        /// <summary>
        /// Gets or sets the working directory for WSTRunner
        /// </summary>
        public string WorkingDirectory
        {
            get { return _wstRunnerProcess.WorkingDirectory; }
            set
            {
                if (value != null)
                {
                    _wstRunnerProcess.WorkingDirectory = Path.GetFullPath(value);
                }
                else
                {
                    _wstRunnerProcess.WorkingDirectory = null;
                }
            }
        }

        /// <summary>
        /// Gets or sets the fully-qualified name of the Manifest file used during database 
        /// deployment.
        /// </summary>
        public string ManifestFilePath
        {
            get { return _manifestPath; }
            set
            {
                if (value != null)
                {
                    _manifestPath = Path.GetFullPath(value);
                }
                else
                {
                    _manifestPath = "";
                }
            }
        }

        /// <summary>
        /// Gets or sets the fully-qualified name of the Deployment file used during database 
        /// deployment.
        /// </summary>
        public string DeploymentFilePath
        {
            get { return _deploymentPath; }
            set
            {
                if (value != null)
                {
                    _deploymentPath = Path.GetFullPath(value);
                }
                else
                {
                    _deploymentPath = "";
                }
            }
        }

        /// <summary>
        /// Gets the output text from the most recent run of WSTRunner.
        /// </summary>
        public string Output
        {
            get { return _wstRunnerProcess.Output; }
        }

        /// <summary>
        /// Exposes the Execution Timeout value for the underlying Process wrapper.
        /// </summary>
        public int ExecutionTimeout
        {
            get { return _wstRunnerProcess.ExecutionTimeout; }
            set { _wstRunnerProcess.ExecutionTimeout = value; }
        }

        /// <summary>
        /// Runs WSTRunner to setup a database using the provided manifest and deployment files.
        /// </summary>
        /// <param name="manifestFile">Manifest File to be used with the /m parameter. Required.</param>
        /// <param name="deploymentFile">Deployment File to be used with the /d parameter. Required.</param>
        public void WSTRunnerSetup(string manifestFile, string deploymentFile)
        {
            this.ManifestFilePath = manifestFile;
            this.DeploymentFilePath = deploymentFile;

            WSTRunnerSetup();
        }

        /// <summary>
        /// Runs WSTRunner to setup a database using the provided manifest and deployment files.
        /// </summary>
        public void WSTRunnerSetup()
        {
            int exitCode;
            StringBuilder arguments = new StringBuilder();

            arguments.AppendFormat("/setup");
            if (_manifestPath.Length > 0)
            {
                arguments.AppendFormat(" /m {0}", _manifestPath);
            }
            if (_deploymentPath.Length > 0)
            {
                arguments.AppendFormat(" /d {0}", _deploymentPath);
            }

            exitCode = _wstRunnerProcess.Run(arguments.ToString());
            if (exitCode != 0)
            {
                throw new WSTRunnerException("WSTRunner failed to setup the database.", _wstRunnerProcess.Output);
            }
        }

        /// <summary>
        /// Runs WSTRunner to drop a database using the provided manifest and deployment files.
        /// </summary>
        /// <param name="manifestFile">Manifest File to be used with the /m parameter. Required.</param>
        /// <param name="deploymentFile">Deployment File to be used with the /d parameter. Required.</param>
        public void WSTRunnerDrop(string manifestFile, string deploymentFile)
        {
            this.ManifestFilePath = manifestFile;
            this.DeploymentFilePath = deploymentFile;

            WSTRunnerSetup();
        }

        /// <summary>
        /// Runs WSTRunner to drop a database using the provided manifest and deployment files.
        /// </summary>
        public void WSTRunnerDrop()
        {
            int exitCode;
            StringBuilder arguments = new StringBuilder();

            arguments.AppendFormat("/drop");
            if (_manifestPath.Length > 0)
            {
                arguments.AppendFormat(" /m {0}", _manifestPath);
            }
            if (_deploymentPath.Length > 0)
            {
                arguments.AppendFormat(" /d {0}", _deploymentPath);
            }

            exitCode = _wstRunnerProcess.Run(arguments.ToString());
            if (exitCode != 0)
            {
                throw new WSTRunnerException("WSTRunner failed to drop the database.", _wstRunnerProcess.Output);
            }
        }

        /// <summary>
        /// Runs WSTRunner to manually allow invalid parameter variations.
        /// </summary>
        public void WSTRunnerManualParam(bool setupParam, bool dropParam, bool mParam, string manifestFile, bool dParam, string deploymentFile)
        {
            int exitCode;
            StringBuilder arguments = new StringBuilder();

            if (setupParam == true)
            {
                arguments.AppendFormat(" /setup");
            }
            if (dropParam == true)
            {
                arguments.AppendFormat(" /drop");
            }
            if (mParam == true)
            {
                arguments.AppendFormat(" /m");
            }
            if (manifestFile != null)
            {
                arguments.AppendFormat(" {0}", manifestFile);
            }
            if (dParam == true)
            {
                arguments.AppendFormat(" /d");
            }
            if (deploymentFile != null)
            {
                arguments.AppendFormat(" {0}", deploymentFile);
            }

            exitCode = _wstRunnerProcess.Run(arguments.ToString());
            if (exitCode != 0)
            {
                throw new WSTRunnerException("WSTRunner failed to drop the database.", _wstRunnerProcess.Output);
            }
        }

        /// <summary>
        /// Runs WSTRunner to manually allow invalid parameter variations.
        /// </summary>
        public void WSTRunnerManualParam(params string[] args)
        {
            int exitCode;
            StringBuilder arguments = new StringBuilder();

            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    arguments.AppendFormat(" {0}", args[i]);
                }
            }

            exitCode = _wstRunnerProcess.Run(arguments.ToString());
            if (exitCode != 0)
            {
                throw new WSTRunnerException("WSTRunner failed to drop the database.", _wstRunnerProcess.Output);
            }
        }

        /// <summary>
        /// Runs WSTRunner to manually allow invalid parameter variations.
        /// </summary>
        public void WSTRunnerManualParam(string commandLine)
        {
            int exitCode;

            exitCode = _wstRunnerProcess.Run(commandLine);
            if (exitCode != 0)
            {
                throw new WSTRunnerException("WSTRunner failed to drop the database.", _wstRunnerProcess.Output);
            }
        }
    }

    public class WSTRunnerException : ProcessException
    {
        public WSTRunnerException() : base("WSTRunner") { }
        public WSTRunnerException(string message) : base("WSTRunner", message) { }
        public WSTRunnerException(string message, Exception innerException) : base("WSTRunner", message, innerException) { }
        public WSTRunnerException(string message, string wstRunnerOutput) : base("WSTRunner", message, wstRunnerOutput) { }
        public WSTRunnerException(string message, string wstRunnerOutput, Exception innerException)
            :
            base("WSTRunner", wstRunnerOutput, message, innerException) { }

        public override string Message
        {
            get
            {
                return string.Format("{0}\r\nWSTRunner Output:\r\n{1}\r\nEnd WSTRunner Output\r\n",
                    base.Message, base.ProcessOutput);
            }
        }

    }
}

using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Net;

using ServerTestFramework;
using ServerTestFramework.LiveService;
using ServerTestFramework.Utilities;

using xonline.common.config;

namespace ServerTestFramework.STFTools
{
    /// <summary>
    /// Utility class for running XblCfg
    /// </summary>
    public class XblCfg
    {
        // Known blob names
        public const string Blobs_DrmWhitelist      = "xbos_wmdrm_whitelist";

        // Search the path?
        const string DefaultXblCfgPath = "";


        private static int          XblCfgInstance = 0;
        private ProcessWrapper      _Process;
        private string              _TempFile;

        public XblCfg()
        {
            _Process = new ProcessWrapper("XblCfg", Path.Combine(DefaultXblCfgPath, "XblCfg.exe"));
            int id = System.Threading.Interlocked.Increment(ref XblCfgInstance);
            _TempFile = "xblcfg_temp_" + id + ".txt";

            // Turn off verbose output in ProcessWrapper
            ProcessWrapper.ro.DisableFilter(Report.DEBUG);
            ProcessWrapper.ro.DisableFilter(Report.INFO);
        }

        public XblCfg(string toolPath) : this()
        {
            _Process.ExecutablePath = Path.GetFullPath(toolPath);
        }

        /// <summary>
        /// Gets or sets path to XblCfg
        /// </summary>
        public string XblCfgPath
        {
            get { return _Process.ExecutablePath; }
            set { _Process.ExecutablePath = value; }
        }

        /// <summary>
        /// Gets the output text from the most recent run of XblCfg.
        /// </summary>
        public string Output
        {
            get { return _Process.Output; }
        }

        /// <summary>
        /// Add blob to npdb..t_config_blobs
        /// </summary>
        /// <param name="name">The name of the blob</param>
        /// <param name="blob">The blob data</param>
        public void AddBlob(string name, byte[] blob)
        {
            if (blob == null)
                return;

            File.WriteAllBytes(_TempFile, blob);

            try
            {
                string args = String.Format(
                    "-blob -add -name:{0} -file:{1}",
                    name,
                    _TempFile);

                if (_Process.Run(args) != 0)
                {
                    throw new XblCfgException("XblCfg Failed.", _Process.Output);
                }
            }
            finally
            {
                if (File.Exists(_TempFile))
                    File.Delete(_TempFile);
            }
        }

        /// <summary>
        /// Delete blob in npdb..t_config_blobs
        /// </summary>
        /// <param name="name">The name of the blob to delete</param>
        public void DeleteBlob(string name)
        {
            string args = String.Format(
                "-blob -delete -name:{0}",
                name);

            if (_Process.Run(args) != 0)
            {
                throw new XblCfgException("XblCfg Failed.", _Process.Output);
            }
        }

        /// <summary>
        /// Gets blob from npdb..t_config_blobs
        /// </summary>
        /// <param name="name">The name of the blob</param>
        /// <param name="blob">The blob data retrieved</param>
        public void GetBlob(string name, out byte[] blob)
        {
            blob = null;
            try
            {
                string args = String.Format(
                    "-blob -get -name:{0} -file:{1}",
                    name,
                    _TempFile);

                if (_Process.Run(args) != 0)
                {
                    throw new XblCfgException("XblCfg Failed.", _Process.Output);
                }
                
                if (File.Exists(_TempFile))
                    blob = File.ReadAllBytes(_TempFile);
            }
            finally
            {
                if (File.Exists(_TempFile))
                    File.Delete(_TempFile);
            }
        }


        /// <summary>
        /// Allows running XblCfg with custom argument string.
        /// Mainly used for negative testing.
        /// </summary>
        /// <param name="arguments">Argument string to be used when calling XblCfg.</param>
        public void RunXblCfg(string arguments)
        {
            if (_Process.Run(arguments) != 0)
            {
                throw new XblCfgException("XblCfg Failed.", _Process.Output);
            }
        }


        /// <summary>
        /// Reloads the xbos servers after changing the wmdrm whitelist blob.
        /// Helper function.
        /// </summary>
        public void ReloadWmdrmSettings()
        {
            IPEndPoint[] serverIps = Global.XEnv.GetInterface(Interface.xbos_int);
            foreach (IPEndPoint ip in serverIps)
            {
                string response;
                ManagementConsole.Execute(ip, "e :xbos reloadwmdrmsettings", out response);
                //Global.RO.Debug("[Xmgmt] Executed \"e :xbos reloadwmdrmsettings\" on 
                //{0}, response: {1}", ip.ToString(), response);
            }
        }



    }

    public class XblCfgException : ProcessException
    {
        public XblCfgException() : base("XblCfg") {}
        public XblCfgException(string message) : base("XblCfg", message) {}
        public XblCfgException(string message, Exception innerException) : base("XblCfg", message, innerException) {}
        public XblCfgException(string message, string output) : base("XblCfg", message, output) {}
        public XblCfgException(string message, string output, Exception innerException) :
            base("XblCfg", message, output, innerException) {}
    }
}

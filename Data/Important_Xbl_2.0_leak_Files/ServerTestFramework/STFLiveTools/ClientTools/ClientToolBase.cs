using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using ServerTestFramework.Utilities;
using Microsoft.Win32;

namespace ServerTestFramework.STFTools
{
    /// <summary>
    /// Base class for all client tool wrappers
    /// </summary>
    abstract public class ClientToolBase
    {
        public const string DefaultBasePath = @"D:\Webroot\xbltools";
        public readonly string ToolPath;

        private ProcessWrapper m_Process;
        private string m_RemoteServer = null;

        public ClientToolBase(string toolPath) : this(toolPath, false, null) { }

        public ClientToolBase(string toolPath, bool isRemote) : this(toolPath, isRemote, isRemote ? GetToolServer() : null) {}

        public ClientToolBase(string toolPath, bool isRemote, string remoteServer)
        {
            ToolPath = toolPath;

            if (isRemote)
            {
                m_RemoteServer = remoteServer;
                m_Process = new ProcessWrapper(Path.GetFileNameWithoutExtension(ToolPath) + " (Remote)", "psexec.exe");
                AcceptPsExecEula();
            }
            else
            {
                m_Process = new ProcessWrapper(Path.GetFileNameWithoutExtension(ToolPath), ToolPath);
            }
        }

        /// <summary>
        /// Standard Error for the completed process
        /// </summary>
        public string StandardError
        {
            get
            {
                return m_Process.Error;
            }
        }

        /// <summary>
        /// Standard Output for the completed process
        /// </summary>
        public string StandardOutput
        {
            get
            {
                return m_Process.Output;
            }
        }

        /// <summary>
        /// Gets the first server for the toolsmgmtsrv interface
        /// </summary>
        /// <returns>Server name</returns>
        private static string GetToolServer()
        {
            string[] toolServers = Global.XEnv.GetServerListByInterface("toolsmgmtsrv"); // TODO: Put this into xonline.common.config.Interface

            if (toolServers.Length < 1)
                throw new Exception("Could not find server for \"toolsmgmtsrv\" interface");

            return toolServers[0];
        }

        /// <summary>
        /// Sets the flag in the registry saying that we accepted the PsExec license agreement.
        /// Without this, the first execution pops up an Accept/Decline UI that currently can't
        /// be overridden on the command line.
        /// </summary>
        private void AcceptPsExecEula()
        {
            const string psExecSubKey = @"Software\Sysinternals\PsExec";
            const string psExecValueName = "EulaAccepted";

            RegistryKey psExecKey = Registry.CurrentUser.OpenSubKey(psExecSubKey, true);

            if (psExecKey == null)
            {
                psExecKey = Registry.CurrentUser.CreateSubKey(psExecSubKey);
            }

            int eulaAccepted = (int)psExecKey.GetValue(psExecValueName, 0);

            if (eulaAccepted != 1)
            {
                psExecKey.SetValue(psExecValueName, 1, RegistryValueKind.DWord);
            }
        }

        /// <summary>
        /// Executes the tool with the given arguments
        /// </summary>
        /// <param name="args">Arguments for the tool</param>
        /// <returns>Process exit code</returns>
        public int Run(string args)
        {
            if (String.IsNullOrEmpty(m_RemoteServer))
            {
                // Local run
                return m_Process.Run(args);
            }
            else
            {
                // Remote run, marshal real parameters to psexec
                return m_Process.Run(String.Format("\\\\{0} {1} {2}", m_RemoteServer, ToolPath, args));
            }
        }

        /// <summary>
        /// Executes the tool with the given arguments and throws an exception if the
        /// exit code is non-zero.
        /// </summary>
        /// <typeparam name="T">Type of exception to throw</typeparam>
        /// <param name="args">Arguments for the tool</param>
        /// <param name="message">Error message</param>
        public void RunThrowOnFailure<T>(string args, string message) where T : ProcessException
        {
            int exitCode = Run(args);

            if (exitCode != 0)
            {
                // Special case the scenario where psexec couldn't start the binary
                if (StandardError.Contains("could not start " + ToolPath))
                {
                    message = String.Format("Could not start {0} on server {1}.  Is the path correct?", ToolPath, m_RemoteServer);
                }

                // This preserves the pattern of each client tool wrapper specifying
                // its own Exception when the tool fails.  Having all tools simply
                // throw a ProcessException is much simpler and still readable, but
                // that is too big a change for now.
                T ex = (T)Activator.CreateInstance(typeof(T), message, StandardOutput);
                throw ex;
            }
        }
    }
}

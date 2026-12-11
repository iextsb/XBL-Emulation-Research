using System;
using System.IO;
using ServerTestFramework.Utilities;
namespace ServerTestFramework.STFTools
{
	/// <summary>
	/// Utility class for running the QuickEnforce tool.
	/// </summary>
	public class QuickEnforce
	{
		private ProcessWrapper _quickEnforceProcess;
		const string DefaultQuickEnforcePath = "D:\\webroot\\xbltools";  //where is it?

		public QuickEnforce()
		{
			_quickEnforceProcess = new ProcessWrapper("QuickEnforce", DefaultQuickEnforcePath);

		}
		public QuickEnforce(string quickEnforcePath) : this()
		{
			_quickEnforceProcess.ExecutablePath = Path.GetFullPath(quickEnforcePath);
		}

        public void EnforceUsers(string SQLServer, string EnforcementDB, string reportEmailAddy,
							string SMTP, int delayBetweenEnforcements, string custURL,
							string certPath) 
		{
			string commandArgs = "";
			commandArgs += String.Format("/SQLE {0}", SQLServer);
			commandArgs += String.Format(" /DBEN {0}", EnforcementDB);
			commandArgs += String.Format(" /MAIL {0}", reportEmailAddy);
			commandArgs += String.Format(" /SMTP {0}", SMTP);
			commandArgs += String.Format(" /WAIT {0}", delayBetweenEnforcements);
			commandArgs += String.Format(" /CURL {0}", custURL);
			commandArgs += String.Format(" /CERT {0}", certPath);
			if (_quickEnforceProcess.Run(commandArgs) != 0)
				throw new LiveStatsException("QuickEnforce failed.", _quickEnforceProcess.Output);
		}

	}

	
	public class QuickEnforceException : ProcessException
	{
		public QuickEnforceException() : base("QuickEnforce") {}
		public QuickEnforceException(string message) : base("QuickEnforce", message) {}
		public QuickEnforceException(string message, Exception innerException) : base("QuickEnforce", message, innerException) {}
		public QuickEnforceException(string message, string QuickEnforceOutput) : base("QuickEnforce", message, QuickEnforceOutput) {}
		public QuickEnforceException(string message, string QuickEnforceOutput, Exception innerException) :
			base("QuickEnforce", QuickEnforceOutput, message, innerException) {}
	}
}

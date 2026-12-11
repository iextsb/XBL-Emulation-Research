using System;
using System.IO;

namespace ServerTestFramework.Utilities
{
	public class DebugLogger
	{
		static StreamWriter logSW = null;
		static object logLock = new object();
		public static void Log(string s)
		{
			lock (logLock)
			{
				if (logSW == null)
					logSW = new StreamWriter(File.Create(@"c:\stf-debug.txt"));
				logSW.WriteLine(s); 
				logSW.Flush();
			}
		}
	}
}

using System;
using System.IO;
using System.Text;
using ServerTestFramework;

namespace ServerTestFramework.Utilities
{
	/// <summary>
	/// Bridge between text writers and reporting system, used for rerouting console
	/// output into the report system
	/// </summary>
	public class TextWriterReportBridge : TextWriter
	{
		public override Encoding Encoding
		{
			get 
			{ 
				return Encoding.Default; 
			}
		}

		Report _RO;
		public TextWriterReportBridge(string name)
		{
			_RO = new Report(name);
		}

		public override void Write(string s)
		{
			_RO.Info(s,true);
		}

		public override void WriteLine(string s)
		{
			_RO.Info(s);
		}

		
	}
}

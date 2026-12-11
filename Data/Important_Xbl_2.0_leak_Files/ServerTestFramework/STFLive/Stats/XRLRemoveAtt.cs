using System;
using System.IO;
using System.Net;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Stats;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Stats
{
	/// <summary>
	/// Summary description for XRLRemoveAtt.
	/// </summary>
	public class XRLRemoveAtt:XRLPayload
	{
		public ushort       attachPathNameLen = 0;
		public string       attachPathName       = null;


		public XRLRemoveAtt(String AttName)
		{
			attachPathNameLen =(ushort)AttName.Length;
			attachPathName = AttName;
			ServiceId=XOService.Stats;
		}

		protected override string GetServiceName()
		{
			return "/xstats/xstatsremoveatt.ashx";
		}

		new public XRLResponse Execute()
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream(reqStream);
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);

			XRLResponse resp = new XRLResponse(XErr);
			return resp;




		}
	}
}

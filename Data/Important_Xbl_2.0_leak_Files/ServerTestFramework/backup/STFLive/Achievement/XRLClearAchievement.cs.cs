using System;
using System.IO;
using System.Runtime.InteropServices;
using ServerTestFramework;
using System.Net;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Achievement
{
	/// <summary>
	/// Summary description for XRLClearAchievement.
	/// </summary>
	public class XRLClearAchievement :XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint  TitleId = 0;
		[XRLPayloadFld(IsUPuid=true)]
		public ulong Puid    = 0;

		protected override string GetServiceName()
		{
			return "/xstats/xachievementclear.ashx";
		}
	}

	public class InvalidXRLRequest : XRLPayload
	{
		int _bytestosend=0;
		string _url=null;

		public InvalidXRLRequest(int bytestosend,string url)
		{
			_bytestosend=bytestosend;
			_url=url;
		}
		
		protected override string GetServiceName()
		{
			return _url;
		}
		
		

		new public uint Execute()
		{
			// Prepare request 
			MemoryStream reqStream = new MemoryStream( 512 );
			byte[] buffer = new byte[_bytestosend];
			Random rand = new Random();
			rand.NextBytes(buffer);
			BinaryWriter writer = new  BinaryWriter(reqStream);
			writer.Write(buffer);
				
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);
			return this.XErr;
		}


	}

}

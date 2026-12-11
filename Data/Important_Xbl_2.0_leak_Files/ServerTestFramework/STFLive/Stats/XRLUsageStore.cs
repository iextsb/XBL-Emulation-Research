using System;
using System.IO;
using System.Net;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Stats;
using ServerTestFramework.LiveService.Stats.Util;
using xonline.common.config;


namespace ServerTestFramework.LiveService.Stats
{
	/// <summary>
	///
	/// </summary>
	public class XRLUsageStore:XRLPayload
	{
        	public int xmlLength;
        
	        [WireInfo(SizeParam="xmlLength")]
		public string XML;

	        protected override string GetServiceName()
        	{
			return "/xstats/usagestore.ashx";
        	}

		public override bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd));
		}


	        public override bool Execute(IPEndPoint endPoint)
        	{
		        MemoryStream reqStream = new MemoryStream(512);
		        WriteStream(reqStream);			
			bool uRet = false;
			bool bRet = InternalExecute(endPoint, reqStream);
			if (bRet)
			{
				if ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0))
				{
					uRet = true;
        			}
			}
			return uRet;
		}
	}
}
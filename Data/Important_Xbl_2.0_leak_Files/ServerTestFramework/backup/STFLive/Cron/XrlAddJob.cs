using System;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Cron
{
	/// <summary>
	/// Summary description for XrlAddJob.
	/// </summary>
	public class XrlAddJobRequest:XRLPayload
	{
		public uint nameLen;
		public string name="NoName";
		public uint titleId=0x673;
		public uint assemblyLen;
		public string assembly="";
		public uint classNameLen;
		public string className="";
		public uint argsXmlLen;
		public string argsXml="";
		public long nextExec=DateTime.Now.ToFileTime();
		public uint intervalSecs=10;
		public uint execCount=1;
		public uint timeoutSecs=60;
		public XrlAddJobResponse Response;

		protected override string GetServiceName()
		{
			return "/cron/addjob.ashx";
		}

		public override bool Execute()
		{
			return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.cron_int));
		}

		protected override void ReadResponse(System.IO.MemoryStream responseStream)
		{
			Response=new XrlAddJobResponse();
			Response.ReadStream(responseStream);
		}
	}

	public class XrlAddJobResponse:WireData
	{
		public uint jobId;
	}
}

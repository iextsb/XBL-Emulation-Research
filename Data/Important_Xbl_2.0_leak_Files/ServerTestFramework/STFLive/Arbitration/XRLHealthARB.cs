using System;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Arbitration
{
	/// <summary>
	/// Summary description for XRLHealth.
	/// </summary>
	public class XRLHealthARB :XRLPayload
	{
		[XRLPayloadFld(Serialize=false)]
		public static bool fFrontDoor=true;

		public XRLHealthARB()
		{
			ServiceId=XOService.Arbitration;
			
		}

		protected override void ReadResponse(System.IO.MemoryStream responseStream)
		{
			
		}


		public override bool Execute()
		{
			return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xarb));
		}

		protected override void SetServices()
		{
			base.SetServices ();
			Slot.AddService(XOService.Arbitration);
		}

		protected override string GetServiceName()
		{
			if (fFrontDoor)
				return @"/xarb/Health.ashx";
			return @"/xarbINH/Health.ashx";
		}

	}
}

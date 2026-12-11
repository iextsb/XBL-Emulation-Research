using System;
using System.IO;
using System.Net;
using System.Text;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
	/// <summary>
	/// using System;
	/// </summary>
	public class XRLOfferingCancel : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true )]
		public ulong userPuid;

		public ulong offeringId;

		protected override string GetServiceName()
		{
			return "/xbos/OfferingCancel.ashx";
		}

		public override bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering));
		}

		public XRLOfferingCancel()
		{}

		public XRLOfferingCancel(XRLOfferingPurchase other)
		{
			GetFrom(other);
		}

		public void GetFrom(XRLOfferingPurchase other)
		{
			this.userPuid=other.userPuid;
			this.offeringId=other.offeringId;
		}
	}
}

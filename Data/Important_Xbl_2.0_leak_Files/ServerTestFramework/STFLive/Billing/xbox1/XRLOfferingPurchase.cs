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
	public class XRLOfferingPurchase : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true )]
		public ulong userPuid;

		[XRLPayloadFld(IsMPuid=true )]
		public ulong machinePuid;

		[XRLPayloadFld(IsTitleId=true)]
		public uint titleId=0xfffe0000;

		public ulong offeringId;

		protected override string GetServiceName()
		{
			return "/xbos/OfferingPurchase.ashx";
		}

		public override bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_billing_offering));
		}

		public override string GetDumpString()
		{
			return "UserPuid: " + userPuid.ToString("X") + ", MachinePuid "  + machinePuid.ToString("X") +
				", TitleID: " + titleId.ToString("X") + ", OfferingID: " + offeringId.ToString("X") + "\nBASE: " + base.GetDumpString();
		}

	}
}

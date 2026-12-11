using System;
using System.IO;
using System.Net;
using ServerTestFramework;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	/// <summary>
	/// Summary description for XRLRenewSubscription.
	/// </summary>
	public class XRLRenewSubscription : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong    userPUID        =0;
		[XRLPayloadFld(IsMPuid=true)]
		public ulong    machineId       =4;
		[XRLPayloadFld(IsTitleId=true)]
		public uint     titleId         =XOn.DASH_TITLE_ID;
		public ulong    offerId         =0;
		public ushort   voucherLen      =0;
		public string   voucher         =null;

		protected override string GetServiceName()
		{
			return @"/xuacs/RenewSubscription.ashx";
		}

		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
		}

	}
}

using System;
using System.IO;
using System.Net;
using System.Text;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	/// <summary>
	///
	/// </summary>
	public class XRLVerifyVoucher : XRLPayload
	{
		public byte countryId=103;
		public ushort voucherLen=0;
		public string voucher="";

		protected override string GetServiceName()
		{
			return "/xuacs/verifyvoucher.ashx";
		}

		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs));
		}
	}
}

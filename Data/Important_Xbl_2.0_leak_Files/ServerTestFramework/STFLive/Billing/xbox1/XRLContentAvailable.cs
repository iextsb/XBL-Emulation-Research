using System;
using System.IO;
using System.Net;
using System.Text;
using xonline.common.config;

namespace ServerTestFramework.LiveService.Billing
{
	/// <summary>
	/// Summary description for XRLContentAvailable.
	/// </summary>
	public class XRLContentAvailable:XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint		TitleId =0;
		public int		EsrbRating =0;
		public uint		BitFilter =0;
		public DateTime LastChangeDate = DateTime.Now.AddYears(-1);
		public byte		CountryId = 0;

		protected override string GetServiceName()
		{
			return "/xbos/ContentAvailable.ashx";
		}

		public override bool Execute()
		{
            return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xbos_autoupdate));
		}

	}
}

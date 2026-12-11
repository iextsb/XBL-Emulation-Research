using System;
using System.IO;
using ServerTestFramework;
using System.Net;
using ServerTestFramework.LiveService;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserSettings
{
	/// <summary>
	/// Summary description for XRLClearTitle.
	/// </summary>
	public class TitleClearRequest : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong UserId;
		public uint TitleId;

		public TitleClearRequest(ulong user,uint title)
		{
			UserId = user;
			TitleId=title;
		}
        
		protected override string GetServiceName()
		{
			return "/xstats/cleartitle.ashx";
		}
            
	}
}

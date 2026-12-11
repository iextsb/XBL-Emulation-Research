using System;
using System.IO;
using System.Net;
using System.Text;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	public class XRLTroubleshootAccountResponse : XRLPayload
	{
		public int newTOS = 0;

		public int nameChangeRequired = 0;

		public DateTime suspendedUntil = DateTime.UtcNow;

		public ushort totalDaysSuspended =0;

		public DateTime voiceBannedUntil = DateTime.UtcNow;

		public ushort totalDaysVoiceBanned = 0;

		public uint billingAccountStatus=0;

		public bool Matches(XRLSetUserAccountStatus Request)
		{
			if (nameChangeRequired!=Request.nameChangeRequired)
			{
				Global.RO.Error("Field nameChangeRequired mismatch ("+nameChangeRequired+")!");
				return false;
			}
			if (Math.Abs((suspendedUntil-Request.suspendedUntil).TotalMinutes)>1)
			{
				Global.RO.Error("Field suspendedUntil mismatch!");
				return false;
			}
			if (totalDaysSuspended!=Request.totalDaysSuspended)
			{
				Global.RO.Error("Field totalDaysSuspended mismatch!");
				return false;
			}
			if (Math.Abs((voiceBannedUntil-Request.voiceBannedUntil).TotalMinutes)>1)
			{
				Global.RO.Error("Field voiceBannedUntil mismatch!");
				return false;
			}
			if (totalDaysVoiceBanned!=Request.totalDaysVoiceBanned)
			{
				Global.RO.Error("Field totalDaysVoiceBanned mismatch!");
				return false;
			}
			return true;
		}
	}

	public class XRLTroubleshootAccount : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong	userPuid=0;

		[XRLPayloadFld(IsMPuid=true)]
		public ulong	machinePuid=0;

		protected override string GetServiceName()
		{
			return "/xuacs/troubleshootaccount.ashx";
		}

		public bool Execute(out XRLTroubleshootAccountResponse Response)
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
		}

		public bool Execute(LiveServer sServer, out XRLTroubleshootAccountResponse Response)
		{
			return Execute(sServer.EPDefault, out Response);
		}

		public bool Execute(IPEndPoint endPoint, out XRLTroubleshootAccountResponse Response)
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool bRet = InternalExecute(endPoint, reqStream);
			Response=null;

			if(bRet)
			{
				if( (httpStatus == HttpStatusCode.OK) && (XErr == 0) )
				{
					Response = new XRLTroubleshootAccountResponse();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					Response.ReadStream( respBuff );
					bRet=true;
				}
			}

			return( bRet );
		}
	}
}

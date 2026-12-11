using System;
using System.IO;
using System.Runtime.InteropServices;
using ServerTestFramework;
using System.Net;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Feedback
{
	/// <summary>
	/// Summary description for XrlFeedback.
	/// </summary>
	public class XrlFeedback : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong	SenderPuid=0;
		public ulong	TargetPuid=0;
		[XRLPayloadFld(IsTitleId=true)]
		public uint		TitleID=XOn.DASH_TITLE_ID;
		public byte		FeedbackType=0;
		public byte		NicknameLen;
		public string	Nickname;

		protected override string GetServiceName()
		{
			return @"/fbserver/fbserver.ashx";
		}

		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.fbserver));
		}
		public bool Execute( byte[] nickname)
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.fbserver),nickname);
		}

		public XrlFeedback()
		{
			ServiceId=XOService.Feedback;
			this.Slot.AddService(XOService.Feedback);
		}
		public bool Execute(IPEndPoint endPoint, byte[] nickname )
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			BinaryWriter _writer= new BinaryWriter(reqStream);
			byte temp =(byte)0xff;

			_writer.Write(SenderPuid);
			_writer.Write(TargetPuid);
			_writer.Write(TitleID);
			_writer.Write(FeedbackType);
			_writer.Write(temp);
			_writer.Write(nickname,0,nickname.Length);

			bool uRet = false;
			bool bRet=InternalExecute(endPoint,reqStream);

			if( bRet )
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					uRet=true;
				}
			}

			return uRet;
		}
	}
}

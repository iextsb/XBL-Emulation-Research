using System;
using System.IO;
using System.Net;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Matchmaking
{
	/// <summary>
	/// counterPart for XMATCH_DELETE_SESSION
	/// </summary>
	public class XRLDeleteSession : XRLPayload
	{
		public	uint	dwMessageLength;
		[XRLPayloadFld(ArraySize=8)]
		public	byte[]	SessionID;
		public	uint	dwTitleID;
		
		protected override string GetServiceName()
		{
			return "/xmatch/xmatchhostDelete.srf";
		}

		/// <summary>
		/// delete session with specified sessionID
		/// </summary>
		/// <param name="sessID"></param>
		public XRLDeleteSession(byte[] sessID)
		{
			this.dwMessageLength = Constants.SIZEDELETESESSION;
			this.dwTitleID = Constants.TITLE_ID;
			this.SessionID = new byte[sessID.Length];
			Array.Copy(sessID,SessionID,sessID.Length);
			this.ServiceId = XOService.Matchmaking;
		}
		/// <summary>
		/// send deleteSession request to matchmaking front door
		/// </summary>
		/// <param name="sServer">matchmaking front door</param>
		/// <returns></returns>
		public override bool Execute(IPEndPoint sServer)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet=InternalExecute(sServer,reqStream);

			if( bRet )
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					uRet = true;
				}
			}
			return uRet;
		}
	}
}

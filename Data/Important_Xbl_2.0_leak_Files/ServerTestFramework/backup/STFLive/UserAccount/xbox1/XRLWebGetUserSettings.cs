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
	public class XRLWebGetUserSettings : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong userPuid=0;

        public XRLWebGetUserSettings()
        {
            // need to use HTTP auth for web-only requests
            UseHttpAuth = true;

            Slot.titleId = XOn.WEB_TITLE_ID;
        }

		protected override string GetServiceName()
		{
			return "/xuacs/webgetusersettings.ashx";
		}

		public bool Execute(out XRLWebGetUserSettingsResponse resp)
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs_int), out resp);
		}

		public bool Execute(LiveServer sServer, out XRLWebGetUserSettingsResponse resp)
		{
			return Execute(sServer.EPDefault, out resp);
		}

		public bool Execute(IPEndPoint endPoint, out XRLWebGetUserSettingsResponse resp)
		{
			resp = new XRLWebGetUserSettingsResponse();

			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool bRet = InternalExecute(endPoint,reqStream);

			if(bRet)
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == HResult.S_OK))
				{
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					resp.ReadStream( respBuff );
				}
				else
					bRet=false;
			}
			return bRet;
		}
	}

	public class XRLWebGetUserSettingsResponse : XRLPayload
	{
		public uint flags;
	}
}

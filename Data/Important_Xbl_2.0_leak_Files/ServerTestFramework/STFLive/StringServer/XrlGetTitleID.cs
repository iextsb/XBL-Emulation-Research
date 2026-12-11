using System;
using System.IO;
using System.Runtime.InteropServices;
using ServerTestFramework;
using ServerTestFramework.LiveService;
using System.Net;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.StringServer
{
	/// <summary>
	/// Summary description for XRLTitleIDRequest.
	/// </summary>
	public class XRLTitleIDRequest : XRLPayload
	{
		// 1 == TitleID look ups in V1
		public ushort wType;
		public ushort wLanguage;
		public ushort wNumTitles;
		[XRLPayloadFld(SizeParam="wNumTitles")]
		public uint[] rgdwTitleIDs;

		public XRLTitleIDRequest()
		{
			ServiceId = XOService.StringService;
			this.Slot.AddService(XOService.StringService);
		}

		protected override string GetServiceName()
		{
			return @"/msgserver/msgserver.ashx";
		}


		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr));
		}

		public bool Execute(out XRLTitleIDResponse response)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet=InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr),reqStream);

			response=null;
			if(bRet)
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					response = new XRLTitleIDResponse();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
			}

			return uRet;
		}

		protected override void ReadResponse(MemoryStream responseStream)
		{
			// override this so base class doesn't throw exception
			// this is really handled by Execute
		}

	}

	public class StringData : WireData
	{
		public ushort wStringSize;
		[XRLPayloadFld(SizeParam="wStringSize")]
		public string szString;
	}

	public class XRLTitleIDResponse : WireData
	{
		public ushort wNumStrings;
		[XRLPayloadFld(SizeParam="wNumStrings")]
		public StringData[] rgStringData;
	}
}

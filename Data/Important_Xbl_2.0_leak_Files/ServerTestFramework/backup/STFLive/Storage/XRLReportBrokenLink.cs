using System;
using System.Text;
using System.IO;
using System.Net;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Storage
{
	/// <summary>
	/// Summary description for XRLReportBrokenLink.
	/// </summary>
	public class XRLReportBrokenLink : XRLPayload
	{
		//dwStatusData codes: { STORAGE_BROKEN_LINK_GENERIC = 0 }
		public uint			uiStatusData;	// indicator of context relating to the failure
		public ushort		pathNameLen;	// length of the following full pathname, bytes
		public byte []		pathName;		// full pathname string, UTF-8 encoded

		protected override string GetServiceName()
		{
			return "/stfd/ReportBrokenLink.ashx";
		}
		public XRLReportBrokenLink()
		{
			ServiceId=XOService.Name_Resolution;
		}
		public XRLReportBrokenLink(string pathName)
		{
			ServiceId=XOService.Name_Resolution;
			this.uiStatusData = 0;//STORAGE_BROKEN_LINK_GENERIC;
			this.pathName = new ASCIIEncoding().GetBytes(pathName);
			this.pathNameLen = (ushort)pathName.Length;
		}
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

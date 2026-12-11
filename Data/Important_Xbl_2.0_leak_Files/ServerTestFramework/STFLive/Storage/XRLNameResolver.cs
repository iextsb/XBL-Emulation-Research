using System;
using System.Text;
using System.IO;
using System.Net;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Storage
{
	/// <summary>
	/// Summary description for XRLNameResolver.
	/// </summary>
	public class XRLNameResolver : XRLPayload
	{
		public ushort		DomainLen;
		public byte []		Domain;

//		protected override XOService[]GetServices()
//		{
//			return new XOService[1] {XOService.Name_Resolution};
//		}

		protected override string GetServiceName()
		{
			return "/stfd/ResolveName.ashx";
		}

		public XRLNameResolver()
		{
			this.ServiceId=XOService.Name_Resolution;
		}
		public XRLNameResolver(string domain)
		{
			this.ServiceId=XOService.Name_Resolution;
			this.DomainLen = (ushort)domain.Length;
			this.Domain = new ASCIIEncoding().GetBytes(domain);

			this.ManualSlotSetup = true;
			this.Slot.ClearServices();
			this.Slot.AddService(XOService.Name_Resolution);
			//this.Slot.services = GetServices();
		}
		public bool Execute(IPEndPoint sServer, out XRLNameResolverResponse Response)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet=InternalExecute(sServer,reqStream);
			
			Response = null;
			if( bRet )
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					Response = new XRLNameResolverResponse();
					MemoryStream respBuff = new MemoryStream(xAct.ResponseContents);
					Response.ReadStream(respBuff);
					uRet = true;
				}
			}
			return uRet;
		}
	}
	public class XRLNameResolverResponse : XRLPayload
	{
		public uint			uiPrimaryIP;	// primary (read/write) IP address 
		public ushort		usPrimaryPort;	// primary (read/write) port for this domain
		public uint			uiAlternateIP;	// alternate (read-only) IP address
		public ushort		usAlternatePort;// alternate (read-only) port
		public long			lExpiration;	// absolute expiration for use of this mapping
		public ushort		RuleLen;		// length of the following rule, bytes
		public byte []		Rule;			// text of the mapping rule, UTF-8 encoded.
	}
}

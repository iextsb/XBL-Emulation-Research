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
	/// Summary description for XRLVetString.
	/// </summary>
	public class XRLVetString : XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint dwTitleID;
		public ushort wLanguage;
		public ushort wNumStrings;
		[XRLPayloadFld(SizeParam="wNumStrings")]
		public StringData[] rgStringData;

		public XRLVetString()
		{
			ServiceId = XOService.StringService;
			this.Slot.AddService(XOService.StringService);
		}

		protected override string GetServiceName()
		{
			return @"/msgserver/vetstring.ashx";
		}

		override public bool Execute()
		{
			//TODO:  Which server to target here?  Add new def to Servers.cs?
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr));
		}

		public bool Execute(out XRLVetResponse response)
		{

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr),reqStream);


			response=null;
			if(bRet)
			{
				if( ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0)) || (xAct.XErr == HResult.S_FALSE))
				{
					response = new XRLVetResponse();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
				else
				{
					throw new UnexpectedTestResultException("VetString: retval = "+bRet+" XERR="+XErr+" httpStatus="+httpStatus);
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

	public class XRLVet2String : XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint dwTitleID;
		public uint dwFlags;
		public ushort wLocaleLen;
		public ushort wNumStrings;
		[XRLPayloadFld(SizeParam="wLocaleLen")]
        	public string           szLocale;

        	[XRLPayloadFld(SizeParam="wNumStrings")]
        	public StringData[]     rgStringData;

		public XRLVet2String()
		{
			ServiceId = XOService.StringService;
			this.Slot.AddService(XOService.StringService);
		}

		protected override string GetServiceName()
		{
			return @"/msgserver/vetstring2.ashx";
		}

		override public bool Execute()
		{
			//TODO:  Which server to target here?  Add new def to Servers.cs?
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr));
		}

		public bool Execute(out XRLVetResponse response)
		{

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr),reqStream);


			response=null;
			if(bRet)
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					response = new XRLVetResponse();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
				else
				{
					System.Console.WriteLine("Vet2String: retval = "+bRet+" XERR="+XErr+" httpStatus="+httpStatus);
				}
			}

			return uRet;
		}

		protected override void ReadResponse(MemoryStream responseStream)
		{
			// override this so base class doesn't throw exception
			// this is really handled by Execute
		}

		public int MaxStringLen
		{
			// from xonline.common.protocol.StringDefs.MAX_STRINGSVR_STRING_LEN = 512;
			get
			{
				return 512;
			}
		}
	}

	public class XRLVet2String_TooLarge : XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint dwTitleID;
		public uint dwFlags;
		public ushort wLocaleLen;
		public ushort wNumStrings;
		[XRLPayloadFld(SizeParam="wLocaleLen")]
		public string           szLocale;

		[XRLPayloadFld(SizeParam="wLocaleLen")]
		public StringData[]     rgStringData;

		public XRLVet2String_TooLarge()
		{
			ServiceId = XOService.StringService;
			this.Slot.AddService(XOService.StringService);
		}

		protected override string GetServiceName()
		{
			return @"/msgserver/vetstring2.ashx";
		}

		override public bool Execute()
		{
			//TODO:  Which server to target here?  Add new def to Servers.cs?
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr));
		}

		public bool Execute(out XRLVetResponse response)
		{

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr),reqStream);


			response=null;
			if(bRet)
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					response = new XRLVetResponse();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
				else
				{
					System.Console.WriteLine("Vet2String: retval = "+bRet+" XERR="+XErr+" httpStatus="+httpStatus);
				}
			}

			return uRet;
		}

		protected override void ReadResponse(MemoryStream responseStream)
		{
			// override this so base class doesn't throw exception
			// this is really handled by Execute
		}

		public int MaxStringLen
		{
			// from xonline.common.protocol.StringDefs.MAX_STRINGSVR_STRING_LEN = 512;
			get
			{
				return 512;
			}
		}
	}

	public class XRLVet2String_TooSmall : XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint dwTitleID;
		public uint dwFlags;
		public ushort wLocaleLen;
		//removing a field should make the packet too small - public ushort wNumStrings;
		[XRLPayloadFld(SizeParam="wLocaleLen")]
		public string           szLocale;

		[XRLPayloadFld(SizeParam="wLocaleLen")]
		public StringData[]     rgStringData;

		public XRLVet2String_TooSmall()
		{
			ServiceId = XOService.StringService;
			this.Slot.AddService(XOService.StringService);
		}

		protected override string GetServiceName()
		{
			return @"/msgserver/vetstring2.ashx";
		}

		override public bool Execute()
		{
			//TODO:  Which server to target here?  Add new def to Servers.cs?
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr));
		}

		public bool Execute(out XRLVetResponse response)
		{

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr),reqStream);


			response=null;
			if(bRet)
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					response = new XRLVetResponse();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
				else
				{
					System.Console.WriteLine("Vet2String: retval = "+bRet+" XERR="+XErr+" httpStatus="+httpStatus);
				}
			}

			return uRet;
		}

		protected override void ReadResponse(MemoryStream responseStream)
		{
			// override this so base class doesn't throw exception
			// this is really handled by Execute
		}

		public int MaxStringLen
		{
			// from xonline.common.protocol.StringDefs.MAX_STRINGSVR_STRING_LEN = 512;
			get
			{
				return 512;
			}
		}
	}

	public class XRLVetResponse : WireData
	{
		public ushort wNumStrings;
		[XRLPayloadFld(SizeParam="wNumStrings")]
		public uint[] rghrString;
	}
}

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
	/// Summary description for XRLAddString.
	/// </summary>
	public class XRLAddString : XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint dwTitleID;
		public uint dwStringID;   // 0xFFFFFFFF for server-determined ID
		public DateTime dtExpire;
		public ushort wDefLanguage=1;
		//public ushort wExpireMinutes;
		public byte cLangStrings;
		public bool fVetText;
		[XRLPayloadFld(SizeParam="cLangStrings")]
		public LanguageString[] rgLangStrings;

		public XRLAddString()
		{
			ServiceId = XOService.StringService;
			this.Slot.AddService(XOService.StringService);
		}

		protected override string GetServiceName()
		{
			return @"/msgserver/addstring.ashx";
		}


		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr));
		}

		public bool Execute(out XRLAddResponse response)
		{

			MemoryStream reqStream = new MemoryStream( 768 );
			WriteStream( reqStream );

			bool uRet = false;
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr),reqStream);


			response=null;
			if(bRet)
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					response = new XRLAddResponse();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
				else
				{
					System.Console.WriteLine(" AddString: retval = "+bRet+" XERR="+XErr+" httpStatus="+httpStatus);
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

	public class LocaleString : WireData
	{
	        public ushort           wLocaleLen;
	        public ushort           wStringSize;

	        [WireInfo(SizeParam="wLocaleLen")]
	        public string           szLocale;

	        [WireInfo(SizeParam="wStringSize")]
        	public string           szString;
    	}

	public class LanguageString : WireData
	{
		public ushort           wLanguage;
		public ushort           wStringSize;

		[XRLPayloadFld(SizeParam="wStringSize")]
		public string           szString;
	}

	public class XRLAddResponse : WireData
	{
		public uint dwStringID;
	}

	public class XRLAdd2Response : WireData
	{
		public uint             dwStringID;
	    public ushort           wNumStrings;

		[XRLPayloadFld(SizeParam="wNumStrings")]
	    public uint[]           rghrString;
	}

	public class XRLAdd2String : XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint dwTitleID;
		public uint dwStringID;   // 0xFFFFFFFF for server-determined ID
		public DateTime dtExpire;
		public ushort wLocaleLen;
        	public byte cLocaleStrings;
		public bool fVetText;
		[XRLPayloadFld(SizeParam="wLocaleLen")]
	    public string           szDefaultLocale;

        [XRLPayloadFld(SizeParam="cLocaleStrings")]
	    public LocaleString[]   rgLocaleStrings;

		public XRLAdd2String()
		{
			ServiceId = XOService.StringService;
			this.Slot.AddService(XOService.StringService);
		}
		protected override string GetServiceName()
		{
			return "/msgserver/addstring2.ashx";
		}


		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr));
		}

		public bool Execute(out XRLAdd2Response response)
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
					response = new XRLAdd2Response();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
				else
				{
					response = new XRLAdd2Response();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
					throw new UnexpectedTestResultException("Add2String retval = "+bRet+" XERR="+ServerTestFramework.Global.XErrToString(XErr)+" httpStatus="+httpStatus);
				}
			}

			return uRet;
		}

		/*public bool ExecuteTooShort(out XRLAdd2Response response)
		{

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );
			byte[] bytestream = reqStream.ToArray();
			byte[] shortbytestream = new byte[bytestream.GetLength(0)-10];
			for (int i=0; i < bytestream.GetLength(0) - 10; i++)
			{
				shortbytestream[i] = bytestream[i];
			}

			reqStream = new MemoryStream (shortbytestream);

			bool uRet = false;
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr),reqStream);

			response=null;
			if(bRet)
			{
				if( ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0)) || (xAct.XErr == HResult.S_FALSE))
				{
					response = new XRLAdd2Response();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
				else
				{
					response = new XRLAdd2Response();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
					throw new UnexpectedTestResultException("Add2String retval = "+bRet+" XERR="+ServerTestFramework.Global.XErrToString(XErr)+" httpStatus="+httpStatus);
				}
			}

			return uRet;
		}

		public bool ExecuteTooLong(out XRLAdd2Response response)
		{

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );
			byte[] bytestream = reqStream.ToArray();
			byte[] shortbytestream = new byte[bytestream.GetLength(0)+10];
			for (int i=0; i < bytestream.GetLength(0); i++)
			{
				shortbytestream[i] = bytestream[i];
			}

			reqStream = new MemoryStream (shortbytestream);

			bool uRet = false;
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr),reqStream);

			response=null;
			if(bRet)
			{
				if( ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0)) || (xAct.XErr == HResult.S_FALSE))
				{
					response = new XRLAdd2Response();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
				else
				{
					response = new XRLAdd2Response();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
					throw new UnexpectedTestResultException("Add2String retval = "+bRet+" XERR="+ServerTestFramework.Global.XErrToString(XErr)+" httpStatus="+httpStatus);
				}
			}

			return uRet;
		}*/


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

	public class XRLAdd2String_TooLarge : XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint dwTitleID;
		public uint dwStringID;   // 0xFFFFFFFF for server-determined ID
		public DateTime dtExpire;
		public ushort wLocaleLen;
		public byte cLocaleStrings;
		public bool fVetText;
		[XRLPayloadFld(SizeParam="wLocaleLen")]
		public string           szDefaultLocale;

		// Keep wiredata from complaining
		[XRLPayloadFld(SizeParam="wLocaleLen")]
		public LocaleString[]   rgLocaleStrings;
		// added field will make packet too large



		public XRLAdd2String_TooLarge()
		{
			ServiceId = XOService.StringService;
			this.Slot.AddService(XOService.StringService);
		}
		protected override string GetServiceName()
		{
			return "/msgserver/addstring2.ashx";
		}


		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr));
		}

		public bool Execute(out XRLAdd2Response response)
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
					response = new XRLAdd2Response();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
				else
				{
					response = new XRLAdd2Response();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
					throw new UnexpectedTestResultException("Add2String retval = "+bRet+" XERR="+ServerTestFramework.Global.XErrToString(XErr)+" httpStatus="+httpStatus);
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

	public class XRLAdd2String_TooSmall : XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint dwTitleID;
		public uint dwStringID;   // 0xFFFFFFFF for server-determined ID
		public DateTime dtExpire;
		public ushort wLocaleLen;
		public byte cLocaleStrings;
		// removed field will make packet too large
		//public bool fVetText;
		[XRLPayloadFld(SizeParam="wLocaleLen")]
		public string           szDefaultLocale;

		[XRLPayloadFld(SizeParam="cLocaleStrings")]
		public LocaleString[]   rgLocaleStrings;

		public XRLAdd2String_TooSmall()
		{
			ServiceId = XOService.StringService;
			this.Slot.AddService(XOService.StringService);
		}
		protected override string GetServiceName()
		{
			return "/msgserver/addstring2.ashx";
		}


		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr));
		}

		public bool Execute(out XRLAdd2Response response)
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
					response = new XRLAdd2Response();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
				else
				{
					response = new XRLAdd2Response();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
					throw new UnexpectedTestResultException("Add2String retval = "+bRet+" XERR="+ServerTestFramework.Global.XErrToString(XErr)+" httpStatus="+httpStatus);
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
}

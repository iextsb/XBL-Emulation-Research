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
	/// Summary description for XRLGetString.
	/// </summary>
	public class XRLGetString : XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint dwTitleID;
		public ushort wLanguage;
		public ushort wNumStrings;
		[XRLPayloadFld(SizeParam="wNumStrings")]
		public uint[] rgdwStringIDs;

		public XRLGetString()
		{
			ServiceId = XOService.StringService;
			this.Slot.AddService(XOService.StringService);
		}

		protected override string GetServiceName()
		{
			return @"/msgserver/getstring.ashx";
		}


		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr));
		}
		public bool Execute(out XRLGetStringResponse response,int receivetimeout)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			xAct.ReceiveTimeOut=receivetimeout;
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr),reqStream);


			response=null;
			if(bRet)
			{

				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0) )
				{
					response = new XRLGetStringResponse();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
			}

			return uRet;
		}



		public bool Execute(out XRLGetStringResponse response)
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
					response = new XRLGetStringResponse();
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

	public class XRLGet2String : XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint dwTitleID;
		public ushort wNumStrings;
		public ushort wLocaleLen;


	        [XRLPayloadFld(SizeParam="wLocaleLen")]
        	public string           szLocale;

		[XRLPayloadFld(SizeParam="wNumStrings")]
        	public uint[]           rgdwStringIDs;

		public XRLGet2String()
		{
			ServiceId = XOService.StringService;
			this.Slot.AddService(XOService.StringService);
		}

		protected override string GetServiceName()
		{
			return @"/msgserver/getstring2.ashx";
		}


		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr));
		}
		public bool Execute(out XRLGetStringResponse response,int receivetimeout)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			xAct.ReceiveTimeOut=receivetimeout;
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr),reqStream);


			response=null;
			if(bRet)
			{

				if( ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0)) || (xAct.XErr == HResult.S_FALSE))
				{
					response = new XRLGetStringResponse();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
				else
				{
					throw new UnexpectedTestResultException(" GetString: retval = "+bRet+" XERR="+XErr+" httpStatus="+httpStatus);
				}
			}

			return uRet;
		}



		public bool Execute(out XRLGetStringResponse response)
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
					response = new XRLGetStringResponse();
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

	public class XRLGet2String_TooLarge : XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint dwTitleID;
		public ushort wNumStrings;
		public ushort wLocaleLen;


		[XRLPayloadFld(SizeParam="wLocaleLen")]
		public string           szLocale;

		[XRLPayloadFld(SizeParam="wLocaleLen")]
		public uint[]           rgdwStringIDs;

		public XRLGet2String_TooLarge()
		{
			ServiceId = XOService.StringService;
			this.Slot.AddService(XOService.StringService);
		}

		protected override string GetServiceName()
		{
			return @"/msgserver/getstring2.ashx";
		}


		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr));
		}
		public bool Execute(out XRLGetStringResponse response,int receivetimeout)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			xAct.ReceiveTimeOut=receivetimeout;
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr),reqStream);


			response=null;
			if(bRet)
			{

				if( ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0)) || (xAct.XErr == HResult.S_FALSE))
				{
					response = new XRLGetStringResponse();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
				else
				{
					throw new UnexpectedTestResultException(" GetString: retval = "+bRet+" XERR="+XErr+" httpStatus="+httpStatus);
				}
			}

			return uRet;
		}



		public bool Execute(out XRLGetStringResponse response)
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
					response = new XRLGetStringResponse();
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

	public class XRLGet2String_TooSmall : XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint dwTitleID;
		// removed field, makes packet length too short public ushort wNumStrings;
		public ushort wLocaleLen;


		[XRLPayloadFld(SizeParam="wLocaleLen")]
		public string           szLocale;

		[XRLPayloadFld(SizeParam="wLocaleLen")]
		public uint[]           rgdwStringIDs;

		public XRLGet2String_TooSmall()
		{
			ServiceId = XOService.StringService;
			this.Slot.AddService(XOService.StringService);
		}

		protected override string GetServiceName()
		{
			return @"/msgserver/getstring2.ashx";
		}


		override public bool Execute()
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr));
		}
		public bool Execute(out XRLGetStringResponse response,int receivetimeout)
		{
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool uRet = false;
			xAct.ReceiveTimeOut=receivetimeout;
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.stringsvr),reqStream);


			response=null;
			if(bRet)
			{

				if( ((xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == 0)) || (xAct.XErr == HResult.S_FALSE))
				{
					response = new XRLGetStringResponse();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					response.ReadStream( respBuff );

					uRet = true;
				}
				else
				{
					throw new UnexpectedTestResultException(" GetString: retval = "+bRet+" XERR="+XErr+" httpStatus="+httpStatus);
				}
			}

			return uRet;
		}



		public bool Execute(out XRLGetStringResponse response)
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
					response = new XRLGetStringResponse();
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


	public class XRLGetStringResponse : WireData
	{
		public ushort wNumStrings;
		[XRLPayloadFld(SizeParam="wNumStrings")]
		public StringData[] rgStringData;
	}

}

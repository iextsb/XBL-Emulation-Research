using System;
using System.IO;
using System.Net;
using System.Text;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	public class XRLRestoreAccountResponse : XRLPayload
	{
																		public ulong	userPuid=0x0005400000000000;
		[XRLPayloadFld(ArraySize=(int) XOn.XONLINE_KEY_LENGTH)]			public byte []key;
		[XRLPayloadFld(ArraySize=(int) XOn.XONLINE_USERDOMAIN_SIZE)]	public string domain="";
		[XRLPayloadFld(ArraySize=(int) XOn.XONLINE_REALM_NAME_SIZE)]	public string realm="";
	}
	public class XRLRestoreAccountRequest : XRLPayload
	{
		[XRLPayloadFld(IsMPuid=true)] public ulong machinePuid=0;
		public ushort tagLen=0;
		public string tag="";
		public ushort phonePrefixLen=0;
		public string phonePrefix="";
		public ushort phoneNumberLen=0;
		public string phoneNumber="";
		public ushort phoneExtensionLen=0;
		public string phoneExtension="";
		public ushort postalCodeLen=0;
		public string postalCode="";
		public ushort cardHolderLen=0;
		public string cardHolder="";
		public ushort cardNumberLen=0;
		public string cardNumber="";

		public static implicit operator XRLRestoreAccountRequest(Owner owner)
		{
			XRLRestoreAccountRequest newObject=new XRLRestoreAccountRequest();
			newObject.tag=owner.gamertag;
			newObject.phonePrefix=owner.phonePrefix;
			newObject.phoneNumber=owner.phoneNumber;
			newObject.phoneExtension=owner.phoneExtension;
			newObject.postalCode=owner.postalCode;
			newObject.cardHolder=owner.cardHolder;
			newObject.cardNumber=owner.cardNumber;
			return newObject;
		}

		protected override string GetServiceName()
		{
			return "/xuacs/restoreaccount.ashx";
		}

		public ulong Execute(out XRLRestoreAccountResponse Response)
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Response);
		}

		public ulong Execute(LiveServer sServer, out XRLRestoreAccountResponse Response)
		{
			return Execute(sServer.EPDefault, out Response);
		}

		public ulong Execute(IPEndPoint  endPoint, out XRLRestoreAccountResponse Response)
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream(reqStream);

			Response=null;
			bool bRet = InternalExecute(endPoint, reqStream);
			ulong uRet = 0;

			if(bRet)
			{
				if( (httpStatus == HttpStatusCode.OK) && (XErr == 0) )
				{
					Response = new XRLRestoreAccountResponse();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					Response.ReadStream( respBuff );
					uRet = Response.userPuid;
				}
			}

			return uRet;
		}
	}
}

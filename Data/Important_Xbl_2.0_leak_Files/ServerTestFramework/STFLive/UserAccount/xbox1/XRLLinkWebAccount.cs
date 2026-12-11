using System;
using System.Web;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Net;
using ServerTestFramework;
using xonline.common.config;

namespace ServerTestFramework.LiveService.UserAccount
{
	/// <summary>
	/// Summary description for LinkWebAccount.
	/// </summary>
	public class XRLLinkWebAccount : XRLPayload
	{
		public uint credentialType=1;
		public ushort webIdLen;
		public byte[] webId;
		public byte webIdIsOwner=1;
		public ushort gamertagLen;
		public string gamertag;
		public ushort phonePrefixLen;
		public string phonePrefix;
		public ushort phoneNumberLen;
		public string phoneNumber;
		public ushort phoneExtensionLen;
		public string phoneExtension;
		public ushort postalCodeLen;
		public string postalCode;
		public ushort cardHolderLen;
		public string cardHolder;
		public ushort cardNumberLen;
		public string cardNumber;

		protected override string GetServiceName()
		{
			return "/xuacs/linkwebaccount.ashx";
		}

		public bool Execute(out XRLLinkWebAccountResponse Response)
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs_int), out Response);
		}

		public bool Execute(LiveServer sServer, out XRLLinkWebAccountResponse Response)
		{
			// link accounts are done on the datacenter port
			return Execute(sServer.EPBack[0], out Response);
		}

		public bool Execute(IPEndPoint endPoint, out XRLLinkWebAccountResponse Response)
		{
			Response = null;

			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool bRet = InternalExecute(endPoint, reqStream);

			if(bRet)
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == HResult.S_OK))
				{
					Response = new XRLLinkWebAccountResponse();
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					Response.ReadStream( respBuff );
				}
			}
			return bRet;
		}


		public override string GetDumpString()
		{
			return base.GetDumpString () + ", gamertag: " + gamertag;
		}

		 //-----------------------------------------------------
        // WriteToResponse
        //
        //      this overrideable implementation uses reflection
        //      to find any instance fields, and writes
        //      most common types to the response stream in the
        //      order of declaration.
        //
        //      - strings are sent in UTF8.
        //      - DateTime is sent as a SYSTEMTIME struct as
        //      defined by windows.h(?)
        //
        public virtual void WriteToResponse(HttpResponse resp)
        {
            BinaryWriter writer = new BinaryWriter(resp.OutputStream);
            Debug.Assert(resp.ContentEncoding is UTF8Encoding, "Unexpected encoding type!");
            WriteToResponse(writer, (UTF8Encoding)resp.ContentEncoding);
        }

        public virtual void WriteToResponse(BinaryWriter writer, UTF8Encoding enc)
        {
            Type t = this.GetType();

            // Allow the base WireData class to write
            WriteStream(writer);
        }

        public virtual byte[] GetBytes()
        {
            MemoryStream stream = new MemoryStream();
            BinaryWriter writer = new BinaryWriter(stream);

            WriteToResponse(writer, (UTF8Encoding)Encoding.UTF8);
            writer.Flush();

            return stream.ToArray();
        }


	}


	public class XRLLinkWebAccountResponse : WireData
	{
		public ulong UserPuid;
		public ulong OwnerPuid;
	}
}

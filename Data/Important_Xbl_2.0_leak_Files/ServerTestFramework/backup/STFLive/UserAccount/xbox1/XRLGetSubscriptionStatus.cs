using System;
using System.IO;
using System.Net;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.UserAccount
{
	/// <summary>
	/// Summary description for XRLGetSubscriptionStatus.
	/// </summary>
	public class XRLGetSubscriptionStatus : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong userPuid;
		[XRLPayloadFld(IsMPuid=true)]
		public ulong machinePuid;
		[XRLPayloadFld(IsTitleId=true)]
		public uint  titleId=0xfffe0000;
		public uint  serviceId=(uint) XOService.User_Account;
		public uint  languageId=1;

		protected override string GetServiceName()
		{
			return "/xuacs/getsubscriptionstatus.ashx";
		}

		public bool Execute(out XRLGetSubscriptionStatusResponse Head, out XRLGetSubscriptionStatusDetails []Details)
		{
			return Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xuacs), out Head, out Details);
		}

		public bool Execute(LiveServer sServer, out XRLGetSubscriptionStatusResponse Head, out XRLGetSubscriptionStatusDetails []Details)
		{
			return Execute(sServer.EPDefault, out Head, out Details);
		}

		public bool Execute(IPEndPoint endPoint, out XRLGetSubscriptionStatusResponse Head, out XRLGetSubscriptionStatusDetails []Details)
		{
			Head = new XRLGetSubscriptionStatusResponse();
			Details = new XRLGetSubscriptionStatusDetails[1];

			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			bool bRet = InternalExecute(endPoint,reqStream);

			if(bRet)
			{
				if( (xAct.httpStatus == HttpStatusCode.OK) && (xAct.XErr == HResult.S_OK))
				{
					MemoryStream respBuff = new MemoryStream( xAct.ResponseContents );
					Head.ReadStream( respBuff );

					if (Head.renewalOfferId!=0)
						Details = new XRLGetSubscriptionStatusDetails[2];

					for (int i=0; i<Details.Length; i++)
					{
						Details[i] = new XRLGetSubscriptionStatusDetails();
						Details[i].ReadStream( respBuff );
					}
				}
			}
			return bRet;
		}


		public XRLGetSubscriptionStatus()
		{
			//
			// TODO: Add constructor logic here
			//
		}


		static public void Dump(XRLGetSubscriptionStatusResponse response, XRLGetSubscriptionStatusDetails []details)
		{
			Console.WriteLine("    Current offer ID : "+response.currentOfferId.ToString("X"));
			Console.WriteLine("Current offer status : "+response.currentOfferStatus);
			Console.WriteLine("          Start date : "+response.startDate.ToLocalTime());
			Console.WriteLine("            End date : "+response.endDate.ToLocalTime());
			Console.WriteLine("       Next offer ID : "+response.renewalOfferId.ToString("X"));
			Console.WriteLine("   Next offer status : "+response.renewalStatus);
			Console.WriteLine("               Grace : "+response.renewalGracePeriod);
		}
	}

	public class XRLGetSubscriptionStatusResponse : WireData
	{
		public ulong currentOfferId;
		public byte  currentOfferStatus;
		public byte  anniversaryDate;
		public DateTime startDate;
		public DateTime endDate;
		public uint  renewalGracePeriod;
		public byte  renewalStatus;
		public ulong renewalOfferId;

		//
		// + Details object for current offer
		//

		//
		// + Details object for renewal offer if applicable
		//
	}

	public class XRLGetSubscriptionStatusDetails : WireData
	{
		public uint   wholePart;
		public byte   fractionalPart;
		public byte   currencyFormat;
		[WireInfo(ArraySize=3)]
		public string ISOCode;
		public uint   offeringDetails;
	}
}

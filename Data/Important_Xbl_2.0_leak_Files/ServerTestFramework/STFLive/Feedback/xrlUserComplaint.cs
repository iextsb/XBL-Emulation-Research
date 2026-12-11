using System;
using System.IO;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Feedback
{

	public enum PlayerReview : uint

	{
		Prefer = 0,
		AvoidTrashTalk = 1,
		AvoidLanguage = 2,
		AvoidDisruptive = 3,
		AvoidAggressive = 4,
		AvoidUnsporting = 5,
		AvoidDisconnect = 6,
		AvoidUnskilled = 7,
		AvoidTooGood = 8,
		AvoidUnfamiliar = 9,


		// Add new review types here
	}
        
	// 
	// Enumeration of player review types
	//  Maps to ??? in xonline.x
	//
	public enum ComplaintType : uint
	{
		OffensiveGamertag = 0,
		OffensiveMotto = 1,
		OffensiveTextMessage = 2,
		OffensiveVoiceMail = 3,
		OffensiveVoiceChat = 4,
		OffensiveInGame = 5,
		TamperingFeedback = 6,
		TamperingSystem = 7,
		TamperingCheating = 8,
		OffensiveUserContent = 9,
		OffensiveVideoMessage = 10,
		OffensiveVideoChat = 11,
		OffensiveGamerPicture = 12,
		OffensiveInGameVideo = 13,
		OffensivePhotoMessage  = 14,
        OffensiveUrl = 15,
        ChildAbuse = 16,

		// Add new complaint types here
  
	}
        

	/// <summary>
	/// Summary description for xrlUserComplaint.
	/// </summary>
	public class SubmitComplaintRequest : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong   senderPUID;
		public ulong   targetPUID;
		[XRLPayloadFld(IsTitleId=true)]
		public uint    titleID;
		public uint    type;
		public ulong   context;

		[WireInfo(Serialize=false)]
		public Modify Modifyflag = Modify.None;
		public SubmitComplaintRequest()
		{
		}
		
		public SubmitComplaintRequest(ulong spuid, ulong tpuid,uint title, uint ftype,ulong cont)
		{
			senderPUID= spuid;
			targetPUID=tpuid;
			titleID=title;
			type=ftype;
			context=cont;
			ServiceId = XOService.Feedback;

		}
	
		protected override string GetServiceName()
		{
			return "/fbserver/submitcomplaint.ashx";
		}


		public override void ManualPopulateSlot()
		{
			PopulateSlot(ref Slot);

			if(Modifyflag == Modify.Change_Title)
			{
				Slot.titleId+=10;
			}
			else if (Modifyflag == Modify.Change_User)
			{
				Slot.userPuid0+=10;
				Slot.userPuid1+=10;
				Slot.userPuid2+=10;
				Slot.userPuid3+=10;

			}
			ManualSlotSetup=true;
		}

		new public Response Execute()
		{
			// Prepare request 
			MemoryStream reqStream = new MemoryStream( 512 );
			this.WriteStream(reqStream);

			if(Modifyflag != Modify.None )
				ManualPopulateSlot();
				
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.fbserver),reqStream);
			// create a streem here and then read all data;
			Response Resp = new Response();
			Resp.Xerr=xAct.XErr;
			return Resp;
		}
	}


	public class Response
	{
		public uint Xerr=0;
	}

	public class InvalidFBRequest : XRLPayload
	{
		int _bytestosend=0;
		string _url=null;

		public InvalidFBRequest(int bytestosend,string url)
		{
			_bytestosend=bytestosend;
			_url=url;
		}
		
		protected override string GetServiceName()
		{
			return _url;
		}
		
		

		new public uint Execute()
		{
			// Prepare request 
			MemoryStream reqStream = new MemoryStream( 512 );
			byte[] buffer = new byte[_bytestosend];
			Random rand = new Random();
			rand.NextBytes(buffer);
			BinaryWriter writer = new  BinaryWriter(reqStream);
			writer.Write(buffer);
				
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.fbserver),reqStream);
			return this.XErr;
		}


	}

}

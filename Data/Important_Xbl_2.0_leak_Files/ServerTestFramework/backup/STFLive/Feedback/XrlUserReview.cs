using System;
using System.Net;
using System.Text;
using System.IO;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Feedback
{
	public enum Modify
	{
		None			=0,
		Change_User		=1,
		Change_Title	=2,
	}

	/// <summary>
	/// Summary description for XrlUserReview.
	/// </summary>
	public class SubmitReview : XRLPayload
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
		[XRLPayloadFld(Serialize=false)]
		public IPEndPoint AlternatePresenceDestination=null;

		public SubmitReview()
		{
		}

        public SubmitReview(ulong spuid, ulong tpuid,uint title, uint ftype,ulong cont)
		{
			senderPUID= spuid;
			targetPUID=tpuid;
			titleID=title;
			type=ftype;
			context=cont;
			ServiceId = XOService.Feedback;
		}


		public override byte[] GenerateHttpHeader(IPEndPoint endPoint, MemoryStream reqStream)
		{
			if(AlternatePresenceDestination ==null)
				return base.GenerateHttpHeader(endPoint,reqStream);

			System.Text.ASCIIEncoding AE=new System.Text.ASCIIEncoding();
			string sURL = AE.GetString(base.GenerateHttpHeader(endPoint,reqStream));
			StringBuilder sbURL = new StringBuilder(sURL);
			if (sbURL.Length>=2)
			{
				sbURL.Remove(sbURL.Length-2,2);  //strip last /r/n off
			}

			if (AlternatePresenceDestination != null) 
			{
				sbURL.Append("AlternatePresenceDestination: http://"+AlternatePresenceDestination.Address.ToString()+
					":"+AlternatePresenceDestination.Port.ToString()+"/fbserver/submitreview.ashx\r\n");
			}

			sbURL.Append("\r\n");
			byte[] Header=AE.GetBytes(sbURL.ToString());
			return Header;

		}
		protected override string GetServiceName()
		{
			return "/fbserver/submitreview.ashx";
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

		new public Response Execute(IPEndPoint server)
		{
			// Prepare request 
			MemoryStream reqStream = new MemoryStream( 512 );
			this.WriteStream(reqStream);
				
			if(Modifyflag != Modify.None )
				ManualPopulateSlot();

			bool bRet = InternalExecute(server,reqStream);
			// create a streem here and then read all data;
			Response Resp = new Response();
			Resp.Xerr=xAct.XErr;
			return Resp;
		}
	}

	/*public class EnumerateSentReviews : XRLPayload
	{
		public ulong   senderPUID;
		public uint    page;
		public uint    resultsPerPage;

		protected override string GetServiceName()
		{
			return "/fbserver/enumsentreview.ashx";
		}

		new public EnumerateReviewsReply Execute()
		{
			// Prepare request 
			MemoryStream reqStream = new MemoryStream( 512 );
			this.WriteStream(reqStream);
				
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.fbserver),reqStream);
			// create a streem here and then read all data;
			EnumerateReviewsReply Resp = (EnumerateReviewsReply)new EnumerateReviewsReply().ReadBytes(xAct.ResponseContents);
			return Resp;
		}
	}

	public class EnumerateRecdReviewsRequest : XRLPayload
	{
		public ulong   targetPUID;
		public uint    page;
		public uint    resultsPerPage;

		protected override string GetServiceName()
		{
			return "/fbserver/enumrecdreview.ashx";
		}
		new public EnumerateReviewsReply Execute()
		{
			// Prepare request 
			MemoryStream reqStream = new MemoryStream( 512 );
			this.WriteStream(reqStream);
				
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.fbserver),reqStream);
			// create a streem here and then read all data;
			EnumerateReviewsReply Resp = (EnumerateReviewsReply)new EnumerateReviewsReply().ReadBytes(xAct.ResponseContents);
			return Resp;
		}
	}

	public class PlayerReview : WireData
	{
		public ulong       senderPUID;
		public ulong       targetPUID;
		public uint        titleID;
		public uint        type;
		public ulong       context;
		public DateTime    dtSubmitted;
	}

	public class EnumerateReviewsReply : WireData
	{
		public uint        hr;
		public uint        cReviews;

		[WireInfo(SizeParam="cReviews")]
		public PlayerReview [] reviews;
	}
	
	*/


	public class GetAggregateReviewsRequest : XRLPayload
	{
		public ulong   targetPUID;
		public GetAggregateReviewsRequest()
		{
		}

		public GetAggregateReviewsRequest(ulong user)
		{
			targetPUID = user;
			ServiceId = XOService.Feedback;
		}

		protected override string GetServiceName()
		{
			return "/fbserver/getaggreview.ashx";
		}

		new public GetAggregateReviewsReply Execute()
		{
			// Prepare request 
			MemoryStream reqStream = new MemoryStream( 512 );
			this.WriteStream(reqStream);
				
			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.fbserver),reqStream);
			// create a streem here and then read all data;
			GetAggregateReviewsReply Resp = (GetAggregateReviewsReply)new GetAggregateReviewsReply().ReadBytes(xAct.ResponseContents);
			return Resp;
		}
	}

	public class AggregateReview : WireData
	{
		public ulong       targetPUID;
		public uint        count;
		public uint        type;
	}

	public class GetAggregateReviewsReply : WireData
	{
		public uint        hr;
		public uint        cReviews;
		[WireInfo(SizeParam="cReviews")]
		public AggregateReview [] aggReviews;
	}


}

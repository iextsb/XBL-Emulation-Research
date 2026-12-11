using System;
using System.IO;
using System.Net;
using System.Text;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Stats;
using xonline.common.config;
using  ServerTestFramework.LiveService.Presence;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Stats
{
	/// <summary>
	///
	/// </summary>
	public class XRLResetUser:XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint	titleId=10;
		[XRLPayloadFld(IsUPuid=true)]
		public ulong userPuid= 0;
		public uint LBType=0;

		public XRLResetUser(uint title,ulong user,uint lbtype)
		{
			titleId = title;
			userPuid = user;
			LBType = lbtype;
			ServiceId=XOService.Stats;
		}

		protected override string GetServiceName()
		{
			return "/xstats/xstatsreset.ashx";
		}

		public new XRLResponse Execute()
		{
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );

			WriteStream(reqStream);

			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);

			XRLResponse resp = new XRLResponse(XErr);
			return resp;


		}

		public override void ManualPopulateSlot()
		{
			PopulateSlot(ref Slot);
			ManualSlotSetup=true;
		}


        //public XRLResponse Execute(TeamTickets ticket)
        //{
        //    // Prepare request
        //    MemoryStream reqStream = new MemoryStream( 512 );

        //    WriteStream(reqStream);
        //    ticket.WriteStream(reqStream);

        //    ManualPopulateSlot();
        //    if(ticket.list.tickets.Length>=1)
        //        Slot.userPuid0=ticket.list.tickets[0].userID;

        //    bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);
        //    XRLResponse resp = new XRLResponse(XErr);
        //    return resp;


        //}

		public XRLResponse Execute(bool shotmessage,bool longmessage,bool NoAuth)
		{
			ulong i=59843243980;
			// Prepare request
			MemoryStream reqStream = new MemoryStream( 512 );
			BinaryWriter bwriter = new BinaryWriter(reqStream);

			if(shotmessage)
			{
				bwriter.Write(titleId);
				bwriter.Write(userPuid);
				bwriter.Write((short)LBType);

			}
			else if(longmessage)
			{
				WriteStream(reqStream);
				bwriter.Write(i);

			}
			else if(NoAuth)
			{
				WriteStream(reqStream);
				ManualSlotSetup=true;
			}



			bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.xstatsfd),reqStream);

			XRLResponse resp = new XRLResponse(XErr);
			return resp;


		}
	}
}

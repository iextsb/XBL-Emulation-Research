// PNMsgDeadSG.cs
//
//	Dead SG Message
//

using System;
using ServerTestFramework;

namespace ServerTestFramework.LiveService.PresNotiCommon
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Inform the servers that the given SG just went offline, so any users who were on 
	/// this SG should be considered offline also.  
	/// </summary>
	public class PNMsgDeadSG : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		public PNMsgDeadSG() 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.None;
			AuthMethod  = FDAuth.None;
			ServiceOnFD = FDService.None;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_DEAD_SG;
			Msg.Hdr.SeqNum  = PresSeqNum;
			Msg.Hdr.MsgLen = 0;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = 0;
			Msg.Hdr.Sgaddr.SpiSg  = 0;
			Msg.Hdr.Sgaddr.XboxID = 0;

			Msg.Data = new PNDeadSGMsgData();
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Dead SG request
	/// </summary>
	public class PNDeadSGMsgData : PNMsgData
	{
	}
}
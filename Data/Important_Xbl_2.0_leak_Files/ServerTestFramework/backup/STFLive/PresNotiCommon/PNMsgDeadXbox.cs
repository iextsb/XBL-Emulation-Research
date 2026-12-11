// PNMsgDeadXbox.cs
//
//	Presence or Notification Dead Xbox Message
//

using System;
using ServerTestFramework;

namespace ServerTestFramework.LiveService.PresNotiCommon
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Inform the servers that the given XBox just went offline. Any users who were on this 
	/// XBox should be considered offline also. Notification will consider items pertaining 
	/// to this address no longer relevant and delete them.
	/// Format is the same for both Presence and Notification
	/// </summary>
	public class PNMsgDeadXbox : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="xbox">Xbox going offiline</param>
		/// <param name="service">Presence or Notificaion</param>
		public PNMsgDeadXbox( PNXbox xbox ) 
		{
            SentFrom    = Requestor.Client;
            PortOnFD    = FDPort.PresNoti_DC;
			AuthMethod  = FDAuth.SGMsg;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_DEAD_XBOX;
			Msg.Hdr.SeqNum  = PresSeqNum;
			Msg.Hdr.MsgLen = 0;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = xbox.XboxId;

			Msg.Data = new PNDeadXboxMsgData();
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Dead Xbox request
	/// </summary>
	public class PNDeadXboxMsgData : PNMsgData
	{
	}
}

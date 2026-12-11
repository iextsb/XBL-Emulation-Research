// PMsgState.cs
//
//	Presence Set State (TitleData) Message
//

using System;
using ServerTestFramework;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.GI;

namespace ServerTestFramework.LiveService.Presence
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Allows update of title specific data stored by Presence for a particular user similar 
	/// to nickname.  However timing is not immediate or title initiated.  Instead the data 
	/// rides in periodic SG heatbeat messages.
	/// </summary>
	public class PMsgState : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User who's state data is being updated</param>
		public PMsgState( PNUser user ) 
		{
			SentFrom    = Requestor.Client;
			PortOnFD    = FDPort.PresNoti_DC;
			AuthMethod  = FDAuth.None;
			ServiceOnFD = FDService.Presence;

			Msg.Hdr = new PNMsgHdr();
			Msg.Hdr.MsgType = XonPresNoti.PMSG_STATE;
			Msg.Hdr.MsgLen  = 0;
			Msg.Hdr.SeqNum  = PresSeqNum;

			Msg.Hdr.Sgaddr = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg  = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg  = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID = user.Xbox.XboxId;

			PStateMsgData data = new PStateMsgData();
			data.UserID         = user.UserId;
			data.State          = user.State;
			data.MatchSessionID = user.MatchSessionId;
			data.TitleStuff     = user.TitleStuff;
			Msg.Data = data;
		}
	}


	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to State request
	/// </summary>
	public class PStateMsgData : PNMsgData
	{
		public ulong   UserID;
		public uint    State;
		public ulong   MatchSessionID;
		public ushort  TitleStuffLen;
		public byte[]  TitleStuff;
	}


	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Xenon version of state message. This message functions like state, but deprecates the 
	/// rgbTitleStuff member, and replaces it with the Rich Presence related contexts and properties. 
	/// </summary>
	public class PMsgState2 : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User who's state data is being updated</param>
		public PMsgState2( PNUser user ) 
		{
			SentFrom               = Requestor.Client;
			PortOnFD               = FDPort.PresNoti_DC;
			AuthMethod             = FDAuth.None;
			ServiceOnFD            = FDService.Presence;

			Msg.Hdr                = new PNMsgHdr();
			Msg.Hdr.MsgType        = XonPresNoti.PMSG_STATE_2;
			Msg.Hdr.MsgLen         = 0;
			Msg.Hdr.SeqNum         = PresSeqNum;

			Msg.Hdr.Sgaddr         = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg   = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg   = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID  = user.Xbox.XboxId;

			PState2MsgData data    = new PState2MsgData();
			data.UserID            = user.UserId;
			data.State             = user.State;
			data.MatchSessionID    = user.MatchSessionId;
			
			data.TitleID           = user.Xbox.TitleId;
			data.cbRichPresence    = 0;
			data.TitlePresence     = 0;

			data.cProperties       = 0;
			data.cContexts         = 0;
            
			Msg.Data               = data;
		}

	}
	

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to State2 request
	/// </summary>
    public class PState2MsgData : PNMsgData
    {
        public ulong   UserID;
        public uint    State;
        public ulong   MatchSessionID;

        public uint    TitleID;
        public uint    cbRichPresence;     // Count of bytes in RP data

        public uint    TitlePresence;

        public ushort  cContexts;
        public ushort  cProperties;
        
        [WireInfo(SizeParam="cContexts")]
        public GIContext[]      rgContexts;

        [WireInfo(SizeParam="cProperties")]
        public GIProperty[]     rgProps;

        public uint RPSize()
        {
            // sizeof( RichPresence )
            int cb = 8;
        
            // add all the contexts
            cb += cContexts * 8;
            
            // add all the props
            if (cProperties > 0)
            {
                foreach (GIProperty prop in rgProps)
                {
                    cb += prop.Size();
                }
            }

            return (uint)cb;
        }

    }


	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Allows for the retrieval of State data about a user, including the Rich Presence contexts and properties
	/// this message is currently only consumed by the FD in response to a Dequeue or Alive so that 
	/// the Rich Presence string can be created for a user. 
	/// </summary>
	public class PMsgGetState : PNRequestMsg
	{
		//////////////////////////////////////
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="user">User who's state data is being updated</param>
		public PMsgGetState( PNUser user ) 
		{
			SentFrom               = Requestor.Client;
			PortOnFD               = FDPort.PresNoti_DC;
			AuthMethod             = FDAuth.None;
			ServiceOnFD            = FDService.Presence;

			Msg.Hdr                = new PNMsgHdr();
			Msg.Hdr.MsgType        = XonPresNoti.PMSG_GET_STATE;
			Msg.Hdr.MsgLen         = 0;
			Msg.Hdr.SeqNum         = PresSeqNum;

			Msg.Hdr.Sgaddr         = new SGADDR();
			Msg.Hdr.Sgaddr.inaSg   = user.Xbox.IpSg;
			Msg.Hdr.Sgaddr.SpiSg   = user.Xbox.SpiSg;
			Msg.Hdr.Sgaddr.XboxID  = user.Xbox.XboxId;

			PGetStateMsgData data  = new PGetStateMsgData();
			data.UserID            = user.UserId;
            
			Msg.Data               = data;
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Get State request
	/// </summary>
	public class PGetStateMsgData : PNMsgData
	{
		public ulong UserID;
	}
	

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to Get State reply
	/// </summary>
	public class PGetStateReplyMsgData : PNMsgData
	{
		public uint             HR;

        public uint             State;            // See P_STATE_MASK_XXX
        public ulong            MatchSessionID;

        public uint             TitleID;          // Xenon state now conveys title changes
        
        public uint             TitlePresence;
        
        public ushort           cContexts;
        public ushort           cProperties;

        [WireInfo(SizeParam="cContexts")]
        public GIContext[]      rgContexts;

        [WireInfo(SizeParam="cProperties")]
        public GIProperty[]     rgProps;
	}
	
}


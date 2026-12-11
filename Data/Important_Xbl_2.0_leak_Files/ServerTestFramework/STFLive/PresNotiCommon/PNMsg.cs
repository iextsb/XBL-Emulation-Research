// PNMsg.cs
//
//	Common Presence and Notification message classes
//

using System;
using System.IO;
using System.Net;
using System.Text;
using System.Collections;
using ServerTestFramework;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.Notification;

using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.PresNotiCommon
{
	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Unique SG session Identifier
	/// </summary>
	public class SGADDR : WireData
	{
		public uint  inaSg;    // IP address of the SG for the client
		public uint  SpiSg;    // Pseudo-random identifier assigned by the SG
		public ulong XboxID;   // Unique identifier of client machine account
		public uint  Reserved; // Reserved (must be zero)
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Part of Online Socket Library client endpoint desciptors (from winsockx.h)
	/// </summary>
	public class XNADDR : WireData
	{
		public XNADDR() : this( 1, 2, 3, 10, 15 ) {}
		public XNADDR( uint ip, uint oip, ushort oport, byte enet0, byte oid0 )
		{
			ina = ip; inaOnline = oip; wPortOnline = oport; abEnet[0] = enet0; abOnline[0] = oid0; 
		}

		public uint   ina;         // IN_ADDR: IP address (zero if not static/DHCP)
		public uint   inaOnline;   // IN_ADDR: Online IP address (zero if not online)
		public ushort wPortOnline; // Online port
		[WireInfo(ArraySize=6)]  
		public byte[] abEnet = new byte[6];   // Ethernet MAC address
		[WireInfo(ArraySize=20)] 
		public byte[] abOnline = new byte[20]; // Online identification

		///////////////////////////////////////////////////////////////////////
		/// <summary>
		/// Validates given value agaist current state
		/// </summary>
		/// <param name="xnAddr">Test value</param>
		public void Check( XNADDR xnAddr )
		{
			if( ina != xnAddr.ina )
			{
				throw new Exception( "Check XNADDR: ina - Expected "+ina+", Given "+xnAddr.ina );
			}
			if( inaOnline != xnAddr.inaOnline )
			{
				throw new Exception( "Check XNADDR: inaOnline - Expected "+inaOnline+", Given "+xnAddr.inaOnline );
			}
			if( wPortOnline != xnAddr.wPortOnline )
			{
				throw new Exception( "Check XNADDR: wPortOnline - Expected "+wPortOnline+", Given "+xnAddr.wPortOnline );
			}
			if( ! ArrayEx.Compare( abEnet, xnAddr.abEnet ) )
			{
				throw new Exception( "Check XNADDR: abEnet - Expected "+ArrayEx.ToString( abEnet )+", Given "+ArrayEx.ToString( xnAddr.abEnet ) );
			}
			if( ! ArrayEx.Compare( abOnline, xnAddr.abOnline ) )
			{
				throw new Exception( "Check XNADDR: abOnline - Expected "+ArrayEx.ToString( abOnline )+", Given "+ArrayEx.ToString( xnAddr.abOnline ) );
			}
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Part of Online Socket Library client endpoint desciptors (from winsockx.h)
	/// </summary>
	public class XNKID : WireData
	{
		public XNKID() : this( 0xacae1dee ) {}
		public XNKID( ulong ul ) { ab = ul; }
			
		public ulong ab; // byte[8]: xbox to xbox key identifier

		///////////////////////////////////////////////////////////////////////
		/// <summary>
		/// Validates given value agaist current state
		/// </summary>
		/// <param name="xnKID">Test value</param>
		public void Check( XNKID xnKID )
		{
			if( ab != xnKID.ab )
			{
				throw new Exception( "Check XNKID: ab - Expected "+ab+", Given "+xnKID.ab );
			}
		} 
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Part of Online Socket Library client endpoint desciptors (from winsockx.h)
	/// </summary>
	public class XNKEY : WireData
	{
		public XNKEY() : this( 0xcccccccc, 0xeeeeeeee ) {}
		public XNKEY( ulong ul1, ulong ul2 ) { ab1 = ul1; ab2 = ul2; }

		public ulong ab1; // byte[16]: xbox to xbox key exchange key
		public ulong ab2; 

		///////////////////////////////////////////////////////////////////////
		// Check
		//
		public void Check( XNKEY xnKey )
		{
			if( ab1 != xnKey.ab1 )
			{
				throw new Exception( "Check XNKEY: ab1 - Expected "+ab1+", Given "+xnKey.ab1 );
			}
			if( ab2 != xnKey.ab2 )
			{
				throw new Exception( "Check XNKEY: ab2 - Expected "+ab2+", Given "+xnKey.ab2 );
			}
		} 
	} 

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Common header for Pres and Noti messages (BASE_MSG_HEADER)
	/// </summary>
	public class PNMsgHdr : WireData
	{
		public uint   MsgType; // Unique Msg ID: PMSG_xxx, QMSG_xxx, or MSGTYPE_ACK
		public uint   MsgLen;  // Amount of data in message following this header
		public uint   SeqNum;  // Distinguishes individual messages within a session (incremented by client)
		public SGADDR Sgaddr;  // Unique session identifier (Set up by SG when client connects)
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Base class for specific Pres and Noti message data.
	/// </summary>
	public abstract class PNMsgData : WireData
	{
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Common wrapper for commom Presence and notication message header and custom data.
	/// (Duplicates Read and Write stream semantics without derivation or specific
	/// overloading becuse the Wiredata constructor did not like some of the stuff
	/// that needed to be ddone here. The PresNoti protocol is not very stream friendly.)
	/// </summary>
	public class PNMsg
	{
		public PNMsgHdr  Hdr  = null;
		public PNMsgData Data = null;

		//////////////////////////////////////
		/// <summary>
		/// Loads known Pres and Noit reply messaages from a data stream.
		/// </summary>
		/// <param name="stream">Reply message data stream</param>
		public void ReadStream( Stream stream )
		{
			// Get header from stream
			Hdr = new PNMsgHdr();
			Hdr.ReadStream( stream );
			
			// Get rest of data from stream
			byte[] data = new byte[ Hdr.MsgLen ];
			stream.Read( data, 0, data.Length );
			
			// Load specific message data
			switch( Hdr.MsgType )
			{
				case XonPresNoti.PMSG_ALIVE_REPLY:
					Data = new PAliveReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.QMSG_LIST_REPLY:
					Data = new QDequeueReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_WEB_FRIENDS_REPLY:
					Data = new PWebFriendReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_WEB_ALIVE_REPLY:
					Data = new PWebAliveReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_PEER_SESSION_REPLY:
					Data = new PPeerSessionReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.MSGTYPE_ACK:
					Data = new PNBaseAckReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.QMSG_ENUM_MESSAGES_REPLY:
					Data = new QEnumMsgsReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.QMSG_ENUM_MESSAGES_2_REPLY:
					Data = new QEnumMsgs2ReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.QMSG_MESSAGE_SUMMARY_REPLY:
					Data = new QSummaryReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.QMSG_MESSAGE_SUMMARY_2_REPLY:
					Data = new QSummary2ReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.QMSG_MESSAGE_DETAILS_REPLY:
					Data = new QDetailsReplyMsgData();
					Data.ReadBytes( data );
					break;
				
				case XonPresNoti.QMSG_DELETE_MESSAGE_REPLY:
					Data = new QDeleteMsgReplyMsgData();
					Data.ReadBytes( data );
					break;
				
				case XonPresNoti.QMSG_SEND_MESSAGE_REPLY:
					Data = new QSendMsgReplyMsgData();
					Data.ReadBytes( data );
					break;
				
				case XonPresNoti.QMSG_REVOKE_MESSAGE_REPLY:
					Data = new QRevokeMsgReplyMsgData();
					Data.ReadBytes( data );
					break;
				
				case XonPresNoti.QMSG_DELETE_TITLE_REPLY:
					Data = new QDeleteTitleReplyMsgData();
					Data.ReadBytes( data );
					break;
				
				case XonPresNoti.QMSG_ENUM_TITLES_REPLY:
					Data = new QEnumTitlesReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.QMSG_MESSAGE_FLAGS_REPLY:
					Data = new QFlagsReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.QMSG_ENUM_SYSTEM_MESSAGES_REPLY:
					Data = new QEnumSystemMsgsReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.QMSG_SYSTEM_MESSAGE_DETAILS_REPLY:
					Data = new QSystemDetailsReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.QMSG_DELETE_SYSTEM_MESSAGE_REPLY:
					Data = new QDeleteSystemMsgReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.QMSG_SEND_SYSTEM_MESSAGE_REPLY:
					Data = new QSendSystemMsgReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_PEER_SUBSCRIBE_REPLY:
					Data = new PPeerSubscribeReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_PEER_UNSUBSCRIBE_REPLY:
					Data = new PPeerUnsubscribeReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_GET_STATE_REPLY:
					Data = new PGetStateReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_IS_AFFILIATE_REPLY:
					Data = new PIsAffiliateReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_QUERY_AFFILIATES_REPLY:
					Data = new PQueryAffiliatesReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_PRESENCE_INFO_REPLY:
					Data = new PPresenceInfoReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_FIND_USER_REPLY:
					Data = new PFindUserReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_CHECK_TITLE_MESSAGES_REPLY:
					Data = new PCheckTitleMessagesReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_LOGON_CHECK_REPLY:
					Data = new PLogonCheckReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_FIND_USERS_REPLY:
					Data = new PFindUsersReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_PEER_SUBSCRIBE_EX_REPLY:
					Data = new PPeerSubscribeExReplyMsgData();
					Data.ReadBytes( data );
					break;

				case XonPresNoti.PMSG_GET_FRIENDS_LIST_REPLY:
					Data = new PGetFriendsListReplyMsgData();
					Data.ReadBytes( data );
					break;
                case XonPresNoti.PMSG_GET_FRIENDS_LIMITED_PRESENCE_REPLY:
                    Data = new PFriendsLimitedPresenceReplyMsgData();
                    Data.ReadBytes(data);
                    break;
                case XonPresNoti.PMSG_GET_FRIENDS_NO_PRESENCE_REPLY:
                    Data = new PFriendsNoPresenceReplyMsgData();
                    Data.ReadBytes(data);
                    break;

				default:
					throw new Exception( "PN reply message type unknown" );
			}
		}

		//////////////////////////////////////
		/// <summary>
		/// Serializes Pres and Noti request messages to a data stream.
		/// </summary>
		/// <param name="stream">Request message data stream</param>
		public void WriteStream( Stream stream )
		{
			// Write Msg Data to intermediate stream
			MemoryStream DataStream = new MemoryStream();
			Data.WriteStream( DataStream );

			// Set Msg Data length
			Hdr.MsgLen = (uint)DataStream.Length;
			
			// Write header and data
			Hdr.WriteStream( stream );
			DataStream.WriteTo( stream );
		}
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Message data specific to the common Base Ack Reply
	/// </summary>
	public class PNBaseAckReplyMsgData : PNMsgData
	{
		public uint  AckMsgType; // MsgType of message being acknowledged
		public uint  AckSeqNum;  // SeqNum of message being acknowledged
		public ulong AckUserID;
		public uint  HRAck;
	}

	////////////////////////////////////////////////////////////////////////////////////
	/// <summary>
	/// Combines Msg data with properties needed to process requests
	/// </summary>
	public abstract class PNRequestMsg
	{
        // Unique ascending message sequnece number
        public static uint PresSeqNum
        {
            get { return (uint)System.Threading.Interlocked.Increment(ref _SeqNum); }
        }
        private static int _SeqNum = 0;

		public PNMsg Msg = new PNMsg();

		//////////////////////////////////////
		/// <summary>
		/// Source of request
		/// </summary>
		public enum Requestor { Client, PresInh }
		public Requestor SentFrom = Requestor.Client;

		//////////////////////////////////////
		/// <summary>
		/// FD Port to use when sending to FD 
		/// </summary>
		public enum FDPort { None, PresNoti, Teams, Messaging, PresNoti_DC, Teams_DC, Messaging_DC }
		public FDPort PortOnFD = FDPort.None;

		public enum SenderPlatformType { Default, Web, Mobile }
		public SenderPlatformType SenderPlatform = SenderPlatformType.Default;
		//////////////////////////////////////
		/// <summary>
		/// Auth Method to use when sending to FD
		/// </summary>
		public enum FDAuth { None, SGMsg, HttpHdr };
		public FDAuth AuthMethod = FDAuth.None;

		//////////////////////////////////////
		/// <summary>
		/// Service Url used to create http header
		/// </summary>
		public string ServiceUrl 
		{
			get{ return serviceUrl; }
			set
			{
				if( serviceUrl != value )
				{
					serviceUrl = value;
				}
			}
		}
		private string serviceUrl = "";

		//////////////////////////////////////
		/// <summary>
		/// Service User agent used in http header
		/// </summary>
		public string ServiceUA
		{
			get{ return serviceUA; }
			set
			{
				if( serviceUA != value )
				{
					serviceUA = value;
				}
			}
		}
		private string serviceUA  = "";

		//////////////////////////////////////
		/// <summary>
		/// FD Service to request, Loads Url, service ID, and UA (based on service ID)
		/// </summary>
		public enum FDService {	None, Presence, Notification, Messaging, Teams }
		public FDService ServiceOnFD
		{
			set
			{ 
				switch( value )
				{
					case FDService.Presence:
						ServiceId  = (byte)XOService.PresNotification;
						ServiceUrl = XonPresNoti.PRESENCE_URL;
						ServiceUA  = 
							ServiceId.ToString( "x" )+"/"+
							XonPresNoti.PresServ_VER_MAJOR+"."+
							XonPresNoti.PresServ_VER_MINOR.ToString("00");
						break;
					case FDService.Notification:
						ServiceId  = (byte)XOService.PresNotification;
						ServiceUrl = XonPresNoti.NOIFICATION_URL;
						ServiceUA  = 
							ServiceId.ToString( "x" )+"/"+
							XonPresNoti.PresServ_VER_MAJOR+"."+
							XonPresNoti.PresServ_VER_MINOR;
						break;
					case FDService.Teams:
						ServiceId  = (byte)XOService.Teams;
						ServiceUrl = XonPresNoti.TEAMS_URL;
						ServiceUA  = 
							ServiceId.ToString( "x" )+"/"+
							XonPresNoti.TeamServ_VER_MAJOR+"."+
							XonPresNoti.TeamServ_VER_MINOR;
						break;
					case FDService.Messaging:
						ServiceId  = (byte)XOService.MessagingService;
						ServiceUrl = XonPresNoti.MESSAGING_URL;
						ServiceUA  = 
							ServiceId.ToString( "x" )+"/"+
							XonPresNoti.MessServ_VER_MAJOR+"."+
							XonPresNoti.MessServ_VER_MINOR;
						break;
					case FDService.None:
					default:
						ServiceId  = (byte)XOService.InvalidService;
						ServiceUrl = "";
						ServiceUA  = "";
						break;
				}
			}
		}
		private byte ServiceId = 0;

		/// <summary>
		/// Makes an Http Header for this request, using cached version of everything
		/// but content length and auth data if the auth is HttpHdr.  If there is no 
		/// builder cached a new one is made based on current FD Service 
		/// </summary>
		/// <param name="lContentLength">Length of post data</param>
		/// <returns>hhtp header for FD request</returns>
        public byte[] GetFDHttpHdr(ref CSGInfo slot, long lContentLength)
		{
            ushort clientVersion = slot.wBuildNumber;
			StringBuilder sb = new StringBuilder(256);
				
			sb.Append( "POST " );
			sb.Append( ServiceUrl );
			sb.Append( " HTTP/1.0\r\n" );

			sb.Append("Connection: Close\r\n");

			sb.Append( "User-Agent: "+ServiceUA );
			if( clientVersion != 0 )
			{
				sb.Append( "."+clientVersion );
			}
			sb.Append( "\r\n" );

			sb.Append( "Content-Type: xon/" );
			sb.Append( ServiceId.ToString( "x" ) );
			sb.Append( "\r\n");
			
			sb.Append( "Content-Length: " );
			sb.Append( lContentLength );
			sb.Append( "\r\n");

			if (this.SenderPlatform == SenderPlatformType.Web || this.SenderPlatform == SenderPlatformType.Mobile)
			{
			    sb.Append(XHttpHdr.XPLT + ":");
			    sb.Append(XOn.XPLT_INTERNAL_LIVEN.ToString());
			    sb.Append("\r\n");
			}

			if (this.SenderPlatform == SenderPlatformType.Mobile)
			{
			    sb.Append(XHttpHdr.XPLT_I + ":");
			    sb.Append(XOn.XPLT_MOBILE.ToString());
			    sb.Append("\r\n");
			}
			if( AuthMethod == FDAuth.HttpHdr )
			{
				HTTPAuthData authData = new HTTPAuthData(0, 0, 0, slot.userPuid0, slot.titleId, ServiceId, 0);

				// Setup additional properties
				authData.wLanguageID = slot.languageID;
				authData.dwAuthDataFlags = slot.authDataFlags;

				// Populate user slot info
				authData.xUsers[0].qwUserID = slot.userPuid0;
				authData.xUsers[1].qwUserID = slot.userPuid1;
				authData.xUsers[2].qwUserID = slot.userPuid2;
				authData.xUsers[3].qwUserID = slot.userPuid3;

				authData.xUsers[0].dwUserFlags = slot.userFlag0;
				authData.xUsers[1].dwUserFlags = slot.userFlag1;
				authData.xUsers[2].dwUserFlags = slot.userFlag2;
				authData.xUsers[3].dwUserFlags = slot.userFlag3;

				sb.Append(HTTPAuthData.HTTP_HEADER_AUTH_DATA);
				sb.Append(": ");
				sb.Append(authData.GetBase64EncodedString());
				sb.Append("\r\n");
			}
				
			sb.Append( "\r\n");

			System.Text.ASCIIEncoding asciEncoder = new System.Text.ASCIIEncoding();
			return asciEncoder.GetBytes( sb.ToString() );
		}

        //////////////////////////////////////
        /// <summary>
        /// Send request to PN front door, not expecting a reply.
        /// </summary>
        public void TransactFD()
        {
            PNMsg Reply;
            uint xDelay;
            TransactFD(out Reply, out xDelay);
            if (Reply.Hdr != null)
            {
                throw new Exception("Transact FD got reply contents when none was expected");
            }
        }

        //////////////////////////////////////
        /// <summary>
        /// Send request to PN front door, not expecting a reply.
        /// </summary>
        /// <param name="xDelay">XDelay in response Hdr</param>
        public void TransactFD(out uint xDelay)
        {
            PNMsg Reply;
            TransactFD(out Reply, out xDelay);
            if (Reply.Hdr != null)
            {
                throw new Exception("Transact FD got reply contents when none was expected");
            }
        }

        //////////////////////////////////////
        /// <summary>
        /// Send request to PN front door, with a reply expected.
        /// </summary>
        /// <param name="reply">Response contents as PNMsg</param>
        public void TransactFD(out PNMsg reply)
        {
            uint xDelay;
            TransactFD(out reply, out xDelay);
        }

        //////////////////////////////////////
        /// <summary>
        /// Send request to PN front door, with a reply expected.
        /// </summary>
        /// <param name="reply">Response contents as PNMsg</param>
        /// <param name="xDelay">XDelay in response Hdr</param>
        public void TransactFD(out PNMsg reply, out uint xDelay)
        {
            // Setup SG Auth if needed
            CSGInfo slot = new CSGInfo();

            // If we have some mappable SGAUTH and we are requesting a valid auth
            // method load the slot from the FakeSG
            if (AuthMethod != PNRequestMsg.FDAuth.None
                    && 0 != Msg.Hdr.Sgaddr.XboxID)
            {
                GlobalFakeSG.FakeSG.LoadSlot(ref slot, Msg.Hdr.Sgaddr.XboxID);
            }

            TransactFD(ref slot, out reply, out xDelay);
        }

        //////////////////////////////////////
        /// <summary>
        /// Send request to PN front door, with a reply expected.
        /// </summary>
        /// <param name="slot">Customized SGInfo</param>
        /// <param name="reply">Response contents as PNMsg</param>
        /// <param name="xDelay">XDelay in response Hdr</param>
        private void TransactFD(ref CSGInfo slot, out PNMsg reply, out uint xDelay)
        {
            // Web messages should have sgignore set on the message so they
            // don't fail the CheckSgAddr() on INH
            if (PNRequestMsg.FDAuth.HttpHdr == AuthMethod)
            {
                Msg.Hdr.Sgaddr.inaSg = 0;
                Msg.Hdr.Sgaddr.SpiSg = 0;
                Msg.Hdr.Sgaddr.XboxID = 0;
                Msg.Hdr.Sgaddr.Reserved = 0;
            }

            // Write request message to memory stream
            MemoryStream stream = new MemoryStream();
            Msg.WriteStream(stream);

            // Build Http Header
            byte[] httpHdr = GetFDHttpHdr(ref slot, stream.Length);

            // Whether to use HTTP auth
            bool fUseHttpAuth = false;

            // Setup FD tranaction
            FDTransaction fd = new FDTransaction();
            switch (PortOnFD)
            {
                case PNRequestMsg.FDPort.PresNoti:
                    fd.endPoint = Global.XEnv.GetVirtualInterface(VirtualInterface.xpnfd_presence);
                    break;
                case PNRequestMsg.FDPort.Teams:
                    fd.endPoint = Global.XEnv.GetVirtualInterface(VirtualInterface.xpnfd_teams);
                    break;
                case PNRequestMsg.FDPort.Messaging:
                    fd.endPoint = Global.XEnv.GetVirtualInterface(VirtualInterface.xpnfd_messaging);
                    break;
                case PNRequestMsg.FDPort.PresNoti_DC:
                    fd.endPoint = Global.XEnv.GetVirtualInterface(VirtualInterface.xpnfd_presence_int);
                    fUseHttpAuth = true;
                    break;
                case PNRequestMsg.FDPort.Teams_DC:
                    fd.endPoint = Global.XEnv.GetVirtualInterface(VirtualInterface.xpnfd_teams_int);
                    fUseHttpAuth = true;
                    break;
                case PNRequestMsg.FDPort.Messaging_DC:
                    fd.endPoint = Global.XEnv.GetVirtualInterface(VirtualInterface.xpnfd_messaging_int);
                    fUseHttpAuth = true;
                    break;
                case PNRequestMsg.FDPort.None:
                default:
                    throw new Exception("Transact FD doesn't know what port to talk to.");
            }

            // Do FD transaction
            fd.Execute(httpHdr, stream, ref slot, fUseHttpAuth);
            xDelay = fd.XDelay;

            // Check results and reply
            reply = new PNMsg();
            switch (fd.httpStatus)
            {
                case HttpStatusCode.OK:
                    if (fd.ResponseContents.Length > 0)
                    {
                        MemoryStream inStream = new MemoryStream(fd.ResponseContents);
                        reply.ReadStream(inStream);
                    }
                    break;

                case HttpStatusCode.InternalServerError:
                    throw new XErrException(fd.XErr, "Transact FD failed with X-Err: 0x" + fd.XErr.ToString("X8") + ", " + Global.XErrToString(fd.XErr));
                default:
                    throw new HttpStatusCodeException(fd.httpStatus, "Transact FD Failed with server: " + fd.endPoint.ToString() + ", status Code: " + fd.httpStatus);
            }
        }
	}
}


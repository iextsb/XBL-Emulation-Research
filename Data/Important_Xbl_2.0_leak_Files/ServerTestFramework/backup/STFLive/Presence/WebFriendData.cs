// WebFriends.cs
//
//	Common container for web data from cache or FD
//

using System;
using System.Threading;
using ServerTestFramework;
using ServerTestFramework.Web;
using ServerTestFramework.Web.Presence;
using ServerTestFramework.LiveService.PresNotiCommon;

namespace ServerTestFramework.LiveService.Presence
{
	//////////////////////////////////////
	// Web Friend List
	//	Wrapper for a user's friend list info from web cache or FD
	//
	public class WebFriendData
	{
		// Source of friend data 
		public enum From { None, Widget, FD };
		public From Source = From.None;
		
		// Web Cache Friend Data (Source = Widget)
		private FriendsInfo _fi = null ;
		private uint        _validSec = 0;

		// Frond Door Friend Data (Source = FD)
		private PWebFriendReplyMsgData _replyData = null;

		//////////////////////////////////////
		// Entry 
		//	Wrapper for individual list entries
		//
		public class Entry
		{
			private From Source       = From.None;
			private OnlineFriend  _of = null;
			private WebFriend     _wf = null; 

			public Entry( OnlineFriend of )	{ Source = From.Widget; _of = of; }
			public Entry( WebFriend wf    ) { Source = From.FD;     _wf = wf; }

			public uint TitleId
			{
				get
				{
					uint titleId = 0;
					switch( Source )
					{
						case From.Widget: 
							titleId = _of.T; break;
						case From.FD:     
							titleId = _wf.TitleID; break;
						case From.None:
							throw new UnexpectedTestResultException( "WebFriendData Emtry not ready" );
					}
					return titleId;
				}
			}
			
			public uint State
			{
				get
				{
					uint state = 0;
					switch( Source )
					{
						case From.Widget: 
							state = _of.S; break;
						case From.FD:     
							state = _wf.OnlineState; break;
						case From.None:
							throw new UnexpectedTestResultException( "WebFriendData Emtry not ready" );
					}
					return state;
				}
			}
		
			public byte[] TitleInfo
			{
				get
				{
					byte[] titleInfo = {};
					switch( Source )
					{
						case From.Widget: 
							throw new UnexpectedTestResultException( "WebFriendData Emtry, Widget Data does not contain Title Info" );
						case From.FD:     
							titleInfo = _wf.szRichPresence; break;
						case From.None:
							throw new UnexpectedTestResultException( "WebFriendData Emtry not ready" );
					}
					return titleInfo;
				}
			}
		}

		////////////////////////////////////////////////
		// Ctor (from WebCache FriendsInfo)
		//
		public WebFriendData( FriendsInfo fi, uint validSec ) 
		{
			Source    = From.Widget;
			_fi       = fi;
			_validSec = validSec;
		}

		////////////////////////////////////////////////
		// Ctor (from FD Msg reply data)
		//
		public WebFriendData( PWebFriendReplyMsgData replyData )
		{
			Source     = From.FD;
			_replyData = replyData;
		}

		////////////////////////////////////////////////
		// Count Properties
		//
		public byte Count
		{
			get
			{
				byte count = 0;
				switch( Source )
				{
					case From.Widget: 
						count = (byte)( _fi.OfflineFriends.Length + _fi.OnlineFriends.Length ); break;
					case From.FD:     
						count = (byte)( _replyData.cdwFriends); break;
					case From.None:
						throw new UnexpectedTestResultException( "WebFriend Data not ready" );
				}
				return count;
			}
		}

		////////////////////////////////////////////////
		// Check Count
		//
		public void CheckCount( byte online, byte offline )
		{
			if( (online + offline) != Count)
			{
				string msg = 
					"Web Friend Data Validation Error - "+
					"Expected on+off: "+online+"+"+offline+
					" Not equal to "+Count;
				throw new UnexpectedTestResultException( msg );
			}
		}

		////////////////////////////////////////////////
		// Valid Sec Property
		//
		public uint ValidSec 
		{
			get
			{ 
				switch( Source )
				{
					case From.Widget: 
						break;
					case From.FD:     
						throw new UnexpectedTestResultException( "Valid Sec not in FD Data" );
					case From.None:
						throw new UnexpectedTestResultException( "WebFriend Data not ready" );
				}
				return _validSec;
			}
		}
		

		////////////////////////////////////////////////
		// HR Property
		//
		public uint HR 
		{
			get
			{ 
				switch( Source )
				{
					case From.Widget: 
						throw new UnexpectedTestResultException( "HR not in Web Cache Data" );
					case From.FD:     
						break;
					case From.None:
						throw new UnexpectedTestResultException( "WebFriend Data not ready" );
				}
				return _replyData.HR;
			}
		}


		////////////////////////////////////////////////
		// Check HR
		//
		public void CheckHR( uint hr )
		{
			if( hr != HR )
			{
				string msg = 
					"Web Friend Data Validation Error - "+
					"Expected HR: "+hr+
					" Not "+HR;
				throw new UnexpectedTestResultException( msg );
			}
		}


		////////////////////////////////////////////////
		// List Version Property
		//
		public uint ListVersion 
		{
			get
			{ 
				switch( Source )
				{
					case From.Widget: 
						throw new UnexpectedTestResultException( "List Version not in Cache Data" );
					case From.FD:     
						break;
					case From.None:
						throw new UnexpectedTestResultException( "WebFriend Data not ready" );
				}
				return _replyData.Version;
			}
		}
	

		////////////////////////////////////////////////
		// Title Id (of online user at index)
		//
		public uint TitleId( byte i )
		{
			uint titleId = 0;
			switch( Source )
			{
				case From.Widget: 
					titleId = _fi.OnlineFriends[i].T; break;
				case From.FD:     
					titleId = _replyData.rgFriends[i].TitleID; break;
				case From.None:
					throw new UnexpectedTestResultException( "Web Friend Data not ready" );
			}
			return titleId;
		}

		////////////////////////////////////////////////
		// State (of online user at index)
		//
		public uint State( byte i )
		{
			uint state = 0;
			switch( Source )
			{
				case From.Widget: 
					state = _fi.OnlineFriends[i].S; break;
				case From.FD:     
					state = _replyData.rgFriends[i].OnlineState; break;
				case From.None:
					throw new UnexpectedTestResultException( "Web Friend Data not ready" );
			}
			return state;
		}

		////////////////////////////////////////////////
		// Find Online User
		//
		public bool FindOnlineUser( PNUser user, out Entry friend )
		{
			bool found = false;
			friend     = null;

			if( Source == From.None )
			{
				throw new UnexpectedTestResultException( "Web Friend Data not ready" );
			}
			else if( Source == From.FD )
			{
				for( int i = 0; i < _replyData.cdwFriends; ++i )
				{
					if(user.UserId == _replyData.rgFriends[i].BuddyID)
					{
						friend = new Entry( _replyData.rgFriends[i] );
						found = true;
						break;
					}
				}
			}
			else // Soruce == From.Widget
			{
				for( int i = 0; i < _fi.OnlineFriends.Length; ++i )
				{
					if( user.Name == _fi.OnlineFriends[i].G )
					{
						friend = new Entry( _fi.OnlineFriends[i] );
						found = true;
						break;
					}
				}
			}
			return found;
		}


		////////////////////////////////////////////////
		// Find Offline User
		//
		public bool FindOfflineUser( PNUser user )
		{
			bool found = false;

			if( Source == From.None )
			{
				throw new UnexpectedTestResultException( "Web Friend Data not ready" );
			}
			else if( Source == From.FD )
			{
				for( int i = 0; i < _replyData.cdwFriends; ++i )
				{
					if( user.UserId == _replyData.rgFriends[i].BuddyID)
					{
						found = true;
						break;
					}
				}
			}
			else // Soruce == From.Widget
			{
				for( int i = 0; i < _fi.OfflineFriends.Length; ++i )
				{
					if( user.Name == _fi.OfflineFriends[i].G )
					{
						found = true;
						break;
					}
				}
			}
			return found;
		}


		////////////////////////////////////////////////
		// Check User
		//
		public void CheckUser( PNUser user )
		{
			if( Source == From.None )
				throw new UnexpectedTestResultException( "Web Friend Data not ready" );

			if( user.LoggedOn )
			{
				Entry friend = null;

				if( ! FindOnlineUser( user, out friend ) )
				{
					string msg =
						"Web Friend Data Validation Error - "+
						user.Name+" ("+user.UserId+") "+
						"is not an online friend";
					throw new UnexpectedTestResultException( msg );
				}

				if( friend.State != user.State )
				{
					string msg =
						"Web Friend Data Validation Error - "+
						user.Name+" ("+user.UserId+"): "+
						"User State is "+user.State+" Not "+friend.State;
					throw new UnexpectedTestResultException( msg );
				}

				if( friend.TitleId != user.Xbox.TitleId )
				{
					string msg =
						"Web Friend Data Validation Error - "+
						user.Name+" ("+user.UserId+") "+
						"User Title ID  is "+user.Xbox.TitleId+" Not "+friend.TitleId;
					throw new UnexpectedTestResultException( msg );
				}

				if( (Source == From.FD) && 
					(!ArrayEx.Compare( friend.TitleInfo, user.TitleStuff )) )
				{
					string msg =
						"Web Friend Data Validation Error - "+
						user.Name+" ("+user.UserId+") "+
						"User Title Stuff is "+
						ArrayEx.ToString( user.TitleStuff )+" Not "+
						ArrayEx.ToString( friend.TitleInfo );
					throw new UnexpectedTestResultException( msg );
				}
			}
			else
			{
				if( ! FindOfflineUser( user ) )
				{
					string msg =
						"Web Friend Data Validation Error - "+
						user.Name+" ("+user.UserId+") "+
						"is not an offline friend";
					throw new UnexpectedTestResultException( msg );
				}
			}
		}


		////////////////////////////////////////////////
		// Dump
		//
		public void Dump()
		{
			Console.WriteLine( "Dumping Web Friends:" );
			switch( Source )
			{
				case From.None:
					Console.WriteLine( "\tNot loaded" ); 
					return;
				case From.Widget:
					Console.WriteLine( "\tSource: Web Cache" ); 
					Console.WriteLine( "\tValid Seconds: "+_validSec ); 
					break;
				case From.FD:
					Console.WriteLine( "\tSource: Front Door" ); 
					Console.WriteLine( "\tHR: "+_replyData.HR );
					Console.WriteLine( "\tList Version: "+_replyData.Version );
					break;
			}

			if( Source == From.Widget )
			{
				Console.WriteLine("\tOnline Friends:");
				foreach( OnlineFriend f in _fi.OnlineFriends )
				{
					Console.WriteLine( 
						"\t\t"+f.G+
						" is playing "+f.T+
						" with State "+f.S );
				}
				Console.WriteLine("\tOffline friends:");
				if( Source == From.Widget )
				{
					foreach( OfflineFriend f in _fi.OfflineFriends )
					{
						Console.WriteLine( "\t\t"+f.G );
					}
				}
			}
			else if( Source == From.FD )
			{
    				Console.WriteLine("\tFriends:");
    				foreach( WebFriend w in _replyData.rgFriends)
    				{
    					Console.WriteLine( 
    						"\t\t"+w.BuddyID+
    						" is playing "+w.TitleID+
    						" with State "+w.OnlineState+
    						" and Rich Presence Data "+ArrayEx.ToString( w.szRichPresence) );
    				}
			}
		}
	}
}

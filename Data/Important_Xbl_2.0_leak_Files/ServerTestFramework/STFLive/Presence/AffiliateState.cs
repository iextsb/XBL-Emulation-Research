
using System;
using System.Threading;
using System.Collections;
using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.PresNotiCommon;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Presence
{

	[Flags]
	public enum AffiliateFlags : uint {
		// Actual Affiliate Lists
		Encountered      = 0x00000001, 
		CompletedGame    = 0x00000002,
		PositiveFeedback = 0x00000004,
		NegativeFeedback = 0x00000008,
		AvoidingMe       = 0x00000010,
        Favorites        = 0x00000020,
		// Emulated Affiliate Lists
		Friend           = 0x00010000, 
		Block            = 0x00020000, 
		Mute             = 0x00040000, 
		Any              = 0xffffffff
	}
	
	// Affiliate state tracks affialiation for a given user. This is 
	// a heavy class but intended to be used across tests to do deep validation
	// of affiliation records
	public class AffiliateState
	{
        static uint[] MaxAffiliates = {
            50,    // encountered
            100,    // completed game
            50,    // positive feedback
            50,    // negative feedback
            50,    // avoiding me
            50     // favorites
        };

		//
		// One item indexed into multiple hash tables based on the 
		// loaded or populated Add() calls
		//
		public class AffiliateHashItem
		{
			void ClearMembers()
			{
				User         = null;
				AffiliateId  = 0;
				ListFlags    = 0;
				TitleId      = 0;
				SessionId    = 0;
				DateUpdated  = 0;
				GamerTag     = null;
			}

			public AffiliateHashItem()
			{
				ClearMembers();
			}

			public AffiliateHashItem(PNUser user)
			{
				ClearMembers();
				User = user;
				if(null != User.Xbox)
				{
					TitleId = User.Xbox.TitleId;
				}

				SessionId = User.MatchSessionId;
				GamerTag = User.Name;
				AffiliateId = User.UserId;
			}

			public AffiliateHashItem(PNUser user, QueryAffiliatesReplyData replyData)
			{
				this.User 		= user;
				AffiliateId 	= replyData.qwAffiliateID;
				ListFlags 	    = replyData.dwListFlags;
				TitleId 		= replyData.dwTitleID;
				SessionId 	    = replyData.qwSessionID;
				DateUpdated 	= replyData.mtDateUpdated;
				GamerTag 		= replyData.szGamerTag;
			}

			public PNUser	User;
			public ulong 	AffiliateId;
			public uint 	ListFlags;
			public uint 	TitleId;
			public ulong 	SessionId;
			public uint 	DateUpdated;
			public string 	GamerTag;
		}

		static Report _Report = new Report(typeof(AffiliateState).Name);

		FriendsCommon _FriendsCommon;
		PNUser _Owner;
		Hashtable _Unknown;            // Should not be in any affiliate list
		Hashtable _All;                // All affiliations stored (the master list)
		Hashtable _Encountered;        // Was Encountered
		Hashtable _CompletedGame;      // Was Preferred player
		Hashtable _PositiveFeedback;   // Feedback Server: Positive
		Hashtable _NegativeFeedback;   // Feedback Server: Negative
		//Hashtable _AvoidingMe;         // Feedback Server: Negative (reverse assoc)
        Hashtable _Favorites;          // Favorites List 

		bool _Initialized;
		int _AddPostSleep = 2000;

		//------------------------------------------------------------------------------
		// 
		// Internal methods
		//
		void CheckInitialized()
		{
			if(!_Initialized)
			{
				throw new UnexpectedTestResultException("AffiliatesState was not correctly initialized"); 
			}
		}

		void CheckExists(string tableName, Hashtable table, ulong [] list)
		{
			foreach(ulong puid in list)
			{
				if(!table.Contains(puid))
				{
					throw new UnexpectedTestResultException("User: " + puid.ToString("x") + " not found in table: " + tableName);
				}
			}
		}

		void CheckNotExists(string tableName, Hashtable table, ulong [] list)
		{
			foreach(ulong puid in list)
			{
				if(table.Contains(puid))
				{
					throw new UnexpectedTestResultException("User: " + puid.ToString("x") + " should not not found in table: " + tableName);
				}
			}
		}

		void AddToHash(Hashtable table, PNUser [] list, uint flags, uint titleId, uint MaxEntries)
		{
			foreach(PNUser u in list) 
			{
				// First ensure that the hash item is in the global index, notify
				// the test client if the flags or title ID is changing.
				AffiliateHashItem hashItem = _All[u.UserId] as AffiliateHashItem;
				if(null != hashItem)
				{
					uint preFlags = hashItem.ListFlags;
					uint preTitleId = hashItem.TitleId;

					hashItem.ListFlags |= flags;
					hashItem.TitleId = titleId;

					if(hashItem.ListFlags != preFlags)
					{
						_Report.Debug("AddToHash(): Modifying HashItem[{0:x}].ListFlags: {1:x8}->{2:x8}", 
								u.UserId, preFlags, hashItem.ListFlags);
					}
					if(hashItem.TitleId != preTitleId)
					{
						_Report.Debug("AddToHash(): Modifying HashItem[{0:x}].TitleId: {1:x8}->{2:x8}", 
								u.UserId, preTitleId, hashItem.TitleId);
					}
				}
				else
				{
					hashItem = new AffiliateHashItem(u);
					hashItem.ListFlags = flags;
					hashItem.TitleId = titleId;
                    hashItem.DateUpdated = GetDateUpdated(table);
					_All[u.UserId] = hashItem;
				}

				// Index the new or existing hash item into the request hash table
                if (table.Count == MaxEntries)
                {
                    RemoveOldestFromHash(table, flags);
                }
				table[u.UserId] = hashItem;
			}
		}

        uint GetDateUpdated(Hashtable table)
        {
            if (table.Count == 0)
                return 0;

            AffiliateHashItem hi = null;
            foreach (AffiliateHashItem hashItem in table.Values)
            {
                if (hi == null)
                {
                    hi = hashItem;
                    continue;
                }
                if (hi.DateUpdated < hashItem.DateUpdated)
                {
                    hi = hashItem;
                }
            }
            return hi.DateUpdated + 1;
        }

        void RemoveOldestFromHash(Hashtable table, uint flags)
        {
            if(table.Count == 0)
                return;

            AffiliateHashItem hi = null;
            foreach(AffiliateHashItem hashItem in table.Values)
            {
                if (hi == null)
                {
                    hi = hashItem;
                    continue;
                }
                if (hi.DateUpdated > hashItem.DateUpdated)
                {
                    hi = hashItem;
                }
            }
            RemoveFromHash(table, hi.AffiliateId, flags);
        }

        void RemoveFromHash(Hashtable table, ulong UserId, uint flags)
        {
            AffiliateHashItem hashItem = _All[UserId] as AffiliateHashItem;
            if (null != hashItem)
            {
                uint preFlags = hashItem.ListFlags;
                hashItem.ListFlags &= ~flags;
                _Report.Debug("RemoveFromHash(): HashItem[{0:x}].ListFlags: {1:x8}->{2:x8}",
                        UserId, preFlags, hashItem.ListFlags);
            }
            else
            {
                _Report.Warn("RemoveFromHash() on non-hashed user: {0:x}", UserId);
            }

            table.Remove(UserId);
        }

		void RemoveFromHash(Hashtable table, PNUser[] list, uint flags)
		{
			foreach(PNUser u in list)
			{
                RemoveFromHash(table, u.UserId, flags);
			}
		}


		//------------------------------------------------------------------------------
		//
		// Public methods
		//

		public AffiliateState()
		{
		}

		public AffiliateState(PNUser user)
		{
			Initialize(user);
		}


		public AffiliateState(AffiliateState copyState)
		{
			Initialize(copyState);
		}


		public void Initialize()
		{
			Initialize((PNUser)null);
		}

		public void Initialize(AffiliateState copyState)
		{
			Initialize(copyState._Owner);
		}

		public void Initialize(PNUser owner)
		{
			if(!_Initialized)
			{
				_FriendsCommon = new FriendsCommon();

				if(null == owner)
				{
					_Owner = _FriendsCommon.CreateXenonUser(true);
				}
				else
				{
					_Owner = owner;
				}

				_Unknown = new Hashtable();
				_All = new Hashtable();
				_Encountered = new Hashtable();
				_CompletedGame = new Hashtable();
				_PositiveFeedback = new Hashtable();
				_NegativeFeedback = new Hashtable();
                _Favorites = new Hashtable();
				_Report.Debug("Initialized state Owner Puid: " + _Owner.UserId.ToString("x") + ", TitleId: " + _Owner.Xbox.TitleId);
				_Initialized = true;
			}
		}

		// Clear all of the user hashes and reload them from the actual
		// server supplied data.
		public void Restore()
		{
			// Clear all hashes
			ClearHashTables();

			// Load hashtables
			Load(UInt32.MaxValue, false);
		}

		public void SetAddPostSleep(int millis)
		{
			_AddPostSleep = millis;
		}


		// Compare this state with another state. This would be used for
		// loading state from the query API and populating another state
		// from the Add API and comparing them piece by piece.
		public void Compare(AffiliateState inputState)
		{
			Compare(inputState, (uint)AffiliateFlags.Any);
		}

		public void Compare(AffiliateState inputState, uint flags)
		{
			if(0 != (flags & (uint)AffiliateFlags.Encountered))
			{
				// Compare each item in the hash tables to the input state
				foreach(AffiliateHashItem hashItem in _Encountered.Values)
				{
					if(!inputState._Encountered.Contains(hashItem.AffiliateId))
					{
						throw new UnexpectedTestResultException("The input state does not contain AffiliateId: " + 
								hashItem.AffiliateId.ToString("x") + ", in the encountered players table");
					}
				}
			}

			if(0 != (flags & (uint)AffiliateFlags.CompletedGame))
			{
				foreach(AffiliateHashItem hashItem in _CompletedGame.Values)
				{
					if(!inputState._CompletedGame.Contains(hashItem.AffiliateId))
					{
						throw new UnexpectedTestResultException("The input state does not contain AffiliateId: " + 
								hashItem.AffiliateId.ToString("x") + ", in the CompletedGame players table");
					}
				}
			}

            if (0 != (flags & (uint)AffiliateFlags.Favorites))
            {
                foreach (AffiliateHashItem hashItem in _Favorites.Values)
                {
                    if (!inputState._Favorites.Contains(hashItem.AffiliateId))
                    {
                        throw new UnexpectedTestResultException("The input state does not contain AffiliateId: " +
                                hashItem.AffiliateId.ToString("x") + ", in the Favorite players table");
                    }
                }
            }

			if(0 != (flags & (uint)AffiliateFlags.PositiveFeedback))
			{
				foreach(AffiliateHashItem hashItem in _PositiveFeedback.Values)
				{
					if(!inputState._PositiveFeedback.Contains(hashItem.AffiliateId))
					{
						throw new UnexpectedTestResultException("The input state does not contain AffiliateId: " + 
								hashItem.AffiliateId.ToString("x") + ", in the positive feedback table");
					}

					if(inputState._NegativeFeedback.Contains(hashItem.AffiliateId))
					{
						throw new UnexpectedTestResultException("The input state contains positive AffiliateId: " + 
								hashItem.AffiliateId.ToString("x") + ", in the negative feedback table");
					}
				}
			}

			if(0 != (flags & (uint)AffiliateFlags.NegativeFeedback))
			{
				foreach(AffiliateHashItem hashItem in _NegativeFeedback.Values)
				{
					if(!inputState._NegativeFeedback.Contains(hashItem.AffiliateId))
					{
						throw new UnexpectedTestResultException("The input state does not contain AffiliateId: " + 
								hashItem.AffiliateId.ToString("x") + ", in the negative feedback table");
					}

					if(inputState._PositiveFeedback.Contains(hashItem.AffiliateId))
					{
						throw new UnexpectedTestResultException("The input state contains negative AffiliateId: " + 
								hashItem.AffiliateId.ToString("x") + ", in the positive feedback table");
					}
				}
			}
		}



		//------------------------------------------------------------------------------
		// 
		// User management
		//

		public PNUser[] GetFreeUserList(uint count)
		{
			return GetFreeUserList(count, false);
		}

		public PNUser[] GetFreeUserList(uint count, bool alive)
		{
			PNUser[] list = new PNUser[count];
			for(uint i = 0; i < count; ++i)
			{
				list[i] = GetFreeUser(alive);
			}

			return list;
		}

		public PNUser GetFreeUser()
		{
			return GetFreeUser(false);
		}

		public PNUser GetFreeUser(bool alive)
		{
			// Do the alive here (non-fatal)
			PNUser user = _FriendsCommon.CreateUser(alive);
			return user;
		}

		public void ReleaseUsers(PNUser[] list)
		{
			_FriendsCommon.ReleaseUsers(list);	
		}

		public void ReleaseUser(PNUser user)
		{
			_FriendsCommon.ReleaseUser(user);
		}


		//------------------------------------------------------------------------------
		// 
		// Load existing affiliate properties
		//
		
		void ValidateAndLoadHash(string name, uint flags, PQueryAffiliatesReplyMsgData replyData, Hashtable hashTable)
		{
			if(HResult.Failed(replyData.hr))
			{
				throw new HResultException(replyData.hr, "Failed to load affiliates data: "  + name);
			}

			_Report.Debug("ValidateAndLoadHash: "  + name + ", count: " + replyData.cdwResults);	

			for(uint i = 0; i < replyData.cdwResults; ++i)
			{
				QueryAffiliatesReplyData data = replyData.rgResults[i];
					
				// Validate the affiliate flags
				if((data.dwListFlags & flags) == 0)
				{
					throw new UnexpectedTestResultException("The list flags did not match the queried flags: " + name + ", " + data.dwListFlags.ToString("x"));
				}

				// TODO: these items require peer presence
				// Validate the affiliate ID
				// Validate the affiliate session ID
				// Validate the affiliate date updated
				
				// Find an existing hash item matching the input data
				AffiliateHashItem hashItem = _All[data.qwAffiliateID] as AffiliateHashItem;
				if(null == hashItem)
				{
				 	hashItem = new AffiliateHashItem(null, data);
					_All[data.qwAffiliateID] = hashItem;
				}
				else
				{
					_Report.Debug("Updating existing hash item for AffiliateId: " + data.qwAffiliateID.ToString("x"));

					hashItem.ListFlags = data.dwListFlags;
					hashItem.TitleId = data.dwTitleID;
					hashItem.SessionId = data.qwSessionID;
					hashItem.DateUpdated = data.mtDateUpdated;
				}

				// Store off the affiliate hash item
				hashTable[data.qwAffiliateID] = hashItem;
			}
		}

		// Default load ignores TitleId and grabs as much as possible
		public void Load()
		{
			Load(UInt32.MaxValue, false);
		}

		public PQueryAffiliatesReplyMsgData LoadExternal(uint limit, bool useTitleId, uint flags)
		{
			return LoadExternal(limit, useTitleId, flags, false);
		}

		public PQueryAffiliatesReplyMsgData LoadExternal(uint limit, bool useTitleId, uint flags, bool dataCenter)
		{
			uint queryTitleId = useTitleId ? _Owner.Xbox.TitleId : 0;

			PMsgQueryAffiliates request = new PMsgQueryAffiliates(_Owner, limit, flags, queryTitleId);

			if(true == dataCenter)
			{
				request.AuthMethod  = PNRequestMsg.FDAuth.HttpHdr;
				request.PortOnFD    = PNRequestMsg.FDPort.PresNoti_DC;
			}

			PNMsg replyMsg;
			PQueryAffiliatesReplyMsgData replyData;
            request.TransactFD(out replyMsg);
			replyData = (PQueryAffiliatesReplyMsgData)replyMsg.Data;

			return replyData;
		}

		public void Load(uint limit, bool useTitleId)
		{
			// This could all be done in one shot but I'm going to validate that each query only returns the set of players
			// that I'm interested in. Also going to query all to compare against what I got from individual queries.
			
			uint queryTitleId = useTitleId ? _Owner.Xbox.TitleId : 0;

			// Create the query messages
			PMsgQueryAffiliates queryEncountered = new PMsgQueryAffiliates(_Owner, limit, (uint)AffiliateFlags.Encountered, queryTitleId);
			PMsgQueryAffiliates queryCompletedGame = new PMsgQueryAffiliates(_Owner, limit, (uint)AffiliateFlags.CompletedGame, queryTitleId);
			PMsgQueryAffiliates queryPositive = new PMsgQueryAffiliates(_Owner, limit, (uint)AffiliateFlags.PositiveFeedback, queryTitleId);
			PMsgQueryAffiliates queryNegative = new PMsgQueryAffiliates(_Owner, limit, (uint)AffiliateFlags.NegativeFeedback, queryTitleId);
            PMsgQueryAffiliates queryFavorites = new PMsgQueryAffiliates(_Owner, limit, (uint)AffiliateFlags.Favorites, queryTitleId);
			PMsgQueryAffiliates queryAll = new PMsgQueryAffiliates(_Owner, limit, 0xffffffff, queryTitleId);
			

			// Issue all of the messages, validate and load them into the correct hash table
			PNMsg replyMsg;
			PQueryAffiliatesReplyMsgData replyData;

            queryEncountered.TransactFD(out replyMsg);
			replyData = (PQueryAffiliatesReplyMsgData)replyMsg.Data;
			ValidateAndLoadHash("Encountereds", (uint)AffiliateFlags.Encountered, replyData, _Encountered);

            queryPositive.TransactFD(out replyMsg);
			replyData = (PQueryAffiliatesReplyMsgData)replyMsg.Data;
			ValidateAndLoadHash("PositiveFeedback", (uint)AffiliateFlags.PositiveFeedback, replyData, _PositiveFeedback);

            queryCompletedGame.TransactFD(out replyMsg);
			replyData = (PQueryAffiliatesReplyMsgData)replyMsg.Data;
			ValidateAndLoadHash("CompletedGames", (uint)AffiliateFlags.CompletedGame, replyData, _CompletedGame);

            queryFavorites.TransactFD(out replyMsg);
            replyData = (PQueryAffiliatesReplyMsgData)replyMsg.Data;
            ValidateAndLoadHash("Favorites", (uint)AffiliateFlags.Favorites, replyData, _Favorites);

            queryNegative.TransactFD(out replyMsg);
			replyData = (PQueryAffiliatesReplyMsgData)replyMsg.Data;
			ValidateAndLoadHash("NegativeFeedback", (uint)AffiliateFlags.NegativeFeedback, replyData, _NegativeFeedback);

			// Do a full query and make sure that there aren't any users that are with unsupported flags
			
		}

		public void ClearHashTables()
		{
			_Unknown.Clear();
			_PositiveFeedback.Clear();
			_NegativeFeedback.Clear();
			_Encountered.Clear();
			_CompletedGame.Clear();
            _Favorites.Clear();
			_All.Clear();
		}

		public void ValidateAllServerAffiliates()
		{
			_Report.Debug("Validating all affiliates on server using IsAffiliate query");
			foreach(AffiliateHashItem hashItem in _All.Values)
			{
				PMsgIsAffiliate request = new PMsgIsAffiliate(_Owner, hashItem.AffiliateId);
				PNMsg reply;
                request.TransactFD(out reply);
				PIsAffiliateReplyMsgData data = (PIsAffiliateReplyMsgData)reply.Data;

				if(HResult.Failed(data.hr))
				{
					throw new HResultException(data.hr, "IsAffiliate query failed");
				}
				if(data.hr == HResult.S_FALSE)
				{
					throw new HResultException(data.hr, "IsAffiliate return S_FALSE for affiliate that should exist.");
				}

				ValueCheck.Test("AffiliateId", hashItem.AffiliateId, data.qwAffiliateID);
				ValueCheck.TestBits("ListFlags", hashItem.ListFlags, data.dwListFlags);

				// Make sure that the user is in the appropriate hash tables
				Check(hashItem.AffiliateId, data.dwListFlags);

				_Report.Debug("Matched: " + data.qwAffiliateID.ToString("x") + ", dwListFlags: " + data.dwListFlags.ToString("x"));
			}
		}

		//------------------------------------------------------------------------------
		//
		// Affiliate list management
		//

		public void Add(PNUser user, uint flags)
		{
			Add(new PNUser[]{user}, flags, _Owner.Xbox.TitleId);
		}

		public void Add(PNUser user, uint flags, uint titleId)
		{
			Add(new PNUser[]{user}, flags, titleId);
		}

		public void Add(PNUser [] list, uint flags)
		{
			Add(list, flags, _Owner.Xbox.TitleId);
		}

		public void Add(PNUser [] list, uint flags, uint titleId)
		{
			CheckInitialized();

			if(0 != (flags & (uint)AffiliateFlags.Encountered))
			{
				AddToHash(_Encountered, list, flags, titleId, MaxAffiliates[0]);
			}
			if(0 != (flags & (uint)AffiliateFlags.PositiveFeedback))
			{
				RemoveFromHash(_NegativeFeedback, list, (uint)AffiliateFlags.NegativeFeedback);
				AddToHash(_PositiveFeedback, list, flags, titleId, MaxAffiliates[2]);
			}
			if(0 != (flags & (uint)AffiliateFlags.NegativeFeedback))
			{
				RemoveFromHash(_PositiveFeedback, list, (uint)AffiliateFlags.PositiveFeedback);
				AddToHash(_NegativeFeedback, list, flags, titleId, MaxAffiliates[3]);
			}
			if(0 != (flags & (uint)AffiliateFlags.CompletedGame))
			{
				// If you complete a game you also belong in the set of encountered
				// players
				AddToHash(_CompletedGame, list, (uint)AffiliateFlags.CompletedGame, titleId, MaxAffiliates[1]);
				AddToHash(_Encountered, list, (uint)AffiliateFlags.Encountered, titleId, MaxAffiliates[0]);
			}
            if (0 != (flags & (uint)AffiliateFlags.Favorites))
            {
                AddToHash(_Favorites, list, flags, titleId, MaxAffiliates[5]);
            }

			PMsgAddAffiliates req = new PMsgAddAffiliates(
					_Owner, 
					flags,
					titleId, 
					list);
			req.TransactFD();

			// Give the server time to complete the async transaction
			Thread.Sleep(_AddPostSleep);
		}

		public void Check(PNUser user, uint flags)
		{
			if(null == user)
			{
				throw new NullReferenceException("user");
			}

			Check(new PNUser[]{user}, flags);
		}

		public void Check(ulong userId, uint flags)
		{
			Check(new ulong[]{userId}, flags);
		}

		public void Check(PNUser[] list, uint flags)
		{
			if(null == list)
			{
				throw new NullReferenceException("list");
			}
			
			ulong []puids = new ulong[list.Length];
			uint count = 0;
			foreach(PNUser u in list)
			{
				puids[count++] = u.UserId;
			}
			
		}

		public void Check(ulong[] list, uint flags)
		{
			CheckExists("All users", _All, list);

			if(0 != (flags & (uint)AffiliateFlags.Encountered))
			{
				CheckExists("Encountered", _Encountered, list);
			}
			if(0 != (flags & (uint)AffiliateFlags.CompletedGame))
			{
				CheckExists("CompletedGame", _CompletedGame, list);
			}
			if(0 != (flags & (uint)AffiliateFlags.PositiveFeedback))
			{
				CheckNotExists("NegativeFeedback", _NegativeFeedback, list);
				CheckExists("PositiveFeedback", _PositiveFeedback, list);
			}
			if(0 != (flags & (uint)AffiliateFlags.NegativeFeedback))
			{
				CheckNotExists("PositiveFeedback", _PositiveFeedback, list);
				CheckExists("NegativeFeedback", _NegativeFeedback, list);
			}
            if (0 != (flags & (uint)AffiliateFlags.Favorites))
            {
                CheckExists("Favorites", _Favorites, list);
            }
		}


		public void ValidateIsAffiliate(PNUser[] list)
		{
			foreach(PNUser user in list)
			{
				ValidateIsAffiliate(user);
			}
		}

		public void ValidateIsAffiliate(PNUser user)
		{
			PMsgIsAffiliate request = new PMsgIsAffiliate(_Owner, user);
			PNMsg reply;
            request.TransactFD(out reply);
			PIsAffiliateReplyMsgData data = (PIsAffiliateReplyMsgData)reply.Data;
			if(HResult.Failed(data.hr))
			{
				throw new HResultException(data.hr, "IsAffiliate query failed");
			}

			ValueCheck.Test("IsAffiliate.AffiliateId mismatch", user.UserId, data.qwAffiliateID);
			ValueCheck.TestNonZero("IsAffiliate.ListFlags non-zero", data.dwListFlags);
		}

		public PIsAffiliateReplyMsgData ValidateIsAffiliateExternal(PNUser user)
		{
			PMsgIsAffiliate request = new PMsgIsAffiliate(_Owner, user);
			PNMsg reply;
            request.TransactFD(out reply);
			PIsAffiliateReplyMsgData data = (PIsAffiliateReplyMsgData)reply.Data;
			return data;	
		}

		public void ValidateIsNotAffiliate(PNUser []list)
		{
			foreach(PNUser user in list)
			{
				ValidateIsNotAffiliate(user);
			}
		}

		public void ValidateIsNotAffiliate(PNUser user)
		{
			PMsgIsAffiliate request = new PMsgIsAffiliate(_Owner, user);
			PNMsg reply;
            request.TransactFD(out reply);
			PIsAffiliateReplyMsgData data = (PIsAffiliateReplyMsgData)reply.Data;
			if(HResult.Failed(data.hr))
			{
				throw new HResultException(data.hr, "IsAffiliate query failed");
			}

			if(data.qwAffiliateID != user.UserId)
			{
				throw new UnexpectedTestResultException("IsAffiliate AffiliateId mismatch: " + data.qwAffiliateID + " != " + user.UserId);
			}

			ValueCheck.TestZero("IsAffiliate.ListFlags zero", data.dwListFlags);
			ValueCheck.Test("IsAffiliateHR(S_FALSE)", HResult.S_FALSE, data.hr);
		}

		public void ValidateAffiliateFlags(PNUser []list, uint flags)
		{
			foreach(PNUser user in list)
			{
				ValidateAffiliateFlags(user, flags);
			}
		}

		public void ValidateAffiliateFlags(PNUser user, uint flags)
		{
			bool found = false;
			PQueryAffiliatesReplyMsgData data = LoadExternal(UInt32.MaxValue, false, flags);
			foreach(QueryAffiliatesReplyData item in data.rgResults)
			{
				if(item.qwAffiliateID == user.UserId)
				{
					found = true;
					if((item.dwListFlags & flags) == 0)
					{
						throw new UnexpectedTestResultException("ValidateAffiliateFlags(): Affiliate found but dwListFlags: " + 
								item.dwListFlags.ToString("x") + " do not match input flags: " + flags.ToString("x"));
					}
					else
					{
						break;
					}
				}
			}

			if(!found)
			{
				throw new UnexpectedTestResultException("ValidateAffiliateFlags(): Affiliate not found: " + user.UserId.ToString("x")  +
								" for Owner: " + _Owner.UserId.ToString("x"));
			}
		}

		// Get the actual number of combined instances across all of the
		// specified lists in the flags 
		public uint GetInstanceCount(uint flags)
		{
			uint count = 0;


			CheckInitialized();

			count += (uint)_Encountered.Count;
			count += (uint)_CompletedGame.Count;
			count += (uint)_PositiveFeedback.Count;
			count += (uint)_NegativeFeedback.Count;
            count += (uint)_Favorites.Count;

			return count;
		}

		public PNUser GetOwner()
		{
			CheckInitialized();
			return _Owner;
		}
	}
} 






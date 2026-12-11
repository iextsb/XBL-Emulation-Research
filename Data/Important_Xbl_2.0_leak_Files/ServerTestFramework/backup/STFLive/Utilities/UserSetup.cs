using System;
using System.Collections;
using System.Threading;

using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Achievement;
using ServerTestFramework.LiveService.Presence;
using ServerTestFramework.LiveService.PresNotiCommon;
using ServerTestFramework.LiveService.UserSettings;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class UserSetup
	{
		#region private user title/achievement setup methods

		private static ushort c_MaxTitleForAchievments = 100;
		private static ushort c_MaxAchievementsPerTitle = 150;

		/// <summary>
		/// Makes call to the service to add a title to the list of played games for the given user.  Ignores
		/// titles that have already been played.
		/// </summary>
		/// <param name="puid">puid of the user</param>
		/// <param name="titleId">title played</param>
		/// <param name="localeID"></param>
		/// <returns>true if request to the service succeeds or if title already in list of played games</returns>
		private static bool UserPlayedGame(ulong puid, uint titleId, uint localeID)
		{
			// get sequence number
			uint sequenceNumber = 0;
			EnumTitlesRequest enumRequest = new EnumTitlesRequest(puid, puid, 0, c_MaxTitleForAchievments); 
			EnumTitlesResponse enumResponse = enumRequest.Execute();
			if (enumResponse.XError == 0)
			{
				for (int i=0; i<enumResponse.Titles.Length; i++)
				{
					if (sequenceNumber < enumResponse.Titles[i].Sequence)
						sequenceNumber = enumResponse.Titles[i].Sequence;

					if (enumResponse.Titles[i].TitleId == titleId)
						return true;	// user already played this title so exit
				}
			}
			else
			{
				throw new ApplicationException("Error happened while enumerating title (" + enumResponse.XError.ToString() +")");
			}

			ServerTestFramework.LiveService.UserSettings.UserTitle[] titlePlayed = new ServerTestFramework.LiveService.UserSettings.UserTitle[]
				{
					new ServerTestFramework.LiveService.UserSettings.UserTitle (
					titleId, 
					System.DateTime.UtcNow, 
					0,		// the service now ignores cred and achievement totals passed in to SyncTitles
					0, 
					sequenceNumber+1)
				};
			SyncTitlesRequest syncRequest = new SyncTitlesRequest(puid, (ushort)localeID, System.DateTime.UtcNow, titlePlayed);
			SyncTitlesResponse syncResponse = syncRequest.Execute();
			return (syncResponse.XError == 0);
		}

		/// <summary>
		/// Makes call to the service to add an achievement to list of earned achievements for the given user.  Ignores
		/// achievements that have already been earned.
		/// </summary>
		/// <param name="puid">puid of the user</param>
		/// <param name="titleID">title played</param>
		/// <param name="achievementId">id of the achievement earned</param>
		/// <param name="localeID"></param>
		/// <returns>true if request to the service succeeds or if achievement already earned</returns>
		private static bool UserEarnedAchievement(ulong puid, uint titleID, uint achievementId, uint localeID)
		{
			// get sequence number and flags/type
			uint sequenceNumber = 0;
			int achievementType = 0;
			int achievementFlags = 0;
			XRLEnumAchievement achievementRequest = new XRLEnumAchievement(titleID, puid, puid, (ushort)localeID, 0, c_MaxAchievementsPerTitle);
			AchievementEnumResponse achievementResponse = achievementRequest.Execute();
			if (0 == achievementResponse.xResult && achievementResponse.AchievementsLen > 0)
			{
				for (int i=0; i<achievementResponse.AchievementsLen; i++)
				{
					if (sequenceNumber < achievementResponse.Achievements[i].SortIndex)
						sequenceNumber = achievementResponse.Achievements[i].SortIndex;

					if (achievementResponse.Achievements[i].AchievementId == achievementId)
					{
						achievementType = achievementResponse.Achievements[i].Type;
						if (achievementType > 7 || achievementType < 1)
							achievementType = 1;

						achievementFlags = achievementResponse.Achievements[i].Flags;

						if ((int)(achievementFlags & 0x00030000) != 0)
							return true;	// user already earned this achievement so exit
					}
				}
			}
			else
			{
				throw new ApplicationException("Error happened while enumerating achievement (" + achievementResponse.xResult.ToString() +")");
			}

			AchievementWD[] achievementData = new AchievementWD[1];
			achievementData[0] = new AchievementWD(achievementId, sequenceNumber+1, achievementType);
			achievementData[0].Achieved = DateTime.UtcNow;
			achievementData[0].Flags = (int)(achievementFlags | 0x00030000);
			XRLSyncAchievements syncRequest = new XRLSyncAchievements(titleID, puid, achievementData, System.DateTime.UtcNow);
			SyncAchievementsResponse syncResponse = syncRequest.Execute();
			return (syncResponse.xResult == 0);
		}

		#endregion	// private user title/achievement setup methods

		#region public user title/achievement setup methods

		/// <summary>
		/// Returns details about titles played by the given user.
		/// </summary>
		/// <param name="puid">puid of user</param>
		/// <returns>array containing details of titles played by given user</returns>
		public static UserTitle[] GetPlayedTitles(ulong puid)
		{
			EnumTitlesRequest enumRequest = new EnumTitlesRequest(puid, puid, 0, c_MaxTitleForAchievments); 
			EnumTitlesResponse enumResponse = enumRequest.Execute();
			if (enumResponse.XError == 0)
			{
				return enumResponse.Titles;
			}
			else
			{
				return null;
			}

		}

		/// <summary>
		/// Adds the specified titles to the user's list of played titles.
		/// </summary>
		/// <param name="user">existing user</param>
		/// <param name="titleIds">array of title Ids</param>
		public static void AddPlayedTitles(ulong puid, uint [] titleIds)
		{
			// we don't want to add titles that have already been played to minimize calls to the service
			UserTitle[] playedTitles = GetPlayedTitles(puid);
			ArrayList unplayedTitles = new ArrayList();
			for (int i=0; i<titleIds.Length; i++)
			{
				bool played = false;
				for (int j=0; j<playedTitles.Length; j++)
					if (playedTitles[j].TitleId == titleIds[i])
					{
						played = true;
						break;
					}
				if (!played)
					unplayedTitles.Add(titleIds[i]);
			}

			for (int i=0; i<unplayedTitles.Count; i++)
			{
				if (i > 0)
					// wait a moment to ensure titles played have unique timestamps in database
					Thread.Sleep(500);

				// make the call to the service
				UserPlayedGame(puid,(uint)unplayedTitles[i],1033);
			}
		}

		/// <summary>
		/// Use this method to retrieve information about achievements for the given title.  Note that this
		/// is user-specific, but can be used to get the list of all achievement Ids (non-user specific) for
		/// the title by setting puid to any valid user.
		/// </summary>
		/// <param name="puid">puid of user</param>
		/// <param name="titleID">titleId</param>
		/// <returns>array containing the achievement details for a given titleId and user</returns>
		public static AchievementWD[] GetAchievementDetails(ulong puid, uint titleID)
		{
			XRLEnumAchievement achievementRequest = new XRLEnumAchievement(titleID, puid, puid, 1033, 0, c_MaxAchievementsPerTitle);
			AchievementEnumResponse response = achievementRequest.Execute();
			if(0 == response.xResult)
			{
				return response.Achievements;
			}
			else
			{
                AchievementWD[] emptyArray = new AchievementWD[]{};
				return emptyArray;
			}
		}

		/// <summary>
		/// Updates the given user with earned achievements for the given title.  Use GetAchievementDetails() to
		/// obtain a list of achievementIds available for a title.
		/// </summary>
		/// <param name="puid">puid of user</param>
		/// <param name="titleId">titleId</param>
		/// <param name="achievementIds">array of achievement Ids</param>
		public static void AddEarnedAchievements(ulong puid, uint titleId, uint [] achievementIds)
		{
			// we don't want to make extra calls to the service, so weed out any achievements that have already been earned
			AchievementWD[] achList = GetAchievementDetails(puid,titleId);
			ArrayList unearned = new ArrayList();
			for (int i=0; i<achievementIds.Length; i++)
			{
				bool earned = false;
				for (int j=0; j<achList.Length; j++)
					if (achList[j].AchievementId == achievementIds[i] &&
						(int)(achList[j].Flags & 0x00030000) != 0)
					{
						earned = true;
						break;
					}
				if (!earned)
					unearned.Add(achievementIds[i]);
			}

			for (int i=0; i<unearned.Count; i++)
			{
				if (i > 0)
					// wait a moment to ensure earned achievements have unique timestamps in database
					Thread.Sleep(500);

				// make the call to the service
				UserEarnedAchievement(puid,titleId,(uint)unearned[i],1033);
			}
		}

		#endregion	// public user title/achievement setup methods

		#region private user management methods

		/// <summary>
		/// Send a request to the service to update a user's privileges
		/// </summary>
		/// <param name="userPuid">puid of the user</param>
		/// <param name="privs">privileges to set</param>
		/// <param name="restrictPrivs">privileges to restrict</param>
		private static void ExecutePrivilegeUpdate(ulong userPuid, ulong userPassportPuid, ulong ownerPassportPuid, byte[] ownerSessionToken, UserPrivileges privs, UserPrivileges restrictPrivs)
		{
			XRLXeUpdateParentalControls request = new XRLXeUpdateParentalControls();
			request.UserPuid = userPuid;
			request.Source = "xboxcomtest"; // this is the grantor of the priv (for auditing)
			request.UserGrantPrivileges = privs.ToArray();
			request.UserRestrictPrivileges = restrictPrivs.ToArray();
			request.ManualPopulateSlot();
			request.Slot.wBuildNumber = 5529; // a build number AFTER 2006 spring release
			request.Slot.wMajorVersion = 2;
			request.Slot.wMinorVersion = 0;

                        if (userPassportPuid != ownerPassportPuid)
                        {
                            PassportToken pst = new PassportToken();
                            pst.signedPuid = ownerSessionToken;
                            request.tokenLength = 1;
                            request.Tokens = new PassportToken[] { pst };
                        }

			if (!request.Execute())
				throw new Exception("Error updating permissions for child account: " + request.GetDumpString());
			if (request.XErr != HResult.S_OK)
				throw new Exception(String.Format("XeUpdateParentalControlsTests returned XErr=0x{0:x}", request.XErr));
		}

		#endregion	// private user management methods

		#region public user management methods

		/// <summary>
		/// Update the user with web activity to avoid redirection to account creation when signing in to xbox.com site
		/// </summary>
		/// <param name="user"></param>
		public static void UpdateWithWebActivity(XeUser user)
		{
			// this sets the dt_last_web_activity object so we're not redirected to account creation after signing in to passport
			XRLXeUpdateXboxComActivity request = new XRLXeUpdateXboxComActivity();
			request.UserPuid = user.UserPuid;
			request.Execute();
		}

		/// <summary>
		/// Update a child account with least restrictive permissions.
		/// </summary>
		/// <param name="user">child account</param>
		public static void GrantPermissionsForChildAcct(XeUser user)
		{
			// turn on all the bits
			UserPrivileges privs = new UserPrivileges(true);
			UserPrivileges restrictPrivs = new UserPrivileges(false);
			ExecutePrivilegeUpdate(user.UserPuid, user.PassportUserPuid, user.PassportOwnerPuid, user.PassportOwnerSessionToken, privs,restrictPrivs);
		}

		/// <summary>
		/// Updates a user's privacy settings only with the specified allow/restrict lists - all other privileges will remain at the current setting
		/// </summary>
		/// <param name="user">an existing account</param>
		/// <param name="privsToSet">list of privileges to set to true/allow (privileges are defined as: XONLINE_XPRIVILEGE_...)</param>
		/// <param name="privsToRestrict">list of privileges to set to false/restrict (privileges are defined as: XONLINE_XPRIVILEGE_...)</param>
		public static void UpdatePrivileges(XeUser user, ArrayList privsToSet, ArrayList privsToRestrict)
		{
            UpdatePrivileges(user.UserPuid, user.PassportUserPuid, user.PassportOwnerPuid, user.PassportOwnerSessionToken, privsToSet, privsToRestrict);
		}

		/// <summary>
		/// Updates a user's privacy settings only with the specified allow/restrict lists - all other privileges will remain at the current setting
		/// </summary>
		/// <param name="user">an existing account</param>
		/// <param name="privsToSet">list of privileges to set to true/allow (privileges are defined as: XONLINE_XPRIVILEGE_...)</param>
		/// <param name="privsToRestrict">list of privileges to set to false/restrict (privileges are defined as: XONLINE_XPRIVILEGE_...)</param>
		public static void UpdatePrivileges(Owner owner, ArrayList privsToSet, ArrayList privsToRestrict)
		{
            UpdatePrivileges(owner.UserPuid, 0, 0, null,  privsToSet, privsToRestrict);
		}

		internal static void UpdatePrivileges(UInt64 userPuid, UInt64 userPassportPuid, UInt64 ownerPassportPuid, byte[] ownerPassportSessionToken, ArrayList privsToSet, ArrayList privsToRestrict)
		{
			// get user's current privileges
			UserPrivileges privs = new UserPrivileges(false);
			UserPrivileges restrictPrivs = new UserPrivileges(false);

			// update the privileges
			foreach (int privToSet in privsToSet)
				privs.SetPrivilege(privToSet,true);
			foreach (int privToRestrict in privsToRestrict)
				restrictPrivs.SetPrivilege(privToRestrict,true);

			// make the request to the service
			ExecutePrivilegeUpdate(userPuid, userPassportPuid, ownerPassportPuid, ownerPassportSessionToken, privs,restrictPrivs);
		}

		#endregion	// public user management methods

		#region private user creation methods

		/// <summary>
		/// Create the user based on XeUser information
		/// </summary>
		/// <param name="user"></param>
		private static void Create(XeUser user, string PassportMemberNameOfParent, string PassportPasswordOfParent)
		{
			if (user.PassportMemberName != null && user.PassportMemberName != "")
			{
				// get session token
                byte[] sessionToken = UacsCommon.XePassportLogin(user.PassportMemberName, user.PassportPassword);
				user.PassportSessionToken = sessionToken;

				if (user.PassportOwnerPuid != user.PassportUserPuid)
				{
                    byte[] sessionToken2 = UacsCommon.XePassportLogin(PassportMemberNameOfParent, PassportPasswordOfParent);
					user.PassportOwnerSessionToken = sessionToken2;
				}
				else
					user.PassportOwnerSessionToken = sessionToken;
			}

			// create user
			ulong puid = user.Create();
			if (puid == 0)
			{
				// creating user failed
				throw new Exception("Error creating user account: "+user.Gamertag);					
			}
		}

		/// <summary>
		/// Set up XeUser object and make call to create the user based on params submitted from the public methods
		/// </summary>
		/// <param name="Gamertag">the desired gamertag for this user</param>
		/// <param name="PassportMemberName">username of this user's passport account</param>
		/// <param name="PassportPassword">password of this user's passport account</param>
		/// <param name="PassportPuid">puid of this user's passport account</param>
		/// <param name="PassportMemberNameOfParent">username of parent's passport account</param>
		/// <param name="PassportPasswordOfParent">password of parent's passport account</param>
		/// <param name="PassportPuidOfParent">if this is NOT a child account this should be equal to PassportPuid, otherwise this is the puid of the parent's passport account</param>
		/// <param name="MarkWithWebActivity">true if you want this user marked as having visited the site to avoid account creation</param>
		/// <param name="Gold">true if you want to upgrade this user to a gold account</param>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		private static XeUser CreateXbox360Account(string Gamertag, string PassportMemberName, string PassportPassword, ulong PassportPuid, string PassportMemberNameOfParent, string PassportPasswordOfParent, ulong PassportPuidOfParent, bool MarkWithWebActivity, bool Gold, DateTime BirthDate)
		{
			XeUser user = new XeUser();

			// check to see if we need to autogenerate gamertag
			if (Gamertag == null)
			{
				// check to see if we need to create a passport account
				if (PassportMemberName == null)
				{
					user = new XeUser(true);
				}
				else
				{
					user = new XeUser(false);
					user.PassportMemberName = PassportMemberName;
					user.PassportPassword = PassportPassword;
					user.PassportUserPuid = PassportPuid;
					user.PassportOwnerPuid = PassportPuidOfParent;
				}
				user.UserPuid = 0;
			}
			else
			{
				// check to see if we need to create a passport account
				if (PassportMemberName == null)
				{
					user = new XeUser(true,Gamertag);
				}
				else
				{
					user = new XeUser(false,Gamertag);
					user.PassportMemberName = PassportMemberName;
					user.PassportPassword = PassportPassword;
					user.PassportUserPuid = PassportPuid;
					user.PassportOwnerPuid = PassportPuidOfParent;
				}
				user.UserPuid = UodbWS.GetUserIDFromGamerTag(user.Gamertag);
			}

			// set the user's age (important for child accounts)
			user.BirthDate = BirthDate;

			// upgrade to gold account if requested
			user.CreateAsGold = Gold;

			// only create user if gamertag does not exist in uodb already
			if (user.UserPuid == 0)
				Create(user,PassportMemberNameOfParent,PassportPasswordOfParent);

			// mark with web activity
			if (MarkWithWebActivity)
				UpdateWithWebActivity(user);

			return user;
        }

        /// <summary>
        /// Set up XeUser object and make call to create the user based on params submitted from the public methods
        /// </summary>
        /// <param name="Gamertag">the desired gamertag for this user</param>
        /// <param name="PassportMemberName">username of this user's passport account</param>
        /// <param name="PassportPassword">password of this user's passport account</param>
        /// <param name="PassportPuid">puid of this user's passport account</param>
        /// <param name="PassportMemberNameOfParent">username of parent's passport account</param>
        /// <param name="PassportPasswordOfParent">password of parent's passport account</param>
        /// <param name="PassportPuidOfParent">puid of the parent's passport account</param>
        /// <param name="MarkWithWebActivity">true if you want this user marked as having visited the site to avoid account creation</param>
        /// <param name="Gold">true if you want to upgrade this user to a gold account</param>
        /// <returns>null if failure, or XeUser with info filled out if success</returns>
        private static XeUser CreateXbox360ChildAccount (string Gamertag, string PassportMemberName, string PassportPassword, ulong PassportPuid, string PassportMemberNameOfParent, string PassportPasswordOfParent, ulong PassportPuidOfParent, bool MarkWithWebActivity, bool Gold, DateTime BirthDate)
        {
            XeUser user;

            // If true one needs to be created, handled with first param of XeUser constructor
            if (PassportMemberName == null)
            {
                if (Gamertag == null) { user = new XeUser(true); }
                else { user = new XeUser(true, Gamertag); }
            }
            // We already have a passport, so just set the values we are given
            else
            {
                if (Gamertag == null) { user = new XeUser(false); }
                else { user = new XeUser(false, Gamertag); }

                user.PassportMemberName = PassportMemberName;
                user.PassportPassword = PassportPassword;
                user.PassportUserPuid = PassportPuid;
                user.PassportOwnerPuid = PassportPuidOfParent;
            }

            user.BirthDate = BirthDate;
            user.CreateAsGold = Gold;

            // Only create user if gamertag does not exist in uodb already
            if (user.UserPuid == 0)
            {
                XeUser parent = new XeUser();
                parent.PassportUserPuid = PassportPuidOfParent;

                ulong puid = user.CreateMinor(parent, true);

                // Check for a bad user creation
                if (puid == 0)
                {
                    throw new Exception("Error creating user account: "+user.Gamertag);
                }
            }

            if (MarkWithWebActivity)
                UpdateWithWebActivity(user);

            return user;
        }

		#endregion	// private user creation methods

		#region public ADULT user creation methods

		/// <summary>
		/// Create a brand new SILVER account marked with web activity
		/// </summary>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		public static XeUser CreateXbox360User()
		{
			return CreateXbox360Account(null,null,null,0,null,null,0,true,false,DateTime.UtcNow.AddYears(-30));
		}

		/// <summary>
		/// Create a brand new SILVER account with specified web activity
		/// </summary>
		/// <param name="MarkWithWebActivity">true if you want this user marked as having visited the site to avoid account creation</param>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		public static XeUser CreateXbox360User(bool MarkWithWebActivity)
		{
			return CreateXbox360Account(null,null,null,0,null,null,0,MarkWithWebActivity,false,DateTime.UtcNow.AddYears(-30));
		}

		/// <summary>
		/// Create a brand new account with specified web activity and gold/silver status
		/// </summary>
		/// <param name="MarkWithWebActivity">true if you want this user marked as having visited the site to avoid account creation</param>
		/// <param name="Gold">true if you want to upgrade this user to a gold account</param>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		public static XeUser CreateXbox360User(bool MarkWithWebActivity, bool Gold)
		{
			return CreateXbox360Account(null,null,null,0,null,null,0,MarkWithWebActivity,Gold,DateTime.UtcNow.AddYears(-30));
		}

		/// <summary>
		/// Create a brand new SILVER account with specified gamertag marked with web activity
		/// </summary>
		/// <param name="Gamertag">the desired gamertag for this user</param>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		public static XeUser CreateXbox360User(string Gamertag)
		{
			return CreateXbox360Account(Gamertag,null,null,0,null,null,0,true,false,DateTime.UtcNow.AddYears(-30));
		}

		/// <summary>
		/// Create a brand new SILVER account with specified gamertag and web activity
		/// </summary>
		/// <param name="Gamertag">the desired gamertag for this user</param>
		/// <param name="MarkWithWebActivity">true if you want this user marked as having visited the site to avoid account creation</param>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		public static XeUser CreateXbox360User(string Gamertag, bool MarkWithWebActivity)
		{
			return CreateXbox360Account(Gamertag,null,null,0,null,null,0,MarkWithWebActivity,false,DateTime.UtcNow.AddYears(-30));
		}

		/// <summary>
		/// Create a brand new account with specified gamertag, web activity, and gold/silver status
		/// </summary>
		/// <param name="Gamertag">the desired gamertag for this user</param>
		/// <param name="MarkWithWebActivity">true if you want this user marked as having visited the site to avoid account creation</param>
		/// <param name="Gold">true if you want to upgrade this user to a gold account</param>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		public static XeUser CreateXbox360User(string Gamertag, bool MarkWithWebActivity, bool Gold)
		{
			return CreateXbox360Account(Gamertag,null,null,0,null,null,0,MarkWithWebActivity,Gold,DateTime.UtcNow.AddYears(-30));
		}

		/// <summary>
		/// Creates an account with specified gamertag, passport, web activity, and gold/silver status
		/// </summary>
		/// <param name="Gamertag">the desired gamertag for this user</param>
		/// <param name="PassportMemberName">username of this user's passport account</param>
		/// <param name="PassportPassword">password of this user's passport account</param>
		/// <param name="PassportPuid">puid of this user's passport account</param>
		/// <param name="MarkWithWebActivity">true if you want this user marked as having visited the site to avoid account creation</param>
		/// <param name="Gold">true if you want to upgrade this user to a gold account</param>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		public static XeUser CreateXbox360User(string Gamertag, string PassportMemberName, string PassportPassword, ulong PassportPuid, bool MarkWithWebActivity, bool Gold)
		{
			return CreateXbox360Account(Gamertag,PassportMemberName,PassportPassword,PassportPuid,null,null,PassportPuid,MarkWithWebActivity,Gold,DateTime.UtcNow.AddYears(-30));
		}

		#endregion	// public ADULT user creation methods

		#region public CHILD user creation methods

		/// <summary>
		/// Creates a brand new SILVER child account (age 15) marked with web activity
		/// </summary>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		public static XeUser CreateXbox360Child ()
		{
			return CreateXbox360Child(null, null, null, 0, null, null, 0, true, false, 15);
		}

		/// <summary>
		/// Creates a brand new SILVER child account marked with web activity and with the specified age
		/// </summary>
		/// <param name="Age">child's age</param>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		public static XeUser CreateXbox360Child (int Age)
		{
			return CreateXbox360Child(null, null, null, 0, null, null, 0, true, false, Age);
		}

		/// <summary>
		/// Creates a brand new child account (age 15) with specified web activity and gold/silver status
		/// </summary>
		/// <param name="MarkWithWebActivity">true if you want this user marked as having visited the site to avoid account creation</param>
		/// <param name="Gold">true if you want to upgrade this user to a gold account</param>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		public static XeUser CreateXbox360Child (bool MarkWithWebActivity, bool Gold)
		{
			return CreateXbox360Child(null, null, null, 0, null, null, 0, MarkWithWebActivity, Gold, 15);
		}

		/// <summary>
		/// Creates a brand new child account with specified web activity, gold/silver status, and age
		/// </summary>
		/// <param name="MarkWithWebActivity">true if you want this user marked as having visited the site to avoid account creation</param>
		/// <param name="Gold">true if you want to upgrade this user to a gold account</param>
		/// <param name="Age">child's age</param>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		public static XeUser CreateXbox360Child (bool MarkWithWebActivity, bool Gold, int Age)
		{
			return CreateXbox360Child(null, null, null, 0, null, null, 0, MarkWithWebActivity, Gold, Age);
		}

		/// <summary>
		/// Creates a child account (age 15) with specified gamertag, passport, web activity, and gold/silver status
		/// </summary>
		/// <param name="Gamertag">the desired gamertag for this user</param>
		/// <param name="PassportMemberName">username of this user's passport account</param>
		/// <param name="PassportPassword">password of this user's passport account</param>
		/// <param name="PassportPuid">puid of this user's passport account</param>
		/// <param name="MarkWithWebActivity">true if you want this user marked as having visited the site to avoid account creation</param>
		/// <param name="Gold">true if you want to upgrade this user to a gold account</param>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		public static XeUser CreateXbox360Child (string Gamertag, string PassportMemberName, string PassportPassword, ulong PassportPuid, bool MarkWithWebActivity, bool Gold)
		{
			return CreateXbox360Child(Gamertag, PassportMemberName, PassportPassword, PassportPuid, null, null, 0, MarkWithWebActivity, Gold, 15);
		}

		/// <summary>
		/// Creates a child account with specified gamertag, passport, web activity, gold/silver status, and age
		/// </summary>
		/// <param name="Gamertag">the desired gamertag for this user</param>
		/// <param name="PassportMemberName">username of this user's passport account</param>
		/// <param name="PassportPassword">password of this user's passport account</param>
		/// <param name="PassportPuid">puid of this user's passport account</param>
		/// <param name="MarkWithWebActivity">true if you want this user marked as having visited the site to avoid account creation</param>
		/// <param name="Age">child's age</param>
		/// <param name="Gold">true if you want to upgrade this user to a gold account</param>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		public static XeUser CreateXbox360Child (string Gamertag, string PassportMemberName, string PassportPassword, ulong PassportPuid, bool MarkWithWebActivity, bool Gold, int Age)
		{
			return CreateXbox360Child(Gamertag, PassportMemberName, PassportPassword, PassportPuid, null, null, 0, MarkWithWebActivity, Gold, Age);
		}

		/// <summary>
		/// Creates a child account with specified gamertag, passport, parent's passport, web activity, gold/silver status, and age
		/// </summary>
		/// <param name="Gamertag">the desired gamertag for this user</param>
		/// <param name="PassportMemberName">username of this user's passport account</param>
		/// <param name="PassportPassword">password of this user's passport account</param>
		/// <param name="PassportPuid">puid of this user's passport account</param>
		/// <param name="PassportMemberNameOfParent">username of the parent's passport account</param>
		/// <param name="PassportPasswordOfParent">password of the parent's passport account</param>
		/// <param name="PassportPuidOfParent">puid of the parent's passport account</param>
		/// <param name="MarkWithWebActivity">true if you want this user marked as having visited the site to avoid account creation</param>
		/// <param name="Gold">true if you want to upgrade this user to a gold account</param>
		/// <param name="Age">child's age</param>
		/// <returns>null if failure, or XeUser with info filled out if success</returns>
		public static XeUser CreateXbox360Child (string Gamertag, string PassportMemberName, string PassportPassword, ulong PassportPuid, string PassportMemberNameOfParent, string PassportPasswordOfParent, ulong PassportPuidOfParent, bool MarkWithWebActivity, bool Gold, int Age)
		{
			if (PassportPuidOfParent == 0)
			{
				// create parent's passport account
				UacsCommon uc = new UacsCommon();
				UacsCommon.PassportUser passportUser = uc.CreatePassportUser();
				PassportMemberNameOfParent = passportUser.MemberName;
				PassportPasswordOfParent = passportUser.Password;
				PassportPuidOfParent = passportUser.PassportPuid;
			}

			return CreateXbox360ChildAccount(Gamertag, PassportMemberName, PassportPassword, PassportPuid, PassportMemberNameOfParent, PassportPasswordOfParent, PassportPuidOfParent, MarkWithWebActivity, Gold, DateTime.UtcNow.AddYears(-Age));
		}

		#endregion	// public CHILD user creation methods

		#region public friends setup methods

		/// <summary>
		/// Makes friends of two users
		/// </summary>
		/// <param name="requestor">The user sending the friend request</param>
		/// <param name="friend">The user accepting the friend request</param>
		public static void MakeFriend (XeUser requestor, XeUser friend)
		{
            MakeFriend(requestor.Gamertag, requestor.UserPuid, friend.Gamertag, friend.UserPuid);
		}

		/// <summary>
		/// Makes friends of two users
		/// </summary>
		/// <param name="requestor">The user sending the friend request</param>
		/// <param name="friend">The user accepting the friend request</param>
		public static void MakeFriend (XeUser requestor, Owner friend)
		{
            MakeFriend(requestor.Gamertag, requestor.UserPuid, friend.gamertag, friend.UserPuid);
		}
        
		internal static void MakeFriend (string gamerTag1, UInt64 userPuid1, string gamerTag2, UInt64 userPuid2)
		{
			// Friends management is handled through FriendsCommon...
			FriendsCommon FC = new FriendsCommon ();

			// ... but only works with PNUsers
			PNUser pnRequestor = new PNUser (gamerTag1, userPuid1);
			PNUser pnFriend = new PNUser (gamerTag2, userPuid2);

			// Time for some magic...
			FC.MakeFriend (pnRequestor, pnFriend);
		}
        
		#endregion	
	}
}

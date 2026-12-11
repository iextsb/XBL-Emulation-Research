using System;
using System.Collections;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using ServerTestFramework;
using System.Net;
using ServerTestFramework.LiveService;
using xonline.common.config;
using xonline.common.sql.sqlclient;
using xonline.common.service;

namespace ServerTestFramework.LiveService.UserSettings
{

	public class PROFILE_FLG
	{
		// these are the enforcement bits applied to the setting ids
		public static  int XPROFILE_SETTING_ENFORCE_ACTIVITY     = 0x01;
		public static  int  XPROFILE_SETTING_ENFORCE_UCC         = 0x02;
		public static  int XPROFILE_SETTING_ENFORCE_FRIENDS_ONLY = 0x04;
        public static  int XPROFILE_SETTING_TRANSIENT_ONLY       = 0x08;
		        
		public static int XPROFILE_SETTING_ENFORCE_CONSOLE_RO = 0x10;
		public static int XPROFILE_SETTING_ENFORCE_WEB_RO     = 0x20;
		public static int XPROFILE_SETTING_ENFORCE_TITLE_RO   = 0x40;
		public static int XPROFILE_SETTING_ENFORCE_NOT_SHARED = 0x80;

        public const uint XPROFILE_SETTING_ENFORCE_VIDEO = 0x100;
		        
		// these are the permissions users can select for themselves
		public static byte XPROFILE_PERMISSION_SHARE_ACTIVITY_NOONE   = 0x01;
		public static byte XPROFILE_PERMISSION_SHARE_ACTIVITY_FRIENDS = 0x02;
		public static byte XPROFILE_PERMISSION_SHARE_UCC_NOONE        = 0x04;
		public static byte XPROFILE_PERMISSION_SHARE_UCC_FRIENDS      = 0x08;
        public static byte XPROFILE_PERMISSION_SHARE_MUSIC_NOONE      = 0x10;
        public static byte XPROFILE_PERMISSION_SHARE_MUSIC_FRIENDS    = 0x20;

        // New for XPROFILE_VIDEO_METADATA 
        public static byte XPROFILE_PERMISSION_SHARE_VIDEO_OPTION     = 0x40;
        public static byte XPROFILE_PERMISSION_SHARE_VIDEO_EVERYONE   = 0x80;

		        
		public static uint XPROFILE_PERMISSIONS             = 0x10040000;
	}


	public class ProfileDefs
	{
            //deprecated: please use the profile defs below that start with XPROFILE
		public static uint GAMER_TYPE					= 0x10040001;
		public static uint GAMER_ZONE					= 0x10040004;
		public static uint CONTROLLER_INVERSION			= 0x10040002;
		public static uint GAMER_TILE_PATH				= 0x4064000F;
		public static uint GAMER_RATING					= 0x5004000B;
		public static uint GAMER_MOTTO					= 0x402C0011;
		
		public static uint GAMER_CRED					= 0x10040006;
		public static uint TITLE_CRED_EARNED			= 0x10040038;
		public static uint ACHIEVEMENTS_EARNED			= 0x10040013;
		public static uint TITLE_ACHIEVEMENTS_EARNED	= 0x10040039;
              public static uint GAMERCARD_TITLES_PLAYED      = 0x10040012;
		


		// public static uint XPROFILE_GAMER_TIER                       = 0x1004003a;
		// public static uint XPROFILE_GAMERCARD_PICTURE_KEY            = 0x4064000F;
		// public static uint XPROFILE_GAMERCARD_PERSONAL_PICTURE       = 0x40640010;
		//this one was named differently, leaving so as to not break previous tests that might use this
		public static uint XPROFILE_SETTING_CONTROLLER_VIBRATION     = 0x10040003;

        //copied over on 1/10/08 from statsprot.cs
        public static uint XPROFILE_PERMISSIONS                          = 0x10040000;
        public static uint XPROFILE_GAMER_TYPE                           = 0x10040001;
        public static uint XPROFILE_GAMER_YAXIS_INVERSION                = 0x10040002;
        public static uint XPROFILE_OPTION_CONTROLLER_VIBRATION          = 0x10040003;
        public static uint XPROFILE_TITLE_SPECIFIC1                      = 0x63E83FFF;
        public static uint XPROFILE_TITLE_SPECIFIC2                      = 0x63E83FFE;
        public static uint XPROFILE_TITLE_SPECIFIC3                      = 0x63E83FFD;
        public static uint XPROFILE_GAMERCARD_ZONE                       = 0x10040004;
        public static uint XPROFILE_GAMERCARD_REGION                     = 0x10040005;
        public static uint XPROFILE_GAMERCARD_CRED                       = 0x10040006;
        public static uint XPROFILE_GAMER_PRESENCE_USER_STATE            = 0x10040007;
        public static uint XPROFILE_GAMERCARD_HAS_VISION                 = 0x10040008;
        public static uint XPROFILE_GAMERCARD_REP                        = 0x5004000B;
        public static uint XPROFILE_OPTION_VOICE_MUTED                   = 0x1004000C;
        public static uint XPROFILE_OPTION_VOICE_THRU_SPEAKERS           = 0x1004000D;
        public static uint XPROFILE_OPTION_VOICE_VOLUME                  = 0x1004000E;
        public static uint XPROFILE_GAMERCARD_PICTURE_KEY                = 0x4064000F;
        public static uint XPROFILE_GAMERCARD_PERSONAL_PICTURE           = 0x40640010;
        public static uint XPROFILE_GAMERCARD_MOTTO                      = 0x402C0011;
        public static uint XPROFILE_GAMERCARD_TITLES_PLAYED              = 0x10040012;
        public static uint XPROFILE_GAMERCARD_ACHIEVEMENTS_EARNED        = 0x10040013;
        public static uint XPROFILE_GAMER_DIFFICULTY                     = 0x10040015;
        public static uint XPROFILE_GAMER_CONTROL_SENSITIVITY            = 0x10040018;
        public static uint XPROFILE_GAMER_PREFERRED_COLOR_FIRST          = 0x1004001d;
        public static uint XPROFILE_GAMER_PREFERRED_COLOR_SECOND         = 0x1004001e;
        public static uint XPROFILE_GAMER_ACTION_AUTO_AIM                = 0x10040022;
        public static uint XPROFILE_GAMER_ACTION_AUTO_CENTER             = 0x10040023;
        public static uint XPROFILE_GAMER_ACTION_MOVEMENT_CONTROL        = 0x10040024;
        public static uint XPROFILE_GAMER_RACE_TRANSMISSION              = 0x10040026;
        public static uint XPROFILE_GAMER_RACE_CAMERA_LOCATION           = 0x10040027;
        public static uint XPROFILE_GAMER_RACE_BRAKE_CONTROL             = 0x10040028;
        public static uint XPROFILE_GAMER_RACE_ACCELERATOR_CONTROL       = 0x10040029;
        public static uint XPROFILE_GAMERCARD_TITLE_CRED_EARNED          = 0x10040038;
        public static uint XPROFILE_GAMERCARD_TITLE_ACHIEVEMENTS_EARNED  = 0x10040039;
        public static uint XPROFILE_GAMER_TIER                           = 0x1004003A;
        public static uint XPROFILE_MESSENGER_SIGNUP_STATE               = 0x1004003B;
        public static uint XPROFILE_MESSENGER_AUTO_SIGNIN                = 0x1004003C;
        public static uint XPROFILE_SAVE_WINDOWS_LIVE_PASSWORD           = 0x1004003D;
        public static uint XPROFILE_FRIENDSAPP_SHOW_BUDDIES              = 0x1004003E;
        public static uint XPROFILE_GAMERCARD_SERVICE_TYPE_FLAGS         = 0x1004003F;
        public static uint XPROFILE_GAMERCARD_USER_NAME                  = 0x41040040;
        public static uint XPROFILE_GAMERCARD_USER_LOCATION              = 0x40520041;
        public static uint XPROFILE_GAMERCARD_USER_URL                   = 0x41900042;
        public static uint XPROFILE_GAMERCARD_USER_BIO                   = 0x43E80043;
        public static uint XPROFILE_GAMERCARD_AVATAR_INFO_1              = 0x63E80044;
        public static uint XPROFILE_GAMERCARD_AVATAR_INFO_2              = 0x63E80045;
        public static uint XPROFILE_GAMERCARD_PARTY_INFO                 = 0x61000046;
        public static uint XPROFILE_VIDEO_METADATA                       = 0x6020004A;


        // Web-only settings
        public static uint WEB_EMAIL_FORMAT                              = 0x10042000;
        public static uint WEB_FLAGS                                     = 0x10042001;
        public static uint WEB_SPAM                                      = 0x10042002;
        public static uint WEB_FAVORITE_GENRE                            = 0x10042003;
        public static uint WEB_FAVORITE_GAME                             = 0x10042004;
        public static uint WEB_FAVORITE_GAME1                            = 0x10042005;
        public static uint WEB_FAVORITE_GAME2                            = 0x10042006;
        public static uint WEB_FAVORITE_GAME3                            = 0x10042007;
        public static uint WEB_FAVORITE_GAME4                            = 0x10042008;
        public static uint WEB_FAVORITE_GAME5                            = 0x10042009;
        public static uint WEB_PLATFORMS_OWNED                           = 0x1004200a;
        public static uint WEB_CONNECTION_SPEED                          = 0x1004200b;
        public static uint WEB_FLASH                                     = 0x1004200c;
        public static uint WEB_VIDEO_PREFERENCE                          = 0x1004200d;

        // Argo/Crux settings
        public static uint XPROFILE_CRUX_MEDIA_PICTURE                   = 0x406403E8;
        public static uint XPROFILE_CRUX_MEDIA_STYLE1                    = 0x100403EA;
        public static uint XPROFILE_CRUX_MEDIA_STYLE2                    = 0x100403EB;
        public static uint XPROFILE_CRUX_MEDIA_STYLE3                    = 0x100403EC;
        public static uint XPROFILE_CRUX_TOP_ALBUM1                      = 0x100403ED;
        public static uint XPROFILE_CRUX_TOP_ALBUM2                      = 0x100403EE;
        public static uint XPROFILE_CRUX_TOP_ALBUM3                      = 0x100403EF;
        public static uint XPROFILE_CRUX_TOP_ALBUM4                      = 0x100403F0;
        public static uint XPROFILE_CRUX_TOP_ALBUM5                      = 0x100403F1;
        public static uint XPROFILE_CRUX_OFFLINE_ID                      = 0x603403F2;
        public static uint XPROFILE_CRUX_BKGD_IMAGE                      = 0x100403F3;
        public static uint XPROFILE_CRUX_LAST_CHANGE_TIME                = 0x700803F4;
        public static uint XPROFILE_CRUX_TOP_MUSIC                       = 0x60A803F5;
        public static uint XPROFILE_CRUX_MEDIA_MOTTO                     = 0x410003F6;
        public static uint XPROFILE_CRUX_TOP_MEDIAID1                    = 0x601003F7;
        public static uint XPROFILE_CRUX_TOP_MEDIAID2                    = 0x601003F8;
        public static uint XPROFILE_CRUX_TOP_MEDIAID3                    = 0x601003F9;
        public static uint XPROFILE_CRUX_BIO                             = 0x43E803FA;
        public static uint XPROFILE_CRUX_BG_SMALL_PUBLIC                 = 0x406403FD;
        public static uint XPROFILE_CRUX_BG_LARGE_PUBLIC                 = 0x406403FE;

        // Bit defines for XPROFILE_GAMER_TYPE
        public static uint XPROFILE_GAMER_TYPE_TEAM                      = 0x00000001;
        public static uint XPROFILE_GAMER_TYPE_CHEATER                   = 0x00000002;

        // Service Types
        // (service type flag) = 0x1 << (service type id)
        // service type ids are found in t_service_types
        // 1 = Xbox Live
        // 2 = Zune
        public static uint XPROFILE_SERVICE_TYPE_FLAG_XBOX = 0x2;
        public static uint XPROFILE_SERVICE_TYPE_FLAG_ZUNE = 0x4;

        //end of 1/10/08 copy from statsprot.cs

        public static uint[] XPROFILE_GAMERCARD_SETTINGS = {XPROFILE_GAMER_TYPE, XPROFILE_GAMERCARD_PICTURE_KEY, XPROFILE_GAMERCARD_CRED, XPROFILE_GAMERCARD_ZONE, XPROFILE_GAMERCARD_REP, XPROFILE_GAMERCARD_MOTTO, XPROFILE_GAMERCARD_REGION, XPROFILE_GAMER_TIER};
        public static uint[] XPROFILE_NAME_MOTTO_SETTINGS = {XPROFILE_GAMERCARD_USER_NAME, XPROFILE_GAMERCARD_MOTTO};
        public static uint[] XPROFILE_EXTENDED_PROFILE_SETTINGS = {XPROFILE_GAMERCARD_USER_NAME, XPROFILE_GAMERCARD_USER_LOCATION, XPROFILE_GAMERCARD_USER_BIO};
        public static uint[] XPROFILE_XBOXCOM_SMALL_GAMERCARD = {XPROFILE_GAMER_TYPE,XPROFILE_GAMERCARD_ZONE,XPROFILE_GAMERCARD_REGION, XPROFILE_GAMERCARD_CRED, XPROFILE_GAMER_TIER, XPROFILE_GAMERCARD_MOTTO, XPROFILE_GAMERCARD_USER_LOCATION, XPROFILE_GAMERCARD_PICTURE_KEY,XPROFILE_GAMERCARD_USER_NAME, XPROFILE_GAMERCARD_USER_URL, XPROFILE_GAMERCARD_USER_BIO, XPROFILE_GAMERCARD_REP};
        public static uint[] XPROFILE_XBOXCOM_LARGE_GAMERCARD = {0x10040000, 0x10040001, 0x10040004, 0x10040005, 0x10040006, 0x1004003a, 0x10042000, 0x10042001, 0x10042002, 0x10042003, 0x10042004, 0x10042005, 0x10042006, 0x10042007, 0x10042008, 0x10042009, 0x1004200a, 0x1004200b, 0x1004200c, 0x1004200d, 0x402c0011, 0x40520041, 0x4064000f, 0x41040040,0x41900042,0x43e80043,0x5004000b};
        public static uint[] XPROFILE_XBOXCOM_GAMERTILE = {XPROFILE_GAMERCARD_PICTURE_KEY, XPROFILE_GAMERCARD_CRED, XPROFILE_GAMERCARD_ZONE};
        public static uint[] XPROFILE_TITLE_OVERRIDE_SETTINGS = {XPROFILE_TITLE_SPECIFIC1, XPROFILE_TITLE_SPECIFIC2, XPROFILE_TITLE_SPECIFIC3, XPROFILE_GAMERCARD_PICTURE_KEY, XPROFILE_GAMER_DIFFICULTY}; //always with 1 user
        
	}

	/// <summary>
	/// Summary description for XRLReadSettings.
	/// </summary>
	public class SettingIds
    {
        private static Hashtable _settingIds = null;
        
        public static void ValidateList(uint[] ids)
        {
            if (_settingIds == null)
            {
                LoadSettingIds();
            }
            
            foreach (uint id in ids)
            {
                if (!_settingIds.Contains(id))
                {
                    throw new Exception( "The Setting ID 0x" + id.ToString("X") + " is unknown.");
                }
            }
        }
        
        public static void ValidateList(UserSetting[] settings)
        {
            if (_settingIds == null)
            {
                LoadSettingIds();
            }
            
            foreach (UserSetting setting in settings)
            {
                if (!_settingIds.Contains(setting.SettingId))
                {
                    throw new Exception("The Setting ID 0x" + setting.SettingId.ToString("X") + " is unknown.");
                }
            }
        }
        
        public static SettingInfo Item(uint id)
        {
            if (_settingIds == null)
            {
                LoadSettingIds();
            }
            
            return (SettingInfo)_settingIds[id];
        }

        public static bool isValidSettingID(uint id)
        {
            if (Item(id) == null)
            {
                return false;
            }
            return true;
        }
            
            
        private static void LoadSettingIds()
        {
            Hashtable ids = new Hashtable();
            using (SqlClient cmd = new SqlClient(Interface.npdb))
            {
                cmd.StoredProc = "p_stats_get_setting_ids";
                SqlDataReader reader = cmd.Execute();
                
                while (reader.Read())
                {
                    SettingInfo setting = new SettingInfo();
                    
                    setting.Id = (uint)(int)reader["i_setting_id"];
                    setting.Name = (string)reader["vc_name"];
                    setting.Location = (string)reader["vc_location"];
                    setting.Permissions = (uint)(int)reader["i_permission_flags"];
                    
                    ids[setting.Id] = setting;
                }    
            }
            
            _settingIds = ids;                    
        }
        
        public static void Flush()
        {
            _settingIds = null;
        }    
    }
    
    public class SettingInfo
    {
        public uint Id;
        public string Name;
        public string Location;
        public uint Permissions;
        
        public bool IsConsoleWritable()
        {
            return ((Permissions & XOn.XPROFILE_SETTING_ENFORCE_CONSOLE_RO) == 0);
        }   
        
        public bool IsWebWritable()
        {
            return ((Permissions & XOn.XPROFILE_SETTING_ENFORCE_WEB_RO) == 0);
        }
    
        public bool IsTitleWritable()
        {
            return ((Permissions & XOn.XPROFILE_SETTING_ENFORCE_TITLE_RO) == 0);
        }
    }
	public class ReadSettingsRequest : XRLPayload
	{
		[XRLPayloadFld(IsTitleId=true)]
		public uint TitleId;
		[XRLPayloadFld(IsUPuid=true)]
		public ulong UserId;
        public ushort ForUserIdsLen;
		public ulong[] ForUserIds;
        public ushort SettingIdsLen;
		public uint[] SettingIds;
		[WireInfo(Serialize=false)]
		public AuthModify Modifyflag = AuthModify.None;

		public override void ManualPopulateSlot()
		{
			PopulateSlot(ref Slot);

			if(Modifyflag == AuthModify.Change_Title)
			{
				Slot.titleId+=10;
			}
			else if(Modifyflag == AuthModify.Change_Title_PUB)
			{
				Slot.titleId+=0xFFF00000;
			}
			else if (Modifyflag == AuthModify.Change_User)
			{
				Slot.userPuid0+=10;
				Slot.userPuid1+=10;
				Slot.userPuid2+=10;
				Slot.userPuid3+=10;

			}
			else if (Modifyflag == AuthModify.Read_Activity_FriendOnly)
			{
				Slot.UnsetPrivilege(viewFlags.XONLINE_PRIVILEGE_PROFILE_VIEWING);
				Slot.SetPrivilege(viewFlags.XONLINE_PRIVILEGE_PROFILE_VIEWING_FRIENDS_ONLY);			
			}
			else if (Modifyflag == AuthModify.Read_Activity_None)
			{
				Slot.UnsetPrivilege(viewFlags.XONLINE_PRIVILEGE_PROFILE_VIEWING);
				Slot.UnsetPrivilege(viewFlags.XONLINE_PRIVILEGE_PROFILE_VIEWING_FRIENDS_ONLY);
			}
			else if (Modifyflag == AuthModify.Read_UCC_Friends)
			{
				Slot.UnsetPrivilege(viewFlags.XPRIVILEGE_USER_CREATED_CONTENT);
				Slot.SetPrivilege(viewFlags.XPRIVILEGE_USER_CREATED_CONTENT_FRIENDS_ONLY);			
			}
			else if (Modifyflag == AuthModify.Read_UCC_None)
			{
				Slot.UnsetPrivilege(viewFlags.XPRIVILEGE_USER_CREATED_CONTENT);
				Slot.UnsetPrivilege(viewFlags.XPRIVILEGE_USER_CREATED_CONTENT_FRIENDS_ONLY);
			}
		/*	else if (Modifyflag == AuthModify.Read_Activity_All)
			{
				Slot.SetPrivilege(viewFlags.XONLINE_PRIVILEGE_PROFILE_VIEWING);
				Slot.UnsetPrivilege(viewFlags.XONLINE_PRIVILEGE_PROFILE_VIEWING_FRIENDS_ONLY);
			}
			*/
			

			ManualSlotSetup=true;
		}


		public ReadSettingsRequest(uint title , ulong user ,ulong[] friends,uint[] settingids)
		{
			TitleId=title;
			UserId =user;
			ForUserIds=friends;
			SettingIds=settingids;


		}

		public ReadSettingsRequest(uint title , ulong user ,ulong[] friends,ushort flen,uint[] settingids,ushort slen)
		{
			TitleId=title;
			UserId =user;
			ForUserIdsLen= flen;
			ForUserIds=friends;
			SettingIdsLen=slen;
			SettingIds=settingids;
			this.ManualArraySize=true;


		}

		protected override string GetServiceName()
		{
			return "/xstats/readsettings.ashx";
		}

		public new ReadSettingsResponse Execute()
		{
			System.Threading.Thread.Sleep(100);
			ReadSettingsResponse resp= null;

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			ManualPopulateSlot();

            // This fixes the problem for Read Avatar Pic which triggers off the Schema Ver header being greater than 4.4
            if (!this.CustomHeader.Contains("X-Schema-Ver:"))
                this.CustomHeader += "X-Schema-Ver:" + WireInfoAttribute.VersionToString(this.SchemaVersion) + "\r\n";

			bool bRet=InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.profilefd),reqStream);

			if( (xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)) )
			{
				if (xAct.ResponseContents.Length>0)
					resp = (ReadSettingsResponse)new ReadSettingsResponse().ReadBytes(xAct.ResponseContents);

			}
			else
			{
				resp = (ReadSettingsResponse)new ReadSettingsResponse();
				resp.XError=xAct.XErr;
			}


			return resp;


		}

		public  ReadSettingsResponse ExecuteInt()
		{

			System.Threading.Thread.Sleep(100);
			IPEndPoint endpoint = Global.XEnv.GetVirtualInterface(VirtualInterface.profilefd_int);

			ReadSettingsResponse resp= null;

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			//Conversions
			ulong requestId = (ulong)new Random().NextDouble() * 0xffffffffffffffff;
			byte [] addr = endpoint.Address.GetAddressBytes();
			uint ip=0;
			for(int i = 0; i < addr.Length; i++) ip = (ip << 8) + addr[i];


			HTTPAuthData authData = new HTTPAuthData((ushort) endpoint.Port,ip,requestId,UserId,this.TitleId,(uint)XOService.Stats,0);
			CustomHeader= HTTPAuthData.HTTP_HEADER_AUTH_DATA +":"+authData.GetBase64EncodedString()+"\r\n";
            

			bool bRet=InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.profilefd_int),reqStream);

			if( (xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)) )
			{
				if (xAct.ResponseContents.Length>0)
					resp = (ReadSettingsResponse)new ReadSettingsResponse().ReadBytes(xAct.ResponseContents);

			}
			else
			{
				resp = (ReadSettingsResponse)new ReadSettingsResponse();
				resp.XError=xAct.XErr;
			}


			return resp;


		}

	}

	public class ReadSettingsResponse : WireData
	{
		public ushort SettingsLen;
        public UserSetting[] Settings;
		[WireInfo(Serialize=false)]
		public uint XError;

	}


}

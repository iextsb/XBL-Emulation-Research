using System;
using System.IO;
using ServerTestFramework;
using System.Net;
using ServerTestFramework.LiveService;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.UserSettings
{
	public class UserTitle : WireData,IComparable
	{
		public uint TitleId = 0;
		public ushort TitleNameLen = 0;
		public string TitleName = "";
		public DateTime LastPlayed = DateTime.MinValue;
		public uint NumCreds = 0;
		public ushort NumAchievements = 0;
		public ushort TotalAchievements = 0;
		public uint TotalCred = 0;
		public uint Sequence = 0;
        public byte HasExtendedData = 0;
        public byte TitleType = 0;
        public ushort PlatformFlags = 0;

		public UserTitle() {}
		public UserTitle(uint titleId, DateTime lastPlayed, uint creds, ushort achievements, uint _Sequence)
		{
            TitleId = titleId;
            LastPlayed = lastPlayed;
            NumCreds = creds;
            NumAchievements = achievements;
            Sequence = _Sequence;
		}

		public int CompareTo(object obj)
		{
			return ((UserTitle)obj).Sequence.CompareTo(Sequence);
		}

        public override bool Equals(Object obj)
        {
            bool retval= false;
            if (TitleId == ((UserTitle)obj).TitleId)
                retval = true;
            return retval;
        }

        public override int GetHashCode()
        {
            return (int)TitleId;
        }

        public void SetPlatformFlag(uint xplatformid, bool value)
        {
            uint xprofileid = XOnPlatformToXProfilePlatform(xplatformid);
            ushort mask = (ushort)(1 << (int)xprofileid);
            PlatformFlags &= (ushort)~mask;
            PlatformFlags |= (ushort)(value ? mask : 0);
        }

        public bool HasPlatformFlag(uint xplatformid)
        {
            uint xprofileid = XOnPlatformToXProfilePlatform(xplatformid);
            ushort mask = (ushort)(1 << (int)xprofileid);
            return (PlatformFlags & mask) != 0;
        }

        public bool ShouldAppearInUserHistory()
        {
            if (TotalAchievements > 0) return true;  // title has achievements, so it must be public.

            if (HasExtendedData == 0) return true;  // no extended data to base on.  can't do any further filtering.

            // for anything that's made it this far, filter out title type (system, demo, app).
            if (TitleType == XOn.TITLE_TYPE_SYSTEM) return false;
            if (TitleType == XOn.TITLE_TYPE_DEMO) return false;
            if (TitleType == XOn.TITLE_TYPE_APPLICATION) return false;

            // else
            return true;
        }

        // Platform conversion stuff
        private const uint XPROFILE_PLATFORM_TYPE_360 = 1;
        private const uint XPROFILE_PLATFORM_TYPE_PC = 2;
        private const uint XPROFILE_PLATFORM_TYPE_MOBILE = 3;
        private const uint XPROFILE_PLATFORM_TYPE_WEB_GAMES = 4;

        private static uint XOnPlatformToXProfilePlatform(uint xop)
        {
            switch (xop)
            {
                case XOn.XPLT_XBOX360:
                    return XPROFILE_PLATFORM_TYPE_360;
                case XOn.XPLT_PC:
                    return XPROFILE_PLATFORM_TYPE_PC;
                case XOn.XPLT_MOBILE:
                    return XPROFILE_PLATFORM_TYPE_MOBILE;
                case XOn.XPLT_WEB_GAMES:
                    return XPROFILE_PLATFORM_TYPE_WEB_GAMES;
                default:
                    return 0;
            }
        }

        private static uint XProfilePlatformToXOnPlatform(uint xpp)
        {
            switch (xpp)
            {
                case XPROFILE_PLATFORM_TYPE_360:
                    return XOn.XPLT_XBOX360;
                case XPROFILE_PLATFORM_TYPE_PC:
                    return XOn.XPLT_PC;
                case XPROFILE_PLATFORM_TYPE_MOBILE:
                    return XOn.XPLT_MOBILE;
                case XPROFILE_PLATFORM_TYPE_WEB_GAMES:
                    return XOn.XPLT_WEB_GAMES;
                default:
                    return 0;
            }
        }
	}
 
	public class SyncTitlesRequest : XRLPayload
	{
		[XRLPayloadFld(IsUPuid=true)]
		public ulong UserId = 0;
		public ushort LocaleId = 1033; // en-US
		public ushort StartingIndex = 0;
		public DateTime Version = DateTime.MinValue;
		public ushort TitlesLen = 0;
		public UserTitle[] Titles = null;

		[WireInfo(Serialize=false)]
		public AuthModify Modifyflag = AuthModify.None;

		

		public override void ManualPopulateSlot()
		{
			PopulateSlot(ref Slot);
			

			if(Modifyflag == AuthModify.Change_Title)
			{
				Slot.titleId+=10;
			}
			else if (Modifyflag == AuthModify.Change_User)
			{
				Slot.userPuid0+=10;
				Slot.userPuid1+=10;
				Slot.userPuid2+=10;
				Slot.userPuid3+=10;

			}
			ManualSlotSetup =true;
			
		}

		public SyncTitlesRequest(ulong userId, DateTime version ,UserTitle[] titles,ushort _StartingIndex)
		{
			UserId = userId;
			Version = version;
			Titles=titles;
			StartingIndex=_StartingIndex;
			
		} 

		public SyncTitlesRequest(ulong userId, DateTime version ,UserTitle[] titles)
		{
			UserId = userId;
			Version = version;
			Titles=titles;
			
		} 

		public SyncTitlesRequest(ulong userId,ushort Locale, DateTime version ,UserTitle[] titles)
		{
			LocaleId=  Locale;
			UserId = userId;
			Version = version;
			Titles=titles;
		} 
   
		public new SyncTitlesResponse Execute()
		{

			SyncTitlesResponse resp= null;

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			if(Modifyflag != AuthModify.None)
				ManualPopulateSlot();

			bool bRet=InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.progressfd),reqStream);

			if( (xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)) )
			{
				if (xAct.ResponseContents.Length>0)
					resp = (SyncTitlesResponse)new SyncTitlesResponse().ReadBytes(xAct.ResponseContents);

			}
			else
			{
				resp = (SyncTitlesResponse)new SyncTitlesResponse();
				resp.XError=xAct.XErr;
			}


			return resp;


		}
        

		public  SyncTitlesResponse ExecuteInt()
		{

			SyncTitlesResponse resp= null;

			MemoryStream reqStream = new MemoryStream( 512 );
			WriteStream( reqStream );

			// HTTPAUTH
			IPEndPoint endpoint = Global.XEnv.GetVirtualInterface(VirtualInterface.progressfd_int);
			uint title= 50;
			ulong user = UserId;
			ulong requestId = (ulong)new Random().NextDouble() * 0xffffffffffffffff;
			byte [] addr = endpoint.Address.GetAddressBytes();
			uint ip=0;
			for(int i = 0; i < addr.Length; i++) ip = (ip << 8) + addr[i];
			

			HTTPAuthData authData = new HTTPAuthData((ushort) endpoint.Port,ip,requestId,user,title,(uint)XOService.Stats,0);
			CustomHeader= HTTPAuthData.HTTP_HEADER_AUTH_DATA +":"+authData.GetBase64EncodedString()+"\r\n";

			bool bRet=InternalExecute(endpoint,reqStream);

			if( (xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)) )
			{
				if (xAct.ResponseContents.Length>0)
					resp = (SyncTitlesResponse)new SyncTitlesResponse().ReadBytes(xAct.ResponseContents);

			}
			else
			{
				resp = (SyncTitlesResponse)new SyncTitlesResponse();
				resp.XError=xAct.XErr;
			}


			return resp;


		}
        
        
		
		protected override string GetServiceName()
		{
			return "/xstats/synctitles.ashx";
		}
	}        
 
    
	public class SyncTitlesResponse : WireData
	{
		public DateTime Version = DateTime.MinValue;
		 public ushort TotalTitles = 0;
    	public ushort TitlesLen = 0;
		public UserTitle[] Titles = null;
		[WireInfo(Serialize=false)]
		public uint XError;
	} 
 
	
}

using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using ServerTestFramework;
using System.Net;
using xonline.common.config;
using ServerTestFramework.LiveService.UserSettings;
using ServerTestFramework.LiveService.FakeSG;
using xonline.common.service;

namespace ServerTestFramework.LiveService.Achievement
{
    public class achievementflags
    {
        public static uint XACHIEVEMENT_DETAILS_MASK_TYPE          = 0x00000007;
        public static uint XACHIEVEMENT_DETAILS_SHOWUNACHIEVED     = 0x00000008;
        public static uint XACHIEVEMENT_DETAILS_ACHIEVED_ONLINE    = 0x00010000;
        public static uint XACHIEVEMENT_DETAILS_ACHIEVED           = 0x00020000;

        public const int XACHIEVEMENT_DETAILS_PLATFORM_MASK = 0x00700000;
        public const int XACHIEVEMENT_DETAILS_PLATFORM_SHIFT = 20;

        // From Common.Protocol
        public static int SetPlatformTypeInFlags(int existingFlags, int platformType)
        {
            int newFlags = existingFlags & ~XACHIEVEMENT_DETAILS_PLATFORM_MASK;

            int achFlag = MapPlatformTypeFlags(platformType);

            newFlags |= achFlag & XACHIEVEMENT_DETAILS_PLATFORM_MASK;

            return (newFlags);
        }
        // Function added to map the XPL_* platform flags to the XACHIEVEMENT_DETAILS_* flags
        // which was needed when we added Windows Mobile and WebGames Platforms that can now earn achievements
        public static int MapPlatformTypeFlags(int platformType)
        {
            uint achFlag = 0;

            switch (platformType)
            {
                case xonline.common.service.XOn.XPLT_XBOX360:
                    achFlag = xonline.common.service.XOn.XACHIEVEMENT_DETAILS_PLATFORM_360;
                    break;
                case xonline.common.service.XOn.XPLT_PC:
                    achFlag = xonline.common.service.XOn.XACHIEVEMENT_DETAILS_PLATFORM_PC;
                    break;
                case xonline.common.service.XOn.XPLT_MOBILE:
                    achFlag = xonline.common.service.XOn.XACHIEVEMENT_DETAILS_PLATFORM_MOBILE;
                    break;
                case xonline.common.service.XOn.XPLT_WEB_GAMES:
                    achFlag = xonline.common.service.XOn.XACHIEVEMENT_DETAILS_PLATFORM_WEB_GAMES;
                    break;
                default:
                    break;
            }
            return (int)achFlag;
        }
    }

    public class AchievConst
    {
        public static DateTime MinDateTime = new DateTime(2002, 11, 15);
        public static ushort MAX_Achievement = 32;
    }

    public class AchievementWD : WireData ,IComparable
    {
        public uint  AchievementId = 0;
        public DateTime Achieved   = AchievConst.MinDateTime;
        public uint  SortIndex     = 0;   //aka the sequence number.
        public int   Flags         = 0;
        public byte  Type          = 0;
        public int   Cred          = 0;
        public uint  ImageId       = 0;
        public byte TitleLen       = 0;
        public string Title        = "";
        
        public byte DescriptionLen = 0;
        public string Description  = "";

        public byte HowToLen       = 0;
        public string HowTo        = "";
        
        public byte NextIdsLen     = 0;
        public uint[] NextIds      = null;
        
        public byte ReplaceIdsLen  = 0;
        public uint[] ReplaceIds      = null;

        //these items are not part of the actual WireData, and are here solely to aid with testing.
        [WireInfo(Serialize=false)]
        public DateTime Dt_updated = DateTime.UtcNow;

        //max and min sync time represent a window.  All offline achievements earned are known to
        //occur in this window between two points of being online.  This represents the last time
        //you were online, and the time before that.
        [WireInfo(Serialize=false)]
        public DateTime minSyncTime = DateTime.FromFileTime(0);  //The last time a sync occurred.  This
                                                          //is to remain the win32 min time, as it is unused at
                                                          //the moment.

        [WireInfo(Serialize=false)]
        public DateTime maxSyncTime = DateTime.FromFileTime(0);  //The most recent time a sync occurred.


        public AchievementWD()
        {
        }

        public int CompareTo(object obj)
        {
            //The order should be:
            //max_time, min_time, sequence number

            int retval= ((AchievementWD)obj).maxSyncTime.ToFileTimeUtc().CompareTo(maxSyncTime.ToFileTimeUtc());
            if(retval == 0) {  //if that's the same, try the min time.
                retval= ((AchievementWD)obj).minSyncTime.ToFileTimeUtc().CompareTo(minSyncTime.ToFileTimeUtc());
                if (retval == 0) { //if *that's* the same, try using the SortIndex(aka sequence number)
                    retval= ((AchievementWD)obj).SortIndex.CompareTo(SortIndex);
                }
            }
            return retval;
        }

        public AchievementWD(uint achievementId, uint sortidx)
        {
            this.AchievementId = achievementId;
            this.SortIndex      = sortidx;
            // Assume Achievement from a 360 Platform if not specified
            this.Flags = achievementflags.SetPlatformTypeInFlags((int)(achievementflags.XACHIEVEMENT_DETAILS_ACHIEVED | achievementflags.XACHIEVEMENT_DETAILS_ACHIEVED_ONLINE), xonline.common.service.XOn.XPLT_XBOX360);
        }

        public AchievementWD(uint achievementId, uint sortidx, int flags)
        {
            this.AchievementId = achievementId;
            this.SortIndex      = sortidx;
            this.Flags         = flags | (int)achievementflags.XACHIEVEMENT_DETAILS_ACHIEVED_ONLINE;

            // Check if Platform is Set
            //if ((this.Flags & (achievementflags.XACHIEVEMENT_DETAILS_PLATFORM_MASK << achievementflags.XACHIEVEMENT_DETAILS_PLATFORM_SHIFT)) == 0x0)
            if ((this.Flags & achievementflags.XACHIEVEMENT_DETAILS_PLATFORM_MASK) == 0x0)
            {
                // No Platform flag, so set to 360 as Default
                this.Flags = achievementflags.SetPlatformTypeInFlags(this.Flags, xonline.common.service.XOn.XPLT_XBOX360);
            }
        }

        public override bool Equals(object obj)
        {
            bool retval = false;
            if(AchievementId == ((AchievementWD)obj).AchievementId)
                retval= true;

            return retval;
        }

        public override int GetHashCode()
        {
            return (int)(AchievementId);
        }

        //Record the time this achievement was synced.  For now, this will only affect the maxTime.
        public void RecordSyncTime(DateTime synced) {
            this.maxSyncTime = synced;
        }

    }


    public class AchievementEnumComparer : IComparer
    {
        //this only works on AchievementEnums.  Note that the legacy code has the two arguments flipped.
        public int Compare(object x,object y)
        {
            return ((AchievementWD)x).CompareTo((AchievementWD)y);
/*
  int retval= ((int)((AchievementWD)y).SortIndex).CompareTo((int)((AchievementWD)x).SortIndex);
  if (retval == 0)
  retval = ((AchievementWD)y).Dt_updated.ToFileTimeUtc().CompareTo(((AchievementWD)x).Dt_updated.ToFileTimeUtc());
  return retval;
*/
        }
    }

    /// <summary>
    /// Summary description for XRLSyncAchievements.
    /// </summary>
    public class XRLSyncAchievements :XRLPayload
    {
        [XRLPayloadFld(IsTitleId=true)]
        public uint  TitleId = 0;
        [XRLPayloadFld(IsUPuid=true)]
        public ulong UserId  = 0;
        public DateTime Version = DateTime.UtcNow;
        public ushort LocaleId = 1033;
        public ushort StartingIndex = 0;
        public ushort AchievementsLen = 0;
        public AchievementWD[] Achievements = null;

        [WireInfo(Serialize=false)]
        public AuthModify Modifyflag = AuthModify.None;
        [WireInfo(Serialize=false)]
        public uint LanguageID = 0;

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
            
            Slot.SetRegionInfo(0, LanguageID);

            ManualSlotSetup=true;
        }


        public XRLSyncAchievements()
        {
            // Set Xbox 360 as the default machine type the Achievements are written from
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }
        public XRLSyncAchievements(uint title,ulong user,AchievementWD[] alist)
        {
            TitleId = title;
            UserId = user;
            Achievements= alist;
            // Set Xbox 360 as the default machine type the Achievements are written from
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }
        public XRLSyncAchievements(uint title,ulong user,AchievementWD[] alist,DateTime _Version,ushort _StartingIndex,ushort _LocaleId)
        {
            TitleId = title;
            UserId = user;
            Achievements= alist;
            Version=_Version;
            StartingIndex= _StartingIndex;
            LocaleId=_LocaleId;
            // Set Xbox 360 as the default machine type the Achievements are written from
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }
        public XRLSyncAchievements(uint title,ulong user,AchievementWD[] alist,DateTime _Version)
        {
            TitleId = title;
            UserId = user;
            Achievements= alist;
            Version=_Version;
            // Set Xbox 360 as the default machine type the Achievements are written from
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }

        public XRLSyncAchievements(uint title,ulong user,AchievementWD[] alist,DateTime _Version,ushort _StartingIndex)
        {
            TitleId = title;
            UserId = user;
            Achievements= alist;
            Version=_Version;
            StartingIndex= _StartingIndex;
            // Set Xbox 360 as the default machine type the Achievements are written from
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }

        public void SetMachineClientType(CSGInfo.ClientType clientType)
        {
            Slot.ChangeClientType(clientType);
        }

        protected override string GetServiceName()
        {
            return "/xstats/syncachievements.ashx";
        }

        new public SyncAchievementsResponse Execute()
        {
            //For test purposes only, we will note in the AchievementWD the current time for sync purposes.
            foreach(AchievementWD ach in Achievements) {
                ach.RecordSyncTime(DateTime.UtcNow);
            }

            // Prepare request 
            MemoryStream reqStream = new MemoryStream( 512 );
            this.WriteStream(reqStream);

            if(Modifyflag != AuthModify.None || LanguageID !=0)
                ManualPopulateSlot();
				
            bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.progressfd),reqStream);
            // create a streem here and then read all data;
            SyncAchievementsResponse readResp = (SyncAchievementsResponse)new SyncAchievementsResponse().ReadBytes(XErr,xAct.ResponseContents);
            return readResp;
				
        }

        // Added for testing WinMo/WebGames platforms which use the OnBehalfOf headers
        public SyncAchievementsResponse ExecuteInt(int iPlatform, int iOnBehalfOf)
        {
            SyncAchievementsResponse resp = null;
 
            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            // HTTPAUTH
            IPEndPoint endpoint = Global.XEnv.GetVirtualInterface(VirtualInterface.progressfd_int);
            ulong requestId = (ulong)new Random().NextDouble() * 0xffffffffffffffff;
            byte[] addr = endpoint.Address.GetAddressBytes();
            uint ip = 0;
            for (int i = 0; i < addr.Length; i++) ip = (ip << 8) + addr[i];

            HTTPAuthData authData = new HTTPAuthData((ushort)endpoint.Port, ip, requestId, UserId, TitleId, (uint)XOService.Progress, 0);
            CustomHeader = HTTPAuthData.HTTP_HEADER_AUTH_DATA + ":" + authData.GetBase64EncodedString() + "\r\n";

            // Pass in the XPLT platform and OnBehalfOf
            CustomHeader += "XPLT:" + iPlatform + "\r\n";
            CustomHeader += "XPLTOnBehalfOf:" + iOnBehalfOf + "\r\n";

            bool bRet = InternalExecute(endpoint, reqStream);

            if ((xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)))
            {
                if (xAct.ResponseContents.Length > 0)
                    resp = (SyncAchievementsResponse)new SyncAchievementsResponse().ReadBytes(xAct.ResponseContents);
            }
            else
            {
                resp = (SyncAchievementsResponse)new SyncAchievementsResponse();
                resp.xResult = xAct.XErr;
            }

            return resp;
        }
    }

    public class SyncAchievementsResponse : WireData
    {
        public DateTime Version = DateTime.MinValue;
        public ushort TotalAchievements = 0;
        public ushort AchievementsCount = 0;
        [WireInfo(SizeParam="AchievementsCount")]
        public AchievementWD[] Achievements = null;
        [WireInfo(Serialize=false)]
        public uint xResult =0;

		
        public SyncAchievementsResponse ReadBytes(uint XErr,byte[]  Respdata)
        {
            xResult = XErr;
            if(HResult.Succeeded(XErr))
            {
                base.ReadBytes(Respdata);
            }
            return this;
        }
    }


}

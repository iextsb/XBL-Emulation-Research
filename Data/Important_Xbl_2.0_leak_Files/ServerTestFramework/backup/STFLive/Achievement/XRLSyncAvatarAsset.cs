using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using ServerTestFramework;
using System.Net;
using xonline.common.config;
using xonline.common.service;
using ServerTestFramework.LiveService.UserSettings;
using ServerTestFramework.LiveService.FakeSG;
using ServerTestFramework.LiveService.AvatarAsset;

namespace ServerTestFramework.LiveService.AvatarAsset
{
    public class avatarassetflags
    {
        public static uint XAVATAR_DETAILS_MASK_TYPE = 0x00000007;
        public static uint XAVATAR_DETAILS_STATUS_MASK = 0x000F0000;
        public static uint XAVATAR_DETAILS_SHOWUNACHIEVED = 0x00000008;
        public static uint XAVATAR_DETAILS_ACHIEVED_ONLINE = 0x00010000;
        public static uint XAVATAR_DETAILS_ACHIEVED = 0x00020000;
        public static uint XAVATAR_DETAILS_NOT_ACHIEVABLE = 0x00040000;
        public static uint XAVATAR_DETAILS_WAS_NOT_ACHIEVABLE = 0x00080000;

        public const int XAVATAR_DETAILS_PLATFORM_MASK = 0x00700000;
        public const int XAVATAR_DETAILS_PLATFORM_SHIFT = 20;

        // From Common.Protocol
        public static int SetPlatformTypeInFlags(int existingFlags, int platformType)
        {
            int newFlags = existingFlags & ~XAVATAR_DETAILS_PLATFORM_MASK;

            int avatarFlag = MapPlatformTypeFlags(platformType);

            newFlags |= avatarFlag & XAVATAR_DETAILS_PLATFORM_MASK;

            return (newFlags);
        }
        // Function added to map the XPL_* platform flags to the XAVATAR_DETAILS_* flags
        // which was needed when we added Windows Mobile and WebGames Platforms that can now earn avatar awards
        public static int MapPlatformTypeFlags(int platformType)
        {
            uint avatarFlag = 0;

            switch (platformType)
            {
                case xonline.common.service.XOn.XPLT_XBOX360:
                    avatarFlag = xonline.common.service.XOn.XAVATAR_DETAILS_PLATFORM_360;
                    break;
                case xonline.common.service.XOn.XPLT_PC:
                    avatarFlag = xonline.common.service.XOn.XAVATAR_DETAILS_PLATFORM_PC;
                    break;
                case xonline.common.service.XOn.XPLT_MOBILE:
                    avatarFlag = xonline.common.service.XOn.XAVATAR_DETAILS_PLATFORM_MOBILE;
                    break;
                case xonline.common.service.XOn.XPLT_WEB_GAMES:
                    avatarFlag = xonline.common.service.XOn.XAVATAR_DETAILS_PLATFORM_WEB_GAMES;
                    break;
                default:
                    break;
            }
            return (int)avatarFlag;
        }
    }

    public class AvatarAssetConst
    {
        public static DateTime MinDateTime = new DateTime(2002, 11, 15);
        public static ushort MAX_AvatarAssets = 32;  //XONLINE_MAX_AVATAR_ASSETS
    }

    public class AvatarAssetWD : WireData, IComparable
    {
        public uint AvatarAssetOrdinal = 0;
        public DateTime Awarded = AvatarAssetConst.MinDateTime;
        public uint Sequence = 0;
        public int Flags = 0;

        // guid assigned to asset by XLAST
        [WireInfo(ArraySize = 16)]
        public byte[] AvatarAssetId;

        public uint ImageId = 0;

        public byte TitleLen = 0;
        public string Title = "";

        public byte DescriptionLen = 0;
        public string Description = "";

        public byte HowToLen = 0;
        public string HowTo = "";

        public byte BodyTypeMask = 0;
        public uint BodyComponent = 0;
        public uint SubCategory = 0;


        //these items are not part of the actual WireData, and are here solely to aid with testing.
        [WireInfo(Serialize = false)]
        public DateTime Dt_updated = DateTime.UtcNow;

        //max and min sync time represent a window.  All offline achievements earned are known to
        //occur in this window between two points of being online.  This represents the last time
        //you were online, and the time before that.
        [WireInfo(Serialize = false)]
        public DateTime minSyncTime = DateTime.FromFileTime(0);  //The last time a sync occurred.  This
        //is to remain the win32 min time, as it is unused at
        //the moment.

        [WireInfo(Serialize = false)]
        public DateTime maxSyncTime = DateTime.FromFileTime(0);  //The most recent time a sync occurred.


        public AvatarAssetWD()
        {
        }

        public int CompareTo(object obj)
        {
            //The order should be:
            //max_time, min_time, sequence number

            int retval = ((AvatarAssetWD)obj).maxSyncTime.ToFileTimeUtc().CompareTo(maxSyncTime.ToFileTimeUtc());
            if (retval == 0)
            {  //if that's the same, try the min time.
                retval = ((AvatarAssetWD)obj).minSyncTime.ToFileTimeUtc().CompareTo(minSyncTime.ToFileTimeUtc());
                if (retval == 0)
                { //if *that's* the same, try using the SortIndex(aka sequence number)
                    retval = ((AvatarAssetWD)obj).Sequence.CompareTo(Sequence);
                }
            }
            return retval;
        }
        //Always creates Online 360 Assets
        //This is what GPSTress is using
        public AvatarAssetWD(uint AvatarAssetOrdinal, byte avatarAssetBodyTypeMask, uint sortidx)
        {
            this.AvatarAssetOrdinal = AvatarAssetOrdinal;
            this.BodyTypeMask = avatarAssetBodyTypeMask;
            this.Sequence = sortidx;

            // Assume Avatar Asset from a 360 Platform if not specified, as well as Earned Online
            // The server code will override this with the SGInfo Client anyway, but we will still set this
            // to be used when comparing the server flags sent back with what we sent up.
            this.Flags = avatarassetflags.SetPlatformTypeInFlags((int)(avatarassetflags.XAVATAR_DETAILS_ACHIEVED | avatarassetflags.XAVATAR_DETAILS_ACHIEVED_ONLINE), xonline.common.service.XOn.XPLT_XBOX360);
        }

        // Always creates Online Assets and Platform can be specified
        public AvatarAssetWD(uint AvatarAssetOrdinal, byte avatarAssetBodyTypeMask, uint sortidx, int flags)
        {
            this.AvatarAssetOrdinal = AvatarAssetOrdinal;
            this.BodyTypeMask = avatarAssetBodyTypeMask;
            this.Sequence = sortidx;

            this.Flags = flags | (int)avatarassetflags.XAVATAR_DETAILS_ACHIEVED_ONLINE;

            // The server code will override this with the SGInfo Client anyway, but we will still set this
            // to be used when comparing the server flags sent back with what we sent up.
            // Check if Platform is Set, if not, default to XBOX 360
            //if ((this.Flags & (avatarassetflags.XAVATAR_DETAILS_PLATFORM_MASK << avatarassetflags.XAVATAR_DETAILS_PLATFORM_SHIFT)) == 0x0)
            if ((this.Flags & avatarassetflags.XAVATAR_DETAILS_PLATFORM_MASK) == 0x0)
            {
                // No Platform flag, so set to 360 as Default
                this.Flags = avatarassetflags.SetPlatformTypeInFlags(this.Flags, xonline.common.service.XOn.XPLT_XBOX360);
            }
        }
        // Allows Online/Offline and Platform can be specified
        public AvatarAssetWD(uint AvatarAssetOrdinal, byte avatarAssetBodyTypeMask, uint sortidx, int flags, bool earnedOnline)
        {
            this.AvatarAssetOrdinal = AvatarAssetOrdinal;
            this.BodyTypeMask = avatarAssetBodyTypeMask;
            this.Sequence = sortidx;

            if (earnedOnline)
            {
                this.Flags = flags | (int)avatarassetflags.XAVATAR_DETAILS_ACHIEVED_ONLINE;
            }
            else
            {
                this.Flags = flags;
            }

            // The server code will override this with the SGInfo Client anyway, but we will still set this
            // to be used when comparing the server flags sent back with what we sent up.
            // Check if Platform is Set, if not, default to XBOX 360
            if ((this.Flags & avatarassetflags.XAVATAR_DETAILS_PLATFORM_MASK) == 0x0)
            {
                // No Platform flag, so set to 360 as Default
                this.Flags = avatarassetflags.SetPlatformTypeInFlags(this.Flags, xonline.common.service.XOn.XPLT_XBOX360);
            }
        }
        public override bool Equals(object obj)
        {
            bool retval = false;
            if (AvatarAssetOrdinal == ((AvatarAssetWD)obj).AvatarAssetOrdinal)
                retval = true;

            return retval;
        }

        public override int GetHashCode()
        {
            return (int)(AvatarAssetOrdinal);
        }

        //Record the time this avatar asset was synced.  For now, this will only affect the maxTime.
        public void RecordSyncTime(DateTime synced)
        {
            this.maxSyncTime = synced;
        }

    }


    public class AvatarAssetEnumComparer : IComparer
    {
        //this only works on AvatarAssetsEnums.  Note that the legacy code has the two arguments flipped.
        public int Compare(object x, object y)
        {
            return ((AvatarAssetWD)x).CompareTo((AvatarAssetWD)y);

        }
    }

    /// <summary>
    /// Summary description for XRLSyncAvatarAssets.
    /// </summary>
    public class XRLSyncAvatarAssets : XRLPayload
    {
        [XRLPayloadFld(IsTitleId = true)]
        public uint TitleId = 0;
        [XRLPayloadFld(IsUPuid = true)]
        public ulong UserId = 0;
        public DateTime Version = DateTime.UtcNow;
        public ushort LocaleId = 1033;
        public ushort StartingIndex = 0;
        public ushort AvatarAssetCount = 0;
        [WireInfo(SizeParam = "AvatarAssetCount")]
        public AvatarAssetWD[] AvatarAssets = null;

        [WireInfo(Serialize = false)]
        public AuthModify Modifyflag = AuthModify.None;
        [WireInfo(Serialize = false)]
        public uint LanguageID = 0;

        public override void ManualPopulateSlot()
        {
            PopulateSlot(ref Slot);

            if (Modifyflag == AuthModify.Change_Title)
            {
                Slot.titleId += 10;
            }
            else if (Modifyflag == AuthModify.Change_User)
            {
                Slot.userPuid0 += 10;
                Slot.userPuid1 += 10;
                Slot.userPuid2 += 10;
                Slot.userPuid3 += 10;

            }

            Slot.SetRegionInfo(0, LanguageID);

            ManualSlotSetup = true;
        }


        public XRLSyncAvatarAssets()
        {
            // Set Xbox 360 as the default machine type the AvatarAssets are written from
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }
        public XRLSyncAvatarAssets(uint title, ulong user, AvatarAssetWD[] aalist)
        {
            TitleId = title;
            UserId = user;
            AvatarAssets = aalist;
            // Set Xbox 360 as the default machine type the AvatarAssets are written from
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }
        // Allows for the client type to be specified (PC, Xbox, Xbox 360)
        public XRLSyncAvatarAssets(uint title, ulong user, AvatarAssetWD[] aalist, CSGInfo.ClientType _clientType)
        {
            TitleId = title;
            UserId = user;
            AvatarAssets = aalist;
            // Set the client type for the XRLSync request
            SetMachineClientType(_clientType);
        }
        public XRLSyncAvatarAssets(uint title, ulong user, AvatarAssetWD[] aalist, DateTime _Version, ushort _StartingIndex, ushort _LocaleId)
        {
            TitleId = title;
            UserId = user;
            AvatarAssets = aalist;
            Version = _Version;
            StartingIndex = _StartingIndex;
            LocaleId = _LocaleId;
            // Set Xbox 360 as the default machine type the AvatarAssets are written from
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }
        public XRLSyncAvatarAssets(uint title, ulong user, AvatarAssetWD[] aalist, DateTime _Version)
        {
            TitleId = title;
            UserId = user;
            AvatarAssets = aalist;
            Version = _Version;
            // Set Xbox 360 as the default machine type the AvatarAssets are written from
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }

        public XRLSyncAvatarAssets(uint title, ulong user, AvatarAssetWD[] aalist, DateTime _Version, ushort _StartingIndex)
        {
            TitleId = title;
            UserId = user;
            AvatarAssets = aalist;
            Version = _Version;
            StartingIndex = _StartingIndex;
            // Set Xbox 360 as the default machine type the AvatarAssets are written from
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }


        public void SetMachineClientType(CSGInfo.ClientType clientType)
        {
            Slot.ChangeClientType(clientType);
        }


        protected override string GetServiceName()
        {
            return "/xstats/syncavatarassets.ashx";
        }

        new public SyncAvatarAssetsResponse Execute()
        {
            //For test purposes only, we will note in the AvatarAssetWD the current time for sync purposes.
            foreach (AvatarAssetWD aawd in AvatarAssets)
            {
                aawd.RecordSyncTime(DateTime.UtcNow);
            }

            // Prepare request 
            MemoryStream reqStream = new MemoryStream(512);
            this.WriteStream(reqStream);

            if (Modifyflag != AuthModify.None || LanguageID != 0)
                ManualPopulateSlot();

            bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.progressfd), reqStream);
            // create a streem here and then read all data;
            SyncAvatarAssetsResponse readResp = (SyncAvatarAssetsResponse)new SyncAvatarAssetsResponse().ReadBytes(XErr, xAct.ResponseContents);
            return readResp;

        }

        // Added for testing WinMo/WebGames platforms which use the OnBehalfOf headers
        public SyncAvatarAssetsResponse ExecuteInt(int iPlatform, int iOnBehalfOf)
        {
            SyncAvatarAssetsResponse resp = null;
 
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
                    resp = (SyncAvatarAssetsResponse)new SyncAvatarAssetsResponse().ReadBytes(xAct.ResponseContents);
            }
            else
            {
                resp = (SyncAvatarAssetsResponse)new SyncAvatarAssetsResponse();
                resp.xResult = xAct.XErr;
            }

            return resp;
        }
    }

    public class SyncAvatarAssetsResponse : WireData
    {
        public DateTime Version = DateTime.MinValue;
        public uint MoreAvatarAssetPending = 0;
        //add in the MAX
        public ushort AvatarAssetsCount = 0;
        [WireInfo(SizeParam = "AvatarAssetsCount")]
        public AvatarAssetWD[] AvatarAssets = null;
        [WireInfo(Serialize = false)]
        public uint xResult = 0;


        public SyncAvatarAssetsResponse ReadBytes(uint XErr, byte[] Respdata)
        {
            xResult = XErr;
            if (HResult.Succeeded(XErr))
            {
                base.ReadBytes(Respdata);
            }
            return this;
        }
    }


}


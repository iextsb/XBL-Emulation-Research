using System;
using System.IO;
using System.Threading;
using System.Collections;
using System.Data;
using System.Data.SqlClient;
using xonline.common.config;
using ServerTestFramework;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Achievement;
using ServerTestFramework.LiveService.UserSettings;

namespace ServerTestFramework.LiveService.AvatarAsset
{
    public class AvatarAssetBase : PCBase
    {
        public uint _Title = 0;
        public ulong UWoner = 0;
        public ushort locale = 1033;

        public AvatarAssetBase()
        {
        }

        public AvatarAssetBase(uint title)
            : base(title)
        {
            _Title = title;
        }

        public AvatarAssetBase(uint title, ulong user)
            : base(title)
        {
            _Title = title;
            UWoner = user;
        }

        public void ClearAvatarAsset(ulong user)
        {
            // Delete all the Assets, Settings and Titles already
            // created for this user to start clean
            ProgressWS.ResetUserAvatarAssets(user);
            ProfileWS.ResetUserSetttings(user);
            ProgressWS.ResetUsertitles(user);
        }

        public int BuildAvatarAssetWDFlagForPlatform(uint flag, byte clientType)
        {
            return (int)(flag | (((uint)clientType << avatarassetflags.XAVATAR_DETAILS_PLATFORM_SHIFT) & avatarassetflags.XAVATAR_DETAILS_PLATFORM_MASK));
        }
    }
}

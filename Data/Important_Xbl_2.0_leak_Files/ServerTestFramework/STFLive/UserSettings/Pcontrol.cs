using System;
using System.Collections;
using ServerTestFramework.Database;

using Microsoft.Xbox.Privacy.Client;

namespace ServerTestFramework.LiveService.UserSettings
{
    /// <summary>
    /// Summary description for Pcontrol.
    /// </summary>
    public class PCBase : TestNode
    {
        protected const uint GAMER_CRED = 0x10040006;
        protected static ulong Owner;
        protected static ulong Friend;
        protected static ulong NonFriend;
        protected uint Title = 0;

        public static void init(ulong owner, ulong friend, ulong nonfirend)
        {
            Owner = owner;
            Friend = friend;
            NonFriend = nonfirend;
        }

        public PCBase(uint title)
        {
            Title = title;
        }

        public PCBase()
        {
        }

        virtual protected void init() { }
        virtual protected void run() { }
        virtual protected void cleanup() { }

        public virtual void addPermission(byte svalue)
        {
            uint settingid = (uint)PROFILE_FLG.XPROFILE_PERMISSIONS;

            try
            {
                PrivacyClientInternal client = new PrivacyClientInternal(new XConfig().GetVirtualInterface("privacy_int"));
                client.SetProfilePrivacy(Owner, 0);
            }
            catch (Exception)
            {
                // This can throw a valid exception when we're using made-up users
            }

            UserSetting[] settings = new UserSetting[1];
            settings[0] = new UserSetting(Owner, settingid, new byte[] { svalue }, SettingSource.XSOURCE_DEFAULT);
            SyncSettingsRequest req = new SyncSettingsRequest(0, Owner, settings, DateTime.UtcNow);

            SyncSettingsResponse resp = req.Execute();
            if (resp.XError != 0)
                throw new Exception("Error loading settings XERROR: " + resp.XError);
        }

        public override void Run()
        {
            cleanup();
            init();
            run();
        }
    }
}

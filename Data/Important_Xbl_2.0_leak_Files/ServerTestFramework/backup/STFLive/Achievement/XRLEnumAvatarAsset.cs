using System;
using System.IO;
using System.Runtime.InteropServices;
using ServerTestFramework;
using System.Net;
using xonline.common.config;
using ServerTestFramework.LiveService.UserSettings;
using xonline.common.service;

namespace ServerTestFramework.LiveService.AvatarAsset
{
    public class XRLEnumAvatarAsset : XRLPayload
    {
        [XRLPayloadFld(IsTitleId = true)]
        public uint TitleId = 0;
        [XRLPayloadFld(IsUPuid = true)]
        public ulong Puid = 0;
        public ulong ForPuid = 0;
        public ushort LocaleId = 0;
        public ushort StartingIndex = 0;
        public ushort MaxAssets = 32;

        [WireInfo(Serialize = false)]
        public AuthModify Modifyflag = AuthModify.None;

        [WireInfo(Serialize = false)]
        public uint LanguageID = 0;
        [WireInfo(Serialize = false)]
        public uint CountryID = 0;
        

        public override void ManualPopulateSlot()
        {
            PopulateSlot(ref Slot);

            if (Modifyflag == AuthModify.Change_Title)
            {
                Slot.titleId += 10;
            }
            else if (Modifyflag == AuthModify.Change_Title_PUB)
            {
                Slot.titleId = Slot.titleId + 0xFFF00000;
            }
            else if (Modifyflag == AuthModify.Change_User)
            {
                Slot.userPuid0 += 10;
                Slot.userPuid1 += 10;
                Slot.userPuid2 += 10;
                Slot.userPuid3 += 10;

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

            Slot.SetRegionInfo(CountryID, (ushort)LanguageID);

            ManualSlotSetup = true;
        }


        public XRLEnumAvatarAsset(uint title, ulong user, ulong friend, ushort locale, ushort start, ushort count)
        {
            TitleId = title;
            Puid = user;
            ForPuid = friend;
            LocaleId = locale;
            StartingIndex = start;
            MaxAssets = count;
        }

        protected override string GetServiceName()
        {
            return "/xstats/xavatarassetenum.ashx";
        }

        new public AvatarAssetEnumResponse Execute()
        {
            AvatarAssetEnumResponse readResp = null;
            // Prepare request 
            MemoryStream reqStream = new MemoryStream(512);
            this.WriteStream(reqStream);

            if (Modifyflag != AuthModify.None || LanguageID != 0)
                ManualPopulateSlot();

            bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.progressfd), reqStream);
            // create a streem here and then read all data;
            if (xAct.httpStatus == HttpStatusCode.OK)
            {
                readResp = (AvatarAssetEnumResponse)new AvatarAssetEnumResponse().ReadBytes(xAct.ResponseContents);

            }
            else
            {
                readResp = (AvatarAssetEnumResponse)new AvatarAssetEnumResponse();
                readResp.xResult = xAct.XErr;
            }

            return readResp;

        }
    }

    public class AvatarAssetEnumResponse : WireData
    {
        public ushort AvatarAssetsCount = 0;
        [WireInfo(SizeParam = "AvatarAssetsCount")]
        public AvatarAssetWD[] AvatarAssets = null;
        [WireInfo(Serialize = false)]
        public uint xResult = 0;
    }


}
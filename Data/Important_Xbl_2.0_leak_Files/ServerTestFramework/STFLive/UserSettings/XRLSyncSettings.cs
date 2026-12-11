using System;
using System.Text;
using System.IO;
using ServerTestFramework;
using System.Net;
using ServerTestFramework.LiveService;
using xonline.common.config;
using xonline.common.service;
using ServerTestFramework.LiveService.UserSettings;
using ServerTestFramework.LiveService.FakeSG;


namespace ServerTestFramework.LiveService.UserSettings
{
    public class viewFlags
    {
        // Profile 
        public static byte XONLINE_PRIVILEGE_PROFILE_VIEWING = 249;
        public static byte XONLINE_PRIVILEGE_PROFILE_VIEWING_FRIENDS_ONLY = 248;
        public static byte XPRIVILEGE_USER_CREATED_CONTENT = 247;
        public static byte XPRIVILEGE_USER_CREATED_CONTENT_FRIENDS_ONLY = 246;
    }

    public class SConvert
    {
        public static byte[] Bytes(long data)
        {
            MemoryStream stream = new MemoryStream();
            BinaryWriter writer = new BinaryWriter(stream);
            writer.Write(data);

            return stream.ToArray();
        }
        public static byte[] Bytes(int data)
        {
            MemoryStream stream = new MemoryStream();
            BinaryWriter writer = new BinaryWriter(stream);
            writer.Write(data);

            return stream.ToArray();
        }
        public static byte[] Bytes(short data)
        {
            MemoryStream stream = new MemoryStream();
            BinaryWriter writer = new BinaryWriter(stream);
            writer.Write(data);

            return stream.ToArray();
        }
        public static byte[] Bytes(string data, int len)
        {

            MemoryStream stream = new MemoryStream();
            BinaryWriter writer = new BinaryWriter(stream);
            writer.Write(data);
            byte[] tmp = stream.ToArray();
            byte[] bdata = new byte[len];

            for (int i = 0; i < len; i++)
                bdata[i] = tmp[i];

            return bdata;
        }

        public static byte[] UnicodeBytes(string data)
        {

            return System.Text.UnicodeEncoding.Unicode.GetBytes(data);

        }


    }

    public class GSLimits
    {
        public static ushort XONLINE_MAX_SETTING_VALUE_BYTES = 1000;
        public static ushort XONLINE_MAX_Sync_SETTING_COUNT = 128;
        public static ushort XONLINE_MAX_SETTING_COUNT = 32;
        public static ushort XONLINE_MAX_SETTING_USERS = 16;
    }

    public enum SettingSource
    {
        XSOURCE_NO_VALUE = 0,
        XSOURCE_DEFAULT = 1,
        XSOURCE_TITLE = 2,
        XSOURCE_PERMISSION_DENIED = 3
    }

    public class Titles
    {
        public static uint Global = 0xFFFE07D1;
        public static uint PosTitle1 = 501;
        public static uint PosTitle2 = 502;
        public static uint NegTitle1 = 601;
        public static uint NegTitle2 = 60;
    }

    public class AvatarManifestHelpers
    {
        // from Jerry Weiler's statsdevtest
        public static byte[] HexToBytes(string str)
        {
            byte[] result = new byte[(str.Length + 1) / 2];

            byte[] HexValue = new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09,
                                 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x0A, 0x0B, 0x0C, 0x0D,
                                 0x0E, 0x0F };

            int nextChar = 0;
            int nextByte = 0;

            // If we have an odd number of characters, treat the first one as the low nybble of the first byte.
            if ((str.Length % 2) == 1)
            {
                result[nextByte++] = HexValue[Char.ToUpper(str[nextChar++]) - '0'];
            }

            while (nextChar < str.Length)
            {
                result[nextByte++] = (byte)((HexValue[Char.ToUpper(str[nextChar]) - '0'] << 4) + HexValue[Char.ToUpper(str[nextChar + 1]) - '0']);
                nextChar += 2;
            }

            return result;
        }

        public static bool CompareByteArrays(byte[] b1, byte[] b2)
        {
            if (b1.Length != b2.Length)
                return false;
            for (int i = 0; i < b1.Length; ++i)
                if (b1[i] != b2[i])
                    return false;
            return true;
        }

        // copied from xonline.common.service.AvatarManifest
        public enum XAVATAR_COMPONENT_MASK : ushort
        {
            None = 0x0000,
            Head = 0x0001,
            Body = 0x0002,
            Hair = 0x0004,
            Shirt = 0x0008,
            Trousers = 0x0010,
            Shoes = 0x0020,
            Hat = 0x0040,
            Gloves = 0x0080,
            Glasses = 0x0100,
            Wristwear = 0x0200,
            Earrings = 0x0400,
            Ring = 0x0800,
            Carryable = 0x1000,
            All = 0x1FFF
        }

        // This lists that components that should appear in PreviousRequiredComponentInfo.
        // They should appear in this order.
        public static XAVATAR_COMPONENT_MASK[] s_requiredComponents =
        {
            XAVATAR_COMPONENT_MASK.Shoes,
            XAVATAR_COMPONENT_MASK.Trousers,
            XAVATAR_COMPONENT_MASK.Shirt,
            XAVATAR_COMPONENT_MASK.Hair
        };
    }

    /// <summary>
    /// XRLValidateAvatarManifest
    /// </summary>
    public class ValidateAvatarManifestRequest : XRLPayload
    {
        // Need to specify is puid for fakesg
        [XRLPayloadFld(IsUPuid = true)]
        public ulong UserId = 0;

        // currently unused
        public uint ValidationFlags = 0;

        [WireInfo(Max = 1000)]
        public ushort AvatarManifestLen = 0;

        [WireInfo(SizeParam = "AvatarManifestLen")]
        public byte[] AvatarManifest = null;

        protected override string GetServiceName()
        {
            return "/xstats/validateavatarmanifest.ashx";
        }

        public ValidateAvatarManifestRequest()
        {
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }
        // Default constructor that my tests will use.  If ValidationFlags gets used will
        // need to create a new constructor with that param.
        public ValidateAvatarManifestRequest(ulong userid, byte[] manifest)
        {
            UserId = userid;
            ValidationFlags = 0;
            AvatarManifestLen = (ushort)manifest.Length;
            AvatarManifest = manifest;
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }

        public void SetMachineClientType(CSGInfo.ClientType clientType)
        {
            Slot.ChangeClientType(clientType);
        }

        new public ValidateAvatarManifestResponse Execute()
        {
            ValidateAvatarManifestResponse resp = null;
            // Prepare request 
            MemoryStream reqStream = new MemoryStream(512);
            this.WriteStream(reqStream);

            bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.profilefd), reqStream);
            // create a streem here and then read all data;

            if (xAct.ResponseContents.Length > 0)
                resp = (ValidateAvatarManifestResponse)new ValidateAvatarManifestResponse().ReadBytes(XErr, xAct.ResponseContents);

            return resp;
        }

        // Added for testing WinMo/WebGames platforms which use the OnBehalfOf headers
        public ValidateAvatarManifestResponse ExecuteInt(int iPlatform, int iOnBehalfOf)
        {
            ValidateAvatarManifestResponse resp = null;

            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            // HTTPAUTH
            IPEndPoint endpoint = Global.XEnv.GetVirtualInterface(VirtualInterface.profilefd_int);
            ulong requestId = (ulong)new Random().NextDouble() * 0xffffffffffffffff;
            byte[] addr = endpoint.Address.GetAddressBytes();
            uint ip = 0;
            for (int i = 0; i < addr.Length; i++) ip = (ip << 8) + addr[i];

            HTTPAuthData authData = new HTTPAuthData((ushort)endpoint.Port, ip, requestId, UserId, XOn.DASH_TITLE_ID, (uint)XOService.Progress, 0);
            CustomHeader = HTTPAuthData.HTTP_HEADER_AUTH_DATA + ":" + authData.GetBase64EncodedString() + "\r\n";

            // Pass in the XPLT platform and OnBehalfOf
            CustomHeader += "XPLT:" + iPlatform + "\r\n";
            CustomHeader += "XPLTOnBehalfOf:" + iOnBehalfOf + "\r\n";

            bool bRet = InternalExecute(endpoint, reqStream);

            if (xAct.ResponseContents.Length > 0)
                resp = (ValidateAvatarManifestResponse)new ValidateAvatarManifestResponse().ReadBytes(XErr, xAct.ResponseContents);

            return resp;
        }
    }

    /// <summary>
    /// ValidateAvatarManifestResponse
    /// </summary>  
    public class ValidateAvatarManifestResponse : WireData
    {
        public byte ValidationResult = 0;

        public ValidateAvatarManifestResponse ReadBytes(uint XErr, byte[] Respdata)
        {
            if (HResult.Succeeded(XErr))
            {
                base.ReadBytes(Respdata);
            }
            return this;
        }
    }


    public class UserSetting : WireData
    {
        public uint Source;
        public ulong userId;
        public uint SettingId;
        public ushort ValueLen;
        public byte[] Value;

        public UserSetting()
        {
        }

        public UserSetting(ulong user, uint id)
        {
            Source = (uint)SettingSource.XSOURCE_NO_VALUE;
            userId = user;
            SettingId = id;
            ValueLen = 0;
            Value = null;
        }

        public UserSetting(ulong user, TestUSetting id)
        {
            Source = (uint)SettingSource.XSOURCE_NO_VALUE;
            userId = user;
            SettingId = (uint)id;
            ValueLen = 0;
            Value = null;
        }

        public UserSetting(ulong user, uint id, byte[] val)
        {
            Source = (uint)SettingSource.XSOURCE_DEFAULT;
            userId = user;
            SettingId = id;
            Value = val;
        }

        public UserSetting(ulong user, TestUSetting id, byte[] val)
        {
            Source = (uint)SettingSource.XSOURCE_DEFAULT;
            userId = user;
            SettingId = (uint)id;
            Value = val;
        }

        public UserSetting(ulong user, TestUSetting id, byte[] val, uint vlen, SettingSource _source)
        {
            Source = (uint)_source;
            userId = user;
            SettingId = (uint)id;
            ValueLen = (ushort)vlen;
            Value = val;
            this.ManualArraySize = true;
        }

        public UserSetting(ulong user, TestUSetting id, byte[] val, SettingSource _source)
        {
            Source = (uint)_source;
            userId = user;
            SettingId = (uint)id;
            Value = val;
        }


        public UserSetting(ulong user, uint id, byte[] val, SettingSource _source)
        {
            Source = (uint)_source;
            userId = user;
            SettingId = id;
            Value = val;
        }


    }

    public enum Languageids
    {
        en = 1,
        ja = 2,
        de = 3,
        fr = 4,
        es = 5,
        it = 6,
        ko = 7,
        zh = 8,       //traditional chinese
        pt = 9,
        zh_chs = 10,  //simplified chinese
        pl = 11,
        ru = 12,

    }


    public enum AuthModify
    {
        None = 0,
        Change_User = 1,
        Change_Title = 2,
        Read_Activity_FriendOnly = 3,
        Read_Activity_None = 4,
        Change_Title_PUB = 5,
        AddLocale = 6,
        Read_Activity_All = 7,
        Read_UCC_All = 8,
        Read_UCC_None = 9,
        Read_UCC_Friends = 10
    }

    /// <summary>
    /// Summary description for XRLSyncSettings.
    /// </summary>
    public class SyncSettingsRequest : XRLPayload
    {
        [XRLPayloadFld(IsTitleId = true)]
        public uint TitleId;
        [XRLPayloadFld(IsUPuid = true)]
        public ulong UserId;
        public DateTime Version;
        public ushort StartinIndex;
        public ushort SettingsLen;
        public UserSetting[] Settings;
        [WireInfo(Serialize = false)]
        public AuthModify Modifyflag = AuthModify.None;

        protected override string GetServiceName()
        {
            return "/xstats/syncsettings.ashx";
        }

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
            ManualSlotSetup = true;
        }


        public SyncSettingsRequest()
        {
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }

        public SyncSettingsRequest(uint Title, ulong user, UserSetting[] usettings, DateTime ver)
        {
            TitleId = Title;
            UserId = user;
            Settings = usettings;
            Version = ver;
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }

        public SyncSettingsRequest(uint Title, ulong user, UserSetting[] usettings, DateTime ver, ushort _StartinIndex)
        {
            TitleId = Title;
            UserId = user;
            Settings = usettings;
            Version = ver;
            StartinIndex = _StartinIndex;
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }

        public SyncSettingsRequest(uint Title, ulong user, UserSetting[] usettings, ushort settingCount, DateTime ver)
        {
            TitleId = Title;
            UserId = user;
            Settings = usettings;
            SettingsLen = settingCount;
            this.ManualArraySize = true;
            Version = ver;
            SetMachineClientType(CSGInfo.ClientType.Xenon);
        }

        public void SetMachineClientType(CSGInfo.ClientType clientType)
        {
            Slot.ChangeClientType(clientType);
        }

        public new SyncSettingsResponse Execute()
        {

            SyncSettingsResponse resp = null;

            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            if (Modifyflag != AuthModify.None)
                ManualPopulateSlot();


            bool bRet = InternalExecute(Global.XEnv.GetVirtualInterface(VirtualInterface.profilefd), reqStream);

            if ((xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)))
            {
                if (xAct.ResponseContents.Length > 0)
                    resp = (SyncSettingsResponse)new SyncSettingsResponse().ReadBytes(xAct.ResponseContents);

            }
            else
            {
                resp = (SyncSettingsResponse)new SyncSettingsResponse();
                resp.XError = xAct.XErr;
            }


            return resp;
        }

        public SyncSettingsResponse ExecuteToInt()
        {
            return ExecuteToInt(null);
        }

        public SyncSettingsResponse ExecuteToInt(int? iPlatform)
        {
            IPEndPoint endpoint = Global.XEnv.GetVirtualInterface(VirtualInterface.profilefd_int);
            SyncSettingsResponse resp = null;

            MemoryStream reqStream = new MemoryStream(512);
            WriteStream(reqStream);

            uint title = this.TitleId;
            ulong user = UserId;
            ulong requestId = (ulong)new Random().NextDouble() * 0xffffffffffffffff;
            byte[] addr = endpoint.Address.GetAddressBytes();
            uint ip = 0;
            for (int i = 0; i < addr.Length; i++) ip = (ip << 8) + addr[i];

            if (Modifyflag == AuthModify.Change_Title)
            {
                title += 10;
            }
            else if (Modifyflag == AuthModify.Change_User)
            {
                user += 10;
            }

            HTTPAuthData authData = new HTTPAuthData((ushort)endpoint.Port, ip, requestId, user, title, (uint)XOService.Progress, 0);
            CustomHeader = HTTPAuthData.HTTP_HEADER_AUTH_DATA + ":" + authData.GetBase64EncodedString() + "\r\n";

            if (iPlatform.HasValue)
            {
                // Pass in the XPLT platform flag
                CustomHeader += "XPLT:" + iPlatform + "\r\n";
            }

            bool bRet = InternalExecute(endpoint, reqStream);

            if ((xAct.httpStatus == HttpStatusCode.OK) && (HResult.Succeeded(xAct.XErr)))
            {
                if (xAct.ResponseContents.Length > 0)
                    resp = (SyncSettingsResponse)new SyncSettingsResponse().ReadBytes(xAct.ResponseContents);

            }
            else
            {
                resp = (SyncSettingsResponse)new SyncSettingsResponse();
                resp.XError = xAct.XErr;
            }

            return resp;
        }
    }

    public class SyncSettingsResponse : WireData
    {
        [WireInfo(ArraySize = 8)]
        public DateTime Version;
        public ushort TotalSettings;
        public ushort SettingsLen = 0;
        public UserSetting[] Settings = null;
        [WireInfo(Serialize = false)]
        public uint XError;

    }


}

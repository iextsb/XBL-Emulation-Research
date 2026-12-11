using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;

using xonline.common.protocol;

using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Utilities;
using xonline.common.service;

namespace ServerTestFramework.LiveService.FakeSG
{
    [Serializable()]
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct CSGInfo
    {
        private static RandomEx randGen = new RandomEx();

        public uint inaSg;
        public uint SpiSg;

        public uint   ipaI;
        public ushort ipportI;
        public long   liNonce;

        public ulong machinePuid;

        public uint titleId;
        public uint titleVersion;
        public uint titleRegion;

        public uint consoleRegion; // v3
        public uint mediaID;  // v3
        public ushort languageID;  // v3
        public uint authDataFlags;  // v3

        // clientVersion
        public ushort wMajorVersion;
        public ushort wMinorVersion;
        public ushort wBuildNumber;
        public ushort wQFENumber;

        public ulong clientVersion
        {
            get { return ClientVersion.Create(wMajorVersion, wMinorVersion, wQFENumber, wBuildNumber); }
            set 
            { 
                ClientVersion version = new ClientVersion(value);
                wMajorVersion = version.wMajorVersion;
                wMinorVersion = version.wMinorVersion;
                wQFENumber = version.wQFENumber;
                wBuildNumber = version.wBuildNumber;
            }
        }

        public ulong userPuid0;
        public ulong userPuid1;
        public ulong userPuid2;
        public ulong userPuid3;

        // dwUserFlags - bit layout
        //
        //Byte 0:
        //Bits 0-1: guest number                        { as calculated by XKDC }
        //Bits 2-4: no show rating                      { as calculated by XKDC }
        //Bits 5-7: disconnect rating                   { as calculated by XKDC }
        //
        //Byte 1:
        //Bits 8-15: country id                         { from country field in t_users }
        //
        //Byte 2:
        //Bit 16: user voice not allowed flag           { as calculated by XKDC }
        //Bit 17: user purchase not allowed flag        { from si_ticket_flags in t_users }
        //Bit 18: user nickname not allowed flag        { from si_ticket_flags in t_users }
        //Bit 19: user shared content not allowed flag  { from si_ticket_flags in t_users }
        //Bits 20-23: user's tier id	                { as calculated by XKDC, this is new }
        //
        //Byte 3:
        //Bit 24: Account has parent-child relationship { calculated by XKDC, owner puid different in t_users }
        //Bits 25-31: unknown                           { from si_ticket_flags in t_users }
        //
        public uint userFlag0;
        public uint userFlag1;
        public uint userFlag2;
        public uint userFlag3;

        //AuthdataV3 only - privileges are shared by all users
        // The way services are implemented is very different from AuthData v2. 
        // dwPrivileges[8] is a 256 bit array.  Bits 0-127 are for services, and the bits
        // counting down from 256 are for privileges.  Overflow services, ones that have a
        // value outside the 0-127 range, are stored in the dwServiceID[4] array, which can 
        // only hold 4 of these.  Things like PSO and LSP sites use this, I suppose.
        public ushort wNumPrivileges;
        public uint dwPrivileges4;
        public uint dwPrivileges5;
        public uint dwPrivileges6;
        public uint dwPrivileges7;

        //AuthdataV4 only - 96 privileges are per-user, 32 privileges are for machines
        public uint dwPrivileges5User0;
        public uint dwPrivileges6User0;
        public uint dwPrivileges7User0;
        public uint dwPrivileges5User1;
        public uint dwPrivileges6User1;
        public uint dwPrivileges7User1;
        public uint dwPrivileges5User2;
        public uint dwPrivileges6User2;
        public uint dwPrivileges7User2;
        public uint dwPrivileges5User3;
        public uint dwPrivileges6User3;
        public uint dwPrivileges7User3;

        //services (upper 128 bits of the shared privilege blocks hold services here)
        public uint dwPrivileges0;
        public uint dwPrivileges1;
        public uint dwPrivileges2;
        public uint dwPrivileges3;
        public ushort wNumDwordServices;
        public uint dwServiceID0;
        public uint dwServiceID1;
        public uint dwServiceID2;
        public uint dwServiceID3;

        public float userTrust0;
        public float userTrust1;
        public float userTrust2;
        public float userTrust3;

        public uint altTitleId0;
        public uint altTitleId1;
        public uint altTitleId2;
        public uint altTitleId3;

        public byte key00;
        public byte key01;
        public byte key02;
        public byte key03;
        public byte key04;
        public byte key05;
        public byte key06;
        public byte key07;
        public byte key08;
        public byte key09;
        public byte key10;
        public byte key11;
        public byte key12;
        public byte key13;
        public byte key14;
        public byte key15;

        public ulong flowToken;


        // Not part of wiredata
        //

        // Our initial array of slots is set to all zeroes.  This field used to be "UserNotFound", which when 
        // set to 0, means the user WAS found.  This is incorrect.  By default, I want the user to not
        // be found, until the slot gets populated.  Changing name to "UserExists".
        public byte UserExists;
        public ushort port;


        public enum ClientType : uint
        {
            Xbox,
            Xenon,
            XenonBackCompat,
            PC
        }

        public static class ClientInfo
        {
            public const UInt64 Mask                = 0xFFFF000000000000;

            public const UInt64 UserBase            = 0x0009000000000000;
            public const UInt64 XboxMachineBase     = 0x0009000000000000;
            public const UInt64 XenonConsoleBase    = 0xF000000000000000;
            public const UInt64 XenonMachineBase    = 0xFA00000000000000;
            public const UInt64 PcMachineBase       = 0xFB00000000000000;

            public static ulong ToMachineBase(CSGInfo.ClientType clientType)
            {
                switch (clientType)
                {
                    case ClientType.Xbox:
                        return XboxMachineBase;
                    case ClientType.Xenon:
                    case ClientType.XenonBackCompat:
                        return XenonMachineBase;
                    case ClientType.PC:
                        return PcMachineBase;
                    default:
                        throw new Exception("Unknown client type: " + clientType.ToString());
                }
            }

            public static CSGInfo.ClientType ToClientType(ulong machinePuid)
            {
                if (IsXenonMachinePuid(machinePuid))
                {
                    return ClientType.Xenon;
                }
                else if (IsXboxMachinePuid(machinePuid))
                {
                    return ClientType.Xbox;
                }
                else if (IsPcMachinePuid(machinePuid))
                {
                    return ClientType.PC;
                }

                throw new Exception(String.Format("Unable to determine client type from machine PUID: 0x{0:X16}", machinePuid));
            }

            public static bool IsUserPuid(ulong id) { return (id & Mask) == UserBase; }
            public static bool IsXboxMachinePuid(ulong id) { return (id & Mask) == XboxMachineBase; }
            public static bool IsXenonMachinePuid(ulong id) { return (id & Mask) == XenonMachineBase; }
            public static bool IsPcMachinePuid(ulong id) { return (id & Mask) == PcMachineBase; }
        }

        public const uint AUTHDATA_FLAGS_ISXENON            = 0x01;  // Legacy
        public const uint AUTHDATA_FLAGS_ISXENONBACKCOMPAT  = 0x02;  // Fusion
        public const uint AUTHDATA_FLAGS_ISDEVKIT           = 0x04;  // Devkit Xenon console
        public const uint AUTHDATA_FLAGS_ISTESTKIT          = 0x08;  // Testkit Xenon console
        public const uint AUTHDATA_FLAGS_ISBETAMACHINE      = 0x10;  // Machine marked for betas (t_machines.i_beta_title_id != 0)

        public const ulong DefaultMachineId = 0xFA00FFFFFFFFFFFF;

        public void SetClientType(ClientType type)
        {
            // dwAuthDataFlags is no longer the main indicator of platform type. It used 
            // to be.  See XkdcPolicy.cpp and xonline.x to see how thigns are really done.  
            // It's only really used to differentiate fusion from Xbox360 (same machine 
            // puid), and to identify devkits and testkits from retail boxes. It is also 
            // used in a legacy manner to indicate regular Xbox360(Xenon) boxes, but this 
            // may go away soon.
            authDataFlags = 0;
            switch (type)
            {
                case ClientType.Xenon:
                    authDataFlags |= AUTHDATA_FLAGS_ISXENON;
                    break;
                case ClientType.XenonBackCompat:
                    authDataFlags |= AUTHDATA_FLAGS_ISXENONBACKCOMPAT;
                    break;
            }

            // If the machine puid is still the default one, we'll generate a new random 
            // one that is correct for your client type.  Otherwise, you're on your own 
            // and are expected to get it right.
            if (machinePuid == DefaultMachineId)
            {
                machinePuid = randGen.GenerateRandomMachineId(type);
            }

            // Here's the check. Let's not do it.
//             UInt64 machineBase = ClientInfo.ToMachineBase(type);
//             if ((machineBase & machinePuid) != machineBase)
//             {
//                 throw new Exception("machine puid doesn't match your client type");
//             }
            
        }

        /// <summary>
        /// Changes ClientType to the one needed because SetClientType only works once
        ///     After machinePuid is newly generated, it's set permanently.
        /// </summary>
        /// <param name="type">Client Type Enum</param>
        public void ChangeClientType(ClientType type)
        {
            authDataFlags = 0;
            switch (type)
            {
                case ClientType.Xenon:
                    authDataFlags |= AUTHDATA_FLAGS_ISXENON;
                    break;
                case ClientType.XenonBackCompat:
                    authDataFlags |= AUTHDATA_FLAGS_ISXENONBACKCOMPAT;
                    break;
            }

            machinePuid = randGen.GenerateRandomMachineId(type);
        }

        public bool IsClientXbox
        {
            get
            {
                return ClientInfo.IsXboxMachinePuid(machinePuid);
            }
        }
        public bool IsClientXenon
        {
            get
            {
                return ClientInfo.IsXenonMachinePuid(machinePuid) 
                    && ((authDataFlags & AUTHDATA_FLAGS_ISXENON) == AUTHDATA_FLAGS_ISXENON);
            }
        }
        public bool IsClientXenonBackcompat
        {
            get
            {
                return ClientInfo.IsXenonMachinePuid(machinePuid) 
                    && ((authDataFlags & AUTHDATA_FLAGS_ISXENONBACKCOMPAT) == AUTHDATA_FLAGS_ISXENONBACKCOMPAT);
            }
        }
        public bool IsClientPC
        {
            get
            {
                return ClientInfo.IsPcMachinePuid(machinePuid);
            }
        }
        public bool IsClientDevkit
        {
            get
            {
                return ((authDataFlags & AUTHDATA_FLAGS_ISDEVKIT) == AUTHDATA_FLAGS_ISDEVKIT);
            }
        }
        public bool IsClientTestkit
        {
            get
            {
                return ((authDataFlags & AUTHDATA_FLAGS_ISTESTKIT) == AUTHDATA_FLAGS_ISTESTKIT);
            }
        }

        public const string TestCaseFlowtokenKey = "CSGInfo.Flowtoken";

        /// <summary>
        /// Gets the test case flowtoken that is associated with the current thread.
        /// </summary>
        /// <returns>The test case flowtoken that is associated with the current thread.</returns>
        public static ulong GetTestCaseFlowtoken ()
        {
            ulong ans;
            ThreadTracker.TryGetSetDefault(TestCaseFlowtokenKey, out ans, RandomEx.GlobalRandGen.NextUlong());
            return ans;
        }


        public void Initialize()
        {
            machinePuid = DefaultMachineId;
            titleId = 0xFFFE0000;
            titleVersion = 1;

            clientVersion = 0;

            userFlag0 = 0x00006700;
            userFlag1 = 0x00006700;
            userFlag2 = 0x00006700;
            userFlag3 = 0x00006700;

            flowToken = GetTestCaseFlowtoken();

            ClearServices();

            AddService(XOService.Base_Subscription);
            AddService(XOService.User_Account);
            AddService(XOService.Billing_Offering);
            AddService(XOService.Signature_Server);
            AddService(XOService.Stats);
            AddService(XOService.Storage);
            AddService(XOService.PresNotification);
            AddService(XOService.DRM);
            AddService(XOService.Crypto);
            AddService(XOService.Lists);
            AddService(XOService.Liveinfo);

            // set up defaults
            SetPrivilege(XOn.XPRIVILEGE_ADD_FRIEND);
            SetPrivilege(XOn.XPRIVILEGE_MULTIPLAYER_SESSIONS);
            SetPrivilege(XOn.XPRIVILEGE_COMMUNICATIONS);
            SetPrivilege(XOn.XPRIVILEGE_COMMUNICATIONS_FRIENDS_ONLY);
            SetPrivilege(XOn.XPRIVILEGE_PROFILE_VIEWING);
            SetPrivilege(XOn.XPRIVILEGE_PROFILE_VIEWING_FRIENDS_ONLY);
            SetPrivilege(XOn.XPRIVILEGE_USER_CREATED_CONTENT);
            SetPrivilege(XOn.XPRIVILEGE_USER_CREATED_CONTENT_FRIENDS_ONLY);
            SetPrivilege(XOn.XPRIVILEGE_PURCHASE_CONTENT);
            SetPrivilege(XOn.XPRIVILEGE_PRESENCE);
            SetPrivilege(XOn.XPRIVILEGE_PRESENCE_FRIENDS_ONLY);
            SetPrivilege(XOn.XPRIVILEGE_XBOX1_LIVE_ACCESS);
            SetPrivilege(XOn.XPRIVILEGE_BILLING_SWITCHING);
            SetPrivilege(XOn.XPRIVILEGE_PASSPORT_SWITCHING);  
            SetPrivilege(XOn.XPRIVILEGE_SHARE_FRIENDS_LIST);
            SetPrivilege(XOn.XPRIVILEGE_SHARE_FRIENDS_LIST_FRIENDS_ONLY);
            SetPrivilege(XOn.XPRIVILEGE_CLOUD_SAVED_GAMES);
            


            UserExists = 1;
        }

        private const uint USER_TIERID_MASK = 0x00F00000;
        private const byte USER_TIERID_SHIFT = 20;

        public void SetTier(int userSlot, uint tier)
        {
            uint tierbits = (uint)((tier << USER_TIERID_SHIFT) & USER_TIERID_MASK);
            switch (userSlot)
            {
                case 0:
                    userFlag0 = (userFlag0 & ~USER_TIERID_MASK) | tierbits;
                    break;
                case 1:
                    userFlag1 = (userFlag1 & ~USER_TIERID_MASK) | tierbits;
                    break;
                case 2:
                    userFlag2 = (userFlag2 & ~USER_TIERID_MASK) | tierbits;
                    break;
                case 3:
                    userFlag3 = (userFlag3 & ~USER_TIERID_MASK) | tierbits;
                    break;
            }
        }

        public uint GetTier(int userSlot)
        {
            switch (userSlot)
            {
                case 0:
                    return ((userFlag0 & USER_TIERID_MASK) >> USER_TIERID_SHIFT);
                case 1:
                    return ((userFlag1 & USER_TIERID_MASK) >> USER_TIERID_SHIFT);
                case 2:
                    return ((userFlag2 & USER_TIERID_MASK) >> USER_TIERID_SHIFT);
                case 3:
                    return ((userFlag3 & USER_TIERID_MASK) >> USER_TIERID_SHIFT);
            }
            return 0;
        }

        public void SetRegionInfo(uint countryID, uint languageID)
        {
            if (languageID != 0)
            {
                this.languageID = (ushort)languageID;
                this.userFlag0 = UserFlagsUtil.SetUserLanguageId(this.userFlag0, languageID);
                this.userFlag1 = UserFlagsUtil.SetUserLanguageId(this.userFlag1, languageID);
                this.userFlag2 = UserFlagsUtil.SetUserLanguageId(this.userFlag2, languageID);
                this.userFlag3 = UserFlagsUtil.SetUserLanguageId(this.userFlag3, languageID);
            }

            if (countryID != 0)
            {
                this.userFlag0 = UserFlagsUtil.SetUserCountryId(this.userFlag0, countryID);
                this.userFlag1 = UserFlagsUtil.SetUserCountryId(this.userFlag1, countryID);
                this.userFlag2 = UserFlagsUtil.SetUserCountryId(this.userFlag2, countryID);
                this.userFlag3 = UserFlagsUtil.SetUserCountryId(this.userFlag3, countryID);
            }
        }

        public byte[] Key
        {
            get
            {
                byte[] k = new byte[16];
                k[0] = this.key00;
                k[1] = this.key01;
                k[2] = this.key02;
                k[3] = this.key03;
                k[4] = this.key04;
                k[5] = this.key05;
                k[6] = this.key06;
                k[7] = this.key07;
                k[8] = this.key08;
                k[9] = this.key09;
                k[10] = this.key10;
                k[11] = this.key11;
                k[12] = this.key12;
                k[13] = this.key13;
                k[14] = this.key14;
                k[15] = this.key15;
                return k;
            }
        }

        public bool SetKey(byte[] key)
        {
            if (key.GetLength(0) != 16)
            {
                Debug.Assert(true, "key must be 16 bytes!", "");
                return false;
            }
            this.key00 = key[0];
            this.key01 = key[1];
            this.key02 = key[2];
            this.key03 = key[3];
            this.key04 = key[4];
            this.key05 = key[5];
            this.key06 = key[6];
            this.key07 = key[7];
            this.key08 = key[8];
            this.key09 = key[9];
            this.key10 = key[10];
            this.key11 = key[11];
            this.key12 = key[12];
            this.key13 = key[13];
            this.key14 = key[14];
            this.key15 = key[15];

            return true;
        }

        //note that this also clears priviliges
        public void ClearServices()
        {
            this.wNumPrivileges = 0;
            this.wNumDwordServices = 0;
            this.dwPrivileges0 = 0;
            this.dwPrivileges1 = 0;
            this.dwPrivileges2 = 0;
            this.dwPrivileges3 = 0;
            this.dwPrivileges4 = 0;
            this.dwPrivileges5 = 0;
            this.dwPrivileges6 = 0;
            this.dwPrivileges7 = 0;
            this.dwServiceID0 = 0;
            this.dwServiceID1 = 0;
            this.dwServiceID2 = 0;
            this.dwServiceID3 = 0;

            dwPrivileges5User0=0;
            dwPrivileges6User0=0;
            dwPrivileges7User0=0;
            dwPrivileges5User1=0;
            dwPrivileges6User1=0;
            dwPrivileges7User1=0;
            dwPrivileges5User2=0;
            dwPrivileges6User2=0;
            dwPrivileges7User2=0;
            dwPrivileges5User3=0;
            dwPrivileges6User3=0;
            dwPrivileges7User3=0;
        }

        unsafe public bool ClearService(XOService service) { return ClearService((int)service); }
        unsafe public bool ClearService(int svcId)
        {
            return ServiceActionHelper(svcId, ServiceAction.ClearValue);
        }

        unsafe public bool GetService(XOService service) { return GetService((int)service); }
        unsafe public bool GetService(int svcId)
        {
            return ServiceActionHelper(svcId, ServiceAction.GetValue);
        }

        unsafe public bool AddService(XOService service) { return AddService((int)service); }
        unsafe public bool AddService(int svcId)
        {
            return ServiceActionHelper(svcId, ServiceAction.SetValue);
        }

        //this should be avoided going forward - sets the privilege for all users
        public void SetPrivilege(uint priv)
        {
            if (priv<128 || priv>255) //privileges as a whole are in the range 128-255
            {
                throw new ArgumentException(priv+" is not a valid privilege number.");
            }

            if (priv>=160)
            {
                SetUserPrivilege(0, priv);
                SetUserPrivilege(1, priv);
                SetUserPrivilege(2, priv);
                SetUserPrivilege(3, priv);
            }
            else
            {
                SetMachinePrivilege(priv);
            }
        }

        //sets the privilege for a specific user in the v4 authdata, or all users in the v3 authdata
        public unsafe void SetUserPrivilege(int userIndex, uint priv)
        {
            if (priv<160 || priv>255) //per-user privileges are in the range 160-255
            {
                throw new ArgumentException(priv+" is not a valid user privilege number.");
            }

            uint dwordIndex=priv/32;    // 5...7
            uint bitIndex=priv%32;      // 0...31

            //shared
            fixed (uint* pSharedPriv=&dwPrivileges4)
            {
                SetDwordBlockBit(pSharedPriv, dwordIndex-4, bitIndex, true);
            }

            //per-user
            uint userDwordIndex=(uint)userIndex*3;
            dwordIndex-=5; //0..2
            fixed (uint* pSpecificPriv=&dwPrivileges5User0)
            {
                SetDwordBlockBit(pSpecificPriv, userDwordIndex+dwordIndex, bitIndex, true);
            }

            CountSharedPrivileges();
        }

        //this should be avoided going forward - clears the privilege for all users
        public unsafe void UnsetPrivilege(uint priv)
        {
            if (priv<128 || priv>255) //privileges as a whole are in the range 128-255
            {
                throw new ArgumentException(priv+" is not a valid privilege number.");
            }

            if (priv>=160)
            {
                UnsetUserPrivilege(0, priv);
                UnsetUserPrivilege(1, priv);
                UnsetUserPrivilege(2, priv);
                UnsetUserPrivilege(3, priv);
            }
            else
            {
                UnsetMachinePrivilege(priv);
            }
        }

        //sets the privilege for a specific user in the v4 authdata, or all users in the v3 authdata
        public unsafe void UnsetUserPrivilege(int userIndex, uint priv)
        {
            if (priv<160 || priv>255) //per-user privileges are in the range 160-255
            {
                throw new ArgumentException(priv+" is not a valid user privilege number.");
            }

            uint dwordIndex=priv/32;    // 5...7
            uint bitIndex=priv%32;      // 0...31

            //shared
            fixed (uint* pSharedPriv=&dwPrivileges4)
            {
                SetDwordBlockBit(pSharedPriv, dwordIndex-4, bitIndex, false);
            }

            //per-user
            uint userDwordIndex=(uint)userIndex*3;
            dwordIndex-=5; //0..2
            fixed (uint* pSpecificPriv=&dwPrivileges5User0)
            {
                SetDwordBlockBit(pSpecificPriv, userDwordIndex+dwordIndex, bitIndex, false);
            }

            CountSharedPrivileges();
        }

        public unsafe void SetMachinePrivilege(uint priv)
        {
            if (priv<128 || priv>=160) //machine privileges in the range 128-159
            {
                throw new ArgumentException(priv+" is not a valid machine privilege number.");
            }

            uint dwordIndex=priv/32;    // 4 always
            uint bitIndex=priv%32;      // 0...31

            //shared
            fixed (uint* pSharedPriv=&dwPrivileges4)
            {
                SetDwordBlockBit(pSharedPriv, dwordIndex-4, bitIndex, true);
            }

            CountSharedPrivileges();
        }

        public unsafe void UnsetMachinePrivilege(uint priv)
        {
            if (priv<128 || priv>=160) //machine privileges in the range 128-159
            {
                throw new ArgumentException(priv+" is not a valid machine privilege number.");
            }

            uint dwordIndex=priv/32;    // 4 always
            uint bitIndex=priv%32;      // 0...31

            //shared
            fixed (uint* pSharedPriv=&dwPrivileges4)
            {
                SetDwordBlockBit(pSharedPriv, dwordIndex-4, bitIndex, false);
            }

            CountSharedPrivileges();
        }

        private void CountSharedPrivileges()
        {
            wNumPrivileges=0;
            for (int i=0; i<32; ++i)
            {
                wNumPrivileges+=(ushort)(0!=(dwPrivileges4&(1<<i))?1:0);
                wNumPrivileges+=(ushort)(0!=(dwPrivileges5&(1<<i))?1:0);
                wNumPrivileges+=(ushort)(0!=(dwPrivileges6&(1<<i))?1:0);
                wNumPrivileges+=(ushort)(0!=(dwPrivileges7&(1<<i))?1:0);
            }
        }

        unsafe private void SetDwordBlockBit(uint *dwordBase, uint dwordOffset, uint bit, bool set)
        {
            if (set)
            {
                dwordBase[dwordOffset]|=(uint)(1<<(int)bit);
            }
            else
            {
                dwordBase[dwordOffset]&=~(uint)(1<<(int)bit);
            }
        }

        public ulong GetUserPuid(int index)
        {
            ulong puid = 0;
            switch (index)
            {
                case 0:
                    puid = this.userPuid0;
                    break;
                case 1:
                    puid = this.userPuid1;
                    break;
                case 2:
                    puid = this.userPuid2;
                    break;
                case 3:
                    puid = this.userPuid3;
                    break;
                default:
                    throw new Exception("There are only 4 users in the SGInfo and you asked for #" + index);
            }
            return puid;                
        }

        public void SetUserPuid(int index, ulong userPuid)
        {            
            switch (index)
            {
                case 0:
                    userPuid0 = userPuid;
                    break;
                case 1:
                    userPuid1 = userPuid;
                    break;
                case 2:
                    userPuid2 = userPuid;
                    break;
                case 3:
                    userPuid3 = userPuid;
                    break;
                default:
                    throw new Exception("There are only 4 users in the SGInfo and you tried to set #" + index);
            }            
        }

        public uint GetUserLanguageId(int index)
        {
            uint languageId = 0;
            switch (index)
            {
                case 0:
                    languageId = UserFlagsUtil.UserLanguageId(userFlag0);
                    break;
                case 1:
                    languageId = UserFlagsUtil.UserLanguageId(userFlag1);
                    break;
                case 2:
                    languageId = UserFlagsUtil.UserLanguageId(userFlag2);
                    break;
                case 3:
                    languageId = UserFlagsUtil.UserLanguageId(userFlag3);
                    break;                    
                default:
                    throw new Exception("There are only 4 users in the SGInfo and you tried to set #" + index);
            }
            return languageId;
        }

        public uint GetUserCountryId(int index)
        {
            uint countryId = 0;
            switch (index)
            {
                case 0:
                    countryId = UserFlagsUtil.UserCountryId(userFlag0);
                    break;
                case 1:
                    countryId = UserFlagsUtil.UserCountryId(userFlag1);
                    break;
                case 2:
                    countryId = UserFlagsUtil.UserCountryId(userFlag2);
                    break;
                case 3:
                    countryId = UserFlagsUtil.UserCountryId(userFlag3);
                    break;
                default:
                    throw new Exception("There are only 4 users in the SGInfo and you tried to set #" + index);
            }
            return countryId;
        }

        private enum ServiceAction
        {
            SetValue,
            ClearValue,
            GetValue
        };
        // Consolidate the logic into one place, should help with debugging any bugs in the bit shifting junk
        unsafe private bool ServiceActionHelper(int svcId, ServiceAction action)
        {
            //this should never be passed privileges anymore as it doesn't handle them right after AuthDataV4
            if (svcId>=128 && svcId<=255)
            {
                throw new ArgumentException(svcId+" is not a valid service number.");
            }

            // I'm basing this off \private\common\service\SGInfo.cs
            // and also xonlinep.h (see CAuthData3).  If svcId > 0 and < 256, then
            // it is set as a bit in the dwPrivileges array.  Otherwise, it goes in 
            // the dwServiceID array, which is used for abnormal service IDs like PSO
            // and LSP stuff.
            bool exists = false;
            // This is a privilege or base service
            if (svcId > 0 && svcId < 256)
            {
                int dwordIndex = svcId / 32;    // 0...7
                int bitIndex = svcId % 32;      // 0...31
                uint mask = ((uint)1) << bitIndex;
                //uint notMask = ((uint)0xFFFFFFFF) ^ mask;
                fixed (uint* pPriv = &dwPrivileges0)
                {
                    exists = (pPriv[dwordIndex] & mask) == mask;
                    if (ServiceAction.SetValue == action)
                    {
                        // Only add if it doesn't exist already to keep counts in check
                        if (!exists)
                        {
                            pPriv[dwordIndex] |= mask;
                        }
                    }
                    else if (ServiceAction.ClearValue == action)
                    {
                        // Only clear if it does exist to keep counts in check
                        if (exists)
                        {
                            pPriv[dwordIndex] ^= mask;
                        }
                    }
                    else if (ServiceAction.GetValue == action)
                    {
                    }
                }
            }
            // Not in dwPrivileges array, this is in the dwServiceID array
            else
            {
                int i;
                fixed (uint* pService = &dwServiceID0)
                {
                    // Does it exist?
                    for (i = 0; i < 4; i++)
                    {
                        if (pService[i] == svcId)
                        {
                            exists = true;
                            break;
                        }
                    }

                    if (ServiceAction.SetValue == action && !exists)
                    {
                        // Find empty slot.  If full, do nothing.
                        for (i = 0; i < 4; i++)
                        {
                            if (pService[i] == 0)
                            {
                                pService[i] = (uint)svcId;
                                wNumDwordServices++;
                                break;
                            }
                        }
                    }
                    else if (ServiceAction.ClearValue == action && exists)
                    {
                        // hmm.. have to find it again
                        for (i = 0; i < 4; i++)
                        {
                            if (pService[i] == (uint)svcId)
                            {
                                pService[i] = 0;
                                wNumDwordServices--;
                                break;
                            }
                        }
                    }
                    else if (ServiceAction.GetValue == action)
                    {
                    }
                }
            }
            return exists;
        }

        public CSGInfo ShallowClone()
        {
            return ((CSGInfo)this.MemberwiseClone());
        }

        private const ushort XONLINE_XENON_AUTHDATA_VERSION = 0x03;
        private const ushort HTTP_HEADER_AUTH_DATA_VERSION = 3;

        public byte[] GetHttpAuthHeaderBytes(IPEndPoint ep)
        {
            MemoryStream m = new MemoryStream();
            BinaryWriter w = new BinaryWriter(m);

            w.Write(HTTP_HEADER_AUTH_DATA_VERSION);

            // Receiving port and address 
            w.Write((ushort)ep.Port);
            byte[] addrBytes = ep.Address.GetAddressBytes();
            uint addr =
                ((uint)addrBytes[3] << 24) |
                ((uint)addrBytes[2] << 16) |
                ((uint)addrBytes[1] << 8) |
                ((uint)addrBytes[0] << 0);
            w.Write(addr);

            // Nonce - supposed to be random value identifying session. Seems to work fine as 0 for HTTPAuth
            w.Write((ulong)0);

            w.Write(XONLINE_XENON_AUTHDATA_VERSION);
            // wAuthData size - 0 works fine here as well for all the cases 
            w.Write((ushort)0);
            w.Write(wMajorVersion);
            w.Write(wMinorVersion);
            w.Write(wBuildNumber);
            w.Write(wQFENumber);
            w.Write(titleId);
            w.Write(titleVersion);
            w.Write(titleRegion);
            w.Write(consoleRegion);
            w.Write(mediaID);
            w.Write(languageID);
            w.Write(authDataFlags);

            w.Write(wNumPrivileges);
            w.Write(dwPrivileges0);
            w.Write(dwPrivileges1);
            w.Write(dwPrivileges2);
            w.Write(dwPrivileges3);
            w.Write(dwPrivileges4);
            w.Write(dwPrivileges5);
            w.Write(dwPrivileges6);
            w.Write(dwPrivileges7);

            w.Write(machinePuid);

            w.Write(userPuid0);
            w.Write(userFlag0);
            w.Write(userPuid1);
            w.Write(userFlag1);
            w.Write(userPuid2);
            w.Write(userFlag2);
            w.Write(userPuid3);
            w.Write(userFlag3);


            w.Write(userTrust0);
            w.Write(userTrust1);
            w.Write(userTrust2);
            w.Write(userTrust3);

            w.Write(wNumDwordServices);
            w.Write(dwServiceID0);
            w.Write(dwServiceID1);
            w.Write(dwServiceID2);
            w.Write(dwServiceID3);

            w.Write(altTitleId0);
            w.Write(altTitleId1);
            w.Write(altTitleId2);
            w.Write(altTitleId3);

            w.Write(key00);
            w.Write(key01);
            w.Write(key02);
            w.Write(key03);
            w.Write(key04);
            w.Write(key05);
            w.Write(key06);
            w.Write(key07);
            w.Write(key08);
            w.Write(key09);
            w.Write(key10);
            w.Write(key11);
            w.Write(key12);
            w.Write(key13);
            w.Write(key14);
            w.Write(key15);

            string header = "HTTPAuthData:" + Convert.ToBase64String(m.ToArray()) + "\r\n";
            return System.Text.Encoding.ASCII.GetBytes(header);

        }

        /// <summary>
        /// Copies the data in this CSGInfo to the authdata object given.
        /// </summary>
        /// <param name="authdata">The object to write to.</param>
        public void CopyToAuthdata (Authdata_Base authdata)
        {
            authdata.MajorVersion = wMajorVersion;
            authdata.MinorVersion = wMinorVersion;
            authdata.BuildNumber = wBuildNumber;
            authdata.QFENumber = wQFENumber;

            authdata.XboxID = machinePuid;

            if (authdata is Authdata_Xenon)
            {
                CopyToAuthdata((Authdata_Xenon)authdata);
            }
            else
            {
                throw new NotImplementedException("Only Authdata_Xenon is supported by CopyToAuthdata currently.");
            }
        }

        /// <summary>
        /// Copies the data in this CSGInfo to the authdata object given.
        /// </summary>
        /// <param name="authdata">The object to write to.</param>
        private void CopyToAuthdata (Authdata_Xenon authdata)
        {
            authdata.dwTitleID = titleId;
            authdata.dwTitleRegion = titleRegion;
            authdata.dwTitleVersion = titleVersion;

            authdata.dwConsoleRegion = consoleRegion;
            authdata.dwMediaID = mediaID;
            authdata.wLanguageID = languageID;
            authdata.dwAuthDataFlags = authDataFlags;

            authdata.wNumPrivileges = wNumPrivileges;
            authdata.dwPrivileges[0] = dwPrivileges0;
            authdata.dwPrivileges[1] = dwPrivileges1;
            authdata.dwPrivileges[2] = dwPrivileges2;
            authdata.dwPrivileges[3] = dwPrivileges3;
            authdata.dwPrivileges[4] = dwPrivileges4;
            authdata.dwPrivileges[5] = dwPrivileges5;
            authdata.dwPrivileges[6] = dwPrivileges6;
            authdata.dwPrivileges[7] = dwPrivileges7;

            if (authdata.users == null)
            {
                authdata.users = new XUserID[4];
            }
            authdata.users[0].qwUserID = userPuid0;
            authdata.users[0].dwUserFlags = userFlag0;
            authdata.users[1].qwUserID = userPuid1;
            authdata.users[1].dwUserFlags = userFlag1;
            authdata.users[2].qwUserID = userPuid2;
            authdata.users[2].dwUserFlags = userFlag2;
            authdata.users[3].qwUserID = userPuid3;
            authdata.users[3].dwUserFlags = userFlag3;

            authdata.afltTrustFactor[0] = userTrust0;
            authdata.afltTrustFactor[1] = userTrust1;
            authdata.afltTrustFactor[2] = userTrust2;
            authdata.afltTrustFactor[3] = userTrust3;

            authdata.wNumDwordServices = wNumDwordServices;
            authdata.dwServiceID[0] = dwServiceID0;
            authdata.dwServiceID[1] = dwServiceID1;
            authdata.dwServiceID[2] = dwServiceID2;
            authdata.dwServiceID[3] = dwServiceID3;

            authdata.dwAltTitleID[0] = altTitleId0;
            authdata.dwAltTitleID[1] = altTitleId1;
            authdata.dwAltTitleID[2] = altTitleId2;
            authdata.dwAltTitleID[3] = altTitleId3;

            authdata.abKey[0] = key00;
            authdata.abKey[1] = key01;
            authdata.abKey[2] = key02;
            authdata.abKey[3] = key03;
            authdata.abKey[4] = key04;
            authdata.abKey[5] = key05;
            authdata.abKey[6] = key06;
            authdata.abKey[7] = key07;
            authdata.abKey[8] = key08;
            authdata.abKey[9] = key09;
            authdata.abKey[10] = key10;
            authdata.abKey[11] = key11;
            authdata.abKey[12] = key12;
            authdata.abKey[13] = key13;
            authdata.abKey[14] = key14;
            authdata.abKey[15] = key15;
        }

        /// <summary> Fills in this structure from a real authdata structure. </summary>
        public void CopyFromXkdcAuthdata(XboxAuthDataBase authdata)
        {
            if (authdata == null)
            {
                throw new System.ArgumentException("authdata may not be null.");
            }

            ClearServices();

            wMajorVersion = authdata.ClientMajorVersion;
            wMinorVersion = authdata.ClientMinorVersion;
            wBuildNumber = authdata.ClientBuildNumber;
            wQFENumber = authdata.ClientQFENumber;

            machinePuid = authdata.XboxID;
            titleId = authdata.TitleID;
            titleVersion = authdata.TitleVersion;
            titleRegion = authdata.TitleRegion;

            key00 = authdata.Key[0];
            key01 = authdata.Key[1];
            key02 = authdata.Key[2];
            key03 = authdata.Key[3];
            key04 = authdata.Key[4];
            key05 = authdata.Key[5];
            key06 = authdata.Key[6];
            key07 = authdata.Key[7];
            key08 = authdata.Key[8];
            key09 = authdata.Key[9];
            key10 = authdata.Key[10];
            key11 = authdata.Key[11];
            key12 = authdata.Key[12];
            key13 = authdata.Key[13];
            key14 = authdata.Key[14];
            key15 = authdata.Key[15];

            userPuid0 = authdata.GetUser(0).UserID;
            userFlag0 = authdata.GetUser(0).UserFlags;
            userPuid1 = authdata.GetUser(1).UserID;
            userFlag1 = authdata.GetUser(1).UserFlags;
            userPuid2 = authdata.GetUser(2).UserID;
            userFlag2 = authdata.GetUser(2).UserFlags;
            userPuid3 = authdata.GetUser(3).UserID;
            userFlag3 = authdata.GetUser(3).UserFlags;

            userTrust0 = authdata.GetUserTrustFactor(0);
            userTrust1 = authdata.GetUserTrustFactor(1);
            userTrust2 = authdata.GetUserTrustFactor(2);
            userTrust3 = authdata.GetUserTrustFactor(3);

            foreach (uint s in authdata.GetByteServices())
            {
                AddService((XOService)s);
            }

            foreach (uint s in authdata.GetDwordServices())
            {
                AddService((XOService)s);
            }

            altTitleId0 = authdata.GetAltTitleId(0);
            altTitleId1 = authdata.GetAltTitleId(1);
            altTitleId2 = authdata.GetAltTitleId(2);
            altTitleId3 = authdata.GetAltTitleId(3);

            if (authdata is XenonAuthDataBase)
            {
                XenonAuthDataBase xenonAuthdata = (XenonAuthDataBase)authdata;

                authDataFlags = xenonAuthdata.AuthDataFlags;
                consoleRegion = xenonAuthdata.ConsoleRegion;
                mediaID = xenonAuthdata.MediaId;
                languageID = xenonAuthdata.LanguageId;

                if (authdata is Xenon2XkdcAuthData)
                {
                    Xenon2XkdcAuthData xenon2Authdata = (Xenon2XkdcAuthData)authdata;

                    for (uint u=0; u<4; ++u)
                    {
                        for (uint p=128; p<=255; ++p)
                        {
                            if (xenon2Authdata.HasPrivilege(p, u))
                            {
                                SetUserPrivilege((int)u, p);
                            }
                        }
                    }

                    flowToken = xenon2Authdata.FlowToken;
                }
                else //does not have per-user privileges
                {
                    for (uint p=128; p<=255; ++p)
                    {
                        if (xenonAuthdata.HasPrivilege(p))
                        {
                            SetPrivilege(p);
                        }
                    }

                    flowToken = 0;
                }
            }
            else //old xbox authdata doesn't have these
            {
                authDataFlags = 0;
                consoleRegion = 0;
                mediaID = 0;
                languageID = 0;

                flowToken = 0;
            }
        }
    }
}


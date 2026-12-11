using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ServerTestFramework.Utilities;
using ServerTestFramework.Database;

namespace ServerTestFramework.LiveService.UserAccount
{
    public class UserPrivileges
    {
        uint [] m_privileges;
        /*

        Privileges are stored as single bits in a field of 256 bits.  Bits are stored
        with the high bits being stored in the first of the 32 bytes in the array, 
        and so on.

        NOTE: is this the proper endian-ness for data sent over the wire?
        
        */

        public const int XONLINE_PRIVILEGE_DWORD_LENGTH = 8;
    
        public const int NUM_PRIVILEGE_BITS = 256;
        public const int NUM_PRIVILEGE_DWORDS = NUM_PRIVILEGE_BITS / 32;

        public const int XONLINE_TEST_PRIVILEGE1                               = 201;
        public const int XONLINE_TEST_PRIVILEGE2                               = 202;

        public const int XONLINE_PRIVILEGE_MIN                                 = 211;

        public const byte XPRIVILEGE_SHARE_CONTENT                             = 211;
        public const int XPRIVILEGE_UNSAFE_PROGRAMMING                         = 212;
        public const int XPRIVILEGE_FAMILY                                     = 213;
        public const int XPRIVILEGE_PREMIUM_CONTENT                            = 214;
        public const int XPRIVILEGE_BILLING_SWITCHING_REQUIRES_PIN             = 215;
        public const int XPRIVILEGE_PASSPORT_SWITCHING_REQUIRES_PIN            = 216;
        public const int XPRIVILEGE_PURCHASE_CONTENT_REQUIRES_PIN              = 217;
        public const int XPRIVILEGE_ADD_FRIEND_REQUIRES_PIN                    = 218;
        public const int XPRIVILEGE_PIN_AUTHENTICATED_USER                     = 219;
        public const int XPRIVILEGE_SOCIAL_NETWORK_SHARING                     = 220;
        public const int XPRIVILEGE_PII_ACCESS                                 = 221;
        public const int XPRIVILEGE_CONTENT_AUTHOR                             = 222;
        public const int XPRIVILEGE_PRIMETIME                                  = 223;
        public const int XPRIVILEGE_PREMIUM_VIDEO                              = 224;
        public const int XPRIVILEGE_USER_GRADUATION                            = 225;
        public const int XPRIVILEGE_MULTIPLAYER_DEDICATED_SERVER               = 226;
        public const int XONLINE_XPRIVILEGE_BILLING_SWITCHING                  = 227;
        public const int XONLINE_XPRIVILEGE_PASSPORT_SWITCHING                 = 228;
        public const int XONLINE_XPRIVILEGE_SHARE_FRIENDS_LIST_FRIENDS_ONLY    = 229;
        public const int XONLINE_XPRIVILEGE_SHARE_FRIENDS_LIST                 = 230;
        public const int XONLINE_XPRIVILEGE_METRO_ACCESS                       = 231;
        public const int XONLINE_XPRIVILEGE_SHARE_GAMERTAG_WITH_BUDDIES        = 232; 
        public const int XONLINE_XPRIVILEGE_SHARE_WLID_WITH_FRIENDS            = 233; 
        public const int XONLINE_XPRIVILEGE_VIDEO_COMMUNICATIONS_FRIENDS_ONLY  = 234; 
        public const int XONLINE_XPRIVILEGE_VIDEO_COMMUNICATIONS               = 235; 
        public const int XONLINE_XPRIVILEGE_TESTER_ACCESS                      = 236;
        public const int XONLINE_XPRIVILEGE_MUSIC_EXPLICIT_CONTENT             = 237;
        public const int XONLINE_XPRIVILEGE_TRADE_CONTENT                      = 238;
        public const int XONLINE_XPRIVILEGE_PREVIOUS_LIVE_PROTOCOLS            = 239;
        public const int XONLINE_XPRIVILEGE_CROSS_PLATFORM_SYSTEM_COMMUNICATION= 240;
        public const int XONLINE_XPRIVILEGE_CROSS_PLATFORM_MULTIPLAYER         = 241;
        public const int XONLINE_XPRIVILEGE_XBOX1_LIVE_ACCESS                  = 242;
        public const int XONLINE_XPRIVILEGE_PRESENCE_FRIENDS_ONLY              = 243;
        public const int XONLINE_XPRIVILEGE_PRESENCE                           = 244;
        public const int XONLINE_XPRIVILEGE_PURCHASE_CONTENT                   = 245;
        public const int XONLINE_XPRIVILEGE_USER_CREATED_CONTENT_FRIENDS_ONLY  = 246;
        public const int XONLINE_XPRIVILEGE_USER_CREATED_CONTENT               = 247;
        public const int XONLINE_XPRIVILEGE_PROFILE_VIEWING_FRIENDS_ONLY       = 248;
        public const int XONLINE_XPRIVILEGE_PROFILE_VIEWING                    = 249;
        public const int XONLINE_XPRIVILEGE_VIDEO_MESSAGING_SEND               = 250;
        public const int XONLINE_XPRIVILEGE_COMMUNICATIONS_FRIENDS_ONLY        = 251;
        public const int XONLINE_XPRIVILEGE_COMMUNICATIONS                     = 252;
        public const int XONLINE_XPRIVILEGE_MULTIPLAYER_ENABLED_BY_TIER        = 253;
        public const int XONLINE_XPRIVILEGE_MULTIPLAYER_SESSIONS               = 254;
        public const int XONLINE_XPRIVILEGE_ADD_FRIEND                         = 255;
        public const int XONLINE_PRIVILEGE_MAX                                 = 255;

        // need to update the lists below whenever there are privilege changes, add/update/delete.
        public readonly static byte[] _silverDefaults = { 211, 212, 220, 226, 227, 228, 229, 230, 231, 234, 237, 240, 243, 244, 245, 246, 247, 248, 249, 251, 252, 255 }; //21                                           
        // differences are 223, 224, 238, 242, 250, 253, 254
        public readonly static byte[] _goldDefaults = { 209, 211, 212, 220, 223, 224, 226, 227, 228, 229, 230, 231, 234, 237, 238, 240, 242, 243, 244, 245, 246, 247, 248, 249, 250, 251, 252, 253, 254, 255 };  //30
        public readonly static byte[] _freeTrialAddon = new byte[] { 223, 224, 254 };
        // the 48 Gameplay offer (0xFFFE07D10990000A) in TitleVault have privileges, 223, 224, 254
        public readonly static byte[] _48HoursGamePlayAddon = new byte[] { 223, 224, 254 };

        // only used by constructors
        private void Init()
        {
            m_privileges = new uint[NUM_PRIVILEGE_DWORDS];

            for (int i = 0; i < NUM_PRIVILEGE_DWORDS; i++)
                m_privileges[i] = 0;
        }

        public UserPrivileges()
        {
            Init();
        }

        public UserPrivileges(bool setAllPrivs)
        {
            Init();

            // init those privilege bits
            SetAllPrivs(setAllPrivs);
        }
    
        public UserPrivileges(uint [] privileges)
        {
            if (privileges.Length != NUM_PRIVILEGE_DWORDS)
                throw new Exception("Expecting exactly " + NUM_PRIVILEGE_DWORDS + " privilege bytes");
            
            m_privileges = privileges;
        }

        public bool GetPrivilege(int index)
        {
            ulong ul = m_privileges[index / 32];
            ulong mask = (uint)1 << (index % 32);

            return (ul & mask) == mask;
        }

        public void SetPrivilege(int privilege, bool setting)
        {
            this[privilege] = setting;
        }

        public void SetPrivilege(bool allPrivs, int privilege, bool setting)
        {
            SetAllPrivs(allPrivs);
            this[privilege] = setting;
        }

        public void SetPrivilege(int[] privileges, bool setting)
        {
            for (int i = 0; i < privileges.GetLength(0); i++)
            {
                this[privileges[i]] = setting;
            }
        }

        public void SetAllPrivs(bool setting)
        {
            for (int i=XONLINE_PRIVILEGE_MIN; i<=XONLINE_PRIVILEGE_MAX; i++)
            {
                this[i] = setting;
            }
        }

        public void CopyAllPrivs(uint[] privileges)
        {
            if (privileges.Length != NUM_PRIVILEGE_DWORDS)
                throw new Exception("Expecting exactly " + NUM_PRIVILEGE_DWORDS + " privilege bytes");
            
            for (int i = 0; i < NUM_PRIVILEGE_DWORDS; i++)
                m_privileges[i] = privileges[i];
        }

        public override string ToString()
        {
            // generates a string of 0's and 1's which represent the 256 privileges
            // the first 1 or 0 corresponds to privilege #0, and so on...
        
            StringBuilder privileges = new StringBuilder(NUM_PRIVILEGE_BITS);

            for (int i = 0; i < NUM_PRIVILEGE_BITS; i++)
            {
                if (this[i] == true)
                    privileges.Append('1');
                else
                    privileges.Append('0');
            }

            return privileges.ToString();
        }

        public uint[] ToStringArray()
        {
            List<uint> privs = new List<uint>();

            for (int i = XONLINE_PRIVILEGE_MIN; i <= XONLINE_PRIVILEGE_MAX; i++)
            {
                if (this[i] == true)
                    privs.Add((uint)i);
            }

            return privs.ToArray();
        }

        public string ToStringAllPrivileges()
        {
            // generates a string of 0's and 1's which represent the 256 privileges
            // the first 1 or 0 corresponds to privilege #0, and so on...

            StringBuilder privileges = new StringBuilder(NUM_PRIVILEGE_BITS);

            for (int i = XONLINE_PRIVILEGE_MAX; i >= XONLINE_PRIVILEGE_MIN; i--)
            {
                if (this[i] == true)
                    privileges.Append('1');
                else
                    privileges.Append('0');
            }

            return privileges.ToString();
        }

        public bool this[int index]
        {
            // get or set individual bits within the privilege set
        
            get
            {
                ulong ul = m_privileges[index / 32];
                ulong mask = (uint) 1 << (index % 32);
            
                return (ul & mask) == mask;
            }

            set
            {
                // need to disable this check for testing settings outside the min and max
                //if (index < XONLINE_PRIVILEGE_MIN || index > XONLINE_PRIVILEGE_MAX)
                //    throw new Exception("UserPrivileges: index out of range " + index);
            
                uint ul = m_privileges[index / 32];
                uint mask = (uint) 1 << (index % 32);
            
                if (value == true)
                    ul = ul | mask;
                else
                    ul = ul & (0xFFFFFFFF - mask);

                m_privileges[index / 32] = ul;
            }
        }

        public uint [] ToArray()
        {
            return m_privileges;
        }

        public override bool Equals(object obj)
        {
            if (obj.GetType() != typeof(UserPrivileges))
                return base.Equals(obj);

            uint[] privArray1 = m_privileges;
            uint[] privArray2 = ((UserPrivileges)obj).ToArray();

            if (privArray1.Length != privArray2.Length)
                return false;
            for (int i=0; i < privArray1.Length; i++)
            {
                if (privArray1[i] != privArray2[i])
                    return false;
            }
            return true;
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        public void MaxPrivs()
        {
            // get the array from the database
            int[] privs = UodbWS.GetAllValidPrivileges();
            foreach (int i in privs)
            {
                this[i] = true;
            }
        }

        private static UserPrivileges FromBytes(byte[] data)
        {
            UserPrivileges privileges = new UserPrivileges();
            for (int i = 0; i < data.GetLength(0); i++)
            {
                privileges.UnsafeSet(data[i], true);
            }
            return privileges;
        }

        public static UserPrivileges GetSilverDefaults()
        {
            return FromBytes(_silverDefaults);
        }

        public static UserPrivileges GetGoldDefaults()
        {
            return FromBytes(_goldDefaults);
        }

        protected void UnsafeSet(int index, bool value)
        {
            if (index > 255)
            {
                throw new ArgumentOutOfRangeException("This data can only hold 256 bits of information.", "index");
            }
            uint ul = m_privileges[index / 32];
            uint mask = (uint)1 << (index % 32);

            if (value == true)
                ul = ul | mask;
            else
                ul = ul & (0xFFFFFFFF - mask);

            m_privileges[index / 32] = ul;
        }
        
    }
}

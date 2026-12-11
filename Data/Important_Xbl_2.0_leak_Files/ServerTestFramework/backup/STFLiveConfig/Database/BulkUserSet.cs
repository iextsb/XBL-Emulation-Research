
using System;
using System.Text;

namespace ServerTestFramework.Database
{
    ///
    /// Class to represent a set of bulk users. These users a represented as a base
    /// ID and are gauranteed to have a few useful properties:
    /// 
    /// 1: PUIDs in the range Base + [0,n) offset where Base is the base offset of the set
    ///     and n is the count of users in the set.
    /// 2: Web Puids in the range 0x0001ffffffffffff + BaseLow + [0,n] where BaseLow is the lo 32 bit
    ///     value of the PUID. This is done to gaurantee unique web IDs that are distiguishable from
    ///     normal user PUIDs.
    /// 3: Gamertags where the first 2 bytes are the passed in prefix, and the last 13 bytes are a base
    ///     32 encoding of the PUID. This is done to allow username/puid calculation from the PUID/gamertag 
    ///     without database reads. Use the built-in methods this class for help in doing this.
    ///
    public class BulkUserSetBase
    {
        // Base32 encoding/decoding tables.
        static protected byte []_EncTab;
        static protected byte []_DecTab;
        static BulkUserSetBase()
        {
            _GenerateTables();
        }

        public ulong OfferId;
        public System.Guid OfferInstanceIdGuid;
        public System.Guid OfferIdGuid;

        // Prefix append to all gamertags in set. 
        protected string _Prefix;

        // Base PUID of set.
        public ulong Base;

        // Number of PUIDs in set.
        public uint Count;

        // Country that these users were created in
        public byte Country;


        public string Prefix
        {
            get 
            {
                return _Prefix;
            }
            set 
            {
                _Prefix = value;
                if(_Prefix.Length > 2)
                {
                    _Prefix.Remove(2,_Prefix.Length-2);
                }
            }
        }

        public uint BaseHigh
        {
            get 
            {
                return (uint)((Base >> 32) & 0xffffffff);
            }
        }
        public uint BaseLow
        {
            get 
            {
                return (uint)(Base & 0xffffffff);
            }
        }

        public BulkUserSetBase(BulkUserSetBase b)
        {
            OfferId = b.OfferId;
            OfferInstanceIdGuid = b.OfferInstanceIdGuid;
            OfferIdGuid = b.OfferIdGuid;
            Prefix = b.Prefix;
            Base = b.Base;
            Count = b.Count;
            Country = b.Country;
        }

        public BulkUserSetBase(string prefix)
        {
            Base = 0;
            Count = 0;
            Country = 0;
            Prefix = prefix;
        }

        public BulkUserSetBase(string prefix, ulong basepuid, uint usercount)
        {
            Base = basepuid;
            Count = usercount;
            Country = 103;  // default to US
            Prefix = prefix;
        }

        // Accessors used with indexes
        public ulong IndexToPuid(uint index)
        {
            _CheckIndex(index);
            return Base + index;
        }

        public string IndexToGamertag(uint index)
        {
            _CheckIndex(index);
            ulong puid = Base + index;
            byte[] data = _ConvertPuidToBytes(puid);
            byte[] encdata = _Base32Encode(data);

            // Convert the data using ASCII encoding	
            string gamertag = Prefix + new ASCIIEncoding().GetString(encdata);
            return gamertag;
        }

        // Accessors used with puids
        public uint PuidToIndex(ulong puid)
        {
            _CheckPuid(puid);
            uint offset = (uint)(puid - Base);

            return offset;
        }

        public string PuidToGamertag(ulong puid)
        {
            byte []data = _ConvertPuidToBytes(puid);
            byte []encdata = _Base32Encode(data);

            // Convert the data using ASCII encoding
            ASCIIEncoding enc = new ASCIIEncoding();
            string str = enc.GetString(encdata);

            return Prefix + str;
        }

        // Accessors used with gamertags
        public uint GamertagToIndex(string gamertag)
        {
            ulong puid = GamertagToPuid(gamertag);
            return PuidToIndex(puid);
        }

        public ulong GamertagToPuid(string gamertag)
        {
            char[] charData = gamertag.ToCharArray(2, gamertag.Length - 2);
            byte[] encData = new byte[charData.Length];

            for(int i = 0; i < charData.Length; ++i)
            {
                encData[i] = (byte)(charData[i] & 0xff);
            }

            byte[] decData = _Base32Decode(encData);
            ulong puid = _ConvertBytesToPuid(decData);

            return puid;
        }

        protected void _CheckIndex(uint index)
        {
            if(index >= Count)
            {
                throw new ArgumentException("Index out of range");
            }
        }

        protected void _CheckPuid(ulong puid)
        {	
            if(puid < Base)
            {
                throw new ArgumentException("PUID: " + puid.ToString("x") + " is less than base: " + Base.ToString("x"));
            }
            if(puid - Base > UInt32.MaxValue)
            {
                throw new ArgumentException("PUID: " + puid.ToString("x") + " is more than base + Uint32.MaxValue: " + Base.ToString("x"));
            }
        }

        protected static byte[] _ConvertPuidToBytes(ulong puid)
        {
            // Write the puid's webID bytes
            byte[] data = new byte[8];
            for(int i = 0; i < 8; ++i)
            {
                data[i] = (byte)((puid >> (i<<3)) & 0xff);
            }

            return data;
        }

        protected static ulong _ConvertBytesToPuid(byte[] data)
        {
            ulong accum = 0;
            for(int i = 0; i < 8; ++i)
            {
                accum |= ((ulong)data[i] << (i<<3));
            }

            return accum;
        }

        protected static void _GenerateTables()
        {
            _DecTab = new byte[256];
            _EncTab = new byte[32];
            int count = 0;
            for(byte i = (byte)'a'; i <= 'z'; i++)
            {
                _DecTab[i] = (byte)count;
                _EncTab[count++] = i;
            }
            for(byte i = (byte)'0'; i < '6'; ++i)
            {
                _DecTab[i] = (byte)count;
                _EncTab[count++] = i;
            }
        }

        protected static byte[] _Base32Encode(byte[] data)
        {
            // Encode 5 bits of the input at once
            //byte mask = 0x1f; 
            //byte offset = 0;
            int tabIndex = 0;
            int i = 0;
            int j = 0;
            int bits = 0;
            int dstlen = (data.Length * 8)/5;
            ulong cursor = 0;

            if(((data.Length*8) % 5) != 0)
            {
                dstlen++;
            }

            byte []dstdata = new byte[dstlen];

            while(i < data.Length)
            {
                // read up to 64 bits into the cursor
                while(bits < 57 && i < data.Length)
                {
                    cursor <<= 8;
                    cursor |= data[i++];
                    bits += 8;
                }

                // write 5 bit chunks from the cursor
                while(bits > 4)
                {
                    tabIndex = (int)((cursor >> (bits-5)) & 0x1f);
                    dstdata[j++] = _EncTab[tabIndex];
                    bits -= 5;
                }
            }

            // write any remainder
            if(bits > 0)
            {
                tabIndex = (int)((cursor & (ulong)~(0x1f << bits)) & 0x1f);
                dstdata[j++] = _EncTab[tabIndex];
            }

            return dstdata;
        }

        protected static byte[] _Base32Decode(byte[] data)
        {
            int bits = 0;
            int i = 0;
            int j = 0;
            ulong cursor = 0;
            int dstlen = (data.Length*5)/8;

            if(((data.Length*5) % 8) != 0)
            {
                dstlen++;
            }

            byte []dstdata = new byte[dstlen];

            while(i < data.Length)
            {
                // read up to 40 bits into the cursor
                while(bits < 36 && i < data.Length)
                {
                    cursor <<= 5;
                    cursor |= _DecTab[data[i++]];
                    bits += 5;
                }

                // write 8 bit chunks from the cursor
                while(bits > 8)
                {
                    byte c = (byte)((cursor >> (bits-8)) & 0xff);
                    dstdata[j++] = c;
                    bits -= 8;
                }
            }

            // write any remainder
            if(bits > 0)
            {
                byte c = (byte)((cursor & (ulong)~(0xff << bits)) & 0xff);
                dstdata[j++] = c;
            }

            return dstdata;
        }

    }
}





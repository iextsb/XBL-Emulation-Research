
using System;
using System.Text;

namespace ServerTestFramework.Database
{
	
    ///
    /// Class to represent a set of bulk users. These users a represented as a base
    ///	ID and are gauranteed to have a few useful properties:
    /// 
    /// 1: PUIDs in the range Base + [0,n) offset where Base is the base offset of the set
    ///		and n is the count of users in the set.
    /// 2: Web Puids in the range 0x0001ffffffffffff + BaseLow + [0,n] where BaseLow is the lo 32 bit
    /// 	value of the PUID. This is done to gaurantee unique web IDs that are distiguishable from
    ///		normal user PUIDs.
    /// 3: Gamertags where the first 2 bytes are the passed in prefix, and the last 13 bytes are a base
    ///		32 encoding of the PUID. This is done to allow username/puid calculation from the PUID/gamertag 
	///		without database reads. Use the built-in methods this class for help in doing this.
    ///	
    public class BulkUserSet: BulkUserSetBase
    {
        public BulkUserSet(BulkUserSetBase b): base(b)
        {
        }

        public BulkUserSet(string prefix): base(prefix)
        {
        }

        public BulkUserSet(string prefix, ulong basepuid, uint usercount): base(prefix, basepuid, usercount)
        {
        }

        public ulong IndexToWebId(uint index)
        {
            return IndexToPuid(index);
        }

        public ulong IndexToMachinePuid(uint index)
        {
            ulong userPuid = IndexToPuid(index);
            userPuid |= 0x7000000000000000; // alter the MSB
            return userPuid;
        }

        private byte[] IndexToKey(uint index)
        {
            ulong puid = IndexToPuid(index);
            byte[] puidbytes = BitConverter.GetBytes(puid);
            byte[] rawkey = new byte[16];
            Array.Copy(puidbytes, 0, rawkey, 0, puidbytes.Length);
            return rawkey;
        }

        public byte[] IndexToXenonKey(uint index)
        {
            byte[] rawkey = IndexToKey(index);

            // rawkey[15] = 0 for Xenon key
            rawkey[15] = 0;
            return rawkey;
        }

        public byte[] IndexToXboxKey(uint index)
        {
            byte[] rawkey = IndexToKey(index);

            // rawkey[15] = 1 for Xbox key
            rawkey[15] = 1;
            return rawkey;
        }

        public byte[] IndexToXenonKey2(uint index)
        {
            return ServerTestFramework.LiveService.Auth.AuthContext.CalculateKeyFromGamertag(IndexToGamertag(index), true);
        }

        public byte[] IndexToXboxKey2(uint index)
        {
            return ServerTestFramework.LiveService.Auth.AuthContext.CalculateKeyFromGamertag(IndexToGamertag(index), false);
        }

        public ulong PuidToMachinePuid(ulong puid)
        {
            _CheckPuid(puid);
            puid |= 0x7000000000000000; // add MSB marker
            return puid;
        }

        public ulong PuidToWebId(ulong puid)
        {
            _CheckPuid(puid);
            return puid;
        }

        // Accessors to be used with machine PUIDS
        public ulong MachinePuidToPuid(ulong machinePuid)
        {
            machinePuid &= 0x0fffffffffffffff; // remove MSB marker
            _CheckPuid(machinePuid);
            return machinePuid;
        }

        // Accessors used with web IDs
        public uint WebIdToIndex(ulong webId)
        {
            return PuidToIndex(webId);
        }

        public ulong WebIdToPuid(ulong webId)
        {
            return webId;
        }

        public byte[] WebIdToBytes(ulong webId)
        {
            byte[] bytes = _ConvertPuidToBytes(webId);
            return bytes;
        }

        public ulong GamertagToWebId(string gamertag)
        { 
            return GamertagToPuid(gamertag);
        }

        public CPUIDList GetPuidList()
        {
            CPUIDList pList = new CPUIDList((int)Count);
            for (uint iUser = 0; iUser < Count; iUser++)
            {
                pList.Add(IndexToPuid(iUser), IndexToGamertag(iUser));
            }
            return pList;
        }
    }
}





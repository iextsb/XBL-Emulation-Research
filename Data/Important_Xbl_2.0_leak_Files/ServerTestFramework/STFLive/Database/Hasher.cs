using System;
using System.Data;
using System.Diagnostics;

namespace ServerTestFramework.Database
{
    public enum SQLDataType {SDT_TINYINT, SDT_SMALLINT, SDT_INT, SDT_BIGINT, SDT_SMALLDATETIME, SDT_DATETIME, SDT_NVARCHAR, SDT_VARCHAR, SDT_BINARY, SDT_VARBINARY};

    public class Hasher
    {
        private int numPartitions = 0;

        // TODO: either remove me or fix me once webstore libraries are integrated
        private int numVirtualPartitions = 0;

        public class Result
        {
            public uint Bucket = 0;
            public int Partition = 0;

            public Result(uint bucket, int partition)
            {
                this.Bucket = bucket;
                this.Partition = partition;
            }
        }

        public Hasher(int numPartitions) 
            : this(numPartitions, 0)
        {
        }

        public Hasher(int numPartitions, int numVirtualPartitions)
        {
            this.numPartitions = numPartitions;
            this.numVirtualPartitions = numVirtualPartitions;
        }

        public Result Hash(SQLDataType type, object data)
        {
            uint bucket = GetBucket(type, data);
            int partition = (int)bucket / (420 / (numPartitions + numVirtualPartitions));
            if (numVirtualPartitions > 0)
            {
                // @@@ HACKHACK FIXME
                // TODO: Use webstore to do this instead of this aweful hack.
                // There are 5 UODB partitions 1-5.  Partition 3 has 100/420 of the buckets
                // 80    - SQLW01  returns 0
                // 80    - SQLW02  returns 1
                // 100   - SQLW03  returns 2
                // 80    - SQLW04  returns 3
                // 80    - SQLW05  returns 4
                //
                // A slightly better hack would be to allow the caller to specify the 
                // mapping of partitions. Oh well.
                
                if(bucket < 80)
                    partition = 0;
                if (bucket < 160 && bucket > 79)
                    partition = 1;
                if (bucket < 260 && bucket > 159)
                    partition = 2;
                if (bucket < 340 && bucket > 259)
                    partition = 3;
                if (bucket < 420 && bucket > 339)
                    partition = 4;
            }
			
            return new Result(bucket, partition);
        }

        /// <summary>
        /// Attempt to determine the SQL data type based on the .Net data type. I think 
        /// the only things we partition on are BIGINT and VARCHAR, so this should catch 
        /// all of those. It may not work quite right in cases beyond that, so use it at 
        /// your own risk.
        /// </summary>
        public Result Hash(object data)
        {
            SQLDataType type = DetermineDataType(data);
            return Hash(type, data);
        }

        static private uint GetBucket(SQLDataType type, object data)
        {
            switch(type)
            {
                case SQLDataType.SDT_TINYINT:
                case SQLDataType.SDT_SMALLINT:
                case SQLDataType.SDT_INT:
                case SQLDataType.SDT_BIGINT: return HashBucket(Convert.ToUInt64(data));
                case SQLDataType.SDT_SMALLDATETIME:
                case SQLDataType.SDT_DATETIME:
                case SQLDataType.SDT_BINARY: return HashBucket((byte[])data);
                case SQLDataType.SDT_NVARCHAR:
                case SQLDataType.SDT_VARCHAR: return HashBucket(Convert.ToString(data));
                default: Debug.Assert(false); return 0;
            }
        }

        static private SQLDataType DetermineDataType(object data)
        {
            Type t = data.GetType();
            if (t == typeof(Int16) ||
                t == typeof(UInt16) ||
                t == typeof(Int32) ||
                t == typeof(UInt32) ||
                t == typeof(Int64) ||
                t == typeof(UInt64))
            {
                return SQLDataType.SDT_BIGINT;
            }
            if ((t == typeof(Byte) || t == typeof(SByte)) &&
                t.IsArray)
            {
                return SQLDataType.SDT_BINARY;
            }
            // Default to string
            return SQLDataType.SDT_VARCHAR;
        }

        private const uint PRIME_A = 31415;
        private const uint PRIME_B = 27183;
        private const uint PRIME_K = 16381;

        static private uint HashBucket(string s)
        {
            uint h = 0;
            uint a = 31415;
            const uint b = 27183;
            const uint prime = 16381;

            int i = 0;
            while (i < s.Length)
            {
                h = (a*h + s[i]) % prime;

                a = a*b % (prime-1);
                i++;
            }

            return h % 420;
        }

        static private uint HashBucket(ulong v)
        {
            uint h = 0;
            uint a = PRIME_A;
            const uint b = PRIME_B;
            const uint k = PRIME_K; 
            uint vLow = (uint)(v >> 32);
            uint vHigh = (uint)v;

            for(int i = 0; i < 4; i++)
            {
                h = (a * h + (byte)vLow) % k;
                a = a * b % (k-1);
                vLow = vLow >> 8;
            }

            for(int i = 0; i < 4; i++)
            {
                h = (a * h + (byte)vHigh) % k;
                a = a * b % (k-1);
                vHigh = vHigh >> 8;
            }

            return h % 420;
        }

        static private uint HashBucket(byte[] v)
        {
            uint h = 0;
            uint a = PRIME_A;
            const uint b = PRIME_B;
            const uint k = PRIME_K;

            for(int i = 0; i < v.Length; i++)
            {
                h = (a * h + (byte)v[i]) % k;
                a = a * b % (k-1);
            }

            return h % 420;
        }
    }
}

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using System.IO;

using xonline.common.sql.webstore;

namespace ServerTestFramework.Utilities.DBPoster
{
    internal class OutOfPuidsException : Exception
    {
        public bool IsXenon = false;
        public OutOfPuidsException() : base() {}
        public OutOfPuidsException(bool isXenon) : base() 
        {
            IsXenon = isXenon;
        }
    }

    internal struct UserRow
    {
        public string name;
        public long puid;

        public byte[] enckey;
        public byte[] rawkey;
        public byte[] iv;
        public byte[] ppa2;
        public byte[] sppa1;
    }

    internal struct MachineRow
    {
        public string name;
        public byte[] key;
        public string onlinekey; // base64'd publicly encrypted version of rawkey
        public byte[] ppa2;
        public byte[] sppa1;
    }

    internal class DbpScriptEngine
    {
        private Queue puids = new Queue();
        private Queue puidsXenon = new Queue();
        private Hashtable puidhash = new Hashtable();
        private Hashtable userhash = new Hashtable();
        private Hashtable machinehash = new Hashtable();

        public string stringKEK = null;

        public DbpScriptEngine()
        {
        }

        public void AddPuidBlock(long start, int size, bool isXenon)
        {
            Queue p = isXenon ? puidsXenon : puids;
            for (long i = start; i < start + size; i++)
            {
                p.Enqueue(i);
            }
        }

        //TODO: This GenOnlineKey.exe (for which we don't have the source) hasn't been binplaced ever with STF... do we actually need to call this?
        public string GenOnlineKeyImmediate(string serial, byte[] key)
        {
            ProcessStartInfo si = new ProcessStartInfo("GenOnlineKey.exe", tohex(key) + " " + serial);
            si.RedirectStandardOutput = true;
            si.CreateNoWindow = false;
            si.UseShellExecute = false;
            Process p = Process.Start(si);
            string output = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            char[] trimchars = {'\n', '\r', ' ', '\t'};
            return output.TrimEnd(trimchars);
        }

        // Returns a marker that can later be post-processed to get the key
        public string GenOnlineKey(string serial, byte[] key)
        {
            //return "$$onlinekey(" + tohex(key) + " " + serial + ")";
            return GenOnlineKeyImmediate(serial, key);
        }

        public UserRow GetUser(string name, string keyparam)
        {
            // Check hash for full user name
            string fullname = name + "_key_" + keyparam;
            if (userhash.Contains(fullname))
            {
                return (UserRow)userhash[fullname];
            }

            // Create new user. First get puid, and check short user name to see if we allocated
            // one already.
            long puid = GetPuid(name);

            // Build and store user
            UserRow userrow = BuildUser(name, puid, keyparam);
            userhash.Add(fullname, userrow);
            return userrow;        
        }

        public long GetPuid(string name)
        {
            // Check hash for existing user & puid
            if (puidhash.Contains(name))
            {
                return (long)puidhash[name];
            }

            bool isXenon = false;
            if (name.ToUpper().StartsWith("XE."))
            {
                isXenon = true;
            }
            Queue p = isXenon ? puidsXenon : puids;

            // Allocate new puid if user not found
            try
            {
                long puid = (long)p.Dequeue();
                puidhash.Add(name, puid);
                return puid;
            }
            catch(InvalidOperationException)
            {
                throw new OutOfPuidsException(isXenon);
            }
        }

        public UserRow BuildUser(string name, long puid, string rawkey)
        {
            UserRow userrow = new UserRow();
            userrow.name = name;
            userrow.puid = puid;

            byte[] kek;
            if (stringKEK == null)
            {
                // This is the un-encrypted version of the Key Encryption Key stored as key_id 5
                // in t_service_keys.  It's encrypted in the database.  The default one (this one)
                // is for Testnet.
                kek = ServerTestFramework.LiveService.Auth.ServiceKeys.GetServiceKey(ServerTestFramework.LiveService.Auth.ServiceKeys.Key_KEK);
            }
            else
            {
                kek = unhex(stringKEK);
            }

            // Store rawkey, should be 32 characters or 34 with "0x" on front
            if (rawkey == null)
                rawkey = Hexer.tohex(ServerTestFramework.LiveService.Auth.AuthContext.CalculateKeyFromGamertag(name, true));
            else if (rawkey.Length < 32)
                rawkey = rawkey.PadLeft(32, '0');
            userrow.rawkey = unhex(rawkey);

            Ppa.GenerateKey(kek, userrow.rawkey, out userrow.iv, out userrow.enckey);
            userrow.sppa1 = Ppa.GenSppa1(name, userrow.rawkey);
            userrow.ppa2 = Ppa.GenPpa2(name, userrow.rawkey);

            return userrow;
        }

        public MachineRow GetMachine(string name)
        {
            if (machinehash.Contains(name))
            {
                return (MachineRow)machinehash[name];
            }
            else
            {
                MachineRow machinerow = new MachineRow();

                string serial = name.Substring(0, 12);
                int sequence = Int32.Parse(name.Substring(name.IndexOf("-") + 1));

                machinerow.name = serial;

                // the key is 12 0's followed by the serial number followed by c0ffee followed by the sequence number
                // example: 0x000000000000020000007800c0ffee05 is the fifth key for serial 020000007700
                machinerow.key = unhex("000000000000" + serial + "c0ffee" + sequence.ToString("d2"));

                machinerow.sppa1 = Ppa.GenSppa1(serial, machinerow.key);
                machinerow.ppa2 = Ppa.GenPpa2(serial, machinerow.key);

                machinerow.onlinekey = GenOnlineKey(serial, machinerow.key);

                machinehash.Add(name, machinerow);
                return machinerow;
            }
        }

        public void DumpUsers(string filename, bool append)
        {
            // Format is:
            // DBPOSTUSER|username|puid|rawkey|enckey|iv|ppa2|sppa1

            if (userhash.Count <= 0)
                return;

            // The using statement also closes the file
            using (StreamWriter sw = new StreamWriter(filename, append))
            {
                foreach (object o in userhash.Values)
                {
                    UserRow u = (UserRow)o;
                    sw.WriteLine("DBPOSTUSER|{0}|{1}|{2}|{3}|{4}|{5}",
                        u.name,
                        u.puid,
                        tohex(u.rawkey),
                        tohex(u.enckey),
                        tohex(u.iv),
                        tohex(u.ppa2),
                        tohex(u.sppa1));
                }
            }
        }

        public void DumpMachines(string filename, bool append)
        {
            // Format is:
            // DBPOSTMACH|name|key|onlinekey|ppa2|sppa1

            if (machinehash.Count <= 0)
                return;

            // The using statement also closes the file
            using (StreamWriter sw = new StreamWriter(filename, append))
            {
                foreach (object o in machinehash.Values)
                {
                    MachineRow m = (MachineRow)o;
                    sw.WriteLine("DBPOSTMACH|{0}|{1}|{2}|{3}|{4}",
                        m.name,
                        tohex(m.key),
                        m.onlinekey,
                        tohex(m.ppa2),
                        tohex(m.sppa1));
                }
            }
        }

        public void Run(string[] row, DBTable table)
        {
            for (int i = 0; i < row.Length; i++)
            {
                if (row[i].StartsWith("$"))
                {
                    string param = null;
                    string param2 = null;

                    int parenopen = row[i].IndexOf('(', 2);
                    int parenclose = row[i].IndexOf(')', parenopen + 1);

                    string command = row[i].Substring(1);
                    if (parenopen != -1)
                        command = row[i].Substring(1, parenopen - 1);

                    if (parenclose != -1)
                        param = row[i].Substring(parenopen + 1, parenclose - parenopen - 1);

                    if (param != null)
                    {
                        int comma = param.IndexOf(',');
                        if (comma != -1)
                        {
                            param2 = param.Substring(comma + 1);
                            param = param.Substring(0, comma);
                        }
                    }

                    row[i] = Execute(row, table, i, command, param, param2);
                }
            }
        }

        public string Execute(string[] row, DBTable table, int commandindex, string command, string param, string param2)
        {
            switch(command)
            {
                case "now":
                    return "$getutcdate()";
                case "yesterday":
                    return "$dateadd(d, -1, getutcdate())";
                case "tomorrow":
                    return "$dateadd(d, +1, getutcdate())";
                case "bucket":
                    return HashOnColumn(table, 0, row[0]).ToString();
                case "null":
                    return "$null";
                
                // User info, parameter is user name
                case "puid":
                    return GetUser(param, param2).puid.ToString();
                case "ppa2":
                    return "0x" + tohex(GetUser(param, param2).ppa2);
                case "sppa1":
                    return "0x" + tohex(GetUser(param, param2).sppa1);
                case "key":
                    return "0x" + tohex(GetUser(param, param2).enckey);
                case "iv":
                    return "0x" + tohex(GetUser(param, param2).iv);

                // Genealogy info, parameter is machine name
                case "macppa2":
                    return "0x" + tohex(GetMachine(param).ppa2);
                case "macsppa1":
                    return "0x" + tohex(GetMachine(param).sppa1);
                case "maconlinekey":
                    return GetMachine(param).onlinekey;
                
                // User info, parameter is index of column containing user name
                case "puidcol":
                    return GetUser(row[int.Parse(param)], param2).puid.ToString();
                case "ppa2col":
                    return "0x" + tohex(GetUser(row[int.Parse(param)], param2).ppa2);
                case "sppa1col":
                    return "0x" + tohex(GetUser(row[int.Parse(param)], param2).sppa1);
                case "keycol":
                    return "0x" + tohex(GetUser(row[int.Parse(param)], param2).enckey);
                case "ivcol":
                    return "0x" + tohex(GetUser(row[int.Parse(param)], param2).iv);

                // Misc
                case "voucher":
                    return "0x" + tohex(Ppa.CalculateVoucherSha(param));
                
                default:
                    throw new ImportFileException("Command \"" + command + "\"doesn't exist");
            }                    
        }

        public static uint GetBucket(DBTable table, string rowvalue)
        {
            return HashOnColumn(table, 0, rowvalue);
        }

        static uint HashOnColumn(DBTable table, int index, string s)
        {
            switch(table.getColumnType(index))
            {
                case SQLDataType.SDT_TINYINT:
                case SQLDataType.SDT_SMALLINT:
                case SQLDataType.SDT_INT:
                case SQLDataType.SDT_BIGINT: return HashBucket((long)TypeDescriptor.GetConverter(typeof(long)).ConvertFromString(s));
                case SQLDataType.SDT_SMALLDATETIME:
                case SQLDataType.SDT_DATETIME:
                case SQLDataType.SDT_BINARY: return HashBucket(BitConverter.ToUInt64(unhex(s), 0));  // first 8 bytes.. works for t_vouchers, at least
                case SQLDataType.SDT_NVARCHAR: return HashBucket(s.ToLower());
                case SQLDataType.SDT_VARCHAR: return HashBucket(s.ToLower());
                default: Debug.Assert(false); return 0;
            }
        }

        public static uint GetWSHashValue(WSClient ws, DBTable table, int index, string s)
        {
            switch(table.getColumnType(index))
            {
                case SQLDataType.SDT_TINYINT:
                case SQLDataType.SDT_SMALLINT:
                case SQLDataType.SDT_INT:
                case SQLDataType.SDT_BIGINT: return (uint)ws.CalcPartition((long)TypeDescriptor.GetConverter(typeof(long)).ConvertFromString(s));
                case SQLDataType.SDT_SMALLDATETIME:
                case SQLDataType.SDT_DATETIME:
                case SQLDataType.SDT_BINARY: return (uint)ws.CalcPartition((ulong)BitConverter.ToUInt64(unhex(s), 0));  // first 8 bytes.. works for t_vouchers, at least
                case SQLDataType.SDT_NVARCHAR: return (uint)ws.CalcPartition(s.ToLower());
                case SQLDataType.SDT_VARCHAR: return (uint)ws.CalcPartition(s.ToLower());
                default: Debug.Assert(false); return 0;
            }
        }

        private const uint PRIME_A = 31415;
        private const uint PRIME_B = 27183;
        private const uint PRIME_K = 16381;

        private static uint HashBucket(string s)
        {
            uint h = 0;
            uint a = PRIME_A;
            int i = 0;

            while (i < s.Length)
            {
                h = (a*h + s[i]) % PRIME_K;
                a = a*PRIME_B % (PRIME_K-1);
                i++;
            }

            return h % 420;
        }
        
        private static uint HashBucket(long v)
        {
            unchecked
            {
                ulong uv = (ulong)v;
                return HashBucket(uv);
            }
        }

        private static uint HashBucket(ulong v)
        {
            uint h = 0;
            uint a = PRIME_A;
            uint vLow = (uint)(v >> 32);
            uint vHigh = (uint)v;

            for(int i = 0; i < 4; i++)
            {
                h = (a * h + (byte)vLow) % PRIME_K;
                a = a * PRIME_B % (PRIME_K-1);
                vLow = vLow >> 8;
            }

            for(int i = 0; i < 4; i++)
            {
                h = (a * h + (byte)vHigh) % PRIME_K;
                a = a * PRIME_B % (PRIME_K-1);
                vHigh = vHigh >> 8;
            }

            return h % 420;
        }

        public static byte[] unhex(string s)
        {
            if (s.StartsWith("0x"))
                s = s.Substring(2);

            if (s.Length % 2 == 1)
                s = "0" + s;

            byte[] hex = new byte[s.Length / 2];
            for (int i = 0; i < s.Length / 2; i++)
            {
                hex[i] = (byte)((unhex(s[i*2]) << 4) + unhex(s[i*2+1]));
            }
            return hex;
        }

        public static byte unhex(char c)
        {
            if (c >= '0' && c <= '9')
                return (byte)(c - '0');
            else if (c >= 'a' && c <= 'z')
                return (byte)(c - 'a' + 10);
            else if (c >= 'A' && c <= 'Z')
                return (byte)(c - 'A' + 10);
            return 0;
        }

        private static char hex(byte b)
        {
            if (b < 10)
                return (char)('0' + b);
            else
                return (char)('a' + (b - 10));
        }

        private static char hexchar(byte b)
        {
            if (b < 10)
                return (char)('0' + b);
            else
                return (char)('a' + (b - 10));
        }

        private static string tohex(byte[] b)
        {
            string s = "";
            for (int i = 0; i < b.Length; i++)
                s += hexchar((byte)(b[i] >> 4)).ToString() + hexchar((byte)(b[i] & 15)).ToString();
            return s;
        }
    }
}

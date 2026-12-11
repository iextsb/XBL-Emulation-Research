using System;
using System.Text;
using System.Text.RegularExpressions;

namespace ServerTestFramework.Utilities
{
    public class Hexer
    {
        public static byte[] unhex(string s)
        {
            if (s == null || s == "")
                return null;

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

        public static ulong fromhex(string s)
        {
            //make it a byte array
            byte[] unhexed=unhex(s);
            if (unhexed==null)
                return 0;
            if (unhexed.Length>8)
                throw new System.Exception("String being unhexed is too long to fit in a ulong");

            //convert that array to a ulong
            ulong val=0;
            foreach (byte b in unhexed)
            {
                val<<=8;
                val|=b;
            }
            return val;
        }

        public static string tohex(byte[] bytes)
        {
            return tohex( bytes, false );
        }
        public static string tohex(byte[] bytes, bool reverse )
        {
            return tohex( bytes, 0, bytes.Length, reverse );
        }
        public static string tohex(byte[] bytes, int offset, int length)
        {
            return tohex( bytes, offset, length, false);
        }
        public static string tohex(byte[] bytes, int offset, int length, bool reverse)
        {
            if (bytes == null || bytes.Length == 0 || length<=0)
                return null;

            StringBuilder sb = new StringBuilder(length * 2);
            if( reverse )
            {
                for (int i = length - 1; i >= 0; --i)
                    sb.Append(tohex(bytes[offset+i]));
            }
            else
            {
                for (int i = 0; i < length; ++i)
                    sb.Append(tohex(bytes[offset+i]));
            }
            return sb.ToString();
        }

        public static string tohex(byte b)
        {
            byte b1 = (byte)(b >> 4);
            byte b2 = (byte)(b & 0xF);
            char c1 = (char)(b1 < 10 ? '0' + b1 : 'A' + b1 - 10);
            char c2 = (char)(b2 < 10 ? '0' + b2 : 'A' + b2 - 10);
            return "" + c1 + c2;
        }

        public static string tohex(uint b)
        {
            return tohex((byte)((b & 0xFF000000) >> 24)) + tohex((byte)((b & 0xFF0000) >> 16)) + tohex((byte)((b & 0xFF00) >> 8)) + tohex((byte)(b & 0xFF));
        }

        public static string tohex(ulong ul)
        {
            return tohex((uint)((ul & 0xFFFFFFFF00000000) >> 32)) + tohex((uint)(ul & 0xFFFFFFFF));
        }

        public static string IPHex(string ip)
        {
            Match match = new Regex(@"^(\d+)\.(\d+)\.(\d+)\.(\d+)$").Match(ip);

            if (match.Success)
            {
                uint addr = 0;
                addr |= Convert.ToUInt32(match.Groups[4].Value) << 24;
                addr |= Convert.ToUInt32(match.Groups[3].Value) << 16;
                addr |= Convert.ToUInt32(match.Groups[2].Value) << 8;
                addr |= Convert.ToUInt32(match.Groups[1].Value);
                return tohex(addr);
            }
            else
            {
                return null;
            }
        }

        public static string format(ulong ul)
        {
            return "0x" + ul.ToString("x");
        }

        public static string format(ulong []ula)
        {
            System.Text.StringBuilder str = new System.Text.StringBuilder(64);
            bool next = false;
            foreach(ulong ul in ula) 
            {
                if(next)
                    str.Append(", ");
                else
                    next = true;
                str.Append(format(ul));
            }

            return str.ToString();
        }
    }
}

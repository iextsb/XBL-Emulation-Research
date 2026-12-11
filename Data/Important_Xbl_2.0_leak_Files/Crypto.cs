
using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace xonline.common.service 
{
[ComVisible(false)]
public class Crypto
{
    private static RNGCryptoServiceProvider _rng = new RNGCryptoServiceProvider();    
    private static ASCIIEncoding _enc = new ASCIIEncoding();
    
    public static byte[] GetRandomBytes(uint len)
    {
        byte[] ret = new byte[len];

        _rng.GetBytes(ret);

        return ret;
    }

    public static uint GetRandomUInt32()
    {
        byte[] bytes = GetRandomBytes(4);
        return BitConverter.ToUInt32(bytes, 0);
    }

    public static ulong GetRandomUInt64()
    {
        byte[] bytes = GetRandomBytes(8);
        return BitConverter.ToUInt64(bytes, 0);
    }
    
    public static string GetRandomString(uint len)
    {
        uint n = 0;
        uint nFound = 0;
        byte[] charBytes = new byte[len];
        byte[] rndBytes = GetRandomBytes(len * 3);
        
        while (nFound < len)
        {
            if (n >= rndBytes.Length-1)
            {
                rndBytes = GetRandomBytes((len-nFound) * 3);
                n = 0;
            }

            if ((rndBytes[n] >= 48 && rndBytes[n] <= 57)     // '0'-'9'
                ||(rndBytes[n] >= 65 && rndBytes[n] <= 90)   // 'A'-'Z'
                || (rndBytes[n] >= 97 && rndBytes[n] <= 122) ) // 'a'-'z'
            {
                // in the acceptable character range, keep it
                charBytes[nFound++] = rndBytes[n];
            }

            n++;
        }

        return _enc.GetString(charBytes);
    }
    
}
}


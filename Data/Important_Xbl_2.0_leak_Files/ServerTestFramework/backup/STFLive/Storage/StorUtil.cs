using System;
using System.Collections.Generic;
using System.Text;

namespace ServerTestFramework.LiveService.Storage
{
    public static class StorUtil
    {
        public static uint ByteArrayToUInt(byte[] src)
        {
            uint dest = 0;
            for (int i = 3; i >= 0; i--)
            {
                dest <<= 8;
                dest += src[i];
            }
            return dest;
        }

        public static string DigitsFromStringStale(string src)
        {
            string numbers = "";
            foreach (char c in src)
            {
                if (char.IsDigit(c))
                {
                    numbers += c;
                }
            }
            return numbers;
        }

        public static string LettersAndDigitsFromString(string src)
        {
            string numbers = "";
            foreach (char c in src)
            {
                if (char.IsLetterOrDigit(c))
                {
                    numbers += c;
                }
            }
            return numbers;
        }
    }
}

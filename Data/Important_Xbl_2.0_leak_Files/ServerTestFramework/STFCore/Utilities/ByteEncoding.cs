using System.Collections.Generic;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// Encoding to just get the gosh dern bytes out of the string, and visa versa
    /// </summary>
    public class ByteEncoding : System.Text.Encoding
    {
        private static ByteEncoding _instance = null;

        public static ByteEncoding Instance
        {
            get
            {
                if (_instance != null)
                {
                    return _instance;
                }

                lock (typeof(ByteEncoding))
                {
                    if (_instance == null)
                    {
                        _instance = new ByteEncoding();
                    }
                }

                return _instance;
            }
        }

        public override string EncodingName { get { return "ByteEncoding"; } }

        #region GetBytes

        public override byte[] GetBytes (string s)
        {
            byte[] b = new byte[s.Length];
            GetBytes(s, 0, s.Length, b, 0);
            return b;
        }

        public override int GetBytes (string s, int charIndex, int charCount, byte[] bytes, int byteIndex)
        {
            for (int i = 0; i < charCount; ++i)
                bytes[byteIndex + i] = (byte) s[charIndex + i];
            return charCount;
        }

        public override byte[] GetBytes (char[] chars)
        {
            byte[] b = new byte[chars.Length];
            GetBytes(chars, 0, chars.Length, b, 0);
            return b;
        }

        public override int GetBytes (char[] chars, int charIndex, int charCount, byte[] bytes, int byteIndex)
        {
            for (int i = 0; i < charCount; ++i)
                bytes[byteIndex + i] = (byte) chars[charIndex + i];
            return charCount;
        }

        #endregion

        #region GetString

        public override string GetString (byte[] bytes)
        {
            return GetString(bytes, 0, bytes.Length);
        }

        public override string GetString (byte[] bytes, int start, int length)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder(length);
            for (int i = 0; i < length; ++i)
                sb.Append((char) bytes[start + i]);
            return sb.ToString();
        }

        public string GetNullTerminatedString (byte[] bytes, int start, int length)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder(length);
            for (int i = 0; i < length; ++i)
            {
                byte b=bytes[start+i];
                if (b==0)
                    break;
                sb.Append((char)b);
            }
            return sb.ToString();
        }

        #endregion

        #region GetByteCount

        public override int GetByteCount (char[] chars, int index, int count)
        {
            return count;
        }

        public override int GetByteCount (string s)
        {
            return s.Length;
        }

        #endregion

        public override int GetCharCount (byte[] bytes, int index, int count)
        {
            throw new System.Exception("The method or operation is not implemented.");
        }

        public override int GetChars (byte[] bytes, int byteIndex, int byteCount, char[] chars, int charIndex)
        {
            throw new System.Exception("The method or operation is not implemented.");
        }

        public override int GetMaxByteCount (int charCount)
        {
            throw new System.Exception("The method or operation is not implemented.");
        }

        public override int GetMaxCharCount (int byteCount)
        {
            throw new System.Exception("The method or operation is not implemented.");
        }
    };
}

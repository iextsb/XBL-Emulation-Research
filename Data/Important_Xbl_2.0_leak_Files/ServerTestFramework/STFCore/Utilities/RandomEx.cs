using System;
using System.Threading;
using System.Text;

namespace ServerTestFramework.Core.Utilities
{
    /// <summary>
    /// Summary description for Random.
    /// </summary>
    unsafe public class RandomEx
    {
        //a convienant global instance to use
        static public RandomEx GlobalRandGen = new RandomEx(); 

        // System.Random is not thread-safe, so we'll offer a per-thread instance
        [ThreadStatic]
        static protected Random _randGen;
        protected Random randGen
        {
            get
            {
                // Do not specify initial values for fields marked with ThreadStaticAttribute,
                // because such initialization occurs only once, when the class constructor executes,
                // and therefore affects only one thread. If you do not specify an initial value, you can
                // rely on the field being initialized to its default value if it is a value type, or to
                // a null reference if it is a reference type.
                if (_randGen == null)
                {
                    _randGen = new Random(Interlocked.Increment(ref seed));
                }
                return _randGen;
            }
        }

        static private int        seed=0;
        static private int        initialSeed=0;

        static RandomEx()
        {
            initialSeed = (int)DateTime.Now.Ticks;
            seed = initialSeed;
        }

        public RandomEx()
        {
            //lock (this.GetType())
            //{
            //    randGen = new Random(seed++);
            //}
        }

        public int Next()
        {
            return randGen.Next();
        }

        public int    Next(int maximum)
        {
            return randGen.Next(maximum);
        }

        public int    Next(int minimum, int maximum)
        {
            return randGen.Next(minimum, maximum);
        }

        public float Next(float maximum)
        {
            return (float)randGen.NextDouble() * maximum;
        }

        public ulong NextUlong()
        {
            ulong retValue;
            byte []bytes=new byte[8];
            randGen.NextBytes(bytes);
            fixed (byte *p=bytes)
            {
                retValue=*(ulong*)p;
            }
            return retValue;
        }

        public ulong NextPuid()
        {
            return (ulong)(randGen.NextDouble()*5000000000)+(ulong) 0x9500000000000;
        }

        public ulong NextTeamPuid()
        {
            return (ulong)(randGen.NextDouble()*5000000000) | (ulong) 0xFEFE000000000000;
        }

        public double NextDouble()
        {
            return randGen.NextDouble();
        }

        public bool    NextBool()
        {
            return randGen.Next()>(Int32.MaxValue/2);
        }

        public void NextBytes(byte[] buffer)
        {
            randGen.NextBytes(buffer);
        }

        static public int GetInstanceCount()
        {
            return seed - initialSeed;
        }

        // these characters can be used to create random names
        static string    validChars="0123456789aeiou";
        static int        validCharCount=validChars.Length;
        /// <summary>
        /// Generates a random ASCII string
        /// </summary>
        /// <param name="MaxLength">Length of string to generate</param>
        /// <returns></returns>
        public string GenerateRandomString(int MaxLength)
        {
            long i;
            StringBuilder Name;
        
            /*
                * I need two classes of users - ones whose gamertag can be changed,
                * and ones that will always have the same tag.
                * For this reason, some user names will begin with RMA, and some will begin with RMB
                */
        
            if (randGen.Next()<Int32.MaxValue/2)
                Name=new StringBuilder("RMA");
            else
                Name=new StringBuilder("RMB");
            //    Add some random characters
            for (i=Name.Length; i<MaxLength; i++)
            {
                Name.Append(validChars[randGen.Next(validCharCount)]);
            }
            return Name.ToString(0,MaxLength);
        }

        /// <summary>
        /// Like GenerateRandomString, but with specified prefix.
        /// </summary>
        /// <param name="MaxLength"></param>
        /// <returns></returns>
        public string GenerateRandomString(string prefix, int MaxLength)
        {
            long i;
            StringBuilder Name;
            Name=new StringBuilder( prefix );

            //    Add some random characters
            for (i=Name.Length; i<MaxLength; i++)
            {
                Name.Append(validChars[randGen.Next(validCharCount)]);
            }
            return Name.ToString(0,MaxLength);
        }

        /// <summary>
        /// Unlike GenerateRandomString, there is no prefix with this version.
        /// </summary>
        /// <param name="MaxLength"></param>
        /// <returns></returns>
        public string GenerateRandomNameString(int MaxLength)
        {
            long i;
            StringBuilder Name=new StringBuilder();

            //    Add some random characters
            for (i=Name.Length; i<MaxLength; i++)
            {
                Name.Append(validChars[randGen.Next(validCharCount)]);
            }
            return Name.ToString(0,MaxLength);
        }

        /// <summary>
        /// Generates a random UTF string
        /// </summary>
        /// <param name="MaxLength">Length of string to generate</param>
        /// <returns></returns>
        public string GenerateRandomUTFString(int MaxLength)
        {
            long i;
            StringBuilder Name=new StringBuilder("R");
            //    Add some time dependent chatacters
            for (i=Name.Length; i<MaxLength; i++)
            {
                Name.Append((char) randGen.Next(30000,32000));
            }
            return Name.ToString();
        }

        /// <summary>
        /// Generates a random string comprised of upper case characters and numbers.
        /// </summary>
        /// <param name="MaxLength"></param>
        /// <returns></returns>
        public string GenerateRandomUpperAlphaNumericString(int Length)
        {
            StringBuilder Name=new StringBuilder();
            char []validUANChars={'1','2','3','4','5','6','7','8','9','A','B','C','D','E','F','G','H','I','J','K','L','M','N','O','P','Q','R','S','T','U','V','W','X','Y','Z'};

            //    Add some random characters
            for (int i=Name.Length; i<Length; ++i)
            {
                Name.Append(validUANChars[randGen.Next(validUANChars.Length)]);
            }
            return Name.ToString(0,Length);
        }

        /// <summary>
        /// Generates a random string comprised of upper case characters and numbers.
        /// </summary>
        /// <param name="MaxLength"></param>
        /// <returns></returns>
        public string GenerateRandomUpperAlphaNumericString(int minLength, int maxLength)
        {
            StringBuilder Name=new StringBuilder();
            char []validUANChars={'1','2','3','4','5','6','7','8','9','A','B','C','D','E','F','G','H','I','J','K','L','M','N','O','P','Q','R','S','T','U','V','W','X','Y','Z'};

            int len=Next(minLength,maxLength);

            //Add some random characters
            for (int i=0; i<len; ++i)
            {
                Name.Append(validUANChars[randGen.Next(validUANChars.Length)]);
            }
            return Name.ToString(0,len);
        }

        /// <summary>
        /// Generates a random string comprised of lower and upper case characters and numbers.
        /// </summary>
        /// <param name="MaxLength"></param>
        /// <returns></returns>
        public string GenerateRandomAlphaNumericString(int minLength, int maxLength)
        {
            StringBuilder Name=new StringBuilder();
            char []validANChars={'1','2','3','4','5','6','7','8','9','a','b','c','d','e','f','g','h','i','j','k','l','m','n','o','p','q','r','s','t','u','v','w','x','y','z','A','B','C','D','E','F','G','H','I','J','K','L','M','N','O','P','Q','R','S','T','U','V','W','X','Y','Z'};

            int len=Next(minLength,maxLength);

            //Add some random characters
            for (int i=0; i<len; ++i)
            {
                Name.Append(validANChars[randGen.Next(validANChars.Length)]);
            }
            return Name.ToString(0,len);
        }

        /// <summary>
        /// This will generate, like, a totally, like, random string, dude.
        /// 
        /// The entire string is composed of chars in the 32..255 range
        /// </summary>
        /// <param name="MaxLength"></param>
        /// <returns></returns>
        public string GenerateTotallyRandomString(int MaxLength)
        {
            StringBuilder Name=new StringBuilder(MaxLength);
            //    Add some time dependent chatacters
            for (int i=0; i<MaxLength; i++)
            {
                Name.Append((char) randGen.Next(32,127));
            }
            return Name.ToString();
        }

        /// <summary>
        /// This will generate number strings (0,1,2,....9).
        /// The entire string is composed of chars in the 48 - 57 range
        /// </summary>
        /// <param name="MaxLength"></param>
        /// <returns></returns>
        public string GenerateNumberString(int MaxLength)
        {
            StringBuilder Name = new StringBuilder(MaxLength);
            
            for (int i = 0; i < MaxLength; i++)
            {
                Name.Append((char)randGen.Next(0x30, 0x3a));
            }
            return Name.ToString();
        }

        /// <summary>
        /// This will generate hex strings (0,1,2,....e,f) with a prepended 0x
        /// </summary>
        public string GenerateHexString(int MaxLength) //in hex chars, not bytes represented
        {
            StringBuilder Name = new StringBuilder(MaxLength + 2);
            Name.Append("0x");
            
            for (int i = 0; i < MaxLength; i++)
            {
                char num=(char)randGen.Next(0, 15);
                if (num<10) Name.Append((char)('0'+num));
                else Name.Append((char)('a'+(num-10)));
            }

            return Name.ToString();
        }

        /// <summary>
        /// Generates a random IP address in human readable dotted form.
        /// </summary>
        /// <returns></returns>
        public string GenerateIPString()
        {
            StringBuilder Name = new StringBuilder(4*3+3*1);
            
            for (int i = 0; i < 4; i++)
            {
                int num=randGen.Next(0, 255);
                Name.Append(num.ToString());
                if (i!=3) Name.Append(".");
            }
            return Name.ToString();
        }

        /// <summary>
        /// This will generate a random blob of bytes ranging from 0x0-0xff
        /// </summary>
        /// <param name="MaxLength"></param>
        /// <returns></returns>
        public byte[] GenerateRandomBlob(int MaxLength)
        {
            byte[] blob = new byte[MaxLength];
            randGen.NextBytes(blob);
            return blob;
        }


        /// <summary>
        /// Returns an Int32 that logarithmically tends towards 0
        /// </summary>
        #region Random number distribution
        // (calculated from 10,000,000 samples)
        //49.99799
        //25.00818
        //12.49884
        // 6.25495
        // 3.12409
        // 1.55705
        // 0.77807
        // 0.39020
        // 0.19451
        // 0.09827
        // 0.04867
        // 0.02443
        // 0.01233
        // 0.00618
        // 0.00315
        // 0.00151
        // 0.00084
        // 0.00034
        // 0.00019
        // 0.00011
        // 0.00005
        // 0.00001
        // 0.00003
        // 0.00001
        #endregion
        public int NextLog()
        {
            return(int)(31 - Math.Log(randGen.Next() + 1, 2));
        }

        public string GenerateRandomName()
        {
            return GenerateRandomString(15);
        }

        public ulong GenerateRandomPuid()
        {
            ulong puid = (ulong)randGen.Next();
            puid = puid << 32;
            puid |= (uint)randGen.Next();

            return puid;
        }

        public string GenerateUnicodeString( int length )
        {
            return GeneratePrefixedUnicodeString( "", length, true );
        }

        public string GenerateUnicodeString( int length, bool noSpaces )
        {
            return GeneratePrefixedUnicodeString( "", length, noSpaces );
        }

        public string GenerateUnicodeString( int minLength, int maxLength )
        {
            return GeneratePrefixedUnicodeString( "", minLength, maxLength, true );
        }

        public string GenerateUnicodeString( int minLength, int maxLength, bool noSpaces )
        {
            return GeneratePrefixedUnicodeString( "", minLength, maxLength, noSpaces );
        }

        public string GeneratePrefixedUnicodeString( string prefix, int minLength, int maxLength )
        {
            return GeneratePrefixedUnicodeString( prefix, minLength, maxLength, true );
        }

        public string GeneratePrefixedUnicodeString( string prefix, int minLength, int maxLength, bool noSpaces )
        {
            if( maxLength < minLength )
                throw new ArgumentException( "Max Length is less than Min length" );
            if( prefix.Length > minLength )
                throw new ArgumentException( "Prefix is longer that speicified min length" );
            
            int length = randGen.Next( minLength, maxLength+1 );
            return GeneratePrefixedUnicodeString( prefix, length, noSpaces );
        }

        public string GeneratePrefixedUnicodeString( string prefix, int length )
        {
            return GeneratePrefixedUnicodeString( prefix, length, true );
        }

        public string GeneratePrefixedUnicodeString( string prefix, int length, bool noSpaces )
        {
            if( prefix.Length > length )
                throw new ArgumentException( "Prefix length is greater than speicified length" );

            StringBuilder sb = new StringBuilder( prefix );
            while( sb.Length < length )
            {
                // Pick any but Control Codes (0x0000 – 0x001F) and "Specials" (0xFFF0 – 0xFFFF0
                char c = (char) randGen.Next( 0x20, 0xFFF0 ); 
                
                // Check for Deprecated Format Characters (0x206A – 0x206F) 
                if( (c >= 0x206A) && (c <= 0x206F) )
                    continue;

                // Check for Surrogates Area (0xD800 – 0xDFFF) 
                if( (c >= 0xD800) && (c <= 0xDFFF) )
                    continue;

                // Check for Private Use Area (0xE000 – 0xF8FF) 
                if( (c >= 0xE000) && (c <= 0xF8FF) )
                    continue;

                // Check for other "Special" (0xFEFF) 
                if( c == 0xFEFF )
                    continue;

                sb.Append( c );
            }
            return sb.ToString();
        }
    }
}

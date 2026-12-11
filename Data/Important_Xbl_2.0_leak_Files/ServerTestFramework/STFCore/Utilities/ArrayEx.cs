using System;
using System.Text;
using System.Collections.Generic;

namespace ServerTestFramework
{
	public class ArrayEx
	{
        public static bool Compare(Array a, Array b)
        {
            if (a == null && b == null)
            {
                return true;
            }

            if (a == null || b == null)
            {
                return false;
            }

            if (a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; ++i)
            {
                if (!a.GetValue(i).Equals(b.GetValue(i)))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Check i two arrays of the same type are equal.  Much faster than the non-generic version
        /// </summary>
        /// <typeparam name="T">The type of array to compare</typeparam>
        /// <param name="a">The first array to compare</param>
        /// <param name="b">The second array to compare</param>
        /// <returns>True if the arrays are equal, false otherwise</returns>
        public static bool Equals<T>(T[] a, T[] b)
        {
            if (a == null && b == null)
            {
                return true;
            }

            if (a == null || b == null)
            {
                return false;
            }

            if (a.Length != b.Length)
            {
                return false;
            }

            for (int i = 0; i < a.Length; ++i)
            {
                if (!a[i].Equals(b[i]))
                {
                    return false;
                }
            }

            return true;
        }

		public static string ToString( Array a )
		{
			StringBuilder sb = new StringBuilder( "{" );
			for( int i = 0; i < a.Length; ++i )
			{
				sb.Append( a.GetValue( i ) );
				if( i+1 != a.Length )
					sb.Append( "," );
			}
			sb.Append( "}" );
			return( sb.ToString() );
		}

		public static bool SubArrayCompare(Array a, long astart, long aend, Array b, long bstart, long bend)
		{
			int adir = aend > astart ? 1 : -1;
			int bdir = bend > bstart ? 1 : -1;
			long alen = (aend > astart ? aend - astart : astart - aend);
			long blen = (bend > bstart ? bend - bstart : bstart - bend);
			
			if(aend < 0 || bend < 0 || astart < 0 || bstart < 0 ||
				aend > a.LongLength || bend > b.LongLength || astart > a.LongLength || bstart > b.LongLength)
			{
				throw new ArgumentOutOfRangeException("One of the parameters passed is out of range for the array.");
			}

			if(alen != blen)
			{
				//throw new ArgumentException("The lengths to compare for the two arrays don't match. A.length(" + alen + ") != B.length(" + blen + ")");
				return false;
			}

			for(long l = 0; l < alen; l++)
			{
				if(!a.GetValue(astart + l * adir).Equals(b.GetValue(bstart + l * bdir)))
					return false;
			}
			return true;
		}

        public static bool SubArrayCompare(Array a, long astart, Array b, long bstart, long length)
		{
			return SubArrayCompare(a, astart, astart + length, b, bstart, bstart + length);
		}

        public static T[] GetSubArray<T>(T[] source, int index)
        {
            return GetSubArray(source, index, source.Length - index);
        }

        public static T[] GetSubArray<T>(T[] source, int index, int count)
        {
            T[] sub = new T[count];
            for (int i = 0; i < count; i++)
            {
                sub.SetValue(source.GetValue(index + i), i);
            }
            return sub;
        }

        public static T[] DeepClone<T>(T[] source)
        {
            T[] clone = new T[source.Length];
            source.CopyTo(clone, 0);
            return clone;
        }

        /// <summary>
        /// Reverses the bytes in the array
        /// </summary>
        /// <param name="source"></param>
        /// <returns></returns>
        public static T[] Reverse<T>(T[] source)
        {
            T[] clone = DeepClone(source);
            Array.Reverse(clone);
            return clone;
        }

        /// <summary>
        /// Implementation of the System.Comparison delegate for byte values
        /// </summary>
        /// <param name="left">First byte to compare</param>
        /// <param name="right">Second byte to compare</param>
        /// <returns>
        /// Less than 0: x is less than y.
        /// 0: x equals y.
        /// Greater than 0: x is greater than y.
        /// </returns>
        public static int ByteComparison(byte x, byte y)
        {
            if (x == y)
            {
                return 0;
            }
            else if (x > y)
            {
                return 1;
            }
            else
            {
                return -1;
            }
        }

        /// <summary>
        /// searches an array for another array and returns the index of the start of the found block, or -1 if not found
        /// </summary>
        public static int SearchByteArray(byte []haystack, byte []needle, int startIndex)
        {
            for (int i=startIndex; i<haystack.Length-needle.Length+1; ++i)
            {
                if (haystack[i]==needle[0]) //first byte match, so try more
                {
                    bool match=true;
                    for (int n=1; n<needle.Length; ++n)
                    {
                        if (needle[n]!=haystack[i+n])
                        {
                            match=false;
                            break;
                        }
                    }

                    if (match==true) return i;
                }
            }
            return -1;
        }
	}

    /// <summary>
    /// Compares arrays of type T using a caller-provided System.Comparison<> delegate to 
    /// compare the elements of the arrays.  Does a naive 1-to-1 comparison against the
    /// elements (i.e. two arrays with the same elements but out of order will not compare
    /// as equivalent).
    /// Ascending order only for now.
    /// </summary>
    /// <typeparam name="T">Type of both array's elements</typeparam>
    public class ArrayComparer<T> : System.Collections.Generic.IComparer<Array>
    {
        private Comparison<T> _elementComparer;
        /// <summary>
        /// System.Comparison<> delegate used to compare two elements of type T
        /// </summary>
        public Comparison<T> ElementComparer
        {
            get
            {
                return _elementComparer;
            }
            set
            {
                if (value == null)
                {
                    throw new ArgumentException("ElementComparer cannot be null");
                }
                _elementComparer = value;
            }
        }

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="elementComparer">A System.Comparison delegate capable of comparing
        /// two values/objects of type T</param>
        public ArrayComparer(Comparison<T> elementComparer)
        {
            ElementComparer = elementComparer;
        }

        /// <summary>
        /// Compares two arrays
        /// </summary>
        /// <param name="left">First array to compare</param>
        /// <param name="right">Second array to compare</param>
        /// <returns>
        /// Less than 0: x is less than y.
        /// 0: x equals y.
        /// Greater than 0: x is greater than y.
        /// </returns>
        public int Compare(Array x, Array y)
        {
            // Compare array existences
            if (x == null && y == null)
            {
                return 0;
            }
            if (x != null && y == null)
            {
                return 1;
            }
            if (x == null && y != null)
            {
                return -1;
            }

            // Compare array lengths
            if (x.Length > y.Length)
            {
                return 1;
            }
            else if (x.Length < y.Length)
            {
                return -1;
            }

            // Compare elements
            for (int i = 0; i < x.Length; i++)
            {
                int comp = ElementComparer((T)x.GetValue(i), (T)y.GetValue(i));
                if (comp != 0)
                {
                    return comp;
                }
            }

            // The arrays are equivalent
            return 0;
        }
    }
}

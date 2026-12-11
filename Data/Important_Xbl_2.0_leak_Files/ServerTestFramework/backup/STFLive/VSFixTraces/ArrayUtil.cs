using System;

namespace STF.common.utilities2
{
    public static class ArrayUtil
    {
        public static bool CompareArrays<T>(T[] left, T[] right) where T: IEquatable<T>
        {
            if (left.Length != right.Length)
            {
                return false;
            }

            for (int idx = 0; idx < left.Length; ++idx)
            {
                if (!left[idx].Equals(right[idx]))
                {
                    return false;
                }
            }

            return true;
        }

        public static void SplitArray<T>(T[] orig, int splitIdx, out T[] left, out T[] right)
        {
            if (orig.Length < splitIdx)
            {
                throw new ArgumentException(String.Format(
                        "Splitting an array that's smaller than the split index. Array length is {0}. Split index is {1}.",
                        orig.Length, splitIdx));
            }

            left = new T[splitIdx];
            right = new T[orig.Length - splitIdx];

            Array.ConstrainedCopy(orig, 0, left, 0, left.Length);
            Array.ConstrainedCopy(orig, splitIdx, right, 0, right.Length);
        }

        public static T[] CombineArrays<T>(params T[][] arrays)
        {
            // Iterate once to get the size.
            int size = 0;
            Array.ForEach(arrays, delegate(T[] ts) { size += ts.Length; } );

            // Iterate again to copy.
            T[] combined = new T[size];
            int copied = 0;
            Array.ForEach(arrays, delegate(T[] ts) { ts.CopyTo(combined, copied); copied += ts.Length; } );
            return combined;
        }
    }
}

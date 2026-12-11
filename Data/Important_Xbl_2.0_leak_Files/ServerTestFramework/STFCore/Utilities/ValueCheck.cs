using System;
using System.Text;

namespace ServerTestFramework.Core.Utilities
{
    /// <summary>
    /// Contains a large number of helper function for validating a variety of condtions
    /// such as whether two objects are equivalent, greater than, or less than, or if a 
    /// result is one of any possible valid results.  
    /// 
    /// All the methods throw ExpectedValueCheckExceptions when the checks fail.
    /// </summary>
    public class ValueCheck
    {
        /// <summary>
        /// Tests whether the given condition is true
        /// </summary>
        /// <param name="cond">The condition to test</param>
        /// <param name="msg">A descriptive message of the check being performed</param>
        public static void IsTrue(Boolean cond, String msg)
        {
            if (!cond) throw new ExpectedValueCheckException("Condition check failed.  Expected True. " + msg);
        }

        /// <summary>
        /// Tests whether the given condition is true
        /// </summary>
        /// <param name="cond">The condition to test</param>
        /// <param name="msg">A descriptive format string of the check being performed</param>
        /// <param name="args">Parameters to be passed to the format</param>
        public static void IsTrue (Boolean cond, String msg, params object[] args)
        {
            if (!cond) throw new ExpectedValueCheckException("Condition check failed.  Expected True. " + string.Format(msg, args));
        }

        /// <summary>
        /// Tests whether the given condition is false
        /// </summary>
        /// <param name="cond">The condition to test</param>
        /// <param name="msg">A descriptive message of the check being performed</param>
        public static void IsFalse(Boolean cond, String msg)
        {
            if (cond) throw new ExpectedValueCheckException("Condition check failed. Expected False. " + msg);
        }

        /// <summary>
        /// Tests whether the given condition is false
        /// </summary>
        /// <param name="cond">The condition to test</param>
        /// <param name="msg">A descriptive format string of the check being performed</param>
        /// <param name="args">Parameters to be passed to the format</param>
        public static void IsFalse (Boolean cond, String msg, params object[] args)
        {
            if (cond) throw new ExpectedValueCheckException("Condition check failed. Expected False. " + string.Format(msg, args));
        }

        /// <summary>
        /// Tests whether two objects of the same type are equivalent.
        /// </summary>
        /// <param name="msg">A descriptive message of the check being performed</param>
        /// <param name="exp">The expected value</param>
        /// <param name="got">The actual value</param>
        public static void Test<T1, T2>(String msg, T1 exp, T2 got)
        {
            // If they're both null, then they are equal
            if (exp == null && got == null)
            {
                return;
            }

            // If one is null or they are not not equal, then throw
            if (exp == null || got == null)
            {
                throw new ExpectedValueCheckException(msg, exp, got);
            }

            Object objA = exp;
            Object objB = null;

            if (typeof(T1) == typeof(T2))
            {
                objB = got;
            }
            else
            {
                try
                {
                    objB = System.Convert.ChangeType(got, typeof(T1));
                }
                catch
                {
                    // We couldn't convert got to type T1
                    // Try converting exp to type T2
                    objA = got;
                    objB = System.Convert.ChangeType(exp, typeof(T2));
                }
            }

            // If one is null or they are not not equal, then throw
            if (!objA.Equals(objB))
            {
                throw new ExpectedValueCheckException(msg, exp, got);
            }
        }

        /// <summary>
        /// Tests whether every byte in the two arrays is equivalent.
        /// </summary>
        /// <param name="msg">A dsecriptive message fo the check being performed</param>
        /// <param name="expected">The array of expected values</param>
        /// <param name="got">The array of actual values</param>
        public static void Test(String msg, Byte[] expected, Byte[] got)
        {
            TestAll(msg, expected, got);
        }

        /// <summary>
        /// Verifies that the actual time is approximately equal to the expected 
        /// time within a given tolerance.
        /// </summary>
        /// <param name="msg">A descriptive message of the check being performed</param>
        /// <param name="expected">The expected time</param>
        /// <param name="got">The actual time</param>
        /// <param name="tolerance">The tolerance for a match</param>
        public static void Test(String msg, DateTime? expected, DateTime? got, TimeSpan tolerance)
        {
            if (expected == null && got == null)
            {
                return;
            }
            else if ((expected == null && got != null) || (expected != null && got == null))
            {
                throw new ExpectedValueCheckException(msg, expected, got);
            }
            else if (expected.HasValue && got.HasValue && ((expected.Value - got.Value).Duration() > tolerance.Duration()))
            {
                String formattedMsg = String.Format("{0}. Expected: {1}(+-{2}), Got: {3}",
                    msg, expected, tolerance, got);
                throw new ExpectedValueCheckException(formattedMsg);
            }
        }

        /// <summary>
        /// Verifies that the actual timespan is approximately equal to the expected 
        /// time within a given tolerance.
        /// </summary>
        /// <param name="msg">A descriptive message of the check being performed</param>
        /// <param name="expected">The expected time</param>
        /// <param name="got">The actual time</param>
        /// <param name="tolerance">The tolerance for a match</param>
        public static void Test(String msg, TimeSpan? expected, TimeSpan? got, TimeSpan tolerance)
        {
            if (expected == null && got == null)
            {
                return;
            }
            else if ((expected == null && got != null) || (expected != null && got == null))
            {
                throw new ExpectedValueCheckException(msg, expected, got);
            }
            else if (expected.HasValue && got.HasValue && ((expected.Value - got.Value).Duration() > tolerance.Duration()))
            {
                String formattedMsg = String.Format("{0}. Expected: {1}(+-{2}), Got: {3}",
                    msg, expected, tolerance, got);
                throw new ExpectedValueCheckException(formattedMsg);
            }
        }

        /// <summary>
        /// Verifies that two objects of the same type are different.
        /// </summary>
        /// <param name="msg">A descriptive message of the check being performed</param>
        /// <param name="exp">The value that should not be</param>
        /// <param name="got">The actual value</param>
        public static void TestDifferent<T1, T2>(String msg, T1 exp, T2 got)
        {
            // If they're both null, then they are equal
            if (exp == null && got == null)
            {
                throw new ExpectedNotValueCheckException(msg, exp, got);
            }

            // If one is null or they are not not equal, then they are different
            if (exp == null || got == null)
            {
                return;
            }

            Object objA = exp;
            Object objB = null;

            if (typeof(T1) == typeof(T2))
            {
                objB = got;
            }
            else
            {
                try
                {
                    objB = System.Convert.ChangeType(got, typeof(T1));
                }
                catch
                {
                    // We couldn't convert got to type T1
                    // Try converting exp to type T2
                    objA = got;
                    objB = System.Convert.ChangeType(exp, typeof(T2));
                }
            }

            // If are equal, then throw
            if (objA.Equals(objB))
            {
                throw new ExpectedNotValueCheckException(msg, exp, got);
            }
        }

        /// <summary> Verifies that the actual time is approximately not equal to the expected time within a given tolerance. </summary>
        /// <param name="msg">A descriptive message of the check being performed</param>
        /// <param name="expected">The expected time</param>
        /// <param name="got">The actual time</param>
        /// <param name="tolerance">The tolerance for a match</param>
        public static void TestDifferent(String msg, DateTime? expected, DateTime? got, TimeSpan tolerance)
        {
            if (expected==null && got==null)
            {
                throw new ExpectedNotValueCheckException(string.Format("{0}. Expected not null, got null.", msg));
            }
            else if ((expected==null && got!=null) || (expected!=null && got==null))
            {
                return;
            }
            else if (expected.HasValue && got.HasValue && ((expected.Value-got.Value).Duration()<=tolerance.Duration()))
            {
                throw new ExpectedNotValueCheckException(string.Format("{0}. Expected not: {1}(+-{2}), Got: {3}", msg, expected, tolerance, got));
            }
        }

        /// <summary>
        /// Checks that the arrays each array is the same length and that each 
        /// item in the arrays is the same.
        /// </summary>
        /// <param name="name">The name of the item that's being tested</param>
        /// <param name="expected">The array of expected values</param>
        /// <param name="got">The array of actual values</param>
        public static void TestAll(string name, Array expected, Array got)
        {
            if (expected.Length != got.Length)
            {
                throw new ExpectedValueCheckException(name, "Length " + expected.Length, "Length " + got.Length);
            }

            //collect all the indexes that are wrong, then throw it all at the end
            string exceptionText="";
            for (int i = 0; i < expected.Length; i++)
            {
                if (!expected.GetValue(i).Equals(got.GetValue(i)))
                {
                    exceptionText+=(String.Format("{0}. Index: {1} Expected: {2}, Got: {3}", name, i, expected.GetValue(i), got.GetValue(i)))+"\n";
                }
            }

            if (exceptionText!="")
            {
                throw new ExpectedValueCheckException(exceptionText);
            }
        }

        /// <summary> Checks that each array does not contain exactly the same set of elements (that they are different lengths or that at least one element is different). </summary>
        /// <param name="name">The name of the item that's being tested</param>
        /// <param name="expected">The array of expected values</param>
        /// <param name="got">The array of actual values</param>
        public static void TestNotAll(string name, Array expected, Array got)
        {
            if (expected.Length!=got.Length)
            {
                return;
            }

            //collect all the indexes that are wrong, then throw it all at the end
            for (int i=0; i<expected.Length; ++i)
            {
                if (!expected.GetValue(i).Equals(got.GetValue(i)))
                {
                    return;
                }
            }

            throw new ExpectedNotValueCheckException(name+": All array elements are unexpectedly identical.");
        }

        /// <summary>
        /// Checks that the arrays each array is the same length and that each 
        /// item in the arrays is the same.
        /// </summary>
        /// <param name="name">The name of the item that's being tested</param>
        /// <param name="expected">The array of expected values</param>
        /// <param name="got">The array of actual values</param>
        public static void TestSubset (string name, Array expected, uint expStart, Array got, uint gotStart, uint count)
        {
            if (count == 0)
            {
                throw new ExpectedValueCheckException("Count is 0.  This seems strange.");
            }

            if (((uint)expected.Length) <= expStart || ((uint)expected.Length) < (expStart + count))
            {
                throw new ExpectedValueCheckException("Expected subset is outside of the expected array.");
            }

            if (((uint)got.Length) <= gotStart || ((uint)got.Length) < (gotStart + count))
            {
                throw new ExpectedValueCheckException("Got subset is outside of the got array.");
            }

            //collect all the indexes that are wrong, then throw it all at the end
            string exceptionText = "";
            for (uint i = 0; i < count; i++)
            {
                if (!expected.GetValue(expStart + i).Equals(got.GetValue(gotStart + i)))
                {
                    exceptionText += String.Format("{0}. Index: {1}|{2} Expected: {3}, Got: {4}\n", name, expStart + i, gotStart + i, 
                        expected.GetValue(i), got.GetValue(i));
                }
            }

            if (exceptionText != "")
            {
                throw new ExpectedValueCheckException(exceptionText);
            }
        }

        /// <summary>
        /// Tests whether or not the actual value matches any of the expected values
        /// </summary>
        /// <typeparam name="T">The type of value to check</typeparam>
        /// <param name="msg">A descriptive message of the check being performed</param>
        /// <param name="exp">The array of possible expected values</param>
        /// <param name="got">The actual result value</param>
        public static void TestAny<T>(String msg, T[] exp, T got)
        {
            foreach (T t in exp)
            {
                if (t.Equals(got))
                {
                    return;
                }
            }

            StringBuilder sb = new StringBuilder(msg);
            sb.Append(". Expected Any: ");
            foreach (T t in exp)
            {
                sb.Append(t);
                sb.Append(", ");
            }

            sb.Remove(sb.Length - 2, 2);
            sb.Append("; Got: ");
            sb.Append(got);

            throw new ExpectedValueCheckException(sb.ToString());
        }

        public delegate bool TestAllUnorderedComparison<T>(T l, T r);
        public delegate string TestAllUnorderedStringer<T>(T o);

        /// <summary> Validates that two unordered sets contain the same set of elements using a specific comparison function and a specific function to convert the object to a string. </summary>
        public static void TestAllUnordered<T>(string msg, System.Collections.Generic.IEnumerable<T> expect, System.Collections.Generic.IEnumerable<T> got, TestAllUnorderedComparison<T> comparer, TestAllUnorderedStringer<T> stringer)
        {
            if (got==null && expect==null)
            {
                return;
            }

            if (got==null || expect==null)
            {
                throw new UnexpectedTestResultException("Expected "+(expect!=null?"Non-null":"null")+", Got "+((got!=null?"Non-null":"null")));
            }

            System.Collections.Generic.LinkedList<T> extraGot=new System.Collections.Generic.LinkedList<T>();
            foreach (T g in got)
            {
                extraGot.AddLast(g);
            }

            string missingList="";
            foreach (T exp in expect)
            {
                bool found=false;
                foreach (T extra in extraGot)
                {
                    if (comparer(extra, exp))
                    {
                        extraGot.Remove(extra);
                        found=true;
                        break;
                    }
                }

                if (!found)
                {
                    missingList+="Expected to find in list: "+stringer(exp)+"\n";
                }
            }

            string extrasList="";
            if (extraGot.Count>0)
            {
                foreach (T e in extraGot)
                {
                    extrasList+="Extra found in list: "+stringer(e)+"\n";
                }
            }

            if (missingList.Length>0 || extrasList.Length>0)
            {
                throw new UnexpectedTestResultException(msg+"\n"+missingList+extrasList);
            }
        }

        public static string TestAllUnorderedDefaultStringer<T>(T obj)
        {
            if (obj==null)
            {
                return "<null>";
            }

            return obj.ToString();
        }

        /// <summary> Validates that two unordered sets contain the same set of elements using a specific comparison function. </summary>
        public static void TestAllUnordered<T>(string msg, System.Collections.Generic.IEnumerable<T> expect, System.Collections.Generic.IEnumerable<T> got, TestAllUnorderedComparison<T> comparer)
        {
            TestAllUnordered(msg, expect, got, comparer, TestAllUnorderedDefaultStringer);
        }

        public static bool TestAllUnorderedDefaultEquals<T>(T left, T right)
        {
            return left.Equals(right);
        }

        /// <summary> Validates that two unordered sets contain the same set of elements. </summary>
        public static void TestAllUnordered<T>(string msg, System.Collections.Generic.IEnumerable<T> expect, System.Collections.Generic.IEnumerable<T> got)
        {
            TestAllUnordered(msg, expect, got, TestAllUnorderedDefaultEquals);
        }

        /// <summary>
        /// Tests if the value is equal to it's default value.  For most numeric types, this
        /// is 0.  For reference types this is null.  For other value types it is default(Type)
        /// </summary>
        /// <typeparam name="T">The type of the value to check.  default(T) is used to compare</typeparam>
        /// <param name="msg">A descriptive message of the check being performed</param>
        /// <param name="value">The value to check</param>
        public static void TestZero<T>(String msg, T value)
        {
            if (!value.Equals(default(T))) throw new ExpectedValueCheckException(String.Format("{0}, {1} should be zero", msg, value));
        }

        /// <summary>
        /// Tests if the value is not equal to it's default value.  For most numeric types, this
        /// is 0.  For reference types this is null.  For other value types it is default(Type)
        /// </summary>
        /// <typeparam name="T">The type of the value to check.  default(T) is used to compare</typeparam>
        /// <param name="msg">A descriptive message of the check being performed</param>
        /// <param name="value">The value to check</param>
        public static void TestNonZero<T>(String msg, T value)
        {
            if (value.Equals(default(T))) throw new ExpectedValueCheckException(String.Format("{0}, {1} should not be zero", msg, value));
        }
        /// <summary>
        /// Tests if a given dictionary contains a key within it. Useful for cases where an 
        /// item missing from a dictionary means we need to halt the test case.
        /// </summary>
        /// <typeparam name="T1">First type of the dictionary.</typeparam>
        /// <typeparam name="T2">Second type of the dictionary</typeparam>
        /// <param name="msg">A descriptive message of the check being performed</param>
        /// <param name="dict">The dictionary object.</param>
        /// <param name="key">Key to validate.</param>
        public static void ContainsKey<T1, T2>(String msg, System.Collections.Generic.Dictionary<T1, T2> dict, T1 key)
        {
            if (!dict.ContainsKey(key))
                throw new ExpectedValueCheckException(String.Format("{0}, key \"{1}\" was not present.", msg, key.ToString()));
        }

        /// <summary>
        /// Tests whether the actual value is greater than the expected value
        /// </summary>
        /// <param name="msg">A descriptive message of the check being performed</param>
        /// <param name="expected">The expected value to check against</param>
        /// <param name="got">The actual value</param>
        public static void TestGreaterThan(String msg, IComparable exp, Object got)
        {
            if (exp == null && got == null)
            {
                return;
            }

            if (exp == null || got == null || exp.CompareTo(got) >= 0)
            {
                throw new ExpectedValueCheckException("Expected Greater Than" + msg, exp, got);
            }
        }

        /// <summary>
        /// Tests whether the actual value is less than the expected value
        /// </summary>
        /// <param name="msg">A descriptive message of the check being performed</param>
        /// <param name="expected">The expected value to check against</param>
        /// <param name="got">The actual value</param>
        public static void TestLessThan(String msg, IComparable exp, Object got)
        {
            if (exp == null && got == null)
            {
                return;
            }

            if (exp == null || got == null || exp.CompareTo(got) <= 0)
            {
                throw new ExpectedValueCheckException("Expected Less Than" + msg, exp, got);
            }
        }

        /// <summary>
        /// Tests whether the provided object is non-null
        /// </summary>
        /// <param name="name">The name of the object to test</param>
        /// <param name="o">The object to test</param>
        public static void TestNotNull(String name, Object o)
        {
            if (o == null) throw new ExpectedValueCheckException(name + " cannot be null");
        }

        /// <summary>
        /// Tests whether the provided object is null
        /// </summary>
        /// <param name="name">The name of the object to test</param>
        /// <param name="o">The object to test</param>
        public static void TestNull(String name, Object o)
        {
            if (o != null) throw new ExpectedValueCheckException(name + " must be null");
        }

        /// <summary>
        /// Validates that all of the expected bits are set in the actual value
        /// </summary>
        /// <param name="msg">A descriptive message of the check being performed</param>
        /// <param name="expected">The set of expected bits</param>
        /// <param name="got">The actual result bits</param>
        /// <remarks>
        /// It would be nice if this could be expanded to other numeric types, 
        /// but there's no easy way to provide a comprehensive suite of methods
        /// for all the different numeric types.
        /// </remarks>
        public static void TestBits(string msg, uint expected, uint got)
        {
            if (expected != (expected & got))
            {
                throw new ExpectedValueCheckException(msg, "0x" + expected.ToString("X"), "0x" + got.ToString("X"));
            }
        }
    }
}
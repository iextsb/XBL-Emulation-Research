using System;
using System.Runtime.InteropServices;

namespace STF.common.diagnostics
{
    [ComVisible(false)]
    public class Assert
    {
        public static void IsTrue(bool f)
        {
            IsTrue(f, "Assertion failed!");
        }
        
        public static void IsTrue(bool f, string msg)
        {
            if (!f) 
                throw new AssertionFailedException(msg);
        }
        
        
        public static void AreEqual(int expected, int got)
        {
            AreEqual(expected, got, null);
        }
        public static void AreEqual(int expected, int got, string msg)
        {
            if (expected != got)
                throw new AssertionFailedException("Assertion failed!  " + expected.ToString() + " does not equal " + got.ToString() + 
                    (msg == null ? "" : msg));
        }
        public static void AreEqual(uint expected, uint got)
        {
            AreEqual(expected, got, null);
        }
        public static void AreEqual(uint expected, uint got, string msg)
        {
            if (expected != got)
                throw new AssertionFailedException("Assertion failed!  " + expected.ToString() + " (" + expected.ToString("x8") + ") " + 
                    "does not equal " + got.ToString() + " (" + got.ToString("x8") + ")" + 
                    (msg == null ? "" : msg));
        }
        public static void AreEqual(long expected, long got)
        {
            AreEqual(expected, got, null);
        }
        public static void AreEqual(long expected, long got, string msg)
        {
            if (expected != got)
                throw new AssertionFailedException("Assertion failed!  " + expected.ToString() + " does not equal " + got.ToString() + 
                    (msg == null ? "" : msg));

        }
        public static void AreEqual(ulong expected, ulong got)
        {
            AreEqual(expected, got, null);
        }
        public static void AreEqual(ulong expected, ulong got, string msg)
        {
            if (expected != got)
                throw new AssertionFailedException("Assertion failed!  " + expected.ToString() + " does not equal " + got.ToString() +
                    (msg == null ? "" : msg));
        }
        public static void AreEqual(IComparable expected, object got)
        {
            AreEqual(expected, got, null);
        }
        public static void AreEqual(IComparable expected, object got, string msg)
        {
            if (expected == null && got == null)
            {
                return;
            }
            if (expected == null && got != null) {
                throw new AssertionFailedException("Assertion failed!  Expected null, Got " + got.ToString() +
                    (msg == null ? "" : msg));
            }
            if (expected != null && got == null) {
                throw new AssertionFailedException("Assertion failed!  Expected " + expected.ToString() + ", Got null" +
                    (msg == null ? "" : msg));
            }
            if (got.GetType() != expected.GetType()) {
               throw new AssertionFailedException("Assertion failed!  " + expected.ToString() + " is not the same type as " + got.ToString() +
                    (msg == null ? "" : msg));
            }
            if (0 != expected.CompareTo(got)) {
                throw new AssertionFailedException("Assertion failed!  " + expected.ToString() + " does not equal " + got.ToString() +
                    (msg == null ? "" : msg));
            }
        }

        public static void AreEqual(object expected, object got)
        {
            AreEqual(expected, got, null);
        }
        public static void AreEqual(object expected, object got, string msg)
        {
            if (expected == null && got == null)
            {
                return;
            }
            if (expected == null && got != null) {
                throw new AssertionFailedException("Assertion failed!  Expected null, Got " + got.ToString() + 
                    (msg == null ? "" : msg));
            }
            if (expected != null && got == null) {
                throw new AssertionFailedException("Assertion failed!  Expected " + expected.ToString() + ", Got null" + 
                    (msg == null ? "" : msg));
            }
            if (got.GetType() != expected.GetType()) {
               throw new AssertionFailedException("Assertion failed!  " + expected.ToString() + " is not the same type as " + got.ToString() +
                    (msg == null ? "" : msg));
            }
            if (expected.ToString() != got.ToString()) {
                throw new AssertionFailedException("Assertion failed!  " + expected.ToString() + " does not equal " + got.ToString() +
                    (msg == null ? "" : msg));
            }
        }

        public static void AreEqual(Array expected, Array got)
        {
            AreEqual(expected, got, null);
        }
        public static void AreEqual(Array expected, Array got, string msg)
        {
            if (expected == null && got == null)
            {
                return;
            }
            if (expected == null && got != null) {
                throw new AssertionFailedException("Assertion failed!  Expected null, Got " + got.ToString() + 
                    (msg == null ? "" : msg));
            }
            if (expected != null && got == null) {
                throw new AssertionFailedException("Assertion failed!  Expected " + expected.ToString() + ", Got null" + 
                    (msg == null ? "" : msg));
            }
            
            if (expected.Length != got.Length) {
                throw new AssertionFailedException("Assertion failed!  Number of elements in first array don't equal the number of elements in the second!" + 
                    (msg == null ? "" : msg));
            }   
            if (expected.Length == 0) {
                return;
            }     
            if (got.GetValue(new int[] {0}).GetType() != expected.GetValue(new int[] {0}).GetType()) {
               throw new AssertionFailedException("Assertion failed!  " + expected.ToString() + " is not the same type as " + got.ToString() + 
                    (msg == null ? "" : msg));
            }
            for(int i = 0; i < expected.Length; i++)
            {
                if (expected.GetValue(new int[] {i}) is IComparable &&
                    got.GetValue(new int[] {i}) is IComparable)
                {
                    if (0 != ((IComparable)expected.GetValue(new int[] {i})).CompareTo(got.GetValue(new int[] {i}))) 
                    {
                        throw new AssertionFailedException("Assertion failed!  In element " + i + " of the array, " + expected.GetValue(new int[] {i}).ToString() + " does not equal " + got.GetValue(new int[] {i}).ToString() +
                            (msg == null ? "" : msg));
                    }    
                }
                else
                {
                    if (expected.GetValue(new int[] {i}) != got.GetValue(new int[] {i})) 
                    {
                        throw new AssertionFailedException("Assertion failed!  In element " + i + " of the array, " + expected.GetValue(new int[] {i}).ToString() + " does not equal " + got.GetValue(new int[] {i}).ToString() +
                            (msg == null ? "" : msg));
                    }    
                }                
                
                    
            }        
        }
    }
    
    [ComVisible(false)]
    public class AssertionFailedException : ApplicationException
    {
        public AssertionFailedException()                           : base()        {}
        public AssertionFailedException(string msg )                : base(msg)     {}
        public AssertionFailedException(string msg, Exception e)    : base(msg, e)  {}
        
    }
        
}

                
            

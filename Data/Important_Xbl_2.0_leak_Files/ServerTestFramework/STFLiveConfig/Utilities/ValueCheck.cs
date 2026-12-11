//live-specific version

using System;
using System.Text;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// Class containing overloaded Test methods that compare a value with another taht was expected 
    /// and throw descriptive ExpectedValueCheckExceptions when they don't match.
    /// </summary>
    public class ValueCheck: ServerTestFramework.Core.Utilities.ValueCheck
    {
        public static void TestHR(string name, uint expected, uint got)
        {
            if( expected != got ) 
            {
                throw new ExpectedValueCheckException(name, Global.XErrToString(expected), Global.XErrToString(got));
            }
        }

        public static void TestHR(string name, uint []expected, uint got)
        {
            TestAny(name, expected, got);
        }
    }
}

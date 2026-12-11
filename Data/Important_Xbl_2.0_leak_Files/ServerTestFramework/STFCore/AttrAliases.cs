using System;

namespace ServerTestFramework
{
    /// <summary>
    /// allow an alias for Attribute "[TestCase]" to be "[Test]", like NUnit
    /// Deprecated.
    /// </summary> 
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited=true)]
    public class TestAttribute : TestCaseAttribute
    {
        public TestAttribute()
        {
            CoreGlobal.RO.Warn("[Test]Attribute is deprecated");
        }
    }

    /// <summary>
    /// allow an alias for Attribute "[TestGroup]" to be "[TestFixture]", like NUnit
    /// Deprecated.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited=true)]
    public class TestFixtureAttribute : TestGroupAttribute
    {
        public TestFixtureAttribute()
        {
            CoreGlobal.RO.Warn("[TestFixture]Attribute is deprecated");
        }
    }
}

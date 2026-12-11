using System;

namespace ServerTestFramework
{
    /// <summary>
    /// This attribute can be applied to TestGroup or TestCase
    /// it stands for "Developer Verfication Test"
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple=false, Inherited=true)]
    public class DVTAttribute: TestTagAttribute
    {
        public DVTAttribute(): base("DVT")
        {
        }
    }

    /// <summary>
    /// This attribute can be applied to TestGroup or TestCase
    /// it stands for "Build Verfication Test"
    /// </summary>
    [AttributeUsage(AttributeTargets.Class|AttributeTargets.Method, AllowMultiple=false, Inherited=true)]
    public class BVTAttribute: TestTagAttribute
    {
        public BVTAttribute(): base("BVT")
        {
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
    public class OwnerAttribute: TestTagAttribute
    {
        public const string TagName="Owner";

        public OwnerAttribute(string owner): base(TagName, owner)
        {
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public class TestFrequencyAttribute: TestTagAttribute
    {
        public const string TagName="Frequency";

        public TestFrequencyAttribute(string frequency): base(TagName, frequency)
        {
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public class TestCasePriorityAttribute: TestTagAttribute
    {
        public const string TagName="Priority";

        public TestCasePriorityAttribute(int priority): base(TagName, priority.ToString())
        {
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
    public class EnvRequirementAttribute: TestTagAttribute
    {
        public const string TagName="EnvRequirement";

        public EnvRequirementAttribute(string envRequirement): base(TagName, envRequirement)
        {
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public class FeatureAreaAttribute: TestTagAttribute
    {
        public const string TagName="FeatureArea";

        public FeatureAreaAttribute(string featureArea): base(TagName, featureArea)
        {
        }
    }

    /// <summary>
    /// This attribute controls if the test node and all its child nodes are locale Agnostic.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public class LocaleAgnosticAttribute : TestTagAttribute
    {
        public LocaleAgnosticAttribute(bool isAgnostic)
            : base("LocaleAgnostic", isAgnostic)
        {
        }
    }

    /// <summary>
    /// This attribute controls if the test node and all its child notes will be run against
    /// all supported Live Countries and language
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
    public class AllCountryLanguageAttribute : TestTagAttribute
    {
        public AllCountryLanguageAttribute(bool isAll)
            : base("AllCountryLanguage", isAll)
        {
        }
    }
}

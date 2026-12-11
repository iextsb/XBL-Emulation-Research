using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Xml;
using ServerTestFramework.Utilities;
using ServerTestFramework.Core.Utilities;

namespace ServerTestFramework
{
    /// <summary>
    /// A small class contains test runtime data.
    /// For now we have country id and language id only
    /// </summary>
    public class TestRunInfo
    {
        public byte CountryId { get; set; }
        public ushort LanguageId { get; set; }

        public TestRunInfo(byte countryId, ushort languageId)
        {
            CountryId = countryId;
            LanguageId = languageId;
        }
    }

    /// <summary>
    /// A static helper class to retrieve attribute values from NodeTaggingData
    /// </summary>
    public static class NodeTaggingDataHelper
    {
        public static bool IsLocaleAgnostic(NodeTaggingData taggingData)
        {
            NodeTaggingData.ValueSet valueSet = taggingData.GetNearestTrunkValues("LocaleAgnostic");
            if (valueSet != null && valueSet.Count > 0)
            {
                return Convert.ToBoolean(valueSet[0].ToString());
            }
            return false;
        }

        public static bool IsAllCountryLanguage(NodeTaggingData taggingData)
        {
            NodeTaggingData.ValueSet valueSet = taggingData.GetNearestTrunkValues("AllCountryLanguage");
            if (valueSet != null && valueSet.Count > 0)
            {
                return Convert.ToBoolean(valueSet[0].ToString());
            }
            return false;
        }
    }

    /// <summary>
    /// The fundamental unit that makes up test groups and test cases for Xbox Live.
    /// A node can be either be executed or can contain any number of other nodes as children.
    /// </summary>
    public class TestNodeLive: TestNode
    {
        //ctors
        public TestNodeLive()
            : base()
        {
        }

        public TestNodeLive(string name)
            : base(name)
        {
        }

        public TestNodeLive(string name, IEnumerable<TestNodeLive> children, bool addFunctionalData, bool addStressData) 
        {
            foreach (TestNodeLive node in children)
            {
                AddChild(node, addFunctionalData, addStressData);
            }
        }

        /// <summary>
        /// Called to execute the test.
        /// </summary>
        public override void Run(RUN_TYPE runType)
        {
            // for AllCountryLanguage and locale agnostic tests, use Run(byte countryId, ushort languageId)
            if (NodeTaggingDataHelper.IsAllCountryLanguage(TaggingData))
            {
                // loop through all supported countries and languages
                foreach (CountryLanguage cc in CountryLanguage.AllLiveCultures)
                {
                    Global.RO.Info("CountryId: {0}, LanguageId: {1}, Name: {2}", cc.CountryId, cc.LanguageId, cc.FriendlyName);
                    TestRunInfo testRunInfo = new TestRunInfo(cc.CountryId, cc.LanguageId);
                    Run(testRunInfo);
                }
            }
            else if (NodeTaggingDataHelper.IsLocaleAgnostic(TaggingData))
            {
                // pick a random valid country and language pair if settings didn't give them values
                byte countryId = 0;     // settings.CountryId;
                ushort languageId = 0;  // settings.LanguageId;
                if (countryId == 0 && languageId == 0)
                {
                    CountryLanguage cc = CountryLanguage.GetRandomCountryLanguage();
                    Global.RO.Info("CountryId: {0}, LanguageId: {1}, Name: {2}", cc.CountryId, cc.LanguageId, cc.FriendlyName);
                    TestRunInfo testRunInfo = new TestRunInfo(cc.CountryId, cc.LanguageId);
                    Run(testRunInfo);
                }
            }
            else
            {
                Run();
            }
        }

        /// <summary>
        /// This one is executed for locale agnostic tests 
        /// and AllCountryLanguage tests (tests are run against all supported countries and languages)
        /// </summary>
        /// <returns>test result</returns>
        public virtual void Run(TestRunInfo testRunInfo)
        {
            throw new System.NotImplementedException("Run method must be implemented in the derived class.");
        }
    }
}

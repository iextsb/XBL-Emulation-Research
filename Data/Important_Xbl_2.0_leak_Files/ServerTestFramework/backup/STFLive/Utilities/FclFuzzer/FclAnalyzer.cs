using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

using ServerTestFramework.Utilities;

// Using FCL libraries
using MS.Swi.Mitm;
using MS.Swi.Mitm.Services;
using MS.Swi.Data;
using MS.Swi.Data.Generic;
using MS.Swi.FuzzerCommonLibrary.Manipulations;
using MS.Swi.FuzzerCommonLibrary.Analysis;

namespace ServerTestFramework.Utilities.FclFuzzer.Analyzer
{
    /// <summary>
    /// This is only an example analyzer.
    /// You can add your own analyzer if needed
    /// </summary>
    public class EmailAnalyzer : IDataAnalyzer
    {
        private static Regex _emailMatchExpression = new Regex(@"\w+@\w+\.\w+");

        #region IDataAnalyzer Members

        bool IDataAnalyzer.Analyze(Random prnGenerator, string dataContext, DataMap dataMap)
        {
            bool foundEmail = false;
            List<IConstToken> toBeRefined = new List<IConstToken>();
            foreach (IConstToken token in dataMap.Tokens)
            {
                if (token.Definition.CanBeTreatedAs("String"))
                {
                    string source = token.Contents as string;
                    if (_emailMatchExpression.Match(source).Success)
                    {
                        dataMap.Refine(token, "Email");
                        foundEmail = true;
                    }
                }
            }
            return foundEmail;
        }

        DataMap IDataAnalyzer.Analyze(Random prnGenerator, string dataContext, IConstDataTransformations transformations, IConstElementDefinitions definitions, ConstList<IConstDataBuffer, DataBuffer> buffers)
        {
            return new DataMap(transformations, definitions, buffers);
        }

        bool IDataAnalyzer.CanBeAdditionalAnalyzer()
        {
            return true;
        }

        void IDataAnalyzer.Configure(params string[] options)
        {
            if (options.Length != 0)
            {
                throw new ArgumentException("Email does not have any valid configuration options");
            }
        }

        bool IDataAnalyzer.IsValidContext(string dataContext)
        {
            return true;
        }

        #endregion
    }

}

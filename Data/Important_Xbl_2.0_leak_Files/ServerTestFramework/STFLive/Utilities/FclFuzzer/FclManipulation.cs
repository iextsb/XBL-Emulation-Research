using System;
using System.Collections.Generic;
using System.Text;

using MS.Swi.Data;
using MS.Swi.FuzzerCommonLibrary.Manipulations;

namespace ServerTestFramework.Utilities.FclFuzzer.Manipulations
{
    /// <summary>
    /// This is only an example.
    /// You can add your own manipulation class if needed
    /// </summary>
    [FuzzerManipulation("Email", Characteristics =
                                        ManipulationCharacteristics.Dumb |
                                        ManipulationCharacteristics.Mutation)]
    public class EmailManipulation : DataManipulation
    {
        public override ManipulationResult Manipulate(MS.Swi.Data.IConstDataContents targetContents, ref object targetObject, Random prnGenerator, ref object manipulationState, string[] manipulationParameters)
        {
            Char[] emailAddress = targetObject as Char[];

            // For example, randomly fuzz the email address
            int charsToMutate = prnGenerator.Next(100);
            for (int i = 0; i < charsToMutate; i++)
            {
                emailAddress[prnGenerator.Next(0, emailAddress.Length - 1)] = (Char) prnGenerator.Next((int)Char.MinValue, (int)Char.MaxValue);
            }

            return ManipulationResult.ContentsChanged;
        }
    }
}

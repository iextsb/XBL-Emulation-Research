using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.UserSettings;

using ServerTestFramework.LiveService.UserAccount;

// Using FCL libraries
using MS.Swi.Mitm;
using MS.Swi.Mitm.Services;
using MS.Swi.Data;
using MS.Swi.Data.Generic;
using MS.Swi.FuzzerCommonLibrary.Manipulations;
using MS.Swi.FuzzerCommonLibrary.Analysis;


using ServerTestFramework.Utilities.FclFuzzer.Analyzer;
using ServerTestFramework.Utilities.FclFuzzer.Manipulations;

[assembly: MS.Swi.InstallationManagement]

namespace ServerTestFramework.Utilities.FclFuzzer
{
    /// <summary>
    /// Helper class that providing fuzz methods with FCL
    /// </summary>
    public class FclFuzzer
    {
        #region Protected/Private Fields

        /// <summary>
        /// Common lock object
        /// </summary>
        private static object _lock = new object();

        /// <summary>
        /// LocalServer object
        /// </summary>
        protected static LocalServer fclServer = new LocalServer();

        /// <summary>
        /// FCL Session ID
        /// </summary>
        protected static uint sessionId;

        #endregion

        /// <summary>
        /// Private constructor
        /// </summary>
        private FclFuzzer()
        {
        }

        #region Initialization methods

        public static void Initialize()
        {
            DataAnalyzerDefinitionSet analyzerDefinitions = new DataAnalyzerDefinitionSet();
            // We don't append any customized analyzers here, until it's really needed.
            analyzerDefinitions.AppendAnalyzers(true, new RemoteClassDefinition("MS.Swi.FuzzerCommonLibrary.Analysis.FCLExtensibleDataAnalyzer"));
            analyzerDefinitions.AppendAnalyzers(true, new RemoteClassDefinition("MS.Swi.FuzzerCommonLibrary.Analysis.FCLArgumentAnalyzer"));

            // Initialize a GenericSmartFuzzer by default
            RemoteClassDefinition processorDefinition = new RemoteClassDefinition("MS.Swi.Mitm.Processors.GenericSmartFuzzer",
                                                                                  "DefinitionFiles", "SWIGeneralDefinitions.xml,FclDefinitions.xml",
                                                                                  "TransformationFiles", "SWIGeneralTransformations.xml",
                                                                                  "Analyzers", analyzerDefinitions.ToString(),
                                                                                  "Odds", "1000000"
                                                                                  );
             
            Initialize(processorDefinition);
        }

        public static void Initialize(RemoteClassDefinition processorDefinition)
        {
            lock (_lock)
            {
                //
                // Session should be created only once per process.
                // And can be shared by multiple threads
                //
                if (fclServer.GetSession(sessionId) != null)
                {
                    // Session already exists, no need to initialize
                    return;
                }

                MS.Swi.Utilities.AddFclPaths();
                MS.Swi.InstallationManagement.LoadAssembliesFromFclDirectories();

                ErrorCode errorCode;
                bool sessionCreated = fclServer.StartSession(processorDefinition, null, out sessionId, out errorCode);
                if (!sessionCreated)
                {
                    Global.RO.Fatal("Unable to create FCL Session - {0}", errorCode);
                    return;
                }

                bool pluginLoaded = fclServer.LoadPlugIn("SWITRACK", new RemoteClassDefinition("MS.Swi.Mitm.PlugIns.SwiTrackPlugIn"), out errorCode);

                if (!pluginLoaded)
                {
                    Global.RO.Warn("Unable to load the SwiTrack PlugIn - {0}", errorCode);
                    return;
                }
            }
        }

        #endregion

        #region Fuzzing methods

        /// <summary>
        /// Fuzz a string
        /// </summary>
        /// <param name="identifier">The symbolic identifier for the string</param>
        /// <param name="data">The string to be fuzzed</param>
        public static void Fuzz(string identifier, ref string data)
        {
            // Convert parameters to FCL DataBuffer type
            byte[] stringData = System.Text.Encoding.Unicode.GetBytes(data);
            DataBuffer stringBuffer = new DataBuffer(stringData, (uint)stringData.Length, (uint)stringData.Length * 10);

            // Process the fuzzing request
            ErrorCode errorCode;
            bool resultsFuzzed = fclServer.Process(
                                            sessionId,
                                            "String Fuzzing Helper Function",
                                            String.Format("ARGUMENTS:String,UnicodeStringTransformation//{0}", identifier),
                                            stringBuffer,
                                            out errorCode);

            // Report any error as warning, and otherwise, return the fuzzed string if we can
            if (!resultsFuzzed)
            {
                Global.RO.Warn("Failure fuzzing string: {0}", errorCode);
            }
            else
            {
                try
                {
                    data = new String(System.Text.Encoding.Unicode.GetChars(stringBuffer.Contents.ToArray()));
                }
                catch (Exception ex)
                {
                    Global.RO.Warn("Exception detected in parsing the fuzzed string: {0}", ex);
                }
            }
        }



        /// <summary>
        /// Fuzz a raw byte array
        /// </summary>
        /// <param name="identifier">The symbolic identifier for the byte array</param>
        /// <param name="data">The byte array to be fuzzed</param>
        public static void Fuzz(string identifier, ref byte[] data)
        {
            // Convert the parmater into an FCL DataBuffer
            DataBuffer dataBuffer = new DataBuffer(data, (uint)data.Length, (uint)data.Length * 10);

            // Process the fuzzing request
            ErrorCode errorCode;
            bool resultsFuzzed = fclServer.Process(sessionId,
                                            "UsingGenericSmartFuzzer Byte Array Helper Function",
                                            String.Format("ARGUMENTS:ByteArray//{0}", identifier),
                                            dataBuffer,
                                            out errorCode);

            // report any error as warning, and otherwise, return the fuzzed value
            if (!resultsFuzzed)
            {
                Global.RO.Warn("Failure fuzzing byte array: {0}", errorCode);
            }
            else
            {
                data = dataBuffer.Contents.ToArray();
            }
        }

        /// <summary>
        /// Fuzz a raw byte
        /// </summary>
        /// <param name="identifier">The symbolic identifier for the byte</param>
        /// <param name="data">The byte to be fuzzed</param>
        public static void Fuzz(string identifier, ref byte data)
        {

            byte[] tempArray = { data };
            // Convert the parmater into an FCL DataBuffer
            DataBuffer dataBuffer = new DataBuffer(tempArray, (uint)tempArray.Length, (uint)tempArray.Length * 10);

            // Process the fuzzing request
            ErrorCode errorCode;
            bool resultsFuzzed = fclServer.Process(sessionId,
                                            "UsingGenericSmartFuzzer Byte Array Helper Function",
                                            String.Format("ARGUMENTS:ByteArray//{0}", identifier),
                                            dataBuffer,
                                            out errorCode);

            // report any error as warning, and otherwise, return the fuzzed value
            if (!resultsFuzzed)
            {
                Global.RO.Warn("Failure fuzzing byte array: {0}", errorCode);
            }
            else
            {
                tempArray = dataBuffer.Contents.ToArray();
                data = tempArray[0];
            }
        }

        public static void FuzzEmail(string identifier, ref string data)
        {
            // Convert parameters to FCL DataBuffer type
            byte[] stringData = System.Text.Encoding.Unicode.GetBytes(data);
            DataBuffer stringBuffer = new DataBuffer(stringData, (uint)stringData.Length, (uint)stringData.Length * 10);

            // Process the fuzzing request
            ErrorCode errorCode;
            bool resultsFuzzed = fclServer.Process(
                                            sessionId,
                                            "String Fuzzing Helper Function",
                                            String.Format("ARGUMENTS:Email//{0}", identifier),
                                            stringBuffer,
                                            out errorCode);

            // Report any error as warning, and otherwise, return the fuzzed string if we can
            if (!resultsFuzzed)
            {
                Global.RO.Warn("Failure fuzzing string: {0}", errorCode);
            }
            else
            {
                try
                {
                    data = new String(System.Text.Encoding.Unicode.GetChars(stringBuffer.Contents.ToArray()));
                }
                catch (Exception ex)
                {
                    Global.RO.Warn("Exception detected in parsing the fuzzed string: {0}", ex);
                }
            }
        }
        #region Fuzz different types
        #region Fuzz byte type
        /// <summary>
        /// Fuzz an char using the FCL
        ///</summary>
        public static void Fuzz(string restrictions, string identifier, ref byte data)
        {
            // Convert the parameter to FCL DataBuffer
            byte[] charData = BitConverter.GetBytes(data);
            DataBuffer charBuffer = new DataBuffer(charData, (uint)charData.Length);

            // Process the fuzzing request
            ErrorCode errorCode;
            bool resultsFuzzed = fclServer.Process(sessionId,
                                            "UsingGenericSmartFuzzer char Helper Function",
                                            String.Format("ARGUMENTS:Character,AnsiCharacterTransformation/{0}/{1}", restrictions, identifier),
                                            charBuffer,
                                            out errorCode);

            // Report any error as warning, and otherwise, return the fuzzed integer if we can
            if (!resultsFuzzed)
            {
                Global.RO.Warn("Failure fuzzing unsigned Short: {0}", errorCode);
            }
            else
            {
                try
                {
                    char tempchar;
                    tempchar = BitConverter.ToChar(charBuffer.Contents.ToArray(), 0);
                    byte[] temp_byte = BitConverter.GetBytes(data);
                    data = temp_byte[0];
                }
                catch (Exception ex)
                {
                    Global.RO.Warn("Exception detected in parsing the fuzzed unsigned short: {0}", ex);
                }
            }
        }      
        #endregion 
        #region Short Fuzz
        /// <summary>
        /// Fuzz an short using the FCL
        ///</summary>
        public static void Fuzz(string restrictions, string identifier, ref Int16 data)
        {
            byte[] integerData = BitConverter.GetBytes(data);
            DataBuffer integerBuffer = new DataBuffer(integerData, (uint)integerData.Length);

            ErrorCode errorCode;
            bool resultsFuzzed = fclServer.Process(sessionId,
                                            "UsingGenericSmartFuzzer Short Helper Function",
                                            String.Format("ARGUMENTS:Integer,IntegerLeInt16Transformation/{0}/{1}", restrictions, identifier),
                                            integerBuffer,
                                            out errorCode);
            if (!resultsFuzzed)
            {
                Console.WriteLine("Failure fuzzing short: {0}", errorCode);
            }
            else
            {
                try
                {
                    data = BitConverter.ToInt16(integerBuffer.Contents.ToArray(), 0);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Exception detected in parsing the fuzzed Short: {0}", ex);
                }
            }
        }
        /// <summary>
        /// Fuzz an unsigned short using the FCL
        ///</summary>
        public static void Fuzz(string restrictions, string identifier, ref UInt16 data)
        {
            // Convert the parameter to FCL DataBuffer
            byte[] integerData = BitConverter.GetBytes(data);
            DataBuffer integerBuffer = new DataBuffer(integerData, (uint)integerData.Length);

            // Process the fuzzing request
            ErrorCode errorCode;
            bool resultsFuzzed = fclServer.Process(sessionId,
                                            "UsingGenericSmartFuzzer UShort Helper Function",
                                            String.Format("ARGUMENTS:UnsignedInteger,UnsignedIntegerLeUInt16Transformation/{0}/{1}", restrictions, identifier),
                                            integerBuffer,
                                            out errorCode);

            // Report any error as warning, and otherwise, return the fuzzed integer if we can
            if (!resultsFuzzed)
            {
                Global.RO.Warn("Failure fuzzing unsigned Short: {0}", errorCode);
            }
            else
            {
                try
                {
                    data = BitConverter.ToUInt16(integerBuffer.Contents.ToArray(), 0);
                }
                catch (Exception ex)
                {
                    Global.RO.Warn("Exception detected in parsing the fuzzed unsigned short: {0}", ex);
                }
            }
        }
        #endregion
        #region Long Fuzz
        /// <summary>
        /// Fuzz an unsigned long using the FCL
        ///</summary>
        public static void Fuzz(string restrictions,string identifier, ref UInt64 data )
        {
            byte[] UlongData = BitConverter.GetBytes(data);
            DataBuffer UlongBuffer = new DataBuffer(UlongData, (uint)UlongData.Length);

            ErrorCode errorCode;
            bool resultsFuzzed = fclServer.Process(sessionId,
                                            "UsingGenericSmartFuzzer ULong Helper Function",
                                            String.Format("ARGUMENTS:UnsignedInteger,UnsignedIntegerLeUInt64Transformation/{0}/{1}", restrictions, identifier),
                                            UlongBuffer,
                                            out errorCode);
            if (!resultsFuzzed)
            {
                Console.WriteLine("Failure fuzzing Unsigned Long: {0}", errorCode);
            }
            else
            {
                try
                {
                    data = BitConverter.ToUInt64(UlongBuffer.Contents.ToArray(), 0);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Exception detected in parsing the fuzzed Ulong: {0}", ex);
                }
            }
        }
        /// <summary>
        /// Fuzz an  long using the FCL
        ///</summary>
        public static void Fuzz(string restrictions,string identifier, ref Int64 data)
        {
            byte[] longData = BitConverter.GetBytes(data);
            DataBuffer LongBuffer = new DataBuffer(longData, (uint)longData.Length);

            ErrorCode errorCode;
            bool resultsFuzzed = fclServer.Process(sessionId,
                                            "UsingGenericSmartFuzzer long Helper Function",
                                            String.Format("ARGUMENTS:Integer,IntegerLeInt64Transformation/{0}/{1}", restrictions, identifier),
                                            LongBuffer,
                                            out errorCode);
            if (!resultsFuzzed)
            {
                Console.WriteLine("Failure fuzzing integer: {0}", errorCode);
            }
            else
            {
                try
                {
                    data = BitConverter.ToInt64(LongBuffer.Contents.ToArray(), 0);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Exception detected in parsing the fuzzed Long: {0}", ex);
                }
            }
        }

        /// <summary>
        /// Fuzz an array of unsigned Long integer
        /// </summary>
        /// <param name="restrictions">The restrictions string for the integer (see the Context Strings documentation for details)</param>
        /// <param name="identifier">The symbolic identifier for the integer array</param>
        /// <param name="data">The integer array to be fuzzed</param>
        public static void FuzzArray(string restrictions, string identifier, ref UInt64[] data)
        {
            for (int i = 0; i < data.Length; i++)
            {
                Fuzz(restrictions, identifier, ref data[i]);
            }
        }

        #endregion
        #region fuzz Integer
        /// <summary>
        /// Fuzz a signed integer using the FCL
        /// </summary>
        /// <param name="restrictions">The restrictions string for the integer (see the Context Strings documentation for details)</param>
        /// <param name="identifier">The symbolic identifier for the integer</param>
        /// <param name="data">The integer to be fuzzed</param>
        public static void Fuzz(string restrictions, string identifier, ref Int32 data)
        {
            // Convert parameters to FCL DataBuffers
            byte[] integerData = BitConverter.GetBytes(data);
            DataBuffer integerBuffer = new DataBuffer(integerData, (uint)integerData.Length);

            // Process the fuzzing request.
            // Inform the Fuzzer that we are using LittleEndian format for integer
            ErrorCode errorCode;
            bool resultsFuzzed = fclServer.Process(sessionId,
                                            "Integer Fuzzing Helper Function",
                                            String.Format("ARGUMENTS:Integer,IntegerLeInt32Transformation/{0}/{1}", restrictions, identifier),
                                            integerBuffer,
                                            out errorCode);

            // Report any error as warning, and otherwise, return the fuzzed integer if we can
            if (!resultsFuzzed)
            {
                Global.RO.Warn("Failure fuzzing integer: {0}", errorCode);
            }
            else
            {
                try
                {
                    data = BitConverter.ToInt32(integerBuffer.Contents.ToArray(), 0);
                }
                catch (Exception ex)
                {
                    Global.RO.Warn("Exception detected in parsing the fuzzed integer: {0}", ex);
                }
            }
        }

        /// <summary>
        /// Fuzz an unsigned integer using the FCL
        /// </summary>
        /// <param name="restrictions">The restrictions string for the integer (see the Context Strings documentation for details)</param>
        /// <param name="identifier">The symbolic identifier for the integer</param>
        /// <param name="data">The integer to be fuzzed</param>
        public static void Fuzz(string restrictions, string identifier, ref UInt32 data)
        {
            // Convert the parameter to DataBuffer
            byte[] integerData = BitConverter.GetBytes(data);
            DataBuffer integerBuffer = new DataBuffer(integerData, (uint)integerData.Length);

            // Process the fuzzing request
            ErrorCode errorCode;
            bool resultsFuzzed = fclServer.Process(sessionId,
                                            "UsingGenericSmartFuzzer Integer Helper Function",
                                            String.Format("ARGUMENTS:UnsignedInteger,UnsignedIntegerLeUInt32Transformation/{0}/{1}", restrictions, identifier),
                                            integerBuffer,
                                            out errorCode);

            // Report any errors as warning, and otherwise, return the fuzzed integer if we can
            if (!resultsFuzzed)
            {
                Global.RO.Warn("Failure fuzzing unsigned integer: {0}", errorCode);
            }
            else
            {
                try
                {
                    data = BitConverter.ToUInt32(integerBuffer.Contents.ToArray(), 0);
                }
                catch (Exception ex)
                {
                    Global.RO.Warn("Exception detected in parsing the fuzzed unsigned integer: {0}", ex);
                }
            }
        }
        #endregion
        
        #region fuzz double  



        /// <summary>
        /// Fuzz an unsigned double using the FCL
        /// </summary>
        /// <param name="restrictions">The restrictions string for the integer (see the Context Strings documentation for details)</param>
        /// <param name="identifier">The symbolic identifier for the integer</param>
        /// <param name="data">The integer to be fuzzed</param>
        public static void Fuzz(string restrictions, string identifier, ref double data)
        {
            // Convert the parameter to DataBuffer
            byte[] DoubleData = BitConverter.GetBytes(data);
            DataBuffer DoubleBuffer = new DataBuffer(DoubleData, (uint)DoubleData.Length);

            // Process the fuzzing request
            ErrorCode errorCode;
            bool resultsFuzzed = fclServer.Process(sessionId,
                                            "UsingGenericSmartFuzzer Double Helper Function",
                                            String.Format("ARGUMENTS:Double,DoubleByteTransformation/{0}/{1}", restrictions, identifier),
                                            DoubleBuffer,
                                            out errorCode);

            // Report any errors as warning, and otherwise, return the fuzzed integer if we can
            if (!resultsFuzzed)
            {
                Global.RO.Warn("Failure fuzzing Double : {0}", errorCode);
            }
            else
            {
                try
                {
                    data = BitConverter.ToDouble(DoubleBuffer.Contents.ToArray(), 0);
                }
                catch (Exception ex)
                {
                    Global.RO.Warn("Exception detected in parsing the fuzzed Double Value: {0}", ex);
                }
            }
        }
        #endregion

        #endregion
        public static void Fuzz(string identifier, ref UserTitle data)
        {

            Fuzz("", "TitleId", ref data.TitleId);
            Fuzz(data.TitleName, ref data.TitleName);
            Fuzz("", "NumCreds", ref data.NumCreds);
            Fuzz("", "NumAchievements", ref data.NumAchievements);
            Fuzz("", "TotalAchievements", ref data.TotalAchievements);
            Fuzz("", "TotalCred", ref data.TotalCred);
            Fuzz("", "Sequence", ref data.Sequence);
            Fuzz("", "HasExtendedData", ref data.HasExtendedData);
            Fuzz("", "TitleType", ref data.TitleType);
            Fuzz("", "PlatformFlags", ref data.PlatformFlags);
            Fuzz("DateTime", ref data.LastPlayed);

        }
        public static void Fuzz(string identifier, ref DateTime data)
        {
            int year = data.Year;
            int month = data.Month;
            int day = data.Day;
            int hour = data.Hour;
            int minute = data.Minute;
            int second = data.Second;
            int mill = data.Millisecond;
            Fuzz("1+10000","year", ref year);
            Fuzz("1+12","month", ref month);
            Fuzz("1+31","day", ref day);
            Fuzz("0+24","hour", ref hour);
            Fuzz("0+60","minute", ref minute);
            Fuzz("0+60","second", ref second);
            Fuzz("0+1000","millisecond", ref mill);
            DateTime dt = new DateTime(year, month, day, hour, minute, second, mill);
            data = dt;
        }

        public static void Fuzz(string identifier, ref XeUser data)
        {


	        Fuzz("PassportPassWord",ref data.PassportPassword);
	        Fuzz("","PassportPuid",ref data.PassportPuid);
	        Fuzz("FirstName", ref data.FirstName);
	        Fuzz("LastName",ref data.LastName);
	        Fuzz("Gamertag",ref data.Gamertag);
	        Fuzz("PassportMemberName", ref data.PassportMemberName);
	        Fuzz("","offerID", ref data.OfferId);
	        Fuzz("Billing Token", ref data.BillingToken);
	        Fuzz("BirthDate", ref data.BirthDate);
	        FuzzEmail("email", ref data.Email);
	        Fuzz("","LanguageID",ref data.LanguageId);
	        Fuzz("","ParentalControlGroup",ref data.ParentalControlGroup);
            Fuzz("AddressInfoData ", ref data.AddressInfo, false);
            Fuzz("PhoneInfoData ", ref data.PhoneInfo, false);
            Fuzz("CreditCardInfoData ", ref data.CreditCardInfo, false);
            Fuzz("DirectDebitInfoData ", ref data.DirectDebitInfo, false);
            
        }

        public static void Fuzz(string identifier, ref AddressInfoData data, bool bCreate )
        {
            AddressInfoData temp_data = new AddressInfoData();
            if (bCreate)
            {
                //initalized the AdrressinforData
                temp_data.Street1 = "9931 Lovely Lane NE";
                temp_data.Street2 = "/.IUnknown";
                temp_data.City = "BERLIN";
                temp_data.PostalCode = "22767";
                temp_data.State = "";
            }
            else
            {
                temp_data = data;
 
            }

            Fuzz("Stree1", ref temp_data.Street1);
            Fuzz("Street2", ref temp_data.Street2);
            Fuzz("City", ref temp_data.City);
            Fuzz("PostalCode", ref temp_data.PostalCode);
            Fuzz("State", ref temp_data.State);
            
            // Assign back
            data = temp_data;
        }

        public static void Fuzz(string identifier, ref PhoneInfoData data, bool bCreate)
        {
            PhoneInfoData temp_data = new PhoneInfoData();
            if (bCreate)
            {
                //initalized the AdrressinforData
                temp_data.PhonePrefix = "+8610";
                temp_data.PhoneNumber = "58965654";
                temp_data.PhoneExtension = "1234";
            }
            else
            {
                temp_data = data;

            }

            Fuzz("PhonePrefix", ref temp_data.PhonePrefix);
            Fuzz("PhoneNumber", ref temp_data.PhoneNumber);
            Fuzz("PhoneExtension", ref temp_data.PhoneExtension);

            // Assign back
            data = temp_data;
        }

        public static void Fuzz(string identifier, ref CreditCardInfoData data, bool bCreate)
        {
            CreditCardInfoData temp_data = new CreditCardInfoData();
            if (bCreate)
            {
                string ccn = ServerTestFramework.Utilities.CreditCardRandomizer.GetRandomAccountNumber("visa");
                temp_data.CardType = 0;
                temp_data.AccountHolderName = "MrDad OfMinor";
                temp_data.AccountNumber = ccn;
                temp_data.CcvNumber = "123";
                temp_data.ExpirationDate = DateTime.UtcNow.AddYears(2); 
            }

            else
            {
                temp_data = data;
            }

            Fuzz("AccountHolderName", ref temp_data.AccountHolderName);
            Fuzz("AccountNumber", ref temp_data.AccountNumber);
            Fuzz("CcvNumber", ref temp_data.CcvNumber);
            Fuzz("ExpirationDate", ref temp_data.ExpirationDate);

            // Assign back
            data = temp_data;
        }

        public static void Fuzz(string identifier, ref DirectDebitInfoData data, bool bCreate)
        {

            DirectDebitInfoData temp_data = new DirectDebitInfoData();
            if (bCreate)
            {
                DirectDebitRandomizer ddr = new DirectDebitRandomizer();

                temp_data.AccountHolderName = "demo";
                temp_data.AccountNumber = ddr.AccountNumber;
                temp_data.BankCode = ddr.BankCode;
                temp_data.BranchCode = ddr.BranchCode;
                temp_data.CheckDigits = ddr.CheckDigits;
            }
            else
            {
                temp_data = data;
            }

            Fuzz("AccountHolderName", ref temp_data.AccountHolderName);
            Fuzz("AccountNumber", ref temp_data.AccountNumber);
            Fuzz("BankCode", ref temp_data.BankCode);
            Fuzz("BranchCode", ref temp_data.BranchCode);
            Fuzz("CheckDigits", ref temp_data.CheckDigits);

            // Assign back
            data = temp_data;
        }
        #endregion
    }
}

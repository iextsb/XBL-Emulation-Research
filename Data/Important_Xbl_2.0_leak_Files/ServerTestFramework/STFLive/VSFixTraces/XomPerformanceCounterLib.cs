using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Globalization;
using System.ComponentModel;
using Microsoft.Win32;

// This class is basically a copy of the internal PerformanceCounterLib class. Red Gate's 
// .NET Reflector was used to extract this code. There is a significant performance issue 
// with PerformanceCounterCategory.Create() in that it takes around 2 seconds per 
// category. The code below takes about 400ms per category.  
//
// The call to PerformanceCounterLib.CategoryExists() requires a cache to be built of all 
// performance counters in the system. This is what takes a while. 
//
// However, at the end of PerformanceCounterLib.RegisterCategory(), that cache is 
// destroyed. This presumably happens because you just added a new category, and rather 
// than add it to the existing cache, the developer decided to throw away the cache and 
// let it get rebuilt on the next call to CategoryExists().  
//
// This is what our code bypasses.
//
// The other major differences are:
// * We don't do any security checks
// * We don't check that this is an NT environment
// * We don't grab the global mutex "netfxperf.1.0"
// * And of course, we don't throw away the cache
//
// All we really do is add a few registry entries, build a temporary perf .h file and .ini 
// file, then launch lodctr.exe to import those. This is, believe it or not, what .Net 
// does under the hood. These are well-defined, well-documented files, and in fact this 
// process is exactly what you would have to do for native perf counters. Except you'd 
// have to do it by hand. 
//
// --kgoodier and paulram, July, 2009.

namespace STF.common.mgmt
{

    public static class XomPerformanceCounterLib
    {
        
        private static bool IsBaseCounter(PerformanceCounterType type)
        {
            if (((type != PerformanceCounterType.AverageBase) &&
              (type != PerformanceCounterType.CounterMultiBase)) &&
              (((int)type != 0x40030403) &&
              (type != PerformanceCounterType.SampleBase)))
            {
                return (type == PerformanceCounterType.SampleBase);
            }
            return true;
        }

        private static void CheckValidCounterLayout(CounterCreationDataCollection counterData)
        {
            Dictionary<String, Object> hashtable = new Dictionary<String, Object>();

            for (int i = 0; i < counterData.Count; i++)
            {
                if ((counterData[i].CounterName == null) || (counterData[i].CounterName.Length == 0))
                {
                    throw new ArgumentException("InvalidCounterName");
                }
                PerformanceCounterType counterType = (PerformanceCounterType)counterData[i].CounterType;
                switch (counterType)
                {
                    case PerformanceCounterType.AverageCount64:
                    case PerformanceCounterType.CounterMultiTimer100Ns:
                    case PerformanceCounterType.CounterMultiTimer100NsInverse:
                    case PerformanceCounterType.CounterMultiTimer:
                    case PerformanceCounterType.CounterMultiTimerInverse:
                    case PerformanceCounterType.RawFraction:
                    case PerformanceCounterType.SampleFraction:
                    case PerformanceCounterType.AverageTimer32:
                        if (counterData.Count <= (i + 1))
                        {
                            throw new InvalidOperationException("CounterLayout");
                        }
                        if (!IsBaseCounter(counterData[i + 1].CounterType))
                        {
                            throw new InvalidOperationException("CounterLayout");
                        }
                        break;

                    default:
                        if (IsBaseCounter(counterType))
                        {
                            if (i == 0)
                            {
                                throw new InvalidOperationException("CounterLayout");
                            }
                            counterType = counterData[i - 1].CounterType;
                            if (((
                                (counterType != PerformanceCounterType.AverageCount64) &&
                                (counterType != PerformanceCounterType.CounterMultiTimer100Ns)) &&
                                ((counterType != PerformanceCounterType.CounterMultiTimer100NsInverse) &&
                                (counterType != PerformanceCounterType.CounterMultiTimer))) &&
                                (((counterType != PerformanceCounterType.CounterMultiTimerInverse) &&
                                (counterType != PerformanceCounterType.RawFraction)) &&
                                ((counterType != PerformanceCounterType.SampleFraction) &&
                                (counterType != PerformanceCounterType.AverageTimer32))))
                            {
                                throw new InvalidOperationException("CounterLayout");
                            }
                        }
                        break;
                }
                if (hashtable.ContainsKey(counterData[i].CounterName))
                {
                    throw new ArgumentException(String.Format("DuplicateCounterName: {0}", counterData[i].CounterName));
                }
                hashtable.Add(counterData[i].CounterName, string.Empty);
                if ((counterData[i].CounterHelp == null) || (counterData[i].CounterHelp.Length == 0))
                {
                    counterData[i].CounterHelp = counterData[i].CounterName;
                }
            }
        }

        private static void CreateRegistryEntry(string categoryName, PerformanceCounterCategoryType categoryType, CounterCreationDataCollection creationData, ref bool iniRegistered)
        {
            RegistryKey key = null;
            RegistryKey key2 = null;
            RegistryKey key3 = null;

            try
            {
                key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services", true);
                key2 = key.OpenSubKey(categoryName + @"\Performance", true);
                if (key2 == null)
                {
                    key2 = key.CreateSubKey(categoryName + @"\Performance");
                }
                key2.SetValue("Open", "OpenPerformanceData");
                key2.SetValue("Collect", "CollectPerformanceData");
                key2.SetValue("Close", "ClosePerformanceData");
                key2.SetValue("Library", "netfxperf.dll");
                key2.SetValue("IsMultiInstance", (int)categoryType, RegistryValueKind.DWord);
                key2.SetValue("CategoryOptions", 3, RegistryValueKind.DWord);
                string[] strArray = new string[creationData.Count];
                string[] strArray2 = new string[creationData.Count];
                for (int i = 0; i < creationData.Count; i++)
                {
                    strArray[i] = creationData[i].CounterName;
                    strArray2[i] = ((int)creationData[i].CounterType).ToString(CultureInfo.InvariantCulture);
                }
                key3 = key.OpenSubKey(categoryName + @"\Linkage", true);
                if (key3 == null)
                {
                    key3 = key.CreateSubKey(categoryName + @"\Linkage");
                }
                key3.SetValue("Export", new string[] { categoryName });
                key2.SetValue("Counter Types", strArray2);
                key2.SetValue("Counter Names", strArray);
                if (key2.GetValue("First Counter") != null)
                {
                    iniRegistered = true;
                }
                else
                {
                    iniRegistered = false;
                }
            }
            finally
            {
                if (key2 != null)
                {
                    key2.Close();
                }
                if (key3 != null)
                {
                    key3.Close();
                }
                if (key != null)
                {
                    key.Close();
                }
            }
        }

        private static void CreateIniFile(string IniFilePath, string SymbolFilePath, string categoryName, string categoryHelp, CounterCreationDataCollection creationData, string[] languageIds)
        {
            StreamWriter writer = new StreamWriter(IniFilePath, false, Encoding.Unicode);
            try
            {
                writer.WriteLine("");
                writer.WriteLine("[info]");
                writer.Write("drivername");
                writer.Write("=");
                writer.WriteLine(categoryName);
                writer.Write("symbolfile");
                writer.Write("=");
                writer.WriteLine(Path.GetFileName(SymbolFilePath));
                writer.WriteLine("");
                writer.WriteLine("[languages]");
                foreach (string str in languageIds)
                {
                    writer.Write(str);
                    writer.Write("=");
                    writer.Write("language");
                    writer.WriteLine(str);
                }
                writer.WriteLine("");
                writer.WriteLine("[objects]");
                foreach (string str2 in languageIds)
                {
                    writer.Write("OBJECT_");
                    writer.Write("1_");
                    writer.Write(str2);
                    writer.Write("_NAME");
                    writer.Write("=");
                    writer.WriteLine(categoryName);
                }
                writer.WriteLine("");
                writer.WriteLine("[text]");
                foreach (string str3 in languageIds)
                {
                    writer.Write("OBJECT_");
                    writer.Write("1_");
                    writer.Write(str3);
                    writer.Write("_NAME");
                    writer.Write("=");
                    writer.WriteLine(categoryName);
                    writer.Write("OBJECT_");
                    writer.Write("1_");
                    writer.Write(str3);
                    writer.Write("_HELP");
                    writer.Write("=");
                    if ((categoryHelp == null) || (categoryHelp == string.Empty))
                    {
                        writer.WriteLine("HelpNotAvailable");
                    }
                    else
                    {
                        writer.WriteLine(categoryHelp);
                    }
                    int num = 0;
                    foreach (CounterCreationData data in creationData)
                    {
                        num++;
                        writer.WriteLine("");
                        writer.Write("DEVICE_COUNTER_");
                        writer.Write(num.ToString(CultureInfo.InvariantCulture));
                        writer.Write("_");
                        writer.Write(str3);
                        writer.Write("_NAME");
                        writer.Write("=");
                        writer.WriteLine(data.CounterName);
                        writer.Write("DEVICE_COUNTER_");
                        writer.Write(num.ToString(CultureInfo.InvariantCulture));
                        writer.Write("_");
                        writer.Write(str3);
                        writer.Write("_HELP");
                        writer.Write("=");
                        writer.WriteLine(data.CounterHelp);
                    }
                }
                writer.WriteLine("");
            }
            finally
            {
                writer.Close();
            }
        }

        private static void CreateSymbolFile(String SymbolFilePath, CounterCreationDataCollection creationData)
        {
            StreamWriter writer = new StreamWriter(SymbolFilePath);
            try
            {
                writer.Write("#define");
                writer.Write(" ");
                writer.Write("OBJECT_");
                writer.WriteLine("1 0;");
                for (int i = 1; i <= creationData.Count; i++)
                {
                    writer.Write("#define");
                    writer.Write(" ");
                    writer.Write("DEVICE_COUNTER_");
                    writer.Write(i.ToString(CultureInfo.InvariantCulture));
                    writer.Write(" ");
                    writer.Write((i * 2).ToString(CultureInfo.InvariantCulture));
                    writer.WriteLine(";");
                }
                writer.WriteLine("");
            }
            finally
            {
                writer.Close();
            }
        }

        private static string[] GetLanguageIds()
        {
            RegistryKey key = null;
            string[] subKeyNames = new string[0];

            try
            {
                key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Perflib");
                if (key != null)
                {
                    subKeyNames = key.GetSubKeyNames();
                }
            }
            finally
            {
                if (key != null)
                {
                    key.Close();
                }
            }
            return subKeyNames;
        }

        private static void RegisterFiles(string arg0, bool unregister)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;
            startInfo.ErrorDialog = false;
            startInfo.WindowStyle = ProcessWindowStyle.Hidden;
            startInfo.WorkingDirectory = Environment.SystemDirectory;
            if (unregister)
            {
                startInfo.FileName = Environment.SystemDirectory + @"\unlodctr.exe";
            }
            else
            {
                startInfo.FileName = Environment.SystemDirectory + @"\lodctr.exe";
            }
            int error = 0;

            startInfo.Arguments = "\"" + arg0 + "\"";
            Process process = Process.Start(startInfo);
            process.WaitForExit();
            error = process.ExitCode;


            if (unregister && (error == 2))
            {
                error = 0;
            }
            if (error != 0)
            {
                throw new Win32Exception(error);
            }
        }

        public static void CreateCategory(string categoryName, string categoryHelp, PerformanceCounterCategoryType categoryType, CounterCreationDataCollection creationData)
        {
            String tempFileName = Guid.NewGuid().ToString();
            String iniFilePath = Path.Combine(Path.GetTempPath(), tempFileName + ".ini");
            String symbolFilePath = Path.Combine(Path.GetTempPath(), tempFileName + ".h");

            CheckValidCounterLayout(creationData);
            try
            {
                bool iniRegistered = false;
                CreateRegistryEntry(categoryName, categoryType, creationData, ref iniRegistered);
                if (!iniRegistered)
                {
                    string[] languageIds = GetLanguageIds();
                    CreateIniFile(iniFilePath, symbolFilePath, categoryName, categoryHelp, creationData, languageIds);
                    CreateSymbolFile(symbolFilePath, creationData);
                    RegisterFiles(iniFilePath, false);
                }
            }
            finally
            {
                File.Delete(iniFilePath);
                File.Delete(symbolFilePath);
            }
        }

    }
}

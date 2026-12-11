using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration.Install;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Text;
using System.Security.Cryptography;
using System.Threading;

using STF.common.service;

namespace STF.common.mgmt
{
    using CounterCategoryDictionary = Dictionary<string, XomPerformanceCounterAttr>;

    // Installs the performance counters in the machine. Run InstallUtil.exe
    // against this assembly to get the counters installed before running the
    // service.
    
    [ComVisible(false)]
    [RunInstaller(true)]
    public class XomPerformanceCounterInstall : Installer
    {
        private const string XboxLiveRegistryKey = @"SOFTWARE\Microsoft\XboxLive";
        private const string CounterHashRegistryKeyName = "PerfCountersInstalled";
        private const string CounterHashRegistryKey = XboxLiveRegistryKey + @"\" + CounterHashRegistryKeyName;

        // Verifies that the type meets the inheritence and attribute requirements
        // of a XomPerformanceCounterCategory

        public static bool IsValidPerformanceCounterCategory(Type t)
        {
            return 
                t.IsSubclassOf(typeof(XomPerformanceCounterCategory)) &&
                t != typeof(XomPerformanceCounterCategory) &&
                Attribute.IsDefined(t, typeof(XomPerformanceCounterCategoryAttr));
        }

        // Non-static implementation can be overridden!
        public virtual bool IsInstallablePerformanceCounterCategory(Type t)
        {
            return XomPerformanceCounterInstall.IsValidPerformanceCounterCategory(t);
        }

        // Retrieves the performance counter category attribute from the type.
        // It is assumed that the type is a valid performance counter category
        // type.

        public static XomPerformanceCounterCategoryAttr GetCategoryAttribute(Type t) {
            return t.GetCustomAttributes(typeof(XomPerformanceCounterCategoryAttr), false)[0] 
               as XomPerformanceCounterCategoryAttr;
        }
        
        // Called by the installer on install. Builds the counters for all the
        // classes in the local assembly.
    
        public override void Install(IDictionary stateSaver)
        {
            base.Install(stateSaver);

            // Log an event to setup the EventSource for this component. We do this at 
            //  install time since some of the users executing FD code may not have
            //  appropriate permissions to create EventSources. 
            // We don't want to init proper logging here because that is way too 
            //  heavyweight requiring communication with configdb, etc.

            EventLog.WriteEntry(
                STF.common.config.Config.ComponentName, 
                "Beginning Install of perfctrs for " + STF.common.config.Config.ComponentName, 
                EventLogEntryType.Information,
                (int) XEvent.MessageFromId(XEvent.Id.COMMON_INFO_47),
                0,
                null);

            LogMessage("Beginning Install of perfctrs for " + CounterRegistryName);
    
            // Enumerate through all the XomPerformanceCounterCategory derived 
            // classes in the local assembly (except for XomPerformanceCounterCategory
            // itself.

            Type[] allTypes = Assembly.GetAssembly(this.GetType()).GetTypes();

            // Go through all counters and get a hash of the list
            string countersHash = GetHashOnCounters(allTypes);

            // Check if counters hash exists in registry, if it is, we can skip the counters creation
            if (CheckCounterHashExistsInRegistry(countersHash))
            {
                LogMessage("Skipping counter installation, found matching counter hash token in registry for " + CounterRegistryName);
            }
            else
            {                
                foreach( Type t in allTypes )
                {
                    if(IsInstallablePerformanceCounterCategory(t)) 
                        InstallCategory(t);
                }

                // Drop counters hash token in registry after a successful install of counters.
                WriteCounterHashToRegistry(countersHash);
            }
        }
        
        // Called by the installer on uninstall. Removes all counters associated
        // to the classes of the local assembly.
    
        public override void Uninstall(IDictionary savedState)
        {
            base.Uninstall(savedState);
            UninstallAllCategories(); 
        }

        // Called by the installer when this, or another, Install() fails. Try to remove 
        // all perf counters in this assembly.

        public override void Rollback(IDictionary savedState)
        {
            base.Rollback(savedState);

            // Try to delete everything, even if we didn't actually install it. We could 
            // store this info in savedState, but this is quick and simple.
            UninstallAllCategories(); 
        }
    
        // Uninstall as many catgories as possible

        protected void UninstallAllCategories()
        {
            // To be safe, remove the registry key hash before attempting to uninstall
            DeleteCounterHashFromRegistry();

            // Enumerate through all the XomPerformanceCounterCategory derived classes in 
            // the local assembly (except for XomPerformanceCounterCategory
            // itself.                       

            Type[] allTypes = Assembly.GetAssembly(this.GetType()).GetTypes();

            int numFail = 0;
            int numTotal = 0;
            Exception lastException = null;
            foreach( Type t in allTypes )
            {
                if(IsInstallablePerformanceCounterCategory(t))
                {
                    try
                    {
                        numTotal++;
                        UninstallCategory(t);
                    }
                    catch (Exception e)
                    {
                        lastException = e;
                        numFail++;
                    }
                }
            }

            if (numFail > 0)
            {
                throw new Exception("Failed to uninstall " + numFail + " performance counter categories out of " + numTotal, lastException);
            }
        }

        // Uninstall logic used by the InstallCategory and UninstallCategory methods
        
        protected void UninstallCategoryHelper(XomPerformanceCounterCategoryAttr attr) {
            try {
                PerformanceCounterCategory.Delete(attr.CtgName);
                LogMessage("\t\tsuccessfully removed category.");
            }
            catch (InvalidOperationException e) { // category does not exist
                LogMessage("\t\tsuccessfully removed category. [" + e.Message + "]");
            }
            catch (Exception e) {
                LogMessage("\t\tfailed to remove category\n" + e.ToString());
                throw;
            }
        }

        // Given a category name, this function will return the performance counter category
        // associated with it, if that category does not exist null will be returned instead.

        protected PerformanceCounterCategory GetCategoryOrNull(string category) 
        {
            const int LoopCount = 15;

            for (int i = 0; i < LoopCount; ++i)
            {
                try
                {
                    PerformanceCounterCategory pcc = null;
                    string probe;

                    pcc = new PerformanceCounterCategory(category);
                    probe = pcc.CategoryHelp; //will raise exception if the category does not exist.

                    return pcc;
                }
                catch (FormatException)
                {
                    // This is the ugliest most hacktastic thing in the history of Xbox LIVE.
                    // Windows perf counters are stored in two locations - in a .dat file and in a blob in the registry
                    // There is a known race condition in the perf counter system that allows a reader to access the registry component of the perf counter system
                    // while NT is synchronizing the .dat file and the registry.  If the two aren't fully synchronized, the registry may appear corrupt.
                    // This loop will not solve registry corruption, which can only be resolved with lodctr /R, but will mitigate the timing issue
                    LogMessage(String.Format("Registry entry for performance counter {0} appears corrupted.  Retry {1} of {2} starting in 100ms", category, i + 1, LoopCount));
                    Thread.Sleep(100);
                    continue;
                }
                catch (InvalidOperationException)
                { // category does not exist
                    LogMessage("\t\tcategory is not present");
                    return null;
                }
                catch (Exception e)
                {
                    LogMessage("\t\tfailed to load category : " + e.ToString());
                    throw;
                }
            }

            throw new Exception(String.Format("Unable to load performance counter '{0}' - the registry is currently corrupted.  To resolve this, please run lodctr /R and rerun Octopus.", category));
        }
        
        // Uninstall the performance counter category from the system.  In the interest
        // of performance it will be assumed that the performance counters exist.
        
        protected void UninstallCategory(Type categoryType) {
            XomPerformanceCounterCategoryAttr attr;
            Stopwatch w = new Stopwatch();

            w.Start();
            attr = GetCategoryAttribute(categoryType);

            LogMessage("\tUninstall Counter Category Type - " + categoryType.Name);
            LogMessage("\t\tCategory = " + attr.CtgName);
            LogMessage("\t\tHelp     = " + attr.CtgHelp);
            LogMessage("\t\tShared   = " + attr.IsShared);

            if (!attr.IsShared)
                UninstallCategoryHelper(attr);
            else
                LogMessage("\t\tskipping removal of shared category.");

            w.Stop();
            
            LogMessage("\t\toperation completed in " + w.ElapsedMilliseconds.ToString() + " ms.");
        }

        
        
        // Install the performance counter category to the system.  It is assumed that
        // the performance counters are already installed.  If that is false, or the
        // existing performance counters are wrong they will be re-installed.

        protected void InstallCategory(Type categoryType) {
            XomPerformanceCounterCategoryAttr attr;
            CounterCreationDataCollection     creation;
            PerformanceCounterCategory        category = null;
            CounterCategoryDictionary         newCounterSet;
            Stopwatch                         w = new Stopwatch();

            w.Start();
            
            attr = GetCategoryAttribute(categoryType);
            
            LogMessage("\t Installing Counter Category Type - " + categoryType.Name);
            LogMessage("\t\tCategory = " + attr.CtgName);
            LogMessage("\t\tHelp     = " + attr.CtgHelp);
            LogMessage("\t\tShared   = " + attr.IsShared);
            
            creation = new CounterCreationDataCollection();
            newCounterSet = new CounterCategoryDictionary();

            //Load New Counters for the category 
            LogMessage("\t\tReflecting counter configuration");
            LoadCountersInCategory(categoryType, out creation, out newCounterSet);

            LogMessage("\t\tFetch existing counter group");
            category = GetCategoryOrNull(attr.CtgName);
            LogMessage("\t\tDone");

            if (null != category) { // compare the existing
                if (IsCategoryRemovalRequired(category, newCounterSet)) {
                    category = null;
                    LogMessage("\t\tRemoving the group");
                    UninstallCategoryHelper(attr);
                }
            }

            if (null == category) { // create new categories
                try {
                    // perf ctr lib may falsely report that the category is not present
                    PerformanceCounterCategory.Delete(attr.CtgName);                    
                }
                catch (InvalidOperationException) { /* the category really isn't present */ }
                catch (Exception e) {
                    LogMessage("\t\twarning: error encountered deleting category, continuing : " + e.ToString());
                }

                try {
                    LogMessage("\t\tCreating category");
                    XomPerformanceCounterLib.CreateCategory(
                        attr.CtgName,
                        attr.CtgHelp,
                        PerformanceCounterCategoryType.MultiInstance,
                        creation);

                    LogMessage("\t\tsuccessfully created category.");
                }
                catch (Exception e) { // failed to create category
                    LogMessage("\t\tfailed to created category : " + e.ToString());
                    throw;
                }
            }

            // Verify perf category and counters. Throws exception if not valid.

            LogMessage("\t\tVerifying all counters in category");
            try
            {
                VerifyCategory(categoryType);
            }
            catch (Exception e) 
            {
                LogMessage("\t\tError: Failed to verify performance counters in " + attr.CtgName);
                LogMessage("\t\t" + e.ToString());
                throw;
            }

            w.Stop();
            LogMessage("\t\toperation completed in " + w.ElapsedMilliseconds.ToString() + " ms.");


        }

        // Uses .Net libraries to open up each counter in the category. Should ensure 
        // everything exists.

        protected virtual void VerifyCategory(Type categoryType)
        {
            if (!IsInstallablePerformanceCounterCategory(categoryType)) 
            {
                LogMessage("\t\tNot a valid XomPerformanceCounterCategory type: " + categoryType.ToString());
                throw new InvalidOperationException("Not a valid category type");
            }

            XomPerformanceCounterCategory o = (XomPerformanceCounterCategory)Activator.CreateInstance(categoryType);

            // The XomPerformanceCounterCategory constructor initializes perf 
            // counters, which reads a value for each one. No exceptions == good to go

        }

        // Examines the old and new counter set for a specific category and reports
        // the differences between them

        protected void CalculateCategoryDifferences(
            PerformanceCounterCategory category,
            Dictionary<string, XomPerformanceCounterAttr> newCounters,
            List<string> missingSet /* counters in new set but not old set */,
            List<string> differenceSet /* counters in both sets but are different */,
            List<string> extraSet /* counters in old set but not new set */)
        {
            PerformanceCounter[] counters;
            List<string>         allCounters;
            string[]             instances;

            instances = category.GetInstanceNames();
            
            counters = (instances.Length > 0) ? 
                category.GetCounters(instances[0]) : //get the name instanced
                category.GetCounters(); //or not

            allCounters = new List<string>(newCounters.Keys);

            for (int c=0; c<counters.Length; c++) {
                string name = counters[c].CounterName;
                
                if (!newCounters.ContainsKey(name))
                    extraSet.Add(name);
                else {
                    XomPerformanceCounterAttr oldAttr, newAttr;

                    oldAttr = new XomPerformanceCounterAttr(name, counters[c].CounterHelp, counters[c].CounterType);
                    newAttr = newCounters[name];
                    
                    if (! newAttr.Equals(oldAttr) )
                        differenceSet.Add(name);
                    else
                        allCounters.Remove(name);
                }
            }

            missingSet.AddRange(allCounters);
        }
        
        // This function indicates whether not the perf counter installer should uninstall
        // an existing category.
        
        protected bool IsCategoryRemovalRequired(
            PerformanceCounterCategory category,
            Dictionary<string, XomPerformanceCounterAttr> newCounterSet)
        {
            List<string> missingSet = new List<string>();
            List<string> differenceSet = new List<string>();
            List<string> extraSet = new List<string>();

            CalculateCategoryDifferences(category, newCounterSet, missingSet, differenceSet, extraSet);
            
            if (missingSet.Count == 0 && differenceSet.Count == 0 && extraSet.Count == 0) {
               LogMessage("\t\tcategory matches existing definition, no removal neccessary.");
               return false;
            }
            else {
               LogMessage("\t\tcategory does not match existing definition.");

               if (missingSet.Count > 0) {
                  LogMessage("\t\told category definition missing the following counters:");
                  LogMessage("\t\t\t" + string.Join("\n\t\t\t", missingSet.ToArray()));
               }

               if (differenceSet.Count > 0) {
                  LogMessage("\t\told and new category defintion differ for the following counters:");
                  LogMessage("\t\t\t" + string.Join("\n\t\t\t", differenceSet.ToArray()));
               }

               if (extraSet.Count > 0) {
                  LogMessage("\t\tnew category definition missing the following counters:");
                  LogMessage("\t\t\t" + string.Join("\n\t\t\t", differenceSet.ToArray()));
               }

               return true;
            }
        }

        protected int LoadCountersInCategory(Type categoryType, out CounterCreationDataCollection counterCollection, out Dictionary<string, XomPerformanceCounterAttr> newCounterSet)
        {
            return LoadCountersInCategory(categoryType, out counterCollection, out newCounterSet, true);
        }

        protected int LoadCountersInCategory(Type categoryType, out CounterCreationDataCollection counterCollection, out Dictionary<string, XomPerformanceCounterAttr> newCounterSet, bool logMessages)
        {
            int count = 0;
            counterCollection = new CounterCreationDataCollection();
            newCounterSet = new Dictionary<string, XomPerformanceCounterAttr>();

            FieldInfo[] newFields = categoryType.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            
            foreach (FieldInfo newField in newFields)
            {
                if (newField.FieldType == typeof(PerformanceCounter))
                {
                    // Get the perf counter's attributes.                    
                    XomPerformanceCounterAttr[] xomCounterAttributes = ( XomPerformanceCounterAttr[]) newField.GetCustomAttributes(typeof(XomPerformanceCounterAttr), false);
                    if (xomCounterAttributes.Length <= 0)
                    {
                        string message = String.Format("Failed to initialize the performance counter. The counter does not have a valid attribute. Counter name = " + newField.Name);

                        //Xom.NtEvent(XEvent.Id.COMMON_CONFIG_265,message);

                        //The field MUST have a XomPerformanceCounterAttr attribute to it
                        throw (new System.ArgumentException(message));
                    }

                    XomPerformanceCounterAttr newCounterAttributes = xomCounterAttributes[0] as XomPerformanceCounterAttr;

                    if (logMessages)
                    {
                        LogMessage("\t\tCounter {0}:", count++);
                        LogMessage("\t\t\t{0}", newCounterAttributes._ctrName);
                        LogMessage("\t\t\t{0}", newCounterAttributes._ctrHelp);
                        LogMessage("\t\t\t{0}", newCounterAttributes._ctrType);
                    }

                    newCounterSet.Add(newCounterAttributes._ctrName, newCounterAttributes);
                    counterCollection.Add(new CounterCreationData(newCounterAttributes._ctrName, newCounterAttributes._ctrHelp, newCounterAttributes._ctrType));
                }

            }
            return count;
        }

        private string GetHashOnCounters(Type[] allTypes)
        {
            StringBuilder countersString = new StringBuilder();

            // Go through all counters, combine them up into a string list.
            foreach (Type t in allTypes)
            {
                if (IsInstallablePerformanceCounterCategory(t))
                {
                    string categoryName = GetCategoryAttribute(t).CtgName;
                                        
                    CounterCreationDataCollection creation = new CounterCreationDataCollection();
                    CounterCategoryDictionary newCounterSet = new CounterCategoryDictionary();
                                        
                    LoadCountersInCategory(t, out creation, out newCounterSet, false /* don't log messages */);

                    foreach (string counterName in newCounterSet.Keys)
                    {
                        countersString.AppendLine(categoryName + "-" + counterName);
                    }
                }
            }

            // Get the MD5 hash from the counter string.
            byte[] hashData = MD5.Create().ComputeHash(Encoding.Default.GetBytes(countersString.ToString()));

            StringBuilder counterHash = new StringBuilder();
            foreach (byte b in hashData)
            {
                counterHash.Append(b.ToString("X2"));
            }

            return counterHash.ToString();
        }

        private bool CheckCounterHashExistsInRegistry(string countersHash)
        {
            using (RegistryKey regKey = Registry.LocalMachine.CreateSubKey(CounterHashRegistryKey))
            {
                string registryValue = (string)regKey.GetValue(CounterRegistryName);

                return registryValue == null ? false : registryValue.Equals(countersHash);
            }
        }

        private void WriteCounterHashToRegistry(string countersHash)
        {
            using (RegistryKey regKey = Registry.LocalMachine.CreateSubKey(CounterHashRegistryKey))
            {
                regKey.SetValue(CounterRegistryName, countersHash);
            }

            LogMessage("Counter hash written to registry for " + CounterRegistryName);
        }

        private void DeleteCounterHashFromRegistry()
        {
            using (RegistryKey regKey = Registry.LocalMachine.CreateSubKey(CounterHashRegistryKey))
            {
                regKey.DeleteValue(CounterRegistryName);
            }

            LogMessage("Counter hash deleted from registry for " + CounterRegistryName);
        }

        private string CounterRegistryName
        {
            get
            {
                return this.GetType().AssemblyQualifiedName;
            }
        }

        public void LogMessage(String message)
        {
            String stampedMessage = String.Format("[{0:dd-MM-yyyy HH:mm:ss.fff}] {1}", DateTime.Now, message).
                Replace("\n", "\n                             ");

            Context.LogMessage(stampedMessage);
        }

        public void LogMessage(String message, params Object[] args)
        {
            String formattedMessage = String.Format(message, args);

            LogMessage(formattedMessage);
        }

    }

}

/*
NT Performance Counters

Declare your own class following like in the example:

    [XomPerformanceCounterCategoryAttr(
        "TestApp Counters", 
        "The counters for your nice test app",
        true  //If this is a Shared PerfCategory installed by more than one component
    )]
    public class TestAppCounters : XomPerformanceCounterCategory
    {
        [XomPerformanceCounterAttr(
            "Operations per second", 
            "Number of operations executed per second", 
             PerformanceCounterType.RateOfCountsPerSecond32)]
        public PerformanceCounter RatingsPerSecond;

        static public TestAppCounters Counters = new TestAppCounters();
    }

Then access the PerformanceCounter fields directly. E.g.:

    TestAppCounters.Counters.RatingsPerSecond.Increment();

For more information look for 'PerformanceCounter class' on MSDN. 

One more thing, if you're using counters then you will first have to install 
your assembly using InstallUtil.exe which is located in the .NET framework
directory: %WINDIR%\Microsoft.NET\Framework\vXXXX\InstallUtil.exe.

*/

using System;
using System.Collections;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Threading;
using System.Web;
using System.Collections.Generic;

using STF.common.config;
using STF.common.service;

namespace STF.common.mgmt
{
    // Useful little class to use with AverageTimer counters. Just instantiate
    // one at the begining of the request and increment the counter at the end
    // of the request using the TimeElapsed field.

    [ComVisible(false)]
    public class XomRequestTimeElapsed
    {
        // Static constructor.  Gets the system timer frequency.
        
        static XomRequestTimeElapsed()
        {
            QueryPerformanceFrequency(ref _freq); 
            
            _msFreq = _freq / 1000;
        }
        
        // Constructor. Gets the current time for reference.                

        public XomRequestTimeElapsed()
        {
            QueryPerformanceCounter(ref _started);
        }

        // Returns the time elapsed since the object was constructed.

        public long TimeElapsed 
        {
            get
            {
                long now = 0;
                QueryPerformanceCounter(ref now);

                return now - _started;
            }
        }
        
        public long SecondsElapsed
        {
            get
            {
                long now = 0;
                QueryPerformanceCounter(ref now);                

                return ((now - _started) / _freq);                
            }
        }
        
        public long MillisecondsElapsed
        {
            get
            {
                long now = 0;
                QueryPerformanceCounter(ref now);                

                return (long)((now - _started) / _msFreq); 
            }
        }

        // Win32 imports

        [SuppressMessage("Microsoft.Security", "CA2118:ReviewSuppressUnmanagedCodeSecurityUsage")]
        [DllImport("KERNEL32"), System.Security.SuppressUnmanagedCodeSecurityAttribute()]
        protected static extern int QueryPerformanceCounter(ref long time);

        [SuppressMessage("Microsoft.Security", "CA2118:ReviewSuppressUnmanagedCodeSecurityUsage")]
        [DllImport("KERNEL32"), System.Security.SuppressUnmanagedCodeSecurityAttribute()]
        protected static extern int QueryPerformanceFrequency(ref long freq);

        private long _started;
            // Time when object was instantiated.
            
        private static long _freq;
            // Nonchanging frequency of the high resolution system counter.    
            
        private static float _msFreq;
            // pre-calculated float divisor
    }

    // Performance Counter category attribute class used to define the name and 
    // the help text for that category.

    [ComVisible(false)]
    [AttributeUsage(AttributeTargets.Class)]
    public class XomPerformanceCounterCategoryAttr : System.Attribute
    {
        public XomPerformanceCounterCategoryAttr(string ctgName, string ctgHelp)
            : this(ctgName, ctgHelp, PerformanceCounterInstanceLifetime.Global , false)
        {
            // "Global" instance lifetime is the .Net default. The instances will be 
            // around forever, especially since this class doesn't support deleting 
            // instances (yet).  Your other choice is "Process", which means when the 
            // process dies, the instances go away.
        }

        public XomPerformanceCounterCategoryAttr(string ctgName, string ctgHelp, bool isCommon)
            : this(ctgName, ctgHelp, PerformanceCounterInstanceLifetime.Global , isCommon)
        {
            // "Global" instance lifetime is the .Net default. The instances will be 
            // around forever, especially since this class doesn't support deleting 
            // instances (yet).  Your other choice is "Process", which means when the 
            // process dies, the instances go away.
        }

        public XomPerformanceCounterCategoryAttr(string ctgName, string ctgHelp, PerformanceCounterInstanceLifetime ctrInstanceLifetime)
        : this (ctgName , ctgHelp, ctrInstanceLifetime, false)
        {
        }

        public XomPerformanceCounterCategoryAttr(string ctgName, string ctgHelp, PerformanceCounterInstanceLifetime ctrInstanceLifetime , bool isCommon)
        {
            _isShared = isCommon;
            _ctgName = ctgName;
            _ctgHelp = ctgHelp;
            _ctrInstanceLifetime = ctrInstanceLifetime;
        }

        public bool IsShared
        {
            get { return _isShared; }
        }

        public string CtgName
        {
            get 
            { 
                // DANGER!  DANGER!  WILLL ROBINSON!  DANGER!  DANGER!

                // do not change this without first consulting the ops
                // team which looks for performance counters with this
                // specific formula (most notably the  leading  "XBL")

                return "XBL " + _ctgName; 

                // DANGER!  DANGER!  WILLL ROBINSON!  DANGER!  DANGER!
            }
        }

        public string CtgHelp
        {
            get { return _ctgHelp; }
        }

        public PerformanceCounterInstanceLifetime CtrInstanceLifetime
        {
            get { return _ctrInstanceLifetime; }
        }

        private bool   _isShared;
        private string _ctgName;
        private string _ctgHelp;
        private PerformanceCounterInstanceLifetime _ctrInstanceLifetime;  // applies to all counters & all instances in this category
        
    }


    // Performance Counter category attribute class used to define the name and the help 
    // text for that category. Uses the ConfigAttribute friendly component name in 
    // addition to a caller-supplied suffix.

    [ComVisible(false)]
    [AttributeUsage(AttributeTargets.Class)]
    public class XomComponentPerformanceCounterCategoryAttr : XomPerformanceCounterCategoryAttr
    {
        public XomComponentPerformanceCounterCategoryAttr(string ctgSuffix, string ctgHelp)
            : base(
                ConfigAttribute.GetFriendlyComponent() + " - " + ctgSuffix, 
                ConfigAttribute.GetComponent() + ": " + ctgHelp, 
                PerformanceCounterInstanceLifetime.Global, 
                false)
        {
        }
    }

    
    // Performance counter attribute class used to define the name, help text
    // and counter type.

    [ComVisible(false)]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
    public class XomPerformanceCounterAttr : System.Attribute
    {
        public XomPerformanceCounterAttr(string ctrName, string ctrHelp, PerformanceCounterType ctrType)
        {
            _ctrName = ctrName;
            _ctrHelp = ctrHelp;
            _ctrType = ctrType;
        }

        public string _ctrName;
        public string _ctrHelp;
        public PerformanceCounterType _ctrType;

        public bool Equals(XomPerformanceCounterAttr anotherInstance )
        {
            if (anotherInstance._ctrName != this._ctrName)
            {
                return false;
            }
            else if (anotherInstance._ctrHelp != this._ctrHelp)
            {
                return false;
            }
            else if (anotherInstance._ctrType != this._ctrType)
            {
                return false;
            }
            else
            {
                return true;
            }
        }
    }
    
    // Performance counter category class. Declare one of this for each counter
    // category that your application needs. Declare counters of the type 
    // PerformanceCounter inside it.

    [ComVisible(false)]
    public class XomPerformanceCounterCategory
    {
        public const string DEFAULT_INSTANCE = "_Total_";

        [ThreadStaticAttribute]
        private static string _categoryInstanceName;

        // Gets the instance name associated with the current thread, or the default instance
        // if none is specified.
        
        private static string GetInstanceName() {
            return _categoryInstanceName ?? XomPerformanceCounterCategory.DEFAULT_INSTANCE;
        }

        private static void SetInstanceName(string instance) {
            _categoryInstanceName = instance;
        }
        
        public XomPerformanceCounterCategory() : this(false)
        {
        }
        public XomPerformanceCounterCategory(bool fInitToZero)
        {
            // Extract the name and the instanceLifeTime text from the class's custom attribute. 
            XomPerformanceCounterCategoryAttr catAttr = XomPerformanceCounterInstall.GetCategoryAttribute(GetType());

            string categoryName = catAttr.CtgName;
            string categoryHelp = catAttr.CtgHelp;

            _categoryName = categoryName;
            _instanceLifetime = catAttr.CtrInstanceLifetime;

            InitializeCategory(GetInstanceName(), fInitToZero);
        }
        
        // You can use this method to create/access other instances. The first
        // time you access the instance will create it. Since the method returns
        // an XomPerformanceCounterCategory object  you will have to cast it
        // to your own class before accessing its counters. One practical way of
        // doing it is to declare your own [] operator. Hmmm, maybe we should 
        // have a method that destroys an instance, huh?

        public XomPerformanceCounterCategory GetInstance(string instanceName)
        {
            XomPerformanceCounterCategory instance;
            
            // access to instance list must be protected against writes.
            
            _lockInstances.AcquireReaderLock(-1);

            try
            {
                // search for instance
            
                instance = (XomPerformanceCounterCategory) _instances[instanceName];

                if(instance == null)
                {
                    try {
                        // object instance will be actived with, the 
                        // XomPerformanceCounterCategory::ctor will catch the 
                        // correct counter instance names to initialize with
                        SetInstanceName(instanceName);
                        instance = (XomPerformanceCounterCategory)Activator.CreateInstance(GetType());
                    }
                    finally {
                        SetInstanceName(null);
                    }

                    // We need write access to the instance list to add this new
                    // instance
                    
                    LockCookie lockCookie = _lockInstances.UpgradeToWriterLock(-1);

                    try
                    {
                        // Now that we are inside, make sure that no other thread
                        // added the instance before us.

                        if(_instances[instanceName] == null)
                        {
                            // Add instance to instance list
                            
                            _instances[instanceName] = instance;
                        }
                        else
                        {
                            // Some other thread got here first. Well, let's use
                            // the object that is already there, then.
                            
                            instance = (XomPerformanceCounterCategory) _instances[instanceName];
                        }
                    }
                    finally
                    {
                        _lockInstances.DowngradeFromWriterLock(ref lockCookie);
                    }
                }
            }
            finally
            {
                _lockInstances.ReleaseReaderLock();
            }

            return instance;
        }

        #region Force Init Perf Counters

        // The goal of this static method is to force the initialization of all
        // perfctrs category objects in the assembly, as opposed to the usual
        // managed code behavior of initializing on demand. This method should 
        // be called upon the initialization of the assembly. In the case of 
        // ASP.NET, when the assembly is loaded by IIS.

        public static void InitPerfCtrs()
        {
            Assembly assembly = Config.Assembly;
            InitPerfCtrs(assembly);

            foreach (AssemblyName assemblyName in assembly.GetReferencedAssemblies()) {
                try {
                    assembly = Assembly.Load(assemblyName);
                    InitPerfCtrs(assembly);
                }
                catch (FileNotFoundException) {
                    // ignore
                }
            }
        }    

        public static void InitPerfCtrs(Assembly asm)
        {
            try
            {
                FieldInfo[] fields = GetAssemblyPerfCounters(asm);
                
                for (int i = 0; i < fields.Length; i++)
                {
                    fields[i].GetValue(null);
                }
            }
            catch (Exception e)
            {
                Xom.NtEvent(XEvent.Id.COMMON_CONFIG_264, e,
                    "Failed to initialize the performance counter categories in this "+
                    "application. This is the initial attempt and will be ignored. " + 
                    "However, problems may occur when the counters get used. " +
                    "Attached to this event should be the reason why it failed. " +
                    "If you cannot figure it out, write down the description and " +
                    "contact dev. After correcting the problem, recycling the service " +
                    "is probably a good idea."
                );
            }
        }

        

        // Same thing as InitPerfCtrs(), but initalizes a specific instance 
        public static void InitInstPerfCtrs(string instance)
        {
            InitInstPerfCtrs(Config.Assembly, instance);
        }
        public static void InitInstPerfCtrs(Assembly asm, string instance)
        {
        
            try
            {
                FieldInfo[] fields = GetAssemblyPerfCounters(asm);
                
                for (int i = 0; i < fields.Length; i++)
                {
                    // make sure the default instance is initalized
                    ((XomPerformanceCounterCategory)fields[i].GetValue(null)).GetInstance(DEFAULT_INSTANCE);
                    // as well as the requested instance
                    ((XomPerformanceCounterCategory)fields[i].GetValue(null)).GetInstance(instance);
                }    
            }
            catch(Exception e)
            {
                Xom.NtEvent(XEvent.Id.COMMON_CONFIG_265, e,
                    "Failed to initialize the performance counter categories in this "+
                    "application. This is the initial attempt and will be ignored. " + 
                    "However, problems may occur when the counters get used. " +
                    "Attached to this event should be the reason why it failed. " +
                    "If you cannot figure it out, write down the description and " +
                    "contact dev. After correcting the problem, recycling the service " +
                    "is probably a good idea."
                );
            }
        }

        private static FieldInfo[] GetAssemblyPerfCounters(Assembly asm)
        {

            FieldInfo[] fields;
            
            // check for field info in http cache.
            // this is useful as this cache automatically cleans up items that may not be
            // referenced often (like this) if/when necessary.
            //
            if (HttpContext.Current != null)
            {
                fields = (FieldInfo[])HttpContext.Current.Cache[asm.FullName + ":PerfCounterFields"];
                if (fields != null)
                {
                    return fields;
                }
            }
            
            // nothing found in the cache, so build the list
            //
            Type[] allTypes = asm.GetTypes();
            ArrayList fieldList = new ArrayList();
            
            foreach( Type t in allTypes )
            {
                if(XomPerformanceCounterInstall.IsValidPerformanceCounterCategory(t))
                {
                    // Query all the static/public fields from this class.
                    fields = t.GetFields(BindingFlags.Static | BindingFlags.Public);
    
                    foreach(FieldInfo field in fields)
                    {
                        // If the field has the same type as the class itself,
                        // then that's what we're looking for.
                        if( field.MemberType == MemberTypes.Field &&
                            field.ReflectedType == t)
                        {
                            fieldList.Add(field);
                        }
                    }
                }
            }
            
            fields = new FieldInfo[fieldList.Count];
            fieldList.CopyTo(fields, 0);
            
            
            if (HttpContext.Current != null)
            {
                HttpContext.Current.Cache[asm.FullName + ":PerfCounterFields"] = fields;
            }
            
            return fields;
        }

        #endregion Force Init Perf Counters

        // Verifies that a field is a valid perform counter field.
        // Validity requires that is the right type, and has the required attribute
        
        private bool IsValidPerformanceCounterField(FieldInfo field) {
            return 
                field.FieldType == typeof(PerformanceCounter) &&
                Attribute.IsDefined(field, typeof(XomPerformanceCounterAttr), false);
        }

        // Get the attribute from a performance counter field, it is assumed that
        // the field is valid
        
        private XomPerformanceCounterAttr GetPerformanceCounterAttr(FieldInfo field) {
            return field.GetCustomAttributes(
                typeof(XomPerformanceCounterAttr), 
                false)[0] as XomPerformanceCounterAttr;
        }

        // Enumerate all fields that are valid performance counter fields for this
        // class
        
        private FieldInfo[] EnumerateValidPerformanceCounterFields() {
            FieldInfo[]     fields;
            List<FieldInfo> validFields;

            fields      = GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            validFields = new List<FieldInfo>(fields.Length);
            
            for (int c=0; c<fields.Length; c++) {
                if (IsValidPerformanceCounterField(fields[c]))
                    validFields.Add(fields[c]);
            }

            return validFields.ToArray();
        }
        
        // Loads all the performance counters for the valid performance counter fields
        
        private void InitializeCategory(string instanceName, bool fInitToZero) 
        {
            foreach (FieldInfo field in EnumerateValidPerformanceCounterFields()) {
                XomPerformanceCounterAttr attr = GetPerformanceCounterAttr(field);

                PerformanceCounter counter;

                counter = CreateCounter(
                    attr._ctrName,
                    instanceName);

                if (fInitToZero)
                {
                    counter.RawValue = 0;
                }

                field.SetValue(this, counter);
            }
        }

        // Creates a new performance counter object

        private PerformanceCounter CreateCounter(string counterName, string instanceName) {
            PerformanceCounter counter;
            long raw;

            try {
                counter = new PerformanceCounter();
                counter.CategoryName     = _categoryName;
                counter.CounterName      = counterName;
                counter.InstanceName     = instanceName;
                counter.ReadOnly         = false;
                counter.InstanceLifetime = _instanceLifetime;
                
                //force initialization of the counter
                raw = counter.RawValue;

                return counter;
            }
            catch (Exception e) {
                Xom.NtEvent(XEvent.Id.PERFORMANCE_COUNTERS_0, e, 
                    "Failed to create the performance counter '{0}' in category '{1}' " +
                    "for instance '{2}'. " +
                    "This may be due to an improper installation of the component, if so running " +
                    "installutil.exe against against this component may fix the issue.",
                    counterName, _categoryName, instanceName
                );

                throw;
            }
        }

        private string _categoryName = null; 
            // Name of the performance counter category

        private Hashtable _instances = new Hashtable();
            // Hash table to store the instance objects
            
        private ReaderWriterLock _lockInstances = new ReaderWriterLock();
            // Sync access to the _instances

        private PerformanceCounterInstanceLifetime _instanceLifetime = PerformanceCounterInstanceLifetime.Global;
            // How long do counter instances in this cateogory live?
            
    }
}


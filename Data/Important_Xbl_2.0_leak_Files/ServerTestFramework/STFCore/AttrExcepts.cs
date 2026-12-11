using System;
using System.Net;

namespace ServerTestFramework
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple=false, Inherited=false)]
    public class DescriptionAttribute : Attribute
    {
        protected string desc;
        public string Desc
        {
            get {return desc;}
        }

        public DescriptionAttribute(string desc)
        {
            this.desc = desc;
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple=false, Inherited=true)]
    public class TestCaseAttribute : Attribute
    {
        public TestCaseAttribute()
        {
        }
        public TestCaseAttribute(int bugID)
        {
            BugID = bugID;
        }
        public TestCaseAttribute(System.Type expectedException)
        {
            ExpectedException = expectedException;
        }
        public TestCaseAttribute(System.Type expectedException, int bugID)
        {
            ExpectedException = expectedException;
            BugID = bugID;
        }
        public TestCaseAttribute (System.Type expectedException, int bugID, string bugDB)
        {
            ExpectedException = expectedException;
            BugID = bugID;
            BugDatabase = bugDB;
        }

        public int BugID = 0;
        public string BugDatabase = null;
        public System.Type ExpectedException = null;
        public int Timeout = System.Threading.Timeout.Infinite;
    }

    /// <summary>
    /// marks a function as a setup method.  These methods are executed
    /// just before a set of tests are run.
    /// </summary> 
    [AttributeUsage(AttributeTargets.Method)]
    public class TestGroupSetupAttribute : Attribute
    {
    }

    /// <summary>
    /// marks a function as an tear-down method.  These methods are executed
    /// just after a set of tests are run.
    /// </summary> 
    [AttributeUsage(AttributeTargets.Method)]
    public class TestGroupTearDownAttribute : Attribute
    {
    }

    /// <summary>
    /// Indicates that the node contains a group of other nodes, and is not a test by itself.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple=false, Inherited=true)]
    public class TestGroupAttribute : Attribute
    {
    }

    /// <summary>
    /// Indicates that a test is to be used for stress.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class|AttributeTargets.Method, AllowMultiple=false, Inherited=true)]
    public class StressTestAttribute : Attribute
    {
        public float TargetTPS = 0;
        public float Priority = 0;

        public StressTestAttribute()
        {
        }

        public StressTestAttribute(float priority)
        {
            this.Priority = priority;
        }

        public StressTestAttribute(float priority, float tps)
        {
            this.Priority = priority;
            this.TargetTPS = tps;
        }
    }

    /// <summary>
    /// Indicates that when running a stress test, that each run should occur on a unique instance of the node.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class|AttributeTargets.Method, AllowMultiple=false, Inherited=true)]
    public class StressInstantiateAttribute : Attribute
    {
    }

    /// <summary>
    /// This feature should be used to temporarily not run a TestCase or TestGroup. 
    /// This is a better mechanism than commenting out the testCase/testGroup,
    /// since the tests will be compiled with the rest of the code and there is an 
    /// indication at run time that a test is not being run. This insures that tests will not be forgotten.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class|AttributeTargets.Method, AllowMultiple=false, Inherited=false)]
    public class IgnoreAttribute : Attribute
    {
        public IgnoreAttribute()
        {
        }

        public IgnoreAttribute(string desc)
        {
        }
    }

    /// <summary>
    /// A generic marker than can be placed on a test or group.  This can be used for filtering or reporting.
    /// A tag string may be of the following forms:
    ///    NameOfTag
    ///    NameOfTag=value
    ///    NameOfTag=value0, value1, etc
    /// </summary>
    [AttributeUsage(AttributeTargets.Class|AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
    public class TestTagAttribute: Attribute
    {
        public string Tag;
        public string []Values;

        //tag with comma separated value(s) as a parameter
        public TestTagAttribute(string tag, string values)
        {
            Init(tag, values);
        }

        //tag with no parameters or tag followed by = then comma separated value(s)
        public TestTagAttribute(string tag)
        {
            if (!tag.Contains("=")) //simple form without values
            {
                Init(tag, new string[0]);
            }
            else //has one or more values
            {
                //split it into the tag and value halves
                string []parts=tag.Split(new char[]{'='});
                if (parts.Length>2)
                {
                    CoreGlobal.RO.Warn("Invalid TestTagAttribute string, portions beyond the second = will be ignored: "+tag);
                }

                Init(parts[0], parts[1]);
            }
        }

        //tag with a single value, using ToString on an object
        public TestTagAttribute(string tag, object value)
        {
            Init(tag, value.ToString().Replace(",",""));
        }

        //tag with a set of values using ToString on each object
        public TestTagAttribute(string tag, System.Collections.IList values)
        {
            string []stringValues=new string[values.Count];
            for (int i=0; i<values.Count; ++i)
            {
                stringValues[i]=values[i].ToString();
            }

            Init(tag, stringValues);
        }

        //parses comma separated string form
        private void Init(string tag, string values)
        {
            if (values==null)
            {
                Init(tag, new string[0]);
            }
            else
            {
                string []valuesParts=values.Split(new char[]{','});
                Init(tag, valuesParts);
            }
        }

        //stores values into this instance
        private void Init(string tag, string []values)
        {
            Tag=tag.Trim();

            System.Collections.Generic.List<string> valueList=new System.Collections.Generic.List<string>();
            foreach (string v in values)
            {
                string valTrimmed=v.Trim();
                if (valTrimmed.Length>0)
                {
                    valueList.Add(valTrimmed);
                }
            }

            Values=valueList.ToArray();
        }
    }

    /// <summary>
    /// On a test case, tests with the same AsyncGroup value can run at the same time.  On a group this sets the default AsyncGroup value for all tests in that group.
    /// Test groups with the same AsyncSet value can be run at the same time. (AsyncSet has no meaning for a test case)
    /// A value of 0 means don't run async.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited=false, AllowMultiple=false)]
    public class AsyncGroupAttribute: Attribute
    {
        //parallel groups
        protected int childrenAsyncGroup=-1;
        public int ChildrenAsyncGroup { get {return childrenAsyncGroup;} }

        //parallel test cases within a group
        protected int asyncGroup;
        public int AsyncGroup { get {return asyncGroup;} }

        protected bool _applyToAllDescendents = false;
        public bool ApplyToAllDescendents { get { return _applyToAllDescendents; } }

        //
        public AsyncGroupAttribute(int group)
        {
            asyncGroup=group;
        }
        public AsyncGroupAttribute(int children, int group)
        {
            asyncGroup=group;
            childrenAsyncGroup=children;
        }
        public AsyncGroupAttribute (int children, int group, bool applyToAllDescendents)
        {
            asyncGroup = group;
            childrenAsyncGroup = children;
            _applyToAllDescendents = applyToAllDescendents;
        }
    };

    /// <summary>
    /// Attribute for a test group for how many threads within the group are allowed to run at the same time.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class|AttributeTargets.Method, Inherited=false, AllowMultiple=false)]
    public class AsyncThreadCountAttribute: Attribute
    {
        protected uint threadCount;
        public uint ThreadCount { get {return threadCount;} }

        public AsyncThreadCountAttribute(uint tcount)
        {
            threadCount=tcount;
        }
    };

    /// <summary>
    /// Attribute for a test group.  Controls the delay (in ms) between thread creations for tests within the group.
    /// This can be useful for preventing a ton of tests from slamming the network system at the exact same moment.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class|AttributeTargets.Method, Inherited=false, AllowMultiple=false)]
    public class AsyncThreadDelayAttribute: Attribute
    {
        protected uint threadDelay;
        public uint ThreadDelay { get {return threadDelay;} }

        public AsyncThreadDelayAttribute(uint tdelay)
        {
            threadDelay=tdelay;
        }
    };

    /// <summary>
    /// Attribute for groups and cases.  This specifies that the test case should never be automatically retried if it fails.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class|AttributeTargets.Method, Inherited=true, AllowMultiple=false)]
    public class DoNotRetryAttribute: Attribute
    {
    };

    /// <summary>
    /// Attribute for groups and cases.  Each instance of CompoundTestBase class that use this will cause multiple instances of TestBase's to be created.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited=false, AllowMultiple=true)]
    public class CompoundCaseAttribute: Attribute
    {
        public string Name;
        public object []Values;
        public int BugID=-1; //override the root test's bug id for a specific instance
        public string BugDatabase = null;
        public int Timeout = System.Threading.Timeout.Infinite;
        public string Tags=""; //Use the following form: "Tag0=Value0;Tag1=Value1,Value2"

        public CompoundCaseAttribute(string name, params object []values)
        {
            Name=name;
            Values = values ?? new object[1] { null };

            try
            {
                // try to treat the name as a format string that gets applied to the input objects
                Name = string.Format(Name, Values);
            }
            catch (FormatException fe)
            {
                // failure should leave the name un-formatted
                CoreGlobal.RO.Warn("Formatting exception encountered on name \"" + Name + "\", defaulting to name as provided: " + fe.ToString());
            }
            catch (ArgumentNullException ane)
            {
                // failure should leave the name un-formatted
                CoreGlobal.RO.Warn("Formatting exception encountered on name \"" + Name + "\", defaulting to name as provided: " + ane.ToString());
            }
        }

        private byte _parsed = 0;
        private double _val;

        internal bool IsNumber
        {
            get
            {
                if (_parsed == 0) { ParseName(); }
                return (_parsed == 1);
            }
        }

        internal double Number
        {
            get
            {
                if (_parsed == 0) { ParseName(); }
                return _val;
            }
        }

        private void ParseName ()
        {
            if (Name == null)
            {
                _parsed = 2;
                return;
            }
            _parsed = (byte)(double.TryParse(Name, out _val) ? 1 : 2);
        }
    };

    /// <summary>
    /// Marks a functional test as not being able to run until a specific other test has run.
    /// The string may be either of:
    /// - The fully-qualified name of a leaf node or the name of a sibling.
    /// - The non-qualified name of a sibling node (does not have to be a leaf).
    /// </summary>
    [AttributeUsage(AttributeTargets.Class|AttributeTargets.Method, Inherited=false, AllowMultiple=true)]
    public class RunDependencyAttribute: Attribute
    {
        public string Dependency;

        public RunDependencyAttribute(string depends)
        {
            Dependency=depends;
        }
    };

    /// <summary>
    /// Indicates that the node is a test group, and that all direct sub-nodes must all be either enabled or disabled.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple=false, Inherited=false)]
    public class AtomicBranchAttribute: Attribute
    {
    }

    /// <summary>
    /// This attribute can be placed on the assembly to declare a single group node that is to become the root of the assembly's tree.
    /// </summary>
    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple=false)]
    public class RootNodeAttribute: Attribute
    {
        public Type RootType;
        public RootNodeAttribute(Type typeOfRootNode)
        {
            RootType=typeOfRootNode;
        }
    }

    //
    public class UnexpectedTestResultException : Exception
    {
        public UnexpectedTestResultException() : base() {}
        public UnexpectedTestResultException(string message) : base(message) {}
        public UnexpectedTestResultException(string message, Exception inner) : base(message, inner) {}
    }

    /// <summary>
    /// Custom Excption class to convey excpetions at the test suite load and run states.
    /// Deprecated.
    /// </summary>
    public class TestSuiteException : Exception
    {
        public TestSuiteException( string message) : base(message) {}
        public TestSuiteException( string message, Exception inner) : base(message, inner) {}
    }

    /// <summary>
    /// Custom Exception class to carry and identify failures with an Http Status code
    /// </summary>
    public class HttpStatusCodeException : Exception
    {
        public HttpStatusCode StatusCode; 
        public HttpStatusCodeException( HttpStatusCode code ) : base() { StatusCode = code; }
        public HttpStatusCodeException( HttpStatusCode code, string message) : base(message) { StatusCode = code; }
        public HttpStatusCodeException( HttpStatusCode code, string message, Exception inner) : base(message, inner) { StatusCode = code; }
    }

    /// <summary>
    /// Custom Exception class to identify time out failures
    /// </summary>
    public class TimeOutException : Exception
    {
        public ushort WaitSec; 
        public TimeOutException( ushort waitSec ) : base() { WaitSec = waitSec; }
        public TimeOutException( ushort waitSec, string message) : base(message) { WaitSec = waitSec; }
        public TimeOutException( ushort waitSec, string message, Exception inner) : base(message, inner) { WaitSec = waitSec; }
    }

    /// <summary>
    /// Custom Excption class to carry and identify failures matching a named value.
    /// </summary>
    public class ExpectedValueCheckException : Exception
    {
        public ExpectedValueCheckException(String msg) : base(msg) { }
        public ExpectedValueCheckException(String name, Object expected, Object got)
            : base(String.Format("{0}. Expected: {1}, Got: {2}", name, expected ?? "null", got ?? "null")) { }
    }

    /// <summary>
    /// Custom Excption class to carry and identify failures matching a named value.
    /// </summary>
    public class ExpectedNotValueCheckException : ExpectedValueCheckException
    {
        public ExpectedNotValueCheckException(String msg) : base(msg) { }
        public ExpectedNotValueCheckException(String name, Object expected, Object got)
            : base(String.Format("{0}. Did not expect: {1}, Got: {2}", name, expected ?? "null", got ?? "null")) { }
    }

    /// <summary>
    /// Generic exception wrapper, allows parameters in the message string. Think of it as
    /// an Exception++.
    /// Deprecated.
    /// </summary>
    public class StfException : Exception
    {
        public StfException(string message) : base(message)
        {

            if (CoreGlobal.RO != null)
            {
                CoreGlobal.RO.Warn("StfException is deprecated.");
                CoreGlobal.RO.Error(message);
            }
        }
        public StfException(string format, params object[] args) : base(String.Format(format, args))
        {
            if (CoreGlobal.RO != null)
            {
                CoreGlobal.RO.Warn("StfException is deprecated.");
                CoreGlobal.RO.Error(format, args);
            }
        }
    }

    /// <summary> If this exception is thrown by a test then the test will be counted as having not been run at all, rather than failed. </summary>
    public class DidNotExecuteException: Exception
    {
        public DidNotExecuteException(string message): base(message) {}
        public DidNotExecuteException(string message, Exception inner): base(message, inner) {}
    }

    /// <summary>
    /// This exception should be thrown when a test encounters conditions that indicate a known bug.
    /// </summary>
    public class KnownBugException : Exception
    {
        /// <summary>The default message format string.</summary>
        private const string DefaultMessageFormat = "A known bug was identified [{0} {1}]";

        /// <summary>The string to use if the bug database is null.</summary>
        private const string EmptyBugDatabase = "<Unknown>";

        /// <summary>
        /// Gets the default message for a KnownBugException.
        /// </summary>
        protected static string GetDefaultMessage (int bugID, string bugDatabase)
        {
            return string.Format(DefaultMessageFormat, bugDatabase ?? EmptyBugDatabase, bugID);
        }

        /// <summary>The bug identifier; ex the PS bug number.</summary>
        public int BugID
        {
            get;
            set;
        }

        /// <summary>The bug database name; ex the PS database.</summary>
        public string BugDatabase
        {
            get;
            set;
        }

        /// <summary>
        /// Creates a KnownBugException from a bug id and database.
        /// </summary>
        public KnownBugException (int bugID, string bugDatabase)
            : this(bugID, bugDatabase, GetDefaultMessage(bugID, bugDatabase), null) { }

        /// <summary>
        /// Creates a KnownBugException from a bug id and database, with a custom message.
        /// </summary>
        public KnownBugException (int bugID, string bugDatabase, string message)
            : this(bugID, bugDatabase, message, null) { }

        /// <summary>
        /// Creates a KnownBugException from a bug id and database, with an inner exception.
        /// </summary>
        public KnownBugException (int bugID, string bugDatabase, Exception innerException)
            : this(bugID, bugDatabase, GetDefaultMessage(bugID, bugDatabase), innerException) { }

        /// <summary>
        /// Creates a KnownBugException from a bug id and database, with a custom message and inner exception.
        /// </summary>
        public KnownBugException (int bugID, string bugDatabase, string message, Exception innerException)
            : base(message, innerException)
        {
            BugID = bugID;
            BugDatabase = bugDatabase;
        }
    }
}

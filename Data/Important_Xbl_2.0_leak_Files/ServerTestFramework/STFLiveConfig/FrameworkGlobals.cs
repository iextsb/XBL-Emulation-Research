using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Xml;
using System.Net;
using ServerTestFramework.LiveService;
using ServerTestFramework.Database;
using ServerTestFramework.Utilities;
using ServerTestFramework.Runner;  // for StfXmlDoc
using Microsoft.Win32;
using xonline.common.config;
using xonline.common.sql.webstore;

namespace ServerTestFramework
{
    /// <summary>
    /// Provides various statics for the entire framework.
    /// </summary>
    public class Global : InfiniteLifetimeMarshalByRefObject
    {
        public static Global Singleton = new Global();

        static Global()
        {
            CoreGlobal.RegisterInitializationCallback(STFLiveConfigInitialize);
        }

        //this exists only to force the static constructor to run
        public static void ForceConstruct()
        {
        }

        /// Instruction for adding new members to Global:
        /// (this is old... is it still relevant?)
        /// Members should inherit from InfiniteLifetimeMarshalByRefObject so they can be accessed across app domain.
        /// Fields should be and public. And Avoid static fields. Declare a static property to return its value
        /// from the singleton. If you must use MBV values, make sure they're copied into new app domains (see 
        /// RemoteTestSuiteLoader).

        // Settings parsed from stf.xml
        //
        public IPAddress _SGIPMatchAddr = IPAddress.Any;
        public List<EnvironmentSetting> _EnvironmentList = null;   // list of all environments
        private EnvironmentSetting _CurrentEnvironment = null;  // current active environment
        public Hashtable _UserSetHash;
        private Dictionary<string, string> passportLoginUrls = new Dictionary<string, string>();
        public bool _UseMusicNetEmulator = false;    // emulator settings
        public EmulatorFlags emulatorFlags = EmulatorFlags.None;

        //
        private XConfig _XEnv;
        private string _XEnvResetEnv=null; //environment XEnv was last reset with
        public volatile Report _RO;
        private System.Threading.ManualResetEvent environmentResetBlocker=new System.Threading.ManualResetEvent(false);
        private static bool reloadSuitesOnEnvironmentChange=false;

        // when creating new passport this domain is used. WLID may change the reserved domains,
        // so try to isolate the domain to a single place
        public const string PassportMemberDomain = "@xbltest.com";

        //these events are triggered when the environment is about to be changed and after it has been successfully changed
        public event EnvironmentChangedDelegate EnvironmentChangedBeginEvent;
        public event EnvironmentChangedDelegate EnvironmentChangedSuccessEvent;
        public delegate void EnvironmentChangedDelegate(string newEnvironmentName);

        //locks
        private static object _XEnvResetLock=new object();
        private static object _ROInitLock=new object();

        //
        public static StfXmlDoc Config
        {
            get { return CoreGlobal.Config; }
            set { CoreGlobal.Config=value; }
        }

        public static string DefaultConfigFile
        {
            get{ return CoreGlobal.DefaultConfigFile; }
            set { CoreGlobal.DefaultConfigFile = value; }
        }

        public static IPAddress SGIPMatchAddr
        {
            get { return Singleton._SGIPMatchAddr; }
            set { Singleton._SGIPMatchAddr = value; }
        }

        public static List<EnvironmentSetting> EnvironmentList
        {
            get { return Singleton._EnvironmentList; }
            set { Singleton._EnvironmentList = value; }
        }

        public static EnvironmentSetting CurrentEnvironment
        {
            get { return Singleton._CurrentEnvironment; }
            set //This accessor must be fast to run, and shouldn't cause any network connections or delays.  You cannot assume the value set here is accessible.
            {
                Singleton._CurrentEnvironment = value;
                xonline.common.config.Config.NpdbServer = value.NpdbIp;
                UpdateWebstoreSite();
                System.Environment.SetEnvironmentVariable("XBL_CONFIG_SERVER", value.NpdbIp);
                System.Environment.SetEnvironmentVariable("XBL_CONFIG_DATABASE", value.NpdbName);
            }
        }

        public static Report RO
        {
            get 
            {
                //lazy-init it if needed
                if (Singleton._RO == null)
                {
                    lock (_ROInitLock)
                    {
                        if (Singleton._RO == null)
                        {
                            Singleton._RO = new Report("Log");
                        }
                    }
                }
                //
                return Singleton._RO;
            }
            set { Singleton._RO = value; }
        }

        //returns true if we are running from an environment with internal (npdb/uodb/etc) access
        public static bool IsEnvironmentInternal
        {
            get
            {
                bool missingNpdb = (Global.CurrentEnvironment == null || Global.CurrentEnvironment.NpdbIp==null || Global.CurrentEnvironment.NpdbIp.Length==0);
                return !missingNpdb;
            }
        }

        //access the environment config
        public static XConfig XEnv
        {
            get
            {
                lock (_XEnvResetLock)
                {
                    if (Singleton._XEnvResetEnv==null || Singleton._XEnvResetEnv!=Singleton._CurrentEnvironment.Environment)
                    {
                        ResetEnvironment();
                    }
                }
                return Singleton._XEnv;
            }
            set
            {
                lock (_XEnvResetLock)
                {
                    Singleton._XEnv = value;
                    Singleton._XEnvResetEnv=null;
                }
            }
        }

        // Holds BulkUserSet objects
        public static Hashtable UserSetHash
        {
            get { return Singleton._UserSetHash; }
            set { Singleton._UserSetHash = value; }
        }

        public static string PassportLoginUrl
        {
            get 
            { 
                string ret;
                if(Singleton.passportLoginUrls.TryGetValue(CurrentEnvironment.Environment, out ret))
                {
                    return ret;
                }
                else
                {
                    Global.RO.Warn("Unable to find passportloginurl for [" + CurrentEnvironment.Environment + "] in stf.xml");
                    return String.Empty;
                }
            }
        }

        public static EmulatorFlags EmulatorFlags
        {
            get
            {
                return Singleton.emulatorFlags;
            }
        }

        // emulator settings
        public static bool UseMusicNetEmulator
        {
            get { return Singleton._UseMusicNetEmulator; }
            set { Singleton._UseMusicNetEmulator = value; }
        }

        public static void ResetEnvironment ()
        {
            ResetEnvironment(false);
        }

        // Resets environment settings (based on CurrentEnvironment)
        public static void ResetEnvironment(bool force)
        {
            Singleton.environmentResetBlocker.Reset(); //block threads until environment is ready

            try
            {
                if (!force)
                {
                    //if environment hasn't changed, don't reset.
                    if ((Singleton._XEnvResetEnv != null && Singleton._XEnvResetEnv == Singleton._CurrentEnvironment.Environment) ||
                        (Singleton._XEnvResetEnv == "None" && !IsEnvironmentInternal))
                    {
                        return;
                    }
                }

                if (Global.CurrentEnvironment==null || Global.CurrentEnvironment.Environment==null || Global.CurrentEnvironment.Environment.Length==0)
                {
                    Global.RO.Info("Ressetting to no environment.");
                    Singleton._XEnvResetEnv="None";
                }
                else
                {
                    Global.RO.Info("Resetting environment to "+Global.CurrentEnvironment.Environment+"...");
                    Singleton._XEnvResetEnv=Singleton._CurrentEnvironment.Environment;
                }

                //trigger the change begin event
                try
                {
                    if (Singleton.EnvironmentChangedBeginEvent!=null)
                    {
                        Singleton.EnvironmentChangedBeginEvent(Singleton._CurrentEnvironment.Environment);
                    }
                }
                catch (Exception e)
                {
                    Global.RO.Error("Exception calling event for resetting environment: "+e);
                }

                //We don't want any failure here to totally bring stf down, so do it carefully 1 piece at a time.
                try
                {
                    XEnv.InitializeTestServer();
                }
                catch (Exception e)
                {
                    Global.RO.Warn("XEnv.InitializeTestServer failed. Exception:\n" + e.Message + "\n" + e.StackTrace);
                }

                try
                {
                    XEnv.Initialize(Config);
                }
                catch (Exception e)
                {
                    Global.RO.Fatal("Error in XEnv Initialize. EXception:\n" + e.Message + "\n" + e.StackTrace);
                }

                //
                UpdateWebstoreSite();

                //trigger the changed success event
                try
                {
                    if (Singleton.EnvironmentChangedSuccessEvent!=null)
                    {
                        Singleton.EnvironmentChangedSuccessEvent(Singleton._CurrentEnvironment.Environment);
                    }
                }
                catch (Exception e)
                {
                    Global.RO.Error("Exception calling event after a successful environment reset: "+e);
                }
            }
            finally
            {
                Singleton.environmentResetBlocker.Set(); //unblock all waiting threads
            }
        }

        // Updates the webstore sitename to match the currently set environment.
        public static void UpdateWebstoreSite()
        {
            if (Global.CurrentEnvironment==null || Global.CurrentEnvironment.WebstoreSiteOverride==null || Global.CurrentEnvironment.WebstoreSiteOverride.Length==0)
                WSClient.SiteName="";
            else
                WSClient.SiteName=Global.CurrentEnvironment.WebstoreSiteOverride+"\\";
        }

        // Internal initialize after we have a valid xml document (Global.Config)
        private static void STFLiveConfigInitialize()
        {
             // Initialize static members (otherwise this is done when the assembly loads
            // and we have very little control over exceptions)
            //Certificates = new CertificateHash();
            XEnv = new XConfig();

            WSClient.SiteName="SiteNameNotSet"; //don't let them succeed against potentially the wrong environment

            // Load the IP that will be used to match the list of local IPs to see what to use
            // as the SG's IP
            XmlElement clientIpEl = (XmlElement)Config.SelectSingleNode("/stf/config/clientip");
            if(clientIpEl != null)
            {
                string strMatchAttr = clientIpEl.GetAttribute("match");
                if(strMatchAttr != null)
                    SGIPMatchAddr = IPAddress.Parse(strMatchAttr);
            }

            // BulkUserSet stuff -- can be specified in the XML file like such:
            //
            // <stf>
            //   <config>
            //         <bulkusers basepuid="0x900000021e39c" count="100000" prefix="bu" tag="xenon"/>
            //   </config>
            // </stf>
            //
            //  basepuid - base puid, in hex, of the userset
            //     count - number of users in userset
            //    prefix - the 2-letter user prefix, default from BulkUser.exe is "bu"
            //       tag - user-defined tag for identifying this userset. I'd recommend "xenon"
            //             for Xenon users, "xbox" for Xbox1 users, or something indicating which
            //             group this is. 
            //  You are allowed to have multiple <bulkuser> tags in the XML file. They are retrieved
            //  in code with the GetUserSet(tag) call - pass in the tag for the set you want.
            //
            XmlNodeList bulkusernodes = Config.GetElementsByTagName("bulkusers");
            if (bulkusernodes != null && bulkusernodes.Count > 0)
            {
                UserSetHash = new Hashtable(bulkusernodes.Count);
                for (int i = 0; i < bulkusernodes.Count; i++)
                {
                    XmlNode n = bulkusernodes.Item(i);
                    // Required
                    string basepuidstr = (n.Attributes["basepuid"] == null) ? null : n.Attributes["basepuid"].Value;
                    string countstr = (n.Attributes["count"] == null) ? null : n.Attributes["count"].Value;
                    if (basepuidstr == null || countstr == null)
                    {
                        RO.Warn("<bulkusers> tag format in XML config file is incorrect");
                    }

                    // Optional
                    string tagstr = (n.Attributes["tag"] == null) ? "" : n.Attributes["tag"].Value.ToLower();
                    string prefix = (n.Attributes["prefix"] == null) ? "bu" : n.Attributes["prefix"].Value;

                    // Create set of users
                    ulong basepuid_ulong = 0;
                    uint count_uint = 0;
                    BulkUserSetBase us = null;

                    try
                    {
                        basepuid_ulong = Convert.ToUInt64(basepuidstr, 16);
                        count_uint = uint.Parse(countstr);
                        us = new BulkUserSetBase(prefix, basepuid_ulong, count_uint);
                    }
                    catch (Exception e)
                    {
                        // just in case
                        us = null;
                        RO.Warn("INVALID: BulkUserSet[{0}]: prefix={1}, basepuid={2}, count={3}, tag={4}\n{5}", i, prefix, basepuidstr, countstr, tagstr, 
                            e.ToString());
                    }

                    if (us != null)
                    {
                        RO.Debug("BulkUserSet[{0}]: prefix={1}, basepuid=0x{2:X}, count={3}, tag={4}", i, us.Prefix, us.Base, us.Count, tagstr);

                        // Add to hash
                        UserSetHash[tagstr] = us;
                    }
                }
            }

            //
            // Parse ConfigEnv environment settings
            //
            XmlNodeList configenvNodes = Config.GetElementsByTagName("configenv");
            if (configenvNodes != null && configenvNodes.Count > 0)
            {
                EnvironmentList = new List<EnvironmentSetting>(configenvNodes.Count);
                for (int i = 0 ; i < configenvNodes.Count; ++i)
                {
                    XmlNode n = configenvNodes.Item(i);
                    string env = (n.Attributes["environment"]==null?null:n.Attributes["environment"].Value);
                    string npdbip = (n.Attributes["npdbip"]==null?null:n.Attributes["npdbip"].Value);
                    string npdbname = (n.Attributes["npdbname"]==null?"npdb":n.Attributes["npdbname"].Value);
                    string webstoresite = (n.Attributes["webstoresite"]==null?null:n.Attributes["webstoresite"].Value);
                    string isXblobString = (n.Attributes["isxblob"]==null?"false":n.Attributes["isxblob"].Value);
                    bool isXblob=false;
                    if (!bool.TryParse(isXblobString, out isXblob))
                    {
                        RO.Warn("Invalid bool value for isxblob: "+isXblobString);
                    }

                    if (EnvironmentList.Any(e => e.Environment == env))
                    {
                        RO.Warn("A duplicate environment name was found: {0}\n  Discarding: {1}\n  Keeping   : {2}",
                            env, npdbip, EnvironmentList.Find(e => e.Environment == env).NpdbIp);
                        continue;
                    }

                    EnvironmentList.Add(new EnvironmentSetting(env, npdbip, npdbname, webstoresite, isXblob));
                }

                //We won't set any by default.  This prevents people from accidently running against the wrong environment.
                //CurrentEnvironment=null; //EnvironmentList[0];
            }
            else
            {
                RO.Warn("No <configenv> tags found in config XML, you really should define one");
            }

            //
            XmlNodeList passportNodeList = Config.GetElementsByTagName("passportloginurl");
            if (passportNodeList != null)
            {
                foreach(XmlNode node in passportNodeList)
                {
                    Singleton.passportLoginUrls.Add(node.Attributes["environment"].Value,node.InnerText);
                }
            }

            XmlElement emulatorFlagSetting = Global.Config.SelectSingleNode("//setting[@name=\"EmulatorFlags\"]") as XmlElement;
            if (emulatorFlagSetting != null)
            {
                string flags = emulatorFlagSetting.GetAttribute("value");
                if (flags != null)
                {
                    Singleton.emulatorFlags = (EmulatorFlags)Int32.Parse(flags);
                }
            }

            // Update webstore's site initially
            UpdateWebstoreSite();

            // emulator settings
            XmlElement musicNetSetting = Global.Config.SelectSingleNode("//setting[@name=\"UseMusicNetEmulator\"]") as XmlElement;
            if (musicNetSetting != null)
            {
                string boolvalue = musicNetSetting.GetAttribute("value").ToLower();
                if (boolvalue != null)
                {
                    if (boolvalue.ToLower() == "true" || boolvalue.ToLower() == "1")
                        UseMusicNetEmulator = true;
                    else if (boolvalue.ToLower() == "false" || boolvalue.ToLower() == "0")
                        UseMusicNetEmulator = false;
                }
            }

            //register core event handlers
            CoreGlobal.TestNodeTreePreload += HandleSuitePreload;
            CoreGlobal.TestNodeTreeLoaded+=HandleSuiteLoaded;

            //Register our tagging expressions with STFCore
            NodeTaggingLive.RegisterLiveExpressions();
        }

        //called whenever a test tree is constructed
        private static void HandleSuiteLoaded(TestNode root)
        {
            if (!reloadSuitesOnEnvironmentChange && root.HasAttribute(typeof(ReloadOnEnvironmentChangeAttribute)))
            {
                reloadSuitesOnEnvironmentChange=true;
                Singleton.EnvironmentChangedSuccessEvent+=HandleEnvironmentChangeTestReload;
            }
        }

        private static void HandleSuitePreload (CoreGlobal.TestNodeTreeSourceInfo sourceInfo)
        {
            if (!string.IsNullOrEmpty(sourceInfo.AssemblyFile))
            {
                string fileName = sourceInfo.AssemblyFile;

                //see if there's an xml file with the same name as the module
                string xmlName = "";
                if (fileName.ToLower().EndsWith(".dll") || fileName.ToLower().EndsWith(".exe"))
                {
                    xmlName = fileName.Substring(0, fileName.Length - 4);
                    xmlName += ".xml";

                    if (System.IO.File.Exists(xmlName))
                    {
                        //merge the config into STFLive
                        RO.Debug("Merging STFLive XML associated with module: " + xmlName);
                        try
                        {
                            Global.Config.ConditionalMerge(new StfXmlDoc(xmlName), "/stf", xmlName);
                        }
                        catch (Exception e)
                        {
                            RO.Error("Exception loading xml file " + xmlName + ": " + e);
                        }
                    }
                }
            }
        }

        //called when a the environment is changed and we need to cause test trees to be reloaded
        private static void HandleEnvironmentChangeTestReload(string environmentName)
        {
            Global.RO.Debug("Reloading test trees because the environment changed and a suite requires it.");
            CoreGlobal.CallReloadAllTestTrees();
        }

        /// <summary> This call will block until an environment is initially set in STFLiveConfig, or until the environment reset finishes if in the middle of a reset. </summary>
        public static void BlockUntilEnvironmentIsReady()
        {
            Singleton.environmentResetBlocker.WaitOne();
        }

        /// <summary>
        /// Returns the BulkUserSet, if specified in the XML file. Grabs either the
        /// userset with tag "" or the first user set, if "" is not found.
        /// </summary>
        /// <returns></returns>
        static public BulkUserSetBase GetUserSet()
        {
            // Return the first entry in the hash, regardless of the tag
            if (UserSetHash == null || UserSetHash.Count <= 0)
                throw new StfException("No BulkUserSet configured, please add a valid <bulkusers> tag to stf.xml");

            // First check for the tagless case
            if (UserSetHash.ContainsKey(""))
                return (BulkUserSetBase)UserSetHash[""];

            // Otherwise let's pick something. This is the only way I know of to get a 
            // value, any value.  Which value you get depends on the hashtable layout, 
            // but at least you'll get something.
            foreach (object o in UserSetHash.Values)
            {
                return (BulkUserSetBase)o;
            }

            // Nothing found. This is bad, should have been caught above.
            throw new StfException("GetUserSet: no value found in collection, this shouldn't have made it here");
        }

        /// <summary>
        /// Returns the BulkUserSet, if specified in the XML file, for the given tag. This is
        /// user-settable, in the XML file, and allows for distinct user sets. You may want
        /// to create some Xenon and Xbox users, or partition them manually, etc.
        /// </summary>
        /// <param name="tag"></param>
        /// <returns></returns>
        static public BulkUserSetBase GetUserSet(string tag)
        {
            string key = tag.ToLower();
            if (UserSetHash == null)
                throw new StfException("No BulkUserSet configured, please add a <bulkusers> tag to stf.xml");
            if (!UserSetHash.ContainsKey(key))
                throw new StfException("No BulkUserSet exists in the hash with the tag \"{0}\"", key);
            return (BulkUserSetBase)UserSetHash[key];
        }

        /// <summary>
        /// Returns an XML node for the "settingsgroup" node matching the current environment choice
        /// </summary>
        /// <returns></returns>
        static public XmlElement GetEnvironmentSettingsGroup()
        {
            string envName = "None";
            if (Global.CurrentEnvironment != null)
            {
                envName = Global.CurrentEnvironment.Environment;
            }

            string xpath = "//settingsgroup[@environment=\"" + envName + "\"]";
            XmlElement el = Config.SelectSingleNode(xpath) as XmlElement;
            return el;
        }

        /// <summary>
        /// Returns an XML node for the "settingsgroup" node with the given name
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        static public XmlElement GetSettingsGroup(string name)
        {
            string xpath = "//settingsgroup[@name=\"" + name + "\"]";
            XmlElement el = Config.SelectSingleNode(xpath) as XmlElement;
            return el;
        }

        /// <summary>
        /// Converts an XErr returned by the server to a string (long live reflection!)
        /// </summary>
        /// <param name="XErr">Error code returned by the XOnline servers</param>
        /// <returns>A human readable string</returns>
        static public string XErrToString(uint XErr)
        {
            HResult hr = XErr;

            return String.Format("{0}: {1}", hr.ToString(), 
                hr.Name ?? "Unknown server error code, XOn.cs is out of date!");
        }
    }

    public class CertificateEntry
    {
        public enum CertType {X509, PKCS12, RootCA};

        public string Name;
        public byte[] Cert;
        public CertType Type = CertType.X509;
        public bool Install = false;

        public CertificateEntry(string name, byte[] cert)
        {
            this.Name = name;
            this.Cert = cert;
        }

        public CertificateEntry(string name, byte[] cert, CertType type, bool install)
        {
            this.Name = name;
            this.Cert = cert;
            this.Type = type;
            this.Install = install;
        }

        public override string ToString()
        {
            return (Type == CertType.X509 ? "X509" : "PKCS#12") + ": " + Name;
        }
    }

    [Serializable]
    public class EnvironmentSetting
    {
        public string Environment;
        public string NpdbIp;
        public string NpdbName;
        public string WebstoreSiteOverride;
        public bool   IsXblob;

        public EnvironmentSetting(string environment, string npdbIp, string npdbName, string webstoreSite, bool isXblob)
        {
            Environment=environment;
            NpdbIp=npdbIp;
            NpdbName=npdbName;
            WebstoreSiteOverride=webstoreSite;
            IsXblob=isXblob;
        }

        public override string ToString()
        {
            return 
                "Environment="+Environment+
                " NpdbIp="+NpdbIp+
                " NpdbName="+NpdbName+
                " WebstoreSiteOverride="+WebstoreSiteOverride+
                " IsXblob="+IsXblob;
        }
    }

    [Flags]
    public enum EmulatorFlags
    {
        None = 0x0,
        Wmis = 0x1,
        SyncCastTransaction = 0x2,
        SyncCastLicense = 0x4,
        All = Wmis | SyncCastTransaction | SyncCastLicense
    }
}

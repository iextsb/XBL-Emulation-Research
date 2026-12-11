
namespace ServerTestFramework
{
    public static class CoreGlobal
    {
        // -- public globals


        /// <summary>
        /// The default config file to load.
        /// </summary>
        public static string DefaultConfigFile = "stf.xml";

        /// <summary>
        /// The current config set.
        /// </summary>
        public static ServerTestFramework.Runner.StfXmlDoc Config;

        //
        public delegate void VoidFunctionType();

        /// <summary> Provides a way to request that the current application to discard all TestNode trees and recreate them.  Not all applications support this (in which case they will ignore it). </summary>
        public static event VoidFunctionType ReloadAllTestTrees;

        /// <summary> Calls ReloadAllTestTrees. </summary>
        public static void CallReloadAllTestTrees()
        {
            if (ReloadAllTestTrees!=null)
            {
                ReloadAllTestTrees();
            }
        }

        public class TestNodeTreeSourceInfo
        {
            public System.Reflection.Assembly Assembly;
            public string AssemblyFile;
        }

        public delegate void TestNodeTreePreloadDelegate (TestNodeTreeSourceInfo sourceInfo);

        /// <summary>
        /// Called before a TestNode tree is loaded with information about the source of the tree.
        /// </summary>
        public static event TestNodeTreePreloadDelegate TestNodeTreePreload;

        internal static void OnTestNodeTreePreload (TestNodeTreeSourceInfo sourceInfo)
        {
            if (TestNodeTreePreload != null)
            {
                TestNodeTreePreload(sourceInfo);
            }
        }

        //
        public delegate void VoidTestNodeFunctionType(TestNode root);

        /// <summary> This is called whenever a test tree is created.  Note that if nodes are reloaded, a new tree from the same assembly will likely be passed to this. </summary>
        public static event VoidTestNodeFunctionType TestNodeTreeLoaded;

        /// <summary> Calls TestNodeTreeLoaded. </summary>
        internal static void CallTestNodeTreeLoaded(TestNode root)
        {
            if (TestNodeTreeLoaded!=null)
            {
                TestNodeTreeLoaded(root);
            }
        }

        /// <summary> This is called when all references to a test tree should be removed. </summary>
        public static event VoidTestNodeFunctionType TestNodeTreeUnloaded;

        /// <summary> Calls TestNodeTreeUnloaded to indicate that everything should remove all references to the test node tree. </summary>
        public static void CallTestNodeTreeUnload(TestNode root)
        {
            if (TestNodeTreeUnloaded!=null)
            {
                TestNodeTreeUnloaded(root);
            }
        }

        /// <summary>
        /// Returns the assembly of STFCore.
        /// </summary>
        public static System.Reflection.Assembly GetCoreAssembly()
        {
            return System.Reflection.Assembly.GetExecutingAssembly();
        }

        /// <summary>
        /// Check the versions of other assemblies linked against us, to make sure there's not a mismatch between the version they linked with and our version.
        /// </summary>
        public static void CheckAssemblyVersion(System.Reflection.Assembly asm)
        {
            //get our stfcore version
            System.Reflection.Assembly myAsm=System.Reflection.Assembly.GetExecutingAssembly();
            System.Reflection.AssemblyName myAsmName=myAsm.GetName();
            string ourName="STFCore";

            //check for stf referances
            System.Reflection.AssemblyName []refAsmNames=asm.GetReferencedAssemblies();
            foreach (System.Reflection.AssemblyName rAsmName in refAsmNames)
            {
                if (rAsmName.Name==ourName)
                {
                    if (myAsmName.Version != rAsmName.Version)
                    {
                        CoreGlobal.RO.Warn("Assembly \"" + asm.GetName().Name + "\" was linked against a different version of "+ourName+".dll than the currently loaded version.");
                        CoreGlobal.RO.Warn("This is usually harmless, but it can sometimes result in unusual problems (such as referances to fields or methods that don't exist).");
                        CoreGlobal.RO.Warn(asm.GetName().Name + " linked against "+ourName+".dll version: " + rAsmName.Version);
                        CoreGlobal.RO.Warn(ourName+".dll version currently loaded: " + myAsmName.Version);
                    }
                }

                //try to recurse into that to check it's referances too
                try
                {
                    if (!(rAsmName.Name.StartsWith("System.") || rAsmName.Name=="System" || rAsmName.Name=="WstClient")) //exclude these from recursion
                    {
                        System.Reflection.Assembly recAsm=System.Reflection.Assembly.ReflectionOnlyLoad(rAsmName.Name);
                        CheckAssemblyVersion(recAsm);
                    }
                }
                catch
                { }
            }
        }

        // -- one of these Initialize functions must be called before stf can be used.

        /// <summary>
        /// Load xml config from a file.
        /// </summary>
        public static void Initialize(string fileName)
        {
            CheckAssemblyVersion(System.Reflection.Assembly.GetCallingAssembly());
            Config=new ServerTestFramework.Runner.StfXmlDoc(fileName);
            DoInitialize();
        }

        /// <summary>
        /// Initialize the framework using a pre-created XML config document.
        /// </summary>
        public static void Initialize(System.Xml.XmlDocument config)
        {
            CheckAssemblyVersion(System.Reflection.Assembly.GetCallingAssembly());
            Config=new ServerTestFramework.Runner.StfXmlDoc();
            Config.Merge(config, "/");
            DoInitialize();
        }

        /// <summary>
        /// Initialize the framework using a pre-created XML config document.
        /// </summary>
        public static void Initialize(ServerTestFramework.Runner.StfXmlDoc config)
        {
            CheckAssemblyVersion(System.Reflection.Assembly.GetCallingAssembly());
            Config=config;
            DoInitialize();
        }

        /// <summary>
        /// Initialize the framework using the default config file.
        /// </summary>
        public static void Initialize()
        {
            CheckAssemblyVersion(System.Reflection.Assembly.GetCallingAssembly());
            Config=new ServerTestFramework.Runner.StfXmlDoc(DefaultConfigFile);
            DoInitialize();
        }

        /// <summary> Called to uninitialize the framework. </summary>
        public static void Uninitialize()
        {
            Config=null;
            for (int i=stfUninitFuncs.Count-1; i>=0; --i)
            {
                stfUninitFuncs[i]();
            }
            isInit=false;
        }

        // -- system for handling initialization of all parts of stf

        private static System.Collections.Generic.List<VoidFunctionType> stfInitFuncs=new System.Collections.Generic.List<VoidFunctionType>();
        private static System.Collections.Generic.List<VoidFunctionType> stfUninitFuncs=new System.Collections.Generic.List<VoidFunctionType>();
        private static bool isInit=false;

        /// <summary> Other libraries that depend on STF being initialized can call this to be notified when initialization occurs </summary>
        public static void RegisterInitializationCallback(VoidFunctionType initFunc)
        {
            stfInitFuncs.Add(initFunc);

            //if we are already initialized when this is called, call their callback immediately
            if (isInit)
            {
                initFunc();
            }
        }

        /// <summary> Other libraries that depend on STF being initialized can call this to be notified when initialization occurs </summary>
        public static void RegisterUninitializationCallback(VoidFunctionType uninitFunc)
        {
            stfUninitFuncs.Add(uninitFunc);
        }

        // Internal initialize after we have a valid xml document (CoreGlobal.Config)
        private static void DoInitialize()
        {
            if (isInit)
            {
                return;
            }

            //load core settings
            System.Xml.XmlNodeList coreNodes=Config.GetElementsByTagName("core");
            if (coreNodes!=null && coreNodes.Count>0)
            {
                if (coreNodes.Count>1)
                {
                    RO.Warn("There is more than one <core> section in the configuration file.  All but the first will be ignored.");
                }

                System.Xml.XmlNode coreNode=coreNodes.Item(0);

                //logline prefix format
                System.Xml.XmlNode logFormatNode=coreNode.SelectSingleNode("LogLinePrefix");
                if (logFormatNode!=null)
                {
                    if (logFormatNode.Attributes["LineFormat"]!=null)
                    {
                        Report.GlobalCustomPrefixFormat=logFormatNode.Attributes["LineFormat"].Value;
                    }

                    if (logFormatNode.Attributes["DateFormat"]!=null)
                    {
                        Report.GlobalCustomPrefixDateFormat=logFormatNode.Attributes["DateFormat"].Value;
                        if (Report.GlobalCustomPrefixDateFormat!=null && Report.GlobalCustomPrefixDateFormat.Length==0)
                        {
                            Report.GlobalCustomPrefixDateFormat=null;
                        }
                    }
                }

                //test assembly load method
                System.Xml.XmlNode asmLoadMethodNode=coreNode.SelectSingleNode("LoadAssembliesDirectly");
                if (asmLoadMethodNode!=null)
                {
                    bool defaultToLoadingAssemblyDirectly;
                    if (System.Boolean.TryParse(asmLoadMethodNode.InnerXml, out defaultToLoadingAssemblyDirectly))
                    {
                        ServerTestFramework.Utilities.AssemblyUtils.DefaultToLoadingAssemblyDirectly=defaultToLoadingAssemblyDirectly;
                    }
                }
            }

            //callbacks
            foreach (VoidFunctionType func in stfInitFuncs)
            {
                func();
            }

            isInit=true;
        }

        // -- core-only globals

        //reporting object for the core
        internal static Report RO = new Report("Core");
    };
}

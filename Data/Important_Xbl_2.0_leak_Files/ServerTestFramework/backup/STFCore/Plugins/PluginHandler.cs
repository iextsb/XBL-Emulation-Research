//#define DEBUG_PLUGIN_LOADING

using System;
using System.Reflection;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Xml;

using ServerTestFramework;
using ServerTestFramework.Utilities;

namespace ServerTestFramework.Plugins
{
    public class PluginHandler
    {
        #region Types

        /// <summary>
        /// A wrapper around a pluggable item that allows you to find out 
        /// information about what type of item it is
        /// </summary>
        protected class PluggableItem
        {
            public Type ItemType;               //type of the item
            public string NameWithVersion = "?";  //name and version of the item (used to prevent double loading)
            public string FriendlyName = "?";     //name of the item to use in messages

            protected Object item = null;
            /// <summary>
            /// Represents the instance of the actual item.  An instance of a 
            /// class that derives from something we're interested in like 
            /// Plugin, IPluginPreferences, etc. (defined in Plugins.cs)
            /// </summary>
            public virtual Object Item
            {
                get { return item; }
                set
                {
                    item = value;
                    AsIPluginSetup = item as IPluginSetup;
                    AsIPluginExtension = item as IPluginExtension;
                    AsIPluginModuleLoadNotification = item as IPluginModuleLoadNotification;
                }
            }

            public bool IsIPluginSetup { get { return AsIPluginSetup != null; } }
            public bool IsIPluginExtension { get { return AsIPluginExtension != null; } }
            public bool IsIPluginModuleLoadNotification { get { return AsIPluginModuleLoadNotification != null; } }

            /// <summary>
            /// The item respreseted by this pluggable object as an IPluginSetup
            /// </summary>
            public IPluginSetup AsIPluginSetup = null;
            /// <summary>
            /// The item represented by this pluggable object as an IPluginExtension
            /// </summary>
            public IPluginExtension AsIPluginExtension = null;
            /// <summary>
            /// Returns the pluggable item as a PluginExtension of the requested
            /// type.  This is required to be a method because the the parameter
            /// is generic and there is no way to make a generic property
            /// </summary>
            /// <typeparam name="PluginType">The type of plugin that this extension extends</typeparam>
            /// <returns>The item respreseted by this pluggable object as an IPluginExtension</returns>
            public IPluginExtension<PluginType> AsIPluginExt<PluginType> ()
                where PluginType : IPlugin
            {
                return AsIPluginExtension as IPluginExtension<PluginType>;
            }
            /// <summary>
            /// The item respreseted by this pluggable object as an IPluginModuleLoadNotification
            /// </summary>
            public IPluginModuleLoadNotification AsIPluginModuleLoadNotification = null;

            /// <summary>
            /// Indicates if IPluginSetup.Initialize has been called yet
            /// </summary>
            public bool DidInit = false;
        }

        #endregion

        #region Fields

        protected XmlDocument SettingsDoc;
        protected static Report ro = new Report("PluginHandler");

        /// <summary>
        /// These are the items that have been loaded and setup already
        /// </summary>
        protected List<PluggableItem> loadedItems = new List<PluggableItem>();
        /// <summary>
        /// These are the items that were found but haven't been loaded yet
        /// </summary>
        protected List<PluggableItem> deferredItems = new List<PluggableItem>();

        /// <summary>
        /// Command line parameters that are targetted at any plugins;
        /// </summary>
        protected Dictionary<string, List<string>> pluginParams = new Dictionary<string, List<string>>();

        /// <summary>
        /// Names of all modules that have already been loaded
        /// </summary>
        protected List<string> loadedModuleNames = new List<string>();

        /// <summary>The TestNode roots that we have been notified of.</summary>
        protected List<TestNode> loadedSuites = new List<TestNode>();

        #endregion

        #region Constructor

        //ctor
        public PluginHandler (XmlDocument settings, string[] parametersForPlugins)
        {
            SettingsDoc = settings;

            //parse the params into plugin buckets
            foreach (string s in parametersForPlugins)
            {
                int indOfColon = s.IndexOf(':');
                if (indOfColon == -1)
                {
                    ro.Error("Plugin parameter is malformed (no colon separater): " + s);
                }
                else
                {
                    string pluginName = s.Substring(0, indOfColon).ToLower();
                    string param = s.Substring(indOfColon + 1);
                    if (!pluginParams.ContainsKey(pluginName))
                    {
                        pluginParams.Add(pluginName, new List<string>());
                    }
                    pluginParams[pluginName].Add(param);
                }
            }
        }

        #endregion

        #region Plugin Events

        /// <summary>
        /// Called before a new module is loaded that might contain plugins or suites.
        /// </summary>
        public void NotifyModuleLoading(string fileName)
        {
            foreach (PluggableItem item in loadedItems)
            {
                try
                {
                    if (item.IsIPluginModuleLoadNotification)
                    {
                        item.AsIPluginModuleLoadNotification.ModuleLoading(fileName);
                    }
                }
                catch (Exception e)
                {
                    ro.Fatal("Exception calling ModuleLoading on "+item.FriendlyName+": "+e);
                }
            }

            loadedModuleNames.Add(fileName);
        }

        /// <summary>
        /// Called after a suite is loaded.
        /// </summary>
        public void NotifySuiteLoaded(TestNode suite)
        {
            if (suite == null)
            {
                return;
            }

            loadedSuites.Add(suite);

            foreach (PluggableItem item in loadedItems)
            {
                try
                {
                    if (item.IsIPluginModuleLoadNotification)
                    {
                        item.AsIPluginModuleLoadNotification.SuiteLoaded(suite);
                    }
                }
                catch (Exception e)
                {
                    ro.Fatal("Exception calling SuiteLoaded on "+item.FriendlyName+": "+e);
                }
            }
        }

        /// <summary>
        /// Called when a suite is being unloaded to tell the plugin to remove all references to it.
        /// </summary>
        public void NotifySuiteUnloading(TestNode suite)
        {
            if (suite == null)
            {
                return;
            }

            loadedSuites.Remove(suite);

            foreach (PluggableItem item in loadedItems)
            {
                try
                {
                    if (item.IsIPluginModuleLoadNotification)
                    {
                        item.AsIPluginModuleLoadNotification.SuiteUnloading(suite);
                    }
                }
                catch (Exception e)
                {
                    ro.Fatal("Exception calling SuiteUnloading on "+item.FriendlyName+": "+e);
                }
            }
        }

        #endregion

        #region Plugin Loading/Unloading

        /// <summary>
        /// Called whenever the gui is wanting to close.
        /// </summary>
        public void UnloadAllPlugins ()
        {
            while (loadedItems.Count>0)
            {
                PluggableItem item=GetNextUnloadablePluggable();

                if (item==null)
                {
                    ro.Fatal("There are pluggables still loaded but GetNextUnloadablePluggable returned null.  This is very bad.");
                }

                DebugMessage("unloading pluggable "+item.FriendlyName);

                if (item.IsIPluginSetup)
                {
                    try
                    {
                        item.AsIPluginSetup.Shutdown(GetPluginSettingsNode(item));
                    }
                    catch (Exception e)
                    {
                        ro.Fatal("Failed to shutdown pluggable "+item.FriendlyName+": "+e);
                    }
                }

                loadedItems.Remove(item);
            }
        }

        /// <summary>
        /// Loads all configured plugins.
        /// </summary>
        public void LoadPluginFiles()
        {
            //get a list of plugins to load from config
            XmlNode groupNode = SettingsDoc.DocumentElement.SelectSingleNode("PluginHandler");
            if (groupNode==null)
            {
                groupNode = SettingsDoc.CreateNode("element", "PluginHandler", "");
                SettingsDoc.DocumentElement.AppendChild(groupNode);
            }

            bool saveNewPluginList=false;
            List<string> initPluginFiles = new List<string>();
            foreach(XmlNode n in groupNode.ChildNodes)
            {
                if (n.Name=="LoadPlugin")
                {
                    initPluginFiles.Add(n.InnerXml);
                }
            }

            if (initPluginFiles.Count==0) //if none are configured, search the current directory
            {
                saveNewPluginList=true;
                initPluginFiles.AddRange(GetDefaultPluginsList());
            }

            //Load all plugins
            List<string> finalPluginFiles = new List<string>();
            foreach (string plugfile in initPluginFiles)
            {
                NotifyModuleLoading(plugfile);

                try
                {
                    Assembly asm=Assembly.LoadFrom(plugfile);
                    bool found=LoadAllPluginsInAssembly(asm);
                    if (found)
                    {
                        finalPluginFiles.Add(plugfile);
                    }
                }
                catch (Exception e)
                {
                    ro.Fatal("Exception loading plugin file "+plugfile+": "+e);
                }
            }

            //if we had to search to find these, save them into the config
            if (saveNewPluginList)
            {
                foreach (string s in finalPluginFiles)
                {
                    XmlNode n = SettingsDoc.CreateNode(XmlNodeType.Element, "LoadPlugin", "");
                    n.InnerXml=s;
                    groupNode.AppendChild(n);
                }
            }
        }

        /// <summary>
        /// Loads all plugins and other pluggable item types in an assembly
        /// </summary>
        /// <param name="asm">The assembly to load the types from</param>
        /// <returns>True if any plugin types were loaded, false otherwise</returns>
        public bool LoadAllPluginsInAssembly(Assembly asm)
        {
            bool anyQueued = false;
            Type[] assemblyTypes = null;

            try
            {
                // Grab all the visible types from the assembly
                assemblyTypes = asm.GetTypes();
            }
            catch (ReflectionTypeLoadException rtle)
            {
                ro.Warn("Not all types in " + asm.FullName + " could be loaded.");
                assemblyTypes = rtle.Types;
            }

            foreach (Type t in assemblyTypes)
            {
                if (t == null)
                {
                    continue;
                }

                if (QueuePlugin(t, asm) != null)
                {
                    anyQueued = true;
                }
            }

            ProcessQueuedPluggables();
            return anyQueued;
        }

        /// <summary>
        /// Creates a PluggableItem from a type (if not already loaded) and adds
        /// it to the list of items to process.
        /// </summary>
        /// <param name="pluginType">The type of item to try to create with</param>
        /// <param name="asm">The assembly that contains the type</param>
        /// <returns>The instance of the pluggable item </returns>
        private PluggableItem QueuePlugin(Type pluginType, Assembly asm)
        {
            // If it's a pluggable object, it should implement IPlugin
            if (!pluginType.IsClass || !typeof(IPlugin).IsAssignableFrom(pluginType))
            {
                // This is going to happen with lots of types so just return
                // null.  We don't need an error message.
                return null;
            }

            //check if we already loaded it
            string itemNameWithVersion = pluginType.FullName + " version " + asm.GetName().Version;
            if (IsAlreadyLoaded(itemNameWithVersion))
            {
                DebugMessage("NOT queueing already loaded " + itemNameWithVersion);
                return null;
            }

            //set up the PluggableItem for it
            PluggableItem item = NewPluggableItem();
            item.ItemType = pluginType;
            item.NameWithVersion = itemNameWithVersion;
            item.FriendlyName = pluginType.FullName;

            // Get the default constructor
            ConstructorInfo constructor = item.ItemType.GetConstructor(Type.EmptyTypes);

            if (constructor == null)
            {
                // This is a pluggable object that we can't create.
                ro.Fatal("Unable to instantiate plugin " + item.FriendlyName + " because it has no default constructor.");
                return null;
            }

            try
            {
                // Create an instance of the item
                item.Item = constructor.Invoke(null);
            }
            catch (Exception e)
            {
                ro.Fatal("Failed to instantiate pluggable " + item.FriendlyName + "\n" + e.ToString());
                return null;
            }

            // Add it to the list
            deferredItems.Add(item);
            DebugMessage("Queued pluggable item " + item.FriendlyName);
            return item;
        }

        //returns whether a specific item is already loaded
        private bool IsAlreadyLoaded(string itemNameWithVersion)
        {
            foreach (PluggableItem item in deferredItems)
            {
                if (item.NameWithVersion==itemNameWithVersion)
                {
                    return true;
                }
            }

            foreach (PluggableItem item in loadedItems)
            {
                if (item.NameWithVersion==itemNameWithVersion)
                {
                    return true;
                }
            }

            return false;
        }

        //processes the pluggables queue and loads pluggables that are able to be loaded
        private void ProcessQueuedPluggables()
        {
            //process 1 pluggable each loop
            bool anyProcessed = true;
            while (anyProcessed)
            {
                anyProcessed = false;

                PluggableItem item = GetNextProcessablePluggable();

                //remove it now so if it blows up, we don't keep retrying it
                deferredItems.Remove(item);

                if (item != null)
                {
                    ro.Info("Loading "+item.NameWithVersion);

                    anyProcessed = true;

                    //construct it
                    bool success=false;
                    DateTime dtStartLoad = System.DateTime.UtcNow;
                    do //we'll break out if we choose to skip the item
                    {
                        PreProcessPluggable(item);

                        //initialize it if it wants that
                        if (item.IsIPluginSetup)
                        {
                            List<string> commandlineParams=new List<string>();
                            if (pluginParams.ContainsKey(item.ItemType.FullName.ToLower())) //match full name
                            {
                                commandlineParams.AddRange(pluginParams[item.ItemType.FullName.ToLower()]);
                            }
                            if (item.ItemType.FullName!=item.ItemType.Name && pluginParams.ContainsKey(item.ItemType.Name.ToLower())) //match short name
                            {
                                commandlineParams.AddRange(pluginParams[item.ItemType.Name.ToLower()]);
                            }

                            DebugMessage("Initializing "+item.FriendlyName+" with "+commandlineParams.Count+" commandline parameters.");

                            try
                            {
                                item.AsIPluginSetup.Initialize(GetPluginSettingsNode(item), commandlineParams.ToArray());
                                item.DidInit=true;
                            }
                            catch (Exception e)
                            {
                                ro.Fatal("Failed to initialize pluggable "+item.FriendlyName+": "+e);
                                break;
                            }
                        }

                        PostSetupProcessPluggable(item);

                        //tell it about the plugin it was extended for
                        if (item.IsIPluginExtension)
                        {
                            //look for loaded plugins that we extend
                            bool foundAnyExtends = false;

                            foreach (Type extendedType in GetPluginExtendeeTypes(item))
                            {
                                PluggableItem extendee = loadedItems.Find(pi => pi.ItemType == extendedType);

                                if (extendee != null)
                                {
                                    DebugMessage("Loading Extension " + item.FriendlyName + " for " + extendee.FriendlyName);
                                    foundAnyExtends = true;
                                    try
                                    {
                                        MethodInfo mi = item.ItemType.GetMethod("PluginLoaded");
                                        mi.Invoke(item.Item, new object[] { extendee.Item });
                                        break;
                                    }
                                    catch (Exception e)
                                    {
                                        ro.Fatal("Exception extending " + extendee.FriendlyName + " with " + item.FriendlyName + ": " + e);
                                    }
                                }
                            }

                            if (!foundAnyExtends)
                            {
                                ro.Error("PluginHandler bug: We instantiated "+item.FriendlyName+" which extends a plugin that was not found.");
                            }
                        }

                        //tell it about any already-loaded module names or suites
                        if (item.IsIPluginModuleLoadNotification)
                        {
                            //module
                            try
                            {
                                foreach (string module in loadedModuleNames)
                                {
                                    item.AsIPluginModuleLoadNotification.ModuleLoading(module);
                                }
                            }
                            catch (Exception e)
                            {
                                ro.Fatal("Exception calling ModuleLoading on pluggable "+item.FriendlyName+": "+e);
                            }

                            //suites
                            try
                            {
                                foreach (TestNode suite in loadedSuites)
                                {
                                    item.AsIPluginModuleLoadNotification.SuiteLoaded(suite);
                                }
                            }
                            catch (Exception e)
                            {
                                ro.Fatal("Exception calling SuiteLoaded on pluggable "+item.FriendlyName+": "+e);
                            }
                        }

                        //add it to the loaded list
                        loadedItems.Add(item);
                        success=true;
                    } while (false);

                    //if we failed, clean it up if we set it up
                    if (!success && item.Item!=null && item.DidInit)
                    {
                        try
                        {
                            item.AsIPluginSetup.Shutdown(GetPluginSettingsNode(item));
                        }
                        catch (Exception e)
                        {
                            ro.Fatal("Failed to shutdown a failed pluggable "+item.FriendlyName+": "+e);
                        }
                    }

                    // See if we already loaded any plugins that extend this one
                    if (success)
                    {
                        foreach (PluggableItem loadedPlugin in loadedItems)
                        {
                            foreach (Type extendedType in GetPluginExtendeeTypes(loadedPlugin))
                            {
                                if (extendedType == item.ItemType)
                                {
                                    DebugMessage("Loading Extension " + loadedPlugin.FriendlyName + " for " + item.FriendlyName);
                                    try
                                    {
                                        MethodInfo mi = loadedPlugin.ItemType.GetMethod("PluginLoaded");
                                        mi.Invoke(loadedPlugin.Item, new object[] { item.Item });
                                        break;
                                    }
                                    catch (Exception e)
                                    {
                                        ro.Fatal("Exception extending " + item.FriendlyName + " with " + loadedPlugin.FriendlyName + ": " + e);
                                    }
                                }
                            }
                        }

                        PostProcessPluggable(item);

                        DateTime dtEndLoad = System.DateTime.UtcNow;
                        ro.Debug(item.FriendlyName+" loaded in "+(dtEndLoad-dtStartLoad).TotalSeconds+"s");
                    }
                }
            }
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Outputs debug spec during plugin loading.  Only occurs if 
        /// DEBUG_PLUGIN_LOADING is enabled.
        /// </summary>
        /// <param name="s">The debug string to output</param>
        [System.Diagnostics.Conditional("DEBUG_PLUGIN_LOADING")]
        protected void DebugMessage (string s)
        {
            ro.Debug(s);
        }

        protected Type[] GetPluginExtendeeTypes(PluggableItem pluggable)
        {
            List<Type> extendeeTypes = new List<Type>();

            if (pluggable.IsIPluginExtension)
            {
                Type extenderType = pluggable.ItemType;

                // Loop through all the plugin interfaces
                foreach (Type extensionType in extenderType.GetInterfaces())
                {
                    // If this is a plugin extension type
                    if (extensionType.IsGenericType && typeof(IPluginExtension).IsAssignableFrom(extensionType))
                    {
                        // Get the type it's extending and add it to the list
                        extendeeTypes.Add(extensionType.GetGenericArguments()[0]);

                    }
                }

                if (extendeeTypes.Count == 0)
                {
                    ro.Fatal("Unable to find any extendee types in the plugin extension " + pluggable.FriendlyName);
                    // Don't do anything else, just return the empty array which should be handled gracefully
                }
            }

            return extendeeTypes.ToArray();
        }

        //returns a pluggable to process from the deferred list, if any can be
        protected PluggableItem GetNextProcessablePluggable()
        {
            // First load any plugins that are not extensions
            foreach (PluggableItem item in deferredItems)
            {
                if (!item.IsIPluginExtension)
                {
                    return item;
                }
            }

            //now load anything else
            foreach (PluggableItem item in deferredItems)
            {
                if (item.IsIPluginExtension) //extesions are only applicable if at least 1 extendee is loaded
                {
                    Type[] extendedTypes = GetPluginExtendeeTypes(item);

                    foreach (PluggableItem loadedPlugin in loadedItems)
                    {
                        foreach (Type extendedType in extendedTypes)
                        {
                            if (extendedType == loadedPlugin.ItemType)
                            {
                                DebugMessage("Loading plugin extension from " + loadedPlugin.FriendlyName + " for " + item.FriendlyName);
                                return item;
                            }
                        }
                    }

                    // Note: This plugin will be kept in the deferred items 
                    // until it eventually gets loaded by something
                    DebugMessage("Unable to load plugin extension: " + item.FriendlyName);
                }
                else
                {
                    return item;
                }
            }

            return null;
        }

        //returns the next loaded plugable that can be unloaded
        protected PluggableItem GetNextUnloadablePluggable()
        {
            foreach (PluggableItem item in loadedItems)
            {
                bool isExtended = false;

                foreach (PluggableItem loadedPlugin in loadedItems)
                {
                    if (item != loadedPlugin && loadedPlugin.IsIPluginExtension)
                    {
                        foreach (Type extendedType in GetPluginExtendeeTypes(loadedPlugin))
                        {
                            // If loadedPlugin is an extension for this item
                            if (item.ItemType == extendedType)
                            {
                                isExtended = true;
                                break;
                            }
                        }

                        if (isExtended)
                        {
                            break;
                        }
                    }
                }

                if (!isExtended)
                {
                    return item;
                }
                else
                {
                    DebugMessage("cannot unload " + item.FriendlyName + " yet");
                }
            }

            return null;
        }

        //retrieves the settings node for a plugin or creates one if it does not exist
        protected XmlNode GetPluginSettingsNode(PluggableItem item)
        {
            XmlNode groupNode = XmlUtil.GetGroupNode(SettingsDoc.DocumentElement, "Plugins");
            XmlNode pluginNode=XmlUtil.GetGroupNode(groupNode, item.FriendlyName);
            return pluginNode;
        }

        #endregion

        #region Virtual Methods

        /// <summary>
        /// Override to generate a list of default plugins that should be loaded.
        /// Only called when no list is supplied by the settings document.
        /// </summary>
        /// <returns>A list of plugin file names.</returns>
        protected virtual IEnumerable<string> GetDefaultPluginsList ()
        {
            return new string[0];
        }

        /// <summary>
        /// Override to make your own PluggableItem.
        /// </summary>
        /// <returns>A new PluggableItem.</returns>
        protected virtual PluggableItem NewPluggableItem ()
        {
            return new PluggableItem();
        }

        /// <summary>
        /// Override to do some work on the PluggableItem before the base handler.
        /// </summary>
        /// <param name="item">The PluggableItem to process.</param>
        protected virtual void PreProcessPluggable (PluggableItem item)
        {
        }

        /// <summary>
        /// Override to do some work on the PluggableItem after the IPluginSetup function is handled.
        /// </summary>
        /// <param name="item">The PluggableItem to process.</param>
        protected virtual void PostSetupProcessPluggable (PluggableItem item)
        {
        }

        /// <summary>
        /// Override to do some work on the PluggableItem after the base handler.
        /// </summary>
        /// <param name="item">The PluggableItem to process.</param>
        protected virtual void PostProcessPluggable (PluggableItem item)
        {
        }

        #endregion
    }
}

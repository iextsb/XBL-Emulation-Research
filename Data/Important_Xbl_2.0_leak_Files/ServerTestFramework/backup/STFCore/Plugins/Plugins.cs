using System.Xml;
using ServerTestFramework;

/*
 You may implement one or more of the interfaces defined here to piece together
 the functionality you require.  Methods will be called in the following order
 over the life of the app:

while (app is running)
{
    IPluginSetup.Initialize (one time only)

    for (every newly loaded extension)
    {
        IPluginExtension.PluginLoaded (once for each plugin that is extended)
    }

    for (every newly loaded suite)
    {
        IPluginSuiteLoadedNotification.SuiteLoaded (once for each suite)
    }
}

IPluginSetup.Shutdown (one time only)
*/

namespace ServerTestFramework.Plugins
{
    /// <summary>
    /// Implement this to add new components or functionality.
    /// Only one instance of the class will ever be instantiated.  Ever.
    /// </summary>
    public interface IPlugin
    {
    }

    /// <summary>
    /// Do not implement this, this is used to easily determine if a class 
    /// extends from the generic IPluginExtension interface.
    /// </summary>
    public interface IPluginExtension : IPlugin
    {
    }

    /// <summary>
    /// Implement this to extend an existing plugin.  The derived class will 
    /// only be instantiated if one of the the plugins it extends is loaded.
    /// Only one instance of a derived class will ever be instantiated (even if
    /// a class extends multiple plugins).
    /// </summary>
    public interface IPluginExtension<PluginType> : IPluginExtension
        where PluginType : IPlugin
    {
        /// <summary>
        /// This will be called to inform the extension of the existance of a
        /// plugin that it extends.
        /// </summary>
        void PluginLoaded(PluginType plugin);
    };

    /// <summary>
    /// Implement this if you require setup and cleanup steps for your plugin or
    /// extension, including the ability to save/restore global settings.
    /// </summary>
    public interface IPluginSetup : IPlugin
    {
        /// <summary>
        /// This will be called after the gui loads, as soon as the class is 
        /// instantiated. Settings can be loaded from the provided xml object.
        /// </summary>
        void Initialize(XmlNode pluginSettings, string []commandlineParameters);

        /// <summary>
        /// This will be called when the gui is about to close down.
        /// Settings can be stored in the provided xml object.
        /// </summary>
        void Shutdown(XmlNode pluginSettings);
    };

    /// <summary>
    /// Implement this if you require notifications when a module is about to be
    /// loaded or after a new suite is loaded from a module.
    /// </summary>
    public interface IPluginModuleLoadNotification : IPlugin
    {
        /// <summary>
        /// This is called when a module(which may contain suites or plugins) is
        /// about to be loaded.  When a plugin is initially created, and already
        /// loaded modules will also be passed.
        /// </summary>
        void ModuleLoading(string fileName);

        /// <summary>
        /// This is called after a new suite is loaded from a module.  You will
        /// be passed the already-constructed tree.  When a plugin is initially
        /// created, and already-loaded suites will also be passed.
        /// </summary>
        void SuiteLoaded(TestNode rootNode);

        /// <summary> This is called when a suite is being unloaded. </summary>
        void SuiteUnloading(TestNode rootNode);
    }
}

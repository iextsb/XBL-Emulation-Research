using System;
using System.Collections;
using System.ComponentModel;
using System.Configuration.Install;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Threading;
using System.Web;
using System.Web.Caching;

using xonline.common.mgmt;
using xonline.common.service;
using xonline.common.config;

namespace xonline.common.installer 
{
    /// <summary>
    /// Installer Attribute Class
    /// </summary>
    [AttributeUsage( AttributeTargets.Assembly, AllowMultiple=true )]
    public class XomInstallerAttribute : Attribute
    {
        public XomInstallerAttribute( string interfaceKey, Type configuratorType )
        {
            this.interfaceKey = interfaceKey;
            this.configuratorType = configuratorType;
        }

        private string interfaceKey;
        private Type configuratorType;

        public string InterfaceKey
        {
            get { return interfaceKey; }
        }

        public virtual Type ConfiguratorType
        {
            get { return configuratorType; }
        }
    }

    /// <summary>
    /// IIS Installer Attribute Class
    /// </summary>
    [AttributeUsage( AttributeTargets.Assembly, AllowMultiple=true )]
    public class XomIisInstallerAttribute : XomInstallerAttribute
    {
        public XomIisInstallerAttribute( string interfaceKey) : base(interfaceKey, typeof(XomIisConfigurator)) {}
    }

    /// <summary>
    /// SSL Installer Attribute Class
    /// Creates an SSL secured VSite/VDir (applicable to XCBK front doors)
    /// </summary>
    [AttributeUsage( AttributeTargets.Assembly, AllowMultiple=true )]
    public class XomSslInstallerAttribute : XomInstallerAttribute
    {
        public XomSslInstallerAttribute(string interfaceKey) : base(interfaceKey, typeof(XomIisConfiguratorSSL)) { }
    }

    /// <summary>
    /// SSL Installer Attribute Class
    /// Creates an SSL secured VSite/VDir (applicable to XCBK front doors)
    /// </summary>
    [AttributeUsage( AttributeTargets.Assembly, AllowMultiple=true )]
    public class XomXCBKInstallerAttribute : XomInstallerAttribute
    {
        public XomXCBKInstallerAttribute(string interfaceKey) : base(interfaceKey, typeof(XomIisConfiguratorXCBK)) { }
    }


    /// <summary>
    /// SRF Installer Attribute Class
    /// Creates a standard VSite/VDir but adds a mapping for .SRF extensions to be processed
    /// </summary>
    [AttributeUsage( AttributeTargets.Assembly, AllowMultiple=true )]
    public class XomSrfInstallerAttribute : XomInstallerAttribute
    {
        public XomSrfInstallerAttribute(string interfaceKey) : base(interfaceKey, typeof(XomIisConfiguratorSRF)) { }
    }


    [AttributeUsage( AttributeTargets.Assembly, AllowMultiple=true )]
    public class XomXTOUInstallerAttribute : XomInstallerAttribute
    {
        public XomXTOUInstallerAttribute(string interfaceKey) : base(interfaceKey, typeof(XomIisConfiguratorXTOU)) { }
    }

    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public class XomIisNet4InstallerAttribute : XomInstallerAttribute
    {
        public XomIisNet4InstallerAttribute(string interfaceKey)
            : base(interfaceKey, typeof(XomIisNet4Configurator)) 
        {
        }
    }


    [AttributeUsage( AttributeTargets.Assembly, AllowMultiple=true )]
    public class XomDLInstallerAttribute : XomInstallerAttribute
    {
        public XomDLInstallerAttribute(string interfaceKey) : base(interfaceKey, typeof(XomIisConfiguratorDL)) { }
    }



    [AttributeUsage( AttributeTargets.Assembly, AllowMultiple=true )]
    public class XomWBSGInstallerAttribute : XomInstallerAttribute
    {
        public XomWBSGInstallerAttribute(string interfaceKey) : base(interfaceKey, typeof(XomWBSGConfigurator)) { }
    }



    [AttributeUsage( AttributeTargets.Assembly, AllowMultiple=true )]
    public class XomXRLScanInstallerAttribute : XomInstallerAttribute
    {
        public XomXRLScanInstallerAttribute(string interfaceKey) : base(interfaceKey, typeof(XomXRLScanConfigurator)) { }
    }


    [AttributeUsage( AttributeTargets.Assembly, AllowMultiple=true )]
    public class XomMachineCertsConfiguratorAttribute : XomInstallerAttribute
    {
        public XomMachineCertsConfiguratorAttribute(string certIdentifier) : base(certIdentifier, typeof(XomMachineCertsConfigurator)) { }
    }





    // Installs the performance counters in the machine. Run InstallUtil.exe
    // against this assembly to get the counters installed before running the
    // service.

    [RunInstaller(true)]
    public class XomConfiguratorInstall : System.Configuration.Install.Installer
    {
        private Assembly GetAssembly()
        {
            return Assembly.GetAssembly(this.GetType());
        }

        /// <summary>
        /// Install()
        /// Function to called upon invocation of installutil.exe in install mode.
        /// This method will examine the assembly and find all classes derived from
        /// the XomInterfaceConfigurator class and will invoke the Commit() method
        /// on those classes to have them "install" their interface
        /// </summary>
        public override void Install(IDictionary stateSaver)
        {
            base.Install(stateSaver);
            
            LogMessage("Configurator: Beginning Install()");

            Xom.NtEvent( XEvent.Id.COMMON_INFO_43, "Beginning Install of component " + Config.ComponentName );

            // we want the assembly for the installer so we  can  get
            // the attributes associated with that specific installer

            // Enumerate through all the XomInstallerAttribute derived 
            // classes in the assembly for the installer.

            XomInstallerAttribute[] rgInstallAttributes = (XomInstallerAttribute[]) Attribute.GetCustomAttributes(GetAssembly(), typeof( XomInstallerAttribute ) );
 
            foreach( XomInstallerAttribute a in rgInstallAttributes )
            {
                Type t = a.ConfiguratorType;

                XomInterfaceConfigurator  baseConfigurator = null;
                
                Object[] parms = new Object[1] {Context};

                LogMessage("Configurator: Processing subclass " + t.Name);

                baseConfigurator = (XomInterfaceConfigurator) Activator.CreateInstance(t);

                if (baseConfigurator != null)
                {
                    baseConfigurator.Assembly = GetAssembly();
                    baseConfigurator.InterfaceKey = a.InterfaceKey;
                    baseConfigurator.Context = Context;
                    baseConfigurator.Commit(stateSaver);
                }
                else
                {
                    LogMessage("ERROR: Failed to CreateInstance of " + t.Name);
                }
            }

          Xom.NtEvent( XEvent.Id.COMMON_INFO_44, "Install of component " + Config.ComponentName + " complete.");
            
        }


        // Called by the installer on uninstall. Removes all counters associated
        // to the classes of the local assembly.
        public override void Uninstall(IDictionary savedState)
        {
            base.Uninstall(savedState);

            LogMessage("Configurator: Begining Uninstall()");

            // Enumerate through all the XomInstallerAttribute derived 
            // classes in the installer's assembly.
 
            XomInstallerAttribute[] rgInstallAttributes = (XomInstallerAttribute[]) Attribute.GetCustomAttributes(GetAssembly(), typeof( XomInstallerAttribute ) );
 
            foreach( XomInstallerAttribute a in rgInstallAttributes )
            {
                Type t = a.ConfiguratorType;

                XomInterfaceConfigurator  baseConfigurator = null;
                
                Object[] parms = new Object[1] {Context};

                LogMessage("Configurator: Processing subclass " + t.Name);

                baseConfigurator = (XomInterfaceConfigurator) Activator.CreateInstance(t);

                if (baseConfigurator != null)
                {
                    baseConfigurator.Assembly = GetAssembly();
                    baseConfigurator.InterfaceKey = a.InterfaceKey;
                    baseConfigurator.Context = Context;
                    baseConfigurator.UnCommit(savedState);
                }
                else
                {
                    LogMessage("ERROR: Failed to CreateInstance of " + t.Name);
                }
            }


//            foreach (DictionaryEntry foo in savedState)


        }

        public void LogMessage(String message)
        {
            String stampedMessage = String.Format("[{0:dd-MM-yyyy HH:mm:ss.fff}] {1}", DateTime.Now, message).
                            Replace("\n", "\n                             ");

            Context.LogMessage(stampedMessage);
        }

        public void LogMessage(String message, Object[] args)
        {
            String formattedMessage = String.Format(message, args);

            LogMessage(message);
        }

    }
    
}


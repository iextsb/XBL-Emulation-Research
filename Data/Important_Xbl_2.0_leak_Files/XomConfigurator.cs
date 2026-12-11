/*

Configurator base class

To incorporate IIS configurator support into your front door, mark the
assembly with a XomIisInstallerAttribute 


    [assembly: XomIisInstallerAttribute( Interface.my_interface_name )]


Then add the new Interface enum values to \private\common\config\CommonConfigEnum.cs file.
Then ensure that the configDB initialization script is updated to configure the interface
correctly (correct Port, siteID, impersonation, etc

*/

using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration.Install;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Threading;
using System.Management;
using System.DirectoryServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Xml;
using System.Text;
using System.Net;
using Microsoft.Win32;
using Microsoft.Web.Administration;

using xonline.common.service;
using xonline.common.config;
using xonline.common.wmi.iisv2;


namespace xonline.common.installer 
{
    public class XomInterfaceConfigurator
    {
        // See MSDN info on Win32_ACE.AccessMask for details on the assignment
        // of these bit flags
        //
        protected const FileSystemRights        FOLDER_DACL_READEXEC = FileSystemRights.ReadAndExecute;
        protected const FileSystemRights        FOLDER_DACL_MODIFY   = FileSystemRights.Modify;

        private     InstallContext                context;


        protected   string                        interfaceKey;
        protected   IInterfaceInfo                interfaceinfo             = null;
        protected   string                        serverName                = null;
        protected   string                        asmPath                   = null;
        protected   string                        iisLogPath                = null;
        protected   Assembly                      assembly                  = null;

        // determine if our exception is due to attempting to add member to a
        // group to which he already belongs
        
        private bool IsMemberInAliasException(Exception e) {
            const int       ERROR_MEMBER_IN_ALIAS = unchecked( (int)0x80070562 );
            COMException    com;

            com = e.InnerException as COMException;
            
            return null != com && com.ErrorCode == ERROR_MEMBER_IN_ALIAS;
        }

        // add a user to a group on the local machine.  if the user is null or empty no action
        // is taken.

        public void AddGroupMember(string group, string user) {
            DirectoryEntry localMachine;
            DirectoryEntry groupEntry;
            object[]       args;

            if (null == group)
                throw new ArgumentNullException("group");
                
            if (string.IsNullOrEmpty(user))
                return; //nothing to do

            try {
                // get the directory entry associated with the local machine
                localMachine = new DirectoryEntry("WinNT://" + Config.Server);

                // get entry for group specific group
                groupEntry = localMachine.Children.Find(group, "Group");

                // group membership add parameters (just the formatted user name)
                args = new object[] { "WinNT://" + user.Replace('\\', '/') }; 
                
                try { 
                    groupEntry.Invoke("Add", args);
                    
                    LogMessage(string.Format("User successfully '{0}' added to '{1}' group", user, group));
                }
                catch (TargetInvocationException e) {
                    if (!IsMemberInAliasException(e))
                        throw;
                }
             }
             catch (Exception e) {
                throw new ApplicationException(string.Format("Failed to add '{0}' to '{1}' group.", user, group), e);
             }           
        }
        
        public virtual bool Commit(IDictionary stateSaver)
        {
            return false;
        }
        

        public virtual bool UnCommit(IDictionary stateSaver)
        {
            return false;
        }

        
        public string InterfaceKey
        {
            get { return interfaceKey; }
            set { interfaceKey = value; }
        }

        public Assembly Assembly
        {
            get {
                if (assembly != null) return assembly;
                return Config.Assembly;
            }

            set { assembly = value; }
        }

        public string ServerName
        {
            get
            {
                // $REVIEW (michion): this _WILL_ break on clustered servers.  MSDN says it only returns physical node names
                if (serverName == null)
                    serverName = Config.Server;
    
                return serverName;
            }
        }

        public string AsmPath
        {
            get
            {
                if (asmPath == null)
                {
                    asmPath = Directory.GetParent(assembly.Location).FullName;
                }
    
                return asmPath;
            }
        }

        public IInterfaceInfo Interface
        {
            get
            {
                if (interfaceinfo == null)
                    interfaceinfo = Config.GetInterface(ServerName, interfaceKey);
    
                return interfaceinfo;
            }
        }


        public string IislogPath
        {
            get
            {
                if (iisLogPath == null)
                    iisLogPath = Config.GetSetting(Setting.setup_logroot) + "\\iis";
    
                return iisLogPath;
            }
        }


        public InstallContext Context
        {
            get
            {
                if (context == null)
                {
                    // $REVIEW (michion): Throw an exception?
                }

                return context;
            }
            set
            {
                context = value;
            }
        }



        protected static void SetSystemTempFolderACL(string sDomainUser, FileSystemRights rights)
        {
            try
            {
                if (sDomainUser != null && sDomainUser.Length > 0)
                {
                    // Get the system environment variables, to get at the TEMP and TMP folder paths
                    RegistryKey rk       = Registry.LocalMachine;
                    RegistryKey rkSysEnv = rk.OpenSubKey("system\\currentcontrolset\\control\\session manager\\environment");
                    
                    if (rkSysEnv.GetValue("TEMP") != null)
                    {
                        DirectorySecurity s = Directory.GetAccessControl(rkSysEnv.GetValue("TEMP").ToString());
                        s.AddAccessRule(new FileSystemAccessRule(sDomainUser, rights, AccessControlType.Allow));
                        Directory.SetAccessControl(rkSysEnv.GetValue("TEMP").ToString(), s);
                    }
                    
                    if (rkSysEnv.GetValue("TMP") != null)
                    {
                        DirectorySecurity s = Directory.GetAccessControl(rkSysEnv.GetValue("TMP").ToString());
                        s.AddAccessRule(new FileSystemAccessRule(sDomainUser, rights, AccessControlType.Allow));
                        Directory.SetAccessControl(rkSysEnv.GetValue("TMP").ToString(), s);
                    }
                }
            }
            catch (System.Exception e)
            {
                Console.WriteLine("ERROR setting temp folder permissions: " + e.ToString()); 
            }

            return;
        }



        protected virtual void AddEventLogRegkeyAccess(string target)
        {
            RegistryKey rk = Registry.LocalMachine.OpenSubKey( "System\\CurrentControlSet\\Services\\Eventlog", true);
            RegistrySecurity rs = rk.GetAccessControl();
            RegistryAccessRule rule = new RegistryAccessRule(
                                                             target,
                                                             RegistryRights.SetValue | RegistryRights.CreateSubKey, 
                                                             InheritanceFlags.ContainerInherit, 
                                                             PropagationFlags.None, 
                                                             AccessControlType.Allow
                                                            );

            rs.AddAccessRule(rule);
            rk.SetAccessControl(rs);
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
    




    public class XomIisConfigurator  :  XomInterfaceConfigurator
    {
        /// siteId --    The ID number associated with the VSite for the application.
        ///              Since IIS 6.0 no longer requires sequential site numbering, 
        ///              we use the service ID + xxxx as the site ID in order to 
        ///              be able to routinely identify sites programmatically.
        ///
        /// siteName --  The name to assign to the VSite's ServerComment attribute.
        ///              This is essentially an administrative name that has no
        ///              bearing on the actual functioning of the service.
        ///              For XBL services, this is normally configured as a 
        ///              the name of the service.
        ///
        /// sitePath --  The directory associated with the \ROOT Vdir created 
        ///              for the VSite.  For XBL services, this is normally
        ///              irrelevant because most front door services access
        ///              their functionality off of a non-default VDIR (non-Root)
        ///              explicitly created for the service.  As such we 
        ///              typically lock down the functionality of the VSite to
        ///              minimize its attack surface area
        ///
        /// vdirName --  The name to assign to the virtual directory for the service.
        ///              For most XBL services (webcache widgets excluded) the service
        ///              name is generally used (IE XBOS front doors have VDirs called
        ///              XBOS, etc).  This setting is important in that the client 
        ///              libraries are coded to make their requests (through the SG)
        ///              to these XRLS, so variations here must take into consideration
        ///              backwards compatibility
        ///
        /// vdirPath --  The physical directory path to associate with the virtual
        ///              directory for the service.
        ///
        ///
//        private bool                           isSSL                   = false;

        private bool                           loadUserProfile         = true;
        private int                            siteId                  = 0;
        private string                         siteName                = null;
        private string                         sitePath                = "";
        private string                         vdirName                = null;
        protected string                       vdirPath                = "";
        private string                         impersonateUser         = null;
        private string                         impersonatePass         = null;
        private ManagementScope                iisManagementScope      = null;
        private ManagementBaseObject[]         serverBindings          = null;
    
        protected const int                    DEFAULT_REQUEST_QUEUE_LENGTH = 1000;

        //  This section defines member variables which control various VSite and VDir
        //  characteristics.  These are defaulted to values considered to be the ones
        //  most commonly used for XBL front door services.  When appropriate, these
        //  values should be overriden (or hidden?) by a derived class to effect 
        //  different configurations
        //
        // the prefixes used here are used to identify the object (VSite or VDir) that 
        // are affected 

        protected bool                            vdirAccessExecute         = false;
        protected bool                            vdirAccessRead            = true;
        protected bool                            vdirAccessWrite           = false;
        protected bool                            vdirAccessSource          = false;  // Script source access
        protected bool                            vdirAccessScript          = true;   // Controls whether scripts may execute (Execute Permissions drop down)

        protected bool                            vdirAnonymousPasswordSync = false;  // $REVIEW (michion): this disabled IIS5 control of the anonymous pwd, but that ui is gone in IIS6?

        protected bool                            vdirBasicAuth             = false;  
        protected bool                            vdirMD5Auth               = false;
        protected bool                            vdirNTLMAuth              = false;
        protected bool                            vdirPassportAuth          = false;  // $REVIEW (michion): UI enforces exclusion of other  types with the selection of this


        protected int                             vdirBrowseFlags           = 0x3E;   




        /// <summary>
        /// This method is the 'top-level' Function that is responsible for performing any actions
        /// that the configurator needs to do in order to create the interface that it is designed
        /// to manage.
        ///
        /// In this case, since the configuration is the IIS configurator, it will create the IIS
        /// Virtual Site (VSite) and Virtual Directory (VDir) for the application.
        ///
        ///  Site Id
        ///  Site Name (?)
        ///  IP:PORT bindings
        ///
        /// </summary>
        public override bool Commit(IDictionary stateSaver)
        {
            string keyName = "W3SVC/" + SiteId.ToString();
            
            bool            exists   = false;
            ArrayList       conflicts = null;
            
            
            //-------------------------------------------------------------------------
            // Because some configurators create site\root level applications, we need
            // to create any application pools that they may need before we start
            // calling CreateVSite (which is where the root VDir and application would
            // be created).
            //
            CreateAppPool();
            

            //-----------------------------------------------------------------
            // CheckSiteExists() does a simple check to see if the site ID we
            // are supposed to use is already in use....
            //
            exists = CheckSiteExists();


            //-----------------------------------------------------------------
            // CheckSiteBindings() is a little more complex.  It scans through
            // the Server and Secure bindings of all IIS sites on this server
            // and compares them to the IP:Port binding that this interface
            // is supposed to occupy.  If there are conflicts, it records the
            // metabase path of the object and returns that list in an ArrayList
            //
            conflicts = CheckSiteBindings();



            if (!exists)
            {
                switch (conflicts.Count)
                {
                    case 0:     
                        //-------------------------------------------------------------------------
                        // Easy! no existing site and no conflicts.  Just create the site a we're
                        // done
                        //
                        CreateVSite();
                        break;


                    case 1:
                        //-------------------------------------------------------------------------
                        // Bad.  We want to create a new site but someone already has this binding
                        // in another site.  This is indicative of a configuration error
                        //
                        LogMessage("Error: Site bindings for " + keyName + " conflict with an existing site");
                        break;


                    default:
                        //-------------------------------------------------------------------------
                        // Really bad.  Not only does someone else have the binding we want, but 
                        // more than one site actually does, which means that there's already one
                        // site that isn't going to start even when we bail out here without doing
                        // anything (E.G.  It was broken before we got started)
                        //
                        LogMessage("Error: Site bindings for " + keyName + " conflict with MULTIPLE existing sites");
                        break;
                }
            }
            else
            {
                switch (conflicts.Count)
                {
                    case 0:     
                        //-------------------------------------------------------------------------
                        // The site we want to use exists but apparently doesn't have the binding
                        // that we want to use.  We're clear to add it to the existing site though
                        // because the binding isn't in use anywhere else
                        //
                        UpdateVSite();
                        break;


                    case 1:
                        if ((string)conflicts[0] == keyName)
                        {
                            //-------------------------------------------------------------------------
                            // The 'conflict' is actually with the site we want to expose the interface
                            // on, so this is actually OK.   In fact it means that the site already
                            // exposees the binding we want, so we don't have any site work to perform
                            //
                            //
                        }
                        else
                        {
                            //-------------------------------------------------------------------------
                            // The conflict is real because the binding we want is already on some other
                            // site.  This is indicative of a configuration error
                            //
                            LogMessage("Error: Additional Site bindings for " + keyName + " are already in use on an another site");
                        }
                        break;


                    default:
                        //-------------------------------------------------------------------------
                        // Really bad.  Not only does someone else have the binding we want, but 
                        // more than one site actually does, which means that there's already one
                        // site that isn't going to start even when we bail out here without doing
                        // anything (E.G.  It was broken before we got started)
                        //
                        LogMessage("Error: Site bindings for " + keyName + " conflict with MULTIPLE existing sites");
                        break;
                }
            }


            //-------------------------------------------------------------------------
            // Nothing fancy here, just create the VDir as specified
            // NOTE: If the VDir name is duplicated in two interfaces, this code does
            //       not currently perform any fancy merging as we do for sites.  It
            //       ends up being a simple case of last-one-wins
            //
            // $REVIEW (michion): Is there value in writing a VDir merge?
            //
            //
            CreateVDir();


            //-------------------------------------------------------------------------
            // Before we start up the site, fixup the .NET machine.config file with
            // some values more agreeable to our service
            //
            EditMachineConfig();

            //-------------------------------------------------------------------------
            // IIS6 create new sites in a stopped state.  So we have to go kick the 
            // site to get it running.
            //
            // $REVIEW (michion):  Is this a problem if we have VSite updates and 
            //                     VDir build/rebuilds going on while the site is still
            //                     active?
            //
            // $REVIEW (michion):  We could make this synchronous and wait for the 
            //                     state to go to running... that would be good for
            //                     identifying config errors that prevent the site from
            //                     running (though binding conflicts should already
            //                     be handled by us...)
            //
            StartVSite();

            return true;
        }
        




        public override bool UnCommit(IDictionary stateSaver)
        {
            // For now, we're going to do this the dumb way and just look for a matching siteId
            // Eventually this should be done by scanning through ALL the sites and checking 
            // the bound IP/Ports on them... 
            //

            string keyName = "W3SVC/" + SiteId;
            string vDirName = keyName + "/root/" + VdirName;

            DeleteVDir(vDirName);

            IIsWebServer.IIsWebServerCollection sites = IIsWebServer.GetInstances();
            foreach(IIsWebServer aSite in sites)
            {
                if (String.Compare(aSite.Name, keyName, true) != 0) continue;

                bool foundVdir = false;

                foreach(ManagementObject siteRelatedObject in aSite.GetRelated())
                {
                    //  The first vdir we find will be W3SVC/<num>/root.  The 'real' vdirs 
                    //  will be related/nested under this one.

                    if (siteRelatedObject.ClassPath.ClassName != "IIsWebVirtualDir") continue;

                    foreach(ManagementObject rootRelatedObject in siteRelatedObject.GetRelated())
                    {
                        if(rootRelatedObject.ClassPath.ClassName != "IIsWebVirtualDir") continue;
                        foundVdir = true;
                        break;
                    }

                    if(foundVdir) break;
                }

                //  Didn't find any virtual directories remaining, so it should
                //  be safe to remove the web site and the app pool.

                if (!foundVdir)
                {
                    DeleteVSite();
                }

                break;
            }
            
            DeleteAppPool();

            return true;
        }







        protected virtual IIsWebServerSetting CreateVSite()
        {
            ManagementScope mScope = IisManagementScope;

            string keyName = "W3SVC/" + SiteId.ToString();

            LogMessage("Creating VSite for " + keyName);


            //-----------------------------------------------------------------
            // This call is designed to check to ensure that the root metabase
            // node is configured to use the current version of ASP.NET for
            // newly created child nodes.  If the root node is not correctly
            // set it will force the 'installation' of the new version of 
            // ASP.NET using the aspnet_regiis.exe -i.  This will result in
            // an IISRESET as the utility completes its work, but once this
            // is done, subsequent calls will only check and confirm that the
            // version on the root node is correct (and not call regiis).
            // In addition, all subsequent Sites/Vdirs created will 'inherit'
            // the ASP.NET version which means that we won't have to call
            // aspnet_regiis.exe on them either (which means we don't invoke
            // any IISRESETs during subsequent setups --- a good thing for QFE
            // stories)
            //
            SetDotNetVersionOnVSite(null);
            

            if (!Directory.Exists(SitePath))
            {
                Directory.CreateDirectory(SitePath);
            }
    
            
            //-----------------------------------------------------------------
            // VSites are created using the IIsWebService object
            //
            IIsWebService webService = new IIsWebService(mScope, "W3SVC");
            webService.CreateNewSite(SitePath, ServerBindings, SiteName, SiteId);

            //-----------------------------------------------------------------
            // WMI tries to be nice and creates the /ROOT vdir for us 
            // automatically, but unfortunately, it is configured as an 
            // application as well.  Since we don't want things happening at
            // the root, we're going to neuter that  application immediately
            //
            IIsWebVirtualDir vDirObj = new IIsWebVirtualDir(mScope, keyName + "/root");
            vDirObj.AppDelete(true);


            //-----------------------------------------------------------------
            // Set some basic defaults on the site's VDir to ensure that the 
            // children can't default to anything bad
            //
            IIsWebVirtualDirSetting vDirSet = new IIsWebVirtualDirSetting(mScope, keyName + "/root");
            vDirSet.EnableDefaultDoc = false;
            vDirSet.DefaultDoc = "";
            vDirSet.CommitObject();


            

            //-----------------------------------------------------------------
            // I really really really hate WMI... this is cryptic enough in ADSI
            // (for some reason .Clear() does something different from looping
            // and calling .RemoveAt()), but at least this works.  By clearing
            // this out at the site object, the deletion should be 'inherited'
            // all the way down to the vdirs
            //
            DirectoryEntry site = new DirectoryEntry ("IIS://localhost/w3svc/" + SiteId.ToString());

            int cOldHeaders = site.Properties["HttpCustomHeaders"].Count;
            for (int idx = cOldHeaders-1; idx >= 0 ; idx--)
            {
                site.Properties["HttpCustomHeaders"].RemoveAt(idx);
            }

            site.Properties["LogFileDirectory"][0]  = IislogPath;
            site.Properties["LogFilePeriod"]   [0]  = "4";                  // 1=daily, 4=hourly rollover

            site.CommitChanges();




            //-----------------------------------------------------------------
            // Update this site to the correct version of .NET
            //
            SetDotNetVersionOnVSite(keyName);




            //-----------------------------------------------------------------
            // Now get the vSite object for return to the caller
            //
            IIsWebServerSetting vSite = new IIsWebServerSetting(mScope, keyName);

            return vSite;
        }




        //-----------------------------------------------------
        // This method shells out to aspnet_regiis.exe to set
        // the correct .NET version on a VSite.
        //
        // If keyName is supplied as null, then this method will check
        // the ASP.NET version on the metabase root node and reset it
        // so that all subsequent sites that are created with the correct
        // version.  This approach isn't perfect since it will result 
        // in an IIS reset the one (and only) time this version 
        // discrepancy is detected, 
        //  
        protected virtual void SetDotNetVersionOnVSite(string keyName)
        {
            // Xenon#119011
            // Here's the thing:  ASP.NET 2.0 installations are designed to be... nice
            // in that they don't reset the W3SVC root metabase node to use ASP.NET 2.0
            // (which would affect any sites/subnodes that might be inheriting their
            // setting rather than explicitly specifying which version of ASP.NET they 
            // use).  So what you end up with, is an IIS configuration that defaults to 
            // creating sites using the old v1.1.4322 of ASP.NET, even after installing 2.0
            // This isn't a problem, per se, since we can use aspnet_regiis.exe to set 
            // the ASP.NET version for any metabase subtree.  The complication comes from
            // aspnet_regiis.exe and it's propensity to perform W3SVC restarts when
            // you tweak a site (EG change it's ASP.NET version from v1.1 to v2.0).  We
            // want to avoid an IIS reset as much as possible (since it affects all
            // other IIS based services on a machine), so we'll put a simple check here
            // to determine if our default setting will require adjustment or not.

            // $REVIEW (michion): We _could_ error out here rather than perform an IIS reset
            //                    but this approach favors setup resiliancy over an accidental
            //                    IIS reset.... maybe this needs to be an OPS decision

            RegistryKey rk       = Registry.LocalMachine;
            RegistryKey rkSysEnv = rk.OpenSubKey("SOFTWARE\\Microsoft\\ASP.NET");


            // If we can't pull the ASP.NET node or version, the best we can do is
            // assume we have to manually (aspnet_regiis) set the ASP.NET version
            // on the site
            //
            if (rkSysEnv != null && rkSysEnv.GetValue("RootVer") != null)
            {
                // This is rich... the RTE and registry hold the .NET version in different formats...

                Version aspnetver = new Version(rkSysEnv.GetValue("RootVer").ToString());               // example value: "2.0.50727.0"
                Version clrver    = new Version(RuntimeEnvironment.GetSystemVersion().Substring(1));    // example value: "v2.0.50727"
                
                // Great... so the Version class can't do an equality check because the CLR version doesn't include a revision
                // which, I guess, sets the value to NULL and doesn't allow a match to a revision == 0.  So we do it the 
                // tedious way...
                //
                if ((aspnetver.Major == clrver.Major)  && (aspnetver.Minor == clrver.Minor) && (aspnetver.Build == clrver.Build))
                {
                    // We appear to have our root metabase node configured with the
                    // current version (IE matching the CLR).  So we should be
                    // able to bypass any aspnet_regiis activities and thereby
                    // avoid any IISReset activity.  Home, James!
                    return;
                }
            }
            else
            {
                LogMessage("ERROR: Unable to access REGKEY to determine default ASP.NET version, assuming a mismatch and calling aspnet_regiis.exe");
            }



            //
            //  First get the path to aspnet_regiis.exe
            //

            string exePath = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "aspnet_regiis.exe");
            if (!File.Exists(exePath))
            {
                LogMessage("File not found: " + exePath);
                return;
            }

            //
            //  Construct command line
            //

            string parms;

            if (keyName == null)
            {
                // According to the v2.0 usage, the -i parm is the correct one to reconfigure IIS to default to ASP.NET v2.0, but when you try to downgrade
                // a server to v1.1 using -i, it doesn't work.  That's probably something specific with downgrading, so I think using -i in the upgrade
                // case here is safe.  That's what I think....
                //
                parms = "-i";
                LogMessage("WARNING: Root metabase node is not configured for the current ASP.NET version.  This will be corrected and an IISRESET will occur");
            }
            else
            {
                parms =  "-s " + keyName;
                LogMessage("WARNING: Metabase defaulting is not in place!  (WHY?) Using aspnet_regiis to explicitly configure " + keyName);
            }

            ProcessStartInfo startInfo = new ProcessStartInfo(exePath, parms);
            startInfo.CreateNoWindow = true;
            startInfo.LoadUserProfile = true;
            Process p = Process.Start(startInfo);
            p.WaitForExit();

            return;
        }    




        protected virtual IIsWebServerSetting UpdateVSite()
        {
            ManagementScope mScope = IisManagementScope;

            int     idx       = 0;
            string  keyName   = "W3SVC/" + SiteId.ToString();
            
            LogMessage("Modifying VSite bindings for " + keyName);


            IIsWebServerSetting     vSite       = new IIsWebServerSetting(mScope, keyName);
            ManagementBaseObject[]  newBindings = null;


            if (vSite.ServerBindings != null)
            {
                newBindings = new ManagementBaseObject[vSite.ServerBindings.Length + 1];

                for (idx=0; idx < vSite.ServerBindings.Length; idx++)
                {
                    newBindings[idx] = vSite.ServerBindings[idx];
                }
            }
            else
            {
                idx = 0;
                newBindings = new ManagementBaseObject[1];
            }


            newBindings[idx]  = ServerBindings[0];

            vSite.ServerBindings = newBindings;

            return vSite;
        }
        



        

    
        protected virtual IIsWebVirtualDirSetting CreateVDir()
        {
            ManagementScope mScope = IisManagementScope;

            string keyName = VdirKeyName;

            if (VdirName == null || VdirName.Length == 0)
            {
                // If the VdirName property is returning null, we really don't want to be trying to 
                // create a metbase object wiht a key from that.  We're just going to bail without
                // any theatrics as certain types of configurators (DL/XTOU) will do this intentionally
                //
                return null;
            }

            LogMessage("Creating VDir bindings for " + keyName);

            DeleteVDir(keyName);
    
            if (!Directory.Exists(VdirPath))
            {
                Directory.CreateDirectory(VdirPath);
            }
    


            // NOTE: This was exceedingly painful to figure out... but it seems that
            //       since the IIsWebVirtualDir object is 'read-only', it has to be
            //       the one used to create a new instance.... i think...

            // $REVIEW (michion): For now, were going to recycle the site name
            // for the AppPool that we associate with this vdir application.  Ideally
            // in the future we will make this configurable from the configdb

            IIsWebVirtualDir virtualDir = IIsWebVirtualDir.CreateInstance();
    
            virtualDir.LateBoundObject["Name"] = keyName;
            virtualDir.CommitObject();



            //-----------------------------------------------------------------
            // AppCreate works much better if called after CommitObject()... if
            // called beforehand, it ends up missing important properties like
            // AppRoot!
            //
            virtualDir.AppCreate3(2, AppPoolName, false);   // 2 = Pooled

            
    
            //=================================================================
            // Configure the Virtual Directory
            //=================================================================
            IIsWebVirtualDirSetting vDirSet = new IIsWebVirtualDirSetting(mScope, keyName);
    
            vDirSet.AppFriendlyName = VdirName + " Application";
            vDirSet.Path0          = VdirPath;
            vDirSet.AccessExecute  = vdirAccessExecute;
            vDirSet.AccessRead     = vdirAccessRead   ;
            vDirSet.AccessWrite    = vdirAccessWrite  ;
            vDirSet.AccessSource   = vdirAccessSource ;
            vDirSet.AccessScript   = vdirAccessScript ;
            
            // $REVIEW (michion): isn't this redundant with the Access* flags?
            vDirSet.AccessFlags = 0x0201;
            vDirSet.DirBrowseFlags = vdirBrowseFlags;

            if (ImpersonateUser.Length > 0)
            {
                vDirSet.AuthAnonymous         = true;
                vDirSet.AnonymousUserName     = ImpersonateUser;
                vDirSet.AnonymousUserPass     = ImpersonatePass;
                vDirSet.AnonymousPasswordSync = vdirAnonymousPasswordSync;
            }

            vDirSet.AuthBasic        = vdirBasicAuth;
            vDirSet.AuthMD5          = vdirMD5Auth;
            vDirSet.AuthNTLM         = vdirNTLMAuth;
            vDirSet.AuthPassport     = vdirPassportAuth;

            vDirSet.CommitObject();
    
    


            return vDirSet;
        }
    
    


        protected virtual void StartVSite()
        {
            ManagementScope mScope = IisManagementScope;

            string  keyName = "W3SVC/" + SiteId.ToString();
            
            IIsWebServer     vSite       = new IIsWebServer(mScope, keyName);

            try
            {
                vSite.Start();
            }
            catch (System.Exception e)
            {
                // Any misconfiguration of the site can result in exceptions
                // being thrown when we try to start the site. 
                LogMessage("ERROR: Exception thrown when site " + keyName + " was started: " +  e);
            }

            return;
        }
        


        protected  virtual void CreateAppPool()
        {
            bool            fExists = false;
            ManagementScope mScope = IisManagementScope;

            string  keyName = "W3SVC/AppPools/" + AppPoolName;
            
            LogMessage("Creating AppPool for: " + AppPoolName);

            //--------------------------------------------------------------------
            // IIS 6 requires that in order for an Application Pool to run under
            // an identity, that account must be a member of the local machine's
            // IIS_IUSRS local group.  Regardless of the state of the App Pool 
            // itself, we'll modify the local group.
            //
            // $REVIEW (michion): we don't reverse this due to reference counting issues
            // $REVIEW (michion): this code has the potential to be optimized by
            //                    only executing the group.Invoke if the group membership
            // actually needs to be modified.  Unfortunately, I can't figure out an
            // easy way to test this.  The WindowsPrincipal.IsInRole() code will do this
            // exact test, but in order to create a WindowsIdentity for the user being
            // tested, you have to format the name in UPN format
            // (E.G. michion@redmond.corp.microsoft.com and note that michion@microsoft.com 
            // does NOT appear to be sufficient).  So that seems to me like it would require
            // an AD lookup which seems like we're adding potentially slow code in order
            // to speed up other code.  Not to mention that XBLOB accounts, being
            // local machine, would probably not work the same way either...
            //
            if (PoolImpersonate && ImpersonateUser.Length > 0)
            {
                if (!CheckIfUserIsMemberOfLocalGroup(ImpersonateUser, ImpersonatePass, "IIS_IUSRS"))
                {
                    DirectoryEntry localMachine = new DirectoryEntry("WinNT://" + ServerName);
                    DirectoryEntry group  = null;
    
                    string ldapUser = ImpersonateUser.Replace('\\', '/');
    
                    try
                    {
                        group = localMachine.Children.Find("IIS_IUSRS", "Group");
                    }
                    catch
                    {
                        throw new ApplicationException("Unable to find local group IIS_IUSRS");
                    }
                    
                    try
                    {
                        group.Invoke("Add", new Object[] {"WinNT://" + ldapUser});     // E.G. WinNT://test/uodb_user
                    }
                    catch
                    {
                        // $REVIEW (michion): assume failures are from adding a user already present
                    }
                }
            }


            //--------------------------------------------------------------------
            // In order for event logging to work properly, the accounts that are
            // impersonated in the App Pools may be called upon to create subkeys
            // in the registry to represent new event log sources/applications.  
            //
            // In order to ensure that the user account the app pool is running
            // has sufficient rights, we must set explicit ACLs to it for the registry
            // node, which .NET is horribly inadequate for.  As a result, we use
            // a setup utility DLL that encapsulates the functionality we want 
            // (strategically avoiding the need to marshall any complex data types)
            //

            if (PoolImpersonate && ImpersonateUser.Length > 0)
            {
                AddEventLogRegkeyAccess(ImpersonateUser);
                SetSystemTempFolderACL(ImpersonateUser, FOLDER_DACL_READEXEC);
            }
            else
            {
                AddEventLogRegkeyAccess("NETWORK SERVICE");
            }
            


            //--------------------------------------------------------------------
            // WMI will let you instantiate an object even though there isn't
            // an actual WMI behind it.  So the only way to determine if something
            // is there is to either catch the exception when you try to access 
            // properties off the object, or search through an enumeration
            //
            // $REVIEW (michion):  For some reason my enumeration test code stopped
            // working and I can't enum app pools?  Have to resort to exception
            // catching
            //
            IIsApplicationPoolSetting pool = new IIsApplicationPoolSetting(mScope, keyName);

            try
            {
                if (pool.Name == keyName)
                {
                    fExists = true;
                }

            }
            catch (System.IO.DirectoryNotFoundException)
            {
            }



            //--------------------------------------------------------------------
            // If we couldn't find an app pool, then we're on the hook to create 
            // one
            //
            // $REVIEW (michion): Probably shouldn't rely on default settings
            // that we get on create here.  The defaults are probably coming from
            // something that could be hand tweaked to mess things up
            //
            if (!fExists)
            {
                pool = IIsApplicationPoolSetting.CreateInstance();
                pool.LateBoundObject["Name"]   = keyName;
            }

            if (PoolImpersonate && ImpersonateUser.Length > 0)
            {
                pool.AppPoolIdentityType = 3;
                pool.WAMUserPass = ImpersonatePass;
                pool.WAMUserName = ImpersonateUser;
            }
            else
            {
                pool.AppPoolIdentityType = 2;
                pool.WAMUserPass = "";
                pool.WAMUserName = "";
            }

            //  If a queue length override was specified for this interface,
            //  then set it.
            if (HasRequestQueueLength)
            {
                pool.AppPoolQueueLength = RequestQueueLength;
            }

            pool.ManagedPipelineMode = IIsApplicationPoolSetting.ManagedPipelineModeIntegrated;
            pool.Enable32BitAppOnWin64 = IntPtr.Size == 4;
            pool.PeriodicRestartTime = 0;
            pool.IdleTimeout         = 0;

            pool.CommitObject(); 


            // everything above was done using the old IIS 6 object model. a
            // few new IIS 7 properties require us to use a different  model

            ManagementClass applicationPoolClass = new ManagementClass(@"\\.\root\WebAdministration", "ApplicationPool", null);
            ManagementObjectCollection applicationPools = applicationPoolClass.GetInstances();

            foreach (ManagementObject applicationPool in applicationPools)
            {
                string name = (string)applicationPool.GetPropertyValue("Name");
                if (! name.Equals(AppPoolName, StringComparison.InvariantCultureIgnoreCase)) continue;

                ManagementBaseObject processModel = (ManagementBaseObject) applicationPool.GetPropertyValue("ProcessModel");
                processModel.SetPropertyValue("LoadUserProfile", loadUserProfile);
                applicationPool.SetPropertyValue("ProcessModel", processModel);

                applicationPool.Put();
                break;
            }
    
            //--------------------------------------------------------------------
            // Platform#20196
            // It seems that IIS can sometimes work too fast and starts the app 
            // pool before the password is set (!?!).  For whatever reason, it
            // appears that cycling the app pool with a brief pause seems to
            // help matters...  blech
            //
            // @@TODO -- Need to verify if this is still needed, as the WMI code in IIS7 isn't quick about updating the
            // object (jelien)
            //IIsApplicationPool pool2 = new IIsApplicationPool(mScope, keyName);
            //pool2.Stop();
            //Thread.Sleep(1000);
            //pool2.Start();

            return;
        }
        



        /* XomIisConfigurator::EditMachineConfig
         * -------------------------------------
         * This method locates uses the MachineConfigEditor class defined in
         * MachineConfig.cs to perform some standard tweaks to the .NET
         * machine.config.  The editor attempts to be 'additive' in nature, 
         * IE it will try to ensure that the most common denominator of a
         * setting is used.  If a max value is being specified, it will only
         * modify the setting if the value being specified is greater than 
         * one that already exists.  This is necessary since the machine.config
         * is 'shared' amongst all processes on a server
        */
        protected virtual void EditMachineConfig()
        {
            MachineConfigEditor mce = new MachineConfigEditor();

            mce.SetProcessModel();
            mce.SetPerfCtrFileMapSize();
            mce.ClearVersionHeader();
            // [darrenan] .NET 2.0 does not like this so commenting it out until we have
            // a correct fix for .NET 2.0
            //mce.SetHttpContinue(false);
            
            mce.Commit();
            
            return;
        }
        

        


    
        protected virtual void DeleteVSite()
        {
            string keyName = "W3SVC/" + SiteId.ToString();
            // LogMessage("Deleteing web server at " + keyName);
    
            ManagementScope mScope = IisManagementScope;
            IIsWebServerSetting webServerSetting = new IIsWebServerSetting(mScope, keyName);
    
            try
            {
                webServerSetting.Delete();
            }
            catch (System.IO.DirectoryNotFoundException)
            {
                // The key did not exist. ignore the exception
            }
        }
    
    
    
        protected virtual void DeleteVDir(string keyName)
        {
            ManagementScope mScope = IisManagementScope;
            IIsWebVirtualDirSetting virtualDirSetting = new IIsWebVirtualDirSetting(mScope, keyName);
            
            LogMessage("Deleting VDir: " + keyName);
            try
            {
                virtualDirSetting.Delete();
            }
            catch (System.IO.DirectoryNotFoundException)
            {
                // The virtual directory did not exist. ignore the exception
                LogMessage("Exception Deleting VDir: " + keyName);
            }
        }
    

        protected virtual void DeleteAppPool()
        {
            DirectoryEntry  pools = new DirectoryEntry("IIS://localhost/w3svc/AppPools");

            //We cant remove fromteh collection, while Enumerating over it. 
            //Hence we use an additional object to store the removal candidates
            List<DirectoryEntry> removals = new List<DirectoryEntry>(); 
            foreach (DirectoryEntry pool in pools.Children)
            {
                if (pool.Name == AppPoolName)
                {
                    try
                    {
                        object[] rgApplications = (object [])pool.Invoke("EnumAppsInPool", null);

                        if (rgApplications.Length == 0)
                        {
                            LogMessage("Deleting Application pool: " + pool.Name);
                            removals.Add(pool); 
                        }
                        else
                        {
                            LogMessage("Application pool has " + rgApplications.Length + " remainin references, skipping delete");
                        }
                    }
                    catch (Exception ex)
                    {
                        LogMessage("Failed in EnumerateApplicationsInPool with the following exception: \n" + ex.ToString());
                        return;
                    }

                    break;
                }
            }
            foreach (Object aPool in removals)
            {
                pools.Children.Remove( (DirectoryEntry) aPool);
            }


        }







        public virtual string SiteName
        {
            get
            {
                if (siteName == null)
                {
                    siteName = Interface.VSite;
                }

                if (siteName == null)
                {
                    LogMessage("WARNING: SiteName requested on an interface that did not have a populated vc_site column.");
                    siteName = "";
                }

                return siteName;
            }
        }
    

        public virtual string AppPoolName
        {
            get
            {
                if (String.IsNullOrEmpty(VdirName))
                {
                    return SiteName;
                }
                else
                {
                    return  SiteName + "-" + VdirName;
                }
            }
        }
    

        public virtual int SiteId
        {
            get
            {
                if (siteId == 0)
                {
                    siteId = Interface.VSiteId;
                }

                if (siteId == 0)
                {
                    LogMessage("WARNING: SiteId requested on an interface that did not have a non-zero i_vsite_id column.");
                }

                return siteId;
            }
        }


        public virtual string SitePath
        {
            get
            {
                if (sitePath.Length == 0)
                {
                    // $REVIEW (michion): Need to guard against non-standard file placements.  This code will
                    // throw an exception if we back up too far
                    sitePath = Directory.GetParent(assembly.Location).Parent.Parent.FullName;
                }
                return sitePath;
            }
        }
    

        public virtual string VdirPath
        {
            get
            {
                if (vdirPath.Length == 0)
                {
                    vdirPath = Directory.GetParent(assembly.Location).Parent.FullName;
                }
                return vdirPath;
            }
        }


        public virtual string VdirName
        {
            get
            {
                if (vdirName == null)
                {
                    vdirName = Interface.VDir;
                }

                if (vdirName == null)
                {
                    LogMessage("WARNING: VdirName requested on an interface (" + Interface.Interface + ") that did not have a populated vc_vdir column.");
                    vdirName = "";
                }

                return vdirName;
            }
        }

        public virtual string VdirKeyName
        {
            get
            {
               return ConstructVdirKeyName(VdirName);
            }
        }

        protected string ConstructVdirKeyName(string vdir)
        {
            return "W3SVC/" + SiteId.ToString() + "/root/" + vdir;
        }

        public virtual string ImpersonateUser
        {
            get
            {
                if (impersonateUser == null)
                {
                    impersonateUser = (Interface.Username == null) ? "" : Interface.Username;
                }
                    
                return impersonateUser;
            }
        }
    

        public virtual string ImpersonatePass
        {
            get
            {
                if (ImpersonateUser.Length > 0)
                {
                     if (impersonatePass == null)
                     {
                         CSetupSecureResolver decoder = new CSetupSecureResolver();

                         string  cfgdbPassword = Interface.Password;

                         impersonatePass = decoder.UserSecret(cfgdbPassword);
                     }

                     return impersonatePass;
                }
                else
                    return "";
            }
        }
    

        public virtual ManagementScope IisManagementScope
        {
            get
            {
                if (iisManagementScope == null)
                {
                    ConnectionOptions cnOpts = new ConnectionOptions();
    
                    iisManagementScope = new ManagementScope("\\\\.\\root\\MicrosoftIISv2", cnOpts);
                    iisManagementScope.Connect();
                }
                return iisManagementScope;
            }
        }


        public virtual ManagementBaseObject[] ServerBindings
        {
            get
            {
                if (serverBindings == null)
                {
                    serverBindings = new ManagementBaseObject[1];

                    ServerBinding binding = ServerBinding.CreateInstance();
        
                    if (String.Compare(Config.Environment, "XBLOB", true) != 0)
                    {
                        binding.IP        = Interface.IPAddressString;
                    }
                    else
                    {
                        // For Xblobs, if we don't bind an IP address, then life will be 
                        // much better if the IP address changes. Some people use DHCP for 
                        // convenience, and mapping all the IIS sites to the new IP 
                        // address (when it changes) is the most painful part. I can't 
                        // think of any reason why we couldn't bind to all IPs on the 
                        // Xblob... can you?
                        binding.IP        = "";
                    }

                    binding.Hostname  = "";
                    binding.Port      = Interface.Port.ToString();

                    serverBindings[0] = binding.LateBoundObject;
                }

                return serverBindings;
            }
        }

        public virtual string ServerBindingString
        {
            get
            {
                if (String.Compare(Config.Environment, "XBLOB", true) == 0)
                {
                    // For Xblobs, if we don't bind an IP address, then life will be 
                    // much better if the IP address changes. Some people use DHCP for 
                    // convenience, and mapping all the IIS sites to the new IP 
                    // address (when it changes) is the most painful part. I can't 
                    // think of any reason why we couldn't bind to all IPs on the 
                    // Xblob... can you?
                    return ":" + Interface.Port.ToString() + ":";
                }
                else
                {
                    return Interface.IPAddressString + ":" + Interface.Port.ToString() + ":";
                }
            }
        }

        public virtual bool PoolImpersonate
        {
            get
            {
                return true;
            }
        }

        public virtual bool HasRequestQueueLength
        {
            get
            {
                return (Interface.Info1 != null);
            }
        }

        public virtual int RequestQueueLength
        {
            get
            {
                if (Interface.Info1 == null)
                    throw new System.InvalidOperationException("Usage:  Call HasRequestQueueLength first to determine if there is an override specified for this interface.");

                int ret = Int32.Parse(Interface.Info1);
                return ret;
            }
        }
    

    

        /* XomIisConfigurator::CheckSiteExists
         * -----------------------------------
         * This method is responsible for determining if the site specified
         * for this configurator (SiteId) already exists
         *
         * Returns:  true - site with id SiteId already exists
         *          false - not
         *
        */
        protected virtual bool CheckSiteExists()
        {
            ManagementScope         mScope   = IisManagementScope;
    
            string keyName = "W3SVC/" + SiteId.ToString();
    
            IIsWebServerSetting.IIsWebServerSettingCollection sites = IIsWebServerSetting.GetInstances();
    
            foreach(IIsWebServerSetting aSite in sites)
            {
                if (String.Compare(aSite.Name, keyName, true) == 0)
                {
                    return true;
                }
            }
    
            return false;
        }
    
    
    
        /* XomIisConfigurator::CheckSiteBindings
         * -------------------------------------
         * This method compares the current configurators IP:Port specification
         * against the bindings of all the other sites on the machine currently
         * and constructs an ArrayList of all those entries that conflict with
         * it.  
         *
         * NB: The algorithm here follows the IIS interpretation of the binding
         *     info, namely that an empy IP setting indicates 
         *     "* All unassigned *"
         *
         * NB: The behavior of the IIS Manager MMC snapin is a little 
         *     misleading because when a site has no serverBindings, it
         *     displays * All unassigned * and port 80.  It displays the same
         *     when a server binding has "" for an IP and 80 for a port. So
         *     though the UI might suggest a conflict, there really isn't 
         *     one.  This method will not consider this condition to be a 
         *     conflict because it will not enumerate a non-existing binding
         *     in the first place, and thus cannot consider it for testing
         *
         * Returns:  an ArrayList of strings containg the metabase paths of
         *           all sites whose bindings conflict with the IP:Port
         *           specification that this configurator wants to use
        */
        protected virtual ArrayList CheckSiteBindings()
        {
            string     targetIP   = ServerBindings[0]["IP"].ToString();
            string     targetPort = ServerBindings[0]["Port"].ToString();
            string     checkIP;
            string     checkPort;
    
            ArrayList  result  = new ArrayList(0);
    
            //-----------------------------------------------------------------
            // Pull up a collection of site setting objects for analysis
            //
            IIsWebServerSetting.IIsWebServerSettingCollection sites = IIsWebServerSetting.GetInstances();
    
            foreach(IIsWebServerSetting aSite in sites)
            {
                if (aSite.ServerBindings != null)
                {
                    foreach (ManagementBaseObject checkBinding in aSite.ServerBindings)
                    {
                        checkIP   = "";
                        checkPort = "";

                        try
                        {
                            checkIP   = checkBinding["IP"].ToString();
                            checkPort = checkBinding["Port"].ToString();
                        }
                        catch (System.Exception)
                        {
                            // This is a safeguard... I've not seen a serverBinding
                            // come back in a weird state like the secureBindings
                            // can (see below) but no harm in guarding the code
                        }

                        //-----------------------------------------------------
                        // Truth be told, I haven't encountered these errors
                        // from the serverBindings collection, only the secure
                        // ones being processed below.  But if there's a chance
                        // that the WMI code behind them is the same, then it 
                        // probably is worth guarding against the same possible
                        // behaviors (can't hurt)
                        //
                        if (checkPort.Length == 0 && checkIP.Length == 0)
                            continue;

                        if (checkPort.EndsWith(":"))
                        {
                            char [] trimchar = {':'};
                            checkPort = checkPort.Trim(trimchar);
                        }
                        
                        // LogMessage("Comparing to serverBinding: " + aSite.Name + " @ [" + checkIP + "]:[" + checkPort + "]  compared to [" + targetIP + "]:[" + targetPort + "]");
                        if (targetIP == "" || checkIP == "" || targetIP == checkIP)
                        {
                            if (targetPort == checkPort)
                            {
                                result.Add(aSite.Name);
                            }
                        }
                    }
                }

                if (aSite.SecureBindings != null)
                {
                    foreach (ManagementBaseObject checkBinding in aSite.SecureBindings)
                    {
                        checkIP   = "";
                        checkPort = "";

                        try
                        {
                            checkIP   = checkBinding["IP"].ToString();
                            checkPort = checkBinding["Port"].ToString();
                        }
                        catch (System.Exception)
                        {
                            // Dunno why but somtimes, i think when there are no bindings
                            // an object gets returned with a "" IP and a null Port.
                            // to save on headaches, just default bad values to ""
                            // and eat the exceptions
                        }
                        

                        //-----------------------------------------------------
                        // WMI provider is F'd up.  It returns the Port of a secure
                        // binding with a trailing colon!  It doesn't do this for
                        // unsecured bindings, so who knows what's going on over 
                        // there...
                        //
                        if (checkPort.Length == 0 && checkIP.Length == 0)
                            continue;

                        if (checkPort.EndsWith(":"))
                        {
                            char [] trimchar = {':'};
                            checkPort = checkPort.Trim(trimchar);
                        }

                        
                        // LogMessage("Comparing to secureBinding: " + aSite.Name + " @ [" + checkIP + "]:[" + checkPort + "]  compared to [" + targetIP + "]:[" + targetPort + "]");
                        if (targetIP == "" || checkIP == "" || targetIP == checkIP)
                        {
                            if (targetPort == checkPort)
                            {
                                result.Add(aSite.Name);
                            }
                        }
                    }
                }
            }
    
           return result;
        }




        /* XomIisConfigurator::GetAspnetIsapiPath
         * -------------------------------------
         * This method locates, in the W3SVC root node's ScriptMaps property,
         * the DLL path for an ISAPI extension
         *
         * Returns:  a string containing the path to the DLL assigned to the
         *           specified extension.   If no mapping was found, a null
         *           will be returned.
        */
        protected virtual string  GetW3SVCIsapiExtensionPath(string extension)
        {
            DirectoryEntry w3svc = new DirectoryEntry ("IIS://localhost/w3svc");

            Array       rootmaps;
            string []   mapFields;
            
            rootmaps = (Array) w3svc.Properties["ScriptMaps"].Value;
                
            foreach(Object aMap in rootmaps)
            {
                if (aMap.GetType() != typeof(System.String))
                    continue;   // $REVIEW (michion):  Assert instead?

                char []  delimiter = {','};
                string aMapString = (string) aMap;

                mapFields = aMapString.Split(delimiter, 30);

                if (mapFields.Length <4)
                    continue; // line doesn't appear to be formatted correctly.  Ignore it

                if (mapFields[0].ToLower() == extension.ToLower())
                {
                    return mapFields[1];
                }
            }

            return null;
        }


        protected virtual string GetAspNetDllPath()
        {
            string exePath = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "aspnet_isapi.dll");
            if (!File.Exists(exePath))
            {
                LogMessage("GetAspNetDllPath: File not found: " + exePath);
                return null;
            }
            return exePath;
        }


        protected virtual bool EnableIsapiExtension(string newExtName, string newExtFile)
        {
            string []                   fields;

            bool                        found   = false;
            bool                        enabled = false;

            DirectoryEntry w3svc = new DirectoryEntry ("IIS://localhost/w3svc");

                
            foreach(Object ext in w3svc.Properties["WebSvcExtRestrictionList"])
            {
                if (ext.GetType() != typeof(System.String))
                {
                    Console.WriteLine("Not a string?");
                    continue;   // $REVIEW (michion):  Assert instead?
                }

                char []  delimiter = {','};
                string extString = (string) ext;

                fields = extString.Split(delimiter, 30);

                if (fields.Length < 5)
                    continue; // line doesn't appear to be formatted correctly.  Ignore it

                if (fields[1].ToLower() == newExtFile.ToLower())
                {
                    found = true;

                    if (fields[0] == "1")
                        enabled = true;
                }
            }


            if (!found) 
            {
                // $REVIEW (michion): Dunno what the 3rd parameter ('1') is for, but UI created extensions
                //                    seem to get this value, so we'll emulate
                //
                w3svc.Properties["WebSvcExtRestrictionList"].Add("1," + newExtFile + ",1," + newExtName + "," + newExtName);
                w3svc.CommitChanges();
            }
            else
            {
                if (!enabled) 
                {
                    // $REVIEW (michion): Should we enable an existing extension mapping if it is currently disabled?
                }
            }

            return !found;
        }





        protected virtual bool EnableMimeExtension(DirectoryEntry site, string newExtName, string newMimeType)
        {
            IISOle.IISMimeType      oExisting   = null;
            PropertyValueCollection pvcMimeMap  = site.Properties["MimeMap"];
            
            foreach ( IISOle.IISMimeType o in pvcMimeMap)
            {
                if (o.Extension.ToUpper() == newExtName.ToUpper())
                    oExisting = o;
            }

            if (oExisting != null)
            {
                pvcMimeMap.Remove(oExisting);
            }

            IISOle.MimeMapClass newMap = new IISOle.MimeMapClass();
            newMap.Extension = newExtName;
            newMap.MimeType = newMimeType;
            
            pvcMimeMap.Add(newMap);

            return true;
        }







        [DllImport("advapi32.dll", SetLastError=true, CharSet=CharSet.Unicode)]
        static extern bool LogonUser(string userName, string domain, string password, int logonType, int logonProvider, ref IntPtr accessToken);

        [DllImport("Kernel32", SetLastError=true)]
        static extern bool CloseHandle( IntPtr handle );


        const int LOGON32_PROVIDER_DEFAULT  = 0;
        const int LOGON32_LOGON_NETWORK     = 3;

        static string cacheUser     = null;
        static string cacheGroup    = null;
        static bool   cacheResult   = false;


        private static bool CheckIfUserIsMemberOfLocalGroup(string userspec, string pass, string group)
        {
            bool    result      = false;
            IntPtr  accessToken = IntPtr.Zero;


            // This is a little application specific, but we recognize here that this check is 
            // only going to be called by the setup code, which means the caching is intended to 
            // optimize the code by preventing unnecessary calls to try to add the impersonating
            // user to the IIS_IUSRS group (which involves a very expensive .Invoke which kills our
            // perf).  So we only cache sucessful results because we know that we have no setup
            // code that REMOVES a user from a group once added.
            // 
            if ((cacheUser == userspec) && (cacheGroup == group) && cacheResult)
            {
                return true;
            }


            int idxDelimiter = userspec.IndexOf("\\");
            string sDomain = (idxDelimiter > 0) ? userspec.Substring(0, idxDelimiter) : ".";
            string sUser   = (idxDelimiter > 0) ? userspec.Substring(idxDelimiter+1) : userspec;


            bool success = LogonUser(sUser,sDomain,pass,LOGON32_LOGON_NETWORK, LOGON32_PROVIDER_DEFAULT, ref accessToken);


            if(!success)
            {
                string  errText = String.Format("LogonUser for {0} failed with error {1}", userspec,  Marshal.GetLastWin32Error());
                throw new System.Exception(errText);
            }
            else
            {
                try
                {
                    WindowsIdentity     wi = new WindowsIdentity(accessToken);
                    WindowsPrincipal    wp = new WindowsPrincipal(wi);
    
                    result = wp.IsInRole(group);

                    if (result)
                    {
                        cacheUser   = String.Copy(userspec);
                        cacheGroup  = String.Copy(group);
                        cacheResult = result;
                    }
                }
                finally
                {
                    CloseHandle(accessToken);
                }
            }

            return result;
        }

    }




    //=============================================================================================
    //=============================================================================================
    //=============================================================================================
    public class CertImpXAPI
    {
        #region Crypto API imports
  
        [DllImport("certimpx.dll", CharSet=CharSet.Unicode)] 
        public static extern string ImportCompletePFX(
                                    string  szCertPath,
                                    string  szCertPassword,
                                    bool    importClientCertInSystemStore
                                    );

        [DllImport("certimpx.dll", CharSet=CharSet.Unicode)] 
        public static extern string ImportCompleteSTL(
                                    string  szCertPath
                                    );

        [DllImport("certimpx.dll", CharSet=CharSet.Unicode)] 
        public static extern Int32  ImportCompleteP7B(
                                    string  szCertPath
                                    );

        #endregion    
    }

    // IIS + SSL installer that creates two virtual directories for the XCBK site.
    // Both virtual directories point to the same physical, they vary in authentication
    // modes.
    public class XomIisConfiguratorXCBK : XomIisConfiguratorSSL
    {
        public override bool UnCommit(IDictionary stateSaver) 
        {
            DeleteVDir(ConstructVdirKeyName(SecondaryVdirName));

            return base.UnCommit(stateSaver);
        }

        protected virtual void ResetSecondaryVDir()
        {
            DirectoryEntry vRoot = new DirectoryEntry("IIS://localhost/w3svc/" + SiteId.ToString() + "/root/" + SecondaryVdirName);

            //-----------------------------------------------------------------
            // Set the AccessSSLFlags to 360 = 0x168 = 
            // AccessSSL | AccessSSL128 | AccessSSLRequireCert | NegotiateCert
            // which should force the use of SSL and 128 bit encryption,
            // respectively 
            //
            vRoot.Properties["AccessSSLFlags"][0] = "360";

            //-----------------------------------------------------------------
            // Set the Authorization to 1 (Anonymous)
            //
            vRoot.Properties["AuthFlags"][0] = "1";

            ConfigureImpersonation(vRoot);

            vRoot.CommitChanges();
        }

        protected void ConfigureImpersonation(DirectoryEntry vRoot)
        {
            //-----------------------------------------------------------------
            // Now, if a user is to be impersonated, we want to set the default
            // logon domain to match the domain prefix of that user (this is
            // because SPS doesn't send the domain prefix to us in its request
            // so we have to provide it)
            //
            if (ImpersonateUser.Length > 0) {
                int idxDelimiter = ImpersonateUser.IndexOf("\\");

                string sDomain = (idxDelimiter > 0) ? ImpersonateUser.Substring(0, idxDelimiter) : "";
                string sUser = (idxDelimiter > 0) ? ImpersonateUser.Substring(idxDelimiter + 1) : ImpersonateUser;

                if (sDomain.Length > 0)
                    vRoot.Properties["DefaultLogonDomain"][0] = sDomain;


                //-----------------------------------------------------------------
                // XCBK needs (for some reason) permissions in the system's temp
                // directory (prolly for some SPS stuff) so we're going to 
                // give the ImpersonateUser account read/write permissions in the
                // SYSTEM's TEMP and TMP directories
                //
                SetSystemTempFolderACL(ImpersonateUser, FOLDER_DACL_MODIFY);
            }
        }

        protected override IIsWebServerSetting CreateVSite() 
        {
            IIsWebServerSetting result;

            result = base.CreateVSite();

            if (String.Compare(Config.Environment, "XBLOB", true) != 0)
            {
               // CRL must be disabled for SNOT
               DisableCRL();
            }

            return result;
        }

        private void DisableCRL() 
        {
            Context.LogMessage("Disabling CRL Checking for Binding: " + ServerBindingString);

            // CRL disabling logic copied from XomSslGatewayConfigurator

            try 
            {
                using (HttpApi httpapi = new HttpApi()) 
                {
                    StringBuilder strLog = new StringBuilder();
                    try 
                    {
                        // The binding string may look like any of these:
                        // :443
                        // 10.10.10.10:443
                        // 0.0.0.0:443
                        //
                        // So we need to handle that.

                        string[] parts = ServerBindingString.Split(new char[] { ':' });
                        IPAddress ip;
                        short port;
                        if (!IPAddress.TryParse(parts[0], out ip)) {
                            ip = IPAddress.Parse("0.0.0.0");
                        }
                        if (!short.TryParse(parts[1], out port)) {
                            port = 0;
                        }

                        httpapi.ChangeCrlChecking(ip, port, false, strLog);

                        
                    }
                    finally 
                    {
                        Context.LogMessage("Output from HttpApi.ChangeCrlChecking:");
                        Context.LogMessage(strLog.ToString());
                    }
                }
            }
            catch (Exception e) 
            {
                Context.LogMessage("Exception while disabling CRL checking: " + e.ToString());
                throw;
            }
        }

        protected override IIsWebVirtualDirSetting CreateVDir() {
            Context.LogMessage("Installing Secondary Virtual Directory");
            
            vdirName = SecondaryVdirName;

            base.CreateVDir();

            Context.LogMessage("Installing Primary Virtual Directory");

            ResetSecondaryVDir();

            vdirName = PrimaryVdirName;

            // the result is currently not consumed [problems may rise if that changes]
            return base.CreateVDir();
        }

        private const string SecondaryVdirName = "snot";

        public string PrimaryVdirName 
        {
            get 
            {
                return base.VdirName;
            }
        }

        // Only one app-pool created, share the primary among both vdirs
        public override string AppPoolName
        {
            get 
            {
                if (string.IsNullOrEmpty(PrimaryVdirName))
                {
                    return SiteName;
                }
                else
                {
                    return SiteName + "-" + PrimaryVdirName;
                }
            }
        }

        public override string VdirName 
        {
            get 
            {
                if (null == vdirName)
                    vdirName = base.VdirName;

                return vdirName;
            }
        }

        private string vdirName;
    }

    //=============================================================================================
    //=============================================================================================
    //=============================================================================================
    public class XomIisConfiguratorSSL  :  XomIisConfigurator
    {
        Byte[]      sslCertHash             = null;
        string      sslInfoIdentifier       = null;
        string      sslCertFilePath         = null;
        string      sslCertFilePassword     = null;


        public virtual string SSLInfoIdentifier
        {
            get
            {
                if (sslInfoIdentifier == null)
                {
                     sslInfoIdentifier = Interface.Info1;
                }

                return sslInfoIdentifier;
            }
        }
    

        public virtual Byte[] SSLCertHash
        {
            get
            {
                string  szCertHash;

                if (sslCertHash == null)
                {
                    // Call our custom certimpx.dll to have the 
                    szCertHash = CertImpXAPI.ImportCompletePFX(SSLCertFilePath, SSLCertFilePassword, true);

                    if (szCertHash == null)
                    {
                        throw new ApplicationException("Unable to import SSL certificate from " + SSLCertFilePath);
                    }

                    sslCertHash = ByteConvert.FromString(szCertHash);
                }

                return sslCertHash;
            }
        }

      

        public virtual string SSLCertFilePath
        {
            get
            {
                if (sslCertFilePath == null)
                {
                    CSetupSecureResolver decoder = new CSetupSecureResolver();

                    sslCertFilePath = decoder.SSL_PFXFilePath(SSLInfoIdentifier);
                }
										
                return sslCertFilePath;
            }
        }

      
        public virtual string SSLCertFilePassword
        {
            get
            {

                if (sslCertFilePassword == null)
                {
                    CSetupSecureResolver decoder = new CSetupSecureResolver();

                    sslCertFilePassword = decoder.SSL_Secret(SSLInfoIdentifier);
                }
										
                return sslCertFilePassword;
            }
        }

        public override bool HasRequestQueueLength
        {
            get { return false; }
        }

        public override int RequestQueueLength
        {
            get { return DEFAULT_REQUEST_QUEUE_LENGTH; }
        }

        protected override IIsWebServerSetting CreateVSite()
        {
            // $REVIEW (michion): For now use the base site creation logic (WMI)
            base.CreateVSite();



            // $REVIEW (michion): This currently takes advantage of the knowledge that the only
            // component that uses this configurator is the XCBK.  Because that component has a
            // known issue which requires the Application log's CustomSD key (in the registry) to
            // be modified (presumably so that the impersonated user can write to the application
            // event log) 
            //             
            // This may be an issue with ALL iis components that impersonate, but for M3 we have
            // a lot of those componets running as uodb_user with domain admin (and thuse local 
            // machine admin) rights, so we may not be seeing this.
            //
            if (ImpersonateUser.Length > 0)
            {
                try
                {
                    GrantCustomSDAccess("Application",  0x0002);
                }
                catch
                {
                    LogMessage("ERROR: Failed to grant CustomSD access to Application log for " + ImpersonateUser + ".  Event logging may fail for this component");
                }
            }


            // The SSL file name and password should be stored in the site.xml under an identifier
            // that is specified in the vc_info1 column of the interface.  The one exception that
            // we allow for is XBLOB (which doesn't support SSL since the certs would have to be
            // custom generated), so if the vc_info1 column is blank in an XBLOB scenario, we won't
            // complain
            //
            if (SSLInfoIdentifier == null || SSLInfoIdentifier == "")
            {
                if (String.Compare(Config.Environment, "XBLOB", true) != 0)
                    throw new ApplicationException("Could not locate SSL certificate information in vc_info1 for interface '" + Interface.Interface);
                else
                    LogMessage("Warning: SSLInfoIdentifier was not found in vc_info1.  This is being ignored because config indicates this is an XBLOB environment");
            }
            else
            {
                // If the vc_info1 field is present, then we should be able to import
                // the specified SSL cert and bind it to our site

                // $REVIEW (michion): and then customize it using ADSI
                SetSSLCertHash();
                ResetSecureBindings();
                ResetRootVDir();
            }

            return null;
        }

        protected virtual void ResetSecureBindings()
        {
            string  binding;

            //-----------------------------------------------------------------
            // The site should already be created, but since we used WMI, the
            // secure bindings are not set.  To correct this, we'll use ADSI
            // to clear the serverBindings and set the secureBindings to match
            // the interface spec.
            //
            // $REVIEW (michion): Note that .Clear() seems to leave a :80: 
            //                    binding.  Not sure if that's bad or not.  In
            //                    the old setup scripts, we used to nuke the
            //                    attribute entirely
            //
            DirectoryEntry site = new DirectoryEntry ("IIS://localhost/w3svc/" + SiteId.ToString());

            binding = Interface.IPAddressString + ":" + Interface.Port.ToString() + ":";

            site.Properties["ServerBindings"].Clear();
            site.Properties["SecureBindings"].Add(binding);

            site.CommitChanges();
        }


        protected virtual void  ResetRootVDir()
        {
            DirectoryEntry vRoot = new DirectoryEntry ("IIS://localhost/w3svc/" + SiteId.ToString() + "/root");

            //-----------------------------------------------------------------
            // Set the AccessSSLFlags to 268 = 0x108 = AccessSSL | AccessSSL128
            // which should force the use of SSL and 128 bit encryption,
            // respectively
            //
            vRoot.Properties["AccessSSLFlags"][0] = "264";



            //-----------------------------------------------------------------
            // Set the Authorization to 2, which should be basic auth
            //
            vRoot.Properties["AuthFlags"][0] = "2";

            //-----------------------------------------------------------------
            // Now, if a user is to be impersonated, we want to set the default
            // logon domain to match the domain prefix of that user (this is
            // because SPS doesn't send the domain prefix to us in its request
            // so we have to provide it)
            //
            if (ImpersonateUser.Length > 0)
            {
                int idxDelimiter = ImpersonateUser.IndexOf("\\");

                string sDomain = (idxDelimiter > 0) ? ImpersonateUser.Substring(0, idxDelimiter) : "";
                string sUser   = (idxDelimiter > 0) ? ImpersonateUser.Substring(idxDelimiter+1) : ImpersonateUser;
    
                if (sDomain.Length > 0)
                    vRoot.Properties["DefaultLogonDomain"][0] = sDomain;


                //-----------------------------------------------------------------
                // XCBK needs (for some reason) permissions in the system's temp
                // directory (prolly for some SPS stuff) so we're going to 
                // give the ImpersonateUser account read/write permissions in the
                // SYSTEM's TEMP and TMP directories
                //
                SetSystemTempFolderACL(ImpersonateUser, FOLDER_DACL_MODIFY);
            }

            vRoot.CommitChanges();
        }




        protected virtual void SetSSLCertHash()
        {
            DirectoryEntry w3svc = new DirectoryEntry ("IIS://localhost/w3svc/" + SiteId.ToString());
            
            //-----------------------------------------------------------------
            // This is a cool little trick that seems to get around the stock
            // (non-SP1) ADSI provider's inability to directly set the 
            // binary SSLCertHash property.
            //
            w3svc.Invoke("Put", new object[] {"SSLCertHash", SSLCertHash});
            w3svc.Invoke("SetInfo", new object[] {});

            w3svc.Properties["SSLStoreName"][0] = "my";

            w3svc.CommitChanges();
        }




        protected override IIsWebVirtualDirSetting CreateVDir()
        {
            base.CreateVDir();

            //-----------------------------------------------------------------
            // We want to have the VDirs to inherit the auth flags and default
            // logon domain from the site's root vdir, so we need to clear
            // out these properties in order to allow the inheritance to work
            //
            DirectoryEntry vDir = new DirectoryEntry ("IIS://localhost/w3svc/" + SiteId.ToString() + "/root/" + VdirName);

            vDir.Properties["AuthFlags"].Clear();
            vDir.Properties["DefaultLogonDomain"].Clear();

            vDir.CommitChanges();

            return null;
        }



        private  void GrantCustomSDAccess(string logType, UInt32 targetFlags)
        {
            // The CustomSD attribute needs the SID for the user, so we need to map the NT account specification
            // into an S-x-x-x formatted SID
            //
            NTAccount nt = new NTAccount(ImpersonateUser);
            SecurityIdentifier sid = (SecurityIdentifier) nt.Translate(typeof(System.Security.Principal.SecurityIdentifier));
            string targetSID = sid.ToString();
    

            string  newValue = "";
            bool    first   = true;     // processing the first field?
            bool    append  = true;     // need to append a new ACE?
    
            RegistryKey rk = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Services\\Eventlog\\" + logType, true);
    
            string  delimKeystr = "()";
            char [] delimKey = delimKeystr.ToCharArray();
    
            string  delimACEstr = ";";
            char [] delimACE = delimACEstr.ToCharArray();
    
    
            string    oldValue = rk.GetValue("CustomSD").ToString();
    
            string [] rgFields = oldValue.Split(delimKey);
    
    
            foreach (string part in rgFields)
            {
                if (part.Length > 0)
                {
                    if (first)
                    {
                        // first field should be something like O:BAG:SYD:, we'll copy
                        // copy that over verbatim to start our new string off
                        newValue = part;
                        first = false;
                    }
                    else
                    {
                        string [] ACEBits = part.Split(delimACE);
    
                        if (ACEBits.Length == 6 && ACEBits[5] == targetSID && ACEBits[0] == "A")
                        {
                            // Ok, so we've found an ALLOW ACE for the same SID.  Check the rights 
                            // to see if we need to add the bits we want to set
    
                            UInt32 dwValue = Convert.ToUInt32(ACEBits[2].Substring(2),16);
    
                            if ((dwValue & targetFlags) != targetFlags)
                            {
                                dwValue = dwValue | targetFlags;
                                newValue += "(" + ACEBits[0] + ";" + ACEBits[1] + ";0x" + dwValue.ToString("X4") + ";" + ACEBits[3] + ";" + ACEBits[4] + ";" + ACEBits[5] + ")";
                            }
                            else
                            {
                                newValue += "(" + part + ")";
                            }
    
                            append = false; 
                        }
                        else
                        {
                            // The format of this entry seems wrong... only thing we can
                            // do is copy the whole mess over and hope that we don't 
                            // mess up what we don't understand
    
                            newValue += "(" + part + ")";
                        }
                    }
                }
            }
                                                 
    
            if (append)
            {
                newValue += "(A;;0x" + targetFlags.ToString("X4") + ";;;" + targetSID + ")";
            }
    
            rk.SetValue("CustomSD", newValue);
            
            return;
        }
    
    }





    //=============================================================================================
    //=============================================================================================
    //=============================================================================================
    public class XomIisConfiguratorSRF  :  XomIisConfigurator
    {
        protected override IIsWebServerSetting CreateVSite()
        {
            // $REVIEW (michion): For now use the base site creation logic (WMI)
            base.CreateVSite();

            UpdateScriptMap();

            return null;
        }
    

        protected virtual void  UpdateScriptMap()
        {
            //-----------------------------------------------------------------
            // Simple customization beyond the basic IIS configurator behavior:
            // Because the MTCH & XPNF front doors were ported from an older
            // C++ based ISAPI framework, they used non-standard .SRF extensions
            // which are not normally mapped to the ASP.NET extension.  To 
            // remedy this, we have to update the ScriptMaps property of the site
            //
            string  asmxMap = GetAspNetDllPath();

            if (asmxMap == null)
            {
                throw new ApplicationException("Unable to find ASP.NET extension mapping for '.asmx'.  Is ASP.NET installed?");
            }

            DirectoryEntry site = new DirectoryEntry ("IIS://localhost/w3svc/" + SiteId.ToString());

            string [] maps = 
            {
                ".ashx," + asmxMap + ",1,GET,HEAD,POST,DEBUG",
                ".srf," + asmxMap + ",1,GET,HEAD,POST,DEBUG",
            };

            site.Properties["ScriptMaps"].Value = maps;

            site.CommitChanges();
        }
    }


    public class XomIisNet4Configurator : XomIisConfigurator
    {
        protected override void CreateAppPool()
        {
            LogMessage("INFO: Creating app pool.");
            base.CreateAppPool();
            LogMessage("INFO: Done creating app pool");

            string path = Path.Combine(Environment.SystemDirectory, "inetsrv");
            if (!Directory.Exists(path))
            {
                throw new ApplicationException("ERROR: IIS Directory doesn't exists: " + path);
            }

            path = Path.Combine(path, "appcmd.exe");

            string parms = string.Format("set apppool /apppool.name:{0} /managedRuntimeVersion:v4.0", AppPoolName);

            ProcessStartInfo startInfo = new ProcessStartInfo(path, parms);
            startInfo.CreateNoWindow = true;
            startInfo.LoadUserProfile = true;
            Process p = Process.Start(startInfo);
            p.WaitForExit();

            return;
        }

        protected override void SetDotNetVersionOnVSite(string keyName)
        {
            RegistryKey rk = Registry.LocalMachine;
            RegistryKey rkSysEnv = rk.OpenSubKey("SOFTWARE\\Microsoft\\.NETFramework");

            string path = null;
            if (rkSysEnv != null && rkSysEnv.GetValue("InstallRoot") != null)
            {
                // This is rich... the RTE and registry hold the .NET version in different formats...

                path = rkSysEnv.GetValue("InstallRoot").ToString();
                path = Path.Combine(path, assembly.ImageRuntimeVersion);
            }
            else
            {
                LogMessage("ERROR: Unable to access REGKEY to determine .NET framework path");
            }

            //
            //  First get the path to aspnet_regiis.exe
            //
            string exePath = Path.Combine(path, "aspnet_regiis.exe");
            if (!File.Exists(exePath))
            {
                LogMessage("File not found: " + exePath);
                return;
            }

            //
            //  Construct command line
            //

            string parms;

            if (keyName == null)
            {
                // According to the v2.0 usage, the -i parm is the correct one to reconfigure IIS to default to ASP.NET v2.0, but when you try to downgrade
                // a server to v1.1 using -i, it doesn't work.  That's probably something specific with downgrading, so I think using -i in the upgrade
                // case here is safe.  That's what I think....
                //
                parms = "-i";
                LogMessage("WARNING: Root metabase node is not configured for the current ASP.NET version.  This will be corrected and an IISRESET will occur");
            }
            else
            {
                parms = "-s " + keyName;
                LogMessage("WARNING: Metabase defaulting is not in place!  (WHY?) Using aspnet_regiis to explicitly configure " + keyName);
            }

            ProcessStartInfo startInfo = new ProcessStartInfo(exePath, parms);
            startInfo.CreateNoWindow = true;
            startInfo.LoadUserProfile = true;
            Process p = Process.Start(startInfo);
            p.WaitForExit();

            return;
        }    

    }

    //=============================================================================================
    //=============================================================================================
    //=============================================================================================
    public class XomIisConfiguratorXTOU  :  XomIisConfigurator
    {
        public override string VdirKeyName
        {
            get
            {
                return "W3SVC/" + SiteId.ToString() + "/root/";
            }
        }

        protected override IIsWebServerSetting CreateVSite()
        {
            LogMessage("Creating VSite (static content):" + AsmPath);
            

            //-----------------------------------------------------------------
            // In theory, this isn't too hard.  We create a child node under
            // /w3svc node with a key type of IIsWebServer and then pump it
            // full of property values and then commit it.
            //
            DirectoryEntry w3svc   = new DirectoryEntry ("IIS://localhost/w3svc");
            DirectoryEntry newSite = w3svc.Children.Add(SiteId.ToString(),"IIsWebServer");
            

            //-----------------------------------------------------------------
            // Create the new site with autostart disabled to keep it offline
            // while this code is manipulating the various properties in the 
            // metabase.
            //
            newSite.Properties["ServerAutoStart"    ][0] = "false";
            newSite.Properties["ServerState"        ][0] = "4";   // $REVIEW (michion): This may not affect anything... autostart seems to control the initial state?            

            newSite.Properties["ServerComment"      ][0] = SiteName;

            newSite.Properties["ServerSize"         ][0] = "2";
            
            newSite.Properties["DefaultDoc"         ][0] = "";    // Remove all default content pages
            newSite.Properties["DirBrowseFlags"     ][0] = "62";  // Disable all default docs  0x40000000 = "Enable default contents page" checkbox

            newSite.Properties["HttpCustomHeaders"].Add("");      // $REVIEW (michion): This appears to behave like bindings and needs to be Add()'d instead of set?

            newSite.Properties["AllowKeepAlive"     ][0] = "false";

            newSite.Properties["LogFileDirectory"]   [0] = IislogPath;
            newSite.Properties["LogFilePeriod"]      [0] = "4";                  // 1=daily, 4=hourly rollover


            //-----------------------------------------------------------------
            // Bind this site to the IP:Port
            //
            newSite.Properties["ServerBindings"].Add(ServerBindingString);

            newSite.CommitChanges();


            //-----------------------------------------------------------------
            // Now configure the root vdir for this site
            //
            DirectoryEntries  roots = newSite.Children;
            DirectoryEntry  newRoot = roots.Add("root","IIsWebVirtualDir");

            newRoot.CommitChanges();

            newRoot.Invoke("AppCreate3", new object[] { 2, AppPoolName, false });

            newRoot.Properties["AppFriendlyName"][0] = SiteName + " Application";
            newRoot.Properties["AppRoot"][0] = "/LM/W3SVC/" + SiteId.ToString() + "/Root";
            newRoot.Properties["Path"               ][0] = VdirPath;    // NB: We don't have a non-root VDIR for contentdownload, so we use the VDirPath here
            newRoot.Properties["AccessFlags"        ][0] = "1";     // 0x1 = Read access
            newRoot.Properties["AuthFlags"          ][0] = "1";     // 0x1 = anonymous, 0x4 Windows integrated

//            newRoot.Properties["MimeMap"].Add(".*,text/html");      // $REVIEW (michion): Crap, ADSI provider can't do mime maps...

            newRoot.CommitChanges();

            return null;
        }

    }





    //=============================================================================================
    //=============================================================================================
    //=============================================================================================
    public class XomIisConfiguratorDL  :  XomIisConfigurator
    {
        #region P/Invoke
        const uint NERR_Success = 0;

        private enum NetError : uint
        {
            NERR_Success = 0,
            NERR_BASE = 2100,
            NERR_UnknownDevDir = (NERR_BASE + 16),
            NERR_DuplicateShare = (NERR_BASE + 18),
            NERR_BufTooSmall = (NERR_BASE + 23),
        }

        private enum SHARE_TYPE : uint
        {
            STYPE_DISKTREE = 0,
            STYPE_PRINTQ = 1,
            STYPE_DEVICE = 2,
            STYPE_IPC = 3,
            STYPE_SPECIAL = 0x80000000,
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SHARE_INFO_502
        {
            [MarshalAs(UnmanagedType.LPWStr)]
            public string shi502_netname;
            public SHARE_TYPE shi502_type;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string shi502_remark;
            public Int32 shi502_permissions;
            public Int32 shi502_max_uses;
            public Int32 shi502_current_uses;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string shi502_path;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string shi502_passwd;
            public Int32 shi502_reserved;
            public IntPtr shi502_security_descriptor;
        }

        [DllImport("Netapi32.dll")]
        private static extern uint NetShareCheck(
            [MarshalAs(UnmanagedType.LPWStr)] string strServer,
            [MarshalAs(UnmanagedType.LPWStr)] string strDevice,
            UInt32 dwType
            );

        [DllImport("Netapi32.dll")]
        private static extern uint NetShareAdd(
            [MarshalAs(UnmanagedType.LPWStr)] string strServer,
            Int32 dwLevel,
            ref SHARE_INFO_502 buf,
            IntPtr parm_err
        );

        [DllImport("netapi32.dll", SetLastError = true)]
        private static extern uint NetShareDel(
                    [MarshalAs(UnmanagedType.LPWStr)] string strServer,
                    [MarshalAs(UnmanagedType.LPWStr)] string strNetName,
                    Int32 reserved //must be 0
                    );
        #endregion
        #region File Share Security
        [Flags]
        public enum ShareRights
        {
            FullControl = 0x1f01ff,
            Write = 0x10116,
            Execute = 0x20,
            Read = 0x120089,
            None = 0x0
        }
        public class ShareAccessRule : AccessRule
        {
            public new ShareRights AccessMask
            {
                get { return (ShareRights)base.AccessMask; }
            }
            public ShareAccessRule(IdentityReference identity, ShareRights accessMask, AccessControlType accessType)
                : base(identity, (int)accessMask, false, InheritanceFlags.None, PropagationFlags.None, accessType)
            {
            }
        }
        public class ShareAuditRule : AuditRule
        {
            public ShareAuditRule(IdentityReference identity, ShareRights accessMask, AuditFlags auditFlags)
                : base(identity, (int)accessMask, false, InheritanceFlags.None, PropagationFlags.None, auditFlags)
            {
            }
        }
        public class FileShareObjectSecurity : NativeObjectSecurity
        {
            public override Type AccessRightType
            {
                get { return typeof(int); }
            }

            public override Type AccessRuleType
            {
                get { return typeof(ShareAccessRule); }
            }

            public override Type AuditRuleType
            {
                get { return typeof(ShareAuditRule); }
            }

            public FileShareObjectSecurity()
                : base(false, ResourceType.LMShare)
            {
                this._fileShareName = null;
            }

            public FileShareObjectSecurity(string fileShare)
                : base(false, ResourceType.LMShare, fileShare, AccessControlSections.All)
            {
                this._fileShareName = fileShare;
            }

            public override AccessRule AccessRuleFactory(
                IdentityReference identityReference,
                int accessMask, bool isInherited,
                InheritanceFlags inheritanceFlags,
                PropagationFlags propagationFlags,
                AccessControlType type)
            {
                return new ShareAccessRule(identityReference, (ShareRights)accessMask, type);
            }

            public override AuditRule AuditRuleFactory(System.Security.Principal.IdentityReference identityReference, int accessMask, bool isInherited, InheritanceFlags inheritanceFlags, PropagationFlags propagationFlags, AuditFlags flags)
            {
                return new ShareAuditRule(identityReference, (ShareRights)accessMask, flags);
            }

            public void CommitSecurity(String shareName, AccessControlSections sections)
            {
                Persist(shareName, sections);
            }

            public void CommitSecurity(AccessControlSections sections)
            {
                Persist(this._fileShareName, sections);
            }

            private string _fileShareName;
        }
        #endregion
        
        private IUserRole _userRole;
        private string _userPass;

        public override bool PoolImpersonate
        {
            get
            {
                return String.Compare(Config.Environment, "xblob", true) == 0;
            }
        }

        public override string ImpersonateUser
        {
            get
            {
                if (!PoolImpersonate)
                    return base.ImpersonateUser;

                if (_userRole == null)
                {
                    // Definite hack, as this should really be in npdb. However, this only applies
                    // to xblob environments, and the mapping is all to effectively the same user
                    // so picking one that is known to exist.
                    _userRole = Config.GetUserRole("aasg.svc");
                }

                return _userRole.FullUsername;
            }
        }


        public override string ImpersonatePass
        {
            get
            {
                if (!PoolImpersonate)
                    return base.ImpersonatePass;

                if (_userPass == null)
                {
                    CSetupSecureResolver decoder = new CSetupSecureResolver();

                    if (_userRole == null)
                    {
                        // Definite hack, as this should really be in npdb. However, this only applies
                        // to xblob environments, and the mapping is all to effectively the same user
                        // so picking one that is known to exist.
                        _userRole = Config.GetUserRole("aasg.svc");
                    }

                    string cfgdbPassword = _userRole.Password;

                    _userPass = decoder.UserSecret(cfgdbPassword);
                }

                return _userPass;
            }
        }

        protected override IIsWebVirtualDirSetting CreateVDir()
        {
            return null;
        }

        protected override IIsWebServerSetting CreateVSite()
        {
            uint result;

            LogMessage("Creating VSite (static content):" + AsmPath);


			//-----------------------------------------------------------------
            // In theory, this isn't too hard.  We create a child node under
            // /w3svc node with a key type of IIsWebServer and then pump it
            // full of property values and then commit it.
            //
            DirectoryEntry w3svc   = new DirectoryEntry ("IIS://localhost/w3svc");
            DirectoryEntry newSite = w3svc.Children.Add(SiteId.ToString(),"IIsWebServer");
            

            //-----------------------------------------------------------------
            // Create the new site with autostart disabled to keep it offline
            // while this code is manipulating the various properties in the 
            // metabase.
            //
            newSite.Properties["ServerAutoStart"    ][0] = "false";
            newSite.Properties["ServerState"        ][0] = "4";   // $REVIEW (michion): This may not affect anything... autostart seems to control the initial state?            

            newSite.Properties["ServerComment"      ][0] = SiteName;

            newSite.Properties["ServerSize"         ][0] = "2";
            
            newSite.Properties["DefaultDoc"         ][0] = "";    // Remove all default content pages
            newSite.Properties["DirBrowseFlags"     ][0] = "62";  // Disable all default docs  0x40000000 = "Enable default contents page" checkbox

            newSite.Properties["HttpCustomHeaders"].Add("");      // $REVIEW (michion): This appears to behave like bindings and needs to be Add()'d instead of set?

            newSite.Properties["AllowKeepAlive"     ][0] = "false";

            newSite.Properties["LogFileDirectory"]   [0] = IislogPath;
            newSite.Properties["LogFilePeriod"]      [0] = "4";                  // 1=daily, 4=hourly rollover


            //-----------------------------------------------------------------
            // Bind this site to the IP:Port
            //
            newSite.Properties["ServerBindings"].Add(ServerBindingString);


            EnableMimeExtension(newSite, ".xcp", "text/html");
            EnableMimeExtension(newSite, ".pac", "text/html");
            EnableMimeExtension(newSite, ".ccgame", "application/octet-stream");
            EnableMimeExtension(newSite, ".cab", "application/octet-stream");
            EnableMimeExtension(newSite, ".rbs", "application/octet-stream");
            EnableMimeExtension(newSite, ".xex", "Application/octet-stream");
            EnableMimeExtension(newSite, ".xzp", "Application/octet-stream");
            EnableMimeExtension(newSite, ".lex", "Application/octet-stream");

            newSite.CommitChanges();


            //-----------------------------------------------------------------
            // Now configure the root vdir for this site
            //
            DirectoryEntries  roots = newSite.Children;
            DirectoryEntry  newRoot = roots.Add("root","IIsWebVirtualDir");

            newRoot.CommitChanges();

            newRoot.Properties["AppRoot"            ][0] = "/LM/W3SVC/" + SiteId.ToString() + "/Root";
            newRoot.Properties["Path"               ][0] = AsmPath;    // NB: We don't have a non-root VDIR for contentdownload, so we use the VDirPath here
            newRoot.Properties["AccessFlags"        ][0] = "1";     // 0x1 = Read access
            newRoot.Properties["AuthFlags"          ][0] = "1";     // 0x1 = anonymous, 0x4 Windows integrated

//            newRoot.Properties["MimeMap"].Add(".*,text/html");      // $REVIEW (michion): Crap, ADSI provider can't do mime maps...

            newRoot.CommitChanges();

            //-----------------------------------------------------------------
            // Now configure the content vdir for this site
            //
            roots = newRoot.Children;
            newRoot = roots.Add("Content", "IIsWebVirtualDir");

            newRoot.CommitChanges();

            newRoot.Invoke("AppCreate3", new object[] { 2, AppPoolName, false });

            newRoot.Properties["Path"][0] = Config.GetSetting(Setting.download_contentDirectory); // NB: We don't have a non-root VDIR for contentdownload, so we use the VDirPath here
            newRoot.Properties["AccessFlags"][0] = "1";   // 0x1 = Read access
            newRoot.Properties["AuthFlags"][0] = "1";     // 0x1 = anonymous, 0x4 Windows integrated

            newRoot.CommitChanges();

            //-----------------------------------------------------------------
            // And finally share it
            //
            IInterfaceInfo downloadShareInterface = 
                Config.GetInterface(ServerName, xonline.common.config.Interface.download_share);
            String downloadSharePath = Config.GetSetting(Setting.download_contentDirectory);

            if (!Directory.Exists(downloadSharePath))
                Directory.CreateDirectory(downloadSharePath);

            String netName = downloadShareInterface.Sharename.TrimStart('\\');

            SHARE_INFO_502 shareInfo = new SHARE_INFO_502();
            shareInfo.shi502_netname = netName;
            shareInfo.shi502_type = SHARE_TYPE.STYPE_DISKTREE;
            shareInfo.shi502_remark = "Content Download Share";
            shareInfo.shi502_permissions = 0;

            shareInfo.shi502_path = downloadSharePath;
            shareInfo.shi502_max_uses = -1;
            shareInfo.shi502_current_uses = 0;
            shareInfo.shi502_passwd = null;
            shareInfo.shi502_reserved = 0;
            shareInfo.shi502_security_descriptor = IntPtr.Zero;

			String shareName = @"\\" + Environment.MachineName + @"\" + netName;
            LogMessage(String.Format("Path:      {0}", shareInfo.shi502_path));
            LogMessage(String.Format("NetName:   {0}", shareInfo.shi502_netname));
            LogMessage(String.Format("ShareName: {0}", shareName));

            if (NetShareCheck(null, netName, (uint)SHARE_TYPE.STYPE_DISKTREE) == NERR_Success)
            {
                // Delete the share, and re-create it.  This makes sure that
                // the NetShareAdd will successfully share the right directory.
                result = NetShareDel(null, netName, 0);
                if (result != (uint)NetError.NERR_Success)
                {
                    // Only log the error, but don't throw anything or fail.
                    Win32Exception errorMessage = new Win32Exception((int)result);
                    LogMessage("Unable to delete the download share (" + result.ToString() + ")");
                    LogMessage(errorMessage.ToString());
                }
            }
            result = NetShareAdd(null, 502, ref shareInfo, IntPtr.Zero);
            if (result != (uint)NetError.NERR_Success)
            {
                // Only log the error, but don't throw anything or fail.
                // For some odd reason, this fails with error 2118 on install, 
                // but when resumed, it succeeds... very strange.
                Win32Exception errorMessage = new Win32Exception((int)result);
                LogMessage("Unable to create the download share (" + result.ToString() + ")");
                LogMessage(errorMessage.ToString());
            }

            NTAccount account = new NTAccount("BUILTIN","Administrators");
            Boolean modified;
            FileShareObjectSecurity security = new FileShareObjectSecurity();
            security.ModifyAccessRule(AccessControlModification.Add,
                new ShareAccessRule(account, ShareRights.FullControl, AccessControlType.Allow),
                out modified);
            security.CommitSecurity(shareName, AccessControlSections.All);

            LogMessage("Share ACLs:");
            foreach (ShareAccessRule accessRule in security.GetAccessRules(true, true, typeof(NTAccount)))
            {
                LogMessage(String.Format("    {0}{1}{2}", 
                    accessRule.AccessControlType.ToString().PadRight(10),
                    accessRule.IdentityReference.ToString().PadRight(30),
                    accessRule.AccessMask.ToString()));
            }

            return null;
        }

        protected override void  DeleteVSite()
        {
            IInterfaceInfo downloadShareInterface = 
                Config.GetInterface(ServerName, xonline.common.config.Interface.download_share);

            uint result = NetShareDel(null, downloadShareInterface.Sharename.TrimStart('\\'), 0);
            
            base.DeleteVSite();
        }
 
    }

    //=============================================================================================
    //=============================================================================================
    //=============================================================================================
    public class XomSslGatewayConfigurator  :  XomIisConfigurator
    {
        Byte[]      sslCertHash             = null;
        string      sslInfoIdentifier       = null;
        string      sslCertFilePath         = null;
        string      sslCertFilePassword     = null;

        string      ctlCertFilePath         = null;
        string      p7bCertFilePath         = null;

        public virtual string CTLCertFilePath
        {
            get
            {
                if (ctlCertFilePath == null)
                {
                    CSetupSecureResolver decoder = new CSetupSecureResolver();

                    ctlCertFilePath = decoder.SSL_CTLFilePath(SSLInfoIdentifier);
                }

                return ctlCertFilePath;
            }
        }

        public virtual string P7BCertFilePath
        {
            get
            {
                if (p7bCertFilePath == null)
                {
                    CSetupSecureResolver decoder = new CSetupSecureResolver();

                    p7bCertFilePath = decoder.SSL_P7BFilePath(SSLInfoIdentifier);
                }

                return p7bCertFilePath;
            }
        }

        // Sample formats for script mappings:
        //
        // WebSg:
        // ".asmx," + AsmPath + "\\websg.dll,0,GET,POST"
        // ".aspx," + AsmPath + "\\websg.dll,0,GET,POST"
        //
        // AuthSG (wildcard handler):
        // "*," + GetAspNetDllPath() + ",1,GET,HEAD,POST,DEBUG"
        //
        protected virtual string[] ScriptMappings
        {
            get
            {
                // Default value is for AuthSG example above. Remember to change if 
                // needed!
                return new string[] {
                    "*," + GetAspNetDllPath() + ",1,GET,HEAD,POST,DEBUG"
                };
            }
        }

        // Should we register IIS with this component? Override as appropriate.
        protected virtual bool RegisterAspNet
        {
            get { return true; }
        }
       
        // Is this interface a secure one, which means we should configure SSL?
        public bool IsInterfaceSecure
        {
            get
            {
                return String.Compare(Interface.Protocol, "https", true) == 0;
            }
        }

        // Is the necessary SSL cert information available?
        public bool SslConfigAvailable
        {
            get { return SSLInfoIdentifier != null && SSLInfoIdentifier != ""; }
        }


        public virtual string SSLInfoIdentifier
        {
            get
            {
                if (sslInfoIdentifier == null)
                {
                     sslInfoIdentifier = Interface.Info1;
                }

                return sslInfoIdentifier;
            }
        }
    

        public virtual Byte[] SSLCertHash
        {
            get
            {
                string  szCertHash;

                if (sslCertHash == null)
                {
                    // Call our custom certimpx.dll to have the 
                    szCertHash = CertImpXAPI.ImportCompletePFX(SSLCertFilePath, SSLCertFilePassword, true);

                    if (szCertHash == null)
                    {
                        throw new ApplicationException("Unable to import SSL certificate from " + SSLCertFilePath);
                    }

                    sslCertHash = ByteConvert.FromString(szCertHash);
                }
										
                return sslCertHash;
            }
        }

      

        public virtual string SSLCertFilePath
        {
            get
            {
                if (sslCertFilePath == null)
                {
                    CSetupSecureResolver decoder = new CSetupSecureResolver();

                    sslCertFilePath = decoder.SSL_PFXFilePath(SSLInfoIdentifier);
                }
										
                return sslCertFilePath;
            }
        }

      
        public virtual string SSLCertFilePassword
        {
            get
            {

                if (sslCertFilePassword == null)
                {
                    CSetupSecureResolver decoder = new CSetupSecureResolver();

                    sslCertFilePassword = decoder.SSL_Secret(SSLInfoIdentifier);
                }
										
                return sslCertFilePassword;
            }
        }
    
        public override bool HasRequestQueueLength
        {
            get { return false; }
        }

        public override int RequestQueueLength
        {
            get { return DEFAULT_REQUEST_QUEUE_LENGTH; }
        }

        public virtual void InstallCertificates(DirectoryEntry vSite)
        {
            //-----------------------------------------------------------------
            // $REVIEW (michion): 
            // Currently disabling CRL checks due to connectivity constraints
            // (If this key is not found or is zero, IIS attempts to retrieve 
            // CRL directly and becomes non-functional when it can't contact
            // the CRL distribution point).  There are issues with handling
            // this manually that ErnieC has investigated that we will have
            // to cope with (timing of installation of new CRLs vs their
            // lifetime)                                     
            //
            // vSite.Properties["CertCheckMode"][0] = "1";   // 0 = check for CRLs, 1 = don't


            //-----------------------------------------------------------------
            // SSL certs, OTOH, are not as fun... since the hash is a binary
            // value, we have to do some bizzare raw-COM stuff to get the 
            // value into the metabase
            //
            // vSite.Properties["SSLStoreName"][0] = "my";
            // vSite.Invoke("Put", new object[] { "SSLCertHash", SSLCertHash });

            string hashString = String.Empty;
            byte [] sslCertHash = SSLCertHash;
            foreach (System.Byte certhashbyte in sslCertHash)
            {
                hashString += certhashbyte.ToString("x") + " ";
            }
            LogMessage("CertHash: " + hashString);
            LogMessage("SiteName: " + SiteName);
            LogMessage("Binding:  " + ServerBindingString);

            using(ServerManager manager = new ServerManager())
            {
                Microsoft.Web.Administration.Site site = 
                    manager.Sites[SiteName];

                // Remove this ServerBindingString if it already exists.
                int bindingIndex = -1;        
                foreach (Microsoft.Web.Administration.Binding binding in site.Bindings)
                {
                    LogMessage("Found site binding: " + binding.BindingInformation);
                    if (binding.BindingInformation == ServerBindingString)
                    {
                        LogMessage("Removing site binding: " + binding.BindingInformation);
                        bindingIndex = site.Bindings.IndexOf(binding);
                        break;
                    }
                }
                if (bindingIndex != -1)
                {
                    site.Bindings.RemoveAt(bindingIndex);
                }

                LogMessage("Adding site binding: " + ServerBindingString);
                site.Bindings.Add(ServerBindingString, sslCertHash, "My");
                manager.CommitChanges();
            }

            // The certificate is now installed within IIS and http.sys, but the default 
            // is to enable CRL checking. We need that disabled, at least for now, as the 
            // WebSG machines are unable to access the Internet to download the CRL. This 
            // is a blocking problem. We used to do this by setting CertCheckMode to 1 
            // (don't check), but this was deprecated in IIS7. The only replacement I 
            // could find is to use HttpApi (or netsh.exe, or maybe appcmd.exe). So here 
            // we go.
            try
            {
                using (HttpApi httpapi = new HttpApi())
                {
                    StringBuilder strLog = new StringBuilder();
                    try
                    {
                        // The binding string may look like any of these:
                        // :443
                        // 10.10.10.10:443
                        // 0.0.0.0:443
                        //
                        // So we need to handle that.

                        string[] parts = ServerBindingString.Split(new char[] {':'});  
                        IPAddress ip;
                        short port;
                        if (!IPAddress.TryParse(parts[0], out ip))
                        {
                            ip = IPAddress.Parse("0.0.0.0");
                        }
                        if (!short.TryParse(parts[1], out port))
                        {
                            port = 0;
                        }

                        httpapi.ChangeCrlChecking(ip, port, false, strLog);
                    }
                    finally
                    {
                        LogMessage("Output from HttpApi.ChangeCrlChecking:");
                        LogMessage(strLog.ToString());
                    }
                }
            }
            catch (Exception e)
            {
                LogMessage("Exception while disabling CRL checking: " + e.ToString());
                throw;
            }

            //-----------------------------------------------------------------
            // CTL configuration, if needed
            if ( !string.IsNullOrEmpty(CTLCertFilePath) )
            {
                //-----------------------------------------------------------------
                // CTL properties are actually pretty bland... just a regular 
                // string to represent the GUID of the CTL 
                //

                // Call our custom certimpx.dll to have the 
                string ctlCertHash = CertImpXAPI.ImportCompleteSTL(CTLCertFilePath);

                if (ctlCertHash == null)
                {
                    throw new ApplicationException("Unable to import CTL from " + CTLCertFilePath);
                }
                
                vSite.Properties["SslCtlStoreName"][0] = "CA";
                vSite.Properties["SslCtlIdentifier"][0] = ctlCertHash;

                vSite.CommitChanges();

                //-----------------------------------------------------------------
                // Finally, we have a .P7B file that contains certificates between 
                // the root CA and the CA that issues the client certs we approve
                // Since we can't pile those into the .STL file, we need to get those
                // imported via a separate .P7B file
                //
                Int32 dwResult = CertImpXAPI.ImportCompleteP7B(P7BCertFilePath);

                if (dwResult != 0)
                    LogMessage("ERROR: Failed to import .P7B file " + P7BCertFilePath + " for CTL chain");
            }
        }

        protected override IIsWebServerSetting CreateVSite()
        {
            LogMessage("Creating VSite for " + SiteName + " for interface " + Interface.Interface);
                
            //-----------------------------------------------------------------
            // In theory, this isn't too hard.  We create a child node under
            // /w3svc node with a key type of IIsWebServer and then pump it
            // full of property values and then commit it.
            //
            string keyName = "W3SVC/" + SiteId.ToString();
            DirectoryEntry w3svc   = new DirectoryEntry ("IIS://localhost/w3svc");
            DirectoryEntry newSite = w3svc.Children.Add(SiteId.ToString(),"IIsWebServer");
            

            //-----------------------------------------------------------------
            // Create the new site with autostart disabled to keep it offline
            // while this code is manipulating the various properties in the 
            // metabase.
            //
            newSite.Properties["ServerAutoStart"    ][0] = "false";
            newSite.Properties["ServerState"        ][0] = "4";   // $REVIEW (michion): This may not affect anything... autostart seems to control the initial state?            
            newSite.Properties["ServerComment"      ][0] = SiteName;
            newSite.Properties["ServerSize"         ][0] = "2";
            newSite.Properties["DefaultDoc"         ][0] = "";    // Remove all default content pages
            newSite.Properties["DirBrowseFlags"     ][0] = "62";  // Disable all default docs  0x40000000 = "Enable default contents page" checkbox
            newSite.Properties["AllowKeepAlive"     ][0] = "true";

            newSite.Properties["LogFileDirectory"]   [0] = IislogPath;
            newSite.Properties["LogFilePeriod"]      [0] = "4";                  // 1=daily, 4=hourly rollover

            // $REVIEW (michion): Does this depend on the default being populated?   Or not populated?  Maybe pre/post commit sensitive?
            newSite.Properties["HttpCustomHeaders"  ].Add("");      

            //-----------------------------------------------------------------
            // Bind this site to the IP:Port; 
            //
            if (IsInterfaceSecure)
            {
                // https means SecureBindings
                newSite.Properties["SecureBindings"].Add(ServerBindingString);
            }
            else
            {
                // http, or otherwise i suppose, means ServerBindings
                newSite.Properties["ServerBindings"].Add(ServerBindingString);
            }




            //-----------------------------------------------------------------
            // Commit the changes
            //-----------------------------------------------------------------
            newSite.Invoke("SetInfo", new object[] {});



            //-----------------------------------------------------------------
            // Update this site to the correct version of .NET
            //
            if (RegisterAspNet)
            {
                LogMessage("Register ASP.NET for site");
                SetDotNetVersionOnVSite(keyName);
            }


            //-----------------------------------------------------------------
            // Now set up some extension mapping (ScriptMaps), but first delete the 
            // existing ones. We're doing this after the SetDotNetVersionsOnVSite() call, 
            // because it was apparently adding some odd extension handlers. At this 
            // point, we can clear them all out and explicitly add our own.
            //
            // @kgoodier: This is broken on IIS7. It ends up creating a Handler Mapping 
            // called "AboMapperCustom nnnnnn" that maps to aspnet_isapi, which is not 
            // allowed in the Integrated Mode (what we use).  It is only allowed in 
            // Classic Mode.  Seems to work OK without this.. stab in the dark FTW!
            //
            // newSite.Properties["ScriptMaps"].Value = ScriptMappings;
            
            newSite.CommitChanges();




            //-----------------------------------------------------------------
            // Now configure the root vdir for this site
            //
            DirectoryEntries  roots = newSite.Children;
            DirectoryEntry  newRoot = roots.Add("root","IIsWebVirtualDir");

            newRoot.CommitChanges();


            newRoot.Invoke("AppCreate3", new object[] {2, AppPoolName, false});

            newRoot.Properties["AppFriendlyName"    ][0] = SiteName + " Application";
            newRoot.Properties["AppRoot"            ][0] = "/LM/W3SVC/" + SiteId.ToString() + "/Root";
            newRoot.Properties["Path"               ][0] = VdirPath;  // e.g., d:\webroot\authsg 
            newRoot.Properties["AuthFlags"          ][0] = "1";       // 0x1 = anonymous, 0x2 = basic, 0x4 = windows integrated @@@review
            newRoot.Properties["AccessFlags"        ][0] = "513";     
            
            // If the gateway supports both SSL and non-SSL traffic, this is not necessary.  This is overriden in the websg code later.
            // @@@ need a way to be abl to flag this on creation.
            //if (SslConfigAvailable)
            //{
            //    newRoot.Properties["AccessSSLFlags"     ][0] = "264";     // SSL + 128bit
            //}
            
            newRoot.CommitChanges();

            //-----------------------------------------------------------------
            // Configure SSL/CTL related properties on the site
            //-----------------------------------------------------------------
            if (IsInterfaceSecure)
            {
                LogMessage("Interface is secure (https), configuring...");
                if (!SslConfigAvailable)
                {
                    if (String.Compare(Config.Environment, "XBLOB", true) != 0)
                        throw new ApplicationException("Could not locate SSL certificate information in vc_info1 for interface '" + Interface.Interface);
                    else
                        LogMessage("Warning: SSLInfoIdentifier was not found in vc_info1.  This is being ignored because config indicates this is an XBLOB environment");
                }
                else
                {
                    LogMessage("Installing SSL certificates(IIS 7)");

                    InstallCertificates(newSite);
                }
            }

            return null;
        }

        
        protected override IIsWebServerSetting UpdateVSite()
        {
            //-----------------------------------------------------------------
            // This basically just adds a new binding

            DirectoryEntry vRoot = new DirectoryEntry ("IIS://localhost/w3svc/" + SiteId.ToString());

            //-----------------------------------------------------------------
            // Bind this site to the IP:Port; rely on the implementor to provide the 
            // binding info.
            //
            if (IsInterfaceSecure)
            {
                // https means SecureBindings
                vRoot.Properties["SecureBindings"].Add(ServerBindingString);

            }
            else
            {
                // http, or otherwise i suppose, means ServerBindings
                vRoot.Properties["ServerBindings"].Add(ServerBindingString);
            }

            vRoot.CommitChanges();

            if (IsInterfaceSecure)
            {
                if (!SslConfigAvailable)
                {
                    if (String.Compare(Config.Environment, "XBLOB", true) != 0)
                        throw new ApplicationException("Could not locate SSL certificate information in vc_info1 for interface '" + Interface.Interface);
                    else
                        LogMessage("Warning: SSLInfoIdentifier was not found in vc_info1.  This is being ignored because config indicates this is an XBLOB environment");
                }
                else
                {
                    LogMessage("Installing SSL certificates(IIS 7)");

                    try
                    {
                        InstallCertificates(vRoot);
                    }
                    catch (COMException e)
                    {
                        // Check for ERROR_NO_SUCH_LOGON_SESSION.  According to MSDN in documentation for 
                        // HttpSetServiceConfiguration, it fails with this error message when the certificate
                        // is invalid.  Would be nice to have a more descriptive error message, though.
                        if (e.ErrorCode == unchecked((int)(0x80070520)))
                        {
                            throw new ApplicationException("The certificate attempting to be installed via path \"" + SSLCertFilePath + "\" is invalid, please verify that the cert is correct", e);
                        }
                        else
                        {
                            throw;
                        }
                    }
                }
            }

            return null;
        }


        protected override IIsWebVirtualDirSetting CreateVDir()
        {
            // No virtual directory for these components
            return null;
        }

    }




    //=============================================================================================
    //=============================================================================================
    //=============================================================================================
    public class XomAuthSGConfigurator  :  XomSslGatewayConfigurator
    {
        protected override IIsWebServerSetting CreateVSite()
        {
            // Mostly the same...
            //
            base.CreateVSite();
           
            if (IsInterfaceSecure)
            {
                // Applies to the vdir (root one)
                DirectoryEntry vRoot = new DirectoryEntry ("IIS://localhost/w3svc/" + SiteId.ToString() + "/root");

                // AuthSG has a few special config items
                //
                vRoot.Properties["AccessSSLFlags"][0] = "32"; // MD_ACCESS_NEGO_CERT, xcbk=264, websg=360
            
                vRoot.CommitChanges();
            }

            return null;
        }

        protected override IIsWebServerSetting UpdateVSite()
        {

            base.UpdateVSite();

            if (IsInterfaceSecure)
            {
                // Applies to the vdir (root one)
                DirectoryEntry vRoot = new DirectoryEntry ("IIS://localhost/w3svc/" + SiteId.ToString() + "/root");

                // AuthSG has a few special config items
                //
                vRoot.Properties["AccessSSLFlags"][0] = "32"; // MD_ACCESS_NEGO_CERT, xcbk=264, websg=360

                vRoot.CommitChanges();
            }

            return null;
        }
        
    }




    //=============================================================================================
    //=============================================================================================
    //=============================================================================================
    public class XomWBSGConfigurator  :  XomSslGatewayConfigurator
    {
        private IUserRole _userRole;
        private string _userPass;

        public override bool PoolImpersonate
        {
            get
            {
                return String.Compare(Config.Environment, "xblob", true) == 0;
            }
        }

        public override string ImpersonateUser
        {
            get
            {
                if (!PoolImpersonate)
                    return base.ImpersonateUser;

                if (_userRole == null)
                {
                    // Definite hack, as this should really be in npdb. However, this only applies
                    // to xblob environments, and the mapping is all to effectively the same user
                    // so picking one that is known to exist.
                    _userRole = Config.GetUserRole("aasg.svc");
                }

                return _userRole.FullUsername;
            }
        }


        public override string ImpersonatePass
        {
            get
            {
                if (!PoolImpersonate)
                    return base.ImpersonatePass;

                if (_userPass == null)
                {
                    CSetupSecureResolver decoder = new CSetupSecureResolver();

                    if (_userRole == null)
                    {
                        // Definite hack, as this should really be in npdb. However, this only applies
                        // to xblob environments, and the mapping is all to effectively the same user
                        // so picking one that is known to exist.
                        _userRole = Config.GetUserRole("aasg.svc");
                    }

                    string cfgdbPassword = _userRole.Password;

                    _userPass = decoder.UserSecret(cfgdbPassword);
                }

                return _userPass;
            }
        }

        protected override IIsWebServerSetting CreateVSite()
        {
            // Mostly the same...
            //
            base.CreateVSite();
           
            // Applies to the vdir (root one)
            DirectoryEntry vRoot = new DirectoryEntry ("IIS://localhost/w3svc/" + SiteId.ToString() + "/root");

            // Our websg has a few special config items
            //
            if (IsInterfaceSecure)
            {
                vRoot.Properties["AccessFlags"][0] = "517"; // websg=517, iis=513
                vRoot.Properties["AccessSSLFlags"][0] = "360"; // xcbk=264, websg=360
            }
            
            vRoot.Properties["AspAllowSessionState"][0] = "0";     // 0 = false
            vRoot.Properties["AspEnableParentPaths"][0] = "0";     // 0 = false
            vRoot.Properties["AspBufferingOn"      ][0] = "0";     // 0 = false

            vRoot.CommitChanges();

            EnableIsapiExtension(SiteName, AsmPath + "\\websg.dll");        // use the SiteName (WebSG) as the extension name

            UpdateIsapiHandlerSettings();
            return null;
        }

        private void UpdateIsapiHandlerSettings()
        {
            string fileLoc = AsmPath + "\\web.config";
            XmlDocument xml = new XmlDocument();
            xml.Load(fileLoc);

            var log = String.Format("Updating web.config file to point to websg location ({0}\\WebSg.dll) and bitness {1}",
                                        AsmPath, (IntPtr.Size == 4 ? "32" : "64"));

            LogMessage(log);
            XmlNodeList nodes = xml.SelectNodes("/configuration/system.webServer/handlers/add[@modules='IsapiModule']");

            foreach (XmlElement node in nodes)
            {
                node.SetAttribute("scriptProcessor", AsmPath + "\\WebSG.dll");
                node.SetAttribute("preCondition", "bitness" + (IntPtr.Size == 4 ? "32" : "64"));
            }

            xml.Save(fileLoc);
        }

        protected override IIsWebServerSetting UpdateVSite()
        {

            base.UpdateVSite();

            // Applies to the vdir (root one)
            DirectoryEntry vRoot = new DirectoryEntry ("IIS://localhost/w3svc/" + SiteId.ToString() + "/root");

            // Our websg has a few special config items
            //
            if (IsInterfaceSecure)
            {
                vRoot.Properties["AccessFlags"][0] = "517"; // websg=517, iis=513
                vRoot.Properties["AccessSSLFlags"][0] = "360"; // xcbk=264, websg=360
            }

            vRoot.CommitChanges();

            UpdateIsapiHandlerSettings();
            return null;
        }

        public override string VdirPath
        {
            get
            {
                // websg runs in \webroot\websg, not \webroot\websg\bin
                return AsmPath;
            }
        }
        
        protected override string[] ScriptMappings 
        {
            get
            {
                return new string[] {
                    ".asmx," + AsmPath + "\\websg.dll,0,GET,POST",
                    ".aspx," + AsmPath + "\\websg.dll,0,GET,POST"
                };
            }
        }

        // websg doesn't use asp.net and doesn't want it
        protected override bool RegisterAspNet
        {
            get { return false; }
        }
       
    }



    //=============================================================================================
    //=============================================================================================
    //=============================================================================================
    /// <summary>
    /// XRLScan configurator
    /// This is a bit different from the other configurators because XRLScan is
    /// an ISAPI filter rather than a web application.  As such, we don't have
    /// to create VSites or VDirs for it, so the normal XomIisConfigurator 
    /// derivation is not called for.  Instead we use the Commit/Uncommit
    /// methods to directly create/delete the metabase entries necessary for
    /// the XRLScan filter to operate
    ///
    /// </summary>
    public class XomXRLScanConfigurator  :  XomInterfaceConfigurator
    {
        public override bool Commit(IDictionary stateSaver)
        {
            bool            fResult   = false;
            string          filterPath = AsmPath + "\\xrlscan.dll";
            
            LogMessage("Installing XRLScan global ISAPI filter: " + filterPath);

            bool is32Bit = IntPtr.Size == 4;
            string isapiName = String.Format("XRLScan {0}bit Filter", is32Bit ? "32" : "64");
            // $REVIEW (michion):  This is a little goofy since XRLScan is a filter
            // and ends up running in a user context that is defined by the application
            // that loads it, but we can't pre-cog what that user context will be
            // (and actually don't have to since CreateAppPool() functions are
            // responsible for ACLing the regkey for any user context they run under)
            // The case that we're going to cover here is for sites without app
            // pools which ALSO are covered, but I'm being ultra paranoid and
            // adding the NETWORK SERVICE ACL here, just to be sure
            // AddEventLogRegkeyAccess("NETWORK SERVICE");

            // Playing it safe here: The DeleteFilter() method will remove any
            // filter that specifies the same DLL path, so we can make sure we
            // remove anything that might conflict, even it possibly uses a
            // different name for the filter
            fResult = DeleteFilter(filterPath);

            fResult = SetFilter(isapiName, filterPath);

            // Update the configuration with the correct bitness level of XRLScan, so it only loads in the correct app pool bitness.
            ManagementClass iisfilters = new ManagementClass(@"\\.\root\WebAdministration", "IsapiFiltersSection", null);
            ManagementObjectCollection coll = iisfilters.GetInstances();


            ManagementObject iisfiltersSection = null;
            // Find the correct instance of this class
            foreach (ManagementObject obj in coll)
            {
                // Search for the root definition of xrlscan.  There may be others defined to remove the binding.
                if (((string)obj.GetPropertyValue("Path")).Equals("MACHINE/WEBROOT/APPHOST", StringComparison.InvariantCultureIgnoreCase) &&
                    String.IsNullOrEmpty((string)obj.GetPropertyValue("Location")))
                {
                    iisfiltersSection = obj;
                    break;
                }
            }

            if (iisfiltersSection != null)
            {
                ManagementBaseObject[] fs = (ManagementBaseObject[])iisfiltersSection.GetPropertyValue("IsapiFilters");
                ManagementBaseObject o = Array.Find(fs,
                    delegate(ManagementBaseObject m)
                    {
                        string s = (string)m.Properties["Name"].Value;
                        return s.Equals(isapiName, StringComparison.InvariantCultureIgnoreCase);
                    });
                o.Properties["PreCondition"].Value = "bitness" + (IntPtr.Size == 4 ? "32" : "64");
                iisfiltersSection.SetPropertyValue("IsapiFilters", fs);
                iisfiltersSection.Put();
            }
            else
            {
                throw new Exception(String.Format("Unable to set specific bitness requirement for xrlscan because there is no IsapiFiltersSection with the path 'MACHINE/WEBROOT/APPHOST' among the '{0}' entries found.",
                                        coll.Count));
            }
            return true;
        }
        

        public override bool UnCommit(IDictionary stateSaver)
        {
            bool            fResult    = false;
            string          filterPath = AsmPath + "\\xrlscan.dll";

            LogMessage("Removing XRLScan global ISAPI filter: " + filterPath);
            fResult = DeleteFilter(filterPath);

            return true;
        }



        bool SetFilter(string name, string path)
        {
            DirectoryEntry filters = new DirectoryEntry ("IIS://localhost/w3svc/Filters");
        
            string      loadOrder = (string) filters.Properties["FilterLoadOrder"][0];
            char []     delimiter = {','};

            // First, get the ordered list of filters and parse it into an array for later use

            string [] filterNames = loadOrder.Split(delimiter);

            foreach(DirectoryEntry filter in filters.Children)
            {
                if (filter.Properties["FilterPath"].Count == 0)
                {
                    continue;
                }
                string testPath = (string)filter.Properties["FilterPath"][0];

                if (testPath.ToUpper() == path.ToUpper())
                {
                    // filter already exists, tell the caller we can't do this
                    return false;
                }
            }


            //-----------------------------------------------------------------
            // Create a new filter node in the metabase and populate it with
            // all the properties we know how to set
            DirectoryEntry  newFilter = filters.Children.Add(name, "IIsFilter");

            newFilter.Properties["FilterDescription"    ][0] = name + " Filter";
            newFilter.Properties["FilterPath"           ][0] = path;
            newFilter.Properties["FilterEnabled"        ][0] = "true";
            newFilter.CommitChanges();


            //-----------------------------------------------------------------
            // Now, construct a new FilterLoadOrder string that puts our filter
            // at the top of the load order and save this new string onto the
            // filters container object
            //
            loadOrder = name;     // wipe out the original string and build a new one

            foreach (string filterName in filterNames)
            {
                loadOrder = loadOrder + "," + filterName;
            }

            filters.Properties["FilterLoadOrder"][0] = loadOrder;
            filters.CommitChanges();

            return true;
        }

        

        bool DeleteFilter(string path)
        {
            DirectoryEntry filters = new DirectoryEntry ("IIS://localhost/w3svc/Filters");
        
            //-----------------------------------------------------------------
            // First, get the ordered list of filters and parse it into an 
            // so we can rearrange it 
            // for later use
            //
            string      name = "";
            string loadOrder = (string)filters.Properties["FilterLoadOrder"][0];
            char []     delimiter = {','};
            string [] filterNames = loadOrder.Split(delimiter);

            //We cant remove fromteh collection, while Enumerating over it. 
            //Hence we use an additional object to store the removal candidates
            List<DirectoryEntry> removals = new List<DirectoryEntry>();
            foreach(DirectoryEntry filter in filters.Children)
            {
                // Sometimes the array length is 0
                if (filter.Properties["FilterPath"].Count == 0)
                {
                    continue;
                }
                string testPath = (string)filter.Properties["FilterPath"][0];

                if (testPath.ToUpper() == path.ToUpper())
                {
                    name = (string) filter.Name;        // save the filter name so we can remove it from the FilterLoadOrder list
                    removals.Add(filter); 
                }
            }
            foreach (Object aFilter in removals)
            {
                filters.Children.Remove((DirectoryEntry) aFilter);
            }

            if (name.Length == 0)
                return false;       // nothing happened (couldn't find a filter to delete)


            //-----------------------------------------------------------------
            // Now, construct a new FilterLoadOrder string that removes the 
            // reference to the filter we just removed and save this new string
            //  onto the filters container object
            //
            loadOrder = "";     // wipe out the original string and build a new one

            foreach(string filterName in filterNames)
            {
                if (filterName.ToUpper() != name.ToUpper())
                {
                    if (loadOrder.Length > 0)
                        loadOrder = loadOrder + "," + filterName;
                    else
                        loadOrder = filterName;
                }
            }

            filters.Properties["FilterLoadOrder"][0] = loadOrder;
            filters.CommitChanges();

            return true;
        }
    }




    //=============================================================================================
    //=============================================================================================
    //=============================================================================================
    /// <summary>
    /// Machine CertStore Certificate configurator
    /// This is a simple configurator that installs one certificate to the machine cert store.
    ///
    /// </summary>
        public class XomMachineCertsConfigurator : XomInterfaceConfigurator
        {
            public override bool Commit(IDictionary stateSaver)
            {
                // Blatent hack: the InterfaceKey is NOT a interface name here. We just use it to pass in a string.
                // Which is actually the certificate identifier
                string certIdentifier = base.InterfaceKey;

                LogMessage("Installing certificate to local machine cert store. Identifier=" + certIdentifier);

                CSetupSecureResolver decoder = new CSetupSecureResolver();
                string certFilePath = decoder.SSL_PFXFilePath(certIdentifier);
                string certFilePassword = decoder.SSL_Secret(certIdentifier);

                if (null ==CertImpXAPI.ImportCompletePFX(certFilePath, certFilePassword, true))
                {
                    throw new ApplicationException("Unable to import certificate from " + certFilePath + " to machine store");
                }


                return true;
            }


            public override bool UnCommit(IDictionary stateSaver)
            {
                // we don't delete certificates upon uninstall
                return true;
            }

        }

}



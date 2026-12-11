using System;
using System.IO;
using System.Web;
using System.Configuration;
using System.Reflection;
using System.Collections.Specialized;

namespace xonline.server.activeauth.common
{
    public static class AuthConfig
    {
        public static readonly string ActiveAuthConfigInstanceKey = "AuthSGInstance";
        public static readonly string MaxConcurrentConnectionsKey = "MaxConcurrentConnections";
        public static readonly string EnableRequestPipeliningKey = "EnableRequestPipelining";
        public static readonly string ApplicationSettingsFileName = "authsgsettings.xml";
        public static readonly string ApplicationSettingsSectionName = "appSettings";

        private static string GetStringConfigValue(string configKey)
        {
            NameValueCollection appSettings = ConfigurationManager.AppSettings;
            return appSettings[configKey];
        }

        private static string GetStringConfigValueFromExeContext(string configKey)
        {
            //Try to load the configuration file by explicitly specifying the path; necessary
            //if a loaded web assembly (e.g. called by installutil) needs to access local configuration
            //and is not running in an IIS application pool. Don't bother caching since this will only
            //occur on install / uninstall and not in normal operation (for gateway or aamodule)

            NameValueCollection appSettings = GetAppSettingsFromSettingsFile();
            return appSettings[configKey];
        }

        private static string GetValidatedStringConfigValue(string configKey, string value)
        {
            if (String.IsNullOrEmpty(value))
            {
                throw new ConfigurationErrorsException(
                    String.Format("Auth SG config setting [{0}] cannot be null or empty", configKey));
            }

            return value;
        }

        private static bool GetValidatedBoolConfigValue(string configKey, string value)
        {
            bool retval;
            if (String.IsNullOrEmpty(value) || !bool.TryParse(value, out retval))
            {
                throw new ConfigurationErrorsException(
                    String.Format("Auth SG config setting [{0}] must be 'true' or 'false'", configKey));
            }
            
            return retval;
        }

        private static int GetValidatedIntConfigValue(string configKey, string value)
        {
            int retval;
            if (String.IsNullOrEmpty(value) || !int.TryParse(value, out retval) || retval < 0)
            {
                throw new ConfigurationErrorsException(
                    String.Format("Auth SG config setting [{0}] must be a non-negative integer", configKey));
            }
            
            return retval;
        }
        
        private static NameValueCollection GetAppSettingsFromSettingsFile()
        {
                string assemblyPath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                FileInfo assemblyFileInfo = new FileInfo(assemblyPath);
                
                //The path to web.config will be the parent directory for the currently executing assembly
                //since the install lays out the assemblies in vdir\bin\
                DirectoryInfo webApplicationDir = assemblyFileInfo.Directory.Parent;

                if (webApplicationDir == null)
                {
                    //unexpected -- we are executing in an environment with an unsupported file layout
                    throw new ConfigurationErrorsException("Unsupported file layout in current environment: Auth SG instance name not found");
                }

                try
                {
                    Configuration defaultConfig = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                    AppSettingsSection appSettingsSection = defaultConfig.AppSettings;
                    appSettingsSection.File = Path.Combine(webApplicationDir.FullName, ApplicationSettingsFileName);
                    
                    // Save the default configuration file and refresh.
                    defaultConfig.Save(ConfigurationSaveMode.Modified);
                    ConfigurationManager.RefreshSection(ApplicationSettingsSectionName);

                    return ConfigurationManager.AppSettings;
                }
                catch (ConfigurationException ex)
                {
                    throw new ConfigurationErrorsException("Auth SG instance name not found", ex);
                }
        }

        //Call this from a web application / health checks
        public static string InstanceName
        {
            get
            {
                string instanceName = AuthConfig.GetStringConfigValue(AuthConfig.ActiveAuthConfigInstanceKey);
                return GetValidatedStringConfigValue(AuthConfig.ActiveAuthConfigInstanceKey, instanceName);
            }
        }

        //Only call this for installers or code loading the assembly outside an IIS hosted environment
        public static string InstanceNameInInstallerContext
        {
            get
            {
                string instanceName = AuthConfig.GetStringConfigValueFromExeContext(AuthConfig.ActiveAuthConfigInstanceKey);
                return GetValidatedStringConfigValue(AuthConfig.ActiveAuthConfigInstanceKey, instanceName);
            }
        }

        public static bool EnableRequestPipelining
        {
            get
            {
                string flag = AuthConfig.GetStringConfigValue(AuthConfig.EnableRequestPipeliningKey);
                return GetValidatedBoolConfigValue(AuthConfig.EnableRequestPipeliningKey, flag);
            }
        }
        
        public static int MaxConcurrentConnections
        {
            get
            {
                string flag = AuthConfig.GetStringConfigValue(AuthConfig.MaxConcurrentConnectionsKey);
                return GetValidatedIntConfigValue(AuthConfig.MaxConcurrentConnectionsKey, flag);
            }
        }
    }
}

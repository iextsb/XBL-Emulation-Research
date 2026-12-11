/*
 * Copyright (c) 2008 Microsoft Corporation
 *
 * Xbox Hive Front-Door (xhive)
 *
 * XHiveMgmt.cs
 *
 * Implementation of XMGMT apis
 *
 */

using System;
using System.Collections;
using System.Collections.Generic;

using xonline.common.mgmt;
using xonline.common.config;
using xonline.common.installer;
using xonline.common.service;
using xonline.common.health;

[assembly: XomIisInstallerAttribute( Interface.liveinfo )]
[assembly: XomIisInstallerAttribute( Interface.liveinfo_int )]
[assembly: ConfigAttribute(Component.liveinfo)]

[assembly: FrontEndAppInitialization(typeof(xonline.server.liveinfo.fd.LiveInfoMgmt), "Init")]
[assembly: XomAreaDefinition(XomAreaName.log)]

namespace xonline.server.liveinfo.fd
{
    public class LiveInfoMgmt
    {
        private static void Init()
        {
            // Register XMGMT
            XomControl.ControlRequestEvent += new
                XomControl.ControlRequestEventHandler(
                    LiveInfoMgmt.OnControlRequest
                    );

            // Load from NPDB
            GetLiveConfig.LoadLiveHive( );

            // Register for any new setting changes
            Config.LiveRegistrySettingsChange += new
                LiveRegistrySettingsChangeEventHandler(
                    OnLiveRegistrySettingsChange
                    );

            // Register for any multi-setting changes
            Config.MultiSettingChange += new
                MultiSettingChangeEventHandler(
                    OnMultiSettingsChanged
                    );

            // Load GetNetworkAuthorizationList data
            GetNetworkAuthorizationList.Reload();
        }

        public static void OnLiveRegistrySettingsChange(object sender, EventArgs eventArgs)
        {
            // Someone changed the t_live_registry_settings table. Lets do a
            // an automatic reload
            GetLiveConfig.LoadLiveHive();
        }

        public static void OnMultiSettingsChanged(object sender, MultiSettingChangeEventArgs eventArgs)
        {
            switch (eventArgs.MultiSetting)
            {
            case MultiSetting.liveinfo_allowed_shared_config_names:
                // Someone changed the list of configs that are allowed to be
                // shared. The only way to process this is to reload the hive
                GetLiveConfig.LoadLiveHive();
                break;
            }
        }

        public static void OnControlRequest(object sender, ControlRequestEventArgs args)
        {
            string cmd = args.Command.ToLower();
            switch (args.Command)
            {
                case "help":
                    XomControlConnection.SendMessage(
                        "LiveInfo Server Help\r\n"+
                        "  ReloadNetworkAuthorizationList - Reload the network authorization list\r\n"+
                        "  ReloadNACL                     - Short form of ReloadNetworkAuthorizationList\r\n"+
                        "  ReloadLiveHive                 - Reload the Live Hive\r\n"+
                        "  ListLiveHive                   - Display the contents of the Live Hive\r\n"+
                        "  ListLiveHiveConfig ConfigName  - Display just the top level config, use\r\n"+
                        "                                   ConfigName to get specific name/value\r\n"+
                        "                                   included\r\n"+
                        "  ListLiveSetting SettingName    - Display just the specified setting\r\n"+
                        "  ListTitleNacl titleId          - Displays the endpoints and business\r\n"+
                        "                                   partners configured for this title\r\n", 
                        args.RequestId
                        );
                    args.Handled = true;
                    break;
                case "reloadlivehive":
                    ProcessReloadLiveHive(args);                        
                    args.Handled = true;
                    break;
                case "listlivehive":
                    ProcessListLiveHive(args);
                    args.Handled = true;
                    break;
                case "listlivehiveconfig":
                    ProcessListLiveHiveConfig(args);
                    args.Handled = true;
                    break;
                case "listlivesetting":
                    ProcessListLiveSetting(args);
                    args.Handled = true;
                    break;
                case "reloadnacl":
                case "reloadnetworkauthorizationlist":
                    ProcessReloadNacl(args);
                    args.Handled = true;
                    break;
                case "listtitlenacl":
                    ProcessListTitleNacl(args);
                    args.Handled = true;
                    break;
            }
        }

        public static void ProcessListTitleNacl(ControlRequestEventArgs args)
        {
            UInt32 titleId;
            if (UInt32.TryParse(args.CommandArgs[0], out titleId))
            {
                XomControlConnection.SendMessage(GetNetworkAuthorizationList.ListTitle(titleId), args.RequestId);
            }
            else
            {
                XomControlConnection.SendMessage(String.Format("Invalid titleId. Received:{0}", args.CommandArgs[0]), args.RequestId);
            }
        }

        public static void ProcessReloadNacl(ControlRequestEventArgs args)
        {
            if (GetNetworkAuthorizationList.Reload())
            {
                XomControlConnection.SendMessage("Network Authorization List Cache Reloaded", args.RequestId);
            }
            else
            {
                XomControlConnection.SendMessage("Error reloading network authorization list.  Check eventlog for details.", args.RequestId);
            }
        }

        public static void ProcessReloadLiveHive(ControlRequestEventArgs args)
        {
            HResult hr = GetLiveConfig.LoadLiveHive();
            if (hr == HResult.S_OK)
            {
                XomControlConnection.SendMessage("LiveInfo - Data reloaded from NPDB\r\n", args.RequestId);
            }
            XomControlConnection.SendMessage("LiveInfo - Data reloading failed. Check eventlog\r\n", args.RequestId);
        }

        public static void   ProcessListLiveHive(ControlRequestEventArgs args)
        {
            Dictionary<string, byte[]> rawConfigs = GetLiveConfig.RawConfigs;
            List<LiveHiveConfig>       hiveConfigs = GetLiveConfig.ClientConfigs;
            string                     tempString;
            uint                       hiveCount   = GetLiveConfig.ClientConfigCount;

            tempString = string.Format(
                "Hive contains {0} configurations\r\n",
                hiveCount
                );
            XomControlConnection.SendMessage(
                tempString,
                args.RequestId
                );
            
            // dump each config
            foreach (LiveHiveConfig hiveConfig in hiveConfigs)
            {
                int    length = 0;
                byte[] rawResponse;

                if (rawConfigs.TryGetValue( hiveConfig.Config, out rawResponse) == true)
                {
                    length = rawResponse.Length;
                }

                tempString = string.Format("{0} - {1} bytes\r\n", hiveConfig.Config,length);
                XomControlConnection.SendMessage(
                    tempString,
                    args.RequestId
                    );
            }
        }

        public static void ProcessListLiveHiveConfig(ControlRequestEventArgs args)
        {
            string tempString;
            List<LiveHiveConfig> hiveConfigs = GetLiveConfig.ClientConfigs;
            uint hiveCount                   = GetLiveConfig.ClientConfigCount;
            string configName                = null;

            tempString = string.Format(
                "Hive contains {0} configurations\r\n",
                hiveCount
                );
            XomControlConnection.SendMessage(
                tempString,
                args.RequestId
                );

            if (args.CommandArgs.Length > 0 && string.IsNullOrEmpty(args.CommandArgs[0]) == false)
            {
                configName = args.CommandArgs[0].ToLower();
            }


            bool locatedConfig = false;

            //if we have not defined a specific config name
            //then iterate through all the hiveconfigs
            //if you defined a config name then we
            //will only display that config and exit out of loop
            foreach (LiveHiveConfig hiveConfig in hiveConfigs)
            {
                if (String.IsNullOrEmpty(configName) || (hiveConfig.Config.ToLower() == configName))
                {
                    tempString = string.Format("\r\n{0}\r\n", hiveConfig.Config);
                    XomControlConnection.SendMessage(
                        tempString,
                        args.RequestId
                        );
                }
                
                if (hiveConfig.Config.ToLower() == configName)
                {
                    foreach (NameValuePair nvp in hiveConfig.Settings)
                    {
                            tempString = string.Format(
                                "{0}={1}\r\n",
                                nvp.Name,
                                nvp.Value
                                );
                            XomControlConnection.SendMessage(
                                tempString,
                                args.RequestId
                                );
                    }
                    
                    //we found the one we were looking for
                    //indicate and break out of outer loop
                    locatedConfig = true;
                    break;
                }
            }

            //We were supplied a configName but didnt find it
            if (locatedConfig == false && string.IsNullOrEmpty(configName) == false)
            {
                tempString = string.Format("Config string: \"{0}\" not found\r\n", configName);
                XomControlConnection.SendMessage(
                            tempString,
                            args.RequestId
                            );
            }
        }

        public static void ProcessListLiveSetting(ControlRequestEventArgs args)
        {
            string tempString;
            List<LiveHiveConfig> hiveConfigs = GetLiveConfig.ClientConfigs;
            uint hiveCount                   = GetLiveConfig.ClientConfigCount;
            string settingName               = null;

            tempString = string.Format(
                "Hive contains {0} configurations\r\n",
                hiveCount
                );
            XomControlConnection.SendMessage(
                tempString,
                args.RequestId
                );

            if (args.CommandArgs.Length > 0 && string.IsNullOrEmpty(args.CommandArgs[0]) == false)
            {
                settingName = args.CommandArgs[0].ToLower();
            }
            else
            {
                 XomControlConnection.SendMessage(
                    "No setting name supplied in request for 'listlivesetting'\r\n",
                    args.RequestId
                    );
                 return;
            }

            bool locatedSetting = false;

            //if we have not defined a specific setting name
            //then iterate through all the hiveconfigs
            //if you defined a setting name then we
            //will only display that config name and settings detail
            foreach (LiveHiveConfig hiveConfig in hiveConfigs)
            {
                foreach (NameValuePair nvp in hiveConfig.Settings)
                {
                    if (nvp.Name.ToLower() == settingName)
                    {
                        //send out the main config name
                        tempString = string.Format("\r\n{0}\r\n", hiveConfig.Config);
                            XomControlConnection.SendMessage(
                                tempString,
                                args.RequestId
                                );
            
                        //send out the setting name that matches the specified
                        //name
                        tempString = string.Format(
                            "{0}={1}\r\n",
                            nvp.Name,
                            nvp.Value
                            );
                        XomControlConnection.SendMessage(
                            tempString,
                            args.RequestId
                            );

                        locatedSetting = true;
                        break;
                    }
                } 
            }

            //We were supplied a configName but didnt find it
            if (locatedSetting == false && string.IsNullOrEmpty(settingName) == false)
            {
                tempString = string.Format("Config setting string: \"{0}\" not found\r\n", settingName);
                XomControlConnection.SendMessage(
                            tempString,
                            args.RequestId
                            );
            }
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;

namespace STF.common.config
{

    /// <summary>
    /// Implements a SettingChangeEventHandler that vetos any changes to settings that
    /// are not supposed to be dynamically consumed.
    /// </summary>
    /// <remarks>
    /// This is really a last minute hack to make up for a design shortcoming with the Config class.
    /// The Config library was designed to not accept any changes to items in the NPDB config database
    /// unless a SettingChangeEventHandler was registered with the Config class to allow components that
    /// were not designed to handle dynamic changes. Unfortunatly this did not take into account that 
    /// components that can not handle values to dynamically change might link in untiltiy libraries that
    /// were designed to accept dynamic changes. Once one of these utility libraries regestered an EventHandler
    /// to accept their setting changes, all settings were then allowed to be updated dynamically. 
    /// To get around this issue, this global SettingChangeEventHandler was created that would veto changes for
    /// any item that had not been marked as dynamic.
    /// To mark an item as one that can be dynamically consumed, add a dynamic="true" attribute to
    /// the setting element for that element in the common/config/configItems.xml file. If your setting is not
    /// defined in the XML file, you can also register the setting as dynamic by calling the RegisterDynamicSetting 
    /// method of this class.
    /// </remarks>
    public class SettingChangeFilter
    {
        private static SortedDictionary<string, string> dynamicSettings;

        private static SortedDictionary<string, string> GetDynamicSettingsTable()
        {
            if (dynamicSettings == null)
            {
                lock (typeof(SettingChangeFilter))
                {
                    if (dynamicSettings == null)
                    {
                        SortedDictionary<string, string> newSettingTable = new SortedDictionary<string, string>();

                        foreach (string settingName in Setting.DynamicSettings)
                        {
                            newSettingTable.Add(settingName, settingName);
                        }

                        dynamicSettings = newSettingTable;
                    }
                }
            }

            return dynamicSettings;
        }

        public static void RegisterDynamicSetting(string settingName)
        {
            if (settingName == null)
            {
                throw new ArgumentNullException("settingName");
            }

            SortedDictionary<string, string> dynamicSettingsTable = GetDynamicSettingsTable();

            if (!dynamicSettingsTable.ContainsKey(settingName))
            {
                dynamicSettingsTable.Add(settingName, settingName);
            }
        }

        public static void UnRegisterDynamicSetting(string settingName)
        {
            if (settingName == null)
            {
                throw new ArgumentNullException("settingName");
            }

            SortedDictionary<string, string> dynamicSettingsTable = GetDynamicSettingsTable();

            if(dynamicSettingsTable.ContainsKey(settingName))
            {
                dynamicSettingsTable.Remove(settingName);
            }
        }

        public static void GlobalHandler(object sender, SettingChangeEventArgs e)
        {
            // anything we accept dynamically should be listed here.
            // anything we reject changes to gets the default, which calls VetoSettingChange
            // some servers still register their own handlers to do extra processing
            // when settings change, but those handlers should not call VetoSettingChange,
            // nor should they do anything with any setting that's not listed below.
        
            SortedDictionary<string, string> dynamicSettingsTable = GetDynamicSettingsTable();

            if (!dynamicSettingsTable.ContainsKey(e.Setting))
            {
                Config.VetoSettingChange();
            }
        }
    }
}

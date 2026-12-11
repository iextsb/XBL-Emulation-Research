using System;
using System.Collections;
using System.Threading;
using System.Collections.Generic;
using System.Text;
using System.IO;

using ServerTestFramework;
using ServerTestFramework.Utilities;
using ServerTestFramework.LiveService.Auth;
using ServerTestFramework.Database;
using ServerTestFramework.LiveService.LiveInfo;

using xonline.common.utilities;
using xonline.common.sql.webstore;
using xonline.common.config;

namespace Hive
{
    public class Utils
    {
        public class HiveSettings : IEquatable<HiveSettings>
        {
            public Dictionary<string, string> settings;

            public HiveSettings()
            {
                settings = new Dictionary<string, string>();
            }

            public int Count
            {
                get { return settings.Count; }
            }

            public void Insert(string _setting, string _value)
            {
                settings.Add(_setting, _value);
            }

            public void InsertFromString(string _listOfSettings)
            {
                settings = XRLGetLiveConfig.ParseResponseString(_listOfSettings);
            }

            public string EscapeReplacementReverse(string _setting)
            {
                _setting = _setting.Replace("^=", "=");
                _setting = _setting.Replace("^;", ";");
                _setting = _setting.Replace("^^", "^");

                return _setting;
            }

            public bool SettingExists(string _setting)
            {
                return settings.ContainsKey(_setting);
            }

            public string GetSetting(string _setting)
            {
                if(settings.ContainsKey(_setting))
                {
                    return settings[_setting];
                }
                else
                {
                    return "";
                }
            }

            public bool ValueExists(string _value)
            {
                return settings.ContainsValue(_value);
            }

            public bool Equals(HiveSettings other)
            {
                return this.Equals(other, false);
            }

            public bool Equals(HiveSettings other, Boolean verbose)
            {
                //
                // First verify that the number of settings is the same
                // if it isn't there is no way we will find all the values.
                //
                ValueCheck.Test("Number of settings", settings.Count, other.Count);

                //
                // Check each setting individually to make sure the values
                // a. Exist, and b. Match
                //
                foreach (KeyValuePair<string, string> kvp in settings)
                {
                    // If the setting exists
                    if (other.SettingExists(kvp.Key))
                    {
                        // Check that the value is the same
                        if (kvp.Value != other.GetSetting(kvp.Key))
                        {
                            if (verbose)
                            {
                                Global.RO.Error("Setting Mismatch: Setting:{0} ValueA:{1} ValueB:{2}", kvp.Key, kvp.Value, other.GetSetting(kvp.Key));
                            }
                            return false;
                        }
                        else
                        {
                            if (verbose)
                            {
                                Global.RO.Success("Setting Match: Setting:{0} ValueA:{1} ValueB:{2}", kvp.Key, kvp.Value, other.GetSetting(kvp.Key));
                            }
                        }
                    }
                    else
                    {
                        if (verbose)
                        {
                            Global.RO.Error("Setting not found: {0}", kvp.Key);
                        }
                        return false;
                    }
                }
                return true;
            }
        }

        private static string configTableName = "t_live_registry_settings";

        /// <summary>
        /// Forces the LiveInfo service to reload the live hive settings
        /// </summary>
        public static void ReloadLiveRegistry()
        {
            Global.RO.Debug("Reloading LiveHive  - e :LiveInfo ReloadLiveHive");
            Global.XEnv.ExecuteXmgmtCommand(Interface.liveinfo, "e :LiveInfo ReloadLiveHive", 10);
        }

        /// <summary>
        /// Looks into the config database in npdb and builds the expected
        /// GetLiveConfig result based on the database current state.
        /// </summary>
        /// <param name="_configName">The name that corresponds to the config name to retrieve</param>
        /// <returns></returns>
        public static string GetLiveConfigFromDatabase(string _configName)
        {
            return GetLiveConfigFromDatabase(_configName, -1, -1, Utils.NO_GROUP);
        }

        public static string GetLiveConfigFromDatabase(string _configName, int _build, int _qfe, Guid _betaGuid)
        {
            string configString = "";
            string sqlBase=null, sqlVersion=null, sqlBeta=null;

            //
            // If there was a build number given
            // look up the setting for that config first.
            //
            if (_build != 0)
            {
                sqlVersion = string.Format("SELECT vc_setting, vc_value FROM {0} WHERE vc_client_config = '{1}' AND vc_environment = '{2}' AND si_build = {3} AND si_qfe = {4} AND guid_beta_group_id = '{5}'",
                    configTableName,
                    _configName,
                    Global.XEnv.GetEnv(),
                    _build,
                    _qfe,
                    NO_GROUP);

                if (_betaGuid!=NO_GROUP)
                {
                    sqlBeta = string.Format("SELECT vc_setting, vc_value FROM {0} WHERE vc_client_config = '{1}' AND vc_environment = '{2}' AND si_build = {3} AND si_qfe = {4} AND guid_beta_group_id = '{5}'",
                        configTableName,
                        _configName,
                        Global.XEnv.GetEnv(),
                        _build,
                        _qfe,
                        _betaGuid);
                }
            }

            sqlBase = string.Format("SELECT vc_setting, vc_value FROM {0} WHERE vc_client_config = '{1}' AND vc_environment = '{2}' AND si_build IS {3} AND si_qfe IS {4} AND (guid_beta_group_id = '{5}' OR guid_beta_group_id = '{6}')",
                configTableName,
                _configName,
                Global.XEnv.GetEnv(),
                "NULL",
                "NULL",
                _betaGuid,
                NO_GROUP);

            //concatenate the results of all the queries.  settings that appear first have priority once we filter them later.
            configString+=GetLiveConfigPairsFromDatabaseQuery(sqlBeta);
            configString+=GetLiveConfigPairsFromDatabaseQuery(sqlVersion);
            configString+=GetLiveConfigPairsFromDatabaseQuery(sqlBase);
            return configString;
        }

        private static string GetLiveConfigPairsFromDatabaseQuery(string query)
        {
            if (query==null || query.Length==0)
            {
                return "";
            }

            string configString="";

            Npdb npdb = new Npdb();
            npdb.ConnectToServer();
            System.Data.SqlClient.SqlDataReader reader;
            npdb.ReadData(query, out reader);

            // Loop through all the returned results, and build the expected GetLiveConig result. The current format is <setting>=<value>;
            while (reader.Read())
            {
                string temp = (string)reader[1];
                temp = temp.Replace("^", "^^");
                temp = temp.Replace(";", "^;");
                temp = temp.Replace("=", "^=");
                configString += string.Format("{0}={1};", ((string)reader[0]).Trim().ToLower(), temp);
            }
            reader.Close();

            return configString;
        }

        /// <summary>
        /// Looks into config database and builds a list of all the different
        /// config setting names.
        /// </summary>
        /// <returns></returns>
        public static List<string> GetAllConfigNames()
        {
            List<string> configNames = new List<string>();
            string sql = string.Format("SELECT DISTINCT(vc_client_config) FROM {0}", configTableName);

            //
            // Setup the connection to NPDB and execute the command
            //
            using (Npdb npdb = new Npdb())
            {
                npdb.ConnectToServer();
                System.Data.SqlClient.SqlDataReader reader;
                npdb.ReadData(sql, out reader);

                while (reader.Read())
                {
                    configNames.Add((string)reader[0]);
                }
            }

            return configNames;
        }

        public static bool VerifyHiveSettings(XRLGetLiveConfig xrl, Guid betaGroup)
        {
            return VerifyHiveSettings(xrl, betaGroup, false);
        }
        public static bool VerifyHiveSettings(XRLGetLiveConfig xrl, Guid betaGroup, bool _verbose)
        {
            string expectedSettings = Utils.GetLiveConfigFromDatabase(xrl.Request.configname,
                                                                      xrl.Slot.wBuildNumber,
                                                                      xrl.Slot.wQFENumber,
                                                                      betaGroup);
            string actualSettings = xrl.Response.config;

            Utils.HiveSettings expected = new Utils.HiveSettings();
            Utils.HiveSettings actual = new Utils.HiveSettings();
            expected.InsertFromString(expectedSettings);
            actual.InsertFromString(actualSettings);

            return expected.Equals(actual, _verbose);
        }

        public static Guid INITIAL_BETA_GROUP = new Guid("1A75281C-6B30-4BA8-80C6-66B339F2BA89");
        public static Guid OTHER_BETA_GROUP0 =  new Guid("2A75281C-6B30-1337-80C6-66B339F2BA80");
        public static Guid OTHER_BETA_GROUP1 =  new Guid("2A75281C-6B30-1337-80C6-66B339F2BA81");
        public static Guid OTHER_BETA_GROUP2 =  new Guid("2A75281C-6B30-1337-80C6-66B339F2BA82");
        public static Guid NO_GROUP = Guid.Empty;

        /// <summary>
        /// Inserts entries into the HIVE config table. These settings are totally random string
        /// the entries are inserted as a random string for the setting name and then that same
        /// string in square brackets for the value. That way simple verification can be done if
        /// it is needed. The random string will be prefixed with XLH_, to make clean up much easier
        /// </summary>
        /// <param name="_numRows">Number of random rows to add</param>
        /// <param name="_configName">The config name to enter the rows under.</param>
        public static void FillConfigDatabase(int _numRows, string _configName)
        {
            FillConfigDatabase(_numRows, _configName, 20, -1, -1, NO_GROUP);
        }

        /// <summary>
        /// Inserts entries into the HIVE config table. These settings are totally random string
        /// the entries are inserted as a random string for the setting name and then that same
        /// string in square brackets for the value. That way simple verification can be done if
        /// it is needed. The random string will be prefixed with XLH_, to make clean up much easier
        /// </summary>
        /// <param name="_numRows">Number of random rows to add</param>
        /// <param name="_configName">The config name to enter the rows under.</param>
        /// <param name="_lengthOfEachSetting">Indicates the final length of the setting string returned in the response</param>
        public static void FillConfigDatabase(int _numRows, string _configName, int _lengthOfEachSetting)
        {
            FillConfigDatabase(_numRows, _configName, _lengthOfEachSetting, -1, -1, NO_GROUP);
        }

        /// <summary>
        /// Inserts entries into the HIVE config table. These settings are totally random string
        /// the entries are inserted as a random string for the setting name and then that same
        /// string in square brackets for the value. That way simple verification can be done if
        /// it is needed. The random string will be prefixed with XLH_, to make clean up much easier
        /// </summary>
        /// <param name="_numRows">Number of random rows to add</param>
        /// <param name="_configName">The config name to enter the rows under.</param>
        /// <param name="_lengthOfEachSetting">Indicates the final length of the setting string returned in the response</param>
        /// <param name="_build">The build that the setting applies to</param>
        /// <param name="_qfe">The QFE number that the setting applies to</param>
        /// <param name="_betaGroupId">The beta group the setting applies to</param>
        public static void FillConfigDatabase(int _numRows, string _configName, int _lengthOfEachSetting, int _build, int _qfe, Guid _betaGroupId)
        {
            // Each config setting is generated from a randomly generated 
            // string prefixed with XLH_ used as the name and the value 
            // which is formatted in the response as follows :
            // 
            // XLH_XXXX=[XLH_XXXX];
            if ((_lengthOfEachSetting % 2 != 0) || (_lengthOfEachSetting < 20))
            {
                throw new UnexpectedTestResultException("lengthOfEachSetting must be a multiple of 2 and greater than 20, please update test and try again");
            }

            int lengthOfStringSpace = _lengthOfEachSetting - 4; // account for the =[];
            int lengthOfActualSetting = (lengthOfStringSpace / 2) - 4; // account for the prefix XLH_

            //
            // Setup the connection to NPDB and execute the command
            //
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();
            string sql = "";

            //
            // Generate a random 10 char string, and insert it into the table as the setting,
            // then put it in [] and insert it as the value relating to that setting. Continue
            // do this until we have inserted _numRows worth of data.
            //
            for (int i = 0; i < _numRows; i++)
            {
                string randomString = "XLH_" + ServerTestFramework.Utilities.RandomEx.GlobalRandGen.GenerateRandomString(lengthOfActualSetting);

                //
                // Build and insert the row into the table. The current table config
                // (vc_environment, vc_client_config, vc_setting, vc_value)
                //
                sql += string.Format(
                    "INSERT INTO {0} (guid_setting, vc_environment, vc_client_config, si_build, si_qfe, vc_setting, vc_value, guid_beta_group_id) VALUES ('{1}', '{2}', '{3}', {4}, {5}, '{6}', '[{7}]', '{8}') \n",
                    configTableName,
                    Guid.NewGuid(),
                    xonline.common.config.Config.Environment,
                    _configName,
                    (_build < 0) ? "NULL" : _build.ToString(),
                    (_qfe < 0) ? "NULL" : _qfe.ToString(),
                    randomString, // vc_setting
                    randomString, // vc_value
                    _betaGroupId
                    );
            }

            Global.RO.Debug(sql);

            if (0 == npdb.IssueCommand(sql))
            {
                Global.RO.Error("0 rows affected");
            }
        }

        /// <summary>
        /// Goes through the config database and removes all settings that are prefixed with
        /// 'XLH_' this way we don't leave the database full of random settings.
        /// </summary>
        /// <returns></returns>
        public static int EmptyConfigDatabase()
        {
            return EmptyConfigDatabase("XLH_", null);
        }

        /// <summary>
        /// Goes through the config database and removes all settings that are LIKE the
        /// passed in setting name.
        /// </summary>
        /// <param name="_settingLike">The setting name to match with LIKE %[setting]%</param>
        /// <param name="_configName">The config name to remove those settings from. Pass null for all.</param>
        /// <returns></returns>
        public static int EmptyConfigDatabase(string _settingLike, string _configName)
        {
            //
            // Setup the connection to NPDB and execute the command
            //
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();
            string sql;

            //
            // Delete any row from that table whos setting is LIKE _settingLike
            //
            if (_configName != null)
            {
                sql = string.Format("DELETE FROM {0} WHERE vc_setting LIKE '%{1}%' AND vc_client_config = '{2}'", configTableName, _settingLike, _configName);
            }
            else
            {
                sql = string.Format("DELETE FROM {0} WHERE vc_setting LIKE '%{1}%'", configTableName, _settingLike);
            }

            int numRows = npdb.IssueCommand(sql);
            npdb.Close();

            Global.RO.Success("Removed [{0}] rows for {1} from {2}", numRows, _configName, configTableName);
            return numRows;
        }

        /// <summary>
        /// Removes a single setting from the config database
        /// </summary>
        /// <param name="_settingName">Setting name to remove</param>
        /// <param name="_configName">Which configuration to remove the setting from. Pass null for all.</param>
        /// <returns></returns>
        public static int RemoveConfigDatabaseSetting(string _settingName, string _configName)
        {
            //
            // Setup the connection to NPDB and execute the command
            //
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();
            string sql;

            //
            // Delete any row from that table whos setting is LIKE _settingLike
            //
            if (_configName != null)
            {
                sql = string.Format("DELETE FROM {0} WHERE vc_setting LIKE '%{1}%' AND vc_client_config = '{2}'", configTableName, _settingName, _configName);
            }
            else
            {
                sql = string.Format("DELETE FROM {0} WHERE vc_setting = '{1}'", configTableName, _settingName);
            }

            Global.RO.Info(sql);

            int numRows = npdb.IssueCommand(sql);
            npdb.Close();

            return numRows;
        }

        public static int AddConfigDatabaseSetting(string _settingName, string _settingValue, string _configName, string _environment)
        {
            //
            // Setup the connection to NPDB and execute the command
            //
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();
            string sql;

            if (_environment == null)
            {
                sql = string.Format(
                    "INSERT INTO {0} (vc_environment, vc_setting, vc_client_config, vc_value) VALUES ('{1}', '{2}', '{3}', '{4}')",
                    configTableName,
                    xonline.common.config.Config.Environment,
                    _settingName,
                    _configName,
                    _settingValue
                    );
            }
            else
            {
                sql = string.Format(
                    "INSERT INTO {0} (vc_environment, vc_setting, vc_client_config, vc_value) VALUES ('{1}', '{2}', '{3}', '{4}')",
                    configTableName,
                    _environment,
                    _settingName,
                    _configName,
                    _settingValue
                    );
            }

            Global.RO.Debug(sql);

            int numRows = npdb.IssueCommand(sql);
            npdb.Close();

            if(numRows < 1)
            {
                throw new Exception(string.Format("{0} FAILED", sql));
            }

            return numRows;
        }

        public static int AddConfigDatabaseSetting2(string _configName, int? _build, int? _qfe, string _settingName, string _settingValue, Guid _group)
        {
            Npdb npdb = new Npdb();
            npdb.ConnectToServer();
            string sql;


            sql = string.Format("insert into {0} (vc_environment, vc_client_config, si_build, si_qfe, vc_setting, vc_value, guid_beta_group_id) "+
                                "values          ({1},            {2},              {3},      {4},    {5},        {6},      {7})",
                configTableName,
                QueryGenerator.EvaluateObject(Global.XEnv.GetEnv()),
                QueryGenerator.EvaluateObject(_configName),
                QueryGenerator.EvaluateObject(_build),
                QueryGenerator.EvaluateObject(_qfe),
                QueryGenerator.EvaluateObject(_settingName),
                QueryGenerator.EvaluateObject(_settingValue),
                QueryGenerator.EvaluateObject(_group)
                );

            Global.RO.Debug(sql);

            int numRows = npdb.IssueCommand(sql);
            npdb.Close();

            if(numRows < 1)
            {
                throw new Exception(string.Format("{0} FAILED", sql));
            }

            return numRows;
        }

        public static string DeserializeConfigBlocks(ServerTestFramework.XeGenericBlock[] _blocks)
        {
            ServerTestFramework.BlockDeserializer deserializer = new BlockDeserializer(_blocks);
            byte[] clear = deserializer.Deserialize();
            return System.Text.UTF8Encoding.UTF8.GetString(clear);
        }

        public static void EnsureMachineInGroup(ulong machinePuid, Guid groupId)
        {
            MachineEditor machineEditor = MachineEditor.FromId(machinePuid);
            BetaGroupEditor groupEditor = BetaGroupEditor.CreateOrUseExistingId(groupId);
            groupEditor.AddMachine(machinePuid);
            Global.RO.Warn("Ensured group {0} has machine 0x{1:x8}.", groupEditor.Id, machinePuid);
        }

        public static void RemoveMachineAndGroup(ulong machinePuid, Guid groupId)
        {
            BetaGroupEditor.NukeGroup(groupId);
            MachineEditor machineEditor = MachineEditor.FromId(machinePuid);
            machineEditor.CompletelyRemoveMachine();
        }
    }
}


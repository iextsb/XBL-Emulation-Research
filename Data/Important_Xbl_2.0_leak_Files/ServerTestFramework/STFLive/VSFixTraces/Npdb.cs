using System;
using System.Data.SqlClient;
using System.Data;
using System.Collections;

namespace STF.common.config
{
   public partial class ConfigInstance
   {
        internal class NpdbAccess
        {
            public static Hashtable GetBatchSettingsFromDB(string npdbConnectionString, string szEnvironment, int iSiteId, string szServer, string szComponent, string szXmlQuery)
            {
                //This calls NPDB p_config_batch_get_settings_ranked
                //input XML String = <a vc_setting="" /> ==> NOTE ALL SETTINGS MUST BE UNIQUE
                //output RowSet = (vc_setting, vc_value)
                //If the setting is not found in NPDB, vc_value is NULL.
                //NOTE: the old common config used to throw an exception when vc_value is NULL
                Hashtable htSettings = new Hashtable();
                
                using (SqlConnection npdbConnection = new SqlConnection(npdbConnectionString))
                {
                    npdbConnection.Open();

                    SqlCommand cmd = npdbConnection.CreateCommand();
                    cmd.CommandText = "p_config_batch_get_settings_ranked";
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("@vc_environment_override_info", SqlDbType.NVarChar).Value = szEnvironment;
                    cmd.Parameters.Add("@i_site_id_override_info", SqlDbType.Int).Value = iSiteId;
                    cmd.Parameters.Add("@vc_server_override_info", SqlDbType.NVarChar).Value = szServer;
                    cmd.Parameters.Add("@vc_component_override_info", SqlDbType.NVarChar).Value = szComponent;
                    cmd.Parameters.Add("@xml_setting_input", SqlDbType.Xml).Value = szXmlQuery;

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader != null)
                        {
                            while (reader.Read())
                            {
                                string szValue = null;

                                string szSetting = (string) reader["vc_setting"];

                                if (!DBNull.Value.Equals(reader["vc_value"]))
                                {
                                    szValue = (string) reader["vc_value"];
                                }

                                if (null == szValue)
                                {
                                    //The setting does not exist or has been deleted
                                    string szMessage = String.Format("Expected Setting {0} not found in NPDB", szSetting);

                                    LogNtEvent("XblConfig", szMessage, ConfigEvent.Id.COMMON_SETTING_BATCH_SETTING_DELETED);
                                    continue; //move to next setting
                                }

                                SettingsKey settingkey = new SettingsKey(szEnvironment, iSiteId, szServer, szComponent,
                                                                         szSetting);

                                if (null == htSettings[settingkey])
                                {
                                    htSettings.Add(settingkey, szValue);
                                }
                            }
                        }
                    }
                }

                return htSettings;
            }


            public static Hashtable GetBatchBucketsFromDB(string npdbConnectionString, string szXmlQuery)
            {
                Hashtable htBuckets = new Hashtable();
                
                using (SqlConnection npdbConnection = new SqlConnection(npdbConnectionString))
                {
                    npdbConnection.Open();

                    SqlCommand cmd = npdbConnection.CreateCommand();
                    cmd.CommandText = "p_config_batch_get_interface_buckets";
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("@xml_bucket_input", SqlDbType.Xml).Value = szXmlQuery;

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader != null)
                        {
                            while (reader.Read())
                            {
                                string szEnvironment = (string) reader["vc_environment"];
                                string szInterface = (string) reader["vc_interface"];
                                uint titleId = (uint) ((int) reader["i_title_id"]);
                                uint bucketId = (uint) ((int) reader["i_bucket"]);

                                if (
                                    DBNull.Value.Equals(reader["vc_server"]) &&
                                    DBNull.Value.Equals(reader["vc_next_server"]) &&
                                    DBNull.Value.Equals(reader["dt_migration_start"]) &&
                                    DBNull.Value.Equals(reader["vc_info1"]) &&
                                    DBNull.Value.Equals(reader["vc_info2"]) &&
                                    DBNull.Value.Equals(reader["vc_info3"]) &&
                                    DBNull.Value.Equals(reader["vc_info4"])
                                    )
                                {
                                    //The bucket does not exist or has been deleted
                                    string szMessage =
                                        String.Format(
                                            "Expected Bucket {0} Interface {1} Title {2} Environment {3} not found in NPDB",
                                            bucketId, szInterface, titleId, szEnvironment);

                                    LogNtEvent("XblConfig", szMessage, ConfigEvent.Id.COMMON_BUCKET_BATCH_DELETED);
                                    continue; //move to next bucket
                                }

                                InterfaceBucketKey bucketKey = new InterfaceBucketKey(szEnvironment, szInterface,
                                                                                      titleId, bucketId);
                                BucketServer bucketserver = new BucketServer(szInterface);

                                bucketserver.CurrentServerName = ((string) reader["vc_server"]).ToUpper();
                                bucketserver.NextServerName = ((string) reader["vc_next_server"]).ToUpper();
                                bucketserver.NextServerStart = (DateTime) reader["dt_migration_start"];
                                bucketserver.Info1 = (string) reader["vc_info1"];
                                bucketserver.Info2 = (string) reader["vc_info2"];
                                bucketserver.Info3 = (string) reader["vc_info3"];
                                bucketserver.Info4 = (string) reader["vc_info4"];

                                if (null == htBuckets[bucketKey])
                                {
                                    htBuckets.Add(bucketKey, bucketserver);
                                }
                            }
                        }
                    }
                }

                return htBuckets;
            }


            //returns A hash table of ArrayList, Hashtable1 =  (function, ArrayList) and ArrayList = (table)
            public static Hashtable GetAllRefreshFunctions(string npdbConnectionString)
            {
                Hashtable htFunctionTableMapping = new Hashtable();
                
                using (SqlConnection npdbConnection = new SqlConnection(npdbConnectionString))
                {
                    npdbConnection.Open();

                    SqlCommand cmd = npdbConnection.CreateCommand();
                    cmd.CommandText = "p_config_get_all_refresh_functions";
                    cmd.CommandType = CommandType.StoredProcedure;

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader != null)
                        {
                            while (reader.Read())
                            {
                                string szfunction = "";
                                string sztable = "";
                                try
                                {
                                    szfunction = (string) reader["vc_function"];
                                    sztable = (string) reader["vc_table"];

                                    //converting the function to internal enum
                                    NpdbRefreshTypes refreshType =
                                        (NpdbRefreshTypes)
                                        Enum.Parse(typeof (NpdbRefreshTypes), szfunction);

                                    if (null == htFunctionTableMapping[refreshType])
                                    {
                                        htFunctionTableMapping.Add(refreshType, new ArrayList());
                                    }

                                    ArrayList arrTableExist = (ArrayList) htFunctionTableMapping[refreshType];
                                    arrTableExist.Add(sztable);
                                }
                                catch (Exception e)
                                {
                                    LogNtEvent(
                                        "XblConfig", String.Format(
                                        "Error Processing Refresh Functions szFunction {0}, szTable {1}\r\n {2}",
                                        szfunction, sztable, e), ConfigEvent.Id.COMMON_CONFIG_GET_REFRESH_FUNCTIONS
                                    );
                                }
                            }
                        }
                    }
                }

                return htFunctionTableMapping;
            }
        }
  }
}

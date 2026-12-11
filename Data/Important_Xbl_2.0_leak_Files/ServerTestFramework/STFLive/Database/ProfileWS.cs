using System;
using System.Collections;
using System.Data;
using System.Data.SqlTypes;
using System.Globalization;
using System.Threading;

using Microsoft.Webstore.WstClient;
using xonline.common.sql.webstore;
using xonline.common.config;
using xonline.common.service;
using xonline.common.protocol;
using Microsoft.Xbox.Privacy.Client;
using ServerTestFramework.LiveService;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Summary description for ProfileWS.
    /// </summary>
    public class ProfileWS
    {
        private const string ProfileWebstoreApp = "profiledb";

        #region Settings

        static public void ResetUserSetttings(ulong puid)
        {
            // Query for all settings for the puid and remove them from the cache
            CacheRemoveUserSettings(puid);

            string query = "delete from t_user_settings where bi_user_puid='" + puid.ToString() + "'";

            WebstoreDB.ExecuteSQLNonQuery(ProfileWebstoreApp, query, puid);

            try
            {
                PrivacyClientInternal client = new PrivacyClientInternal(new XConfig().GetVirtualInterface("privacy_int"));
                client.SetProfilePrivacy(puid, 0);
            }
            catch (Exception)
            {
                // This can throw a valid exception when we're using made-up users
            }

            System.Threading.Thread.Sleep(100);
        }

        public static bool SetUserProfileItemDirect(uint titleId, ulong userId, DateTime changeTime, uint settingId, byte[] value)
        {
            int rowsModified = 0;

            using (WSClient wsClient = new WSClient(ProfileWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                wsClient.ClearParameters();
                wsClient.Partition = wsClient.CalcPartition(userId);

                wsClient.StoredProc = "p_user_settings_write";

                wsClient.AddParameter("@bi_user_puid", userId);
                wsClient.AddParameter("@si_hash_bucket", wsClient.Partition);

                using (DataTable dtUserSettings = new DataTable())
                {
                    dtUserSettings.Locale = CultureInfo.InvariantCulture;

                    dtUserSettings.Columns.Add("bi_user_piud", typeof(long));
                    dtUserSettings.Columns.Add("i_title_id", typeof(int));
                    dtUserSettings.Columns.Add("i_setting_id", typeof(int));
                    dtUserSettings.Columns.Add("vb_value", typeof(byte[]));
                    dtUserSettings.Columns.Add("dt_change_datetime", typeof(DateTime));

                    if (changeTime < (DateTime)SqlDateTime.MinValue)
                    {
                        changeTime = (DateTime)SqlDateTime.MinValue;
                    }

                    dtUserSettings.Rows.Add(
                        (long)userId,
                        (int)titleId,
                        (int)settingId,
                        value,
                        changeTime);

                    wsClient.Parameters.AddWithValue("@user_settings", dtUserSettings);

                    using (WstDataReader reader = wsClient.Execute())
                    {
                        if (reader.Read())
                        {
                            rowsModified = (int)reader["i_total_count"];
                        }
                    }
                }

                return (rowsModified == 1);
            }
        }

        public static byte[] StatsGetUserSettings(uint titleId, ulong userId, uint settingId)
        {
            WstDataReader reader;

            using (WSClient wsClient = new WSClient(ProfileWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                using (DataTable dtUserSettings = new DataTable())
                {
                    dtUserSettings.Locale = CultureInfo.InvariantCulture;

                    dtUserSettings.Columns.Add("bi_user_puid", typeof(long));
                    dtUserSettings.Columns.Add("i_title_id", typeof(int));
                    dtUserSettings.Columns.Add("i_setting_id", typeof(int));
                    dtUserSettings.Columns.Add("vb_value", typeof(byte[]));
                    dtUserSettings.Columns.Add("dt_change_datetime", typeof(DateTime));

                    dtUserSettings.Rows.Add(
                        (long)userId,
                        (int)titleId,
                        (int)settingId,
                        null,
                        null);

                    wsClient.ClearParameters();
                    wsClient.StoredProc = "p_user_settings_read";
                    wsClient.Partition = wsClient.CalcPartition(userId);

                    wsClient.Parameters.AddWithValue("@user_settings", dtUserSettings);

                    reader = wsClient.Execute();

                    byte[] data = null;
                    // populate the values back into the settings items
                    try
                    {
                        int valueOrd = reader.GetOrdinal("vb_value");

                        data = (byte[])reader.GetSqlBinary(valueOrd);
                    }
                    finally
                    {
                        reader.Close();
                        dtUserSettings.Rows.Clear();
                    }

                    return data;
                }
            }
        }

        #endregion // Settings

        #region ConsoleAuditList

        // For Console Audit List API tests, need to clear out the users
        static public void ResetUserConsoleAuditList(ulong puid)
        {
            // Clear out all the console audit list rows for the user specified
            string query = "delete from t_user_console_audit_list where bi_user_puid='" + puid.ToString() + "'";
            WebstoreDB.ExecuteSQLNonQuery(ProfileWebstoreApp, query, puid);

            Thread.Sleep(50);
        }

        // For Console Audit List API tests, validation of row count for upload's
        static public int UserConsoleAuditListCount(ulong puid)
        {
            int count = 0;
            // Clear out all the console audit list rows for the user specified
            string query = "select count(*) from t_user_console_audit_list where bi_user_puid='" + puid.ToString() + "'";
            count = (int)WebstoreDB.ExecuteSQLScalar(ProfileWebstoreApp, query, puid);
            Thread.Sleep(50);
            return count;
        }

        // For Console Audit List API tests, validation of the i_first_seen_ordinal column for uploads
        static public int UserConsoleAuditListFirstSeenOrdinalValue(ulong puid, ulong uploadingconsoleId, ulong signingconsoleId, ulong machineconsoleId)
        {
            int retFirstSeenOrdinal = 0;
            // Clear out all the console audit list rows for the user specified
            string query = "select i_first_seen_ordinal from t_user_console_audit_list where bi_user_puid='" + puid.ToString() + "'";
            query += " and bi_uploading_machine_console_id=" + uploadingconsoleId + " and bi_signing_machine_console_id=" + signingconsoleId + " and bi_machine_console_id=" + machineconsoleId;

            using (WSClient ws = new WSClient(ProfileWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = query;

                    using (WstDataReader myDataReader = ws.Execute())
                    {
                        if (myDataReader.Read())
                        {
                            // I only care about this field for the validation
                            retFirstSeenOrdinal = Convert.ToInt32(myDataReader.GetValue(myDataReader.GetOrdinal("i_first_seen_ordinal")));
                        }

                        myDataReader.Close();
                    }
                }
            }

            return retFirstSeenOrdinal;
        }

        #endregion // ConsoleAuditList


        // With Acceleration, we need to remove each key individually (and this is just more correct anyway)
        // So this function will select all the settings for a user and then remove them all from the cache
        // Call this function BEFORE clearing the database obviously.
        static public void CacheRemoveUserSettings(ulong puid)
        {
            ArrayList settings = new ArrayList();
            byte[][] keys;
            string readquery = "select i_setting_id, i_title_id from t_user_settings where bi_user_puid='" + puid.ToString() + "'";

            Acceleration accCache = new Acceleration(Interface.ProfileCache);

            using (WSClient ws = new WSClient(ProfileWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = readquery;

                    using (WstDataReader myDataReader = ws.Execute())
                    {
                        while (myDataReader.Read())
                        {
                            uint title = (uint)Convert.ToInt32(myDataReader.GetValue(myDataReader.GetOrdinal("i_title_id")));
                            uint settingId = (uint)Convert.ToInt32(myDataReader.GetValue(myDataReader.GetOrdinal("i_setting_id")));
                            settings.Add(ProfileDefs.BuildCacheKey(settingId, title, puid));
                        }

                        // Now that we have all the settings, remove them
                        if (settings.Count != 0)
                        {
                            keys = (byte[][])settings.ToArray(typeof(byte[]));
                            accCache.Remove(keys);
                        }

                        myDataReader.Close();
                    }
                }
            }

            return;
        }
    }
}

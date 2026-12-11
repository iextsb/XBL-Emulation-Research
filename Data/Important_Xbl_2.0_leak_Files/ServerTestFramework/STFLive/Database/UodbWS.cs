using System;
using System.Text;
using System.Data;
using System.Data.SqlClient;
using System.Data.Common;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Diagnostics;
using System.Xml;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Billing;
using ServerTestFramework.LiveService.UserAccount;
using ServerTestFramework.WebWidget;
using ServerTestFramework.Utilities;

using Microsoft.Webstore.WstClient;
using xonline.common.sql.webstore;
using xonline.common.config;
using xonline.common.crypto;
using xonline.common.protocol;
using Microsoft.Xbox.Privacy.Client;
using Microsoft.Xbox.Privacy.Interfaces;
using ServerTestFramework.LiveService.UserSettings;

using LiveUserSetting = ServerTestFramework.LiveService.UserSettings.UserSetting;
using TestSyncSettingsRequest = ServerTestFramework.LiveService.UserSettings.SyncSettingsRequest;
using TestSyncSettingsResponse = ServerTestFramework.LiveService.UserSettings.SyncSettingsResponse;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Interfaces with the UODB WebStore - taking into account partitioned tables
    /// </summary>
    public class UodbWS
    {
        //static constructor
        static UodbWS()
        {
            //We can catch the first time UodbWS is referenced here and force the environment to be reset.
            //This doesn't catch cases where the environment is changed after starting, but it's an improvement over never catching it.
            Global.ResetEnvironment();
        }

        //One ring to rule them all.  Is this used anywhere? Nothing in this file seems to...
        static public ArrayList m_Kingdoms;

        /// <summary>
        /// Delegate for a handler that is called when a webstore query has completed.
        /// </summary>
        /// <param name="reader"></param>
        public delegate void HandleWebstoreReader( WstDataReader reader );

        // don't use and will be removed. Use ExecuteSQLScalar(string sql, object hash)
        /// <summary>
        /// Run the sql, expecting a certain value.  Returns true if all returned
        /// scalars match the expected result.  The query *must* expect an integer
        /// response, and is best used with a SELECT COUNT(*)... type of query.
        /// </summary>
        /// <param name="sql">The SQL query used</param>
        /// <param name="result">The expected value the query should return.</param>
        /// <returns></returns>
        static public bool ExecuteScalarExpectingResult(string sql, int expected)
        {
            Global.RO.Warn("Method UodbWS.ExecuteScalarExpectingResult() shouldn't be used.");
            return (expected == (int)ExecuteSQLScalar(sql, null));
        }

        // don't use this one. Use ExecuteSQLNonQuery(string sql, object hash) instead.
        static public int ExecuteNonQuery(string sql)
        {
            Global.RO.Warn("Method UodbWS.ExecuteNonQuery() shouldn't be used.");
            return ExecuteSQLNonQuery(sql, null);
        }

        // Using Webstore. select statement only, can set to AnyPartition by making hash to null
        public static object ExecuteSQLScalar(string sql, object hash)
        {
            return WebstoreDB.ExecuteSQLScalar(ConfigUtil.UodbWebstoreApp, sql, hash);
        }

        // Using Webstore. WRITEONLY command type, can set to All Physical Partitions by makeing hash to null
        public static int ExecuteSQLNonQuery(string sql, object hash)
        {
            return WebstoreDB.ExecuteSQLNonQuery(ConfigUtil.UodbWebstoreApp, sql, hash);
        }

        // Using Webstore. WRITEONLY command type, can set to All Physical Partitions by makeing hash to null
        public static int ExecuteSQLNonQuery(string sql, object hash, int timeoutInS)
        {
            return WebstoreDB.ExecuteSQLNonQuery(ConfigUtil.UodbWebstoreApp, sql, hash, timeoutInS);
        }

        public static void ExecuteSQLSelect(string sql, HandleWebstoreReader handler)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    handler( r );
                }
            }
        }

        /// <summary>
        /// Executes a SQL SELECT statement using the provided UodbTable object. Results
        /// are stored in the dbtable.
        /// </summary>
        /// <param name="dbtable">UodbTable object to use. Must have 1 or more constraints
        /// set. Expected to only return 1 row.</param>
        public static int ExecuteSQLSelect(UodbTable dbtable)
        {
            return ExecuteSQLSelect(dbtable, null);
        }

       // for speical tables like t_dmp_purchase_transaction_music_details and t_dmp_purchase_transaction_music_items,
        // the hash column is userPuid, but it is not a column in the table, instead it is borrowed from another table, for this
        // case, t_dmp_purchase_transactions table. So we add the hashCol as the second input parameter here
        public static int ExecuteSQLSelect(UodbTable dbtable, object hashCol)
        {
            return WebstoreDB.ExecuteSQLSelect(ConfigUtil.UodbWebstoreApp, dbtable, hashCol);
        }

        /// <summary>
        /// Executes a SQL UPDATE statement using the provided UodbTable object.
        /// </summary>
        /// <param name="dbtable">UodbTable object to use. Must have 1 or more constraints
        /// set and 1 or more properties to update.</param>
        public static int ExecuteSQLUpdate(UodbTable dbtable)
        {
            string sql = dbtable.GetSqlUpdateStatement();
            Global.RO.Debug("Executing UodbTable UPDATE: {0}", sql);
            return ExecuteSQLWriteOnly(dbtable, sql);
        }

        /// <summary>
        /// Executes a SQL DELETE statement using the provided UodbTable object.
        /// </summary>
        /// <param name="dbtable">UodbTable object to use. Must have 1 or more constraints
        /// set.</param>
        public static int ExecuteSQLDelete(UodbTable dbtable)
        {
            string sql = dbtable.GetSqlDeleteStatement();
            Global.RO.Debug("Executing UodbTable DELETE: {0}", sql);
            return ExecuteSQLWriteOnly(dbtable, sql);
        }

        public static int ExecuteSQLWriteOnly(UodbTable dbtable, string sql)
        {
            object hash = WebstoreDB.GetHashFromUodbTable(dbtable);
            // The new trigger will update the change datetime as well, thus returning 2
            // updated rows. Divide by 2 to "fix" this.
            return ExecuteSQLNonQuery(sql, hash) / 2;
        }

        // execute the Sproc on all UODB physical partitions
        public static void ExecSProc(StoredProc sproc)
        {
            ExecuteSQLNonQuery(sproc.GenerateExecString(), null);
        }

        // Using Webstore. "select count" statement only.  Sums together the scalar returned for each partition and returns that.
        public static uint ExecuteSQLSelectCount(string sql)
        {
            return WebstoreDB.ExecuteSQLSelectCount(ConfigUtil.UodbWebstoreApp, sql);
        }

        // get the total number of physical partitions
        public static int WstPhysicalPartitionCount()
        {
            return WebstoreDB.WstPhysicalPartitionCount(ConfigUtil.UodbWebstoreApp);
        }

        // get the logical partition from hash (si_hash_bucket)
        public static int GetHashBucket(object hash)
        {
            return WebstoreDB.GetHashBucket(ConfigUtil.UodbWebstoreApp, hash);
        }

        private static void SetHashValue(WSClient ws, object hash)
        {
            Type t = hash.GetType();
            if (t == typeof(ulong))
                ws.SetHashVal((ulong)hash);
            else if (t == typeof(long))
                ws.SetHashVal((long)hash);
            else if (t == typeof(string))
                ws.SetHashVal((string)hash);
            else if (t == typeof(System.Guid))
                ws.SetHashVal((System.Guid)hash);
            else
                throw new UnexpectedTestResultException("Only ulong, long, string, and guid types are supported for hash values.");
        }

        //------------------------------------------------------------
        // user related

        public static string WhatServerIsTheUserOn(ulong puid)
        {
            string server = null;
            DoesUserExist(puid, out server);

            return server;
        }

        public static ulong DoesUserExist(string gamertag, out string server)
        {
            server = null;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                // Data is partitioned by gamertag
                ws.PartitionType = WstPartitionType.Logical;
                ws.StoredProc = "dbo.p_xuacs_get_user_acct_by_name";
                ws.SetHashVal(gamertag);

                ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                ws.AddParameter("@vc_gamertag", gamertag);
                ws.AddParameter(ParamType.OUTPUT, "@bi_user_puid", (ulong)0);

                ws.ExecuteNonQuery();

                // user not found
                uint hr = (uint)ws.GetIntParameter("@ret");
                if (HResult.Failed(hr))
                {
                    return 0;
                }

                // user found
                server = ws.Command.Database.Server.Name;
                return (ulong)ws.GetLongParameter("@bi_user_puid");
            }
        }

        /// <summary>
        /// Searches for a given user
        /// </summary>
        /// <param name="Puid">PUID of user</param>
        /// <returns>PUID of user</returns>
        /// <remarks>
        /// Searches for a given user
        ///returns the puid of the user if it finds a match, otherwise 0
        ///
        ///The reason why it returns a puid instead of a bool is to make this function return code
        ///compatible with DoesUserExist(string)
        ///</remarks>
        public static ulong DoesUserExist(ulong Puid, out string server)
        {
            server = null;
            ulong bRet = 0;
            string sql = "SELECT bi_user_puid, vc_gamertag FROM dbo.t_users WHERE bi_user_puid = " + Puid;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(Puid);
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        bRet = (ulong)r.GetInt64(0);
                    }

                    r.Close();

                    // user found
                    if (bRet != 0)
                        server = ws.Command.Database.Server.Name;

                    return bRet;
                }
            }
        }

        /*
         * Searches all UODB servers for a given user
         * returns the puid of the user if it finds a match, otherwise 0
         */
        public static ulong DoesUserExist(string gamertag)
        {
            string server = null;
            return DoesUserExist(gamertag, out server);
        }

        /*
         * Searches all UODB servers for a given user
         * returns the puid of the user if it finds a match, otherwise 0
         *
         * The reason why it returns a puid instead of a bool is to make this function return code
         * compatible with DoesUserExist(string)
         */
        public static ulong DoesUserExist(ulong Puid)
        {
            string server = null;
            return DoesUserExist(Puid, out server);
        }

        /// <summary>
        /// Searches for a given owner and dependent pair from t_family_membership
        /// </summary>
        public static bool DoesOwnerDependentExist(ulong OwnerPassportPuid, ulong UserPuid)
        {
            int count = 0;
            string sql = "SELECT count(*) FROM dbo.t_family_membership WHERE bi_user_puid = @bi_user_puid and bi_owner_passport_puid = @bi_owner_passport_puid";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(OwnerPassportPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", UserPuid);
                ws.AddParameter("@bi_owner_passport_puid", OwnerPassportPuid);

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    count = (int)ret;
                }

                return (count == 1);
            }
        }

        /// <summary>
        /// Searches for a subscription for a user
        /// </summary>
        public static bool DoesUserCurrentOwnSubscription(ulong userPuid, Guid offerId, Guid offerInstance)
        {
            int count = 0;
           
            string sql = "select count(*) from t_subscriptions where bi_primary_puid = 0x" + userPuid.ToString("X") +
                " and dt_start_date <= getutcdate() and dt_end_date > getutcdate() and i_subscription_status_id = 1" +
                " and uid_catalog_offerid = '" + offerId + "' and uid_catalog_offerinstance_id = '" + offerInstance + "'";
            Global.RO.Info("Executing sql: " + sql);

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    count = (int)ret;
                }

                return (count == 1);
            }
        }


        /// <summary>
        /// Get max user puid
        /// </summary>
        /// <returns>ulong</returns>
        public static ulong GetMaxXuid()
        {
            ulong maxPuid = 0;
            string sql = "SELECT max(bi_user_puid) FROM dbo.t_users";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;

                    using (WstDataReader r = ws.Execute())
                    {
                        if (r.Read())
                        {
                            ulong temp = (ulong)r.GetInt64(0);
                            if (temp > maxPuid)
                            {
                                maxPuid = temp;
                            }
                        }

                        r.Close();
                    }
                }
            }

            return maxPuid;
        }

        /// <summary>
        /// Do a direct gamertag to puid look up.
        /// This method used to hit t_users on all partitions. It should be hitting
        /// t_user_names on the gamertag partition, since that's the point of the
        /// table. You must hash gamerTag in lowercase form!
        /// </summary>
        /// <param name="_gamertag">gamertag</param>
        /// <returns>puid of gamertag</returns>
        public static ulong GetUserIDFromGamerTag(string _gamertag)
        {
            return DoesUserExist(_gamertag);
        }

        /// <summary>
        /// Lookup the gamertag of a user puid
        /// </summary>
        /// <param name="userPuid">user's puid</param>
        /// <returns>Gamertag</returns>
        public static string GetGamertag(ulong puid)
        {
            string strRet = "";
            string sql = "SELECT vc_gamertag from dbo.t_users WHERE bi_user_puid = " + puid;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(puid);
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        strRet = (string)r.GetString(0);
                    }

                    r.Close();
                    return strRet;
                }
            }
        }

        public static bool IsUserQueued(ulong puid)
        {
            ulong bRet = 0;
            string sql = "SELECT bi_user_puid FROM dbo.t_user_billing_queue WHERE bi_user_puid = " + puid;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(puid);
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        bRet = (ulong)r.GetInt64(0);
                    }

                    r.Close();
                    return (bRet == puid);
                }
            }
        }

        public static short GetSetNoAgeOutQueueStatus(ulong puid, ulong passportPuid)
        {
            short siQueueStatus = 0;
            string sql = "SELECT si_queue_status FROM dbo.t_set_no_age_out_queue WHERE bi_user_puid = " + puid +
                                " And bi_passport_puid = " + passportPuid;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(puid);
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        siQueueStatus = (short)r.GetInt16(0);
                    }

                    r.Close();
                    return (siQueueStatus);
                }
            }
        }

        public static int EmptyAlternatePassportUrl(ulong userPuid, ulong passportPuid)
        {
            string sql = "update t_set_no_age_out_queue " +
                " set vc_alternate_passport_url = '' " +
                " where bi_user_puid= " + userPuid  +
                " and bi_passport_puid=" + passportPuid;

            return ExecuteSQLNonQuery(sql, userPuid); ;
        }

        /*
         * Searches all UODB servers for a given TEAM
         * returns the puid of the team if it finds a match, otherwise 0
         * throws an exception if the team is found on multiple partitions
         */
        public static ulong DoesTeamExist(string _TeamName)
        {
            ulong bRet = 0;
            string sql = "SELECT bi_team_puid FROM dbo.t_xprof_teams WHERE vc_name LIKE '" + _TeamName + "'";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;

                    using (WstDataReader r = ws.Execute())
                    {
                        if (r.Read())
                        {
                            ulong TeamPuid = (ulong)r.GetInt64(0);
                            if (TeamPuid != 0)
                            {
                                if (bRet == 0)
                                    bRet = TeamPuid;
                                else
                                    throw new Exception("Team " + _TeamName + " found on multiple UODB servers, second server " + ws.Command.Database.Server);
                            }
                        }

                        r.Close();
                    }
                }

                return bRet;
            }
        }

        /// <summary>
        /// Looks up a country entry in uodb.t_countries, returns vc_name
        /// </summary>
        public static string GetCountryName(int CountryID)
        {
            string ret = null;
            string sql = "SELECT vc_name FROM dbo.t_countries WHERE ti_country_id = " + CountryID;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    if (myDataReader.Read())
                    {
                        ret = myDataReader.GetString(0);
                        myDataReader.NextResult();
                        if (myDataReader.Read())
                            throw new Exception("Countries table has a non-unique country  - ID: " + CountryID);
                    }

                    myDataReader.Close();
                    return ret;
                }
            }
        }

        /// <summary>
        /// Lookup a country ID using it's friendly name.
        /// </summary>
        /// <param name="countryName">2 letter country code</param>
        /// <returns>Country ID</returns>faskfj;
        public static int GetCountryID(string countryCode)
        {
            int ret = 0;
            string sql = "SELECT ti_country_id from dbo.t_countries where vc_name = '" + countryCode + "'";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    if (myDataReader.Read())
                    {
                        ret = (int)myDataReader.GetByte(0);
                        myDataReader.NextResult();
                        if (myDataReader.Read())
                            throw new Exception("Countries table has a non-unique country  - code: " + countryCode);
                    }

                    myDataReader.Close();
                    return ret;
                }
            }
        }

        /// <summary>
        /// Get all of the billing notifications for a user based on their PUID
        /// </summary>
        /// <param name="userPUID">the users online PUID</param>
        /// <returns></returns>
        public static bool GetBillingNotifications(ulong userPUID, Guid trackingGuid, out int eventID, out byte creditCardDeclinedReason )
        {
            eventID = 0;
            creditCardDeclinedReason = (byte)0;

            string sql =
                "SELECT i_event_id, ISNULL(ti_credit_card_decline_reason_id,0) AS ti_credit_card_decline_reason_id "
                + "FROM dbo.t_user_billing_notifications "
                + "WHERE bi_user_puid = @bi_user_puid AND uid_tracking_guid = @uid_tracking_guid";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPUID);
                ws.AddParameter("@bi_user_puid", userPUID);
                ws.AddParameter("@uid_tracking_guid", trackingGuid);
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    if (myDataReader.Read())
                    {
                        eventID = (int)myDataReader.GetInt32(0);
                        creditCardDeclinedReason = myDataReader.GetByte(1);
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Get the transient subscription notification for the given user and tracking guid
        /// </summary>
        /// <param name="userPuid">the userPuid (aka xuid) of the user</param>
        /// <param name="trackingGuid">the tracking guid of the specific notification</param>
        /// <returns></returns>
        public static bool GetSubscriptionNotification(ulong userPuid, Guid trackingGuid, out uint titleId, out Guid offerId, out bool isTrial, out DateTime endDate, out bool enabled)
        {
            titleId = 0;
            offerId = Guid.Empty;
            isTrial = false;
            endDate = DateTime.MinValue;
            enabled = false;

            string sql =
                "SELECT i_title_id, uid_offer_id, ti_is_trial, dt_end_date, ti_enabled "
                + "FROM dbo.t_user_subscription_notifications "
                + "WHERE bi_user_puid = @bi_user_puid AND uid_tracking_guid = @uid_tracking_guid";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@uid_tracking_guid", trackingGuid);
                ws.CommandSql = sql;

                using (WstDataReader rdr = ws.Execute())
                {
                    if (rdr.Read())
                    {
                        titleId = (uint)rdr.GetInt32(0);
                        offerId = rdr.GetGuid(1);
                        isTrial = (rdr.GetByte(2) != 0);
                        endDate = rdr.GetDateTime(3);
                        enabled = (rdr.GetByte(4) != 0);
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Fetches the Enabled value for a notification associated with given userPuid and instanceId
        /// </summary>
        /// <param name="userPuid">the userPuid (aka xuid) of the user</param>
        /// <param name="instanceId">subscription instance Id</param>
        /// <returns></returns>
        public static bool GetEnabledValueForNotification(ulong userPuid, string instanceId, out bool enabled)
        {
            enabled = false;

            string sql = String.Format(
                "SELECT tu.ti_enabled "
                + "FROM dbo.t_user_subscription_notifications tu INNER JOIN t_subscriptions ts "
                + "ON tu.bi_user_puid = ts.bi_primary_puid "
                + "WHERE bi_user_puid = {0} "
                + "AND vc_svc_instance_id = '{1}' "
                + "AND tu.dt_end_date > GETUTCDATE()", userPuid, instanceId);


            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                using (WstDataReader rdr = ws.Execute())
                {
                    if (rdr.Read())
                    {
                        enabled = (rdr.GetByte(0) != 0);
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Lookup the language ID used by the given locale
        /// </summary>
        /// <param name="localeCode">Locale string. IE: "en-US"</param>
        /// <returns>The Language ID used by this Live locale</returns>
        public static int GetLanguageId(string localeCode)
        {
            int langId = 1; // default to US English
            string sql = "SELECT i_language_id FROM t_cultures WHERE vc_code = '" + localeCode + "'";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    if (myDataReader.Read())
                    {
                        langId = myDataReader.GetInt32(0);
                    }

                    myDataReader.Close();
                    return langId;
                }
            }
        }


        /// <summary>
        /// Looks up a Language entry in uodb.t_languages, returns vc_name
        /// </summary>
        /// <param name="LanguageID">Language Id. e.g. 1</param>
        /// <returns>The name for this Language Id</returns>
        public static string GetLanguageName(int LanguageID)
        {
            string ret = null;
            string sql = "SELECT vc_name FROM t_languages WHERE i_language_id = " + LanguageID;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    if (myDataReader.Read())
                    {
                        ret = myDataReader.GetString(0);
                        myDataReader.NextResult();
                        if (myDataReader.Read())
                            throw new Exception("Languages table has a non-unique language  - ID: " + LanguageID);
                    }

                    myDataReader.Close();
                    return ret;
                }
            }
        }

        /// <summary>
        /// Lookup a live billing offer ID from the SPS billing offer ID string.
        /// </summary>
        /// <param name="billingOfferID">SPS billing offer ID string</param>
        /// <returns>Live billing offer ID</returns>
        public static ulong GetOfferID(string billingOfferID)
        {
            ulong ret = 0;
            string sql = "SELECT bi_offer_id from dbo.t_offer_regions where vc_billing_offer_id = '" + billingOfferID + "'";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    if (myDataReader.Read())
                    {
                        ret = (ulong)myDataReader.GetInt64(0);
                        myDataReader.NextResult();
                        if (myDataReader.Read())
                            throw new Exception("t_offer_regions table has a non-unique billing offer ID: " + billingOfferID);
                    }

                    myDataReader.Close();
                    return ret;
                }
            }
        }


        /// <summary>
        /// Get the supported regions for an offer.
        /// </summary>
        /// <param name="offerId">legacy offer Id</param>
        /// <returns>List of countryId where  the offer is available</returns>
        public static List<byte> GetOfferSupportRegions(ulong offerId)
        {
            byte ret = 0;
            string sql = "SELECT ti_country_id from dbo.t_offer_regions where dt_end_date >= getdate() and bi_offer_id  = 0x" + offerId.ToString("X");
            List<byte> countryIds = null;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    while (myDataReader.Read())
                    {                   
                        ret = myDataReader.GetByte(0);
                        if (countryIds == null) 
                        {
                            countryIds = new List<byte>();
                        }

                        countryIds.Add(ret);
                  }
                    myDataReader.Close();
                    return countryIds;
                }
            }
        }

        public static bool GetUserKeys(string name, out int encKeyVersion, out int keyVersion)
        {
            return GetUserKeys(name, out encKeyVersion, out keyVersion, false);
        }

        public static bool GetUserKeys(string userName, out int encKeyVersion, out int keyVersion, bool isXenon)
        {
            bool bRet = false;
            encKeyVersion = -1;
            keyVersion = -1;
            string table = "t_user_keys";
            if (isXenon)
                table = "t_xenon_user_keys";

            string sql = "SELECT * FROM dbo." + table + " WHERE vc_gamertag = '" + userName + "'";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userName);
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    if (myDataReader.Read())
                    {
                        encKeyVersion = (int)myDataReader.GetInt32(1);
                        keyVersion = (int)myDataReader.GetInt32(2);
                        bRet = true;
                    }

                    myDataReader.Close();
                    return bRet;
                }
            }
        }

        /// <summary>
        /// Returns user information
        /// </summary>
        /// <param name="userPuid">user's puid</param>
        /// <param name="user">[out] information about the user</param>
        /// <returns></returns>
        public static bool GetUserInfo(ulong _puid, out UserInfo user)
        {
            bool bRet = false;
            user = new UserInfo();
            string sql = "SELECT vc_gamertag,bi_machine_puid,ti_name_change_required," +
                    "dt_acct_resume_date,i_suspension_length,dt_voice_resume_date,i_voice_ban_length," +
                    "dt_accepted_tos, bi_owner_puid, dt_created," +
                    "si_ticket_flags, dt_change_datetime, ti_country_id, i_language_id, i_culture_id, " +
                    "i_billing_account_status, vc_billing_account_id, " +
                    "vc_billing_payinfo_id, f_ms_opt_in, f_partner_opt_in, ti_created_account_type, bi_offline_xuid, f_geofence_exempt " +
                    ", f_free_gamertag_eligible " +
                    " FROM dbo.t_users WHERE bi_user_puid = " + _puid;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(_puid);
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    if (myDataReader.Read())
                    {
                        user.nickname = (string)myDataReader.GetString(0);
                        user.machinePuid = (ulong)myDataReader.GetInt64(1);
                        user.nameChangeRequired = (byte)myDataReader.GetByte(2);
                        user.suspendedUntil = (DateTime)myDataReader.GetDateTime(3);
                        user.totalDaysSuspended = (int)myDataReader.GetInt32(4);
                        user.voiceBannedUntil = (DateTime)myDataReader.GetDateTime(5);
                        user.totalDaysVoiceBanned = (int)myDataReader.GetInt32(6);
                        user.acceptedTOS = ((DateTime)myDataReader.GetDateTime(7));
                        user.ownerPuid = (ulong)myDataReader.GetInt64(8);
                        user.created = ((DateTime)myDataReader.GetDateTime(9));
                        user.ticketFlags = (ushort)myDataReader.GetInt16(10);
                        user.changed = ((DateTime)myDataReader.GetDateTime(11));
                        user.country = (int)myDataReader.GetByte(12);
                        user.language = (int)myDataReader.GetInt32(13);
                        user.culture = (int)myDataReader.GetInt32(14);
                        user.billingAccountStatus = (uint)myDataReader.GetInt32(15);
                        user.billingAccountId = (string)myDataReader.GetString(16);
                        user.paymentInstrumentId = (string)myDataReader.GetString(17);
                        user.msSpam = (byte)myDataReader.GetSqlByte(18);
                        user.partnerSpam = (byte)myDataReader.GetSqlByte(19);
                        user.createdAccountType = myDataReader.GetByte(20);
                        user.offlineXuid = (ulong)myDataReader.GetInt64(21);
                        user.isGeofenceExempt = (byte)myDataReader.GetSqlByte(22);
                        user.isFreeGamertagEligible = (byte)myDataReader.GetSqlByte(23);
                        user.puid = _puid;
                        user.server = ws.Command.Database.Server.Name;

                        bRet = true;
                    }

                    myDataReader.Close();
                    return bRet;
                }
            }
        }

        /// <summary>
        /// Returns user information. Throws an exception on error
        /// </summary>
        /// <param name="userPuid">user's puid</param>
        /// <returns>information about the user</returns>
        public static UserInfo GetUserInfo(ulong userPuid)
        {
            UserInfo user;
            if (userPuid == 0 || !GetUserInfo(userPuid, out user))
                throw new ApplicationException("Can't find " + userPuid);
            return user;
        }

        /// <summary>
        /// Returns user-web linking
        /// </summary>
        /// <param name="userPuid">user's puid</param>
        /// <returns></returns>
        public static UserWebMappingList GetUserWebMapping(ulong puid)
        {
            UserWebMappingList uwml = new UserWebMappingList();
            string sql = "SELECT " +
                    "t_users.bi_user_puid, " +
                    "t_users.bi_user_passport_puid, " +
                    "t_users.bi_owner_passport_puid, " +
                    "t_users.dt_Change_datetime " +
                    "FROM t_users JOIN t_user_passport_puids " +
                    "ON t_users.bi_user_puid = t_user_passport_puids.bi_user_puid " +
                    "WHERE t_users.bi_user_puid = " + puid;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(puid);
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        object o;
                        UserWebMapping uwm = new UserWebMapping();

                        uwm.Puid = (ulong)myDataReader.GetInt64(0);
                        uwm.CredentialType = 1; // Passport

                        o = myDataReader.GetValue(1);
                        if (o is System.DBNull)
                            uwm.GamerWebPuid = 0;
                        else
                            uwm.GamerWebPuid = (ulong)Convert.ToInt64(o);

                        o = myDataReader.GetValue(2);
                        if (o is System.DBNull)
                            uwm.OwnerWebPuid = 0;
                        else
                            uwm.OwnerWebPuid = (ulong)Convert.ToInt64(o);

                        uwm.GamerWebId = BitConverter.GetBytes(uwm.GamerWebPuid);
                        uwm.OwnerWebId = BitConverter.GetBytes(uwm.OwnerWebPuid);

                        uwm.Change = ((DateTime)myDataReader.GetDateTime(3));
                        uwml.Add(uwm);
                    }

                    myDataReader.Close();
                    return uwml;
                }
            }
        }

        public static void AddToWebMappings(string userName, ulong puid)
        {
            byte[] wedId = WCUserAccount.PuidToWebID(puid);
            string sqlWebId = "0x" + Hexer.tohex(wedId);

            string sql = "insert into t_users VALUES (" + puid + "," + puid + ",0x9500000000000, 0x00000000,'" + userName + "','1963-03-25 00:00:00.000', 103, 0x01010101, 0, 'wbcatest', 'wbcatest', 0, 0, '1979-12-30 00:00:00.000', 0, '1979-12-30 00:00:00.000', 0, 0, getutcdate(), getutcdate(), 0, 0, 0, 0, getutcdate(), null)";
            ExecuteSQLNonQuery(sql, puid);

            sql = "insert into t_user_web_mapping VALUES(" + puid + ",1," + sqlWebId + "," + sqlWebId + "," + puid + "," + puid + ",100,'2003-07-10')";
            ExecuteSQLNonQuery(sql, puid);
        }


        /// <summary>
        /// Retrieves a list of licenses for a user, a machine, or both.
        /// </summary>
        /// <param name="userPuid">PUID of the user. May be 0 to get all licenses for a machine.</param>
        /// <param name="machinePuid">PUID of the machine. May be 0 to get all licenses for a user.</param>
        /// <returns>A List of UserLicense objects.</returns>
        public static List<UserLicense> GetUserLicenses(ulong userPuid, ulong machinePuid)
        {
            // Both input values may not be zero
            if (userPuid == 0 && machinePuid == 0)
                throw new ArgumentException("A non-zero user or machine PUID must be specified.");

            List<UserLicense> licenses = new List<UserLicense>();
            StringBuilder sql = new StringBuilder();

            sql.Append("SELECT bi_user_id,bi_offer_id,bi_machine_id,si_hash_bucket,dt_change_datetime FROM t_user_licenses WHERE ");
            if (userPuid > 0)
            {
                sql.AppendFormat("bi_user_puid = 0x{0:X8}", userPuid);
            }
            if (machinePuid > 0)
            {
                sql.AppendFormat("{0}bi_machine_id = 0x{1:X8}", userPuid > 0 ? " AND " : "", machinePuid);
            }

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.READONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.CommandSql = sql.ToString();

                WstDataReader reader = null;
                reader = ws.Execute();
                try
                {
                    while (reader.Read())
                    {
                        UserLicense license = new UserLicense();
                        license.UserId = (ulong)reader.GetInt64(0);
                        license.OfferId = (ulong)reader.GetInt64(1);
                        license.MachineId = (ulong)reader.GetInt64(2);
                        license.HashBucket = reader.GetInt16(3);
                        license.Changed = reader.GetDateTime(4);
                        licenses.Add(license);
                    }
                }
                finally
                {
                    if (reader != null)
                    {
                        reader.Close();
                    }
                }
            }

            return licenses;
        }


        /// <summary>
        /// Returns the passport puid associated with this user
        /// </summary>
        /// <param name="userPuid">user's puid</param>
        /// <returns>The user's passport puid</returns>
        public static ulong GetUserPassportUserPuid(ulong userPuid)
        {
            return unchecked((ulong)long.Parse(GetUserProperty(userPuid, "bi_user_passport_puid")));
        }


        /// <summary>
        /// Returns the passport puid associated with this user
        /// </summary>
        /// <param name="userPuid">user's puid</param>
        /// <returns>The user's passport puid</returns>
        public static ulong GetUserPassportOwnerPuid(ulong userPuid)
        {
            return unchecked((ulong)long.Parse(GetUserProperty(userPuid, "bi_owner_passport_puid")));
        }


        /// <summary>
        /// Get a single property as a string from the proper partition of UODB
        /// </summary>
        /// <param name="userPuid">user's puid</param>
        /// <param name="_property">property name</param>
        /// <returns>property value</returns>
        public static string GetUserProperty(ulong _puid, string _property)
        {
            if (_puid == 0)
                throw new ApplicationException("Can't find user " + _puid);

            string strValue = "";
            string sql = "SELECT cast(" + _property + " as varchar(255)) FROM dbo.t_users WHERE bi_user_puid = " + _puid;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(_puid);
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        strValue = (string)r.GetString(0);
                    }

                    r.Close();
                    if (string.IsNullOrEmpty(strValue))
                        throw new ApplicationException("Can't find user " + _puid);
                    return strValue;
                }
            }
        }

        /// <summary>
        /// Get a single property as a string from the proper partition of UODB
        /// </summary>
        /// <param name="userPuid">user's puid</param>
        /// <param name="_property">property name</param>
        /// <returns>property value</returns>
        public static string GetLatestUserSubscriptionProperty(ulong _puid, ulong _offerId, string _property)
        {
            if (_puid == 0)
                throw new ApplicationException("Can't find user " + _puid);

            string strValue = "";
            string sql = "SELECT TOP 1 cast(" + _property + 
                         " as varchar(255)) FROM dbo.t_subscriptions WHERE bi_primary_puid = " + _puid +
                         " and bi_offer_id = 0X" + _offerId.ToString("X") +
                         " order by dt_Change_datetime DESC";
            Global.RO.Info("Executing sql: " + sql);

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(_puid);
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        if (r.IsDBNull(0)) return null;
                        strValue = (string)r.GetString(0);
                    }
                    else
                        throw new ApplicationException("Can't find records for user " + _puid);

                    r.Close();
                    return strValue;
                }
            }
        }


        /// <summary>
        /// Set a single property on a user in the property partition of UODB
        /// </summary>
        /// <param name="userPuid">user's puid</param>
        /// <param name="_property">property name</param>
        /// <param name="_newvalue">new property value</param>
        /// <returns>true if set was successful</returns>
        public static bool SetUserProperty(ulong _puid, string _property, string _newvalue)
        {
            if (_puid == 0)
                throw new ApplicationException("Can't find user " + _puid);

            int FieldsAffected = 0;
            string sql = "UPDATE t_users " +
                    "SET " + _property + "= '" + _newvalue + "'" +
                    " WHERE (bi_user_puid = " + _puid + ")";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(_puid);
                ws.CommandSql = sql;

                FieldsAffected = ws.ExecuteNonQuery();
                if (FieldsAffected != 2)
                    throw new ApplicationException("Can't find user " + _puid);

                return (FieldsAffected == 2); // since a new trigger will update the changedtime, two rows returned instead of one
            }
        }

        /// <summary>
        /// Set account management information in the proper partition of UODB
        /// </summary>
        /// <param name="_puid">user's puid</param>
        /// <param name="type">account management type</param>
        /// <param name="nDurationInDays">how long the account is being banned</param>
        /// <returns></returns>
        public static void SetUserAccountState(ulong _puid, AccountResetState type, uint nDurationInDays)
        {
            DateTime resumeDate = DateTime.Today;
            resumeDate = resumeDate.AddDays((double)nDurationInDays);
            string sqlExecutionString = string.Empty;

            if (type == AccountResetState.ForcedNameChange)
            {
                sqlExecutionString = "UPDATE t_users SET ti_name_change_required = 1 WHERE bi_user_puid = " + _puid.ToString();
            }
            else if (type == AccountResetState.ReacceptTermOfUse)
            {
                sqlExecutionString = "UPDATE t_users SET dt_accepted_tos = '2000-01-01 00:00:00.000' WHERE bi_user_puid = " + _puid.ToString();
            }
            else if (type == AccountResetState.VoiceBan)
            {
                sqlExecutionString = "UPDATE t_users SET i_voice_ban_length = "
                    + nDurationInDays.ToString()
                    + ", dt_voice_resume_date = '"
                    + resumeDate.ToString("yyyy-MM-dd HH:mm:ss.fff")
                    + "' WHERE bi_user_puid = "
                    + _puid.ToString();
            }
            else if (type == AccountResetState.AccountBan)
            {
                sqlExecutionString = "UPDATE t_users SET i_suspension_length = "
                    + nDurationInDays.ToString()
                    + ", dt_acct_resume_date = '"
                    + resumeDate.ToString("yyyy-MM-dd HH:mm:ss.fff")
                    + "' WHERE bi_user_puid = "
                    + _puid.ToString();
            }
            else
            {
                throw new NotImplementedException("Requested account service is not implemented");
            }

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(_puid);
                ws.CommandSql = sqlExecutionString;

                ws.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Expires account management information in the proper partition of UODB
        /// </summary>
        /// <param name="_puid">user's puid</param>
        /// <param name="type">account management type to expire</param>
        /// <returns></returns>
        public static void ExpireUserAccountState(ulong _puid, AccountResetState type)
        {
            DateTime expireDate = DateTime.Today.AddDays(-1);
            string sqlExecutionString = string.Empty;

            switch (type)
            {
                case AccountResetState.ForcedNameChange:
                    sqlExecutionString = "UPDATE t_users SET ti_name_change_required = 0 WHERE bi_user_puid = " + _puid.ToString();
                    break;
                case AccountResetState.VoiceBan:
                    sqlExecutionString = "UPDATE t_users SET dt_voice_resume_date = '"
                        + expireDate.ToString("yyyy-MM-dd HH:mm:ss.fff")
                        + "' WHERE bi_user_puid = "
                        + _puid.ToString();
                    break;
                case AccountResetState.AccountBan:
                    sqlExecutionString = "UPDATE t_users SET dt_acct_resume_date = '"
                        + expireDate.ToString("yyyy-MM-dd HH:mm:ss.fff")
                        + "' WHERE bi_user_puid = "
                        + _puid.ToString();
                    break;
                default:
                    throw new NotImplementedException("Requested account expiration is not implemented");
            }

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(_puid);
                ws.CommandSql = sqlExecutionString;

                ws.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Only get the grant privileges
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="privileges"></param>
        /// <returns></returns>
        public static bool GetUserPrivileges(ulong userPuid, out UserPrivileges privileges)
        {
            // TODOD: Get ti_privilege_id from t_user_privilege_revoked too.
            privileges = new UserPrivileges();
            string sql = "select ti_privilege_id from t_user_privilege_grants where bi_user_puid = " + userPuid.ToString();

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    while (r.Read())
                    {
                        privileges[r.GetByte(0)] = true;
                    }

                    r.Close();
                    return true;
                }
            }
        }

        /// <summary>
        /// Get both grant privileges and restricted privileges
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="grantPrivileges"></param>
        /// <param name="restrictPrivileges"></param>
        /// <returns></returns>
        public static bool GetUserPrivileges(ulong userPuid, out UserPrivileges grantPrivileges, out UserPrivileges restrictPrivileges)
        {
            grantPrivileges = new UserPrivileges();
            restrictPrivileges = new UserPrivileges();

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                // grant table
                string sql = "select ti_privilege_id from t_user_privilege_grants where bi_user_puid = 0x" + userPuid.ToString("X");
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    while (r.Read())
                    {
                        grantPrivileges[r.GetByte(0)] = true;
                    }
                    r.Close();
                }

                // revoke table
                sql = "select ti_privilege_id from t_user_privilege_restrictions where bi_user_puid = 0x" + userPuid.ToString("X");
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    while (r.Read())
                    {
                        restrictPrivileges[r.GetByte(0)] = true;
                    }
                    r.Close();
                }

                return true;
            }
        }

        public static int[] GetAllValidPrivileges()
        {
            int[] results = null;
            string sql = "select ti_privilege_id, rcount = (select count(*) from t_privileges) from t_privileges";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    int i = 0;
                    while (r.Read())
                    {
                        if (results == null)    // array hasn't been set yet
                        {
                            results = new int[r.GetInt32(1)];
                        }
                        results[i++] = r.GetByte(0);
                    }

                    r.Close();

                    return results;
                }
            }
        }


        /// <summary>
        /// Sets the billing account Id of a user 
        /// </summary>
        /// <param name="userPuid">user's puid</param>
        /// <param name="vc_billing_account_id">new billing account Id</param>     
        public static void  UpdateUserBillingAccountId(ulong puid, string vc_billing_account_id)
        {
                           
              string sql = string.Format("UPDATE t_users SET vc_billing_account_id = '{1}' WHERE bi_user_puid = {0} and vc_billing_account_id !='{1}'",
                           puid,  vc_billing_account_id);
              ExecuteSQLNonQuery(sql, puid);
            
        }

        /// <summary>
        /// Update start date in t_subscription_history corresponding to input user's active subscription's offerid
        /// </summary>
        /// <param name="puid">User Puid</param>
        /// <param name="startDate">Start Date</param>
        /// <param name="offerId">Offer Id</param>
        public static void UpdateStartDateInSubscriptionHistory(ulong puid, DateTime startDate, ulong offerId)
        {
            string sql = String.Format("UPDATE t_subscription_history SET dt_start_date = '{0}' "
                                        + " WHERE bi_user_puid = {1} AND bi_offer_id = 0x{2} AND i_subscription_status_id = 1", startDate, puid, offerId.ToString("X"));

            Global.RO.Info("Executing sql: " + sql);
            ExecuteSQLNonQuery(sql, puid);
        }

        /// <summary>
        /// Update end date in t_subscription_history corresponding to input user's inactive subscription's offerid
        /// </summary>
        /// <param name="puid">User Puid</param>
        /// <param name="endDate">End Date</param>
        /// <param name="offerId">Offer Id</param>
        public static void UpdateEndDateInSubscriptionHistory(ulong puid, DateTime endDate, ulong offerId)
        {
            string sql = String.Format("UPDATE t_subscription_history SET dt_end_date = '{0}'" 
                                        + " FROM t_subscription_history tsh INNER JOIN t_subscriptions ts"
                                        + " ON (tsh.bi_user_puid = ts.bi_primary_puid) AND (tsh.bi_offer_id = ts.bi_offer_id)"
                                        + " WHERE ts.bi_primary_puid = {1} AND ts.bi_offer_id = 0x{2} AND ts.i_subscription_status_id > 1", endDate, puid, offerId.ToString("X"));

            Global.RO.Info("Executing sql: " + sql);
            ExecuteSQLNonQuery(sql, puid);
        }

        /// <summary>
        /// Sets the Message flag for expiring billing notification of a user 
        /// </summary>
        /// <param name="userPuid">user's puid</param>
        /// <param name="uid_tracking_guid">tracking guid</param>   
        /// <param name="messageFlag">Message flag</param> 
        public static void UpdateMessageFlagForNotification(ulong puid, Guid uid_tracking_guid, int messageFlag)
        {

            string sql = string.Format("UPDATE t_user_billing_notifications SET ti_message_flags = '{2}' WHERE bi_user_puid = {0} and uid_tracking_guid ='{1}'",
                         puid, uid_tracking_guid, messageFlag);
            ExecuteSQLNonQuery(sql, puid);

        }

        /// <summary>
        /// Sets a user in the UODB as being enabled, suspended (expired), or canceled (deprovisioned) without the SPS hit.
        /// </summary>
        /// <param name="userPuid">user's puid</param>
        /// <param name="_newStatus">new status</param>
        /// <returns>true if set was successful</returns>
        public static bool SetUserSubscriptionStatus(ulong _puid, SubscriptionStatus _newstatus)
        {
            if (_puid == 0)
                throw new ApplicationException("Can't find user " + _puid);

            int FieldsAffected = 0;
            string sql = null;

            if (_newstatus != SubscriptionStatus.Queued)
            {
                sql = "UPDATE t_users SET i_billing_account_status=" + (_newstatus == SubscriptionStatus.Enabled ? "0" : "0x8151200") + " WHERE (bi_user_puid = " + _puid + ")";
                FieldsAffected = ExecuteSQLNonQuery(sql, _puid);
                if (FieldsAffected < 1)
                    return false;

                sql = "UPDATE t_subscriptions SET i_subscription_status_id=" + ((uint)_newstatus).ToString() + " WHERE (bi_primary_puid = " + _puid + ")";
                FieldsAffected = ExecuteSQLNonQuery(sql, _puid);
                return (FieldsAffected > 0);
            }

            // Special work to "queue" a user
            string s = _puid.ToString("X16");
            s = s.Substring(8, 8);

            sql = "UPDATE t_users SET vc_billing_account_id='$XBOX!U" + s + "', vc_billing_payinfo_id='$XBOX!U" + s + "' WHERE (bi_user_puid = " + _puid + ")";
            FieldsAffected = ExecuteSQLNonQuery(sql, _puid);
            if (FieldsAffected != 1)
                return false;

            sql = "UPDATE t_subscriptions SET vc_svc_instance_id='' WHERE (bi_primary_puid = " + _puid + ")";
            FieldsAffected = ExecuteSQLNonQuery(sql, _puid);
            return (FieldsAffected > 0);
        }



        /// <summary>
        /// Sets a user in the UODB as being enabled, suspended (expired), or canceled (deprovisioned) without the SPS hit.
        /// </summary>
        /// <param name="userPuid">user's puid</param>
        /// <param name="_offerId">offer Guid</param>
        /// <param name="_newStatus">new status</param>
        /// <returns>true if set was successful</returns>
        public static bool SetUserSubscriptionStatus(ulong _puid, ulong _offerId, SubscriptionStatus _newstatus)
        {
            if (_puid == 0)
                throw new ApplicationException("Can't find user " + _puid);

            int FieldsAffected = 0;
            string sql = null;

            if (_newstatus != SubscriptionStatus.Queued)
            {
                sql = "UPDATE t_users SET i_billing_account_status=" + (_newstatus == SubscriptionStatus.Enabled ? "0" : "0x8151200") + " WHERE (bi_user_puid = " + _puid +")";
                FieldsAffected = ExecuteSQLNonQuery(sql, _puid);
                if (FieldsAffected < 1)
                    return false;

                sql = "UPDATE t_subscriptions SET i_subscription_status_id=" + ((uint)_newstatus).ToString() + " WHERE (bi_primary_puid = " + _puid +
                        " and bi_offer_id = " + (long)_offerId + ")";
                FieldsAffected = ExecuteSQLNonQuery(sql, _puid);
                return (FieldsAffected > 0);
            }

            // Special work to "queue" a user
            string s = _puid.ToString("X16");
            s = s.Substring(8, 8);

            sql = "UPDATE t_users SET vc_billing_account_id='$XBOX!U" + s + "', vc_billing_payinfo_id='$XBOX!U" + s + "' WHERE (bi_user_puid = " + _puid + ")";
            FieldsAffected = ExecuteSQLNonQuery(sql, _puid);
            if (FieldsAffected != 1)
                return false;

            sql = "UPDATE t_subscriptions SET vc_svc_instance_id='' WHERE (bi_primary_puid = " + _puid + ")";
            FieldsAffected = ExecuteSQLNonQuery(sql, _puid);
            return (FieldsAffected > 0);
        }



        /// <summary>
        /// Returns information about a queued user
        /// </summary>
        /// <param name="_puid">User puid</param>
        /// <param name="user">[out] QueuedUserInfo object containing the user data</param>
        /// <returns></returns>
        public static bool GetQueuedUserInfo(ulong _puid, out QueuedUserInfo user)
        {
            bool bRet = false;
            user = new QueuedUserInfo();
            string sql = "SELECT bi_owner_puid, bi_base_offer_id, vc_billing_offer_id, vc_guid, vc_purchase_guid, si_queue_status, dt_change_datetime, vc_account_info" +
                    " FROM dbo.t_user_billing_queue WHERE bi_user_puid = " + _puid;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(_puid);
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    if (myDataReader.Read())
                    {
                        user.puid = _puid;
                        user.ownerPuid = (ulong)myDataReader.GetInt64(0);
                        user.baseOfferId = (ulong)myDataReader.GetInt64(1);
                        user.billingOfferId = (string)myDataReader.GetString(2);
                        user.guid = (string)myDataReader.GetString(3);
                        user.purchaseGuid = (string)myDataReader.GetString(4);
                        user.status = (int)(myDataReader.GetInt16(5));
                        user.changeDateTime = ((DateTime)myDataReader.GetDateTime(6));
                        user.accountInfo = myDataReader.GetString(7);
                        user.server = ws.Command.Database.Server.Name;

                        bRet = true;
                    }

                    myDataReader.Close();
                    return bRet;
                }
            }
        }

        /// <summary>
        /// Returns ReservationInfo (machine puid, expiration date) for a user
        /// </summary>
        /// <param name="gamerTag">The gamerTag that was reserved</param>
        /// <param name="RI">ReservationInfo object that gets filled</param>
        /// <returns>True if it find this user</returns>
        public static bool GetReservationInfo(string gamerTag, out ReservationInfo RI)
        {
            RI = null;
            bool ret = false;
            string sql = "SELECT bi_user_puid, dt_expires FROM dbo.t_user_names WHERE vc_gamertag = '" + gamerTag + "'";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(gamerTag);
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    if (myDataReader.Read())
                    {
                        RI = new ReservationInfo();
                        RI.puid = (ulong)myDataReader.GetInt64(0);
                        RI.reservationExpires = myDataReader.GetDateTime(1);
                        ret = true;
                        myDataReader.NextResult();
                    }
                    myDataReader.Close();

                    return ret;
                }
            }
        }

        /// <summary>
        /// Sets ReservationInfo (machine puid, expiration date) for a user
        /// </summary>
        /// <param name="gamerTag">The gamerTag that was reserved</param>
        /// <param name="RI">ReservationInfo object that gets entered into the UODB</param>
        /// <returns>True if it succeeds</returns>
        public static bool SetReservationInfo(string gamerTag, ReservationInfo RI)
        {
            string sql = "UPDATE t_user_names " +
                    "SET dt_expires = '" + RI.reservationExpires + "', " +
                    "bi_user_puid = " + RI.puid + " " +
                    "WHERE vc_gamertag = '" + gamerTag + "'";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(gamerTag);
                ws.CommandSql = sql;

                return (ws.ExecuteNonQuery() == 1);
            }
        }


        // this function populates OUID list from the t_user_names table instead of t_users table.
        /// <summary>
        /// Populates a puid cache with puids from t_user_names table.
        /// </summary>
        /// <param name="prefix"> Gamer tag prefix</param>
        /// <param name="pList"> Puid list</param>
        /// <returns></returns>
        public static void PopulatePuidListFromNames(string prefix, ref CPUIDList pList)
        {
            string sql = "SELECT bi_user_puid, vc_gamertag FROM dbo.t_user_names WHERE vc_gamertag LIKE '" + prefix + "%'";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;

                    using (WstDataReader myDataReader = ws.Execute())
                    {
                        if (myDataReader.Read())
                        {
                            ulong puid;
                            System.Data.SqlTypes.SqlInt64 sqlPuid = myDataReader.GetSqlInt64(0);
                            string gamerTag = myDataReader.GetString(1);
                            puid = (ulong)sqlPuid.Value;
                            pList.Add(puid, gamerTag);
                        }

                        myDataReader.Close();
                    }
                }
            }
        }

        /// <summary>
        /// Populates a puid cache with puids from the database
        /// </summary>
        public static void PopulatePuidList(string prefix, ref CPUIDList pList)
        {
            string sql = "SELECT bi_user_puid, vc_gamertag FROM dbo.t_users WHERE vc_gamertag LIKE '" + prefix + "%'";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;

                    using (WstDataReader myDataReader = ws.Execute())
                    {
                        if (myDataReader.Read())
                        {
                            ulong puid;
                            System.Data.SqlTypes.SqlInt64 sqlPuid = myDataReader.GetSqlInt64(0);
                            string gamerTag = myDataReader.GetString(1);
                            puid = (ulong)sqlPuid.Value;
                            pList.Add(puid, gamerTag);
                        }

                        myDataReader.Close();
                    }
                }
            }
        }


        public static SubscriptionInfo GetUserServiceID(ulong puid, string serviceInstanceId)
        {
            SubscriptionInfo[] si = GetUserServiceIDs(puid);
            foreach (SubscriptionInfo sInfo in si)
            {
                if (sInfo.serviceInstanceId == serviceInstanceId)
                    return sInfo;
            }
            return null;
        }

        public static SubscriptionInfo[] GetUserServiceIDs(ulong upuid)
        {
            SubscriptionInfo[] subList = null;
            ArrayList subInfo = new ArrayList();
            string sql = "SELECT bi_primary_puid, bi_offer_id, " +
                    "vc_svc_instance_id, i_puid_is_machine, " +
                    "i_subscription_status_id, i_transaction_flags, " +
                    "dt_Change_datetime FROM t_subscriptions " +
                    "WHERE bi_primary_puid = " + upuid;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(upuid);
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        SubscriptionInfo sInfo = new SubscriptionInfo();
                        sInfo.userPuid = (ulong)myDataReader.GetSqlInt64(0).Value;
                        sInfo.offerId = (long)myDataReader.GetSqlInt64(1);
                        sInfo.serviceInstanceId = (string)myDataReader.GetSqlString(2);
                        sInfo.isMPuid = (int)myDataReader.GetSqlInt32(3);
                        sInfo.statusId = (int)myDataReader.GetSqlInt32(4);
                        sInfo.transactionFlag = (int)myDataReader.GetSqlInt32(5);
                        sInfo.changeTime = (DateTime)myDataReader.GetSqlDateTime(6);
                        sInfo.server = ws.Command.Database.Server.Name;
                        subInfo.Add(sInfo);
                    }

                    myDataReader.Close();

                    subList = (SubscriptionInfo[])subInfo.ToArray(typeof(SubscriptionInfo));
                    return subList;
                }
            }
        }

        public static SubscriptionInfo[] GetUserServiceIDs(ulong xuid, long offerId)
        {
            SubscriptionInfo[] subList = null;
            ArrayList subInfo = new ArrayList();
            string sql = "SELECT bi_primary_puid, bi_offer_id, " +
                    "vc_svc_instance_id, i_puid_is_machine, " +
                    "i_subscription_status_id, i_transaction_flags, " +
                    "dt_Change_datetime, dt_start_date, dt_end_date FROM t_subscriptions " +
                    "WHERE bi_primary_puid = " + xuid + " AND bi_offer_id = " + offerId + " order by dt_start_date";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(xuid);
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        SubscriptionInfo sInfo = new SubscriptionInfo();
                        sInfo.userPuid = (ulong)myDataReader.GetSqlInt64(0).Value;
                        sInfo.offerId = (long)myDataReader.GetSqlInt64(1);
                        sInfo.serviceInstanceId = (string)myDataReader.GetSqlString(2);
                        sInfo.isMPuid = (int)myDataReader.GetSqlInt32(3);
                        sInfo.statusId = (int)myDataReader.GetSqlInt32(4);
                        sInfo.transactionFlag = (int)myDataReader.GetSqlInt32(5);
                        sInfo.changeTime = (DateTime)myDataReader.GetSqlDateTime(6);
                        sInfo.startDate = (DateTime)myDataReader.GetSqlDateTime(7);
                        sInfo.endDate = (DateTime)myDataReader.GetSqlDateTime(8);
                        sInfo.server = ws.Command.Database.Server.Name;
                        subInfo.Add(sInfo);
                    }

                    myDataReader.Close();

                    subList = (SubscriptionInfo[])subInfo.ToArray(typeof(SubscriptionInfo));
                    return subList;
                }
            }
        }


        public static SubscriptionHistoryInfo[] GetSubscriptionHistory(ulong upuid)
        {
            SubscriptionHistoryInfo[] subList = null;
            ArrayList subInfo = new ArrayList();
            string sql = "SELECT bi_user_puid, bi_offer_id, " +
                    "dt_start_date, dt_end_date, i_subscription_status_id, " +
                    "dt_Change_datetime, uid_catalog_offerinstance_id,  uid_catalog_offer_id FROM t_subscription_history " +
                    "WHERE bi_user_puid = " + upuid + " order by  dt_start_date" ;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(upuid);
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        SubscriptionHistoryInfo sInfo = new SubscriptionHistoryInfo();
                        sInfo.userPuid = (ulong)myDataReader.GetSqlInt64(0).Value;
                        sInfo.offerId = (long)myDataReader.GetSqlInt64(1);
                        sInfo.startDate = (DateTime)myDataReader.GetSqlDateTime(2);
                        sInfo.endDate = (DateTime)myDataReader.GetSqlDateTime(3);
                        sInfo.statusId = (int)myDataReader.GetSqlInt32(4);
                        sInfo.changeTime = (DateTime)myDataReader.GetSqlDateTime(5);
                        sInfo.catalogOfferInstanceId = (Guid)myDataReader.GetGuid(6);
                        sInfo.catalogOfferId = (Guid)myDataReader.GetGuid(7);
                        sInfo.server = ws.Command.Database.Server.Name;
                        subInfo.Add(sInfo);
                    }

                    myDataReader.Close();

                    subList = (SubscriptionHistoryInfo[])subInfo.ToArray(typeof(SubscriptionHistoryInfo));
                    return subList;
                }
            }
        }

        /// <summary>
        /// Get the active subscription service instance id, but in this case get only the
        /// one whose offerId matches the one given.
        /// Get the subscription id for the given user and the given offerid.  This particular
        /// call, unlike the others, does not care if the subscription is active, expired,
        /// cancelled, etc.
        /// </summary>
        /// <param name="userPuid">User puid</param>
        /// <param name="offerId">Offer Id</param>
        /// <returns>Subscription service instance id</returns>
        public static string GetUsersAndOffersSubscriptionInstanceId(ulong userPuid, ulong offerId)
        {
            string retval = "";
            string sql = "select vc_svc_instance_id from t_subscriptions where bi_primary_puid = 0x" + userPuid.ToString("X") +
                " and dt_start_date <= getutcdate() and dt_end_date > getutcdate() and bi_offer_id = 0x" + offerId.ToString("X") +
                " and i_subscription_status_id = 1";
            Global.RO.Info("Executing sql: " + sql);

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    retval = (string)ret;
                }

                return retval;
            }
        }

        /// <summary>
        /// Get the active subscription service instance id.
        /// </summary>
        /// <param name="userPuid">User puid</param>
        /// <returns>Subscription service instance id</returns>
        public static string GetUsersSubscriptionInstanceId(ulong userPuid)
        {
            string retval = "";
            string sql = "select vc_svc_instance_id from t_subscriptions where bi_primary_puid = 0x" + userPuid.ToString("X") +
                " and dt_start_date <= getutcdate() and dt_end_date > getutcdate() and i_subscription_status_id = 1";
            Global.RO.Info("Executing sql: " + sql);

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    retval = (string)ret;
                }

                return retval;
            }
        }

        /// <summary>
        /// Get the active subscription service instance id.
        /// </summary>
        /// <param name="userPuid">User puid</param>
        /// <param name="offerId">Offer Id</param>
        /// <returns>Subscription service instance id</returns>
        public static string GetUsersSubscriptionInstanceId(ulong userPuid, ulong offerId)
        {
            string retval = "";
            string sql = "select vc_svc_instance_id from t_subscriptions where bi_primary_puid = @bi_user_puid and bi_offer_id = @bi_offer_id" +
                " and dt_start_date <= getutcdate() and dt_end_date > getutcdate() and i_subscription_status_id = 1";
            Global.RO.Info("Executing sql: " + sql);

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@bi_offer_id", offerId);

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    retval = (string)ret;
                }

                return retval;
            }
        }


        /// <summary>
        /// Get the active subscription offer id.
        /// </summary>
        /// <param name="userPuid">User puid</param>
        /// <returns>Subscription offer id</returns>
        public static ulong GetUsersSubscriptionOfferId(ulong userPuid)
        {
            ulong retval = 0;
            string sql = "select bi_offer_id from t_subscriptions where bi_primary_puid = 0x" + userPuid.ToString("X") +
                " and dt_start_date <= getutcdate() and dt_end_date > getutcdate() and i_subscription_status_id = 1";
            Global.RO.Info("Executing sql: " + sql);

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    retval = (ulong)((long)ret);
                }

                return retval;
            }
        }

        public static int AddSubscription(SubscriptionInfo sInfo)
        {
            string sql = "INSERT t_subscriptions " +
                "(bi_primary_puid, bi_offer_id, vc_svc_instance_id, i_puid_is_machine, dt_start_date, dt_end_date, i_subscription_status_id, i_transaction_flags, dt_Change_datetime) " +
                "VALUES (" + sInfo.userPuid +
                ", " + sInfo.offerId +
                ", '" + sInfo.serviceInstanceId +
                "', " + sInfo.isMPuid +
                ", '" + sInfo.startDate.ToString("yyyy-MM-dd") +
                "', '" + sInfo.endDate.ToString("yyyy-MM-dd") +
                "', " + sInfo.statusId +
                ", " + sInfo.transactionFlag +
                ", '" + sInfo.changeTime + "')";

            return ExecuteSQLNonQuery(sql, sInfo.userPuid); ;
        }

        public static int UpdateSubscriptionStatusAndTransaction(SubscriptionInfo sInfo)
        {
            string sql = "update t_subscriptions " +
                " set i_subscription_status_id=" + sInfo.statusId +
                ", i_transaction_flags=" + sInfo.transactionFlag +
                ", vc_svc_instance_id='" + sInfo.serviceInstanceId + "'" +
                " where bi_primary_puid=0x" + sInfo.userPuid.ToString("x") +
                " and bi_offer_id=0x" + sInfo.offerId.ToString("x");

            return ExecuteSQLNonQuery(sql, sInfo.userPuid); ;
        }

        public static void FindMinors(out ArrayList puids)
        {
            puids = new ArrayList();
            string sql = "SELECT bi_owner_puid FROM dbo.t_users " +
                "WHERE bi_user_puid != bi_owner_puid";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;

                    using (WstDataReader myDataReader = ws.Execute())
                    {
                        if (myDataReader.Read())
                        {
                            puids.Add((ulong)myDataReader.GetInt64(0));
                            myDataReader.NextResult();
                        }

                        myDataReader.Close();
                    }
                }
            }
        }

        public static bool GetUserSubs(ulong puid, out UserSubInfo[] subs)
        {
            UserSubInfo currentBaseSub = null;
            return GetUserSubs(puid, out subs, out currentBaseSub);
        }

        public static bool GetUserSubs(ulong _puid, out UserSubInfo[] subInfoList, out UserSubInfo currentSub)
        {
            subInfoList = null;
            currentSub = null;
            ArrayList subList = new ArrayList();
            bool bRet = false;
            string sql = "select subs.bi_offer_id, i_instances, subs.dt_start_date, i_subscription_status_id, i_transaction_flags, vc_friendly_name, vc_svc_instance_id, subs.dt_end_date " +
                    "from t_subscriptions as subs inner join t_offers as offs " +
                    "on subs.bi_offer_id=offs.bi_offer_id " +
                    "where bi_primary_puid = " + _puid + " order by subs.dt_change_datetime asc";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(_puid);
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        UserSubInfo subInfo = new UserSubInfo();

                        subInfo.offerId = (ulong)myDataReader.GetInt64(0);
                        subInfo.instances = (int)myDataReader.GetInt32(1);
                        subInfo.startDate = (DateTime)myDataReader.GetDateTime(2);
                        subInfo.subStatus = (int)myDataReader.GetInt32(3);
                        int flags = (int)myDataReader.GetInt32(4);
                        subInfo.disablePending = (bool)((flags & 0x2) != 0);
                        subInfo.purchaseIncomplete = (bool)((flags & 0x4) != 0);
                        subInfo.provisionPending = (bool)((flags & 0x1) != 0);
                        subInfo.friendlyName = (string)myDataReader.GetString(5);
                        subInfo.serviceInstanceId = (string)myDataReader.GetString(6);
                        subInfo.endDate = (DateTime)myDataReader.GetDateTime(7);

                        subList.Add(subInfo);
                        bRet = true;
                    }

                    myDataReader.Close();

                    if (bRet)
                    {
                        subInfoList = (UserSubInfo[])subList.ToArray(typeof(UserSubInfo));

                        foreach (UserSubInfo subInfo in subInfoList)
                        {
                            if (subInfo.serviceInstanceId != null &&
                                subInfo.serviceInstanceId != "")
                            {
                                currentSub = subInfo;
                                break;
                            }
                        }
                    }

                    return bRet;
                }
            }
        }

        /// <summary>
        /// Return a list of all BOIDs that match the specified criteria
        /// Since BOIDs should be uniform across servers, we only verify the first server
        /// </summary>
        public static string[] GrabBOIDs(int country, uint policy, int offerType)
        {
            // Note that we do not take into account the fact that there might be less transactions
            // than what we asked for. The reason for this is that we typically only request 5 or 10
            // transactions, and by then there should be way more users anyway
            string sql = "SELECT vc_billing_offer_id from t_offer_regions as regs INNER JOIN t_offers AS o ON regs.bi_offer_id = o.bi_offer_id WHERE " +
                    "i_policy_flags=" + policy + " AND ti_country_id=" + country + " AND i_offer_type_id=" + offerType;
            ArrayList outAr = new ArrayList();

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        outAr.Add((string)r.GetString(0));
                        r.NextResult();
                    }

                    r.Close();

                    return (string[])outAr.ToArray(typeof(System.String));
                }
            }
        }

        /// <summary>
        /// Retrieves title information from several tables in UODB for the specified title.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <returns>
        /// A TitleInformation class that contains information about the title.
        /// If there is no title information for this title, null is returned.
        /// </returns>
        /// <remarks>
        /// This method pulls data directly from the t_titles and t_title_feature_data tables.
        /// It then calls the following methods to finish populating the fields:
        ///     GetAllTitleVersions
        ///     GetTitleRatings
        ///     GetTitleGenres
        ///     GetTitleCultureDetails
        ///     GetAlternateTitleIds
        ///     GetTitleTrustConstants
        /// </remarks>
        public static TitleInformation GetTitleInformation(uint titleId)
        {
            TitleInformation ti = null;
            string sql = "SELECT tt.*, tfd.* FROM t_titles as tt INNER JOIN t_title_feature_data as tfd ON tt.i_title_id=tfd.i_titleid WHERE tt.i_title_id=0x" + titleId.ToString("x8");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader reader = ws.Execute())
                {
                    while (reader.Read())
                    {
                        int index = 0;

                        ti = new TitleInformation("UODB");
                        ti.TitleId = (uint)reader.GetInt32(index++);
                        ti.ConsoleTypeId = reader.GetByte(index++);
                        ti.LastModified = reader.GetDateTime(index++);
                        index = reader.GetOrdinal("vc_Name");
                        ti.Name = reader.GetString(index++);
                        ti.Camera = reader.GetBoolean(index++);
                        ti.CoOp = reader.GetBoolean(index++);
                        ti.CustomSoundtrack = reader.GetBoolean(index++);
                        ti.Dolby51 = reader.GetBoolean(index++);
                        ti.HardDriveEnhanced = reader.GetBoolean(index++);
                        ti.HardDriveRequired = reader.GetBoolean(index++);
                        ti.LiveAware = reader.GetBoolean(index++);
                        ti.LiveClans = reader.GetBoolean(index++);
                        ti.LiveCoOp = reader.GetBoolean(index++);
                        ti.LiveDownloads = reader.GetBoolean(index++);
                        ti.LiveFriends = reader.GetBoolean(index++);
                        ti.LiveMessaging = reader.GetBoolean(index++);
                        ti.LiveMultiplayer = reader.GetBoolean(index++);
                        ti.LiveScoreboard = reader.GetBoolean(index++);
                        ti.LiveServiceProxy = reader.GetBoolean(index++);
                        ti.LiveStats = reader.GetBoolean(index++);
                        ti.LiveTournaments = reader.GetBoolean(index++);
                        ti.LiveVoice = reader.GetBoolean(index++);
                        ti.LiveVoiceMessaging = reader.GetBoolean(index++);
                        ti.MemoryUnit = reader.GetBoolean(index++);
                        ti.MultiplayerVersus = reader.GetBoolean(index++);
                        ti.Peripherals = reader.GetBoolean(index++);
                        ti.PlayersOffline = reader.GetInt32(index++);
                        ti.PlayersSystemLink = reader.GetInt32(index++);
                        ti.PlayersLive = reader.GetInt32(index++);
                        ti.PremiumOffers = reader.GetBoolean(index++);
                        ti.SystemLink = reader.GetBoolean(index++);
                        ti.UserCreatableContent = reader.GetBoolean(index++);
                        ti.XboxSupport = reader.GetBoolean(index++);
                        ti.Xbox2Support = reader.GetBoolean(index++);
                    }
                    reader.Close();
                }

                // Query the t_xprof_bounty_exempt_titles table to determine if this title is bounty exempt
                sql = "SELECT i_title_id FROM t_xprof_bounty_exempt_titles WHERE i_title_id=0x" + titleId.ToString("x8");
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                ti.BountyExempt = false;
                if (ws.ExecuteScalar() != null)
                    ti.BountyExempt = true;

                // Query the t_title_privileges table to determine if the cross-platform privilege is set
                sql = "SELECT ti_privilege_id FROM t_title_privileges WHERE i_title_id=0x" + titleId.ToString("X8") + " AND ti_privilege_id=241";
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                ti.CrossPlatform = (ws.ExecuteScalar() != null);
            }

            // Don't bother continuing if there is no title information
            if (ti != null)
            {
                ti.TitleVersions = (TitleVersions)(GetAllTitleVersions(titleId)[0]);
                ti.TitleRatings = GetTitleRatings(titleId);
                ti.TitleGenres = GetTitleGenres(titleId);
                ti.TitleCultureDetails = GetTitleCultureDetails(titleId);
                ti.AlternateTitleId = GetAlternateTitleIds(titleId);
                GetTitleTrustConstants(titleId, out ti.TrustConstants);
            }

            return ti;
        }

        /// <summary>
        /// Check if title/privilege/tier exists in t_title_privileges.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <param name="privilegeId">Privilege ID</param>
        /// <param name="tierId">Tier ID</param>
        /// <returns>
        /// True if a specific privilge exists.
        /// </returns>
        public static bool DoesTitlePrivilegeExist(uint titleId, int privilegeId, int tierId)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                // Query the t_title_privileges table to determine if specific privilege is set
                string sql = String.Format("SELECT ti_privilege_id FROM t_title_privileges WHERE i_title_id={0} AND ti_privilege_id={1} AND i_tier_id={2}", (int)titleId, privilegeId, tierId );
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                return (ws.ExecuteScalar() != null);
            }
        }


        /// <summary>
        /// Retrieves title version information for the specified title.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <returns>
        /// A collection of TitleVersion objects that represent the version chains for this title.
        /// </returns>
        public static ArrayList GetAllTitleVersions(uint titleId)
        {
            ArrayList version_lists = new ArrayList();
            string sql = "SELECT * FROM t_title_versions WHERE i_title_id=0x" + titleId.ToString("x8");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;

                    using (WstDataReader reader = ws.Execute())
                    {
                        if (reader.HasRows)
                        {
                            int titleidOrdinal = reader.GetOrdinal("i_title_id");
                            int baseVersionOrdinal = reader.GetOrdinal("i_base_version");
                            int updateVersionOrdinal = reader.GetOrdinal("i_update_version");
                            int betaVersionOrdinal = reader.GetOrdinal("i_beta_version");
                            int changedOrdinal = reader.GetOrdinal("dt_Change_datetime");
                            int consoleTypeOrdinal = reader.GetOrdinal("ti_console_type_id");

                            TitleVersions versions = new TitleVersions();
                            while (reader.Read())
                            {
                                TitleVersion version = new TitleVersion();
                                version.TitleId = (uint)reader.GetInt32(titleidOrdinal);
                                version.BaseVersion = (uint)reader.GetInt32(baseVersionOrdinal);
                                version.UpdateVersion = (uint)reader.GetInt32(updateVersionOrdinal);
                                version.BetaVersion = (uint)reader.GetInt32(betaVersionOrdinal);
                                version.Changed = reader.GetDateTime(changedOrdinal);
                                version.ConsoleTypeId = reader.GetByte(consoleTypeOrdinal);
                                versions.Add(version);
                            }
                            version_lists.Add(versions);
                        }
                        reader.Close();
                    }
                }

                return version_lists;
            }
        }

        /// <summary>
        /// Retrieves title ratings for the specified title.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <returns>
        /// A collection of TitleRating objects that represent the ratings for this title.
        /// </returns>
        public static TitleRatings GetTitleRatings(uint titleId)
        {
            TitleRatings ratings = new TitleRatings();
            string sql = "SELECT * FROM t_title_ratings WHERE i_title_id=0x" + titleId.ToString("x8");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader reader = ws.Execute())
                {
                    if (reader.HasRows)
                    {
                        int titleidOrdinal = reader.GetOrdinal("i_title_id");
                        int ratingSystemOrdinal = reader.GetOrdinal("i_rating_system_id");
                        int ratingOrdinal = reader.GetOrdinal("i_rating_id");
                        int changedOrdinal = reader.GetOrdinal("dt_change_datetime");

                        while (reader.Read())
                        {
                            TitleRating rating = new TitleRating();
                            rating.TitleId = (uint)reader.GetInt32(titleidOrdinal);
                            rating.RatingSystemId = reader.GetInt32(ratingSystemOrdinal);
                            rating.RatingId = reader.GetInt32(ratingOrdinal);
                            rating.Changed = reader.GetDateTime(changedOrdinal);
                            ratings.Add(rating);
                        }
                    }

                    reader.Close();

                    return ratings;
                }
            }
        }

        /// <summary>
        /// Retrieves genre information for the specified title.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <returns>
        /// A collection of TitleGenre objects that represent the genres for this title.
        /// </returns>
        public static TitleGenres GetTitleGenres(uint titleId)
        {
            TitleGenres genres = new TitleGenres();
            string sql = "SELECT * FROM t_title_genres WHERE i_title_id=0x" + titleId.ToString("x8");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader reader = ws.Execute())
                {
                    if (reader.HasRows)
                    {
                        int titleidOrdinal = reader.GetOrdinal("i_title_id");
                        int genreOrdinal = reader.GetOrdinal("i_genre_id");
                        int changedOrdinal = reader.GetOrdinal("dt_change_datetime");

                        while (reader.Read())
                        {
                            TitleGenre genre = new TitleGenre();
                            genre.TitleId = (uint)reader.GetInt32(titleidOrdinal);
                            genre.GenreId = reader.GetInt32(genreOrdinal);
                            genre.Changed = reader.GetDateTime(changedOrdinal);
                            genres.Add(genre);
                        }
                    }
                    reader.Close();

                    return genres;
                }
            }
        }


        /// <summary>
        /// Retrieves the alternate title id data for the specified title.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <returns>
        /// An AlternateTitleId object that specified the alternate title id data for this title
        /// </returns>
        public static AlternateTitleId GetAlternateTitleIds(uint titleId)
        {
            AlternateTitleId altTitleId = null;
            string sql = "SELECT * FROM t_alternate_titleids WHERE i_title_id=0x" + titleId.ToString("x8");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader reader = ws.Execute())
                {
                    if (reader.Read())
                    {
                        int titleidOrdinal = reader.GetOrdinal("i_title_id");
                        int regionOrdinal = reader.GetOrdinal("i_title_region");
                        int mediaIdOrdinal = reader.GetOrdinal("i_media_id");
                        int liveTitleIdOrdinal = reader.GetOrdinal("i_live_title_id");
                        int altTitleIdOrdinal = reader.GetOrdinal("i_alternate_id1");
                        int serviceOrdinal = reader.GetOrdinal("i_service1");
                        int changedOrdinal = reader.GetOrdinal("dt_change_datetime");

                        altTitleId = new AlternateTitleId();
                        altTitleId.TitleId = (uint)reader.GetInt32(titleidOrdinal);
                        altTitleId.TitleRegion = reader.GetInt32(regionOrdinal);
                        altTitleId.MediaId = reader.GetInt32(mediaIdOrdinal);
                        altTitleId.LiveTitleId = reader.GetInt32(liveTitleIdOrdinal);
                        altTitleId.AlternateId1 = reader.GetInt32(altTitleIdOrdinal);
                        altTitleId.AlternateId2 = reader.GetInt32(altTitleIdOrdinal + 1);
                        altTitleId.AlternateId3 = reader.GetInt32(altTitleIdOrdinal + 2);
                        altTitleId.AlternateId4 = reader.GetInt32(altTitleIdOrdinal + 3);
                        altTitleId.Service1 = reader.GetInt32(serviceOrdinal);
                        altTitleId.Service1AltId = reader.GetInt32(serviceOrdinal + 1);
                        altTitleId.Service2 = reader.GetInt32(serviceOrdinal + 2);
                        altTitleId.Service2AltId = reader.GetInt32(serviceOrdinal + 3);
                        altTitleId.Service3 = reader.GetInt32(serviceOrdinal + 4);
                        altTitleId.Service3AltId = reader.GetInt32(serviceOrdinal + 5);
                        altTitleId.Service4 = reader.GetInt32(serviceOrdinal + 6);
                        altTitleId.Service4AltId = reader.GetInt32(serviceOrdinal + 7);
                        altTitleId.Changed = reader.GetDateTime(changedOrdinal);
                    }
                    reader.Close();

                    return altTitleId;
                }
            }
        }

        /// <summary>
        /// Deletes all title update information on a given titleid.
        /// Tables affected are t_title_versions, t_update_packages,
        /// and t_update_locations.
        /// Deletes all records of updates to a title.
        /// </summary>
        /// <param name="titleId">titleId to affect.</param>
        /// <param name="basever">base version to reset to.</param>
        public static void DeleteAllTitleUpdateInfo(uint titleId, uint baseVer)
        {
            string sql = "";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    //toast t_title_versions for this titleId
                    sql = "delete from t_title_versions WHERE i_title_id = 0x" + titleId.ToString("X8");
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;
                    ws.ExecuteNonQuery();

                    //toast t_title_update_packages
                    sql = "delete from t_title_update_locations WHERE i_title_id = 0x" + titleId.ToString("X8");
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;
                    ws.ExecuteNonQuery();

                    //toast t_title_update_packages
                    sql = "delete from t_title_update_packages WHERE i_title_id = 0x" + titleId.ToString("X8");
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;
                    ws.ExecuteNonQuery();
                }
            }

            // Add the new base version (assume Xenon platform)
            AddTitleVersion(titleId, baseVer, true, ConsoleTypeEnum.Xenon);
        }

        /// <summary>
        /// Adds a version chain for a specified title.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <param name="version">The version to add</param>
        /// <param name="fullUpdate">Flag indicating whether this is a full update or a beta update.</param>
        /// <param name="consoleType">A ConsoleType value specifying which console this version targets.</param>
        public static void AddTitleVersion(uint titleId, uint version, bool fullUpdate, ConsoleTypeEnum consoleType)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_title_versions";

                    ws.AddParameter("@i_title_id", titleId);
                    ws.AddParameter("@i_base_version", version);
                    ws.AddParameter("@i_new_version", version);
                    ws.AddParameter("@i_version_flag", Convert.ToInt32(fullUpdate));
                    ws.AddParameter("@ti_console_type_id", (byte)consoleType);

                    ws.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// Retrieves the culture details for the specified title.
        /// </summary>
        /// <param name="titleId">Title ID</param>
        /// <returns>
        /// A collection of TitleCultureDetail objects that represent the culture details for this title.
        /// </returns>
        public static TitleCultureDetails GetTitleCultureDetails(uint titleId)
        {
            TitleCultureDetails cultureDetails = new TitleCultureDetails();
            string sql = "SELECT tcd.*,tc.vc_code FROM t_title_culture_details as tcd INNER JOIN t_cultures as tc ON tcd.i_culture_id = tc.i_culture_id WHERE tcd.i_title_id=0x" + titleId.ToString("x8");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader reader = ws.Execute())
                {
                    if (reader.HasRows)
                    {
                        int titleidOrdinal = reader.GetOrdinal("i_title_id");
                        int cultureIdOrdinal = reader.GetOrdinal("i_culture_id");
                        int nameOrdinal = reader.GetOrdinal("vc_name");
                        int sellTextOrdinal = reader.GetOrdinal("vc_sell_text");
                        int publisherOrdinal = reader.GetOrdinal("vc_publisher");
                        int developerOrdinal = reader.GetOrdinal("vc_developer");
                        int genreOrdinal = reader.GetOrdinal("vc_genre");
                        int localeOrdinal = reader.GetOrdinal("vc_code");
                        int changedOrdinal = reader.GetOrdinal("dt_change_datetime");

                        while (reader.Read())
                        {
                            TitleCultureDetail cultureDetail = new TitleCultureDetail();
                            cultureDetail.TitleId = (uint)reader.GetInt32(titleidOrdinal);
                            cultureDetail.CultureId = reader.GetInt32(cultureIdOrdinal);
                            cultureDetail.Name = reader.GetString(nameOrdinal);
                            cultureDetail.SellText = reader.GetString(sellTextOrdinal);
                            cultureDetail.Developer = reader.GetString(developerOrdinal);
                            cultureDetail.Publisher = reader.GetString(publisherOrdinal);
                            cultureDetail.Genre = reader.GetString(genreOrdinal);
                            cultureDetail.Changed = reader.GetDateTime(changedOrdinal);
                            cultureDetail.Locale = reader.GetString(localeOrdinal);
                            cultureDetails.Add(cultureDetail);
                        }
                    }
                    reader.Close();

                    return cultureDetails;
                }
            }
        }

        public static bool DoesTitleExist(uint titleId)
        {
            bool exist = false;
            string sql = "SELECT i_title_id FROM dbo.t_titles WHERE i_title_id = 0x" + titleId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        public static bool DoTitleTrustConstantsExist(uint titleId)
        {
            bool exist = false;
            string sql = "SELECT i_title_id FROM dbo.t_title_trust_constants WHERE i_title_id = 0x" + titleId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Gets the title trust constants for a title ID
        /// </summary>
        /// <param name="titleId"></param>
        /// <param name="TTC"></param>
        /// <returns>true if the retrieval was sucessful, false if the title id does not exist in the table</returns>
        public static bool GetTitleTrustConstants(uint titleId, out TitleTrustConstants TTC)
        {
            bool ret = false;
            TTC = null;
            int index = 0;
            string sql = "SELECT i_title_id,f_R2,f_R3,f_R4,f_R5,f_R6,f_R7,f_R8,f_R9,f_BaseUserTrust,f_MinorityQuorum,f_UserCompetitionAmp,f_PublisherCompetitionAmp,i_Lambda,i_BaseSessionTime,i_TotalUsers,f_S1,f_S2,f_S3,f_S4,f_S5,f_S6,f_S7,f_S8,f_S9,f_W2,f_W3,f_W4,f_W5,f_W6,f_W7,f_W8,f_W9,f_K,bi_TotalSessions,bi_TotalSessionDisconnects,bi_TotalCompetitions,bi_TotalCompetitionNoShows,bi_SessionBase,bi_SessionXboxCount,bi_SessionSeconds,bi_SessionFreeForAll,ti_lower_bottom,ti_lower_mid,ti_lower_top,ti_mid_bottom,ti_mid_top,ti_upper_bottom,ti_upper_mid,ti_upper_top,dt_Change_datetime FROM dbo.t_title_trust_constants " + "WHERE i_title_id = 0x" + titleId.ToString("X8");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    if (myDataReader.Read())
                    {
                        TTC = new TitleTrustConstants();
                        TTC.titleId = (uint)myDataReader.GetInt32(index++);
                        TTC.r2 = myDataReader.GetDouble(index++);
                        TTC.r3 = myDataReader.GetDouble(index++);
                        TTC.r4 = myDataReader.GetDouble(index++);
                        TTC.r5 = myDataReader.GetDouble(index++);
                        TTC.r6 = myDataReader.GetDouble(index++);
                        TTC.r7 = myDataReader.GetDouble(index++);
                        TTC.r8 = myDataReader.GetDouble(index++);
                        TTC.r9 = myDataReader.GetDouble(index++);
                        TTC.baseUserTrust = myDataReader.GetDouble(index++);
                        TTC.minorityQuorum = myDataReader.GetDouble(index++);
                        TTC.userCompetitionAmp = myDataReader.GetDouble(index++);
                        TTC.publisherCompetitionAmp = myDataReader.GetDouble(index++);
                        TTC.lambda = (uint)myDataReader.GetInt32(index++);
                        TTC.baseSessionTime = (uint)myDataReader.GetInt32(index++);
                        TTC.totalUsers = (uint)myDataReader.GetInt32(index++);
                        TTC.s1 = myDataReader.GetDouble(index++);
                        TTC.s2 = myDataReader.GetDouble(index++);
                        TTC.s3 = myDataReader.GetDouble(index++);
                        TTC.s4 = myDataReader.GetDouble(index++);
                        TTC.s5 = myDataReader.GetDouble(index++);
                        TTC.s6 = myDataReader.GetDouble(index++);
                        TTC.s7 = myDataReader.GetDouble(index++);
                        TTC.s8 = myDataReader.GetDouble(index++);
                        TTC.s9 = myDataReader.GetDouble(index++);
                        TTC.w2 = myDataReader.GetDouble(index++);
                        TTC.w3 = myDataReader.GetDouble(index++);
                        TTC.w4 = myDataReader.GetDouble(index++);
                        TTC.w5 = myDataReader.GetDouble(index++);
                        TTC.w6 = myDataReader.GetDouble(index++);
                        TTC.w7 = myDataReader.GetDouble(index++);
                        TTC.w8 = myDataReader.GetDouble(index++);
                        TTC.w9 = myDataReader.GetDouble(index++);
                        TTC.k = myDataReader.GetDouble(index++);
                        TTC.totalSessions = (ulong)myDataReader.GetInt64(index++);
                        TTC.totalSessionDisconnects = (ulong)myDataReader.GetInt64(index++);
                        TTC.totalCompetitions = (ulong)myDataReader.GetInt64(index++);
                        TTC.totalCompetitionNoShows = (ulong)myDataReader.GetInt64(index++);
                        TTC.sessionBase = (ulong)myDataReader.GetInt64(index++);
                        TTC.sessionXboxCount = (ulong)myDataReader.GetInt64(index++);
                        TTC.sessionSeconds = (ulong)myDataReader.GetInt64(index++);
                        TTC.sessionFreeForAll = (ulong)myDataReader.GetInt64(index++);
                        TTC.lowerBottom = myDataReader.GetByte(index++);
                        TTC.lowerMid = myDataReader.GetByte(index++);
                        TTC.lowerTop = myDataReader.GetByte(index++);
                        TTC.midBottom = myDataReader.GetByte(index++);
                        TTC.midTop = myDataReader.GetByte(index++);
                        TTC.upperBottom = myDataReader.GetByte(index++);
                        TTC.upperMid = myDataReader.GetByte(index++);
                        TTC.upperTop = myDataReader.GetByte(index++);
                        TTC.changeDatetime = myDataReader.GetDateTime(index++);
                        ret = true;
                    }

                    myDataReader.Close();
                    return ret;
                }
            }
        }

        /// <summary>
        /// Sets the title trust constants for a title ID.
        /// If the title exists it updates the values, otherwise, it creates it and populatest the values.
        /// </summary>
        /// <param name="TTC"></param>
        /// <returns>true if the operation was successful, false if the create or update failed</returns>
        public static bool SetTitleTrustConstants(TitleTrustConstants TTC)
        {
            string sql = "";
            int FieldsAffected = 0;
            bool ret = true;
            bool titleExist = DoesTitleExist(TTC.titleId);
            bool titleTrustExist = DoTitleTrustConstantsExist(TTC.titleId);

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    //Does the title exist in t_titles?
                    if (!titleExist)
                    {
                        //No, then add this title ID to the UODB if not present
                        sql = "INSERT t_titles (i_title_id,dt_last_modified,dt_Change_datetime) " +
                            "VALUES (" +
                            "0x" + TTC.titleId.ToString("X8") + "," +
                            "'" + TTC.changeDatetime + "'," +
                            "'" + TTC.changeDatetime + "')";

                        ws.PhysicalPartition = p;
                        ws.CommandSql = sql;
                        FieldsAffected = ws.ExecuteNonQuery();
                        if (FieldsAffected != 1)
                            ret = false;
                        ws.ClearParameters();
                        //If this fails we will still try to update the other table
                    }

                    //Does the title exist in t_title_trust_constants?
                    if (!titleTrustExist)
                    {
                        //No, Insert it
                        sql = "INSERT t_title_trust_constants (i_title_id,f_R2,f_R3,f_R4,f_R5,f_R6,f_R7,f_R8,f_R9,f_BaseUserTrust,f_MinorityQuorum,f_UserCompetitionAmp,f_PublisherCompetitionAmp,i_Lambda,i_BaseSessionTime,i_TotalUsers,f_S1,f_S2,f_S3,f_S4,f_S5,f_S6,f_S7,f_S8,f_S9,f_W2,f_W3,f_W4,f_W5,f_W6,f_W7,f_W8,f_W9,f_K,bi_TotalSessions,bi_TotalSessionDisconnects,bi_TotalCompetitions,bi_TotalCompetitionNoShows,bi_SessionBase,bi_SessionXboxCount,bi_SessionSeconds,bi_SessionFreeForAll,ti_lower_bottom,ti_lower_mid,ti_lower_top,ti_mid_bottom,ti_mid_top,ti_upper_bottom,ti_upper_mid,ti_upper_top,dt_Change_datetime) " +
                            "VALUES (" +
                            "0x" + TTC.titleId.ToString("X8") + "," +
                            TTC.r2 + "," +
                            TTC.r3 + "," +
                            TTC.r4 + "," +
                            TTC.r5 + "," +
                            TTC.r6 + "," +
                            TTC.r7 + "," +
                            TTC.r8 + "," +
                            TTC.r9 + "," +
                            TTC.baseUserTrust + "," +
                            TTC.minorityQuorum + "," +
                            TTC.userCompetitionAmp + "," +
                            TTC.publisherCompetitionAmp + "," +
                            TTC.lambda + "," +
                            TTC.baseSessionTime + "," +
                            TTC.totalUsers + "," +
                            TTC.s1 + "," +
                            TTC.s2 + "," +
                            TTC.s3 + "," +
                            TTC.s4 + "," +
                            TTC.s5 + "," +
                            TTC.s6 + "," +
                            TTC.s7 + "," +
                            TTC.s8 + "," +
                            TTC.s9 + "," +
                            TTC.w2 + "," +
                            TTC.w3 + "," +
                            TTC.w4 + "," +
                            TTC.w5 + "," +
                            TTC.w6 + "," +
                            TTC.w7 + "," +
                            TTC.w8 + "," +
                            TTC.w9 + "," +
                            TTC.k + "," +
                            TTC.totalSessions + "," +
                            TTC.totalSessionDisconnects + "," +
                            TTC.totalCompetitions + "," +
                            TTC.totalCompetitionNoShows + "," +
                            TTC.sessionBase + "," +
                            TTC.sessionXboxCount + "," +
                            TTC.sessionSeconds + "," +
                            TTC.sessionFreeForAll + "," +
                            TTC.lowerBottom + "," +
                            TTC.lowerMid + "," +
                            TTC.lowerTop + "," +
                            TTC.midBottom + "," +
                            TTC.midTop + "," +
                            TTC.upperBottom + "," +
                            TTC.upperMid + "," +
                            TTC.upperTop + "," +
                            "'" + TTC.changeDatetime + "')";
                    }
                    else
                    {
                        //Yes, update it
                        sql = "UPDATE t_title_trust_constants " +
                            "SET f_R2=" + TTC.r2 + "," +
                            "f_R3=" + TTC.r3 + "," +
                            "f_R4=" + TTC.r4 + "," +
                            "f_R5=" + TTC.r5 + "," +
                            "f_R6=" + TTC.r6 + "," +
                            "f_R7=" + TTC.r7 + "," +
                            "f_R8=" + TTC.r8 + "," +
                            "f_R9=" + TTC.r9 + "," +
                            "f_BaseUserTrust=" + TTC.baseUserTrust + "," +
                            "f_MinorityQuorum=" + TTC.minorityQuorum + "," +
                            "f_UserCompetitionAmp=" + TTC.userCompetitionAmp + "," +
                            "f_PublisherCompetitionAmp=" + TTC.publisherCompetitionAmp + "," +
                            "i_Lambda=" + TTC.lambda + "," +
                            "i_BaseSessionTime=" + TTC.baseSessionTime + "," +
                            "i_TotalUsers=" + TTC.totalUsers + "," +
                            "f_S1=" + TTC.s1 + "," +
                            "f_S2=" + TTC.s2 + "," +
                            "f_S3=" + TTC.s3 + "," +
                            "f_S4=" + TTC.s4 + "," +
                            "f_S5=" + TTC.s5 + "," +
                            "f_S6=" + TTC.s6 + "," +
                            "f_S7=" + TTC.s7 + "," +
                            "f_S8=" + TTC.s8 + "," +
                            "f_S9=" + TTC.s9 + "," +
                            "f_W2=" + TTC.w2 + "," +
                            "f_W3=" + TTC.w3 + "," +
                            "f_W4=" + TTC.w4 + "," +
                            "f_W5=" + TTC.w5 + "," +
                            "f_W6=" + TTC.w6 + "," +
                            "f_W7=" + TTC.w7 + "," +
                            "f_W8=" + TTC.w8 + "," +
                            "f_W9=" + TTC.w9 + "," +
                            "f_K=" + TTC.k + "," +
                            "bi_TotalSessions=" + TTC.totalSessions + "," +
                            "bi_TotalSessionDisconnects=" + TTC.totalSessionDisconnects + "," +
                            "bi_TotalCompetitions=" + TTC.totalCompetitions + "," +
                            "bi_TotalCompetitionNoShows=" + TTC.totalCompetitionNoShows + "," +
                            "bi_SessionBase=" + TTC.sessionBase + "," +
                            "bi_SessionXboxCount=" + TTC.sessionXboxCount + "," +
                            "bi_SessionSeconds=" + TTC.sessionSeconds + "," +
                            "bi_SessionFreeForAll=" + TTC.sessionFreeForAll + "," +
                            "ti_lower_bottom=" + TTC.lowerBottom + "," +
                            "ti_lower_mid=" + TTC.lowerMid + "," +
                            "ti_lower_top=" + TTC.lowerTop + "," +
                            "ti_mid_bottom=" + TTC.midBottom + "," +
                            "ti_mid_top=" + TTC.midTop + "," +
                            "ti_upper_bottom=" + TTC.upperBottom + "," +
                            "ti_upper_mid=" + TTC.upperMid + "," +
                            "ti_upper_top=" + TTC.upperTop + "," +
                            "dt_Change_datetime='" + TTC.changeDatetime + "' " +
                            "WHERE i_title_id = 0x" + TTC.titleId.ToString("X8");
                    }
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;
                    FieldsAffected = ws.ExecuteNonQuery();
                    if (FieldsAffected != 1)
                        ret = false;
                }

                return ret;
            }
        }

        /// <summary>
        /// Gets the user trust ratings for a title ID and Puid pair.
        /// </summary>
        /// <param name="puid"></param>
        /// <param name="titleId"></param>
        /// <param name="UTR"></param>
        /// <returns>true if retrieval was sucessful, false if record could not be found</returns>
        public static bool GetUserTrustRatings(ulong puid, uint titleId, out UserTrustRatings UTR)
        {
            bool ret = false;
            UTR = null;
            int index = 0;
            string sql = "SELECT  bi_user_puid,i_title_id,f_C1_SuccessfulSessionCount,f_C2_MinoritySessionCount,f_C3_FailedSessionCount,f_C4_ProblematicSessionCount,f_C5_UDPReportSessionCount,f_C6_DisconnectCount,f_C7_Type1SuspiciousCount,f_C8_Type2SuspiciousCount,f_C9_Type3SuspiciousCount,i_TotalSessions,i_TotalSessionDisconnects,i_TotalCompetitions,i_TotalCompetitionNoShows,i_SessionBase,i_SessionXboxCount,i_SessionSeconds,i_SessionFreeForAll,dt_Change_datetime FROM dbo.t_user_trust_ratings " + "WHERE i_title_id = 0x" + titleId.ToString("X8") + " AND bi_user_puid = 0x" + puid.ToString("X16");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(puid);
                ws.CommandSql = sql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    if (myDataReader.Read())
                    {
                        UTR = new UserTrustRatings();
                        UTR.puid = (ulong)myDataReader.GetInt64(index++);
                        UTR.titleId = (uint)myDataReader.GetInt32(index++);
                        UTR.c1_SuccessfulSessionCount = myDataReader.GetFloat(index++);
                        UTR.c2_MinoritySessionCount = myDataReader.GetFloat(index++);
                        UTR.c3_FailedSessionCount = myDataReader.GetFloat(index++);
                        UTR.c4_ProblematicSessionCount = myDataReader.GetFloat(index++);
                        UTR.c5_UDPReportCount = myDataReader.GetFloat(index++);
                        UTR.c6_DisconnectCount = myDataReader.GetFloat(index++);
                        UTR.c7_Type1SuspiciousCount = myDataReader.GetFloat(index++);
                        UTR.c8_Type2SuspiciousCount = myDataReader.GetFloat(index++);
                        UTR.c9_Type3SuspiciousCount = myDataReader.GetFloat(index++);
                        UTR.totalSessions = (uint)myDataReader.GetInt32(index++);
                        UTR.totalSessionDisconnects = (uint)myDataReader.GetInt32(index++);
                        UTR.totalCompetitions = (uint)myDataReader.GetInt32(index++);
                        UTR.totalCompetitionNoShows = (uint)myDataReader.GetInt32(index++);
                        UTR.sessionBase = (uint)myDataReader.GetInt32(index++);
                        UTR.sessionXboxCount = (uint)myDataReader.GetInt32(index++);
                        UTR.sessionSeconds = (uint)myDataReader.GetInt32(index++);
                        UTR.sessionFreeForAll = (uint)myDataReader.GetInt32(index++);
                        UTR.changeDatetime = myDataReader.GetDateTime(index++);
                        ret = true;
                    }
                    myDataReader.Close();

                    return ret;
                }
            }
        }

        /// <summary>
        /// Sets the user trust rating for a title ID and Puid pair.
        /// </summary>
        /// <param name="puid"></param>
        /// <param name="titleId"></param>
        /// <param name="UTR"></param>
        /// <returns></returns>
        public static bool SetUserTrustRatings(UserTrustRatings UTR)
        {
            int FieldsAffected = 0;
            string sql = "SELECT * FROM dbo.t_user_trust_ratings " + "WHERE i_title_id = 0x" + UTR.titleId.ToString("X8") + " AND bi_user_puid = 0x" + UTR.puid.ToString("X16");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(UTR.puid);
                ws.CommandSql = sql;

                object ret = ws.ExecuteScalar();
                //Does the user exist?
                if (ret == null)
                {
                    //No, Insert it
                    sql = "INSERT INTO t_user_trust_ratings (bi_user_puid,i_title_id,f_C1_SuccessfulSessionCount,f_C2_MinoritySessionCount,f_C3_FailedSessionCount,f_C4_ProblematicSessionCount,f_C5_UDPReportSessionCount,f_C6_DisconnectCount,f_C7_Type1SuspiciousCount,f_C8_Type2SuspiciousCount,f_C9_Type3SuspiciousCount,i_TotalSessions,i_TotalSessionDisconnects,i_TotalCompetitions,i_TotalCompetitionNoShows,i_SessionBase,i_SessionXboxCount,i_SessionSeconds,i_SessionFreeForAll,dt_Change_datetime) " +
                        "VALUES (" +
                        "0x" + UTR.puid.ToString("X16") + "," +
                        "0x" + UTR.titleId.ToString("X8") + "," +
                        (float)UTR.c1_SuccessfulSessionCount + "," +
                        (float)UTR.c2_MinoritySessionCount + "," +
                        (float)UTR.c3_FailedSessionCount + "," +
                        (float)UTR.c4_ProblematicSessionCount + "," +
                        (float)UTR.c5_UDPReportCount + "," +
                        (float)UTR.c6_DisconnectCount + "," +
                        (float)UTR.c7_Type1SuspiciousCount + "," +
                        (float)UTR.c8_Type2SuspiciousCount + "," +
                        (float)UTR.c9_Type3SuspiciousCount + "," +
                        (int)UTR.totalSessions + "," +
                        (int)UTR.totalSessionDisconnects + "," +
                        (int)UTR.totalCompetitions + "," +
                        (int)UTR.totalCompetitionNoShows + "," +
                        (int)UTR.sessionBase + "," +
                        (int)UTR.sessionXboxCount + "," +
                        (int)UTR.sessionSeconds + "," +
                        (int)UTR.sessionFreeForAll + "," +
                        "'" + UTR.changeDatetime + "')";
                }
                else
                {
                    //Yes, update it
                    sql = "UPDATE t_user_trust_ratings " +
                        "SET f_C1_SuccessfulSessionCount=" + (float)UTR.c1_SuccessfulSessionCount + "," +
                        "f_C2_MinoritySessionCount=" + (float)UTR.c2_MinoritySessionCount + "," +
                        "f_C3_FailedSessionCount=" + (float)UTR.c3_FailedSessionCount + "," +
                        "f_C4_ProblematicSessionCount=" + (float)UTR.c4_ProblematicSessionCount + "," +
                        "f_C5_UDPReportSessionCount=" + (float)UTR.c5_UDPReportCount + "," +
                        "f_C6_DisconnectCount=" + (float)UTR.c6_DisconnectCount + "," +
                        "f_C7_Type1SuspiciousCount=" + (float)UTR.c7_Type1SuspiciousCount + "," +
                        "f_C8_Type2SuspiciousCount=" + (float)UTR.c8_Type2SuspiciousCount + "," +
                        "f_C9_Type3SuspiciousCount=" + (float)UTR.c9_Type3SuspiciousCount + "," +
                        "i_TotalSessions=" + (int)UTR.totalSessions + "," +
                        "i_TotalSessionDisconnects=" + (int)UTR.totalSessionDisconnects + "," +
                        "i_TotalCompetitions=" + (int)UTR.totalCompetitions + "," +
                        "i_TotalCompetitionNoShows=" + (int)UTR.totalCompetitionNoShows + "," +
                        "i_SessionBase=" + (int)UTR.sessionBase + "," +
                        "i_SessionXboxCount=" + (int)UTR.sessionXboxCount + "," +
                        "i_SessionSeconds=" + (int)UTR.sessionSeconds + "," +
                        "i_SessionFreeForAll=" + (int)UTR.sessionFreeForAll + "," +
                        "dt_Change_datetime='" + UTR.changeDatetime + "' " +
                        "WHERE i_title_id = 0x" + UTR.titleId.ToString("X8") + " AND bi_user_puid = 0x" + UTR.puid.ToString("X16");
                }

                ws.ClearParameters();
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(UTR.puid);
                ws.CommandSql = sql;

                FieldsAffected = ws.ExecuteNonQuery();
                return (FieldsAffected == 1);
            }
        }

        /// <summary>
        /// Removes all user trust ratings for a given title from the database
        /// </summary>
        /// <param name="titleId"></param>
        public static void ClearUserTrustRatings(uint titleId)
        {
            ExecuteSQLNonQuery("DELETE " +
                        "FROM dbo.t_user_trust_ratings " +
                        "WHERE i_title_id = 0x" + titleId.ToString("X8"), null);
        }

        /// <summary>
        /// Get the SQL server UTC Date
        /// </summary>
        /// <returns></returns>
        public static DateTime GetUTCDate()
        {
            DateTime ret = DateTime.MinValue;
            string sql = "SELECT GETUTCDATE()";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        ret = r.GetDateTime(0);
                    }
                    r.Close();

                    return ret;
                }
            }
        }

        /// <summary>
        /// Returns whether a specific offer exists.
        /// </summary>
        public static bool DoesOfferExist(ulong offerId)
        {
            bool exist = false;
            string sql = "SELECT bi_offer_id FROM dbo.t_offers WHERE bi_offer_id = 0x" + offerId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Returns whether a specific privilege exists.
        /// </summary>
        public static bool DoesPrivilegeExist(byte privilegeId)
        {
            bool exist = false;
            string sql = "SELECT ti_privilege_id FROM dbo.t_privileges WHERE ti_privilege_id = 0x" + privilegeId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Returns whether a specific privilege set exists.
        /// </summary>
        public static bool DoesPrivilegeSetExist(ushort privilegeSetId)
        {
            bool exist = false;
            string sql = "SELECT si_privilege_set_id FROM dbo.t_privilege_set WHERE si_privilege_set_id = 0x" + privilegeSetId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Returns whether a specific service-privilege set exists.
        /// </summary>
        public static bool DoesServicePrivilegeSetExist(ushort servicePrivilegeSetId)
        {
            bool exist = false;
            string sql = "SELECT si_service_privilege_set_id FROM dbo.t_service_privilege_set WHERE si_service_privilege_set_id = 0x" + servicePrivilegeSetId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Returns whether a specific service exists.
        /// </summary>
        public static bool DoesServiceExist(uint serviceId)
        {
            bool exist = false;
            string sql = "SELECT i_service_id FROM dbo.t_services WHERE i_service_id = 0x" + serviceId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Returns whether a specific service set exists.
        /// </summary>
        public static bool DoesServiceSetExist(ushort serviceSetId)
        {
            bool exist = false;
            string sql = "SELECT si_service_set_id FROM dbo.t_service_set WHERE si_service_set_id = 0x" + serviceSetId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Returns whether a specific service exists.
        /// </summary>
        public static bool DoesSiteExist(uint siteId)
        {
            bool exist = false;
            string sql = "SELECT i_site_id FROM dbo.t_sites WHERE i_site_id = 0x" + siteId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Returns whether a machine exists.
        /// </summary>
        public static bool DoesMachineExist(ulong machineId)
        {
            bool exist = false;
            string sql = "SELECT bi_machine_puid FROM dbo.t_machines WHERE bi_machine_puid = 0x" + machineId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(machineId);
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }


        /// <summary>
        /// Returns whether a machine exists, based on console id (XE.12341234etc or such).
        /// </summary>
        public static bool DoesMachineExist(string consoleId, byte[] certHash)
        {
            if (consoleId.ToLower().StartsWith("xe.")) //xbox360 looks in a different place now
            {
                if (certHash==null)
                {
                    object ret = ExecuteSQLScalar("select vc_console_id from t_machine_xenon_keys where vc_console_id='" + consoleId.Replace("'", "''") + "'", consoleId);
                    return ret != null;
                }
                else
                {
                    object ret = ExecuteSQLScalar("select vc_console_id from t_machine_xenon_keys where vc_console_id='" + consoleId.Replace("'", "''") + "' and bin_cert_hash=0x"+Hexer.tohex(certHash), consoleId);
                    return ret != null;
                }
            }
            else
            {
                object ret = ExecuteSQLScalar("select vc_gamertag from t_user_names where vc_gamertag='" + consoleId.Replace("'", "''") + "'", consoleId);
                return ret != null;
            }
        }

        /// <summary>
        /// Returns whether a pc machine account exists.
        /// </summary>
        public static bool DoesPCMachineExist(byte []voucherHash, ulong pcId)
        {
            string sql = "select bi_machine_puid from dbo.t_pc_accounts where bin_voucher_hash=0x"+Hexer.tohex(voucherHash)+" and b_pc_id=0x"+string.Format("{0:X}",pcId);

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(TokendbWS.HashVoucherBytes(voucherHash));
                ws.CommandSql = sql;

                return (ws.ExecuteScalar() != null);
            }
        }

        public static bool DoesWMMachineExist(String deviceId, ulong machineId)
        {
            String sql = String.Format(
                "select bi_machine_puid from dbo.t_wm_machines where bi_machine_puid=0x{0:X}",
                machineId);

            using(WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(deviceId);
                ws.CommandSql = sql;

                return (ws.ExecuteScalar() != null);
            }
        }

        /// <summary>
        /// Returns whether a specific curfew exists.
        /// </summary>
        public static bool DoesCurfewExist(byte countryId)
        {
            bool exist = false;
            string sql = "SELECT ti_country_id FROM dbo.t_curfew_privilege_set_restrictions WHERE ti_country_id = 0x" + countryId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Returns whether a specific country exists.
        /// </summary>
        public static bool DoesCountryExist(byte countryId)
        {
            bool exist = false;
            string sql = "SELECT ti_country_id FROM dbo.t_countries WHERE ti_country_id = 0x" + countryId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Returns whether a specific country set exists.
        /// </summary>
        public static bool DoesCountrySetExist(ushort countrySetId)
        {
            bool exist = false;
            string sql = "SELECT si_country_set_id FROM dbo.t_country_set WHERE si_country_set_id = 0x" + countrySetId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Returns whether a specific culture exists.
        /// </summary>
        public static bool DoesCultureExist(int cultureId)
        {
            bool exist = false;
            string sql = "SELECT i_culture_id FROM dbo.t_cultures WHERE i_culture_id = 0x" + cultureId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Returns whether a specific beta group exists.
        /// </summary>
        public static bool DoesBetaGroupExist(System.Guid guid)
        {
            bool exist = false;
            string sql = "SELECT uid_group_id FROM dbo.t_beta_group WHERE uid_group_id = '"+guid+"'";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(guid);
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Returns whether a specific subscription family exists.
        /// </summary>
        public static bool DoesSubscriptionFamilyExist(System.Guid guid)
        {
            bool exist = false;
            string sql = "SELECT guid_subscription_family FROM dbo.t_subscription_family WHERE guid_subscription_family = '"+guid+"'";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Returns whether a specific service type mapping exists.
        /// </summary>
        public static bool DoesServiceTypeMappingExist(ushort stmId)
        {
            bool exist = false;
            string sql = "SELECT si_service_type_mapping_id FROM dbo.t_service_type_mapping WHERE si_service_type_mapping_id = 0x" + stmId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        /// <summary>
        /// Builds list of services and info about them from t_service and t_service_instances tables
        /// </summary>
        /// <returns>True if data found</returns>
        public static ServiceInfo[] GetServices()
        {
            ServiceInfo[] serviceInfoArray = null;
            int prevServiceID = 0;
            int curIndex = 0;
            ArrayList serviceInfo = new ArrayList(32);  // array of ServiceInfo objects
            ArrayList serviceInstances = new ArrayList(32);
            string sql = "SELECT tsi.*, ts.* FROM t_service_instances tsi INNER JOIN t_services ts ON tsi.i_service_id = ts.i_service_id";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader dr = ws.Execute())
                {
                    while (dr.Read())
                    {
                        int serviceID = (int)dr.GetInt32(dr.GetOrdinal("i_service_id"));

                        // If new service, add to ServiceInfo
                        if (serviceID != prevServiceID)
                        {
                            // Make array, add to previous object
                            if (serviceInstances.Count > 0)
                            {
                                ServiceInfo infoObj = (ServiceInfo)serviceInfo[curIndex];
                                infoObj.Instances = (ServiceInfoInstance[])serviceInstances.ToArray(typeof(ServiceInfoInstance));
                                serviceInstances.Clear();
                            }
                            ServiceInfo info = new ServiceInfo();
                            info.ServiceID = serviceID;
                            info.Description = (string)dr.GetString(dr.GetOrdinal("vc_description"));
                            info.MachineOnly = (int)dr.GetInt32(dr.GetOrdinal("i_machine_only"));
                            serviceInfo.Add(info);

                            prevServiceID = serviceID;
                            curIndex = serviceInfo.Count - 1;
                        }

                        // Add instance
                        ServiceInfoInstance si = new ServiceInfoInstance();
                        si.TitleID = (int)dr.GetInt32(dr.GetOrdinal("i_title_id"));
                        si.TitleVersion = (int)dr.GetInt32(dr.GetOrdinal("i_title_version"));
                        si.TitleRegion = (int)dr.GetInt32(dr.GetOrdinal("i_title_region"));
                        si.SiteID = (int)dr.GetInt32(dr.GetOrdinal("i_site_id"));
                        si.Port = (int)dr.GetInt32(dr.GetOrdinal("i_port"));
                        si.ServiceAvailable = (int)dr.GetInt32(dr.GetOrdinal("i_service_available"));
                        serviceInstances.Add(si);
                    }

                    dr.Close();

                    // Make array, add to previous object
                    if (serviceInstances.Count > 0)
                    {
                        ServiceInfo infoObj = (ServiceInfo)serviceInfo[curIndex];
                        infoObj.Instances = (ServiceInfoInstance[])serviceInstances.ToArray(typeof(ServiceInfoInstance));
                        serviceInstances.Clear();
                    }

                    if (serviceInfo.Count > 0)
                    {
                        serviceInfoArray = (ServiceInfo[])serviceInfo.ToArray(typeof(ServiceInfo));
                    }

                    return serviceInfoArray;
                }
            }
        }

        public static void SetContentAccessTimes(uint titleId, ulong userPuid, DateTime accessTime)
        {
            DateTime[] dt = new DateTime[32];
            for (int i = 0; i < 32; i++) dt[i] = accessTime;

            SetContentAccessTimes(titleId, userPuid, dt);
        }

        public static void SetContentAccessTimes(uint titleId, ulong userPuid, DateTime[] accessTimes)
        {
            // validate quickly
            if (accessTimes == null)
            {
                accessTimes = new DateTime[32];
                for (int i = 0; i < 32; i++) accessTimes[i] = DateTime.MinValue;
            }
            if (accessTimes.Length != 32)
                throw new ApplicationException("accessTimes must contain only 32 DateTime entries.");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                // remove the old row
                string sql = "delete from t_user_title_enumeration_times where bi_user_puid = " + userPuid.ToString() +
                    " and i_title_id = " + titleId.ToString();

                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                ws.ExecuteNonQuery();

                // add a new row
                sql = "insert into t_user_title_enumeration_times (bi_user_puid, i_title_id, ";
                for (int i = 0; i < 31; i++) sql += "dt_last_access" + (i + 1).ToString() + ", ";
                sql += "dt_last_access32) values (" + userPuid.ToString() + ", " + titleId.ToString() + ", ";
                for (int i = 0; i < 31; i++) sql += "'" + accessTimes[i].ToString() + "', ";
                sql += "'" + accessTimes[31].ToString() + "')";

                ws.ClearParameters();
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                int rows = ws.ExecuteNonQuery();
                if (rows != 1)
                    throw new ApplicationException("Unexpected # rows affected (" + rows.ToString() + ") in SetContentAccessTimes()");
            }
        }

        public static DateTime[] GetContentAccessTimes(uint titleId, ulong userPuid)
        {
            DateTime[] dt = null;
            string sql = "select * from t_user_title_enumeration_times where bi_user_puid = " + userPuid.ToString() +
                        " and i_title_id = " + titleId.ToString();

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    while (r.Read())
                    {
                        dt = new DateTime[32];
                        for (int i = 0; i < 32; i++)
                            dt[i] = r.GetDateTime(r.GetOrdinal("dt_last_access" + (i + 1).ToString()));
                    }
                    r.Close();

                    return dt;
                }
            }
        }

        public static LockoutInfo[] GetLockoutList(ulong userPuid)
        {
            ArrayList results = new ArrayList();
            string sql = "select bi_user_puid, bi_lockout_puid, dt_added, si_hash_bucket, dt_change_datetime from t_xprof_lockout_lists where bi_user_puid = " + userPuid.ToString();

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                using (WstDataReader reader = ws.Execute())
                {
                    while (reader.Read())
                    {
                        LockoutInfo info = new LockoutInfo();

                        info.UserPuid = (ulong)reader.GetInt64(0);
                        info.LockoutPuid = (ulong)reader.GetInt64(1);
                        info.Added = reader.GetDateTime(2);
                        info.HashBucket = reader.GetInt16(3);
                        info.Changed = reader.GetDateTime(4);

                        results.Add(info);
                    }
                    reader.Close();

                    return (LockoutInfo[])results.ToArray(typeof(LockoutInfo));
                }
            }
        }

        /// <summary>
        /// This function will return the tier to which the user currently has a subscription.
        /// </summary>
        /// <param name="userPuid">The user puid</param>
        /// <returns>The tier of the base subscription to which this user is subscribed</returns>
        public static byte GetUserTier(ulong userPuid)
        {
            int tier = 0;
            // Copied from p_xkdc_get_user_authorization_and_privileges.sql:
            //        SELECT TOP 1
            //            @i_tier_id = b.i_tier_id
            //        FROM
            //            dbo.t_subscriptions s
            //        INNER JOIN
            //            dbo.t_base_offers b
            //        ON
            //            (b.bi_offer_id = s.bi_offer_id)
            //        WHERE
            //            s.bi_primary_puid = @bi_user_puid
            //            AND s.i_subscription_status_id in (1,2,3,4)
            //            AND s.dt_start_date <= @dt_now
            //            AND s.dt_end_date > @dt_now
            //        ORDER BY
            //            s.i_subscription_status_id ASC,
            //            b.i_tier_id DESC
            //
            // We will do something like this.

            // Sort in descending order
            string sql = "select i_tier_id from t_base_offers inner join t_subscriptions on t_subscriptions.bi_offer_id = t_base_offers.bi_offer_id " +
                    " where t_subscriptions.bi_primary_puid = " + ((long)userPuid).ToString() + " and i_subscription_status_id = 1 order by t_base_offers.i_tier_id desc";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    tier = (int)ret;
                }

                return (byte)tier;
            }
        }

        /// <summary>
        /// This function will subscribe a user to a base subscription which matches the requested tier.
        /// </summary>
        /// <param name="userPuid">The user puid</param>
        /// <param name="tier">The requested tier.</param>
        public static void SetUserTier(ulong userPuid, byte tier)
        {
            ulong offerId = 0;
            switch (tier)
            {
                // xbox silver
                case 3: offerId = Offers.GetBaseOfferId(Offers.BaseOffers.SilverFreeTrial);
                    break;

                // xbox gold 12 month prepaid offer
                case 6: offerId = Offers.GetBaseOfferId(Offers.BaseOffers.GoldPP1Year);
                    break;

                // this is an error condition
                default:
                    throw new ApplicationException("Invalid tier: " + tier.ToString());
            }

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                // delete any previous base offer subscriptions that this user had
                string sql = "delete from t_subscriptions where bi_primary_puid = " + ((long)userPuid).ToString() +
                    " and i_subscription_status_id = 1 and dt_start_date <= getutcdate() and dt_end_date > getutcdate()";

                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                ws.ExecuteNonQuery();

                // add a row to the subscription table for this user/offer combination
                sql = "insert into t_subscriptions (bi_primary_puid, bi_offer_id, i_instances, vc_svc_instance_id, i_puid_is_machine, dt_start_date, " +
                " dt_end_date, i_subscription_status_id, i_transaction_flags) " +
                " values ( " + ((long)userPuid).ToString() + ", " + ((long)offerId).ToString() + ", 1, '', 0, '" + DateTime.Now.AddYears(-1).ToString() + "', '" + DateTime.Now.AddYears(1).ToString() +
                "', 1, 0)";

                ws.ClearParameters();
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                ws.ExecuteNonQuery();
            }
        }


        /// <summary>
        /// Checks to see if the user/offer combination has an entry in the dbo.t_user_licenses table
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="offerId"></param>
        /// <returns></returns>
        public static bool UserHasLicense(ulong userPuid, ulong offerId)
        {
            int count = 0;
            string sql = "select count(*) from dbo.t_user_licenses where bi_user_id = @bi_user_puid and bi_offer_id = @bi_offer_id";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@bi_offer_id", offerId);

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    count = (int)ret;
                }

                return (count > 0);
            }
        }

        public static int GetMachineTrialCount(ulong machinePuid)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.StoredProc = "dbo.p_xuacs_get_trial_count";
                ws.SetHashVal(machinePuid);

                ws.AddParameter("@bi_machine_id", (long)machinePuid);
                ws.AddParameter(ParamType.OUTPUT, "@@i_trial_count", (int)0);
                ws.ExecuteNonQuery();

                int trialCount = ws.GetIntParameter("@@i_trial_count");
                return trialCount;
            }
        }

        public static int GetMigrationStatus(ulong userPuid)
        {
            int retval = 0;
            string sql = "select i_migration_status from t_xenon_migration_queue where bi_user_puid = 0x" + userPuid.ToString("X");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    retval = (int)ret;
                }
                else
                    throw new Exception("Migration row could not be found in t_xenon_migration_queue for user 0x" + userPuid.ToString("X"));

                return retval;
            }
        }

        /// <summary>
        ///  Load all of the friend records for a given user. This is used to
        ///  bulk load friend by private\server\presence\test\setupstress. And
        ///  anyone else who might need to manually validate friend data in the
        ///  database
        /// </summary>
        public static FriendRecord[] LoadFriends(ulong puid)
        {
            FriendRecord[] records = null;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(puid);
                ws.StoredProc = "dbo.p_pres_load_offline";

                ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                ws.AddParameter("@bi_user_puid", puid);

                using (WstDataReader r = ws.Execute())
                {
                    // get count first
                    int friendCount = 0;
                    if (r.Read())
                    {
                        friendCount = r.GetInt32(0);
                    }
                    records = new FriendRecord[friendCount];

                    int i = 0;
                    while (r.Read())
                    {
                        records[i].BuddyId = (ulong)r.GetInt64(0);
                        records[i].Status = (uint)r.GetInt32(1);
                        i++;
                    }

                    r.Close();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }

                    return records;
                }
            }
        }

        public static GamerTagChange[] GetGamerTagChanges(ulong puid)
        {
            ArrayList results = new ArrayList();
            string sql = "select vc_old_gamertag, vc_new_gamertag, ti_reason, dt_timestamp, vc_ip_address " +
                         "from t_user_gamertag_history where bi_user_puid = 0x" + puid.ToString("x") + " order by dt_timestamp DESC";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(puid);
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    while (r.Read())
                    {
                        GamerTagChange change = new GamerTagChange(
                            r.IsDBNull(0) ? string.Empty : r.GetString(0),
                            r.IsDBNull(1) ? string.Empty : r.GetString(1),
                            (DateTime)r.GetDateTime(3),
                            (byte) r.GetByte(2) == 2, // HistoryReason.Purchased
                            r.IsDBNull(4) ? string.Empty : r.GetString(4)
                        );

                        results.Add(change);
                    }

                    r.Close();

                    return (GamerTagChange[])results.ToArray(typeof(GamerTagChange));
                }
            }
        }

        public static PassportChange[] GetPassportChanges(ulong puid)
        {
            ArrayList results = new ArrayList();
            string sql = "select bi_old_passport_puid, bi_new_passport_puid, ti_reason, dt_timestamp, vc_ip_address " +
                         "from t_user_passport_history where bi_user_puid = 0x" + puid.ToString("x") + " order by dt_timestamp DESC";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(puid);
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    while (r.Read())
                    {
                        PassportChange change = new PassportChange(
                            r.IsDBNull(0) ? 0 : (ulong)r.GetInt64(0),
                            r.IsDBNull(1) ? 0 : (ulong)r.GetInt64(1),
                            (DateTime)r.GetDateTime(3),
                            (byte)r.GetByte(2),
                            r.IsDBNull(4) ? string.Empty : r.GetString(4)
                        );

                        results.Add(change);
                    }

                    r.Close();

                    return (PassportChange[])results.ToArray(typeof(PassportChange));
                }
            }
        }

        public static bool DoesMusicNetAccountExist(ulong puid)
        {
            int count = 0;
            string sql = "select count(*) from t_user_musicnet_accounts where bi_user_puid = 0x" + puid.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(puid);
                ws.CommandSql = sql;

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    count = (int)ret;
                }

                return count == 1;
            }
        }

        /// <summary>
        /// Returns true if Xbox1 offer is visible on the console
        /// </summary>
        /// <param name="expectedOfferId">OfferID we are looking for</param>
        /// <param name="countryId">Country ID of offer</param>
        /// <param name="titleId">TitleId for Offer</param>
        /// <returns></returns>
        public static bool IsOfferVisible(ulong expectedOfferId, uint countryId, uint titleId)
        {
            bool bRet = false;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.StoredProc = "dbo.p_xbos_enumerate";

                ws.AddParameter("@countryid", countryId);
                ws.AddParameter("@titleid", titleId);
                ws.AddParameter("@offeringtype", -1);
                ws.AddParameter("@descriptionindex", 0);
                ws.AddParameter("@bitfilter", -1);
                ws.AddParameter("@esrbrating", 0);

                using (WstDataReader r = ws.Execute())
                {
                    while (r.Read())
                    {
                        ulong retrievedOfferId = (ulong)r.GetInt64(0);
                        if (retrievedOfferId == expectedOfferId)
                        {
                            bRet = true;  //our offer's in the DB, as is expected.
                            break;
                        }
                    }

                    r.Close();
                    return bRet;
                }
            }
        }

        //looks up a ConsoleID (t_machines' "gamertag") for a machine puid
        static public string LookupConsoleIDFromMachineID(ulong id)
        {
            //lookup console id
            WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE);
            ws.PartitionType = Microsoft.Webstore.WstClient.WstPartitionType.Logical;
            ws.SetHashVal(id);

            long signedID = (long)id; //ms sql has a bug, apparently it can't handle "big int" as unsigned for large values
            ws.CommandSql = "SELECT vc_serial_num FROM t_machines WHERE bi_machine_puid=" + signedID;
            object qres = ws.ExecuteScalar();

            string cid = "";
            if (qres == null)
            {
                Global.RO.Debug("Could not find consoleID for machineID " + id + " in uodb t_machines.");
            }
            else
            {
                cid = (string)qres;
                Global.RO.Debug("Found consoleID for machineID " + id + ": cid=" + cid);
            }

            return cid;
        }

        //looks up a MachineID (t_user_names) given a machine's "gamertag" (SN.blah or XE.blah etc)
        //if more than one console with the same ID is found, this will throw.
        static public ulong LookupMachineIDFromConsoleID(string consoleId)
        {
            return LookupMachineIDFromConsoleID(consoleId, (byte[])null);
        }

        //looks up a machine puid from a console id.  If certHash is null and more than one are found, this will throw.
        static public ulong LookupMachineIDFromConsoleID(string consoleId, byte []certHash)
        {
            ulong puid=0;

            if (consoleId.ToLower().StartsWith("xe.")) //normally xbox360 looks in a different place now
            {
                if (certHash!=null)
                {
                    object ret=ExecuteSQLScalar("select bi_machine_puid from t_machine_xenon_keys where vc_console_id='"+consoleId.Replace("'","''")+"' and bin_cert_hash=0x"+ServerTestFramework.Utilities.Hexer.tohex(certHash), consoleId);
                    if (ret==null)
                    {
                        throw new RowDoesNotExistException("Could not find machineID for \""+consoleId+"\" in uodb t_machine_xenon_keys");
                    }

                    puid=(ulong)(long)ret;
                }
                else
                {
                    int count=(int)ExecuteSQLScalar("select count(*) from t_machine_xenon_keys where vc_console_id='"+consoleId.Replace("'","''")+"'", consoleId);
                    if (count==0)
                    {
                        //allow it to fall through to the legacy case
                    }
                    else if (count>1)
                    {
                        throw new System.Exception("More than one consoles with the same consoleID("+consoleId+") were found.  You must provide certHash to differentiate between them.");
                    }
                    else
                    {
                        object ret=ExecuteSQLScalar("select bi_machine_puid from t_machine_xenon_keys where vc_console_id='"+consoleId.Replace("'","''")+"'", consoleId);
                        puid=(ulong)(long)ret;
                    }
                }
            }

            if (puid==0) //non-xbox360 or legacy xbox360
            {
                object ret=ExecuteSQLScalar("SELECT bi_user_puid FROM t_user_names WHERE vc_gamertag='"+consoleId.Replace("'","''")+"'", consoleId);
                if (ret==null)
                {
                    throw new RowDoesNotExistException("Could not find machineID for \""+consoleId+"\" in uodb t_user_names");
                }

                return (ulong)(long)ret;
            }

            return puid;
        }

        //looks up a machine puid from a console id.  If scode is null and more than one are found, this will throw.
        static public ulong LookupMachineIDFromConsoleID(string consoleId, string scode)
        {
            ulong puid=0;

            if (consoleId.ToLower().StartsWith("xe.")) //normally xbox360 looks in a different place now
            {
                if (!(scode==null || scode==""))
                {
                    //convert scode to cert hash bytes (note that the scode is a subset of the cert hash)
                    string rawSCode=scode.Replace("-", "").Trim();
                    byte []certHashPartial=Hexer.unhex(rawSCode);
                    System.Array.Resize(ref certHashPartial, 7); //8th byte is a checksum, truncate it.  ideally we should verify it here; maybe someday.

                    //
                    object ret=ExecuteSQLScalar("select bi_machine_puid from t_machine_xenon_keys where vc_console_id='"+consoleId.Replace("'","''")+"' and substring(bin_cert_hash, 0, 8)=0x"+ServerTestFramework.Utilities.Hexer.tohex(certHashPartial), consoleId);
                    if (ret==null)
                    {
                        throw new RowDoesNotExistException("Could not find machineID for \""+consoleId+"\" in uodb t_machine_xenon_keys");
                    }

                    puid=(ulong)(long)ret;
                }
                else
                {
                    int count=(int)ExecuteSQLScalar("select count(*) from t_machine_xenon_keys where vc_console_id='"+consoleId.Replace("'","''")+"'", consoleId);
                    if (count==0)
                    {
                        //allow it to fall through to the legacy case
                    }
                    else if (count>1)
                    {
                        throw new System.Exception("More than one consoles with the same consoleID("+consoleId+") were found.  You must provide scode to differentiate between them.");
                    }
                    else
                    {
                        object ret=ExecuteSQLScalar("select bi_machine_puid from t_machine_xenon_keys where vc_console_id='"+consoleId.Replace("'","''")+"'", consoleId);
                        puid=(ulong)(long)ret;
                    }
                }
            }

            if (puid==0) //non-xbox360 or legacy xbox360
            {
                object ret=ExecuteSQLScalar("SELECT bi_user_puid FROM t_user_names WHERE vc_gamertag='"+consoleId.Replace("'","''")+"'", consoleId);
                if (ret==null)
                {
                    throw new RowDoesNotExistException("Could not find machineID for \""+consoleId+"\" in uodb t_user_names");
                }

                return (ulong)(long)ret;
            }

            return puid;
        }

        static public ulong LookupMachineIDFromWMDeviceID(string wmDeviceID)
        {
	    ulong puid = 0;
            using (WSClient ws = new WSClient( ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
               ws.StoredProc = "dbo.p_wm_get_machines";
               ws.SetHashVal(wmDeviceID);
               ws.AddParameter("@vc_wmdevice_id", wmDeviceID);
              
               using (WstDataReader r = ws.Execute())
               {
                   if (r.Read())
                   {
                      puid = (ulong)r.GetInt64(0);
                   }
                   r.Close();
               }
            }
            if (puid==0)
            {
               throw new RowDoesNotExistException("Could not find machineID for \""+wmDeviceID+"\" in uodb t_wm_machines");
            }

            return puid;
        }

        //
        static public void DeleteFromXbox1UserKey(string cid)
        {
            //we'll be trying all partitions of each table to be on the safe side
            uint rowsHit = 0;

            WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE);
            ws.PartitionType = Microsoft.Webstore.WstClient.WstPartitionType.Physical;

            if (cid.Length > 0)
            {
                ws.CommandSql = "DELETE FROM t_user_keys WHERE vc_gamertag='" + cid + "'";
                for (uint p = 0; p < ws.PhysicalPartitions; ++p)
                {
                    ws.PhysicalPartition = (int)p;
                    rowsHit += (uint)ws.ExecuteNonQuery();
                }

                System.Threading.Thread.Sleep(500); //data could be on diff partitions, meaning the referance constraint may need a moment to update
            }
        }

        //
        static public void DeleteFromXenonUserKey(string cid)
        {
            //we'll be trying all partitions of each table to be on the safe side
            uint rowsHit = 0;

            WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE);
            ws.PartitionType = Microsoft.Webstore.WstClient.WstPartitionType.Physical;

            if (cid.Length > 0)
            {
                ws.CommandSql = "DELETE FROM t_xenon_user_keys WHERE vc_gamertag='" + cid + "'";
                for (uint p = 0; p < ws.PhysicalPartitions; ++p)
                {
                    ws.PhysicalPartition = (int)p;
                    rowsHit += (uint)ws.ExecuteNonQuery();
                }

                System.Threading.Thread.Sleep(500); //data could be on diff partitions, meaning the referance constraint may need a moment to update
            }
        }

        //
        static public void ZeroFromXbox1UserKey(string cid)
        {
            //we'll be trying all partitions of each table to be on the safe side
            uint rowsHit = 0;

            WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE);
            ws.PartitionType = Microsoft.Webstore.WstClient.WstPartitionType.Physical;

            if (cid.Length > 0)
            {
                ws.CommandSql = "update  t_user_keys set bin_key = 0x0 WHERE vc_gamertag='" + cid + "'";
                for (uint p = 0; p < ws.PhysicalPartitions; ++p)
                {
                    ws.PhysicalPartition = (int)p;
                    rowsHit += (uint)ws.ExecuteNonQuery();
                }

                System.Threading.Thread.Sleep(500); //data could be on diff partitions, meaning the referance constraint may need a moment to update
            }
        }

        static public void ReleaseUserNames( string nameToFree, ulong machinePuid )
        {
            using ( WSClient ws = new WSClient( ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE ) )
            {
                ws.StoredProc = "dbo.p_xuacs_release_name";
                ws.SetHashVal( nameToFree );

                ws.AddParameter( "@vc_gamertag", nameToFree );
                ws.AddParameter( "@bi_puid", (Int64)machinePuid );

                ws.ExecuteNonQuery();
            }
        }

        //
        static public void ZeroFromXenonUserKey(string cid)
        {
            //we'll be trying all partitions of each table to be on the safe side
            uint rowsHit = 0;

            WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE);
            ws.PartitionType = Microsoft.Webstore.WstClient.WstPartitionType.Physical;

            if (cid.Length > 0)
            {
                ws.CommandSql = "update  t_xenon_user_keys set bin_key = 0x0 WHERE vc_gamertag='" + cid + "'";
                for (uint p = 0; p < ws.PhysicalPartitions; ++p)
                {
                    ws.PhysicalPartition = (int)p;
                    rowsHit += (uint)ws.ExecuteNonQuery();
                }

                System.Threading.Thread.Sleep(500); //data could be on diff partitions, meaning the referance constraint may need a moment to update
            }
        }

        //Makes uodb forget a machine exists (by machine id, console id will be looked up)
        static public void DeleteMachineAccount(ulong id)
        {
            MachineEditor me=MachineEditor.FromId(id);
            if (me.Exists)
            {
                me.CompletelyRemoveMachine();
            }
        }

        //grab the subscriptionInfo that has the matching offerid.
        private static SubscriptionInfo SelectFromSubscriptionInfos(SubscriptionInfo[] si, ulong offerid) {
            foreach (SubscriptionInfo subInfo in si) {
                if (((ulong) subInfo.offerId) == offerid) {
                    return subInfo;
                }
            }
            return null;
        }

        public static void UpdateAcceptedTOS(ulong userPuid, uint serviceType, DateTime newDate)
        {
            string sql =
                "update t_user_per_service_type_data " +
                "set dt_accepted_tos = '" + newDate.ToString() +
                "' where ti_service_type = " + serviceType + " and bi_user_puid = 0x" +
                userPuid.ToString("X");

            UodbWS.ExecuteSQLNonQuery(sql, userPuid);
        }

        public static string GetAcceptedTOS(ulong userPuid)
        {
            string tosDate = "";
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = "select convert(varchar(10),dt_accepted_tos,112) "
                                + "from t_user_per_service_type_data "
                                + "where bi_user_puid = "
                                + ((long)userPuid).ToString();
                WstDataReader reader = null;
                reader = ws.Execute();
                try
                {
                    while (reader.Read())
                    {
                        tosDate = reader[0].ToString();
                    }
                }
                finally
                {
                    if (reader != null)
                    {
                        reader.Close();
                    }
                }
            }
            return tosDate;
        }

        public static void UpdatePerServiceTypeSuspended(ulong userPuid, uint serviceType, DateTime newDate)
        {
            string sql =
                "update t_user_per_service_type_data " +
                "set dt_suspended_until = '" + newDate.ToString() +
                "' where ti_service_type = " + serviceType + " and bi_user_puid = 0x" +
                userPuid.ToString("X");

            UodbWS.ExecuteSQLNonQuery(sql, userPuid);
        }

        public static void DeleteMusicNetAccountRecord(ulong puid)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(puid);
                ws.CommandSql = "delete from t_user_musicnet_accounts where bi_user_puid = @user_puid";
                ws.AddParameter("@user_puid", puid);

                ws.ExecuteNonQuery();
            }
        }

        public static int GetSwitchUserCountryStatus(ulong userPuid, out uint hr)
        {
            int status = 0;
            hr = HResult.S_OK;
            string sql = "select ti_status_id, i_hresult from dbo.t_switch_user_country_queue WITH (NOLOCK) where bi_user_puid = @bi_user_puid order by dt_change_datetime DESC";
            
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        status = (int)r.GetByte(0);
                        if (!r.IsDBNull(1))
                            hr = (uint)r.GetInt32(1);
                    }
                    r.Close();
                }
            }

            return status;
        }

        /// <summary>
        /// Update new BIF field for switch user country queue
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="newUrl">new alternate url</param>
        public static void UpdateSwtichUserCountryQueueBIF(ulong userPuid, string newBIF)
        {
            string sql = "update dbo.t_switch_user_country_queue set vc_behavior_injection = @bif where bi_user_puid = @bi_user_puid";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@bif", newBIF);

                if (ws.ExecuteNonQuery() <= 0)
                    throw new UnexpectedTestResultException("UpdateSwtichUserCountryQueueBIF failed: no row has been changed.");
            }
        }

        /// <summary>
        /// Update the initiated time, to work around a block in p_xuacs_switch_user_country_record_intent
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="newInitiated">new initiated time</param>
        public static void UpdateSwtichUserCountryInitiatedTime(ulong userPuid, DateTime newInitiated)
        {
            string sql = "update dbo.t_switch_user_country_queue set dt_initiated = @newTime where bi_user_puid = @bi_user_puid and (dt_initiated > @newTime)";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@newTime", newInitiated);

                if (ws.ExecuteNonQuery() <= 0)
                    throw new UnexpectedTestResultException("UpdateSwtichUserCountryInitiatedTime failed: no row has been changed. UserPuid = 0x" + userPuid.ToString("X"));
            }
        }

        //////////////////////////////////////////////////////////////////////////////////////////////////////////////
        // Call back


        //Wait for XCBK to receive a callback.  When callbacks occur, the transaction flag for the
        //appropriate row in t_subscriptions is set to 0, and any other information is also updated appropriately.
        public static void WaitForCallback(ulong userPuid, ulong offerid, int maxRetries) {
            Global.RO.Info("Waiting for callback for user 0x{0:X}", userPuid);
            int retryCount = 0;
            SubscriptionInfo[] si = UodbWS.GetUserServiceIDs(userPuid);
            if ((SelectFromSubscriptionInfos(si, offerid)) == null) {
                throw new UnexpectedTestResultException("User does not have a subscription row with offerid " + offerid.ToString("X"));
            }
            while (SelectFromSubscriptionInfos(si, offerid).transactionFlag != 0 && retryCount < maxRetries)
            {
                retryCount++;
                si = UodbWS.GetUserServiceIDs(userPuid);

                //check only the one for your offerid.
                Global.RO.Info("Waiting for callback to set the transactionFlag to 0. Currently at {0}",
                               SelectFromSubscriptionInfos(si, offerid).transactionFlag);
                System.Threading.Thread.Sleep(1000);
            }

            if (SelectFromSubscriptionInfos(si, offerid).transactionFlag != 0)
                throw new UnexpectedTestResultException("Provision callback was not received.");
        }

        //use a default max retries.
        public static void WaitForCallback(ulong userPuid, ulong offerid) {
            WaitForCallback(userPuid, offerid, 60); //one retry/second--this waits a minute.
        }

        /// <summary>
        /// Wait 10 sec for billing queue removal and optionally wait 60 sec for callback.  NOTE:This expects
        /// only one subscription row, and will be unable to reliably wait if there are more than one.
        /// </summary>
        /// <param name="userPuid">the user puid</param>
        /// <param name="waitForCallbackCompletion">if wait callback</param>
        public static void WaitForQueueRemoval(ulong userPuid, bool waitForCallbackCompletion)
        {
            Global.RO.Info("Waiting for queue removal of user 0x{0:X}", userPuid);
            int c = 0;
            while (UodbWS.IsUserQueued(userPuid) && c < 100)
            {
                c++;
                System.Threading.Thread.Sleep(100);
            }
            if (UodbWS.IsUserQueued(userPuid))
                throw new UnexpectedTestResultException("User never left queued state.");

            if (waitForCallbackCompletion)
            {
                SubscriptionInfo[] si = UodbWS.GetUserServiceIDs(userPuid);
                if (si.Length != 1) {
                    Global.RO.Warn("Warning:Calling UodbWS.WaitForQueueRemoval when more than one subscription exists.(number of subscription rows: " + si.Length + ")");
                    Global.RO.Warn("Cannot decide which subscription to wait on.  Sleeping five seconds instead.");
                    System.Threading.Thread.Sleep(5000);
                } else {
                    //wait for the flag to clear on the only subscription in the table.
                    WaitForCallback(userPuid, (ulong) si[0].offerId);
                }
            }
        }

        public static void WaitForQueueRemoval( ulong userPuid, bool waitForCallbackCompletion, ulong offerId )
        {
            Global.RO.Info( "Waiting for queue removal of user 0x{0:X}", userPuid );
            int c = 0;
            while ( UodbWS.IsUserQueued( userPuid ) && c < 100 )
            {
                c++;
                System.Threading.Thread.Sleep( 100 );
            }
            if ( UodbWS.IsUserQueued( userPuid ) )
                throw new UnexpectedTestResultException( "User never left queued state." );

            if ( waitForCallbackCompletion )
            {
                SubscriptionInfo[] si = UodbWS.GetUserServiceIDs( userPuid, (long)offerId );
                if ( si.Length != 1 )
                {
                    Global.RO.Warn( "Warning:Calling UodbWS.WaitForQueueRemoval when more than one subscription exists.(number of subscription rows: " + si.Length + ")" );
                    Global.RO.Warn( "Cannot decide which subscription to wait on.  Sleeping five seconds instead." );
                    System.Threading.Thread.Sleep( 5000 );
                }
                else
                {
                    //wait for the flag to clear on the only subscription in the table.
                    WaitForCallback( userPuid, (ulong)si[0].offerId );
                }
            }
        }

        //Wait only to get out of the queue.
        public static void WaitForQueueRemoval(ulong userPuid)
        {
            WaitForQueueRemoval(userPuid, false);
        }

        //---------------------------------------------------------------
        // Create bulk users for stress testing

        // Be optimisitic ;)
        private static bool _ReserveNameCanCrypto = true;
        private static bool _ReserveNameShowStatus = true;

        // If we can't crypto, then we should attempt to create valid users with our own crypto
        // stuff. The problem is we need a decrypted (with the Master key) Key Encryption Key (kek)
        // for the environment we are using. To do this dynamically would require all the crypto
        // routines & steps. Thus, we will allow tests to set the decrypted KEK. If so done,
        // the users will have valid keys & PPA *with known rawkeys*. We can sign them in!
        public static byte[] ReserveName_KEK = null;
        public static int ReserveName_KEKVersion = 1;

        //calcKeyFromGamertagInsteadOfPuid paramter is temporary until we know for sure that uacs tests won't break using the gamertag method.  it should be removed then.
        public static void ReserveName(string gamerTag, ulong userPuid, ulong machinePuid, bool calcKeyFromGamertagInsteadOfPuid)
        {
            ReserveName(gamerTag, userPuid, machinePuid, ReserveName_KEK, ReserveName_KEKVersion, calcKeyFromGamertagInsteadOfPuid);
        }

        public static void ReserveName(string gamerTag, ulong userPuid, ulong machinePuid)
        {
            ReserveName(gamerTag, userPuid, machinePuid, ReserveName_KEK, ReserveName_KEKVersion);
        }

        public static void ReserveName(string gamerTag, ulong userPuid, ulong machinePuid, byte []kek, int kekVersion)
        {
            ReserveName(gamerTag, userPuid, machinePuid, kek, kekVersion, false);
        }

        //calcKeyFromGamertagInsteadOfPuid paramter is temporary until we know for sure that uacs tests won't break using the gamertag method.  it should be removed then.
        public static void ReserveName(string gamerTag, ulong userPuid, ulong machinePuid, byte []kek, int kekVersion, bool calcKeyFromGamertagInsteadOfPuid)
        {
            byte[] empty = new byte[] { 0, 0, 0, 0 };
            byte[] one = new byte[] { 1 };
            DateTime now = DateTime.Now;

            // xbox1 per-user stored encryption data
            byte[] xboxIV = null;
            byte[] encryptedXboxKey = null;
            byte[] rawXboxKey = null;
            byte[] xboxSPPA = null;
            byte[] xboxPPA = null;


            // xenon per-user stored encryption data
            byte[] xenonIV = null;
            byte[] encryptedXenonKey = null;
            byte[] rawXenonKey = null;
            byte[] xenonSPPA = null;
            byte[] xenonPPA = null;

            // Make the raw keys, which have a specific format that needs to match how
            // BulkUserSet does things.

            rawXboxKey = new byte[16];
            rawXenonKey = new byte[16];

            if (!calcKeyFromGamertagInsteadOfPuid) //puid way
            {
                // Keys are 16 bytes long.  Use PUID (8 bytes), pad with zeroes.
                byte[] puidbytes = BitConverter.GetBytes(userPuid);
                Array.Copy(puidbytes, 0, rawXboxKey, 0, puidbytes.Length);
                Array.Copy(puidbytes, 0, rawXenonKey, 0, puidbytes.Length);

                // Xbox key is the following, where N is the PUID:
                // [NN,NN,NN,NN,NN,NN,NN,NN,00,00,00,00,00,00,00,01]
                // Notice the 0x01 in the last byte.
                rawXboxKey[15] = 1;

                // Xenon key is the following, where N is the PUID:
                // [NN,NN,NN,NN,NN,NN,NN,NN,00,00,00,00,00,00,00,00]
                // Notice the 0x00 in the last byte.
                rawXenonKey[15] = 0;  // redundant for clarity
            }
            else //gamertag way
            {
                // Keys are 16 bytes long: GG GG GG GG GG GG GG GG GG GG GG GG GG GG GG XX
                // GG are characters from the lowercase gamertag (padded with 0's on the right side if needed)
                // XX = 1 for xbox key and 2 for xenon key
                rawXboxKey=ServerTestFramework.LiveService.Auth.AuthContext.CalculateKeyFromGamertag(gamerTag, false);
                rawXenonKey=ServerTestFramework.LiveService.Auth.AuthContext.CalculateKeyFromGamertag(gamerTag, true);
            }

            // Option 1
            // If KEK set, use it instead of decoding one properly from the UODB.
            // This is useful if you don't have the full crypto stuff set up. It's
            // a very special case used (probably) only by the XKDC tests.
            //
            if (kek != null)
            {
                // Generate keys and IV
                Ppa.GenerateKey(kek, rawXboxKey, out xboxIV, out encryptedXboxKey);
                Ppa.GenerateKey(kek, rawXenonKey, out xenonIV, out encryptedXenonKey);

                // Generate SPPA data
                xboxSPPA = Ppa.GenSppa1(gamerTag, rawXboxKey);
                xenonSPPA = Ppa.GenSppa1(gamerTag, rawXenonKey);

                // Generate PPA2 data
                xboxPPA = Ppa.GenPpa2(gamerTag, rawXboxKey);
                xenonPPA = Ppa.GenPpa2(gamerTag, rawXenonKey);

                if (_ReserveNameShowStatus)
                {
                    Global.RO.Info("ReserveName: using provided KEK (probably valid users!)");
                    _ReserveNameShowStatus = false;
                }

            }
            // Option 2
            // If KEK not set, let's attempt the crypto libraries. We can still generate
            // known keys, which is useful. This may fail, but that's OK.
            //
            else if (_ReserveNameCanCrypto)
            {
                try
                {
                    // This was moved from XConfig.Initialize, since it requires talking to the
                    // NPDB.  Initialize is called before the GUI window has popped, so the user
                    // experience when the connect call times out was bad.
                    // This call adds your computer to t_servers, which is needed for the crypto
                    // calls below.
                    Global.XEnv.InitializeTestServer();

                    kekVersion = KEKCryptoMgr.GetKeyVersion();

                    // rawXboxKey has already been created
                    KEKCryptoMgr.EncryptWithKEK(
                        kekVersion,
                        rawXboxKey,
                        out xboxIV,
                        out encryptedXboxKey);

                    KEKCryptoMgr.GenPPAforDBWrp(
                        gamerTag,
                        //(byte[]) rawXboxKey.Clone(),
                        rawXboxKey,
                        out xboxSPPA,
                        out xboxPPA);

                    // rawXenonKey has already been created
                    KEKCryptoMgr.EncryptWithKEK(
                        kekVersion,
                        rawXenonKey,
                        out xenonIV,
                        out encryptedXenonKey);

                    KEKCryptoMgr.GenPPAforDBWrp(
                        gamerTag,
                        //(byte[]) rawXenonKey.Clone(),
                        rawXenonKey,
                        out xenonSPPA,
                        out xenonPPA);

                    if (_ReserveNameShowStatus)
                    {
                        Global.RO.Info("ReserveName: using crypto libraries (valid users!)");
                        _ReserveNameShowStatus = false;
                    }

                }
                catch (Exception ex)
                {
                    //Global.RO.Debug("Cryto creation failed you have probably failed to setup crypto correctly please perform the following: \n" +
                    //    "1.) Install WSTClient from %drop%\\webstore40\\wsclientlib\\setup.exe\n" +
                    //    "2.) Register the crypto wrapper COM interface: REGSVR32 <STFPATH>\\CryptoWrapper.dll\n" +
                    //    "3.) Register the master private key for the environment: XKEYMGR removemk 1; XKEYMGR storemk MasterKeyV1.PRV\n" +
                    //    "4.) Restart current ServerTestFramework AppDomain (STFRunner, BulkUsers, etc.)\n");
                    // Global.RO.Debug("Crypto exception was: " + ex.ToString());
                    _ReserveNameCanCrypto = false;

                    if (_ReserveNameShowStatus)
                    {
                        Global.RO.Warn("ReserveName: failed to use crypto libraries, exception message: {0}", ex.Message);
                        Global.RO.Debug("Exception is: " + ex.ToString());
                        _ReserveNameShowStatus = false;
                    }
                }
            }

            // Option 3
            // If KEK not set and attempt at crypto failed, then we'll just create
            // dummy values. Too bad for you.
            if (null == xboxIV)
            {
                xboxIV = empty;
                encryptedXboxKey = one;
                rawXboxKey = empty;
                xboxSPPA = empty;
                xboxPPA = empty;
                kekVersion = 0;

                if (_ReserveNameShowStatus)
                {
                    Global.RO.Info("ReserveName: using fake key data (invalid users!)");
                    _ReserveNameShowStatus = false;
                }
            }

            if (null == xenonIV)
            {
                xenonIV = empty;
                encryptedXenonKey = one;
                rawXenonKey = empty;
                xenonSPPA = empty;
                xenonPPA = empty;
                kekVersion = 0;

                if (_ReserveNameShowStatus)
                {
                    Global.RO.Info("ReserveName: using fake key data (invalid users!)");
                    _ReserveNameShowStatus = false;
                }
            }

            // we set a non empty bin_key to make sure that nobody takes our name
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.StoredProc = "dbo.p_xuacs_reserve_gamertag";
                ws.SetHashVal(gamerTag);

                ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                ws.AddParameter("@vc_gamertag", gamerTag);
                ws.AddParameter("@bi_puid", userPuid);
                ws.AddParameter("@i_kek_version", kekVersion);
                ws.AddParameter("@bin_xbox_key", encryptedXboxKey);
                ws.AddParameter("@bin_xbox_iv", xboxIV);
                ws.AddParameter("@bin_xbox_sppa", xboxSPPA);
                ws.AddParameter("@bin_xbox_ppa", xboxPPA);
                ws.AddParameter("@bin_xenon_key", encryptedXenonKey);
                ws.AddParameter("@bin_xenon_iv", xenonIV);
                ws.AddParameter("@bin_xenon_sppa", xenonSPPA);
                ws.AddParameter("@bin_xenon_ppa", xenonPPA);
                ws.AddParameter("@dt_expires", now.AddMinutes(10));
                ws.AddParameter("@bi_machine_puid", (Int64)machinePuid);
                ws.AddParameter("@si_hash_bucket", ws.Partition);

                ws.Command.CommandTimeout = 30;
                ws.ExecuteNonQuery();

                uint hr = (uint)ws.GetIntParameter("@ret");
                if (HResult.Failed(hr))
                {
                    throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                }
            }
        }

        public static void CreateUserDirect(string gamerTag, ulong userPuid, ulong machinePuid, ulong offerId, byte countryCode)
        {
            CreateUserDirectExt(gamerTag, userPuid, machinePuid, offerId, countryCode, 0);
        }

        public static void CreateSubscriptionForNewUser(ulong userId, ulong offerId, string serviceInstanceId)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.SetHashVal((long)userId);
                ws.StoredProc = "dbo.p_xbos_create_subscription_for_new_user";

                // intput and output params
                ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);
                ws.AddParameter(ParamType.INPUT, "@bi_user_puid", userId);
                ws.AddParameter(ParamType.INPUT, "@bi_offer_id", offerId);
                ws.AddParameter(ParamType.INPUT, "@vc_service_instance_id", serviceInstanceId, serviceInstanceId.Length);
                ws.AddParameter(ParamType.INPUT, "@si_hash_bucket", ws.Partition);

                // call the procedure
                ws.ExecuteNonQuery();

                uint hr = (uint)ws.GetIntParameter("@RETVAL");
                if (HResult.Failed(hr))
                {
                    throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                }
            }
        }

        public static void CreateSubscriptionForNewUser(ulong userId, ulong offerId, string serviceInstanceId, System.Guid offerInstance, System.Guid offerGuid)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.SetHashVal((long)userId);
                ws.StoredProc = "dbo.p_xbos_create_subscription_for_new_user";

                // intput and output params
                ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);
                ws.AddParameter(ParamType.INPUT, "@bi_user_puid", userId);
                ws.AddParameter(ParamType.INPUT, "@bi_offer_id", offerId);
                ws.AddParameter(ParamType.INPUT, "@vc_service_instance_id", serviceInstanceId, serviceInstanceId.Length);
                ws.AddParameter(ParamType.INPUT, "@si_hash_bucket", ws.Partition);
                ws.AddParameter(ParamType.INPUT, "@uid_catalogOfferId", offerGuid);
                ws.AddParameter(ParamType.INPUT, "@uid_catalogOfferInstanceId", offerInstance);

                // call the procedure
                ws.ExecuteNonQuery();

                uint hr = (uint)ws.GetIntParameter("@RETVAL");
                if (HResult.Failed(hr))
                {
                    throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                }
            }
        }

        public static void CreateUserDirectExt(string gamerTag, ulong userPuid, ulong machinePuid, ulong offerId, byte countryCode, int fPartnerOptIn)
        {
            CreateUserDirectExt(gamerTag, userPuid, machinePuid, offerId, countryCode, fPartnerOptIn, null, null);
        }

        public static void CreateUserDirectExt(string gamerTag, ulong userPuid, ulong machinePuid, ulong offerId, byte countryCode, int fPartnerOptIn, System.Nullable<System.Guid> offerInstance, System.Nullable<System.Guid> offerGuid)
        {
            string accountId = "BULKACCTID";
            string payinfoId = "BULKPYMTID";
            DateTime now = DateTime.UtcNow - new System.TimeSpan(0, 5, 0); //use 5 minutes in the past to avoid time sync problems between client and server (for example the xkdc may see a newly created account as suspended if the client time is ahead of server time and the new user is immediately used).

            // save to uodb
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.StoredProc = "dbo.p_xuacs_add_user_v2";
                ws.SetHashVal(userPuid);

                ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@bi_owner_puid", userPuid);
                ws.AddParameter("@bi_machine_puid", machinePuid);
                ws.AddParameter("@ti_country_id", countryCode);
                ws.AddParameter("@i_language_id", 1);
                ws.AddParameter("@vc_billing_account_id", accountId);
                ws.AddParameter("@vc_billing_payinfo_id", payinfoId);
                ws.AddParameter("@vc_gamertag", gamerTag);
                ws.AddParameter("@dt_birthdate", now.AddYears(-19));
                ws.AddParameter("@si_ticket_flags", 0);
                ws.AddParameter("@dt_acct_resume_date", now);
                ws.AddParameter("@i_suspension_length", 0);
                ws.AddParameter("@dt_voice_resume_date", now);
                ws.AddParameter("@i_voice_ban_length", 0);
                ws.AddParameter("@ti_name_change_required", 0);
                ws.AddParameter("@dt_accepted_tos", now);
                ws.AddParameter("@dt_reset_date", now);
                ws.AddParameter("@i_billing_account_status", 0);
                ws.AddParameter("@bin_acct_pin", new byte[] { 1, 1, 1, 1 });
                ws.AddParameter("@f_ms_opt_in", 0); // OBSOLETE: _acceptMsSpam
                ws.AddParameter("@f_partner_opt_in", fPartnerOptIn); // OBSOLETE: _acceptPartnerSpam
                ws.AddParameter("@si_hash_bucket", ws.Partition);

                ws.Command.CommandTimeout = 30;
                ws.ExecuteNonQuery();

                uint hr = (uint)ws.GetIntParameter("@ret");
                if (HResult.Failed(hr))
                {
                    throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                }
            }

            if (offerInstance==null && offerGuid==null)
            {
                CreateSubscriptionForNewUser(userPuid, offerId, "");
            }
            else
            {
                CreateSubscriptionForNewUser(userPuid, offerId, "", (System.Guid)offerInstance, (System.Guid)offerGuid);
            }

            // save to profiledb
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.StoredProc = "dbo.p_xuacs_insert_user";
                ws.SetHashVal(userPuid);

                ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@vc_gamertag", gamerTag);
                ws.AddParameter("@f_ms_opt_in", 0);
                ws.AddParameter("@f_partner_opt_in", 0);
                ws.AddParameter("@si_hash_bucket", ws.Partition);

                ws.Command.CommandTimeout = 30;
                ws.ExecuteNonQuery();

                uint hr = (uint)ws.GetIntParameter("@ret");
                if (HResult.Failed(hr))
                {
                    throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                }
            }
        }

        public static void CreateXeUserDirect(ulong userPuid, ulong passportPuid, ulong machinePuid, byte countryCode, string gamerTag, ulong offerId)
        {
            CreateXeUserDirectExt(userPuid, passportPuid, machinePuid, countryCode, gamerTag, offerId, 0);
        }

        public static void CreateXeUserDirectExt(ulong userPuid, ulong passportPuid, ulong machinePuid, byte countryCode, string gamerTag, ulong offerId, int partnerOptIn)
        {
            Global.RO.Warn("CreateXeUserDirect: This version of the call will no longer result in valid subscriptions after catalog kdc subscription changes.  Please call the version that accepts an offerInstanceGuid instead.");
            CreateXeUserDirectExt(userPuid, passportPuid, machinePuid, countryCode, gamerTag, offerId, partnerOptIn, null, null);
        }

        public static void CreateXeUserDirectExt(ulong userPuid, ulong passportPuid, ulong machinePuid, byte countryCode, string gamerTag, ulong offerId, int partnerOptIn, System.Nullable<System.Guid> offerInstance, System.Nullable<System.Guid> offerGuid)
        {
            string accountId = "BULKACCTID";
            DateTime now = DateTime.UtcNow - new System.TimeSpan(0, 5, 0); //use 5 minutes in the past to avoid time sync problems between client and server (for example the xkdc may see a newly created account as suspended if the client time is ahead of server time and the new user is immediately used).

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.StoredProc = "dbo.p_xuacs_create_live_account_v3";
                ws.SetHashVal(userPuid);

                ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@bi_owner_puid", userPuid);
                ws.AddParameter("@bi_offline_xuid", userPuid);
                ws.AddParameter("@bi_user_passport_puid", passportPuid);
                ws.AddParameter("@bi_owner_passport_puid", passportPuid);
                ws.AddParameter("@bi_machine_puid", machinePuid);
                ws.AddParameter("@ti_country_id", countryCode);
                ws.AddParameter("@i_language_id", 1);
                ws.AddParameter("@vc_billing_account_id", accountId);
                ws.AddParameter("@vc_gamertag", gamerTag);
                ws.AddParameter("@f_allow_xbox1_logon", 1);
                ws.AddParameter("@dt_birthdate", now.AddYears(-25));
                ws.AddParameter("@si_ticket_flags", 0);
                ws.AddParameter("@dt_acct_resume_date", now);
                ws.AddParameter("@i_suspension_length", 0);
                ws.AddParameter("@dt_voice_resume_date", now);
                ws.AddParameter("@i_voice_ban_length", 0);
                ws.AddParameter("@ti_name_change_required", 0);
                ws.AddParameter("@dt_accepted_tos", now);
                ws.AddParameter("@dt_reset_date", now);
                ws.AddParameter("@i_billing_account_status", 0);
                ws.AddParameter("@bin_acct_pin", new byte[] { 1, 1, 1, 1 });
                ws.AddParameter("@i_parental_control_group_id", 0);
                ws.AddParameter("@f_ms_opt_in", 0);
                ws.AddParameter("@f_partner_opt_in", partnerOptIn);
                ws.AddParameter("@ti_created_account_type", 2);
                ws.AddParameter("@si_hash_bucket", ws.Partition);
                ws.AddParameter(ParamType.OUTPUT, "@i_culture_id", (int)0);

                ws.Command.CommandTimeout = 30;
                ws.ExecuteNonQuery();

                uint hr = (uint)ws.GetIntParameter("@ret");
                if (HResult.Failed(hr))
                {
                    throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                }
            }

            if (offerInstance==null && offerGuid==null)
            {
                CreateSubscriptionForNewUser(userPuid, offerId, "");
            }
            else
            {
                CreateSubscriptionForNewUser(userPuid, offerId, "", (System.Guid)offerInstance, (System.Guid)offerGuid);
            }
        }

        public static void AddUserByPassport(ulong uUserPuid, ulong uWebID)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.ClearParameters();
                ws.StoredProc = "dbo.p_xuacs_add_user_by_passport";
                ws.SetHashVal(uWebID);

                ws.AddParameter("@bi_user_passport_puid", uWebID);
                ws.AddParameter("@bi_user_puid", uUserPuid);
                ws.AddParameter("@si_hash_bucket", ws.Partition);

                ws.Command.CommandTimeout = 30;
                ws.ExecuteNonQuery();
            }
        }

        public static void GetUserByPassport(ulong uWebID, out ulong uUserPuid )
        {
            uUserPuid = 0;
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.ClearParameters();
                ws.StoredProc = "dbo.p_xuacs_get_user_by_passport";
                ws.SetHashVal(uWebID);

                ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);
                ws.AddParameter(ParamType.INPUT, "@bi_user_passport_puid", uWebID);
                ws.AddParameter(ParamType.OUTPUT, "@bi_user_puid", uUserPuid);

                ws.Command.CommandTimeout = 30;

                using (WstDataReader r = ws.Execute())
                {
                    uint hr = (uint)ws.GetIntParameter("@RETVAL");

                    if (HResult.Succeeded(hr))
                        uUserPuid = (ulong)ws.GetLongParameter("@bi_user_puid");
                }
            }
        }

        static public void CreateBulkUsers(string prefix, uint count, out BulkUserSet userSet)
        {
            CreateBulkUsers(prefix, count, OfferType.StarterKit12Month, (byte) 103, false, out userSet);
        }

        static public void CreateBulkUsers(string prefix, uint count, byte countryCode, out BulkUserSet userSet)
        {
            CreateBulkUsers(prefix, count, OfferType.StarterKit12Month, countryCode, false, out userSet);
        }

        static public void CreateBulkUsers(string prefix, uint count, OfferType offerType, bool partnerOptIn, out BulkUserSet userSet)
        {
            CreateBulkUsers(prefix, count, offerType, (byte) 103, partnerOptIn, out userSet);
        }

        static public void CreateBulkUsers(string prefix, uint count, OfferType offerType, byte countryCode, bool partnerOptIn, out BulkUserSet userSet)
        {
            ulong offerId = 0;
            switch (offerType)
            {
                case OfferType.StarterKit12Month:
                    offerId = 0xFFFE000080000008;
                    break;
                case OfferType.PrepaidCode12Month:
                    offerId = 0xFFFE00008000000D;
                    break;
                case OfferType.GameTrial:
                    offerId = 0xFFFE000080000009;
                    break;
                case OfferType.ConsoleTrial:
                    offerId = 0xFFFE00008000000A;
                    break;
                case OfferType.Trial3Month:
                    offerId = 0xFFFE00008000000E;
                    break;
                case OfferType.MonthlyRenewal:
                    offerId = 0xFFFE00008000000B;
                    break;
                case OfferType.YearlyRenewal:
                    offerId = 0xFFFE00008000000C;
                    break;
            }

            CreateBulkUsers(prefix, count, offerId, countryCode, partnerOptIn, out userSet);
        }

        static public void CreateBulkUsers(string prefix, uint count, ulong offerId, bool partnerOptIn, out BulkUserSet userSet)
        {
            CreateBulkUsers(prefix, count, offerId, 103, partnerOptIn, out userSet);
        }

        static public void CreateBulkUsers(string prefix, uint count, ulong offerId, byte countryCode, bool partnerOptIn, out BulkUserSet userSet)
        {
            CreateBulkUsers(prefix, count, offerId, countryCode, false, partnerOptIn, out userSet);
        }

        static public void CreateBulkUsers(string prefix, uint count, ulong offerId, byte countryCode, bool xenon, bool partnerOptIn, out BulkUserSet userSet)
        {
            CreateBulkUsersExt(prefix, count, offerId, countryCode, xenon, out userSet, false, partnerOptIn);
        }

        static public void CreateBulkUsers(string prefix, uint count, ulong offerId, byte countryCode, bool xenon, out BulkUserSet userSet, bool calcRawKeyFromGamertag)
        {
            CreateBulkUsersExt(prefix, count, offerId, countryCode, xenon, out userSet, calcRawKeyFromGamertag, false);
        }

        static public void CreateBulkUsersExt(string prefix, uint count, ulong offerId, byte countryCode, bool xenon, out BulkUserSet userSet, bool calcRawKeyFromGamertag, bool partnerOptIn)
        {
            Global.RO.Warn("CreateBulkUsers: This version of the call will no longer result in valid subscriptions after catalog kdc subscription changes.  Please call the version that accepts an offerInstanceGuid instead.");
            CreateBulkUsersExt(prefix, count, offerId, countryCode, xenon, out userSet, calcRawKeyFromGamertag, partnerOptIn, System.Guid.Empty, System.Guid.Empty);
        }

        static public void CreateBulkUsersExt(string prefix, uint count, ulong offerId, byte countryCode, bool xenon, out BulkUserSet userSet, bool calcRawKeyFromGamertag, bool partnerOptIn, System.Guid offerInstanceGuid, System.Guid offerGuid)
        {
            if (0 == count)
            {
                throw new Exception("CreateBulkUsers: cannot create 0 bulk users.");
            }

            if (prefix.Length != 2)
            {
                throw new Exception("CreateBulkUsers: Prefix strings are limited to 2 characters.");
            }


            // Setup the user set parameters
            userSet = new BulkUserSet(prefix);
            userSet.OfferId = offerId;
            userSet.OfferInstanceIdGuid = offerInstanceGuid;
            userSet.OfferIdGuid = offerGuid;
            userSet.Count = count;
            userSet.Country = countryCode;

            // Get the NPDB connection for puid generation
            // Pre-Xenon this would talk to UODB
            {
                Npdb npdb = new Npdb();
                if (Global.CurrentEnvironment == null)
                    throw new Exception("No Environment setting specified");
                npdb.ConnectToServer();
                npdb.AllocatePuids(0, count, userSet);
                npdb.Close();

                // This was moved from XConfig.Initialize, since it requires talking to the
                // NPDB.  Initialize is called before the GUI window has popped, so the user
                // experience when the connect call times out was bad.
                // This call adds your computer to t_servers, which is needed for the crypto
                // calls below.
                // It was then moved from ReserveName because it was taking a long time
                // in certain scenarios, causing the 1st thread to slow down. We don't need
                // to do this if the user override the Key Encryption Key, though.
                if (ReserveName_KEK == null)
                {
                    Global.RO.Debug("Initializing the test server...");
                    Global.XEnv.InitializeTestServer();
                }
            }

            // Once the PUIDs have been reserved we can go ahead and run a bunch of threads.
            // 4 threads per UODB partition seems to give the best bang for the buck.
            uint threadsPerPartition = 4;
            int UodbCount = WstPhysicalPartitionCount();
            uint numThreads = (uint)(UodbCount * threadsPerPartition);

            // Only use 1 thread if the number of users being created is small, the overhead
            // isn't worth it. Plus doing fewer than threadsPerPartition will create problems
            // with the start & stop range.
            if (count < numThreads * 4)
            {
                numThreads = 1;
            }

            ManualResetEvent stopEvent = new ManualResetEvent(false);
            SafeCounter counter = new SafeCounter();
            BulkUserPartitionThread[] threads = new BulkUserPartitionThread[numThreads];

            Global.RO.Debug("Creating {0} users with {1} threads hitting {2} UODB partitions",
                count, numThreads, UodbCount);

            try
            {
                for (int i = 0; i < numThreads; ++i)
                {
                    // The threads use the current user index (counter) as input for which user
                    // to create.  The thread-safe Interlocked.Increment is used to increment the counter
                    // and return the value -- this value is used as the index of the user that the
                    // thread should create. Thus we'll never have too big of a gap in users, although
                    // it is possible for 1 thread to hang while the others go on creating users.
                    threads[i] = new BulkUserPartitionThread(i, stopEvent, userSet, counter, xenon, partnerOptIn);
                    threads[i].CalcRawKeyFromGamertag=calcRawKeyFromGamertag;
                    threads[i].Go();
                }

                // Do some basic measurements, this only really matters for creations that take
                // longer than REPORT_INTERVAL
                const uint REPORT_INTERVAL = 5;
                uint lastCreated = 0;
                uint created = 0;
                DateTime started = DateTime.Now;
                DateTime lastReport = DateTime.Now;
                DateTime reportAt = DateTime.Now.AddSeconds(REPORT_INTERVAL);
                TimeSpan elapsed;
                TimeSpan totalElapsed;

                while (!stopEvent.WaitOne(0, false) && (uint)counter.Value < count + numThreads)
                {
                    if (DateTime.Now > reportAt)
                    {
                        created = (uint)counter.Value - lastCreated;
                        lastCreated = (uint)counter.Value;
                        reportAt = DateTime.Now.AddSeconds(REPORT_INTERVAL);
                        elapsed = DateTime.Now - lastReport;
                        totalElapsed = DateTime.Now - started;
                        lastReport = DateTime.Now;

                        Global.RO.Debug("CreateBulkUsers: created: {0}, rate {1}/s, elapsed: {2}",
                            counter.Value,
                            (float)created / ((float)elapsed.TotalSeconds + 0.0001f),
                            totalElapsed.ToString());
                    }
                    Thread.Sleep(500);
                }

                // Count users actually created
                uint totalUsersCreated = 0;
                for (int i = 0; i < threads.Length; ++i)
                {
                    totalUsersCreated += threads[i].UsersCreated;
                }

                totalElapsed = DateTime.Now - started;
                Global.RO.Debug("Finished generating users, base puid: {0}, created: {1} out of {2}, avg.rate: {3}/s, elapsed: {4}",
                    userSet.Base,
                    totalUsersCreated,
                    userSet.Count,
                    (float)counter.Value / (totalElapsed.Seconds + 0.0001f),
                    totalElapsed.ToString());

                // Check for exceptions, log error and rethrow
                for (int i = 0; i < threads.Length; ++i)
                {
                    if (null != threads[i].LastEx)
                    {
                        Global.RO.Error("Error creating accounts in partition thread [index {0}]: {1}",
                            i, threads[i].LastEx.ToString());
                        throw threads[i].LastEx;
                    }
                }
            }
            catch (System.Threading.ThreadAbortException) //if we're being aborted, abort our threads too
            {
                for (int i=0; i<threads.Length; ++i)
                {
                    if (threads[i]!=null && threads[i].TaskThread!=null)
                        threads[i].TaskThread.Abort();
                }
            }
        }

        /// <summary>
        /// Dequeue BillingQueue.
        /// Tables affected are t_user_billing_queue.
        /// </summary>
        public static void DequeueBillingQueue()
        {
            string sql = "";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    // set si_queue_status = 2
                    ws.ClearParameters();
                    sql = "update t_user_billing_queue set si_queue_status = 2 where si_queue_status in (0, 1)";
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;
                    ws.ExecuteNonQuery();
/*
                    // run p_xuacs_get_queued_billing_info_users
                    ws.ClearParameters();
                    ws.StoredProc = "dbo.p_xuacs_get_queued_billing_info_users";
                    ws.Command.CommandTimeout = 30;
                    ws.Execute();
*/
                }
            }
        }

        /// <summary>
        /// Executes the supplied sql against all partions.
        /// </summary>
        /// <param name="_sql"></param>
        /// <returns></returns>
        public static IEnumerable<T> ExecuteOnAllPartitions<T>(string _sql, Func<WstDataReader, T> func)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = _sql;

                    using (WstDataReader r = ws.Execute())
                    {
                        while(r.Read())
                        {
                            yield return func(r);
                        }
                    }
                }
            }
        }

        class BulkUserPartitionThread : ThreadBase
        {
            public int ThreadIdx;
            public BulkUserSet UserSet;
            public SafeCounter Counter;
            public ManualResetEvent StopEvent;
            public Exception LastEx;
            public uint UsersCreated;
            public bool IsXenon;
            public bool CalcRawKeyFromGamertag=false;
            public bool IsPartnerOptIn = false;

            public BulkUserPartitionThread(int threadIdx, ManualResetEvent stopEvent, BulkUserSet userSet, SafeCounter counter, bool xenonUser, bool partnerOptIn)
            {
                this.Initialize(threadIdx, stopEvent, userSet, counter, xenonUser, partnerOptIn);
            }

            protected void Initialize(int threadIdx, ManualResetEvent stopEvent, BulkUserSet userSet, SafeCounter counter, bool xenonUser, bool partnerOptIn)
            {
                ThreadIdx = threadIdx;
                StopEvent = stopEvent;
                UserSet = userSet;
                Counter = counter;
                UsersCreated = 0;
                IsXenon = xenonUser;
                IsPartnerOptIn = partnerOptIn;
            }

            protected override void ThreadBody()
            {
                try
                {
                    RandomEx randGen = new RandomEx();

                    // Loop until we try to create a user outside the range
                    while (true)
                    {
                        // Get user index that we're going to create.
                        // Remember Counter is thread safe and atomic.
                        uint i = (uint)Counter.Increment() - 1;
                        if (i >= UserSet.Count)
                            break;

                        // Get puid and UODB partition (hash)
                        ulong puid = UserSet.IndexToPuid(i);

                        // BulkUserSet will generate a unique set of these based on the
                        // puid that will be unique to the system
                        string gamertag = UserSet.IndexToGamertag(i);
                        ulong machinePuid = UserSet.IndexToMachinePuid(i);
                        ulong webId = UserSet.IndexToWebId(i);
                        byte[] webIdBytes = UserSet.WebIdToBytes(webId);

                        // do the name reservation and key generation
                        // Since we're optimistic, if we get a SQL exception, just try again
                        // a few times.  If we still fail after that, give up on this user
                        int nNumTries = 0;
                        const int kMaxTries = 3;
                        bool bFailed = false;
                        do
                        {
                            try
                            {
                                // The asserts here are to catch the weird reverse-byte puid/gamertag problem
                                // we've been seeing.
                                System.Diagnostics.Debug.Assert(String.Compare(gamertag, UserSet.IndexToGamertag(i)) == 0, "Gamertags don't match");

                                bFailed = false;
                                // user hash!
                                System.Diagnostics.Debug.Assert((puid & 0xFFFF000000000000) == 0x0009000000000000, "ReserveName: puid & 0x0009");
                                ReserveName(gamertag, puid, machinePuid, CalcRawKeyFromGamertag);

                                int partnerOptIn = 0;
                                if (IsPartnerOptIn) partnerOptIn = 1;

                                if (IsXenon)
                                {
                                    // xenon
                                    System.Diagnostics.Debug.Assert((puid & 0xFFFF000000000000) == 0x0009000000000000, "CreateXeUserDirect: puid & 0x0009");
                                    CreateXeUserDirectExt(puid, webId, randGen.NextPuid(), UserSet.Country, gamertag, UserSet.OfferId, partnerOptIn, UserSet.OfferInstanceIdGuid, UserSet.OfferIdGuid);
                                }
                                else
                                {
                                    // xbox1
                                    System.Diagnostics.Debug.Assert((puid & 0xFFFF000000000000) == 0x0009000000000000, "CreateUserDirect: puid & 0x0009");
                                    CreateUserDirectExt(gamertag, puid, randGen.NextPuid(), UserSet.OfferId, UserSet.Country, partnerOptIn, UserSet.OfferInstanceIdGuid, UserSet.OfferIdGuid);
                                }
                                System.Diagnostics.Debug.Assert((puid & 0xFFFF000000000000) == 0x0009000000000000, "AddUserByPassport: puid & 0x0009");
                                AddUserByPassport(puid, webId);
                            }
                            catch (SqlException sqlX)
                            {
                                // SqlConnections do not stay open if the class of error
                                // is above 19. Errors below 17 are user generated and
                                // will not be corrected by a retry.
                                //
                                // Retrying if ReserveName suceeded will result in an automatic failure
                                if (sqlX.Class > 16 && sqlX.Class < 20)
                                {
                                    Global.RO.Error(sqlX.Message);
                                    nNumTries++;
                                    bFailed = true;
                                }
                                else
                                {
                                    // re-throw the exception
                                    //throw;
                                    // don't throw, instead just log an error message
                                    Global.RO.Error("SqlException: " + sqlX.Message);
                                }
                            }
                            catch (Exception ex)
                            {
                                Global.RO.Error("Exception: " + ex.Message);
                                Global.RO.Error("Stack:  " + ex.StackTrace);
                            }
                        } while (bFailed && nNumTries < kMaxTries);

                        // Don't update the number of created users if we actually didn't
                        if (!bFailed)
                            UsersCreated++;
                    }
                }
                catch (Exception ex)
                {
                    LastEx = ex;
                    StopEvent.Set();
                }
            }
        }
        public static void InsertUserMachineHistoryDetails(ulong userPuid, ulong machinePuid)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.ClearParameters();
                ws.PartitionType = WstPartitionType.Logical;
                int hashbucket=ws.SetHashVal(userPuid);
                string sql = "insert into t_user_machine_history values(" + "0x"+userPuid.ToString("X") + "," + "0x"+machinePuid.ToString("X") + ",GETUTCDATE(),GETUTCDATE(),1,GETUTCDATE()," + hashbucket.ToString() + ",NULL)";
                ws.CommandSql = sql;

                ws.ExecuteNonQuery();
            }
        }
        public static uint CheckOfflineXuid(ulong xuid)
        {
            uint hr = (uint)HResult.S_OK;

            if (xuid == 0)
            {
                // don't bother checking, it's always ok
                return hr;
            }

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.StoredProc = "p_xuacs_check_offline_xuid";
                ws.SetHashVal(xuid);

                ws.AddParameter("@bi_offline_xuid", xuid);
                ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);

                ws.ExecuteNonQuery();

                hr = (uint)ws.GetIntParameter("@RETVAL");
            }

            return hr;
        }

    public static uint MoveSubscription
    (
      ulong userId
    , ulong baseOfferId
    , string instanceId
    , ulong newOfferId
    , string newInstanceId
    , Guid? catalogOfferId
    , Guid? catalogOfferInstanceId
    , DateTime moveDate
    )
        {

            WSClient ws = null;
            uint hr = 0;

            try
            {
                ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE);
                ws.SetHashVal((long)userId);
                ws.StoredProc = "dbo.p_xbos_move_subscription";

                // intput and output params
                ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);
                ws.AddParameter(ParamType.INPUT, "@bi_user_puid", userId);
                ws.AddParameter(ParamType.INPUT, "@bi_old_offer_id", baseOfferId);
                ws.AddParameter(ParamType.INPUT, "@vc_old_instance_id", instanceId, instanceId.Length);
                ws.AddParameter(ParamType.INPUT, "@bi_new_offer_id", newOfferId);
                ws.AddParameter(ParamType.INPUT, "@vc_new_instance_id", newInstanceId, newInstanceId.Length);
                ws.AddParameter(ParamType.INPUT, "@dt_movedate", moveDate);


                if (catalogOfferId.HasValue)
                {
                    ws.AddParameter(ParamType.INPUT, "@uid_catalogoffer_id", catalogOfferId.Value);
                }
                if (catalogOfferInstanceId.HasValue)
                {
                    ws.AddParameter(ParamType.INPUT, "@uid_catalog_offerinstance_id", catalogOfferInstanceId.Value);
                }


                // call the procedure
                ws.ExecuteNonQuery();

                hr = (uint)ws.GetIntParameter("@RETVAL");
            }
            finally
            {
                if (ws != null)
                {
                    ws.Close();
                    ws = null;
                }
            }

            return hr;
        }

    }
}

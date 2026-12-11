using System;
using System.Collections;
using System.Text;
using System.Transactions;
using Microsoft.Webstore.WstClient;

using xonline.common.sql.webstore;
using xonline.common.config;
using xonline.common.protocol;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Billing;
using System.Collections.Generic;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// A class contains purchase transaction related data
    /// </summary>
    public class PurchaseTranasction
    {
        private int status;
        public int Status
        {
            get { return status; }
            set { status = value; }
        }

        private byte origin;
        public byte Origin
        {
            get { return origin; }
            set { origin = value; }
        }

        private uint titleId;
        public uint TitleId
        {
            get { return titleId; }
            set { titleId = value; }
        }

        private uint hresult;
        public uint HResult
        {
            get { return hresult; }
            set { hresult = value; }
        }
    }


    /// <summary>
    /// class contains CTP  transaction related data
    /// </summary>
    public class CTPPurchaseTranasction
    {
        private DMPTransactionStatus status;
        public DMPTransactionStatus Status
        {
            get { return status; }
            set { status = value; }
        }
       
        private uint hresult;
        public uint HResult
        {
            get { return hresult; }
            set { hresult = value; }
        }

        private uint cTPErrorCode;
        public uint CTPErrorCode
        {
            get { return cTPErrorCode; }
            set { cTPErrorCode = value; }
        }

        private QueueState state;
        public QueueState State
        {
            get { return state; }
            set { state = value; }
        }

    }
    /// <summary>
    /// Interfaces with the UserCommcerceDB WebStore - taking into account partitioned tables
    /// </summary>
    public class UserCommercedbWS
    {
        //static constructor
        static UserCommercedbWS()
        {
            //We can catch the first time UserCommercedbWS is referenced here and force the environment to be reset.
            //This doesn't catch cases where the environment is changed after starting, but it's an improvement over never catching it.
            Global.ResetEnvironment();
        }

        // Using Webstore. select statement only, can set to AnyPartition by making hash to null
        public static object ExecuteSQLScalar(string sql, object hash)
        {
            return WebstoreDB.ExecuteSQLScalar(ConfigUtil.GetUserCommerceWebstoreApp(), sql, hash);
        }

        // Using Webstore. WRITEONLY command type, can set to All Physical Partitions by makeing hash to null
        public static int ExecuteSQLNonQuery(string sql, object hash)
        {
            return WebstoreDB.ExecuteSQLNonQuery(ConfigUtil.GetUserCommerceWebstoreApp(), sql, hash);
        }

        // Using Webstore. "select count" statement only.  Sums together the scalar returned 
        // from each physical partition and returns that.
        public static uint ExecuteSQLSelectCount(string sql)
        {
            return WebstoreDB.ExecuteSQLSelectCount(ConfigUtil.GetUserCommerceWebstoreApp(), sql);
        }

        // get the total number of physical partitions
        public static int WstPhysicalPartitionCount()
        {
            return WebstoreDB.WstPhysicalPartitionCount(ConfigUtil.GetUserCommerceWebstoreApp());
        }

        // get the logical partition from hash (si_hash_bucket)
        public static int GetHashBucket(object hash)
        {
            return WebstoreDB.GetHashBucket(ConfigUtil.GetUserCommerceWebstoreApp(), hash);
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
            return WebstoreDB.ExecuteSQLSelect(ConfigUtil.GetUserCommerceWebstoreApp(), dbtable, hashCol);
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

        public static int ExecuteSQLWriteOnly(UodbTable dbtable, string sql)
        {
            object hash = WebstoreDB.GetHashFromUodbTable(dbtable);
            // The new trigger will update the change datetime as well, thus returning 2
            // updated rows. Divide by 2 to "fix" this.
            return ExecuteSQLNonQuery(sql, hash) / 2;
        }


        //////////////////////////////////////////////////////////////////////////
        // Purchase transaction tables

        /// <summary>
        /// Get purchase transaction
        /// </summary>
        /// <param name="userPuid"></param>
        /// <returns>PurchaseTransaction</returns>
        private static PurchaseTranasction GetPurchaseTransaction(string tableName, ulong userPuid, string newSql)
        {
            PurchaseTranasction transaction = null;
            if (tableName == null)
                tableName = "";
            string sql = "select i_status_id, i_hresult from " + tableName + 
                " WITH (NOLOCK) where bi_user_puid = @bi_user_puid order by dt_change_datetime DESC";
            if (!string.IsNullOrEmpty(newSql))
                sql = newSql;

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {

                        transaction = new PurchaseTranasction();
                        transaction.Status = (int)r.GetInt32(0);

                        object obj = r.GetValue(1);
                        if (obj is System.DBNull)
                            transaction.HResult = 0;
                        else
                            transaction.HResult = (uint)Convert.ToInt32(obj);
                        
                        if (r.FieldCount > 2)
                        {
                            transaction.Origin = (byte)r.GetByte(2);
                            transaction.TitleId = (uint)r.GetInt32(3);
                        }

                    }

                    r.Close();
                }
            }

            return transaction;
        }

        public static PurchaseTranasction GetDmpPurchaseTransaction(ulong userPuid)
        {
            string sql = "select i_status_id, i_hresult, ti_purchase_origin, i_purchasing_title_id from " + 
                "dbo.t_dmp_purchase_transactions WITH (NOLOCK) where bi_user_puid = @bi_user_puid order by dt_change_datetime DESC";
            return GetPurchaseTransaction(null, userPuid, sql);
        }

        public static PurchaseTranasction GetDmpRewardTransaction(ulong userPuid)
        {
            return GetPurchaseTransaction("dbo.t_dmp_reward_transactions", userPuid, null);
        }

        public static PurchaseTranasction GetScsPurchaseItemTransaction(ulong userPuid)
        {
            return GetPurchaseTransaction("dbo.t_scs_purchaseitem_transactions", userPuid, null);
        }

        public static PurchaseTranasction GetScsSubmitOrderTransaction(ulong userPuid)
        {
            string sql = "select i_status_id, i_bdk_hresult, ti_purchase_origin, i_purchasing_title_id from " +
                "dbo.t_scs_SubmitOrder_transactions WITH (NOLOCK) where bi_user_puid = @bi_user_puid order by dt_change_datetime DESC";
            return GetPurchaseTransaction(null, userPuid, sql);
        }

        public static PurchaseTranasction GetFinBusTransaction(ulong userPuid)
        {
            return GetPurchaseTransaction("dbo.t_finbus_transactions_v2", userPuid, null);
        }

        public static PurchaseTranasction GetDmpMusicPurchaseTransaction(ulong userPuid)
        {
            string sql = "select t.i_status_id, t.i_hresult, t.ti_purchase_origin, t.i_purchasing_title_id from dbo.t_dmp_purchase_transactions t with (nolock) " +
                "inner join dbo.t_dmp_purchase_transaction_music_details d on t.uid_tracking_guid = d.uid_tracking_guid " +
                "where t.bi_user_puid = @bi_user_puid order by t.dt_change_datetime desc";

            return GetPurchaseTransaction(null, userPuid, sql);
        }

        /// <summary>
        /// Update the finbus transaction start date. This is needed due to a change in p_finbus_record_item_preintent_v2 to
        /// block a second transaction for the same user in 120 seconds
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="newStart"></param>
        public static void UpdateFinBusTransactionStartDate(ulong userPuid, DateTime newStart)
        {
            string sql = "update dbo.t_finbus_transactions_v2 set dt_change_datetime = @newStart where bi_user_puid = @bi_user_puid";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@newStart", newStart);

                if (ws.ExecuteNonQuery() <= 0)
                    throw new UnexpectedTestResultException("UpdateFinBusTransactionStartDate failed: no row has been changed.");
            }
        }

        /// <summary>
        /// Update new alternate url for dmp PurchaseItem transaction
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="newUrl">new alternate url</param>
        public static void UpdateDmpPurchaseItemAlternateUrl(ulong userPuid, string newUrl)
        {
            string sql = "update dbo.t_dmp_purchase_transactions set vc_alternate_url = @url where bi_user_puid = @bi_user_puid";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@url", newUrl);

                if (ws.ExecuteNonQuery() <= 0)
                    throw new UnexpectedTestResultException("UpdateDmpPurchaseItemAlternateUrl failed: no row has been changed.");
            }
        }

        /// <summary>
        /// Update new alternate url for dmp AddPromotionPoints transaction
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="newUrl">new alternate url</param>
        public static void UpdateDmpRewardAlternateUrl(ulong userPuid, string newUrl)
        {
            string sql = "update dbo.t_dmp_reward_transactions set vc_alternate_url = @url where bi_user_puid = @bi_user_puid";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@url", newUrl);

                if (ws.ExecuteNonQuery() <= 0)
                    throw new UnexpectedTestResultException("UpdateDmpRewardAlternateUrl failed: no row has been changed.");
            }
        }

        /// <summary>
        /// Update new alternate url for scs PurchaseItem transaction
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="newUrl">new alternate url</param>
        public static void UpdateScsPurchaseItemAlternateUrl(ulong userPuid, string newUrl)
        {
            string sql = "update dbo.t_scs_purchaseitem_transactions set vc_alternate_url = @url where bi_user_puid = @bi_user_puid";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@url", newUrl);

                if (ws.ExecuteNonQuery() <= 0)
                    throw new UnexpectedTestResultException("UpdateScsPurchaseItemAlternateUrl failed: no row has been changed.");
            }
        }

        /// <summary>
        /// Update vc_alternate_scs_url for SCS SubmitOrder transaction
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="newUrl">new alternate url</param>
        public static void UpdateScsSubmitOrderAlternateScsUrl(ulong userPuid, string newUrl)
        {
            string sql = "update dbo.t_scs_SubmitOrder_transactions set vc_alternate_scs_url = @url where bi_user_puid = @bi_user_puid";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@url", newUrl);

                if (ws.ExecuteNonQuery() <= 0)
                    throw new UnexpectedTestResultException("UpdateScsSubmitOrderAlternateScsUrl failed: no row has been changed.");
            }
        }


        /// <summary>
        /// Update vc_alternate_ctp_url for CTP transaction
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="newUrl">new alternate url</param>
        public static void UpdateCTPQueueAlternateUrl(ulong userPuid, string newUrl)
        {
            string sql = "update dbo.t_ctp_purchase_transactions set vc_alternate_ctp_url = @url where bi_user_puid = @bi_user_puid";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@url", newUrl);

                if (ws.ExecuteNonQuery() <= 0)
                    throw new UnexpectedTestResultException("UpdateCTPQueueAlternateUrl failed: no row has been changed.");
            }
        }

        /// <summary>
        /// Update vc_behavior_injection for FinBus transaction. Also update the dt_consider_pending field,
        /// so the thread won't wait 2 minutes
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="newBif">new BIF field</param>
        public static void UpdateFinBusTransactionBif(ulong userPuid, string newBif)
        {
            DateTime newTime = DateTime.UtcNow;
            string sql = "update dbo.t_finbus_transactions_v2 set vc_behavior_injection = @bif, dt_consider_pending = @newTime where bi_user_puid = @bi_user_puid";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@bif", newBif);
                ws.AddParameter("@newTime", newTime);

                if (ws.ExecuteNonQuery() <= 0)
                    throw new UnexpectedTestResultException("UpdateFinBusTransactionBif failed: no row has been changed.");
            }
        }

        // User puid alone is not primary key, use this function carefully
        public static void UpdateMusicNetAlternateUrl(ulong userPuid, string newUrl)
        {
            string sql = "update dbo.t_dmp_purchase_transaction_music_details set vc_alternate_url = '" + newUrl + "' " +
                "where uid_tracking_guid in (select uid_tracking_guid from dbo.t_dmp_purchase_transactions where bi_user_puid = 0x" + userPuid.ToString("x") + ")";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                if (ws.ExecuteNonQuery() <= 0)
                    throw new UnexpectedTestResultException("UpdateMusicNetAlternateUrl failed: no row has been changed.");
            }
        }

        public static void UpdateMusicPurchaseStatus(ulong userPuid, string externalId, int newStatus)
        {
            string sql = "update dbo.t_dmp_purchase_transactions set i_status_id = " + newStatus + " " +
                "where bi_user_puid = 0x" + userPuid.ToString("x") +
                " and uid_tracking_guid in (select uid_tracking_guid from dbo.t_dmp_purchase_transaction_music_details where vc_external_id ='" + externalId + "')";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                if (ws.ExecuteNonQuery() <= 0)
                    throw new UnexpectedTestResultException("UpdateMusicPurchaseStatus failed: no row has been changed.");
            }
        }

        //////////////////////////////////////////////////////////////////////////
        // t_scs_SubmitOrder_transaction_media

        public static void GetScsSubmitOrderTransactionMediaPriceInfo(ulong userPuid, Guid offerId, out decimal displayPrice, out decimal taxAmount, out decimal priceNetOfTax)
        {
            displayPrice = taxAmount = priceNetOfTax = -1;

            string sql =
                "SELECT dec_display_price, dec_tax_amount, dec_price_net_of_tax FROM " +
                "dbo.t_scs_SubmitOrder_transaction_media som WITH (NOLOCK) " +
                "WHERE som.bi_user_puid = @bi_user_puid AND som.uid_offer_id = @uid_offer_id";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@uid_offer_id", offerId.ToString());

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        int colNum = 0;

                        displayPrice = r.GetDecimal(colNum++);
                        taxAmount = r.GetDecimal(colNum++);
                        priceNetOfTax = r.GetDecimal(colNum++);
                    }
                }
            }
        }

        public static void GetScsSubmitOrderTransactionAmountInfo(ulong userPuid, Guid offerId, out decimal totalAmount, out decimal totalTaxAmount)
        {
            totalAmount = totalTaxAmount = -1;

            string sql =
                "SELECT dec_total_amount, dec_total_tax_amount FROM " +
                "dbo.t_scs_SubmitOrder_transactions sot WITH (NOLOCK) " +
                "INNER JOIN " +
                "dbo.t_scs_SubmitOrder_transaction_media som WITH (NOLOCK) " +
                "ON (sot.bi_user_puid = som.bi_user_puid AND sot.uid_tracking_guid = som.uid_tracking_guid) " +
                "WHERE som.bi_user_puid = @bi_user_puid AND som.uid_offer_id = @uid_offer_id";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@uid_offer_id", offerId.ToString());

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        int colNum = 0;

                        totalAmount = r.GetDecimal(colNum++);
                        totalTaxAmount = r.GetDecimal(colNum++);
                    }
                }
            }
        }

        //////////////////////////////////////////////////////////////////////////
        // t_user_offer_instance_purchases

        public static int DoesUserHaveOffers(ulong userPuid)
        {
            string sql = "SELECT count(*) FROM dbo.t_user_offer_instance_purchases WITH (NOLOCK) WHERE bi_user_puid = @bi_user_puid";

            int retVal = 0;

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        retVal = r.GetInt32(0);
                    }

                    r.Close();
                }
            }
            return retVal;
        }

        // get CTP purchase Transaction from t_ctp_purchase_transactions
        public static CTPPurchaseTranasction GetCTPTransaction(ulong userPuid)
        {
            Hashtable hashTable = new Hashtable();
            CTPPurchaseTranasction transaction = null;

            string sql = "SELECT i_status_id, i_state_id, i_xonline_hresult, i_ctp_error_code FROM dbo.t_ctp_purchase_transactions WHERE bi_user_puid = 0x" + userPuid.ToString("x") + " ORDER BY dt_change_datetime DESC";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    while (r.Read())
                    {             
                        if(transaction == null)
                            transaction = new CTPPurchaseTranasction();
                        transaction.Status  = (DMPTransactionStatus) r.GetInt32(0);
                        transaction.State = (QueueState)r.GetInt32(1);
                        transaction.HResult = (uint)r.GetInt32(2);
                        transaction.CTPErrorCode = (uint)r.GetInt32(3);
                        break;
                    }

                    r.Close();
                }
            }
            return transaction;
        }




        // get all EMS offers back from the new license table
        public static Hashtable GetEMSOfferPurchased(ulong userPuid)
        {
            Hashtable hashTable = new Hashtable();

            string sql = "SELECT uid_offer_id, uid_offer_instance_id, i_offer_media_type_id FROM dbo.t_user_offer_instance_purchases WHERE i_store_id =1 and bi_user_puid = 0x" + userPuid.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    while (r.Read())
                    {
                        XbosWS.EMSOfferInfo info = new XbosWS.EMSOfferInfo();
                        info.OfferGuid = r.GetGuid(0);
                        info.OfferInstanceId = r.GetGuid(1);
                        info.OfferMediaType = r.GetInt32(2);

                        hashTable.Add(info.OfferGuid, info);
                    }

                    r.Close();
                }
            }
            return hashTable;
        }


        public static ulong GetMachinePuidForOfferPurchased(ulong userPuid, Guid offerId)
        {
            ulong machinePuid = 0;
            string sql = "select bi_machine_puid from t_user_offer_instance_purchases where bi_user_puid=0x" +
                userPuid.ToString("x") + " and uid_offer_id='" + offerId.ToString() + "'";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        machinePuid = (ulong)r.GetInt64(0);
                    }

                    r.Close();

                    return machinePuid;
                }

            }
        }

        public static void SimulatePurchaseOffers(ulong userPuid, ulong machinePuid, Guid offerInstanceId, Guid offerId, int mediaTypeId, int storeId)
        {
            SimulatePurchaseOffers(userPuid, machinePuid, offerInstanceId, offerId, mediaTypeId, storeId, null);
        }

        public static void SimulatePurchaseOffers(ulong userPuid, ulong machinePuid, Guid offerInstanceId, Guid offerId, int mediaTypeId, int storeId, DateTime date)
        {
            SimulatePurchaseOffers(userPuid, machinePuid, offerInstanceId, offerId, mediaTypeId, storeId, date.ToString("G"));
        }

        public static void SimulatePurchaseOffers(ulong userPuid, ulong machinePuid, Guid offerInstanceId, Guid offerId, int mediaTypeId, int storeId, string date)
        {
            date = (date == null) ? "getutcdate()" : "'" + date + "'";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
            {
                String sql = String.Format(@"if not exists(select null from t_user_offer_instance_purchases where bi_user_puid = 0x{0:X16} and uid_offer_instance_id = '{2}')
                                             insert into t_user_offer_instance_purchases (bi_user_puid, bi_machine_puid, uid_offer_instance_id, 
                                              uid_offer_id, i_offer_media_type_id, dt_purchased, si_hash_bucket, dt_change_datetime, i_store_id) 
                                             values (0x{0:X16},0x{1:X16}, '{2}', '{3}', {4}, {5}, {6}, getutcdate(), {7})",
                                             userPuid, machinePuid, offerInstanceId, offerId, mediaTypeId, date, GetHashBucket(userPuid), storeId);

                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                ws.ExecuteNonQuery();
            }
        }

        public static void SimulatePurchaseMultipleOffers(ulong userPuid, string puchases, bool cleanBeforeInsert)
        {
            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
            {
                string sql = "";
                if (cleanBeforeInsert)
                    sql = "delete from t_user_offer_instance_purchases where bi_user_puid = " + userPuid;

                sql += string.Format("\r\n insert into t_user_offer_instance_purchases values " + puchases);

                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                ws.ExecuteNonQuery();
            }
        }

        public static void DeleteUserOfferPurchaseInstances(ulong userPuid)
        {
            DeleteUserOfferPurchaseInstances(userPuid, Guid.Empty);
        }

        public static void DeleteUserOfferPurchaseInstances(ulong userPuid, Guid offerId)
        {
            StringBuilder sql = new StringBuilder();
            sql.AppendFormat("delete from t_user_offer_instance_purchases where bi_user_puid = 0x{0:X}", userPuid);
            if (offerId != Guid.Empty)
            {
                sql.AppendFormat(" and uid_offer_id = '{0}'", offerId);
            }

            ExecuteSQLNonQuery(sql.ToString(), userPuid);
        }

        /// <summary>
        /// Update the PPV purchased date. This is needed due to a change in p_xbos_check_catalog_offer_licenses to
        /// block a second PPV purchase for the same user in 24 hours
        /// </summary>
        /// <param name="userPuid"></param>
        /// <param name="newDate"></param>
        public static void UpdatePPVPurchasedDate(ulong userPuid, DateTime newDate)
        {
            string sql = "update dbo.t_user_offer_instance_purchases set dt_purchased = @newDate where bi_user_puid = @bi_user_puid";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@newDate", newDate);

                if (ws.ExecuteNonQuery() <= 0)
                    throw new UnexpectedTestResultException("UpdatePPVPurchasedDate failed: no row has been changed.");
            }
        }

        public static void UpdatePurchasedDate(ulong userPuid, Guid offerInstanceId, DateTime newDate)
        {
            string sql = "update dbo.t_user_offer_instance_purchases set dt_purchased = @newDate where bi_user_puid = @bi_user_puid and uid_offer_instance_id = @uid_offer_instance_id";

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@uid_offer_instance_id", offerInstanceId);
                ws.AddParameter("@newDate", newDate);

                if(ws.ExecuteNonQuery() <= 0)
                {
                    throw new UnexpectedTestResultException("UpdatePurchasedDate failed: now rows updated");
                }
            }
        }

        public static void SimulateAssetPurchased(ulong userPuid, ulong machinePuid, int titleId, ServerTestFramework.LiveService.Billing.Asset[] Assets)
        {
             String offerXml = "";
             StringBuilder assetXml = new StringBuilder();


             for (int i = 0; i < Assets.Length; i++)
             { 
           
                   assetXml.Append(string.Format(
                                "<item assetId=\"{0}\" quantity=\"{1}\" titleID=\"{2}\"/>",
                                Assets[i].AssetID, Assets[i].Quantity, titleId));                            
            }

            TransactionOptions txnOpts = new TransactionOptions();
            txnOpts.IsolationLevel = System.Transactions.IsolationLevel.RepeatableRead;

            using (TransactionScope ts = new TransactionScope(TransactionScopeOption.RequiresNew, txnOpts))
            {
                using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
                {
                    Guid trackingGuid = new Guid();
                    DateTime transactionEnd = DateTime.UtcNow.AddDays(-30);
                    ws.PartitionType = WstPartitionType.Logical;
                    ws.StoredProc = "dbo.p_xbos_record_media_purchases_and_assets";
                    ws.SetHashVal(userPuid);

                    ws.AddParameter(ParamType.RETVAL, "@hr", 0);
                    ws.AddParameter("@uid_tracking_guid", trackingGuid.ToString());
                    ws.AddParameter("@bi_user_puid", userPuid);
                    ws.AddParameter("@bi_machine_puid", machinePuid);
                    ws.AddParameter("@dt_posting_date", transactionEnd.ToShortDateString());
                    ws.AddParameter("@xml_offers", offerXml);
                    ws.AddParameter("@xml_assets", assetXml.ToString());
                    ws.AddParameter("@si_hash_bucket", ws.Partition);
                    ws.ExecuteNonQuery();
                }

                ts.Complete();
            }
        }

        public static Guid[] GetPurchaseTrackingGuid(ulong userPuid, Guid offerId)
        {
            string sql = "select uid_tracking_guid from t_user_purchase_transactions where bi_user_puid=@bi_user_puid and uid_offer_id=@uid_offer_id";

            List<Guid> transationIds = new List<Guid>();

            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@uid_offer_id", offerId);

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        transationIds.Add(r.GetGuid(0));
                    }

                    r.Close();
                }
            }
            return transationIds.ToArray();

        }

    }
}

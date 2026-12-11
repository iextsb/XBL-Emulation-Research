using System;
using System.Data;
using System.Threading;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using ServerTestFramework.LiveService;
using ServerTestFramework.LiveService.Billing;
using ServerTestFramework.LiveService.UserAccount;
using ServerTestFramework.Utilities;
using System.Globalization;  //for XeFormatPrice

using Microsoft.Webstore.WstClient;
using xonline.common.sql.webstore;
using xonline.common.config;
using xonline.common.utilities;

namespace ServerTestFramework.Database
{
    public class CountryCulture
    {
        public int CultureId;
        public ushort LanguageId;
        public byte CountryId;
        public string FriendlyName;
        public string CultureCode;
    }

    /// <summary>
    /// Derived from UodbWS, so all functions from UodbWS are also available here.
    /// </summary>
    public class XbosWS : UodbWS
    {
        /////////////////////////////////////////////////////////////////////////////////////
        // Game rating

        // #define XC_PC_GAME_RATING_SYS_NONE  0x3f
        public const byte RATING_SYS_NONE = 0x3f;
        // return 0xff if no rating id found
        public const byte RATING_ID_NONE = 0xff;


        /////////////////////////////////////////
        // Generic Webstore calls
        //
        // Note that these are private.  XbosWS's design is to provide an API for database access.
        // We should not allow arbitray SQL to be created, as it will make it difficult to update
        // code when the DB schema changes.  In addition this will reduce duplication of SQL statements.

        //Return a WSClient that is prepared for a read.  This lacks the selection of a partition.
        private static WSClient CreateGenericUODBRead(string sql) {
            WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE);
            ws.PartitionType = WstPartitionType.Logical;
            ws.CommandSql = sql;
            return ws;
        }

        //Returns an object that encapsulates the result of a scalar select statement.  Grabs data from one
        //of the UODBs, determined by the hash value.  Use this for data that is partitioned across UODBs.
        private static object ExecuteUODBReadOne(string sql, ulong hashVal) {
            WSClient ws = CreateGenericUODBRead(sql);
            ws.SetHashVal(hashVal);
            return ws.ExecuteScalar();
        }

        //Returns an object that encapsulates the result of a scalar select statement.  Grabs data from any
        //of the UODBs.  Use this for data that is synchronized across all UODBs.
        private static object ExecuteUODBReadAny(string sql) {
            WSClient ws = CreateGenericUODBRead(sql);
            ws.Partition = WstCommand.AnyPartition;
            return ws.ExecuteScalar();
        }

        //returns a WSClient that is prepared for a write statement.  As with reads, the partition
        //selection information is left for later.
        private static WSClient CreateGenericUODBWrite(string sql) {
            WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE);
            ws.PartitionType = WstPartitionType.Logical;
            ws.CommandSql = sql;
            return ws;
        }

        //Excute a write(update or delete) on a single partition, determined by the hashVal.
        private static void ExecuteUODBWriteOne(string sql, ulong hashVal) {
            WSClient ws = CreateGenericUODBWrite(sql);
            ws.SetHashVal(hashVal);
            ws.ExecuteNonQuery();
        }

        //Execute a write(update or delete) on all partitions.
        private static void ExecuteUODBWriteAll(string sql) {
            WSClient ws = CreateGenericUODBWrite(sql);
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;

                    ws.ExecuteNonQuery();
                }
        }

        /////////////////////////////////////////
        // Rating and Culture queries

        public static byte GetRatingSystemIdFromCountry(byte countryId)
        {
            byte ratingSystemId = RATING_SYS_NONE;
            string sql = "select i_rating_system_id from dbo.t_region_rating_systems where ti_country_id = " + countryId.ToString();

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    ratingSystemId = (byte)(int)ret;
                }

                return ratingSystemId;
            }
        }

        public static byte GetRatingId(byte ratingSystemId, byte ratingRank)
        {
            byte ratingId = RATING_ID_NONE;
            string sql = "select i_rating_id from  dbo.t_rating_system_ratings where i_rating_system_id =" + ratingSystemId.ToString() + " and i_rank = " + ratingRank.ToString();

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    ratingId = (byte)(int)ret;
                }

                return ratingId;
            }
        }


        ///////////////////////////////////////////////////////////////////////////////
        // country, language and culture

        public static readonly int TotalLiveCountryCount = CountryLanguage.GetAllCountryIds().Length;
        public static readonly int TotalLiveCultureCount = CountryLanguage.GetAllCultureIds().Length;

        public static int GetCultureIndex(int[] cultureIds, byte countryId, int languageId)
        {
            int index = -1;
            int cultureId = CountryLanguage.GetCultureId(countryId, (ushort)languageId);
            for (int i = 0; i < cultureIds.GetLength(0) && cultureIds[i] != 0; i++)
            {
                if (cultureIds[i] == cultureId)
                {
                    index = i;
                    break;
                }
            }
            return index;
        }

        public static byte GetLiveCountryIdFromCulture(int cultureId)
        {
            byte countryId = 0;
            string sql = "select ti_country_id from dbo.t_cultures where ti_xbox_live_supported = 1 and i_culture_id =" + cultureId.ToString();

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    countryId = (byte)ret;
                }

                return countryId;
            }
        }

        //////////////////////////////////////////////////////////////////
        // console id
        // add console id to UODB. It is for license. If you make console id = "", the default console "XE.024195370001" will be used. Otherwise, you should create
        // your own unique console id.
        public static string AddConsoleId(ulong machineId)
        {
            return AddConsoleId(machineId, "");
        }

        public static string AddConsoleId(ulong machineId, string console)
        {
            if (console == null || console == "")
            {
                console = "XE.024195370001";
            }

            if (machineId == 0)
            {
                machineId = MachineEditor.AllocateMachinePuid(MachineType.Xbox360);
            }

            MachineEditor.CreateOrUseExistingName(console, null, machineId);
            return console;
        }

        public static string AddConsoleId(ulong machineId, string console, string partNumber)
        {
            console=AddConsoleId(machineId, console);

            MachineEditor mach=MachineEditor.FromName(console);
            mach.ConsoleCertificatePartNumber=Hexer.unhex(partNumber);

            return console;
        }

        //////////////////////////////////////////////////////////////////
        // Reward id for a subscription offer

        public static void AddRewardId(ulong offerId, int tier, int rewardId)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_offer_subscription_reward";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@bi_offer_id", offerId);
                    ws.AddParameter("@ti_country_id", 103);
                    ws.AddParameter("@i_subscription_tier_id", tier);
                    ws.AddParameter("@dt_start_date", DateTime.UtcNow.AddMonths(-10));
                    ws.AddParameter("@dt_end_date", DateTime.UtcNow.AddMonths(10));
                    ws.AddParameter("@i_reward_id", rewardId);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        public static void RemoveRewardId(ulong offerId, int rewardId)
        {
            string sql = "delete from dbo.t_offer_subscription_rewards where bi_offer_id=0x" + offerId.ToString("x") + " and i_reward_id=" + rewardId;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;

                    ws.ExecuteNonQuery();
                }
            }
        }

        //---------------------------------------------------------------------
        // Title and Offer

        // content enumerate
        public static int GetContentEnumerateCount(uint offerType, uint paymentType)
        {
            string sql = "select count(distinct o.bi_offer_id) from t_offers o " +
            "inner join t_offer_regions ore on o.bi_offer_id = ore.bi_offer_id " +
            "inner join t_title_offers t on o.bi_offer_id = t.bi_offer_id " +
            "where (o.i_offer_type_id & 0x" + offerType.ToString("x") + ") <> 0 " +
            "and (ore.i_payment_type_id & 0x" + paymentType.ToString("x") + ") <> 0 " +
            "and ore.ti_country_id = 103 " +
            "and ore.i_tier_required = 3 " +
            "and t.i_title_id = 0xFFFE07D1 " + // xenon dashboard
            "and o.i_policy_flags <> 1024";   // do not enumerate

            return (int)ExecuteSQLScalar(sql, null);
        }


        public static uint GetTitleId(ulong offerId)
        {
            string sql = string.Format("select i_title_id  from t_title_offers where bi_offer_id = 0x{0}", offerId.ToString("X"));


            return (uint)((int)ExecuteSQLScalar(sql, null));
        }

        // get some content title ids for ContentEnumerate stress testing
        public static uint[] GetTitleIds()
        {
            string sql = "select distinct t.i_title_id from dbo.t_offers o inner join dbo.t_title_offers t on o.bi_offer_id = t.bi_offer_id where o.ti_console_type_id = 2 and i_offer_type_id = 2";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;

                ws.CommandSql = sql;

                ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);

                using (WstDataReader r = ws.Execute())
                {
                    List<uint> titleIds = new List<uint>();
                    while (r.Read())
                    {
                        titleIds.Add((uint)r.GetInt32(0));
                    }

                    r.Close();

                    uint hr = (uint)ws.GetIntParameter("@RETVAL");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }

                    return titleIds.ToArray();
                }
            }
        }

        public static string GetOfferCategoryName(int categoryId, int cultureId)
        {
            string name = "";
            string sql = "select vc_category_name from dbo.t_offer_category_culture_details where i_category_id = " + categoryId + " and i_culture_id =" + cultureId;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    name = (string)ret;
                }

                return name;
            }
        }

        public static string GetOfferSKU(ulong offerId)
        {
            string offerSku = "";
            string sql = "select vc_sku from dbo.t_dmp_offer_details do inner join dbo.t_offer_skus osku on do.i_revenue_sku_id = osku.i_sku_id where do.bi_offer_id = 0x" + offerId.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                object ret = ws.ExecuteScalar();
                if (ret != null)
                {
                    offerSku = (string)ret;
                }

                return offerSku;
            }
        }

       
        public class UserSubscription
        {
            public ulong bi_primary_puid;
            public ulong bi_offer_id;
            public int i_instances;
            public int i_puid_is_machine;
            public DateTime dt_start_date;
            public DateTime dt_end_date;
            public int i_subscription_status_id;
            public int i_transaction_flags;
            public short si_hash_bucket;
            public DateTime dt_change_datetime;
        }

        public static void UpdateSubscriptionofferDetails(Guid offerId, Guid offerInstanceId,ulong userPuid,ulong uodbofferId)
        {
            string sql = string.Format("Update t_subscriptions set uid_catalog_offerid='{0}',uid_catalog_offerinstance_id='{1}' where bi_primary_puid={2} and bi_offer_id={3}", offerId.ToString(), offerInstanceId.ToString(), userPuid, "0x"+uodbofferId.ToString("X"));
            ExecuteUODBWriteOne(sql,userPuid);
        }

        public static void UpdateSubscriptionofferDetails(Guid offerId, Guid offerInstanceId, ulong userPuid, Guid origOfferId, ulong newlegacyOfferId)
        {
            string sql = string.Format("Update t_subscriptions set uid_catalog_offerid='{0}',uid_catalog_offerinstance_id='{1}', bi_offer_id = 0x{2} where bi_primary_puid={3} and uid_catalog_offerid='{4}'", offerId.ToString(), offerInstanceId.ToString(), newlegacyOfferId.ToString("X"), userPuid, origOfferId.ToString());
            ExecuteUODBWriteOne(sql, userPuid);
        }

        public static void UpdateSubscriptionofferAndOwnerPuid(Guid offerId, Guid offerInstanceId, ulong userPuid, ulong uodbofferId,ulong subscriptionOwnerPuid)
        {
            string sql = string.Format("Update t_subscriptions set uid_catalog_offerid='{0}',uid_catalog_offerinstance_id='{1}',bi_subscription_owner_puid={4} where bi_primary_puid={2} and bi_offer_id={3}", offerId.ToString(), offerInstanceId.ToString(), userPuid, "0x" + uodbofferId.ToString("X"), "0x" + subscriptionOwnerPuid);
            ExecuteUODBWriteOne(sql, userPuid);
        }


        public static void UpdateSubscriptionofferDetailsServiceInstance(ulong userPuid, Guid offerId, string serviceInstanceId)
        {
            string sql = string.Format("Update t_subscriptions set vc_svc_instance_id ='{0}' where bi_primary_puid={1} and  uid_catalog_offerid='{2}'", serviceInstanceId.ToString(), userPuid, offerId.ToString());
            ExecuteUODBWriteOne(sql, userPuid);
        }


        public static void UpdateSubscriptionofferDetails(Guid offerId, Guid offerInstanceId, ulong userPuid, Guid origOfferId)
        {
            string sql = string.Format("Update t_subscriptions set uid_catalog_offerid='{0}',uid_catalog_offerinstance_id='{1}' where bi_primary_puid={2} and uid_catalog_offerid='{3}'", offerId.ToString(), offerInstanceId.ToString(), userPuid, origOfferId.ToString());
            ExecuteUODBWriteOne(sql, userPuid);
        }

        // for OfferingPurchase stress
        public static void SaveUserSubscription(ulong userPuid, ArrayList subscriptions)
        {
            // save the user's subscriptions
            string sql = "select bi_primary_puid, bi_offer_id, i_instances, i_puid_is_machine, dt_start_date, ";
            sql += "dt_end_date, i_subscription_status_id, i_transaction_flags, si_hash_bucket, dt_change_datetime ";
            sql += "from t_subscriptions where bi_primary_puid = 0x" + userPuid.ToString("X");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                using (WstDataReader dr = ws.Execute())
                {
                    while (dr.Read())
                    {
                        UserSubscription sub = new UserSubscription();
                        sub.bi_primary_puid = (ulong)dr.GetInt64(0);
                        sub.bi_offer_id = (ulong)dr.GetInt64(1);
                        sub.i_instances = dr.GetInt32(2);
                        sub.i_puid_is_machine = dr.GetInt32(3);
                        sub.dt_start_date = dr.GetDateTime(4);
                        sub.dt_end_date = dr.GetDateTime(5);
                        sub.i_subscription_status_id = dr.GetInt32(6);
                        sub.i_transaction_flags = dr.GetInt32(7);
                        sub.si_hash_bucket = dr.GetInt16(8);
                        sub.dt_change_datetime = dr.GetDateTime(9);

                        subscriptions.Add(sub);
                    }

                    dr.Close();
                }
            }
        }

        public static void UpdateSubscriptionOfferId(ulong userPuid, ulong offerId)
        {
            // now dummy update the user's subscription to a silver subscription
            string sql = "update t_subscriptions set bi_offer_id = 0x" + offerId.ToString("X") +
                " where bi_primary_puid = 0x" + userPuid.ToString("X");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                int rowsAffected = ws.ExecuteNonQuery();
                if (rowsAffected != 2 )  // a new trigger is added to update changedtime, so two rows returned.
                    throw new UnexpectedTestResultException("Expected one row to be updated in t_subscriptions. Actual = " + rowsAffected.ToString());
            }
        }

        public static void UpdateSubscriptionOfferId(ulong userPuid, ulong offerId, int numRowaffected)
        {
            // now dummy update the user's subscription to a silver subscription
            string sql = "update t_subscriptions set bi_offer_id = 0x" + offerId.ToString("X") +
                " where bi_primary_puid = 0x" + userPuid.ToString("X");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                int rowsAffected = ws.ExecuteNonQuery();
                if (rowsAffected < numRowaffected)  // a new trigger is added to update changedtime, so at least such many of  rows should returned returned.
                    throw new UnexpectedTestResultException("Expected one row to be updated in t_subscriptions. Actual = " + rowsAffected.ToString());
            }
        }



        public static void UpdateSubscriptionOfferId(ulong userPuid, ulong curOfferId, ulong offerId)
        {
            // now dummy update the user's subscription to a silver subscription
            string sql = "update t_subscriptions set bi_offer_id = 0x" + offerId.ToString("X") +
                " where bi_primary_puid = 0x" + userPuid.ToString("X") + " and bi_offer_id = 0x" + curOfferId.ToString("X");

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                int rowsAffected = ws.ExecuteNonQuery();
                if (rowsAffected < 1)  // a new trigger is added to update changedtime, so at least such many of  rows should returned returned.
                    throw new UnexpectedTestResultException("Expected one row to be updated in t_subscriptions. Actual = " + rowsAffected.ToString());
            }
        }
        /////////////////////////////////////
        // Banner related calls

        //Return whether this offer should be visible for a given region and tier.
        public static bool IsOfferVisibleForRegionAndTier(ulong offerId, int countryId, int tier) {
            string sql = "select count(*) from t_offer_regions where bi_offer_id = 0x" +
                String.Format("{0:x}", offerId) + " and i_tier_required = " +
                tier + " and ti_country_id = " + countryId;
            object ans = ExecuteUODBReadAny(sql);
            if (ans == null) {
                throw new UnexpectedTestResultException("Error!  No result returned from select statement:" + sql);
            }
            //the offer should be visible for this tier if there's at least one row present.
            bool shouldBeVisible = ((int) ans != 0);
            return shouldBeVisible;
        }


        /////////////////////////////////////
        // Subscription related queries

        //Return the tier value that p_xbos_subscription_details would use.  This obeys the
        //following rules:
        //If there is a row in t_offer_regions with the exact tier match, then use that.
        //Otherwise if there's one of a higher tier, then use that.
        //Otherwise use one of a lower tier.
        //The rationale for that is for upsell--attempt to show the user a subscription they cannot
        //have at their current tier.
        public static uint GetSubscriptionDetailsTierValue(ulong bi_offer_id, int i_country_id,
                                                    uint i_payment_type_id, uint i_tier_required,
                                                    bool printDebugInfo) {
            string sql = "SELECT TOP 1 " +  //straight-up grab this info from the xbos sproc
                " ore.i_tier_required FROM " +
                " dbo.t_offers o INNER JOIN " +
                " dbo.t_offer_regions ore ON ore.bi_offer_id = o.bi_offer_id INNER JOIN " +
                " dbo.t_title_offers tof ON tof.bi_offer_id = o.bi_offer_id WHERE " +
                " o.bi_offer_id = 0x" + bi_offer_id.ToString("X") + " AND " +
                " (o.ti_console_type_id = 2 or o.ti_console_type_id = 3) AND " +
                " ore.ti_country_id = " + i_country_id + " AND " +
                " (ore.i_payment_type_id & 0x" + i_payment_type_id.ToString("X") + ") <> 0 " +
                " ORDER BY " +
                " CASE " +
                " WHEN ore.i_tier_required = " + i_tier_required + " THEN 1 " +
                " WHEN ore.i_tier_required > " + i_tier_required + " THEN 2 " +
                " WHEN ore.i_tier_required < " + i_tier_required + " THEN 3 " +
                " END ASC ";

            if (printDebugInfo) {
                Global.RO.Info("Selecting proper i_tier_required value:");
                Global.RO.Info(sql);
            }
            object ans = ExecuteUODBReadAny(sql);
            if (ans == null) {
                throw new UnexpectedTestResultException("Cannot obtain correct tier_required value!  " +
                                                        "Row missing in t_offer_regions!");
            } else {
                return (uint) ((int) ans);
            }
        }

        ////////////////////////////////////////
        /// Subscription-related UODB queries.
        //
        //Currently the following strucutres and queries retrieve a subset of info related to an
        //offer.  If more columns are needed from a table, expand the structure and retrieve the
        //query from the row as well.  The only information required to perform each of the queries
        //should be primary keys.


        public class OfferInfo {
            public ulong offerId;
            public int offerType;
            public uint titleCategory;
            public byte duration;  //this is split from si_global_details because the column is
            public byte frequency; //essentially overloaded
        }

        //Retrieve info related to subscriptions from the t_offers table.
        public static void QuerySubInfoForOffer(ulong bi_offer_id, bool printDebugInfo,
                                    out OfferInfo result) {
            string sql = "SELECT i_offer_type_id, i_bitfilter, si_global_offer_details from t_offers " +
                "where bi_offer_id = 0x" + bi_offer_id.ToString("X");
            if (printDebugInfo) {
                Global.RO.Info(sql);
            }
            WSClient ws = CreateGenericUODBRead(sql);
            ws.Partition = WstCommand.AnyPartition;

            using (WstDataReader myDataReader = ws.Execute()) {
                if (myDataReader.Read()) {
                    result = new OfferInfo();
                    result.offerId = bi_offer_id;
                    result.offerType = myDataReader.GetInt32(0);
                    result.titleCategory = (uint) myDataReader.GetInt32(1);
                    int si_global_offer_details = myDataReader.GetInt16(2);
                    result.duration = (byte) ((si_global_offer_details >> 4) & 0xf);
                    result.frequency = (byte) ((si_global_offer_details >> 1) & 0x7);
                    myDataReader.Close();
                } else {
                    myDataReader.Close();
                    throw new UnexpectedTestResultException("SQL Error reading from t_offers.  Possibly no rows returned.");
                }
            }

        }

        public class OfferCultureDetailsInfo {
            public ulong offerId;
            public int culture;
            public string offerName;
            public string sellText;
            public DateTime dateChanged;
        }

        //Return the row, given an offerid and culture.
        public static void QueryOfferCultureDetails(ulong bi_offer_id, int culture, bool printDebugInfo,
                                             out OfferCultureDetailsInfo result) {
            string sql = "SELECT vc_name, vc_sell_text, dt_change_datetime from t_offer_culture_details " +
                "where bi_offer_id = 0x" + bi_offer_id.ToString("X") + " AND i_culture_id = " + culture;
            if (printDebugInfo) {
                Global.RO.Info(sql);
            }
            WSClient ws = CreateGenericUODBRead(sql);
            ws.Partition = WstCommand.AnyPartition;

            using (WstDataReader myDataReader = ws.Execute()) {
                if (myDataReader.Read()) {
                    result = new OfferCultureDetailsInfo();
                    result.offerId = bi_offer_id;
                    result.culture = culture;
                    result.offerName = myDataReader.GetString(0);
                    result.sellText = myDataReader.GetString(1);
                    result.dateChanged = myDataReader.GetDateTime(2);
                    myDataReader.Close();
                } else {
                    myDataReader.Close();
                    throw new UnexpectedTestResultException("SQL Error reading from t_offer_culture_details.  Possibly no rows returned.");
                }
            }
        }

        public class SubscriptionsInfo {
            public ulong offerId;
            public ulong userPuid;
            public string instanceID;
            public int subscriptionStatus;
            public DateTime startDate;
            public DateTime endDate;
        }

        public static void QuerySubscriptions(ulong bi_offer_id, ulong bi_user_puid, bool printDebugInfo,
                                       out SubscriptionsInfo result) {
            string sql = "SELECT vc_svc_instance_id, i_subscription_status_id, dt_start_date, dt_end_date " +
                "from t_subscriptions where bi_offer_id = 0x" + bi_offer_id.ToString("X") +
                " and bi_primary_puid = 0x" + bi_user_puid.ToString("X");
            if (printDebugInfo) {
                Global.RO.Info(sql);
            }
            WSClient ws = CreateGenericUODBRead(sql);
            ws.SetHashVal(bi_user_puid);

            using (WstDataReader myDataReader = ws.Execute()) {
                if (myDataReader.Read()) {
                    result = new SubscriptionsInfo();
                    result.offerId = bi_offer_id;
                    result.userPuid = bi_user_puid;
                    result.instanceID = myDataReader.GetString(0);
                    result.subscriptionStatus = myDataReader.GetInt32(1);
                    result.startDate = myDataReader.GetDateTime(2);
                    result.endDate = myDataReader.GetDateTime(3);
                    myDataReader.Close();
                } else {
                    myDataReader.Close();
                    //we may be allowed to use a value of no returned rows.  In this case return
                    //null and have the caller deal with it as they see fit.
                    result = null;
//                    throw new UnexpectedTestResultException("SQL Error reading from t_subscriptions.  Possibly no rows returned.");
                }
            }
        }

        public class TitleOfferInfo {
            public ulong offerId;
            public uint titleId;
        }

        public static void QueryTitleOffers(ulong bi_offer_id, bool printDebugInfo,
                                     out TitleOfferInfo result) {
            string sql = "SELECT i_title_id from t_title_offers where bi_offer_id = 0x" + bi_offer_id.ToString("X");
            if (printDebugInfo) {
                Global.RO.Info(sql);
            }

            WSClient ws = CreateGenericUODBRead(sql);
            ws.Partition = WstCommand.AnyPartition;
            using (WstDataReader myDataReader = ws.Execute()) {
                if (myDataReader.Read()) {
                    result = new TitleOfferInfo();
                    result.offerId = bi_offer_id;
                    result.titleId = (uint) myDataReader.GetInt32(0);
                } else {
                    throw new UnexpectedTestResultException("SQL Error reading from t_title_offers!");
                }

            }
        }

        public class TitleCultureDetailsInfo {
            public uint titleId;
            public int culture;
            public string titleName;
        }

        public static void QueryTitleCultureDetails(uint i_title_id, int culture, bool printDebugInfo,
                                             out TitleCultureDetailsInfo result) {
            string sql = "SELECT vc_name from t_title_culture_details where i_title_id = 0x" +
                i_title_id.ToString("X") + " and i_culture_id = " + culture;
            if (printDebugInfo) {
                Global.RO.Info(sql);
            }

            WSClient ws = CreateGenericUODBRead(sql);
            ws.Partition = WstCommand.AnyPartition;

            using (WstDataReader myDataReader = ws.Execute()) {
                if (myDataReader.Read()) {
                    result = new TitleCultureDetailsInfo();
                    result.titleId = i_title_id;
                    result.culture = culture;
                    result.titleName = myDataReader.GetString(0);
                } else {
                    throw new UnexpectedTestResultException("SQL Error reading from t_title_culture_details!");
                }
            }
        }

        public class BaseOffersInfo {
            public ulong offerId;
            public byte tierProvided;
        }

        public static void QueryBaseOffers(ulong bi_offer_id, bool printDebugInfo,
                                    out BaseOffersInfo result) {
            string sql = "SELECT i_tier_id from t_base_offers where bi_offer_id = 0x" +
                bi_offer_id.ToString("X");
            if (printDebugInfo) {
                Global.RO.Info(sql);
            }

            WSClient ws = CreateGenericUODBRead(sql);
            ws.Partition = WstCommand.AnyPartition;

            using (WstDataReader myDataReader = ws.Execute()) {
                if (myDataReader.Read()) {
                    result = new BaseOffersInfo();
                    result.offerId = bi_offer_id;
                    result.tierProvided = (byte) myDataReader.GetInt32(0);
                } else {
                    result = null;
//                    throw new UnexpectedTestResultException("SQL Error reading from t_base_offers!");
                }
            }
        }

//right thing to do is take all the matching ones and return them.  Then have the caller filter out
//by relation type id.

        public class OfferRelationsInfo {
            public ulong offerId;
            public ulong relatedOfferId;
            public int relationType;
        }

        public static void QueryOfferRelations(ulong bi_offer_id, bool printDebugInfo,
                                        out OfferRelationsInfo [] result) {
            string sql = "SELECT bi_related_offer_id, i_relation_type_id from t_offer_relations where bi_offer_id = 0x" +
                bi_offer_id.ToString("X");
            if (printDebugInfo) {
                Global.RO.Info(sql);
            }
            WSClient ws = CreateGenericUODBRead(sql);
            ws.Partition = WstCommand.AnyPartition;

            ArrayList relatedOffers = new ArrayList();

            using (WstDataReader myDataReader = ws.Execute()) {
                while (myDataReader.Read())
                {
                    OfferRelationsInfo row = new OfferRelationsInfo();
                    row.offerId = bi_offer_id;
                    row.relatedOfferId = (ulong) myDataReader.GetInt64(0);
                    row.relationType = (int) myDataReader.GetInt32(1);
                    relatedOffers.Add(row);
                }
            }
            result = (OfferRelationsInfo []) relatedOffers.ToArray(typeof(OfferRelationsInfo));
        }


        //Return an array of all the prices listed in t_offer_regions that match the offer, tier,
        //payment type, etc.  If there is no match, returns an empty array.
        public static void RetrievePrices(ulong bi_offer_id, uint i_payment_type_id, uint i_tier_required,
                                      int cultureId, int country, bool printDebugInfo,
                                      out OfferPrice [] result) {
            string sql = "select i_payment_type_id, i_price_whole, i_price_Fractional, si_specific_offer_details "+
                "from t_offer_regions where bi_offer_id = 0x" + bi_offer_id.ToString("X") +
                " AND ((i_payment_type_id & 0x" + i_payment_type_id.ToString("X") + ") <> 0)" +
                " AND i_tier_required = " + i_tier_required +
                " AND ti_country_id = " + country;
            if (printDebugInfo) {
                Global.RO.Info(sql);
            }

            WSClient ws = CreateGenericUODBRead(sql);
            ws.Partition = WstCommand.AnyPartition;

            ArrayList priceList = new ArrayList();

            using (WstDataReader myDataReader = ws.Execute()) {
                while (myDataReader.Read())
                {
                    OfferPrice price = new OfferPrice();
                    price.PaymentType = (uint)myDataReader.GetInt32(0);
                    price.WholePrice = (int)myDataReader.GetInt32(1);
                    price.FractionalPrice = (int) myDataReader.GetInt32(2);
                    int specificDetails = (int) myDataReader.GetInt16(3);

                    price.TaxType = (byte) (specificDetails & 0x7);
                    Global.RO.Info(i_payment_type_id + "   " + price.WholePrice + "  " +
                                   price.FractionalPrice + "  " + cultureId);
                    price.PriceText = XeFormatPrice(price.PaymentType, price.WholePrice,
                                                    price.FractionalPrice, cultureId);
                    price.PriceTextLength = (ushort)price.PriceText.Length;
                    priceList.Add(price);
                }
                myDataReader.Close();
            }
            result = (OfferPrice []) priceList.ToArray(typeof(OfferPrice));
        }

//This taken from private\common\billing\Price.cs and modified.
        private static string XeFormatPrice(uint paymentType, int wholePrice, int fractionalPrice, int cultureID)
        {
            double priceValue = (double)(wholePrice) + ((double)(fractionalPrice) / 100);

            string formattedPrice = "";

            // if the lcid is fake, we need to fix it
            cultureID %= 100000;
            CultureInfo ci;
            try
            {
                ci = new CultureInfo(cultureID);
            }
            catch
            {
                throw new Exception("Locale.GetValidLCID: provided LCID does not map to a real LCID");
            }

            NumberFormatInfo nfi = ci.NumberFormat;

            // based on payment type, determine the if we need to do special cases
            switch ((PaymentTypeEnum)paymentType)
            {
                case PaymentTypeEnum.CreditCard:
                    switch (cultureID)
                    {
                        case 1033: // US
                            nfi.CurrencySymbol = "\u0024";
                            break;

                        case 2057: // UK
                            nfi.CurrencySymbol = "\u00A3";
                            break;

                        case 1041: // Japan
                            nfi.CurrencySymbol = "\u00A5";
                            break;

                        case 1042: // S. Korea
                            nfi.CurrencySymbol = "\u20A9";
                            break;
                    }
                    formattedPrice = priceValue.ToString("c", nfi);
                    break;

                case PaymentTypeEnum.Points:

                    // points do not have fractions
                    nfi.NumberDecimalDigits = 0;
                    nfi.CurrencyDecimalDigits = 0;
                    nfi.CurrencySymbol = "\u00A4";
                    nfi.CurrencyPositivePattern = 1;
                    nfi.CurrencyNegativePattern = 5;
                    formattedPrice = Convert.ToInt32(priceValue).ToString("c", nfi);
                    break;

                case PaymentTypeEnum.Token:
                default:
                    formattedPrice = "";
                    return formattedPrice;
            }

            return formattedPrice;
        }


        public static bool GetServiceComponentId(long offerId, out string serviceComponentId)
        {
            return GetServiceComponentId(offerId, out serviceComponentId, null);
        }

        public static bool GetServiceComponentId(long offerId, out string serviceComponentId, string serviceComponentIdDefaultValue)
        {
            serviceComponentId = serviceComponentIdDefaultValue;
            string sql = "select vc_billing_svc_component_id from t_offers where bi_offer_id = " + offerId;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        serviceComponentId = r.GetString(0);
                    }

                    r.Close();
                    return true;
                }
            }
        }

        public static bool GetServiceComponentId(string instanceId, out string serviceComponentId)
        {
            return GetServiceComponentId(instanceId, out serviceComponentId, null);
        }

        public static bool GetServiceComponentId(string instanceId, out string serviceComponentId, string serviceComponentIdDefaultValue)
        {
            serviceComponentId = serviceComponentIdDefaultValue;
            string sql = "select tof.vc_billing_svc_component_id from t_offers tof inner join t_subscriptions ts on tof.bi_offer_id = ts.bi_offer_id where ts.vc_svc_instance_id = '" + instanceId + "'";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    if (r.Read())
                    {
                        serviceComponentId = r.GetString(0);
                    }

                    r.Close();
                    return true;
                }
            }
        }

        //////////////////////////////////////////////////////////////////
        // Billing audit UODB table

        public static List<AuditInfo> GetAuditInfo(ulong userPuid)
        {
            string sql = "select * from dbo.t_user_audit_info where bi_user_puid = 0x" + userPuid.ToString("x") + " order by dt_change_datetime";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = sql;

                ws.AddParameter(ParamType.RETVAL, "@RETVAL", 0);

                using (WstDataReader r = ws.Execute())
                {
                    List<AuditInfo> auditList = new List<AuditInfo>();
                    while (r.Read())
                    {
                        //r.GetSqlXml(6).Value;
                        AuditInfo info = new AuditInfo((ulong)r.GetInt64(0), r.GetGuid(1),
                            r.GetString(3), r.GetString(4), r.GetString(5),
                            r.GetString(6), DateTime.UtcNow, false);
                        auditList.Add(info);
                    }

                    r.Close();

                    uint hr = (uint)ws.GetIntParameter("@RETVAL");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }

                    return auditList;
                }
            }
        }

        public class EMSOfferInfo
        {
            public enum CatalogUserTypeEnum : uint
            {
                XboxLiveGoldUser = 2,
                XboxLiveSilverUser = 3,
                XboxLiveFamilyGoldUser = 4
            };

            public Guid OfferGuid;
            public Guid OfferInstanceId;
            public int OfferMediaType;

            public override bool Equals(Object other)
            {
                if (other == null || GetType() != other.GetType())
                    return false;

                EMSOfferInfo info = (EMSOfferInfo)other;
                return (this.OfferGuid == info.OfferGuid) && (this.OfferInstanceId == info.OfferInstanceId) && (this.OfferMediaType == info.OfferMediaType);
            }

            public override int GetHashCode()
            {
                return base.GetHashCode();
            }

            public override string ToString()
            {
                string toString = "OfferGuid: " + OfferGuid.ToString() + ", OfferInstanceId: " + OfferInstanceId.ToString() + ", OfferMediaType: " + OfferMediaType;
                return toString;
            }

            // offer id converted to EMS offer guid
            public static Guid OfferIdToOfferingGuid(ulong offerId)
            {
                uint hi32 = (uint)(offerId >> 32);
                uint lo32 = (uint)(offerId & 0x00000000FFFFFFFF);

                string s = String.Format("{0:x8}-0000-4000-8000-0000{1:x8}", lo32, hi32);

                return new System.Guid(s);
            }

            // offer id converted to EMS offer instance id
            public static Guid OfferIdToOfferInstanceId(ulong offerId, int emsUserTypeId, byte countryId, uint uodbPaymentType)
            {
                uint hi32 = (uint)(offerId >> 32);
                uint lo32 = (uint)(offerId & 0x00000000FFFFFFFF);
                uint emsPaymentType = 1;

                if (uodbPaymentType == 4) emsPaymentType = 1;
                else
                    if (uodbPaymentType == 2) emsPaymentType = 2;
                    else {
                        throw new Exception("OfferIdToOfferInstanceId: uodb payment type {0} is not supported by ems catalog" + uodbPaymentType);
                    }


                string s = String.Format("{0:x8}-{1:d1}0{2:x2}-40{3:d2}-8000-0000{4:x8}", lo32, emsUserTypeId, countryId, emsPaymentType, hi32);

                return new System.Guid(s);
            }

            public static int GetMediaTypeFromOfferType(OfferingTypeEnum offerType)
            {
                int mediaType = 0;

                switch (offerType)
                {
                    case OfferingTypeEnum.ArcadeTrial:
                        mediaType = 5; // 360ArcadeDemo
                        break;
                    case OfferingTypeEnum.Content:
                        mediaType = 18; // 360InGameContent
                        break;
                    case OfferingTypeEnum.GameDemo:
                        mediaType = 19; // 360GameDemo
                        break;
                    case OfferingTypeEnum.Theme:
                        mediaType = 20; // 360Theme
                        break;
                    case OfferingTypeEnum.Xbox1Game:
                        mediaType = 21; // Xbox1Game
                        break;
                    case OfferingTypeEnum.Tile:
                        mediaType = 22; // GamerTile
                        break;
                    case OfferingTypeEnum.Arcade:
                        mediaType = 23; // 360ArcadeGame
                        break;
                    case OfferingTypeEnum.GameConsumable:
                        mediaType = 24; // 360ConsumableContent
                        break;
                    case OfferingTypeEnum.Video:
                        mediaType = 30; // GameVideo
                        break;
                    case OfferingTypeEnum.GameTrailer:
                        mediaType = 34; // GameTrailer
                        break;
                    default:
                        mediaType = 0;
                        break;
                }

                return mediaType;
            }
        }
    }
}

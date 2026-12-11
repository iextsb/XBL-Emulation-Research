using System;
using System.Collections;
using System.Data;
using System.Text;

using ServerTestFramework.Database;
using xonline.common.config;

using Microsoft.Webstore.WstClient;
using xonline.common.sql.webstore;

namespace ServerTestFramework.LiveService.Billing
{
    /// <summary>
    /// this is a static utility class that loads content offers
    /// </summary>
    public class ContentOfferLoader
    {
#if false
        private const uint BASE_TITLE_ID = 3003000;
        private const uint NUMBER_OF_TITLES = 4;

        // ctor
        public ContentOfferLoader() 
        {

        }

        protected static string[] ServerConnectionStrings()
        {
            ArrayList servers = new ArrayList();

            // for xenon content we need to save it into
            // a) UODB and
            foreach (CUODB server in m_UODBs)
            {
                servers.Add(server.Connection.ConnectionString);
            }
            // b) ProductDB. Xbox.com is separated from Live. It is safe to remove.
            //servers.Add(ConfigUtil.ProductdbConnectionString);
            
            return (string[])(servers.ToArray(typeof(String)));
        }

        private static bool TestOffersExist()
        {
            foreach (string connectionString in ServerConnectionStrings())
            {
                // Data is partitioned by user puid
                SqlCommand command = new SqlCommand();
                SqlConnection conn = new SqlConnection(connectionString);
                conn.Open();
                command.Connection = conn;
                command.CommandType = CommandType.Text;
                command.CommandText = "select count(*) from t_titles where i_title_id >= " + BASE_TITLE_ID + " and i_title_id < " + (BASE_TITLE_ID + NUMBER_OF_TITLES);
        
                SqlDataReader dr = command.ExecuteReader(CommandBehavior.SingleRow);
                while (dr.Read())
                {
                    if (dr.GetInt32(0) < NUMBER_OF_TITLES-1 /*dash counts as 1*/)
                        return false;
                }
                conn.Close();
            }
            return true;
        }


        public static void CreateRandomOffers(bool force)
        {
            Random random = new Random(42);

            // check to see if we've already created these offers
            if (!force && (TestOffersExist() == true))
            {
                Global.RO.Info("CreateRandomOffers() - Offers already exist.");
                return;
            }

            Global.RO.Info("Creating titles and offers. This may take a few minutes...");

            // Create NUMBER_OF_TITLES different titles
            for (int title_number = 0; title_number < NUMBER_OF_TITLES; ++title_number)
            {

                // we need a title that is the dashboard
                uint title_id = 0;
                bool dash = false;
                if (title_number == (NUMBER_OF_TITLES - 1))
                {
                    Global.RO.Info("Creating offers for the dashboard. (title " + (title_number + 1).ToString() + "/" + NUMBER_OF_TITLES.ToString() + ")");
                    dash = true;
                    title_id = 0xfffe000;    // dash
                }
                else
                {
                    Global.RO.Info("Creating offers for title " + (title_number + 1).ToString() + "/" + NUMBER_OF_TITLES.ToString());
                    title_id = BASE_TITLE_ID + (uint)title_number;
                }

                // Insert the title
                InsertTitle(title_id);

                // Insert title ratings
                RatingSystems rating_systems = RatingSystems.GetRatingSystems();
                for (int i = 0; i < rating_systems.Count; i++)
                {
                    int random_rating_index = random.Next(rating_systems[i].Ratings.Count);
                    InsertTitleRating(title_id, (byte)rating_systems[i].Id, (byte)rating_systems[i].Ratings[random_rating_index].Id);
                }


                // Now create 50 offers per title
                for (int offer_number = 0; offer_number < 50; ++offer_number)
                {
                    ulong offer_id = ((ulong)title_id << 32) + (ulong)offer_number;

                    // Clean the offer
                    CleanOffers(offer_id);

                    int package_size = random.Next(5000000) + 1000;
                    int install_size = package_size + random.Next(5000000);
                    int bit_filter = random.Next(0xfffffff);

                    int offer_type = (int)OfferingTypeEnum.Content;
                    string friendly_name = "Content Offer " + offer_number;

                    if (dash && random.NextDouble() > 0.25) // 75% of dash offers will be non-content offers
                    {
                        if (random.NextDouble() > 0.5)
                        {
                            offer_type = (int)OfferingTypeEnum.PointsBundle;
                            friendly_name = "Points Bundle Offer " + offer_number;
                        }
                        else
                        {
                            offer_type = (int)OfferingTypeEnum.GamertagChange;
                            friendly_name = "Gamertag Change Offer " + offer_number;
                        }
                    }

                    // Add the offer
                    AddOffer(title_id, offer_id, package_size, install_size, bit_filter, offer_type, friendly_name);

                    int payment_type = (int)PaymentTypeEnum.Points;
                    switch (offer_type)        // this switch statement looks like overkill.. I know :(
                    {
                        case (int)OfferingTypeEnum.Content:
                            payment_type = (int)PaymentTypeEnum.Points;
                            break;
                        case (int)OfferingTypeEnum.PointsBundle:
                            payment_type = (int)PaymentTypeEnum.Token;
                            break;
                        case (int)OfferingTypeEnum.GamertagChange:
                            payment_type = (int)PaymentTypeEnum.Points;
                            break;
                        default:
                            payment_type = (int)PaymentTypeEnum.Points;
                            break;
                    }


                    Countries supported_countries = new Countries();

                    // Add the offer to 8 regions
                    for (int region_number = 0; region_number < 8; ++region_number)
                    {
                        byte country_id = (byte)supported_countries[random.Next(supported_countries.Count)].Id;

                        // get all cultures for the selected country.
                        TestCultures cultures = TestCultures.GetCountryCultures(country_id);
                        for (int i = 0; i < cultures.Count; ++i)
                        {
                            string name = string.Format("Offer {0} For Title {1}, {2}", offer_number, title_id.ToString("x8"), cultures[i].FriendlyName);
                            string sell_text = string.Format("Offer Sell Text {0}, for {1}", offer_number, cultures[i].FriendlyName);

                            AddOfferCultureDetails(offer_id, cultures[i].CultureId, name, sell_text);
                        }

                        DateTime start_date = new DateTime(2002, 11, 15);
                        DateTime end_date = start_date.AddYears(50);

                        if (random.NextDouble() < 0.15)
                        {
                            // 15% of the start dates should fall after today's date
                            start_date = start_date.AddYears(20);
                        }
                        else
                        {
                            // 15% of the end dates (of those where the start dates weren't affected) should fall before today's date
                            if (random.NextDouble() < 0.15) end_date = DateTime.UtcNow.AddYears(-1);
                        }


                        bool multiple_payment_types = false;
                        // 15% of content offers will be allow credit card payment
                        if (offer_type == (int)OfferingTypeEnum.Content && random.NextDouble() < 0.15)
                            multiple_payment_types = true;

                        for (int tier_required = 3; tier_required <= 6; tier_required += 3)
                        {
                            // 75% of offers will only be for silver subscribers
                            if (tier_required == 3 && random.NextDouble() > 0.25)
                                continue;

                            // Adding this line would make the results non-deterministic
                            // 50% of offers available to bronze users will have an early silver start date
                            // if (tier_required == 6 && random.NextDouble() < 0.5)
                            //    start_date = start_date.AddMonths(-(random.Next(3) + 1));

                            string boid;
                            int price_whole;
                            int price_fractional;
                            if (payment_type == (int)PaymentTypeEnum.CreditCard)
                            {
                                price_whole = random.Next(9) * 2 + 2;
                                price_fractional = random.Next(10) * 10;
                                boid = title_id.ToString("X").PadLeft(8, '0') + "-0000-0000-0000-" + offer_number.ToString("X").PadLeft(12, '0');
                            }
                            else
                            {
                                price_whole = random.Next(50) * 100;
                                price_fractional = 0;
                                boid = "";
                            }
                            byte offer_details = 0;

                            AddOfferRegion(offer_id, country_id, tier_required, payment_type, start_date, end_date, boid, price_whole, price_fractional, offer_details);

                            if (multiple_payment_types)
                            {
                                price_whole = random.Next(9) * 2 + 2;
                                price_fractional = random.Next(10) * 10;

                                AddOfferRegion(offer_id, country_id, tier_required, (int)PaymentTypeEnum.CreditCard, start_date, end_date, boid, price_whole, price_fractional, offer_details);
                            }
                        }
                    }
                }
            }
        } 


        public static void DummyPurchaseItem(ulong userPuid, ulong offerId)
        {
            string sql = "INSERT INTO dbo.t_subscriptions (bi_primary_puid, bi_offer_id, i_puid_is_machine, ";
            sql +=       "i_instances, dt_start_date, dt_end_date, i_subscription_status_id, vc_svc_instance_id, ";
            sql +=       "i_transaction_flags, si_hash_bucket, dt_Change_datetime) ";
            sql +=       "VALUES (";
            sql +=       string.Format("0x{0:x}", userPuid) + ", ";
            sql +=       string.Format("0x{0:x}", offerId) + ", ";
            sql +=       "0, 1, getutcdate(), '12/31/9999', 1, 0, 0x4, 0, getutcdate())";

            // need to change one partition only because there is the User Puid
            UodbWS.ExecuteSQLNonQuery(sql, userPuid);
        }
#endif

        // Played titles
        public static void CleanUserPlayedTitle(uint titleId)
        {
            string sql = "delete from dbo.t_xmsg_user_titles where i_title_id = " + ((int)titleId).ToString();

            // all physical partitions
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;

                    ws.Command.CommandTimeout = 120;   // make it two minutes
                    ws.ExecuteNonQuery();
                }
            }

            System.Threading.Thread.Sleep(50);
        }

        public static void AddUserPlayedTitle(ulong puid, uint title, DateTime lastplayed)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(puid);

                string sql = "insert into dbo.t_xmsg_user_titles(bi_user_puid, i_title_id, i_flags, dt_last_logon, i_sequence, i_creds, i_achievements, si_hash_bucket, dt_change_datetime)";
                sql += "values (" + puid + ", " + (int)title + ", 0x00010000, '" + lastplayed.ToString() + "', 0, 0, 0, " + ws.Partition + ", getutcdate())";
                ws.CommandSql = sql;

                ws.ExecuteNonQuery();
            }

            System.Threading.Thread.Sleep(50);
        }

        // consumables
        public static void InsertOfferAsset(ulong offerId, uint titleId, Asset asset)
        {
            string sql = "exec dbo.p_svc_insert_offer_consumables " + (int)titleId + ", " + (long)offerId + ", " + (int)asset.AssetID + ", " + asset.Quantity;
            
            // all physical partition
            UodbWS.ExecuteSQLNonQuery(sql, null);
        }

        // preview offer
        public static void AddPreviewOffer(ulong offerId, ulong previewOfferId)
        {
            string sql = "insert into dbo.t_offer_relations (bi_offer_id, bi_related_offer_id, i_relation_type_id) values (" + (long)offerId + ", " + (long)previewOfferId + ", 6)";

            // all physical partitions
            object ret = UodbWS.ExecuteSQLNonQuery(sql, null);
            if (ret == null || (int)ret != UodbWS.WstPhysicalPartitionCount())
                throw new UnexpectedTestResultException("SQL failed: " + sql);
        }

        public static void CleanGenre(uint genreId)
        {
            string sql = "select i_title_id from dbo.t_title_genres where i_genre_id = " + genreId;
            ArrayList titles = new ArrayList(4);

            // get all titles for this genre
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = sql;

                using (WstDataReader r = ws.Execute())
                {
                    while (r.Read())
                    {
                        titles.Add((uint)r.GetInt32(0));
                    }

                    r.Close();
                }
            }

            // clean each title
            foreach (uint titleId in titles)
            {
                CleanTitle(titleId);
            }
        }

        public static void CleanTitle(uint titleId)
        {
            // remove data from related tables first
            string sql = "delete from dbo.t_title_genres where i_title_id = " + ((int)titleId).ToString();
            UodbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            sql = "delete from dbo.t_user_title_enumeration_times where i_title_id = " + ((int)titleId).ToString();
            UodbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            sql = "delete from dbo.t_title_trust_constants where i_title_id = " + ((int)titleId).ToString();
            UodbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            sql = "delete from dbo.t_title_culture_details where i_title_id = " + ((int)titleId).ToString();
            UodbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            sql = "delete from dbo.t_title_ratings where i_title_id = " + ((int)titleId).ToString();
            UodbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            sql = "DELETE FROM dbo.t_alternate_titleids where i_title_id = " + ((int)titleId).ToString();
            UodbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            sql = "DELETE FROM dbo.t_title_associated_offers where i_title_id = " + ((int)titleId).ToString();
            UodbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            // clean user has played titles. The table is big and it takes too long to execute
            //command.CommandText = "DELETE FROM dbo.t_xmsg_user_titles where i_title_id = " + titleId.ToString();
            //command.ExecuteNonQuery();

            // clean voucher. This should be in p_svc_clean_offers
            //sql = "delete from dbo.t_vouchers where bi_offer_id in (select bi_offer_id from t_title_offers where i_title_id = " + ((int)titleId).ToString() + ")";
            //TokendbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            ulong ret = 0;
            string tempsql = "select bi_offer_id from t_title_offers where i_title_id = " + ((int)titleId).ToString();

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = WstCommand.AnyPartition;
                ws.CommandSql = tempsql;

                using (WstDataReader myDataReader = ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        ret = (ulong)myDataReader.GetInt64(0);
                        // clean voucher. This should be in p_svc_clean_offers
                        sql = "delete from dbo.t_vouchers where bi_offer_id = " + string.Format("0x{0:x}", ret);
                        TokendbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

                        // clean dmp transaction. This should be in p_svc_clean_offers
                        sql = "delete from dbo.t_dmp_purchase_transaction_offers where bi_offer_id = " + string.Format("0x{0:x}", ret);
                        UserCommercedbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

                        // clean scs transaction. This should be in p_svc_clean_offers
                        sql = "delete from dbo.t_scs_purchaseitem_transactions where bi_offer_id = " + string.Format("0x{0:x}", ret);
                        UserCommercedbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions
                    }
                    myDataReader.Close();
                }
            }


            // clean offer asset. This should be in p_svc_clean_offers
            sql = "delete from dbo.t_offer_consumables where bi_offer_id in (select bi_offer_id from t_title_offers where i_title_id = " + ((int)titleId).ToString() + ")";
            UodbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            // clean user has purchased assets
            sql = "delete from dbo.t_user_assets where i_title_id = " + string.Format("0x{0:x}", ((int)titleId));
            UserCommercedbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            // clean user last access time for title categories
            sql = "delete from dbo.t_user_title_enumeration_times where i_title_id = " + string.Format("0x{0:x}", ((int)titleId));
            UodbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_clean_titles";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@i_title_id", titleId);

                    ws.Command.CommandTimeout = 120;   // make it two minutes
                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        public static void InsertTitle(uint titleId)
        {
            InsertTitle(titleId, 2); // xenon title
        }
        
        public static void InsertTitle(uint titleId, byte consoleType)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_titles";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@i_title_id", titleId);
                    ws.AddParameter("@i_initial_version", 0);
                    ws.AddParameter("@ti_console_type_id", consoleType);    // 0 == xbox1, 1==xboxcom, 2 == xenon, 3==Marketplace

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        public static void InsertTitleRating(uint titleId, byte ratingSystemId, byte ratingId)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_title_rating";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@i_title_id", titleId);
                    ws.AddParameter("@i_rating_system_id", ratingSystemId);
                    ws.AddParameter("@i_rating_id", ratingId);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        public static void InsertTitleCultureDetails(uint titleId, int cultureId, string name, string sellText,
            string publisher, string developer, string genre)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_title_culture_details";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@i_title_id", titleId);
                    ws.AddParameter("@i_culture_id", cultureId);
                    ws.AddParameter("@vc_name", name);
                    ws.AddParameter("@vc_sell_text", sellText);
                    ws.AddParameter("@vc_publisher", publisher);
                    ws.AddParameter("@vc_developer", developer);
                    ws.AddParameter("@vc_genre", genre);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        
        public static void CleanEnumerationTimes(uint titleId)
        {
            string sql = "delete from dbo.t_user_title_enumeration_times where i_title_id = " + string.Format("0x{0:x}", titleId);

            // all physical partitions
            UodbWS.ExecuteSQLNonQuery(sql, null);
        }

        public static void CleanOffers(ulong offerId)
        {
            // clean subscriptions
            string sql = "delete from dbo.t_subscriptions where bi_offer_id = " + string.Format("0x{0:x}", offerId);
            UodbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            // clean dmp transaction
            sql = "delete from dbo.t_dmp_purchase_transaction_offers where bi_offer_id = " + string.Format("0x{0:x}", offerId);
            UserCommercedbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            // clean scs transaction
            sql = "delete from dbo.t_scs_purchaseitem_transactions where bi_offer_id = " + string.Format("0x{0:x}", offerId);
            UserCommercedbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            // clean voucher. This should be in p_svc_clean_offers
            sql = "delete from dbo.t_vouchers where bi_offer_id = " + string.Format("0x{0:x}", offerId);
            TokendbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            // clean offer asset. This should be in p_svc_clean_offers
            sql = "delete from dbo.t_offer_consumables where bi_offer_id = " + string.Format("0x{0:x}", offerId);
            UodbWS.ExecuteSQLNonQuery(sql, null); // all physical partitions

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_clean_offers";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@bi_offer_id", offerId);

                    ws.Command.CommandTimeout = 120;   // make it two minutes
                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        public static void AddOffer(uint titleId, ulong offerId, int packageSize, int installSize, int bitFilter,
            int offerType, string friendlyName, bool IsXenonOffer, byte[] ContentId)
        {
            AddOffer( titleId, offerId, packageSize, installSize, bitFilter, offerType, friendlyName, IsXenonOffer,ContentId,(int)OfferPolicies.PerMachineRights,0);
        }

        public static void AddOffer(uint titleId, ulong offerId, int packageSize, int installSize, int bitFilter,
            int offerType, string friendlyName, bool IsXenonOffer, byte[] ContentId, int policyflags, int licensebits)
        {
            byte consoleTypeId = (byte)(IsXenonOffer ? 2 : 0);

            AddOffer( titleId, offerId, packageSize, installSize, bitFilter,
             offerType, friendlyName, consoleTypeId, ContentId, policyflags, licensebits,
             0, 0, "00000000-0000-0000-0000-000000000000", 0, DateTime.UtcNow.AddYears(-2), DateTime.UtcNow.AddYears(2));
        }

        public static void AddOffer(uint titleId, ulong offerId, int packageSize, int installSize, int bitFilter,
            int offerType, string friendlyName, byte consoleTypeId, byte[] ContentId, int policyflags, int licensebits,
            int esrbId, byte cancelable, string billingSvcComp, int offerFrequencyId, DateTime startDate, DateTime endDate)
        {
            byte [] symKey = new byte[16];
            byte [] publicKey = new byte[284];

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_offers";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@i_title_id", titleId);
                    ws.AddParameter("@bi_offer_id", offerId);
                    ws.AddParameter("@i_ESRB_id", esrbId);
                    ws.AddParameter("@b_cancelable", cancelable);
                    ws.AddParameter("@i_package_size", packageSize);
                    ws.AddParameter("@i_install_size", installSize);
                    ws.AddParameter("@vb_sym_key", symKey);
                    ws.AddParameter("@i_bitfilter", bitFilter);
                    ws.AddParameter("@vc_billing_svc_component_id", billingSvcComp);
                    ws.AddParameter("@i_offer_type_id", offerType);
                    ws.AddParameter("@i_offer_frequency_id", offerFrequencyId);
                    ws.AddParameter("@dt_start_date", startDate);
                    ws.AddParameter("@dt_end_date", endDate);
                    ws.AddParameter("@vc_friendly_name", friendlyName);
                    ws.AddParameter("@vb_public_key", publicKey);
                    ws.AddParameter("@i_policy_flags", policyflags);
                    ws.AddParameter("@ti_console_type_id", consoleTypeId);
                    ws.AddParameter("@i_license_bits", licensebits);
                    if (ContentId != null)
                    {
                        ws.AddParameter("@b_content_id", ContentId);
                    }

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        public static void AddOffer(uint titleId, ulong offerId, int packageSize, int installSize, int bitFilter,
            int offerType, string friendlyName)
        {
            AddOffer(titleId, offerId, packageSize, installSize, bitFilter, offerType, friendlyName, false);
        }
        
        public static void AddOffer(uint titleId, ulong offerId, int packageSize, int installSize, int bitFilter,
            int offerType, string friendlyName, bool IsXenonOffer)
        {
            AddOffer(titleId, offerId, packageSize, installSize, bitFilter, offerType, friendlyName, IsXenonOffer, null);
        }


        public static void AddOfferRegion(ulong offerId, byte countryId, int tierRequired, int paymentType, DateTime startDate, 
            DateTime endDate, string boid, int priceWhole, int priceFractional, ushort offerDetails)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_offer_regions_xenon";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@bi_offer_id", offerId);
                    ws.AddParameter("@ti_country_id", countryId);
                    ws.AddParameter("@i_tier_required", tierRequired);
                    ws.AddParameter("@i_payment_type_id", paymentType);
                    ws.AddParameter("@dt_start_date", startDate);
                    ws.AddParameter("@dt_end_date", endDate);
                    ws.AddParameter("@vc_billing_offer_id", boid);
                    ws.AddParameter("@i_price_whole", priceWhole);
                    ws.AddParameter("@i_price_fractional", priceFractional);
                    ws.AddParameter("@si_specific_offer_details", offerDetails);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        public static void AddOfferCultureDetails(ulong offerId, int culture, string name, string sellText)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_offer_culture_details";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@bi_offer_id", offerId);
                    ws.AddParameter("@i_culture_id", culture);
                    ws.AddParameter("@vc_name", name);
                    ws.AddParameter("@vc_sell_text", sellText);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }


        public static void AddLiveSubscriptionOffer(uint titleID, uint tierID, ulong offerID, int bitFilter,
            int offerType, string friendlyName, bool cancelable, string billingComponentID, uint policyFlags,
                                                    ushort globalOfferDetails, int consoleTypeId)
        {
            InsertSubscription2(titleID, offerID, bitFilter, offerType, friendlyName, cancelable,
                                billingComponentID, policyFlags, globalOfferDetails, consoleTypeId);

            InsertBaseOffer(offerID, tierID);
        }

        public static void AddGameSubscriptionOffer(uint titleID, ulong offerID, int bitFilter,
            int offerType, string friendlyName, bool cancelable, string billingComponentID, uint policyFlags,
                                                    ushort globalOfferDetails, int consoleTypeId)
        {
            InsertSubscription2(titleID, offerID, bitFilter, offerType, friendlyName, cancelable,
                                billingComponentID, policyFlags, globalOfferDetails, consoleTypeId);
        }

        public static void InsertSubscription(uint titleId, ulong offerId, int bitFilter,
            int offerType, string friendlyName, bool cancelable, string billingComponentID, 
                                              uint policyFlags, ushort globalOfferDetails, int consoleTypeId)
        {
            byte [] symKey = new byte[16];
            byte [] publicKey = new byte[284];
            string svcComponentId = "00000000-0000-0000-0000-000000000000";

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_subscriptions";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@i_title_id", titleId);
                    ws.AddParameter("@bi_offer_id", offerId);
                    ws.AddParameter("@i_ESRB_id", 0);
                    ws.AddParameter("@b_cancelable", 0);
                    ws.AddParameter("@i_package_size", 0);
                    ws.AddParameter("@i_install_size", 0);
                    ws.AddParameter("@vb_sym_key", symKey);
                    ws.AddParameter("@i_bitfilter", bitFilter);
                    ws.AddParameter("@vc_billing_svc_component_id", svcComponentId);
                    ws.AddParameter("@i_offer_type_id", offerType);
                    ws.AddParameter("@i_offer_frequency_id", 0);
                    ws.AddParameter("@dt_start_date", new DateTime(2201, 11, 15));
                    ws.AddParameter("@dt_end_date", new DateTime(3000, 12, 31));
                    ws.AddParameter("@vc_friendly_name", friendlyName);
                    ws.AddParameter("@vb_public_key", publicKey);
                    ws.AddParameter("@i_policy_flags", (int)OfferPolicies.PerMachineRights);
                    ws.AddParameter("@si_global_offer_details", globalOfferDetails);
                    ws.AddParameter("@ti_console_type_id", consoleTypeId);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        public static void InsertSubscription2(uint titleId, ulong offerId, int bitFilter,
            int offerType, string friendlyName, bool cancelable, string billingComponentID, 
                                               uint policyFlags, ushort globalOfferDetails, int consoleTypeId)
        {
            byte [] symKey = new byte[16];
            byte [] publicKey = new byte[284];
            string sql = "exec dbo.p_svc_insert_subscriptions ";
            sql += "@i_title_id=" + string.Format("0x{0:x}", titleId) + ", ";
            sql += "@bi_offer_id=" + string.Format("0x{0:x}", offerId) + ", ";
            sql += "@i_ESRB_id=" + (0).ToString() + ", ";
            sql += "@b_cancelable=" + (0).ToString() + ", ";
            sql += "@i_package_size=" + (0).ToString() + ", ";
            sql += "@i_install_size=" + (0).ToString() + ", ";
            sql += "@vb_sym_key=0, ";
            sql += "@i_bitfilter=" + bitFilter.ToString() + ", ";
            sql += "@vc_billing_svc_component_id='00000000-0000-0000-0000-000000000000', ";
            sql += "@i_offer_type_id=" + offerType.ToString() + ", ";
            sql += "@i_offer_frequency_id=" + (0).ToString() + ", ";
            sql += "@dt_start_date='" + (new DateTime(2001, 11, 15)).ToString() + "', ";
            sql += "@dt_end_date='" + (new DateTime(3000, 12, 31)).ToString() + "', ";
            sql += "@vc_friendly_name='" + friendlyName.Replace("'", "''") + "', ";
            sql += "@vb_public_key=0, ";
            sql += "@i_policy_flags=" + ((byte)(OfferPolicies.PerMachineRights)).ToString() + ", ";
            sql += "@si_global_offer_details=" + globalOfferDetails.ToString() + ", ";
            sql += "@ti_console_type_id=" + consoleTypeId.ToString() + "";

            // all physical partitions
            UodbWS.ExecuteSQLNonQuery(sql, null);
        }

        
        public static void InsertBaseOffer(ulong offerID, uint tierID)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_base_offer";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@bi_offer_id", offerID);
                    ws.AddParameter("@i_tier_id", tierID);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }


        public static void InsertOfferRelation(ulong offerID, ulong relatedOfferID, int relationType, int convertMode)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_offer_relations";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@bi_offer_id", offerID);
                    ws.AddParameter("@bi_related_offer_id", relatedOfferID);
                    ws.AddParameter("@i_relation_type_id", relationType);
                    ws.AddParameter("@i_convert_mode", convertMode);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }


        public static void AddOfferSku(int skuId, OfferingSKUType skuType, string sku, string friendlyName)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_offer_sku";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@i_sku_id", skuId);
                    ws.AddParameter("@i_sku_type_id", (int)skuType);
                    ws.AddParameter("@vc_sku", sku);
                    ws.AddParameter("@vc_friendly_name", friendlyName);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        public static void AddDmpOfferDetails(ulong offerId, int revenueSkuId, int categoryId, int campaignId)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_dmp_offer_details";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@bi_offer_id", offerId);
                    ws.AddParameter("@i_revenue_sku_id", revenueSkuId);
                    ws.AddParameter("@i_category_id", categoryId);
                    ws.AddParameter("@i_campaign_id", campaignId);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        // Scs offers are different from dmp offers. PCF files are needed on SCG side.
        public static void AddScsOfferDetails(ulong offerId, int campaignId)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_offer_scs_item_details";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@bi_offer_id", offerId);
                    ws.AddParameter("@i_campaign_id", campaignId);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }


        public static void AddOfferCategoryCultureDetails(int categoryId, int cultureId, string categoryName)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_offer_category_culture_details";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@i_category_id", categoryId);
                    ws.AddParameter("@i_culture_id", cultureId);
                    ws.AddParameter("@vc_category_name", categoryName);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        
        public static void AddOfferCampaign(int campaignId, string friendlyName)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_offer_campaign";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@i_campaign_id", campaignId);
                    ws.AddParameter("@vc_friendly_name", friendlyName);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        public static string ByteString(byte[] byteArray)
        {
            string toString = "";
            for (int i = 0; i < byteArray.GetLength(0); i++)
            {
                toString = toString + byteArray[i].ToString("X2");
            }
            return toString;
        }

        public static void CleanContent(byte[] contentId)
        {
            string content = ByteString(contentId);
            string sql = "DELETE FROM dbo.t_offer_content_details WHERE b_content_id = 0x" + content + " DELETE FROM dbo.t_content_locations WHERE b_content_id = 0x" + content + " DELETE FROM dbo.t_content WHERE b_content_id = 0x" + content;

            // all physical partitions
            UodbWS.ExecuteSQLNonQuery(sql, null);
        }

        public static void AddContent(byte[] contentId, int installSize, int packageSize, byte[] symKey, byte[] publicKey)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_content";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@b_content_id", contentId);
                    ws.AddParameter("@i_install_size", installSize);
                    ws.AddParameter("@i_package_size", packageSize);
                    ws.AddParameter("@vb_sym_key", symKey);
                    ws.AddParameter("@vb_public_key", publicKey);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        public static void AddContentLocations(byte[] contentId, int locationRank, string xrl)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_content_locations";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@b_content_id", contentId);
                    ws.AddParameter("@i_location_rank", locationRank);
                    ws.AddParameter("@vc_XRL", xrl);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        // will check if it is already existing first.
        public static void GrantContentLicense(ulong userPuid, ulong machinePuid, ulong offerId)
        {
            if (!UodbWS.UserHasLicense(userPuid, offerId))
                GrantContentLicense(userPuid, machinePuid, new ulong[] { offerId });
        }

        public static void GrantContentLicense(ulong userPuid, ulong machinePuid, ulong[] offerIds)
        {
            // need to change one partition only because there is the User Puid
            StringBuilder offerXml = new StringBuilder();
            foreach (ulong offerId in offerIds)
            {
                offerXml.Append(string.Format("<o>{0}</o>", (long)offerId));
            }

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.StoredProc = "dbo.p_xbos_grant_offer_licenses_and_assets";
                ws.SetHashVal(userPuid);

                ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@bi_machine_puid", machinePuid);
                ws.AddParameter("@xml_offers", offerXml.ToString());
                ws.AddParameter("@si_hash_bucket", ws.Partition);

                ws.ExecuteNonQuery();

                uint hr = (uint)ws.GetIntParameter("@ret");
                if (HResult.Failed(hr))
                {
                    throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                }
            }
        }
/* Removing obslete function
        public static void GrantVideoLicense(ulong userPuid, ulong machinePuid, System.Guid wmid, System.Guid wmidPC, uint videoType)
        {
            GrantVideoLicense(userPuid, machinePuid, wmid.ToString(), wmidPC.ToString(), videoType);
        }

        // will check if it is already existing first.
        public static void GrantVideoLicense(ulong userPuid, ulong machinePuid, string wmid, string wmidPC, uint videoType)
        {
            string sql = "select bi_user_puid from t_user_video_licenses_console where bi_user_puid = 0x" + userPuid.ToString("x") + " and uid_wmid = '" + wmid + "'";

            object ret = UodbWS.ExecuteSQLScalar(sql, userPuid);
            if (ret == null)
            {
                StringBuilder wmidXml = new StringBuilder();
                StringBuilder wmid2Xml = new StringBuilder();

                wmidXml.Append(string.Format("<w>{0}</w>", wmid));
                wmid2Xml.Append(string.Format("<w>{0}</w>", wmidPC));

                using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    ws.PartitionType = WstPartitionType.Logical;
                    ws.StoredProc = "dbo.p_xbos_grant_video_licenses";
                    ws.SetHashVal(userPuid);

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@bi_user_puid", userPuid);
                    ws.AddParameter("@bi_machine_puid", machinePuid);
                    ws.AddParameter("@xml_console_wmids", wmidXml.ToString());
                    ws.AddParameter("@xml_pc_wmids", wmid2Xml.ToString());
                    ws.AddParameter("@i_video_type_id", videoType);
                    ws.AddParameter("@si_hash_bucket", ws.Partition);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }
*/
        public static void GrantPpvVideoLicense(ulong userPuid, ulong machinePuid, string wmid, uint videoType) 
        {
            GrantPpvVideoLicense(userPuid, machinePuid, wmid, videoType, false);
        }
        
        public static void GrantPpvVideoLicense(ulong userPuid, ulong machinePuid, string wmid, uint videoType, bool acknowledged)
        {
            string sql = "select bi_user_puid from t_user_ppv_licenses where bi_user_puid = 0x" + userPuid.ToString("x") + " and uid_wmid = '" + wmid + "'";

            object ret = UodbWS.ExecuteSQLScalar(sql, userPuid);
            if (ret == null)
            {
                StringBuilder wmidXml = new StringBuilder();

                wmidXml.Append(string.Format("<w expirationHours=\"48\" viewHours=\"24\" viewCount=\"1\">{0}</w>", wmid));

                using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    ws.PartitionType = WstPartitionType.Logical;
                    ws.StoredProc = "dbo.p_xbos_grant_user_ppv_licenses";
                    ws.SetHashVal(userPuid);

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@bi_user_puid", userPuid);
                    ws.AddParameter("@bi_machine_puid", machinePuid);
                    ws.AddParameter("@xml_console_wmids", wmidXml.ToString());
                    ws.AddParameter("@i_video_type_id", videoType);
                    ws.AddParameter("@si_hash_bucket", ws.Partition);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }

                    if (acknowledged) 
                    {
                        ws.ClearParameters();
                        ws.StoredProc = "dbo.p_xbos_acknowledge_user_ppv_license";
                        ws.SetHashVal(userPuid);
                        ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                        ws.AddParameter("@bi_user_puid", userPuid);
                        ws.AddParameter("@uid_wmid", wmid);
                        ws.AddParameter("@i_video_type_id", videoType);
                        
                        ws.ExecuteNonQuery();
                        
                        hr = (uint)ws.GetIntParameter("@ret");
                        if (HResult.Failed(hr))
                        {
                            throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                        }
                    }
                    
                }
            }
        }

        public static void AddTitleGenre(uint titleId, uint genreId)
        {
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.StoredProc = "dbo.p_svc_insert_title_genre";

                    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                    ws.AddParameter("@i_title_id", titleId);
                    ws.AddParameter("@i_genre_id", genreId);

                    ws.ExecuteNonQuery();

                    uint hr = (uint)ws.GetIntParameter("@ret");
                    if (HResult.Failed(hr))
                    {
                        throw new UnexpectedTestResultException(ws.GetCallSignature() + " failed with hr = 0x" + hr.ToString("x"));
                    }
                }
            }
        }

        /// <summary>
        /// Update/change the policy flags for an offer
        /// </summary>
        /// <param name="offerId"></param>
        /// <param name="policyFlags"></param>
        public static void UpdateOfferPolicyFlags(ulong offerId, uint policyFlags)
        {
            string sql = "update t_offers set i_policy_flags = " + policyFlags + " where bi_offer_id = " + string.Format("0x{0:x}", offerId);

            // all physical partitions
            UodbWS.ExecuteSQLNonQuery(sql, null); 
        }

        ///
        /// Associated offers
        ///

        public static bool IsAssociatedOfferExists(uint titleId, ulong offerId)
        {
            string sql = string.Format("select count(*) from t_title_associated_offers where bi_offer_id = 0x{0:X} and i_title_id = 0x{1:X}", offerId, titleId);
            bool retBool = false;

            // any partition
            object ret = UodbWS.ExecuteSQLScalar(sql, null);
            if (ret != null)
            {
                if ((int)ret > 0)
                    retBool = true;
            }
            else
                throw new UnexpectedTestResultException("SQL failed: " + sql);

            return retBool;
        }

        public static void InsertAssociatedOffer(uint titleId, ulong offerId)
        {
            if (!IsAssociatedOfferExists(titleId, offerId))
            {
                string sql = string.Format("insert into t_title_associated_offers (i_title_id, bi_offer_id) values (0x{0:X}, 0x{1:X})", titleId, offerId);

                // all physical partitions
                object ret = UodbWS.ExecuteSQLNonQuery(sql, null);
                if (ret == null || (int)ret != UodbWS.WstPhysicalPartitionCount())
                    throw new UnexpectedTestResultException("SQL failed: " + sql);
            }
        }

        public static void DeleteAssociatedOffer(uint titleId, ulong offerId)
        {
            if (IsAssociatedOfferExists(titleId, offerId))
            {
                string sql = string.Format("delete from t_title_associated_offers where bi_offer_id = 0x{0:X} and i_title_id = 0x{1:X}", offerId, titleId);

                // all physical partitions
                object ret = UodbWS.ExecuteSQLNonQuery(sql, null);
                if (ret == null || (int)ret != UodbWS.WstPhysicalPartitionCount())
                    throw new UnexpectedTestResultException("SQL failed: " + sql);
            }
        }

    }
}

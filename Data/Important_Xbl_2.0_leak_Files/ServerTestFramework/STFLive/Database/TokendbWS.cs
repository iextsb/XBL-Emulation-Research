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

using ServerTestFramework.Utilities;

using Microsoft.Webstore.WstClient;
using xonline.common.sql.webstore;
using xonline.common.config;
using xonline.common.billing;

namespace ServerTestFramework.Database
{

    /// <summary>
    /// Interfaces with the TokenDB WebStore - taking into account partitioned tables
    /// </summary>
    public class TokendbWS
    {
        //static constructor
        static TokendbWS()
        {
            //We can catch the first time TokendbWS is referenced here and force the environment to be reset.
            //This doesn't catch cases where the environment is changed after starting, but it's an improvement over never catching it.
            Global.ResetEnvironment();
        }

        // Using Webstore. select statement only, can set to AnyPartition by making hash to null
        public static object ExecuteSQLScalar(string sql, object hash)
        {
            return WebstoreDB.ExecuteSQLScalar(ConfigUtil.TokendbWebstoreApp, sql, hash);
        }

        // Using Webstore. WRITEONLY command type, can set to All Physical Partitions by makeing hash to null
        public static int ExecuteSQLNonQuery(string sql, object hash)
        {
            return WebstoreDB.ExecuteSQLNonQuery(ConfigUtil.TokendbWebstoreApp, sql, hash);
        }

        // Using Webstore. "select count" statement only.  Sums together the scalar returned for each partition and returns that.
        public static uint ExecuteSQLSelectCount(string sql)
        {
            return WebstoreDB.ExecuteSQLSelectCount(ConfigUtil.TokendbWebstoreApp, sql);
        }

        // get the total number of physical partitions
        public static int WstPhysicalPartitionCount()
        {
            return WebstoreDB.WstPhysicalPartitionCount(ConfigUtil.TokendbWebstoreApp);
        }

        // get the logical partition from hash (si_hash_bucket)
        public static int GetHashBucket(object hash)
        {
            return WebstoreDB.GetHashBucket(ConfigUtil.TokendbWebstoreApp, hash);
        }


        //
        // voucher related methods
        //

        public static string GetVoucherHash(string voucherCode)
        {
            byte[] hash = GetVoucherHashBytes(voucherCode);

            string s = "";
            foreach (byte b in hash) s += b.ToString("X2");
            return s;
        }

        public static byte[] GetVoucherHashBytes(string voucherCode)
        {
            return VoucherUtil.GetVoucherHash(voucherCode);
        }

        public static ulong HashVoucherBytes(byte[] voucherHash)
        {
            byte[] bytes = (byte[])voucherHash.Clone();
            System.Array.Resize(ref bytes, 8); //we only use the first 8 bytes to hash
            return BitConverter.ToUInt64(bytes, 0);
        }

        /// <summary>
        /// Returns whether a specific voucher exists.
        /// </summary>
        public static bool DoesVoucherExist(byte[] hash, ulong offer)
        {
            bool exist = false;
            string sql = "SELECT bi_offer_id FROM dbo.t_vouchers WHERE bin_voucher_hash=0x" + Hexer.tohex(hash) + " and bi_offer_id= 0x" + offer.ToString("x");

            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(BitConverter.ToInt64(hash, 0));
                ws.CommandSql = sql;

                if (ws.ExecuteScalar() != null)
                {
                    exist = true;
                }

                return exist;
            }
        }

        // offer id: 0xFFFE000080000001 or -562947805937663
        public static void AddVoucher(string hash, int useCount, byte inScg, byte consoleVersion)
        {
            AddVoucherForOffer(hash, 0xFFFE000080000001, useCount, inScg, consoleVersion);
        }

        public static void AddVoucherForOffer(string hash, ulong offerId, int useCount, byte inScg, byte consoleVersion)
        {
            DeleteVoucher(hash);

            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                byte[] hashBytes = Hexer.unhex(hash);
                ws.SetHashVal(BitConverter.ToInt64(hashBytes, 0));

                string sql = "INSERT INTO [dbo].[t_vouchers] (bin_voucher_hash,bi_offer_id,i_use_count,f_in_scg,f_console_version,si_hash_bucket) VALUES (0x" + hash
                    + ", 0x" + offerId.ToString("X")
                    + ", " + useCount + ", " + inScg + ", " + consoleVersion + ", " + ws.Partition + ")";
                ws.CommandSql = sql;

                ws.ExecuteNonQuery();
            }
        }

        public static void UnuseVoucher(string hash)
        {
            string Query = "DELETE FROM [dbo].[t_vouchers_used] WHERE bin_voucher_hash=0x" + hash;
            byte[] hashBytes = Hexer.unhex(hash);
            ExecuteSQLNonQuery(Query, BitConverter.ToInt64(hashBytes, 0));
        }

        public static void DeleteVoucher(string hash)
        {
            UnuseVoucher(hash);
            string Query = "DELETE FROM [dbo].[t_vouchers] WHERE bin_voucher_hash=0x" + hash;
            byte[] hashBytes = Hexer.unhex(hash);
            ExecuteSQLNonQuery(Query, BitConverter.ToInt64(hashBytes, 0));
        }

        public static int ClearUserVouchers(ulong upuid)
        {
            int FieldsAffected = 0;
            string sql = "DELETE t_vouchers_used WHERE (bi_user_puid = " + upuid + ")";

            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;
                    FieldsAffected += ws.ExecuteNonQuery();
                }
                return FieldsAffected;
            }
        }

        public static void ClearUserVouchers(ulong puid, string token)
        {
            string Query = "DELETE FROM [dbo].[t_vouchers_used] WHERE bi_user_puid = " + puid;
            byte[] hashBytes = Hexer.unhex(GetVoucherHash(token));
            ExecuteSQLNonQuery(Query, BitConverter.ToInt64(hashBytes, 0));
        }

        public static void UnuseToken(string hash)
        {
            string Query = "DELETE FROM [dbo].[t_tokens_used] WHERE bin_token_hash=0x" + hash;
            byte[] hashBytes = Hexer.unhex(hash);
            ExecuteSQLNonQuery(Query, BitConverter.ToInt64(hashBytes, 0));
        }

        public static void DeleteToken(string hash)
        {
            UnuseToken(hash);
            string Query = "DELETE FROM [dbo].[t_tokens] WHERE bin_token_hash=0x" + hash;
            byte[] hashBytes = Hexer.unhex(hash);
            ExecuteSQLNonQuery(Query, BitConverter.ToInt64(hashBytes, 0));
        }

        public static void DeleteToken2(string hash)
        {
            UnuseToken(hash);
            string Query = "DELETE FROM [dbo].[t_tokens_v2] WHERE bin_token_hash=0x" + hash;
            byte[] hashBytes = Hexer.unhex(hash);
            ExecuteSQLNonQuery(Query, BitConverter.ToInt64(hashBytes, 0));
        }

        public static void ClearUserTokens(ulong puid, string token)
        {
            string Query = "DELETE FROM [dbo].[t_tokens_used] WHERE bi_user_puid = " + puid;
            byte[] hashBytes = Hexer.unhex(GetVoucherHash(token));
            ExecuteSQLNonQuery(Query, BitConverter.ToInt64(hashBytes, 0));
        }

        // hashed by offer id
        public static void DeleteUnactivatedBillingTokens(string offerId)
        {
            string Query = "DELETE FROM [dbo].[t_unactivated_billing_tokens] WHERE bi_offer_id = " + offerId;
            ExecuteSQLNonQuery(Query, offerId);
        }

        /// <summary>
        /// Verifies that no tokens are found on any TokenDB partition outside of the specified sequence range
        /// </summary>
        public static bool VerifyExclusiveSequenceRange(string offerId, ulong minSeq, ulong maxSeq)
        {
            bool success = true;
            string Query = "select count(*) from t_unactivated_billing_tokens where bi_offer_id =" + offerId +
                " and vc_sequence_number < " + minSeq.ToString() + " OR vc_sequence_number > " + maxSeq.ToString();
            int rowsCounted = Int32.Parse(ExecuteSQLScalar(Query, offerId).ToString());
            success = success && (rowsCounted == 0);
            return (success);
        }

        /// <summary>
        /// Verifies that one or more tokens are found on every TokenDB partition within the specified sequence range
        /// </summary>
        public static bool VerifySequenceRange(string offerId, ulong minSeq, ulong maxSeq)
        {
            bool success = true;
            string Query = "select count(*) from t_unactivated_billing_tokens where bi_offer_id =" + offerId +
                " and vc_sequence_number >= " + minSeq.ToString() + " AND vc_sequence_number <= " + maxSeq.ToString();
            int rowsCounted = Int32.Parse(ExecuteSQLScalar(Query, offerId).ToString());
            success = success && (rowsCounted != 0);
            return (success);
        }

        // simulate consume a ESP voucher
        public static uint RegisterVoucherUse(byte[] voucherHash, ulong userPuid)
        {
            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.StoredProc = "dbo.p_xuacs_use_voucher";
                ws.SetHashVal(BitConverter.ToInt64(voucherHash, 0));

                ws.AddParameter(ParamType.RETVAL, "@RETVAL", (uint)0);
                ws.AddParameter("@bin_voucher_hash", voucherHash);
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@si_hash_bucket", ws.Partition);

                ws.ExecuteNonQuery();

                return (uint)ws.GetIntParameter("@RETVAL");
            }
        }

        // simulate consume a EMS token
        public static uint RegisterEmsTokenUse(byte[] tokenHash, ulong userPuid)
        {
            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.StoredProc = "dbo.p_xuacs_use_token";
                ws.SetHashVal(BitConverter.ToInt64(tokenHash, 0));

                ws.AddParameter(ParamType.RETVAL, "@hr", (uint)0);
                ws.AddParameter("@bin_token_hash", tokenHash);
                ws.AddParameter("@bi_user_puid", userPuid);
                ws.AddParameter("@si_hash_bucket", ws.Partition);

                ws.ExecuteNonQuery();

                return (uint)ws.GetIntParameter("@hr");
            }
        }

        //---------------NEW TOKEN SUPPORT FOR CATALOG------------------------------------------------------//
        //Re-Adding voucher ADD, UNUSE, DELETE for the new catalog offer -token mapping
        public static void AddTokenForOffer(string hash, Guid offerId, int mediaType, int useCount, byte inScg, byte consoleVersion)
        {
            DeleteToken(hash);

            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                byte[] hashBytes = Hexer.unhex(hash);
                ws.SetHashVal(BitConverter.ToInt64(hashBytes, 0));
                string sql = string.Format("INSERT INTO [dbo].[t_tokens] (bin_token_hash,uid_offer_id,i_media_type_id, i_use_count, f_in_scg,f_console_version,si_hash_bucket)  VALUES (0x{0}, '{1}', {2}, {3}, {4}, {5}, {6} )  ",
                                                            hash, offerId.ToString(), mediaType, useCount, inScg, consoleVersion, ws.Partition);
                ws.CommandSql = sql;

                ws.ExecuteNonQuery();
            }
        }

        public static void AddTokenForOffer(string hash, int useCount, int status, byte consoleVersion, int sequence, Guid tokenCategoryId, Guid jobId, bool isTest)
        {
            DeleteToken2(hash);

            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                byte[] hashBytes = Hexer.unhex(hash);
                ws.SetHashVal(BitConverter.ToInt64(hashBytes, 0));
                string sql = string.Format("INSERT INTO [dbo].[t_tokens_v2] (bin_token_hash,i_use_count,i_token_status_id,f_console_version,si_hash_bucket,dt_change_datetime,i_sequence_number,uid_token_category_id, uid_job_id, f_is_test)  VALUES (0x{0}, {1}, {2}, {3}, {4}, '{5}', {6}, '{7}', '{8}', {9} )  ",
                                                            hash, useCount, status, consoleVersion, ws.Partition, DateTime.UtcNow, sequence, tokenCategoryId.ToString(), jobId.ToString(),
                                                            (isTest ? 1 : 0));
                ws.CommandSql = sql;

                ws.ExecuteNonQuery();
            }
        }

        public static void AddTokenForOfferWithoutDelete(string hash, Guid offerId, int mediaType, int useCount, byte inScg, byte consoleVersion)
        {

            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                byte[] hashBytes = Hexer.unhex(hash);
                ws.SetHashVal(BitConverter.ToInt64(hashBytes, 0));
                string sql = string.Format("INSERT INTO [dbo].[t_tokens] (bin_token_hash,uid_offer_id,i_media_type_id, i_use_count, f_in_scg,f_console_version,si_hash_bucket)  VALUES (0x{0}, '{1}', {2}, {3}, {4}, {5}, {6} )  ",
                                                            hash, offerId.ToString(), mediaType, useCount, inScg, consoleVersion, ws.Partition);
                ws.CommandSql = sql;

                ws.ExecuteNonQuery();
            }
        }
        public static void AddTokenForOfferWithoutDelete(string hash, int useCount, int status, byte consoleVersion, int sequence, Guid tokenCategoryId, Guid jobId, bool isTest)
        {

            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                byte[] hashBytes = Hexer.unhex(hash);
                ws.SetHashVal(BitConverter.ToInt64(hashBytes, 0));
                string sql = string.Format("INSERT INTO [dbo].[t_tokens_v2] (bin_token_hash,i_use_count,i_token_status_id,f_console_version,si_hash_bucket,dt_change_datetime,i_sequence_number,uid_token_category_id, uid_job_id)  VALUES (0x{0}, {1}, {2}, {3}, {4}, '{5}', {6}, '{7}', '{8}')  ",
                                                            hash, useCount, status, consoleVersion, ws.Partition, DateTime.UtcNow, sequence, tokenCategoryId.ToString(), jobId.ToString(),
                                                            (isTest ? 1 : 0));
                ws.CommandSql = sql;

                ws.ExecuteNonQuery();
            }
        }
        public static void DisableToken(string hash)
        {
            string Query = "update [dbo].[t_tokens] set i_token_status_id = 1 WHERE bin_token_hash=0x" + hash;
            byte[] hashBytes = Hexer.unhex(hash);
            ExecuteSQLNonQuery(Query, BitConverter.ToInt64(hashBytes, 0));
        }

        //---------------NEW TOKEN SUPPORT FOR CATALOG------------------------------------------------------//

        //---------------TOKEN SUPPORT FOR NEW TOKEN MANAGEMENT SYSTEM--------------------------------------//

        //Add Token Category
        public static void AddTokenCategory(Guid tokenCategoryId, string tokenCategoryName, int mediaType, Guid OfferId, Guid PromotionId, byte inScg, byte isRsm, string pkpn, byte channelTypeId, byte isRevenueBearing, DateTime expirationDate, DateTime changeTime, byte isRedeemable, byte isRoyalty)
        {
            DeleteTokenCategory(tokenCategoryId);

            string sql = string.Format("INSERT INTO [dbo].[t_token_category](uid_token_category_id,vc_token_category_name,i_media_type_id,uid_offer_id,uid_promotion_id,f_in_scg,f_is_rsm,vc_pkpn,ti_channel_type_id,f_is_revenue_bearing,dt_expiration_date,dt_Change_datetime,f_is_redeemable,f_is_royalty_bearing)"
            + "VALUES ('{0}', '{1}', {2}, '{3}', '{4}', {5}, {6}, '{7}', {8}, {9}, '{10}', '{11}', {12}, {13})  ",
            tokenCategoryId.ToString(), 
            tokenCategoryName, 
            mediaType, 
            OfferId.ToString(), 
            PromotionId.ToString(), 
            inScg, 
            isRsm, 
            pkpn, 
            channelTypeId, 
            isRevenueBearing, 
            expirationDate.ToString(), 
            changeTime.ToString(), 
            isRedeemable,
            isRoyalty);
               
            ExecuteSQLNonQuery(sql, null);
        }       

        //Add token in t_tokens_v2 table
        public static void AddTokenForOffer(string hash, int useCount, byte consoleVersion, int tokenStatus, Guid tokenCategoryId, int sequenceNumber, Guid JobId, DateTime changeTime, byte isTest)
        {
            DeleteToken2(hash);

            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                byte[] hashBytes = Hexer.unhex(hash);
                ws.SetHashVal(BitConverter.ToInt64(hashBytes, 0));
                string sql = string.Format("INSERT INTO [dbo].[t_tokens_v2] (bin_token_hash,i_use_count,i_token_status_id,f_console_version,si_hash_bucket,dt_Change_datetime,uid_token_category_id,i_sequence_number,uid_job_id, f_is_test)"
                + "VALUES (0x{0}, {1}, {2}, {3}, {4}, '{5}', '{6}', {7}, '{8}', {9} )  ",
                hash, 
                useCount, 
                tokenStatus, 
                consoleVersion, 
                ws.Partition, 
                changeTime, 
                tokenCategoryId, 
                sequenceNumber, 
                JobId, 
                isTest);

                ws.CommandSql = sql;
                ws.ExecuteNonQuery();
            }
        }

        public static int GetNumTokensByTokenJobId(Guid jobId)
        {
            int numTokens = 0;
            string sql = "SELECT COUNT(*) FROM [dbo].[t_tokens_v2] WHERE (uid_job_id = '" + jobId.ToString() + "')";

            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p = 0; p < ws.PhysicalPartitions; p++)
                {
                    ws.ClearParameters();
                    ws.PhysicalPartition = p;
                    ws.CommandSql = sql;
                    numTokens += (int)ws.ExecuteScalar();
                }
                return numTokens;
            }
        }

        public static void DeleteTokenCategory(Guid id)
        {            
            string Query = "DELETE FROM [dbo].[t_token_category] WHERE uid_offer_id='" + id.ToString() + "'";

            ExecuteSQLNonQuery(Query, null);
        }

        //---------------TOKEN SUPPORT FOR NEW TOKEN MANAGEMENT SYSTEM--------------------------------------//

        //Expire Token Category
         public static void ExipreTokenCategory(Guid id)
         {
             //Expire token category
             DateTime updatedExpDate = DateTime.UtcNow.AddDays(-2);
             string expireTCQuery = String.Format("UPDATE t_token_category SET dt_expiration_date = '{0}' WHERE uid_token_category_id = '{1}'", updatedExpDate, id);

             ExecuteSQLNonQuery(expireTCQuery, null);
         }


         //Un-Expire Token Category
         public static void UnExipreTokenCategory(Guid id)
         {
             //Expire token category
             DateTime updatedExpDate = DateTime.UtcNow.AddYears(20);
             string unExpireTCQuery = String.Format("UPDATE t_token_category SET dt_expiration_date = '{0}' WHERE uid_token_category_id = '{1}'", updatedExpDate, id);

             ExecuteSQLNonQuery(unExpireTCQuery, null);
         }

        //Disable Token
         public static void DisableTokenV2(string tokenHash)
         {
             string Query = String.Format("UPDATE t_tokens_v2 SET i_token_status_id = 1 WHERE bin_token_hash = 0x{0}", tokenHash);
             byte[] hashBytes = Hexer.unhex(tokenHash);

             ExecuteSQLNonQuery(Query, BitConverter.ToInt64(hashBytes, 0));
         }

         //Enable Token
         public static void EnableTokenV2(string tokenHash)
         {
             string Query = String.Format("UPDATE t_tokens_v2 SET i_token_status_id = 0 WHERE bin_token_hash = 0x{0}", tokenHash);
             byte[] hashBytes = Hexer.unhex(tokenHash);

             ExecuteSQLNonQuery(Query, BitConverter.ToInt64(hashBytes, 0));
         }

        //NonReedemable TokenCategory
         public static void NonReedemableTC(Guid tokenCategoryId)
         {
             string Query = String.Format("UPDATE t_token_category SET f_is_redeemable = 0 WHERE uid_token_category_id = '{0}'", tokenCategoryId);
             ExecuteSQLNonQuery(Query, null);
         }

         //Reedemable TokenCategory
         public static void ReedemableTC(Guid tokenCategoryId)
         {
             string Query = String.Format("UPDATE t_token_category SET f_is_redeemable = 1 WHERE uid_token_category_id = '{0}'", tokenCategoryId);
             ExecuteSQLNonQuery(Query, null);
         }

        //---------------TOKEN SUPPORT FOR NEW TOKEN MANAGEMENT SYSTEM--------------------------------------//

        //creates a random 5x5 panorama voucher from the same offer as the test voucher (all P's) and adds it to t_vouchers
        public static string CreatePanoramaVoucher(int useCount)
        {
            return CreatePanoramaVoucher(useCount, 0x585207D10FF00001);
        }

        public static string CreatePanoramaVoucher(int useCount, ulong offerId)
        {
            //make the voucher string
            string voucher = "PTEST";
            for (int i = 1; i < 5; ++i)
            {
                if (i != 0) voucher += "-";
                voucher += ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.GenerateRandomUpperAlphaNumericString(5);
            }

            //add it to db
            string voucherHash = HashPanoramaVoucher(voucher);

            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                WebstoreDB.SetHashValue(ws, BitConverter.ToUInt64(Hexer.unhex(voucherHash), 0));
                int bucket = ws.Partition;
                ws.CommandSql = "INSERT INTO t_vouchers ([bin_voucher_hash], [bi_offer_id],         [i_use_count], [i_voucher_status_id], [f_in_scg], [f_console_version],  [si_hash_bucket], [dt_Change_datetime]) " +
                                               "VALUES(0x" + voucherHash + ", 0x" + offerId.ToString("X") + ", " + useCount + ",    0,                     0,          2,                   " + bucket + ",        getutcdate())";
                int rows = ws.ExecuteNonQuery();
                if (rows != 1) throw new Exception("" + rows + " rows were affected by query.  Expected 1.");
            }

            //
            return voucher;
        }

        //hashes a 5x5 panorama voucher string to the hash string used in t_vouchers
        public static string HashPanoramaVoucher(string voucher)
        {
            return Hexer.tohex(GetHashForPanoramaVoucher(voucher));
        }

        //hashes a 5x5 panorama voucher string to hash bytes
        public static byte[] GetHashForPanoramaVoucher(string voucher)
        {
            if (voucher.Length != 29)
            {
                Global.RO.Warn("PanoramaVoucher should be of the form: XXXXX-XXXXX-XXXXX-XXXXX-XXXXX");
            }

            voucher = voucher.ToUpper() + "\0";
            System.Security.Cryptography.SHA1CryptoServiceProvider sha = new System.Security.Cryptography.SHA1CryptoServiceProvider();
            byte[] hashBytes = sha.ComputeHash(Encoding.Unicode.GetBytes(voucher));
            return hashBytes;
        }

        public static bool IsInVouchersUsedTable(string hash, ulong userPuid)
        {

            string query = "select COUNT(*) FROM dbo.t_vouchers_used WHERE bin_voucher_hash = 0x" + hash + " AND bi_user_puid = 0x" + userPuid.ToString("x");

            Global.RO.Info(query);

            bool exist = false;

            byte[] hashBytes = Hexer.unhex(hash);
            object result = (int)(TokendbWS.ExecuteSQLScalar(query, BitConverter.ToInt64(hashBytes, 0)));

            if (result == null)
                exist = false;
            else if ((int)result > 0)
                exist = true;
            return exist;

        }

        public static bool IsInTokensUsedTable(string hash, ulong userPuid)
        {

            string query = "select COUNT(*) FROM dbo.t_tokens_used WHERE dbo.bin_token_hash = 0x" + hash + " AND bi_user_puid = 0x" + userPuid.ToString("x");

            Global.RO.Info(query);

            bool exist = false;

            byte[] hashBytes = Hexer.unhex(hash);
            object result = (int)(TokendbWS.ExecuteSQLScalar(query, BitConverter.ToInt64(hashBytes, 0)));

            if (result == null)
                exist = false;
            else if ((int)result > 0)
                exist = true;
            return exist;

        }
    }
}

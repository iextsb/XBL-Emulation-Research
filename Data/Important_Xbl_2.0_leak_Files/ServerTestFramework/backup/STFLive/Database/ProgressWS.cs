using System;
using System.Collections;
using System.Data;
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
    /// Summary description for ProgressWS.
    /// </summary>
    public class ProgressWS
    {
        private const string ProgressWebstoreApp = "progressdb";
        private const string ProfileWebstoreApp = "profiledb";

        #region Titles

        static public void AddLegacyTitleRow(ulong user, int title, DateTime logontime, int sequence)
        {
            using (WSClient ws = new WSClient(ProgressWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(user);

                string query = "INSERT INTO [t_user_titles]([bi_user_puid], [i_title_id], [i_flags], [dt_last_logon], [i_sequence], [i_gamerscore], [i_achievement_count], [si_hash_bucket], [dt_Change_datetime])";
                query = query + " VALUES(" + user + "," + title + ", 65536,'" + logontime.ToString() + "'," + sequence + ", 0, 0," + ws.Partition + ", getutcDate())";
                ws.CommandSql = query;

                ws.ExecuteNonQuery();
            }

            Thread.Sleep(50);
        }

        static public void AddTitleToMsgTitle(ulong puid, int title, DateTime lastplayed)
        {
            using (WSClient ws = new WSClient(ProgressWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(puid);

                string query = "insert into t_user_titles(bi_user_puid, i_title_id, i_flags, dt_last_logon, i_sequence, i_gamerscore, i_achievement_count, si_hash_bucket, dt_change_datetime)";
                query += "values (" + puid + ", " + title + ", 0x00000000, '" + lastplayed.ToString() + "', 0, 0, 0, " + ws.Partition + ", getutcdate())";
                ws.CommandSql = query;

                ws.ExecuteNonQuery();
            }

            Thread.Sleep(50);
        }

        static public void ResetUsertitles(ulong puid)
        {
            // Query for all settings for the puid and remove them from the cache
            CacheRemoveUserSettings(puid);

            string query = "delete from t_user_titles where bi_user_puid='" + puid.ToString() + "'";
            WebstoreDB.ExecuteSQLNonQuery(ProgressWebstoreApp, query, puid);

            Thread.Sleep(50);
        }

        public static void SetLastTitleToDemoTitle(ulong user, int titleid)
        {
            string query = " update t_user_titles set i_flags = 0 where bi_user_puid = " + user + " and i_title_id =" + titleid;
            WebstoreDB.ExecuteSQLNonQuery(ProgressWebstoreApp, query, user);
        }
        
        #endregion // Titles

        #region Achievement

        static public void AddLegacyAchievementRow(ulong puid, int title, int achievement_id, int sequence, DateTime achieved)
        {
            using (WSClient ws = new WSClient(ProgressWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(puid);

                string query = "INSERT INTO [t_achievements]([i_title_id], [bi_puid], [i_achievement_id], [dt_achieved], [i_sequence], [i_flags], [si_hash_bucket], [dt_Change_datetime], [dt_max_time], [dt_last_sync_time])";
                query += "VALUES(" + title + ", " + puid + ", " + achievement_id + ",'" + achieved + "', " + sequence + ", 196608, " + ws.Partition + ", getutcdate(), null, null)";
                ws.CommandSql = query;

                ws.ExecuteNonQuery();
            }

            Thread.Sleep(50);
        }

        static public void MarkAchievementNotAchievable(ulong puid, uint titleid, uint achId)
        {
            // Mark the achievement for the user as Not Achievable (Cheater)
            string query = "update t_achievements set i_flags=((i_flags & 0xFFF7FFFF) | 0x00040000) where bi_puid=" + puid.ToString();
            query += " and i_title_id=" + titleid.ToString() + " and i_achievement_id=" + achId.ToString();
            WebstoreDB.ExecuteSQLNonQuery(ProgressWebstoreApp, query, puid);

            Thread.Sleep(50);
        }

        static public bool RecalcUsersTitleGamerscore(uint titleId, ulong userId, int gamerscore, int achievements, DateTime syncTimeUtc)
        {
            using (WSClient wsClient = new WSClient(ProgressWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                wsClient.ClearParameters();

                wsClient.StoredProc = "p_usertitles_update_gamerscore";
                wsClient.Partition = wsClient.CalcPartition(userId);

                wsClient.AddParameter("@bi_user_puid", userId);
                wsClient.AddParameter("@i_title_id", titleId);
                wsClient.AddParameter("@i_achievement_count", achievements);
                wsClient.AddParameter("@i_gamerscore", gamerscore);
                wsClient.AddParameter("@dt_last_sync_time", syncTimeUtc);

                int rowsAffected = wsClient.ExecuteNonQuery();

                return rowsAffected >= 1 ? true : false;
            }

            ////using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            ////{
            ////    ws.PartitionType = WstPartitionType.Logical;
            ////    ws.StoredProc = "dbo.p_stats_gamerscore_update";
            ////    ws.SetHashVal(userPuid);

            ////    ws.AddParameter(ParamType.RETVAL, "@ret", 0);
            ////    ws.AddParameter("@bi_user_puid", userPuid);
            ////    ws.AddParameter("@i_title_id", titleId);
            ////    ws.AddParameter("@i_gamerscore", gamerscore);
            ////    ws.AddParameter("@i_achievements", achievements);
            ////    ws.AddParameter("@si_hash_bucket", ws.Partition);

            ////    int rowsAffected = ws.ExecuteNonQuery();
            ////    if (rowsAffected >= 1)
            ////        return true;
            ////    else
            ////        return false;
            ////}
        }

        static public void ResetUserAchievements(ulong puid)
        {
            // Query for all settings for the puid and remove them from the cache
            CacheRemoveUserSettings(puid);

            string query = "delete from t_achievements where bi_puid='" + puid.ToString() + "'";
            WebstoreDB.ExecuteSQLNonQuery(ProgressWebstoreApp, query, puid);
        }
        
        #endregion // Achievement

        #region Avatar

        static public void InsertPurchasedAvatarAsset(ulong puid, Guid avuid)
        {
            using (WSClient ws = new WSClient(ConfigUtil.GetUserCommerceWebstoreApp(), CmdType.WRITEONLY_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.Partition = ws.CalcPartition(puid);
                ws.CommandSql = @"INSERT [t_user_purchased_avatar_items]
                                (bi_user_puid, uid_avatar_item_id, si_hash_bucket, dt_Change_datetime)
                                VALUES(@bi_user_puid, @uid_avatar_item_id, @si_hash_bucket, getutcdate())";
                ws.AddParameter("@bi_user_puid", puid);
                ws.AddParameter("@uid_avatar_item_id", avuid);
                ws.AddParameter("@si_hash_bucket", ws.Partition);

                ws.ExecuteNonQuery();
            }

            Thread.Sleep(50);
        }

        static public void MarkAvatarAssetNotAchievable(ulong puid, uint titleid, uint avatarOrdinal)
        {
            // Mark the avatar award for the user as Not Achievable (Cheater)
            string query = "update t_awarded_avatar_items set i_status=((i_status & 0xFFF7FFFF) | 0x00040000) where bi_user_puid=" + puid.ToString();
            query += " and i_title_id=" + titleid.ToString() + " and i_asset_ordinal=" + avatarOrdinal.ToString();
            WebstoreDB.ExecuteSQLNonQuery(ProgressWebstoreApp, query, puid);

            Thread.Sleep(50);
        }

        static public void ResetUserAvatarAssets(ulong puid)
        {
            // Clear out all the award avatar items for the user specified
            string query = "delete from t_awarded_avatar_items where bi_user_puid='" + puid.ToString() + "'";
            WebstoreDB.ExecuteSQLNonQuery(ProgressWebstoreApp, query, puid);

            Thread.Sleep(50);
        }

        static public void ResetUserAvatarPurchasedAssets(ulong puid)
        {
            // Clear out all the award avatar items for the user specified
            string query = "delete from t_user_purchased_avatar_items where bi_user_puid='" + puid.ToString() + "'";
            UserCommercedbWS.ExecuteSQLNonQuery(query, puid);

            Thread.Sleep(50);
        }

        #endregion // Avatar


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

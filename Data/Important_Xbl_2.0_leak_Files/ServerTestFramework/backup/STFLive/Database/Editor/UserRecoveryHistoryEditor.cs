using xonline.common.sql.webstore;
using xonline.common.config;

using Microsoft.Webstore.WstClient;

namespace ServerTestFramework.Database
{
    public class UserRecoveryHistoryEditor
    {
        /// <summary> User Puid.  This is the only non-cached information we store about the user's recovery history. </summary>
        public ulong UserPuid
        {
            get { return userPuid; }
        }
        private ulong userPuid;

        //TODO: Once the UODB version is deprecated and completely removed, we can remove this.  This controls whether operations hit Uodb or SecUserHistoryDB.
        public bool HitSecUHDB
        {
            get { return hitSecUHDB; }
        }
        private bool hitSecUHDB;

        // --

        #region Create an instance of UserRecoveryHistoryEditor

        //constructor is not for public use
        private UserRecoveryHistoryEditor() {}

        //TODO: Once the UODB version is deprecated and completely removed, we can remove hitSecUHDBInsteadOfUodb
        public static UserRecoveryHistoryEditor FromUserPuid(ulong upuid, bool hitSecUHDBInsteadOfUodb)
        {
            UserRecoveryHistoryEditor mghe=new UserRecoveryHistoryEditor();
            mghe.userPuid=upuid;
            mghe.hitSecUHDB=hitSecUHDBInsteadOfUodb;
            return mghe;
        }

        #endregion

        #region Access the "assets" of the user's Recovery history

        public class UserRecoveryHistoryEntry: System.IEquatable<UserRecoveryHistoryEntry>
        {
            public ulong UserPuid;
            public ulong MachinePuid;
            public string IpAddress;
            public System.DateTime TimeStamp;
            public uint Hr;
            public ulong PassportPuid;
            public byte Reason;
            public short HashBucket;

            public UserRecoveryHistoryEntry()
            {
            }

            //TODO: Once the UODB version is deprecated and completely removed, we can remove isSecUHDBInsteadOfUodbHashing
            public UserRecoveryHistoryEntry(ulong userPuid, ulong machinePuid, string ipAddress, System.DateTime timeStamp, uint hr, ulong passportPuid, byte reason, bool isSecUHDBInsteadOfUodbHashing)
            {
                UserPuid=userPuid;
                MachinePuid=machinePuid;
                IpAddress=ipAddress;
                TimeStamp=timeStamp;
                Hr=hr;
                PassportPuid=passportPuid;
                Reason=reason;

                if (isSecUHDBInsteadOfUodbHashing)
                {
                    HashBucket=(short)WebstoreDB.GetHashBucket(ConfigUtil.SecUserHistoryWebstoreApp, userPuid);
                }
                else
                {
                    HashBucket=(short)UodbWS.GetHashBucket(userPuid);
                }
            }

            public override bool Equals(object other)
            {
                if(!(other is UserRecoveryHistoryEntry))
                {
                    return false;
                }

                return Equals((UserRecoveryHistoryEntry)other);
            }

            public bool Equals(UserRecoveryHistoryEntry other)
            {
                return UserPuid==other.UserPuid &&
                    MachinePuid==other.MachinePuid &&
                    IpAddress==other.IpAddress &&
                    System.Math.Abs((TimeStamp-other.TimeStamp).TotalMilliseconds)<10 &&
                    Hr==other.Hr &&
                    PassportPuid==other.PassportPuid &&
                    Reason==other.Reason &&
                    HashBucket==other.HashBucket;
            }

            public override int GetHashCode()
            {
                return UserPuid.GetHashCode()^UserPuid.GetHashCode()^TimeStamp.GetHashCode();
            }

            public override string ToString()
            {
                return "UserRecoveryHistoryEntry(UserPuid="+string.Format("0x{0:X}", UserPuid)+" MachinePuid="+string.Format("0x{0:X}", MachinePuid)+" IpAddress="+IpAddress+" TimeStamp="+TimeStamp+" Hr="+string.Format("0x{0:X}", Hr)+" PassportPuid="+string.Format("0x{0:X}", PassportPuid)+" Reason="+Reason+" HashBucket="+HashBucket+")";
            }
        };

        /// <summary> Removes all Recovery history for this user. </summary>
        public void RemoveAllHistory()
        {
            if (HitSecUHDB)
            {
                WebstoreDB.ExecuteSQLNonQuery(ConfigUtil.SecUserHistoryWebstoreApp, "delete from t_user_recovery_history where bi_user_puid="+(long)UserPuid, UserPuid);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery("delete from t_user_recovery_history where bi_user_puid="+(long)UserPuid, UserPuid);
            }
        }

        /// <summary> Adds or updates a history entry for this user. </summary>
        public void SetHistory(UserRecoveryHistoryEntry ent)
        {
            if (ent.UserPuid!=UserPuid)
            {
                throw new System.Exception("Cannot set row for the wrong user puid.");
            }

            string query=QueryGenerator.GenerateUpdateOrInsert("t_user_recovery_history",
                                                  new string[]{"bi_user_puid", "bi_machine_puid", "vc_ip_address", "dt_timestamp", "i_hr", "bi_user_passport_puid", "ti_reason", "si_hash_bucket"},
                                                  new object[]{ent.UserPuid,   ent.MachinePuid,   ent.IpAddress,   ent.TimeStamp,  ent.Hr, ent.PassportPuid,        ent.Reason,  ent.HashBucket},
                                                  new string[]{"bi_user_puid", "dt_timestamp"});

            if (HitSecUHDB)
            {
                WebstoreDB.ExecuteSQLNonQuery(ConfigUtil.SecUserHistoryWebstoreApp, query, UserPuid);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery(query, UserPuid);
            }
        }

        /// <summary> Retrieves all history for this user. </summary>
        public UserRecoveryHistoryEntry[] GetAllHistory()
        {
            System.Collections.Generic.List<UserRecoveryHistoryEntry> entries=new System.Collections.Generic.List<UserRecoveryHistoryEntry>();

            string webstoreDb;
            if (HitSecUHDB)
            {
                webstoreDb=ConfigUtil.SecUserHistoryWebstoreApp;
            }
            else
            {
                webstoreDb=ConfigUtil.UodbWebstoreApp;
            }

            using (WSClient ws=new WSClient(webstoreDb, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                WebstoreDB.SetHashValue(ws, UserPuid);
                ws.CommandSql="select bi_machine_puid, vc_ip_address, dt_timestamp, i_hr, bi_user_passport_puid, ti_reason, si_hash_bucket from t_user_recovery_history where bi_user_puid="+(long)UserPuid;

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        UserRecoveryHistoryEntry entry=new UserRecoveryHistoryEntry();
                        entry.UserPuid=UserPuid;
                        entry.MachinePuid=(ulong)(long)reader[0];
                        entry.IpAddress=(reader[1]==System.DBNull.Value?null:(string)reader[1]);
                        entry.TimeStamp=(System.DateTime)reader[2];
                        entry.Hr=(uint)(int)reader[3];
                        entry.PassportPuid=(ulong)(long)reader[4];
                        entry.Reason=(byte)reader[5];
                        entry.HashBucket=(short)reader[6];

                        entries.Add(entry);
                    }
                }
            }

            return entries.ToArray();
        }

        #endregion
    }
}

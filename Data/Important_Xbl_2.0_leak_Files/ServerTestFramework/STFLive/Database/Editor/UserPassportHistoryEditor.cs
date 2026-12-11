using xonline.common.sql.webstore;
using xonline.common.config;

using Microsoft.Webstore.WstClient;

namespace ServerTestFramework.Database
{
    public class UserPassportHistoryEditor
    {
        /// <summary> User Puid.  This is the only non-cached information we store about the user's Passport history. </summary>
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

        #region Create an instance of UserPassportHistoryEditor

        //constructor is not for public use
        private UserPassportHistoryEditor() {}

        //TODO: Once the UODB version is deprecated and completely removed, we can remove hitSecUHDBInsteadOfUodb
        public static UserPassportHistoryEditor FromUserPuid(ulong upuid, bool hitSecUHDBInsteadOfUodb)
        {
            UserPassportHistoryEditor mghe=new UserPassportHistoryEditor();
            mghe.userPuid=upuid;
            mghe.hitSecUHDB=hitSecUHDBInsteadOfUodb;
            return mghe;
        }

        #endregion

        #region Access the "assets" of the user's Passport history

        public class UserPassportHistoryEntry: System.IEquatable<UserPassportHistoryEntry>
        {
            public ulong UserPuid;
            public ulong ?MachinePuid;
            public string IpAddress;
            public System.DateTime TimeStamp;
            public uint Hr;
            public ulong ?OldPassport;
            public ulong ?NewPassport;
            public byte Reason;
            public short HashBucket;

            public UserPassportHistoryEntry()
            {
            }

            //TODO: Once the UODB version is deprecated and completely removed, we can remove isSecMHDBInsteadOfUodbHashing
            public UserPassportHistoryEntry(ulong userPuid, ulong ?machinePuid, string ipAddress, System.DateTime timeStamp, uint hr, ulong ?oldPassport, ulong ?newPassport, byte reason, bool isSecMHDBInsteadOfUodbHashing)
            {
                UserPuid=userPuid;
                MachinePuid=machinePuid;
                IpAddress=ipAddress;
                TimeStamp=timeStamp;
                Hr=hr;
                OldPassport=oldPassport;
                NewPassport=newPassport;
                Reason=reason;

                if (isSecMHDBInsteadOfUodbHashing)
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
                if(!(other is UserPassportHistoryEntry))
                {
                    return false;
                }

                return Equals((UserPassportHistoryEntry)other);
            }

            public bool Equals(UserPassportHistoryEntry other)
            {
                return UserPuid==other.UserPuid &&
                    MachinePuid==other.MachinePuid &&
                    IpAddress==other.IpAddress &&
                    System.Math.Abs((TimeStamp-other.TimeStamp).TotalMilliseconds)<10 &&
                    Hr==other.Hr &&
                    OldPassport==other.OldPassport &&
                    NewPassport==other.NewPassport &&
                    Reason==other.Reason &&
                    HashBucket==other.HashBucket;
            }

            public override int GetHashCode()
            {
                return UserPuid.GetHashCode()^UserPuid.GetHashCode()^TimeStamp.GetHashCode();
            }

            public override string ToString()
            {
                return "UserPassportHistoryEntry(UserPuid="+string.Format("0x{0:X}", UserPuid)+" MachinePuid="+string.Format("0x{0:X}", MachinePuid)+" IpAddress="+IpAddress+" TimeStamp="+TimeStamp+" Hr="+string.Format("0x{0:X}", Hr)+" OldPassport="+(OldPassport!=null?string.Format("0x{0:X}", OldPassport):"")+" NewPassport="+(NewPassport!=null?string.Format("0x{0:X}", NewPassport):"")+" Reason="+Reason+" HashBucket="+HashBucket+")";
            }
        };

        /// <summary> Removes all Passport history for this machine. </summary>
        public void RemoveAllHistory()
        {
            if (HitSecUHDB)
            {
                WebstoreDB.ExecuteSQLNonQuery(ConfigUtil.SecUserHistoryWebstoreApp, "delete from t_user_passport_history where bi_user_puid="+(long)UserPuid, UserPuid);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery("delete from t_user_passport_history where bi_user_puid="+(long)UserPuid, UserPuid);
            }
        }

        /// <summary> Adds or updates a history entry for this user. </summary>
        public void SetHistory(UserPassportHistoryEntry ent)
        {
            if (ent.UserPuid!=UserPuid)
            {
                throw new System.Exception("Cannot set row for the wrong user puid.");
            }

            string query=QueryGenerator.GenerateUpdateOrInsert("t_user_passport_history",
                                                  new string[]{"bi_user_puid", "bi_machine_puid", "vc_ip_address", "dt_timestamp", "i_hr", "bi_old_passport_puid", "bi_new_passport_puid", "ti_reason", "si_hash_bucket"},
                                                  new object[]{ent.UserPuid,   ent.MachinePuid,   ent.IpAddress,   ent.TimeStamp,  ent.Hr, ent.OldPassport,        ent.NewPassport,        ent.Reason,  ent.HashBucket},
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
        public UserPassportHistoryEntry[] GetAllHistory()
        {
            System.Collections.Generic.List<UserPassportHistoryEntry> entries=new System.Collections.Generic.List<UserPassportHistoryEntry>();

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
                ws.CommandSql="select bi_machine_puid, vc_ip_address, dt_timestamp, i_hr, bi_old_passport_puid, bi_new_passport_puid, ti_reason, si_hash_bucket from t_user_passport_history where bi_user_puid="+(long)UserPuid;

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        UserPassportHistoryEntry entry=new UserPassportHistoryEntry();
                        entry.UserPuid=UserPuid;
                        entry.MachinePuid=(reader[0]==System.DBNull.Value?null:(ulong?)(ulong)(long)reader[0]);
                        entry.IpAddress=(reader[1]==System.DBNull.Value?null:(string)reader[1]);
                        entry.TimeStamp=(System.DateTime)reader[2];
                        entry.Hr=(uint)(int)reader[3];
                        entry.OldPassport=(reader[4]==System.DBNull.Value?null:(ulong?)(ulong)(long)reader[4]);
                        entry.NewPassport=(reader[5]==System.DBNull.Value?null:(ulong?)(ulong)(long)reader[5]);
                        entry.Reason=(byte)reader[6];
                        entry.HashBucket=(short)reader[7];

                        entries.Add(entry);
                    }
                }
            }

            return entries.ToArray();
        }

        #endregion
    }
}

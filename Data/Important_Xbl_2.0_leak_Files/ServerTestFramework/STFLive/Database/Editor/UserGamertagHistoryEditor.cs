using xonline.common.sql.webstore;
using xonline.common.config;

using Microsoft.Webstore.WstClient;

namespace ServerTestFramework.Database
{
    public class UserGamertagHistoryEditor
    {
        /// <summary> User Puid.  This is the only non-cached information we store about the User's gamertag history. </summary>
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

        #region Create an instance of UserGamertagHistoryEditor

        //constructor is not for public use
        private UserGamertagHistoryEditor() {}

        //TODO: Once the UODB version is deprecated and completely removed, we can remove hitSecUHDBInsteadOfUodb
        public static UserGamertagHistoryEditor FromUserPuid(ulong upuid, bool hitSecUHDBInsteadOfUodb)
        {
            UserGamertagHistoryEditor mghe=new UserGamertagHistoryEditor();
            mghe.userPuid=upuid;
            mghe.hitSecUHDB=hitSecUHDBInsteadOfUodb;
            return mghe;
        }

        #endregion

        #region Access the "assets" of the User's gamertag history

        public class UserGamertagHistoryEntry: System.IEquatable<UserGamertagHistoryEntry>
        {
            public ulong UserPuid;
            public ulong ?MachinePuid;
            public string IpAddress;
            public System.DateTime TimeStamp;
            public uint Hr;
            public string OldGamertag;
            public string NewGamertag;
            public byte Reason;
            public short HashBucket;

            public UserGamertagHistoryEntry()
            {
            }

            //TODO: Once the UODB version is deprecated and completely removed, we can remove isSecUHDBInsteadOfUodbHashing
            public UserGamertagHistoryEntry(ulong userPuid, ulong ?machinePuid, string ipAddress, System.DateTime timeStamp, uint hr, string oldGamertag, string newGamertag, byte reason, bool isSecUHDBInsteadOfUodbHashing)
            {
                UserPuid=userPuid;
                MachinePuid=machinePuid;
                IpAddress=ipAddress;
                TimeStamp=timeStamp;
                Hr=hr;
                OldGamertag=oldGamertag;
                NewGamertag=newGamertag;
                Reason=reason;

                if (isSecUHDBInsteadOfUodbHashing)
                {
                    HashBucket=(short)WebstoreDB.GetHashBucket(ConfigUtil.SecUserHistoryWebstoreApp, UserPuid);
                }
                else
                {
                    HashBucket=(short)UodbWS.GetHashBucket(UserPuid);
                }
            }

            public override bool Equals(object other)
            {
                if(!(other is UserGamertagHistoryEntry))
                {
                    return false;
                }

                return Equals((UserGamertagHistoryEntry)other);
            }

            public bool Equals(UserGamertagHistoryEntry other)
            {
                return UserPuid==other.UserPuid &&
                    MachinePuid==other.MachinePuid &&
                    IpAddress==other.IpAddress &&
                    System.Math.Abs((TimeStamp-other.TimeStamp).TotalMilliseconds)<10 &&
                    Hr==other.Hr &&
                    OldGamertag==other.OldGamertag &&
                    NewGamertag==other.NewGamertag &&
                    Reason==other.Reason &&
                    HashBucket==other.HashBucket;
            }

            public override int GetHashCode()
            {
                return UserPuid.GetHashCode()^UserPuid.GetHashCode()^TimeStamp.GetHashCode();
            }

            public override string ToString()
            {
                return "UserGamertagHistoryEntry(UserPuid="+string.Format("0x{0:X}", UserPuid)+" MachinePuid="+string.Format("0x{0:X}", MachinePuid)+" IpAddress="+IpAddress+" TimeStamp="+TimeStamp+" Hr="+string.Format("0x{0:X}", Hr)+" OldGamertag="+OldGamertag+" NewGamertag="+NewGamertag+" Reason="+Reason+" HashBucket="+HashBucket+")";
            }
        };

        /// <summary> Removes all gamertag history for this User. </summary>
        public void RemoveAllHistory()
        {
            if (HitSecUHDB)
            {
                WebstoreDB.ExecuteSQLNonQuery(ConfigUtil.SecUserHistoryWebstoreApp, "delete from t_user_gamertag_history where bi_user_puid="+(long)UserPuid, UserPuid);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery("delete from t_user_gamertag_history where bi_user_puid="+(long)UserPuid, UserPuid);
            }
        }

        /// <summary> Adds or updates a history entry for this User. </summary>
        public void SetHistory(UserGamertagHistoryEntry ent)
        {
            if (ent.UserPuid!=UserPuid)
            {
                throw new System.Exception("Cannot set row for the wrong User puid.");
            }

            string query=QueryGenerator.GenerateUpdateOrInsert("t_user_gamertag_history",
                                                  new string[]{"bi_user_puid", "bi_machine_puid", "vc_ip_address", "dt_timestamp", "i_hr", "vc_old_gamertag", "vc_new_gamertag", "ti_reason", "si_hash_bucket"},
                                                  new object[]{ent.UserPuid,   ent.MachinePuid,   ent.IpAddress,   ent.TimeStamp,  ent.Hr, ent.OldGamertag,   ent.NewGamertag,   ent.Reason,  ent.HashBucket},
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

        /// <summary> Retrieves all history for this User. </summary>
        public UserGamertagHistoryEntry[] GetAllHistory()
        {
            System.Collections.Generic.List<UserGamertagHistoryEntry> entries=new System.Collections.Generic.List<UserGamertagHistoryEntry>();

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
                ws.CommandSql="select bi_machine_puid, vc_ip_address, dt_timestamp, i_hr, vc_old_gamertag, vc_new_gamertag, ti_reason, si_hash_bucket from t_user_gamertag_history where bi_user_puid="+(long)UserPuid;

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        UserGamertagHistoryEntry entry=new UserGamertagHistoryEntry();
                        entry.MachinePuid=(reader[0]==System.DBNull.Value?null:(ulong?)(ulong)(long)reader[0]);
                        entry.UserPuid=UserPuid;
                        entry.IpAddress=(reader[1]==System.DBNull.Value?null:(string)reader[1]);
                        entry.TimeStamp=(System.DateTime)reader[2];
                        entry.Hr=(uint)(int)reader[3];
                        entry.OldGamertag=(reader[4]==System.DBNull.Value?null:(string)reader[4]);
                        entry.NewGamertag=(reader[5]==System.DBNull.Value?null:(string)reader[5]);
                        entry.Reason=(byte)reader[6];
                        entry.HashBucket=(short)reader[7];

                        entries.Add(entry);
                    }
                }
            }

            return entries.ToArray();
        }

        /// <summary> Retrieves all history for this User. </summary>
        public static UserGamertagHistoryEntry[] GetAllHistoryForGamertag(string gamertag, bool hitSecUHDB)
        {
            System.Collections.Generic.List<UserGamertagHistoryEntry> entries=new System.Collections.Generic.List<UserGamertagHistoryEntry>();

            string webstoreDb;
            if (hitSecUHDB)
            {
                webstoreDb=ConfigUtil.SecUserHistoryWebstoreApp;
            }
            else
            {
                webstoreDb=ConfigUtil.UodbWebstoreApp;
            }

            using (WSClient ws=new WSClient(webstoreDb, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                //have to scan all partitions for this
                for (int p=0; p<ws.PhysicalPartitions; ++p)
                {
                    ws.ClearParameters();
                    ws.PartitionType=WstPartitionType.Physical;
                    ws.PhysicalPartition=p;
                    ws.CommandSql="select bi_user_puid, bi_machine_puid, vc_ip_address, dt_timestamp, i_hr, vc_old_gamertag, vc_new_gamertag, ti_reason, si_hash_bucket from t_user_gamertag_history where vc_old_gamertag='"+QueryGenerator.EscapeString(gamertag)+"' or vc_new_gamertag='"+QueryGenerator.EscapeString(gamertag)+"'";

                    using (WstDataReader reader=ws.Execute())
                    {
                        while (reader.Read())
                        {
                            UserGamertagHistoryEntry entry=new UserGamertagHistoryEntry();
                            entry.UserPuid=(ulong)(long)reader[0];
                            entry.MachinePuid=(reader[1]==System.DBNull.Value?null:(ulong?)(ulong)(long)reader[1]);
                            entry.IpAddress=(reader[2]==System.DBNull.Value?null:(string)reader[2]);
                            entry.TimeStamp=(System.DateTime)reader[3];
                            entry.Hr=(uint)(int)reader[4];
                            entry.OldGamertag=(reader[5]==System.DBNull.Value?null:(string)reader[5]);
                            entry.NewGamertag=(reader[6]==System.DBNull.Value?null:(string)reader[6]);
                            entry.Reason=(byte)reader[7];
                            entry.HashBucket=(short)reader[8];

                            entries.Add(entry);
                        }
                    }
                }
            }

            return entries.ToArray();
        }

        #endregion
    }
}

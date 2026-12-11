using xonline.common.sql.webstore;
using xonline.common.config;

using Microsoft.Webstore.WstClient;

namespace ServerTestFramework.Database
{
    public class MachineGamertagHistoryEditor
    {
        /// <summary> Machine Puid.  This is the only non-cached information we store about the machine's gamertag history. </summary>
        public ulong MachinePuid
        {
            get { return machinePuid; }
        }
        private ulong machinePuid;

        //TODO: Once the UODB version is deprecated and completely removed, we can remove this.  This controls whether operations hit Uodb or SecMachineHistoryDB.
        public bool HitSecMHDB
        {
            get { return hitSecMHDB; }
        }
        private bool hitSecMHDB;

        // --

        #region Create an instance of MachineGamertagHistoryEditor

        //constructor is not for public use
        private MachineGamertagHistoryEditor() {}

        //TODO: Once the UODB version is deprecated and completely removed, we can remove hitSecMHDBInsteadOfUodb
        public static MachineGamertagHistoryEditor FromMachinePuid(ulong mpuid, bool hitSecMHDBInsteadOfUodb)
        {
            MachineGamertagHistoryEditor mghe=new MachineGamertagHistoryEditor();
            mghe.machinePuid=mpuid;
            mghe.hitSecMHDB=hitSecMHDBInsteadOfUodb;
            return mghe;
        }

        #endregion

        #region Access the "assets" of the machine's gamertag history

        public class MachineGamertagHistoryEntry: System.IEquatable<MachineGamertagHistoryEntry>
        {
            public ulong UserPuid;
            public ulong MachinePuid;
            public string IpAddress;
            public System.DateTime TimeStamp;
            public uint Hr;
            public string OldGamertag;
            public string NewGamertag;
            public byte Reason;
            public short HashBucket;

            public MachineGamertagHistoryEntry()
            {
            }

            //TODO: Once the UODB version is deprecated and completely removed, we can remove isSecMHDBInsteadOfUodbHashing
            public MachineGamertagHistoryEntry(ulong userPuid, ulong machinePuid, string ipAddress, System.DateTime timeStamp, uint hr, string oldGamertag, string newGamertag, byte reason, bool isSecMHDBInsteadOfUodbHashing)
            {
                UserPuid=userPuid;
                MachinePuid=machinePuid;
                IpAddress=ipAddress;
                TimeStamp=timeStamp;
                Hr=hr;
                OldGamertag=oldGamertag;
                NewGamertag=newGamertag;
                Reason=reason;

                if (isSecMHDBInsteadOfUodbHashing)
                {
                    HashBucket=(short)WebstoreDB.GetHashBucket(ConfigUtil.SecMachineHistoryWebstoreApp, machinePuid);
                }
                else
                {
                    HashBucket=(short)UodbWS.GetHashBucket(machinePuid);
                }
            }

            public override bool Equals(object other)
            {
                if(!(other is MachineGamertagHistoryEntry))
                {
                    return false;
                }

                return Equals((MachineGamertagHistoryEntry)other);
            }

            public bool Equals(MachineGamertagHistoryEntry other)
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
                return MachinePuid.GetHashCode()^UserPuid.GetHashCode()^TimeStamp.GetHashCode();
            }

            public override string ToString()
            {
                return "MachineGamertagHistoryEntry(UserPuid="+string.Format("0x{0:X}", UserPuid)+" MachinePuid="+string.Format("0x{0:X}", MachinePuid)+" IpAddress="+IpAddress+" TimeStamp="+TimeStamp+" Hr="+string.Format("0x{0:X}", Hr)+" OldGamertag="+OldGamertag+" NewGamertag="+NewGamertag+" Reason="+Reason+" HashBucket="+HashBucket+")";
            }
        };

        /// <summary> Removes all gamertag history for this machine. </summary>
        public void RemoveAllHistory()
        {
            if (HitSecMHDB)
            {
                WebstoreDB.ExecuteSQLNonQuery(ConfigUtil.SecMachineHistoryWebstoreApp, "delete from t_machine_gamertag_history where bi_machine_puid="+(long)MachinePuid, MachinePuid);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery("delete from t_machine_gamertag_history where bi_machine_puid="+(long)MachinePuid, MachinePuid);
            }
        }

        /// <summary> Adds or updates a history entry for this machine. </summary>
        public void SetHistory(MachineGamertagHistoryEntry ent)
        {
            if (ent.MachinePuid!=MachinePuid)
            {
                throw new System.Exception("Cannot set row for the wrong machine puid.");
            }

            string query=QueryGenerator.GenerateUpdateOrInsert("t_machine_gamertag_history",
                                                  new string[]{"bi_user_puid", "bi_machine_puid", "vc_ip_address", "dt_timestamp", "i_hr", "vc_old_gamertag", "vc_new_gamertag", "ti_reason", "si_hash_bucket"},
                                                  new object[]{ent.UserPuid,   ent.MachinePuid,   ent.IpAddress,   ent.TimeStamp,  ent.Hr, ent.OldGamertag,   ent.NewGamertag,   ent.Reason,  ent.HashBucket},
                                                  new string[]{"bi_machine_puid", "dt_timestamp"});

            if (HitSecMHDB)
            {
                WebstoreDB.ExecuteSQLNonQuery(ConfigUtil.SecMachineHistoryWebstoreApp, query, MachinePuid);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery(query, MachinePuid);
            }
        }

        /// <summary> Retrieves all history for this machine. </summary>
        public MachineGamertagHistoryEntry[] GetAllHistory()
        {
            System.Collections.Generic.List<MachineGamertagHistoryEntry> entries=new System.Collections.Generic.List<MachineGamertagHistoryEntry>();

            string webstoreDb;
            if (HitSecMHDB)
            {
                webstoreDb=ConfigUtil.SecMachineHistoryWebstoreApp;
            }
            else
            {
                webstoreDb=ConfigUtil.UodbWebstoreApp;
            }

            using (WSClient ws=new WSClient(webstoreDb, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                WebstoreDB.SetHashValue(ws, MachinePuid);
                ws.CommandSql="select bi_user_puid, vc_ip_address, dt_timestamp, i_hr, vc_old_gamertag, vc_new_gamertag, ti_reason, si_hash_bucket from t_machine_gamertag_history where bi_machine_puid="+(long)MachinePuid;

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        MachineGamertagHistoryEntry entry=new MachineGamertagHistoryEntry();
                        entry.UserPuid=(ulong)(long)reader[0];
                        entry.MachinePuid=MachinePuid;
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

        #endregion
    }
}

using xonline.common.sql.webstore;
using xonline.common.config;

using Microsoft.Webstore.WstClient;

namespace ServerTestFramework.Database
{
    public class MachineRecoveryHistoryEditor
    {
        /// <summary> Machine Puid.  This is the only non-cached information we store about the machine's recovery history. </summary>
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

        #region Create an instance of MachineRecoveryHistoryEditor

        //constructor is not for public use
        private MachineRecoveryHistoryEditor() {}

        //TODO: Once the UODB version is deprecated and completely removed, we can remove hitSecMHDBInsteadOfUodb
        public static MachineRecoveryHistoryEditor FromMachinePuid(ulong mpuid, bool hitSecMHDBInsteadOfUodb)
        {
            MachineRecoveryHistoryEditor mghe=new MachineRecoveryHistoryEditor();
            mghe.machinePuid=mpuid;
            mghe.hitSecMHDB=hitSecMHDBInsteadOfUodb;
            return mghe;
        }

        #endregion

        #region Access the "assets" of the machine's Recovery history

        public class MachineRecoveryHistoryEntry: System.IEquatable<MachineRecoveryHistoryEntry>
        {
            public ulong UserPuid;
            public ulong MachinePuid;
            public string IpAddress;
            public System.DateTime TimeStamp;
            public uint Hr;
            public ulong PassportPuid;
            public byte Reason;
            public short HashBucket;

            public MachineRecoveryHistoryEntry()
            {
            }

            //TODO: Once the UODB version is deprecated and completely removed, we can remove isSecMHDBInsteadOfUodbHashing
            public MachineRecoveryHistoryEntry(ulong userPuid, ulong machinePuid, string ipAddress, System.DateTime timeStamp, uint hr, ulong passportPuid, byte reason, bool isSecMHDBInsteadOfUodbHashing)
            {
                UserPuid=userPuid;
                MachinePuid=machinePuid;
                IpAddress=ipAddress;
                TimeStamp=timeStamp;
                Hr=hr;
                PassportPuid=passportPuid;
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
                if(!(other is MachineRecoveryHistoryEntry))
                {
                    return false;
                }

                return Equals((MachineRecoveryHistoryEntry)other);
            }

            public bool Equals(MachineRecoveryHistoryEntry other)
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
                return MachinePuid.GetHashCode()^UserPuid.GetHashCode()^TimeStamp.GetHashCode();
            }

            public override string ToString()
            {
                return "MachineRecoveryHistoryEntry(UserPuid="+string.Format("0x{0:X}", UserPuid)+" MachinePuid="+string.Format("0x{0:X}", MachinePuid)+" IpAddress="+IpAddress+" TimeStamp="+TimeStamp+" Hr="+string.Format("0x{0:X}", Hr)+" PassportPuid="+string.Format("0x{0:X}", PassportPuid)+" Reason="+Reason+" HashBucket="+HashBucket+")";
            }
        };

        /// <summary> Removes all Recovery history for this machine. </summary>
        public void RemoveAllHistory()
        {
            if (HitSecMHDB)
            {
                WebstoreDB.ExecuteSQLNonQuery(ConfigUtil.SecMachineHistoryWebstoreApp, "delete from t_machine_recovery_history where bi_machine_puid="+(long)MachinePuid, MachinePuid);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery("delete from t_machine_recovery_history where bi_machine_puid="+(long)MachinePuid, MachinePuid);
            }
        }

        /// <summary> Adds or updates a history entry for this machine. </summary>
        public void SetHistory(MachineRecoveryHistoryEntry ent)
        {
            if (ent.MachinePuid!=MachinePuid)
            {
                throw new System.Exception("Cannot set row for the wrong machine puid.");
            }

            string query=QueryGenerator.GenerateUpdateOrInsert("t_machine_recovery_history",
                                                  new string[]{"bi_user_puid", "bi_machine_puid", "vc_ip_address", "dt_timestamp", "i_hr", "bi_user_passport_puid", "ti_reason", "si_hash_bucket"},
                                                  new object[]{ent.UserPuid,   ent.MachinePuid,   ent.IpAddress,   ent.TimeStamp,  ent.Hr, ent.PassportPuid,        ent.Reason,  ent.HashBucket},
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
        public MachineRecoveryHistoryEntry[] GetAllHistory()
        {
            System.Collections.Generic.List<MachineRecoveryHistoryEntry> entries=new System.Collections.Generic.List<MachineRecoveryHistoryEntry>();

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
                ws.CommandSql="select bi_user_puid, vc_ip_address, dt_timestamp, i_hr, bi_user_passport_puid, ti_reason, si_hash_bucket from t_machine_recovery_history where bi_machine_puid="+(long)MachinePuid;

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        MachineRecoveryHistoryEntry entry=new MachineRecoveryHistoryEntry();
                        entry.UserPuid=(ulong)(long)reader[0];
                        entry.MachinePuid=MachinePuid;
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

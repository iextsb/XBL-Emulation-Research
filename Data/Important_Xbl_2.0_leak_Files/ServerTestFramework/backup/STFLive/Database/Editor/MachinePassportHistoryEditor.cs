using xonline.common.sql.webstore;
using xonline.common.config;

using Microsoft.Webstore.WstClient;

namespace ServerTestFramework.Database
{
    public class MachinePassportHistoryEditor
    {
        /// <summary> Machine Puid.  This is the only non-cached information we store about the machine's Passport history. </summary>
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

        #region Create an instance of MachinePassportHistoryEditor

        //constructor is not for public use
        private MachinePassportHistoryEditor() {}

        //TODO: Once the UODB version is deprecated and completely removed, we can remove hitSecMHDBInsteadOfUodb
        public static MachinePassportHistoryEditor FromMachinePuid(ulong mpuid, bool hitSecMHDBInsteadOfUodb)
        {
            MachinePassportHistoryEditor mghe=new MachinePassportHistoryEditor();
            mghe.machinePuid=mpuid;
            mghe.hitSecMHDB=hitSecMHDBInsteadOfUodb;
            return mghe;
        }

        #endregion

        #region Access the "assets" of the machine's Passport history

        public class MachinePassportHistoryEntry: System.IEquatable<MachinePassportHistoryEntry>
        {
            public ulong UserPuid;
            public ulong MachinePuid;
            public string IpAddress;
            public System.DateTime TimeStamp;
            public uint Hr;
            public ulong ?OldPassport;
            public ulong ?NewPassport;
            public byte Reason;
            public short HashBucket;

            public MachinePassportHistoryEntry()
            {
            }

            //TODO: Once the UODB version is deprecated and completely removed, we can remove isSecMHDBInsteadOfUodbHashing
            public MachinePassportHistoryEntry(ulong userPuid, ulong machinePuid, string ipAddress, System.DateTime timeStamp, uint hr, ulong ?oldPassport, ulong ?newPassport, byte reason, bool isSecMHDBInsteadOfUodbHashing)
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
                    HashBucket=(short)WebstoreDB.GetHashBucket(ConfigUtil.SecMachineHistoryWebstoreApp, machinePuid);
                }
                else
                {
                    HashBucket=(short)UodbWS.GetHashBucket(machinePuid);
                }
            }

            public override bool Equals(object other)
            {
                if(!(other is MachinePassportHistoryEntry))
                {
                    return false;
                }

                return Equals((MachinePassportHistoryEntry)other);
            }

            public bool Equals(MachinePassportHistoryEntry other)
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
                return MachinePuid.GetHashCode()^UserPuid.GetHashCode()^TimeStamp.GetHashCode();
            }

            public override string ToString()
            {
                return "MachinePassportHistoryEntry(UserPuid="+string.Format("0x{0:X}", UserPuid)+" MachinePuid="+string.Format("0x{0:X}", MachinePuid)+" IpAddress="+IpAddress+" TimeStamp="+TimeStamp+" Hr="+string.Format("0x{0:X}", Hr)+" OldPassport="+(OldPassport!=null?string.Format("0x{0:X}", OldPassport):"")+" NewPassport="+(NewPassport!=null?string.Format("0x{0:X}", NewPassport):"")+" Reason="+Reason+" HashBucket="+HashBucket+")";
            }
        };

        /// <summary> Removes all Passport history for this machine. </summary>
        public void RemoveAllHistory()
        {
            if (HitSecMHDB)
            {
                WebstoreDB.ExecuteSQLNonQuery(ConfigUtil.SecMachineHistoryWebstoreApp, "delete from t_machine_passport_history where bi_machine_puid="+(long)MachinePuid, MachinePuid);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery("delete from t_machine_passport_history where bi_machine_puid="+(long)MachinePuid, MachinePuid);
            }
        }

        /// <summary> Adds or updates a history entry for this machine. </summary>
        public void SetHistory(MachinePassportHistoryEntry ent)
        {
            if (ent.MachinePuid!=MachinePuid)
            {
                throw new System.Exception("Cannot set row for the wrong machine puid.");
            }

            string query=QueryGenerator.GenerateUpdateOrInsert("t_machine_passport_history",
                                                  new string[]{"bi_user_puid", "bi_machine_puid", "vc_ip_address", "dt_timestamp", "i_hr", "bi_old_passport_puid", "bi_new_passport_puid", "ti_reason", "si_hash_bucket"},
                                                  new object[]{ent.UserPuid,   ent.MachinePuid,   ent.IpAddress,   ent.TimeStamp,  ent.Hr, ent.OldPassport,        ent.NewPassport,        ent.Reason,  ent.HashBucket},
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
        public MachinePassportHistoryEntry[] GetAllHistory()
        {
            System.Collections.Generic.List<MachinePassportHistoryEntry> entries=new System.Collections.Generic.List<MachinePassportHistoryEntry>();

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
                ws.CommandSql="select bi_user_puid, vc_ip_address, dt_timestamp, i_hr, bi_old_passport_puid, bi_new_passport_puid, ti_reason, si_hash_bucket from t_machine_passport_history where bi_machine_puid="+(long)MachinePuid;

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        MachinePassportHistoryEntry entry=new MachinePassportHistoryEntry();
                        entry.UserPuid=(ulong)(long)reader[0];
                        entry.MachinePuid=MachinePuid;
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

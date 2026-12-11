using System;
using xonline.common.sql.webstore;
using xonline.common.config;
using Microsoft.Webstore.WstClient;

using System.Collections.Generic;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating beta groups.
    /// </summary>
    public class BetaGroupEditor: EditorCommon
    {
        /// <summary> Beta Group ID.  This is the only non-cached information we store about the beta group. </summary>
        public System.Guid Id
        {
            get { return id; }
        }

        private System.Guid id;

        /// <summary>
        ///     Nuke the group from orbit. This includes all references to it. You better be sure.
        /// </summary>
        public static void NukeGroup(Guid id)
        {
            BetaGroupEditor bge = FromId(id);
            if (bge.Exists)
            {
                UodbWS.ExecuteSQLNonQuery(String.Format("delete from t_title_versions where uid_beta_group_id = '{0}'", bge.Id), null);
                UodbWS.ExecuteSQLNonQuery(String.Format("delete from t_machine_beta_groups where uid_group_id = '{0}'", bge.Id), null);
                UodbWS.ExecuteSQLNonQuery(String.Format("delete from t_beta_group where uid_group_id = '{0}'", bge.Id), null);
                bge.RemoveReleaseInfo();
            }
        }

        #region Create an instance of BetaGroupEditor

        /// <summary>
        ///     Get all beta groups, accross all partitions.
        /// </summary>
        public static IEnumerable<BetaGroupEditor> GetAllBetaGroups()
        {
            return UodbWS.ExecuteOnAllPartitions("SELECT uid_group_id FROM t_beta_group", delegate(WstDataReader reader) { return FromId((Guid)reader["uid_group_id"]); });
        }

        /// <summary> Construct from an existing beta group id (does not guarentee that the group exists). </summary>
        public static BetaGroupEditor FromId(System.Guid existingId)
        {
            BetaGroupEditor bge=new BetaGroupEditor();
            bge.id=existingId;
            return bge;
        }

        /// <summary> Constructs from a beta group id, creating the beta group in the db if it does not already exist. </summary>
        public static BetaGroupEditor CreateOrUseExistingId(System.Guid existingId)
        {
            BetaGroupEditor bge=new BetaGroupEditor();
            bge.id=existingId;

            //only add the entry if needed
            if (!UodbWS.DoesBetaGroupExist(existingId))
            {
                string queryString = String.Format("exec p_beta_group_create '{0}', 'Unnamed test group {0}', '{1}', {2}",
                        bge.id, System.Security.Principal.WindowsIdentity.GetCurrent().Name, UodbWS.GetHashBucket(bge.id));

                UodbWS.ExecuteSQLNonQuery(queryString, bge.id);
            }

            return bge;
        }

        /// <summary> Creates a new beta group. </summary>
        public static BetaGroupEditor CreateNew()
        {
            return CreateOrUseExistingId(System.Guid.NewGuid());
        }

        //constructor is not for public consumption.
        private BetaGroupEditor()
        {
        }

        #endregion

        // --

        #region Lookup or alter properties of the beta group

        /// <summary> Whether the beta group actually exists in the db. </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=UodbWS.DoesBetaGroupExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary> Name of the group. </summary>
        public string Name
        {
            get
            {
                return GetGenericUserProperty<string>("vc_group_name", "groupname");
            }

            set
            {
                SetGenericUserProperty("vc_group_name", "groupname", value);
            }
        }

        /// <summary> Who created the group. </summary>
        public string Creator
        {
            get
            {
                return GetGenericUserProperty<string>("vc_created_by", "creator");
            }

            set
            {
                SetGenericUserProperty("vc_created_by", "creator", value);
            }
        }

        /// <summary> When the group was created. </summary>
        public System.DateTime Created
        {
            get
            {
                return GetGenericUserProperty<System.DateTime>("dt_created", "createDate");
            }

            set
            {
                SetGenericUserProperty("dt_created", "createDate", value);
            }
        }

        /// <summary> Webstore SQL hash bucket. </summary>
        public short HashBucket
        {
            get
            {
                return GetGenericUserProperty<short>("si_hash_bucket", "hash");
            }

            set
            {
                SetGenericUserProperty("si_hash_bucket", "hash", value);
            }
        }

        /// <summary> Generic implementation of returning a property from a table hashed on guid (or cache if able). </summary>
        private TypeOfProperty GetGenericUserProperty<TypeOfProperty>(string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from t_beta_group where uid_group_id='"+id+"'", id);
            if (ret!=null)
            {
                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_beta_group", columnName, id.ToString());
        }

        /// <summary> Generic implementation of setting a property in a table hashed on guid.  The value must be convertible to a string in a way that SQL understands. </summary>
        private void SetGenericUserProperty<TypeOfProperty>(string columnName, string cacheName, TypeOfProperty value)
        {
            UodbWS.ExecuteSQLNonQuery("update t_beta_group set "+columnName+"='"+EscapeString(value.ToString())+"' where uid_group_id='"+id+"'", id);
            SetCacheEntry(cacheName, value);
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            return "Beta Group"+id;
        }

        //Long string containing every field of the beta group.  This call can be expensive, as it may make db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return "Nonexistant "+ToString();
                }
                else
                {
                    return ToString()+
                        "(Name="+Name+
                        ", Creator="+Creator+
                        ", Created="+Created+")";
                }
            }
        }

        #region Add or remove "assets" for the beta group

        /// <summary> Returns all machines in the group. </summary>
        public ulong[] GetAllMachines()
        {
            List<ulong> machs=new List<ulong>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p=0; p<ws.PhysicalPartitions; ++p)
                {
                    ws.PhysicalPartition=p;
                    ws.CommandSql="select bi_machine_puid from t_machine_beta_groups where uid_group_id='"+id+"'";

                    using (WstDataReader reader=ws.Execute())
                    {
                        while (reader.Read())
                        {
                            machs.Add((ulong)(long)reader[0]);
                        }
                    }
                }
            }

            return machs.ToArray();
        }

        /// <summary> Returns all console IDs in the group. </summary>
        public string[] GetAllConsoles()
        {
            List<string> machs=new List<string>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p=0; p<ws.PhysicalPartitions; ++p)
                {
                    ws.PhysicalPartition=p;
                    ws.CommandSql="select vc_serial_num from t_machine_beta_groups as tmbg inner join t_machines as tm on tm.bi_machine_puid=tmbg.bi_machine_puid  where uid_group_id='"+id+"'";

                    using (WstDataReader reader=ws.Execute())
                    {
                        while (reader.Read())
                        {
                            machs.Add((string)reader[0]);
                        }
                    }
                }
            }

            return machs.ToArray();
        }

        /// <summary> Removes all machine from the group. </summary>
        public void RemoveAllMachines()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_machine_beta_groups where uid_group_id='"+id+"'", null);
        }

        /// <summary> Add a machine to the group, if it does not already contain it. </summary>
        public void AddMachine(ulong machine)
        {
            UodbWS.ExecuteSQLNonQuery("exec p_beta_group_machine_add "+(long)machine+", '"+id+"'" + "," + UodbWS.GetHashBucket(machine), machine);
        }

        public class BetaReleaseInfo
        {
            public string SOMRevision;
            public string SMRevision;
            public int FlashVersion;
        }

        public BetaReleaseInfo GetReleaseInfo()
        {
            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                WebstoreDB.SetHashValue(ws, Id);
                ws.CommandSql="select vc_som_revision, vc_sm_revision, i_flash_version from t_beta_group_releases where uid_group_id='"+Id+"'";

                using (WstDataReader reader=ws.Execute())
                {
                    if (reader.Read())
                    {
                        BetaReleaseInfo info=new BetaReleaseInfo();
                        info.SOMRevision=(string)reader[0];
                        info.SMRevision=(string)reader[1];
                        info.FlashVersion=(int)reader[2];

                        return info;
                    }
                    else
                    {
                        return null;
                    }
                }
            }
        }

        public void SetReleaseInfo(BetaReleaseInfo info)
        {
            int bucket=UodbWS.GetHashBucket(Id);
            string query=QueryGenerator.GenerateUpdateOrInsert("t_beta_group_releases",
                                                  new string[]{"uid_group_id", "vc_som_revision", "vc_sm_revision", "i_flash_version",            "si_hash_bucket"},
                                                  new string[]{Id.ToString(),  info.SOMRevision,  info.SMRevision,  info.FlashVersion.ToString(), bucket.ToString()},
                                                  new string[]{"uid_group_id"});
            UodbWS.ExecuteSQLNonQuery(query, Id);
        }

        public void RemoveReleaseInfo()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_beta_group_releases where uid_group_id='"+Id+"'", Id);
        }

        #endregion
    };
}

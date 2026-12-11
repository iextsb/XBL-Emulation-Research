using xonline.common.sql.webstore;
using xonline.common.config;
using Microsoft.Webstore.WstClient;

using System.Collections.Generic;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating an individual privilege.
    /// </summary>
    public class PrivilegeEditor: EditorCommon
    {
        /// <summary>
        /// Privilege ID.  This is the only non-cached information we store about the privilege.
        /// </summary>
        public byte Id
        {
            get { return id; }
        }

        private byte id=0;

        #region Create an instance of PrivilegeEditor

        /// <summary>
        /// Construct from an existing privilege id (does not guarentee that the privilege exists).
        /// </summary>
        public static PrivilegeEditor FromId(byte privilegeId)
        {
            PrivilegeEditor priv=new PrivilegeEditor();
            priv.id=privilegeId;
            return priv;
        }

        /// <summary>
        /// Constructs from a privilege id, creating the privilege in the db if it does not already exist.
        /// </summary>
        public static PrivilegeEditor CreateOrUseExistingId(byte privilegeId)
        {
            PrivilegeEditor priv=new PrivilegeEditor();
            priv.id=privilegeId;

            //insert the t_privileges entry if needed
            if (!UodbWS.DoesPrivilegeExist(privilegeId))
            {
                UodbWS.ExecuteSQLNonQuery("insert into t_privileges (ti_privilege_id,vc_name) values ("+(int)privilegeId+", 'Test Privilege "+privilegeId+"')", null);
            }

            return priv;
        }

        //constructor is not for public consumption.
        private PrivilegeEditor()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the privilege

        /// <summary>
        /// Whether the privilege actually exists in the db.
        /// </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=id!=0 && UodbWS.DoesPrivilegeExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>
        /// Name of the privilege.
        /// </summary>
        public string Name
        {
            get
            {
                if (HasCachedEntry("name"))
                {
                    return (string)cache["name"];
                }

                object ret=UodbWS.ExecuteSQLScalar("select vc_name from t_privileges where ti_privilege_id="+(int)id, null);
                if (ret==null)
                {
                    throw new RowDoesNotExistException("t_privileges", "ti_privilege_id", id.ToString());
                }
                string name=(string)ret;
                SetCacheEntry("name", name);
                return name;
            }

            set
            {
                UodbWS.ExecuteSQLNonQuery("update t_privileges set vc_name='"+EscapeString(value)+"' where ti_privilege_id="+id, null);
                SetCacheEntry("name", value);
            }
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            if (id==0)
            {
                return "Nonexistant Privilege (id=0)";
            }
            else
            {
                return string.Format("Privilege 0x{0:X}", id);
            }
        }

        //Long string containing every field of the privilege.  This call can be expensive, as it may make db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return string.Format("Nonexistant Privilege 0x{0:X}", id);
                }
                else
                {
                    return ToString()+
                        "\nName="+Name;
                }
            }
        }
    };

    // --

    /// <summary>
    /// Utility for altering or creating a privilege set.
    /// </summary>
    public class PrivilegeSetEditor: EditorCommon
    {
        /// <summary>
        /// Privelege set ID.  This is the only non-cached information we store about the privilege set.
        /// </summary>
        public ushort Id
        {
            get { return id; }
        }

        private ushort id=0;

        #region Create an instance of PrivilegeSetEditor

        /// <summary>
        /// Construct from an existing privilege set id (does not guarentee that the privilege set exists).
        /// </summary>
        public static PrivilegeSetEditor FromId(ushort privilegeSetId)
        {
            PrivilegeSetEditor privset=new PrivilegeSetEditor();
            privset.id=privilegeSetId;
            return privset;
        }

        /// <summary>
        /// Constructs from a privilege set id, creating the privilege set in the db if it does not already exist.
        /// </summary>
        public static PrivilegeSetEditor CreateOrUseExistingId(ushort privilegeSetId)
        {
            PrivilegeSetEditor privset=new PrivilegeSetEditor();
            privset.id=privilegeSetId;

            //insert the t_privileges entry if needed
            if (!UodbWS.DoesPrivilegeSetExist(privilegeSetId))
            {
                UodbWS.ExecuteSQLNonQuery("insert into t_privilege_set (si_privilege_set_id,vc_friendly_name) values ("+(short)privilegeSetId+", 'Test Privilege Set "+privilegeSetId+"')", null);
            }

            return privset;
        }

        //constructor is not for public consumption.
        private PrivilegeSetEditor()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the privilege set

        /// <summary>
        /// Whether the privilege set actually exists in the db.
        /// </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=id!=0 && UodbWS.DoesPrivilegeSetExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>
        /// Name of the privilege set.
        /// </summary>
        public string Name
        {
            get
            {
                if (HasCachedEntry("name"))
                {
                    return (string)cache["name"];
                }

                object ret=UodbWS.ExecuteSQLScalar("select vc_friendly_name from t_privilege_set where si_privilege_set_id="+(short)id, null);
                if (ret==null)
                {
                    throw new RowDoesNotExistException("t_privilege_set", "si_privilege_set_id", id.ToString());
                }
                string name=(string)ret;
                SetCacheEntry("name", name);
                return name;
            }

            set
            {
                UodbWS.ExecuteSQLNonQuery("update t_privilege_set set vc_friendly_name='"+EscapeString(value)+"' where si_privilege_set_id="+(short)id, null);
                SetCacheEntry("name", value);
            }
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            if (id==0)
            {
                return "Nonexistant Privilege Set (id=0)";
            }
            else
            {
                return string.Format("Privilege Set 0x{0:X}", id);
            }
        }

        //Long string containing every field of the privilege set.  This call can be expensive, as it may make db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return string.Format("Nonexistant Privilege Set 0x{0:X}", id);
                }
                else
                {
                    string ret=ToString();
                    ret+="\nName="+Name;
                    ret+="\nPrivileges: "+StringUtils.MakeCommaSeparatedList(GetAllPrivileges());
                    return ret;
                }
            }
        }

        #region Add or remove "assets" for the privilege set

        /// <summary>
        /// Returns all granted privileges from the set.
        /// </summary>
        public byte[] GetAllPrivileges()
        {
            List<byte> privs=new List<byte>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select ti_privilege_id from t_privilege_set_privilege where si_privilege_set_id="+(short)id+" and ti_is_grant=1";

                using (WstDataReader myDataReader=ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        privs.Add((byte)myDataReader[0]);
                    }
                }
            }

            return privs.ToArray();
        }

        /// <summary>
        /// Removes all privileges from the set.
        /// </summary>
        public void RemoveAllPrivileges()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_privilege_set_privilege where si_privilege_set_id="+(short)id, null);
        }

        /// <summary>
        /// Add a privilege to a set, if it does not already contain it.
        /// </summary>
        public void AddPrivilege(byte privilegeId)
        {
            string query="if (0=(select count(ti_privilege_id) from t_privilege_set_privilege where si_privilege_set_id="+(short)id+" and ti_privilege_id="+(int)privilegeId+")) ";
            query+="begin insert into t_privilege_set_privilege (si_privilege_set_id, ti_privilege_id, ti_is_grant) values ("+(short)id+", "+(int)privilegeId+", 1) end";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        #endregion
    };
}

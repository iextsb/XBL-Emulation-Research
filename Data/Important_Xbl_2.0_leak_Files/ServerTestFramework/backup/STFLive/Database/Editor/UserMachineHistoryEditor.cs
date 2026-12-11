using System;
using System.Text;
using System.Collections.Generic;
using xonline.common.sql.webstore;
using Microsoft.Webstore.WstClient;
using System.Net;

namespace ServerTestFramework.Database
{
    public class UserMachineHistoryEditor : EditorCommon
    {
        private ulong userPuid;
        public ulong UserPuid
        {
            get { return userPuid; }
        }

        private ulong machinePuid;
        public ulong MachinePuid
        {
            get { return machinePuid; }
        }

        /// <summary> Whether the row actually exists in the db. </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                String sql = "select count(0) from t_user_machine_history where bi_user_puid="+(long)userPuid+" and bi_machine_puid="+(long)machinePuid;
                bool exists = (int)UodbWS.ExecuteSQLScalar(sql, userPuid) != 0;
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        public DateTime FirstSeen
        {
            get { return GetGenericHistoryProperty<DateTime>("d_first_seen"); }
            set { SetGenericHistoryProperty("d_first_seen", value); }
        }

        public DateTime LastSeen
        {
            get { return GetGenericHistoryProperty<DateTime>("d_last_seen"); }
            set { SetGenericHistoryProperty("d_last_seen", value); }
        }

        public Int32 DaysSeen
        {
            get { return GetGenericHistoryProperty<Int32>("i_days_seen"); }
            set { SetGenericHistoryProperty("i_days_seen", value); }
        }

        public DateTime LastChange
        {
            get { return GetGenericHistoryProperty<DateTime>("dt_change_datetime"); }
        }

        public string IPAddress
        {
            get { return GetGenericNullableStringHistoryProperty("vc_ip_address"); }
            set { SetGenericNullableHistoryProperty("vc_ip_address", value); }
        }

        public System.DateTime? FirstSignin
        {
            get { return GetGenericNullableHistoryProperty<DateTime>("dt_first_signin"); }
            set { SetGenericNullableHistoryProperty("dt_first_signin", value); }
        }

        public System.DateTime? LastSignin
        {
            get { return GetGenericNullableHistoryProperty<DateTime>("dt_last_signin"); }
            set { SetGenericNullableHistoryProperty("dt_last_signin", value); }
        }

        public System.DateTime? LastSignout
        {
            get { return GetGenericNullableHistoryProperty<DateTime>("dt_last_signout"); }
            set { SetGenericNullableHistoryProperty("dt_last_signout", value); }
        }

        public string FriendlyName
        {
            get { return GetGenericNullableStringHistoryProperty("vc_friendly_name"); }
            set { SetGenericNullableHistoryProperty("vc_friendly_name", value); }
        }

        public int TrustLevel
        {
            get { return GetGenericHistoryProperty<int>("i_trust_level"); }
            set { SetGenericHistoryProperty("i_trust_level", value); }
        }

        public short HashBucket
        {
            get { return GetGenericHistoryProperty<short>("si_hash_bucket"); }
            set { SetGenericHistoryProperty("si_hash_bucket", value); }
        }

        // -

        public static UserMachineHistoryEditor FromId(ulong userPuid, ulong machinePuid)
        {
            UserMachineHistoryEditor editor = new UserMachineHistoryEditor();
            editor.userPuid = userPuid;
            editor.machinePuid = machinePuid;

            return editor;
        }

        public static UserMachineHistoryEditor[] FromUserId(ulong userPuid)
        {
            List<UserMachineHistoryEditor> editorList = new List<UserMachineHistoryEditor>();

            using (WSClient ws = new WSClient(xonline.common.config.ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType = WstPartitionType.Logical;
                ws.SetHashVal(userPuid);
                ws.CommandSql = "select bi_machine_puid from t_user_machine_history where bi_user_puid=" + (long)userPuid;

                using (WstDataReader reader = ws.Execute())
                {
                    while (reader.Read())
                    {
                        ulong machinePuid = (ulong)(long)reader[0];
                        editorList.Add(UserMachineHistoryEditor.FromId(userPuid, machinePuid));
                    }
                }
            }

            return editorList.ToArray();
        }

        public static UserMachineHistoryEditor[] FromMachineId(ulong machinePuid)
        {
            List<UserMachineHistoryEditor> editorList=new List<UserMachineHistoryEditor>();

            using (WSClient ws=new WSClient(xonline.common.config.ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                for (int p=0; p<ws.PhysicalPartitions; ++p)
                {
                    ws.PartitionType=WstPartitionType.Physical;
                    ws.PhysicalPartition=p;
                    ws.CommandSql="select bi_user_puid from t_user_machine_history where bi_machine_puid="+(long)machinePuid;

                    using (WstDataReader reader=ws.Execute())
                    {
                        while (reader.Read())
                        {
                            ulong userPuid=(ulong)(long)reader[0];
                            editorList.Add(UserMachineHistoryEditor.FromId(userPuid, machinePuid));
                        }
                    }
                }
            }

            return editorList.ToArray();
        }

        public static UserMachineHistoryEditor CreateOrUseExisting(ulong userPuid, ulong machinePuid)
        {
            UserMachineHistoryEditor editor = UserMachineHistoryEditor.FromId(userPuid, machinePuid);
            if (editor.Exists)
            {
                return editor;
            }

            // Use the local computer IP to populate vc_ip_address
            string localIp = null;
            IPAddress[] ipAddresses = Dns.GetHostAddresses(Dns.GetHostName());
            foreach (IPAddress ipAddress in ipAddresses)
            {
                if (ipAddress.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    localIp = ipAddress.ToString();
                    break;
                }
            }

            // We have to get the Hash Bucket :(
            UserEditor user = UserEditor.FromPuid(userPuid);

            //create it
            String query = QueryGenerator.GenerateUpdateOrInsert("t_user_machine_history",
                new String[] { "bi_user_puid", "bi_machine_puid", "d_first_seen", "d_last_seen", "i_days_seen", "dt_change_datetime", "si_hash_bucket", "vc_ip_address"},
                new Object[] { userPuid,       machinePuid,       DateTime.Now,   DateTime.Now,  1,             DateTime.Now,         user.HashBucket,  localIp},
                new String[] { "bi_user_puid", "bi_machine_puid" });

            UodbWS.ExecuteSQLNonQuery(query, userPuid);

            return editor;
        }

        public static void ObliterateUserHistory(ulong puid)
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_user_machine_history where bi_user_puid="+(long)puid, puid);
        }

        // -

        /// <summary> Generic implementation of returning a property from an site (or cache if able). </summary>
        private TypeOfProperty GetGenericHistoryProperty<TypeOfProperty>(string columnName)
        {
            if (HasCachedEntry(columnName))
            {
                return (TypeOfProperty)cache[columnName];
            }

            String sql = String.Format("select {0} from t_user_machine_history where bi_user_puid={1} and bi_machine_puid = {2}",
                columnName, QueryGenerator.EvaluateObject(userPuid), QueryGenerator.EvaluateObject(machinePuid));

            object ret = UodbWS.ExecuteSQLScalar(sql, userPuid);

            if (ret != null)
            {
                TypeOfProperty val = (TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(columnName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_user_machine_history", "bi_user_puid, bi_machine_puid", (long)userPuid + ", " + (long)machinePuid);
        }

        /// <summary> Generic implementation of setting a property in an site.  The value must be convertible to a string in a way that SQL understands. </summary>
        private void SetGenericHistoryProperty<TypeOfProperty>(string columnName, TypeOfProperty value)
        {
            String sql = String.Format("update t_user_machine_history set {0}={1} where bi_user_puid={2} and bi_machine_puid={3}",
                columnName, QueryGenerator.EvaluateObject(value), QueryGenerator.EvaluateObject(userPuid), QueryGenerator.EvaluateObject(machinePuid));
            UodbWS.ExecuteSQLNonQuery(sql, userPuid);
            SetCacheEntry(columnName, value);
        }

        /// <summary> Generic implementation of returning a property from a table hashed on puid (or cache if able), for columns that may be null. </summary>
        private System.Nullable<TypeOfProperty> GetGenericNullableHistoryProperty<TypeOfProperty>(string columnName)
            where TypeOfProperty:struct
        {
            if (HasCachedEntry(columnName))
            {
                return (TypeOfProperty)cache[columnName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from t_user_machine_history where bi_user_puid="+(long)userPuid+" and bi_machine_puid="+(long)machinePuid, userPuid);
            if (ret!=null)
            {
                if (ret==System.DBNull.Value)
                {
                    return null;
                }

                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(columnName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_user_machine_history", columnName, userPuid.ToString());
        }

        /// <summary> Generic implementation of returning a property from a table hashed on puid (or cache if able), for columns that may be null. </summary>
        private string GetGenericNullableStringHistoryProperty(string columnName)
        {
            if (HasCachedEntry(columnName))
            {
                return (string)cache[columnName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from t_user_machine_history where bi_user_puid="+(long)userPuid+" and bi_machine_puid="+(long)machinePuid, userPuid);
            if (ret!=null)
            {
                if (ret==System.DBNull.Value)
                {
                    return null;
                }

                string val=(string)ret;
                SetCacheEntry(columnName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_user_machine_history", columnName, userPuid.ToString());
        }

        /// <summary> Generic implementation of setting a property in a table hashed on puid for columns that may be null.  The value must be convertible to a string in a way that SQL understands, or null. </summary>
        private void SetGenericNullableHistoryProperty(string columnName, object value)
        {
            if (value==null)
            {
                UodbWS.ExecuteSQLNonQuery("update t_user_machine_history set "+columnName+"=null where bi_user_puid="+(long)userPuid+" and bi_machine_puid="+(long)machinePuid, userPuid);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery("update t_user_machine_history set "+columnName+"='"+EscapeString(value.ToString())+"' where bi_user_puid="+(long)userPuid+" and bi_machine_puid="+(long)machinePuid, userPuid);
            }

            SetCacheEntry(columnName, value);
        }
    }
}

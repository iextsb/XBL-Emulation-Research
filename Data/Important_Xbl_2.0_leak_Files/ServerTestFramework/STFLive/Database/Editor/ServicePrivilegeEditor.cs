using xonline.common.sql.webstore;
using xonline.common.config;
using Microsoft.Webstore.WstClient;

using System.Collections.Generic;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
    /// <summary> Utility for altering or creating a service-privilege set. </summary>
    public class ServicePrivilegeSetEditor: EditorCommon
    {
        /// <summary> Service-Privilege set ID.  This is the only non-cached information we store about the privilege set. </summary>
        public ushort Id
        {
            get { return id; }
        }

        private ushort id=0;

        #region Create an instance of ServicePrivilegeSetEditor

        /// <summary> Construct from an existing service-privilege set id (does not guarentee that the service-privilege set exists). </summary>
        public static ServicePrivilegeSetEditor FromId(ushort servicePrivilegeSetId)
        {
            ServicePrivilegeSetEditor servprivset=new ServicePrivilegeSetEditor();
            servprivset.id=servicePrivilegeSetId;
            return servprivset;
        }

        /// <summary> Constructs from a service-privilege set id, creating the set in the db if it does not already exist.  The created set does not reference any service or privilege sets. </summary>
        public static ServicePrivilegeSetEditor CreateOrUseExistingId(ushort servicePrivilegeSetId)
        {
            ServicePrivilegeSetEditor servprivset=new ServicePrivilegeSetEditor();
            servprivset.id=servicePrivilegeSetId;

            //insert the t_privileges entry if needed
            if (!UodbWS.DoesServicePrivilegeSetExist(servicePrivilegeSetId))
            {
                UodbWS.ExecuteSQLNonQuery("insert into t_service_privilege_set (si_service_privilege_set_id, vc_friendly_name, si_service_set_id, si_privilege_set_id) values ("+(short)servicePrivilegeSetId+", 'Test ServicePrivilege Set "+servicePrivilegeSetId+"', null, null)", null);
            }

            return servprivset;
        }

        //constructor is not for public consumption.
        private ServicePrivilegeSetEditor()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the service-privilege set

        /// <summary> Whether the service-privilege set actually exists in the db. </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=id!=0 && UodbWS.DoesServicePrivilegeSetExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary> Name of the service-privilege set. </summary>
        public string Name
        {
            get
            {
                return GetGenericProperty<string>("vc_friendly_name");
            }

            set
            {
                SetGenericProperty("vc_friendly_name", value);
            }
        }

        /// <summary> Service set represented by this group. </summary>
        public System.Nullable<short> ServiceSet
        {
            get
            {
                return GetGenericProperty<short>("si_service_set_id");
            }

            set
            {
                SetGenericProperty("si_service_set_id", value);
            }
        }

        /// <summary> Privilege set represented by this group. </summary>
        public System.Nullable<short> PrivilegeSet
        {
            get
            {
                return GetGenericProperty<System.Nullable<short>>("si_privilege_set_id");
            }

            set
            {
                SetGenericProperty("si_privilege_set_id", value);
            }
        }

        /// <summary> Generic implementation of returning a property from a table based on id (or cache if able). </summary>
        private TypeOfProperty GetGenericProperty<TypeOfProperty>(string columnName)
        {
            if (HasCachedEntry(columnName))
            {
                return (TypeOfProperty)cache[columnName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from t_service_privilege_set where si_service_privilege_set_id="+QueryGenerator.EvaluateObject(id), null);
            if (ret!=null)
            {
                if (ret==System.DBNull.Value)
                {
                    return default(TypeOfProperty);
                }

                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(columnName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_service_privilege_set", columnName, id.ToString());
        }

        /// <summary> Generic implementation of setting a property in a table based on id.  The value must be convertible to a string in a way that SQL understands. </summary>
        private void SetGenericProperty<TypeOfProperty>(string columnName, TypeOfProperty value)
        {
            UodbWS.ExecuteSQLNonQuery("update t_service_privilege_set set "+columnName+"="+QueryGenerator.EvaluateObject(value)+" where si_service_privilege_set_id="+QueryGenerator.EvaluateObject(id), null);
            SetCacheEntry(columnName, value);
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            return string.Format("ServicePrivilege Set 0x{0:X}", id);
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
                    ret+="\nName: "+Name;
                    ret+="\nServiceSet: "+ServiceSet;
                    ret+="\nPrivilegeSet: "+PrivilegeSet;
                    return ret;
                }
            }
        }
    };
}

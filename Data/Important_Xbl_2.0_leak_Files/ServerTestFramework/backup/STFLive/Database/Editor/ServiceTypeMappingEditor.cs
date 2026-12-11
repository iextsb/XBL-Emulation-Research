using xonline.common.sql.webstore;
using xonline.common.config;
using Microsoft.Webstore.WstClient;

using System.Collections.Generic;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating an individual service type mapping.
    /// </summary>
    public class ServiceTypeMappingEditor: EditorCommon
    {
        /// <summary>
        /// Service Type Mapping ID.  This is the only non-cached information we store about the service type mapping.
        /// </summary>
        public ushort Id
        {
            get { return id; }
        }

        private ushort id=0;

        #region Create an instance of ServiceTypeMappingEditor

        /// <summary>
        /// Construct from an existing service type mapping id (does not guarentee that it exists).
        /// </summary>
        public static ServiceTypeMappingEditor FromId(ushort serviceTypeMappingId)
        {
            ServiceTypeMappingEditor stm=new ServiceTypeMappingEditor();
            stm.id=serviceTypeMappingId;
            return stm;
        }

        /// <summary>
        /// Constructs from a service type mapping id, creating the service type mapping in the db if it does not already exist.
        /// </summary>
        public static ServiceTypeMappingEditor CreateOrUseExistingId(ushort serviceTypeMappingId)
        {
            ServiceTypeMappingEditor stm=new ServiceTypeMappingEditor();
            stm.id=serviceTypeMappingId;

            //insert the entry if needed
            if (!UodbWS.DoesServiceTypeMappingExist(serviceTypeMappingId))
            {
                UodbWS.ExecuteSQLNonQuery("insert into t_service_type_mapping (si_service_type_mapping_id,   vc_friendly_name,                       ti_service_type,ti_client_type,si_country_set_id,si_privilege_set_id,si_service_set_id,si_subscription_type_set_id,dt_start,dt_end) values ("+
                                                                              (short)serviceTypeMappingId+", 'TestMapping "+serviceTypeMappingId+"', 1,              2,             null,             null,               null,             null,                       null,    null)", null);
            }

            return stm;
        }

        //constructor is not for public consumption.
        private ServiceTypeMappingEditor()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the serviceTypeMapping

        /// <summary>
        /// Whether the serviceTypeMapping actually exists in the db.
        /// </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=id!=0 && UodbWS.DoesServiceTypeMappingExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>
        /// Name of the mapping.
        /// </summary>
        public string Name
        {
            get
            {
                return GetGenericMappingProperty<string>("vc_friendly_name", "name");
            }

            set
            {
                SetGenericMappingProperty("vc_friendly_name", "name", value);
            }
        }

        /// <summary>
        /// Type of service this mapping is for (from t_service_types).
        /// </summary>
        public byte ServiceType
        {
            get
            {
                return GetGenericMappingProperty<byte>("ti_service_type", "servicetype");
            }

            set
            {
                SetGenericMappingProperty("ti_service_type", "servicetype", value);
            }
        }

        /// <summary>
        /// Type of client this mapping is for (from t_client_types).
        /// </summary>
        public byte ClientType
        {
            get
            {
                return GetGenericMappingProperty<byte>("ti_client_type", "clienttype");
            }

            set
            {
                SetGenericMappingProperty("ti_client_type", "clienttype", value);
            }
        }

        /// <summary>
        /// Set of countries that this mapping is for, or null for all.
        /// </summary>
        public System.Nullable<short> CountrySet
        {
            get
            {
                return GetGenericNullableMappingProperty<short>("si_country_set_id", "countryset");
            }

            set
            {
                SetGenericNullableMappingProperty("si_country_set_id", "countryset", value);
            }
        }

        /// <summary>
        /// Set of privileges that this mapping gets, or null for none.
        /// </summary>
        public System.Nullable<short> PrivilegeSet
        {
            get
            {
                return GetGenericNullableMappingProperty<short>("si_privilege_set_id", "privilegeset");
            }

            set
            {
                SetGenericNullableMappingProperty("si_privilege_set_id", "privilegeset", value);
            }
        }

        /// <summary>
        /// Set of services that this mapping gets, or null for none.
        /// </summary>
        public System.Nullable<short> ServiceSet
        {
            get
            {
                return GetGenericNullableMappingProperty<short>("si_service_set_id", "serviceset");
            }

            set
            {
                SetGenericNullableMappingProperty("si_service_set_id", "serviceset", value);
            }
        }

        /// <summary>
        /// Type of subscription that this mapping gets, or null for none.
        /// </summary>
        public System.Nullable<short> SubscriptionType
        {
            get
            {
                return GetGenericNullableMappingProperty<short>("si_subscription_type_set_id", "subscriptionset");
            }

            set
            {
                SetGenericNullableMappingProperty("si_subscription_type_set_id", "subscriptionset", value);
            }
        }

        /// <summary>
        /// Whether this is for a free trial (TODO: what's the difference between 0 or null here?)
        /// //TODO: This column might be removed soon.
        /// </summary>
        public System.Nullable<byte> IsFreeTrial
        {
            get
            {
                return GetGenericNullableMappingProperty<byte>("ti_is_trial", "istrial");
            }

            set
            {
                SetGenericNullableMappingProperty("ti_is_trial", "istrial", value);
            }
        }

        /// <summary>
        /// The time this mapping becomes effective (null means unbounded).
        /// </summary>
        public System.Nullable<System.DateTime> StartDate
        {
            get
            {
                return GetGenericNullableMappingProperty<System.DateTime>("dt_start", "startdate");
            }

            set
            {
                SetGenericNullableMappingProperty("dt_start", "startdate", value);
            }
        }

        /// <summary>
        /// The time this mapping is no longer effective (null means unbounded).
        /// </summary>
        public System.Nullable<System.DateTime> EndDate
        {
            get
            {
                return GetGenericNullableMappingProperty<System.DateTime>("dt_end", "enddate");
            }

            set
            {
                SetGenericNullableMappingProperty("dt_end", "enddate", value);
            }
        }

        /// <summary>
        /// Generic implementation of returning a property of a service type mapping (or cache if able).
        /// </summary>
        private TypeOfProperty GetGenericMappingProperty<TypeOfProperty>(string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from t_service_type_mapping where si_service_type_mapping_id="+(short)id, null);
            if (ret!=null)
            {
                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_service_type_mapping", columnName, id.ToString());
        }

        /// <summary>
        /// Generic implementation of returning a property of a service type mapping (or cache if able), for columns that may be null.
        /// </summary>
        private System.Nullable<TypeOfProperty> GetGenericNullableMappingProperty<TypeOfProperty>(string columnName, string cacheName)
            where TypeOfProperty:struct
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from t_service_type_mapping where si_service_type_mapping_id="+(short)id, null);
            if (ret!=null)
            {
                if (ret==System.DBNull.Value)
                {
                    return null;
                }

                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_service_type_mapping", columnName, id.ToString());
        }

        /// <summary>
        /// Generic implementation of setting a property of a service type mapping.  The value must be convertible to a string in a way that SQL understands.
        /// </summary>
        private void SetGenericMappingProperty<TypeOfProperty>(string columnName, string cacheName, TypeOfProperty value)
        {
            UodbWS.ExecuteSQLNonQuery("update t_service_type_mapping set "+columnName+"='"+EscapeString(value.ToString())+"' where si_service_type_mapping_id="+(short)id, null);
            SetCacheEntry(cacheName, value);
        }

        /// <summary>
        /// Generic implementation of setting a property of a service type mapping for columns that may be null.  The value must be convertible to a string in a way that SQL understands, or null.
        /// </summary>
        private void SetGenericNullableMappingProperty<TypeOfProperty>(string columnName, string cacheName, System.Nullable<TypeOfProperty> value)
            where TypeOfProperty:struct
        {
            if (value==null)
            {
                UodbWS.ExecuteSQLNonQuery("update t_service_type_mapping set "+columnName+"=null where si_service_type_mapping_id="+(short)id, null);
            }
            else
            {
                UodbWS.ExecuteSQLNonQuery("update t_service_type_mapping set "+columnName+"='"+EscapeString(value.ToString())+"' where si_service_type_mapping_id="+(short)id, null);
            }

            SetCacheEntry(cacheName, value);
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            if (id==0)
            {
                return "Nonexistant ServiceTypeMapping (id=0)";
            }
            else
            {
                return string.Format("ServiceTypeMapping 0x{0:X}", id);
            }
        }

        //Long string containing every field of the serviceTypeMapping.  This call can be expensive, as it may make db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return string.Format("Nonexistant ServiceTypeMapping 0x{0:X}", id);
                }
                else
                {
                    return ToString();
                    //TODO:
                }
            }
        }
    };
}

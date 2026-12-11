using xonline.common.sql.webstore;
using xonline.common.config;
using Microsoft.Webstore.WstClient;

using System.Collections.Generic;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating an individual service.
    /// </summary>
    public class ServiceEditor: EditorCommon
    {
        /// <summary>
        /// Service ID.  This is the only non-cached information we store about the service.
        /// </summary>
        public uint Id
        {
            get { return id; }
        }

        private uint id=0;

        #region Create an instance of ServiceEditor

        /// <summary>
        /// Construct from an existing service id (does not guarentee that the service exists).
        /// </summary>
        public static ServiceEditor FromId(uint serviceId)
        {
            ServiceEditor priv=new ServiceEditor();
            priv.id=serviceId;
            return priv;
        }

        /// <summary>
        /// Constructs from a service id, creating the service in the db if it does not already exist.
        /// </summary>
        public static ServiceEditor CreateOrUseExistingId(uint serviceId)
        {
            ServiceEditor priv=new ServiceEditor();
            priv.id=serviceId;

            //insert the t_services entry if needed
            if (!UodbWS.DoesServiceExist(serviceId))
            {
                UodbWS.ExecuteSQLNonQuery("exec p_svc_service_create "+(int)serviceId+", 'test', 'Test"+(int)serviceId+"', 'STF Test Service "+(int)serviceId+"', 0", null);
            }

            return priv;
        }

        //constructor is not for public consumption.
        private ServiceEditor()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the service

        /// <summary>
        /// Whether the service actually exists in the db.
        /// </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=id!=0 && UodbWS.DoesServiceExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>
        /// Description of the service.
        /// </summary>
        public string Name
        {
            get
            {
                return GetGenericServiceProperty<string>("vc_description", "description");
            }

            set
            {
                SetGenericServiceProperty("vc_description", "description", value);
            }
        }

        /// <summary>
        /// Kerberos service name.
        /// </summary>
        public string KerberosServiceName
        {
            get
            {
                return GetGenericServiceProperty<string>("vc_kerb_service_name", "kerbname");
            }

            set
            {
                SetGenericServiceProperty("vc_kerb_service_name", "kerbname", value);
            }
        }

        /// <summary>
        /// Kerberos domain name.
        /// </summary>
        public string KerberosDomainName
        {
            get
            {
                return GetGenericServiceProperty<string>("vc_kerb_domain_name", "kerbdomain");
            }

            set
            {
                SetGenericServiceProperty("vc_kerb_domain_name", "kerbdomain", value);
            }
        }

        /// <summary>
        /// Whether the service is granted on a machine-only login.
        /// </summary>
        public int MachineOnly
        {
            get
            {
                return GetGenericServiceProperty<int>("i_machine_only", "machineonly");
            }

            set
            {
                SetGenericServiceProperty("i_machine_only", "machineonly", value);
            }
        }

        /// <summary>
        /// Generic implementation of returning a property from a service (or cache if able).
        /// </summary>
        private TypeOfProperty GetGenericServiceProperty<TypeOfProperty>(string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from t_services where i_service_id="+(int)id, null);
            if (ret!=null)
            {
                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_services", columnName, id.ToString());
        }

        /// <summary>
        /// Generic implementation of setting a property in a service.  The value must be convertible to a string in a way that SQL understands.
        /// </summary>
        private void SetGenericServiceProperty<TypeOfProperty>(string columnName, string cacheName, TypeOfProperty value)
        {
            UodbWS.ExecuteSQLNonQuery("update t_services set "+columnName+"='"+EscapeString(value.ToString())+"' where i_service_id="+(int)id, null);
            SetCacheEntry(cacheName, value);
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            if (id==0)
            {
                return "Nonexistant Service (id=0)";
            }
            else
            {
                return string.Format("Service 0x{0:X}", id);
            }
        }

        //Long string containing every field of the service.  This call can be expensive, as it may make db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return string.Format("Nonexistant Service 0x{0:X}", id);
                }
                else
                {
                    string ret=ToString();
                    ret+="\nName(Description)="+Name;
                    ret+="\nKerberosServiceName="+KerberosServiceName;
                    ret+="\nKerberosDomainName="+KerberosDomainName;
                    ret+="\nMachineOnly="+MachineOnly;
                    ret+="\nInstances: "+StringUtils.MakeCommaSeparatedList(GetAllInstances());
                    return ret;
                }
            }
        }

        #region Add or remove "assets" for the service

        /// <summary>
        /// Completely removes the service and all references to it from UODB.
        /// </summary>
        public void CompletelyRemoveService()
        {
            const int timeoutInS=120; //2 minutes since some of these make take an abnormal amount of time to execute
            UodbWS.ExecuteSQLNonQuery("delete from t_service_set_service where i_service_id="+(int)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_services where i_service_id="+(int)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_title_services where i_service_id="+(int)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_service_instances where i_service_id="+(int)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_services where i_service_id="+(int)id, null, timeoutInS);
        }

        /// <summary>
        /// Represents an instance of a service
        /// </summary>
        public class ServiceInstance
        {
            public uint ServiceId;
            public uint TitleId;
            public uint TitleVersion;
            public uint TitleRegion;
            public uint SiteId;
            public uint Port;
            public uint Available;

            public override string ToString()
            {
                return "ServiceId="+ServiceId+" TitleId="+TitleId+" TitleVersion="+TitleVersion+" TitleRegion="+TitleRegion+" SiteId="+SiteId+" Port="+Port+" Available="+Available;
            }
        };

        /// <summary>
        /// Retrieves all instance of the service.
        /// </summary>
        public ServiceInstance[] GetAllInstances()
        {
            List<ServiceInstance> instances=new List<ServiceInstance>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select i_title_id, i_title_version, i_title_region, i_site_id, i_port, i_service_available from t_service_instances where i_service_id="+(int)id;

                using (WstDataReader myDataReader=ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        ServiceInstance si=new ServiceInstance();
                        si.ServiceId=id;
                        si.TitleId=(uint)(int)myDataReader[0];
                        si.TitleVersion=(uint)(int)myDataReader[1];
                        si.TitleRegion=(uint)(int)myDataReader[2];
                        si.SiteId=(uint)(int)myDataReader[3];
                        si.Port=(uint)(int)myDataReader[4];
                        si.Available=(uint)(int)myDataReader[5];

                        instances.Add(si);
                    }
                }
            }

            return instances.ToArray();
        }

        /// <summary>
        /// Deletes all instances of the service
        /// </summary>
        public void RemoveAllInstances()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_service_instances where i_service_id="+(int)id, null);
        }

        /// <summary>
        /// Adds or updates an existance instance of a service.  Any of the title fields may be 0 to indicate "all".
        /// </summary>
        public void AddInstance(uint titleId, uint titleVersion, uint titleRegion, uint siteId, uint port, uint available)
        {
            UodbWS.ExecuteSQLNonQuery("exec p_svc_service_create_instance "+(int)id+", "+(int)siteId+", "+(int)titleId+", "+(int)titleVersion+", "+(int)titleRegion+", "+(int)port+", "+(int)available, null);
        }

        #endregion
    };

    // --

    /// <summary>
    /// Utility for altering or creating a service set.
    /// </summary>
    public class ServiceSetEditor: EditorCommon
    {
        /// <summary>
        /// Service set ID.  This is the only non-cached information we store about the service set.
        /// </summary>
        public ushort Id
        {
            get { return id; }
        }

        private ushort id=0;

        #region Create an instance of ServiceSetEditor

        /// <summary>
        /// Construct from an existing service set id (does not guarentee that the service set exists).
        /// </summary>
        public static ServiceSetEditor FromId(ushort serviceSetId)
        {
            ServiceSetEditor servset=new ServiceSetEditor();
            servset.id=serviceSetId;
            return servset;
        }

        /// <summary>
        /// Constructs from a service set id, creating the service set in the db if it does not already exist.
        /// </summary>
        public static ServiceSetEditor CreateOrUseExistingId(ushort serviceSetId)
        {
            ServiceSetEditor servset=new ServiceSetEditor();
            servset.id=serviceSetId;

            //insert the t_services entry if needed
            if (!UodbWS.DoesServiceSetExist(serviceSetId))
            {
                UodbWS.ExecuteSQLNonQuery("insert into t_service_set (si_service_set_id,vc_friendly_name) values ("+(short)serviceSetId+", 'Test Service Set "+serviceSetId+"')", null);
            }

            return servset;
        }

        //constructor is not for public consumption.
        private ServiceSetEditor()
        {
        }

        #endregion

        // --

        #region Lookup or alter properties of the service set

        /// <summary>
        /// Whether the service set actually exists in the db.
        /// </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=id!=0 && UodbWS.DoesServiceSetExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>
        /// Name of the service set.
        /// </summary>
        public string Name
        {
            get
            {
                if (HasCachedEntry("name"))
                {
                    return (string)cache["name"];
                }

                object ret=UodbWS.ExecuteSQLScalar("select vc_friendly_name from t_service_set where si_service_set_id="+(short)id, null);
                if (ret==null)
                {
                    throw new RowDoesNotExistException("t_service_set", "si_service_set_id", id.ToString());
                }
                string name=(string)ret;
                SetCacheEntry("name", name);
                return name;
            }

            set
            {
                UodbWS.ExecuteSQLNonQuery("update t_service_set set vc_friendly_name='"+EscapeString(value)+"' where si_service_set_id="+(short)id, null);
                SetCacheEntry("name", value);
            }
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            if (id==0)
            {
                return "Nonexistant Service Set (id=0)";
            }
            else
            {
                return string.Format("Service Set 0x{0:X}", id);
            }
        }

        //Long string containing every field of the service set.  This call can be expensive, as it may make db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return string.Format("Nonexistant Service Set 0x{0:X}", id);
                }
                else
                {
                    string ret=ToString();
                    ret+="\nName="+Name;
                    ret+="\nServices: "+StringUtils.MakeCommaSeparatedList(GetAllServices());
                    return ret;
                }
            }
        }

        #region Add or remove "assets" for the service set

        /// <summary>
        /// Returns all granted services from the set.
        /// </summary>
        public uint[] GetAllServices()
        {
            List<uint> servs=new List<uint>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select i_service_id from t_service_set_service where si_service_set_id="+(short)id;

                using (WstDataReader myDataReader=ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        servs.Add((uint)(int)myDataReader[0]);
                    }
                }
            }

            return servs.ToArray();
        }

        /// <summary>
        /// Removes all services from the set.
        /// </summary>
        public void RemoveAllServices()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_service_set_service where si_service_set_id="+(short)id, null);
        }

        /// <summary>
        /// Add a service to a set, if it does not already contain it.
        /// </summary>
        public void AddService(uint serviceId)
        {
            string query="if (0=(select count(i_service_id) from t_service_set_service where si_service_set_id="+(short)id+" and i_service_id="+(int)serviceId+")) ";
            query+="begin insert into t_service_set_service (si_service_set_id, i_service_id) values ("+(short)id+", "+(int)serviceId+") end";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        #endregion
    };
}

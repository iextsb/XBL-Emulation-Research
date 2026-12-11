using xonline.common.sql.webstore;
using xonline.common.config;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating sites directly in the database.
    /// Note that creating a site also creates the associated service keys.  TODO: make a separate service key editor.
    /// </summary>
    public class SiteEditor: EditorCommon
    {
        /// <summary> Site ID.  This is the only non-cached information we store about the site. </summary>
        public uint Id
        {
            get { return id; }
        }

        private uint id=0;

        // --
        #region Create an instance of SiteEditor

        /// <summary> Construct from an existing site id (does not guarentee that the site exists). </summary>
        public static SiteEditor FromId(uint siteId)
        {
            SiteEditor site=new SiteEditor();
            site.id=siteId;
            return site;
        }

        /// <summary> Constructs from an site id, creating the site in the db if it does not already exist. </summary>
        public static SiteEditor CreateOrUseExistingId(uint siteId)
        {
            //use existing if it already exists
            SiteEditor site=SiteEditor.FromId(siteId);
            if (site.Exists)
            {
                return site;
            }

            //create it
            string keyblob="0x132EF9B4DE63CFDB7CC2D79DD0D2C6E63E86682E6CE07B1649C70A804816E448F8C8707630D2C2B3F69A34A2DA1DD616552E9C0ED2C91B4CE7F96FF0CBBDD9D2F8EC82FF469D2C3B2E79E67D8702FBD2591CB8C74099F4BD639DDAEE1E54416271111A5F361F000ED68FF0BE3E7A02278A2F446301FC1E310565B4A12A80A1E0004ED3E1791CD4D22ABFE9883CD8FC5C3D4DDB43A49F788D647EEBD2CD7D964B36CD7C8F0970BCDDBDA5245E3B930EC910E189C1BE2C29F1269A2C29CDD00E2EDFC39BA5DD9AE00041FE47AE4568B1220892349914F482EA373CAA2996E1CDE03AAF43479CC0CEB21051B8EF29A321D133ED3D4D6E937004F2BB7DC0A7174615";
            string query="exec p_svc_site_create "+(int)siteId+", 'TestSite"+siteId+"', 'SiteTest"+siteId+"', 1800, '0.0.0.0', 1, "+keyblob+", null, 3, '"+Global.XEnv.GetEnv()+"'";
            StaticNpdb.ExecuteNonQuery(query);

            return site;
        }

        //constructor is not for public consumption.
        private SiteEditor()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the site

        /// <summary> Whether the site actually exists in the db. </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=id!=0 && (int)StaticNpdb.ExecuteScalar("select count(0) from t_sites where i_site_id="+(int)id)!=0;
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary> AuthData version used within the site. </summary>
        public int AuthDataVersion
        {
            get
            {
                return GetGenericSiteProperty<int>("i_authdata_version", "authversion");
            }

            set
            {
                SetGenericSiteProperty("i_authdata_version", "authversion", value);
            }
        }

        /// <summary> Environment the site is in. </summary>
        public string Environment
        {
            get
            {
                return GetGenericSiteProperty<string>("vc_environment", "environment");
            }

            set
            {
                SetGenericSiteProperty("vc_environment", "environment", value);
            }
        }

        /// <summary> Domain of the site? </summary>
        public string Domain
        {
            get
            {
                return GetGenericSiteProperty<string>("vc_domain", "domain");
            }

            set
            {
                SetGenericSiteProperty("vc_domain", "domain", value);
            }
        }

        /// <summary> Generic implementation of returning a property from an site (or cache if able). </summary>
        private TypeOfProperty GetGenericSiteProperty<TypeOfProperty>(string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret=StaticNpdb.ExecuteScalar("select "+columnName+" from t_sites where i_site_id="+(int)id);
            if (ret!=null)
            {
                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_sites", columnName, id.ToString());
        }

        /// <summary> Generic implementation of setting a property in an site.  The value must be convertible to a string in a way that SQL understands. </summary>
        private void SetGenericSiteProperty<TypeOfProperty>(string columnName, string cacheName, TypeOfProperty value)
        {
            StaticNpdb.ExecuteNonQuery("update t_sites set "+columnName+"='"+EscapeString(value.ToString())+"' where i_site_id="+(int)id);
            SetCacheEntry(cacheName, value);
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            if (id==0)
            {
                return "Nonexistant Site (id=0)";
            }
            else
            {
                return string.Format("Site 0x{0:X}", id);
            }
        }

        // string containing every field of the site.  This call is expensive, as it makes many db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return string.Format("Nonexistant Site 0x{0:X}", id);
                }
                else
                {
                    string ret=ToString();
                    //TODO: all fields
                    return ret;
                }
            }
        }

        #region Add or remove "assets" for the site

        //TODO: functions to remove ips and get a list of ips from t_site_virtual_interface_ips

        /// <summary> Updates or creates a new row in t_site_virtual_interface_ips.  The KDC service names are special cases: sg=sgsvc ts=sgsvc_xlsp </summary>
        public void SetVirtualInterfaceIp(string interfaceName, string ip)
        {
            string env=Environment;
            string query="if ((select count(0) from t_site_virtual_interface_ips where i_site_id="+(int)id+" and vc_virtual_interface='"+interfaceName+"' and vc_environment='"+env+"')=0)\n"+
                         "begin insert into t_site_virtual_interface_ips (vc_environment, i_site_id, vc_virtual_interface, vc_ip) values ('"+env+"', "+(int)id+", '"+interfaceName+"', '"+ip+"') end\n"+
                         "else update t_site_virtual_interface_ips set vc_ip='"+ip+"' where i_site_id="+(int)id+" and vc_virtual_interface='"+interfaceName+"' and vc_environment='"+env+"'";
            StaticNpdb.ExecuteNonQuery(query);
        }

        /// <summary> Completely removes the site and its associated service keys from NPDB. </summary>
        public void CompletelyRemoveSite()
        {
            StaticNpdb.ExecuteNonQuery("delete from t_service_keys where i_site_id="+(int)id);
            StaticNpdb.ExecuteNonQuery("delete from t_site_virtual_interface_ips where i_site_id="+(int)id);
            StaticNpdb.ExecuteNonQuery("delete from t_site_virtual_interface_overrides where i_site_id="+(int)id);
            StaticNpdb.ExecuteNonQuery("delete from t_site_regions where i_site_id="+(int)id);
            StaticNpdb.ExecuteNonQuery("delete from t_sites where i_site_id="+(int)id);
        }

        #endregion
    };
}

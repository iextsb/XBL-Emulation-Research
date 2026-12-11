using System;

using xonline.common.config;
using xonline.common.sql.webstore;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating virtual interfaces directly in the database.
    /// NOTE: Be careful using this, modifying an existing virtual interface is not to be done lightly.
    /// </summary>
    public class VirtualInterfaceEditor : EditorCommon
    {
        /// <summary>The virtual interface's name.</summary>
        /// <remarks>This is the only non-cached information we store.</remarks>
        public string Name
        {
            get;
            private set;
        }

        #region Create or remove an instance of VirtualInterfaceEditor

        /// <summary>Construct from an existing virtual interface name (does not guarantee that the virtual interface exists).</summary>
        public static VirtualInterfaceEditor FromName (string name)
        {
            return new VirtualInterfaceEditor() { Name = name };
        }

        /// <summary>
        /// Constructs from a virtual interface definition, creating the virtual interface in the database
        /// if it does not already exist or overwriting all values if it does.  KNOW WHAT YOU ARE DOING IF YOU USE THIS!
        /// </summary>
        public static VirtualInterfaceEditor CreateOrOverwrite (string name, string interfaceName, int? port, int? portEnd,
            string vDir, string webstoreApp, int? timeout, int? internetPort, int? internetPortEnd, string info1, string info2)
        {
            // check for invalid data
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException("name");
            }

            if (string.IsNullOrEmpty(interfaceName))
            {
                throw new ArgumentNullException("interfaceName");
            }

            // create sproc call string
            string sproc = @"
Exec p_config_add_virtual_interface
    @virtualInterface = {0},
    @interface = {1},
    @port = {2},
    @portEnd = {3},
    @vDir = {4},
    @webstoreApp = {5},
    @timeout = {6},
    @internetPort = {7},
    @internetPortEnd = {8},
    @info1 = {9},
    @info2 = {10},
    @overwriteExistingValue = 1
";
            sproc = string.Format(sproc,
                FormatString(name),
                FormatString(interfaceName),
                FormatNullable(port),
                FormatNullable(portEnd),
                FormatString(vDir),
                FormatString(webstoreApp),
                FormatNullable(timeout),
                FormatNullable(internetPort),
                FormatNullable(internetPortEnd),
                FormatString(info1),
                FormatString(info2));

            StaticNpdb.ExecuteNonQuery(sproc);

            return FromName(name);
        }

        /// <summary>Completely removes the virtual interface from the database.</summary>
        public void Delete ()
        {
            StaticNpdb.ExecuteNonQuery("Delete from t_site_virtual_interface_ips where vc_virtual_interface = '" + EscapedName + "'");
            StaticNpdb.ExecuteNonQuery("Delete from t_virtual_interfaces where vc_virtual_interface = '" + EscapedName + "'");
        }

        // constructor is not for public consumption.
        private VirtualInterfaceEditor ()
        {
        }

        #endregion

        #region Lookup or alter properties of the virtual interface

        /// <summary>Whether the virtual interface actually exists in the database.</summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists = !string.IsNullOrEmpty(Name) && 
                    ((int)StaticNpdb.ExecuteScalar("Select count(0) from t_virtual_interfaces where vc_virtual_interface = '" +
                    EscapedName + "'") != 0);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>Interface that the virtual interface implements.</summary>
        public string Interface
        {
            get
            {
                return GetGenericProperty<string>("vc_interface");
            }

            set
            {
                SetGenericProperty("vc_interface", value);
            }
        }

        /// <summary>Port of the virtual interface.</summary>
        public int Port
        {
            get
            {
                return GetGenericProperty<int>("i_port");
            }

            set
            {
                SetGenericProperty("i_port", value);
            }
        }

        /// <summary>End port of the virtual interface.</summary>
        public int PortEnd
        {
            get
            {
                return GetGenericProperty<int>("i_port_end");
            }

            set
            {
                SetGenericProperty("i_port_end", value);
            }
        }

        /// <summary>VDir of the virtual interface.</summary>
        public string VDir
        {
            get
            {
                return GetGenericProperty<string>("vc_vdir");
            }

            set
            {
                SetGenericProperty("vc_vdir", value);
            }
        }

        /// <summary>Webstore app of the virtual interface.</summary>
        public string WebstoreApp
        {
            get
            {
                return GetGenericProperty<string>("vc_webstore_app");
            }

            set
            {
                SetGenericProperty("vc_webstore_app", value);
            }
        }

        /// <summary>Timeout of the virtual interface.</summary>
        public int Timeout
        {
            get
            {
                return GetGenericProperty<int>("i_timeout");
            }

            set
            {
                SetGenericProperty("i_timeout", value);
            }
        }

        /// <summary>Internet port of the virtual interface.</summary>
        public int InternetPort
        {
            get
            {
                return GetGenericProperty<int>("i_internet_port");
            }

            set
            {
                SetGenericProperty("i_internet_port", value);
            }
        }

        /// <summary>End internet port of the virtual interface.</summary>
        public int InternetPortEnd
        {
            get
            {
                return GetGenericProperty<int>("i_internet_port_end");
            }

            set
            {
                SetGenericProperty("i_internet_port_end", value);
            }
        }

        /// <summary>Info1 of the virtual interface.</summary>
        public string Info1
        {
            get
            {
                return GetGenericProperty<string>("vc_info1");
            }

            set
            {
                SetGenericProperty("vc_info1", value);
            }
        }

        /// <summary>Info2 of the virtual interface.</summary>
        public string Info2
        {
            get
            {
                return GetGenericProperty<string>("vc_info2");
            }

            set
            {
                SetGenericProperty("vc_info2", value);
            }
        }

        /// <summary>Generic implementation of returning a property from a virtual interface (or cache if able).</summary>
        private TypeOfProperty GetGenericProperty<TypeOfProperty> (string columnName)
        {
            return GetGenericProperty<TypeOfProperty>(columnName, columnName);
        }

        /// <summary>Generic implementation of returning a property from a virtual interface (or cache if able).</summary>
        private TypeOfProperty GetGenericProperty<TypeOfProperty> (string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret = StaticNpdb.ExecuteScalar("Select " + columnName + " from t_virtual_interfaces where vc_virtual_interface = '" +
                    EscapedName + "'");
            if (ret != null)
            {
                TypeOfProperty val = (TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_virtual_interfaces", columnName, Name);
        }

        /// <summary>Generic implementation of setting a property of a virtual interface.  The value must be convertible to a string in a way that SQL understands.</summary>
        private void SetGenericProperty<TypeOfProperty> (string columnName, TypeOfProperty value)
        {
            SetGenericProperty<TypeOfProperty>(columnName, columnName, value);
        }

        /// <summary>Generic implementation of setting a property of a virtual interface.  The value must be convertible to a string in a way that SQL understands.</summary>
        private void SetGenericProperty<TypeOfProperty> (string columnName, string cacheName, TypeOfProperty value)
        {
            StaticNpdb.ExecuteNonQuery("Update t_virtual_interfaces set " + columnName + " = '" + EscapeString(value.ToString()) + 
                "' where vc_virtual_interface = '" + EscapedName + "'");
            SetCacheEntry(cacheName, value);
        }

        #endregion

        #region Add or remove "assets" for the virtual interface

        //TODO: functions to remove ips and get a list of ips from t_site_virtual_interface_ips

        /// <summary>Updates or creates a new row in t_site_virtual_interface_ips.</summary>
        public void SetVirtualInterfaceIp (string ip)
        {
            string sproc = @"
Exec p_config_add_site_virtual_interface_ip
    @environment = {0}, 
    @siteId = {1},
    @virtualInterface = {2},
    @ip = {3},
    @overwriteExistingValue = 1
";
            sproc = string.Format(sproc,
                FormatString(Config.Environment),
                Config.SiteId,
                FormatString(Name),
                FormatString(ip)
                );

            StaticNpdb.ExecuteNonQuery(sproc);
        }

        /// <summary>
        /// Adds or updates an xrl.
        /// </summary>
        public void AddOrUpdateXrl (string xrl, bool xrlscan, bool websg, bool livepxy, int maxUrlLength,
            int maxContentLength, int maxQueryStringLength, bool allowTextXmlType, bool dontGetSgInfo,
            bool allowNoExactMatch, bool authsg, bool blockLimitedPcAccount, string httpVerbs)
        {
            // check parameters
            if (string.IsNullOrEmpty(xrl))
            {
                throw new ArgumentNullException("xrl");
            }

            if (string.IsNullOrEmpty(httpVerbs))
            {
                throw new ArgumentNullException("httpVerbs");
            }

            #region Giant SQL statement because there is no sproc
            string sql = @"
Declare @vc_xrl nvarchar(64)
Declare @vc_virtual_interface nvarchar(64)
Declare @ti_xrlscan tinyint
Declare @ti_websg tinyint
Declare @ti_livepxy tinyint
Declare @i_max_url_length int
Declare @i_max_content_length int
Declare @i_max_query_string_length int
Declare @ti_allow_text_xml_type tinyint
Declare @ti_dont_get_sg_info tinyint
Declare @ti_allow_no_exact_match tinyint
Declare @ti_authsg tinyint
Declare @ti_block_limited_pc_account tinyint
Declare @vc_environment nvarchar(64)
Declare @vc_http_verbs nvarchar(64)

Set @vc_xrl = {0}
Set @vc_virtual_interface = {1}
Set @ti_xrlscan = {2}
Set @ti_websg = {3}
Set @ti_livepxy = {4}
Set @i_max_url_length = {5}
Set @i_max_content_length = {6}
Set @i_max_query_string_length = {7}
Set @ti_allow_text_xml_type = {8}
Set @ti_dont_get_sg_info = {9}
Set @ti_allow_no_exact_match = {10}
Set @ti_authsg = {11}
Set @ti_block_limited_pc_account = {12}
Select @vc_environment = vc_environment from t_environments where b_current = 1
Set @vc_http_verbs = {13}

IF not exists (Select null from t_xrl_virtual_interface_mappings where vc_xrl = @vc_xrl
    and vc_virtual_interface = @vc_virtual_interface and vc_environment = @vc_environment)
BEGIN
    Insert into t_xrl_virtual_interface_mappings
        (vc_xrl, vc_virtual_interface, ti_xrlscan, ti_websg, ti_livepxy, i_max_url_length,
         i_max_content_length, i_max_query_string_length, ti_allow_text_xml_type, ti_dont_get_sg_info,
         ti_allow_no_exact_match, ti_authsg, ti_block_limited_pc_account, vc_environment, vc_http_verbs)
        values
        (@vc_xrl, @vc_virtual_interface, @ti_xrlscan, @ti_websg, @ti_livepxy, @i_max_url_length,
         @i_max_content_length, @i_max_query_string_length, @ti_allow_text_xml_type, @ti_dont_get_sg_info,
         @ti_allow_no_exact_match, @ti_authsg, @ti_block_limited_pc_account, @vc_environment, @vc_http_verbs)
END ELSE BEGIN
    Update t_xrl_virtual_interface_mappings set
        ti_xrlscan = @ti_xrlscan,
        ti_websg = @ti_websg,
        ti_livepxy = @ti_livepxy,
        i_max_url_length = @i_max_url_length,
        i_max_content_length = @i_max_content_length,
        i_max_query_string_length = @i_max_query_string_length,
        ti_allow_text_xml_type = @ti_allow_text_xml_type,
        ti_dont_get_sg_info = @ti_dont_get_sg_info,
        ti_allow_no_exact_match = @ti_allow_no_exact_match,
        ti_authsg = @ti_authsg,
        ti_block_limited_pc_account = @ti_block_limited_pc_account,
        vc_http_verbs = @vc_http_verbs
    where
        vc_xrl = @vc_xrl and
        vc_virtual_interface = @vc_virtual_interface and
        vc_environment = @vc_environment
END
";
            #endregion
            sql = string.Format(sql,
                FormatString(xrl),
                FormatString(Name),
                FormatBool(xrlscan),
                FormatBool(websg),
                FormatBool(livepxy),
                maxUrlLength,
                maxContentLength,
                maxQueryStringLength,
                FormatBool(allowTextXmlType),
                FormatBool(dontGetSgInfo),
                FormatBool(allowNoExactMatch),
                FormatBool(authsg),
                FormatBool(blockLimitedPcAccount),
                FormatString(httpVerbs)
                );

            StaticNpdb.ExecuteNonQuery(sql);
        }

        /// <summary>
        /// Deletes the specified xrl from the virtual interface.
        /// </summary>
        public void DeleteXrl (string xrl)
        {
            string sql = @"
Delete from t_xrl_virtual_interface_mappings where
    vc_xrl = {0} and
    vc_virtual_interface = {1} and
    vc_environment = {2}
";
            sql = string.Format(sql,
                FormatString(xrl),
                FormatString(Name),
                FormatString(Config.Environment)
                );

            StaticNpdb.ExecuteNonQuery(sql);
        }

        #endregion

        // Short descriptive useful string that doesn't require db hits
        public override string ToString ()
        {
            return "Virtual Interface: " + (Name ?? "<null>");
        }

        // string containing every field.  This call is expensive, as it makes many db hits.
        public string FullDescription
        {
            get
            {
                throw new NotImplementedException();
            }
        }

        #region Helpers

        /// <summary>The Name, escaped.</summary>
        private string EscapedName
        {
            get
            {
                return EscapeString(Name);
            }
        }

        /// <summary>Formats a nullable type for a SQL statement.</summary>
        private static string FormatNullable<T> (Nullable<T> n) where T : struct
        {
            return (n.HasValue ? n.Value.ToString() : "null");
        }

        /// <summary>Formats a string for a SQL statement.</summary>
        private static string FormatString (string s)
        {
            return (s == null ? "null" : "'" + EscapeString(s) + "'");
        }

        /// <summary>Formats a bool for a SQL statement.</summary>
        private static string FormatBool (bool b)
        {
            return (b ? "1" : "0");
        }

        #endregion
    };
}

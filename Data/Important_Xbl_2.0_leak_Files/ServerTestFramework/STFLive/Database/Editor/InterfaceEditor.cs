using System;
using System.Collections.Generic;
using System.Linq;

using xonline.common.config;
using xonline.common.sql.webstore;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating virtual interfaces directly in the database.
    /// NOTE: Be careful using this, modifying an existing interface is not to be done lightly.
    /// </summary>
    public class InterfaceEditor : EditorCommon
    {
        /// <summary>The interface's name.</summary>
        /// <remarks>This is the only non-cached information we store.</remarks>
        public string Name
        {
            get;
            private set;
        }

        #region Create or remove an instance of InterfaceEditor

        /// <summary>Construct from an existing interface name (does not guarantee that the interface exists).</summary>
        public static InterfaceEditor FromName (string name)
        {
            return new InterfaceEditor() { Name = name };
        }

        /// <summary>
        /// Constructs from an interface definition, creating the interface in the database
        /// if it does not already exist or overwriting all values if it does.  KNOW WHAT YOU ARE DOING IF YOU USE THIS!
        /// </summary>
        public static InterfaceEditor CreateOrOverwrite (string name, string componentName, string nicRole, string protocol, int? port,
            int? portEnd, string vSite, int? vSiteId, string vDir, string dbName, string shareName, int? timeout, int? serviceId,
            string serviceName, bool needSgInfo, string xboxStateChangeNotificationUrl, string titleChangeNotificationUrl,
            string deadXboxNotificationUrl, string userRole, string info1, string info2)
        {
            // check for invalid data
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException("name");
            }

            if (string.IsNullOrEmpty(componentName))
            {
                throw new ArgumentNullException("componentName");
            }

            if (string.IsNullOrEmpty(nicRole))
            {
                throw new ArgumentNullException("nicRole");
            }

            if (string.IsNullOrEmpty(protocol))
            {
                throw new ArgumentNullException("protocol");
            }

            // create sproc call string
            string sproc = @"
Exec p_config_add_interface
    @interface = {0},
    @component = {1},
    @nicRole = {2},
    @protocol = {3},
    @port = {4},
    @portEnd = {5},
    @vSite = {6},
    @vSiteId = {7},
    @vDir = {8},
    @dbName = {9},
    @shareName = {10},
    @timeout = {11},
    @serviceId = {12},
    @serviceName = {13},
    @needSgInfo = {14},
    @xboxStateChangeNotificationUrl = {15},
    @titleChangeNotificationUrl = {16},
    @deadXboxNotificationUrl = {17},
    @userRole = {18},
    @info1 = {19},
    @info2 = {20},
    @overwriteExistingValue = 1
";
            sproc = string.Format(sproc,
                FormatString(name),
                FormatString(componentName),
                FormatString(nicRole),
                FormatString(protocol),
                FormatNullable(port),
                FormatNullable(portEnd),
                FormatString(vSite),
                FormatNullable(vSiteId),
                FormatString(vDir),
                FormatString(dbName),
                FormatString(shareName),
                FormatNullable(timeout),
                FormatNullable(serviceId),
                FormatString(serviceName),
                FormatBool(needSgInfo),
                FormatString(xboxStateChangeNotificationUrl),
                FormatString(titleChangeNotificationUrl),
                FormatString(deadXboxNotificationUrl),
                FormatString(userRole),
                FormatString(info1),
                FormatString(info2));

            StaticNpdb.ExecuteNonQuery(sproc);

            return FromName(name);
        }

        /// <summary>Completely removes the interface from the database.</summary>
        public void Delete ()
        {
            StaticNpdb.ExecuteNonQuery("Delete from t_interface_notifications where vc_interface = '" + EscapedName + "'");
            StaticNpdb.ExecuteNonQuery("Delete from t_interfaces where vc_interface = '" + EscapedName + "'");
        }

        // constructor is not for public consumption.
        private InterfaceEditor ()
        {
        }

        #endregion

        #region Lookup or alter properties of the interface

        /// <summary>Whether the interface actually exists in the database.</summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists = !string.IsNullOrEmpty(Name) && 
                    ((int)StaticNpdb.ExecuteScalar("Select count(0) from t_interfaces where vc_interface = '" +
                    EscapedName + "'") != 0);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>Component that the interface represents.</summary>
        public string Component
        {
            get
            {
                return GetGenericProperty<string>("vc_component");
            }

            set
            {
                SetGenericProperty("vc_component", value);
            }
        }

        /// <summary>Nic role of the interface.</summary>
        public string NicRole
        {
            get
            {
                return GetGenericProperty<string>("vc_nic_role");
            }

            set
            {
                SetGenericProperty("vc_nic_role", value);
            }
        }

        /// <summary>Protocol of the interface.</summary>
        public string Protocol
        {
            get
            {
                return GetGenericProperty<string>("vc_protocol");
            }

            set
            {
                SetGenericProperty("vc_protocol", value);
            }
        }

        /// <summary>Port of the interface.</summary>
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

        /// <summary>End port of the interface.</summary>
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

        /// <summary>VSite of the interface.</summary>
        public string VSite
        {
            get
            {
                return GetGenericProperty<string>("vc_vsite");
            }

            set
            {
                SetGenericProperty("vc_vsite", value);
            }
        }

        /// <summary>VSite Id of the interface.</summary>
        public int VSiteId
        {
            get
            {
                return GetGenericProperty<int>("i_vsite_id");
            }

            set
            {
                SetGenericProperty("i_vsite_id", value);
            }
        }

        /// <summary>VDir of the interface.</summary>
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

        /// <summary>Database name of the interface.</summary>
        public string DBName
        {
            get
            {
                return GetGenericProperty<string>("vc_dbname");
            }

            set
            {
                SetGenericProperty("vc_dbname", value);
            }
        }

        /// <summary>Share name of the interface.</summary>
        public string ShareName
        {
            get
            {
                return GetGenericProperty<string>("vc_sharename");
            }

            set
            {
                SetGenericProperty("vc_sharename", value);
            }
        }

        /// <summary>Timeout of the interface.</summary>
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

        /// <summary>Service id of the interface.</summary>
        public int ServiceId
        {
            get
            {
                return GetGenericProperty<int>("i_service_id");
            }

            set
            {
                SetGenericProperty("i_service_id", value);
            }
        }

        /// <summary>Service name of the interface.</summary>
        public string ServiceName
        {
            get
            {
                return GetGenericProperty<string>("vc_service_name");
            }

            set
            {
                SetGenericProperty("vc_service_name", value);
            }
        }

        /// <summary>Whether the interface needs SG info.</summary>
        public bool NeedSGInfo
        {
            get
            {
                return GetGenericProperty<bool>("b_need_sg_info");
            }

            set
            {
                SetGenericProperty("b_need_sg_info", value);
            }
        }

        /// <summary>Xbox state change notification url of the interface.</summary>
        public string XboxStateChangeNotificationUrl
        {
            get
            {
                return GetGenericProperty<string>("vc_xbox_state_change_notification_url");
            }

            set
            {
                SetGenericProperty("vc_xbox_state_change_notification_url", value);
            }
        }

        /// <summary>Title change notification url of the interface.</summary>
        public string TitleChangeNotificationUrl
        {
            get
            {
                return GetGenericProperty<string>("vc_title_change_notification_url");
            }

            set
            {
                SetGenericProperty("vc_title_change_notification_url", value);
            }
        }

        /// <summary>Dead xbox notification url of the interface.</summary>
        public string DeadXboxNotificationUrl
        {
            get
            {
                return GetGenericProperty<string>("vc_dead_xbox_notification_url");
            }

            set
            {
                SetGenericProperty("vc_dead_xbox_notification_url", value);
            }
        }

        /// <summary>User role of the interface.</summary>
        public string UserRole
        {
            get
            {
                return GetGenericProperty<string>("vc_user_role");
            }

            set
            {
                SetGenericProperty("vc_user_role", value);
            }
        }

        /// <summary>Info1 of the interface.</summary>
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

        /// <summary>Info2 of the interface.</summary>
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

        /// <summary>Generic implementation of returning a property from an interface (or cache if able).</summary>
        private TypeOfProperty GetGenericProperty<TypeOfProperty> (string columnName)
        {
            return GetGenericProperty<TypeOfProperty>(columnName, columnName);
        }

        /// <summary>Generic implementation of returning a property from an interface (or cache if able).</summary>
        private TypeOfProperty GetGenericProperty<TypeOfProperty> (string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret = StaticNpdb.ExecuteScalar("Select " + columnName + " from t_interfaces where vc_interface = '" +
                    EscapedName + "'");
            if (ret != null)
            {
                TypeOfProperty val = (TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_interfaces", columnName, Name);
        }

        /// <summary>Generic implementation of setting a property of an interface.  The value must be convertible to a string in a way that SQL understands.</summary>
        private void SetGenericProperty<TypeOfProperty> (string columnName, TypeOfProperty value)
        {
            SetGenericProperty<TypeOfProperty>(columnName, columnName, value);
        }

        /// <summary>Generic implementation of setting a property of an interface.  The value must be convertible to a string in a way that SQL understands.</summary>
        private void SetGenericProperty<TypeOfProperty> (string columnName, string cacheName, TypeOfProperty value)
        {
            StaticNpdb.ExecuteNonQuery("Update t_interfaces set " + columnName + " = '" + EscapeString(value.ToString()) + 
                "' where vc_interface = '" + EscapedName + "'");
            SetCacheEntry(cacheName, value);
        }

        #endregion

        #region Add or remove "assets" for the interface

        /// <summary>The different notification types.</summary>
        public enum NotificationType
        {
            XboxStateChange,
            TitleChange,
            DeadXbox,
            UserChange,
            SpiUpdate
        }

        /// <summary>Gets the string for the given notification type.</summary>
        public string ConvertNotificationTypeToName (NotificationType notification)
        {
            switch (notification)
            {
                case NotificationType.XboxStateChange: return "xbox_state_change_notification_url";
                case NotificationType.TitleChange: return "title_change_notification_url";
                case NotificationType.DeadXbox: return "dead_xbox_notification_url";
                case NotificationType.UserChange: return "user_change_notification_url";
                case NotificationType.SpiUpdate: return "spi_update_notification_url";
            }

            return null;
        }

        /// <summary>
        /// Sets the url for a given notification type.
        /// </summary>
        /// <param name="notification">The notification type to set.</param>
        /// <param name="url">The url; when null, removes the entry.</param>
        public void SetNotificationUrl (NotificationType notification, string url)
        {
            SetNotificationUrl(ConvertNotificationTypeToName(notification), url);
        }

        /// <summary>
        /// Sets the url for a given notification type.
        /// </summary>
        /// <param name="notification">The notification type to set.</param>
        /// <param name="url">The url; when null, removes the entry.</param>
        public void SetNotificationUrl (string notification, string url)
        {
            if (string.IsNullOrEmpty(notification))
            {
                throw new ArgumentNullException("notification");
            }

            if (url == null)
            {
                StaticNpdb.ExecuteNonQuery("Delete from t_interface_notifications where vc_interface = '" + EscapedName +
                    "' and vc_notification = '" + EscapeString(notification) + "'");
            }
            else
            {
                string sproc = @"
p_config_add_interface_notification
    @interface = {0},
    @notification = {1},
    @url = {2},
    @overwriteExistingValue = 1
";
                sproc = string.Format(sproc,
                    FormatString(Name),
                    FormatString(notification),
                    FormatString(url)
                    );

                StaticNpdb.ExecuteNonQuery(sproc);
            }
        }

        /// <summary>
        /// Gets the servers for the interface.
        /// </summary>
        public List<string> GetServerList ()
        {
            string sproc = @"
Exec p_config_get_server_list_by_interface
    @vc_environment = {0},
    @vc_interface = {1}
";
            sproc = string.Format(sproc,
                FormatString(Config.Environment),
                FormatString(Name)
                );

            return StaticNpdb.ExecuteQueryGetMultiple(sproc).Select(a => a[0]).ToList();
        }

        #endregion

        // Short descriptive useful string that doesn't require db hits
        public override string ToString ()
        {
            return "Interface: " + (Name ?? "<null>");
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
    }
}

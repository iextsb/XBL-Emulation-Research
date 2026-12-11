using System;
using System.Collections.Generic;

using xonline.common.config;
using xonline.common.sql.webstore;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating servers directly in the database.
    /// </summary>
    public class ServerEditor : EditorCommon
    {
        /// <summary>The server's name.</summary>
        /// <remarks>This is the only non-cached information we store.</remarks>
        public string Name
        {
            get;
            private set;
        }

        #region Create or remove an instance of ServerEditor

        /// <summary>Construct from an existing server name (does not guarantee that the server exists).</summary>
        public static ServerEditor FromName (string name)
        {
            return new ServerEditor() { Name = name };
        }

        // constructor is not for public consumption.
        private ServerEditor ()
        {
        }

        #endregion

        #region Lookup or alter properties of the server

        /// <summary>Whether the server actually exists in the database.</summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists = !string.IsNullOrEmpty(Name) &&
                    ((int)StaticNpdb.ExecuteScalar("Select count(0) from t_servers where vc_environment = '" + 
                    EscapeString(Config.Environment) + "' and vc_server = '" + EscapedName + "'") != 0);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>Site of the server.</summary>
        public int Site
        {
            get
            {
                return GetGenericProperty<int>("i_site_id");
            }

            set
            {
                SetGenericProperty("i_site_id", value);
            }
        }

        /// <summary>State of the server.</summary>
        public string State
        {
            get
            {
                return GetGenericProperty<string>("vc_server_state");
            }

            set
            {
                SetGenericProperty("vc_server_state", value);
            }
        }

        /// <summary>True if the server is online.</summary>
        public bool IsOnline
        {
            get { return State == "online"; }
        }

        /// <summary>Generic implementation of returning a property from a server (or cache if able).</summary>
        private TypeOfProperty GetGenericProperty<TypeOfProperty> (string columnName)
        {
            return GetGenericProperty<TypeOfProperty>(columnName, columnName);
        }

        /// <summary>Generic implementation of returning a property from a server (or cache if able).</summary>
        private TypeOfProperty GetGenericProperty<TypeOfProperty> (string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret = StaticNpdb.ExecuteScalar("Select " + columnName + " from t_servers where vc_environment = '" +
                    EscapeString(Config.Environment) + "' and vc_server = '" + EscapedName + "'");
            if (ret != null)
            {
                TypeOfProperty val = (TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_servers", columnName, Name);
        }

        /// <summary>Generic implementation of setting a property of a server.  The value must be convertible to a string in a way that SQL understands.</summary>
        private void SetGenericProperty<TypeOfProperty> (string columnName, TypeOfProperty value)
        {
            SetGenericProperty<TypeOfProperty>(columnName, columnName, value);
        }

        /// <summary>Generic implementation of setting a property of a server.  The value must be convertible to a string in a way that SQL understands.</summary>
        private void SetGenericProperty<TypeOfProperty> (string columnName, string cacheName, TypeOfProperty value)
        {
            StaticNpdb.ExecuteNonQuery("Update t_components set " + columnName + " = '" + EscapeString(value.ToString()) +
                "' where vc_environment = '" + EscapeString(Config.Environment) + "' and vc_server = '" + EscapedName + "'");
            SetCacheEntry(cacheName, value);
        }

        #endregion

        #region Add or remove "assets" for the server

        /// <summary>
        /// Gets the IP address of a given nic role for the server.
        /// </summary>
        public System.Net.IPAddress GetServiceNicIp (string nicRole)
        {
            string sproc = @"
Exec p_config_get_server_nic
    @vc_environment = {0},
    @vc_server = {1},
    @vc_nic_role = {2}
";
            sproc = string.Format(sproc,
                FormatString(Config.Environment),
                FormatString(Name),
                FormatString(nicRole)
                );

            List<string[]> results = StaticNpdb.ExecuteQueryGetMultiple(sproc);
            if (results.Count == 0)
            {
                return null;
            }

            return System.Net.IPAddress.Parse(results[0][0]);
        }

        #endregion

        // Short descriptive useful string that doesn't require db hits
        public override string ToString ()
        {
            return "Server: " + (Name ?? "<null>");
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

        #endregion
    };
}

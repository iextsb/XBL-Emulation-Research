using System;

using xonline.common.config;
using xonline.common.sql.webstore;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating components directly in the database.
    /// NOTE: Be careful using this, modifying an existing component is not to be done lightly.
    /// </summary>
    public class ComponentEditor : EditorCommon
    {
        /// <summary>The component's name.</summary>
        /// <remarks>This is the only non-cached information we store.</remarks>
        public string Name
        {
            get;
            private set;
        }

        #region Create or remove an instance of ComponentEditor

        /// <summary>Construct from an existing component name (does not guarantee that the component exists).</summary>
        public static ComponentEditor FromName (string name)
        {
            return new ComponentEditor() { Name = name };
        }

        /// <summary>
        /// Constructs from a component definition, creating the component in the database
        /// if it does not already exist or overwriting all values if it does.  KNOW WHAT YOU ARE DOING IF YOU USE THIS!
        /// </summary>
        public static ComponentEditor CreateOrOverwrite (string name, string installUnit, string executable,
            string installer, string userRole, string info1, string info2)
        {
            // check for invalid data
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException("name");
            }

            if (string.IsNullOrEmpty(installUnit))
            {
                throw new ArgumentNullException("installUnit");
            }

            // create sproc call string
            string sproc = @"
Exec p_config_add_component
    @component = {0},
    @installUnit = {1},
    @executable = {2},
    @installer = {3},
    @userRole = {4},
    @info1 = {5},
    @info2 = {6},
    @overwriteExistingValue = 1
";
            sproc = string.Format(sproc,
                FormatString(name),
                FormatString(installUnit),
                FormatString(executable),
                FormatString(installer),
                FormatString(userRole),
                FormatString(info1),
                FormatString(info2));

            StaticNpdb.ExecuteNonQuery(sproc);

            return FromName(name);
        }

        /// <summary>Completely removes the virtual interface from the database.</summary>
        public void Delete ()
        {
            StaticNpdb.ExecuteNonQuery("Delete from t_components where vc_component = '" +
                    EscapedName + "'");
        }

        // constructor is not for public consumption.
        private ComponentEditor ()
        {
        }

        #endregion

        #region Lookup or alter properties of the component

        /// <summary>Whether the component actually exists in the database.</summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists = !string.IsNullOrEmpty(Name) &&
                    ((int)StaticNpdb.ExecuteScalar("Select count(0) from t_components where vc_component = '" +
                    EscapedName + "'") != 0);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>Install unit of the component.</summary>
        public string InstallUnit
        {
            get
            {
                return GetGenericProperty<string>("vc_install_unit");
            }

            set
            {
                SetGenericProperty("vc_install_unit", value);
            }
        }

        /// <summary>Executable of the component.</summary>
        public string Executable
        {
            get
            {
                return GetGenericProperty<string>("vc_executable");
            }

            set
            {
                SetGenericProperty("vc_executable", value);
            }
        }

        /// <summary>Installer of the component.</summary>
        public string Installer
        {
            get
            {
                return GetGenericProperty<string>("vc_installer");
            }

            set
            {
                SetGenericProperty("vc_installer", value);
            }
        }

        /// <summary>User role of the component.</summary>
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

        /// <summary>Info1 of the component.</summary>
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

        /// <summary>Info2 of the component.</summary>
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

        /// <summary>Generic implementation of returning a property from a component (or cache if able).</summary>
        private TypeOfProperty GetGenericProperty<TypeOfProperty> (string columnName)
        {
            return GetGenericProperty<TypeOfProperty>(columnName, columnName);
        }

        /// <summary>Generic implementation of returning a property from a component (or cache if able).</summary>
        private TypeOfProperty GetGenericProperty<TypeOfProperty> (string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret = StaticNpdb.ExecuteScalar("Select " + columnName + " from t_components where vc_component = '" +
                    EscapedName + "'");
            if (ret != null)
            {
                TypeOfProperty val = (TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_components", columnName, Name);
        }

        /// <summary>Generic implementation of setting a property of a component.  The value must be convertible to a string in a way that SQL understands.</summary>
        private void SetGenericProperty<TypeOfProperty> (string columnName, TypeOfProperty value)
        {
            SetGenericProperty<TypeOfProperty>(columnName, columnName, value);
        }

        /// <summary>Generic implementation of setting a property of a component.  The value must be convertible to a string in a way that SQL understands.</summary>
        private void SetGenericProperty<TypeOfProperty> (string columnName, string cacheName, TypeOfProperty value)
        {
            StaticNpdb.ExecuteNonQuery("Update t_components set " + columnName + " = '" + EscapeString(value.ToString()) +
                "' where vc_component = '" + EscapedName + "'");
            SetCacheEntry(cacheName, value);
        }

        #endregion

        #region Add or remove "assets" for the component

        #endregion

        // Short descriptive useful string that doesn't require db hits
        public override string ToString ()
        {
            return "Component: " + (Name ?? "<null>");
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

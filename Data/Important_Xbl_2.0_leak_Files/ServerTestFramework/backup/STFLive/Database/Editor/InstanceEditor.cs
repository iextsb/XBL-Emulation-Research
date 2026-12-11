using System;

using xonline.common.sql.webstore;
using xonline.common.config;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating instances directly in the database.
    /// </summary>
    public class InstanceEditor : EditorCommon
    {
        /// <summary>Instance name. This is the only non-cached information we store about the site.</summary>
        public string Name
        {
            get;
            private set;
        }

        // --
        #region Create an instance of InstanceEditor

        /// <summary>Construct from an existing instance (does not guarentee that the instance exists).</summary>
        public static InstanceEditor FromName (string name)
        {
            InstanceEditor editor = new InstanceEditor();
            editor.Name = name;
            return editor;
        }

        /// <summary>Constructs from a name, creating the instance in the database if it does not already exist.</summary>
        public static InstanceEditor CreateOrUseExisting (string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException("Name must have a value.", "name");
            }

            // use existing if it already exists
            InstanceEditor editor = InstanceEditor.FromName(name);

            if (!editor.Exists)
            {
                // create it
                string query = @"
Insert into t_instances (vc_instance, vc_environment, vc_hostname) values ('{0}', '{1}', '')
";
                query = string.Format(query, EscapeString(name), EscapeString(Config.Environment));

                StaticNpdb.ExecuteNonQuery(query);
            }

            return editor;
        }

        // constructor is not for public consumption.
        private InstanceEditor ()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the instance

        /// <summary>Whether the instance actually exists in the database.</summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists = (int)StaticNpdb.ExecuteScalar("select count(0) from t_instances where vc_instance = '" +
                    EscapeString(Name) + "' and vc_environment = '" + EscapeString(Config.Environment) + "'") != 0;
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>The hostname of the instance.</summary>
        public string Hostname
        {
            get
            {
                return GetGenericSiteProperty<string>("vc_hostname");
            }

            set
            {
                SetGenericSiteProperty("vc_hostname", value);
            }
        }

        /// <summary>Generic implementation of returning a property from an instance (or cache if able).</summary>
        private TypeOfProperty GetGenericSiteProperty<TypeOfProperty> (string columnName)
        {
            return GetGenericSiteProperty<TypeOfProperty>(columnName, columnName);
        }

        /// <summary>Generic implementation of returning a property from an instance (or cache if able).</summary>
        private TypeOfProperty GetGenericSiteProperty<TypeOfProperty>(string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret = StaticNpdb.ExecuteScalar("select " + columnName + " from t_instances where vc_instance = '" +
                EscapeString(Name) + "' and vc_environment = '" + EscapeString(Config.Environment) + "'");
            if (ret != null)
            {
                TypeOfProperty val = (TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_instances", columnName, Name);
        }

        /// <summary>Generic implementation of setting a property of an instance. The value must be convertible to a string in a way that SQL understands.</summary>
        private void SetGenericSiteProperty<TypeOfProperty> (string columnName, TypeOfProperty value)
        {
            SetGenericSiteProperty<TypeOfProperty>(columnName, columnName, value);
        }

        /// <summary>Generic implementation of setting a property of an instance. The value must be convertible to a string in a way that SQL understands.</summary>
        private void SetGenericSiteProperty<TypeOfProperty>(string columnName, string cacheName, TypeOfProperty value)
        {
            StaticNpdb.ExecuteNonQuery("update t_instances set " + columnName + " = '" + EscapeString(value.ToString()) +
                "' where vc_instance = '" + EscapeString(Name) + "' and vc_environment = '" + EscapeString(Config.Environment) + "'");
            SetCacheEntry(cacheName, value);
        }

        #endregion

        // Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            if (string.IsNullOrEmpty(Name))
            {
                return "Nonexistant Instance";
            }
            else
            {
                return "Instance " + Name;
            }
        }

        // string containing every field.  This call is expensive, as it makes many db hits.
        public string FullDescription
        {
            get
            {
                throw new NotImplementedException();
            }
        }

        #region Add or remove "assets" for the instance

        /// <summary>Completely removes the instance from the database. </summary>
        public void Delete ()
        {
            StaticNpdb.ExecuteNonQuery("delete from t_instances where vc_instance = '" +
                EscapeString(Name) + "' and vc_environment = '" + EscapeString(Config.Environment) + "'");
        }

        #endregion
    };
}

using xonline.common.sql.webstore;
using xonline.common.config;
using Microsoft.Webstore.WstClient;

using System.Collections.Generic;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating a curfew.
    /// </summary>
    public class CurfewEditor: EditorCommon
    {
        /// <summary> Country ID.  This is the only non-cached information we store about the curfew. </summary>
        public byte CountryId
        {
            get { return id; }
        }

        private byte id=0;

        #region Create an instance of CountryEditor

        /// <summary> Construct from an existing country id (does not guarentee that the country or curfew exists). </summary>
        public static CurfewEditor FromId(byte countryId)
        {
            CurfewEditor ce=new CurfewEditor();
            ce.id=countryId;
            return ce;
        }

        /// <summary> Constructs from a country id, creating the curfew row if neccesary in the db if it does not already exist. </summary>
        public static CurfewEditor CreateOrUseExistingId(byte countryId)
        {
            CurfewEditor ce=new CurfewEditor();
            ce.id=countryId;

            //insert the t_countries entry if needed
            if (!UodbWS.DoesCurfewExist(countryId))
            {
                UodbWS.ExecuteSQLNonQuery("insert into t_curfew_privilege_set_restrictions (ti_country_id, si_age_limit, t_start_time_utc, si_duration_minutes, dt_change_datetime, si_privilege_set_id) values ("+(int)countryId+", 16, '14:55', 365, getutcdate(), 2000)", null);
            }

            return ce;
        }

        //constructor is not for public consumption.
        private CurfewEditor()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the country

        /// <summary> Whether the curfew actually exists in the db. </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=id!=0 && UodbWS.DoesCurfewExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary> The age under which the curfew applies. </summary>
        public short AgeLimit
        {
            get
            {
                return GetGenericCurfewProperty<short>("si_age_limit");
            }

            set
            {
                SetGenericCurfewProperty("si_age_limit", value);
            }
        }

        /// <summary> The time of day (in utc) that the curfew starts. </summary>
        public System.TimeSpan StartTime
        {
            get
            {
                return GetGenericCurfewProperty<System.TimeSpan>("t_start_time_utc");
            }

            set
            {
                SetGenericCurfewProperty("t_start_time_utc", value);
            }
        }

        /// <summary> The duration of the curfew in minutes. </summary>
        public short DurationInMinutes
        {
            get
            {
                return GetGenericCurfewProperty<short>("si_duration_minutes");
            }

            set
            {
                SetGenericCurfewProperty("si_duration_minutes", value);
            }
        }

        /// <summary> Privilege set for which privileges are revoked during the curfew. </summary>
        public short PrivilegeSetId
        {
            get
            {
                return GetGenericCurfewProperty<short>("si_privilege_set_id");
            }

            set
            {
                SetGenericCurfewProperty("si_privilege_set_id", value);
            }
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            return string.Format("Curfew 0x{0:X}", id);
        }

        //Long string containing every field of the curfew.  This call can be expensive, as it may make db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return string.Format("Nonexistant Curfew 0x{0:X}", id);
                }
                else
                {
                    return ToString()+
                        "\nAgeLimit="+AgeLimit+
                        "\nStartTime="+StartTime+
                        "\nDurationInMinutes="+DurationInMinutes+
                        "\nPrivilegeSetId="+PrivilegeSetId;
                }
            }
        }

        /// <summary> Deletes the curfew. </summary>
        public void Remove()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_curfew_privilege_set_restrictions where ti_country_id="+(int)id, null);
        }

        /// <summary> Generic implementation of returning a property from an Curfew (or cache if able). </summary>
        private TypeOfProperty GetGenericCurfewProperty<TypeOfProperty>(string columnName)
        {
            if (HasCachedEntry(columnName))
            {
                return (TypeOfProperty)cache[columnName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from t_curfew_privilege_set_restrictions where ti_country_id="+(int)id, null);
            if (ret!=null)
            {
                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(columnName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_curfew_privilege_set_restrictions", columnName, "ti_country_id="+(int)id);
        }

        /// <summary> Generic implementation of setting a property in an Voucher.  The value must be convertible to a string in a way that SQL understands. </summary>
        private void SetGenericCurfewProperty<TypeOfProperty>(string columnName, TypeOfProperty value)
        {
            UodbWS.ExecuteSQLNonQuery("update t_curfew_privilege_set_restrictions set "+columnName+"='"+EscapeString(value.ToString())+"' where ti_country_id="+(int)id, null);
            SetCacheEntry(columnName, value);
        }
    };
}

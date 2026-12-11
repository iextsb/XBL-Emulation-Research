using xonline.common.sql.webstore;
using xonline.common.config;
using Microsoft.Webstore.WstClient;

using System.Collections.Generic;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating an individual culture.
    /// </summary>
    public class CultureEditor: EditorCommon
    {
        /// <summary>
        /// Culture ID.  This is the only non-cached information we store about the culture.
        /// </summary>
        public int Id
        {
            get { return id; }
        }

        private int id=0;

        #region Create an instance of CultureEditor

        /// <summary>
        /// Construct from an existing culture id (does not guarentee that the culture exists).
        /// </summary>
        public static CultureEditor FromId(int culture)
        {
            CultureEditor ce=new CultureEditor();
            ce.id=culture;
            return ce;
        }

        /// <summary>
        /// Constructs from a culture id, creating the culture in the db if it does not already exist.
        /// </summary>
        public static CultureEditor CreateOrUseExistingId(int culture)
        {
            CultureEditor ce=new CultureEditor();
            ce.id=culture;

            //insert the t_cultures entry if needed
            if (!UodbWS.DoesCultureExist(culture))
            {
                UodbWS.ExecuteSQLNonQuery("exec p_svc_insert_culture "+(int)culture+", 1, 103, 'Test Culture "+(int)culture+"', 'TEST', 'SQL_Latin1_General_CP1_CI_AS', 1, 1, 1, "+(int)culture, null);
            }

            return ce;
        }

        //constructor is not for public consumption.
        private CultureEditor()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the culture

        /// <summary>
        /// Whether the culture actually exists in the db.
        /// </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=id!=0 && UodbWS.DoesCultureExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary> Language ID of the culture. </summary>
        public int LanguageId
        {
            get
            {
                return GetGenericCultureProperty<int>("i_language_id", "langid");
            }

            set
            {
                SetGenericCultureProperty("i_language_id", "langid", value);
            }
        }

        /// <summary> Country ID of the culture. </summary>
        public byte CountryId
        {
            get
            {
                return GetGenericCultureProperty<byte>("ti_country_id", "countryid");
            }

            set
            {
                SetGenericCultureProperty("ti_country_id", "countryid", value);
            }
        }

        /// <summary> Name of the culture. </summary>
        public string Name
        {
            get
            {
                return GetGenericCultureProperty<string>("vc_name", "name");
            }

            set
            {
                SetGenericCultureProperty("vc_name", "name", value);
            }
        }

        /// <summary> Country code of the culture. </summary>
        public string CountryCode
        {
            get
            {
                return GetGenericCultureProperty<string>("vc_code", "countrycode");
            }

            set
            {
                SetGenericCultureProperty("vc_code", "countrycode", value);
            }
        }

        /// <summary> SQL collation thing. </summary>
        public string Collation
        {
            get
            {
                return GetGenericCultureProperty<string>("vc_collation", "collation");
            }

            set
            {
                SetGenericCultureProperty("vc_collation", "collation", value);
            }
        }

        /// <summary> Whether the culture is live-supported or not. </summary>
        public byte IsLiveSupported
        {
            get
            {
                return GetGenericCultureProperty<byte>("ti_xbox_live_supported", "livesupported");
            }

            set
            {
                SetGenericCultureProperty("ti_xbox_live_supported", "livesupported", value);
            }
        }

        /// <summary> Whether the culture is xbox.com supported or not. </summary>
        public byte IsXboxComSupported
        {
            get
            {
                return GetGenericCultureProperty<byte>("ti_xbox_com_supported", "xboxcomsupported");
            }

            set
            {
                SetGenericCultureProperty("ti_xbox_com_supported", "xboxcomsupported", value);
            }
        }

        /// <summary> The Live Language ID of the culture. </summary>
        public int LiveLanguageId
        {
            get
            {
                return GetGenericCultureProperty<int>("i_live_language_id", "livelangid");
            }

            set
            {
                SetGenericCultureProperty("i_live_language_id", "livelangid", value);
            }
        }

        /// <summary> The Live Culture ID of the culture. </summary>
        public int LiveCultureId
        {
            get
            {
                return GetGenericCultureProperty<int>("i_lcid", "liveculture");
            }

            set
            {
                SetGenericCultureProperty("i_lcid", "liveculture", value);
            }
        }

        /// <summary>
        /// Generic implementation of returning a property from a culture (or cache if able).
        /// </summary>
        private TypeOfProperty GetGenericCultureProperty<TypeOfProperty>(string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from t_cultures where i_culture_id="+(int)id, null);
            if (ret!=null)
            {
                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_cultures", columnName, id.ToString());
        }

        /// <summary>
        /// Generic implementation of setting a property in a culture.  The value must be convertible to a string in a way that SQL understands.
        /// </summary>
        private void SetGenericCultureProperty<TypeOfProperty>(string columnName, string cacheName, TypeOfProperty value)
        {
            UodbWS.ExecuteSQLNonQuery("update t_cultures set "+columnName+"='"+EscapeString(value.ToString())+"' where i_culture_id="+(int)id, null);
            SetCacheEntry(cacheName, value);
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            if (id==0)
            {
                return "Nonexistant Culture (id=0)";
            }
            else
            {
                return string.Format("Culture 0x{0:X}", id);
            }
        }

        //Long string containing every field of the culture.  This call can be expensive, as it may make db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return string.Format("Nonexistant Culture 0x{0:X}", id);
                }
                else
                {
                    string ret=ToString();
                    ret+="\nName="+Name;
                    ret+="\nLanguageId="+LanguageId;
                    ret+="\nCountryId="+CountryId;
                    ret+="\nCountryCode="+CountryCode;
                    ret+="\nCollation="+Collation;
                    ret+="\nIsLiveSupported="+IsLiveSupported;
                    ret+="\nIsXboxComSupported="+IsXboxComSupported;
                    ret+="\nLiveLanguageId="+LiveLanguageId;
                    ret+="\nLiveCultureId="+LiveCultureId;
                    return ret;
                }
            }
        }
    };
}

using xonline.common.sql.webstore;
using xonline.common.config;
using Microsoft.Webstore.WstClient;

using System.Collections.Generic;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating an individual country.
    /// </summary>
    public class CountryEditor: EditorCommon
    {
        /// <summary>
        /// Country ID.  This is the only non-cached information we store about the country.
        /// </summary>
        public byte Id
        {
            get { return id; }
        }

        private byte id=0;

        #region Create an instance of CountryEditor

        /// <summary>
        /// Construct from an existing country id (does not guarentee that the country exists).
        /// </summary>
        public static CountryEditor FromId(byte countryId)
        {
            CountryEditor priv=new CountryEditor();
            priv.id=countryId;
            return priv;
        }

        /// <summary>
        /// Constructs from a country id, creating the country in the db if it does not already exist.
        /// </summary>
        public static CountryEditor CreateOrUseExistingId(byte countryId)
        {
            CountryEditor priv=new CountryEditor();
            priv.id=countryId;

            //insert the t_countries entry if needed
            if (!UodbWS.DoesCountryExist(countryId))
            {
                UodbWS.ExecuteSQLNonQuery("insert into t_countries (ti_country_id,vc_name,vc_friendly_name,ti_min_user_age,ti_min_billing_age,f_allow_direct_debit,f_require_cc_for_age) values ("+(int)countryId+", 'TC"+countryId+"', 'Test Country "+countryId+"', 10, 10, 1, 0)", null);
            }

            return priv;
        }

        //constructor is not for public consumption.
        private CountryEditor()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the country

        /// <summary>
        /// Whether the country actually exists in the db.
        /// </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=id!=0 && UodbWS.DoesCountryExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>
        /// Abbreviation of the country.
        /// </summary>
        public string Name
        {
            get
            {
                if (HasCachedEntry("name"))
                {
                    return (string)cache["name"];
                }

                object ret=UodbWS.ExecuteSQLScalar("select vc_name from t_countries where ti_country_id="+(int)id, null);
                if (ret==null)
                {
                    throw new RowDoesNotExistException("t_countries", "ti_country_id", id.ToString());
                }
                string name=(string)ret;
                SetCacheEntry("name", name);
                return name;
            }

            set
            {
                UodbWS.ExecuteSQLNonQuery("update t_countries set vc_name='"+EscapeString(value)+"' where ti_country_id="+id, null);
                SetCacheEntry("name", value);
            }
        }

        /// <summary>
        /// Actual name of the country.
        /// </summary>
        public string FriendlyName
        {
            get
            {
                if (HasCachedEntry("friendlyname"))
                {
                    return (string)cache["friendlyname"];
                }

                object ret=UodbWS.ExecuteSQLScalar("select vc_friendly_name from t_countries where ti_country_id="+(int)id, null);
                if (ret==null)
                {
                    throw new RowDoesNotExistException("t_countries", "ti_country_id", id.ToString());
                }
                string name=(string)ret;
                SetCacheEntry("friendlyname", name);
                return name;
            }

            set
            {
                UodbWS.ExecuteSQLNonQuery("update t_countries set vc_friendly_name='"+EscapeString(value)+"' where ti_country_id="+id, null);
                SetCacheEntry("friendlyname", value);
            }
        }

        //TODO: the other fields...

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            if (id==0)
            {
                return "Nonexistant Country (id=0)";
            }
            else
            {
                return string.Format("Country 0x{0:X}", id);
            }
        }

        //Long string containing every field of the country.  This call can be expensive, as it may make db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return string.Format("Nonexistant Country 0x{0:X}", id);
                }
                else
                {
                    return ToString()+
                        "\nName="+Name+
                        "\nFriendlyName="+FriendlyName;
                }
            }
        }
    };

    // --

    /// <summary>
    /// Utility for altering or creating a country set.
    /// </summary>
    public class CountrySetEditor: EditorCommon
    {
        /// <summary>
        /// Privelege set ID.  This is the only non-cached information we store about the country set.
        /// </summary>
        public ushort Id
        {
            get { return id; }
        }

        private ushort id=0;

        #region Create an instance of CountrySetEditor

        /// <summary>
        /// Construct from an existing country set id (does not guarentee that the country set exists).
        /// </summary>
        public static CountrySetEditor FromId(ushort countrySetId)
        {
            CountrySetEditor conset=new CountrySetEditor();
            conset.id=countrySetId;
            return conset;
        }

        /// <summary>
        /// Constructs from a country set id, creating the country set in the db if it does not already exist.
        /// </summary>
        public static CountrySetEditor CreateOrUseExistingId(ushort countrySetId)
        {
            CountrySetEditor conset=new CountrySetEditor();
            conset.id=countrySetId;

            //insert the t_countries entry if needed
            if (!UodbWS.DoesCountrySetExist(countrySetId))
            {
                UodbWS.ExecuteSQLNonQuery("insert into t_country_set (si_country_set_id,vc_friendly_name) values ("+(short)countrySetId+", 'Test Country Set "+countrySetId+"')", null);
            }

            return conset;
        }

        //constructor is not for public consumption.
        private CountrySetEditor()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the country set

        /// <summary>
        /// Whether the country set actually exists in the db.
        /// </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=id!=0 && UodbWS.DoesCountrySetExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>
        /// Name of the country set.
        /// </summary>
        public string Name
        {
            get
            {
                if (HasCachedEntry("name"))
                {
                    return (string)cache["name"];
                }

                object ret=UodbWS.ExecuteSQLScalar("select vc_friendly_name from t_country_set where si_country_set_id="+(short)id, null);
                if (ret==null)
                {
                    throw new RowDoesNotExistException("t_country_set", "si_country_set_id", id.ToString());
                }
                string name=(string)ret;
                SetCacheEntry("name", name);
                return name;
            }

            set
            {
                UodbWS.ExecuteSQLNonQuery("update t_country_set set vc_friendly_name="+EscapeString(value)+" where si_country_set_id="+(short)id, null);
                SetCacheEntry("name", value);
            }
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            if (id==0)
            {
                return "Nonexistant Country Set (id=0)";
            }
            else
            {
                return string.Format("Country Set 0x{0:X}", id);
            }
        }

        //Long string containing every field of the country set.  This call can be expensive, as it may make db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return string.Format("Nonexistant Country Set 0x{0:X}", id);
                }
                else
                {
                    string ret=ToString();
                    ret+="\nName="+Name;
                    ret+="\nCountries: "+StringUtils.MakeCommaSeparatedList(GetAllCountries());
                    return ret;
                }
            }
        }

        #region Add or remove "assets" for the country set

        /// <summary>
        /// Returns all granted countries from the set.
        /// </summary>
        public byte[] GetAllCountries()
        {
            List<byte> cons=new List<byte>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select ti_country_id from t_country_set_country where si_country_set_id="+(short)id+" and ti_is_grant=1";

                using (WstDataReader myDataReader=ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        cons.Add((byte)myDataReader[0]);
                    }
                }
            }

            return cons.ToArray();
        }

        /// <summary>
        /// Removes all countries from the set.
        /// </summary>
        public void RemoveAllCountries()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_country_set_country where si_country_set_id="+(short)id, null);
        }

        /// <summary>
        /// Add a country to a set, if it does not already contain it.
        /// </summary>
        public void AddCountry(byte countryId)
        {
            string query="if (0=(select count(ti_country_id) from t_country_set_country where si_country_set_id="+(short)id+" and ti_country_id="+(int)countryId+")) ";
            query+="begin insert into t_country_set_country (si_country_set_id, ti_country_id) values ("+(short)id+", "+(int)countryId+") end";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        #endregion
    };
}

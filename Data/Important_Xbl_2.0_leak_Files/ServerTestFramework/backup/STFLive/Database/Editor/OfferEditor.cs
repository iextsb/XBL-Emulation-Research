using xonline.common.sql.webstore;
using xonline.common.config;
using Microsoft.Webstore.WstClient;

using System.Collections.Generic;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
    /// <summary>
    /// Utility for altering or creating offers directly in the database.
    /// </summary>
    public class OfferEditor: EditorCommon
    {
        /// <summary>
        /// Offer ID.  This is the only non-cached information we store about the offer.
        /// </summary>
        public ulong Id
        {
            get { return id; }
        }

        private ulong id=0;

        // --
        #region Create an instance of OfferEditor

        /// <summary>
        /// Construct from an existing offer id (does not guarentee that the offer exists).
        /// </summary>
        public static OfferEditor FromId(ulong offerId)
        {
            OfferEditor offer=new OfferEditor();
            offer.id=offerId;
            return offer;
        }

        /// <summary>
        /// Constructs from an offer id, creating the offer in the db if it does not already exist.
        /// </summary>
        public static OfferEditor CreateOrUseExistingId(ulong offerId)
        {
            string offerHex=string.Format("0x{0:X8}",offerId);

            OfferEditor offer=new OfferEditor();
            offer.id=offerId;

            if (!UodbWS.DoesOfferExist(offerId))
            {
                UodbWS.ExecuteSQLNonQuery("insert into t_offers (bi_offer_id,ti_console_type_id,dt_start_date,dt_end_date,i_offer_type_id,i_offer_frequency_id,b_cancelable,i_ESRB_id,"+
                    "i_bitfilter,i_install_size,i_package_size,vb_sym_key,i_policy_flags,vc_billing_svc_component_id,vc_friendly_name,si_global_offer_details,vb_public_key,dt_Change_datetime) "+
                    "values ("+(long)offerId+", 2, '1982-06-26', '4999-01-01', 512, 0, 0, 4,"+
                    "1, 0, 0, 0x0, 4, '', 'STF Test "+offerHex+"', 0, 0x0, getutcdate())", null);
            }

            return offer;
        }

        /// <summary>
        /// Creates a new offer id with a random id.
        /// </summary>
        public static OfferEditor CreateNew()
        {
            ulong offerId;
            do
            {
                offerId=ServerTestFramework.Core.Utilities.RandomEx.GlobalRandGen.NextUlong();
            } while (UodbWS.DoesOfferExist(offerId));

            return CreateOrUseExistingId(offerId);
        }

        //constructor is not for public consumption.
        private OfferEditor()
        {
        }

        #endregion

        // --
        #region Lookup or alter properties of the offer

        /// <summary>
        /// Whether the offer actually exists in the db.
        /// </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=id!=0 && UodbWS.DoesOfferExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary>
        /// Console Type for the offer.
        /// </summary>
        public byte ConsoleType
        {
            get
            {
                return GetGenericOfferProperty<byte>("ti_console_type_id", "consoletype");
            }

            set
            {
                SetGenericOfferProperty("ti_console_type_id", "consoletype", value);
            }
        }

        /// <summary>
        /// Start Date.
        /// </summary>
        public System.DateTime StartDate
        {
            get
            {
                return GetGenericOfferProperty<System.DateTime>("dt_start_date", "startdate");
            }

            set
            {
                SetGenericOfferProperty("dt_start_date", "startdate", value);
            }
        }

        /// <summary>
        /// End Date.
        /// </summary>
        public System.DateTime EndDate
        {
            get
            {
                return GetGenericOfferProperty<System.DateTime>("dt_end_date", "enddate");
            }

            set
            {
                SetGenericOfferProperty("dt_end_date", "enddate", value);
            }
        }

        /// <summary>
        /// Type of offer.
        /// </summary>
        public int OfferType
        {
            get
            {
                return GetGenericOfferProperty<int>("i_offer_type_id", "offertype");
            }

            set
            {
                SetGenericOfferProperty("i_offer_type_id", "offertype", value);
            }
        }

        /// <summary>
        /// Frequency id of the offer.
        /// </summary>
        public int FrequencyId
        {
            get
            {
                return GetGenericOfferProperty<int>("i_offer_frequency_id", "freqid");
            }

            set
            {
                SetGenericOfferProperty("i_offer_frequency_id", "freqid", value);
            }
        }

        /// <summary>
        /// Whether the offer can be canceled.
        /// </summary>
        public byte Cancelable
        {
            get
            {
                return GetGenericOfferProperty<byte>("b_cancelable", "cancelable");
            }

            set
            {
                SetGenericOfferProperty("b_cancelable", "cancelable", value);
            }
        }

        /// <summary>
        /// ESRB rating for the offer.
        /// </summary>
        public int ESRBRating
        {
            get
            {
                return GetGenericOfferProperty<int>("i_ESRB_id", "esrb");
            }

            set
            {
                SetGenericOfferProperty("i_ESRB_id", "esrb", value);
            }
        }

        /// <summary>
        /// ???
        /// </summary>
        public int BitFilter
        {
            get
            {
                return GetGenericOfferProperty<int>("i_bitfilter", "bitfilter");
            }

            set
            {
                SetGenericOfferProperty("i_bitfilter", "bitfilter", value);
            }
        }

        /// <summary>
        /// Policies for the offer.
        /// </summary>
        public int PolicyFlags
        {
            get
            {
                return GetGenericOfferProperty<int>("i_policy_flags", "policyflags");
            }

            set
            {
                SetGenericOfferProperty("i_policy_flags", "policyflags", value);
            }
        }

        /// <summary>
        /// Friendly name of the offer.
        /// </summary>
        public string Name
        {
            get
            {
                return GetGenericOfferProperty<string>("vc_friendly_name", "friendlyname");
            }

            set
            {
                SetGenericOfferProperty("vc_friendly_name", "friendlyname", value);
            }
        }

        /// <summary>
        /// Offer details...?
        /// </summary>
        public ushort GlobalOfferDetails
        {
            get
            {
                return GetGenericOfferProperty<ushort>("si_global_offer_details", "globalofferdetails");
            }

            set
            {
                SetGenericOfferProperty("si_global_offer_details", "globalofferdetails", value);
            }
        }

        /// <summary>
        /// Generic implementation of returning a property from an offer (or cache if able).
        /// </summary>
        private TypeOfProperty GetGenericOfferProperty<TypeOfProperty>(string columnName, string cacheName)
        {
            if (HasCachedEntry(cacheName))
            {
                return (TypeOfProperty)cache[cacheName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from t_offers where bi_offer_id="+(long)id, null);
            if (ret!=null)
            {
                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(cacheName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_offers", columnName, id.ToString());
        }

        /// <summary>
        /// Generic implementation of setting a property in an offer.  The value must be convertible to a string in a way that SQL understands.
        /// </summary>
        private void SetGenericOfferProperty<TypeOfProperty>(string columnName, string cacheName, TypeOfProperty value)
        {
            UodbWS.ExecuteSQLNonQuery("update t_offers set "+columnName+"='"+EscapeString(value.ToString())+"' where bi_offer_id="+(long)id, null);
            SetCacheEntry(cacheName, value);
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            if (id==0)
            {
                return "Nonexistant Offer (id=0)";
            }
            else
            {
                return string.Format("Offer 0x{0:X}", id);
            }
        }

        //Long string containing every field of the offer.  This call is expensive, as it makes many db hits.
        public string FullDescription
        {
            get
            {
                if (!Exists)
                {
                    return string.Format("Nonexistant Offer 0x{0:X}", id);
                }
                else
                {
                    string ret=ToString();
                    ret+="\nName="+Name;
                    ret+="\nConsoleType="+ConsoleType;
                    ret+="\nStartDate="+StartDate;
                    ret+="\nEndDate="+EndDate;
                    ret+="\nOfferType="+OfferType;
                    ret+="\nFrequencyId="+FrequencyId;
                    ret+="\nCancelable="+Cancelable;
                    ret+="\nESRBRating="+ESRBRating;
                    ret+="\nBitFilter="+BitFilter;
                    ret+="\nPolicyFlags="+PolicyFlags;
                    ret+="\nServices: "+StringUtils.MakeCommaSeparatedList(GetAllServices());
                    ret+="\nGranted Privileges: "+StringUtils.MakeCommaSeparatedList(GetAllPrivileges());
                    ret+="\nRestricted Privileges: "+StringUtils.MakeCommaSeparatedList(GetAllPrivilegeRestrictions());
                    return ret;
                }
            }
        }

        // --
        #region Add or remove "assets" for the offer
        //note that services and such are only granted if the offer has a subscrption created for it

        /// <summary>
        /// Completely removes an offer and all references to it from UODB.
        /// </summary>
        public void CompletelyRemoveOffer()
        {
            RemoveSubscriptions();
            const int timeoutInS=120; //2 minutes since some of these make take an abnormal amount of time to execute
            UodbWS.ExecuteSQLNonQuery("delete from t_subscriptions where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_user_licenses where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_consumables where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_content_details where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_culture_details where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_description_details where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_descriptions where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_durations where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_locations where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_privilege_restrictions where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_privileges where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_regions where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_relations where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_reward_details where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_scs_item_details where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_services where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_subscription_rewards where bi_offer_id="+(long)id, null, timeoutInS);
            UodbWS.ExecuteSQLNonQuery("delete from t_offers where bi_offer_id="+(long)id, null, timeoutInS);
        }

        /// <summary>
        /// Removes all subscription entries for the offer.
        /// </summary>
        public void RemoveSubscriptions()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_subscription_info where bi_offer_id="+(long)id, null);
        }

        /// <summary>
        /// Creates an entry for the offer as a subscription.
        /// </summary>
        public void AddSubscription(ushort subscriptionType, uint tierID, byte isBase)
        {
            string query="if (0=(select count(bi_offer_id) from t_subscription_info where bi_offer_id="+(long)id+" and si_subscription_type="+(short)subscriptionType+" and i_tier_id="+(int)tierID+")) ";
            query+="begin insert into t_subscription_info (bi_offer_id, si_subscription_type, i_tier_id, ti_is_base) values ("+(long)id+", "+(short)subscriptionType+", "+(int)tierID+", "+(int)isBase+") end";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        /// <summary>
        /// Creates a nice default entry for the offer as an xbox live subscription not related to tier.
        /// </summary>
        public void AddSubscription()
        {
            AddSubscription(1, 0, 0);
        }

        /// <summary>
        /// Returns a list of all services that the offer grants.
        /// </summary>
        public uint[] GetAllServices()
        {
            List<uint> servs=new List<uint>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select i_service_id from t_offer_services where bi_offer_id="+(long)id;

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
        /// Removes all services from an offer.
        /// </summary>
        public void RemoveAllServices()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_services where bi_offer_id="+(long)id, null);
        }

        /// <summary>
        /// Adds a service to the offer, if it does not already exist.
        /// </summary>
        public void AddService(uint serviceId)
        {
            string query="if (0=(select count(i_service_id) from t_offer_services where bi_offer_id="+(long)id+" and i_service_id="+(int)serviceId+")) ";
            query+="begin insert into t_offer_services (bi_offer_id, i_service_id) values ("+(long)id+", "+(int)serviceId+") end";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        /// <summary>
        /// Returns a list of all privileges that the offer grants.
        /// </summary>
        public byte[] GetAllPrivileges()
        {
            List<byte> privs=new List<byte>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select ti_privilege_id from t_offer_privileges where bi_offer_id="+(long)id;

                using (WstDataReader myDataReader=ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        privs.Add((byte)myDataReader[0]);
                    }
                }
            }

            return privs.ToArray();
        }

        /// <summary>
        /// Removes all granted privileges from an offer.
        /// </summary>
        public void RemoveAllPrivileges()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_privileges where bi_offer_id="+(long)id, null);
        }

        /// <summary>
        /// Adds a granted privilege to the offer, if it does not already exist.
        /// </summary>
        public void AddPrivilege(byte privilegeId)
        {
            string query="if (0=(select count(ti_privilege_id) from t_offer_privileges where bi_offer_id="+(long)id+" and ti_privilege_id="+(int)privilegeId+")) ";
            query+="begin insert into t_offer_privileges (bi_offer_id, ti_privilege_id) values ("+(long)id+", "+(int)privilegeId+") end";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        /// <summary>
        /// Returns a list of all privileges that the offer restricts.
        /// </summary>
        public byte[] GetAllPrivilegeRestrictions()
        {
            List<byte> privs=new List<byte>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select ti_privilege_id from t_offer_privilege_restrictions where bi_offer_id="+(long)id;

                using (WstDataReader myDataReader=ws.Execute())
                {
                    while (myDataReader.Read())
                    {
                        privs.Add((byte)myDataReader[0]);
                    }
                }
            }

            return privs.ToArray();
        }

        /// <summary>
        /// Removes all restricted privileges from an offer.
        /// </summary>
        public void RemoveAllPrivilegeRestrictions()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_offer_privilege_restrictions where bi_offer_id="+(long)id, null);
        }

        /// <summary>
        /// Adds a restricted privilege to the offer, if it does not already exist.
        /// </summary>
        public void AddPrivilegeRestriction(byte privilegeId)
        {
            string query="if (0=(select count(ti_privilege_id) from t_offer_privilege_restrictions where bi_offer_id="+(long)id+" and ti_privilege_id="+(int)privilegeId+")) ";
            query+="begin insert into t_offer_privilege_restrictions (bi_offer_id, ti_privilege_id) values ("+(long)id+", "+(int)privilegeId+") end";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        #endregion
    };
}

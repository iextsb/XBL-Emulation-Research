using System;
using System.Collections.Generic;

using xonline.common.sql.webstore;
using xonline.common.config;
using Microsoft.Webstore.WstClient;

using ServerTestFramework.Utilities;

namespace ServerTestFramework.Database
{
    /// <summary> Utility for altering or creating subscription families. </summary>
    public class SubscriptionFamilyEditor: EditorCommon
    {
        /// <summary> Subscription Family ID.  This is the only non-cached information we store about the subscription family. </summary>
        public System.Guid Id
        {
            get { return id; }
        }

        private System.Guid id;

        #region Create an instance of SubscriptionFamilyEditor

        /// <summary> Get all families. </summary>
        public static IEnumerable<SubscriptionFamilyEditor> GetAllFamilies()
        {
            return UodbWS.ExecuteOnAllPartitions("SELECT guid_subscription_family FROM t_subscription_family", delegate(WstDataReader reader) { return FromId((Guid)reader["guid_subscription_family"]); });
        }

        /// <summary> Construct from a guid (does not guarentee that the family exists). </summary>
        public static SubscriptionFamilyEditor FromId(System.Guid existingId)
        {
            SubscriptionFamilyEditor sfe=new SubscriptionFamilyEditor();
            sfe.id=existingId;
            return sfe;
        }

        /// <summary> Constructs from a guid, creating the subscription family in the db if it does not already exist.  The default is to create a game subscription family and nothing special configured for it. </summary>
        public static SubscriptionFamilyEditor CreateOrUseExistingId(System.Guid existingId)
        {
            SubscriptionFamilyEditor sfe=new SubscriptionFamilyEditor();
            sfe.id=existingId;

            //only add the entry if needed
            if (!UodbWS.DoesSubscriptionFamilyExist(existingId))
            {
                //unfortunately we need a real service-privilege set to use
                ServicePrivilegeSetEditor dummySPSE=ServicePrivilegeSetEditor.FromId(0xfeff);
                if (!dummySPSE.Exists)
                {
                    dummySPSE=ServicePrivilegeSetEditor.CreateOrUseExistingId(0xfeff);
                    dummySPSE.Name="Test Empty set";
                }

                //
                System.Data.DataTable dataTable=new System.Data.DataTable("titleIds");
                dataTable.Columns.Add(new System.Data.DataColumn("i_title_id", typeof(int)));

                using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
                {
                    for (int p=0; p<ws.PhysicalPartitions; ++p)
                    {
                        ws.ClearParameters();
                        ws.PartitionType=WstPartitionType.Physical;
                        ws.PhysicalPartition=p;
                        ws.StoredProc="dbo.p_subscription_family_configure";

                        ws.AddParameter(ParamType.RETVAL, "@ret", 0);
                        ws.AddParameter("@guid_subscription_family", existingId);
                        ws.AddParameter("@vc_friendly_name", "TestFamily "+existingId);
                        ws.AddParameter("@ti_service_type", 1); //Xbox Live
                        ws.AddParameter("@si_subscription_type", 3); //game
                        ws.AddParameter("@i_tier_id", 0);
                        ws.Parameters.AddWithValue("@title_id_list", dataTable); //empty table
                        ws.AddParameter("@si_service_privilege_set_id", dummySPSE.Id);

                        ws.Command.CommandTimeout=30;
                        ws.ExecuteNonQuery();

                        uint hr=(uint)ws.GetIntParameter("@ret");
                        if (hr!=0)
                        {
                            throw new System.Exception(ws.GetCallSignature()+" failed with hr=0x"+hr.ToString("X")+" on partition "+p);
                        }
                    }
                }
            }

            return sfe;
        }

        /// <summary> Creates a new subscription family. </summary>
        public static SubscriptionFamilyEditor CreateNew()
        {
            return CreateOrUseExistingId(System.Guid.NewGuid());
        }

        //constructor is not for public consumption.
        private SubscriptionFamilyEditor()
        {
        }

        #endregion

        // --

        #region Lookup or alter properties of the subscription family

        /// <summary> Whether the beta group actually exists in the db. </summary>
        public override bool Exists
        {
            get
            {
                if (HasCachedEntry("exists"))
                {
                    return (bool)cache["exists"];
                }

                bool exists=UodbWS.DoesSubscriptionFamilyExist(id);
                SetCacheEntry("exists", exists);
                return exists;
            }
        }

        /// <summary> Name of the subscription family. </summary>
        public string Name
        {
            get
            {
                return GetGenericProperty<string>("vc_friendly_name");
            }

            set
            {
                SetGenericProperty("vc_friendly_name", value);
            }
        }

        /// <summary> Service type the subscription family is for. </summary>
        public byte ServiceType
        {
            get
            {
                return GetGenericProperty<byte>("ti_service_type");
            }

            set
            {
                SetGenericProperty("ti_service_type", value);
            }
        }

        /// <summary> Subscription type the subscription family is for. </summary>
        public short SubscriptionType
        {
            get
            {
                return GetGenericProperty<short>("si_subscription_type");
            }

            set
            {
                SetGenericProperty("si_subscription_type", value);
            }
        }

        /// <summary> Tier ID the subscription family is for.  Only applicable to base subscription types. </summary>
        public int TierId
        {
            get
            {
                return GetGenericProperty<int>("i_tier_id");
            }

            set
            {
                SetGenericProperty("i_tier_id", value);
            }
        }

        /// <summary> Service-Privilege set id (t_service_privilege_set) granted by this subscription family. </summary>
        public short ServicePrivilegeSet
        {
            get
            {
                return GetGenericProperty<short>("si_service_privilege_set_id");
            }

            set
            {
                SetGenericProperty("si_service_privilege_set_id", value);
            }
        }

        /// <summary> Generic implementation of returning a property from a table based on guid (or cache if able). </summary>
        private TypeOfProperty GetGenericProperty<TypeOfProperty>(string columnName)
        {
            if (HasCachedEntry(columnName))
            {
                return (TypeOfProperty)cache[columnName];
            }

            object ret=UodbWS.ExecuteSQLScalar("select "+columnName+" from t_subscription_family where guid_subscription_family='"+id+"'", null);
            if (ret!=null)
            {
                TypeOfProperty val=(TypeOfProperty)System.Convert.ChangeType(ret, typeof(TypeOfProperty));
                SetCacheEntry(columnName, val);
                return val;
            }

            throw new RowDoesNotExistException("t_subscription_family", columnName, id.ToString());
        }

        /// <summary> Generic implementation of setting a property in a table based on guid.  The value must be convertible to a string in a way that SQL understands. </summary>
        private void SetGenericProperty<TypeOfProperty>(string columnName, TypeOfProperty value)
        {
            UodbWS.ExecuteSQLNonQuery("update t_subscription_family set "+columnName+"='"+EscapeString(value.ToString())+"' where guid_subscription_family='"+id+"'", null);
            SetCacheEntry(columnName, value);
        }

        #endregion

        //Short descriptive useful string that doesn't require db hits
        public override string ToString()
        {
            return "Subscription Family "+id;
        }

        #region Add or remove "assets" for the subscription family

        /// <summary> Retrieves a list of titles to which the subscription family applies.  Only applicable to game subscription types. </summary>
        public uint[] GetTitleIds()
        {
            List<uint> titles=new List<uint>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select i_title_id from t_subscription_family_title where guid_subscription_family='"+id+"'";

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        titles.Add((uint)(int)reader[0]);
                    }
                }
            }

            return titles.ToArray();
        }

        /// <summary> Removes all titles from the list to which the subscription family applies.  Only applicable to game subscription types. </summary>
        public void RemoveAllTitleIds()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_subscription_family_title where guid_subscription_family='"+id+"'", null);
        }

        /// <summary> Adds a title to which the subscription family applies if it is not already there.  Only applicable to game subscription types. </summary>
        public void AddTitleId(uint titleId)
        {
            string query="if (0=(select count(i_title_id) from t_subscription_family_title where guid_subscription_family='"+id+"' and i_title_id="+(int)titleId+")) ";
            query+="begin insert into t_subscription_family_title (guid_subscription_family, i_title_id) values ('"+id+"', "+(int)titleId+") end";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        #endregion
    };


    // ----


    /// <summary> Utility for associating subscription families with offer instance guids. </summary>
    public class OfferInstanceSubscriptionFamilyMappingEditor
    {
        /// <summary> Offer instance guid.  This is the only non-cached information we store about the offer instance guid. </summary>
        public System.Guid Id
        {
            get { return id; }
        }

        private System.Guid id;

        /// <summary> Construct from a guid (does not guarentee that the offer instance exists). </summary>
        public static OfferInstanceSubscriptionFamilyMappingEditor FromId(System.Guid offerInstanceId)
        {
            OfferInstanceSubscriptionFamilyMappingEditor eisfme=new OfferInstanceSubscriptionFamilyMappingEditor();
            eisfme.id=offerInstanceId;
            return eisfme;
        }

        //constructor is not for public consumption.
        private OfferInstanceSubscriptionFamilyMappingEditor()
        {
        }

        #region Add or remove subscription families for the offer instance

        /// <summary> Retrieves a list of subscription families mapped to this offer instance. </summary>
        public System.Guid[] GetSubscriptionFamilies()
        {
            List<System.Guid> sf=new List<System.Guid>();

            using (WSClient ws=new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.PartitionType=WstPartitionType.Logical;
                ws.Partition=WstCommand.AnyPartition;
                ws.CommandSql="select guid_subscription_family from t_subscription_family_mapping where guid_offer_instance='"+id+"'";

                using (WstDataReader reader=ws.Execute())
                {
                    while (reader.Read())
                    {
                        sf.Add((System.Guid)reader[0]);
                    }
                }
            }

            return sf.ToArray();
        }

        /// <summary> Removes all subscription familys mapped to this offer instance. </summary>
        public void RemoveAllSubscriptionFamilies()
        {
            UodbWS.ExecuteSQLNonQuery("delete from t_subscription_family_mapping where guid_offer_instance='"+id+"'", null);
        }

        /// <summary> Adds a subscription family mapping for the offer instance if it is not already there. </summary>
        public void AddSubscriptionFamily(System.Guid subscriptionFamilyId)
        {
            string query="if (0=(select count(guid_subscription_family) from t_subscription_family_mapping where guid_offer_instance='"+id+"' and guid_subscription_family='"+subscriptionFamilyId+"')) ";
            query+="begin insert into t_subscription_family_mapping (guid_offer_instance, guid_subscription_family) values ('"+id+"', '"+subscriptionFamilyId+"') end";
            UodbWS.ExecuteSQLNonQuery(query, null);
        }

        #endregion
    };
}

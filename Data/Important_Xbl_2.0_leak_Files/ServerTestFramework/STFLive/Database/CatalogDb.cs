using System;
using System.Data.SqlClient;
using System.Linq;
using System.Reflection;
using System.Text;
using xonline.common.config;
using System.Collections.Generic;

namespace ServerTestFramework.Database
{
    public class CatalogDb : IDisposable
    {
        private SqlConnection connection;
        private Object connectionLock = new Object();

        private Dictionary<Type, List<String>> ignoredColumnsByType = new Dictionary<Type,List<string>>();

        /// <summary>
        /// Connect to the default CatalogDB, the Xbox Catalog
        /// </summary>
        public CatalogDb() : this(ConfigUtil.FECatalogDBXboxConnectionString) { }

        /// <summary>
        /// Connect to the specified CatalogDB.  This should be either 
        /// FECatalogDBXbox or FECatalogDBZune
        /// </summary>
        /// <param name="connectionString">
        /// The connection string for the database.  Should refer to 
        /// ConfigUtil.FECatalogDBXboxConnectionString or 
        /// ConfigUtil.FECatalogDBZuneConnectionString
        /// </param>
        public CatalogDb(String connectionString)
        {
            connection = new SqlConnection(connectionString);
            connection.Open();
        }

        public void Close()
        {
            if (connection != null)
            {
                lock (connectionLock)
                {
                    if (connection != null)
                    {
                        connection.Dispose();
                        connection = null;
                    }
                }
            }
        }

        public SqlCommand CreateCommand()
        {
            return connection.CreateCommand();
        }

        public Object ExecuteScalar(String sql)
        {
            SqlCommand cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            return cmd.ExecuteScalar();
        }

        public Int32 ExecuteCount(String sql)
        {
            Object result = ExecuteScalar(sql);
            return (Int32)(result ?? 0);
        }

        public SqlDataReader ExecuteReader(String sql)
        {
            SqlCommand cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            return cmd.ExecuteReader();
        }

        public Int32 ExecuteNonQuery(String sql)
        {
            SqlCommand cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            return cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// Insert an arbitrary object into the catalog database.
        /// This is used with the various CatalogDB structures such
        /// as MediaInstance or Offer which represent a single 
        /// row in the database.
        /// </summary>
        /// <remarks>
        /// When performing an insert, a SQL statement is generated 
        /// that inserts a row into the database table with the same
        /// name as the type of the provided object and includes each 
        /// value in the structure.  The default value is used for 
        /// any fields that don't have an explicitly defined value.  
        /// This default to null for value types.
        /// </remarks>
        /// <typeparam name="TObjectType">The type of object to insert</typeparam>
        /// <param name="catalogObject">The object to insert</param>
        /// <returns>The number of rows added</returns>
        public Int32 Insert<TObjectType>(TObjectType catalogObject)
        {
            Int32 result = -1;
            Boolean retry;
            Type objectType = typeof(TObjectType);

            do
            {
                retry = false;
                try
                {
                    result = this.ExecuteNonQuery(String.Format("if not exists (select * from {0} where {1}) {2}",
                                                          objectType.Name,
                                                          GetWhereString(catalogObject),
                                                          GetInsertString(catalogObject)));
                }
                catch (SqlException se)
                {
                    if (se.Message.Contains("Invalid column name"))
                    {
                        String columnName = se.Message.Split('\'')[1];
                        List<String> ignoredColumns = GetIgnoredColumns(objectType);
                        if (ignoredColumns == null)
                        {
                            ignoredColumns = new List<string>();
                            ignoredColumnsByType[objectType] = ignoredColumns;
                        }

                        ignoredColumns.Add(columnName);
                        retry = true;
                    }
                    else
                    {
                        throw se;
                    }
                }

            }
            while(retry);

            return result;
        }

        /// <summary>
        /// Attempts to insert an arbitrary object into the catalog 
        /// database. This is used with the various CatalogDB structures 
        /// such as MediaInstance or Offer which represent a single 
        /// row in the database.  This just does an insert and swallows
        /// any exceptions to allow test to easily add testdata without
        /// having to check for existance each time
        /// </summary>
        /// <remarks>
        /// When performing an insert, a SQL statement is generated 
        /// that inserts a row into the database table with the same
        /// name as the type of the provided object and includes each 
        /// value in the structure.  The default value is used for 
        /// any fields that don't have an explicitly defined value.  
        /// This default to null for value types.
        /// </remarks>
        /// <typeparam name="TObjectType">The type of object to insert</typeparam>
        /// <param name="catalogObject">The object to insert</param>
        /// <param name="result">The result of the insert </param>
        /// <returns>The number of rows added</returns>
        public Boolean TryInsert<TObjectType>(TObjectType catalogObject, out Int32 result)
        {
            result = -1;
            try
            {
                result = Insert(catalogObject);
                return true;
            }
            catch (SqlException)
            {
                return false;
            }
        }

        /// <summary>
        /// Remove arbitrary row(s) from the CatalogDB based on the 
        /// values in the provided object. 
        /// </summary>
        /// <remarks>
        /// When performing a delete, a SQL statement is generated
        /// that deletes all rows in the database table with the same
        /// name as the type of the object provided where the rows
        /// match the non default values provided in the object.
        /// </remarks>
        /// <typeparam name="TObjectType">The type of object to remove</typeparam>
        /// <param name="catalogObject">The defines what fields to remove</param>
        /// <returns>The number of rows removed</returns>
        public Int32 Remove<TObjectType>(TObjectType catalogObject)
        {
            return ExecuteNonQuery(String.Format("delete from {0} where {1}",
                                                 typeof(TObjectType).Name, 
                                                 GetWhereString(catalogObject)));
        }

        /// <summary>
        /// Attempts to remove an arbitrary object from the catalog 
        /// database. This is used with the various CatalogDB structures 
        /// such as MediaInstance or Offer which represent a single 
        /// row in the database.  This just does an remove and swallows
        /// any exceptions to allow test to easily remove testdata without
        /// having to check for existance each time
        /// </summary>
        /// <typeparam name="TObjectType">The type of object to insert</typeparam>
        /// <param name="catalogObject">The object to insert</param>
        /// <param name="result">The result of the insert </param>
        /// <returns>The number of rows removed</returns>
        public Boolean TryRemove<TObjectType>(TObjectType catalogObject, out Int32 result)
        {
            result = -1;
            try
            {
                result = Remove(catalogObject);
                return true;
            }
            catch (SqlException)
            {
                return false;
            }
        }

        /// <summary>
        /// Helper function to get the value of an object as a 
        /// string for use in a SQL function.  This started out
        /// really basic and has expanded a bit.  Might be better
        /// to find a SQL class that handles marshaling the types
        /// but I couldn't find one.
        /// </summary>
        /// <param name="fieldValue">The object to get a string for</param>
        /// <returns>The SQL friendly string value</returns>
        private String GetValueString(Object fieldValue)
        {
            if (fieldValue == null)
            {
                return "''";
            }

            Type valueType = fieldValue.GetType();

            if (valueType == typeof(DateTime))
            {
                if ((DateTime)fieldValue == new DateTime())
                {
                    fieldValue = DateTime.UtcNow;
                }
            }

            // Guids DateTimes and Strings are all quoted
            // Enums?
            if (valueType == typeof(Guid) ||
               valueType == typeof(DateTime) ||
               valueType == typeof(String))
            {
                return "'" + fieldValue + "'";
            }
            else
            {
                return fieldValue.ToString();
            }
        }


        private String GetValuesString<TObjectType>(TObjectType catalogObject, Func<String, String, String> columnValueToString, String connectorString, Boolean removeDefaults)
        {
            Type objectType = typeof(TObjectType);
            FieldInfo[] fields = objectType.GetFields();
            List<String> ignoredColumns = GetIgnoredColumns(objectType);

            return (from fi in fields
                    where !ignoredColumns.Contains(fi.Name)
                    let value = fi.GetValue(catalogObject)
                    select new
                    {
                        Name = fi.Name,
                        Value = GetValueString(value),
                        IsDefault = value == null || (fi.FieldType.IsValueType && value.Equals(Activator.CreateInstance(fi.FieldType))),
                    }).Where(i => !removeDefaults || !i.IsDefault)
                    .Select(i => columnValueToString(i.Name, i.Value))
                    .Aggregate((a, b) => a + connectorString + b);
        }

        private String GetInsertString<TObjectType>(TObjectType catalogObject)
        {
            return String.Format("insert into {0} ({1}) values ({2})",
                typeof(TObjectType).Name,
                GetValuesString(catalogObject, (n, v) => n, ", ", false),
                GetValuesString(catalogObject, (n, v) => v, ", ", false));
        }

        private String GetWhereString<TObjectType>(TObjectType catalogObject)
        {
            return GetValuesString(catalogObject, (n, v) => n + "=" + v, " and ", true);
        }

        private List<String> GetIgnoredColumns(Type objectType)
        {
            List<String> ignoredColumns = null;
            if (!ignoredColumnsByType.TryGetValue(objectType, out ignoredColumns))
            {
                ignoredColumns = new List<string>();
                ignoredColumnsByType[objectType] = ignoredColumns;
            }
            return ignoredColumns;
        }

        #region IDisposable Members

        public void Dispose()
        {
            Close();
        }

        #endregion

        #region CatalogDB Structures
        // The following structures are proxies for the Catalog DB 
        // tables and their entries.  This makes it easy to insert
        // rows into the given tables without having to manipulate
        // any raw SQL strings.

        public struct Media
        {
            public Guid mediaId;
            public Int32 mediaTypeId;
            public Int32 metadataProviderId;
            /// <summary>
            /// This is the same column as metadataProviderId but is named
            /// differently in the FECatalogDBZune schema
            /// </summary>
            public Int32 providerId;
            public DateTime? originalReleaseDate;
            public String displayOriginalReleaseDate;
            public DateTime visibilityDate;
            public Int32 visibilityStatusId;
            public Byte geoCheckPolicy;
            public DateTime modifiedDate;
        }

        public struct MediaInstance
        {
            public Guid mediaInstanceId;
            public Guid mediaId;
            public Byte isAcquirable;
            public Byte isAdSupported;
            public Byte isPreview;
            public DateTime modifiedDate;
        }

        public struct Offer
        {
            public Guid offerId;
            public Guid mediaId;
            public String name;
            public DateTime modifiedDate;
            public Int32 offerTypeId;
        }

        public struct OfferInstance
        {
            public Guid offerInstanceId;
            public Guid offerId;
            public String sku;
            public Int32 pricingRuleId;
            public Decimal price;
            public Decimal reportingRetailValue;
            public String reportingRetailValueCurrencyCode;
            public DateTime startDateTime;
            public DateTime endDateTime;
            public String countryCode;
            public Int32 visibilityLevelId;
            public DateTime modifiedDate;
            public Int32 paymentTypeId;
            public String priceCurrencyCode;
            public String externalOfferInstanceId;
            public Decimal suggestedRetailPrice;
            public Decimal wholesalePrice;
        }

        public struct OfferInstanceMediaInstance
        {
            public Guid offerInstanceId;
            public Guid mediaInstanceId;
            public Int32 visibilityStatusId;
            public Int32 providerId;
            public Int32 licenseTypeId;
            public DateTime modifiedDate;
        }
        
        public struct OfferInstanceGameContentInstance
        {
            public Guid offerInstanceId;
            public Guid gameContentInstanceId;
            public Int32 licenseExtensionBits;
            public DateTime modifiedDate;
        }

        public struct OfferInstanceProviderTerm
        {
            public Guid offerInstanceId;
            public Guid providerTermId;
            public Int32 visibilityStatusId;
            public DateTime modifiedDate;
        }

        public struct ProviderTerm
        {
            public Guid providerTermId;
            public Guid mediaId;
            public Decimal wholesalePrice;
            public String wholesalePriceCurrencyCode;
            public DateTime startDatetime;
            public DateTime endDatetime;
            public String countryCode;
            public Int32 providerId;
            public String externalProviderContentId;
            public Int32 drmLicenseIssuerId;
            public String externalDRMLicenseIssuerContentId;
            public Byte automaticallyGenerateOffer;
            public String modifiedBy;
            public DateTime modifiedDate;
        }

        public struct ProviderTermMediaInstance
        {
            public Guid providerTermId;
            public Guid mediaInstanceId;
            public Int32 licenseTypeId;
            public DateTime? expirationDate;
            public DateTime modifiedDate;
        }

        public struct ProviderTermGameContentInstance
        {
            public Guid providerTermId;
            public Guid mediaInstanceId;
            public Int32 licenseExtensionBits;
            public DateTime modifiedDate;
        }

        public struct ProviderTermMediaInstanceClientType
        {
            public Guid providerTermId;
            public Guid mediaInstanceId;
            public Int32 clientTypeId;
            public DateTime modifiedDate;
        }

        public struct SyncCastKeyInfo
        {
            public String SCOID;
            public String syncCastKey;
            public String encryptedSeed;
            public DateTime modifiedDate;
        }

        public struct SyncCastMediaInstanceMap
        {
            public String SCOID;
            public Guid mediaInstanceId;
            public DateTime modifiedDate;
        }
        #endregion
    }
}

using System;
using System.Collections;
using System.Data;
using System.Data.SqlClient;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.mgmt;

namespace xonline.common.service
{
    public class ServiceKey
    {
        private ServiceKeyType _keyType;
        private int            _keyVersion;
        private int            _masterKeyVersion;
        private int?           _siteId;
        private int?           _lifetime;
        private string         _serviceData1;
        private string         _serviceData2;

        private byte[]         _key;
        private Exception      _e;

        private ServiceKey(ServiceKeyType keyType, int keyVersion, int masterKeyVersion, byte[] key)
        {
            _keyType          = keyType;
            _keyVersion       = keyVersion;
            _masterKeyVersion = masterKeyVersion;
            _key              = key;
        }

        private ServiceKey(ServiceKeyType keyType, int keyVersion, int masterKeyVersion, Exception e)
        {
            _keyType          = keyType;
            _keyVersion       = keyVersion;
            _masterKeyVersion = masterKeyVersion;
            _e                = e;
        }

        // all the key fields have only private setters

        public ServiceKeyType KeyType
        {
            get { return _keyType; }
            private set { _keyType = value; }
        }

        public string ServiceData1
        {
            get { return _serviceData1; }
            private set { _serviceData1 = value; }
        }

        public string ServiceData2
        {
            get { return _serviceData2; }
            private set { _serviceData2 = value; }
        }

        public int KeyVersion
        {
            get { return _keyVersion; }
            private set { _keyVersion = value; }
        }

        public int MasterKeyVersion
        {
            get { return _masterKeyVersion; }
        }

        public byte[] Key
        {
            get { return _key; }
        }

        public int? Lifetime
        {
            get { return _lifetime; }
            set { _lifetime = value; }
        }

        public int? SiteId
        {
            get { return _siteId; }
            set { _siteId = value; }
        }

        private Exception Exception
        {
            get { return _e; }
        }

        internal void Save()
        {
            string connectionString = Config.NpdbConnectionString;
            byte[] encryptedKey = MasterKey.Encrypt(_masterKeyVersion, _key);

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    using (SqlCommand command = connection.CreateCommand())
                    {
                        command.CommandText = "p_service_keys_set";
                        command.CommandType = CommandType.StoredProcedure;

                        command.Parameters.Add("@i_key_type", SqlDbType.Int).Value           = (int) _keyType;
                        command.Parameters.Add("@i_key_version", SqlDbType.Int).Value        = _keyVersion;
                        command.Parameters.Add("@i_master_key_version", SqlDbType.Int).Value = _masterKeyVersion;
                        command.Parameters.Add("@i_site_id", SqlDbType.Int).Value            = _siteId;
                        command.Parameters.Add("@i_service_data1", SqlDbType.VarChar).Value  = _serviceData1;
                        command.Parameters.Add("@i_service_data2", SqlDbType.VarChar).Value  = _serviceData2;
                        command.Parameters.Add("@bin_key", SqlDbType.Binary).Value           = encryptedKey;

                        connection.Open();
                        command.ExecuteNonQuery();
                    }
                }
            }

            catch (Exception e)
            {
                // everything thrown from the try block above will be
                // a sql or runtime exception. it needs to be wrapped
                
                throw new XRLException(
                    XRLException.ToHResult(e, HResult.XONLINE_E_DATABASE_ERROR), XEvent.Id.SERVICE_KEY_SAVE_ERROR,
                    string.Format("Error saving service key, keyType = {0}, keyVersion = {1}", _keyType, _keyVersion), e
                );
            }
        }

        public override string ToString()
        {
            return GetHashKey(_keyType, _keyVersion);
        }


#region static
        private static Hashtable _cache = null;

        static ServiceKey()
        {
            Config.ServiceKeysChange += new ServiceKeysChangeEventHandler(OnServiceKeysChange);
        }

        private static void OnServiceKeysChange(object sender, EventArgs e)
        {
            _cache = null;
        }

        public static ServiceKey Get(ServiceKeyType keyType, int keyVersion)
        {
            string serviceKeyHash = GetHashKey(keyType, keyVersion);
            ServiceKey serviceKey = (ServiceKey) Cache[serviceKeyHash];

            // the cache contains both valid and invalid keys.  if the key is
            // invalid (then throw the exception explaining why it is invalid)

            if (serviceKey != null)
            {
                if (serviceKey.Exception == null)
                {
                    return serviceKey;
                }

                throw new XblException(
                    HResult.XONLINE_E_SERVICE_KEY_ERROR, serviceKey.Exception, "Error getting service key, type = {0}, version = {1}", keyType, keyVersion
                );
            }

            // if we get here, then there was no entry in the cache  at  all

            throw new XRLException(
                HResult.XONLINE_E_SERVICE_KEY_NOT_FOUND, XEvent.Id.SERVICE_KEY_NOT_FOUND,
                string.Format("Service key not found, keyType = {0} ({1}), keyVersion = {2}", keyType, (int) keyType, keyVersion)
            );
        }

        public static ServiceKey GetLatest(ServiceKeyType keyType)
        {
            return Get(keyType, int.MaxValue);
        }

        private static Hashtable Cache
        {
            get
            {
                Hashtable cache = _cache;
                if (cache != null) return cache;

                lock (typeof(ServiceKey))
                {
                    cache = _cache;
                    if (cache != null) return cache;

                    cache = new Hashtable();

                    try
                    {
                        using (SqlConnection connection = new SqlConnection(Config.NpdbConnectionString))
                        {
                            using (SqlCommand command = connection.CreateCommand())
                            {
                                command.CommandText = "p_service_keys_get";
                                command.CommandType = CommandType.StoredProcedure;

                                connection.Open();

                                using (SqlDataReader reader = command.ExecuteReader())
                                {
                                    int siteIdOrdinal   = reader.GetOrdinal("i_site_id");
                                    int lifetimeOrdinal = reader.GetOrdinal("i_ticket_lifetime_secs");

                                    while (reader.Read()) 
                                    {
                                        // figure out how many bytes  are  in  the  key
                                        // allocate a buffer and read the encrypted key

                                        int ordinal = reader.GetOrdinal("bin_key");
                                        byte[] encryptedBytes = new byte[reader.GetBytes(ordinal, 0, null, 0, 0)];
                                        reader.GetBytes(ordinal, 0, encryptedBytes, 0, encryptedBytes.Length);

                                        // instantiate a new service key  objects  with
                                        // the key fields, then fill  in  other  fields

                                        ServiceKey serviceKey = null;
                                        ServiceKeyType keyType = (ServiceKeyType) reader["i_key_type"];
                                        int keyVersion = (int) reader["i_key_version"];
                                        int masterKeyVersion = (int)reader["i_master_key_version"];

                                        try
                                        {
                                            serviceKey = new ServiceKey(
                                                keyType, keyVersion, masterKeyVersion, MasterKey.Decrypt(masterKeyVersion, encryptedBytes)
                                            );
                                        }
                                        catch (Exception e)
                                        {
                                            Xom.NtEvent(XEvent.Id.SERVICE_KEY_LOAD_ERROR, e,
                                                "Error loading service key, keyType = {0} ({1}), keyVersion = {2}", keyType, (int)keyType, keyVersion
                                            );

                                            // create a poisoned key that will throw an
                                            // exception when someone tries to  get  it

                                            serviceKey = new ServiceKey(keyType, keyVersion, masterKeyVersion, e);
                                        }

                                        // get other key data - even if key is poisoned

                                        serviceKey.ServiceData1 = (string) reader["vc_service_data1"];
                                        serviceKey.ServiceData2 = (string) reader["vc_service_data2"];

                                        // special handling for fields with null values

                                        if (! reader.IsDBNull(siteIdOrdinal))   serviceKey.SiteId   = reader.GetInt32(siteIdOrdinal);
                                        if (! reader.IsDBNull(lifetimeOrdinal)) serviceKey.Lifetime = reader.GetInt32(lifetimeOrdinal);

                                        // add key to cache using a hash key  comprised
                                        // derived from the key type  and  key  version

                                        string serviceKeyHash = GetHashKey(serviceKey);
                                        cache[serviceKeyHash] = serviceKey;

                                        // then check if the latest key exists  and  if
                                        // this version exceeds the version of that one

                                        string latestKeyHash = GetHashKey(serviceKey.KeyType, int.MaxValue);
                                        ServiceKey latestKey = (ServiceKey) cache[latestKeyHash];

                                        if ((latestKey == null) || (serviceKey.KeyVersion > latestKey.KeyVersion))
                                        {
                                            cache[latestKeyHash] = serviceKey;
                                        }
                                    }
                                } // using
                            } // using
                        } // using
                    } // try

                    catch (Exception e)
                    {
                        throw new XRLException(
                            XRLException.ToHResult(e, HResult.XONLINE_E_DATABASE_ERROR),
                            XEvent.Id.SERVICE_KEY_LOAD_ERROR, e, "Error loading service key cache"
                        );
                    }  // catch

                    return _cache = cache;
                } // lock
            }
        }

        private static string GetHashKey(ServiceKey serviceKey)
        {
            return GetHashKey(serviceKey.KeyType, serviceKey.KeyVersion);
        }

        private static string GetHashKey(ServiceKeyType keyType, int keyVersion)
        {
            return ((int) keyType).ToString() + "." + keyVersion.ToString();
        }
        
#endregion
    }
}

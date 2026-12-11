using ServerTestFramework.Database;

namespace ServerTestFramework.LiveService.Auth
{
    public static class ServiceKeys
    {
        public const int Key_KdcPassportNet=1;
        public const int Key_KdcXboxCom=2;
        public const int Key_KEK=5;
        public const int Key_SG=6;
        public const int Key_SignatureServer=7;
        public const int Key_AskdcEcho=9;
        public const int Key_WiredataPrivate=12;
        public const int Key_WiredataPublic=13;
        public const int Key_XAuthdata=18;

        /// <summary> Retrieves a key matching keyType.  If there are more than one key of the specified type, this will throw. </summary>
        public static byte[] GetServiceKey(int keyType)
        {
            return GetServiceKey(keyType, null, null);
        }

        /// <summary> Retrieves a service key matching keyType and serviceData.  If serviceData are null they are not used for matching.  If there are more than one matching keys, this will throw. </summary>
        public static byte[] GetServiceKey(int keyType, string serviceData1, string serviceData2)
        {
            byte []key=null;
            if (TryGetServiceKeyFromKnownList(keyType, out key, serviceData1, serviceData2))
            {
                return key;
            }

            if (TryGetServiceKeyFromCache(keyType, out key, serviceData1, serviceData2))
            {
                return key;
            }

            if (TryGetServiceKeyFromDb(keyType, out key, ref serviceData1, ref serviceData2))
            {
                StoreServiceKeyInCache(keyType, key, serviceData1, serviceData2);
                return key;
            }

            throw new System.Exception("ServiceKey "+keyType+" does not exist.");
        }

        //cache
        private static bool TryGetServiceKeyFromCache(int keyType, out byte []key, string serviceData1, string serviceData2)
        {
            string env=Global.XEnv.GetEnv();
            KeyKey keyKey=new KeyKey(env, keyType, serviceData1, serviceData2);

            lock (keyCacheLock)
            {
                if (keyCache.ContainsKey(keyKey))
                {
                    key=keyCache[keyKey];
                    return true;
                }
            }

            key=null;
            return false;
        }

        private static void StoreServiceKeyInCache(int keyType, byte []key, string serviceData1, string serviceData2)
        {
            string env=Global.XEnv.GetEnv();
            KeyKey keyKey=new KeyKey(env, keyType, serviceData1, serviceData2);

            lock (keyCacheLock)
            {
                keyCache[keyKey]=key;
            }
        }

        private class KeyKey: System.IEquatable<KeyKey>
        {
            public string Environment;
            public int KeyType;
            public string ServiceData1;
            public string ServiceData2;

            public KeyKey()
            {
            }

            public KeyKey(string env, int keyType, string serviceData1, string serviceData2)
            {
                Environment=env;
                KeyType=keyType;
                ServiceData1=serviceData1;
                ServiceData2=serviceData2;
            }

            public bool Equals(KeyKey other)
            {
                return Environment==other.Environment &&
                    KeyType==other.KeyType &&
                    ServiceData1==other.ServiceData1 &&
                    ServiceData2==other.ServiceData2;
            }

            public override int GetHashCode()
            {
                int h=KeyType.GetHashCode();
                if (Environment!=null)
                {
                    h^=Environment.GetHashCode();
                }
                if (ServiceData1!=null)
                {
                    h^=ServiceData1.GetHashCode();
                }
                if (ServiceData2!=null)
                {
                    h^=ServiceData2.GetHashCode();
                }
                return h;
            }
        }

        private static object keyCacheLock=new object();
        private static System.Collections.Generic.Dictionary<KeyKey, byte[]> keyCache=new System.Collections.Generic.Dictionary<KeyKey, byte[]>();

        //db
        private static bool TryGetServiceKeyFromDb(int keyType, out byte []key, ref string serviceData1, ref string serviceData2)
        {
            //read from db
            string query="select vc_service_data1, vc_service_data2, bin_key, i_master_key_version from t_service_keys where i_key_type="+keyType;
            if (serviceData1!=null)
            {
                query+=" and vc_service_data1='"+QueryGenerator.EscapeString(serviceData1)+"'";
            }
            if (serviceData2!=null)
            {
                query+=" and vc_service_data2='"+QueryGenerator.EscapeString(serviceData2)+"'";
            }
            query+=" and vc_environment='"+Global.XEnv.GetEnv()+"'";

            int masterKeyVersion;
            byte []encKey;
            using (Npdb npdb=new Npdb())
            {
                npdb.ConnectToServer();
                System.Data.SqlClient.SqlDataReader reader;
                npdb.ReadData(query, out reader);
                using (reader)
                {
                    if (!reader.Read())
                    {
                        key=null;
                        return false;
                    }

                    serviceData1=(string)reader[0];
                    serviceData2=(string)reader[1];
                    encKey=(byte[])reader[2];
                    masterKeyVersion=(int)reader[3];

                    if (reader.Read())
                    {
                        throw new System.Exception("Multiple service keys found for query: "+query);
                    }
                }

            }

            //decrypt with master key
            using (xonline.common.service.MasterKey masterKey=new xonline.common.service.MasterKey(masterKeyVersion))
            {
                key=masterKey.Decrypt(encKey);
            }

            return true;
        }

        //pre-populated data
        private static bool warnedAboutKnownKeyUsage=false;

        private static bool TryGetServiceKeyFromKnownList(int keyType, out byte []key, string serviceData1, string serviceData2)
        {
            string lowerEnvName=Global.XEnv.GetEnv().ToLower();
            bool isTestNetKey=lowerEnvName.Contains("testnet") || lowerEnvName.Contains("autonet") || lowerEnvName.Contains("stress") || lowerEnvName=="bvtnet" || lowerEnvName=="corenet" || Global.CurrentEnvironment.IsXblob || !Global.IsEnvironmentInternal;

            if (!warnedAboutKnownKeyUsage && isTestNetKey)
            {
                warnedAboutKnownKeyUsage=true;
                Global.RO.Debug("Using already-known testnet service keys when able.");
            }

            if (keyType==Key_KdcPassportNet)
            {
                if (isTestNetKey)
                {
                    key=ServerTestFramework.Utilities.Hexer.unhex("0x055555F71AFB0D5CDB5DC64BFCB7D751");
                    return true;
                }
            }
            else if (keyType==Key_KdcXboxCom)
            {
                if (isTestNetKey)
                {
                    key=new byte[16]{0xAF, 0xB0, 0xD5, 0xF7, 0x1A, 0xFB, 0x0D, 0x5C, 0xDC, 0xB7, 0xD6, 0x4B, 0xFC, 0xB7, 0xD7, 0x51};
                    return true;
                }
            }
            else if (keyType==Key_SG)
            {
                if (isTestNetKey)
                {
                    key=new byte[16]{0x38, 0xab, 0x83, 0xbd, 0x2f, 0xf5, 0x54, 0x68, 0xeb, 0xe9, 0x2d, 0x0a, 0x56, 0x46, 0x43, 0x8e};
                    return true;
                }
            }
            else if (keyType==Key_AskdcEcho)
            {
                if (isTestNetKey)
                {
                    key=new byte[32]{0x13, 0x27, 0x29, 0xB4, 0x94, 0x88, 0x41, 0x53, 0x29, 0xF6, 0xD4, 0x1C, 0xD1, 0x18, 0x77, 0x94, 0xA1, 0xEA, 0xA0, 0xB9, 0x05, 0x5E, 0x42, 0xAD, 0x83, 0xEF, 0x8E, 0x9D, 0xA4, 0x94, 0xFF, 0x21};
                    return true;
                }
            }
            else if (keyType==Key_KEK)
            {
                if (isTestNetKey)
                {
                    key=ServerTestFramework.Utilities.Hexer.unhex("0x50387a05be3c25204273e8aa8a8252bd7ed81fdfebc8b4311cdbd1746e72a5ad");
                    return true;
                }
                else if (lowerEnvName=="int2")
                {
                    key=ServerTestFramework.Utilities.Hexer.unhex("0xB97EC05755902D8D1DE565C358404A98B647E3E2903E399CAC1895C84A217126");
                    return true;
                }
            }

            key=null;
            return false;
        }

        //Other hard-coded keys
        public static byte[] Key_XmacsTicket = new byte[16]{0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0}; //ticket coming from xmacs is unused, and encrypted with a pointless key
    }
}


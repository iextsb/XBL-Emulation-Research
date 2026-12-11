///
///  CryptoMgr.cs :  Declaration and implementation of the PUID manager class.
///
///  Date:  May 01/2002
///  Dev:  lohab
///  Copyright (c) Microsoft Corporation.  All rights reserved.
///

using System;
using System.Collections;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

using Microsoft.Webstore.WstClient;

using STF.common.config;
using STF.common.service;
using STF.common.sql.webstore;
using STF.common.mgmt;

[assembly: XomAreaDefinition(XomAreaName.cryptomgr)]

namespace STF.common.crypto
{
    /// <summary>
    /// The crypto manager is responsible for attain and maintaining key encryption keys from the UODB.
    /// </summary>
    public class CryptoReader
    {
        public static byte[] GetKey(int keyType, int keyVersion)
        {
            LoadKeysFromDatabase( keyType );

            string hashKey = GetHashKey(keyType, keyVersion);

            byte[] rawKey = (byte[]) m_keyTable[hashKey];

            // The old GetKeyWrp method threw an IndexOutOfRangeException if an unknown
            // key version was specified.  Since xsig depends on those semantics, preserve
            // them here.
            if ( rawKey == null )
            {
                throw new IndexOutOfRangeException("unknown keyVersion:" + keyVersion + " (keyType: " + keyType + ")");
            }

            return rawKey;
        }

        public static byte[] GetLatestKey(int keyType)
        {
            LoadKeysFromDatabase( keyType );
            // Since this is a brand-spankin'-new function, I don't have to go forward with the IndexOutOfRangeException like above.
            return GetKey(keyType, (int) m_keyTable[GetKeyTypeKey(keyType)]);
        }

        protected static string GetHashKey(int keyType, int keyVersion)
        {
            string hashKey = keyType.ToString("d") + ":" + keyVersion.ToString("d");
            return hashKey;
        }

        protected static string GetKeyTypeKey(int keyType)
        {
            return "keyType:" + keyType;
        }

        public static void ReloadKeys()
        {
            // force keyTable to be reloaded
            m_keyTable = new Hashtable();
        }

        //
        // Protected

        // methods
        protected static void LoadKeysFromDatabase(int keyType)
        {
            string keyTypeKey = GetKeyTypeKey(keyType);

            if ( m_keyTable[keyTypeKey] == null )
            {
                lock(syncObject)
                {
                    if ( m_keyTable[keyTypeKey] == null )
                    {
                        // create the instance of the main crypto wrapper class.
                        if ( m_cryptoWrp != null )
                        {
                            Marshal.ReleaseComObject( m_cryptoWrp );
                            m_cryptoWrp = null;
                        }
                        m_cryptoWrp = new XoCryptoWrapperClass();

                        int keyVersionsFound = 0;
                        
                        // Making SQL call to retrieve service key
                        using ( SqlConnection conn = new SqlConnection( ConfigUtil.NpdbConnectionString ) )
                        {
                            conn.Open();

                            using ( SqlCommand cmd = conn.CreateCommand() )
                            {
                                cmd.CommandText = "dbo.p_xuacs_get_servicekey_values";
                                cmd.CommandType = CommandType.StoredProcedure;

                                cmd.Parameters.Add( "@i_keyType", SqlDbType.Int ).Value = keyType;

                                Xom.Trace(XomAreaName.cryptomgr, LogLevel.L_LOW, "CryptoReader.GetKeyFromDatabase: executing stored procedure:" + cmd.CommandText + " with keyType = " + keyType );

                                // execute the stored proc.
                                using ( SqlDataReader reader = cmd.ExecuteReader() )
                                {
                                    // the results are expected in the following format.
                                    // scan the list for all entires...
                                    while ( reader.Read() )
                                    {
                                        int keyVersion;
                                        uint keySize = 0;
                                        uint masterKeyVersion;

                                        // retrieve the key version
                                        keyVersion = reader.GetInt32( 0 );

                                        // put the entry in the list.
                                        keySize = (uint) reader.GetBytes(1, 0, null, 0, 0);

                                        byte[] encryptedKey = new byte[keySize];
                                        reader.GetBytes(1, 0, encryptedKey, 0, encryptedKey.Length);

                                        // retrieve the master key version
                                        masterKeyVersion = (uint) reader.GetInt32( 2 );

                                        // decrypt the key and store the result.
                                        byte[] rawKey = m_cryptoWrp.DecryptWithMasterKeyWrp( masterKeyVersion, keySize, encryptedKey);
#if DEBUG
                                        Xom.Trace(XomAreaName.cryptomgr, LogLevel.L_HIGH, "LoadKeysFromDatabase: loaded keyType: " + keyType + ", keyVersion: " + keyVersion + ", rawKey: 0x" + ByteConvert.ToString(rawKey) );
#endif
                                        string hashKey = GetHashKey(keyType, keyVersion);
                                        m_keyTable[hashKey] = rawKey;

                                        // increment number of key versions loaded
                                        keyVersionsFound++;
                                    }
                                }
                            }
                        }

                        // indicate all versions of the given keyType have been loaded
                        if ( keyVersionsFound > 0 )
                        {
                            m_keyTable[keyTypeKey] = keyVersionsFound;
                        }
                    }
                }
            }
        }

        static protected internal XoCryptoWrapperClass m_cryptoWrp = null;
        static protected Hashtable m_keyTable = new Hashtable();
        static object syncObject = new object();
    }

    public class KEKCryptoMgr: CryptoReader
    {
        const int c_IVSize = 16;                // should match AES_KEYSIZE in crytohelper.h
        const int c_OnlineKeySize = 16;         // should match ONLINE_KEY_LEN in crytohelper.h

        public static void GenerateNewKey( out byte[] iv, out byte[] encKey, out byte[] rawKey )
        {
            int keyType = Config.GetIntSetting(Setting.crypto_serviceKeyType);
            int keyVersion = Config.GetIntSetting(Setting.crypto_serviceKeyVersion);

            byte[] keKey = GetKey(keyType, keyVersion);

            RijndaelManaged aes = new RijndaelManaged();
            aes.BlockSize = 128;
            aes.KeySize = 256;
            aes.Padding = PaddingMode.None;
            aes.GenerateIV();
            iv = aes.IV;

            // allocate memory for values.
            rawKey = new byte[c_OnlineKeySize];

            // create a random number generator
            RNGCryptoServiceProvider randGen = new RNGCryptoServiceProvider();

            // get random bytes for information.
            randGen.GetBytes( rawKey );

            encKey = new byte[c_OnlineKeySize];
            MemoryStream ms = new MemoryStream(encKey);
            ICryptoTransform cryptTrans = aes.CreateEncryptor( keKey, iv );
            CryptoStream cs = new CryptoStream(ms, cryptTrans, CryptoStreamMode.Write);
            cs.Write(rawKey, 0, c_OnlineKeySize);
            cs.Close();
        }

        public static void EncryptWithKEK( int kekversion, byte[] rawDataArr, out byte[] iv, out byte[] encData)
        {
            int keyType = Config.GetIntSetting(Setting.crypto_serviceKeyType);
            byte[] keKey = GetKey(keyType, kekversion);

            RijndaelManaged aes = new RijndaelManaged();
            aes.BlockSize = 128;
            aes.KeySize = 256;
            aes.Padding = PaddingMode.None;
            aes.GenerateIV();
            iv = aes.IV;


            encData = new byte[rawDataArr.Length];
            MemoryStream ms = new MemoryStream(encData);

            ICryptoTransform cryptTrans = aes.CreateEncryptor( keKey, iv );
            CryptoStream cs = new CryptoStream(ms, cryptTrans, CryptoStreamMode.Write);
            cs.Write( rawDataArr, 0 , rawDataArr.Length );
            cs.Close();

            Xom.Trace(XomAreaName.cryptomgr, LogLevel.L_LOW, "(CryptoMgr::EncryptWithKEK):  Encrypted Data Length = " + encData.Length + ", IV data Length = " + iv.Length + ", KEKVersion = " + kekversion );
        }

        public static void DecryptWithKEK( int kekversion, byte[] iv, byte[] encData, out byte[] rawDataArr )
        {
            int keyType = Config.GetIntSetting(Setting.crypto_serviceKeyType);
            byte[] keKey = GetKey(keyType, kekversion);

            Xom.Trace(XomAreaName.cryptomgr, LogLevel.L_LOW, "(CryptoMgr::DecryptoWithKEK):  Encrypted Data Length = " + encData.Length + ", IV data Length = " + iv.Length + ", KEKVersion = " + kekversion );

            Debug.Assert(iv.Length == 16);

            RijndaelManaged aes = new RijndaelManaged();
            aes.BlockSize = 128;
            aes.KeySize = 256;
            aes.Padding = PaddingMode.None;

            // create a buffer for the raw data
            rawDataArr = new byte[ encData.Length ];

            MemoryStream ms = new MemoryStream(rawDataArr);
            ICryptoTransform cryptTrans = aes.CreateDecryptor( keKey, iv );
            CryptoStream cs = new CryptoStream(ms, cryptTrans, CryptoStreamMode.Write);
            cs.Write( encData, 0, encData.Length );
            cs.Close();


            Xom.Trace(XomAreaName.cryptomgr, LogLevel.L_LOW, "(CryptoMgr::DecryptoWithKEK):  Raw Key Length = " + rawDataArr.Length );

        }

        public static bool GetCurrentUserKeyFromUODB(String gamerTag, out byte[] rawKey)
        {
            UInt64 userPuid = 0;
            Int32 keyEncKeyVersion = 0;
            Int32 keyVersion = 0;
            byte[] iv = null;
            byte[] key = null;

            rawKey = null;

            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                ws.StoredProc = "p_askdc_get_principal";
                ws.SetHashVal(gamerTag);
                ws.AddParameter("@vc_name", gamerTag);
                ws.AddParameter("@f_only_xenon_keys", 1);
                using (WstDataReader reader = ws.Execute())
                {
                    if (reader.RecordsAffected > 1)
                    {
                        // Warn that there's more than 1 key that was found
                        Xom.NtEvent(XEvent.Id.CRYPTO_TOO_MANY_USER_KEYS, "There were multiple keys returned for user gamertag: " + gamerTag);
                    }
                    if (reader.Read())
                    {
                        userPuid = (ulong)reader.GetInt64(0);
                        keyEncKeyVersion = reader.GetInt32(1);
                        keyVersion = reader.GetInt32(2);
                        iv = WSClient.GetBytes(reader, "bin_iv");
                        key = WSClient.GetBytes(reader, "bin_key");
                    }
                    else
                    {
                        // Failure to read or 0 rows affected
                        Xom.NtEvent(XEvent.Id.CRYPTO_FAILED_GET_USER_KEYS, "Could not read result from p_askdc_get_principal.");
                    }
                }

                if (userPuid != 0)
                {
                    // Successfully returned from stored proc
                    DecryptWithKEK(keyEncKeyVersion, iv, key, out rawKey);
                    return true;
                }

                return false;
            }
        }

        public static void GenPPAforDBWrp( string GamerTag, byte[]rawKey, out byte [] SPPA, out byte [] PPA )
        {
            m_cryptoWrp.GenPPAforDBWrp(GamerTag, rawKey, out SPPA, out PPA);
        }
        public static byte [] DecryptWithMasterKeyWrp (uint masterkeyver, uint encPasswordLength, byte[] encPassword)
        {
            return m_cryptoWrp.DecryptWithMasterKeyWrp(masterkeyver, encPasswordLength, encPassword);
        }

        public static int GetKeyVersion()
        {
            return Config.GetIntSetting(Setting.crypto_serviceKeyVersion);
        }
    }

    public static class AesUtil
    {
        public static void Encrypt(byte[] plainText, byte[] key, byte[] iv, out byte[] cipherText)
        {
            // check arguments
            if ( plainText == null || plainText.Length <= 0 )
            {
                throw new ArgumentNullException("plainText");
            }

            if ( key == null || key.Length <= 0 )
            {
                throw new ArgumentNullException("key");
            }

            if ( iv == null || iv.Length <= 0 )
            {
                throw new ArgumentNullException("iv");
            }

            cipherText = null;

            // declare the streams used to encrypt to an in-memory array of bytes
            MemoryStream ms = null;
            CryptoStream cs = null;

            // declare the RijndaelManaged object used to encrypt the data
            RijndaelManaged aes = null;

            try
            {
                // create a RijndaelManaged object with the specified key and iv
                aes = new RijndaelManaged();
                aes.Key = key;
                aes.IV = iv;

                // create an encryptor to perform the stream transform.
                ICryptoTransform cryptoXform = aes.CreateEncryptor(aes.Key, aes.IV);

                // create the streams used for encryption.
                ms = new MemoryStream();
                cs = new CryptoStream(ms, cryptoXform, CryptoStreamMode.Write);

                // write all data to the stream.
                cs.Write(plainText, 0, plainText.Length);
                cs.FlushFinalBlock();
            }
            finally
            {
                if ( cs != null )
                {
                    cs.Close();
                }

                if ( ms != null )
                {
                    ms.Close();
                }

                // clear the RijndaelManaged object
                if ( aes != null )
                {
                    aes.Clear();
                }
            }

            // return the encrypted bytes from the memory stream
            cipherText = ms.ToArray();
        }

        public static void Encrypt(string plainText, byte[] key, byte[] iv, out byte[] cipherText)
        {
            // check arguments
            if ( plainText == null || plainText.Length <= 0 )
            {
                throw new ArgumentNullException("plainText");
            }

            if ( key == null || key.Length <= 0 )
            {
                throw new ArgumentNullException("key");
            }

            if ( iv == null || iv.Length <= 0 )
            {
                throw new ArgumentNullException("iv");
            }

            cipherText = null;

            // declare the streams used to encrypt to an in-memory array of bytes
            MemoryStream ms = null;
            CryptoStream cs = null;
            StreamWriter sw = null;

            // declare the RijndaelManaged object used to encrypt the data
            RijndaelManaged aes = null;

            try
            {
                // create a RijndaelManaged object with the specified key and iv
                aes = new RijndaelManaged();
                aes.Key = key;
                aes.IV = iv;

                // Create a decrytor to perform the stream transform.
                ICryptoTransform cryptoXform = aes.CreateEncryptor(aes.Key, aes.IV);

                // Create the streams used for encryption.
                ms = new MemoryStream();
                cs = new CryptoStream(ms, cryptoXform, CryptoStreamMode.Write);
                sw = new StreamWriter(cs);

                //Write all data to the stream.
                sw.Write(plainText);
                sw.Close();

            }
            finally
            {
                if ( sw != null )
                {
                    sw.Close();
                }

                if ( cs != null )
                {
                    cs.Close();
                }

                if ( ms != null )
                {
                    ms.Close();
                }

                // clear the RijndaelManaged object
                if ( aes != null )
                {
                    aes.Clear();
                }
            }

            // return the encrypted bytes from the memory stream
            cipherText = ms.ToArray();
        }

        public static void Decrypt(byte[] cipherText, byte[] key, byte[] iv, out string plainText)
        {
            // check arguments
            if ( cipherText == null || cipherText.Length <= 0 )
            {
                throw new ArgumentNullException("cipherText");
            }

            if ( key == null || key.Length <= 0 )
            {
                throw new ArgumentNullException("key");
            }

            if ( iv == null || iv.Length <= 0 )
            {
                throw new ArgumentNullException("iv");
            }

            plainText = null;

            // declare the streams used to encrypt to an in-memory array of bytes
            MemoryStream ms = null;
            CryptoStream cs = null;
            StreamReader sr = null;

            // declare the RijndaelManaged object used to encrypt the data
            RijndaelManaged aes = null;

            try
            {
                // create a RijndaelManaged object with the specified key and iv
                aes = new RijndaelManaged();
                aes.Key = key;
                aes.IV = iv;
                aes.Padding = PaddingMode.PKCS7;

                // Create a decrytor to perform the stream transform.
                ICryptoTransform cryptoXform = aes.CreateDecryptor(aes.Key, aes.IV);

                // Create the streams used for encryption.
                ms = new MemoryStream(cipherText);
                cs = new CryptoStream(ms, cryptoXform, CryptoStreamMode.Read);
                sr = new StreamReader(cs);

                // Read all data from the stream.
                plainText = sr.ReadToEnd();
            }
            finally
            {
                if ( sr != null )
                {
                    sr.Close();
                }

                if ( cs != null )
                {
                    cs.Close();
                }

                if ( ms != null )
                {
                    ms.Close();
                }

                // clear the RijndaelManaged object
                if ( aes != null )
                {
                    aes.Clear();
                }
            }
        }

        public static void Decrypt(byte[] cipherText, byte[] key, byte[] iv, out byte[] plainText)
        {
            // check arguments
            if ( cipherText == null || cipherText.Length <= 0 )
            {
                throw new ArgumentNullException("cipherText");
            }

            if ( key == null || key.Length <= 0 )
            {
                throw new ArgumentNullException("key");
            }

            if ( iv == null || iv.Length <= 0 )
            {
                throw new ArgumentNullException("iv");
            }

            plainText = null;

            // declare the streams used to encrypt to an in-memory array of bytes
            MemoryStream ms = null;
            CryptoStream cs = null;
            StreamReader sr = null;

            // declare the RijndaelManaged object used to encrypt the data
            RijndaelManaged aes = null;

            try
            {
                // create a RijndaelManaged object with the specified key and iv
                aes = new RijndaelManaged();
                aes.Key = key;
                aes.IV = iv;
                aes.Padding = PaddingMode.PKCS7;

                // Create a decrytor to perform the stream transform.
                ICryptoTransform cryptoXform = aes.CreateDecryptor(aes.Key, aes.IV);

                // Create the streams used for encryption.
                ms = new MemoryStream(cipherText);
                cs = new CryptoStream(ms, cryptoXform, CryptoStreamMode.Read);

                MemoryStream outMs = new MemoryStream();

                byte[] buf = new byte[22];

                for (;;)
                {
                    int bytesRead = cs.Read(buf, 0, buf.Length);
                    if ( bytesRead == 0 )
                    {
                        break;
                    }

                    outMs.Write(buf, 0, bytesRead);
                }

                plainText = outMs.ToArray();
            }
            finally
            {
                if ( sr != null )
                {
                    sr.Close();
                }

                if ( cs != null )
                {
                    cs.Close();
                }

                if ( ms != null )
                {
                    ms.Close();
                }

                // clear the RijndaelManaged object
                if ( aes != null )
                {
                    aes.Clear();
                }
            }
        }
    }
}


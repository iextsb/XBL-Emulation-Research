///
///  CryptoTools.cs :  Implementation of CryptoTools class.  Handles cryptography on
///     Xbox Live system.
///
///  Date:  April 6/2004
///  Dev:  lohab
///  Copyright (c) Microsoft Corporation.  All rights reserved.
///

using System;
using System.Text;
using System.Runtime.InteropServices;
using System.IO;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Collections;
using STF.common.service;
using STF.common.mgmt;

[assembly: XomAreaDefinition(XomAreaName.cryptotools)]

namespace STF.common.crypto
{
    /// <summary>
    /// WIN32 Crypto API:  Unmanaged code extensions necessary for key management.
    /// </summary>
    /// NOTE:  Add more functions when deemed necessary.
    public class CryptoApi
    {
        #region Crypto API imports

        private const uint ALG_CLASS_HASH = (4 << 13);
        private const uint ALG_TYPE_ANY = (0);
        private const uint ALG_CLASS_DATA_ENCRYPT = (3 << 13);
        private const uint ALG_TYPE_STREAM = (4 << 9);
        private const uint ALG_TYPE_BLOCK = (3 << 9);

        private const uint ALG_SID_DES = 1;
        private const uint ALG_SID_RC4 = 1;
        private const uint ALG_SID_RC2 = 2;
        private const uint ALG_SID_MD5 = 3;
        private const uint ALG_SID_3DES = 3;
        private const uint ALG_SID_SHA1= 4;

        public const string MS_DEF_PROV = "Microsoft Base Cryptographic Provider v1.0";
        public const string MS_ENHANCED_PROV = "Microsoft Enhanced Cryptographic Provider v1.0";

        public const uint PROV_RSA_FULL = 1;

        // dwFlags definitions for CryptAcquireContext

        public const uint CRYPT_VERIFYCONTEXT   = 0xF0000000;
        public const uint CRYPT_NEWKEYSET       = 0x00000008;
        public const uint CRYPT_DELETEKEYSET    = 0x00000010;
        public const uint CRYPT_MACHINE_KEYSET  = 0x00000020;
        public const uint CRYPT_SILENT          = 0x00000040;


        public static readonly uint CALG_SHA1= (ALG_CLASS_HASH | ALG_TYPE_ANY | ALG_SID_SHA1);
        public static readonly uint CALG_MD5 = (ALG_CLASS_HASH | ALG_TYPE_ANY | ALG_SID_MD5);
        public static readonly uint CALG_DES = (ALG_CLASS_DATA_ENCRYPT | ALG_TYPE_BLOCK | ALG_SID_DES);
        public static readonly uint CALG_RC2 = (ALG_CLASS_DATA_ENCRYPT | ALG_TYPE_BLOCK | ALG_SID_RC2);
        public static readonly uint CALG_RC4 = (ALG_CLASS_DATA_ENCRYPT | ALG_TYPE_STREAM| ALG_SID_RC4);
        public static readonly uint CALG_3DES= (ALG_CLASS_DATA_ENCRYPT | ALG_TYPE_BLOCK | ALG_SID_3DES);

        // Use these dlls for all other pcs and servers
        const string CryptDll = "advapi32.dll";
        const string KernelDll = "kernel32.dll";

        [DllImport(CryptDll, CharSet = CharSet.Unicode)]
        public static extern bool CryptAcquireContext(  ref IntPtr phProv,
            string pszContainer,
            string pszProvider,
            uint dwProvType,
            uint dwFlags);

        [DllImport(CryptDll)]
        public static extern bool CryptReleaseContext(  IntPtr hProv,
            uint dwFlags);

        [DllImport(CryptDll)]
        public static extern bool CryptEncrypt( IntPtr hKey,
            IntPtr hHash,
            bool Final,
            uint dwFlags,
            byte[] pbData,
            ref uint pdwDataLen,
            uint dwBufLen);

        [DllImport(CryptDll)]
        public static extern bool CryptDecrypt( IntPtr hKey,
            IntPtr hHash,
            bool Final,
            uint dwFlags,
            byte[] pbData,
            ref uint pdwDataLen);


        [DllImport(CryptDll)]
        public static extern bool CryptImportKey( IntPtr hProv,
            byte[] pbData,
            uint dwDataLen,
            IntPtr hPubKey,
            uint dwFlags,
            ref IntPtr phKey );


        [DllImport(CryptDll)]
        public static extern bool CryptExportKey( IntPtr hKey,
            IntPtr hExpKey,
            uint dwBlobType,
            uint dwFlags,
            byte[] pbData,
            ref uint pdwDataLen );


        [DllImport(CryptDll)]
        public static extern bool CryptDestroyKey( IntPtr hKey );


        [DllImport(CryptDll)]
        public static extern bool CryptGetUserKey( IntPtr hProv,
            uint dwKeySpec,
            ref IntPtr hKey) ;

        [DllImport(CryptDll)]
        public static extern bool CryptCreateHash( IntPtr hProv,
            uint algId,
            IntPtr hKey,
            uint flags,
            ref IntPtr hHash) ;

        [DllImport(CryptDll)]
        public static extern bool CryptHashData( IntPtr hHash,
            byte[] data,
            uint dataLength,
            uint flags);

        [DllImport(CryptDll)]
        public static extern bool CryptDeriveKey( IntPtr hProv,
            uint algId,
            IntPtr hHash,
            uint flags,
            ref IntPtr hKey) ;

        [DllImport(CryptDll)]
        public static extern bool CryptDestroyHash( IntPtr hHash );

        #endregion

        #region Error reporting imports

        public const uint NTE_BAD_UID                    = 0x80090001;
        public const uint NTE_BAD_HASH                   = 0x80090002;
        public const uint NTE_BAD_KEY                    = 0x80090003;
        public const uint NTE_BAD_LEN                    = 0x80090004;
        public const uint NTE_BAD_DATA                   = 0x80090005;
        public const uint NTE_BAD_SIGNATURE              = 0x80090006;
        public const uint NTE_BAD_VER                    = 0x80090007;
        public const uint NTE_BAD_ALGID                  = 0x80090008;
        public const uint NTE_BAD_FLAGS                  = 0x80090009;
        public const uint NTE_BAD_TYPE                   = 0x8009000A;
        public const uint NTE_BAD_KEY_STATE              = 0x8009000B;
        public const uint NTE_BAD_HASH_STATE             = 0x8009000C;
        public const uint NTE_NO_KEY                     = 0x8009000D;
        public const uint NTE_NO_MEMORY                  = 0x8009000E;
        public const uint NTE_EXISTS                     = 0x8009000F;
        public const uint NTE_PERM                       = 0x80090010;
        public const uint NTE_NOT_FOUND                  = 0x80090011;
        public const uint NTE_DOUBLE_ENCRYPT             = 0x80090012;
        public const uint NTE_BAD_PROVIDER               = 0x80090013;
        public const uint NTE_BAD_PROV_TYPE              = 0x80090014;
        public const uint NTE_BAD_PUBLIC_KEY             = 0x80090015;
        public const uint NTE_BAD_KEYSET                 = 0x80090016;
        public const uint NTE_PROV_TYPE_NOT_DEF          = 0x80090017;
        public const uint NTE_PROV_TYPE_ENTRY_BAD        = 0x80090018;
        public const uint NTE_KEYSET_NOT_DEF             = 0x80090019;
        public const uint NTE_KEYSET_ENTRY_BAD           = 0x8009001A;
        public const uint NTE_PROV_TYPE_NO_MATCH         = 0x8009001B;
        public const uint NTE_SIGNATURE_FILE_BAD         = 0x8009001C;
        public const uint NTE_PROV_DLL_NOT_FOUND         = 0x8009001E;
        public const uint NTE_BAD_KEYSET_PARAM           = 0x8009001F;
        public const uint NTE_FAIL                       = 0x80090020;
        public const uint NTE_SYS_ERR                    = 0x80090021;
        public const uint NTE_SILENT_CONTEXT             = 0x80090022;
        public const uint NTE_TOKEN_KEYSET_STORAGE_FULL  = 0x80090023;
        public const uint NTE_TEMPORARY_PROFILE          = 0x80090024;
        public const uint NTE_FIXEDPARAMETER             = 0x80090025;

        [DllImport(KernelDll)]
        public static extern uint GetLastError();

        #endregion
    }

    public class CryptoException: Exception
    {
        public CryptoException(string message) : base(message)
        {
        }

        public CryptoException(string message, Exception innerException) : base(message, innerException)
        {
        }

        public CryptoException( uint eventId, string message) : base(message)
        {
            //LogEvent(eventId, new StringBuilder(message));
        }

        public CryptoException( uint eventId, string message, Exception innerException) : base(message, innerException)
        {
            //LogEvent(eventId, message, null, innerException);
        }

        public const uint CRYPTO_GENERAL_ERROR_EVENT = 0xC000C69E;//XEvent.Id.CRYPTO_GENERAL_ERROR;
    }

    /// <summary>
    /// CryptoTools:  Cryptography tools and methods to make managing crypto32 and managed code crypto more usable.
    /// </summary>
    public class CryptoTools
    {
        public CryptoTools()
        {
        }

        /// <summary>
        /// GenerateRandomEncryptedKey:  Creates a random key and en
        /// </summary>
        /// <param name="keySize">Size of the key to generate.</param>
        /// <param name="publicMasterKeyFileName">File name that carries the public master key file.</param>
        /// <param name="masterKeyVersion">out -- returns the master key version from the file.</param>
        /// <returns></returns>
        public byte[] GenerateRandomEncryptedKey( uint keySize, string publicMasterKeyFileName, ref uint masterKeyVersion )
        {
            byte[] randomKey = null;
            byte[] encryptedKey = null;

            // make sure the size is greater than 0
            if ( keySize == 0 )
            {
                return null;
            }

            try
            {
                int bytesRead = -1;
                byte[] fileData = null;
                byte[] keyBlob = null;

                // create the random key array.
                randomKey = GenerateRandomBytes( keySize );

                // --------------------

                // get the public master key.
                using (FileStream pubMasterKeyFile = new FileStream( publicMasterKeyFileName, FileMode.Open, FileAccess.Read ))
                {

                    // read the file data.
                    fileData = new byte[ pubMasterKeyFile.Length ];

                    // read all the data out at once.
                    bytesRead = pubMasterKeyFile.Read( fileData, 0, (int)pubMasterKeyFile.Length );

                    if ( ! ReadPublicKeyFile( fileData, ref masterKeyVersion, ref keyBlob ) )
                    {
                        throw new CryptoException("Failed for read public key file.");
                    }
                }

                // --------------------
                encryptedKey = RSA_Encrypt( randomKey, keyBlob, masterKeyVersion );

            }
            catch ( CryptoException ce )
            {
                Xom.Trace(XomAreaName.cryptotools, LogLevel.L_ERROR,
                    "CryptoTools::GenerateRandomEncryptedKey: (ERROR)  "  + ce.ToString() );
                throw;
            }
            catch (Exception e)
            {
                Xom.Trace(XomAreaName.cryptotools, LogLevel.L_ERROR,
                    "CryptoTools::GenerateRandomEncryptedKey: (ERROR)  "  + e.ToString() );
                throw new CryptoException( CryptoException.CRYPTO_GENERAL_ERROR_EVENT,
                    "CryptoTools::GenerateRandomEncryptedKey: (ERROR)  "  + e.Message,
                    e );
            }

            return encryptedKey;
        }

        /// <summary>
        /// RSA_Encrypt:  Does RSA encryption using the public key.
        /// </summary>
        /// <param name="rawData">data to be encrypted.</param>
        /// <param name="publicKeyBlob">Public key blob to import into CSP for encryption.</param>
        /// <param name="keyVersion">Version of the RSA key to use.</param>
        /// <returns>Encrypted binary array of raw data.</returns>
        /// <exception>Thrown if some error occurs with the encryption.  Details are in the message body.</exception>
        public byte[] RSA_Encrypt( byte[] rawData, byte[] publicKeyBlob, uint keyVersion )
        {
            byte[] encryptedKey = null;
            bool createdNewKeySet = false;
            HResult hr = 0;
            uint dataLength = 0;

            IntPtr hProv = IntPtr.Zero;
            IntPtr hKey = IntPtr.Zero;

            try
            {
                // ensure the key size.
                if ( rawData.Length >= c_masterKeySize )
                {
                    throw new CryptoException( "Invalid Key Size." );
                }

                // acquire context with the provider of the master key.
                if ( !CryptoApi.CryptAcquireContext( ref hProv,
                    c_cspContainerName + keyVersion,
                    CryptoApi.MS_ENHANCED_PROV,
                    CryptoApi.PROV_RSA_FULL,
                    CryptoApi.CRYPT_MACHINE_KEYSET )
                    )
                {
                    hr = CryptoApi.GetLastError();

                    // if not keyset exists we can create one.
                    if ( hr == CryptoApi.NTE_BAD_KEYSET )
                    {
                        if ( !CryptoApi.CryptAcquireContext( ref hProv,
                            c_cspContainerName + keyVersion,
                            CryptoApi.MS_ENHANCED_PROV,
                            CryptoApi.PROV_RSA_FULL,
                            CryptoApi.CRYPT_MACHINE_KEYSET | CryptoApi.CRYPT_NEWKEYSET )
                            )
                        {
                            hr = CryptoApi.GetLastError();
                            throw new CryptoException( "Failed CryptAcquireContext with Win32 Error = " + hr );
                        }
                        createdNewKeySet = true;
                    }
                    else
                    {
                        throw new CryptoException( "Failed CryptAcquireContext with Win32 Error = " + hr );
                    }

                }

                // make sure we have a provider.
                if ( hProv == IntPtr.Zero )
                {
                    throw new CryptoException( "Received a NULL provider.  This should be impossible, something is corrupted.  Please investigate." );
                }

                // import the public key.
                if(! CryptoApi.CryptImportKey( hProv,
                    publicKeyBlob,
                    (uint)publicKeyBlob.Length,
                    IntPtr.Zero,
                    0,
                    ref hKey))
                {
                    hr = CryptoApi.GetLastError();
                    throw new CryptoException( "Failed CryptImportKey with Win32 Error = " + hr );
                }

                // ensure we have a key handle.
                if ( hKey == IntPtr.Zero )
                {
                    throw new CryptoException( "Received a NULL handle for our imported key.  This should be impossible, something is corrupted.  Please investigate." );
                }

                // create our buffer at 256 bytes.
                encryptedKey = new byte[ c_masterKeySize ];
                dataLength = (uint)rawData.Length;
                rawData.CopyTo( encryptedKey, 0 );

                // perform the encryption.
                if(!CryptoApi.CryptEncrypt( hKey,
                    IntPtr.Zero,
                    true,
                    0,
                    encryptedKey,
                    ref dataLength,
                    (uint)encryptedKey.Length )
                    )
                {
                    hr = CryptoApi.GetLastError();
                    throw new CryptoException( "Failed Encryption with Win32 Error = " + hr );
                }

            }
            catch ( CryptoException ce )
            {
                Xom.Trace(XomAreaName.cryptotools, LogLevel.L_ERROR,
                    "CryptoTools::EncryptWithMasterKey: (ERROR)  "  + ce.ToString() );
                throw;
            }
            catch (Exception e)
            {
                Xom.Trace(XomAreaName.cryptotools, LogLevel.L_ERROR,
                    "CryptoTools::EncryptWithMasterKey: (ERROR)  "  + e.ToString() );
                throw new CryptoException( CryptoException.CRYPTO_GENERAL_ERROR_EVENT,
                    "CryptoTools::EncryptWithMasterKey: (ERROR)  "  + e.Message,
                    e );
            }
            finally
            {
                // destroy the key if it exists.
                if ( hKey != IntPtr.Zero )
                {
                    CryptoApi.CryptDestroyKey(hKey);
                }

                // release the provider if it exists.
                if ( hProv != IntPtr.Zero )
                {
                    CryptoApi.CryptReleaseContext( hProv, 0 );
                }

                // if we created a new keyset we don't need it anymore.
                if ( createdNewKeySet )
                {
                    CryptoApi.CryptAcquireContext( ref hProv,
                        c_cspContainerName + keyVersion,
                        CryptoApi.MS_ENHANCED_PROV,
                        CryptoApi.PROV_RSA_FULL,
                        CryptoApi.CRYPT_MACHINE_KEYSET | CryptoApi.CRYPT_DELETEKEYSET
                        );

                    // release the provider.
                    CryptoApi.CryptReleaseContext( hProv, 0 );

                }

            }

            return encryptedKey;
        }

        /// <summary>
        /// GetSymmetricKey:  Gets special symmetric key... it's a surprise ;)
        /// </summary>
        /// <param name="hProv">Handle to the correct provider.</param>
        /// <param name="hSymKey">handle for the symmetric key.</param>
        public static bool GetSymmetricKey ( IntPtr hProv, ref IntPtr hSymKey )
        {
            bool result = false;
            IntPtr hHash = IntPtr.Zero;

            // make sure the provider isnt' a waste of time.
            if ( hProv == IntPtr.Zero )
            {
                throw new CryptoException( "CryptoTools::GetSymmetricKey:  Key Provider is invalid." );
            }

            try
            {
                hSymKey = IntPtr.Zero;

                // create the hash object
                if(!CryptoApi.CryptCreateHash( hProv,
                                     CryptoApi.CALG_SHA1,
                                     IntPtr.Zero,
                                     0,
                                     ref hHash ) )
                {
                    uint err = CryptoApi.GetLastError();
                    throw new CryptoException( "Error during CryptCreateHash!  Error = " + err.ToString("X") + ".\r\n" );
                }

                // Hash the password
                if(!CryptoApi.CryptHashData(
                    hHash,
                    System.Text.ASCIIEncoding.ASCII.GetBytes( c_MKSymKey ),
                    (uint)c_MKSymKey.Length,
                    0))
                {
                    uint err = CryptoApi.GetLastError();
                    throw new CryptoException( "Error during CryptHashData!  Error = " + err.ToString("X") + ".\r\n" );
                }

                // Create a session key based on the hash of the password.
                if(!CryptoApi.CryptDeriveKey(
                    hProv,
                    CryptoApi.CALG_3DES,
                    hHash,
                    0,
                    ref hSymKey))
                {
                    uint err = CryptoApi.GetLastError();
                    throw new CryptoException( "Error during CryptDeriveKey!  Error = " + err.ToString("X") + ".\r\n" );
                }

                result = true;
            }
            catch ( CryptoException ce )
            {
                Xom.Trace(XomAreaName.cryptotools, LogLevel.L_ERROR,
                    "CryptoTools::GetSymmetricKey: (ERROR)  "  + ce.ToString() );
                throw;
            }
            catch ( Exception e )
            {
                Xom.Trace(XomAreaName.cryptotools, LogLevel.L_ERROR,
                    "CryptoTools::GetSymmetricKey: (ERROR)  "  + e.ToString() );
                throw new CryptoException( CryptoException.CRYPTO_GENERAL_ERROR_EVENT,
                    "CryptoTools::GetSymmetricKey: (ERROR)  "  + e.Message,
                    e );
            }
            finally
            {
                if( hHash != IntPtr.Zero )
                {
                    CryptoApi.CryptDestroyHash(hHash);
                }
            }

            return result;
        }

        /// <summary>
        /// GenerateRandomBytes:  Generates an array of crypto safe random bytes.
        /// </summary>
        /// <param name="size">Size of array to return.</param>
        /// <returns></returns>
        public static byte[] GenerateRandomBytes( uint size )
        {
            byte[] randomKey = null;

            try
            {
                //check the size.
                if ( size < 1 )
                {
                    throw new Exception("The requested array size is invalid.  It must be > 0.");
                }

                // create the random key array.
                randomKey = new byte[ size ];
                RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider();

                // get our new random key.
                rng.GetBytes( randomKey );

            }
            catch ( CryptoException ce )
            {
                Xom.Trace(XomAreaName.cryptotools, LogLevel.L_ERROR,
                    "CryptoTools::GenerateRandomBytes: (ERROR)  "  + ce.ToString() );
                randomKey = null;
            }
            catch (Exception e)
            {
                Xom.Trace(XomAreaName.cryptotools, LogLevel.L_ERROR,
                    "CryptoTools::GenerateRandomBytes: (ERROR)  "  + e.ToString() );
                randomKey = null;
            }

            return randomKey;
        }

        /// <summary>
        /// ReadPublicKeyFile:  Reads Xbox Live Key Files
        /// </summary>
        /// <param name="publicKeyFileData">File blob</param>
        /// <param name="keyVersion">Key version of the file.</param>
        /// <param name="Key Blob">The Key blob to be imported.</param>
        /// <returns>True if successfully read.</returns>
        public static bool ReadPublicKeyFile( byte[] publicKeyFileData, ref uint keyVersion, ref byte[] keyBlob )
        {
            bool result = true;

            try
            {
                if ( publicKeyFileData == null )
                {
                    result = false;
                    throw new Exception("No public key file data provided." );
                }

                MemoryStream ms = new MemoryStream( publicKeyFileData );
                BinaryReader br = new BinaryReader( ms );

                keyVersion = br.ReadUInt32();

                // read the rest of the buffer into the blob.
                keyBlob = br.ReadBytes( publicKeyFileData.Length - (int)c_keyVersionSize );
            }
            catch (Exception e)
            {
                // TODO:  add proper logging code here.
                Xom.Trace(XomAreaName.cryptotools, LogLevel.L_ERROR,
                    "CryptoTools::ReadPublicKeyFile: (ERROR)  "  + e.ToString() );
            }

            return result;
        }

        // constants
        protected const uint    c_publicKeyMagic    = 0x31415352;
        protected const uint    c_privateKeyMagic   = 0x32415352;
        protected const uint    c_ExponentSize      = 4;

        protected const uint    c_keyVersionSize    = 4;            // key versions are 4 bytes big.
        protected const string  c_MKSymKey          = "XOCryptGenRandom failed!";
        public    const string  c_cspContainerName  = "XOMasterKey";
        public    const uint    c_masterKeySize     = 256;


    }
}

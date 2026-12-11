using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Runtime.InteropServices;



public enum CertStoreName
{
    MY,
    ROOT,
    TRUST,
    CA
}
public class CertStoreUtil
{
    const uint X509_ASN_ENCODING = 0x00000001;
    const int CERT_STORE_ADD_REPLACE_EXISTING = 3;

    #region P/Invoke Interop
    private static int CERT_STORE_PROV_SYSTEM = 10;
    //private static int CERT_SYSTEM_STORE_CURRENT_USER = (1 << 16);
    private static int CERT_SYSTEM_STORE_LOCAL_MACHINE = (2 << 16);

    [DllImport("CRYPT32", EntryPoint = "CertOpenStore", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr CertOpenStore(int storeProvider, int encodingType, int hcryptProv, int flags, string pvPara);

    [DllImport("CRYPT32", EntryPoint = "CertEnumCertificatesInStore", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr CertEnumCertificatesInStore(IntPtr storeProvider, IntPtr prevCertContext);

    [DllImport("CRYPT32", EntryPoint = "CertCloseStore", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool CertCloseStore(IntPtr storeProvider, int flags);

    [DllImport("CRYPT32", EntryPoint = "CertCreateCertificateContext", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern IntPtr CertCreateCertificateContext(
        [In] uint dwCertEncodingType,
        [In] byte[] pbCertEncoded,
        [In] uint cbCertEncoded);

    [DllImport("crypt32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    internal static extern bool CertAddCertificateContextToStore(
        [In] IntPtr hCertStore, 
        [In] IntPtr pCertContext, 
        [In] uint dwAddDisposition, 
        [In, Out] IntPtr ppStoreContext);
                        
    #endregion


    public string ComputerName { get; set; }

    private readonly bool isLocalMachine;
    public CertStoreUtil(string machineName)
    {
        ComputerName = machineName;
        if (machineName == string.Empty)
        {
            isLocalMachine = true;
        }
        else
        {
            isLocalMachine = string.Compare(ComputerName, Environment.MachineName, true) == 0 ? true : false;
        }
    }    
    
    public X509Certificate2Collection GetCertificates(CertStoreName storeName)
    {
        X509Certificate2Collection collectionToReturn = null;
        string givenStoreName = GetStoreName(storeName);

        if (givenStoreName == string.Empty)
        {
            throw new Exception("Invalid Store Name");
        }

        if (isLocalMachine)
        {
            X509Store store = new X509Store(givenStoreName, StoreLocation.LocalMachine);
            try
            {
                store.Open(OpenFlags.ReadOnly);
            }
            catch (Exception ex)
            {
                throw new Exception("Error opening certificate store", ex);
            }
            collectionToReturn = store.Certificates;
        }
        else
        {
            try
            {
                IntPtr storeHandle = CertOpenStore(CERT_STORE_PROV_SYSTEM, 0, 0, CERT_SYSTEM_STORE_LOCAL_MACHINE, string.Format(@"\\{0}\{1}", ComputerName, givenStoreName));
                if (storeHandle == IntPtr.Zero)
                {
                    throw new Exception(string.Format("Cannot connect to remote machine: {0}", ComputerName));
                }

                IntPtr currentCertContext = IntPtr.Zero;
                collectionToReturn = new X509Certificate2Collection();
                do
                {
                    currentCertContext = CertEnumCertificatesInStore(storeHandle, currentCertContext);
                    if (currentCertContext != IntPtr.Zero)
                    {
                        collectionToReturn.Add(new X509Certificate2(currentCertContext));
                    }
                }
                while (currentCertContext != (IntPtr)0);

                CertCloseStore(storeHandle, 0);
            }
            catch (Exception ex)
            {
                throw new Exception("Error opening Certificate Store", ex);
            }
        }

        return collectionToReturn;
    }

    public X509Certificate2Collection GetCertificate(CertStoreName storeName, string findValue, X509FindType findtype)
    {
        string givenStoreName = GetStoreName(storeName);
        X509Certificate2Collection certsCollection = null;

        if (givenStoreName == string.Empty)
        {
            throw new Exception("Invalid Store Name");
        }

        if (isLocalMachine)
        {
            X509Store store = new X509Store(givenStoreName, StoreLocation.LocalMachine);
            store.Open(OpenFlags.ReadOnly);
            certsCollection = store.Certificates.Find(findtype, findValue, false);

            store.Close();
        }

        return certsCollection;
    }

    public bool addCertFromFile(CertStoreName storeName, X509Certificate2 cert)
    {

        string givenStoreName = GetStoreName(storeName);

        if (givenStoreName == string.Empty)
        {
            throw new Exception("Invalid Store Name");
        }

        if (isLocalMachine)
        {
            X509Store store = new X509Store(givenStoreName, StoreLocation.LocalMachine);
            try
            {
                store.Open(OpenFlags.ReadWrite);
            }
            catch (Exception ex)
            {
                throw new Exception("Error opening certificate store", ex);
            }

            //store is open, now open the certificate            
            store.Add(cert);
            store.Close();
            return true;
        }
        else
        {
            throw new Exception("Can not use this function to install on a remote machine. Use the remote version of this function");
        }
    }
    
    public bool addCertFromFile(CertStoreName storeName, string certFileFullPath)
    {
        
        string givenStoreName = GetStoreName(storeName);

        if (givenStoreName == string.Empty)
        {
            throw new Exception("Invalid Store Name");
        }

        
        try
        {
            IntPtr storeHandle = CertOpenStore(CERT_STORE_PROV_SYSTEM, 0, 0, CERT_SYSTEM_STORE_LOCAL_MACHINE, string.Format(@"\\{0}\{1}", ComputerName, givenStoreName));
            if (storeHandle == IntPtr.Zero)
            {
                throw new Exception(string.Format("Cannot connect to remote machine: {0}", ComputerName));
            }                        
            //the store is now open, so grab the certfile
            FileInfo fileinfo = new FileInfo(certFileFullPath);
            BinaryReader br = new BinaryReader(fileinfo.OpenRead());
            byte[] Bytes = new byte[fileinfo.Length];
            br.Read(Bytes, 0, (int)fileinfo.Length);
            br.Close();               

            //create the certificate context from the byte stream
            IntPtr contextHandle = CertCreateCertificateContext(X509_ASN_ENCODING, Bytes, Convert.ToUInt32(Bytes.Length));

            if (contextHandle == IntPtr.Zero)
            {
                throw new Exception("unable to open create certificate context");
            }

            //now install it
            CertAddCertificateContextToStore(storeHandle, contextHandle, Convert.ToUInt32(CERT_STORE_ADD_REPLACE_EXISTING), IntPtr.Zero);

            //close the store
            CertCloseStore(storeHandle, 0);

            return true;
        }
        catch (Exception ex)
        {
            throw new Exception("Failed to install remote certificate with message: " + ex.Message.ToString());
        }    
    }

    private static string GetStoreName(CertStoreName certStoreName)
    {
        string storeName = string.Empty;
        switch (certStoreName)
        {
            case CertStoreName.MY:
                storeName = "My";
                break;

            case CertStoreName.ROOT:
                storeName = "Root";
                break;

            case CertStoreName.CA:
                storeName = "CA";
                break;

            case CertStoreName.TRUST:
                storeName = "Trust";
                break;
        }
        return storeName;
    }  
}
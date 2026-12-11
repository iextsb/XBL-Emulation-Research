using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.WindowsAzure;
using Microsoft.WindowsAzure.StorageClient;
using ServerTestFramework;

using xonline.server.xlfs.common;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    /// <summary>
    /// This class is used to retrieve or upload table data to Azure Storage
    /// </summary>
    public class StorageAccountTableClient : TableClient
    {
        private StorageAccountTableContext _storageAccountContext;

        public StorageAccountTableClient()
        {
        }

        public StorageAccountTableClient(string storageAccount, string storageKey, string cloudBaseAddress)
            : base(storageAccount, storageKey, cloudBaseAddress)
        {
        }

        public StorageAccountTableClient(string accessToken, string cloudBaseAddress)
            : base(accessToken, cloudBaseAddress)
        {
        }

        public StorageAccountTableClient(StorageCredentials storageCredentials, string cloudBaseAddress)
            : base(storageCredentials, cloudBaseAddress)
        {
        }

        protected override void InitializeClient()
        {
            _tableClient = new CloudTableClient(_tableBaseAddress.AbsoluteUri, _storageCredentials);

            _storageAccountContext = new StorageAccountTableContext(
                _tableBaseAddress.AbsoluteUri,
                _storageCredentials);

            _storageAccountContext.RetryPolicy = RetryPolicies.Retry(5, TimeSpan.FromMinutes(1));
        }

        public void CreateIfNotExist()
        {
            if (!_tableClient.DoesTableExist("StorageAccountTableEntry"))
            {
                CloudTableClient.CreateTablesFromModel(
                    typeof(StorageAccountTableContext),
                    _tableBaseAddress.AbsoluteUri,
                    _storageCredentials);
            }
        }

        public void ReCreate()
        {
            _tableClient.DeleteTableIfExist("StorageAccountTableEntry");

            CloudTableClient.CreateTablesFromModel(
                typeof(StorageAccountTableContext),
                _tableBaseAddress.AbsoluteUri,
                _storageCredentials);
        }

        /// <summary>
        /// Wrapper function to protect agains server exceptions. If the table has only been created with no entries
        /// the first Select will throw rather than return a null/empty list. Catch that error and return an empty list
        /// </summary>
        /// <param name="fileEnum">IEnumerable parameter result from query</param>
        /// <returns>IEnumerable.ToList()</returns>
        private static List<StorageAccountTableEntry> GetListFromIEnumerable(IEnumerable<StorageAccountTableEntry> fileEnum)
        {
            List<StorageAccountTableEntry> fileList;
            try
            {
                fileList = fileEnum.ToList();
            }
            catch
            {
                fileList = new List<StorageAccountTableEntry>();
            }

            return fileList;
        }

        public List<StorageAccountTableEntry> Select()
        {
            var allResults = (from p in _storageAccountContext.StorageAccountTableEntry select p).AsTableServiceQuery();

            return GetListFromIEnumerable(allResults);
        }

        public List<StorageAccountTableEntry> SelectStorageAccount(string storageAccountName)
        {
            var allResults = (from p in _storageAccountContext.StorageAccountTableEntry
                             where p.PartitionKey == storageAccountName
                             select p).AsTableServiceQuery();

            return GetListFromIEnumerable(allResults);
        }

        public void AddStorageAccountTableEntry(StorageAccountTableEntry entry)
        {
            _storageAccountContext.AddObject("StorageAccountTableEntry", entry);
            _storageAccountContext.SaveChanges();
        }

        public void UpdateStorageAccountTableEntry(StorageAccountTableEntry entry)
        {
            _storageAccountContext.UpdateObject(entry);
            _storageAccountContext.SaveChanges();
        }

        public void DeleteStorageAccountTableEntry(StorageAccountTableEntry entry)
        {
            _storageAccountContext.DeleteObject(entry);
            _storageAccountContext.SaveChanges();
        }

        public void SafeDeleteStorageAccountTableEntry(StorageAccountTableEntry entry)
        {
            try
            {
                DeleteStorageAccountTableEntry(entry);
            }
            catch (Exception ex)
            {
                Global.RO.Warn(ex.ToString());
            }
        }

        public void ClearTable()
        {
            _tableClient.DeleteTableIfExist("StorageAccountTableEntry");
            do
            {
                System.Threading.Thread.Sleep(5000);
                try
                {
                    CloudTableClient.CreateTablesFromModel(
                        typeof(StorageAccountTableContext),
                        _tableBaseAddress.AbsoluteUri,
                        _storageCredentials);
                }
                catch
                {
                }
            }
            while (!_tableClient.DoesTableExist("StorageAccountTableEntry"));
        }
    }
}

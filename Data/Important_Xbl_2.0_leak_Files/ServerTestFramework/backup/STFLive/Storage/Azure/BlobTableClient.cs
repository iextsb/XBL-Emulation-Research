using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.WindowsAzure;
using Microsoft.WindowsAzure.StorageClient;

using xonline.server.xlfs.common;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    /// <summary>
    /// This class is used to retrieve or upload table data to Azure Storage
    /// </summary>
    public class BlobTableClient : TableClient
    {
        private BlobTableContext _blobContext;

        public BlobTableClient()
        {
        }

        public BlobTableClient(string storageAccount, string storageKey, string cloudBaseAddress)
            : base(storageAccount, storageKey, cloudBaseAddress)
        {
        }

        public BlobTableClient(string accessToken, string cloudBaseAddress)
            : base(accessToken, cloudBaseAddress)
        {
        }

        public BlobTableClient(StorageCredentials storageCredentials, string cloudBaseAddress)
            : base(storageCredentials, cloudBaseAddress)
        {
        }

        public BlobTableClient(StorageAccountInformation storageAccountInformation)
            : base(storageAccountInformation.StorageAccount, storageAccountInformation.StorageKey, storageAccountInformation.CloudBaseAddress)
        {
        }

        protected override void InitializeClient()
        {
            _tableClient = new CloudTableClient(_tableBaseAddress.AbsoluteUri, _storageCredentials);

            _blobContext = new BlobTableContext(
                _tableBaseAddress.AbsoluteUri,
                _storageCredentials);

            _blobContext.RetryPolicy = RetryPolicies.Retry(5, TimeSpan.FromMinutes(1));
        }

        public void CreateIfNotExist()
        {
            if (!_tableClient.DoesTableExist("BlobTableEntry"))
            {
                CloudTableClient.CreateTablesFromModel(
                    typeof(BlobTableContext),
                    _tableBaseAddress.AbsoluteUri,
                    _storageCredentials);
            }
        }

        public void ReCreate()
        {
            _tableClient.DeleteTableIfExist("BlobTableEntry");

            CloudTableClient.CreateTablesFromModel(
                typeof(BlobTableContext),
                _tableBaseAddress.AbsoluteUri,
                _storageCredentials);
        }

        public static string GetRowKey(Guid rowKeyGuid)
        {
            string rowKey = rowKeyGuid.ToString("N");

            return rowKey;
        }

        public static Guid GetGuidFromRowKey(string rowKey)
        {
            Guid rowKeyGuid = new Guid(rowKey);

            return rowKeyGuid;
        }

        /// <summary>
        /// Single location to use for calculating the Blob Path. If the Blob path changes in design
        /// it only needs to be changed here to avoid massive test updates. All tests should use these
        /// functions rather than calculating the path themselves
        /// </summary>
        /// <param name="xuid"></param>
        /// <param name="fileName"></param>
        /// <param name="transactionGuid"></param>
        /// <returns>String BlobPath for BlobStorage</returns>
        public static string GetStoragePath(ulong xuid, string fileName, Guid transactionGuid)
        {
            return GetStoragePath(xuid, fileName, transactionGuid.ToString("N"));
        }

        public static string GetStoragePath(ulong xuid, string fileName, string transactionId)
        {
            return GetStoragePath(xuid.ToString(BlobTableEntry.XuidFormatString), fileName, transactionId);
        }

        public static string GetStoragePath(string xuidString, string fileName, string transactionId)
        {
            string storagePath = string.Format("{0}/{1}.{2}", xuidString, fileName, transactionId);

            return storagePath;
        }

        /// <summary>
        /// Generates an SAS query URL that is equivalent to what the Client FrontDoor would return. 
        /// This URL can be used to directly download a file without needing any managed code
        /// </summary>
        /// <param name="storageUri"></param>
        /// <param name="container"></param>
        /// <param name="xuid"></param>
        /// <param name="fileName"></param>
        /// <param name="transactionId"></param>
        /// <param name="signature"></param>
        /// <returns>URL for direct file access using the provided SAS signature</returns>
        public static string GetSASUrl(string storageUri, string container, ulong xuid, string fileName, string transactionId, string signature)
        {
            return GetSASUrl(storageUri, container, xuid.ToString(BlobTableEntry.XuidFormatString), fileName, transactionId, signature);
        }

        public static string GetSASUrl(string storageUri, string container, string xuid, string fileName, string transactionId, string signature)
        {
            string storagePath = GetStoragePath(xuid, System.Web.HttpUtility.UrlEncode(fileName), transactionId); 
            string sasFileUrl = String.Format("{0}/{1}/{2}{3}",
                storageUri, container, storagePath, signature);

            return sasFileUrl;
        }

        /// <summary>
        /// Wrapper function to protect agains server exceptions. If the table has only been created with no entries
        /// the first Select will throw rather than return a null/empty list. Catch that error and return an empty list
        /// </summary>
        /// <param name="blobEnum">IEnumerable parameter result from query</param>
        /// <returns>IEnumerable.ToList()</returns>
        private static List<BlobTableEntry> GetListFromIEnumerable(IEnumerable<BlobTableEntry> blobEnum)
        {
            List<BlobTableEntry> blobList;
            try
            {
                blobList = blobEnum.ToList();
            }
            catch
            {
                blobList = new List<BlobTableEntry>();
            }

            return blobList;
        }

        public List<BlobTableEntry> Select()
        {
            var allResults = (from p in _blobContext.BlobTableEntry select p).AsTableServiceQuery();

            return GetListFromIEnumerable(allResults);
        }

        public List<BlobTableEntry> SelectBlob(string fileName)
        {
            var allResults = (from p in _blobContext.BlobTableEntry
                             where p.Filename == fileName
                             select p).AsTableServiceQuery();

            return GetListFromIEnumerable(allResults);
        }

        public List<BlobTableEntry> SelectBlob(ulong xuid, string rowKey)
        {
            var allResults = (from p in _blobContext.BlobTableEntry 
                             where p.PartitionKey == xuid.ToString(BlobTableEntry.XuidFormatString)
                                && p.RowKey == rowKey
                             select p).AsTableServiceQuery();

            return GetListFromIEnumerable(allResults);
        }

        public List<BlobTableEntry> SelectXuid(ulong xuid)
        {
            var allResults = (from p in _blobContext.BlobTableEntry
                             where p.PartitionKey == xuid.ToString(BlobTableEntry.XuidFormatString)
                             select p).AsTableServiceQuery();

            return GetListFromIEnumerable(allResults);
        }

        public List<BlobTableEntry> SelectTitle(uint titleid)
        {
            var allResults = (from p in _blobContext.BlobTableEntry
                             where p.TitleId == titleid
                             select p).AsTableServiceQuery();

            return GetListFromIEnumerable(allResults);
        }

        public void AddBlobTableEntry(BlobTableEntry entry)
        {
            _blobContext.AddObject("BlobTableEntry", entry);
            _blobContext.SaveChanges();
        }

        public void UpdateBlobTableEntry(BlobTableEntry entry)
        {
            _blobContext.UpdateObject(entry);
            _blobContext.SaveChanges();
        }

        public void DeleteBlobTableEntry(BlobTableEntry entry)
        {
            _blobContext.DeleteObject(entry);
            _blobContext.SaveChanges();
        }

        public void SafeDeleteBlobTableEntry(BlobTableEntry entry)
        {
            try
            {
                DeleteBlobTableEntry(entry);
            }
            catch (Exception ex)
            {
                Global.RO.Warn(ex.ToString());
            }
        }

        public void ClearTable()
        {
            _tableClient.DeleteTableIfExist("BlobTableEntry");
            do
            {
                System.Threading.Thread.Sleep(5000);
                try
                {
                    CloudTableClient.CreateTablesFromModel(
                        typeof(BlobTableContext),
                        _tableBaseAddress.AbsoluteUri,
                        _storageCredentials);
                }
                catch
                {
                }
            }
            while (!_tableClient.DoesTableExist("BlobTableEntry"));
        }
    }
}

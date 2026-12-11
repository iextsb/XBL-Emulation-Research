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
    public class FileTableClient : TableClient
    {
        private FileTableContext _fileContext;

        public FileTableClient() : base()
        {
        }

        public FileTableClient(string storageAccount, string storageKey, string cloudBaseAddress)
            : base(storageAccount, storageKey, cloudBaseAddress)
        {
        }

        public FileTableClient(string accessToken, string cloudBaseAddress)
            : base(accessToken, cloudBaseAddress)
        {
        }

        public FileTableClient(StorageCredentials storageCredentials, string cloudBaseAddress)
            : base(storageCredentials, cloudBaseAddress)
        {
        }

        protected override void InitializeClient()
        {
            _tableClient = new CloudTableClient(_tableBaseAddress.AbsoluteUri, _storageCredentials);

            _fileContext = new FileTableContext(
                _tableBaseAddress.AbsoluteUri,
                _storageCredentials);

            _fileContext.RetryPolicy = RetryPolicies.Retry(5, TimeSpan.FromMinutes(1));
        }

        public void CreateIfNotExist()
        {
            if (!_tableClient.DoesTableExist("FileTableEntry"))
            {
                CloudTableClient.CreateTablesFromModel(
                    typeof(FileTableContext),
                    _tableBaseAddress.AbsoluteUri,
                    _storageCredentials);
            }
        }

        public void ReCreate()
        {
            _tableClient.DeleteTableIfExist("FileTableEntry");

            CloudTableClient.CreateTablesFromModel(
                typeof(FileTableContext),
                _tableBaseAddress.AbsoluteUri,
                _storageCredentials);
        }

        public static string GetRowKey(uint titleID, string fileName)
        {
            string rowKey = string.Format("{0:X8}:{1}", titleID, fileName);

            return rowKey;
        }

        public static uint GetTitleIDFromRowKey(string rowKey)
        {
            uint titleID = 0;
            string[] rowKeySplit = rowKey.Split(new char[] { ':' });
            if (rowKeySplit.Length > 0)
            {
                // We just don't want it to throw. If it can't parse the default 0 will be returned
                uint.TryParse(rowKeySplit[0], System.Globalization.NumberStyles.HexNumber, null, out titleID);
            }

            return titleID;
        }

        public static string GetFileNameFromRowKey(string rowKey)
        {
            string fileName = "";
            string[] rowKeySplit = rowKey.Split(new char[] { ':' });
            if (rowKeySplit.Length > 1)
            {
                fileName = rowKeySplit[1];
            }

            return fileName;
        }

        /*public static string GetStoragePath(ulong xuid, string fileName)
        {
            string storagePath = string.Format("{0:X16}/{1}", xuid, fileName);

            return storagePath;
        }*/

        /// <summary>
        /// Wrapper function to protect agains server exceptions. If the table has only been created with no entries
        /// the first Select will throw rather than return a null/empty list. Catch that error and return an empty list
        /// </summary>
        /// <param name="fileEnum">IEnumerable parameter result from query</param>
        /// <returns>IEnumerable.ToList()</returns>
        private static List<FileTableEntry> GetListFromIEnumerable(IEnumerable<FileTableEntry> fileEnum)
        {
            List<FileTableEntry> fileList;
            try
            {
                fileList = fileEnum.ToList();
            }
            catch
            {
                fileList = new List<FileTableEntry>();
            }

            return fileList;
        }

        public List<FileTableEntry> Select()
        {
            var allResults = from p in _fileContext.FileTableEntry select p;

            return GetListFromIEnumerable(allResults);
        }

        public List<FileTableEntry> SelectFile(string fileName)
        {
            var allResults = from p in _fileContext.FileTableEntry 
                             where p.Filename == fileName
                             select p;

            return GetListFromIEnumerable(allResults);
        }

        public List<FileTableEntry> SelectFile(ulong xuid, string rowKey)
        {
            var allResults = from p in _fileContext.FileTableEntry 
                             where p.PartitionKey == xuid.ToString("X16")
                                && p.RowKey == rowKey
                             select p;

            return GetListFromIEnumerable(allResults);
        }

        public List<FileTableEntry> SelectTransaction(ulong xuid, string transactionId)
        {
            var allResults = from p in _fileContext.FileTableEntry
                             where p.PartitionKey == xuid.ToString("X16")
                                && p.TransactionId == transactionId
                             select p;

            return GetListFromIEnumerable(allResults);
        }

        public List<FileTableEntry> SelectXuid(ulong xuid)
        {
            var allResults = from p in _fileContext.FileTableEntry 
                             where p.PartitionKey == xuid.ToString("X16")
                             select p;

            return GetListFromIEnumerable(allResults);
        }

        public List<FileTableEntry> SelectTitle(uint titleid)
        {
            var allResults = from p in _fileContext.FileTableEntry
                             where p.TitleId == titleid
                             select p;

            return GetListFromIEnumerable(allResults);
        }

        public List<FileTableEntry> SelectTimeSpan(DateTime start, DateTime end)
        {
            var allResults = from p in _fileContext.FileTableEntry
                             where p.LastUpdate > start
                                && p.LastUpdate < end
                             select p;

            return GetListFromIEnumerable(allResults);
        }

        public List<FileTableEntry> SelectTimeSpan(DateTime start, DateTime end, uint titleId)
        {
            var allResults = from p in _fileContext.FileTableEntry
                             where p.LastUpdate > start
                                && p.LastUpdate < end
                                && p.TitleId == unchecked((int)titleId)
                             select p;

            return GetListFromIEnumerable(allResults);
        }

        public void AddFileTableEntry(FileTableEntry entry)
        {
            _fileContext.AddObject("FileTableEntry", entry);
            _fileContext.SaveChanges();
        }

        public void UpdateFileTableEntry(FileTableEntry entry)
        {
            _fileContext.UpdateObject(entry);
            _fileContext.SaveChanges();
        }

        public void DeleteFileTableEntry(FileTableEntry entry)
        {
            _fileContext.DeleteObject(entry);
            _fileContext.SaveChanges();
        }

        public void SafeDeleteFileTableEntry(FileTableEntry entry)
        {
            try
            {
                DeleteFileTableEntry(entry);
            }
            catch (Exception ex)
            {
                Global.RO.Warn(ex.ToString());
            }
        }

        public void ClearTable()
        {
            _tableClient.DeleteTableIfExist("FileTableEntry");
            do
            {
                System.Threading.Thread.Sleep(5000);
                try
                {
                    CloudTableClient.CreateTablesFromModel(
                        typeof(FileTableContext),
                        _tableBaseAddress.AbsoluteUri,
                        _storageCredentials);
                }
                catch
                {
                }
            }
            while (!_tableClient.DoesTableExist("FileTableEntry"));
        }
    }
}

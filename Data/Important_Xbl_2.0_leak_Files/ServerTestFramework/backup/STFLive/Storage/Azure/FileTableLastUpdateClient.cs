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
    public class FileTableLastUpdateClient : TableClient
    {
        private FileTableLastUpdateContext _fileContext;

        public FileTableLastUpdateClient()
        {
        }

        public FileTableLastUpdateClient(string storageAccount, string storageKey, string cloudBaseAddress)
            : base(storageAccount, storageKey, cloudBaseAddress)
        {
        }

        public FileTableLastUpdateClient(string accessToken, string cloudBaseAddress)
            : base(accessToken, cloudBaseAddress)
        {
        }

        public FileTableLastUpdateClient(StorageCredentials storageCredentials, string cloudBaseAddress)
            : base(storageCredentials, cloudBaseAddress)
        {
        }

        public FileTableLastUpdateClient(StorageAccountInformation storageAccountInformation)
            : base(storageAccountInformation.StorageAccount, storageAccountInformation.StorageKey, storageAccountInformation.CloudBaseAddress)
        {
        }

        protected override void InitializeClient()
        {
            _tableClient = new CloudTableClient(_tableBaseAddress.AbsoluteUri, _storageCredentials);

            _fileContext = new FileTableLastUpdateContext(
                _tableBaseAddress.AbsoluteUri,
                _storageCredentials);

            _fileContext.RetryPolicy = RetryPolicies.Retry(5, TimeSpan.FromMinutes(1));
        }

        public void CreateIfNotExist()
        {
            if (!_tableClient.DoesTableExist("FileTableLastUpdateEntry"))
            {
                CloudTableClient.CreateTablesFromModel(
                    typeof(FileTableLastUpdateContext),
                    _tableBaseAddress.AbsoluteUri,
                    _storageCredentials);
            }
        }

        public void ReCreate()
        {
            _tableClient.DeleteTableIfExist("FileTableLastUpdateEntry");

            CloudTableClient.CreateTablesFromModel(
                typeof(FileTableLastUpdateContext),
                _tableBaseAddress.AbsoluteUri,
                _storageCredentials);
        }

        //Passing in all parameters to save changes on test cases.
        //If the the row key or partition key change, we just change these functions
        public static string GetPartitionKey(ulong xuid, uint titleID, string fileName, DateTime lastUpdate)
        {
            string partitionKey = lastUpdate.ToString(FileTableLastUpdateEntry.PartitionKeyFormatString);

            return partitionKey;
        }

        public static string GetRowKey(ulong xuid, uint titleID, string fileName)
        {
            string rowKey = string.Format(
                FileTableLastUpdateEntry.RowKeyFormatString,
                titleID.ToString(FileTableLastUpdateEntry.TitleIdFormatString),
                xuid.ToString(FileTableLastUpdateEntry.XuidFormatString),
                fileName
                );

            return rowKey;
        }

        public static uint GetTitleIDFromRowKey(string rowKey)
        {
            uint titleID = 0;
            string[] rowKeySplit = rowKey.Split(new char[] { '.' });
            if (rowKeySplit.Length > 0)
            {
                // We just don't want it to throw. If it can't parse the default 0 will be returned
                uint.TryParse(rowKeySplit[0], System.Globalization.NumberStyles.HexNumber, null, out titleID);
            }

            return titleID;
        }

        public static uint GetXuidFromRowKey(string rowKey)
        {
            uint xuid = 0;
            string[] rowKeySplit = rowKey.Split(new char[] { '.' });
            if (rowKeySplit.Length > 1)
            {
                // We just don't want it to throw. If it can't parse the default 0 will be returned
                uint.TryParse(rowKeySplit[1], System.Globalization.NumberStyles.HexNumber, null, out xuid);
            }

            return xuid;
        }

        public static string GetFileNameFromRowKey(string rowKey)
        {
            string fileName = "";
            string[] rowKeySplit = rowKey.Split(new char[] { '.' });
            if (rowKeySplit.Length > 2)
            {
                fileName = rowKeySplit[2];
            }

            return fileName;
        }

        /// <summary>
        /// Wrapper function to protect agains server exceptions. If the table has only been created with no entries
        /// the first Select will throw rather than return a null/empty list. Catch that error and return an empty list
        /// </summary>
        /// <param name="fileEnum">IEnumerable parameter result from query</param>
        /// <returns>IEnumerable.ToList()</returns>
        private static List<FileTableLastUpdateEntry> GetListFromIEnumerable(IEnumerable<FileTableLastUpdateEntry> fileEnum)
        {
            List<FileTableLastUpdateEntry> fileList;
            try
            {
                fileList = fileEnum.ToList();
            }
            catch
            {
                fileList = new List<FileTableLastUpdateEntry>();
            }

            return fileList;
        }

        //If the full list is long then this will allocate the entire List<> at Select time which may use a lot of memory
        //Use SelectIEnumerable as an alternative
        public List<FileTableLastUpdateEntry> Select()
        {
            var allResults = from p in _fileContext.FileTableLastUpdateEntry.Take(1000) select p;

            var query = allResults.AsTableServiceQuery();
            var entities = query.Execute();

            return GetListFromIEnumerable(entities);
        }

        public IEnumerable<FileTableLastUpdateEntry> SelectIEnumerable()
        {
            var allResults = from p in _fileContext.FileTableLastUpdateEntry.Take(1000) select p;

            var query = allResults.AsTableServiceQuery();
            var entities = query.Execute();

            return entities;
        }

        public List<FileTableLastUpdateEntry> SelectFile(string partitionKey, string rowKey)
        {
            var allResults = from p in _fileContext.FileTableLastUpdateEntry
                             where p.PartitionKey == partitionKey
                                && p.RowKey == rowKey
                             select p;

            var query = allResults.AsTableServiceQuery();
            var entities = query.Execute();

            return GetListFromIEnumerable(entities);
        }

        public List<FileTableLastUpdateEntry> SelectFile(string fileName)
        {
            var allResults = from p in _fileContext.FileTableLastUpdateEntry 
                             where p.Filename == fileName
                             select p;

            var query = allResults.AsTableServiceQuery();
            var entities = query.Execute();

            return GetListFromIEnumerable(entities);
        }

        public List<FileTableLastUpdateEntry> SelectFile(ulong xuid, uint titleId, string fileName)
        {
            string rowKey = GetRowKey(xuid, titleId, fileName);
            var allResults = from p in _fileContext.FileTableLastUpdateEntry
                             where p.RowKey == rowKey
                             select p;

            var query = allResults.AsTableServiceQuery();
            var entities = query.Execute();

            return GetListFromIEnumerable(entities);
        }

        public List<FileTableLastUpdateEntry> SelectFile(ulong xuid, uint titleId, string fileName, DateTime lastUpdate)
        {
            string rowKey = GetRowKey(xuid, titleId, fileName);
            var allResults = from p in _fileContext.FileTableLastUpdateEntry
                             where p.PartitionKey.CompareTo(lastUpdate.ToString(FileTableLastUpdateEntry.PartitionKeyFormatString)) == 0
                                && p.RowKey == rowKey
                             select p;
            if ((lastUpdate.Minute < 5) || (lastUpdate.Minute > 55))
            {
                allResults = from p in _fileContext.FileTableLastUpdateEntry
                             where p.PartitionKey.CompareTo(lastUpdate.AddHours(-1).ToString(FileTableLastUpdateEntry.PartitionKeyFormatString)) >=0
                                && p.PartitionKey.CompareTo(lastUpdate.AddHours(1).ToString(FileTableLastUpdateEntry.PartitionKeyFormatString)) <= 0
                                && p.RowKey == rowKey
                             select p;
            }

            var query = allResults.AsTableServiceQuery();
            var entities = query.Execute();

            return GetListFromIEnumerable(entities);
        }

        public List<FileTableLastUpdateEntry> SelectPartition(string partitionKey)
        {
            var allResults = from p in _fileContext.FileTableLastUpdateEntry
                            where p.PartitionKey.CompareTo(partitionKey) == 0
                            select p;

            var query = allResults.AsTableServiceQuery();
            var entities = query.Execute();

            return GetListFromIEnumerable(entities);
        }

        public List<FileTableLastUpdateEntry> SelectTransaction(ulong xuid, string transactionId)
        {
            var allResults = from p in _fileContext.FileTableLastUpdateEntry
                             where p.UserXuid == unchecked((long) xuid)
                                && p.TransactionId == transactionId
                             select p;

            var query = allResults.AsTableServiceQuery();
            var entities = query.Execute();

            return GetListFromIEnumerable(entities);
        }

        public List<FileTableLastUpdateEntry> SelectXuid(ulong xuid)
        {
            var allResults = from p in _fileContext.FileTableLastUpdateEntry
                             where p.UserXuid == unchecked((long)xuid)
                             select p;

            var query = allResults.AsTableServiceQuery();
            var entities = query.Execute();

            return GetListFromIEnumerable(entities);
        }

        public List<FileTableLastUpdateEntry> SelectTitle(uint titleId)
        {
            var allResults = from p in _fileContext.FileTableLastUpdateEntry
                             where p.RowKey.CompareTo(titleId.ToString(FileTableLastUpdateEntry.TitleIdFormatString)) >= 0 
                                && p.RowKey.CompareTo((titleId + 1).ToString(FileTableLastUpdateEntry.TitleIdFormatString)) < 0
                             select p;

            var query = allResults.AsTableServiceQuery();
            var entities = query.Execute();

            return GetListFromIEnumerable(entities);
        }

        public List<FileTableLastUpdateEntry> SelectTimeSpan(DateTime startDate, DateTime endDate)
        {
            var allResults = from p in _fileContext.FileTableLastUpdateEntry
                             where p.PartitionKey.CompareTo(startDate.ToString(FileTableLastUpdateEntry.PartitionKeyFormatString)) >= 0
                                && p.PartitionKey.CompareTo(endDate.ToString(FileTableLastUpdateEntry.PartitionKeyFormatString)) <= 0
                                && p.LastUpdate <= endDate
                                && p.LastUpdate >= startDate
                             select p;

            var query = allResults.AsTableServiceQuery();
            var entities = query.Execute();

            return GetListFromIEnumerable(entities);
        }

        public List<FileTableLastUpdateEntry> SelectTimeSpan(DateTime startDate, DateTime endDate, uint titleId)
        {
            var allResults = from p in _fileContext.FileTableLastUpdateEntry
                             where p.PartitionKey.CompareTo(startDate.ToString(FileTableLastUpdateEntry.PartitionKeyFormatString)) >= 0
                                && p.PartitionKey.CompareTo(endDate.ToString(FileTableLastUpdateEntry.PartitionKeyFormatString)) <= 0
                                && p.RowKey.CompareTo(titleId.ToString(FileTableLastUpdateEntry.TitleIdFormatString)) >= 0
                                && p.RowKey.CompareTo((titleId + 1).ToString(FileTableLastUpdateEntry.TitleIdFormatString)) < 0
                                && p.LastUpdate <= endDate
                                && p.LastUpdate >= startDate
                             select p;

            var query = allResults.AsTableServiceQuery();
            var entities = query.Execute();

            return GetListFromIEnumerable(entities);
        }

        public List<FileTableLastUpdateEntry> SelectTimeSpanSortedMax(DateTime startDate, DateTime endDate, uint titleId, int maxReturn)
        {
            var allResults = from p in _fileContext.FileTableLastUpdateEntry
                             where p.PartitionKey.CompareTo(startDate.ToString(FileTableLastUpdateEntry.PartitionKeyFormatString)) == 0
                                && p.RowKey.CompareTo(titleId.ToString(FileTableLastUpdateEntry.TitleIdFormatString)) >= 0
                                && p.RowKey.CompareTo((titleId + 1).ToString(FileTableLastUpdateEntry.TitleIdFormatString)) < 0
                                && p.LastUpdate <= endDate
                                && p.LastUpdate >= startDate
                             select p;

            var query = allResults.AsTableServiceQuery();
            var entities = query.Execute();

            List<FileTableLastUpdateEntry> fileList = GetListFromIEnumerable(entities);
            FileTableLastUpdateDataSourceComparer dataSourceComparer = new FileTableLastUpdateDataSourceComparer();
            fileList.Sort(dataSourceComparer);
            int numFiles = Math.Min(maxReturn, fileList.Count);

            return fileList.Take(numFiles).ToList<FileTableLastUpdateEntry>();
        }

        public int SelectCount()
        {
            int fileCount = 0;
            var allResults = from p in _fileContext.FileTableLastUpdateEntry.Take(1000) select p;

            var query = allResults.AsTableServiceQuery();
            ResultSegment<FileTableLastUpdateEntry> resultSeg = query.EndExecuteSegmented(query.BeginExecuteSegmented(null, query));

            while (resultSeg.HasMoreResults)
            {
                fileCount += 1000;
                resultSeg = resultSeg.GetNext();
            }
            foreach (FileTableLastUpdateEntry file in resultSeg.Results)
            {
                fileCount++;
            }

            return fileCount;
        }

        /// <summary>
        /// Not recommended for large tables. Use the more efficient SelectCount providing a startDate to avoid using lots of memory
        /// The resultsSegment itself will "cache" older entries rather than freeing the memory after use.
        /// </summary>
        /// <param name="oldest">out param returning the Oldest record found (if records found). DateTime.UtcNow if no records found.</param>
        /// <param name="newest">out param returning the Newest record found. DateTime.UtcNow if no records found.</param>
        /// <returns></returns>
        public int SelectCount(out DateTime oldest, out DateTime newest)
        {
            int fileCount = 0;
            oldest = DateTime.UtcNow;
            newest = DateTime.MinValue;
            FileTableLastUpdateContext fileContext = new FileTableLastUpdateContext(_tableBaseAddress.AbsoluteUri, _storageCredentials);
            var allResults = from p in fileContext.FileTableLastUpdateEntry.Take(1000) select p;

            var query = allResults.AsTableServiceQuery();
            ResultSegment<FileTableLastUpdateEntry> resultSeg = query.EndExecuteSegmented(query.BeginExecuteSegmented(null, query));

            //Setting these back to null to free (and prevent caching of) memory
            fileContext = null;
            allResults = null;

            while (resultSeg.HasMoreResults)
            {
                foreach (FileTableLastUpdateEntry file in resultSeg.Results)
                {
                    fileCount++;
                    if ((file.LastUpdate.HasValue == true) && (file.LastUpdate.Value < oldest))
                        oldest = file.LastUpdate.Value;
                    if ((file.LastUpdate.HasValue == true) && (file.LastUpdate.Value > newest))
                        newest = file.LastUpdate.Value;
                }
                resultSeg = query.EndExecuteSegmented(query.BeginExecuteSegmented(resultSeg.ContinuationToken, null, query));
            }
            foreach (FileTableLastUpdateEntry file in resultSeg.Results)
            {
                fileCount++;
                if ((file.LastUpdate.HasValue == true) && (file.LastUpdate.Value < oldest))
                    oldest = file.LastUpdate.Value;
                if ((file.LastUpdate.HasValue == true) && (file.LastUpdate.Value > newest))
                    newest = file.LastUpdate.Value;
            }

            if (newest == DateTime.MinValue)
                newest = oldest;
            return fileCount;
        }

        /// <summary>
        /// More efficient search (but slower) to find the total count and start and end DateTime for Performance test
        /// resuming. Avoids caching used by most of the managed code to avoid large memory use when the table size
        /// is large
        /// </summary>
        /// <param name="startSearch">DateTime to start searching forward from. Suggested is 1/1/2010</param>
        /// <param name="oldest">out param returning the Oldest record found (if records found).</param>
        /// <param name="newest">out param returning the Newest record found prior to startSearch. Max newest is DateTime.Maxvalue.</param>
        /// <returns></returns>
        public int SelectCount(DateTime startSearch, out DateTime oldest, out DateTime newest)
        {
            int fileCount = 0;
            DateTime currentSearch = new DateTime(startSearch.Year, startSearch.Month, startSearch.Day, startSearch.Hour, 0, 0, startSearch.Kind);
            oldest = currentSearch;
            newest = DateTime.MinValue;
            int sequentialEmptyBlocks = 0;
            int maxSequentialEmptyBlocks = 4;
            List<FileTableLastUpdateEntry> fileList = new List<FileTableLastUpdateEntry>();
            FileTableLastUpdateContext fileContext = new FileTableLastUpdateContext(_tableBaseAddress.AbsoluteUri, _storageCredentials);

            do
            {
                //Check the next block
                fileContext = new FileTableLastUpdateContext(_tableBaseAddress.AbsoluteUri, _storageCredentials);
                var allResults = from p in fileContext.FileTableLastUpdateEntry
                                 where p.PartitionKey.CompareTo(currentSearch.ToString(FileTableLastUpdateEntry.PartitionKeyFormatString)) == 0
                                 select p;

                var query = allResults.AsTableServiceQuery();
                var entities = query.Execute();
                fileList = GetListFromIEnumerable(entities);
                if (fileList.Count == 0)
                {
                    sequentialEmptyBlocks++;
                }
                else
                {
                    sequentialEmptyBlocks = 0;
                    //Count the current group
                    foreach (FileTableLastUpdateEntry file in fileList)
                    {
                        fileCount++;
                        if ((file.LastUpdate.HasValue == true) && (file.LastUpdate.Value < oldest))
                            oldest = file.LastUpdate.Value;
                        if ((file.LastUpdate.HasValue == true) && (file.LastUpdate.Value > newest))
                            newest = file.LastUpdate.Value;
                    }
                }
                currentSearch = currentSearch.AddHours(1);
            } while ((sequentialEmptyBlocks < maxSequentialEmptyBlocks) && (currentSearch < DateTime.MaxValue));

            if (newest == DateTime.MinValue)
                newest = oldest;
            return fileCount;
        }

        public void AddFileTableEntry(FileTableLastUpdateEntry entry)
        {
            _fileContext.AddObject("FileTableLastUpdateEntry", entry);
            _fileContext.SaveChanges();
        }

        public void UpdateFileTableEntry(FileTableLastUpdateEntry entry)
        {
            _fileContext.UpdateObject(entry);
            _fileContext.SaveChanges();
        }

        public void DeleteFileTableEntry(FileTableLastUpdateEntry entry)
        {
            _fileContext.DeleteObject(entry);
            _fileContext.SaveChanges();
        }

        public void SafeDeleteFileTableEntry(FileTableLastUpdateEntry entry)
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
            _tableClient.DeleteTableIfExist("FileTableLastUpdateEntry");
            do
            {
                System.Threading.Thread.Sleep(5000);
                try
                {
                    CloudTableClient.CreateTablesFromModel(
                        typeof(FileTableLastUpdateContext),
                        _tableBaseAddress.AbsoluteUri,
                        _storageCredentials);
                }
                catch
                {
                }
            }
            while (!_tableClient.DoesTableExist("FileTableLastUpdateEntry"));
        }
    }
}

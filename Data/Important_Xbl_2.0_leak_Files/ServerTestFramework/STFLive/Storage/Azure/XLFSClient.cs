using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.WindowsAzure;
using Microsoft.WindowsAzure.StorageClient;

using xonline.server.xlfs.common;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    /// <summary>
    /// This class is used to retrieve or upload a file to XLFS Azure Storage
    /// 
    /// See http://xblwiki/default.aspx/XboxLive/XboxLiveFileSystem.html for design
    /// </summary>
    public class XLFSClient
    {
        protected FileTableLastUpdateClient _fileTableLastUpdateClient;
        protected BlobTableClient _blobTableClient;

        public XLFSClient()
        {
            _fileTableLastUpdateClient = new FileTableLastUpdateClient();
            _blobTableClient = new BlobTableClient();
        }

        public XLFSClient(string storageAccount, string storageKey, string tableBaseAddress)
        {
            _fileTableLastUpdateClient = new FileTableLastUpdateClient(storageAccount, storageKey, tableBaseAddress);
            _blobTableClient = new BlobTableClient(storageAccount, storageKey, tableBaseAddress);
        }

        public XLFSClient(string accessToken, string tableBaseAddress)
        {
            _fileTableLastUpdateClient = new FileTableLastUpdateClient(accessToken, tableBaseAddress);
            _blobTableClient = new BlobTableClient(accessToken, tableBaseAddress);
        }

        public XLFSClient(StorageCredentials storageCredentials, string tableBaseAddress)
        {
            _fileTableLastUpdateClient = new FileTableLastUpdateClient(storageCredentials, tableBaseAddress);
            _blobTableClient = new BlobTableClient(storageCredentials, tableBaseAddress);
        }

        public string CloudBaseAddress
        {
            get { return _fileTableLastUpdateClient.CloudBaseAddress; }
        }

        private StorageAccountInformation GetRandomBlobStorageAccount()
        {
            Random random = new Random();

            return
                XlfsConfiguration.XlfsBlobStorage.Skip(random.Next(XlfsConfiguration.XlfsBlobStorage.Count)).First().
                    Value;
        }

        #region FileTable ReadFile
        /// <summary>
        /// ReadFile to access the Cloud directly to read the file rather than the Admin FD
        /// Searches for the file accross all partitions (slow)
        /// </summary>
        /// <param name="xuid"></param>
        /// <param name="fileName"></param>
        /// <param name="titleID"></param>
        /// <returns>Stream to access the file in blob storage</returns>
        public Stream ReadFile(ulong xuid, string fileName, uint titleID)
        {
            string rowKey = FileTableLastUpdateClient.GetRowKey(xuid, titleID, fileName);

            // Find filename in the XUID Files table and get the storage account/path it's in
            List<FileTableLastUpdateEntry> fileList = _fileTableLastUpdateClient.SelectFile(xuid, titleID, fileName);
            if (fileList.Count != 1)
                throw new FileNotFoundException("Expected 1 file back from XUID table got " + fileList.Count, rowKey);
            FileTableLastUpdateEntry fileEntry = fileList[0];

            // Look up in storage accounts table and retrieve the account name/key/address for the file
            string storageAccount = fileEntry.StorageAccount;

            // Create a BlobClient for the account and retrieve the file via GetBlockAsStream if single block file
            if (!XlfsConfiguration.XlfsBlobStorage.ContainsKey(storageAccount))
            {
                throw new UnexpectedTestResultException("Found a row in FileTableLastUpdate that specified a storage account that was not configured in stf.xml.");
            }

            BlobClient blobClient = new BlobClient(XlfsConfiguration.XlfsBlobStorage[storageAccount]);

            //Blocks are stored in the container by TitleID with a subpath of Xuid\Filename
            blobClient.BlobContainer = fileEntry.TitleId.ToString("x8"); //containers cannot be uppercase
            string filePath = BlobTableClient.GetStoragePath(xuid, fileName, fileEntry.TransactionId);
            Stream fileStream = blobClient.GetBlobAsStream(filePath);

            return fileStream;
        }

        /// <summary>
        /// ReadFile to access the Cloud directly to read the file rather than the Admin FD
        /// This version will only search in a single partition for the file rather than accross all partitions
        /// </summary>
        /// <param name="xuid"></param>
        /// <param name="fileName"></param>
        /// <param name="titleID"></param>
        /// <param name="lastUpdate">UTC DateTime partition to search for the file</param>
        /// <returns>Stream to access the file in blob storage</returns>
        public Stream ReadFile(ulong xuid, string fileName, uint titleID, DateTime lastUpdate)
        {
            string rowKey = FileTableLastUpdateClient.GetRowKey(xuid, titleID, fileName);

            // Find filename in the XUID Files table and get the storage account/path it's in
            List<FileTableLastUpdateEntry> fileList = _fileTableLastUpdateClient.SelectFile(xuid, titleID, fileName, lastUpdate);
            if (fileList.Count != 1)
                throw new FileNotFoundException("Expected 1 file back from XUID table got " + fileList.Count, rowKey);
            FileTableLastUpdateEntry fileEntry = fileList[0];

            // Look up in storage accounts table and retrieve the account name/key/address for the file
            string storageAccount = fileEntry.StorageAccount;

            // Create a BlobClient for the account and retrieve the file via GetBlockAsStream if single block file
            if(!XlfsConfiguration.XlfsBlobStorage.ContainsKey(storageAccount))
            {
                throw new UnexpectedTestResultException("Found a row in FileTableLastUpdate that specified a storage account that was not configured in stf.xml.");
            }

            BlobClient blobClient = new BlobClient(XlfsConfiguration.XlfsBlobStorage[storageAccount]);

            //Blocks are stored in the container by TitleID with a subpath of Xuid\Filename
            blobClient.BlobContainer = fileEntry.TitleId.ToString("x8"); //containers cannot be uppercase
            string filePath = BlobTableClient.GetStoragePath(xuid, fileName, fileEntry.TransactionId);
            Stream fileStream = blobClient.GetBlobAsStream(filePath);

            return fileStream;
        }

        /// <summary>
        /// Read Properties to access the Cloud directly to read the file rather than the Admin FD
        /// </summary>
        /// <param name="xuid"></param>
        /// <param name="fileName"></param>
        /// <param name="titleID"></param>
        /// <returns>Stream to access the file in blob storage</returns>
        public BlobProperties ReadFileProperties(ulong xuid, string fileName, uint titleID)
        {
            string rowKey = FileTableLastUpdateClient.GetRowKey(xuid, titleID, fileName);

            // Find filename in the XUID Files table and get the storage account/path it's in
            List<FileTableLastUpdateEntry> fileList = _fileTableLastUpdateClient.SelectFile(xuid, titleID, fileName);
            if (fileList.Count != 1)
                throw new FileNotFoundException("Expected 1 file back from XUID table got " + fileList.Count, rowKey);
            FileTableLastUpdateEntry fileEntry = fileList[0];

            // Look up in storage accounts table and retrieve the account name/key/address for the file
            string storageAccount = fileEntry.StorageAccount;

            // Create a BlobClient for the account and retrieve the file via GetBlockAsStream if single block file
            if (!XlfsConfiguration.XlfsBlobStorage.ContainsKey(storageAccount))
            {
                throw new UnexpectedTestResultException("Found a row in FileTableLastUpdate that specified a storage account that was not configured in stf.xml.");
            }

            BlobClient blobClient = new BlobClient(XlfsConfiguration.XlfsBlobStorage[storageAccount]);

            //Blocks are stored in the container by TitleID with a subpath of Xuid\Filename
            blobClient.BlobContainer = fileEntry.TitleId.ToString("x8"); //containers cannot be uppercase
            string filePath = BlobTableClient.GetStoragePath(xuid, fileName, fileEntry.TransactionId);
            BlobProperties blobProperties = blobClient.GetBlobProperties(filePath);

            return blobProperties;
        }

        /// <summary>
        /// Read Properties to access the Cloud directly to read the file rather than the Admin FD
        /// </summary>
        /// <param name="xuid"></param>
        /// <param name="fileName"></param>
        /// <param name="titleID"></param>
        /// <returns>Stream to access the file in blob storage</returns>
        public string ReadFileMD5(ulong xuid, string fileName, uint titleID)
        {
            string rowKey = FileTableLastUpdateClient.GetRowKey(xuid, titleID, fileName);

            // Find filename in the XUID Files table and get the storage account/path it's in
            List<FileTableLastUpdateEntry> fileList = _fileTableLastUpdateClient.SelectFile(xuid, titleID, fileName);
            if (fileList.Count != 1)
                throw new FileNotFoundException("Expected 1 file back from XUID table got " + fileList.Count, rowKey);
            FileTableLastUpdateEntry fileEntry = fileList[0];

            // Look up in storage accounts table and retrieve the account name/key/address for the file
            string storageAccount = fileEntry.StorageAccount;

            // Create a BlobClient for the account and retrieve the file via GetBlockAsStream if single block file
            if (!XlfsConfiguration.XlfsBlobStorage.ContainsKey(storageAccount))
            {
                throw new UnexpectedTestResultException("Found a row in FileTableLastUpdate that specified a storage account that was not configured in stf.xml.");
            }

            BlobClient blobClient = new BlobClient(XlfsConfiguration.XlfsBlobStorage[storageAccount]);

            //Blocks are stored in the container by TitleID with a subpath of Xuid\Filename
            blobClient.BlobContainer = fileEntry.TitleId.ToString("x8"); //containers cannot be uppercase
            string filePath = BlobTableClient.GetStoragePath(xuid, fileName, fileEntry.TransactionId);
            string blobMD5 = blobClient.GetBlobMD5(filePath);

            return blobMD5;
        }

        /// <summary>
        /// Read the transactionId specific to a FileEntry
        /// </summary>
        /// <param name="xuid"></param>
        /// <param name="fileName"></param>
        /// <param name="titleID"></param>
        /// <returns>Stream to access the file in blob storage</returns>
        public string ReadFileTransactionId(ulong xuid, string fileName, uint titleID)
        {
            string rowKey = FileTableLastUpdateClient.GetRowKey(xuid, titleID, fileName);

            // Find filename in the XUID Files table and get the storage account/path it's in
            List<FileTableLastUpdateEntry> fileList = _fileTableLastUpdateClient.SelectFile(xuid, titleID, fileName);
            if (fileList.Count != 1)
                throw new FileNotFoundException("Expected 1 file back from XUID table got " + fileList.Count, rowKey);
            string transactionId = fileList[0].TransactionId;

            return transactionId;
        }
        #endregion

        #region FileTable WriteFile
        /// <summary>
        /// WriteFile to simulate the Write done by the front door
        /// </summary>
        /// <param name="xuid"></param>
        /// <param name="fileName"></param>
        /// <param name="titleID"></param>
        /// <param name="fileStream"></param>
        /// <returns>bool indicating success if true</returns>
        public bool WriteFile(ulong xuid, string fileName, uint titleID, Stream fileStream)
        {
            string transactionId = Guid.NewGuid().ToString("N");
            return WriteFile(xuid, fileName, titleID, transactionId, DateTime.UtcNow, fileStream);
        }

        /// <summary>
        /// WriteFile to simulate the Write done by the front door
        /// </summary>
        /// <param name="xuid"></param>
        /// <param name="fileName"></param>
        /// <param name="titleID"></param>
        /// <param name="lastUpdate"></param>
        /// <param name="fileStream"></param>
        /// <returns></returns>
        public bool WriteFile(ulong xuid, string fileName, uint titleID, string transactionId, DateTime lastUpdate, Stream fileStream)
        {
            //MD5 may be calculated differently. Need to call the server code to generate this if it changes
            long fileSize = fileStream.Length;
            string rowKey = FileTableLastUpdateClient.GetRowKey(xuid, titleID, fileName);
            //string fileHash = BlobClient.GetMD5HashString(fileStream);
            return WriteFile(xuid, rowKey, fileName, titleID, transactionId, fileSize, lastUpdate, fileStream);
        }

        /// <summary>
        /// Full Parameter suite to allow "incorrect" parameters (ex. rowKey filename not the same as the FileName column in the XUID table)
        /// </summary>
        /// <returns>bool indicating success if true</returns>
        public bool WriteFile(ulong xuid, string rowKey, string fileName, uint titleID, string transactionId, long fileSize, DateTime lastUpdate, Stream fileStream)
        {
            FileTableLastUpdateEntry fileEntry;
            string partitionKey = FileTableLastUpdateClient.GetPartitionKey(xuid, titleID, fileName, lastUpdate);

            // Find filename in the XUID and create an entry if it doesn't exist
            List<FileTableLastUpdateEntry> fileList = _fileTableLastUpdateClient.SelectFile(partitionKey, rowKey);
            if (fileList.Count == 0)
            {
                //Create a new entry since the file doesn't exist
                fileEntry = new FileTableLastUpdateEntry();
                fileEntry.PartitionKey = partitionKey;
                fileEntry.RowKey = rowKey;
                //fileEntry.RowKey = FileTableLastUpdateClient.GetXuidFileName(xuid, fileName);
                fileEntry.Created = DateTime.UtcNow;

                // Grab a random blob storage account to store this file in.
                fileEntry.StorageAccount = GetRandomBlobStorageAccount().StorageAccount;
            }
            else if (fileList.Count == 1)
            {
                //Grab the existing file entry
                fileEntry = fileList[0];

                if (!XlfsConfiguration.XlfsBlobStorage.ContainsKey(fileEntry.StorageAccount))
                {
                    throw new UnexpectedTestResultException("Found a row in FileTableLastUpdate that specified a storage account that was not configured in stf.xml.");
                }

                //TODO: Clean up the old storage in Blob Storage
            }
            else
                throw new ArgumentOutOfRangeException("fileList", "Expected 0 or 1 file back from XUID table got " + fileList.Count);

            // Create a BlobClient for the account and put the file via PutBlock if single block file
            // Add code to put BlockList?
            BlobClient blobClient = new BlobClient(XlfsConfiguration.XlfsBlobStorage[fileEntry.StorageAccount]);

            //Blocks are stored in the container by TitleID with a subpath of Xuid\Filename
            blobClient.BlobContainer = titleID.ToString("x8"); //containers cannot be uppercase
            blobClient.CreateContainer(blobClient.BlobContainer);
            string filePath = BlobTableClient.GetStoragePath(xuid, fileName, transactionId);
            blobClient.PutBlob(filePath, fileStream);

            //use new parameters to update values
            fileEntry.UserXuid = unchecked((long)xuid);
            fileEntry.Filename = fileName;
            fileEntry.LastUpdate = lastUpdate;
            fileEntry.TitleId = unchecked((int)titleID);
            fileEntry.Size = fileSize;
            fileEntry.TransactionId = transactionId;

            //update the FileTable table
            if(fileList.Count == 0)
                _fileTableLastUpdateClient.AddFileTableEntry(fileEntry);
            else            
                _fileTableLastUpdateClient.UpdateFileTableEntry(fileEntry);

            return true;
        }
        #endregion

        #region FileTable RemoveFile
        /// <summary>
        /// Removes a file from storage.
        /// Searches accross all partitions and may be slow.
        /// </summary>
        /// <param name="xuid"></param>
        /// <param name="fileName"></param>
        /// <param name="titleID"></param>
        /// <returns></returns>
        public bool RemoveFile(ulong xuid, string fileName, uint titleID)
        {
            bool deleteSucceed = false;
            string rowKey = FileTableLastUpdateClient.GetRowKey(xuid, titleID, fileName);

            // Find filename in the XUID Files table and get the storage account/path it's in
            List<FileTableLastUpdateEntry> fileList = _fileTableLastUpdateClient.SelectFile(xuid, titleID, fileName);
            if (fileList.Count != 1)
                throw new FileNotFoundException("Expected 1 file back from XUID table got " + fileList.Count, rowKey);

            FileTableLastUpdateEntry fileEntry = fileList[0];

            // Look up in storage accounts table and retrieve the account name/key/address for the file
            string storageAccount = fileEntry.StorageAccount;

            // Create a BlobClient for the account and retrieve the file via GetBlockAsStream if single block file
            if (!XlfsConfiguration.XlfsBlobStorage.ContainsKey(storageAccount))
            {
                throw new UnexpectedTestResultException("Found a row in FileTableLastUpdate that specified a storage account that was not configured in stf.xml.");
            }

            BlobClient blobClient = new BlobClient(XlfsConfiguration.XlfsBlobStorage[storageAccount]);

            //Store the block in the container by PartitionKey, TitleID or XUID?
            blobClient.BlobContainer = fileEntry.TitleId.ToString("x8"); //containers cannot be uppercase
            string filePath = BlobTableClient.GetStoragePath(xuid, fileEntry.Filename, fileEntry.TransactionId);
            try
            {
                deleteSucceed = blobClient.DeleteBlob(filePath);
            }
            catch
            {
                deleteSucceed = false;
            }

            //Clean up the entry from the XUID table if the blob deleted (should we clean up the table regardless?
            _fileTableLastUpdateClient.DeleteFileTableEntry(fileEntry);

            return deleteSucceed;
        }

        /// <summary>
        /// Removes a file from XLFS Storage from a specific partition
        /// Faster search that only removes from a specific UTC DateTime partition
        /// </summary>
        /// <param name="xuid"></param>
        /// <param name="fileName"></param>
        /// <param name="titleID"></param>
        /// <param name="lastUpdate">UTC DateTime specifying the file partition to search</param>
        /// <returns></returns>
        public bool RemoveFile(ulong xuid, string fileName, uint titleID, DateTime lastUpdate)
        {
            bool deleteSucceed;
            string rowKey = FileTableLastUpdateClient.GetRowKey(xuid, titleID, fileName);

            // Find filename in the XUID Files table and get the storage account/path it's in
            List<FileTableLastUpdateEntry> fileList = _fileTableLastUpdateClient.SelectFile(xuid, titleID, fileName, lastUpdate);
            if (fileList.Count != 1)
                throw new FileNotFoundException("Expected 1 file back from XUID table got " + fileList.Count, rowKey);

            FileTableLastUpdateEntry fileEntry = fileList[0];

            // Look up in storage accounts table and retrieve the account name/key/address for the file
            string storageAccount = fileEntry.StorageAccount;

            // Create a BlobClient for the account and retrieve the file via GetBlockAsStream if single block file
            if (!XlfsConfiguration.XlfsBlobStorage.ContainsKey(storageAccount))
            {
                throw new UnexpectedTestResultException("Found a row in FileTableLastUpdate that specified a storage account that was not configured in stf.xml.");
            }

            BlobClient blobClient = new BlobClient(XlfsConfiguration.XlfsBlobStorage[storageAccount]);

            //Store the block in the container by PartitionKey, TitleID or XUID?
            blobClient.BlobContainer = fileEntry.TitleId.ToString("x8"); //containers cannot be uppercase
            string filePath = BlobTableClient.GetStoragePath(xuid, fileEntry.Filename, fileEntry.TransactionId);
            try
            {
                deleteSucceed = blobClient.DeleteBlob(filePath);
            }
            catch
            {
                deleteSucceed = false;
            }

            //Clean up the entry from the XUID table if the blob deleted (should we clean up the table regardless?
            _fileTableLastUpdateClient.DeleteFileTableEntry(fileEntry);

            return deleteSucceed;
        }

        /// <summary>
        /// "Safe" version of the function above that catches errors. Useful for test clean up when a failure to remove
        /// doesn't mean a test case failure.
        /// </summary>
        /// <param name="xuid"></param>
        /// <param name="fileName"></param>
        /// <param name="titleID"></param>
        /// <returns></returns>
        public bool SafeRemoveFile(ulong xuid, string fileName, uint titleID)
        {
            bool deleteSucceed = false;
            try
            {
                deleteSucceed = RemoveFile(xuid, fileName, titleID);
            }
            catch(Exception ex)
            {
                Global.RO.Warn(ex.ToString());
            }
            return deleteSucceed;
        }

        /// <summary>
        /// "Safe" version of the function above that catches errors. Useful for test clean up when a failure to remove
        /// doesn't mean a test case failure.
        /// </summary>
        /// <param name="xuid"></param>
        /// <param name="fileName"></param>
        /// <param name="titleID"></param>
        /// <param name="lastUpdate"></param>
        /// <returns></returns>
        public bool SafeRemoveFile(ulong xuid, string fileName, uint titleID, DateTime lastUpdate)
        {
            bool deleteSucceed = false;
            try
            {
                deleteSucceed = RemoveFile(xuid, fileName, titleID, lastUpdate);
            }
            catch (Exception ex)
            {
                Global.RO.Warn(ex.ToString());
            }
            return deleteSucceed;
        }

        /// <summary>
        /// Iterates through all files in the file table removing the blob and table entry.
        /// Will be slow for large tables
        /// </summary>
        /// <returns></returns>
        public bool ClearFileList()
        {
            bool clearSucceed = true;
            int fileCount = 0;
            IEnumerable<FileTableLastUpdateEntry> fileList = _fileTableLastUpdateClient.SelectIEnumerable();
            foreach (FileTableLastUpdateEntry fileEntry in fileList)
            {
                bool fileSucceed = SafeRemoveFile(
                    (ulong)fileEntry.UserXuid,
                    fileEntry.Filename, (uint)fileEntry.TitleId, fileEntry.LastUpdate.Value);
                clearSucceed = clearSucceed && fileSucceed;
                fileCount++;
                if (fileCount % 500 == 0)
                {
                    Global.RO.Debug("{0} files deleted.", fileCount);
                }
            }
            Global.RO.Success("{0} file(s) deleted.", fileCount);

            return clearSucceed;
        }

        /// <summary>
        /// Iterates through all files in the file table removing the blob and table entry.
        /// Will be slow for large tables
        /// </summary>
        /// <param name="startDate"></param>
        /// <param name="endDate"></param>
        /// <returns></returns>
        public bool ClearFileList(DateTime startDate, DateTime endDate)
        {
            bool clearSucceed = true;
            int fileCount = 0;
            List<FileTableLastUpdateEntry> fileList = _fileTableLastUpdateClient.SelectTimeSpan(startDate, endDate);
            foreach (FileTableLastUpdateEntry fileEntry in fileList)
            {
                bool fileSucceed = SafeRemoveFile(
                    (ulong)fileEntry.UserXuid,
                    fileEntry.Filename, (uint)fileEntry.TitleId, fileEntry.LastUpdate.Value);
                clearSucceed = clearSucceed && fileSucceed;
                fileCount++;
                if (fileCount % 500 == 0)
                {
                    Global.RO.Debug("{0} files deleted.", fileCount);
                }
            }
            Global.RO.Success("{0} file(s) deleted.", fileCount);

            return clearSucceed;
        }

        private static void ClearBlobs(BlobClient blobClient)
        {
            List<string> containerList = blobClient.GetContainers();
            foreach (string container in containerList)
            {
                int titleId;
                if ((container.Length == 8) &&
                    int.TryParse(container, System.Globalization.NumberStyles.HexNumber, null, out titleId))
                {
                    Global.RO.Debug("Deleting container: {0}", container);
                    if (blobClient.DeleteContainer(container))
                        Global.RO.Debug("Deleted container: {0}", container);
                }
            }
        }

        /// <summary>
        /// Fast clearing of storage rather than walking the File and Blob Tables
        /// Clears all blob storage that has containers that are valid titleIds
        /// and drops and recreates the Blob and File Tables
        /// </summary>
        public void ClearStorage()
        {
            if (XlfsConfiguration.XlfsBlobStorage.Count != 0)
            {
                foreach (StorageAccountInformation info in XlfsConfiguration.XlfsBlobStorage.Values)
                {
                    //Need to go through each Storage Account
                    BlobClient blobClient = new BlobClient(info);
                    blobClient.BlobContainer = "fffe07d1";
                    ClearBlobs(blobClient);
                }
            }

            Global.RO.Debug("Clearing File Table.");
            FileTableLastUpdateClient fileClient = new FileTableLastUpdateClient();
            fileClient.ClearTable();

            Global.RO.Debug("Clearing Blob Table.");
            BlobTableClient blobfileClient = new BlobTableClient();
            blobfileClient.ClearTable();

            Global.RO.Debug("Clearing Storage Account Table.");
            StorageAccountTableClient storageAccountTableClient = new StorageAccountTableClient();
            storageAccountTableClient.ClearTable();

        }
        #endregion

        #region BlobFileTable Functions
        public bool WriteBlobFile(ulong xuid, Guid transactionGuid, string fileName, uint titleID, Stream fileStream)
        {
            return WriteBlobFile(xuid, transactionGuid.ToString("N"), fileName, titleID, fileStream);
        }

        public bool WriteBlobFile(ulong xuid, string transactionId, string fileName, uint titleID, Stream fileStream)
        {
            //MD5 may be calculated differently. Need to call the server code to generate this if it changes
            string fileMD5 = fileStream.GetHashCode().ToString("X16");
            return WriteBlobFile(xuid, transactionId, fileName, titleID, fileMD5, fileStream);
        }

        /// <summary>
        /// BlobTable is the "temporary" table for uploads to be stored during upload. UploadEnd() will move the entries to the FileTable
        /// The rowKey in this table is a Guid transaction ID
        /// </summary>
        /// <returns>bool indicating success if true</returns>
        public bool WriteBlobFile(ulong xuid, string rowKey, string fileName, uint titleID, string fileMD5, Stream fileStream)
        {
            BlobTableEntry blobEntry;

            // Find filename in the XUID and create an entry if it doesn't exist
            List<BlobTableEntry> blobList = _blobTableClient.SelectBlob(xuid, rowKey);
            if (blobList.Count == 0)
            {
                //Create a new entry since the file doesn't exist
                blobEntry = new BlobTableEntry();
                blobEntry.PartitionKey = xuid.ToString("X16");
                blobEntry.RowKey = rowKey;

                blobEntry.StorageAccount = GetRandomBlobStorageAccount().StorageAccount;
            }
            else if (blobList.Count == 1)
            {
                //Grab the existing blob entry
                blobEntry = blobList[0];

                if (!XlfsConfiguration.XlfsBlobStorage.ContainsKey(blobEntry.StorageAccount))
                {
                    throw new UnexpectedTestResultException("Found a row in FileTableLastUpdate that specified a storage account that was not configured in stf.xml.");
                }
            }
            else
                throw new ArgumentOutOfRangeException("blobList", "Expected 0 or 1 file back from XUID table got " + blobList.Count);

            // Create a BlobClient for the account and put the file via PutBlock if single block file
            // Add code to put BlockList?
            BlobClient blobClient = new BlobClient(XlfsConfiguration.XlfsBlobStorage[blobEntry.StorageAccount]);

            //Blocks are stored in the container by TitleID with a subpath of Xuid\Blobname
            blobClient.BlobContainer = titleID.ToString("x8"); //containers cannot be uppercase
            blobClient.CreateContainer(blobClient.BlobContainer);
            string blobPath = BlobTableClient.GetStoragePath(xuid, fileName, rowKey);
            blobClient.PutBlob(blobPath, fileStream);

            //use new parameters to update values
            blobEntry.Filename = fileName;
            blobEntry.TitleId = unchecked((int)titleID);
            blobEntry.MD5 = fileMD5;

            //update the XUID table
            if (blobList.Count == 0)
                _blobTableClient.AddBlobTableEntry(blobEntry);
            else
                _blobTableClient.UpdateBlobTableEntry(blobEntry);

            return true;
        }

        public Stream ReadBlobFile(ulong xuid, string transactionId, string fileName, uint titleID)
        {
            // Find filename in the XUID Files table and get the storage account/path it's in
            List<BlobTableEntry> blobList = _blobTableClient.SelectBlob(xuid, transactionId);
            if (blobList.Count != 1)
                throw new FileNotFoundException("Expected 1 file back from XUID table got " + blobList.Count, transactionId);
            BlobTableEntry blobEntry = blobList[0];

            // Look up in storage accounts table and retrieve the account name/key/address for the file
            string storageAccount = blobEntry.StorageAccount;

            // Create a BlobClient for the account and retrieve the file via GetBlockAsStream if single block file
            if (!XlfsConfiguration.XlfsBlobStorage.ContainsKey(storageAccount))
            {
                throw new UnexpectedTestResultException("Found a row in FileTableLastUpdate that specified a storage account that was not configured in stf.xml.");
            }

            BlobClient blobClient = new BlobClient(XlfsConfiguration.XlfsBlobStorage[storageAccount]);

            //Blocks are stored in the container by TitleID with a subpath of Xuid\BlobName.Guid
            blobClient.BlobContainer = blobEntry.TitleId.ToString("x8"); //containers cannot be uppercase
            string blobPath = BlobTableClient.GetStoragePath(xuid, fileName, transactionId);
            Stream fileStream = blobClient.GetBlobAsStream(blobPath);

            return fileStream;
        }

        public bool RemoveBlobFile(ulong xuid, string transactionId, string fileName, uint titleID)
        {
            // Find filename in the XUID Files table and get the storage account/path it's in
            List<BlobTableEntry> blobList = _blobTableClient.SelectBlob(xuid, transactionId);
            if (blobList.Count != 1)
                throw new FileNotFoundException("Expected 1 file back from XUID table got " + blobList.Count, transactionId);
            BlobTableEntry blobEntry = blobList[0];

            // Look up in storage accounts table and retrieve the account name/key/address for the file
            string storageAccount = blobEntry.StorageAccount;

            // Create a BlobClient for the account and retrieve the file via GetBlockAsStream if single block file
            if (!XlfsConfiguration.XlfsBlobStorage.ContainsKey(storageAccount))
            {
                throw new UnexpectedTestResultException("Found a row in FileTableLastUpdate that specified a storage account that was not configured in stf.xml.");
            }

            BlobClient blobClient = new BlobClient(XlfsConfiguration.XlfsBlobStorage[storageAccount]);

            //Blocks are stored in the container by TitleID with a subpath of Xuid\BlobName.Guid
            blobClient.BlobContainer = blobEntry.TitleId.ToString("x8"); //containers cannot be uppercase
            string blobPath = BlobTableClient.GetStoragePath(xuid, fileName, transactionId);
            bool deleteSucceed = blobClient.DeleteBlob(blobPath);

            //Clean up the entry from the XUID table if the blob deleted (should we clean up the table regardless?
            //if (deleteSucceed)
            _blobTableClient.DeleteBlobTableEntry(blobEntry);

            return deleteSucceed;
        }

        public bool SafeRemoveBlobFile(ulong xuid, string transactionId, string fileName, uint titleID)
        {
            bool deleteSucceed = false;
            try
            {
                deleteSucceed = RemoveBlobFile(xuid, transactionId, fileName, titleID);
            }
            catch (Exception ex)
            {
                Global.RO.Warn(ex.ToString());
            }
            return deleteSucceed;
        }

        public bool ClearBlobFileList()
        {
            bool clearSucceed = true;
            List<BlobTableEntry> blobList = _blobTableClient.Select();
            foreach (BlobTableEntry blobEntry in blobList)
            {
                bool fileSucceed = SafeRemoveBlobFile(
                    UInt64.Parse(blobEntry.PartitionKey, System.Globalization.NumberStyles.HexNumber),
                    blobEntry.RowKey, blobEntry.Filename, (uint)blobEntry.TitleId);
                clearSucceed = clearSucceed && fileSucceed;
            }

            return clearSucceed;
        }
        #endregion

    }
}

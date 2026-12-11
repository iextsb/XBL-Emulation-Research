using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Text;
using System.IO;
using System.Security.Cryptography;
using Microsoft.WindowsAzure;
using Microsoft.WindowsAzure.StorageClient;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    /// <summary>
    /// This class is used to retrieve or upload a file to Azure Storage
    /// </summary>
    public class BlobClient
    {
        protected string _storageAccountName = "devstoreaccount1";
        protected string _storageKey = "Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==";
        protected StorageCredentials _storageCredentials;
        protected Uri _blobBaseAddress = new Uri("http://127.0.0.1:10000/devstoreaccount1");
        protected CloudBlobContainer _blobContainer;
        protected CloudBlobClient _blobClient;

        private BlobClient()
        {
        }

        public BlobClient(string storageAccount, string storageKey, string cloudBaseAddress)
        {
            _storageAccountName = storageAccount;
            _storageKey = storageKey;
            _storageCredentials = new StorageCredentialsAccountAndKey(_storageAccountName, _storageKey);
            _blobBaseAddress = new Uri(cloudBaseAddress);
            InitializeClient();
        }

        public BlobClient(string accessToken, string cloudBaseAddress)
        {
            _storageCredentials = new StorageCredentialsSharedAccessSignature(accessToken);
            _blobBaseAddress = new Uri(cloudBaseAddress);
            _blobClient = new CloudBlobClient(_blobBaseAddress, _storageCredentials);
            try
            {
                InitializeClient();
            }
            catch
            {
                //Access Token may fail to "ListContainers"
                BlobContainer = "fffe07d1";
            }
        }

        public BlobClient(StorageAccountInformation storageAccountInformation)
            : this(storageAccountInformation.StorageAccount, storageAccountInformation.StorageKey, storageAccountInformation.CloudBaseAddress)
        {
        }

        public BlobClient(string fullSASUrl)
        {
            Uri fullSASUri = new Uri(fullSASUrl);
            _storageCredentials = new StorageCredentialsSharedAccessSignature(GetSASSignatureFromSASUrl(fullSASUri));
            _blobBaseAddress = new Uri(GetCloudBaseAddressFromSASUrl(fullSASUri));
            //_blobBaseAddress = fullSASUri;
            _blobClient = new CloudBlobClient(_blobBaseAddress, _storageCredentials);
            BlobContainer = GetBlobContainerFromSASUrl(fullSASUri);
        }

        public BlobClient(Uri fullSASUri)
        {
            _storageCredentials = new StorageCredentialsSharedAccessSignature(GetSASSignatureFromSASUrl(fullSASUri));
            _blobBaseAddress = new Uri(GetCloudBaseAddressFromSASUrl(fullSASUri));
            _blobClient = new CloudBlobClient(_blobBaseAddress, _storageCredentials);
            BlobContainer = GetBlobContainerFromSASUrl(fullSASUri);
        }

        public BlobClient(StorageCredentials storageCredentials, string cloudBaseAddress)
        {
            _storageCredentials = storageCredentials;
            _blobBaseAddress = new Uri(cloudBaseAddress);
            InitializeClient();
        }

        protected void InitializeClient()
        {
            _blobClient = new CloudBlobClient(_blobBaseAddress, _storageCredentials);
            if (_blobContainer == null)
            {
                List<CloudBlobContainer> containerList = _blobClient.ListContainers().ToList<CloudBlobContainer>();
                if (containerList.Count > 0)
                {
                    _blobContainer = containerList[0];
                }
            }
            else
            {
                _blobContainer = _blobClient.GetContainerReference(BlobContainer);
            }
        }

        public string StorageAccount
        {
            //get { return _storageAccountName; }
            set
            {
                _storageAccountName = value;
                _storageCredentials = new StorageCredentialsAccountAndKey(_storageAccountName, _storageKey);
                InitializeClient();
            }
        }

        public string StorageKey
        {
            set
            {
                _storageKey = value;
                _storageCredentials = new StorageCredentialsAccountAndKey(_storageAccountName, _storageKey);
                InitializeClient();
            }
        }

        public string AccessToken
        {
            set
            {
                _storageCredentials = new StorageCredentialsSharedAccessSignature(value);
                InitializeClient();
            }
        }

        public string CloudBaseAddress
        {
            get { return _blobBaseAddress.AbsoluteUri; }
            set { _blobBaseAddress = new Uri(value); InitializeClient(); }
        }

        public StorageCredentials Credentials
        {
            get { return _storageCredentials; }
            set { _storageCredentials = value; InitializeClient(); }
        }

        public string BlobContainer
        {
            get { return _blobContainer.Name; }
            set
            {
                _blobContainer = _blobClient.GetContainerReference(value);
            }
        }

        #region MD5Hash
        public static string GetMD5HashString(byte[] inputBytes)
        {
            byte[] byteMD5 = GetMD5Hash(inputBytes);
            return Convert.ToBase64String(byteMD5);
        }

        public static string GetMD5HashString(string inputString)
        {
            byte[] byteMD5 = GetMD5Hash(inputString);
            return Convert.ToBase64String(byteMD5);
        }

        public static string GetMD5HashString(Stream inputStream)
        {
            byte[] byteMD5 = GetMD5Hash(inputStream);
            return Convert.ToBase64String(byteMD5);
        }

        public static byte[] GetMD5Hash(byte[] inputBytes)
        {
            MD5 md5Hasher = MD5.Create();
            byte[] byteMD5 = md5Hasher.ComputeHash(inputBytes);

            return byteMD5;
        }

        public static byte[] GetMD5Hash(string inputString)
        {
            MD5 md5Hasher = MD5.Create();
            byte[] byteMD5 = md5Hasher.ComputeHash(Encoding.Default.GetBytes(inputString));

            return byteMD5;
        }

        public static byte[] GetMD5Hash(Stream inputStream)
        {
            MD5 md5Hasher = MD5.Create();
            byte[] byteMD5 = md5Hasher.ComputeHash(inputStream);
            inputStream.Position = 0;

            return byteMD5;
        }
        #endregion

        #region SharedAccessSignature
        public static string GetCloudBaseAddressFromSASUrl(Uri sasUri)
        {
            StringBuilder cloudBaseAddress = new StringBuilder();

            cloudBaseAddress.AppendFormat("{0}://{1}/", sasUri.Scheme, sasUri.Authority);
            if ((sasUri.Segments.Length > 2) &&
                (sasUri.Segments[1] == "devstoreaccount1/"))
            {
                cloudBaseAddress.Append("devstoreaccount1");
            }
            return cloudBaseAddress.ToString();
        }

        public static string GetBlobContainerFromSASUrl(Uri sasUri)
        {
            string blobContainer = "";

            if ((sasUri.Segments.Length > 2) &&
                (sasUri.Segments[1] == "devstoreaccount1/"))
            {
                // AbsolutePath = /devstoreaccount1/Container/Xuid/FileName.TransactionId
                blobContainer = sasUri.Segments[2];
            }
            else
            {
                // AbsolutePath = /Container/Xuid/FileName.TransactionId
                // 1 initial slashes so the container is Segment[1]
                blobContainer = sasUri.Segments[1];
            }
            blobContainer = blobContainer.Trim(new char[1] { '/' });

            return blobContainer;
        }

        public static string GetSASSignatureFromSASUrl(Uri sasUri)
        {
            string sasSignature = sasUri.Query.Trim(new char[1] { '?' });

            return sasSignature;
        }
        #endregion

        public List<string> GetContainers()
        {
            List<string> containerNameList = new List<string>();

            List<CloudBlobContainer> containerList = _blobClient.ListContainers().ToList<CloudBlobContainer>();
            foreach (CloudBlobContainer blobContainer in containerList)
            {
                containerNameList.Add(blobContainer.Name);
            }

            return containerNameList;
        }

        public CloudBlobContainer CreateContainer(string containerName)
        {
            CloudBlobContainer blobContainer = _blobClient.GetContainerReference(containerName);
            blobContainer.CreateIfNotExist();

            return blobContainer;
        }

        public bool DeleteContainer(string containerName)
        {
            bool success = true;
            try
            {
                CloudBlobContainer blobContainer = _blobClient.GetContainerReference(containerName);
                blobContainer.Delete();
            }
            catch
            {
                success = false;
            }
            return success;
        }

        public List<string> GetBlobList()
        {
            return GetBlobList("");
        }

        public List<string> GetBlobList(string container, string rootPath)
        {
            this.BlobContainer = container;
            return GetBlobList(rootPath);
        }

        public List<string> GetBlobList(string rootPath)
        {
            List<string> fileNameList = new List<string>();
            string separator = BlobContainer + "/";

            List<IListBlobItem> blobList;
            if (string.IsNullOrEmpty(rootPath))
            {
                blobList = _blobContainer.ListBlobs().ToList<IListBlobItem>();
            }
            else
            {
                CloudBlobDirectory rootDirectory = _blobContainer.GetDirectoryReference(rootPath);
                blobList = rootDirectory.ListBlobs().ToList<IListBlobItem>();
            }
            foreach (IListBlobItem blob in blobList)
            {
                if (blob.GetType() != typeof (CloudBlockBlob)) continue;

                int splitIndex = blob.Uri.LocalPath.IndexOf(separator) + separator.Length;

                fileNameList.Add(blob.Uri.LocalPath.Substring(splitIndex));
            }

            return fileNameList;
        }

        public List<string> GetFolderList()
        {
            return GetFolderList("");
        }

        public List<string> GetFolderList(string container, string rootPath)
        {
            this.BlobContainer = container;
            return GetFolderList(rootPath);
        }

        public List<string> GetFolderList(string rootPath)
        {
            List<string> folderNameList = new List<string>();

            List<IListBlobItem> blobList;
            if(string.IsNullOrEmpty(rootPath))
            {
                blobList = _blobContainer.ListBlobs().ToList<IListBlobItem>();
            }
            else
            {
                CloudBlobDirectory rootDirectory = _blobContainer.GetDirectoryReference(rootPath);
                blobList = rootDirectory.ListBlobs().ToList<IListBlobItem>();
            }
            foreach (IListBlobItem blob in blobList)
            {
                if (blob.GetType() == typeof(CloudBlobDirectory))
                {
                    folderNameList.Add(blob.Uri.LocalPath);
                }
            }

            return folderNameList;
        }

        #region GetBlob APIs
        public Stream GetBlobAsStream(string container, string blobPath)
        {
            this.BlobContainer = container;
            return GetBlobAsStream(blobPath);
        }

        public Stream GetBlobAsStream(string blobPath)
        {
            MemoryStream blobStream = null;
            if (!string.IsNullOrEmpty(blobPath))
            {
                blobStream = new MemoryStream();
                CloudBlockBlob blobBlock = _blobContainer.GetBlockBlobReference(blobPath);
                blobBlock.DownloadToStream(blobStream);
                blobStream.Seek(0, SeekOrigin.Begin);
            }
            return blobStream;
        }

        public void GetBlobAsFile(string container, string blobPath, string downloadFilename)
        {
            this.BlobContainer = container;
            GetBlobAsFile(blobPath, downloadFilename);
        }

        public void GetBlobAsFile(string blobPath, string downloadFilename)
        {
            if (!string.IsNullOrEmpty(blobPath))
            {
                CloudBlockBlob blobBlock = _blobContainer.GetBlockBlobReference(blobPath);
                blobBlock.DownloadToFile(downloadFilename);
            }
        }

        public BlobAttributes GetBlobAttributes(string blobPath)
        {
            BlobAttributes blobAttributes = null;
            if (!string.IsNullOrEmpty(blobPath))
            {
                CloudBlockBlob blobBlock = _blobContainer.GetBlockBlobReference(blobPath);
                blobBlock.FetchAttributes();
                blobAttributes = blobBlock.Attributes;
            }
            return blobAttributes;
        }

        public BlobProperties GetBlobProperties(string blobPath)
        {
            BlobProperties blobProperties = null;
            if (!string.IsNullOrEmpty(blobPath))
            {
                CloudBlockBlob blobBlock = _blobContainer.GetBlockBlobReference(blobPath);
                blobBlock.FetchAttributes();
                blobProperties = blobBlock.Properties;
            }
            return blobProperties;
        }

        public string GetBlobMD5(string blobPath)
        {
            string blobMD5 = null;
            if (!string.IsNullOrEmpty(blobPath))
            {
                CloudBlockBlob blobBlock = _blobContainer.GetBlockBlobReference(blobPath);
                blobBlock.FetchAttributes();
                blobMD5 = blobBlock.Properties.ContentMD5;
            }
            return blobMD5;
        }
        #endregion

        #region PutBlob APIs
        public void PutBlob(string container, string blobPath, Stream uploadStream)
        {
            this.BlobContainer = container;
            PutBlob(blobPath, uploadStream);
        }

        public void PutBlob(string blobPath, Stream uploadStream)
        {
            PutBlob(blobPath, uploadStream, GetMD5HashString(uploadStream));
        }

        public void PutBlob(string blobPath, Stream uploadStream, string contentMD5)
        {
            if (!string.IsNullOrEmpty(blobPath))
            {
                CloudBlockBlob blobBlock = _blobContainer.GetBlockBlobReference(blobPath);
                blobBlock.Properties.ContentMD5 = contentMD5;
                blobBlock.UploadFromStream(uploadStream);
                uploadStream.Position = 0;
            }
        }

        public void PutBlob(string container, string blobPath, string fileName)
        {
            this.BlobContainer = container;
            PutBlob(blobPath, fileName);
        }

        public void PutBlob(string blobPath, string fileName)
        {
            if (!string.IsNullOrEmpty(blobPath))
            {
                CloudBlockBlob blobBlock = _blobContainer.GetBlockBlobReference(blobPath);
                blobBlock.UploadFile(fileName);
            }
        }
        #endregion

        #region DownloadBlockList APIs
        public List<ListBlockItem> DownloadBlockList(string container, string blobPath)
        {
            this.BlobContainer = container;
            return DownloadBlockList(blobPath, BlockListingFilter.All);
        }

        public List<ListBlockItem> DownloadBlockList(string container, string blobPath, BlockListingFilter blockFilter)
        {
            this.BlobContainer = container;
            return DownloadBlockList(blobPath, blockFilter);
        }

        public List<ListBlockItem> DownloadBlockList(string blobPath)
        {
            return DownloadBlockList(blobPath, BlockListingFilter.All);
        }

        public List<ListBlockItem> DownloadBlockList(string blobPath, BlockListingFilter blockFilter)
        {
            List<ListBlockItem> blockList = new List<ListBlockItem>();
            if (!string.IsNullOrEmpty(blobPath))
            {
                CloudBlockBlob blobBlock = _blobContainer.GetBlockBlobReference(blobPath);
                blockList = blobBlock.DownloadBlockList(blockFilter).ToList<ListBlockItem>();
            }

            return blockList;
        }
        #endregion

        #region PutBlockList APIs
        public void PutBlockList(string container, string blobPath, string blobMD5, List<string> blockList)
        {
            this.BlobContainer = container;
            PutBlockList(blobPath, blobMD5, blockList);
        }

        public void PutBlockList(string blobPath, string blobMD5, List<string> blockList)
        {
            // Not going to error check the blockList length in case we want to put an empty block list
            CloudBlockBlob blobBlock = _blobContainer.GetBlockBlobReference(blobPath);
            blobBlock.Properties.ContentMD5 = blobMD5;
            blobBlock.PutBlockList(blockList);
        }
        #endregion

        #region PutBlock APIs
        public void PutBlock(string blobPath, string blockID, Stream blockStream)
        {
            PutBlock(blobPath, blockID, GetMD5HashString(blockStream), blockStream);
        }

        public void PutBlock(string blobPath, string blockID, string blockMD5, Stream blockStream)
        {
            if (!string.IsNullOrEmpty(blobPath))
            {
                CloudBlockBlob blobBlock = _blobContainer.GetBlockBlobReference(blobPath);
                blobBlock.PutBlock(blockID, blockStream, blockMD5);
                blockStream.Position = 0;
            }
        }
        #endregion

        #region DeleteBlob APIs
        public bool DeleteBlob(string container, string blobPath)
        {
            this.BlobContainer = container;
            return DeleteBlob(blobPath);
        }

        public bool DeleteBlob(string blobPath)
        {
            if (!string.IsNullOrEmpty(blobPath))
            {
                CloudBlockBlob blobBlock = _blobContainer.GetBlockBlobReference(blobPath);
                return blobBlock.DeleteIfExists();
            }
            return false;
        }
        #endregion

        #region SetMetadata APIs

        public void SetMetadata(string container, string blobPath, NameValueCollection metadata)
        {
            BlobContainer = container;

            SetMetadata(blobPath, metadata);
        }

        public void SetMetadata(string blobPath, NameValueCollection metadata)
        {
            if(string.IsNullOrEmpty(blobPath) || metadata == null)
            {
                return;
            }

            CloudBlob blob = _blobContainer.GetBlobReference(blobPath);

            foreach(string key in metadata.AllKeys)
            {
                blob.Metadata[key] = metadata[key];
            }

            blob.SetMetadata();
        }

        #endregion
    }
}

using System;
using Microsoft.WindowsAzure;
using Microsoft.WindowsAzure.StorageClient;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    /// <summary>
    /// This class is used to retrieve or upload table data to Azure Storage
    /// </summary>
    public class TableClient
    {
        protected string _storageAccountName;
        protected string _storageKey;
        protected StorageCredentials _storageCredentials;
        protected Uri _tableBaseAddress;
        protected CloudTableClient _tableClient;

        public TableClient()
        {
            StorageAccountInformation storageAccountInformation = XlfsConfiguration.XlfsTableStorage;
            _storageAccountName = storageAccountInformation.StorageAccount;
            _storageKey = storageAccountInformation.StorageKey;
            _tableBaseAddress = new Uri(storageAccountInformation.CloudBaseAddress);

            _storageCredentials = new StorageCredentialsAccountAndKey(_storageAccountName, _storageKey);
            InitializeClient();
        }

        public TableClient(string storageAccount, string storageKey, string cloudBaseAddress)
        {
            _storageAccountName = storageAccount;
            _storageKey = storageKey;
            _storageCredentials = new StorageCredentialsAccountAndKey(_storageAccountName, _storageKey);
            _tableBaseAddress = new Uri(cloudBaseAddress);
            InitializeClient();
        }

        public TableClient(string accessToken, string cloudBaseAddress)
        {
            _storageCredentials = new StorageCredentialsSharedAccessSignature(accessToken);
            _tableBaseAddress = new Uri(cloudBaseAddress);
            InitializeClient();
        }

        public TableClient(StorageCredentials storageCredentials, string cloudBaseAddress)
        {
            _storageCredentials = storageCredentials;
            _tableBaseAddress = new Uri(cloudBaseAddress);
            InitializeClient();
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
            get { return _tableBaseAddress.AbsoluteUri; }
            set { _tableBaseAddress = new Uri(value); InitializeClient(); }
        }

        public StorageCredentials Credentials
        {
            get { return _storageCredentials; }
            set { _storageCredentials = value; InitializeClient(); }
        }

        protected virtual void InitializeClient()
        {
            _tableClient = new CloudTableClient(_tableBaseAddress.AbsoluteUri, _storageCredentials);
        }


    }
}

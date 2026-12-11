using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Xml;
using Microsoft.WindowsAzure;
using Microsoft.WindowsAzure.StorageClient;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    /// <summary>
    /// This class is used to retrieve or upload queue data to Azure Storage
    /// </summary>
    public class QueueClient
    {
        protected string _storageAccountName;
        protected string _storageKey;
        protected StorageCredentials _storageCredentials;
        protected Uri _queueBaseAddress;
        protected CloudQueueClient _queueClient;

        public QueueClient()
        {
            StorageAccountInformation storageAccountInfo = XlfsConfiguration.XlfsQueueStorage;
            _storageAccountName = storageAccountInfo.StorageAccount;
            _storageKey = storageAccountInfo.StorageKey;
            _queueBaseAddress = new Uri(storageAccountInfo.CloudBaseAddress);

            _storageCredentials = new StorageCredentialsAccountAndKey(_storageAccountName, _storageKey);

            InitializeClient();
        }

        public QueueClient(string storageAccount, string storageKey, string cloudBaseAddress)
        {
            _storageAccountName = storageAccount;
            _storageKey = storageKey;
            _storageCredentials = new StorageCredentialsAccountAndKey(_storageAccountName, _storageKey);
            _queueBaseAddress = new Uri(cloudBaseAddress);
            InitializeClient();
        }

        public QueueClient(string accessToken, string cloudBaseAddress)
        {
            _storageCredentials = new StorageCredentialsSharedAccessSignature(accessToken);
            _queueBaseAddress = new Uri(cloudBaseAddress);
            InitializeClient();
        }

        public QueueClient(StorageCredentials storageCredentials, string cloudBaseAddress)
        {
            _storageCredentials = storageCredentials;
            _queueBaseAddress = new Uri(cloudBaseAddress);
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
            get { return _queueBaseAddress.AbsoluteUri; }
            set { _queueBaseAddress = new Uri(value); InitializeClient(); }
        }

        public StorageCredentials Credentials
        {
            get { return _storageCredentials; }
            set { _storageCredentials = value; InitializeClient(); }
        }

        protected virtual void InitializeClient()
        {
            _queueClient = new CloudQueueClient(_queueBaseAddress, _storageCredentials);
        }

        #region Queue Management

        public void CreateIfNotExist(string queueName)
        {
            CloudQueue queue = _queueClient.GetQueueReference(queueName);
            queue.CreateIfNotExist();
        }

        public void DeleteQueue(string queueName)
        {
            CloudQueue queue = _queueClient.GetQueueReference(queueName);
            queue.Delete();
        }

        public void Clear(string queueName)
        {
            CloudQueue queue = _queueClient.GetQueueReference(queueName);
            queue.Clear();
        }

        #endregion

        #region Queue Message APIs

        public CloudQueueMessage GetMessage(string queueName)
        {
            CloudQueue queue = _queueClient.GetQueueReference(queueName);

            return queue.GetMessage();
        }

        public CloudQueueMessage GetMessage(string queueName, TimeSpan visibilityTimeout)
        {
            CloudQueue queue = _queueClient.GetQueueReference(queueName);

            return queue.GetMessage(visibilityTimeout);
        }

        public void AddMessage(string queueName, CloudQueueMessage msg)
        {
            CloudQueue queue = _queueClient.GetQueueReference(queueName);
            queue.AddMessage(msg);
        }

        public void DeleteMessage(string queueName, CloudQueueMessage msg)
        {
            CloudQueue queue = _queueClient.GetQueueReference(queueName);
            queue.DeleteMessage(msg);
        }

        #endregion
    }
}

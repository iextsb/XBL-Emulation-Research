using System.Net;
using System.Collections.Generic;
using System.Xml;
using xonline.server.xlfs.common;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    public class XlfsAdminGetStorageAccount : XlfsWebRequest
    {
        [HttpQueryParameter("storageAccount")]
        public string StorageAccountName { get; set; }

        public StorageAccountTableEntry StorageAccount { get; protected set; }

        protected override string MethodName { get { return "xlfsAdminGetStorageAccount.ashx"; } }

        public override bool Execute()
        {
            return Execute(XlfsAdminServer);
        }

        protected override void ProcessResponse(HttpWebResponse response)
        {
            XmlReader reader = XmlReader.Create(response.GetResponseStream());
            reader.MoveToContent();
            XmlDocument doc = new XmlDocument();
            doc.Load(reader);

            ParseStorageAccountFromResponse(doc);
        }

        protected void ParseStorageAccountFromResponse(XmlDocument doc)
        {
            if( doc == null || 
                doc.DocumentElement == null ||
                doc.DocumentElement.Attributes["name"] == null ||
                doc.DocumentElement.Attributes["key"] == null ||
                doc.DocumentElement.Attributes["capacity"] == null ||
                doc.DocumentElement.Attributes["threshold"] == null )
            {
                StorageAccount = null;
                return;
            }

            StorageAccountTableEntry entry = new StorageAccountTableEntry();
            entry.PartitionKey = doc.DocumentElement.Attributes["name"].Value;
            entry.RowKey = "";
            entry.Key = doc.DocumentElement.Attributes["key"].Value;

            long capacity;
            if (!long.TryParse(doc.DocumentElement.Attributes["capacity"].Value, out capacity))
            {
                capacity = 0;
            }
            entry.Capacity = capacity;

            long threshold;
            if (!long.TryParse(doc.DocumentElement.Attributes["threshold"].Value, out threshold))
            {
                threshold = 0;
            }
            entry.Threshold = threshold;

            StorageAccount = entry;
        }

        public bool Verify()
        {
            StorageAccountTableClient storageAccountTableClient = new StorageAccountTableClient();
            List<StorageAccountTableEntry> storageAccountFromTable =
                storageAccountTableClient.SelectStorageAccount(StorageAccount.PartitionKey);

            foreach(StorageAccountTableEntry entry in storageAccountFromTable)
            {
                if(entry.PartitionKey != StorageAccount.PartitionKey) return false;
                if(entry.Key != StorageAccount.Key) return false;
                if(entry.Capacity != StorageAccount.Capacity) return false;
                if (entry.Threshold != StorageAccount.Threshold) return false;

                return true;
            }

            return false;
        }
    }
}

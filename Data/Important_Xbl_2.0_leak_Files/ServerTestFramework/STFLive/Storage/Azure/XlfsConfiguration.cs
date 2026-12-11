using System;
using System.Collections.Generic;
using System.Xml;
using xonline.server.xlfs.common;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    [System.ComponentModel.Description("Storage Account Information")]
    [System.ComponentModel.TypeConverter(typeof(System.ComponentModel.ExpandableObjectConverter))]
    public class StorageAccountInformation
    {
        public string CloudBaseAddress { get; set; }
        public string StorageAccount { get; set; }
        public string StorageKey { get; set; }
    }
    
    public class XlfsConfiguration
    {
        private static Uri _xlfsFdUri;
        public static Uri XlfsFdUri
        {
            get
            {
                if (_xlfsFdUri != null)
                {
                    return _xlfsFdUri;
                }

                UriBuilder ub = new UriBuilder();
                XmlNodeList xlfsNodeList = Global.Config.GetElementsByTagName("xlfs");
                if (xlfsNodeList.Count == 0)
                {
                    ub.Scheme = "http";
                    ub.Host = "127.0.0.1";
                    ub.Port = 81;
                }
                else
                {
                    XmlNode xlfsNode = xlfsNodeList[0];

                    try { ub.Scheme = xlfsNode.Attributes["scheme"].Value; }
                    catch { ub.Scheme = "http"; }
                    try { ub.Host = xlfsNode.Attributes["server"].Value; }
                    catch { ub.Host = "127.0.0.1"; }
                    try { ub.Port = Int32.Parse(xlfsNode.Attributes["port"].Value); }
                    catch { ub.Port = 81; }
                }

                _xlfsFdUri = ub.Uri;
                return _xlfsFdUri;
            }

            set { _xlfsFdUri = value; }
        }

        private static Uri _xlfsAdminFdUri;
        public static Uri XlfsAdminFdUri
        {
            get
            {
                if (_xlfsAdminFdUri != null)
                {
                    return _xlfsAdminFdUri;
                }

                UriBuilder ub = new UriBuilder();
                XmlNodeList xlfsNodeList = Global.Config.GetElementsByTagName("xlfsAdmin");
                if (xlfsNodeList.Count == 0)
                {
                    ub.Scheme = "http";
                    ub.Host = "127.0.0.1";
                    ub.Port = 8080;
                }
                else
                {
                    XmlNode xlfsNode = xlfsNodeList[0];

                    try { ub.Scheme = xlfsNode.Attributes["scheme"].Value; }
                    catch { ub.Scheme = "http"; }
                    try { ub.Host = xlfsNode.Attributes["server"].Value; }
                    catch { ub.Host = "127.0.0.1"; }
                    try { ub.Port = Int32.Parse(xlfsNode.Attributes["port"].Value); }
                    catch { ub.Port = 8080; }
                }

                _xlfsAdminFdUri = ub.Uri;
                return _xlfsAdminFdUri;
            }

            set { _xlfsAdminFdUri = value; }
        }

        private static Uri _xlfsTestFdUri;
        public static Uri XlfsTestFdUri
        {
            get
            {
                if (_xlfsTestFdUri != null)
                {
                    return _xlfsTestFdUri;
                }

                UriBuilder ub = new UriBuilder();
                XmlNodeList xlfsNodeList = Global.Config.GetElementsByTagName("xlfsTest");
                if (xlfsNodeList.Count == 0)
                {
                    ub.Scheme = "http";
                    ub.Host = "127.0.0.1";
                    ub.Port = 8085;
                }
                else
                {
                    XmlNode xlfsNode = xlfsNodeList[0];

                    try { ub.Scheme = xlfsNode.Attributes["scheme"].Value; }
                    catch { ub.Scheme = "http"; }
                    try { ub.Host = xlfsNode.Attributes["server"].Value; }
                    catch { ub.Host = "127.0.0.1"; }
                    try { ub.Port = Int32.Parse(xlfsNode.Attributes["port"].Value); }
                    catch { ub.Port = 8085; }
                }

                _xlfsTestFdUri = ub.Uri;
                return _xlfsTestFdUri;
            }

            set { _xlfsTestFdUri = value; }
        }

        private static StorageAccountInformation _xlfsTableStorage;
        public static StorageAccountInformation XlfsTableStorage
        {
            get
            {
                if (_xlfsTableStorage != null)
                {
                    return _xlfsTableStorage;
                }

                XmlNodeList xlfsTableNodes = Global.Config.GetElementsByTagName("xlfstable");
                if (xlfsTableNodes.Count == 0)
                {
                    _xlfsTableStorage = new StorageAccountInformation
                    {
                        CloudBaseAddress = "http://127.0.0.1:10002/devstoreaccount1",
                        StorageAccount = "devstoreaccount1",
                        StorageKey = "Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw=="
                    };
                }
                else
                {
                    XmlNode xlfsTableNode = xlfsTableNodes[0];

                    _xlfsTableStorage = new StorageAccountInformation
                    {
                        CloudBaseAddress =
                            xlfsTableNode.Attributes["cloudBaseAddress"].Value,
                        StorageAccount = xlfsTableNode.Attributes["storageAccount"].Value,
                        StorageKey = xlfsTableNode.Attributes["storageKey"].Value
                    };
                }

                return _xlfsTableStorage;
            }

            set { _xlfsTableStorage = value; }
        }

        private static StorageAccountInformation _xlfsQueueStorage;
        public static StorageAccountInformation XlfsQueueStorage
        {
            get
            {
                if (_xlfsQueueStorage != null)
                {
                    return _xlfsQueueStorage;
                }

                XmlNodeList xlfsQueueNodes = Global.Config.GetElementsByTagName("xlfsqueue");
                if (xlfsQueueNodes.Count == 0)
                {
                    _xlfsQueueStorage = new StorageAccountInformation
                    {
                        CloudBaseAddress = "http://127.0.0.1:10001/devstoreaccount1",
                        StorageAccount = "devstoreaccount1",
                        StorageKey = "Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw=="
                    };
                }
                else
                {
                    XmlNode xlfsQueueNode = xlfsQueueNodes[0];

                    _xlfsQueueStorage = new StorageAccountInformation
                    {
                        CloudBaseAddress =
                            xlfsQueueNode.Attributes["cloudBaseAddress"].Value,
                        StorageAccount = xlfsQueueNode.Attributes["storageAccount"].Value,
                        StorageKey = xlfsQueueNode.Attributes["storageKey"].Value
                    };
                }

                return _xlfsQueueStorage;
            }

            set { _xlfsQueueStorage = value; }
        }

        private static Dictionary<string, StorageAccountInformation> _xlfsBlobStorage;
        public static Dictionary<string, StorageAccountInformation> XlfsBlobStorage
        {
            get
            {
                if (_xlfsBlobStorage != null)
                {
                    return _xlfsBlobStorage;
                }

                Dictionary<string, StorageAccountInformation> blobStorageAccounts = new Dictionary<string, StorageAccountInformation>();

                // If there are storage accounts already defined in the table, then we'll use them over
                // <xlfsblob> elements in stf.xml.
                StorageAccountTableClient storageAccountTableClient = new StorageAccountTableClient();
                List<StorageAccountTableEntry> storageAccountListFromTable = storageAccountTableClient.Select();
                
                XmlNodeList xlfsBlobNodes = Global.Config.GetElementsByTagName("xlfsblob");

                if (storageAccountListFromTable.Count == 0 && xlfsBlobNodes.Count == 0)
                {
                    throw new UnexpectedTestResultException(
                        "No blob storage accounts defined in either the StorageAccountTable or in <xlfsblob> elements in stf.xml.  Unable to proceed with tests.");
                }

                if (storageAccountListFromTable.Count != 0)
                {
                    foreach (StorageAccountTableEntry entry in storageAccountListFromTable)
                    {
                        StorageAccountInformation storageAccountInformation = new StorageAccountInformation
                            {
                                StorageAccount = entry.PartitionKey,
                                StorageKey = entry.Key,
                                CloudBaseAddress = string.Format("https://{0}.blob.core.windows.net:443/", entry.PartitionKey)
                            };

                        blobStorageAccounts.Add(entry.PartitionKey, storageAccountInformation);
                    }
                }
                else if(xlfsBlobNodes.Count != 0)
                {
                    foreach (XmlNode xlfsBlobNode in xlfsBlobNodes)
                    {
                        StorageAccountInformation storageAccountInformation = new StorageAccountInformation
                            {
                                StorageAccount = xlfsBlobNode.Attributes["storageAccount"].Value,
                                StorageKey = xlfsBlobNode.Attributes["storageKey"].Value,
                                CloudBaseAddress = xlfsBlobNode.Attributes["cloudBaseAddress"].Value
                            };

                        blobStorageAccounts.Add(storageAccountInformation.StorageAccount, storageAccountInformation);
                    }
                }

                if (blobStorageAccounts.Count == 0)
                {
                    StorageAccountInformation storageAccountInformation = new StorageAccountInformation
                    {
                        CloudBaseAddress = "http://127.0.0.1:10002/devstoreaccount1",
                        StorageAccount = "devstoreaccount1",
                        StorageKey = "Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw=="
                    };

                    blobStorageAccounts.Add(storageAccountInformation.StorageAccount, storageAccountInformation);
                }

                _xlfsBlobStorage = blobStorageAccounts;
                return _xlfsBlobStorage;
            }

            set { _xlfsBlobStorage = value; }
        }
    }
}

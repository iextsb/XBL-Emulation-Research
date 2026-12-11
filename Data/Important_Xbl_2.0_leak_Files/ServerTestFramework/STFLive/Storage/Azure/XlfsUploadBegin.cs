using System;
using System.Net;
using System.Collections.Generic;

using xonline.server.xlfs.common;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    public class XlfsUploadBegin : XlfsWebRequest
    {
        [HttpQueryParameter("fn", Required=true)]
        public String FileName { get; set; }
        [HttpHeaderParameter("Content-MD5")]
        public Byte[] FileHash { get; set; }
        [HttpHeaderParameter("x-ms-on-behalf-user-xuid", FormatString = "0x{0:X16}")]
        public UInt64? UserXuid { get; set; }
        [HttpHeaderParameter("x-ms-on-behalf-titleid", FormatString = "0x{0:X8}")]
        public UInt32? TitleId { get; set; }
        [HttpHeaderParameter("x-ms-transaction-id", Required=false)]
        public String TransactionId { get; set; }

        public String StorageUri { get; protected set; }

        protected override string MethodName { get { return "UploadBegin.ashx"; } }

        protected override void ProcessResponse(HttpWebResponse response)
        {
            StorageUri = response.Headers[HttpResponseHeader.Location];

            string transactionId = response.Headers["x-ms-transaction-id"];
            TransactionId = transactionId;
        }

        /// <summary>
        /// Default constructor.
        /// </summary>
        public XlfsUploadBegin()
        {}

        /// <summary>
        /// Copy constructor.
        /// </summary>
        /// <param name="beginReq"></param>
        public XlfsUploadBegin(XlfsUploadBegin beginReq)
        {
            FileName = beginReq.FileName;
            FileHash = beginReq.FileHash;
            UserXuid = beginReq.UserXuid;
            TitleId = beginReq.TitleId;
            TransactionId = beginReq.TransactionId;
            StorageUri = beginReq.StorageUri;
            SamlParameters = new ServerTestFramework.STS.GetSecurityTokenParameters(beginReq.SamlParameters);
        }

        public bool Verify()
        {
            bool verifyPassed = true;
            BlobTableClient blobTableClient = new BlobTableClient();
            List<BlobTableEntry> blobTableList = new List<BlobTableEntry>();
            blobTableList = blobTableClient.SelectBlob(UserXuid.Value, TransactionId);
            if (blobTableList.Count != 1)
            {
                Global.RO.Error("File not found in BlobTable");
                return false;
            }
            // UserXuid and the TransactionId are the PartitionKey and RowKey and don't need to be checked
            if (blobTableList[0].Filename != FileName)
            {
                Global.RO.Error("FileName in table does not match Request. {0} : {1}", blobTableList[0].Filename, FileName);
                Global.RO.Error("{0} : Request", FileName);
                Global.RO.Error("{0} : Server", blobTableList[0].Filename);
                verifyPassed = false;
            }
            if (blobTableList[0].TitleId != unchecked((int)TitleId))
            {
                Global.RO.Error("TitleId in table does not match Request. {0} : {1}", blobTableList[0].TitleId, TitleId);
                verifyPassed = false;
            }
            if (blobTableList[0].MD5 != Convert.ToBase64String(FileHash))
            {
                Global.RO.Error("MD5 in table does not match Request {0}:{1}", blobTableList[0].MD5, Convert.ToBase64String(FileHash));
                verifyPassed = false;
            }
            if (String.IsNullOrEmpty(blobTableList[0].StorageAccount) == true)
            {
                Global.RO.Error("StorageAccount in table was not set {0}", blobTableList[0].StorageAccount);
                verifyPassed = false;
            }
            return verifyPassed;
        }

        public void CleanUp()
        {
            if (UserXuid.HasValue == true)
            {
                BlobTableClient blobTableClient = new BlobTableClient();
                List<BlobTableEntry> blobTableList = blobTableClient.SelectBlob(UserXuid.Value, TransactionId);
                if (blobTableList.Count == 1)
                {
                    blobTableClient.SafeDeleteBlobTableEntry(blobTableList[0]);
                }
            }
        }
        
    }
}

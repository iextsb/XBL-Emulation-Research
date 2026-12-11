using System;
using System.Text;
using System.Net;
using System.Collections.Generic;
using ServerTestFramework;

using xonline.server.xlfs.common;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    public class XlfsUploadEnd : XlfsWebRequest
    {
        [HttpHeaderParameter("x-ms-on-behalf-user-xuid", FormatString = "0x{0:X16}")]
        public UInt64? UserXuid { get; set; }
        [HttpHeaderParameter("x-ms-on-behalf-titleid", FormatString = "0x{0:X8}")]
        public UInt32? TitleId { get; set; }
        [HttpHeaderParameter("x-ms-transaction-id")]
        public String TransactionId { get; set; }
        [HttpHeaderParameter("Content-MD5")]
        public Byte[] FileHash { get; set; }

        //Added FileName parameter to facilitate more efficient Verification to avoid table scan verifies
        public String FileName { get; set; }
        //Optional for verification
        public Int64? FileLength { get; set; }

        protected override string MethodName { get { return "UploadEnd.ashx"; } }

        protected override void ProcessResponse(HttpWebResponse response) { }

        public bool Verify()
        {
            bool verifyPassed = true;
            FileTableLastUpdateClient fileTableClient = new FileTableLastUpdateClient();
            List<FileTableLastUpdateEntry> fileList = new List<FileTableLastUpdateEntry>();
            if (String.IsNullOrEmpty(FileName))
            {
                //Table Scan search from available file info
                fileList = fileTableClient.SelectTransaction(UserXuid.Value, TransactionId);
            }
            else
            {
                //If we have the FileName do the more efficient SelectFile
                fileList = fileTableClient.SelectFile(UserXuid.Value, TitleId.Value, FileName, DateTimeOfExecute);
            }
            if (fileList.Count != 1)
            {
                Global.RO.Error("File not found in FileTable");
                return false;
            }
            if (String.IsNullOrEmpty(fileList[0].Filename) == true)
            {
                Global.RO.Error("FileName in table was not set {0}", fileList[0].Filename);
                verifyPassed = false;
            }
            if (fileList[0].TitleId != unchecked((int)TitleId))
            {
                Global.RO.Error("TitleId in table does not match Request {0}:{1}", fileList[0].TitleId, TitleId);
                verifyPassed = false;
            }
            if (fileList[0].TransactionId != TransactionId)
            {
                Global.RO.Error("TransactionId in table does not match Request {0}:{1}", fileList[0].TransactionId, TransactionId);
                verifyPassed = false;
            }
            if (String.IsNullOrEmpty(fileList[0].StorageAccount) == true)
            {
                Global.RO.Error("StorageAccount in table was not set {0}", fileList[0].StorageAccount);
                verifyPassed = false;
            }
            if ((FileLength.HasValue) == true && (fileList[0].Size != FileLength))
            {
                Global.RO.Error("FileLength in table does not match Request {0}:{1}", fileList[0].Size, FileLength);
                verifyPassed = false;
            }
            if (fileList[0].LastUpdate == null)
            {
                Global.RO.Error("LastUpdate in table was not set {0}", fileList[0].LastUpdate);
                verifyPassed = false;
            }

            //Check the BlobTable to make sure the UploadEnd removed the entry when updating the FileTable
            BlobTableClient blobTableClient = new BlobTableClient();
            List<BlobTableEntry> blobTableList = blobTableClient.SelectBlob(UserXuid.Value, TransactionId);
            if (blobTableList.Count != 0)
            {
                Global.RO.Error("File still found in BlobTable. Should have been cleaned up by UploadEnd");
                verifyPassed = false;
            }
            
            return verifyPassed;
        }

        public void CleanUp()
        {
            if ((UserXuid.HasValue == true) && (TitleId.HasValue == true))
            {
                FileTableLastUpdateClient fileTableClient = new FileTableLastUpdateClient();
                List<FileTableLastUpdateEntry> fileList;
                if (String.IsNullOrEmpty(FileName))
                {
                    //Table Scan search from available file info
                    fileList = fileTableClient.SelectTransaction(UserXuid.Value, TransactionId);
                }
                else
                {
                    //If we have the FileName do the more efficient SelectFile
                    fileList = fileTableClient.SelectFile(UserXuid.Value, TitleId.Value, FileName, DateTimeOfExecute);
                }
                if (fileList.Count == 1)
                {
                    XLFSClient xlfsClient = new XLFSClient();
                    xlfsClient.SafeRemoveFile(UserXuid.Value, fileList[0].Filename, TitleId.Value, DateTimeOfExecute);
                }
            }
        }
    }
}

using System.IO;
using System.Net;
using System.Text;
using xonline.server.xlfs.common;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    public class XlfsAdminPutStorageAccount : XlfsWebRequest
    {
        protected override string MethodName { get { return "xlfsAdminPutStorageAccount.ashx"; } }
        protected override string RequestMethod { get { return "POST"; } }

        public StorageAccountTableEntry StorageAccount { get; set; }

        protected override void WriteRequest(HttpWebRequest request)
        {
            string requestBody = string.Format(
                "<StorageAccount name=\"{0}\" key=\"{1}\" capacity=\"{2}\" threshold=\"{3}\" />",
                StorageAccount.PartitionKey,
                StorageAccount.Key,
                StorageAccount.Capacity,
                StorageAccount.Threshold);

            ASCIIEncoding encoding = new ASCIIEncoding();
            byte[] encodedBody = encoding.GetBytes(requestBody);
            request.ContentLength = encodedBody.Length;

            Stream stream = request.GetRequestStream();
            stream.Write(encodedBody, 0, encodedBody.Length);
        }

        public override bool Execute()
        {
            return Execute(XlfsAdminServer);
        }

        public bool Verify()
        {
            return true;
        }
    }
}

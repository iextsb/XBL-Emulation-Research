using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

using xonline.server.xlfs.common;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    public class XlfsAdminGetChangedBlobs : XlfsAdminGetChangedBlobsContinue
    {
        [HttpQueryParameter("start", FormatString="u")]
        public DateTime? StartTime { get; set; }
        [HttpQueryParameter("end", FormatString="u")]
        public DateTime? EndTime { get; set; }
        [HttpQueryParameter("continuation", Required = false)]
        public string Continuation { get; set; }
        [HttpQueryParameter("maxresults", Required = false)]
        public int? MaxResults { get; set; }
        
        public List<FileTableLastUpdateEntry> Files { get; protected set; }

        protected override string MethodName { get { return "xlfsAdminGetChangedBlobs.ashx"; } }

        protected override void ProcessResponse(XDocument doc)
        {
            if (doc == null || doc.Root == null)
            {
                throw new NullReferenceException("XML document was null, or did not contain a root element.");
            }

            base.ProcessResponse(doc);
            ParseFilesFromResponse(doc);
            ParseContinuationFromResponse(doc);
        }

        protected void ParseFilesFromResponse(XDocument doc)
        {
            var fileEntries = (from fileNode in doc.Root.Element("Files").Elements("File")
                    select new FileTableLastUpdateEntry
                    {
                        Filename = fileNode.Element("FileName").Value,
                        UserXuid = ParseInt64OrDefault(fileNode.Element("Xuid").Value),
                        TransactionId = fileNode.Element("TransactionId").Value,
                        StorageAccount = fileNode.Element("StorageAccount").Value,
                        LastUpdate = ParseDateTimeOrDefault(fileNode.Element("LastUpdate").Value),
                        Created = ParseDateTimeOrDefault(fileNode.Element("Created").Value),
                        Size = ParseInt32OrDefault(fileNode.Element("Size").Value)
                    }).ToList();

            fileEntries.ForEach(entry =>
                entry.PartitionKey = FileTableLastUpdateClient.GetPartitionKey(
                    0, //entry.UserXuid,
                    0, //entry.TitleId,
                    entry.Filename,
                    entry.LastUpdate.Value));

            Files = fileEntries;
        }

        protected void ParseContinuationFromResponse(XDocument doc)
        {
            string continuation = null;

            XElement continuationElement = doc.Root.Element("Continuation");
            if (continuationElement != null)
            {
                continuation = continuationElement.Value;
            }

            Continuation = continuation;
        }

        public new bool Verify()
        {
            bool verifyPassed = base.Verify();
            DateTime endTime = DateTimeOfExecute;
            if (EndTime.HasValue)
                endTime = EndTime.Value;
            DateTime startTime = new DateTime(endTime.Year, endTime.Month, endTime.Day, endTime.Hour, 0, 0, endTime.Kind);
            if (StartTime.HasValue)
                startTime = StartTime.Value;
            UInt32 titleId = 0xFFFE07D1;
            if (TitleId.HasValue)
                titleId = TitleId.Value;

            FileTableLastUpdateClient fileClient = new FileTableLastUpdateClient();
            List<FileTableLastUpdateEntry> serverList = fileClient.SelectTimeSpanSortedMax(startTime, endTime, titleId, 1000);
            List<FileTableLastUpdateEntry> foundList = new List<FileTableLastUpdateEntry>();
            if ((MaxResults.HasValue && MaxResults.Value > 0 ? Math.Min(MaxResults.Value, serverList.Count) : serverList.Count) != Files.Count)
            {
                Global.RO.Error("File Count in table does not match XlfsAdminGetChangedBlobs result {0}:{1}", serverList.Count, Files.Count);
                verifyPassed = false;
            }
            foreach (FileTableLastUpdateEntry resultsFile in Files)
            {
                bool fileFound = false;
                foreach (FileTableLastUpdateEntry serverFile in serverList)
                {
                    // The "FileName" is only unique to the userId
                    if ((resultsFile.Filename == serverFile.Filename) && (resultsFile.UserXuid == serverFile.UserXuid))
                    {
                        fileFound = true;
                        if (resultsFile.TransactionId != serverFile.TransactionId)
                        {
                            Global.RO.Error("File \"{0}\" has TransactionId mismatch between results and server. {1} : {2}",
                                resultsFile.Filename, resultsFile.TransactionId, serverFile.TransactionId);
                            verifyPassed = false;
                        }
                        if (resultsFile.StorageAccount != serverFile.StorageAccount)
                        {
                            Global.RO.Error("File \"{0}\" has StorageAccount mismatch between results and server. {1} : {2}",
                                resultsFile.Filename, resultsFile.StorageAccount, serverFile.StorageAccount);
                            verifyPassed = false;
                        }
                        if (resultsFile.Size != serverFile.Size)
                        {
                            Global.RO.Error("File \"{0}\" has Size mismatch between results and server. {1} : {2}",
                                resultsFile.Filename, resultsFile.Size, serverFile.Size);
                            verifyPassed = false;
                        }
                        if (!StorageInfo.ContainsKey(resultsFile.StorageAccount))
                        {
                            Global.RO.Error("File \"{0}\" has StorageAccount \"{1}\" info missing in the SAS Information.",
                                resultsFile.Filename, resultsFile.StorageAccount);
                            verifyPassed = false;
                        }
                        //else
                        //{
                        //    SASInfo fileSAS = StorageInfo[resultsFile.StorageAccount];
                        //    string sasFileUrl = String.Format("{0}/{1}/{2}/{3}.{4}{5}",
                        //        fileSAS.StorageUri, fileSAS.Container, resultsFile.PartitionKey,
                        //        System.Web.HttpUtility.UrlEncode(resultsFile.Filename), resultsFile.TransactionId, fileSAS.Signature);
                        //    Global.RO.Debug(sasFileUrl);
                        //}
                        foundList.Add(serverFile);
                    }
                }
                if (!fileFound)
                {
                    Global.RO.Error("File \"{0}\" in results should not have been returned.", resultsFile.Filename);
                    verifyPassed = false;
                }
            }

            if (verifyPassed == false)
            {
                Global.RO.Error("StartTime: \"{0}\".", startTime.ToString());
                Global.RO.Error("EndTime:   \"{0}\".", endTime.ToString());
                Global.RO.Error("TitleID:   \"{0}\".", titleId.ToString("x8"));
            }
            return verifyPassed;
        }

        public FileTableLastUpdateEntry GetFile(ulong userXuid, string fileName)
        {
            FileTableLastUpdateEntry foundFile = null;
            foreach (FileTableLastUpdateEntry tempFileEntry in Files)
            {
                // The "FileName" is only unique to the userId
                if ((tempFileEntry.Filename == fileName) && (tempFileEntry.UserXuid == unchecked((long)userXuid)))
                {
                    foundFile = tempFileEntry;
                }
            }

            return foundFile;
        }
    }
}

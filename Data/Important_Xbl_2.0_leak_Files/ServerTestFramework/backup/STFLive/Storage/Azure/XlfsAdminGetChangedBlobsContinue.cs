using System;
using System.Linq;
using System.Net;
using System.Text;
using System.Collections.Generic;
using System.Xml;
using System.Xml.XPath;
using ServerTestFramework;
using ServerTestFramework.Utilities;

using xonline.server.xlfs.common;
using System.Xml.Linq;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    public class XlfsAdminGetChangedBlobsContinue : XlfsWebRequest
    {
        [HttpQueryParameter("titleid", FormatString = "{0:X8}")]
        public UInt32? TitleId { get; set; }

        public Dictionary<String,SASInfo> StorageInfo { get; protected set; }

        protected override string MethodName { get { return "xlfsAdminGetChangedBlobsContinue.ashx"; } }

        public override bool Execute()
        {
            return base.Execute(XlfsAdminServer);
        }

        protected override void ProcessResponse(HttpWebResponse response)
        {
            XDocument doc = XDocument.Load(XmlReader.Create(response.GetResponseStream()));
            ProcessResponse(doc);
        }

        protected virtual void ProcessResponse(XDocument doc)
        {
            ParseSASFromResponse(doc);
        }

        protected void ParseSASFromResponse(XDocument doc)
        {
            var sasInfos = from sasNode in doc.Root.Element("StorageAccounts").Elements("SAS")
                              select new SASInfo
                              {
                                  StorageAccount = sasNode.Element("StorageAccount").Value,
                                  StorageUri = new Uri(sasNode.Element("URI").Value),
                                  Container = sasNode.Element("Container").Value,
                                  Signature = sasNode.Element("Signature").Value,
                                  Expiry = ParseDateTimeOrDefault(sasNode.Element("Expiry").Value)
                              };

            StorageInfo = sasInfos.ToDictionary(sasInfo => sasInfo.StorageAccount);
        }

        public bool Verify()
        {
            bool verifyPassed = true;
            if ((StorageInfo == null) || (StorageInfo.Count == 0))
            {
                Global.RO.Error("No SAS Info returned by XlfsAdminGetChangedBlobs");
                return false;
            }
            foreach (SASInfo sasInfo in StorageInfo.Values)
            {
                UInt32 titleId = 0xFFFE07D1;
                if (TitleId.HasValue)
                {
                    titleId = TitleId.Value;
                }
                if (sasInfo.Container != titleId.ToString("x8"))
                {
                    Global.RO.Error("Container returned by XlfsAdminGetChangedBlobs does not match TitleId {0}:{1}", sasInfo.Container, titleId.ToString("x8"));
                    verifyPassed = false;
                }
                if ((sasInfo.StorageAccount == null) || (sasInfo.StorageUri == null) ||
                    (sasInfo.Container == null) || (sasInfo.Signature == null) ||
                    (sasInfo.Expiry == null))
                {
                    Global.RO.Error("Incomplete SAS Info returned by XlfsAdminGetChangedBlobs");
                    verifyPassed = false;
                }
            }
            return verifyPassed;
        }
    }

    public class SASInfo
    {
        public String StorageAccount { get; set; }
        public Uri StorageUri { get; set; }
        public String Container { get; set; }
        public String Signature { get; set; }
        public DateTime Expiry { get; set; }
    }
}

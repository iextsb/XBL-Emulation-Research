using System;
using System.Net;
using System.Text;
using System.Collections.Generic;
using System.Xml;
using System.Xml.XPath;
using ServerTestFramework;
using ServerTestFramework.Utilities;

using xonline.server.xlfs.common;

namespace ServerTestFramework.LiveService.Storage.Azure
{
    public class XlfsTestWriteFileEntries : XlfsWebRequest
    {
        [HttpQueryParameter("start")]
        public DateTime? StartTime { get; set; }
        [HttpQueryParameter("end")]
        public DateTime? EndTime { get; set; }
        [HttpQueryParameter("titleid", FormatString = "{0:X8}")]
        public UInt32? TitleId { get; set; }
        [HttpQueryParameter("xuid", FormatString = "{0:X16}")]
        public UInt64? UserXuid { get; set; }
        [HttpQueryParameter("files")]
        public UInt32? FileCount { get; set; }

        public Int32 ThreadId { get; protected set; }

        protected override string MethodName { get { return "xlfsTestWriteFileEntries.ashx"; } }

        public override bool Execute()
        {
            return base.Execute(XlfsTestServer);
        }

        protected override void ProcessResponse(HttpWebResponse response)
        {
            string threadIdString = response.Headers["threadid"];
            int threadId = 0;
            if (Int32.TryParse(threadIdString, out threadId) == false)
                threadId = 0;
            ThreadId = threadId;
        }

        public static bool WaitForComplete(int threadId, int timeout)
        {
            bool isComplete = false;
            XlfsTestIsWriteFileEntriesComplete isCompleteReq = new XlfsTestIsWriteFileEntriesComplete();
            isCompleteReq.ThreadId = threadId;

            DateTime startTime = DateTime.Now;
            do
            {
                System.Threading.Thread.Sleep(10000);
                if (isCompleteReq.Execute())
                    isComplete = isCompleteReq.IsComplete;
            }
            while ((isComplete == false) && (DateTime.Now - startTime < new TimeSpan(0, 0, timeout)));
            if (isComplete == true)
            {
                if (isCompleteReq.Succeeded == true)
                {
                    Global.RO.Debug("Batch Create Files completed in {0} with succeeded: {1}", isCompleteReq.ExecutionTime, isCompleteReq.Succeeded);
                }
                else
                {
                    Global.RO.Debug("Batch Create Files completed in {0} with succeeded: {1} - {2}", isCompleteReq.ExecutionTime, isCompleteReq.Succeeded, isCompleteReq.ErrorString);
                }
            }

            return isComplete;
        }

        public bool WaitForComplete(int timeout)
        {
            return WaitForComplete(ThreadId, timeout);
        }
    }
}

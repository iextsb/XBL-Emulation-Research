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
    public class XlfsTestIsWriteFileEntriesComplete : XlfsWebRequest
    {
        [HttpQueryParameter("threadid")]
        public Int32? ThreadId { get; set; }

        public Boolean IsComplete { get; protected set; }
        public Boolean Succeeded { get; protected set; }
        public TimeSpan ExecutionTime { get; protected set; }
        public String ErrorString { get; protected set; }

        protected override string MethodName { get { return "xlfsTestIsWriteFileEntriesComplete.ashx"; } }

        public override bool Execute()
        {
            return base.Execute(XlfsTestServer);
        }

        protected override void ProcessResponse(HttpWebResponse response)
        {
            string isCompleteString = response.Headers["complete"];
            bool isComplete = false;
            if (Boolean.TryParse(isCompleteString, out isComplete) == false)
                isComplete = false;
            if (isComplete == true)
            {
                string succeededString = response.Headers["succeeded"];
                bool succeeded = false;
                if (Boolean.TryParse(succeededString, out succeeded) == true)
                    Succeeded = succeeded;
                string executionTimeString = response.Headers["executiontime"];
                TimeSpan executionTime;
                if (TimeSpan.TryParse(executionTimeString, out executionTime) == true)
                    ExecutionTime = executionTime;
                ErrorString = response.Headers["errorstring"];
            }
            IsComplete = isComplete;
        }

    }
}

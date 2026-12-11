using System;

namespace ServerTestFramework.WebWidget
{
	public class RequestInfo
	{
		public string SubjectName;
		public string ClientIPPort;
		public string RequestId;

		public RequestInfo()
		{
			SubjectName = "DebugPartner";
			ClientIPPort = "1.1.1.1:1000";
			RequestId = "CAFEBABEDEADBEEF";
		}

		public RequestInfo(string subjectName)
		{
			SubjectName = subjectName;
			ClientIPPort = "1.1.1.1:1000";
			RequestId = "CAFEBABEDEADBEEF";
		}

		public RequestInfo(string subjectName, string clientIPPort, string requestId)
		{
			SubjectName = subjectName;
			ClientIPPort = clientIPPort;
			RequestId = requestId;
		}
	}
}

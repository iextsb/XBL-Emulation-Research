using System;
using System.IO;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using ServerTestFramework;
using ServerTestFramework.Web.Stats;
using ServerTestFramework.LiveService;
using xonline.common.config;

namespace ServerTestFramework.WebWidget
{
	public class WCStats : Stats
	{
		protected RequestInfo requestInfo = null;

		public WCStats() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.wcstats))
		{
		}

		public WCStats(IPEndPoint endpoint)
		{
			Url = "http://" + endpoint.ToString() + "/Stats/Stats.asmx";
			requestInfo = new RequestInfo();
		}

		public WCStats(IPEndPoint endpoint, CertificateEntry certificate)
		{
			Url = "https://" + endpoint.ToString() + "/Stats/Stats.asmx";
			this.ClientCertificates.Add(new X509Certificate(certificate.Cert));
		}

		public WCStats(IPEndPoint endpoint, X509Certificate certificate)
		{
			Url = "https://" + endpoint.ToString() + "/Stats/Stats.asmx";
			this.ClientCertificates.Add(certificate);
		}

		public WCStats(IPEndPoint endpoint, RequestInfo requestInfo)
		{
			Url = "http://" + endpoint.ToString() + "/Stats/Stats.asmx";
			this.requestInfo = requestInfo;
		}

		override protected WebRequest GetWebRequest(Uri url)
		{
			WebRequest wr = base.GetWebRequest(new Uri(Url));

			if (requestInfo != null)
			{
				wr.Headers.Add("Subject-Name", requestInfo.SubjectName);
				wr.Headers.Add("Client-IP-Port", requestInfo.ClientIPPort);
				wr.Headers.Add("RequestId", requestInfo.RequestId);
			}

			return wr;
		}
	}
}

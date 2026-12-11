using System;
using System.IO;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using ServerTestFramework;
using ServerTestFramework.Web.Teams;
using ServerTestFramework.LiveService;
using xonline.common.config;

namespace ServerTestFramework.WebWidget
{
	public class WCTeams : Teams
	{
		protected RequestInfo requestInfo;

		public WCTeams() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.wcteams))
		{
		}

		public WCTeams(LiveServer ls) : this(ls.EPDefault)
		{
		}

		public WCTeams(IPEndPoint endpoint)
		{
			Url = "http://" + endpoint.ToString() + "/Teams/Teams.asmx";
			requestInfo = new RequestInfo();
		}

		public WCTeams(IPEndPoint endpoint, X509Certificate certificate)
		{
			Url = "https://" + endpoint.ToString() + "/Teams/Teams.asmx";
			this.ClientCertificates.Add(certificate);
		}

		public WCTeams(IPEndPoint endpoint, CertificateEntry certificate)
		{
			Url = "https://" + endpoint.ToString() + "/Teams/Teams.asmx";
			this.ClientCertificates.Add(new X509Certificate(certificate.Cert));
		}

		public WCTeams(IPEndPoint endpoint, RequestInfo requestInfo)
		{
			Url = "http://" + endpoint.ToString() + "/Teams/Teams.asmx";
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

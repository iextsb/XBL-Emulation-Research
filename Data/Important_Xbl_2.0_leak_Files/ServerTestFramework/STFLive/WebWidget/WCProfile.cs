using System;
using System.IO;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using ServerTestFramework;
using ServerTestFramework.Web.Profile;
using ServerTestFramework.LiveService;
using xonline.common.config;

namespace ServerTestFramework.WebWidget
{
	public class WCProfile : Profile
	{
		protected RequestInfo requestInfo;

		public WCProfile() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.wcprofile))
		{
		}

		public WCProfile(LiveServer ls) : this(ls.EPDefault)
		{
		}

		public WCProfile(IPEndPoint endpoint)
		{
			Url = "http://" + endpoint.ToString() + "/Profile/Profile.asmx";
			requestInfo = new RequestInfo();
		}

		public WCProfile(IPEndPoint endpoint, CertificateEntry certificate)
		{
			Url = "https://" + endpoint.ToString() + "/Profile/Profile.asmx";
			this.ClientCertificates.Add(new X509Certificate(certificate.Cert));
		}

		public WCProfile(IPEndPoint endpoint, RequestInfo requestInfo)
		{
			Url = "http://" + endpoint.ToString() + "/Profile/Profile.asmx";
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

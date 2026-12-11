using System;
using System.IO;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using ServerTestFramework;
using ServerTestFramework.Web.Storage;
using ServerTestFramework.LiveService;
using xonline.common.config;

namespace ServerTestFramework.WebWidget
{
	public class WCStorage : Storage
	{
		protected RequestInfo requestInfo = null;

		public WCStorage() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.wcstorage))
		{
		}

		public WCStorage(IPEndPoint endpoint)
		{
			Url = "http://" + endpoint.ToString() + "/Storage/Storage.asmx";
			requestInfo = new RequestInfo();
		}

		public WCStorage(IPEndPoint endpoint, CertificateEntry certificate)
		{
			Url = "https://" + endpoint.ToString() + "/Storage/Storage.asmx";
			this.ClientCertificates.Add(new X509Certificate(certificate.Cert));
		}

		public WCStorage(IPEndPoint endpoint, X509Certificate certificate)
		{
			Url = "https://" + endpoint.ToString() + "/Storage/Storage.asmx";
			this.ClientCertificates.Add(certificate);
		}

		public WCStorage(IPEndPoint endpoint, RequestInfo requestInfo)
		{
			Url = "http://" + endpoint.ToString() + "/Storage/Storage.asmx";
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

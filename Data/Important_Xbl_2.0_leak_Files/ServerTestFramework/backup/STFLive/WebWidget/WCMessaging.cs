using System;
using System.IO;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using ServerTestFramework;
using ServerTestFramework.Web.Messaging;
using ServerTestFramework.LiveService;
using xonline.common.config;

namespace ServerTestFramework.WebWidget
{
	public class WCMessaging : MessagingImpl
	{
		protected RequestInfo requestInfo;

		public WCMessaging() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.wcmessaging))
		{
		}

		public WCMessaging(LiveServer ls) : this(ls.EPDefault)
		{
		}

		public WCMessaging(IPEndPoint endpoint)
		{
			Url = "http://" + endpoint.ToString() + "/Messaging/Messaging.asmx";
			requestInfo = new RequestInfo();
		}

		public WCMessaging(IPEndPoint endpoint, CertificateEntry certificate)
		{
			Url = "https://" + endpoint.ToString() + "/Messaging/Messaging.asmx";
			this.ClientCertificates.Add(new X509Certificate(certificate.Cert));
		}

		public WCMessaging(IPEndPoint endpoint, X509Certificate certificate)
		{
			Url = "https://" + endpoint.ToString() + "/Messaging/Messaging.asmx";
			this.ClientCertificates.Add(certificate);
		}

		public WCMessaging(IPEndPoint endpoint, RequestInfo requestInfo)
		{
			Url = "http://" + endpoint.ToString() + "/Messaging/Messaging.asmx";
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

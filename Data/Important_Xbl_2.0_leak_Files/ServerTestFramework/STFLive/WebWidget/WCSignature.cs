using System;
using System.IO;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Xml;
using ServerTestFramework;
using ServerTestFramework.Web.SignatureWidget;
using ServerTestFramework.LiveService;
using xonline.common.config;

namespace ServerTestFramework.WebWidget
{
	public class WCSignature : Signature
	{
		protected RequestInfo requestInfo = null;

		public WCSignature() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.wcgeneral))
		{
		}

		public WCSignature(LiveServer ls) : this(ls.EPDefault)
		{
		}

		public WCSignature(IPEndPoint endpoint)
		{
			Url = "http://" + endpoint.ToString() + "/Signature/Signature.asmx";
			requestInfo = new RequestInfo();
		}

		public WCSignature(IPEndPoint endpoint, CertificateEntry certificate)
		{
			Url = "https://" + endpoint.ToString() + "/Signature/Signature.asmx";
			this.ClientCertificates.Add(new X509Certificate(certificate.Cert));
		}

		public WCSignature(IPEndPoint endpoint, X509Certificate certificate)
		{
			Url = "https://" + endpoint.ToString() + "/Signature/Signature.asmx";
			this.ClientCertificates.Add(certificate);
		}

		public WCSignature(IPEndPoint endpoint, RequestInfo requestInfo)
		{
			Url = "http://" + endpoint.ToString() + "/Signature/Signature.asmx";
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

using System;
using System.IO;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Xml;
using ServerTestFramework;
using ServerTestFramework.Web.GeneralInfo;
using ServerTestFramework.LiveService;
using xonline.common.config;

namespace ServerTestFramework.WebWidget
{
	public class WCGeneralInfo : GeneralInfo
	{
		protected RequestInfo requestInfo = null;

		public WCGeneralInfo() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.wcgeneral))
		{
		}

		public WCGeneralInfo(LiveServer ls) : this(ls.EPDefault)
		{
		}

		public WCGeneralInfo(IPEndPoint endpoint)
		{
			Url = "http://" + endpoint.ToString() + "/GeneralInfo/GeneralInfo.asmx";
			requestInfo = new RequestInfo();
		}

		public WCGeneralInfo(IPEndPoint endpoint, CertificateEntry certificate)
		{
			Url = "https://" + endpoint.ToString() + "/GeneralInfo/GeneralInfo.asmx";
			this.ClientCertificates.Add(new X509Certificate(certificate.Cert));
		}

		public WCGeneralInfo(IPEndPoint endpoint, X509Certificate certificate)
		{
			Url = "https://" + endpoint.ToString() + "/GeneralInfo/GeneralInfo.asmx";
			this.ClientCertificates.Add(certificate);
		}

		public WCGeneralInfo(IPEndPoint endpoint, RequestInfo requestInfo)
		{
			Url = "http://" + endpoint.ToString() + "/GeneralInfo/GeneralInfo.asmx";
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

using System;
using System.IO;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using System.Xml;
using ServerTestFramework;
using ServerTestFramework.Web.Alert;
using ServerTestFramework.LiveService;
using xonline.common.config;

namespace ServerTestFramework.WebWidget
{
	public class WCAlertsWidget : Alerts
	{
		protected RequestInfo requestInfo = null;

		public WCAlertsWidget() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.wcalerts))
		{
		}

		public WCAlertsWidget(LiveServer ls) : this(ls.EPDefault)
		{
		}

		public WCAlertsWidget(RequestInfo requestInfo)
		{
			Url = "http://" + Global.XEnv.GetVirtualInterface(VirtualInterface.wcalerts).ToString() + "/Alerts/Alerts.asmx";
			this.requestInfo = requestInfo;
		}

		public WCAlertsWidget(IPEndPoint endpoint)
		{
			Url = "http://" + endpoint.ToString() + "/Alerts/Alerts.asmx";
			requestInfo = new RequestInfo();
		}

		public WCAlertsWidget(IPEndPoint endpoint, CertificateEntry certificate)
		{
			Url = "https://" + endpoint.ToString() + "/Alerts/Alerts.asmx";
			this.ClientCertificates.Add(new X509Certificate(certificate.Cert));
		}

		public WCAlertsWidget(IPEndPoint endpoint, X509Certificate certificate)
		{
			Url = "https://" + endpoint.ToString() + "/Alerts/Alerts.asmx";
			this.ClientCertificates.Add(certificate);
		}

		public WCAlertsWidget(IPEndPoint endpoint, RequestInfo requestInfo)
		{
			Url = "http://" + endpoint.ToString() + "/Alerts/Alerts.asmx";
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

		public bool CheckAlerts(AddSubscriptions AlertsReturn1, ExistingSubscriptions AlertsReturn2, uint SubSize)
		{
			// Ensure the sizes are correct
			if(AlertsReturn1.contentSubscriptions.Length != SubSize ||
				AlertsReturn1.liveSubscriptions.Length != SubSize ||
				AlertsReturn2.contentSubscriptions.Length != SubSize ||
				AlertsReturn2.liveSubscriptions.Length != SubSize)
				return false;

			// If any part of the Alert Subscriptions don't match return false
			for(uint j = 0; j < SubSize; j++)
			{
				if(
					// AlertsReturn1.contentSubscriptions[j].subscriptionID != AlertsReturn2.contentSubscriptions[j].subscriptionID ||
					AlertsReturn1.contentSubscriptions[j].type != AlertsReturn2.contentSubscriptions[j].type ||
					!AlertsReturn1.contentSubscriptions[j].locale.Equals(AlertsReturn2.contentSubscriptions[j].locale) ||
					// AlertsReturn1.liveSubscriptions[j].subscriptionID != AlertsReturn2.liveSubscriptions[j].subscriptionID ||
					AlertsReturn1.liveSubscriptions[j].type != AlertsReturn2.liveSubscriptions[j].type ||
					// !AlertsReturn1.liveSubscriptions[j].name.Equals(AlertsReturn2.liveSubscriptions[j].name) ||
					!AlertsReturn1.liveSubscriptions[j].locale.Equals(AlertsReturn2.liveSubscriptions[j].locale))
					return false;
			}

			return true;
		}

		public bool CheckAlerts(ExistingSubscriptions AlertsReturn1, ExistingSubscriptions AlertsReturn2, uint SubSize)
		{
			// Ensure the sizes are correct
			if(AlertsReturn1.contentSubscriptions.Length != SubSize ||
				AlertsReturn1.liveSubscriptions.Length != SubSize ||
				AlertsReturn2.contentSubscriptions.Length != SubSize ||
				AlertsReturn2.liveSubscriptions.Length != SubSize)
				return false;

			// If any part of the Alert Subscriptions don't match return false
			for(uint j = 0; j < SubSize; j++)
			{
				if(
					AlertsReturn1.contentSubscriptions[j].subscriptionID != AlertsReturn2.contentSubscriptions[j].subscriptionID ||
					AlertsReturn1.contentSubscriptions[j].type != AlertsReturn2.contentSubscriptions[j].type ||
					!AlertsReturn1.contentSubscriptions[j].locale.Equals(AlertsReturn2.contentSubscriptions[j].locale) ||
					AlertsReturn1.liveSubscriptions[j].subscriptionID != AlertsReturn2.liveSubscriptions[j].subscriptionID ||
					AlertsReturn1.liveSubscriptions[j].type != AlertsReturn2.liveSubscriptions[j].type ||
					!AlertsReturn1.liveSubscriptions[j].name.Equals(AlertsReturn2.liveSubscriptions[j].name) ||
					!AlertsReturn1.liveSubscriptions[j].locale.Equals(AlertsReturn2.liveSubscriptions[j].locale))
					return false;
			}

			return true;
		}
	}
}

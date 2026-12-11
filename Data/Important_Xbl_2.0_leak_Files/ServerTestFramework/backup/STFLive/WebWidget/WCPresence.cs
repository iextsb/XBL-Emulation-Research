using System;
using System.IO;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using ServerTestFramework;
using ServerTestFramework.Web.Presence;
using ServerTestFramework.LiveService;
using xonline.common.config;

namespace ServerTestFramework.WebWidget
{
	public class WCPresence : Presence
	{
		protected RequestInfo requestInfo;

		public WCPresence() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.wcpresence))
		{
		}

		public WCPresence(LiveServer ls) : this(ls.EPDefault)
		{
		}

		public WCPresence(IPEndPoint endpoint)
		{
			Url = "http://" + endpoint.ToString() + "/Presence/Presence.asmx";
			requestInfo = new RequestInfo();
		}

		public WCPresence(IPEndPoint endpoint, CertificateEntry certificate)
		{
			Url = "https://" + endpoint.ToString() + "/Presence/Presence.asmx";
			this.ClientCertificates.Add(new X509Certificate(certificate.Cert));
		}

		public WCPresence(IPEndPoint endpoint, RequestInfo requestInfo)
		{
			Url = "http://" + endpoint.ToString() + "/Presence/Presence.asmx";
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

		public FriendsInfo GetFriends( ulong puid, string gamerTag, out uint validSeconds)
		{
			byte[] webID = WCUserAccount.PuidToWebID( puid );
			return GetFriends(webID, gamerTag, out validSeconds);
		}
	}
}

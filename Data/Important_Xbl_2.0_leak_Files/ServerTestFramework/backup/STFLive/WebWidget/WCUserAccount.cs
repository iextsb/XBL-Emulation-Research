using System;
using System.IO;
using System.Net;
using System.Security.Cryptography.X509Certificates;
using ServerTestFramework;
using ServerTestFramework.Web.UserAccount;
using ServerTestFramework.LiveService;
using xonline.common.config;
using ServerTestFramework.LiveService.UserAccount;

namespace ServerTestFramework.WebWidget
{
	public class WCUserAccount : UserAccount
	{
		protected RequestInfo requestInfo;

		public WCUserAccount() : this(Global.XEnv.GetVirtualInterface(VirtualInterface.wcusers))
		{
		}

		public WCUserAccount(LiveServer ls) : this(ls.EPDefault)
		{
		}

		public WCUserAccount(RequestInfo requestInfo)
		{
			Url = "http://" + Global.XEnv.GetVirtualInterface(VirtualInterface.wcusers).ToString() + "/UserAccount/UserAccount.asmx";
			this.requestInfo = requestInfo;
		}

		public WCUserAccount(IPEndPoint endpoint)
		{
			Url = "http://" + endpoint.ToString() + "/UserAccount/UserAccount.asmx";
			requestInfo = new RequestInfo();
		}

		public WCUserAccount(IPEndPoint endpoint, CertificateEntry certificate)
		{
			Url = "https://" + endpoint.ToString() + "/UserAccount/UserAccount.asmx";
			this.ClientCertificates.Add(new X509Certificate(certificate.Cert));
		}

		public WCUserAccount(IPEndPoint endpoint, X509Certificate certificate)
		{
			Url = "https://" + endpoint.ToString() + "/UserAccount/UserAccount.asmx";
			this.ClientCertificates.Add(certificate);
		}

		public WCUserAccount(IPEndPoint endpoint, RequestInfo requestInfo)
		{
			Url = "http://" + endpoint.ToString() + "/UserAccount/UserAccount.asmx";
			this.requestInfo = requestInfo;
		}

		public static byte[] PuidToWebID( ulong puid )
		{
			MemoryStream ms = new MemoryStream();
			BinaryWriter bw = new BinaryWriter(ms);
			bw.Write( puid );
			return ms.ToArray();
		}

		public bool LinkUser(ulong puid, bool linkOwner, Owner owner)
		{
			byte[] webID = PuidToWebID( puid );
			return LinkUser(webID, linkOwner, owner);
		}

		public bool LinkUser(byte[] webID, bool linkOwner, Owner owner)
		{
			return LinkUser(
				webID,
				owner.gamertag,
				linkOwner,
				owner.phonePrefix,
				owner.phoneNumber,
				owner.phoneExtension,
				owner.postalCode,
				owner.cardHolder,
				owner.cardNumber);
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

using System;
using System.Net;
using System.IO;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.QueryAndLsp {

	public class XRLLSPProxyAdvertiseRequest : XRLPayload {
		public XRLLSPProxyAdvertiseRequest () {
			ServiceId = XOService.InvalidService;
		}

		// Advertise to this titleId
		//[WireInfo(Min=1, Max=UInt32.MaxValue)]
		[XRLPayloadFld(IsTitleId=true)]
		public UInt32 titleId;

		// You can find me at this IP (Network byte order)
		//[WireInfo(Min=1, Max=UInt32.MaxValue)]
		public UInt32 ipSgLsp;

		// Expire after this many seconds
		//[WireInfo(Min=10, Max=LspProtocolConstants.XONLINE_LSP_MAX_EXPIRATION_SECONDS)]
		public UInt32 ttlInSeconds;

		// Reserved. Zero for now.
		//[WireInfo(Min=0, Max=UInt32.MaxValue)]
		public UInt32 flags;

		// XNKID for backwards compatibility with old clients
		[WireInfo(ArraySize=(int)LspProtocolConstants.XONLINE_LSP_XNKID_LEN)]
		public byte[] xnkid;

		// XNKEY for backwards compatibility with old clients
		[WireInfo(ArraySize=(int)LspProtocolConstants.XONLINE_LSP_XNKEY_LEN)]
		public byte[] xnkey;

		// Length in bytes for user data (it's UTF8 encoded)
		//[WireInfo(Min=0, Max=LspProtocolConstants.XONLINE_LSP_MAX_USER_DATA_LEN * XOn.UTF8_MULT)]
		public ushort userDataLength;

		// User data.
		[WireInfo(SizeParam="userDataLength")]
		public string userData;

		private string serviceName = "/LiveProxy/LSPAdvertise.aspx";
		public string ServiceName {
			get { return serviceName; }
			set { serviceName = value; }
		}

		protected override string GetServiceName () {
			return serviceName;
		}

		public override bool Execute (IPEndPoint proxyEndPoint) {
			return base.Execute(proxyEndPoint);
		}

	}

}

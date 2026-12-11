using System;
using System.Net;
using System.IO;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.QueryAndLsp {

	/// <summary>
	/// This class represents a GetSiteInfo request that originates in an SG 
	/// LSP server and makes its way to a LSP front-door server by way of the
	/// LSP proxy, Web SG, and the Live proxy.
	/// </summary>
	public class XRLLSPProxyGetSiteInfoRequest : XRLPayload {

		public XRLLSPProxyGetSiteInfoRequest (uint siteID) {
			// This ID is used for LSP SG requests
			ServiceId = XOService.InvalidService;

			this.siteID = siteID;
		}

		/// <summary>
		/// The Site ID for the GetSiteInfo request.
		/// </summary>
		public uint siteID;

		private string _serviceName = "/LiveProxy/GetSiteInfo.aspx";
		public string ServiceName {
			get { return _serviceName; }
			set { _serviceName = value; }
		}

		// Needs to be here for backwards compatibility
		protected override string GetServiceName () {
			return _serviceName;
		}

		/// <summary>
		/// Executes the request.
		/// </summary>
		/// <param name="proxyEndPoint">The IPEndPoint of the LSP proxy that 
		/// this request will be sent through.</param>
		/// <returns>true if successful.</returns>
		public override bool Execute (IPEndPoint proxyEndPoint) {
			return base.Execute(proxyEndPoint);
		}

		[XRLPayloadFld(Serialize=false)]
		public XRLSiteInfo response = null;

		/// <summary>
		/// Reads in the response from the LSP Front Door server. The read
		/// response is then stored in the 32-bit integer this.response.
		/// </summary>
		/// <param name="responseStream"></param>
		protected override void ReadResponse (MemoryStream responseStream) {
			response = new XRLSiteInfo();
			response.ReadStream(responseStream);
		}
	}


	/// <summary>
	/// This class represents the LSP Front Door server's response to a 
	/// GetSiteInfo request.
	/// </summary>
	public class XRLSiteInfo : XRLPayload {
		public UInt64 time;
		public UInt32 keyCount;

		[WireInfo(SizeParam="keyCount")]
		public XRLKeyInfo[] keys;
	}

	
	public class XRLKeyInfo : XRLPayload {
		public UInt32 version;
		public Byte key;
	}
}

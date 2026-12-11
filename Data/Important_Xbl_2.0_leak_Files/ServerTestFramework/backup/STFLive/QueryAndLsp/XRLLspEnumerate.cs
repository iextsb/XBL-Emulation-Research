using System;
using System.Net;
using System.IO;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.QueryAndLsp
{
    public class XRLLspEnumerateRequest : XRLPayload
    {
        // Title-id
        //[WireInfo(Min=1, Max=UInt32.MaxValue)]
        [XRLPayloadFld(IsTitleId=true)]
        public UInt32       titleId;
        
        // Length of user data
        //[WireInfo(Min=0, Max=LspProtocolConstants.XONLINE_LSP_MAX_USER_DATA_LEN * XOn.UTF8_MULT)]
        public UInt16       userDataLength;

        // If specified (not empty, userDataLength > 0), only entries with 
        // matching userData will be enumerated. If not specified 
        // (userDataLength == 0), all entries will be enumerated
        [WireInfo(SizeParam="userDataLength")]
        public string       userData;

        // Return 'resultCount' results starting at 'resultIndex'. Zero is the 
        // first entry. One is the second and so on...
        //[WireInfo(Min=0, Max=UInt32.MaxValue)]
        public UInt32       resultIndex;

        // Maximum number of results to be returned
        //[WireInfo(Min=1, Max=LspProtocolConstants.XONLINE_LSP_MAX_LSP_INFO)]
        public UInt32       resultCount;

        // The response. Not serialized.
        [XRLPayloadFld(Serialize=false)]
        public XRLLspEnumerateReply Response=null;

		private string serviceName = "/lsp/enumerate.ashx";
		public string ServiceName {
			get { return serviceName; }
			set { serviceName = value; }
		}

        protected override string GetServiceName()
        {
            return serviceName;
        }

        public override bool Execute()
        {
            return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xqry));
        }

        protected override void SetServices()
        {
            base.SetServices ();
            Slot.AddService(XOService.Query);
        }

        protected override void ReadResponse(MemoryStream responseStream)
        {
            Response = new XRLLspEnumerateReply();
            Response.ReadStream(responseStream);
        }

    }

    public class XRLLspEnumerateReply : XRLPayload
    {
        // Number of LspInfos returned in 'lspInfo'
        //[WireInfo(Min=0, Max=LspProtocolConstants.XONLINE_LSP_MAX_LSP_INFO)]
        public UInt32       lspInfoCount;
        
        // Array with information on Lsp Servers
        [WireInfo(SizeParam="lspInfoCount")]
        public LspEnumerateServerInfo[] lspInfo;
    }

    public class LspEnumerateServerInfo : XRLPayload
    {
        // Ip of the SGLSP (Network byte order)
        //[WireInfo(Min=1, Max=UInt32.MaxValue)]
        public UInt32       ipSgLsp;

        // Reserved. Zero for now.
        public UInt32       flags;

        // Length of user data
        //[WireInfo(Min=0, Max=LspProtocolConstants.XONLINE_LSP_MAX_USER_DATA_LEN * XOn.UTF8_MULT)]
        public UInt32       userDataLength;

        // User data - the same user data that the server passed in 
        // LspAdvertiseRequest
        [WireInfo(SizeParam="userDataLength")]
        public string       userData;
    }
}

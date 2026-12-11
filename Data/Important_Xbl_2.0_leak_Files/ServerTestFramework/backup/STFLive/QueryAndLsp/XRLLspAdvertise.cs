using System;
using System.Net;
using System.IO;
using xonline.common.config;
using xonline.common.service;

namespace ServerTestFramework.LiveService.QueryAndLsp
{
    public class LspProtocolConstants
    {
        public const uint XONLINE_LSP_MAX_USER_DATA_LEN         = 200;
        public const uint XONLINE_LSP_MAX_LSP_INFO              = 1000;
        public const uint XONLINE_LSP_XNKID_LEN                 = 8;
        public const uint XONLINE_LSP_XNKEY_LEN                 = 16;
        public const uint XONLINE_LSP_MAX_EXPIRATION_SECONDS    = 100000;
        public const uint XONLINE_LSP_DEFAULT_DATASET           = 0xAAAA;
        public const uint XONLINE_LSP_ATTR_TSADDR               = 0x80200001;
        public const uint XONLINE_LSP_ATTR_XNKID                = 0x80200002;
        public const uint XONLINE_LSP_ATTR_KEK                  = 0x80200003;
        public const uint XONLINE_LSP_ATTR_USER                 = 0x80100004;
        public const uint XONLINE_LSP_ATTR_PARAM_USER           = 0x02100004;
    }

    public class XRLLspAdvertiseRequest : XRLPayload
    {
        // Advertise to this titleId
        //[WireInfo(Min=1, Max=UInt32.MaxValue)]
        [XRLPayloadFld(IsTitleId=true)]
        public UInt32       titleId;
        
        // You can find me at this IP (Network byte order)
        //[WireInfo(Min=1, Max=UInt32.MaxValue)]
        public UInt32       ipSgLsp;
        
        // Expire after this many seconds
        //[WireInfo(Min=10, Max=LspProtocolConstants.XONLINE_LSP_MAX_EXPIRATION_SECONDS)]
        public UInt32       ttlInSeconds;

        // Reserved. Zero for now.
        //[WireInfo(Min=0, Max=UInt32.MaxValue)]
        public UInt32       flags;

        // XNKID for backwards compatibility with old clients
        [WireInfo(ArraySize=(int)LspProtocolConstants.XONLINE_LSP_XNKID_LEN)]
        public byte[]       xnkid;

        // XNKEY for backwards compatibility with old clients
        [WireInfo(ArraySize=(int)LspProtocolConstants.XONLINE_LSP_XNKEY_LEN)]
        public byte[]       xnkey;

        // Length in bytes for user data (it's UTF8 encoded)
        //[WireInfo(Min=0, Max=LspProtocolConstants.XONLINE_LSP_MAX_USER_DATA_LEN * XOn.UTF8_MULT)]
        public ushort       userDataLength;

        // User data.
        [WireInfo(SizeParam="userDataLength")]
        public string       userData;

		private string serviceName = "/lsp/advertise.ashx";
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
            return base.Execute(Global.XEnv.GetVirtualInterface(VirtualInterface.xqry_int));
        }

        protected override void SetServices()
        {
            base.SetServices ();
            Slot.AddService(XOService.Query);
        }


    }

}

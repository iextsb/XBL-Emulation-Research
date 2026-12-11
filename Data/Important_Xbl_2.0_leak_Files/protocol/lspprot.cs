//
// lspprot.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Lsp protocol
//
    
using System;
using xonline.common.service;

namespace xonline.common.protocol 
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

    public class LspAdvertiseRequest : XRLObject2
    {
        // Advertise to this titleId
        [WireInfo(Min=1, Max=UInt32.MaxValue)]
        public UInt32       titleId;
        
        // You can find me at this IP (Network byte order)
        [WireInfo(Min=1, Max=UInt32.MaxValue)]
        public UInt32       ipSgLsp;
        
        // Expire after this many seconds
        [WireInfo(Min=10, Max=LspProtocolConstants.XONLINE_LSP_MAX_EXPIRATION_SECONDS)]
        public UInt32       ttlInSeconds;

        // Reserved. Zero for now.
        [WireInfo(Min=0, Max=UInt32.MaxValue)]
        public UInt32       flags;

        // XNKID for backwards compatibility with old clients
        [WireInfo(ArraySize=(int)LspProtocolConstants.XONLINE_LSP_XNKID_LEN)]
        public byte[]       xnkid;

        // XNKEY for backwards compatibility with old clients
        [WireInfo(ArraySize=(int)LspProtocolConstants.XONLINE_LSP_XNKEY_LEN)]
        public byte[]       xnkey;

        // Length in bytes for user data (it's UTF8 encoded)
        [WireInfo(Min=0, Max=LspProtocolConstants.XONLINE_LSP_MAX_USER_DATA_LEN)]
        public ushort       userDataLength;

        // User data.
        [WireInfo(SizeParam="userDataLength")]
        public string       userData;

        public override string Xrl
        {
            get { return "/lsp/advertise.ashx"; }
        }
    }

    public class LspEnumerateRequest : XRLObject2
    {
        // Title-id
        [WireInfo(Min=1, Max=UInt32.MaxValue)]
        public UInt32       titleId;
        
        // Length of user data
        [WireInfo(Min=0, Max=LspProtocolConstants.XONLINE_LSP_MAX_USER_DATA_LEN)]
        public UInt16       userDataLength;

        // If specified (not empty, userDataLength > 0), only entries with 
        // matching userData will be enumerated. If not specified 
        // (userDataLength == 0), all entries will be enumerated
        [WireInfo(SizeParam="userDataLength")]
        public string       userData;

        // Return 'resultCount' results starting at 'resultIndex'. Zero is the 
        // first entry. One is the second and so on...
        [WireInfo(Min=0, Max=UInt32.MaxValue)]
        public UInt32       resultIndex;

        // Maximum number of results to be returned
        [WireInfo(Min=1, Max=LspProtocolConstants.XONLINE_LSP_MAX_LSP_INFO)]
        public UInt32       resultCount;

        public override string Xrl
        {
            get { return "/lsp/enumerate.ashx"; }
        }
    }

    public class LspEnumerateReply : WireData
    {
        // Number of LspInfos returned in 'lspInfo'
        [WireInfo(Min=0, Max=LspProtocolConstants.XONLINE_LSP_MAX_LSP_INFO)]
        public UInt32       lspInfoCount;
        
        // Array with information on Lsp Servers
        [WireInfo(SizeParam="lspInfoCount")]
        public LspEnumerateServerInfo[] lspInfo;
    }

    public class LspEnumerateServerInfo : WireData
    {
        // Ip of the SGLSP (Network byte order)
        [WireInfo(Min=1, Max=UInt32.MaxValue)]
        public UInt32       ipSgLsp;

        // Reserved. Zero for now.
        public UInt32       flags;

        // Length of user data
        [WireInfo(Min=0, Max=LspProtocolConstants.XONLINE_LSP_MAX_USER_DATA_LEN)]
        public UInt32       userDataLength;

        // User data - the same user data that the server passed in 
        // LspAdvertiseRequest
        [WireInfo(SizeParam="userDataLength")]
        public string       userData;
    }
}

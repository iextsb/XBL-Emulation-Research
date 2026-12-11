//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// LookupPcMachinePuidsByMachinePuids.cs
//
// Implementation of LookupMachinePuidsPcTokens SOAP API for XMachine FD
//
// Feb-09-2011 - Initial Revision
//

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Web.Services;

using xonline.common.config;
using xonline.common.exceptions;
using xonline.common.mgmt;
using xonline.common.service;
using xonline.common.sql.webstore;

using Microsoft.Webstore.WstClient;

namespace xonline.server.xmachine.fd
{
    public partial class XMachine
    {
        private PcTokenInfoInternal[] LookupPcMachinePuidsByMachinePuidsInternal(
            Puid[] puids
            )
        {
            byte[][]              pcTokens;
            HashSet<byte[]>       uniquePcTokensSet = new HashSet<byte[]>();
            PcTokenInfoInternal[] pcTokenInfos      = new PcTokenInfoInternal[0];

            //
            // Convert the list of PC puids into tokens
            // 
            pcTokenInfos = LookupPcTokensByMachinePuidsInternal( puids );

            //
            // Get the unique set of PC tokens
            //
            Utilities.UniqueAdd( 
                Array.ConvertAll( pcTokenInfos, ( u => (byte[]) u.VoucherHash ) ),
                uniquePcTokensSet
                );
            pcTokens = new byte[uniquePcTokensSet.Count][];
            uniquePcTokensSet.CopyTo( pcTokens );

            //
            // Convert the list of pc tokens back to machine puids
            // 
            return LookupMachinePuidsByPcTokensInternal( pcTokens );
        }
    }
}


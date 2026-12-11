//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// LookupMachinePuidsByPcTokens.cs
//
// Implementation of LookupMachinePuidsPcTokens SOAP API for XMachine FD
//
// Jan-20-2011 - Initial Revision
// Jan-24-2011 - Split into WebMethod + Internal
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
        [WebMethod] public PcTokenInfo[] LookupMachinePuidsByPcTokens(
            byte[][] tokens
            )
        {
            HResult       hr               = HResult.S_OK;
            byte[][]      validTokenIds    = new byte[0][];
            PcTokenInfo[] pcTokenInfo      = new PcTokenInfo[0];

            // Check the array for null or null elements. Can't do this in the 
            // try/finally block since the finally block assumes all the
            // elements are okay
            Utilities.CheckArray( tokens, "pcTokens" );

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                List<string>  validEncodedTokenIdList = new List<string>();
                foreach (Byte[] tokenId in tokens)
                {
                    if (tokenId.Length != 20) 
                    {
                        throw new XRLExceptionWithoutEvent(
                            HResult.XONLINE_E_INVALID_REQUEST,
                            "Token Hashes must be 20 bytes long: {0}",
                            Utilities.ByteArrayToString( tokenId )
                            );
                    }
                    validEncodedTokenIdList.Add( Convert.ToBase64String( tokenId) );
                }

                string[] validEncodedTokenIds = Utilities.UniqueIds( validEncodedTokenIdList.ToArray() );
                validTokenIds = Array.ConvertAll(
                    validEncodedTokenIdList.ToArray(),
                    ( u => (byte[]) Convert.FromBase64String( u ) )
                    );

                PcTokenInfoInternal[] pcTokenInfoInternal = LookupMachinePuidsByPcTokensInternal(validTokenIds);

                pcTokenInfo = Array.ConvertAll(
                    pcTokenInfoInternal,
                    ( u => ( new PcTokenInfo( u ) ) )
                    );
                return pcTokenInfo;
            }
            catch (Exception e)
            {
                if ((e is XRLExceptionWithoutEvent) == false)
                {
                    FrontEndApp.LogException(e);
                }
                hr = XblException.GetHResult(e);
                throw;
            }
            finally
            {
                string[] tokenIdStrings = new string[tokens.Length];

                for (int i = 0; i < tokens.Length; ++i) 
                {
                    tokenIdStrings[i] = Utilities.ByteArrayToString( 
                        tokens[i] 
                        );
                }

                Xom.Log(
                    XomAreaName.log, "LookupBansByMachinePuids|{0}|{1}|{2}|{3}|{4}",
                    hr, tokens.Length, validTokenIds.Length, pcTokenInfo.Length, string.Join("|", tokenIdStrings)
                );
            }
        }


        private PcTokenInfoInternal[] LookupMachinePuidsByPcTokensInternal(
            Byte[][] tokenIds
        )
        {
            List<PcTokenInfoInternal> pcTokenList = new List<PcTokenInfoInternal>();

            //
            // Use webstore to lookup the relevant rows
            // 
            using (WSClient ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                DataTable[] dataTables = Utilities.TokensToDataTables(ws, tokenIds, false);

                //
                // Look thru every physical partition
                // 
                for (int i = 0; i < dataTables.Length; ++i)
                {
                    //
                    // Skip over partitions with no work
                    // 
                    if (dataTables[i] == null)
                    {
                        continue;
                    }

                    //
                    // Craft the webstore call
                    // 
                    ws.ClearParameters();
                    ws.StoredProc = "dbo.p_xmachine_lookup_puids_by_pc_tokens";
                    ws.PhysicalPartition = i;
                    ws.Parameters.AddWithValue("@xmachine_voucher_lookup_list", dataTables[i]);

                    //
                    // Execute
                    // 
                    using (WstDataReader reader = ws.Execute())
                    {
                        while (reader.Read())
                        {
                            //
                            // Read the results
                            // 
                            Puid   puid        = (ulong) WSClient.GetInt64(reader, "bi_machine_puid");
                            byte[] voucherHash = WSClient.GetBytes(reader, "bin_voucher_hash");
                            string encodedHash = Convert.ToBase64String( voucherHash );

                            //
                            // Build the record and remember the record
                            // 
                            // Note: pcTokenList is a List<> and not a HashSet<>
                            // because puids tokens are partition specific.
                            // 
                            // That is, only a single partition will ever 
                            // return data about a particular puid. Thus we
                            // don't need to check the pcTokenList for
                            // duplicates
                            // 
                            PcTokenInfoInternal info = new PcTokenInfoInternal( 
                                puid, 
                                voucherHash,
                                encodedHash
                                );
                            pcTokenList.Add( info );
                        }
                    }
                }
            }

            //
            // Return the completed lookups
            // 
            return pcTokenList.ToArray();
        }

    }
}


//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// LookupPcTokensByMachinePuids.cs
//
// Implementation of LookupPcTokensByMachinePuids SOAP API for XMachine FD
//
// Jan-21-2011 - Initial Revision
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
        public class PcTokenInfo
        {
            public Puid   MachinePuid;
            public byte[] VoucherHash;

            public PcTokenInfo()
            {
            }

            public PcTokenInfo(PcTokenInfoInternal info)
            {
                MachinePuid = info.MachinePuid;
                VoucherHash = info.VoucherHash;
            }

            public PcTokenInfo(Puid machinePuid, byte[] voucherHash)
            {
                MachinePuid = machinePuid;
                VoucherHash = voucherHash;
            }
        }

        public class PcTokenInfoInternal
        {
            public Puid   MachinePuid;
            public byte[] VoucherHash;
            public string EncodedHash;

            public PcTokenInfoInternal()
            {
            }

            public PcTokenInfoInternal(Puid machinePuid, byte[] voucherHash, string encodedHash)
            {
                MachinePuid = machinePuid;
                VoucherHash = voucherHash;
                EncodedHash = encodedHash;
            }
        }

        [WebMethod]
        public PcTokenInfo[] LookupPcTokensByMachinePuids(
            Puid[] puids
        )
        {
            HResult hr                  = HResult.S_OK;
            List<Puid>    pcPuidList    = new List<Puid>();
            Puid[]        pcPuids       = new Puid[0];
            PcTokenInfo[] pcTokens      = new PcTokenInfo[0]; 

            // Check the array for null or null elements. Can't do this in the 
            // try/finally block since the finally block assumes all the
            // elements are okay
            Utilities.CheckArray( puids, "machinePuids" );

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                // Unique Puids with PC check
                foreach (Puid puid in puids)
                {
                    if (!XOn.XboxId.IsPcMachinePuid(puid)) continue;
                    pcPuidList.Add(puid);
                }
                pcPuids = Utilities.UniqueIds<Puid>(pcPuidList.ToArray());

                // Call the internal helper function
                PcTokenInfoInternal[] pcTokensInternal = LookupPcTokensByMachinePuidsInternal(pcPuids);

                pcTokens = Array.ConvertAll(
                    pcTokensInternal,
                    ( u => new PcTokenInfo( u ) )
                    );
                return pcTokens;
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
                string[] puidStrings = Array.ConvertAll<Puid, string>(puids, (u => u.ToString()));

                Xom.Log(
                    XomAreaName.log, "LookupPcTokensByMachinePuids|{0}|{1}|{2}|{3}|{4}",
                    hr, puids.Length, pcPuids.Length, pcTokens.Length, string.Join("|", puidStrings)
                );
            }
        }

        private PcTokenInfoInternal[] LookupPcTokensByMachinePuidsInternal(
            Puid[] puids
        )
        {
            List<PcTokenInfoInternal> pcTokenList    = new List<PcTokenInfoInternal>();
            List<Puid>                failedPuidList = new List<Puid>();

            //
            // Use webstore to lookup the relevant rows
            // 
            using (WSClient _ws = new WSClient(ConfigUtil.UodbWebstoreApp, CmdType.WRITETHENREAD_COMMANDTYPE))
            {
                //
                // We don't know and cannot calculate which partition the voucher is found on
                // 
                DataTable dataTable = new DataTable();
                dataTable.Columns.Add("bi_machine_puid",typeof(long));

                //
                // Process all console ids once
                // 
                foreach (Puid puid in puids)
                {
                    dataTable.Rows.Add( (long) puid );
                }

                //
                // Look thru every physical partition
                // 
                for (int i = 0; i < _ws.PhysicalPartitions; ++i)
                {
                    //
                    // We keep track of the number of tokens we have
                    // found (non unique). When this is equal to the
                    // number of puids we are searching for, we can
                    // stop. We do this to avoid hitting *every*
                    // partition all the time
                    // 
                    if (puids.Length == pcTokenList.Count)
                    {
                        break;
                    }

                    //
                    // Craft the webstore call
                    // 
                    _ws.ClearParameters();
                    _ws.StoredProc = "dbo.p_xmachine_lookup_pc_tokens_by_puids";
                    _ws.PhysicalPartition = i;
                    _ws.Parameters.AddWithValue("@xmachine_machine_lookup_list", dataTable);

                    //
                    // Execute
                    // 
                    try
                    {
                        using (WstDataReader reader = _ws.Execute())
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
                                // Build the record and remember the record.
                                // 
                                // Note: pcTokenList is a List<> and not a HashSet<>
                                // because puids tokens are partition specific.
                                // 
                                // That is, only a single partition will ever
                                // return data about a particular puid. Thus we
                                // don't need to check the pcTokenList for
                                // duplicates.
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
                    catch (Exception e)
                    {
                        Xom.Trace(
                            XomAreaName.xmachine,
                            LogLevel.L_WARNING,
                            "LookupPcTokensByMachinePuids Exception: " + e.ToString()
                            );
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


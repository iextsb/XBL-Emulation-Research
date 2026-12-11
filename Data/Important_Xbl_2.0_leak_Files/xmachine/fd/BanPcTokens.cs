//
// Copyright (c) 2011 Microsoft Corporation
//
// XMachine FD Service
//
// BanPcTokens.cs
//
// Implementation of BanPcTokens SOAP API for XMachine FD
//
// Jan-25-2011 - Initial Revision
// 

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlTypes;
using System.Web;
using System.Web.Services;

using xonline.common.config;
using xonline.common.mgmt;
using xonline.common.service;
using xonline.common.sql.webstore;

using Microsoft.Webstore.WstClient;

namespace xonline.server.xmachine.fd
{
    public partial class XMachine
    {
        public class PcTokenBanResult
        {
            public Byte[]  VoucherHash;
            public HResult Result;

            public PcTokenBanResult()
            {
            }

            public PcTokenBanResult(Byte[] voucherHash, HResult result)
            {
                VoucherHash = voucherHash;
                Result      = result;  
            }
        }

        [WebMethod]
        public PcTokenBanResult[] BanPcTokens(
            Byte[][] tokens
            )
        {
            PcTokenBanResult[] pcTokenBanResults = new PcTokenBanResult[0];

            // Check the array for null or null elements. Can't do this in the 
            // try/finally block since the finally block assumes all the
            // elements are okay
            Utilities.CheckArray( tokens, "pcTokens" );

            try
            {
                // Internal - only called on int interface
                CallSource.Check(VirtualInterface.xmachine_int);

                pcTokenBanResults = BanPcTokensImpl( tokens );
                return pcTokenBanResults;
            }
            catch (Exception e)
            {
                if ((e is XRLExceptionWithoutEvent) == false)
                {
                    FrontEndApp.LogException(e);
                }
                throw;
            }
            finally
            {
                foreach (PcTokenBanResult result in pcTokenBanResults)
                {
                    string voucherString = Utilities.ByteArrayToString( 
                        result.VoucherHash 
                        );

                    Xom.Log(
                        XomAreaName.log,
                        string.Join(
                            "|",
                            new string[] {
                                "BanPcTokens",
                                voucherString,
                                result.Result.ToString(),
                                HttpContext.Current.Request.UserHostAddress }
                            )
                        );
                }
            }
        }

        private PcTokenBanResult[] BanPcTokensImpl(
            Byte[][] tokens 
            )
        {
            byte[][]               uniqueTokens     = null;
            HashSet<Puid>          failedPuidsSet   = new HashSet<Puid>();
            HashSet<Puid>          uniquePuidsSet   = new HashSet<Puid>();
            HashSet<string>        failedTokensSet  = new HashSet<string>();
            HashSet<string>        uniqueTokensSet  = new HashSet<string>();
            List<Puid>             uniquePuidsList  = new List<Puid>(); 
            List<PcTokenBanResult> banResultsList   = new List<PcTokenBanResult>();
            List<string>           uniqueTokensList = new List<string>();
            string[]               failedTokens     = null;

            //
            // Make sure that the tokens are all properly formated
            // 
            foreach (byte[] token in tokens)
            {
                if (token.Length != 20)
                {
                    throw new XRLExceptionWithoutEvent(
                        HResult.XONLINE_E_INVALID_REQUEST,
                        "Token Hashes must be 20 bytes long: {0}",
                        Utilities.ByteArrayToString( token )
                        );
                }
            }

            //
            // Generate a duplicate free set of tokens
            // 
            Utilities.UniqueAdd( 
                Array.ConvertAll(
                    tokens, 
                    ( u => (string) Convert.ToBase64String( u ) )
                    ),
                uniqueTokensSet, 
                uniqueTokensList 
                );
            uniqueTokens = Array.ConvertAll(
                uniqueTokensList.ToArray(),
                ( u => (byte[]) Convert.FromBase64String( u ) )
                );

            //
            // Convert the list of tokens into PC Puids.
            // 
            PcTokenInfoInternal[] pcTokenList;
            pcTokenList = LookupMachinePuidsByPcTokensInternal(
                uniqueTokens
                );
            Utilities.UniqueAdd( 
                Array.ConvertAll( pcTokenList, ( u=> (Puid) u.MachinePuid ) ),
                uniquePuidsSet,
                uniquePuidsList
                );

            //
            // Ban the all the machines we have calculated
            // 
            Puid[] failedPuids = BanMachinePuidsInternal(
                uniquePuidsList.ToArray(),
                HResult.XONLINE_E_LOGON_XBOX_ACCOUNT_BANNED,
                DateTime.UtcNow,
                DateTime.MaxValue
                );
            Utilities.UniqueAdd( failedPuids, failedPuidsSet );

            //
            // Corrolate failures back to PcTokens
            // 
            foreach (PcTokenInfoInternal info in pcTokenList)
            {
                if (failedTokensSet.Contains(info.EncodedHash) == true)
                {
                    continue;
                }
                if (failedPuidsSet.Contains(info.MachinePuid) == true)
                {
                    failedTokensSet.Add(info.EncodedHash);
                }
            }

            //
            // Ban all the tokens we have
            // 
            failedTokens = BanPcTokensInternal(
                uniqueTokens,
                true
                );
            Utilities.UniqueAdd( failedTokens, failedTokensSet );

            //
            // Build and return the outcome
            //                  
            foreach (string encodedVoucher in uniqueTokensSet)
            {
                HResult result = HResult.S_OK;

                if (failedTokensSet.Contains( encodedVoucher ) == true)
                {
                    result = HResult.E_FAIL;
                }

                PcTokenBanResult banResult = new PcTokenBanResult(
                    Convert.FromBase64String( encodedVoucher ),
                    result
                    );
                banResultsList.Add(banResult);
            }
            return banResultsList.ToArray();
        }

        private
        string[]
        BanPcTokensInternal(
            byte[][] tokens,
            bool     banToken
            )
        {
            List<string> failedEncodedTokens = new List<string>();

            //
            // Use Webstore to update the relevant rows
            //
            using (WSClient ws = new WSClient(ConfigUtil.TokendbWebstoreApp, CmdType.WRITEONLY_COMMANDTYPE))
            {
                HResult     hr         = HResult.S_OK;
                DataTable[] dataTables = Utilities.TokensToDataTables(ws, tokens, false);

                //
                // Update records across all the partitions
                // 
                for (int i = 0; i < dataTables.Length; ++i)
                {
                    // Skip over partitions with no work
                    if (dataTables[i] == null)
                    {
                        continue;
                    }

                    // Build the parameters
                    ws.ClearParameters();
                    ws.StoredProc = "dbo.p_xmachine_set_voucher_status";
                    ws.PhysicalPartition = i;
                    ws.Parameters.AddWithValue("@xmachine_voucher_lookup_list", dataTables[i]);
                    ws.AddParameter(ParamType.INPUT, "@i_voucher_status", (int) (banToken ? 2 : 0) );
                    ws.AddParameter(ParamType.RETVAL, "@RETVAL", hr );

                    // Execute
                    WstDataReader reader = null;
                    bool queryIsFailed = false;
                    try
                    {
                        reader = ws.Execute();

                        // Check the return
                        hr = (uint) ws.GetIntParameter("@RETVAL");
                        if (hr.IsFailure())
                        {
                            queryIsFailed = true;
                        }
                    }
                    catch (Exception e)
                    {
                        queryIsFailed = true;
                        Xom.Trace(
                            XomAreaName.xmachine,
                            LogLevel.L_WARNING,
                            "BanPcTokensInternal Exception: " + e.ToString()
                            );
                    }

                    if (queryIsFailed)
                    {
                        // If the whole query failed, add all of the vouchers to the failed list
                        foreach (DataRow row in dataTables[i].Rows)
                        {
                            failedEncodedTokens.Add( Convert.ToBase64String( (byte[]) row["bin_voucher_hash"] ) );
                        }
                    }

                    if (reader != null)
                    {
                        using (reader)
                        {
                            // First result set is a list of failed vouchers
                            while (reader.Read())
                            {
                                byte[] voucherHash = WSClient.GetBytes(reader, "bin_voucher_hash");
                                string encodedToken = Convert.ToBase64String(voucherHash);
                                if (!failedEncodedTokens.Contains(encodedToken))
                                {
                                    failedEncodedTokens.Add(encodedToken);
                                }
                            }
                        }
                    }
                }
            }
            return failedEncodedTokens.ToArray();
        }
    }
}

